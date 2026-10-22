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
using System.Windows.Threading;

namespace PathOfTheInfinite.Controls
{
    /// <summary>
    /// Interaction logic for SlideShow.xaml
    /// </summary>
    public partial class SlideShow : UserControl
    {
        private readonly DispatcherTimer _timer;
        public readonly List<BitmapImage> Images = [];
        private int _currentImageIndex = 0;
        public SlideShow()
        {
            InitializeComponent();
            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(5)
            };
            Loaded += (_,_) =>
            {
                ShowCurrentImage();
                _timer.Tick += (_, _) => Timer_Tick(this, EventArgs.Empty);
                _timer.Start();
            };
            
        }

        public void Reset()
        {
            _currentImageIndex = 0;
            ShowCurrentImage();
        }
        private void Timer_Tick(object sender, EventArgs e)
        {
            if (Images.Count == 0) return;

            // Move to next image, wrap back to 0 if at the end
            _currentImageIndex = (_currentImageIndex + 1) % Images.Count;
            ShowCurrentImage();
        }

        private async void ShowCurrentImage()
        {
            if (Images.Count == 0) return;

            try
            {
                await ContentSwapper.SetViewImage(Images[_currentImageIndex]);
            }
            catch (Exception ex)
            {
                // Handle missing files or broken URLs gracefully
                System.Diagnostics.Debug.WriteLine($"Error loading image: {ex.Message}");
            }
        }
    }
}
