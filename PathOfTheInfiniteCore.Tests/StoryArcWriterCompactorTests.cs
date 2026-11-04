using PathOfTheInfiniteCore.Agents;
using Xunit;

namespace PathOfTheInfiniteCore.Tests
{
    public class StoryArcWriterCompactorTests
    {
        [Fact]
        public void TurnReminderAlwaysStatesTurnsLeft()
        {
            var reminder = StoryArcWriterCompactor.BuildTurnReminder(5);

            Assert.Contains("Turn 5/40", reminder);
            Assert.Contains("turns left", reminder);
        }

        [Fact]
        public void TurnReminderSwitchesToConcludeAtHardLimit()
        {
            var reminder = StoryArcWriterCompactor.BuildTurnReminder(100);

            Assert.Contains("no turns remain", reminder);
            Assert.Contains("Conclude", reminder);
        }

        [Fact]
        public void PremiseStripsHeadingsAndKeepsOpening()
        {
            var premise = StoryArcWriterCompactor.BuildPremise(
                "### Prologue: the Dawn of battle\n**Settings**\nElsoria is a land of ash. A hero rises.");

            Assert.Equal("Elsoria is a land of ash. A hero rises.", premise);
        }

        [Fact]
        public void PremiseFallsBackWhenEmpty()
        {
            var premise = StoryArcWriterCompactor.BuildPremise("### Prologue");

            Assert.Contains("adventure continues", premise);
        }
    }
}
