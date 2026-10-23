using SharpMind.Core;

namespace PathOfTheInfiniteCore.Agents
{
    public class DungeonMasterTools
    {
        private readonly StoryEngine StoryEngine;
        private readonly bool Debug;
        private readonly Action<string>? OnEvent;

        public DungeonMasterTools(StoryEngine storyEngine, bool debug, Action<string>? onEvent)
        {
            StoryEngine = storyEngine;
            Debug = debug;
            OnEvent = onEvent;
        }

        [ToolDesc("Present the player's next choices. Action types: story, check, chance, battle, shop, end. A battle option marks a real fight that stays pending until fought or negated. Use chance for chests, treasure, and traps; prefix chance details with reward, trap, or contest.")]
        public string present_choices(
            [ToolDesc("Short question or instruction shown above the choices.")] string prompt,
            [ToolDesc("Parallel choice ids.")] List<string> ids,
            [ToolDesc("Parallel choice labels.")] List<string> labels,
            [ToolDesc("Parallel action types: story, check, chance, battle, shop, end.")] List<string> actionTypes,
            [ToolDesc("Optional parallel details. battle: name|type|stamina|skill; check/chance: stat|difficulty; shop: name|ware:cost;ware:cost; end: outcome.")] List<string>? details = null)
            => "ok";

        [ToolDesc("Relay a one-sentence summary of the resolved outcome to the Story Writer. Optionally grant rewards.")]
        public string relay_summary(
            [ToolDesc("Concise summary of what just happened.")] string summary,
            [ToolDesc("Optional abilities to grant.")] List<string>? grantedAbilities = null,
            [ToolDesc("Optional items to grant.")] List<string>? grantedItems = null,
            [ToolDesc("Optional gold change.")] int gold = 0,
            [ToolDesc("Set true only when the action resolved or avoided a pending battle.")] bool encounterResolved = false)
            => "ok";

        [ToolDesc("Begin a story-forced combat. A battle option must be fought to resolution; only an explicit non-combat choice avoids it.")]
        public string begin_combat(
            [ToolDesc("Enemy name.")] string name,
            [ToolDesc("Enemy type, e.g. humanoid, beast, undead.")] string type = "humanoid",
            [ToolDesc("Enemy stamina; omit to scale from progress.")] int? stamina = null,
            [ToolDesc("Enemy skill; omit to scale from progress.")] int? skill = null,
            [ToolDesc("Optional monster image name, e.g. Goblin, Wolf, Dragon.")] string? image = null)
            => "ok";

        [ToolDesc("Start a dice-based chance game for a chest, reward, or trap. Types: OutRollChallenger, FirstTo, ReachTarget.")]
        public string start_chance(
            [ToolDesc("Game type.")] string gameType,
            [ToolDesc("Target wins or score.")] int target = 3,
            [ToolDesc("Maximum rolls.")] int maxRolls = 5,
            [ToolDesc("Player stat to use, e.g. Luck.")] string stat = "Luck",
            [ToolDesc("Optional opponent name.")] string? opponentName = null,
            [ToolDesc("Optional opponent bonus.")] int opponentBonus = 0,
            [ToolDesc("Chance kind: reward, trap, or contest.")] string kind = "contest")
            => "ok";

        [ToolDesc("End the adventure.")]
        public string end_adventure(
            [ToolDesc("One of: victory, death, abandoned.")] string outcome,
            [ToolDesc("One-sentence summary.")] string summary)
            => "ok";
    }
}
