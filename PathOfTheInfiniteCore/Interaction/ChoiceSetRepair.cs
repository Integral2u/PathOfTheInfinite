namespace PathOfTheInfiniteCore.Interaction
{
    /// <summary>
    /// Keeps a presented choice set playable. A pending battle disables options
    /// that cannot resolve it, which can leave every option disabled; these
    /// helpers guarantee at least one usable control instead.
    /// </summary>
    public static class ChoiceSetRepair
    {
        /// <summary>
        /// While a battle is pending, only options that can resolve it stay
        /// enabled. Returns the input unchanged when no battle is pending.
        /// </summary>
        public static List<ChoiceOption> ApplyPendingBattleAvailability(
            List<ChoiceOption> options, BattleAction? pendingBattle)
        {
            if (pendingBattle is null)
                return options;

            return options
                .Select(option => ChoiceRules.For(option.ActionType).CanResolvePendingBattle
                    ? option
                    : option with { Enabled = false })
                .ToList();
        }

        /// <summary>
        /// Guarantees at least one enabled option. A pending battle gets a fight
        /// option for that encounter; otherwise Continue is added or re-enabled.
        /// </summary>
        public static List<ChoiceOption> EnsurePlayable(
            List<ChoiceOption> options, BattleAction? pendingBattle, Action<string>? trace = null)
        {
            if (options.Any(option => option.Enabled))
                return options;

            if (pendingBattle is not null)
            {
                var name = pendingBattle.Enemy?.Name;
                var label = string.IsNullOrWhiteSpace(name) ? "Fight the enemy" : $"Fight {name}";
                options.Insert(0, new ChoiceOption("fight", label, pendingBattle));
                trace?.Invoke("Choice set had no enabled option; added a pending-battle fight option");
                return options;
            }

            var existing = options.FindIndex(option => option.Id == "continue");
            if (existing >= 0)
                options[existing] = options[existing] with { Enabled = true };
            else
                options.Insert(0, new ChoiceOption("continue", "Continue", new StoryAction()));

            trace?.Invoke("Choice set had no enabled option; added Continue");
            return options;
        }

        /// <summary>
        /// Guarantees a real decision. A normal set gets Continue first and
        /// non-combat alternatives after it. A pending battle keeps the fight but
        /// gains a check to avoid it, because story options are inactive while a
        /// battle is pending. Call this after <see cref="EnsurePlayable"/>.
        /// </summary>
        public static List<ChoiceOption> EnsureMinimumChoices(
            List<ChoiceOption> options,
            BattleAction? pendingBattle,
            int minimum = 3,
            Action<string>? trace = null)
        {
            if (pendingBattle is not null)
            {
                options = EnsurePlayable(options, pendingBattle, trace);
                if (options.Count(option => option.Enabled) < 2
                    && !options.Any(option => option.Id == "slip-away"))
                {
                    options.Add(new ChoiceOption("slip-away", "Try to slip away", new CheckAction("Stamina", 9)));
                    trace?.Invoke("Pending-battle choice set repaired with an avoidance check");
                }

                return options;
            }

            var repaired = false;
            if (!options.Any(option => option.ActionType == ActionType.Story
                    && option.Label.Contains("continue", StringComparison.OrdinalIgnoreCase)))
            {
                options.Insert(0, new ChoiceOption("continue", "Continue", new StoryAction()));
                repaired = true;
            }

            foreach (var (id, label) in FallbackAlternatives)
            {
                if (options.Count >= minimum)
                    break;
                if (options.Any(option => string.Equals(option.Label, label, StringComparison.OrdinalIgnoreCase)))
                    continue;
                if (options.Any(option => option.Id == id))
                    continue;

                options.Add(new ChoiceOption(id, label, new StoryAction()));
                repaired = true;
            }

            if (repaired)
                trace?.Invoke($"Choice set repaired to {options.Count} option(s)");

            return options;
        }

        private static readonly (string Id, string Label)[] FallbackAlternatives =
        [
            ("look-around", "Look around carefully"),
            ("press-on", "Press on"),
            ("prepare", "Prepare for what comes next")
        ];
    }
}
