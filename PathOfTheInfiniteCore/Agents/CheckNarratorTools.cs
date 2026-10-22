namespace PathOfTheInfiniteCore.Agents
{
    public class CheckNarratorTools
    {
        private StoryEngine StoryEngine;
        private bool Debug;
        private Action<string>? OnEvent;

        public CheckNarratorTools(StoryEngine storyEngine, bool debug, Action<string>? onEvent)
        {
            StoryEngine = storyEngine;
            Debug = debug;
            OnEvent = onEvent;
        }
    }
}