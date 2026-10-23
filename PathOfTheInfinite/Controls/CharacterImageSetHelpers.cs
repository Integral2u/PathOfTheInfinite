using PathOfTheInfiniteCore.World;
using SharpMind.Core;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Media.Imaging;

namespace PathOfTheInfinite.Controls
{
    public enum CharacterImageSetViews
    {
        Profile, Attack, Front
    }
    public static class CharacterImageSetHelpers
    {
        public static int GetVariantCount(CharacterArchetype archetype, Gender gender)
        {
            return archetype switch
            {
                CharacterArchetype.BARBARIAN => gender == Gender.Male ? 3 : 5,
                CharacterArchetype.KNIGHT => gender == Gender.Male ? 2 : 3,
                CharacterArchetype.THEIF => 2,
                CharacterArchetype.WIZARD => 1,
                _ => 0,
            };
        }
        public static int GetVariantCount(CharacterSheet sheet) => GetVariantCount(sheet.Class, sheet.Gender);

        public static Dictionary<CharacterImageSetViews, BitmapImage> GetImageSet(CharacterSheet sheet)
        {
            var count = GetVariantCount(sheet);
            if (count <= 0) return [];

            var mf = sheet.Gender == Gender.Male ? "M" : "F";
            var v = Math.Clamp(sheet.ImageSetVariant, 1, count);
            switch (sheet.Class)
            {
                case CharacterArchetype.BARBARIAN:
                    return new()
                    {
                        [CharacterImageSetViews.Profile] = new BitmapImage(new Uri($"/Assets/Profiles/B{mf}_{v}_Profile.png", UriKind.Relative)),
                        [CharacterImageSetViews.Front] = new BitmapImage(new Uri($"/Assets/Profiles/B{mf}_{v}_Front.png", UriKind.Relative)),
                        [CharacterImageSetViews.Attack] = new BitmapImage(new Uri($"/Assets/Profiles/B{mf}_{v}_Attack.png", UriKind.Relative)),
                    };
                case CharacterArchetype.KNIGHT:
                    return new()
                    {
                        [CharacterImageSetViews.Profile] = new BitmapImage(new Uri($"/Assets/Profiles/K{mf}_{v}_Profile.png", UriKind.Relative)),
                        [CharacterImageSetViews.Front] = new BitmapImage(new Uri($"/Assets/Profiles/K{mf}_{v}_Front.png", UriKind.Relative)),
                        [CharacterImageSetViews.Attack] = new BitmapImage(new Uri($"/Assets/Profiles/K{mf}_{v}_Attack.png", UriKind.Relative)),
                    };
                case CharacterArchetype.THEIF:
                    return new()
                    {
                        [CharacterImageSetViews.Profile] = new BitmapImage(new Uri($"/Assets/Profiles/T{mf}_{v}_Profile.png", UriKind.Relative)),
                        [CharacterImageSetViews.Front] = new BitmapImage(new Uri($"/Assets/Profiles/T{mf}_{v}_Front.png", UriKind.Relative)),
                        [CharacterImageSetViews.Attack] = new BitmapImage(new Uri($"/Assets/Profiles/T{mf}_{v}_Attack.png", UriKind.Relative)),
                    };
                case CharacterArchetype.WIZARD:
                    {
                        return  new()
                        {
                            [CharacterImageSetViews.Profile] = new BitmapImage(new Uri($"/Assets/Profiles/W{mf}_{v}_Profile.png", UriKind.Relative)),
                            [CharacterImageSetViews.Front] = new BitmapImage(new Uri($"/Assets/Profiles/W{mf}_{v}_Front.png", UriKind.Relative)),
                            [CharacterImageSetViews.Attack] = new BitmapImage(new Uri($"/Assets/Profiles/W{mf}_{v}_Attack.png", UriKind.Relative)),                            
                        };
                    }
                default: return [];
            }
        }
    }
}
