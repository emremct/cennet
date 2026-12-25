using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Cennet
{
    /// <summary>One page of the book.</summary>
    public abstract class Chapter
    {
        protected Game g => G.game; protected Rig rig => G.rig; protected Snd snd => G.game.snd; protected Transform root; protected Pen pen; protected Material paper; protected Transform paperT;
        protected readonly List<Figure> figures = new List<Figure>(); public abstract string Name { get; }
        public IEnumerator Run(Transform r) { root = r; pen = new Pen(root); pen.on = false; Guide.None(); snd.crayonPen = false; snd.major = false; rig.free = false; rig.follow = 2.2f; rig.sway = 1; rig.roll = 0; rig.fov = 32; Build(); return Story(); }
        protected abstract void Build(); protected abstract IEnumerator Story();
        /// <summary>Whether her pen is on the page, following the hand.</summary>
        public virtual bool PenShown => pen != null && pen.Shown;
        public virtual void Tick() { pen.Tick(); foreach (var f in figures) f.Tick(); }
        protected void Paper(Color a, Color b, Vector4 lamp, Color lampC, float size = 300) { if (!paper) { paper = Res.QuadObj("paper", Res.Paper, root, -1000, out var go); paperT = go.transform; } paperT.localScale = new Vector3(size, size, 1); paper.SetVector("_A", a); paper.SetVector("_B", b); paper.SetVector("_Lamp", lamp); paper.SetVector("_LampC", lampC); }
        protected void Wash(Color a, Color b, float scale) { paper.SetVector("_Wash1", a); paper.SetVector("_Wash2", b); paper.SetVector("_WashP", new Vector4(scale, 0, 0, 0)); }
        protected static IEnumerator Wait(float s) { float e = G.T + s; while (G.T < e) yield return null; }
        protected static IEnumerator Until(System.Func<bool> f) { while (!f()) yield return null; }
        protected static IEnumerator Over(float s, System.Action<float> f) { float t0 = G.T; while (G.T - t0 < s) { f((G.T - t0) / s); yield return null; } f(1); }
        /// <summary>A line in the lower part of the picture, fixed to the camera.</summary>
        protected Say Line(string tr, string en, Color c, float hold = 2.6f, float y = -.36f, float size = .047f, bool rom = false) { float d = 2, h = 2 * d * Mathf.Tan(16 * Mathf.Deg2Rad); var s = Say.At(rig.t, new Vector3(0, y * h, d), G.L(tr, en), size * h, c, hold, 905, rom, TMPro.TextAlignmentOptions.Center, h * Mathf.Min(1.45f, rig.cam.aspect * .92f)); s.drift = .002f; return s; }
        protected IEnumerator Speak(string tr, string en, Color c, float hold = 2.2f, float y = -.36f, float size = .047f) { var s = Line(tr, en, c, hold, y, size); float len = G.L(tr, en).Length * .045f + hold + .7f; yield return Wait(len); }
        protected IEnumerator Card(string num, string tr, string en, Color c, float hold = 2.2f) { Line(num, num, c, hold + 1, .11f, .040f, true); yield return Wait(.5f); yield return Speak(tr, en, c, hold, 0, .10f); }
        protected Figure Fig(string n, Look l, Vector2 p, int order, bool child = false) { var f = new Figure(n, root, order, l, child) { pos = p }; figures.Add(f); return f; }
        protected IEnumerator WalkTo(Figure f, float x, float speed = 1.6f) { f.facing = x > f.pos.x ? 1 : -1; f.act = Act.Walk; while (Mathf.Abs(f.pos.x - x) > .03f) { f.pos.x = Mathf.MoveTowards(f.pos.x, x, speed * G.dt); yield return null; } f.act = Act.Stand; }
    }
}
