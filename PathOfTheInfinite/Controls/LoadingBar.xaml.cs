using System;
using System.Collections.Generic;
using System.Reflection;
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
    /// Interaction logic for LoadingBar.xaml
    /// </summary>
    public partial class LoadingBar : UserControl
    {
        private static int LoadingStart = 45;
        private static int LoadingEnd = 585;
        private static int LoadingWidth = LoadingEnd - LoadingStart;
        public static readonly DependencyProperty HideBackgroundProperty = DependencyProperty.Register(
        name: "HideBackground",
        propertyType: typeof(bool),
        ownerType: typeof(LoadingBar),
        typeMetadata: new PropertyMetadata(default(bool), OnHideBackgroundChangedCallBack));

        private static void OnHideBackgroundChangedCallBack(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var c = d as LoadingBar;
            c?.OnHideBackgroundChanged();
        }

        private void OnHideBackgroundChanged() => OnPropertyChanged("HideBackground");

        private void OnPropertyChanged(string property)
        {
            if (property == "HideBackground") Banner.Opacity = HideBackground ? 0f : 1f;
        }

        public bool HideBackground
        {
            get => (bool)GetValue(HideBackgroundProperty);
            set => SetValue(HideBackgroundProperty, value);
        }
        public LoadingBar()
        {
            InitializeComponent();
        }
        public async void SetProgress(float progress)
        {
            await Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                progress = Math.Clamp(progress, 0f, 100f);
                LoadingProgressImage.Width = (progress * LoadingWidth) + LoadingStart;
            });
        }
    }
}
