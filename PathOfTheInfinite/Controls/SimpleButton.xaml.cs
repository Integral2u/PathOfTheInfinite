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
    /// Interaction logic for SimpleButton.xaml
    /// </summary>
    public partial class SimpleButton : UserControl
    {
        public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        name: "Text",                            
        propertyType: typeof(string),                    
        ownerType: typeof(SimpleButton),         
        typeMetadata: new PropertyMetadata(string.Empty));
        public string Text
        {
            get => (string)GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }
        public UISoundEffects SoundEffect { get; set; } = UISoundEffects.ButtonA;
        public event EventHandler? OnClick;
        
        public SimpleButton()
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
