namespace PathOfTheInfiniteCore.Interaction
{
    public sealed record ShopItemSpec(string Name, int Cost, string? Description = null);

    public sealed record ShopSpec(string Name, List<ShopItemSpec> Items);
}
