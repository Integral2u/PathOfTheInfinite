using PathOfTheInfiniteCore.World;
using System.Text;

namespace PathOfTheInfiniteCore.Interaction
{
    public enum BattleResult
    {
        Unresolved,
        PlayerWins,
        EnemyWins,
        Ended
    }

    public sealed record CheckResult(int Roll, int StatValue, int Difficulty, bool Success, int Margin);

    public class GameLogic
    {
        private readonly Random _rng;

        public int LastLuckBonus { get; private set; }

        public GameLogic() : this(0) { }

        public GameLogic(int seed)
        {
            _rng = new Random(seed);
        }

        public const int InitialPlayerPoints = 30 * 4;
        public const int StartingGold = 30;
        public const int ExtraPlayerPointsPerBook = 4; //+roll
        public const int ReduceHealthEveryNthTurn = 2;
        public const int TargetTurns = 40; // story driven by agent.
        public const int EndingWarningTurns = 5;
        public const int EndingGraceTurns = 5; // allow the model time to write a real conclusion
        
        //generate enemystats based on turns and level
        public EnemySheet GenerateStats(SaveGame saveGame, string name, string? image)
        {
            int turn = Math.Min(saveGame.Turn, TargetTurns);
            //Every win level gets a roll for bonus points
            int points = Math.Max((int)((InitialPlayerPoints + (saveGame.CharacterSheet.Level*2.5)) * (Math.Min(turn, TargetTurns) / (float)TargetTurns)), 20);
            var max = _rng.Next(70,100)/100f;
            points = (int)(points*max);
            var split = (_rng.Next(30,70)/100f);

            var skill = (int)Math.Floor((split * points) + 0.5);
            var stamina = points - skill;
            return new EnemySheet()
            {
                Name = name,
                Image = image,
                StartSkill = skill,
                Skill = skill,
                StartStamina = stamina,
                Stamina = stamina
            };
        }

        public int Roll(int sides = 6) => _rng.Next(1, sides + 1);

        public CheckResult ResolveCheck(CharacterSheet player, string stat, int difficulty)
        {
            var roll = _rng.Next(1, 7) + _rng.Next(1, 7);
            var statValue = stat.ToLowerInvariant() switch
            {
                "health" => player.Health,
                "skill" => player.Skill,
                "stamina" => player.Stamina,
                "luck" => player.Luck,
                _ => player.GetStat(stat)
            };
            var total = roll + statValue;
            var margin = total - difficulty;
            return new CheckResult(roll, statValue, difficulty, margin >= 0, margin);
        }

        public static bool UseItem(CharacterSheet sheet, InventoryItem item)
        {
            if (item.Buffs is not { Length: > 0 }) return false;
            if (sheet.ActiveBuffs.Any(buff => buff.Source.Equals(item.Name, StringComparison.InvariantCultureIgnoreCase)))
                return false;

            foreach (var buff in item.Buffs)
            {
                if (buff.BuffStatTurns <= 0)
                    sheet.SetStat(buff.Name, sheet.GetStat(buff.Name) + buff.BuffStatAmount);
                else
                    sheet.ApplyBuff(item.Name, buff.Name, buff.BuffStatAmount, buff.BuffStatTurns);
            }

            if (item.Discard)
            {
                var duration = item.Buffs.Max(buff => buff.BuffStatTurns);
                if (duration <= 0)
                {
                    if (!sheet.Inventory.Remove(item))
                        sheet.Inventory.RemoveAll(existing => existing.Name.Equals(item.Name, StringComparison.InvariantCultureIgnoreCase));
                }
                else
                {
                    sheet.ConsumedItems.Add(new ConsumedItem
                    {
                        Name = item.Name,
                        TurnsRemaining = duration
                    });
                }
            }

            return true;
        }

        //Called before prompt back to Dungeon master as may result in out of health and death.
        public string EndTurn(StoryEngine story, string prompt)
        {
            //update buffs
            var appendPrompt = new StringBuilder(prompt);
            story.SaveGame.Turn++;
            if (story.SaveGame.Turn % ReduceHealthEveryNthTurn == 0)
            {
                story.SaveGame.CharacterSheet.Health--;
            }
            if (story.SaveGame.CharacterSheet.Health <= 0)
            {
                story.SaveGame.CharacterSheet.Stamina--;
            }
            if (story.SaveGame.CharacterSheet.Stamina <= 0)
            {
                appendPrompt.AppendLine("Health has ended, your adventure ends here.");
            }
            return appendPrompt.ToString();
        }
        //typically enemyRollx would be Random.Shared.Next(1, 7);
        public BattleResult ProcessBattleTurn(CharacterSheet player, int playerRoll1, int playerRoll2, EnemySheet enemy, int enemyRoll1, int enemyRoll2, bool useLuck)
        {
            LastLuckBonus = 0;
            var eTotal = enemy.Skill + enemyRoll1 + enemyRoll2;
            var pTotal = player.Skill + playerRoll1 + playerRoll2;
            if (useLuck)
            {
                LastLuckBonus = CalculateAttackLuck(player);
                pTotal += LastLuckBonus;
                player.Luck -= 1;
            }
            if (eTotal > pTotal)
            {
                player.Stamina -= Math.Min(enemyRoll1, enemyRoll2);
                if (player.Stamina <= 0) return BattleResult.EnemyWins;
            }
            else
            {
                enemy.Stamina -= Math.Min(playerRoll1, playerRoll2);
                if (enemy.Stamina <= 0) return BattleResult.PlayerWins;
            }
            return BattleResult.Unresolved;
        }

        //using reduces luck by 1
        public int CalculateAttackLuck(CharacterSheet player)
        {
            var chances = (int)Math.Floor(player.Luck / 10f);
            var score = 0;
            for (int i = 0; i < chances; i++)
            {
                score += _rng.NextDouble() > 0.5d ? 1 : 0;
            }
            var lastChance = player.Luck - (chances * 10);
            if (lastChance > 0)
            {
                score += _rng.NextDouble() > (0.5d + ((1 - (lastChance / 9d)) * 0.25d)) ? 1 : 0;
            }
            return score;
        }
    }
}
