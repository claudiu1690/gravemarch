using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Drawing = System.Drawing;
using Object = UnityEngine.Object;
using PathSheet = Gravemarch.CoreEditor.SorcererPathFxSheet;
using Staff = Gravemarch.CoreEditor.SorcererStaffSheet;

namespace Gravemarch.CoreEditor
{
    public static class OwnedFxCatalogue
    {
        const string Toolkit = "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs";
        const string Synty = "Assets/Synty";
        const string Hovl = "Assets/Hovl Studio";
        const int Width = 480, Height = 320, LabelHeight = 48, Columns = 6, Rows = 8;
        const float TargetSize = 2f, EffectHeight = 1f, ReferenceDistance = 2.5f;
        const float Step = 1f / 60f;
        static readonly string[] Roots = { Toolkit, Synty, Hovl };
        static readonly string[] Packs = { "AllIn1", "Synty ParticleFX", "Synty DarkFantasy", "DarkFortress",
            "DungeonRealms", "FantasyRivals", "Generic", "Hovl" };
        static readonly string[] MainMaps = { "_MainTex", "_BaseMap", "_BaseColorMap" };
        static readonly Regex FxName = new(@"(?:^|[^a-z0-9])v?fx(?:$|[^a-z0-9])", RegexOptions.IgnoreCase);
        static readonly Regex SwampAmbience = new(
            @"(?:^|[^a-z])(?:bats|cranes|dragonflies|frogs|flies|leaves|fog|sun[ _-]?beam|fireflies|bubbles|ripples)(?:$|[^a-z])",
            RegexOptions.IgnoreCase);
        static readonly int ToolkitTime = Shader.PropertyToID("globalCustomTime");

        public static void Run()
        {
            try
            {
                Debug.Log($"[FxCat] done {Render()}");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogError($"[FxCat] FAIL {exception}");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
        }

        static int Render()
        {
            string output = Path.GetFullPath("Logs/fxcat");
            string tiles = Path.Combine(output, "tiles");
            Directory.CreateDirectory(tiles);
            var table = new StringBuilder("path\tguid\tpeak_time\tmax_particles\tpeak_size_native_m\tflags\n");
            var borderCache = new Dictionary<Texture, bool>();
            var groups = AssetDatabase.FindAssets("t:Prefab", Roots)
                .Select(guid => (Guid: guid, Path: AssetDatabase.GUIDToAssetPath(guid)))
                .Where(asset => IsSource(asset.Path))
                .OrderBy(asset => asset.Path, StringComparer.OrdinalIgnoreCase)
                .ToLookup(asset => Pack(asset.Path));

            var scene = EditorSceneManager.OpenPreviewScene(Staff.FieldPath);
            bool asyncShaders = ShaderUtil.allowAsyncCompilation;
            var previousTime = Shader.GetGlobalVector(ToolkitTime);
            Mesh socketMesh = null;
            int count = 0;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                var stage = Staff.CreateStage(scene, "Owned FX catalogue stage", out var scenery);
                socketMesh = SorcererSandboxBuild.PrepareStaffSheetCatalogue(stage.gameObject.AddComponent<SorcererCatalogue>());
                var hero = PathSheet.CreateHero(stage);
                var camera = Staff.CreateCamera(stage, scene);
                Vector3 anchor = OnGround(scene, stage.position) + Vector3.up * EffectHeight;
                PathSheet.ResetShot(camera, Width, Height);
                Staff.CloseView(camera, stage, new Bounds(anchor, Vector3.one * TargetSize));
                var left = -Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized;
                hero.transform.position = OnGround(scene, stage.position + left * ReferenceDistance);
                var heroBounds = Staff.MeasureBody(hero);
                if (hero.Held)
                    foreach (var renderer in hero.Held.GetComponentsInChildren<Renderer>())
                        if (renderer.enabled) heroBounds.Encapsulate(renderer.bounds);

                bool warmup = true;
                using var nameFont = new Drawing.Font("Segoe UI", 13, Drawing.FontStyle.Bold, Drawing.GraphicsUnit.Pixel);
                using var detailFont = new Drawing.Font("Segoe UI", 12, Drawing.FontStyle.Regular, Drawing.GraphicsUnit.Pixel);
                using var nameFormat = new Drawing.StringFormat(Drawing.StringFormat.GenericTypographic);
                nameFormat.Trimming = Drawing.StringTrimming.EllipsisCharacter;
                nameFormat.FormatFlags = Drawing.StringFormatFlags.NoWrap;
                foreach (string pack in Packs)
                {
                    int page = 1, slot = 0;
                    using var sheet = new Drawing.Bitmap(Width * Columns, (Height + LabelHeight) * Rows);
                    using var drawing = Drawing.Graphics.FromImage(sheet);
                    drawing.Clear(Drawing.Color.FromArgb(25, 23, 32));
                    foreach (var asset in groups[pack])
                    {
                        try
                        {
                            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(asset.Path);
                            if (!prefab) throw new InvalidDataException("Prefab could not be loaded.");
                            if (!IsEffect(prefab, pack)) continue;

                            string name = Path.GetFileNameWithoutExtension(asset.Path);
                            string tilePath = Path.Combine(tiles, $"{name}_{asset.Guid}.png");
                            using var effect = new PreviewEffect(prefab, stage, anchor);
                            PathSheet.ResetShot(camera, Width, Height);
                            Staff.CloseView(camera, stage, new Bounds(anchor, Vector3.one * TargetSize));
                            var peak = effect.FindPeak(camera, out int maxParticles);
                            float nativeSize = peak.Size;
                            Bounds frame = effect.Fit(camera, peak);
                            frame.Encapsulate(heroBounds);
                            string flags = GetFlags(prefab, maxParticles, borderCache);
                            PathSheet.ResetShot(camera, Width, Height);
                            Staff.CloseView(camera, stage, frame);
                            Staff.CaptureClearView(camera, frame, scenery, tilePath, ref warmup, Width, Height);

                            using var tile = Drawing.Image.FromFile(tilePath);
                            int x = slot % Columns * Width, y = slot / Columns * (Height + LabelHeight);
                            drawing.DrawImageUnscaled(tile, x, y);
                            drawing.DrawString($"{pack} / {name}", nameFont, Drawing.Brushes.WhiteSmoke,
                                new Drawing.RectangleF(x + 7, y + Height + 4, Width - 14, 18), nameFormat);
                            string time = peak.Time.ToString("0.000", CultureInfo.InvariantCulture);
                            string detail = flags.Length == 0 ? $"{time} s" : $"{time} s   |   {flags}";
                            drawing.DrawString(detail, detailFont, Drawing.Brushes.Wheat, x + 7, y + Height + 24);
                            table.AppendLine(FormattableString.Invariant(
                                $"{asset.Path}\t{asset.Guid}\t{time}\t{maxParticles}\t{nativeSize:0.000}\t{flags}"));
                            slot++;
                            count++;
                        }
                        catch (Exception exception)
                        {
                            Debug.LogError($"[FxCat] FAIL {asset.Path} — {exception.Message}");
                        }

                        if (slot != Columns * Rows) continue;
                        sheet.Save(Path.Combine(output, $"{pack}_{page++}.png"), Drawing.Imaging.ImageFormat.Png);
                        drawing.Clear(Drawing.Color.FromArgb(25, 23, 32));
                        slot = 0;
                    }
                    if (slot > 0) sheet.Save(Path.Combine(output, $"{pack}_{page}.png"), Drawing.Imaging.ImageFormat.Png);
                }
                File.WriteAllText(Path.Combine(output, "fxcat.tsv"), table.ToString(), new UTF8Encoding(false));
                return count;
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = asyncShaders;
                Shader.SetGlobalVector(ToolkitTime, previousTime);
                EditorSceneManager.ClosePreviewScene(scene);
                if (socketMesh) Object.DestroyImmediate(socketMesh);
            }
        }

        static Vector3 OnGround(Scene scene, Vector3 point)
        {
            if (scene.GetPhysicsScene().Raycast(point + Vector3.up * 2f, Vector3.down, out var hit,
                4f, 1, QueryTriggerInteraction.Ignore) && hit.collider.gameObject.scene == scene)
                point.y = hit.point.y;
            return point;
        }

        static bool IsSource(string path)
        {
            if (!path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) return false;
            var folders = path.Split('/');
            if (folders.Any(part => part.IndexOf("Hewn", StringComparison.OrdinalIgnoreCase) >= 0 ||
                part.IndexOf("Brushwork", StringComparison.OrdinalIgnoreCase) >= 0 ||
                part.IndexOf("Kevin Iglesias", StringComparison.OrdinalIgnoreCase) >= 0 ||
                part.StartsWith("InterfaceDarkFantasy", StringComparison.OrdinalIgnoreCase) ||
                part.Equals("PNB_Core", StringComparison.OrdinalIgnoreCase))) return false;
            if (path.IndexOf("/PNB_Swamp", StringComparison.OrdinalIgnoreCase) >= 0 &&
                SwampAmbience.IsMatch(Path.GetFileNameWithoutExtension(path))) return false;
            if (path.StartsWith(Toolkit + "/", StringComparison.OrdinalIgnoreCase)) return true;
            if (path.StartsWith(Hovl + "/", StringComparison.OrdinalIgnoreCase))
                return path.IndexOf("/Prefabs/", StringComparison.OrdinalIgnoreCase) >= 0;
            if (!path.StartsWith(Synty + "/", StringComparison.OrdinalIgnoreCase)) return false;
            return path.StartsWith(Synty + "/PolygonParticleFX/Prefabs/", StringComparison.OrdinalIgnoreCase) ||
                path.IndexOf("/FX/", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static string Pack(string path)
        {
            if (path.StartsWith(Toolkit + "/", StringComparison.OrdinalIgnoreCase)) return "AllIn1";
            if (path.StartsWith(Hovl + "/", StringComparison.OrdinalIgnoreCase)) return "Hovl";
            return path.Split('/')[2].ToLowerInvariant() switch
            {
                "polygonparticlefx" => "Synty ParticleFX",
                "polygondarkfantasy" => "Synty DarkFantasy",
                "polygondarkfortress" => "DarkFortress",
                "polygondungeonrealms" => "DungeonRealms",
                "polygonfantasyrivals" => "FantasyRivals",
                _ => "Generic"
            };
        }

        static bool IsEffect(GameObject prefab, string pack)
        {
            if (prefab.GetComponentInChildren<ParticleSystem>(true) ||
                prefab.GetComponentInChildren<TrailRenderer>(true) ||
                prefab.GetComponentInChildren<LineRenderer>(true)) return true;

            bool rootNamedFx = FxName.IsMatch(prefab.name);
            foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
            {
                Mesh mesh = renderer is SkinnedMeshRenderer skin ? skin.sharedMesh :
                    renderer.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
                if (!mesh) continue;
                if (rootNamedFx || FxName.IsMatch(renderer.name) || FxName.IsMatch(mesh.name)) return true;
                // The Toolkit also ships mesh-only FX authored on generically named primitives.
                if (pack == "AllIn1" && renderer.sharedMaterials.Any(IsToolkit)) return true;
            }
            return false;
        }

        static bool IsToolkit(Material material) => material && material.shader &&
            material.shader.name.StartsWith("AllIn1Vfx/", StringComparison.Ordinal);

        static string GetFlags(GameObject prefab, int maxParticles, Dictionary<Texture, bool> borderCache)
        {
            bool untextured = false, squareEdge = false;
            foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                bool particle = renderer is ParticleSystemRenderer;
                if (materials.Length == 0) untextured = true;
                foreach (var material in materials) Inspect(material, particle);
                if (renderer is ParticleSystemRenderer particleRenderer &&
                    particleRenderer.GetComponent<ParticleSystem>().trails.enabled &&
                    !materials.Contains(particleRenderer.trailMaterial))
                    Inspect(particleRenderer.trailMaterial, true);
            }

            var flags = new List<string>(4);
            if (untextured) flags.Add("untextured layer");
            if (squareEdge) flags.Add("square edge");
            if (!prefab.GetComponentInChildren<ParticleSystem>(true) &&
                !prefab.GetComponentInChildren<TrailRenderer>(true) &&
                !prefab.GetComponentInChildren<LineRenderer>(true)) flags.Add("mesh only");
            if (maxParticles < 5) flags.Add("<5 particles");
            return string.Join(", ", flags);

            void Inspect(Material material, bool particle)
            {
                var map = MainTexture(material);
                if (!map) untextured = true;
                else if (particle && !squareEdge)
                {
                    if (!borderCache.TryGetValue(map, out bool opaque))
                    {
                        opaque = HasOpaqueBorder(map);
                        borderCache.Add(map, opaque);
                    }
                    squareEdge = opaque;
                }
            }
        }

        static Texture MainTexture(Material material)
        {
            if (material)
                foreach (string property in MainMaps)
                    if (material.HasTexture(property) && material.GetTexture(property) is Texture map && map)
                        return map;
            return null;
        }

        static bool HasOpaqueBorder(Texture map)
        {
            if (map is Texture2D texture && texture.isReadable)
            {
                try { return Opaque(texture.GetPixels32(), texture.width, texture.height); }
                catch (UnityException) { } // Some readable GPU formats still require readback.
            }

            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(map.width, map.height, 0,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Texture2D pixels = null;
            try
            {
                Graphics.Blit(map, target);
                RenderTexture.active = target;
                pixels = new Texture2D(map.width, map.height, TextureFormat.RGBA32, false, true);
                pixels.ReadPixels(new Rect(0, 0, map.width, map.height), 0, 0, false);
                return Opaque(pixels.GetPixels32(), map.width, map.height);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                if (pixels) Object.DestroyImmediate(pixels);
            }

            static bool Opaque(Color32[] colors, int width, int height)
            {
                int lastRow = (height - 1) * width;
                for (int x = 0; x < width; x++)
                    if (colors[x].a < 128 || colors[lastRow + x].a < 128) return false;
                for (int y = 1; y < height - 1; y++)
                    if (colors[y * width].a < 128 || colors[y * width + width - 1].a < 128) return false;
                return true;
            }
        }

        struct Frame
        {
            public Bounds? Bounds;
            public float Time;
            public int VisibleParticles;
            public bool HasRendererTrail;
            public float Size => Bounds is Bounds b ? Mathf.Max(b.size.x, b.size.y, b.size.z) : 0f;

            public void Add(Vector3 point)
            {
                if (!float.IsFinite(point.x) || !float.IsFinite(point.y) || !float.IsFinite(point.z)) return;
                var bounds = Bounds ?? new Bounds(point, Vector3.zero);
                bounds.Encapsulate(point);
                Bounds = bounds;
            }
        }

        sealed class PreviewEffect : IDisposable
        {
            const float ArcDuration = .5f, ArcLength = 3f, ArcAngle = .9f;
            const ParticleSystemBakeMeshOptions WorldBake =
                ParticleSystemBakeMeshOptions.BakePosition | ParticleSystemBakeMeshOptions.BakeRotationAndScale;
            readonly Vector3 anchor;
            readonly Transform root, model;
            readonly Renderer[] renderers;
            readonly ParticleSystem[] particles, emitters;
            readonly TrailTrack[] trails;
            readonly LineTrack[] lines;
            readonly bool moveOnArc;
            readonly (GameObject Target, AnimationClip Clip)[] animations;
            readonly List<(Transform Transform, Quaternion Base, Vector3 Axis, float Speed)> rotations = new();
            readonly List<Material> materialCopies = new();
            readonly List<Vector3> vertices = new();
            readonly Dictionary<ParticleSystemRenderer, Bounds> particleMeshes = new();
            Mesh baked;
            ParticleSystem.Particle[] live = Array.Empty<ParticleSystem.Particle>();

            public PreviewEffect(GameObject prefab, Transform stage, Vector3 anchor)
            {
                this.anchor = anchor;
                root = new GameObject("Catalogue preview").transform;
                root.SetParent(stage, false);
                root.position = anchor;
                root.gameObject.SetActive(false);
                try
                {
                    model = Object.Instantiate(prefab, root, false).transform;
                    model.localPosition = Vector3.zero;
                    model.gameObject.SetActive(true);
                    foreach (var script in model.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        if (!script) continue;
                        if (script.GetType().Name == "AllIn1AutoRotate")
                        {
                            using var source = new SerializedObject(script);
                            rotations.Add((script.transform, script.transform.localRotation,
                                source.FindProperty("rotationAxis").vector3Value,
                                source.FindProperty("rotationSpeed").floatValue));
                        }
                        Object.DestroyImmediate(script);
                    }
                    foreach (var audio in model.GetComponentsInChildren<AudioSource>(true)) audio.enabled = false;

                    var tracks = new List<(GameObject, AnimationClip)>();
                    foreach (var animator in model.GetComponentsInChildren<Animator>(true))
                    {
                        var clip = animator.runtimeAnimatorController?.animationClips.FirstOrDefault();
                        if (animator.enabled && clip) tracks.Add((animator.gameObject, clip));
                        animator.enabled = false;
                    }
                    foreach (var animation in model.GetComponentsInChildren<Animation>(true))
                    {
                        if (animation.enabled && animation.clip) tracks.Add((animation.gameObject, animation.clip));
                        animation.enabled = false;
                    }
                    animations = tracks.ToArray();
                    renderers = model.GetComponentsInChildren<Renderer>(true);
                    foreach (var renderer in renderers)
                    {
                        var materials = renderer.sharedMaterials;
                        bool copied = false;
                        for (int i = 0; i < materials.Length; i++)
                        {
                            var material = CopyForPreview(materials[i]);
                            copied |= material != materials[i];
                            materials[i] = material;
                        }
                        if (copied) renderer.sharedMaterials = materials;
                        if (renderer is ParticleSystemRenderer particleRenderer &&
                            particleRenderer.renderMode == ParticleSystemRenderMode.Mesh && particleRenderer.meshCount > 0)
                        {
                            var meshes = new Mesh[particleRenderer.meshCount];
                            particleRenderer.GetMeshes(meshes);
                            Bounds? combined = null;
                            foreach (var mesh in meshes)
                            {
                                if (!mesh) continue;
                                var bounds = combined ?? mesh.bounds;
                                bounds.Encapsulate(mesh.bounds);
                                combined = bounds;
                            }
                            if (combined.HasValue) particleMeshes.Add(particleRenderer, combined.Value);
                        }
                    }

                    particles = model.GetComponentsInChildren<ParticleSystem>(true);
                    var subEmitters = new HashSet<ParticleSystem>();
                    for (int i = 0; i < particles.Length; i++)
                    {
                        var system = particles[i];
                        var main = system.main;
                        main.playOnAwake = false;
                        main.stopAction = ParticleSystemStopAction.None;
                        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                        if (system.useAutoRandomSeed)
                        {
                            system.useAutoRandomSeed = false;
                            system.randomSeed = (uint)(137 + i * 31);
                        }
                        var subs = system.subEmitters;
                        for (int j = 0; j < subs.subEmittersCount; j++) subEmitters.Add(subs.GetSubEmitterSystem(j));
                    }
                    emitters = particles.Where(system => !subEmitters.Contains(system) && !HasParticleParent(system)).ToArray();
                    trails = model.GetComponentsInChildren<TrailRenderer>(true).Select(trail => new TrailTrack(trail)).ToArray();
                    moveOnArc = trails.Length > 0 || particles.Any(system =>
                        system.emission.enabled && CurveMaximum(system.emission.rateOverDistance) > 0f);
                    lines = model.GetComponentsInChildren<LineRenderer>(true).Select(line => new LineTrack(line, prefab.transform)).ToArray();
                    root.gameObject.SetActive(true);
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            bool HasParticleParent(ParticleSystem system)
            {
                for (var parent = system.transform.parent; parent != root; parent = parent.parent)
                    if (parent.TryGetComponent<ParticleSystem>(out _)) return true;
                return false;
            }

            Material CopyForPreview(Material source)
            {
                if (!source) return source;
                bool toolkit = IsToolkit(source) && source.shader.keywordSpace.FindKeyword("TIMEISCUSTOM_ON").isValid;
                if (!toolkit && animations.Length == 0) return source;
                var copy = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
                materialCopies.Add(copy);
                // Drive shader motion from the same clock as the sampled animation and particles.
                if (toolkit) copy.EnableKeyword("TIMEISCUSTOM_ON");
                return copy;
            }

            public Frame FindPeak(Camera camera, out int maxParticles)
            {
                float preferred = animations.Length == 0 ? .35f : animations.Max(track => track.Clip.length) * .5f;
                float end = Mathf.Max(.75f, preferred * 2f);
                foreach (var system in particles) end = Mathf.Max(end, EmissionWindow(system));
                end = Mathf.Min(end, 60f);

                var best = new Frame();
                maxParticles = 0;
                Restart();
                int steps = Mathf.CeilToInt(end / Step);
                for (int i = 0; i <= steps; i++)
                {
                    if (i > 0) Advance(i);
                    int liveCount = 0;
                    foreach (var system in particles)
                        if (system.gameObject.activeInHierarchy) liveCount += system.particleCount;
                    maxParticles = Mathf.Max(maxParticles, liveCount);
                    // Keep the search dense around quick impacts and still let long effects settle.
                    if (i > 120 && i % 3 != 0 && i != steps) continue;
                    var current = Measure(camera);
                    current.Time = i * Step;
                    if (current.Size <= .00001f) continue;
                    if (IsBetter(current, best, preferred)) best = current;
                }
                if (!best.Bounds.HasValue) throw new InvalidDataException("No live effect geometry in the simulation window.");
                return best;
            }

            static bool IsBetter(Frame current, Frame best, float preferred)
            {
                if (!best.Bounds.HasValue) return true;
                if (current.HasRendererTrail != best.HasRendererTrail) return current.HasRendererTrail;
                if (current.VisibleParticles != best.VisibleParticles) return current.VisibleParticles > best.VisibleParticles;
                if (Mathf.Abs(current.Size - best.Size) > .001f) return current.Size > best.Size;
                return Mathf.Abs(current.Time - preferred) < Mathf.Abs(best.Time - preferred);
            }

            static float EmissionWindow(ParticleSystem system)
            {
                var main = system.main;
                // For looping emitters, cap the cycle search but still account for start delay and buildup.
                float duration = main.loop ? Mathf.Min(main.duration, 10f) : main.duration;
                var emission = system.emission;
                for (int i = 0; i < emission.burstCount; i++)
                    duration = Mathf.Max(duration, emission.GetBurst(i).time);
                return (CurveMaximum(main.startDelay) + duration + CurveMaximum(main.startLifetime)) /
                    Mathf.Max(.01f, main.simulationSpeed);
            }

            static float CurveMaximum(ParticleSystem.MinMaxCurve value) => value.mode switch
            {
                ParticleSystemCurveMode.Constant => value.constant,
                ParticleSystemCurveMode.TwoConstants => Mathf.Max(value.constantMin, value.constantMax),
                ParticleSystemCurveMode.Curve => CurveMaximum(value.curve) * value.curveMultiplier,
                _ => Mathf.Max(CurveMaximum(value.curveMin), CurveMaximum(value.curveMax)) * value.curveMultiplier
            };

            static float CurveMaximum(AnimationCurve curve)
            {
                float max = 0f;
                for (int i = 0; i < curve.length; i++) max = Mathf.Max(max, curve[i].value);
                return max;
            }

            public Bounds Fit(Camera camera, Frame peak)
            {
                float scale = TargetSize / peak.Size;
                Frame normalized = peak;
                for (int i = 0; i < 3; i++)
                {
                    root.localScale = Vector3.one * scale;
                    foreach (var trail in trails) trail.SetScale(scale);
                    foreach (var line in lines) line.SetScale(scale);
                    Replay(peak.Time);
                    normalized = Measure(camera);
                    if (normalized.Size <= .00001f) throw new InvalidDataException("Effect disappeared during normalization.");
                    if (Mathf.Abs(normalized.Size - TargetSize) <= .04f) break;
                    scale *= TargetSize / normalized.Size;
                }
                root.position += anchor - normalized.Bounds.Value.center;
                Replay(peak.Time);
                return Measure(camera).Bounds ?? throw new InvalidDataException("Effect disappeared after placement.");
            }

            void Replay(float time)
            {
                Restart();
                int steps = Mathf.RoundToInt(time / Step);
                for (int i = 1; i <= steps; i++) Advance(i);
            }

            void Restart()
            {
                // Clear world-space particles and manual trail history before replaying at a new scale or position.
                foreach (var system in particles) system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                foreach (var trail in trails) trail.Clear();
                SetPose(0f);
                Simulate(0f, true);
                foreach (var trail in trails) trail.Record(0f);
            }

            void Advance(int step)
            {
                float time = step * Step;
                SetPose(time);
                Simulate(Step, false);
                foreach (var trail in trails) trail.Record(time);
            }

            void Simulate(float seconds, bool restart)
            {
                foreach (var system in emitters)
                    if (system.gameObject.activeInHierarchy)
                        system.Simulate(seconds, withChildren: true, restart: restart, fixedTimeStep: false);
            }

            void SetPose(float time)
            {
                Shader.SetGlobalVector(ToolkitTime, new Vector4(time / 20f, time, time * 2f, time * 3f));
                foreach (var (target, clip) in animations)
                    clip.SampleAnimation(target, Mathf.Min(time, clip.length));
                foreach (var (transform, original, axis, speed) in rotations)
                    transform.localRotation = original * Quaternion.AngleAxis(speed * time, axis);
                if (moveOnArc)
                {
                    float angle = ArcAngle * (Mathf.Clamp01(time / ArcDuration) - .5f);
                    float radius = ArcLength / ArcAngle;
                    model.localPosition = new Vector3(radius * (1f - Mathf.Cos(angle)), 0f, radius * Mathf.Sin(angle));
                }
                foreach (var line in lines) line.Place(root);
            }

            Frame Measure(Camera camera)
            {
                var frame = new Frame();
                foreach (var renderer in renderers)
                {
                    if (!renderer.enabled || renderer.forceRenderingOff || !renderer.gameObject.activeInHierarchy) continue;
                    switch (renderer)
                    {
                        case ParticleSystemRenderer particleRenderer:
                            MeasureParticles(particleRenderer, camera, ref frame);
                            break;
                        case TrailRenderer trail when trail.positionCount >= 2:
                            frame.HasRendererTrail = true;
                            var trailBounds = PointBounds(trail.positionCount, trail.GetPosition);
                            trailBounds.Expand(trail.widthMultiplier * CurveMaximum(trail.widthCurve));
                            AddBounds(trailBounds, ref frame);
                            break;
                        case LineRenderer line when line.positionCount >= 2:
                            var lineBounds = PointBounds(line.positionCount, i => line.useWorldSpace
                                ? line.GetPosition(i) : line.transform.TransformPoint(line.GetPosition(i)));
                            lineBounds.Expand(line.widthMultiplier * CurveMaximum(line.widthCurve));
                            AddBounds(lineBounds, ref frame);
                            break;
                        case MeshRenderer mesh when mesh.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh:
                            foreach (var point in PathSheet.Corners(filter.sharedMesh.bounds))
                                frame.Add(filter.transform.TransformPoint(point));
                            break;
                        case SkinnedMeshRenderer skin when skin.sharedMesh:
                            AddBounds(skin.bounds, ref frame);
                            break;
                    }
                }
                return frame;
            }

            static Bounds PointBounds(int count, Func<int, Vector3> getPosition)
            {
                var bounds = new Bounds(getPosition(0), Vector3.zero);
                for (int i = 1; i < count; i++) bounds.Encapsulate(getPosition(i));
                return bounds;
            }

            static void AddBounds(Bounds bounds, ref Frame frame)
            {
                frame.Add(bounds.min);
                frame.Add(bounds.max);
            }

            void MeasureParticles(ParticleSystemRenderer renderer, Camera camera, ref Frame frame)
            {
                var system = renderer.GetComponent<ParticleSystem>();
                int count = system.particleCount;
                bool sprites = renderer.renderMode != ParticleSystemRenderMode.None && renderer.sharedMaterial;
                var trailsModule = system.trails;
                bool trailGeometry = false;
                if (trailsModule.enabled && renderer.trailMaterial && (count > 0 || !trailsModule.dieWithParticles))
                {
                    if (!baked) baked = new Mesh();
                    baked.Clear();
                    renderer.BakeTrailsMesh(baked, camera, WorldBake);
                    baked.GetVertices(vertices);
                    trailGeometry = vertices.Count > 0;
                    foreach (var vertex in vertices) frame.Add(vertex);
                }
                if (count == 0 || (!sprites && !trailGeometry)) return;

                // Measure live sprite approximations without baking particle billboards in batch mode.
                if (live.Length < count) Array.Resize(ref live, Mathf.NextPowerOfTwo(count));
                count = system.GetParticles(live);
                var main = system.main;
                var simulation = main.simulationSpace switch
                {
                    ParticleSystemSimulationSpace.Local => system.transform,
                    ParticleSystemSimulationSpace.Custom => main.customSimulationSpace,
                    _ => null
                };
                var scale = system.transform.lossyScale;
                scale = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
                bool meshParticle = particleMeshes.TryGetValue(renderer, out var meshBounds);
                for (int i = 0; i < count; i++)
                {
                    var particle = live[i];
                    var size = Vector3.Scale(particle.GetCurrentSize3D(system), scale);
                    bool opaque = particle.GetCurrentColor(system).a >= 3;
                    bool visible = sprites && opaque && size.sqrMagnitude > .00000001f;
                    if (visible || (trailGeometry && (opaque || !trailsModule.inheritParticleColor))) frame.VisibleParticles++;
                    if (!visible) continue;
                    var centre = simulation ? simulation.TransformPoint(particle.position) : particle.position;
                    if (meshParticle)
                    {
                        var rotation = Quaternion.Euler(particle.rotation3D);
                        if (simulation) rotation = simulation.rotation * rotation;
                        var offset = rotation * Vector3.Scale(meshBounds.center, size);
                        var extent = Vector3.Scale(meshBounds.extents, size);
                        var meshExtent = Abs(rotation * (Vector3.right * extent.x)) +
                            Abs(rotation * (Vector3.up * extent.y)) + Abs(rotation * (Vector3.forward * extent.z));
                        frame.Add(centre + offset - meshExtent);
                        frame.Add(centre + offset + meshExtent);
                        continue;
                    }
                    var radius = Vector3.one * (Mathf.Max(size.x, size.y, size.z) * .5f);
                    frame.Add(centre - radius);
                    frame.Add(centre + radius);
                    if (renderer.renderMode != ParticleSystemRenderMode.Stretch) continue;
                    var velocity = particle.totalVelocity;
                    if (simulation) velocity = simulation.TransformVector(velocity);
                    var tail = centre - velocity.normalized *
                        (radius.x * renderer.lengthScale + velocity.magnitude * renderer.velocityScale);
                    frame.Add(tail - radius);
                    frame.Add(tail + radius);
                }
            }

            static Vector3 Abs(Vector3 value) =>
                new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));

            public void Dispose()
            {
                if (root) Object.DestroyImmediate(root.gameObject);
                if (baked) Object.DestroyImmediate(baked);
                foreach (var material in materialCopies) if (material) Object.DestroyImmediate(material);
            }

            sealed class TrailTrack
            {
                readonly TrailRenderer trail;
                readonly bool emitting;
                readonly float nativeWidth, nativeDistance;
                readonly List<(float Time, Vector3 Point)> points = new();

                public TrailTrack(TrailRenderer trail)
                {
                    this.trail = trail;
                    emitting = trail.emitting;
                    nativeWidth = trail.widthMultiplier;
                    nativeDistance = trail.minVertexDistance;
                    trail.emitting = false;
                    trail.autodestruct = false;
                }

                public void SetScale(float scale)
                {
                    trail.widthMultiplier = nativeWidth * scale;
                    trail.minVertexDistance = nativeDistance * scale;
                }

                public void Clear()
                {
                    points.Clear();
                    trail.Clear();
                }

                public void Record(float time)
                {
                    if (!trail.enabled || !trail.gameObject.activeInHierarchy) return;
                    var point = trail.transform.position;
                    if (emitting && (points.Count == 0 ||
                        (point - points[points.Count - 1].Point).sqrMagnitude > trail.minVertexDistance * trail.minVertexDistance))
                        points.Add((time, point));
                    int expired = 0;
                    while (expired < points.Count && points[expired].Time < time - trail.time) expired++;
                    if (expired > 0) points.RemoveRange(0, expired);
                    // TrailRenderer has no manual clock. Populate its history with the visited arc positions.
                    trail.Clear();
                    foreach (var entry in points) trail.AddPosition(entry.Point);
                }
            }

            sealed class LineTrack
            {
                readonly LineRenderer line;
                readonly float nativeWidth;
                readonly Vector3[] source, world;

                public LineTrack(LineRenderer line, Transform prefab)
                {
                    this.line = line;
                    nativeWidth = line.widthMultiplier;
                    if (!line.useWorldSpace) return;
                    source = new Vector3[line.positionCount];
                    world = new Vector3[source.Length];
                    line.GetPositions(source);
                    for (int i = 0; i < source.Length; i++)
                        source[i] -= prefab.position;
                }

                public void SetScale(float scale) => line.widthMultiplier = nativeWidth * scale;

                public void Place(Transform root)
                {
                    if (source == null) return;
                    for (int i = 0; i < source.Length; i++) world[i] = root.TransformPoint(source[i]);
                    line.SetPositions(world);
                }
            }
        }
    }
}
