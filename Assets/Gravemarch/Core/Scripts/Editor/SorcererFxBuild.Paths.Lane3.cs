using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Gravemarch.CoreEditor
{
    public sealed partial class SorcererSandboxBuild
    {
        const string Lane3Gem = "bloodstones.gem";
        const string Lane3Skull = "charnelskull.b.skull";
        static readonly Color Lane3Wine = new Color32(153, 21, 34, 255);
        const float Lane3GemSize = .72f;
        static readonly Color Lane3GemWine = new Color32(110, 3, 0, 255);   // 12 Dec: arena light adds blue+green (107,23,8 rendered orange, 96,6,16 rendered magenta); pure red renders blood red
        static readonly Color Lane3GemGlow = new Color32(64, 2, 0, 255);
        static readonly Color Lane3Ivory = new Color32(216, 205, 180, 255);

        static readonly (string key, string path, string guid, float scale)[] Lane3Art =
        {
            ("redtide.a.drip", "Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Dripping_Wall_01.prefab", "bdd9d74c124e7174087c2735639f54b6", 1f),
            (Lane3Gem, "Assets/Synty/PolygonDungeonRealms/Prefabs/Props/SM_Prop_Gem_04.prefab", "89c4fbcfe06d34e4ab8e2d4c9b436c33", 1f),
            (Lane3Skull, "Assets/Synty/PolygonDarkFantasy/Prefabs/Props/SM_Prop_Skull_04.prefab", "818ed293b255e9d4daac6c06eee0a60e", 1f),
        };

        static IEnumerable<KnightFxSources.Source> Lane3PathSources(GameObject staging)
        {
            foreach (var (key, path, guid, scale) in Lane3Art)
            {
                var copy = Object.Instantiate(Load<GameObject>(path), staging.transform, false);
                try
                {
                    copy.name = key;
                    copy.transform.localScale *= scale;
                    foreach (var script in copy.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(script);
                    foreach (var light in copy.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(light);
                    foreach (var audio in copy.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(audio);
                    foreach (var collider in copy.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
                    if (key == Lane3Skull || key == Lane3Gem)
                        FitLane3Prop(copy, key == Lane3Skull);
                    if (key != Lane3Skull)
                    {
                        foreach (var renderer in copy.GetComponentsInChildren<Renderer>(true))
                            PrepareLane3Layer(key, renderer);
                        if (!copy.GetComponentsInChildren<Renderer>(true).Any(r => r.enabled))
                            throw new BuildFailedException($"Sorcerer FX {key} has no textured layer.");
                    }
                    var (width, height, sample, grounded) = key switch
                    {
                        "redtide.a.drip" => (0f, 1.6f, 20f, true),
                        _ => (0f, 0f, 0f, false)
                    };
                    if (width > 0f || height > 0f)
                    {
                        var fit = new GameObject("Effect footprint");
                        fit.transform.SetParent(staging.transform, false);
                        copy.transform.SetParent(fit.transform, false);
                        var piece = new Lane2Piece(key, "", "", width: width, height: height, sample: sample, grounded: grounded);
                        if (!FitLane2Piece(piece, fit.transform, copy.transform, copy.GetComponentsInChildren<Renderer>(true)))
                            Debug.LogWarning($"[SorcFx Bake] {key} has no visible layer at {sample:g} s. Using its authored scale.");
                        fit.name = key;
                        copy = fit;
                    }
                    var prefab = PrefabUtility.SaveAsPrefabAsset(copy, $"{PathArtRoot}/{key}.prefab");
                    if (!prefab) throw new BuildFailedException($"Could not bake Sorcerer FX {key}.");
                    var (tint, size, lifetime) = key switch
                    {
                        "redtide.a.drip" => ("#6B1A2E", "1.6 m high", "0.8 s"),
                        Lane3Gem => ("#6E0300", $"{Lane3GemSize:g} m", "orbit / flight"),
                        _ => ("#D8CDB4", "1 m", "flight")
                    };
                    LogAuthoredPath(prefab, path, tint, size, lifetime);
                    yield return new KnightFxSources.Source { key = key, path = path, guid = guid, prefab = prefab, scaleCap = 1f };
                }
                finally { Object.DestroyImmediate(copy); }
            }
        }

        static void PrepareLane3Layer(string key, Renderer renderer)
        {
            if (!renderer.enabled) return;
            Color color = key == "redtide.a.drip" ? new Color32(176, 24, 40, 255) : Lane3Wine;
            bool Textured(Material m) => TexturedPathMaterial(m) ||
                m && m.HasTexture("_Texture") && m.GetTexture("_Texture") &&
                AssetDatabase.GetAssetPath(m.GetTexture("_Texture")).StartsWith("Assets/", StringComparison.Ordinal);

            bool visible = false;
            var materials = renderer.sharedMaterials;
            int surfaceSlots = renderer is ParticleSystemRenderer ? Mathf.Min(1, materials.Length) : materials.Length;
            for (int i = 0; i < surfaceSlots; i++)
            {
                if (!Textured(materials[i])) continue;
                visible = true;
                materials[i] = SaveLane3Material(key, $"{renderer.name}_{i}", materials[i], color);
            }
            renderer.sharedMaterials = materials;
            if (renderer is not ParticleSystemRenderer particleRenderer)
            {
                renderer.enabled = visible;
                return;
            }

            var particles = renderer.GetComponent<ParticleSystem>();
            var main = particles.main;
            main.prewarm = false;
            main.playOnAwake = false;
            main.stopAction = ParticleSystemStopAction.None;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            if (key == "redtide.a.drip")
            {
                main.loop = true;
                main.maxParticles = Mathf.Min(main.maxParticles, 14);
            }
            if (!visible) particleRenderer.renderMode = ParticleSystemRenderMode.None;
            var trails = particles.trails;
            if (trails.enabled)
            {
                if (Textured(particleRenderer.trailMaterial))
                    particleRenderer.trailMaterial = SaveLane3Material(key, renderer.name + "_trail", particleRenderer.trailMaterial, color);
                else trails.enabled = false;
            }
            renderer.enabled = visible || trails.enabled;
            if (!renderer.enabled)
            {
                var emission = particles.emission;
                emission.enabled = false;
            }
            // Tint at the copied shader, and neutralise the emitter's RGB so its
            // authored brightness and alpha cannot cancel the domain pigment.
            main.startColor = Desaturate(main.startColor);
            var life = particles.colorOverLifetime;
            if (life.enabled) life.color = Desaturate(life.color);
            var speed = particles.colorBySpeed;
            if (speed.enabled) speed.color = Desaturate(speed.color);
            if (!trails.enabled) return;
            trails.colorOverLifetime = Desaturate(trails.colorOverLifetime);
            trails.colorOverTrail = Desaturate(trails.colorOverTrail);
        }

        static Material SaveLane3Material(string key, string layer, Material source, Color color)
        {
            var copy = new Material(source);
            if (key == Lane3Gem) PrepareLane3GemMaterial(copy);
            else TintLane3Material(key, copy, color);
            string path = $"{PathArtRoot}/{key}_{layer}.mat";
            var saved = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!saved) { AssetDatabase.CreateAsset(copy, path); return copy; }
            EditorUtility.CopySerialized(copy, saved);
            EditorUtility.SetDirty(saved);
            Object.DestroyImmediate(copy);
            return saved;
        }

        static void PrepareLane3GemMaterial(Material copy)
        {
            if (!copy.HasTexture("_Albedo_Map") || !copy.HasTexture("_Emission_Map") ||
                !copy.HasColor("_BaseColor") || !copy.HasColor("_Emission_Color") ||
                !copy.HasFloat("_Enable_Emission") || !copy.HasFloat("_Smoothness") || !copy.HasFloat("_Metallic"))
                throw new BuildFailedException($"Unexpected Synty shader properties for {Lane3Gem}.");

            const string surfacePath = PathArtRoot + "/bloodstones.gem_surface.asset";
            var surface = AssetDatabase.LoadAssetAtPath<Texture2D>(surfacePath);
            if (!surface)
            {
                string atlas = AssetDatabase.GetAssetPath(copy.GetTexture("_Albedo_Map"));
                var source = ReadPathSurface(atlas, out int width, out int height);
                const int size = 512;
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        var pixel = source[(2 * x + 1) * width / (2 * size) + (2 * y + 1) * height / (2 * size) * width];
                        byte shade = (byte)(168 + Mathf.Max(pixel.r, Mathf.Max(pixel.g, pixel.b)) * 87 / 255);
                        pixels[x + y * size] = new Color32(shade, shade, shade, 255);
                    }
                surface = SavePathSurface(surfacePath, size, size, pixels);
            }
            // Generic_Basic has two colour inputs: albedo * BaseColor and
            // emission map * Emission_Color. The old wine pigment already leaned
            // towards magenta, and the blue arena lighting pushed the lit faces further.
            // Give the ambient glow its own low-blue floor through the emission branch.
            copy.name = "Bloodstones wine (Synty Generic Basic)";
            copy.SetTexture("_Albedo_Map", surface);
            copy.SetTextureScale("_Albedo_Map", Vector2.one);
            copy.SetTextureOffset("_Albedo_Map", Vector2.zero);
            if (copy.HasTexture("_BaseMap")) copy.SetTexture("_BaseMap", surface);
            if (copy.HasTexture("_Normal_Map")) copy.SetTexture("_Normal_Map", null);
            if (copy.HasFloat("_Normal_Amount")) copy.SetFloat("_Normal_Amount", 0f);
            copy.SetTexture("_Emission_Map", surface);
            copy.SetTextureScale("_Emission_Map", Vector2.one);
            copy.SetTextureOffset("_Emission_Map", Vector2.zero);
            copy.SetColor("_BaseColor", Lane3GemWine);
            copy.SetFloat("_Enable_Emission", 1f);
            copy.SetColor("_Emission_Color", Lane3GemGlow);
            if (copy.HasColor("_EmissionColor")) copy.SetColor("_EmissionColor", Color.black);
            if (copy.HasFloat("_SpecularHighlights")) copy.SetFloat("_SpecularHighlights", 0f);
            if (copy.HasFloat("_EnvironmentReflections")) copy.SetFloat("_EnvironmentReflections", 0f);
            copy.DisableKeyword("_EMISSION");
            copy.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            copy.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            copy.SetFloat("_Smoothness", .08f);
            copy.SetFloat("_Metallic", 0f);
        }

        static void TintLane3Material(string key, Material copy, Color color)
        {
            SetPathBlend(copy, BlendMode.OneMinusSrcAlpha);
            SetPathPigment(copy, color, .63f);
            if (!copy.HasFloat("_SrcMode")) return;
            foreach (string property in new[] { "_ShapeColor", "_Shape2Color", "_Shape3Color" })
            {
                if (!copy.HasColor(property)) continue;
                var shape = Color.white;
                shape.a = copy.GetColor(property).a;
                copy.SetColor(property, shape);
            }
        }

        static void FitLane3Prop(GameObject root, bool skull)
        {
            var shell = root.GetComponentInChildren<MeshFilter>(true);
            Mesh mesh = shell.sharedMesh;
            var bounds = mesh.bounds;
            float size = skull ? 1f / bounds.size.x : Lane3GemSize / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            // Centre the physical mesh under a unit-scale flight transform.
            root.transform.localScale = Vector3.one;
            var surface = new GameObject("Prop surface").transform;
            surface.SetParent(root.transform, false);
            var renderer = surface.gameObject.AddComponent<MeshRenderer>();
            if (!skull)
            {
                renderer.sharedMaterials = shell.GetComponent<MeshRenderer>().sharedMaterials;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.lightProbeUsage = LightProbeUsage.Off;
            }
            surface.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            Object.DestroyImmediate(shell.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(shell);
            surface.localPosition = -bounds.center * size;
            surface.localScale = Vector3.one * size;
            if (!skull) return;
            renderer.enabled = false;

            using var data = MeshUtility.AcquireReadOnlyMeshData(mesh);
            using var vertices = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp);
            data[0].GetVertices(vertices);
            float front = 0f;
            foreach (var vertex in vertices) front += vertex.z - bounds.center.z;
            float facing = front < 0f ? -1f : 1f;
            if (facing < 0f)
            {
                surface.localRotation = Quaternion.Euler(0f, 180f, 0f);
                surface.localPosition = surface.localRotation * surface.localPosition;
            }

            for (int i = 0; i < 2; i++)
            {
                var eye = new Vector2(bounds.center.x + (i == 0 ? -1f : 1f) * bounds.size.x * .22f,
                    bounds.center.y + bounds.size.y * .04f);
                float depth = -bounds.extents.z + facing * bounds.center.z;
                for (int slot = 0; slot < mesh.subMeshCount; slot++)
                {
                    using var indices = new NativeArray<int>((int)mesh.GetIndexCount(slot), Allocator.Temp);
                    data[0].GetIndices(indices, slot);
                    for (int j = 0; j + 2 < indices.Length; j += 3)
                    {
                        Vector3 one = vertices[indices[j]], u = vertices[indices[j + 1]] - one, v = vertices[indices[j + 2]] - one;
                        float det = u.x * v.y - u.y * v.x;
                        if (Mathf.Abs(det) < 1e-10f) continue;
                        Vector2 d = eye - (Vector2)one;
                        float b = (d.x * v.y - d.y * v.x) / det;
                        float c = (u.x * d.y - u.y * d.x) / det;
                        if (b >= 0f && c >= 0f && b + c <= 1f)
                            depth = Mathf.Max(depth, facing * (one.z + b * u.z + c * v.z));
                    }
                }
                var seat = new GameObject("Eye seat " + (i + 1)).transform;
                seat.SetParent(root.transform, false);
                seat.localPosition = surface.localPosition + surface.localRotation * (new Vector3(eye.x, eye.y, depth * facing) * size);
            }
        }
    }
}
