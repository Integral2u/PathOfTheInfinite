using PathOfTheInfiniteCore.Interaction;
using Xunit;

namespace PathOfTheInfiniteCore.Tests;

/// <summary>
/// The choice set must always leave the player one usable control. A pending
/// battle disables non-resolving options, which is exactly where an all-disabled
/// set can appear.
/// </summary>
public sealed class ChoiceSetRepairTests
{
    private static ChoiceOption Story(string id, string label) =>
        new(id, label, new StoryAction());

    private static ChoiceOption Battle(string id, string label, EnemySpec enemy) =>
        new(id, label, new BattleAction(enemy));

    private static BattleAction Pending(EnemySpec enemy) => new(enemy);

    [Fact]
    public void NoPendingBattle_LeavesOptionsUntouched()
    {
        var options = new List<ChoiceOption> { Story("a", "Go north"), Story("b", "Wait") };

        var result = ChoiceSetRepair.ApplyPendingBattleAvailability(options, null);

        Assert.Same(options, result);
        Assert.All(result, option => Assert.True(option.Enabled));
    }

    [Fact]
    public void PendingBattle_DisablesNonResolvingOptions()
    {
        var enemy = new EnemySpec("Goblin");
        var options = new List<ChoiceOption>
        {
            Story("a", "Go north"),
            Battle("fight", "Fight the goblin", enemy)
        };

        var result = ChoiceSetRepair.ApplyPendingBattleAvailability(options, Pending(enemy));

        Assert.False(result[0].Enabled);
        Assert.True(result[1].Enabled);
    }

    [Fact]
    public void AllDisabledWithoutBattle_AddsContinue()
    {
        var options = new List<ChoiceOption>
        {
            Story("a", "Go north") with { Enabled = false }
        };

        var result = ChoiceSetRepair.EnsurePlayable(options, null);

        Assert.Contains(result, option => option.Enabled);
        var added = result[0];
        Assert.Equal("continue", added.Id);
        Assert.Equal(ActionType.Story, added.ActionType);
    }

    [Fact]
    public void AllDisabledWithoutBattle_ReEnablesExistingContinue()
    {
        var options = new List<ChoiceOption>
        {
            Story("continue", "Continue") with { Enabled = false },
            Story("a", "Go north") with { Enabled = false }
        };

        var result = ChoiceSetRepair.EnsurePlayable(options, null);

        Assert.True(result[0].Enabled);
        Assert.Equal("continue", result[0].Id);
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void AllDisabledWithPendingBattle_AddsFightOption()
    {
        var enemy = new EnemySpec("Goblin");
        var pending = Pending(enemy);
        var options = new List<ChoiceOption>
        {
            Story("a", "Go north") with { Enabled = false }
        };

        var result = ChoiceSetRepair.EnsurePlayable(options, pending);

        var fight = Assert.Single(result.Where(option => option.Enabled));
        Assert.Equal("fight", fight.Id);
        Assert.Equal("Fight Goblin", fight.Label);
        Assert.Same(pending, fight.Action);
        Assert.Equal(ActionType.Battle, fight.ActionType);
    }

    [Fact]
    public void PendingBattle_DisabledSet_EndsPlayable()
    {
        var enemy = new EnemySpec("Goblin");
        var pending = Pending(enemy);
        var options = new List<ChoiceOption>
        {
            Story("a", "Go north"),
            new("roll", "Try the chest", new ChanceAction(new ChanceGame(ChanceGameType.OutRollChallenger, Kind: ChanceKind.Reward)))
        };

        options = ChoiceSetRepair.ApplyPendingBattleAvailability(options, pending);
        options = ChoiceSetRepair.EnsurePlayable(options, pending);

        Assert.Contains(options, option => option.Enabled);
        Assert.Single(options.Where(option => option.Enabled));
    }

    [Fact]
    public void SingleOptionWithoutBattle_GetsContinueAndAlternatives()
    {
        var options = new List<ChoiceOption> { Story("a", "Continue") };

        var result = ChoiceSetRepair.EnsureMinimumChoices(options, null);

        Assert.Equal(3, result.Count);
        Assert.Equal("Continue", result[0].Label);
        Assert.All(result, option => Assert.True(option.Enabled));
        Assert.Contains(result, option => option.Label != "Continue" && option.ActionType == ActionType.Story);
    }

    [Fact]
    public void NoContinueWithoutBattle_InsertsContinueFirst()
    {
        var options = new List<ChoiceOption> { Story("a", "Search the ruins") };

        var result = ChoiceSetRepair.EnsureMinimumChoices(options, null);

        Assert.Equal(3, result.Count);
        Assert.Equal("continue", result[0].Id);
        Assert.Equal("Search the ruins", result[1].Label);
    }

    [Fact]
    public void FullChoiceSetWithoutBattle_IsUntouched()
    {
        var options = new List<ChoiceOption>
        {
            Story("continue", "Continue"),
            Story("a", "Search the ruins"),
            Story("b", "Call out")
        };

        var result = ChoiceSetRepair.EnsureMinimumChoices(options, null);

        Assert.Same(options, result);
        Assert.Equal(3, result.Count);
    }

    [Fact]
    public void CompliantThreeOptionSetWithoutContinue_IsUntouched()
    {
        var options = new List<ChoiceOption>
        {
            Story("a", "Search the ruins"),
            new("b", "Check for traps", new CheckAction("Skill", 8)),
            Story("c", "Call out")
        };

        var result = ChoiceSetRepair.EnsureMinimumChoices(options, null);

        Assert.Same(options, result);
        Assert.Equal(3, result.Count);
        Assert.DoesNotContain(result, option => option.Label == "Continue");
    }

    [Fact]
    public void AllBattleOptionsWithoutPending_GainsNonCombatContinue()
    {
        var enemy = new EnemySpec("Goblin");
        var options = new List<ChoiceOption>
        {
            Battle("f1", "Fight the goblin", enemy),
            Battle("f2", "Fight the wolf", enemy),
            Battle("f3", "Fight the bandit", enemy)
        };

        var result = ChoiceSetRepair.EnsureMinimumChoices(options, null);

        Assert.Equal(4, result.Count);
        Assert.Contains(result, option => option.ActionType == ActionType.Story && option.Label == "Continue");
    }

    [Fact]
    public void OversizedChoiceSet_IsCappedAtFour()
    {
        var options = new List<ChoiceOption>
        {
            Story("a", "One"),
            Story("b", "Two"),
            Story("c", "Three"),
            Story("d", "Four"),
            Story("e", "Five")
        };

        var result = ChoiceSetRepair.EnsureMinimumChoices(options, null);

        Assert.Equal(ChoiceSetRepair.MaxChoices, result.Count);
        Assert.Equal(["a", "b", "c", "d"], result.Select(option => option.Id));
    }

    [Fact]
    public void DuplicateChoiceLabels_AreRemoved()
    {
        var options = new List<ChoiceOption>
        {
            Story("a", "Search the ruins"),
            Story("b", "search the ruins"),
            Story("c", "Call out")
        };

        var result = ChoiceSetRepair.EnsureMinimumChoices(options, null);

        Assert.Equal(3, result.Count);
        Assert.Equal(3, result.Select(option => option.Label.ToLowerInvariant()).Distinct().Count());
        Assert.Contains(result, option => option.Label == "Continue");
    }

    [Fact]
    public void PendingBattle_IsPaddedWithAvoidanceCheckNotStoryOptions()
    {
        var enemy = new EnemySpec("Goblin");
        var options = new List<ChoiceOption> { Battle("fight", "Fight the goblin", enemy) };

        var result = ChoiceSetRepair.EnsureMinimumChoices(options, Pending(enemy));

        Assert.Same(options, result);
        Assert.Equal(2, result.Count);
        Assert.Contains(result, option => option.ActionType == ActionType.Check && option.Enabled);
        Assert.DoesNotContain(result, option => option.ActionType == ActionType.Story);
    }

    [Fact]
    public void PendingBattleWithFightAndDisabledStory_GainsAvoidanceCheck()
    {
        var enemy = new EnemySpec("Goblin");
        var options = new List<ChoiceOption>
        {
            Battle("fight", "Fight the goblin", enemy),
            Story("continue", "Continue") with { Enabled = false }
        };

        var result = ChoiceSetRepair.EnsureMinimumChoices(options, Pending(enemy));

        Assert.Equal(2, result.Count(option => option.Enabled));
        Assert.Contains(result, option => option.ActionType == ActionType.Check && option.Enabled);
    }

    [Fact]
    public void PendingBattleWithFightAndCheck_IsUntouched()
    {
        var enemy = new EnemySpec("Goblin");
        var options = new List<ChoiceOption>
        {
            Battle("fight", "Fight the goblin", enemy),
            new("sneak", "Sneak past", new CheckAction("Stamina", 9))
        };

        var result = ChoiceSetRepair.EnsureMinimumChoices(options, Pending(enemy));

        Assert.Same(options, result);
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void PendingBattle_OversizedSet_IsCappedAtFourWithEnabledOptionsKept()
    {
        var enemy = new EnemySpec("Goblin");
        var options = new List<ChoiceOption>
        {
            Story("a", "Go north"),
            Battle("fight", "Fight the goblin", enemy),
            Story("b", "Wait"),
            Story("c", "Look around"),
            Story("d", "Call out")
        };
        options = ChoiceSetRepair.ApplyPendingBattleAvailability(options, Pending(enemy));

        var result = ChoiceSetRepair.EnsureMinimumChoices(options, Pending(enemy));

        Assert.Equal(ChoiceSetRepair.MaxChoices, result.Count);
        Assert.Contains(result, option => option.Id == "fight" && option.Enabled);
        Assert.Contains(result, option => option.Id == "slip-away" && option.Enabled);
        Assert.Equal(2, result.Count(option => option.Enabled));
    }
}
