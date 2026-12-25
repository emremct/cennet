using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Cennet
{
    /// <summary>The cover. Her eyes are closed until you touch the page.</summary>
    public class Title : Chapter
    {
        public override string Name => "title"; Layer face; Look look; float open; Say lang, full; bool started; float t0;
        static readonly Color Ink = Palette.InkC;
        protected override void Build()
        {
            t0 = G.T; Paper(Palette.Hex(0xf1e6d0), Palette.Hex(0x3a2c3a), new Vector4(-1.5f, 1.2f, 6.5f, 10.5f), new Color(1, .95f, .84f)); rig.Flat(new Vector2(0, 0), Mathf.Max(9, 12.9f / rig.cam.aspect), true); rig.Veil(Palette.Hex(0x0c090e), 1, 0); rig.Veil(Palette.Hex(0x0c090e), 0, 3); snd.Music("desk", .42f, 3);
            look = Look.InkLook; look.pattern = 1; look.hair3 = Palette.Hex(0xb08a4a); look.gold = Palette.GoldC; look.hairLen = 2.0f; face = new Layer("face", root, 10);
            var gl = new Layer("garden", root, 0); var occ = new List<Vector3> { new Vector3(-3.4f, .2f, 2.6f), new Vector3(3.4f, .2f, 2.2f) }; var pal = Palette.MonoGold; System.Func<Vector2, bool> ok = p => !(p.x > .4f && p.y > -3.15f && p.y < 2.2f);
            Motif.Garden(gl.ink, Cv.Smooth(Cv.P(-9, -4.0f, -6, -3.4f, -3, -4.1f, 0, -3.5f, 3, -4.1f, 6, -3.5f, 9, -4), 12), pal, 5, G.T + 1.5f, 3.4f, 1.9f, occ, 1.3f, true, ok); Motif.Garden(gl.ink, Cv.Smooth(Cv.P(9, 4.3f, 5, 4.0f, 1, 4.4f, -3, 4.1f, -9, 4.4f), 12), pal, 9, G.T + 2f, 3.4f, 1.6f, occ, 1.1f, true, ok); gl.ink.Stroke(Cv.Smooth(Cv.P(-9, -4.0f, -6, -3.4f, -3, -4.1f, 0, -3.5f, 3, -4.1f, 6, -3.5f, 9, -4), 12), .04f, Ink, G.T + 1, 5); gl.ink.Stroke(Cv.Smooth(Cv.P(9, 4.3f, 5, 4.0f, 1, 4.4f, -3, 4.1f, -9, 4.4f), 12), .035f, Ink, G.T + 1.5f, 5); gl.Upload();
        }
        public override void Tick()
        {
            base.Tick(); var m = face.ink; m.Clear(); var md = Mood.Calm; md.blink = 1 - open; md.smile = .15f + .15f * open; md.roll = .03f * Mathf.Sin(G.T * .5f); md.pitch = -.12f * (1 - open); md.flow = new Vector2(.12f * Mathf.Sin(G.T * .6f), 0); Head.Bust(m, look, new Vector2(-3.4f, .55f), 1.42f, md, 1, G.T); face.Upload(); face.mat.SetFloat("_Rise", Mathf.Lerp(-5, 6, G.Ease((G.T - t0 - 1) / 5)));
        }
        protected override IEnumerator Story()
        {
            yield return Wait(3.2f); var a = Say.At(root, new Vector3(3.4f, .75f, 0), "Cennet", 1.75f, Ink, -1, 900, true, TMPro.TextAlignmentOptions.Center, 20, .35f); yield return Wait(2.6f); var b = Say.At(root, new Vector3(3.4f, -.45f, 0), G.L("bir çizginin hikâyesi", "the story of a line"), .46f, Ink); yield return Wait(1.6f);
            var c = Say.At(root, new Vector3(3.4f, -1.45f, 0), G.L("başlamak için dokun", "touch to begin"), .30f, Palette.Hex(0x8a5a20)); Color dim = Palette.Hex(0x4a3a3e); Vector2 pf = new Vector2(Full.Can ? 2.45f : 99, -2.1f), pl = new Vector2(Full.Can ? 4.45f : 3.4f, -2.1f); full = Say.At(root, pf, Full.Label, .28f, dim); lang = Say.At(root, pl, G.tr ? "English" : "Türkçe", .28f, dim); bool wasFull = Full.On;
            Guide.Hold(true); while (true)
            {
                if (Full.On != wasFull) { wasFull = Full.On; full.Set(Full.Label); }
                Vector2 w = G.World(); bool of = !G.bot && Mathf.Abs(w.x - pf.x) < .95f && Mathf.Abs(w.y - pf.y) < .28f, ol = !G.bot && Mathf.Abs(w.x - pl.x) < .8f && Mathf.Abs(w.y - pl.y) < .28f; full.SetColor(of ? Palette.Hex(0xb8651a) : dim); lang.SetColor(ol ? Palette.Hex(0xb8651a) : dim);
                if (G.pressed) { if (of) { Full.Toggle(); snd.Fx("page", .3f); } else if (ol) { G.tr = !G.tr; PlayerPrefs.SetInt("dil", G.tr ? 1 : 0); b.Set(G.L("bir çizginin hikâyesi", "the story of a line")); c.Set(G.L("başlamak için dokun", "touch to begin")); lang.Set(G.tr ? "English" : "Türkçe"); full.Set(Full.Label); snd.Fx("page", .4f); } else break; }
                yield return null;
            }
            Guide.None(); snd.Fx("open", .4f); a.Out(2); b.Out(1); c.Out(.6f); lang.Out(.6f); full.Out(.6f); yield return Over(1.4f, t => open = G.Ease(t)); rig.follow = .8f; rig.Flat(new Vector2(-3.4f, .75f), 3.6f); yield return Wait(1.6f); rig.Veil(Palette.Hex(0x0c090e), 1, 1.8f, new Vector2(.5f, .5f)); yield return Wait(2);
        }
    }

    /// <summary>Night. A lamp, a page, a pen. The first dot, the first line.</summary>
    public class Desk : Chapter
    {
        public override string Name => "desk"; float lamp; Vector2 dot; Layer ink; static readonly Color W = Palette.Hex(0xf0dfc0), I = Palette.InkC; Figure c;
        protected override void Build()
        {
            Paper(Palette.Hex(0xf1e4ca), Palette.Hex(0x0b080d), new Vector4(0, .4f, .1f, .2f), new Color(1, .93f, .80f)); rig.Flat(Vector2.zero, 9, true); rig.Veil(Palette.Hex(0xf1e4ca), 1, 0); rig.Veil(Palette.Hex(0xf1e4ca), 0, 1.6f); snd.Music("desk", .5f, 3); lamp = 1; ink = new Layer("ink", root, 30);
        }
        public override void Tick() { base.Tick(); paper.SetVector("_Lamp", new Vector4(0, .4f + lampY, 5.2f * lamp - .6f * (1 - lamp), 8.8f * lamp + .02f)); }
        protected override IEnumerator Story()
        {
            yield return Over(1.6f, t => lamp = 1); yield return Wait(.3f);
            // the first dot
            var s = Line("Basılı tut. Mürekkep yayılsın.", "Keep holding. Let the ink spread.", I, -1, -.32f, .046f); pen.on = true; pen.garden = false; pen.width = .03f; pen.maxLen = .3f; Guide.path = null; Guide.Hold(true); G.botWorld = new Vector2(0, .3f); float h = 0; bool on = false; var blot = new Layer("dot", root, 31);
            while (h < 1) { if (G.pressed) { dot = Vector2.ClampMagnitude(G.World(), 3.2f); on = true; h = Mathf.Max(h, .05f); snd.Fx("heart", .7f); } if (G.down && on) { h += G.dt / 2.6f; snd.Pen(.12f); } else h = Mathf.Max(0, h - G.dt * .5f); blot.ink.Clear(); if (on && h > 0) { var o = new List<Vector2>(); for (int i = 0; i < 40; i++) { float a = i * 6.2832f / 40; o.Add(dot + Cv.Dir(a) * (.04f + .52f * h * (1 + .12f * h * Mathf.Sin(a * 5 + 1) + .07f * Mathf.Sin(a * 11)))); } blot.ink.Fill(Cv.Smooth(o, 2, true), I); } blot.Upload(); yield return null; }
            Guide.None(); pen.Cancel(); pen.on = false; s.Out(); snd.Fx("open", .6f); snd.Fx("heart", .8f); yield return Wait(.5f);
            // the dot looks back
            yield return Over(.5f, t => blot.t.localScale = Vector3.one * (1 + .0f * t)); Motif.Eye(ink.ink, dot, 0, 1.15f, I, Palette.White, Palette.GoldC, G.T); ink.Upload(); yield return Over(.6f, t => blot.Alpha = 1 - t); yield return Speak("Yalnız kalan nokta göz olur. Birini arar.", "A dot cannot stay alone. It looks for someone.", I, 2.2f, -.36f, .046f);
            // the first line
            s = Line("Şimdi bir çizgi çek. İçinden nasıl gelirse.", "Now draw a line. Wherever you like.", I, -1, -.38f, .046f); pen.on = true; pen.garden = true; pen.maxLen = 40; pen.width = .05f; pen.drawn = 0; pen.occupied.Add(new Vector3(dot.x, dot.y, 1.25f)); Guide.botSpeed = 5; Guide.Path(Cv.Smooth(new List<Vector2> { new Vector2(-4.6f, -1.6f), new Vector2(-2.2f, -.9f), new Vector2(.4f, -1.8f), new Vector2(2.6f, -.8f), new Vector2(4.6f, -1.5f) }, 10), 4);
            yield return Until(() => pen.drawn > 7 && !pen.Drawing); s.Out(); Guide.None(); yield return Wait(1.5f); yield return Speak("Kimse istemedi ondan. Kendiliğinden büyüyor.", "It grows, and nobody asked it to.", I, 1.8f, -.38f, .046f);
            s = Line("Bir tane daha.", "Again.", I, -1, -.38f, .046f); pen.drawn = 0; Guide.Path(Cv.Smooth(new List<Vector2> { new Vector2(3.8f, 1.3f), new Vector2(1.8f, 2.6f), new Vector2(-1.2f, 2.4f), new Vector2(-3.8f, 1.7f), new Vector2(-4.4f, .3f) }, 10), 4); yield return Until(() => pen.drawn > 5 && !pen.Drawing); s.Out(); Guide.None(); yield return Wait(1.6f); pen.on = false;
            // she steps out of the ink
            var gr = new Layer("ground", root, 25); var line = Cv.Smooth(Cv.P(-14, -10.2f, -7, -9.8f, 0, -10f, 7, -9.7f, 16, -10.1f), 12); gr.ink.Stroke(line, .05f, I, G.T + 1, 3); gr.Upload(); rig.follow = .9f; rig.Flat(new Vector2(0, -8.4f), 6); yield return Over(2.4f, t => { lampY = -9 * G.Ease(t); }); c = Fig("cennet", Look.InkLook, new Vector2(0, -10f), 40); c.scale = .62f; c.detail = .7f; c.mood.blink = 1; c.autoBlink = false;
            snd.Fx("light", .35f); yield return Over(4.5f, t => { c.layer.mat.SetFloat("_Rise", Mathf.Lerp(-.3f, 5.6f, G.Ease(t))); c.mood.blink = 1; }); yield return Wait(.4f); yield return Over(.5f, t => c.mood.blink = 1 - t); c.autoBlink = true; c.lookAt = new Vector2(0, -8f); yield return Speak("İşte bu sensin.", "Here you are.", I, 1.8f, -.40f, .05f);
            c.lookAt = new Vector2(8, -8.5f); snd.Music("dot", .42f, 5); yield return Wait(.6f); rig.follow = 1.2f; rig.Flat(new Vector2(4, -8.4f), 6); yield return WalkTo(c, 7.6f, 2f); rig.Veil(Palette.Cream, 1, 1.2f, new Vector2(.9f, .5f)); yield return Wait(1.3f);
        }
        float lampY;
    }

    /// <summary>I. The Line. She walks wherever you draw.</summary>
    public class LinePage : Chapter
    {
        public override string Name => "line"; Figure c, kid; static readonly Color I = Palette.InkC; readonly List<Vector2> way = new List<Vector2>(); float s, wayLen; readonly List<List<Vector2>> land = new List<List<Vector2>>(); int next = 1; Vector2 eyeAt; Layer eye, rain, leafL; float eyeOpen, eyeTo; bool freeWalk = true; float speed = 1.75f; bool raining, sheltered; float rainAmt; float kidX, kidTo; bool camFollow = true; float camH = 7.2f; float hold = 1e9f; readonly System.Random rnd = new System.Random(4);
        static readonly float[] X0 = { -10, 12.5f, 26.5f, 41.5f, 58 }, X1 = { 7.5f, 21.5f, 34.5f, 53, 84 }, Y = { 0, .4f, 2.2f, .3f, 1.0f };
        float H(int i, float x) { float t = Mathf.InverseLerp(X0[i], X1[i], x); return Y[i] + .45f * Mathf.Sin(x * .42f + i * 2) + .22f * Mathf.Sin(x * .9f + i) + (i == 2 ? .5f * Mathf.Sin(t * Mathf.PI) : 0); }
        protected override void Build()
        {
            Paper(Palette.Hex(0xf4ebd8), Palette.Hex(0xb9a48c), new Vector4(0, 3, 9, 17), new Color(1, .97f, .92f), 420); Wash(new Color(.86f, .82f, .80f, .5f), new Color(.98f, .93f, .84f, .5f), .10f); rig.Veil(Palette.Cream, 1, 0); rig.Veil(Palette.Cream, 0, 2.2f); snd.Music("dot", .42f, 3);
            for (int i = 0; i < 5; i++) Island(i); Far(); way.AddRange(land[0]); Measure(); s = 4.2f; c = Fig("cennet", Look.InkLook, Cv.At(way, s, out _), 60); c.scale = .42f; c.detail = .5f; kid = Fig("child", Look.Child, new Vector2(20, H(1, 20)), 58, true); kid.layer.go.SetActive(false); kid.look.lineKind = Kind.Crayon; pen.on = true; pen.pal = Palette.MonoGold; pen.done = Drawn; pen.order = 40; pen.allow = p => true; eye = new Layer("deepeye", root, 8); eyeAt = new Vector2(38, -1.2f); rain = new Layer("rain", root, 80); leafL = new Layer("leaf", root, 62); rig.Flat(new Vector2(c.pos.x + 2, 1.5f), camH, true);
        }
        void Measure() { wayLen = Cv.Length(way); }
        void Island(int i)
        {
            var l = new Layer("land" + i, root, 10); var m = l.ink; var top = new List<Vector2>(); int n = Mathf.RoundToInt((X1[i] - X0[i]) * 5); for (int k = 0; k <= n; k++) { float x = Mathf.Lerp(X0[i], X1[i], k / (float)n); top.Add(new Vector2(x, H(i, x))); } land.Add(top);
            float cx = (X0[i] + X1[i]) / 2, w = (X1[i] - X0[i]) / 2; System.Func<float, float, Vector2> low = (x, d) => { float e = Mathf.Clamp01(1 - Mathf.Pow(Mathf.Abs(x - cx) / w, 6)); return new Vector2(cx + (x - cx) * (1 - .05f * d), H(i, x) - d * (.25f + .95f * e) - .15f * Mathf.Sin(x * 1.1f + d * 2) * d * .5f); };
            float[] D = { 0, .28f, .95f, 1.25f, 2.2f, 2.6f, 3.9f, 6.5f }; Pat[] ps = { Pat.Solid, Pat.Scales, Pat.Dots, Pat.Truchet, Pat.Stripes, Pat.Waves, Pat.Spiral, Pat.Feather, Pat.Checker, Pat.Brick, Pat.Rings, Pat.Eyes, Pat.Hatch };
            m.second = I; for (int b = 0; b < D.Length - 1; b++)
            {
                int k = 0; while (k < top.Count - 1)
                {
                    int e = Mathf.Min(top.Count - 1, k + 8 + rnd.Next(16)); if (top.Count - 1 - e < 6) e = top.Count - 1; var a = new List<Vector2>(); var z = new List<Vector2>(); for (int q = k; q <= e; q++) { a.Add(low(top[q].x, D[b])); z.Add(low(top[q].x, D[b + 1])); }
                    float th = D[b + 1] - D[b]; Pat p = b == 0 ? Pat.Stripes : b == 2 || b == 4 ? (rnd.Next(2) == 0 ? Pat.Dots : Pat.Solid) : ps[rnd.Next(ps.Length)]; int r = rnd.Next(9); Color f = r == 0 ? Palette.GoldC : r == 1 ? Palette.Hex(0xd9c6a4) : r == 2 ? I : Palette.Cream; m.second = f == I ? Palette.Cream : I; if (p == Pat.Solid && f == Palette.Cream) f = Palette.Hex(0xe4d5b8); float sc = b == 0 ? 2.4f : 1.5f + (float)rnd.NextDouble() * .8f; m.Band(a, z, f, p, sc, th * sc); m.Stroke(new[] { a[0], z[0] }, .022f, I, -99, 0, 0, 0); k = e;
                }
                var ln = new List<Vector2>(); foreach (var t in top) ln.Add(low(t.x, D[b])); m.Stroke(ln, b == 0 ? .055f : .028f, I, -99, 0, .01f, .01f);
            }
            var side = new List<Vector2>(); foreach (float d in D) side.Add(low(X0[i], d)); m.Stroke(Cv.Smooth(side, 4), .05f, I, -99, 0, 0, 0); side.Clear(); foreach (float d in D) side.Add(low(X1[i], d)); m.Stroke(Cv.Smooth(side, 4), .05f, I, -99, 0, 0, 0);
            var occ = new List<Vector3>(); m.kind = Kind.Ink; var gb = new Layer("grow" + i, root, 9); var topIn = top.GetRange(4, top.Count - 8); Motif.Garden(gb.ink, topIn, Palette.MonoGold, 31 + i * 17, -50, 5, 1.5f, occ, .55f, true); gb.Upload(); l.Upload();
        }
        void Far() // hills of the mind, further back
        {
            for (int d = 0; d < 3; d++) { float z = 26 - d * 9; var l = new Layer("far" + d, root, -100 + d * 10, z); var top = new List<Vector2>(); for (int k = 0; k <= 220; k++) { float x = -30 + k * .75f; top.Add(new Vector2(x, 3.4f - d * 1.6f + 2.2f * Mathf.PerlinNoise(x * .09f + d * 9, 3) + 1.1f * Mathf.PerlinNoise(x * .3f, d * 5) - z * .06f)); } var bot = new List<Vector2>(); foreach (var p in top) bot.Add(new Vector2(p.x, -22)); Color f = Color.Lerp(Palette.Hex(0xe9dcc4), Palette.Hex(0xcdbb9f), d * .4f); l.ink.second = Color.Lerp(f, I, .22f + d * .08f); Pat[] pp = { Pat.Waves, Pat.Scales, Pat.Feather }; l.ink.Band(top, bot, f, pp[d], .55f, 14, -99, 0, 1); l.ink.Stroke(top, .05f, Color.Lerp(f, I, .5f)); if (d == 1) { Motif.Moon(l.ink, new Vector2(30, 13), 2.6f, I, Palette.GoldC, -50); for (int i = 0; i < 26; i++) Motif.Star(l.ink, new Vector2(-20 + i * 5.3f + 2 * Mathf.Sin(i * 7), 11 + 4 * Mathf.Sin(i * 3.3f)), .32f, Color.Lerp(I, f, .35f), -50); } l.Upload(); }
        }
        void Drawn(List<Vector2> p)
        {
            if (raining) { TryShelter(p); return; }
            Vector2 end = way[way.Count - 1]; if (p[0].x > p[p.Count - 1].x) p = new List<Vector2>(p.AsEnumerableReversed()); int k0 = 0; float best = 1e9f; for (int i = 0; i < p.Count; i++) { float d = Vector2.Distance(p[i], end); if (d < best) { best = d; k0 = i; } }
            if (best > 2.6f || next >= land.Count) return; var add = p.GetRange(k0, p.Count - k0); if (add.Count < 2 || add[add.Count - 1].x < end.x + .3f) return; way.Add(Vector2.Lerp(end, add[0], .5f)); way.AddRange(add); Vector2 e2 = way[way.Count - 1]; var L = land[next]; float dd = 1e9f; int at = 0; for (int i = 0; i < L.Count; i++) { float d = Vector2.Distance(L[i], e2); if (d < dd) { dd = d; at = i; } }
            if (dd < 2.2f) { for (int i = at; i < L.Count; i++) way.Add(L[i]); next++; Guide.None(); snd.Fx("gate", .35f); } Measure(); bridged = next;
        }
        int bridged = 1;
        void Offer(int i) { Vector2 a = way[way.Count - 1], b = land[i][0]; var l = new List<Vector2>(); for (int k = 0; k <= 14; k++) { float t = k / 14f; l.Add(Vector2.Lerp(a, b, t) + new Vector2(0, .55f * Mathf.Sin(t * Mathf.PI))); } Guide.botSpeed = 4.5f; Guide.Path(l, 4); }
        public override void Tick()
        {
            float edge = Mathf.Min(wayLen - .55f, hold); if (freeWalk && s < edge) { s = Mathf.Min(edge, s + speed * G.dt); c.act = Act.Walk; } else c.act = Act.Stand; c.pos = Cv.At(way, s, out var dir) - new Vector2(0, .02f); c.lean = Mathf.Clamp(-dir.y * .3f, -.25f, .25f); c.facing = 1;
            if (kid.layer.go.activeSelf) { if (kid.pos.x < kidTo - .05f) { float x = Mathf.Min(kidTo, kid.pos.x + 4.4f * G.dt); kid.facing = 1; kid.act = Act.Walk; kid.pos = new Vector2(x, KidY(x) + .35f * Mathf.Abs(Mathf.Sin(x * 1.9f))); } else { kid.act = Act.Stand; kid.facing = -1; kid.pos.y = KidY(kid.pos.x); } }
            if (camFollow) rig.Flat(new Vector2(c.pos.x + camH * .30f, c.pos.y + camH * .18f), camH); paper.SetVector("_Lamp", new Vector4(rig.Cur.x - 2, rig.Cur.y + 2, 6, 15));
            eyeOpen = G.Damp(eyeOpen, eyeTo, 1.1f); if (eyeOpen > .01f && Mathf.Abs(c.pos.x - eyeAt.x) < 24) { var m = eye.ink; m.Clear(); m.boil = .4f; Motif.Eye(m, eyeAt, 0, 3.3f, I, Palette.White, Palette.GoldC, -50, true, Mathf.Max(.05f, eyeOpen), Vector2.ClampMagnitude((c.pos + Vector2.up - eyeAt) * .3f, 1)); for (int k = 0; k < 5; k++) { var a = Cv.Circle(eyeAt, 3.7f + k * .42f, (1.75f + k * .42f), 40, Mathf.PI, Mathf.PI); m.Stroke(a, .02f + .012f * (k % 2), I, -99, 0, .2f, .2f); } eye.Upload(); }
            if (rainAmt > .01f || raining) Rain(); base.Tick();
        }
        float KidY(float x) { for (int i = 0; i < 5; i++) if (x >= X0[i] && x <= X1[i]) return H(i, x); for (int i = 0; i < 4; i++) if (x > X1[i] && x < X0[i + 1]) { float t = Mathf.InverseLerp(X1[i], X0[i + 1], x); return Mathf.Lerp(H(i, X1[i]), H(i + 1, X0[i + 1]), t) + 1.6f * Mathf.Sin(t * Mathf.PI); } return 0; }
        static readonly string[] wtr = { "sonra", "boş ver", "bir şeyim yok", "alıştım", "ayıp", "sus", "geçer", "neyse", "abartma", "kaç yaşına geldin" }, wen = { "later", "never mind", "it's nothing", "I'm used to it", "shame", "hush", "it will pass", "anyway", "don't exaggerate", "you're grown up now" }; float nextWord; int wi;
        void Rain()
        {
            rainAmt = G.Damp(rainAmt, raining ? 1 : 0, 1.2f); var m = rain.ink; m.Clear(); m.boil = 0; Color k = I; k.a = .8f * rainAmt; for (int i = 0; i < 120; i++) { float sd = (i * .618f) % 1, x = c.pos.x - 9 + ((i * 1.37f) % 19), y0 = c.pos.y + 7 - ((G.T * (6 + 3 * sd) + sd * 40) % 11); if (sheltered && Mathf.Abs(x - c.pos.x) < 1.5f && y0 < c.pos.y + 2.9f) continue; m.Stroke(new[] { new Vector2(x, y0), new Vector2(x - .05f, y0 - .45f - .3f * sd) }, .016f + .012f * sd, k, -99, 0, .4f, .1f, 0); } rain.Upload();
            if (raining && G.T > nextWord) { nextWord = G.T + .55f; int i = wi++ % wtr.Length; float x = c.pos.x - 6 + ((wi * 3.7f) % 13); if (sheltered && Mathf.Abs(x - c.pos.x) < 2.2f) x += 4.4f; var w = Say.At(root, new Vector3(x, c.pos.y + 5.2f, 0), G.L(wtr[i], wen[i]), .42f, new Color(I.r, I.g, I.b, .9f), 1.2f, 81, false, TMPro.TextAlignmentOptions.Center, 8, .01f); w.drift = -1.9f; }
        }
        void TryShelter(List<Vector2> p) { float x0 = 1e9f, x1 = -1e9f, y = 0; foreach (var q in p) { x0 = Mathf.Min(x0, q.x); x1 = Mathf.Max(x1, q.x); y += q.y / p.Count; } if (x0 < c.pos.x - .3f && x1 > c.pos.x + .3f && y > c.pos.y + 1.6f) { sheltered = true; for (int i = 0; i < 4; i++) Motif.Leaf(leafL.ink, new Vector2(c.pos.x, y - .1f), .25f + i * .88f, 1.7f - .15f * i, I, i % 2 == 0 ? Palette.GoldC : Palette.Cream, G.T + i * .15f); leafL.ink.Stroke(new[] { new Vector2(c.pos.x + .4f, c.pos.y + .8f), new Vector2(c.pos.x + .15f, c.pos.y + 1.6f), new Vector2(c.pos.x, y) }, .045f, I, G.T, .6f); leafL.Upload(); snd.Fx("gate", .5f); } }
        IEnumerator Cross(int i, float zoom = 7.4f) { yield return Until(() => s > wayLen - 1.2f); camH = zoom; Offer(i); yield return Until(() => next > i); camH = 7.2f; }
        void Note(float x, float y, string tr, string en) => Line(tr, en, I, 4.2f, .37f, .054f);
        protected override IEnumerator Story()
        {
            hold = s; yield return Wait(1.4f); yield return Card("I", "Çizgi", "The Line", I); hold = 1e9f; yield return Until(() => s > wayLen - 1.4f); c.lookAt = new Vector2(10, 4); yield return Wait(.6f); var h = Line("Yol burada bitiyor. Gerisini sen çiz.", "The road ends here. Draw the rest of it.", I, -1, .37f, .054f); Offer(1); yield return Until(() => next > 1); h.Out(); c.lookAt = null; Note(12, 4.6f, "Sen nereye çizersen, yol orası.", "You walk wherever you draw.");
            kid.layer.go.SetActive(true); kid.pos = new Vector2(19, H(1, 19)); kidTo = 19; kid.mood.smile = .7f; yield return Until(() => c.pos.x > 13.5f); snd.crayonPen = false; kid.lookAt = c.pos + Vector2.up * 1.5f; c.lookAt = new Vector2(19, 2); yield return Wait(.6f); snd.Fx("open", .35f, 1.2f); kidTo = 32; hold = s; yield return Wait(.9f); Note(17, 5.0f, "Bu çocuk sana bir yerden tanıdık geliyor.", "You know this child from somewhere."); yield return Wait(1.3f); hold = 1e9f; c.lookAt = null;
            yield return Cross(2, 9.5f); Note(29, 7.4f, "İçine attığın hiçbir şey yok olmaz.", "Nothing you push down is ever gone."); yield return Until(() => c.pos.x > 30); kidTo = 50; yield return Until(() => s > wayLen - 1.2f); camH = 11; Offer(3); yield return Wait(1); snd.Fx("heart", .9f); eyeTo = .25f; yield return Until(() => next > 3); snd.Fx("open", .5f, .6f); eyeTo = 1; Note(38, 6.9f, "Sadece derinde uyur.", "It only sleeps underneath."); yield return Until(() => c.pos.x > 43.5f); camH = 7.2f; eyeTo = 0;
            // rain made of everything that was swallowed
            yield return Until(() => c.pos.x > 46.5f); hold = s; raining = true; kidTo = 62; camFollow = false; rig.Flat(new Vector2(c.pos.x, c.pos.y + 2.4f), 7.6f); c.mood.sad = 1; c.mood.smile = -.2f; c.lean = .1f; yield return Over(1.5f, t => c.mood.sad = t); yield return Wait(1.6f); h = Line("Başının üstüne bir şey çiz. Islanmasın.", "Draw something above her head.", I, -1, .40f, .054f); var arc = Cv.Circle(c.pos + new Vector2(0, 2.0f), 1.7f, .75f, 20, Mathf.PI * .95f, -Mathf.PI * .9f); Guide.botSpeed = 3.5f; Guide.Path(arc, 4); yield return Until(() => sheltered); h.Out(); Guide.None(); c.mood.sad = 0; c.mood.smile = .3f; c.lookAt = c.pos + new Vector2(.3f, 3); yield return Wait(2); yield return Speak("Hep başkalarına siper oldun.", "You have always done this for others.", I, 2.2f, .40f, .054f); yield return Speak("Bu sefer kendine.", "Once, do it for yourself.", I, 1.8f, .40f, .054f); raining = false; yield return Wait(1); leafL.ink.die = 0; yield return Over(1, t => leafL.Alpha = 1 - t); c.lookAt = null; camFollow = true; hold = 1e9f;
            yield return Cross(4); kidTo = 70; yield return Until(() => c.pos.x > 61); // the door the child draws
            var door = new Layer("door", root, 45); Vector2 d = new Vector2(72, H(4, 72)); door.ink.kind = Kind.Crayon; var fr = Cv.P(d.x - .95f, d.y, d.x - .97f, d.y + 2.6f, d.x - .5f, d.y + 3.25f, d.x + .5f, d.y + 3.25f, d.x + .97f, d.y + 2.6f, d.x + .95f, d.y); door.ink.Fill(fr, Palette.Hex(0x2a2440), Pat.Solid, 1, G.T + 2.5f, 3); door.ink.Stroke(fr, .06f, Palette.Magenta, G.T, 2.2f, 0, 0); door.ink.Stroke(Cv.Circle(d + new Vector2(.6f, 1.4f), .12f, .12f, 12), .05f, Palette.Yellow, G.T + 2.2f, .4f, 0, 0); door.Upload(); kid.hand = d + new Vector2(-.9f, 1.2f); snd.crayonPen = true; float te = G.T + 2.6f; while (G.T < te) { snd.Pen(.6f); yield return null; } snd.crayonPen = false; kid.hand = null; Note(68, 5.6f, "Kapının ardından sesler geliyor.", "There are voices behind the door."); yield return Until(() => c.pos.x > 67.2f); kidTo = 72; yield return Wait(.7f); yield return Over(.6f, t => kid.layer.Alpha = 1 - t); kid.layer.go.SetActive(false); yield return Until(() => c.pos.x > 71.6f); hold = s; rig.Veil(Palette.Hex(0x1a1830), 1, 1.8f, new Vector2(.36f, .4f)); snd.Fx("whoosh", .4f); yield return Wait(2);
        }
    }
    static class ListX { public static List<Vector2> AsEnumerableReversed(this List<Vector2> l) { var r = new List<Vector2>(l); r.Reverse(); return r; } }
}
