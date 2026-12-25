using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Cennet
{
    /// <summary>A contact sheet of the drawings, for checking them by eye.</summary>
    public static class Gallery
    {
        public static IEnumerator Run(Game g)
        {
            g.chapterName = "gallery"; var root = new GameObject("gallery").transform; var pm = Res.QuadObj("paper", Res.Paper, root, -1000, out var pg); pg.transform.localScale = new Vector3(400, 60, 1); pm.SetVector("_Lamp", new Vector4(0, 2, 30, 40)); pm.SetColor("_LampC", new Color(1, .97f, .9f));
            var looks = new[] { Look.InkLook, Look.Dark, Look.Copper, Look.Pinkish, Look.Gold, Look.Child };
            var moods = new Mood[6]; for (int i = 0; i < 6; i++) moods[i] = Mood.Calm; moods[1].yaw = .45f; moods[2].smile = .9f; moods[2].yaw = -.3f; moods[3].smile = .7f; moods[3].open = .5f; moods[3].flow = new Vector2(1.2f, .3f); moods[4].blink = 1; moods[5].yaw = .3f; moods[5].smile = .6f;
            var ls = new Layer[6]; for (int i = 0; i < 6; i++) { ls[i] = new Layer("head" + i, root, i * 10); ls[i].t.localPosition = new Vector3(i * 9, 0, 0); }
            var pat = new Layer("pat", root, 0); for (int i = 1; i <= 12; i++) { float x = 60 + (i - 1) % 4 * 2.4f, y = 2.4f - (i - 1) / 4 * 2.4f; pat.ink.second = Palette.InkC; var c = Cv.Circle(new Vector2(x, y), 1.1f, 1.1f, 40); pat.ink.Fill(c, Palette.Bloom.H(i), (Pat)i, 2.2f); pat.ink.Stroke(c, .03f, Palette.InkC, -99, 0, 0, 0); } pat.Upload();
            var gd = new Layer("garden", root, 0); var path = Cv.Smooth(Cv.P(76, -1.5f, 79, -.5f, 82, -1.5f, 86, .5f, 90, -.8f), 20); gd.ink.Garden_(path, Palette.Bloom, 3); gd.Upload();
            var figs = new List<Figure>(); Act[] acts = { Act.Stand, Act.Walk, Act.Draw, Act.Fly, Act.Curl, Act.Stand, Act.Walk }; for (int i = 0; i < 7; i++) { var f = new Figure("fig" + i, root, i * 10 + 200, i >= 5 ? Look.Child : i == 0 ? Look.InkLook : i == 1 ? Look.Copper : i == 2 ? Look.Dark : i == 3 ? Look.Pinkish : Look.InkLook, i >= 5); f.act = acts[i]; f.pos = new Vector2(100 + i * 2.6f, -2); f.scale *= 2.2f; f.detail = .6f; figs.Add(f); }
            G.rig.sway = 0; Vector2[] stops = { new Vector2(0, 0), new Vector2(9, 0), new Vector2(18, 0), new Vector2(27, 0), new Vector2(36, 0), new Vector2(45, 0), new Vector2(63.5f, 0), new Vector2(83, 0), new Vector2(105, 0), new Vector2(111, 0) };
            for (int s = 0; s < stops.Length; s++)
            {
                G.rig.Flat(stops[s], s < 6 ? 5.0f : s < 8 ? 8.5f : 5.0f, true); if (s == 4) { pm.SetColor("_A", new Color(.02f, .015f, .02f)); pm.SetColor("_B", Color.black); } if (s >= 5) { pm.SetColor("_A", new Color(.90f, .85f, .74f)); pm.SetVector("_Lamp", new Vector4(stops[s].x, 2, 9, 14)); }
                for (float t = 0; t < 1.2f; t += G.dt) { for (int i = 0; i < 6; i++) { var m = ls[i].ink; m.Clear(); Head.Setup(Vector2.zero, 1.15f, moods[i]); Head.Back(m, looks[i], 1, G.T); Head.Face(m, looks[i], 1, G.T); Head.Front(m, looks[i], 1, G.T); ls[i].Upload(); } if (s >= 8) foreach (var f in figs) { if (f.act == Act.Walk) f.pos.x += G.dt * 1.1f; f.Tick(); } yield return null; }
                g.bot?.Shot("gallery_" + s);
            }
            g.bot?.Quit("done");
        }
        /// <summary>Fixed views of the 3D world, for checking it by eye.</summary>
        public static IEnumerator RealTest(Game g)
        {
            g.chapterName = "real"; G.rig.sway = 0; G.rig.Veil(Color.black, 0, 0); var R = Real.I; var h = R.her; string only = Bot.Arg("-only", ""); System.Func<string, bool> Do = n => only == "" || only.Contains(n);
            IEnumerator Shot(string n, Vector3 p, Vector3 at, float fov, float focus = 0, int frames = 40) { if (!Do(n)) yield break; for (int i = 0; i < frames; i++) { G.rig.t.position = p; G.rig.t.rotation = Quaternion.LookRotation(at - p); G.rig.cam.fieldOfView = fov; G.rig.Focus(focus); R.Tick(); yield return null; } g.bot?.Shot("real_" + n); }
            R.Show(true); h.AtDesk(); h.penAt = Real.Page(.03f, .02f); yield return Shot("a_behind", new Vector3(-1.75f, 1.62f, 5.55f), new Vector3(-1.05f, .95f, 3.6f), 42); yield return Shot("b_side", new Vector3(-.35f, 1.25f, 3.45f), new Vector3(-1.14f, 1.12f, 4.5f), 34); Vector3 e = h.Eyes; h.lookAt = null; yield return Shot("c_face", new Vector3(-.98f, 1.08f, 3.72f), new Vector3(-1.13f, 1.17f, 4.45f), 26); yield return Shot("k_back", new Vector3(-1.75f, 1.45f, 5.25f), new Vector3(-1.12f, 1.02f, 4.55f), 34); yield return Shot("l_pen", new Vector3(-1.42f, .98f, 3.72f), Real.Page(.05f, -.02f) + Vector3.up * .04f, 26); yield return Shot("m_chest", new Vector3(-.95f, 1.12f, 3.75f), new Vector3(-1.13f, .98f, 4.5f), 26); yield return Shot("d_hand", new Vector3(-.95f, 1.12f, 3.62f), Real.Page(.03f, 0), 30);
            h.headDown = 0; h.headUp = .4f; h.lean = .3f; h.smile = .5f; h.lookAt = new Vector3(-1.05f, 1.25f, 3.5f); yield return Shot("e_look", new Vector3(-1.02f, 1.22f, 3.65f), new Vector3(-1.14f, 1.22f, 4.5f), 24); R.Day(1); h.Hair(2); yield return Shot("f_day", new Vector3(-.90f, 1.22f, 3.55f), new Vector3(-1.14f, 1.17f, 4.5f), 30); yield return Shot("g_daywide", new Vector3(-2.6f, 1.6f, 2.2f), new Vector3(-1.1f, 1.0f, 4.6f), 48);
            h.Hair(1); h.lean = 1; R.Show(false); R.Show(true, true); h.pose = Her.Pose.Walk; h.speed = 1; h.Place(new Vector3(-.6f, 0, -10), 0); h.lookAt = null; yield return Shot("h_yard", new Vector3(-.9f, 1.65f, -13.4f), new Vector3(-.7f, 1.35f, -5), 46); yield return Shot("i_full", new Vector3(1.4f, 1.2f, -7.6f), new Vector3(-.6f, .95f, -10), 40); yield return Shot("j_walls", new Vector3(3.5f, 1.7f, -13.5f), new Vector3(-3.5f, 2.4f, -5), 55);
            g.bot?.Quit("done");
        }
        /// <summary>Sixteen finished drawings, for the walls and the lines in the courtyard.</summary>
        public static IEnumerator Pages(Game g)
        {
            g.chapterName = "pages"; G.rig.sway = 0; G.rig.vig.intensity.value = 0; G.rig.grain.intensity.value = 0; var bl = Palette.Bloom; Color I = Palette.InkC, Cr = Palette.Cream; Color[] bg = { Cr, Palette.Hex(0xf6e6c8), Palette.Hex(0x2a2748), Cr, Palette.Hex(0x14101a), Palette.Hex(0xf0d8c0), Cr, Palette.Hex(0x1c4a50), Cr, Palette.Hex(0xf3c86a), Palette.Hex(0x3a1830), Cr, Palette.Hex(0xf6e6c8), Cr, Palette.Hex(0x141226), Cr };
            G.rig.Flat(Vector2.zero, 9.6f, true); for (int w = 0; w < 150; w++) yield return null; for (int i = 0; i < 16; i++)
            {
                var root = new GameObject("p" + i).transform; root.position = new Vector3(i * 40, 0, 0); var a = new Layer("a", root, 1); var b = new Layer("b", root, 2); var m = a.ink; var n = b.ink; bool dark = i == 2 || i == 4 || i == 7 || i == 10 || i == 14; var pal = dark ? Palette.Labyrinth : i % 3 == 0 ? Palette.MonoGold : bl; if (dark) { m.kind = n.kind = Kind.Gold; } Color L = dark ? Palette.GoldC : I; m.second = n.second = L; m.Fill(Cv.P(-6, -8, 6, -8, 6, 8, -6, 8), bg[i]); var fr = Cv.P(-3.15f, -4.65f, 3.15f, -4.65f, 3.15f, 4.65f, -3.15f, 4.65f, -3.15f, -4.65f); m.Stroke(fr, .03f, L, -99, 0, 0, 0); var fr2 = Cv.P(-3f, -4.5f, 3f, -4.5f, 3f, 4.5f, -3f, 4.5f, -3f, -4.5f); m.Stroke(fr2, .012f, L, -99, 0, 0, 0); System.Func<Vector2, bool> inside = p => Mathf.Abs(p.x) < 2.5f && Mathf.Abs(p.y) < 4; var occ = new List<Vector3>();
                if (i % 4 == 0) { Look k = i == 0 ? Look.InkLook : i == 4 ? Look.Gold : i == 8 ? Look.Copper : Look.Pinkish; k.pattern = 1; k.hairLen = 1.9f; var md = Mood.Calm; md.blink = i == 12 ? 0 : 1; md.yaw = i == 8 ? .4f : 0; occ.Add(new Vector3(0, .2f, 1.9f)); Motif.Garden(m, Cv.Smooth(Cv.P(-2.8f, -4, -2.2f, 0, -2.4f, 3.6f, 0, 4, 2.4f, 3.6f, 2.2f, 0, 2.8f, -4), 10), pal, 3 + i, -50, 5, 1.1f, occ, 1.6f, false, inside); Head.Bust(n, k, new Vector2(0, .5f), 1.12f, md, 1, 0); }
                else if (i % 4 == 1) { Motif.Mandala(m, new Vector2(0, .3f), 2.5f, pal, i * 3, -50, 9 + i % 5); for (int c = 0; c < 4; c++) Motif.Curl(m, new Vector2(c % 2 == 0 ? -2.6f : 2.6f, c < 2 ? -4.1f : 4.1f), c < 2 ? Mathf.PI / 2 : -Mathf.PI / 2, 1.7f, L, -50, c == 0 || c == 3 ? -1 : 1, true, pal.H(c)); }
                else if (i == 6) { Motif.Moon(m, new Vector2(.1f, 1.0f), 1.9f, L, Palette.GoldC, -50); for (int c = 0; c < 22; c++) Motif.Star(m, new Vector2(2.6f * Mathf.Sin(c * 2.4f), 4.1f * Mathf.Sin(c * 1.7f + 1)), .16f + .1f * Mathf.Abs(Mathf.Sin(c * 3.1f)), pal.H(c), -50); for (int c = 0; c < 5; c++) Motif.Fern(n, new Vector2(-2.2f + c * 1.1f, -4.3f), 1.57f + .25f * Mathf.Sin(c * 2), 2.2f + .5f * Mathf.Sin(c * 1.3f), pal.H(c + 1), -50, c % 2 * 2 - 1); }
                else if (i == 14) { for (int r = 1; r < 9; r++) { float a0 = r * 1.9f; m.Stroke(Cv.Circle(new Vector2(0, .2f), r * .31f, r * .31f, 60, a0 + .35f, 5.6f), .05f, r % 2 == 0 ? L : Palette.Hex(0xf0dfb0), -99, 0, 0, 0); } Motif.Star(n, new Vector2(0, .2f), .22f, Palette.Hex(0xfff0c0), -50); for (int c = 0; c < 5; c++) Motif.Curl(n, new Vector2(-2.4f + c * 1.2f, -4.2f), 1.57f, 1.1f, L, -50, c % 2 * 2 - 1, true, Palette.Hex(0xf0dfb0)); }
                else if (i % 4 == 2) { for (int r = 0; r < 5; r++) for (int c = 0; c < 3; c++) { Vector2 p = new Vector2(-1.9f + c * 1.9f, -3.5f + r * 1.75f); if (r == 2 && c == 1) continue; Motif.Eye(m, p, (r + c) % 2 * .5f - .25f, .72f, L, dark ? Palette.Hex(0xf0dfb0) : Palette.White, pal.H(r + c * 2), -50, true, .35f + .6f * Mathf.Abs(Mathf.Sin(r * 2 + c))); } Motif.Moon(n, Vector2.zero, .8f, L, Palette.GoldC, -50); }
                else { var pa = Cv.Smooth(Cv.P(-2.4f, -4.2f, -1.2f, -2.4f, 1.6f, -1.4f, 1.2f, .6f, -1.5f, 1.4f, -1.0f, 3.2f, 1.8f, 4.1f), 14); m.Stroke(pa, .07f, L, -99, 0, .02f, .1f); Motif.Garden(n, pa, pal, 40 + i, -50, 5, 1.7f, occ, 1.7f, false, inside); }
                a.Upload(); b.Upload(); G.rig.Flat(new Vector2(i * 40, 0), 9.6f, true); yield return null; yield return null; yield return null; g.bot?.Shot("page_" + i.ToString("00"));
            }
            g.bot?.Quit("done");
        }
        static void Garden_(this InkMesh m, List<Vector2> p, Palette pal, int seed) { m.Stroke(p, .05f, pal.line); Motif.Garden(m, p, pal, seed, -50, 5, 1.7f, new List<Vector3>()); }
    }
}
