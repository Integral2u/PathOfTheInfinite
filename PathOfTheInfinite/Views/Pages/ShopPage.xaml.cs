using PathOfTheInfinite.Controls;
using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.Interaction;
using PathOfTheInfiniteCore.World;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PathOfTheInfinite.Views.Pages
{
    public partial class ShopPage : UserControl
    {
        private readonly SaveGame _game;
        private readonly ShopState _state;
        private readonly Func<InventoryItem, Task> _buy;
        private readonly Func<InventoryItem, Task> _sell;
        private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ShopPage(SaveGame game, ShopState state, Func<InventoryItem, Task> buy, Func<InventoryItem, Task> sell)
        {
            _game = game;
            _state = state;
            _buy = buy;
            _sell = sell;
            InitializeComponent();
            Refresh();
        }

        public Task Completion => _completion.Task;

        private void Refresh()
        {
            TitleText.Text = _state.Name;
            GoldText.Text = $"Gold {_game.CharacterSheet.Gold}";

            StockPanel.Children.Clear();
            foreach (var item in _state.Stock.ToList())
            {
                var row = BuildRow(
                    $"{item.Name} - {item.Cost}g",
                    "Buy",
                    _game.CharacterSheet.Gold >= item.Cost,
                    async () =>
                    {
                        await _buy(item);
                        Refresh();
                    });
                StockPanel.Children.Add(row);
            }

            InventoryPanel.Children.Clear();
            foreach (var item in _game.CharacterSheet.Inventory.ToList())
            {
                var active = _game.CharacterSheet.ActiveBuffs.Any(buff =>
                    buff.Source.Equals(item.Name, StringComparison.InvariantCultureIgnoreCase));
                var row = BuildRow(
                    $"{item.Name} +{Math.Max(1, item.Cost / 2)}g",
                    active ? "In Use" : "Sell",
                    !active,
                    async () =>
                    {
                        await _sell(item);
                        Refresh();
                    });
                InventoryPanel.Children.Add(row);
            }
        }

        private static Grid BuildRow(string text, string action, bool enabled, Func<Task> onClick)
        {
            var row = new Grid { Height = 58, Margin = new Thickness(0, 2, 0, 2) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var nameView = new Viewbox
            {
                Stretch = Stretch.Uniform,
                StretchDirection = StretchDirection.DownOnly,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 8, 0)
            };
            nameView.Child = new TextBlock
            {
                Text = text,
                FontFamily = new FontFamily("Georgia"),
                FontSize = 20,
                Foreground = new SolidColorBrush(Color.FromRgb(0x28, 0x21, 0x1A))
            };
            Grid.SetColumn(nameView, 0);
            row.Children.Add(nameView);

            var button = new SmallSimpleButton
            {
                Text = action,
                Width = 87,
                Height = 54,
                IsEnabled = enabled
            };
            button.OnClick += async (_, _) => await onClick();
            Grid.SetColumn(button, 1);
            row.Children.Add(button);

            return row;
        }

        private void Leave_Click(object sender, EventArgs e)
        {
            LeaveButton.IsEnabled = false;
            _state.Exited = true;
            _completion.TrySetResult();
        }
    }
}
