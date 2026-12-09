using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static WorldKit;
using Field = MarchLand.Field;
using Region = MarchLand.Region;

/// The march territory map (docs/briefs/march_territory_map.md; approved round-5 mockup, promoted 2026-12-04).
/// Builds Scenes/March_Harrowmark.unity in the conquest war-hide style; every asset it makes goes to
/// World/Generated/MarchLand/. The land is fixed; what a run deals (the field of every territory) is not, so the
/// painter of the mockup is baked into layers (one per field, plus the deal-free ink, relief and coast) that
/// MarchLand composes on the GPU, and every territory gets the landmark, props and lamps of each field it can hold.
///   Tools\RunUnity.ps1 -Method MarchLandBuilder.Build -Log Logs/territory_build/build.log
///   Tools\RunUnity.ps1 -Method MarchLandBuilder.Render -Log Logs/territory_build/render.log   (editor stills)
///   Tools\RunUnity.ps1 -Method MarchLandBuilder.RenderNewFieldCloseups -Log Logs/fields_map/render.log
public static class MarchLandBuilder
{
    const string Dir = "Assets/Gravemarch/World/Generated/MarchLand/";
    public const string ScenePath = "Assets/Gravemarch/World/Scenes/March_Harrowmark.unity";
    const string OutDir = "Logs/territory_build";
    const float HX = 28.5f, HZ = 20f;               // the same hide as the wide conquest map
    const float LinePx = 172.6f;                     // one line of the land on screen
    const int TW = 3072, TH = 2156;                  // the hide texture

    class Terr { public int line, slot, index; public Region region; public Vector3 pos; }

    static readonly int[] Count = MarchLand.Count;
    static readonly List<Terr> terrs = new List<Terr>();

    static Transform root, tMinis, tLights, tFx, tTable, tSky;
    static Camera cam;
    static Vector2 O, K, U, Nn; static float len, wpp;

    // ------------------------------------------------------------------ entry points

    public static void BuildAndRender() { Build(); RenderFields(); }

    public static void Build()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        rng = new System.Random(604); missing.Clear(); terrs.Clear();
        Directory.CreateDirectory(Dir); AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        root = new GameObject("March_Harrowmark").transform;
        tMinis = Group(root, "Miniatures"); tLights = Group(root, "Lights"); tFx = Group(root, "Fx"); tTable = Group(root, "Table"); tSky = Group(root, "Lighting");

        cam = MakeCamera();
        // the land's axis, from screen targets (brief sections 4 and 8): camp at (250, 950), Keep at (1650, 150)
        O = ToBoard(250, 950); K = ToBoard(1605, 200);
        len = (K - O).magnitude; U = (K - O) / len; Nn = new Vector2(-U.y, U.x);   // Nn points inland (up and left)
        wpp = len / Vector2.Distance(new Vector2(250, 950), new Vector2(1605, 200));
        Layout();
        var land = root.gameObject.AddComponent<MarchLand>();
        land.mapCamera = cam;
        Hide(land);
        Debug.Log($"[MarchLand] hide baked in {clock.Elapsed.TotalSeconds:F0} s");
        TableWide();
        var spots = new MarchLand.Spot[terrs.Count];
        foreach (var t in terrs) spots[t.index] = Dress(t);
        Mountains();
        Scatter(spots);
        SnowFx();
        Lighting();
        land.spots = spots;
        Words(land);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log($"[MarchLand] built {ScenePath} in {clock.Elapsed.TotalSeconds:F0} s" + (missing.Count > 0 ? "  MISSING: " + string.Join(", ", missing) : ""));
        foreach (var t in terrs)
        {
            var v = cam.WorldToViewportPoint(t.pos);
            Debug.Log($"[MarchLand] line {t.line} slot {t.slot} {t.region} at screen ({v.x * 1920:F0}, {(1 - v.y) * 1080:F0})");
        }
    }

    /// Editor stills of the land under three deals (line 1, a Lord line, line 8), to judge the look against the mockup.
    public static void Render()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var land = Object.FindFirstObjectByType<MarchLand>();
        cam = land.mapCamera;
        string outDir = Path.GetFullPath(OutDir); Directory.CreateDirectory(outDir);
        SimulateParticles(4f);
        ShaderUtil.allowAsyncCompilation = false;
        var r = new System.Random(5);
        foreach (var (name, next, cleared) in new[] { ("editor_line1", 1, 0), ("editor_line6", 6, 5), ("editor_line8", 8, 7) })
        {
            var fields = new List<Field>(); var path = new List<int>();
            foreach (var t in land.spots) { var pool = MarchLand.Pool(t.region); fields.Add(pool[r.Next(pool.Length)]); }
            for (int l = 1; l <= 9; l++) path.Add(r.Next(Count[l]));
            land.Apply(fields, path, next, cleared);
            if (name == "editor_line1")
            {
                var sh = land.compose.shader;
                Debug.Log($"[MarchLand] compose shader supported {sh.isSupported}, passes {land.compose.passCount}, messages: " +
                    string.Join(" | ", ShaderUtil.GetShaderMessages(sh).Select(m => m.message + " line " + m.line)));
                var rt = land.ComposedBase; RenderTexture.active = rt;
                var probe = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false); probe.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); probe.Apply();
                RenderTexture.active = null;
                Debug.Log($"[MarchLand] composed base centre {probe.GetPixel(rt.width / 2, rt.height / 2)}, sea {probe.GetPixel(rt.width * 4 / 5, rt.height / 5)}");
                Object.DestroyImmediate(probe);
                var mpb = new MaterialPropertyBlock(); land.hide.GetPropertyBlock(mpb);
                Debug.Log($"[MarchLand] block base {mpb.GetTexture("_BaseMap")}, emission {mpb.GetTexture("_EmissionMap")}");
            }
            for (int i = 0; i < 2; i++) Shot(cam, outDir, "_warmup");
            File.Delete(Path.Combine(outDir, "_warmup.png"));
            Shot(cam, outDir, name);
        }
        Debug.Log("[MarchLand] rendered " + outDir);
        EditorSceneManager.CloseScene(scene, false);
    }

    /// One legal arrangement of the demon territories with all six looks on the same board.
    public static void RenderFields() => RenderFieldProof(false);

    /// Render the three new territories and a full map from the baked scene.
    public static void RenderNewFieldCloseups() => RenderFieldProof(true);

    static void RenderFieldProof(bool closeups)
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        bool asyncCompilation = ShaderUtil.allowAsyncCompilation;
        try
        {
            var land = Object.FindAnyObjectByType<MarchLand>();
            if (!land || !land.mapCamera || !land.compose || (closeups && !land.hideRelief))
                throw new System.InvalidOperationException("Run MarchLandBuilder.Build before rendering the field proof.");

            var hex = new[] { Field.Cinderwick, Field.Ring, Field.Thornwald };
            var blood = new[] { Field.Scorch, Field.Ironmaw, Field.Cinder, Field.Scorch };
            var fields = land.spots.Select(s => s.region switch
            {
                Region.Hex => hex[s.line - 2],
                Region.Blood => blood[s.line - 5],
                _ => MarchLand.Pool(s.region)[s.line % MarchLand.Pool(s.region).Length]
            }).ToArray();
            var shots = new[] { (Field.Ring, "chained_ring"), (Field.Thornwald, "thornwald"), (Field.Ironmaw, "ironmaw") };
            var indices = new HashSet<int>();
            foreach (var (field, _) in shots)
            {
                int i = System.Array.IndexOf(fields, field);
                if (i < 0 || !land.spots[i].dressings.Any(d => d.field == field && d.root && d.root.transform.childCount > 0) ||
                    !land.compose.GetTexture("_F" + (int)field))
                    throw new System.InvalidOperationException($"March map bake is missing {field}.");
                indices.Add(i);
            }
            string outDir = Path.GetFullPath("Logs/fields_map");
            Directory.CreateDirectory(outDir);
            ShaderUtil.allowAsyncCompilation = false;
            if (closeups)
            {
                // Fight Ring and Thornwald on lines 3 and 4, then show Ironmaw among the line 6 choices.
                var path = new int[5];
                foreach (int i in indices)
                {
                    var spot = land.spots[i];
                    if (spot.line <= path.Length) path[spot.line - 1] = spot.slot;
                }
                land.Apply(fields, path, 6, 5, indices);
            }
            else land.Apply(fields, new int[8], 9, 8);

            SimulateParticles(4f);
            var camera = land.mapCamera;
            Shot(camera, outDir, null);
            Shot(camera, outDir, closeups ? "demon_fields_full" : "demon_fields");
            if (closeups)
            {
                var originalPosition = camera.transform.position;
                try
                {
                    foreach (var (field, name) in shots)
                    {
                        var spot = land.spots[System.Array.IndexOf(fields, field)];
                        camera.transform.position = spot.pos + Vector3.up * 0.8f - camera.transform.forward * 8.6f;
                        Shot(camera, outDir, name, 1600, 900);
                    }
                }
                finally { camera.transform.position = originalPosition; }
            }
            foreach (var s in land.spots.Where(s => Demon(s.region)))
                Debug.Log($"[MarchLand] proof line {s.line}, slot {s.slot}: {fields[MarchLand.Index(s.line, s.slot)]}");
            Debug.Log("[MarchLand] rendered field proof to " + outDir);
        }
        finally
        {
            ShaderUtil.allowAsyncCompilation = asyncCompilation;
            EditorSceneManager.CloseScene(scene, false);
        }
    }

    static void Shot(Camera c, string dir, string name, int width = 1920, int height = 1080)
    {
        var target = c.targetTexture;
        var active = RenderTexture.active;
        float aspect = c.aspect;
        bool enabled = c.enabled;
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        Texture2D tex = null;
        try
        {
            c.enabled = true; c.targetTexture = rt; c.aspect = (float)width / height;
            c.Render();
            if (name == null) return;

            RenderTexture.active = rt;
            tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = active;
            c.targetTexture = target; c.aspect = aspect; c.enabled = enabled;
            if (tex) Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }

    // ------------------------------------------------------------------ assets (all in Generated/MarchLand)

    static Material MMat(string name, string shader, System.Action<Material> setup)
    {
        string path = Dir + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path); var sh = Shader.Find(shader);
        if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        m.shader = sh; setup(m); EditorUtility.SetDirty(m); return m;
    }

    static Material MLit(string name, Color baseColor, float smooth = 0.1f, Color? emission = null, float power = 0f, Texture2D tex = null, Texture2D emisTex = null)
    {
        return MMat(name, "Universal Render Pipeline/Lit", m =>
        {
            m.SetColor("_BaseColor", baseColor); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f); m.SetTexture("_BaseMap", tex);
            if (emission.HasValue && power > 0)
            {
                m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                m.SetColor("_EmissionColor", emission.Value.linear * power); m.SetTexture("_EmissionMap", emisTex);
            }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
        });
    }

    /// A baked layer: raw values (no sRGB decode), clamped, mipmapped; hq = BC7, else BC1 for RGB.
    static Texture2D SaveLayer(string name, Color32[] px, bool hq)
    {
        string path = Dir + name + ".png";
        var tex = new Texture2D(TW, TH, TextureFormat.RGBA32, false); tex.SetPixels32(px); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.sRGBTexture = false; ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true; ti.anisoLevel = 1; ti.maxTextureSize = 4096;
        ti.alphaSource = hq ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        ti.textureCompression = hq ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Texture2D SaveData(string name, Texture2D tex)
    {
        string path = Dir + name + ".asset"; AssetDatabase.DeleteAsset(path);
        tex.name = name; tex.wrapMode = TextureWrapMode.Clamp; tex.filterMode = FilterMode.Bilinear;
        AssetDatabase.CreateAsset(tex, path); return tex;
    }

    static Mesh SaveMeshM(string name, Mesh mesh) { string path = Dir + name + ".asset"; AssetDatabase.DeleteAsset(path); mesh.name = name; AssetDatabase.CreateAsset(mesh, path); return mesh; }

    // ------------------------------------------------------------------ the land

    static Vector2 ToBoard(float px, float py)
    {
        cam.aspect = 1920f / 1080f;
        var ray = cam.ViewportPointToRay(new Vector3(px / 1920f, 1f - py / 1080f, 0));
        float t = (0.31f - ray.origin.y) / ray.direction.y; var p = ray.origin + ray.direction * t;
        return new Vector2(p.x, p.z);
    }

    static Vector3 LandPoint(float a, float c) { var p = O + U * (len * a / 9f) + Nn * (c * wpp); return new Vector3(p.x, GroundY(p.x, p.y), p.y); }

    static float N(float x, float z, float f, float ox = 0, float oz = 0) => Mathf.PerlinNoise(x * f + 100f + ox, z * f + 100f + oz);
    static float GroundY(float x, float z) => Height(x, z);

    /// Relief: rolling hills on the land, a plateau under the Keep, the river cut into a valley, the mountains rising
    /// off the coast, the sea a little lower. Props stand on it.
    static float Height(float x, float z)
    {
        var s = At(x, z); float h;
        float hills = (N(x, z, 0.32f, 51, 7) - 0.5f) * 0.6f + (N(x, z, 0.95f, 13, 57) - 0.5f) * 0.2f;
        if (s.land)
        {
            h = 0.36f + Mathf.Max(0f, hills + 0.12f) * 0.4f;
            h += 0.45f * SS(8.25f, 8.95f, s.a);
            float rd = RiverD(s.a, s.c, out float along); float rw = Mathf.Lerp(4f, 11f, along);
            h -= 0.1f * (1f - SS(rw, rw + 40f, rd));
            h = Mathf.Lerp(0.29f, h, SS(0f, 26f, s.coast));
        }
        else if (s.cw > 0)
        {
            h = MountainH(x, z, -s.coast);
        }
        else h = 0.29f - 0.05f * SS(0f, 24f, -s.coast);
        float rim = Mathf.Min(HX - Mathf.Abs(x), HZ - Mathf.Abs(z));
        return Mathf.Lerp(0.3f, h, SS(0.5f, 1.8f, rim));
    }

    /// Ridged peaks (sharp crests, valleys between), a high spine 80-220 px off the land, steep rise off the coast.
    static float Crest(float x, float z) { float r1 = 1f - Mathf.Abs(2f * N(x, z, 0.36f, 7, 81) - 1f); return r1 * r1 * r1; }
    static float MountainH(float x, float z, float d)
    {
        float r1 = Crest(x, z), r2 = 1f - Mathf.Abs(2f * N(x, z, 0.95f, 31, 17) - 1f);
        float ridged = r1 * 0.8f + r2 * r2 * r2 * 0.35f * (0.4f + r1);
        float spine = SS(60f, 130f, d) * (1f - SS(240f, 420f, d) * 0.45f);
        return 0.32f + SS(0f, 30f, d) * 0.12f + SS(15f, 110f, d) * (0.45f * spine + 1.45f * ridged * (0.55f + 0.45f * spine));
    }

    static float LineHalf(int l) => l <= 0 ? 250f : l >= 9 ? 180f : Count[l] == 2 ? 190f : 280f;

    /// Half width of the land (px) at line coordinate a: flat inside a line, pinching at the borders between lines.
    static float HalfWidth(float a)
    {
        int li = Mathf.Clamp(Mathf.RoundToInt(a), 0, 9); float t = a - li; float hw = LineHalf(li);
        if (t > 0 && li < 9) hw = Mathf.Lerp(hw, LineHalf(li + 1), SS(0.1f, 0.5f, t) * 0.5f);
        if (t < 0 && li > 0) hw = Mathf.Lerp(hw, LineHalf(li - 1), SS(0.1f, 0.5f, -t) * 0.5f);
        if (a > 9.15f) hw *= Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((a - 9.15f) / 0.75f, 2f)));   // the land ends round the Keep
        return hw;
    }

    struct Sample { public float a, c, aw, cw, hw, coast, e; public int line, slot; public bool land; }

    static Sample At(float x, float z)
    {
        var s = new Sample(); var p = new Vector2(x, z) - O;
        s.a = Vector2.Dot(p, U) / len * 9f; s.c = Vector2.Dot(p, Nn) / wpp;
        s.aw = s.a + (N(x, z, 0.33f, 3, 7) - 0.5f) * 0.34f + (N(x, z, 1.1f, 40, 9) - 0.5f) * 0.07f;
        s.cw = s.c + (N(x, z, 0.33f, 17, 23) - 0.5f) * 64f + (N(x, z, 1.1f, 5, 77) - 0.5f) * 13f;
        s.hw = HalfWidth(s.aw) + (N(x, z, 0.5f, 61, 13) - 0.5f) * 34f;
        s.coast = s.hw - Mathf.Abs(s.cw); s.land = s.coast > 0;
        s.line = Mathf.Clamp(Mathf.RoundToInt(s.aw), 0, 9);
        int n = Count[s.line]; float cell = 2f * s.hw / n;
        s.slot = Mathf.Clamp(Mathf.FloorToInt((s.hw - s.cw) / Mathf.Max(cell, 1f)), 0, n - 1);
        float eLine = 1e9f;
        if (s.line > 0) eLine = Mathf.Min(eLine, (s.aw - (s.line - 0.5f)) * LinePx);
        if (s.line < 9) eLine = Mathf.Min(eLine, ((s.line + 0.5f) - s.aw) * LinePx);
        float eSlot = 1e9f; for (int k = 1; k < n; k++) eSlot = Mathf.Min(eSlot, Mathf.Abs(s.cw - s.hw * (1f - 2f * k / n)));
        s.e = Mathf.Min(eLine, eSlot);
        return s;
    }

    /// The fixed layout: 21 territories (camp, 19 battles, the Keep); regions from MarchLand.Layout.
    static void Layout()
    {
        for (int line = 0; line <= 9; line++)
            for (int slot = 0; slot < Count[line]; slot++)
            {
                float hw = LineHalf(line), c = hw * (1f - (2f * slot + 1f) / Count[line]);
                terrs.Add(new Terr { line = line, slot = slot, index = MarchLand.Index(line, slot), region = MarchLand.Layout[line][slot], pos = LandPoint(line, c) });
            }
    }

    static bool Demon(Region r) => r == Region.Hex || r == Region.Blood;
    static bool Frosty(Region r) => r == Region.Frost || r == Region.Keep;
    static readonly Color Witch = Hex("B8C43C");   // Hex witchfire: sickly green-gold, never violet (violet is the Sorcerer's)

    static Terr TerrOf(int line, int slot) => terrs.FirstOrDefault(t => t.line == line && t.slot == slot);

    static readonly Color Gilt = Hex("E0AE48"), Burnt = Hex("120806"), Lava = Hex("FF7E1E");
    static readonly Color RingEmber = Hex("ED741F"), RideAmber = Hex("F7B65A"), Brass = Hex("FFC46A");
    static float ThornRide(float z) => 0.43f * Mathf.Sin(z * 1.65f);

    static Color FieldColor(Field f, float x, float z, Vector3 centre, out Color emis)
    {
        emis = Color.black;
        float n2 = N(x, z, 1.7f, 50, 60), n4 = N(x, z, 3.1f, 21, 8), n6 = N(x, z, 7.5f, 3, 19), n7 = N(x, z, 0.9f, 71, 29);
        switch (f)
        {
            case Field.Harrow:   // walled graveyard: moss green, wet earth, slate
            {
                var c = Color.Lerp(Hex("244C26"), Hex("3C6E32"), n2);
                c = Color.Lerp(c, Hex("2C2A18"), SS(0.6f, 0.74f, n4) * 0.6f);
                return Color.Lerp(c, Hex("4A505E"), SS(0.72f, 0.8f, n6) * 0.45f);
            }
            case Field.Fen:      // fen: dark reed green with teal water
            {
                var c = Color.Lerp(Hex("1E3824"), Hex("2E4A2C"), n2);
                c = Color.Lerp(c, Hex("3A4A22"), SS(0.65f, 0.8f, n6) * 0.5f);
                float pool = SS(0.52f, 0.58f, n7 + (n4 - 0.5f) * 0.25f);
                var water = Color.Lerp(Hex("17484E"), Hex("24646A"), n2);
                c = Color.Lerp(c, Hex("12241C"), (1f - Mathf.Abs(pool - 0.5f) * 2f) * 0.6f);   // a dark rim round each pool
                return Color.Lerp(c, water, pool);
            }
            case Field.Ford:     // shingle river banks
            {
                var c = Color.Lerp(Hex("3E4660"), Hex("5A6480"), n2) * (0.82f + 0.36f * n6);
                return Color.Lerp(c, Hex("3E3426"), SS(0.62f, 0.75f, n4) * 0.5f);
            }
            case Field.Gate:     // siege camp: trampled earth, limestone
            {
                var c = Color.Lerp(Hex("3E3A44"), Hex("54505E"), n2) * (0.88f + 0.24f * n6);
                return Color.Lerp(c, Hex("9C8C6C"), SS(0.66f, 0.76f, n4) * 0.55f);
            }
            case Field.Gallows:  // open moor: grey-gold grass, ash heather
                return Color.Lerp(Color.Lerp(Hex("4C4A34"), Hex("625C3E"), n2), Hex("3E4A3E"), SS(0.58f, 0.72f, n4) * 0.55f) * (0.88f + 0.24f * n6);
            case Field.Vesper:   // dusk heath, cooled
                return Color.Lerp(Color.Lerp(Hex("4A4C38"), Hex("5E5A40"), n2), Hex("394638"), SS(0.6f, 0.74f, n4) * 0.5f) * (0.88f + 0.24f * n6);
            case Field.Rime:     // snow pass: blue-lilac snow, rock showing through
            {
                var c = Color.Lerp(Hex("8E9CAC"), Hex("B8C2CC"), n2) * (0.93f + 0.12f * n6);
                c = Color.Lerp(c, Hex("7894AC"), SS(0.58f, 0.72f, n4) * 0.55f);                     // cold blue shadow in the hollows
                return Color.Lerp(c, Hex("3A4258"), SS(0.78f, 0.85f, n6) * 0.6f);                     // rock through the snow
            }
            case Field.Scorch:   // burnt moor: char and thin lava lines
            {
                var c = Color.Lerp(Color.Lerp(Hex("261A14"), Hex("3A281C"), n2), Hex("3A1620"), SS(0.45f, 0.7f, n4) * 0.6f) * (0.9f + 0.2f * n6);
                float crack = (1f - SS(0.004f, 0.011f, Mathf.Abs(N(x, z, 1.3f, 9, 31) - 0.5f))) * SS(0.35f, 0.55f, n4);
                emis = Lava * crack * 1.2f;
                return Color.Lerp(c, Lava, crack * 0.9f);
            }
            case Field.Cinderwick:   // soot cobbles, copper smoke, forge fires
            {
                float joint = Slab(x * 4f, z * 4f, 1f, 0.7f, 0.08f, out float tone);
                var c = Color.Lerp(Hex("1E1E14"), Hex("34331E"), tone * 0.5f + n2 * 0.5f);
                c = Color.Lerp(c, Hex("1A1816"), SS(0.58f, 0.72f, n4) * 0.6f);                  // soot
                c = Color.Lerp(c * 0.5f, c, joint);
                float fire = SS(0.66f, 0.76f, n7 * 0.6f + n4 * 0.4f);                              // witchfire seeping between the cobbles
                float forge = SS(0.82f, 0.9f, N(x, z, 1.1f, 44, 2));
                emis = Witch * fire * 1.1f + Hex("FF7A2A") * forge * 0.5f;
                return Color.Lerp(Color.Lerp(c, Hex("8A9230"), fire * 0.7f), Hex("B04A1A"), forge * 0.5f);
            }
            case Field.Cinder:   // basalt with a slag crust
            {
                var c = Color.Lerp(Color.Lerp(Hex("2E2622"), Hex("40342C"), n2), Hex("361620"), SS(0.5f, 0.72f, n4) * 0.5f);
                float crack = (1f - SS(0.005f, 0.013f, Mathf.Abs(N(x, z, 2.2f, 77, 3) - 0.5f))) * SS(0.3f, 0.5f, n4);
                emis = Hex("FF8A2A") * crack * 1.1f;
                return Color.Lerp(c, Hex("FF8A2A"), crack * 0.85f);
            }
            case Field.Ring:   // fractured basalt in a sunken bowl
            {
                float dx = x - centre.x, dz = z - centre.z;
                float radius = MarchLand.RingRadius(dx, dz);
                float depth = -MarchLand.RingRelief(radius);
                var basalt = Color.Lerp(Hex("1E2A2B"), Hex("3D514D"), n2) * (0.78f + 0.38f * n6 - depth * 0.65f);

                float arc = Mathf.Abs(radius - 1.17f + (n2 - 0.5f) * 0.43f + (n6 - 0.5f) * 0.09f);
                float gaps = SS(0.46f, 0.63f, N(x, z, 1.35f, 28, 54)) * SS(0.16f, 0.38f, Mathf.Abs(dx + dz * 0.38f));
                float width = Mathf.Lerp(0.026f, 0.079f, n4);
                float branches = Mathf.Abs(N(x, z, 1.4f, 9, 31) - 0.5f);
                float fracture = (1f - SS(0.009f, 0.025f, branches)) * SS(0.32f, 0.57f, n4);
                float charred = Mathf.Max((1f - SS(width, width + 0.09f, arc)) * gaps, fracture * 0.72f);
                float heat = Mathf.Max((1f - SS(width * 0.3f, width, arc)) * gaps, fracture * 0.6f)
                    * SS(0.44f, 0.65f, N(x, z, 2.6f, 6, 48)) * (1f - SS(1.46f, 1.70f, radius));
                basalt = Color.Lerp(basalt, Hex("141C1A"), charred * (1f - SS(1.73f, 2.08f, radius)) * 0.8f);
                emis = RingEmber * (0.4f * heat);
                return Color.Lerp(basalt, Hex("AC511F"), heat * 0.67f);
            }
            case Field.Thornwald:   // moss and thorn litter along a narrow earth ride
            {
                float dx = x - centre.x, dz = z - centre.z;
                float edge = Mathf.Abs(dx - ThornRide(dz)) + (n4 - 0.5f) * 0.17f;
                float ride = (1f - SS(0.19f, 0.36f, edge)) * (1f - SS(1.95f, 2.60f, Mathf.Abs(dz)));
                var moss = Color.Lerp(Hex("21392B"), Hex("42562B"), n2);
                var briar = Color.Lerp(moss, Hex("3C3221"), SS(0.44f, 0.72f, n7 * 0.55f + n4 * 0.45f)) * (0.78f + 0.37f * n6);
                var earth = Color.Lerp(Hex("171A12"), Hex("30291A"), n4 * 0.56f + n6 * 0.44f);
                return Color.Lerp(briar, earth, ride);
            }
            case Field.Ironmaw:   // squared iron slabs set into dark quarry earth
            {
                float dx = x - centre.x, dz = z - centre.z;
                float edge = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz)) + (n6 - 0.5f) * 0.038f;
                float yard = 1f - SS(1.81f, 1.90f, edge);
                float apron = 1f - SS(1.95f, 2.08f, edge);
                var quarry = Color.Lerp(Hex("301D14"), Hex("66442C"), n2) * (0.80f + 0.32f * n6);
                var curb = Color.Lerp(Hex("303E3A"), Hex("635637"), n2 * 0.61f + n4 * 0.39f);
                float joint = Slab(dx + 0.12f, dz, 0.82f, 0.64f, 0.064f, out float tone);
                var slabs = Color.Lerp(Hex("2A2620"), Hex("6A5A3E"), tone * 0.70f + n2 * 0.30f) * (0.87f + 0.22f * n6);
                return Color.Lerp(Color.Lerp(quarry, curb, apron), Color.Lerp(Hex("17130E"), slabs, joint), yard);
            }
            case Field.Terrace:  // blue stone terrace, jade moss
            {
                float joint = Slab(x * 2.2f, z * 2.2f, 1f, 0.6f, 0.06f, out float tone);
                var c = Color.Lerp(Hex("203A66"), Hex("2E4E84"), tone * 0.6f + n2 * 0.4f);
                c = Color.Lerp(c, Hex("2E6A52"), SS(0.62f, 0.74f, n4) * 0.55f);
                return Color.Lerp(c * 0.62f, c, joint);
            }
            case Field.Keep:     // plum flagstones
            {
                float joint = Slab(x * 2.6f, z * 2.6f, 1f, 0.8f, 0.06f, out float tone);
                var c = Color.Lerp(Hex("2C2850"), Hex("40386C"), tone * 0.6f + n2 * 0.4f);
                return Color.Lerp(c * 0.6f, c, joint);
            }
            case Field.Camp:     // our camp: trampled earth and rough grass
                return Color.Lerp(Color.Lerp(Hex("44402A"), Hex("5A5230"), n2), Hex("3A3020"), SS(0.6f, 0.74f, n4) * 0.5f) * (0.9f + 0.2f * n6);
        }
        return Color.black;
    }

    // ---- territory weights painted at quarter size, blurred so neighbouring biomes bleed into each other
    const int LW = 768, LH = 539;
    static float[][] W, S;   // per territory: biome blend, and the (tighter) state blend

    static void BoxBlur(float[] a, int r, int passes)
    {
        var t = new float[a.Length];
        for (int pass = 0; pass < passes; pass++)
        {
            for (int y = 0; y < LH; y++)
                for (int x = 0; x < LW; x++) { float sum = 0; int n = 0; for (int k = -r; k <= r; k++) { int xx = Mathf.Clamp(x + k, 0, LW - 1); sum += a[y * LW + xx]; n++; } t[y * LW + x] = sum / n; }
            for (int y = 0; y < LH; y++)
                for (int x = 0; x < LW; x++) { float sum = 0; int n = 0; for (int k = -r; k <= r; k++) { int yy = Mathf.Clamp(y + k, 0, LH - 1); sum += t[yy * LW + x]; n++; } a[y * LW + x] = sum / n; }
        }
    }

    static float Sm(float[] a, float x, float z)
    {
        float fx = Mathf.Clamp((x + HX) / (2 * HX) * LW - 0.5f, 0, LW - 1.001f), fz = Mathf.Clamp((z + HZ) / (2 * HZ) * LH - 0.5f, 0, LH - 1.001f);
        int ix = (int)fx, iz = (int)fz; float tx = fx - ix, tz = fz - iz;
        return Mathf.Lerp(Mathf.Lerp(a[iz * LW + ix], a[iz * LW + ix + 1], tx), Mathf.Lerp(a[(iz + 1) * LW + ix], a[(iz + 1) * LW + ix + 1], tx), tz);
    }

    static void WeightMaps()
    {
        int nt = terrs.Count; W = new float[nt][]; S = new float[nt][];
        for (int k = 0; k < nt; k++) { W[k] = new float[LW * LH]; S[k] = new float[LW * LH]; }
        for (int v = 0; v < LH; v++)
            for (int u = 0; u < LW; u++)
            {
                float x = -HX + (u + 0.5f) / LW * 2 * HX, z = -HZ + (v + 0.5f) / LH * 2 * HZ;
                float xw = x + (N(x, z, 0.45f, 91, 12) - 0.5f) * 1.6f, zw = z + (N(x, z, 0.45f, 13, 92) - 0.5f) * 1.6f;   // biomes do not follow the borders
                var s = At(xw, zw); int i = v * LW + u; int t = MarchLand.Index(s.line, s.slot);
                W[t][i] = 1f; S[t][i] = 1f;
            }
        float lowPx = (2 * HX / LW) / wpp;
        int rb = Mathf.Max(1, Mathf.RoundToInt(16f / lowPx)), rs = Mathf.Max(1, Mathf.RoundToInt(9f / lowPx));
        foreach (var w in W) BoxBlur(w, rb, 2);
        foreach (var w in S) BoxBlur(w, rs, 2);
        Debug.Log($"[MarchLand] biome blur radius {rb} texels ({rb * lowPx:F0} px), state blur {rs}");
    }

    static Texture2D[] PackWeights(float[][] maps, string name)
    {
        var outp = new Texture2D[6];
        for (int k = 0; k < 6; k++)
        {
            var tex = new Texture2D(LW, LH, TextureFormat.RGBA32, false, true); var px = new Color32[LW * LH];
            for (int i = 0; i < px.Length; i++)
            {
                byte B(int c) { int t = k * 4 + c; return t < maps.Length ? (byte)Mathf.RoundToInt(Mathf.Clamp01(maps[t][i]) * 255f) : (byte)0; }
                px[i] = new Color32(B(0), B(1), B(2), B(3));
            }
            tex.SetPixels32(px); tex.Apply(false);
            outp[k] = SaveData($"March_{name}{k}", tex);
        }
        return outp;
    }

    // ---- the river: from the fen pools across the ford to the sea, in line/px coordinates (a * LinePx, c)
    static readonly Vector2[] RiverLC = { new Vector2(4.35f, 330f), new Vector2(4.15f, 250f), new Vector2(3.95f, 150f), new Vector2(3.6f, 40f), new Vector2(3.5f, -60f), new Vector2(3.55f, -160f), new Vector2(3.45f, -250f), new Vector2(3.35f, -340f) };
    static float riverTotal;
    static float RiverD(float a, float c, out float along)
    {
        float best = 1e9f; along = 0; float acc = 0;
        if (riverTotal <= 0) for (int i = 0; i + 1 < RiverLC.Length; i++) riverTotal += Vector2.Distance(Sc(RiverLC[i]), Sc(RiverLC[i + 1]));
        var p = new Vector2(a * LinePx, c);
        for (int i = 0; i + 1 < RiverLC.Length; i++)
        {
            Vector2 p0 = Sc(RiverLC[i]), p1 = Sc(RiverLC[i + 1]); var ab = p1 - p0; float tt = Mathf.Clamp01(Vector2.Dot(p - p0, ab) / ab.sqrMagnitude);
            float d = Vector2.Distance(p, p0 + ab * tt); if (d < best) { best = d; along = (acc + tt * ab.magnitude) / riverTotal; }
            acc += ab.magnitude;
        }
        return best;
    }
    static Vector2 Sc(Vector2 lc) => new Vector2(lc.x * LinePx, lc.y);

    /// col = c * m + k: the painter's chain of lerps and multiplies, kept apart from the field colour it acts on.
    struct Aff
    {
        public float m; public Color k;
        public static Aff Id => new Aff { m = 1f, k = Color.black };
        public void Lerp(Color x, float t) { m *= 1f - t; k = k * (1f - t) + x * t; }
        public void Mul(float s) { m *= s; k *= s; }
        public void LerpSelf(float a, Color y, float t) { float f = 1f - t + a * t; m *= f; k = k * f + y * t; }
    }

    static Color32 C32(Color c, float a) => new Color32((byte)Mathf.RoundToInt(Mathf.Clamp01(c.r) * 255f), (byte)Mathf.RoundToInt(Mathf.Clamp01(c.g) * 255f),
        (byte)Mathf.RoundToInt(Mathf.Clamp01(c.b) * 255f), (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));

    /// The painted hide, baked as layers: one per field (its colour over the land it can be dealt on), and the
    /// deal-free parts of the painter (frontier, snow, coast, river, grain, ink, mountains, sea, stains, rim).
    static void Hide(MarchLand land)
    {
        WeightMaps();
        var wTex = PackWeights(W, "W"); var sTex = PackWeights(S, "S");
        int n = TW * TH;
        var t1 = new Color32[n]; var t2 = new Color32[n]; var t3 = new Color32[n]; var t4 = new Color32[n]; var t6 = new Color32[n];
        var dist = new Color[(TW / 2) * (TH / 2)];
        for (int v = 0; v < TH; v++)
            for (int u = 0; u < TW; u++)
            {
                float x = -HX + (u + 0.5f) / TW * 2 * HX, z = -HZ + (v + 0.5f) / TH * 2 * HZ; int i = v * TW + u;
                Decompose(x, z, out var a1, out var haze, out float snow, out var spark, out var a2, out var a3);
                t1[i] = C32(a1.k, a1.m); t2[i] = C32(haze, snow); t3[i] = C32(a2.k, a2.m * 0.5f); t4[i] = C32(a3.k, a3.m * 0.5f); t6[i] = C32(spark, 1f);
            }
        for (int v = 0; v < TH / 2; v++)
            for (int u = 0; u < TW / 2; u++)
            {
                float x = -HX + (u + 0.5f) / (TW / 2) * 2 * HX, z = -HZ + (v + 0.5f) / (TH / 2) * 2 * HZ; var s = At(x, z);
                dist[v * (TW / 2) + u] = new Color(s.aw, s.a, s.coast, 0);
            }
        var dTex = new Texture2D(TW / 2, TH / 2, TextureFormat.RGBAHalf, false, true); dTex.SetPixels(dist); dTex.Apply(false);
        dTex = SaveData("March_Distance", dTex);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "March_Compose.mat");
        var sh = Shader.Find("Hidden/Gravemarch/MarchLandCompose");
        if (!mat) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, Dir + "March_Compose.mat"); }
        mat.shader = sh;
        mat.SetTexture("_T1", SaveLayer("March_T1_Frontier", t1, true)); t1 = null;
        mat.SetTexture("_T2", SaveLayer("March_T2_Haze", t2, true)); t2 = null;
        mat.SetTexture("_T3", SaveLayer("March_T3_Ink", t3, true)); t3 = null;
        mat.SetTexture("_T4", SaveLayer("March_T4_Hide", t4, true)); t4 = null;
        mat.SetTexture("_T6", SaveLayer("March_T6_Sparks", t6, false)); t6 = null;
        mat.SetTexture("_D", dTex);
        for (int k = 0; k < 6; k++) { mat.SetTexture("_W" + k, wTex[k]); mat.SetTexture("_S" + k, sTex[k]); }
        mat.SetFloat("_LinePx", LinePx);
        // one layer per field: its colour wherever a territory that can hold it reaches
        var col = new Color32[n]; var emi = new Color32[n];
        for (int f = 1; f < MarchLand.FieldCount; f++)
        {
            var field = (Field)f; bool glows = field is Field.Scorch or Field.Cinder or Field.Cinderwick or Field.Ring;
            var owners = terrs.Where(t => MarchLand.Pool(t.region).Contains(field)).Select(t => t.index).ToArray();
            for (int v = 0; v < TH; v++)
                for (int u = 0; u < TW; u++)
                {
                    float x = -HX + (u + 0.5f) / TW * 2 * HX, z = -HZ + (v + 0.5f) / TH * 2 * HZ; int i = v * TW + u;
                    float w = 0, strongest = 0; Vector3 centre = default;
                    foreach (int o in owners)
                    {
                        float weight = Sm(W[o], x, z);
                        w += weight;
                        if (weight > strongest) { strongest = weight; centre = terrs[o].pos; }
                    }
                    if (w < 0.002f) { col[i] = new Color32(0, 0, 0, 255); emi[i] = col[i]; continue; }
                    col[i] = C32(FieldColor(field, x, z, centre, out var fe), 1f); emi[i] = C32(fe, 1f);
                }
            mat.SetTexture("_F" + f, SaveLayer("March_Field_" + field, col, false));
            if (glows) mat.SetTexture("_E" + f, SaveLayer("March_Glow_" + field, emi, false));
        }
        EditorUtility.SetDirty(mat);
        land.compose = mat; land.textureWidth = TW; land.textureHeight = TH;

        const float step = 0.2f; int nx = Mathf.RoundToInt(2 * HX / step), nz = Mathf.RoundToInt(2 * HZ / step);
        var verts = new Vector3[(nx + 1) * (nz + 1)]; var uv = new Vector2[verts.Length]; var tris = new int[nx * nz * 6];
        for (int j = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++)
            { float x = -HX + i * step, z = -HZ + j * step; verts[j * (nx + 1) + i] = new Vector3(x, GroundY(x, z), z); uv[j * (nx + 1) + i] = new Vector2((float)i / nx, (float)j / nz); }
        int q = 0;
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++) { int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, e = c + 1; tris[q++] = a; tris[q++] = c; tris[q++] = b; tris[q++] = b; tris[q++] = c; tris[q++] = e; }
        var mesh = new Mesh { indexFormat = IndexFormat.UInt32, vertices = verts, uv = uv, triangles = tris }; mesh.RecalculateNormals(); mesh.RecalculateBounds();
        SaveMeshM("March_HideMesh", mesh);
        var go = new GameObject("Hide"); go.transform.SetParent(root, false);
        land.hideRelief = go.AddComponent<MeshFilter>();
        land.hideRelief.sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        // the albedo and emission maps are the composed targets (MarchLand.Compose, through a property block)
        mr.sharedMaterial = MLit("March_Hide", Color.white, 0.3f, Color.white, 1.6f);
        land.hide = mr;
    }

    static float RegionW(float x, float z, System.Func<Region, bool> which)
    {
        float w = 0; foreach (var t in terrs) if (which(t.region)) w += Sm(W[t.index], x, z); return w;
    }

    static void Decompose(float x, float z, out Aff a1, out Color haze, out float snow, out Color spark, out Aff a2, out Aff a3)
    {
        a1 = new Aff { m = 0, k = Color.black }; a2 = Aff.Id; a3 = Aff.Id; haze = Color.black; snow = 0; spark = Color.black;
        float n1 = N(x, z, 0.5f, 11, 3), n3 = N(x, z, 5f, 5, 5), n5 = N(x, z, 0.9f, 33, 70);
        Color leather = Color.Lerp(Hex("362416"), Hex("523A24"), n1) * (0.86f + 0.28f * n3);
        var s = At(x, z);
        if (s.land)
        {
            a1 = Aff.Id;
            // Domain mixes: the frontier where the undead half meets the demon half is scorched; Frost snow thickens toward the Keep
            float dW = Mathf.Clamp01(RegionW(x, z, Demon)), fW = Mathf.Clamp01(RegionW(x, z, Frosty));
            float front = Mathf.Clamp01(4f * dW * (1f - dW));
            a1.Lerp(Hex("160E0A"), front * 0.55f);
            float sp = SS(0.7f, 0.78f, N(x, z, 3.3f, 12, 61)) * front;
            a1.Lerp(Hex("FF7A2A"), sp * 0.6f); spark = Hex("FF7A2A") * sp * 0.6f;
            snow = fW * Mathf.Lerp(0.6f, 1f, SS(3.8f, 8.2f, s.a)) * SS(0.22f, 0.5f, N(x, z, 0.8f, 5, 15) + SS(4.5f, 8.5f, s.a) * 0.5f);
            var snowC = Color.Lerp(Color.Lerp(Hex("62788E"), Hex("A2AEBA"), SS(0.3f, 0.6f, N(x, z, 2.4f, 7, 7))), Hex("E2E8EA"), SS(0.7f, 0.85f, N(x, z, 5.5f, 2, 9)) * 0.8f);
            a1.Lerp(snowC, snow * 0.85f);
            // lines not yet reached: the land shows through a warm leather haze (the state decides how much)
            haze = Color.Lerp(leather, Hex("7A5C42"), SS(0.45f, 0.8f, n5) * 0.3f);
            a2.Mul(Mathf.Lerp(0.8f, 1f, SS(0f, 22f, s.coast)));
            // the river, fed by the fen, across the ford to the sea
            float rd = RiverD(s.a + (N(x, z, 1.4f, 8, 8) - 0.5f) * 0.03f, s.c + (N(x, z, 1.4f, 9, 1) - 0.5f) * 10f, out float along);
            float rw = Mathf.Lerp(4f, 11f, along);
            a2.Lerp(Hex("6E5A3E"), (1f - SS(rw + 1f, rw + 4f, rd)) * 0.6f);
            a2.Lerp(Gilt * 0.75f, (1f - SS(rw - 0.2f, rw + 0.8f, rd)) * SS(rw - 2.5f, rw - 0.5f, rd) * 0.6f);
            a2.Lerp(Color.Lerp(Hex("174A52"), Hex("22626A"), N(x, z, 2f, 1, 1)), 1f - SS(rw - 1.5f, rw - 0.3f, rd));
            a2.Mul(0.9f + 0.2f * N(x, z, 2.3f, 61, 3));                                        // mottling
            a2.Mul(0.93f + 0.14f * N(x, z, 16f, 8, 40));                                       // grain
            // fine ink hatching just inside every border and the coast
            float hatchK = Mathf.Round(Mathf.Repeat((x + z) * 7.5f, 1f));
            float nearEdge = Mathf.Min(s.e, s.coast);
            a2.LerpSelf(0.55f, Color.black, hatchK * (1f - SS(3f, 9f, nearEdge)) * SS(1.5f, 3f, nearEdge) * 0.45f);
            // the borders: thin burnt ink with a gold hairline, drawn over the land
            a2.Lerp(Burnt, (1f - SS(1.3f, 2.8f, s.e)) * 0.82f);
            a2.Lerp(Gilt * 0.9f, (1f - SS(0.35f, 1.0f, s.e)) * 0.6f);
        }
        else
        {
            Color col;
            if (s.cw > 0)
            {
                // mountains: dark cool rock, shaded relief (light from the west, as the key), snow on the high peaks near Frost
                float d = -s.coast; const float e = 0.12f;
                float h0 = MountainH(x, z, d), hx = MountainH(x + e, z, d), hz = MountainH(x, z + e, d);
                var nrm = new Vector3(-(hx - h0) / e, 1f, -(hz - h0) / e).normalized;
                float lit = Mathf.Clamp01(Vector3.Dot(nrm, new Vector3(-0.62f, 0.62f, -0.2f).normalized));
                col = Color.Lerp(Hex("1C2238"), Hex("34405E"), N(x, z, 1.3f, 2, 2)) * (0.88f + 0.24f * n3);
                col = Color.Lerp(col, Hex("4A5672"), SS(0.55f, 0.95f, Crest(x, z)) * 0.35f);
                col = Color.Lerp(Hex("080C1A"), col * 1.3f, Mathf.Lerp(0.1f, 1f, lit * lit * (3f - 2f * lit)));   // deeper shade: the relief carries the mountains
                col *= Mathf.Lerp(0.7f, 1.05f, SS(0.35f, 1.1f, h0));                                         // valleys darker than the ridges
                float cap = SS(1.15f, 1.5f, h0) * SS(3.0f, 5.5f, s.a);
                col = Color.Lerp(col, Color.Lerp(Hex("5A6C8A"), Hex("D6DEE4"), lit), cap * 0.9f);
                float hatch = Mathf.Round(Mathf.Repeat((x - z) * 6f, 1f));
                col = Color.Lerp(col, col * 0.6f, hatch * 0.35f * (1f - lit) * SS(0.5f, 0.9f, h0 - 0.3f));
                col = Color.Lerp(col, Gilt * 0.6f, (1f - SS(0.3f, 0.5f, Mathf.Abs(Crest(x, z) - 0.97f) * 20f)) * 0.12f * SS(0.7f, 1.1f, h0));
            }
            else
            {
                // the sea: dark teal ink with a faint swell
                float d = -s.coast;
                col = Color.Lerp(Hex("0A3442"), Hex("0E4A58"), N(x, z, 0.6f, 4, 44)) * (0.9f + 0.2f * n3);
                float swell = Mathf.Abs(Mathf.Repeat(z * 1.4f + Mathf.Sin(x * 0.8f) * 0.35f, 1f) - 0.5f);
                col = Color.Lerp(col, col * 0.72f, (1f - SS(0.02f, 0.06f, swell)) * SS(30f, 80f, d) * 0.6f);
                col = Color.Lerp(col, Hex("071E26"), (1f - SS(4f, 26f, d)) * SS(1f, 5f, d) * 0.55f);   // darker shallows
                foreach (float k in new[] { 8f, 15f, 23f })                                               // inked contour lines off the coast
                    col = Color.Lerp(col, Hex("3E7A78"), (1f - SS(0.35f, 1.1f, Mathf.Abs(d - k - (N(x, z, 1.2f, 3, 3) - 0.5f) * 4f))) * 0.35f * (1f - k / 30f));
                col = Color.Lerp(col, Hex("A8C8B8"), (1f - SS(1.5f, 4f, d)) * 0.55f * SS(0.3f, 0.7f, N(x, z, 4f, 77, 7)));   // foam
            }
            // the coast: burnt ink and a gold hairline
            float dc = -s.coast;
            col = Color.Lerp(col, Burnt, (1f - SS(1.5f, 3.5f, dc)) * 0.9f);
            col = Color.Lerp(col, Gilt * 0.9f, (1f - SS(0.4f, 1.2f, dc)) * 0.7f);
            a2 = new Aff { m = 0f, k = col };
        }
        // aged leather: stains and creases across the whole hide
        float stain = SS(0.56f, 0.76f, N(x, z, 0.16f, 300, 200)) * 0.22f + SS(0.6f, 0.8f, N(x, z, 0.45f, 120, 80)) * 0.1f;
        a3.Mul(1f - stain);
        float crease = 1f - SS(0.002f, 0.006f, Mathf.Abs(N(x, z, 0.55f, 210, 33) - 0.5f));
        a3.LerpSelf(1.18f, Hex("0E0804"), crease * 0.35f);
        // the hide's own rim: dark, with a solid gold line (no dashes)
        float rim = Mathf.Min(HX - Mathf.Abs(x), HZ - Mathf.Abs(z));
        a3.Lerp(Hex("1A0A08"), 1f - SS(0.5f, 0.9f, rim));
        a3.Lerp(Gilt * 0.8f, (1f - SS(0f, 0.04f, Mathf.Abs(rim - 0.7f))) * 0.7f);
    }

    // ------------------------------------------------------------------ miniatures

    static GameObject OneLod(GameObject go)
    {
        if (!go) return go;
        foreach (var lg in go.GetComponentsInChildren<LODGroup>())
        {
            var lods = lg.GetLODs(); if (lods.Length == 0) { Object.DestroyImmediate(lg); continue; }
            int keepI = lods.Length >= 3 ? lods.Length - 2 : 0;
            var keep = new HashSet<Renderer>(lods[keepI].renderers); var all = lg.GetComponentsInChildren<Renderer>();
            Object.DestroyImmediate(lg);
            foreach (var r in all) if (r && !keep.Contains(r)) Object.DestroyImmediate(r.gameObject == go ? (Object)r : r.gameObject);
            foreach (var r in keep) if (r) { r.enabled = true; r.gameObject.SetActive(true); }
        }
        return go;
    }

    static float KS = 1f;
    static Transform into;                       // where the miniatures being placed go (a territory's dressing for one field)
    static List<Light> lamps; static List<float> powers;

    static GameObject Mini(string path, Vector3 p, float yaw = 0, float scale = 0.14f, float sink = 0.02f, bool shadow = true, float tilt = 0) =>
        OneLod(Put(path, into, new Vector3(p.x, GroundY(p.x, p.z) - sink, p.z), yaw, scale * KS, shadow, false, 1f, tilt));

    static GameObject MiniH(string path, Vector3 p, float height, float yaw = 0, float sink = 0.03f)
    { var go = OneLod(Put(path, into, new Vector3(p.x, GroundY(p.x, p.z) - sink, p.z), yaw, 1f)); FitHeight(go, height * KS); return go; }

    static void MiniTower(float x, float z, int levels, float s, bool cap = true)
    {
        s *= KS;
        float w = 5f * s; float y0 = GroundY(x, z) - 0.05f;
        (Vector3 off, float yaw)[] sides = { (new Vector3(0, 0, -w / 2), 0), (new Vector3(0, 0, w / 2), 180), (new Vector3(w / 2, 0, 0), 90), (new Vector3(-w / 2, 0, 0), -90) };
        foreach (var (off, yaw) in sides)
        {
            for (int l = 0; l < levels; l++)
                Put(DFO + "Buildings/" + (l == levels - 1 ? "SM_Bld_Wall_L_02" : Pick("SM_Bld_Wall_L_01", "SM_Bld_Wall_L_03")), into, new Vector3(x, y0 + l * 6f * s, z) + off, yaw, s);
            Put(DFO + "Buildings/SM_Bld_Battlements_01", into, new Vector3(x, y0 + levels * 6f * s - 0.6f * s, z) + off * 1.02f, yaw, s);
        }
        if (cap) Put(DFA + "Building/SM_Bld_Roof_Cap_Large_01", into, new Vector3(x, y0 + levels * 6f * s - 0.2f * s, z), 0, w * 0.98f / 3.9f);
    }

    static void MiniWall(Vector2 a, Vector2 b, float s)
    {
        s *= KS;
        float l = (b - a).magnitude; float w = 5f * s; int count = Mathf.Max(1, Mathf.RoundToInt(l / w)); float stretch = l / (count * w);
        var dir = (b - a).normalized; float yaw = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;
        for (int i = 0; i < count; i++)
        {
            var c = a + dir * (i + 0.5f) * (l / count); float y0 = GroundY(c.x, c.y) - 0.08f;
            Put(DFO + "Buildings/" + Pick("SM_Bld_Wall_L_01", "SM_Bld_Wall_L_03", "SM_Bld_Wall_L_02"), into, new Vector3(c.x, y0, c.y), yaw, s, true, false, stretch);
            Put(DFO + "Buildings/SM_Bld_Battlements_01", into, new Vector3(c.x, y0 + 6f * s - 0.6f * s, c.y), yaw, s, true, false, stretch);
        }
    }

    static GameObject Ember(Vector3 pos, Color c, float radius, float power = 6f, Transform parent = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = "Ember"; Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent ? parent : into ? into : tFx, false); go.transform.position = pos; go.transform.localScale = new Vector3(radius * 1.5f, radius * 2.4f, radius * 1.5f);
        var r = go.GetComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        r.sharedMaterial = MLit("March_Ember_" + ColorUtility.ToHtmlStringRGB(c), c, 0f, c, power);
        return go;
    }

    /// One lamp of a territory's dressing. Its power is for state 1; MarchLand scales it by the territory's state
    /// (choice 1.7, fought 0.75, held 0.5, ahead 0.18) at run time, as the round-5 still did.
    static void Lamp(string name, Vector3 p, float y, Color c, float range, float intensity, float ember = 0f)
    {
        var q = new Vector3(p.x, GroundY(p.x, p.z) + y, p.z);
        var l = PointLight(into, "Light_" + name, q, c, range, intensity, false);
        lamps.Add(l); powers.Add(intensity);
        if (ember > 0) Ember(q - Vector3.up * 0.15f, c, ember);
    }

    static Vector3 Off(Vector3 c, float dx, float dz) => new Vector3(c.x + dx, 0, c.z + dz);

    /// Every territory gets the landmark (and its lamps) of every field it can be dealt, each in its own group; the
    /// standards (yours, the Lord's) are shared by all of them.
    static MarchLand.Spot Dress(Terr t)
    {
        var tGroup = Group(tMinis, $"L{t.line}_S{t.slot}_{t.region}");
        var spot = new MarchLand.Spot { line = t.line, slot = t.slot, region = t.region, pos = t.pos };
        var list = new List<MarchLand.Dressing>();
        foreach (var f in MarchLand.Pool(t.region))
        {
            into = Group(tGroup, f.ToString()); lamps = new List<Light>(); powers = new List<float>();
            Kit(t, f);
            list.Add(new MarchLand.Dressing { field = f, root = into.gameObject, lamps = lamps.ToArray(), power = powers.ToArray() });
        }
        spot.dressings = list.ToArray();
        // standards: ours (dark) on the land we fought for; the Lords' on the Lord lines until they fall
        into = tGroup; KS = 1f; float m = (t.line + t.slot) % 2 == 0 ? 1f : -1f;
        var fc = t.line == 8 ? Off(t.pos, -1.2f, -1.6f) : Off(t.pos, -2.05f * m, 1.6f);
        if (t.line >= 1 && t.line <= 8) spot.heroFlag = MiniH(DFA + "Props/SM_Prop_Flag_Hero_01", fc, 3.0f, 180);
        if (t.line is 3 or 6 or 8) spot.lordFlag = MiniH(DFA + "Props/SM_Prop_Flag_Dark_01", fc, 3.3f, 180);
        spot.socket = t.pos + new Vector3(0.2f, 0, -1.6f);
        into = null;
        return spot;
    }

    /// One small landmark per territory from the field's kit, plus its lamps (brief section 3).
    static void Kit(Terr t, Field field)
    {
        KS = field == Field.Keep ? 1.05f : field == Field.Gallows ? 1.9f : 1.55f;
        var c = t.pos;
        float m = (t.line + t.slot) % 2 == 0 ? 1f : -1f;   // mirror every other kit
        const float S = 1.55f;
        Vector3 P(float dx, float dz) => Off(c, dx * m * S, dz * S);
        switch (field)
        {
            case Field.Camp:
                Mini(DFO + "Props/SM_Prop_Tent_01", P(-1.2f, 0.6f), 15, 0.15f); Mini(DFO + "Props/SM_Prop_Tent_03", P(1.0f, 0.9f), -30, 0.15f);
                Mini(DFO + "Props/SM_Prop_Tent_02", P(-1.0f, -0.9f), 200, 0.17f); Mini(DFO + "Props/SM_Prop_Tent_01", P(1.3f, -0.7f), 140, 0.14f);
                Mini(DFA + "Props/SM_Prop_Flag_Dark_01", P(0.1f, 1.3f), 180, 0.3f);
                Lamp("CampFire", P(0.1f, 0f), 0.3f, Torch, MarchLand.CampFireRange, MarchLand.CampFirePower, MarchLand.CampEmberRadius);
                break;
            case Field.Harrow:
                Mini(DFA + "Building/SM_Bld_Gates_Cemetary_01", P(-0.2f, -0.2f), 0, 0.2f);
                for (int i = 0; i < 7; i++)
                    Mini(DFA + "Props/" + Pick("SM_Prop_Tomb_Stone_01", "SM_Prop_Tomb_Stone_02", "SM_Prop_Tomb_Stone_03", "SM_Prop_Tomb_Stone_04"), P(R(-1.3f, 1.3f), R(0.35f, 1.4f)), 180 + R(-20, 20), 0.26f, 0.02f, false, R(-8, 8));
                MiniH(DFA + "Environment/SM_Env_Tree_Dead_02", P(1.5f, -0.6f), 1.2f, R(0, 360));
                Mini(DFA + "Props/SM_Prop_Tomb_01", P(-1.2f, -0.8f), 200, 0.26f);
                Lamp("Harrow", P(-1.3f, -0.9f), 0.9f, Wight, 3.6f, 3.2f);
                break;
            case Field.Terrace:
                MiniTower(P(-0.6f, 0.5f).x, P(-0.6f, 0.5f).z, 3, 0.13f);
                MiniWall(new Vector2(P(-0.1f, 0.5f).x, P(0, 0.5f).z), new Vector2(P(1.6f, 0.5f).x, P(0, 0.5f).z), 0.13f);
                if (t.line < 7) Mini(DFO + "Props/SM_Prop_Brazier_02", P(0.9f, -0.5f), 180, 0.22f);
                Lamp("Terrace", P(0.9f, -0.5f), 0.7f, Gold, 3.8f, 6f, 0.08f);
                break;
            case Field.Gallows:
                Mini(DFA + "Props/SM_Prop_Gallows_01", P(-0.5f, 0.2f), 20 * m, 0.16f);
                Mini(DFA + "Props/SM_Prop_Gibbet_01", P(0.9f, 0.6f), -10, 0.2f);
                MiniH("Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Tree_Dead_Windswept_01", P(1.1f, -0.8f), 1.3f, 60 * m);
                Lamp("Gallows", P(0.2f, -0.4f), 0.9f, Hex("A8C4DC"), 3.2f, 3.2f);
                break;
            case Field.Scorch:
                MiniH("Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Hell_Bone_Hand_L_01", P(-0.8f, 0.3f), 1.0f, 160);
                MiniH("Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Hell_Bone_Hand_R_01", P(0.8f, 0.4f), 1.0f, 200);
                MiniH("Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Lava_Line_01", P(0.1f, -0.7f), 0.12f, 30);
                MiniH("Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Hell_Obelisk_01", P(-0.1f, 1.0f), 1.0f, 0);
                Lamp("Scorch", P(0f, -0.3f), 0.6f, Hex("FF8A3A"), 4f, 7f, 0.07f);
                break;
            case Field.Cinder when t.line == 7:
                MiniH("Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Hell_Obelisk_02", P(-1.0f, 0.7f), 1.3f, 0);
                MiniH("Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Hell_Obelisk_04", P(-0.4f, 1.1f), 0.9f, 40);
                MiniH("Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Hell_Bone_Hand_R_01", P(1.0f, 0.5f), 0.9f, 200);
                Mini(DFA + "Building/SM_Bld_Ruin_02", P(0.3f, -0.4f), 60, 0.15f);
                for (int i = 0; i < 4; i++) MiniH(DFA + "Environment/SM_Env_Basalt_0" + (2 + i), P(R(-1.2f, 1.2f), R(-1.0f, -0.3f)), R(0.3f, 0.5f), R(0, 360));
                Lamp("SlagForge", P(0.3f, -0.4f), 0.7f, Hex("FF8A3A"), 3.4f, 5f, 0.08f);
                break;
            case Field.Cinder:
                MiniTower(P(-1.1f, 0.6f).x, P(-1.1f, 0.6f).z, 2, 0.13f); MiniTower(P(1.1f, 0.6f).x, P(1.1f, 0.6f).z, 2, 0.13f);
                Mini(DFO + "Props/SM_Prop_Throne_01", P(0f, 0.1f), 180, 0.36f);
                MiniH(DFA + "Environment/SM_Env_Basalt_01", P(1.3f, -0.7f), 0.6f, 40);
                MiniH("Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Dwarf_Lava_Wheel_01", P(0.2f, -0.9f), 0.8f, 0);
                Lamp("Cinder", P(0f, -0.5f), 1.0f, Hex("FF8A3A"), 6f, 11f, 0.08f); Lamp("CinderPool", P(0.2f, 0.4f), 1.4f, Gold, 4f, 5f); Lamp("CinderGold", P(-1.1f, 0.6f), 2.1f, Gold, 3f, 4f, 0.07f);
                break;
            case Field.Fen:
                MiniH(SWE + "SM_Env_Tree_Swamp_01", P(-1.1f, 0.6f), 1.5f, R(0, 360)); MiniH(SWE + "SM_Env_Tree_Mangrove_01", P(1.2f, 0.9f), 1.3f, R(0, 360));
                MiniH(SWE + "SM_Bld_Shack_Swamp_01", P(0.3f, -0.2f), 0.8f, 120 * m);
                MiniH(SWP + "SM_Prop_Swamp_Lantern_01", P(-0.6f, -0.9f), 0.5f, 0);
                Lamp("Fen", P(-0.6f, -0.9f), 0.6f, Gold, 3.2f, 4f, 0.05f); Lamp("FenWater", P(0.6f, -0.6f), 0.8f, Hex("3AA6A0"), 3.6f, 3f);
                break;
            case Field.Ford:
                if (t.line == 4)
                {
                    // the broken bridge across the river
                    var a0 = LandPoint(4.12f, 240f); var a1 = LandPoint(3.98f, 160f); var mid = (a0 + a1) * 0.5f; var d = new Vector2(a1.x - a0.x, a1.z - a0.z).normalized; var pp = new Vector2(-d.y, d.x);
                    OneLod(Put(DFO + "Buildings/SM_Bld_Bridge_L_Broken_01", into, new Vector3(mid.x, GroundY(mid.x, mid.z) - 0.12f, mid.z), Mathf.Atan2(-pp.y, pp.x) * Mathf.Rad2Deg, 0.14f * KS));
                    Lamp("FordLantern", Off(mid, 0.9f, 0.5f), 0.6f, Gold, 3f, 2.5f, 0.05f);
                }
                else
                {
                    for (int i = 0; i < 4; i++) Mini(DFA + "Environment/" + Pick("SM_Env_Rock_01", "SM_Env_Rock_02", "SM_Env_Rocks_Small_01"), P(R(-1.2f, 1.2f), R(-0.8f, 0.8f)), R(0, 360), 0.22f, 0.03f);
                    MiniH(SWP + "SM_Prop_Swamp_Lantern_01", P(0.4f, 0.2f), 0.5f, 0);
                    Lamp("Ford", P(0.4f, 0.2f), 0.6f, Gold, 3.2f, 4f, 0.05f);
                }
                break;
            case Field.Gate:
                MiniH("Assets/Synty/PolygonDungeonRealms/Prefabs/Buildings/SM_Bld_Camp_Tent_01", P(-0.9f, 0.6f), 1.0f, 20);
                MiniH("Assets/Synty/PolygonDungeonRealms/Prefabs/Buildings/SM_Bld_Camp_Tent_03", P(0.9f, 0.8f), 1.0f, -30);
                Mini(DFO + "Props/SM_Prop_Ballista_01", P(0.2f, -0.7f), 200, 0.2f);
                Lamp("GateFire", P(-0.3f, -0.2f), 0.35f, Torch, 3.6f, 6f, 0.08f);
                break;
            case Field.Vesper:
                Mini(DFA + "Building/SM_Bld_Wall_Window_Tall_03", P(-0.75f, 0.6f), 0, 0.2f); Mini(DFA + "Building/SM_Bld_Wall_Window_Tall_03", P(-0.05f, 0.6f), 0, 0.2f); Mini(DFA + "Building/SM_Bld_Wall_Window_Tall_03", P(0.65f, 0.6f), 0, 0.2f);
                for (int i = 0; i < 4; i++) Mini(SWP + "SM_Prop_Tombstone_0" + (1 + i), P(R(-1.2f, 1.2f), R(-1.2f, -0.3f)), 180 + R(-20, 20), 0.22f, 0.02f, false);
                Lamp("Abbey", P(-0.3f, 0.2f), 1.0f, Hex("C8CCB0"), 3.2f, 3.2f);
                break;
            case Field.Rime:
                MiniTower(P(-0.4f, 0.5f).x, P(-0.4f, 0.5f).z, 3, 0.13f);
                Mini(DFO + "Props/SM_Prop_Brazier_02", P(0.8f, -0.4f), 180, 0.22f);
                Lamp("RimeBrazier", P(0.8f, -0.4f), 0.7f, Gold, 3.2f, 5f, 0.07f); Lamp("RimeIce", P(-0.4f, -0.3f), 1.2f, Hex("8FC4FF"), 3.2f, 1.6f);
                break;
            case Field.Cinderwick:
                if (t.line == 3)
                {
                    Mini(DFA + "Building/SM_Bld_Ruin_02", P(-0.8f, 0.6f), 150, 0.18f);
                    Mini(DFO + "Props/SM_Prop_Corpse_Spike_01", P(0.9f, 0.7f), 0, 0.3f); Mini(DFO + "Props/SM_Prop_Corpse_Spike_01", P(1.3f, -0.3f), 90, 0.3f);
                    Lamp("Witch", P(0.1f, -0.4f), 0.7f, Witch, 4.5f, 8f, 0.1f);
                }
                else if (t.line == 4)
                {
                    Mini(DFA + "Building/SM_Bld_Wall_Ruin_04", P(-0.9f, 0.5f), 20, 0.2f); Mini(DFA + "Building/SM_Bld_Ruin_01", P(0.9f, 0.6f), 200, 0.16f);
                    Mini(DFA + "Props/SM_Prop_Pyre_02", P(0.1f, -0.6f), 0, 0.2f);
                    Lamp("Forge", P(0.1f, -0.6f), 0.7f, Hex("FF7A2A"), 3.6f, 6f, 0.1f); Lamp("Witch", P(-0.9f, -0.2f), 0.8f, Witch, 3.4f, 5f);
                }
                else
                {
                    Mini(DFA + "Building/SM_Bld_Ruin_01", P(-0.9f, 0.6f), 170, 0.17f); Mini(DFA + "Building/SM_Bld_Ruin_02", P(1.0f, 0.5f), 30, 0.17f);
                    Mini(DFA + "Props/SM_Prop_Pyre_01", P(0.1f, -0.6f), 0, 0.16f);
                    Lamp("Forge", P(0.1f, -0.6f), 0.8f, Hex("FF7A2A"), 4f, 6f, 0.1f); Lamp("Witch", P(-0.2f, 0.2f), 0.9f, Witch, 3.6f, 5f);
                }
                break;
            case Field.Ring:
            {
                // Stand the ring on edge and cant its face toward the high map camera.
                const float archZ = 1.17f;
                float footSink = 0.04f - MarchLand.RingRelief(MarchLand.RingRadius(0f, archZ));
                var arch = Mini(ArenaDemon.DRE + "SM_Env_Hell_Ring_01", Off(c, 0f, archZ), 0f, 0.14f, footSink, true, 110f);
                FitHeight(arch, 3.40f);
                foreach (float side in new[] { -1f, 1f })
                {
                    Mini(ArenaDemon.DRE + "SM_Env_Hell_Chains_04", Off(c, side * 1.42f, 0.88f),
                        side * 39f, 0.14f, 0.01f, true, 42f);
                    MiniH(ArenaDemon.DRE + "SM_Env_Rock_Cliff_Cut_01", Off(c, side * 1.82f, 0.12f), 0.35f, side * 90f);
                    for (int i = 0; i < 4; i++)
                    {
                        float angle = (-63f + i * 41f + side * (i % 2 == 0 ? 6f : -4f)) * Mathf.Deg2Rad;
                        float radius = 1.92f + 0.07f * (i % 3);
                        var post = Off(c, side * Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
                        MiniH(ArenaDemon.DRP + "SM_Prop_Hell_Pillar_01", post, 0.63f + 0.10f * (i % 3), side * (17f + i * 33f));
                    }
                }
                Lamp("RingEmbers", Off(c, 0f, -0.33f), 0.34f, RingEmber, 2.4f, 2.4f);
                Lamp("RingEdge", Off(c, -1.32f, 0.36f), 2.45f, Hex("8EBFB4"), 3.6f, 4.2f);
                break;
            }
            case Field.Thornwald:
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    float stagger = side * 0.15f;
                    for (int i = 0; i < 6; i++)
                    {
                        float z = -1.82f + i * 0.70f + stagger;
                        float x = ThornRide(z) + side * (0.78f + 0.15f * (i % 2));
                        MiniH(ArenaDemon.DRE + "SM_Env_Bramble_0" + (1 + i % 3), Off(c, x, z),
                            0.67f + 0.09f * (i % 3), side * (30f + 49f * i));
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        float z = -1.46f + i * 1.53f + stagger;
                        float x = ThornRide(z) + side * (1.42f + 0.17f * (i % 2));
                        string tree = i == 1
                            ? ArenaDemon.DRE + "SM_Env_Tree_Dead_Windswept_01"
                            : ArenaDemon.Env + "SM_Env_Tree_Dead_0" + (1 + i + (side > 0f ? 1 : 0));
                        MiniH(tree, Off(c, x, z), 1.39f + 0.21f * i, side * (47f + 42f * i));
                    }
                    float lanternZ = side * 0.96f;
                    var lantern = Off(c, ThornRide(lanternZ) + side * 0.48f, lanternZ);
                    MiniH(ArenaDemon.DRP + "SM_Prop_Camp_Lantern_01", lantern, 0.24f, side * 75f);
                    Lamp("RideLantern", lantern, 0.32f, RideAmber, 2.4f, 5f, 0.038f);
                }
                break;
            }
            case Field.Ironmaw:
            {
                MiniH(ArenaDemon.FProps + "SM_Prop_Crane_01", Off(c, 0.33f, 1.17f), 1.97f, 148f);
                var beam = Mini(ArenaDemon.DRP + "SM_Prop_Steel_Beam_01", Off(c, 0f, 0.22f), 0f, 0.34f);
                const float beamHeight = 1.58f;
                if (beam)
                {
                    var bounds = BoundsOf(beam);
                    beam.transform.localScale *= 2.75f / bounds.size.x;
                    beam.transform.position += Vector3.up * (GroundY(c.x, c.z + 0.22f) + beamHeight - BoundsOf(beam).min.y);
                }
                foreach (float side in new[] { -1f, 1f })
                {
                    const float cageHeight = 1.04f, cageLift = 0.14f;
                    var cage = Off(c, side * 0.96f, 0.22f);
                    MiniH(ArenaDemon.FProps + "SM_Prop_Cage_01", cage, cageHeight / KS, side * 18f, -cageLift);
                    MiniH(ArenaDemon.DRP + "SM_Prop_Dwarf_Chain_01", cage, (beamHeight - cageHeight - cageLift) / KS,
                        side * 24f, -(cageHeight + cageLift));
                    MiniH(ArenaDemon.DRE + "SM_Env_Ore_Pile_01", Off(c, side * 1.55f, -0.95f), 0.12f, side * 80f);
                    Lamp("YardLantern", Off(c, side * 1.34f, -0.42f), 0.4f, Brass, 1.1f, 3f, 0.045f);
                }
                Lamp("IronFill", Off(c, -0.26f, -0.64f), 1.6f, Hex("C9A46A"), 0.7f, 4f);
                break;
            }
            case Field.Keep:
            {
                float ks = 0.17f, wz = c.z - 2.3f; float k = KS;
                var gate = Put(DFO + "Buildings/SM_Bld_Wall_L_Gate_02", into, new Vector3(c.x, GroundY(c.x, wz) - 0.06f, wz), 180, ks * KS);
                float gh = gate ? BoundsOf(gate).extents.x : 1.3f;
                MiniTower(c.x - gh - 0.45f * k, wz + 0.35f * k, 3, ks); MiniTower(c.x + gh + 0.45f * k, wz + 0.35f * k, 3, ks);
                MiniWall(new Vector2(c.x - gh - 2.6f * k, wz), new Vector2(c.x - gh - 0.95f * k, wz), ks); MiniWall(new Vector2(c.x + gh + 0.95f * k, wz), new Vector2(c.x + gh + 2.6f * k, wz), ks);
                MiniTower(c.x, wz + 1.6f * k, 4, 0.26f); MiniTower(c.x - 1.9f * k, wz + 1.4f * k, 3, 0.19f); MiniTower(c.x + 1.9f * k, wz + 1.4f * k, 3, 0.19f);
                Lamp("KeepThroat", new Vector3(c.x, 0, wz + 0.3f), 0.7f, Wight, 4.5f, 10f); Lamp("KeepCrown", new Vector3(c.x, 0, wz + 1.6f * k), 6.6f, Wight, 9f, 24f, 0.3f);
                Lamp("KeepFace", new Vector3(c.x, 0, wz - 1.2f), 2.2f, WightDeep, 7f, 10f);
                Beam(new Vector3(c.x, GroundY(c.x, wz) + 6.0f, wz + 1.6f * k), 3.2f, 30f);
                break;
            }
        }
    }

    /// The Keep's green beam: the three crossed cards of WorldKit.Wightlight, using its existing material and mesh
    /// (loaded read-only, not rebuilt).
    static void Beam(Vector3 foot, float width, float height)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(GenDir + "World_Wightlight.mat"); var quad = AssetDatabase.LoadAssetAtPath<Mesh>(GenDir + "World_BeamCard.asset");
        if (!mat || !quad) { Debug.LogWarning("[MarchLand] Wightlight assets missing"); return; }
        var go = new GameObject("Wightlight"); go.transform.SetParent(into ? into : tFx, false); go.transform.position = foot;
        for (int i = 0; i < 3; i++)
        {
            var c = new GameObject("Card_" + i); c.transform.SetParent(go.transform, false); c.transform.localRotation = Quaternion.Euler(0, i * 60f, 0); c.transform.localScale = new Vector3(width, height, 1f);
            c.AddComponent<MeshFilter>().sharedMesh = quad; var mr = c.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
        }
    }

    /// The mountains are the painted, shaded relief of the hide itself; only the highest crests carry a few small
    /// Synty rocks (round 5 read the big range pieces and tall cliffs as boulder piles).
    static void Mountains()
    {
        into = Group(tMinis, "Peaks");
        int rocks = 0; var spots = new List<Vector2>();
        for (int i = 0; i < 40000 && rocks < 26; i++)
        {
            float x = R(-HX + 1.6f, HX - 1.6f), z = R(-HZ + 1.6f, HZ - 1.6f);
            var s = At(x, z); if (s.land || s.cw < 0) continue;
            float d = -s.coast; if (d < 80f) continue;
            var v = cam.WorldToViewportPoint(new Vector3(x, 0.3f, z)); float sx = v.x * 1920, sy = (1 - v.y) * 1080;
            if (sx < 380 && sy < 250) continue;                                   // the words
            if (sx < 20 || sx > 1900 || sy < 15 || sy > 1065) continue;
            float crest = Crest(x, z), h = MountainH(x, z, d); var p = new Vector2(x, z);
            if (crest < 0.93f || h < 1.35f || spots.Any(q => (q - p).sqrMagnitude < 2.2f * 2.2f)) continue;
            var c = Put(DFA + "Environment/" + Pick("SM_Env_Rock_Cliff_04", "SM_Env_Rock_Cliff_05", "SM_Env_Rock_Cliff_01"), into, new Vector3(x, h - 0.12f, z), R(0, 360), 1f);
            FitHeight(c, R(0.18f, 0.32f)); spots.Add(p); rocks++;
        }
        into = null;
        Debug.Log($"[MarchLand] mountains: {rocks} small peak rocks on the painted relief");
    }

    static void SnowFx()
    {
        foreach (var (a, c) in new[] { (6.5f, 150f), (8.2f, 120f), (4.8f, 180f) })
        {
            var p = LandPoint(a, c);
            Put("Assets/Synty/PolygonParticleFX/Prefabs/FX_Snow_01", tFx, p + Vector3.up * 2.5f, 0, 0.35f, false, true, 1f, 0f, false);
        }
    }

    /// Scatter by the territory each spot belongs to: one set per field that territory can be dealt, inside that
    /// field's dressing, so only the dealt field's props stand.
    static void Scatter(MarchLand.Spot[] spots)
    {
        string DT(int i) => i % 2 == 0 ? DFA + "Environment/SM_Env_Tree_Dead_0" + (1 + i % 4) : DFO + "Environment/SM_Env_Tree_Dead_0" + (1 + i % 2);
        string PINE = "Assets/Synty/PolygonGeneric/Prefabs/Environment/SM_Gen_Env_Tree_Pine_0";
        var taken = new List<Vector2>(); int placed = 0, props = 0;
        for (int i = 0; i < 20000 && placed < 760; i++)
        {
            float x = R(-HX + 1f, HX - 1f), z = R(-HZ + 1f, HZ - 1f);
            var s = At(x, z); if (!s.land || s.coast < 8f || s.e < 4f) continue;
            var p = new Vector2(x, z);
            if (terrs.Any(t => Vector2.Distance(p, new Vector2(t.pos.x, t.pos.z)) < (t.region == Region.Keep ? 5.5f : 2.6f))) continue;
            if (RiverD(s.a, s.c, out float al) < Mathf.Lerp(4f, 11f, al) + 6f) continue;
            if (taken.Any(q => (q - p).sqrMagnitude < 0.36f * 0.36f)) continue;
            int best = 0; float bw = 0; for (int k = 0; k < W.Length; k++) { float w = Sm(W[k], x, z); if (w > bw) { bw = w; best = k; } }
            var spot = spots[best]; float clump = N(x, z, 0.7f, 88, 19);
            var pos = new Vector3(x, 0, z); bool any = false;
            int n = rng.Next(100);
            foreach (var d in spot.dressings)
            {
                into = d.root.transform; GameObject go = null;
                switch (d.field)
                {
                    case Field.Harrow:
                        if (clump > 0.55f && n < 50) go = MiniH(n < 30 ? DT(n) : SWE + Pick("SM_Env_Tree_Mangrove_01", "SM_Env_Tree_Mangrove_02"), pos, R(0.5f, 0.85f), R(0, 360));
                        else if (n < 55) go = Mini(DFA + "Props/" + Pick("SM_Prop_Tomb_Stone_01", "SM_Prop_Tomb_Stone_02", "SM_Prop_Tomb_Stone_03", "SM_Prop_Tomb_Stone_04"), pos, 180 + R(-25, 25), 0.17f, 0.02f, false, R(-8, 8));
                        else if (n < 60) go = Mini(DFA + "Building/SM_Bld_Fence_Cemetary_02", pos, R(0, 360), 0.12f);
                        break;
                    case Field.Fen:
                        if (n < 60) go = MiniH(SWE + Pick("SM_Env_Tree_Mangrove_01", "SM_Env_Tree_Mangrove_02", "SM_Env_Tree_Mangrove_03"), pos, R(0.55f, 0.95f), R(0, 360));
                        else if (n < 66) go = MiniH(SWE + "SM_Bld_Shack_Ruins_01", pos, 0.4f, R(0, 360));
                        break;
                    case Field.Vesper:
                        if (n < 30) go = Mini(SWP + "SM_Prop_Tombstone_0" + (1 + n % 4), pos, 180 + R(-20, 20), 0.16f, 0.02f, false);
                        else if (clump > 0.55f && n < 60) go = MiniH(DT(n), pos, R(0.5f, 0.8f), R(0, 360));
                        else if (n < 64) go = Mini(DFA + "Building/" + Pick("SM_Bld_Wall_Ruin_01", "SM_Bld_Wall_Ruin_02"), pos, R(0, 360), 0.1f);
                        break;
                    case Field.Gallows:
                        if (clump > 0.5f && n < 45) go = MiniH("Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Tree_Dead_Windswept_01", pos, R(0.5f, 0.8f), R(0, 360));
                        else if (n < 55) go = Mini(DFA + "Environment/" + Pick("SM_Env_Rock_01", "SM_Env_Rock_02", "SM_Env_Rocks_Small_01"), pos, R(0, 360), R(0.12f, 0.2f), 0.03f);
                        else if (n < 59) go = MiniH(SWE + Pick("SM_Bld_Shack_Swamp_01", "SM_Bld_Shack_Ruins_01"), pos, 0.42f, R(0, 360));
                        break;
                    case Field.Ford: case Field.Gate: case Field.Rime: case Field.Terrace:
                        if (clump > 0.48f && n < 60) go = MiniH(PINE + (1 + n % 3), pos, R(0.6f, 1.0f), R(0, 360));
                        else if (n < 72) go = Mini(DFA + "Environment/" + Pick("SM_Env_Rock_01", "SM_Env_Rock_03", "SM_Env_Rocks_Small_01"), pos, R(0, 360), R(0.12f, 0.22f), 0.03f);
                        else if (d.field == Field.Terrace && n < 80) go = Mini(DFA + "Building/" + Pick("SM_Bld_Wall_Ruin_01", "SM_Bld_Wall_Ruin_02"), pos, R(0, 360), 0.11f);
                        else if (d.field == Field.Gate && n < 78) go = MiniH("Assets/Synty/PolygonDungeonRealms/Prefabs/Buildings/SM_Bld_Camp_Tent_0" + Pick("1", "3"), pos, 0.4f, R(0, 360));
                        break;
                    case Field.Cinderwick:
                        if (n < 25) go = MiniH(Pick("Assets/Synty/PolygonGeneric/Prefabs/Environment/SM_Gen_Env_Stump_01", "Assets/Synty/PolygonGeneric/Prefabs/Environment/SM_Gen_Env_Stump_02", "Assets/Synty/PolygonDungeonRealms/Prefabs/Generic/SM_Generic_TreeStump_01"), pos, R(0.15f, 0.25f), R(0, 360));
                        else if (n < 40) go = Mini(DFA + "Building/" + Pick("SM_Bld_Wall_Ruin_01", "SM_Bld_Wall_Ruin_02", "SM_Bld_Wall_Ruin_04"), pos, R(0, 360), 0.1f);
                        else if (n < 48) go = Mini(DFO + "Props/" + Pick("SM_Prop_Corpse_Spike_01", "SM_Prop_Head_Spike_01"), pos, R(0, 360), 0.2f);
                        else if (n < 52) go = Mini(DFA + "Props/SM_Prop_Pyre_02", pos, 0, 0.1f);
                        else if (n < 60) go = MiniH(DT(n), pos, R(0.4f, 0.6f), R(0, 360));
                        break;
                    case Field.Scorch: case Field.Cinder:
                        if (n < 20) go = MiniH("Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Hell_Obelisk_0" + (1 + n % 5), pos, R(0.4f, 0.7f), R(0, 360));
                        else if (n < 38) go = MiniH(DFA + "Environment/SM_Env_Basalt_0" + (1 + n % 5), pos, R(0.25f, 0.45f), R(0, 360));
                        else if (n < 48) go = Mini(DFA + "Props/SM_Prop_Pyre_Stake_01_Burnt_01", pos, R(0, 360), 0.2f);
                        else if (n < 56) go = Mini(DFO + "Props/" + Pick("SM_Prop_Corpse_Spike_02", "SM_Prop_Head_Spike_02"), pos, R(0, 360), 0.2f);
                        else if (n < 62) go = MiniH(DT(n), pos, R(0.4f, 0.6f), R(0, 360));
                        break;
                }
                if (go) { any = true; props++; }
            }
            if (any) { taken.Add(p); placed++; }
        }
        into = tMinis;
        // the coast: a few wrecks and small boats in the shallows
        int boats = 0;
        for (int i = 0; i < 3000 && boats < 7; i++)
        {
            float x = R(-HX + 1.5f, HX - 1.5f), z = R(-HZ + 1.5f, HZ - 1.5f); var s = At(x, z);
            if (s.land || s.cw > 0 || -s.coast < 14f || -s.coast > 60f) continue;
            var v = cam.WorldToViewportPoint(new Vector3(x, 0.3f, z)); if (v.x * 1920 > 1150 && (1 - v.y) * 1080 > 820) continue;   // not under the plates
            var go = boats % 3 == 2 ? Put("Assets/Synty/PolygonMapsDwarfDungeon/Prefabs/SM_Veh_Boat_01", tMinis, new Vector3(x, 0.25f, z), R(0, 360), 1f)
                : Put(SWP + "SM_Prop_Wreckage_0" + (1 + boats % 3), tMinis, new Vector3(x, 0.2f, z), R(0, 360), 1f);
            FitHeight(go, 0.3f); var b = go ? BoundsOf(go) : default; if (go && b.size.x > 1.2f) go.transform.localScale *= 1.2f / b.size.x;
            boats++;
        }
        into = null;
        Debug.Log($"[MarchLand] scatter: {placed} spots, {props} props over all fields, {boats} boats");
    }

    // ------------------------------------------------------------------ table, camera, light

    static void TableWide()
    {
        const float TY = 0.2f, L = 7.5f;
        var top = GameObject.CreatePrimitive(PrimitiveType.Plane); top.name = "TableTop"; Object.DestroyImmediate(top.GetComponent<Collider>());
        top.transform.SetParent(tTable, false); top.transform.position = new Vector3(0, TY, 0); top.transform.localScale = new Vector3(20, 1, 14);
        top.GetComponent<MeshRenderer>().sharedMaterial = MLit("March_Table", Hex("1E100B"), 0.42f);
        foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
        {
            var c = Put(DFO + "Props/SM_Prop_Candle_Stand_01", tTable, new Vector3(sx * (HX + 4.8f), TY, sz * (HZ + 1.5f)), R(0, 360), L);
            var p = new Vector3(sx * (HX + 4.8f), (c ? BoundsOf(c).max.y : 5.5f) + 0.35f, sz * (HZ + 1.5f));
            Ember(p, Torch, 0.42f, 6f, tFx); PointLight(tLights, "Light_Candle", p + Vector3.up * 0.6f, Hex("FFA24A"), 26f, 110f, false);
            Put(DFO + "Props/SM_Prop_Knife_01", tTable, new Vector3(sx * (HX - 0.5f), 0.34f, sz * (HZ - 0.5f)), sx * sz * 40f + 90f, L * 1.3f);
        }
    }

    static Camera MakeCamera()
    {
        // named as the conquest camera so GM.UseMapCamera takes its pose (and switches it off)
        var go = new GameObject("ConquestCamera"); go.transform.SetParent(root, false); go.tag = "MainCamera";
        var c = go.AddComponent<Camera>(); c.fieldOfView = 40f; c.nearClipPlane = 1f; c.farClipPlane = 200f; c.aspect = 1920f / 1080f;
        c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Hex("05040C"); c.allowHDR = true;
        var data = go.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var rot = Quaternion.Euler(72f, 0, 0); var target = new Vector3(0, 0.3f, -0.6f);
        go.transform.SetPositionAndRotation(target - rot * Vector3.forward * 50f, rot);
        return c;
    }

    static void Lighting()
    {
        var keyGo = new GameObject("Key"); keyGo.transform.SetParent(tSky, false);
        var key = keyGo.AddComponent<Light>(); key.type = LightType.Directional; key.color = Hex("FFC890"); key.intensity = 1.35f; key.shadows = LightShadows.Soft; key.shadowStrength = 0.85f;
        keyGo.transform.rotation = Quaternion.Euler(36, 72, 0); RenderSettings.sun = key;
        var fillGo = new GameObject("Fill"); fillGo.transform.SetParent(tSky, false);
        var fill = fillGo.AddComponent<Light>(); fill.type = LightType.Directional; fill.color = Hex("7C94E0"); fill.intensity = 0.3f; fill.shadows = LightShadows.None;
        fillGo.transform.rotation = Quaternion.Euler(52, -128, 0);
        RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("44589E") * 0.62f; RenderSettings.ambientEquatorColor = Hex("265A68") * 0.62f; RenderSettings.ambientGroundColor = Hex("32183E") * 0.62f;
        RenderSettings.fog = false; RenderSettings.reflectionIntensity = 0.4f;
        // post: the conquest map's grade, its profile saved in this folder
        string pp = Dir + "March_PostProfile.asset"; AssetDatabase.DeleteAsset(pp);
        var prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, pp);
        var tm = prof.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.Neutral);
        var ca = prof.Add<ColorAdjustments>(true); ca.postExposure.Override(0.42f); ca.contrast.Override(20f); ca.saturation.Override(12f); ca.colorFilter.Override(Color.white);
        var smh = prof.Add<ShadowsMidtonesHighlights>(true); smh.shadows.Override(new Vector4(0.97f, 0.96f, 1.04f, 0f)); smh.highlights.Override(new Vector4(1.04f, 1.0f, 0.96f, 0f));
        var bl = prof.Add<Bloom>(true); bl.threshold.Override(1.0f); bl.intensity.Override(0.7f); bl.scatter.Override(0.7f);
        var vg = prof.Add<Vignette>(true); vg.intensity.Override(0.38f); vg.smoothness.Override(0.45f); vg.color.Override(Hex("05030C"));
        foreach (var comp in prof.components) { comp.name = comp.GetType().Name; AssetDatabase.AddObjectToAsset(comp, prof); }
        EditorUtility.SetDirty(prof);
        var vgo = new GameObject("PostFX"); vgo.transform.SetParent(tSky, false);
        var vol = vgo.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 10; vol.sharedProfile = prof;
    }

    // ------------------------------------------------------------------ the words: art for the plates (drawn by GMMarchMap)

    static void Words(MarchLand land)
    {
        const string D = "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/DarkFantasy/";
        land.plateBack = AssetDatabase.LoadAssetAtPath<Sprite>(D + "SPR_DarkFantasy_Frame_Box_Medium_05_Background.png");
        land.plateFrame = AssetDatabase.LoadAssetAtPath<Sprite>(D + "SPR_DarkFantasy_Frame_Box_Medium_05_Variant_01.png");
        land.diamondBack = AssetDatabase.LoadAssetAtPath<Sprite>(D + "SPR_DarkFantasy_Frame_Diamond_01_Background.png");
        land.diamond = AssetDatabase.LoadAssetAtPath<Sprite>(D + "SPR_DarkFantasy_Frame_Diamond_01.png");
        land.bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Synty/InterfaceDarkFantasyHUD/Fonts/Markazi/MarkaziText-SemiBold SDF.asset");
        land.displayFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Synty/InterfaceDarkFantasyHUD/Fonts/Pirata One/PirataOne-Regular SDF.asset");
        // the Domain names, inked lightly on the land along its length
        var words = new[] { ("Bone", 2.5f, 200f), ("Frost", 7.5f, 150f), ("Hex", 3.1f, -150f), ("Blood", 6.5f, -150f) };
        land.words = words.Select(w => w.Item1).ToArray();
        land.wordPos = words.Select(w => LandPoint(w.Item2, w.Item3)).ToArray();
        if (!land.plateBack || !land.plateFrame || !land.diamond || !land.bodyFont || !land.displayFont) Debug.LogError("[MarchLand] plate art or fonts missing");
    }
}
