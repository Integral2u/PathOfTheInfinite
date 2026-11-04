using PathOfTheInfinite.Controls;
using PathOfTheInfinite.Views.Pages;
using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.Interaction;
using PathOfTheInfiniteCore.States;
using PathOfTheInfiniteCore.World;
using System;
using System.Collections.Generic;
using System.Linq;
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
        public Action<string>? OnTestCompleteRequested { get; set; }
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
                    Gold = GameLogic.StartingGold
                }
            };
            InitializePages();
            InitializeComponent();
            InitializeTestControls();
        }


        public StartGameView(IMainWindow window, SaveGame currentGame)
        {
            Interface = window;
            CurrentGame = currentGame;
            InitializePages();
            InitializeComponent();
            InitializeTestControls();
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
            HideBusy();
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
                HideBusy();
                if (CurrentGame.CurrentState == InteractionState.PROLOGUE)
                {
                    await ShowPrologueAndBeginAsync();
                }
                else if (GameEngine.DesignMode || (CurrentGame.StoryArcWriterSnapshot != null && CurrentGame.StoryArcWriterSnapshot.History.Any()))
                {
                    //need the choice state, will mean batels can be ended by exiting app and a different option could be choosen
                    switch (CurrentGame.CurrentState)
                    {
                        case InteractionState.GENERATING:
                            //exitied middle of generating 
                            break;
                        case InteractionState.EPILOGUE:
                            break;
                        case InteractionState.CHOICE:
                            break;
                        case InteractionState.BATTLE:
                            break;
                        case InteractionState.SHOP:
                            break;
                        case InteractionState.CHANCE:
                            break;
                    }
                }
                else
                {
                    await SwapLeftContentAsync(new ProloguePage(CurrentGame));
                }
                LeftPageNavigation.Visibility = Visibility.Visible;
                SetTestButtonsEnabled(true);
                SetStoryOptionsIsEnabled();
                return;
            });

        }

        private void InitializeTestControls()
        {
            TestBookControls.Visibility = GameEngine.DesignMode ? Visibility.Visible : Visibility.Collapsed;
            SetTestButtonsEnabled(true);
        }

        private void SetTestButtonsEnabled(bool enabled)
        {
            TestSuccessButton.IsEnabled = enabled;
            TestFailureButton.IsEnabled = enabled;
        }

        private void TestSuccess_Click(object sender, EventArgs e)
        {
            SetTestButtonsEnabled(false);
            OnTestCompleteRequested?.Invoke("victory");
        }

        private void TestFailure_Click(object sender, EventArgs e)
        {
            SetTestButtonsEnabled(false);
            OnTestCompleteRequested?.Invoke("failure");
        }

        private async Task ShowPrologueAndBeginAsync()
        {
            await SwapLeftContentAsync(new ProloguePage(CurrentGame));
            var beginPage = new BeginPage
            {
                OnClick = () =>
                {
                    ShowBusy();
                    if (OnBegin is not null) OnBegin();
                    else ContinueWithPrompt?.Invoke(null);
                }
            };
            CurrentInteractionControl = beginPage;
            ShowingInteraction = true;
            await SwapRightContentAsync(beginPage);
        }

        public async Task ShowBookResultAsync(BookEndInfo info, CancellationToken ct = default)
        {
            HideBusy();
            var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            await Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                var (title, summary) = DescribeBookEnd(info);
                await SwapLeftContentAsync(new ProloguePage(title, summary));
                var continuePage = new BeginPage
                {
                    Title = "Continue",
                    OnClick = () => tcs.TrySetResult(true)
                };
                CurrentInteractionControl = continuePage;
                ShowingInteraction = true;
                await SwapRightContentAsync(continuePage);
                SetStoryOptionsIsEnabled();
            });
            using (ct.Register(() => tcs.TrySetCanceled(ct)))
                await tcs.Task;
        }

        public async Task<CharacterSheet> ShowCharacterBuilderAsync(
            SaveGame game,
            int bonusPoints,
            bool bonusAbility,
            bool requiresRoll,
            CancellationToken ct = default)
        {
            HideBusy();
            var tcs = new TaskCompletionSource<CharacterSheet>(TaskCreationOptions.RunContinuationsAsynchronously);
            await Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                var builder = new CharacterBuilder(game.CharacterSheet, true);
                builder.ConfigureForBookProgress(bonusPoints, requiresRoll);
                builder.OnCancel = () => { };

                async Task ShowPreQuestShopAsync(CharacterSheet sheet)
                {
                    var detail = new CharacterDetailBuilder(sheet);
                    detail.ConfigureForBookProgress(bonusAbility);
                    var characterPage = new CharacterPage(game);
                    detail.OnCharacterChanged = characterPage.Refresh;
                    detail.OnCancel = async () =>
                    {
                        detail.RefundPendingPurchases();
                        sheet.EditMode = true;
                        characterPage.Refresh();
                        await SwapLeftContentAsync(builder);
                        CurrentInteractionControl = characterPage;
                        ShowingInteraction = true;
                        await SwapRightContentAsync(characterPage);
                        SetStoryOptionsIsEnabled();
                    };
                    detail.OnStart = finalSheet =>
                    {
                        finalSheet.EditMode = false;
                        finalSheet.CommitBaseStats();
                        tcs.TrySetResult(finalSheet);
                    };

                    await SwapLeftContentAsync(detail);
                    CurrentInteractionControl = characterPage;
                    ShowingInteraction = true;
                    await SwapRightContentAsync(characterPage);
                    SetStoryOptionsIsEnabled();
                }

                builder.OnContinue = async sheet =>
                {
                    try
                    {
                        sheet.EditMode = false;
                        sheet.CommitBaseStats();
                        await ShowPreQuestShopAsync(sheet);
                    }
                    catch (Exception ex)
                    {
                        tcs.TrySetException(ex);
                    }
                };

                await SwapLeftContentAsync(builder);

                object rightContent;
                if (requiresRoll)
                {
                    var roller = new SingleDieRoller
                    {
                        OnResult = points => builder.AddBonusRoll(points)
                    };
                    rightContent = roller;
                }
                else
                {
                    rightContent = new CharacterPage(game);
                }

                CurrentInteractionControl = rightContent;
                ShowingInteraction = true;
                await SwapRightContentAsync(rightContent);
                SetStoryOptionsIsEnabled();
            });
            using (ct.Register(() => tcs.TrySetCanceled(ct)))
                return await tcs.Task;
        }

        public async Task ShowHealthChangeAsync(int delta, CancellationToken ct = default)
        {
            if (delta >= 0 || Application.Current is null) return;

            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                HealthAlertBorder.BeginAnimation(UIElement.OpacityProperty, null);
                HealthAlertText.Text = $"{delta} Health (Hungry)";
                HealthAlertBorder.Opacity = 1;
                HealthAlertPopup.IsOpen = true;
            });

            try
            {
                await Task.Delay(2500, ct);
            }
            catch (OperationCanceledException)
            {
            }

            if (Application.Current is null) return;
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                var fade = new DoubleAnimation
                {
                    To = 0,
                    Duration = TimeSpan.FromMilliseconds(1500)
                };
                fade.Completed += (_, _) => HealthAlertPopup.IsOpen = false;
                HealthAlertBorder.BeginAnimation(UIElement.OpacityProperty, fade);
            });
        }

        private static (string Title, string Summary) DescribeBookEnd(BookEndInfo info)
        {
            var title = $"Book {StoryHelpers.IntToRoman(info.BookNumber)} {(info.Victory ? "Success" : "Failure")}";
            var bonuses = new List<string>();
            if (info.Victory)
            {
                if (info.BonusPoints > 0)
                    bonuses.Add($"{info.BonusPoints} bonus stat points plus a bonus roll");
                if (info.BonusAbility)
                    bonuses.Add("one new ability");
            }

            var reward = info.Victory
                ? bonuses.Count == 0
                    ? "Success, but no new reward is available. Inventory and gold carry forward."
                    : $"Success grants {string.Join(" and ", bonuses)}. Inventory and gold carry forward."
                : "Failure: no bonus roll or ability. The character's book-start stats are restored and inventory is lost.";
            var summary = $"{info.Summary}\n\n{reward}\n\nGold for the next book: {info.GoldForNextBook}.";
            return (title, summary);
        }

        public async Task BeginStoryPageAsync()
        {
            var page = await Application.Current.Dispatcher.InvokeAsync(() => new StoryPage(CurrentGame));
            CurrentStoryControl = page;
            var swap = Application.Current.Dispatcher.Invoke(() => SwapLeftContentAsync(page));
            await swap;
            HideBusy();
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
            if (token.Any(c => !char.IsWhiteSpace(c)))
                HideBusy();

            var page = await EnsureStoryPageAsync();
            await Application.Current.Dispatcher.InvokeAsync(() => page.AppendStoryToken(token));
        }

        /// <summary>
        /// Shows the right-page ink dots while an agent is thinking or calling a
        /// tool, and hides the left page's dots so only one loader is visible.
        /// </summary>
        public async Task SetThinkingAsync(bool visible)
        {
            if (Application.Current is null)
            {
                SetBusy(visible ? Visibility.Visible : Visibility.Collapsed);
                return;
            }

            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                if (visible && CurrentStoryControl is StoryPage storyPage)
                    storyPage.HideLoading();

                BusyOverlay.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            });
        }

        /// <summary>
        /// Shows or hides the left page's ink dots while the story writer works.
        /// The right-page overlay is used for tool waits instead, so only one
        /// loader is visible at a time.
        /// </summary>
        public async Task SetStoryLoadingAsync(bool visible)
        {
            if (Application.Current is null) return;

            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                if (visible)
                    BusyOverlay.Visibility = Visibility.Collapsed;

                if (CurrentStoryControl is StoryPage storyPage)
                {
                    if (visible) storyPage.BeginLoading();
                    else storyPage.HideLoading();
                }
            });
        }

        public async Task ShowChoicesAsync(ChoiceState state)
        {
            var page = await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                var choicePage = new ChoicePage();
                choicePage.SetChoices(state.Prompt, state.Options);
                choicePage.OnSelected = option =>
                {
                    ShowBusy();
                    OnChoiceSelected?.Invoke(option);
                };
                return choicePage;
            });
            HideBusy();

            // The scene turn is finished once choices exist. If the model
            // produced no prose, the page's dots would otherwise pulse forever.
            if (CurrentStoryControl is StoryPage storyPage)
                await Application.Current.Dispatcher.InvokeAsync(storyPage.HideLoading);

            CurrentInteractionControl = page;
            ShowingInteraction = true;
            await Application.Current.Dispatcher.Invoke(() => SwapRightContentAsync(page));
            await Application.Current.Dispatcher.InvokeAsync(SetStoryOptionsIsEnabled);
        }

        public async Task<BattleResult> ShowBattleAsync(BattleState state, Func<bool, CancellationToken, Task<BattleRound>> resolveRound, CancellationToken ct = default)
        {
            HideBusy();
            var page = await Application.Current.Dispatcher.InvokeAsync(() => new BattlePage(CurrentGame, state, resolveRound));
            CurrentInteractionControl = page;
            ShowingInteraction = true;
            var swap = Application.Current.Dispatcher.Invoke(() => SwapRightContentAsync(page));
            await swap;
            await Application.Current.Dispatcher.InvokeAsync(SetStoryOptionsIsEnabled);
            var result = await page.Completion.WaitAsync(ct);
            ShowBusy();
            return result;
        }

        public async Task ShowShopAsync(ShopState state, Func<InventoryItem, Task> buy, Func<InventoryItem, Task> sell, CancellationToken ct = default)
        {
            HideBusy();
            var page = await Application.Current.Dispatcher.InvokeAsync(() => new ShopPage(CurrentGame, state, buy, sell));
            CurrentInteractionControl = page;
            ShowingInteraction = true;
            var swap = Application.Current.Dispatcher.Invoke(() => SwapRightContentAsync(page));
            await swap;
            await Application.Current.Dispatcher.InvokeAsync(SetStoryOptionsIsEnabled);
            await page.Completion.WaitAsync(ct);
            ShowBusy();
        }

        public async Task<bool> ShowChanceAsync(ChanceState state, Func<bool, CancellationToken, Task<ChanceRoll>> roll, CancellationToken ct = default)
        {
            HideBusy();
            var page = await Application.Current.Dispatcher.InvokeAsync(() => new ChancePage(CurrentGame, state, roll));
            CurrentInteractionControl = page;
            ShowingInteraction = true;
            var swap = Application.Current.Dispatcher.Invoke(() => SwapRightContentAsync(page));
            await swap;
            await Application.Current.Dispatcher.InvokeAsync(SetStoryOptionsIsEnabled);
            var result = await page.Completion.WaitAsync(ct);
            ShowBusy();
            return result;
        }

        private async Task<StoryPage> EnsureStoryPageAsync()
        {
            if (CurrentStoryControl is StoryPage existing) return existing;
            await BeginStoryPageAsync();
            return (StoryPage)CurrentStoryControl!;
        }

        private void ShowBusy() => SetBusy(Visibility.Visible);

        private void HideBusy() => SetBusy(Visibility.Collapsed);

        private void SetBusy(Visibility visibility)
        {
            // Engine callbacks can arrive off the UI thread (for example when a
            // battle page completes), so marshal the overlay update.
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(() => BusyOverlay.Visibility = visibility));
                return;
            }

            BusyOverlay.Visibility = visibility;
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
            HideBusy();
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
            HideBusy();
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
