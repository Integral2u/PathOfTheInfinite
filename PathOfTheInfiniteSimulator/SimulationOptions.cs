using PathOfTheInfiniteCore.World;
using SharpMind.Inference.Chat;

namespace PathOfTheInfiniteSimulator
{
    public enum SimulationStrategy
    {
        Balanced,
        Random,
        First,
        Last,
        Safe,
        Combat
    }

    public sealed record SimulationOptions
    {
        public int Books { get; init; } = 3;
        public int Seed { get; init; } = 42;
        public int MaxChoices { get; init; } = 500;
        public int MaxTurns { get; init; }
        public int MaxNewTokens { get; init; }
        public TimeSpan Timeout { get; init; } = TimeSpan.FromMinutes(10);
        public SimulationStrategy Strategy { get; init; } = SimulationStrategy.Balanced;
        public string? ModelPath { get; init; }
        public string? OutputPath { get; init; }
        public string? CharacterClass { get; init; }
        public bool UseLuck { get; init; }
        public bool BuyFromShops { get; init; }
        public bool Quiet { get; init; }
        public bool ShowHelp { get; init; }
        public bool MinimalPrompts { get; init; }
        public bool Deterministic { get; init; }
        public ToolCallRecoveryMode ToolRecovery { get; init; } = ToolCallRecoveryMode.Lenient;

        /// <summary>Dev-only: write the agents' exact system prompts to this folder and exit.</summary>
        public string? DumpPromptsPath { get; init; }
        /// <summary>Hero name used in the dumped prompts (defaults to Kaelen).</summary>
        public string? HeroName { get; init; }
        /// <summary>Folder of monster images whose names seed the DM's image rule.</summary>
        public string? MonsterAssets { get; init; }
        /// <summary>Tool-call contract the dumped prompts teach (defaults to Qwen).</summary>
        public ToolCallFormat ToolFormat { get; init; } = ToolCallFormat.Qwen;

        public bool IsRealModel => !string.IsNullOrWhiteSpace(ModelPath);

        public const string Usage = """
            Path of the Infinite simulator

            Usage:
              dotnet run --project PathOfTheInfiniteSimulator -- [options]

            Options:
              --books <n>            Books to complete before stopping (default 3)
              --seed <n>             Deterministic RNG seed (default 42)
              --strategy <name>      balanced, random, first, last, safe, combat (default balanced)
              --class <name>         barbarian, knight, theif, wizard (default seeded choice)
              --max-choices <n>      Safety limit across the run (default 500)
              --max-turns <n>        Force a test completion after this many turns (default off)
              --max-new-tokens <n>   Override each agent's generation limit (default per-agent)
              --timeout-minutes <n>  Wall-clock limit (default 10)
              --luck                 Spend luck on the first battle round / chance roll
              --shop-buy             Buy one affordable item when entering a shop
              --model <path>         Load a real model and run every agent with it
              --out <path>           Write the full JSON report
              --quiet                Only print the final summary
              --minimal-prompts      Use SharpMind's default agent prompt rules
              --deterministic        Greedy sampling for every agent (repeatable comparisons)
              --tool-recovery <mode> strict, lenient (default), or loose tool-call recovery
              --dump-prompts <dir>   Write the agents' exact system prompts and exit
              --hero-name <name>     Hero name for --dump-prompts (default Kaelen)
              --monster-assets <dir> Monster image folder for --dump-prompts
              --tool-format <name>   Tool contract for --dump-prompts (default qwen)
              --help                 Show this help
            """;

        public static SimulationOptions Parse(string[] args)
        {
            var options = new SimulationOptions();
            for (var i = 0; i < args.Length; i++)
            {
                var arg = args[i];
                switch (arg)
                {
                    case "--help":
                    case "-h":
                        options = options with { ShowHelp = true };
                        break;
                    case "--books":
                        options = options with { Books = ParseInt(NextValue(args, ref i, arg), arg) };
                        break;
                    case "--seed":
                        options = options with { Seed = ParseInt(NextValue(args, ref i, arg), arg) };
                        break;
                    case "--max-choices":
                        options = options with { MaxChoices = ParseInt(NextValue(args, ref i, arg), arg) };
                        break;
                    case "--max-turns":
                        options = options with { MaxTurns = ParseInt(NextValue(args, ref i, arg), arg) };
                        break;
                    case "--max-new-tokens":
                        options = options with { MaxNewTokens = ParseInt(NextValue(args, ref i, arg), arg) };
                        break;
                    case "--timeout-minutes":
                        options = options with { Timeout = TimeSpan.FromMinutes(ParseDouble(NextValue(args, ref i, arg), arg)) };
                        break;
                    case "--strategy":
                        options = options with { Strategy = ParseStrategy(NextValue(args, ref i, arg)) };
                        break;
                    case "--class":
                        options = options with { CharacterClass = NextValue(args, ref i, arg) };
                        break;
                    case "--model":
                        options = options with { ModelPath = NextValue(args, ref i, arg) };
                        break;
                    case "--out":
                        options = options with { OutputPath = NextValue(args, ref i, arg) };
                        break;
                    case "--luck":
                        options = options with { UseLuck = true };
                        break;
                    case "--shop-buy":
                        options = options with { BuyFromShops = true };
                        break;
                    case "--quiet":
                        options = options with { Quiet = true };
                        break;
                    case "--minimal-prompts":
                        options = options with { MinimalPrompts = true };
                        break;
                    case "--deterministic":
                        options = options with { Deterministic = true };
                        break;
                    case "--tool-recovery":
                        options = options with { ToolRecovery = ParseRecovery(NextValue(args, ref i, arg)) };
                        break;
                    case "--dump-prompts":
                        options = options with { DumpPromptsPath = NextValue(args, ref i, arg) };
                        break;
                    case "--hero-name":
                        options = options with { HeroName = NextValue(args, ref i, arg) };
                        break;
                    case "--monster-assets":
                        options = options with { MonsterAssets = NextValue(args, ref i, arg) };
                        break;
                    case "--tool-format":
                        options = options with { ToolFormat = ParseToolFormat(NextValue(args, ref i, arg)) };
                        break;
                    default:
                        throw new ArgumentException($"Unknown option: {arg}");
                }
            }

            if (options.Books < 1) throw new ArgumentException("--books must be at least 1.");
            if (options.MaxChoices < 1) throw new ArgumentException("--max-choices must be at least 1.");
            if (options.MaxTurns < 0) throw new ArgumentException("--max-turns cannot be negative.");
            if (options.MaxNewTokens < 0) throw new ArgumentException("--max-new-tokens cannot be negative.");
            if (options.Timeout <= TimeSpan.Zero) throw new ArgumentException("--timeout-minutes must be positive.");
            if (!string.IsNullOrWhiteSpace(options.ModelPath) && !File.Exists(options.ModelPath))
                throw new ArgumentException($"Model file not found: {options.ModelPath}");
            if (!string.IsNullOrWhiteSpace(options.CharacterClass)
                && !Enum.TryParse<CharacterArchetype>(options.CharacterClass, true, out _))
            {
                throw new ArgumentException($"Unknown class: {options.CharacterClass}");
            }

            return options;
        }

        private static string NextValue(string[] args, ref int index, string option)
        {
            if (index + 1 >= args.Length)
                throw new ArgumentException($"Missing value for {option}.");
            return args[++index];
        }

        private static int ParseInt(string value, string option)
            => int.TryParse(value, out var result)
                ? result
                : throw new ArgumentException($"Invalid integer for {option}: {value}");

        private static double ParseDouble(string value, string option)
            => double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var result)
                ? result
                : throw new ArgumentException($"Invalid number for {option}: {value}");

        private static SimulationStrategy ParseStrategy(string value)
            => Enum.TryParse<SimulationStrategy>(value, true, out var result)
                ? result
                : throw new ArgumentException($"Unknown strategy: {value}");

        private static ToolCallRecoveryMode ParseRecovery(string value)
            => Enum.TryParse<ToolCallRecoveryMode>(value, true, out var result)
                ? result
                : throw new ArgumentException($"Unknown tool recovery mode: {value}");

        private static ToolCallFormat ParseToolFormat(string value)
            => Enum.TryParse<ToolCallFormat>(value, true, out var result)
                ? result
                : throw new ArgumentException($"Unknown tool format: {value}");
    }
}
