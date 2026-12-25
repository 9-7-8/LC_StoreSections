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
        public const string Guid = "nine78.storesections", Name = "Store Sections", Version = "0.5.3";
        internal const string Description = "The terminal store in sections: WEAPONS first, then TOOLS, LIGHTS, UTILITY and FUN, with OTHER last. Buy words, prices and sales work as before.";
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled, SmoothScroll, FitLines, StorePages, PageKeys;
        internal static ConfigEntry<int> WheelLines, PageRows;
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
            // 0.4.0: the terminal's wheel and the store's long lines
            WheelLines = Config.Bind("Terminal", "WheelLines", 3, new ConfigDescription(
                "Lines the terminal moves per notch of the mouse wheel, on every page, however long (PageUp and PageDown move a screen). " +
                "A key that types nothing (Shift, Ctrl, Alt, F-keys) no longer throws the page to the bottom. 0 = the game's own scrolling. Takes effect at once.",
                new AcceptableValueRange<int>(0, 12)));
            SmoothScroll = Config.Bind("Terminal", "SmoothScroll", true,
                "On: the page glides to its new place over a few frames. Off: it moves there at once. Takes effect at once.");
            FitLines = Config.Bind("Terminal", "FitLongStoreLines", true,
                "On: a store line too long for the screen is shortened (\" // \" for \"  //  \", then \"$\" for \"Price: $\", then the price on an indented line), " +
                "so its end doesn't wrap to the start of the next line. Only the screen changes. Takes effect when the page is next opened.");
            // 0.5.0: the store in pages that fit the screen
            StorePages = Config.Bind("Terminal", "StorePages", true,
                "On: the store is cut into pages that each fit the screen, so nothing needs scrolling. STORE shows page 1 (the sections and their pages); " +
                "STORE 2, NEXT and PREV turn the pages; STORE GUNS (or any section's name) goes to that section; STORE ALL shows the whole list as one page. " +
                "Buy words work on every page. Off: one long page, as before. Takes effect when the store is next opened.");
            PageRows = Config.Bind("Terminal", "PageRows", 0, new ConfigDescription(
                "Rows of text the screen shows at once, for cutting the store into pages. 0 = worked out from the screen (23 on the game's terminal). " +
                "Lower it if the bottom of a page is cut off, raise it if pages leave room at the bottom. Takes effect when the store is next opened.",
                new AcceptableValueRange<int>(0, 80)));
            // 0.5.1: Ctrl+Left / Ctrl+Right turn the store's pages
            PageKeys = Config.Bind("Terminal", "PageKeys", true,
                "On: Ctrl+Right and Ctrl+Left turn the store's pages (NEXT and PREV still work), and each page's footer says so. " +
                "Arrow keys alone do what they did. Takes effect at once.");
            LethalConfigSupport.TryRegister(Config, Description, Logger, new[] { "General/Enabled", "Sections/Order", "Sections/Overrides", "Terminal/StorePages", "Terminal/PageKeys", "Terminal/PageRows", "Terminal/WheelLines", "Terminal/SmoothScroll", "Terminal/FitLongStoreLines" });
            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
#if DEBUG
            SelfTest.Start();
            EndgameTest.Start();
#endif
            Log.LogInfo($"{Name} {Version} loaded{(Enabled.Value ? "" : "; it's turned off in the settings")}");
        }
    }
}
