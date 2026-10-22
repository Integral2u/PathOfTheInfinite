using PathOfTheInfinite.States;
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
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace PathOfTheInfinite.Controls
{
    /// <summary>
    /// Interaction logic for ImageSwapper.xaml
    /// </summary>
    public partial class ContentSwapper : UserControl
    {
        public static readonly DependencyProperty ViewContentProperty = DependencyProperty.Register(
        name: "ViewContent",
        propertyType: typeof(UIElement),
        ownerType: typeof(ContentSwapper),
        typeMetadata: new PropertyMetadata(default));
        public UIElement ViewContent
        {
            get => (UIElement)GetValue(ViewContentProperty); set => _ = SetViewContent(value);
        }

        public static readonly DependencyProperty ViewImageProperty = DependencyProperty.Register(
        name: "ViewImage",
        propertyType: typeof(ImageSource),
        ownerType: typeof(ContentSwapper),
        typeMetadata: new PropertyMetadata(default));
        public ImageSource ViewImage
        {
            get => (ImageSource)GetValue(ViewImageProperty); set => _ = SetViewImage(value);
        }

        private bool _showingA = true;
        private ContentControl CurrentHost => _showingA ? PartHostA : PartHostB;
        private ContentControl NextHost => _showingA ? PartHostB : PartHostA;
        public const int FadeMilliseconds = 250;

        public ContentSwapper()
        {
            InitializeComponent();
        }

        public async Task SetViewImage(ImageSource imageSource)
        {
            await Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                SetValue(ViewImageProperty, imageSource);
                var grid = new Grid();
                var image = new Image
                {
                    Stretch = Stretch.Uniform,
                    Source = imageSource
                };
                grid.Children.Add(image);                
                await SetViewContent(grid);
            });
        }
        public async Task SetViewContent(UIElement? content)
        {
            await Application.Current.Dispatcher.InvokeAsync(async () =>
            {
                var c = content ?? new Grid();
                SetValue(ViewContentProperty, c);
                await SwapContentAsync(c);
            });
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
    }
}
