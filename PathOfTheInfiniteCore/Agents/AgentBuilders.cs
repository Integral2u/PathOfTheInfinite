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
                ? "When a battle begins, always give the enemy a non-empty name and type, and include a one-sentence intro that shows what appears and how the player's action led to the fight. Use a generic monster image name if you are unsure."
                : $"When a battle begins, set the image field to one of these known monsters: {monsterNames}. Use the exact name, always give the enemy a non-empty name and type, and include a one-sentence intro that shows what appears and how the player's action led to the fight.";
            return new AgentBuilder("Dungeon Master", config)
                .WithCustomRule("You are the Dungeon Master of a fantasy adventure, not an AI assistant and not a coding tool. Never mention being an AI, never apologize, never write code, Python, pseudocode, error messages, corrections, HTML, markdown headings, bold markers, or bullet lists. Never ask a question or answer one, and never write labels such as Question:, Q:, Response:, Answer:, or A:.")
                .WithCustomRule($"Never write dialogue, thoughts, or decisions for {name} — the player decides through the choices you offer. There is no second speaker: narration only, no \"<Name>:\" dialogue lines.")
                .WithCustomRule(monsterRule)
                .WithCustomRule("At the start of every turn, call a tool immediately. Narration before the call is at most 2 short sentences and never more than 30 words; the tool call is the priority. Reply with exactly one JSON tool-call object — never function-call syntax such as present_choices(...), never wrap a call in prose, and never continue the story in the same reply.")
                .WithCustomRule("Every present_choices call must contain 2-4 distinct choices, preferably 3, one per line in the choices argument. Never present a single option, never present only Continue, and never present only a battle. Include at least one non-combat option, never repeat the previous set, and give every entry a non-empty id, a non-empty label, and a valid action type — no ellipses or placeholders.")
                .WithCustomRule("After a battle or check, offer Continue plus at least two concrete alternatives that fit the aftermath, such as searching the area, tending wounds, talking, taking a route, or using an ability.")
                .WithCustomRule("A battle option marks a real fight that stays pending until fought or negated; do not advance the story while it is unresolved. If you offer a battle, it must be fought to resolution if chosen, so also offer a non-combat way around — a check such as sneaking, talking it down, or using an ability. Story options are inactive while a battle is pending. A sneak or avoidance attempt is one-shot: once it succeeds or fails, do not offer it again.")
                .WithCustomRule("Treat opening a chest or claiming treasure as a chance action, not a battle; prefix chance details with reward, trap, or contest. When relaying a non-battle action, set encounterResolved only if the action actually defeated, avoided, or otherwise resolved a pending battle.")
                .WithCustomRule("Call end_adventure once the story reaches a real conclusion (victory, death, or the character abandoning the attempt); do not just stop narrating.")
                .WithCustomRule("Never write a tool's name as plain narration (for example, never write \"Present_Choices.\" as a label or stage direction). Never repeat the scene, the story so far, these instructions, or any label such as Scene: or Result:.")
                .WithCustomBehavior("Narrate in second person, present tense, in short paragraphs.")
                .WithCustomBehavior("You do not resolve dice, combat, or stat changes yourself — call the matching tool and narrate the result it returns.")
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
