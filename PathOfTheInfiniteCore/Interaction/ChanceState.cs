namespace PathOfTheInfiniteCore.Interaction
{
    public class ChanceState
    {
        public ChanceGame Game { get; set; } = new(ChanceGameType.OutRollChallenger);
        public List<ChanceRoll> Rolls { get; set; } = [];
        public bool? Success { get; set; }
    }
}
