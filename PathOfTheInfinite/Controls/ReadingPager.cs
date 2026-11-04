using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Threading;

namespace PathOfTheInfinite.Controls
{
    /// <summary>
    /// Shared page-by-page navigation for the book's reading pages.
    ///
    /// Paging by a raw viewport height still cuts the last line in half, so the
    /// same line is visible at the bottom of one page and the top of the next.
    /// Instead the viewport is snapped to a whole number of text lines and the
    /// scroller moves exactly that many lines at a time. Pages therefore tile
    /// the text with no repeated or clipped lines.
    /// </summary>
    public sealed class ReadingPager
    {
        private readonly FrameworkElement _viewportHost;
        private readonly ScrollViewer _scroller;
        private readonly TextBlock _text;
        private readonly Button _previousButton;
        private readonly Button _nextButton;
        private readonly TextBlock _pageIndicator;
        private bool _autoFollow = true;
        private bool _updateQueued;

        public ReadingPager(
            FrameworkElement viewportHost,
            ScrollViewer scroller,
            TextBlock text,
            Button previousButton,
            Button nextButton,
            TextBlock pageIndicator)
        {
            _viewportHost = viewportHost;
            _scroller = scroller;
            _text = text;
            _previousButton = previousButton;
            _nextButton = nextButton;
            _pageIndicator = pageIndicator;

            _scroller.ScrollChanged += OnScrollChanged;
            _scroller.SizeChanged += (_, _) => QueueUpdate();
            _scroller.Loaded += (_, _) => QueueUpdate();
            _viewportHost.SizeChanged += (_, _) => QueueUpdate();
            _viewportHost.Loaded += (_, _) => QueueUpdate();
            _previousButton.Click += (_, _) => PreviousPage();
            _nextButton.Click += (_, _) => NextPage();
        }

        /// <summary>
        /// The height the scroller may occupy. This comes from the surrounding
        /// stretched grid, not from the scroller itself: sizing to the current
        /// viewport would lock a freshly streamed page at a single line.
        /// </summary>
        private double AvailableHeight => _viewportHost.ActualHeight;

        /// <summary>True while new text should keep the live page pinned to the end.</summary>
        public bool AutoFollow => _autoFollow;

        /// <summary>The height of one page: a whole number of text lines.</summary>
        private double PageStep => Math.Max(1, _scroller.ViewportHeight);

        private double LineHeight =>
            !double.IsNaN(_text.LineHeight) && _text.LineHeight > 0 ? _text.LineHeight : 32;

        public void ResetToStart()
        {
            _autoFollow = true;
            _text.MinHeight = 0;
            ScrollTo(0);
            QueueUpdate();
        }

        /// <summary>Follow newly appended text until the reader pages backward.</summary>
        public void FollowEnd()
        {
            _autoFollow = true;
            QueueUpdate();
        }

        public void QueueUpdate()
        {
            if (_updateQueued) return;

            _updateQueued = true;
            _scroller.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                _updateQueued = false;
                Update();
            }));
        }

        private void Update()
        {
            SnapViewportToLines();
            PadLastPage();

            var step = PageStep;
            if (_autoFollow)
                FollowTextEnd(step);

            var scrollable = _scroller.ScrollableHeight;
            var offset = _scroller.VerticalOffset;
            var lastIndex = LastPageIndex(scrollable, step);
            var index = CurrentPageIndex(step);

            _previousButton.IsEnabled = index > 0 || offset > 0.5;
            _nextButton.IsEnabled = index < lastIndex;

            if (scrollable <= 0.5)
            {
                _pageIndicator.Text = string.Empty;
                return;
            }

            var page = Math.Clamp(index + 1, 1, lastIndex + 1);
            _pageIndicator.Text = $"{page} / {lastIndex + 1}";
        }

        /// <summary>
        /// Turns to the page that holds the newest line as text streams in, so
        /// the live view always sits on a whole-page boundary.
        /// </summary>
        private void FollowTextEnd(double step)
        {
            var page = Math.Max(0, (int)Math.Floor((TextHeight() - 0.5) / step));
            ScrollTo(Math.Min(page * step, _scroller.ScrollableHeight));
        }

        private int CurrentPageIndex(double step)
            => PageIndex(_scroller.VerticalOffset, step);

        private void ScrollTo(double offset)
            => _scroller.ScrollToVerticalOffset(offset);

        /// <summary>Bottom of the last laid-out text line, in text-block coordinates.</summary>
        private double TextHeight()
        {
            var lastLine = _text.ContentEnd.GetCharacterRect(LogicalDirection.Backward);
            if (lastLine.IsEmpty) return 0;

            var height = lastLine.Bottom;
            if (_text.Text.EndsWith('\n'))
                height += LineHeight;

            // A glyph's rect ends above its line box (there is leading below the
            // baseline). Snap up to the line boundary so the final page starts on
            // a whole line instead of overlapping the page before it.
            var lineHeight = LineHeight;
            return Math.Ceiling(height / lineHeight) * lineHeight;
        }

        /// <summary>
        /// Shrinks the viewport to a whole number of lines so a page never ends
        /// in the middle of a line. The leftover height (less than one line)
        /// stays blank below the page.
        /// </summary>
        private void SnapViewportToLines()
        {
            var available = AvailableHeight;
            if (available <= 0) return;

            var lineHeight = LineHeight;
            var chrome = Math.Max(0, _scroller.ActualHeight - _scroller.ViewportHeight);
            var lines = Math.Max(1, (int)Math.Floor((available - chrome + 0.5) / lineHeight));
            var desired = lines * lineHeight + chrome;

            if (double.IsNaN(_scroller.Height) || Math.Abs(_scroller.Height - desired) > 0.5)
                _scroller.Height = desired;
        }

        /// <summary>
        /// Adds blank space under the last line until the text fills a whole
        /// number of pages. Without it the final page has to overlap the one
        /// before to bring the tail into view.
        /// </summary>
        private void PadLastPage()
        {
            if (_scroller.ViewportHeight <= 0) return;

            var textHeight = TextHeight();
            if (textHeight <= 0)
            {
                _text.MinHeight = 0;
                return;
            }

            var lineHeight = LineHeight;
            var linesPerPage = Math.Max(1, (int)Math.Round(_scroller.ViewportHeight / lineHeight));
            var lines = (int)Math.Round(textHeight / lineHeight);
            var remainder = lines % linesPerPage;
            var padding = remainder == 0 ? 0 : (linesPerPage - remainder) * lineHeight;
            var desired = textHeight + padding;

            if (Math.Abs(_text.MinHeight - desired) > 0.5)
                _text.MinHeight = desired;
        }

        private static int PageIndex(double offset, double step)
            => (int)Math.Floor(offset / step + 0.001);

        private static int LastPageIndex(double scrollable, double step)
            => (int)Math.Floor((scrollable + 0.5) / step);

        private void PreviousPage()
        {
            var step = PageStep;
            var index = CurrentPageIndex(step);
            var target = Math.Max(0, (index - 1) * step);

            _autoFollow = false;
            ScrollTo(target);
            Update();
        }

        private void NextPage()
        {
            var step = PageStep;
            var index = CurrentPageIndex(step);
            var target = Math.Min((index + 1) * step, LastPageIndex(_scroller.ScrollableHeight, step) * step);

            _autoFollow = false;
            ScrollTo(target);
            Update();
        }

        private void OnScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            // Auto-follow ends only when the reader uses the page buttons, so a
            // scroll caused by the live page itself never turns it off.
            Update();
        }
    }
}
