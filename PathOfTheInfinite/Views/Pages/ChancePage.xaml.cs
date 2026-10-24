using PathOfTheInfinite.Controls;
using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.Interaction;
using PathOfTheInfiniteCore.World;
using System.Windows;
using System.Windows.Controls;

namespace PathOfTheInfinite.Views.Pages
{
    public partial class ChancePage : UserControl
    {
        private readonly SaveGame _game;
        private readonly ChanceState _state;
        private readonly Func<bool, CancellationToken, Task<ChanceRoll>> _roll;
        private readonly TaskCompletionSource<bool> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ChancePage(SaveGame game, ChanceState state, Func<bool, CancellationToken, Task<ChanceRoll>> roll)
        {
            _game = game;
            _state = state;
            _roll = roll;
            InitializeComponent();
            UpdateView();
        }

        public Task<bool> Completion => _completion.Task;

        private void UpdateView()
        {
            var game = _state.Game;
            TitleText.Text = $"Chance - {GameName(game.Type)}";
            var kind = game.Kind switch
            {
                ChanceKind.Reward => "Chest Reward",
                ChanceKind.Trap => "Trap",
                _ => "Contest"
            };
            var details = game.Type switch
            {
                ChanceGameType.OutRollChallenger => $"First to {game.Target} wins. Up to {game.MaxRolls} rolls.\n{game.PlayerStat} vs {game.OpponentName ?? "the challenger"}",
                ChanceGameType.FirstTo => $"First to {game.Target} wins. Up to {game.MaxRolls} rolls.",
                ChanceGameType.ReachTarget => $"Reach {game.Target} total within {game.MaxRolls} rolls using {game.PlayerStat}.",
                _ => string.Empty
            };
            var statValue = StatValue(_game.CharacterSheet, game.PlayerStat);
            DetailsText.Text = kind + "\n" + details + $"\nYour {game.PlayerStat}: {statValue}";

            OutcomeText.Text = _state.Success switch
            {
                true => "Success",
                false => "Failure",
                _ => string.Empty
            };

            var history = new List<string>();
            var cumulative = 0;
            for (var i = 0; i < _state.Rolls.Count; i++)
            {
                var roll = _state.Rolls[i];
                cumulative += roll.PlayerTotal;
                var dice = roll.PlayerDice is { Length: >= 2 } ? $"{roll.PlayerDice[0]} + {roll.PlayerDice[1]}" : "?";
                var baseStat = game.PlayerStat.Equals("Luck", StringComparison.OrdinalIgnoreCase) ? 0 : statValue;
                var line = $"Roll {i + 1}: {dice}";
                if (baseStat > 0)
                    line += $" + {game.PlayerStat} {baseStat}";
                if (roll.LuckBonus > 0)
                    line += $" + Luck {roll.LuckBonus}";
                line += $" = {roll.PlayerTotal}";
                line += roll.OpponentTotal is null
                    ? $"   [total {cumulative}]"
                    : $"  vs {roll.OpponentTotal} ({roll.Outcome})";
                history.Add(line);
            }
            HistoryText.Text = string.Join("\n", history);

            var finished = _state.Success.HasValue;
            RollButton.Visibility = finished ? Visibility.Collapsed : Visibility.Visible;
            RollLuckButton.Visibility = finished ? Visibility.Collapsed : Visibility.Visible;
            FinishButton.Visibility = finished ? Visibility.Visible : Visibility.Collapsed;
            RollLuckButton.Text = $"Roll with Luck ({_game.CharacterSheet.Luck})";
            RollLuckButton.IsEnabled = _game.CharacterSheet.Luck > 0;
            if (game.OpponentName is not null)
                OpponentPanel.Visibility = Visibility.Visible;
        }

        private async void Roll_Click(object sender, EventArgs e) => await RollAsync(useLuck: false);

        private async void RollLuck_Click(object sender, EventArgs e) => await RollAsync(useLuck: true);

        private async Task RollAsync(bool useLuck)
        {
            RollButton.IsEnabled = false;
            RollLuckButton.IsEnabled = false;
            try
            {
                var roll = await _roll(useLuck, CancellationToken.None);
                await RollDiceAsync(roll);
                UpdateView();
            }
            finally
            {
                if (!_state.Success.HasValue)
                {
                    RollButton.IsEnabled = true;
                    RollLuckButton.IsEnabled = _game.CharacterSheet.Luck > 0;
                }
            }
        }

        private void Finish_Click(object sender, EventArgs e)
        {
            FinishButton.IsEnabled = false;
            _completion.TrySetResult(_state.Success == true);
        }

        private Task RollDiceAsync(ChanceRoll roll)
        {
            var tasks = new List<Task>
            {
                RollTo(PlayerDie1, roll.PlayerDice[0]),
                RollTo(PlayerDie2, roll.PlayerDice[1])
            };

            if (roll.OpponentDice is { Length: >= 2 })
            {
                tasks.Add(RollTo(OpponentDie1, roll.OpponentDice[0]));
                tasks.Add(RollTo(OpponentDie2, roll.OpponentDice[1]));
            }

            return Task.WhenAll(tasks);
        }

        private static Task RollTo(DiceRoller die, int value)
        {
            var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            die.RollTo(value, _ => tcs.TrySetResult());
            return tcs.Task;
        }

        private static string GameName(ChanceGameType type) => type switch
        {
            ChanceGameType.OutRollChallenger => "Out Roll Challenger",
            ChanceGameType.FirstTo => "First To",
            ChanceGameType.ReachTarget => "Reach Target",
            _ => type.ToString()
        };

        private static int StatValue(CharacterSheet sheet, string stat) => stat.ToLowerInvariant() switch
        {
            "health" => sheet.Health,
            "skill" => sheet.Skill,
            "stamina" => sheet.Stamina,
            "luck" => sheet.Luck,
            _ => sheet.GetStat(stat)
        };
    }
}
