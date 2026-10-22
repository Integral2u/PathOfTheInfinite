using PathOfTheInfiniteCore.World;

namespace PathOfTheInfiniteCore.Interaction
{
    public class BattleState
    {
        public EnemySheet? Enemy { get; set; }
        public int Round { get; set; }
        public BattleResult Result { get; set; } = BattleResult.Unresolved;
        public List<string> Commentary { get; set; } = [];
    }
}
