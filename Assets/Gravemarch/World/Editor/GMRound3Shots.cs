using System;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    public static class GMRound3Shots
    {
        const int Width = 1920, Height = 1080;
        const string Output = "Logs/r3_shots";
        const string Title = "Title_WightGate";
        const string HeroStandIn = "Assets/Synty/SidekickCharacters/Characters/FantasyKnights/FantasyKnights_03/FantasyKnights_03.prefab";

        static readonly string[] Scenes =
        {
            "Battle_ColdHarrow", "Battle_KeepTerrace", "Battle_GallowsHeath",
            "Battle_Scorchmoor", "Battle_CinderSeat", "Battle_PaleKeep", Title
        };

        public static void Run()
        {
            MarchFieldCapture.InEditorScenes(() =>
            {
                Directory.CreateDirectory(Output);
                foreach (string scene in Scenes)
                {
                    CaptureScene(scene, true);
                    CaptureScene(scene, false);
                }
            });
        }

        static void CaptureScene(string scene, bool before)
        {
            var opened = EditorSceneManager.OpenScene(WorldKit.SceneDir + scene + ".unity");
            var graph = PlayableGraph.Create("Round 3 capture poses");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var preview = new GameObject("Round 3 capture only") { hideFlags = HideFlags.DontSave };
            VolumeProfile baselineProfile = null;
            try
            {
                Camera camera;
                if (scene == Title)
                {
                    camera = GameObject.Find("TitleCamera").GetComponent<Camera>();
                    camera.aspect = Width / (float)Height;
                }
                else
                {
                    camera = MarchFieldCapture.CaptureCamera(Width, Height);
                    camera.transform.SetParent(preview.transform, false);
                    var markers = opened.GetRootGameObjects().Select(root => root.GetComponent<BattleMarkers>()).Single(b => b);
                    var start = markers.heroStart;
                    float yaw = start.eulerAngles.y;
                    R35FieldShots.GamePose(camera, start.position + Vector3.up * .05f, yaw, true);
                    Physics.SyncTransforms();
                    if (before) baselineProfile = ApplyRound2Lighting(scene, markers.transform);
                    var tint = before && scene == "Battle_Scorchmoor"
                        ? (Color)new Color32(0xFF, 0xDC, 0xC8, 0xFF) : BodyLight.Tint(scene);
                    StageBodies(preview.transform, graph, scene, start.position, yaw, tint);

                    // Match BattleSky's opening bearing correction at the default camera heading.
                    var sun = RenderSettings.sun;
                    if (sun && scene != "Battle_PaleKeep")
                    {
                        var angles = sun.transform.eulerAngles;
                        float separation = Mathf.Abs(Mathf.DeltaAngle(yaw, angles.y + 180f));
                        if (separation < 100f || separation > 130f)
                            sun.transform.rotation = Quaternion.Euler(angles.x, yaw - 65f, 0);
                    }
                }

                graph.Evaluate(0);
                foreach (var ps in Object.FindObjectsByType<ParticleSystem>())
                {
                    ps.useAutoRandomSeed = false;
                    ps.randomSeed = 2711;
                }
                WorldKit.SimulateParticles(3.25f);
                var frame = MarchFieldCapture.Capture(camera, Width, Height);
                try
                {
                    string name = scene + (before ? "_before" : "_after");
                    File.WriteAllBytes(Path.Combine(Output, name + ".png"), frame.EncodeToPNG());
                    Report(name, frame);
                }
                finally { Object.DestroyImmediate(frame); }
            }
            finally
            {
                graph.Destroy();
                Object.DestroyImmediate(preview);
                if (baselineProfile)
                {
                    foreach (var component in baselineProfile.components) Object.DestroyImmediate(component);
                    Object.DestroyImmediate(baselineProfile);
                }
            }
        }

        // Restore the round-two values only in the open capture scene. Volume.profile clones the shared asset.
        static VolumeProfile ApplyRound2Lighting(string scene, Transform field)
        {
            if (scene == "Battle_CinderSeat")
            {
                RenderSettings.fogColor = new Color(.12f, .06f, .06f);
                RenderSettings.ambientGroundColor = new Color(.16f, .07f, .04f);
            }
            if (scene != "Battle_Scorchmoor") return null;

            var lighting = field.Find("Lighting");
            var rim = lighting.Find("Light through the smoke").GetComponent<Light>();
            var fill = lighting.Find("Reflected lava").GetComponent<Light>();
            rim.color = new Color(1f, .83f, .66f);
            rim.intensity = 1.45f;
            fill.color = WorldKit.Hex("FF652D");
            fill.intensity = .25f;
            foreach (var vent in field.Find("Lights").GetComponentsInChildren<Light>())
            {
                if (vent.name != "Lava at the basalt foot" || vent.type != LightType.Point) continue;
                vent.color = new Color(1f, .45f, .12f);
                vent.range = 15f;
                vent.intensity = 12f;
            }
            RenderSettings.ambientSkyColor = new Color(.35f, .38f, .43f);
            RenderSettings.ambientEquatorColor = new Color(.20f, .15f, .15f);
            RenderSettings.ambientGroundColor = new Color(.20f, .08f, .04f);
            RenderSettings.reflectionIntensity = .35f;
            RenderSettings.fogColor = new Color(.17f, .10f, .09f);
            RenderSettings.fogStartDistance = 55f;
            RenderSettings.fogEndDistance = 190f;

            var profile = lighting.Find("PostFX").GetComponent<Volume>().profile;
            if (profile.TryGet<ColorAdjustments>(out var adjust))
            {
                adjust.postExposure.Override(.05f);
                adjust.contrast.Override(17f);
                adjust.saturation.Override(18f);
            }
            if (profile.TryGet<ShadowsMidtonesHighlights>(out var range))
            {
                range.shadows.Override(new Vector4(.98f, 1f, 1.02f, 0));
                range.midtones.Override(new Vector4(1f, 1f, 1f, 0));
                range.highlights.Override(new Vector4(1.05f, 1f, .92f, 0));
            }
            if (profile.TryGet<Bloom>(out var bloom)) bloom.intensity.Override(.35f);
            if (profile.TryGet<SplitToning>(out var split)) split.active = true;
            return profile;
        }

        static void StageBodies(Transform parent, PlayableGraph graph, string scene, Vector3 start, float yaw, Color tint)
        {
            var heading = Quaternion.Euler(0, yaw, 0);
            AddBody(parent, graph, HeroStandIn, start + Vector3.up * .05f, heading, "k_idle", .3f);

            const string skeleton = "Assets/Gravemarch/Core/Generated/Prefabs/GM_SkeletonSpecies_01.prefab";
            var offsets = new[] { new Vector3(-2.3f, 0, 3.2f), new Vector3(2.6f, 0, 4f), new Vector3(.3f, 0, 6f) };
            for (int i = 0; i < offsets.Length; i++)
            {
                var foot = start + heading * offsets[i];
                if (NavMesh.SamplePosition(foot, out var walkable, 2f, NavMesh.AllAreas))
                    foot = walkable.position;
                else if (Physics.Raycast(foot + Vector3.up * 3f, Vector3.down, out var ground, 6f, 1))
                    foot = ground.point;
                else
                {
                    Debug.LogWarning($"[Round3Shots] No ground under skeleton stand-in {i + 1} in {scene}.");
                    continue;
                }
                AddBody(parent, graph, skeleton, foot, Quaternion.Euler(0, yaw + 180f, 0), "e_walk", .2f + i * .23f);
            }

            AddBodyLight(parent, "Body key", tint, BodyLight.Key, 38f, yaw - 28f);
            AddBodyLight(parent, "Body top", new Color32(0xDC, 0xE6, 0xFF, 0xFF), BodyLight.Top, 78f, yaw + 180f);
        }

        static void AddBody(Transform parent, PlayableGraph graph, string path, Vector3 foot, Quaternion facing, string animation, float phase)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) throw new FileNotFoundException("Missing capture stand-in", path);
            var body = Object.Instantiate(prefab, parent);
            body.transform.SetPositionAndRotation(foot, facing);
            foreach (var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skin.updateWhenOffscreen = true;
                skin.renderingLayerMask |= BodyLight.BodiesLayer;
            }

            var animator = body.GetComponentInChildren<Animator>();
            var clip = Library.AnimClip(animation);
            if (!animator || !clip) return;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var playable = AnimationClipPlayable.Create(graph, clip);
            AnimationPlayableOutput.Create(graph, body.name, animator).SetSourcePlayable(playable);
            playable.SetTime(clip.length * phase);
        }

        static void AddBodyLight(Transform parent, string name, Color color, float intensity, float pitch, float yaw)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.renderingLayerMask = (int)BodyLight.BodiesLayer;
            light.GetUniversalAdditionalLightData().renderingLayers = BodyLight.BodiesLayer;
        }

        static void Report(string name, Texture2D frame)
        {
            var linear = new float[256];
            for (int i = 0; i < linear.Length; i++) linear[i] = Mathf.GammaToLinearSpace(i / 255f);
            double luminance = 0, saturation = 0, warmth = 0;
            var pixels = frame.GetPixels32();
            foreach (var pixel in pixels)
            {
                float r = linear[pixel.r], g = linear[pixel.g], b = linear[pixel.b];
                luminance += .2126 * r + .7152 * g + .0722 * b;
                warmth += r - b;
                int max = Math.Max(pixel.r, Math.Max(pixel.g, pixel.b));
                int min = Math.Min(pixel.r, Math.Min(pixel.g, pixel.b));
                if (max > 0) saturation += (max - min) / (double)max;
            }
            Debug.Log(FormattableString.Invariant($"[Round3Shots] {name} mean luminance={luminance / pixels.Length:F5} mean HSV saturation={saturation / pixels.Length:F5} mean linear R-B={warmth / pixels.Length:F5}"));
        }
    }
}
