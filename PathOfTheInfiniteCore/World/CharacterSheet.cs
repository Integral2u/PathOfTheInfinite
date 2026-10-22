namespace PathOfTheInfiniteCore.World;
public sealed class CharacterSheet
{
    public bool EditMode { get; set; }
    public required int Level { get; set; }
    public int MaxValue => 50 + (Level * 6);
    public required string Name { get; set; }
    public required CharacterArchetype Class { get; set; }
    public required Gender Gender { get; set; }
    public Dictionary<string, int> Stats { get; init; } = [];
    public HashSet<string> Abilities { get; init; } = [];          // e.g. "Healing", "Stealth"
    public List<InventoryItem> Inventory { get; init; } = [];
    public int ImageSetVariant { get; set; } = 1;
    public int BaseHealth { get; set; } //initial condition
    public int Health { get => GetStat(nameof(Health)); set => SetStat(nameof(Health), Math.Clamp(value, 0, EditMode ? BaseHealth = value : BaseHealth)); }
    public int BaseSkill { get; set; } //initial condition
    public int Skill { get => GetStat(nameof(Skill)); set => SetStat(nameof(Skill), Math.Clamp(value, 0, EditMode ? BaseSkill = value : BaseSkill)); }
    public int BaseStamina { get; set; } //initial condition
    public int Stamina { get => GetStat(nameof(Stamina)); set => SetStat(nameof(Stamina), Math.Clamp(value, 0, EditMode ? BaseStamina = value : BaseStamina)); }
    public int BaseLuck { get; set; } //initial condition
    public int Luck { get => GetStat(nameof(Luck)); set => SetStat(nameof(Luck), Math.Clamp(value, 0, EditMode ? BaseLuck = value : BaseLuck)); }
    public int Gold { get => GetStat(nameof(Gold)); set => SetStat(nameof(Gold), value); }

    public void CommitBaseStats()
    {
        BaseHealth = Health;
        BaseSkill = Skill;
        BaseStamina = Stamina;
        BaseLuck = Luck;
    }

    public void ResetBaseStata()
    {
        var mode = EditMode;
        EditMode = true;
        SetStat(nameof(Health), BaseHealth);
        SetStat(nameof(Skill), BaseSkill);
        SetStat(nameof(Stamina), BaseStamina);
        SetStat(nameof(Luck), BaseLuck);
        EditMode = mode;
    }
    public bool HasAbility(string ability) => Abilities.Contains(ability.ToLowerInvariant());
    public void AddAbility(string ability)
    {
        ability = ability.ToLowerInvariant();
        if (Abilities.Contains(ability)) return;
        Abilities.Add(ability);
    }
    public bool HasItem(string item) => Inventory.Any(p => p.Name.Equals(item, StringComparison.InvariantCultureIgnoreCase));
    public int GetStat(string name) => Stats.GetValueOrDefault(name.ToLowerInvariant(), 0);
    public void SetStat(string name, int value)
    {
        value = Math.Clamp(value, 0, MaxValue);
        name = name.ToLowerInvariant();
        if (!Stats.TryAdd(name, value)) Stats[name] = value;
    }

    public override string ToString() =>
        $"{Name} — HP {Health}/{MaxValue}, Stats: [{string.Join(", ", Stats.Select(kv => $"{kv.Key}={kv.Value}"))}], " +
        $"Abilities: [{string.Join(", ", Abilities)}], Inventory: [{string.Join(", ", Inventory)}]";
}
