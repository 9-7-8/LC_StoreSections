using System;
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
    /// for an item's line (No Locked Doors) still find it. A line that names no store item (another mod's) goes where that mod asked through the Api, else in OTHER.</summary>
    [HarmonyPatch]
    internal static class StorePage
    {
        const string Start = "\u0002[storesections]", End = "\u0003[/storesections]";
        const string VStart = "\u0002[storesections-vehicles]", VEnd = "\u0003[/storesections-vehicles]";
        internal const string ItemsToken = "[buyableItemsList]";
        const string VehiclesToken = "[buyableVehiclesList]";
        const string PriceMark = "  //  Price: $";
        static string lastSummary;

        /// <summary>Before the game fills the page in (last, so lines other mods add in their prefixes are inside the marks).</summary>
        [HarmonyPatch(typeof(Terminal), nameof(Terminal.TextPostProcess)), HarmonyPrefix, HarmonyPriority(Priority.Last)]
        static void Mark(ref string modifiedDisplayText)
        {
            const string token = ItemsToken;
            if (!Plugin.Enabled.Value || modifiedDisplayText == null) return;
            // the game's vehicle lines (the Cruiser) are marked too, to go under a VEHICLES heading of their own
            modifiedDisplayText = modifiedDisplayText.Replace(VehiclesToken, VStart + VehiclesToken + VEnd);
            int at = modifiedDisplayText.IndexOf(token, StringComparison.Ordinal);
            if (at < 0) return;
            int stop = AddedLinesEnd(modifiedDisplayText, at + token.Length);
            modifiedDisplayText = modifiedDisplayText.Substring(0, at) + Start + modifiedDisplayText.Substring(at, stop - at) + End
                + modifiedDisplayText.Substring(stop).Replace(token, Start + token + End);
        }

        /// <summary>Store lines another mod put straight after [buyableItemsList] before this runs (Company R&amp;D's
        /// gear, Pegasus's hay), with at most one blank line before each mod's, are sorted with the game's lines too. Where they end.</summary>
        static int AddedLinesEnd(string text, int from)
        {
            int j = from, end = from;
            while (true)
            {
                int i = text.Length > j + 3 && text[j] == '\n' && text[j + 1] == '\n' && text[j + 2] == '*' ? j + 1 : j;   // one blank line between mods' lines
                if (!(text.Length > i + 2 && text[i] == '\n' && text[i + 1] == '*' && text[i + 2] == ' ')) break;
                j = i;
                int k = text.IndexOf('\n', j + 1);
                if (k < 0) k = text.Length;
                if (text.IndexOf(PriceMark, j, k - j, StringComparison.Ordinal) < 0) break;
                end = j = k;
            }
            return end;
        }

        /// <summary>Right after the game wrote the item lines (first, so every other mod's postfix sees the grouped page).</summary>
        [HarmonyPatch(typeof(Terminal), nameof(Terminal.TextPostProcess)), HarmonyPostfix, HarmonyPriority(Priority.First)]
        static void Group(Terminal __instance, ref string __result)
        {
            if (__result == null) return;
            var vehicles = TakeVehicles(ref __result);
            if (!__result.Contains(Start))
            {
                if (vehicles.Count > 0) Plugin.Log.LogDebug("Vehicles with no item list on the page");
                return;
            }
            int a = __result.IndexOf(Start), b = __result.IndexOf(End, a);
            if (b > a)
            {
                string list = __result.Substring(a + Start.Length, b - a - Start.Length);
                string grouped = list;
                try { grouped = Build(__instance, list); }
                catch (Exception e) { Plugin.Log.LogError("Couldn't put the store in sections; it's shown as one list: " + e); }
                if (vehicles.Count > 0) grouped = grouped.TrimEnd('\n') + "\n\n" + Sections.Vehicles + ":\n" + string.Join("\n", vehicles);
                __result = __result.Substring(0, a) + grouped + __result.Substring(b + End.Length);
            }
            __result = __result.Replace(Start, "").Replace(End, "");
        }

        /// <summary>The vehicle lines, taken out of the place the game puts them (with the blank line before them, and a
        /// "VEHICLES:" line if the page has one) to go after the item sections under VEHICLES. Elsewhere other mods' blocks
        /// (LCGoldScrapMod's gold store) came between, and the Cruiser looked like part of theirs. With no vehicle lines
        /// ("[No items in stock!]") the text stays as the game wrote it; on a page with no item list they get the heading in place.</summary>
        static List<string> TakeVehicles(ref string text)
        {
            var lines = new List<string>();
            int a = text.IndexOf(VStart, StringComparison.Ordinal);
            int b = a >= 0 ? text.IndexOf(VEnd, a, StringComparison.Ordinal) : -1;
            if (a < 0 || b < 0) { text = text.Replace(VStart, "").Replace(VEnd, ""); return lines; }
            string inside = text.Substring(a + VStart.Length, b - a - VStart.Length);
            lines.AddRange(inside.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.StartsWith("* ")));
            if (lines.Count == 0 || !text.Contains(Start))
            {
                string kept = lines.Count == 0 ? inside : "\n" + Sections.Vehicles + ":" + inside;
                if (lines.Count > 0 && text.Substring(0, a).TrimEnd().EndsWith(Sections.Vehicles + ":", StringComparison.OrdinalIgnoreCase)) kept = inside;
                text = text.Substring(0, a) + kept + text.Substring(b + VEnd.Length);
                lines.Clear();
                return lines;
            }
            string before = text.Substring(0, a), after = text.Substring(b + VEnd.Length);
            var trimmed = before.TrimEnd('\n', '\r', ' ');
            if (trimmed.EndsWith(Sections.Vehicles + ":", StringComparison.OrdinalIgnoreCase))
                before = trimmed.Substring(0, trimmed.Length - Sections.Vehicles.Length - 1);
            before = before.TrimEnd('\n', '\r', ' ');
            text = before + (after.StartsWith("\n") ? "" : "\n") + after;
            return lines;
        }

        static string Build(Terminal t, string list)
        {
            var lines = list.Split('\n').Skip(1).Where(l => l.Length > 0).ToList();   // each line starts with "\n"; other mods' may follow a blank one
            if (lines.Count == 0 || !lines.All(l => l.StartsWith("* "))) return list;   // "[No items in stock!]", or not the game's list

            var items = t.buyableItemsList ?? Array.Empty<Item>();
            Sections.NewTerminal(t);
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
                    if (!used.Contains(i) && items[i] != null && line.StartsWith("* " + items[i].itemName + PriceMark)
                        && (found < 0 || items[i].itemName.Length > items[found].itemName.Length))
                        found = i;
                string section = Sections.ClassifyLine(line, overrides);
                if (found >= 0)
                {
                    used.Add(found);
                    section = Sections.Classify(items[found], overrides, reserved);
                }
                if (!bySection.ContainsKey(section)) section = Sections.Other;
                bySection[section].Add((line, found >= 0 ? items[found].itemName : Sections.LineName(line)));
            }

            var sb = new StringBuilder();
            bool first = true;
            foreach (var s in order)
            {
                if (bySection[s].Count == 0) continue;
                if (!first) sb.Append('\n');
                sb.Append('\n').Append(Sections.Heading(s)).Append(':');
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
