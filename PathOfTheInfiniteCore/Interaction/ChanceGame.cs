namespace PathOfTheInfiniteCore.Interaction
{
    public enum ChanceGameType
    {
        OutRollChallenger,
        FirstTo,
        ReachTarget
    }

    public sealed record ChanceGame(
        ChanceGameType Type,
        int Target = 3,
        int MaxRolls = 5,
        int DiceCount = 2,
        int DiceSides = 6,
        string PlayerStat = "Luck",
        string? OpponentName = null,
        int OpponentBonus = 0);

    public sealed record ChanceRoll(
        int[] PlayerDice,
        int[]? OpponentDice,
        int PlayerTotal,
        int? OpponentTotal,
        string Outcome);
}
