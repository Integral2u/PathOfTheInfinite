using PathOfTheInfinite.Views.Pages;
using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.Interaction;
using PathOfTheInfiniteCore.States;
using PathOfTheInfiniteCore.World;
using System;
using System.Collections.Generic;
using System.Reflection.Metadata;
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
    /// Interaction logic for StartGameView.xaml
    /// </summary>
    public partial class StartGameView : UserControl, IStartGame
    {
        private bool _showingLeftA = true;
        private ContentControl LeftCurrentHost => _showingLeftA ? LeftPageA : LeftPageB;
        private ContentControl LeftNextHost => _showingLeftA ? LeftPageB : LeftPageA;

        private bool _showingRightA = true;
        private ContentControl RightCurrentHost => _showingRightA ? RightPageA : RightPageB;
        private ContentControl RightNextHost => _showingRightA ? RightPageB : RightPageA;
        public Action? OnExit { get; set; }
        public Action? OnBegin { get; set; }
        public Action<ChoiceOption>? OnChoiceSelected { get; set; }
        public Action? OnCancelLoading { get; set; }
        public Action<string?> ContinueWithPrompt { get; set; }
        public SaveGame CurrentGame { get; set; }
        public IMainWindow Interface { get; set; }
        public Action<float>? OnMusicVolumeChanged { get; set; }
        public Action<float>? OnEffectVolumeChanged { get; set; }

        private LoadingPage LoadingPage;
        private SettingsPage SettingsPage;
        private UserControl? CurrentStoryControl = null;
        private object? CurrentInteractionControl = null;
        private bool ShowingInteraction = true;
        public StartGameView()
        {
            CurrentGame = new SaveGame
            {
                CharacterSheet = new CharacterSheet()
                {
                    Level = 0,
                    Name = "Thorgar",
                    Class = CharacterArchetype.BARBARIAN,
                    Gender = Gender.Male,
                    Gold = 30
                }
            };
            InitializePages();
            InitializeComponent();
        }


        public StartGameView(IMainWindow window, SaveGame currentGame)
        {
            Interface = window;
            CurrentGame = currentGame;
            InitializePages();
            InitializeComponent();
            OnMusicVolumeChanged = (p) => Interface.SetMusicVolume(p);
            OnEffectVolumeChanged = (p) => Interface.SetEffectsVolume(p);
        }
        private void InitializePages()
        {
            LoadingPage = new LoadingPage
            {
                OnCancel = () => OnCancelLoading?.Invoke()
            };
            SettingsPage = new SettingsPage(this);
        }
        private async Task SwapLeftContentAsync(object newContent)
        {
            var current = LeftCurrentHost;
            var next = LeftNextHost;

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
            _showingLeftA = !_showingLeftA;
        }

        private async Task SwapRightContentAsync(object newContent)
        {
            var current = RightCurrentHost;
            var next = RightNextHost;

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
            _showingRightA = !_showingRightA;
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

        public async Task<IProgress> SetLoadingView()
        {
            var r = await Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                await SwapLeftContentAsync(LoadingPage);
                return LoadingPage;
            });
            return r.Result;
        }
        public async void SetStartView()
        {
            await Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                if (GameEngine.DesignMode || (CurrentGame.StoryArcWriterSnapshot != null && CurrentGame.StoryArcWriterSnapshot.History.Any()))
                {
                    //need the choice state, will mean batels can be ended by exiting app and a different option could be choosen
                    switch (CurrentGame.CurrentState)
                    {
                        case PathOfTheInfiniteCore.Interaction.InteractionState.PROLOGUE:
                            await SwapLeftContentAsync(new ProloguePage(CurrentGame));
                            var beginPage = new BeginPage
                            {
                                OnClick = () =>
                                {
                                    if (OnBegin is not null) OnBegin();
                                    else ContinueWithPrompt?.Invoke(null);
                                }
                            };
                            CurrentInteractionControl = beginPage;
                            ShowingInteraction = true;
                            await SwapRightContentAsync(beginPage);
                            break;
                        case PathOfTheInfiniteCore.Interaction.InteractionState.GENERATING:
                            //exitied middle of generating 
                            break;
                        case PathOfTheInfiniteCore.Interaction.InteractionState.CHOICE:
                            break;
                        case PathOfTheInfiniteCore.Interaction.InteractionState.BATTLE:
                            break;
                        case PathOfTheInfiniteCore.Interaction.InteractionState.SHOP:
                            break;
                        case PathOfTheInfiniteCore.Interaction.InteractionState.CHANCE:
                            break;
                    }
                }
                else
                {
                    await SwapLeftContentAsync(new ProloguePage(CurrentGame));
                }
                LeftPageNavigation.Visibility = Visibility.Visible;
                SetStoryOptionsIsEnabled();
                return;
            });

        }

        public async Task BeginStoryPageAsync()
        {
            var page = await Application.Current.Dispatcher.InvokeAsync(() => new StoryPage(CurrentGame));
            CurrentStoryControl = page;
            var swap = Application.Current.Dispatcher.Invoke(() => SwapLeftContentAsync(page));
            await swap;
            await Application.Current.Dispatcher.InvokeAsync(SetStoryOptionsIsEnabled);
        }

        public async Task UpdateStoryTurnAsync(int turn)
        {
            if (CurrentStoryControl is not StoryPage page) return;
            await Application.Current.Dispatcher.InvokeAsync(() => page.SetTurn(turn));
        }

        public async Task AppendStoryAsync(string token)
        {
            if (string.IsNullOrEmpty(token)) return;
            var page = await EnsureStoryPageAsync();
            await Application.Current.Dispatcher.InvokeAsync(() => page.AppendStoryToken(token));
        }

        public async Task ShowChoicesAsync(ChoiceState state)
        {
            var page = await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                var choicePage = new ChoicePage();
                choicePage.SetChoices(state.Prompt, state.Options);
                choicePage.OnSelected = option => OnChoiceSelected?.Invoke(option);
                return choicePage;
            });
            CurrentInteractionControl = page;
            ShowingInteraction = true;
            await Application.Current.Dispatcher.Invoke(() => SwapRightContentAsync(page));
            await Application.Current.Dispatcher.InvokeAsync(SetStoryOptionsIsEnabled);
        }

        public async Task<BattleResult> ShowBattleAsync(BattleState state, Func<bool, CancellationToken, Task<BattleRound>> resolveRound, CancellationToken ct = default)
        {
            var page = await Application.Current.Dispatcher.InvokeAsync(() => new BattlePage(CurrentGame, state, resolveRound));
            CurrentInteractionControl = page;
            ShowingInteraction = true;
            var swap = Application.Current.Dispatcher.Invoke(() => SwapRightContentAsync(page));
            await swap;
            await Application.Current.Dispatcher.InvokeAsync(SetStoryOptionsIsEnabled);
            return await page.Completion.WaitAsync(ct);
        }

        public async Task ShowShopAsync(ShopState state, Func<InventoryItem, Task> buy, Func<InventoryItem, Task> sell, CancellationToken ct = default)
        {
            var page = await Application.Current.Dispatcher.InvokeAsync(() => new ShopPage(CurrentGame, state, buy, sell));
            CurrentInteractionControl = page;
            ShowingInteraction = true;
            var swap = Application.Current.Dispatcher.Invoke(() => SwapRightContentAsync(page));
            await swap;
            await Application.Current.Dispatcher.InvokeAsync(SetStoryOptionsIsEnabled);
            await page.Completion.WaitAsync(ct);
        }

        public async Task<bool> ShowChanceAsync(ChanceState state, Func<bool, CancellationToken, Task<ChanceRoll>> roll, CancellationToken ct = default)
        {
            var page = await Application.Current.Dispatcher.InvokeAsync(() => new ChancePage(CurrentGame, state, roll));
            CurrentInteractionControl = page;
            ShowingInteraction = true;
            var swap = Application.Current.Dispatcher.Invoke(() => SwapRightContentAsync(page));
            await swap;
            await Application.Current.Dispatcher.InvokeAsync(SetStoryOptionsIsEnabled);
            return await page.Completion.WaitAsync(ct);
        }

        private async Task<StoryPage> EnsureStoryPageAsync()
        {
            if (CurrentStoryControl is StoryPage existing) return existing;
            await BeginStoryPageAsync();
            return (StoryPage)CurrentStoryControl!;
        }

        private void SetStoryOptionsIsEnabled() => StoryButton.IsEnabled = CurrentInteractionControl != null && !ShowingInteraction;

        private async void ExitButton_Click(object sender, EventArgs e)
        {
            if (await Interface.ShowDialog("Exit", "Are you sure you wish to leave?", DialogOptions.YES_NO))
            {
                OnExit?.Invoke();
            }
        }

        private async void SettingButton_Click(object sender, EventArgs e)
        {
            ShowingInteraction = false;
            await Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                await SwapRightContentAsync(SettingsPage);
            });
            await Application.Current.Dispatcher.InvokeAsync(SetStoryOptionsIsEnabled);
        }

        private async void CharacterButton_Click(object sender, EventArgs e)
        {
            await ShowSidePageAsync(new CharacterPage(CurrentGame));
        }

        private async void InventoryButton_Click(object sender, EventArgs e)
        {
            await ShowSidePageAsync(new InventoryPage(CurrentGame));
        }

        private async void LoreButton_Click(object sender, EventArgs e)
        {
            await ShowSidePageAsync(new LorePage(CurrentGame));
        }

        private async Task ShowSidePageAsync(UserControl page)
        {
            ShowingInteraction = false;
            var swap = Application.Current.Dispatcher.Invoke(() => SwapRightContentAsync(page));
            await swap;
            await Application.Current.Dispatcher.InvokeAsync(SetStoryOptionsIsEnabled);
        }

        private async void StoryButton_Click(object sender, EventArgs e)
        {
            if (CurrentInteractionControl is null) return;
            ShowingInteraction = true;
            await SwapRightContentAsync(CurrentInteractionControl);
            await Application.Current.Dispatcher.InvokeAsync(SetStoryOptionsIsEnabled);
        }

        public async void ShowSaveGame()
        {
            ShowingInteraction = false;
            await Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                await SwapRightContentAsync(new SaveGamePage(Interface, this));
            });
            await Application.Current.Dispatcher.InvokeAsync(SetStoryOptionsIsEnabled);
        }

        public void RestorePreviousRightContent()
        {
            //need to be ablw to resotre content on the right panel this would be current story action, Choice, Battle, Luck test etc. resume from start would have to be from last Choices.
            throw new NotImplementedException();
        }
    }
}
