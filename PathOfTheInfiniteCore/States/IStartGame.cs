using PathOfTheInfiniteCore.Interaction;

namespace PathOfTheInfiniteCore.States
{
    public interface IStartGame
    {
        public Action? OnExit { get; set; }
        public Action? OnBegin { get; set; }
        public Action? OnContinue { get; set; }
        public Action<ChoiceOption>? OnChoiceSelected { get; set; }
        public Action<float>? OnMusicVolumeChanged { get; set; }
        public Action<float>? OnEffectVolumeChanged { get; set; }
        Action? OnCancelLoading { get; set; }
        public Action<string?> ContinueWithPrompt { get; set; }
        public SaveGame CurrentGame { get; }

        void RestorePreviousRightContent();
        Task<IProgress> SetLoadingView();
        void SetStartView();
        void ShowSaveGame();
        Task BeginStoryPageAsync();
        Task AppendStoryAsync(string token);
        Task ShowContinueAsync(string? title = null);
        Task ShowChoicesAsync(ChoiceState state);
        Task ShowBattleAsync(BattleState state);
        Task ShowShopAsync(ShopState state);
        Task ShowChanceAsync(ChanceState state);
    }
}
