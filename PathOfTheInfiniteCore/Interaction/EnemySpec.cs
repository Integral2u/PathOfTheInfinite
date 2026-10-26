namespace PathOfTheInfiniteCore.Interaction
{
    public sealed record EnemySpec(
        string Name,
        string Type = "humanoid",
        string? Image = null);
}
