using SharpMind.Core;
using System;
using System.Collections.Generic;
using System.Text;

namespace PathOfTheInfiniteCore.Agents
{
    /// <summary>
    /// StoryEngine's tools, exposed via [ToolDesc] reflection so a real ChatSession's
    /// AgentBuilder can register them with <c>WithTools(new StoryTools(...))</c> — no
    /// hand-written JSON schema needed; AgentBuilder derives it from these signatures
    /// the same way any other CUI tool class does.
    ///
    /// Every method here does the FULL job synchronously and returns a plain string
    /// result for the model to read
    /// 
    /// Parameter types are deliberately flat (string/int/List&lt;string&gt;) rather
    /// than nested DTOs — AgentBuilder's argument binder deserializes with default
    /// System.Text.Json settings (case-sensitive property names), which is fragile
    /// for a model emitting lowercase JSON into a PascalCase C# record. Flat
    /// primitives sidestep that entirely.
    /// 
    /// Cannot have have static helper Get() method as StoryEngine can change
    /// 
    /// </summary>
    public class StoryArcWriterTools
    {
        /// <summary>
        /// <param name="engine">Required for tools to interact with UI</param>
        /// <param name="debug">Debug provided to allow runs where all choices or actions are simulated</param>
        /// <param name="onEvent">Ruslting action/interaction/result</param>
        /// </summary>
        public StoryArcWriterTools(StoryEngine engine, bool debug =false, Action<string>? onEvent = null)
        {
            Engine = engine;
            Debug = debug;
            OnEvent = onEvent;
        }

        public StoryEngine Engine { get; }
        public bool Debug { get; }
        public Action<string>? OnEvent { get; }

        [ToolDesc("Grant a story reward when the player needs a new ability or item to progress.")]
        public string grant_reward(
            [ToolDesc("Optional abilities to grant.")] List<string>? abilities = null,
            [ToolDesc("Optional items to grant.")] List<string>? items = null,
            [ToolDesc("Optional gold change.")] int gold = 0)
            => "ok";
    }
}
