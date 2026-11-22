using System;

namespace SignQuest.Game.DemoTools
{
    /// <summary>The save file a demo jump writes to: never the player's real save.</summary>
    public static class DemoSaveFile
    {
        public const string Default = "save.demo.json";

        /// <summary>
        /// <paramref name="configured"/>, unless it is blank or the game's own save file (then <see cref="Default"/>,
        /// <paramref name="replaced"/> = true).
        /// </summary>
        public static string Resolve(string configured, out bool replaced)
        {
            string name = configured?.Trim();
            replaced = string.IsNullOrEmpty(name) || string.Equals(name, Game.DefaultSaveFile, StringComparison.OrdinalIgnoreCase);
            return replaced ? Default : name;
        }
    }
}
