using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.Agents;
using PathOfTheInfiniteCore.Interaction;
using PathOfTheInfiniteCore.States;
using PathOfTheInfiniteCore.World;
using SharpMind.Inference;
using SharpMind.Inference.Agent;
using SharpMind.Inference.Chat;
using System.Reflection;

namespace PathOfTheInfiniteSimulator
{
    /// <summary>
    /// Dev-only: writes the exact system prompts the game's agents receive.
    /// The SFT generator trains on this text instead of a hand-copied
    /// approximation, so the dataset cannot drift from the runtime prompt.
    /// No model is loaded and no story turn is played.
    /// </summary>
    public static class PromptDumper
    {
        public static int Run(SimulationOptions options)
        {
            string folder = Path.GetFullPath(options.DumpPromptsPath!);
            Directory.CreateDirectory(folder);

            var monsters = ReadMonsterNames(options.MonsterAssets ?? FindMonsterFolder());
            var sheet = new CharacterSheet
            {
                Name = string.IsNullOrWhiteSpace(options.HeroName) ? "Kaelen" : options.HeroName!,
                Class = CharacterArchetype.KNIGHT,
                Gender = Gender.Male,
                Level = 0,
                Gold = GameLogic.StartingGold,
                EditMode = false,
            };

            var save = new SaveGame
            {
                CharacterSheet = sheet,
                Seed = options.Seed,
                SuppressSaving = true,
            };

            using var cts = new CancellationTokenSource();
            var view = new SimulationView(save, options, cts);
            var window = new PromptWindow(view, monsters);
            using var engine = new GameEngine(window);
            var story = new StoryEngine(window, engine, view, save, cts);

            var config = SamplingConfig.Creative;
            Write(folder, "dm_system_prompt.txt", Build(AgentBuilders.GetDungeonMaster(config, story, false), options.ToolFormat));
            Write(folder, "story_system_prompt.txt", Build(AgentBuilders.GetStoryArcWriter(config, story, false), options.ToolFormat));
            Write(folder, "prologue_system_prompt.txt", Build(AgentBuilders.GetPrologueWriter(config, story, false), options.ToolFormat));
            Write(folder, "battle_system_prompt.txt", Build(AgentBuilders.GetBattleNarrator(config, story, false), options.ToolFormat));
            Write(folder, "prologue_first_prompt.txt", AgentBuilders.GetPrologueFirstPrompt(story));

            // Sample turn prompts, built by the real (private) builders. The SFT
            // generator renders the same text; these files are the byte-for-byte
            // reference it is checked against.
            PrepareSampleTurn(story, save, sheet);
            const string sampleScene = "A stone bridge arches over a black rush of water.";
            Write(folder, "choose_sample.txt", Invoke(story, "BuildChoosePrompt", sampleScene));
            Write(folder, "consequence_sample.txt", Invoke(
                story,
                "BuildConsequencePrompt",
                new ChoiceOption("pay", "Pay the toll", new StoryAction()),
                "You toss coins into the dark."));
            Write(folder, "scene_sample.txt", Invoke(story, "BuildScenePrompt"));

            Console.WriteLine($"Prompts written to {folder}");
            Console.WriteLine($"  hero {sheet.Name} | {monsters.Count} monster names | tool format {options.ToolFormat}");
            return 0;
        }

        private static void PrepareSampleTurn(StoryEngine story, SaveGame save, CharacterSheet sheet)
        {
            save.Story = new StoryState();
            save.Story.Summary.Add("You entered the wood at dusk.");
            save.Turn = 3;
            sheet.AddAbility("Convince");
            sheet.AddAbility("Second Wind");
            sheet.Inventory.Add(new InventoryItem("Rope", 0, false, null));
            sheet.Inventory.Add(new InventoryItem("Torch", 0, false, null));
            SetField(story, "_lastScene", "A stone bridge arches over a black rush of water.");
            SetField(story, "_turnContext", "Turn 3/40.");
        }

        private static void SetField(StoryEngine story, string name, string value)
        {
            var field = typeof(StoryEngine).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException($"StoryEngine.{name} was not found.");
            field.SetValue(story, value);
        }

        private static string Invoke(StoryEngine story, string method, params object[] args)
        {
            var info = typeof(StoryEngine).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException($"StoryEngine.{method} was not found.");
            return (string)info.Invoke(story, args)!;
        }

        /// <summary>
        /// Mirrors what ChatSession does for a GGUF with a Jinja chat template:
        /// the template renders the full tool schemas, so the agent prompt lists
        /// only their names.
        /// </summary>
        private static string Build(IAgentBuilder builder, ToolCallFormat format)
        {
            builder.CallFormat = format;
            builder.ToolListInPrompt = false;
            return builder.BuildAgentPrompt();
        }

        private static void Write(string folder, string name, string text)
        {
            string path = Path.Combine(folder, name);
            File.WriteAllText(path, text.Replace("\r\n", "\n"));
            Console.WriteLine($"  {name,-28} {text.Length,6} chars");
        }

        /// <summary>
        /// Same token rules as <c>MainWindow.BuildMonsterImageMap</c>: file names
        /// are comma-separated aliases, with "random" and numeric suffixes skipped.
        /// </summary>
        private static IReadOnlyList<string> ReadMonsterNames(string? folder)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                return [];

            var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in Directory.GetFiles(folder, "*.png"))
            {
                var tokens = Path.GetFileNameWithoutExtension(file)
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

                foreach (var token in tokens)
                {
                    if (string.IsNullOrWhiteSpace(token)) continue;
                    if (token.Equals("random", StringComparison.OrdinalIgnoreCase)) continue;
                    if (int.TryParse(token, out _)) continue;
                    names.Add(token);
                }
            }

            return [.. names];
        }

        private static string? FindMonsterFolder()
        {
            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            {
                string candidate = Path.Combine(dir.FullName, "PathOfTheInfinite", "Assets", "Monsters");
                if (Directory.Exists(candidate)) return candidate;
            }
            return null;
        }

        /// <summary>The window surface the agents read; nothing else is used.</summary>
        private sealed class PromptWindow(SimulationView view, IReadOnlyList<string> monsters) : IMainWindow
        {
            public IReadOnlyDictionary<string, List<string>> ImageMap { get; } = new Dictionary<string, List<string>>();
            public IReadOnlyList<string> MonsterImageNames { get; } = monsters;
            public IReadOnlyList<string> RandomMonsterImages { get; } = [];

            public Task<IMainMenu> SetMainMenu() => throw new NotSupportedException();
            public Task<INewGame> SetNewGame() => throw new NotSupportedException();
            public Task<IStartGame> SetStartGame(SaveGame currentGame) => Task.FromResult<IStartGame>(view);
            public Task<IBootStrapLoading> SetBootStrapLoading() => throw new NotSupportedException();
            public Task<IDownloadDefaultModel> SetDownloadDefaultModel() => throw new NotSupportedException();

            public void ShutDown() { }
            public void StartAmbientMusic() { }
            public void SetMusicVolume(float volume) { }
            public void SetEffectsVolume(float volume) { }

            public Task<bool> ShowDialog(string? title, string message, DialogOptions options) => Task.FromResult(true);
        }
    }
}
