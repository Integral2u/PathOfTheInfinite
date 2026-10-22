using SharpMind.Inference;
namespace PathOfTheInfiniteCore
{
    public class AgentOptions : IEquatable<AgentOptions>
    {
        public string? ModelPath { get; set; }
        public int MaxToolCallsPerTurn { get; set; }
        public SamplingConfig Sampling { get; set; } = SamplingConfig.Llama3Chat;
        public GenerationConfig Generation { get; set; } = GenerationConfig.Default;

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
                MaxToolCallsPerTurn = 40,
                Sampling = SamplingConfig.Creative,
                Generation = GenerationConfig.Default
            },
            AgentTypes.CheckNarrator => new AgentOptions()
            {
                ModelPath = modelPath,
                MaxToolCallsPerTurn = 0,
                Sampling = SamplingConfig.Creative,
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

            return ModelPath == other.ModelPath && MaxToolCallsPerTurn == other.MaxToolCallsPerTurn && Sampling == other.Sampling && Generation == other.Generation;
        }

        // 2. Override the standard Object.Equals
        public override bool Equals(object? obj) => Equals(obj as AgentOptions);
        public override int GetHashCode() => HashCode.Combine(ModelPath, MaxToolCallsPerTurn, Sampling, Generation);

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
