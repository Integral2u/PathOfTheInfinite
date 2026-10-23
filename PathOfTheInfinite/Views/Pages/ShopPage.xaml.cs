using PathOfTheInfinite.Controls;
using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.Interaction;
using PathOfTheInfiniteCore.World;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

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
                var button = new TextImageButton
                {
                    Text = $"{item.Name} - {item.Cost}g",
                    Source = Icon("Shop.png"),
                    Height = 46,
                    IsEnabled = _game.CharacterSheet.Gold >= item.Cost
                };
                button.OnClick += async (_, _) =>
                {
                    await _buy(item);
                    Refresh();
                };
                StockPanel.Children.Add(button);
            }

            InventoryPanel.Children.Clear();
            foreach (var item in _game.CharacterSheet.Inventory.ToList())
            {
                var button = new TextImageButton
                {
                    Text = $"{item.Name} +{Math.Max(1, item.Cost / 2)}g",
                    Source = Icon("Inventory.png"),
                    Height = 46
                };
                button.OnClick += async (_, _) =>
                {
                    await _sell(item);
                    Refresh();
                };
                InventoryPanel.Children.Add(button);
            }
        }

        private static ImageSource Icon(string name) => new BitmapImage(new Uri($"/Assets/Icons/{name}", UriKind.Relative));

        private void Leave_Click(object sender, EventArgs e)
        {
            LeaveButton.IsEnabled = false;
            _state.Exited = true;
            _completion.TrySetResult();
        }
    }
}
