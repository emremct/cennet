using System.Collections.Generic;
using UnityEngine;

namespace Cennet
{
    /// <summary>A ball and a rod, one unit wide (the rod is two units long, along y).</summary>
    public static class Solid
    {
        static Mesh ball, rod; public static Mesh Ball => ball ? ball : ball = Make(true); public static Mesh Rod => rod ? rod : rod = Make(false);
        static Mesh Make(bool round)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var ix = new List<int>(); const int A = 24; int R = round ? 16 : 3; for (int i = 0; i <= R; i++) for (int k = 0; k <= A; k++) { float a = k * 6.2831853f / A; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); if (round) { float e = Mathf.PI * i / R; Vector3 q = d * Mathf.Sin(e) + Vector3.up * Mathf.Cos(e); v.Add(q * .5f); n.Add(q); } else { float y = i < 2 ? 1 : -1; bool cap = i == 0 || i == 3; v.Add(d * (cap ? 0 : .5f) + Vector3.up * y); n.Add(cap ? Vector3.up * y : d); } if (i < R && k < A) { int b = i * (A + 1) + k; ix.Add(b); ix.Add(b + 1); ix.Add(b + A + 1); ix.Add(b + 1); ix.Add(b + A + 2); ix.Add(b + A + 1); } }
            var m = new Mesh { name = round ? "ball" : "rod" }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, new Vector2[v.Count]); m.SetTriangles(ix, 0); m.RecalculateBounds(); return m;
        }
        /// <summary>A turned body: pairs of height and radius, along y.</summary>
        public static Mesh Lathe(params float[] p)
        {
            const int A = 28; int R = p.Length / 2; var v = new List<Vector3>(); var n = new List<Vector3>(); var ix = new List<int>(); for (int i = 0; i < R; i++) { int a = Mathf.Max(0, i - 1), b = Mathf.Min(R - 1, i + 1); float dy = p[b * 2] - p[a * 2], dr = p[b * 2 + 1] - p[a * 2 + 1]; for (int k = 0; k <= A; k++) { float q = k * 6.2831853f / A; Vector3 d = new Vector3(Mathf.Cos(q), 0, Mathf.Sin(q)); v.Add(d * p[i * 2 + 1] + Vector3.up * p[i * 2]); n.Add((d * dy - Vector3.up * dr).normalized); if (i < R - 1 && k < A) { int c = i * (A + 1) + k; ix.Add(c); ix.Add(c + A + 1); ix.Add(c + 1); ix.Add(c + 1); ix.Add(c + A + 1); ix.Add(c + A + 2); } } }
            var m = new Mesh { name = "turned" }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, new Vector2[v.Count]); m.SetTriangles(ix, 0); m.RecalculateBounds(); return m;
        }
        public static GameObject New(string name, Mesh m) { var g = new GameObject(name); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>(); return g; }
    }
}
