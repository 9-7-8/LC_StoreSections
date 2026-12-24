// The store page cutter (src/StoreSections/PageMaker.cs) checked outside the game:
//   dotnet run --project tools/pagetest            checks, prints FAIL lines and exits 1 on a problem
//   dotnet run --project tools/pagetest -- show    also prints every page
// The store text is built the way StorePage.cs draws it, from d35-store.txt: the "Store sections" summary line a
// D35 log printed (72 items). A second store adds a section taller than a page, so the "(cont.)" cut is checked too.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using StoreSectionsMod;

static class PageTest
{
    const int Width = 51, Rows = 23, Lead = 3, Budget = Rows - Lead - 4;
    static int fails;

    static void Fail(string what) { fails++; Console.WriteLine("FAIL " + what); }

    static string Store(string summary, int extraTall)
    {
        var sb = new StringBuilder("\n\n\nWelcome to the Company store. \nUse words BUY and INFO on any item. \nOrder tools in bulk by typing a number.\n____________________________\n\n");
        var rnd = new Random(1);
        var secs = summary.Split(" | ").ToList();
        if (extraTall > 0) secs.Insert(3, "BIG TEST: " + string.Join(", ", Enumerable.Range(1, extraTall).Select(i => "Test item " + i)));
        bool first = true;
        foreach (var sec in secs)
        {
            int k = sec.IndexOf(": ");
            string name = sec.Substring(0, k);
            if (!first) sb.Append('\n');
            first = false;
            sb.Append('\n').Append(name == "EXPLOSIVES" ? "EXPLOSIVES & TRAPS" : name).Append(':');
            foreach (var it in sec.Substring(k + 2).Split(", ")) sb.Append("\n* ").Append(it).Append("  //  Price: $").Append(rnd.Next(5, 900));
        }
        sb.Append("\n\nVEHICLES:\n* Company Cruiser  //  Price: $370\n\nSHIP UPGRADES:\n* Loud horn    //    Price: $100\n* Signal Translator    //    Price: $255\n* Teleporter    //    Price: $375\n* Inverse Teleporter    //    Price: $425\n\nThe selection of ship decor rotates per-quota. Be sure to check back next week:\n------------------------------\n");
        for (int i = 0; i < 9; i++) sb.Append("* Decor item number " + i + "  //  Price: $" + (i * 40) + "\n");
        sb.Append("\n\n");
        return sb.ToString();
    }

    /// <summary>The blocks (sections) of the uncut text, by heading, with their item lines.</summary>
    static Dictionary<string, List<string>> Sections(string text)
    {
        var d = new Dictionary<string, List<string>>();
        List<string> cur = null;
        foreach (var l in text.Split('\n'))
        {
            if (l.Trim().Length == 0) { cur = null; continue; }
            if (cur == null && l.EndsWith(":") && l == l.ToUpperInvariant()) { cur = new List<string>(); d[l.TrimEnd(':')] = cur; continue; }
            if (cur == null && l.StartsWith(PageMaker.DecorStart)) { cur = new List<string>(); d["SHIP DECOR"] = cur; continue; }
            if (cur != null && l.StartsWith("* ")) cur.Add(l.TrimEnd());
        }
        return d;
    }

    static void Check(string label, string text, bool show)
    {
        var book = PageMaker.Make(text, Width, Budget);
        if (book == null) { Fail(label + ": not cut into pages"); return; }
        var sections = Sections(text);
        var pagesOf = sections.Keys.ToDictionary(k => k, k => new SortedSet<int>());
        for (int p = 1; p <= book.Count; p++)
        {
            string r = book.Render(p);
            var vis = r.Split('\n');
            int total = vis.Sum(l => PageMaker.Rows(l, Width));
            if (total > Rows) Fail($"{label} page {p}: {total} rows, the screen has {Rows}");
            string footer = book.Footer(p);
            if (footer.Length > Width) Fail($"{label} page {p}: footer wider than the screen");
            if (p > 1 && p < book.Count && !footer.Contains("CTRL+LEFT/RIGHT")) Fail($"{label} page {p}: footer doesn't name the keys: {footer}");
            if (p == 1 && !footer.Contains("CTRL+RIGHT")) Fail($"{label} page 1: footer doesn't name Ctrl+Right");
            if (p == book.Count && !footer.Contains("CTRL+LEFT")) Fail($"{label} last page: footer doesn't name Ctrl+Left");
            if (show) { Console.WriteLine($"===== {label} page {p}: {total} rows"); Console.Write(r.Replace("\n", "|\n")); Console.WriteLine("<typing>"); }
            // which sections this page holds lines of, and each continued piece's heading
            string at = null;
            foreach (var l in book.Pages[p - 1])
            {
                string h = l.EndsWith(":") ? l.Substring(0, l.Length - 1) : null;
                if (h != null && h.EndsWith(" (cont.)")) { h = h.Substring(0, h.Length - 8); if (!sections.ContainsKey(h)) Fail($"{label} page {p}: (cont.) of unknown {h}"); at = h; continue; }
                if (h != null && sections.ContainsKey(h)) { at = h; continue; }
                if (l.StartsWith(PageMaker.DecorStart)) { at = "SHIP DECOR"; continue; }
                if (l.Trim().Length == 0) { at = null; continue; }
                if (at != null && l.StartsWith("* ")) pagesOf[at].Add(p);
                else if (at == null && l.StartsWith("* ")) Fail($"{label} page {p}: an item line with no heading above it: {l}");
            }
        }
        foreach (var kv in sections)
        {
            int rows = PageMaker.Rows(kv.Value, Width) + 1;
            var pages = pagesOf[kv.Key];
            if (pages.Count == 0) { Fail($"{label}: {kv.Key} is on no page"); continue; }
            if (rows <= Budget && pages.Count > 1) Fail($"{label}: {kv.Key} ({rows} rows) fits a page but is cut over pages {string.Join(",", pages)}");
            if (rows > Budget && pages.Count < 2) Fail($"{label}: {kv.Key} is taller than a page but wasn't cut");
            if (pages.Max() - pages.Min() + 1 != pages.Count) Fail($"{label}: {kv.Key} is on pages that aren't in a row");
            // every item line shown exactly once
            var shown = book.Pages.Skip(1).SelectMany(x => x).Where(l => kv.Value.Contains(l)).Count();
            if (shown != kv.Value.Count) Fail($"{label}: {kv.Key} shows {shown} of {kv.Value.Count} lines");
        }
        // a cut section starts at the top of a page
        foreach (var kv in sections)
        {
            if (PageMaker.Rows(kv.Value, Width) + 1 <= Budget) continue;
            int first = pagesOf[kv.Key].Min();
            string top = book.Pages[first - 1].First();
            if (top.TrimEnd(':') != kv.Key) Fail($"{label}: {kv.Key} is cut but doesn't start page {first} (it starts after {top})");
        }
        // the index points at the page each section starts on
        foreach (var e in book.Index)
            if (sections.ContainsKey(e.Title) && pagesOf[e.Title].Min() != e.Page) Fail($"{label}: index says {e.Title} is on page {e.Page}, it starts on {pagesOf[e.Title].Min()}");
        Console.WriteLine($"{label}: {book.Count} pages; " + string.Join(", ", book.Index.Select(e => e.Name + " " + e.Page)));
    }

    static int Main(string[] a)
    {
        bool show = a.Contains("show");
        string dir = AppContext.BaseDirectory;
        string file = Enumerable.Range(0, 6).Select(i => Path.Combine(new[] { dir }.Concat(Enumerable.Repeat("..", i)).Concat(new[] { "d35-store.txt" }).ToArray()))
            .FirstOrDefault(File.Exists) ?? "d35-store.txt";
        string summary = File.ReadAllText(file).Trim();
        Check("D35", Store(summary, 0), show);
        Check("D35+tall", Store(summary, 40), show);
        var b = PageMaker.Make(Store(summary, 0), Width, Budget);
        foreach (var q in new[] { "guns", "weapons", "silver", "upgrades", "decor", "trail", "vehicles" })
            if (b.Find(q) < 2) Fail($"STORE {q.ToUpperInvariant()} finds no page");
        b.Keys = false;
        if (b.Footer(2).Contains("CTRL")) Fail("PageKeys off still names the keys");
        Console.WriteLine(fails == 0 ? "OK: all checks passed" : $"{fails} checks failed");
        return fails == 0 ? 0 : 1;
    }
}
