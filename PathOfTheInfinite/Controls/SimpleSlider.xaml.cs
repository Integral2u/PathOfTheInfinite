using System;
using System.Collections.Generic;
using System.Security.AccessControl;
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
    /// Interaction logic for Slider.xaml
    /// </summary>
    public partial class SimpleSlider : UserControl
    {
        private static int SliderStart = 45;
        private static int SliderEnd = 585;
        private static int SliderWidth = SliderEnd - SliderStart;
        public event EventHandler? OnSliderChanged;
        public float Step { get; set; } = 0.01f;
        private float Percentage = 0f;
        public SimpleSlider()
        {
            InitializeComponent();
            SetPercentage(0.5f);
        }

        public void SetPlusEnabled(bool enable) => PlusButton.IsEnabled = enable;
        public void SetMinusEnabled(bool enable) => MinusButton.IsEnabled = enable;
        private void PlusButton_OnClick(object sender, EventArgs e)
        {
            if (!PlusButton.IsEnabled) return;
            SetPercentage(Percentage + Step);
            OnSliderChanged?.Invoke(this, e);
        }

        private void MinusButton_OnClick(object sender, EventArgs e)
        {
            if (!MinusButton.IsEnabled) return;
            SetPercentage(Percentage - Step);
            OnSliderChanged?.Invoke(this, e);
        }

        public async void SetPercentage(float percent)
        {
            Percentage = Math.Clamp(percent, 0f, 1f);
            LoadingProgressImage.Width = (percent * SliderWidth) + SliderStart;
        }
        public float GetPercentage() => Percentage;
        private void SlideTo(object sender, MouseButtonEventArgs e)
        {
            System.Windows.Point relativePoint = e.GetPosition((IInputElement)sender);
            float x = (float)relativePoint.X;
            float y = (float)relativePoint.Y;
            if (x > SliderEnd || x < SliderStart) return;
            var p = (x - SliderStart) / (SliderWidth);
            if (!MinusButton.IsEnabled && p < GetPercentage()) return;
            if (!PlusButton.IsEnabled && p > GetPercentage()) return;
            SetPercentage(p);
            OnSliderChanged?.Invoke(this, e);
            // Position relative to the main Window instead
            //System.Windows.Point windowPoint = e.GetPosition(this);
        }
    }
}
