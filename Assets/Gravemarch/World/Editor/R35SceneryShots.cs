using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Gravemarch.Core;
using Gravemarch.CoreEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    public static partial class R35SceneryShots
    {
        const string Prefix = "[R35SceneryShots] ";
        const string Title = "Title_WightGate";
        const int Width = 1600, Height = 900;
        const float SampleTime = 6f;
        static string coldProbe;

        // XZ in metres. Mid is the observer's foot, towards a nearby, identifiable piece of the landmark.
        // Centre on a March is the middle road waypoint. Vesper's default Hold is centred on the landing.
        sealed class Field
        {
            public readonly string scene;
            public readonly Vector3 mid, landmark, centre;
            public Field(string name, float x, float z, float lx, float lz, float cx, float cz)
            {
                scene = "Battle_" + name;
                mid = new Vector3(x, 0, z);
                landmark = new Vector3(lx, 0, lz);
                centre = new Vector3(cx, 0, cz);
            }
        }

        static readonly Field[] Fields =
        {
            new Field("ColdHarrow", 1, -8, 0, 0, 0, 0),
            new Field("GallowsHeath", -5, -3, 0, 4, 0, 0),
            new Field("VesperAbbey", 0, 6, 6.96f, 11.70f, 0, 0),
            new Field("Blackfen", -19, 76, -28.5f, 83, -4, 104),
            new Field("Cinderwick", 17, 80, 25.5f, 82, 2, 108),
            new Field("Rimewatch", 28, 67, 24, 79.5f, 10, 96),
            new Field("PaleKeep", 0, 10, 0, 19.5f, 0, 0),
            new Field("KeepTerrace", 0, 12, 0, 22.5f, 0, 0)
        };

        public static void RenderBefore() => Render("before");
        public static void RenderPass1() => Render("pass1");
        public static void RenderPass2() => Render("pass2");
        public static void RenderPass3() => Render("pass3");
        public static void RenderPass4() => Render("pass4");
        public static void RenderPass5() => Render("pass5");
        public static void RenderPass6() => Render("pass6");
        public static void RenderPass7() => Render("pass7");
        public static void RenderPass8() => Render("pass8");

        public static void LanePlayer() => BuildLanePlayer("Builds/Player_r35_scenery/Gravemarch.exe");

        internal static void BuildLanePlayer(string destination)
        {
            var build=typeof(GMCoreBuild).GetMethod("BuildExe",BindingFlags.NonPublic|BindingFlags.Static,
                null,new[]{typeof(bool),typeof(string)},null);
            if(build==null) throw new MissingMethodException(typeof(GMCoreBuild).FullName,"BuildExe(bool,string)");
            build.Invoke(null,new object[]{false,destination});
        }

        static bool CheckForbiddenHues(string tag) => tag=="pass6" || tag=="pass7" || tag=="pass8";

        static string RawDirectory(string tag,bool ground)
        {
            var relative = Path.Combine("docs", "shots", ground ? "round36" : "round35", ground ? "ground" : "scenery", tag, "raw");
            return OutputDirectory(relative,ground ? "2026-11-26" : "2026-11-25");
        }

        internal static string OutputDirectory(string relative,string date)
        {
            var raw = Path.GetFullPath(Path.Combine(Application.dataPath, "..", relative));
            var target = Path.GetFullPath(Path.Combine(@"D:\Codex\outputs",date,"Gravemarch",relative));
            Directory.CreateDirectory(Path.GetDirectoryName(raw));
            Directory.CreateDirectory(target);
            // The existing player/ captures are siblings. Link only our raw/ leaf, including on retries.
            const string link = @"$ErrorActionPreference='Stop'
if (!(Test-Path -LiteralPath $env:R35_RAW)) { New-Item -ItemType Junction -Path $env:R35_RAW -Target $env:R35_DISK | Out-Null }
$item = Get-Item -LiteralPath $env:R35_RAW -Force
if ($item.LinkType -ne 'Junction' -or [IO.Path]::GetFullPath([string]($item.Target | Select-Object -First 1)) -ne $env:R35_DISK) {
    throw ('Expected the raw capture junction at ' + $env:R35_RAW + ' pointing to ' + $env:R35_DISK)
}";
            var ps = new System.Diagnostics.ProcessStartInfo("powershell.exe",
                "-NoProfile -NonInteractive -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(link)))
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
            ps.EnvironmentVariables["R35_RAW"] = raw;
            ps.EnvironmentVariables["R35_DISK"] = target;
            using var child = System.Diagnostics.Process.Start(ps);
            var error = child.StandardError.ReadToEnd();
            child.WaitForExit();
            if (child.ExitCode != 0) throw new IOException("Cannot prepare " + raw + ". " + error);
            return raw;
        }

        internal static void RenderGround(string tag) => Render(tag,true);
        static bool CheckGroundCanopy(string tag) => tag=="pass2" || tag=="pass3" || tag=="pass4";

        static void Render(string tag,bool ground=false)
        {
            if (!Application.isBatchMode) throw new InvalidOperationException(Prefix + "Run with -batchmode -executeMethod.");
            var dir = RawDirectory(tag,ground);
            var selected=ground ? Fields.Where(f=>f.scene=="Battle_VesperAbbey" || f.scene=="Battle_Cinderwick").ToArray()
                                : Fields.Concat(new Field[] { null }).ToArray();
            string groundBaseline=ground ? Path.GetFullPath(Path.Combine(Application.dataPath,"..","docs","shots","round35","scenery","pass8","raw")) : null;
            int oldQuality = QualitySettings.GetQualityLevel();
            var oldRandom = UnityEngine.Random.state;
            var oldAsync = ShaderUtil.allowAsyncCompilation;
            var oldRT = RenderTexture.active;
            bool ignoreHero = Physics.GetIgnoreLayerCollision(CameraOccluders.CameraWallLayer, 8);
            bool ignoreEnemy = Physics.GetIgnoreLayerCollision(CameraOccluders.CameraWallLayer, 9);
            int failures = 0;
            var colourRows = !ground && (tag=="pass5" || CheckForbiddenHues(tag)) ? new Dictionary<string,ViewColours>() : null;
            var sceneCounts=new Dictionary<string,SceneCounts>();
            using var stats = new StreamWriter(Path.Combine(dir, "stats.txt"), false) { AutoFlush = true };
            try
            {
                int pc = Array.IndexOf(QualitySettings.names, "PC"); // Standalone default in QualitySettings.asset
                if (pc < 0) throw new InvalidOperationException("Missing Windows PC quality level.");
                // This lane starts at Vesper immediately after importing large texture maps.
                // Compile the wind and terrain variants synchronously from the first scene load.
                if (ground && CheckGroundCanopy(tag)) ShaderUtil.allowAsyncCompilation=false;
                if (pc != oldQuality) QualitySettings.SetQualityLevel(pc, true);
                var urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
                if (!urp || !urp.supportsHDR) throw new InvalidOperationException("Expected the HDR Windows URP asset.");
                stats.WriteLine($"{tag} | {Application.unityVersion} | {SystemInfo.graphicsDeviceType} | {Width}x{Height} | PC {AssetDatabase.GetAssetPath(urp)}");
                stats.WriteLine($"Default renderer {urp.scriptableRenderer.GetType().Name}, HDR {urp.supportsHDR}, MSAA {urp.msaaSampleCount}, scale {urp.renderScale}, shadows {urp.shadowDistance} m / {urp.shadowCascadeCount} cascades");
                stats.WriteLine("PNG metrics: Y = mean linear Rec.709 luminance; S = mean HSV saturation on encoded sRGB (black = 0); near-grey = % of all pixels with S < 0.15. Dominant hue = largest of 12 fixed 30-degree bins divided by all pixels with S > 0.25 and V > 0.08. Eligible = % of the frame included in that histogram. Bin upper bounds are exclusive.");
                stats.WriteLine("Near-white means all three saved sRGB channels >= 235. The floor check counts those pixels that lose at least half their luminance when the visible ground, paving, dais and runner are drawn black. Bloom can affect edge pixels.");
                if (!string.IsNullOrEmpty(coldProbe)) stats.WriteLine(coldProbe);
                foreach (var field in selected)
                {
                    var name = field == null ? Title : field.scene;
                    var meshes = new List<Mesh>();
                    try
                    {
                        Debug.Log(Prefix + tag + " " + name);
                        var scene = EditorSceneManager.OpenScene(WorldKit.SceneDir + name + ".unity", OpenSceneMode.Single);
                        sceneCounts[name]=RecordScene(scene, stats);
                        var cam = MakeCamera();
                        var shadows = new FixedTimePass(RenderPassEvent.BeforeRenderingShadows);
                        var surfaces = new FixedTimePass(RenderPassEvent.BeforeRenderingPrePasses);
                        void PinTime(ScriptableRenderContext context, Camera rendering)
                        {
                            if (rendering != cam) return;
                            var renderer = cam.GetUniversalAdditionalCameraData().scriptableRenderer;
                            renderer.EnqueuePass(shadows);
                            renderer.EnqueuePass(surfaces);
                        }
                        RenderPipelineManager.beginCameraRendering += PinTime;
                        try
                        {
                            if (field == null) TitleViews(cam, dir, urp, stats, colourRows);
                            else BattleViews(field, cam, meshes, dir, urp, stats, colourRows,groundBaseline);
                        }
                        finally { RenderPipelineManager.beginCameraRendering -= PinTime; }
                        stats.WriteLine("OK " + name);
                    }
                    catch (Exception e)
                    {
                        failures++;
                        stats.WriteLine("FAILED " + name + " " + e);
                        Debug.LogError(Prefix + name + " " + e);
                    }
                    finally
                    {
                        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                        foreach (var mesh in meshes) if (mesh) Object.DestroyImmediate(mesh);
                        EditorUtility.UnloadUnusedAssetsImmediate();
                    }
                }
            }
            finally
            {
                RenderTexture.active = oldRT;
                if (QualitySettings.GetQualityLevel() != oldQuality) QualitySettings.SetQualityLevel(oldQuality, true);
                ShaderUtil.allowAsyncCompilation = oldAsync;
                Physics.IgnoreLayerCollision(CameraOccluders.CameraWallLayer, 8, ignoreHero);
                Physics.IgnoreLayerCollision(CameraOccluders.CameraWallLayer, 9, ignoreEnemy);
                UnityEngine.Random.state = oldRandom;
            }
            if (colourRows!=null)
            {
                using var table=new StringWriter();
                WriteColourTable(table,tag,colourRows);
                string report=table.ToString();
                stats.WriteLine();
                stats.Write(report);
                File.WriteAllText(Path.Combine(dir,"colour.md"),report);
            }
            stats.WriteLine($"Finished {tag}, failed scenes {failures}/{selected.Length}.");
            if (failures > 0) throw new InvalidOperationException(Prefix + failures + " failed scenes. See " + dir);
            if(!ground && CheckForbiddenHues(tag)) UpdateStateReport(tag,dir,colourRows,sceneCounts);
            Debug.Log(Prefix + (ground ? "8" : "34") + " views completed in " + dir);
        }

        static Camera MakeCamera()
        {
            var cam = new GameObject("R35_ReviewCamera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.enabled = false;  // explicit Camera.Render only
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 600f;
            cam.aspect = (float)Width / Height;
            cam.allowHDR = true;
            cam.allowMSAA = true;
            cam.clearFlags = RenderSettings.skybox ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.02f, 0.05f);
            var data = cam.GetUniversalAdditionalCameraData();
            data.SetRenderer(-1);
            data.renderPostProcessing = true;
            data.requiresDepthTexture = true;
            data.renderShadows = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            return cam;
        }

        // URP 17.6 ordinarily supplies editor wall time, and sets it again after setting up the camera.
        // Pin both shadow and surface draws so wind, water and moving emissives compare at the same phase.
        sealed class FixedTimePass : ScriptableRenderPass
        {
            sealed class Data { }
            public FixedTimePass(RenderPassEvent at) { renderPassEvent = at; }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                using var builder = graph.AddUnsafePass<Data>("R35 fixed scenery time", out _);
                builder.AllowGlobalStateModification(true);
                builder.AllowPassCulling(false);
                builder.SetRenderFunc((Data unused, UnsafeGraphContext context) =>
                {
                    const float t = SampleTime, dt = 1f / 60f;
                    var cmd = context.cmd;
                    cmd.SetGlobalVector(Shader.PropertyToID("_Time"), new Vector4(t / 20, t, 2 * t, 3 * t));
                    cmd.SetGlobalVector(Shader.PropertyToID("_SinTime"), new Vector4(Mathf.Sin(t / 8), Mathf.Sin(t / 4), Mathf.Sin(t / 2), Mathf.Sin(t)));
                    cmd.SetGlobalVector(Shader.PropertyToID("_CosTime"), new Vector4(Mathf.Cos(t / 8), Mathf.Cos(t / 4), Mathf.Cos(t / 2), Mathf.Cos(t)));
                    cmd.SetGlobalVector(Shader.PropertyToID("unity_DeltaTime"), new Vector4(dt, 60, dt, 60));
                    cmd.SetGlobalVector(Shader.PropertyToID("_TimeParameters"), new Vector4(t, Mathf.Sin(t), Mathf.Cos(t), 0));
                    cmd.SetGlobalVector(Shader.PropertyToID("_LastTimeParameters"), new Vector4(t - dt, Mathf.Sin(t - dt), Mathf.Cos(t - dt), 0));
                });
            }
        }

        static string Hierarchy(Transform t)
        {
            return t.parent ? Hierarchy(t.parent) + "/" + t.name : t.name;
        }

        static SceneCounts RecordScene(Scene scene, TextWriter stats)
        {
            var roots = scene.GetRootGameObjects();
            T[] All<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
            var lights = All<Light>().Where(l => l.isActiveAndEnabled && l.lightmapBakeType != LightmapBakeType.Baked).ToArray();
            var volumes = All<Volume>().Where(v => v.isActiveAndEnabled).ToArray();
            stats.WriteLine("\n" + scene.name + " (authored scene before stand-ins, including inactive renderers/particles)");
            var counts=new SceneCounts(All<Renderer>().Length,All<ParticleSystem>().Length,lights.Length,lights.Count(l=>l.shadows!=LightShadows.None));
            stats.WriteLine($"renderers {counts.renderers}, particle systems {counts.particles}, active realtime/mixed lights {counts.lights}, shadow casters {counts.shadowed}");
            stats.WriteLine($"authored colliders {All<Collider>().Length}, total lights {All<Light>().Length}");
            foreach (var group in lights.GroupBy(l => (l.type, l.lightmapBakeType)).OrderBy(g => g.Key))
                stats.WriteLine($"  {group.Key}: {group.Count()} lights, {group.Count(l => l.shadows != LightShadows.None)} shadowed");
            stats.WriteLine($"enabled volumes {volumes.Length}");
            foreach (var v in volumes.OrderBy(v => Hierarchy(v.transform), StringComparer.Ordinal))
                stats.WriteLine($"  {Hierarchy(v.transform)} global={v.isGlobal} priority={v.priority} weight={v.weight} profile={(v.sharedProfile ? AssetDatabase.GetAssetPath(v.sharedProfile) : "(none)")}");
            stats.WriteLine($"fog {RenderSettings.fog}, {RenderSettings.fogMode}, #{ColorUtility.ToHtmlStringRGB(RenderSettings.fogColor)}, {RenderSettings.fogStartDistance}..{RenderSettings.fogEndDistance} m, density {RenderSettings.fogDensity}");
            var scenery = All<Transform>().Where(t => t.name == "R35_Scenery").ToArray();
            stats.WriteLine("R35_Scenery groups " + scenery.Length);
            foreach (var root in scenery)
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    stats.WriteLine($"  {Hierarchy(t)}{(t.gameObject.activeInHierarchy ? "" : " [inactive]")}");
            return counts;
        }

        static void Particles()
        {
            UnityEngine.Random.InitState(35006);
            foreach (var p in Object.FindObjectsByType<ParticleSystem>())
            {
                p.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                uint seed = 2166136261;
                foreach (char c in Hierarchy(p.transform)) seed = unchecked((seed ^ c) * 16777619u);
                seed = unchecked((seed ^ (uint)p.transform.GetSiblingIndex()) * 16777619u);
                p.useAutoRandomSeed = false;
                p.randomSeed = seed == 0 ? 1u : seed;
            }
            WorldKit.SimulateParticles(SampleTime);
        }

        static void TitleViews(Camera cam, string dir, UniversalRenderPipelineAsset urp, TextWriter stats, Dictionary<string,ViewColours> colourRows)
        {
            var original = GameObject.Find("TitleCamera").GetComponent<Camera>();
            cam.transform.SetPositionAndRotation(original.transform.position, original.transform.rotation);
            cam.fieldOfView = original.fieldOfView;
            cam.nearClipPlane = original.nearClipPlane;
            cam.farClipPlane = original.farClipPlane;
            cam.clearFlags = original.clearFlags;
            cam.backgroundColor = original.backgroundColor;
            Particles();
            WorldKit.WarmUp(cam, dir);
            Shot(cam, dir, Title + "_1_title", urp, stats, colourRows);
            cam.fieldOfView += 15f;
            Shot(cam, dir, Title + "_2_wide", urp, stats, colourRows);
        }

        static Vector3 Surface(Vector3 p)
        {
            if (CameraRig.GroundBelow(p, out float y)) p.y = y;
            return p;
        }

        static void BattleViews(Field field, Camera cam, List<Mesh> meshes, string dir, UniversalRenderPipelineAsset urp, TextWriter stats, Dictionary<string,ViewColours> colourRows,string groundBaseline)
        {
            var bm = Object.FindAnyObjectByType<BattleMarkers>();
            if (!bm || !bm.heroStart) throw new InvalidOperationException("Missing BattleMarkers.heroStart");
            // Fixed Hold start matches the existing round-35 player reference runs. March runs forwards.
            var start = bm.startCorners.Length == 3 ? bm.startCorners[2] : bm.heroStart;
            if (field.scene == "Battle_VesperAbbey")
            {
                // Battle.HoldFieldR30 removes the opt-in Rounds gates/fence before building the live grid.
                var rounds = bm.transform.Find("Rounds");
                if (groundBaseline!=null)
                {
                    // Reproduce the Hold image in the disposable capture scene. Keep the
                    // authored gates, markers and all four Rounds colliders active.
                    if (rounds) foreach (var r in rounds.GetComponentsInChildren<Renderer>(true)) r.enabled=false;
                    stats.WriteLine("  default Hold visuals; Rounds colliders active for the editor navigation probe");
                }
                else
                {
                    if (rounds) rounds.gameObject.SetActive(false);
                    stats.WriteLine("  default Hold: Rounds group disabled for all four views");
                }
            }
            var hero = new GameObject("R35_ReviewHero") { layer = 8 };
            var rig = new GameObject("R35_ReviewRig").AddComponent<CameraRig>();
            rig.cam = cam;
            rig.target = hero.transform;
            rig.SendMessage("Awake"); // publishes I for CameraOccluders without entering Play Mode
            var occluders = cam.gameObject.AddComponent<CameraOccluders>();
            occluders.target = hero.transform;
            occluders.SendMessage("Start");

            Physics.SyncTransforms();
            NavGrid.CloseMarchGaps();
            int capsules=NavGrid.Solidify();
            var grid = NavGrid.Build(start.position, bm.radius);
            if (groundBaseline!=null) stats.WriteLine($"  live navigation probe: {capsules} Solidify capsules, {grid.Walkable} walkable m2");
            else if (Directory.GetParent(dir).Name=="pass8")
                ComparePlayerNavigation(dir,field.scene,capsules,grid.Walkable,stats);
            var crowd = MakeActors(hero, field.scene == "Battle_Cinderwick", meshes, stats);
            stats.WriteLine($"start {start.name} {start.position:F2}, heading {start.eulerAngles.y:F2}; walkable {grid.Walkable} m2");
            if (groundBaseline==null || field.scene!="Battle_VesperAbbey")
                CompareWalkable(dir,field.scene,start.name,grid.Walkable,stats,groundBaseline);
            for (int view = 1; view <= 4; view++)
            {
                bool near = view == 4;
                Vector3 at = start.position;
                float yaw = start.eulerAngles.y;
                if (view == 2)
                {
                    at = Surface(field.mid);
                    yaw = WorldKit.YawTo(at.x, at.z, field.landmark.x, field.landmark.z);
                }
                if (view == 3) { at = Surface(field.centre); yaw = 0; }
                var heading = Quaternion.Euler(0, yaw, 0);
                Vector3 foot = at;
                if ((view == 2 || view == 3) && grid.Snap(at, 3f, out var walk)) foot = walk;
                hero.transform.SetPositionAndRotation(foot + Vector3.up * 0.05f, heading);
                StageCrowd(crowd, grid, foot, heading, near, stats);
                rig.SetZoom(near ? 0 : 1, true);
                float pitch = near ? 14f : rig.highPitch;
                float distance = near ? rig.distance : view == 3 ? rig.highDistMax : rig.highDistMin;
                cam.fieldOfView = near ? 60f : rig.highFov;
                var target = at + Vector3.up * 0.05f;
                Vector3 pivot = near ? target + Vector3.up * rig.pivotHeight + heading * Vector3.right * rig.shoulder
                    : target + Vector3.up - (view == 3 ? Vector3.zero : heading * Vector3.forward * 1.2f);
                var rotation = Quaternion.Euler(pitch, yaw, 0);
                Vector3 eye = pivot + rotation * Vector3.back * distance;
                if (near)
                {
                    var safe = target + Vector3.up * rig.pivotHeight;
                    Vector3 ray = eye - safe;
                    if (CameraRig.CamCast(safe, ray.normalized, ray.magnitude, out var hit, out _))
                        eye = safe + ray.normalized * Mathf.Max(CameraRig.MinCamDist, hit - 0.25f);
                }
                if (CameraRig.GroundBelow(eye, out var ground)) eye.y = Mathf.Max(eye.y, ground + CameraRig.GroundClear);
                cam.transform.SetPositionAndRotation(eye, rotation);
                string label = view == 1 ? "start" : view == 2 ? "landmark" : near ? "third" : "wide";
                string viewName=$"{field.scene}_{view}_{label}";
                if (groundBaseline!=null) MatchGroundFraming(cam,groundBaseline,viewName);
                SettleOccluders(occluders);
                Particles();
                if (view == 1) WorldKit.WarmUp(cam, dir);
                Shot(cam, dir, viewName, urp, stats, colourRows,crowd,groundBaseline);
            }
        }

        // Keep the original full-precision rig result where it agrees with pass 8.
        // An active Rounds gate or a concurrent camera change can move a shoulder probe.
        static void MatchGroundFraming(Camera cam,string baseline,string view)
        {
            string record=File.ReadLines(Path.Combine(baseline,"stats.txt"))
                .FirstOrDefault(line=>line.TrimStart().StartsWith(view+".png eye ",StringComparison.Ordinal));
            var match=System.Text.RegularExpressions.Regex.Match(record??"",
                @"eye \(([^)]+)\), angles \(([^)]+)\), vFOV ([\d.]+)");
            if (!match.Success) throw new InvalidDataException("Missing pass 8 camera for "+view);
            float Value(string s)=>float.Parse(s,System.Globalization.CultureInfo.InvariantCulture);
            var xyz=match.Groups[1].Value.Split(',').Select(Value).ToArray();
            var angles=match.Groups[2].Value.Split(',').Select(Value).ToArray();
            var eye=new Vector3(xyz[0],xyz[1],xyz[2]);
            var rot=Quaternion.Euler(angles[0],angles[1],angles[2]);
            if ((cam.transform.position-eye).sqrMagnitude>1e-6f || Quaternion.Angle(cam.transform.rotation,rot)>.015f)
                cam.transform.SetPositionAndRotation(eye,rot);
            float fov=Value(match.Groups[3].Value);
            if (Mathf.Abs(cam.fieldOfView-fov)>.005f) cam.fieldOfView=fov;
        }

        static void ComparePlayerNavigation(string dir,string scene,int capsules,int walkable,TextWriter stats)
        {
            string path=Path.Combine(dir,"..","..","before","player",scene.Substring("Battle_".Length),"player.log");
            if (!File.Exists(path)) { stats.WriteLine("  BEFORE player navigation log unavailable"); return; }
            string log=File.ReadAllText(path);
            var solids=System.Text.RegularExpressions.Regex.Match(log,@"\[NavGrid\] solid props: (\d+) capsules");
            var area=System.Text.RegularExpressions.Regex.Match(log,@"\[NavGrid\] [^\r\n]*walkable (\d+) m2");
            if (!solids.Success || !area.Success) { stats.WriteLine("  BEFORE player navigation counts unavailable"); return; }
            stats.WriteLine($"  navigation BEFORE player / current editor: Solidify {solids.Groups[1].Value} / {capsules} capsules, walkable {area.Groups[1].Value} / {walkable} m2");
        }

        static void CompareWalkable(string dir,string scene,string start,int count,TextWriter stats,string groundBaseline)
        {
            string file=groundBaseline!=null ? Path.Combine(groundBaseline,"stats.txt") : Path.GetFullPath(Path.Combine(dir,"..","..","before","raw","stats.txt"));
            if(string.Equals(Path.Combine(dir,"stats.txt"),file,StringComparison.OrdinalIgnoreCase) || !File.Exists(file))return;
            bool inScene=false;
            foreach(string line in File.ReadLines(file))
            {
                if(line.StartsWith("Battle_",StringComparison.Ordinal)) inScene=line.StartsWith(scene+" (",StringComparison.Ordinal);
                if(!inScene || !line.StartsWith("start "+start+" ",StringComparison.Ordinal))continue;
                var match=System.Text.RegularExpressions.Regex.Match(line,@"walkable (\d+) m2");
                if(match.Success && int.TryParse(match.Groups[1].Value,out int baseline))
                {
                    string result=$"{scene} walkable cells vs before: {count} - {baseline} = {count-baseline}";
                    stats.WriteLine("  "+result);
                    if(count!=baseline)Debug.LogWarning(Prefix+result);
                }
                break;
            }
        }

        static void SettleOccluders(CameraOccluders occluders)
        {
            // Start/visibility and its property-block writes stay in the game's component. Skip only the
            // quarter-second interpolation: editor unscaledDeltaTime can stay zero for the entire batch.
            occluders.SendMessage("LateUpdate");
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var type = typeof(CameraOccluders);
            if (!(type.GetField("fadeA", flags)?.GetValue(occluders) is Dictionary<Renderer, float> alpha) ||
                !(type.GetField("hidden", flags)?.GetValue(occluders) is HashSet<Renderer> hidden))
            {
                Debug.LogWarning(Prefix + "CameraOccluders changed. Capturing its first visibility tick.");
                return;
            }
            foreach (var r in alpha.Keys.ToArray()) alpha[r] = hidden.Contains(r) ? CameraOccluders.FadeAlpha : 1f;
            occluders.SendMessage("LateUpdate"); // applies the actual near-plane alpha limit as well
        }

        static GameObject[] MakeActors(GameObject hero, bool cinder, List<Mesh> meshes, TextWriter stats)
        {
            void Missing(string detail) { Debug.LogWarning(Prefix + detail); stats.WriteLine("  warning " + detail); }
            try
            {
                if (!Library.I || !Library.I.heroSkeleton) Missing("Missing GMCoreLibrary.heroSkeleton");
                else
                {
                    var body = HeroBody.Create(hero.transform, new HeroLook());
                    PoseAndBake(body.gameObject, Library.AnimClip("k_idle"), 0.3f, meshes);
                }
            }
            catch (Exception e) { Missing("Hero stand-in: " + e.Message); }

            var actors = new GameObject[16];
            for (int i = 0; i < actors.Length; i++)
            {
                bool elite = i == 15;
                var kind = elite ? (cinder ? EnemyKind.CinderTyrant : EnemyKind.Champion)
                                 : (cinder ? EnemyKind.CinderThrall : EnemyKind.Skeleton);
                var keys = kind.models.Skip(i % kind.models.Length).Concat(kind.models).Concat(kind.fallback ?? Array.Empty<string>());
                var model = keys.Select(Library.GetModel).FirstOrDefault(m => m != null && m.prefab);
                if (model == null) { Missing("Missing stand-in prefab for " + kind.name); continue; }
                try
                {
                    var actor = Object.Instantiate(model.prefab);
                    actors[i] = actor;
                    actor.name = $"R35_{i:00}_{model.key}";
                    actor.transform.localScale = Vector3.one * kind.scale;
                    if (elite)
                    {
                        var weapon = actor.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "GM_Weapon");
                        if (weapon) Gravemarch.FX.GMFxDrive.AddWeaponTrim(weapon.GetComponentsInChildren<Renderer>(true), "champion");
                        var ring = Library.Fx("rank_ring_champion");
                        if (ring)
                        {
                            var fx = Object.Instantiate(ring, actor.transform, false);
                            fx.transform.localScale /= kind.scale; // Horde plays the ring at world scale 1
                        }
                        else Missing("Missing champion red rank ring");
                    }
                    foreach (var t in actor.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 9;
                    PoseAndBake(actor, Library.AnimClip("e_walk"), (0.13f + i * 0.37f) % 1, meshes);
                }
                catch (Exception e)
                {
                    Missing("Stand-in " + model.key + ": " + e.Message);
                    if (actors[i]) Object.DestroyImmediate(actors[i]);
                    actors[i] = null;
                }
            }
            return actors;
        }

        internal static void PoseAndBake(GameObject root, AnimationClip clip, float phase, List<Mesh> meshes)
        {
            var animator = root.GetComponentInChildren<Animator>(true);
            var graph = default(PlayableGraph);
            try
            {
                if (animator && clip)
                {
                    animator.applyRootMotion = false;
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    graph = PlayableGraph.Create("Scenery review pose");
                    graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    var sample = AnimationClipPlayable.Create(graph, clip);
                    AnimationPlayableOutput.Create(graph, "pose", animator).SetSourcePlayable(sample);
                    sample.SetTime(clip.length * phase);
                    graph.Evaluate(0);
                }
                foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (!skin.enabled || !skin.sharedMesh || skin.forceRenderingOff) continue;
                    var mesh = new Mesh { name = skin.name + "_snapshot" };
                    meshes.Add(mesh);
                    skin.BakeMesh(mesh, false); // child inherits the original transform/scale exactly once
                    var go = new GameObject(mesh.name) { layer = skin.gameObject.layer };
                    go.transform.SetParent(skin.transform, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var baked = go.AddComponent<MeshRenderer>();
                    baked.sharedMaterials = skin.sharedMaterials;
                    baked.shadowCastingMode = skin.shadowCastingMode;
                    baked.receiveShadows = skin.receiveShadows;
                    baked.renderingLayerMask = skin.renderingLayerMask;
                    var props = new MaterialPropertyBlock();
                    skin.GetPropertyBlock(props);
                    baked.SetPropertyBlock(props);
                    skin.enabled = false;
                }
            }
            finally { if (graph.IsValid()) graph.Destroy(); }
        }

        static void StageCrowd(GameObject[] actors, NavGrid grid, Vector3 foot, Quaternion facing, bool hide, TextWriter stats)
        {
            var occupied = new List<Vector3> { foot };
            for (int i = 0; i < actors.Length; i++)
            {
                // Reserve the red champion's front-centre slot before placing regulars.
                int index = i == 0 ? 15 : i - 1;
                var actor = actors[index];
                if (!actor) continue;
                actor.SetActive(!hide);
                if (hide) continue;
                int row = index / 5, column = index % 5;
                var offset = index == 15 ? new Vector3(0.3f, 0, 3f) :
                    new Vector3((column - 2) * 1.65f + (row - 1) * 0.3f, 0, 3.4f + row * 1.55f + (column % 2) * 0.55f);
                var wanted = foot + facing * offset;
                bool placed = false;
                for (int j = 0; j < 25 && !placed; j++)
                {
                    float a = j * 2.399963f, r = 0.65f * Mathf.Sqrt(j);
                    var p = wanted + new Vector3(r * Mathf.Cos(a), 0, r * Mathf.Sin(a));
                    if (!grid.Snap(p, 1f, out var q) || occupied.Any(v => (v - q).sqrMagnitude < 1.1f)) continue;
                    var towardHero = foot - q; towardHero.y = 0;
                    actor.transform.SetPositionAndRotation(q, Quaternion.LookRotation(towardHero));
                    occupied.Add(q);
                    placed = true;
                }
                if (!placed) { actor.SetActive(false); stats.WriteLine("  no free ground for " + actor.name); }
            }
            stats.WriteLine($"  staged actors: {actors.Take(15).Count(a => a && a.activeSelf)} regulars, champion {(actors[15] && actors[15].activeSelf ? 1 : 0)}");
        }

        // WorldKit.Shot (also used by WarmUp) targets ARGB32. Keep an HDR target for bloom/tonemapping,
        // then resolve once to sRGB for the review PNG. The file is an SDR view of the player's HDR lighting.
        static float Shot(Camera cam, string dir, string name, UniversalRenderPipelineAsset urp, TextWriter stats, Dictionary<string,ViewColours> colourRows=null,GameObject[] crowd=null,string groundBaseline=null)
        {
            var hdr = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.DefaultHDR, RenderTextureReadWrite.Linear, urp.msaaSampleCount);
            var output = RenderTexture.GetTemporary(Width, Height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            var target = cam.targetTexture;
            bool srgb = GL.sRGBWrite;
            var image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            try
            {
                UnityEngine.Random.InitState(35001);
                cam.targetTexture = hdr;
                void Capture(Texture2D destination)
                {
                    GL.sRGBWrite=srgb;
                    cam.Render();
                    GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
                    Graphics.Blit(hdr,output);
                    RenderTexture.active=output;
                    destination.ReadPixels(new Rect(0,0,Width,Height),0,0);
                    destination.Apply();
                }
                Capture(image);
                if (name!=null)
                {
                    string file=Path.Combine(dir,name+".png");
                    string tag=Directory.GetParent(dir).Name;
                    if (groundBaseline!=null && CheckGroundCanopy(tag) && name=="Battle_VesperAbbey_4_third")
                        R36Ground.CheckCanopy(cam.gameObject.scene,groundBaseline,dir,image,Capture,stats);
                    File.WriteAllBytes(file,image.EncodeToPNG());
                    stats.WriteLine($"  {name}.png eye {cam.transform.position:F3}, angles {cam.transform.eulerAngles:F2}, vFOV {cam.fieldOfView:F2}");
                    FrameColour? noEnemies=groundBaseline!=null || CheckForbiddenHues(tag) ? WithoutCrowd(crowd,Capture) : null;
                    if (groundBaseline!=null)
                    {
                        var current=ReadPngColour(file);
                        stats.WriteLine("    current PNG   "+current);
                        stats.WriteLine("    without review enemies   "+(noEnemies??current));
                        var before=Path.Combine(groundBaseline,name+".png");
                        if (File.Exists(before)) stats.WriteLine("    R35 pass 8 PNG   "+ReadPngColour(before));
                    }
                    else RecordPngColour(file,stats,colourRows,noEnemies);
                    RecordWhiteFloor(cam.gameObject.scene,image,Capture,stats);
                    if(name=="Battle_ColdHarrow_3_wide")
                    {
                        if(tag=="pass6") CheckNorthwestPool(cam.gameObject.scene,image,Capture,stats);
                        if(tag=="pass7") CheckGraveCues(cam,dir,image,Capture,stats);
                    }
                }
                if (name!=null && name!="Battle_ColdHarrow_4_third") return 0;
                var bytes=image.GetRawTextureData<byte>();
                int white=0,total=0;
                for (int y=Height/3; y<Height*9/10; y+=4)
                for (int x=Width/5; x<Width*4/5; x+=4)
                {
                    int i=(y*Width+x)*3; total++;
                    if(bytes[i]>=248 && bytes[i+1]>=248 && bytes[i+2]>=248) white++;
                }
                float fraction=(float)white/total;
                if(name!=null) stats.WriteLine($"  Cold shoulder central region clipped white: {fraction:P2}");
                return fraction;
            }
            finally
            {
                GL.sRGBWrite = srgb;
                cam.targetTexture = target;
                RenderTexture.active = previous;
                Object.DestroyImmediate(image);
                RenderTexture.ReleaseTemporary(output);
                RenderTexture.ReleaseTemporary(hdr);
            }
        }

        static bool NearWhite(Color32 p) => p.r>=235 && p.g>=235 && p.b>=235;

        static void RecordWhiteFloor(Scene scene,Texture2D shot,Action<Texture2D> capture,TextWriter stats)
        {
            // Query the captured lighting after saving the review PNG. A second render with
            // matte-black floors retains the actual hero, props, particles and sky as occluders.
            var pixels=shot.GetPixels32();
            if(!Array.Exists(pixels,NearWhite)) { stats.WriteLine("    Near-white floor candidates: 0 pixels."); return; }
            var floors=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MeshRenderer>())
                .Where(r=>r.enabled && (r.name=="GroundVisual" || r.name=="Paving" || r.name=="Dais" || r.name=="R35_Dress_Cloth"))
                .ToDictionary(r=>r,r=>r.sharedMaterials);
            if(floors.Count==0) { stats.WriteLine("    Near-white floor check unavailable: no floor renderer."); return; }
            var shader=Shader.Find("Universal Render Pipeline/Unlit");
            if(!shader) { stats.WriteLine("    Near-white floor check unavailable: missing URP Unlit shader."); return; }
            var matte=new Material(shader) { hideFlags=HideFlags.HideAndDontSave };
            var mask=new Texture2D(Width,Height,TextureFormat.RGB24,false);
            try
            {
                matte.SetColor("_BaseColor",Color.black);
                foreach(var entry in floors) entry.Key.sharedMaterials=Enumerable.Repeat(matte,entry.Value.Length).ToArray();
                UnityEngine.Random.InitState(35001);
                capture(mask);
                var dark=mask.GetRawTextureData<byte>();
                int count=0, first=-1;
                for(int i=0;i<pixels.Length;i++)
                {
                    var p=pixels[i];
                    if(!NearWhite(p)) continue;
                    double original=.2126*LinearSrgb[p.r]+.7152*LinearSrgb[p.g]+.0722*LinearSrgb[p.b];
                    int j=i*3;
                    double masked=.2126*LinearSrgb[dark[j]]+.7152*LinearSrgb[dark[j+1]]+.0722*LinearSrgb[dark[j+2]];
                    if(masked>=.5*original) continue;
                    if(first<0) first=i;
                    count++;
                }
                string location=first<0 ? "" : $" First at ({first%Width}, {Height-1-first/Width}) from PNG top left.";
                stats.WriteLine($"    Near-white floor candidates: {count} pixels."+location);
            }
            finally
            {
                foreach(var entry in floors) entry.Key.sharedMaterials=entry.Value;
                Object.DestroyImmediate(mask); Object.DestroyImmediate(matte);
            }
        }

        readonly struct FrameColour
        {
            public readonly double y, saturation, greyPercent, whitePercent;
            public readonly int hueBin;
            public readonly double dominantPercent, eligiblePercent;
            public readonly double redPercent,magentaPercent;
            public FrameColour(double y,double saturation,double greyPercent,int[] bins,int count,int white,int red,int magenta)
            {
                this.y=y; this.saturation=saturation; this.greyPercent=greyPercent; whitePercent=100.0*white/count;
                int eligible=bins.Sum(), largest=bins.Max();
                hueBin=eligible==0 ? -1 : Array.IndexOf(bins,largest);
                dominantPercent=eligible==0 ? double.NaN : 100.0*largest/eligible;
                eligiblePercent=100.0*eligible/count;
                redPercent=100.0*red/count; magentaPercent=100.0*magenta/count;
            }

            public override string ToString()
            {
                string hue=hueBin<0 ? "n/a" : FormattableString.Invariant($"{dominantPercent:F2}% [{30*hueBin},{30*hueBin+30}) deg");
                return FormattableString.Invariant($"Y={y:F5}, S={saturation:F5}, near-grey={greyPercent:F3}%, dominant hue={hue}, eligible={eligiblePercent:F2}%, near-white={whitePercent:F4}%, forbidden red={redPercent:F4}%, magenta={magentaPercent:F4}%");
            }
        }

        static readonly double[] LinearSrgb=Enumerable.Range(0,256).Select(i=>
        {
            double c=i/255.0;
            return c<=.04045 ? c/12.92 : Math.Pow((c+.055)/1.055,2.4);
        }).ToArray();

        static FrameColour MeasureColour(Color32[] pixels)
        {
            double light=0,saturation=0; int grey=0,white=0,red=0,magenta=0;
            var bins=new int[12];
            foreach(var p in pixels)
            {
                light+=.2126*LinearSrgb[p.r]+.7152*LinearSrgb[p.g]+.0722*LinearSrgb[p.b];
                if(NearWhite(p)) white++;
                int max=Math.Max(p.r,Math.Max(p.g,p.b)), min=Math.Min(p.r,Math.Min(p.g,p.b));
                if(max!=0) saturation+=(double)(max-min)/max;
                // Integer comparison includes black, and excludes S exactly equal to 0.15.
                if(max==0 || 20*(max-min)<3*max) grey++;
                int chroma=max-min;
                if(max<=20 || 4*chroma<=max) continue;
                // Hue in sixths of a turn, with an integer numerator for exact bin boundaries.
                int sector=max==p.r ? p.g-p.b : max==p.g ? 2*chroma+p.b-p.r : 4*chroma+p.r-p.g;
                if(sector<0) sector+=6*chroma;
                bins[2*sector/chroma]++;
                if(4*max>255 && 20*chroma>9*max)
                {
                    int degrees=60*sector;
                    if(degrees<=15*chroma || degrees>=345*chroma) red++;
                    else if(degrees>=285*chroma && degrees<=335*chroma) magenta++;
                }
            }
            return new FrameColour(light/pixels.Length,saturation/pixels.Length,100.0*grey/pixels.Length,bins,pixels.Length,white,red,magenta);
        }

        static FrameColour ReadPngColour(string file)
        {
            var decoded=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            try
            {
                if(!ImageConversion.LoadImage(decoded,File.ReadAllBytes(file),false)) throw new IOException("Cannot decode "+file);
                return MeasureColour(decoded.GetPixels32(0));
            }
            finally { Object.DestroyImmediate(decoded); }
        }

        static void RecordPngColour(string file,TextWriter stats,Dictionary<string,ViewColours> colourRows,FrameColour? noEnemies)
        {
            var current=ReadPngColour(file);
            stats.WriteLine("    current PNG   "+current);
            var tag=Directory.GetParent(Path.GetDirectoryName(file));
            FrameColour? before=null, pass4=null, pass5=null, pass6=null;
            foreach(string referenceTag in new[]{"before","pass1","pass2","pass3","pass4","pass5","pass6","pass7"})
            {
                if(tag.Name==referenceTag) break;
                string referenceFile=Path.Combine(tag.Parent.FullName,referenceTag,"raw",Path.GetFileName(file));
                if(!File.Exists(referenceFile)) { stats.WriteLine("    "+referenceTag+" PNG unavailable"); continue; }
                var reference=ReadPngColour(referenceFile);
                if(referenceTag=="before") before=reference;
                if(referenceTag=="pass4") pass4=reference;
                if(referenceTag=="pass5") pass5=reference;
                if(referenceTag=="pass6") pass6=reference;
                stats.WriteLine("    "+referenceTag+" PNG   "+reference);
                stats.WriteLine(FormattableString.Invariant($"    current - {referenceTag}   dY={current.y-reference.y:F5}, dS={current.saturation-reference.saturation:F5}, near-grey change={current.greyPercent-reference.greyPercent:F3} pp, dominant share change={current.dominantPercent-reference.dominantPercent:F2} pp"));
                if(referenceTag=="before" && reference.y>0)
                {
                    stats.WriteLine(FormattableString.Invariant($"    Current Y as % of BEFORE = {100*current.y/reference.y:F1}% (target 85..120%)."));
                    if(Path.GetFileNameWithoutExtension(file)=="Battle_ColdHarrow_4_third")
                        stats.WriteLine("    The white glare in the BEFORE shoulder view inflates its luminance reference.");
                }
            }
            if(colourRows!=null)
            {
                string view=Path.GetFileNameWithoutExtension(file);
                colourRows[view]=new ViewColours(before,pass4,pass5,pass6,current,noEnemies??current);
            }
        }

        static string ColourRow(string view,FrameColour? before,FrameColour? pass4,FrameColour current)
        {
            bool cold=view.StartsWith("Battle_ColdHarrow_",StringComparison.Ordinal);
            bool ashOrSnow=view.StartsWith("Battle_Cinderwick_",StringComparison.Ordinal) ||
                           view.StartsWith("Battle_Rimewatch_",StringComparison.Ordinal);
            double ratio=before.HasValue && before.Value.y>0 ? current.y/before.Value.y : double.NaN;
            var misses=new List<string>();
            if(double.IsNaN(ratio)) misses.Add("missing Y reference");
            else if(ratio<.85 || ratio>1.20) misses.Add("Y");
            if(current.saturation<(cold ? .35 : .38)) misses.Add("S");
            if(current.greyPercent>=(ashOrSnow ? 15 : 10)) misses.Add("grey");
            if(!(current.dominantPercent<55)) misses.Add("hue");
            if(!pass4.HasValue) misses.Add("missing pass4");
            string values(FrameColour? sample)
            {
                if(!sample.HasValue) return "unavailable";
                var m=sample.Value;
                return FormattableString.Invariant($"{m.y:F5} / {m.saturation:F3} / {m.greyPercent:F2} / {m.dominantPercent:F2}");
            }
            string percent=double.IsNaN(ratio) ? "n/a" : FormattableString.Invariant($"{100*ratio:F1}%");
            string result=misses.Count==0 ? "PASS" : string.Join(", ",misses);
            return $"| {view} | {values(before)} | {values(pass4)} | {values(current)} | {percent} | {result} |";
        }

        static void WriteColourTable(TextWriter stats,string tag,Dictionary<string,ViewColours> rows)
        {
            stats.WriteLine($"# Round 35 scenery colour measurements for {tag}");
            stats.WriteLine();
            stats.WriteLine($"Measured {rows.Count} of 34 views. Each capture column gives linear Y / mean S / near-grey % / dominant hue %.");
            stats.WriteLine();
            stats.WriteLine("Target Y is 85–120% of BEFORE inclusive. Minimum S is 0.38 (Cold Harrow 0.35). Grey must stay under 10% (Cinderwick and Rimewatch 15%). Dominant hue must stay under 55%. Results use unrounded measurements.");
            stats.WriteLine();
            stats.WriteLine("Cold Harrow third person retains the original glare-contaminated BEFORE reference in its Y test.");
            stats.WriteLine();
            stats.WriteLine($"| View | BEFORE | pass4 | {tag} | Y / BEFORE | PASS or missed checks |");
            stats.WriteLine("|---|---|---|---|---|---|");
            var expected=Fields.SelectMany(f=>new[]{"1_start","2_landmark","3_wide","4_third"}.Select(v=>f.scene+"_"+v))
                               .Concat(new[]{Title+"_1_title",Title+"_2_wide"});
            foreach(string view in expected)
                stats.WriteLine(rows.TryGetValue(view,out var row) ? ColourRow(view,row.before,row.pass4,row.current) : $"| {view} | - | - | - | - | missing capture |");
            if(CheckForbiddenHues(tag)) WriteHueTable(stats,tag,expected,rows);
        }

        // A first-apply measurement of the saved R34 scene. No file output. The caller discards this scene.
        internal static void ProbeColdBaseline()
        {
            int quality=QualitySettings.GetQualityLevel();
            bool asyncShaders=ShaderUtil.allowAsyncCompilation;
            var random=UnityEngine.Random.state;
            var lines=new List<string>();
            try
            {
                int pc=Array.IndexOf(QualitySettings.names,"PC");
                if(pc>=0 && pc!=quality) QualitySettings.SetQualityLevel(pc,true);
                ShaderUtil.allowAsyncCompilation=false;
                var urp=(UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
                var cam=MakeCamera(); cam.fieldOfView=60;
                cam.transform.SetPositionAndRotation(new Vector3(-.350f,2.858f,25.046f),Quaternion.Euler(14,180,0));
                Particles();
                float Measure() => Shot(cam,null,null,urp,TextWriter.Null);
                var shadows=new FixedTimePass(RenderPassEvent.BeforeRenderingShadows);
                var surfaces=new FixedTimePass(RenderPassEvent.BeforeRenderingPrePasses);
                void Pin(ScriptableRenderContext context, Camera rendering)
                {
                    if(rendering!=cam) return;
                    var renderer=cam.GetUniversalAdditionalCameraData().scriptableRenderer;
                    renderer.EnqueuePass(shadows);renderer.EnqueuePass(surfaces);
                }
                RenderPipelineManager.beginCameraRendering+=Pin;
                try
                {
                    Measure(); // initialize the HDR renderer and volume stack before sampling
                    float baseline=Measure();
                    lines.Add($"Cold shoulder baseline, fixed lens without stand-ins: {baseline:P2} clipped white");
                    if(baseline<.08f) return;
                    var field=GameObject.Find("Battle_ColdHarrow");
                    var fx=field.transform.Find("Fx");
                    var candidates=field.GetComponentsInChildren<Renderer>().Where(r=>r.enabled && !r.forceRenderingOff &&
                        (r is ParticleSystemRenderer || r.transform.IsChildOf(fx)))
                        .OrderBy(r=>Hierarchy(r.transform),StringComparer.Ordinal).ToArray();
                    foreach(var r in candidates) r.forceRenderingOff=true;
                    float floor=Measure();
                    lines.Add($"  without particle and Fx renderers: {floor:P2}");
                    if(floor>baseline*.7f)
                    {
                        foreach(var r in candidates) r.forceRenderingOff=false;
                        cam.GetUniversalAdditionalCameraData().renderPostProcessing=false;
                        lines.Add($"  original renderers, post disabled: {Measure():P2}");
                        return;
                    }
                    // Isolate the offending effect(s). More than one torch can independently reproduce the bloom.
                    int reads=0;
                    void Isolate(Renderer[] group)
                    {
                        if(group.Length==0 || reads>=18) return;
                        foreach(var r in group) r.forceRenderingOff=false;
                        float contribution=Measure()-floor; reads++;
                        foreach(var r in group) r.forceRenderingOff=true;
                        if(contribution<Math.Max(.025f,(baseline-floor)*.12f)) return;
                        if(group.Length==1) {lines.Add($"  {Hierarchy(group[0].transform)} alone adds {contribution:P2} white coverage");return;}
                        if(reads>=16) {lines.Add($"  contributors among {Hierarchy(group[0].transform)} through {Hierarchy(group[group.Length-1].transform)}");return;}
                        int mid=group.Length/2; Isolate(group.Take(mid).ToArray());Isolate(group.Skip(mid).ToArray());
                    }
                    Isolate(candidates);
                }
                finally { RenderPipelineManager.beginCameraRendering-=Pin; }
            }
            finally
            {
                coldProbe=string.Join("\n",lines); Debug.Log(Prefix+coldProbe);
                if(quality!=QualitySettings.GetQualityLevel())QualitySettings.SetQualityLevel(quality,true);
                ShaderUtil.allowAsyncCompilation=asyncShaders;UnityEngine.Random.state=random;
            }
        }
    }
}
