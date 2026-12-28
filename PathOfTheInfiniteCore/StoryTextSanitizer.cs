using System.Text;
using System.Text.RegularExpressions;

namespace PathOfTheInfiniteCore
{
    /// <summary>
    /// Cleans model output before it reaches the book page. Small models often
    /// wrap prose in chat-template HTML (<c>&lt;div dir="auto"&gt;</c>,
    /// <c>&lt;p&gt;</c>), emit markdown headings/bold markers, echo prompt
    /// labels ("Prologue:", "Story so far:"), open with a chat preamble
    /// ("Create a fictional world…", "Sure, I can…"), or slip into a
    /// self-questioning chat exchange ("Question: … Response: While I am an AI
    /// Assistant…"). This removes those while keeping ordinary narrative prose
    /// untouched.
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
            "the narrative has advanced",
            "the narrative advances",
            "given the information provided",
            "given the information",
            "therefore,",
            "therefore ",
            "this response",
            "the response has",
        ];

        private static readonly string[] LeadingLabelPrefixes =
        [
            "prologue",
            "opening",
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
            "question",
            "response",
            "answer",
            "turn",
            "next scene",
            "the next scene",
        ];

        // Chat-template role labels. A line that starts with one is a stray
        // turn, not story prose.
        private static readonly string[] ChatRoleNames = ["Human", "Assistant", "User", "System"];

        // Labels a model emits when it slips into a question/answer exchange
        // with itself or the player. Once one appears mid-response, the rest of
        // the reply is meta chatter rather than story, so it is dropped.
        private static readonly string[] QuestionAnswerMarkers =
        [
            "question:",
            "response:",
            "answer:",
        ];

        // Small models often append their own choice menu or world notes after
        // the prose ("Choice Point:", "A Decision:", "Option 1:", "Background:").
        // The game presents choices with present_choices, so everything from one
        // of these line/sentence-start markers onward is meta and is dropped.
        private static readonly string[] MetaBlockMarkers =
        [
            "choice point:",
            "choices:",
            "choice:",
            "a decision:",
            "decision:",
            "scenarios:",
            "scenario:",
            "option 1:",
            "option 2:",
            "option 3:",
            "option 4:",
            "option a:",
            "option b:",
            "what do you want to do",
            "what do you do",
            "what will you do",
            "what shall they choose",
            "what will they choose",
            "let the story decide",
            "please react",
            "please choose",
            "none so far",
            "background:",
            "the story so far:",
            "story so far:",
            "opening (already shown",
            "already shown to the player",
            "please summarize",
            "summarize what's happening",
            "the narrative describes",
            "the text describes",
            "in the given text",
        ];

        // Assistant-style disclaimers ("While I am an AI Assistant…"). These are
        // never part of the story, so everything from here on is suppressed.
        private static readonly string[] AssistantMetaMarkers =
        [
            "while i am an ai",
            "while i'm an ai",
            "as an ai",
            "as a language model",
            "i am an ai",
            "i'm an ai",
            "i am a language model",
            "i'm a language model",
            // A small model sometimes interviews itself about being an AI, with
            // the apostrophe and punctuation lost ("Youre an AI right"). Every
            // such turn is meta chatter, never story.
            "youre an ai",
            "you're an ai",
            "are you an ai",
            // Tool-budget and refusal chatter that some chat templates append
            // when the loop is cut off; it is never part of the story.
            "you have used all the tool calls",
            "answer the user now",
            "from the tool results above",
            "do not call any more tools",
            "i'm sorry, but i don't have access",
            "i do not have access to the necessary tools",
            "i don't have access to the necessary tools",
        ];

        private readonly StringBuilder _pending = new();
        private bool _atStart = true;
        private bool _suppressed;

        /// <summary>Feeds a streamed fragment and returns the clean text ready to display.</summary>
        public string Append(string? fragment)
        {
            if (_suppressed || string.IsNullOrEmpty(fragment)) return string.Empty;
            _pending.Append(fragment);
            return Process(flush: false);
        }

        /// <summary>Emits any held-back tail. Call once when the response ends.</summary>
        public string Flush() => _suppressed ? string.Empty : Process(flush: true);

        /// <summary>One-shot cleanup for non-streamed text (prologues, saved segments).</summary>
        public static string Clean(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            var sanitizer = new StoryTextSanitizer();
            return (sanitizer.Append(text) + sanitizer.Flush()).Trim();
        }

        private string Process(bool flush)
        {
            if (_suppressed) return string.Empty;

            // If the model starts interviewing itself or apologising as an AI,
            // keep the story prose that came before the marker and drop the
            // rest of the reply. Checking before emission keeps the marker
            // from ever reaching the page, even mid-stream.
            var suppressAt = FindSuppressionStart(flush);
            if (suppressAt >= 0)
            {
                var before = suppressAt > 0 ? _pending.ToString(0, suppressAt) : string.Empty;
                _pending.Clear();
                _suppressed = true;

                if (before.Length == 0) return string.Empty;

                // Run the prefix through a fresh sanitizer so leading prompt
                // echoes before the marker are still stripped while the real
                // prose ahead of it is preserved.
                var prefix = new StoryTextSanitizer();
                return prefix.Append(before) + prefix.Flush();
            }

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
                    // Prefer a sentence end inside this line. A preamble line
                    // without punctuation ("Given the information provided,
                    // here is the next scene:") is a whole line of chatter, so
                    // drop the line instead of swallowing the scene that follows.
                    var end = FindSentenceEnd(_pending, 0);
                    if (end >= 0 && (newline < 0 || end <= newline))
                    {
                        _pending.Remove(0, end + 1);
                        continue;
                    }

                    if (newline >= 0)
                    {
                        _pending.Remove(0, newline + 1);
                        continue;
                    }

                    if (!flush && _pending.Length < LeadingDecisionLimit) return false;
                    _pending.Clear();
                    _atStart = false;
                    return false;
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
                    var keep = flush ? 0 : Math.Max(HeldBackTailLength(), MarkerHoldBackLength());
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

        /// <summary>
        /// Returns the index of the first self-Q&amp;A or assistant disclaimer
        /// marker in the pending text, or -1 when none is present.
        /// </summary>
        private int FindSuppressionStart(bool flush)
        {
            if (_pending.Length == 0) return -1;

            // Normalise typographic apostrophes so "Let’s continue" matches the
            // ASCII preamble list. Replacing one char with one char keeps every
            // marker index valid for the original buffer.
            var text = NormalizeApostrophes(_pending.ToString());
            var best = -1;

            foreach (var marker in QuestionAnswerMarkers)
            {
                var index = FindMarker(text, marker, IsSentenceBoundary);
                if (index >= 0 && (best < 0 || index < best)) best = index;
            }

            foreach (var marker in MetaBlockMarkers)
            {
                var index = FindMarker(text, marker, IsLineOrSentenceBoundary);
                if (index >= 0 && (best < 0 || index < best)) best = index;
            }

            foreach (var marker in AssistantMetaMarkers)
            {
                var index = FindMetaMarker(text, marker, flush);
                if (index >= 0 && (best < 0 || index < best)) best = index;
            }

            return best;
        }

        private static int FindMarker(string text, string marker, Func<string, int, bool> boundary)
        {
            var search = 0;
            while (search < text.Length)
            {
                var index = text.IndexOf(marker, search, StringComparison.OrdinalIgnoreCase);
                if (index < 0) return -1;
                if (boundary(text, index)) return index;
                search = index + marker.Length;
            }

            return -1;
        }

        private static string NormalizeApostrophes(string text)
            => text.Replace('\u2018', '\'').Replace('\u2019', '\'');

        private static int FindMetaMarker(string text, string marker, bool flush)
        {
            var search = 0;
            while (search < text.Length)
            {
                var index = text.IndexOf(marker, search, StringComparison.OrdinalIgnoreCase);
                if (index < 0) return -1;

                var end = index + marker.Length;
                var startsCleanly = IsTokenBoundary(text, index);
                // A trailing letter means the phrase is really part of a word
                // ("as an aid"), and an unfinished tail may still become one,
                // so wait for the next fragment unless this is the final flush.
                var endsCleanly = end >= text.Length ? flush : !char.IsLetterOrDigit(text[end]);
                if (startsCleanly && endsCleanly) return index;

                search = index + marker.Length;
            }

            return -1;
        }

        /// <summary>
        /// True when the marker starts a new sentence: at the beginning of the
        /// text or after whitespace that follows sentence punctuation. This
        /// keeps ordinary prose such as "the response was swift" intact.
        /// </summary>
        private static bool IsSentenceBoundary(string text, int index)
        {
            var i = index - 1;
            while (i >= 0 && char.IsWhiteSpace(text[i])) i--;
            if (i < 0) return true;

            return text[i] is '.' or '!' or '?' or '"' or '\'' or ')' or ']'
                or '}' or ':' or ';' or '-' or '—' or '*' or '#' or '>';
        }

        /// <summary>
        /// True when the marker starts a new line or a new sentence. Meta blocks
        /// such as "Background:" usually begin a fresh line even when the line
        /// before it does not end in punctuation.
        /// </summary>
        private static bool IsLineOrSentenceBoundary(string text, int index)
        {
            var i = index - 1;
            while (i >= 0 && text[i] is ' ' or '\t') i--;
            if (i < 0 || text[i] == '\n') return true;

            return IsSentenceBoundary(text, index);
        }

        /// <summary>
        /// True when the marker is not embedded inside a word, which is enough
        /// for unmistakable assistant phrases such as "as an AI".
        /// </summary>
        private static bool IsTokenBoundary(string text, int index) =>
            index == 0 || !char.IsLetterOrDigit(text[index - 1]);

        /// <summary>
        /// Holds back a trailing fragment that could be the start of a
        /// suppression marker ("Ques", "Response", "I am an A") so a split
        /// marker cannot leak onto the page.
        /// </summary>
        private int MarkerHoldBackLength()
        {
            if (_pending.Length == 0) return 0;

            var text = _pending.ToString();
            var keep = 0;

            foreach (var marker in QuestionAnswerMarkers)
                keep = Math.Max(keep, MarkerPrefixLength(text, marker, IsSentenceBoundary, allowFull: false));

            foreach (var marker in MetaBlockMarkers)
                keep = Math.Max(keep, MarkerPrefixLength(text, marker, IsLineOrSentenceBoundary, allowFull: false));

            // A full assistant phrase at the very end may still grow into an
            // ordinary word ("as an aid"), so keep it until the next fragment.
            foreach (var marker in AssistantMetaMarkers)
                keep = Math.Max(keep, MarkerPrefixLength(text, marker, IsTokenBoundary, allowFull: true));

            return keep;
        }

        private static int MarkerPrefixLength(string text, string marker, Func<string, int, bool> boundary, bool allowFull)
        {
            var max = Math.Min(allowFull ? marker.Length : marker.Length - 1, text.Length);
            for (var length = max; length >= 1; length--)
            {
                if (!text.EndsWith(marker.AsSpan(0, length), StringComparison.OrdinalIgnoreCase))
                    continue;

                var start = text.Length - length;
                if (boundary(text, start)) return length;
            }

            return 0;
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

            // Keep an incomplete phase/ending tag ("[PH", "[PHASE:SC") until
            // its closing bracket or a newline arrives. The tag can be split at
            // any character, so holding only a short suffix used to emit
            // "[PHASE" and let ":SCENE]" leak onto the page.
            var pendingText = _pending.ToString();
            var lastOpen = pendingText.LastIndexOf('[');
            if (lastOpen >= 0)
            {
                var tail = pendingText[lastOpen..];
                var couldBeTag = tail.Length < 6
                    ? "[PHASE".StartsWith(tail, StringComparison.OrdinalIgnoreCase)
                      || "[ENDING".StartsWith(tail, StringComparison.OrdinalIgnoreCase)
                    : tail.StartsWith("[PHASE", StringComparison.OrdinalIgnoreCase)
                      || tail.StartsWith("[ENDING", StringComparison.OrdinalIgnoreCase);

                if (couldBeTag && !tail.Contains(']') && !tail.Contains('\n'))
                    keep = Math.Max(keep, tail.Length);
            }

            // Hold an incomplete chat-role line ("Human", "Human:", "Human: ...")
            // until its newline arrives, so the whole line is removed as one.
            // Without this, a split "Human" line dropped the name but leaked
            // the colon and space from the next fragment.
            var lineStart = pendingText.LastIndexOf('\n') + 1;
            var line = pendingText[lineStart..];
            foreach (var role in ChatRoleNames)
            {
                if (line.Length == 0) break;

                if (role.StartsWith(line, StringComparison.OrdinalIgnoreCase))
                {
                    keep = Math.Max(keep, line.Length);
                    break;
                }

                if (!line.StartsWith(role, StringComparison.OrdinalIgnoreCase)) continue;

                var rest = line[role.Length..];
                var colon = rest.IndexOf(':');
                if (colon >= 0 && rest[..colon].All(c => c is ' ' or '\t'))
                {
                    keep = Math.Max(keep, line.Length);
                    break;
                }
            }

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
                // Backticks and asterisks are never part of the narration; the
                // model uses them for code spans and *italic* emphasis.
                if (c is '`' or '*') continue;
                if (c == '_' && i + 1 < text.Length && text[i + 1] == '_')
                {
                    i++;
                    continue;
                }

                builder.Append(c);
            }

            var result = builder.ToString();
            result = Regex.Replace(result, @"(?m)^[ \t]*#{1,6}[ \t]+", string.Empty);
            // A chat-role line is a whole stray turn ("Human: What is your
            // birthday?"), not just a label, so drop the line's content too.
            result = Regex.Replace(result, @"(?im)^[ \t]*(?:Human|Assistant|User|System)[ \t]*:[ \t]*.*$", string.Empty);
            result = Regex.Replace(result, @"(?im)^[ \t]*(?:Human|Assistant|User|System)[ \t]*$", string.Empty);
            result = Regex.Replace(result, @"(?im)^[ \t]*Turn[ \t]+\d+[ \t]*/[ \t]*\d+.*$", string.Empty);
            // A whole line of pure punctuation ("---", "***") is tokenizer
            // noise or a stray rule. It must be a complete line: the sanitizer
            // runs on streamed fragments, which are often a lone comma, period,
            // or space. Deleting those used to eat the punctuation and the
            // space that separated two words ("at the" became "atthe").
            result = Regex.Replace(result, @"(?m)^[^\p{L}\p{N}\r\n]{3,}\r?\n", string.Empty);
            // A prompt echo may lose its colon and bracket ("[PHASESCENE"), so
            // the tag is bounded by the line rather than by "]".
            result = Regex.Replace(result, @"\[PHASE[^\]\r\n]{0,40}\]?", string.Empty);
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
            var normalized = NormalizeApostrophes(plain.Trim().Trim('#', '*', '_', ' ').Trim());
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
            var normalized = NormalizeApostrophes(plain.TrimStart('*', '_', '#', ' ').Trim());
            foreach (var prefix in ChatPreamblePrefixes)
                if (normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return true;

            return false;
        }

        private static bool IsPrefixOfJunk(string text)
        {
            var normalized = NormalizeApostrophes(text.TrimStart('*', '_', '#', ' ').Trim());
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
