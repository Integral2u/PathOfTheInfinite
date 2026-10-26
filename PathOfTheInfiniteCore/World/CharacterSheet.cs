namespace PathOfTheInfiniteCore.World;

public sealed class ActiveBuff
{
    public required string Source { get; init; }
    public required string Stat { get; init; }
    public required int Amount { get; init; }
    public int TurnsRemaining { get; set; }
}

public sealed class ConsumedItem
{
    public required string Name { get; init; }
    public int TurnsRemaining { get; set; }
}

public sealed class CharacterSheet
{
    public bool EditMode { get; set; }
    public required int Level { get; set; }
    public int MaxValue => 50 + (Level * 6);
    public required string Name { get; set; }
    public required CharacterArchetype Class { get; set; }
    public required Gender Gender { get; set; }
    public Dictionary<string, int> Stats { get; init; } = [];
    public HashSet<string> Abilities { get; init; } = [];
    public List<InventoryItem> Inventory { get; init; } = [];
    public List<ActiveBuff> ActiveBuffs { get; init; } = [];
    public List<ConsumedItem> ConsumedItems { get; init; } = [];
    public int ImageSetVariant { get; set; } = 1;
    public int BaseHealth { get; set; }
    public int Health { get => GetStat(nameof(Health)); set => SetStat(nameof(Health), Math.Clamp(value, 0, EditMode ? BaseHealth = value : MaxFor(nameof(Health)))); }
    public int BaseSkill { get; set; }
    public int Skill { get => GetStat(nameof(Skill)); set => SetStat(nameof(Skill), Math.Clamp(value, 0, EditMode ? BaseSkill = value : MaxFor(nameof(Skill)))); }
    public int BaseStamina { get; set; }
    public int Stamina { get => GetStat(nameof(Stamina)); set => SetStat(nameof(Stamina), Math.Clamp(value, 0, EditMode ? BaseStamina = value : MaxFor(nameof(Stamina)))); }
    public int BaseLuck { get; set; }
    public int Luck { get => GetStat(nameof(Luck)); set => SetStat(nameof(Luck), Math.Clamp(value, 0, EditMode ? BaseLuck = value : MaxFor(nameof(Luck)))); }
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

    public void ApplyBuff(string source, string stat, int amount, int turns)
    {
        if (amount == 0 || turns <= 0) return;

        var normalized = stat.ToLowerInvariant();
        var current = GetStat(normalized);
        var applied = Math.Clamp(amount, 0, MaxValue - current);
        if (applied == 0) return;

        ActiveBuffs.Add(new ActiveBuff
        {
            Source = source,
            Stat = normalized,
            Amount = applied,
            TurnsRemaining = turns
        });
        SetStat(normalized, current + applied);
    }

    public void ClearActiveBuffs()
    {
        foreach (var buff in ActiveBuffs)
            SetStat(buff.Stat, GetStat(buff.Stat) - buff.Amount);

        ActiveBuffs.Clear();
    }

    public void TickBuffs()
    {
        for (var i = ActiveBuffs.Count - 1; i >= 0; i--)
        {
            var buff = ActiveBuffs[i];
            buff.TurnsRemaining--;
            if (buff.TurnsRemaining > 0) continue;

            ActiveBuffs.RemoveAt(i);
            SetStat(buff.Stat, GetStat(buff.Stat) - buff.Amount);
        }

        for (var i = ConsumedItems.Count - 1; i >= 0; i--)
        {
            var consumed = ConsumedItems[i];
            consumed.TurnsRemaining--;
            if (consumed.TurnsRemaining > 0) continue;

            var item = Inventory.FirstOrDefault(existing =>
                existing.Name.Equals(consumed.Name, StringComparison.InvariantCultureIgnoreCase));
            if (item is not null)
                Inventory.Remove(item);

            ConsumedItems.RemoveAt(i);
        }
    }

    private int MaxFor(string stat)
    {
        var baseValue = stat.ToLowerInvariant() switch
        {
            "health" => BaseHealth,
            "skill" => BaseSkill,
            "stamina" => BaseStamina,
            "luck" => BaseLuck,
            _ => MaxValue
        };
        var buffed = ActiveBuffs
            .Where(b => b.Stat.Equals(stat, StringComparison.OrdinalIgnoreCase))
            .Sum(b => b.Amount);
        return Math.Clamp(baseValue + buffed, 0, MaxValue);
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
        name = name.ToLowerInvariant();
        value = name == nameof(Gold).ToLowerInvariant()
            ? Math.Max(0, value)
            : Math.Clamp(value, 0, MaxValue);
        if (!Stats.TryAdd(name, value)) Stats[name] = value;
    }

    public override string ToString() =>
        $"{Name} — HP {Health}/{MaxValue}, Stats: [{string.Join(", ", Stats.Select(kv => $"{kv.Key}={kv.Value}"))}], " +
        $"Abilities: [{string.Join(", ", Abilities)}], Inventory: [{string.Join(", ", Inventory)}]";
}
