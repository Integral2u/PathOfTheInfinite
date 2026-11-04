using PathOfTheInfinite.Controls;
using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.World;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace PathOfTheInfinite.Views.Pages
{
    /// <summary>
    /// Interaction logic for ProloguePage.xaml
    /// </summary>
    public partial class ProloguePage : UserControl
    {
        private readonly ReadingPager _pager;

        public ProloguePage()
        {
            InitializeComponent();
            _pager = new ReadingPager(StoryViewport, StoryScroller, Story, PreviousPageButton, NextPageButton, PageIndicator);
        }

        public ProloguePage(SaveGame currentGame) : this()
        {
            CharacterLevel.Text = $"Book {StoryHelpers.IntToRoman(currentGame.CharacterSheet.Level + 1)} Prologue";
            Loaded += async (_, _) => await StreamStoryPageAsync(currentGame.Prologue);
        }

        public ProloguePage(string title, string text) : this()
        {
            CharacterLevel.Text = title;
            Loaded += async (_, _) => await StreamStoryPageAsync(text);
        }

        private async Task StreamStoryPageAsync(string text)
        {
            if (string.IsNullOrEmpty(text)) return;

            _pager.ResetToStart();
            foreach (var word in text.Split(' '))
            {
                Story.AppendToken(word + " ");
                _pager.QueueUpdate();
                await Task.Delay(120);
            }
        }
    }
}
