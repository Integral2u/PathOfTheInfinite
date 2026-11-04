using PathOfTheInfiniteCore.Interaction;
using SharpMind.Inference.Chat;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace PathOfTheInfiniteCore.Agents
{
    /// <summary>
    /// Compacts the Story Arc Writer's history while keeping two pinned reminders
    /// visible: the opening premise and how many turns remain before the hard
    /// ending limit. The actual truncation is delegated to
    /// <see cref="TruncatingCompactor"/> so the model never loses the premise.
    /// </summary>
    public sealed class StoryArcWriterCompactor : IContextCompactor
    {
        private const string PremiseMarker = "pif.premise";
        private const string TurnMarker = "pif.turn";

        private readonly StoryEngine _storyEngine;
        private readonly TruncatingCompactor _truncator = new()
        {
            Threshold = 0.9f,
            Target = 0.6f
        };

        public StoryArcWriterCompactor(StoryEngine storyEngine) => _storyEngine = storyEngine;

        public string Name => nameof(StoryArcWriterCompactor);

        public Task<bool> ShouldCompactAsync(CompactionContext context, CancellationToken ct)
        {
            // The turn reminder must be refreshed even when the history is still
            // small, so always give CompactAsync a chance to update it.
            return Task.FromResult(true);
        }

        public async Task<bool> CompactAsync(CompactionContext context, CancellationToken ct)
        {
            var changed = EnsurePinnedMessages(context);

            if (context.CurrentTokenCount > context.MaxTokens * _truncator.Threshold)
                changed |= await _truncator.CompactAsync(context, ct);

            return changed;
        }

        private bool EnsurePinnedMessages(CompactionContext context)
        {
            var premise = BuildPremise(_storyEngine.SaveGame.Prologue);
            var reminder = BuildTurnReminder(_storyEngine.SaveGame.Turn);

            var changed = UpsertPinned(
                context,
                PremiseMarker,
                $"Story premise (reference only; never quote or repeat it): {premise}",
                order: 0);

            changed |= UpsertPinned(context, TurnMarker, reminder, order: 1);
            return changed;
        }

        private static bool UpsertPinned(CompactionContext context, string marker, string content, int order)
        {
            var existing = context.History.FirstOrDefault(message =>
                message.Metadata is not null && message.Metadata.ContainsKey(marker));

            if (existing is not null)
            {
                if (existing.Content == content) return false;
                existing.Content = content;
                existing.IsPinned = true;
                return true;
            }

            var firstSystem = context.History.FindIndex(message => message.Role == ChatRole.System);
            var insertAt = firstSystem >= 0 ? firstSystem + 1 + order : order;
            insertAt = Math.Clamp(insertAt, 0, context.History.Count);

            context.History.Insert(insertAt, new ChatMessage
            {
                Role = ChatRole.System,
                Content = content,
                IsPinned = true,
                Metadata = new Dictionary<string, string> { [marker] = "1" }
            });
            return true;
        }

        /// <summary>Short, sanitized opening premise kept across compactions.</summary>
        public static string BuildPremise(string? prologue)
        {
            var cleaned = StoryTextSanitizer.Clean(prologue ?? string.Empty);
            cleaned = Regex.Replace(cleaned, @"\s+", " ").Trim();
            if (string.IsNullOrWhiteSpace(cleaned))
                return "The adventure continues from the opening scene.";

            var firstSentences = Regex.Match(cleaned, @"^.*?[.!?](?=\s|$)(.*?[.!?](?=\s|$))?");
            if (firstSentences.Success)
                cleaned = firstSentences.Value.Trim();

            var words = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length > 60)
                cleaned = string.Join(" ", words.Take(60)).TrimEnd('.', '!', '?', ',', ';', ':') + "…";

            return cleaned;
        }

        /// <summary>Turn-budget reminder injected into compacted history.</summary>
        public static string BuildTurnReminder(int turn)
        {
            var target = GameLogic.TargetTurns;
            var hardEnd = target + GameLogic.EndingGraceTurns;
            var remaining = Math.Max(0, hardEnd - turn);

            if (turn >= hardEnd)
                return $"Turn {turn}/{target} — no turns remain. Conclude the adventure now; do not start a new arc.";

            if (turn >= target)
                return $"Turn {turn}/{target} — {remaining} grace turn(s) left. Resolve the current arc and end the adventure.";

            if (turn >= target - GameLogic.EndingWarningTurns)
                return $"Turn {turn}/{target} — {remaining} turns left. Begin steering the story toward a satisfying conclusion.";

            return $"Turn {turn}/{target} — {remaining} turns left before the hard limit. Keep the current arc moving toward a conclusion.";
        }
    }
}
