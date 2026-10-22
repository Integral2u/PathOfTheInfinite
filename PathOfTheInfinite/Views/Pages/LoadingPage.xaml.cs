using PathOfTheInfiniteCore.States;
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

namespace PathOfTheInfinite.Views.Pages
{
    /// <summary>
    /// Interaction logic for LoadingPage.xaml
    /// </summary>
    public partial class LoadingPage : UserControl, IProgress
    {
        public Action? OnCancel;
        public LoadingPage() => InitializeComponent();

        public void SetProgress(float progress) => LoadingProgress.SetProgress(progress);

        private void CancelButton_OnClick(object sender, EventArgs e) => OnCancel?.Invoke();
    }
}
