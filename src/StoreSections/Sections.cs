using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx.Bootstrap;
using UnityEngine;

namespace StoreSectionsMod
{
    /// <summary>Which section a store item goes in. In order, the first that applies:
    /// 1. the Sections/Overrides setting ("Item name = SECTION"), then another mod's choice through the Api;
    /// 2. WEAPONS when its prefab has one of the game's weapon parts (Shovel, KnifeItem, ShotgunItem, GunAmmo,
    ///    StunGrenadeItem, PatcherTool, or one built on them) or the item is marked a defensive weapon (Item.isDefensiveWeapon);
    /// 3. ReservedItemSlotCore's slots, when installed: items in a "weapons"/"ranged_weapons"/ammo slot are WEAPONS,
    ///    a flashlight slot LIGHTS, a walkie or utility slot UTILITY;
    /// 4. the game's other parts: FlashlightItem LIGHTS; ladder, lockpicker, jetpack, spray paint/weed killer, TZP, key TOOLS;
    ///    walkie-talkie, radar booster, belt bag UTILITY; boombox, whoopie cushion, noisemakers, soccer ball FUN;
    /// 5. words in the names of the prefab's own (modded) parts, split at capitals ("MeleeWeapon", "ZapGun"), weapon words first;
    /// 6. words in the item's name;
    /// (items known by name, such as Jailbird or Medical Kit, come right after another mod's choice);
    /// 7. OTHER.</summary>
    internal static class Sections
    {
        internal const string Weapons = "WEAPONS", Tools = "TOOLS", Lights = "LIGHTS", Utility = "UTILITY", Fun = "FUN", Other = "OTHER";
        /// <summary>WEAPONS is split in three (the owner, 2026-12-13: 30 weapons in one end-game section was too many).
        /// WEAPONS stays an id other mods and settings can use: what lands there is sorted into the three by its words.</summary>
        internal const string Melee = "MELEE", Guns = "GUNS", Explosives = "EXPLOSIVES", Vehicles = "VEHICLES";
        internal const string DefaultOrder = "MELEE, GUNS, EXPLOSIVES, TOOLS, LIGHTS, UTILITY, FUN, OTHER";
        static readonly string[] WeaponKinds = { Melee, Guns, Explosives };

        static readonly HashSet<string> ExplosiveWords = Set("grenade grenades mine mines landmine landmines bomb bombs explosive explosives dynamite tnt c4 trap traps stasis scare stun flashbang claymore detonator mortar");
        static readonly HashSet<string> GunWords = Set("gun guns shotgun shotguns rifle pistol revolver glock smg uzi launcher rocket flaregun shell shells ammo bullet bullets taser zap ray raygun blaster cannon musket crossbow bow arrow arrows firearm turret");

        /// <summary>Which of MELEE, GUNS and EXPLOSIVES a weapon goes in: words in its name (explosives and traps first,
        /// then guns), then the game's parts (stun grenade: EXPLOSIVES; shotgun, ammo, zap gun: GUNS), then its modded parts'
        /// class-name words; else MELEE.</summary>
        internal static string WeaponKind(string name, Item item = null)
        {
            var words = new HashSet<string>(NameWords(name));
            if (words.Overlaps(ExplosiveWords)) return Explosives;
            if (words.Overlaps(GunWords)) return Guns;
            var parts = PartsOf(item);
            if (parts.StunGrenade) return Explosives;
            if (parts.Gun) return Guns;
            if (parts.TypeWords.Overlaps(ExplosiveWords)) return Explosives;
            if (parts.TypeWords.Overlaps(GunWords)) return Guns;
            return Melee;
        }

        /// <summary>What an item's prefab says about it, read once per item and lobby: listing every part of every store
        /// item's prefab and splitting its class names into words each time the page is drawn is too slow in a big pack.
        /// Read again if the item gets another prefab.</summary>
        sealed class Parts
        {
            public int Prefab;              // the prefab's instance id (0: none)
            public bool Weapon;             // has one of WeaponParts
            public bool StunGrenade, Gun;   // StunGrenadeItem; ShotgunItem, GunAmmo or PatcherTool
            public string Other;            // the section of the first of OtherParts it has, or null
            /// <summary>Modded parts: the words in their class names, and their base classes' up to the game's GrabbableObject.</summary>
            public readonly HashSet<string> TypeWords = new HashSet<string>();
        }

        static readonly Parts NoParts = new Parts();
        static readonly Dictionary<int, Parts> partsOf = new Dictionary<int, Parts>();   // by the item's instance id
        static int partsFor;

        /// <summary>A new terminal is a new lobby: what was read from the prefabs is read again (a mod may have changed them).</summary>
        internal static void NewTerminal(Terminal t)
        {
            int id = t != null ? t.GetInstanceID() : 0;
            if (id == partsFor) return;
            partsFor = id;
            partsOf.Clear();
        }

        static Parts PartsOf(Item item)
        {
            if (item == null) return NoParts;
            int prefab = item.spawnPrefab != null ? item.spawnPrefab.GetInstanceID() : 0;
            if (partsOf.TryGetValue(item.GetInstanceID(), out var p) && p.Prefab == prefab) return p;
            partsOf[item.GetInstanceID()] = p = new Parts { Prefab = prefab };
            if (prefab == 0) return p;
            int other = OtherParts.Length;
            foreach (var c in item.spawnPrefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (c == null) continue;
                foreach (var w in WeaponParts) if (w.IsInstanceOfType(c)) p.Weapon = true;
                if (c is StunGrenadeItem) p.StunGrenade = true;
                if (c is ShotgunItem || c is GunAmmo || c is PatcherTool) p.Gun = true;
                for (int i = 0; i < other; i++) if (OtherParts[i].part.IsInstanceOfType(c)) other = i;
                for (var t = c.GetType(); t != null && t != typeof(GrabbableObject) && t != typeof(MonoBehaviour); t = t.BaseType)
                {
                    var ns = t.Namespace ?? "";
                    if (ns.StartsWith("Unity") || ns.StartsWith("TMPro")) break;
                    foreach (var w in TypeWords(t.Name)) p.TypeWords.Add(w);
                }
            }
            if (other < OtherParts.Length) p.Other = OtherParts[other].section;
            return p;
        }

        static string Split(string section, string name, Item item = null) => section == Weapons ? WeaponKind(name, item) : section;
        internal const string ReservedSlotsGuid = "FlipMods.ReservedItemSlotCore";

        static readonly Type[] WeaponParts = { typeof(Shovel), typeof(KnifeItem), typeof(ShotgunItem), typeof(GunAmmo), typeof(StunGrenadeItem), typeof(PatcherTool) };
        static readonly (Type part, string section)[] OtherParts =
        {
            (typeof(FlashlightItem), Lights),
            (typeof(ExtensionLadderItem), Tools), (typeof(LockPicker), Tools), (typeof(JetpackItem), Tools),
            (typeof(SprayPaintItem), Tools), (typeof(TetraChemicalItem), Tools), (typeof(KeyItem), Tools),
            (typeof(WalkieTalkie), Utility), (typeof(RadarBoosterItem), Utility), (typeof(BeltBagItem), Utility),
            (typeof(BoomboxItem), Fun), (typeof(WhoopieCushionItem), Fun), (typeof(NoisemakerProp), Fun), (typeof(SoccerBallProp), Fun),
        };

        // whole words, lower case; checked in this order, so a "flashlight gun" is a weapon
        static readonly (string section, HashSet<string> words)[] Words =
        {
            (Tools, Set("cutter cutters")),   // before the weapon words (web cutters are a tool)
            (ArmorIfAdded, Set("armor armour armored armoured vest helmet helm kevlar gorget harness plate boots greaves cuirass pauldron bracer bracers")),
            (Weapons, Set("weapon weapons melee firearm gun guns shotgun rifle pistol revolver glock smg uzi launcher rocket flaregun knife knives sword katana machete blade dagger axe hatchet mace spear hammer sledgehammer crowbar bat club baton shovel grenade grenades shells ammo bullets taser pipe pickaxe pincers jailbird whip scythe cleaver nunchucks")),
            (Lights, Set("flashlight flashlights light lamp handlamp lantern glowstick flare torch headlamp")),
            (Tools, Set("tool tools ladder lockpick lockpicker jetpack spray paint weed killer tzp inhalant key grapple hook zipline wrench drill cart wheelbarrow blowtorch welder crowbar controller remote")),
            (Utility, Set("walkie talkie radio radar booster tracker map scanner detector bag battery batteries defibrillator medkit med medic medical bandage bandages heal healing kit injector autoinjector syringe goggles nightvision camera binoculars teleporter tele portable peeper storage amnestics container")),
            (Fun, Set("boombox plush plushie toy horn airhorn ball cushion whoopie music guitar drum phone duck die dice pickle")),
        };

        /// <summary>Store items known by name (lower case); these win over the parts and the words.</summary>
        static readonly Dictionary<string, string> Known = new Dictionary<string, string>
        {
            ["jailbird"] = Weapons,
            ["pincers"] = Weapons,
            ["handlamp"] = Lights,
            ["night vision goggles"] = Utility,
            ["medical kit"] = Utility,
            ["bandages"] = Utility,
            ["productivity autoinjector"] = Utility,
            ["amnestics"] = Utility,
            ["blowtorch"] = Tools,
            ["shift controller"] = Tools,
            ["scp container"] = Utility,
            ["peeper"] = Utility,
            ["portable tele"] = Utility,
            ["advanced portable tele"] = Utility,
            ["duck"] = Fun,
            ["gentle duck"] = Fun,
            ["garfield phone"] = Fun,
            ["pickle on a stick"] = Fun,
            ["emergency die"] = Fun,
        };

        /// <summary>The item name at the start of a store line ("* name  //  Price: $n"), or the line itself.</summary>
        internal static string LineName(string line)
        {
            int end = line.IndexOf("  //  ", StringComparison.Ordinal);
            return line.StartsWith("* ") && end >= 2 ? line.Substring(2, end - 2).Trim() : line;
        }

        /// <summary>Armor goes to an ARMOR section when another mod added one (Company R&amp;D does with Company Armor),
        /// else to UTILITY. Store Sections never adds sections of its own.</summary>
        const string ArmorIfAdded = "ARMOR?";
        static string Resolve(string section) => section != ArmorIfAdded ? section : Api.Added.ContainsKey("ARMOR") ? "ARMOR" : Utility;

        internal static string ByWords(string itemName)
        {
            var nameWords = new HashSet<string>(NameWords(itemName));
            foreach (var (section, words) in Words)
                if (nameWords.Overlaps(words)) return Resolve(section);
            return Other;
        }

        internal static bool KnownName(string itemName) => Known.ContainsKey((itemName ?? "").Trim().ToLowerInvariant());

        static HashSet<string> Set(string s) => new HashSet<string>(s.Split(' '));

        static IEnumerable<string> NameWords(string s) =>
            Regex.Matches(s ?? "", @"\p{L}+|\p{N}+").Cast<Match>().Select(m => m.Value.ToLowerInvariant());

        /// <summary>"MeleeWeaponItem" → melee, weapon, item; "TZPItem" → tzp, item.</summary>
        static IEnumerable<string> TypeWords(string s) =>
            Regex.Matches(s ?? "", @"\p{Lu}+(?!\p{Ll})|\p{Lu}?\p{Ll}+|\p{N}+").Cast<Match>().Select(m => m.Value.ToLowerInvariant());

        internal static string Normalize(string section) => (section ?? "").Trim().ToUpperInvariant();

        /// <summary>A built-in section's place for other mods' order numbers (WEAPONS 100 ... FUN 500, OTHER last); 0 if
        /// it isn't built in.</summary>
        internal static int BuiltInRank(string s) =>
            s == Weapons || s == Melee ? 100 : s == Guns ? 110 : s == Explosives ? 120 : s == Vehicles ? int.MaxValue - 1 : s == Tools ? 200 : s == Lights ? 300 : s == Utility ? 400 : s == Fun ? 500 : s == Other ? int.MaxValue : 0;

        static int Rank(string s) => BuiltInRank(s) != 0 ? BuiltInRank(s) : Api.Added.TryGetValue(s, out var a) ? a.Order : 0;

        /// <summary>The text shown above a section: its own heading if another mod gave one, else the id.</summary>
        internal static string Heading(string s) => s == Explosives ? "EXPLOSIVES & TRAPS" : Api.Added.TryGetValue(s, out var a) ? a.Heading : s;

        /// <summary>The sections top to bottom: the Order setting; then sections other mods added, each put before the
        /// first section with a higher order number; then sections only Overrides or other mods' items name; then OTHER.</summary>
        internal static List<string> OrderList(Dictionary<string, string> overrides)
        {
            var list = new List<string>();
            foreach (var s in (Plugin.Order.Value ?? "").Split(',').Select(Normalize))
            {
                if (s == Weapons) { foreach (var k in WeaponKinds) if (!list.Contains(k)) list.Add(k); continue; }   // an older setting
                if (s.Length > 0 && s != Other && s != Vehicles && !list.Contains(s)) list.Add(s);
            }
            foreach (var k in WeaponKinds)   // left out of the setting: where WEAPONS would be, else first
                if (!list.Contains(k)) { int at = list.FindIndex(x => Rank(x) > Rank(k) && Rank(x) != 0); if (at < 0) list.Add(k); else list.Insert(at, k); }
            foreach (var kv in Api.Added.OrderBy(kv => kv.Value.Order).ThenBy(kv => kv.Value.Seq))
            {
                if (list.Contains(kv.Key)) continue;
                int at = list.FindIndex(x => Rank(x) > kv.Value.Order);
                if (at < 0) list.Add(kv.Key); else list.Insert(at, kv.Key);
            }
            foreach (var s in overrides.Values)
                if (s != Other && s != Weapons && s != Vehicles && !list.Contains(s)) list.Add(s);
            foreach (var s in Api.Chosen.Values)
                if (s != Other && s != Weapons && s != Vehicles && !list.Contains(s)) list.Add(s);
            list.Add(Other);
            return list;
        }

        /// <summary>The Overrides setting as item name (lower case) → section.</summary>
        internal static Dictionary<string, string> ParseOverrides()
        {
            var map = new Dictionary<string, string>();
            foreach (var pair in (Plugin.Overrides.Value ?? "").Split(',', ';'))
            {
                int eq = pair.LastIndexOf('=');
                if (eq <= 0) continue;
                string name = pair.Substring(0, eq).Trim().ToLowerInvariant(), section = Normalize(pair.Substring(eq + 1));
                if (name.Length > 0 && section.Length > 0) map[name] = section;
            }
            return map;
        }

        /// <summary>A line on the store page that names no store item (another mod writes it itself, "* name  //  Price: $n"):
        /// the player's overrides, then other mods' choices, by that name; else OTHER.</summary>
        internal static string ClassifyLine(string line, Dictionary<string, string> overrides)
        {
            int end = line.IndexOf("  //  ", StringComparison.Ordinal);
            if (!line.StartsWith("* ") || end < 2) return Other;
            string shown = LineName(line), name = shown.ToLowerInvariant();
            if (overrides.TryGetValue(name, out var chosen)) return Split(chosen, shown);
            if (Api.Chosen.TryGetValue(name, out var asked)) return Split(asked, shown);
            return Split(Known.TryGetValue(name, out var known) ? known : ByWords(shown), shown);
        }

        /// <summary>For Api.SectionOf: the store's item (or else the game's) with this name, sorted as on the page; a name
        /// the game doesn't know goes by overrides, other mods' choices and the words in it.</summary>
        internal static string ClassifyName(string itemName)
        {
            string name = (itemName ?? "").Trim().ToLowerInvariant();
            if (name.Length == 0) return Other;
            var overrides = ParseOverrides();
            bool Named(Item i) => i != null && (i.itemName ?? "").Trim().ToLowerInvariant() == name;
            var t = UnityEngine.Object.FindObjectOfType<Terminal>();
            var item = t?.buyableItemsList?.FirstOrDefault(Named) ?? StartOfRound.Instance?.allItemsList?.itemsList?.FirstOrDefault(Named);
            if (item != null) return Classify(item, overrides, ReservedSlots());
            if (overrides.TryGetValue(name, out var chosen)) return Split(chosen, itemName);
            if (Api.Chosen.TryGetValue(name, out var asked)) return Split(asked, itemName);
            return Split(Known.TryGetValue(name, out var known) ? known : ByWords(itemName), itemName);
        }

        internal static string Classify(Item item, Dictionary<string, string> overrides, Dictionary<string, string> reserved) =>
            item == null ? Other : Split(ClassifyRaw(item, overrides, reserved), item.itemName, item);

        static string ClassifyRaw(Item item, Dictionary<string, string> overrides, Dictionary<string, string> reserved)
        {
            string name = (item.itemName ?? "").Trim().ToLowerInvariant();
            if (overrides.TryGetValue(name, out var chosen)) return chosen;
            if (Api.Chosen.TryGetValue(name, out var asked)) return asked;   // another mod's choice
            if (Known.TryGetValue(name, out var known)) return known;         // known by name

            var parts = PartsOf(item);
            if (item.isDefensiveWeapon || parts.Weapon) return Weapons;
            if (reserved.TryGetValue(name, out var slot)) return slot;
            if (parts.Other != null) return parts.Other;
            foreach (var (section, words) in Words)
                if (parts.TypeWords.Overlaps(words)) return Resolve(section);
            var nameWords = new HashSet<string>(NameWords(item.itemName));
            foreach (var (section, words) in Words)
                if (nameWords.Overlaps(words)) return Resolve(section);
            return Other;
        }

        /// <summary>Item name (lower case) → section, from ReservedItemSlotCore's slots, read by reflection so it isn't
        /// needed. Its slot list is filled when a lobby is joined, so this is read each time the store page is drawn.</summary>
        internal static Dictionary<string, string> ReservedSlots()
        {
            var map = new Dictionary<string, string>();
            if (!Chainloader.PluginInfos.TryGetValue(ReservedSlotsGuid, out var info) || info.Instance == null) return map;
            try
            {
                var sync = info.Instance.GetType().Assembly.GetType("ReservedItemSlotCore.Networking.SyncManager");
                var slots = sync?.GetField("unlockableReservedItemSlots", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) as IEnumerable;
                if (slots == null) return map;
                foreach (var slot in slots)
                {
                    if (slot == null) continue;
                    var st = slot.GetType();
                    var slotName = (st.GetField("slotName")?.GetValue(slot) as string ?? "").ToLowerInvariant();
                    string section = slotName.Contains("weapon") || slotName.Contains("ammo") ? Weapons
                        : slotName.Contains("flashlight") || slotName.Contains("light") ? Lights
                        : slotName.Contains("walkie") || slotName.Contains("utility") ? Utility
                        : null;
                    if (section == null || !(st.GetField("reservedItemData")?.GetValue(slot) is IDictionary items)) continue;
                    foreach (var key in items.Keys)
                        if (key is string n && n.Trim().Length > 0 && !map.ContainsKey(n.Trim().ToLowerInvariant())) map[n.Trim().ToLowerInvariant()] = section;
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("Couldn't read ReservedItemSlotCore's slots; sorting without them: " + e.Message); }
            return map;
        }
    }
}
