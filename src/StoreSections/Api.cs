using System.Collections.Generic;

namespace StoreSectionsMod
{
    /// <summary>For other mods: put a store item in a section of your choice (0.1.1; first used by Silver Bars for SILVER BARS). The
    /// player's Sections/Overrides setting still wins. A section that isn't in Sections/Order goes after those, above OTHER. Soft use:
    /// <c>AccessTools.Method(AccessTools.TypeByName("StoreSectionsMod.Api"), "SetSection")?.Invoke(null, new object[] { "Silver bar $1", "SILVER BARS" })</c>.</summary>
    public static class Api
    {
        internal static readonly Dictionary<string, string> Chosen = new Dictionary<string, string>();

        /// <summary>The item with this name (as in the store, case ignored) goes in this section (case ignored, shown in capitals).</summary>
        public static void SetSection(string itemName, string section)
        {
            string name = (itemName ?? "").Trim().ToLowerInvariant(), s = Sections.Normalize(section);
            if (name.Length == 0 || s.Length == 0) return;
            Chosen[name] = s;
            Plugin.Log.LogInfo($"{itemName} is in {s} (asked by another mod)");
        }
    }
}
