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
    /// 1. the Sections/Overrides setting ("Item name = SECTION");
    /// 2. WEAPONS when its prefab has one of the game's weapon parts (Shovel, KnifeItem, ShotgunItem, GunAmmo,
    ///    StunGrenadeItem, PatcherTool, or one built on them) or the item is marked a defensive weapon (Item.isDefensiveWeapon);
    /// 3. ReservedItemSlotCore's slots, when installed: items in a "weapons"/"ranged_weapons"/ammo slot are WEAPONS,
    ///    a flashlight slot LIGHTS, a walkie or utility slot UTILITY;
    /// 4. the game's other parts: FlashlightItem LIGHTS; ladder, lockpicker, jetpack, spray paint/weed killer, TZP, key TOOLS;
    ///    walkie-talkie, radar booster, belt bag UTILITY; boombox, whoopie cushion, noisemakers, soccer ball FUN;
    /// 5. words in the names of the prefab's own (modded) parts, split at capitals ("MeleeWeapon", "ZapGun"), weapon words first;
    /// 6. words in the item's name;
    /// 7. OTHER.</summary>
    internal static class Sections
    {
        internal const string Weapons = "WEAPONS", Tools = "TOOLS", Lights = "LIGHTS", Utility = "UTILITY", Fun = "FUN", Other = "OTHER";
        internal const string DefaultOrder = "WEAPONS, TOOLS, LIGHTS, UTILITY, FUN, OTHER";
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
            (Weapons, Set("weapon weapons melee firearm gun guns shotgun rifle pistol revolver glock smg uzi launcher rocket flaregun knife knives sword katana machete blade dagger axe hatchet mace spear hammer sledgehammer crowbar bat club baton shovel grenade grenades shells ammo bullets taser")),
            (Lights, Set("flashlight flashlights light lamp lantern glowstick flare torch headlamp")),
            (Tools, Set("tool tools ladder lockpick lockpicker jetpack spray paint weed killer tzp inhalant key grapple hook zipline wrench drill cart wheelbarrow")),
            (Utility, Set("walkie talkie radio radar booster tracker map scanner detector bag battery batteries defibrillator medkit camera binoculars teleporter storage")),
            (Fun, Set("boombox plush plushie toy horn airhorn ball cushion whoopie music guitar drum")),
        };

        static HashSet<string> Set(string s) => new HashSet<string>(s.Split(' '));

        static IEnumerable<string> NameWords(string s) =>
            Regex.Matches(s ?? "", @"\p{L}+|\p{N}+").Cast<Match>().Select(m => m.Value.ToLowerInvariant());

        /// <summary>"MeleeWeaponItem" → melee, weapon, item; "TZPItem" → tzp, item.</summary>
        static IEnumerable<string> TypeWords(string s) =>
            Regex.Matches(s ?? "", @"\p{Lu}+(?!\p{Ll})|\p{Lu}?\p{Ll}+|\p{N}+").Cast<Match>().Select(m => m.Value.ToLowerInvariant());

        internal static string Normalize(string section) => (section ?? "").Trim().ToUpperInvariant();

        /// <summary>The sections top to bottom: the Order setting, then sections only Overrides names, then OTHER.</summary>
        internal static List<string> OrderList(Dictionary<string, string> overrides)
        {
            var list = new List<string>();
            foreach (var s in (Plugin.Order.Value ?? "").Split(',').Select(Normalize))
                if (s.Length > 0 && s != Other && !list.Contains(s)) list.Add(s);
            foreach (var s in overrides.Values)
                if (s != Other && !list.Contains(s)) list.Add(s);
            foreach (var s in Api.Chosen.Values)
                if (s != Other && !list.Contains(s)) list.Add(s);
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

        internal static string Classify(Item item, Dictionary<string, string> overrides, Dictionary<string, string> reserved)
        {
            if (item == null) return Other;
            string name = (item.itemName ?? "").Trim().ToLowerInvariant();
            if (overrides.TryGetValue(name, out var chosen)) return chosen;
            if (Api.Chosen.TryGetValue(name, out var asked)) return asked;   // another mod's choice (0.1.1)

            var parts = item.spawnPrefab != null ? item.spawnPrefab.GetComponentsInChildren<MonoBehaviour>(true).Where(c => c != null).ToArray() : new MonoBehaviour[0];
            if (item.isDefensiveWeapon || parts.Any(c => WeaponParts.Any(w => w.IsInstanceOfType(c)))) return Weapons;
            if (reserved.TryGetValue(name, out var slot)) return slot;
            foreach (var (part, section) in OtherParts)
                if (parts.Any(c => part.IsInstanceOfType(c))) return section;

            // modded parts: the words in their class names, and their base classes' up to the game's GrabbableObject
            var typeWords = new HashSet<string>();
            foreach (var c in parts)
                for (var t = c.GetType(); t != null && t != typeof(GrabbableObject) && t != typeof(MonoBehaviour); t = t.BaseType)
                {
                    var ns = t.Namespace ?? "";
                    if (ns.StartsWith("Unity") || ns.StartsWith("TMPro")) break;
                    foreach (var w in TypeWords(t.Name)) typeWords.Add(w);
                }
            foreach (var (section, words) in Words)
                if (typeWords.Overlaps(words)) return section;
            var nameWords = new HashSet<string>(NameWords(item.itemName));
            foreach (var (section, words) in Words)
                if (nameWords.Overlaps(words)) return section;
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
