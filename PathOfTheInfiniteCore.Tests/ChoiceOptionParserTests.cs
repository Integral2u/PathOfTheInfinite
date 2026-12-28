using System.Text.Json.Nodes;
using PathOfTheInfiniteCore.Interaction;
using Xunit;

namespace PathOfTheInfiniteCore.Tests;

public sealed class ChoiceOptionParserTests
{
    [Fact]
    public void ParseLines_ReadsDocumentedShape()
    {
        var options = ChoiceOptionParser.ParseLines("a|Go north|story|north path");

        var option = Assert.Single(options);
        Assert.Equal("a", option.Id);
        Assert.Equal("Go north", option.Label);
        Assert.Equal(ActionType.Story, option.ActionType);
    }

    [Fact]
    public void ParseLines_BareLabel_BecomesStoryChoice()
    {
        var options = ChoiceOptionParser.ParseLines("Continue onward");

        var option = Assert.Single(options);
        Assert.Equal("Continue onward", option.Label);
        Assert.Equal(ActionType.Story, option.ActionType);
    }

    [Fact]
    public void ParseLines_StripsListNumbersFromLabels()
    {
        var options = ChoiceOptionParser.ParseLines(
            "1|1. Take the hidden path|story|path\n2|2) Seek the chest|story|chest\n3|3 - Avoid the ambush|story|ambush");

        Assert.Equal(["Take the hidden path", "Seek the chest", "Avoid the ambush"], options.Select(option => option.Label));
    }

    [Fact]
    public void ParseLines_LabelAndActionType_IsAccepted()
    {
        var options = ChoiceOptionParser.ParseLines("Fight the goblin|battle");

        var option = Assert.Single(options);
        Assert.Equal("Fight the goblin", option.Label);
        Assert.Equal(ActionType.Battle, option.ActionType);
    }

    [Theory]
    [InlineData("fight", ActionType.Battle)]
    [InlineData("combat", ActionType.Battle)]
    [InlineData("skill", ActionType.Check)]
    [InlineData("dice", ActionType.Chance)]
    [InlineData("market", ActionType.Shop)]
    [InlineData("finish", ActionType.End)]
    [InlineData("travel", ActionType.Story)]
    public void TryParseActionType_NormalizesAliases(string value, ActionType expected)
    {
        Assert.True(ChoiceOptionParser.TryParseActionType(value, out var actual));
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("explode")]
    [InlineData("1")]
    [InlineData("")]
    public void UnknownOrNumericActionType_IsRejected(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            // An absent type still defaults to Story.
            Assert.True(ChoiceOptionParser.TryParseActionType(value, out var fallback));
            Assert.Equal(ActionType.Story, fallback);
            return;
        }

        Assert.False(ChoiceOptionParser.TryParseActionType(value, out _));
    }

    [Fact]
    public void ParseLines_UnknownTypeIsRejectedAndCounted()
    {
        var options = ChoiceOptionParser.ParseLines("a|Good|story\nb|Bad|explode", out var rejected);

        Assert.Single(options);
        Assert.Equal("a", options[0].Id);
        Assert.Equal(1, rejected);
    }

    [Fact]
    public void ParseArguments_CommaJoinedChoices_AreSplit()
    {
        // A model sometimes separates entries with a comma instead of a
        // newline. Both choices must survive, not collapse into one.
        var args = new JsonObject
        {
            ["choices"] = "1|Enter the cave|story|You step into the dark, 2|Fight the dragon|battle|Dragon|dragon"
        };

        var result = ChoiceOptionParser.ParseArguments(args);

        Assert.Equal(2, result.Options.Count);
        Assert.Equal("Enter the cave", result.Options[0].Label);
        Assert.Equal(ActionType.Story, result.Options[0].ActionType);
        Assert.Equal(ActionType.Battle, result.Options[1].ActionType);
        Assert.Equal("Dragon", ((BattleAction)result.Options[1].Action).Enemy.Name);
        Assert.Equal(0, result.Rejected);
    }

    [Fact]
    public void ParseLines_CommaInsideDetail_IsNotSplit()
    {
        var options = ChoiceOptionParser.ParseLines("a|Read the sign|story|It says go north, then east");

        var option = Assert.Single(options);
        Assert.Equal("a", option.Id);
        Assert.Equal("It says go north, then east", ((StoryAction)option.Action).Hint);
    }

    [Fact]
    public void ParseArguments_ChoicesString()
    {
        var args = new JsonObject { ["choices"] = "a|Go|story\nb|Fight|battle|Goblin" };

        var result = ChoiceOptionParser.ParseArguments(args);

        Assert.Equal(2, result.Options.Count);
        Assert.Equal(ActionType.Battle, result.Options[1].ActionType);
        Assert.Equal(0, result.Rejected);
    }

    [Fact]
    public void ParseArguments_ChoicesArrayOfStrings()
    {
        var args = new JsonObject
        {
            ["choices"] = new JsonArray("Go north", "Wait")
        };

        var result = ChoiceOptionParser.ParseArguments(args);

        Assert.Equal(2, result.Options.Count);
        Assert.All(result.Options, option => Assert.Equal(ActionType.Story, option.ActionType));
    }

    [Fact]
    public void ParseArguments_ChoicesArrayOfObjects()
    {
        var args = new JsonObject
        {
            ["choices"] = new JsonArray
            {
                new JsonObject
                {
                    ["id"] = "go",
                    ["label"] = "Go north",
                    ["actionType"] = "travel",
                    ["detail"] = "north"
                },
                new JsonObject
                {
                    ["id"] = "fight",
                    ["label"] = "Fight",
                    ["actionType"] = "combat",
                    ["detail"] = "Goblin|humanoid"
                }
            }
        };

        var result = ChoiceOptionParser.ParseArguments(args);

        Assert.Equal(2, result.Options.Count);
        Assert.Equal("go", result.Options[0].Id);
        Assert.Equal(ActionType.Story, result.Options[0].ActionType);
        Assert.Equal(ActionType.Battle, result.Options[1].ActionType);
    }

    [Fact]
    public void ParseArguments_SingleChoiceObject()
    {
        var args = new JsonObject
        {
            ["label"] = "Open the chest",
            ["actionType"] = "chance",
            ["detail"] = "reward|OutRollChallenger"
        };

        var result = ChoiceOptionParser.ParseArguments(args);

        var option = Assert.Single(result.Options);
        Assert.Equal("Open the chest", option.Label);
        Assert.Equal(ActionType.Chance, option.ActionType);
    }

    [Fact]
    public void ParseArguments_LegacyParallelArrays()
    {
        var args = new JsonObject
        {
            ["ids"] = new JsonArray("a", "b"),
            ["labels"] = new JsonArray("Go", "Fight"),
            ["actionTypes"] = new JsonArray("story", "battle"),
            ["details"] = new JsonArray("", "Goblin|humanoid")
        };

        var result = ChoiceOptionParser.ParseArguments(args);

        Assert.Equal(2, result.Options.Count);
        Assert.Equal(ActionType.Battle, result.Options[1].ActionType);
    }

    [Fact]
    public void ParseArguments_InvalidObjectIsRejected()
    {
        var args = new JsonObject
        {
            ["choices"] = new JsonArray
            {
                new JsonObject { ["id"] = "a" },
                new JsonObject { ["label"] = "Go", ["actionType"] = "story" }
            }
        };

        var result = ChoiceOptionParser.ParseArguments(args);

        Assert.Single(result.Options);
        Assert.Equal(1, result.Rejected);
    }

    [Fact]
    public void ParseArguments_LegacyParallelArraysWithoutIds()
    {
        var args = new JsonObject
        {
            ["labels"] = new JsonArray("Go", "Fight"),
            ["actionTypes"] = new JsonArray("story", "battle")
        };

        var result = ChoiceOptionParser.ParseArguments(args);

        Assert.Equal(2, result.Options.Count);
        Assert.Equal(ActionType.Battle, result.Options[1].ActionType);
        Assert.All(result.Options, option => Assert.False(string.IsNullOrWhiteSpace(option.Id)));
    }

    [Theory]
    [InlineData("story,battle")]
    [InlineData("Story, Battle")]
    public void CombinedEnumNames_AreRejected(string value)
    {
        Assert.False(ChoiceOptionParser.TryParseActionType(value, out _));
    }

    [Fact]
    public void ParseArguments_KeyValueLines_BecomeOneChoice()
    {
        var args = new JsonObject
        {
            ["choices"] = "id:1\nlabel:Pick Lock\nactionType:check\ndetail:Check for hidden treasure"
        };

        var result = ChoiceOptionParser.ParseArguments(args);

        var option = Assert.Single(result.Options);
        Assert.Equal("1", option.Id);
        Assert.Equal("Pick Lock", option.Label);
        Assert.Equal(ActionType.Check, option.ActionType);
        Assert.Equal("Check for hidden treasure", ((CheckAction)option.Action).Stat);
        Assert.Equal(0, result.Rejected);
    }

    [Fact]
    public void ParseArguments_PipeSeparatedKeyValueLine_BecomeOneChoice()
    {
        var args = new JsonObject
        {
            ["choices"] = "id:fight|label:Fight the goblin|actionType:battle|detail:Goblin|humanoid"
        };

        var result = ChoiceOptionParser.ParseArguments(args);

        var option = Assert.Single(result.Options);
        Assert.Equal("fight", option.Id);
        Assert.Equal(ActionType.Battle, option.ActionType);
        Assert.Equal("Goblin", ((BattleAction)option.Action).Enemy.Name);
    }

    [Fact]
    public void ParseArguments_LabelOnlyLine_StillParses()
    {
        var args = new JsonObject { ["choices"] = "label: Go north" };

        var result = ChoiceOptionParser.ParseArguments(args);

        var option = Assert.Single(result.Options);
        Assert.Equal("Go north", option.Label);
        Assert.Equal(ActionType.Story, option.ActionType);
    }

    [Fact]
    public void ParseArguments_NarrationLeakedIntoChoices_IsRejected()
    {
        // A real model appends the next scene to the choices string. That is
        // not a label and must not become a selectable option.
        var args = new JsonObject
        {
            ["choices"] = "id:1, battle, shop, end_adeventure\n\nThe ground beneath Sim shifted under his careful step, revealing a hidden glade nestled deep within the stone circle."
        };

        var result = ChoiceOptionParser.ParseArguments(args);

        Assert.Empty(result.Options);
        Assert.Equal(2, result.Rejected);
    }

    [Fact]
    public void ParseArguments_LabelWithColon_IsNotAField()
    {
        var args = new JsonObject { ["choices"] = "Open the chest: reward" };

        var result = ChoiceOptionParser.ParseArguments(args);

        var option = Assert.Single(result.Options);
        Assert.Equal("Open the chest: reward", option.Label);
    }

    [Fact]
    public void ParseArguments_ChoicesAsJsonTextFromSchemaCoercion()
    {
        // A string-typed tool parameter receives an array/object as its JSON text.
        var args = new JsonObject
        {
            ["choices"] = """["Go north","Wait"]"""
        };

        var result = ChoiceOptionParser.ParseArguments(args);

        Assert.Equal(2, result.Options.Count);
        Assert.Equal("Go north", result.Options[0].Label);
        Assert.Equal("Wait", result.Options[1].Label);
    }

    [Fact]
    public void ParseArguments_ObjectWrappingChoicesArray()
    {
        var args = new JsonObject
        {
            ["choices"] = new JsonObject
            {
                ["choices"] = new JsonArray("Go north", "Wait")
            }
        };

        var result = ChoiceOptionParser.ParseArguments(args);

        Assert.Equal(2, result.Options.Count);
    }
}
