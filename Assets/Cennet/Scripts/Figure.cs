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
        /// <summary>A soft limb from a over the joint b to c, with its own swelling and narrowing.</summary>
        void Limb(Vector2 a, Vector2 b, Vector2 c, float w0, float w1, float w2, Color fill, bool cap = false)
        {
            const int n = 26; float l1 = Vector2.Distance(a, b), l2 = Vector2.Distance(b, c), soft = .42f; Vector2 u = Vector2.Lerp(b, a, soft), v = Vector2.Lerp(b, c, soft); var p = new List<Vector2>(n + 1); var ws = new float[n + 1];
            for (int i = 0; i <= n; i++) { float t = i / (float)n; Vector2 q; if (t < .3f) q = Vector2.Lerp(a, u, t / .3f); else if (t > .7f) q = Vector2.Lerp(v, c, (t - .7f) / .3f); else { float k = (t - .3f) / .4f; q = Vector2.Lerp(Vector2.Lerp(u, b, k), Vector2.Lerp(b, v, k), k); } p.Add(q); float w = t < .5f ? Mathf.Lerp(w0, w1, G.Ease(t * 2)) : Mathf.Lerp(w1, w2, G.Ease(t * 2 - 1)); w += .012f * (w0 / .13f) * (Mathf.Exp(-Mathf.Pow((t - .16f) / .10f, 2)) + 1.1f * Mathf.Exp(-Mathf.Pow((t - .64f) / .10f, 2))); ws[i] = w + lw * .55f; }
            if (cap) m.Dot(a, w0 + lw * .55f, k.ink); m.Stroke(p, 1, k.ink, -99, 0, 0, 0, 0, 0, .3f, ws); for (int i = 0; i <= n; i++) ws[i] -= lw * 1.1f; if (cap) m.Dot(a, w0 - lw * .55f, fill); m.Stroke(p, 1, fill, -99, 0, 0, 0, 0, 0, .3f, ws);
        }
        /// <summary>The line of the shoulder: from the side of the neck, down the slope, over the round of the arm. The skin under it hides where the arm was joined on.</summary>
        void Shoulder(Vector2 neck, Vector2 sh, Vector2 up, Vector2 outw, Vector2 elbow, float w, Color skin, bool patch)
        {
            Vector2 d = (elbow - sh).normalized; float raise = Mathf.Clamp01(Vector2.Dot(d, up) + .15f); Vector2 nb = neck + outw * .135f + up * .10f, top = sh + (Vector2.Lerp(up + outw * .25f, up * .35f - outw, raise)).normalized * w;
            if (patch) { Vector2 inn = (-outw * .9f + up * .25f).normalized; m.Fill(Cv.Circle(sh + inn * w * .52f, w * .86f, w * .86f, 22), skin); m.Fill(Cv.Smooth(new List<Vector2> { nb, Vector2.Lerp(nb, top, .55f) - up * .030f, top - up * .012f, sh, sh - outw * w * .75f - up * w * .30f, neck + outw * .13f - up * .03f }, 5, true), skin); }
            m.Stroke(Cv.Smooth(new List<Vector2> { nb + up * .10f - outw * .012f, nb, Vector2.Lerp(nb, top, .55f) - up * .030f, top }, 8), lw * .95f, k.ink, -99, 0, .1f, 0);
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
            Vector2 neck = hip + up * (torso + br); neckPos = pos + neck * scale; float sw = child ? .30f : .46f; float shW = child ? .225f : .335f, aw = child ? .085f : .112f; Vector2 shF = neck - side * shW * 1.04f - up * .165f, shB = neck + side * shW * .92f - up * .165f; float tuck = Mathf.Max(sit, curl); shF += side * .05f * tuck; shB -= side * .11f * tuck; float hw = child ? .30f : .50f;
            // hands
            float sF = Mathf.Sin(phase), arm = child ? .52f : .72f; Vector2 restF = shF + new Vector2(face * (-.13f - .40f * walk * sF), -arm * 1.93f + .13f * walk * Mathf.Abs(sF)), restB = shB + new Vector2(face * (.13f + .40f * walk * sF), -arm * 1.93f + .13f * walk * Mathf.Abs(sF));
            if (sit > .01f) { restF = Vector2.Lerp(restF, hip + B(.62f, .10f), sit); restB = Vector2.Lerp(restB, hip + B(.45f, .05f), sit); } if (act == Act.Draw) restF = hip + B(.95f + .10f * Mathf.Sin(T * 5.1f), -.32f + .04f * Mathf.Sin(T * 7.3f)); if (fly > .01f) { restF = Vector2.Lerp(restF, shF + B(-.98f, .52f + .16f * Mathf.Sin(T * 1.7f)), fly); restB = Vector2.Lerp(restB, shB + B(1.22f, -.12f + .14f * Mathf.Sin(T * 1.9f)), fly); } if (curl > .01f) { restF = Vector2.Lerp(restF, hip + B(.55f, -.05f), curl); restB = Vector2.Lerp(restB, hip + B(.50f, .1f), curl); }
            Vector2 tF = hand.HasValue ? (hand.Value - pos) / scale : restF, tB = hand2.HasValue ? (hand2.Value - pos) / scale : restB; float hk = 1 - Mathf.Exp(-9 * G.dt); if (h1 == default) { h1 = restF; h2 = restB; } h1 = Vector2.Lerp(h1, tF, hand.HasValue ? hk * .8f : Mathf.Max(hk, walk)); h2 = Vector2.Lerp(h2, tB, hand2.HasValue ? hk * .8f : Mathf.Max(hk, walk)); Vector2 dF = Vector2.ClampMagnitude(h1 - shF, arm * 1.98f), dB = Vector2.ClampMagnitude(h2 - shB, arm * 1.98f); Vector2 hF = shF + dF, hB = shB + dB; handPos = pos + hF * scale;
            // head
            float hr = -ln * .35f * Mathf.Sign(face) + Mathf.Sin(T * .9f + scale * 9) * .025f; Vector2 hc = neck + up * (child ? .80f : .74f) + side * .06f; headPos = pos + hc * scale; var md = mood; md.yaw += .42f * face * (1 - .3f * sit); md.flow += flow + new Vector2(.05f * Mathf.Sin(T * .7f), 0); md.roll += hr; md.wave += fly * 2;
            if (lookAt.HasValue) { Vector2 g = (lookAt.Value - headPos); g = Vector2.ClampMagnitude(g / (scale * 4), 1); md.gaze = g; md.yaw += g.x * .25f; md.pitch += g.y * .22f; }
            md.pitch -= .20f * curl + .12f * sit * (act == Act.Draw ? 1.6f : 0);

            Head.Setup(hc, hs, md); Head.Back(m, k, detail, T); m.kind = k.lineKind;
            Color far = Color.Lerp(k.skin, k.ink, .08f); Vector2 elB = IK(shB, hB, arm, arm, -Mathf.Sign(face)), elF = IK(shF, hF, arm, arm, fly > .5f ? Mathf.Sign(face) : -Mathf.Sign(face)); Hand(hB, (hB - elB).normalized, k, false); Limb(shB, elB, hB, aw, aw * .80f, aw * .50f, far, true);
            // legs
            for (int i = 0; i < 2; i++)
            {
                float ph = phase + i * Mathf.PI; Vector2 h0 = hip + B(i == 0 ? -.10f : .10f, 0); float st = Mathf.Sin(ph), lift = Mathf.Max(0, Mathf.Cos(ph)); Vector2 ft = new Vector2(face * (i == 0 ? -.12f : .14f) + face * st * .55f * walk, .10f + lift * .34f * walk); ft = Vector2.Lerp(ft, hip + B(i == 0 ? .95f : 1.12f, -.30f), sit); ft = Vector2.Lerp(ft, hip - up * (1.5f - .2f * i) + side * (.12f * Mathf.Sin(T * 2 + i * 2) - .1f), fly); ft = Vector2.Lerp(ft, B(i == 0 ? .05f : .22f, .10f), curl); float ll = legL * .52f;
                Vector2 kn = IK(h0, ft, ll, ll, Mathf.Sign(face)); if (sit > .3f) kn = Vector2.Lerp(kn, hip + B(i == 0 ? .55f : .66f, .18f), sit); Limb(h0, kn, ft, .14f, .11f, .075f, i == 0 ? Color.Lerp(k.skin, k.ink, .08f) : k.skin); Foot(ft, st, walk, i);
            }
            Dress(hip, up, side, hw, sw, neck, hipY, legL, shF, shB, elB, aw);
            // neck and pendant
            var nk = new List<Vector2> { neck - side * .16f - up * .06f, neck - side * .13f + up * .30f, neck + side * .15f + up * .30f, neck + side * .17f - up * .06f }; m.Fill(nk, k.skin); m.Stroke(new[] { nk[0], nk[1] }, lw * .8f, k.ink); m.Stroke(new[] { nk[3], nk[2] }, lw * .8f, k.ink); m.Fill(new List<Vector2> { nk[1], nk[2], Vector2.Lerp(nk[2], nk[3], .55f), Vector2.Lerp(nk[1], nk[0], .35f) }, A(k.ink, .25f));
            if (!child) { Vector2 pd = neck - up * .36f + side * .05f + flow * .04f; m.Stroke(Cv.Smooth(new List<Vector2> { neck - side * .17f + up * .02f, Vector2.Lerp(neck - side * .10f, pd, .6f), pd, Vector2.Lerp(neck + side * .20f, pd, .6f), neck + side * .19f + up * .02f }, 4), lw * .5f, k.ink); m.Dot(pd - up * .04f, .062f, k.ink); m.Dot(pd - up * .04f, .046f, k.stone); m.Dot(pd - up * .02f + side * .015f, .014f, A(Palette.White, .8f)); }
            for (int w = 0; w < wrapped; w++) { float y = .15f + (w * .137f % 1) * (torso - .2f); Vector2 c = hip + up * y; float wd = Mathf.Lerp(hw, sw, y / torso) + .1f; var l = new List<Vector2>(); for (int i = 0; i <= 10; i++) { float t = i / 10f; l.Add(c + side * Mathf.Lerp(-wd, wd, t) + up * (.16f * Mathf.Sin(t * 5 + w * 2.1f) + (w % 2 == 0 ? .2f : -.2f) * (t - .5f) + .02f * Mathf.Sin(T * 2 + w))); } m.Stroke(l, lw * .6f, thread, -99, 0, .1f, .1f); }
            Head.Setup(hc, hs, md); Head.Face(m, k, detail, T);
            if (smile != null) { var l = new List<Vector2>(); foreach (var p in smile) l.Add(Head.Point(p.x, p.y, .9f)); m.Fill(MaskShape(), Palette.Cream); m.Stroke(l, hs * .05f, k.ink); }
            Head.Front(m, k, detail, T); m.kind = k.lineKind;
            Hand(hF, (hF - elF).normalized, k, true); Limb(shF, elF, hF, aw * 1.04f, aw * .84f, aw * .52f, k.skin, true); Shoulder(neck, shF, up, -side, elF, aw * 1.04f, k.skin, true); Strap(neck, up, side, -1); if (!child) Bracelets(elF, hF);
            m.kind = Kind.Ink; if (shade > 0) layer.mat.SetVector("_Tint", Color.Lerp(Color.white, new Color(.35f, .33f, .5f), shade));
            layer.Upload();
        }
        List<Vector2> MaskShape() { var l = Cv.Circle(Vector2.zero, .62f, .40f, 20); for (int i = 0; i < l.Count; i++) l[i] = Head.Point(l[i].x, l[i].y - .72f, .9f); return l; }

        void Dress(Vector2 hip, Vector2 up, Vector2 side, float hw, float sw, Vector2 neck, float hipY, float legL, Vector2 shN, Vector2 shB, Vector2 elB, float aw)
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
            // the bare shoulders and the chest above the dress
            float nl = child ? .20f : .36f; var chestSkin = Cv.Smooth(new List<Vector2> { neck - side * .135f + up * .10f, neck - side * .24f - up * .045f, shN + up * aw * .7f, shN - up * aw * 1.4f, neck - side * sw * .80f - up * (nl + .16f), neck - up * (nl + .22f), neck + side * sw * .74f - up * (nl + .16f), shB - up * aw * 1.4f, shB + up * aw * .7f, neck + side * .22f - up * .045f, neck + side * .135f + up * .10f }, 5, true); m.Fill(chestSkin, k.skin); Shoulder(neck, shB, up, side, elB, aw, k.skin, true);
            if (!child) { Color fold = A(k.ink, .5f); m.Stroke(Cv.Smooth(new List<Vector2> { neck - side * .05f - up * .125f, neck - side * .16f - up * .105f, neck - side * .27f - up * .115f }, 5), lw * .45f, fold, -99, 0, .3f, .5f); m.Stroke(Cv.Smooth(new List<Vector2> { neck + side * .06f - up * .125f, neck + side * .15f - up * .105f, neck + side * .25f - up * .115f }, 5), lw * .45f, fold, -99, 0, .3f, .5f); }
            // bodice: under the arms, in at the waist, out to the skirt; two soft curves at the neckline
            var bl = Cv.Smooth(new List<Vector2> { g[0, 0], hip + up * .46f - side * hw * .70f, hip + up * .70f - side * hw * .76f, neck - side * sw * .86f - up * (nl + .11f), neck - side * sw * .76f - up * (nl - .03f), neck - side * sw * .60f - up * (nl - .09f) }, 6); var brr = Cv.Smooth(new List<Vector2> { g[0, cols - 1], hip + up * .46f + side * hw * .68f, hip + up * .70f + side * hw * .78f, neck + side * sw * .86f - up * (nl + .11f), neck + side * sw * .74f - up * (nl - .03f), neck + side * sw * .54f - up * (nl - .09f) }, 6);
            var top = Cv.Smooth(new List<Vector2> { bl[bl.Count - 1], neck - side * sw * .30f - up * (nl - .02f), neck + side * .015f - up * (nl + .07f), neck + side * sw * .28f - up * (nl - .02f), brr[brr.Count - 1] }, 6); var chest = new List<Vector2>(bl); chest.AddRange(top.GetRange(1, top.Count - 2)); for (int i = brr.Count - 1; i >= 0; i--) chest.Add(brr[i]);
            m.Fill(chest, dc, pt, 2.1f, -99, 0, null, 0, false, 1, hip - new Vector2(7, 3)); m.Stroke(bl, lw, k.ink, -99, 0, 0, 0); m.Stroke(brr, lw, k.ink, -99, 0, 0, 0); m.Stroke(top, lw * .9f, k.ink, -99, 0, 0, 0); Strap(neck, up, side, 1); Strap(neck, up, side, -1);
            var L = new List<Vector2>(); var R = new List<Vector2>(); var H = new List<Vector2>(); for (int r = 0; r < rows; r++) { L.Add(g[r, 0]); R.Add(g[r, cols - 1]); } for (int q = 0; q < cols; q++) H.Add(g[rows - 1, q]); m.Stroke(Cv.Smooth(L, 3), lw, k.ink, -99, 0, 0, 0); m.Stroke(Cv.Smooth(R, 3), lw, k.ink, -99, 0, 0, 0); m.Stroke(Cv.Smooth(H, 4), lw * 1.1f, k.ink, -99, 0, 0, 0);
            for (int f = 0; f < 4; f++) { int q = 1 + f * 2; var l = new List<Vector2>(); for (int r = 1 + f % 2; r < rows; r++) l.Add(g[r, Mathf.Min(cols - 1, q)] + new Vector2(.02f * Mathf.Sin(r + f), 0)); m.Stroke(Cv.Smooth(l, 3), lw * .5f, A(k.ink, .55f), -99, 0, .6f, .1f); }
            if (!look.leafDress && !child) { m.Stroke(Offset(H, .09f), lw * .5f, k.ink); for (int q = 0; q < cols - 1; q++) m.Dot(Vector2.Lerp(H[q], H[q + 1], .5f) + Vector2.up * .17f, .02f, k.ink); }
        }
        static List<Vector2> Offset(List<Vector2> a, float y) { var l = new List<Vector2>(); foreach (var p in a) l.Add(p + Vector2.up * y); return Cv.Smooth(l, 4); }
        void ClothBand(List<Vector2> a, List<Vector2> b, Color c, Pat pt, int r) { m.Cloth(a, b, c, pt, 1.75f / (a.Count - 1), r * .27f, (r + 1) * .27f); }
        /// <summary>From the corner of the neckline up over the slope of the shoulder; e -1 is the near side.</summary>
        void Strap(Vector2 neck, Vector2 up, Vector2 side, float e)
        {
            float sw = child ? .30f : .46f, nl = child ? .20f : .36f; var p = Cv.Smooth(new List<Vector2> { neck + side * e * sw * .57f - up * (nl - .07f), neck + side * e * (child ? .165f : .215f) - up * (child ? .08f : .15f), neck + side * e * (child ? .150f : .188f) + up * .012f }, 6); m.Stroke(p, lw * 1.75f, k.ink, -99, 0, 0, 0, 0); m.Stroke(p, lw * .95f, look.leafDress && !child ? Palette.Hex(0xc85a30) : look.dress, -99, 0, 0, 0, 0);
        }
        void Bracelets(Vector2 sh, Vector2 h) { if (k.lineKind == Kind.Gold) return; Vector2 d = (sh - h).normalized, n = new Vector2(-d.y, d.x); for (int r = 0; r < 2; r++) for (int i = 0; i < 5; i++) { float a = (i - 2) * .5f; Vector2 p = h + d * (.055f + r * .058f + .014f * a * a) + n * a * .066f; m.Dot(p, .0245f, k.ink); m.Dot(p, .0175f, r == 0 ? (i == 2 ? Palette.White : Palette.Hex(0x1f6a48)) : k.stone); } }
        /// <summary>A small hand that goes on from the forearm: palm, four fingers held together, a thumb.</summary>
        void Hand(Vector2 h, Vector2 d, Look k, bool front)
        {
            float z = child ? .82f : 1; Vector2 dn = Vector2.Lerp(d, Vector2.down, .25f * (1 - fly)).normalized; if (front && hand.HasValue) { Vector2 w = (hand.Value - pos) / scale - h; if (w.magnitude > .15f) dn = Vector2.Lerp(d, w.normalized, .5f).normalized; } float s = -Mathf.Sign(face) * Mathf.Sign(dn.y == 0 ? -1 : dn.y); Vector2 n = new Vector2(-dn.y, dn.x) * s; Color sk = front ? k.skin : Color.Lerp(k.skin, k.ink, .08f); System.Func<float, float, Vector2> Q = (x, y) => h + (dn * x + n * y) * z; // y grows towards the thumb
            var th = Cv.Smooth(new List<Vector2> { Q(.02f, .030f), Q(.075f, .082f), Q(.135f, .108f), Q(.150f, .085f), Q(.105f, .045f) }, 4, true); m.Fill(th, sk); th.Add(th[0]); m.Stroke(th, lw * .62f, k.ink, -99, 0, 0, 0);
            var p = Cv.Smooth(new List<Vector2> { Q(-.03f, -.052f), Q(.05f, -.066f), Q(.13f, -.066f), Q(.205f, -.052f), Q(.250f, -.022f), Q(.258f, .006f), Q(.232f, .034f), Q(.150f, .056f), Q(.07f, .060f), Q(-.03f, .052f) }, 4, true); m.Fill(p, sk); m.Stroke(p.GetRange(0, p.Count - 3), lw * .72f, k.ink, -99, 0, 0, 0); for (int i = -1; i <= 1; i++) m.Stroke(new[] { Q(.150f, i * .027f), Q(.225f - .012f * Mathf.Abs(i), i * .024f - .004f) }, lw * .34f, A(k.ink, .7f), -99, 0, .3f, .1f); if (detail > .2f && k.lineKind != Kind.Gold) for (int i = 0; i < 4; i++) m.Dot(Q(.236f - .010f * Mathf.Abs(i - 1.6f), -.036f + i * .022f), .0115f * z, k.nail);
        }
        void Foot(Vector2 f, float st, float w, int i)
        {
            float a = (st * .35f * w - (fly * 1.2f)) * Mathf.Sign(face); Vector2 x = Cv.Rot(B(1, 0).normalized, a), y = Cv.Rot(Vector2.up, a); var p = Cv.Smooth(new List<Vector2> { f - x * .10f - y * .08f, f - x * .08f + y * .06f, f + x * .07f + y * .05f, f + x * .27f - y * .02f, f + x * .30f - y * .09f }, 3, true); m.Fill(p, k.skin); p.Add(p[0]); m.Stroke(p, lw * .8f, k.ink, -99, 0, 0, 0);
            bool col = look.leafDress; m.Stroke(new[] { f - x * .13f - y * .10f, f + x * .33f - y * .11f }, .030f, col ? Palette.Hex(0x4a3a6a) : k.ink, -99, 0, .05f, .05f, 0); m.Stroke(new[] { f + x * .17f - y * .08f, f + x * .20f + y * .03f }, .028f, col ? Palette.Yellow : k.ink, -99, 0, 0, 0, 0); m.Stroke(new[] { f - x * .07f + y * .02f, f + x * .06f + y * .055f }, .026f, col ? Palette.Teal : k.ink, -99, 0, 0, 0, 0);
        }
    }
}
