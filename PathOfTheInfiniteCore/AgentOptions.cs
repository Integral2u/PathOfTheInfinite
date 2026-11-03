using SharpMind.Inference;
using SharpMind.Inference.Chat;
namespace PathOfTheInfiniteCore
{
    public class AgentOptions : IEquatable<AgentOptions>
    {
        /// <summary>
        /// Upper bound for an agent that must emit a valid tool call. Saved
        /// settings may still carry a creative temperature; the session clamps
        /// it so a tool name and its JSON shape stay stable. Measured on
        /// Qwen2.5-1.5B/3B: greedy (0.0) produced clean multi-line choices
        /// every time, while 0.4 sometimes comma-joined two choices into one.
        /// </summary>
        public const float MaxToolCallingTemperature = 0.2f;

        public string? ModelPath { get; set; }
        public int MaxTokens { get; set; } = 4096;
        public int MaxToolCallsPerTurn { get; set; }
        public SamplingConfig Sampling { get; set; } = SamplingConfig.Llama3Chat;
        public GenerationConfig Generation { get; set; } = GenerationConfig.Default;
        /// <summary>
        /// Structural tool-call recovery policy. Lenient is the default; Strict
        /// accepts only the model's native call format, and Loose adds
        /// unique-best fuzzy matching for tool and argument names. Not exposed
        /// in the game UI; edit the agent entry in the settings file to opt in.
        /// </summary>
        public ToolCallRecoveryMode ToolCallRecovery { get; set; } = ToolCallRecoveryMode.Lenient;

        /// <summary>
        /// Gets defaults for differnet agents, this is a prime vector for improving output.
        /// </summary>
        /// <param name="agentType">Agent type required</param>
        /// <param name="modelPath">Agents model file</param>
        /// <returns></returns>
        public static AgentOptions GetDefaultFor(AgentTypes agentType, string? modelPath) => agentType switch
        {
            AgentTypes.StoryArcWriter => new AgentOptions()
            {
                ModelPath = modelPath,
                MaxToolCallsPerTurn = 0,
                Sampling = SamplingConfig.Creative,
                Generation = GenerationConfig.Default
            },
            AgentTypes.DungeonMaster => new AgentOptions()
            {
                ModelPath = modelPath,
                MaxToolCallsPerTurn = 8,
                Sampling = SamplingConfig.ToolCalling,
                Generation = GenerationConfig.Default
            },
            AgentTypes.BattleNarrator => new AgentOptions()
            {
                ModelPath = modelPath,
                MaxToolCallsPerTurn = 0,
                Sampling = SamplingConfig.Creative,
                Generation = GenerationConfig.Default
            },
            AgentTypes.Compactor => new AgentOptions()
            {
                ModelPath = modelPath,
                MaxToolCallsPerTurn = 0,
                Sampling = SamplingConfig.Greedy,
                Generation = GenerationConfig.Default
            },
            _ => new AgentOptions()
            {
                ModelPath = modelPath,
                MaxToolCallsPerTurn = 0,
                Sampling = SamplingConfig.Creative,
                Generation = GenerationConfig.Default
            },
        };

        public bool Equals(AgentOptions? other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true; // Optimization

            return ModelPath == other.ModelPath && MaxTokens == other.MaxTokens && MaxToolCallsPerTurn == other.MaxToolCallsPerTurn && Sampling == other.Sampling && Generation == other.Generation && ToolCallRecovery == other.ToolCallRecovery;
        }

        // 2. Override the standard Object.Equals
        public override bool Equals(object? obj) => Equals(obj as AgentOptions);
        public override int GetHashCode() => HashCode.Combine(ModelPath, MaxTokens, MaxToolCallsPerTurn, Sampling, Generation, ToolCallRecovery);

        // 4. Overload the == operator
        public static bool operator ==(AgentOptions? left, AgentOptions? right)
        {
            if (left is null) return right is null;
            return left.Equals(right);
        }

        // 5. Overload the != operator
        public static bool operator !=(AgentOptions? left, AgentOptions? right) => !(left == right);
    }
}
