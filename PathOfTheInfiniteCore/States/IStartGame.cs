using PathOfTheInfiniteCore.Interaction;
using PathOfTheInfiniteCore.World;

namespace PathOfTheInfiniteCore.States
{
    public interface IStartGame
    {
        public Action? OnExit { get; set; }
        public Action? OnBegin { get; set; }
        public Action<ChoiceOption>? OnChoiceSelected { get; set; }
        public Action<float>? OnMusicVolumeChanged { get; set; }
        public Action<float>? OnEffectVolumeChanged { get; set; }
        Action? OnCancelLoading { get; set; }
        public Action<string?> ContinueWithPrompt { get; set; }
        public Action<string>? OnTestCompleteRequested { get; set; }
        public SaveGame CurrentGame { get; }

        void RestorePreviousRightContent();
        Task<IProgress> SetLoadingView();
        void SetStartView();
        void ShowSaveGame();
        Task BeginStoryPageAsync();
        Task UpdateStoryTurnAsync(int turn);
        Task AppendStoryAsync(string token);
        Task SetThinkingAsync(bool visible);
        Task SetStoryLoadingAsync(bool visible);
        Task ShowBookResultAsync(BookEndInfo info, CancellationToken ct = default);
        Task<CharacterSheet> ShowCharacterBuilderAsync(SaveGame game, int bonusPoints, bool bonusAbility, bool requiresRoll, CancellationToken ct = default);
        Task ShowHealthChangeAsync(int delta, CancellationToken ct = default);
        Task ShowChoicesAsync(ChoiceState state);
        Task<BattleResult> ShowBattleAsync(BattleState state, Func<bool, CancellationToken, Task<BattleRound>> resolveRound, CancellationToken ct = default);
        Task ShowShopAsync(ShopState state, Func<InventoryItem, Task> buy, Func<InventoryItem, Task> sell, CancellationToken ct = default);
        Task<bool> ShowChanceAsync(ChanceState state, Func<bool, CancellationToken, Task<ChanceRoll>> roll, CancellationToken ct = default);
    }
}
