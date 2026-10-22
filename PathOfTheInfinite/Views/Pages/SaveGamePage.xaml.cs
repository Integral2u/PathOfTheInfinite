using PathOfTheInfinite.Controls;
using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.States;
using PathOfTheInfiniteCore.World;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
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

namespace PathOfTheInfinite.Views.Pages
{
    /// <summary>
    /// Interaction logic for SaveGamePage.xaml
    /// </summary>
    public partial class SaveGamePage : UserControl
    {
        private Dictionary<CharacterArchetype, BitmapImage> CharacterClasses = new()
        {
            [CharacterArchetype.BARBARIAN] = new BitmapImage(new Uri("/Assets/Icons/TypeBarbarian.png", UriKind.Relative)),
            [CharacterArchetype.THEIF] = new BitmapImage(new Uri("/Assets/Icons/TypeTheif.png", UriKind.Relative)),
            [CharacterArchetype.KNIGHT] = new BitmapImage(new Uri("/Assets/Icons/TypeKnight.png", UriKind.Relative)),
            [CharacterArchetype.WIZARD] = new BitmapImage(new Uri("/Assets/Icons/TypeWizard.png", UriKind.Relative))
        };
        public IMainWindow Window { get; }
        public IStartGame StartGame { get; }

        public SaveGamePage()
        {
            InitializeComponent();
        }
        public SaveGamePage(IMainWindow window, IStartGame startGame)
        {
            InitializeComponent();
            Window = window;
            StartGame = startGame;
            
            Loaded += LoadSavesAsync;
            
        }

        private async void LoadSavesAsync(object sender, RoutedEventArgs e)
        {
            var files = Directory.GetFiles(AppPaths.SaveFolderPath, "*.game");
            foreach (var f in files)
            {
                var s = SaveGame.Load(f);
                if (s == null) continue;
                var name = System.IO.Path.GetFileNameWithoutExtension(f);
                var button = new TextImageButton()
                {
                    Text = name,
                    Source = CharacterClasses[s.CharacterSheet.Class]                   
                };
                button.OnClick += (_, _) => { SaveNameBox.Text = name; };
                SaveGames.Children.Add(button);
            }
        }

        private void SaveNameBox_TextChanged(object sender, TextChangedEventArgs e) => EnableDisableButtons();

        private void EnableDisableButtons() => SaveButton.IsEnabled = !string.IsNullOrWhiteSpace(SaveNameBox.Text);

        private async void SaveButton_OnClick(object sender, EventArgs e)
        {
            var path = System.IO.Path.Combine(AppPaths.SaveFolderPath, $"{SaveNameBox.Text}.game");
            StartGame.CurrentGame.SaveFile = path;
            if(!StartGame.CurrentGame.Save(out _))
            {
                await Window.ShowDialog("Error", $"Failed to save {SaveNameBox.Text}", DialogOptions.OK);
            }
            StartGame.RestorePreviousRightContent();
        }
    }
}
