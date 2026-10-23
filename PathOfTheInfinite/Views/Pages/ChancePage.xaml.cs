using PathOfTheInfinite.Controls;
using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.Interaction;
using System.Windows;
using System.Windows.Controls;

namespace PathOfTheInfinite.Views.Pages
{
    public partial class ChancePage : UserControl
    {
        private readonly SaveGame _game;
        private readonly ChanceState _state;
        private readonly Func<CancellationToken, Task<ChanceRoll>> _roll;
        private readonly TaskCompletionSource<bool> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ChancePage(SaveGame game, ChanceState state, Func<CancellationToken, Task<ChanceRoll>> roll)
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
            DetailsText.Text = kind + "\n" + details;
            if (!string.IsNullOrWhiteSpace(game.PlayerStat))
                DetailsText.Text += $"\nYour {game.PlayerStat}: {_game.CharacterSheet.GetStat(game.PlayerStat)}";

            OutcomeText.Text = _state.Success switch
            {
                true => "Success",
                false => "Failure",
                _ => string.Empty
            };

            HistoryText.Text = string.Join("\n", _state.Rolls.Select((r, i) =>
                $"Roll {i + 1}: {r.PlayerTotal}" + (r.OpponentTotal is null ? string.Empty : $" vs {r.OpponentTotal} ({r.Outcome})")));

            var finished = _state.Success.HasValue;
            RollButton.Visibility = finished ? Visibility.Collapsed : Visibility.Visible;
            FinishButton.Visibility = finished ? Visibility.Visible : Visibility.Collapsed;
            if (game.OpponentName is not null)
                OpponentPanel.Visibility = Visibility.Visible;
        }

        private async void Roll_Click(object sender, EventArgs e)
        {
            RollButton.IsEnabled = false;
            try
            {
                var roll = await _roll(CancellationToken.None);
                await RollDiceAsync(roll);
                UpdateView();
            }
            finally
            {
                if (!_state.Success.HasValue)
                    RollButton.IsEnabled = true;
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
    }
}
