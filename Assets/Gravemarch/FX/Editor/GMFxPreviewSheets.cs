using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.VFX;
using Drawing = System.Drawing;
using Imaging = System.Drawing.Imaging;
using Object = UnityEngine.Object;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

namespace Gravemarch.CoreEditor
{
    public static class GMFxPreviewSheets
    {
        const int CellSize = 512, Columns = 4, PageSize = 24, FramesPerPrefab = 4;
        const int HeaderHeight = 46, LabelHeight = 64, CaptionHeight = 27;
        const int Rate = 60, Early = 6, DefaultPeak = 18, Late = 48;
        const float Step = 1f / Rate;
        const string ColdHarrow = "Assets/Gravemarch/World/Scenes/Battle_ColdHarrow.unity";
        const string WorldArt = "Assets/Gravemarch/World/Generated/R35Scenery/";
        const string Toolkit = "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/";
        const string Prefix = "[FX Preview] ";

        static readonly string[] KnightSkills =
        {
            "rimesweep", "shatterblow", "markingthrust", "headsmansleap", "rendingflurry",
            "bonebreaker", "gravequake", "harvest", "cleave"
        };

        static readonly (string category, string terms)[] Categories =
        {
            ("ground-crack-decal", @"ground ?crack|ground ?decal|decal|fissure|fracture|crater|footprint"),
            ("slash-arc", @"slash[a-z]*|arc|cleave|swipe|sweep|swing|scythe|swoosh"),
            ("thrust-streak", @"thrust|streak|pierc[a-z]*|lunge|spear|beam|line ?attack|projectile|fin streak|fin line"),
            ("shockwave-ring", @"shock ?waves?|rings?|pulse ?wave|ripple|wave ?circle"),
            ("frost-ice", @"frost[a-z]*|ice|icy|frozen|freeze|rime|snow|glacier"),
            ("dark-hex-curse", @"dark|shadow|hex[a-z]*|curse[a-z]*|doom[a-z]*|venom|poison|void|evil|necrotic|wight"),
            ("blood", @"blood[a-z]*|gore|splat[a-z]*|bleed[a-z]*"),
            ("bone-dust-debris-rock", @"bone[a-z]*|dust|debris|rocks?|stone|earth|gravel|dirt|rubble|sand"),
            ("fire-ember", @"fire[a-z]*|flame[a-z]*|embers?|burn[a-z]*|lava|inferno"),
            ("lightning-energy", @"lightning|electric[a-z]*|static|thunder|zap|energy|plasma"),
            ("trail-ribbon", @"trails?|ribbons?|afterimage"),
            ("aura-buff", @"auras?|buff[a-z]*|ward[a-z]*|shield[a-z]*|bless[a-z]*|heal[a-z]*|holy"),
            ("impact-hit", @"impact[a-z]*|hits?|contact|burst|explosion|spark[a-z]*|muzzle|puff[a-z]*"),
            ("ground-crack-decal", @"ground|crack[a-z]*|puddle|scorch|land ?mark|sigil")
        };

        public static void Render()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException(Prefix + "Run in Edit mode with a graphics device.");
            if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset)
                throw new InvalidOperationException(Prefix + "The active pipeline must be Gravemarch's URP asset.");

            string project = Directory.GetParent(Application.dataPath).FullName;
            string output = OutputFolder(project);
            var issues = new List<string>();
            var index = new List<string>
            {
                "prefab_path\tcategory\tsheet_page\tcell\tmain_colours\tmax_particle_size_m\tmain_texture_resolution\tground_decal"
            };
            var oldActive = RenderTexture.active;
            var oldRandom = UnityEngine.Random.state;
            bool oldAsync = ShaderUtil.allowAsyncCompilation;
            bool oldStreaming = Texture.streamingTextureForceLoadAll;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                Texture.streamingTextureForceLoadAll = true;
                var inventory = Collect(issues);
                Debug.Log($"{Prefix}Collected {inventory.Count} effects for {output}");
                using var preview = new Preview();
                using var typography = new Typography();
                foreach (var category in inventory.GroupBy(entry => entry.category).OrderBy(group => group.Key, StringComparer.Ordinal))
                    RenderCategory(preview, typography, output, category, index, issues);
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = oldAsync;
                Texture.streamingTextureForceLoadAll = oldStreaming;
                UnityEngine.Random.state = oldRandom;
                RenderTexture.active = oldActive;
                File.WriteAllLines(Path.Combine(output, "index.tsv"), index);
                WriteIssues(output, issues);
            }

            int current = 0;
            try
            {
                using var typography = new Typography();
                current = RenderCurrent(project, output, typography, issues);
            }
            catch (Exception error)
            {
                Warn(issues, "current", "Knight sandbox", error.Message);
            }
            finally { WriteIssues(output, issues); }

            Debug.Log($"{Prefix}{index.Count - 1} prefab previews and {current}/{KnightSkills.Length} current Knight sheets in {output}.");
            if (index.Count == 1 || current != KnightSkills.Length)
                throw new InvalidOperationException(Prefix + "Incomplete output. See skipped.tsv and the Unity log.");
        }

        static string OutputFolder(string project)
        {
            string output = Path.Combine(project, "docs", "fx_preview");
            if (Directory.Exists(output))
                return output;

            // Keep the project-relative review link and put the generated PNGs on the user's output drive.
            string date = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string target = Path.Combine(@"D:\Codex\outputs", date, "gravemarch-inventory-fx-preview");
            Directory.CreateDirectory(target);
            string quotedOutput = "'" + output.Replace("'", "''") + "'";
            string quotedTarget = "'" + target.Replace("'", "''") + "'";
            string command = $"$ErrorActionPreference='Stop'; New-Item -ItemType Junction -Path {quotedOutput} -Target {quotedTarget} | Out-Null";
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(command));
            using var junction = Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -EncodedCommand " + encoded)
            { UseShellExecute = false, CreateNoWindow = true });
            junction.WaitForExit();
            if (junction.ExitCode != 0 || !Directory.Exists(output))
                throw new IOException($"{Prefix}Could not link {output} to {target}.");
            return output;
        }

        static void WriteIssues(string output, List<string> issues)
            => File.WriteAllLines(Path.Combine(output, "skipped.tsv"), new[] { "status\tpath_or_skill\treason" }.Concat(issues));

        static void Warn(List<string> issues, string status, string path, string reason)
        {
            issues.Add($"{status}\t{path}\t{reason.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ')}");
            if (status != "excluded") Debug.LogWarning($"{Prefix}{path}: {reason}");
        }

        static bool InInventory(string path)
        {
            if (!path.StartsWith("Assets/", StringComparison.Ordinal) || !path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                return false;
            if (path.StartsWith("Assets/Hovl Studio/", StringComparison.Ordinal) ||
                path.StartsWith("Assets/Synty/PolygonParticleFX/", StringComparison.Ordinal) ||
                path.StartsWith(Toolkit, StringComparison.Ordinal))
                return true;
            var folders = path.Split(new[] { '/' }, StringSplitOptions.None);
            for (int i = 1; i < folders.Length - 1; i++)
                if (Matches(Words(folders[i]), @"fx|vfx|effects?|particles?|polygon particle fx")) return true;
            return false;
        }

        static string Words(string name)
        {
            name = Regex.Replace(name, @"([A-Z])([A-Z][a-z])", "$1 $2");
            name = Regex.Replace(name, @"([a-z\d])([A-Z])", "$1 $2");
            return Regex.Replace(name, "[^a-zA-Z0-9]+", " ").Trim().ToLowerInvariant();
        }

        static bool Matches(string words, string terms) => Regex.IsMatch(words, @"\b(?:" + terms + @")\b");

        static string Exclusion(string words)
        {
            if (Matches(words, @"ui|hud|canvas|screen ?space|screen ?overlay|menu|health ?bar")) return "UI";
            bool combat = Matches(words, @"attack|impact|slash|hit|burst|cone|thrust");
            if (Matches(words, @"weather|blizzard|rain|snow|snow ?fall|snow ?storm|sand ?storm|hail") && !combat)
                return "Weather";
            if (Matches(words, @"fog|mist|haze") && !combat && !Matches(words, @"frost|ice|blood|poison|hex|curse"))
                return "Ambient fog";
            if (Matches(words, @"fire ?pits?|camp ?fires?|bon ?fires?|braziers?|torch(?:es)?") && !combat)
                return "Fire pit or torch";
            return null;
        }

        static List<Entry> Collect(List<string> issues)
        {
            var inventory = new List<Entry>();
            foreach (string path in AssetDatabase.GetAllAssetPaths().Where(InInventory).OrderBy(path => path, StringComparer.Ordinal))
            {
                try
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (!prefab) throw new InvalidDataException("Could not load the prefab.");
                    var particles = prefab.GetComponentsInChildren<ParticleSystem>(true);
                    var trails = prefab.GetComponentsInChildren<TrailRenderer>(true);
                    var lines = prefab.GetComponentsInChildren<LineRenderer>(true);
                    if (particles.Length + trails.Length + lines.Length == 0 && !prefab.GetComponentInChildren<VisualEffect>(true))
                        continue;

                    string name = Words(prefab.name);
                    string reason = Exclusion(name);
                    if (reason == null && prefab.GetComponent<Canvas>()) reason = "UI canvas";
                    if (reason != null)
                    {
                        Warn(issues, "excluded", path, reason);
                        continue;
                    }

                    var renderers = prefab.GetComponentsInChildren<Renderer>(true);
                    bool decal = prefab.GetComponentInChildren<DecalProjector>(true) ||
                        renderers.Any(renderer => IsGroundDecal(renderer, name));
                    string parts = Words(string.Join(" ", renderers.Where(r => r.gameObject != prefab)
                        .Select(r => r.name).Concat(renderers.SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.name))));
                    string category = Category(name) ?? Category(parts) ??
                        (decal ? "ground-crack-decal" : trails.Length > 0 || lines.Length > 0 ||
                            particles.Any(p => p.trails.enabled) ? "trail-ribbon" : "other");
                    inventory.Add(new Entry { path = path, category = category, decal = decal });
                }
                catch (Exception error) { Warn(issues, "failed", path, error.Message); }
            }
            return inventory;
        }

        static string Category(string words)
            => Categories.FirstOrDefault(row => Matches(words, row.terms)).category;

        static bool IsGroundDecal(Renderer renderer, string prefabName)
        {
            string label = Words(renderer.name + " " + string.Join(" ", renderer.sharedMaterials.Where(m => m)
                .Select(m => m.name + " " + (m.shader ? m.shader.name : ""))));
            if (Matches(label, @"decal|ground ?crack|crack ?ground|ground ?wipe|ground ?mark|scorch|puddle"))
                return true;
            if (renderer is ParticleSystemRenderer ps)
                return ps.alignment == ParticleSystemRenderSpace.World &&
                    Matches(label + " " + prefabName, @"ground|crack|rune|sigil|ring") &&
                    (Mathf.Abs(Vector3.Dot(ps.transform.forward, Vector3.up)) > .83f ||
                        Matches(label, @"ground|floor|crack"));
            var mesh = renderer.GetComponent<MeshFilter>();
            if (!mesh || !mesh.sharedMesh) return false;
            var bounds = mesh.sharedMesh.bounds;
            Vector3 x = renderer.transform.TransformVector(Vector3.right * bounds.size.x);
            Vector3 y = renderer.transform.TransformVector(Vector3.up * bounds.size.y);
            Vector3 z = renderer.transform.TransformVector(Vector3.forward * bounds.size.z);
            float vertical = Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y);
            return vertical < .07f && Matches(label + " " + prefabName, @"ground|floor|crack|rune|sigil|ring|circle");
        }

        sealed class Entry
        {
            internal string path, category;
            internal bool decal;
        }

        static void RenderCategory(Preview preview, Typography typography, string output,
            IGrouping<string, Entry> category, List<string> index, List<string> issues)
        {
            var entries = category.ToArray();
            int count = 0;
            for (int start = 0; start < entries.Length; start += PageSize)
            {
                int capacity = Math.Min(PageSize, entries.Length - start);
                string page = $"{category.Key}_{start / PageSize + 1}.png";
                var rows = new List<string>();
                using (var sheet = new Sheet(typography, Math.Min(capacity, Columns), (capacity + Columns - 1) / Columns,
                    $"{category.Key.Replace('-', ' ')}   /   {start / PageSize + 1}"))
                {
                    for (int i = start; i < start + capacity; i++)
                    {
                        var entry = entries[i];
                        try
                        {
                            var result = preview.Capture(entry.path);
                            int row = rows.Count / Columns, column = rows.Count % Columns;
                            string name = Path.GetFileNameWithoutExtension(entry.path);
                            string location = Path.GetDirectoryName(entry.path).Replace('\\', '/');
                            sheet.Label(row, column, name, location.StartsWith("Assets/") ? location.Substring(7) : location);
                            for (int frame = 0; frame < FramesPerPrefab; frame++)
                                sheet.Frame(row, column, frame, result.pixels[frame], result.captions[frame]);
                            rows.Add(FormattableString.Invariant($"{entry.path}\t{entry.category}\t{page}\tR{row + 1}C{column + 1}\t{result.colours}\t{result.size}\t{result.texture}\t{(entry.decal ? "yes" : "no")}"));
                            if (result.colours == "none")
                                Warn(issues, "review", entry.path, "No visible change from the preview plate at the sampled times.");
                        }
                        catch (Exception error) { Warn(issues, "failed", entry.path, error.Message); }
                    }
                    if (rows.Count > 0) sheet.Save(Path.Combine(output, page), (rows.Count + Columns - 1) / Columns);
                }
                index.AddRange(rows);
                count += rows.Count;
            }
            Debug.Log($"{Prefix}{category.Key}: {count}/{entries.Length}");
        }

        sealed class Preview : IDisposable
        {
            const int VolumeLayer = 30;
            const float GroundHeight = -.015f;
            readonly Scene scene;
            readonly Camera camera;
            readonly CameraRig rig;
            readonly GameObject staging;
            readonly RenderTexture target;
            readonly Texture2D pixels;
            readonly Material neutral;
            readonly Color32[] battlePlate, closePlate;
            ParticleSystem.Particle[] live = Array.Empty<ParticleSystem.Particle>();

            internal Preview()
            {
                scene = EditorSceneManager.NewPreviewScene();
                try
                {
                    var post = AssetDatabase.LoadAssetAtPath<VolumeProfile>(WorldArt + "R35_ColdHarrow_Post.asset");
                    if (!post || !post.TryGet<Bloom>(out var bloom) || !bloom.active || bloom.intensity.value <= 0f)
                        throw new InvalidDataException("Cold Harrow's enabled Bloom profile is missing.");
                    var ground = AssetDatabase.LoadAssetAtPath<Material>(
                        WorldArt + "R35M_FinalGroundColdHarrow_06e3dfc5c2dceb045bc09c749cf254b7.mat");
                    if (!ground) throw new InvalidDataException("Cold Harrow's ground material is missing.");
                    var plate = Primitive("Cold Harrow ground", PrimitiveType.Plane, new Vector3(0, GroundHeight, 0),
                        new Vector3(5, 1, 5), ground);
                    plate.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    neutral = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(.43f, .44f, .45f) };
                    Primitive("1.8 m scale reference", PrimitiveType.Capsule,
                        new Vector3(-1.45f, .9f, -.55f), new Vector3(.53f, .9f, .53f), neutral);

                    var key = Create("Moon key").AddComponent<Light>();
                    key.type = LightType.Directional;
                    key.transform.rotation = Quaternion.Euler(53, -34, 0);
                    key.intensity = .82f;
                    key.color = new Color32(190, 202, 229, 255);
                    key.shadows = LightShadows.Soft;
                    var fill = Create("Soft fill").AddComponent<Light>();
                    fill.type = LightType.Directional;
                    fill.transform.rotation = Quaternion.Euler(38, 150, 0);
                    fill.intensity = .32f;
                    fill.color = new Color32(211, 214, 220, 255);

                    var volume = Create("Cold Harrow post-processing").AddComponent<Volume>();
                    volume.gameObject.layer = VolumeLayer;
                    volume.isGlobal = true;
                    volume.priority = 10f;
                    volume.sharedProfile = post;
                    camera = Create("FX preview camera").AddComponent<Camera>();
                    camera.enabled = false;
                    camera.scene = scene;
                    camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
                    camera.clearFlags = CameraClearFlags.SolidColor;
                    camera.backgroundColor = new Color32(23, 28, 37, 255);
                    camera.allowHDR = true;
                    camera.nearClipPlane = .1f;
                    camera.farClipPlane = 100f;
                    camera.aspect = 1f;
                    var cameraData = camera.GetUniversalAdditionalCameraData();
                    cameraData.volumeLayerMask = 1 << VolumeLayer;
                    cameraData.renderPostProcessing = true;
                    cameraData.requiresDepthTexture = true;
                    cameraData.requiresColorTexture = true;
                    cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                    rig = camera.gameObject.AddComponent<CameraRig>();
                    rig.enabled = false;
                    target = new RenderTexture(CellSize, CellSize, 24, RenderTextureFormat.ARGB32);
                    if (!target.Create()) throw new InvalidOperationException("Could not allocate the FX preview render target.");
                    pixels = new Texture2D(CellSize, CellSize, TextureFormat.RGB24, false);
                    staging = Create("Inactive FX staging");
                    staging.SetActive(false);
                    battlePlate = Frame(close: false);
                    closePlate = Frame(close: true);
                    if (battlePlate.All(pixel => pixel.r == battlePlate[0].r && pixel.g == battlePlate[0].g && pixel.b == battlePlate[0].b))
                        throw new InvalidOperationException("The preview camera did not render the scale plate.");
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            GameObject Create(string name)
            {
                var go = new GameObject(name);
                SceneManager.MoveGameObjectToScene(go, scene);
                return go;
            }

            GameObject Primitive(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
            {
                var go = GameObject.CreatePrimitive(type);
                SceneManager.MoveGameObjectToScene(go, scene);
                go.name = name;
                go.transform.localPosition = position;
                go.transform.localScale = scale;
                go.GetComponent<Renderer>().sharedMaterial = material;
                if (type != PrimitiveType.Plane) Object.DestroyImmediate(go.GetComponent<Collider>());
                return go;
            }

            internal (Color32[][] pixels, string[] captions, string colours, string size, string texture) Capture(string path)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var instance = Object.Instantiate(asset, staging.transform, false);
                try
                {
                    // Instantiate under an inactive root so demo scripts stay off on activation.
                    foreach (var script in instance.GetComponentsInChildren<MonoBehaviour>(true))
                        if (script && script is not DecalProjector) script.enabled = false;
                    foreach (var animator in instance.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
                    foreach (var animation in instance.GetComponentsInChildren<Animation>(true)) animation.enabled = false;
                    foreach (var audio in instance.GetComponentsInChildren<AudioSource>(true)) audio.enabled = false;
                    instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    instance.transform.localScale = Vector3.one;
                    instance.transform.SetParent(null, false);
                    instance.SetActive(true);
                    var systems = instance.GetComponentsInChildren<ParticleSystem>();
                    var graphs = instance.GetComponentsInChildren<VisualEffect>().Where(v => v.enabled && v.visualEffectAsset).ToArray();
                    var trails = instance.GetComponentsInChildren<TrailRenderer>().Where(t => t.enabled).ToArray();
                    var renderers = instance.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
                    var block = new MaterialPropertyBlock();
                    foreach (var renderer in renderers)
                    {
                        var material = renderer.sharedMaterial;
                        if (!material || !material.HasProperty("_ReceiverTest") || material.GetFloat("_ReceiverTest") != 4) continue;
                        renderer.GetPropertyBlock(block);
                        block.SetVector("_ContactPlane", new Vector4(0, 1, 0, -GroundHeight));
                        renderer.SetPropertyBlock(block);
                    }
                    var subEmitters = new HashSet<ParticleSystem>();
                    for (int i = 0; i < systems.Length; i++)
                    {
                        var particle = systems[i];
                        var mainModule = particle.main;
                        mainModule.stopAction = ParticleSystemStopAction.None;
                        if (particle.useAutoRandomSeed)
                        {
                            particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                            particle.useAutoRandomSeed = false;
                            particle.randomSeed = (uint)(9749 + i * 7919);
                        }
                        var sub = particle.subEmitters;
                        if (sub.enabled)
                            for (int s = 0; s < sub.subEmittersCount; s++) subEmitters.Add(sub.GetSubEmitterSystem(s));
                    }
                    var roots = systems.Where(p => !subEmitters.Contains(p)).ToArray();
                    if (roots.Length == 0) roots = systems;
                    var particleRenderers = systems.Select(p => p.GetComponent<ParticleSystemRenderer>()).ToArray();
                    for (int i = 0; i < graphs.Length; i++)
                    {
                        graphs[i].resetSeedOnPlay = false;
                        graphs[i].startSeed = (uint)(3571 + i * 7919);
                        graphs[i].pause = true;
                    }
                    foreach (var trail in trails) trail.emitting = false;

                    float maxSize = 0f, mainScore = 0f;
                    Renderer main = null;
                    int maxCount = 0, peak = DefaultPeak;
                    Restart();
                    for (int tick = 1; tick <= Late; tick++)
                    {
                        Advance();
                        int alive = graphs.Sum(v => v.aliveParticleCount);
                        for (int i = 0; i < systems.Length; i++)
                        {
                            var particle = systems[i];
                            var renderer = particleRenderers[i];
                            int count = particle.particleCount;
                            if (!renderer || !renderer.enabled || count == 0) continue;
                            alive += count;
                            if (live.Length < count) live = new ParticleSystem.Particle[Mathf.NextPowerOfTwo(count)];
                            int read = particle.GetParticles(live);
                            float scale = SizeScale(particle);
                            float area = 0f;
                            for (int p = 0; p < read; p++)
                            {
                                Vector3 size3 = live[p].GetCurrentSize3D(particle);
                                float size = Mathf.Max(size3.x, size3.y, size3.z) * scale;
                                maxSize = Mathf.Max(maxSize, size);
                                area += size * size;
                            }
                            if (area > mainScore)
                            {
                                main = renderer;
                                mainScore = area;
                            }
                        }
                        if (alive > maxCount ||
                            alive > 0 && alive == maxCount && Math.Abs(tick - DefaultPeak) < Math.Abs(peak - DefaultPeak))
                        {
                            maxCount = alive;
                            peak = tick;
                        }
                    }

                    var frames = new Color32[FramesPerPrefab][];
                    At(Early);
                    frames[0] = Frame(close: false);
                    At(peak);
                    frames[1] = Frame(close: false);
                    frames[3] = Frame(close: true);
                    At(Late);
                    frames[2] = Frame(close: false);
                    main ??= renderers.FirstOrDefault(r => MainTexture(r));
                    string palette = Palette(frames, battlePlate, closePlate);
                    return (frames, new[] { "Battle  0.10 s", $"Battle peak  {TimeLabel(peak)}", "Battle  0.80 s", $"Close peak  {TimeLabel(peak)}" },
                        palette, maxSize > 0f ? maxSize.ToString("0.###", CultureInfo.InvariantCulture) : "n/a", Resolution(main));

                    void Restart()
                    {
                        foreach (var p in systems) p.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                        foreach (var p in roots) p.Simulate(0, false, true, false);
                        foreach (var graph in graphs) graph.Reinit();
                    }

                    void Advance()
                    {
                        foreach (var p in roots) p.Simulate(Step, false, false, false);
                        foreach (var graph in graphs) graph.Simulate(Step, 1);
                    }

                    void At(int tick)
                    {
                        Restart();
                        for (int i = 0; i < tick; i++) Advance();
                        foreach (var trail in trails) PreviewTrail(trail, tick);
                    }
                }
                finally { Object.DestroyImmediate(instance); }
            }

            static float SizeScale(ParticleSystem particle)
            {
                Vector3 scale = particle.main.scalingMode switch
                {
                    ParticleSystemScalingMode.Hierarchy => particle.transform.lossyScale,
                    ParticleSystemScalingMode.Local => particle.transform.localScale,
                    _ => Vector3.one
                };
                return Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
            }

            static void PreviewTrail(TrailRenderer trail, int tick)
            {
                // A TrailRenderer is empty until it moves. Feed a repeatable 2.4 m swipe in its local plane.
                trail.Clear();
                const int sweepTicks = 24;
                int first = Mathf.Max(0, tick - Mathf.CeilToInt(trail.time * Rate));
                int last = Mathf.Min(tick, sweepTicks);
                for (int i = first; i <= last; i++)
                {
                    float u = (float)i / sweepTicks;
                    trail.AddPosition(trail.transform.TransformPoint(new Vector3((u - .5f) * 2.4f,
                        .95f + .22f * Mathf.Sin(u * Mathf.PI), .7f * Mathf.Sin(u * Mathf.PI))));
                }
            }

            static string TimeLabel(int tick) => FormattableString.Invariant($"{tick * Step:0.00} s");

            Color32[] Frame(bool close)
            {
                var facing = Quaternion.Euler(close ? 29f : rig.highPitch, close ? -36f : 0f, 0f);
                var aim = close ? new Vector3(-.35f, .78f, .15f) : new Vector3(0, 1f, -1.2f);
                camera.transform.SetPositionAndRotation(aim - facing * Vector3.forward * (close ? 4.8f : rig.highDistMin), facing);
                camera.fieldOfView = close ? 44f : rig.highFov;
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request))
                    throw new InvalidOperationException("The active URP renderer does not support a camera render request.");
                var previous = RenderTexture.active;
                try
                {
                    RenderPipeline.SubmitRenderRequest(camera, request);
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, CellSize, CellSize), 0, 0, false);
                    return pixels.GetPixels32();
                }
                finally { RenderTexture.active = previous; }
            }

            public void Dispose()
            {
                if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
                if (target) { target.Release(); Object.DestroyImmediate(target); }
                if (pixels) Object.DestroyImmediate(pixels);
                if (neutral) Object.DestroyImmediate(neutral);
            }
        }

        static Texture MainTexture(Renderer renderer)
        {
            if (!renderer) return null;
            foreach (var material in renderer.sharedMaterials)
            {
                if (!material) continue;
                if (material.mainTexture) return material.mainTexture;
                foreach (string property in material.GetTexturePropertyNames())
                {
                    if (Matches(Words(property), @"noise|distort[a-z]*|normal|bump|detail|ramp|gradient")) continue;
                    var texture = material.GetTexture(property);
                    if (texture) return texture;
                }
            }
            return null;
        }

        static string Resolution(Renderer renderer)
        {
            var texture = MainTexture(renderer);
            return texture ? $"{texture.width}x{texture.height}" : "n/a";
        }

        static string Palette(Color32[][] frames, Color32[] battle, Color32[] close)
        {
            var bins = new (double weight, double r, double g, double b)[15];
            for (int cell = 0; cell < frames.Length; cell++)
            {
                var plate = cell == 3 ? close : battle;
                for (int pixel = 0; pixel < plate.Length; pixel += 2)
                {
                    var c = frames[cell][pixel];
                    var p = plate[pixel];
                    int change = Math.Max(Math.Abs(c.r - p.r), Math.Max(Math.Abs(c.g - p.g), Math.Abs(c.b - p.b)));
                    if (change < 18) continue;
                    Color.RGBToHSV(c, out float hue, out float saturation, out float value);
                    int bin = value < .16f ? 12 : saturation < .15f ? (value > .65f ? 14 : 13) :
                        Mathf.RoundToInt(hue * 12f) % 12;
                    ref var total = ref bins[bin];
                    total.weight += change;
                    total.r += c.r * change;
                    total.g += c.g * change;
                    total.b += c.b * change;
                }
            }
            double max = bins.Max(b => b.weight);
            if (max < 90) return "none";
            return string.Join(", ", bins.OrderByDescending(b => b.weight).Where(b => b.weight >= max * .12)
                .Take(3).Select(b => $"#{(int)(b.r / b.weight):X2}{(int)(b.g / b.weight):X2}{(int)(b.b / b.weight):X2}"));
        }

        sealed class Typography : IDisposable
        {
            internal readonly Drawing.Font title = new("Segoe UI", 25, Drawing.FontStyle.Bold, Drawing.GraphicsUnit.Pixel);
            internal readonly Drawing.Font heading = new("Segoe UI", 23, Drawing.FontStyle.Bold, Drawing.GraphicsUnit.Pixel);
            internal readonly Drawing.Font detail = new("Segoe UI", 17, Drawing.FontStyle.Regular, Drawing.GraphicsUnit.Pixel);
            internal readonly Drawing.SolidBrush ink = new(Drawing.Color.FromArgb(236, 235, 228));
            internal readonly Drawing.SolidBrush muted = new(Drawing.Color.FromArgb(183, 190, 199));
            internal readonly Drawing.SolidBrush bar = new(Drawing.Color.FromArgb(37, 43, 52));
            internal readonly Drawing.StringFormat format = new()
            { FormatFlags = Drawing.StringFormatFlags.NoWrap, Trimming = Drawing.StringTrimming.EllipsisCharacter };

            public void Dispose()
            {
                title.Dispose(); heading.Dispose(); detail.Dispose();
                ink.Dispose(); muted.Dispose(); bar.Dispose(); format.Dispose();
            }
        }

        sealed class Sheet : IDisposable
        {
            const int GroupWidth = CellSize * FramesPerPrefab;
            const int RowHeight = LabelHeight + CellSize + CaptionHeight;
            readonly Typography type;
            readonly Drawing.Bitmap canvas, tile;
            readonly Drawing.Graphics draw;
            readonly int[] scanline = new int[CellSize];

            internal Sheet(Typography type, int columns, int rows, string title)
            {
                this.type = type;
                canvas = new Drawing.Bitmap(GroupWidth * columns, HeaderHeight + RowHeight * rows, Imaging.PixelFormat.Format32bppRgb);
                draw = Drawing.Graphics.FromImage(canvas);
                draw.Clear(Drawing.Color.FromArgb(20, 24, 31));
                draw.TextRenderingHint = Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                draw.InterpolationMode = Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                draw.DrawString(title, type.title, type.ink, 12, 6);
                tile = new Drawing.Bitmap(CellSize, CellSize, Imaging.PixelFormat.Format32bppRgb);
            }

            internal void Label(int row, int column, string title, string path)
            {
                int x = GroupWidth * column, y = HeaderHeight + RowHeight * row;
                draw.FillRectangle(type.bar, x, y, GroupWidth - 2, LabelHeight - 2);
                draw.DrawString(title, type.heading, type.ink, new Drawing.RectangleF(x + 10, y + 4, GroupWidth - 20, 30), type.format);
                draw.DrawString(path, type.detail, type.muted, new Drawing.RectangleF(x + 10, y + 34, GroupWidth - 20, 25), type.format);
            }

            internal void Frame(int row, int column, int frame, Color32[] pixels, string caption)
            {
                var data = tile.LockBits(new Drawing.Rectangle(0, 0, CellSize, CellSize), Imaging.ImageLockMode.WriteOnly, tile.PixelFormat);
                try
                {
                    for (int y = 0; y < CellSize; y++)
                    {
                        int source = (CellSize - y - 1) * CellSize;
                        for (int x = 0; x < CellSize; x++)
                        {
                            Color32 c = pixels[source + x];
                            scanline[x] = c.r << 16 | c.g << 8 | c.b;
                        }
                        Marshal.Copy(scanline, 0, IntPtr.Add(data.Scan0, data.Stride * y), CellSize);
                    }
                }
                finally { tile.UnlockBits(data); }
                int left = GroupWidth * column + frame * CellSize;
                int top = HeaderHeight + RowHeight * row + LabelHeight;
                draw.DrawImageUnscaled(tile, left, top);
                Caption(left, top, caption);
            }

            internal void ProofFrame(int row, int frame, string png, string caption)
            {
                int left = frame * CellSize, top = HeaderHeight + RowHeight * row + LabelHeight;
                using var image = Drawing.Image.FromFile(png);
                int side = Math.Min(image.Width, image.Height);
                if (side < CellSize)
                    throw new InvalidDataException("The sandbox captured below 512x512. Check the graphics device and player log.");
                var destination = new Drawing.Rectangle(left, top, CellSize, CellSize);
                if (side == CellSize && image.Width == image.Height) draw.DrawImageUnscaled(image, left, top);
                else draw.DrawImage(image, destination, (image.Width - side) / 2, (image.Height - side) / 2,
                    side, side, Drawing.GraphicsUnit.Pixel);
                Caption(left, top, caption);
            }

            void Caption(int left, int top, string caption)
                => draw.DrawString(caption, type.detail, type.muted, left + 8, top + CellSize + 2);

            internal void Save(string path, int rows)
            {
                draw.Flush();
                int height = HeaderHeight + RowHeight * rows;
                using var used = height == canvas.Height ? null :
                    canvas.Clone(new Drawing.Rectangle(0, 0, canvas.Width, height), canvas.PixelFormat);
                (used ?? canvas).Save(path, Imaging.ImageFormat.Png);
            }

            public void Dispose()
            {
                draw.Dispose(); tile.Dispose(); canvas.Dispose();
            }
        }

        [MenuItem("Gravemarch/FX/Measure Native Knight Effects")]
        public static void MeasureCurrentNative()
        {
            string project = Directory.GetParent(Application.dataPath).FullName;
            string output = Path.Combine(OutputFolder(project), "knight_approved");
            Directory.CreateDirectory(output);
            Gravemarch.FXEditor.GMKnightFxBuild.MeasureNative(output);
        }

        [MenuItem("Gravemarch/FX/Render Current Knight Skills")]
        public static void RenderCurrentOnly()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException(Prefix + "Run in Edit mode with a graphics device.");
            string project = Directory.GetParent(Application.dataPath).FullName;
            string rejected = OutputFolder(project);
            string output = Path.Combine(rejected, "knight_approved");
            Directory.CreateDirectory(output);
            Gravemarch.FXEditor.GMKnightFxBuild.MeasureNative(output);
            using var type = new Typography();
            var issues = new List<string>();
            int count = RenderCurrent(project, output, type, issues, rejected);
            WriteIssues(output, issues);
            if (count != KnightSkills.Length)
                throw new InvalidOperationException(Prefix + $"Rendered {count}/{KnightSkills.Length} current sheets. See skipped.tsv.");
            Debug.Log(Prefix + "Current skill sheets and audit written to " + output);
        }

        static int RenderCurrent(string project, string output, Typography type, List<string> issues, string rejected = null)
        {
            string build = Path.Combine(project, "Builds", "Sandbox");
            string data = Path.Combine(build, "Gravemarch_Data");
            string assembly = Path.Combine(data, "Managed", "Assembly-CSharp.dll");
            string packed = Path.Combine(data, "globalgamemanagers");
            string player = Path.Combine(build, "Gravemarch.exe");
            if (!File.Exists(player) || !File.Exists(assembly) || !File.Exists(packed))
                throw new FileNotFoundException("The Knight Sandbox player is missing. Run GMSandboxBuild.Player to prepare the greatsword proof.");

            string core = "Assets/Gravemarch/Core/";
            var scenes = new[] { core + "Scenes/Boot.unity", ColdHarrow };
            DateTime builtAt = File.GetLastWriteTimeUtc(assembly);
            DateTime packedAt = File.GetLastWriteTimeUtc(packed);
            var newer = AssetDatabase.GetDependencies(scenes, true)
                .Concat(AssetDatabase.GetAllAssetPaths().Where(path =>
                    (path.StartsWith(core, StringComparison.Ordinal) ||
                    path.StartsWith("Assets/Gravemarch/FX/", StringComparison.Ordinal)) &&
                    path.EndsWith(".cs", StringComparison.Ordinal) && !path.Contains("/Editor/")))
                .Distinct().FirstOrDefault(path =>
                {
                    string full = Path.Combine(project, path);
                    return File.Exists(full) &&
                        File.GetLastWriteTimeUtc(full) > (path.EndsWith(".cs", StringComparison.Ordinal) ? builtAt : packedAt);
                });
            if (newer != null)
                throw new InvalidDataException("The Knight Sandbox build predates " + newer +
                    ". Rebuild it with GMSandboxBuild.Player before generating the current sheets.");

            // Reuse the existing greatsword proof player and its real gameplay timing/spawn code.
            // Hard links stage the binaries without copying them or touching the player's own saves.
            using var gate = new Mutex(false, @"Global\Gravemarch_OneGame");
            bool held;
            try { held = gate.WaitOne(TimeSpan.FromSeconds(10)); }
            catch (AbandonedMutexException) { held = true; }
            if (!held) throw new InvalidOperationException("The machine's game capture lock is in use.");

            var temp = new DirectoryInfo(Path.Combine(project, "Temp"));
            string stage = Path.GetFullPath(Path.Combine(temp.FullName, "fx-preview-" + Guid.NewGuid().ToString("N")));
            try
            {
                var running = Process.GetProcessesByName("Gravemarch");
                bool busy = running.Length != 0;
                foreach (var process in running) process.Dispose();
                if (busy) throw new InvalidOperationException("Another Gravemarch player is running.");
                if (!stage.StartsWith(temp.FullName + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
                    (temp.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("The sandbox staging path must be inside the project's real Temp directory.");
                Directory.CreateDirectory(stage);
                StagePlayer(build, stage);
                string log = Path.Combine(stage, "player.log");
                Directory.CreateDirectory(Path.Combine(stage, "save"));
                string args = "-batchmode -sandboxfxtest -screen-fullscreen 0 -screen-width 512 -screen-height 512 " +
                    $"-logFile \"{log}\"";
                using var proof = Process.Start(new ProcessStartInfo(Path.Combine(stage, "Gravemarch.exe"), args)
                { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = stage });
                if (!proof.WaitForExit(10 * 60 * 1000))
                {
                    proof.Kill();
                    proof.WaitForExit();
                    throw new TimeoutException("The Knight Sandbox capture exceeded ten minutes.");
                }
                if (File.Exists(log)) File.Copy(log, Path.Combine(output, "current_player.log"), overwrite: true);
                if (proof.ExitCode != 0)
                    Warn(issues, "current proof", "Knight sandbox", $"Player exited {proof.ExitCode}. See current_player.log.");
                string saves = Path.Combine(stage, "save");
                string timings = Path.Combine(saves, "fxtest_times.txt");
                if (!File.Exists(timings)) throw new InvalidDataException("The sandbox did not record cast timings.");
                File.Copy(timings, Path.Combine(output, "current_casts.tsv"), overwrite: true);
                foreach (string evidence in new[] { "fxtest_unique.txt", "fxtest_scale_brightness.tsv", "fxtest_visibility.txt", "fxtest_marks.txt" })
                {
                    string path = Path.Combine(saves, evidence);
                    if (File.Exists(path)) File.Copy(path, Path.Combine(output, evidence), overwrite: true);
                }
                return ComposeCurrent(saves, output, type, issues, rejected);
            }
            finally
            {
                try
                {
                    if (Directory.Exists(stage)) DeleteStage(new DirectoryInfo(stage));
                }
                finally { gate.ReleaseMutex(); }
            }
        }

        [DllImport("kernel32.dll", EntryPoint = "CreateHardLinkW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool CreateHardLink(string newName, string existingName, IntPtr reserved);

        static void StagePlayer(string source, string destination)
        {
            foreach (string file in Directory.EnumerateFiles(source).Where(file =>
                Path.GetExtension(file) is ".dll" or ".exe"))
                LinkFile(file, destination);
            foreach (string folder in new[] { "D3D12", "Gravemarch_Data", "MonoBleedingEdge" })
            {
                string child = Path.Combine(source, folder);
                if (Directory.Exists(child)) LinkTree(child, Path.Combine(destination, folder));
            }

            static void LinkTree(string sourceDir, string destinationDir)
            {
                if ((File.GetAttributes(sourceDir) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Linked build directory: " + sourceDir);
                Directory.CreateDirectory(destinationDir);
                foreach (string file in Directory.EnumerateFiles(sourceDir)) LinkFile(file, destinationDir);
                foreach (string child in Directory.EnumerateDirectories(sourceDir))
                    LinkTree(child, Path.Combine(destinationDir, Path.GetFileName(child)));
            }

            static void LinkFile(string file, string destinationDir)
            {
                if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Linked build file: " + file);
                if (!CreateHardLink(Path.Combine(destinationDir, Path.GetFileName(file)), file, IntPtr.Zero))
                    throw new IOException($"Could not stage {file} (Win32 error {Marshal.GetLastWin32Error()}).");
            }
        }

        static void DeleteStage(DirectoryInfo folder)
        {
            if ((folder.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Refusing to traverse a reparse point during staging cleanup: " + folder.FullName);
            foreach (var item in folder.GetFileSystemInfos())
            {
                if (item is DirectoryInfo child && (item.Attributes & FileAttributes.ReparsePoint) == 0) DeleteStage(child);
                else item.Delete();
            }
            folder.Delete();
        }

        static int ComposeCurrent(string saves, string output, Typography type, List<string> issues, string rejected)
        {
            string frames = Path.Combine(saves, "fxtest");
            int[] offsets = { 0, 50, 150, 300 };
            var events = File.ReadLines(Path.Combine(saves, "fxtest_times.txt")).Skip(1)
                .Select(line => line.Split('\t'))
                .Where(row => row.Length >= 9 && row[0] == "greatsword")
                .GroupBy(row => (skill: row[1], setup: row[2], variant: row[3])).ToArray();
            var coverage = File.ReadLines(Path.Combine(saves, "fxtest_visibility.txt"))
                .Select(line => line.Split('\t'))
                .Where(row => row.Length >= 4 && row[0].StartsWith("greatsword_", StringComparison.Ordinal) &&
                    double.TryParse(row[2], NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                .ToLookup(row => row[0], StringComparer.Ordinal);
            var peaks = new List<(string skill, string png)>();
            int count = 0;
            foreach (string skill in KnightSkills)
            {
                try
                {
                    var cases = events.Where(group => group.Key.skill == skill && group.Any(row => row[4] == "gameplay_contact"))
                        .SelectMany(group =>
                        {
                            int contacts = group.Count(row => row[4] == "contact");
                            return Enumerable.Range(1, contacts).Select(contact => (group.Key.setup, group.Key.variant, contact, contacts));
                        })
                        .OrderBy(take => take.variant).ThenBy(take => take.setup).ThenBy(take => take.contact).ToArray();
                    if (cases.Length == 0) throw new InvalidDataException("No completed greatsword casts found.");
                    using var sheet = new Sheet(type, 1, cases.Length, "Current Knight FX   /   " + skill + "   /   Greatsword");
                    string peakStem = null;
                    for (int row = 0; row < cases.Length; row++)
                    {
                        var take = cases[row];
                        string stem = (take.setup == "crowd" ? "crowd_" : "") + "greatsword_" + skill +
                            (take.variant.Length == 0 ? "" : "_" + take.variant) +
                            (take.contacts > 1 ? "_cut" + take.contact : "");
                        string label = take.variant.Length == 0 ? "Base skill" : take.variant;
                        if (take.contacts > 1) label += $"   /   Contact {take.contact}";
                        sheet.Label(row, 0, label, (take.setup == "crowd" ? "Crowd of 15" : "Single target") + "   /   High battle camera");
                        for (int frame = 0; frame < offsets.Length; frame++)
                        {
                            int ms = offsets[frame];
                            string png = Path.Combine(frames, FormattableString.Invariant($"{stem}_contact_plus_{ms:D3}_on.png"));
                            sheet.ProofFrame(row, frame, png, $"Contact +{ms} ms");
                        }
                        if (take.setup == "base" && (take.variant.Length == 0 || take.variant == "crack")) peakStem = stem;
                    }
                    string current = Path.Combine(output, "current_" + skill + ".png");
                    sheet.Save(current, cases.Length);
                    if (rejected != null)
                    {
                        string prior = Path.Combine(rejected, Path.GetFileName(current));
                        if (File.Exists(prior)) CompareSheet(prior, current, Path.Combine(output, "compare_" + skill + ".png"), type);
                    }
                    if (peakStem != null)
                    {
                        var peak = coverage[peakStem].OrderByDescending(row => double.Parse(row[2], CultureInfo.InvariantCulture)).FirstOrDefault();
                        int ms = peak == null ? 50 : int.Parse(peak[1], CultureInfo.InvariantCulture);
                        peaks.Add((skill, Path.Combine(frames, FormattableString.Invariant($"{peakStem}_contact_plus_{ms:D3}_on.png"))));
                    }
                    count++;
                }
                catch (Exception error) { Warn(issues, "current", skill, error.Message); }
            }
            if (peaks.Count == KnightSkills.Length) GreyscalePeaks(peaks, output, type);
            return count;
        }

        static void CompareSheet(string prior, string current, string output, Typography type)
        {
            using var before = Drawing.Image.FromFile(prior);
            using var after = Drawing.Image.FromFile(current);
            using var combined = new Drawing.Bitmap(before.Width + after.Width, HeaderHeight + Math.Max(before.Height, after.Height));
            using var graphics = Drawing.Graphics.FromImage(combined);
            graphics.Clear(Drawing.Color.FromArgb(20, 24, 31));
            graphics.DrawString("Rejected", type.title, type.ink, 12, 6);
            graphics.DrawString("Current", type.title, type.ink, before.Width + 12, 6);
            graphics.DrawImageUnscaled(before, 0, HeaderHeight);
            graphics.DrawImageUnscaled(after, before.Width, HeaderHeight);
            combined.Save(output, Imaging.ImageFormat.Png);
        }

        static void GreyscalePeaks(List<(string skill, string png)> peaks, string output, Typography type)
        {
            using var image = new Drawing.Bitmap(CellSize * 3, (CellSize + CaptionHeight) * 3 + HeaderHeight);
            using var graphics = Drawing.Graphics.FromImage(image);
            using var attributes = new Imaging.ImageAttributes();
            attributes.SetColorMatrix(new Imaging.ColorMatrix(new[]
            {
                new[] { .213f, .213f, .213f, 0f, 0f }, new[] { .715f, .715f, .715f, 0f, 0f },
                new[] { .072f, .072f, .072f, 0f, 0f }, new[] { 0f, 0f, 0f, 1f, 0f },
                new[] { 0f, 0f, 0f, 0f, 1f }
            }));
            graphics.Clear(Drawing.Color.FromArgb(20, 24, 31));
            graphics.DrawString("Knight skill peaks in greyscale", type.title, type.ink, 12, 6);
            for (int i = 0; i < peaks.Count; i++)
            {
                var (skill, path) = peaks[i];
                int x = i % 3 * CellSize, y = HeaderHeight + i / 3 * (CellSize + CaptionHeight);
                using var shot = Drawing.Image.FromFile(path);
                int side = Math.Min(shot.Width, shot.Height);
                graphics.DrawImage(shot, new Drawing.Rectangle(x, y, CellSize, CellSize), (shot.Width - side) / 2,
                    (shot.Height - side) / 2, side, side, Drawing.GraphicsUnit.Pixel, attributes);
                graphics.DrawString(skill, type.detail, type.ink, x + 8, y + CellSize + 2);
            }
            image.Save(Path.Combine(output, "current_peaks_greyscale.png"), Imaging.ImageFormat.Png);
        }

    }
}
