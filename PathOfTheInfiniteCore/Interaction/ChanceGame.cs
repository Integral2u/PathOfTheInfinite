namespace PathOfTheInfiniteCore.Interaction
{
    public enum ChanceGameType
    {
        OutRollChallenger,
        FirstTo,
        ReachTarget
    }

    public enum ChanceKind
    {
        Contest,
        Reward,
        Trap
    }

    public sealed record ChanceGame(
        ChanceGameType Type,
        int Target = 3,
        int MaxRolls = 5,
        int DiceCount = 2,
        int DiceSides = 6,
        string PlayerStat = "Luck",
        string? OpponentName = null,
        int OpponentBonus = 0,
        ChanceKind Kind = ChanceKind.Contest);

    public sealed record ChanceRoll(
        int[] PlayerDice,
        int[]? OpponentDice,
        int PlayerTotal,
        int? OpponentTotal,
        string Outcome,
        bool UsedLuck = false,
        int LuckBonus = 0);
}
