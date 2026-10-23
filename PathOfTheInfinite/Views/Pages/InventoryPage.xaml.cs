using PathOfTheInfinite.Controls;
using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.Interaction;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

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
                var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var buffText = item.Buffs is { Length: > 0 }
                    ? "  " + string.Join(", ", item.Buffs.Select(b => $"+{b.BuffStatAmount} {b.Name} ({b.BuffStatTurns} turns)"))
                    : string.Empty;
                var active = _game.CharacterSheet.ActiveBuffs.FirstOrDefault(buff =>
                    buff.Source.Equals(item.Name, StringComparison.InvariantCultureIgnoreCase));
                var activeText = active is null
                    ? string.Empty
                    : $"  [In use: {active.TurnsRemaining} turn{(active.TurnsRemaining == 1 ? string.Empty : "s")} left]";

                var info = new TextBlock
                {
                    Text = item.Name + buffText + activeText,
                    TextWrapping = TextWrapping.Wrap,
                    FontFamily = new FontFamily("Georgia"),
                    FontSize = 16,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x28, 0x21, 0x1A)),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(4, 0, 8, 0)
                };
                Grid.SetColumn(info, 0);
                row.Children.Add(info);

                if (item.Buffs is { Length: > 0 })
                {
                    var use = new SmallSimpleButton
                    {
                        Text = active is null ? "Use" : "In Use",
                        Width = 87,
                        Height = 54,
                        IsEnabled = active is null
                    };
                    use.OnClick += (_, _) =>
                    {
                        if (GameLogic.UseItem(_game.CharacterSheet, item))
                            Refresh();
                    };
                    Grid.SetColumn(use, 1);
                    row.Children.Add(use);
                }

                ItemsPanel.Children.Add(row);
            }
        }
    }
}
