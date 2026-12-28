using PathOfTheInfiniteCore.Agents;
using PathOfTheInfiniteCore.Interaction;
using PathOfTheInfiniteCore.States;
using PathOfTheInfiniteCore.World;
using SharpMind.Inference;
using SharpMind.Inference.Chat;
using SharpMind.Model;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Channels;

namespace PathOfTheInfiniteCore
{
    public sealed class StoryEngine : IAsyncDisposable
    {
        public IMainWindow Interface;
        public GameEngine GameEngine;
        public IStartGame GameStateView;
        public SaveGame SaveGame;
        private readonly CancellationTokenSource CancellationToken;
        private bool Started = false;
        private readonly GameLogic _logic;
        private readonly Channel<StoryInput> _input = Channel.CreateUnbounded<StoryInput>();

        private IChatSession? StoryArcWriter;
        private IChatSession? DungeonMaster;
        private IChatSession? BattleNarrator;
        private IChatSession? Compactor;
        private ChatSessionSnapshot? _dungeonMasterBase;
        private ChatSessionSnapshot? _battleNarratorBase;
        private string _lastScene = string.Empty;
        private string _lastResult = string.Empty;
        private string _turnContext = string.Empty;
        private string _pendingOutcome = string.Empty;
        private bool _adventureEnded;
        private bool _postActionPending;
        public int AgentTurns { get; private set; }
        public int AgentToolCalls { get; private set; }
        public int FallbackChoiceSets { get; private set; }

        /// <summary>
        /// Option counts exactly as the Dungeon Master returned them, before any
        /// filtering or repair. <see cref="FallbackChoiceSets"/> and the view's
        /// option counts are both post-repair, so they cannot show a model that
        /// keeps returning a single option. This can.
        /// </summary>
        public List<int> RawChoiceOptionCounts { get; } = [];

        /// <summary>Choice requests made of the Dungeon Master.</summary>
        public int RawChoiceSets { get; private set; }

        /// <summary>Choice requests where no tool call was parsed at all.</summary>
        public int ChoiceSetsWithoutToolCall { get; private set; }

        /// <summary>Choice requests that yielded no usable <c>present_choices</c> options.</summary>
        public int ChoiceSetsWithoutChoices { get; private set; }

        /// <summary>Short choice sets that triggered a targeted prompt retry.</summary>
        public int PromptedChoiceRetries { get; private set; }

        /// <summary>Prompt retries that produced a usable 2+ option set.</summary>
        public int PromptedChoiceSuccesses { get; private set; }

        public Action<string>? Trace { get; set; }
        public bool SkipWarmup { get; set; }

        private static readonly Func<string, JsonObject, CancellationToken, Task<ToolRequestResult>> ReturnToCaller =
            static (_, _, _) => Task.FromResult(ToolRequestResult.ReturnToCaller());

        /// <summary>
        /// Appended to the normal choice prompt on a retry. It names the tool so
        /// the model fixes the one thing it got wrong, asks for short labels
        /// rather than narration, and describes the line shape without quoting a
        /// filled-in example: a small model copies an example's labels verbatim
        /// instead of writing choices for the scene.
        /// </summary>
        private const string ChoiceRetryInstruction = """

            Call present_choices once with exactly 3 short action labels of 2-6 words each.
            One choice per line: id|label|actionType|detail.
            Include at least one non-combat option. Action types: story, check, chance, battle, shop.
            """;

        private sealed record StoryInput(ChoiceOption? Choice, string? Prompt, string? CompleteOutcome = null);
        private sealed record AgentTurn(string Text, JsonObject? ToolCall);
        private sealed record ChoiceReply(List<ChoiceOption> Options, string Prompt);

        private StoryArcWriterTools storyArcWriterTools;
        public StoryArcWriterTools StoryArcWriterTools => storyArcWriterTools ??= new StoryArcWriterTools(this, GameEngine.DesignMode, OnStoryArcWriterEvent);
        private DungeonMasterTools dungeonMasterTools;
        public DungeonMasterTools DungeonMasterTools => dungeonMasterTools ??= new DungeonMasterTools(this, GameEngine.DesignMode, OnStoryArcWriterEvent);
        private BattleNarratorTools battleNarratorTools;
        public BattleNarratorTools BattleNarratorTools => battleNarratorTools ??= new BattleNarratorTools(this, GameEngine.DesignMode, OnBattleNarratorEvent);

        public IChatSession GetStoryArcWriter() => EnsureSession(ref StoryArcWriter, AgentTypes.StoryArcWriter);
        public IChatSession GetDungeonMaster(bool fromLoad) => EnsureSession(ref DungeonMaster, AgentTypes.DungeonMaster);
        public IChatSession GetBattleNarrator(bool fromLoad) => EnsureSession(ref BattleNarrator, AgentTypes.BattleNarrator);
        public IChatSession GetCompactor() => EnsureSession(ref Compactor, AgentTypes.Compactor);

        private IChatSession EnsureSession(ref IChatSession? session, AgentTypes type)
        {
            if (session is null)
            {
                if (!GameEngine.DesignMode)
                    throw new InvalidOperationException($"{type} session has not been initialized.");
                session = new DesignModeChatSession(type, this);
            }
            session.ProcessToolRequest = ReturnToCaller;
            return session;
        }

        public StoryEngine(IMainWindow mainWindow, GameEngine gameEngine, IStartGame state, SaveGame currentGame, CancellationTokenSource cancellation)
        {
            Interface = mainWindow;
            GameEngine = gameEngine;
            GameStateView = state;
            CancellationToken = cancellation;
            SaveGame = currentGame;
            _logic = new GameLogic(currentGame.Seed);
        }

        public async Task Start()
        {
            if (Started) return;
            Started = true;
            SaveGame.Story ??= new StoryState();
            SaveGame.Prologue ??= string.Empty;
            if (SaveGame.CharacterSheet.BaseStamina <= 0 && SaveGame.CharacterSheet.Stamina > 0)
                SaveGame.CharacterSheet.CommitBaseStats();
            if (SaveGame.BookStart is null)
                SaveGame.BookStart = CaptureBookStart();

            Trace?.Invoke("BuildCaches start");
            var cacheLoaderPage = await GameStateView.SetLoadingView();
            GameStateView.OnCancelLoading = () => CancellationToken.Cancel();
            IProgress<float> cacheProgress = new Progress<float>(cacheLoaderPage.SetProgress);
            if (!BuildCaches(false, CancellationToken, cacheProgress, out var errors))
            {
                await Interface.ShowDialog("Error", string.Join(Environment.NewLine, errors), DialogOptions.OK);
                CancellationToken.Cancel();
                return;
            }
            Trace?.Invoke("BuildCaches done");

            GameStateView.OnBegin = () => _input.Writer.TryWrite(new StoryInput(null, null));
            GameStateView.OnChoiceSelected = choice => _input.Writer.TryWrite(new StoryInput(choice, null));
            GameStateView.ContinueWithPrompt = prompt => _input.Writer.TryWrite(new StoryInput(null, prompt));
            GameStateView.OnTestCompleteRequested = outcome => _input.Writer.TryWrite(new StoryInput(null, null, outcome));
            GameStateView.SetStartView();
            Trace?.Invoke("Start view ready");

            try
            {
                await RunGameLoopAsync(CancellationToken.Token);
            }
            catch (OperationCanceledException) { }
        }

        private async Task RunGameLoopAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                var input = await _input.Reader.ReadAsync(ct);
                if (!string.IsNullOrWhiteSpace(input.CompleteOutcome))
                {
                    await CompleteBookForTestingAsync(input.CompleteOutcome, ct);
                    continue;
                }
                if (input.Choice is not null)
                {
                    await HandleChoiceAsync(input.Choice, ct);
                    continue;
                }
                if (input.Prompt is not null)
                {
                    _lastResult = input.Prompt;
                    await RunBeatAsync(ct);
                    continue;
                }
                if (SaveGame.CurrentState == InteractionState.PROLOGUE)
                    await RunBeatAsync(ct);
            }
        }

        private async Task RunBeatAsync(CancellationToken ct, bool startNewPage = true)
        {
            SaveGame.CurrentState = InteractionState.GENERATING;
            if (startNewPage)
                await GameStateView.BeginStoryPageAsync();
            else
                await GameStateView.SetStoryLoadingAsync(true);

            var scene = await InvokeAgentAsync(GetStoryArcWriter(), null, BuildScenePrompt(), appendToStory: true, ct, guard: CreateSceneGuard());
            await GameStateView.SetStoryLoadingAsync(false);

            // If the sanitizer removed a derailed reply, keep the page readable
            // instead of showing a blank page and reusing the previous scene.
            if (string.IsNullOrWhiteSpace(scene.Text))
            {
                const string fallback = "The road ahead is quiet for now. The next move is yours.";
                await GameStateView.AppendStoryAsync(fallback);
                scene = scene with { Text = fallback };
            }

            if (!string.IsNullOrWhiteSpace(scene.Text))
            {
                _lastScene = scene.Text;
                SaveGame.StorySegments.Add(new StorySegment
                {
                    Text = scene.Text,
                    Kind = "scene",
                    Turn = SaveGame.Turn,
                    Book = SaveGame.CharacterSheet.Level + 1
                });
            }

            await GameStateView.SetThinkingAsync(true);
            ChoiceState choices;
            try
            {
                choices = await GetChoicesAsync(_lastScene, ct);
            }
            finally
            {
                await GameStateView.SetThinkingAsync(false);
            }
            SaveGame.CurrentState = InteractionState.CHOICE;
            SaveGame.ChoiceState = choices;
            await GameStateView.ShowChoicesAsync(choices);
            SaveGame.Save(SaveGame.AutoSaveFile, out _);
        }

        private async Task<ChoiceState> GetChoicesAsync(string scene, CancellationToken ct)
        {
            var session = GetDungeonMaster(false);
            var baseSnapshot = _dungeonMasterBase ??= await CreateBaseAsync(session);
            // The Dungeon Master answers with a tool call; any prose it emits is
            // chat preamble or tool-recovery text, never story. Keep it off the
            // book page so a failed tool call cannot leak "I couldn't complete
            // that request" into the narration.
            var reply = await RequestChoicesAsync(
                session, baseSnapshot, BuildChoosePrompt(scene), "What do you do?", ct);
            var options = reply.Options;
            options = options
                .Where(option => ChoiceRules.For(option.ActionType).Consume != ConsumeScope.Book
                    || !SaveGame.UsedOneShotChoices.Contains(option.Id))
                .ToList();
            if (options.Any(option => option.ActionType == ActionType.Battle))
                options = options.Where(option => option.ActionType != ActionType.Chance).ToList();
            if (options.Count == 0)
            {
                FallbackChoiceSets++;
                options = [new ChoiceOption("continue", "Continue", new StoryAction())];
            }

            var prompt = StoryTextSanitizer.Clean(reply.Prompt);
            if (string.IsNullOrWhiteSpace(prompt)) prompt = "What do you do?";

            SaveGame.PendingBattle = options
                .Where(option => ChoiceRules.For(option.ActionType).StartsPendingBattle)
                .Select(option => option.Action)
                .OfType<BattleAction>()
                .FirstOrDefault();
            options = ChoiceSetRepair.ApplyPendingBattleAvailability(options, SaveGame.PendingBattle);
            options = ChoiceSetRepair.EnsurePlayable(options, SaveGame.PendingBattle, Trace);
            options = ChoiceSetRepair.EnsureMinimumChoices(options, SaveGame.PendingBattle, trace: Trace);

            return new ChoiceState { Prompt = prompt, Options = options };
        }

        private async Task PresentAfterActionChoicesAsync(string result, CancellationToken ct)
        {
            SaveGame.CurrentState = InteractionState.GENERATING;
            var session = GetDungeonMaster(false);
            var baseSnapshot = _dungeonMasterBase ??= await CreateBaseAsync(session);
            var prompt = Phase("AFTER", $"""
                Scene:
                {_lastScene}

                Just resolved:
                {result}

                Present 3 choices that follow this outcome: Continue plus at least two
                concrete alternatives that fit the aftermath (for example search the area,
                tend wounds, talk, take a different route, or use an ability).
                Never present only Continue, and never present a single option.
                Call present_choices and nothing else: do not call begin_combat,
                start_chance, relay_summary, or end_adventure on this turn.
                Do not narrate the next scene. A chance outcome is relayed to the story writer.
                """);
            await GameStateView.SetThinkingAsync(true);
            ChoiceReply reply;
            try
            {
                reply = await RequestChoicesAsync(session, baseSnapshot, prompt, "What now?", ct);
            }
            finally
            {
                await GameStateView.SetThinkingAsync(false);
            }
            var options = reply.Options;
            options = options
                .Where(option => ChoiceRules.For(option.ActionType).Consume != ConsumeScope.Book
                    || !SaveGame.UsedOneShotChoices.Contains(option.Id))
                .ToList();
            if (options.Any(option => option.ActionType == ActionType.Battle))
                options = options.Where(option => option.ActionType != ActionType.Chance).ToList();
            if (options.Count == 0)
            {
                FallbackChoiceSets++;
                options = [new ChoiceOption("continue", "Continue", new StoryAction())];
            }
            if (!options.Any(option => option.ActionType == ActionType.Story
                    && option.Label.Contains("continue", StringComparison.OrdinalIgnoreCase)))
            {
                options.Insert(0, new ChoiceOption("continue", "Continue", new StoryAction()));
            }
            var promptText = StoryTextSanitizer.Clean(reply.Prompt);
            if (string.IsNullOrWhiteSpace(promptText)) promptText = "What now?";

            SaveGame.PendingBattle = options
                .Where(option => ChoiceRules.For(option.ActionType).StartsPendingBattle)
                .Select(option => option.Action)
                .OfType<BattleAction>()
                .FirstOrDefault();
            options = ChoiceSetRepair.ApplyPendingBattleAvailability(options, SaveGame.PendingBattle);
            options = ChoiceSetRepair.EnsurePlayable(options, SaveGame.PendingBattle, Trace);
            options = ChoiceSetRepair.EnsureMinimumChoices(options, SaveGame.PendingBattle, trace: Trace);

            SaveGame.CurrentState = InteractionState.CHOICE;
            SaveGame.ChoiceState = new ChoiceState { Prompt = promptText, Options = options };
            await GameStateView.ShowChoicesAsync(SaveGame.ChoiceState);
            SaveGame.Save(SaveGame.AutoSaveFile, out _);
        }

        private async Task HandleChoiceAsync(ChoiceOption choice, CancellationToken ct)
        {
            if (!choice.Enabled)
            {
                SaveGame.CurrentState = InteractionState.CHOICE;
                if (SaveGame.ChoiceState is not null)
                    await GameStateView.ShowChoicesAsync(SaveGame.ChoiceState);
                return;
            }

            _adventureEnded = false;
            _postActionPending = false;
            var rule = ChoiceRules.For(choice.ActionType);
            var storyAction = rule.CreatesStoryPage;
            var sideVisit = rule.Consume == ConsumeScope.None;

            if (rule.Consume != ConsumeScope.None)
                SaveGame.ChoiceState?.Options.RemoveAll(option => option.Id == choice.Id);

            if (rule.Consume == ConsumeScope.Book)
                SaveGame.UsedOneShotChoices.Add(choice.Id);

            if (storyAction)
                await GameStateView.BeginStoryPageAsync();

            // A chosen fight also needs a line on the page first: the battle
            // view only fills the right-hand page, so without this the player
            // sees the previous scene and then a battle with no explanation.
            if (choice.Action is BattleAction chosenBattle)
                await ShowBattleLeadInAsync(null, chosenBattle.Enemy.Name, ct);

            var outcome = choice.Action switch
            {
                BattleAction battle => await RunBattleAsync(battle, ct),
                ShopAction shop => await RunShopAsync(shop, ct),
                ChanceAction chance => await RunChanceAsync(chance, ct),
                EndAction end => await RunEndAsync(end, ct),
                _ => await ResolveActionAsync(choice, ct)
            };

            var takesTurn = rule.Turn switch
            {
                TurnRule.Always => true,
                TurnRule.Never => false,
                TurnRule.OnSuccess => outcome.Success == true,
                TurnRule.OnFailure => outcome.Success == false,
                _ => false
            };

            if (takesTurn)
            {
                var healthBefore = SaveGame.CharacterSheet.Health;
                _turnContext = _logic.EndTurn(this, choice.Label);
                var healthLost = healthBefore - SaveGame.CharacterSheet.Health;
                if (healthLost > 0)
                    _ = GameStateView.ShowHealthChangeAsync(-healthLost, ct);
                if (storyAction)
                    await GameStateView.UpdateStoryTurnAsync(SaveGame.Turn);
            }
            else
            {
                _turnContext = string.Empty;
            }

            SaveGame.Story.AddBeat(takesTurn ? $"Turn {SaveGame.Turn}: {choice.Label}" : choice.Label);

            if (await EndByDeathAsync(ct))
                return;

            if (sideVisit)
            {
                SaveGame.CurrentState = InteractionState.CHOICE;
                if (SaveGame.ChoiceState is not null)
                {
                    if (SaveGame.PendingBattle is not null)
                        SaveGame.ChoiceState.Prompt = $"{SaveGame.PendingBattle.Enemy?.Name ?? "The enemy"} still blocks the way.";
                    await GameStateView.ShowChoicesAsync(SaveGame.ChoiceState);
                }
                SaveGame.Save(SaveGame.AutoSaveFile, out _);
                return;
            }

            if (rule.StartsPendingBattle)
                SaveGame.PendingBattle = null;

            var result = outcome.Summary;
            _lastResult = result;
            SaveGame.Story.AddBeat(result);
            SaveGame.StorySegments.Add(new StorySegment
            {
                Text = result,
                Kind = choice.ActionType == ActionType.End ? "epilogue" : "result",
                Turn = SaveGame.Turn,
                Book = SaveGame.CharacterSheet.Level + 1
            });

            if (outcome.Ended || choice.ActionType == ActionType.End)
            {
                _pendingOutcome = choice.ActionType == ActionType.End
                    ? (choice.Action as EndAction)?.Outcome ?? "abandoned"
                    : "victory";
                await FinishAsync(result, ct);
                return;
            }

            if (choice.ActionType == ActionType.Battle)
            {
                await PresentAfterActionChoicesAsync(result, ct);
                return;
            }

            var relay = await RunConsequenceLoopAsync(choice, result, ct);
            _lastResult = relay;
            SaveGame.Story.AddBeat(relay);

            if (_postActionPending)
            {
                SaveGame.StorySegments.Add(new StorySegment
                {
                    Text = relay,
                    Kind = "result",
                    Turn = SaveGame.Turn,
                    Book = SaveGame.CharacterSheet.Level + 1
                });
            }

            if (await EndByDeathAsync(ct))
                return;

            if (_postActionPending)
            {
                _postActionPending = false;
                SaveGame.CharacterSheet.TickBuffs();
                SaveGame.Save(SaveGame.AutoSaveFile, out _);
                await PresentAfterActionChoicesAsync(relay, ct);
                return;
            }

            if (_adventureEnded)
            {
                _adventureEnded = false;
                SaveGame.StorySegments.Add(new StorySegment
                {
                    Text = relay,
                    Kind = "epilogue",
                    Turn = SaveGame.Turn,
                    Book = SaveGame.CharacterSheet.Level + 1
                });
                SaveGame.CharacterSheet.TickBuffs();
                await FinishAsync(relay, ct);
                return;
            }

            SaveGame.CharacterSheet.TickBuffs();
            SaveGame.Save(SaveGame.AutoSaveFile, out _);

            if (SaveGame.PendingBattle is not null)
            {
                if (SaveGame.ChoiceState is not null)
                {
                    SaveGame.ChoiceState.Prompt = $"{SaveGame.PendingBattle.Enemy?.Name ?? "The enemy"} still blocks the way.";
                    SaveGame.CurrentState = InteractionState.CHOICE;
                    await GameStateView.ShowChoicesAsync(SaveGame.ChoiceState);
                }

                SaveGame.Save(SaveGame.AutoSaveFile, out _);
                return;
            }

            if (storyAction)
            {
                await GameStateView.AppendStoryAsync("\n\n");
                await RunBeatAsync(ct, startNewPage: false);
            }
            else
            {
                await RunBeatAsync(ct, startNewPage: true);
            }
        }

        private Task<InteractionOutcome> ResolveActionAsync(ChoiceOption choice, CancellationToken ct)
        {
            SaveGame.CurrentState = InteractionState.GENERATING;

            if (choice.Action is CheckAction checkAction)
            {
                var stat = checkAction.Stat;
                var resolvedStat = stat.ToLowerInvariant() switch
                {
                    "health" => "Health",
                    "skill" => "Skill",
                    "stamina" => "Stamina",
                    "luck" => "Luck",
                    _ => "Skill"
                };
                var check = _logic.ResolveCheck(SaveGame.CharacterSheet, resolvedStat, checkAction.Difficulty);
                var summary = $"{choice.Label}: roll {check.Roll} + {check.StatValue} vs {checkAction.Difficulty} -> {(check.Success ? "success" : "failure")} (margin {check.Margin})";
                return Task.FromResult(new InteractionOutcome(summary, check.Success));
            }

            var hint = (choice.Action as StoryAction)?.Hint;
            var result = string.IsNullOrWhiteSpace(hint) ? $"{choice.Label}." : hint;
            return Task.FromResult(new InteractionOutcome(result));
        }

        private async Task<InteractionOutcome> RunBattleAsync(BattleAction action, CancellationToken ct)
        {
            SaveGame.CurrentState = InteractionState.BATTLE;
            var generated = _logic.GenerateStats(SaveGame, action.Enemy.Name, action.Enemy.Image);
            var enemy = new EnemySheet
            {
                Name = action.Enemy.Name,
                Type = action.Enemy.Type,
                Image = ResolveMonsterImage(action.Enemy.Image, action.Enemy.Name, action.Enemy.Type),
                Skill = generated.Skill,
                Stamina = generated.Stamina
            };
            enemy.StartSkill = enemy.Skill;
            enemy.StartStamina = enemy.Stamina;

            var state = new BattleState { Enemy = enemy };
            SaveGame.BattleState = state;
            var result = await GameStateView.ShowBattleAsync(
                state,
                (useLuck, token) => ResolveBattleRoundAsync(state, useLuck, token),
                ct);
            state.Result = result;
            SaveGame.BattleState = state;
            SaveGame.Battles.Add(new BattleRecord
            {
                EnemyName = enemy.Name,
                EnemyType = enemy.Type,
                Stamina = enemy.StartStamina,
                Skill = enemy.StartSkill,
                DamageDealt = Math.Clamp(enemy.StartStamina - enemy.Stamina, 0, enemy.StartStamina),
                PlayerWon = result == BattleResult.PlayerWins,
                Turn = SaveGame.Turn,
                Book = SaveGame.CharacterSheet.Level + 1,
                Image = enemy.Image
            });

            var summary = result switch
            {
                BattleResult.PlayerWins => $"You defeated {enemy.Name}.",
                BattleResult.EnemyWins => $"You were slain by {enemy.Name}.",
                _ => $"The fight with {enemy.Name} ends unresolved."
            };
            return new InteractionOutcome(summary, result == BattleResult.PlayerWins);
        }

        private async Task<BattleRound> ResolveBattleRoundAsync(BattleState state, bool useLuck, CancellationToken ct)
        {
            if (state.Enemy is null)
                throw new InvalidOperationException("Battle has no enemy.");

            state.Round++;
            var playerRoll1 = _logic.Roll();
            var playerRoll2 = _logic.Roll();
            var enemyRoll1 = _logic.Roll();
            var enemyRoll2 = _logic.Roll();
            state.Result = _logic.ProcessBattleTurn(
                SaveGame.CharacterSheet,
                playerRoll1,
                playerRoll2,
                state.Enemy,
                enemyRoll1,
                enemyRoll2,
                useLuck);

            if (state.Round >= 20 && state.Result == BattleResult.Unresolved)
                state.Result = BattleResult.Ended;

            var playerTotal = SaveGame.CharacterSheet.Skill + playerRoll1 + playerRoll2 + _logic.LastLuckBonus;
            var enemyTotal = state.Enemy.Skill + enemyRoll1 + enemyRoll2;
            var round = new BattleRound(
                playerRoll1,
                playerRoll2,
                enemyRoll1,
                enemyRoll2,
                state.Result,
                playerTotal,
                enemyTotal,
                _logic.LastLuckBonus);
            state.Rounds.Add(round);

            var prompt = Phase("BATTLE", $"""
                Player: {SaveGame.CharacterSheet.Name}
                Enemy: {state.Enemy.Name} ({state.Enemy.Type})
                Round: {state.Round}
                Player rolls: {playerRoll1}, {playerRoll2}
                Enemy rolls: {enemyRoll1}, {enemyRoll2}
                Player total: {playerTotal}{(round.LuckBonus > 0 ? $" (+ Luck {round.LuckBonus})" : string.Empty)}
                Enemy total: {enemyTotal}
                Result: {DescribeBattle(state.Result, state.Enemy)}
                Narrate only this exchange in one short sentence of about 13 words,
                never more than 17 words. Do not summarize the fight or write a paragraph.
                This is a fantasy story, not a coding task: never write code or corrections.
                """);
            var turn = await InvokeAgentAsync(
                GetBattleNarrator(false),
                _battleNarratorBase ??= await CreateBaseAsync(GetBattleNarrator(false)),
                prompt,
                appendToStory: false,
                ct);

            var narration = BattleNarration.Shorten(turn.Text);
            state.Commentary.Add(string.IsNullOrWhiteSpace(narration)
                ? DescribeBattle(state.Result, state.Enemy)
                : narration);
            return round;
        }

        private async Task<InteractionOutcome> RunChanceAsync(ChanceAction action, CancellationToken ct)
        {
            SaveGame.CurrentState = InteractionState.CHANCE;
            var state = new ChanceState { Game = action.Game };
            SaveGame.ChanceState = state;
            var success = await GameStateView.ShowChanceAsync(
                state,
                (useLuck, token) => ResolveChanceRollAsync(state, useLuck, token),
                ct);
            state.Success = success;
            SaveGame.ChanceState = state;

            var summary = success
                ? $"You win the {state.Game.Type} contest."
                : $"You lose the {state.Game.Type} contest.";
            return new InteractionOutcome(summary, success);
        }

        private Task<ChanceRoll> ResolveChanceRollAsync(ChanceState state, bool useLuck, CancellationToken ct)
        {
            var game = state.Game;
            var playerDie1 = _logic.Roll(game.DiceSides);
            var playerDie2 = _logic.Roll(game.DiceSides);
            var baseStat = game.PlayerStat.Equals("Luck", StringComparison.OrdinalIgnoreCase)
                ? 0
                : GetStatValue(SaveGame.CharacterSheet, game.PlayerStat);
            var luckBonus = useLuck ? GetStatValue(SaveGame.CharacterSheet, "Luck") : 0;
            if (useLuck)
                SaveGame.CharacterSheet.Luck -= 1;

            var playerTotal = playerDie1 + playerDie2 + baseStat + luckBonus;

            int? opponentTotal = null;
            int[]? opponentDice = null;
            if (!string.IsNullOrWhiteSpace(game.OpponentName))
            {
                var opponentDie1 = _logic.Roll(game.DiceSides);
                var opponentDie2 = _logic.Roll(game.DiceSides);
                opponentDice = [opponentDie1, opponentDie2];
                opponentTotal = opponentDie1 + opponentDie2 + game.OpponentBonus;
            }

            var roll = new ChanceRoll(
                [playerDie1, playerDie2],
                opponentDice,
                playerTotal,
                opponentTotal,
                opponentTotal is null
                    ? $"score {state.Rolls.Where(r => r.OpponentTotal is null).Sum(r => r.PlayerTotal) + playerTotal}"
                    : playerTotal > opponentTotal ? "win" : "lose",
                UsedLuck: useLuck,
                LuckBonus: luckBonus);

            state.Rolls.Add(roll);

            var wins = state.Rolls.Count(r => r.OpponentTotal is not null && r.PlayerTotal > r.OpponentTotal);
            var score = state.Rolls.Where(r => r.OpponentTotal is null).Sum(r => r.PlayerTotal);
            if (game.Type == ChanceGameType.ReachTarget)
            {
                if (score >= game.Target) state.Success = true;
                else if (state.Rolls.Count >= game.MaxRolls) state.Success = false;
            }
            else
            {
                if (wins >= game.Target) state.Success = true;
                else if (state.Rolls.Count >= game.MaxRolls) state.Success = false;
            }

            return Task.FromResult(roll);
        }

        private async Task<InteractionOutcome> RunShopAsync(ShopAction action, CancellationToken ct)
        {
            SaveGame.CurrentState = InteractionState.SHOP;
            var catalogue = CharacterHelper.InventoryOptions();
            var stock = new List<InventoryItem>();
            foreach (var item in action.Shop.Items)
            {
                var baseItem = catalogue.FirstOrDefault(i => i.Name.Equals(item.Name, StringComparison.InvariantCultureIgnoreCase));
                stock.Add(baseItem is null
                    ? new InventoryItem(item.Name, Math.Max(1, item.Cost), false, null)
                    : new InventoryItem(item.Name, baseItem.Cost, baseItem.Discard, baseItem.Buffs));
            }

            var state = new ShopState { Name = action.Shop.Name, Stock = stock };
            SaveGame.ShopState = state;
            await GameStateView.ShowShopAsync(
                state,
                item => BuyItemAsync(state, item),
                item => SellItemAsync(state, item),
                ct);

            return new InteractionOutcome($"You leave {state.Name}.");
        }

        private Task BuyItemAsync(ShopState state, InventoryItem item)
        {
            var sheet = SaveGame.CharacterSheet;
            if (!state.Stock.Contains(item) || sheet.Gold < item.Cost)
                return Task.CompletedTask;

            sheet.Gold -= item.Cost;
            sheet.Inventory.Add(item.Clone());
            state.Purchases.Add(item.Name);
            state.Stock.Remove(item);
            return Task.CompletedTask;
        }

        private Task SellItemAsync(ShopState state, InventoryItem item)
        {
            var sheet = SaveGame.CharacterSheet;
            var owned = sheet.Inventory.FirstOrDefault(i =>
                ReferenceEquals(i, item) || i.Name.Equals(item.Name, StringComparison.InvariantCultureIgnoreCase));
            if (owned is null)
                return Task.CompletedTask;

            sheet.Inventory.Remove(owned);
            var price = Math.Max(1, item.Cost / 2);
            sheet.Gold += price;
            state.Stock.Add(new InventoryItem(owned.Name, price, owned.Discard, owned.Buffs));
            state.Purchases.Add($"Sold {item.Name} for {price}g");
            return Task.CompletedTask;
        }

        private string? ResolveMonsterImage(string? requested, string name, string type)
        {
            if (!string.IsNullOrWhiteSpace(requested) && System.IO.File.Exists(requested))
                return requested;

            var map = Interface.ImageMap;
            foreach (var candidate in new[] { requested, name, type })
            {
                if (string.IsNullOrWhiteSpace(candidate)) continue;

                var key = map.Keys.FirstOrDefault(k =>
                    k.Equals(candidate, StringComparison.InvariantCultureIgnoreCase));
                key ??= map.Keys.FirstOrDefault(k =>
                    candidate.Contains(k, StringComparison.InvariantCultureIgnoreCase) ||
                    k.Contains(candidate, StringComparison.InvariantCultureIgnoreCase));

                if (key is not null)
                    return map[key].FirstOrDefault();
            }

            // The model invented a creature name we don't have. Fall back to a
            // file tagged ",random" so the battle page still gets an image.
            var randomPool = Interface.RandomMonsterImages;
            if (randomPool.Count > 0)
                return randomPool[Random.Shared.Next(randomPool.Count)];

            var allImages = map.Values
                .SelectMany(files => files)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (allImages.Count > 0)
                return allImages[Random.Shared.Next(allImages.Count)];

            return null;
        }

        private async Task<InteractionOutcome> RunEndAsync(EndAction action, CancellationToken ct)
        {
            SaveGame.CurrentState = InteractionState.GENERATING;
            var result = $"The adventure ends: {action.Outcome}.";
            await GameStateView.AppendStoryAsync(result + " ");
            return new InteractionOutcome(result, Ended: true);
        }

        private async Task CompleteBookForTestingAsync(string outcome, CancellationToken ct)
        {
            _adventureEnded = false;
            _pendingOutcome = outcome;
            var ending = IsVictoryOutcome(outcome)
                ? "The adventure is concluded successfully (test)."
                : "The adventure is concluded as a failure (test).";
            SaveGame.Story.AddBeat(ending);
            SaveGame.StorySegments.Add(new StorySegment
            {
                Text = ending,
                Kind = "epilogue",
                Turn = SaveGame.Turn,
                Book = SaveGame.CharacterSheet.Level + 1
            });
            await GameStateView.AppendStoryAsync(ending + " ");
            await FinishAsync(ending, ct);
        }

        private async Task<bool> EndByDeathAsync(CancellationToken ct)
        {
            if (SaveGame.CharacterSheet.Stamina > 0)
                return false;

            _pendingOutcome = "death";
            var ending = "Your stamina is spent. The adventure ends here.";
            SaveGame.Story.AddBeat(ending);
            SaveGame.StorySegments.Add(new StorySegment
            {
                Text = ending,
                Kind = "epilogue",
                Turn = SaveGame.Turn,
                Book = SaveGame.CharacterSheet.Level + 1
            });
            await GameStateView.AppendStoryAsync(ending + " ");
            await FinishAsync(ending, ct);
            return true;
        }

        private async Task FinishAsync(string result, CancellationToken ct)
        {
            var outcome = string.IsNullOrWhiteSpace(_pendingOutcome) ? "ended" : _pendingOutcome;
            var victory = IsVictoryOutcome(outcome);
            var bookNumber = SaveGame.CharacterSheet.Level + 1;
            var goldAtEnd = SaveGame.CharacterSheet.Gold;
            var bonusPoints = victory ? GameLogic.ExtraPlayerPointsPerBook : 0;
            var summary = string.IsNullOrWhiteSpace(result)
                ? $"The adventure concludes: {outcome}."
                : result;

            ArchiveCurrentBook(outcome);
            var bonusAbility = SaveGame.BonusAbilityAvailable;
            SaveGame.CharacterSheet.Gold = victory
                ? goldAtEnd + GameLogic.StartingGold
                : GameLogic.StartingGold;
            _pendingOutcome = string.Empty;
            SaveGame.CurrentState = InteractionState.EPILOGUE;
            SaveGame.Save(SaveGame.AutoSaveFile, out _);

            var info = new BookEndInfo(
                bookNumber,
                outcome,
                summary,
                victory,
                bonusPoints,
                bonusAbility,
                SaveGame.CharacterSheet.Gold);
            await GameStateView.ShowBookResultAsync(info, ct);

            var sheet = await GameStateView.ShowCharacterBuilderAsync(SaveGame, bonusPoints, bonusAbility, victory, ct);
            sheet.EditMode = false;
            sheet.CommitBaseStats();
            SaveGame.CharacterSheet = sheet;
            SaveGame.BonusStatRollAvailable = false;
            SaveGame.BonusAbilityAvailable = false;
            SaveGame.BookStart = CaptureBookStart();
            SaveGame.Save(SaveGame.AutoSaveFile, out _);

            await StartNextBookAsync(ct);
        }

        private static bool IsVictoryOutcome(string? outcome)
        {
            if (string.IsNullOrWhiteSpace(outcome)) return false;
            var value = outcome.Trim();
            return value.Equals("victory", StringComparison.OrdinalIgnoreCase)
                || value.Equals("success", StringComparison.OrdinalIgnoreCase)
                || value.Equals("win", StringComparison.OrdinalIgnoreCase)
                || value.Equals("won", StringComparison.OrdinalIgnoreCase);
        }

        private async Task StartNextBookAsync(CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            SaveGame.CurrentState = InteractionState.PROLOGUE;
            SaveGame.Save(SaveGame.AutoSaveFile, out _);

            var loader = await GameStateView.SetLoadingView();
            IProgress<float> progress = new Progress<float>(loader.SetProgress);

            await DisposeAgentsForNewBookAsync();
            _lastScene = string.Empty;
            _lastResult = string.Empty;
            _turnContext = string.Empty;
            _adventureEnded = false;
            _postActionPending = false;

            if (!BuildCaches(false, CancellationToken, progress, out var errors))
            {
                await Interface.ShowDialog("Error", string.Join(Environment.NewLine, errors), DialogOptions.OK);
                CancellationToken.Cancel();
                return;
            }

            _dungeonMasterBase = null;
            _battleNarratorBase = null;
            GameStateView.SetStartView();
            SaveGame.Save(SaveGame.AutoSaveFile, out _);
        }

        private async Task DisposeAgentsForNewBookAsync()
        {
            async Task CloseAsync(IChatSession? session)
            {
                if (session is null) return;
                try
                {
                    await session.DisposeAsync();
                }
                catch
                {
                }
            }

            await CloseAsync(StoryArcWriter);
            await CloseAsync(DungeonMaster);
            await CloseAsync(BattleNarrator);
            await CloseAsync(Compactor);
            StoryArcWriter = null;
            DungeonMaster = null;
            BattleNarrator = null;
            Compactor = null;

            _dungeonMasterBase = null;
            _battleNarratorBase = null;
        }

        private void ArchiveCurrentBook(string outcome)
        {
            if (string.IsNullOrWhiteSpace(SaveGame.Prologue)
                && SaveGame.StorySegments.Count == 0
                && SaveGame.Battles.Count == 0)
            {
                return;
            }

            var number = SaveGame.CharacterSheet.Level + 1;
            if (!SaveGame.Books.Any(book => book.Number == number))
            {
                SaveGame.Books.Add(new BookRecord
                {
                    Number = number,
                    Outcome = outcome,
                    Prologue = SaveGame.Prologue,
                    Segments = [.. SaveGame.StorySegments],
                    Battles = [.. SaveGame.Battles]
                });
            }

            var sheet = SaveGame.CharacterSheet;
            var victory = IsVictoryOutcome(outcome);
            if (victory)
            {
                sheet.ActiveBuffs.Clear();
                sheet.ResetBaseStata();
                SaveGame.BonusStatRollAvailable = true;
                SaveGame.BonusAbilityAvailable = CharacterHelper.GetAbilitesFor(sheet.Class)
                    .Any(ability => !sheet.HasAbility(ability));
            }
            else
            {
                RestoreBookStart();
                sheet.Inventory.Clear();
                sheet.ConsumedItems.Clear();
                SaveGame.BonusStatRollAvailable = false;
                SaveGame.BonusAbilityAvailable = false;
            }

            SaveGame.LastOutcome = outcome;
            sheet.Level++;
            SaveGame.Story = new StoryState();
            SaveGame.StorySegments.Clear();
            SaveGame.Battles.Clear();
            SaveGame.UsedOneShotChoices.Clear();
            SaveGame.Prologue = string.Empty;
            SaveGame.Turn = 0;
            SaveGame.CurrentState = InteractionState.PROLOGUE;
            SaveGame.ChoiceState = null;
            SaveGame.PendingBattle = null;
            SaveGame.BattleState = null;
            SaveGame.ChanceState = null;
            SaveGame.ShopState = null;
            SaveGame.StoryArcWriterSnapshot = null;
            SaveGame.DungeonMasterSnapshot = null;
            SaveGame.BattleNarratorSnapshot = null;
            SaveGame.CompactorSnapshot = null;
            _lastScene = string.Empty;
            _lastResult = string.Empty;
            SaveGame.BookStart = CaptureBookStart();
        }

        private CharacterSnapshot CaptureBookStart()
        {
            var sheet = SaveGame.CharacterSheet;
            return new CharacterSnapshot
            {
                Stats = new(sheet.Stats),
                BaseHealth = sheet.BaseHealth,
                BaseSkill = sheet.BaseSkill,
                BaseStamina = sheet.BaseStamina,
                BaseLuck = sheet.BaseLuck,
                Abilities = [.. sheet.Abilities]
            };
        }

        private void RestoreBookStart()
        {
            var sheet = SaveGame.CharacterSheet;
            var snapshot = SaveGame.BookStart;
            if (snapshot is null)
            {
                sheet.ActiveBuffs.Clear();
                sheet.ResetBaseStata();
                return;
            }

            sheet.BaseHealth = snapshot.BaseHealth;
            sheet.BaseSkill = snapshot.BaseSkill;
            sheet.BaseStamina = snapshot.BaseStamina;
            sheet.BaseLuck = snapshot.BaseLuck;
            sheet.Stats.Clear();
            foreach (var (stat, value) in snapshot.Stats)
                sheet.SetStat(stat, value);
            sheet.Abilities.Clear();
            foreach (var ability in snapshot.Abilities)
                sheet.AddAbility(ability);
            sheet.ActiveBuffs.Clear();
        }

        private async Task<string> RunConsequenceLoopAsync(ChoiceOption choice, string result, CancellationToken ct)
        {
            SaveGame.CurrentState = InteractionState.GENERATING;
            var session = GetDungeonMaster(false);
            var baseSnapshot = _dungeonMasterBase ??= await CreateBaseAsync(session);

            for (var i = 0; i < 4; i++)
            {
                // Same rule as the choice prompt: this agent returns a tool call,
                // and its prose is recovery/chat text, not narration.
                await GameStateView.SetThinkingAsync(true);
                AgentTurn turn;
                try
                {
                    turn = await InvokeAgentAsync(session, baseSnapshot, BuildConsequencePrompt(choice, result), appendToStory: false, ct);
                }
                finally
                {
                    await GameStateView.SetThinkingAsync(false);
                }
                var tool = turn.ToolCall?["tool"]?.GetValue<string>();
                var args = turn.ToolCall?["arguments"] as JsonObject;

                switch (tool)
                {
                    case "begin_combat" when args is not null:
                        await ShowBattleLeadInAsync(ReadString(args, "intro"), ReadString(args, "name"), ct);
                        result = await RunBattleFromArgsAsync(args, ct);
                        _postActionPending = true;
                        return result;
                    case "start_chance" when args is not null:
                        result = await RunChanceFromArgsAsync(args, ct);
                        continue;
                    case "end_adventure" when args is not null:
                        _adventureEnded = true;
                        _pendingOutcome = ReadString(args, "outcome") ?? "victory";
                        return ReadString(args, "summary") ?? "The adventure ends.";
                    case "relay_summary" when args is not null:
                        ApplyRewards(args);
                        if (args["encounterResolved"] is JsonValue resolved
                            && resolved.TryGetValue<bool>(out var resolvedValue)
                            && resolvedValue)
                        {
                            SaveGame.PendingBattle = null;
                        }
                        return ReadString(args, "summary") ?? result;
                    default:
                        return result;
                }
            }

            return result;
        }

        private async Task<string> RunBattleFromArgsAsync(JsonObject args, CancellationToken ct)
        {
            // Small models sometimes call begin_combat with no name. Fall back to
            // a real monster name so the battle page always has a face to show.
            var name = ReadString(args, "name");
            if (string.IsNullOrWhiteSpace(name))
            {
                var known = Interface.MonsterImageNames;
                name = known.Count > 0 ? known[Random.Shared.Next(known.Count)] : "Unknown Foe";
            }

            var type = ReadString(args, "type");
            if (string.IsNullOrWhiteSpace(type)) type = "humanoid";

            var image = ReadString(args, "image");
            if (string.IsNullOrWhiteSpace(image)) image = name;

            var enemy = new EnemySpec(name.Trim(), type.Trim(), image.Trim());
            var outcome = await RunBattleAsync(new BattleAction(enemy), ct);
            SaveGame.PendingBattle = null;
            return outcome.Summary;
        }

        /// <summary>
        /// Puts one line of explanation on the story page before a fight, so a
        /// battle never begins out of nowhere. The DM's own <c>intro</c> is
        /// preferred; when it gives none, the Battle Narrator is asked for a
        /// single sentence; when that fails, a plain line still names the foe.
        /// </summary>
        private async Task ShowBattleLeadInAsync(string? intro, string? enemyName, CancellationToken ct)
        {
            var foe = string.IsNullOrWhiteSpace(enemyName) ? "A lurking foe" : enemyName.Trim();
            var leadIn = NormalizeLeadIn(intro);

            if (string.IsNullOrWhiteSpace(leadIn))
            {
                await GameStateView.SetThinkingAsync(true);
                try
                {
                    var prompt = Phase("BATTLE INTRO", $"""
                        Player: {SaveGame.CharacterSheet.Name}
                        Enemy: {foe}

                        Scene:
                        {_lastScene}

                        A fight is about to begin. In one short sentence, show the
                        enemy appearing and how the player's last action led to it.
                        Do not describe rolls or the fight itself.
                        """);
                    var turn = await InvokeAgentAsync(
                        GetBattleNarrator(false),
                        _battleNarratorBase ??= await CreateBaseAsync(GetBattleNarrator(false)),
                        prompt,
                        appendToStory: false,
                        ct);
                    leadIn = NormalizeLeadIn(turn.Text);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch
                {
                    // A missing intro must never stop the fight from starting.
                    leadIn = string.Empty;
                }
                finally
                {
                    await GameStateView.SetThinkingAsync(false);
                }
            }

            if (string.IsNullOrWhiteSpace(leadIn))
                leadIn = $"{foe} blocks the way.";

            await GameStateView.AppendStoryAsync(leadIn + " ");
            SaveGame.Story.AddBeat(leadIn);
            SaveGame.StorySegments.Add(new StorySegment
            {
                Text = leadIn,
                Kind = "result",
                Turn = SaveGame.Turn,
                Book = SaveGame.CharacterSheet.Level + 1
            });
        }

        /// <summary>Cleans a lead-in and keeps it to a single short sentence.</summary>
        private static string NormalizeLeadIn(string? text)
        {
            var clean = StoryTextSanitizer.Clean(text);
            return string.IsNullOrWhiteSpace(clean)
                ? string.Empty
                : BattleNarration.Shorten(clean, maxWords: 40);
        }

        private async Task<string> RunChanceFromArgsAsync(JsonObject args, CancellationToken ct)
        {
            var type = Enum.TryParse<ChanceGameType>(ReadString(args, "gameType"), true, out var gameType)
                ? gameType
                : ChanceGameType.OutRollChallenger;
            var kind = Enum.TryParse<ChanceKind>(ReadString(args, "kind"), true, out var parsedKind)
                ? parsedKind
                : ChanceKind.Contest;
            var game = new ChanceGame(
                type,
                ReadInt(args, "target") ?? 3,
                ReadInt(args, "maxRolls") ?? 5,
                PlayerStat: ReadString(args, "stat") ?? "Luck",
                OpponentName: ReadString(args, "opponentName"),
                OpponentBonus: ReadInt(args, "opponentBonus") ?? 0,
                Kind: kind);
            var outcome = await RunChanceAsync(new ChanceAction(game), ct);
            return outcome.Summary;
        }

        private void ApplyRewards(JsonObject args)
        {
            if (args["grantedAbilities"] is JsonArray abilities)
            {
                foreach (var ability in abilities)
                {
                    var name = ability?.GetValue<string>();
                    if (!string.IsNullOrWhiteSpace(name)) SaveGame.CharacterSheet.AddAbility(name);
                }
            }

            if (args["grantedItems"] is JsonArray items)
            {
                foreach (var item in items)
                {
                    var name = item?.GetValue<string>();
                    if (!string.IsNullOrWhiteSpace(name) && !SaveGame.CharacterSheet.HasItem(name))
                        SaveGame.CharacterSheet.Inventory.Add(new InventoryItem(name, 0, false, null));
                }
            }

            if (args["gold"] is JsonValue gold && gold.TryGetValue<int>(out var amount))
                SaveGame.CharacterSheet.Gold += amount;
        }

        private int TargetTurns => GameLogic.TargetTurns;

        private string EndingGuidance(bool canEndWithTool = true)
        {
            var target = TargetTurns;
            var warning = Math.Max(1, target - GameLogic.EndingWarningTurns);
            var hardEnd = target + GameLogic.EndingGraceTurns;

            if (SaveGame.Turn >= hardEnd)
            {
                return canEndWithTool
                    ? $"[ENDING] Turn {SaveGame.Turn}/{target}. The story must reach its conclusion now. Call end_adventure."
                    : $"[ENDING] Turn {SaveGame.Turn}/{target}. Bring the story to its final conclusion now.";
            }

            if (SaveGame.Turn >= target)
                return $"[ENDING-WARNING] Turn {SaveGame.Turn}/{target}. The target has been reached. Wrap up the current arc and finish the story within {hardEnd - SaveGame.Turn} more turn(s).";

            if (SaveGame.Turn >= warning)
                return $"[ENDING-WARNING] Turn {SaveGame.Turn}/{target}. The story is nearing its conclusion. Begin steering toward a final outcome.";

            return $"Turn {SaveGame.Turn}/{target}.";
        }

        private StoryNarrativeGuard CreateSceneGuard()
        {
            var prior = new List<string?>();
            if (!string.IsNullOrWhiteSpace(SaveGame.Prologue))
                prior.Add(SaveGame.Prologue);
            prior.AddRange(SaveGame.StorySegments
                .Where(segment => segment.Kind == "scene")
                .TakeLast(8)
                .Select(segment => segment.Text));
            return StoryNarrativeGuard.ForScene(prior);
        }

        private string BuildScenePrompt()
        {
            var summary = SaveGame.Story.Summary.Count == 0
                ? "The adventure is about to begin."
                : string.Join("\n", SaveGame.Story.Summary.TakeLast(12));

            // The prologue is only needed for the first scene. Sending it again
            // every turn invites a small model to parrot it back onto the page.
            var hasScene = SaveGame.StorySegments.Any(segment => segment.Kind == "scene");
            var prologueBlock = hasScene || string.IsNullOrWhiteSpace(SaveGame.Prologue)
                ? string.Empty
                : $"""
                  Opening (already shown to the player; context only, never copy or paraphrase its sentences):
                  {SaveGame.Prologue}

                  """;

            return Phase("SCENE", $"""
                {prologueBlock}Story so far:
                {summary}

                Last result:
                {(string.IsNullOrWhiteSpace(_lastResult) ? "none" : _lastResult)}

                {EndingGuidance(false)}

                Write the next scene in 1-2 short paragraphs (about 70-100 words,
                never more than 120 words). Start where the last result left off and
                show what happens next because of the player's action; do not recap.
                End at a decision point, but do not write the player's choice or the
                scene that follows it.
                This is a fantasy story, not a coding or technical task: never write
                code, Python, pseudocode, error messages, or corrections.
                Start with new narration. Do not repeat the opening, the story so far,
                these instructions, or any heading/label. Plain prose only.
                Never write a choice menu, options, a question to the player, or labels
                such as Choice Point:, Choices:, A Decision:, Option 1:, or Background:.
                """);
        }

        private string BuildChoosePrompt(string scene)
        {
            var sheet = SaveGame.CharacterSheet;
            var summary = string.Join("\n", SaveGame.Story.Summary.TakeLast(8));
            return Phase("CHOOSE", $"""
                Scene:
                {scene}

                Character: {sheet.Name} the {CharacterHelper.ArchetypeName(sheet.Class)}
                Abilities: {string.Join(", ", sheet.Abilities)}
                Situational items: {SituationalItems()}
                Story so far:
                {summary}

                {EndingGuidance()}

                Present the player's choices with present_choices. Use one choice per line: id|label|actionType|detail.
                Give 2-4 distinct choices, preferably 3, that follow directly from the scene.
                Never present a single option, never only Continue, and never only a battle.
                Include at least one non-combat option. Action types: story, check, chance, battle, shop, end.
                On this turn call present_choices and nothing else: do not call begin_combat,
                start_chance, relay_summary, or end_adventure. A battle belongs in the choices,
                as one option among several.
                """);
        }

        private string BuildConsequencePrompt(ChoiceOption choice, string result)
        {
            return Phase("CONSEQUENCE", $"""
                Scene:
                {_lastScene}

                Player chose: {choice.Label}
                Result:
                {result}

                Turn context:
                {_turnContext}

                Story so far:
                {string.Join("\n", SaveGame.Story.Summary.TakeLast(8))}

                {EndingGuidance()}

                Decide the consequence. If a fight begins, call begin_combat and put
                a one-sentence intro on it that shows what appears and how the
                player's action led to the fight.
                If a dice contest begins, call start_chance.
                If the story continues, call relay_summary with a one-sentence summary.
                If the story ends, call end_adventure.
                """);
        }

        private string SituationalItems() => string.Join(", ",
            SaveGame.CharacterSheet.Inventory
                .Where(i => !i.Discard && i.Buffs is null)
                .Select(i => i.Name));

        private static string DescribeAction(ChoiceAction action) => action switch
        {
            CheckAction check => $"{check.Stat}|{check.Difficulty}",
            BattleAction battle => $"{battle.Enemy.Name}|{battle.Enemy.Type}|{battle.Enemy.Image}",
            ShopAction shop => $"{shop.Shop.Name}|{string.Join(";", shop.Shop.Items.Select(i => $"{i.Name}:{i.Cost}"))}",
            ChanceAction chance => $"{chance.Game.Type}|{chance.Game.Target}|{chance.Game.MaxRolls}|{chance.Game.PlayerStat}",
            EndAction end => end.Outcome,
            _ => string.Empty
        };

        private static string DescribeBattle(BattleResult result, EnemySheet enemy) => result switch
        {
            BattleResult.PlayerWins => $"{enemy.Name} is defeated.",
            BattleResult.EnemyWins => "The player is overcome.",
            _ => "The exchange continues."
        };

        private static int GetStatValue(CharacterSheet sheet, string stat) => stat.ToLowerInvariant() switch
        {
            "health" => sheet.Health,
            "skill" => sheet.Skill,
            "stamina" => sheet.Stamina,
            "luck" => sheet.Luck,
            _ => sheet.GetStat(stat)
        };

        private static string Phase(string phase, string body) => $"[PHASE:{phase}]\n{body}";

        private List<ChoiceOption> ReadChoiceOptions(JsonObject? call, string toolName)
        {
            if (call?["tool"]?.GetValue<string>() != toolName) return [];
            if (call["arguments"] is not JsonObject args) return [];

            var parsed = ChoiceOptionParser.ParseArguments(args);
            if (parsed.Rejected > 0)
                Trace?.Invoke($"Choice parse rejected {parsed.Rejected} option(s)");

            var options = parsed.Options
                .Where(option => option.ActionType != ActionType.End && !IsAbandonOption(option))
                .ToList();

            if (options.Count == 0)
            {
                var raw = args.ToJsonString();
                if (raw.Length > 400) raw = raw[..400] + "...";
                Trace?.Invoke($"present_choices returned no usable options: {raw}");
            }

            return options;
        }

        private static bool IsAbandonOption(ChoiceOption option)
        {
            var label = option.Label;
            return label.Contains("abandon", StringComparison.OrdinalIgnoreCase)
                || label.Contains("give up", StringComparison.OrdinalIgnoreCase)
                || label.Contains("quit the quest", StringComparison.OrdinalIgnoreCase);
        }

        private static List<string> ReadStringList(JsonNode? node)
        {
            if (node is not JsonArray array) return [];
            return [.. array.Select(item => item?.GetValue<string>() ?? string.Empty)];
        }

        private static string? ReadString(JsonObject args, string key)
        {
            if (args[key] is JsonValue value && value.TryGetValue<string>(out var result))
                return result;
            return null;
        }

        private static int? ReadInt(JsonObject args, string key)
        {
            if (args[key] is JsonValue value && value.TryGetValue<int>(out var result))
                return result;
            return null;
        }

        private async Task<AgentTurn> InvokeAgentAsync(IChatSession session, ChatSessionSnapshot? baseSnapshot, string prompt, bool appendToStory, CancellationToken ct, bool raw = false, StoryNarrativeGuard? guard = null)
        {
            var started = DateTime.UtcNow;
            Trace?.Invoke($"Agent turn start ({prompt.Length} chars)");
            if (baseSnapshot is not null)
            {
                session.LoadSnapshot(baseSnapshot);
                var warmupStarted = DateTime.UtcNow;
                await session.WarmupPrefillAsync();
                // A cache hit restores the warmed snapshot in milliseconds. A
                // cache miss re-prefills the whole system prompt, which on CPU is
                // tens of seconds — the difference between a usable test loop and
                // a 25-minute run.
                Trace?.Invoke($"Warmup prefill {DateTime.UtcNow - warmupStarted:g}");
            }

            var text = new StringBuilder();
            JsonObject? toolCall = null;
            var sanitizer = new StoryTextSanitizer();
            // The session-level TokensPerSecond/TimeToFirstToken properties are
            // only assigned by the StartChatAsync(response) wrapper. PIF consumes
            // GetResponseStreamAsync directly, so those stay null and the trace
            // prints blanks. The stats travel on each stream entry instead.
            float? tokensPerSecond = null;
            float? timeToFirstToken = null;
            var generatedTokens = 0;

            await foreach (var entry in session.GetResponseStreamAsync(prompt, null, ct))
            {
                if (entry.TokensPerSecond is { } entryRate) tokensPerSecond = entryRate;
                if (entry.TimeToFirstToken is { } entryTtft) timeToFirstToken = entryTtft;

                if (entry.Status == ChatStatus.Responding && entry.Token is { Length: > 0 } token)
                {
                    generatedTokens++;
                    // A choice retry may answer in JSON text, and the prose
                    // sanitizer can rewrite JSON into something unparsable. Raw
                    // mode is only used for that retry, never for story text.
                    if (raw)
                    {
                        text.Append(token);
                        continue;
                    }

                    var clean = sanitizer.Append(token);
                    if (clean.Length == 0) continue;

                    if (guard is not null)
                    {
                        var accepted = guard.Append(clean);
                        if (accepted.Length == 0) continue;
                        text.Append(accepted);
                        if (appendToStory) await GameStateView.AppendStoryAsync(accepted);
                        continue;
                    }

                    text.Append(clean);
                    if (appendToStory) await GameStateView.AppendStoryAsync(clean);
                }
                else if (entry.Status == ChatStatus.ToolCall)
                {
                    toolCall = entry.ToolCall;
                }
                else if (!string.IsNullOrWhiteSpace(entry.Error))
                {
                    throw new InvalidOperationException(entry.Error);
                }
            }

            if (!raw)
            {
                var tail = sanitizer.Flush();
                if (guard is not null)
                {
                    var acceptedTail = guard.Append(tail) + guard.Flush();
                    if (acceptedTail.Length > 0)
                    {
                        text.Append(acceptedTail);
                        if (appendToStory) await GameStateView.AppendStoryAsync(acceptedTail);
                    }
                }
                else if (tail.Length > 0)
                {
                    text.Append(tail);
                    if (appendToStory) await GameStateView.AppendStoryAsync(tail);
                }
            }

            AgentTurns++;
            if (toolCall is not null)
                AgentToolCalls++;

            var toolName = toolCall?["tool"]?.GetValue<string>() ?? "none";
            var elapsed = DateTime.UtcNow - started;
            Trace?.Invoke($"Agent turn done ({elapsed:g}, tool={toolName}, text={text.Length} chars)");
            // Context length is what makes decode slow on CPU: attention cost per
            // token grows with the prompt. Prefill token count shows the real
            // context the turn ran against.
            Trace?.Invoke(
                $"Turn stats: prefill {session.LastPrefillTokenCount} tok, " +
                $"{generatedTokens} generated in {elapsed.TotalSeconds:F1}s, " +
                $"{tokensPerSecond?.ToString("F1") ?? "?"} tok/s, " +
                $"ttft {timeToFirstToken?.ToString("F2") ?? "?"}s");
            return new AgentTurn(text.ToString().Trim(), toolCall);
        }

        /// <summary>
        /// Records what the Dungeon Master returned before repair rewrites it.
        /// Repair guarantees the player always sees a usable set, which means the
        /// post-repair metrics cannot tell a compliant model from one that always
        /// needs rescuing. Call this immediately after parsing the tool call.
        /// </summary>
        private void RecordRawChoiceSet(JsonObject? toolCall, List<ChoiceOption> options)
        {
            RawChoiceSets++;
            RawChoiceOptionCounts.Add(options.Count);
            if (toolCall is null) ChoiceSetsWithoutToolCall++;
            if (options.Count == 0) ChoiceSetsWithoutChoices++;
            Trace?.Invoke(
                $"Raw choice set: {(toolCall is null ? "no tool call" : "tool call")}, " +
                $"{options.Count} option(s)");
        }

        /// <summary>
        /// Asks the Dungeon Master for a choice set and, when it returns fewer
        /// than two usable options, retries once with a correction instruction.
        /// Some small instruct models understand the request and still answer in
        /// prose or call the wrong tool; the retry cost is only paid when the
        /// first attempt actually fails. Repair still guarantees a playable set
        /// when even the retry cannot produce one.
        /// </summary>
        private async Task<ChoiceReply> RequestChoicesAsync(
            IChatSession session,
            ChatSessionSnapshot baseSnapshot,
            string prompt,
            string defaultPrompt,
            CancellationToken ct)
        {
            var turn = await InvokeAgentAsync(session, baseSnapshot, prompt, appendToStory: false, ct);
            var options = ReadChoiceOptions(turn.ToolCall, "present_choices");
            RecordRawChoiceSet(turn.ToolCall, options);

            var promptText = turn.ToolCall?["arguments"] is JsonObject args
                ? ReadString(args, "prompt")
                : null;
            if (string.IsNullOrWhiteSpace(promptText)) promptText = defaultPrompt;

            if (options.Count >= 2)
                return new ChoiceReply(options, promptText);

            // One cheap retry, in the model's own terms. A model that called the
            // wrong tool is told which call to make; a model that answered in
            // prose is told the choice line shape. Both reuse the cached prefill.
            var wrongTool = turn.ToolCall?["tool"]?.GetValue<string>();
            var retryInstruction = string.IsNullOrWhiteSpace(wrongTool) || wrongTool == "present_choices"
                ? ChoiceRetryInstruction
                : WrongToolChoiceInstruction(wrongTool);

            PromptedChoiceRetries++;
            Trace?.Invoke(string.IsNullOrWhiteSpace(wrongTool) || wrongTool == "present_choices"
                ? $"Choice set had {options.Count} option(s); retrying with a targeted instruction"
                : $"Choice set used {wrongTool} instead of present_choices; retrying with a targeted instruction");
            var prompted = await TryRetryChoicesAsync(session, baseSnapshot, prompt, retryInstruction, ct);
            if (prompted is not null)
            {
                PromptedChoiceSuccesses++;
                Trace?.Invoke($"Prompted retry produced {prompted.Options.Count} option(s)");
                return new ChoiceReply(prompted.Options, PreferPrompt(prompted, promptText));
            }

            return new ChoiceReply(options, promptText);
        }

        /// <summary>
        /// Regenerates a choice set after the model returned fewer than two
        /// options. The retry is a plain prompt-level correction: it is parsed
        /// from either a tool call or, for a model that answers in JSON text,
        /// from the text itself. A cancelled retry degrades to the repair path
        /// and never breaks the turn.
        /// </summary>
        private async Task<ChoiceReply?> TryRetryChoicesAsync(
            IChatSession session,
            ChatSessionSnapshot baseSnapshot,
            string prompt,
            string retryInstruction,
            CancellationToken ct)
        {
            const string label = "Prompted retry";
            try
            {
                // The instruction cannot change the warmed system prompt, so the
                // retry still reuses the cached prefill.
                var retryPrompt = prompt + "\n\n" + retryInstruction;
                var turn = await InvokeAgentAsync(
                    session, baseSnapshot, retryPrompt, appendToStory: false, ct, raw: true);

                // A model that does call the tool on the retry is already done.
                var toolOptions = ReadChoiceOptions(turn.ToolCall, "present_choices");
                if (toolOptions.Count >= 2)
                {
                    var toolPrompt = turn.ToolCall?["arguments"] is JsonObject args
                        ? ReadString(args, "prompt")
                        : null;
                    return new ChoiceReply(toolOptions, toolPrompt ?? string.Empty);
                }

                var reply = ParseChoiceJson(turn.Text);
                if (reply is null || reply.Options.Count < 2)
                {
                    Trace?.Invoke(reply is null
                        ? $"{label} produced no parsable choice set: {Preview(turn.Text)}"
                        : $"{label} produced only {reply.Options.Count} option(s): {Preview(turn.Text)}");
                    return null;
                }
                return reply;
            }
            catch (Exception ex)
            {
                // A cancelled retry must degrade to the old repair path, never
                // break the turn.
                Trace?.Invoke($"{label} failed: {ex.GetType().Name}: {ex.Message}");
                return null;
            }
        }

        private static string PreferPrompt(ChoiceReply reply, string fallback)
            => string.IsNullOrWhiteSpace(reply.Prompt) ? fallback : reply.Prompt;

        /// <summary>
        /// Retry instruction for a tool-capable model that called the wrong tool
        /// on a choice turn. Naming the tool it actually used makes the
        /// correction concrete, which small models follow far better than a
        /// generic "reply with JSON" request.
        /// </summary>
        private static string WrongToolChoiceInstruction(string toolName)
        {
            // The name comes from the model's own output, so keep it to a plain
            // label before interpolating it into the instruction.
            var safe = new string([.. toolName.Where(c => !char.IsControl(c) && c != '"')]);
            if (safe.Length > 40) safe = safe[..40];
            if (string.IsNullOrWhiteSpace(safe)) safe = "another tool";

            return $"""

            You called {safe}. Do not resolve the action now.
            Call present_choices instead, with 2-4 distinct options, one per line:
            id|label|actionType|detail
            Include at least one non-combat option. Action types: story, check, chance, battle, shop.
            """;
        }

        private static string Preview(string text)
        {
            var flat = text.Trim().Replace('\r', ' ').Replace('\n', ' ');
            return flat.Length > 240 ? flat[..240] + "..." : flat;
        }


        private static ChoiceReply? ParseChoiceJson(string text)
        {
            var trimmed = text.Trim();
            var start = trimmed.IndexOf('{');
            var end = trimmed.LastIndexOf('}');
            if (start < 0 || end <= start) return null;

            JsonObject? args;
            try
            {
                args = JsonNode.Parse(trimmed[start..(end + 1)]) as JsonObject;
            }
            catch (System.Text.Json.JsonException)
            {
                return null;
            }
            if (args is null) return null;

            var parsed = ChoiceOptionParser.ParseArguments(args);
            var options = parsed.Options
                .Where(option => option.ActionType != ActionType.End && !IsAbandonOption(option))
                .ToList();
            if (options.Count == 0) return null;

            return new ChoiceReply(options, ReadString(args, "prompt") ?? string.Empty);
        }

        /// <summary>
        /// Builds the base snapshot that every turn restores from. A snapshot taken
        /// before the generator has prefilled carries no KV cache, and a turn that
        /// restores one re-prefills the entire system prompt from scratch — on CPU
        /// that is by far the largest part of a turn. Warm once here so the snapshot
        /// carries the cache, but skip the warm when the session already has one
        /// (the live app warms during model build).
        /// </summary>
        private async Task<ChatSessionSnapshot> CreateBaseAsync(IChatSession session)
        {
            session.InitializeChat();
            var snapshot = session.GetSnapshot();
            if (snapshot.KVCache is not null)
                return snapshot;

            await session.WarmupPrefillAsync();
            if (Trace is not null)
            {
                // The fixed system prompt is paid on every decode token, not
                // just at prefill: attention cost grows with context length.
                var baseTokens = session.Tokenizer
                    .Encode(session.GetFormattedPrompt(), addBos: false, addEos: false).Length;
                Trace($"Base prompt: {baseTokens} tokens");
            }
            return session.GetSnapshot();
        }

        /// <summary>Keep a model's configured limit but never exceed the agent's budget.</summary>
        private static int ClampMaxNewTokens(int configured, int limit)
            => configured <= 0 ? limit : Math.Min(configured, limit);

        private bool BuildCaches(bool debug, CancellationTokenSource cancellationToken, IProgress<float> progress, out string[] errors)
        {
            var totalP = 5f;
            var currentPWP = 0f;
            var currentSWP = 0f;
            var currentDMP = 0f;
            var currentBNP = 0f;
            var currentCP = 0f;
            float GetProgress() => (currentPWP + currentSWP + currentDMP + currentBNP + currentCP) / totalP;
            ChatSession<StandardGeneratorBuilder<KVCacherBuilder>, KVCacherBuilder>? PrologueWritter = null;
            IProgress<float>? PrologueWriterProgress = new Progress<float>((p) => { currentPWP = p; progress.Report(GetProgress()); });
            IProgress<float>? StoryArcWriterProgress = new Progress<float>((p) => { currentSWP = p; progress.Report(GetProgress()); });
            IProgress<float>? DungeonMasterProgress = new Progress<float>((p) => { currentDMP = p; progress.Report(GetProgress()); });
            IProgress<float>? BattleNarratorProgress = new Progress<float>((p) => { currentBNP = p; progress.Report(GetProgress()); });
            IProgress<float>? CompactorProgress = new Progress<float>((p) => { currentCP = p; progress.Report(GetProgress()); });
            var errorList = new List<string>();

            if (GameEngine.DesignMode)
            {
                SaveGame.Prologue = "Welcome to a world full of might and magic, swords and sorcery, dungeons and dragons";
                for (var i = 0; i < 10; i++)
                {
                    Thread.Sleep(100);
                    progress.Report(i / 9f);
                }
                errors = [.. errorList];
                return true;
            }
            // InitializeChat only reports up to 0.60, and GetSnapshot() only
            // carries a KV cache once the generator has prefilled tokens. Warm the
            // initial prompt into the KV cache (restoring from a loaded snapshot
            // when the prompt hash matches) BEFORE snapshotting, and drive the
            // slot to 1.0 so the aggregate progress bar actually reaches 100%.
            ChatSessionSnapshot WarmupAndSnapshot(
                IChatSession session,
                Action<float> setSlot)
            {
                if (!SkipWarmup)
                {
                    session.PrefillProgress = f =>
                    {
                        setSlot(0.6f + (float)f * 0.4f);
                        progress.Report(GetProgress());
                    };
                    try
                    {
                        Task.Run(session.WarmupPrefillAsync).GetAwaiter().GetResult();
                    }
                    finally
                    {
                        session.PrefillProgress = null;
                    }
                }
                setSlot(1f);
                progress.Report(GetProgress());
                return session.GetSnapshot();
            }

            bool BuildCompactor(out string error)
            {
                error = string.Empty;
                var options = GameEngine.AppSettings.CompactorModel;
                if (options == null || options.ModelPath == null || !GameEngine.Models.TryGetValue(Path.GetFileName(options.ModelPath).ToLower(), out var model))
                {
                    error = "Expected model not found!";
                    return false;
                }                
                Compactor = new ChatSession<StandardGeneratorBuilder<KVCacherBuilder>, KVCacherBuilder>(model.Transformer, model.Tokenizer, model.Meta, AgentBuilders.GetCompactor(options.Sampling, this, debug, OnCompactorEvent), null, null, CompactorProgress, null, null, model.Formatter, maxCacheLen: options.MaxTokens)
                {
                    MaxNewTokens = options.Generation.MaxNewTokens,
                    MaxTokens = options.MaxTokens,
                    MaxToolCallsPerTurn = options.MaxToolCallsPerTurn,
                    Temperature = options.Sampling.Temperature,
                    TopK = options.Sampling.TopK,
                    TopP = options.Sampling.TopP,
                    ToolCallRecovery = options.ToolCallRecovery,
                    StopTokenIds = options.Generation.StopTokenIds,
                    StopStrings = options.Generation.StopStrings,
                    RepetitionPenalty = options.Generation.RepetitionPenalty,
                    RepetitionWindow = options.Generation.RepetitionWindow
                };
                Compactor.InitializeChat(CompactorProgress);
                if (SaveGame.CompactorSnapshot != null) Compactor.LoadSnapshot(SaveGame.CompactorSnapshot);
                SaveGame.CompactorSnapshot = WarmupAndSnapshot(Compactor, v => currentCP = v);
                return true;
            }
            bool BuildStoryArcWriter(out string error)
            {
                error = string.Empty;
                var options = GameEngine.AppSettings.StoryArcWriterModel;
                if (options == null || options.ModelPath == null || !GameEngine.Models.TryGetValue(Path.GetFileName(options.ModelPath).ToLower(), out var model))
                {
                    error = "Expected model not found!";
                    return false;
                }

                StoryArcWriter = new ChatSession<StandardGeneratorBuilder<KVCacherBuilder>, KVCacherBuilder>(model.Transformer, model.Tokenizer, model.Meta, AgentBuilders.GetStoryArcWriter(options.Sampling, this, debug, OnStoryArcWriterEvent), null, null, StoryArcWriterProgress, null, null, model.Formatter, maxCacheLen: options.MaxTokens)
                {
                    // A scene is capped at ~120 words. 200 tokens leaves headroom
                    // for a clean sentence without allowing a four-page page.
                    MaxNewTokens = ClampMaxNewTokens(options.Generation.MaxNewTokens, 200),
                    MaxTokens = options.MaxTokens,
                    MaxToolCallsPerTurn = options.MaxToolCallsPerTurn,
                    Temperature = options.Sampling.Temperature,
                    TopK = options.Sampling.TopK,
                    TopP = options.Sampling.TopP,
                    ToolCallRecovery = options.ToolCallRecovery,
                    StopTokenIds = options.Generation.StopTokenIds,
                    StopStrings = options.Generation.StopStrings,
                    RepetitionPenalty = options.Generation.RepetitionPenalty,
                    RepetitionWindow = options.Generation.RepetitionWindow
                };
                StoryArcWriter.InitializeChat(StoryArcWriterProgress);
                if (SaveGame.StoryArcWriterSnapshot != null) StoryArcWriter.LoadSnapshot(SaveGame.StoryArcWriterSnapshot);
                SaveGame.StoryArcWriterSnapshot = WarmupAndSnapshot(StoryArcWriter, v => currentSWP = v);
                return true;
            }
            bool BuildPrologueWriter(out string error)
            {
                error = string.Empty;
                var options = GameEngine.AppSettings.StoryArcWriterModel;
                if (options == null || options.ModelPath == null || !GameEngine.Models.TryGetValue(Path.GetFileName(options.ModelPath).ToLower(), out var model))
                {
                    error = "Expected model not found!";
                    return false;
                }

                PrologueWritter = new ChatSession<StandardGeneratorBuilder<KVCacherBuilder>, KVCacherBuilder>(model.Transformer, model.Tokenizer, model.Meta, AgentBuilders.GetPrologueWriter(options.Sampling, this, debug, null), null, null, PrologueWriterProgress, null, null, model.Formatter, null, false, maxCacheLen: options.MaxTokens)
                {
                    // The prologue must fit two pages even if the model ignores
                    // the word budget in its instructions.
                    MaxNewTokens = ClampMaxNewTokens(options.Generation.MaxNewTokens, 160),
                    MaxTokens = options.MaxTokens,
                    MaxToolCallsPerTurn = options.MaxToolCallsPerTurn,
                    Temperature = options.Sampling.Temperature,
                    TopK = options.Sampling.TopK,
                    TopP = options.Sampling.TopP,
                    ToolCallRecovery = options.ToolCallRecovery,
                    StopTokenIds = options.Generation.StopTokenIds,
                    StopStrings = options.Generation.StopStrings,
                    RepetitionPenalty = options.Generation.RepetitionPenalty,
                    RepetitionWindow = options.Generation.RepetitionWindow
                };
                PrologueWritter.InitializeChat(PrologueWriterProgress);
                return true;
            }
            bool BuildDungeonMaster(out string error)
            {
                error = string.Empty;
                var options = GameEngine.AppSettings.DungeonMasterModel;
                if (options == null || options.ModelPath == null || !GameEngine.Models.TryGetValue(Path.GetFileName(options.ModelPath).ToLower(), out var model))
                {
                    error = "Expected model not found!";
                    return false;
                }

                var sampling = options.Sampling.Temperature > AgentOptions.MaxToolCallingTemperature
                    ? options.Sampling with { Temperature = AgentOptions.MaxToolCallingTemperature }
                    : options.Sampling;

                DungeonMaster = new ChatSession<StandardGeneratorBuilder<KVCacherBuilder>, KVCacherBuilder>(model.Transformer, model.Tokenizer, model.Meta, AgentBuilders.GetDungeonMaster(sampling, this, debug, OnDungeonMasterEvent), null, null, DungeonMasterProgress, null, null, model.Formatter, maxCacheLen: options.MaxTokens)
                {
                    MaxNewTokens = options.Generation.MaxNewTokens,
                    MaxTokens = options.MaxTokens,
                    MaxToolCallsPerTurn = options.MaxToolCallsPerTurn,
                    Temperature = sampling.Temperature,
                    TopK = sampling.TopK,
                    TopP = sampling.TopP,
                    ToolCallRecovery = options.ToolCallRecovery,
                    StopTokenIds = options.Generation.StopTokenIds,
                    StopStrings = options.Generation.StopStrings,
                    RepetitionPenalty = options.Generation.RepetitionPenalty,
                    RepetitionWindow = options.Generation.RepetitionWindow
                }; 
                DungeonMaster.InitializeChat(DungeonMasterProgress);
                if (SaveGame.DungeonMasterSnapshot != null) DungeonMaster.LoadSnapshot(SaveGame.DungeonMasterSnapshot);
                SaveGame.DungeonMasterSnapshot = WarmupAndSnapshot(DungeonMaster, v => currentDMP = v);
                return true;
            }
            bool BuildBattleNarrator(out string error)
            {
                error = string.Empty;
                var options = GameEngine.AppSettings.BattleNarratorModel;
                if (options == null || options.ModelPath == null || !GameEngine.Models.TryGetValue(Path.GetFileName(options.ModelPath).ToLower(), out var model))
                {
                    error = "Expected model not found!";
                    return false;
                }

                BattleNarrator = new ChatSession<StandardGeneratorBuilder<KVCacherBuilder>, KVCacherBuilder>(model.Transformer, model.Tokenizer, model.Meta, AgentBuilders.GetBattleNarrator(options.Sampling, this, debug, OnBattleNarratorEvent), null, null, BattleNarratorProgress, null, null, model.Formatter, maxCacheLen: options.MaxTokens)
                {
                    MaxNewTokens = ClampMaxNewTokens(options.Generation.MaxNewTokens, 64),
                    MaxTokens = options.MaxTokens,
                    MaxToolCallsPerTurn = options.MaxToolCallsPerTurn,
                    Temperature = options.Sampling.Temperature,
                    TopK = options.Sampling.TopK,
                    TopP = options.Sampling.TopP,
                    ToolCallRecovery = options.ToolCallRecovery,
                    StopTokenIds = options.Generation.StopTokenIds,
                    StopStrings = options.Generation.StopStrings,
                    RepetitionPenalty = options.Generation.RepetitionPenalty,
                    RepetitionWindow = options.Generation.RepetitionWindow
                };
                BattleNarrator.InitializeChat(BattleNarratorProgress);
                if (SaveGame.BattleNarratorSnapshot != null) BattleNarrator.LoadSnapshot(SaveGame.BattleNarratorSnapshot);
                SaveGame.BattleNarratorSnapshot = WarmupAndSnapshot(BattleNarrator, v => currentBNP = v);
                return true;
            }
            string e = string.Empty;
            Task<ChatMessage[]>? turn = null;
            if (string.IsNullOrWhiteSpace(SaveGame.Prologue))
            {
                Trace?.Invoke("Building prologue writer");
                if (!BuildPrologueWriter(out e) || PrologueWritter is null)
                {
                    if (!string.IsNullOrWhiteSpace(e)) errorList.Add(e);
                    errors = [.. errorList];
                    return false;
                }
                var prompt = AgentBuilders.GetPrologueFirstPrompt(this);
                Trace?.Invoke("Generating prologue");
                                turn = Task.Run(async () =>
                        {
                            // ONE turn (not StartChatAsync's infinite chat loop).
                            await foreach (var entry in PrologueWritter.GetResponseStreamAsync(prompt, null, cancellationToken.Token))
                            {
                                // entry.TokensPerSecond / TimeToFirstToken available here if you want them
                            }
                            return PrologueWritter.History.ToArray();
                        });

            }
            else
            {
                currentPWP = 1f;
                progress.Report(GetProgress());
            }

            Trace?.Invoke("Building agents");
            if (!BuildCompactor(out e)) errorList.Add(e);
            if (!BuildStoryArcWriter(out e)) errorList.Add(e);
            if (!BuildDungeonMaster(out e)) errorList.Add(e);
            if (!BuildBattleNarrator(out e)) errorList.Add(e);
            Trace?.Invoke("Agents built");

            if (turn is not null)
            {
                try
                {
                    var history = turn.GetAwaiter().GetResult();
                    if (history.Length > 0 && history[^1].Role == ChatRole.Agent && !string.IsNullOrWhiteSpace(history[^1].Content))
                    {
                        var rawPrologue = history[^1].Content;
                        var cleanedPrologue = StoryNarrativeGuard.CleanPrologue(rawPrologue);

                        // A small model occasionally answers with only a chat
                        // preamble ("Create a fictional world… Sure, I can…").
                        // Use a safe opening rather than failing the whole book.
                        if (string.IsNullOrWhiteSpace(cleanedPrologue))
                            cleanedPrologue = "The road ahead is uncertain, and the adventure begins.";

                        SaveGame.Prologue = cleanedPrologue;
                    }

                    if (string.IsNullOrWhiteSpace(SaveGame.Prologue))
                        errorList.Add("Prologue generation returned an empty/interrupted response.");
                }
                catch (Exception ex)
                {
                    errorList.Add($"Failed to create prologue: {ex.GetType().Name}: {ex.Message}");
                }

                currentPWP = 1f;
                progress.Report(GetProgress());
                Trace?.Invoke("Prologue ready");

                // Dispose synchronously ��� no fire-and-forget Task.Run racing the session.
                try
                {
                    PrologueWritter?.DisposeAsync().AsTask().GetAwaiter().GetResult();
                }
                catch { }
                PrologueWritter = null;
            }

            errors = [.. errorList];
            return errors.Length == 0;
        }



        private void OnBattleNarratorEvent(string obj)
        {
            throw new NotImplementedException();
        }

        private void OnDungeonMasterEvent(string obj)
        {
            throw new NotImplementedException();
        }

        private void OnCompactorEvent(string obj)
        {
            throw new NotImplementedException();
        }

        private void OnStoryArcWriterEvent(string obj)
        {
            //AI HELP PLEASE!
            throw new NotImplementedException();
        }

        public async ValueTask DisposeAsync()
        {
            await DisposeAgentsForNewBookAsync();
        }
    }
}