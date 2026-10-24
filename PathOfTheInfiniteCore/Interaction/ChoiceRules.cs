namespace PathOfTheInfiniteCore.Interaction
{
    public sealed record ActionRule(
        ActionType Type,
        bool TakesTurn,
        bool Revisitable,
        bool OneShotPerBook,
        bool StartsPendingBattle,
        bool CreatesStoryPage,
        string PromptHint);

    public static class ChoiceRules
    {
        public static readonly IReadOnlyDictionary<ActionType, ActionRule> Actions =
            new Dictionary<ActionType, ActionRule>
            {
                [ActionType.Story] = new(
                    ActionType.Story,
                    TakesTurn: true,
                    Revisitable: false,
                    OneShotPerBook: true,
                    StartsPendingBattle: false,
                    CreatesStoryPage: true,
                    PromptHint: "A narrated action or dialogue choice."),

                [ActionType.Check] = new(
                    ActionType.Check,
                    TakesTurn: true,
                    Revisitable: false,
                    OneShotPerBook: true,
                    StartsPendingBattle: false,
                    CreatesStoryPage: true,
                    PromptHint: "A skill, ability, or stat check. One attempt."),

                [ActionType.Chance] = new(
                    ActionType.Chance,
                    TakesTurn: true,
                    Revisitable: false,
                    OneShotPerBook: true,
                    StartsPendingBattle: false,
                    CreatesStoryPage: false,
                    PromptHint: "A dice-based chance. Use reward for treasure, trap for hazards, contest for opposed games."),

                [ActionType.Battle] = new(
                    ActionType.Battle,
                    TakesTurn: true,
                    Revisitable: false,
                    OneShotPerBook: true,
                    StartsPendingBattle: true,
                    CreatesStoryPage: false,
                    PromptHint: "A real fight. It remains pending until won, lost, or negated."),

                [ActionType.Shop] = new(
                    ActionType.Shop,
                    TakesTurn: false,
                    Revisitable: true,
                    OneShotPerBook: false,
                    StartsPendingBattle: false,
                    CreatesStoryPage: false,
                    PromptHint: "A side visit. It does not consume a turn and can be revisited."),

                [ActionType.End] = new(
                    ActionType.End,
                    TakesTurn: true,
                    Revisitable: false,
                    OneShotPerBook: true,
                    StartsPendingBattle: false,
                    CreatesStoryPage: true,
                    PromptHint: "A final ending choice. Ends the book.")
            };

        public static ActionRule For(ActionType type) => Actions[type];

        public const string PromptSummary =
            "Story, check, chance, battle, and end actions consume a turn. Shop visits do not. " +
            "Only shops are revisitable. A battle option starts an encounter that stays pending until it is fought or negated. " +
            "Chests and treasure use chance reward actions; traps use chance trap actions; opposed games use chance contest actions.";
    }
}
