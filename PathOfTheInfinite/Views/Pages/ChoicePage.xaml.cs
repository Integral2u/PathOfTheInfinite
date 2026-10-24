using PathOfTheInfinite.Controls;
using PathOfTheInfiniteCore.Interaction;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PathOfTheInfinite.Views.Pages
{
    public partial class ChoicePage : UserControl
    {
        private bool _selected;

        public ChoicePage()
        {
            InitializeComponent();
        }

        public Action<ChoiceOption>? OnSelected { get; set; }

        public void SetChoices(string prompt, IReadOnlyList<ChoiceOption> options)
        {
            PromptText.Text = string.IsNullOrWhiteSpace(prompt) ? "Choose your Path" : prompt;
            Choices.Children.Clear();
            _selected = false;

            foreach (var option in options)
            {
                var button = new TextImageButton
                {
                    Text = option.Label,
                    Source = IconFor(option.ActionType),
                    ToolTip = DetailFor(option),
                    IsEnabled = option.Enabled
                };
                button.OnClick += (_, _) =>
                {
                    if (_selected || !option.Enabled) return;
                    _selected = true;
                    foreach (UIElement child in Choices.Children)
                        child.IsEnabled = false;
                    OnSelected?.Invoke(option);
                };
                Choices.Children.Add(button);
            }
        }

        private static ImageSource IconFor(ActionType actionType) => new BitmapImage(new Uri(actionType switch
        {
            ActionType.Check => "/Assets/Icons/Character.png",
            ActionType.Chance => "/Assets/Icons/Luck.png",
            ActionType.Battle => "/Assets/Icons/Monsters.png",
            ActionType.Shop => "/Assets/Icons/Shop.png",
            ActionType.End => "/Assets/Icons/No.png",
            _ => "/Assets/Icons/Story.png"
        }, UriKind.Relative));

        private static string? DetailFor(ChoiceOption option) => option.Action switch
        {
            CheckAction check => $"{check.Stat} check, difficulty {check.Difficulty}",
            BattleAction battle => $"Enemy: {battle.Enemy.Name}",
            ShopAction shop => $"Shop: {shop.Shop.Name}",
            ChanceAction chance => $"Chance: {chance.Game.Type}",
            EndAction end => $"Ending: {end.Outcome}",
            _ => null
        };
    }
}
