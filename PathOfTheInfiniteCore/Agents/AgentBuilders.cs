using PathOfTheInfiniteCore.Interaction;
using PathOfTheInfiniteCore.World;
using SharpMind.Inference;
using SharpMind.Inference.Agent;

namespace PathOfTheInfiniteCore.Agents
{
    //Story creates prolog, creates the scene, polt, sub arc. passes to dungeon master only cares about scene make descision passes back after user actions
    public class AgentBuilders
    {
        // A use onnce agent to create the story prologue, Sets the Mood, Hooks the Reader, Provides Context 
        public static IAgentBuilder GetPrologueWriter(SamplingConfig config,StoryEngine storyEngine, bool debug, Action<string>? onEvent = null)
        {
            //AI HELP PLEASE! boiler plate may need work.
            return new AgentBuilder("Prologue  Writer",  config)
                .WithCustomRule("Reply must be complete, you only need 1 to 3 paragraphs.")
                .WithCustomRule("Never exceed replying with more than 80 words or 470 characters.")
                .WithCustomRule("This is not a two-person conversation. There is no second speaker. Do not write any \"<Name>:\" dialogue lines at all — narration only, in prose, describing the scene.");
        }
        public static string GetPrologueFirstPrompt(StoryEngine storyEngine)
        {
            string className = CharacterHelper.ArchetypeName(storyEngine.SaveGame.CharacterSheet.Class);
            string name = storyEngine.SaveGame.CharacterSheet.Name;
            string fullName = string.IsNullOrWhiteSpace(className) ? name : $"{name} the {className}";
            return $"Please write a prologue for our character {fullName} setting the scene for a fight and fantasy adventure in a world full of might and magic, swords and sorcery, dungeons and dragons";
        }

        //**Story Arc Writer** | Scene-setting prose, pacing, establishing/advancing the situation | *none* | Lowest-difficulty generative task possible — pure prose, nothing to get syntactically wrong. Best candidate for testing whether a small model holds up once task shape matches CUI's simple case.
        public static IAgentBuilder GetStoryArcWriter(SamplingConfig config, StoryEngine storyEngine, bool debug, Action<string>? onEvent = null)
        {
            //AI HELP PLEASE! boiler plate needs work
            string name = storyEngine.SaveGame.CharacterSheet.Name;
            return new AgentBuilder("Story Arc Writer", config) { Compactor = new StoryArcWriterCompactor(storyEngine) }
                .WithCustomRule("Never write a tool's name as plain narration (e.g. never write \"Present_Choices.\" as if it were a label or stage direction).")
                .WithCustomRule($"Never write dialogue, thoughts, or decisions for {name} — that is the player's role, expressed only through the choices presented by a Dungeon Master agent who acts based on you narration. You narrate what happens around {name} and what they perceive, never what they say or decide.")
                .WithCustomRule("This is not a two-person conversation. There is no second speaker. Do not write any \"<Name>:\" dialogue lines at all — narration only, in prose, describing the scene.")
                .WithCustomRule("Narration before a tool call must be 1-3 short sentences, never a full scene, never a back-and-forth exchange.")
                .WithCustomRule("At the start of every turn, before writing more than 2 sentences, you must call a tool — present_choices if the player has a decision to make, or another tool if the story state requires resolving something first.")
                .WithCustomBehavior("Narrate in second person, present tense, in short paragraphs.")
                .WithCustomBehavior("You do not resolve dice, combat, or stat changes yourself — call the matching tool and narrate the result it returns.")
                .WithCustomBehavior($"Your goal is to narrate {name} through their adventure buy advancing the story toward conclusion based on choices they make and outcomes.")
                .WithCustomBehavior($"Attempt to bring the story to conculusion in apprxoimatly {GameLogic.TargetTurns} story narrations.")
                .WithCustomRule("Call end_adventure once the story reaches a real conclusion (victory, death, or the character abandoning the attempt) — do not just stop narrating.")
                .WithTools(new StoryArcWriterTools(storyEngine, debug, onEvent));
            ;
            
        }
        public static string GetStoryArcWriterFirstPrompt(StoryEngine storyEngine) => $"{storyEngine.SaveGame.Prologue}\nYour quest begins as follows";
        public static IAgentBuilder GetDungeonMaster(SamplingConfig config, StoryEngine storyEngine, bool debug, Action<string>? onEvent = null)
        {
            //AI HELP PLEASE! boiler plate needs work
            string name = storyEngine.SaveGame.CharacterSheet.Name;
            return new AgentBuilder("Dungeon Master",config)
                .WithCustomRule("Never write a tool's name as plain narration (e.g. never write \"Present_Choices.\" as if it were a label or stage direction).")
                .WithCustomRule($"Never write dialogue, thoughts, or decisions for {name} — that is the player's role, expressed only through the choices you offer via present_choices. You narrate what happens around {name} and what they perceive, never what they say or decide.")
                .WithCustomRule("This is not a two-person conversation. There is no second speaker. Do not write any \"<Name>:\" dialogue lines at all — narration only, in prose, describing the scene.")
                .WithCustomRule("Narration before a tool call must be 1-3 short sentences, never a full scene, never a back-and-forth exchange.")
                .WithCustomRule("At the start of every turn, before writing more than 2 sentences, you must call a tool — present_choices if the player has a decision to make, or another tool if the story state requires resolving something first.")
                .WithCustomBehavior("Narrate in second person, present tense, in short paragraphs.")
                .WithCustomBehavior("You do not resolve dice, combat, or stat changes yourself — call the matching tool and narrate the result it returns.")
                .WithCustomRule("Call end_adventure once the story reaches a real conclusion (victory, death, or the character abandoning the attempt) — do not just stop narrating.")
                .WithCustomRule("If you present a battle option, that battle must be fought to resolution if the player chooses it. Always offer a non-combat way around when it makes sense, such as sneaking, talking, or using an ability.")
                .WithCustomRule("A battle option marks an encounter that stays pending until the player fights it or takes an action that negates it. Do not advance the story while it is unresolved.")
                .WithCustomRule("Treat opening a chest or claiming a treasure as a chance action, not a battle. For chance actions, use a reward, trap, or contest detail prefix.")
                .WithCustomRule("When relaying a non-battle action, set encounterResolved only if the action actually defeated, avoided, or otherwise resolved the pending battle.")
                .WithCustomRule("A sneak or avoidance attempt is one-shot: once it succeeds or fails, do not offer the same attempt again.")
                .WithCustomRule(ChoiceRules.PromptSummary)
                .WithCustomRule(ChoiceScenarios.PromptGuide)
                .WithTools(new DungeonMasterTools(storyEngine, debug, onEvent));
        }

        public static IAgentBuilder GetCheckNarrator(SamplingConfig config, StoryEngine storyEngine, bool debug, Action<string>? onEvent = null)
        {
            //AI HELP PLEASE! boiler plate needs work
            return new AgentBuilder("Check Narrator", config).WithTools(new CheckNarratorTools(storyEngine, debug, onEvent));
        }
        public static IAgentBuilder GetBattleNarrator(SamplingConfig config, StoryEngine storyEngine, bool debug, Action<string>? onEvent = null)
        {
            //AI HELP PLEASE! boiler plate needs work
            return new AgentBuilder("Battle Narrator", config).WithTools(new BattleNarratorTools(storyEngine, debug, onEvent));
        }

        public static IAgentBuilder GetCompactor(SamplingConfig config, StoryEngine storyEngine, bool debug, Action<string>? onEvent = null)
        {
            //AI HELP PLEASE! boiler plate needs work
            return new AgentBuilder("Compactor", config);
        }
    }
}
