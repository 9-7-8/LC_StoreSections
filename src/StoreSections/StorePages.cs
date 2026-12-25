using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace StoreSectionsMod
{
    /// <summary>The store in pages that fit the screen (PageMaker.cs cuts them). The owner, on 0.4.0: "scrolling
    /// on the store still sucks". A 72-item store is about 120 rows; the screen shows 24, and typing a letter throws the
    /// page to the bottom, so the top could only be read with the wheel. Now:
    /// - STORE: page 1, the header and the sections with their page numbers;
    /// - STORE 3 (or PAGE 3, or just 3 while a store page is up): that page; NEXT / PREV (or STORE NEXT, STORE MORE,
    ///   STORE PREV, STORE BACK): the next or previous one; MORE and BACK alone stay buy words (a backpack);
    /// - STORE GUNS, STORE SILVER, STORE UPGRADES ...: the page the section starts on; STORE ALL: the whole list as before.
    /// Only the text drawn on the screen changes (TextPostProcess while Terminal.LoadNewNode draws the store's node, after
    /// every other mod has written its lines): buy words, INFO, orders and other mods' store lines work as before, from any page.
    /// The commands are read in a ParsePlayerSentence postfix, which turns them into the store's own node.
    /// Ctrl+Right / Ctrl+Left turn the pages too (the owner: "use ctrl + arrow keys to go through the pages of the
    /// store"), read from the keyboard in a Terminal.Update postfix while a store page is up; every page's footer names them.</summary>
    [HarmonyPatch]
    internal static class StorePages
    {
        const string Token = StorePage.ItemsToken;
        const int FooterRows = 4;   // under a page's own lines: a blank line, the footer, a blank line, the typing line
        enum Ask { None, Page, Next, Prev, Section, All }

        static TerminalNode storeNode, shownNode;
        static Ask ask;
        static int askPage, shownPage, shownCount;
        static string askSection;
        static string lastLayout;
        static bool warnedKeys;   // Keys runs every frame: a failure is logged once

        static bool On => Plugin.Enabled != null && Plugin.Enabled.Value && Plugin.StorePages != null && Plugin.StorePages.Value;

        internal static bool IsStore(TerminalNode n) => n != null && (n == storeNode || (n.displayText != null && n.displayText.Contains(Token)));

        static TerminalNode StoreNode(Terminal t)
        {
            if (storeNode != null) return storeNode;
            var words = t?.terminalNodes?.allKeywords;
            if (words == null) return null;
            foreach (var k in words)
            {
                var n = k?.specialKeywordResult;
                if (n == null || n.displayText == null || !n.displayText.Contains(Token)) continue;
                storeNode = n;
                if (k.word == "store") break;
            }
            return storeNode;
        }

        /// <summary>What the player typed, in lower case, letters, digits and single spaces.</summary>
        static string Typed(Terminal t)
        {
            var s = t.screenText.text;
            int n = Mathf.Clamp(t.textAdded, 0, s.Length);
            return string.Join(" ", PageMaker.Words(s.Substring(s.Length - n)));
        }

        static bool Read(string typed, bool onStore)
        {
            var w = typed.Split(' ').Where(x => x.Length > 0).ToArray();
            if (w.Length == 0) return false;
            if (w[0] == "store" || w[0] == "shop")
            {
                if (w[0] == "shop" && !onStore) return false;   // "store" is the game's word; "shop" only while a store page is up
                if (w.Length == 1) return false;   // the game's own STORE (page 1); another mod's STORE stays theirs
                return ReadRest(w.Skip(1).ToArray(), true);
            }
            return onStore && ReadRest(w, false);
        }

        static bool ReadRest(string[] w, bool afterStore)
        {
            string first = w[0];
            if (w.Length == 1 && int.TryParse(first, out int n) && n > 0) { ask = Ask.Page; askPage = n; return true; }
            if (w.Length == 2 && first == "page" && int.TryParse(w[1], out n) && n > 0) { ask = Ask.Page; askPage = n; return true; }
            if (w.Length == 1 && (first == "next" || (afterStore && first == "more"))) { ask = Ask.Next; return true; }
            if (w.Length == 1 && (first == "prev" || first == "previous" || (afterStore && first == "back"))) { ask = Ask.Prev; return true; }
            if (!afterStore) return false;   // a bare word on a store page is a buy word, not a section
            if (w.Length == 1 && (first == "all" || first == "full" || first == "list")) { ask = Ask.All; return true; }
            if (w.Length == 1 && (first == "index" || first == "sections" || first == "home")) { ask = Ask.Page; askPage = 1; return true; }
            ask = Ask.Section;
            askSection = string.Join(" ", w);
            return true;
        }

        /// <summary>After the game (and other mods) read what was typed: a page command becomes the store's own node, so
        /// the game draws the store as usual and <see cref="Page"/> picks the page.</summary>
        [HarmonyPatch(typeof(Terminal), nameof(Terminal.ParsePlayerSentence)), HarmonyPostfix, HarmonyPriority(Priority.Low)]
        static void Parse(Terminal __instance, ref TerminalNode __result)
        {
            if (!On || __instance == null || __instance.screenText == null) return;
            try
            {
                bool onStore = shownCount > 1 && __instance.currentNode != null && __instance.currentNode == shownNode;
                if (!Read(Typed(__instance), onStore)) { ask = Ask.None; return; }
                var node = StoreNode(__instance);
                if (node == null) { ask = Ask.None; return; }
                __result = node;
            }
            catch (Exception e) { ask = Ask.None; Plugin.Log.LogWarning("Store pages: couldn't read the command: " + e.Message); }
        }

        /// <summary>Another page is being opened: the store's page state no longer applies.</summary>
        [HarmonyPatch(typeof(Terminal), nameof(Terminal.LoadNewNode)), HarmonyPrefix]
        static void Loading(TerminalNode node)
        {
            if (!IsStore(node)) { shownCount = 0; ask = Ask.None; }
        }

        /// <summary>Runs after LineFit (Priority.Last - 1), so the lines are counted as they'll be shown.</summary>
        [HarmonyPatch(typeof(Terminal), nameof(Terminal.TextPostProcess)), HarmonyPostfix, HarmonyPriority(Priority.Last - 2)]
        static void Page(Terminal __instance, TerminalNode node, ref string __result)
        {
            if (!On || LineFit.Drawing == 0 || __result == null || node == null || !node.clearPreviousText || !IsStore(node)) return;
            if (node.displayText != null && node.displayText.Contains(Token) && storeNode == null) storeNode = node;
            var want = ask;
            ask = Ask.None;
            try
            {
                int width = LineFit.Width(__instance);
                int rows = Rows(__instance);
                int lead = 0;
                while (lead < __result.Length && __result[lead] == '\n') lead++;
                int budget = rows - lead - FooterRows;
                var book = want == Ask.All ? null : PageMaker.Make(__result, width, budget);
                if (book == null || book.Count < 2)
                {
                    shownNode = node; shownCount = book == null && want == Ask.All ? PagesIn(__result, width, budget) : 0; shownPage = 0;
                    return;
                }
                int page = 1;
                string note = null;
                switch (want)
                {
                    case Ask.Page: page = askPage; if (page > book.Count) note = $"There are {book.Count} pages."; break;
                    case Ask.Next: page = shownPage + 1; if (page > book.Count) { page = book.Count; note = "That was the last page."; } break;
                    case Ask.Prev: page = shownPage - 1; if (page < 1) page = 1; break;
                    case Ask.Section:
                        page = book.Find(askSection);
                        if (page == 0) { page = 1; note = $"No section called \"{askSection.ToUpperInvariant()}\"."; }
                        break;
                }
                page = Mathf.Clamp(page, 1, book.Count);
                book.Keys = Plugin.PageKeys == null || Plugin.PageKeys.Value;
                string text = book.Render(page);
                if (note != null && PageMaker.Rows(book.Pages[page - 1], width) + 1 <= budget && note.Length <= width)
                    text = text.Substring(0, book.Lead) + note + "\n" + text.Substring(book.Lead);
                __result = text;
                shownNode = node; shownPage = page; shownCount = book.Count;
                string layout = $"{book.Count} pages of up to {budget} rows ({rows} on the screen, {width} characters wide): " +
                                string.Join(", ", book.Index.Select(e => $"{e.Name} {e.Page}"));
                if (layout != lastLayout) { lastLayout = layout; Plugin.Log.LogInfo("Store pages: " + layout); }
            }
            catch (Exception e) { Plugin.Log.LogError("Couldn't cut the store into pages; it's shown whole: " + e); }
        }

        /// <summary>Ctrl+Right = the next page, Ctrl+Left = the previous one, while the screen shows a store page (after
        /// STORE ALL, Ctrl+Right goes to page 1). Nothing is taken from the keys: the game puts the caret back at the end
        /// every frame (so Ctrl+arrow's word jump does nothing), arrow keys alone and Ctrl with anything else are left alone,
        /// and Ctrl+Alt (AltGr on some keyboards) is skipped. What the player had typed and not yet sent is put back under
        /// the new page. Not while another mod's screen has the terminal (Interactive Terminal API, as Lategame Upgrades
        /// uses, turns the text box off while its screen is up) or the pause menu is open.</summary>
        [HarmonyPatch(typeof(Terminal), nameof(Terminal.Update)), HarmonyPostfix]
        static void Keys(Terminal __instance)
        {
            if (!On || Plugin.PageKeys == null || !Plugin.PageKeys.Value) return;
            try
            {
                var t = __instance;
                if (t == null || !t.terminalInUse || t.screenText == null || !t.screenText.interactable) return;
                if (shownCount < 2 || shownNode == null || t.currentNode != shownNode) return;
                var kb = Keyboard.current;
                if (kb == null || !kb.ctrlKey.isPressed || kb.altKey.isPressed) return;
                int dir = kb.rightArrowKey.wasPressedThisFrame ? 1 : kb.leftArrowKey.wasPressedThisFrame ? -1 : 0;
                if (dir == 0) return;
                var p = GameNetworkManager.Instance?.localPlayerController;
                if (p != null && p.quickMenuManager != null && p.quickMenuManager.isMenuOpen) return;
                int page = shownPage + dir;
                if (page < 1 || page > shownCount) return;   // already on the first or last page
                Flip(t, page);
            }
            catch (Exception e)
            {
                ask = Ask.None;
                if (!warnedKeys) { warnedKeys = true; Plugin.Log.LogWarning("Store pages: couldn't turn the page: " + e.Message); }
            }
        }

        static void Flip(Terminal t, int page)
        {
            string text = t.screenText.text ?? "";
            int n = Mathf.Clamp(t.textAdded, 0, text.Length);
            string typed = text.Substring(text.Length - n);
            ask = Ask.Page;
            askPage = page;
            t.LoadNewNode(shownNode);
            ask = Ask.None;
            if (typed.Length > 0)
            {
                t.modifyingText = false;   // so TextChanged counts the typed letters again
                t.screenText.text = t.screenText.text + typed;
            }
            // the game sent the page to the bottom for the key press; a new page starts at the top, as after Enter
            if (t.forceScrollbarCoroutine != null) t.StopCoroutine(t.forceScrollbarCoroutine);
            t.forceScrollbarCoroutine = t.StartCoroutine(t.forceScrollbarUp());
        }

        /// <summary>After STORE ALL, NEXT goes to page 1 (shownPage 0) of however many pages the store has.</summary>
        static int PagesIn(string text, int width, int budget) => PageMaker.Make(text, width, budget)?.Count ?? 0;

        /// <summary>Rows of text the screen shows at once: the scroll view's height (less the text box's top margin) over
        /// one line's height, less one so the bottom row is never half cut. The game's screen: (416.8 - 7) / 17.0 = 24,
        /// so 23. The Terminal/PageRows setting wins when it's not 0.</summary>
        internal static int Rows(Terminal t)
        {
            int set = Plugin.PageRows != null ? Plugin.PageRows.Value : 0;
            if (set > 0) return set;
            const int fallback = 23;
            var field = t != null ? t.screenText : null;
            var tmp = field != null ? field.textComponent : null;
            if (tmp == null || tmp.font == null || tmp.font.faceInfo.pointSize <= 0) return fallback;
            float line = tmp.font.faceInfo.lineHeight * tmp.fontSize / tmp.font.faceInfo.pointSize + tmp.lineSpacing * 0.01f * tmp.fontSize;
            var scroll = field.GetComponentInParent<ScrollRect>();
            if (scroll == null || line < 4f) return fallback;
            var view = scroll.viewport != null && scroll.viewport.rect.height > 100f ? scroll.viewport : (RectTransform)scroll.transform;
            float height = view.rect.height;
            float top = 7f;
            if (field.textViewport != null)
            {
                float inset = ((RectTransform)field.transform).rect.height - field.textViewport.rect.height;
                if (inset >= 0f && inset < 60f) top = inset / 2f + 0.5f;
            }
            if (height < 100f) return fallback;
            return Mathf.Clamp(Mathf.FloorToInt((height - top) / line) - 1, 12, 80);
        }
    }
}
