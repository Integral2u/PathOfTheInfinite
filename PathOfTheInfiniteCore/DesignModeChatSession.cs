using PathOfTheInfiniteCore.Agents;
using SharpMind.Inference.Chat;
using SharpMind.Inference.Chat.PromptFormatters;
using SharpMind.Model;
using SharpMind.Tokenization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Nodes;

namespace PathOfTheInfiniteCore
{
    public class DesignModeChatSession : IChatSession
    {
        private readonly List<ChatMessage> _history = [];
        private int _resolveCount;
        private int _choiceSet;

        public DesignModeChatSession(AgentTypes agentWriter, StoryEngine storyEngine)
        {
            AgentWriter = agentWriter;
            StoryEngine = storyEngine;
        }

        public AgentTypes AgentWriter { get; }
        public StoryEngine StoryEngine { get; }
        public StoryArcWriterTools StoryArcWriterTools => StoryEngine.StoryArcWriterTools;
        public DungeonMasterTools DungeonMasterTools => StoryEngine.DungeonMasterTools;
        public BattleNarratorTools BattleNarratorTools => StoryEngine.BattleNarratorTools;
        public CheckNarratorTools CheckNarratorTools => StoryEngine.CheckNarratorTools;

        public int LastPrefillTokenCount => 0;
        public Func<string, JsonObject, CancellationToken, Task<ToolRequestResult>>? ProcessToolRequest { get; set; }
        public int MaxTokens { get; set; }
        public int MaxNewTokens { get; set; }
        public float Temperature { get; set; }
        public int TopK { get; set; }
        public float TopP { get; set; }
        public float RepetitionPenalty { get; set; }
        public int RepetitionWindow { get; set; }
        public IReadOnlyList<int>? StopTokenIds { get; set; }
        public IReadOnlyList<string>? StopStrings { get; set; }
        public Action<double>? PrefillProgress { get; set; }
        public string? Grammar { get; set; }
        public bool ShowThinking { get; set; }
        public bool EnableThinking { get; set; }
        public string UserName { get; set; } = "User";
        public float? TokensPerSecond => 0;
        public float? TimeToFirstToken => 0;
        public Tokenizer Tokenizer => throw new NotSupportedException("Design mode does not use a tokenizer.");
        public Transformer Model => throw new NotSupportedException("Design mode does not use a model.");
        public IReadOnlyList<ChatMessage> History => [.. _history];
        public IChatPromptFormatter? Formatter => null;
        public int MaxToolCallsPerTurn { get; set; } = 4;

        public void AddMessage(ChatRole role, string content) => AddMessage(new ChatMessage { Content = content, Role = role, Name = UserName });
        public void AddMessage(ChatMessage message) => _history.Add(message);
        public void ClearHistory() => _history.Clear();
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        public string GetFormattedPrompt() => string.Empty;
        public ChatSessionSnapshot GetSnapshot() => new() { History = [.. _history] };
        public void InitializeChat(IProgress<float>? progress = null) => progress?.Report(1f);
        public void Interrupt() { }
        public void LoadSnapshot(ChatSessionSnapshot snapshot)
        {
            _history.Clear();
            _history.AddRange(snapshot.History);
        }
        public void ResetCaches() { }
        public Task WarmupPrefillAsync() => Task.CompletedTask;

        public Task<ChatMessage[]> StartChatAsync(Func<Task<ChatMessage>> prompt, Action<ChatStreamEntry> response, CancellationToken token = default)
            => StartChatAsync(() => prompt().GetAwaiter().GetResult(), response, token);

        public async Task<ChatMessage[]> StartChatAsync(Func<ChatMessage> prompt, Action<ChatStreamEntry> response, CancellationToken token = default)
        {
            var input = prompt();
            var text = new StringBuilder();
            await foreach (var entry in GetResponseStreamAsync(input.Content, input.Artifacts, token))
            {
                response(entry);
                if (entry.Status == ChatStatus.Responding && entry.Token is { Length: > 0 } fragment)
                    text.Append(fragment);
            }
            return [.. _history];
        }

        public Task<ChatMessage[]> StartChatAsync(Func<Task<string>> prompt, Action<string> response, CancellationToken token = default)
            => StartChatAsync(() => prompt().GetAwaiter().GetResult(), response, token);

        public Task<ChatMessage[]> StartChatAsync(Func<string> prompt, Action<string> response, CancellationToken token = default)
            => StartChatAsync(
                () => new ChatMessage { Content = prompt(), Role = ChatRole.User, Name = UserName },
                e => { if (e.Token is { Length: > 0 } t) response(t); },
                token);

        public async IAsyncEnumerable<ChatStreamEntry> GetResponseStreamAsync(
            string userInput,
            ChatArtifact[]? artifacts = null,
            [EnumeratorCancellation] CancellationToken ct = default)
        {
            await Task.Yield();
            AddMessage(new ChatMessage { Role = ChatRole.User, Content = userInput, Name = UserName, Artifacts = artifacts });

            var phase = ReadPhase(userInput);
            if (TryBuildToolCall(phase, userInput, out var toolName, out var arguments))
            {
                foreach (var entry in StreamText(NarrationFor(phase)))
                    yield return entry;

                yield return new ChatStreamEntry
                {
                    Status = ChatStatus.ToolCall,
                    Token = toolName,
                    ToolCall = new JsonObject
                    {
                        ["tool"] = toolName,
                        ["arguments"] = arguments
                    },
                    IsComplete = true
                };
                yield break;
            }

            var prose = phase == "NARRATE"
                ? userInput.Contains("failure", StringComparison.OrdinalIgnoreCase)
                    ? "The attempt fails. The way is still blocked."
                    : "The attempt succeeds. The way opens."
                : ProseFor(phase);
            foreach (var entry in StreamText(prose))
                yield return entry;

            AddMessage(ChatRole.Agent, prose);
            yield return new ChatStreamEntry { Status = ChatStatus.Complete, IsComplete = true };
        }

        private static string ReadPhase(string input)
        {
            var start = input.IndexOf("[PHASE:", StringComparison.OrdinalIgnoreCase);
            if (start < 0) return string.Empty;
            start += "[PHASE:".Length;
            var end = input.IndexOf(']', start);
            return end > start ? input[start..end].Trim().ToUpperInvariant() : string.Empty;
        }

        private IEnumerable<ChatStreamEntry> StreamText(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) yield break;
            foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                yield return new ChatStreamEntry
                {
                    Status = ChatStatus.Responding,
                    Token = word + " ",
                    IsComplete = false
                };
            }
        }

        private string NarrationFor(string phase) => phase switch
        {
            "SCENE" => SceneProse(),
            "RESOLVE" => "You move carefully, and the way ahead is clear.",
            "NARRATE" => "The attempt succeeds, though not without cost.",
            "BATTLE" => "Steel meets claw. The exchange is brief and brutal.",
            _ => string.Empty
        };

        private string SceneProse() => (StoryEngine.SaveGame.Turn % 5) switch
        {
            0 => "The path splits three ways beyond a leaning sign. Low ground lies left, a ridge rises right, and a narrow trail runs between.",
            1 => "A goblin blocks the road, spear lowered. Behind it, the path narrows between mossy stones.",
            2 => "Lanterns and canvas stalls mark a market at the roadside. Beyond it, the road continues into the hills.",
            3 => "A chest waits in the hollow of a fallen tree, half-hidden by ferns.",
            4 => "Storm clouds gather over a narrow cave mouth. The road ahead is lost in rain.",
            _ => "The road bends onward."
        };

        private string ProseFor(string phase) => phase switch
        {
            "SCENE" => SceneProse(),
            "RESOLVE" => "You move carefully, and the way ahead is clear.",
            "NARRATE" => "The attempt succeeds, though not without cost. You steady yourself and look for the next way forward.",
            "BATTLE" => "Steel meets claw. The exchange is brief and brutal.",
            "REWARD" => "The path opens, and something within you sharpens.",
            _ when AgentWriter == AgentTypes.Compactor => "The story so far: the traveller approached the watchtower, overcame a guardian, and found a market beyond the ridge.",
            _ => "The scene shifts, and the next choice waits."
        };

        private bool TryBuildToolCall(string phase, string input, out string toolName, out JsonObject arguments)
        {
            toolName = string.Empty;
            arguments = [];

            switch (phase)
            {
                case "SUGGEST":
                    toolName = "suggest_options";
                    arguments = new JsonObject
                    {
                        ["ids"] = new JsonArray("use-rope", "steady-nerve"),
                        ["labels"] = new JsonArray("Use the rope to climb down", "Steady your nerve"),
                        ["actionTypes"] = new JsonArray("check", "chance"),
                        ["details"] = new JsonArray("Skill|8", "Luck|9")
                    };
                    return true;

                case "CHOOSE":
                    toolName = "present_choices";
                    var set = _choiceSet++;
                    var scenario = StoryEngine.SaveGame.Turn % 5;
                    var prompt = scenario switch
                    {
                        0 => "The path forks ahead. Which way do you go?",
                        1 => "The goblin blocks the road. What do you do?",
                        2 => "A market waits beside the road. What now?",
                        3 => "A chest sits in the hollow. What do you do?",
                        _ => "The storm is closing in. What do you do?"
                    };
                    var ids = new JsonArray();
                    var labels = new JsonArray();
                    var actionTypes = new JsonArray();
                    var details = new JsonArray();

                    void Add(string id, string label, string type, string detail = "")
                    {
                        ids.Add(id);
                        labels.Add(label);
                        actionTypes.Add(type);
                        details.Add(detail);
                    }

                    switch (scenario)
                    {
                        case 0:
                            Add($"left-{set}", "Take the left path", "story");
                            Add($"middle-{set}", "Take the middle path", "story");
                            Add($"right-{set}", "Take the right path", "story");
                            break;
                        case 1:
                            Add($"fight-{set}", "Fight the goblin", "battle", "Goblin|humanoid|12|4|Goblin");
                            if (!StoryEngine.SaveGame.UsedOneShotChoices.Contains("sneak"))
                                Add("sneak", "Sneak past", "chance", "contest|OutRollChallenger|2|3|Skill|Goblin|2");
                            Add($"talk-{set}", "Try to talk it down", "story");
                            break;
                        case 2:
                            Add($"market-{set}", "Visit the market", "shop", "Market|Rope:10;Magic Key:25;Potion of Grace:20;Torch:8;Lantern:20;Map Fragment:0");
                            Add($"road-{set}", "Continue along the road", "story");
                            break;
                        case 3:
                            Add($"chest-{set}", "Open the chest", "chance", "reward|ReachTarget|18|3|Luck");
                            Add($"leave-{set}", "Leave it and move on", "story");
                            break;
                        default:
                            Add($"cave-{set}", "Shelter in the cave", "story");
                            Add($"storm-{set}", "Push through the storm", "chance", "trap|ReachTarget|14|3|Stamina");
                            Add($"search-{set}", "Search for another way", "check", "Skill|10");
                            break;
                    }

                    arguments = new JsonObject
                    {
                        ["prompt"] = prompt,
                        ["ids"] = ids,
                        ["labels"] = labels,
                        ["actionTypes"] = actionTypes,
                        ["details"] = details
                    };
                    return true;

                case "RESOLVE":
                    _resolveCount++;
                    if (_resolveCount % 2 == 1)
                        return false;
                    toolName = "request_check";
                    arguments = new JsonObject
                    {
                        ["stat"] = "Skill",
                        ["difficulty"] = 9
                    };
                    return true;

                case "CONSEQUENCE":
                    var resultStart = input.IndexOf("Result:", StringComparison.OrdinalIgnoreCase);
                    var resultEnd = input.IndexOf("Turn context:", StringComparison.OrdinalIgnoreCase);
                    var resultText = resultStart >= 0 && resultEnd > resultStart
                        ? input[(resultStart + "Result:".Length)..resultEnd]
                        : input;
                    var justResolvedInteraction = resultText.Contains("defeated", StringComparison.OrdinalIgnoreCase)
                        || resultText.Contains("slain", StringComparison.OrdinalIgnoreCase)
                        || resultText.Contains("contest", StringComparison.OrdinalIgnoreCase)
                        || resultText.Contains("You leave", StringComparison.OrdinalIgnoreCase)
                        || resultText.Contains("success", StringComparison.OrdinalIgnoreCase)
                        || input.Contains("Player chose: Try to talk it down", StringComparison.OrdinalIgnoreCase);

                    if (input.Contains("[ENDING]", StringComparison.OrdinalIgnoreCase)
                        && StoryEngine.SaveGame.PendingBattle is null
                        && !justResolvedInteraction)
                    {
                        var outcome = StoryEngine.SaveGame.Books.Count % 2 == 0 ? "victory" : "death";
                        toolName = "end_adventure";
                        arguments = new JsonObject
                        {
                            ["outcome"] = outcome,
                            ["summary"] = $"The tale of {StoryEngine.SaveGame.CharacterSheet.Name} comes to a close."
                        };
                        return true;
                    }

                    var sneakResolved = input.Contains("Player chose: Sneak past", StringComparison.OrdinalIgnoreCase)
                        && (resultText.Contains("You win", StringComparison.OrdinalIgnoreCase)
                            || resultText.Contains("success", StringComparison.OrdinalIgnoreCase));
                    var talkResolved = input.Contains("Player chose: Try to talk it down", StringComparison.OrdinalIgnoreCase);

                    toolName = "relay_summary";
                    arguments = new JsonObject
                    {
                        ["summary"] = input.Contains("Player chose: Visit the market", StringComparison.OrdinalIgnoreCase)
                            ? "The traveller finished at the market and moved on."
                            : "The traveller pressed onward.",
                        ["gold"] = 5,
                        ["encounterResolved"] = sneakResolved || talkResolved
                    };
                    return true;

                case "RELAY":
                case "REWARD":
                    toolName = phase == "REWARD" ? "grant_reward" : "relay_summary";
                    arguments = phase == "REWARD"
                        ? new JsonObject { ["abilities"] = new JsonArray("Steady Nerve") }
                        : new JsonObject { ["summary"] = "The traveller presses on." };
                    return true;

                default:
                    return false;
            }
        }
    }
}
