namespace PathOfTheInfiniteCore.States
{
    public sealed record BookEndInfo(
        int BookNumber,
        string Outcome,
        string Summary,
        bool Victory,
        int BonusPoints,
        bool BonusAbility,
        int GoldForNextBook);
}
