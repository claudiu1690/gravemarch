using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static WorldKit;

/// Round 26 (Core C, World; brief docs/briefs/r26_arena.md, spec r23_step5_spec.md section 3): KEEP TERRACE, the Arena's
/// battlefield in Harrowmark. A raised, moonlit terrace 45 m across (a square with 5 m corners cut off) high in the Pale
/// Court's keep, open sky. Its edge is a knee-high broken stone parapet over a 7.5 m drop; the invisible barrier is a box
/// on the parapet's own line, no farther out. Four stairs 8 m wide, one in the middle of each side, come up from the bailey
/// below; each stair head is closed to the hero by a visible violet ward line (layer Ignore Raycast: the hero meets it, the
/// walk grid and the dead do not). Six graves in the paving. The keep's walls and towers stand 22.5 m beyond the edge.
/// Camera rule (spec): inside the parapet nothing is taller than 1 m; within 15 m outside the edge, no piece rises higher
/// above the terrace than its distance from the edge (everything there stands on the bailey, 7.5 m down); beyond 15 m any
/// height. CheckCameraRule() measures it and writes the result into the build report.
/// Run: Tools\RunUnity.ps1 -Method TerraceBuilder.BuildAndRender. Scene: World/Scenes/Battle_KeepTerrace.unity.
public static class TerraceBuilder
{
    public const string TerracePath = SceneDir + "Battle_KeepTerrace.unity", BossPath = SceneDir + "Battle_PaleKeep.unity";
    /// Round 27: the boss dressing (spec r27 section 3): the Pale Keep. A 1 m dais takes the place of the far (north) stair,
    /// the throne stands 3 m beyond the edge (top 3 m above the terrace), Oath-bearer spots left, right and near.
    static bool boss;
    public static string ScenePath => boss ? BossPath : TerracePath;
    static string K => boss ? "PaleKeep" : "KeepTerrace";
    public const float DaisH = 1.0f, DaisHalf = 6f, DaisFront = 16.2f, StepFront = 14.7f;
    public static void BuildBoss() { boss = true; try { Build(); } finally { boss = false; } }
    public static void BuildBossAndRender() { boss = true; try { Build(); Render(); } finally { boss = false; } }
    static IEnumerable<Vector3> ActiveBowls => boss ? Bowls.Where(q => !(q.z > H - 0.1f && Mathf.Abs(Mathf.Abs(q.x) - 6f) < 0.1f)) : Bowls;
    static IEnumerable<(Vector3 head, Vector3 outDir, int side)> ActiveStairs => boss ? StairsNESW.Skip(1) : StairsNESW;
    /// The parapet's base height for a run: on the dais (boss dressing) the parapet stands on the dais's top.
    static float BaseY(Vector3 a, Vector3 b) => boss && a.z > H - 0.1f && b.z > H - 0.1f && Mathf.Abs((a.x + b.x) * 0.5f) < DaisHalf + 0.1f ? DaisH : 0f;
    static string ShotDir => boss ? "docs/shots/round27/core_c/editor_palekeep" : "docs/shots/round26/core_c/editor";
    const int Seed = 2611;
    public const float H = 22.5f, Cut = 5f, Drop = 7.5f, StairHalf = 4f, StairRun = 11.25f, LandD = 6f, KeepR = 45f, FS = 1.25f;
    const int Steps = 20;
    public static readonly Vector2 HeroStart = new Vector2(0, -12);
    public static readonly Vector2[] Graves = { new Vector2(-12, 12), new Vector2(12, 12), new Vector2(-14.5f, -1), new Vector2(14.5f, -1), new Vector2(-7, -16.5f), new Vector2(7, -16.5f) };
    public static readonly float[] ArcherX = { -16f, -11f, -6.5f, 6.5f, 11f, 16f };
    public const float ArcherZ = 19f;
    /// Eight fire bowls set into the parapet line (each takes the place of a railing piece): warm pools along every side.
    public static readonly Vector3[] Bowls = { new Vector3(-6, 0, -H), new Vector3(6, 0, -H), new Vector3(H, 0, -6), new Vector3(H, 0, 6), new Vector3(6, 0, H), new Vector3(-6, 0, H), new Vector3(-H, 0, 6), new Vector3(-H, 0, -6), new Vector3(-12, 0, -H), new Vector3(12, 0, -H), new Vector3(H, 0, -12), new Vector3(H, 0, 12), new Vector3(12, 0, H), new Vector3(-12, 0, H), new Vector3(-H, 0, 12), new Vector3(-H, 0, -12) };

    static Transform root, tArch, tParapet, tStairs, tProps, tBailey, tKeep, tBlock, tLights, tFx, tMarks, tSky;
    static readonly List<string> notes = new List<string>();
    static Material stoneMat, paveMat;
    public static float parapetDepth = 0.6f, parapetTop;

    // the octagon, counter-clockwise, and its eight sides (0 S, 2 E, 4 N, 6 W are the main sides with a stair)
    public static Vector3[] Corners => new[] {
        new Vector3(-H + Cut, 0, -H), new Vector3(H - Cut, 0, -H), new Vector3(H, 0, -H + Cut), new Vector3(H, 0, H - Cut),
        new Vector3(H - Cut, 0, H), new Vector3(-H + Cut, 0, H), new Vector3(-H, 0, H - Cut), new Vector3(-H, 0, -H + Cut) };
    /// Stairs in the order Core reads them: north (far side), east, south (the hero's side), west.
    public static readonly (Vector3 head, Vector3 outDir, int side)[] StairsNESW = {
        (new Vector3(0, 0, H), Vector3.forward, 4), (new Vector3(H, 0, 0), Vector3.right, 2), (new Vector3(0, 0, -H), Vector3.back, 0), (new Vector3(-H, 0, 0), Vector3.left, 6) };

    public static void BuildAndRender() { Build(); Render(); }

    public static void Build()
    {
        rng = new System.Random(Seed); notes.Clear(); missing.Clear();
        Directory.CreateDirectory(GenDir); Directory.CreateDirectory(SceneDir); AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        root = new GameObject(boss ? "Battle_PaleKeep" : "Battle_KeepTerrace").transform;
        tArch = Group(root, "Architecture"); tParapet = Group(root, "Parapet"); tStairs = Group(root, "Stairs"); tProps = Group(root, "Props");
        tBailey = Group(root, "Bailey"); tKeep = Group(root, "Keep"); tBlock = Group(root, "Blockers"); tLights = Group(root, "Lights");
        tFx = Group(root, "Fx"); tMarks = Group(root, "Markers"); tSky = Group(root, "Lighting");

        Materials();
        Paving();
        RetainingWalls();
        Stairs();
        Parapet();
        Graveyard();
        if (boss) DaisAndThrone();
        Bailey();
        Keep();
        Fires();
        Air();
        Collision();
        Markers();
        Lighting();

        foreach (var t in tBlock.GetComponentsInChildren<Transform>()) { if (!t.name.StartsWith("B_Ward")) t.gameObject.layer = 0; t.gameObject.isStatic = true; }
        notes.Add(MergeShadows(root, "KeepTerrace", tKeep, tBailey));
        notes.AddRange(CheckCameraRule());
        File.WriteAllLines(boss ? "docs/import/palekeep_report.txt" : "docs/import/terrace_report.txt", Stats("Keep Terrace build report (TerraceBuilder, seed " + Seed + ")", root, notes));
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[TerraceBuilder] built " + ScenePath + (missing.Count > 0 ? "  MISSING: " + string.Join(", ", missing) : ""));
    }

    // ------------------------------------------------------------------ helpers

    static float YawAlong(Vector3 d) => -Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg;   // local +x along d
    static Vector3 OutNormal(Vector3 a, Vector3 b) { var d = (b - a).normalized; var n = new Vector3(d.z, 0, -d.x); return Vector3.Dot(n, (a + b) * 0.5f) < 0 ? -n : n; }

    /// Places a prefab with its long axis along a run (a to b), fitted to height h, stretched to the run's length.
    static GameObject Span(string path, Transform parent, Vector3 a, Vector3 b, float h, float yOff = 0f, bool shadow = true)
    {
        var go = Put(path, parent, Vector3.zero, 0, 1, shadow); if (!go) return null;
        var bd = BoundsOf(go); bool alongZ = bd.size.z > bd.size.x;
        float len = (b - a).magnitude, s = h / Mathf.Max(0.01f, bd.size.y), L = (alongZ ? bd.size.z : bd.size.x) * s;
        var d = (b - a).normalized;
        go.transform.rotation = Quaternion.Euler(0, alongZ ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : YawAlong(d), 0);
        go.transform.localScale = alongZ ? new Vector3(s, s, s * len / L) : new Vector3(s * len / L, s, s);
        var c = (a + b) * 0.5f + Vector3.up * yOff; var nb = BoundsOf(go);
        go.transform.position += new Vector3(c.x - nb.center.x, c.y - nb.min.y, c.z - nb.center.z);
        return go;
    }

    static Mesh BoxMesh(List<(Vector3 min, Vector3 max)> boxes, float uvScale)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
        // round 31 (owner note 6, "the platform ... is missing textures on the side and on the last step"): the four side
        // faces were wound inside out, so from outside the camera saw through them to the far face's dark back. Each face
        // is now wound to face its own normal, and its texture is laid in world metres: across and up on the sides (stone
        // courses lie flat), across and along on the tops.
        void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 nn, Vector2 u0, Vector2 u1)
        {
            int i = v.Count; v.AddRange(new[] { p0, p1, p2, p3 }); n.AddRange(new[] { nn, nn, nn, nn });
            Vector2 U(Vector3 p) => (Mathf.Abs(nn.y) > 0.5f ? new Vector2(p.x, p.z) : Mathf.Abs(nn.z) > 0.5f ? new Vector2(p.x * -nn.z, p.y) : new Vector2(p.z * nn.x, p.y)) * uvScale;
            uv.AddRange(new[] { U(p0), U(p1), U(p2), U(p3) });
            bool cw = Vector3.Dot(Vector3.Cross(p2 - p0, p1 - p0), nn) > 0f;
            tr.AddRange(cw ? new[] { i, i + 2, i + 1, i, i + 3, i + 2 } : new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
        foreach (var (a, b) in boxes)
        {
            float k = uvScale;
            Quad(new Vector3(a.x, b.y, a.z), new Vector3(b.x, b.y, a.z), new Vector3(b.x, b.y, b.z), new Vector3(a.x, b.y, b.z), Vector3.up, new Vector2(a.x, a.z) * k, new Vector2(b.x, b.z) * k);
            Quad(new Vector3(a.x, a.y, a.z), new Vector3(a.x, b.y, a.z), new Vector3(b.x, b.y, a.z), new Vector3(b.x, a.y, a.z), Vector3.back, new Vector2(a.y, a.x) * k, new Vector2(b.y, b.x) * k);
            Quad(new Vector3(b.x, a.y, b.z), new Vector3(b.x, b.y, b.z), new Vector3(a.x, b.y, b.z), new Vector3(a.x, a.y, b.z), Vector3.forward, new Vector2(a.y, a.x) * k, new Vector2(b.y, b.x) * k);
            Quad(new Vector3(a.x, a.y, b.z), new Vector3(a.x, b.y, b.z), new Vector3(a.x, b.y, a.z), new Vector3(a.x, a.y, a.z), Vector3.left, new Vector2(a.y, a.z) * k, new Vector2(b.y, b.z) * k);
            Quad(new Vector3(b.x, a.y, a.z), new Vector3(b.x, b.y, a.z), new Vector3(b.x, b.y, b.z), new Vector3(b.x, a.y, b.z), Vector3.right, new Vector2(a.y, a.z) * k, new Vector2(b.y, b.z) * k);
        }
        var m = new Mesh { indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateTangents(); m.RecalculateBounds();
        return m;
    }

    static GameObject MeshObj(string name, Transform parent, Mesh mesh, Material mat, bool shadow = true)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
        mr.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; mr.lightProbeUsage = LightProbeUsage.Off;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
        return go;
    }

    static Transform Marker(string name, Vector3 p, float yaw)
    {
        var t = new GameObject(name).transform; t.SetParent(tMarks, false); t.position = p; t.rotation = Quaternion.Euler(0, yaw, 0); return t;
    }

    static void Box(string name, Vector3 centre, Vector3 size, Quaternion rot, int layer = 0)
    {
        var go = new GameObject("B_" + name); go.transform.SetParent(tBlock, false); go.layer = layer;
        go.transform.SetPositionAndRotation(centre, rot); go.AddComponent<BoxCollider>().size = size;
    }

    // ------------------------------------------------------------------ materials and the paving

    static void Materials()
    {
        // a small tiling slab texture for stairs, cheeks and the bailey
        const int N = 512; var t = new Texture2D(N, N, TextureFormat.RGB24, true);
        Color a = Hex("434A66"), b = Hex("2E3450"), j = Hex("1A2A30");
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float u = x / (float)N * 4f, v = y / (float)N * 4f;
                float e = Slab(u, v, 1.33f, 1f, 0.05f, out float tone);
                var c = Color.Lerp(a, b, tone) * (0.92f + 0.08f * Mathf.PerlinNoise(u * 3, v * 3));
                t.SetPixel(x, y, Color.Lerp(j, c, e));
            }
        t.Apply();
        var st = SaveTexture("KeepTerrace_StoneTile", t, false);
        stoneMat = Lit("KeepTerrace_Stone", Color.white, 0.12f, null, 0, st);
        GroundDetail(stoneMat, new Vector2(1, 1));
    }

    static Color PaveColor(float x, float z)
    {
        float e = Slab(x + 40, z + 40, 1.6f, 1.1f, 0.055f, out float tone);
        // slate with a cold violet cast and a teal one, moss in the joints, worn paler toward the centre
        Color A = Hex("8A7A86"), B = Hex("66586E"), C = Hex("7A7080"), moss = Hex("2C5236");
        float n = Mathf.PerlinNoise(x * 0.18f + 3, z * 0.18f + 7), fine = Mathf.PerlinNoise(x * 2.1f, z * 2.1f);
        var c = Color.Lerp(Color.Lerp(A, B, tone), C, n * 0.6f) * (0.9f + 0.12f * fine);
        float r = new Vector2(x, z).magnitude;
        // the inlaid ring (6.5 m) and an inner disc of pale stone: the Champion's mark
        float ring = SS(0.35f, 0.1f, Mathf.Abs(r - 6.5f)); c = Color.Lerp(c, Hex("6A6F8E"), ring * 0.8f);
        if (r < 2.2f) c = Color.Lerp(c, Hex("575D7E"), 0.6f);
        c = Color.Lerp(moss * (0.8f + 0.4f * n), c, e);
        // graves: dark soil slots with a green breath round them
        foreach (var g in Graves)
        {
            float dx = Mathf.Abs(x - g.x), dz = Mathf.Abs(z - g.y);
            if (dx < 1.15f && dz < 0.65f) c = Color.Lerp(Hex("1B1418"), Hex("12301F"), Mathf.PerlinNoise(x * 4, z * 4));
            else { float d = new Vector2(Mathf.Max(0, dx - 1.15f), Mathf.Max(0, dz - 0.65f)).magnitude; c = Color.Lerp(c, Hex("1F5A3A"), SS(1.6f, 0f, d) * 0.35f); }
        }
        // scattered cracks and chips
        float mossPatch = SS(0.62f, 0.78f, Mathf.PerlinNoise(x * 0.11f + 21, z * 0.11f + 4)) * (1f - SS(0f, 0.6f, e) * 0.5f);
        c = Color.Lerp(c, Hex("2A4A33"), mossPatch * 0.45f);
        return c;
    }

    static void Paving()
    {
        const float S = 50f; const int T = 2048;
        var tex = new Texture2D(T, T, TextureFormat.RGB24, true); var px = new Color[T * T];
        for (int v = 0; v < T; v++) for (int u = 0; u < T; u++) px[v * T + u] = PaveColor(-S / 2 + (u + 0.5f) / T * S, -S / 2 + (v + 0.5f) / T * S);
        tex.SetPixels(px); tex.Apply();
        var saved = SaveTexture("KeepTerrace_Paving", tex, true, false, 2048);
        paveMat = Lit("KeepTerrace_Paving", Color.white, 0.14f, null, 0, saved);
        GroundDetail(paveMat, new Vector2(S / 6f, S / 6f));
        var cs = Corners; var verts = new List<Vector3> { Vector3.zero }; verts.AddRange(cs);
        var uv = verts.Select(p => new Vector2((p.x + S / 2) / S, (p.z + S / 2) / S)).ToList();
        var tri = new List<int>(); for (int i = 0; i < 8; i++) { tri.Add(0); tri.Add(1 + (i + 1) % 8); tri.Add(1 + i); }
        var m = new Mesh(); m.SetVertices(verts); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        var go = MeshObj("Paving", tArch, SaveMesh(K + "_Paving", m), paveMat, false);
        go.GetComponent<MeshRenderer>().receiveShadows = true;
        notes.Add($"paving {T} px over {S} m ({T / S:0} px a metre)");
    }

    // ------------------------------------------------------------------ the drop: retaining walls under every side

    static IEnumerable<(Vector3 a, Vector3 b, int side)> SideRuns(bool splitAtStairs)
    {
        var cs = Corners;
        for (int i = 0; i < 8; i++)
        {
            Vector3 a = cs[i], b = cs[(i + 1) % 8];
            if (splitAtStairs && boss && i == 4)
            {
                var d4 = (b - a).normalized; var m4 = (a + b) * 0.5f;
                yield return (a, m4 - d4 * DaisHalf, i); yield return (m4 - d4 * DaisHalf, m4 + d4 * DaisHalf, i); yield return (m4 + d4 * DaisHalf, b, i);
            }
            else if (splitAtStairs && i % 2 == 0)
            {
                var d = (b - a).normalized; var mid = (a + b) * 0.5f;
                yield return (a, mid - d * StairHalf, i); yield return (mid + d * StairHalf, b, i);
            }
            else yield return (a, b, i);
        }
    }

    static void RetainingWalls()
    {
        string[] plain = { "SM_Bld_Wall_L_01", "SM_Bld_Wall_L_01", "SM_Bld_Wall_L_03", "SM_Bld_Wall_L_02" };
        foreach (var (a, b, side) in SideRuns(true))
        {
            var n = OutNormal(a, b); float len = (b - a).magnitude; float w = 5f * FS; int count = Mathf.Max(1, Mathf.RoundToInt(len / w));
            var d = (b - a).normalized;
            for (int i = 0; i < count; i++)
            {
                var p0 = a + d * (i * len / count) + n * 0.45f; var p1 = a + d * ((i + 1) * len / count) + n * 0.45f;
                var go = Span(DFO + "Buildings/" + Pick(plain), tArch, p0, p1, Drop + 0.02f, -Drop - 0.06f);
            }
        }
        // a solid stone core under the slab so no gap ever shows between the walls and the paving
        var core = new List<(Vector3, Vector3)> { (new Vector3(-H + 0.3f, -Drop, -H + Cut), new Vector3(H - 0.3f, -0.02f, H - Cut)), (new Vector3(-H + Cut, -Drop, -H + 0.3f), new Vector3(H - Cut, -0.02f, H - 0.3f)) };
        MeshObj("TerraceCore", tArch, SaveMesh(K + "_Core", BoxMesh(core, 0.25f)), stoneMat, false);
    }

    // ------------------------------------------------------------------ the four stairs

    static void Stairs()
    {
        float rise = Drop / Steps, run = StairRun / Steps;
        foreach (var (head, outDir, side) in ActiveStairs)
        {
            // built facing +z in local space, then rotated: step k spans z in [k run, (k+1) run], top at -(k+1) rise
            var steps = new List<(Vector3, Vector3)>();
            for (int k = 0; k < Steps; k++)
            {
                float top = -(k + 1) * rise; float z0 = k * run, z1 = (k + 1) * run;
                steps.Add((new Vector3(-StairHalf, -Drop - 0.2f, z0), new Vector3(StairHalf, top, z1)));
                float cheek = Mathf.Min(top + 0.55f, -0.05f);
                if (k >= 1) { steps.Add((new Vector3(-StairHalf - 0.8f, -Drop - 0.2f, z0), new Vector3(-StairHalf, cheek, z1))); steps.Add((new Vector3(StairHalf, -Drop - 0.2f, z0), new Vector3(StairHalf + 0.8f, cheek, z1))); }
            }
            steps.Add((new Vector3(-StairHalf - 0.8f, -Drop - 0.4f, StairRun), new Vector3(StairHalf + 0.8f, -Drop, StairRun + LandD)));   // the landing
            var mesh = SaveMesh(K + "_Stair_" + side, BoxMesh(steps, 0.5f));
            var go = MeshObj("Stair_" + side, tStairs, mesh, stoneMat);
            go.transform.SetPositionAndRotation(head, Quaternion.LookRotation(outDir));
        }
    }

    // ------------------------------------------------------------------ the parapet (knee-high, broken) and its posts

    static void Parapet()
    {
        string rail = DFO + "Buildings/SM_Bld_Railing_01", post = DFO + "Buildings/SM_Bld_Railing_Pillar_01";
        var probe = Put(rail, tParapet, Vector3.zero); bool useRail = probe; float railH = probe ? BoundsOf(probe).size.y : 0f; float railDepth = probe ? Mathf.Min(BoundsOf(probe).size.x, BoundsOf(probe).size.z) : 0f;
        if (probe) Object.DestroyImmediate(probe);
        notes.Add($"parapet: SM_Bld_Railing_01 {(useRail ? $"native height {railH:0.00} m, depth {railDepth:0.00} m" : "MISSING, battlements used")}");
        float maxTop = 0f; const float PlinthH = 0.3f, PlinthD = 0.6f;
        var plinth = new List<(Vector3, Vector3)>(); int pieces = 0, gaps = 0;
        foreach (var (a, b, side) in SideRuns(true))
        {
            float len = (b - a).magnitude; var d = (b - a).normalized; var n = OutNormal(a, b);
            // the plinth: one unbroken stone course on the edge line, 0.3 m high and 0.6 m deep (built in the run's own frame)
            float by = BaseY(a, b);
            var pg = new GameObject("Plinth_" + side); pg.transform.SetParent(tParapet, false); pg.transform.SetPositionAndRotation((a + b) * 0.5f + Vector3.up * by, Quaternion.LookRotation(d));
            var pm = SaveMesh($"{K}_Plinth_{side}_{(int)(a.x * 10)}_{(int)(a.z * 10)}", BoxMesh(new List<(Vector3, Vector3)> { (new Vector3(-PlinthD / 2, -0.05f, -len / 2 - 0.05f), new Vector3(PlinthD / 2, PlinthH, len / 2 + 0.05f)) }, 0.5f));
            pg.AddComponent<MeshFilter>().sharedMesh = pm; var pr = pg.AddComponent<MeshRenderer>(); pr.sharedMaterial = stoneMat;
            GameObjectUtility.SetStaticEditorFlags(pg, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
            // on it, railing pieces about 2.2 m long, each its own height (whole parapet 0.62 to 0.88 m); one in six is broken
            // away to the plinth with rubble on it: broken, but the stone line never opens
            int count = Mathf.Max(1, Mathf.RoundToInt(len / 2.2f));
            for (int i = 0; i < count; i++)
            {
                var p0 = a + d * (i * len / count); var p1 = a + d * ((i + 1) * len / count); var c = (p0 + p1) * 0.5f;
                bool bowlHere = ActiveBowls.Any(q => (q - c).magnitude < len / count * 0.5f + 0.2f);
                if (bowlHere) continue;
                if (useRail && rng.NextDouble() > 0.16)
                {
                    var go = Span(rail, tParapet, p0, p1, R(0.62f, 0.88f) - PlinthH, PlinthH + by); if (!go) continue; pieces++;
                    var bd = BoundsOf(go); go.transform.position -= n * Vector3.Dot(bd.center - c, n);
                    maxTop = Mathf.Max(maxTop, BoundsOf(go).max.y);
                }
                else
                {
                    gaps++;
                    for (int k = 0; k < 2; k++) { var rb = Put(DFO + "Buildings/SM_Bld_Wall_Rubble_Flat_01", tParapet, c + d * R(-0.7f, 0.7f) + Vector3.up * (PlinthH + by), R(0, 360), 0.2f); if (rb) FitHeight(rb, R(0.12f, 0.28f)); }
                }
            }
        }
        // posts at every corner and both sides of each stair: 0.95 m
        foreach (var (a, b, side) in SideRuns(true)) foreach (var p in new[] { a, b })
            {
                float by = BaseY(a, b);
                if (boss && by == 0f && p.z > H - 0.1f && Mathf.Abs(Mathf.Abs(p.x) - DaisHalf) < 0.1f) continue;   // the dais's own post stands there
                var g = Put(post, tParapet, p + Vector3.up * by, YawAlong(b - a)); if (g) FitHeight(g, 0.95f);
                if (g) maxTop = Mathf.Max(maxTop, BoundsOf(g).max.y);
            }
        parapetTop = maxTop; parapetDepth = PlinthD;
        notes.Add($"parapet: an unbroken plinth 0.3 m x 0.6 m on the edge line; {pieces} railing pieces on it, {gaps} broken-away stretches (plinth and rubble); highest point {maxTop:0.00} m; barrier {PlinthD} m thick on the same line");
        // the ward at each stair head: a violet line on the stone and a low shimmer (1.0 m), where the hero is stopped
        var line = Glow("KeepTerrace_WardLine", Hex("E8E4D2"), 0.55f, true);   // lead r26: no magenta (enrage / March ward colour); a cold ivory line on the kerb
        const int GW = 8, GH = 64; var gt = new Texture2D(GW, GH, TextureFormat.RGBA32, false);
        for (int y = 0; y < GH; y++) { float k = y / (GH - 1f), a = Mathf.Pow(1f - k, 2.2f) * 0.85f; for (int x = 0; x < GW; x++) gt.SetPixel(x, y, new Color(1, 1, 1, a)); }
        gt.Apply(); var gsave = SaveTexture("KeepTerrace_WardFade", gt, true, true, 64);
        var shimmer = Glow("KeepTerrace_WardShimmer", new Color(0.85f, 0.88f, 1f, 1f), 0.18f, true, gsave); shimmer.SetFloat("_Cull", 0f);
        var quad = new Mesh { vertices = new[] { new Vector3(-0.5f, 0, 0), new Vector3(0.5f, 0, 0), new Vector3(-0.5f, 1, 0), new Vector3(0.5f, 1, 0) }, uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) }, triangles = new[] { 0, 2, 1, 1, 2, 3 } };
        quad.RecalculateNormals(); quad = SaveMesh(K + "_Card", quad);
        foreach (var (head, outDir, side) in ActiveStairs)
        {
            var w = new GameObject("Ward_" + side); w.transform.SetParent(tFx, false); w.transform.SetPositionAndRotation(head, Quaternion.LookRotation(outDir));
            // the kerb: the parapet's plinth runs on across the stair head, 0.35 m high, so the hero is stopped by stone he sees
            var kerb = new GameObject("Kerb"); kerb.transform.SetParent(w.transform, false);
            kerb.AddComponent<MeshFilter>().sharedMesh = SaveMesh(K + "_Kerb_" + side, BoxMesh(new List<(Vector3, Vector3)> { (new Vector3(-StairHalf, -0.05f, -0.3f), new Vector3(StairHalf, 0.35f, 0.3f)) }, 0.5f));
            var kr = kerb.AddComponent<MeshRenderer>(); kr.sharedMaterial = stoneMat;
            var flat = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(flat.GetComponent<Collider>()); flat.name = "WardLine";
            flat.transform.SetParent(w.transform, false); flat.transform.localPosition = new Vector3(0, 0.37f, 0); flat.transform.localRotation = Quaternion.Euler(90, 0, 0); flat.transform.localScale = new Vector3(StairHalf * 2, 0.12f, 1);
            var fr = flat.GetComponent<MeshRenderer>(); fr.sharedMaterial = line; fr.shadowCastingMode = ShadowCastingMode.Off;
            var card = new GameObject("WardShimmer"); card.transform.SetParent(w.transform, false); card.transform.localScale = new Vector3(StairHalf * 2, 1.0f, 1);
            card.AddComponent<MeshFilter>().sharedMesh = quad; var cr = card.AddComponent<MeshRenderer>(); cr.sharedMaterial = shimmer; cr.shadowCastingMode = ShadowCastingMode.Off; cr.receiveShadows = false;
            
        }
    }

    // ------------------------------------------------------------------ round 27: the dais and the throne (boss dressing)

    static void DaisAndThrone()
    {
        // the dais: 12 m wide, against the north edge where the far stair was, 1 m high, three steps across its front
        var boxes = new List<(Vector3, Vector3)> { (new Vector3(-DaisHalf, -0.05f, DaisFront), new Vector3(DaisHalf, DaisH, H - 0.29f)) };
        float sd = (DaisFront - StepFront) / 3f;
        // round 31: each step is its own block (its tread only), so no two step sides lie in one plane and flicker
        for (int k = 0; k < 3; k++) boxes.Add((new Vector3(-DaisHalf + 0.4f, -0.05f, StepFront + k * sd), new Vector3(DaisHalf - 0.4f, DaisH * (k + 1) / 4f, StepFront + (k + 1) * sd)));
        // round 31: the dais's sides face away from the low key light and read near-black; its stone carries a faint glow of
        // its own texture (the court's wightlight on it) so every face shows the Keep's stone courses
        var daisMat = Mat("PaleKeep_DaisStone", "Universal Render Pipeline/Lit", m =>
        {
            m.CopyPropertiesFromMaterial(stoneMat);
            m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetTexture("_EmissionMap", stoneMat.GetTexture("_BaseMap")); m.SetColor("_EmissionColor", new Color(1.1f, 1.2f, 1.6f));
        });
        MeshObj("Dais", tArch, SaveMesh(K + "_Dais", BoxMesh(boxes, 0.5f)), daisMat);
        // round 31: the rune glow is a soft, ragged pool (no hard square edge) laid on the dais's stone
        var ringMat = Glow("PaleKeep_DaisRune", new Color(0.24f, 1f, 0.54f, 0.5f), 0.5f, true, SoftPoolTex("PaleKeep_DaisRuneTex", 3107));
        var rune = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(rune.GetComponent<Collider>()); rune.name = "DaisRune";
        rune.transform.SetParent(tFx, false); rune.transform.position = new Vector3(0, DaisH + 0.03f, (DaisFront + H) * 0.5f); rune.transform.rotation = Quaternion.Euler(90, 0, 0); rune.transform.localScale = new Vector3(DaisHalf * 1.6f, (H - DaisFront) * 0.7f, 1);
        var rr = rune.GetComponent<MeshRenderer>(); rr.sharedMaterial = ringMat; rr.shadowCastingMode = ShadowCastingMode.Off;
        // the throne: on a stone pedestal rising from the bailey, its front face 3 m beyond the edge, its top 3 m above the terrace
        var ped = new List<(Vector3, Vector3)> { (new Vector3(-2.4f, -Drop, H + 2.6f), new Vector3(2.4f, DaisH, H + 6.6f)) };
        MeshObj("ThronePedestal", tArch, SaveMesh(K + "_Pedestal", BoxMesh(ped, 0.5f)), stoneMat);
        var th = Put(DFO + "Props/SM_Prop_Throne_01", tProps, new Vector3(0, DaisH, H + 4.4f), 180); if (th) FitHeight(th, 3.0f - DaisH);
        if (th) { var tb = BoundsOf(th); th.transform.position += new Vector3(0, 0, (H + 3.0f) - tb.min.z); tb = BoundsOf(th); notes.Add($"throne: front face {tb.min.z - H:0.00} m beyond the edge, top {tb.max.y:0.00} m above the terrace"); }
        foreach (float x in new[] { -2.0f, 2.0f })
        {
            var bowl = Put(DFO + "Props/SM_Prop_Brazier_03", tProps, new Vector3(x, DaisH, H + 2.9f), 0); if (bowl) FitHeight(bowl, 0.8f);
            float top = bowl ? BoundsOf(bowl).max.y : DaisH + 0.8f;
            var fx = Put(DFO + "FX/FX_Fire_01", tFx, new Vector3(x, top - 0.1f, H + 2.9f), 0, 0.7f, false, true); if (fx) { fx.name = "ThroneFlame"; TintParticles(fx, Wight); }
            PointLight(tLights, "Light_Throne", new Vector3(x, top + 0.8f, H + 2.6f), Wight, 9f, 2.6f);
        }
    }

    // ------------------------------------------------------------------ graves in the paving (no taller than 1 m)

    static void Graveyard()
    {
        foreach (var g in Graves)
        {
            var p = new Vector3(g.x, 0, g.y); float yaw = YawTo(g.x, g.y, 0, 0);
            var st = Put(DFO + "Props/SM_Prop_Grave_01", tProps, p + Quaternion.Euler(0, yaw, 0) * Vector3.back * 0.9f, yaw); if (st) FitHeight(st, 0.75f);
            var disc = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(disc.GetComponent<Collider>()); disc.name = "GravePool";
            disc.transform.SetParent(tFx, false); disc.transform.position = p + Vector3.up * 0.04f; disc.transform.rotation = Quaternion.Euler(90, yaw, 0); disc.transform.localScale = new Vector3(2.2f, 1.25f, 1);
            var r = disc.GetComponent<MeshRenderer>(); r.sharedMaterial = Glow("KeepTerrace_GraveSlot", new Color(0.24f, 1f, 0.54f, 0.5f), 0.6f, true, SoftTex()); r.shadowCastingMode = ShadowCastingMode.Off;
            PointLight(tLights, "Light_Grave", p + Vector3.up * 0.7f, Wight, 7f, 2.8f);
            var gf = Put(DFO + "FX/FX_Fire_01", tFx, p + Vector3.up * 0.05f, 0, 0.7f, false, true); if (gf) { gf.name = "GraveFlame"; TintParticles(gf, Wight); }
            var f = Put(DFA + "FX/FX_Fireflies_01", tFx, p + Vector3.up * 0.6f, 0, 0.6f, false, true); if (f) { f.name = "WightMotes"; TintParticles(f, Wight); }
        }
        // low scatter on the paving: bones and chips, all flat
        for (int i = 0; i < 36; i++)
        {
            float x = R(-H + 3, H - 3), z = R(-H + 3, H - 3); if (new Vector2(x, z).magnitude < 3f || Mathf.Abs(Mathf.Abs(x) - Mathf.Abs(z)) > H - Cut - 1) continue;
            var b = Put(DFO + "Environment/" + Pick("SM_Env_Bones_01", "SM_Env_Bones_02", "SM_Env_Bones_03", "SM_Env_Bones_Skull_01", "SM_Env_Bones_Ribs_01"), tProps, new Vector3(x, 0, z), R(0, 360), 1f, false);
            if (b && BoundsOf(b).size.y > 0.3f) FitHeight(b, 0.3f);
        }
    }

    static Texture2D soft;
    static Texture2D SoftTex()
    {
        if (soft) return soft;
        const int N = 64; var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float u = Mathf.Abs(x / (N - 1f) * 2 - 1), v = Mathf.Abs(y / (N - 1f) * 2 - 1); float a = SS(1f, 0.35f, Mathf.Max(u, v)) * (0.6f + 0.4f * Mathf.PerlinNoise(x * 0.2f, y * 0.2f)); t.SetPixel(x, y, new Color(1, 1, 1, a)); }
        t.Apply(); soft = SaveTexture("KeepTerrace_Soft", t, true, true, 64); return soft;
    }

    // ------------------------------------------------------------------ below: the bailey (7.5 m down)

    static void Bailey()
    {
        const float S = 150f;
        var m = new Mesh { vertices = new[] { new Vector3(-S, -Drop, -S), new Vector3(S, -Drop, -S), new Vector3(-S, -Drop, S), new Vector3(S, -Drop, S) }, uv = new[] { new Vector2(0, 0), new Vector2(S / 4, 0), new Vector2(0, S / 4), new Vector2(S / 4, S / 4) }, triangles = new[] { 0, 2, 1, 1, 2, 3 } };
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        var bmat = Lit("KeepTerrace_Bailey", Hex("8FA39A"), 0.08f, null, 0, AssetDatabase.LoadAssetAtPath<Texture2D>(GenDir + "KeepTerrace_StoneTile.png"));
        MeshObj("BaileyGround", tBailey, SaveMesh(K + "_Bailey", m), bmat, false).GetComponent<MeshRenderer>().receiveShadows = true;
        // graves, rocks and bones down there, out of the camera's way (their tops stay far below the terrace)
        for (int i = 0; i < 70; i++)
        {
            float ang = R(0, 360) * Mathf.Deg2Rad, dist = R(H + 3f, KeepR - 4f); var p = new Vector3(Mathf.Sin(ang) * dist, -Drop, Mathf.Cos(ang) * dist);
            if (StairsNESW.Any(s => { var q = s.head + s.outDir * (StairRun + LandD * 0.5f); return (new Vector2(p.x - q.x, p.z - q.z)).magnitude < 9f || Mathf.Abs(Vector3.Dot(p - s.head, Vector3.Cross(Vector3.up, s.outDir))) < 6f && Vector3.Dot(p - s.head, s.outDir) > 0; })) continue;
            string pf = Pick("Props/SM_Prop_Grave_01", "Props/SM_Prop_Grave_01", "Environment/SM_Env_Bones_02", "Environment/SM_Env_Bush_Dead_01", "Environment/SM_Env_Bush_Dead_03", "Environment/SM_Env_Bones_04");
            var go = Put(DFO + pf, tBailey, p, R(0, 360), R(0.9f, 1.3f), false);
        }
        foreach (var (head, outDir, side) in ActiveStairs)
        {
            var land = head + outDir * (StairRun + LandD * 0.6f) + Vector3.down * Drop;
            var side1 = Vector3.Cross(Vector3.up, outDir) * (StairHalf + 1.6f);
            foreach (var sp in new[] { land + side1, land - side1 })
            {
                var bowl = Put(DFO + "Props/SM_Prop_Brazier_03", tBailey, sp, 0, 1.2f);
                float top = bowl ? BoundsOf(bowl).max.y : sp.y + 1.3f;
                var fx = Put(DFO + "FX/FX_Fire_01", tFx, new Vector3(sp.x, top - 0.1f, sp.z), 0, 1.1f, false, true);
                PointLight(tLights, "Light_Landing_" + side, new Vector3(sp.x, top + 0.8f, sp.z), Torch, 9f, 2.4f);
            }
        }
    }

    // ------------------------------------------------------------------ the keep round the bailey (22.5 m beyond the edge)

    static void WallRun(Vector3 a, Vector3 b, int levels, int doorIndex = -1)
    {
        string[] plain = { "SM_Bld_Wall_L_01", "SM_Bld_Wall_L_01", "SM_Bld_Wall_L_03", "SM_Bld_Wall_L_Window_01" };
        float len = (b - a).magnitude; float w = 5f * FS; int count = Mathf.Max(1, Mathf.RoundToInt(len / w)); var d = (b - a).normalized;
        for (int i = 0; i < count; i++)
        {
            var p0 = a + d * (i * len / count); var p1 = a + d * ((i + 1) * len / count);
            for (int l = 0; l < levels; l++) Span(DFO + "Buildings/" + (l == 0 && i == doorIndex ? "SM_Bld_Wall_L_Door_01" : Pick(plain)), tKeep, p0, p1, 6f * FS, -Drop + l * 6f * FS, false);
            Span(DFO + "Buildings/" + Pick("SM_Bld_Battlements_01", "SM_Bld_Battlements_02", "SM_Bld_Battlements_Damaged_01"), tKeep, p0, p1, 1.9f * FS, -Drop + levels * 6f * FS - 0.5f, false);
        }
    }

    static void Tower(float x, float z, int levels, float s)
    {
        float w = 5f * s;
        (Vector3 off, float yaw)[] sides = { (new Vector3(0, 0, -w / 2), 0), (new Vector3(0, 0, w / 2), 180), (new Vector3(w / 2, 0, 0), 90), (new Vector3(-w / 2, 0, 0), -90) };
        foreach (var (off, yaw) in sides)
        {
            for (int l = 0; l < levels; l++) Put(DFO + "Buildings/" + (l == levels - 1 ? "SM_Bld_Wall_L_Window_02" : Pick("SM_Bld_Wall_L_01", "SM_Bld_Wall_L_03")), tKeep, new Vector3(x, -Drop + l * 6f * s, z) + off, yaw, s, false);
            Put(DFO + "Buildings/SM_Bld_Battlements_01", tKeep, new Vector3(x, -Drop + levels * 6f * s - 0.6f * s, z) + off * 1.02f, yaw, s, false);
        }
        Put(DFA + "Building/SM_Bld_Roof_Cap_Large_01", tKeep, new Vector3(x, -Drop + levels * 6f * s - 0.2f, z), 0, w * 0.98f / 3.9f, false);
    }

    static void Keep()
    {
        float K = KeepR;
        // the curtain: three storeys (top 15 m above the terrace) round the bailey, a door below each stair
        WallRun(new Vector3(-K + 6, 0, K), new Vector3(K - 6, 0, K), 3);
        WallRun(new Vector3(K, 0, K - 6), new Vector3(K, 0, -K + 6), 2, 6);
        WallRun(new Vector3(K - 6, 0, -K), new Vector3(-K + 6, 0, -K), 2, 6);
        WallRun(new Vector3(-K, 0, -K + 6), new Vector3(-K, 0, K - 6), 2, 6);
        foreach (var (x, z) in new[] { (-K, -K), (K, -K), (-K, K), (K, K) }) Tower(x, z, 5, FS * 1.1f);
        // the keep's great towers to the north, the Wightlight rising behind them
        Tower(-16f, K + 9f, 7, FS * 1.3f); Tower(16f, K + 9f, 7, FS * 1.3f); Tower(0f, K + 20f, 9, FS * 1.5f);
        Wightlight(tSky, new Vector3(0, 10f, K + 34f), 26f, 130f);
        // banners of the Court on the north curtain
        foreach (float x in new[] { -30f, -10f, 10f, 30f })
            Put(DFO + "Props/" + Pick("SM_Prop_Banner_02", "SM_Prop_Banner_05"), tKeep, new Vector3(x, -Drop + 7f, K - 0.6f), 180, 2.2f, false);
        notes.Add("keep: curtain at 22.5 m beyond the edge (north 3 storeys, top +15 m; others 2, top +7.5 m), corner towers 5 storeys, three great towers north");
    }

    // ------------------------------------------------------------------ fire and air

    static void Fires()
    {
        // (round 26 v3: the four cut-corner bowls are gone: the hero, stopped at the parapet, stood in their flames)
        foreach (var q in ActiveBowls)
        {
            var bowl = Put(DFO + "Props/SM_Prop_Brazier_04", tProps, q + Vector3.up * 0.3f, R(0, 360)); if (bowl) FitHeight(bowl, 0.62f);
            float top = bowl ? BoundsOf(bowl).max.y : 0.92f;
            var fx = Put(DFO + "FX/FX_Fire_01", tFx, new Vector3(q.x, top - 0.12f, q.z), 0, 0.75f, false, true); if (fx) fx.name = "Flame_Bowl";
            PointLight(tLights, "Light_Bowl", new Vector3(q.x, top + 0.8f, q.z) - q.normalized * 1.2f, Torch, 10f, 2.3f);
        }
        // wightfire torches on the curtain and the towers (far: any height)
        foreach (var (x, z) in new[] { (-25f, KeepR - 1f), (25f, KeepR - 1f), (-KeepR + 1, 15f), (KeepR - 1, 15f), (-KeepR + 1, -20f), (KeepR - 1, -20f), (0f, -KeepR + 1) })
            PointLight(tLights, "Light_Wall", new Vector3(x, 2.5f, z), Wight, 18f, 2.0f);
    }

    static void Air()
    {
        foreach (var p in new[] { new Vector3(-36, -7f, 20), new Vector3(36, -7f, -20) })
            TintParticles(Put(DFA + "FX/FX_Fog_01", tFx, p, 0, 1.1f, false, true), Hex("2E6A72"), 0.35f);
        Put(DFA + "FX/FX_Bats_01", tFx, new Vector3(0, 26f, KeepR + 12f), 0, 1f, false, true);
    }

    // ------------------------------------------------------------------ collision and markers

    static void Collision()
    {
        // the terrace: one flat box, top at y = 0 (the corners beyond the cut edge are sealed off by the parapet's boxes)
        var col = new GameObject("Ground"); col.transform.SetParent(root, false); col.layer = 0; col.isStatic = true;
        var bc = col.AddComponent<BoxCollider>(); bc.size = new Vector3(2 * H, 2, 2 * H); bc.center = new Vector3(0, -1, 0);
        // the parapet's barrier: on the parapet's own line, as thick as the parapet, 1.4 m high
        foreach (var (a, b, side) in SideRuns(true))
        {
            var d = b - a; float by = BaseY(a, b); Box("Parapet_" + side, (a + b) * 0.5f + Vector3.up * (0.7f + by * 0.5f), new Vector3(parapetDepth, 1.4f + by, d.magnitude + parapetDepth), Quaternion.LookRotation(d.normalized));
        }
        if (boss)
        {
            Box("Dais", new Vector3(0, DaisH * 0.5f, (DaisFront + H) * 0.5f), new Vector3(DaisHalf * 2, DaisH, H - DaisFront), Quaternion.identity);
            var fwd2 = new Vector3(0, DaisH, DaisFront - StepFront).normalized; var up2 = Vector3.Cross(fwd2, Vector3.right).normalized; if (up2.y < 0) up2 = -up2;
            float L2 = Mathf.Sqrt((DaisFront - StepFront) * (DaisFront - StepFront) + DaisH * DaisH);
            Box("DaisSteps", new Vector3(0, DaisH * 0.5f, (DaisFront + StepFront) * 0.5f) - up2 * 0.25f, new Vector3(DaisHalf * 2 - 0.8f, 0.5f, L2), Quaternion.LookRotation(fwd2, up2));
        }
        // each stair: the ramp the dead walk up (Default layer, the walk grid reads it) and its landing; the ward that stops
        // the hero at the stair head is on layer 2 (Ignore Raycast): the hero's controller meets it, the walk grid does not
        float slopeLen = Mathf.Sqrt(StairRun * StairRun + Drop * Drop);
        foreach (var (head, outDir, side) in ActiveStairs)
        {
            var down = (outDir * StairRun + Vector3.down * Drop).normalized; var up = Vector3.Cross(down, Vector3.Cross(Vector3.up, outDir)).normalized; if (up.y < 0) up = -up;
            Box("Ramp_" + side, head + outDir * StairRun * 0.5f + Vector3.down * Drop * 0.5f - up * 0.25f, new Vector3(StairHalf * 2, 0.5f, slopeLen), Quaternion.LookRotation(down, up));
            Box("Landing_" + side, head + outDir * (StairRun + LandD * 0.5f) + Vector3.down * (Drop + 0.5f), new Vector3(StairHalf * 2 + 1.6f, 1f, LandD), Quaternion.LookRotation(outDir));
            Box("Ward_" + side, head + Vector3.up * 0.7f, new Vector3(StairHalf * 2 + parapetDepth, 1.4f, parapetDepth), Quaternion.LookRotation(outDir), 2);
        }
    }

    static void Markers()
    {
        var bm = root.gameObject.AddComponent<BattleMarkers>();
        bm.provinceId = boss ? "pale_keep" : "keep_terrace"; bm.provinceName = boss ? "The Pale Keep" : "Keep Terrace"; bm.kind = boss ? "Boss" : "Arena";
        bm.centre = Vector3.zero; bm.radius = H - 1.5f; bm.halfExtents = new Vector2(H, H);
        bm.heroStart = Marker("HeroStart", boss ? new Vector3(0, 0, -16) : new Vector3(HeroStart.x, 0, HeroStart.y), 0);
        if (boss)
        {
            bm.bossSeat = Marker("BossSeat", new Vector3(0, DaisH, 19.5f), 180);
            bm.throne = Marker("Throne", new Vector3(0, DaisH, H + 4.4f), 180);
            bm.oathSpots = new[] { Marker("OathSpot_Left", new Vector3(-13, 0, 4), 180), Marker("OathSpot_Right", new Vector3(13, 0, 4), 180), Marker("OathSpot_Near", new Vector3(0, 0, -6), 180) };
        }
        bm.captainSpot = Marker("CaptainSpot", new Vector3(0, 0, 12), 180);
        Marker("Banner", Vector3.zero, 0);
        float rise = Drop / StairRun;
        var spawns = new List<Transform>(); var tops = new List<Transform>(); var names = new[] { "N", "E", "S", "W" };
        for (int i = boss ? 1 : 0; i < 4; i++)
        {
            var (head, outDir, side) = StairsNESW[i]; float into = Mathf.Atan2(-outDir.x, -outDir.z) * Mathf.Rad2Deg;
            // Core A (round 26): the stair mouth at the top of each stair, forward into the terrace; StairFoot = the landing below
            spawns.Add(Marker("Spawn_Stair_" + names[i], head, into));
            tops.Add(Marker("StairFoot_" + names[i], head + outDir * (StairRun + LandD * 0.5f) + Vector3.down * Drop, into));
        }
        bm.stairSpawns = spawns.ToArray(); bm.stairFeet = tops.ToArray(); bm.edgeSpawns = spawns.ToArray();
        bm.gate = boss ? bm.bossSeat : spawns[0];
        bm.archerSpots = ArcherX.Where(x => !boss || Mathf.Abs(x) > DaisHalf + 1f).Select((x, i) => Marker($"ArcherSpot_{i + 1:00}", new Vector3(x, 0, ArcherZ), 180)).ToArray();
        bm.graveSpawns = Graves.Select((g, i) => Marker($"Spawn_Grave_{i + 1:00}", new Vector3(g.x, 0, g.y), YawTo(g.x, g.y, 0, 0))).ToArray();
    }

    // ------------------------------------------------------------------ lighting (Cold Harrow's rig: lavender moon, wight rim, ember fill)

    public static readonly Vector3 MoonDir = new Vector3(-0.42f, 0.24f, 0.87f).normalized;

    static void Lighting()
    {
        var sunGo = new GameObject("Moon"); sunGo.transform.SetParent(tSky, false);
        var sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.color = Hex("B8AEFF"); sun.intensity = 1.75f;
        sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.78f; sunGo.transform.rotation = Quaternion.Euler(42, 152, 0); RenderSettings.sun = sun;
        var rimGo = new GameObject("WightRim"); rimGo.transform.SetParent(tSky, false);
        var rim = rimGo.AddComponent<Light>(); rim.type = LightType.Directional; rim.color = Wight; rim.intensity = 0.42f; rim.shadows = LightShadows.None; rimGo.transform.rotation = Quaternion.Euler(14, 180, 0);
        var fillGo = new GameObject("EmberFill"); fillGo.transform.SetParent(tSky, false);
        var fill = fillGo.AddComponent<Light>(); fill.type = LightType.Directional; fill.color = Hex("C8527A"); fill.intensity = 0.26f; fill.shadows = LightShadows.None; fillGo.transform.rotation = Quaternion.Euler(32, 8, 0);
        RenderSettings.skybox = WorldSky.Build("KeepTerrace_Sky", MoonDir, 1);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("33299A") * 0.62f; RenderSettings.ambientEquatorColor = Hex("1A4C6C") * 0.62f; RenderSettings.ambientGroundColor = Hex("301644") * 0.62f;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 60f; RenderSettings.fogEndDistance = 320f; RenderSettings.fogColor = Hex("122C54");
        RenderSettings.reflectionIntensity = 0.5f; RenderSettings.subtractiveShadowColor = Hex("2A2F6B");
        PostVolume(tSky, "KeepTerrace_PostProfile", new Grade
        {
            exposure = 0.22f, contrast = 22f, saturation = 14f, shadows = new Vector4(0.95f, 0.98f, 1.10f, 0f), highlights = new Vector4(1.04f, 1.0f, 0.96f, 0f),
            bloom = 0.7f, bloomThreshold = 1.0f, bloomScatter = 0.7f, vignette = 0.3f, vignetteColor = Hex("05030F"),
        });
    }

    // ------------------------------------------------------------------ the camera rule, measured on the built scene

    /// Every renderer's bounds against the spec's rule: inside the parapet's line nothing above 1 m (the parapet itself is
    /// on the line); outside, top above the terrace <= distance from the edge up to 15 m. Particles and glow cards excluded.
    public static List<string> CheckCameraRule()
    {
        var bad = new List<string>(); int n = 0;
        var cs = Corners;
        float EdgeDist(Vector3 p)
        {
            // signed: < 0 inside the octagon, > 0 outside (distance to the nearest side's line, max over the convex sides)
            float m = float.MinValue;
            for (int i = 0; i < 8; i++) { var a = cs[i]; var b = cs[(i + 1) % 8]; var nn = OutNormal(a, b); m = Mathf.Max(m, Vector3.Dot(p - a, nn)); }
            return m;
        }
        foreach (var r in root.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly || r.name == "DaisRune" || r.name.StartsWith("Card") || r.name.StartsWith("Ward") || r.name.StartsWith("Grave") && r.name.Contains("Pool")) continue;
            var b = r.bounds; if (b.max.y <= 0.0f) continue; n++;
            // the worst point of the box: its top at the corner nearest the terrace
            float near = float.MaxValue;
            foreach (var x in new[] { b.min.x, b.max.x, Mathf.Clamp(0, b.min.x, b.max.x) })
                foreach (var z in new[] { b.min.z, b.max.z, Mathf.Clamp(0, b.min.z, b.max.z) })
                    near = Mathf.Min(near, EdgeDist(new Vector3(x, 0, z)));
            float lift = boss && b.center.z > DaisFront - 0.5f && Mathf.Abs(b.center.x) < DaisHalf + 0.6f ? DaisH : 0f;   // on the dais: its own parapet sits on its top
            bool parapetLine = near > -1.0f && near < 1.0f && b.max.y <= 1.05f + lift;
            if (near <= 0f && b.max.y > 1.0f && !parapetLine) bad.Add($"inside, {b.max.y:0.00} m tall: {Path(r.transform)}");
            else if (near > 0f && near < 15f && b.max.y > Mathf.Max(near, 1.0f) + 0.05f) bad.Add($"{near:0.0} m out, top {b.max.y:0.00} m: {Path(r.transform)}");
        }
        var res = new List<string> { $"camera rule: {n} renderers rise above the terrace; {bad.Count} break the rule" };
        res.AddRange(bad.Take(40).Select(s => "  RULE " + s));
        return res;
    }
    static string Path(Transform t) { var s = t.name; while (t.parent && t.parent != root) { t = t.parent; s = t.name + "/" + s; } return s; }

    // ------------------------------------------------------------------ editor stills (for building only; the proof is in the player)

    public static void Render()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        string outDir = System.IO.Path.GetFullPath(ShotDir); Directory.CreateDirectory(outDir);
        var cam = new GameObject("ShotCamera").AddComponent<Camera>();
        cam.fieldOfView = 50; cam.nearClipPlane = 0.1f; cam.farClipPlane = 600; cam.clearFlags = CameraClearFlags.Skybox; cam.allowHDR = true;
        var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        SimulateParticles(6f);
        cam.transform.position = new Vector3(0, 16, -40); cam.transform.LookAt(new Vector3(0, 0, 4)); WarmUp(cam, outDir);
        Shot(cam, outDir, "terrace_01_from_south");
        cam.transform.position = new Vector3(36, 22, 30); cam.transform.LookAt(Vector3.zero); Shot(cam, outDir, "terrace_02_from_ne");
        cam.transform.position = new Vector3(-6, 3, -18); cam.transform.LookAt(new Vector3(0, 1, 10)); Shot(cam, outDir, "terrace_03_low_north");
        cam.transform.position = new Vector3(0, 2.2f, 17); cam.transform.LookAt(new Vector3(0, -3, 32)); Shot(cam, outDir, "terrace_04_north_stair");
        RenderSettings.fog = false;
        cam.orthographic = true; cam.orthographicSize = 40; cam.transform.position = new Vector3(0, 150, 0); cam.transform.rotation = Quaternion.Euler(90, 0, 0);
        Shot(cam, outDir, "terrace_00_top", 1600, 1600);
        Debug.Log("[TerraceBuilder] renders in " + outDir);
    }
}
