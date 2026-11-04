using PathOfTheInfinite.Controls;
using PathOfTheInfiniteCore.Interaction;
using PathOfTheInfiniteCore.World;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace PathOfTheInfinite.States
{
    /// <summary>
    /// Interaction logic for CharacterDetailBuilder.xaml
    /// </summary>
    public partial class CharacterDetailBuilder : UserControl
    {
        public readonly CharacterSheet CharacterSheet;
        private readonly int ImageVariants;
        public Action OnCancel { get; set; }
        public Action<CharacterSheet> OnStart { get; set; }
        public Action OnNextImageVariant { get; set; }
        public Action OnPreviousImageVariant { get; set; }

        public string[] Abilities { get; set; }
        public InventoryItem[] InventoryList { get; set; }
        public List<InventoryItem> Stock { get; set; } = [];
        private int CurrentAbility1 = 0;
        private int CurrentAbility2 = 1;
        private bool _singleAbilityMode;
        private bool _applyPurchasesImmediately;
        private string[] _bookAbilityOptions = [];
        public Action? OnCharacterChanged { get; set; }
        public CharacterDetailBuilder()
        {
            CharacterSheet = new CharacterSheet()
            {
                Level = 0,
                Name = "Thorgar",
                Class = CharacterArchetype.BARBARIAN,
                Gender = Gender.Male,
                Gold = GameLogic.StartingGold
            };
            ImageVariants = CharacterImageSetHelpers.GetVariantCount(CharacterSheet);
            InitializeComponent();
            InitializeCharacter();

        }

        public CharacterDetailBuilder(CharacterSheet sheet)
        {
            CharacterSheet = sheet;
            ImageVariants = CharacterImageSetHelpers.GetVariantCount(CharacterSheet);
            InitializeComponent();
            InitializeCharacter();
        }
        private void InitializeCharacter()
        {
            Abilities = CharacterHelper.GetAbilitesFor(CharacterSheet.Class);
            InventoryList = [.. CharacterHelper.InventoryOptions().Where(p => p.Cost > 0)];
            Ability1Text.Text = Abilities[CurrentAbility1];
            Ability2Text.Text = Abilities[CurrentAbility2];
            SetInventoryItem(0);
            CharacterNameText.Text = CharacterSheet.Name;
            ImageSetText.Text = CharacterSheet.ImageSetVariant.ToString();
            GoldText.Text = CharacterSheet.Gold.ToString();
            EnableDisableButtons();
        }



        private void EnableDisableButtons()
        {
            PreviousImageSet.IsEnabled = NextImageSet.IsEnabled = ImageVariants > 1;
        }

        private void CancelButton_OnClick(object sender, EventArgs e) => OnCancel?.Invoke();

        public void ConfigureForBookProgress(bool bonusAbility)
        {
            _singleAbilityMode = true;
            _applyPurchasesImmediately = true;
            _bookAbilityOptions = bonusAbility
                ? CharacterHelper.GetAbilitesFor(CharacterSheet.Class)
                    .Where(ability => !CharacterSheet.HasAbility(ability))
                    .ToArray()
                : [];

            DetailsGrid.Visibility = Visibility.Collapsed;
            var showAbility = _bookAbilityOptions.Length > 0;
            BookAbilityPanel.Visibility = showAbility ? Visibility.Visible : Visibility.Collapsed;
            if (showAbility)
            {
                Abilities = _bookAbilityOptions;
                CurrentAbility1 = 0;
                BookAbilityText.Text = _bookAbilityOptions[0];
            }

            CancelButton.Text = "BACK";
            CancelButton.Visibility = Visibility.Visible;
            StartButton.Text = "BEGIN BOOK";
        }

        private void BookPreviousAbilityClick(object sender, EventArgs e)
        {
            if (_bookAbilityOptions.Length == 0) return;
            CurrentAbility1 = Mod(CurrentAbility1 - 1, _bookAbilityOptions.Length);
            BookAbilityText.Text = _bookAbilityOptions[CurrentAbility1];
        }

        private void BookNextAbilityClick(object sender, EventArgs e)
        {
            if (_bookAbilityOptions.Length == 0) return;
            CurrentAbility1 = Mod(CurrentAbility1 + 1, _bookAbilityOptions.Length);
            BookAbilityText.Text = _bookAbilityOptions[CurrentAbility1];
        }

        private void StartButton_OnClick(object sender, EventArgs e)
        {
            if (_singleAbilityMode)
            {
                if (_bookAbilityOptions.Length > 0)
                    CharacterSheet.AddAbility(BookAbilityText.Text);
            }
            else
            {
                CharacterSheet.AddAbility(Ability1Text.Text);
                CharacterSheet.AddAbility(Ability2Text.Text);
            }

            if (!_applyPurchasesImmediately)
            {
                foreach(var item in Stock)
                {
                    CharacterSheet.Inventory.Add(item);
                }
            }
            OnStart?.Invoke(CharacterSheet);
        }

        public void RefundPendingPurchases()
        {
            foreach (var item in Stock.ToList())
            {
                CharacterSheet.Gold += item.Cost;
                if (_applyPurchasesImmediately)
                    CharacterSheet.Inventory.Remove(item);
            }

            Stock.Clear();
            InventoryItems.Children.Clear();
            GoldText.Text = CharacterSheet.Gold.ToString();
            SetInventoryItem(CurrentInventoryIndex);
            OnCharacterChanged?.Invoke();
        }

        private void NextImageSetClick(object sender, EventArgs e)
        {
            OnNextImageVariant?.Invoke();
            ImageSetText.Text = CharacterSheet.ImageSetVariant.ToString();
        }
        private void PreviousImageSetClick(object sender, EventArgs e)
        {
            OnPreviousImageVariant?.Invoke();
            ImageSetText.Text = CharacterSheet.ImageSetVariant.ToString();
        }

        private static int Mod(int a, int n) => ((a % n) + n) % n;

        private void NextAbility1Click(object sender, EventArgs e)
        {
            if (Abilities.Length == 0) return;
            if (_singleAbilityMode)
            {
                CurrentAbility1 = Mod(CurrentAbility1 + 1, Abilities.Length);
            }
            else
            {
                var c = Mod(CurrentAbility1 + 1, Abilities.Length);
                while (c == CurrentAbility2) c = Mod(c + 1, Abilities.Length);
                CurrentAbility1 = c;
            }
            Ability1Text.Text = Abilities[CurrentAbility1];
        }

        private void PreviousAbility1Click(object sender, EventArgs e)
        {
            if (Abilities.Length == 0) return;
            if (_singleAbilityMode)
            {
                CurrentAbility1 = Mod(CurrentAbility1 - 1, Abilities.Length);
            }
            else
            {
                var c = Mod(CurrentAbility1 - 1, Abilities.Length);
                while (c == CurrentAbility2) c = Mod(c - 1, Abilities.Length);
                CurrentAbility1 = c;
            }
            Ability1Text.Text = Abilities[CurrentAbility1];
        }

        private void NextAbility2Click(object sender, EventArgs e)
        {
            if (_singleAbilityMode || Abilities.Length == 0) return;
            var c = Mod(CurrentAbility2 + 1, Abilities.Length);
            while (c == CurrentAbility1) c = Mod(c + 1, Abilities.Length);
            CurrentAbility2 = c;
            Ability2Text.Text = Abilities[CurrentAbility2];
        }
        private void PreviousAbility2Click(object sender, EventArgs e)
        {
            if (_singleAbilityMode || Abilities.Length == 0) return;
            var c = Mod(CurrentAbility2 - 1, Abilities.Length);
            while (c == CurrentAbility1) c = Mod(c - 1, Abilities.Length);
            CurrentAbility2 = c;
            Ability2Text.Text = Abilities[CurrentAbility2];
        }

        private int CurrentInventoryIndex;
        private Action OnBuyClick;
        private void SetInventoryItem(int v)
        {
            CurrentInventoryIndex = v;
            var item = InventoryList[v].Clone();
            InventoryCostText.Text = $"Cost {item.Cost}";
            InventoryText.Text = item.Name;
            if (item.Cost > CharacterSheet.Gold)
            {
                BuyButton.IsEnabled = false;
                OnBuyClick = new Action(() => { });
                return;
            }
            else
            {
                BuyButton.IsEnabled = true;


                OnBuyClick = new Action(() =>
                {
                    CharacterSheet.Gold -= item.Cost;
                    GoldText.Text = CharacterSheet.Gold.ToString();
                    SetInventoryItem(v);
                    Stock.Add(item);
                    if (_applyPurchasesImmediately)
                        CharacterSheet.Inventory.Add(item);
                    var button = new SimpleButton() { Text = item.Name.ToUpperInvariant() };
                    button.SoundEffect = UISoundEffects.ButtonB;
                    button.OnClick += (_, _) =>
                    {
                        CharacterSheet.Gold += item.Cost;
                        GoldText.Text = CharacterSheet.Gold.ToString();
                        Stock.Remove(item);
                        if (_applyPurchasesImmediately)
                            CharacterSheet.Inventory.Remove(item);
                        InventoryItems.Children.Remove(button);
                        SetInventoryItem(CurrentInventoryIndex);
                        OnCharacterChanged?.Invoke();
                    };
                    InventoryItems.Children.Add(button);
                    OnCharacterChanged?.Invoke();

                });
            }

        }

        private void BuyClick(object sender, EventArgs e) => OnBuyClick?.Invoke();

        private void NextInventoryClick(object sender, EventArgs e) => SetInventoryItem(Mod(CurrentInventoryIndex + 1, InventoryList.Length));

        private void PreviousInventoryClick(object sender, EventArgs e) => SetInventoryItem(Mod(CurrentInventoryIndex - 1, InventoryList.Length));
    }
}
