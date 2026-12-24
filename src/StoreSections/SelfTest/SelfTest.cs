using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace StoreSectionsMod
{
    /// <summary>Debug builds only (never in a release): with --ss-test on the command line, once the local player is in the
    /// ship, opens the terminal and types through the game's own path (the input field's text, then Terminal.OnSubmit, so
    /// ParsePlayerSentence and LoadNewNode run as for a person):
    /// 1. "store", then "next" to the last page (0.5.2; "store" shows an index page since 0.5.0) and "store all": the first
    /// section heading is MELEE, and each vanilla store item has exactly one line on the pages and one in STORE ALL;
    /// 2. "buy shovel", then "confirm": the credits drop by the shovel's price and a shovel is in the order;
    /// 3. puts the credits and the order back (host only; a client can't take an order back), then leaves the terminal.
    /// Lines start "SS FACT" / "SS PASS|FAIL"; the last line is "SS RESULT PASSED" or "SS RESULT FAILED: reason".</summary>
    internal static class SelfTest
    {
        static readonly string[] VanillaItems =
        {
            "Walkie-talkie", "Flashlight", "Shovel", "Lockpicker", "Pro-flashlight", "Stun grenade", "Boombox", "TZP-Inhalant",
            "Zap gun", "Jetpack", "Extension ladder", "Radar-booster", "Spray paint", "Weed killer", "Belt bag",
        };

        internal static void Start()
        {
            if (!Environment.GetCommandLineArgs().Contains("--ss-test")) return;
            var go = new GameObject("StoreSectionsSelfTest") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<Runner>();
            Plugin.Log.LogInfo("SS FACT test = on");
        }

        class Runner : MonoBehaviour
        {
            readonly List<string> failed = new List<string>();
            bool started;
            float waited;

            void Check(bool ok, string key, string detail)
            {
                Plugin.Log.LogInfo($"SS {(ok ? "PASS" : "FAIL")} {key}: {detail}");
                if (!ok) failed.Add(key);
            }

            static bool Host => GameNetworkManager.Instance != null && GameNetworkManager.Instance.isHostingGame;

            static void Fact(string s) => Plugin.Log.LogInfo("SS FACT " + s);

            void Finish(string reason = null)
            {
                if (reason == null && failed.Count > 0) reason = string.Join(", ", failed);
                Plugin.Log.LogInfo(reason == null ? "SS RESULT PASSED" : "SS RESULT FAILED: " + reason);
                Destroy(gameObject);
            }

            void Update()
            {
                if (started) return;
                waited += Time.unscaledDeltaTime;
                if (waited > 900f) { started = true; Finish("no player in the ship within 15 minutes"); return; }
                var sor = StartOfRound.Instance;
                var me = sor?.localPlayerController;
                if (me == null || me.isPlayerDead || !me.isInHangarShipRoom) return;
                var t = FindObjectOfType<Terminal>();
                if (t == null || t.terminalNodes == null || t.buyableItemsList == null || t.buyableItemsList.Length == 0) return;
                started = true;
                StartCoroutine(Run(t));
            }

            /// <summary>Types the words into the terminal's input field as a keyboard would and presses Enter (OnSubmit).
            /// The field's change event normally counts the typed letters (Terminal.TextChanged); if that event didn't run
            /// (the screen's field still switching on), the count is set the same way it would have been.</summary>
            static string Type(Terminal t, string words)
            {
                string before = t.screenText.text;
                t.screenText.text = before + words;
                if (t.textAdded != words.Length || t.currentText != before + words)
                {
                    Fact($"typed_count_set_directly = \"{words}\" (textAdded was {t.textAdded})");
                    t.modifyingText = false;
                    t.currentText = t.screenText.text;
                    t.textAdded = words.Length;
                }
                t.OnSubmit();
                return t.screenText.text;
            }

            IEnumerator Run(Terminal t)
            {
                yield return new WaitForSecondsRealtime(5f);   // let the ship and the terminal's synced values settle
                var sor = StartOfRound.Instance;
                Fact($"where = {(sor.inShipPhase ? "orbit" : sor.shipHasLanded ? "landed" : "travelling")}, host={Host}, enabled={Plugin.Enabled.Value}");
                bool opened = false;
                try
                {
                    t.BeginUsingTerminal();
                    opened = true;
                }
                catch (Exception e) { Finish("couldn't open the terminal: " + e.Message); yield break; }
                yield return new WaitForSecondsRealtime(0.5f);

                try { Steps(t); }
                catch (Exception e) { failed.Add("exception: " + e.GetType().Name + " " + e.Message); Plugin.Log.LogError(e); }

                if (opened) { try { t.QuitTerminal(); } catch (Exception e) { Fact("quit_terminal_error = " + e.Message); } }
                yield return new WaitForSecondsRealtime(0.5f);
                Finish();
            }

            // 0.2.0: the Api, with a made-up section and a made-up line another mod adds after the game's list
            void ApiChecks(Terminal t)
            {
                Api.AddSection("SSTEST", "Test section", 150);
                Api.AddSection("SSTEST", "Test section", 150);
                Api.AddSection("WEAPONS", "Not this", 999);   // built in: ignored
                var all = Api.AllSections();
                // by its order number (150): after EXPLOSIVES (120, the last of WEAPONS's three), before TOOLS (200); other mods' sections may sit next to it
                int at = Array.IndexOf(all, "SSTEST"), toolsAt = Array.IndexOf(all, Sections.Tools);
                bool three = Array.IndexOf(all, Sections.Melee) >= 0 && Array.IndexOf(all, Sections.Melee) < Array.IndexOf(all, Sections.Guns) && Array.IndexOf(all, Sections.Guns) < Array.IndexOf(all, Sections.Explosives);
                Check(all.Count(x => x == "SSTEST") == 1 && three && !all.Contains(Sections.Weapons) && at > Array.IndexOf(all, Sections.Explosives) && (toolsAt < 0 || at < toolsAt) && Api.HeadingOf("explosives") == "EXPLOSIVES & TRAPS",
                    "api_add_section", string.Join(", ", all));
                Fact($"section_of = Shovel {Api.SectionOf("Shovel")}, Flashlight {Api.SectionOf("flashlight")}, made-up \"Laser sword\" {Api.SectionOf("Laser sword")}, Zap gun {Api.SectionOf("Zap gun")}, Stun grenade {Api.SectionOf("Stun grenade")}");
                Api.SetSection("Testing blaster", Api.Weapons); Api.SetSection("Testing mace", Api.Weapons);
                Check(Api.SectionOf("Shovel") == Sections.Melee && Api.SectionOf("Laser sword") == Sections.Melee && Api.SectionOf("Zap gun") == Sections.Guns
                      && Api.SectionOf("Stun grenade") == Sections.Explosives && Api.SectionOf("Testing blaster") == Sections.Guns && Api.SectionOf("Testing mace") == Sections.Melee,
                    "api_section_of", "Shovel and \"Laser sword\" MELEE, Zap gun GUNS, Stun grenade EXPLOSIVES; set to WEAPONS: a blaster GUNS, a mace MELEE");
                Api.SetSection("Testing widget", "SSTEST");
                var node = ScriptableObject.CreateInstance<TerminalNode>();
                string page = t.TextPostProcess("[buyableItemsList]\n\n* Testing widget  //  Price: $5\n\nEND", node);
                var pl = page.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
                int h = pl.IndexOf("Test section:"), w = pl.IndexOf("* Testing widget  //  Price: $5"), tools = pl.FindIndex(l => l.Trim() == "TOOLS:");
                Check(h >= 0 && w == h + 1 && (tools < 0 || h < tools) && pl.Count(l => l.Contains("Testing widget")) == 1 && page.Contains("END"),
                    "api_added_line_sorted", $"heading at {h}, line at {w}, TOOLS at {tools}");
                Api.Chosen.Remove("testing widget");
                Api.Added.Remove("SSTEST");
                UnityEngine.Object.Destroy(node);
            }

            /// <summary>0.2.1: a FACT per store item, and per Company R&amp;D gear item (locked or not, Company Armor's too, through
            /// CompanyRnD.Api.GetCarriedGear(true)): the section Api.SectionOf gives and the mod the item comes from.</summary>
            void ListAll(Terminal t)
            {
                string From(Item it)
                {
                    try
                    {
                        var asm = it?.spawnPrefab?.GetComponentsInChildren<MonoBehaviour>(true).Where(c => c != null).Select(c => c.GetType().Assembly.GetName().Name)
                            .FirstOrDefault(n => n != "Assembly-CSharp" && !n.StartsWith("Unity") && !n.StartsWith("UnityEngine"));
                        return asm ?? "the game (or a mod using only the game's parts)";
                    }
                    catch { return "?"; }
                }
                var all = StartOfRound.Instance?.allItemsList?.itemsList ?? new List<Item>();
                int n = 0;
                // 0.3.1: only what the page shows; items taken off sale (LethalLib's RemoveShopItem keeps them in buyableItemsList,
                // such as Pegasus's old jar; Company R&D's doubles) are counted apart, not listed as store items
                var node = ScriptableObject.CreateInstance<TerminalNode>(); node.displayPlanetInfo = -1;
                string shown = t.TextPostProcess("[buyableItemsList]", node);
                var off = new List<string>();
                foreach (var it in t.buyableItemsList.Where(x => x != null))
                {
                    if (!shown.Contains("* " + it.itemName + "  //  Price: $")) { off.Add(it.itemName); continue; }
                    Fact($"store_item_{++n} = {it.itemName} -> {Api.SectionOf(it.itemName)} (from {From(it)})");
                }
                Fact($"off_sale = {off.Count}{(off.Count > 0 ? ": " + string.Join(", ", off) : "")}");
                try
                {
                    var crd = HarmonyLib.AccessTools.Method(HarmonyLib.AccessTools.TypeByName("CompanyRnD.Api"), "GetCarriedGear", new[] { typeof(bool) });
                    if (crd == null) { Fact("crd_gear = Company R&D isn't loaded"); return; }
                    var names = crd.Invoke(null, new object[] { true }) as string[] ?? new string[0];
                    int k = 0;
                    foreach (var name in names)
                    {
                        var it = all.FirstOrDefault(x => x != null && x.itemName == name);
                        Fact($"crd_gear_{++k} = {name} -> {Api.SectionOf(name)} (from {(it != null ? From(it) : "no item")})");
                    }
                }
                catch (Exception e) { Fact("crd_gear = couldn't list: " + e.Message); }
            }

            static List<string> Lines(string page) => page.Split('\n').Select(l => l.TrimEnd('\r')).ToList();

            static readonly System.Text.RegularExpressions.Regex Footer = new System.Text.RegularExpressions.Regex(@"^Page (\d+)/(\d+)\.");

            /// <summary>The page count in a store page's footer ("Page 1/5. ..."), 0 when the page has no footer (one page).</summary>
            static int PageCount(string page)
            {
                foreach (var l in Lines(page)) { var m = Footer.Match(l.Trim()); if (m.Success) return int.Parse(m.Groups[2].Value); }
                return 0;
            }

            static int PageAt(List<string> lines)
            {
                foreach (var l in lines) { var m = Footer.Match(l.Trim()); if (m.Success) return int.Parse(m.Groups[1].Value); }
                return 0;
            }

            /// <summary>An item's store line, as the game writes it ("* Shovel  //  Price: $30") or as LineFit shortens a long
            /// one for the screen ("* Shovel // $30").</summary>
            static bool IsLineFor(string line, string item) =>
                line.StartsWith("* " + item + "  //  Price: $") || line.StartsWith("* " + item + " // ") || line == "* " + item;

            void Steps(Terminal t)
            {
                // the first-ever welcome page takes any word to go on
                for (int i = 0; i < 3 && t.currentNode != null && t.currentNode.acceptAnything; i++) Type(t, "help");

                // 1-2. the store page. 0.5.2: since 0.5.0 "store" shows page 1 of the paged store (the header and an index of the
                // sections, no item lines), so the checks read the store as a player would page through it: "store", then "next"
                // to the last page. With one page (pages off, or a store that fits the screen) that page is the whole list.
                var known = Sections.OrderList(Sections.ParseOverrides()).Select(Sections.Heading).ToList();
                var pages = new List<List<string>>();
                string first = Type(t, "store");
                pages.Add(Lines(first));
                int total = PageCount(first);
                Fact($"store_pages = {(total > 0 ? total.ToString() : "1 (not paged)")}");
                for (int i = 2; i <= total && i <= 40; i++) pages.Add(Lines(Type(t, "next")));
                if (total > 1)
                {
                    // page 1's index names MELEE first ("MELEE......2")
                    var index = pages[0].SkipWhile(l => !l.StartsWith("SECTIONS")).Skip(1).FirstOrDefault() ?? "";
                    Check(index.StartsWith("MELEE."), "index_melee_first", $"page 1's first index entry: \"{index}\"");
                    int lastAt = PageAt(pages[pages.Count - 1]);
                    Check(lastAt == total, "next_reaches_last_page", $"{pages.Count} pages read, the last says page {lastAt}/{total}");
                }
                var lines = (total > 1 ? pages.Skip(1) : pages).SelectMany(x => x).ToList();
                var headings = lines.Select(l => l.Trim()).Where(l => l.EndsWith(":") && known.Contains(l.TrimEnd(':'))).Select(l => l.TrimEnd(':')).ToList();
                Fact($"store_headings = {string.Join(", ", headings)}");
                Check(headings.Count > 0 && headings[0] == Sections.Melee, "melee_first_heading", headings.Count > 0 ? $"first heading {headings[0]}" : "no section headings on the store pages");
                Check(headings.Distinct().Count() == headings.Count, "sections_once", "each section heading on one page only (a cut one goes on as \"(cont.)\")");
                // and STORE ALL: the whole list as one page, the same lines
                var all = Lines(Type(t, "store all"));
                Fact($"store_all = {all.Count} lines, {all.Count(l => l.StartsWith("* "))} item lines (pages: {lines.Count(l => l.StartsWith("* "))})");

                ApiChecks(t);
                ListAll(t);

                var inStore = t.buyableItemsList.Where(x => x != null).Select(x => x.itemName).ToList();
                var bad = new List<string>();
                int vanilla = 0;
                // No Locked Doors hides the lockpicker from the store on purpose (its README), so it isn't expected then
                bool noLocks = BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey("nine78.nolockeddoors");
                if (noLocks) Fact("lockpicker_not_expected = No Locked Doors is loaded");
                foreach (var name in VanillaItems.Where(v => !(noLocks && v == "Lockpicker")))
                {
                    var real = inStore.FirstOrDefault(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
                    if (real == null) { Fact($"not_in_store = {name}"); continue; }
                    vanilla++;
                    int n = lines.Count(l => IsLineFor(l, real)), na = all.Count(l => IsLineFor(l, real));
                    if (n != 1 || na != 1) bad.Add($"{real} x{n} on the pages, x{na} in STORE ALL");
                }
                Check(vanilla >= 10 && bad.Count == 0, "vanilla_items_once",
                    bad.Count > 0 ? "not exactly once: " + string.Join(", ", bad) : $"{vanilla} vanilla items, each listed once on the pages and in STORE ALL ({inStore.Count} in the store)");

                // 3. buy a shovel
                int idx = Array.FindIndex(t.buyableItemsList, x => x != null && string.Equals(x.itemName, "Shovel", StringComparison.OrdinalIgnoreCase));
                if (idx < 0) { Check(false, "buy_shovel", "no Shovel in the store"); return; }
                int price = (int)(t.buyableItemsList[idx].creditsWorth * (t.itemSalesPercentages[idx] / 100f));
                int creditsStart = t.groupCredits, countStart = t.orderedItemsFromTerminal.Count, dropStart = t.numberOfItemsInDropship;
                bool toppedUp = false;
                if (t.groupCredits < price && Host)
                {
                    t.groupCredits = price + 100;   // the test's own credits; put back below
                    toppedUp = true;
                    Fact($"credits_topped_up = {creditsStart} -> {t.groupCredits}");
                }
                int creditsBefore = t.groupCredits;
                Fact($"before_buy = credits {creditsBefore}, shovel price {price}, ordered {countStart}, in dropship {dropStart}");

                Type(t, "buy shovel");
                bool confirmPage = t.currentNode != null && t.currentNode.isConfirmationNode;
                Check(confirmPage, "buy_shovel_asks_confirm", confirmPage ? $"confirm page (buyItemIndex {t.currentNode.buyItemIndex}, shovel {idx})" : $"page was \"{t.currentNode?.name}\"");
                Type(t, "confirm");

                int creditsAfter = t.groupCredits, dropAfter = t.numberOfItemsInDropship;
                bool inOrder = Host ? t.orderedItemsFromTerminal.Count == countStart + 1 && t.orderedItemsFromTerminal.Last() == idx
                                          : dropAfter == dropStart + 1;   // a client sends its order to the host and clears its list
                Fact($"after_buy = credits {creditsAfter}, ordered [{string.Join(",", t.orderedItemsFromTerminal)}], in dropship {dropAfter}");
                Check(creditsAfter == creditsBefore - price, "credits_dropped_by_price", $"{creditsBefore} -> {creditsAfter}, price {price}");
                Check(inOrder, "shovel_in_order", Host ? $"orderedItemsFromTerminal {countStart} -> {t.orderedItemsFromTerminal.Count}, last {(t.orderedItemsFromTerminal.Count > 0 ? t.orderedItemsFromTerminal.Last() : -1)} (shovel {idx})"
                                                             : $"numberOfItemsInDropship {dropStart} -> {dropAfter}");

                // 4. put it back
                if (Host)
                {
                    int at = t.orderedItemsFromTerminal.LastIndexOf(idx);
                    if (inOrder && at >= 0) t.orderedItemsFromTerminal.RemoveAt(at);
                    t.groupCredits = creditsStart;
                    t.SyncGroupCreditsClientRpc(creditsStart, dropStart);
                    Fact($"restored = credits {t.groupCredits}, ordered {t.orderedItemsFromTerminal.Count}, in dropship {t.numberOfItemsInDropship}{(toppedUp ? " (top-up removed)" : "")}");
                }
                else Fact("restored = no (a client can't take back credits or an order; the host keeps them)");
            }
        }
    }
}
