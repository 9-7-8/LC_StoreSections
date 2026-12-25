using System;
using System.Text.RegularExpressions;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace StoreSectionsMod
{
    /// <summary>Store lines that fit the screen. The terminal's text is about 51 characters wide (IBM 3270 font at 15.6
    /// in a 434-unit box); a longer item line ("* Player -> Main entrance (outside)  //  Price: $150", or a sale's
    /// "   (30% OFF!)") wraps, and its end lands at the start of the next line, where it reads like a line of its own.
    /// Such a line is shortened as shown, step by step until it fits: "  //  " to " // " and "   (" to " (", then
    /// "Price: $" to "$", then the price goes on an indented line of its own. Lines that fit are left as they are.
    /// Only the text put on the screen changes (TextPostProcess while Terminal.LoadNewNode draws a page): the text other mods
    /// and their tests get from TextPostProcess keeps the game's exact lines.</summary>
    [HarmonyPatch]
    internal static class LineFit
    {
        static int drawing;
        /// <summary>Above 0 while Terminal.LoadNewNode draws a page (StorePages cuts only what's drawn).</summary>
        internal static int Drawing => drawing;
        static readonly Regex Tag = new Regex("<[^>]*>"), Sep = new Regex(@"\s+//\s+");
        const string Marker = "//  Price: $";
        const int FallbackWidth = 50;   // when the font can't be measured
        const int MinWidth = 20;        // a narrower answer is a mistake in the measuring: nothing is shortened

        /// <summary>The game is drawing a page: from here to <see cref="End"/>, TextPostProcess is for the screen.</summary>
        [HarmonyPatch(typeof(Terminal), nameof(Terminal.LoadNewNode)), HarmonyPrefix]
        static void Begin() => drawing++;

        /// <summary>The page is drawn (a finalizer, so an error while drawing can't leave the count up).</summary>
        [HarmonyPatch(typeof(Terminal), nameof(Terminal.LoadNewNode)), HarmonyFinalizer]
        static void End() { if (drawing > 0) drawing--; }

        /// <summary>After every other mod has written its store lines: only then is a line's real length known.</summary>
        [HarmonyPatch(typeof(Terminal), nameof(Terminal.TextPostProcess)), HarmonyPostfix, HarmonyPriority(Priority.Last - 1)]
        static void Fit(Terminal __instance, ref string __result)
        {
            if (drawing == 0 || __result == null || Plugin.FitLines == null || !Plugin.FitLines.Value || __result.IndexOf(Marker, StringComparison.Ordinal) < 0) return;
            try
            {
                int width = Width(__instance);
                if (width >= MinWidth) __result = FitText(__result, width);
            }
            catch (Exception e) { Plugin.Log.LogWarning("Couldn't fit the store lines to the screen: " + e.Message); }
        }

        internal static int Visible(string s) => Tag.Replace(s, "").Length;

        internal static string FitText(string text, int width)
        {
            var lines = text.Split('\n');
            bool changed = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string l = lines[i].TrimEnd('\r');
                if (!l.StartsWith("* ") || l.IndexOf(Marker, StringComparison.Ordinal) < 0 || Visible(l) <= width) continue;
                string s = Sep.Replace(l, " // ").Replace("   (", " (");
                if (Visible(s) > width) s = s.Replace(" // Price: $", " // $");
                if (Visible(s) > width)
                {
                    int k = s.LastIndexOf(" // ", StringComparison.Ordinal);
                    if (k > 0) s = s.Substring(0, k) + "\n   " + s.Substring(k);
                }
                lines[i] = s;
                changed = true;
            }
            return changed ? string.Join("\n", lines) : text;
        }

        /// <summary>Characters per line on the terminal's screen, from its font and box (51 with the game's); 50 if unknown.</summary>
        internal static int Width(Terminal t)
        {
            var tmp = t != null && t.screenText != null ? t.screenText.textComponent : null;
            if (tmp == null || tmp.font == null) return FallbackWidth;
            if (!tmp.font.characterLookupTable.TryGetValue('0', out var c) || c?.glyph == null || tmp.font.faceInfo.pointSize <= 0) return FallbackWidth;
            float adv = c.glyph.metrics.horizontalAdvance * c.glyph.scale * tmp.font.faceInfo.scale * tmp.fontSize / tmp.font.faceInfo.pointSize
                + tmp.characterSpacing * 0.01f * tmp.fontSize;
            var m = tmp.margin;
            float box = tmp.rectTransform.rect.width - m.x - m.z;
            if (adv <= 0f || box <= 0f) return FallbackWidth;
            return Mathf.FloorToInt(box / adv - 0.25f);
        }
    }
}
