using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Cennet
{
    /// <summary>Shared state: time, language, pointer.</summary>
    public static class G
    {
        public static float T, dt; public static bool tr = true; public static Game game; public static Rig rig;
        public static string L(string turkish, string english) => tr ? turkish : english;
        // pointer
        public static Vector2 screen; public static bool down, pressed, released; public static bool botHeld; public static Vector2 botWorld; public static bool bot, uiBlock;
        static bool was;
        public static void Input_()
        {
            bool now;
            if (bot && !Hand.Pretend) { now = botHeld; screen = BotAt(); }
            else { var p = Pointer.current; now = p != null && (p.press.isPressed || p.press.wasPressedThisFrame) && (bot || Application.platform == RuntimePlatform.WebGLPlayer || Application.isFocused); if (p != null) screen = p.position.ReadValue(); if (Keyboard.current != null && Keyboard.current.spaceKey.isPressed) now = true; }
            if (uiBlock) now = false; pressed = now && !was; released = !now && was; down = now; was = now;
        }
        public static Vector3? botWorld3; public static Vector2? botScreen; public static Vector2 BotAt() => botScreen ?? (Vector2)rig.cam.WorldToScreenPoint(botWorld3 ?? (Vector3)botWorld);
        public static Vector2 World(float z = 0) { var r = rig.cam.ScreenPointToRay(screen); float t = Mathf.Abs(r.direction.z) > 1e-5f ? (z - r.origin.z) / r.direction.z : 10; return r.origin + r.direction * t; }
        public static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        public static float Ease5(float t) { t = Mathf.Clamp01(t); return t * t * t * (t * (6 * t - 15) + 10); }
        public static float Damp(float a, float b, float k) => Mathf.Lerp(a, b, 1 - Mathf.Exp(-k * dt));
        public static Vector3 Damp(Vector3 a, Vector3 b, float k) => Vector3.Lerp(a, b, 1 - Mathf.Exp(-k * dt));
    }

    /// <summary>Camera, lens and the film it is shot on.</summary>
    public class Rig
    {
        public Camera cam; public Transform t; public Vector3 pos = new Vector3(0, 0, -10), look; public float follow = 2.2f, roll, sway = 1, fov = 32, zoomPulse; Vector3 cur, curLook; float curFov, curRoll; bool first = true;
        public Bloom bloom; public ColorAdjustments grade; public Vignette vig; public FilmGrain grain; public ChromaticAberration ca; public DepthOfField dof; public WhiteBalance wb; public Volume vol;
        Material veil; float veilT, veilTo, veilSpeed = 1; Transform veilObj; public float shake; Tonemapping tm;
        /// <summary>Film settings for the real world, or back to flat paper.</summary>
        public void Real(bool on) { tm.mode.value = on ? TonemappingMode.ACES : TonemappingMode.None; grade.postExposure.value = on ? .55f : 0; grade.contrast.value = on ? 8 : 6; grade.saturation.value = on ? 6 : 4; bloom.intensity.value = on ? .55f : .35f; bloom.threshold.value = on ? .95f : 1; vig.intensity.value = on ? .34f : .28f; cam.nearClipPlane = on ? .03f : .1f; var cd = cam.GetUniversalAdditionalCameraData(); cd.antialiasing = on ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None; real = on; cam.cullingMask = on ? ~(1 << 5) : ~0; if (on && !titles) { var o = new GameObject("Titles"); o.transform.SetParent(t, false); titles = o.AddComponent<Camera>(); var od = titles.GetUniversalAdditionalCameraData(); od.renderType = CameraRenderType.Overlay; od.renderPostProcessing = false; titles.cullingMask = 1 << 5; titles.nearClipPlane = .1f; titles.farClipPlane = 5; cd.cameraStack.Add(titles); } if (titles) titles.gameObject.SetActive(on); if (!on) { fov = 32; dof.active = false; } }
        Camera titles; public bool real; public void Titles() { if (real && titles) titles.fieldOfView = cam.fieldOfView; }
        /// <summary>Focus distance in metres; none when zero.</summary>
        public void Focus(float d, float aperture = 2.8f, float mm = 60) { bool on = d > 0; dof.active = on; if (!on) return; if (Full.Phone) { dof.mode.value = DepthOfFieldMode.Gaussian; dof.gaussianStart.value = d * 1.25f; dof.gaussianEnd.value = d * 2.6f; dof.gaussianMaxRadius.value = 1; return; } dof.mode.value = DepthOfFieldMode.Bokeh; dof.focusDistance.value = d; dof.aperture.value = aperture; dof.focalLength.value = mm; dof.bladeCount.value = 7; }
        public bool free; // free: a chapter moves the camera itself
        /// <summary>On screens squarer than the pages the picture steps back, so that nothing at the sides is lost.</summary>
        public float Wide(float f) => 2 * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(f * .5f * Mathf.Deg2Rad) * Mathf.Max(1, 1.62f / Mathf.Max(1, cam.aspect)));
        public Rig(Transform root)
        {
            var go = new GameObject("Camera"); go.transform.SetParent(root, false); t = go.transform; cam = go.AddComponent<Camera>(); go.AddComponent<AudioListener>(); go.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.nearClipPlane = .1f; cam.farClipPlane = 600; cam.allowHDR = true; cam.allowMSAA = true;
            var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.None; d.dithering = true;
            var vg = new GameObject("Volume"); vg.transform.SetParent(root, false); vol = vg.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 10; var p = ScriptableObject.CreateInstance<VolumeProfile>(); vol.profile = p;
            bloom = p.Add<Bloom>(true); bloom.threshold.value = 1.0f; bloom.intensity.value = .35f; bloom.scatter.value = .72f; grade = p.Add<ColorAdjustments>(true); grade.contrast.value = 6; grade.saturation.value = 4; grade.postExposure.value = 0; grade.hueShift.value = 0; grade.colorFilter.value = Color.white;
            vig = p.Add<Vignette>(true); vig.intensity.value = .28f; vig.smoothness.value = .55f; vig.color.value = new Color(.05f, .02f, .03f); grain = p.Add<FilmGrain>(true); grain.type.value = FilmGrainLookup.Thin1; grain.intensity.value = .22f; ca = p.Add<ChromaticAberration>(true); ca.intensity.value = .04f; wb = p.Add<WhiteBalance>(true); wb.temperature.value = 0; wb.tint.value = 0;
            tm = p.Add<Tonemapping>(true); tm.mode.value = TonemappingMode.None; dof = p.Add<DepthOfField>(true); dof.mode.value = DepthOfFieldMode.Off; dof.active = false;
            veil = Res.QuadObj("Veil", Res.Veil, t, 5000, out var vo); veilObj = vo.transform; vo.transform.localPosition = new Vector3(0, 0, .5f);
        }
        public void Cut(Vector3 p, Vector3 l, float f = -1) { pos = cur = p; look = curLook = l; if (f > 0) fov = curFov = f; first = false; }
        /// <summary>Straight-on view of the page.</summary>
        public void Flat(Vector2 c, float height, bool cut = false) { float d = height * .5f / Mathf.Tan(fov * .5f * Mathf.Deg2Rad); pos = new Vector3(c.x, c.y, -d); look = new Vector3(c.x, c.y, 0); if (cut) Cut(pos, look); }
        public float Height => 2 * Mathf.Abs(cur.z) * Mathf.Tan(curFov * .5f * Mathf.Deg2Rad); public Vector3 Cur => cur;
        public void Veil(Color c, float to, float seconds, Vector2? origin = null) { veil.SetVector("_C", c); veilTo = to; veilSpeed = 1 / Mathf.Max(.01f, seconds); if (seconds <= 0) veilT = to; if (origin.HasValue) veil.SetVector("_O", origin.Value); }
        public bool Veiled => veilT > .999f; public float VeilAmount => veilT;
        public void Tick()
        {
            if (first) { cur = pos; curLook = look; curFov = fov; first = false; }
            float dt = G.dt, T = G.T; if (!free) { cur = G.Damp(cur, pos, follow); curLook = G.Damp(curLook, look, follow); curFov = G.Damp(curFov, fov, follow); curRoll = G.Damp(curRoll, roll, follow); shake = Mathf.Max(0, shake - dt * 1.2f);
                Vector3 s = new Vector3(Cv.N(T * .11f, 1), Cv.N(T * .13f, 5), 0) * sway * .012f * Mathf.Abs(cur.z - curLook.z); s += new Vector3(Cv.N(T * 9, 2), Cv.N(T * 9, 7), 0) * shake * .2f; t.position = cur + s; Vector3 dir = curLook + s * .6f - t.position; t.rotation = Quaternion.LookRotation(dir.sqrMagnitude > 1e-6f ? dir : Vector3.forward, Vector3.up) * Quaternion.Euler(0, 0, curRoll + Cv.N(T * .09f, 9) * .35f * sway); cam.fieldOfView = Wide(curFov); }
            Titles(); veilT = Mathf.MoveTowards(veilT, veilTo, veilSpeed * dt); veil.SetFloat("_T", veilT); veilObj.gameObject.SetActive(veilT > 0); float h = 2 * .5f * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * 1.05f; veilObj.localScale = new Vector3(h * cam.aspect, h, 1);
        }
    }

    /// <summary>Words, written with a pen: the letters soak into the page one after another.</summary>
    public class Say : MonoBehaviour
    {
        public TextMeshPro tm; float born, die = -1, speed; Color col; public bool done; float fadeOut = 1.2f; public float drift; Vector3 basePos;
        static TMP_FontAsset italic, roman;
        public static TMP_FontAsset Italic => italic ? italic : italic = Load("Cormorant-500-italic"); public static TMP_FontAsset Roman => roman ? roman : roman = Load("Cormorant-600-normal");
        static TMP_FontAsset Load(string n)
        {
            var a = Make(n + "-latin"); a.fallbackFontAssetTable = new List<TMP_FontAsset> { Make(n + "-latin-ext") }; return a;
        }
        static TMP_FontAsset Make(string n) { var f = Resources.Load<Font>("Fonts/" + n); var a = TMP_FontAsset.CreateFontAsset(f, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true); a.name = n; return a; }
        public static Say At(Transform parent, Vector3 p, string text, float size, Color c, float hold = -1, int order = 900, bool rom = false, TextAlignmentOptions al = TextAlignmentOptions.Center, float width = 20, float perChar = .045f)
        {
            var go = new GameObject("Say"); go.transform.SetParent(parent, false); go.transform.localPosition = p; var s = go.AddComponent<Say>(); s.basePos = p; var t = go.AddComponent<TextMeshPro>(); s.tm = t; t.font = rom ? Roman : Italic; t.text = text; t.fontSize = size * 10; t.alignment = al; t.color = c; s.col = c; t.rectTransform.sizeDelta = new Vector2(width, 10); t.textWrappingMode = TextWrappingModes.Normal; t.sortingOrder = order; t.lineSpacing = -8; t.ForceMeshUpdate(); s.born = G.T; s.speed = perChar; if (hold >= 0) s.die = G.T + text.Length * perChar + hold; s.Apply(); return s;
        }
        TextMeshPro under; Layer band;
        /// <summary>A soft dark halo, for words that lie on a busy picture.</summary>
        public Say Shade(bool plate = false)
        {
            if (plate) { band = new Layer("plate", transform, tm.sortingOrder - 2); band.ink.Glow(Vector2.zero, 1, new Color(.05f, .03f, .06f, .95f)); band.Upload(); var b = tm.textBounds; band.t.localPosition = b.center; band.t.localScale = new Vector3(b.extents.x * 1.35f + b.extents.y * 2, b.extents.y * 3.4f, 1); band.Alpha = 0; }
            var go = new GameObject("shade"); go.transform.SetParent(transform, false); under = go.AddComponent<TextMeshPro>(); under.font = tm.font; under.text = tm.text; under.fontSize = tm.fontSize; under.alignment = tm.alignment; under.rectTransform.sizeDelta = tm.rectTransform.sizeDelta; under.textWrappingMode = tm.textWrappingMode; under.lineSpacing = tm.lineSpacing; under.sortingOrder = tm.sortingOrder - 1; under.ForceMeshUpdate(); foreach (var r in go.GetComponentsInChildren<Renderer>()) { var m = r.material; m.SetFloat("_FaceDilate", .55f); m.SetFloat("_OutlineSoftness", .85f); r.sortingOrder = tm.sortingOrder - 1; } Apply(); return this;
        }
        public void Out(float f = 1.2f) { if (!this) return; if (die < 0 || die > G.T) die = G.T; fadeOut = f; }
        public void Shift(Vector3 d) { basePos += d; }
        public void Set(string s) { tm.text = s; tm.ForceMeshUpdate(); }
        public void SetColor(Color c) { col = c; }
        void LateUpdate() { Apply(); }
        void Apply()
        {
            float outA = die > 0 && G.T > die ? 1 - (G.T - die) / fadeOut : 1; if (outA <= 0) { Destroy(gameObject); done = true; return; }
            var ti = tm.textInfo; float t = (G.T - born) / Mathf.Max(.0001f, speed); done = t > ti.characterCount + 8;
            transform.localPosition = basePos + new Vector3(0, drift * (G.T - born), 0);
            if (band != null && band.go) band.Alpha = Mathf.Clamp01(t / 14) * outA * .8f; Paint(tm, t, outA, col); if (under) Paint(under, t, outA, new Color(.02f, .01f, .03f, .85f * col.a));
        }
        static void Paint(TextMeshPro tm, float t, float outA, Color col)
        {
            var ti = tm.textInfo; for (int i = 0; i < ti.characterCount; i++)
            {
                var ch = ti.characterInfo[i]; if (!ch.isVisible) continue; float a = G.Ease((t - i) / 9f) * outA; var cs = ti.meshInfo[ch.materialReferenceIndex].colors32; Color c = col; c.a *= a; Color32 cc = c; for (int k = 0; k < 4; k++) cs[ch.vertexIndex + k] = cc;
            }
            tm.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }
    }
}
