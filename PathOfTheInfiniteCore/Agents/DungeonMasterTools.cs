namespace PathOfTheInfiniteCore.Agents
{
    public class DungeonMasterTools
    {
        private StoryEngine StoryEngine;
        private bool Debug;
        private Action<string>? OnEvent;

        public DungeonMasterTools(StoryEngine storyEngine, bool debug, Action<string>? onEvent)
        {
            StoryEngine = storyEngine;
            Debug = debug;
            OnEvent = onEvent;
        }
    }
}