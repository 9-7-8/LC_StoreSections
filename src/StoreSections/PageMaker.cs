using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace StoreSectionsMod
{
    /// <summary>0.5.0: the store page cut into pages that each fit the terminal's screen, without scrolling. Plain text in,
    /// plain text out (no Unity here), so it can be checked outside the game.
    /// The page's text is read as blocks split at blank lines: the game's header ("Welcome to the Company store ...
    /// ____"), then each section ("MELEE:" and its lines), the ship upgrades, VEHICLES, the decor list, and any block
    /// another mod adds. Blocks are never cut unless one alone is taller than a page; then it starts a page and goes on as "NAME (cont.):".
    /// Page 1 is the header and an index of the sections with their page numbers. Lines are counted as the screen shows
    /// them: a line longer than the screen's width is counted once per row it wraps onto (the game wraps at spaces).</summary>
    internal sealed class StoreBook
    {
        internal int Lead;   // the blank lines the game puts above every page (under the credits)
        internal readonly List<List<string>> Pages = new List<List<string>>();
        internal readonly List<Entry> Index = new List<Entry>();
        internal int Width, Budget;
        internal bool Keys = true;   // 0.5.1: the footer names Ctrl+Left / Ctrl+Right
        internal int Count => Pages.Count;

        internal sealed class Entry
        {
            internal string Title, Name;
            internal string[] Words;
            internal int Page;
        }

        /// <summary>The text for page <paramref name="page"/> (1-based): the game's blank lines, the page, a blank line,
        /// the footer with the commands, and a blank line above the line being typed.</summary>
        internal string Render(int page)
        {
            page = Math.Max(1, Math.Min(Count, page));
            var sb = new StringBuilder();
            sb.Append('\n', Lead);
            sb.Append(string.Join("\n", Pages[page - 1]));
            sb.Append("\n\n").Append(Footer(page)).Append("\n\n");
            return sb.ToString();
        }

        /// <summary>0.5.1: the footer names the page keys (the owner: "put on the page somewhere these keybinds"). Plain
        /// ASCII: the terminal's font may not have arrow glyphs. The longest version that fits the screen's width.</summary>
        internal string Footer(int page)
        {
            string at = $"Page {page}/{Count}.";
            string[] tries;
            if (Keys)
                tries = page == 1
                    ? new[] { $"{at} CTRL+RIGHT or NEXT: page 2. STORE ALL: one list.", $"{at} CTRL+RIGHT or NEXT: page 2.", $"{at} CTRL+RIGHT: page 2.", at }
                    : page == Count
                        ? new[] { $"{at} CTRL+LEFT or PREV: back. STORE: sections.", $"{at} CTRL+LEFT: back. STORE: sections.", $"{at} CTRL+LEFT: back.", at }
                        : new[] { $"{at} CTRL+LEFT/RIGHT: flip. STORE: sections.", $"{at} CTRL+LEFT/RIGHT: flip.", $"{at} CTRL+ARROWS.", at };
            else
                tries = page == 1
                    ? new[] { $"{at} NEXT: page 2. STORE ALL: one long list.", $"{at} NEXT: page 2. STORE ALL: one list.", $"{at} NEXT: page 2.", at }
                    : page == Count
                        ? new[] { $"{at} PREV, or STORE for the sections.", $"{at} PREV, STORE: sections.", $"{at} PREV.", at }
                        : new[] { $"{at} NEXT, PREV, or STORE for the sections.", $"{at} NEXT, PREV, STORE: sections.", $"{at} NEXT, PREV.", at };
            return tries.FirstOrDefault(s => s.Length <= Width) ?? at;
        }

        /// <summary>The page a section starts on, from what the player typed after STORE ("guns", "silver bars",
        /// "upgrades", "weapons"); 0 if no section matches. Whole words beat the start of a word; the first section wins a tie.</summary>
        internal int Find(string query)
        {
            var q = PageMaker.Words(query);
            if (q.Length == 0) return 0;
            string joined = string.Join(" ", q);
            if (PageMaker.Aliases.TryGetValue(joined, out var alias)) q = PageMaker.Words(alias);
            Entry best = null;
            int bestScore = 0;
            foreach (var e in Index)
            {
                int score = 0;
                if (string.Join(" ", e.Words) == string.Join(" ", q)) score = 4;
                else if (q.All(w => e.Words.Contains(w))) score = 3;
                else if (q.All(w => w.Length >= 3 && e.Words.Any(x => x.StartsWith(w, StringComparison.Ordinal)))) score = 2;
                if (score > bestScore) { best = e; bestScore = score; }
            }
            return best?.Page ?? 0;
        }
    }

    internal static class PageMaker
    {
        static readonly Regex Tag = new Regex("<[^>]*>");
        static readonly Regex Heading = new Regex(@"^[A-Z0-9][A-Z0-9 &'\-\.!/+]*:$");
        internal const string DecorStart = "The selection of ship decor";

        /// <summary>Names the player may type that aren't a heading's words.</summary>
        internal static readonly Dictionary<string, string> Aliases = new Dictionary<string, string>
        {
            { "weapons", "melee" }, { "weapon", "melee" }, { "melees", "melee" }, { "gun", "guns" },
            { "explosive", "explosives" }, { "traps", "explosives" }, { "trap", "explosives" },
            { "tool", "tools" }, { "light", "lights" }, { "flashlights", "lights" }, { "flashlight", "lights" },
            { "decorations", "decor" }, { "decoration", "decor" }, { "furniture", "decor" }, { "suits", "decor" },
            { "upgrade", "upgrades" }, { "ship upgrade", "upgrades" },
            { "vehicle", "vehicles" }, { "cruiser", "vehicles" }, { "car", "vehicles" }, { "cars", "vehicles" },
            { "misc", "other" }, { "others", "other" },
        };

        internal static string Plain(string s) => Tag.Replace(s ?? "", "");

        internal static string[] Words(string s) =>
            Regex.Split((s ?? "").ToLowerInvariant(), "[^a-z0-9]+").Where(w => w.Length > 0).ToArray();

        /// <summary>The rows a line takes on a screen <paramref name="width"/> characters wide (the font is monospaced):
        /// broken at the last space that fits, or mid-word when a word is longer than the screen.</summary>
        internal static int Rows(string line, int width)
        {
            string s = Plain(line).TrimEnd();
            if (s.Length <= width) return 1;
            int rows = 0, i = 0;
            while (i < s.Length)
            {
                rows++;
                if (s.Length - i <= width) break;
                int cut = s.LastIndexOf(' ', i + width, width);   // a space at i+width ends this row
                if (cut > i) { i = cut + 1; while (i < s.Length && s[i] == ' ') i++; }
                else i += width;
            }
            return Math.Max(1, rows);
        }

        internal static int Rows(IEnumerable<string> lines, int width) => lines.Sum(l => Rows(l, width));

        static bool Blank(string l) => Plain(l).Trim().Length == 0;

        /// <summary>A block's name for the index: its heading without the colon, "SHIP DECOR" for the game's decor list.</summary>
        internal static string TitleOf(List<string> block)
        {
            string first = Plain(block[0]).Trim();
            if (first.StartsWith(DecorStart, StringComparison.OrdinalIgnoreCase)) return "SHIP DECOR";
            if (Heading.IsMatch(first)) return first.Substring(0, first.Length - 1).Trim();
            return null;
        }

        /// <summary>The lines that head a block (kept at the top of its first piece): the heading, and for the decor
        /// list also its dashes.</summary>
        static int HeadLines(List<string> block, string title)
        {
            if (title == null) return 0;
            if (block.Count > 1 && Plain(block[1]).Trim().Trim('-', '_').Length == 0 && Plain(block[1]).Trim().Length > 0) return 2;
            return 1;
        }

        /// <summary>The page cut into pages. <paramref name="budget"/> is the rows a page's own lines may use (the footer
        /// and the blank line above it are extra). Null when the whole page already fits on one screen.</summary>
        internal static StoreBook Make(string text, int width, int budget)
        {
            if (text == null || width < 20 || budget < 6) return null;
            int lead = 0;
            while (lead < text.Length && (text[lead] == '\n' || text[lead] == '\r')) lead++;
            var lines = text.Substring(lead).Replace("\r", "").TrimEnd('\n', ' ').Split('\n').ToList();
            int leadLines = text.Substring(0, lead).Count(c => c == '\n');
            if (Rows(lines, width) <= budget + 2) return null;   // it fits as it is (+2: no footer needed)

            var blocks = new List<List<string>>();
            var cur = new List<string>();
            foreach (var l in lines)
            {
                if (Blank(l)) { if (cur.Count > 0) { blocks.Add(cur); cur = new List<string>(); } }
                else cur.Add(l.TrimEnd());
            }
            if (cur.Count > 0) blocks.Add(cur);
            if (blocks.Count == 0) return null;

            List<string> preamble = null;
            if (blocks.Count > 1 && TitleOf(blocks[0]) == null && !blocks[0].Any(l => Plain(l).TrimStart().StartsWith("* ")))
            {
                preamble = blocks[0];
                blocks.RemoveAt(0);
            }

            var book = new StoreBook { Lead = leadLines, Width = width, Budget = budget };
            var titled = blocks.Select(TitleOf).ToList();
            int cols = width >= 51 ? 3 : width >= 34 ? 2 : 1;
            int entries = titled.Count(t => t != null);
            int indexRows = 1 + (entries + cols - 1) / cols;
            bool preambleOnIndex = preamble != null && Rows(preamble, width) + 1 + indexRows <= budget;
            if (preamble != null && !preambleOnIndex) { blocks.Insert(0, preamble); titled.Insert(0, null); }

            // pages 2 .. n
            var pages = new List<List<string>>();
            var page = new List<string>();
            int used = 0;
            for (int b = 0; b < blocks.Count; b++)
            {
                var block = blocks[b];
                string title = titled[b];
                bool firstPiece = true;
                // 0.5.1: a page break falls only between blocks. A block that fits on a page but not on the rest of this one
                // starts the next page; a block taller than a whole page starts on a fresh page too, and only it is cut.
                bool tall = Rows(block, width) > budget;
                foreach (var piece in Pieces(block, title, width, budget))
                {
                    int h = Rows(piece, width);
                    if (used > 0 && (used + 1 + h > budget || (tall && firstPiece))) { pages.Add(page); page = new List<string>(); used = 0; }
                    if (used > 0) { page.Add(""); used++; }
                    page.AddRange(piece);
                    used += h;
                    if (firstPiece && title != null)
                        book.Index.Add(new StoreBook.Entry { Title = title, Words = Words(title), Page = pages.Count + 2 });
                    firstPiece = false;
                }
            }
            if (page.Count > 0) pages.Add(page);

            // page 1: the header and the index
            var index = new List<string>();
            if (preambleOnIndex) { index.AddRange(preamble); index.Add(""); }
            index.Add(entries > 0 ? "SECTIONS (type STORE and a name or a page):" : "Type NEXT for the store's items.");
            if (Plain(index[index.Count - 1]).Length > width) index[index.Count - 1] = "SECTIONS (STORE + name or page):";
            NameEntries(book.Index);
            int cell = width / cols;
            var row = new StringBuilder();
            for (int i = 0; i < book.Index.Count; i++)
            {
                var e = book.Index[i];
                string num = e.Page.ToString();
                int room = cell - 1 - num.Length - 1;   // a space between columns, at least one dot
                string name = e.Name.Length > room ? e.Name.Substring(0, room) : e.Name;
                string c = name + new string('.', Math.Max(1, cell - 1 - name.Length - num.Length)) + num;
                if (i % cols != 0) row.Append(' ');
                row.Append(c);
                if (i % cols == cols - 1 || i == book.Index.Count - 1) { index.Add(row.ToString()); row.Clear(); }
            }
            book.Pages.Add(index);
            book.Pages.AddRange(pages);
            return book;
        }

        /// <summary>The word shown in the index (and typed after STORE): the first word of the title that no other title
        /// has, so SHIP UPGRADES is UPGRADES next to SHIP DECOR's DECOR.</summary>
        static void NameEntries(List<StoreBook.Entry> index)
        {
            foreach (var e in index)
            {
                var others = index.Where(o => o != e).SelectMany(o => o.Words).ToHashSet();
                string word = e.Words.FirstOrDefault(w => w.Length >= 2 && !others.Contains(w)) ?? e.Words.FirstOrDefault() ?? e.Title;
                e.Name = word.ToUpperInvariant();
            }
        }

        /// <summary>A block in pieces of at most <paramref name="budget"/> rows; each piece after the first starts with
        /// "NAME (cont.):" (0.5.1; was "(more)").</summary>
        static IEnumerable<List<string>> Pieces(List<string> block, string title, int width, int budget)
        {
            if (Rows(block, width) <= budget) { yield return block; yield break; }
            int head = HeadLines(block, title);
            var piece = new List<string>(block.Take(head));
            int used = Rows(piece, width);
            int bodyStart = piece.Count;
            for (int i = head; i < block.Count; i++)
            {
                int h = Rows(block[i], width);
                if (piece.Count > bodyStart && used + h > budget)
                {
                    yield return piece;
                    piece = new List<string>();
                    if (title != null) piece.Add(title + " (cont.):");
                    used = Rows(piece, width);
                    bodyStart = piece.Count;
                }
                piece.Add(block[i]);
                used += h;
            }
            if (piece.Count > bodyStart) yield return piece;
        }
    }
}
