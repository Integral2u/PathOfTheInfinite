namespace PathOfTheInfiniteCore.Interaction
{
    public sealed record EnemySpec(
        string Name,
        string Type = "humanoid",
        int? Stamina = null,
        int? Skill = null,
        string? Image = null);
}
