using Xunit;

namespace PathOfTheInfiniteCore.Tests;

public sealed class StoryNarrativeGuardTests
{
    private static string Words(string word, int count) => string.Join(' ', Enumerable.Repeat(word, count));

    [Fact]
    public void CleanPrologue_DropsRepeatedParagraphAndCutOffTail()
    {
        const string paragraph =
            "Sim the Knight stood at the edge of the ancient forest, his armor gleaming under the moonlight. " +
            "The air was thick with the scent of earth and decay, and the distant howl of wolves echoed through the trees.";
        var raw = paragraph + "\n\n" + paragraph + " With a";

        var result = StoryNarrativeGuard.CleanPrologue(raw);

        Assert.Equal(paragraph, result);
        Assert.DoesNotContain("With a", result);
        Assert.InRange(StoryNarrativeGuard.WordCount(result), 1, StoryNarrativeGuard.MaxPrologueWords);
    }

    [Fact]
    public void CleanPrologue_TrimsOverBudgetAtLastCompleteSentence()
    {
        var first = "The knight walked through the mist and listened.";
        var second = Words("echo", 45) + ".";
        var third = Words("extra", 60) + ".";
        var raw = $"{first} {second} {third} The final thought was unfinish";

        var result = StoryNarrativeGuard.CleanPrologue(raw);

        Assert.Equal($"{first} {second}", result);
        Assert.DoesNotContain("extra", result);
        Assert.DoesNotContain("unfinish", result);
        Assert.True(StoryNarrativeGuard.WordCount(result) <= StoryNarrativeGuard.MaxPrologueWords);
    }

    [Fact]
    public void CleanScene_DropsSentenceThatWouldExceedWordLimit()
    {
        var first = Words("alpha", 40) + ".";
        var second = Words("beta", 45) + ".";
        var third = Words("gamma", 50) + ".";
        var raw = $"{first} {second} {third} And the unfinished";

        var result = StoryNarrativeGuard.CleanScene(raw);

        Assert.Equal($"{first} {second}", result);
        Assert.DoesNotContain("gamma", result);
        Assert.DoesNotContain("unfinished", result);
        Assert.InRange(StoryNarrativeGuard.WordCount(result), 1, StoryNarrativeGuard.MaxSceneWords);
    }

    [Fact]
    public void CleanScene_DropsSentencesCopiedFromEarlierNarrative()
    {
        const string earlier =
            "The forest was completely silent. The old oak creaked slowly in the cold wind.";
        const string freshStart = "A new trail opened ahead.";
        const string freshEnd = "Branches parted for the hero.";
        var raw = $"{freshStart} The forest was completely silent. The old oak creaked slowly in the cold wind. {freshEnd}";

        var result = StoryNarrativeGuard.CleanScene(raw, [earlier]);

        Assert.Equal($"{freshStart} {freshEnd}", result);
        Assert.DoesNotContain("silent", result);
        Assert.DoesNotContain("oak", result);
    }

    [Fact]
    public void CleanScene_DropsSentenceRepeatedWithinSameScene()
    {
        var raw = "The iron gate groaned open. The iron gate groaned open. Rain fell on the stones.";

        var result = StoryNarrativeGuard.CleanScene(raw);

        Assert.Equal("The iron gate groaned open. Rain fell on the stones.", result);
    }

    [Fact]
    public void StreamingGuard_EmitsCompleteSentencesAndDropsIncompleteTail()
    {
        var guard = StoryNarrativeGuard.ForScene();
        var output = string.Empty;

        foreach (var fragment in new[]
        {
            "The", " gate", " opens", ".", " Rain", " falls", ".", " The", " path"
        })
        {
            output += guard.Append(fragment);
        }

        output += guard.Flush();

        Assert.Equal("The gate opens. Rain falls.", output);
    }

    [Fact]
    public void CleanScene_PreservesParagraphBreaksBetweenAcceptedSentences()
    {
        var raw = "The gate opens.\n\nThe road waits.";

        var result = StoryNarrativeGuard.CleanScene(raw);

        Assert.Equal("The gate opens.\n\nThe road waits.", result);
    }

    [Fact]
    public void StripChoicePrefix_RemovesListMarkersButKeepsUnits()
    {
        Assert.Equal("Take the hidden path", StoryNarrativeGuard.StripChoicePrefix("1. Take the hidden path"));
        Assert.Equal("Seek the chest", StoryNarrativeGuard.StripChoicePrefix("2) Seek the chest"));
        Assert.Equal("Avoid the ambush", StoryNarrativeGuard.StripChoicePrefix("3 - Avoid the ambush"));
        Assert.Equal("Enter the cave", StoryNarrativeGuard.StripChoicePrefix("Option 4: Enter the cave"));
        Assert.Equal("Search the ruins", StoryNarrativeGuard.StripChoicePrefix("- Search the ruins"));
        Assert.Equal("2 gold coins", StoryNarrativeGuard.StripChoicePrefix("2 gold coins"));
    }
}
