using System.Collections.Generic;
using UnityEngine;

namespace Cennet
{
    public enum Act { Stand, Walk, Sit, Draw, Fly, Curl, Reach, Hug }

    /// <summary>Cennet from head to toe (and the child, who is the same drawing at another scale). Feet at the origin, about 4.4 units tall, redrawn every frame.</summary>
    public class Figure
    {
        public Layer layer; public Look look; public Mood mood = Mood.Calm; public Act act = Act.Stand; public bool child; public float facing = 1, scale = .4f; public Vector2 pos, vel; public float lean, phase, breath;
        public Vector2? hand, hand2; public Vector2? lookAt; public float detail = .3f; public bool bag = true, autoBlink = true; public float handBlend; public bool mask; public List<Vector2> smile; public Color thread; public int wrapped; public float shade;
        float face = 1, blinkAt = 2, sit, fly, curl, walk; Vector2 last, flow, flowV, h1, h2; bool init; public Vector2 headPos, neckPos, handPos; public float speedScale = 1;
        public Figure(string name, Transform parent, int order, Look l, bool isChild = false) { layer = new Layer(name, parent, order); look = l; child = isChild; if (child) { scale = .27f; } }

        static Color A(Color c, float a) { c.a *= a; return c; }
        InkMesh m; float lw; Look k;
        Vector2 B(float x, float y) => new Vector2(x * face, y); // body space, mirrored
        void Limb(Vector2 a, Vector2 b, Vector2 c, float w0, float w1, float w2, Color fill)
        {
            var p = Cv.Smooth(new List<Vector2> { a, Vector2.Lerp(a, b, .5f), b, Vector2.Lerp(b, c, .5f), c }, 4); var ws = new float[p.Count]; for (int i = 0; i < ws.Length; i++) { float t = i / (ws.Length - 1f); ws[i] = t < .5f ? Mathf.Lerp(w0, w1, t * 2) : Mathf.Lerp(w1, w2, t * 2 - 1); ws[i] += lw * .9f; }
            m.Stroke(p, 1, k.ink, -99, 0, 0, 0, 0, 0, .3f, ws); for (int i = 0; i < ws.Length; i++) ws[i] -= lw * 1.7f; m.Stroke(p, 1, fill, -99, 0, 0, 0, 0, 0, .3f, ws);
        }
        static Vector2 IK(Vector2 a, Vector2 c, float l1, float l2, float bend) { Vector2 d = c - a; float D = Mathf.Clamp(d.magnitude, .01f, (l1 + l2) * .999f); d.Normalize(); float x = (l1 * l1 - l2 * l2 + D * D) / (2 * D), y = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - x * x)); return a + d * x + new Vector2(-d.y, d.x) * y * bend; }

        public void Tick()
        {
            float dt = Mathf.Max(G.dt, 1e-4f); if (!init) { init = true; last = pos; face = facing; }
            vel = (pos - last) / dt; last = pos; float sp = Mathf.Min(6, vel.magnitude / scale); face = Mathf.MoveTowards(face, facing, dt * 7); float turn = Mathf.Abs(face) < .15f ? .15f * Mathf.Sign(face == 0 ? facing : face) : face; float keepFace = face; face = turn;
            sit = G.Damp(sit, act == Act.Sit || act == Act.Draw ? 1 : 0, 3); fly = G.Damp(fly, act == Act.Fly ? 1 : 0, 2.5f); curl = G.Damp(curl, act == Act.Curl ? 1 : 0, 2); walk = G.Damp(walk, act == Act.Walk || (act == Act.Stand && sp > .3f) ? Mathf.Clamp01(sp / 1.6f) : 0, 7); phase += dt * sp * 1.55f * speedScale;
            Vector2 want = new Vector2(-vel.x / scale * .22f, Mathf.Clamp(-vel.y / scale * .10f, -.3f, .5f)) + new Vector2(-1.1f * facing * fly, .35f * fly); flowV += ((want - flow) * 26 - flowV * 6.5f) * dt; flow += flowV * dt; flow = Vector2.ClampMagnitude(flow, 1.7f);
            if (autoBlink) { float b = G.T - blinkAt; mood.blink = b > 0 && b < .22f ? Mathf.Sin(b / .22f * Mathf.PI) : 0; if (b > .25f) blinkAt = G.T + 1.4f + 3.5f * Mathf.Abs(Cv.N(G.T * 3.7f, scale * 9)); }
            Draw(); face = keepFace;
        }

        void Draw()
        {
            m = layer.ink; m.Clear(); k = look; m.kind = k.lineKind; m.boil = .5f; m.second = k.ink; lw = .028f * k.lineW * (child ? 1.2f : 1); layer.t.localPosition = new Vector3(pos.x, pos.y, layer.t.localPosition.z); layer.t.localScale = Vector3.one * scale;
            float T = G.T, bob = walk * Mathf.Abs(Mathf.Sin(phase)) * .07f, br = Mathf.Sin(T * 1.6f + scale * 20) * .012f + breath * .05f; float legL = child ? 1.05f : 1.85f, hipY = Mathf.Lerp(legL, .42f, sit) + bob - curl * (legL - .55f), torso = child ? .82f : 1.18f, hs = child ? .66f : .44f;
            float ln = lean + walk * .06f + fly * .9f + curl * .75f + sit * .10f; Vector2 hip = B(0, hipY), up = Cv.Dir(Mathf.PI / 2 - ln * Mathf.Sign(face)), side = new Vector2(up.y, -up.x) * Mathf.Sign(face); if (fly > .01f) hip += new Vector2(0, Mathf.Sin(T * 1.4f) * .08f * fly);
            Vector2 neck = hip + up * (torso + br); neckPos = pos + neck * scale; float sw = child ? .30f : .46f; Vector2 shF = neck + side * sw * .55f - up * .10f, shB = neck - side * sw * .75f - up * .10f; float hw = child ? .30f : .50f;
            // hands
            float sF = Mathf.Sin(phase), arm = child ? .52f : .72f; Vector2 restF = shF + new Vector2(face * (.05f + .42f * walk * -sF), -arm * 1.93f + .15f * walk * Mathf.Abs(sF)), restB = shB + new Vector2(face * (-.10f + .42f * walk * sF), -arm * 1.93f + .15f * walk * Mathf.Abs(sF));
            if (sit > .01f) { restF = Vector2.Lerp(restF, hip + B(.62f, .10f), sit); restB = Vector2.Lerp(restB, hip + B(.45f, .05f), sit); } if (act == Act.Draw) restF = hip + B(.95f + .10f * Mathf.Sin(T * 5.1f), -.32f + .04f * Mathf.Sin(T * 7.3f)); if (fly > .01f) { restF = Vector2.Lerp(restF, shF + B(1.25f, .10f + .12f * Mathf.Sin(T * 1.7f)), fly); restB = Vector2.Lerp(restB, shB + B(-.95f, .25f + .14f * Mathf.Sin(T * 1.9f)), fly); } if (curl > .01f) { restF = Vector2.Lerp(restF, hip + B(.55f, -.05f), curl); restB = Vector2.Lerp(restB, hip + B(.50f, .1f), curl); }
            Vector2 tF = hand.HasValue ? (hand.Value - pos) / scale : restF, tB = hand2.HasValue ? (hand2.Value - pos) / scale : restB; float hk = 1 - Mathf.Exp(-9 * G.dt); if (h1 == default) { h1 = restF; h2 = restB; } h1 = Vector2.Lerp(h1, tF, hand.HasValue ? hk * .8f : Mathf.Max(hk, walk)); h2 = Vector2.Lerp(h2, tB, hand2.HasValue ? hk * .8f : Mathf.Max(hk, walk)); Vector2 dF = Vector2.ClampMagnitude(h1 - shF, arm * 1.98f), dB = Vector2.ClampMagnitude(h2 - shB, arm * 1.98f); Vector2 hF = shF + dF, hB = shB + dB; handPos = pos + hF * scale;
            // head
            float hr = -ln * .35f * Mathf.Sign(face) + Mathf.Sin(T * .9f + scale * 9) * .025f; Vector2 hc = neck + up * (child ? .80f : .74f) + side * .06f; headPos = pos + hc * scale; var md = mood; md.yaw += .42f * face * (1 - .3f * sit); md.flow += flow + new Vector2(.05f * Mathf.Sin(T * .7f), 0); md.roll += hr; md.wave += fly * 2;
            if (lookAt.HasValue) { Vector2 g = (lookAt.Value - headPos); g = Vector2.ClampMagnitude(g / (scale * 4), 1); md.gaze = g; md.yaw += g.x * .25f; md.pitch += g.y * .22f; }
            md.pitch -= .20f * curl + .12f * sit * (act == Act.Draw ? 1.6f : 0);

            Head.Setup(hc, hs, md); Head.Back(m, k, detail, T); m.kind = k.lineKind;
            Limb(shB, IK(shB, hB, arm, arm, -Mathf.Sign(face)), hB, .125f, .10f, .065f, Color.Lerp(k.skin, k.ink, .08f)); Hand(hB, k, false);
            // legs
            for (int i = 0; i < 2; i++)
            {
                float ph = phase + i * Mathf.PI; Vector2 h0 = hip + B(i == 0 ? -.10f : .10f, 0); float st = Mathf.Sin(ph), lift = Mathf.Max(0, Mathf.Cos(ph)); Vector2 ft = new Vector2(face * (i == 0 ? -.12f : .14f) + face * st * .55f * walk, .10f + lift * .34f * walk); ft = Vector2.Lerp(ft, hip + B(i == 0 ? .95f : 1.12f, -.30f), sit); ft = Vector2.Lerp(ft, hip - up * (1.5f - .2f * i) + side * (.12f * Mathf.Sin(T * 2 + i * 2) - .1f), fly); ft = Vector2.Lerp(ft, B(i == 0 ? .05f : .22f, .10f), curl); float ll = legL * .52f;
                Vector2 kn = IK(h0, ft, ll, ll, Mathf.Sign(face)); if (sit > .3f) kn = Vector2.Lerp(kn, hip + B(i == 0 ? .55f : .66f, .18f), sit); Limb(h0, kn, ft, .14f, .11f, .075f, i == 0 ? Color.Lerp(k.skin, k.ink, .08f) : k.skin); Foot(ft, st, walk, i);
            }
            Dress(hip, up, side, hw, sw, neck, hipY, legL);
            // neck and pendant
            var nk = new List<Vector2> { neck - side * .16f - up * .06f, neck - side * .13f + up * .30f, neck + side * .15f + up * .30f, neck + side * .17f - up * .06f }; m.Fill(nk, k.skin); m.Stroke(new[] { nk[0], nk[1] }, lw * .8f, k.ink); m.Stroke(new[] { nk[3], nk[2] }, lw * .8f, k.ink); m.Fill(new List<Vector2> { nk[1], nk[2], Vector2.Lerp(nk[2], nk[3], .55f), Vector2.Lerp(nk[1], nk[0], .35f) }, A(k.ink, .25f));
            if (!child) { Vector2 pd = neck - up * .36f + side * .05f + flow * .04f; m.Stroke(Cv.Smooth(new List<Vector2> { neck - side * .17f + up * .02f, Vector2.Lerp(neck - side * .10f, pd, .6f), pd, Vector2.Lerp(neck + side * .20f, pd, .6f), neck + side * .19f + up * .02f }, 4), lw * .5f, k.ink); m.Dot(pd - up * .04f, .062f, k.ink); m.Dot(pd - up * .04f, .046f, k.stone); m.Dot(pd - up * .02f + side * .015f, .014f, A(Palette.White, .8f)); }
            for (int w = 0; w < wrapped; w++) { float y = .15f + (w * .137f % 1) * (torso - .2f); Vector2 c = hip + up * y; float wd = Mathf.Lerp(hw, sw, y / torso) + .1f; var l = new List<Vector2>(); for (int i = 0; i <= 10; i++) { float t = i / 10f; l.Add(c + side * Mathf.Lerp(-wd, wd, t) + up * (.16f * Mathf.Sin(t * 5 + w * 2.1f) + (w % 2 == 0 ? .2f : -.2f) * (t - .5f) + .02f * Mathf.Sin(T * 2 + w))); } m.Stroke(l, lw * .6f, thread, -99, 0, .1f, .1f); }
            Head.Setup(hc, hs, md); Head.Face(m, k, detail, T);
            if (smile != null) { var l = new List<Vector2>(); foreach (var p in smile) l.Add(Head.Point(p.x, p.y, .9f)); m.Fill(MaskShape(), Palette.Cream); m.Stroke(l, hs * .05f, k.ink); }
            Head.Front(m, k, detail, T); m.kind = k.lineKind;
            Limb(shF, IK(shF, hF, arm, arm, -Mathf.Sign(face)), hF, .13f, .102f, .068f, k.skin); if (!child) { Strap(shF, up, side); Bracelets(shF, hF); } Hand(hF, k, true);
            m.kind = Kind.Ink; if (shade > 0) layer.mat.SetVector("_Tint", Color.Lerp(Color.white, new Color(.35f, .33f, .5f), shade));
            layer.Upload();
        }
        List<Vector2> MaskShape() { var l = Cv.Circle(Vector2.zero, .62f, .40f, 20); for (int i = 0; i < l.Count; i++) l[i] = Head.Point(l[i].x, l[i].y - .72f, .9f); return l; }

        void Dress(Vector2 hip, Vector2 up, Vector2 side, float hw, float sw, Vector2 neck, float hipY, float legL)
        {
            float T = G.T; int rows = 9, cols = 9; float len = child ? .62f : 1.28f; float hem = child ? .52f : .80f; var g = new Vector2[rows, cols]; float st = Mathf.Sin(phase) * walk;
            for (int r = 0; r < rows; r++)
            {
                float t = r / (rows - 1f); Vector2 c = hip + up * (.22f * (1 - t)) - Vector2.Lerp(up, Vector2.up, .55f * (1 - fly)) * len * t; if (fly > .01f) c = Vector2.Lerp(c, hip - up * len * t, fly); if (sit > .01f) c = Vector2.Lerp(c, hip + B(.95f * t, .22f * Mathf.Sin(t * 2.6f) - .28f * t), sit); if (curl > .01f) c = Vector2.Lerp(c, hip + B(.10f * t, -.42f * t), curl); float w = Mathf.Lerp(hw * .82f, hem, Mathf.Pow(t, .8f)) * Mathf.Lerp(1, .55f, sit * t); c += flow * .30f * t * t;
                Vector2 sd = Vector2.Lerp(side, B(1, 0), t * (1 - fly)).normalized; if (sit > .01f) sd = Vector2.Lerp(sd, B(.35f, .9f), sit * t).normalized;
                for (int q = 0; q < cols; q++) { float u = q / (cols - 1f) * 2 - 1; float fold = Mathf.Sin(u * 8 + T * .8f + st * 1.2f) * .035f * t; Vector2 p = c + sd * (w * u * (1 + .16f * t * Mathf.Abs(st))) + new Vector2(Mathf.Abs(st) * 0, fold - .06f * t * (1 - u * u)); p.x += st * face * .16f * t * u; g[r, q] = p; }
            }
            Color dc = look.leafDress && !child ? Palette.Hex(0xf6ead2) : look.dress; Pat pt = look.leafDress && !child ? Pat.Leaves : 0;
            // skirt as one surface so that the print keeps its place on the cloth
            for (int r = 0; r < rows - 1; r++) { var a = new List<Vector2>(); var b = new List<Vector2>(); for (int q = 0; q < cols; q++) { a.Add(g[r, q]); b.Add(g[r + 1, q]); } ClothBand(a, b, dc, pt, r); }
            // bodice
            var bl = Cv.Smooth(new List<Vector2> { g[0, 0], hip + up * .55f - side * hw * .80f, neck - side * sw * .92f - up * .42f, neck - side * sw * .55f - up * .12f }, 4); var brr = Cv.Smooth(new List<Vector2> { g[0, cols - 1], hip + up * .55f + side * hw * .82f, neck + side * sw * .98f - up * .40f, neck + side * sw * .62f - up * .12f }, 4);
            var chest = new List<Vector2>(bl); chest.Add(neck - up * .30f); for (int i = brr.Count - 1; i >= 0; i--) chest.Add(brr[i]); var skinTop = new List<Vector2> { neck - side * sw * .95f - up * .40f, neck - side * sw * .72f - up * .10f, neck - side * .15f + up * .02f, neck + side * .17f + up * .02f, neck + side * sw * .80f - up * .10f, neck + side * sw * 1.0f - up * .38f }; m.Fill(skinTop, k.skin); m.Stroke(new[] { skinTop[0], skinTop[1], skinTop[2] }, lw * .8f, k.ink); m.Stroke(new[] { skinTop[3], skinTop[4], skinTop[5] }, lw * .8f, k.ink);
            m.Fill(chest, dc, pt, 2.1f, -99, 0, null, 0, false, 1, hip - new Vector2(7, 3)); m.Stroke(bl, lw, k.ink, -99, 0, 0, .1f); m.Stroke(brr, lw, k.ink, -99, 0, 0, .1f); m.Stroke(new[] { bl[bl.Count - 1], neck - up * .30f, brr[brr.Count - 1] }, lw * .8f, k.ink, -99, 0, 0, 0);
            var L = new List<Vector2>(); var R = new List<Vector2>(); var H = new List<Vector2>(); for (int r = 0; r < rows; r++) { L.Add(g[r, 0]); R.Add(g[r, cols - 1]); } for (int q = 0; q < cols; q++) H.Add(g[rows - 1, q]); m.Stroke(Cv.Smooth(L, 3), lw, k.ink, -99, 0, 0, 0); m.Stroke(Cv.Smooth(R, 3), lw, k.ink, -99, 0, 0, 0); m.Stroke(Cv.Smooth(H, 4), lw * 1.1f, k.ink, -99, 0, 0, 0);
            for (int f = 0; f < 4; f++) { int q = 1 + f * 2; var l = new List<Vector2>(); for (int r = 1 + f % 2; r < rows; r++) l.Add(g[r, Mathf.Min(cols - 1, q)] + new Vector2(.02f * Mathf.Sin(r + f), 0)); m.Stroke(Cv.Smooth(l, 3), lw * .5f, A(k.ink, .55f), -99, 0, .6f, .1f); }
            if (!look.leafDress && !child) { m.Stroke(Offset(H, .09f), lw * .5f, k.ink); for (int q = 0; q < cols - 1; q++) m.Dot(Vector2.Lerp(H[q], H[q + 1], .5f) + Vector2.up * .17f, .02f, k.ink); }
        }
        static List<Vector2> Offset(List<Vector2> a, float y) { var l = new List<Vector2>(); foreach (var p in a) l.Add(p + Vector2.up * y); return Cv.Smooth(l, 4); }
        void ClothBand(List<Vector2> a, List<Vector2> b, Color c, Pat pt, int r) { m.Cloth(a, b, c, pt, 1.75f / (a.Count - 1), r * .27f, (r + 1) * .27f); }
        void Strap(Vector2 sh, Vector2 up, Vector2 side) { m.Stroke(new[] { sh - side * .26f - up * .16f, sh - side * .20f + up * .13f, sh - side * .10f + up * .10f }, lw * 1.3f, look.leafDress ? Palette.Hex(0xc85a30) : k.ink, -99, 0, 0, 0, 0); }
        void Bracelets(Vector2 sh, Vector2 h) { if (k.lineKind == Kind.Gold) return; Vector2 d = (sh - h).normalized, n = new Vector2(-d.y, d.x); for (int r = 0; r < 2; r++) for (int i = 0; i < 4; i++) { Vector2 p = h + d * (.10f + r * .075f) + n * (i - 1.5f) * .042f; m.Dot(p, .032f, k.ink); m.Dot(p, .024f, r == 0 ? (i == 2 ? Palette.White : Palette.Hex(0x1f6a48)) : k.stone); } }
        void Hand(Vector2 h, Look k, bool front)
        {
            Vector2 d = front ? Vector2.down * .8f + B(.5f, 0) : Vector2.down; if (front && hand.HasValue) d = (hand.Value - pos) / scale - h; if (d.sqrMagnitude < .001f) d = B(1, -.4f); d.Normalize(); Vector2 n = new Vector2(-d.y, d.x); var p = Cv.Smooth(new List<Vector2> { h - n * .062f, h + d * .10f - n * .075f, h + d * .19f - n * .03f, h + d * .19f + n * .035f, h + d * .09f + n * .075f, h + n * .062f }, 3, true); m.Fill(p, k.skin); p.Add(p[0]); m.Stroke(p, lw * .75f, k.ink, -99, 0, 0, 0); if (detail > .2f) for (int i = -1; i <= 1; i++) m.Dot(h + d * (.185f - .02f * Mathf.Abs(i)) + n * i * .038f, .017f, k.nail);
        }
        void Foot(Vector2 f, float st, float w, int i)
        {
            float a = (st * .35f * w - (fly * 1.2f)) * Mathf.Sign(face); Vector2 x = Cv.Rot(B(1, 0).normalized, a), y = Cv.Rot(Vector2.up, a); var p = Cv.Smooth(new List<Vector2> { f - x * .10f - y * .08f, f - x * .08f + y * .06f, f + x * .07f + y * .05f, f + x * .27f - y * .02f, f + x * .30f - y * .09f }, 3, true); m.Fill(p, k.skin); p.Add(p[0]); m.Stroke(p, lw * .8f, k.ink, -99, 0, 0, 0);
            bool col = look.leafDress; m.Stroke(new[] { f - x * .13f - y * .10f, f + x * .33f - y * .11f }, .030f, col ? Palette.Hex(0x4a3a6a) : k.ink, -99, 0, .05f, .05f, 0); m.Stroke(new[] { f + x * .17f - y * .08f, f + x * .20f + y * .03f }, .028f, col ? Palette.Yellow : k.ink, -99, 0, 0, 0, 0); m.Stroke(new[] { f - x * .07f + y * .02f, f + x * .06f + y * .055f }, .026f, col ? Palette.Teal : k.ink, -99, 0, 0, 0, 0);
        }
    }
}
