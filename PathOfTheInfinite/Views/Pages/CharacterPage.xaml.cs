using PathOfTheInfinite.Controls;
using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.World;
using System.Windows.Controls;

namespace PathOfTheInfinite.Views.Pages
{
    public partial class CharacterPage : UserControl
    {
        private readonly SaveGame _game;
        private readonly CharacterSheet _sheet;

        public CharacterPage(SaveGame game)
        {
            _game = game;
            _sheet = game.CharacterSheet;
            InitializeComponent();
            LoadCharacterImage();
            Refresh();
        }

        public void Refresh()
        {
            NameText.Text = _sheet.Name;
            ClassText.Text = $"{CharacterHelper.ArchetypeName(_sheet.Class)}  -  Book {StoryHelpers.IntToRoman(_sheet.Level + 1)}";

            HealthText.Text = StatLine("Health", _sheet.Health, _sheet.BaseHealth);
            StaminaText.Text = StatLine("Stamina", _sheet.Stamina, _sheet.BaseStamina);
            SkillText.Text = StatLine("Skill", _sheet.Skill, _sheet.BaseSkill);
            LuckText.Text = StatLine("Luck", _sheet.Luck, _sheet.BaseLuck);
            GoldText.Text = $"Gold  {_sheet.Gold}";

            if (!string.IsNullOrWhiteSpace(_game.LastOutcome))
            {
                var bonus = _game.BonusStatRollAvailable || _game.BonusAbilityAvailable
                    ? $" Bonus: {(_game.BonusStatRollAvailable ? "stat points" : string.Empty)}{(_game.BonusStatRollAvailable && _game.BonusAbilityAvailable ? ", " : string.Empty)}{(_game.BonusAbilityAvailable ? "ability" : string.Empty)}."
                    : string.Empty;
                BookResultText.Text = $"Previous book: {_game.LastOutcome}.{bonus}";
            }
            else
            {
                BookResultText.Text = "No previous book.";
            }

            AbilitiesText.Text = _sheet.Abilities.Count == 0
                ? "None"
                : string.Join(", ", _sheet.Abilities);

            InventoryText.Text = _sheet.Inventory.Count == 0
                ? "None"
                : string.Join("\n", _sheet.Inventory.Select(item => item.Name));

            BuffsText.Text = _sheet.ActiveBuffs.Count == 0
                ? "None"
                : string.Join("\n", _sheet.ActiveBuffs.Select(buff =>
                    $"{buff.Source}: +{buff.Amount} {buff.Stat} ({buff.TurnsRemaining} turn{(buff.TurnsRemaining == 1 ? string.Empty : "s")} left)"));
        }

        private void LoadCharacterImage()
        {
            var images = CharacterImageSetHelpers.GetImageSet(_sheet);
            if (images.Count == 0) return;

            var slides = new SlideShow { Width = 170, Height = 230 };
            slides.Images.AddRange(images.Values);
            CharacterImageHost.Content = slides;
        }

        private static string StatLine(string label, int current, int baseValue)
            => $"{label}  {current} / {(baseValue > 0 ? baseValue : current)}";
    }
}
