using System;
using System.Collections.Generic;
using System.Text;

namespace PathOfTheInfiniteCore.States
{
    public interface IStartGame
    {
        public Action? OnExit { get; set; }
        public Action<float>? OnMusicVolumeChanged { get; set; }
        public Action<float>? OnEffectVolumeChanged { get; set; }
        Action? OnCancelLoading { get; set; }
        public Action<string?> ContinueWithPrompt { get; set; }
        public SaveGame CurrentGame { get; }

        void RestorePreviousRightContent();
        Task<IProgress> SetLoadingView();
        void SetStartView();
        void ShowSaveGame();
    }
}
