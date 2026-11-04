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
    /// Interaction logic for SettingsPage.xaml
    /// </summary>
    public partial class SettingsPage : UserControl
    {
        public IStartGame StartGame { get; set; }
        public SettingsPage()
        {
            InitializeComponent();           
        }
        public SettingsPage(IStartGame startGame)
        {
            InitializeComponent();
            StartGame = startGame;
            MusicSlider.OnSliderChanged += (_, _) => StartGame?.OnMusicVolumeChanged?.Invoke(MusicSlider.GetPercentage());
            EffectSlider.OnSliderChanged += (_, _) => StartGame?.OnEffectVolumeChanged?.Invoke(EffectSlider.GetPercentage());
        }

        /// <summary>Shows the volumes currently in use when the page opens.</summary>
        public void SetVolumes(float music, float effects)
        {
            MusicSlider.SetPercentage(music);
            EffectSlider.SetPercentage(effects);
        }

        private void SaveButton_OnClick(object sender, EventArgs e)
        {
            StartGame.ShowSaveGame();
        }
    }
}
