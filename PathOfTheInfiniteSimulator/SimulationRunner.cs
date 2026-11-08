using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.Agents;
using PathOfTheInfiniteCore.States;
using SharpMind.Inference;
using System.Diagnostics;

namespace PathOfTheInfiniteSimulator
{
    public static class SimulationRunner
    {
        public static async Task<SimulationReport> RunAsync(SimulationOptions options)
        {
            var stopwatch = Stopwatch.StartNew();
            using var cts = new CancellationTokenSource(options.Timeout);
            var rng = new Random(options.Seed);
            var sheet = SimulationCharacter.Create(options, rng);
            var save = new SaveGame
            {
                CharacterSheet = sheet,
                Seed = options.Seed,
                SuppressSaving = true
            };

            GameEngine.DesignMode = !options.IsRealModel;
            AgentBuilders.MinimalPrompts = options.MinimalPrompts;
            var view = new SimulationView(save, options, cts);
            var window = new SimulationWindow(view);
            using var engine = new GameEngine(window);

            if (options.IsRealModel)
            {
                var modelPath = Path.GetFullPath(options.ModelPath!);
                var settings = AppSettings.Load();
                foreach (var agentType in Enum.GetValues<AgentTypes>())
                {
                    var agent = AgentOptions.GetDefaultFor(agentType, modelPath);
                    agent.ToolCallRecovery = options.ToolRecovery;
                    if (options.Deterministic)
                        agent.Sampling = SamplingConfig.Greedy;
                    if (options.MaxNewTokens > 0)
                        agent.Generation = agent.Generation with { MaxNewTokens = options.MaxNewTokens };
                    settings.SetAgentOptions(agentType, agent);
                }
                engine.ConfigureForSimulation(settings);

                if (!options.Quiet)
                    Console.WriteLine($"Loading model: {modelPath}");

                try
                {
                    var progress = new Progress<float>(p =>
                    {
                        if (options.Quiet) return;
                        var percent = Math.Clamp((int)(p * 100), 0, 100);
                        Console.Write($"\rLoading model... {percent,3}%");
                    });
                    if (!engine.LoadModelsForSimulation(progress, cts.Token, out var errors))
                    {
                        if (!options.Quiet) Console.WriteLine();
                        view.Abort($"model load failed: {string.Join(" | ", errors)}");
                    }
                    else if (!options.Quiet)
                    {
                        Console.WriteLine($"\rLoaded {engine.Models.Count} model(s).          ");
                    }
                }
                catch (OperationCanceledException)
                {
                    view.Abort("timeout while loading model");
                }
                catch (Exception ex)
                {
                    view.Abort($"model load error: {ex.Message}");
                }
            }

            StoryEngine? story = null;
            if (view.AbortReason is null)
            {
                story = new StoryEngine(window, engine, view, save, cts);
                story.SkipWarmup = options.IsRealModel;
                view.Story = story;
                if (!options.Quiet)
                    story.Trace = message => Console.WriteLine($"[{stopwatch.Elapsed.ToString(@"mm\:ss")}] {message}");
                try
                {
                    await story.Start();
                }
                catch (OperationCanceledException)
                {
                    if (view.AbortReason is null)
                        view.Abort(stopwatch.Elapsed >= options.Timeout ? "timeout" : "simulation cancelled");
                }
                catch (Exception ex)
                {
                    view.Abort($"story engine error: {ex.GetType().Name}: {ex.Message}");
                }
            }

            stopwatch.Stop();
            if (view.BooksCompleted < options.Books && view.AbortReason is null)
            {
                view.Abort(stopwatch.Elapsed >= options.Timeout
                    ? "timeout"
                    : "story ended before the target number of books");
            }

            var report = view.BuildReport(stopwatch.Elapsed);
            if (story is not null)
                await story.DisposeAsync();

            return report;
        }

        public static void PrintSummary(SimulationReport report)
        {
            Console.WriteLine();
            Console.WriteLine($"Mode: {report.Mode}{(report.Model is null ? string.Empty : $" ({Path.GetFileName(report.Model)})")} | seed {report.Seed} | strategy {report.Strategy}{(report.Deterministic ? " | greedy" : string.Empty)}");
            var successRate = report.Books.Count == 0 ? 0 : (double)report.Books.Count(book => book.Success) / report.Books.Count * 100;
            Console.WriteLine($"Books: {report.CompletedBooks}/{report.TargetBooks} | success {report.Books.Count(book => book.Success)} ({successRate:F0}%) | failures {report.TotalFailures} | deaths {report.TotalDeaths}");
            Console.WriteLine($"Turns avg: {report.AverageTurns:F1} | choices: {report.TotalChoices} | battles: {report.TotalBattles} ({report.TotalBattlesWon} won) | health alerts: {report.HealthAlerts}");
            Console.WriteLine($"Agent turns: {report.AgentTurns} | tool calls: {report.AgentToolCalls} | fallback choice sets: {report.FallbackChoiceSets} | recovery: {report.ToolRecovery}");
            Console.WriteLine($"Raw choice sets: {report.RawChoiceSets} | under 2 options: {report.RawSingleOptionSets} | no options: {report.RawEmptyChoiceSets} | no tool call: {report.ChoiceSetsWithoutToolCall}");
            Console.WriteLine($"Prompted-choice retries: {report.PromptedChoiceRetries} | recovered: {report.PromptedChoiceSuccesses}");
            Console.WriteLine($"Elapsed: {report.ElapsedSeconds:F1}s");
            if (!report.Completed)
                Console.WriteLine($"Incomplete: {report.AbortReason}");
        }
    }
}
