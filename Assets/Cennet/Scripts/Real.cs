using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Cennet
{
    /// <summary>The real world: her room and the courtyard, kept in memory between visits. Units are metres. The door is at x -1.2, the desk at z 4, the courtyard runs to z -15.</summary>
    public class Real
    {
        static Real it; public static Real I => it ?? (it = new Real());
        public static void Hide() { if (it != null && it.go.activeSelf) { G.rig.Focus(0); it.Show(false); } }
        public static void LateAll() { if (it != null && it.go.activeSelf) it.Late(); }
        public readonly GameObject go; readonly Dictionary<string, Material> mats = new Dictionary<string, Material>(); public readonly Her her; readonly Light sun; readonly Camera mirror; RenderTexture mirrorTex; Material water; public Material hung, page; readonly Vector4[] rip = new Vector4[10]; int ri; public float glow = 1, all; GameObject waterGo; public bool yard; public readonly MeshRenderer sheet; public readonly Material sheetM; readonly GameObject bulbs;
        public static Texture2D Tex(string n) { var t = Resources.Load<Texture2D>("Real/Tex/" + n); if (!t) Debug.LogError("Missing texture " + n); return t; }
        public static readonly int B = Shader.PropertyToID("_Base");
        static string Str(BinaryReader r) { int n = r.ReadInt32(); return System.Text.Encoding.UTF8.GetString(r.ReadBytes(n)); }
        public static T[] Arr<T>(BinaryReader r, int n, int size) where T : struct { var b = r.ReadBytes(n * size); var a = new T[n]; var h = System.Runtime.InteropServices.GCHandle.Alloc(a, System.Runtime.InteropServices.GCHandleType.Pinned); System.Runtime.InteropServices.Marshal.Copy(b, 0, h.AddrOfPinnedObject(), b.Length); h.Free(); return a; }
        Real()
        {
            go = new GameObject("Real world"); go.transform.SetParent(G.game.transform, false); Load(); her = new Her(go.transform);
            var lg = new GameObject("Light"); lg.transform.SetParent(go.transform, false); sun = lg.AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = 1; sun.shadowBias = .4f; sun.shadowNormalBias = .3f; sun.intensity = 1;
            var sk = Solid.New("Sky", Solid.Ball); sk.transform.SetParent(go.transform, false); sk.transform.localScale = Vector3.one * 400; var sr = sk.GetComponent<MeshRenderer>(); sr.sharedMaterial = new Material(Shader.Find("Cennet/RealSky")); sr.shadowCastingMode = ShadowCastingMode.Off;
            var mg = new GameObject("Mirror"); mg.transform.SetParent(go.transform, false); mirror = mg.AddComponent<Camera>(); mirror.enabled = false; mirror.allowMSAA = false; mirror.allowHDR = true; mirror.depth = -5; mirror.clearFlags = CameraClearFlags.SolidColor; mirror.backgroundColor = Color.black; var d = mirror.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; d.renderShadows = false; mirror.cullingMask = ~(1 << 4);
            // the sheet she is working on, a hair above the baked one
            sheetM = Res.QuadObj("Sheet", Shader.Find("Cennet/RealBody"), go.transform, 0, out var sg); sheet = sg.GetComponent<MeshRenderer>(); sg.transform.SetPositionAndRotation(Page(0, 0) + Vector3.up * .0016f, PageRot); sg.transform.localScale = new Vector3(.30f, .425f, 1); sheetM.SetTexture(B, Texture2D.whiteTexture); sheetM.SetVector("_Tint", new Vector4(.80f, .75f, .66f, 1)); sheetM.SetVector("_P", new Vector4(.8f, 0, 0, .4f)); sg.SetActive(true);
            go.SetActive(false);
        }
        /// <summary>A place on the sheet: x to her right, y away from her, in metres from the middle.</summary>
        public static Vector3 Page(float x, float y) => PageC + PageRot * new Vector3(x, y, 0); public static readonly Vector3 PageC = new Vector3(-1.12f, .7445f, 3.98f); public static readonly Quaternion PageRot = Quaternion.LookRotation(Vector3.down, new Vector3(-.06f, 0, -1));
        void Load()
        {
            var ta = Resources.Load<TextAsset>("Real/world"); using (var r = new BinaryReader(new MemoryStream(ta.bytes)))
            {
                r.ReadInt32(); int n = r.ReadInt32(); for (int i = 0; i < n; i++)
                {
                    string zone = Str(r), mat = Str(r); bool skip = zone == "desk" && (mat == "gold" || mat == "garnet" || mat == "jade" || mat == "ink"); /* she is wearing them */ var f = Arr<float>(r, 5, 4); int nv = r.ReadInt32(), ni = r.ReadInt32(); var m = new Mesh { name = zone + " " + mat, indexFormat = nv > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.vertices = Arr<Vector3>(r, nv, 12); m.normals = Arr<Vector3>(r, nv, 12); m.uv = Arr<Vector2>(r, nv, 8); m.uv2 = Arr<Vector2>(r, nv, 8); m.colors32 = Arr<Color32>(r, nv, 4); m.SetIndices(Arr<int>(r, ni, 4), MeshTopology.Triangles, 0); m.RecalculateBounds(); if (zone == "hung" || zone == "leaf") m.bounds = new Bounds(m.bounds.center, m.bounds.size + Vector3.one); m.UploadMeshData(true); if (skip) continue;
                    var g = new GameObject(m.name); g.transform.SetParent(go.transform, false); g.AddComponent<MeshFilter>().sharedMesh = m; var mr = g.AddComponent<MeshRenderer>(); mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = true; mr.sharedMaterial = Mat(zone, mat, f); if (zone == "water") { waterGo = g; g.layer = 4; }
                }
            }
            Resources.UnloadAsset(ta);
        }
        static readonly Dictionary<string, (string, float, float, float)> Tiled = new Dictionary<string, (string, float, float, float)> { { "stone", ("old_stone_wall", .42f, 1.2f, 1) }, { "plaster", ("white_plaster_02", .40f, .8f, 1) }, { "floor", ("large_floor_tiles_02", .36f, 1, .7f) }, { "planks", ("oak_wood_planks", .55f, 1, .75f) }, { "trim", ("sandstone_blocks_05", .45f, 1.2f, 1) } };
        static readonly Dictionary<string, Vector4> TiledTint = new Dictionary<string, Vector4> { { "stone", new Vector4(.92f, .88f, .84f) }, { "plaster", new Vector4(.90f, .90f, .88f) }, { "floor", new Vector4(.80f, .76f, .72f) }, { "planks", new Vector4(.50f, .44f, .38f) }, { "trim", new Vector4(.95f, .88f, .78f) } };
        Material Mat(string zone, string mat, float[] f)
        {
            string key = zone + "/" + mat; if (mats.TryGetValue(key, out var m)) return m;
            if (zone == "water") { water = m = new Material(Shader.Find("Cennet/RealWater")); }
            else if (zone == "hung" || zone == "leaf" || zone == "fern" || zone == "rope" || zone == "wire" || zone == "bulb" || zone == "pin" || zone == "trunk")
            {
                m = new Material(Shader.Find("Cennet/RealPage")); if (zone == "hung" || zone == "pin") { m.SetTexture(B, Tex("pages")); m.SetFloat("_Kind", zone == "hung" ? 0 : 2); if (zone == "hung") hung = m; } else if (zone == "leaf" || zone == "fern" || zone == "trunk") { m.SetTexture(B, Tex(mat + "_diff")); m.SetFloat("_Kind", mat == "jacaranda_tree_leaves" || zone == "fern" ? 1 : 2); if (zone == "fern") m.SetFloat("_Kind", 1.4f); } else { m.SetTexture(B, Texture2D.whiteTexture); m.SetFloat("_Kind", 2); m.SetVector("_Tint", new Vector4(f[0], f[1], f[2], 1)); if (zone == "bulb") { m.SetVector("_Tint", new Vector4(1, .56f, .22f, 1)); m.SetFloat("_Glow", 7); m.SetFloat("_LitAll", 1); } }
            }
            else
            {
                m = new Material(Shader.Find("Cennet/RealWorld")); m.SetTexture("_LM", Tex("lm_" + zone + "_night")); m.SetTexture("_LM2", Tex("lm_" + zone + "_day")); m.SetVector("_P", new Vector4(1, 1, 1, 0));
                if (Tiled.TryGetValue(mat, out var t)) { m.SetTexture(B, Tex(t.Item1 + "_diff")); m.SetTexture("_Nor", Tex(t.Item1 + "_nor")); m.SetTexture("_Rough", Tex(t.Item1 + "_rough")); m.SetVector("_P", new Vector4(t.Item2, t.Item3, t.Item4, 0)); m.SetVector("_Tint", TiledTint[mat]); }
                else if (Resources.Load<Texture2D>("Real/Tex/" + mat + "_diff")) { m.SetTexture(B, Tex(mat + "_diff")); m.SetTexture("_Nor", Tex(mat + "_nor")); m.SetTexture("_Rough", Tex(mat + "_rough")); if (mat == "WoodenTable_01") { m.SetVector("_Tint", new Vector4(.72f, .60f, .52f, 1)); m.SetVector("_P", new Vector4(1, .8f, .9f, 0)); } }
                else { m.SetTexture("_Nor", Flat); m.SetVector("_Tint", new Vector4(f[0], f[1], f[2], 1)); m.SetVector("_P", new Vector4(1, 0, f[3], f[4])); if (mat.EndsWith("_light")) { m.SetVector("_Tint", new Vector4(.8f, .7f, .5f, 1)); m.SetVector("_Emit", new Vector4(5, 3.2f, 1.6f, 0)); lampM = m; } if (mat.EndsWith("_glass")) m.SetVector("_Tint", new Vector4(.05f, .05f, .05f, 1)); }
            }
            m.name = key; return mats[key] = m;
        }
        Material lampM; static Texture2D flat; public static Texture2D Flat { get { if (flat) return flat; flat = new Texture2D(1, 1, TextureFormat.RGBA32, false, true); flat.SetPixel(0, 0, new Color(.5f, .5f, 1)); flat.Apply(); return flat; } }

        // the light on moving things follows the baked light by hand --------------------------------
        static void L(int i, Vector4 p, Vector3 c, float soft) { Shader.SetGlobalVector("_L" + i + "P", p); Shader.SetGlobalVector("_L" + i + "C", new Vector4(c.x, c.y, c.z, soft)); }
        static Vector4 Pt(float x, float y, float z) => new Vector4(x, y, z, 1); static Vector4 Dir(Vector3 d) { d.Normalize(); return new Vector4(d.x, d.y, d.z, 0); }
        static readonly Vector3 LampAt = new Vector3(-1.62f, 1.16f, 3.98f);
        public void Night(bool inYard) { yard = inYard; day = 0; Shader.SetGlobalFloat("_Day", 0); lampM?.SetVector("_Emit", new Vector4(5, 3.2f, 1.6f, 0)); Lights(); }
        public float day; public void Day(float t) { day = t; Shader.SetGlobalFloat("_Day", t); Lights(); lampM?.SetVector("_Emit", new Vector4(5, 3.2f, 1.6f, 0) * (1 - t)); }
        void Lights()
        {
            float n = 1 - day; if (yard)
            {
                Vector3 moon = new Vector3(-.45f, .80f, .30f); L(0, Dir(moon), new Vector3(.30f, .38f, .60f), 0); sun.transform.rotation = Quaternion.LookRotation(-moon); Vector3 h = her.root.position; L(1, Pt(h.x + .9f, 2.0f, h.z - .9f), new Vector3(2.3f, 1.45f, .75f) * (.65f + .35f * near), .8f); L(2, Pt(-1.2f, 1.6f, 1.2f), new Vector3(9f, 5.6f, 2.8f) * door, 3); Shader.SetGlobalVector("_SkyUp", new Vector4(.085f, .10f, .165f)); Shader.SetGlobalVector("_SkyDn", new Vector4(.11f, .082f, .062f)); Shader.SetGlobalFloat("_ShadowI", .55f); Shader.SetGlobalFloat("_Expo", 1.9f);
            }
            else
            {
                Vector3 sd = new Vector3(-.13f, .29f, -.82f).normalized, toPage = (LampAt - (PageC + new Vector3(0, .12f, .22f))).normalized; Vector3 d = Vector3.Slerp(toPage, sd, day); if (day > .5f) L(0, Dir(sd), new Vector3(1.45f, 1.02f, .66f) * (day * 2 - 1), 0); else L(0, Pt(LampAt.x, LampAt.y, LampAt.z), new Vector3(.62f, .43f, .245f) * (1 - day * 2), .06f); sun.transform.rotation = Quaternion.LookRotation(-d);
                L(1, Pt(-.4f, 2.7f, 2.4f), Vector3.Lerp(new Vector3(.62f, .42f, .26f), new Vector3(.8f, .68f, .58f), day), 1.2f); L(2, Pt(-1.3f, 1.9f, -.2f), Vector3.Lerp(new Vector3(.9f, 1.15f, 1.9f) * .55f, new Vector3(2.2f, 1.95f, 1.7f), day), 3); Shader.SetGlobalVector("_SkyUp", Vector4.Lerp(new Vector4(.050f, .040f, .036f), new Vector4(.26f, .24f, .235f), day)); Shader.SetGlobalVector("_SkyDn", Vector4.Lerp(new Vector4(.060f, .038f, .022f), new Vector4(.22f, .165f, .13f), day)); Shader.SetGlobalFloat("_ShadowI", .92f); Shader.SetGlobalFloat("_Expo", Mathf.Lerp(1.8f, 2.1f, day));
            }
        }
        public float near, door = 1; public readonly Vector4[] goal = new Vector4[5]; public void Step(Vector3 p, float s = 1) { rip[ri++ % 10] = new Vector4(p.x, p.z, G.T, s); }
        public void Show(bool on, bool inYard = false)
        {
            go.SetActive(on); var rig = G.rig; rig.free = on; rig.Real(on); mirror.enabled = on && inYard; if (on) { Night(inYard); waterGo.SetActive(inYard || true); for (int i = 0; i < 10; i++) rip[i] = new Vector4(0, 0, -99, 0); }
        }
        public void Tick()
        {
            her.Tick(); Lights(); Shader.SetGlobalVectorArray("_Rip", rip); Shader.SetGlobalVectorArray("_Goal", goal); Vector3 h = her.root.position; Shader.SetGlobalVector("_Her", new Vector4(h.x, h.y, h.z, 1)); hung.SetFloat("_Glow", glow); hung.SetFloat("_LitAll", all);
        }
        /// <summary>For the test bot, which draws its own frames.</summary>
        public static void MirrorNow() { if (it != null && it.go.activeSelf && it.mirror.enabled && it.mirrorTex) it.mirror.Render(); }
        /// <summary>Called when the camera has found its place.</summary>
        public void Late()
        {
            if (!mirror.enabled) return; var cam = G.rig.cam; int half = Full.Phone ? 3 : 2, w = Mathf.Max(64, (cam.targetTexture ? cam.targetTexture.width : Screen.width) / half), hh = Mathf.Max(64, (cam.targetTexture ? cam.targetTexture.height : Screen.height) / half); if (!mirrorTex || mirrorTex.width != w || mirrorTex.height != hh) { if (mirrorTex) mirrorTex.Release(); mirrorTex = new RenderTexture(w, hh, 24, RenderTextureFormat.DefaultHDR) { name = "Mirror" }; mirror.targetTexture = mirrorTex; water.SetTexture("_Mirror", mirrorTex); }
            float y = .045f; var refl = Matrix4x4.identity; refl.m11 = -1; refl.m13 = 2 * y; mirror.fieldOfView = cam.fieldOfView; mirror.aspect = cam.aspect; mirror.nearClipPlane = .1f; mirror.farClipPlane = 500; Vector3 p = cam.transform.position; mirror.transform.position = new Vector3(p.x, 2 * y - p.y, p.z); mirror.transform.rotation = Quaternion.LookRotation(Vector3.Reflect(cam.transform.forward, Vector3.up), Vector3.Reflect(cam.transform.up, Vector3.up)); mirror.worldToCameraMatrix = cam.worldToCameraMatrix * refl;
            var vm = mirror.worldToCameraMatrix; Vector3 cp = vm.MultiplyPoint(new Vector3(0, y, 0)), cn = vm.MultiplyVector(Vector3.up).normalized; mirror.projectionMatrix = cam.projectionMatrix; mirror.projectionMatrix = mirror.CalculateObliqueMatrix(new Vector4(cn.x, cn.y, cn.z, -Vector3.Dot(cp, cn)));
        }
    }
}
