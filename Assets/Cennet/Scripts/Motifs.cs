using System.Collections.Generic;
using UnityEngine;

namespace Cennet
{
    public class Palette
    {
        public Color line, paper; public Color[] hue; public bool gold;
        public Color H(int i) => hue[((i % hue.Length) + hue.Length) % hue.Length];
        static Color C(int hex, float k = 1) { Color c = new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f).linear; return new Color(c.r * k, c.g * k, c.b * k, 1); }
        public static readonly Color InkC = C(0x1b1720), Cream = C(0xf3ead8), GoldC = C(0xc8903a, 1.15f), White = C(0xfffaf0), Teal = C(0x1f8a8c), Turq = C(0x2fb5a8), Copper = C(0xc8622a), Garnet = C(0x6e1a2e), Magenta = C(0xc22a78), Pink = C(0xe8587a), Orange = C(0xf08030), Yellow = C(0xf6c028), Olive = C(0x7f8a2a), Violet = C(0x5a3a94), Night = C(0x141226), Sky = C(0x4f9ed8);
        public static Color Hex(int h, float k = 1) => C(h, k);
        public static readonly Palette Mono = new Palette { line = InkC, paper = Cream, hue = new[] { InkC, C(0x3a3442), C(0x1b1720) } };
        public static readonly Palette MonoGold = new Palette { line = InkC, paper = Cream, hue = new[] { InkC, GoldC, InkC, C(0x7a2a3a) } };
        public static readonly Palette Labyrinth = new Palette { line = GoldC, paper = C(0x100c12), hue = new[] { GoldC, C(0xf0dfb0), C(0xb97a28) }, gold = true };
        public static readonly Palette Bloom = new Palette { line = InkC, paper = Cream, hue = new[] { Magenta, Orange, Teal, Yellow, Violet, Pink, Olive, Turq } };
    }

    /// <summary>Things the pen likes to draw when nobody is watching. Each returns how long it takes.</summary>
    public static class Motif
    {
        public static float Curl(InkMesh m, Vector2 p, float ang, float size, Color c, float birth, float hand = 1, bool leaves = false, Color? leafC = null)
        {
            var l = new List<Vector2>(); float a = ang, step = size * .075f; Vector2 q = p; int n = 46;
            for (int i = 0; i < n; i++) { float t = i / (float)n; l.Add(q); a += hand * (.02f + .52f * t * t * t + .06f * t); q += Cv.Dir(a) * step * (1 - .72f * t); }
            float d = .5f + size * .7f; m.Stroke(l, size * .035f, c, birth, d, .02f, .6f, .1f); m.Dot(q, size * .05f, c, birth + d);
            if (leaves) for (int i = 6; i < 26; i += 5) { Vector2 dir = (l[i + 1] - l[i]).normalized; Leaf(m, l[i], Mathf.Atan2(dir.y, dir.x) - hand * 1.0f, size * .28f * (1 - i / 40f), c, leafC ?? c, birth + d * i / n, i % 10 == 1); }
            return d;
        }
        public static float Leaf(InkMesh m, Vector2 p, float ang, float s, Color line, Color fill, float birth, bool veins = true)
        {
            var o = new List<Vector2>(); int n = 14; Vector2 x = Cv.Dir(ang), y = new Vector2(-x.y, x.x);
            for (int i = 0; i <= n; i++) { float t = i / (float)n; o.Add(p + x * (s * t) + y * (s * .30f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, .8f)))); }
            for (int i = n - 1; i > 0; i--) { float t = i / (float)n; o.Add(p + x * (s * t) - y * (s * .30f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, .8f)))); }
            m.Fill(o, fill, 0, 1, birth + .1f, s * 3, p); o.Add(o[0]); m.Stroke(o, s * .028f, line, birth, .5f, 0, 0, .2f);
            if (veins) { m.Stroke(new[] { p, p + x * s * .5f + y * s * .02f, p + x * s * .92f }, s * .022f, line, birth + .3f, .3f, 0, .5f); for (int i = 1; i < 5; i++) { float t = i / 5.5f; for (int k = -1; k <= 1; k += 2) m.Stroke(new[] { p + x * s * t, p + x * s * (t + .10f) + y * k * s * .22f * Mathf.Sin(Mathf.PI * t) }, s * .013f, line, birth + .4f + t * .2f, .15f, 0, .6f, 0); } }
            return .7f;
        }
        public static float Eye(InkMesh m, Vector2 p, float ang, float s, Color line, Color white, Color iris, float birth, bool lashes = true, float open = 1, Vector2 look = default)
        {
            Vector2 x = Cv.Dir(ang), y = new Vector2(-x.y, x.x); System.Func<float, float, Vector2> q = (a, b) => p + x * a * s + y * b * s; var up = new List<Vector2>(); var lo = new List<Vector2>(); int n = 16;
            for (int i = 0; i <= n; i++) { float t = i / (float)n, h = Mathf.Sin(t * Mathf.PI); up.Add(q(t * 2 - 1, .52f * h * open + .02f)); lo.Add(q(t * 2 - 1, -.42f * h * open)); }
            var sh = new List<Vector2>(up); for (int i = n; i >= 0; i--) sh.Add(lo[i]); m.Fill(sh, white, 0, 1, birth, 3);
            if (open > .3f)
            {
                Vector2 c = new Vector2(look.x * .3f, look.y * .12f); float r = .36f * Mathf.Min(1, open * 1.1f);
                m.Fill(Cv.Circle(q(c.x, c.y), s * r, s * r, 24), iris, 0, 1, birth + .25f, 4); for (int i = 0; i < 18; i++) { float a = i * 6.2832f / 18; m.Stroke(new[] { q(c.x + Mathf.Cos(a) * r * .55f, c.y + Mathf.Sin(a) * r * .55f), q(c.x + Mathf.Cos(a) * r * .97f, c.y + Mathf.Sin(a) * r * .97f) }, s * .012f, line, birth + .4f + i * .01f, .1f, 0, .4f, 0); }
                m.Dot(q(c.x, c.y), s * r * .5f, Palette.InkC, birth + .5f); m.Dot(q(c.x + .1f, c.y + .12f), s * .06f, Palette.White, birth + .6f); m.Stroke(Cv.Circle(q(c.x, c.y), s * r, s * r, 28), s * .025f, line, birth + .2f, .5f, 0, 0);
            }
            m.Stroke(up, s * .05f, line, birth, .5f, .2f, .2f); m.Stroke(lo, s * .026f, line, birth + .1f, .5f, .2f, .2f);
            for (int k = 1; k < 4; k++) { var u = new List<Vector2>(); for (int i = 1; i < n; i++) { float t = i / (float)n, h = Mathf.Sin(t * Mathf.PI); u.Add(q((t * 2 - 1) * (1 + k * .07f), .52f * h * open + .02f + k * .14f * (h * .8f + .2f))); } m.Stroke(u, s * .018f, line, birth + .3f + k * .12f, .4f, .3f, .3f); }
            if (lashes) for (int i = 2; i < n - 1; i += 2) { float t = i / (float)n; Vector2 b = lo[i]; Vector2 dir = (x * (t - .5f) * 1.6f - y).normalized; m.Stroke(new[] { b, b + dir * s * .12f, b + dir * s * .24f + x * (t - .5f) * s * .1f }, s * .02f, line, birth + .5f + t * .3f, .15f, 0, .8f, 0); }
            return 1.1f;
        }
        public static float Mandala(InkMesh m, Vector2 p, float s, Palette pal, int seed, float birth, int petals = 0)
        {
            var rnd = new System.Random(seed); int n = petals > 0 ? petals : 7 + rnd.Next(5); float t = birth; float a0 = (float)rnd.NextDouble() * 6; Color L = pal.line;
            for (int ring = 3; ring >= 1; ring--)
            {
                float r1 = s * (.28f + .24f * ring), r0 = s * .2f; Color f = pal.H(seed + ring * 2); float off = ring % 2 * Mathf.PI / n; float bt = birth + (ring - 1) * .35f;
                for (int i = 0; i < n; i++) { float a = a0 + off + i * 6.2832f / n; Vector2 d = Cv.Dir(a), u = new Vector2(-d.y, d.x); float w = r1 * Mathf.Sin(Mathf.PI / n) * 1.05f; var pt = Cv.Smooth(new List<Vector2> { p + d * r0, p + d * (r0 + (r1 - r0) * .55f) + u * w, p + d * r1, p + d * (r0 + (r1 - r0) * .55f) - u * w }, 6, true); m.Fill(pt, f, 0, 1, bt + i * .03f, s * 2.5f, p); pt.Add(pt[0]); m.Stroke(pt, s * .014f, L, bt + i * .03f, .4f, 0, 0); m.Stroke(new[] { p + d * r0, p + d * (r0 + (r1 - r0) * .72f) }, s * .010f, L, bt + .3f + i * .03f, .2f, 0, .5f); if (ring == 3) m.Dot(p + d * (r1 + s * .07f), s * .026f, L, bt + .5f + i * .03f); }
            }
            m.Fill(Cv.Circle(p, s * .24f, s * .24f, 28), pal.H(seed + 3), 0, 1, birth, s * 2); for (int k = 1; k <= 3; k++) m.Stroke(Cv.Circle(p, s * .08f * k, s * .08f * k, 26, a0), s * .012f, L, birth + k * .1f, .4f, 0, 0);
            return 1.6f;
        }
        public static float Pearls(InkMesh m, Vector2 p, float ang, float s, Color c, float birth, int n = 6, float bend = .25f)
        { Vector2 q = p; float a = ang; for (int i = 0; i < n; i++) { float r = s * .10f * (1 - i / (n + 1f)); q += Cv.Dir(a) * (r * 2.5f); a += bend; if (i % 2 == 0) m.Dot(q, r, c, birth + i * .09f); else m.Stroke(Cv.Circle(q, r, r, 14), s * .014f, c, birth + i * .09f, .15f, 0, 0); } return n * .09f; }
        public static float Arcs(InkMesh m, Vector2 p, float ang, float s, Palette pal, int seed, float birth)
        { for (int k = 4; k >= 1; k--) { float r = s * .15f * k; var a = Cv.Circle(p, r, r, 20, ang - Mathf.PI / 2, Mathf.PI); m.Fill(a, k % 2 == 0 ? pal.H(seed) : pal.paper, 0, 1, birth + (k - 1) * .13f, s * 2, p); m.Stroke(a, s * .018f, pal.line, birth + (k - 1) * .13f, .3f, .1f, .1f); } for (int i = 0; i < 7; i++) { float a = ang - Mathf.PI / 2 + Mathf.PI * (i + .5f) / 7; m.Dot(p + Cv.Dir(a) * s * .70f, s * .022f, pal.line, birth + .6f + i * .04f); } return .9f; }
        public static float Fern(InkMesh m, Vector2 p, float ang, float s, Color c, float birth, float hand)
        {
            var l = new List<Vector2>(); Vector2 q = p; float a = ang; for (int i = 0; i < 26; i++) { l.Add(q); a += hand * .055f; q += Cv.Dir(a) * s * .045f; }
            m.Stroke(l, s * .02f, c, birth, .8f, 0, .5f); for (int i = 3; i < 25; i += 2) for (int k = -1; k <= 1; k += 2) { Vector2 d = (l[i] - l[i - 1]).normalized; float an = Mathf.Atan2(d.y, d.x) + k * 1.0f; float len = s * .26f * (1 - i / 27f); Vector2 e = l[i] + Cv.Dir(an) * len; m.Stroke(new[] { l[i], l[i] + Cv.Dir(an + k * .25f) * len * .5f, e }, s * .013f, c, birth + .8f * i / 26, .2f, 0, .4f); m.Dot(e, s * .022f, c, birth + .8f * i / 26 + .2f); } return 1.1f;
        }
        public static float Moon(InkMesh m, Vector2 p, float s, Color line, Color fill, float birth)
        { var o = new List<Vector2>(); for (int i = 0; i <= 20; i++) o.Add(p + Cv.Dir(Mathf.Lerp(.9f, 5.38f, i / 20f)) * s); for (int i = 20; i >= 0; i--) { float a = Mathf.Lerp(1.25f, 5.03f, i / 20f); o.Add(p + new Vector2(s * .38f, 0) + Cv.Dir(a) * s * .82f); } m.Fill(o, fill, 0, 1, birth, s * 3); o.Add(o[0]); m.Stroke(o, s * .03f, line, birth, .8f, 0, 0); return 1; }
        public static void Star(InkMesh m, Vector2 p, float s, Color c, float birth) { for (int i = 0; i < 4; i++) { Vector2 d = Cv.Dir(i * Mathf.PI / 4 + .2f) * s * (i % 2 == 0 ? 1 : .6f); m.Stroke(new[] { p - d, p, p + d }, s * .07f, c, birth + i * .06f, .15f, .5f, .5f, 0); } }

        /// <summary>Lets a garden of motifs grow along both sides of a line.</summary>
        public static void Garden(InkMesh m, IList<Vector2> path, Palette pal, int seed, float birth, float speed, float size, List<Vector3> occupied, float density = 1, bool upOnly = false, System.Func<Vector2, bool> allow = null)
        {
            var rnd = new System.Random(seed); System.Func<float> R = () => (float)rnd.NextDouble(); float L = Cv.Length(path), s = size * .25f; int k = seed;
            while (s < L)
            {
                Vector2 d; Vector2 p = Cv.At(path, s, out d); int side = upOnly ? (d.x >= 0 ? 1 : -1) : (rnd.Next(2) * 2 - 1); Vector2 nrm = new Vector2(-d.y, d.x) * side; float ang = Mathf.Atan2(nrm.y, nrm.x) + (R() - .5f) * .9f; float z = size * (.55f + R() * .8f); float t = birth + s / speed; Color a = pal.H(k), b = pal.H(k + 3); k++;
                Vector2 c = p + Cv.Dir(ang) * z * .6f; float rad = z * .42f; bool free = allow == null || allow(c); if (free && occupied != null) foreach (var o in occupied) if ((new Vector2(o.x, o.y) - c).sqrMagnitude < (o.z + rad) * (o.z + rad) * .62f) { free = false; break; }
                if (free)
                {
                    occupied?.Add(new Vector3(c.x, c.y, rad)); float r = R();
                    if (r < .30f) Curl(m, p, ang, z, pal.line, t, side * (d.x >= 0 ? 1 : -1), R() < .6f, a);
                    else if (r < .47f) { Leaf(m, p, ang, z * .9f, pal.line, a, t); Leaf(m, p, ang + .75f, z * .55f, pal.line, b, t + .2f); Leaf(m, p, ang - .75f, z * .5f, pal.line, pal.paper, t + .3f); }
                    else if (r < .62f) Arcs(m, p, ang, z * .8f, pal, k, t);
                    else if (r < .74f) Fern(m, p, ang, z, pal.line, t, R() < .5f ? 1 : -1);
                    else if (r < .86f) { Vector2 e = p + Cv.Dir(ang) * z * .75f; m.Stroke(Cv.Smooth(new List<Vector2> { p, p + Cv.Dir(ang + .3f) * z * .35f, e }), z * .02f, pal.line, t, .4f, 0, .2f); Mandala(m, e, z * .36f, pal, k, t + .35f); }
                    else if (r < .93f) { Vector2 e = p + Cv.Dir(ang) * z * .6f; m.Stroke(new[] { p, e }, z * .02f, pal.line, t, .3f, 0, .2f); Eye(m, e, ang - Mathf.PI / 2, z * .28f, pal.line, pal.gold ? pal.H(1) : Palette.White, a, t + .3f); }
                    else { Pearls(m, p, ang, z, pal.line, t, 7, .3f * side); Pearls(m, p, ang + .5f, z * .7f, a, t + .2f, 5, -.3f * side); }
                }
                s += size * (.32f + R() * .5f) / density;
            }
        }
    }
}
