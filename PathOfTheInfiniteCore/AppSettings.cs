using System.Text.Json;
using System.Text.Json.Serialization;

namespace PathOfTheInfiniteCore
{
    public class AppSettings
    {
        public float MusicVolume { get; set; } = 0.5f;
        public float EffectsVolume { get; set; } = 0.5f;
        /// <summary>Where the Model Browser starts looking by default.</summary>
        public string? DefaultModelFolder { get; set; }
        public AgentOptions? StoryArcWriterModel { get; set; }
        public AgentOptions? DungeonMasterModel { get; set; }
        public AgentOptions? BattleNarratorModel { get; set; }
        public AgentOptions? CompactorModel { get; set; }
        public AgentOptions? GetAgentOptions(AgentTypes agentType) => agentType switch
        {
            AgentTypes.StoryArcWriter => StoryArcWriterModel,
            AgentTypes.DungeonMaster => DungeonMasterModel,
            AgentTypes.BattleNarrator => BattleNarratorModel,
            AgentTypes.Compactor => CompactorModel,
            _ => throw new ArgumentException(null, nameof(agentType)),
        };
        public void SetAgentOptions(AgentTypes agentType, AgentOptions agentOptions)
        {
            switch (agentType)
            {
                case AgentTypes.StoryArcWriter:
                    StoryArcWriterModel = agentOptions;
                    break;
                case AgentTypes.DungeonMaster:
                    DungeonMasterModel = agentOptions;
                    break;
                case AgentTypes.BattleNarrator:
                    BattleNarratorModel = agentOptions;
                    break;
                case AgentTypes.Compactor:
                    CompactorModel = agentOptions;
                    break;
                default: throw new ArgumentException(null, nameof(agentType));
            }
        }

        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            WriteIndented = true,
            // Write enum names ("Lenient", "Loose") so the settings file is
            // editable by hand. Reading still accepts the old numeric values.
            Converters = { new JsonStringEnumConverter() }
        };

        public static AppSettings Load()
        {
            static AppSettings UnResolvedLoad()
            {
                try
                {
                    AppPaths.EnsureCreated();
                    var path = AppPaths.SettingsFilePath;
                    if (!File.Exists(path)) return new AppSettings();
                    var json = File.ReadAllText(path);
                    return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
                }
                catch
                {
                    // A corrupt or unreadable settings file shouldn't prevent the app
                    // from starting — fall back to defaults rather than crash on launch.
                    return new AppSettings();
                }
            }
            var settings = UnResolvedLoad();
            if (!Directory.Exists(settings.DefaultModelFolder)) settings.DefaultModelFolder = AppPaths.Models;
            var defaultModel = File.Exists(Path.Combine(settings.DefaultModelFolder, GameEngine.DefaultModelName)) ? Path.Combine(settings.DefaultModelFolder, GameEngine.DefaultModelName) : null;
            foreach (var agentType in Enum.GetValues<AgentTypes>())
            {
                var agent = settings.GetAgentOptions(agentType);
                if (agent is null)
                {
                    settings.SetAgentOptions(agentType, AgentOptions.GetDefaultFor(agentType, defaultModel));
                }
                else
                {
                    agent.ModelPath = File.Exists(agent.ModelPath) ? agent.ModelPath : defaultModel; //Set it if it was null or missing
                }
            }
            return settings;
        }

        public bool Save(out string? error)
        {
            error = null;
            try
            {
                AppPaths.EnsureCreated();
                var path = AppPaths.SettingsFilePath;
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
    }
}
