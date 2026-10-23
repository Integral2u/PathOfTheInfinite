namespace PathOfTheInfiniteCore.Interaction
{
    public static class ChoiceOptionParser
    {
        public static List<ChoiceOption> ParseMany(
            IReadOnlyList<string> ids,
            IReadOnlyList<string> labels,
            IReadOnlyList<string> actionTypes,
            IReadOnlyList<string>? details = null)
        {
            var count = new[] { ids.Count, labels.Count, actionTypes.Count }.Min();
            var result = new List<ChoiceOption>(count);
            for (var i = 0; i < count; i++)
            {
                string? detail = details is not null && i < details.Count ? details[i] : null;
                result.Add(Parse(ids[i], labels[i], actionTypes[i], detail));
            }
            return result;
        }

        public static ChoiceOption Parse(string id, string label, string? actionType, string? detail)
        {
            var type = ParseActionType(actionType);
            return new ChoiceOption(
                string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id,
                string.IsNullOrWhiteSpace(label) ? "Continue" : label,
                ParseAction(type, detail));
        }

        public static ActionType ParseActionType(string? value)
        {
            return Enum.TryParse<ActionType>(value, ignoreCase: true, out var type)
                ? type
                : ActionType.Story;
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
            int? stamina = parts.Count > 2 && int.TryParse(parts[2], out var s) ? s : null;
            int? skill = parts.Count > 3 && int.TryParse(parts[3], out var k) ? k : null;
            var image = parts.Count > 4 && !string.IsNullOrWhiteSpace(parts[4]) ? parts[4].Trim() : null;
            return new BattleAction(new EnemySpec(name, enemyType, stamina, skill, image));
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
