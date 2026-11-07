namespace PathOfTheInfiniteCore.Interaction
{
    public enum TurnRule
    {
        Never,
        Always,
        OnSuccess,
        OnFailure
    }

    public enum ConsumeScope
    {
        None,
        ChoiceSet,
        Book
    }

    public sealed record ActionRule(
        ActionType Type,
        TurnRule Turn,
        ConsumeScope Consume,
        bool StartsPendingBattle,
        bool CanResolvePendingBattle,
        bool CreatesStoryPage,
        string PromptHint);

    public static class ChoiceRules
    {
        public static readonly IReadOnlyDictionary<ActionType, ActionRule> Actions =
            new Dictionary<ActionType, ActionRule>
            {
                [ActionType.Story] = new(
                    ActionType.Story,
                    TurnRule.Always,
                    ConsumeScope.ChoiceSet,
                    StartsPendingBattle: false,
                    CanResolvePendingBattle: false,
                    CreatesStoryPage: true,
                    PromptHint: "A narrated action or dialogue choice. Inactive while a battle is pending."),

                [ActionType.Check] = new(
                    ActionType.Check,
                    TurnRule.OnSuccess,
                    ConsumeScope.ChoiceSet,
                    StartsPendingBattle: false,
                    CanResolvePendingBattle: true,
                    CreatesStoryPage: true,
                    PromptHint: "A skill, ability, or stat test. One attempt; consumes a turn only on success."),

                [ActionType.Chance] = new(
                    ActionType.Chance,
                    TurnRule.Never,
                    ConsumeScope.ChoiceSet,
                    StartsPendingBattle: false,
                    CanResolvePendingBattle: false,
                    CreatesStoryPage: false,
                    PromptHint: "A dice game: reward, trap, or contest. It does not consume a story turn."),

                [ActionType.Battle] = new(
                    ActionType.Battle,
                    TurnRule.Never,
                    ConsumeScope.ChoiceSet,
                    StartsPendingBattle: true,
                    CanResolvePendingBattle: true,
                    CreatesStoryPage: false,
                    PromptHint: "A real fight. It does not consume a turn or write the next scene; after it, present choices including Continue."),

                [ActionType.Shop] = new(
                    ActionType.Shop,
                    TurnRule.Never,
                    ConsumeScope.None,
                    StartsPendingBattle: false,
                    CanResolvePendingBattle: false,
                    CreatesStoryPage: false,
                    PromptHint: "A side visit. It does not consume a turn and can be revisited."),

                [ActionType.End] = new(
                    ActionType.End,
                    TurnRule.Always,
                    ConsumeScope.Book,
                    StartsPendingBattle: false,
                    CanResolvePendingBattle: false,
                    CreatesStoryPage: true,
                    PromptHint: "A final ending choice. Ends the book.")
            };

        public static ActionRule For(ActionType type) => Actions[type];

        public static bool CanCoexist(ActionType first, ActionType second)
            => !(first == ActionType.Battle && second == ActionType.Chance)
                && !(first == ActionType.Chance && second == ActionType.Battle);

        public const string PromptSummary =
            "Story and end actions always consume a turn. Checks consume a turn only on success. " +
            "Battle, chance, and shop actions do not consume a turn. Only shops are revisitable. " +
            "While a battle is pending, only battle and check options that can resolve it remain active; story, chance, shop, and end options are inactive. " +
            "A battle option starts an encounter that stays pending until fought or negated. " +
            "A battle never writes the next scene; after it, present 2-4 choices including Continue and at least one non-combat alternative. Never present only Continue. " +
            "Every choice set must offer 2-4 distinct options, preferably 3; never present a single option or only a battle. " +
            "Never offer a chance in the same choice set as a battle. Chests/treasure use chance reward actions; traps use chance trap actions; opposed games use chance contest actions.";
    }
}
