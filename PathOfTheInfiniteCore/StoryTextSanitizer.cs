using System.Text;
using System.Text.RegularExpressions;

namespace PathOfTheInfiniteCore
{
    /// <summary>
    /// Cleans model output before it reaches the book page. Small models often
    /// wrap prose in chat-template HTML (<c>&lt;div dir="auto"&gt;</c>,
    /// <c>&lt;p&gt;</c>), emit markdown headings/bold markers, echo prompt
    /// labels ("Prologue:", "Story so far:"), or open with a chat preamble
    /// ("Create a fictional world…", "Sure, I can…"). This removes those while
    /// keeping ordinary narrative prose untouched.
    ///
    /// The filter is incremental so it can be fed one model token at a time;
    /// it holds back only enough text to avoid emitting a partial tag, entity,
    /// or formatting marker. <see cref="Flush"/> must be called once at the end
    /// of the response.
    /// </summary>
    public sealed class StoryTextSanitizer
    {
        private const int LeadingDecisionLimit = 240;

        private static readonly string[] ChatPreamblePrefixes =
        [
            "create a ",
            "write a ",
            "sure, i can",
            "sure, here",
            "certainly,",
            "of course,",
            "here is ",
            "here's ",
            "i can create",
            "i'll create",
            "let me ",
            "as an ai",
            "as a language model",
            "based on your",
            "i'm sorry",
            "i am sorry",
            "sorry, but",
            "sorry,",
            "i cannot",
            "i can't",
            "i couldn't",
            "i could not",
            "i'm unable",
            "i am unable",
            "if you would like",
            "if you'd like",
            "please let me know",
            "please feel free",
            "could you rephrase",
            "could you give me",
            "it seems like",
            "it appears that",
            "i apologize",
            "can we continue",
            "let's continue",
        ];

        private static readonly string[] LeadingLabelPrefixes =
        [
            "prologue",
            "scene",
            "chapter",
            "story so far",
            "last result",
            "character",
            "abilities",
            "situational items",
            "player chose",
            "result",
            "turn context",
            "fictional world",
            "world setting",
            "settings",
            "setting",
            "hero",
            "background",
            "human",
            "assistant",
            "user",
            "system",
        ];

        private readonly StringBuilder _pending = new();
        private bool _atStart = true;

        /// <summary>Feeds a streamed fragment and returns the clean text ready to display.</summary>
        public string Append(string? fragment)
        {
            if (string.IsNullOrEmpty(fragment)) return string.Empty;
            _pending.Append(fragment);
            return Process(flush: false);
        }

        /// <summary>Emits any held-back tail. Call once when the response ends.</summary>
        public string Flush() => Process(flush: true);

        /// <summary>One-shot cleanup for non-streamed text (prologues, saved segments).</summary>
        public static string Clean(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            var sanitizer = new StoryTextSanitizer();
            return (sanitizer.Append(text) + sanitizer.Flush()).Trim();
        }

        private string Process(bool flush)
        {
            if (_atStart && !TryConsumeLeading(flush))
                return string.Empty;

            return ProcessBody(flush);
        }

        /// <summary>
        /// Drops echoed prompt labels and chat preambles at the start of a page.
        /// Returns false when more text is needed before a decision can be made.
        /// </summary>
        private bool TryConsumeLeading(bool flush)
        {
            while (_atStart)
            {
                TrimLeadingWhitespace();
                if (_pending.Length == 0) return false;

                // Chat templates often wrap the whole reply in <div>/<p> tags.
                // Strip a leading tag before deciding what the first line is,
                // otherwise a label inside the tags is never recognised.
                if (_pending[0] == '<' && _pending.Length > 1 && IsTagNameStart(_pending[1]))
                {
                    var leadingTagEnd = IndexOf(_pending, '>');
                    if (leadingTagEnd < 0) return false;
                    _pending.Remove(0, leadingTagEnd + 1);
                    continue;
                }

                if (IsHorizontalRule())
                {
                    RemoveFirstLine();
                    continue;
                }

                var newline = IndexOf(_pending, '\n');
                var line = newline >= 0 ? _pending.ToString(0, newline) : _pending.ToString();
                var trimmed = line.Trim();

                if (trimmed.Length == 0)
                {
                    if (newline < 0) return false;
                    _pending.Remove(0, newline + 1);
                    continue;
                }

                if (IsLeadingLabel(trimmed))
                {
                    if (newline < 0)
                    {
                        // A label may share its line with the first sentence
                        // ("Prologue: the dawn. Rain falls."). Drop through that
                        // sentence instead of throwing the prose away. When the
                        // label is a title with no punctuation, stop at the HTML
                        // block boundary so the next paragraph survives.
                        var end = FindLeadingLabelEnd(_pending);
                        if (end >= 0 && end < LeadingDecisionLimit)
                        {
                            _pending.Remove(0, end + 1);
                            continue;
                        }

                        if (!flush && _pending.Length < LeadingDecisionLimit) return false;
                        _pending.Clear();
                        _atStart = false;
                        return false;
                    }

                    _pending.Remove(0, newline + 1);
                    continue;
                }

                if (StartsWithChatPreamble(trimmed))
                {
                    var end = FindSentenceEnd(_pending, 0);
                    if (end < 0)
                    {
                        if (!flush && _pending.Length < LeadingDecisionLimit) return false;
                        _pending.Clear();
                        _atStart = false;
                        return false;
                    }

                    _pending.Remove(0, end + 1);
                    continue;
                }

                // A short buffer may still be the beginning of a junk marker
                // ("Cre", "Sur", "Pro"). Wait for enough text to decide.
                if (!flush && IsPrefixOfJunk(trimmed))
                    return false;

                _atStart = false;
                return true;
            }

            return false;
        }

        private string ProcessBody(bool flush)
        {
            var output = new StringBuilder();

            while (_pending.Length > 0)
            {
                var tagStart = FindTagStart(flush);
                if (tagStart < 0)
                {
                    var keep = flush ? 0 : HeldBackTailLength();
                    var emit = _pending.Length - keep;
                    if (emit <= 0) break;

                    output.Append(CleanInline(_pending.ToString(0, emit)));
                    _pending.Remove(0, emit);
                    break;
                }

                if (tagStart > 0)
                {
                    output.Append(CleanInline(_pending.ToString(0, tagStart)));
                    _pending.Remove(0, tagStart);
                }

                var tagEnd = IndexOf(_pending, '>');
                if (tagEnd < 0)
                {
                    // An incomplete tag is either held for the next fragment or
                    // dropped at the end of the response.
                    if (flush) _pending.Clear();
                    break;
                }

                var tag = _pending.ToString(0, tagEnd + 1);
                _pending.Remove(0, tagEnd + 1);
                output.Append(TagReplacement(tag));
            }

            return output.ToString();
        }

        private void TrimLeadingWhitespace()
        {
            var count = 0;
            while (count < _pending.Length && char.IsWhiteSpace(_pending[count])) count++;
            if (count > 0) _pending.Remove(0, count);
        }

        private bool IsHorizontalRule()
        {
            var newline = IndexOf(_pending, '\n');
            var line = (newline >= 0 ? _pending.ToString(0, newline) : _pending.ToString()).Trim();
            return line.Length >= 3 && line.All(c => c is '-' or '*' or '_' or ' ');
        }

        private void RemoveFirstLine()
        {
            var newline = IndexOf(_pending, '\n');
            if (newline < 0) _pending.Clear();
            else _pending.Remove(0, newline + 1);
        }

        private int HeldBackTailLength()
        {
            var keep = 0;

            // Keep a partial HTML entity such as "&nbs" until its semicolon arrives.
            for (var i = _pending.Length - 1; i >= 0 && i >= _pending.Length - 8; i--)
            {
                if (_pending[i] != '&') continue;
                var tail = _pending.ToString(i, _pending.Length - i);
                if (!tail.Contains(';')) keep = Math.Max(keep, tail.Length);
                break;
            }

            // Keep a split bold marker (** or __).
            if (_pending.Length >= 1 && (_pending[^1] == '*' || _pending[^1] == '_'))
                keep = Math.Max(keep, 1);
            if (_pending.Length >= 2 && _pending[^1] == _pending[^2]
                && (_pending[^1] == '*' || _pending[^1] == '_'))
                keep = Math.Max(keep, 2);

            return keep;
        }

        private static string CleanInline(string text)
        {
            if (text.Length == 0) return string.Empty;

            text = text.Replace("\r\n", "\n").Replace('\r', '\n');

            var builder = new StringBuilder(text.Length);
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (c == '`') continue;
                if (c is '*' or '_' && i + 1 < text.Length && text[i + 1] == c)
                {
                    i++;
                    continue;
                }

                builder.Append(c);
            }

            var result = builder.ToString();
            result = Regex.Replace(result, @"(?m)^[ \t]*#{1,6}[ \t]+", string.Empty);
            result = Regex.Replace(result, @"(?im)^[ \t]*(?:(?:Human|Assistant|User|System)[ \t]*:[ \t]*)+", string.Empty);
            result = Regex.Replace(result, @"\[PHASE:[^\]]*\]", string.Empty);
            result = Regex.Replace(result, @"\[ENDING[^\]]*\]", string.Empty);

            result = result
                .Replace("&nbsp;", " ")
                .Replace("&amp;", "&")
                .Replace("&lt;", "<")
                .Replace("&gt;", ">")
                .Replace("&quot;", "\"")
                .Replace("&#39;", "'")
                .Replace("&#x27;", "'")
                .Replace("&apos;", "'");

            // Models sometimes entity-encode their HTML (&lt;div&gt;). Decoding
            // above would otherwise put a literal tag back on the page, so strip
            // it once more after decoding.
            return Regex.Replace(result, @"</?[a-zA-Z][^>]*>", string.Empty);
        }

        private static string TagReplacement(string tag)
        {
            var lower = tag.ToLowerInvariant();
            if (lower.StartsWith("</p")) return "\n\n";
            if (lower.StartsWith("</div")) return "\n";
            if (lower.StartsWith("<br")) return "\n";
            if (lower.StartsWith("<li")) return "\n";
            return string.Empty;
        }

        private static bool IsLeadingLabel(string line)
        {
            if (line.StartsWith("[PHASE:", StringComparison.OrdinalIgnoreCase)) return true;
            if (line.StartsWith("[ENDING", StringComparison.OrdinalIgnoreCase)) return true;
            if (Regex.IsMatch(line, @"^Turn\s+\d+\s*/\s*\d+", RegexOptions.IgnoreCase)) return true;

            var plain = Regex.Replace(line, "<[^>]*>", " ");
            var normalized = plain.Trim().Trim('#', '*', '_', ' ').Trim();
            if (normalized.Length == 0) return false;

            var wasHeading = line.TrimStart().StartsWith('#');
            var hasColon = normalized.Contains(':');

            foreach (var prefix in LeadingLabelPrefixes)
            {
                if (!StartsWithWordPrefix(normalized, prefix)) continue;
                var exactLabel = normalized.Equals(prefix, StringComparison.OrdinalIgnoreCase);
                if (wasHeading || hasColon || exactLabel) return true;
            }

            return false;
        }

        private static bool StartsWithWordPrefix(string text, string prefix)
        {
            if (!text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
            if (text.Length == prefix.Length) return true;

            var next = text[prefix.Length];
            return char.IsWhiteSpace(next) || next is ':' or '-' or '—' or ',' or '.' or '#';
        }

        private static bool StartsWithChatPreamble(string line)
        {
            var plain = Regex.Replace(line, "<[^>]*>", " ");
            var normalized = plain.TrimStart('*', '_', '#', ' ').Trim();
            foreach (var prefix in ChatPreamblePrefixes)
                if (normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return true;

            return false;
        }

        private static bool IsPrefixOfJunk(string text)
        {
            var normalized = text.TrimStart('*', '_', '#', ' ').Trim();
            if (normalized.Length == 0) return true;

            foreach (var prefix in ChatPreamblePrefixes)
                if (prefix.StartsWith(normalized, StringComparison.OrdinalIgnoreCase))
                    return true;

            foreach (var prefix in LeadingLabelPrefixes)
                if (prefix.StartsWith(normalized, StringComparison.OrdinalIgnoreCase))
                    return true;

            return false;
        }

        /// <summary>
        /// Finds where a leading label ends: at the first sentence boundary, or
        /// at a closing block tag when the label is an unpunctuated title such as
        /// "Prologue: the dawn of battle&lt;/p&gt;".
        /// </summary>
        private static int FindLeadingLabelEnd(StringBuilder buffer)
        {
            var sentenceEnd = FindSentenceEnd(buffer, 0);
            var blockEnd = FindBlockBoundaryEnd(buffer);

            if (sentenceEnd >= 0 && (blockEnd < 0 || sentenceEnd < blockEnd))
                return sentenceEnd;

            return blockEnd;
        }

        private static int FindBlockBoundaryEnd(StringBuilder buffer)
        {
            for (var i = 0; i + 2 < buffer.Length; i++)
            {
                if (buffer[i] != '<') continue;

                if (MatchesTagAt(buffer, i, "</p")
                    || MatchesTagAt(buffer, i, "</div")
                    || MatchesTagAt(buffer, i, "<br")
                    || MatchesTagAt(buffer, i, "</li"))
                {
                    var end = i;
                    while (end < buffer.Length && buffer[end] != '>') end++;
                    return end < buffer.Length ? end : -1;
                }
            }

            return -1;
        }

        private static bool MatchesTagAt(StringBuilder buffer, int index, string tag)
        {
            if (index + tag.Length > buffer.Length) return false;

            for (var i = 0; i < tag.Length; i++)
                if (char.ToLowerInvariant(buffer[index + i]) != tag[i])
                    return false;

            return true;
        }

        private static int FindSentenceEnd(StringBuilder buffer, int start)
        {
            for (var i = start; i < buffer.Length; i++)
            {
                var c = buffer[i];
                if (c is not ('.' or '!' or '?')) continue;
                if (i + 1 >= buffer.Length) return i;
                if (char.IsWhiteSpace(buffer[i + 1]) || buffer[i + 1] == '<') return i;
            }

            return -1;
        }

        /// <summary>
        /// Finds the next HTML tag start, ignoring a literal '&lt;' used in prose
        /// (for example "scored &lt; 5"). A lone trailing '&lt;' is held back while
        /// streaming because the rest of its tag may arrive in the next fragment.
        /// </summary>
        private int FindTagStart(bool flush)
        {
            for (var i = 0; i < _pending.Length; i++)
            {
                if (_pending[i] != '<') continue;

                if (i + 1 >= _pending.Length)
                    return flush ? -1 : i;

                if (IsTagNameStart(_pending[i + 1])) return i;
            }

            return -1;
        }

        private static bool IsTagNameStart(char value) =>
            char.IsLetter(value) || value is '/' or '!' or '?';

        private static int IndexOf(StringBuilder builder, char value)
        {
            for (var i = 0; i < builder.Length; i++)
                if (builder[i] == value)
                    return i;

            return -1;
        }
    }
}
