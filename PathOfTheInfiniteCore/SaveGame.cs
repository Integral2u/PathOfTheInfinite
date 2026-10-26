using PathOfTheInfiniteCore.Interaction;
using PathOfTheInfiniteCore.World;
using SharpMind.Inference.Chat;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PathOfTheInfiniteCore
{
    public class SaveGame
    {
        //AI HELP PLEASE! need a way of storing current state.  Is in a battle or making a choice etc
        public InteractionState CurrentState { get; set; } = InteractionState.PROLOGUE;
        public BattleState? BattleState { get; set; } //Container for the active battle state data
        public ChanceState? ChanceState { get; set; } //Container for the active chance state data
        public ChoiceState? ChoiceState { get; set; } //Container for the active choice state, list of next state(s) with state data
        public BattleAction? PendingBattle { get; set; } //A battle option that must be fought or negated before the story can advance
        public ShopState? ShopState { get; set; } //Container for the active chance state data
        public const string AutoSaveFile = "AutoSave.game";
        public string? SaveFile { get; set; }
        public bool SuppressSaving { get; set; }
        public string SaveName => Path.GetFileNameWithoutExtension(string.IsNullOrWhiteSpace(SaveFile) ? AutoSaveFile : SaveFile);
        public required CharacterSheet CharacterSheet { get; set; }
        public StoryState Story { get; set; } = new();
        public List<BattleRecord> Battles { get; set; } = [];
        public List<StorySegment> StorySegments { get; set; } = [];
        public List<BookRecord> Books { get; set; } = [];
        public HashSet<string> UsedOneShotChoices { get; set; } = [];
        public CharacterSnapshot? BookStart { get; set; }
        public string LastOutcome { get; set; } = string.Empty;
        public bool BonusStatRollAvailable { get; set; }
        public bool BonusAbilityAvailable { get; set; }
        public string Prologue { get; set; } = string.Empty;
        public ChatSessionSnapshot? StoryArcWriterSnapshot { get; set; }
        public ChatSessionSnapshot? DungeonMasterSnapshot { get; set; }
        public ChatSessionSnapshot? CheckNarratorSnapshot { get; set; }
        public ChatSessionSnapshot? BattleNarratorSnapshot { get; set; }
        [JsonIgnore]
        public ChatSessionSnapshot? CompactorSnapshot { get; set; }
        public int Seed { get; set; }
        public int Turn { get; set; } = 0;

        public bool Save(out string? error) => Save(string.IsNullOrWhiteSpace(SaveFile) ? AutoSaveFile : SaveFile, out error);
        private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };
        public bool Save(string fileName, out string? error)
        {
            error = null;
            if (SuppressSaving)
                return true;

            try
            {
                AppPaths.EnsureCreated();
                var path = Path.Combine(AppPaths.SaveFolderPath, fileName);
                var json = JsonSerializer.Serialize(this, SerializerOptions);
                File.WriteAllText(path, json);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
        public static SaveGame? Load(string fileName)
        {
            try
            {
                var path = Path.Combine(AppPaths.SaveFolderPath, fileName);
                if (!File.Exists(path)) return null;
                var json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<SaveGame>(json);
            }
            catch
            {
                // A corrupt or unreadable settings file shouldn't prevent the app
                // from starting — fall back to defaults rather than crash on launch.
                return null;
            }
        }
    }
}
