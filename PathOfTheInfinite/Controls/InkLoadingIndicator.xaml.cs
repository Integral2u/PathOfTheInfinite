using System.Windows.Controls;

namespace PathOfTheInfinite.Controls
{
    /// <summary>
    /// Three ink dots burning through transparent, yellow, red, and back again
    /// while a turn is generating, from the moment the player commits a choice
    /// until the first story token arrives.
    /// </summary>
    public partial class InkLoadingIndicator : UserControl
    {
        public InkLoadingIndicator() => InitializeComponent();
    }
}
