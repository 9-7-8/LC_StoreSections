using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace StoreSectionsMod
{
    /// <summary>The terminal's mouse wheel, smooth and the same number of lines per notch on every page.
    /// The game's wheel goes through the UI: the pointer is over the screen's text, so the event reaches the text's
    /// TMP_InputField first, which scrolls by (1 / lineCount) of the page per notch (a long page jumps further than a short
    /// one) inside a text area the same height as the text, and the ScrollRect (sensitivity 0.3, no inertia) may not get it at
    /// all. Here, while the terminal is in use, the wheel is read straight from the mouse and the page moves
    /// <see cref="Plugin.WheelLines"/> lines per notch, eased over a few frames; both UI handlers skip the terminal.
    /// PageUp / PageDown move a screen. A key that types nothing (Shift, Ctrl, Alt, F-keys, PageUp/Down ...) no longer
    /// throws the page to the bottom (the game does that on any key press, so it can show the line being typed).
    /// The game's own moves (to the top when a page opens, to the bottom when typing) and dragging the scrollbar win:
    /// an ease in progress stops when the page is moved by anything else.</summary>
    [HarmonyPatch]
    internal static class TerminalScroll
    {
        static Terminal term;
        static ScrollRect rect;
        static float target = -1f, lastSet = -1f;   // offset from the top, in the canvas's units; target < 0: not easing
        static float barBefore;
        static bool warned;   // this runs every frame: a failure is logged once

        const float FallbackLineHeight = 17f;   // the game's terminal, in the canvas's units
        const float WheelUnitsPerNotch = 120f;  // what Windows reports for one notch on some set-ups
        const float RawNotchThreshold = 20f;    // a reading this big is in those units, not in notches
        const float EaseRate = 18f;             // how fast the page closes in on its target (per second, exponential)
        const float ArrivedWithin = 0.5f;       // closer than this to the target: go there
        const float MovedByOther = 1f;          // further than this from where it was put: something else moved the page

        static bool On => Plugin.WheelLines != null && Plugin.WheelLines.Value > 0;

        static bool Ready(Terminal t)
        {
            if (t == null || t.screenText == null) return false;
            if (term != t || rect == null)
            {
                term = t;
                rect = t.screenText.GetComponentInParent<ScrollRect>();
                target = -1f;
            }
            return rect != null && rect.content != null;
        }

        static float Range()
        {
            var view = rect.viewport != null ? rect.viewport : (RectTransform)rect.transform;
            return Mathf.Max(0f, rect.content.rect.height - view.rect.height);
        }

        static float ViewHeight() => (rect.viewport != null ? rect.viewport : (RectTransform)rect.transform).rect.height;

        static float Offset(float range) => range <= 0f ? 0f : (1f - Mathf.Clamp01(rect.verticalNormalizedPosition)) * range;

        static void SetOffset(float offset, float range)
        {
            if (range > 0f) rect.verticalNormalizedPosition = 1f - Mathf.Clamp(offset, 0f, range) / range;
        }

        /// <summary>One line of the screen's text, in the canvas's units.</summary>
        static float LineHeight()
        {
            var tmp = term.screenText.textComponent;
            if (tmp == null) return FallbackLineHeight;
            var info = tmp.textInfo;
            if (info != null && info.lineCount > 1)
            {
                float h = tmp.preferredHeight / info.lineCount;
                if (h > 1f) return h;
            }
            return Mathf.Max(1f, tmp.fontSize * 1.1f);
        }

        /// <summary>The wheel's notches this frame. A notch reads 120 on some Windows set-ups and 1 on others.</summary>
        static float Notches()
        {
            var m = Mouse.current;
            if (m == null) return 0f;
            float y = m.scroll.ReadValue().y;
            if (Mathf.Abs(y) >= RawNotchThreshold) y /= WheelUnitsPerNotch;
            return y;
        }

        static bool MenuOpen()
        {
            var p = GameNetworkManager.Instance?.localPlayerController;
            return p != null && p.quickMenuManager != null && p.quickMenuManager.isMenuOpen;
        }

        static bool TypesNothing(Key k)
        {
            switch (k)
            {
                case Key.LeftShift:
                case Key.RightShift:
                case Key.LeftCtrl:
                case Key.RightCtrl:
                case Key.LeftAlt:
                case Key.RightAlt:
                case Key.LeftMeta:
                case Key.RightMeta:
                case Key.ContextMenu:
                case Key.CapsLock:
                case Key.NumLock:
                case Key.ScrollLock:
                case Key.PrintScreen:
                case Key.Pause:
                case Key.Insert:
                case Key.PageUp:
                case Key.PageDown:
                case Key.F1:
                case Key.F2:
                case Key.F3:
                case Key.F4:
                case Key.F5:
                case Key.F6:
                case Key.F7:
                case Key.F8:
                case Key.F9:
                case Key.F10:
                case Key.F11:
                case Key.F12:
                    return true;
            }
            return false;
        }

        /// <summary>True when every key pressed this frame types nothing (the game would still jump to the bottom).</summary>
        static bool OnlyNonTypingKeys()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.anyKey.wasPressedThisFrame) return false;
            bool any = false;
            foreach (var k in kb.allKeys)
            {
                if (k == null || !k.wasPressedThisFrame) continue;
                if (!TypesNothing(k.keyCode)) return false;
                any = true;
            }
            return any;
        }

        /// <summary>Where the page is before the game's Update, which throws it to the bottom on any key press.</summary>
        [HarmonyPatch(typeof(Terminal), nameof(Terminal.Update)), HarmonyPrefix]
        static void BeforeUpdate(Terminal __instance)
        {
            if (__instance != null && __instance.scrollBarVertical != null) barBefore = __instance.scrollBarVertical.value;
        }

        /// <summary>Each frame after the game's own scrolling: the wheel, PageUp/PageDown and the ease.</summary>
        [HarmonyPatch(typeof(Terminal), nameof(Terminal.Update)), HarmonyPostfix]
        static void AfterUpdate(Terminal __instance)
        {
            try { Tick(__instance); }
            catch (Exception e)
            {
                target = -1f;
                if (!warned) { warned = true; Plugin.Log.LogWarning("Terminal scrolling: " + e.Message); }
            }
        }

        static void Tick(Terminal t)
        {
            if (!On || t == null || !t.terminalInUse || !Ready(t)) { target = -1f; return; }

            // the game jumped to the bottom for a key that types nothing: put the page back
            if (barBefore != 0f && t.scrollBarVertical != null && t.scrollBarVertical.value == 0f && OnlyNonTypingKeys())
            {
                if (t.forceScrollbarCoroutine != null) { t.StopCoroutine(t.forceScrollbarCoroutine); t.forceScrollbarCoroutine = null; }
                t.scrollBarVertical.value = barBefore;
                if (target >= 0f) lastSet = Offset(Range());
            }

            float range = Range();
            float now = Offset(range);
            if (target >= 0f && Mathf.Abs(now - lastSet) > MovedByOther) target = -1f;   // moved by something else: it wins

            float move = 0f;
            if (!MenuOpen())
            {
                float notches = Notches();
                if (notches != 0f) move -= notches * Plugin.WheelLines.Value * LineHeight();
                var kb = Keyboard.current;
                if (kb != null)
                {
                    float page = Mathf.Max(LineHeight(), ViewHeight() - LineHeight());
                    if (kb.pageUpKey.wasPressedThisFrame) move -= page;
                    if (kb.pageDownKey.wasPressedThisFrame) move += page;
                }
            }
            if (move != 0f && range > 0f) target = Mathf.Clamp((target >= 0f ? target : now) + move, 0f, range);
            if (target < 0f) return;

            target = Mathf.Min(target, range);
            float next = !Plugin.SmoothScroll.Value || Mathf.Abs(target - now) < ArrivedWithin
                ? target
                : Mathf.Lerp(now, target, 1f - Mathf.Exp(-EaseRate * Time.deltaTime));
            SetOffset(next, range);
            lastSet = Offset(range);
            if (next == target) target = -1f;
        }

        /// <summary>The text's own wheel handler: not for the terminal while this mod scrolls it.</summary>
        [HarmonyPatch(typeof(TMP_InputField), nameof(TMP_InputField.OnScroll)), HarmonyPrefix]
        static bool FieldWheel(TMP_InputField __instance) => !(On && term != null && __instance == term.screenText);

        /// <summary>The scroll view's wheel handler: not for the terminal's while this mod scrolls it.</summary>
        [HarmonyPatch(typeof(ScrollRect), nameof(ScrollRect.OnScroll)), HarmonyPrefix]
        static bool ViewWheel(ScrollRect __instance) => !(On && rect != null && __instance == rect);
    }
}
