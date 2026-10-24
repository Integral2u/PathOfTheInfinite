using PathOfTheInfiniteCore;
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
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace PathOfTheInfinite.Views.Pages
{
    /// <summary>
    /// Interaction logic for StoryPage.xaml
    /// </summary>
    public partial class StoryPage : UserControl
    {
        private readonly SaveGame _game;

        public StoryPage(SaveGame currentGame)
        {
            _game = currentGame;
            InitializeComponent();
            SetTurn(currentGame.Turn);
        }

        public void SetTurn(int turn)
        {
            CharacterLevel.Text = $"Book {StoryHelpers.IntToRoman(_game.CharacterSheet.Level + 1)}";
            if (GameEngine.DesignMode)
                CharacterLevel.Text += $"  -  Turn {turn}";
        }

        public void AppendStoryToken(string token) => Story.AppendToken(token);

        public void ClearStoryPage() => Story.ClearPage();

        public async Task StreamStoryPageAsync(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            foreach (var word in text.Split(' '))
            {
                Story.AppendToken(word + " ");
                await Task.Delay(120);
            }
        }
    }
}
