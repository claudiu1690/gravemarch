using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using D = System.Drawing;
using Object = UnityEngine.Object;

namespace Gravemarch.CoreEditor
{
    // Add hard asset references to the build's copy of Boot, after Core's normal library generation.
    // This runs for the lane player and the merged player, without saving the source scene.
    public sealed class R39OpeningBuildClips : IProcessSceneWithReport
    {
        public int callbackOrder => 0;
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || scene.path != "Assets/Gravemarch/Core/Scenes/Boot.unity") return;
            var holder = new GameObject("Opening animation clips");
            SceneManager.MoveGameObjectToScene(holder, scene);
            holder.AddComponent<BattleOpening>().clips = GMR39Opening.ShippingTakes();
        }
    }

    public static class GMR39Opening
    {
        const int Fps = 30, Window = Fps / 2, Columns = 6;
        const int Width = 960, Height = 540, Caption = 32;
        const string Field = "Battle_ColdHarrow";
        const string Looks = "Assets/Synty/AnimationIdles/Animations/Sidekick/Masculine/Look/Actions/";
        const string Emotions = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Social/Emotions/";
        static readonly string[] Bodies = { "SkeletonSpecies_01", "FantasySkeletons_03", "CH_Thrall_A" };
        static string Number(float value) => value.ToString("0.000", CultureInfo.InvariantCulture);
        static void Log(string message) => Debug.Log("[Gate0] " + message);

        internal static AnimationClip[] ShippingTakes() => new[] { "L_Scared", "R_Scared", "L", "R", "Down" }
            .Select(part => LoadTake(Looks + BattleOpeningPrefix + part + "_Masc")).ToArray();

        const string BattleOpeningPrefix = "A_MOD_IDL_Look_";

        [InitializeOnLoadMethod]
        static void RegisterForEditorPlay()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode) Library.RegisterOpeningClips(ShippingTakes());
            };
        }

        public static void Player() => GMCoreBuild.BuildExe(false, "Builds/Player_r39_opening/Gravemarch.exe");

        public static void RenderStartle()
        {
            if (!Application.isBatchMode || Application.isPlaying || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("Use Tools/RunUnity.ps1 in batch edit mode with a graphics device.");
            var candidates = new[] { Looks + "A_MOD_IDL_Look_L_Scared_Masc", Looks + "A_MOD_IDL_Look_R_Scared_Masc",
                Emotions + "HumanM@Fear01" }.Select(LoadTake).ToArray();
            var references = new[] { "A_MOD_IDL_Look_L_Masc", "A_MOD_IDL_Look_R_Masc", "A_MOD_IDL_Look_Down_Masc" }
                .Select(name => LoadTake(Looks + name)).ToArray();
            string root = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "docs", "shots", "round39", "opening", "gate0");
            // Each launch has its own directory, so a partial run can never supply a later run's frames.
            string dir = Path.Combine(root, "run_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fffffff", CultureInfo.InvariantCulture));
            Directory.CreateDirectory(dir);
            Log("output " + dir);
            var oldActive = RenderTexture.active;
            bool oldAsync = ShaderUtil.allowAsyncCompilation;
            var random = UnityEngine.Random.state;
            EditorSceneManager.OpenScene("Assets/Gravemarch/World/Scenes/" + Field + ".unity", OpenSceneMode.Single);
            var owned = new List<Object>();
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                UnityEngine.Random.InitState(39);
                Physics.SyncTransforms();
                var cam = MakeCamera(owned);
                var rig = cam.gameObject.AddComponent<CameraRig>();
                rig.cam = cam;
                var marker = GameObject.Find("HeroStart");
                if (!marker) throw new InvalidDataException(Field + " is missing HeroStart.");
                var start = marker.transform;
                Vector3 foot = ClearMark(rig, start, out float yaw);
                BodyLamp("Body key", BodyLight.Tint(Field), BodyLight.Key, 38, yaw - 28);
                BodyLamp("Body top", new Color32(0xdc, 0xe6, 0xff, 255), BodyLight.Top, 78, yaw + 180);
                var horde = new GameObject("Gate 0 horde").AddComponent<Horde>();
                var bodies = Bodies.Select(key => new Body(horde, key, foot, yaw, owned)).ToArray();
                foot = bodies[0].enemy.Pos;
                SetCamera(cam, rig, foot, yaw, false);
                Log($"{Field} mark {foot:F3}, battle eye {cam.transform.position:F3}, height above mark {Number(cam.transform.position.y - foot.y)} m, " +
                    $"pitch {rig.highPitch} yaw {yaw} vertical FOV {cam.fieldOfView}, distance {rig.highDistMin} m; {Width}x{Height} full field per view");
                SetCamera(cam, rig, foot, yaw, true);
                Log($"close eye {cam.transform.position:F3}, pitch {cam.transform.eulerAngles.x:F1} yaw {yaw} vertical FOV {cam.fieldOfView}");
                cam.Render(); // synchronous shader and renderer warm-up on the field
                foreach (var clip in candidates) Capture(dir, cam, rig, bodies, clip, yaw, false);
                foreach (var clip in references) Capture(dir, cam, rig, new[] { bodies[0] }, clip, yaw, true);
            }
            finally
            {
                RenderTexture.active = oldActive;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                foreach (var item in owned) if (item) Object.DestroyImmediate(item);
                ShaderUtil.allowAsyncCompilation = oldAsync;
                UnityEngine.Random.state = random;
            }
            Log("complete 3 candidate sheets and sequences, 3 wander sheets and sequences");
        }

        static AnimationClip LoadTake(string stem)
        {
            var clip = GMCoreBuild.FbxClip(stem + ".fbx");
            if (!clip || clip.name != Path.GetFileName(stem) || !clip.humanMotion || clip.length < .5f)
                throw new InvalidDataException("Expected the named humanoid take, at least 0.5 s long, in " + stem);
            return clip;
        }

        static Camera MakeCamera(List<Object> owned)
        {
            var cam = new GameObject("Gate 0 camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.enabled = false;
            cam.nearClipPlane = .1f;
            cam.farClipPlane = 600;
            cam.aspect = (float)Width / Height;
            cam.clearFlags = RenderSettings.skybox ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.requiresDepthTexture = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            owned.Add(target);
            if (!target.Create()) throw new InvalidOperationException("Could not allocate camera render target.");
            cam.targetTexture = target;
            return cam;
        }

        static void BodyLamp(string name, Color tint, float power, float pitch, float yaw)
        {
            var lamp = new GameObject(name).AddComponent<Light>();
            lamp.type = LightType.Directional;
            lamp.color = tint;
            lamp.intensity = power;
            lamp.shadows = LightShadows.None;
            lamp.renderingLayerMask = (int)BodyLight.BodiesLayer;
            lamp.GetUniversalAdditionalLightData().renderingLayers = BodyLight.BodiesLayer;
            lamp.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
        }

        static void SetCamera(Camera cam, CameraRig rig, Vector3 foot, float yaw, bool close)
        {
            // Fully zoomed-out, low-crowd Hold endpoint of CameraRig.RigPose/HighPose.
            var forward = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var aim = close ? foot + Vector3.up * .98f : foot + Vector3.up * 1.05f - forward * 1.2f;
            var rotation = Quaternion.Euler(close ? 12f : rig.highPitch, yaw, 0);
            cam.fieldOfView = close ? 34f : rig.highFov;
            var eye = aim + rotation * Vector3.back * (close ? 4.4f : rig.highDistMin);
            if (!close && CameraRig.GroundBelow(eye, out float ground))
                eye.y = Mathf.Max(eye.y, ground + CameraRig.GroundClear);
            cam.transform.SetPositionAndRotation(eye, rotation);
        }

        static Vector3 ClearMark(CameraRig rig, Transform start, out float yaw)
        {
            // Cold Harrow's landmark review position, then the clear hero approach. Use one
            // mark and heading for every exposure, including the soldier and demon comparisons.
            foreach (var mark in new[] { new Vector3(1, 0, -8), start.position + start.forward * 5, start.position })
            {
                var foot = mark;
                if (!CameraRig.GroundBelow(mark, out foot.y)) continue;
                foot.y = Horde.GroundY(foot, foot.y);
                foreach (float offset in new[] { 0f, 45f, -45f, 90f, -90f, 180f })
                {
                    yaw = start.eulerAngles.y + offset;
                    bool clear = true;
                    foreach (bool close in new[] { false, true })
                    {
                        SetCamera(rig.cam, rig, foot, yaw, close);
                        var eye = rig.cam.transform.position;
                        foreach (float h in new[] { .18f, .95f, 1.75f })
                            if (Physics.Linecast(eye, foot + Vector3.up * h, CameraRig.CameraMask, QueryTriggerInteraction.Ignore))
                                clear = false;
                    }
                    if (clear) return foot;
                }
            }
            throw new InvalidOperationException("Could not find clear battle and close sight lines on Cold Harrow.");
        }

        sealed class Body
        {
            public readonly string key;
            public readonly Enemy enemy;
            readonly Anim anim;
            readonly Transform hips, spine, head;
            readonly List<(SkinnedMeshRenderer skin, Mesh mesh)> skins = new();
            readonly MeshRenderer[] visible;

            public Body(Horde horde, string key, Vector3 mark, float yaw, List<Object> owned)
            {
                this.key = key;
                var kind = key == "CH_Thrall_A" ? EnemyKind.CinderThrall : EnemyKind.Skeleton;
                var fixedKind = kind.With(kind.id, kind.name, new[] { key }, kind.scale);
                enemy = horde.Spawn(fixedKind, mark, Quaternion.Euler(0, yaw + 160, 0), false, 1, 1);
                if (!enemy || enemy.name != key) throw new InvalidDataException("Horde could not spawn " + key);
                anim = enemy.GetComponentInChildren<Anim>();
                var a = anim.GetComponent<Animator>();
                if (!anim.Ready || fixedKind.Animations.legacy || !a.avatar || !a.avatar.isValid || !a.isHuman)
                    throw new InvalidDataException("Missing production graph or humanoid avatar on " + key);
                a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                hips = a.GetBoneTransform(HumanBodyBones.Hips);
                spine = a.GetBoneTransform(HumanBodyBones.Spine);
                head = a.GetBoneTransform(HumanBodyBones.Head);
                if (!hips || !spine || !head) throw new InvalidDataException("Missing motion landmarks on " + key);

                // In batch edit mode there is no player skinning update between Camera.Render calls.
                // Bake the evaluated pose into a reusable mesh in each skin's own coordinate system.
                foreach (var skin in enemy.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (!skin.enabled || !skin.sharedMesh || skin.forceRenderingOff) continue;
                    var mesh = new Mesh { name = key + " proof skin" };
                    owned.Add(mesh);
                    var proxy = new GameObject(mesh.name) { layer = skin.gameObject.layer };
                    proxy.transform.SetParent(skin.transform, false);
                    proxy.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = proxy.AddComponent<MeshRenderer>();
                    r.sharedMaterials = skin.sharedMaterials;
                    r.shadowCastingMode = skin.shadowCastingMode;
                    r.receiveShadows = skin.receiveShadows;
                    r.renderingLayerMask = skin.renderingLayerMask;
                    var properties = new MaterialPropertyBlock();
                    skin.GetPropertyBlock(properties);
                    r.SetPropertyBlock(properties);
                    skin.updateWhenOffscreen = true;
                    skin.forceRenderingOff = true;
                    skins.Add((skin, mesh));
                }
                if (skins.Count == 0) throw new InvalidDataException("No drawable skin on " + key);
                visible = enemy.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled && !r.forceRenderingOff).ToArray();
                var copies = new Dictionary<Material, Material>();
                foreach (var r in visible)
                {
                    r.renderingLayerMask |= BodyLight.BodiesLayer;
                    r.sharedMaterials = r.sharedMaterials.Select(m => LitCopy(m, copies, owned)).ToArray();
                }
                Show(false);
                Log($"body {key} prefab {AssetDatabase.GetAssetPath(Library.GetModel(key).prefab)}, avatar {a.avatar.name}, set {fixedKind.Animations.id}, scale {kind.scale}, skins {skins.Count}");
            }

            // BodyLight.Glow's self-light, on transient copies only.
            static Material LitCopy(Material m, Dictionary<Material, Material> copies, List<Object> owned)
            {
                if (!m || m.renderQueue >= 3000 || !m.HasProperty("_EmissionColor") ||
                    m.IsKeywordEnabled("_EMISSION") && m.GetColor("_EmissionColor").maxColorComponent > BodyLight.Self) return m;
                if (copies.TryGetValue(m, out var lit)) return lit;
                lit = new Material(m);
                copies.Add(m, lit);
                owned.Add(lit);
                if (lit.HasProperty("_EmissionMap")) lit.SetTexture("_EmissionMap", m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : m.mainTexture);
                lit.SetColor("_EmissionColor", new Color(BodyLight.Self, BodyLight.Self, BodyLight.Self, 1));
                lit.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                lit.EnableKeyword("_EMISSION");
                return lit;
            }

            public void Show(bool on) { foreach (var r in visible) r.forceRenderingOff = !on; }
            public void Sample(AnimationClip clip, int frame) => anim.SampleEnemyPose(-1, clip, frame / (float)Fps);
            public void Bake() { foreach (var pair in skins) pair.skin.BakeMesh(pair.mesh, false); }

            public float[] Travel(AnimationClip clip, int count)
            {
                var sum = new float[count];
                Quaternion prevRoot = default, prevSpine = default, prevHead = default;
                for (int f = 0; f < count; f++)
                {
                    Sample(clip, f);
                    var root = hips.rotation;
                    var torso = Quaternion.Inverse(root) * spine.rotation;
                    var look = Quaternion.Inverse(spine.rotation) * head.rotation;
                    if (f > 0) sum[f] = sum[f - 1] + Quaternion.Angle(prevRoot, root) +
                        Quaternion.Angle(prevSpine, torso) + Quaternion.Angle(prevHead, look);
                    prevRoot = root; prevSpine = torso; prevHead = look;
                }
                return sum;
            }
        }

        static int BestWindow(float[][] travel)
        {
            int best = 0;
            float high = -1;
            for (int f = 0; f + Window < travel[0].Length; f++)
            {
                float score = travel.Sum(t => t[f + Window] - t[f]);
                if (score > high) { high = score; best = f; }
            }
            return best;
        }

        static void Capture(string dir, Camera cam, CameraRig rig, Body[] bodies, AnimationClip clip, float yaw, bool reference)
        {
            int count = Mathf.CeilToInt(clip.length * Fps - .0001f);
            if (count <= Window) throw new InvalidDataException("Too few video samples on " + clip.name);
            int first = 0, last = count - 1;
            if (!reference)
            {
                var travel = bodies.Select(body => body.Travel(clip, count)).ToArray();
                first = BestWindow(travel);
                last = first + Window;
                for (int b = 0; b < bodies.Length; b++)
                {
                    float[] motion = travel[b];
                    int own = BestWindow(new[] { motion });
                    Log($"{clip.name} {bodies[b].key} window {Number(first / (float)Fps)}-{Number(last / (float)Fps)} s; frames {first}-{last} inclusive at 30 fps; " +
                        $"max total hips, spine/hips and head/spine angular travel across the three rigs; this rig {Number(motion[last] - motion[first])} degrees, " +
                        $"individual peak {own}-{own + Window} ({Number(motion[own + Window] - motion[own])} degrees)");
                }
            }
            var frames = Enumerable.Range(0, Columns).Select(i => first + Mathf.RoundToInt(i * (last - first) / (Columns - 1f))).ToArray();
            Log($"{clip.name} duration {Number(clip.length)} s; source {clip.frameRate} fps, {count} video samples at {Fps} fps, from frame 0; sheet frames {string.Join(",", frames)}");

            string sequence = Path.Combine(dir, clip.name);
            Directory.CreateDirectory(sequence);
            var mosaic = new Texture2D(Width * bodies.Length, Height * 2, TextureFormat.RGB24, false);
            try
            {
                using var sheet = new D.Bitmap(Width * Columns, (Height + Caption) * bodies.Length * 2);
                using var g = D.Graphics.FromImage(sheet);
                using var font = new D.Font("Segoe UI", 19, D.FontStyle.Regular, D.GraphicsUnit.Pixel);
                g.Clear(D.Color.FromArgb(24, 22, 28));
                for (int f = 0; f < count; f++)
                {
                    int col = Array.IndexOf(frames, f);
                    for (int b = 0; b < bodies.Length; b++)
                    {
                        var body = bodies[b];
                        body.Sample(clip, f);
                        body.Bake();
                        body.Show(true);
                        for (int view = 0; view < 2; view++)
                        {
                            SetCamera(cam, rig, body.enemy.Pos, yaw, view == 1);
                            cam.Render();
                            RenderTexture.active = cam.targetTexture;
                            mosaic.ReadPixels(new Rect(0, 0, Width, Height), b * Width, (1 - view) * Height, false);
                        }
                        body.Show(false);
                    }
                    byte[] png = mosaic.EncodeToPNG();
                    File.WriteAllBytes(Path.Combine(sequence, $"frame_{f:D5}.png"), png);
                    if (col < 0) continue;
                    using var stream = new MemoryStream(png);
                    using var grid = new D.Bitmap(stream);
                    for (int b = 0; b < bodies.Length; b++)
                    for (int view = 0; view < 2; view++)
                    {
                        int x = col * Width, y = (2 * b + view) * (Height + Caption);
                        g.DrawImage(grid, new D.Rectangle(x, y + Caption, Width, Height), b * Width, view * Height, Width, Height, D.GraphicsUnit.Pixel);
                        string label = $"{clip.name}    {bodies[b].key} / {(view == 0 ? "battle" : "close")}    f{f}    {Number(f / (float)Fps)} s";
                        g.DrawString(label, font, D.Brushes.WhiteSmoke, x + 7, y + 3);
                    }
                }
                g.Flush();
                sheet.Save(Path.Combine(dir, clip.name + ".png"), D.Imaging.ImageFormat.Png);
                Log($"sequence {clip.name} frames {count} fps {Fps} size {mosaic.width}x{mosaic.height}");
                if (reference) Log($"reference {clip.name} {bodies[0].key} 6 full-clip samples at both cameras");
            }
            finally { Object.DestroyImmediate(mosaic); }
        }
    }
}
