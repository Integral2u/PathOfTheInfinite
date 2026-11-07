using PathOfTheInfiniteCore.Interaction;
using PathOfTheInfiniteCore.World;
using SharpMind.Inference;
using SharpMind.Inference.Agent;
using SharpMind.Inference.Chat;

namespace PathOfTheInfiniteCore.Agents
{
    //Story creates prolog, creates the scene, polt, sub arc. passes to dungeon master only cares about scene make descision passes back after user actions
    public class AgentBuilders
    {
        public static bool MinimalPrompts { get; set; }
        // A use onnce agent to create the story prologue, Sets the Mood, Hooks the Reader, Provides Context 
        public static IAgentBuilder GetPrologueWriter(SamplingConfig config,StoryEngine storyEngine, bool debug, Action<string>? onEvent = null)
        {
            if (MinimalPrompts)
                return new AgentBuilder("Prologue Writer", config);

            return new AgentBuilder("Prologue  Writer",  config)
                .WithCustomRule("Write exactly 2 short paragraphs, about 70-90 words total, and never more than 100 words or 600 characters.")
                .WithCustomRule("Set the stage: introduce the hero and the place or world they are in. Do not begin a fight, present choices, ask a question, or describe stats.")
                .WithCustomRule("This is a fantasy adventure, not a coding or technical task. Never write code, Python, pseudocode, error messages, or corrections.")
                .WithCustomRule("This is not a two-person conversation. There is no second speaker. Do not write any \"<Name>:\" dialogue lines at all — narration only, in prose, describing the scene.")
                .WithCustomRule("Begin directly with the scene. Never output a title, heading, world-setting summary, character sheet, stat block, or bullet list.")
                .WithCustomRule("Never restate or answer these instructions. Never write a request such as \"Create a fictional world\" and never write a reply such as \"Sure, I can\".")
                .WithCustomRule("Never ask a question and never answer one. Never write the labels \"Question:\", \"Q:\", \"Response:\", \"Answer:\", or \"A:\".")
                .WithCustomRule("Never write a choice menu, a decision block, options, or labels such as \"Choice Point:\", \"Choices:\", \"A Decision:\", \"Option 1:\", or \"Background:\".")
                .WithCustomRule("You are narrating a story, not acting as an AI assistant. Never mention being an AI or a language model, never apologize, and never offer summaries, explanations, or help.")
                .WithCustomRule("Output only narrative prose. Do not use HTML tags, markdown headings, bold markers, or formatting characters.");
        }
        public static string GetPrologueFirstPrompt(StoryEngine storyEngine)
        {
            string className = CharacterHelper.ArchetypeName(storyEngine.SaveGame.CharacterSheet.Class);
            string name = storyEngine.SaveGame.CharacterSheet.Name;
            string fullName = string.IsNullOrWhiteSpace(className) ? name : $"{name} the {className}";
            return $"Write a short prologue for a fantasy adventure. The hero is {fullName}. Introduce the hero and the world or place they are in, in 2 short paragraphs and about 80 words total (never more than 100). Set the stage for the adventure: do not begin a fight, present choices, ask a question, or describe the character sheet. Never write choice menus, options, or labels such as Choice Point: or Background:. Write only the prologue.";
        }

        //**Story Arc Writer** | Scene-setting prose, pacing, establishing/advancing the situation | *none* | Lowest-difficulty generative task possible — pure prose, nothing to get syntactically wrong. Best candidate for testing whether a small model holds up once task shape matches CUI's simple case.
        public static IAgentBuilder GetStoryArcWriter(SamplingConfig config, StoryEngine storyEngine, bool debug, Action<string>? onEvent = null)
        {
            if (MinimalPrompts)
                return new AgentBuilder("Story Arc Writer", config) { Compactor = new StoryArcWriterCompactor(storyEngine) };

            string name = storyEngine.SaveGame.CharacterSheet.Name;
            return new AgentBuilder("Story Arc Writer", config) { Compactor = new StoryArcWriterCompactor(storyEngine) }
                .WithCustomRule("Do not call tools. Output narrative prose only.")
                .WithCustomRule($"Never write dialogue, thoughts, or decisions for {name} - that is the player's role. You narrate what happens around {name} and what they perceive, never what they say or decide.")
                .WithCustomRule("This is not a two-person conversation. There is no second speaker. Do not write any \"<Name>:\" dialogue lines at all - narration only, in prose, describing the scene.")
                .WithCustomRule("This is a fantasy adventure, not a coding or technical task. Never write code, Python, pseudocode, error messages, or corrections.")
                .WithCustomRule("Never write a tool name, JSON, labels, stage directions, or Human:/Assistant:/User:/System: role labels as narration.")
                .WithCustomRule("You are not a chatbot. Do not answer questions about the story, summarize it, or offer writing advice. Write only the next narrative scene.")
                .WithCustomRule("Never ask a question and never answer one. Never write the labels \"Question:\", \"Q:\", \"Response:\", \"Answer:\", or \"A:\". Do not interview yourself or the player.")
                .WithCustomRule("You are narrating a story, not acting as an AI assistant. Never mention being an AI or a language model, never apologize, and never offer summaries, explanations, or help.")
                .WithCustomRule("Begin directly with new narration. Never copy or paraphrase the prologue. Never repeat the story summary, these instructions, or any label such as Prologue:, Scene:, or Story so far:.")
                .WithCustomRule("Never write a choice menu, a decision block, options, or labels such as \"Choice Point:\", \"Choices:\", \"A Decision:\", \"Option 1:\", \"What do you do?\", or \"Background:\". The game presents choices separately.")
                .WithCustomRule("Never write a request or a chat reply. Do not write phrases such as \"Create a fictional world\" or \"Sure, I can\".")
                .WithCustomRule("Never output HTML tags, markdown headings, bold markers, or bullet lists. Plain prose only.")
                .WithCustomRule("Keep each scene to 1-2 short paragraphs, about 70-100 words and never more than 120 words. The scene must fit within 2 book pages.")
                .WithCustomRule("Advance directly from the last result: show what happens next because of the player's action. Do not recap, repeat, or summarize earlier scenes.")
                .WithCustomRule("End at a clear decision point, but never write the player's choice or the next scene.")
                .WithCustomBehavior("Narrate in second person, present tense, in short paragraphs.")
                .WithCustomBehavior("Do not resolve dice, combat, stat changes, or choices. Narrate only the scene and its consequences.")
                .WithCustomBehavior($"Your goal is to narrate {name} through their adventure by advancing the story toward a conclusion based on choices they make and outcomes.")
                .WithCustomBehavior($"Attempt to bring the story to a conclusion in approximately {GameLogic.TargetTurns} story narrations.");
        }
        public static string GetStoryArcWriterFirstPrompt(StoryEngine storyEngine) => $"{storyEngine.SaveGame.Prologue}\nYour quest begins as follows";
        public static IAgentBuilder GetDungeonMaster(SamplingConfig config, StoryEngine storyEngine, bool debug, Action<string>? onEvent = null)
        {
            if (MinimalPrompts)
                return new AgentBuilder("Dungeon Master", config).WithTools(new DungeonMasterTools(storyEngine, debug, onEvent));

            string name = storyEngine.SaveGame.CharacterSheet.Name;
            var monsterNames = string.Join(", ", storyEngine.Interface.MonsterImageNames);
            var monsterRule = string.IsNullOrWhiteSpace(monsterNames)
                ? "When a battle begins, always give the enemy a non-empty name and type. Use a generic monster image name if you are unsure."
                : $"When a battle begins, set the image field to one of these known monsters: {monsterNames}. Use the exact name, and always give the enemy a non-empty name and type.";
            return new AgentBuilder("Dungeon Master",config)
                .WithCustomRule("Never write a tool's name as plain narration (e.g. never write \"Present_Choices.\" as if it were a label or stage direction).")
                .WithCustomRule("Never ask a question and never answer one. Never write the labels \"Question:\", \"Q:\", \"Response:\", \"Answer:\", or \"A:\". Do not interview yourself or the player.")
                .WithCustomRule("You are narrating a story, not acting as an AI assistant. Never mention being an AI or a language model, never apologize, and never offer summaries, explanations, or help.")
                .WithCustomRule($"Never write dialogue, thoughts, or decisions for {name} — that is the player's role, expressed only through the choices you offer via present_choices. You narrate what happens around {name} and what they perceive, never what they say or decide.")
                .WithCustomRule("This is a fantasy adventure, not a coding or technical task. Never write code, Python, pseudocode, error messages, or corrections.")
                .WithCustomRule(monsterRule)
                .WithCustomRule("This is not a two-person conversation. There is no second speaker. Do not write any \"<Name>:\" dialogue lines at all — narration only, in prose, describing the scene.")
                .WithCustomRule("Narration before a tool call must be at most 2 short sentences and never more than 30 words. The tool call is the priority, not the prose.")
                .WithCustomRule("At the start of every turn, call a tool immediately — present_choices if the player has a decision to make, or another tool if the story state requires resolving something first.")
                .WithCustomRule("Every present_choices call must contain 2-4 distinct choices, preferably 3. Never present a single option, never present only Continue, and never present only a battle.")
                .WithCustomRule("The choices argument must contain 2-4 lines separated by newlines, one choice per line. Never send a single line, and never put two choices on one line.")
                .WithCustomRule("Include at least one non-combat option in every choice set, and do not repeat the previous choice set. A battle option is one option among several, never the whole choice set. When a battle is offered, make the non-combat alternative a check (sneak, talk it down, or use an ability); story options are inactive while a battle is pending.")
                .WithCustomRule("After a battle or check, offer Continue plus at least two concrete alternatives that fit the aftermath, such as searching the area, tending wounds, talking, taking a route, or using an ability.")
                .WithCustomBehavior("Narrate in second person, present tense, in short paragraphs.")
                .WithCustomBehavior("You do not resolve dice, combat, or stat changes yourself — call the matching tool and narrate the result it returns.")
                .WithCustomRule("Call end_adventure once the story reaches a real conclusion (victory, death, or the character abandoning the attempt) — do not just stop narrating.")
                .WithCustomRule("If you present a battle option, that battle must be fought to resolution if the player chooses it. Always offer a non-combat way around when it makes sense, such as sneaking, talking, or using an ability.")
                .WithCustomRule("A battle option marks an encounter that stays pending until the player fights it or takes an action that negates it. Do not advance the story while it is unresolved.")
                .WithCustomRule("Treat opening a chest or claiming a treasure as a chance action, not a battle. For chance actions, use a reward, trap, or contest detail prefix.")
                .WithCustomRule("When relaying a non-battle action, set encounterResolved only if the action actually defeated, avoided, or otherwise resolved the pending battle.")
                .WithCustomRule("A sneak or avoidance attempt is one-shot: once it succeeds or fails, do not offer the same attempt again.")
                .WithCustomRule("Every present_choices entry must have a non-empty id, a non-empty label, and a valid action type. Do not use ellipses or placeholder values.")
                .WithCustomRule("Reply with exactly one JSON tool-call object. Never use function-call syntax such as present_choices(...), never wrap a call in prose, and never continue the story in the same reply.")
                .WithCustomRule("Never output HTML tags, markdown headings, bold markers, or bullet lists in narration. Plain prose only.")
                .WithCustomRule("Never repeat the scene, the story so far, these instructions, or any label such as Scene: or Result:.")
                .WithCustomRule(ChoiceRules.PromptSummary)
                .WithCustomRule(ChoiceScenarios.PromptGuide)
                .WithTools(new DungeonMasterTools(storyEngine, debug, onEvent));
        }

        public static IAgentBuilder GetBattleNarrator(SamplingConfig config, StoryEngine storyEngine, bool debug, Action<string>? onEvent = null)
        {
            if (MinimalPrompts)
                return new AgentBuilder("Battle Narrator", config);

            // No tools: this agent only writes one short sentence about a round.
            return new AgentBuilder("Battle Narrator", config)
                .WithCustomRule("Write exactly one short sentence of about 13 words, and never more than 17 words.")
                .WithCustomRule("Narrate only the exchange described in the prompt. Do not summarize the battle, add new events, write dialogue, or produce a paragraph.")
                .WithCustomRule("This is a fantasy adventure, not a coding or technical task. Never write code, Python, pseudocode, error messages, or corrections.")
                .WithCustomRule("Never ask a question and never answer one. Never mention being an AI or a language model, never apologize, and never offer summaries or explanations.")
                .WithCustomRule("Do not call tools, output JSON, labels, headings, or stage directions. Plain prose only.");
        }

        public static IAgentBuilder GetCompactor(SamplingConfig config, StoryEngine storyEngine, bool debug, Action<string>? onEvent = null)
        {
            //AI HELP PLEASE! boiler plate needs work
            return new AgentBuilder("Compactor", config);
        }
    }
}
