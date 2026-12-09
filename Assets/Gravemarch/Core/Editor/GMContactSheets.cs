using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Gravemarch.Core;
using Unity.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.VFX;
using Drawing = System.Drawing;
using Object = UnityEngine.Object;

namespace Gravemarch.CoreEditor
{
    public static class GMContactSheets
    {
        const string ArenaDir = "Assets/Gravemarch/World/Scenes";
        const string DefaultArena = ArenaDir + "/Battle_ColdHarrow.unity";
        const string Scenery = "Assets/Gravemarch/World/Generated/R35Scenery/";
        const string Idle = "Assets/Synty/AnimationSwordCombat/Animations/Sidekick/Idle/Base/A_MOD_SWD_Idle_Base_Neut.fbx";
        const string Models = "Assets/Gravemarch/Core/Generated/Prefabs/";
        const int Width = 1920, Height = 1080;
        static readonly float[] SampleTimes = { .15f, .4f, .9f };
        static readonly string[] SampleViews = { "battle_015", "battle_040", "battle_090" };

        sealed class Entry
        {
            public readonly string Id, Label, AssetPath, Kind, AttachTo, Notes;

            public Entry(JsonElement json)
            {
                Id = FilePart(json.GetProperty("id").GetString());
                Label = json.GetProperty("label").GetString() ?? Id;
                AssetPath = json.GetProperty("assetPath").GetString()?.Replace('\\', '/');
                Kind = json.GetProperty("kind").GetString()?.ToLowerInvariant();
                AttachTo = Optional(json, "attachTo", "none").ToLowerInvariant();
                Notes = Optional(json, "notes", "");
                if (AssetPath == null || !AssetPath.StartsWith("Assets/", StringComparison.Ordinal) ||
                    AssetPath.Split('/').Any(part => part is "." or ".."))
                    throw new InvalidDataException("Expected a project asset path under Assets/.");
                if (AttachTo is not ("none" or "hand" or "ground" or "body" or "sky"))
                    throw new InvalidDataException($"Unknown attachment '{AttachTo}'.");
            }

            static string Optional(JsonElement json, string name, string fallback) =>
                json.TryGetProperty(name, out var value) ? value.GetString() ?? fallback : fallback;
        }

        // RunUnity.ps1 has a fixed argument list. The wrapper supplies process-local fallbacks.
        static string Option(string name, string variable, string fallback)
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            if (index < 0) return Environment.GetEnvironmentVariable(variable) ?? fallback;
            if (index + 1 == args.Length || args[index + 1].StartsWith("-", StringComparison.Ordinal))
                throw new ArgumentException($"Expected a path after {name}.");
            return args[index + 1];
        }

        static string FilePart(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                value.EndsWith(".") || value.EndsWith(" ") ||
                Regex.IsMatch(value, @"^(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³])([.]|$)", RegexOptions.IgnoreCase))
                throw new InvalidDataException($"Invalid output name '{value}'.");
            return value;
        }

        public static void Run()
        {
            var timer = Stopwatch.StartNew();
            var project = Path.GetDirectoryName(Application.dataPath);
            var input = Path.GetFullPath(Path.Combine(project, Option("-sheets", "GM_CONTACT_SHEETS_INPUT", "docs/briefs/march_sheets.json")));
            var output = Path.GetFullPath(Path.Combine(project, Option("-out", "GM_CONTACT_SHEETS_OUTPUT", $"Logs/sheets/{DateTime.Now:yyyyMMdd_HHmmss}")));
            var missing = new List<string>();
            var report = new List<string> { $"Input: {input}" };
            int rendered = 0, tileCount = 0;
            Directory.CreateDirectory(output);
            try
            {
                using var brief = JsonDocument.Parse(File.ReadAllText(input));
                var groups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var group in brief.RootElement.EnumerateObject())
                {
                    var tiles = new List<(string path, string label, string id, string view)>();
                    int count = 0;
                    try
                    {
                        string name = FilePart(group.Name);
                        if (!groups.Add(name)) throw new InvalidDataException("Duplicate group name.");
                        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        string folder = Path.Combine(output, name);
                        Directory.CreateDirectory(folder);
                        int index = 0;
                        foreach (var json in group.Value.EnumerateArray())
                        {
                            index++;
                            Entry entry = null;
                            try
                            {
                                entry = new Entry(json);
                                if (!ids.Add(entry.Id)) throw new InvalidDataException("Duplicate entry id.");
                                var views = Render(name, entry);
                                foreach (var (view, png) in views)
                                    File.WriteAllBytes(Path.Combine(folder, $"{entry.Id}_{view}.png"), png);
                                foreach (var (view, _) in views)
                                    tiles.Add((Path.Combine(folder, $"{entry.Id}_{view}.png"), entry.Label, entry.Id, view));
                                count++;
                                rendered++;
                            }
                            catch (Exception error)
                            {
                                missing.Add($"{name}/{entry?.Id ?? $"entry {index}"}\t{entry?.AssetPath}\t{error.Message}");
                            }
                        }
                        WriteSheet(Path.Combine(output, name + "_sheet.png"), tiles);
                    }
                    catch (Exception error)
                    {
                        missing.Add($"{group.Name}\t{error.Message}");
                    }
                    tileCount += tiles.Count;
                    report.Add($"{group.Name}: {count} rendered, {tiles.Count} tiles");
                }
            }
            catch (Exception error)
            {
                missing.Add($"{input}\t{error.Message}");
                throw;
            }
            finally
            {
                report.Add($"Entries rendered: {rendered}\nTiles: {tileCount}\nMissing or failed: {missing.Count}\nElapsed: {timer.Elapsed.TotalSeconds:F2} s");
                File.WriteAllLines(Path.Combine(output, "missing.txt"), missing);
                File.WriteAllLines(Path.Combine(output, "report.txt"), report);
                UnityEngine.Debug.Log($"[GMContactSheets] {rendered} entries, {missing.Count} issues -> {output}");
            }
        }

        static List<(string view, byte[] png)> Render(string group, Entry entry)
        {
            if (entry.Kind is not ("prefab" or "mesh" or "sprite" or "material" or "sky"))
                throw new InvalidDataException($"Unknown asset kind '{entry.Kind}'.");
            if (entry.AttachTo == "sky" || entry.Kind is "material" or "sky")
                return RenderSky(entry);
            if (entry.Kind == "sprite") return RenderIcon(entry);

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(entry.AssetPath);
            if (entry.Kind == "prefab" && !model)
                throw new InvalidDataException("Prefab asset missing.");
            using var stage = new Stage();
            stage.AddBattlePlate();
            var subject = model ? stage.CloneInactive(model) : stage.MakeMesh(Load<Mesh>(entry.AssetPath));
            bool timed = subject.GetComponentsInChildren<ParticleSystem>(true).Length != 0 ||
                subject.GetComponentsInChildren<VisualEffect>(true).Length != 0;
            bool weapon = entry.AttachTo == "hand" && (!timed || group.Equals("enemy_weapons", StringComparison.OrdinalIgnoreCase));
            return weapon ? RenderWeapon(stage, subject, entry.AssetPath) :
                RenderEffect(stage, subject, entry.AttachTo, timed, group.Equals("captain_fire", StringComparison.OrdinalIgnoreCase));
        }

        static List<(string, byte[])> RenderEffect(Stage stage, GameObject effect, string attach, bool timed, bool captainFire)
        {
            bool fireOnBlade = captainFire && attach == "hand";
            var figure = stage.Figure(fireOnBlade ? "GM_EmberCaptain" : "GM_BoneCaptain", 155f, out var anim);
            var hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
            var chest = anim.GetBoneTransform(HumanBodyBones.UpperChest) ?? anim.GetBoneTransform(HumanBodyBones.Chest);
            var mount = attach switch { "hand" => hand, "body" => chest, "ground" => figure.transform, _ => null };
            if (attach != "none" && !mount) throw new InvalidDataException($"Reference figure has no {attach} bone.");
            Vector3 point = attach switch
            {
                "hand" => hand.position,
                "body" => chest.position + figure.transform.forward * .15f,
                "ground" => new Vector3(figure.transform.position.x, 0, figure.transform.position.z),
                _ => new Vector3(.9f, 0, 0)
            };
            if (fireOnBlade)
            {
                var blade = WeaponMount(figure, hand);
                if (!blade) throw new InvalidDataException("Ember Captain's weapon mount is missing.");
                point = GeometryBounds(blade.gameObject, false).center;
            }
            // Use the bone for attachment, while keeping the effect at its authored world scale.
            Vector3 scale = effect.transform.lossyScale;
            Quaternion rotation = effect.transform.rotation;
            effect.transform.SetParent(mount, true);
            effect.transform.SetPositionAndRotation(point, rotation);
            effect.SetActive(true);

            var renderers = effect.GetComponentsInChildren<Renderer>();
            var particles = new EffectSamples(effect);
            if (renderers.Length == 0 && !timed && !effect.GetComponentInChildren<DecalProjector>())
                throw new InvalidDataException("Asset has no effect renderer.");
            var views = new List<(string, byte[])>();
            stage.BattlePose(Vector3.zero, 0);
            if (timed)
            {
                int peak = -1;
                float closeTime = SampleTimes[1];
                for (int i = 0; i < SampleTimes.Length; i++)
                {
                    particles.At(SampleTimes[i]);
                    int alive = particles.Alive;
                    if (alive > peak || alive == peak && i == 1) { peak = alive; closeTime = SampleTimes[i]; }
                    views.Add((SampleViews[i], stage.Frame()));
                }
                particles.At(closeTime);
            }
            else views.Add(("battle", stage.Frame()));

            var focus = new Bounds(point, Vector3.one * Mathf.Max(.65f, scale.magnitude * .35f));
            foreach (var renderer in renderers)
                if (renderer.enabled && renderer.bounds.size.sqrMagnitude < 144f) focus.Encapsulate(renderer.bounds);
            if (fireOnBlade) focus.Encapsulate(hand.position);
            stage.Fit(focus, 22f, fireOnBlade ? 35f : 325f);
            views.Add((timed ? FormattableString.Invariant($"close_{particles.Time * 100:000}") : "close", stage.Frame()));
            return views;
        }

        sealed class EffectSamples
        {
            readonly ParticleSystem[] all, roots;
            readonly VisualEffect[] graphs;
            public float Time { get; private set; }
            public int Alive => all.Sum(p => p.particleCount) + graphs.Sum(g => g.aliveParticleCount);

            public EffectSamples(GameObject effect)
            {
                all = effect.GetComponentsInChildren<ParticleSystem>();
                graphs = effect.GetComponentsInChildren<VisualEffect>().Where(g => g.enabled && g.visualEffectAsset).ToArray();
                var subEmitters = new HashSet<ParticleSystem>();
                for (int i = 0; i < all.Length; i++)
                {
                    var particle = all[i];
                    var main = particle.main;
                    main.stopAction = ParticleSystemStopAction.None;
                    particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                    if (particle.useAutoRandomSeed)
                    {
                        particle.useAutoRandomSeed = false;
                        particle.randomSeed = (uint)(9749 + 7919 * i);
                    }
                    var sub = particle.subEmitters;
                    if (sub.enabled)
                        for (int j = 0; j < sub.subEmittersCount; j++) subEmitters.Add(sub.GetSubEmitterSystem(j));
                }
                roots = all.Where(p => !subEmitters.Contains(p)).ToArray();
                for (int i = 0; i < graphs.Length; i++)
                {
                    graphs[i].resetSeedOnPlay = false;
                    graphs[i].startSeed = (uint)(3571 + 7919 * i);
                    graphs[i].pause = true;
                }
            }

            public void At(float time)
            {
                foreach (var particle in all) particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                foreach (var particle in roots) particle.Simulate(0, false, true, false);
                foreach (var graph in graphs) graph.Reinit();
                const int ticksPerSecond = 60;
                for (int i = 0; i < Mathf.RoundToInt(time * ticksPerSecond); i++)
                {
                    foreach (var particle in roots) particle.Simulate(1f / ticksPerSecond, false, false, false);
                    foreach (var graph in graphs) graph.Simulate(1f / ticksPerSecond, 1);
                }
                Time = time;
            }
        }

        static Transform WeaponMount(GameObject figure, Transform hand) =>
            figure.GetComponentsInChildren<Transform>(true).FirstOrDefault(t =>
                t.IsChildOf(hand) && (t.name is "GM_Weapon" or "R35_HandheldSocket" ||
                    t.name.Equals("WeaponSocket", StringComparison.OrdinalIgnoreCase)));

        static List<(string, byte[])> RenderWeapon(Stage stage, GameObject weapon, string path)
        {
            var figure = stage.Figure("GM_BoneCaptain", 0, out var anim);
            var hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
            if (!hand) throw new InvalidDataException("Reference enemy has no right hand.");
            var socket = WeaponMount(figure, hand);
            if (socket)
                foreach (var renderer in socket.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;

            // Reuse the game's weapon-specific grip geometry against a readable point cloud.
            // The owned mesh stays on the visible instance, with its source materials.
            var vertices = new List<Vector3>();
            foreach (var filter in weapon.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.sharedMesh) continue;
                using var data = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
                using var positions = new NativeArray<Vector3>(data[0].vertexCount, Allocator.Temp);
                data[0].GetVertices(positions);
                var local = Matrix4x4.Scale(weapon.transform.localScale) * weapon.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                foreach (var position in positions) vertices.Add(local.MultiplyPoint3x4(position));
            }
            if (vertices.Count == 0) throw new InvalidDataException("No weapon mesh geometry.");
            var probe = stage.Create("Grip geometry");
            using var mesh = new TemporaryMesh();
            try
            {
                mesh.Value.SetVertices(vertices);
                probe.AddComponent<MeshFilter>().sharedMesh = mesh.Value;
                string name = Path.GetFileNameWithoutExtension(path);
                Vector3 grip;
                Quaternion rotation;
                if (name.IndexOf("sword", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    mesh.Value.bounds.size.y >= Mathf.Max(mesh.Value.bounds.size.x, mesh.Value.bounds.size.z))
                    GMCoreBuild.SeatEnemySword(anim, probe, out grip, out rotation, out _);
                else
                {
                    float fraction = Regex.IsMatch(name, "staff|halberd|polearm|scythe", RegexOptions.IgnoreCase) ? .42f : .22f;
                    GMCoreBuild.SeatHaftedLong(anim, probe, fraction, out grip, out rotation, out _);
                }

                // Use the existing socket transform as the mount, preserving its original
                // children on the clone and using the selected asset's measured grip.
                Vector3 scale = weapon.transform.localScale;
                weapon.transform.SetParent(socket ? socket : hand, false);
                weapon.transform.SetPositionAndRotation(hand.TransformPoint(grip), hand.rotation * rotation);
                float socketScale = socket ? socket.localScale.x : 1f;
                weapon.transform.localScale = scale / Mathf.Max(.001f, socketScale);
                weapon.SetActive(true);
            }
            finally { Object.DestroyImmediate(probe); }

            var bounds = GeometryBounds(weapon, false);
            var full = GeometryBounds(figure, true);
            full.Encapsulate(bounds);
            stage.Fit(full, 13f, 205f);
            var views = new List<(string, byte[])> { ("full", stage.Frame()) };
            GMCoreBuild.EnemyGrip(anim, out var fist, out _);
            var center = hand.TransformPoint(fist);
            var close = new Bounds(center + Vector3.ClampMagnitude(bounds.center - center, .13f), new Vector3(.58f, .53f, .45f));
            stage.Fit(close, 12f, 225f);
            views.Add(("grip", stage.Frame()));
            return views;
        }

        static List<(string, byte[])> RenderIcon(Entry entry)
        {
            var icon = Load<Sprite>(entry.AssetPath);
            var art = Resources.Load<RuneTabArt>("RuneTabArt");
            if (!art || !art.recess || !art.socket) throw new InvalidDataException("RUNES socket art is missing.");
            using var stage = new Stage();
            var camera = stage.Camera;
            var settings = camera.GetUniversalAdditionalCameraData();
            settings.renderPostProcessing = false;
            settings.antialiasing = AntialiasingMode.None;
            camera.orthographic = true;
            camera.orthographicSize = 96;
            camera.transform.position = Vector3.back * 10;
            using var unlit = new TemporaryMaterial(Shader.Find("Sprites/Default"));
            var views = new List<(string, byte[])>();
            foreach (int size in new[] { 128, 48 })
            {
                float plate = size / .76f; // GMRunesScreen.MakeJewel's icon-to-socket ratio.
                var recess = Layer(art.recess, plate, new Color32(42, 44, 49, 255), 0);
                var ring = Layer(art.socket, plate, new Color32(117, 121, 127, 255), 1);
                var jewel = Layer(icon, size, Color.white, 2);
                views.Add(($"icon_{size}", stage.Frame(192, 192)));
                Object.DestroyImmediate(recess);
                Object.DestroyImmediate(ring);
                Object.DestroyImmediate(jewel);
            }
            return views;

            GameObject Layer(Sprite sprite, float size, Color tint, int order)
            {
                var layer = stage.Create(sprite.name).AddComponent<SpriteRenderer>();
                layer.sprite = sprite;
                layer.color = tint;
                layer.sharedMaterial = unlit.Value;
                layer.sortingOrder = order;
                var bounds = sprite.bounds;
                float scale = size / Mathf.Max(bounds.size.x, bounds.size.y);
                layer.transform.localScale = Vector3.one * scale;
                layer.transform.position = -bounds.center * scale;
                return layer.gameObject;
            }
        }

        static string ArenaPath(string notes)
        {
            return AssetDatabase.FindAssets("t:Scene", new[] { ArenaDir })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => Path.GetFileName(path).StartsWith("Battle_", StringComparison.Ordinal))
                .Select(path =>
                {
                    string name = Path.GetFileNameWithoutExtension(path).Substring("Battle_".Length);
                    string words = Regex.Replace(name, "(?<=[a-z])(?=[A-Z])", "[ _-]*");
                    return (path, match: Regex.Match(notes, $@"(?<![A-Za-z0-9]){words}(?![A-Za-z0-9])", RegexOptions.IgnoreCase));
                })
                .Where(arena => arena.match.Success)
                .OrderBy(arena => arena.match.Index)
                .Select(arena => arena.path)
                .FirstOrDefault() ?? DefaultArena;
        }

        static List<(string, byte[])> RenderSky(Entry entry)
        {
            var asset = AssetDatabase.LoadMainAssetAtPath(entry.AssetPath);
            if (asset is not (Material or VolumeProfile)) throw new InvalidDataException("Expected a sky material or VolumeProfile.");
            using var stage = new Stage(ArenaPath(entry.Notes));
            var start = stage.Objects<Transform>().FirstOrDefault(t => t.name == "HeroStart");
            if (!start) throw new InvalidDataException("Arena has no HeroStart marker.");
            stage.BattlePose(start.position, start.eulerAngles.y);
            var sky = stage.Camera.gameObject.AddComponent<Skybox>();
            var material = asset as Material;
            var original = RenderSettings.skybox;
            sky.material = original;
            bool dome = material && !material.shader.name.StartsWith("Skybox/", StringComparison.OrdinalIgnoreCase);
            var receivers = dome ? stage.Objects<MeshRenderer>().Where(r => r.sharedMaterials.Any(m =>
                m && m.shader == material.shader && (r.name.IndexOf("sky", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    m.name.IndexOf("sky", StringComparison.OrdinalIgnoreCase) >= 0))).ToArray() : Array.Empty<MeshRenderer>();
            var alreadyApplied = receivers.Where(r => r.enabled && r.sharedMaterials.Contains(material)).ToArray();
            var sameProfile = stage.Objects<Volume>().Where(v => v.enabled && v.sharedProfile == asset).ToArray();
            foreach (var renderer in alreadyApplied) renderer.enabled = false;
            foreach (var volume in sameProfile) volume.enabled = false;
            stage.Camera.clearFlags = original && original != material ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            var views = new List<(string, byte[])> { ("without", stage.Frame()) };
            if (asset is VolumeProfile profile)
            {
                if (sameProfile.Length == 0) stage.AddVolume(profile, 1000);
                else foreach (var volume in sameProfile) volume.enabled = true;
            }
            else
            {
                using var candidate = new TemporaryMaterial(material);
                foreach (var renderer in alreadyApplied) renderer.enabled = true;
                if (receivers.Length != 0)
                    foreach (var receiver in receivers)
                        receiver.sharedMaterials = receiver.sharedMaterials.Select(m => m && m.shader == material.shader ? candidate.Value : m).ToArray();
                else
                {
                    sky.material = candidate.Value;
                    stage.Camera.clearFlags = CameraClearFlags.Skybox;
                }
                views.Add(("with", stage.Frame()));
                return views;
            }
            views.Add(("with", stage.Frame()));
            return views;
        }

        sealed class Stage : IDisposable
        {
            const int VolumeLayer = 30;
            readonly Scene scene, previous;
            readonly bool additive;
            readonly GameObject staging;
            Material meshMaterial;
            public Camera Camera { get; }

            public Stage(string arenaPath = null)
            {
                previous = SceneManager.GetActiveScene();
                bool arena = arenaPath != null;
                var existing = arena ? SceneManager.GetSceneByPath(arenaPath) : default;
                additive = arena && (!existing.IsValid() || !existing.isLoaded);
                scene = additive ? EditorSceneManager.OpenScene(arenaPath, OpenSceneMode.Additive) :
                    arena ? EditorSceneManager.OpenPreviewScene(arenaPath) : EditorSceneManager.NewPreviewScene();
                try
                {
                    if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                        throw new InvalidOperationException("Contact sheets require a graphics device.");
                    if (arena)
                    {
                        // The active scene supplies its authored ambient, fog and baseline sky.
                        // If already open, render a preview copy and read settings from the open scene.
                        if (additive) EditorSceneManager.SetSceneCullingMask(scene, EditorSceneManager.CalculateAvailableSceneCullingMask());
                        if (!SceneManager.SetActiveScene(additive ? scene : existing))
                            throw new InvalidOperationException("Could not activate the arena's render settings.");
                        foreach (var volume in Objects<Volume>()) volume.gameObject.layer = VolumeLayer;
                    }
                    staging = Create("Inactive staging");
                    staging.SetActive(false);
                    Camera = Create("Contact sheet camera").AddComponent<Camera>();
                    Camera.enabled = false;
                    Camera.scene = scene;
                    Camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
                    Camera.clearFlags = CameraClearFlags.SolidColor;
                    Camera.backgroundColor = new Color32(23, 28, 37, 255);
                    Camera.allowHDR = true;
                    Camera.nearClipPlane = .03f;
                    Camera.farClipPlane = arena ? 450f : 100f;
                    var settings = Camera.GetUniversalAdditionalCameraData();
                    settings.renderPostProcessing = true;
                    settings.volumeLayerMask = 1 << VolumeLayer;
                    settings.requiresColorTexture = true;
                    settings.requiresDepthTexture = true;
                    settings.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                }
                catch { Dispose(); throw; }
            }

            public IEnumerable<T> Objects<T>() where T : Component =>
                scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));

            public GameObject Create(string name)
            {
                var go = new GameObject(name);
                SceneManager.MoveGameObjectToScene(go, scene);
                return go;
            }

            public void AddBattlePlate()
            {
                var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                SceneManager.MoveGameObjectToScene(ground, scene);
                ground.transform.SetPositionAndRotation(Vector3.down * .015f, Quaternion.identity);
                ground.transform.localScale = new Vector3(5, 1, 5);
                var renderer = ground.GetComponent<Renderer>();
                renderer.sharedMaterial = Load<Material>(Scenery + "R35M_FinalGroundColdHarrow_06e3dfc5c2dceb045bc09c749cf254b7.mat");
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                Directional("Cold Harrow key", new Color32(190, 202, 229, 255), .82f, new Vector3(53, -34, 0), LightShadows.Soft);
                Directional("Soft fill", new Color32(211, 214, 220, 255), .32f, new Vector3(38, 150, 0), LightShadows.None);
                AddVolume(Load<VolumeProfile>(Scenery + "R35_ColdHarrow_Post.asset"), 10);
            }

            void Directional(string name, Color color, float intensity, Vector3 angles, LightShadows shadows)
            {
                var light = Create(name).AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = color;
                light.intensity = intensity;
                light.shadows = shadows;
                light.transform.rotation = Quaternion.Euler(angles);
            }

            public void AddVolume(VolumeProfile profile, float priority)
            {
                var holder = Create("Contact sheet volume");
                holder.layer = VolumeLayer;
                var volume = holder.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = priority;
                volume.sharedProfile = profile;
            }

            public GameObject CloneInactive(GameObject asset)
            {
                var copy = Object.Instantiate(asset, staging.transform, false);
                copy.SetActive(false);
                foreach (var script in copy.GetComponentsInChildren<MonoBehaviour>(true))
                    if (script && script is not DecalProjector) script.enabled = false;
                foreach (var animator in copy.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
                foreach (var animation in copy.GetComponentsInChildren<Animation>(true)) animation.enabled = false;
                foreach (var audio in copy.GetComponentsInChildren<AudioSource>(true)) audio.enabled = false;
                foreach (var collider in copy.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                foreach (var skin in copy.GetComponentsInChildren<SkinnedMeshRenderer>(true)) skin.updateWhenOffscreen = true;
                copy.transform.SetParent(null, false);
                return copy;
            }

            public GameObject MakeMesh(Mesh mesh)
            {
                var go = Create(mesh.name);
                go.SetActive(false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                // A standalone Mesh has no authored material assignment.
                meshMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(.52f, .52f, .52f) };
                go.AddComponent<MeshRenderer>().sharedMaterials = Enumerable.Repeat(meshMaterial, mesh.subMeshCount).ToArray();
                return go;
            }

            public GameObject Figure(string name, float yaw, out Animator animator)
            {
                var figure = CloneInactive(Load<GameObject>(Models + name + ".prefab"));
                figure.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, yaw, 0));
                figure.SetActive(true);
                animator = figure.GetComponentInChildren<Animator>();
                if (!animator || !animator.isHuman) throw new InvalidDataException("Reference figure has no humanoid rig.");
                animator.runtimeAnimatorController = null;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.enabled = true;
                var clip = GMCoreBuild.FbxClip(Idle);
                if (!clip) throw new InvalidDataException("Reference idle clip is missing.");
                var graph = PlayableGraph.Create("Contact sheet pose");
                try
                {
                    graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    var output = AnimationPlayableOutput.Create(graph, "Reference", animator);
                    var playable = AnimationClipPlayable.Create(graph, clip);
                    output.SetSourcePlayable(playable);
                    playable.SetTime(clip.length * .3f);
                    graph.Evaluate(0);
                }
                finally { graph.Destroy(); }

                var body = GeometryBounds(figure, true, skinsOnly: true);
                if (body.size.y < .01f) throw new InvalidDataException("Reference figure has no measurable height.");
                float scale = 1.8f / body.size.y;
                figure.transform.localScale *= scale;
                figure.transform.position = Vector3.down * (body.min.y * scale);
                return figure;
            }

            // CameraRig.RigPose at Camera C's close end, default pitch and zero crowd.
            public void BattlePose(Vector3 feet, float yaw)
            {
                var heading = Quaternion.Euler(0, yaw, 0);
                var focus = feet + Vector3.up * 1.55f + heading * Vector3.right * .35f;
                Pose(focus, 14f, yaw, 5.2f, 60f);
            }

            public void Fit(Bounds bounds, float pitch, float yaw)
            {
                const float fov = 40f;
                float vertical = Mathf.Tan(fov * .5f * Mathf.Deg2Rad);
                float distance = Mathf.Max(bounds.extents.y / vertical, bounds.extents.magnitude / (vertical * Width / Height));
                Pose(bounds.center, pitch, yaw, distance * 1.15f + bounds.extents.magnitude, fov);
            }

            void Pose(Vector3 focus, float pitch, float yaw, float distance, float fov)
            {
                var rotation = Quaternion.Euler(pitch, yaw, 0);
                Camera.transform.SetPositionAndRotation(focus + rotation * Vector3.back * distance, rotation);
                Camera.fieldOfView = fov;
            }

            public byte[] Frame(int width = Width, int height = Height)
            {
                var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
                var previousTarget = RenderTexture.active;
                Texture2D pixels = null;
                try
                {
                    if (!target.IsCreated()) target.Create();
                    if (!target.IsCreated()) throw new InvalidOperationException("Could not allocate the render target.");
                    Camera.aspect = (float)width / height;
                    var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                    if (!RenderPipeline.SupportsRenderRequest(Camera, request))
                        throw new InvalidOperationException("The active URP renderer does not support a camera render request.");
                    RenderPipeline.SubmitRenderRequest(Camera, request);
                    RenderTexture.active = target;
                    pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
                    pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                    var png = pixels.EncodeToPNG();
                    if (png == null || png.Length == 0) throw new InvalidOperationException("PNG encoding failed.");
                    return png;
                }
                finally
                {
                    RenderTexture.active = previousTarget;
                    RenderTexture.ReleaseTemporary(target);
                    if (pixels) Object.DestroyImmediate(pixels);
                }
            }

            public void Dispose()
            {
                if (meshMaterial) Object.DestroyImmediate(meshMaterial);
                if (!scene.IsValid()) return;
                if (previous.IsValid() && previous.isLoaded && previous != SceneManager.GetActiveScene())
                    SceneManager.SetActiveScene(previous);
                if (additive) EditorSceneManager.CloseScene(scene, true);
                else EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new FileNotFoundException($"No {typeof(T).Name} at '{path}'.");
            return asset;
        }

        static Bounds GeometryBounds(GameObject subject, bool bake, bool skinsOnly = false)
        {
            var bounds = new Bounds();
            bool any = false;
            using var posed = new TemporaryMesh();
            foreach (var renderer in subject.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || renderer is ParticleSystemRenderer or TrailRenderer or LineRenderer) continue;
                if (bake && renderer is SkinnedMeshRenderer skin && skin.sharedMesh)
                {
                    skin.BakeMesh(posed.Value);
                    foreach (var p in posed.Value.vertices) Add(skin.transform.TransformPoint(p));
                }
                else if (!skinsOnly)
                {
                    Add(renderer.bounds.min);
                    Add(renderer.bounds.max);
                }
            }
            if (!any) throw new InvalidDataException($"No visible mesh geometry on '{subject.name}'.");
            return bounds;

            void Add(Vector3 position)
            {
                if (!any) { bounds = new Bounds(position, Vector3.zero); any = true; }
                else bounds.Encapsulate(position);
            }
        }

        sealed class TemporaryMesh : IDisposable
        {
            public Mesh Value { get; } = new Mesh();
            public void Dispose() => Object.DestroyImmediate(Value);
        }

        sealed class TemporaryMaterial : IDisposable
        {
            public Material Value { get; }
            public TemporaryMaterial(Material source) => Value = new Material(source);
            public TemporaryMaterial(Shader shader) => Value = new Material(shader);
            public void Dispose() => Object.DestroyImmediate(Value);
        }

        static void WriteSheet(string path, List<(string path, string label, string id, string view)> tiles)
        {
            const int width = 480, height = 270, bandHeight = 48;
            int columns = Math.Min(4, Math.Max(1, tiles.Count));
            int rows = Math.Max(1, (tiles.Count + columns - 1) / columns);
            using var bitmap = new Drawing.Bitmap(columns * width, rows * (height + bandHeight));
            using var draw = Drawing.Graphics.FromImage(bitmap);
            using var band = new Drawing.SolidBrush(Drawing.Color.FromArgb(32, 35, 40));
            using var label = new Drawing.Font("Segoe UI", 17, Drawing.GraphicsUnit.Pixel);
            using var detail = new Drawing.Font("Segoe UI", 14, Drawing.GraphicsUnit.Pixel);
            using var format = new Drawing.StringFormat { FormatFlags = Drawing.StringFormatFlags.NoWrap, Trimming = Drawing.StringTrimming.EllipsisCharacter };
            draw.Clear(Drawing.Color.FromArgb(23, 28, 37));
            draw.TextRenderingHint = Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            draw.InterpolationMode = Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            for (int i = 0; i < tiles.Count; i++)
            {
                var tile = tiles[i];
                int x = i % columns * width, y = i / columns * (height + bandHeight);
                using var image = Drawing.Image.FromFile(tile.path);
                if (tile.view.StartsWith("icon_", StringComparison.Ordinal))
                    draw.DrawImageUnscaled(image, x + (width - image.Width) / 2, y + (height - image.Height) / 2);
                else draw.DrawImage(image, x, y, width, height);
                draw.FillRectangle(band, x, y + height, width - 1, bandHeight - 1);
                draw.DrawString(tile.label, label, Drawing.Brushes.White, new Drawing.RectangleF(x + 8, y + height + 3, width - 16, 23), format);
                draw.DrawString($"{tile.id}  /  {tile.view}", detail, Drawing.Brushes.White, new Drawing.RectangleF(x + 8, y + height + 26, width - 16, 19), format);
            }
            if (tiles.Count == 0) draw.DrawString("No rendered tiles", label, Drawing.Brushes.White, 8, 8);
            bitmap.Save(path, Drawing.Imaging.ImageFormat.Png);
        }
    }
}
