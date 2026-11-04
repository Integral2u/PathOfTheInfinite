using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.World;
using System;
using System.Collections.Generic;
using System.Linq;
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
using System.Windows.Threading;

namespace PathOfTheInfinite.Views.Pages
{
    /// <summary>
    /// Interaction logic for StoryPage.xaml
    /// </summary>
    public partial class StoryPage : UserControl
    {
        private readonly SaveGame _game;
        private bool _autoFollow = true;
        private bool _scrollPending;

        public StoryPage(SaveGame currentGame)
        {
            _game = currentGame;
            InitializeComponent();
            SetTurn(currentGame.Turn);
            BeginLoading();
            Loaded += (_, _) =>
            {
                _autoFollow = true;
                QueuePageUpdate();
            };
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

            if (_autoFollow)
                QueueScrollToEnd();
            else
                QueuePageUpdate();
        }

        public void ClearStoryPage()
        {
            Story.ClearPage();
            BeginLoading();
            _autoFollow = true;
            StoryScroller.ScrollToTop();
            QueuePageUpdate();
        }

        /// <summary>Shows the pulsing ink dots while the turn waits for its first token.</summary>
        public void BeginLoading()
        {
            TurnLoading.Visibility = Visibility.Visible;
            _autoFollow = true;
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

        private void QueueScrollToEnd()
        {
            if (_scrollPending)
            {
                QueuePageUpdate();
                return;
            }

            _scrollPending = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                _scrollPending = false;
                if (_autoFollow)
                    StoryScroller.ScrollToEnd();
                UpdatePageControls();
            }));
        }

        private void QueuePageUpdate()
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(UpdatePageControls));
        }

        private void UpdatePageControls()
        {
            var scrollable = StoryScroller.ScrollableHeight;
            var offset = StoryScroller.VerticalOffset;

            PreviousPageButton.IsEnabled = offset > 0.5;
            NextPageButton.IsEnabled = offset < scrollable - 0.5;

            if (scrollable <= 0.5)
            {
                PageIndicator.Text = string.Empty;
                return;
            }

            var viewport = Math.Max(1, StoryScroller.ViewportHeight);
            var page = (int)Math.Round(offset / viewport) + 1;
            var total = Math.Max(1, (int)Math.Ceiling((scrollable + viewport) / viewport));
            PageIndicator.Text = $"{Math.Min(page, total)} / {total}";
        }

        private void PreviousPage_Click(object sender, RoutedEventArgs e)
        {
            _autoFollow = false;
            var target = Math.Max(0, StoryScroller.VerticalOffset - StoryScroller.ViewportHeight * 0.9);
            StoryScroller.ScrollToVerticalOffset(target);
            UpdatePageControls();
        }

        private void NextPage_Click(object sender, RoutedEventArgs e)
        {
            var target = StoryScroller.VerticalOffset + StoryScroller.ViewportHeight * 0.9;
            StoryScroller.ScrollToVerticalOffset(target);
            _autoFollow = target >= StoryScroller.ScrollableHeight - 1;
            UpdatePageControls();
        }

        private void StoryScroller_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            // Only treat a scroll as reader navigation when the content itself
            // did not grow; growth keeps the live page following the new text.
            if (Math.Abs(e.ExtentHeightChange) < 0.01)
                _autoFollow = StoryScroller.VerticalOffset >= StoryScroller.ScrollableHeight - 1;

            UpdatePageControls();
        }

        private void StoryScroller_SizeChanged(object sender, SizeChangedEventArgs e) => QueuePageUpdate();
    }
}
