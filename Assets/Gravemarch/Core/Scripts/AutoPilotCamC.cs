#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using Watch = System.Diagnostics.Stopwatch;

namespace Gravemarch.Core
{
    // Camera C horizon audit (5 Dec, roadmap "Camera C dressing"): -camc all (or Field,Field,...) -camcphase before|after
    // -autotest DIR -savedir DIR. One player visits every battlefield by quick play, puts the hero at the arena middle,
    // finds the yaw with the most sky in a camera C frame (default distance 16 m, pitch 37.5, FOV 58) and saves
    // <Field>_<phase>.png there, plus <Field>_<phase>_rim.png with the hero at the walkable edge looking out the same way.
    // Logs sky share, uncovered share at the top band, frame times and a final exception count. Proof only.
    [DefaultExecutionOrder(30000)]
    public sealed class AutoPilotCamC : MonoBehaviour
    {
        static readonly CultureInfo CI = CultureInfo.InvariantCulture;
        static readonly string[] All = { "Cinderwick","Rimewatch","Blackfen","VesperAbbey","RedwaterFord","RedwaterGate",
            "ColdHarrow","GallowsHeath","CinderSeat","KeepTerrace","PaleKeep","Scorchmoor","Ironmaw","Thornwald","ChainedRing" };
        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Install()
        {
            if (Arg("-camc") == null) return;
            var go = new GameObject("CamC horizon audit");
            DontDestroyOnLoad(go);
            go.AddComponent<AutoPilotCamC>();
        }

        int errors, exceptions;
        bool titleLoaded, probeClear;
        Color probeColour;
        Camera cam;
        string dir, phase;
        readonly WaitForEndOfFrame endFrame = new();
        static void Log(FormattableString m) => Debug.Log("[CamC] " + m.ToString(CI));

        void Awake()
        {
            Application.logMessageReceived += OnLog;
            GameEvents.FlowChanged += f => { if (f == FlowState.Title) titleLoaded = true; };
        }
        void OnDestroy() => Application.logMessageReceived -= OnLog;
        void OnLog(string m, string s, LogType t)
        {
            if (t == LogType.Exception) exceptions++;
            else if (t == LogType.Error || t == LogType.Assert) errors++;
        }
        void LateUpdate()
        {
            if (!probeClear || !cam) return;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = probeColour;
        }

        static readonly FieldInfo FarF = typeof(CameraRig).GetField("far", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly FieldInfo FarT = typeof(CameraRig).GetField("farTarget", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly FieldInfo HighD = typeof(CameraRig).GetField("highD", BindingFlags.Instance | BindingFlags.NonPublic);

        IEnumerator Start()
        {
            double t0 = Time.realtimeSinceStartupAsDouble;
            phase = Arg("-camcphase") ?? "before";
            dir = Path.GetFullPath(Arg("-autotest") ?? throw new ArgumentException("-autotest"));
            if (Arg("-savedir") == null) throw new ArgumentException("-savedir");
            Directory.CreateDirectory(dir);
            var list = Arg("-camc") == "all" ? All : Arg("-camc").Split(',', StringSplitOptions.RemoveEmptyEntries);
            while (!GM.I || !AutoPilot.I) yield return null;
            AutoPilot.I.StopAllCoroutines(); AutoPilot.I.enabled = false;
            while (!titleLoaded) yield return null;
            while (!GM.I.QuickReady) yield return null;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            foreach (var field in list)
            {
                Battle.Quiet = true; Hero.ClipInvulnerable = true;
                string mode = field == "PaleKeep" ? "Boss" : "Arena";
                GM.I.QuickPlay("cold_harrow", "Battle_" + field, mode, null, 40, 1);
                double until = Time.realtimeSinceStartupAsDouble + 120;
                while ((GameState.Flow != FlowState.Battle || !Battle.I || !Hero.I || Battle.I.nav == null) && Time.realtimeSinceStartupAsDouble < until) yield return null;
                if (GameState.Flow != FlowState.Battle) { Debug.LogError($"[CamC] {field} did not load"); continue; }
                yield return new WaitForSecondsRealtime(1.5f);
                yield return Field(field);
                GameRequests.Pause(); yield return null;
                GameRequests.QuitToTitle();
                until = Time.realtimeSinceStartupAsDouble + 90;
                while (!(GameState.Flow == FlowState.Title && GM.I.QuickReady) && Time.realtimeSinceStartupAsDouble < until) yield return null;
                yield return new WaitForSecondsRealtime(0.5f);
            }
            // -camcfight Field: one real bot battle there afterwards (AutoPilot's own Fight loop: the hero's autopilot and its card picks)
            if (Arg("-camcfight") is string fight)
            {
                Battle.Quiet = false; Hero.ClipInvulnerable = false;
                GM.I.QuickPlay("cold_harrow", "Battle_" + fight, fight == "PaleKeep" ? "Boss" : "Arena", null, 40, 1);
                double until = Time.realtimeSinceStartupAsDouble + 120;
                while ((GameState.Flow != FlowState.Battle || !Battle.I || !Hero.I) && Time.realtimeSinceStartupAsDouble < until) yield return null;
                if (GameState.Flow != FlowState.Battle) Debug.LogError($"[CamC] fight {fight} did not load");
                else
                {
                    Log($"fight {fight} start scene={SceneManager.GetActiveScene().name}");
                    var run = (IEnumerator)typeof(AutoPilot).GetMethod("Fight", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(AutoPilot.I, null);
                    yield return run;
                    var r = GM.I.LastResult;
                    Log($"fight {fight} end flow={GameState.Flow} won={r?.won} kills={r?.kills} seconds={r?.time:F0} heroDead={(Hero.I ? Hero.I.Dead : false)}");
                }
            }
            Log($"done phase={phase} fields={list.Length} exceptions={exceptions} errors={errors} seconds={Time.realtimeSinceStartupAsDouble - t0:F0}");
            Application.Quit(exceptions > 0 ? 1 : 0);
        }

        IEnumerator Field(string field)
        {
            var scene = SceneManager.GetActiveScene();
            var hero = Hero.I; var rig = CameraRig.I; cam = GM.I.cam;
            var cc = hero.GetComponent<CharacterController>();
            var nav = Battle.I.nav;
            var marks = FindAnyObjectByType<BattleMarkers>();
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
            hero.autopilot = true; hero.intent.Clear();
            var cells = Enumerable.Range(0, nav.w * nav.h).Where(nav.IsWalk).Select(nav.Centre).ToArray();
            Vector3 centre = marks ? marks.centre : cells.Aggregate(Vector3.zero, (a, b) => a + b) / cells.Length;
            Vector3 mid = cells.OrderBy(c => (new Vector2(c.x - centre.x, c.z - centre.z)).sqrMagnitude).First();

            float bestYaw = 0, bestSky = -1; var skies = new List<string>();
            for (int i = 0; i < 12; i++)
            {
                float yaw = i * 30f;
                yield return Pose(hero, cc, rig, mid, yaw, 0.6f);
                yield return endFrame;
                var full = ScreenCapture.CaptureScreenshotAsTexture();
                float v = Void(full);
                Thumb(full, Path.Combine(dir, "sweep", $"{field}_{phase}_{yaw:000}.jpg"));
                Destroy(full);
                yield return Sky(r => skies.Add($"{yaw:0}:sky{r.sky:F1}/void{v:F1}"));
                if (v > bestSky) { bestSky = v; bestYaw = yaw; }
            }
            var forced = (Arg("-camcyaws") ?? "").Split(',').Select(x => x.Split(':')).FirstOrDefault(x => x.Length == 2 && x[0] == field);
            if (forced != null) bestYaw = float.Parse(forced[1], CI);
            Log($"{field} {phase} sky% by yaw {string.Join(" ", skies)} -> worst (most top-band void) yaw {bestYaw:0}");
            yield return Pose(hero, cc, rig, mid, bestYaw, 2.5f);
            yield return Times(field, "horizon");
            yield return Shot(field, "", rig);
            // rim: the walkable cell farthest from the middle within 15 degrees of that heading, 2 m back in
            var fwd = Quaternion.Euler(0, bestYaw, 0) * Vector3.forward;
            var rim = cells.Where(c => { var d = c - mid; d.y = 0; return d.sqrMagnitude > 4 && Vector3.Angle(d, fwd) < 15f; })
                .OrderByDescending(c => Vector3.Dot(c - mid, fwd)).FirstOrDefault();
            if (rim == Vector3.zero) rim = mid;
            var back = cells.OrderBy(c => (c - (rim - fwd * 2f)).sqrMagnitude).First();
            yield return Pose(hero, cc, rig, back, bestYaw, 2.5f);
            yield return Shot(field, "_rim", rig);
            Log($"{field} {phase} scene={scene.name} skybox={(RenderSettings.skybox ? RenderSettings.skybox.name : "none")} fog={RenderSettings.fog}/{RenderSettings.fogMode}/{RenderSettings.fogDensity:F4}/{RenderSettings.fogStartDistance:F0}-{RenderSettings.fogEndDistance:F0} colour={RenderSettings.fogColor} far={cam.farClipPlane:F0} mid={mid:F1} rim={back:F1}");
        }

        IEnumerator Pose(Hero hero, CharacterController cc, CameraRig rig, Vector3 feet, float yaw, float hold)
        {
            hero.intent.Clear(); cc.enabled = false;
            hero.transform.SetPositionAndRotation(feet + Vector3.up * .08f, Quaternion.Euler(0, yaw, 0));
            cc.enabled = true; Physics.SyncTransforms(); cc.Move(Vector3.down * .23f);
            rig.SnapBehindTarget(); rig.SetZoom(1, true);
            FarF?.SetValue(rig, 0.5f); FarT?.SetValue(rig, 0.5f); HighD?.SetValue(rig, 16f);
            double until = Time.realtimeSinceStartupAsDouble + hold;
            do { rig.yaw = yaw; rig.highYaw = yaw; rig.pitch = 14f; hero.intent.Clear(); yield return null; }
            while (Time.realtimeSinceStartupAsDouble < until);
        }

        // share of the top fifth of the frame that is near-black (unlit void, bare skybox seam or a hole past the rim)
        static float Void(Texture2D t)
        {
            var px = t.GetPixels32(); int w = t.width, h = t.height, from = w * (h - h / 5), dark = 0;
            for (int i = from; i < px.Length; i++) if (px[i].r + px[i].g + px[i].b < 36) dark++;
            return dark * 100f / (px.Length - from);
        }
        static void Thumb(Texture2D t, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var rt = RenderTexture.GetTemporary(480, 270); Graphics.Blit(t, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var small = new Texture2D(480, 270, TextureFormat.RGB24, false); small.ReadPixels(new Rect(0, 0, 480, 270), 0, 0); small.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(path, small.EncodeToJPG(80)); Destroy(small);
        }

        static Color32[] ReadFrame()
        {
            var t = ScreenCapture.CaptureScreenshotAsTexture();
            try { return t.GetPixels32(); } finally { Destroy(t); }
        }

        struct SkyR { public float sky, top; }
        IEnumerator Sky(Action<SkyR> done)
        {
            Color32[] dark, bright;
            var clear = cam.clearFlags; var colour = cam.backgroundColor;
            try
            {
                probeClear = true; probeColour = Color.black;
                yield return endFrame; dark = ReadFrame();
                probeColour = new Color(.1f, .9f, .85f);
                yield return endFrame; bright = ReadFrame();
            }
            finally { probeClear = false; cam.clearFlags = clear; cam.backgroundColor = colour; }
            int n = dark.Length, w = Screen.width, rows = Screen.height / 10, holes = 0, top = 0;
            for (int i = 0; i < n; i++)
                if (bright[i].g - dark[i].g > 50 && bright[i].b - dark[i].b > 45) { holes++; if (i >= w * (Screen.height - rows)) top++; }
            done(new SkyR { sky = holes * 100f / n, top = top * 100f / (w * rows) });
        }

        IEnumerator Times(string field, string tag)
        {
            yield return null;
            long prev = Watch.GetTimestamp(); var s = new double[90];
            for (int j = 0; j < s.Length; j++) { yield return null; long now = Watch.GetTimestamp(); s[j] = (now - prev) * 1000d / Watch.Frequency; prev = now; }
            Array.Sort(s);
            Log($"{field} {phase} timing {tag} frames=90 p50={s[44]:F2} p95={s[85]:F2} ms");
        }

        IEnumerator Shot(string field, string tag, CameraRig rig)
        {
            yield return endFrame;
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir, $"{field}_{phase}{tag}.png"), image.EncodeToPNG());
            Destroy(image);
            SkyR r = default; yield return Sky(x => r = x);
            Log($"{field} {phase}{tag} sky={r.sky:F1}% skyTop={r.top:F1}% camera={cam.transform.position:F1} pitch={cam.transform.eulerAngles.x:F1} fov={cam.fieldOfView:F1} dist={Vector3.Distance(cam.transform.position, Hero.I.transform.position):F1}");
        }
    }
}
#endif
