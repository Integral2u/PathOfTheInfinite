using PathOfTheInfiniteCore.World;

namespace PathOfTheInfiniteCore.Interaction
{
    public class BattleState
    {
        public EnemySheet? Enemy { get; set; }
        public int Round { get; set; }
        public BattleResult Result { get; set; } = BattleResult.Unresolved;
        public List<string> Commentary { get; set; } = [];
        public List<BattleRound> Rounds { get; set; } = [];
    }

    public sealed record BattleRound(
        int PlayerRoll1,
        int PlayerRoll2,
        int EnemyRoll1,
        int EnemyRoll2,
        BattleResult Result,
        int PlayerTotal = 0,
        int EnemyTotal = 0,
        int LuckBonus = 0);
}
