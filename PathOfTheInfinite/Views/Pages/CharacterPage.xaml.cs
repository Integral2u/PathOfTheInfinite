using PathOfTheInfinite.Controls;
using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.World;
using System.Windows.Controls;

namespace PathOfTheInfinite.Views.Pages
{
    public partial class CharacterPage : UserControl
    {
        public CharacterPage(SaveGame game)
        {
            InitializeComponent();

            var sheet = game.CharacterSheet;
            NameText.Text = sheet.Name;
            ClassText.Text = $"{CharacterHelper.ArchetypeName(sheet.Class)}  -  Book {StoryHelpers.IntToRoman(sheet.Level + 1)}";

            var images = CharacterImageSetHelpers.GetImageSet(sheet);
            if (images.Count > 0)
            {
                var slides = new SlideShow { Width = 170, Height = 230 };
                slides.Images.AddRange(images.Values);
                CharacterImageHost.Content = slides;
            }

            HealthText.Text = StatLine("Health", sheet.Health, sheet.BaseHealth);
            StaminaText.Text = StatLine("Stamina", sheet.Stamina, sheet.BaseStamina);
            SkillText.Text = StatLine("Skill", sheet.Skill, sheet.BaseSkill);
            LuckText.Text = StatLine("Luck", sheet.Luck, sheet.BaseLuck);
            GoldText.Text = $"Gold  {sheet.Gold}";

            if (!string.IsNullOrWhiteSpace(game.LastOutcome))
            {
                var bonus = game.BonusStatRollAvailable || game.BonusAbilityAvailable
                    ? $" Bonus: {(game.BonusStatRollAvailable ? "stat roll" : string.Empty)}{(game.BonusStatRollAvailable && game.BonusAbilityAvailable ? ", " : string.Empty)}{(game.BonusAbilityAvailable ? "ability" : string.Empty)}."
                    : string.Empty;
                BookResultText.Text = $"Previous book: {game.LastOutcome}.{bonus}";
            }

            AbilitiesText.Text = sheet.Abilities.Count == 0
                ? "None"
                : string.Join(", ", sheet.Abilities);

            BuffsText.Text = sheet.ActiveBuffs.Count == 0
                ? "None"
                : string.Join("\n", sheet.ActiveBuffs.Select(buff =>
                    $"{buff.Source}: +{buff.Amount} {buff.Stat} ({buff.TurnsRemaining} turn{(buff.TurnsRemaining == 1 ? string.Empty : "s")} left)"));
        }

        private static string StatLine(string label, int current, int baseValue)
            => $"{label}  {current} / {(baseValue > 0 ? baseValue : current)}";
    }
}
