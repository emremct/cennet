using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cennet
{
    public class Game : MonoBehaviour
    {
        public Bot bot; public string chapterName = "boot"; public Snd snd; public Chapter now; public Menu menu; Corner corner; Coroutine flow; public bool paused;
        static readonly Func<Chapter>[] pages = { () => new Title(), () => new NightRoom(), () => new Desk(), () => new LinePage(), () => new Listener(), () => new Courtyard(), () => new Loop(), () => new Child(), () => new TearRoom(), () => new Colour(), () => new Portrait(), () => new Morning(), () => new YourPage() };
        void Awake()
        {
            G.game = this; G.T = 0; Application.targetFrameRate = Application.platform == RuntimePlatform.WebGLPlayer ? -1 : 60; QualitySettings.vSyncCount = Bot.Has("-fulltest") ? 0 : 1; ((UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline).renderScale = 1; if (Full.Phone) { var pa = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline; pa.msaaSampleCount = 2; pa.renderScale = .9f; pa.mainLightShadowmapResolution = 1024; } G.tr = PlayerPrefs.GetInt("dil", 1) == 1; if (Bot.Arg("-lang") != null) G.tr = Bot.Arg("-lang") == "tr";
            G.rig = new Rig(transform); snd = new Snd(transform); menu = new Menu(transform); corner = new Corner(menu); bot = Bot.Try(gameObject);
            if (Bot.Arg("-chapter") == "real") { StartCoroutine(Gallery.RealTest(this)); return; } if (Bot.Arg("-chapter") == "pages") { StartCoroutine(Gallery.Pages(this)); return; } if (Bot.Arg("-chapter") == "gallery") { StartCoroutine(Gallery.Run(this)); return; } Go(int.Parse(Bot.Arg("-chapter", "0")));
        }
        public void Go(int i) { StopAllCoroutines(); Guide.None(); now = null; foreach (var s in FindObjectsByType<Say>(FindObjectsSortMode.None)) Destroy(s.gameObject); var ys = G.rig.t.Find("Yard signs"); if (ys) Destroy(ys.gameObject); flow = StartCoroutine(Flow(i)); }
        IEnumerator Flow(int i)
        {
            if (i <= 2) Pen.memory.Clear(); Cennet.Real.Hide();
            for (; i < pages.Length; i++)
            {
                if (now != null) { now = null; } var old = transform.Find("page"); if (old) { old.name = "old"; Destroy(old.gameObject); } yield return null;
                var root = new GameObject("page").transform; root.SetParent(transform, false); now = pages[i](); chapterName = i + now.Name; Pen.chapter = i; float t0 = G.T; bot?.Note("start " + chapterName); var run = now.Run(root); while (true) { if (!Step(run)) break; yield return run.Current; } bot?.Note("done " + chapterName + " " + (G.T - t0).ToString("0") + "s, marks " + Pen.memory.Count);
                if (bot && Bot.Has("-one")) { bot.Quit("one"); yield break; }
            }
            bot?.Quit("story"); Go(0);
        }
        float pfT, pfMax; int pfN; string pfName; void Perf() { if (Bot.Has("-fulltest") && (Time.frameCount == 400 || Time.frameCount == 800)) Full.Toggle(); if (Bot.Has("-fulltest") && (Time.frameCount == 390 || Time.frameCount == 700 || Time.frameCount == 1000 || Time.frameCount == 1400)) Debug.Log($"FULL {Full.On} {Screen.width}x{Screen.height} {Full.Label}"); float u = Time.unscaledDeltaTime; if (pfName != chapterName) { pfName = chapterName; pfT = pfMax = 0; pfN = -30; } if (pfN++ < 0) return; pfT += u; pfMax = Mathf.Max(pfMax, u); if (pfN % 240 == 0) Debug.Log($"PERF {chapterName} {1000 * pfT / pfN:0.0} ms, worst {1000 * pfMax:0} ms, {Screen.width}x{Screen.height}"); }
        /// <summary>When a machine cannot keep up, the picture gives up a little sharpness instead of its rhythm.</summary>
        float adT; int adN; void Adapt()
        {
            if (G.bot || Time.unscaledDeltaTime > .4f) return; adT += Time.unscaledDeltaTime; if (++adN < 45) return; float ms = 1000 * adT / adN; adT = 0; adN = 0; var a = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline; if (ms > 25 && a.renderScale > .55f) a.renderScale = Mathf.Max(.55f, a.renderScale * .87f); else if (ms < 17.2f && a.renderScale < .99f) { if (++calm > 6) { calm = 0; a.renderScale = Mathf.Min(1, a.renderScale * 1.06f); } } else calm = 0;
        }
        int calm;
        static bool Step(IEnumerator e) => e.MoveNext();
        void Update()
        {
            if (Keyboard.current != null && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.mKey.wasPressedThisFrame)) menu.Toggle(); if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) Full.Toggle(); bool inCorner = corner.Tick();
            bool upright = Full.Phone && !G.bot && Screen.height > Screen.width; /* the page asks to turn the phone; the story waits */ G.dt = paused || upright ? 0 : Mathf.Min(Time.deltaTime, .05f); G.T += G.dt; Shader.SetGlobalFloat("_GTime", G.T); G.uiBlock = paused || inCorner || upright; G.Input_(); if (!paused) { now?.Tick(); if (now != null) Guide.Tick(transform); Adapt(); if (Bot.Has("-perf")) Perf(); } menu.Tick(); snd.Tick(); Hand.Tick(!paused && !corner.near && now != null && now.PenShown);
        }
        void LateUpdate() { G.rig.Tick(); Cennet.Real.LateAll(); Layer.Tick(G.T); }
    }
}
