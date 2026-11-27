using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static WorldKit;
using Object = UnityEngine.Object;

// Shared editor tools for the two authored fields. No editor component is serialized into a player.
internal sealed class R35FieldKit
{
    internal const string DR = "Assets/Synty/PolygonDungeonRealms/Prefabs/";
    internal const string Reports = "docs/shots/round35/fields";
    internal readonly string key, scene;
    internal readonly Transform root, architecture, props, ground, air, lights, blockers, markers;
    internal readonly BattleMarkers bm;
    internal readonly List<string> notes = new List<string>();
    internal readonly List<Vector3> flames = new List<Vector3>();
    internal readonly List<Vector3> glints = new List<Vector3>();
    readonly HashSet<string> sources = new HashSet<string>();
    internal R35FieldKit(string field, string id, string title, string kind, int seed, string generation = "R35")
    {
        key = generation + "_" + field;
        scene = "Battle_" + field;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        root = new GameObject(scene).transform;
        ground = Group(root, "Landscape");
        architecture = Group(root, "Architecture");
        props = Group(root, "Dressing");
        lights = Group(root, "Lighting");
        air = Group(lights, "Atmosphere");
        blockers = Group(root, "Blockers");
        markers = Group(root, "Markers");
        bm = root.gameObject.AddComponent<BattleMarkers>();
        bm.provinceId = id;
        bm.provinceName = title;
        bm.kind = kind;
        rng = new System.Random(seed);
        missing.Clear();
    }

    internal Transform Mark(string name, Vector3 p, Vector3 facing)
    {
        var t = Group(markers, name);
        t.SetPositionAndRotation(p, Quaternion.LookRotation(facing));
        return t;
    }

    internal static Vector3 At(float x, float z, float y = 0f) => new Vector3(x, y, z);
    internal GameObject Model(string path, Transform group, Vector3 foot, float yaw = 0, float pitch = 0, float scale = 1)
    {
        sources.Add(path);
        return Put(path, group, foot, yaw, scale, tilt: pitch);
    }

    internal GameObject Prop(string path, Transform group, Vector3 at, float yaw, float height, bool shadow = true)
    {
        sources.Add(path);
        var go = Put(path, group, at, yaw, shadow: shadow);
        if (go)
            FitHeight(go, height);
        return go;
    }

    // Fits authored pieces in their local frame before applying yaw (and any cant).
    // Handles pieces exported lengthwise in X as well as pieces exported lengthwise in Z.
    internal GameObject Fit(string path, Transform group, Vector3 at, Vector3 size, float yaw, float roll = 0f, bool shadow = true)
    {
        sources.Add(path);
        var go = Put(path, group, Vector3.zero, shadow: shadow, pivot: true);
        if (!go)
            return null;
        var b = BoundsOf(go);
        bool turn = b.size.x > b.size.z;
        var native = turn ? new Vector3(size.z, size.y, size.x) : size;
        go.transform.localScale = new Vector3(native.x / Mathf.Max(b.size.x, 0.01f), b.size.y > 0.01f ? native.y / b.size.y : 1f, native.z / Mathf.Max(b.size.z, 0.01f));
        go.transform.rotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, roll) * Quaternion.Euler(0, turn ? 90 : 0, 0);
        b = BoundsOf(go);
        go.transform.position += at - new Vector3(b.center.x, b.min.y, b.center.z);
        return go;
    }

    internal GameObject Fx(string path, Vector3 p, float scale, Color tint, float alpha = 1f)
    {
        sources.Add(path);
        var go = Put(path, air, p, 0, scale, false, true, isStatic: false);
        if (go)
            TintParticles(go, tint, alpha);
        return go;
    }

    internal void Bowl(Vector3 p, float height, float? yaw = null)
    {
        var go = Prop(DFO + "Props/SM_Prop_Brazier_02", props, p, yaw ?? R(0, 360), height);
        if (go)
            flames.Add(new Vector3(p.x, BoundsOf(go).max.y - 0.12f, p.z));
    }

    internal void GroundBox(Vector3 centre, Vector3 size)
    {
        var t = Group(root, "Ground");
        t.position = centre - Vector3.up * size.y * 0.5f;
        t.gameObject.isStatic = true;
        t.gameObject.AddComponent<BoxCollider>().size = size;
    }

    internal void Wall(string name, Vector3 a, Vector3 b, float depth, float height, int layer = 0)
    {
        var t = Group(blockers, "B_" + name);
        t.SetPositionAndRotation((a + b) * 0.5f + Vector3.up * height * 0.5f, Quaternion.LookRotation(b - a));
        t.gameObject.layer = layer;
        t.gameObject.isStatic = true;
        t.gameObject.AddComponent<BoxCollider>().size = new Vector3(depth, height, Vector3.Distance(a, b) + depth * 0.5f);
    }

    internal GameObject MeshObject(string name, Transform parent, Mesh mesh, Material material)
    {
        var t = Group(parent, name);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return t.gameObject;
    }

    internal T Asset<T>(string name, T value, string extension = ".asset")
        where T : Object
    {
        string path = GenDir + key + "_" + name + extension;
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        value.name = key + "_" + name;
        if (!existing)
        {
            AssetDatabase.CreateAsset(value, path);
            return value;
        }

        EditorUtility.CopySerialized(value, existing);
        Object.DestroyImmediate(value);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    internal Mesh Grid(string name, int columns, int rows, Func<float, float, Vector3> vertex)
    {
        var v = new Vector3[(columns + 1) * (rows + 1)];
        var uv = new Vector2[v.Length];
        var tri = new int[columns * rows * 6];
        int n = 0;
        for (int z = 0; z <= rows; z++)
            for (int x = 0; x <= columns; x++)
            {
                int i = z * (columns + 1) + x;
                uv[i] = new Vector2((float)x / columns, (float)z / rows);
                v[i] = vertex(uv[i].x, uv[i].y);
                if (x == columns || z == rows)
                    continue;
                tri[n++] = i;
                tri[n++] = i + columns + 1;
                tri[n++] = i + 1;
                tri[n++] = i + 1;
                tri[n++] = i + columns + 1;
                tri[n++] = i + columns + 2;
            }

        var mesh = new Mesh
        {
            vertices = v,
            uv = uv,
            triangles = tri
        };
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return Asset(name, mesh);
    }

    internal Texture2D Paint(string name, int w, int h, Func<float, float, Color> sample, bool alpha = false)
    {
        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                pixels[y * w + x] = sample((x + 0.5f) / w, (y + 0.5f) / h);
        return SavePixels(name, w, h, pixels, alpha);
    }

    Texture2D SavePixels(string name, int w, int h, Color32[] pixels, bool alpha = false)
    {
        var t = new Texture2D(w, h, alpha ? TextureFormat.RGBA32 : TextureFormat.RGB24, false);
        t.SetPixels32(pixels);
        t.Apply();
        return SaveTexture(key + "_" + name, t, true, alpha, Mathf.NextPowerOfTwo(Mathf.Max(w, h)));
    }

    internal Material PaintFloor(Mesh mesh, Vector2 metres, string name, string lightName, int w, int h,
        Func<float, float, (Color albedo, Color bounce)> sample, string materialName = "Ground", Vector2 detailOffset = default,
        bool generateMissingDetail = false)
    {
        var albedo = new Color32[w * h];
        var bounce = lightName == null ? null : new Color32[albedo.Length];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var value = sample((x + 0.5f) / w, (y + 0.5f) / h);
                int i = y * w + x;
                albedo[i] = value.albedo;
                if (bounce != null)
                    bounce[i] = value.bounce;
            }
        var texture = SavePixels(name, w, h, albedo);
        var indirect = bounce == null ? null : SavePixels(lightName, w, h, bounce);
        var mat = Lit(key + "_" + materialName, Color.white, 0.13f, tex: texture);
        // Older field passes consume the shared pair. A fresh Gate checkout can regenerate it.
        foreach (var file in new[] { "World_GroundDetail.png", "World_GroundDetail_N.png" })
            if (!generateMissingDetail && !File.Exists(GenDir + file))
                throw new FileNotFoundException("Shared battlefield detail", GenDir + file);
        GroundDetail(mat, metres / 6f);
        mat.SetTextureOffset("_DetailAlbedoMap", detailOffset);
        mat.SetTextureOffset("_DetailNormalMap", detailOffset);
        // Broad sky reflections on the shared detail normals turn mud and soot lilac at grazing angles.
        mat.SetFloat("_EnvironmentReflections", 0);
        mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        mat.SetFloat("_SpecularHighlights", 0);
        mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        mat.SetFloat("_DetailNormalMapScale", 0.48f);
        if (indirect)
            SurfaceEmission(mat, indirect);
        MeshObject("GroundVisual", ground, mesh, mat);
        return mat;
    }

    internal static void SurfaceEmission(Material mat, Texture2D map, float strength = 1)
    {
        mat.SetTexture("_EmissionMap", map);
        mat.SetColor("_EmissionColor", Color.white * strength);
        // URP 17.6 validates _EMISSION from AnyEmissive on import. A keyword alone is lost on reopen.
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        mat.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(mat);
    }

    // Artist-placed fault lines. Sample the few segments in this depth band when painting a floor.
    internal sealed class FloorCracks
    {
        struct Segment
        {
            internal Vector2 a, delta;
            internal float width, invLengthSq;
            internal bool first, last;
        }
        readonly Dictionary<int, List<Segment>> bands = new Dictionary<int, List<Segment>>();

        internal void Trace(float width, params (float x, float z)[] points)
        {
            for (int i = 1; i < points.Length; i++)
            {
                var a = new Vector2(points[i - 1].x, points[i - 1].z);
                var b = new Vector2(points[i].x, points[i].z);
                var delta = b - a;
                var seg = new Segment { a = a, delta = delta, invLengthSq = 1 / delta.sqrMagnitude,
                    width = width, first = i == 1, last = i == points.Length - 1 };
                float maxWidth = width * 1.3f;
                int lo = Mathf.FloorToInt((Mathf.Min(a.y, b.y) - maxWidth) / 4);
                int hi = Mathf.FloorToInt((Mathf.Max(a.y, b.y) + maxWidth) / 4);
                for (int row = lo; row <= hi; row++)
                {
                    if (!bands.TryGetValue(row, out var segments))
                        bands.Add(row, segments = new List<Segment>());
                    segments.Add(seg);
                }
            }
        }

        internal float Sample(float x, float z, float grain)
        {
            var p = new Vector2(x + (grain - 0.5f) * 0.13f, z);
            if (!bands.TryGetValue(Mathf.FloorToInt(z / 4), out var segments)) return 0;
            float heat = 0;
            foreach (var seg in segments)
            {
                var local = p - seg.a;
                float t = Mathf.Clamp01(Vector2.Dot(local, seg.delta) * seg.invLengthSq);
                float d2 = (local - t * seg.delta).sqrMagnitude;
                float w = seg.width * (0.65f + grain * 0.65f);
                if (d2 >= w * w) continue;
                float ends = (seg.first ? SS(0, 0.22f, t) : 1) * (seg.last ? SS(1, 0.68f, t) : 1);
                heat = Mathf.Max(heat, SS(w * w, 0, d2) * ends);
            }
            return heat;
        }
    }

    internal void Night(string moon, float moonPower, string rim, string fill, string horizon, float fogStart, float fogEnd, float rotation, float bloom, float threshold, float exposure)
    {
        Light Sun(string name, string colour, float intensity, Vector3 euler, bool shadows)
        {
            var t = Group(lights, name);
            t.rotation = Quaternion.Euler(euler);
            var l = t.gameObject.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = Hex(colour);
            l.intensity = intensity;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.75f;
            return l;
        }

        RenderSettings.sun = Sun("Moon", moon, moonPower, new Vector3(39, 145, 0), true);
        Sun("Furnace rim", rim, 0.52f, new Vector3(15, 191, 0), false);
        Sun("Ember fill", fill, 0.22f, new Vector3(28, 15, 0), false);
        var panorama = AssetDatabase.LoadAssetAtPath<Material>(GenDir + "ColdHarrow_Sky.mat");
        if (!panorama)
            throw new FileNotFoundException("WorldSky painted panorama");
        RenderSettings.skybox = Mat(key + "_Sky", "Skybox/Panoramic", m =>
        {
            m.CopyPropertiesFromMaterial(panorama);
            m.SetFloat("_Rotation", rotation);
            m.SetFloat("_Exposure", 0.95f);
            m.SetColor("_Tint", new Color(0.49f, 0.41f, 0.56f, 0.5f));
        });
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("30245B") * 0.72f;
        RenderSettings.ambientEquatorColor = Hex("183945") * 0.75f;
        RenderSettings.ambientGroundColor = Hex("361923") * 0.72f;
        RenderSettings.reflectionIntensity = 0.26f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = fogStart;
        RenderSettings.fogEndDistance = fogEnd;
        RenderSettings.fogColor = Hex(horizon);
        PostVolume(lights, key + "_Post", new Grade
        {
            exposure = exposure, saturation = 18, contrast = 18,
            shadows = new Vector4(0.95f, 0.98f, 1.10f, 0),
            highlights = new Vector4(1.04f, 1f, 0.96f, 0),
            bloom = bloom, bloomThreshold = threshold, bloomScatter = 0.34f,
            vignette = 0.26f, vignetteColor = Hex("05030F")
        });
    }

    internal void Finish(string report, List<string> errors, string reportDir = Reports)
    {
        Directory.CreateDirectory(reportDir);
        var sceneFile = SceneDir + scene + ".unity";
        var stats = Stats(scene + " | visible geometry before shadow proxies", root);
        stats.AddRange(notes);
        stats.Add($"BattleMarkers: {bm.provinceId} / {bm.kind}, centre {bm.centre:F1}, radius {bm.radius:F1}, half extents {bm.halfExtents:F1}");
        stats.Add($"Gate = {bm.gate?.name}; route {bm.route.Length}, ambush {bm.ambushSpawns.Length}, edge {bm.edgeSpawns.Length}, grave {bm.graveSpawns.Length}, stair mouths {bm.stairSpawns.Length}, feet {bm.stairFeet.Length}, archers {bm.archerSpots.Length}");
        var rig = root.GetComponentsInChildren<Light>();
        stats.Add($"Lights: {rig.Count(l => l.type == LightType.Directional)} directional, {rig.Count(l => l.type == LightType.Point)} point.");
        if (rig.Any(l => l.type == LightType.Point && l.shadows != LightShadows.None))
            errors.Add("A point light is casting shadows");
        stats.Add("Markers found under Markers (position and forward)");
        foreach (Transform t in markers)
            stats.Add($"{t.name} {t.position:F2} {t.forward:F2}");
        stats.Add("Owned prefab paths");
        stats.AddRange(sources.OrderBy(s => s));
        stats.Add($"Missing prefabs: {missing.Count}");
        foreach (var path in missing)
            errors.Add("Missing " + path);
        stats.AddRange(errors);
        var file = Path.Combine(reportDir, report + "_report.txt");
        File.WriteAllLines(file, stats);
        if (errors.Count != 0)
            throw new InvalidOperationException(scene + " failed checks: " + string.Join(", ", errors.Take(4)));
        var shadowMat = AssetDatabase.LoadAssetAtPath<Material>(GenDir + "World_ShadowProxy.mat");
        if (!shadowMat)
            throw new FileNotFoundException("Shared battlefield shadow material");
        bool wasDirty = EditorUtility.IsDirty(shadowMat);
        stats.Add(MergeShadows(root, key));
        // MergeShadows reassigns black and Cull Off to the existing common material. Only save our own assets.
        if (!wasDirty)
            EditorUtility.ClearDirty(shadowMat);
        foreach (string guid in AssetDatabase.FindAssets(key, new[] { GenDir.TrimEnd('/') }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.StartsWith(GenDir + key + "_", StringComparison.Ordinal))
                AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadMainAssetAtPath(path));
        }

        if (!EditorSceneManager.SaveScene(root.gameObject.scene, sceneFile))
            throw new IOException("Could not save " + sceneFile);
        stats.Add("Saved " + sceneFile);
        File.WriteAllLines(file, stats);
        Debug.Log("[R35Fields] " + sceneFile + " | " + file);
    }
}
