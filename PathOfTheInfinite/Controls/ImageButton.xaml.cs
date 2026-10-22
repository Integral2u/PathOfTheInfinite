using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace PathOfTheInfinite.Controls
{
    /// <summary>
    /// Interaction logic for ImageButton.xaml
    /// A transparent-backed icon button: 50% white glyph highlight on hover while
    /// enabled, 50% opacity while disabled. Fires <see cref="OnClick"/> on press,
    /// matching <see cref="SimpleButton"/>.
    /// </summary>
    public partial class ImageButton : UserControl
    {
        public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        name: "Source",
        propertyType: typeof(ImageSource),
        ownerType: typeof(ImageButton),
        typeMetadata: new PropertyMetadata(default(ImageSource)));
        public ImageSource? Source
        {
            get => (ImageSource?)GetValue(SourceProperty);
            set => SetValue(SourceProperty, value);
        }
        public UISoundEffects SoundEffect { get; set; } = UISoundEffects.ButtonA;
        public event EventHandler? OnClick;

        public ImageButton()
        {
            InitializeComponent();
        }

        private void Click(object sender, MouseButtonEventArgs e)
        {
            MainWindow.PlayUISoundEffect(SoundEffect);
            OnClick?.Invoke(this, e);
        }
    }
}
