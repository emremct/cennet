using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cennet
{
    /// <summary>Cennet in three dimensions. Bones have no rotation at rest, so every pose is written as plain turns in her own space: x to her right... seen from behind, y up, z forward.</summary>
    public class Her
    {
        public enum Pose { Sit, Walk } public Pose pose = Pose.Sit; public readonly Transform root; readonly Dictionary<string, Transform> b = new Dictionary<string, Transform>(); readonly Dictionary<string, Vector3> rest = new Dictionary<string, Vector3>(); readonly Dictionary<Transform, Vector3> local = new Dictionary<Transform, Vector3>(); readonly List<SkinnedMeshRenderer> face = new List<SkinnedMeshRenderer>(); readonly Transform[] bones; readonly Matrix4x4[] bind; SkinnedMeshRenderer hairShort, hairLong; Material hair, skin, scalp; readonly Transform pen, tearT; readonly Material tearM;
        // what she is doing
        public Vector3 penAt; public Vector3? lookAt; public float drawing = 1, blink, smile, open, browup, sad, squint, part, lean = 1, headDown = 1, headUp, wet, phase, speed, breath, handUp, turn, flush; public bool autoBlink = true; public float tear = -1; float nextBlink = 2, bt = -1; Vector3 gaze, wind, lastPos, penS; float drawS = 1; Quaternion headQ = Quaternion.identity; public Vector3 Eyes => b["head"].TransformPoint((rest["eye.L"] + rest["eye.R"]) / 2 - rest["head"]); public Vector3 Head(Vector3 o) => b["head"].TransformPoint(o); public Vector3 Forward => b["head"].forward; public System.Action<Vector3> step; bool fl, fr;
        static string Str(BinaryReader r) { int n = r.ReadInt32(); return System.Text.Encoding.UTF8.GetString(r.ReadBytes(n)); }
        public Her(Transform parent)
        {
            root = new GameObject("Cennet").transform; root.SetParent(parent, false); hair = new Material(Shader.Find("Cennet/RealHair")); hair.SetTexture(Real.B, Real.Tex("hair_atlas")); bones = Load("cennet", null, out bind); Load("hair_pink", bones, out _); Hair(0); pen = Rod(); pen.SetParent(root.parent, false);
            var tg = Solid.New("Tear", Solid.Ball); tearT = tg.transform; tearT.SetParent(root.parent, false); tearM = Body(null, new Vector4(1, 1, 1, 1), new Vector4(.05f, 0, 0, 3), 4); Clear(tearM); tg.GetComponent<MeshRenderer>().sharedMaterial = tearM; tg.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off; tg.SetActive(false);
        }
        static void Clear(Material m) { m.SetFloat("_S", (float)BlendMode.One); m.SetFloat("_D", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZW", 0); m.renderQueue = 3010; }
        static Material Body(string tex, Vector4 tint, Vector4 p, float kind) { var m = new Material(Shader.Find("Cennet/RealBody")); m.SetTexture(Real.B, tex == null ? Texture2D.whiteTexture : Real.Tex(tex)); m.SetVector("_Tint", tint); m.SetVector("_P", p); m.SetFloat("_Kind", kind); return m; }
        static Vector4 Hex(int h) { var c = Palette.Hex(h); return new Vector4(c.r, c.g, c.b, 1); }
        Material Mat(string n)
        {
            switch (n)
            {
                case "skin": return skin = Body("skin", new Vector4(1.02f, .97f, .94f, 1), new Vector4(.45f, 0, 1, 1), 1); case "hair": return hair; case "dress": return Body("dress", new Vector4(1.35f, 1.28f, 1.25f, 1), new Vector4(.8f, 0, 0, 1), 2); case "eye": return Body("eye", new Vector4(.80f, .78f, .77f, 1), new Vector4(.05f, 0, 0, 1), 3); case "lens": { var m = Body(null, new Vector4(1, 1, 1, .8f), new Vector4(.06f, 0, 0, .6f), 4); Clear(m); return m; }
                case "nails": return Body(null, Hex(0x2fb0aa), new Vector4(.22f, 0, 0, 1), 0); case "gold": return Body(null, new Vector4(.86f, .58f, .26f, 1), new Vector4(.24f, 1, 0, 1), 0); case "garnet": return Body(null, Hex(0x4a0c1c), new Vector4(.12f, 0, 0, 1.6f), 0); case "jade": return Body(null, Hex(0x1e5a38), new Vector4(.2f, 0, 0, 1.4f), 0); case "quartz": return Body(null, Hex(0xe4dad8), new Vector4(.2f, 0, 0, 1), 0);
                case "strap": return Body(null, Hex(0xc2557a), new Vector4(.7f, 0, 0, 1), 2); case "brow": return Body(null, Hex(0x3e2b22), new Vector4(.85f, 0, 0, .1f), 0); case "lash": return Body("lash", new Vector4(.020f, .013f, .011f, 1), new Vector4(.7f, 0, 0, .2f), 5); case "scalp": return scalp = Body(null, new Vector4(.012f, .008f, .007f, 1), new Vector4(.9f, 0, 0, .1f), 0); case "sole": return Body(null, Hex(0x4a4450), new Vector4(.8f, 0, 0, 1), 0); case "teal": return Body(null, Hex(0x1f9a98), new Vector4(.7f, 0, 0, 1), 2); case "yellow": return Body(null, Hex(0xe8b53a), new Vector4(.7f, 0, 0, 1), 2); case "pale": return Body(null, Hex(0xe6dcdc), new Vector4(.7f, 0, 0, 1), 2); default: return Body(null, Hex(0x2a1614), new Vector4(.6f, 0, 0, 1), 0);
            }
        }
        Transform[] Load(string file, Transform[] use, out Matrix4x4[] bp)
        {
            var ta = Resources.Load<TextAsset>("Real/" + file); using (var r = new BinaryReader(new MemoryStream(ta.bytes)))
            {
                r.ReadInt32(); int nb = r.ReadInt32(); var bs = use ?? new Transform[nb]; bp = new Matrix4x4[nb]; for (int i = 0; i < nb; i++) { string n = Str(r); int p = r.ReadInt32(); var h = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); bp[i] = Matrix4x4.Translate(-h); if (use != null) continue; var t = bs[i] = new GameObject(n).transform; t.SetParent(p < 0 ? root : bs[p], false); t.position = root.position + h; b[n] = t; rest[n] = h; local[t] = t.localPosition; }
                int nm = r.ReadInt32(); for (int i = 0; i < nm; i++)
                {
                    string name = Str(r), mat = Str(r); int nv = r.ReadInt32(), ni = r.ReadInt32(); var m = new Mesh { name = name, indexFormat = nv > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.vertices = Real.Arr<Vector3>(r, nv, 12); m.normals = Real.Arr<Vector3>(r, nv, 12); m.uv = Real.Arr<Vector2>(r, nv, 8); m.colors32 = Real.Arr<Color32>(r, nv, 4); var bi = r.ReadBytes(nv * 4); var w = Real.Arr<Vector4>(r, nv, 16); var bw = new BoneWeight[nv]; for (int k = 0; k < nv; k++) bw[k] = new BoneWeight { boneIndex0 = bi[k * 4], boneIndex1 = bi[k * 4 + 1], boneIndex2 = bi[k * 4 + 2], boneIndex3 = bi[k * 4 + 3], weight0 = w[k].x, weight1 = w[k].y, weight2 = w[k].z, weight3 = w[k].w }; m.boneWeights = bw; m.bindposes = bp; m.SetIndices(Real.Arr<int>(r, ni, 4), MeshTopology.Triangles, 0);
                    int ns = r.ReadInt32(); for (int k = 0; k < ns; k++) { string sn = Str(r); int c = r.ReadInt32(); var ix = Real.Arr<int>(r, c, 4); var d = Real.Arr<Vector3>(r, c, 12); var full = new Vector3[nv]; for (int q = 0; q < c; q++) full[ix[q]] = d[q]; m.AddBlendShapeFrame(sn, 100, full, null, null); }
                    m.RecalculateBounds(); var g = new GameObject(name); g.transform.SetParent(root, false); var s = g.AddComponent<SkinnedMeshRenderer>(); s.sharedMesh = m; s.bones = bs; s.rootBone = bs[0]; s.quality = SkinQuality.Bone4; s.updateWhenOffscreen = true; s.sharedMaterial = Mat(mat); s.shadowCastingMode = mat == "lens" || mat == "lash" || mat == "gold" ? ShadowCastingMode.Off : ShadowCastingMode.On; if (ns > 0) face.Add(s); if (mat == "hair") { if (use == null) hairShort = s; else hairLong = s; }
                }
                Resources.UnloadAsset(ta); return bs;
            }
        }
        static Transform Rod()
        {
            var t = new GameObject("Pen").transform; void Part(Material m, params float[] p) { var g = Solid.New("part", Solid.Lathe(p)); g.transform.SetParent(t, false); g.transform.localRotation = Quaternion.Euler(90, 0, 0); g.GetComponent<MeshRenderer>().sharedMaterial = m; }
            Material gold = Body(null, new Vector4(.86f, .58f, .26f, 1), new Vector4(.25f, 1, 0, 1), 0), lac = Body(null, Hex(0x1d4a52), new Vector4(.18f, 0, 0, 1.3f), 0); // pairs of place along the pen and radius
            Part(gold, 0, .00025f, .004f, .0010f, .011f, .0024f, .0125f, .0026f); Part(lac, .0125f, .0030f, .014f, .0037f, .024f, .0041f, .036f, .0045f, .0385f, .0047f); Part(gold, .0385f, .0050f, .0395f, .0052f, .0415f, .0052f, .0425f, .0050f); Part(lac, .0425f, .0050f, .060f, .0052f, .095f, .0050f, .122f, .0043f, .128f, .0037f); Part(gold, .128f, .0038f, .1295f, .0039f, .1310f, .0036f, .1330f, .0022f, .1336f, 0); return t;
        }
        /// <summary>0 dark, 1 copper, 2 pink and long.</summary>
        public void Hair(int k)
        {
            int[,] c = { { 0x1e1412, 0x3c281f, 0x5e4132 }, { 0x5a2210, 0xb4501c, 0xe88c48 }, { 0x8e1e34, 0xd8465a, 0xff9a80 } }; for (int i = 0; i < 3; i++) hair.SetVector("_C" + i, Hex(c[k, i])); scalp.SetVector("_Tint", k == 0 ? Hex(0x1c1210) : Hex(c[k, 0]) * 1.1f); hairShort.enabled = k < 2; hairLong.enabled = k == 2;
        }
        // posing ---------------------------------------------------------------------------------------
        Quaternion Up(string n) => b[n].rotation; void Turn(string n, float x, float y, float z) { b[n].localRotation = Quaternion.Euler(x, y, z) * b[n].localRotation; }
        static Quaternion Basis(Vector3 d, Vector3 p) => Quaternion.LookRotation(d, p);
        void Aim(string bone, Vector3 restDir, Vector3 restPole, Vector3 dir, Vector3 pole) { b[bone].rotation = Basis(dir, pole) * Quaternion.Inverse(Basis(restDir, restPole)); }
        /// <summary>Two-bone limb: u upper, l lower, e the end; pole says where the joint points.</summary>
        void Limb(string u, string l, string e, Vector3 target, Vector3 pole)
        {
            Vector3 A = rest[u], K = rest[l], E = rest[e]; float a = (K - A).magnitude, c = (E - K).magnitude; Vector3 rp = Vector3.ProjectOnPlane(K - (A + E) / 2, (E - A)).normalized, S = b[u].position, d = target - S; float D = Mathf.Clamp(d.magnitude, .05f, (a + c) * .998f); d.Normalize(); pole = Vector3.ProjectOnPlane(pole, d).normalized; float x = (a * a - c * c + D * D) / (2 * D), y = Mathf.Sqrt(Mathf.Max(0, a * a - x * x)); Vector3 kn = S + d * x + pole * y, end = S + d * D; Aim(u, (K - A).normalized, rp, (kn - S).normalized, pole); Aim(l, (E - K).normalized, rp, (end - kn).normalized, pole);
        }
        void Hand(string s, Vector3 fingers, Vector3 back, float curl, float grip)
        {
            Vector3 f = (rest["finger3-1." + s] - rest["wrist." + s]).normalized, across = (rest["finger2-1." + s] - rest["finger5-1." + s]).normalized; float side = s == "R" ? 1 : -1; Vector3 bk = Vector3.Cross(f, across).normalized * side; if (bk.y < 0) bk = -bk; b["wrist." + s].rotation = Basis(fingers.normalized, Vector3.ProjectOnPlane(back, fingers)) * Quaternion.Inverse(Basis(f, Vector3.ProjectOnPlane(bk, f)));
            for (int i = 2; i <= 5; i++) for (int j = 1; j <= 3; j++) { float a = curl * (i == 2 ? .8f : 1 + (i - 3) * .06f) * (j == 1 ? .75f : j == 2 ? 1.1f : .7f); if (grip > 0) a = Mathf.Lerp(a, (i == 2 ? new[] { 0, 30, 34, 12 } : i == 3 ? new[] { 0, 38, 44, 20 } : new[] { 0, 46, 58, 30 })[j], grip); Vector3 ax = across * side; b["finger" + i + "-" + j + "." + s].localRotation = Quaternion.AngleAxis(a, Vector3.Cross(bk, f).normalized * Mathf.Sign(1)); }
            for (int j = 1; j <= 3; j++) { Vector3 ax = Vector3.Cross(f, bk).normalized; b["finger1-" + j + "." + s].localRotation = Quaternion.AngleAxis((j == 1 ? 10 : 16) * grip + 6 * (curl / 40), (across * -.3f * side + f * .6f * side - bk * .2f).normalized) * Quaternion.identity; }
        }
        public void Tick()
        {
            float dt = Mathf.Max(G.dt, 1e-4f), T = G.T; foreach (var kv in local) { kv.Key.localRotation = Quaternion.identity; kv.Key.localPosition = kv.Value; } float br = Mathf.Sin(T * 1.35f) * .5f + .5f; br = br * br * (3 - 2 * br) + breath; drawS = G.Damp(drawS, drawing, 2.5f); if (penS == default) penS = penAt; penS = Vector3.Lerp(penS, penAt, 1 - Mathf.Exp(-16 * dt));
            if (pose == Pose.Sit) Sit(br, T); else Walk(br, T, dt);
            // hair and dress lag behind
            Vector3 v = (root.position - lastPos) / dt; lastPos = root.position; if (v.magnitude > 20) v = Vector3.zero; wind = G.Damp(wind, -v * .10f, 3); Shader.SetGlobalVector("_Wind", wind);
            // the face
            if (autoBlink) { if (T > nextBlink) { bt = T; nextBlink = T + 2.2f + 3.6f * Mathf.Abs(Cv.N(T * 2.3f)); } float q = (T - bt) / .24f; blink = bt > 0 && q < 1 ? Mathf.Sin(q * Mathf.PI) : 0; }
            Vector3 e = Eyes, tgt = lookAt ?? e + b["head"].forward * 1 - b["head"].up * .3f; gaze = gaze == default ? tgt : G.Damp(gaze, tgt, 9); float down = 0; foreach (var s in new[] { "eye.L", "eye.R" }) { Vector3 d = b["head"].InverseTransformDirection((gaze - b[s].position).normalized); d.x = Mathf.Clamp(d.x, -.38f, .38f); d.y = Mathf.Clamp(d.y, -.42f, .25f); d.z = Mathf.Max(.4f, d.z); b[s].rotation = b["head"].rotation * Quaternion.LookRotation(d.normalized); down = Mathf.Max(down, -d.y); }
            float bl = Mathf.Clamp01(Mathf.Max(blink, down * 1.15f + squint * .3f)); foreach (var f in face) { W(f, "blink", bl); W(f, "smile", smile); W(f, "open", open); W(f, "browup", browup); W(f, "sad", sad); W(f, "squint", squint); W(f, "part", part); }
            skin.SetFloat("_Wet", wet); skin.SetFloat("_Flush", flush); Tear();
        }
        static void W(SkinnedMeshRenderer s, string n, float v) { int i = s.sharedMesh.GetBlendShapeIndex(n); if (i >= 0) s.SetBlendShapeWeight(i, v * 100); }
        void Tear() // runs from the inner corner of her right eye down to the jaw, then falls
        {
            if (dropAt.HasValue) { tearT.gameObject.SetActive(true); tearT.position = dropAt.Value; tearT.rotation = Quaternion.identity; tearT.localScale = new Vector3(.0055f, .0085f, .0055f); return; } bool on = tear >= 0 && tear <= 1; tearT.gameObject.SetActive(on); if (!on) return; Vector3 e = rest["eye.R"] - rest["head"]; Vector3[] p = { e + new Vector3(-.004f, -.010f, .030f), e + new Vector3(.004f, -.030f, .029f), e + new Vector3(.008f, -.052f, .024f), e + new Vector3(.007f, -.072f, .017f), e + new Vector3(-.004f, -.088f, .013f) }; float u = Mathf.Clamp01(tear) * (p.Length - 1); int i = Mathf.Min(p.Length - 2, (int)u); tearT.position = b["head"].TransformPoint(Vector3.Lerp(p[i], p[i + 1], u - i)); tearT.rotation = b["head"].rotation; float s = .0052f * Mathf.Clamp01(tear * 8 + .3f); tearT.localScale = new Vector3(s, s * 1.5f, s * .7f);
        }
        public Transform Drop => tearT; public Vector3? dropAt;
        // how she holds a pen, worked out on her own hand: thumb, first and middle finger touch it, the side of the hand lies on the paper
        static readonly Quaternion GripWrist = new Quaternion(-0.5021f, -0.4380f, 0.1054f, 0.7382f); static readonly Vector3 GripTip = new Vector3(-0.02386f, -0.10185f, 0.06225f), GripDir = new Vector3(0.46454f, 0.83311f, 0.30022f);
        static readonly Dictionary<string, Quaternion> Grip = new Dictionary<string, Quaternion> { { "finger1-1.R", new Quaternion(0.0964f, -0.0989f, 0.2171f, 0.9663f) }, { "finger1-2.R", new Quaternion(0.0554f, 0.0134f, 0.0293f, 0.9979f) }, { "finger1-3.R", new Quaternion(0.0347f, 0.0084f, 0.0183f, 0.9992f) }, { "finger2-1.R", new Quaternion(0.2390f, -0.1694f, -0.1728f, 0.9404f) }, { "finger2-2.R", new Quaternion(0.1745f, -0.1249f, -0.1284f, 0.9682f) }, { "finger2-3.R", new Quaternion(0.0368f, -0.0264f, -0.0271f, 0.9986f) }, { "finger3-1.R", new Quaternion(0.1545f, -0.1731f, -0.2790f, 0.9319f) }, { "finger3-2.R", new Quaternion(0.1513f, -0.1399f, -0.2114f, 0.9554f) }, { "finger3-3.R", new Quaternion(0.0671f, -0.0620f, -0.0937f, 0.9914f) }, { "finger4-1.R", new Quaternion(0.1815f, -0.1445f, -0.3277f, 0.9158f) }, { "finger4-2.R", new Quaternion(0.1522f, -0.1211f, -0.2748f, 0.9416f) }, { "finger4-3.R", new Quaternion(0.1246f, -0.0992f, -0.2250f, 0.9613f) }, { "finger5-1.R", new Quaternion(0.1214f, -0.1185f, -0.3727f, 0.9123f) }, { "finger5-2.R", new Quaternion(0.0925f, -0.0902f, -0.2839f, 0.9501f) }, { "finger5-3.R", new Quaternion(0.0768f, -0.0749f, -0.2356f, 0.9659f) } };
        void Sit(float br, float T)
        {
            Vector3 f = root.forward, r = root.right; b["root"].position = root.position + new Vector3(0, .60f, 0) + f * .02f; float ln = 16 * lean; Turn("root", ln * .35f, 0, 0); Turn("spine05", ln * .2f, 0, 0); Turn("spine03", ln * .45f, 0, 0); Turn("spine02", ln * .45f - 1.0f * br, turn * 4, 0); Turn("spine01", ln * .30f - .8f * br, turn * 5, 0); Turn("clavicle.L", 0, 0, -1.2f * br); Turn("clavicle.R", 0, 0, 1.2f * br);
            float hd = 20 * headDown - 14 * headUp + 1.2f * Mathf.Sin(T * .7f); Turn("neck01", hd * .35f, turn * 8, 0); Turn("neck02", hd * .3f, turn * 8, 0); Turn("head", hd * .55f, turn * 14 + 2 * Mathf.Sin(T * .43f), -3.0f * headDown + 1.0f * Mathf.Sin(T * .37f));
            Limb("upperleg01.L", "lowerleg01.L", "foot.L", root.position + f * .36f - r * .14f + Vector3.up * .075f, f + Vector3.up); Limb("upperleg01.R", "lowerleg01.R", "foot.R", root.position + f * .30f + r * .13f + Vector3.up * .075f, f + Vector3.up);
            // the drawing hand: the pen decides, the hand follows
            Vector3 idle = Real.Page(.115f, -.10f); Vector3 tip = Vector3.Lerp(idle + Vector3.up * .01f, penS + Vector3.up * (.012f * handUp), drawS); pen.gameObject.SetActive(true); Quaternion hr = root.rotation * Quaternion.Euler(0, 2.2f * Mathf.Sin(T * .9f) * drawS, 0) * GripWrist; Vector3 wr = tip - hr * GripTip;
            Limb("upperarm01.R", "lowerarm01.R", "wrist.R", wr, r * .9f - Vector3.up * .55f - f * .4f); b["wrist.R"].rotation = hr; foreach (var q in Grip) b[q.Key].localRotation = q.Value; pen.SetPositionAndRotation(b["wrist.R"].TransformPoint(GripTip), Quaternion.LookRotation(hr * GripDir));
            Vector3 lw = Real.Page(-.150f, -.150f) + Vector3.up * .034f; Limb("upperarm01.L", "lowerarm01.L", "wrist.L", lw, -r * .9f - Vector3.up * .5f - f * .3f); Hand("L", f * .80f + r * .60f + Vector3.up * .03f, Vector3.up, 7, 0);
        }
        void Walk(float br, float T, float dt)
        {
            pen.gameObject.SetActive(false); float k = Mathf.Clamp01(speed / 1.1f); phase += dt * speed * 4.35f; float s = Mathf.Sin(phase), c = Mathf.Cos(phase); Vector3 f = root.forward, r = root.right; b["root"].position = root.position + Vector3.up * (rest["root"].y - .018f * k + .016f * k * Mathf.Cos(phase * 2)) + r * .012f * k * c; Turn("root", 1.5f * k, -6 * s * k, 1.6f * c * k); Turn("spine03", 1, 4 * s * k, -1.2f * c * k); Turn("spine02", 1 - .8f * br, 4 * s * k, 0); Turn("spine01", -.8f * br, 3 * s * k, 0); Turn("neck02", 2 * headDown, 0, 0);
            Vector3 lk = lookAt.HasValue ? root.InverseTransformPoint(lookAt.Value) - new Vector3(0, 1.45f, 0) : Vector3.forward; Quaternion want = lookAt.HasValue ? Quaternion.Euler(Mathf.Clamp(-Mathf.Atan2(lk.y, new Vector2(lk.x, lk.z).magnitude) * 57.3f, -28, 24), Mathf.Clamp(Mathf.Atan2(lk.x, lk.z) * 57.3f, -58, 58), 0) : Quaternion.Euler(3, 0, 0); headQ = Quaternion.Slerp(headQ, want, 1 - Mathf.Exp(-2.6f * dt)); Quaternion h2 = Quaternion.Slerp(Quaternion.identity, headQ, .45f); b["neck01"].localRotation = h2 * b["neck01"].localRotation; b["head"].rotation = root.rotation * headQ;
            Foot("L", s, c, -r * .085f, k); Foot("R", -s, -c, r * .085f, k); if (s > .8f && !fl) { fl = true; if (k > .2f) step?.Invoke(b["foot.L"].position); } if (s < 0) fl = false; if (s < -.8f && !fr) { fr = true; if (k > .2f) step?.Invoke(b["foot.R"].position); } if (s > 0) fr = false;
            foreach (var x in new[] { "L", "R" }) { float sd = x == "L" ? -1 : 1, sw = (x == "L" ? -s : s) * k; Vector3 S = b["upperarm01." + x].position; Vector3 hnd = S + r * sd * (.075f + .02f * k) - Vector3.up * (.455f - .035f * Mathf.Max(0, sw)) + f * (.03f + .15f * sw); Limb("upperarm01." + x, "lowerarm01." + x, "wrist." + x, hnd, -f + r * sd * .35f); Hand(x, Vector3.down + f * .22f, r * sd + f * .25f, 22, 0); }
        }
        void Foot(string x, float s, float c, Vector3 side, float k)
        {
            Vector3 f = root.forward; float lift = Mathf.Max(0, c) * k; Vector3 p = root.position + side + f * (.24f * s * k + .015f) + Vector3.up * (rest["foot." + x].y + .075f * lift); Limb("upperleg01." + x, "lowerleg01." + x, "foot." + x, p, f + Vector3.up * .1f); b["foot." + x].rotation = root.rotation * Quaternion.Euler(-16 * Mathf.Max(0, s) * k + 26 * lift + 10 * Mathf.Max(0, -s) * k, 0, 0);
        }
        public void Place(Vector3 p, float yaw) { root.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); lastPos = p; }
        /// <summary>On the stool, facing the desk and the open door.</summary>
        public void AtDesk() { pose = Pose.Sit; Place(new Vector3(-1.14f, .06f - .06f, 4.62f), 180); penS = penAt = Real.Page(0, 0); }
    }
}
