using PathOfTheInfinite.Controls;
using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.World;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace PathOfTheInfinite.Views.Pages
{
    /// <summary>
    /// Interaction logic for StoryPage.xaml
    /// </summary>
    public partial class StoryPage : UserControl
    {
        private readonly SaveGame _game;
        private readonly ReadingPager _pager;

        public StoryPage(SaveGame currentGame)
        {
            _game = currentGame;
            InitializeComponent();
            _pager = new ReadingPager(StoryViewport, StoryScroller, Story, PreviousPageButton, NextPageButton, PageIndicator);
            SetTurn(currentGame.Turn);
            Loaded += (_, _) => _pager.ResetToStart();
        }

        public void SetTurn(int turn)
        {
            CharacterLevel.Text = $"Book {StoryHelpers.IntToRoman(_game.CharacterSheet.Level + 1)}";
            if (GameEngine.DesignMode)
                CharacterLevel.Text += $"  -  Turn {turn}";
        }

        public void AppendStoryToken(string token)
        {
            if (string.IsNullOrEmpty(token)) return;

            Story.AppendToken(token);
            _pager.QueueUpdate();
        }

        public void ClearStoryPage()
        {
            Story.ClearPage();
            _pager.ResetToStart();
        }

        public async Task StreamStoryPageAsync(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            foreach (var word in text.Split(' '))
            {
                AppendStoryToken(word + " ");
                await Task.Delay(120);
            }
        }
    }
}
