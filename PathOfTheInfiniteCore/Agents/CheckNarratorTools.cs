using SharpMind.Core;

namespace PathOfTheInfiniteCore.Agents
{
    public class CheckNarratorTools
    {
        private readonly StoryEngine StoryEngine;
        private readonly bool Debug;
        private readonly Action<string>? OnEvent;

        public CheckNarratorTools(StoryEngine storyEngine, bool debug, Action<string>? onEvent)
        {
            StoryEngine = storyEngine;
            Debug = debug;
            OnEvent = onEvent;
        }

        [ToolDesc("Suggest 0-3 character-specific actions using the scene and the character's situational items or abilities. Do not suggest combat consumables or buff items.")]
        public string suggest_options(
            [ToolDesc("Parallel option ids.")] List<string> ids,
            [ToolDesc("Parallel choice labels.")] List<string> labels,
            [ToolDesc("Parallel action types: story, check, chance.")] List<string> actionTypes,
            [ToolDesc("Optional parallel details. check/chance: stat|difficulty.")] List<string>? details = null)
            => "ok";

        [ToolDesc("Request a stat check when the action's success is uncertain.")]
        public string request_check(
            [ToolDesc("Stat to test, e.g. Skill or Luck.")] string stat,
            [ToolDesc("Difficulty target number.")] int difficulty)
            => "ok";
    }
}
