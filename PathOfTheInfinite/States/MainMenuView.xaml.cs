using PathOfTheInfinite.Controls;
using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.States;
using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace PathOfTheInfinite.States
{
    /// <summary>
    /// Interaction logic for MainMenuView.xaml
    /// </summary>
    public partial class MainMenuView : UserControl, IMainMenu
    {
        private bool _showingA = true;
        private ContentControl CurrentHost => _showingA ? PartHostA : PartHostB;
        private ContentControl NextHost => _showingA ? PartHostB : PartHostA;
        private readonly MainSettingsPage MainSettingsPage;
        public MainMenuView()
        {
            InitializeComponent();
            MainSettingsPage = new MainSettingsPage
            {
                OnMusicVolumeChanged = new Action<float>((v) => { OnMusicVolumeChanged?.Invoke(v); }),
                OnEffectVolumeChanged = new Action<float>((v) => { OnEffectVolumeChanged?.Invoke(v); }),
                OnDownload = new Action(() => OnDownloadDefaultModel?.Invoke()),
                RestartRequested = new Action(() => OnRestartRequested?.Invoke()),
                IsRestartRequired = new Func<bool>(() => IsRestartRequired?.Invoke() ?? false),
                OnModelUpdate = new Action<AgentTypes, string>((t,s) => OnModelUpdate?.Invoke(t,s))
            };
        }

        public Action? OnNew { get; set; }
        public Action? OnContinue { get; set; }
        public Action? OnLoad { get; set; }
        public Action<SaveGame>? OnLoadGame { get; set; }
        public Action? OnSettings { get; set; }
        public Action? OnExit { get; set; }
        public Action? OnShowSupport { get; set; }
        public Action? OnRestartRequested { get; set; }
        public Func<bool>? IsRestartRequired { get; set; }
        public Action<float>? OnMusicVolumeChanged { get; set; }
        public Action<float>? OnEffectVolumeChanged { get; set; }
        public Action? OnDownloadDefaultModel { get; set; }
        public Action<AgentTypes, string> OnModelUpdate { get; set; }
        public async void SetModel(AgentTypes agentType, string model) => await Application.Current.Dispatcher.InvokeAsync(async () =>
        {
            MainSettingsPage.SetModel(agentType, model);
        });
        public async void SetEnabledContinue(bool enabled) => await Application.Current.Dispatcher.InvokeAsync(async () =>
                                                                       {
                                                                           ContinueButton.IsEnabled = enabled;
                                                                       });

        public async void SetEnabledLoad(bool enabled) => await Application.Current.Dispatcher.InvokeAsync(async () =>
                                                                   {
                                                                       LoadButton.IsEnabled = enabled;
                                                                   });

        public async void SetEnabledNew(bool enabled) => await Application.Current.Dispatcher.InvokeAsync(async () =>
                                                                  {
                                                                      NewButton.IsEnabled = enabled;
                                                                  });

        private void NewButton_OnClick(object sender, EventArgs e) => OnNew?.Invoke();

        private void ContinueButton_OnClick(object sender, EventArgs e) => OnContinue?.Invoke();

        private void LoadButton_OnClick(object sender, EventArgs e) => OnLoad?.Invoke();

        private void SettingsButton_OnClick(object sender, EventArgs e) => OnSettings?.Invoke();

        private void ExitButton_OnClick(object sender, EventArgs e) => OnExit?.Invoke();

        public async void SetMusicVolume(float volume) => await Application.Current.Dispatcher.InvokeAsync(async () => MainSettingsPage.SetMusicVolume(volume));
        public float GetMusicVolume() => MainSettingsPage.GetMusicVolume();
        public async void SetEffectVolume(float volume) => await Application.Current.Dispatcher.InvokeAsync(async () => MainSettingsPage.SetEffectVolume(volume));
        public float GetEffectVolume() => MainSettingsPage.GetEffectVolume();

        private async Task SwapContentAsync(object newContent)
        {
            var current = CurrentHost;
            var next = NextHost;

            next.Content = newContent;
            next.Opacity = 0;

            Panel.SetZIndex(next, 1);
            Panel.SetZIndex(current, 0);

            // Ensure 'next' has been measured/arranged/rendered at least once
            // before we start fading, so we're not crossfading against nothing.
            await WaitForRenderAsync();

            var fadeOut = FadeAsync(current, 1, 0);
            var fadeIn = FadeAsync(next, 0, 1);
            await Task.WhenAll(fadeOut, fadeIn);

            current.Content = null;
            _showingA = !_showingA;
        }

        private static Task WaitForRenderAsync()
        {
            var tcs = new TaskCompletionSource();
            Application.Current.Dispatcher.BeginInvoke(
                DispatcherPriority.Render,
                new Action(() => tcs.TrySetResult()));
            return tcs.Task;
        }

        private static Task FadeAsync(UIElement element, double from, double to)
        {
            element.Opacity = from;
            var tcs = new TaskCompletionSource();
            var anim = new DoubleAnimation
            {
                To = to,
                Duration = TimeSpan.FromMilliseconds(MainWindow.FadeMilliseconds),
            };
            anim.Completed += (_, _) => tcs.TrySetResult();
            element.BeginAnimation(UIElement.OpacityProperty, anim);
            return tcs.Task;
        }

        public async void ShowSettings() => await SwapContentAsync(MainSettingsPage);
        public async void ShowLoadGame() => await SwapContentAsync(new LoadGamePage(this));
        
        private void SupportButton_OnClick(object sender, EventArgs e) => OnShowSupport?.Invoke();
    }
    
}
