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

namespace PathOfTheInfinite.Controls
{
    /// <summary>
    /// Interaction logic for TextImageButton.xaml
    /// </summary>
    public partial class TextImageButton : UserControl
    {
        public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        name: "Source",
        propertyType: typeof(ImageSource),
        ownerType: typeof(TextImageButton),
        typeMetadata: new PropertyMetadata(default(ImageSource)));
        public ImageSource? Source
        {
            get => (ImageSource?)GetValue(SourceProperty);
            set => SetValue(SourceProperty, value);
        }
        public UISoundEffects SoundEffect { get; set; } = UISoundEffects.ButtonA;

        public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        name: "Text",
        propertyType: typeof(string),
        ownerType: typeof(TextImageButton),
        typeMetadata: new PropertyMetadata(string.Empty));
        public string Text
        {
            get => (string)GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        public static readonly DependencyProperty ScaleTextToFitProperty = DependencyProperty.Register(
        name: "ScaleTextToFit",
        propertyType: typeof(bool),
        ownerType: typeof(TextImageButton),
        typeMetadata: new PropertyMetadata(false));
        /// <summary>
        /// When true, the label shrinks to fit a fixed-height button instead of
        /// wrapping. Use this for battle and chance action buttons.
        /// </summary>
        public bool ScaleTextToFit
        {
            get => (bool)GetValue(ScaleTextToFitProperty);
            set => SetValue(ScaleTextToFitProperty, value);
        }
        public event EventHandler? OnClick;
        public TextImageButton()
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
