using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Gravemarch.CoreEditor
{
    public static class GMPathsGate0
    {
        const string Plan = "docs/briefs/knight_paths_fx_plan.md";
        const string Output = "Logs/pathsgate0";
        const string Arena = "Assets/Gravemarch/World/Scenes/Battle_ColdHarrow.unity";
        const int Width = 960, Height = 540, CrowdSize = 25;
        const float GroundWidth = 11.5f, ClearRadius = GroundWidth * .5f;
        const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly float[] Times = { .05f, .15f, .3f, .6f };
        static readonly CultureInfo Culture = CultureInfo.InvariantCulture;
        static readonly Regex Id = new(@"^(?<note>[1-9][0-9]*)[a-z]+$");
        static readonly Regex Number = new(@"^([0-9]+(?:\.[0-9]+)?)(?:\s+to\s+([0-9]+(?:\.[0-9]+)?))?(?![0-9.])");
        static readonly Regex Dimension = new(@"([0-9]+(?:\.[0-9]+)?)(?:\s+to\s+([0-9]+(?:\.[0-9]+)?))?\s*(cm|m)\b(?:\s+(tall|wide|radius))?");

        readonly struct Row
        {
            public readonly int Note;
            public readonly string Id, Key, Moment, Path, Layers, Scale, Tint;

            public Row(int note, string id, string key, string moment, string path, string layers, string scale, string tint)
            {
                Note = note;
                Id = id;
                Key = key;
                Moment = moment;
                Path = path;
                Layers = layers;
                Scale = scale;
                Tint = tint;
            }
        }

        // Section 3 names these base references. The current prefab is resolved at execution time.
        static readonly string[][] BaseKeys =
        {
            new[] { "weapon.slash" }, new[] { "harvest.primary" }, new[] { "harvest.primary" },
            new[] { "rimesweep.primary" }, new[] { "shatterblow.primary" }, new[] { "rimestomp.boot" },
            new[] { "markingthrust.foe" }, new[] { "markingthrust.primary" },
            new[] { "headsmansleap.primary" }, new[] { "headsmansleap.primary" },
            new[] { "doomingblow.star", "doomingblow.feet", "doomingblow.strand" },
            new[] { "doomingblow.blade" }, new[] { "doomingblow.blade" }, new[] { "zone_hex" },
            new[] { "warcry.mouth" }, new[] { "warcry.mouth" }, new[] { "gravequake.primary" },
            new[] { "gravequake.spikes" }, new[] { "ward_iron" }
        };

        public static void Render()
        {
            Directory.CreateDirectory(Output);
            using var log = new StreamWriter(Path.Combine(Output, "gate0.log")) { AutoFlush = true };
            var rows = ReadRows(log);
            if (rows.Count == 0) throw new InvalidDataException("No candidate rows found in section 4 of " + Plan);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("Paths Gate 0 requires a graphics device. Run batchmode without -nographics.");
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Paths Gate 0 runs in Edit Mode.");

            var previous = SceneManager.GetActiveScene();
            var existing = SceneManager.GetSceneByPath(Arena);
            bool reopen = existing.IsValid() && existing.isLoaded;
            if (reopen && existing.isDirty) throw new InvalidOperationException("Save the open Cold Harrow scene before auditioning.");
            Scene temporary = default, arena = default;
            bool unloadedExisting = false;
            bool asyncShaders = ShaderUtil.allowAsyncCompilation;
            bool forceTextures = Texture.streamingTextureForceLoadAll;
            int missing = 0, untextured = 0, errors = 0;
            try
            {
                if (reopen)
                {
                    temporary = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                    if (!EditorSceneManager.CloseScene(existing, true))
                        throw new InvalidOperationException("Could not unload the open Cold Harrow scene.");
                    unloadedExisting = true;
                }
                arena = EditorSceneManager.OpenScene(Arena, OpenSceneMode.Additive);
                SceneManager.SetActiveScene(arena);
                ShaderUtil.allowAsyncCompilation = false;
                Texture.streamingTextureForceLoadAll = true;
                using var stage = new Stage(arena, log);
                stage.Build();
                var notes = rows.GroupBy(row => row.Note).ToDictionary(group => group.Key, group => group.ToArray());
                foreach (int note in notes.Keys.Union(Enumerable.Range(1, BaseKeys.Length)).OrderBy(number => number))
                {
                    var candidates = notes.GetValueOrDefault(note) ?? Array.Empty<Row>();
                    var comparisons = note <= BaseKeys.Length ? BaseKeys[note - 1].Select(key => Current(note, key)).ToArray() : Array.Empty<Row>();
                    var sheet = new Texture2D(Width * Times.Length, Height * 2 * (comparisons.Length + candidates.Length), TextureFormat.RGB24, false);
                    try
                    {
                        int band = 0;
                        foreach (var row in comparisons.Concat(candidates))
                        {
                            bool comparison = band < comparisons.Length;
                            var strip = new Texture2D(sheet.width, 2 * Height, TextureFormat.RGB24, false);
                            try
                            {
                                var prefab = row.Path.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<GameObject>(row.Path);
                                string status = prefab ? "rendered" : "missing";
                                int maxAlive = 0;
                                bool textured = false;
                                try
                                {
                                    (maxAlive, textured) = stage.Capture(row, prefab, strip, status);
                                }
                                catch (Exception exception)
                                {
                                    status = "error";
                                    log.WriteLine($"  {row.Id} {row.Key}: {exception.Message}");
                                    stage.Capture(row, null, strip, status);
                                }
                                if (!comparison)
                                {
                                    File.WriteAllBytes(Path.Combine(Output, row.Id + ".png"), strip.EncodeToPNG());
                                    if (status == "missing") missing++;
                                    if (status == "error") errors++;
                                    if (status == "rendered" && !textured) untextured++;
                                }
                                sheet.SetPixels32(0, sheet.height - (++band * strip.height), strip.width, strip.height, strip.GetPixels32());
                                log.WriteLine($"{row.Id} {status} {row.Path} particles={maxAlive} textured={(textured ? "yes" : "no")}");
                            }
                            finally { Object.DestroyImmediate(strip); }
                        }
                        File.WriteAllBytes(Path.Combine(Output, $"note_{note}.png"), sheet.EncodeToPNG());
                    }
                    finally { Object.DestroyImmediate(sheet); }
                }
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = asyncShaders;
                Texture.streamingTextureForceLoadAll = forceTextures;
                if (arena.IsValid() && arena.isLoaded) EditorSceneManager.CloseScene(arena, true);
                if (unloadedExisting)
                {
                    var reopened = EditorSceneManager.OpenScene(Arena, OpenSceneMode.Additive);
                    if (previous == existing) previous = reopened;
                }
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                if (temporary.IsValid() && temporary.isLoaded) EditorSceneManager.CloseScene(temporary, true);
            }

            log.WriteLine($"Candidate errors={errors}");
            string summary = $"Gate0 complete | rows={rows.Count} missing={missing} untextured={untextured}";
            log.WriteLine(summary);
            Debug.Log(summary);
        }

        static List<Row> ReadRows(TextWriter log)
        {
            var rows = new List<Row>();
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool inSection = false;
            int lineNumber = 0;
            foreach (string line in File.ReadLines(Plan))
            {
                lineNumber++;
                string text = line.Trim();
                if (text.StartsWith("## ", StringComparison.Ordinal))
                {
                    if (inSection) break;
                    inSection = text.StartsWith("## 4.", StringComparison.Ordinal);
                }
                if (!inSection || !text.StartsWith("|", StringComparison.Ordinal)) continue;
                var cells = Regex.Split(text.Trim('|'), @"(?<!\\)\|")
                    .Select(cell => cell.Trim().Trim('`').Replace(@"\|", "|")).ToArray();
                if (cells[0] == "ID" || Regex.IsMatch(cells[0], @"^:?-+:?$")) continue;
                var id = Id.Match(cells[0]);
                if (cells.Length != 7 || !text.EndsWith("|", StringComparison.Ordinal) || !id.Success ||
                    !int.TryParse(id.Groups["note"].Value, out int note) || cells.Any(string.IsNullOrWhiteSpace) ||
                    !cells[3].StartsWith("Assets/", StringComparison.Ordinal) || !cells[3].EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) ||
                    !ids.Add(cells[0]))
                {
                    log.WriteLine($"Skipped unparseable section 4 row at line {lineNumber}: {text}");
                    continue;
                }
                rows.Add(new Row(note, cells[0], cells[1], cells[2], cells[3], cells[4], cells[5], cells[6]));
            }
            return rows;
        }

        static Row Current(int note, string key)
        {
            var binding = KnightFxBuild.Kits.FirstOrDefault(entry => entry.key == key);
            string path = binding.path != null ? binding.path + ".prefab" : AssetDatabase.GetAssetPath(Library.Fx(key));
            string scale = key switch { "headsmansleap.primary" => "1.4", "gravequake.spikes" => "0.7", _ => "1.0" };
            string layers = key == "gravequake.primary" ? "FX_ShardRock_Explosion_01, FX_ShardRock_Smaller_01" : "all";
            return new Row(note, $"note {note} CURRENT", key, "base comparison", path ?? "", layers, scale, "none");
        }

        static bool Visible(Renderer renderer) => renderer.enabled && !renderer.forceRenderingOff &&
            (!(renderer is ParticleSystemRenderer particle) || particle.renderMode != ParticleSystemRenderMode.None ||
                particle.GetComponent<ParticleSystem>().trails.enabled);

        static string[] LayerNames(Row row)
        {
            // The plan uses descriptive names for the flipbook and embers in the fire prefabs.
            if (row.Id == "8d") return new[] { "FX_Fire_Blue_Small_01", "FX_Fire_Small_Embers_01" };
            if (row.Id == "8e") return new[] { "FX_Fire_Small_01", "FX_Fire_Small_Embers_01" };
            if (row.Id == "15b") return new[] { "FX_Flame_Booster_01", "FX_Flame_Booster_Embers_01" };
            if (row.Id == "10e") return new[] { "FX_Hell_Rocks_Floating_01" };
            string names = Regex.Replace(row.Layers, @"\([^)]*\)|\b(?:held|on the rise|only|low)\b", "");
            return names.Split(',', ';').Select(name => name.Trim()).Where(name => name.Length > 0).ToArray();
        }

        static bool LayerMatches(Row row, Renderer renderer, string name)
        {
            if (!string.Equals(renderer.name, name, StringComparison.OrdinalIgnoreCase)) return false;
            string parent = renderer.transform.parent?.name;
            if (row.Id == "3g") return parent == "Sword Slash 10" && UsesMesh("Slash4");
            if (row.Id == "9c" && name == "Dissolve") return parent == "Sword Slash 21";
            if (row.Id == "10b") return UsesMesh("QuadCV");
            if (row.Id == "10d" && name == "Derbis") return parent == "GroundCrack";
            return true;

            bool UsesMesh(string meshName) => renderer is ParticleSystemRenderer particles && particles.mesh &&
                (particles.mesh.name == meshName || Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(particles.mesh)) == meshName);
        }

        static float Value(string text) => float.Parse(text, NumberStyles.Float, Culture);

        static void Reset(ParticleSystem[] systems)
        {
            uint seed = 82;
            foreach (var system in systems)
            {
                system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                system.useAutoRandomSeed = false;
                system.randomSeed = seed++;
                system.Simulate(0, false, true, false);
            }
        }

        static Color Ink(string description)
        {
            if (description.Contains("pale breath") || description.Contains("pale edge") || description.Contains("pale core") || description.Contains("pale sparkles"))
                return new Color(.88f, .8f, .79f);
            if (description.Contains("frost white") || description.Contains("ice white") || description.Contains("frosted"))
                return new Color(.86f, .94f, 1f);
            if (description.Contains("ice blue")) return new Color(.55f, .78f, .95f);
            if (description.Contains("wine")) return new Color(.36f, .05f, .07f);
            if (description.Contains("soot")) return new Color(.06f, .055f, .05f);
            if (description.Contains("brass")) return new Color(.72f, .55f, .24f);
            if (description.Contains("gold")) return new Color(.85f, .68f, .32f);
            if (description.Contains("steel")) return new Color(.78f, .82f, .86f);
            if (description.Contains("bone") || description.Contains("ivory")) return new Color(.88f, .84f, .72f);
            if (description.Contains("dust")) return new Color(.59f, .51f, .39f);
            return Color.white;
        }

        static ParticleSystem.MinMaxGradient Neutral(ParticleSystem.MinMaxGradient authored)
        {
            static Color Grey(Color color)
            {
                float value = color.maxColorComponent;
                return new Color(value, value, value, color.a);
            }
            static Gradient GreyGradient(Gradient source)
            {
                if (source == null) return null;
                var gradient = new Gradient { mode = source.mode, colorSpace = source.colorSpace };
                gradient.SetKeys(source.colorKeys.Select(key => new GradientColorKey(Grey(key.color), key.time)).ToArray(), source.alphaKeys);
                return gradient;
            }
            if (authored.mode is ParticleSystemGradientMode.Color or ParticleSystemGradientMode.TwoColors)
            {
                authored.colorMin = Grey(authored.colorMin);
                authored.colorMax = Grey(authored.colorMax);
            }
            else
            {
                authored.gradientMin = GreyGradient(authored.gradientMin);
                authored.gradientMax = GreyGradient(authored.gradientMax);
            }
            return authored;
        }

        static bool TintCopy(Material material, Color primary, Color accent, float alpha)
        {
            // Select the shader's own inputs. Keep its texture bindings, blend mode and keywords.
            bool toolkit = material.HasProperty("_ShapeColor");
            bool applied = false;
            for (int i = 0; i < material.shader.GetPropertyCount(); i++)
            {
                if (material.shader.GetPropertyType(i) != ShaderPropertyType.Color) continue;
                string name = material.shader.GetPropertyName(i);
                Color? ink = name switch
                {
                    "_Color" when toolkit => Color.white,
                    "_Color" or "_BaseColor" or "_Tint" or "_TintColor" or "_Albedo_Color" or "_AlbedoColor" or
                    "_ShapeColor" or "_ColorCore" or "_ColorMid" or "_ColorBody" or "_MainColor" => primary,
                    "_Shape2Color" or "_Shape3Color" or "_ColorEdge" or "_ColorRoot" or "_ColorTip" or
                    "_EmissionColor" or "_GlowColor" or "_RimColor" or "_FadeBurnColor" => accent,
                    _ => null
                };
                if (!ink.HasValue) continue;
                var source = material.GetColor(name);
                var color = ink.Value * source.maxColorComponent;
                color.a = source.a * ((toolkit ? name == "_Color" : name is "_Color" or "_BaseColor" or "_Tint" or "_TintColor") ? alpha : 1f);
                material.SetColor(name, color);
                applied = true;
            }
            return applied;
        }

        sealed class Stage : IDisposable
        {
            readonly Scene scene;
            readonly TextWriter log;
            readonly GameObject root;
            readonly List<Mesh> baked = new();
            readonly Dictionary<Material, Material> bodyMaterials = new();
            Camera camera;
            RenderTexture target;
            Texture2D pixels;
            GameObject crowd;
            Text label;
            Vector3 centre, aim, across, cameraHome;

            public Stage(Scene scene, TextWriter log)
            {
                this.scene = scene;
                this.log = log;
                root = new GameObject("Knight Paths Gate 0");
            }

            public void Build()
            {
                ulong mask = EditorSceneManager.CalculateAvailableSceneCullingMask();
                EditorSceneManager.SetSceneCullingMask(scene, mask);
                var field = scene.GetRootGameObjects();
                var markers = field.SelectMany(go => go.GetComponentsInChildren<BattleMarkers>(true)).FirstOrDefault();
                if (!markers || !markers.heroStart) throw new InvalidOperationException("Cold Harrow has no hero start marker.");
                across = Vector3.ProjectOnPlane(markers.heroStart.forward, Vector3.up).normalized;
                aim = Vector3.Cross(Vector3.up, across).normalized;
                camera = Child("Camera C", root.transform).AddComponent<Camera>();
                camera.enabled = false;
                camera.overrideSceneCullingMask = mask;
                camera.nearClipPlane = .1f;
                camera.farClipPlane = 600f;
                camera.allowHDR = true;
                camera.clearFlags = RenderSettings.skybox ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
                camera.backgroundColor = RenderSettings.fogColor;
                var data = camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.requiresDepthTexture = data.requiresColorTexture = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                UseFieldVolume(field, data);
                target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
                pixels = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                camera.targetTexture = target;
                camera.aspect = (float)Width / Height;

                var (rotation, fov) = CameraCLens();
                camera.fieldOfView = fov;
                var focus = Vector3.up;
                float depth = ClearRadius / (camera.aspect * Mathf.Tan(fov * .5f * Mathf.Deg2Rad));
                var forward = rotation * Vector3.forward;
                var cameraOffset = focus - forward * (depth + Vector3.Dot(focus, forward));
                Physics.SyncTransforms();
                var scenery = field.SelectMany(go => go.GetComponentsInChildren<Renderer>())
                    .Where(renderer => Visible(renderer) && renderer.shadowCastingMode != ShadowCastingMode.ShadowsOnly &&
                        renderer.name != "GroundVisual" && renderer.bounds.max.y > markers.centre.y + .25f).ToArray();
                centre = FindSite(markers, scenery, cameraOffset);
                cameraHome = centre + cameraOffset;
                camera.transform.SetPositionAndRotation(cameraHome, rotation);
                ClearFieldSightlines(scenery, cameraOffset);
                AimFieldSun();
                LightBodies();

                var hero = Child("Knight", root.transform);
                hero.transform.SetPositionAndRotation(centre, Quaternion.LookRotation(aim));
                var body = HeroBody.Create(hero.transform, new HeroLook(), 8, false);
                var catalogue = KnightLooksBuild.Install(scene).GetComponent<KnightLooks>();
                catalogue.transform.SetParent(root.transform, false);
                var knight = catalogue.sets.Single(set => set.name == "Knight");
                // The runtime provider is internal to Assembly-CSharp. Use its normal outfit/weapon setup.
                var dress = typeof(HeroBody).GetMethod("ApplyKnightLook", Instance);
                if (!(bool)dress.Invoke(body, new object[] { catalogue, knight }))
                    throw new InvalidOperationException("Could not dress the kit Knight.");
                body.SetHeld(KnightLooks.HeldLength, true);
                Pose(hero, Library.AnimClip("l_idle") ?? Library.AnimClip("k_idle"), .2f, 8);
                aim = hero.transform.forward;

                crowd = Child("25 Risen Soldiers", root.transform);
                var models = EnemyKind.Skeleton.models.Select(Library.GetModel).Where(model => model?.prefab).ToArray();
                if (models.Length == 0) throw new InvalidOperationException("Missing sandbox Risen Soldier models.");
                for (int i = 0; i < CrowdSize; i++)
                {
                    float angle = (i + 1) * 2.399963f;
                    float radius = 2.6f + 4.3f * Mathf.Sqrt(i / (CrowdSize - 1f));
                    float side = Mathf.Cos(angle) * radius, forwardDepth = Mathf.Sin(angle) * radius;
                    // Leave a sightline to the Knight through the near side of the crowd.
                    if (forwardDepth < 0f && Mathf.Abs(side) < 1.8f) side = Mathf.Sign(side) * 1.8f;
                    var offset = i == 0 ? aim * 2.5f : aim * side + across * forwardDepth;
                    var model = models[i % models.Length];
                    var foe = Object.Instantiate(model.prefab, crowd.transform);
                    foe.transform.SetPositionAndRotation(Floor(centre + offset), Quaternion.LookRotation(-offset) * Quaternion.Euler(0, model.yawFix, 0));
                    foe.transform.localScale = Vector3.one * (1.83f / Mathf.Max(.5f, model.height));
                    Pose(foe, Library.AnimClip(EnemyKind.Skeleton.idleClip) ?? Library.AnimClip("e_idle"), Mathf.Repeat(i * .37f, 1f), 9);
                }
                crowd.SetActive(false);
                CreateLabel();

                // Allow the authored field, shadows and streaming textures to warm up before the first tile.
                for (int i = 0; i < 4; i++) camera.Render();
                log.WriteLine(FormattableString.Invariant(
                    $"Cold Harrow | Camera C default lens {fov:F1}° | ground={GroundWidth:F1} m | field={centre} | crowd={CrowdSize}"));
            }

            (Quaternion rotation, float fov) CameraCLens()
            {
                var pivot = Child("Chase target", root.transform).transform;
                pivot.rotation = Quaternion.LookRotation(across);
                var rig = camera.gameObject.AddComponent<CameraRig>();
                rig.target = pivot;
                rig.cam = camera;
                // Sample the sandbox's default zoom for its lens and pitch. The proof camera has its own distance.
                rig.SetZoom(1f, true);
                rig.SnapBehindTarget();
                var pose = typeof(CameraRig).GetMethod("RigPose", Instance);
                var count = CameraRig.CountEnemiesNear;
                bool locked = GameInput.Locked, duel = CameraRig.Duel, boss = CameraRig.BossArena;
                object[] args = { 0f, Vector3.zero, Quaternion.identity, 0f };
                try
                {
                    GameInput.Locked = true;
                    CameraRig.Duel = CameraRig.BossArena = false;
                    CameraRig.CountEnemiesNear = null;
                    pose.Invoke(rig, args);
                }
                finally
                {
                    GameInput.Locked = locked;
                    CameraRig.CountEnemiesNear = count;
                    CameraRig.Duel = duel;
                    CameraRig.BossArena = boss;
                    Object.DestroyImmediate(rig);
                    Object.DestroyImmediate(pivot.gameObject);
                }
                // Use the pitch with the arena heading even if the player passed a debug yaw offset.
                return (Quaternion.Euler(((Quaternion)args[2]).eulerAngles.x, Quaternion.LookRotation(across).eulerAngles.y, 0f),
                    (float)args[3]);
            }

            void UseFieldVolume(GameObject[] field, UniversalAdditionalCameraData data)
            {
                var source = field.SelectMany(go => go.GetComponentsInChildren<Volume>())
                    .Where(volume => volume.enabled && volume.isGlobal && volume.sharedProfile && volume.weight > 0f)
                    .OrderByDescending(volume => volume.priority).FirstOrDefault();
                if (!source) throw new InvalidOperationException("Cold Harrow's player post-processing volume is missing.");

                // A camera's scene culling mask does not filter URP volumes. Isolate the same profile
                // so another scene open in the Editor cannot override the sandbox grade.
                var layersInUse = new HashSet<int>(Object.FindObjectsByType<Volume>(FindObjectsInactive.Include)
                    .Select(volume => volume.gameObject.layer));
                int layer = Enumerable.Range(0, 32).Reverse().First(candidate => !layersInUse.Contains(candidate));
                var settings = Child("Cold Harrow player grade", root.transform);
                settings.layer = layer;
                var volume = settings.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = source.priority;
                volume.weight = source.weight;
                volume.sharedProfile = source.sharedProfile;
                data.volumeLayerMask = 1 << layer;
                data.volumeTrigger = camera.transform;
                float exposure = volume.sharedProfile.TryGet<ColorAdjustments>(out var colour) && colour.postExposure.overrideState
                    ? colour.postExposure.value : 0f;
                log.WriteLine(FormattableString.Invariant($"Player profile={volume.sharedProfile.name} | exposure={exposure:+0.00;-0.00;0.00} EV"));
            }

            void AimFieldSun()
            {
                // Match BattleSky's key-light bearing against the Camera C heading.
                var sun = RenderSettings.sun;
                if (sun)
                {
                    float heading = camera.transform.eulerAngles.y;
                    var angle = sun.transform.eulerAngles;
                    float separation = Mathf.Abs(Mathf.DeltaAngle(heading, angle.y + 180f));
                    if (separation < 100f || separation > 130f)
                        sun.transform.rotation = Quaternion.Euler(angle.x, heading - 65f, 0);
                }
            }

            void LightBodies()
            {
                float heading = camera.transform.eulerAngles.y;
                Lamp("Body key", BodyLight.Tint(scene.name), BodyLight.Key, 38f, heading - 28f);
                Lamp("Body top", new Color32(0xdc, 0xe6, 0xff, 255), BodyLight.Top, 78f, heading + 180f);
            }

            void Lamp(string name, Color color, float intensity, float pitch, float yaw)
            {
                var light = Child(name, root.transform).AddComponent<Light>();
                light.type = LightType.Directional;
                light.shadows = LightShadows.None;
                light.color = color;
                light.intensity = intensity;
                light.renderingLayerMask = (int)BodyLight.BodiesLayer;
                light.GetUniversalAdditionalLightData().renderingLayers = BodyLight.BodiesLayer;
                light.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            }

            Vector3 FindSite(BattleMarkers markers, Renderer[] scenery, Vector3 cameraOffset)
            {
                var boxes = scenery.Select(renderer => renderer.bounds).ToArray();
                var offsets = new[] { aim, -aim, across, -across, (aim + across).normalized, (aim - across).normalized,
                    (-aim + across).normalized, (-aim - across).normalized };
                int best = int.MaxValue;
                Vector3 site = default;
                var positions = from x in Enumerable.Range(-8, 17)
                                from z in Enumerable.Range(-8, 17)
                                orderby x * x + z * z
                                select markers.centre + (aim * x + across * z) * 2f;
                foreach (var position in positions)
                {
                    if (!Ground(position, out var centreHit) || centreHit.normal.y < .98f ||
                        Mathf.Abs(centreHit.point.y - markers.centre.y) > 1f) continue;
                    var point = centreHit.point;
                    if (!offsets.All(offset => FlatAt(point + offset * ClearRadius, point.y)) ||
                        !FlatAt(point + aim * 9f, point.y)) continue;

                    int props = boxes.Count(box => InReviewArea(box, point, cameraOffset));
                    if (props >= best) continue;
                    best = props;
                    site = point;
                    if (props == 0) break;
                }
                if (best == int.MaxValue) throw new InvalidOperationException("No flat Gate 0 site found in the arena.");
                return site;
            }

            bool FlatAt(Vector3 position, float floorY) => Ground(position, out var hit) &&
                hit.normal.y >= .98f && Mathf.Abs(hit.point.y - floorY) <= .25f;

            bool InReviewArea(Bounds box, Vector3 site, Vector3 cameraOffset)
            {
                var delta = box.center - site;
                float side = Vector3.Dot(delta, aim), depth = Vector3.Dot(delta, across);
                // Include the foreground and extra space on the right for the travel shots.
                float toEye = Mathf.Max(ClearRadius, -Vector3.Dot(cameraOffset, across)) + 4f;
                return box.max.y > site.y + .25f &&
                    side + ExtentAlong(box, aim) >= -ClearRadius - 2f && side - ExtentAlong(box, aim) <= 12f &&
                    depth + ExtentAlong(box, across) >= -toEye && depth - ExtentAlong(box, across) <= ClearRadius;
            }

            static float ExtentAlong(Bounds box, Vector3 axis) =>
                Vector3.Dot(box.extents, new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z)));

            void ClearFieldSightlines(Renderer[] scenery, Vector3 cameraOffset)
            {
                var frustum = GeometryUtility.CalculateFrustumPlanes(camera);
                foreach (var renderer in scenery)
                {
                    var box = renderer.bounds;
                    float nearDepth = Vector3.Dot(box.center - centre, across) - ExtentAlong(box, across);
                    bool inForeground = box.max.y > centre.y + .25f && nearDepth <= ClearRadius &&
                        GeometryUtility.TestPlanesAABB(frustum, box);
                    if (!inForeground && !InReviewArea(box, centre, cameraOffset)) continue;
                    renderer.forceRenderingOff = true;
                    log.WriteLine($"  hidden arena renderer {renderer.name}");
                }
            }

            Vector3 Floor(Vector3 position)
            {
                if (Ground(position, out var hit)) position.y = hit.point.y;
                return position;
            }

            bool Ground(Vector3 position, out RaycastHit hit)
            {
                hit = Physics.RaycastAll(position + Vector3.up * 18f, Vector3.down, 40f, Horde.GroundMask, QueryTriggerInteraction.Ignore)
                    .Where(candidate => candidate.collider.gameObject.scene == scene && candidate.normal.y > .1f)
                    .OrderBy(candidate => candidate.distance).FirstOrDefault();
                return hit.collider;
            }

            void Pose(GameObject actor, AnimationClip clip, float phase, int layer)
            {
                var animator = actor.GetComponentInChildren<Animator>();
                if (animator && clip)
                {
                    animator.applyRootMotion = false;
                    var graph = PlayableGraph.Create("Paths Gate 0 pose");
                    try
                    {
                        var port = AnimationPlayableOutput.Create(graph, "Body", animator);
                        var playable = AnimationClipPlayable.Create(graph, clip);
                        port.SetSourcePlayable(playable);
                        playable.SetTime(phase * clip.length);
                        graph.Evaluate(0);
                    }
                    finally { graph.Destroy(); }
                }
                if (actor.GetComponentInChildren<TwoHandGrip>() is { } grip)
                {
                    grip.weight = 1f;
                    typeof(TwoHandGrip).GetMethod("LateUpdate", Instance).Invoke(grip, null);
                }
                foreach (var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (!skin.enabled || !skin.sharedMesh) continue;
                    var posed = Child("Posed " + skin.name, skin.transform);
                    var mesh = new Mesh();
                    baked.Add(mesh);
                    skin.BakeMesh(mesh);
                    posed.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = posed.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials = skin.sharedMaterials;
                    renderer.shadowCastingMode = skin.shadowCastingMode;
                    renderer.receiveShadows = skin.receiveShadows;
                    var block = new MaterialPropertyBlock();
                    skin.GetPropertyBlock(block);
                    renderer.SetPropertyBlock(block);
                    skin.enabled = false;
                }
                foreach (var renderer in actor.GetComponentsInChildren<Renderer>())
                {
                    renderer.gameObject.layer = layer;
                    if (!renderer.enabled || !renderer.sharedMaterial || renderer.sharedMaterial.renderQueue >= 3000) continue;
                    renderer.renderingLayerMask |= BodyLight.BodiesLayer;
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++) materials[i] = BodyMaterial(materials[i]);
                    renderer.sharedMaterials = materials;
                }
                foreach (var collider in actor.GetComponentsInChildren<Collider>()) collider.enabled = false;
            }

            Material BodyMaterial(Material source)
            {
                if (!source || source.HasProperty("_ColorMap") || source.renderQueue >= 3000 ||
                    source == Library.FrostSkin || !source.HasProperty("_EmissionColor") ||
                    (source.IsKeywordEnabled("_EMISSION") && source.GetColor("_EmissionColor").maxColorComponent > BodyLight.Self))
                    return source;
                if (bodyMaterials.TryGetValue(source, out var copy)) return copy;
                // BodyLight's player self-light, on a private copy for the edit-mode render.
                copy = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
                if (copy.HasProperty("_EmissionMap"))
                    copy.SetTexture("_EmissionMap", source.HasProperty("_BaseMap") ? source.GetTexture("_BaseMap") : source.mainTexture);
                copy.SetColor("_EmissionColor", new Color(BodyLight.Self, BodyLight.Self, BodyLight.Self, 1f));
                copy.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                copy.EnableKeyword("_EMISSION");
                bodyMaterials.Add(source, copy);
                return copy;
            }

            void CreateLabel()
            {
                var canvas = Child("Frame captions", root.transform).AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = .3f;
                canvas.sortingOrder = 100;
                var caption = new GameObject("Caption", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
                caption.transform.SetParent(canvas.transform, false);
                label = caption.GetComponent<Text>();
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                label.fontSize = 14;
                label.color = Color.white;
                label.supportRichText = false;
                label.alignment = TextAnchor.UpperLeft;
                label.rectTransform.anchorMin = Vector2.zero;
                label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = new Vector2(9, 0);
                label.rectTransform.offsetMax = new Vector2(-9, -6);
                var outline = caption.AddComponent<Outline>();
                outline.effectColor = Color.black;
                outline.effectDistance = new Vector2(1.25f, -1.25f);
            }

            public (int maxAlive, bool textured) Capture(Row row, GameObject prefab, Texture2D strip, string status)
            {
                GameObject mount = null;
                var copies = new List<Material>();
                PlayableGraph animation = default;
                var clips = new List<AnimationClipPlayable>();
                (GameObject, AnimationClip)[] legacy = Array.Empty<(GameObject, AnimationClip)>();
                int maxAlive = 0;
                bool textured = false;
                try
                {
                    ParticleSystem[] systems = Array.Empty<ParticleSystem>();
                    Renderer[] renderers = Array.Empty<Renderer>();
                    var sampledCounts = new int[Times.Length];
                    if (prefab)
                    {
                        mount = Child("Audition " + row.Id, root.transform);
                        mount.SetActive(false);
                        var effect = Object.Instantiate(prefab, mount.transform, false);
                        effect.name = prefab.name;
                        effect.transform.localPosition = Vector3.zero;
                        foreach (var script in effect.GetComponentsInChildren<MonoBehaviour>(true)) if (script) script.enabled = false;
                        foreach (var collider in effect.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                        effect.SetActive(true);
                        systems = SelectLayers(row, effect);
                        mount.SetActive(true);
                        systems = systems.Where(system => system.gameObject.activeInHierarchy).ToArray();
                        renderers = effect.GetComponentsInChildren<Renderer>().Where(Visible).ToArray();
                        if (renderers.Length == 0) throw new InvalidDataException("The selected layers have no enabled renderers.");
                        textured = PrepareMaterials(row, renderers, copies);
                        foreach (var animator in effect.GetComponentsInChildren<Animator>())
                        {
                            var clip = animator.runtimeAnimatorController?.animationClips.FirstOrDefault();
                            if (!clip) continue;
                            if (!animation.IsValid())
                            {
                                animation = PlayableGraph.Create("Paths candidate animation");
                                animation.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                            }
                            var output = AnimationPlayableOutput.Create(animation, animator.name, animator);
                            var playable = AnimationClipPlayable.Create(animation, clip);
                            clips.Add(playable);
                            output.SetSourcePlayable(playable);
                        }
                        legacy = effect.GetComponentsInChildren<Animation>().Where(component => component.clip)
                            .Select(component => (component.gameObject, component.clip)).ToArray();
                        SampleAnimation(.15f);
                        Place(row, mount.transform, 0f);
                        ResolveScale(row, mount.transform, systems, renderers);
                    }
                    for (int background = 0; background < 2; background++)
                    {
                        crowd.SetActive(background == 1);
                        if (mount) Place(row, mount.transform, 0f);
                        SampleAnimation(0f);
                        Reset(systems);
                        float time = 0;
                        int alive = 0;
                        for (int frame = 0; frame < Times.Length; frame++)
                        {
                            while (time < Times[frame])
                            {
                                float next = Mathf.Min(time + 1f / 60f, Times[frame]);
                                if (mount) Place(row, mount.transform, next);
                                SampleAnimation(next);
                                foreach (var system in systems) system.Simulate(next - time, false, false, false);
                                alive = systems.Sum(system => system.particleCount);
                                maxAlive = Mathf.Max(maxAlive, alive);
                                time = next;
                            }
                            string state = status == "rendered" ? "" : "   " + status.ToUpperInvariant();
                            label.text = FormattableString.Invariant($"{row.Id} {row.Key} {row.Moment}\n{Path.GetFileName(row.Path)}   {(background == 0 ? "Empty" : "Crowd")}   {time:0.00}s{state}");
                            Canvas.ForceUpdateCanvases();
                            camera.transform.position = cameraHome;
                            // Rendering refreshes the world bounds of the simulated particle systems.
                            // Reuse that render when everything already fits the centred shot.
                            bool particleBounds = systems.Length > 0;
                            if (particleBounds) camera.Render();
                            bool reframed = FitEffects(renderers);
                            ReadFrame(!particleBounds || reframed);
                            sampledCounts[frame] = Mathf.Max(sampledCounts[frame], alive);
                            strip.SetPixels32(frame * Width, (1 - background) * Height, Width, Height, pixels.GetPixels32());
                        }
                    }
                    if (systems.Length > 0)
                        log.WriteLine($"  {row.Id} live particles at 0.05/0.15/0.30/0.60 s: {string.Join("/", sampledCounts)}");
                }
                finally
                {
                    camera.transform.position = cameraHome;
                    if (animation.IsValid()) animation.Destroy();
                    if (mount) Object.DestroyImmediate(mount);
                    foreach (var copy in copies) Object.DestroyImmediate(copy);
                    crowd.SetActive(false);
                }
                return (maxAlive, textured);

                void SampleAnimation(float time)
                {
                    foreach (var playable in clips) playable.SetTime(time);
                    if (animation.IsValid()) animation.Evaluate(0);
                    foreach (var (actor, clip) in legacy) clip.SampleAnimation(actor, time);
                }
            }

            ParticleSystem[] SelectLayers(Row row, GameObject effect)
            {
                var renderers = effect.GetComponentsInChildren<Renderer>(true);
                var all = effect.GetComponentsInChildren<ParticleSystem>(true);
                var selected = new HashSet<Renderer>();
                bool keepAll = row.Layers == "all";
                if (keepAll) selected.UnionWith(renderers);
                else if (row.Layers.StartsWith("mesh", StringComparison.OrdinalIgnoreCase))
                    selected.UnionWith(renderers.Where(renderer => renderer is MeshRenderer or SkinnedMeshRenderer));
                else
                {
                    foreach (string name in LayerNames(row))
                    {
                        var matches = renderers.Where(renderer => LayerMatches(row, renderer, name)).ToArray();
                        if (matches.Length == 0) log.WriteLine($"  {row.Id} planned layer has no renderer named {name}");
                        selected.UnionWith(matches);
                    }
                    foreach (var renderer in renderers)
                    {
                        if (!selected.Contains(renderer)) { renderer.enabled = false; renderer.forceRenderingOff = true; continue; }
                        renderer.enabled = true;
                        for (var node = renderer.transform; node != effect.transform; node = node.parent)
                            node.gameObject.SetActive(true);
                    }
                    foreach (var light in effect.GetComponentsInChildren<Light>(true))
                        if (!selected.Any(renderer => renderer.transform == light.transform)) light.enabled = false;
                }

                var systems = new List<ParticleSystem>();
                foreach (var system in all)
                {
                    var renderer = system.GetComponent<ParticleSystemRenderer>();
                    var main = system.main;
                    main.playOnAwake = false;
                    if (keepAll || selected.Contains(renderer))
                    {
                        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                        main.stopAction = ParticleSystemStopAction.None;
                        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                        var sub = system.subEmitters;
                        if (!keepAll && sub.enabled)
                            for (int i = sub.subEmittersCount - 1; i >= 0; i--)
                            {
                                var child = sub.GetSubEmitterSystem(i);
                                if (!child || !selected.Contains(child.GetComponent<ParticleSystemRenderer>())) sub.RemoveSubEmitter(i);
                            }
                        systems.Add(system);
                    }
                    else
                    {
                        var emission = system.emission;
                        emission.enabled = false;
                        var sub = system.subEmitters;
                        sub.enabled = false;
                    }
                }
                return systems.ToArray();
            }

            bool PrepareMaterials(Row row, Renderer[] renderers, List<Material> copies)
            {
                bool textured = true;
                var inspected = new Dictionary<Material, bool>();
                bool tint = !row.Tint.StartsWith("none", StringComparison.OrdinalIgnoreCase);
                string[] palette = Regex.Split(row.Tint.ToLowerInvariant(), @",|\s+over\s+|\s+on\s+|;");
                Color primary = Ink(palette[0]);
                string secondary = palette.Skip(1).FirstOrDefault(part => !Regex.IsMatch(part, @"alpha|dim|brighter"));
                Color accent = secondary == null ? primary : Ink(secondary);
                float alpha = row.Tint.Contains("low alpha") ? .45f : row.Tint.Contains("dim") ? .65f : 1f;
                foreach (var renderer in renderers)
                {
                    var materials = renderer.sharedMaterials;
                    if (renderer is ParticleSystemRenderer particle)
                    {
                        if (particle.renderMode != ParticleSystemRenderMode.None) textured &= CheckTextures(particle.sharedMaterial);
                        if (particle.GetComponent<ParticleSystem>().trails.enabled) textured &= CheckTextures(particle.trailMaterial);
                    }
                    else
                    {
                        textured &= materials.Length > 0;
                        foreach (var source in materials) textured &= CheckTextures(source);
                    }
                    bool tinted = false;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        var source = materials[i];
                        if (!source) continue;
                        var copy = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
                        copies.Add(copy);
                        materials[i] = copy;
                        if (!tint) continue;
                        bool edge = Regex.IsMatch(renderer.name, "spark|ember|edge|tip|glint|flare", RegexOptions.IgnoreCase);
                        tinted |= TintCopy(copy, edge ? accent : primary, accent, alpha);
                    }
                    renderer.sharedMaterials = materials;
                    if (!tint) continue;
                    if (!tinted)
                    {
                        log.WriteLine($"  {row.Id} no tint input on {renderer.name}");
                        continue;
                    }
                    if (!renderer.TryGetComponent<ParticleSystem>(out var system)) continue;
                    var main = system.main;
                    main.startColor = Neutral(main.startColor);
                    var life = system.colorOverLifetime;
                    if (life.enabled) life.color = Neutral(life.color);
                    var speed = system.colorBySpeed;
                    if (speed.enabled) speed.color = Neutral(speed.color);
                }
                return textured;

                bool CheckTextures(Material material)
                {
                    if (!material)
                    {
                        log.WriteLine($"  {row.Id} missing material | texture properties: (none)");
                        return false;
                    }
                    if (inspected.TryGetValue(material, out bool bound)) return bound;
                    var properties = material.GetTexturePropertyNames();
                    var checkedProperties = new List<string>(properties.Length);
                    foreach (string property in properties)
                    {
                        bool assigned = material.GetTexture(property) != null;
                        bound |= assigned;
                        checkedProperties.Add(property + (assigned ? "=assigned" : "=null"));
                    }
                    log.WriteLine($"  {row.Id} {material.name} [{material.shader.name}] | texture properties: " +
                        (checkedProperties.Count == 0 ? "(none)" : string.Join(", ", checkedProperties)));
                    inspected.Add(material, bound);
                    return bound;
                }
            }

            void Place(Row row, Transform mount, float time)
            {
                // Plan anchors in metres relative to the Knight. For per-foe moments the crowd
                // includes a Risen Soldier at the same point used for the empty-field exposure.
                var (ahead, height) = row.Key switch
                {
                    "cleave.b.release" or "headsmansleap.a.cut" => (1.2f, 1f),
                    "cleave.b.wave" => (Mathf.Min(6f, time * 14f), 1f),
                    "cleave.b.wake" => (Mathf.Min(6f, time * 14f), .04f),
                    "cleave.b.hit" or "markingthrust.foe" or "doomingblow.star" or "doomingblow.a.burst" or "harvest.b.cut" => (2.5f, 1.05f),
                    "harvest.a.skid" or "doomingblow.feet" or "doomingblow.b.endhit" => (2.5f, .04f),
                    "harvest.a.drag" or "harvest.a.pool" or "zone_hex" or "gravecircle.b.rim" => (0f, .05f),
                    "harvest.b.blade" or "harvest.b.trail" => (Mathf.Min(8f, time * 16f), 1.05f),
                    "harvest.b.launch" => (1.2f, 1.05f),
                    "harvest.b.end" => (8f, .04f),
                    "rimesweep.a.frost" or "rimesweep.a.mist" or "rimesweep.a.motes" => (2.2f, .05f),
                    "rimesweep.a.bite" => (2.5f, .3f),
                    "shatterblow.b.powder" => (5f * Mathf.Clamp01(time / .3f), .18f),
                    "shatterblow.b.blocks" => (5f * Mathf.Clamp01(time / .3f), .22f + .35f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(time / .4f))),
                    "rimestomp.b.road" or "rimestomp.b.glint" => (.6f + 8f * Mathf.Clamp01(time / .2f), .05f),
                    "rimestomp.b.cap" or "rimestomp.b.trail" => (row.Key.EndsWith("cap") ? 8f : 3.8f, .05f),
                    "rimestomp.boot" => (.4f, .08f),
                    "markingthrust.b.scorch" or "markingthrust.b.flame" or "markingthrust.b.cinders" => (2.7f, .04f),
                    "headsmansleap.a.mark" or "doomingblow.b.shaft" => (2.5f, .06f),
                    "headsmansleap.b.streak" => (4f * Mathf.Clamp01(time / .5f), 1.2f + Mathf.Sin(Mathf.PI * Mathf.Clamp01(time / .5f))),
                    "headsmansleap.b.crater" or "headsmansleap.primary" => (0f, .04f),
                    "doomingblow.strand" or "doomingblow.b.count" => (2.5f, 2.05f),
                    "doomingblow.a.arc" => (2.5f + (row.Id == "12f" ? 3f * Mathf.Clamp01(time / .15f) : 0f), 1.05f),
                    "doomingblow.b.end" => (2.5f, .85f + 3f * (1f - Mathf.Clamp01(time / .12f))),
                    "gravecircle.b.stakes" or "gravecircle.b.rise" => (2.5f, .05f),
                    "warcry.mouth" => (.42f, 1.57f),
                    "warcry.a.feed" => (Mathf.Lerp(2.5f, .35f, Mathf.Clamp01(time / .2f)), 1.18f),
                    "warcry.a.surge" => (.65f, 1.04f),
                    "warcry.b.front" => (4f * Mathf.Clamp01(time / .25f), .34f),
                    "warcry.b.streaks" => (1.6f, .05f),
                    "gravequake.primary" or "gravequake.spikes" => (1.6f, .04f),
                    "gravequake.b.spikes" or "gravequake.b.motes" or "gravequake.b.fall" => (2.25f, .04f),
                    "bulwark.a.plate" when row.Layers.StartsWith("mesh") => (.95f, 1.1f),
                    "bulwark.a.plate" or "ward_iron" => (0f, .1f),
                    _ => (1.2f, 1f)
                };
                bool mesh = row.Layers.StartsWith("mesh", StringComparison.OrdinalIgnoreCase);
                var heading = Quaternion.LookRotation(row.Key == "warcry.a.feed" ? -aim : aim);
                if (row.Key == "harvest.b.blade") heading *= Quaternion.Euler(90f, 0f, 720f * time);
                if (row.Key == "shatterblow.b.blocks") heading *= Quaternion.Euler(720f * time, 360f * time, 0f);
                if (row.Key is "doomingblow.b.count" or "doomingblow.b.end") heading *= Quaternion.Euler(180f, 0f, 0f);
                if (row.Key == "gravecircle.b.stakes" && row.Id == "14d") heading *= Quaternion.Euler(180f, 0f, 0f);
                if (row.Key == "rimestomp.b.cap" && mesh) height -= .35f * (1f - Mathf.Clamp01(time / .15f));
                if (row.Key == "gravequake.b.spikes" && mesh) height -= .7f * (1f - Mathf.Clamp01(time / .17f));
                if (row.Key == "gravecircle.b.stakes" && mesh) height -= .6f * (1f - Mathf.Clamp01(time / .15f));
                var offset = aim * ahead;
                if (row.Key == "bulwark.a.plate" && mesh)
                {
                    var orbit = Quaternion.Euler(0f, time * 150f, 0f);
                    offset = orbit * offset;
                    heading = orbit * heading;
                }
                var ground = Floor(centre + offset);
                mount.SetPositionAndRotation(ground + Vector3.up * height, heading);
            }

            void ResolveScale(Row row, Transform mount, ParticleSystem[] systems, Renderer[] renderers)
            {
                string scale = row.Scale.ToLowerInvariant();
                var number = Number.Match(scale);
                float factor = number.Success ? Value(number.Groups[1].Value) : 1f;
                // A leading dimension uses authored bounds. A leading multiplier takes precedence
                // over notes describing the intended result, such as "1.5 (2.2 m tall)".
                bool explicitMultiplier = number.Success && !Regex.IsMatch(scale.Substring(number.Length), @"^\s*(cm|m)\b");
                if (explicitMultiplier)
                {
                    if (number.Groups[2].Success) factor = (factor + Value(number.Groups[2].Value)) * .5f;
                    mount.localScale = Vector3.one * factor;
                }
                else
                {
                    var dimensions = Dimension.Matches(scale);
                    if ((dimensions.Count > 0 && !scale.StartsWith("one per", StringComparison.Ordinal)) || scale == "same")
                    {
                        // Sample size before setting scale. Some particle bounds are first populated on a render.
                        Reset(systems);
                        foreach (var system in systems) system.Simulate(.15f, false, false, false);
                        if (systems.Length > 0) camera.Render();
                        Bounds bounds = MeasureBounds(mount, renderers);
                        float width = Mathf.Max(bounds.size.x, bounds.size.z);
                        bool beam = row.Key == "doomingblow.a.arc";
                        bool tallBeam = beam && bounds.size.y > width;
                        Vector3 size = Vector3.one;
                        foreach (Match dimension in dimensions)
                        {
                            float metres = Value(dimension.Groups[1].Value);
                            if (dimension.Groups[2].Success) metres = (metres + Value(dimension.Groups[2].Value)) * .5f;
                            if (dimension.Groups[3].Value == "cm") metres *= .01f;
                            switch (dimension.Groups[4].Value)
                            {
                                case "tall": size.y = metres / Mathf.Max(.05f, bounds.size.y); break;
                                case "radius": size.x = size.z = 2f * metres / Mathf.Max(.05f, width); break;
                                default: size.x = size.z = metres / Mathf.Max(.05f, width); break;
                            }
                        }
                        if (beam)
                        {
                            // The links cover the 3 m between the audition target and its neighbour.
                            if (tallBeam)
                            {
                                mount.GetChild(0).localRotation *= Quaternion.Euler(90f, 0f, 0f);
                                size.y = size.x;
                                size.z = 3f / bounds.size.y;
                            }
                            else
                            {
                                if (bounds.size.x > bounds.size.z) mount.GetChild(0).localRotation *= Quaternion.Euler(0f, -90f, 0f);
                                float crossWidth = Mathf.Min(bounds.size.x, bounds.size.z);
                                size.x = size.y = .05f / Mathf.Max(.05f, crossWidth);
                                size.z = 3f / Mathf.Max(.05f, width);
                            }
                        }
                        else if (row.Id == "8a") size.z = 4f / Mathf.Max(.05f, width);
                        else if (dimensions.Count == 1 && !scale.Contains("flat") && !scale.Contains("radius"))
                            size = Vector3.one * (Mathf.Approximately(size.y, 1f) ? size.x : size.y);
                        if (scale == "same") size = new Vector3(2f / Mathf.Max(.05f, width), 1f / Mathf.Max(.05f, bounds.size.y), 2f / Mathf.Max(.05f, width));
                        mount.localScale = size;
                    }
                    else if (scale.Contains("x3")) mount.localScale = new Vector3(1f, 1f, 3f);
                }
                if (scale.Contains("flat") && row.Key != "harvest.b.blade")
                    mount.localScale = new Vector3(mount.localScale.x, mount.localScale.y * .35f, mount.localScale.z);

                if (scale.Contains("upright") && (row.Key == "cleave.b.wave" || row.Key == "headsmansleap.a.cut"))
                    mount.GetChild(0).localRotation *= Quaternion.Euler(0f, 0f, 90f);

                var point = mount.position;
                var normal = Vector3.up;
                if (Ground(point, out var hit)) { point = hit.point; normal = hit.normal; }
                var block = new MaterialPropertyBlock();
                foreach (var renderer in renderers)
                {
                    var material = renderer.sharedMaterial;
                    if (!material || !material.HasProperty("_ReceiverTest") || material.GetFloat("_ReceiverTest") != 4f) continue;
                    renderer.GetPropertyBlock(block);
                    block.SetVector("_ContactPlane", new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(normal, point)));
                    renderer.SetPropertyBlock(block);
                }
            }

            static Bounds MeasureBounds(Transform mount, Renderer[] renderers)
            {
                var result = new Bounds();
                bool first = true;
                foreach (var renderer in renderers)
                {
                    var box = renderer.localBounds;
                    var toMount = mount.worldToLocalMatrix * renderer.localToWorldMatrix;
                    for (int corner = 0; corner < 8; corner++)
                    {
                        var point = toMount.MultiplyPoint3x4(box.center + Vector3.Scale(box.extents,
                            new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1)));
                        if (first) { result = new Bounds(point, Vector3.zero); first = false; }
                        else result.Encapsulate(point);
                    }
                }
                return result;
            }

            bool FitEffects(Renderer[] renderers)
            {
                if (renderers.Length == 0) return false;
                // Solve the pan range and the minimum dolly at the real particle depths.
                // Add room around the Knight before fitting an effect that reaches past the neutral frame.
                float vertical = .90f * Mathf.Tan(camera.fieldOfView * .5f * Mathf.Deg2Rad);
                float horizontal = vertical * camera.aspect;
                float panMin = float.NegativeInfinity, panMax = float.PositiveInfinity, dolly = 0f;
                var view = camera.transform;
                Include(centre - aim * 1.4f);
                Include(centre + aim * 1.4f + Vector3.up * 2.3f);
                foreach (var renderer in renderers)
                {
                    if (!renderer || !renderer.gameObject.activeInHierarchy || !Visible(renderer)) continue;
                    if (renderer is ParticleSystemRenderer particle && particle.TryGetComponent<ParticleSystem>(out var system) &&
                        system.particleCount == 0 && !system.trails.enabled) continue;
                    var bounds = renderer.bounds;
                    for (int corner = 0; corner < 8; corner++)
                    {
                        Include(new Vector3((corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                            (corner & 2) == 0 ? bounds.min.y : bounds.max.y, (corner & 4) == 0 ? bounds.min.z : bounds.max.z));
                    }
                }
                dolly = Mathf.Max(dolly, (panMin - panMax) / (2f * horizontal));
                float pan = Mathf.Clamp(0f, panMin - dolly * horizontal, panMax + dolly * horizontal);
                if (Mathf.Abs(pan) < .001f && dolly < .001f) return false;
                view.position = cameraHome + view.right * pan - view.forward * dolly;
                return true;

                void Include(Vector3 point)
                {
                    var local = view.InverseTransformPoint(point);
                    if (!float.IsFinite(local.x) || !float.IsFinite(local.y) || !float.IsFinite(local.z)) return;
                    panMin = Mathf.Max(panMin, local.x - local.z * horizontal);
                    panMax = Mathf.Min(panMax, local.x + local.z * horizontal);
                    dolly = Mathf.Max(dolly, Mathf.Abs(local.y) / vertical - local.z);
                }
            }

            void ReadFrame(bool render)
            {
                var previous = RenderTexture.active;
                try
                {
                    if (render) camera.Render();
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                }
                finally { RenderTexture.active = previous; }
            }

            public void Dispose()
            {
                if (camera) camera.targetTexture = null;
                if (target) { target.Release(); Object.DestroyImmediate(target); }
                if (pixels) Object.DestroyImmediate(pixels);
                Object.DestroyImmediate(root);
                foreach (var mesh in baked) Object.DestroyImmediate(mesh);
                foreach (var material in bodyMaterials.Values) Object.DestroyImmediate(material);
            }

            static GameObject Child(string name, Transform parent)
            {
                var child = new GameObject(name);
                child.transform.SetParent(parent, false);
                return child;
            }
        }
    }
}
