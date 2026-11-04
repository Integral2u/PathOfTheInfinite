using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace PathOfTheInfiniteCore.Interaction
{
    /// <summary>
    /// Keeps battle commentary to a single short sentence. The prompt asks for
    /// about 13 words, but small models regularly ignore that, so the UI also
    /// enforces a hard limit here.
    /// </summary>
    public static class BattleNarration
    {
        public const int TargetWords = 13;
        public const int MaxWords = 17;

        public static string Shorten(string? text, int maxWords = MaxWords)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;

            var normalized = Regex.Replace(text, @"\s+", " ").Trim();

            // Keep only the first sentence; the rest is usually the model
            // continuing the battle instead of narrating the exchange.
            var firstSentence = Regex.Match(normalized, @"^.*?[.!?](?=\s|$)");
            if (firstSentence.Success)
                normalized = firstSentence.Value.Trim();

            var words = normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length <= maxWords)
                return normalized;

            var shortened = string.Join(" ", words.Take(maxWords))
                .TrimEnd('.', '!', '?', ',', ';', ':');
            return shortened + "…";
        }
    }
}
