using System;
using System.Collections.Generic;
using System.Text;

namespace PathOfTheInfiniteCore.States
{
    public interface IMainMenu
    {
        public void SetEnabledNew(bool enabled);
        public void SetEnabledContinue(bool enabled);
        public void SetEnabledLoad(bool enabled);
        public void ShowSettings();
        public void ShowLoadGame();
        
        public Action? OnNew { get; set; }
        public Action? OnContinue { get; set; }
        public Action? OnLoad { get; set; }
        public Action<SaveGame>? OnLoadGame { get; set; }
        public Action? OnSettings { get; set; }
        public Action? OnExit { get; set; }
        public Action? OnShowSupport { get; set; }
        public Action? OnRestartRequested { get; set; }
        public Func<bool>? IsRestartRequired { get; set; }
        public Action? OnDownloadDefaultModel { get; set; }
        public Action<AgentTypes, string>? OnModelUpdate { get; set; }
        public Action<float>? OnMusicVolumeChanged { get; set; }
        public void SetMusicVolume(float volume);
        public float GetMusicVolume();

        public void SetModel(AgentTypes agentType, string model);
        public Action<float>? OnEffectVolumeChanged { get; set; }
        public void SetEffectVolume(float volume);
        public float GetEffectVolume();
    }
}
