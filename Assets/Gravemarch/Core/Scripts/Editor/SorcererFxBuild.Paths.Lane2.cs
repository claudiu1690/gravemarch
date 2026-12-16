using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Gravemarch.CoreEditor
{
    public sealed partial class SorcererSandboxBuild
    {
        const string GlacierIceTexture = "Assets/Synty/PNB_Core/Textures/cracked_colorSplit.png";
        const string GlacierIceNormal = "Assets/Synty/PNB_Core/Textures/IceWall_Normals_01.png";

        static Material GlacierSurface(Material source)
        {
            const string path = PathArtRoot + "/glacierheart.ice_surface.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!texture)
            {
                var pixels = ReadPathSurface(GlacierIceTexture, out int width, out int height);
                for (int i = 0; i < pixels.Length; i++)
                {
                    var p = pixels[i];
                    // Keep the baked facets and fracture highlights in the Frost palette.
                    float luminance = (.21f * p.r + .72f * p.g + .07f * p.b) / 255f;
                    byte value = (byte)Mathf.Lerp(70, 245, luminance);
                    pixels[i] = new Color32(value, value, value, 255);
                }
                texture = SavePathSurface(path, width, height, pixels);
            }

            var ice = new Material(source) { name = "Glacier Heart cracked ice (Synty Generic Basic)" };
            ice.SetTexture("_Albedo_Map", texture);
            ice.SetTexture("_Normal_Map", Load<Texture2D>(GlacierIceNormal));
            ice.SetFloat("_Normal_Amount", .45f);
            ice.SetColor("_BaseColor", new Color32(126, 181, 209, 255));
            ice.SetFloat("_Metallic", .05f);
            ice.SetFloat("_Smoothness", .68f);
            ice.SetTexture("_Emission_Map", texture);
            ice.SetFloat("_Enable_Emission", 1f);
            ice.SetColor("_Emission_Color", new Color(.07f, .16f, .22f));
            return ice;
        }

        static Mesh GlacierSurfaceUvs(Mesh source)
        {
            var mesh = ReadableParticleMesh(source);
            mesh.name = source.name + " (Glacier surface UVs)";
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var uv = new Vector2[vertices.Length];
            var bounds = mesh.bounds;
            for (int i = 0; i < uv.Length; i++)
            {
                var p = vertices[i] - bounds.min;
                float x = p.x / Mathf.Max(.001f, bounds.size.x);
                float y = p.y / Mathf.Max(.001f, bounds.size.y);
                float z = p.z / Mathf.Max(.001f, bounds.size.z);
                var n = normals[i];
                var flat = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
                // Project the ice over each facet in place of its original palette UVs.
                uv[i] = flat.y > Mathf.Max(flat.x, flat.z) ? new Vector2(x, z) :
                    flat.x > flat.z ? new Vector2(z, y) : new Vector2(x, y);
            }
            mesh.uv = uv;
            mesh.RecalculateTangents();
            return mesh;
        }
        const string Lane2Dungeon = "Assets/Synty/PolygonDungeonRealms/Prefabs/";
        const string Lane2Toolkit = Plasma + "Demo & Assets/Demo/Prefabs/";
        const uint Lane2Frost = 0x4A90C4, Lane2Pale = 0xCFEFFF, Lane2Hex = 0x7B4FD6, Lane2DeepHex = 0x2A1B52, Lane2BeamHex = 0x9A4FD0;   // beam: redder violet, #7B4FD6 read blue on the additive ramp (11 Dec tour)

        readonly struct Lane2Piece
        {
            internal readonly string Key, Path, Guid;
            internal readonly uint Tint;
            internal readonly float Scale, Width, Height, Sample;
            internal readonly bool Grounded;

            internal Lane2Piece(string key, string path, string guid, uint tint = 0, float scale = 1f,
                float width = 0f, float height = 0f, float sample = 0f, bool grounded = false)
            {
                Key = key;
                Path = path + ".prefab";
                Guid = guid;
                Tint = tint;
                Scale = scale;
                Width = width;
                Height = height;
                Sample = sample;
                Grounded = grounded;
            }
        }

        static readonly Lane2Piece[] Lane2Art =
        {
            new("glacierheart.a.bloom", Lane2Dungeon + "Environments/SM_Env_Crystals_Cluster_Large_02", "c20f45e06be0ebe43aa33b74913eba10",
                Lane2Pale, height: 1.8f, grounded: true),
            new("witchmark.base.wisp", SyntyParticles + "Prefabs/FX_Fairy_01", "4baff87aa850bb94fbaeecfbaaaa1ba1",
                Lane2Hex, width: .8f, sample: 2.45f),
            new("witchmark.a.seal", Lane2Toolkit + "Holy Aura", "586feea8620dbf144a7df821bbc81ae6",
                Lane2Hex, width: 1.4f, sample: 1.52f),
            new("witchmark.b.pillar", Lane2Toolkit + "Evil Aura", "4779b010dbd1403488ea49e9d17ffd85",
                Lane2Hex, width: 2f, height: 3f, sample: 1.52f, grounded: true),
            new("witchfall.b.column", Lane2Toolkit + "Toon Beam Orange", "5fd51f8a759b0ee47a7514f35dceda52",
                Lane2DeepHex, width: 1.6f, height: 9f, sample: 4.36f, grounded: true),
            new("witchfall.b.scorch", Lane2Toolkit + "Purple Area", "eb8b1e24c1e847e468ff4293c7d56b7e",
                Lane2Hex, width: 2f, grounded: true),
            new("witchfall.base.mark", "Assets/Synty/PolygonFantasyRivals/Prefabs/FX/FX_Runes_01", "dde2cd27d00bf574da21adcc64afa07e",
                Lane2Hex, width: 2f),
        };

        static void AddLane2PathSources(List<KnightFxSources.Source> sources, Transform staging)
        {
            foreach (var piece in Lane2Art)
            {
                var source = BakeLane2Piece(piece, staging);
                if (source == null)
                    throw new BuildFailedException($"Sorcerer effect {piece.Key} at {piece.Path} has no enabled renderer.");
                sources.Add(source);
            }
        }

        static KnightFxSources.Source BakeLane2Piece(Lane2Piece piece, Transform staging)
        {
            var root = new GameObject(piece.Key);
            root.transform.SetParent(staging, false);
            try
            {
                var model = Object.Instantiate(Load<GameObject>(piece.Path), root.transform, false);
                model.transform.localPosition = Vector3.zero;
                model.transform.localScale *= piece.Scale;
                if (piece.Key == "witchfall.b.column") model.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                if (piece.Key == "witchfall.base.mark") model.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                foreach (var script in model.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(script);
                foreach (var lamp in model.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(lamp);
                foreach (var sound in model.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(sound);
                foreach (var collider in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
                foreach (var anim in model.GetComponentsInChildren<Animation>(true)) Object.DestroyImmediate(anim);
                var layers = model.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < layers.Length; i++) PrepareLane2Layer(piece, layers[i], i);

                // Keep the beam's fired mesh pose from the audition. The demo clip
                // starts with its mesh needle hidden and charges for several seconds.
                foreach (var animator in model.GetComponentsInChildren<Animator>(true))
                {
                    if (piece.Key == "witchfall.b.column" &&
                        animator.runtimeAnimatorController?.animationClips.FirstOrDefault() is AnimationClip clip)
                        clip.SampleAnimation(animator.gameObject, Mathf.Min(piece.Sample, clip.length));
                    Object.DestroyImmediate(animator);
                }
                if (piece.Key == "witchfall.b.column")
                    foreach (var layer in layers)
                        if (Lane2ChargeLayer(layer)) layer.enabled = false;
                if (!layers.Any(layer => layer.enabled)) return null;
                if (!FitLane2Piece(piece, root.transform, model.transform, layers))
                    Debug.LogWarning($"[SorcFx Bake] {piece.Key} could not be measured at {piece.Sample:G} s.");
                ConfigureLane2Playback(piece, model);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PathArtRoot}/{piece.Key}.prefab");
                if (!prefab) throw new BuildFailedException($"Could not bake Sorcerer effect {piece.Key}.");
                var life = piece.Key switch
                {
                    "glacierheart.a.bloom" => "freeze duration, minimum 1.2 s",
                    "witchmark.base.wisp" => "flight",
                    "witchmark.a.seal" => "0.9 s",
                    "witchmark.b.pillar" => "0.8 s",
                    "witchfall.b.column" => "0.5 s",
                    "witchfall.b.scorch" => "1 s / 3 s",
                    _ => "0.35 s tell + 1.5 s after strike"
                };
                LogAuthoredPath(prefab, piece.Path, $"#{piece.Tint:X6}",
                    $"{piece.Width:G} m across / {piece.Height:G} m high", life);
                return new KnightFxSources.Source
                {
                    key = piece.Key, path = piece.Path, guid = piece.Guid, prefab = prefab, scaleCap = 1f
                };
            }
            finally { Object.DestroyImmediate(root); }
        }

        static void ConfigureLane2Playback(Lane2Piece piece, GameObject model)
        {
            foreach (var system in model.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (!system.TryGetComponent<ParticleSystemRenderer>(out var renderer) || !renderer.enabled) continue;
                var main = system.main;
                if (piece.Key == "witchmark.b.pillar") main.maxParticles = Mathf.Min(main.maxParticles, 6);
                if (piece.Key == "witchmark.a.seal")
                    main.maxParticles = Mathf.Min(main.maxParticles, 15);
                if (piece.Key == "witchfall.b.column") main.maxParticles = Mathf.Min(main.maxParticles, 15);
            }
        }

        static bool Lane2ChargeLayer(Renderer layer) =>
            layer.name is "ChargeSphere" or "Charging Distortion" or "ChargingParticles";

        static bool Lane2Textured(Material material)
        {
            if (!material || !material.shader) return false;
            if (material.HasTexture("_Shape2Tex")) return TexturedPathMaterial(material);
            return material.GetTexturePropertyNames().Any(slot =>
                material.GetTexture(slot) is Texture texture &&
                AssetDatabase.GetAssetPath(texture).StartsWith("Assets/", StringComparison.Ordinal));
        }

        static void PrepareLane2Layer(Lane2Piece piece, Renderer layer, int index)
        {
            if (piece.Key == "witchfall.b.column" && Lane2ChargeLayer(layer) ||
                piece.Key == "witchmark.a.seal" && layer.name is not ("AuraBase" or "AuraCore" or "AuraWave"))
            {
                layer.enabled = false;
                return;
            }
            if (layer is ParticleSystemRenderer particleRenderer)
            {
                var system = particleRenderer.GetComponent<ParticleSystem>();
                system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = system.main;
                main.prewarm = main.playOnAwake = false;
                main.stopAction = ParticleSystemStopAction.None;
                main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                if (piece.Key == "witchmark.base.wisp")
                    main.loop = true;

                var primary = layer.sharedMaterial;
                bool textured = Lane2Textured(primary) &&
                    particleRenderer.renderMode != ParticleSystemRenderMode.None;
                var trails = system.trails;
                bool trail = trails.enabled && Lane2Textured(particleRenderer.trailMaterial);
                if (textured) layer.sharedMaterial = SaveLane2Material(piece, layer, index, "main", primary);
                else particleRenderer.renderMode = ParticleSystemRenderMode.None;
                if (trail) particleRenderer.trailMaterial = SaveLane2Material(piece, layer, index, "trail", particleRenderer.trailMaterial);
                else trails.enabled = false;
                layer.enabled &= textured || trail;
                if (piece.Tint != 0 && layer.enabled)
                {
                    var tone = Lane2Colour(piece.Tint);
                    var filter = piece.Key == "witchfall.b.column" ? Color.Lerp(Color.white, tone / tone.maxColorComponent, .25f) : Color.white;
                    main.startColor = ColourLane2Particles(main.startColor, filter);
                    var fade = system.colorOverLifetime;
                    if (fade.enabled) fade.color = ColourLane2Particles(fade.color, filter);
                    var bySpeed = system.colorBySpeed;
                    if (bySpeed.enabled) bySpeed.color = ColourLane2Particles(bySpeed.color, filter);
                    if (trail)
                    {
                        trails.colorOverTrail = ColourLane2Particles(trails.colorOverTrail, filter);
                        trails.colorOverLifetime = ColourLane2Particles(trails.colorOverLifetime, filter);
                    }
                }
                return;
            }

            var materials = layer.sharedMaterials;
            if (materials.Length == 0 || !materials.All(Lane2Textured))
            {
                layer.enabled = false;
                return;
            }
            for (int slot = 0; slot < materials.Length; slot++)
                materials[slot] = SaveLane2Material(piece, layer, index, slot.ToString(), materials[slot]);
            layer.sharedMaterials = materials;
        }

        static Material SaveLane2Material(Lane2Piece piece, Renderer layer, int index, string slot, Material source)
        {
            var copy = new Material(source);
            if (piece.Tint != 0)
            {
                var tint = Lane2Colour(piece.Tint);
                if (piece.Key == "witchfall.b.column" && layer.name == "OverlayBlackLines")
                    tint = Lane2Colour(Lane2DeepHex);
                if (piece.Key is ("witchmark.base.wisp" or "witchfall.base.crown") &&
                    (layer.name.Contains("Glow", StringComparison.OrdinalIgnoreCase) || index == 1))
                    tint = Lane2Colour(Lane2Pale);
                if (piece.Key == "glacierheart.b.flash") tint *= 2f;
                TintPathMaterial(copy, tint, neutralMaps: true);
            }

            string path = $"{PathArtRoot}/{piece.Key}_{index}_{slot}.mat";
            var saved = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!saved) { AssetDatabase.CreateAsset(copy, path); return copy; }
            EditorUtility.CopySerialized(copy, saved);
            EditorUtility.SetDirty(saved);
            Object.DestroyImmediate(copy);
            return saved;
        }

        static Texture2D Lane2NeutralMap(Texture source)
        {
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
            if (string.IsNullOrEmpty(guid)) return source as Texture2D;
            string path = $"{PathArtRoot}/lane2-neutral-{guid}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing) return existing;
            var map = ReadTexture(source);
            map.name = source.name + " (Frost and Hex value mask)";
            map.filterMode = source.filterMode;
            map.wrapMode = source.wrapMode;
            var pixels = map.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                byte value = Math.Max(pixels[i].r, Math.Max(pixels[i].g, pixels[i].b));
                pixels[i].r = pixels[i].g = pixels[i].b = value;
            }
            map.SetPixels32(pixels);
            map.Apply();
            AssetDatabase.CreateAsset(map, path);
            return map;
        }

        static Color Lane2Colour(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        static ParticleSystem.MinMaxGradient ColourLane2Particles(ParticleSystem.MinMaxGradient source, Color filter)
        {
            Color Filter(Color value)
            {
                float energy = value.maxColorComponent;
                return new Color(filter.r * energy, filter.g * energy, filter.b * energy, value.a);
            }
            Gradient Adjust(Gradient gradient)
            {
                var keys = gradient.colorKeys;
                for (int i = 0; i < keys.Length; i++) keys[i].color = Filter(keys[i].color);
                var copy = new Gradient { mode = gradient.mode, colorSpace = gradient.colorSpace };
                copy.SetKeys(keys, gradient.alphaKeys);
                return copy;
            }
            return source.mode switch
            {
                ParticleSystemGradientMode.TwoColors => new ParticleSystem.MinMaxGradient(Filter(source.colorMin), Filter(source.colorMax)),
                ParticleSystemGradientMode.TwoGradients => new ParticleSystem.MinMaxGradient(Adjust(source.gradientMin), Adjust(source.gradientMax)),
                ParticleSystemGradientMode.Gradient => new ParticleSystem.MinMaxGradient(Adjust(source.gradient)),
                ParticleSystemGradientMode.RandomColor => new ParticleSystem.MinMaxGradient(Adjust(source.gradient)) { mode = source.mode },
                _ => new ParticleSystem.MinMaxGradient(Filter(source.color))
            };
        }

        static bool FitLane2Piece(Lane2Piece piece, Transform root, Transform model, Renderer[] layers)
        {
            var staging = root.parent;
            root.SetParent(null, false);
            var bounds = Lane2VisibleBounds(layers, piece.Sample);
            for (float shift = .06f; !bounds.HasValue && piece.Sample > 0f && shift < .25f; shift += .06f)
                bounds = Lane2VisibleBounds(layers, Mathf.Max(.01f, piece.Sample - shift)) ??
                    Lane2VisibleBounds(layers, piece.Sample + shift);
            if (bounds.HasValue)
            {
                Bounds span = bounds.Value;
                float width = Mathf.Max(span.size.x, span.size.z);
                float horizontal = piece.Width > 0f && width > .001f ? piece.Width / width : 1f;
                float vertical = piece.Height > 0f && span.size.y > .001f ? piece.Height / span.size.y : horizontal;
                if (piece.Width == 0f && piece.Height > 0f) horizontal = vertical;
                // The authored loops can be several metres larger than their gameplay
                // footprint. Fit the sampled geometry to the requested dimensions.
                Vector3 centre = span.center;
                if (piece.Grounded) centre.y = span.min.y;
                // Fit in world axes outside the oriented prefab.
                var scaled = new GameObject("Effect footprint").transform;
                scaled.SetParent(root, false);
                model.SetParent(scaled, false);
                scaled.localScale = new Vector3(horizontal, vertical, horizontal);
                model.localPosition = -centre;
            }
            root.SetParent(staging, false);
            return bounds.HasValue;
        }

        static Bounds? Lane2VisibleBounds(Renderer[] renderers, float time)
        {
            Bounds? bounds = null;
            foreach (var layer in renderers)
            {
                if (!layer.enabled || !layer.gameObject.activeInHierarchy) continue;
                if (layer is ParticleSystemRenderer renderer)
                {
                    if (time <= 0f || renderer.renderMode == ParticleSystemRenderMode.None) continue;
                    var system = renderer.GetComponent<ParticleSystem>();
                    system.useAutoRandomSeed = false;
                    system.randomSeed = 137;
                    system.Simulate(time, false, true, true);
                    var particles = new ParticleSystem.Particle[system.particleCount];
                    int count = system.GetParticles(particles);
                    for (int i = 0; i < count; i++)
                    {
                        var particle = particles[i];
                        if (particle.GetCurrentColor(system).a < 3) continue;
                        var position = particle.position;
                        var size = particle.GetCurrentSize3D(system);
                        if (renderer.mesh && renderer.renderMode == ParticleSystemRenderMode.Mesh)
                        {
                            AddMesh(renderer.mesh.bounds, system.transform.localToWorldMatrix *
                                Matrix4x4.TRS(position, Quaternion.Euler(particle.rotation3D), size));
                        }
                        else
                        {
                            var centre = system.transform.TransformPoint(position);
                            var scale = system.transform.lossyScale;
                            float extent = .5f * Mathf.Max(size.x * Mathf.Abs(scale.x), size.y * Mathf.Abs(scale.y), size.z * Mathf.Abs(scale.z));
                            Add(centre + Vector3.one * extent);
                            Add(centre - Vector3.one * extent);
                        }
                    }
                    system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                else if (layer.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh)
                    AddMesh(filter.sharedMesh.bounds, layer.transform.localToWorldMatrix);
            }
            return bounds;

            void AddMesh(Bounds mesh, Matrix4x4 matrix)
            {
                for (int bits = 0; bits < 8; bits++)
                    Add(matrix.MultiplyPoint3x4(new Vector3(
                        (bits & 1) == 0 ? mesh.min.x : mesh.max.x,
                        (bits & 2) == 0 ? mesh.min.y : mesh.max.y,
                        (bits & 4) == 0 ? mesh.min.z : mesh.max.z)));
            }
            void Add(Vector3 position)
            {
                var current = bounds ?? new Bounds(position, Vector3.zero);
                current.Encapsulate(position);
                bounds = current;
            }
        }
    }
}
