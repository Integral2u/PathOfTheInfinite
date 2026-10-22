namespace PathOfTheInfinite
{
    public static class EnumExtensions
    {
        // Moves to the next enum value. Wraps around to the first item if at the end.
        public static T Next<T>(this T src) where T : struct, Enum
        {
            T[] arr = (T[])Enum.GetValues(src.GetType());
            int j = Array.IndexOf(arr, src) + 1;
            return (j == arr.Length) ? arr[0] : arr[j];
        }

        // Moves to the previous enum value. Wraps around to the last item if at the beginning.
        public static T Previous<T>(this T src) where T : struct, Enum
        {
            T[] arr = (T[])Enum.GetValues(src.GetType());
            int j = Array.IndexOf(arr, src) - 1;
            return (j < 0) ? arr[^1] : arr[j]; // Uses C# index-from-end operator [^1]
        }
    }
}
