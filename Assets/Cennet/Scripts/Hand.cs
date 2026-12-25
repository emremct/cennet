using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Cennet
{
    /// <summary>The player's hand: the cursor on a computer, and a golden ring in the pages where nothing is drawn but something can be held.</summary>
    public static class Hand
    {
        static Texture2D open, shut; static int shown = -1;
        /// <summary>True when the last thing that touched the game was a finger.</summary>
        public static bool Touch { get; private set; }
        /// <summary>Arrow keys or W A S D.</summary>
        public static Vector2 Keys { get { Vector2 k = Vector2.zero; var kb = Keyboard.current; if (kb == null || G.bot || G.uiBlock) return k; if (kb.wKey.isPressed || kb.upArrowKey.isPressed) k.y += 1; if (kb.sKey.isPressed || kb.downArrowKey.isPressed) k.y -= 1; if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) k.x -= 1; if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) k.x += 1; return k; } }
        public static string Say(string mouse, string touch) => Touch ? touch : mouse;
        static Texture2D Ring(float r, bool full)
        {
            const int N = 32; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "hand" }; var px = new Color[N * N]; Color gold = new Color(1, .80f, .42f), dark = new Color(.09f, .05f, .07f);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(16, 16)); float ring = Mathf.Clamp01(1.6f - Mathf.Abs(d - r)), dot = Mathf.Clamp01((full ? 5.2f : 2.6f) - d), halo = Mathf.Max(Mathf.Clamp01(3.1f - Mathf.Abs(d - r)), Mathf.Clamp01((full ? 6.8f : 4.2f) - d)); float a = Mathf.Max(ring, dot); Color c = Color.Lerp(dark, gold, a); c.a = Mathf.Max(a, halo * .85f); px[y * N + x] = c; }
            t.SetPixels(px); t.Apply(false, false); return t;
        }
        /// <summary>There is always something to see where the hand is: the pen, or else this cursor.</summary>
        public static void Tick(bool penShown)
        {
            var ts = Touchscreen.current; var ms = Mouse.current; if (ts != null && ts.primaryTouch.press.isPressed) Touch = true; else if (ms != null && (ms.delta.ReadValue().sqrMagnitude > 0 || ms.leftButton.isPressed)) Touch = false; else if (Time.frameCount < 3) Touch = Full.Phone;
            if (G.bot) return; bool want = !penShown && !Touch; if (Cursor.visible != want) Cursor.visible = want; int k = !want ? -1 : G.down ? 1 : 0; if (k == shown) return; shown = k; if (k < 0) return; if (!open) { open = Ring(11, false); shut = Ring(8.5f, true); } Cursor.SetCursor(k == 1 ? shut : open, new Vector2(16, 16), CursorMode.Auto);
        }
        /// <summary>A ring of light under the hand, drawn in the picture itself. grab 0..1 closes it.</summary>
        public static void Light(InkMesh m, Vector2 p, float size, Color c, float grab) { var k = m.kind; m.kind = Kind.Glow; Color g = c; g.a = .30f + .25f * grab; m.Glow(p, size * (1.9f + .15f * Mathf.Sin(G.T * 3)), g); m.kind = Kind.Gold; float r = size * Mathf.Lerp(.62f, .42f, grab); m.Stroke(Cv.Circle(p, r, r, 40), size * .075f, c, -99, 0, 0, 0, 0); m.Dot(p, size * Mathf.Lerp(.09f, .16f, grab), c); m.kind = k; }

        // a pretend mouse or finger for the test player; it goes through the same door as a real one
        static InputDevice dev; public static bool Pretend => dev != null; static bool wasDown; static Vector2 lastAt;
        public static void Rehearse(string kind) { InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually; dev = kind == "touch" ? InputSystem.AddDevice<Touchscreen>() : InputSystem.AddDevice<Mouse>(); dev.MakeCurrent(); }
        public static void Play(Vector2 at, bool down)
        {
            if (dev is Mouse) InputSystem.QueueStateEvent(dev, new MouseState { position = at, delta = at - lastAt, buttons = (ushort)(down ? 1 : 0) });
            else if (down || wasDown) InputSystem.QueueStateEvent(dev, new TouchState { touchId = 1, position = at, delta = at - lastAt, phase = down ? (wasDown ? UnityEngine.InputSystem.TouchPhase.Moved : UnityEngine.InputSystem.TouchPhase.Began) : UnityEngine.InputSystem.TouchPhase.Ended });
            wasDown = down; lastAt = at; InputSystem.Update();
        }
    }
}
