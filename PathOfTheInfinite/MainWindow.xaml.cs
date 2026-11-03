using PathOfTheInfinite.Controls;
using PathOfTheInfinite.States;
using PathOfTheInfinite.Views;
using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.States;
using PathOfTheInfiniteCore.World;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace PathOfTheInfinite;
/// <summary>
/// Construct the enviroment and hands control the the GameEngine
/// </summary>
public partial class MainWindow : Window, IMainWindow
{
    private bool _showingA = true;
    private ContentControl CurrentHost => _showingA ? PartHostA : PartHostB;
    private ContentControl NextHost => _showingA ? PartHostB : PartHostA;
    public const int FadeMilliseconds = 250;
    private GameEngine Engine { get; init; }
    private bool IsClosing = false;
    private bool IsClosed = false;
    private readonly MediaPlayer BackgroundMusic = new();
    private static readonly MediaPlayer SoundEffect = new();

    public IReadOnlyDictionary<string, List<string>> ImageMap { get; }
    public MainWindow()
    {
        InitializeComponent();
        GameEngine.DesignMode = false; // Desktop app always runs real models.
        Engine = new GameEngine(this);

        Loaded += (_, _) =>
        {
            Engine.Initialize();
        };
        Closing += (_, _) =>
        {
            IsClosing = true;
            Engine.Shutdown(true);
        };
        ImageMap = BuildImageMap();

        CurrentHost.Opacity = 1;
        CurrentHost.Content = new BootStrapView();
    }

    private static Dictionary<string, List<string>> BuildImageMap()
    {
        var map = new Dictionary<string, List<string>>();
        var monsters = Path.Combine(AppContext.BaseDirectory, @"Assets\Monsters");
        if (Directory.Exists(monsters))
        {
            foreach (var file in Directory.GetFiles(monsters, "*.png"))
            {
                var names = Path.GetFileNameWithoutExtension(file).Split(',');
                foreach (var name in names)
                {
                    if (map.TryGetValue(name, out List<string>? value)) value.Add(file);
                    else map[name] = [file];
                }
            }
        }

        var profiles = Path.Combine(AppContext.BaseDirectory, @"Assets\Profiles");
        if (!Directory.Exists(profiles)) return map;

        foreach (var architype in Enum.GetValues<CharacterArchetype>())
        {
            var archetypeName = architype.ToString();

            for (var v = 1; v <= CharacterImageSetHelpers.GetVariantCount(architype, Gender.Male); v++)
            {
                var file = Path.Combine(profiles, $"BM_{v}_Attack.png");
                if (map.TryGetValue(archetypeName, out List<string>? value1)) value1.Add(file);
                else map[archetypeName] = [file];
                if (map.TryGetValue($"Male {archetypeName}", out List<string>? value2)) value2.Add(file);
                else map[$"Male {archetypeName}"] = [file];
            }
            for (var v = 1; v <= CharacterImageSetHelpers.GetVariantCount(architype, Gender.Female); v++)
            {
                var file = Path.Combine(profiles, $"BF_{v}_Attack.png");
                if (map.TryGetValue(archetypeName, out List<string>? value1)) value1.Add(file);
                else map[archetypeName] = [file];
                if (map.TryGetValue($"Female {archetypeName}", out List<string>? value2)) value2.Add(file);
                else map[$"Female {archetypeName}"] = [file];
            }
        }
        return map;
    }

    public static async void PlayUISoundEffect(UISoundEffects effect)
    {
        await Application.Current.Dispatcher.InvokeAsync(async () =>
        {
            var file = effect switch
            {
                UISoundEffects.ButtonA => "Assets/ButtonA.mp3",
                UISoundEffects.ButtonB => "Assets/ButtonB.mp3",
                UISoundEffects.Swipe1 => "Assets/Swipe1.mp3",
                UISoundEffects.Swipe2 => "Assets/Swipe2.mp3",
                UISoundEffects.Swipe3 => "Assets/Swipe3.mp3",
                _ => null
            };
            if (file is null) return;
            SoundEffect.Open(new Uri(file, UriKind.RelativeOrAbsolute));
            SoundEffect.Play();
        });

    }
    public async void StartAmbientMusic()
    {
        await Application.Current.Dispatcher.InvokeAsync(async () =>
        {
            // Open the audio file stream via URI
            BackgroundMusic.Open(new Uri("Assets/Ambient01.mp3", UriKind.RelativeOrAbsolute));
            // Wire up the MediaEnded event to loop the track
            BackgroundMusic.MediaEnded += BackgroundMusic_MediaEnded;

            BackgroundMusic.Play();
        });
    }

    public async void SetMusicVolume(float volume)
    {
        await Application.Current.Dispatcher.InvokeAsync(async () => BackgroundMusic.Volume = Math.Clamp(volume, 0f, 1f));
    }
    public async void SetEffectsVolume(float volume)
    {
        await Application.Current.Dispatcher.InvokeAsync(async () => SoundEffect.Volume = Math.Clamp(volume, 0f, 1f));
    }
    private void BackgroundMusic_MediaEnded(object? sender, EventArgs e)
    {
        BackgroundMusic.Position = TimeSpan.Zero; // Reset to the beginning
        BackgroundMusic.Play();                  // Restart playback
    }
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
            Duration = TimeSpan.FromMilliseconds(FadeMilliseconds),
        };
        anim.Completed += (_, _) => tcs.TrySetResult();
        element.BeginAnimation(UIElement.OpacityProperty, anim);
        return tcs.Task;
    }

    public void ShutDown()
    {
        if (IsClosed) return;
        if (IsClosing)
        {
            Engine.Shutdown(true);
        }
        else
        {
            IsClosing = true;
            Engine.Shutdown(true);
            IsClosed = true;
            Application.Current.Dispatcher.BeginInvoke(() => Close());
        }

    }
    public async Task<IDownloadDefaultModel> SetDownloadDefaultModel()
    {
        var r = await Application.Current.Dispatcher.InvokeAsync(async () =>
        {
            var view = new DownloadDefaultModel();
            await SwapContentAsync(view);
            return view;
        });
        return r.Result;
    }
    public async Task<IBootStrapLoading> SetBootStrapLoading()
    {
        var r = await Application.Current.Dispatcher.InvokeAsync(async () =>
        {
            var view = new BootStrapLoadingView();
            await SwapContentAsync(view);
            return view;
        });
        return r.Result;
    }
    public async Task<IMainMenu> SetMainMenu()
    {
        var r = await Application.Current.Dispatcher.InvokeAsync(async () =>
        {
            var view = new MainMenuView
            {
                OnShowSupport = () => GameEngine.ShowSponsor(this)
            };
            await SwapContentAsync(view);
            return view;
        });
        return r.Result;
    }

    public async Task<INewGame> SetNewGame()
    {
        var r = await Application.Current.Dispatcher.InvokeAsync(async () =>
        {
            var view = new NewGameView();
            await SwapContentAsync(view);
            return view;
        });
        return r.Result;
    }

    public async Task<IStartGame> SetStartGame(SaveGame currentGame)
    {
        var r = await Application.Current.Dispatcher.InvokeAsync(async () =>
        {
            var view = new StartGameView(this, currentGame);
            await SwapContentAsync(view);
            return view;
        });
        return r.Result;
    }
    private TaskCompletionSource<bool> DialogButtonClickTcs;
    public async Task<bool> ShowDialog(string? title, string message, DialogOptions options)
    {
        var dispatcher = Application.Current.Dispatcher;
        await dispatcher.InvokeAsync(() =>
        {
            DialogButtonClickTcs = new TaskCompletionSource<bool>();
            if (string.IsNullOrWhiteSpace(title))
            {
                DialogTitleBorder.Visibility = Visibility.Collapsed;
            }
            else
            {
                DialogTitleBorder.Visibility = Visibility.Visible;
                DialogTitleText.Text = title;
            }
            DialogMessageText.Text = message ?? string.Empty;
            switch (options)
            {
                case DialogOptions.OK:
                    DialogTrueButton.Visibility = Visibility.Visible;
                    DialogTrueButton.Text = "OK";
                    DialogFalseButton.Visibility = Visibility.Collapsed;
                    break;
                case DialogOptions.OK_CANCEL:
                    DialogTrueButton.Visibility = Visibility.Visible;
                    DialogTrueButton.Text = "OK";
                    DialogFalseButton.Visibility = Visibility.Visible;
                    DialogFalseButton.Text = "CANCEL";
                    break;
                case DialogOptions.YES_NO:
                    DialogTrueButton.Visibility = Visibility.Visible;
                    DialogTrueButton.Text = "YES";
                    DialogFalseButton.Visibility = Visibility.Visible;
                    DialogFalseButton.Text = "NO";
                    break;
            }
            DialogOverlay.Visibility = Visibility.Visible;
        });
        // Await the click asynchronously so the UI thread stays free to render the
        // overlay and process the buttons (do NOT block with .Result here).
        bool result = await DialogButtonClickTcs.Task;
        await dispatcher.InvokeAsync(() => DialogOverlay.Visibility = Visibility.Collapsed);
        return result;
    }

    private void DialogTrueButton_OnClick(object sender, EventArgs e) => DialogButtonClickTcs?.TrySetResult(true);

    private void DialogFalseButton_OnClick(object sender, EventArgs e) => DialogButtonClickTcs?.TrySetResult(false);
}
