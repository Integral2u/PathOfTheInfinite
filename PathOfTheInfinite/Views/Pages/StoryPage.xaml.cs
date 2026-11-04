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
            _pager = new ReadingPager(StoryScroller, Story, PreviousPageButton, NextPageButton, PageIndicator);
            SetTurn(currentGame.Turn);
            BeginLoading();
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

            if (token.Any(c => !char.IsWhiteSpace(c)))
                HideLoading();

            Story.AppendToken(token);
            _pager.QueueUpdate();
        }

        public void ClearStoryPage()
        {
            Story.ClearPage();
            BeginLoading();
            _pager.ResetToStart();
        }

        /// <summary>Shows the pulsing ink dots while the turn waits for its first token.</summary>
        public void BeginLoading()
        {
            TurnLoading.Visibility = Visibility.Visible;
            _pager.FollowEnd();
        }

        public void HideLoading() => TurnLoading.Visibility = Visibility.Collapsed;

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
