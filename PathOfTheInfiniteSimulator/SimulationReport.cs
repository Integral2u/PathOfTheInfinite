namespace PathOfTheInfiniteSimulator
{
    public sealed record SimulationBookResult(
        int Book,
        string Outcome,
        bool Success,
        int Turns,
        int Choices,
        int Battles,
        int BattlesWon,
        int Chances,
        int Shops,
        int BonusPoints,
        int BonusRoll,
        bool BonusAbility,
        int Health,
        int Skill,
        int Stamina,
        int Luck,
        int Gold,
        int InventoryCount);

    public sealed record SimulationCharacterState(
        int Level,
        int Health,
        int Skill,
        int Stamina,
        int Luck,
        int Gold,
        int InventoryCount,
        IReadOnlyList<string> Abilities);

    public sealed class SimulationReport
    {
        public string Mode { get; init; } = "design";
        public string? Model { get; init; }
        public int Seed { get; init; }
        public string Strategy { get; init; } = string.Empty;
        public string ToolRecovery { get; init; } = "lenient";
        public bool Deterministic { get; init; }
        public int TargetBooks { get; init; }
        public int CompletedBooks { get; init; }
        public bool Completed { get; init; }
        public string? AbortReason { get; init; }
        public double ElapsedSeconds { get; init; }
        public int TotalChoices { get; init; }
        public int TotalBattles { get; init; }
        public int TotalBattlesWon { get; init; }
        public int TotalFailures { get; init; }
        public int TotalDeaths { get; init; }
        public int HealthAlerts { get; init; }
        public int AgentTurns { get; init; }
        public int AgentToolCalls { get; init; }
        public int FallbackChoiceSets { get; init; }
        public double AverageTurns { get; init; }
        public string Prologue { get; init; } = string.Empty;
        public int PrologueWordCount { get; init; }
        public IReadOnlyList<int> SceneWordCounts { get; init; } = [];

        /// <summary>Option counts as the Dungeon Master returned them, before repair.</summary>
        public IReadOnlyList<int> RawChoiceOptionCounts { get; init; } = [];

        /// <summary>Option counts the player actually saw, after repair.</summary>
        public IReadOnlyList<int> ChoiceOptionCounts { get; init; } = [];

        public int RawChoiceSets { get; init; }
        public int RawSingleOptionSets { get; init; }
        public int RawEmptyChoiceSets { get; init; }
        public int ChoiceSetsWithoutToolCall { get; init; }
        public int PromptedChoiceRetries { get; init; }
        public int PromptedChoiceSuccesses { get; init; }
        public string Transcript { get; init; } = string.Empty;
        public SimulationCharacterState FinalCharacter { get; init; } = new(0, 0, 0, 0, 0, 0, 0, []);
        public IReadOnlyList<SimulationBookResult> Books { get; init; } = [];
    }
}
