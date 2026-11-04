using PathOfTheInfiniteCore.States;
using System;
using System.Collections.Generic;
using System.Text;

namespace PathOfTheInfiniteCore
{
    public enum DialogOptions { OK, OK_CANCEL, YES_NO}
    public interface IMainWindow
    {
        IReadOnlyDictionary<string, List<string>> ImageMap { get; }
        IReadOnlyList<string> MonsterImageNames { get; }
        IReadOnlyList<string> RandomMonsterImages { get; }
        public Task<IMainMenu> SetMainMenu();
        public Task<INewGame> SetNewGame();
        public Task<IStartGame> SetStartGame(SaveGame currentGame);
        public Task<IBootStrapLoading> SetBootStrapLoading();
        public Task<IDownloadDefaultModel> SetDownloadDefaultModel();
        public void ShutDown();
        public void StartAmbientMusic();
        public void SetMusicVolume(float volume);
        public void SetEffectsVolume(float volume);
        public Task<bool> ShowDialog(string? title, string message, DialogOptions options);
    }
}
