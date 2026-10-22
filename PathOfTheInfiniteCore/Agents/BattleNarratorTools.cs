namespace PathOfTheInfiniteCore.Agents
{
    public class BattleNarratorTools
    {
        private StoryEngine StoryEngine;
        private bool Debug;
        private Action<string>? OnEvent;

        public BattleNarratorTools(StoryEngine storyEngine, bool debug, Action<string>? onEvent)
        {
            StoryEngine = storyEngine;
            Debug = debug;
            OnEvent = onEvent;
        }
    }
}