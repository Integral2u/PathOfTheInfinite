using PathOfTheInfinite.Controls;
using PathOfTheInfiniteCore.Interaction;
using PathOfTheInfiniteCore.World;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Xml.Serialization;

namespace PathOfTheInfinite.States
{
    /// <summary>
    /// Interaction logic for CharacterBuilder.xaml
    /// </summary>
    public partial class CharacterBuilder : UserControl
    {
        private readonly CharacterSheet CharacterSheet;
        private Dictionary<CharacterArchetype, BitmapImage> CharacterClasses = new()
        {
            [CharacterArchetype.BARBARIAN] = new BitmapImage(new Uri("/Assets/Icons/TypeBarbarian.png", UriKind.Relative)),
            [CharacterArchetype.THEIF] = new BitmapImage(new Uri("/Assets/Icons/TypeTheif.png", UriKind.Relative)),
            [CharacterArchetype.KNIGHT] = new BitmapImage(new Uri("/Assets/Icons/TypeKnight.png", UriKind.Relative)),
            [CharacterArchetype.WIZARD] = new BitmapImage(new Uri("/Assets/Icons/TypeWizard.png", UriKind.Relative))
        };
        
        public int AvailablePoints { get; set; }
        public Action ResetRoller { get; set; }
        public Action OnCancel { get; set; }
        public Action<CharacterSheet> OnContinue { get; set; }
        private bool HasRolled { get; set; } = false;
        public CharacterBuilder()
        {
            CharacterSheet = new CharacterSheet()
            {
                Level = 0,
                Name = "Thorgar",
                Class = CharacterArchetype.BARBARIAN,
                Gender = Gender.Male,
                Gold = GameLogic.StartingGold,
                EditMode = true
            };
            InitializeComponent();
            InitializeCharacter(null, false);
        }
        public CharacterBuilder(CharacterSheet sheet, bool roll)
        {
            CharacterSheet = sheet;
            CharacterSheet.EditMode = true;
            InitializeComponent();
            InitializeCharacter(sheet, roll);
        }

        private void InitializeCharacter(CharacterSheet? sheet, bool roll)
        {
            HasRolled = roll;
            AvailablePoints = sheet == null ? GameLogic.InitialPlayerPoints : (sheet.Health + sheet.Skill + sheet.Stamina + sheet.Luck);
            ClassView.ViewImage = CharacterClasses[CharacterSheet.Class];
            GenderText.Text = CharacterSheet.Gender.ToString();
            CharacterNameBox.Text = CharacterSheet.Name;
            var step = 1f / CharacterSheet.MaxValue;
            HealthSlider.Step = step;
            SkillSlider.Step = step;
            StaminaSlider.Step = step;
            LuckSlider.Step = step;
            var stats = sheet == null ? CharacterHelper.GetDefaultStats(CharacterSheet.Class, AvailablePoints - 5) : CharacterSheet.Stats;            
            foreach (var s in stats)
            {
                if (s.Key.Equals(nameof(CharacterSheet.Gold), StringComparison.InvariantCultureIgnoreCase))
                    continue;
                AvailablePoints -= s.Value;
                CharacterSheet.SetStat(s.Key, s.Value);
                SetSlider(s.Key, s.Value);
            }
            EnableDisableSliders();
            if (!roll) ResetRoller?.Invoke();

        }

        private void EnableDisableSliders()
        {
            var enable = AvailablePoints > 0;
            HealthSlider.SetPlusEnabled(enable);
            StaminaSlider.SetPlusEnabled(enable);
            SkillSlider.SetPlusEnabled(enable);
            LuckSlider.SetPlusEnabled(enable);
            PointsText.Text = $"Available Points {AvailablePoints}";
            ContinueButton.IsEnabled = HasRolled && AvailablePoints <= 0 && !string.IsNullOrWhiteSpace(CharacterNameBox.Text);
        }
        private void SetSlider(string key, int value)
        {
            var v = (float)value / CharacterSheet.MaxValue;
            if (key.Equals(nameof(CharacterSheet.Health), StringComparison.InvariantCultureIgnoreCase))
            {
                HealthText.Text = $"Health {CharacterSheet.Health}";
                HealthSlider.SetPercentage(v);
            }
            if (key.Equals(nameof(CharacterSheet.Stamina), StringComparison.InvariantCultureIgnoreCase))
            {
                StaminaText.Text = $"Stamina {CharacterSheet.Stamina}";
                StaminaSlider.SetPercentage(v);
            }
            if (key.Equals(nameof(CharacterSheet.Skill), StringComparison.InvariantCultureIgnoreCase))
            {
                SkillText.Text = $"Skill {CharacterSheet.Skill}";
                SkillSlider.SetPercentage(v);
            }
            if (key.Equals(nameof(CharacterSheet.Luck), StringComparison.InvariantCultureIgnoreCase))
            {
                LuckText.Text = $"Luck {CharacterSheet.Luck}";
                LuckSlider.SetPercentage(v);
            }
        }

        private void SwapGenderClick(object sender, EventArgs e)
        {
            CharacterSheet.Gender = CharacterSheet.Gender.Next();
            GenderText.Text = CharacterSheet.Gender.ToString();
        }

        private void PreviousClassClick(object sender, EventArgs e)
        {
            CharacterSheet.Class = CharacterSheet.Class.Previous();
            ClassView.ViewImage = CharacterClasses[CharacterSheet.Class];
            CharacterSheet.ImageSetVariant = 1;
            InitializeCharacter(null,false);
        }

        private void NextClassClick(object sender, EventArgs e)
        {
            CharacterSheet.Class = CharacterSheet.Class.Next();
            ClassView.ViewImage = CharacterClasses[CharacterSheet.Class];
            CharacterSheet.ImageSetVariant = 1;
            InitializeCharacter(null,false);
        }

        private void CharacterNameBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (CharacterSheet == null) return;
            CharacterSheet.Name = CharacterNameBox.Text;
            if (ContinueButton == null) return;
            ContinueButton.IsEnabled = HasRolled && AvailablePoints <= 0 && !string.IsNullOrWhiteSpace(CharacterNameBox.Text);
        }        

        private bool _suppressSliderEvent;
        private void HealthSlider_OnSliderChanged(object sender, EventArgs e)
        {
            if (CharacterSheet == null || _suppressSliderEvent) return;

            int current = CharacterSheet.Health;
            int target = (int)Math.Round(HealthSlider.GetPercentage() * CharacterSheet.MaxValue);
            target = Math.Min(target, current + AvailablePoints);
            target = Math.Clamp(target, 0, CharacterSheet.MaxValue);

            if (target != current)
            {
                CharacterSheet.Health = target;
                AvailablePoints += current - target;      // refund or spend only the real delta
                HealthText.Text = $"Health {CharacterSheet.Health}";
                EnableDisableSliders();
                _suppressSliderEvent = true;                  // SetPercentage re-fires this handler
                HealthSlider.SetPercentage(target / (float)CharacterSheet.MaxValue);
                _suppressSliderEvent = false;
            }
        }

        private void SkillSlider_OnSliderChanged(object sender, EventArgs e)
        {
            if (CharacterSheet == null|| _suppressSliderEvent) return;

            int current = CharacterSheet.Skill;
            int target = (int)Math.Round(SkillSlider.GetPercentage() * CharacterSheet.MaxValue);
            target = Math.Min(target, current + AvailablePoints);
            target = Math.Clamp(target, 0, CharacterSheet.MaxValue);

            if (target != current)
            {
                CharacterSheet.Skill = target;
                AvailablePoints += current - target;      // refund or spend only the real delta
                SkillText.Text = $"Skill {CharacterSheet.Skill}";
                EnableDisableSliders();
                _suppressSliderEvent = true;                  // SetPercentage re-fires this handler
                SkillSlider.SetPercentage(target / (float)CharacterSheet.MaxValue);
                _suppressSliderEvent = false;
            }
        }

        private void StaminaSlider_OnSliderChanged(object sender, EventArgs e)
        {
            if (CharacterSheet == null || _suppressSliderEvent) return;

            int current = CharacterSheet.Stamina;
            int target = (int)Math.Round(StaminaSlider.GetPercentage() * CharacterSheet.MaxValue);
            target = Math.Min(target, current + AvailablePoints);
            target = Math.Clamp(target, 0, CharacterSheet.MaxValue);

            if (target != current)
            {
                CharacterSheet.Stamina = target;
                AvailablePoints += current - target;      // refund or spend only the real delta
                StaminaText.Text = $"Stamina {CharacterSheet.Stamina}";
                EnableDisableSliders();
                _suppressSliderEvent = true;                  // SetPercentage re-fires this handler
                StaminaSlider.SetPercentage(target / (float)CharacterSheet.MaxValue);
                _suppressSliderEvent = false;
            }
        }

        private void LuckSlider_OnSliderChanged(object sender, EventArgs e)
        {
            if (CharacterSheet == null || _suppressSliderEvent) return;

            int current = CharacterSheet.Luck;
            int target = (int)Math.Round(LuckSlider.GetPercentage() * CharacterSheet.MaxValue);
            target = Math.Min(target, current + AvailablePoints);
            target = Math.Clamp(target, 0, CharacterSheet.MaxValue);

            if (target != current)
            {
                CharacterSheet.Luck = target;
                AvailablePoints += current - target;      // refund or spend only the real delta
                LuckText.Text = $"Luck {CharacterSheet.Luck}";
                EnableDisableSliders();
                _suppressSliderEvent = true;                  // SetPercentage re-fires this handler
                LuckSlider.SetPercentage(target / (float)CharacterSheet.MaxValue);
                _suppressSliderEvent = false;
            }
        }

        public void OnRoll()
        {
            PreviousClassButton.IsEnabled = false;
            NextClassButton.IsEnabled = false;

        }
        public void AddPoints(int p)
        {
            AvailablePoints += p;
            PreviousClassButton.IsEnabled = true;
            NextClassButton.IsEnabled = true;
            HasRolled = true;
            EnableDisableSliders();
        }

        public void ConfigureForBookProgress(int bonusPoints, bool requiresRoll)
        {
            PreviousClassButton.IsEnabled = false;
            NextClassButton.IsEnabled = false;
            PreviousGenderButton.IsEnabled = false;
            NextGenderButton.IsEnabled = false;
            CharacterNameBox.IsReadOnly = true;
            CancelButton.Visibility = Visibility.Collapsed;
            HasRolled = !requiresRoll;
            if (bonusPoints > 0)
                AvailablePoints += bonusPoints;
            EnableDisableSliders();
        }

        public void AddBonusRoll(int points)
        {
            AvailablePoints += points;
            HasRolled = true;
            EnableDisableSliders();
        }

        private void CancelButton_OnClick(object sender, EventArgs e) => OnCancel?.Invoke();

        private void ContinueButton_OnClick(object sender, EventArgs e) => OnContinue?.Invoke(CharacterSheet);
    }
}
