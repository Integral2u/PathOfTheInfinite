using PathOfTheInfiniteCore;
using Xunit;

namespace PathOfTheInfiniteCore.Tests
{
    public class StoryTextSanitizerTests
    {
        [Fact]
        public void StripsHtmlTagsAndEntities()
        {
            var result = StoryTextSanitizer.Clean(
                "<div dir=\"auto\"><p>Hello&nbsp;world &amp; welcome.</p></div>");

            Assert.Equal("Hello world & welcome.", result);
        }

        [Fact]
        public void StripsTagsSplitAcrossFragments()
        {
            var sanitizer = new StoryTextSanitizer();

            var first = sanitizer.Append("<div dir=\"");
            var second = sanitizer.Append("auto\">Hello ");
            var third = sanitizer.Append("</div>");
            var tail = sanitizer.Flush();

            Assert.Equal("Hello " + "\n", first + second + third + tail);
        }

        [Fact]
        public void DropsLeadingMarkdownLabels()
        {
            var result = StoryTextSanitizer.Clean(
                "### Prologue: the Dawn of battle\n**Settings**\nElsoria is a land of ash.");

            Assert.Equal("Elsoria is a land of ash.", result);
        }

        [Fact]
        public void DropsChatPreamble()
        {
            var result = StoryTextSanitizer.Clean(
                "Create a fictional world setting for me. Sure, I can create a fiction world setting for you. Elsoria is a land of ash.");

            Assert.Equal("Elsoria is a land of ash.", result);
        }

        [Fact]
        public void KeepsOrdinaryProse()
        {
            const string prose = "The old road bends north. A cold wind rises.";

            Assert.Equal(prose, StoryTextSanitizer.Clean(prose));
        }

        [Fact]
        public void HoldsPartialTagUntilItCompletes()
        {
            var sanitizer = new StoryTextSanitizer();

            var first = sanitizer.Append("Hello <di");
            var second = sanitizer.Append("v>world");
            var tail = sanitizer.Flush();

            Assert.Equal("Hello world", first + second + tail);
        }

        [Fact]
        public void DropsUnclosedTagOnFlush()
        {
            var sanitizer = new StoryTextSanitizer();

            var first = sanitizer.Append("Hello <div");
            var tail = sanitizer.Flush();

            Assert.Equal("Hello ", first + tail);
        }

        [Fact]
        public void StripsBoldSplitAcrossFragments()
        {
            var sanitizer = new StoryTextSanitizer();

            var first = sanitizer.Append("Hello *");
            var second = sanitizer.Append("*world**.");
            var tail = sanitizer.Flush();

            Assert.Equal("Hello world.", first + second + tail);
        }

        [Fact]
        public void DoesNotDropLegitimateOpening()
        {
            const string prose = "A cold wind rises over the pass.";

            Assert.Equal(prose, StoryTextSanitizer.Clean(prose));
        }

        [Fact]
        public void DropsInlineLabelButKeepsFollowingProse()
        {
            Assert.Equal(
                "Rain falls.",
                StoryTextSanitizer.Clean("Prologue: the dawn. Rain falls."));
        }

        [Fact]
        public void DoesNotTreatHeroesAsAHeroLabel()
        {
            const string prose = "Heroes gather at the gate.";

            Assert.Equal(prose, StoryTextSanitizer.Clean(prose));
        }

        [Fact]
        public void PreservesLiteralLessThanInProse()
        {
            const string prose = "He scored < 5 points and still won.";

            Assert.Equal(prose, StoryTextSanitizer.Clean(prose));
        }

        [Fact]
        public void HoldsLoneLessThanAcrossFragments()
        {
            var sanitizer = new StoryTextSanitizer();

            var first = sanitizer.Append("<");
            var second = sanitizer.Append("div>Hello");
            var tail = sanitizer.Flush();

            Assert.Equal("Hello", first + second + tail);
        }

        [Fact]
        public void DropsLabelAndPreambleInsideHtmlWrapper()
        {
            Assert.Equal(
                "Rain falls.",
                StoryTextSanitizer.Clean(
                    "<div dir=\"auto\"><p>Prologue: the dawn of battle</p><p>Rain falls.</p></div>"));

            Assert.Equal(
                "Elsoria is ash.",
                StoryTextSanitizer.Clean(
                    "<p>Sure, I can create a world.</p><p>Elsoria is ash.</p>"));
        }

        [Fact]
        public void StripsEntityEncodedHtml()
        {
            Assert.Equal(
                "Hello world.",
                StoryTextSanitizer.Clean("&lt;div dir=&quot;auto&quot;&gt;Hello world.&lt;/div&gt;"));
        }

        [Fact]
        public void DropsRefusalPreambleAndRoleLabels()
        {
            var result = StoryTextSanitizer.Clean(
                "I'm sorry, but I'm unable to assist. If you would like more help, please let me know. Human:/Assistant:/User:/System:\nThe road bends north.");

            Assert.Equal("The road bends north.", result);
        }

        [Fact]
        public void DropsSelfQuestionAndAnswerTail()
        {
            var result = StoryTextSanitizer.Clean(
                "The road bends north. Question: can you provide a summary of Moby Dick? Response: While I am an AI Assistant and can generate summaries.");

            Assert.Equal("The road bends north.", result);
        }

        [Fact]
        public void DropsSelfQuestionSplitAcrossFragments()
        {
            var sanitizer = new StoryTextSanitizer();
            var output = string.Empty;

            output += sanitizer.Append("The road bends north. Ques");
            output += sanitizer.Append("tion: can you summarize? Resp");
            output += sanitizer.Append("onse: While I am an AI Assistant");
            output += sanitizer.Flush();

            Assert.Equal("The road bends north.", output.Trim());
        }

        [Fact]
        public void DropsAssistantDisclaimerTail()
        {
            Assert.Equal(
                "The gate opens.",
                StoryTextSanitizer.Clean(
                    "The gate opens. As an AI language model I cannot continue the story."));
        }

        [Fact]
        public void KeepsOrdinaryProseThatResemblesMarkers()
        {
            Assert.Equal(
                "The response was swift. He served as an aid.",
                StoryTextSanitizer.Clean("The response was swift. He served as an aid."));
        }
    }
}
