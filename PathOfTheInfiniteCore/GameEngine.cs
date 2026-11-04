using SharpMind.Core;
using SharpMind.Core.Quantization;
using SharpMind.Inference.Chat.PromptFormatters;
using SharpMind.Model;
using SharpMind.Model.Config;
using SharpMind.Model.Format;
using SharpMind.Tokenization;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Reflection.Metadata.Ecma335;
using System.Runtime.Serialization;
using System.Threading.Channels;

namespace PathOfTheInfiniteCore
{
    public sealed class GameEngine(IMainWindow Interface) : IDisposable
    {
        /// <summary>
        /// <c>false</c> runs every agent on its configured real model (the desktop
        /// app's mode). <c>true</c> skips model loading and uses the scripted
        /// <see cref="DesignModeChatSession"/> instead; the simulator sets this
        /// when it runs without <c>--model</c>.
        /// </summary>
        public static bool DesignMode = false;
        private static readonly HttpClient client = new();
        public static string DefaultModelName = "qwen2.5-1.5b-instruct-q8_0.gguf";
        public static string DefaultModelUrl = "https://huggingface.co/Qwen/Qwen2.5-1.5B-Instruct-GGUF/resolve/main/qwen2.5-1.5b-instruct-q8_0.gguf?download=true";        

        public SaveGame CurrentGame { get; private set; }
        public GameState State { get; private set; } = GameState.BOOTSTRAP;
        public CancellationTokenSource CancellationTokenSource { get; private set; } = new CancellationTokenSource();
        public AppSettings AppSettings { get; private set; }

        public Dictionary<string, ModelData> Models = [];
        private bool IsRunning = false;
        public void Initialize()
        {
            new Thread(async () =>
            {
                try
                {
                    IsRunning = true;
                    await Execute();
                }
                finally
                {
                    IsRunning = false; //Set before shutdown
                    Shutdown(false);
                }
            }).Start();
        }

        public void ConfigureForSimulation(AppSettings settings) => AppSettings = settings;

        public bool LoadModelsForSimulation(IProgress<float>? progress, CancellationToken ct, out string[] errors)
        {
            var errorList = new List<string>();
            if (AppSettings is null)
            {
                errors = ["AppSettings is not configured."];
                return false;
            }

            var paths = new Dictionary<string, string>();
            foreach (var agentType in Enum.GetValues<AgentTypes>())
            {
                var agent = AppSettings.GetAgentOptions(agentType);
                if (agent?.ModelPath is null || !File.Exists(agent.ModelPath)) continue;
                paths.TryAdd(Path.GetFileName(agent.ModelPath).ToLowerInvariant(), agent.ModelPath);
            }

            if (paths.Count == 0)
            {
                errors = ["No model files found in AppSettings."];
                return false;
            }

            foreach (var key in Models.Keys.ToList())
            {
                Models[key].Dispose();
                Models.Remove(key);
            }

            var index = 0f;
            var count = paths.Count;
            foreach (var (name, path) in paths)
            {
                try
                {
                    ct.ThrowIfCancellationRequested();
                    progress?.Report(index / count);

                    var fmt = ResolveModelFormat(path);
                    if (fmt is null)
                    {
                        errorList.Add($"{name}: unsupported model format.");
                        index++;
                        continue;
                    }

                    var metaHelper = ModelFormatHelpers.GetModelMetaHelperFor(fmt.Value);
                    metaHelper.Load(path, null, out ModelMetaData meta, out ModelConfig modelConfig, out Tokenizer? tokenizer);
                    if (tokenizer is null)
                    {
                        errorList.Add($"{name}: missing tokenizer.");
                        index++;
                        continue;
                    }

                    var sharpConfig = modelConfig.ForModel();
                    var mapping = new MappingBuilder(sharpConfig.ResolvedHardware)
                        .ApplyPreset(sharpConfig)
                        .ApplyQuantPreset(sharpConfig)
                        .Build();
                    var qOps = QuantizationFactory.Create(mapping);
                    var formatter = ChatPromptFormatterFactory.Create(meta, tokenizer);
                    var weights = ModelFactory.CreateWeights(modelConfig, sharpConfig, qOps, path, LoadMode.Full);
                    try
                    {
                        weights.InitializeWeights(new Progress<float>(p =>
                            progress?.Report((index + p * 0.8f) / count)), ct);
                        var model = ModelFactory.CreateTransformer(weights, sharpConfig, mapping);
                        Models[name] = new ModelData(model, weights, meta, tokenizer, formatter);
                    }
                    catch
                    {
                        weights.Dispose();
                        throw;
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    errorList.Add($"{name}: {ex.Message}");
                }

                index++;
            }

            progress?.Report(1f);
            errors = [.. errorList];
            return errorList.Count == 0 && Models.Count > 0;
        }

        private static ModelFormat? ResolveModelFormat(string path)
            => Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".gguf" => ModelFormat.Gguf,
                ".smm" => ModelFormat.Smm,
                _ => null
            };

        private bool ValidateModels()
        {
            if (DesignMode) return true;
            if (Models.Count == 0) return false;
            foreach (var agentType in Enum.GetValues<AgentTypes>())
            {
                var agent = AppSettings.GetAgentOptions(agentType);
                if (agent == null) return false;
                if (!File.Exists(agent.ModelPath)) return false;
                var name = Path.GetFileName(agent.ModelPath).ToLower();
                if (!Models.ContainsKey(name)) return false;
                if (Models[name].Transformer == null
                    || Models[name].Meta == null
                    || Models[name].Tokenizer == null
                    || Models[name].Formatter == null) return false;
            }
            return true;
        }
        private async Task Execute()
        {
            while (IsRunning && !CancellationTokenSource.IsCancellationRequested)
            {
                switch (State)
                {
                    case GameState.BOOTSTRAP:
                        {
                            await BootStrap();
                            break;
                        }
                    case GameState.BOOTSTRAP_LOADING:
                        {
                            await BootStrapLoading();
                            break;
                        }
                    case GameState.MAIN_MENU:
                        {
                            await MainMenu();
                            break;
                        }
                    case GameState.NEW_GAME:
                        {
                            await NewGame();
                            break;
                        }
                    case GameState.START_GAME:
                        {
                            if (CurrentGame == null)
                            {
                                State = GameState.MAIN_MENU;
                                break;
                            }
                            await StartGame();
                            break;
                        }
                    case GameState.DOWNLOAD_DEFAULT_MODEL:
                        {
                            await DownloadDefaultModel();
                            break;
                        }
                    case GameState.EXIT:
                    default:
                        {
                            CancellationTokenSource.Cancel();
                            IsRunning = false;
                            Shutdown(false);
                            break;
                        }
                }
            }
        }



        private async Task BootStrap()
        {
            Task.Run(async () =>
            {
                AppSettings = AppSettings.Load();
                Interface.SetEffectsVolume(AppSettings.EffectsVolume);
                Interface.SetMusicVolume(AppSettings.MusicVolume);
                Interface.StartAmbientMusic();
                await Task.Delay(1000);
                State = GameState.BOOTSTRAP_LOADING;

            }).Wait();
        }

        private async Task DownloadDefaultModel()
        {
            var cancel = new CancellationTokenSource();
            var state = await Interface.SetDownloadDefaultModel();
            var destinationPath = Path.Combine(AppPaths.Models, DefaultModelName);
            if (File.Exists(destinationPath))
            {
                State = GameState.MAIN_MENU;
                return;
            }
            state.OnSkip = () =>
            {
                state.SetEnabledSkip(false);
                cancel.Cancel();
            };
            state.SetMessage("DOWNLOADING");
            try
            {
                var progress = new Progress<double>(percent =>
                {
                    state.SetProgress((float)percent);
                    state.SetMessage($"DOWNLOADING: {(percent * 100f):F2}%   ");
                });
                Thread.Sleep(100);
                await DownloadFileAsync(DefaultModelUrl, destinationPath, progress, CancellationTokenSource.CreateLinkedTokenSource(cancel.Token).Token);
                foreach (var agentType in Enum.GetValues<AgentTypes>())
                {
                    var agent = AppSettings.GetAgentOptions(agentType);
                    if (agent == null) continue;
                    if (!File.Exists(agent.ModelPath))
                    {
                        agent.ModelPath = destinationPath;
                        AppSettings.SetAgentOptions(agentType, agent);
                    }
                }
                if (!AppSettings.Save(out _))
                {
                    cancel.Cancel();
                    State = GameState.MAIN_MENU;
                    return;
                }
                else
                {
                    cancel.Cancel();
                    State = GameState.BOOTSTRAP;
                    return;
                }
            }
            catch (OperationCanceledException)
            {
                state.SetMessage("DOWNLOAD WAS CANCELLED");
                if (File.Exists(destinationPath)) File.Delete(destinationPath);
            }

            cancel.Cancel();
            State = GameState.MAIN_MENU;

            //Check local or external cancel
            //bool IsCancelRequested() => cancel.IsCancellationRequested || CancellationTokenSource.IsCancellationRequested;
        }
        public static async Task DownloadFileAsync(string url, string destinationPath, IProgress<double> progress, CancellationToken cancellationToken)
        {
            using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            var totalBytes = response.Content.Headers.ContentLength ?? -1L;
            using var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var fileStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None, 8192, true);

            var buffer = new byte[8192];
            long totalBytesRead = 0;
            int bytesRead;

            while ((bytesRead = await contentStream.ReadAsync(buffer, cancellationToken)) != 0)
            {
                await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
                totalBytesRead += bytesRead;

                if (totalBytes > 0)
                {
                    double percentage = (double)totalBytesRead / totalBytes;
                    progress?.Report(percentage);
                }
            }
        }
        private async Task BootStrapLoading()
        {
            var cancel = new CancellationTokenSource();
            var state = await Interface.SetBootStrapLoading();
            state.OnSkip = () =>
            {
                state.SetEnabledSkip(false);
                cancel.Cancel();
            };
            //state.SetMessage("LOADING");
            var models = new Dictionary<string, string>();
            foreach (var agentType in Enum.GetValues<AgentTypes>())
            {
                Thread.Sleep(100);
                if (IsCancelRequested()) { TerminateState(); return; }

                var agent = AppSettings.GetAgentOptions(agentType);
                if (agent == null) continue;
                if (!File.Exists(agent.ModelPath)) continue;
                var name = Path.GetFileName(agent.ModelPath).ToLower();
                models.TryAdd(name, agent.ModelPath);
            }
            //Free any now unused models
            //state.SetMessage("FREEING RESOURCES");
            foreach (var m in Models.Keys.ToList())
            {
                if (models.ContainsKey(m)) continue;
                Models[m].Dispose();
                Models.Remove(m);
                GC.Collect(); GC.WaitForPendingFinalizers();
            }
            if (models.Count == 0 || DesignMode)
            {
                for (var i = 0; i < 10; i++)
                {
                    Thread.Sleep(100);
                    state.SetProgress(i / 9f);
                }
                TerminateState();
                return;
            }
            var modelIndex = -1f;
            var modelCount = models.Count;
            foreach (var m in models)
            {
                modelIndex++;
                //continue;
                try
                {
                    if (IsCancelRequested()) { TerminateState(); return; }
                    if (Models.ContainsKey(m.Key)) { state.SetProgress(GetProgress(1)); continue; }

                    ModelFormat? fmt = ResolveModelFormat(m.Value);
                    if (fmt == null) { state.SetProgress(GetProgress(1)); continue; }
                    var metaHelper = ModelFormatHelpers.GetModelMetaHelperFor((ModelFormat)fmt);
                    metaHelper.Load(m.Value, null, out ModelMetaData meta, out ModelConfig modelConfig, out Tokenizer? tokenizer);
                    state.SetProgress(GetProgress(0.1f));
                    if (IsCancelRequested()) { TerminateState(); return; }
                    if (tokenizer == null) { state.SetProgress(GetProgress(1)); continue; }
                    var sharpConfig = modelConfig.ForModel();
                    var mapping = new MappingBuilder(sharpConfig.ResolvedHardware)
                        .ApplyPreset(sharpConfig)
                        .ApplyQuantPreset(sharpConfig)
                        .Build();
                    state.SetProgress(GetProgress(0.2f));
                    GC.Collect(); GC.WaitForPendingFinalizers();
                    if (IsCancelRequested()) { TerminateState(); return; }
                    var qOps = QuantizationFactory.Create(mapping);
                    state.SetProgress(GetProgress(0.25f));
                    if (IsCancelRequested()) { TerminateState(); return; }
                    var formatter = ChatPromptFormatterFactory.Create(meta, tokenizer);
                    state.SetProgress(GetProgress(0.3f));
                    if (IsCancelRequested()) { TerminateState(); return; }
                    var weights = ModelFactory.CreateWeights(modelConfig, sharpConfig, qOps, m.Value, LoadMode.Full);
                    try
                    {
                        weights.InitializeWeights(new Progress<float>(p => state.SetProgress(GetProgress((p*0.7f)+0.3f))), cancel.Token); //minus 0.3f as that is the current load state including non weight initialization
                        GC.Collect(); GC.WaitForPendingFinalizers();
                        if (IsCancelRequested()) { weights.Dispose(); TerminateState(); return; }
                        var model = ModelFactory.CreateTransformer(weights, sharpConfig, mapping);

                        Models.TryAdd(m.Key, new ModelData(model, weights, meta, tokenizer, formatter));
                    }
                    catch
                    {
                        weights.Dispose();
                        state.SetProgress(GetProgress(1));
                        await Interface.ShowDialog("Error", $"Failed to load the model file{Environment.NewLine}{System.IO.Path.GetFileNameWithoutExtension(m.Value)}",DialogOptions.OK);
                    }
            }
            catch
            {
                state.SetProgress(GetProgress(1));
                await Interface.ShowDialog("Error", $"Failed to load the model file{Environment.NewLine}{System.IO.Path.GetFileNameWithoutExtension(m.Value)}",DialogOptions.OK);
            }
            }

            TerminateState();
            float GetProgress(float currentProgress) => Math.Clamp((modelIndex + currentProgress) / modelCount, 0f, 1f);
            void TerminateState()
            {
                cancel.Cancel();
                State = GameState.MAIN_MENU;
            }
            //Check local or external cancel
            bool IsCancelRequested() => cancel.IsCancellationRequested || CancellationTokenSource.IsCancellationRequested;
        }

        private async Task StartGame()
        {
            var cancel = new CancellationTokenSource();
            var state = await Interface.SetStartGame(CurrentGame);
            // Keep the in-game sliders wired to the same live players and
            // persisted settings as the main menu.
            state.OnMusicVolumeChanged = v =>
            {
                AppSettings.MusicVolume = v;
                Interface.SetMusicVolume(v);
                AppSettings.Save(out _);
            };
            state.OnEffectVolumeChanged = v =>
            {
                AppSettings.EffectsVolume = v;
                Interface.SetEffectsVolume(v);
                AppSettings.Save(out _);
            };
            state.OnExit = () =>
            {
                CurrentGame.Save(SaveGame.AutoSaveFile, out _);
                cancel.Cancel();
                State = GameState.MAIN_MENU;
            };
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(CancellationTokenSource.Token, cancel.Token);
            var storyEngine = new StoryEngine(Interface, this, state, CurrentGame, linkedCts);
            await storyEngine.Start();

            while (!IsCancelRequested())
            {
                Thread.Sleep(100);
            }
            await storyEngine.DisposeAsync();
            State = GameState.MAIN_MENU;
            bool IsCancelRequested() => cancel.IsCancellationRequested || CancellationTokenSource.IsCancellationRequested || linkedCts.IsCancellationRequested;
        }

        private async Task NewGame()
        {
            var cancel = new CancellationTokenSource();
            var state = await Interface.SetNewGame();
            state.OnCancel = () =>
            {
                cancel.Cancel();
                State = GameState.MAIN_MENU;
            };
            state.OnStart = (c) =>
            {
                cancel.Cancel();
                CurrentGame = new SaveGame { CharacterSheet = c };
                State = GameState.START_GAME;
            };
            while (!IsCancelRequested())
            {
                Thread.Sleep(100);
            }
            bool IsCancelRequested() => cancel.IsCancellationRequested || CancellationTokenSource.IsCancellationRequested;
        }
        private async Task MainMenu()
        {
            var cancel = new CancellationTokenSource();
            var state = await Interface.SetMainMenu();
            var valid = ValidateModels();

            state.SetEnabledNew(valid);
            state.SetEnabledContinue(valid && HasAutoSaveGame());
            state.SetEnabledLoad(valid && HasSaveGames());

            state.OnContinue = () => 
            {
                cancel.Cancel();                
                CurrentGame = SaveGame.Load(Path.Combine(AppPaths.SaveFolderPath, "Autosave.game"));
                State = GameState.START_GAME;
            };
            state.OnNew = () => 
            {
                cancel.Cancel();
                State = GameState.NEW_GAME;
            };
            state.OnLoadGame = (s) => 
            {
                if (s == null) return;
                cancel.Cancel();
                CurrentGame = s;
                State = GameState.START_GAME;
            };
            state.OnSettings = () => { state.ShowSettings(); };
            state.OnLoad = () => { state.ShowLoadGame(); };
            state.OnExit = () =>
            {
                cancel.Cancel();
                State = GameState.EXIT;
            };
            state.SetMusicVolume(AppSettings.MusicVolume);
            state.OnMusicVolumeChanged = new Action<float>((v) =>
            {
                AppSettings.MusicVolume = state.GetMusicVolume();
                Interface.SetMusicVolume(AppSettings.MusicVolume);
                AppSettings.Save(out _);
            });
            state.SetEffectVolume(AppSettings.EffectsVolume);
            state.OnEffectVolumeChanged = new Action<float>((v) =>
            {
                AppSettings.EffectsVolume = state.GetEffectVolume();
                Interface.SetEffectsVolume(AppSettings.EffectsVolume);
                AppSettings.Save(out _);
            });
            state.OnDownloadDefaultModel = new Action(() =>
            {
                State = GameState.DOWNLOAD_DEFAULT_MODEL;
                cancel.Cancel();
            });
            state.OnModelUpdate = new Action<AgentTypes, string>((t, s) =>
            {
                //check rest enable and update model / save appsettings
                var agent = AppSettings.GetAgentOptions(t);
                if (agent == null || (agent.ModelPath ?? string.Empty).Equals(s, StringComparison.InvariantCultureIgnoreCase)) return;
                if (!File.Exists(s)) return;
                agent.ModelPath = s;
                AppSettings.SetAgentOptions(t, agent);
                AppSettings.Save(out _);
            });

            state.IsRestartRequired = () => IsRestartRequired();
            state.OnRestartRequested = new Action(() =>
            {
                AppSettings.Save(out _);
                State = GameState.BOOTSTRAP;
                cancel.Cancel();
            });
            foreach (var agentType in Enum.GetValues<AgentTypes>())
            {
                var agent = AppSettings.GetAgentOptions(agentType);
                if (agent == null) continue;
                if (!File.Exists(agent.ModelPath)) continue;
                state.SetModel(agentType, agent.ModelPath);
            }
            while (!IsCancelRequested())
            {
                Thread.Sleep(100);
            }
            bool IsCancelRequested() => cancel.IsCancellationRequested || CancellationTokenSource.IsCancellationRequested;

        }
        //Check models loaded/unloaded are in agreement
        private bool IsRestartRequired()
        {
            var keys = new List<string>();
            foreach (var agentType in Enum.GetValues<AgentTypes>())
            {
                var agent = AppSettings.GetAgentOptions(agentType);
                if (agent == null) continue;
                if (!File.Exists(agent.ModelPath)) continue;
                var name = Path.GetFileName(agent.ModelPath).ToLower();
                keys.Add(name);
                if (!Models.ContainsKey(name)) return true; //Missing so required

            }
            foreach (var m in Models.Keys)
            {
                if (!keys.Any((p) => p.Equals(m))) return true; //No longer reqired needs to be disposed.
            }
            return false;
        }

        private string[] SavedGame() => [.. Directory.GetFiles(AppPaths.SaveFolderPath, "*.game").Select(p => Path.GetFileNameWithoutExtension(p))];
        private bool HasSaveGames() => SavedGame().Length != 0;

        private static bool HasAutoSaveGame() => File.Exists(Path.Combine(AppPaths.SaveFolderPath, "Autosave.game"));

        private bool IsShuttingDown = false;
        public void Shutdown(bool uiCall)
        {
            if (IsShuttingDown) return;
            IsShuttingDown = true;
            CancellationTokenSource.Cancel();
            while (IsRunning) { Thread.Sleep(200); }
            AppSettings.Save(out _);
            if (!uiCall) Interface.ShutDown();
        }

        public void Dispose()
        {
            foreach (var m in Models.Values) m.Dispose();
        }

        public static void ShowSponsor(IMainWindow window) => OpenUrl(window, "https://github.com/sponsors/Integral2u");

        private static void OpenUrl(IMainWindow window, string url)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url)
                {
                    UseShellExecute = true,
                });
            }
            catch
            {
                window.ShowDialog("Support", $"Please visit https://github.com/sponsors/Integral2u to help out.{Environment.NewLine}Thank you.", DialogOptions.OK);
            }
        }
    }
}
