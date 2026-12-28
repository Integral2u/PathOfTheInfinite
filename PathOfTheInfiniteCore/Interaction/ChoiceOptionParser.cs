using System.Text.Json.Nodes;

namespace PathOfTheInfiniteCore.Interaction
{
    /// <summary>
    /// Result of a lenient choice parse. <see cref="Rejected"/> counts entries
    /// that looked like choices but could not be used, so callers can log them
    /// instead of silently inventing a Story action.
    /// </summary>
    public readonly record struct ChoiceParseResult(List<ChoiceOption> Options, int Rejected)
    {
        public bool HasOptions => Options.Count > 0;
    }

    public static class ChoiceOptionParser
    {
        /// <summary>
        /// Upper bound for a label that has no id/type fields around it. Longer
        /// text is narration that leaked into the choices string, not a label.
        /// </summary>
        private const int MaxLabelLength = 100;

        public static List<ChoiceOption> ParseMany(
            IReadOnlyList<string> ids,
            IReadOnlyList<string> labels,
            IReadOnlyList<string> actionTypes,
            IReadOnlyList<string>? details = null)
            => ParseMany(ids, labels, actionTypes, details, out _);

        public static List<ChoiceOption> ParseMany(
            IReadOnlyList<string> ids,
            IReadOnlyList<string> labels,
            IReadOnlyList<string> actionTypes,
            IReadOnlyList<string>? details,
            out int rejected)
        {
            rejected = 0;
            // Parallel arrays need not be complete: a model may omit ids or
            // action types. Labels are the only field a choice cannot do without.
            var count = Math.Max(labels.Count, Math.Max(ids.Count, actionTypes.Count));
            var result = new List<ChoiceOption>(count);
            for (var i = 0; i < count; i++)
            {
                var id = i < ids.Count ? ids[i] : string.Empty;
                var label = i < labels.Count ? labels[i] : string.Empty;
                var actionType = i < actionTypes.Count ? actionTypes[i] : null;
                string? detail = details is not null && i < details.Count ? details[i] : null;
                if (TryCreate(id, label, actionType, detail, out var option))
                    result.Add(option);
                else
                    rejected++;
            }
            return result;
        }

        public static List<ChoiceOption> ParseLines(string? text) => ParseLines(text, out _);

        public static List<ChoiceOption> ParseLines(string? text, out int rejected)
        {
            var result = new List<ChoiceOption>();
            rejected = 0;
            if (string.IsNullOrWhiteSpace(text)) return result;

            foreach (var rawLine in SplitCombinedEntries(text))
            {
                if (TryParseLine(rawLine, allowLabelOnly: true, out var option))
                    result.Add(option);
                else
                    rejected++;
            }
            return result;
        }

        /// <summary>
        /// Yields the entries in a choices string: one per line, and also splits
        /// a line a model comma-joined, for example
        /// <c>1|Enter|story|Dark, 2|Fight|battle|A dragon</c>. A comma is only
        /// a boundary when the text after it starts another
        /// <c>id|label|actionType</c> entry, so a comma inside a detail stays
        /// part of that detail.
        /// </summary>
        private static IEnumerable<string> SplitCombinedEntries(string text)
        {
            foreach (var rawLine in text.Split(['\r', '\n'],
                         StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                int start = 0;
                bool split = false;
                for (int i = 0; i < rawLine.Length; i++)
                {
                    if (rawLine[i] != ',') continue;
                    if (!StartsChoiceEntry(rawLine[(i + 1)..])) continue;

                    var entry = rawLine[start..i].Trim();
                    if (entry.Length > 0) yield return entry;
                    start = i + 1;
                    split = true;
                }

                if (!split)
                {
                    yield return rawLine;
                    continue;
                }

                var tail = rawLine[start..].Trim();
                if (tail.Length > 0) yield return tail;
            }
        }

        private static bool StartsChoiceEntry(string text)
        {
            var parts = text.TrimStart().Split('|', 4, StringSplitOptions.None);
            if (parts.Length < 3) return false;

            var id = parts[0].Trim();
            if (id.Length is 0 or > 40 || id.Contains(',')) return false;
            return TryParseActionType(parts[2], out _);
        }

        /// <summary>
        /// Parses the tool-call arguments for <c>present_choices</c>. Accepts the
        /// current <c>choices</c> string, an array of strings or choice objects,
        /// a single choice object, and the legacy parallel arrays
        /// (<c>ids</c>/<c>labels</c>/<c>actionTypes</c>/<c>details</c>).
        /// </summary>
        public static ChoiceParseResult ParseArguments(JsonObject args)
        {
            if (args["choices"] is { } choices)
                return ParseChoices(choices);
            if (args["options"] is { } optionNode)
                return ParseChoices(optionNode);

            if (args["ids"] is JsonArray || args["labels"] is JsonArray || args["actionTypes"] is JsonArray)
            {
                var options = ParseMany(
                    ReadStringList(args["ids"]),
                    ReadStringList(args["labels"]),
                    ReadStringList(args["actionTypes"]),
                    ReadStringList(args["details"]),
                    out var rejected);
                return new ChoiceParseResult(options, rejected);
            }

            if (LooksLikeChoiceObject(args))
                return ParseChoices(args);

            return new ChoiceParseResult([], 0);
        }

        public static ChoiceParseResult ParseChoices(JsonNode? node)
        {
            var options = new List<ChoiceOption>();
            var rejected = 0;
            ParseNode(node, options, ref rejected);
            return new ChoiceParseResult(options, rejected);
        }

        private static void ParseNode(JsonNode? node, List<ChoiceOption> options, ref int rejected)
        {
            switch (node)
            {
                case null:
                    return;
                case JsonValue value when value.TryGetValue<string>(out var text):
                    ParseChoiceText(text, options, ref rejected);
                    return;
                case JsonArray array:
                    foreach (var item in array)
                    {
                        switch (item)
                        {
                            case JsonValue itemValue when itemValue.TryGetValue<string>(out var itemText):
                                if (string.IsNullOrWhiteSpace(itemText))
                                {
                                    rejected++;
                                    break;
                                }
                                foreach (var entry in SplitCombinedEntries(itemText))
                                {
                                    if (TryParseLine(entry, allowLabelOnly: true, out var lineOption))
                                        options.Add(lineOption);
                                    else
                                        rejected++;
                                }
                                break;
                            case JsonObject itemObject:
                                if (itemObject["choices"] is { } nested)
                                    ParseNode(nested, options, ref rejected);
                                else if (TryCreateFromObject(itemObject, out var objectOption))
                                    options.Add(objectOption);
                                else
                                    rejected++;
                                break;
                            case null:
                                rejected++;
                                break;
                            default:
                                rejected++;
                                break;
                        }
                    }
                    return;
                case JsonObject obj:
                    if (obj["choices"] is { } nestedChoices)
                        ParseNode(nestedChoices, options, ref rejected);
                    else if (TryCreateFromObject(obj, out var objectChoice))
                        options.Add(objectChoice);
                    else
                        rejected++;
                    return;
                default:
                    rejected++;
                    return;
            }
        }

        /// <summary>
        /// Parses a <c>choices</c> string. Besides the documented
        /// <c>id|label|actionType|detail</c> lines, a model may emit one choice
        /// as a block of <c>key: value</c> lines. Those are folded back into a
        /// single choice object instead of becoming several junk options.
        /// </summary>
        private static void ParseChoiceText(string text, List<ChoiceOption> options, ref int rejected)
        {
            // A schema-coerced array/object arrives as its JSON text.
            var trimmed = text.Trim();
            if ((trimmed.StartsWith('[') || trimmed.StartsWith('{'))
                && TryParseJsonNode(trimmed, out var embedded))
            {
                ParseNode(embedded, options, ref rejected);
                return;
            }

            JsonObject? block = null;
            foreach (var rawLine in SplitCombinedEntries(text))
            {
                var fields = new JsonObject();
                if (TryAddChoiceFields(rawLine, fields))
                {
                    block ??= new JsonObject();
                    foreach (var field in fields)
                        block[field.Key] = field.Value?.DeepClone();
                    continue;
                }

                FlushChoiceBlock(ref block, options, ref rejected);
                if (TryParseLine(rawLine, allowLabelOnly: true, out var option))
                    options.Add(option);
                else
                    rejected++;
            }

            FlushChoiceBlock(ref block, options, ref rejected);
        }

        /// <summary>
        /// Collects one or more <c>key: value</c> fields from a line. The fields
        /// may be separated by <c>|</c>, which is how a model often writes a
        /// single choice on one line. Every segment must be a known field;
        /// otherwise the line is not a field block and is parsed as a normal
        /// choice line.
        /// </summary>
        private static bool TryAddChoiceFields(string line, JsonObject fields)
        {
            // At most four fields, so a detail value may itself contain '|'
            // (for example "Goblin|humanoid").
            var segments = line.Split('|', 4);
            var parsed = new List<KeyValuePair<string, string>>(segments.Length);
            foreach (var segment in segments)
            {
                if (!TryReadChoiceField(segment.Trim(), out var key, out var value))
                    return false;
                parsed.Add(new KeyValuePair<string, string>(key, value));
            }

            foreach (var field in parsed)
                fields[field.Key] = field.Value;
            return parsed.Count > 0;
        }

        private static void FlushChoiceBlock(ref JsonObject? block, List<ChoiceOption> options, ref int rejected)
        {
            if (block is null) return;

            if (TryCreateFromObject(block, out var option))
                options.Add(option);
            else
                rejected++;
            block = null;
        }

        /// <summary>
        /// Reads <c>label: Pick lock</c> into a canonical choice field. Only
        /// known field names match, so a label that merely contains a colon is
        /// still parsed as a label.
        /// </summary>
        private static bool TryReadChoiceField(string line, out string key, out string value)
        {
            key = string.Empty;
            value = string.Empty;

            int separator = line.IndexOf(':');
            if (separator <= 0) return false;

            var name = line[..separator].Trim().ToLowerInvariant()
                .Replace("_", string.Empty).Replace("-", string.Empty);
            var canonical = name switch
            {
                "id" or "choiceid" or "key" => "id",
                "label" or "text" or "title" or "name" or "choice" => "label",
                "actiontype" or "type" or "kind" => "actionType",
                "detail" or "details" or "description" or "value" => "detail",
                _ => null
            };
            if (canonical is null) return false;

            key = canonical;
            value = line[(separator + 1)..].Trim();
            return true;
        }

        private static bool TryParseLine(string rawLine, bool allowLabelOnly, out ChoiceOption option)
        {
            option = null!;
            var line = rawLine.Trim();
            if (line.Length == 0) return false;

            var parts = line.Split('|', 4, StringSplitOptions.None);
            if (parts.Length == 1)
            {
                // A bare label is still a usable Story choice, but a whole
                // paragraph is not a label: a real model will sometimes append
                // narration to the choices string, and that must not become a
                // selectable option.
                if (!allowLabelOnly || line.Length > MaxLabelLength) return false;
                return TryCreate(string.Empty, line, null, null, out option);
            }

            string id;
            string label;
            string? actionType;
            string? detail;

            if (parts.Length == 2)
            {
                // "id|label" is the documented two-field shape. Also accept
                // "label|actionType" when the second field is a known type.
                if (TryParseActionType(parts[1], out _) && !TryParseActionType(parts[0], out _))
                {
                    id = string.Empty;
                    label = parts[0];
                    actionType = parts[1];
                }
                else
                {
                    id = parts[0];
                    label = parts[1];
                    actionType = null;
                }
                detail = null;
            }
            else
            {
                id = parts[0];
                label = parts[1];
                actionType = parts[2];
                detail = parts.Length > 3 ? parts[3] : null;
            }

            return TryCreate(id, label, actionType, detail, out option);
        }

        private static bool TryCreate(string id, string label, string? actionType, string? detail, out ChoiceOption option)
        {
            option = null!;
            var trimmedLabel = StoryNarrativeGuard.StripChoicePrefix(label);
            var trimmedId = id?.Trim() ?? string.Empty;

            if (trimmedLabel.Length == 0)
            {
                // Missing label: fall back to the id when it carries text.
                if (trimmedId.Length == 0) return false;
                trimmedLabel = trimmedId;
            }

            if (!TryParseActionType(actionType, out var type))
                return false;

            option = new ChoiceOption(
                trimmedId.Length == 0 ? Guid.NewGuid().ToString("N") : trimmedId,
                trimmedLabel,
                ParseAction(type, detail));
            return true;
        }

        private static bool TryCreateFromObject(JsonObject obj, out ChoiceOption option)
        {
            option = null!;

            var id = ReadString(obj, "id", "choiceId", "choice_id", "key");
            var label = ReadString(obj, "label", "text", "title", "name", "choice");
            var actionType = ReadString(obj, "actionType", "action_type", "type", "kind");
            var detail = ReadString(obj, "detail", "details", "description", "value");

            if (obj["action"] is JsonObject action)
            {
                actionType ??= ReadString(action, "type", "actionType", "kind");
                detail ??= ReadString(action, "detail", "details", "description", "value");
            }

            if (string.IsNullOrWhiteSpace(label))
                return false;

            return TryCreate(id ?? string.Empty, label, actionType, detail, out option);
        }

        private static bool LooksLikeChoiceObject(JsonObject obj)
            => obj.ContainsKey("label") || obj.ContainsKey("text") || obj.ContainsKey("title")
                || obj.ContainsKey("choice") || obj.ContainsKey("actionType");

        private static bool TryParseJsonNode(string text, out JsonNode? node)
        {
            try
            {
                node = JsonNode.Parse(text);
                return node is not null;
            }
            catch (System.Text.Json.JsonException)
            {
                node = null;
                return false;
            }
        }

        private static string? ReadString(JsonObject obj, params string[] keys)
        {
            foreach (var key in keys)
            {
                if (obj[key] is JsonValue value && value.TryGetValue<string>(out var result) && !string.IsNullOrWhiteSpace(result))
                    return result;
            }
            return null;
        }

        private static List<string> ReadStringList(JsonNode? node)
        {
            if (node is not JsonArray array) return [];
            var result = new List<string>(array.Count);
            foreach (var item in array)
            {
                if (item is JsonValue value && value.TryGetValue<string>(out var text))
                    result.Add(text);
                else
                    result.Add(string.Empty);
            }
            return result;
        }

        public static ChoiceOption Parse(string id, string label, string? actionType, string? detail)
        {
            TryCreate(id, label, actionType, detail, out var option);
            return option ?? new ChoiceOption(
                string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id,
                string.IsNullOrWhiteSpace(label) ? "Continue" : label,
                ParseAction(ActionType.Story, detail));
        }

        public static ActionType ParseActionType(string? value)
            => TryParseActionType(value, out var type) ? type : ActionType.Story;

        public static bool TryParseActionType(string? value, out ActionType type)
        {
            type = ActionType.Story;
            if (string.IsNullOrWhiteSpace(value)) return true;

            var normalized = value.Trim();
            if (int.TryParse(normalized, out _)) return false;
            // Enum.TryParse accepts comma-separated names and ORs them; a
            // combination such as "story,battle" can land on a defined value
            // and silently mean something the model did not ask for.
            if (normalized.Contains(',')) return false;
            if (Enum.TryParse<ActionType>(normalized, ignoreCase: true, out var parsed)
                && Enum.IsDefined(parsed))
            {
                type = parsed;
                return true;
            }

            switch (normalized.Replace("_", string.Empty).Replace("-", string.Empty).ToLowerInvariant())
            {
                case "combat":
                case "fight":
                case "attack":
                case "battleaction":
                    type = ActionType.Battle;
                    return true;
                case "skill":
                case "test":
                case "ability":
                case "checkaction":
                    type = ActionType.Check;
                    return true;
                case "dice":
                case "gamble":
                case "reward":
                case "trap":
                case "contest":
                case "chanceaction":
                    type = ActionType.Chance;
                    return true;
                case "market":
                case "store":
                case "trade":
                case "shopaction":
                    type = ActionType.Shop;
                    return true;
                case "finish":
                case "abandon":
                case "quit":
                case "ending":
                case "endadventure":
                    type = ActionType.End;
                    return true;
                case "narrative":
                case "explore":
                case "travel":
                case "move":
                case "go":
                case "continue":
                case "talk":
                case "storyaction":
                    type = ActionType.Story;
                    return true;
                default:
                    return false;
            }
        }

        public static ChoiceAction ParseAction(ActionType type, string? detail)
        {
            return type switch
            {
                ActionType.Check => ParseCheck(detail),
                ActionType.Chance => ParseChance(detail),
                ActionType.Battle => ParseBattle(detail),
                ActionType.Shop => ParseShop(detail),
                ActionType.End => new EndAction(string.IsNullOrWhiteSpace(detail) ? "abandoned" : detail.Trim()),
                _ => new StoryAction(string.IsNullOrWhiteSpace(detail) ? null : detail.Trim())
            };
        }

        private static CheckAction ParseCheck(string? detail)
        {
            var parts = Split(detail);
            var stat = parts.Count > 0 && !string.IsNullOrWhiteSpace(parts[0]) ? parts[0].Trim() : "Skill";
            var difficulty = parts.Count > 1 && int.TryParse(parts[1], out var value) ? value : 9;
            return new CheckAction(stat, difficulty);
        }

        private static ChanceAction ParseChance(string? detail)
        {
            var parts = Split(detail);
            var kind = ChanceKind.Contest;
            var index = 0;
            if (parts.Count > 0 && Enum.TryParse<ChanceKind>(parts[0], ignoreCase: true, out var parsedKind))
            {
                kind = parsedKind;
                index = 1;
            }

            var gameType = parts.Count > index && Enum.TryParse<ChanceGameType>(parts[index], ignoreCase: true, out var type)
                ? type
                : ChanceGameType.OutRollChallenger;
            var target = ParseInt(parts, index + 1, 3);
            var maxRolls = ParseInt(parts, index + 2, 5);
            var stat = parts.Count > index + 3 && !string.IsNullOrWhiteSpace(parts[index + 3]) ? parts[index + 3].Trim() : "Luck";
            var opponent = parts.Count > index + 4 && !string.IsNullOrWhiteSpace(parts[index + 4]) ? parts[index + 4].Trim() : null;
            var opponentBonus = ParseInt(parts, index + 5, 0);
            return new ChanceAction(new ChanceGame(gameType, target, maxRolls, PlayerStat: stat, OpponentName: opponent, OpponentBonus: opponentBonus, Kind: kind));
        }

        private static BattleAction ParseBattle(string? detail)
        {
            var parts = Split(detail);
            var name = parts.Count > 0 && !string.IsNullOrWhiteSpace(parts[0]) ? parts[0].Trim() : "Unknown Foe";
            var enemyType = parts.Count > 1 && !string.IsNullOrWhiteSpace(parts[1]) ? parts[1].Trim() : "humanoid";
            var image = parts.Count > 2 && !string.IsNullOrWhiteSpace(parts[2]) ? parts[2].Trim() : null;
            return new BattleAction(new EnemySpec(name, enemyType, image));
        }

        private static ShopAction ParseShop(string? detail)
        {
            var parts = Split(detail);
            var name = parts.Count > 0 && !string.IsNullOrWhiteSpace(parts[0]) ? parts[0].Trim() : "The Shop";
            var items = new List<ShopItemSpec>();
            if (parts.Count > 1)
            {
                foreach (var entry in parts[1].Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    var separator = entry.LastIndexOf(':');
                    if (separator <= 0) continue;
                    var itemName = entry[..separator].Trim();
                    if (itemName.Length == 0) continue;
                    var cost = int.TryParse(entry[(separator + 1)..].Trim(), out var parsed) ? parsed : 0;
                    items.Add(new ShopItemSpec(itemName, cost));
                }
            }
            return new ShopAction(new ShopSpec(name, items));
        }

        private static List<string> Split(string? detail)
        {
            if (string.IsNullOrWhiteSpace(detail)) return [];
            return [.. detail.Split('|').Select(part => part.Trim())];
        }

        private static int ParseInt(IReadOnlyList<string> parts, int index, int fallback)
        {
            return parts.Count > index && int.TryParse(parts[index], out var value) ? value : fallback;
        }
    }
}
