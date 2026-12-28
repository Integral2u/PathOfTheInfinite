using System.Text;
using System.Text.RegularExpressions;

namespace PathOfTheInfiniteCore
{
    /// <summary>
    /// Keeps small-model prose inside the page and on-topic. It streams only
    /// complete sentences, stops at the word budget on a sentence boundary,
    /// drops a trailing sentence that was cut off by the token cap, and removes
    /// sentences already shown earlier in the story. The guard works on text
    /// that has already passed <see cref="StoryTextSanitizer"/>.
    /// </summary>
    public sealed class StoryNarrativeGuard
    {
        public const int MaxSceneWords = 120;
        public const int MaxPrologueWords = 100;

        // Short generic sentences ("He paused.") are allowed to recur; only
        // substantial repeats are treated as copied blocks.
        private const int MinDuplicateLength = 20;

        private static readonly char[] ClosingPunctuation = ['"', '\'', ')', ']', '}', '\u201D', '\u2019'];
        private static readonly Regex NumberPrefix = new(
            @"^(?:(?:option|choice)\s*)?\d+\s*[\.\):\-]\s+",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex BulletPrefix = new(
            @"^[-*\u2022]\s+",
            RegexOptions.CultureInvariant);

        private readonly int _maxWords;
        private readonly HashSet<string> _seenSentences = new(StringComparer.Ordinal);
        private readonly StringBuilder _pending = new();
        private readonly StringBuilder _accepted = new();
        private int _acceptedWords;
        private string _nextSeparator = string.Empty;
        private bool _hasAccepted;

        public StoryNarrativeGuard(int maxWords, IEnumerable<string?>? priorTexts = null)
        {
            if (maxWords <= 0) throw new ArgumentOutOfRangeException(nameof(maxWords));
            _maxWords = maxWords;
            if (priorTexts is null) return;

            foreach (var text in priorTexts)
            foreach (var sentence in SplitSentences(text))
                Remember(sentence);
        }

        public int MaxWords => _maxWords;
        public int AcceptedWordCount => _acceptedWords;
        public string AcceptedText => _accepted.ToString();

        public static StoryNarrativeGuard ForScene(IEnumerable<string?>? priorTexts = null)
            => new(MaxSceneWords, priorTexts);

        /// <summary>Feeds cleaned text and returns the new complete sentences that fit.</summary>
        public string Append(string? fragment)
        {
            if (string.IsNullOrEmpty(fragment)) return string.Empty;
            if (IsClosed) return string.Empty;

            _pending.Append(fragment);
            var emitted = new StringBuilder();

            while (TryTakeSentence(flush: false, out var sentence, out var separator))
            {
                if (!Consider(sentence, separator, emitted))
                    break;
            }

            return emitted.ToString();
        }

        /// <summary>
        /// Finishes the response. An unterminated trailing sentence (the usual
        /// result of hitting the token cap) is discarded rather than shown cut
        /// off mid-thought.
        /// </summary>
        public string Flush()
        {
            if (IsClosed)
            {
                _pending.Clear();
                return string.Empty;
            }

            var emitted = new StringBuilder();
            if (TryTakeSentence(flush: true, out var sentence, out var separator))
                Consider(sentence, separator, emitted);

            _pending.Clear();
            return emitted.ToString();
        }

        private bool IsClosed { get; set; }

        private bool Consider(string sentence, string separator, StringBuilder emitted)
        {
            var trimmed = sentence.Trim();
            if (trimmed.Length == 0) return true;

            var normalized = NormalizeSentence(trimmed);
            if (normalized.Length >= MinDuplicateLength && _seenSentences.Contains(normalized))
                return true;

            var words = CountWords(trimmed);
            if (_acceptedWords + words > _maxWords)
            {
                // The budget is full. Drop this sentence and any that follow so
                // the page ends on a complete sentence inside the word limit.
                IsClosed = true;
                _pending.Clear();
                return false;
            }

            Remember(trimmed);

            if (_hasAccepted)
            {
                var bridge = NormalizeSeparator(_nextSeparator);
                emitted.Append(bridge);
                _accepted.Append(bridge);
            }

            emitted.Append(trimmed);
            _accepted.Append(trimmed);
            _acceptedWords += words;
            _hasAccepted = true;
            _nextSeparator = separator;
            return true;
        }

        private void Remember(string sentence)
        {
            var normalized = NormalizeSentence(sentence);
            if (normalized.Length >= MinDuplicateLength)
                _seenSentences.Add(normalized);
        }

        /// <summary>
        /// Removes a trailing list marker ("1. ", "Option 2: ", "- ") from a
        /// choice label. Numbers followed by units ("2 gold coins") are kept.
        /// </summary>
        public static string StripChoicePrefix(string? label)
        {
            if (string.IsNullOrWhiteSpace(label)) return string.Empty;
            var trimmed = label.Trim();
            var stripped = NumberPrefix.Replace(trimmed, string.Empty, 1);
            if (ReferenceEquals(stripped, trimmed) || stripped == trimmed)
                stripped = BulletPrefix.Replace(trimmed, string.Empty, 1);
            stripped = stripped.Trim();
            return stripped.Length == 0 ? trimmed : stripped;
        }

        /// <summary>Sanitizes and trims a prologue to complete sentences within 100 words.</summary>
        public static string CleanPrologue(string? raw)
        {
            var clean = StoryTextSanitizer.Clean(raw);
            if (string.IsNullOrWhiteSpace(clean)) return string.Empty;

            var guard = new StoryNarrativeGuard(MaxPrologueWords);
            return (guard.Append(clean) + guard.Flush()).Trim();
        }

        /// <summary>Sanitizes and trims a scene to complete, non-repeated sentences within 120 words.</summary>
        public static string CleanScene(string? raw, IEnumerable<string?>? priorTexts = null)
        {
            var clean = StoryTextSanitizer.Clean(raw);
            if (string.IsNullOrWhiteSpace(clean)) return string.Empty;

            var guard = ForScene(priorTexts);
            return (guard.Append(clean) + guard.Flush()).Trim();
        }

        /// <summary>
        /// Finds a complete sentence in <see cref="_pending"/> and removes it
        /// (plus following whitespace) from the buffer. Needs one character after
        /// the terminator to distinguish "Go." from "3.14"; at flush, a sentence
        /// ending exactly at the end of the buffer is accepted too.
        /// </summary>
        private bool TryTakeSentence(bool flush, out string sentence, out string separator)
        {
            sentence = string.Empty;
            separator = string.Empty;
            if (_pending.Length == 0) return false;

            for (var i = 0; i < _pending.Length; i++)
            {
                if (_pending[i] is not ('.' or '!' or '?')) continue;

                var end = i + 1;
                while (end < _pending.Length && Array.IndexOf(ClosingPunctuation, _pending[end]) >= 0)
                    end++;

                if (end >= _pending.Length)
                {
                    if (!flush) return false;
                    sentence = _pending.ToString(0, end);
                    _pending.Clear();
                    return true;
                }

                if (!char.IsWhiteSpace(_pending[end]))
                {
                    // Decimal point, abbreviation inside a word, ellipsis, etc.
                    continue;
                }

                var separatorEnd = end;
                while (separatorEnd < _pending.Length && char.IsWhiteSpace(_pending[separatorEnd]))
                    separatorEnd++;

                if (separatorEnd >= _pending.Length && !flush)
                {
                    // Wait for the next fragment so a paragraph break ("\n\n")
                    // split across fragments is not collapsed to a single "\n".
                    return false;
                }

                sentence = _pending.ToString(0, end);
                separator = _pending.ToString(end, separatorEnd - end);
                _pending.Remove(0, separatorEnd);
                return true;
            }

            return false;
        }

        private static IEnumerable<string> SplitSentences(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) yield break;

            var start = 0;
            for (var i = 0; i < text.Length; i++)
            {
                if (text[i] is not ('.' or '!' or '?')) continue;

                var end = i + 1;
                while (end < text.Length && Array.IndexOf(ClosingPunctuation, text[end]) >= 0)
                    end++;

                if (end < text.Length && !char.IsWhiteSpace(text[end])) continue;

                yield return text[start..end];
                while (end < text.Length && char.IsWhiteSpace(text[end])) end++;
                start = end;
                i = end - 1;
            }
        }

        private static string NormalizeSeparator(string separator)
        {
            if (string.IsNullOrEmpty(separator)) return " ";
            var newlines = 0;
            foreach (var c in separator)
                if (c == '\n') newlines++;
            if (newlines >= 2) return "\n\n";
            if (newlines == 1) return "\n";
            return " ";
        }

        private static string NormalizeSentence(string sentence)
        {
            var builder = new StringBuilder(sentence.Length);
            var pendingSpace = false;
            foreach (var c in sentence)
            {
                if (char.IsLetterOrDigit(c))
                {
                    if (pendingSpace && builder.Length > 0) builder.Append(' ');
                    builder.Append(char.ToLowerInvariant(c));
                    pendingSpace = false;
                }
                else
                {
                    pendingSpace = true;
                }
            }

            return builder.ToString();
        }

        private static int CountWords(string text) =>
            text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

        public static int WordCount(string? text) =>
            string.IsNullOrWhiteSpace(text)
                ? 0
                : CountWords(text);
    }
}
