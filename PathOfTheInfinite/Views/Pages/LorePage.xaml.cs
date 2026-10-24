using PathOfTheInfinite.Controls;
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
        private const int BattlePageSize = 4;
        private readonly SaveGame _game;
        private List<BookRecord> _books = [];
        private BookRecord? _selectedBook;
        private int _battlePage;

        public LorePage(SaveGame game)
        {
            _game = game;
            InitializeComponent();
            LoadBooks();
        }

        private void LoadBooks()
        {
            _books = _game.Books.OrderBy(book => book.Number).ToList();
            var currentNumber = _game.CharacterSheet.Level + 1;
            if (!_books.Any(book => book.Number == currentNumber))
            {
                _books.Add(new BookRecord
                {
                    Number = currentNumber,
                    Prologue = _game.Prologue,
                    Segments = _game.StorySegments.Where(segment => segment.Book == currentNumber).ToList(),
                    Battles = _game.Battles.Where(battle => battle.Book == currentNumber).ToList()
                });
            }
            _books = _books.OrderBy(book => book.Number).ToList();
            RefreshBooks();
        }

        private void RefreshBooks()
        {
            BooksPanel.Children.Clear();
            foreach (var book in _books)
            {
                var outcome = string.IsNullOrWhiteSpace(book.Outcome) ? "In Progress" : book.Outcome;
                var tile = new TextImageButton
                {
                    Text = $"Book {StoryHelpers.IntToRoman(book.Number)} - {outcome}",
                    Source = Icon("Book.png"),
                    Width = 210,
                    Height = 58,
                    Margin = new Thickness(3)
                };
                tile.OnClick += (_, _) => OpenBook(book);
                BooksPanel.Children.Add(tile);
            }
        }

        private void OpenBook(BookRecord book)
        {
            _selectedBook = book;
            _battlePage = 0;
            var outcome = string.IsNullOrWhiteSpace(book.Outcome) ? "In Progress" : book.Outcome;
            BookTitle.Text = $"Book {StoryHelpers.IntToRoman(book.Number)} - {outcome}";
            BooksView.Visibility = Visibility.Collapsed;
            BookDetailView.Visibility = Visibility.Visible;
            ShowBattles();
        }

        private void Back_Click(object sender, EventArgs e)
        {
            BookDetailView.Visibility = Visibility.Collapsed;
            BooksView.Visibility = Visibility.Visible;
        }

        private void ShowBattles_Click(object sender, EventArgs e) => ShowBattles();

        private void ShowStory_Click(object sender, EventArgs e) => ShowStory();

        private void ShowBattles()
        {
            BattleGrid.Visibility = Visibility.Visible;
            BattlePager.Visibility = Visibility.Visible;
            StoryPanel.Visibility = Visibility.Collapsed;
            RefreshBattles();
        }

        private void ShowStory()
        {
            BattleGrid.Visibility = Visibility.Collapsed;
            BattlePager.Visibility = Visibility.Collapsed;
            StoryPanel.Visibility = Visibility.Visible;
            BuildStoryText();
        }

        private void Prev_Click(object sender, EventArgs e)
        {
            if (_battlePage <= 0) return;
            _battlePage--;
            RefreshBattles();
        }

        private void Next_Click(object sender, EventArgs e)
        {
            if (_selectedBook is null) return;
            if ((_battlePage + 1) * BattlePageSize >= _selectedBook.Battles.Count) return;
            _battlePage++;
            RefreshBattles();
        }

        private void RefreshBattles()
        {
            BattleGrid.Children.Clear();

            if (_selectedBook is null)
                return;

            var records = _selectedBook.Battles
                .Skip(_battlePage * BattlePageSize)
                .Take(BattlePageSize)
                .ToList();

            if (records.Count == 0)
            {
                var empty = new TextBlock
                {
                    Text = "No battles recorded.",
                    FontFamily = new FontFamily("Georgia"),
                    FontSize = 14,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x28, 0x21, 0x1A)),
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(6)
                };
                BattleGrid.Children.Add(empty);
                PrevButton.IsEnabled = false;
                NextButton.IsEnabled = false;
                return;
            }

            foreach (var record in records)
                BattleGrid.Children.Add(BuildBattleCard(record));

            PrevButton.IsEnabled = _battlePage > 0;
            NextButton.IsEnabled = (_battlePage + 1) * BattlePageSize < _selectedBook.Battles.Count;
        }

        private static Border BuildBattleCard(BattleRecord record)
        {
            var panel = new StackPanel();

            if (!string.IsNullOrWhiteSpace(record.Image) && File.Exists(record.Image))
            {
                panel.Children.Add(new Image
                {
                    Source = new BitmapImage(new Uri(record.Image, UriKind.Absolute)),
                    Height = 92,
                    Stretch = Stretch.Uniform,
                    Opacity = 0.5
                });
            }

            panel.Children.Add(new TextBlock
            {
                Text = record.EnemyName,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                FontFamily = new FontFamily("Georgia"),
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0x28, 0x21, 0x1A)),
                Margin = new Thickness(2, 4, 2, 2)
            });
            panel.Children.Add(new TextBlock
            {
                Text = $"Stam {record.Stamina}  Skill {record.Skill}\nDamage {record.DamageDealt}",
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                FontFamily = new FontFamily("Georgia"),
                FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(0x28, 0x21, 0x1A))
            });
            panel.Children.Add(new TextBlock
            {
                Text = record.PlayerWon ? "Victory" : "Defeat",
                TextAlignment = TextAlignment.Center,
                FontFamily = new FontFamily("Georgia"),
                FontSize = 11,
                Foreground = new SolidColorBrush(record.PlayerWon
                    ? Color.FromRgb(0x2F, 0x6B, 0x3A)
                    : Color.FromRgb(0x8B, 0x2E, 0x2E)),
                Margin = new Thickness(0, 2, 0, 0)
            });

            return new Border
            {
                Margin = new Thickness(3),
                Padding = new Thickness(4),
                Background = new SolidColorBrush(Color.FromRgb(0xE8, 0xDC, 0xC0)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0x28, 0x21, 0x1A)),
                BorderThickness = new Thickness(1),
                Child = panel
            };
        }

        private void BuildStoryText()
        {
            if (_selectedBook is null)
            {
                StoryText.Text = "No story recorded yet.";
                return;
            }

            var builder = new StringBuilder();
            builder.AppendLine($"Book {StoryHelpers.IntToRoman(_selectedBook.Number)}");
            if (!string.IsNullOrWhiteSpace(_selectedBook.Outcome))
                builder.AppendLine($"Outcome: {_selectedBook.Outcome}");
            builder.AppendLine();
            builder.AppendLine("Prologue");
            builder.AppendLine(_selectedBook.Prologue);
            builder.AppendLine();

            foreach (var segment in _selectedBook.Segments)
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

        private static ImageSource Icon(string name) => new BitmapImage(new Uri($"/Assets/Icons/{name}", UriKind.Relative));
    }
}
