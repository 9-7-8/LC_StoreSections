using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace StoreSectionsMod
{
    /// <summary>Debug builds only (never in a release). With --ss-endgame-test, as host, once the local player is in the ship:
    /// unlocks everything that can reach the store (all of Company R&amp;D's gear, through its Api.SetLevel, and so Company
    /// Armor's and other mods' gear sold through it), opens the store page, and prints every item line as
    /// "SSE item = name -> section (mod)" and the page in order ("SSE page = ..."). It fails on an empty heading, on an OTHER
    /// item whose name the word or name tables know, and on a section with more than 25 items (a split to think about).
    /// Afterwards every research level is put back as it was (Company R&amp;D saves its own state as it changes, so the end
    /// state is the start state) and the game itself is never saved by this test.
    /// Lines "SSE FACT|PASS|FAIL ..."; the last is "SSE RESULT PASSED" or "SSE RESULT FAILED: ...".</summary>
    internal static class EndgameTest
    {
        const string Flag = "--ss-endgame-test";
        const int MaxPerSection = 25;

        internal static void Start()
        {
            if (!Environment.GetCommandLineArgs().Contains(Flag)) return;
            var go = new GameObject("StoreSectionsEndgameTest") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<Runner>();
            Plugin.Log.LogInfo("SSE FACT test = on");
        }

        class Runner : MonoBehaviour
        {
            readonly List<string> failed = new List<string>();
            readonly List<(string id, int level)> restore = new List<(string, int)>();
            bool started;
            float waited;

            static void Fact(string s) => Plugin.Log.LogInfo("SSE FACT " + s);
            void Check(bool ok, string key, string detail)
            {
                Plugin.Log.LogInfo($"SSE {(ok ? "PASS" : "FAIL")} {key}: {detail}");
                if (!ok) failed.Add(key);
            }
            void Finish(string reason = null)
            {
                if (reason == null && failed.Count > 0) reason = string.Join(", ", failed);
                Plugin.Log.LogInfo(reason == null ? "SSE RESULT PASSED" : "SSE RESULT FAILED: " + reason);
                Destroy(gameObject);
            }

            void Update()
            {
                if (started) return;
                waited += Time.unscaledDeltaTime;
                if (waited > 900f) { started = true; Finish("no player in the ship within 15 minutes"); return; }
                var me = StartOfRound.Instance?.localPlayerController;
                if (me == null || me.isPlayerDead || !me.isInHangarShipRoom) return;
                var t = FindObjectOfType<Terminal>();
                if (t == null || t.terminalNodes == null || t.buyableItemsList == null || t.buyableItemsList.Length == 0) return;
                started = true;
                if (!(GameNetworkManager.Instance != null && GameNetworkManager.Instance.isHostingGame)) { Finish("not the host"); return; }
                StartCoroutine(Run(t));
            }

            IEnumerator Run(Terminal t)
            {
                yield return new WaitForSecondsRealtime(5f);
                try { UnlockCrd(); } catch (Exception e) { Fact("crd_unlock = couldn't: " + e.Message); }
                yield return new WaitForSecondsRealtime(2f);
                bool opened = false;
                try { t.BeginUsingTerminal(); opened = true; } catch (Exception e) { Fact("terminal = couldn't open: " + e.Message); }
                yield return new WaitForSecondsRealtime(0.5f);
                if (opened)
                {
                    try { Steps(t); }
                    catch (Exception e) { failed.Add("exception: " + e.GetType().Name + " " + e.Message); Plugin.Log.LogError(e); }
                    try { t.QuitTerminal(); } catch { }
                }
                try { RestoreCrd(); } catch (Exception e) { Fact("crd_restore = couldn't: " + e.Message); }
                yield return new WaitForSecondsRealtime(0.5f);
                Finish(opened ? null : "couldn't open the terminal");
            }

            /// <summary>Every Company R&amp;D project that sells something (not passive, not robots, not upgrades of the game's
            /// own items) is set to level 1 if it wasn't researched; the old levels are kept to put back.</summary>
            void UnlockCrd()
            {
                var api = System.Type.GetType("CompanyRnD.Api, CompanyRnD");
                var catalog = System.Type.GetType("CompanyRnD.Catalog, CompanyRnD");
                if (api == null || catalog == null) { Fact("crd = Company R&D isn't loaded"); return; }
                var set = AccessTools.Method(api, "SetLevel", new[] { typeof(string), typeof(int) });
                var get = AccessTools.Method(api, "GetLevel", new[] { typeof(string) });
                var researched = AccessTools.Method(api, "IsResearched", new[] { typeof(string) });
                var gear = AccessTools.Field(catalog, "Gear")?.GetValue(null) as IEnumerable;
                var passive = AccessTools.Method(catalog, "IsPassive");
                int n = 0;
                foreach (var g in gear?.Cast<object>().ToList() ?? new List<object>())
                {
                    string id = AccessTools.Field(g.GetType(), "Id")?.GetValue(g) as string;
                    if (id == null || id == "robot" || AccessTools.Field(g.GetType(), "Vanilla")?.GetValue(g) != null) continue;
                    if (passive != null && (bool)passive.Invoke(null, new[] { g })) continue;
                    if ((bool)researched.Invoke(null, new object[] { id })) continue;
                    restore.Add((id, 0));
                    if ((bool)set.Invoke(null, new object[] { id, 1 })) n++;
                }
                Fact($"crd_unlocked = {n} projects that sell something (to be locked again afterwards)");
            }

            void RestoreCrd()
            {
                if (restore.Count == 0) return;
                var set = AccessTools.Method(System.Type.GetType("CompanyRnD.Api, CompanyRnD"), "SetLevel", new[] { typeof(string), typeof(int) });
                foreach (var (id, level) in restore) set.Invoke(null, new object[] { id, level });
                Fact($"crd_restored = {restore.Count} projects locked again");
            }

            static readonly HashSet<string> Vanilla = new HashSet<string>(new[] { "Walkie-talkie", "Flashlight", "Shovel", "Lockpicker", "Pro-flashlight",
                "Stun grenade", "Boombox", "TZP-Inhalant", "Zap gun", "Jetpack", "Extension ladder", "Radar-booster", "Spray paint", "Weed killer", "Belt bag" });

            static string From(Item it)
            {
                if (it != null && Vanilla.Contains(it.itemName)) return "the game";   // not a mod that adds a part to it (EnemySoundFixes on the walkie)
                try
                {
                    var asm = it?.spawnPrefab?.GetComponentsInChildren<MonoBehaviour>(true).Where(c => c != null).Select(c => c.GetType().Assembly.GetName().Name)
                        .FirstOrDefault(n => n != "Assembly-CSharp" && !n.StartsWith("Unity") && !n.StartsWith("UnityEngine"));
                    return asm ?? "the game, or a mod using only the game's parts";
                }
                catch { return "?"; }
            }

            static string Type(Terminal t, string words)
            {
                string before = t.screenText.text;
                t.screenText.text = before + words;
                t.modifyingText = false;
                t.currentText = t.screenText.text;
                t.textAdded = words.Length;
                t.OnSubmit();
                return t.screenText.text;
            }

            void Steps(Terminal t)
            {
                for (int i = 0; i < 3 && t.currentNode != null && t.currentNode.acceptAnything; i++) Type(t, "help");
                string page = Type(t, "store");
                var lines = page.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
                foreach (var l in lines) Plugin.Log.LogInfo("SSE page = " + l);

                var order = Sections.OrderList(Sections.ParseOverrides());
                var headings = order.ToDictionary(Sections.Heading, s => s);
                headings[Sections.Vehicles] = Sections.Vehicles;
                string current = null;
                var counts = new Dictionary<string, int>();
                var empty = new List<string>();
                var otherKnown = new List<string>();
                string lastHeading = null; int sinceHeading = 0;
                var items = t.buyableItemsList.Where(x => x != null).ToList();
                foreach (var raw in lines)
                {
                    var l = raw.Trim();
                    if (l.EndsWith(":") && headings.TryGetValue(l.TrimEnd(':'), out var sec))
                    {
                        if (lastHeading != null && sinceHeading == 0) empty.Add(lastHeading);
                        current = sec; lastHeading = sec; sinceHeading = 0;
                        continue;
                    }
                    if (current == null) continue;
                    if (!l.StartsWith("* "))
                    {
                        // the section ends at the first line that isn't an item (a blank line, the next list's text)
                        if (sinceHeading == 0 && lastHeading != null) empty.Add(lastHeading);
                        current = null; lastHeading = null;
                        continue;
                    }
                    sinceHeading++;
                    string name = Sections.LineName(l);
                    var it = items.Where(x => l.StartsWith("* " + x.itemName + "  //  ")).OrderByDescending(x => x.itemName.Length).FirstOrDefault();
                    string mod = l.Contains("(Company R&D)") ? "Company R&D (its own line)" : it != null ? From(it) : "a mod's own line";   // CRD's line first: it may share another mod's item (Jailbird)
                    Plugin.Log.LogInfo($"SSE item = {name} -> {current} ({mod})");
                    counts[current] = counts.TryGetValue(current, out var c) ? c + 1 : 1;
                    if (current == Sections.Other && (Sections.KnownName(name) || Sections.ByWords(name) != Sections.Other)) otherKnown.Add($"{name} (the tables say {(Sections.KnownName(name) ? "a known name" : Sections.ByWords(name))})");
                }
                if (lastHeading != null && sinceHeading == 0) empty.Add(lastHeading);
                Fact("sections = " + string.Join(", ", order.Where(counts.ContainsKey).Select(s => $"{s} {counts[s]}")));
                Check(counts.Count > 0, "page_in_sections", counts.Count > 0 ? $"{counts.Values.Sum()} items in {counts.Count} sections" : "no section headings found on the store page");
                Check(empty.Count == 0, "no_empty_heading", empty.Count == 0 ? "every heading has items" : "empty: " + string.Join(", ", empty));
                Check(otherKnown.Count == 0, "other_has_no_known_items", otherKnown.Count == 0 ? $"{(counts.TryGetValue(Sections.Other, out var o) ? o : 0)} items in OTHER, none the tables know" : string.Join("; ", otherKnown));
                var big = counts.Where(kv => kv.Value > MaxPerSection).ToList();
                Check(big.Count == 0, "sections_not_too_big", big.Count == 0 ? $"none over {MaxPerSection}" : "over " + MaxPerSection + " (a split to think about): " + string.Join(", ", big.Select(kv => $"{kv.Key} {kv.Value}")));
            }
        }
    }
}
