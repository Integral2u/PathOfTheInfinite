using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace PathOfTheInfiniteCore.World
{
    public static class CharacterHelper
    {
        public static string ArchetypeName(CharacterArchetype archetype)
        {
            var name = Enum.GetName(archetype)??string.Empty;
            string cleaned = Regex.Replace(name, @"[_-]", " ");
            return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(CultureInfo.InvariantCulture.TextInfo.ToLower(cleaned));
        }
        public static string[] GetAbilitesFor(CharacterArchetype archetype)
        {
            switch (archetype)
            {
                case CharacterArchetype.BARBARIAN:
                    return ["Force Open", "Smash Through", "Feat of Strength",
                    "Reckless Charge", "Intimidate", "Carry the Weight", "Endure Pain"];

                case CharacterArchetype.KNIGHT:
                    return ["Convince", "Second Wind", "Stand Guard", "Oath of Protection",
                     "Parley Under Banner", "Hold the Line", "Show Mercy", "Perry"];

                case CharacterArchetype.THEIF:
                    return ["Pick Lock", "Stealth", "Hide", "Pocket It",
                    "Forge Documents", "Slip Away", "Read the Room", "Bribe"];

                case CharacterArchetype.WIZARD:
                    return ["Healing", "Confuse", "Wisdom", "Detect Magic",
                    "Decipher Runes", "Illusory Double", "Counterspell", "Enchant Weapon"];

                default:
                    return [];
            }
        }

        public static InventoryItem[] InventoryOptions()
        {
            return [
                // --- Consumables: quick, low-duration buffs ---
                new("Apple",            5,  true,  [new(nameof(CharacterSheet.Health), 1, 0), new(nameof(CharacterSheet.Stamina), 1, 0)]),
                new("Bread",             4,  true,  [new(nameof(CharacterSheet.Stamina), 2, 0)]),
                new("Medicine",         10, true,  [new(nameof(CharacterSheet.Health), 4, 0), new(nameof(CharacterSheet.Stamina), 4, 0)]),
                new("Antidote",         12, true,  [new(nameof(CharacterSheet.Health), 2, 0)]),
                new("Smelling Salts",    8,  true,  [new(nameof(CharacterSheet.Stamina), 3, 0)]),

                // --- Potions: bigger buffs with duration (turns) ---
                new("Potion of Grace",  20, true,  [new(nameof(CharacterSheet.Skill), 4, 10)]),
                new("Potion of Might",  20, true,  [new(nameof(CharacterSheet.Stamina), 4, 10)]),
                new("Potion of Clarity",20, true,  [new(nameof(CharacterSheet.Skill), 2, 15)]),
                new("Potion of Iron Skin", 25, true, [new(nameof(CharacterSheet.Health), 3, 10)]),
                new("Elixir of Vigor",  35, true,  [new(nameof(CharacterSheet.Stamina), 6, 15), new(nameof(CharacterSheet.Health), 2, 15)]),

                // --- Utility / key items: no buffs, not discarded ---
                new("Rope",             10, false, null),
                new("Key",               25, false, null),
                new("Lockpicks",         15, false, null),
                new("Torch",              8,  false, null),
                new("Lantern",           20, false, null),
                new("Grappling Hook",   30, false, null),
                new("Map Fragment",     10,  false, null),
                new("Lucky Coin",        15, false, null)
            ];
        }
        public static Dictionary<string, int> GetDefaultStats(CharacterArchetype archetype, int points)
        {
            switch (archetype)
            {
                case CharacterArchetype.BARBARIAN:
                    return new Dictionary<string, int>()
                    {
                        [nameof(CharacterSheet.Health)] = (int)(0.3f * points),
                        [nameof(CharacterSheet.Skill)] = (int)(0.3f * points),
                        [nameof(CharacterSheet.Stamina)] = (int)(0.3f * points),
                        [nameof(CharacterSheet.Luck)] = (int)(0.10f * points)
                    };
                case CharacterArchetype.KNIGHT:
                    return new Dictionary<string, int>()
                    {
                        [nameof(CharacterSheet.Health)] = (int)(0.28f * points),
                        [nameof(CharacterSheet.Skill)] = (int)(0.32f * points),
                        [nameof(CharacterSheet.Stamina)] = (int)(0.3f * points),
                        [nameof(CharacterSheet.Luck)] = (int)(0.10f * points)
                    };
                case CharacterArchetype.THEIF:
                    return new Dictionary<string, int>()
                    {
                        [nameof(CharacterSheet.Health)] = (int)(0.25f * points),
                        [nameof(CharacterSheet.Skill)] = (int)(0.33f * points),
                        [nameof(CharacterSheet.Stamina)] = (int)(0.25f * points),
                        [nameof(CharacterSheet.Luck)] = (int)(0.17f * points)
                    };
                case CharacterArchetype.WIZARD:
                    return new Dictionary<string, int>()
                    {
                        [nameof(CharacterSheet.Health)] = (int)(0.25f * points),
                        [nameof(CharacterSheet.Skill)] = (int)(0.36f * points),
                        [nameof(CharacterSheet.Stamina)] = (int)(0.19f * points),
                        [nameof(CharacterSheet.Luck)] = (int)(0.20f * points)
                    };
                default:
                    return new Dictionary<string, int>()
                    {
                        [nameof(CharacterSheet.Health)] = (int)(0.25f * points),
                        [nameof(CharacterSheet.Skill)] = (int)(0.25f * points),
                        [nameof(CharacterSheet.Stamina)] = (int)(0.25f * points),
                        [nameof(CharacterSheet.Luck)] = (int)(0.25f * points)
                    };
            }
        }
    }
}
