using PathOfTheInfinite.Controls;
using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.Interaction;
using PathOfTheInfiniteCore.World;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace PathOfTheInfinite.Views.Pages
{
    public partial class BattlePage : UserControl
    {
        private readonly SaveGame _game;
        private readonly BattleState _state;
        private readonly Func<CancellationToken, Task<BattleRound>> _resolveRound;
        private readonly TaskCompletionSource<BattleResult> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public BattlePage(SaveGame game, BattleState state, Func<CancellationToken, Task<BattleRound>> resolveRound)
        {
            _game = game;
            _state = state;
            _resolveRound = resolveRound;
            InitializeComponent();
            LoadImages();
            UpdateView();
        }

        public Task<BattleResult> Completion => _completion.Task;

        private void LoadImages()
        {
            var images = CharacterImageSetHelpers.GetImageSet(_game.CharacterSheet);
            if (images.TryGetValue(CharacterImageSetViews.Attack, out var playerImage))
                PlayerImage.Source = playerImage;

            if (_state.Enemy is not null && !string.IsNullOrWhiteSpace(_state.Enemy.Image) && File.Exists(_state.Enemy.Image))
                EnemyImage.Source = new BitmapImage(new Uri(_state.Enemy.Image, UriKind.Absolute));
        }

        private void UpdateView()
        {
            var sheet = _game.CharacterSheet;
            PlayerName.Text = sheet.Name;
            PlayerStats.Text = $"Health {sheet.Health}   Stamina {sheet.Stamina}\nSkill {sheet.Skill}   Luck {sheet.Luck}";

            if (_state.Enemy is not null)
            {
                EnemyName.Text = _state.Enemy.Name;
                EnemyStats.Text = $"Stamina {_state.Enemy.Stamina}\nSkill {_state.Enemy.Skill}";
            }

            CommentaryText.Text = _state.Commentary.LastOrDefault() ?? string.Empty;
            var finished = _state.Result != BattleResult.Unresolved;
            AttackButton.Visibility = finished ? Visibility.Collapsed : Visibility.Visible;
            FinishButton.Visibility = finished ? Visibility.Visible : Visibility.Collapsed;
        }

        private async void Attack_Click(object sender, EventArgs e)
        {
            AttackButton.IsEnabled = false;
            try
            {
                var round = await _resolveRound(CancellationToken.None);
                await RollDiceAsync(round);
                UpdateView();
            }
            finally
            {
                if (_state.Result == BattleResult.Unresolved)
                    AttackButton.IsEnabled = true;
            }
        }

        private void Finish_Click(object sender, EventArgs e)
        {
            FinishButton.IsEnabled = false;
            _completion.TrySetResult(_state.Result);
        }

        private Task RollDiceAsync(BattleRound round) => Task.WhenAll(
            RollTo(PlayerDie1, round.PlayerRoll1),
            RollTo(PlayerDie2, round.PlayerRoll2),
            RollTo(EnemyDie1, round.EnemyRoll1),
            RollTo(EnemyDie2, round.EnemyRoll2));

        private static Task RollTo(DiceRoller die, int value)
        {
            var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            die.RollTo(value, _ => tcs.TrySetResult());
            return tcs.Task;
        }
    }
}
