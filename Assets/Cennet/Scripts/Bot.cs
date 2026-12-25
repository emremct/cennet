using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Cennet
{
    /// <summary>Plays the game by itself for tests: Cennet.app/Contents/MacOS/Cennet -batchmode -bot out -chapter 1 -every 5</summary>
    public class Bot : MonoBehaviour
    {
        public static string Arg(string n, string d = null) { if (Application.platform == RuntimePlatform.WebGLPlayer) { var m = System.Text.RegularExpressions.Regex.Match(Application.absoluteURL ?? "", "[?&]" + n.TrimStart('-') + "=([A-Za-z0-9.]+)"); return m.Success ? m.Groups[1].Value : d; } var a = System.Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1]; return d; }
        public static bool Has(string n) => Application.platform == RuntimePlatform.WebGLPlayer ? Arg(n) != null : System.Array.IndexOf(System.Environment.GetCommandLineArgs(), n) >= 0;
        string dir; float every, next, until; RenderTexture rt; Texture2D tex; int n; StreamWriter log; float wall;
        public static Bot Try(GameObject g) { if (Application.platform == RuntimePlatform.WebGLPlayer || !Has("-bot")) return null; var b = g.AddComponent<Bot>(); b.dir = Arg("-bot"); Directory.CreateDirectory(b.dir); return b; }
        void Start()
        {
            G.bot = true; if (Arg("-hand") != null) Hand.Rehearse(Arg("-hand")); every = float.Parse(Arg("-every", "5"), System.Globalization.CultureInfo.InvariantCulture); until = float.Parse(Arg("-until", "2000"), System.Globalization.CultureInfo.InvariantCulture); int fps = int.Parse(Arg("-fps", "30")); Time.captureDeltaTime = 1f / fps; Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0; Application.runInBackground = true;
            var s = Arg("-size", "1280x720").Split('x'); rt = new RenderTexture(int.Parse(s[0]), int.Parse(s[1]), 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); G.rig.cam.targetTexture = rt; log = new StreamWriter(Path.Combine(dir, "log.txt")) { AutoFlush = true }; Application.logMessageReceived += (m, st, t) => { if (t != LogType.Log) log.WriteLine(t + " " + m + "\n" + st); }; wall = Time.realtimeSinceStartup; next = float.Parse(Arg("-from", "0"), System.Globalization.CultureInfo.InvariantCulture);
        }
        public void Note(string s) { log?.WriteLine($"{G.T:0.0} {s}"); }
        void LateUpdate()
        {
            if (G.T >= next) { next += every; Shot($"{G.game.chapterName}_{G.T:0000.0}"); }
            if (G.T > until) Quit("until");
        }
        public void Shot(string name)
        {
            Real.MirrorNow(); G.rig.cam.Render(); var a = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(); RenderTexture.active = a; File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), tex.EncodeToJPG(90)); n++;
        }
        public void Quit(string why) { log.WriteLine($"end {why} game {G.T:0.0}s wall {Time.realtimeSinceStartup - wall:0.0}s shots {n}"); Application.Quit(); }
    }
}
