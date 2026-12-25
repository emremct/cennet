using System.Collections.Generic;
using UnityEngine;

namespace Cennet
{
    /// <summary>Music that crossfades, a pen that hisses with the speed of the hand, and notes that the line plays.</summary>
    public class Snd
    {
        class Track { public AudioSource s; public float to, speed; public string name; }
        readonly List<Track> tracks = new List<Track>(); readonly AudioSource pen, crayon; readonly AudioSource[] pool = new AudioSource[14]; int pi; readonly Transform root; float penV; public bool crayonPen; float noteAt; int noteI; public bool major; public static float master = 1; public float duck = 1;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        public static readonly string[] Minor = { "D4", "F4", "G4", "A4", "C5", "D5", "F5", "G5", "A5", "D6" }, Major = { "D4", "Fs4", "G4", "A4", "B4", "D5", "E5", "Fs5", "A5", "D6" };
        public Snd(Transform r) { root = r; pen = Src("pen", true); crayon = Src("crayon", true); for (int i = 0; i < pool.Length; i++) pool[i] = Src(null, false); pen.volume = crayon.volume = 0; pen.Play(); crayon.Play(); foreach (var n in new[] { "desk", "dot", "listen", "loop", "child", "bloom", "portrait" }) C(n)?.LoadAudioData(); }
        AudioClip C(string n) { if (n == null) return null; if (!clips.TryGetValue(n, out var c)) { c = Resources.Load<AudioClip>("Audio/" + n); if (!c) Debug.LogError("Missing sound " + n); clips[n] = c; } return c; }
        AudioSource Src(string n, bool loop) { var s = root.gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0; s.clip = C(n); return s; }
        public AudioSource Music(string n, float vol = .5f, float fade = 4, bool loop = true)
        {
            foreach (var t in tracks) if (t.name != n) { t.to = 0; t.speed = 1 / Mathf.Max(.05f, fade); }
            if (n == null) return null; var f = tracks.Find(x => x.name == n && x.s); if (f != null) { f.to = vol; f.speed = 1 / Mathf.Max(.05f, fade); return f.s; }
            var s = Src(n, loop); s.volume = 0; s.Play(); tracks.Add(new Track { s = s, to = vol, speed = 1 / Mathf.Max(.05f, fade), name = n }); return s;
        }
        public void Fx(string n, float vol = .6f, float pitch = 1, float pan = 0) { var s = pool[pi++ % pool.Length]; s.clip = C(n); s.volume = vol * master; s.pitch = pitch; s.panStereo = pan; s.Play(); }
        public void Note(float h, float vol = .35f, float pan = 0) { var sc = major ? Major : Minor; int i = Mathf.Clamp(Mathf.RoundToInt(h * (sc.Length - 1)), 0, sc.Length - 1); if (i == noteI) i = Mathf.Clamp(i + (Random.value < .5f ? 1 : -1), 0, sc.Length - 1); noteI = i; Fx("n_" + sc[i], vol, 1, pan); }
        public void DrawNote(float h, float pan) { if (G.T < noteAt) return; noteAt = G.T + .19f; Note(h, .26f, pan); }
        public void Pen(float speed) { penV = Mathf.Clamp01(speed); }
        public void Tick()
        {
            float dt = G.dt; for (int i = tracks.Count - 1; i >= 0; i--) { var t = tracks[i]; t.s.volume = Mathf.MoveTowards(t.s.volume, t.to * master * duck, t.speed * dt * .6f); if (t.to <= 0 && t.s.volume <= .001f) { Object.Destroy(t.s); tracks.RemoveAt(i); } }
            float v = penV * .33f * master; pen.volume = G.Damp(pen.volume, crayonPen ? 0 : v, 18); crayon.volume = G.Damp(crayon.volume, crayonPen ? v : 0, 18); pen.pitch = .8f + penV * .5f; crayon.pitch = .75f + penV * .45f; penV = 0;
        }
    }
}
