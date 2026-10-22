using Microsoft.Win32;
using PathOfTheInfinite.States;
using PathOfTheInfiniteCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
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
using System.Xml.Linq;

namespace PathOfTheInfinite.States
{
    /// <summary>
    /// Interaction logic for MainSettingsPage.xaml
    /// </summary>
    public partial class MainSettingsPage : UserControl
    {
        public Action<float>? OnMusicVolumeChanged { get; set; }
        public Action<float>? OnEffectVolumeChanged { get; set; }

        public Action<AgentTypes, string>? OnModelUpdate { get; set; }
        public Action? OnDownload { get; set; }
        public Action? RestartRequested { get; set; }
        public Func<bool>? IsRestartRequired { get; set; }
        public MainSettingsPage()
        {
            InitializeComponent();
            MusicSlider.OnSliderChanged += (_, _) => OnMusicVolumeChanged?.Invoke(MusicSlider.GetPercentage());
            EffectSlider.OnSliderChanged += (_, _) => OnEffectVolumeChanged?.Invoke(EffectSlider.GetPercentage());
            SetDownloadEnableDisable();
            SetDefaultsEnableDisable();
        }

        private void SetDefaultsEnableDisable()
        {
            var missing = "Not found!";
            bool anyMissingOrNotDefault = false;
            var defaultModelPath = System.IO.Path.Combine(AppPaths.Models, GameEngine.DefaultModelName);
            var defaultModel = System.IO.Path.GetFileNameWithoutExtension(defaultModelPath);
            if (File.Exists(defaultModelPath))
            {
                foreach (var t in Enum.GetValues<AgentTypes>())
                {
                    switch (t)
                    {
                        case AgentTypes.StoryArcWriter:
                            if (ModelTextStoryArcWriter.Text == missing || !ModelTextStoryArcWriter.Text.Equals(defaultModel, StringComparison.InvariantCultureIgnoreCase)) anyMissingOrNotDefault = true;
                            break;
                        case AgentTypes.DungeonMaster:
                            if (ModelTextDungeonMaster.Text == missing || !ModelTextStoryArcWriter.Text.Equals(defaultModel, StringComparison.InvariantCultureIgnoreCase)) anyMissingOrNotDefault = true;
                            break;
                        case AgentTypes.CheckNarrator:
                            if (ModelTextCheckNarrator.Text == missing || !ModelTextStoryArcWriter.Text.Equals(defaultModel, StringComparison.InvariantCultureIgnoreCase)) anyMissingOrNotDefault = true;
                            break;
                        case AgentTypes.BattleNarrator:
                            if (ModelTextBattleNarrator.Text == missing || !ModelTextStoryArcWriter.Text.Equals(defaultModel, StringComparison.InvariantCultureIgnoreCase)) anyMissingOrNotDefault = true;
                            break;
                        case AgentTypes.Compactor:
                            if (ModelTextCompactor.Text == missing || !ModelTextStoryArcWriter.Text.Equals(defaultModel, StringComparison.InvariantCultureIgnoreCase)) anyMissingOrNotDefault = true;
                            break;
                    }
                    if (anyMissingOrNotDefault) break;
                }
                DefaultButton.IsEnabled = anyMissingOrNotDefault;
            }
            else
            {
                DefaultButton.IsEnabled = false;
            }
        }

        private void SetDownloadEnableDisable()
        {
            if (File.Exists(System.IO.Path.Combine(AppPaths.Models, GameEngine.DefaultModelName)))
            {
                DownloadButton.IsEnabled = false;
            }
        }

        public void SetMusicVolume(float volume) => MusicSlider.SetPercentage(volume);
        public float GetMusicVolume() => MusicSlider.GetPercentage();

        public void SetEffectVolume(float volume) => EffectSlider.SetPercentage(volume);
        public float GetEffectVolume() => EffectSlider.GetPercentage();

        private void FindStoryArcWriterButton(object sender, EventArgs e)
        {
            if (FindModel(out var model))
            {
                OnModelUpdate?.Invoke(AgentTypes.StoryArcWriter, model!);
                UpdateOtherModelsWith(AgentTypes.StoryArcWriter, model!);
            }
        }

        private void FindDungeonMasterButton(object sender, EventArgs e)
        {
            if (FindModel(out var model))
            {
                OnModelUpdate?.Invoke(AgentTypes.DungeonMaster, model!);
                UpdateOtherModelsWith(AgentTypes.DungeonMaster, model!);
            }
        }

        public void SetModel(AgentTypes agentType, string model)
        {
            var name = System.IO.Path.GetFileNameWithoutExtension(model);
            if (!File.Exists(model)) name = "Not found!";
            foreach (var t in Enum.GetValues<AgentTypes>())
            {
                switch (t)
                {
                    case AgentTypes.StoryArcWriter:
                        if (t == agentType) ModelTextStoryArcWriter.Text = name;
                        break;
                    case AgentTypes.DungeonMaster:
                        if (t == agentType) ModelTextDungeonMaster.Text = name;
                        break;
                    case AgentTypes.CheckNarrator:
                        if (t == agentType) ModelTextCheckNarrator.Text = name;
                        break;
                    case AgentTypes.BattleNarrator:
                        if (t == agentType) ModelTextBattleNarrator.Text = name;
                        break;
                    case AgentTypes.Compactor:
                        if (t == agentType) ModelTextCompactor.Text = name;
                        break;
                }
            }
            SetDefaultsEnableDisable();
            SetRestartRequired();
        }
        //Sets specific model then checks Missing Models and sets as default
        private void UpdateOtherModelsWith(AgentTypes agentType, string model, bool all = false)
        {
            var name = System.IO.Path.GetFileNameWithoutExtension(model);
            var missing = "Not found!";
            foreach (var t in Enum.GetValues<AgentTypes>())
            {
                switch (t)
                {
                    case AgentTypes.StoryArcWriter:
                        if (all)
                        {
                            OnModelUpdate?.Invoke(t, model);
                            ModelTextStoryArcWriter.Text = name;
                        }
                        else if (t == agentType || ModelTextStoryArcWriter.Text == missing)
                        {
                            if (!ModelTextStoryArcWriter.Text.Equals(name, StringComparison.InvariantCultureIgnoreCase))
                            {
                                OnModelUpdate?.Invoke(t, model);
                                ModelTextStoryArcWriter.Text = name;
                            }

                        }
                        break;
                    case AgentTypes.DungeonMaster:
                        if (all)
                        {
                            OnModelUpdate?.Invoke(t, model);
                            ModelTextDungeonMaster.Text = name;
                        }
                        else if (t == agentType || ModelTextDungeonMaster.Text == missing)
                        {
                            if (!ModelTextDungeonMaster.Text.Equals(name, StringComparison.InvariantCultureIgnoreCase))
                            {
                                OnModelUpdate?.Invoke(t, model);
                                ModelTextDungeonMaster.Text = name;
                            }
                        }
                        break;
                    case AgentTypes.CheckNarrator:
                        if (all)
                        {
                            OnModelUpdate?.Invoke(t, model);
                            ModelTextCheckNarrator.Text = name;
                        }
                        else if (t == agentType || ModelTextCheckNarrator.Text == missing)
                        {
                            if (!ModelTextCheckNarrator.Text.Equals(name, StringComparison.InvariantCultureIgnoreCase))
                            {
                                OnModelUpdate?.Invoke(t, model);
                                ModelTextCheckNarrator.Text = name;
                            }
                        }
                        break;
                    case AgentTypes.BattleNarrator:
                        if (all)
                        {
                            OnModelUpdate?.Invoke(t, model);
                            ModelTextBattleNarrator.Text = name;
                        }
                        else if (t == agentType || ModelTextBattleNarrator.Text == missing)
                        {
                            if (!ModelTextBattleNarrator.Text.Equals(name, StringComparison.InvariantCultureIgnoreCase))
                            {
                                OnModelUpdate?.Invoke(t, model);
                                ModelTextBattleNarrator.Text = name;
                            }
                        }
                        break;
                    case AgentTypes.Compactor:
                        if (all)
                        {
                            OnModelUpdate?.Invoke(t, model);
                            ModelTextCompactor.Text = name;
                        }
                        else if (t == agentType || ModelTextCompactor.Text == missing)
                        {
                            if (!ModelTextCompactor.Text.Equals(name, StringComparison.InvariantCultureIgnoreCase))
                            {
                                OnModelUpdate?.Invoke(t, model);
                                ModelTextCompactor.Text = name;
                            }
                        }
                        break;
                }
            }
            SetDefaultsEnableDisable();
            SetRestartRequired();
        }

        private void SetRestartRequired()
        {
            if (IsRestartRequired?.Invoke() ?? false)
            {
                RestartButton.IsEnabled = true;
            }
            else
            {
                RestartButton.IsEnabled = true;
            }
        }
        private void FindCheckNarratorButton(object sender, EventArgs e)
        {
            if (FindModel(out var model))
            {
                OnModelUpdate?.Invoke(AgentTypes.CheckNarrator, model!);
                UpdateOtherModelsWith(AgentTypes.CheckNarrator, model!);
            }
        }
        private void FindBattleNarratorButton(object sender, EventArgs e)
        {
            if (FindModel(out var model))
            {
                OnModelUpdate?.Invoke(AgentTypes.BattleNarrator, model!);
                UpdateOtherModelsWith(AgentTypes.BattleNarrator, model!);
            }
        }
        private void FindCompactorButton(object sender, EventArgs e)
        {
            if (FindModel(out var model))
            {
                OnModelUpdate?.Invoke(AgentTypes.Compactor, model!);
                UpdateOtherModelsWith(AgentTypes.Compactor, model!);
            }
        }
        private bool FindModel(out string? model)
        {
            OpenFileDialog openFileDialog = new()
            {
                Title = "Select a Model File",
                InitialDirectory = AppPaths.Models,
                Filter = "GGuf files (*.gguf)|*.gguf|Smm files (*.smm)|*.smm",
                DefaultExt = ".gguf",
                Multiselect = false
            };
            bool? result = openFileDialog.ShowDialog();

            if (result == true)
            {
                model = openFileDialog.FileName;
                return true;
            }
            model = null;
            return false;
        }

        private void DefaultButton_OnClick(object sender, EventArgs e) => UpdateOtherModelsWith(AgentTypes.StoryArcWriter, System.IO.Path.Combine(AppPaths.Models, GameEngine.DefaultModelName), true);

        private void DownloadButton_OnClick(object sender, EventArgs e) => OnDownload?.Invoke();

        private void RestartButton_OnClick(object sender, EventArgs e) => RestartRequested?.Invoke();
    }
}
