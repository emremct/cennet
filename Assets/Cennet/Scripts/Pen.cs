using System;
using System.Collections.Generic;
using UnityEngine;

namespace Cennet
{
    /// <summary>What the game would like the hand to do next. Shown as a dotted path when the hand hesitates; the test bot follows it too.</summary>
    public static class Guide
    {
        public static List<Vector2> path; public static bool hold; public static float since; public static float delay = 5; static Layer dots; static float shown; static List<Vector2> built;
        public static float botSpeed = 7; static float botT; static bool botDown; static List<Vector2> botPath;
        public static float z; public static void Path(List<Vector2> p, float wait = 5, float depth = 0) { path = p; z = depth; hold = false; since = G.T; delay = wait; }
        public static void Hold(bool h) { if (h != hold) since = G.T; hold = h; path = null; }
        /// <summary>Show the way at once.</summary>
        public static void Now() { urge = G.T + 3.5f; } static float urge;
        public static void None() { path = null; hold = false; since = G.T; }
        public static void Tick(Transform root)
        {
            if (G.down) since = G.T; bool want = path != null && (G.T - since > delay || G.T < urge);
            if (dots == null || dots.go == null) { dots = new Layer("guide", root, 850); dots.ink.boil = .3f; }
            if (path != built) { built = path; shown = 0; dots.ink.Clear(); if (path != null) { float L = Cv.Length(path); for (float s = 0; s < L; s += .26f) dots.ink.Dot(Cv.At(path, s, out _), .035f, new Color(.95f, .62f, .15f, 1)); } dots.Upload(); }
            shown = Mathf.MoveTowards(shown, want ? 1 : 0, G.dt * 1.5f); dots.t.localPosition = new Vector3(0, 0, z - .02f); dots.Alpha = shown * (.55f + .35f * Mathf.Sin(G.T * 3)); dots.go.SetActive(shown > 0);
            if (G.bot) { if (!G.botScreen.HasValue) Bot(); if (Hand.Pretend) Hand.Play(G.BotAt(), G.botHeld); }
        }
        static void Bot() // a patient imaginary player
        {
            if (path != null) { if (botPath != path) { botPath = path; botT = -.9f * botSpeed; } if (botT < 0) { botT += G.dt * botSpeed; G.botHeld = false; G.botWorld = path[0]; G.botWorld3 = new Vector3(path[0].x, path[0].y, z); return; } botT += G.dt * botSpeed; float L = Cv.Length(path); G.botWorld = Cv.At(path, Mathf.Min(botT, L), out _); G.botWorld3 = new Vector3(G.botWorld.x, G.botWorld.y, z); G.botHeld = botT < L + .3f; if (botT > L + 14) botPath = null; }
            else { botPath = null; G.botWorld3 = null; G.botHeld = hold && G.T - since > .5f || hold && G.botHeld; }
        }
    }

    public class Mark { public Vector2[] p; public Color c; public int chapter; public float w; }

    /// <summary>The pen in Cennet's hand. Everything it draws is remembered until the last page.</summary>
    public class Pen
    {
        public static readonly List<Mark> memory = new List<Mark>(); public static int chapter;
        public bool on = true, garden = true, glow; public Palette pal = Palette.MonoGold; public Color color = Palette.InkC; public float width = .045f, gardenSize = 1.35f, density = 1, z, maxLen = 60; public Kind kind = Kind.Ink; public int order = 20; public bool gardenUp;
        public Action<List<Vector2>> done; public Func<Vector2, bool> allow; public List<Vector2> cur; List<float> ws; Layer live; readonly Transform root; readonly Layer nib; public readonly List<Vector3> occupied = new List<Vector3>(); Vector2 sm; float len, grown; int seed = 11; public float drawn; public float nibAlpha = 1; float nibA; Vector2 lastNib;
        public readonly List<Layer> layers = new List<Layer>();
        public Pen(Transform r) { root = r; nib = new Layer("nib", r, 880); }
        public bool Drawing => cur != null; public bool Shown => on && nibA > .35f;
        public void Tick()
        {
            Vector2 w = G.World(z); float hgt = G.rig.Height;
            if (on && G.pressed) Begin(w); if (cur != null) { if (G.down && len < maxLen) Move(w); else End(); }
            Nib(w, hgt);
        }
        void Begin(Vector2 w) { cur = new List<Vector2> { w }; ws = new List<float> { .8f }; sm = w; len = grown = 0; live = new Layer("stroke", root, order); live.ink.kind = kind; layers.Add(live); }
        void Move(Vector2 w)
        {
            sm = Vector2.Lerp(sm, w, 1 - Mathf.Exp(-24 * G.dt)); Vector2 l = cur[cur.Count - 1]; float d = Vector2.Distance(l, sm); float sp = d / Mathf.Max(G.dt, 1e-3f); G.game.snd.Pen(Mathf.Clamp01(sp / 9)); if (d < .045f) return;
            cur.Add(sm); ws.Add(Mathf.Lerp(ws[ws.Count - 1], Mathf.Lerp(1.25f, .55f, Mathf.Clamp01(sp / 16)), .25f)); len += d; drawn += d; var v = G.rig.cam.WorldToViewportPoint(new Vector3(sm.x, sm.y, z)); G.game.snd.DrawNote(v.y, v.x * 1.2f - .6f); Redraw(); if (garden && len - grown > 2.6f) Grow(false);
        }
        void Redraw() { live.ink.Clear(); live.ink.kind = kind; live.ink.Stroke(cur, width, color, -99, 0, .04f, .05f, .12f, 0, .37f, ws); if (glow) { live.ink.kind = Kind.Glow; var c = color; c.a = .35f; live.ink.Stroke(cur, width * 4.5f, c, -99, 0, .05f, .05f, 0); } live.Upload(); }
        void Grow(bool last)
        {
            var part = new List<Vector2>(); float acc = 0; for (int i = 0; i < cur.Count; i++) { if (i > 0) acc += Vector2.Distance(cur[i], cur[i - 1]); if (acc >= grown - .02f) part.Add(cur[i]); } grown = len; if (part.Count < 3) return;
            var g = new Layer("garden", root, order - 2); layers.Add(g); g.ink.kind = pal.gold ? Kind.Gold : Kind.Ink; g.ink.second = pal.line; seed += 7; Motif.Garden(g.ink, part, pal, seed, G.T + .15f, 5, gardenSize, occupied, density, gardenUp, allow); g.Upload();
        }
        public void End()
        {
            var c = cur; cur = null; if (len < .12f) { UnityEngine.Object.Destroy(live.go); if (c != null && len < .12f) done?.Invoke(c); return; } if (garden) { cur = c; Grow(true); cur = null; }
            memory.Add(new Mark { p = Cv.Resample(c, 24).ToArray(), c = color, chapter = chapter, w = width }); done?.Invoke(c);
        }
        public void Cancel() { if (cur != null) { cur = null; UnityEngine.Object.Destroy(live.go); } }
        void Nib(Vector2 w, float h)
        {
            nibA = Mathf.MoveTowards(nibA, on ? nibAlpha : 0, G.dt * 3); nib.go.SetActive(nibA > .01f); if (nibA <= .01f) return; float s = h * .085f; nib.t.localPosition = new Vector3(w.x, w.y, z); nib.t.localScale = Vector3.one * s; Vector2 v = Vector2.ClampMagnitude((w - lastNib) / Mathf.Max(G.dt, .001f) / h, 1); lastNib = w; float tilt = Mathf.LerpAngle(nib.t.localEulerAngles.z, -v.x * 14 + (G.down ? 0 : 5), .15f); nib.t.localRotation = Quaternion.Euler(0, 0, tilt); nib.Alpha = nibA; var m = nib.ink; m.Clear(); m.boil = 0; float up = G.down ? 0 : .10f; Vector2 o = new Vector2(up * .5f, up); Vector2 x = Cv.Dir(.95f), y = new Vector2(-x.y, x.x);
            if (!G.down) m.Fill(Cv.Circle(new Vector2(.04f, -.01f), .10f, .035f, 12), new Color(0, 0, 0, .15f)); Color body = pal.gold ? Palette.Hex(0x2a2028) : Palette.Hex(0x16323a), line = pal.gold ? Palette.GoldC : Palette.InkC;
            var tip = new List<Vector2> { o, o + x * .26f + y * .055f, o + x * .26f - y * .055f }; m.Fill(tip, Palette.GoldC); m.Stroke(new[] { tip[1], tip[0], tip[2] }, .010f, line, -99, 0, 0, 0, 0); var b = new List<Vector2> { o + x * .26f + y * .06f, o + x * 1.35f + y * .075f, o + x * 1.42f, o + x * 1.35f - y * .075f, o + x * .26f - y * .06f }; m.Fill(b, body); b.Add(b[0]); m.Stroke(b, .012f, line, -99, 0, 0, 0, 0); m.Stroke(new[] { o + x * .34f + y * .03f, o + x * 1.28f + y * .042f }, .010f, new Color(1, 1, 1, .35f)); m.Stroke(new[] { o + x * .50f + y * .07f, o + x * .50f - y * .07f }, .022f, Palette.GoldC, -99, 0, 0, 0, 0); nib.Upload();
        }
        public void ClearOld(float leftOf) { for (int i = layers.Count - 1; i >= 0; i--) if (layers[i].go == null) layers.RemoveAt(i); }
    }
}
