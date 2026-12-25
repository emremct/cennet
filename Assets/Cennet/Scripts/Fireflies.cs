using System.Collections.Generic;
using UnityEngine;

namespace Cennet
{
    /// <summary>Points and shafts of light in the courtyard. They show her where to go.</summary>
    public class Fireflies
    {
        readonly Mesh m = new Mesh { name = "fireflies" }; readonly GameObject go; readonly List<Vector3> P = new List<Vector3>(); readonly List<Color> C = new List<Color>(); readonly List<Vector2> U = new List<Vector2>(), K = new List<Vector2>(); readonly List<int> I = new List<int>(); Vector3 rx, ry, eye;
        public Fireflies(Transform root) { go = new GameObject("Fireflies"); go.transform.SetParent(root, false); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = new Material(Shader.Find("Cennet/RealGlow")); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; m.MarkDynamic(); }
        public void Begin(Transform cam) { P.Clear(); C.Clear(); U.Clear(); K.Clear(); I.Clear(); rx = cam.right; ry = cam.up; eye = cam.position; }
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, float k) { int n = P.Count; P.Add(a); P.Add(b); P.Add(c); P.Add(d); for (int i = 0; i < 4; i++) { C.Add(col); K.Add(new Vector2(k, 0)); } U.Add(new Vector2(0, 0)); U.Add(new Vector2(1, 0)); U.Add(new Vector2(0, 1)); U.Add(new Vector2(1, 1)); I.Add(n); I.Add(n + 2); I.Add(n + 1); I.Add(n + 2); I.Add(n + 3); I.Add(n + 1); }
        public void Spark(Vector3 p, float r, Color c) { Vector3 x = rx * r, y = ry * r; Quad(p - x - y, p + x - y, p - x + y, p + x + y, c, 0); }
        public void Shaft(Vector3 foot, float h, float w, Color c) { Vector3 s = Vector3.Cross(Vector3.up, foot - eye); s.y = 0; s = s.normalized * w; Quad(foot - s, foot + s, foot - s + Vector3.up * h, foot + s + Vector3.up * h, c, 1); }
        public void End() { m.Clear(); m.SetVertices(P); m.SetColors(C); m.SetUVs(0, U); m.SetUVs(1, K); m.SetTriangles(I, 0); m.bounds = new Bounds(Vector3.zero, Vector3.one * 60); }
        static Vector3 Wob(float s) => new Vector3(Mathf.Sin(G.T * 1.1f + s * 7), Mathf.Sin(G.T * 1.4f + s * 11), Mathf.Cos(G.T * .9f + s * 5));
        /// <summary>A page that calls: a shaft of light under and over it, and sparks that circle it.</summary>
        public void Call(Vector2 at, float a, float near)
        {
            Vector3 f = new Vector3(at.x, .05f, at.y); float pu = .8f + .2f * Mathf.Sin(G.T * 2.2f + at.x); Shaft(f, 4.6f, .55f, new Color(1, .62f, .24f, .42f * a * pu)); Shaft(f, 4.2f, .17f, new Color(1, .80f, .46f, .38f * a * pu)); Spark(f + Vector3.up * .03f, .7f, new Color(1, .6f, .22f, .28f * a * pu));
            for (int i = 0; i < 12; i++) { float s = i / 12f, h = (s + G.T * .05f) % 1, an = s * 19 + G.T * .5f; Vector3 p = f + new Vector3(Mathf.Cos(an) * .48f, .15f + 2.8f * h, Mathf.Sin(an) * .48f) + Wob(s) * .06f; Spark(p, .045f + .02f * Mathf.Sin(G.T * 5 + i * 2), new Color(1, .74f, .36f, 1.5f * a * Mathf.Sin(h * Mathf.PI))); }
        }
        /// <summary>Sparks that run ahead of her along the water, towards the goal.</summary>
        public void Lead(Vector3 her, Vector2 to, float a)
        {
            Vector3 b = new Vector3(to.x, 0, to.y), d = b - her; d.y = 0; float L = d.magnitude; if (L < 1.1f || a <= 0) return; d /= L; Vector3 n = new Vector3(-d.z, 0, d.x); float len = Mathf.Min(L, 5.5f); int N = Mathf.CeilToInt(len / .34f); for (int i = 0; i < N; i++) { float q = (i + G.T * 1.7f % 1) / N, s = .55f + q * (len - .55f); Vector3 p = her + d * s + n * .13f * Mathf.Sin(s * 2.4f + G.T * 1.3f); p.y = .13f + .06f * Mathf.Sin(s * 3 - G.T * 3); float fa = Mathf.Sin(Mathf.Clamp01(q) * Mathf.PI); Spark(p, .055f, new Color(1, .72f, .34f, 1.7f * a * fa)); Spark(new Vector3(p.x, .05f, p.z), .17f, new Color(1, .6f, .22f, .22f * a * fa)); }
        }
    }

    /// <summary>What the courtyard shows on the glass: how many pages are found, and which way the next one is.</summary>
    public class YardSigns
    {
        readonly Layer row, arrow; readonly Transform t; const float D = 1.1f; int drawn = -1; float a, aa;
        public YardSigns() { t = new GameObject("Yard signs").transform; t.SetParent(G.rig.t, false); t.localPosition = new Vector3(0, 0, D); row = new Layer("found", t, 890); arrow = new Layer("arrow", t, 891); row.go.layer = arrow.go.layer = 5; row.ink.boil = .3f; var m = arrow.ink; m.boil = .3f; m.kind = Kind.Glow; m.Glow(Vector2.zero, 2.1f, new Color(1, .65f, .25f, .75f)); m.kind = Kind.Ink; foreach (var (w, c) in new[] { (.40f, new Color(.08f, .04f, .05f, .8f)), (.22f, new Color(1, .84f, .50f, 1)) }) m.Stroke(Cv.P(-.30f, .55f, .32f, 0, -.30f, -.55f), w, c, -99, 0, 0, 0, 0); arrow.Upload(); arrow.go.SetActive(false); }
        public void Close() { if (t) Object.Destroy(t.gameObject); }
        void Row(int found) { drawn = found; var m = row.ink; m.Clear(); m.boil = .3f; for (int i = 0; i < 5; i++) { float x = (i - 2) * 1.5f; var p = Cv.P(x - .45f, -.62f, x + .45f, -.62f, x + .45f, .62f, x - .45f, .62f); if (i < found) { m.kind = Kind.Glow; m.Glow(new Vector2(x, 0), 1.3f, new Color(1, .7f, .3f, .5f)); m.kind = Kind.Ink; m.Fill(p, new Color(1, .84f, .52f, 1)); } else m.Fill(p, new Color(.05f, .03f, .06f, .45f)); p.Add(p[0]); m.Stroke(p, .20f, new Color(.05f, .03f, .06f, .7f), -99, 0, 0, 0, 0); m.Stroke(p, .10f, new Color(1, .88f, .66f, 1), -99, 0, 0, 0, 0); } row.Upload(); }
        /// <summary>The arrow appears only while the goal is out of the picture.</summary>
        public void Tick(int found, Vector3? goal, bool show)
        {
            if (drawn != found) Row(found); var cam = G.rig.cam; float hh = D * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad), hw = hh * cam.aspect; a = Mathf.MoveTowards(a, show ? 1 : 0, G.dt); row.Alpha = a * .85f; row.go.SetActive(a > 0); row.t.localPosition = new Vector3(0, hh * .88f, 0); row.t.localScale = Vector3.one * hh * .042f;
            bool want = false; Vector2 d = Vector2.right; if (goal.HasValue && show) { Vector3 v = cam.transform.InverseTransformPoint(goal.Value); float tx = v.x / Mathf.Max(.01f, Mathf.Abs(v.z)) / (hw / D); want = v.z < .2f || Mathf.Abs(tx) > .92f; d = new Vector2(v.x >= 0 ? 1 : -1, 0); }
            aa = Mathf.MoveTowards(aa, want ? 1 : 0, G.dt * 3); arrow.go.SetActive(aa > 0); if (aa <= 0) return; arrow.Alpha = aa * (.75f + .25f * Mathf.Sin(G.T * 4)); arrow.t.localPosition = new Vector3(d.x * (hw - hh * .16f + hh * .02f * Mathf.Sin(G.T * 4)), -hh * .05f, 0); arrow.t.localScale = new Vector3(d.x, 1, 1) * hh * .085f;
        }
    }
}
