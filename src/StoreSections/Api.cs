using System.Collections.Generic;
using System.Linq;

namespace StoreSectionsMod
{
    /// <summary>For other mods (0.2.0): add your own store sections, and put your items in yours or in the built-in ones.
    /// Use it as a soft dependency, by reflection, so your mod works without Store Sections:
    /// <code>
    /// // on your plugin class, so Store Sections loads first when it's installed:
    /// // [BepInDependency("nine78.storesections", BepInDependency.DependencyFlags.SoftDependency)]
    /// if (Chainloader.PluginInfos.TryGetValue("nine78.storesections", out var sections) &amp;&amp; sections.Instance != null)
    /// {
    ///     var api = sections.Instance.GetType().Assembly.GetType("StoreSectionsMod.Api");
    ///     AccessTools.Method(api, "AddSection", new[] { typeof(string), typeof(string), typeof(int) })?.Invoke(null, new object[] { "PEGASUS", "PEGASUS", 600 });
    ///     AccessTools.Method(api, "SetSection")?.Invoke(null, new object[] { "Saddlebag", "PEGASUS" });
    /// }
    /// </code>
    /// Don't find the class with AccessTools.TypeByName("StoreSectionsMod.Api") (what this example said up to 0.5.2): it lists
    /// every type of every loaded mod on each call, about 0.4 s at start-up in a pack of 380 mods. Later, outside Awake,
    /// Type.GetType("StoreSectionsMod.Api, StoreSections") is a one-line way to the same class.
    /// Call them whenever you like (Awake is fine). The player's Sections/Overrides setting always wins over both. A section
    /// with no items in the store isn't shown. Names and parameters here won't change.</summary>
    public static class Api
    {
        /// <summary>The built-in sections' ids. OTHER is always last.</summary>
        public const string Weapons = Sections.Weapons, Tools = Sections.Tools, Lights = Sections.Lights,
            Utility = Sections.Utility, Fun = Sections.Fun, Other = Sections.Other;

        /// <summary>0.3.0: WEAPONS is shown as three sections, in this order where WEAPONS was: MELEE (100), GUNS (110) and
        /// EXPLOSIVES (120, headed "EXPLOSIVES &amp; TRAPS"). An item set to <see cref="Weapons"/> still works: it goes in one of
        /// the three by the words in its name (grenade, mine, trap ... EXPLOSIVES; gun, shell, ray ... GUNS; else MELEE).</summary>
        public const string Melee = Sections.Melee, Guns = Sections.Guns, Explosives = Sections.Explosives;

        /// <summary>Where the built-in sections sit for <see cref="AddSection(string, string, int)"/>'s order: WEAPONS 100
        /// (MELEE 100, GUNS 110, EXPLOSIVES 120), TOOLS 200, LIGHTS 300, UTILITY 400, FUN 500, and OTHER always last. 600 (the default) goes after FUN.</summary>
        public const int DefaultOrder = 600;

        internal class Section { public string Heading; public int Order, Seq; }
        internal static readonly Dictionary<string, Section> Added = new Dictionary<string, Section>();
        internal static readonly Dictionary<string, string> Chosen = new Dictionary<string, string>();

        /// <summary>Adds a section, or changes its heading and place if it's there already, so calling it again is fine.
        /// "id" is what <see cref="SetSection"/> and the player's settings call it (case ignored, kept in capitals); "heading"
        /// is the text shown above its items (null = the id); "order" places it among the others: WEAPONS is 100, TOOLS 200,
        /// LIGHTS 300, UTILITY 400, FUN 500 (150 = between WEAPONS and TOOLS), and OTHER is always last. Sections with the same
        /// order go in the order they were added. A player who lists the section in Sections/Order decides its place.
        /// The built-in sections can't be changed.</summary>
        public static void AddSection(string id, string heading, int order)
        {
            var s = Sections.Normalize(id);
            if (s.Length == 0 || Sections.BuiltInRank(s) != 0) return;
            var h = string.IsNullOrWhiteSpace(heading) ? s : heading.Trim();
            if (Added.TryGetValue(s, out var old))
            {
                if (old.Heading == h && old.Order == order) return;
                old.Heading = h; old.Order = order;
            }
            else Added[s] = new Section { Heading = h, Order = order, Seq = Added.Count };
            Plugin.Log.LogInfo($"Section {s} added by another mod (heading \"{h}\", order {order})");
        }

        /// <summary>The same as AddSection(id, id, 600): a section headed by its id, after FUN.</summary>
        public static void AddSection(string id) => AddSection(id, null, DefaultOrder);

        /// <summary>The item with this name, as in the store (case ignored), goes in this section: a built-in one (WEAPONS,
        /// TOOLS, LIGHTS, UTILITY, FUN, OTHER) or one added with AddSection (one that wasn't added is headed by its id and goes
        /// after FUN). It also works for a line another mod adds to the store page itself ("* name  //  Price: $n"), by the
        /// name at its start. Since 0.1.1.</summary>
        public static void SetSection(string itemName, string section)
        {
            string name = (itemName ?? "").Trim().ToLowerInvariant(), s = Sections.Normalize(section);
            if (name.Length == 0 || s.Length == 0) return;
            if (Chosen.TryGetValue(name, out var was) && was == s) return;
            Chosen[name] = s;
            Plugin.Log.LogInfo($"{itemName} is in {s} (asked by another mod)");
        }

        /// <summary>The section this item would be shown in now (the player's overrides, other mods' choices, then this mod's
        /// own sorting by the item's parts and name), by its name as in the store or as the game knows it. An item the game
        /// doesn't know is sorted by the words in its name. Use it to put your item where it naturally fits.</summary>
        public static string SectionOf(string itemName) => Sections.ClassifyName(itemName);

        /// <summary>The section ids, top to bottom, as they are now (empty ones too; OTHER last).</summary>
        public static string[] AllSections() => Sections.OrderList(Sections.ParseOverrides()).ToArray();

        /// <summary>The heading shown for a section id.</summary>
        public static string HeadingOf(string section) => Sections.Heading(Sections.Normalize(section));
    }
}
