using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.World;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PathOfTheInfinite.Views.Pages
{
    public partial class LorePage : UserControl
    {
        private const int BattlePageSize = 6;
        private readonly SaveGame _game;
        private int _battlePage;

        public LorePage(SaveGame game)
        {
            _game = game;
            InitializeComponent();
            BuildStoryText();
            RefreshBattles();
        }

        private void ShowBattles_Click(object sender, EventArgs e)
        {
            BattlesPanel.Visibility = Visibility.Visible;
            StoryPanel.Visibility = Visibility.Collapsed;
        }

        private void ShowStory_Click(object sender, EventArgs e)
        {
            BattlesPanel.Visibility = Visibility.Collapsed;
            StoryPanel.Visibility = Visibility.Visible;
        }

        private void Prev_Click(object sender, EventArgs e)
        {
            if (_battlePage <= 0) return;
            _battlePage--;
            RefreshBattles();
        }

        private void Next_Click(object sender, EventArgs e)
        {
            if ((_battlePage + 1) * BattlePageSize >= _game.Battles.Count) return;
            _battlePage++;
            RefreshBattles();
        }

        private void RefreshBattles()
        {
            BattleGrid.Children.Clear();
            var records = _game.Battles
                .Skip(_battlePage * BattlePageSize)
                .Take(BattlePageSize)
                .ToList();

            if (records.Count == 0)
            {
                BattleDetail.Text = "No battles recorded yet.";
                MonsterImage.Source = null;
            }

            foreach (var record in records)
            {
                var tile = new Button
                {
                    Margin = new Thickness(3),
                    Padding = new Thickness(4),
                    Background = new SolidColorBrush(Color.FromRgb(0xE8, 0xDC, 0xC0)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(0x28, 0x21, 0x1A)),
                    BorderThickness = new Thickness(1),
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    VerticalContentAlignment = VerticalAlignment.Stretch
                };
                tile.Content = new TextBlock
                {
                    Text = $"{record.EnemyName}\nStamina {record.Stamina}  Skill {record.Skill}\nDamage {record.DamageDealt}",
                    TextWrapping = TextWrapping.Wrap,
                    TextAlignment = TextAlignment.Center,
                    FontFamily = new FontFamily("Georgia"),
                    FontSize = 13,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x28, 0x21, 0x1A))
                };
                tile.Click += (_, _) => SelectBattle(record);
                BattleGrid.Children.Add(tile);
            }

            PrevButton.IsEnabled = _battlePage > 0;
            NextButton.IsEnabled = (_battlePage + 1) * BattlePageSize < _game.Battles.Count;

            if (records.Count > 0)
                SelectBattle(records[0]);
        }

        private void SelectBattle(BattleRecord record)
        {
            if (!string.IsNullOrWhiteSpace(record.Image) && File.Exists(record.Image))
                MonsterImage.Source = new BitmapImage(new Uri(record.Image, UriKind.Absolute));
            else
                MonsterImage.Source = null;

            BattleDetail.Text =
                $"{record.EnemyName}\n" +
                $"{record.EnemyType}\n" +
                $"Stamina {record.Stamina}   Skill {record.Skill}\n" +
                $"Damage dealt {record.DamageDealt}\n" +
                $"{(record.PlayerWon ? "Victory" : "Defeat")} - Turn {record.Turn}";
        }

        private void BuildStoryText()
        {
            var builder = new StringBuilder();
            builder.AppendLine($"Book {StoryHelpers.IntToRoman(_game.CharacterSheet.Level + 1)}");
            builder.AppendLine();
            builder.AppendLine("Prologue");
            builder.AppendLine(_game.Prologue);
            builder.AppendLine();

            foreach (var segment in _game.StorySegments)
            {
                if (segment.Kind == "epilogue")
                    builder.AppendLine("Epilogue");
                else if (segment.Kind == "result")
                    builder.AppendLine("-");

                builder.AppendLine(segment.Text);
                builder.AppendLine();
            }

            StoryText.Text = string.IsNullOrWhiteSpace(builder.ToString())
                ? "No story recorded yet."
                : builder.ToString();
        }
    }
}
