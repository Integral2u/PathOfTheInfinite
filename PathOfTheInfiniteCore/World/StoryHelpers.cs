using System;
using System.Collections.Generic;
using System.Text;

namespace PathOfTheInfiniteCore.World
{
    public static class StoryHelpers
    {
        private static readonly int[] Values = { 1000, 900, 500, 400, 100, 90, 50, 40, 10, 9, 5, 4, 1 };
        private static readonly string[] Symbols = { "M", "CM", "D", "CD", "C", "XC", "L", "XL", "X", "IX", "V", "IV", "I" };

        public static string IntToRoman(int num)
        {
            if (num <= 0 || num > 3999) return "∞";
            StringBuilder sb = new();
            // Loop through the values from largest to smallest
            for (int i = 0; i < Values.Length; i++)
            {
                // Repeat the symbol while the number is larger than or equal to the current value
                while (num >= Values[i])
                {
                    sb.Append(Symbols[i]);
                    num -= Values[i];
                }
            }
            return sb.ToString();
        }
    }
}
