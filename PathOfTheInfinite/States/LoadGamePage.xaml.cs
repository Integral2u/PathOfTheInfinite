using PathOfTheInfinite.Controls;
using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.States;
using PathOfTheInfiniteCore.World;
using System;
using System.Collections.Generic;
using System.IO;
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
    /// Interaction logic for LoadGamePage.xaml
    /// </summary>
    public partial class LoadGamePage : UserControl
    {
        private Dictionary<CharacterArchetype, BitmapImage> CharacterClasses = new()
        {
            [CharacterArchetype.BARBARIAN] = new BitmapImage(new Uri("/Assets/Icons/TypeBarbarian.png", UriKind.Relative)),
            [CharacterArchetype.THEIF] = new BitmapImage(new Uri("/Assets/Icons/TypeTheif.png", UriKind.Relative)),
            [CharacterArchetype.KNIGHT] = new BitmapImage(new Uri("/Assets/Icons/TypeKnight.png", UriKind.Relative)),
            [CharacterArchetype.WIZARD] = new BitmapImage(new Uri("/Assets/Icons/TypeWizard.png", UriKind.Relative))
        };
        public IMainMenu MainMenu { get; }
        private SaveGame? SaveGame;
        public LoadGamePage()
        {
            InitializeComponent();
        }
        public LoadGamePage(IMainMenu mainMenu)
        {
            InitializeComponent();
            MainMenu = mainMenu;
            Loaded += LoadSavesAsync;
        }

        private async void LoadSavesAsync(object sender, RoutedEventArgs e)
        {
            var files = Directory.GetFiles(AppPaths.SaveFolderPath, "*.game");
            foreach (var f in files)
            {
                SaveGame = SaveGame.Load(f);
                if (SaveGame == null) continue;
                var name = System.IO.Path.GetFileNameWithoutExtension(f);
                var button = new TextImageButton()
                {
                    Text = name,
                    Source = CharacterClasses[SaveGame.CharacterSheet.Class]
                };
                button.OnClick += (_, _) => { 
                    LoadNameBox.Text = name; 
                    LoadButton.IsEnabled = true; 
                };
                SaveGames.Children.Add(button);
            }
        }
        private void LoadButton_OnClick(object sender, EventArgs e)
        {
            if(SaveGame == null) return;
            MainMenu.OnLoadGame?.Invoke(SaveGame);
        }
    }
}
