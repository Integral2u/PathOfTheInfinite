using PathOfTheInfinite.Controls;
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
        public CharacterDetailBuilder()
        {
            CharacterSheet = new CharacterSheet()
            {
                Level = 0,
                Name = "Thorgar",
                Class = CharacterArchetype.BARBARIAN,
                Gender = Gender.Male,
                Gold = 30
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

        private void StartButton_OnClick(object sender, EventArgs e)
        {
            CharacterSheet.AddAbility(Ability1Text.Text);
            CharacterSheet.AddAbility(Ability2Text.Text);
            foreach(var item in Stock)
            {
                CharacterSheet.Inventory.Add(item);
            }
            OnStart?.Invoke(CharacterSheet);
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
            var c = Mod(CurrentAbility1 + 1, Abilities.Length);
            while (c == CurrentAbility2) c = Mod(c + 1, Abilities.Length);
            CurrentAbility1 = c;
            Ability1Text.Text = Abilities[CurrentAbility1];
        }

        private void PreviousAbility1Click(object sender, EventArgs e)
        {
            var c = Mod(CurrentAbility1 - 1, Abilities.Length);
            while (c == CurrentAbility2) c = Mod(c - 1, Abilities.Length);
            CurrentAbility1 = c;
            Ability1Text.Text = Abilities[CurrentAbility1];
        }

        private void NextAbility2Click(object sender, EventArgs e)
        {
            var c = Mod(CurrentAbility2 + 1, Abilities.Length);
            while (c == CurrentAbility1) c = Mod(c + 1, Abilities.Length);
            CurrentAbility2 = c;
            Ability2Text.Text = Abilities[CurrentAbility2];
        }
        private void PreviousAbility2Click(object sender, EventArgs e)
        {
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
                    var button = new SimpleButton() { Text = item.Name };
                    button.SoundEffect = UISoundEffects.ButtonB;
                    button.OnClick += (_, _) =>
                    {
                        CharacterSheet.Gold += item.Cost;
                        GoldText.Text = CharacterSheet.Gold.ToString();
                        Stock.Remove(item);
                        InventoryItems.Children.Remove(button);
                    };
                    InventoryItems.Children.Add(button);

                });
            }

        }

        private void BuyClick(object sender, EventArgs e) => OnBuyClick?.Invoke();

        private void NextInventoryClick(object sender, EventArgs e) => SetInventoryItem(Mod(CurrentInventoryIndex + 1, Abilities.Length));

        private void PreviousInventoryClick(object sender, EventArgs e) => SetInventoryItem(Mod(CurrentInventoryIndex - 1, Abilities.Length));
    }
}
