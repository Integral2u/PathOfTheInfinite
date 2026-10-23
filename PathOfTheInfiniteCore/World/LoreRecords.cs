namespace PathOfTheInfiniteCore.World
{
    public sealed class BattleRecord
    {
        public string EnemyName { get; set; } = string.Empty;
        public string EnemyType { get; set; } = string.Empty;
        public int Stamina { get; set; }
        public int Skill { get; set; }
        public int DamageDealt { get; set; }
        public bool PlayerWon { get; set; }
        public int Turn { get; set; }
        public int Book { get; set; }
        public string? Image { get; set; }
    }

    public sealed class StorySegment
    {
        public string Text { get; set; } = string.Empty;
        public string Kind { get; set; } = "scene";
        public int Turn { get; set; }
        public int Book { get; set; }
    }

    public sealed class BookRecord
    {
        public int Number { get; set; }
        public string Outcome { get; set; } = string.Empty;
        public string Prologue { get; set; } = string.Empty;
        public List<StorySegment> Segments { get; set; } = [];
        public List<BattleRecord> Battles { get; set; } = [];
    }

    public sealed class CharacterSnapshot
    {
        public Dictionary<string, int> Stats { get; set; } = [];
        public int BaseHealth { get; set; }
        public int BaseSkill { get; set; }
        public int BaseStamina { get; set; }
        public int BaseLuck { get; set; }
        public List<string> Abilities { get; set; } = [];
    }
}
