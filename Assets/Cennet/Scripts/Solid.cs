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
        public static GameObject New(string name, Mesh m) { var g = new GameObject(name); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>(); return g; }
    }
}
