using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Cennet
{
    /// <summary>The last page. Every line the player has drawn comes back, and finds its place in her face.</summary>
    public class Portrait : Chapter
    {
        public override string Name => "portrait"; static readonly Color W = Palette.Hex(0xf6e9cf), I = Palette.InkC, Night = Palette.Hex(0x0c0a16);
        class Fly { public Vector2[] a, b; public Color ca, cb; public float wa, wb, t0, spin; public Vector2 home; public float drift; public int group; }
        readonly List<Fly> fl = new List<Fly>(); Layer lines, bust, garden, stars; Look look; Mood md = Mood.Calm; float bloom, bustA, eyes, lineA = 1, sky, start; const int NP = 16; static readonly Vector2 BP = new Vector2(0, .95f); const float BS = 1.42f; AudioSource mus; bool still; Layer free;
        static float R(System.Random r) => (float)r.NextDouble();
        protected override void Build()
        {
            Paper(Palette.Hex(0x1c1830), Palette.Hex(0x07060d), new Vector4(0, .5f, 1, 11), Color.white); paper.SetFloat("_Stars", .6f); rig.Flat(Vector2.zero, 11.5f, true); rig.Veil(Palette.Hex(0xfff6e2), 1, 0); rig.Veil(Palette.Hex(0xfff6e2), 0, 4); rig.bloom.intensity.value = .7f; rig.bloom.threshold.value = .85f;
            look = Look.Pinkish; look.hairLen = 2.0f; md.smile = .35f; bust = new Layer("bust", root, 60); garden = new Layer("garden", root, 40); lines = new Layer("lines", root, 70); bust.go.SetActive(false); Prepare(); mus = snd.Music("portrait", .72f, 1.2f, false); start = G.T;
        }
        void DrawBust(InkMesh m) { Head.Bust(m, look, BP, BS, md, 1, G.T); }
        void Prepare()
        {
            var tmp = new InkMesh { rec = new List<InkMesh.Rec>() }; md.blink = 1; DrawBust(tmp); var rec = tmp.rec; rec.RemoveAll(r => r.len < .16f || r.c.a < .2f); rec.Sort((x, y) => (y.len * Mathf.Sqrt(y.w)).CompareTo(x.len * Mathf.Sqrt(x.w))); if (rec.Count > 560) rec.RemoveRange(560, rec.Count - 560);
            var mem = new List<Mark>(Pen.memory); var rnd = new System.Random(12); if (mem.Count < 12) for (int i = 0; i < 40; i++) { var l = new List<Vector2>(); Vector2 q = Vector2.zero; float a = R(rnd) * 6, da = (R(rnd) - .5f) * .5f; for (int k = 0; k < 24; k++) { l.Add(q); a += da + .25f * Mathf.Sin(k * .5f + i); q += Cv.Dir(a) * .25f; } mem.Add(new Mark { p = l.ToArray(), c = i % 3 == 0 ? Palette.Bloom.H(i) : I, chapter = 1 + i % 6, w = .05f }); }
            mem.Sort((x, y) => x.chapter.CompareTo(y.chapter)); // the face comes last
            rec.Sort((x, y) => Rank(x).CompareTo(Rank(y))); int n = rec.Count; for (int i = 0; i < n; i++)
            {
                var r = rec[i]; float u = i / (float)n; int gi = Mathf.Min(5, (int)(u * 6)); var mk = mem[Mathf.Clamp((int)(u * mem.Count) + (i * 7) % Mathf.Max(1, mem.Count / 6), 0, mem.Count - 1)]; var a = Cv.Resample(mk.p, NP); Vector2 c = Vector2.zero; foreach (var p in a) c += p / NP; float mx = .1f; foreach (var p in a) mx = Mathf.Max(mx, (p - c).magnitude); float s = (.35f + .55f * R(rnd)) / mx, rot = (R(rnd) - .5f) * .7f; for (int k = 0; k < NP; k++) a[k] = Cv.Rot(a[k] - c, rot) * s;
                float ga = i * 2.39996f, gr = 2.6f + 7.6f * Mathf.Sqrt(R(rnd)); Color ca = mk.c; float lum = ca.r * .3f + ca.g * .6f + ca.b * .1f; if (lum < .12f) ca = Color.Lerp(Palette.Hex(0xcfc4da), W, R(rnd)); ca *= 1.15f; ca.a = .75f;
                fl.Add(new Fly { a = a.ToArray(), b = Cv.Resample(r.p, NP).ToArray(), ca = ca, cb = Color.Lerp(r.c, W, .55f), wa = .018f, wb = Mathf.Clamp(r.w, .009f, .022f), home = new Vector2(Mathf.Cos(ga) * gr * 1.35f, Mathf.Sin(ga) * gr * .75f), drift = R(rnd) * 9, spin = (R(rnd) - .5f) * 5, group = gi, t0 = 8 + gi * 8.6f + (u * 6 - gi) * 5.6f });
            }
            md.blink = 1;
        }
        static float Rank(InkMesh.Rec r) { Vector2 c = Vector2.zero; foreach (var p in r.p) c += p / r.p.Length; Vector2 d = (c - BP) / BS; float f = new Vector2(d.x * 1.1f, d.y * .8f).magnitude; return f < .95f ? 10 - f * 2 : -c.y * .1f - f * .1f; }
        float T => G.T - start;
        public override void Tick()
        {
            base.Tick(); float t = T; if (!still)
            {
                var m = lines.ink; m.Clear(); m.boil = .3f; var pts = new Vector2[NP]; foreach (var f in fl)
                {
                    float e = G.Ease5((t - f.t0) / 3.4f), show = Mathf.Clamp01((t - 1.2f - f.drift * .35f) / 2.5f); if (show <= 0) continue; Vector2 h = f.home + new Vector2(Cv.N(f.drift, t * .10f), Cv.N(f.drift + 30, t * .10f)) * .9f; float ro = f.spin * Mathf.Sin(e * Mathf.PI) + .25f * Mathf.Sin(t * .2f + f.drift); float arc = Mathf.Sin(e * Mathf.PI);
                    for (int k = 0; k < NP; k++) { float ek = G.Ease5((t - f.t0 - k * .035f) / 3.2f); Vector2 p0 = h + Cv.Rot(f.a[k], ro); Vector2 q = Vector2.LerpUnclamped(p0, f.b[k], ek); Vector2 d = f.b[k] - h; q += new Vector2(-d.y, d.x) * .22f * Mathf.Sin(ek * Mathf.PI) * (f.group % 2 == 0 ? 1 : -1); pts[k] = q; }
                    Color c = Color.Lerp(f.ca, f.cb, e); c = Color.Lerp(c, Palette.Hex(0xffd890, 1.7f), arc * .7f); c.a = Mathf.Lerp(f.ca.a, 1, e) * show; m.kind = Kind.Ink; m.Stroke(pts, Mathf.Lerp(f.wa, f.wb, e) + arc * .012f, c, -99, 0, .15f, .2f, .1f, 0, f.drift * .1f);
                }
                lines.Alpha = lineA; lines.Upload();
            }
            if (bustA > 0) { md.flow = new Vector2(.12f * Mathf.Sin(t * .6f) + .22f * bloom * Mathf.Sin(t * .35f), .02f); md.yaw = .05f * Mathf.Sin(t * .3f); md.blink = Mathf.Max(1 - eyes, eyes > .9f && Mathf.Repeat(t, 5.3f) < .2f ? Mathf.Sin(Mathf.Repeat(t, 5.3f) / .2f * Mathf.PI) : 0); md.smile = Mathf.Lerp(.35f, .75f, bloom); var b = bust.ink; b.Clear(); DrawBust(b); bust.Alpha = 1; bust.mat.SetFloat("_Rise", Mathf.Lerp(-6.5f, 6.5f, bustA)); bust.mat.SetFloat("_RiseW", 1.6f); bust.Upload(); }
            Color A = Color.Lerp(Palette.Hex(0x1c1830), Palette.Hex(0xf7e8cc), sky), B = Color.Lerp(Palette.Hex(0x07060d), Palette.Hex(0xe0b890), sky); paper.SetVector("_A", A); paper.SetVector("_B", B); paper.SetVector("_Lamp", new Vector4(0, .5f, 1 + 4 * sky + 1.5f * Mathf.Clamp01(t / 60), 11 + 4 * sky)); paper.SetFloat("_Stars", .6f * (1 - sky));
        }
        IEnumerator At(float t) { while (T < t) yield return null; }
        protected override IEnumerator Story()
        {
            string[] tr = { "O gece çektiğin ilk çizgi.", "Yürüdüğün yollar.", "Başkaları için taşıdığın düğümler.", "Kaybolduğun yerler.", "Birlikte çizdiğiniz kanatlar.", "Üstünden uçtuğun bütün duygular." }, en = { "The first line you drew, at night.", "The roads you walked.", "The knots you carried for others.", "The places where you were lost.", "The wing you drew together.", "Everything you flew over." };
            yield return At(3); Line("Çizdiğin hiçbir çizgi kaybolmadı.", "Not one line was lost.", W, 2.6f, -.43f, .05f); for (int i = 0; i < 6; i++) { yield return At(9.2f + i * 8.6f); Line(tr[i], en[i], W, 3.0f, -.43f, .05f); snd.Fx("n_" + Snd.Minor[i], .22f); }
            yield return At(60.5f); snd.Fx("inhale", .4f); yield return At(63.6f); bust.go.SetActive(true); snd.Fx("light", .6f); var occ = new List<Vector3> { new Vector3(0, 1.1f, 2.7f), new Vector3(0, -2.4f, 2.9f), new Vector3(0, -5, 3.4f) };
            for (int i = 0; i < 9; i++) { float a = -.7f + i * (Mathf.PI + 1.4f) / 8; var p = new List<Vector2>(); for (int k = 0; k <= 26; k++) { float u = k / 26f, r = 2.5f + u * 6.5f; p.Add(new Vector2(0, .2f) + Cv.Dir(a + .55f * Mathf.Sin(u * 3 + i) * (i % 2 == 0 ? 1 : -1)) * new Vector2(r * 1.15f, r * .9f)); } garden.ink.kind = Kind.Ink; garden.ink.second = I; garden.ink.Stroke(p, .05f, I, G.T + .3f + i * .22f, 4); Motif.Garden(garden.ink, p, Palette.Bloom, 60 + i * 13, G.T + .5f + i * .22f, 1.9f, 1.75f, occ, 1.35f); } garden.Upload();
            yield return Over(5.5f, t => { bustA = Mathf.Max(.001f, G.Ease(t)); sky = G.Ease(t * 1.1f); lineA = 1 - G.Ease((t - .45f) * 2); rig.bloom.intensity.value = Mathf.Lerp(.7f, .4f, t); rig.bloom.threshold.value = Mathf.Lerp(.85f, 1, t); }); still = true; lines.go.SetActive(false); yield return Over(1.6f, t => eyes = G.Ease(t)); snd.Fx("heart", .8f); yield return Over(3, t => bloom = G.Ease(t)); rig.follow = .25f; rig.Flat(BP + new Vector2(0, -.5f), 7.8f); yield return At(80); { var y = Line("Onu sen çizdin.", "You drew her.", I, 3.4f, -.40f, .062f); y.Shift(new Vector3(-.72f, 0, 0)); } yield return At(90); rig.follow = .3f; rig.Flat(Vector2.zero, 11.5f); yield return At(97);
            // the picture is taken for the real desk
            var rt = new RenderTexture(1024, 1448, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4, useMipMap = false, name = "Portrait" }; var go = new GameObject("taker"); go.transform.SetParent(root, false); var c = go.AddComponent<Camera>(); c.CopyFrom(rig.cam); c.targetTexture = rt; float ph = 9.4f; go.transform.position = new Vector3(0, .1f, -ph * .5f / Mathf.Tan(16 * Mathf.Deg2Rad)); go.transform.rotation = Quaternion.identity; c.fieldOfView = 32; c.aspect = .7071f; c.enabled = false; yield return null; c.Render(); var tx = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, true) { name = "Portrait", anisoLevel = 8 }; var ac = RenderTexture.active; RenderTexture.active = rt; tx.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tx.Apply(true); RenderTexture.active = ac; if (Morning.picture) Object.Destroy(Morning.picture); Morning.picture = tx; c.targetTexture = null; rt.Release(); Object.Destroy(rt); Object.Destroy(go);
            rig.follow = .9f; rig.Flat(new Vector2(0, .1f), 9.4f); rig.Veil(Palette.Hex(0xfff6e2), 1, 2.4f, new Vector2(.5f, .5f)); yield return Wait(2.6f);
        }
    }
}
