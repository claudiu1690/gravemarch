using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static WorldKit;

/// Gravemarch World (2026-11-17): builds the Pale Court battlefield "Cold Harrow" as a scene with its own lighting.
///   BattleBuilder.Build            Assets/Gravemarch/World/Scenes/Battle_ColdHarrow.unity + docs/import/battle_report.txt
///   BattleBuilder.Render           docs/shots/world/battle_*.png
///   BattleBuilder.BuildAndRender   both
/// Axes: +z north (the Wight Gate), +x east (the chapel ruin), -x west (the Blackfen marsh), -z south (our camp).
/// Playable area: x, z in [-35, 35] with cut corners, flat at y = 0. Art direction: World/README.md.
/// Synty environment prefabs keep their own materials. Props carry no colliders: collision is Ground + Blockers only.
public static class BattleBuilder
{
    public const string ScenePath = SceneDir + "Battle_ColdHarrow.unity";
    public const string ShotDir = "docs/shots/world";
    const int Seed = 1117;
    const float FS = 1.25f;          // scale of every Dark Fortress wall piece (5 x 6 m modules become 6.25 x 7.5 m)
    const float WallZ = 35.5f;       // south face of the north wall
    const float Half = 35f;
    const float WaterY = -0.32f;

    static Transform root, tArch, tProps, tDress, tSwamp, tBack, tBlock, tLights, tFx, tMarks, tSky;
    static readonly List<string> notes = new List<string>();

    // ------------------------------------------------------------------ entry points

    public static void BuildAndRender() { Build(); Render(); }

    public static void Build()
    {
        rng = new System.Random(Seed); notes.Clear(); missing.Clear();
        Directory.CreateDirectory(GenDir); Directory.CreateDirectory(SceneDir); AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        root = new GameObject("Battle_ColdHarrow").transform;
        tArch = Group(root, "Architecture"); tProps = Group(root, "Props"); tDress = Group(root, "Dressing"); tSwamp = Group(root, "Swamp"); tBack = Group(root, "Backdrop");
        tBlock = Group(root, "Blockers"); tLights = Group(root, "Lights"); tFx = Group(root, "Fx"); tMarks = Group(root, "Markers"); tSky = Group(root, "Lighting");

        Ground();
        NorthWall();
        ChapelWall();
        Cliffs();
        Swamp();
        SouthFence();
        Field();
        Dressing();
        Backdrop();
        Fires();
        Air();
        Boundary();
        Markers();
        Lighting();

        foreach (var t in tBlock.GetComponentsInChildren<Transform>()) { t.gameObject.layer = 0; t.gameObject.isStatic = true; }
        notes.Add(MergeShadows(root, "ColdHarrow", tBack));
        File.WriteAllLines("docs/import/battle_report.txt", Stats("Cold Harrow battlefield build report (BattleBuilder, seed " + Seed + ")", root, notes));
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[BattleBuilder] built " + ScenePath + (missing.Count > 0 ? "  MISSING: " + string.Join(", ", missing) : ""));
    }

    // ------------------------------------------------------------------ small helpers

    static void Blocker(string name, float x, float z, float radius, float height = 4f)
    {
        var go = new GameObject("B_" + name); go.transform.SetParent(tBlock, false); go.transform.position = new Vector3(x, 0, z);
        var c = go.AddComponent<CapsuleCollider>(); c.radius = radius; c.height = Mathf.Max(height, radius * 2); c.center = new Vector3(0, c.height * 0.5f, 0); c.direction = 1;
    }

    static void Wall(string name, Vector3 a, Vector3 b, float thickness = 1.5f, float height = 6f)
    {
        var go = new GameObject("B_" + name); go.transform.SetParent(tBlock, false);
        var d = b - a; go.transform.position = (a + b) * 0.5f + Vector3.up * height * 0.5f;
        go.transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        go.AddComponent<BoxCollider>().size = new Vector3(thickness, height, d.magnitude);
    }

    static Transform Marker(string name, float x, float z, float yaw = 0)
    {
        var t = new GameObject(name).transform; t.SetParent(tMarks, false);
        t.position = new Vector3(x, 0, z); t.rotation = Quaternion.Euler(0, yaw, 0);
        return t;
    }

    static bool Clear(float x, float z, float r)
    {
        foreach (Transform b in tBlock)
        {
            var c = b.GetComponent<CapsuleCollider>(); if (!c) continue;
            if (Vector2.Distance(new Vector2(x, z), new Vector2(b.position.x, b.position.z)) < c.radius + r) return false;
        }
        return true;
    }

    // ------------------------------------------------------------------ ground

    // saturated, readable under a cyan moon: moss greens, wet earth, slate flagstones, algae and peat in the marsh
    static readonly Color GrassDark = Hex("1D3A1A"), Grass = Hex("2C5821"), GrassLight = Hex("44702A"), Mud = Hex("46301F"), MudLight = Hex("5A3F27"),
        Soil = Hex("281A17"), Slate = Hex("3F4459"), SlateDark = Hex("2B3044"), Peat = Hex("22251A"), Algae = Hex("285C36"), Puddle = Hex("0E3A3E"),
        Camp = Hex("563822"), Outside = Hex("162E1C"), Bed = Hex("121F18"), Ash = Hex("2C2532");
    static readonly Vector2[] Plots = { new Vector2(-17, 13), new Vector2(17, 13), new Vector2(-17, -14), new Vector2(17, -14) };
    static readonly Vector2[] EdgeSpawns = { new Vector2(0, 32.5f), new Vector2(19, 33), new Vector2(33, 12), new Vector2(33, -2), new Vector2(22, -33), new Vector2(0, -33.5f), new Vector2(-22, -33), new Vector2(-33, -14), new Vector2(-33, 8), new Vector2(-19, 33) };
    static readonly Vector2[] GraveSpawns = { new Vector2(-17, 13), new Vector2(17, 13), new Vector2(-17, -14), new Vector2(17, -14), new Vector2(-25, 25), new Vector2(26, -22) };
    static readonly float[] SwampMouths = { 8f, -14f };

    static float RoadX(float z) => 1.1f * Mathf.Sin(z * 0.11f) + 0.5f * Mathf.Sin(z * 0.31f + 1.3f);

    static float GroundH(float x, float z)
    {
        float d = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
        float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(38f, 78f, d));
        float hill = k * 3.0f + k * (Mathf.PerlinNoise(x * 0.07f + 40, z * 0.07f + 11) - 0.3f) * 3.5f;
        float west = 1f - SS(-41f, -35.6f, x);                 // 1 in the marsh, 0 on the field
        return Mathf.Lerp(hill, -1.5f, west);
    }

    static Color GroundColor(float x, float z)
    {
        float n1 = Mathf.PerlinNoise(x * 0.06f + 207, z * 0.06f + 203), n2 = Mathf.PerlinNoise(x * 0.33f + 331, z * 0.33f + 317), n3 = Mathf.PerlinNoise(x * 1.4f + 505, z * 1.4f + 509);
        // grass: three flat tones with crisp, stylised edges
        Color col = Color.Lerp(GrassDark, Grass, SS(0.36f, 0.52f, n1 + (n3 - 0.5f) * 0.12f));
        col = Color.Lerp(col, GrassLight, SS(0.58f, 0.70f, n2 + (n3 - 0.5f) * 0.10f) * 0.6f);
        // the marsh: peat and algae along the west side
        float marsh = 1f - SS(-31f, -23f, x + (n2 - 0.5f) * 5f);
        Color mc = Color.Lerp(Peat, Algae, SS(0.48f, 0.54f, n2));
        mc = Color.Lerp(mc, Puddle, SS(0.63f, 0.66f, n1 * 0.5f + n3 * 0.5f));
        col = Color.Lerp(col, mc, marsh);
        // road, causeway
        float rd = Mathf.Abs(x - RoadX(z)) + (n2 - 0.5f) * 2.0f;
        float road = (Mathf.Abs(z) < 37 ? 1 : 0) * (1 - SS(1.7f, 2.4f, rd));
        Color roadCol = Color.Lerp(Mud, MudLight, SS(0.5f, 0.56f, n3));
        float cause = SS(13f, 16f, z) * (1 - SS(4.4f, 5.0f, Mathf.Abs(x) + (n2 - 0.5f) * 1.5f));
        Color slate = Color.Lerp(SlateDark, Slate, SS(0.42f, 0.48f, n3));
        // soil patches at the plots, the crypts and the spawn mouths
        float soil = 0;
        foreach (var p in Plots) soil = Mathf.Max(soil, 1 - SS(6.4f, 7.2f, Vector2.Distance(new Vector2(x, z), p) + (n2 - 0.5f) * 3f));
        foreach (var p in GraveSpawns) soil = Mathf.Max(soil, 1 - SS(1.6f, 2.1f, Vector2.Distance(new Vector2(x, z), p) + (n3 - 0.5f) * 0.6f));
        soil = Mathf.Max(soil, 1 - SS(4.6f, 5.4f, Vector2.Distance(new Vector2(x, z), new Vector2(-8, -25)) + (n2 - 0.5f) * 2f));
        soil = Mathf.Max(soil, 1 - SS(4.6f, 5.4f, Vector2.Distance(new Vector2(x, z), new Vector2(8, -25)) + (n2 - 0.5f) * 2f));
        float mouth = 0;
        foreach (var p in EdgeSpawns) mouth = Mathf.Max(mouth, 1 - SS(2.6f, 3.4f, Vector2.Distance(new Vector2(x, z), p) + (n2 - 0.5f) * 2f));
        col = Color.Lerp(col, Soil * (0.9f + n3 * 0.25f), soil * 0.92f);
        col = Color.Lerp(col, roadCol, Mathf.Max(road, mouth * 0.85f));
        col = Color.Lerp(col, slate, cause * 0.95f);
        // the hold ring: a worn circle of flagstones, radius 13
        float ringD = Mathf.Abs(Mathf.Sqrt(x * x + z * z) - 13f);
        float ring = (1 - SS(0.32f, 0.42f, ringD)) * SS(0.30f, 0.36f, n3);
        col = Color.Lerp(col, SlateDark * 1.15f, ring * 0.85f);
        // our camp ground in the south, ash in front of the gate
        float camp = SS(-29f, -33f, z + (n2 - 0.5f) * 3f) * (1 - SS(15f, 19f, Mathf.Abs(x)));
        col = Color.Lerp(col, Camp * (0.85f + n3 * 0.3f), camp * 0.8f);
        float ash = SS(29.5f, 33f, z + (n2 - 0.5f) * 3f) * (1 - SS(20f, 26f, Mathf.Abs(x)));
        col = Color.Lerp(col, Ash * (0.85f + n3 * 0.3f), ash * 0.8f);
        // outside the field, and the marsh bed under the water
        float outK = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(37f, 55f, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z))));
        col = Color.Lerp(col, Outside * (0.8f + n2 * 0.5f), outK * 0.85f);
        col = Color.Lerp(col, Bed, 1f - SS(-38.5f, -35.8f, x));
        // round 15, read from above: slabs with joints where the ground is paved, cobbles in the road, and flecks of
        // blade and stone everywhere else. All of it stays close to the colour beneath, so a crowd still reads on it.
        float paved = Mathf.Max(cause, ring);
        if (paved > 0.3f)
        {
            float k = Slab(x, z, 1.5f, 0.95f, 0.07f, out float tone);
            col = Color.Lerp(col, col * (0.80f + 0.40f * tone), paved); col = Color.Lerp(col, col * 0.40f, (1f - k) * paved);
        }
        else if (road > 0.4f)
        {
            float k = Slab(x + 13.7f, z, 0.55f, 0.5f, 0.06f, out float tone); float cob = SS(0.44f, 0.60f, n2);
            col = Color.Lerp(col, col * (0.78f + 0.44f * tone), road * cob); col = Color.Lerp(col, col * 0.52f, (1f - k) * road * cob);
        }
        float open = 1f - Mathf.Max(paved, road);
        float f1 = Mathf.PerlinNoise(x * 4.7f + 811f, z * 4.7f + 813f), f2 = Mathf.PerlinNoise(x * 7.9f + 911f, z * 7.9f + 917f);
        col = Color.Lerp(col, col * 1.34f, SS(0.66f, 0.70f, f1) * open * 0.8f);
        col = Color.Lerp(col, col * 0.60f, SS(0.68f, 0.72f, f2) * open * 0.8f);
        col *= 0.93f + n3 * 0.14f;
        col.a = 1; return col;
    }

    static void Ground()
    {
        const float size = 220f; const int n = 110; float step = size / n;
        var verts = new Vector3[(n + 1) * (n + 1)]; var uv = new Vector2[verts.Length]; var tris = new int[n * n * 6];
        for (int j = 0; j <= n; j++)
            for (int i = 0; i <= n; i++)
            {
                float x = -size / 2 + i * step, z = -size / 2 + j * step;
                verts[j * (n + 1) + i] = new Vector3(x, GroundH(x, z), z); uv[j * (n + 1) + i] = new Vector2((float)i / n, (float)j / n);
            }
        int q = 0;
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                int a = j * (n + 1) + i, b = a + 1, c = a + n + 1, e = c + 1;
                tris[q++] = a; tris[q++] = c; tris[q++] = b; tris[q++] = b; tris[q++] = c; tris[q++] = e;
            }
        var mesh = new Mesh { vertices = verts, uv = uv, triangles = tris }; mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        SaveMesh("ColdHarrow_Ground", mesh);

        /* 18.6 px a metre (was 9.3): the camera is high now */ const int T = 4096; var tex = new Texture2D(T, T, TextureFormat.RGB24, true); var px = new Color[T * T];
        for (int v = 0; v < T; v++)
            for (int u = 0; u < T; u++)
                px[v * T + u] = GroundColor(-size / 2 + (u + 0.5f) / T * size, -size / 2 + (v + 0.5f) / T * size);
        tex.SetPixels(px); tex.Apply();
        var saved = SaveTexture("ColdHarrow_Ground", tex, true, false, 4096);
        var mat = Lit("ColdHarrow_Ground", Color.white, 0.08f, null, 0, saved);
        GroundDetail(mat, new Vector2(size / 6f, size / 6f));       // the detail layer repeats every 6 m

        var go = new GameObject("GroundVisual"); go.transform.SetParent(root, false); go.layer = 0;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);

        // the walkable ground: one flat box, Default layer, top face at y = 0
        var col = new GameObject("Ground"); col.transform.SetParent(root, false); col.layer = 0; col.isStatic = true;
        var bc = col.AddComponent<BoxCollider>(); bc.size = new Vector3(240, 2, 240); bc.center = new Vector3(0, -1, 0);
    }

    // ------------------------------------------------------------------ north: the Wight Gate

    static readonly string[] WallPlain = { "SM_Bld_Wall_L_01", "SM_Bld_Wall_L_01", "SM_Bld_Wall_L_03", "SM_Bld_Wall_L_02" };

    static void WallRun(Vector3 a, Vector3 b, float yaw, int levels, int doorIndex = -1, bool battlements = true, Transform parent = null)
    {
        parent = parent ? parent : tArch;
        float len = (b - a).magnitude; float w = 5f * FS; int count = Mathf.Max(1, Mathf.RoundToInt(len / w)); float stretch = len / (count * w);
        var dir = (b - a).normalized;
        for (int i = 0; i < count; i++)
        {
            var c = a + dir * (i + 0.5f) * (len / count);
            for (int l = 0; l < levels; l++)
            {
                string nm = l == 0 && i == doorIndex ? "SM_Bld_Wall_L_Door_01" : Pick(WallPlain);
                Put(DFO + "Buildings/" + nm, parent, c + Vector3.up * (l * 6f * FS), yaw, FS, true, false, stretch);
            }
            if (battlements)
                Put(DFO + "Buildings/" + Pick("SM_Bld_Battlements_01", "SM_Bld_Battlements_01", "SM_Bld_Battlements_02"), parent, c + Vector3.up * (levels * 6f * FS - 0.6f * FS), yaw, FS, true, false, stretch);
        }
    }

    static void Tower(float x, float z, int levels, float s, Transform parent, bool shadows = true)
    {
        float w = 5f * s;
        (Vector3 off, float yaw)[] sides = { (new Vector3(0, 0, -w / 2), 0), (new Vector3(0, 0, w / 2), 180), (new Vector3(w / 2, 0, 0), 90), (new Vector3(-w / 2, 0, 0), -90) };
        foreach (var (off, yaw) in sides)
        {
            for (int l = 0; l < levels; l++)
                Put(DFO + "Buildings/" + (l == levels - 1 ? "SM_Bld_Wall_L_02" : Pick("SM_Bld_Wall_L_01", "SM_Bld_Wall_L_03")), parent, new Vector3(x, l * 6f * s, z) + off, yaw, s, shadows);
            Put(DFO + "Buildings/SM_Bld_Battlements_01", parent, new Vector3(x, levels * 6f * s - 0.6f * s, z) + off * 1.02f, yaw, s, shadows);
        }
        Put(DFA + "Building/SM_Bld_Roof_Cap_Large_01", parent, new Vector3(x, levels * 6f * s - 0.2f, z), 0, w * 0.98f / 3.9f, shadows);
    }

    static float gateHalf = 9.4f;

    static void NorthWall()
    {
        var gate = Put(DFO + "Buildings/SM_Bld_Wall_L_Gate_02", tArch, new Vector3(0, 0, WallZ), 180, FS);
        Face(gate, 'z', false, WallZ - 0.4f);
        if (gate) { var gb = BoundsOf(gate); gateHalf = gb.extents.x; notes.Add($"gate bounds {gb.size}"); }
        WallRun(new Vector3(-gateHalf, 0, WallZ), new Vector3(-gateHalf - 5 * FS * 8, 0, WallZ), 0, 1, 1);
        WallRun(new Vector3(gateHalf, 0, WallZ), new Vector3(gateHalf + 5 * FS * 8, 0, WallZ), 0, 1, 1);
        Tower(-(gateHalf + 3.3f), WallZ + 2.6f, 3, FS, tArch);
        Tower(gateHalf + 3.3f, WallZ + 2.6f, 3, FS, tArch);
        // Pale Court banners: black cloth, wight-green sigil
        foreach (float x in new[] { -gateHalf - 9.4f, gateHalf + 9.4f, -gateHalf - 22f, gateHalf + 22f })
            Put(DFO + "Props/" + Pick("SM_Prop_Banner_02", "SM_Prop_Banner_05"), tProps, new Vector3(x, 2.2f, WallZ - 0.45f), 180, 1.7f, false);
        foreach (float x in new[] { -5.6f, 5.6f })
            Put(DFO + "Props/SM_Prop_Banner_03", tProps, new Vector3(x, 8.6f, WallZ - 0.7f), 180, 1.9f, false);
        // heads on spikes along the forecourt: nobody mistakes whose gate this is
        foreach (float x in new[] { -13f, -10.5f, 10.5f, 13f })
        {
            Put(DFO + "Props/" + Pick("SM_Prop_Corpse_Spike_01", "SM_Prop_Corpse_Spike_02", "SM_Prop_Head_Spike_01", "SM_Prop_Head_Spike_02"), tProps, new Vector3(x, 0, 32.6f), R(0, 360), 1.15f);
            Blocker("Spike", x, 32.6f, 0.35f, 3f);
        }
    }

    // ------------------------------------------------------------------ east: the ruined chapel wall

    static void ChapelWall()
    {
        const float x = 35.6f; float[] breaches = { 12f, -2f };
        for (float z = -8.25f; z < 26.5f; z += 2.5f)
        {
            float gap = breaches.Min(b => Mathf.Abs(z - b));
            if (gap < 2.6f) continue;
            if (gap < 5.1f) { Put(DFA + "Building/" + Pick("SM_Bld_Wall_Window_Tall_01", "SM_Bld_Wall_Window_Tall_02"), tArch, new Vector3(x, 0, z), -90, 1f); continue; }
            if (Mathf.Abs(z - 4.25f) < 0.1f) { Put(DFA + "Building/SM_Bld_Wall_Window_Huge_01", tArch, new Vector3(x, 0, z + 1.25f), -90, 1f); continue; }
            if (Mathf.Abs(z - 6.75f) < 0.1f) continue;
            Put(DFA + "Building/" + Pick("SM_Bld_Wall_Window_Tall_03", "SM_Bld_Wall_Window_Tall_03", "SM_Bld_Wall_Window_Tall_02"), tArch, new Vector3(x, 0, z), -90, 1f);
        }
        Put(DFA + "Building/SM_Bld_Ruin_01", tArch, new Vector3(36.6f, 0, 15.6f), 0, 1.1f);
        Put(DFO + "Environment/SM_Env_Ruin_03", tArch, new Vector3(36.4f, 0, -5.4f), 180, 1.05f);
        foreach (float z in breaches)
        {
            Put(DFO + "Environment/" + Pick("SM_Env_Rubble_Pile_01", "SM_Env_Rubble_Pile_02"), tDress, new Vector3(36.2f, 0, z + R(-1.5f, 1.5f)), R(0, 360), 1.6f, false);
            Put(DFO + "Environment/SM_Env_Rubble_Brick_02", tDress, new Vector3(34.6f, 0, z + R(-2f, 2f)), R(0, 360), 1.2f, false);
            Put(DFO + "Environment/SM_Env_Rubble_Brick_04", tDress, new Vector3(35.2f, 0, z + R(-2f, 2f)), R(0, 360), 1.3f, false);
        }
        foreach (float z in new[] { -7f, 3f, 8f, 18f, 23f })
            Put(DFA + "Building/SM_Bld_Buttress_Pillar_02", tArch, new Vector3(x - 0.9f, 0, z), -90, 1.5f);
        // hexfire behind the glass: violet light spills through the windows onto the field
        foreach (float z in new[] { -6f, 5.5f, 20.5f })
        {
            PointLight(tLights, "Light_Hex_Chapel", new Vector3(37.4f, 3.2f, z), Hexfire, 15f, 34f);
            PointLight(tLights, "Light_Hex_ChapelSpill", new Vector3(32.4f, 2.4f, z), Hexfire, 9f, 9f);
        }
        // witch banners on the buttresses
        foreach (float z in new[] { 3f, 18f })
            Put(DFA + "Props/SM_Prop_Flag_Witch_01", tProps, new Vector3(33.4f, 0, z + 1.6f), -90, 1.5f, false);
    }

    // ------------------------------------------------------------------ cliffs (east and the two northern corners)

    static readonly string[] CliffSet = { "SM_Env_Rock_Cliff_01", "SM_Env_Rock_Cliff_03", "SM_Env_Rock_Cliff_02", "SM_Env_Rock_Cliff_01" };

    static void CliffRun(float xFace, float z0, float z1, bool west, float minH = 9f)
    {
        float len = z1 - z0; int n = Mathf.Max(1, Mathf.RoundToInt(len / 9f)); float w = len / n;
        for (int i = 0; i < n; i++)
        {
            string name = Pick(CliffSet); float zc = z0 + (i + 0.5f) * w;
            var go = Put(DFA + "Environment/" + name, tArch, new Vector3(xFace, -0.6f, zc), Pick(0f, 90f, 180f, 270f), 1f);
            if (!go) continue;
            var b = BoundsOf(go);
            float s = Mathf.Clamp((w * 1.18f) / b.size.z, 0.6f, 1.5f); s = Mathf.Max(s, minH / b.size.y);
            go.transform.localScale *= s;
            b = BoundsOf(go); go.transform.position += new Vector3(0, -0.6f - b.min.y, zc - b.center.z);
            Face(go, 'x', west, xFace + (west ? R(-0.2f, 0.9f) : R(-0.9f, 0.2f)));
        }
    }

    static void RockMass(float cx, float cz)
    {
        float sx = Mathf.Sign(cx), sz = Mathf.Sign(cz);
        (float dx, float dz, string n, float s)[] parts =
        {
            (0, 0, "SM_Env_Rock_Cliff_03", 1.05f), (sx * 3.5f, -sz * 5.5f, "SM_Env_Rock_Cliff_05", 1.5f), (-sx * 5.5f, sz * 3.5f, "SM_Env_Rock_Cliff_04", 1.6f),
            (-sx * 3.2f, -sz * 3.2f, "SM_Env_Rock_Cliff_06", 0.95f),
        };
        foreach (var (dx, dz, n, s) in parts)
            Put(DFA + "Environment/" + n, tArch, new Vector3(cx + dx, -0.5f, cz + dz), R(0, 360), s);
    }

    static void Cliffs()
    {
        CliffRun(41.5f, -9f, 28f, false, 13f); CliffRun(35.6f, -27f, -9.6f, false);
        foreach (var (x, z) in new[] { (31f, 31f), (31f, -31f), (-31f, 31f) }) RockMass(x, z);
    }

    // ------------------------------------------------------------------ west: the Blackfen marsh

    static readonly string[] SwampTrees = { "SM_Env_Tree_Swamp_01", "SM_Env_Tree_Swamp_02", "SM_Env_Tree_Swamp_03", "SM_Env_Tree_Swamp_04", "SM_Env_Tree_Swamp_01_ALT" };
    static readonly string[] Mangroves = { "SM_Env_Tree_Mangrove_01", "SM_Env_Tree_Mangrove_02", "SM_Env_Tree_Mangrove_03" };
    static readonly string[] Rushes = { "SM_Env_Reeds_01", "SM_Env_Reeds_02", "SM_Env_Toetoe_01", "SM_Env_Toetoe_02", "SM_Env_SwampGrass_Tall_01", "SM_Env_SwampGrass_Medium_01", "SM_Env_SwampGrass_Group_01", "SM_Env_SwampGrass_Group_02", "SM_Env_SwampGrass_Group_03" };

    static bool NearMouth(float z, float r) => SwampMouths.Any(m => Mathf.Abs(z - m) < r);

    static GameObject SwampTree(string name, float x, float y, float z, float height, Transform parent, bool shadow = true)
    {
        var go = Put(SWE + name, parent, new Vector3(x, y, z), R(0, 360), 1f, shadow);
        FitHeight(go, height);
        return go;
    }

    static void Swamp()
    {
        // water: Synty's swamp water over a dark teal bed plane (so it never reads as a hole)
        var bed = GameObject.CreatePrimitive(PrimitiveType.Plane); bed.name = "MarshBed"; Object.DestroyImmediate(bed.GetComponent<Collider>());
        bed.transform.SetParent(tSwamp, false); bed.transform.position = new Vector3(-73f, WaterY - 0.06f, 0); bed.transform.localScale = new Vector3(7.5f, 1, 22f);
        var bedR = bed.GetComponent<MeshRenderer>(); bedR.shadowCastingMode = ShadowCastingMode.Off;
        bedR.sharedMaterial = Lit("ColdHarrow_MarshWater", Hex("0C4B46"), 0.9f, Hex("12A088"), 0.45f);
        foreach (float lz in new[] { -34f, -12f, 10f, 32f })       // marsh-light standing over the open water, so it reads as water from the field
            PointLight(tLights, "Light_Marsh_Glow", new Vector3(-50f, 3.5f, lz), Hex("36E0C0"), 24f, 28f, false);
        var water = Put(PNB + "SM_Env_Water_Plane_01", tSwamp, new Vector3(-73f, WaterY, 0), 0, 1f, false, false, 1f, 0f, false);
        if (water)
        {
            var wb = BoundsOf(water);
            if (wb.size.x > 0.01f && wb.size.z > 0.01f) water.transform.localScale = new Vector3(76f / wb.size.x, 1f, 220f / wb.size.z);
            wb = BoundsOf(water); water.transform.position += new Vector3(-73f - wb.center.x, WaterY - wb.max.y, -wb.center.z);
            var wm = AssetDatabase.LoadAssetAtPath<Material>("Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Materials/Water_Swamp.mat");
            if (wm) foreach (var r in water.GetComponentsInChildren<Renderer>()) r.sharedMaterial = wm;
            notes.Add("water plane material: " + (wm ? wm.name + " [" + wm.shader.name + "]" : "prefab default"));
        }

        // the tree wall: great swamp cypresses on the bank, leaving the two spawn mouths open
        int wallI = 0;
        for (float z = -52f; z <= 52f; z += R(6.5f, 9f))
        {
            if (NearMouth(z, 4.2f) && Mathf.Abs(z) < 34f) continue;
            float x = R(-40.5f, -36.6f); wallI++;
            if (wallI % 3 == 0) SwampTree(Pick("SM_Env_Tree_Swamp_01", "SM_Env_Tree_Swamp_02", "SM_Env_Tree_Swamp_01_ALT"), x, -0.5f, z, R(17f, 21f), tSwamp);
            else if (wallI % 3 == 1) SwampTree("SM_Env_Tree_Swamp_03", x, -0.5f, z, R(12f, 15f), tSwamp);
            else SwampTree("SM_Env_Tree_Swamp_04", x, -0.5f, z, R(8f, 11f), tSwamp);
        }
        // three stand on the field itself, as cover with blockers
        foreach (var (x, z) in new[] { (-30.5f, 21f), (-31f, -3.5f), (-29.5f, -24f) })
        {
            SwampTree("SM_Env_Tree_Swamp_03", x, -0.3f, z, R(12f, 14f), tSwamp);
            Blocker("SwampTree", x, z, 1.1f, 6f);
        }
        // mangroves and dead trees standing in the water, thinning into the fog
        for (int i = 0; i < 24; i++)
        {
            float x = R(-92f, -44f), z = R(-70f, 70f);
            if (x > -52f && NearMouth(z, 3.5f)) continue;
            string n = rng.NextDouble() < 0.6 ? Pick(Mangroves) : rng.NextDouble() < 0.4 ? "SM_Env_Tree_Swamp_04" : Pick("SM_Env_Tree_Dead_01", "SM_Env_Tree_Dead_02");
            SwampTree(n, x, WaterY - 0.7f, z, R(9f, 19f), tSwamp, x > -70f);
        }
        // far tree line
        for (float z = -110f; z <= 110f; z += R(6f, 9f))      // tree cards (4 triangles each), turned to face the field
        {
            var card = Put(SWE + Pick("SM_Env_Background_Tree_01", "SM_Env_Background_Tree_02"), tBack, new Vector3(R(-108f, -96f), WaterY - 1f, z), 90 + R(-20f, 20f), 1f, false);
            FitHeight(card, R(24f, 34f));
        }

        // rushes along the bank and across the marshy strip of the field (no blockers: bodies wade through them)
        int placed = 0, tries = 0;
        while (placed < 120 && tries++ < 3000)
        {
            float x = R(-44f, -25f), z = R(-36f, 36f);
            float keep = x < -35f ? 1f : Mathf.InverseLerp(-24f, -34f, x);
            if (rng.NextDouble() > keep) continue;
            if (EdgeSpawns.Any(s => Vector2.Distance(s, new Vector2(x, z)) < 3.5f) || NearMouth(z, 3.0f) || !Clear(x, z, 0.4f)) continue;
            float y = x < -36.5f ? WaterY - 0.25f : -0.05f;
            Put(SWE + Pick(Rushes), tSwamp, new Vector3(x, y, z), R(0, 360), R(0.8f, 1.25f), false);
            placed++;
        }
        // moss mounds, brambles and roots on the bank
        for (int i = 0; i < 16; i++)
        {
            float z = R(-34f, 34f); if (NearMouth(z, 3.5f)) continue;
            Put(SWE + Pick("SM_Env_MossMound_01", "SM_Env_MossMound_02", "SM_Env_MossMound_03", "SM_Env_Bush_Bramble_01", "SM_Env_Bush_Bramble_02", "SM_Env_Rock_Swamp_01"), tSwamp, new Vector3(R(-37.6f, -35.6f), -0.25f, z), R(0, 360), R(0.8f, 1.3f), false);
        }
        // lily pads and scum on the water, logs half sunk
        for (int i = 0; i < 46; i++)
        {
            float x = R(-70f, -38.5f), z = R(-50f, 50f);
            Put(SWE + Pick("SM_Env_LillyPads_01", "SM_Env_LillyPads_02", "SM_Env_LillyPads_03", "SM_Env_LillyPads_04", "SM_Env_Swamp_Scum_01", "SM_Env_Swamp_Scum_02", "SM_Env_Swamp_Scum_03", "SM_Env_Swamp_Scum_04"), tSwamp, new Vector3(x, WaterY + 0.015f, z), R(0, 360), R(0.9f, 1.6f), false);
        }
        for (int i = 0; i < 9; i++)
            Put(SWE + Pick("SM_Prop_Swamp_Log_01", "SM_Prop_Swamp_Log_03", "SM_Prop_Swamp_Log_05", "SM_Prop_Swamp_Trunk_01", "SM_Env_Swamp_Log_01"), tSwamp, new Vector3(R(-48f, -37f), WaterY - 0.3f, R(-34f, 34f)), R(0, 360), R(0.9f, 1.3f), false);
        // a drowned boat and a broken jetty by the southern mouth; effigies and lanterns mark the mouths
        Put(SWP + "SM_Prop_Canoe_01", tSwamp, new Vector3(-38.6f, WaterY - 0.15f, -19.5f), 25, 1f, true, false, 1f, 6f);
        Put(SWP + "SM_Prop_Jetty_Broken_01", tSwamp, new Vector3(-39.5f, WaterY - 0.6f, -9.5f), 90, 1f);
        Put(SWP + "SM_Prop_Wreckage_01", tSwamp, new Vector3(-41f, WaterY - 0.3f, 14f), R(0, 360), 1f);
        foreach (float m in SwampMouths)
            foreach (int side in new[] { -1, 1 })
            {
                float z = m + side * 3.4f;
                var eff = Put(SWP + Pick("SM_Prop_Effigy_01", "SM_Prop_Effigy_02"), tSwamp, new Vector3(-34.6f, 0, z), 90 + R(-15, 15), 1.2f);
                Blocker("Effigy", -34.6f, z, 0.45f, 3f);
                float top = eff ? BoundsOf(eff).max.y : 2.5f;
                var lan = Put(SWP + "SM_Prop_Swamp_Lantern_01", tSwamp, new Vector3(-34.2f, 0, z + side * 1.0f), R(0, 360), 1.2f);
                float ly = lan ? BoundsOf(lan).max.y * 0.8f : 1.2f;
                PointLight(tLights, "Light_Wight_Marsh", new Vector3(-34.2f, Mathf.Max(ly, 1.0f), z + side * 1.0f), Wight, 9f, 14f);
                EmberCore(new Vector3(-34.2f, Mathf.Max(ly, 1.0f) - 0.15f, z + side * 1.0f), Wight, 0.06f);
                notes.Add($"effigy top {top:0.00}");
            }
        // fireflies, bubbles and low mist over the water (beyond the field: never a veil where the fight is)
        foreach (var (x, z) in new[] { (-40f, 22f), (-42f, 0f), (-40f, -24f), (-31f, 12f), (-31f, -12f) })
            Put(SWF + Pick("FX_Fireflies_01", "FX_Fireflies_02"), tFx, new Vector3(x, 1.4f, z), 0, 1f, false, true);
        foreach (var (x, z) in new[] { (-41f, 8f), (-41f, -14f), (-46f, 26f) })
            Put(SWF + Pick("FX_Swamp_Bubbles_01", "FX_Swamp_Bubbles_02"), tFx, new Vector3(x, WaterY + 0.02f, z), 0, 1f, false, true);
        foreach (var (x, z) in new[] { (-56f, 30f), (-58f, -5f), (-55f, -38f) })
            TintParticles(Put(SWF + "FX_Fog_01", tFx, new Vector3(x, WaterY + 0.3f, z), 0, 1f, false, true), Hex("2C8A7A"), 0.6f);
        // wightlight under the water at the mouths: the dead come up out of a green glow
        foreach (float m in SwampMouths)
        {
            var pool = Put(DFO + "Environment/SM_Env_Spirit_Pool_01", tSwamp, new Vector3(-40.5f, WaterY - 0.12f, m), R(0, 360), 0.9f, false);
            PointLight(tLights, "Light_Wight_Water", new Vector3(-39.5f, 0.9f, m), Wight, 12f, 16f, false);
        }
    }

    // ------------------------------------------------------------------ south: cemetery fence, gates, our camp

    static void SouthFence()
    {
        const float z = -35.5f; const float w = 2.53f;
        var gates = Put(DFA + "Building/SM_Bld_Gates_Cemetary_01", tArch, new Vector3(0, 0, z), 0, 1.55f);
        float gHalf = gates ? BoundsOf(gates).extents.x : 2.8f;
        foreach (int side in new[] { -1, 1 })
        {
            float x = gHalf; int k = 0;
            while (x < 46f)
            {
                float c = x + w / 2;
                if (side < 0 && c > 33f) break;                          // the marsh takes the fence in the south-west
                bool gap = Mathf.Abs(c - 22f) < 2.6f;
                if (!gap) Put(DFA + "Building/" + Pick("SM_Bld_Fence_Cemetary_01", "SM_Bld_Fence_Cemetary_02"), tArch, new Vector3(side * c, 0, z), side > 0 ? 0 : 180, 1f, false, false, 1f, R(-2f, 2f));
                if (k % 3 == 2 || Mathf.Abs(x - 19.4f) < 1.3f || Mathf.Abs(x - 24.6f) < 1.3f)
                    Put(DFA + "Building/SM_Bld_Fence_Pillar_Cemetary_01", tArch, new Vector3(side * (x + w), 0, z), 0, 1.05f, true, false, 1f, gap ? R(-6f, 6f) : 0);
                x += w; k++;
            }
        }
        // our colours: crimson standards either side of the gates and along the camp road
        foreach (var (x, zz) in new[] { (-4.3f, -33.9f), (4.3f, -33.9f), (-9.5f, -40f), (9.5f, -40f) })
        {
            Put(DFA + "Props/SM_Prop_Flag_Dark_01", tProps, new Vector3(x, 0, zz), 0, 1.7f, false);
            if (zz > -35f) Blocker("Standard", x, zz, 0.35f, 4f);
        }
        // the camp outside the gates (backdrop: out of bounds)
        Put(DFO + "Props/SM_Prop_Tent_01", tBack, new Vector3(-15f, 0.1f, -45.5f), 20, 1f);
        Put(DFO + "Props/SM_Prop_Tent_03", tBack, new Vector3(13.5f, 0.1f, -44f), -30, 1.1f);
        Put(DFO + "Props/SM_Prop_Tent_02", tBack, new Vector3(22f, 0.1f, -40.5f), 200, 1.2f);
        Put(DFO + "Props/SM_Prop_Tent_02", tBack, new Vector3(-25f, 0.1f, -41.5f), 150, 1.2f);
        Put(DFA + "Props/SM_Prop_Barricade_02", tBack, new Vector3(-7.5f, 0.2f, -38.2f), 10, 1.1f);
        Put(DFA + "Props/SM_Prop_Barricade_03", tBack, new Vector3(8f, 0.2f, -38.4f), -8, 1.1f);
        Put(DFO + "Props/SM_Prop_Ballista_01", tBack, new Vector3(16.5f, 0.2f, -38.6f), 10, 1.1f);
        Put(DFA + "Props/SM_Prop_Rack_Weapon_01", tBack, new Vector3(-11f, 0.2f, -39.6f), 30, 1.1f);
    }

    // ------------------------------------------------------------------ the field: everything with a blocker

    static readonly string[] Stones = { "SM_Prop_Tomb_Stone_01", "SM_Prop_Tomb_Stone_02", "SM_Prop_Tomb_Stone_03", "SM_Prop_Tomb_Stone_04", "SM_Prop_Tomb_Stone_Basic_01", "SM_Prop_Tomb_Stone_Basic_02", "SM_Prop_Tomb_Stone_02", "SM_Prop_Tomb_Stone_04" };
    static readonly Vector2[] Trees = { new Vector2(-12, 27), new Vector2(14, 26), new Vector2(28, 21), new Vector2(27, -10), new Vector2(-16, -30), new Vector2(16, -30), new Vector2(-24, -9) };

    static void Field()
    {
        // our standard in the middle of the field: the thing to hold
        Put(DFA + "Props/SM_Prop_Flag_Pole_01", tProps, new Vector3(0, 0, 0), 0, 1.15f);
        Put(DFA + "Props/SM_Prop_Flag_Dark_02", tProps, new Vector3(0, 2.7f, -0.25f), 180, 1.15f);
        Blocker("Banner", 0, 0, 0.4f, 6f);

        // the lych-house: two roofless ruins flank the south road, assembled from wall modules (no stock building)
        LychHouse(-9.25f, -25f, -1); LychHouse(9.25f, -25f, 1);

        // mourning angels line the causeway to the gate
        Statue(-6.5f, 21, 90, "SM_Prop_Statue_02", 1.65f); Statue(6.5f, 21, -90, "SM_Prop_Statue_02", 1.65f);
        Statue(-6.5f, 29, 90, "SM_Prop_Statue_01", 1.75f); Statue(6.5f, 29, -90, "SM_Prop_Statue_02", 1.65f);

        // ruin islands, west and east
        Put(DFO + "Environment/SM_Env_Ruin_05", tProps, new Vector3(-22, 0, 1), 35, 1.1f);
        Put(DFO + "Environment/SM_Env_Ruin_02", tProps, new Vector3(-20.6f, 0, -1.6f), 120, 1.0f); Blocker("Ruin_W", -22, 1, 2.8f, 5f);
        Put(DFA + "Building/SM_Bld_Ruin_02", tProps, new Vector3(24, 0, 2), -60, 1.05f);
        Put(DFO + "Environment/SM_Env_Ruin_01", tProps, new Vector3(22.4f, 0, 4.2f), 200, 1.0f); Blocker("Ruin_E", 24, 2, 2.8f, 5f);

        // gallows and well, on the edge of the hold ring
        Put(DFA + "Props/SM_Prop_Gallows_01", tProps, new Vector3(12.5f, 0, -6f), 90, 1f); Blocker("Gallows_A", 12.5f, -3.4f, 0.7f); Blocker("Gallows_B", 12.5f, -8.6f, 0.7f);
        Put(DFA + "Props/SM_Prop_Well_01", tProps, new Vector3(-13.5f, 0, -5f), 20, 0.9f); Blocker("Well", -13.5f, -5f, 1.7f, 2f);

        // the hex circle in the south-east: violet candles, a red seal
        Put(DFA + "Props/SM_Prop_Ritual_Circle_01", tProps, new Vector3(26f, -0.42f, -22f), 15, 0.95f, false);
        PointLight(tLights, "Light_Hex_Circle", new Vector3(26f, 1.3f, -22f), Hexfire, 11f, 22f);
        var beam = Put(DFA + "FX/FX_Fire_Embers_01", tFx, new Vector3(26f, 0.2f, -22f), 0, 1f, false, true); TintParticles(beam, Hexfire);

        // large dead trees
        string[] treeSet = { DFA + "Environment/SM_Env_Tree_Dead_04", DFA + "Environment/SM_Env_Tree_Dead_03", DFO + "Environment/SM_Env_Tree_Dead_02", DFA + "Environment/SM_Env_Tree_Dead_02", DFO + "Environment/SM_Env_Tree_Dead_01" };
        for (int i = 0; i < Trees.Length; i++)
        {
            string p = treeSet[i % treeSet.Length];
            float s = p.EndsWith("Dead_04") ? 0.72f : p.EndsWith("Fortress/Prefabs/Environment/SM_Env_Tree_Dead_01") ? 0.78f : p.Contains("Fortress") ? 0.9f : 1.15f;
            Put(p, tProps, new Vector3(Trees[i].x, -0.55f, Trees[i].y), R(0, 360), s * R(0.92f, 1.08f));
            Blocker("Tree_" + (i + 1), Trees[i].x, Trees[i].y, 0.6f, 6f);
        }

        // four headstone plots: three files of four, the files pointing at the centre of the field
        int pi = 0;
        foreach (var c in Plots)
        {
            pi++;
            var r = c.normalized; var k = new Vector2(r.y, -r.x); int si = 0;
            foreach (float a in new[] { -3.9f, -1.3f, 1.3f, 3.9f })
                foreach (float b in new[] { -3.4f, 0f, 3.4f })
                {
                    si++;
                    var p = c + a * r + b * k; float yaw = YawTo(p.x, p.y, 0, 0) + 180 + R(-12f, 12f);
                    if (Mathf.Abs(a + 1.3f) < 0.01f && b == 0f)
                    {
                        Put(DFA + "Props/" + Pick("SM_Prop_Tomb_02", "SM_Prop_Tomb_01"), tProps, new Vector3(p.x, 0, p.y), yaw, 1f);
                        Blocker($"Tomb_{pi}", p.x, p.y, 1.1f, 2f);
                        continue;
                    }
                    if (Vector2.Distance(p, c) < 1.2f) continue;   // the open grave itself stays clear
                    Put(DFA + "Props/" + Pick(Stones), tProps, new Vector3(p.x, -0.06f, p.y), yaw, R(1.05f, 1.3f), true, false, 1f, R(-7f, 7f));
                    Blocker($"Stone_{pi}_{si}", p.x, p.y, 0.45f, 2f);
                    if (rng.NextDouble() < 0.3)
                        Put(DFA + "Props/" + Pick("SM_Prop_Tomb_Stone_05", "SM_Prop_Tomb_Stone_06"), tDress, new Vector3(p.x - r.x * 1.5f, -0.05f, p.y - r.y * 1.5f), yaw + R(-8, 8), 0.8f, false);
                }
            Put(DFO + "Props/SM_Prop_Coffin_01_Damaged_01", tDress, new Vector3(c.x + k.x * 1.6f, 0, c.y + k.y * 1.6f), R(0, 360), 1f, false);
        }
        foreach (var g in new[] { GraveSpawns[4], GraveSpawns[5] })
        {
            Put(DFA + "Props/SM_Prop_Tomb_Stone_01", tProps, new Vector3(g.x, -0.05f, g.y + 1.9f), R(-15, 15) + 180, 1.2f, true, false, 1f, R(-6f, 6f));
            Blocker("Stone_lone", g.x, g.y + 1.9f, 0.45f, 2f);
        }
        // every grave-burst point seeps wightfire: a low spirit pool (walkable) and a green light
        for (int i = 0; i < GraveSpawns.Length; i++)
        {
            var g = GraveSpawns[i];
            var pool = Put(DFO + "Environment/SM_Env_Spirit_Pool_01", tDress, new Vector3(g.x, -0.02f, g.y), R(0, 360), 0.42f, false);
            if (pool) { var s = pool.transform.localScale; pool.transform.localScale = new Vector3(s.x, s.y * 0.35f, s.z); }
            PointLight(tLights, "Light_Wight_Grave_" + (i + 1), new Vector3(g.x, 1.1f, g.y), Wight, 8.5f, 13f, false);
        }
        // a broken wagon just inside the south gate
        Put(DFA + "Props/SM_Prop_Wagon_01_Damaged_01", tProps, new Vector3(14.5f, 0, -32.6f), 80, 1f); Blocker("Wagon", 14.5f, -32.6f, 1.9f, 2f);
    }

    /// A roofless ruin of 2 x 3 wall modules with a doorway on the road side, corner buttresses and what is left of
    /// the roof beams. side: -1 west of the road, +1 east. Collision is one box.
    static void LychHouse(float cx, float cz, int side)
    {
        const float s = 1.3f, m = 2.5f * s;
        float xin = cx - side * m, xout = cx + side * m;
        string[] low = { "SM_Bld_Wall_Ruin_04", "SM_Bld_Wall_Ruin_05", "SM_Bld_Wall_Ruin_06" }, full = { "SM_Bld_Wall_Ruin_01", "SM_Bld_Wall_Ruin_02", "SM_Bld_Wall_Ruin_07" };
        for (int i = -1; i <= 1; i++)
        {
            float z = cz + i * m;
            Put(DFA + "Building/" + (i == 0 ? "SM_Bld_Wall_Door_Ruin_02" : "SM_Bld_Wall_Window_Tall_02"), tArch, new Vector3(xin, 0, z), 90, s);
            if (i != side) Put(DFA + "Building/" + Pick(low), tArch, new Vector3(xout, 0, z), 90, s);          // one bay of the back wall has fallen
        }
        for (int j = 0; j < 2; j++)
        {
            float x = cx + (j - 0.5f) * m;
            Put(DFA + "Building/SM_Bld_Wall_Window_Tall_03", tArch, new Vector3(x, 0, cz - 1.5f * m), 0, s);          // the south gable still stands to its full height
            if (j == (side > 0 ? 0 : 1)) Put(DFA + "Building/" + Pick(low), tArch, new Vector3(x, 0, cz + 1.5f * m), 0, s);
        }
        foreach (var (dx, dz) in new[] { (-1f, -1.5f), (1f, -1.5f), (-1f, 1.5f), (1f, 1.5f) })
        {
            // gothic corner piers with pinnacles instead of plain brick buttresses
            Put(DFA + "Building/SM_Bld_Pillar_05", tArch, new Vector3(cx + dx * m, 0, cz + dz * m), 0, 1.15f);
            Put(DFA + "Building/SM_Bld_Topper_01", tArch, new Vector3(cx + dx * m, 6f * 1.15f - 0.1f, cz + dz * m), 90, 0.42f);
        }
        // gargoyles watch the road from the wall-head, a bell still hangs from the roof beam, lamps burn at the door
        foreach (float gz in new[] { -1f, 1f })
        {
            Put(DFA + "Props/SM_Prop_Gargoyle_Statue_01", tArch, new Vector3(xin, 4.5f * s - 0.05f, cz + gz * m), -90 * side, 1.1f);
            var lamp = Put(DFA + "Props/SM_Prop_Lamp_Hanging_01", tProps, new Vector3(xin - side * 0.55f, 2.3f, cz + gz * 1.9f), 0, 1.5f, false);
            PointLight(tLights, "Light_Torch_LychLamp", new Vector3(xin - side * 0.8f, 2.6f, cz + gz * 1.9f), Torch, 7f, 9f);
        }
        Put(DFA + "Props/SM_Prop_Bell_Large_01", tArch, new Vector3(cx, 3.0f * s - 2.1f, cz - 0.9f * m), 20, 1.3f);
        Put(DFA + "Environment/SM_Env_Vine_Draped_01", tDress, new Vector3(xin - side * 0.55f, 2.7f, cz - m), 90, 1.4f, false);
        Put(DFA + "Environment/SM_Env_Vine_Draped_01", tDress, new Vector3(cx + side * 0.8f, 4.4f, cz - 1.5f * m - 0.55f), 0, 1.5f, false);
        Put(DFA + "Props/SM_Prop_Candelabra_03", tProps, new Vector3(cx + side * 1.9f, 0, cz - 2.7f), 0, 1f);
        Put(DFA + "Props/SM_Prop_Statue_People_01", tProps, new Vector3(cx - side * 0.9f, 0, cz - 3.4f), 0, 1.3f);
        PointLight(tLights, "Light_Torch_Lych", new Vector3(cx, 2.3f, cz - 0.8f), Torch, 9f, 15f);                    // candle-light inside, spilling through the windows
        Put(DFA + "Building/SM_Bld_Beam_02", tArch, new Vector3(cx, 3.0f * s - 0.1f, cz - 0.9f * m), 0, 1.3f);
        Put(DFA + "Building/SM_Bld_Beam_Broken_01", tArch, new Vector3(cx - side * 1.2f, 3.0f * s - 0.1f, cz + 0.5f * m), 6, 1.3f);
        Put(DFA + "Props/SM_Prop_Tomb_02", tProps, new Vector3(cx + side * 0.6f, 0, cz - 0.6f), 0, 1f);
        Put(DFO + "Environment/SM_Env_Rubble_Pile_02", tDress, new Vector3(cx + side * 1.4f, 0, cz + 2.8f), R(0, 360), 1.3f, false);
        Put(DFA + "Props/SM_Prop_Flag_Dark_01", tProps, new Vector3(xin - side * 1.0f, 0, cz + 2.4f), -90 * side, 1.5f, false);
        Blocker("LychStandard", xin - side * 1.0f, cz + 2.4f, 0.35f, 4f);
        Wall("Lych_" + (side < 0 ? "W" : "E"), new Vector3(cx, 0, cz - 1.5f * m), new Vector3(cx, 0, cz + 1.5f * m), 2f * m + 0.6f, 5f);
    }

    static void Statue(float x, float z, float yaw, string name, float scale)
    {
        var plinth = Put(DFA + "Building/SM_Bld_Pillar_03", tProps, new Vector3(x, 0, z), yaw, 1f);
        if (plinth) { plinth.transform.localScale = new Vector3(1.25f, 0.5f, 1.25f); var b = BoundsOf(plinth); plinth.transform.position += new Vector3(x - b.center.x, -b.min.y, z - b.center.z); }
        float top = plinth ? BoundsOf(plinth).max.y : 0;
        Put(DFA + "Props/" + name, tProps, new Vector3(x, top - 0.05f, z), yaw, scale);
        Blocker("Statue", x, z, 1.6f, 5f);
    }

    // ------------------------------------------------------------------ dressing (no blockers, nothing tall inside the hold ring)

    static void Dressing()
    {
        // flagstones along the road, denser on the causeway
        for (float z = -34f; z < 34f; z += R(2.6f, 4.4f))
        {
            if (z > 14 && rng.NextDouble() < 0.5) z -= 1.2f;
            float x = RoadX(z) + R(-2.4f, 2.4f);
            if (Mathf.Abs(x) < 0.9f && Mathf.Abs(z) < 0.9f) continue;
            Put(DFO + "Environment/" + Pick("SM_Env_Path_Tiles_01", "SM_Env_Path_Tiles_02", "SM_Env_Path_Tiles_03", "SM_Env_Path_Tiles_04", "SM_Env_Path_Tiles_05"), tDress, new Vector3(x, -0.10f, z), R(0, 360), R(0.75f, 1.0f), false);
        }
        // grass and ferns: everywhere but the road and the hold ring; denser along the edges
        int grass = 0, tries = 0;
        while (grass < 190 && tries++ < 6000)
        {
            float x = R(-26f, 34f), z = R(-34f, 34f); float d = Mathf.Sqrt(x * x + z * z);
            if (d < 14f || Mathf.Abs(x - RoadX(z)) < 4.5f) continue;
            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            if (edge < 26f && rng.NextDouble() < 0.5) continue;
            if (!Clear(x, z, 0.3f)) continue;
            string n = rng.NextDouble() < 0.22 ? Pick(DFA + "Environment/SM_Env_Plant_Fern_01", DFA + "Environment/SM_Env_Plant_Fern_02")
                : rng.NextDouble() < 0.35 ? Pick(SWE + "SM_Env_Grass_Swamp_01", SWE + "SM_Env_Grass_Swamp_02", SWE + "SM_Env_Grass_Swamp_03", SWE + "SM_Env_SwampGrass_Small_01")
                : Pick(DFA + "Environment/SM_Env_Plant_Grass_01", DFA + "Environment/SM_Env_Plant_Grass_02", DFA + "Environment/SM_Env_Plant_Grass_02", DFA + "Environment/SM_Env_Plant_Grass_Patch_01");
            Put(n, tDress, new Vector3(x, -0.05f, z), R(0, 360), R(0.6f, 1.05f), false);
            grass++;
        }
        // thorn bushes against the cliffs, the fence and the wall
        for (int i = 0; i < 26; i++)
        {
            int side = 1 + i % 3; float t = R(-30f, 30f);
            float x = side == 1 ? R(31.5f, 34f) : t, z = side == 2 ? R(-34.3f, -32.5f) : side == 3 ? R(30f, 34f) : t;
            if (Mathf.Abs(x) < 6 || EdgeSpawns.Any(s => Vector2.Distance(s, new Vector2(x, z)) < 4.5f) || !Clear(x, z, 0.5f)) continue;
            Put(DFO + "Environment/" + Pick("SM_Env_Bush_Dead_01", "SM_Env_Bush_Dead_02", "SM_Env_Bush_Dead_03", "SM_Env_Bush_Dead_04"), tDress, new Vector3(x, -0.05f, z), R(0, 360), R(1.1f, 1.7f), false);
        }
        // bones: in the plots, at the foot of the gate, along the chapel wall; a few flat in the open field
        var bonePts = new List<Vector2>();
        foreach (var p in Plots) for (int i = 0; i < 5; i++) bonePts.Add(p + new Vector2(R(-5, 5), R(-5, 5)));
        for (int i = 0; i < 8; i++) bonePts.Add(new Vector2(R(-9, 9), R(30f, 34f)));
        for (int i = 0; i < 6; i++) bonePts.Add(new Vector2(R(31, 34), R(-6, 24)));
        for (int i = 0; i < 6; i++) bonePts.Add(new Vector2(R(-11, 11), R(-11, 11)));
        foreach (var p in bonePts)
        {
            if (!Clear(p.x, p.y, 0.4f)) continue;
            bool open = p.magnitude < 14f;
            string n = open ? Pick(DFA + "Props/SM_Prop_Bone_Pile_02", DFO + "Environment/SM_Env_Bones_03")
                : Pick(DFA + "Props/SM_Prop_Bone_Pile_01", DFA + "Props/SM_Prop_Bone_Pile_02", DFA + "Props/SM_Prop_Skull_Pile_02", DFA + "Props/SM_Prop_Body_Skeleton_01", DFA + "Props/SM_Prop_Body_Skeleton_02", DFO + "Props/SM_Prop_Skull_Pile_02");
            var go = Put(n, tDress, new Vector3(p.x, -0.02f, p.y), R(0, 360), 1f, false);
            if (go && open) { var b = BoundsOf(go); if (b.size.y > 0.4f) go.transform.localScale *= 0.4f / b.size.y; }
        }
        // small rocks at the foot of the cliffs and around the ruin islands
        for (int i = 0; i < 22; i++)
        {
            float x, z;
            if (i < 8) { x = R(32f, 34.2f); z = R(-28, -9); }
            else if (i < 15) { x = -22 + R(-4.5f, 4.5f); z = 1 + R(-4.5f, 4.5f); } else { x = 24 + R(-4.5f, 4.5f); z = 2 + R(-4.5f, 4.5f); }
            if (!Clear(x, z, 0.3f)) continue;
            Put(DFA + "Environment/" + Pick("SM_Env_Rocks_Small_01", "SM_Env_Rocks_Small_02", "SM_Env_Rock_03"), tDress, new Vector3(x, -0.05f, z), R(0, 360), R(0.8f, 1.3f), false);
        }
        // round 15: low clutter to read from above (no colliders, nothing over knee height, none in the hold ring or on the road)
        int clutter = 0; tries = 0;
        while (clutter < 150 && tries++ < 5000)
        {
            float x = R(-26f, 34f), z = R(-34f, 34f); float d = Mathf.Sqrt(x * x + z * z);
            if (d < 14.5f || Mathf.Abs(x - RoadX(z)) < 3.6f || !Clear(x, z, 0.3f)) continue;
            bool stone = clutter % 5 < 2;
            var go = Put(stone ? DFA + "Environment/" + Pick("SM_Env_Rocks_Small_02", "SM_Env_Rocks_Small_01", "SM_Env_Rock_03") : DFA + "Environment/SM_Env_Plant_Grass_02", tDress, new Vector3(x, -0.04f, z), R(0, 360), stone ? R(0.35f, 0.6f) : R(0.5f, 0.8f), false);
            if (go && stone) { var b = BoundsOf(go); if (b.size.y > 0.22f) go.transform.localScale *= 0.22f / b.size.y; }
            clutter++;
        }
        // rubble at the foot of the north wall and by the posterns
        foreach (float x in new[] { -19f, 19f, -27f, 12.5f, -13f })
            Put(DFO + "Environment/" + Pick("SM_Env_Rubble_Pile_01", "SM_Env_Rubble_Pile_03", "SM_Env_Rubble_Brick_02"), tDress, new Vector3(x + R(-1.5f, 1.5f), 0, WallZ - R(1.0f, 2.2f)), R(0, 360), 1.5f, false);
        // blood-red crystals growing from the wall's foot: the Court's forges bleed through
        foreach (var (x, z, s) in new[] { (-16f, 33.6f, 1.5f), (-17.2f, 34.1f, 0.9f), (16.5f, 33.7f, 1.4f), (17.6f, 34.0f, 1.0f), (-27.5f, 31.5f, 1.2f) })
            Put(DFO + "Props/" + Pick("SM_Prop_Crystal_01", "SM_Prop_Crystal_02"), tDress, new Vector3(x, -0.1f, z), R(0, 360), s, false, false, 1f, R(-12f, 12f));
        PointLight(tLights, "Light_Blood_W", new Vector3(-16.4f, 1.3f, 32.8f), Blood, 8f, 12f, false);
        PointLight(tLights, "Light_Blood_E", new Vector3(16.9f, 1.3f, 32.8f), Blood, 8f, 12f, false);
    }

    // ------------------------------------------------------------------ backdrop

    static void Backdrop()
    {
        Tower(-21, 58, 4, 1.7f, tBack, false); Tower(6, 68, 5, 1.9f, tBack, false); Tower(27, 55, 3, 1.6f, tBack, false);
        // wightfire in the far towers' crowns, so the fortress reads as awake
        foreach (var (x, y, z) in new[] { (-21f, 42f, 58f), (6f, 58f, 68f), (27f, 30f, 55f) })
        {
            EmberCore(new Vector3(x, y, z - 4.5f), Wight, 0.9f);
            PointLight(tLights, "Light_Wight_FarTower", new Vector3(x, y, z - 6f), Wight, 26f, 60f, false);
        }
        Put(DFA + "Environment/SM_Env_BackgroundHill_01", tBack, new Vector3(48, -2, 128), 20, 6.5f, false);
        Put(DFA + "Environment/SM_Env_BackgroundHill_02", tBack, new Vector3(70, -2, 105), 140, 7f, false);
        Put(DFA + "Environment/SM_Env_BackgroundHill_02", tBack, new Vector3(100, -2, -20), 60, 6f, false);
        Put(DFA + "Environment/SM_Env_BackgroundHill_01", tBack, new Vector3(20, -2, -110), 90, 5.5f, false);
        Put(DFA + "Environment/SM_Env_BackgroundHill_02", tBack, new Vector3(-60, -2, -105), 10, 6f, false);
        // a far ring of mountains so no horizon is ever bare (kept low in the north: the moon hangs there)
        foreach (float a in new[] { 15f, 75f, 135f, 195f, 255f, 315f })
        {
            float rad = a * Mathf.Deg2Rad;
            Put(DFO + "Environment/SM_Env_MountainRange_01", tBack, new Vector3(Mathf.Sin(rad) * 210f, -3f, Mathf.Cos(rad) * 210f), R(0, 360), R(5.2f, 6.8f), false);
        }
        string[] treeSet = { DFA + "Environment/SM_Env_Tree_Dead_04", DFA + "Environment/SM_Env_Tree_Dead_03", DFO + "Environment/SM_Env_Tree_Dead_02", DFA + "Environment/SM_Env_Tree_Dead_02" };
        for (int i = 0; i < 12; i++)
        {
            float x = -30f + i * 6.8f + R(-1.6f, 1.6f), z = R(-58f, -50f);
            if (Mathf.Abs(x) < 5f) continue;
            string p = Pick(treeSet);
            Put(p, tBack, new Vector3(x, 0.4f, z), R(0, 360), (p.EndsWith("Dead_04") ? 0.75f : 1.1f) * R(0.9f, 1.2f), false);
        }
        foreach (var (x, z, s) in new[] { (44f, -41f, 1.25f), (52f, -30f, 1.1f) })
            Put(DFA + "Environment/" + Pick("SM_Env_Rock_Cliff_03", "SM_Env_Rock_Cliff_01"), tBack, new Vector3(x, -1f, z), R(0, 360), s, false);
    }

    // ------------------------------------------------------------------ fires and lights

    enum Flame { Torch, Wight }

    /// A small HDR sphere inside a flame, so bloom gives every fire a hot core whatever the particle material does.
    static void EmberCore(Vector3 pos, Color c, float radius)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = "EmberCore"; Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(tFx, false); go.transform.position = pos; go.transform.localScale = Vector3.one * radius * 2f;
        var r = go.GetComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        string key = ColorUtility.ToHtmlStringRGB(c);
        r.sharedMaterial = Lit("World_Ember_" + key, c, 0f, c, 6f);
    }

    static void Fire(string name, float x, float z, Flame kind, float range, float intensity, bool big = false)
    {
        bool warm = kind == Flame.Torch;
        GameObject bowl;
        if (big) bowl = Put(DFO + "Props/SM_Prop_Brazier_02", tProps, new Vector3(x, 0, z), z > 0 ? 180 : 0, 1.1f);
        else if (warm)
        {
            bowl = Put(DFO + "Props/SM_Prop_Brazier_04", tProps, new Vector3(x, 0, z), R(0, 360), 1.45f);
            if (bowl) { var b0 = BoundsOf(bowl); Put(DFO + "Props/SM_Prop_Brazier_04_Insert_01", tProps, new Vector3(x, b0.max.y - 0.22f, z), 0, 1.45f, false); }
        }
        else bowl = Put(DFO + "Props/SM_Prop_Brazier_03", tProps, new Vector3(x, 0, z), R(0, 360), 1.3f);
        float top = bowl ? BoundsOf(bowl).max.y : 1.4f;
        if (big) top *= 0.62f;                                   // the big brazier's bowl sits below its spikes
        Blocker(name, x, z, big ? 1.1f : 0.5f, 2f);
        var fx = Put(DFO + (big ? "FX/FX_Fire_Large_01" : "FX/FX_Fire_01"), tFx, new Vector3(x, top - 0.1f, z), 0, warm ? 1.1f : 1.2f, false, true);
        if (fx) { fx.name = "Flame_" + name; if (!warm) TintParticles(fx, Wight); }
        PointLight(tLights, (warm ? "Light_Torch_" : "Light_Wight_") + name, new Vector3(x, top + 0.8f, z), warm ? Torch : Wight, range, intensity);
    }

    static void Fires()
    {
        // warm behind you: the south gate, the crypts, the camp
        Fire("S1", -4.6f, -32.0f, Flame.Torch, 13, 26); Fire("S2", 4.6f, -32.0f, Flame.Torch, 13, 26);
        Fire("S3", -5.0f, -21.2f, Flame.Torch, 11, 20); Fire("S4", 5.0f, -21.2f, Flame.Torch, 11, 20);
        Fire("S5", -19f, -33.0f, Flame.Torch, 10, 16); Fire("S6", 26f, -32.5f, Flame.Torch, 10, 16);
        PointLight(tLights, "Light_Torch_Camp_W", new Vector3(-12f, 2.2f, -41f), Torch, 18f, 34f);
        PointLight(tLights, "Light_Torch_Camp_E", new Vector3(12f, 2.2f, -41f), Torch, 18f, 34f);
        var camp = Put(DFO + "FX/FX_Fire_Large_01", tFx, new Vector3(0.5f, 0.5f, -42f), 0, 1.3f, false, true); if (camp) camp.name = "Flame_Camp";
        Put(DFA + "Props/SM_Prop_Pyre_02", tBack, new Vector3(0.5f, 0.05f, -42f), 0, 0.8f);
        PointLight(tLights, "Light_Torch_Campfire", new Vector3(0.5f, 2.0f, -42f), TorchDeep, 20f, 40f);
        // wightfire ahead: the gate and the causeway
        Fire("N1", -6.0f, 32.6f, Flame.Wight, 16, 40, true); Fire("N2", 6.0f, 32.6f, Flame.Wight, 16, 40, true);
        Fire("N3", -6.5f, 25f, Flame.Wight, 11, 20); Fire("N4", 6.5f, 25f, Flame.Wight, 11, 20);
        Fire("N5", -6.5f, 17f, Flame.Wight, 10, 16); Fire("N6", 6.5f, 17f, Flame.Wight, 10, 16);
        // the gate's throat glows: a wash of green from inside the arch
        PointLight(tLights, "Light_Wight_GateThroat", new Vector3(0, 4.2f, WallZ + 1.5f), Wight, 18f, 46f, false);
        PointLight(tLights, "Light_Wight_GateFace", new Vector3(0, 9f, WallZ - 5f), WightDeep, 22f, 30f, false);
        var spirit = Put(DFO + "FX/FX_SpiritFire_01", tFx, new Vector3(0, 0.2f, WallZ + 3.2f), 0, 0.8f, false, true); if (spirit) spirit.name = "Flame_GateSpirit";
    }

    static void Air()
    {
        foreach (var (x, z) in new[] { (-17f, 13f), (17f, 13f), (17f, -14f), (-17f, -14f), (24f, 24f), (0f, 22f) })
        {
            var f = Put(DFA + "FX/FX_Fireflies_01", tFx, new Vector3(x, 1.2f, z), 0, 1f, false, true);
            if (f) { f.name = "WightMotes"; TintParticles(f, Wight); }
        }
        foreach (var (x, z) in new[] { (-10f, 60f), (18f, 62f), (56f, 10f) })   // mist beyond the walls only
            TintParticles(Put(DFA + "FX/FX_Fog_01", tFx, new Vector3(x, 0.6f, z), 0, 1f, false, true), Hex("3A5E9A"), 0.5f);
        var embers = Put(DFA + "FX/FX_Fire_Embers_Large_01", tFx, new Vector3(0.5f, 0.6f, -42f), 0, 1f, false, true);
        var bats = Put(DFA + "FX/FX_Bats_01", tFx, new Vector3(0, 22f, 40f), 0, 1f, false, true);
    }

    // ------------------------------------------------------------------ collision boundary and markers

    static void Boundary()
    {
        const float t = 1.5f, o = Half + t / 2, c = 27f;
        Wall("North", new Vector3(-c, 0, o), new Vector3(c, 0, o)); Wall("South", new Vector3(-c, 0, -o), new Vector3(c, 0, -o));
        Wall("East", new Vector3(o, 0, -c), new Vector3(o, 0, c)); Wall("West", new Vector3(-o, 0, -c), new Vector3(-o, 0, c));
        float d = t / 2 * 0.7071f;
        Wall("NE", new Vector3(c - 1 + d, 0, Half + d), new Vector3(Half + d, 0, c - 1 + d)); Wall("NW", new Vector3(-c + 1 - d, 0, Half + d), new Vector3(-Half - d, 0, c - 1 + d));
        Wall("SE", new Vector3(c - 1 + d, 0, -Half - d), new Vector3(Half + d, 0, -c + 1 - d)); Wall("SW", new Vector3(-c + 1 - d, 0, -Half - d), new Vector3(-Half - d, 0, -c + 1 - d));
    }

    static void Markers()
    {
        var bm = root.gameObject.AddComponent<BattleMarkers>();
        bm.provinceId = "cold_harrow"; bm.provinceName = "Cold Harrow"; bm.centre = Vector3.zero; bm.radius = 33f; bm.halfExtents = new Vector2(Half, Half);
        bm.heroStart = Marker("HeroStart", 0, -30, 0);                 // forward = +z: facing the gate
        Marker("Banner", 0, 0, 0);
        bm.gate = Marker("Gate", 0, WallZ - 0.4f, 180);                // where the gate stands, facing the field
        bm.captainSpot = Marker("CaptainSpot", 0, 27, 180);
        var edge = new List<Transform>(); var grave = new List<Transform>();
        for (int i = 0; i < EdgeSpawns.Length; i++) edge.Add(Marker($"Spawn_Edge_{i + 1:00}", EdgeSpawns[i].x, EdgeSpawns[i].y, YawTo(EdgeSpawns[i].x, EdgeSpawns[i].y, 0, 0)));
        for (int i = 0; i < GraveSpawns.Length; i++) grave.Add(Marker($"Spawn_Grave_{i + 1:00}", GraveSpawns[i].x, GraveSpawns[i].y, YawTo(GraveSpawns[i].x, GraveSpawns[i].y, 0, 0)));
        bm.edgeSpawns = edge.ToArray(); bm.graveSpawns = grave.ToArray();
    }

    // ------------------------------------------------------------------ lighting: moon, dusk fill, ambient, fog, sky, post

    public static readonly Vector3 MoonDir = new Vector3(-0.3585f, 0.2079f, 0.9101f).normalized;   // where the moon hangs: low, left of the gate towers (seen from the hero start between the west crypt and the west tower)

    static void Lighting()
    {
        // Gravemarch's rig is three directional lights, each with a meaning (Synty's demos use one cyan or white key):
        // 1. the moon: lavender, from the north-west, the only shadow caster
        var sunGo = new GameObject("Moon"); sunGo.transform.SetParent(tSky, false);
        var sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.color = Hex("A99BFF"); sun.intensity = MoonIntensity;
        sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.78f; sunGo.transform.rotation = Quaternion.Euler(40, 150, 0);
        RenderSettings.sun = sun;
        // 2. the Wightlight: the Court's beacon behind the gate throws a low green rim across the whole field from the north
        var rimGo = new GameObject("WightRim"); rimGo.transform.SetParent(tSky, false);
        var rim = rimGo.AddComponent<Light>(); rim.type = LightType.Directional; rim.color = Wight; rim.intensity = RimIntensity; rim.shadows = LightShadows.None;
        rimGo.transform.rotation = Quaternion.Euler(14, 180, 0);
        // 3. the ember dusk behind us: a weak plum fill from the south, so what faces the camera never goes black
        var fillGo = new GameObject("EmberFill"); fillGo.transform.SetParent(tSky, false);
        var fill = fillGo.AddComponent<Light>(); fill.type = LightType.Directional; fill.color = Hex("C8527A"); fill.intensity = FillIntensity; fill.shadows = LightShadows.None;
        fillGo.transform.rotation = Quaternion.Euler(32, 8, 0);
        WorldKit.Wightlight(tSky, new Vector3(0, 6f, WallZ + 14f), 22f, 120f);

        RenderSettings.skybox = WorldSky.Build("ColdHarrow_Sky", MoonDir, 1);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("33299A") * AmbientMul;
        RenderSettings.ambientEquatorColor = Hex("1A4C6C") * AmbientMul;
        RenderSettings.ambientGroundColor = Hex("301644") * AmbientMul;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 55f; RenderSettings.fogEndDistance = 300f;
        RenderSettings.fogColor = Hex("122C54");
        RenderSettings.reflectionIntensity = 0.5f;
        RenderSettings.subtractiveShadowColor = Hex("2A2F6B");

        PostVolume(tSky, "ColdHarrow_PostProfile", new Grade
        {
            exposure = Exposure, contrast = 22f, saturation = 12f,
            shadows = new Vector4(0.95f, 0.98f, 1.10f, 0f), highlights = new Vector4(1.04f, 1.0f, 0.96f, 0f),
            bloom = 0.7f, bloomThreshold = 1.0f, bloomScatter = 0.7f, vignette = 0.3f, vignetteColor = Hex("05030F"),
        });
    }

    // tuned by render (docs/shots/world)
    const float MoonIntensity = 1.45f, RimIntensity = 0.42f, FillIntensity = 0.24f, AmbientMul = 0.8f, Exposure = 0.2f;

    // ------------------------------------------------------------------ renders

    // ------------------------------------------------------------------ the title backdrop

    public const string TitleScenePath = SceneDir + "Title_WightGate.unity";
    const int TitlePose = 0;       // the pose saved into the scene; the others are rendered as alternatives
    static readonly (Vector3 pos, float yaw, float pitch, float fov)[] TitlePoses =
    {
        (new Vector3(-10f, 3.0f, -20f), -22f, -7f, 55f),   // across the south-west graves: gate and beacon at the right edge, open sky in the upper middle
        (new Vector3(-10f, 3.0f, -20f), -15f, -7f, 55f),   // the same, turned a little toward the gate
        (new Vector3(-14f, 4.5f, -27f), -20f, -5f, 55f),   // further back and higher
    };

    /// A copy of the battlefield for the title, options and credits screens: no gameplay parts, no fire across the
    /// gate, and a fixed camera "TitleCamera" framed so the bright beacon is off to one side and the upper middle is sky.
    public static void BuildTitle()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var rootGo = GameObject.Find("Battle_ColdHarrow"); rootGo.name = "Title_WightGate";
        foreach (var n in new[] { "Flame_GateSpirit", "Flame_N1", "Flame_N2" }) { var g = GameObject.Find(n); if (g) Object.DestroyImmediate(g); }
        var bm = rootGo.GetComponent<BattleMarkers>(); if (bm) Object.DestroyImmediate(bm);
        foreach (var n in new[] { "Markers", "Blockers", "Ground" }) { var t = rootGo.transform.Find(n); if (t) Object.DestroyImmediate(t.gameObject); }
        // the far tower that would stand in the upper middle of the frame is taken out, with its fire and light
        foreach (var grp in new[] { "Backdrop", "Fx", "Lights" })
        {
            var gt = rootGo.transform.Find(grp); if (!gt) continue;
            var kill = new List<GameObject>();
            foreach (Transform ch in gt) { var q = ch.position; if (new Vector2(q.x + 21f, q.z - 56f).magnitude < 11f) kill.Add(ch.gameObject); }
            foreach (var k in kill) Object.DestroyImmediate(k);
        }
        // the blood crystals at the wall's foot glow red and blue in the middle of this frame: out, with their lights
        foreach (var t in rootGo.GetComponentsInChildren<Transform>())
            if (t && (t.name.StartsWith("SM_Prop_Crystal") || t.name.StartsWith("Light_Blood"))) Object.DestroyImmediate(t.gameObject);
        // the moon is turned out of the frame: the upper middle belongs to the logo
        var srcSky = RenderSettings.skybox;
        if (srcSky) RenderSettings.skybox = Mat("Title_Sky", "Skybox/Panoramic", m => { m.CopyPropertiesFromMaterial(srcSky); m.SetFloat("_Rotation", 70f); });
        var cgo = new GameObject("TitleCamera"); cgo.transform.SetParent(rootGo.transform, false);
        var cam = cgo.AddComponent<Camera>(); cam.nearClipPlane = 0.1f; cam.farClipPlane = 600; cam.clearFlags = CameraClearFlags.Skybox; cam.allowHDR = true;
        var data = cgo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        void Pose(int i) { var p = TitlePoses[i]; cam.fieldOfView = p.fov; cgo.transform.SetPositionAndRotation(p.pos, Quaternion.Euler(p.pitch, p.yaw, 0)); }
        string outDir = Path.GetFullPath(ShotDir + "/title"); Directory.CreateDirectory(outDir);
        SimulateParticles(6f);
        Pose(0); WarmUp(cam, outDir);
        for (int i = 0; i < TitlePoses.Length; i++) { Pose(i); Shot(cam, outDir, "title_backdrop_pose_" + i + (i == TitlePose ? "_in_scene" : "")); }
        Pose(TitlePose);
        Directory.CreateDirectory("Assets/Gravemarch/World/Renders");
        Shot(cam, Path.GetFullPath("Assets/Gravemarch/World/Renders"), "title_backdrop", 3840, 2160);      // the still the UI uses behind title, options and credits
        EditorSceneManager.SaveScene(scene, TitleScenePath, true);
        AssetDatabase.Refresh();
        Debug.Log("[BattleBuilder] title backdrop " + TitleScenePath);
    }

    static void Orbit(Camera cam, Vector3 heroPos, float yaw, float pitch, float back = 5.5f)
    {
        var rot = Quaternion.Euler(pitch, yaw, 0);
        var pivot = heroPos + Vector3.up * 1.55f + rot * Vector3.right * 0.35f;
        cam.transform.SetPositionAndRotation(pivot - rot * Vector3.forward * back, rot);
    }

    public static void Render()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        string outDir = Path.GetFullPath(ShotDir); Directory.CreateDirectory(outDir);
        var cam = new GameObject("ShotCamera").AddComponent<Camera>();
        cam.fieldOfView = 60; cam.nearClipPlane = 0.1f; cam.farClipPlane = 600; cam.clearFlags = CameraClearFlags.Skybox; cam.allowHDR = true;
        var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        // no stand-in figure: the cameras sit where the game camera would (5.5 m behind and above a 1.8 m hero)
        void Hero(Vector3 p) { }

        SimulateParticles(6f);
        Hero(new Vector3(0, 0, -30)); Orbit(cam, new Vector3(0, 0, -30), 0, 11);
        WarmUp(cam, outDir);

        // 1. from the hero start toward the Wight Gate
        Shot(cam, outDir, "battle_01_gameplay_start");
        // 2. mid-field, looking north-west: the marsh edge and the gate towers
        Hero(new Vector3(4, 0, -6)); Orbit(cam, new Vector3(4, 0, -6), -52, 12);
        Shot(cam, outDir, "battle_02_gameplay_marsh");
        // 3. the landmark: the Wight Gate from the causeway
        Hero(new Vector3(1.5f, 0, 14));
        cam.transform.position = new Vector3(-4.5f, 2.3f, 8.5f); cam.transform.LookAt(new Vector3(0.5f, 8.2f, 36));
        Shot(cam, outDir, "battle_03_landmark_wight_gate");
        // 4. east: the chapel ruin and its hexfire
        Hero(new Vector3(13, 0, 8)); Orbit(cam, new Vector3(13, 0, 8), 72, 11);
        Shot(cam, outDir, "battle_04_gameplay_chapel");
        // 5. at the centre, looking back south: our gates and camp
        Hero(new Vector3(0, 0, -10)); Orbit(cam, new Vector3(0, 0, -10), 180, 11);
        Shot(cam, outDir, "battle_05_gameplay_looking_south");
        // 6. the marsh from its bank
        Hero(new Vector3(-25, 0, -13)); Orbit(cam, new Vector3(-25, 0, -13), -84, 9);
        Shot(cam, outDir, "battle_06_gameplay_marsh_bank");
        // 7. at a marsh mouth, looking out over the water the dead climb out of
        Hero(new Vector3(-31.5f, 0, 8)); Orbit(cam, new Vector3(-31.5f, 0, 8), -90, 8);
        Shot(cam, outDir, "battle_07_gameplay_marsh_mouth");
        // 0. top-down plan, lit as in game (fog off so the far side is not veiled), with spawn dots
        Hero(new Vector3(0, 0, -30));
        RenderSettings.fog = false;
        cam.orthographic = true; cam.orthographicSize = 46; cam.farClipPlane = 600; cam.transform.position = new Vector3(-3, 200, 0); cam.transform.rotation = Quaternion.Euler(90, 0, 0);
        Shot(cam, outDir, "battle_00_top_down_clean", 1600, 1600);
        foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)) if (c.name.StartsWith("B_")) Gizmo(c);
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name.StartsWith("Spawn_") || t.name == "HeroStart" || t.name == "CaptainSpot") Dot(t);
        Shot(cam, outDir, "battle_00_top_down_markers", 1600, 1600);
        Debug.Log("[BattleBuilder] renders in " + outDir);
        // nothing is saved: the camera and the gizmos exist only for the renders
    }

    static Material gizmoMat;
    static void Gizmo(Collider c)
    {
        var go = GameObject.CreatePrimitive(c is CapsuleCollider ? PrimitiveType.Cylinder : PrimitiveType.Cube); Object.DestroyImmediate(go.GetComponent<Collider>());
        if (c is CapsuleCollider cc) { go.transform.position = c.transform.position + Vector3.up * 60; go.transform.localScale = new Vector3(cc.radius * 2, 0.05f, cc.radius * 2); }
        else { var bc = (BoxCollider)c; go.transform.SetPositionAndRotation(c.transform.position + Vector3.up * 60, c.transform.rotation); go.transform.localScale = new Vector3(0.4f, 0.05f, bc.size.z); }
        go.GetComponent<Renderer>().sharedMaterial = gizmoMat ? gizmoMat : (gizmoMat = UnlitColor(new Color(1f, 0.25f, 0.2f)));
    }
    static void Dot(Transform t)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.position = t.position + Vector3.up * 61; go.transform.localScale = new Vector3(1.6f, 0.05f, 1.6f);
        go.GetComponent<Renderer>().sharedMaterial = UnlitColor(t.name.StartsWith("Spawn_Edge") ? new Color(0.3f, 0.8f, 1f) : t.name.StartsWith("Spawn_Grave") ? new Color(1f, 0.4f, 1f) : new Color(1f, 0.85f, 0.3f));
    }
}
