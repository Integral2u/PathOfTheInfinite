using PathOfTheInfiniteCore.Interaction;
using PathOfTheInfiniteCore.World;

namespace PathOfTheInfiniteSimulator
{
    public static class SimulationCharacter
    {
        public static CharacterSheet Create(SimulationOptions options, Random rng)
        {
            var archetype = string.IsNullOrWhiteSpace(options.CharacterClass)
                ? Enum.GetValues<CharacterArchetype>()[rng.Next(Enum.GetValues<CharacterArchetype>().Length)]
                : Enum.Parse<CharacterArchetype>(options.CharacterClass, true);

            var sheet = new CharacterSheet
            {
                Level = 0,
                Name = "Sim",
                Class = archetype,
                Gender = Gender.Male,
                Gold = GameLogic.StartingGold,
                EditMode = true
            };

            var stats = CharacterHelper.GetDefaultStats(archetype, GameLogic.InitialPlayerPoints - 5);
            foreach (var (stat, value) in stats)
                sheet.SetStat(stat, value);

            var spent = stats.Values.Sum();
            var remainder = GameLogic.InitialPlayerPoints - spent;
            while (remainder-- > 0)
                AddPoint(sheet, nameof(CharacterSheet.Skill));

            sheet.CommitBaseStats();
            sheet.EditMode = false;

            var abilities = CharacterHelper.GetAbilitesFor(archetype);
            if (abilities.Length > 0) sheet.AddAbility(abilities[0]);
            if (abilities.Length > 1) sheet.AddAbility(abilities[1]);

            return sheet;
        }

        public static void AddBonusPoints(CharacterSheet sheet, int points)
        {
            if (points <= 0) return;

            var stats = new[]
            {
                nameof(CharacterSheet.Health),
                nameof(CharacterSheet.Skill),
                nameof(CharacterSheet.Stamina),
                nameof(CharacterSheet.Luck)
            };

            sheet.EditMode = true;
            for (var i = 0; i < points; i++)
                AddPoint(sheet, stats[i % stats.Length]);
            sheet.CommitBaseStats();
            sheet.EditMode = false;
        }

        public static void AddBonusAbility(CharacterSheet sheet, Random rng)
        {
            var abilities = CharacterHelper.GetAbilitesFor(sheet.Class)
                .Where(ability => !sheet.HasAbility(ability))
                .ToArray();
            if (abilities.Length > 0)
                sheet.AddAbility(abilities[rng.Next(abilities.Length)]);
        }

        private static void AddPoint(CharacterSheet sheet, string stat)
        {
            switch (stat.ToLowerInvariant())
            {
                case "health":
                    sheet.Health++;
                    break;
                case "skill":
                    sheet.Skill++;
                    break;
                case "stamina":
                    sheet.Stamina++;
                    break;
                case "luck":
                    sheet.Luck++;
                    break;
            }
        }
    }
}
