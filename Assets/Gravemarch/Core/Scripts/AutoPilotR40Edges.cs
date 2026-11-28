#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Watch = System.Diagnostics.Stopwatch;

namespace Gravemarch.Core
{
    // Both proof players use the same campaign flow, capsule, grid and camera.
    [DefaultExecutionOrder(30000)]
    public sealed partial class AutoPilotR40Edges : MonoBehaviour
    {
        static readonly string[] Points = { "N","NE","E","SE","S","SW","W","NW" };
        static readonly CultureInfo CI = CultureInfo.InvariantCulture;
        static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args,name);
            return i >= 0 && i+1 < args.Length ? args[i+1] : null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Install()
        {
            if (Arg("-r40edges") == null && Arg("-r40fields") == null) return;
            var go = new GameObject("R40 edge survey");
            DontDestroyOnLoad(go);
            go.AddComponent<AutoPilotR40Edges>();
        }

        string field, phase, dir;
        Camera cam;
        CameraRig rig;
        Hero hero;
        CharacterController cc;
        NavGrid nav;
        MeshRenderer skirt;
        MeshRenderer[] tall;
        bool titleLoaded, after, photoBoth, failed, finished;
        string stage = "boot";
        double deadline;
        readonly List<double> fieldTimes = new();
        readonly WaitForEndOfFrame endFrame = new();
        readonly List<string> poses = new();
        bool probeClear;
        Color probeColour;

        static void Require(bool ok,string why)
        {
            if (!ok) throw new InvalidOperationException("[Edges] " + why);
        }
        static void Log(FormattableString message) => Debug.Log("[Edges] " + message.ToString(CI));

        void Awake()
        {
            deadline = Time.realtimeSinceStartupAsDouble + 300;
            Application.logMessageReceived += OnLog;
            GameEvents.FlowChanged += OnFlow;
        }
        void OnFlow(FlowState flow)
        {
            // GameState.Flow already reads Title in Boot, before GM.Start clears the campaign.
            // GM publishes Title only after the title scene and its camera have finished loading.
            if (flow == FlowState.Title) titleLoaded = true;
        }
        void OnDestroy()
        {
            GameEvents.FlowChanged -= OnFlow;
            Application.logMessageReceived -= OnLog;
        }
        void OnLog(string message,string stack,LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
            { failed = true; if (type == LogType.Exception) Application.Quit(1); }
        }
        void Update()
        {
            if (!finished && Time.realtimeSinceStartupAsDouble > deadline)
            { finished = true; Debug.LogError($"[Edges] {field} timed out at {stage}, flow={GameState.Flow}"); Application.Quit(1); }
        }
        void LateUpdate()
        {
            if (!probeClear) return;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = probeColour;
        }

        static Color32[] ReadFrame()
        {
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            try { return texture.GetPixels32(); }
            finally { Destroy(texture); }
        }

        IEnumerator Start()
        {
            fieldsSurvey = Arg("-r40fields") != null;
            field = Arg(fieldsSurvey ? "-r40fields" : "-r40edges"); phase = Arg("-edgephase"); after = phase == "after";
            Require(after || phase == "before","use -edgephase before or after");
            dir = Path.GetFullPath(Arg("-autotest") ?? throw new ArgumentException("-autotest"));
            string save = Arg("-savedir") ?? throw new ArgumentException("-savedir");
            string copy = Path.GetFullPath(Environment.CurrentDirectory) + Path.DirectorySeparatorChar;
            string shotRoot = Path.Combine(copy,"docs","shots","round40",fieldsSurvey ? Path.Combine("purge","fields") : "edges");
            Require(dir.StartsWith(shotRoot + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase) && Path.GetFullPath(save).StartsWith(Path.Combine(copy,"Logs",fieldsSurvey ? "r40_purge_fields" : "r40_edges") +
                Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase),"expected the lane's edge proof and persistent save directories");
            Directory.CreateDirectory(dir);
            photoBoth = field == "PaleKeep" || field == "ColdHarrow" || field == "RedwaterGate";
            // Take over the stock test before it sends any requests or captures menu frames.
            while (!GM.I || !AutoPilot.I) yield return null;
            AutoPilot.I.StopAllCoroutines(); AutoPilot.I.enabled = false;
            stage = "title load";
            while (!titleLoaded) yield return null;
            Require(GameState.Flow == FlowState.Title && GM.I.QuickReady,"expected the loaded title");
            GameRequests.StartNewGame();
            Require(GameState.Flow == FlowState.CreateHero && GameState.HeroDraft != null,"hero creation did not open");
            stage = "campaign map load";
            GameRequests.ConfirmHero(GameState.HeroDraft);
            while (GameState.Flow != FlowState.ConquestMap || !GM.I.QuickReady) yield return null;
            string province = fieldsSurvey && field=="GallowsHeath" ? "brandholt" : "cold_harrow";
            var campaign = GM.I.campaign;
            Require(campaign?.Find(province) != null,"campaign map is missing "+province);
            Log($"map ready {field} provinces={campaign.provinces.Count} template={province}");
            stage = "battle load";
            Battle.Quiet = true;
            string mode = field switch { "PaleKeep" => "Boss", "CinderSeat" or "KeepTerrace" => "Arena",
                "ColdHarrow" or "GallowsHeath" or "VesperAbbey" => "Hold", _ => "March" };
            GM.I.QuickPlay(province,"Battle_"+field,mode,null,0,0,40,1);
            while (GameState.Flow != FlowState.Battle || !Battle.I || !Hero.I || Battle.I.nav == null) yield return null;
            yield return null;
            Require(Screen.width == 1920 && Screen.height == 1080,"expected a 1920x1080 framebuffer");
            var scene = SceneManager.GetActiveScene();
            Require(scene.name == "Battle_"+field,"loaded "+scene.name);
            hero = Hero.I; rig = CameraRig.I; cam = GM.I.cam; cc = hero.GetComponent<CharacterController>();
            nav = Battle.I.nav;
            var edge = scene.GetRootGameObjects().SingleOrDefault(o => o.name == "R40_Edge");
            Require((edge != null) == (fieldsSurvey || after),"edge root does not match requested phase");
            Log($"battle ready {field} scene={scene.name} walkable={nav.Walkable}");
            stage = "edge survey";
            if (edge)
            {
                skirt = edge.transform.Find("Skirt").GetComponent<MeshRenderer>();
                Require((cam.cullingMask & (1 << skirt.gameObject.layer)) != 0,"camera excludes skirt layer");
            }
            tall = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<MeshRenderer>())
                .Where(r => r.enabled && r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly &&
                    r.bounds.size.y > (fieldsSurvey ? .1f : 8f) && r.bounds.size.x < 100 && r.bounds.size.z < 100).ToArray();
            hero.autopilot = true; hero.intent.Clear();
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Time.captureFramerate = 0;
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
            var marks = FindAnyObjectByType<BattleMarkers>();
            if (fieldsSurvey)
            {
                yield return SurveyFields(marks);
                yield break;
            }
            var stations = Stations(marks);
            string poseFile = Path.Combine(dir,"poses.csv");
            var views = new List<string>();
            string[] baselineViews = null;
            if (after)
            {
                string baseline = Arg("-edgeposes") ?? throw new ArgumentException("-edgeposes");
                var lines = File.ReadAllLines(baseline);
                baselineViews = File.ReadAllLines(Path.Combine(Path.GetDirectoryName(baseline),"views.csv"));
                Require(baselineViews.Length == (photoBoth ? 16 : 8),"incomplete baseline camera poses");
                Require(lines.Length == 9 && lines[0].Split(',')[0] == field,"incorrect baseline walk survey");
                int oldCount = int.Parse(lines[0].Split(',')[1],CI);
                Log($"walk {field} before={oldCount} after={nav.Walkable}");
                if (oldCount != nav.Walkable) failed = true;
                for (int i=0; i<8; i++)
                {
                    var c = lines[i+1].Split(',');
                    var old = new Vector3(float.Parse(c[1],CI),float.Parse(c[2],CI),float.Parse(c[3],CI));
                    Require(c[0] == Points[i] && nav.IsWalk(old) && AtPlayerEdge(marks,old,i),"baseline edge cell unavailable at "+Points[i]);
                    stations[i] = old;
                }
            }
            poses.Add($"{field},{nav.Walkable}");
            float startDistance = rig.highDistMin;
            Require(Mathf.Abs(rig.highDistMax-22f) < .01f,"unexpected maximum camera distance");
            for (int i=0; i<stations.Length; i++)
            {
                var feet = stations[i];
                poses.Add(FormattableString.Invariant($"{Points[i]},{feet.x:R},{feet.y:R},{feet.z:R}"));
                float yaw = i*45f;
                hero.intent.Clear(); cc.enabled = false;
                hero.transform.SetPositionAndRotation(feet+Vector3.up*.08f,Quaternion.Euler(0,yaw,0));
                cc.enabled = true; Physics.SyncTransforms(); cc.Move(Vector3.down*.23f);
                rig.SnapBehindTarget(); rig.SetZoom(1,true);
                foreach (float distance in photoBoth ? new[]{22f,startDistance} : new[]{22f})
                {
                    rig.highDistMin = rig.highDistMax = distance;
                    double until = Time.realtimeSinceStartupAsDouble + 4.4;
                    do { rig.yaw = yaw; rig.pitch = 14f; yield return null; } while (Time.realtimeSinceStartupAsDouble < until);
                    var forward = Quaternion.Euler(0,yaw,0)*Vector3.forward;
                    var focus = hero.transform.position+Vector3.up-forward*1.2f;
                    float actual = Vector3.Distance(cam.transform.position,focus);
                    Require(Mathf.Abs(actual-distance) < .15f && Mathf.Abs(Mathf.DeltaAngle(cam.transform.eulerAngles.y,yaw)) < .5f &&
                        Mathf.Abs(cam.fieldOfView-40f)<.2f && Vector3.Distance(hero.transform.position,feet)<.55f,
                        $"incorrect camera or capsule pose {field}/{Points[i]} (distance {actual:F2})");
                    string view = Points[i]+"_"+distance.ToString("0",CI)+"m";
                    Vector3 eye = cam.transform.position, feetNow = hero.transform.position, angles = cam.transform.eulerAngles;
                    if (after)
                    {
                        var row = baselineViews[views.Count].Split(',');
                        float N(int col) => float.Parse(row[col],CI);
                        Require(row[0] == view && Vector3.Distance(eye,new Vector3(N(1),N(2),N(3))) < .15f &&
                            Vector3.Distance(feetNow,new Vector3(N(4),N(5),N(6))) < .15f &&
                            Mathf.Abs(Mathf.DeltaAngle(angles.x,N(7))) < .2f && Mathf.Abs(Mathf.DeltaAngle(angles.y,N(8))) < .2f,
                            "camera or feet diverged from round 39 at "+view);
                    }
                    views.Add(FormattableString.Invariant($"{view},{eye.x:R},{eye.y:R},{eye.z:R},{feetNow.x:R},{feetNow.y:R},{feetNow.z:R},{angles.x:R},{angles.y:R}"));
                    if (distance == 22)
                    {
                        // No readback, timers, console logging or PNG encoding in this interval.
                        yield return null;
                        long previous = Watch.GetTimestamp();
                        var samples = new double[96];
                        for (int j=0; j<samples.Length; j++)
                        {
                            yield return null;
                            long now = Watch.GetTimestamp();
                            samples[j] = (now-previous)*1000d/Watch.Frequency;
                            previous = now;
                        }
                        fieldTimes.AddRange(samples); Array.Sort(samples);
                        Log($"timing {field} {Points[i]} frames=96 p50={samples[47]:F3} p95={samples[91]:F3} ms");
                    }
                    if (after || photoBoth)
                        yield return Capture(Points[i],distance,actual);
                }
            }
            File.WriteAllLines(poseFile,poses);
            File.WriteAllLines(Path.Combine(dir,"views.csv"),views);
            fieldTimes.Sort();
            Log($"time {field} phase={phase} frames={fieldTimes.Count} p50={fieldTimes[(fieldTimes.Count-1)/2]:F3} p95={fieldTimes[(int)Math.Ceiling(.95*fieldTimes.Count)-1]:F3} ms");
            finished = true;
            Log($"survey {field} phase={phase} {(failed ? "FAIL" : "PASS")}");
            Application.Quit(failed ? 1 : 0);
        }

        bool InCourt(BattleMarkers marks,Vector3 p)
        {
            // The player-only stair wards are deliberately absent from the horde grid.
            if (marks.kind != "Arena" && marks.kind != "Boss") return true;
            var off = p-marks.centre; var h = marks.halfExtents;
            float cut = field == "CinderSeat" ? 8f : 5f;
            return Mathf.Abs(off.x) < h.x-.7f && Mathf.Abs(off.z) < h.y-.7f &&
                Mathf.Abs(off.x)+Mathf.Abs(off.z) < h.x+h.y-cut-1f;
        }
        static Vector3 Neighbour(int point)
        {
            var step = Quaternion.Euler(0,point*45,0)*Vector3.forward;
            return new Vector3(Mathf.RoundToInt(step.x),0,Mathf.RoundToInt(step.z));
        }
        bool AtPlayerEdge(BattleMarkers marks,Vector3 cell,int point)
        {
            var next = cell+Neighbour(point)*NavGrid.Cell;
            return InCourt(marks,cell) && (!InCourt(marks,next) || !nav.IsWalk(next));
        }
        Vector3[] Stations(BattleMarkers marks)
        {
            var cells = Enumerable.Range(0,nav.w*nav.h).Where(nav.IsWalk).Select(nav.Centre).Where(c => InCourt(marks,c)).ToArray();
            Require(cells.Length >= 60,"missing flooded walk grid");
            var bounds = new Bounds(cells[0],Vector3.zero);
            foreach (var cell in cells) bounds.Encapsulate(cell);
            var result = new Vector3[8];
            for (int i=0; i<8; i++)
            {
                var anchor = bounds.center + Vector3.Scale(bounds.extents,Neighbour(i));
                result[i] = cells.Where(c => AtPlayerEdge(marks,c,i))
                    .OrderBy(c => (new Vector2(c.x-anchor.x,c.z-anchor.z)).sqrMagnitude).ThenBy(c => c.z).ThenBy(c => c.x).First();
            }
            Require(result.Distinct().Count() == 8,"eight distinct edge cells required");
            return result;
        }

        IEnumerator Capture(string point,float distance,float actual)
        {
            string tag = point+"_"+distance.ToString("0",CI)+"m";
            yield return endFrame;
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            Require(image && image.width == 1920 && image.height == 1080,"framebuffer capture failed");
            File.WriteAllBytes(Path.Combine(dir,tag+".png"),image.EncodeToPNG());
            var pixels = image.GetPixels32(); Destroy(image);
            var colour = cam.backgroundColor;
            if (after)
            {
                Require(cam.clearFlags == CameraClearFlags.SolidColor && RenderSettings.fog &&
                    RenderSettings.fogMode == FogMode.Linear && colour == RenderSettings.fogColor &&
                    Mathf.Abs(RenderSettings.fogStartDistance-38)<.01f && Mathf.Abs(RenderSettings.fogEndDistance-85)<.01f,
                    "camera clear and linear fog diverged");
            }
            // Calibrate through the same camera, colour space, tone mapper and vignette. A direct
            // comparison with Color32(camera.backgroundColor) misses post-processed clear pixels.
            var clear = cam.clearFlags; int mask = cam.cullingMask;
            Color32[] reference, dark, bright;
            float clock = Time.timeScale;
            try
            {
                Time.timeScale = 0; rig.enabled = false;
                cam.cullingMask = 0; probeClear = true; probeColour = colour;
                yield return endFrame;
                reference = ReadFrame();
                // The old skybox can be a different colour from the camera clear. With the actual
                // geometry back on, two contrasting clears expose holes even through colour grading.
                cam.cullingMask = mask; probeColour = Color.black;
                yield return endFrame;
                dark = ReadFrame();
                probeColour = new Color(.1f,.9f,.85f);
                yield return endFrame;
                bright = ReadFrame();
            }
            finally
            {
                probeClear = false; cam.cullingMask = mask; cam.clearFlags = clear; cam.backgroundColor = colour;
                rig.enabled = true; Time.timeScale = clock;
            }
            int count=0, top=0, holes=0, topHoles=0;
            const int width=1920,height=1080,rows=108;
            for (int i=0; i<pixels.Length; i++)
            {
                var a=pixels[i]; var b=reference[i];
                if (bright[i].g-dark[i].g>50 && bright[i].b-dark[i].b>45)
                { holes++; if (i >= width*(height-rows)) topHoles++; }
                if (Math.Abs(a.r-b.r)>2 || Math.Abs(a.g-b.g)>2 || Math.Abs(a.b-b.b)>2) continue;
                count++; if (i >= width*(height-rows)) top++;
            }
            float flat = count*100f/pixels.Length, upper = top*100f/(width*rows);
            float uncovered = holes*100f/pixels.Length, openTop = topHoles*100f/(width*rows);
            int tips=0, missed=0;
            if (after)
            {
                var bed = skirt.bounds;
                // The four corners bound the complete frustum footprint on the lowest skirt plane.
                // Every visible prop-top ray must continue beyond its tip onto that same ground.
                bool Backed(Ray ray,Vector3 tip)
                {
                    if (ray.direction.y >= 0) return false;
                    float t = (bed.min.y-ray.origin.y)/ray.direction.y;
                    var intercept = ray.GetPoint(t);
                    return t >= Vector3.Dot(tip-ray.origin,ray.direction)-.05f &&
                        intercept.x>bed.min.x && intercept.x<bed.max.x && intercept.z>bed.min.z && intercept.z<bed.max.z &&
                        (!fieldsSurvey || Vector2.Distance(new Vector2(intercept.x,intercept.z),new Vector2(bed.center.x,bed.center.z)) < bed.extents.x-.2f) &&
                        cam.WorldToViewportPoint(intercept).z < cam.farClipPlane;
                }
                foreach (float u in new[]{0f,1f})
                foreach (float v in new[]{0f,1f})
                    if (!Backed(cam.ViewportPointToRay(new Vector3(u,v)),cam.transform.position)) missed++;
                foreach (var r in tall)
                {
                    var b = r.bounds;
                    for (int k=0; k<5; k++)
                    {
                        var tip = new Vector3(k==4 ? b.center.x : (k&1)==0 ? b.min.x : b.max.x,b.max.y,
                            k==4 ? b.center.z : (k&2)==0 ? b.min.z : b.max.z);
                        var screen=cam.WorldToViewportPoint(tip);
                        if (screen.z<=0 || screen.x<0 || screen.x>1 || screen.y<0 || screen.y>1) continue;
                        tips++;
                        if (!Backed(cam.ViewportPointToRay(screen),tip)) missed++;
                    }
                }
            }
            Log($"{field} {(fieldsSurvey ? point : tag)} flat={flat:F4}% top={upper:F4}% uncovered={uncovered:F4}% uncoveredTop={openTop:F4}% tips={tips} rayMiss={missed} distance={actual:F3} feet={hero.transform.position:F2} camera={cam.transform.position:F2}");
            if (after && (flat>=.5f || upper>=.5f || uncovered>=.5f || openTop>=.5f || missed!=0)) failed=true;
        }
    }
}
#endif
