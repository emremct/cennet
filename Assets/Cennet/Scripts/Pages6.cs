using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cennet
{
    /// <summary>A chapter that happens in the real world. The camera moves along a hand-held curve; the pointer lets the player lean a little.</summary>
    public abstract class RealChapter : Chapter
    {
        protected Real R => Real.I; protected Her her => Real.I.her; protected static readonly Color W = Palette.Hex(0xfbf1dc); protected Vector3 cp, ct; protected float fov = 40, shake = 1, peek = .05f; Vector2 lk;
        protected virtual bool Yard => false;
        protected override void Build() { rig.fov = 32; R.Show(true, Yard); pen.on = false; Set(); }
        protected abstract void Set();
        protected void Cam(Vector3 p, Vector3 t, float f) { cp = p; ct = t; fov = f; }
        public override void Tick() { R.Tick(); Move(); } public override bool PenShown => false;
        protected virtual void Move()
        {
            Vector2 s = G.bot ? new Vector2(.2f * Mathf.Sin(G.T * .3f), .1f * Mathf.Sin(G.T * .23f)) : new Vector2(G.screen.x / rig.cam.pixelWidth - .5f, G.screen.y / rig.cam.pixelHeight - .5f); s = Vector2.ClampMagnitude(s, .6f); lk = Vector2.Lerp(lk, s, 1 - Mathf.Exp(-2.5f * G.dt)); Vector3 f = (ct - cp).normalized, r = Vector3.Cross(Vector3.up, f).normalized; if (r.sqrMagnitude < .01f) r = Vector3.left; Vector3 u = Vector3.Cross(f, r); float d = Vector3.Distance(cp, ct); Vector3 p = cp + bow + (r * lk.x + u * lk.y) * peek * Mathf.Min(d, 3) + (r * Cv.N(G.T * .21f, 3) + u * Cv.N(G.T * .26f, 8)) * .006f * shake * Mathf.Min(1.5f, d + .2f); rig.t.position = p; Vector3 dir = ct - p; Vector3 up = Mathf.Abs(dir.normalized.y) > .92f ? new Vector3(-.06f, 0, -1) : Vector3.up; up = Vector3.Slerp(Vector3.up, new Vector3(-.06f, 0, -1), Mathf.SmoothStep(0, 1, (-dir.normalized.y - .70f) / .28f)); rig.t.rotation = Quaternion.LookRotation(dir, up) * Quaternion.Euler(0, 0, Cv.N(G.T * .15f, 9) * .3f * shake); rig.cam.fieldOfView = rig.Wide(fov);
        }
        protected Say Sub(string tr, string en, float hold = 2.4f, float y = -.40f, float size = .046f) { float d = .8f, h = 2 * d * Mathf.Tan(fov * .5f * Mathf.Deg2Rad); var s = Say.At(rig.t, new Vector3(0, y * h, d), G.L(tr, en), size * h, W, hold, 905, false, TMPro.TextAlignmentOptions.Center, h * Mathf.Min(1.5f, rig.cam.aspect * .92f)).Shade(); live.Add((s, y, size, d)); foreach (var q in s.GetComponentsInChildren<Transform>()) q.gameObject.layer = 5; return s; }
        readonly List<(Say, float, float, float)> live = new List<(Say, float, float, float)>();
        protected IEnumerator Tell(string tr, string en, float hold = 2.2f, float y = -.40f, float size = .046f) { Sub(tr, en, hold, y, size); yield return Wait(G.L(tr, en).Length * .045f + hold + .8f); }
        protected IEnumerator Fly(float s, Vector3 p, Vector3 t, float f, System.Action<float> also = null) { Vector3 p0 = cp, t0 = ct; float f0 = fov; yield return Over(s, k => { float e = G.Ease5(k); cp = Vector3.Lerp(p0, p, e); ct = Vector3.Lerp(t0, t, e); fov = Mathf.Lerp(f0, f, e); also?.Invoke(k); }); }
        /// <summary>Bends a straight flight around something in the way.</summary>
        protected Vector3 bow; protected IEnumerator Bow(float s, Vector3 o) { yield return Over(s, k => bow = o * Mathf.Sin(G.Ease5(k) * Mathf.PI)); bow = Vector3.zero; }
        protected void Leave() { rig.Focus(0); R.Show(false); }
        /// <summary>Her pen wanders over the sheet as if she were shading something.</summary>
        protected Vector3 Doodle(float t, float k = 1) => Real.Page((.035f + .030f * Mathf.Sin(t * .47f) + .012f * Mathf.Sin(t * 5.3f)) * k, (.015f + .045f * Mathf.Sin(t * .31f + 1) + .010f * Mathf.Cos(t * 6.1f)) * k);
    }

    /// <summary>Night, the real one. Over her shoulder, down into the paper.</summary>
    public class NightRoom : RealChapter
    {
        public override string Name => "night"; bool still = true;
        protected override void Set() { rig.Veil(Palette.Hex(0x0c090e), 1, 0); rig.Veil(Palette.Hex(0x0c090e), 0, 4); snd.Music("desk", .5f, 3); her.Hair(0); her.AtDesk(); her.lean = .55f; her.headDown = .35f; her.drawing = 0; her.sad = .25f; her.smile = 0; her.wet = 0; her.lookAt = null; her.tear = -1; Cam(new Vector3(-3.3f, 1.75f, 5.75f), new Vector3(-.9f, 1.12f, 2.6f), 44); }
        public override void Tick() { if (still) her.penAt = Real.Page(.02f, .03f); base.Tick(); }
        protected override IEnumerator Story()
        {
            StartFly(); yield return Wait(3.2f); yield return Tell("Gece.", "Night.", 1.6f, -.38f, .06f); yield return Tell("Herkes evine gitti.", "Everyone has gone home.", 1.8f); yield return Tell("Bütün gün başkalarını dinledin.", "All day long, you listened.", 2f); her.headDown = .6f;
            her.breath = 1.2f; snd.Fx("exhale", .35f); yield return Over(2, t => her.breath = 1.2f * (1 - t)); yield return Tell("Şimdi bir lamba var, boş bir kâğıt ve sen.", "Now there is only a lamp, a sheet of paper, and you.", 2.4f); Vector3 e = her.Eyes; her.headDown = .8f; rig.Focus(.62f, 3.2f, 50); G.game.StartCoroutine(Bow(6.2f, new Vector3(1.05f, .35f, .55f))); yield return Fly(6.2f, new Vector3(-.52f, 1.22f, 3.92f), e + new Vector3(.02f, -.035f, 0), 23, k => rig.Focus(Vector3.Distance(cp + bow, her.Eyes), 3.2f, 50));
            if (G.tr) yield return Tell("Adın Cennet.", "", 2.6f, -.38f, .075f); else { yield return Tell("", "Your name is Cennet.", 1.8f, -.38f, .07f); yield return Tell("", "In Turkish it means paradise.", 2.2f); }
            her.lean = 1; her.headDown = 1; her.drawing = 1; yield return Fly(5.5f, Real.Page(.03f, -.10f) + new Vector3(.05f, .52f, .02f), Real.Page(.0f, .01f), 40, k => rig.Focus(Mathf.Max(.3f, Vector3.Distance(cp, her.penAt)), 4, 40));
            var h = Sub("Kalemi kâğıda değdir. Basılı tut.", "Put the pen on the paper. And wait.", 99, -.40f, .05f); Guide.Hold(true); her.handUp = 1; float q = 0; bool on = false; while (q < 1) { if (G.down) { if (!on) { on = true; snd.Fx("heart", .7f); } q += G.dt / 1.6f; snd.Pen(.1f); } else { q = Mathf.Max(0, q - G.dt); on = false; } her.handUp = 1 - G.Ease(q * 3); fov = Mathf.Lerp(40, 34, G.Ease(q)); yield return null; }
            Guide.None(); h.Out(.4f); snd.Fx("whoosh", .5f, .7f); snd.Fx("open", .5f); Vector3 at = Real.Page(.02f, .03f); rig.Focus(0); rig.Veil(Palette.Hex(0xf1e4ca), 1, 1.5f, new Vector2(.5f, .5f)); yield return Fly(1.7f, at + Vector3.up * .035f, at, 40); yield return Wait(.3f); Leave();
        }
        void StartFly() { G.game.StartCoroutine(Drift()); } IEnumerator Drift() { yield return Fly(15, new Vector3(-1.95f, 1.52f, 5.35f), new Vector3(-1.0f, .98f, 3.4f), 40); }
    }

    /// <summary>The courtyard. All the pages of all the people who came, hung up to dry.</summary>
    public class Courtyard : RealChapter
    {
        public override string Name => "courtyard"; protected override bool Yard => true; float yaw, v, camYaw; bool go; Vector3 cs; readonly List<Vector4> pages = new List<Vector4>(); float lit; int said; float quiet; bool end;
        static readonly string[] Tr = { "“Bunu daha önce kimseye anlatmadım.”", "“Anneme benzemekten korkuyorum.”", "“Güldükçe geçer sanıyordum.”", "“İlk defa biri beni sonuna kadar dinledi.”", "“Haftaya yine gelebilir miyim?”" }, En = { "“I never told anyone.”", "“I'm scared of turning into my mother.”", "“I thought it went away when I laughed.”", "“Nobody ever let me finish before.”", "“Can I come back next week?”" };
        protected override void Set() { rig.Veil(Color.black, 1, 0); rig.Veil(Color.black, 0, 4.5f); snd.Music("listen", .34f, 4); her.Hair(0); her.pose = Her.Pose.Walk; her.Place(new Vector3(-.2f, 0, -13.2f), 0); her.speed = 0; her.sad = .3f; her.smile = 0; her.lookAt = null; her.wet = 0; her.tear = -1; her.step = p => { R.Step(p); snd.Fx("page", .10f, 1.7f + .3f * Random.value); }; cs = new Vector3(.4f, 1.0f, -14.2f); Cam(cs, new Vector3(-.3f, 1.5f, -9), 46); peek = .03f; rig.bloom.intensity.value = .75f; }
        // the hand: a short touch sends her there, holding still leads her, dragging turns the view
        int grip; Vector2 downAt, lastAt; float downT, looked = -9, orbit, pitch, camPitch, camDist = 2.4f, idle; Vector3? goTo; Fireflies flies; YardSigns signs; int count; bool doorOn; static readonly Vector2 Door = new Vector2(-1.2f, .2f);
        Vector3 Ground(Vector2 at) { var r = rig.cam.ScreenPointToRay(at); return r.direction.y < -.03f ? r.GetPoint(Mathf.Min(16, -r.origin.y / r.direction.y)) : r.origin + Vector3.ProjectOnPlane(r.direction, Vector3.up).normalized * 6; }
        /// <summary>The page under the hand, or the place on the floor.</summary>
        Vector3 Aim(Vector2 at) { float best = rig.cam.pixelHeight * .13f; Vector3? hit = null; for (int i = 0; i < 6; i++) { if (i < 5 ? R.goal[i].z > .5f : !doorOn) continue; Vector2 q = i < 5 ? Goal[i] : Door; var s = rig.cam.WorldToScreenPoint(new Vector3(q.x, i < 5 ? 1.85f : 1.1f, q.y)); if (s.z < .3f) continue; float d = Vector2.Distance(s, at); if (d < best) { best = d; hit = new Vector3(q.x, 0, q.y); } } return hit ?? Ground(at); }
        void Turn(Vector2 d) { float k = Mathf.Min(rig.cam.pixelWidth, rig.cam.pixelHeight); orbit -= d.x / k * 130; pitch = Mathf.Clamp(pitch + d.y / k * 70, -26, 32); looked = G.T; }
        void HandTick()
        {
            Vector2 m = G.screen; float px = Mathf.Min(rig.cam.pixelWidth, rig.cam.pixelHeight); var ms = Mouse.current; if (G.pressed) { downAt = lastAt = m; downT = G.T; grip = 1; }
            if (G.down && grip > 0) { if (grip == 1) { if ((m - downAt).magnitude > px * .02f) { grip = 2; lastAt = m; } else if (G.T - downT > .30f) grip = 3; } if (grip == 2) Turn(m - lastAt); if (grip == 3) goTo = Ground(m); lastAt = m; }
            else if (grip > 0) { if (grip == 1 && go) { goTo = Aim(downAt); R.Step(new Vector3(goTo.Value.x, 0, goTo.Value.z), 1.6f); snd.Note(.45f, .16f); } else if (grip == 3) goTo = null; grip = 0; }
            else if (ms != null && !G.bot && !G.uiBlock && ms.rightButton.isPressed) Turn(ms.delta.ReadValue()); var kb = Keyboard.current; if (kb != null && !G.bot && !G.uiBlock) { float e = (kb.eKey.isPressed ? 1 : 0) - (kb.qKey.isPressed ? 1 : 0); if (e != 0) { orbit += e * 85 * G.dt; looked = G.T; } }
        }
        Vector3 Pull(Vector3 pivot, Vector3 off) // the camera stays inside the walls and out of the tree
        {
            const int n = 14; float ok = .28f; for (int i = 3; i <= n; i++) { Vector3 q = pivot + off * (i / (float)n); bool inside = pivot.z > -.7f ? q.z < pivot.z + .1f || q.z < -.6f : q.z < -.45f; if (Mathf.Abs(q.x) > 4.7f || q.z < -14.7f || !inside || q.y < .18f || (new Vector2(q.x - 3.7f, q.z + 8.6f)).magnitude < .5f) break; ok = i / (float)n; } camDist = G.Damp(camDist, ok, ok < camDist ? 14 : 3); return pivot + off * camDist + Vector3.up * (1 - camDist) * .42f;
        }
        public override void Tick()
        {
            Vector3 p = her.root.position; float want = 0, tyaw = yaw; if (cam3) { Rehearsal(p); HandTick(); }
            Vector2 near2 = doorOn ? Door : near >= 0 ? Goal[near] : new Vector2(p.x, p.z); if (go)
            {
                Vector2 k = Hand.Keys; if (k != Vector2.zero) { goTo = null; if (grip == 3) grip = 2; want = 1; tyaw = camYaw + Mathf.Atan2(k.x, k.y) * 57.3f; }
                else if (G.bot && !Hand.Pretend) { Vector2 g = near2 - new Vector2(p.x, p.z); want = Mathf.Clamp01(g.magnitude * 3); tyaw = Mathf.Atan2(g.x, g.y) * 57.3f; }
                else if (goTo.HasValue) { Vector3 d = goTo.Value - p; d.y = 0; if (d.magnitude > .25f) { want = 1; tyaw = Mathf.Atan2(d.x, d.z) * 57.3f; } else if (grip != 3) goTo = null; }
            }
            v = G.Damp(v, want * 1.45f, 3.4f); yaw = Mathf.LerpAngle(yaw, tyaw, 1 - Mathf.Exp(-5f * G.dt)); Vector3 np = p + Quaternion.Euler(0, yaw, 0) * Vector3.forward * v * G.dt; np.x = Mathf.Clamp(np.x, np.z > -.35f ? -1.75f : -4.3f, np.z > -.35f ? -.65f : 4.3f); np.z = Mathf.Clamp(np.z, -13.6f, np.x > -1.85f && np.x < -.55f ? .4f : -.6f); Vector2 tr = new Vector2(np.x - 3.7f, np.z + 8.6f); if (tr.magnitude < .75f) { tr = tr.normalized * .75f; np.x = 3.7f + tr.x; np.z = -8.6f + tr.y; }
            her.speed = Vector3.Distance(np, p) / Mathf.Max(G.dt, 1e-4f); if (want > 0 && her.speed < .25f && v > 1) { if ((stuck += G.dt) > .8f && grip != 3) { goTo = null; stuck = 0; } } else stuck = 0; her.root.SetPositionAndRotation(np, Quaternion.Euler(0, yaw, 0)); R.near = G.Damp(R.near, 1, 1);
            if (cam3)
            {
                if (her.speed > .5f && G.T - looked > 2.2f && grip != 2) { float df = Mathf.DeltaAngle(orbit, yaw); if (Mathf.Abs(df) < 150) orbit += df * (1 - Mathf.Exp(-.85f * G.dt)); pitch = G.Damp(pitch, 0, .5f); }
                camYaw = Mathf.LerpAngle(camYaw, orbit, 1 - Mathf.Exp(-14 * G.dt)); camPitch = G.Damp(camPitch, pitch, 14); var q = Quaternion.Euler(4 + camPitch, camYaw, 0); Vector3 pivot = np + Vector3.up * 1.42f, cw = Pull(pivot, q * new Vector3(.42f, .04f, -2.35f)), at = pivot + q * new Vector3(.05f, 0, 1.6f); float e = 1 - Mathf.Exp(-blend * G.dt); cp = Vector3.Lerp(cp, cw, e); ct = Vector3.Lerp(ct, at, e); blend = Mathf.Min(16, blend + G.dt * (blend < 2 ? .8f : 5)); peek = Mathf.MoveTowards(peek, 0, G.dt * .02f);
            }
            idle = her.speed > .4f ? Mathf.Max(0, idle - G.dt) : Mathf.Min(8, idle + G.dt); if (flies == null) { flies = new Fireflies(root); signs = new YardSigns(); }
            base.Tick(); flies.Begin(rig.t); calls = Mathf.MoveTowards(calls, cam3 ? 1 : 0, G.dt * .5f); for (int i = 0; i < 5; i++) if (R.goal[i].z < .5f) flies.Call(Goal[i], calls * (i == near ? 1 : .6f), 0); if (doorOn) flies.Call(Door, .8f, 0); if (go && (near >= 0 || doorOn)) flies.Lead(np, near2, Mathf.Lerp(.55f, 1.2f, idle / 4)); flies.End(); signs.Tick(count, near >= 0 || doorOn ? new Vector3(near2.x, 1.6f, near2.y) : (Vector3?)null, go);
        }
        float stuck, calls, reT; Vector2 reAt; int reN; bool reDrag;
        /// <summary>The test player walks as a person would: it taps the light it sees, and turns the view when it sees none.</summary>
        void Rehearsal(Vector3 p)
        {
            if (!G.bot || !Hand.Pretend) return; reT -= G.dt; float W = rig.cam.pixelWidth, H = rig.cam.pixelHeight; Vector2 g = doorOn ? Door : near >= 0 ? Goal[near] : Door; if (!go) { G.botHeld = false; reT = .5f; return; }
            if (reT < 0) { var s = rig.cam.WorldToScreenPoint(new Vector3(g.x, doorOn ? 1.1f : 1.85f, g.y)); reDrag = s.z < .5f || s.x < W * .08f || s.x > W * .92f || s.y > H * .96f; float side = rig.t.InverseTransformPoint(new Vector3(g.x, 1.6f, g.y)).x >= 0 ? -1 : 1; reT = reDrag ? 1.1f : 1.6f; reAt = reDrag ? new Vector2(W * (.5f - .22f * side), H * .45f) : (Vector2)s; reSide = side; }
            if (reDrag) { G.botScreen = reAt + new Vector2(reSide * W * .44f * Mathf.Clamp01((1.0f - reT) / .7f), 0); G.botHeld = reT > .15f && reT < 1.0f; } else { G.botScreen = reAt; G.botHeld = reT > 1.40f && reT < 1.52f; }
        }
        float reSide;
        bool cam3; float blend = .4f; int near = 0; static readonly Vector2[] Goal = { new Vector2(2.40f, -11.60f), new Vector2(-1.89f, -10.58f), new Vector2(.39f, -8.16f), new Vector2(-2.21f, -5.77f), new Vector2(.95f, -3.71f) };
        protected override IEnumerator Story()
        {
            for (int i = 0; i < 5; i++) R.goal[i] = new Vector4(Goal[i].x, Goal[i].y, 0, 0); R.door = .15f; yield return Wait(2.5f); yield return Tell("Avluda kimsenin bilmediği bir şey var.", "There is something in the courtyard that nobody knows about.", 2.2f); cam3 = true; her.lookAt = new Vector3(.5f, 2.2f, -10); yield return Wait(.8f); yield return Tell("Sana içini döken herkes için bir sayfa.", "One page for everyone who ever came to you.", 2.2f); her.lookAt = null; go = true; int found = 0; Say h = null; G.game.StartCoroutine(Teach(x => h = x, () => count));
            while (found < 5)
            {
                int hit = -1; float bd = 1e9f; for (int i = 0; i < 5; i++) if (R.goal[i].z < .5f) { float d = Vector2.Distance(Goal[i], new Vector2(her.root.position.x, her.root.position.z)); if (d < bd) { bd = d; near = i; } if (d < .85f) hit = i; } if (hit < 0) { yield return null; continue; }
                h?.Out(.12f); goTo = null; count = found + 1; R.goal[hit].z = 1; her.lookAt = new Vector3(Goal[hit].x, 1.95f, Goal[hit].y); go = false; snd.Fx("open", .45f, 1 + .06f * found); for (int k = 0; k < 3; k++) snd.Note(.2f + found * .12f + k * .13f, .34f); her.sad = .3f + .08f * found; yield return Tell(Tr[found], En[found], 1.9f, -.40f, .054f); her.lookAt = null; go = true; found++;
            }
            near = -1; snd.Fx("light", .6f); Sub("Kapıda ışık yandı.", "A light has come on in the doorway.", 1.0f); doorOn = true; G.game.StartCoroutine(Over(3, t => R.door = Mathf.Lerp(.15f, 1.6f, G.Ease(t))));
            yield return Until(() => her.root.position.z > -2.0f); yield return Wait(.5f); Sub("Herkesin bir sayfası var. Bir tek senin yok.", "Only your own page is missing.", 3f, -.40f, .052f); snd.Fx("heart", .8f); her.sad = .6f; yield return Until(() => her.root.position.z > -.55f || G.T > 1e9f); go = false; doorOn = false; G.botScreen = null; G.botHeld = false; v = 0; her.lookAt = null; snd.Music(null, 0, 3); snd.Fx("whoosh", .5f, .6f); snd.Fx("crack", .5f); yield return Over(1.5f, t => { rig.bloom.intensity.value = .75f + 1.5f * t; }); rig.Veil(Color.black, 1, 1.4f, new Vector2(.5f, .5f)); yield return Wait(1.6f); her.step = null; R.door = 1; R.glow = 1; signs.Close(); Leave();
        }
        /// <summary>How to walk, how to look, what to look for: one at a time.</summary>
        IEnumerator Teach(System.Action<Say> show, System.Func<int> found)
        {
            var a = Hand.Touch ? Sub("Yürümek için gideceğin yere dokun.", "Tap where you want to go.", 99, -.40f, .044f) : Sub("Yürümek için gideceğin yere tıkla ya da W A S D tuşlarını kullan.", "Click where you want to go, or use W A S D.", 99, -.40f, .044f); show(a); float t0 = G.T; Vector3 p0 = her.root.position; while (found() == 0 && G.T - t0 < 14 && (G.T - t0 < 4 || Vector3.Distance(p0, her.root.position) < 1)) yield return null; a.Out(.4f); if (found() > 0) yield break; yield return Wait(.6f); if (found() > 0) yield break;
            float l0 = looked; a = Hand.Touch ? Sub("Etrafına bakmak için parmağını sürükle.", "Drag your finger to look around.", 99, -.40f, .044f) : Sub("Etrafına bakmak için fareyi basılı tutup sürükle.", "Hold the mouse button and drag to look around.", 99, -.40f, .044f); show(a); t0 = G.T; while (found() == 0 && G.T - t0 < 12 && (G.T - t0 < 3.5f || looked == l0)) yield return null; a.Out(.4f); if (found() > 0) yield break; yield return Wait(.6f); if (found() == 0) show(Sub("Altın ışıkları izle. Parlayan beş resmi bul.", "Follow the golden lights. Find the five glowing pages.", 5, -.40f, .044f));
        }
    }

    /// <summary>After the child: the same desk, much later. One tear, and the paper answers.</summary>
    public class TearRoom : RealChapter
    {
        public override string Name => "tear"; bool draws = true; Material blot; Layer ink; Transform sheet;
        protected override void Set()
        {
            rig.Veil(Palette.Hex(0xfff0d0), 1, 0); rig.Veil(Palette.Hex(0xfff0d0), 0, 3.5f); snd.Music("child", .30f, 3); her.Hair(1); her.AtDesk(); her.lean = .8f; her.headDown = .9f; her.drawing = 1; her.sad = .7f; her.browup = .8f; her.smile = 0; her.wet = .6f; her.flush = .5f; her.lookAt = null; Cam(new Vector3(-.42f, 1.00f, 3.72f), new Vector3(-1.10f, 1.08f, 4.42f), 30);
            sheet = new GameObject("blooms").transform; sheet.SetParent(root, false); sheet.SetPositionAndRotation(Real.PageC + Vector3.up * .0035f, Real.PageRot); sheet.localScale = Vector3.one * .045f; ink = new Layer("bloom", sheet, 5); ink.mat.SetFloat("_ZT", 4); ink.ink.second = Palette.InkC;
        }
        public override void Tick() { if (draws) her.penAt = Doodle(G.T); base.Tick(); }
        protected override IEnumerator Story()
        {
            G.game.StartCoroutine(Fly(9, new Vector3(-.62f, 1.04f, 3.80f), new Vector3(-1.12f, 1.12f, 4.40f), 26, k => rig.Focus(Vector3.Distance(cp, her.Eyes), 2.8f, 60))); yield return Wait(3.5f); draws = false; her.drawing = .9f; yield return Tell("Kalem durdu.", "The pen has stopped.", 1.8f); her.squint = .3f; her.breath = 1; snd.Fx("inhale", .35f); yield return Tell("Yıllarca herkesin gözyaşını sildin.", "For years you have held everyone's tears.", 2.4f);
            var h = Sub("Bu gözyaşı senin. Dokun, bırak aksın.", "This one is yours. Let it fall.", 99); Guide.Hold(true); yield return Until(() => G.pressed); Guide.None(); h.Out(.5f); snd.Music("child", .14f, 1.5f); her.autoBlink = false; yield return Over(.7f, t => her.blink = Mathf.Sin(t * Mathf.PI) * .9f); her.autoBlink = true; snd.Fx("heart", .7f); her.wet = 1; yield return Over(3.6f, t => her.tear = G.Ease(t) * .999f); Vector3 from = her.Drop.position; her.tear = 1;
            // it falls
            Vector3 to = Real.Page(.0f, .0f); G.game.StartCoroutine(Fly(.9f, Real.PageC + new Vector3(.20f, .34f, -.16f), Real.PageC, 36, k => rig.Focus(Vector3.Distance(cp, ct), 4, 45))); yield return Over(.62f, t => { float q = Mathf.Clamp01(t * 1.15f - .1f); her.dropAt = Vector3.Lerp(from, to, q * q); }); her.dropAt = null; her.tear = -1; snd.Fx("light", .7f); snd.Fx("open", .8f); snd.Music("bloom", .3f, 3); var m = ink.ink; for (int i = 0; i < 26; i++) { float a = i * 2.39996f, r = .16f * i; Color c = Palette.Bloom.H(i); c.a = .55f; var o = new List<Vector2>(); Vector2 p = Cv.Dir(a) * r * .75f; float s = .75f + .5f * Mathf.Abs(Mathf.Sin(i * 1.7f)); for (int k = 0; k < 22; k++) { float b = k * 6.2832f / 22; o.Add(p + Cv.Dir(b) * s * (1 + .22f * Mathf.Sin(b * 3 + i) + .12f * Mathf.Sin(b * 7 + i * 2))); } m.Fill(o, c, 0, 1.2f, G.T + r * .45f, 1.2f, p, 0, true); } for (int i = 0; i < 7; i++) { float a = i * .8976f + .3f; var l = new List<Vector2>(); for (int k = 0; k <= 16; k++) l.Add(Cv.Dir(a + .5f * Mathf.Sin(k * .25f) * (i % 2 * 2 - 1)) * (.25f + k * .22f)); m.Stroke(l, .035f, Palette.InkC, G.T + .8f, 2.5f); Motif.Garden(m, l, Palette.Bloom, 20 + i * 9, G.T + 1f, 1.5f, .9f, null, 1.2f); } ink.Upload();
            for (int i = 0; i < 6; i++) { snd.Note(.3f + i * .13f, .35f); yield return Wait(.3f); } her.sad = .2f; yield return Tell("Kâğıt da bunu bekliyormuş.", "This is what the paper was waiting for.", 1.8f); rig.Focus(0); rig.Veil(Palette.Hex(0xfff0d0), 1, 2f, new Vector2(.5f, .5f)); snd.Fx("whoosh", .5f); yield return Fly(2f, Real.PageC + new Vector3(.01f, .05f, 0), Real.PageC, 40); yield return Wait(.2f); her.wet = 0; her.flush = 0; her.browup = 0; Leave();
        }
    }

    /// <summary>Morning. The drawing lies on a real desk, and she looks up.</summary>
    public class Morning : RealChapter
    {
        public override string Name => "morning"; public static Texture2D picture; bool draws = true; Say free;
        protected override void Set()
        {
            rig.Veil(Palette.Hex(0xfff6e2), 1, 0); rig.Veil(Palette.Hex(0xfff6e2), 0, 3); her.Hair(2); her.AtDesk(); R.Day(1); her.lean = 1; her.headDown = 1; her.drawing = 1; her.smile = .15f; her.sad = 0; her.browup = 0; her.squint = 0; her.lookAt = null; her.tear = -1; her.wet = 0; if (picture) { R.sheetM.SetTexture(Real.B, picture); R.sheetM.SetVector("_Tint", new Vector4(.88f, .86f, .82f, 1)); } Cam(Real.PageC + new Vector3(.004f, .40f, .01f), Real.PageC, 48); rig.vig.intensity.value = .22f; peek = .035f;
        }
        public override void Tick() { if (draws) her.penAt = Real.Page(.090f + .006f * Mathf.Sin(G.T * 5.1f), -.165f + .005f * Mathf.Sin(G.T * 6.3f)); base.Tick(); }
        protected override IEnumerator Story()
        {
            yield return Wait(2.2f); yield return Fly(9, new Vector3(-.60f, 1.30f, 2.95f), new Vector3(-1.10f, .98f, 4.25f), 38, k => rig.Focus(Mathf.Lerp(.4f, Vector3.Distance(cp, her.Eyes), G.Ease(k)), 4.5f, 45)); draws = false; yield return Tell("Herkes cenneti uzaklarda arar.", "Everyone looks for paradise somewhere far away.", 2.6f, .36f, .052f); yield return Tell("Oysa bir masanın başındaydı. Resim yapıyordu.", "She was sitting at a table, drawing.", 2.8f, .36f, .052f);
            G.game.StartCoroutine(Fly(6, new Vector3(-.86f, 1.17f, 3.42f), new Vector3(-1.12f, 1.155f, 4.5f), 27, k => rig.Focus(Vector3.Distance(cp, her.Eyes), 3.2f, 60))); yield return Wait(2.6f); yield return Over(2.6f, t => { float e = G.Ease5(t); her.headDown = 1 - e; her.headUp = .35f * e; her.lean = 1 - .7f * e; her.drawing = 1 - e; her.lookAt = Vector3.Lerp(Real.PageC, rig.t.position, G.Ease(t * 1.6f)); her.smile = .15f + .1f * e; }); snd.Fx("heart", .5f); float s0 = G.T; bool said = false; while (G.T - s0 < 8.5f) { her.lookAt = rig.t.position; her.smile = Mathf.Lerp(.25f, .85f, G.Ease((G.T - s0 - 1) / 2.4f)); her.squint = .35f * her.smile; if (!said && G.T - s0 > 2.2f) { said = true; Sub("Meğer Cennet bir yer değilmiş.", "Cennet was never a place.", 4f, -.40f, .06f); } yield return null; }
            G.game.StartCoroutine(Fly(14, new Vector3(-2.9f, 1.75f, 1.4f), new Vector3(-1.3f, 1.15f, 4.4f), 46, k => { her.lookAt = Vector3.Lerp(rig.t.position, Real.PageC, G.Ease(k * 3 - .6f)); her.headDown = G.Ease(k * 2.4f - .5f); her.headUp = .35f * (1 - her.headDown); her.lean = .3f + .7f * her.headDown; her.drawing = her.headDown; rig.Focus(Vector3.Distance(cp, her.Eyes), 5.6f, 40); if (k > .55f) draws = true; })); yield return Wait(8.5f);
            Sub("Cennet", "Cennet", 6, .27f, .17f); yield return Wait(2); Sub("Cennet Büşra Gültekin Yıldırım’dan ilhamla", "Inspired by Cennet Büşra Gültekin Yıldırım", 4.4f, .12f, .042f); yield return Wait(7.5f); Sub("Hikâye kurmacadır. Çizimler bu oyun için yapıldı; onun eserleri değildir.", "The story is invented. The drawings were made for this game; they are not her artworks.", 5f, -.40f, .034f); yield return Wait(9);
            rig.Veil(Palette.Hex(0xfbf1dc), 1, 2.5f); yield return Wait(2.7f); Leave();
        }
    }

    /// <summary>A clean sheet, for whoever is playing.</summary>
    public class YourPage : Chapter
    {
        public override string Name => "yours";
        protected override void Build() { Paper(Palette.Hex(0xfbf1dc), Palette.Hex(0xe6c9a4), new Vector4(-2, 2, 6, 14), new Color(1, .98f, .94f)); rig.Flat(Vector2.zero, 9, true); rig.Veil(Palette.Hex(0xfbf1dc), 1, 0); rig.Veil(Palette.Hex(0xfbf1dc), 0, 2); snd.Music("desk", .35f, 5); snd.major = true; pen.on = true; pen.garden = true; pen.pal = Palette.Bloom; pen.width = .05f; pen.maxLen = 60; }
        protected override IEnumerator Story()
        {
            Color I = Palette.InkC; yield return Wait(1.5f); var h = Line("Bu sayfa da senin.", "This page is yours.", I, -1, 0, .085f); int n = 0; pen.done = p => { n++; h.Out(); }; if (G.bot) { Guide.Path(Cv.Smooth(Cv.P(-5, -1, -2, 1, 1, -1, 4, 1.4f), 12), 1); yield return Until(() => n > 0); Guide.None(); yield return Wait(3); yield break; } yield return Until(() => n > 2); Line("Menü sağ üst köşede.", "The menu is in the top right corner.", I, 4, -.45f, .032f); while (true) yield return null;
        }
    }
}
