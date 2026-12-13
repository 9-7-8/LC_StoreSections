using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace StoreSectionsMod
{
    /// <summary>The plugin: binds the settings and applies the patches. Sections.cs decides which section each store item
    /// goes in; StorePage.cs draws the store page's item list in those sections. Only the page's text changes: every item
    /// keeps its place in the store's item list, its buy word and its price. Each player's own terminal; nothing is synced,
    /// so a player without the mod just sees the usual list.</summary>
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency("ainavt.lc.lethalconfig", BepInDependency.DependencyFlags.SoftDependency)]
    // only so its slot data is there to read; this mod works without it
    [BepInDependency(Sections.ReservedSlotsGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "nine78.storesections", Name = "Store Sections", Version = "0.2.3";
        internal const string Description = "The terminal store in sections: WEAPONS first, then TOOLS, LIGHTS, UTILITY and FUN, with OTHER last. Buy words, prices and sales work as before.";
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<string> Order, Overrides;

        void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("General", "Enabled", true,
                "On: the store page lists its items in headed sections (WEAPONS, TOOLS, LIGHTS, UTILITY, FUN, OTHER). Off = the game's single list. " +
                "Only the page changes: buy words, prices, sales and the items' order in the game's own item list stay as they are. Each player's own terminal. Takes effect at once.");
            Order = Config.Bind("Sections", "Order", Sections.DefaultOrder,
                "The sections, top to bottom, separated by commas. A section with no items isn't shown. OTHER always comes last, even when it's left out here. " +
                "A section named only in Overrides goes just above OTHER. Takes effect at once.");
            Overrides = Config.Bind("Sections", "Overrides", "",
                "Put items in a section of your choice: \"Item name = SECTION\", separated by commas or semicolons, for example \"Zap gun = TOOLS, Boombox = UTILITY, Rubber chicken = WEAPONS\". " +
                "The item name is the one in the store (case doesn't matter); the section can be one of the usual ones or a new one. These win over the mod's own sorting. Takes effect at once.");
            LethalConfigSupport.TryRegister(Config, Description, Logger, new[] { "General/Enabled", "Sections/Order", "Sections/Overrides" });
            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
#if DEBUG
            SelfTest.Start();
            EndgameTest.Start();
#endif
            Log.LogInfo($"{Name} {Version} loaded{(Enabled.Value ? "" : "; it's turned off in the settings")}");
        }
    }
}
