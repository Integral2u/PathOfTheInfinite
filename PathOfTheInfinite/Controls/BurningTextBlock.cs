using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace PathOfTheInfinite.Controls;

/// <summary>
/// A TextBlock that reveals appended text one token at a time via a color animation from a
/// warm "ember" tone to settled dark ink — meant to read as text scorching into place on
/// parchment, not literal fire. Deliberately no blur/glow Effect per run: WPF's Effect
/// property lives on UIElement, not on Inline/Run (a flow-content element), so a per-run
/// glow would need each token wrapped in an InlineUIContainer hosting a real UIElement —
/// meaningfully more complex and not implemented here. The color-only version below is
/// simpler, definitely uses valid WPF APIs, and still reads as a burn-in rather than a flat
/// pop-in.
///
/// Intended use: call <see cref="AppendToken"/> once per token as it streams in from
/// generation. The reveal animation gives slow generation a deliberate, atmospheric
/// justification rather than feeling like lag — see the original ask this was built for.
///
/// A WPF TextBlock cannot be selected, so the whole page is copied instead: right-click
/// for "Copy story", or click the text and press Ctrl+C.
/// </summary>
public class BurningTextBlock : TextBlock
{
    /// <summary>Bright warm "just scorched" starting color.</summary>
    public Color EmberColor { get; set; } = Color.FromRgb(0xD9, 0x64, 0x2B);

    /// <summary>Settled dark sepia ink color the text animates toward.</summary>
    public Color InkColor { get; set; } = Color.FromRgb(0x28, 0x21, 0x1A);

    public int RevealMilliseconds { get; set; } = 600;

    public BurningTextBlock()
    {
        // TextBlock has no text selection, so offer a copy path on the page.
        Focusable = true;
        var copy = new MenuItem { Header = "Copy story" };
        copy.Click += (_, _) => CopyAll();
        ContextMenu = new ContextMenu { Items = { copy } };
        KeyDown += OnKeyDown;
        // A plain TextBlock does not take focus on click, so Ctrl+C would never
        // reach the handler without this.
        MouseLeftButtonDown += (_, _) => Focus();
    }

    public void AppendToken(string token)
    {
        if (string.IsNullOrEmpty(token)) return;

        var brush = new SolidColorBrush(EmberColor); // fresh instance, not frozen — animatable
        var run = new Run(token) { Foreground = brush };
        Inlines.Add(run);

        var anim = new ColorAnimation
        {
            To = InkColor,
            Duration = TimeSpan.FromMilliseconds(RevealMilliseconds),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut },
        };
        brush.BeginAnimation(SolidColorBrush.ColorProperty, anim);
    }

    /// <summary>Starts a fresh page of text — clears prior runs.</summary>
    public void ClearPage() => Inlines.Clear();

    /// <summary>The page's text, without any markup, ready for the clipboard.</summary>
    public string StoryText
    {
        get
        {
            var builder = new StringBuilder();
            foreach (var inline in Inlines)
            {
                if (inline is Run run) builder.Append(run.Text);
            }
            return builder.ToString();
        }
    }

    /// <summary>Copies the whole page. Ctrl+C and the context menu both land here.</summary>
    public void CopyAll()
    {
        var text = StoryText;
        if (string.IsNullOrWhiteSpace(text)) return;

        try
        {
            Clipboard.SetText(text);
        }
        catch
        {
            // The clipboard can be briefly locked by another process; a copy
            // that fails must never break the story view.
        }
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.C && (Keyboard.Modifiers & ModifierKeys.Control) != 0)
        {
            CopyAll();
            e.Handled = true;
        }
    }
}
