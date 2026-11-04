using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.States;

namespace PathOfTheInfiniteSimulator
{
    public sealed class SimulationWindow(SimulationView view) : IMainWindow
    {
        public IReadOnlyDictionary<string, List<string>> ImageMap { get; } = new Dictionary<string, List<string>>();
        public IReadOnlyList<string> MonsterImageNames { get; } = [];
        public IReadOnlyList<string> RandomMonsterImages { get; } = [];

        public Task<IMainMenu> SetMainMenu() => throw new NotSupportedException();
        public Task<INewGame> SetNewGame() => throw new NotSupportedException();
        public Task<IStartGame> SetStartGame(SaveGame currentGame) => Task.FromResult<IStartGame>(view);
        public Task<IBootStrapLoading> SetBootStrapLoading() => throw new NotSupportedException();
        public Task<IDownloadDefaultModel> SetDownloadDefaultModel() => throw new NotSupportedException();

        public void ShutDown() { }
        public void StartAmbientMusic() { }
        public void SetMusicVolume(float volume) { }
        public void SetEffectsVolume(float volume) { }

        public Task<bool> ShowDialog(string? title, string message, DialogOptions options)
        {
            if (!string.IsNullOrWhiteSpace(message))
                Console.Error.WriteLine($"[dialog] {title}: {message}");
            return Task.FromResult(true);
        }
    }
}
