using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Cennet
{
    /// <summary>Fullscreen, in a window on a computer and in a browser.</summary>
    public static class Full
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int CennetIsFull(); [DllImport("__Internal")] static extern int CennetCanFull(); [DllImport("__Internal")] static extern void CennetFull(); [DllImport("__Internal")] static extern int CennetPhone(); static int ph = -1; /// <summary>A phone or a tablet.</summary>
        public static bool Phone { get { if (ph < 0) ph = CennetPhone(); return ph == 1; } }
        static int can = -1; public static bool Can { get { if (can < 0) can = CennetCanFull(); return can == 1; } } public static bool On => CennetIsFull() == 1; public static void Toggle() { if (Can) CennetFull(); }
#else
        public static bool Phone => Application.isMobilePlatform || Bot.Has("-phone"); public static bool Can => !Application.isMobilePlatform; public static bool On => Screen.fullScreen;
        public static void Toggle() { var r = Screen.currentResolution; if (Screen.fullScreen) { var d = Screen.mainWindowDisplayInfo; int h = Mathf.RoundToInt(Mathf.Min(d.height, d.width * 9 / 16f) * .7f); Screen.fullScreenMode = FullScreenMode.Windowed; Screen.fullScreen = false; G.game.StartCoroutine(Shrink(h * 16 / 9, h)); } else Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow); }
#endif
#if !UNITY_WEBGL || UNITY_EDITOR
        // the Mac first has to finish its own animation, then the window may take its size
        static System.Collections.IEnumerator Shrink(int w, int h) { float e = Time.unscaledTime + 4; while (Screen.fullScreen && Time.unscaledTime < e) yield return null; yield return new WaitForSecondsRealtime(.3f); if (!Screen.fullScreen) Screen.SetResolution(w, h, FullScreenMode.Windowed); }
#endif
        public static string Label => On ? G.L("tam ekrandan çık", "leave fullscreen") : G.L("tam ekran", "fullscreen");
    }

    /// <summary>Two small signs in the top right corner: fullscreen and the menu. Faint, until the pointer comes near.</summary>
    public class Corner
    {
        readonly Layer full, menu; readonly Transform t; const float D = 1.1f; float a; public bool near, hold; bool was, drawnOn; readonly Menu m;
        public Corner(Menu mn) { m = mn; t = new GameObject("Corner").transform; t.SetParent(G.rig.t, false); t.localPosition = new Vector3(0, 0, D); full = Sign("full", 5200); menu = Sign("menusign", 5200); Lines(menu.ink, new[] { Cv.P(-.62f, .5f, .62f, .5f), Cv.P(-.62f, 0, .62f, 0), Cv.P(-.62f, -.5f, .62f, -.5f) }); menu.Upload(); Arrows(false); }
        Layer Sign(string n, int o) { var l = new Layer(n, t, o); l.go.layer = 5; l.ink.boil = .3f; return l; }
        static void Lines(InkMesh k, IEnumerable<List<Vector2>> ls) { k.Clear(); k.boil = .3f; foreach (var l in ls) k.Stroke(l, .15f, new Color(.03f, .02f, .04f, .75f), -99, 0, 0, 0, 0); foreach (var l in ls) k.Stroke(l, .075f, Palette.Hex(0xfaf0dc), -99, 0, 0, 0, 0); }
        void Arrows(bool on) { drawnOn = on; var ls = new List<List<Vector2>>(); for (int i = 0; i < 4; i++) { float x = i % 2 * 2 - 1, y = i / 2 * 2 - 1, o = on ? .22f : .66f, e = on ? .66f : .22f; ls.Add(Cv.P(x * e, y * o, x * o, y * o, x * o, y * e)); } Lines(full.ink, ls); full.Upload(); }
        /// <summary>Returns true while the pointer belongs to the corner and not to the pen.</summary>
        public bool Tick()
        {
            if (G.bot) { t.gameObject.SetActive(false); return false; }
            var cam = G.rig.cam; float hh = D * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad), hw = hh * cam.aspect, big = Hand.Touch ? 1.75f : 1, s = hh * .042f * big, pad = hh * .105f * (Hand.Touch ? 1.9f : 1); bool can = Full.Can; menu.t.localPosition = new Vector3(hw - pad, hh - pad, 0); full.t.localPosition = new Vector3(hw - pad - hh * .15f * big, hh - pad, 0); full.go.SetActive(can);
            var p = Pointer.current; Vector2 q = p != null ? p.position.ReadValue() : new Vector2(-999, -999); float H = Screen.height, u = H * .5f / hh; Vector2 C(Layer l) => new Vector2(Screen.width * .5f + l.t.localPosition.x * u, H * .5f + l.t.localPosition.y * u); float r = H * .036f * big; bool om = Vector2.Distance(q, C(menu)) < r, of = can && Vector2.Distance(q, C(full)) < r; near = Vector2.Distance(q, C(menu)) < H * .17f;
            bool now = p != null && (p.press.isPressed || p.press.wasPressedThisFrame), click = now && !was; was = now; if (click && (om || of)) { hold = true; if (om) m.Toggle(); else Full.Toggle(); } if (!now) hold = false;
            a = Mathf.MoveTowards(a, m.Open ? .9f : near ? 1 : .55f, Time.unscaledDeltaTime * 3); menu.Alpha = om ? 1 : a * .9f; full.Alpha = of ? 1 : a * .9f; menu.t.localScale = Vector3.one * s * (om ? 1.2f : 1); full.t.localScale = Vector3.one * s * (of ? 1.2f : 1); if (can && Full.On != drawnOn) Arrows(!drawnOn); return hold || om || of;
        }
    }
}
