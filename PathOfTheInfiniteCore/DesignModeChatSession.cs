using PathOfTheInfiniteCore.Agents;
using SharpMind.Inference.Chat;
using SharpMind.Inference.Chat.PromptFormatters;
using SharpMind.Model;
using SharpMind.Tokenization;
using System.Text.Json.Nodes;

namespace PathOfTheInfiniteCore
{
    public class DesignModeChatSession : IChatSession
    {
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
        public Func<string, JsonObject, CancellationToken, Task<ToolRequestResult>>? ProcessToolRequest { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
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

        public Tokenizer Tokenizer => throw new NotImplementedException();

        public Transformer Model => throw new NotImplementedException();

        private List<ChatMessage> ChatHistory = [];
        public IReadOnlyList<ChatMessage> History => [.. ChatHistory];

        public IChatPromptFormatter? Formatter => null;

        public int MaxToolCallsPerTurn { get; set; } = 4;

        public void AddMessage(ChatRole role, string content) => AddMessage(new ChatMessage() { Content = content, Role = role, Name = UserName });

        public void AddMessage(ChatMessage message) => ChatHistory.Add(message);

        public void ClearHistory() => ChatHistory.Clear();

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        public string GetFormattedPrompt() => string.Empty;



        public ChatSessionSnapshot GetSnapshot() => new() { History = ChatHistory };

        public void InitializeChat(IProgress<float>? progress = null) => progress?.Report(1f);

        public void Interrupt() { }

        public void LoadSnapshot(ChatSessionSnapshot snapshot) => ChatHistory = snapshot.History;

        public void ResetCaches() { }

        public Task<ChatMessage[]> StartChatAsync(Func<Task<ChatMessage>> prompt, Action<ChatStreamEntry> response, CancellationToken token = default) => StartChatAsync(() => prompt().GetAwaiter().GetResult(), response, token);

        public Task<ChatMessage[]> StartChatAsync(Func<ChatMessage> prompt, Action<ChatStreamEntry> response, CancellationToken token = default)
        {
            var input = prompt();
            string content = string.Empty;
            switch (AgentWriter)
            {
                case AgentTypes.StoryArcWriter:
                    content = "Somthing happend presenting choices";
                    foreach (char c in content)
                    {
                        response(new ChatStreamEntry
                        {
                            Status = ChatStatus.Responding,
                            Token = c.ToString(),
                            IsComplete = false
                        });
                    }
                    //Hand off to dungen master, we dont actually want the response just the tool call it will make base in sitution
                    StoryEngine.GetDungeonMaster(false).StartChatAsync(()=>content, (_) => { }, token);

                    response(new ChatStreamEntry
                    {
                        Status = ChatStatus.Complete,
                        Token = null,
                        IsComplete = true
                    });

                    return Task.FromResult(new[]
                    {
                        new ChatMessage { Role = ChatRole.User, Content = input.Content },
                        new ChatMessage { Role = ChatRole.Agent, Content = content }
                    });
                case AgentTypes.DungeonMaster:
                    //Call the CheckNarratorr for ideas for choiced to appent to the prompt, these would be abilites or inventory items related to the prompt
                    //Dungeon master should read the scence + CheckNarrator addition prompt and provide options to move forward, enter the cave, go left, battle
                    //The dungem master should be calling a tool provide_choices which essentually will result in the next users prompt to the storyarcwriter.
                    break;
                case AgentTypes.CheckNarrator:
                    //read the prompt and return a few relevent options to the DungeonMaster
                    break;
                case AgentTypes.BattleNarrator:
                    //used exclusivly in battles for round commentary
                    break;
                default: throw new NotImplementedException();
            }
            throw new NotImplementedException();
        }

        public Task<ChatMessage[]> StartChatAsync(Func<Task<string>> prompt, Action<string> response, CancellationToken token = default)
        => StartChatAsync(() => prompt().GetAwaiter().GetResult(), response, token);

        public Task<ChatMessage[]> StartChatAsync(Func<string> prompt, Action<string> response, CancellationToken token = default)
        => StartChatAsync(
                () => new ChatMessage { Content = prompt(), Role = ChatRole.User, Name = UserName },
                e => { if (e.Token is { Length: > 0 } t) response(t); },
                token);

        public async IAsyncEnumerable<ChatStreamEntry> GetResponseStreamAsync(string userInput, ChatArtifact[]? artifacts = null, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
        {
            await Task.CompletedTask;
            yield break;
        }

        public async Task WarmupPrefillAsync(){}
    }
}