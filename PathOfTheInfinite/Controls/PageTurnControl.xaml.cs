using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace PathOfTheInfinite.Controls;

public enum PageRevealStyle
{
    /// <summary>No fade-in on the new content — used when the content reveals itself, e.g. a BurningTextBlock streaming tokens in.</summary>
    External,

    /// <summary>Fades the new content in (Opacity 0 -> 1) — for static content with no reveal animation of its own.</summary>
    Fade,
}

/// <summary>
/// Wraps a page's content (background AND content — see PageBackground/ContentPadding).
/// TurnAsync fades the current content out, swaps it, then optionally fades the new
/// content in. No turn illusion — see chat history for the several attempts that came
/// before this; plain and reliable won out.
/// </summary>
public partial class PageTurnControl : UserControl
{
    public static readonly DependencyProperty PageContentProperty = DependencyProperty.Register(
        nameof(PageContent), typeof(object), typeof(PageTurnControl),
        new PropertyMetadata(null, OnPageContentChanged));

    public static readonly DependencyProperty PageBackgroundProperty = DependencyProperty.Register(
        nameof(PageBackground), typeof(Brush), typeof(PageTurnControl), new PropertyMetadata(null));

    public static readonly DependencyProperty ContentPaddingProperty = DependencyProperty.Register(
        nameof(ContentPadding), typeof(Thickness), typeof(PageTurnControl), new PropertyMetadata(new Thickness(0)));

    /// <summary>Kept for call-site compatibility (BookPageView sets it); unused now that there's no directional animation.</summary>
    public static readonly DependencyProperty IsLeftPageProperty = DependencyProperty.Register(
        nameof(IsLeftPage), typeof(bool), typeof(PageTurnControl), new PropertyMetadata(true));

    public object? PageContent { get => GetValue(PageContentProperty); set => SetValue(PageContentProperty, value); }
    public Brush? PageBackground { get => (Brush?)GetValue(PageBackgroundProperty); set => SetValue(PageBackgroundProperty, value); }
    public Thickness ContentPadding { get => (Thickness)GetValue(ContentPaddingProperty); set => SetValue(ContentPaddingProperty, value); }
    public bool IsLeftPage { get => (bool)GetValue(IsLeftPageProperty); set => SetValue(IsLeftPageProperty, value); }

    public int FadeMilliseconds { get; set; } = 200;

    public PageTurnControl() => InitializeComponent();

    private static void OnPageContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((PageTurnControl)d).PartContentHost.Content = e.NewValue;

    /// <summary>
    /// Fades the current content out, swaps it — set PageContent inside
    /// <paramref name="setNewContent"/> — then fades the new content in if
    /// <paramref name="reveal"/> is Fade, or just shows it immediately if External (e.g.
    /// a BurningTextBlock that reveals itself via streaming).
    /// </summary>
    public async Task TurnAsync(Action setNewContent, PageRevealStyle reveal = PageRevealStyle.External)
    {
        await FadeAsync(1, 0);

        setNewContent();

        if (reveal == PageRevealStyle.Fade)
        {
            await FadeAsync(0, 1);
        }
        else
        {
            PartContentHost.BeginAnimation(OpacityProperty, null); // clear any leftover animation from a prior call
            PartContentHost.Opacity = 1;
        }
    }

    private Task FadeAsync(double from, double to)
    {
        PartContentHost.Opacity = from;
        var tcs = new TaskCompletionSource();
        var anim = new DoubleAnimation
        {
            To = to,
            Duration = TimeSpan.FromMilliseconds(FadeMilliseconds),
        };
        anim.Completed += (_, _) => tcs.TrySetResult();
        PartContentHost.BeginAnimation(OpacityProperty, anim);
        return tcs.Task;
    }
}
