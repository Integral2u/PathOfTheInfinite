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
        public void DropsMangledAiSelfQuestionTail()
        {
            // A small model loses the apostrophe when it interviews itself about
            // being an AI; the whole tail is still meta chatter.
            Assert.Equal(
                "He chooses to reveal the truth.",
                StoryTextSanitizer.Clean(
                    "He chooses to reveal the truth. Youre an AI right"));
        }

        [Fact]
        public void StripsMangledPhaseEcho()
        {
            // The model echoes the prompt's "[PHASE:SCENE]" header with the
            // colon and bracket lost; the scene prose after it is still good.
            Assert.Equal(
                "The city's shadows deepened.",
                StoryTextSanitizer.Clean(
                    "[PHASESCENE\nThe city's shadows deepened."));
        }

        [Fact]
        public void HoldsSplitPhaseEchoUntilComplete()
        {
            var sanitizer = new StoryTextSanitizer();

            var first = sanitizer.Append("The gate opens.\n[PHA");
            var second = sanitizer.Append("SESCENE\nThe road bends north.");
            var tail = sanitizer.Flush();

            Assert.Equal("The gate opens.\n\nThe road bends north.", (first + second + tail).Trim());
        }

        [Fact]
        public void HoldsPhaseEchoSplitAtEveryCharacter()
        {
            var sanitizer = new StoryTextSanitizer();
            var output = string.Empty;

            foreach (var fragment in new[]
            {
                "The gate opens.\n[PH", "ASE", ":", "SC", "ENE", "]\nThe road bends north."
            })
            {
                output += sanitizer.Append(fragment);
            }

            output += sanitizer.Flush();

            Assert.Equal("The gate opens.\n\nThe road bends north.", output.Trim());
        }

        [Fact]
        public void DropsRoleLabelSplitAcrossFragments()
        {
            var sanitizer = new StoryTextSanitizer();
            var output = string.Empty;

            foreach (var fragment in new[]
            {
                "The gate opens.\nHu", "man", ":", " ", "[PH", "ASE", ":", "SC", "ENE",
                "]\nThe road bends north."
            })
            {
                output += sanitizer.Append(fragment);
            }

            output += sanitizer.Flush();

            Assert.Equal("The gate opens.\n\nThe road bends north.", output.Trim());
        }

        [Fact]
        public void KeepsOrdinaryProseThatResemblesMarkers()
        {
            Assert.Equal(
                "The response was swift. He served as an aid.",
                StoryTextSanitizer.Clean("The response was swift. He served as an aid."));
        }

        [Fact]
        public void DropsChoicePointMenuTail()
        {
            var result = StoryTextSanitizer.Clean(
                "The ropes creak underfoot. Each step is slow. Choice Point:\n" +
                "Should they climb higher? Or rest here?\nChoices:\nClimb Further\nRest Here");

            Assert.Equal("The ropes creak underfoot. Each step is slow.", result);
        }

        [Fact]
        public void DropsDecisionAndOptionListTail()
        {
            var result = StoryTextSanitizer.Clean(
                "A narrow ledge appears beyond the mist. A Decision:\n" +
                "Do they advance? Option 1: Advance through unknown territory.\n" +
                "Option 2: Retrace their steps safely.");

            Assert.Equal("A narrow ledge appears beyond the mist.", result);
        }

        [Fact]
        public void DropsBackgroundBlockAtLineStart()
        {
            var result = StoryTextSanitizer.Clean(
                "The wind tears at their cloaks\nBackground:\nIn the heat of a storm-ravaged land, families hid underground.");

            Assert.Equal("The wind tears at their cloaks", result);
        }

        [Fact]
        public void DropsMetaTailSplitAcrossFragments()
        {
            var sanitizer = new StoryTextSanitizer();
            var output = string.Empty;

            output += sanitizer.Append("The gate opens. Choi");
            output += sanitizer.Append("ce Point: Should they enter? Choi");
            output += sanitizer.Append("ces: Enter\nWait");
            output += sanitizer.Flush();

            Assert.Equal("The gate opens.", output.Trim());
        }

        [Fact]
        public void DropsCurlyApostrophePreamble()
        {
            Assert.Equal(
                "The ropes creak underfoot.",
                StoryTextSanitizer.Clean("Let\u2019s continue the story. The ropes creak underfoot."));
        }

        [Fact]
        public void KeepsProseThatMentionsADecisionMidSentence()
        {
            Assert.Equal(
                "The decision: fight or flee. He chose the road.",
                StoryTextSanitizer.Clean("The decision: fight or flee. He chose the road."));
        }

        [Fact]
        public void DropsNarrativePreambleAndTurnHeadingBeforeScene()
        {
            var result = StoryTextSanitizer.Clean(
                "The narrative has advanced one step forward. Given the information provided, here is the next scene:\n" +
                "### Turn 1/40 - Next Scene\n\nSim heard rustling bushes.");

            Assert.Equal("Sim heard rustling bushes.", result);
        }

        [Fact]
        public void DropsSummaryRequestTailFromPrologue()
        {
            var result = StoryTextSanitizer.Clean(
                "Sim explored the woods. Please summarize what's happening in the given text. " +
                "The narrative describes a fantasy setting in");

            Assert.Equal("Sim explored the woods.", result);
        }

        [Fact]
        public void StripsSingleAsteriskEmphasis()
        {
            Assert.Equal(
                "The gate opens. Rain falls.",
                StoryTextSanitizer.Clean("*The gate opens.* *Rain falls.*"));
        }

        [Fact]
        public void DropsStandaloneRoleLabelAndJunkLines()
        {
            var result = StoryTextSanitizer.Clean(
                "The gate opens.\nuser\nHuman: What is your birthday?\n?????,?????????????\nThe road waits.");

            Assert.DoesNotContain("user", result);
            Assert.DoesNotContain("Human:", result);
            Assert.DoesNotContain("?", result);
            Assert.Contains("The gate opens.", result);
            Assert.Contains("The road waits.", result);
        }

        [Fact]
        public void DropsToolBudgetAndApologyTail()
        {
            const string prose =
                "Sim the Knight stood atop the crumbling stone bridge, the wind howling through the jagged cliffs. " +
                "The land was cursed, marked by forgotten ruins and whispers of a long-forgotten evil.";
            var result = StoryTextSanitizer.Clean(
                prose + "\n\n" +
                "You have used all the tool calls allowed for this request. Answer the user now, in plain prose, from the tool results above. Do not call any more tools.\n" +
                "I'm sorry, but I don't have access to the necessary tools to generate the scene.");

            Assert.Equal(prose, result);
        }

        [Fact]
        public void DropsEchoedOpeningContextTail()
        {
            var result = StoryTextSanitizer.Clean(
                "The knight stepped into the mist. The trees whispered.\n\n" +
                "Opening (already shown to the player; context only, never copy or paraphrase its sentences):\n" +
                "In the heart of the ancient forest, a knight waited.\n\n" +
                "The knight stepped into the mist.");

            Assert.Equal("The knight stepped into the mist. The trees whispered.", result);
        }

        [Fact]
        public void KeepsSpacesAndPunctuationSplitAcrossFragments()
        {
            // Streamed fragments are often a lone comma, period, or space. The
            // sanitizer used to treat those as punctuation-only lines and drop
            // them, gluing words together ("at the" became "atthe").
            var sanitizer = new StoryTextSanitizer();
            var output = string.Empty;

            foreach (var fragment in new[]
            {
                "He", " pauses", " at", " the", " end", ",", " his",
                " heart", ".", " The", " path"
            })
            {
                output += sanitizer.Append(fragment);
            }

            output += sanitizer.Flush();

            Assert.Equal("He pauses at the end, his heart. The path", output);
        }
    }
}
