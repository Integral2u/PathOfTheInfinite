using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace PathOfTheInfiniteCore
{
    /// <summary>
    /// Provides file paths, shares some logic with Sharpmind for storage of models.
    /// </summary>
    public static class AppPaths
    {
        public static readonly string AppName = "PathOfTheInfinite";
        public static string GetUserBase()
        {
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return string.IsNullOrEmpty(profile)
                ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                : profile;
        }
        public static string GetAppBase()
        {
            var profile = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return string.IsNullOrEmpty(profile)
                ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                : profile;
        }
        public static string PathOfTheInfiniteRoot => Path.Combine(GetUserBase(), AppName);
        public static string SharpMindRoot => Path.Combine(GetUserBase(), "SharpMind");
        public static string Models => Path.Combine(SharpMindRoot, "Models");

        public static string SettingsFilePath => Path.Combine(PathOfTheInfiniteRoot, $"{nameof(AppSettings)}.json");
        public static string SaveFolderPath => Path.Combine(PathOfTheInfiniteRoot, "SaveGame");

        public static void EnsureCreated()
        {
            Directory.CreateDirectory(PathOfTheInfiniteRoot);
            Directory.CreateDirectory(SaveFolderPath);
            Directory.CreateDirectory(SharpMindRoot);
            Directory.CreateDirectory(Models);
        }
    }
}
