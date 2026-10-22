namespace PathOfTheInfiniteCore.Interaction
{
    public sealed record ChoiceOption(string Id, string Label, ChoiceAction Action)
    {
        public ActionType ActionType => Action.Kind;
    }
}
