using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cennet
{
    /// <summary>Curve helpers. Everything in the game is a list of points a pen could have drawn.</summary>
    public static class Cv
    {
        public static List<Vector2> P(params float[] v)
        {
            var l = new List<Vector2>(v.Length / 2);
            for (int i = 0; i + 1 < v.Length; i += 2) l.Add(new Vector2(v[i], v[i + 1]));
            return l;
        }
        public static List<Vector2> Smooth(IList<Vector2> p, int sub = 8, bool closed = false)
        {
            var o = new List<Vector2>(p.Count * sub + 1); int n = p.Count; if (n < 3) { o.AddRange(p); return o; }
            int segs = closed ? n : n - 1;
            for (int i = 0; i < segs; i++)
            {
                Vector2 a = p[closed ? (i - 1 + n) % n : Mathf.Max(0, i - 1)], b = p[i], c = p[(i + 1) % n], d = p[closed ? (i + 2) % n : Mathf.Min(n - 1, i + 2)];
                for (int k = 0; k < sub; k++)
                {
                    float t = k / (float)sub, t2 = t * t, t3 = t2 * t;
                    o.Add(.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (3 * b - a - 3 * c + d) * t3));
                }
            }
            if (!closed) o.Add(p[n - 1]);
            return o;
        }
        public static float Length(IList<Vector2> p) { float l = 0; for (int i = 1; i < p.Count; i++) l += Vector2.Distance(p[i - 1], p[i]); return l; }
        public static List<Vector2> Resample(IList<Vector2> p, int count)
        {
            var o = new List<Vector2>(count); if (p.Count == 0) return o;
            float L = Length(p); if (L < 1e-5f || p.Count < 2) { for (int i = 0; i < count; i++) o.Add(p[0]); return o; }
            float step = L / (count - 1), acc = 0; int s = 1; float seg = Vector2.Distance(p[0], p[1]);
            for (int i = 0; i < count; i++)
            {
                float want = i * step;
                while (s < p.Count - 1 && acc + seg < want) { acc += seg; s++; seg = Vector2.Distance(p[s - 1], p[s]); }
                o.Add(Vector2.Lerp(p[s - 1], p[s], seg > 1e-6f ? (want - acc) / seg : 0));
            }
            return o;
        }
        public static Vector2 At(IList<Vector2> p, float dist, out Vector2 dir)
        {
            dir = Vector2.right; float acc = 0;
            for (int i = 1; i < p.Count; i++)
            {
                float s = Vector2.Distance(p[i - 1], p[i]);
                if (acc + s >= dist || i == p.Count - 1) { if (s > 1e-6f) dir = (p[i] - p[i - 1]) / s; return Vector2.LerpUnclamped(p[i - 1], p[i], s > 1e-6f ? Mathf.Min(1, (dist - acc) / s) : 0); }
                acc += s;
            }
            return p.Count > 0 ? p[0] : Vector2.zero;
        }
        public static Vector2 Rot(Vector2 v, float a) { float s = Mathf.Sin(a), c = Mathf.Cos(a); return new Vector2(c * v.x - s * v.y, s * v.x + c * v.y); }
        public static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        public static List<Vector2> Circle(Vector2 c, float rx, float ry, int n = 40, float a0 = 0, float sweep = 6.2831853f)
        {
            var l = new List<Vector2>(n + 1); for (int i = 0; i <= n; i++) { float a = a0 + sweep * i / n; l.Add(c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry)); }
            return l;
        }
        public static float N(float x, float y = 0) => Mathf.PerlinNoise(x + 100.3f, y + 57.1f) * 2 - 1;
    }

    public enum Pat { Solid = 0, Stripes, Scales, Dots, Checker, Spiral, Waves, Truchet, Eyes, Hatch, Rings, Brick, Feather, Leaves = 99 }
    public enum Kind { Ink = 1, Gold = 2, Crayon = 3, Glow = 4 }

    /// <summary>A growing mesh of strokes and fills. Each vertex knows when the pen reached it.</summary>
    public class InkMesh
    {
        public readonly List<Vector3> P = new List<Vector3>();
        readonly List<Vector4> O = new List<Vector4>(), A = new List<Vector4>(), B = new List<Vector4>(), D = new List<Vector4>();
        readonly List<Color> C = new List<Color>(); readonly List<int> I = new List<int>();
        public int Count => P.Count;
        public float z, boil = 1, die = 1e6f; public Color second = new Color(.08f, .07f, .09f); public Kind kind = Kind.Ink;
        public System.Func<Vector2, Vector2> map;   // optional deformation of every point
        public List<Rec> rec; public struct Rec { public Vector2[] p; public float w; public Color c; public float len; }
        static int seedCounter;
        static readonly List<Vector2> tmp = new List<Vector2>();

        public void Clear() { P.Clear(); O.Clear(); A.Clear(); B.Clear(); C.Clear(); D.Clear(); I.Clear(); }
        public static float Seed() => (++seedCounter * .61803f) % 1f;

        /// <summary>taper0/taper1: fraction of the line over which the pen lands and lifts.</summary>
        public void Stroke(IList<Vector2> pts, float w, Color c, float birth = -99, float dur = 0, float taper0 = .12f, float taper1 = .25f, float pressure = .25f, Pat pat = 0, float seed = -1, IList<float> widths = null)
        {
            IList<Vector2> p = pts;
            if (map != null) { tmp.Clear(); for (int i = 0; i < pts.Count; i++) tmp.Add(map(pts[i])); p = tmp; }
            int n = p.Count; if (n < 2) return; float L = 0; for (int i = 1; i < n; i++) L += Vector2.Distance(p[i - 1], p[i]); if (L < 1e-6f) return;
            if (rec != null) { var cp = new Vector2[n]; for (int i = 0; i < n; i++) cp[i] = p[i]; rec.Add(new Rec { p = cp, w = widths != null ? widths[n / 2] * w : w, c = c, len = L }); }
            if (seed < 0) seed = Seed(); int b0 = P.Count; float s = 0;
            for (int i = 0; i < n; i++)
            {
                if (i > 0) s += Vector2.Distance(p[i - 1], p[i]);
                Vector2 d0 = i > 0 ? p[i] - p[i - 1] : p[1] - p[0], d1 = i < n - 1 ? p[i + 1] - p[i] : d0;
                d0.Normalize(); d1.Normalize(); Vector2 t = d0 + d1; if (t.sqrMagnitude < 1e-4f) t = d1; t.Normalize();
                float mi = 1f / Mathf.Max(.55f, Vector2.Dot(new Vector2(-t.y, t.x), new Vector2(-d1.y, d1.x)));
                Vector2 nn = new Vector2(-t.y, t.x) * mi; float f = s / L, hw = widths != null ? widths[i] * w : w;
                if (taper0 > 0) hw *= Mathf.Sqrt(Mathf.Clamp01(f / taper0 + .02f)); if (taper1 > 0) hw *= Mathf.Sqrt(Mathf.Clamp01((1 - f) / taper1 + .02f));
                if (pressure > 0) hw *= 1 + pressure * Mathf.Sin(f * 7 + seed * 40) * .6f + pressure * .4f * Mathf.Sin(f * 19 + seed * 90);
                float tr = birth + dur * f;
                for (int k = -1; k <= 1; k += 2)
                {
                    P.Add(new Vector3(p[i].x, p[i].y, z)); O.Add(new Vector4(nn.x * k, nn.y * k, k, Mathf.Max(hw, 1e-5f))); C.Add(c);
                    A.Add(new Vector4(s, k, (float)pat, seed)); B.Add(new Vector4(tr, die, boil, (float)kind)); D.Add(new Vector4(second.r, second.g, second.b, hw));
                }
                if (i > 0) { int q = b0 + i * 2; I.Add(q - 2); I.Add(q - 1); I.Add(q); I.Add(q); I.Add(q - 1); I.Add(q + 1); }
            }
        }
        public void Dot(Vector2 c, float r, Color col, float birth = -99)
        {
            if (map != null) c = map(c); int b0 = P.Count; const int n = 14; float seed = Seed();
            for (int i = 0; i <= n; i++) { Vector2 q = i == 0 ? c : c + Cv.Dir(i * 6.28318f / n) * r; V(q, col, 0, seed, birth, q, 1); if (i > 0) { I.Add(b0); I.Add(b0 + i); I.Add(b0 + (i % n) + 1); } }
        }
        void V(Vector2 q, Color c, float pat, float seed, float tr, Vector2 uv, float second_w, float fillKind = 0)
        {
            P.Add(new Vector3(q.x, q.y, z)); O.Add(Vector4.zero); C.Add(c); A.Add(new Vector4(uv.x, uv.y, pat, seed)); B.Add(new Vector4(tr, die, boil, fillKind)); D.Add(new Vector4(second.r, second.g, second.b, second_w));
        }
        /// <summary>A flat or patterned shape. The ink spreads from "from" when speed is set.</summary>
        public void Fill(IList<Vector2> poly, Color c, Pat pat = 0, float uvScale = 1, float birth = -99, float speed = 0, Vector2? from = null, float uvRot = 0, bool wash = false, float mix = 1, Vector2? uvOff = null)
        {
            int n = poly.Count; if (n < 3) return; if ((poly[0] - poly[n - 1]).sqrMagnitude < 1e-8f) n--; if (n < 3) return;
            int b0 = P.Count; float seed = Seed(); var pts = new Vector2[n]; Vector2 cen = Vector2.zero; for (int i = 0; i < n; i++) { pts[i] = poly[i]; cen += pts[i]; }
            cen /= n; Vector2 f0 = from ?? cen; Vector2 off = uvOff ?? Vector2.zero;
            for (int i = 0; i < n; i++) V(map != null ? map(pts[i]) : pts[i], c, (float)pat, seed, birth + (speed > 0 ? Vector2.Distance(pts[i], f0) / speed : 0), Cv.Rot(pts[i] - off, uvRot) * uvScale, mix, wash ? 1 : 0);
            Triangulate(pts, b0);
        }
        /// <summary>A strip between two lines of equal length, with pattern space running along it.</summary>
        public void Band(IList<Vector2> a, IList<Vector2> b, Color c, Pat pat, float uvLen, float uvWid, float birth = -99, float dur = 0, float mix = 1, float u0 = 0)
        {
            int n = Mathf.Min(a.Count, b.Count), b0 = P.Count; float s = u0, seed = Seed();
            for (int i = 0; i < n; i++)
            {
                if (i > 0) s += (Vector2.Distance(a[i], a[i - 1]) + Vector2.Distance(b[i], b[i - 1])) * .5f; float tr = birth + dur * i / Mathf.Max(1, n - 1);
                V(map != null ? map(a[i]) : a[i], c, (float)pat, seed, tr, new Vector2(s * uvLen, 0), mix); V(map != null ? map(b[i]) : b[i], c, (float)pat, seed, tr, new Vector2(s * uvLen, uvWid), mix);
                if (i > 0) { int q = b0 + i * 2; I.Add(q - 2); I.Add(q - 1); I.Add(q); I.Add(q); I.Add(q - 1); I.Add(q + 1); }
            }
        }
        /// <summary>One row of cloth: u runs across, v is given, so the print never swims.</summary>
        public void Cloth(IList<Vector2> a, IList<Vector2> b, Color c, Pat pat, float du, float v0, float v1)
        {
            int n = a.Count, b0 = P.Count; for (int i = 0; i < n; i++) { V(a[i], c, (float)pat, .5f, -99, new Vector2(i * du + 3, v0 + 5) * 1.25f, 1); V(b[i], c, (float)pat, .5f, -99, new Vector2(i * du + 3, v1 + 5) * 1.25f, 1); if (i > 0) { int q = b0 + i * 2; I.Add(q - 2); I.Add(q - 1); I.Add(q); I.Add(q); I.Add(q - 1); I.Add(q + 1); } }
        }
        /// <summary>A soft round light.</summary>
        public void Glow(Vector2 c, float r, Color col)
        {
            int b0 = P.Count; for (int i = 0; i < 4; i++) { Vector2 q = new Vector2(i % 2 * 2 - 1, i / 2 * 2 - 1); V(c + q * r, col, 0, 0, -99, q, 0, 5); } I.Add(b0); I.Add(b0 + 1); I.Add(b0 + 2); I.Add(b0 + 2); I.Add(b0 + 1); I.Add(b0 + 3);
        }
        static float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        readonly List<int> ear = new List<int>();
        void Triangulate(Vector2[] p, int b0)
        {
            int n = p.Length; ear.Clear(); float area = 0; for (int i = 0; i < n; i++) { var a = p[i]; var b = p[(i + 1) % n]; area += a.x * b.y - b.x * a.y; }
            for (int i = 0; i < n; i++) ear.Add(area > 0 ? i : n - 1 - i);
            int guard = n * 3, k = 0;
            while (ear.Count > 3 && guard-- > 0)
            {
                bool cut = false;
                for (int t = 0; t < ear.Count; t++)
                {
                    int m = ear.Count, i = (k + t) % m, i0 = ear[(i + m - 1) % m], i1 = ear[i], i2 = ear[(i + 1) % m]; if (Cross(p[i0], p[i1], p[i2]) <= 1e-9f) continue;
                    bool ok = true; for (int j = 0; j < m; j++) { int q = ear[j]; if (q == i0 || q == i1 || q == i2) continue; if (Cross(p[i0], p[i1], p[q]) >= 0 && Cross(p[i1], p[i2], p[q]) >= 0 && Cross(p[i2], p[i0], p[q]) >= 0) { ok = false; break; } }
                    if (!ok) continue; I.Add(b0 + i0); I.Add(b0 + i1); I.Add(b0 + i2); ear.RemoveAt(i); k = i; cut = true; break;
                }
                if (!cut) { ear.RemoveAt(k % ear.Count); }
            }
            if (ear.Count == 3) { I.Add(b0 + ear[0]); I.Add(b0 + ear[1]); I.Add(b0 + ear[2]); }
        }
        public void Upload(Mesh m)
        {
            m.Clear(); if (P.Count == 0) return; m.indexFormat = P.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.SetVertices(P); m.SetTangents(O); m.SetColors(C); m.SetUVs(0, A); m.SetUVs(1, B); m.SetUVs(2, D); m.SetTriangles(I, 0, false); m.bounds = new Bounds(Vector3.zero, Vector3.one * 4000);
        }
    }

    /// <summary>One drawable sheet of ink in the scene.</summary>
    public class Layer
    {
        public readonly GameObject go; public readonly Transform t; public readonly InkMesh ink = new InkMesh(); public readonly Material mat; public readonly MeshRenderer mr; readonly Mesh mesh;
        public float? clock; public bool dead;
        public static readonly List<Layer> all = new List<Layer>();
        static readonly int idClock = Shader.PropertyToID("_Clock"), idAlpha = Shader.PropertyToID("_Alpha");
        public Layer(string name, Transform parent, int order, float z = 0)
        {
            go = new GameObject(name); t = go.transform; t.SetParent(parent, false); t.localPosition = new Vector3(0, 0, z);
            mesh = new Mesh { name = name }; mesh.MarkDynamic(); go.AddComponent<MeshFilter>().sharedMesh = mesh; mr = go.AddComponent<MeshRenderer>();
            mat = new Material(Res.Ink); mr.sharedMaterial = mat; mr.sortingOrder = order; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false; all.Add(this);
        }
        public void Upload() { ink.Upload(mesh); }
        public float Alpha { set => mat.SetFloat(idAlpha, value); get => mat.GetFloat(idAlpha); }
        public int Order { set => mr.sortingOrder = value; }
        public static void Tick(float T)
        {
            for (int i = all.Count - 1; i >= 0; i--) { var l = all[i]; if (l.go == null) { Object.Destroy(l.mesh); Object.Destroy(l.mat); all.RemoveAt(i); continue; } l.mat.SetFloat(idClock, l.clock ?? T); }
        }
    }

    public static class Res
    {
        static Shader S(string n) { var s = Shader.Find(n); if (s == null) Debug.LogError("Missing shader " + n); return s; }
        static Shader ink, paper, veil, land; public static Shader Ink => ink ? ink : ink = S("Cennet/Ink"); public static Shader Paper => paper ? paper : paper = S("Cennet/Paper"); public static Shader Veil => veil ? veil : veil = S("Cennet/Veil"); public static Shader Land => land ? land : land = S("Cennet/Land");
        public static Mesh quad; public static Mesh Quad { get { if (quad) return quad; quad = new Mesh { vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, triangles = new[] { 0, 2, 1, 2, 3, 1 } }; return quad; } }
        public static Material QuadObj(string name, Shader s, Transform parent, int order, out GameObject go)
        {
            go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = Quad; var r = go.AddComponent<MeshRenderer>(); var m = new Material(s); r.sharedMaterial = m; r.sortingOrder = order; r.shadowCastingMode = ShadowCastingMode.Off; return m;
        }
    }
}
