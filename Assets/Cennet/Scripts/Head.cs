using System.Collections.Generic;
using UnityEngine;

namespace Cennet
{
    /// <summary>Colours of a figure. Cennet's hair is the clock of the story: ink, copper, pink.</summary>
    public class Look
    {
        public Color skin = Palette.Hex(0xf7efe0), blush = new Color(0, 0, 0, 0), ink = Palette.InkC, hair = Palette.Hex(0x221c26), hair2 = Palette.Hex(0x3a3140), hair3 = Palette.Hex(0x6b5f70), lip = Palette.Hex(0xcdbfb4), iris = Palette.Hex(0x5a3a26), gold = Palette.InkC, brow = Palette.InkC, white = Palette.White, nail = Palette.Turq, dress = Palette.Hex(0xf3ead8), stone = Palette.Garnet;
        public bool leafDress; public float hairLen = 1.75f, young, wave = 1; public bool glasses = true, ring = true; public Kind lineKind = Kind.Ink; public float lineW = 1, pattern; // pattern: how much zentangle lives in the hair
        public Look Copy() => (Look)MemberwiseClone();
        public static Look InkLook => new Look();
        public static Look Dark => new Look { skin = Palette.Hex(0xf2d3b8), blush = Palette.Hex(0xe08a78), hair = Palette.Hex(0x2a1a18), hair2 = Palette.Hex(0x4a2c24), hair3 = Palette.Hex(0x8a5a40), lip = Palette.Hex(0xc4685f), gold = Palette.GoldC, brow = Palette.Hex(0x33201c), leafDress = true };
        public static Look Copper => new Look { skin = Palette.Hex(0xf4d2b4), blush = Palette.Hex(0xe58a70), hair = Palette.Hex(0x8e3514), hair2 = Palette.Hex(0xd0662a), hair3 = Palette.Hex(0xf5a562), lip = Palette.Hex(0xc9605a), gold = Palette.GoldC, brow = Palette.Hex(0x4a2a20), leafDress = true };
        public static Look Pinkish => new Look { skin = Palette.Hex(0xf6d6bd), blush = Palette.Hex(0xec8a80), hair = Palette.Hex(0xb02a4a), hair2 = Palette.Hex(0xe85a62), hair3 = Palette.Hex(0xffa07a), lip = Palette.Hex(0xd45a68), gold = Palette.GoldC, brow = Palette.Hex(0x4a2a28), leafDress = true, hairLen = 2.7f };
        public static Look Gold => new Look { skin = Palette.Hex(0x17121a), hair = Palette.Hex(0x0d0a10), hair2 = Palette.GoldC, hair3 = Palette.Hex(0xf0dfb0), ink = Palette.GoldC, lip = Palette.Hex(0x3a2818), iris = Palette.GoldC, gold = Palette.Hex(0xffe9b0, 1.6f), brow = Palette.GoldC, white = Palette.Hex(0xf0dfb0), dress = Palette.Hex(0x17121a), lineKind = Kind.Gold, nail = Palette.GoldC, stone = Palette.GoldC };
        public static Look Child => new Look { young = 1, wave = .6f, glasses = false, ring = false, hairLen = 1.25f, skin = Palette.Hex(0xfbf3e4), hair = Palette.Hex(0x2a2230), dress = Palette.Yellow, lineW = 1.35f, blush = Palette.Hex(0xf0988a), lip = Palette.Hex(0xc96a62) };
        public static Look Lerp(Look a, Look b, float t)
        {
            if (t <= 0) return a; if (t >= 1) return b; var r = b.Copy(); System.Func<Color, Color, Color> L = (x, y) => Color.Lerp(x, y, t);
            r.skin = L(a.skin, b.skin); r.blush = L(a.blush.a > 0 ? a.blush : new Color(b.blush.r, b.blush.g, b.blush.b, 0), b.blush); r.ink = L(a.ink, b.ink); r.hair = L(a.hair, b.hair); r.hair2 = L(a.hair2, b.hair2); r.hair3 = L(a.hair3, b.hair3); r.lip = L(a.lip, b.lip); r.iris = L(a.iris, b.iris); r.gold = L(a.gold, b.gold); r.brow = L(a.brow, b.brow); r.dress = L(a.dress, b.dress); r.hairLen = Mathf.Lerp(a.hairLen, b.hairLen, t); r.nail = L(a.nail, b.nail); r.pattern = Mathf.Lerp(a.pattern, b.pattern, t); r.wave = Mathf.Lerp(a.wave, b.wave, t); return r;
        }
    }

    /// <summary>What the face is doing right now. Units: 1 is half the width of the face.</summary>
    public struct Mood
    {
        public float yaw, pitch, roll, blink, smile, open, brow, sad, squint; public Vector2 gaze, flow; public float wave;
        public static Mood Calm => new Mood { smile = .28f };
    }

    /// <summary>The face, front to three-quarter. Proportions were measured from photographs; the rest is drawn.</summary>
    public static class Head
    {
        static Mood M; static float cy, sy, sp, yg; static Vector2 pos; static float sc, rs, rc;
        static Vector2 T(float x, float y, float z) // features sit on a sphere, so that the head can turn
        {
            if (yg > 0 && z > .1f) { if (y < .25f) y = .25f - (.25f - y) * (1 - .19f * yg); if (y < -.45f) x *= 1 - .06f * yg; }
            float X = x * cy + z * sy, Y = y + z * sp + x * sy * .03f; X *= sc; Y *= sc; return pos + new Vector2(rc * X - rs * Y, rs * X + rc * Y);
        }
        static List<Vector2> S(float z, int sub, bool closed, params float[] v) { var l = Cv.Smooth(Cv.P(v), sub, closed); for (int i = 0; i < l.Count; i++) l[i] = T(l[i].x, l[i].y, z); return l; }
        static List<Vector2> S3(int sub, bool closed, params float[] v) { var l = new List<Vector2>(); for (int i = 0; i + 2 < v.Length; i += 3) l.Add(T(v[i], v[i + 1], v[i + 2])); return Cv.Smooth(l, sub, closed); }

        public static void Setup(Vector2 p, float scale, Mood m) { M = m; pos = p; sc = scale; cy = Mathf.Cos(m.yaw); sy = Mathf.Sin(m.yaw); sp = Mathf.Sin(m.pitch); rs = Mathf.Sin(m.roll); rc = Mathf.Cos(m.roll); }
        public static Vector2 Point(float x, float y, float z) => T(x, y, z);

        static Vector2 Flow(float t, float seed, float time, float side = 0) // wind and movement bend the hair more towards the tips
        {
            float a = t * t, fx = M.flow.x; if (side != 0 && fx * side < 0) fx *= .22f; // never across the face
            return new Vector2(fx * a + Mathf.Sin(time * 1.3f + seed * 9 + t * 3) * .05f * a * (1 + M.wave), M.flow.y * a + Mathf.Sin(time * 1.1f + seed * 5) * .02f * a);
        }
        static readonly float[] KY = { 1.86f, 1.74f, 1.32f, .66f, -.05f, -.55f, -.85f, -1f };
        /// <summary>One lock from the crown to the tips. s: 0 against the face, 1 outermost.</summary>
        static List<Vector2> LockPath(float side, float s, float L, float time, float seed, float z, float wave, int sub = 5)
        {
            var l = new List<Vector2>(8); float ph = seed * 6.28f;
            for (int i = 0; i < 8; i++)
            {
                float t = i / 7f, y = i < 5 ? KY[i] - (i == 0 ? 0 : i == 1 ? .10f * s : i == 2 ? .06f * s : 0) : KY[i] * L * (1 + (seed - .5f) * .12f);
                float inX = i == 0 ? .02f : i == 1 ? .46f : i == 2 ? .88f : i == 3 ? 1.0f : i == 4 ? 1.0f : i == 5 ? .95f : i == 6 ? .92f : .86f, outX = i == 0 ? .16f : i == 1 ? .84f : i == 2 ? 1.20f : i == 3 ? 1.33f : i == 4 ? 1.40f : i == 5 ? 1.52f : i == 6 ? 1.62f : 1.66f;
                float w = wave * Mathf.Clamp01((1.0f - y) * .7f) * (.5f + .5f * t); float x = Mathf.Lerp(inX, outX, s) + (Mathf.Sin(y * 3.3f + s * 1.2f + ph * .25f) * 1.35f + Mathf.Sin(y * 7.1f + ph) * .35f) * w; Vector2 f = Flow(t, seed, time, z > 0 ? side : 0);
                l.Add(T(side * x + f.x, y + f.y, Mathf.Lerp(.3f, z, Mathf.Clamp01(t * 2))));
            }
            return Cv.Smooth(l, sub);
        }
        static void Lock(InkMesh m, Look k, List<Vector2> p, float w, Color c, float seed, float q, Pat pat = 0)
        {
            float[] ws = new float[p.Count]; for (int i = 0; i < ws.Length; i++) { float t = i / (ws.Length - 1f); ws[i] = Mathf.Min(1, .45f + t * 2.2f) * Mathf.Pow(Mathf.Clamp01((1 - t) * 2.3f), .95f); }
            for (int i = 0; i < ws.Length; i++) ws[i] = ws[i] * w + sc * .009f * k.lineW; m.Stroke(p, 1, Color.Lerp(k.hair, k.ink, .75f), -99, 0, 0, 0, 0, 0, seed, ws); for (int i = 0; i < ws.Length; i++) ws[i] = Mathf.Max(.0002f, ws[i] - sc * .011f * k.lineW);
            Color s2 = m.second; if (pat != 0) m.second = k.hair3; m.Stroke(p, 1, c, -99, 0, 0, 0, 0, pat, seed, ws); m.second = s2;
            if (pat == 0 && q > .5f) for (int j = 0; j < 8; j++) { float o = (j - 3.5f) * .245f; var l = new List<Vector2>(p.Count); for (int i = 1 + j % 3; i < p.Count - 1 - j % 4; i++) { Vector2 d = (p[i + 1] - p[i - 1]).normalized; l.Add(p[i] + new Vector2(-d.y, d.x) * ws[i] * o); } m.Stroke(l, sc * (j == 2 ? .012f : .0065f), j == 2 || j == 5 ? Fade(k.hair3, .8f) : j == 3 || j == 7 ? Fade(k.ink, .55f) : Color.Lerp(k.hair2, k.hair3, .3f), -99, 0, .3f, .5f, .3f, 0, seed); }
            else if (pat == 0) { var l = new List<Vector2>(p.Count); for (int i = 2; i < p.Count - 3; i++) { Vector2 d = (p[i + 1] - p[i - 1]).normalized; l.Add(p[i] + new Vector2(-d.y, d.x) * ws[i] * (seed - .5f)); } m.Stroke(l, sc * .016f, seed > .5f ? k.hair3 : k.hair2, -99, 0, .3f, .5f, 0, 0, seed); }
        }
        static readonly Pat[] hairPats = { Pat.Stripes, Pat.Scales, Pat.Solid, Pat.Waves, Pat.Dots, Pat.Solid, Pat.Feather, Pat.Checker };

        public static void Back(InkMesh m, Look k, float q, float time)
        {
            yg = 0;
            m.kind = Kind.Ink; float L = k.hairLen; var o = new List<Vector2>(); System.Action<float, float, float> add = (x, y, t) => { Vector2 f = Flow(t, x, time); o.Add(T(x + f.x, y + f.y, -.15f)); };
            add(0, 1.93f, 0); add(.62f, 1.82f, 0); add(1.12f, 1.42f, .1f); add(1.27f, .62f, .25f); add(1.30f, -.3f, .4f); add(1.30f, -L * .62f, .7f); add(.8f, -L * .8f, .8f); add(0, -L * .84f, .8f); add(-.8f, -L * .8f, .8f); add(-1.30f, -L * .62f, .7f); add(-1.30f, -.3f, .4f); add(-1.27f, .62f, .25f); add(-1.12f, 1.42f, .1f); add(-.62f, 1.82f, 0);
            Color dk = Color.Lerp(k.hair, k.ink, .45f); m.Fill(Cv.Smooth(o, 4, true), dk);
            int c = q > .5f ? 8 : 5; for (int i = 0; i < c; i++) for (int e = -1; e <= 1; e += 2) { float s = i / (c - 1f), seed = (i * .618f + (e > 0 ? .3f : 0)) % 1; Lock(m, k, LockPath(e, -.62f + s * 1.62f, L * (1.0f - .06f * (1 - s)), time, seed, -.2f, .11f * k.wave), sc * (q > .5f ? .17f : .22f), Color.Lerp(dk, k.hair, .4f + .4f * seed), seed, q); }
        }

        public static void Face(InkMesh m, Look k, float q, float time)
        {
            yg = k.young; float lw = sc * .024f * k.lineW; Kind keep = m.kind; m.kind = k.lineKind;
            var face = S3(6, true, -1.0f, .55f, .15f, -1.0f, .05f, .2f, -.97f, -.45f, .25f, -.82f, -.91f, .3f, -.50f, -1.25f, .38f, 0, -1.39f, .42f, .50f, -1.25f, .38f, .82f, -.91f, .3f, .97f, -.45f, .25f, 1.0f, .05f, .2f, 1.0f, .55f, .15f, .8f, 1.25f, .2f, 0, 1.5f, .3f, -.8f, 1.25f, .2f);
            m.kind = Kind.Ink; m.Fill(face, k.skin); m.kind = k.lineKind;
            // soft shadow of the fringe and the side of the face
            Color sh = Color.Lerp(k.skin, k.ink, .28f); sh.a = .33f; m.Fill(S(.55f, 5, true, -.95f, 1.2f, -.95f, .72f, -.4f, .86f, .1f, .82f, .6f, .86f, .95f, .72f, .95f, 1.2f), sh, 0, 1.6f, -99, 0, null, 0, true);
            if (k.blush.a > .01f) for (int i = -1; i <= 1; i += 2) for (int r = 3; r > 0; r--) { Color b = k.blush; b.a *= .13f; m.Fill(Moved(i * .60f, -.36f, .3f * r / 3f + .06f, .2f * r / 3f + .05f), b); }
            if (q > .9f) { for (int i = 0; i < 9; i++) { float y = -.5f - i * .075f; m.Stroke(new[] { T(.93f - i * .045f, y, .25f), T(.80f - i * .05f, y - .05f, .35f) }, sc * .006f, Fade(k.ink, .45f), -99, 0, .2f, .6f, 0); } }
            var jaw = S3(6, false, -1.0f, .55f, .15f, -1.0f, .05f, .2f, -.97f, -.45f, .25f, -.82f, -.91f, .3f, -.50f, -1.25f, .38f, 0, -1.39f, .42f, .50f, -1.25f, .38f, .82f, -.91f, .3f, .97f, -.45f, .25f, 1.0f, .05f, .2f, 1.0f, .55f, .15f);
            m.Stroke(jaw, lw * 1.05f, k.ink, -99, 0, .1f, .1f, .35f, 0, .3f);

            for (int e = -1; e <= 1; e += 2) EyeAt(m, k, e, q, lw);
            for (int e = -1; e <= 1; e += 2) Brow(m, k, e, q, lw);
            // nose
            m.Stroke(S3(5, false, -.20f, -.14f, .85f, -.235f, -.27f, .84f, -.14f, -.325f, .92f), lw * .75f, Fade(k.ink, .85f), -99, 0, .5f, .4f); m.Stroke(S3(5, false, .20f, -.14f, .85f, .235f, -.27f, .84f, .14f, -.325f, .92f), lw * .75f, Fade(k.ink, .85f), -99, 0, .5f, .4f);
            m.Stroke(S3(5, false, -.10f, -.33f, .97f, 0, -.365f, 1.02f, .10f, -.33f, .97f), lw * .8f, Fade(k.ink, .9f), -99, 0, .4f, .4f); m.Stroke(S3(5, false, -.17f, -.285f, .92f, -.12f, -.27f, .96f, -.08f, -.30f, .97f), lw * .95f, k.ink, -99, 0, .4f, .4f); m.Stroke(S3(5, false, .17f, -.285f, .92f, .12f, -.27f, .96f, .08f, -.30f, .97f), lw * .95f, k.ink, -99, 0, .4f, .4f);
            if (q > .5f) m.Stroke(S3(5, false, .05f, .22f, .95f, .075f, 0, 1.0f, .06f, -.18f, 1.08f), lw * .4f, Fade(k.ink, .35f), -99, 0, .5f, .5f);
            if (k.ring) { m.kind = Kind.Gold; m.Stroke(Cv.Circle(T(-.215f, -.265f, .88f), sc * .042f, sc * .055f, 14, 1.2f, 4.6f), lw * .55f, k.gold); m.kind = k.lineKind; }
            Mouth(m, k, q, lw);
            if (k.glasses) Glasses(m, k, q, lw);
            m.kind = keep;
        }
        static Color Fade(Color c, float a) { c.a *= a; return c; }
        static List<Vector2> Moved(float x, float y, float rx, float ry) { var l = Cv.Circle(Vector2.zero, rx, ry, 18); for (int i = 0; i < l.Count; i++) l[i] = T(l[i].x + x, l[i].y + y, .62f); return l; }

        static void EyeAt(InkMesh m, Look k, int e, float q, float lw)
        {
            float cx = e * .515f, y0 = .30f - .04f * k.young, w = .275f + .035f * k.young, z = .80f; float op = Mathf.Clamp01(1 - M.blink) * (1 - .35f * M.squint); float up = (.140f + .055f * k.young) * op + .01f, lo = (.108f + .03f * k.young) * Mathf.Max(op, .08f) - .02f * M.smile; float shut = 1 - op; y0 -= shut * .06f;
            System.Func<float, float, Vector2> E = (a, b) => T(cx + a * w * e, y0 + b, z); // a: -1 inner corner, +1 outer corner
            var u = new List<Vector2>(); var d = new List<Vector2>(); int n = 14;
            for (int i = 0; i <= n; i++) { float a = i / (float)n * 2 - 1, h = Mathf.Pow(Mathf.Max(0, 1 - a * a), .62f); float tilt = .025f * a; u.Add(E(a, up * h * (1 - .10f * a) + tilt)); d.Add(E(a, -lo * h * (1 + .12f * a) + tilt - (shut > .6f ? .03f * h : 0))); }
            if (op > .12f)
            {
                var sh = new List<Vector2>(u); for (int i = n - 1; i > 0; i--) sh.Add(d[i]); m.Fill(sh, k.white);
                // iris, clipped by the lids by clamping its outline between them
                float r = .140f + .035f * k.young; Vector2 g = new Vector2(M.gaze.x * .10f, M.gaze.y * .055f + .012f); System.Func<float, List<Vector2>> disc = rr => { var c = new List<Vector2>(); for (int i = 0; i < 28; i++) { float an = i * 6.28318f / 28, x = g.x + Mathf.Cos(an) * rr, y = g.y + Mathf.Sin(an) * rr; float a = Mathf.Clamp(x * e / w, -1, 1), h = Mathf.Pow(Mathf.Max(0, 1 - a * a), .62f), tl = .025f * a; y = Mathf.Clamp(y, -lo * h * (1 + .12f * a) + tl + .004f, up * h * (1 - .10f * a) + tl - .004f); c.Add(T(cx + x, y0 + y, z)); } return c; };
                m.Fill(disc(r), Color.Lerp(k.iris, Color.black, .55f)); m.Fill(disc(r * .86f), k.iris); if (q > .5f) { Color li = Color.Lerp(k.iris, k.hair3, .55f); for (int i = 0; i < 16; i++) { float an = -2.8f + i * .16f; Vector2 a = new Vector2(Mathf.Cos(an), Mathf.Sin(an)); if (g.y + a.y * r * .8f > -lo * .9f) m.Stroke(new[] { T(cx + g.x + a.x * r * .45f, y0 + g.y + a.y * r * .45f, z), T(cx + g.x + a.x * r * .8f, y0 + g.y + a.y * r * .8f, z) }, sc * .007f, li, -99, 0, .3f, .4f, 0); } }
                m.Fill(disc(r * .50f), Color.Lerp(Palette.InkC, Color.black, .3f)); if (op > .45f) { m.Dot(T(cx + g.x + .055f, y0 + g.y + .060f * op, z), sc * .034f, Palette.White); m.Dot(T(cx + g.x - .055f, y0 + g.y - .05f * op, z), sc * .016f, new Color(1, 1, 1, .7f)); }
                Color s = k.ink; s.a = .22f; var ls = new List<Vector2>(u); for (int i = n; i >= 0; i--) ls.Add(Vector2.Lerp(u[i], d[i], .28f)); m.Fill(ls, s);
            }
            m.Stroke(u, lw * 1.75f, k.ink, -99, 0, .35f, .16f, .1f, 0, .2f); Vector2 o = E(1, .025f); m.Stroke(new[] { E(.86f, up * .45f + .02f), o, E(1.20f, .085f - shut * .06f) }, lw * 1.0f, k.ink, -99, 0, 0, .7f, 0);
            m.Stroke(d, lw * .62f, Fade(k.ink, .8f), -99, 0, .5f, .15f, .1f, 0, .4f);
            var cr = new List<Vector2>(); for (int i = 1; i < n; i++) { float a = i / (float)n * 2 - 1, h = Mathf.Pow(Mathf.Max(0, 1 - a * a), .55f); cr.Add(E(a * 1.02f, up * h + .062f * (1 - shut * .6f) + .03f * a)); } m.Stroke(cr, lw * .5f, Fade(k.ink, .75f), -99, 0, .4f, .3f);
            if (q > .5f) for (int i = 0; i < 6; i++) { float a = .15f + i * .17f; float h = Mathf.Pow(Mathf.Max(0, 1 - a * a), .62f); float yy = up * h * (1 - .1f * a) + .025f * a; m.Stroke(new[] { E(a, yy), E(a + .07f, yy + .035f - shut * .06f), E(a + .17f, yy + .062f - shut * .11f) }, lw * .55f, k.ink, -99, 0, 0, .8f, 0); }
        }
        static void Brow(InkMesh m, Look k, int e, float q, float lw)
        {
            float r = M.brow * .09f + .05f * k.young, sad = M.sad * .10f; var top = Cv.Smooth(new List<Vector2> { T(e * .225f, .665f + r + sad, .85f), T(e * .40f, .735f + r + sad * .4f, .85f), T(e * .64f, .770f + r, .75f), T(e * .82f, .715f + r - sad * .3f, .62f), T(e * .92f, .630f + r - sad * .5f, .52f) }, 5); var bot = Cv.Smooth(new List<Vector2> { T(e * .235f, .550f + r + sad, .85f), T(e * .42f, .600f + r + sad * .4f, .85f), T(e * .64f, .662f + r, .75f), T(e * .82f, .660f + r - sad * .3f, .62f), T(e * .92f, .624f + r - sad * .5f, .52f) }, 5);
            var sh = new List<Vector2>(top); for (int i = bot.Count - 1; i >= 0; i--) sh.Add(bot[i]); Color f = k.brow; f.a = .9f; m.Fill(sh, f);
            int n = q > .5f ? 26 : 9; for (int i = 0; i < n; i++) { float t = (i + .3f) / n; int a = Mathf.Min(top.Count - 2, (int)(t * (top.Count - 1))), b = Mathf.Min(top.Count - 1, a + 2); m.Stroke(new[] { Vector2.Lerp(bot[a], top[a], .1f + .3f * ((i * .37f) % 1)), Vector2.Lerp(bot[b], top[b], .8f + .3f * ((i * .61f) % 1)) }, lw * .55f, k.brow, -99, 0, .2f, .6f, 0); }
        }
        static void Mouth(InkMesh m, Look k, float q, float lw)
        {
            float s = M.smile, w = (.375f + .06f * s) * (1 - .28f * k.young), c = -.715f + .085f * s, mid = -.725f - .045f * s, op = M.open * .16f; float z = .84f;
            var up = S(z, 6, false, -w, c, -.20f, -.655f - .02f * s, -.07f, -.622f - .02f * s, 0, -.645f - .02f * s, .07f, -.622f - .02f * s, .20f, -.655f - .02f * s, w, c); var lineU = S(z, 6, false, -w, c, -.16f, mid + .008f, 0, mid - .012f, .16f, mid + .008f, w, c); var lineL = S(z, 6, false, -w, c, -.16f, mid - op, 0, mid - .015f - op * 1.15f, .16f, mid - op, w, c); var lo = S(z, 6, false, -w * .9f, c - .015f, -.17f, -.855f - .03f * s * .5f - op, 0, -.888f - .015f * s - op, .17f, -.855f - .015f * s - op, w * .9f, c - .015f);
            if (op > .01f) { var g = new List<Vector2>(lineU); for (int i = lineL.Count - 1; i >= 0; i--) g.Add(lineL[i]); m.Fill(g, Palette.Hex(0x3a1018)); }
            var a = new List<Vector2>(up); for (int i = lineU.Count - 1; i >= 0; i--) a.Add(lineU[i]); m.Fill(a, Color.Lerp(k.lip, k.ink, .14f)); var b = new List<Vector2>(lineL); for (int i = lo.Count - 1; i >= 0; i--) b.Add(lo[i]); m.Fill(b, k.lip);
            m.Stroke(lineU, lw * .95f, k.ink, -99, 0, .3f, .3f, .2f, 0, .1f); if (op > .01f) m.Stroke(lineL, lw * .5f, k.ink, -99, 0, .3f, .3f); m.Stroke(up, lw * .38f, Fade(k.ink, .6f), -99, 0, .4f, .4f); m.Stroke(lo, lw * .5f, Fade(k.ink, .6f), -99, 0, .5f, .5f);
            if (q > .5f) { m.Stroke(S(z, 4, false, -.10f, -.80f - op, .02f, -.812f - op, .12f, -.798f - op), lw * .8f, new Color(1, 1, 1, .35f), -99, 0, .5f, .5f); m.Stroke(S(z, 4, false, -.15f, -.945f - op, 0, -.965f - op, .15f, -.945f - op), lw * .4f, Fade(k.ink, .4f), -99, 0, .5f, .5f); for (int e = -1; e <= 1; e += 2) m.Stroke(S(z - .05f, 4, false, e * (w + .015f), c + .04f, e * (w + .045f), c + .005f, e * (w + .02f), c - .03f), lw * .45f, Fade(k.ink, .3f + .4f * Mathf.Clamp01(s)), -99, 0, .4f, .4f); }
        }
        static void Glasses(InkMesh m, Look k, float q, float lw)
        {
            float z = .97f; m.kind = Kind.Gold;
            for (int e = -1; e <= 1; e += 2)
            {
                var c = Cv.Circle(Vector2.zero, .425f, .425f, 44); for (int i = 0; i < c.Count; i++) c[i] = T(c[i].x + e * .565f, c[i].y + .115f, z - .22f * Mathf.Abs(c[i].x + e * .565f)); m.Fill(c, new Color(1, 1, 1, .07f));
                if (q > .5f) for (int j = 0; j < 2; j++) { float o = j * .10f; m.Stroke(new[] { T(e * .565f - .24f + o, -.06f - .05f * j, z - .1f), T(e * .565f + .02f + o, -.10f - .05f * j, z - .1f) }, sc * (.016f - .006f * j), new Color(1, 1, 1, .5f), -99, 0, .4f, .6f, 0); }
                m.Stroke(c, lw * .72f, k.gold, -99, 0, 0, 0, 0); var hl = Cv.Circle(Vector2.zero, .425f, .425f, 14, 1.9f, .9f); for (int i = 0; i < hl.Count; i++) hl[i] = T(hl[i].x + e * .565f, hl[i].y + .115f, z - .22f * Mathf.Abs(hl[i].x + e * .565f)); m.Stroke(hl, lw * .4f, new Color(1, .97f, .85f, .9f), -99, 0, .4f, .4f, 0);
                m.Stroke(S3(4, false, e * .985f, .17f, .75f, e * 1.03f, .19f, .55f, e * 1.06f, .20f, .1f), lw * .9f, k.gold, -99, 0, 0, 0, 0);
            }
            m.Stroke(S3(6, false, -.165f, .245f, .95f, -.08f, .285f, 1.0f, .08f, .285f, 1.0f, .165f, .245f, .95f), lw * .72f, k.gold, -99, 0, 0, 0, 0); m.kind = k.lineKind;
        }

        public static void Front(InkMesh m, Look k, float q, float time)
        {
            yg = 0; float lw = sc * .02f * k.lineW, L = k.hairLen; m.kind = Kind.Ink; if (k.lineKind == Kind.Gold) m.kind = Kind.Gold;
            m.Fill(S3(6, true, -1.31f, .75f, .1f, -1.15f, 1.42f, .15f, -.63f, 1.83f, .2f, 0, 1.94f, .25f, .63f, 1.83f, .2f, 1.15f, 1.42f, .15f, 1.31f, .75f, .1f, 1.02f, .8f, .3f, .9f, 1.25f, .4f, 0, 1.5f, .5f, -.9f, 1.25f, .4f, -1.02f, .8f, .3f), k.hair);
            int c = q > .5f ? 6 : 4;
            for (int i = 0; i < c; i++) for (int e = -1; e <= 1; e += 2)
            {   // the curtains: outer locks first, the ones that touch the face last
                float s = 1 - i / (c - 1f), seed = (i * .618f + (e > 0 ? .37f : .11f)) % 1; Pat pt = k.pattern > seed ? hairPats[(i * 2 + (e > 0 ? 1 : 0)) % 8] : 0;
                Lock(m, k, LockPath(e, s * .92f + .02f, L * (1 + .04f * Mathf.Sin(seed * 30)), time, seed, .35f, .10f * k.wave), sc * (q > .5f ? .15f : .19f) * (1 - .25f * (1 - s)), Color.Lerp(k.hair, k.hair2, .25f + .55f * seed), seed, q, pt);
            }
            // the fringe: short, straight, a little sheer
            System.Func<float, float> low = x => 1.0f + .03f * Mathf.Sin(x * 9 + 1) + .05f * x * x; var cap = new List<Vector2>(); int jn = q > .5f ? 64 : 26;
            for (int i = 0; i <= jn; i++) { float x = Mathf.Lerp(-.99f, .99f, i / (float)jn), sd = (i * .618f) % 1; Vector2 f = Flow(.42f, x, time); cap.Add(T(x + f.x * .4f, low(x) + (i % 2 == 0 ? .11f * sd : -.05f * sd) + (sd > .86f ? .10f : 0), .74f)); }
            cap.Add(T(1.07f, 1.34f, .4f)); cap.Add(T(.80f, 1.70f, .3f)); cap.Add(T(.28f, 1.90f, .3f)); cap.Add(T(-.28f, 1.90f, .3f)); cap.Add(T(-.80f, 1.70f, .3f)); cap.Add(T(-1.07f, 1.34f, .4f)); m.Fill(cap, k.hair);
            int fn = q > .5f ? 92 : 24; for (int i = 0; i < fn; i++)
            {
                float x = Mathf.Lerp(-.97f, .97f, (i + .5f) / fn), sd = (i * .618f) % 1, sd2 = (i * .377f) % 1; Vector2 f = Flow(.42f, x, time); int tone = i % 6; Color c3 = tone == 0 ? k.hair3 : tone == 3 ? Fade(k.ink, .8f) : tone == 5 ? k.hair : k.hair2;
                m.Stroke(Cv.Smooth(new List<Vector2> { T(x * .24f, 1.89f - .06f * Mathf.Abs(x) - .1f * sd2, .3f), T(x * .76f, 1.67f - .10f * x * x, .5f), T(x * .97f + .01f, 1.33f, .66f), T(x + f.x * .4f + .03f * (sd - .5f), low(x) + .10f * (sd2 - .55f), .75f) }, 4), sc * (q > .5f ? .007f + .010f * sd : .018f) * k.lineW, c3, -99, 0, .35f, .3f, .3f, 0, sd);
            }
            m.Stroke(S(.28f, 7, false, -1.33f, .80f, -1.17f, 1.42f, -.64f, 1.84f, 0, 1.95f, .64f, 1.84f, 1.17f, 1.42f, 1.33f, .80f), lw * 1.1f, k.ink, -99, 0, .35f, .35f, .5f);
            if (q > .5f) for (int i = 0; i < 4; i++) { float a = -.5f + i * .33f; m.Stroke(S(.2f, 5, false, a, 1.78f, a * 1.2f + .06f, 1.93f, a * 1.45f + .16f, 1.96f - .05f * i), sc * .005f, k.hair2, -99, 0, .3f, .7f); }
            m.kind = Kind.Ink;
        }

        /// <summary>Head and shoulders, for the big portraits. p is the middle of the face.</summary>
        public static void Bust(InkMesh m, Look k, Vector2 p, float scale, Mood md, float q, float time, List<Vector2> smile = null, float patch = 0)
        {
            Setup(p, scale, md); m.second = k.ink; m.boil = .35f; Back(m, k, q, time); m.kind = k.lineKind; float lw = scale * .024f * k.lineW, br = Mathf.Sin(time * 1.1f) * .025f; System.Func<float, float, Vector2> Q = (x, y) => p + new Vector2(x, y + br) * scale;
            System.Func<bool, List<Vector2>> neckline = mirror => { float e = mirror ? -1 : 1; return Cv.Smooth(new List<Vector2> { Q(e * .44f, -1.0f), Q(e * .43f, -1.55f), Q(e * .58f, -1.95f), Q(e * 1.35f, -2.20f), Q(e * 2.02f, -2.52f), Q(e * 2.30f, -3.2f), Q(e * 2.42f, -4.6f) }, 7); }; var R = neckline(false); var L = neckline(true); var body = new List<Vector2>(R); for (int i = L.Count - 1; i >= 0; i--) body.Add(L[i]);
            m.Fill(body, k.skin); Color sh = Color.Lerp(k.skin, k.ink, .3f); sh.a = .4f; m.Fill(Cv.Smooth(new List<Vector2> { Q(-.44f, -1.05f), Q(.44f, -1.05f), Q(.43f, -1.45f), Q(.1f, -1.72f), Q(-.43f, -1.55f) }, 5, true), sh);
            var dr = new List<Vector2> { Q(-2.55f, -5.0f), Q(-2.0f, -3.35f), Q(-1.30f, -2.95f), Q(-1.12f, -3.05f), Q(-.55f, -3.42f), Q(0, -3.58f), Q(.55f, -3.42f), Q(1.12f, -3.05f), Q(1.30f, -2.95f), Q(2.0f, -3.35f), Q(2.55f, -5.0f) }; var ds = Cv.Smooth(dr, 5); m.Fill(ds, k.leafDress ? Palette.Hex(0xf6ead2) : k.dress, k.leafDress ? Pat.Leaves : 0, 1.5f / scale, -99, 0, null, 0, false, 1, p - new Vector2(20, 20)); m.Stroke(ds, lw * 1.2f, k.ink, -99, 0, 0, 0);
            for (int e = -1; e <= 1; e += 2) { var st = new[] { Q(e * 1.22f, -3.0f), Q(e * 1.12f, -2.45f), Q(e * 1.02f, -2.08f) }; m.Stroke(st, scale * .055f, k.ink, -99, 0, 0, 0, 0); m.Stroke(st, scale * .035f, k.leafDress ? Palette.Hex(0xc85a30) : k.dress, -99, 0, 0, 0, 0); m.Stroke(Cv.Smooth(new List<Vector2> { Q(e * .16f, -2.30f), Q(e * .55f, -2.18f), Q(e * 1.05f, -2.22f) }, 5), lw * .7f, Fade(k.ink, .55f), -99, 0, .3f, .6f); }
            m.Stroke(R, lw * 1.2f, k.ink, -99, 0, .1f, 0); m.Stroke(L, lw * 1.2f, k.ink, -99, 0, .1f, 0);
            var cord = Cv.Smooth(new List<Vector2> { Q(-.50f, -1.72f), Q(-.34f, -2.35f), Q(0, -2.78f), Q(.34f, -2.35f), Q(.50f, -1.72f) }, 8); m.Stroke(cord, lw * .6f, k.ink, -99, 0, 0, 0); m.Dot(Q(0, -2.92f), scale * .17f, k.ink); m.Dot(Q(0, -2.92f), scale * .145f, k.gold); m.Dot(Q(0, -2.92f), scale * .115f, k.stone); m.Stroke(Cv.Circle(Q(0, -2.92f), scale * .07f, scale * .07f, 20), lw * .4f, new Color(1, .8f, .7f, .5f), -99, 0, 0, 0); m.Dot(Q(-.04f, -2.87f), scale * .025f, new Color(1, 1, 1, .8f));
            Setup(p, scale, md); Face(m, k, q, time);
            if (patch > 0) { var pc = Cv.Circle(Vector2.zero, .70f, .44f, 30); for (int i = 0; i < pc.Count; i++) { float w = 1 + .05f * Mathf.Sin(i * 2.7f) + .03f * Mathf.Sin(i * 5.1f); pc[i] = T(pc[i].x * w, pc[i].y * w - .76f, .93f); } Color c = Palette.Cream; c.a = patch; m.Fill(pc, c); m.Stroke(pc, lw * .7f, Fade(k.ink, patch), -99, 0, 0, 0); }
            if (smile != null) { var l = new List<Vector2>(); foreach (var a in smile) l.Add(T(a.x, a.y, .95f)); Color c = k.ink; c.a *= Mathf.Clamp01(patch * 1.5f); m.Stroke(l, scale * .035f, c, -99, 0, .05f, .05f, .1f, 0, .37f); }
            Front(m, k, q, time);
        }
    }
}
