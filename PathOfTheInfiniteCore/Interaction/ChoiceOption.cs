namespace PathOfTheInfiniteCore.Interaction
{
    public sealed record ChoiceOption(string Id, string Label, ChoiceAction Action, bool Enabled = true)
    {
        public ActionType ActionType => Action.Kind;
    }
}
