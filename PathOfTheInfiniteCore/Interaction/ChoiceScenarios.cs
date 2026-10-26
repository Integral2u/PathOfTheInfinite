namespace PathOfTheInfiniteCore.Interaction
{
    public enum ChoiceSceneKind
    {
        Fork,
        Encounter,
        Market,
        Treasure,
        Hazard
    }

    public sealed record ScenarioOptionTemplate(
        string Id,
        string Label,
        ActionType ActionType,
        string Detail = "");

    public sealed record ChoiceScenario(
        ChoiceSceneKind Kind,
        string Prompt,
        string Scene,
        IReadOnlyList<ScenarioOptionTemplate> Options);

    public static class ChoiceScenarios
    {
        public static readonly IReadOnlyList<ChoiceScenario> All =
        [
            new(
                ChoiceSceneKind.Fork,
                "The path splits ahead. Which way do you go?",
                "The path splits three ways beyond a leaning sign. Low ground lies left, a ridge rises right, and a narrow trail runs between.",
                [
                    new("left", "Take the left path", ActionType.Story),
                    new("middle", "Take the middle path", ActionType.Story),
                    new("right", "Take the right path", ActionType.Story)
                ]),

            new(
                ChoiceSceneKind.Encounter,
                "The goblin blocks the road. What do you do?",
                "A goblin blocks the road, spear lowered. Behind it, the path narrows between mossy stones.",
                [
                    new("fight", "Fight the goblin", ActionType.Battle, "Goblin|humanoid|Goblin"),
                    new("sneak", "Sneak past", ActionType.Check, "Stealth|15"),
                    new("talk", "Try to talk it down", ActionType.Check, "Persuade|15")
                ]),

            new(
                ChoiceSceneKind.Market,
                "A market waits beside the road. What now?",
                "Lanterns and canvas stalls mark a market at the roadside. Beyond it, the road continues into the hills.",
                [
                    new("market", "Visit the market", ActionType.Shop, "Market|Rope:10;Magic Key:25;Potion of Grace:20;Torch:8;Lantern:20;Map Fragment:10"),
                    new("road", "Continue along the road", ActionType.Story)
                ]),

            new(
                ChoiceSceneKind.Treasure,
                "A chest sits in the hollow. What do you do?",
                "A chest waits in the hollow of a fallen tree, half-hidden by ferns.",
                [
                    new("chest", "Open the chest", ActionType.Chance, "reward|ReachTarget|18|3|Luck"),
                    new("leave", "Leave it and move on", ActionType.Story)
                ]),

            new(
                ChoiceSceneKind.Hazard,
                "The storm is closing in. What do you do?",
                "Storm clouds gather over a narrow cave mouth. The road ahead is lost in rain.",
                [
                    new("cave", "Shelter in the cave", ActionType.Story),
                    new("storm", "Push through the storm", ActionType.Chance, "trap|ReachTarget|14|3|Stamina"),
                    new("search", "Search for another way", ActionType.Check, "Skill|10")
                ])
        ];

        public const string PromptGuide =
            "Vary the scene shape: a fork may offer 2-3 travel options; a blocked encounter should offer a real fight and check-based ways to avoid or talk it down; " +
            "a market should offer a visit plus moving on; treasure should offer a chance reward plus leaving it; a hazard should offer a chance or check plus a story alternative. " +
            "Never include a chance when a battle is offered. After a battle, present at least Continue and do not write the next scene. Do not always offer every action type.";
    }
}
