namespace PathOfTheInfiniteCore.World;

public sealed class EnemySheet
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = "humanoid";
    public string? Image { get; set; }
    public int Skill { get; set; }
    public int Stamina { get; set; }
    public int StartSkill { get; set; }
    public int StartStamina { get; set; }
}
