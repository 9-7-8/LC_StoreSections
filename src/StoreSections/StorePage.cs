using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;

namespace StoreSectionsMod
{
    /// <summary>The store page in sections. The game fills the page's [buyableItemsList] in Terminal.TextPostProcess with one
    /// line per item, "\n* name  //  Price: $n", plus "   (n% OFF!)" on a sale. This mod lets the game (and any mod that
    /// changes the list while it's drawn, such as LethalLib hiding removed items) write those lines as usual, then moves the
    /// same lines under section headings. So:
    /// - prefix (last): puts a start and an end mark round [buyableItemsList] in the page's text;
    /// - postfix (first): takes the lines between the marks, groups them by section and puts them back, then removes the marks.
    /// Nothing else changes: Terminal.buyableItemsList keeps its order, so buy indexes, buy words, sales and other mods that
    /// refer to items by index all stay as they were, and each line is the game's own line, word for word, so mods that look
    /// for an item's line (No Locked Doors) still find it. A line that names no store item (another mod's) goes in OTHER.</summary>
    [HarmonyPatch]
    internal static class StorePage
    {
        const string Start = "\u0002[storesections]", End = "\u0003[/storesections]";
        static string lastSummary;

        [HarmonyPatch(typeof(Terminal), "TextPostProcess"), HarmonyPrefix, HarmonyPriority(Priority.Last)]
        static void Mark(ref string modifiedDisplayText)
        {
            if (Plugin.Enabled.Value && modifiedDisplayText != null && modifiedDisplayText.Contains("[buyableItemsList]"))
                modifiedDisplayText = modifiedDisplayText.Replace("[buyableItemsList]", Start + "[buyableItemsList]" + End);
        }

        [HarmonyPatch(typeof(Terminal), "TextPostProcess"), HarmonyPostfix, HarmonyPriority(Priority.First)]
        static void Group(Terminal __instance, ref string __result)
        {
            if (__result == null || !__result.Contains(Start)) return;
            int a = __result.IndexOf(Start), b = __result.IndexOf(End, a);
            if (b > a)
            {
                string list = __result.Substring(a + Start.Length, b - a - Start.Length);
                string grouped = list;
                try { grouped = Build(__instance, list); }
                catch (System.Exception e) { Plugin.Log.LogError("Couldn't put the store in sections; it's shown as one list: " + e); }
                __result = __result.Substring(0, a) + grouped + __result.Substring(b + End.Length);
            }
            __result = __result.Replace(Start, "").Replace(End, "");
        }

        static string Build(Terminal t, string list)
        {
            var lines = list.Split('\n').Skip(1).ToList();   // each line starts with "\n"
            if (lines.Count == 0 || !lines.All(l => l.StartsWith("* "))) return list;   // "[No items in stock!]", or not the game's list

            var items = t.buyableItemsList ?? new Item[0];
            var overrides = Sections.ParseOverrides();
            var reserved = Sections.ReservedSlots();
            var order = Sections.OrderList(overrides);
            var bySection = order.ToDictionary(s => s, s => new List<(string line, string item)>());
            var used = new HashSet<int>();
            foreach (var line in lines)
            {
                // the item this line is for: the first unused one whose line starts this way (the longest name wins)
                int found = -1;
                for (int i = 0; i < items.Length; i++)
                    if (!used.Contains(i) && items[i] != null && line.StartsWith("* " + items[i].itemName + "  //  Price: $")
                        && (found < 0 || items[i].itemName.Length > items[found].itemName.Length))
                        found = i;
                string section = Sections.Other;
                if (found >= 0)
                {
                    used.Add(found);
                    section = Sections.Classify(items[found], overrides, reserved);
                }
                if (!bySection.ContainsKey(section)) section = Sections.Other;
                bySection[section].Add((line, found >= 0 ? items[found].itemName : line));
            }

            var sb = new StringBuilder();
            bool first = true;
            foreach (var s in order)
            {
                if (bySection[s].Count == 0) continue;
                if (!first) sb.Append('\n');
                sb.Append('\n').Append(s).Append(':');
                foreach (var (line, _) in bySection[s]) sb.Append('\n').Append(line);
                first = false;
            }

            var summary = string.Join(" | ", order.Where(s => bySection[s].Count > 0).Select(s => $"{s}: {string.Join(", ", bySection[s].Select(x => x.item))}"));
            if (summary != lastSummary)
            {
                lastSummary = summary;
                Plugin.Log.LogInfo($"Store sections ({lines.Count} items): {summary}");
            }
            return sb.ToString();
        }
    }
}
