using SharpMind.Inference.Chat;

namespace PathOfTheInfiniteCore.Agents
{
    public class StoryArcWriterCompactor : IContextCompactor
    {
        private StoryEngine StoryEngine;

        public StoryArcWriterCompactor(StoryEngine storyEngine) => StoryEngine = storyEngine;

        public string Name => nameof(StoryArcWriterCompactor);

        public Task<bool> CompactAsync(CompactionContext context, CancellationToken ct)
        {
            //AI HELP PLEASE! Add prolog, add the story so far compacted, add current quests/objectives
            throw new NotImplementedException();
        }

        public Task<bool> ShouldCompactAsync(CompactionContext context, CancellationToken ct)
        {
            //AI HELP PLEASE!
            throw new NotImplementedException();
        }
    }
}