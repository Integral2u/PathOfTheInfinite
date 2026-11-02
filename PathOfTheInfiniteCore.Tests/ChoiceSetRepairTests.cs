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
}
