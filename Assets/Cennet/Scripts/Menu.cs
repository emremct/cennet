using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cennet
{
    /// <summary>The little menu behind Esc: go on, language, sound, chapters, quit.</summary>
    public class Menu
    {
        readonly Transform t; class Item { public TextMeshPro tm; public System.Action act; public System.Func<string> text; public Vector2 half; } readonly List<Item> items = new List<Item>(); float a; bool open; readonly Material veil; const float D = 1.2f; bool was;
        public static readonly string[,] Names = { { "Baştan başla", "From the start" }, { "Gece", "Night" }, { "Çizgi", "The Line" }, { "Dinleyen", "The Listener" }, { "Avlu", "The Courtyard" }, { "Labirent", "The Labyrinth" }, { "Çocuk", "The Child" }, { "Renkler", "Colour" }, { "Portre", "The Portrait" } }; static readonly int[] Page = { 0, 1, 3, 4, 5, 6, 7, 9, 10 };
        public Menu(Transform root)
        {
            t = new GameObject("Menu").transform; t.SetParent(G.rig.t, false); t.localPosition = new Vector3(0, 0, D); veil = Res.QuadObj("v", Res.Veil, t, 5100, out var go); go.transform.localScale = new Vector3(9, 6, 1); veil.SetVector("_C", new Color(.03f, .02f, .035f, .88f)); Add(() => G.L("Devam et", "Go on"), 0, .255f, .046f, .3f, Toggle);
            var row = new List<(System.Func<string>, System.Action)> { (() => G.L("Dil: Türkçe", "Language: English"), () => { G.tr = !G.tr; PlayerPrefs.SetInt("dil", G.tr ? 1 : 0); }) }; if (Full.Can) row.Add((() => G.L("Tam ekran: ", "Fullscreen: ") + (Full.On ? G.L("açık", "on") : G.L("kapalı", "off")), Full.Toggle)); row.Add((() => G.L("Ses: ", "Sound: ") + (Snd.master > 0 ? G.L("açık", "on") : G.L("kapalı", "off")), () => Snd.master = Snd.master > 0 ? 0 : 1));
            for (int i = 0; i < row.Count; i++) Add(row[i].Item1, (i - (row.Count - 1) * .5f) * .33f, .155f, .033f, .165f, row[i].Item2); for (int i = 0; i < 9; i++) { int k = i; Add(() => G.L(Names[k, 0], Names[k, 1]), (i % 3 - 1) * .33f, .035f - i / 3 * .092f, .037f, .165f, () => { Toggle(); G.game.Go(Page[k]); }); }
            if (!Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer) Add(() => G.L("Oyundan çık", "Quit"), 0, -.272f, .028f, .2f, Application.Quit); foreach (var x in t.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = 5; t.gameObject.SetActive(false);
        }
        public bool Open => open;
        void Add(System.Func<string> s, float x, float y, float size, float w, System.Action act) { var go = new GameObject("item"); go.transform.SetParent(t, false); go.transform.localPosition = new Vector3(x, y, -.01f); var m = go.AddComponent<TextMeshPro>(); m.font = Say.Italic; m.fontSize = size * 10; m.alignment = TextAlignmentOptions.Center; m.rectTransform.sizeDelta = new Vector2(1, size * 1.3f); m.sortingOrder = 5110; items.Add(new Item { tm = m, act = act, text = s, half = new Vector2(w, .044f) }); }
        public void Toggle() { open = !open; G.game.paused = open; if (open) t.gameObject.SetActive(true); }
        public void Tick()
        {
            float dt = Time.unscaledDeltaTime; a = Mathf.MoveTowards(a, open ? 1 : 0, dt * 4); if (a <= 0) { t.gameObject.SetActive(false); return; } t.localScale = Vector3.one * (Mathf.Tan(G.rig.cam.fieldOfView * .5f * Mathf.Deg2Rad) / Mathf.Tan(16 * Mathf.Deg2Rad) * Mathf.Min(1, G.rig.cam.aspect / 1.55f)); veil.SetFloat("_T", a); AudioListener.pause = false; G.game.snd.duck = Mathf.Lerp(1, .35f, a);
            var p = Pointer.current; Vector2 sp = p != null ? p.position.ReadValue() : Vector2.zero; var r = G.rig.cam.ScreenPointToRay(sp); Vector3 lp = t.InverseTransformPoint(r.GetPoint(D / Mathf.Max(.2f, Vector3.Dot(r.direction, G.rig.t.forward)))); bool now = p != null && (p.press.isPressed || p.press.wasPressedThisFrame), click = now && !was; was = now;
            foreach (var i in items) { Vector2 d = (Vector2)lp - (Vector2)i.tm.transform.localPosition; bool h = (!Hand.Touch || now) && Mathf.Abs(d.x) < i.half.x && Mathf.Abs(d.y) < i.half.y; i.tm.text = i.text(); i.tm.color = h ? new Color(1, .72f, .3f, a) : new Color(.95f, .9f, .8f, a * .85f); if (h && click && open) { i.act(); break; } }
        }
    }
}
