namespace PathOfTheInfiniteCore.Interaction
{
    public sealed record InteractionOutcome(
        string Summary,
        bool? Success = null,
        bool Ended = false);
}
