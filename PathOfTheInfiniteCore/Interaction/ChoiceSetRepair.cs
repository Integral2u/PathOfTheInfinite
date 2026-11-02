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
    }
}
