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

namespace PathOfTheInfinite.States
{
    /// <summary>
    /// Interaction logic for DownloadDefaultModel.xaml
    /// </summary>
    public partial class DownloadDefaultModel : UserControl, IDownloadDefaultModel
    {
        public Action? OnSkip { get; set; }
        public DownloadDefaultModel()
        {
            InitializeComponent();
        }
        public async void SetMessage(string message)
        {
            await Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                Status.Text = message;
            });
        }

        public async void SetProgress(float progress)
        {
            await Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                LoadingProgress.SetProgress(progress);
            });
        }

        private void SkipButton_OnClick(object sender, EventArgs e) => OnSkip?.Invoke();

        public async void SetEnabledSkip(bool enabled)
        {
            await Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                SkipButton.IsEnabled = enabled;
            });
        }
    }
}
