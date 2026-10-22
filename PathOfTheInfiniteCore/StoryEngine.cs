using PathOfTheInfiniteCore.Agents;
using PathOfTheInfiniteCore.Interaction;
using PathOfTheInfiniteCore.States;
using SharpMind.Inference;
using SharpMind.Inference.Chat;
using SharpMind.Model;
using System.Runtime.CompilerServices;

namespace PathOfTheInfiniteCore
{
    public sealed class StoryEngine : IAsyncDisposable
    {
        public IMainWindow Interface;
        public GameEngine GameEngine;
        public IStartGame GameStateView;
        public SaveGame SaveGame;
        private CancellationTokenSource CancellationToken;
        private bool Started = false;

        private IChatSession StoryArcWriter { get; set; }
        private IChatSession DungeonMaster { get; set; }
        private IChatSession CheckNarrator { get; set; }
        private IChatSession BattleNarrator { get; set; }
        private IChatSession Compactor { get; set; }
        private StoryArcWriterTools storyArcWriterTools;
        public StoryArcWriterTools StoryArcWriterTools => storyArcWriterTools ??= new StoryArcWriterTools(this, GameEngine.DesignMode, OnStoryArcWriterEvent);
        private DungeonMasterTools dungeonMasterTools;
        public DungeonMasterTools DungeonMasterTools => dungeonMasterTools ??= new DungeonMasterTools(this, GameEngine.DesignMode, OnStoryArcWriterEvent);

        private BattleNarratorTools battleNarratorTools;
        public BattleNarratorTools BattleNarratorTools => battleNarratorTools ??= new BattleNarratorTools(this, GameEngine.DesignMode, OnBattleNarratorEvent);

        private CheckNarratorTools checkNarratorTools;
        public CheckNarratorTools CheckNarratorTools => checkNarratorTools ??= new CheckNarratorTools(this, GameEngine.DesignMode, OnCheckNarratorEvent);
        public IChatSession GetStoryArcWriter()
        {
            if (GameEngine.DesignMode) return new DesignModeChatSession(AgentTypes.StoryArcWriter, this);
            
            //AI HELP PLEASE!
            //should at any point on loading be awiting action
            //Snapshot in save game, not for realod has compaction stratergy
            //ChatSession<StandardGeneratorBuilder<KVCacherBuilder>, KVCacherBuilder>
            throw new NotImplementedException();
        }
        public IChatSession GetDungeonMaster(bool fromLoad)
        {
            if (GameEngine.DesignMode) return new DesignModeChatSession(AgentTypes.DungeonMaster, this);
            //AI HELP PLEASE!
            //potential exception from load would need to be current cache
            //Snapshot in save game needs snapshot and reload per use keeping cache small
            //only current abilities/inventory and scene relevent to provide choices battle etc
            throw new NotImplementedException();
        }
        public IChatSession GetCheckNarrator()
        {
            if (GameEngine.DesignMode) return new DesignModeChatSession(AgentTypes.CheckNarrator, this);
            //AI HELP PLEASE!
            //Snapshot in save game needs snapshot and reload per use keeping cache small add new abilities/inventory
            throw new NotImplementedException();
        }
        public IChatSession GetBattleNarrator(bool fromLoad)
        {
            if (GameEngine.DesignMode) return new DesignModeChatSession(AgentTypes.BattleNarrator, this);
            //AI HELP PLEASE!
            //potential exception from load would need to be current cache
            //Snapshot in save game needs snapshot and reload per use keeping cache small only current battle relevent
            throw new NotImplementedException();
        }
        public IChatSession GetCompactor()
        {
            if (GameEngine.DesignMode) return new DesignModeChatSession(AgentTypes.Compactor, this);
            //AI HELP PLEASE!
            //Sanpshot not in save game needs initial build and local snapshot, reload each call
            throw new NotImplementedException();
        }
        public StoryEngine(IMainWindow mainWindow, GameEngine gameEngine, IStartGame state, SaveGame currentGame, CancellationTokenSource cancellation)
        {
            Interface = mainWindow;
            GameEngine = gameEngine;
            GameStateView = state;
            CancellationToken = cancellation;
            SaveGame = currentGame;
        }

        public async Task Start()
        {

            if (Started) return;
            Started = true;
            var cacheLoaderPage = await GameStateView.SetLoadingView();
            GameStateView.OnCancelLoading = () => { CancellationToken.Cancel(); };
            IProgress<float> CacheProgress = new Progress<float>((p) => { cacheLoaderPage.SetProgress(p); });
            if (!BuildCaches(false, CancellationToken, CacheProgress, out string[] errors))
            {
                await Interface.ShowDialog("Error", string.Join(Environment.NewLine, errors), DialogOptions.OK);
                CancellationToken.Cancel();
            }
            GameStateView.ContinueWithPrompt = ContinueWithPrompt;
            GameStateView.SetStartView();
            if (IsCancelRequested()) return;
            //Temporary Just Hang
            while (!IsCancelRequested())
            {
                Thread.Sleep(100);
            }
            bool IsCancelRequested() => CancellationToken.IsCancellationRequested;
        }

        private void ContinueWithPrompt(string? prompt)
        {
            if (SaveGame.CurrentState == InteractionState.GENERATING){
                //Should only happen mid turn, roll back to last user prompt and continue.
                return;
            }
            if (string.IsNullOrEmpty(prompt) && SaveGame.CurrentState == InteractionState.PROLOGUE)
            {
                //Should only happen on prolog
                var next = AgentBuilders.GetPrologueFirstPrompt(this);
                //pass next to story arc writer
                //GetStoryArcWriter().GetResponseStreamAsync()
                //GameStateView.

                return;
            }
            else
            {
                //something has gone wrong.
                throw new Exception();
            }
            if(SaveGame.CurrentState == InteractionState.BATTLE)
            {
                //Set state with last story and battle
                           }
            else if(SaveGame.CurrentState == InteractionState.SHOP)
            {
                //Set state with last story and shop
            }
            else if (SaveGame.CurrentState == InteractionState.CHOICE)
            {
                //Set state with last story and choice
            }
            else if (SaveGame.CurrentState == InteractionState.CHANCE)
            {
                //Set state with last story and chance
            }
            else
            {
                //How did we get here
                throw new Exception();
            }
            

        }

        private bool BuildCaches(bool debug, CancellationTokenSource cancellationToken, IProgress<float> progress, out string[] errors)
        {
            var totalP = 6f;
            var currentPWP = 0f;
            var currentSWP = 0f;
            var currentDMP = 0f;
            var currentCNP = 0f;
            var currentBNP = 0f;
            var currentCP = 0f;
            float GetProgress() => (currentPWP + currentSWP + currentDMP + currentCNP + currentBNP + currentCP) / totalP;
            ChatSession<StandardGeneratorBuilder<KVCacherBuilder>, KVCacherBuilder>? PrologueWritter = null;
            IProgress<float>? PrologueWriterProgress = new Progress<float>((p) => { currentPWP = p; progress.Report(GetProgress()); });
            IProgress<float>? StoryArcWriterProgress = new Progress<float>((p) => { currentSWP = p; progress.Report(GetProgress()); });
            IProgress<float>? DungeonMasterProgress = new Progress<float>((p) => { currentDMP = p; progress.Report(GetProgress()); });
            IProgress<float>? CheckNarratorProgress = new Progress<float>((p) => { currentCNP = p; progress.Report(GetProgress()); });
            IProgress<float>? BattleNarratorProgress = new Progress<float>((p) => { currentBNP = p; progress.Report(GetProgress()); });
            IProgress<float>? CompactorProgress = new Progress<float>((p) => { currentCP = p; progress.Report(GetProgress()); });
            var errorList = new List<string>();

            if (GameEngine.DesignMode)
            {
                SaveGame.Prologue = "Welcome to a world full of might and magic, swords and sorcery, dungeons and dragons";
                for (var i = 0; i < 10; i++)
                {
                    Thread.Sleep(100);
                    progress.Report(i / 9f);
                }
                errors = [.. errorList];
                return true;
            }
            // InitializeChat only reports up to 0.60, and GetSnapshot() only
            // carries a KV cache once the generator has prefilled tokens. Warm the
            // initial prompt into the KV cache (restoring from a loaded snapshot
            // when the prompt hash matches) BEFORE snapshotting, and drive the
            // slot to 1.0 so the aggregate progress bar actually reaches 100%.
            ChatSessionSnapshot WarmupAndSnapshot(
                IChatSession session,
                Action<float> setSlot)
            {
                session.PrefillProgress = f =>
                {
                    setSlot(0.6f + (float)f * 0.4f);
                    progress.Report(GetProgress());
                };
                try
                {
                    Task.Run(session.WarmupPrefillAsync).GetAwaiter().GetResult();
                }
                finally
                {
                    session.PrefillProgress = null;
                }
                setSlot(1f);
                progress.Report(GetProgress());
                return session.GetSnapshot();
            }

            bool BuildCompactor(out string error)
            {
                error = string.Empty;
                var options = GameEngine.AppSettings.CompactorModel;
                if (options == null || options.ModelPath == null || !GameEngine.Models.TryGetValue(Path.GetFileName(options.ModelPath).ToLower(), out var model))
                {
                    error = "Expected model not found!";
                    return false;
                }                
                Compactor = new ChatSession<StandardGeneratorBuilder<KVCacherBuilder>, KVCacherBuilder>(model.Transformer, model.Tokenizer, model.Meta, AgentBuilders.GetCompactor(options.Sampling, this, debug, OnCompactorEvent), null, null, CompactorProgress, null, null, model.Formatter)
                {
                    MaxNewTokens = options.Generation.MaxNewTokens,
                    StopTokenIds = options.Generation.StopTokenIds,
                    StopStrings = options.Generation.StopStrings,
                    RepetitionPenalty = options.Generation.RepetitionPenalty,
                    RepetitionWindow = options.Generation.RepetitionWindow
                };
                Compactor.InitializeChat(CompactorProgress);
                if (SaveGame.CompactorSnapshot != null) Compactor.LoadSnapshot(SaveGame.CompactorSnapshot);
                SaveGame.CompactorSnapshot = WarmupAndSnapshot(Compactor, v => currentCP = v);
                return true;
            }
            bool BuildStoryArcWriter(out string error)
            {
                error = string.Empty;
                var options = GameEngine.AppSettings.StoryArcWriterModel;
                if (options == null || options.ModelPath == null || !GameEngine.Models.TryGetValue(Path.GetFileName(options.ModelPath).ToLower(), out var model))
                {
                    error = "Expected model not found!";
                    return false;
                }

                StoryArcWriter = new ChatSession<StandardGeneratorBuilder<KVCacherBuilder>, KVCacherBuilder>(model.Transformer, model.Tokenizer, model.Meta, AgentBuilders.GetStoryArcWriter(options.Sampling, this, debug, OnStoryArcWriterEvent), null, null, StoryArcWriterProgress, null, null, model.Formatter)
                {
                    MaxNewTokens = options.Generation.MaxNewTokens,
                    StopTokenIds = options.Generation.StopTokenIds,
                    StopStrings = options.Generation.StopStrings,
                    RepetitionPenalty = options.Generation.RepetitionPenalty,
                    RepetitionWindow = options.Generation.RepetitionWindow
                };
                StoryArcWriter.InitializeChat(StoryArcWriterProgress);
                if (SaveGame.StoryArcWriterSnapshot != null) StoryArcWriter.LoadSnapshot(SaveGame.StoryArcWriterSnapshot);
                SaveGame.StoryArcWriterSnapshot = WarmupAndSnapshot(StoryArcWriter, v => currentSWP = v);
                return true;
            }
            bool BuildPrologueWriter(out string error)
            {
                error = string.Empty;
                var options = GameEngine.AppSettings.StoryArcWriterModel;
                if (options == null || options.ModelPath == null || !GameEngine.Models.TryGetValue(Path.GetFileName(options.ModelPath).ToLower(), out var model))
                {
                    error = "Expected model not found!";
                    return false;
                }

                PrologueWritter = new ChatSession<StandardGeneratorBuilder<KVCacherBuilder>, KVCacherBuilder>(model.Transformer, model.Tokenizer, model.Meta, AgentBuilders.GetPrologueWriter(options.Sampling, this, debug, null), null, null, PrologueWriterProgress, null, null, model.Formatter, null, false)
                {
                    MaxNewTokens = options.Generation.MaxNewTokens,
                    StopTokenIds = options.Generation.StopTokenIds,
                    StopStrings = options.Generation.StopStrings,
                    RepetitionPenalty = options.Generation.RepetitionPenalty,
                    RepetitionWindow = options.Generation.RepetitionWindow
                };
                PrologueWritter.InitializeChat(PrologueWriterProgress);
                return true;
            }
            bool BuildDungeonMaster(out string error)
            {
                error = string.Empty;
                var options = GameEngine.AppSettings.DungeonMasterModel;
                if (options == null || options.ModelPath == null || !GameEngine.Models.TryGetValue(Path.GetFileName(options.ModelPath).ToLower(), out var model))
                {
                    error = "Expected model not found!";
                    return false;
                }

                DungeonMaster = new ChatSession<StandardGeneratorBuilder<KVCacherBuilder>, KVCacherBuilder>(model.Transformer, model.Tokenizer, model.Meta, AgentBuilders.GetDungeonMaster(options.Sampling, this, debug, OnDungeonMasterEvent), null, null, DungeonMasterProgress, null, null, model.Formatter)
                {
                    MaxNewTokens = options.Generation.MaxNewTokens,
                    StopTokenIds = options.Generation.StopTokenIds,
                    StopStrings = options.Generation.StopStrings,
                    RepetitionPenalty = options.Generation.RepetitionPenalty,
                    RepetitionWindow = options.Generation.RepetitionWindow
                }; 
                DungeonMaster.InitializeChat(DungeonMasterProgress);
                if (SaveGame.DungeonMasterSnapshot != null) DungeonMaster.LoadSnapshot(SaveGame.DungeonMasterSnapshot);
                SaveGame.DungeonMasterSnapshot = WarmupAndSnapshot(DungeonMaster, v => currentDMP = v);
                return true;
            }
            bool BuildCheckNarrator(out string error)
            {
                error = string.Empty;
                var options = GameEngine.AppSettings.CheckNarratorModel;
                if (options == null || options.ModelPath == null || !GameEngine.Models.TryGetValue(Path.GetFileName(options.ModelPath).ToLower(), out var model))
                {
                    error = "Expected model not found!";
                    return false;
                }

                CheckNarrator = new ChatSession<StandardGeneratorBuilder<KVCacherBuilder>, KVCacherBuilder>(model.Transformer, model.Tokenizer, model.Meta, AgentBuilders.GetCheckNarrator(options.Sampling, this, debug, OnCheckNarratorEvent), null, null, CheckNarratorProgress, null, null, model.Formatter)
                {
                    MaxNewTokens = options.Generation.MaxNewTokens,
                    StopTokenIds = options.Generation.StopTokenIds,
                    StopStrings = options.Generation.StopStrings,
                    RepetitionPenalty = options.Generation.RepetitionPenalty,
                    RepetitionWindow = options.Generation.RepetitionWindow
                };
                CheckNarrator.InitializeChat(CheckNarratorProgress);
                if (SaveGame.CheckNarratorSnapshot != null) CheckNarrator.LoadSnapshot(SaveGame.CheckNarratorSnapshot);
                SaveGame.CheckNarratorSnapshot = WarmupAndSnapshot(CheckNarrator, v => currentCNP = v);
                return true;
            }
            bool BuildBattleNarrator(out string error)
            {
                error = string.Empty;
                var options = GameEngine.AppSettings.BattleNarratorModel;
                if (options == null || options.ModelPath == null || !GameEngine.Models.TryGetValue(Path.GetFileName(options.ModelPath).ToLower(), out var model))
                {
                    error = "Expected model not found!";
                    return false;
                }

                BattleNarrator = new ChatSession<StandardGeneratorBuilder<KVCacherBuilder>, KVCacherBuilder>(model.Transformer, model.Tokenizer, model.Meta, AgentBuilders.GetBattleNarrator(options.Sampling, this, debug, OnBattleNarratorEvent), null, null, BattleNarratorProgress, null, null, model.Formatter)
                {
                    MaxNewTokens = options.Generation.MaxNewTokens,
                    StopTokenIds = options.Generation.StopTokenIds,
                    StopStrings = options.Generation.StopStrings,
                    RepetitionPenalty = options.Generation.RepetitionPenalty,
                    RepetitionWindow = options.Generation.RepetitionWindow
                };
                BattleNarrator.InitializeChat(BattleNarratorProgress);
                if (SaveGame.BattleNarratorSnapshot != null) BattleNarrator.LoadSnapshot(SaveGame.BattleNarratorSnapshot);
                SaveGame.BattleNarratorSnapshot = WarmupAndSnapshot(BattleNarrator, v => currentBNP = v);
                return true;
            }
            string e = string.Empty;
            Task<ChatMessage[]>? turn = null;
            if (string.IsNullOrWhiteSpace(SaveGame.Prologue))
            {
                if (!BuildPrologueWriter(out e) || PrologueWritter is null)
                {
                    if (!string.IsNullOrWhiteSpace(e)) errorList.Add(e);
                    errors = [.. errorList];
                    return false;
                }
                var prompt = AgentBuilders.GetPrologueFirstPrompt(this);
                                turn = Task.Run(async () =>
                        {
                            // ONE turn (not StartChatAsync's infinite chat loop).
                            await foreach (var entry in PrologueWritter.GetResponseStreamAsync(prompt, null, cancellationToken.Token))
                            {
                                // entry.TokensPerSecond / TimeToFirstToken available here if you want them
                            }
                            return PrologueWritter.History.ToArray();
                        });

            }
            else
            {
                currentPWP = 1f;
                progress.Report(GetProgress());
            }

            if (!BuildCompactor(out e)) errorList.Add(e);
            if (!BuildStoryArcWriter(out e)) errorList.Add(e);
            if (!BuildDungeonMaster(out e)) errorList.Add(e);
            if (!BuildCheckNarrator(out e)) errorList.Add(e);
            if (!BuildBattleNarrator(out e)) errorList.Add(e);

            if (turn is not null)
            {
                try
                {
                    var history = turn.GetAwaiter().GetResult();
                    if (history.Length > 0 && history[^1].Role == ChatRole.Agent && !string.IsNullOrWhiteSpace(history[^1].Content))
                        SaveGame.Prologue = history[^1].Content;
                    else
                        errorList.Add("Prologue generation returned an empty/interrupted response.");
                }
                catch (Exception ex)
                {
                    errorList.Add($"Failed to create prologue: {ex.GetType().Name}: {ex.Message}");
                }

                currentPWP = 1f;
                progress.Report(GetProgress());

                // Dispose synchronously — no fire-and-forget Task.Run racing the session.
                try
                {
                    PrologueWritter?.DisposeAsync().AsTask().GetAwaiter().GetResult();
                }
                catch { }
                PrologueWritter = null;
            }

            errors = [.. errorList];
            return errors.Length == 0;
        }



        private void OnBattleNarratorEvent(string obj)
        {
            throw new NotImplementedException();
        }

        private void OnCheckNarratorEvent(string obj)
        {
            throw new NotImplementedException();
        }

        private void OnDungeonMasterEvent(string obj)
        {
            throw new NotImplementedException();
        }

        private void OnCompactorEvent(string obj)
        {
            throw new NotImplementedException();
        }

        private void OnStoryArcWriterEvent(string obj)
        {
            //AI HELP PLEASE!
            throw new NotImplementedException();
        }

        public async ValueTask DisposeAsync()
        {
            if (StoryArcWriter is not null) await StoryArcWriter.DisposeAsync();
            if (DungeonMaster is not null) await DungeonMaster.DisposeAsync();
            if (CheckNarrator is not null) await CheckNarrator.DisposeAsync();
            if (BattleNarrator is not null) await BattleNarrator.DisposeAsync();
        }
    }
}