using System.Text.Json.Serialization;

namespace PathOfTheInfiniteCore.Interaction
{
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
    [JsonDerivedType(typeof(StoryAction), "story")]
    [JsonDerivedType(typeof(CheckAction), "check")]
    [JsonDerivedType(typeof(ChanceAction), "chance")]
    [JsonDerivedType(typeof(BattleAction), "battle")]
    [JsonDerivedType(typeof(ShopAction), "shop")]
    [JsonDerivedType(typeof(EndAction), "end")]
    public abstract record ChoiceAction
    {
        public abstract ActionType Kind { get; }
    }

    public sealed record StoryAction(string? Hint = null) : ChoiceAction
    {
        public override ActionType Kind => ActionType.Story;
    }

    public sealed record CheckAction(string Stat, int Difficulty) : ChoiceAction
    {
        public override ActionType Kind => ActionType.Check;
    }

    public sealed record ChanceAction(ChanceGame Game) : ChoiceAction
    {
        public override ActionType Kind => ActionType.Chance;
    }

    public sealed record BattleAction(EnemySpec Enemy) : ChoiceAction
    {
        public override ActionType Kind => ActionType.Battle;
    }

    public sealed record ShopAction(ShopSpec Shop) : ChoiceAction
    {
        public override ActionType Kind => ActionType.Shop;
    }

    public sealed record EndAction(string Outcome) : ChoiceAction
    {
        public override ActionType Kind => ActionType.End;
    }
}
