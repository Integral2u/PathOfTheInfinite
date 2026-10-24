using PathOfTheInfinite.Controls;
using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.Interaction;
using PathOfTheInfiniteCore.World;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace PathOfTheInfinite.Views.Pages
{
    public partial class BattlePage : UserControl
    {
        private readonly SaveGame _game;
        private readonly BattleState _state;
        private readonly Func<bool, CancellationToken, Task<BattleRound>> _resolveRound;
        private readonly TaskCompletionSource<BattleResult> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private ImageSource? _standingImage;
        private ImageSource? _attackImage;

        public BattlePage(SaveGame game, BattleState state, Func<bool, CancellationToken, Task<BattleRound>> resolveRound)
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
            if (images.TryGetValue(CharacterImageSetViews.Front, out var standing))
                _standingImage = standing;
            if (images.TryGetValue(CharacterImageSetViews.Attack, out var attack))
                _attackImage = attack;
            PlayerImage.Source = _standingImage;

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

            var last = _state.Rounds.LastOrDefault();
            RollText.Text = last is null
                ? string.Empty
                : $"You {last.PlayerRoll1}+{last.PlayerRoll2} + Skill {sheet.Skill}{(last.LuckBonus > 0 ? $" + Luck {last.LuckBonus}" : string.Empty)} = {last.PlayerTotal}" +
                  $"   Enemy {last.EnemyRoll1}+{last.EnemyRoll2} + Skill {_state.Enemy?.Skill ?? 0} = {last.EnemyTotal}";
            CommentaryText.Text = _state.Commentary.LastOrDefault() ?? string.Empty;
            AttackLuckButton.Text = $"Attack with Luck ({sheet.Luck})";
            var finished = _state.Result != BattleResult.Unresolved;
            AttackButton.Visibility = finished ? Visibility.Collapsed : Visibility.Visible;
            AttackLuckButton.Visibility = finished ? Visibility.Collapsed : Visibility.Visible;
            FinishButton.Visibility = finished ? Visibility.Visible : Visibility.Collapsed;

            AttackLuckButton.IsEnabled = sheet.Luck > 0;
            ResultText.Text = _state.Result switch
            {
                BattleResult.PlayerWins => "Victory",
                BattleResult.EnemyWins => "Defeat",
                BattleResult.Ended => "The fight ends",
                _ => string.Empty
            };
            ResultText.Foreground = new SolidColorBrush(_state.Result switch
            {
                BattleResult.PlayerWins => Color.FromRgb(0x2F, 0x6B, 0x3A),
                BattleResult.EnemyWins => Color.FromRgb(0x8B, 0x2E, 0x2E),
                _ => Color.FromRgb(0x28, 0x21, 0x1A)
            });
        }

        private async void Attack_Click(object sender, EventArgs e) => await AttackAsync(useLuck: false);

        private async void AttackLuck_Click(object sender, EventArgs e) => await AttackAsync(useLuck: true);

        private async Task AttackAsync(bool useLuck)
        {
            AttackButton.IsEnabled = false;
            AttackLuckButton.IsEnabled = false;
            await SetPlayerImageAsync(_attackImage);

            try
            {
                var round = await _resolveRound(useLuck, CancellationToken.None);
                await RollDiceAsync(round);
                UpdateView();

                if (_state.Result != BattleResult.Unresolved)
                {
                    await Task.Delay(1500);
                    _completion.TrySetResult(_state.Result);
                }
            }
            finally
            {
                await SetPlayerImageAsync(_standingImage);
                if (_state.Result == BattleResult.Unresolved)
                {
                    AttackButton.IsEnabled = true;
                    AttackLuckButton.IsEnabled = _game.CharacterSheet.Luck > 0;
                }
            }
        }

        private async Task SetPlayerImageAsync(ImageSource? image)
        {
            if (ReferenceEquals(PlayerImage.Source, image)) return;

            var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var fadeOut = new DoubleAnimation(0, TimeSpan.FromMilliseconds(120));
            fadeOut.Completed += (_, _) =>
            {
                PlayerImage.Source = image;
                var fadeIn = new DoubleAnimation(0.5, TimeSpan.FromMilliseconds(160));
                fadeIn.Completed += (_, _) => tcs.TrySetResult();
                PlayerImage.BeginAnimation(UIElement.OpacityProperty, fadeIn);
            };
            PlayerImage.BeginAnimation(UIElement.OpacityProperty, fadeOut);
            await tcs.Task;
        }

        private void Finish_Click(object sender, EventArgs e)
        {
            FinishButton.IsEnabled = false;
            _completion.TrySetResult(_state.Result);
        }

        private async Task RollDiceAsync(BattleRound round)
        {
            await Task.WhenAll(
                RollTo(PlayerDie1, round.PlayerRoll1),
                RollTo(PlayerDie2, round.PlayerRoll2));

            await Task.WhenAll(
                RollTo(EnemyDie1, round.EnemyRoll1),
                RollTo(EnemyDie2, round.EnemyRoll2));
        }

        private static Task RollTo(DiceRoller die, int value)
        {
            var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            die.RollTo(value, _ => tcs.TrySetResult());
            return tcs.Task;
        }
    }
}
