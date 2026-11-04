using PathOfTheInfiniteCore.Interaction;
using Xunit;

namespace PathOfTheInfiniteCore.Tests
{
    public class BattleNarrationTests
    {
        [Fact]
        public void KeepsShortSingleSentence()
        {
            var result = BattleNarration.Shorten("Your blade bites deep and the beast staggers.");
            Assert.Equal("Your blade bites deep and the beast staggers.", result);
        }

        [Fact]
        public void DropsEverythingAfterFirstSentence()
        {
            var result = BattleNarration.Shorten(
                "Steel rings against bone. The beast roars and the ground shakes. You press the attack.");

            Assert.Equal("Steel rings against bone.", result);
        }

        [Fact]
        public void CapsLongSentenceAtSeventeenWords()
        {
            var result = BattleNarration.Shorten(
                "one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen sixteen seventeen eighteen nineteen twenty");

            Assert.Equal("one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen sixteen seventeen…", result);
        }

        [Fact]
        public void CollapsesWhitespaceAndBlankInput()
        {
            Assert.Equal(string.Empty, BattleNarration.Shorten("   "));
            Assert.Equal("A quick exchange.", BattleNarration.Shorten("A   quick\nexchange."));
        }
    }
}
