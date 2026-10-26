using PathOfTheInfinite.Controls;
using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.Interaction;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PathOfTheInfinite.Views.Pages
{
    public partial class InventoryPage : UserControl
    {
        private readonly SaveGame _game;

        public InventoryPage(SaveGame game)
        {
            _game = game;
            InitializeComponent();
            Refresh();
        }

        private void Refresh()
        {
            GoldText.Text = $"Gold {_game.CharacterSheet.Gold}";
            ItemsPanel.Children.Clear();

            if (_game.CharacterSheet.Inventory.Count == 0)
            {
                ItemsPanel.Children.Add(new TextBlock
                {
                    Text = "Your pack is empty.",
                    FontFamily = new FontFamily("Georgia"),
                    FontSize = 16,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x28, 0x21, 0x1A)),
                    Margin = new Thickness(6)
                });
                return;
            }

            foreach (var item in _game.CharacterSheet.Inventory.ToList())
            {
                var usable = item.Buffs is { Length: > 0 };
                var active = _game.CharacterSheet.ActiveBuffs.FirstOrDefault(buff =>
                    buff.Source.Equals(item.Name, StringComparison.InvariantCultureIgnoreCase));
                var buffText = usable
                    ? "  " + string.Join(", ", item.Buffs!.Select(b =>
                        $"+{b.BuffStatAmount} {b.Name} ({(b.BuffStatTurns <= 0 ? "instant" : $"{b.BuffStatTurns} turns")})"))
                    : string.Empty;
                var activeText = active is null
                    ? string.Empty
                    : $"  [In use: {active.TurnsRemaining} turn{(active.TurnsRemaining == 1 ? string.Empty : "s")} left]";

                var row = new TextImageButton
                {
                    Text = item.Name + buffText + activeText,
                    Source = usable ? Icon("Yes.png") : null,
                    Width = 430,
                    MinHeight = 58,
                    Margin = new Thickness(0, 2, 0, 2),
                    IsEnabled = usable ? active is null : true
                };

                if (usable && active is null)
                {
                    row.OnClick += (_, _) =>
                    {
                        if (GameLogic.UseItem(_game.CharacterSheet, item))
                            Refresh();
                    };
                }

                ItemsPanel.Children.Add(row);
            }
        }

        private static ImageSource Icon(string name) => new BitmapImage(new Uri($"/Assets/Icons/{name}", UriKind.Relative));
    }
}
