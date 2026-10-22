namespace PathOfTheInfiniteCore.World
{
    public sealed class StoryState
    {
        public HashSet<string> Flags { get; init; } = [];
        public string CurrentLocation { get; set; } = "start";
        public List<string> Summary { get; init; } = [];

        public bool Check(string flag) => Flags.Contains(flag);

        public void Set(string flag)
        {
            if (!string.IsNullOrWhiteSpace(flag)) Flags.Add(flag);
        }

        public void AddBeat(string beat)
        {
            if (!string.IsNullOrWhiteSpace(beat)) Summary.Add(beat);
        }
    }
}
