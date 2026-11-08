using PathOfTheInfiniteCore;
using PathOfTheInfiniteCore.Interaction;
using PathOfTheInfiniteCore.States;
using PathOfTheInfiniteCore.World;
using System.Text;

namespace PathOfTheInfiniteSimulator
{
    public sealed class SimulationView : IStartGame
    {
        private readonly SaveGame _game;
        private readonly SimulationOptions _options;
        private readonly CancellationTokenSource _cts;
        private readonly Random _rng;
        private readonly List<SimulationBookResult> _books = [];
        private readonly StringBuilder _transcript = new();
        private readonly List<int> _choiceOptionCounts = [];
        private int _choiceCount;
        private int _choicesThisBook;
        private int _chancesThisBook;
        private int _shopsThisBook;
        private int _lastTurn;
        private int _selectionIndex;
        private int _healthAlerts;
        private bool _lastWasShop;
        private bool _testEndRequested;

        public SimulationView(SaveGame game, SimulationOptions options, CancellationTokenSource cts)
        {
            _game = game;
            _options = options;
            _cts = cts;
            _rng = new Random(options.Seed ^ 0x2f6e2b1);
        }

        public Action? OnExit { get; set; }
        public Action? OnBegin { get; set; }
        public Action<ChoiceOption>? OnChoiceSelected { get; set; }
        public Action<float>? OnMusicVolumeChanged { get; set; }
        public Action<float>? OnEffectVolumeChanged { get; set; }
        public Action? OnCancelLoading { get; set; }
        public Action<string?> ContinueWithPrompt { get; set; } = _ => { };
        public Action<string>? OnTestCompleteRequested { get; set; }
        public SaveGame CurrentGame => _game;
        public StoryEngine? Story { get; set; }

        public int TotalChoices => _choiceCount;
        public int BooksCompleted { get; private set; }
        public string? AbortReason { get; private set; }

        public void Abort(string reason)
        {
            AbortReason ??= reason;
            if (!_cts.IsCancellationRequested)
                _cts.Cancel();
        }

        public void SetStartView()
        {
            if (_cts.IsCancellationRequested)
                return;

            if (!_options.Quiet)
                Console.WriteLine($"Starting book {_game.Books.Count + 1}...");

            OnBegin?.Invoke();
        }

        public Task<IProgress> SetLoadingView() => Task.FromResult<IProgress>(new NullProgress());

        public void ShowSaveGame() { }
        public void RestorePreviousRightContent() { }

        public Task BeginStoryPageAsync() => Task.CompletedTask;

        public Task UpdateStoryTurnAsync(int turn)
        {
            _lastTurn = turn;
            if (_options.MaxTurns > 0 && turn >= _options.MaxTurns && !_testEndRequested)
            {
                _testEndRequested = true;
                OnTestCompleteRequested?.Invoke("victory");
            }
            return Task.CompletedTask;
        }

        public Task AppendStoryAsync(string token)
        {
            _transcript.Append(token);
            return Task.CompletedTask;
        }

        public Task SetThinkingAsync(bool visible) => Task.CompletedTask;
        public Task SetStoryLoadingAsync(bool visible) => Task.CompletedTask;

        public Task ShowChoicesAsync(ChoiceState state)
        {
            _transcript.AppendLine();
            _transcript.AppendLine($"[CHOICE] {state.Prompt}");
            foreach (var option in state.Options)
                _transcript.AppendLine($"  - {option.Label} [{option.ActionType}] enabled={option.Enabled}");

            _choiceOptionCounts.Add(state.Options.Count);
            _choiceCount++;
            _choicesThisBook++;
            if (_choiceCount > _options.MaxChoices)
            {
                Abort($"choice limit reached ({_options.MaxChoices})");
                return Task.CompletedTask;
            }

            var options = state.Options.Where(option => option.Enabled).ToList();
            if (_lastWasShop)
            {
                options = options.Where(option => option.ActionType != ActionType.Shop).ToList();
                _lastWasShop = false;
            }

            if (options.Count == 0)
            {
                Abort("no selectable choices");
                return Task.CompletedTask;
            }

            var choice = Pick(options);
            if (choice is null)
            {
                Abort("no choice matched strategy");
                return Task.CompletedTask;
            }

            _lastWasShop = choice.ActionType == ActionType.Shop;
            OnChoiceSelected?.Invoke(choice);
            return Task.CompletedTask;
        }

        public async Task<BattleResult> ShowBattleAsync(
            BattleState state,
            Func<bool, CancellationToken, Task<BattleRound>> resolveRound,
            CancellationToken ct = default)
        {
            while (state.Result == BattleResult.Unresolved)
            {
                ct.ThrowIfCancellationRequested();
                var useLuck = _options.UseLuck && state.Round == 0 && _game.CharacterSheet.Luck > 0;
                await resolveRound(useLuck, ct);
                if (state.Round >= 20 && state.Result == BattleResult.Unresolved)
                    break;
            }

            return state.Result;
        }

        public async Task ShowShopAsync(
            ShopState state,
            Func<InventoryItem, Task> buy,
            Func<InventoryItem, Task> sell,
            CancellationToken ct = default)
        {
            _shopsThisBook++;
            if (_options.BuyFromShops)
            {
                var item = state.Stock
                    .Where(candidate => candidate.Cost > 0 && candidate.Cost <= _game.CharacterSheet.Gold)
                    .OrderBy(candidate => candidate.Cost)
                    .FirstOrDefault();
                if (item is not null)
                    await buy(item);
            }

            state.Exited = true;
        }

        public async Task<bool> ShowChanceAsync(
            ChanceState state,
            Func<bool, CancellationToken, Task<ChanceRoll>> roll,
            CancellationToken ct = default)
        {
            _chancesThisBook++;
            while (!state.Success.HasValue && state.Rolls.Count < 100)
            {
                ct.ThrowIfCancellationRequested();
                var useLuck = _options.UseLuck && state.Rolls.Count == 0 && _game.CharacterSheet.Luck > 0;
                await roll(useLuck, ct);
            }

            return state.Success == true;
        }

        public Task ShowBookResultAsync(BookEndInfo info, CancellationToken ct = default)
        {
            BooksCompleted++;
            var book = _game.Books.LastOrDefault();
            var turns = book is { Segments.Count: > 0 }
                ? book.Segments.Max(segment => segment.Turn)
                : _lastTurn;
            var result = new SimulationBookResult(
                info.BookNumber,
                info.Outcome,
                info.Victory,
                turns,
                _choicesThisBook,
                book?.Battles.Count ?? 0,
                book?.Battles.Count(battle => battle.PlayerWon) ?? 0,
                _chancesThisBook,
                _shopsThisBook,
                info.BonusPoints,
                0,
                info.BonusAbility,
                _game.CharacterSheet.Health,
                _game.CharacterSheet.Skill,
                _game.CharacterSheet.Stamina,
                _game.CharacterSheet.Luck,
                _game.CharacterSheet.Gold,
                _game.CharacterSheet.Inventory.Count);
            _books.Add(result);
            _transcript.AppendLine();
            _transcript.AppendLine($"[BOOK {info.BookNumber}] {info.Outcome}: {info.Summary}");

            if (!_options.Quiet)
            {
                Console.WriteLine(
                    $"  Book {info.BookNumber}: {info.Outcome} | turns {turns} | choices {_choicesThisBook} | " +
                    $"battles {result.Battles} ({result.BattlesWon} won) | chances {_chancesThisBook} | shops {_shopsThisBook}");
            }

            _choicesThisBook = 0;
            _chancesThisBook = 0;
            _shopsThisBook = 0;
            _lastWasShop = false;
            return Task.CompletedTask;
        }

        public Task<CharacterSheet> ShowCharacterBuilderAsync(
            SaveGame game,
            int bonusPoints,
            bool bonusAbility,
            bool requiresRoll,
            CancellationToken ct = default)
        {
            var bonusRoll = requiresRoll ? _rng.Next(1, 7) : 0;
            SimulationCharacter.AddBonusPoints(game.CharacterSheet, bonusPoints + bonusRoll);
            if (bonusAbility)
                SimulationCharacter.AddBonusAbility(game.CharacterSheet, _rng);

            if (_books.Count > 0)
            {
                var book = _books[^1];
                _books[^1] = book with
                {
                    BonusPoints = bonusPoints + bonusRoll,
                    BonusRoll = bonusRoll,
                    Health = game.CharacterSheet.Health,
                    Skill = game.CharacterSheet.Skill,
                    Stamina = game.CharacterSheet.Stamina,
                    Luck = game.CharacterSheet.Luck,
                    Gold = game.CharacterSheet.Gold,
                    InventoryCount = game.CharacterSheet.Inventory.Count
                };
            }

            if (BooksCompleted >= _options.Books && !_cts.IsCancellationRequested)
                _cts.Cancel();

            return Task.FromResult(game.CharacterSheet);
        }

        public Task ShowHealthChangeAsync(int delta, CancellationToken ct = default)
        {
            if (delta < 0) _healthAlerts++;
            return Task.CompletedTask;
        }

        public SimulationReport BuildReport(TimeSpan elapsed)
        {
            var totalBattles = _books.Sum(book => book.Battles);
            var totalWins = _books.Sum(book => book.BattlesWon);
            var prologue = _game.Books
                .Select(book => book.Prologue)
                .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text))
                ?? _game.Prologue
                ?? string.Empty;
            var sceneWordCounts = _game.Books
                .SelectMany(book => book.Segments)
                .Concat(_game.StorySegments)
                .Where(segment => segment.Kind == "scene")
                .Select(segment => WordCount(segment.Text))
                .ToList();
            return new SimulationReport
            {
                Mode = _options.IsRealModel ? "model" : "design",
                Model = _options.ModelPath,
                Seed = _options.Seed,
                Strategy = _options.Strategy.ToString().ToLowerInvariant(),
                ToolRecovery = _options.ToolRecovery.ToString().ToLowerInvariant(),
                Deterministic = _options.Deterministic,
                TargetBooks = _options.Books,
                CompletedBooks = BooksCompleted,
                Completed = BooksCompleted >= _options.Books && AbortReason is null,
                AbortReason = AbortReason,
                ElapsedSeconds = elapsed.TotalSeconds,
                TotalChoices = _choiceCount,
                TotalBattles = totalBattles,
                TotalBattlesWon = totalWins,
                TotalFailures = _books.Count(book => !book.Success),
                TotalDeaths = _books.Count(book => book.Outcome.Equals("death", StringComparison.OrdinalIgnoreCase)),
                HealthAlerts = _healthAlerts,
                AgentTurns = Story?.AgentTurns ?? 0,
                AgentToolCalls = Story?.AgentToolCalls ?? 0,
                FallbackChoiceSets = Story?.FallbackChoiceSets ?? 0,
                Prologue = prologue,
                PrologueWordCount = WordCount(prologue),
                SceneWordCounts = sceneWordCounts,
                RawChoiceOptionCounts = Story is null ? [] : [.. Story.RawChoiceOptionCounts],
                ChoiceOptionCounts = [.. _choiceOptionCounts],
                RawChoiceSets = Story?.RawChoiceSets ?? 0,
                RawSingleOptionSets = Story?.RawChoiceOptionCounts.Count(count => count < 2) ?? 0,
                RawEmptyChoiceSets = Story?.ChoiceSetsWithoutChoices ?? 0,
                ChoiceSetsWithoutToolCall = Story?.ChoiceSetsWithoutToolCall ?? 0,
                PromptedChoiceRetries = Story?.PromptedChoiceRetries ?? 0,
                PromptedChoiceSuccesses = Story?.PromptedChoiceSuccesses ?? 0,
                Transcript = _transcript.ToString(),
                AverageTurns = _books.Count == 0 ? 0 : _books.Average(book => book.Turns),
                FinalCharacter = new SimulationCharacterState(
                    _game.CharacterSheet.Level,
                    _game.CharacterSheet.Health,
                    _game.CharacterSheet.Skill,
                    _game.CharacterSheet.Stamina,
                    _game.CharacterSheet.Luck,
                    _game.CharacterSheet.Gold,
                    _game.CharacterSheet.Inventory.Count,
                    [.. _game.CharacterSheet.Abilities]),
                Books = [.. _books]
            };
        }

        private static int WordCount(string? text) =>
            string.IsNullOrWhiteSpace(text)
                ? 0
                : text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

        private ChoiceOption? Pick(IReadOnlyList<ChoiceOption> options)
        {
            switch (_options.Strategy)
            {
                case SimulationStrategy.First:
                    return options[0];
                case SimulationStrategy.Last:
                    return options[^1];
                case SimulationStrategy.Safe:
                    return Prefer(options, ActionType.Story, ActionType.Check, ActionType.Shop, ActionType.Chance, ActionType.Battle);
                case SimulationStrategy.Combat:
                    return Prefer(options, ActionType.Battle, ActionType.Check, ActionType.Story, ActionType.Chance, ActionType.Shop);
                case SimulationStrategy.Random:
                    return options[_rng.Next(options.Count)];
                case SimulationStrategy.Balanced:
                default:
                {
                    var sequence = new[]
                    {
                        ActionType.Story,
                        ActionType.Check,
                        ActionType.Battle,
                        ActionType.Story,
                        ActionType.Chance,
                        ActionType.Check
                    };
                    var desired = sequence[_selectionIndex++ % sequence.Length];
                    return options.FirstOrDefault(option => option.ActionType == desired)
                        ?? Prefer(options, ActionType.Story, ActionType.Check, ActionType.Battle, ActionType.Chance, ActionType.Shop);
                }
            }
        }

        private static ChoiceOption? Prefer(IReadOnlyList<ChoiceOption> options, params ActionType[] order)
        {
            foreach (var type in order)
            {
                var match = options.FirstOrDefault(option => option.ActionType == type);
                if (match is not null) return match;
            }

            return options.FirstOrDefault();
        }

        private sealed class NullProgress : IProgress
        {
            public void SetProgress(float progress) { }
        }
    }
}
