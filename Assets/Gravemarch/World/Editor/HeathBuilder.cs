using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static WorldKit;

/// Round 27 (Core C, World; spec r27_round3_spec.md section 2): GALLOWS HEATH, the hanging hill. A 70 x 70 m Hold field
/// on an open moor just after sunset: rust grass with purple heather, three low rises (at most 2 m, all walkable), a great
/// gallows tree on the middle rise, gibbets and hanging cages on one rise, gallows on the other, a broken cart track across
/// the field, dead trees only in the outer 8 m. Edged like Cold Harrow: the field is a square with cut corners; its edge
/// is a low ruined dry-stone wall (about 1.2 m), and the barrier is a box on the wall's own line. Light: amber horizon
/// to indigo above, a warm low key from the west, a lantern on each gibbet, crows (Synty's bat flock tinted black: no
/// crow asset is owned). Three start corners (south-west, south-east, north) and 8 seeded place slots.
/// Run: Tools\RunUnity.ps1 -Method HeathBuilder.BuildAndRender. Scene: World/Scenes/Battle_GallowsHeath.unity.
public static partial class HeathBuilder
{
    public const string ScenePath = SceneDir + "Battle_GallowsHeath.unity";
    const string ShotDir = "docs/shots/round27/core_c/editor";
    const int Seed = 2711;
    public const float Half = 35f, CutC = 27f;
    static readonly string DFP = "Assets/Synty/PolygonDarkFantasy/Prefabs/";
    static readonly (Vector2 c, float h, float r)[] Rises = { (new Vector2(0, 4), 2.0f, 10f), (new Vector2(-17, -11), 1.5f, 7.5f), (new Vector2(18, -9), 1.6f, 7.5f) };
    public static readonly (Vector2 p, string tag)[] Corners = { (new Vector2(-25, -25), "SW"), (new Vector2(25, -25), "SE"), (new Vector2(0, 27), "N") };
    public static readonly Vector2[] Slots = { new Vector2(-13, 19), new Vector2(15, 18), new Vector2(-27, 3), new Vector2(27, 8), new Vector2(-6, -16), new Vector2(7, -22), new Vector2(-24, -7) + new Vector2(3, 14), new Vector2(23, -22) + new Vector2(-1, 9) };

    static Transform root, tProps, tDress, tBack, tBlock, tLights, tFx, tMarks, tSky;
    static readonly List<string> notes = new List<string>();

    public static void BuildAndRender() { Build(); Render(); }

    // ------------------------------------------------------------------ the ground

    public static float GroundH(float x, float z)
    {
        float h = 0f;
        foreach (var (c, hh, r) in Rises) { float d = new Vector2(x - c.x, z - c.y).magnitude; h += hh * Mathf.Exp(-(d * d) / (2f * r * r * 0.45f)); }
        h += 0.18f * (Mathf.PerlinNoise(x * 0.05f + 3, z * 0.05f + 9) - 0.5f);
        // beyond the wall the moor rolls on and rises toward the far hills
        float out_ = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - Half;
        if (out_ > 0) h += out_ * 0.12f + 2.5f * Mathf.PerlinNoise(x * 0.02f, z * 0.02f) * SS(0, 30, out_);
        return h;
    }
    static float TrackD(float x, float z)
    {
        // the cart track: a gentle S from the south-west gap to the north-east, past the middle rise's foot
        float tz = Mathf.Clamp(z, -40, 40); float tx = -0.6f * tz + 7f * Mathf.Sin(tz * 0.09f) - 6f;
        return Mathf.Abs(x - tx) * 0.86f;
    }
    /// Round 31 (The Rounds): the cart track's midpoint in the field (where the Warden's slot goes), and the two gates where
    /// the track meets the wall: the south wall at x 15.1 and the north wall at x -23.5 (the track reaches the wall at the
    /// north-west corner's end, x -27; the gate stands 3.5 m along the north wall so it sits on one straight run).
    public static Vector2 TrackMid() => new Vector2(-0.6f * 0f + 7f * Mathf.Sin(0f) - 6f, 0f);
    public static readonly (Vector2 at, Vector2 inward, string id)[] Gates = { (new Vector2(15.06f, -Half), new Vector2(0, 1), "A"), (new Vector2(-23.5f, Half), new Vector2(0, -1), "B") };

    static Color GroundColor(float x, float z)
    {
        // lead r27: rust and ochre, golden, not maroon (red is the elites' colour); heather big enough to read from the high view
        Color rust = Hex("A87A3C"), rustDark = Hex("82592E"), rustLight = Hex("CFA458"), heather = Hex("5E4A6E"), heatherLight = Hex("7A6488"), dirt = Hex("7A5A3A"), dirtLight = Hex("9A7A50");
        float n = Mathf.PerlinNoise(x * 0.09f + 11, z * 0.09f + 5), m = Mathf.PerlinNoise(x * 0.35f, z * 0.35f), f = Mathf.PerlinNoise(x * 1.7f + 4, z * 1.7f + 1);
        var c = Color.Lerp(Color.Lerp(rustDark, rust, n), rustLight, SS(0.55f, 0.85f, m) * 0.5f) * (0.9f + 0.18f * f);
        float hp = SS(0.5f, 0.6f, Mathf.PerlinNoise(x * 0.032f + 30, z * 0.032f + 17));
        c = Color.Lerp(c, Color.Lerp(heather, heatherLight, f), hp * 0.8f);
        // darker peat bands across the moor for variation
        float peat = SS(0.06f, 0.0f, Mathf.Abs(Mathf.PerlinNoise(x * 0.025f + 50, z * 0.06f + 8) - 0.5f));
        c = Color.Lerp(c, Hex("4A3424"), peat * 0.7f);
        float t = TrackD(x, z);
        float rut = SS(1.6f, 1.0f, Mathf.Abs(t - 0.95f)) * 0.8f + SS(1.9f, 0.3f, t) * 0.55f;
        c = Color.Lerp(c, Color.Lerp(dirt, dirtLight, m), Mathf.Clamp01(rut) * (Mathf.PerlinNoise(z * 0.15f, 2) > 0.25f ? 1f : 0.35f));   // broken in places
        // a worn bare ring round the gallows tree
        float dt = new Vector2(x - Rises[0].c.x, z - Rises[0].c.y).magnitude; c = Color.Lerp(c, dirt * 0.9f, SS(5.5f, 2.5f, dt) * 0.6f);
        return c;
    }

    static void Ground()
    {
        const float size = 200f; const int n = 100; float step = size / n;
        var verts = new Vector3[(n + 1) * (n + 1)]; var uv = new Vector2[verts.Length]; var tris = new int[n * n * 6];
        for (int j = 0; j <= n; j++) for (int i = 0; i <= n; i++)
            {
                float x = -size / 2 + i * step, z = -size / 2 + j * step;
                verts[j * (n + 1) + i] = new Vector3(x, GroundH(x, z), z); uv[j * (n + 1) + i] = new Vector2((float)i / n, (float)j / n);
            }
        int q = 0;
        for (int j = 0; j < n; j++) for (int i = 0; i < n; i++)
            { int a = j * (n + 1) + i, b = a + 1, c = a + n + 1, e = c + 1; tris[q++] = a; tris[q++] = c; tris[q++] = b; tris[q++] = b; tris[q++] = c; tris[q++] = e; }
        var mesh = new Mesh { indexFormat = IndexFormat.UInt32, vertices = verts, uv = uv, triangles = tris }; mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        SaveMesh("GallowsHeath_Ground", mesh);
        const int T = 4096; var tex = new Texture2D(T, T, TextureFormat.RGB24, true); var px = new Color[T * T];
        for (int v = 0; v < T; v++) for (int u = 0; u < T; u++) px[v * T + u] = GroundColor(-size / 2 + (u + 0.5f) / T * size, -size / 2 + (v + 0.5f) / T * size);
        tex.SetPixels(px); tex.Apply();
        var saved = SaveTexture("GallowsHeath_Ground", tex, true, false, 4096);
        var mat = Lit("GallowsHeath_Ground", Color.white, 0.06f, null, 0, saved);
        GroundDetail(mat, new Vector2(size / 6f, size / 6f));
        var go = new GameObject("GroundVisual"); go.transform.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
        // the walkable ground follows the rises: a mesh collider (Default layer) of the field and a margin round it
        const float cs = 90f; const int cn = 60; float cst = cs / cn;
        var cv = new Vector3[(cn + 1) * (cn + 1)]; var ct = new int[cn * cn * 6];
        for (int j = 0; j <= cn; j++) for (int i = 0; i <= cn; i++) { float x = -cs / 2 + i * cst, z = -cs / 2 + j * cst; cv[j * (cn + 1) + i] = new Vector3(x, GroundH(x, z), z); }
        q = 0; for (int j = 0; j < cn; j++) for (int i = 0; i < cn; i++) { int a = j * (cn + 1) + i, b = a + 1, c = a + cn + 1, e = c + 1; ct[q++] = a; ct[q++] = c; ct[q++] = b; ct[q++] = b; ct[q++] = c; ct[q++] = e; }
        var cm = new Mesh { vertices = cv, triangles = ct }; cm.RecalculateNormals(); cm.RecalculateBounds(); SaveMesh("GallowsHeath_GroundCollider", cm);
        var col = new GameObject("Ground"); col.transform.SetParent(root, false); col.layer = 0; col.isStatic = true;
        col.AddComponent<MeshCollider>().sharedMesh = cm;
        float maxH = 0; for (float x = -Half; x <= Half; x += 1) for (float z = -Half; z <= Half; z += 1) maxH = Mathf.Max(maxH, GroundH(x, z));
        float maxSlope = 0; for (float x = -Half; x < Half; x += 1) for (float z = -Half; z < Half; z += 1) maxSlope = Mathf.Max(maxSlope, Mathf.Abs(GroundH(x + 1, z) - GroundH(x, z)), Mathf.Abs(GroundH(x, z + 1) - GroundH(x, z)));
        notes.Add($"ground: three rises, highest point in the field {maxH:0.00} m, steepest 1 m step {maxSlope:0.00} m (walk grid steps up to 1.1 m)");
    }

    static Vector3 On(float x, float z) => new Vector3(x, GroundH(x, z), z);
    static Vector3 On(Vector2 p) => On(p.x, p.y);

    static void Blocker(string name, Vector2 p, float radius, float height = 4f)
    {
        var go = new GameObject("B_" + name); go.transform.SetParent(tBlock, false); go.transform.position = On(p);
        var c = go.AddComponent<CapsuleCollider>(); c.radius = radius; c.height = Mathf.Max(height, radius * 2); c.center = new Vector3(0, c.height * 0.5f, 0);
    }
    static void BoxB(string name, Vector3 a, Vector3 b, float thick, float h)
    {
        var go = new GameObject("B_" + name); go.transform.SetParent(tBlock, false);
        var d = b - a; d.y = 0; float y0 = Mathf.Min(a.y, b.y);
        go.transform.position = (a + b) * 0.5f + Vector3.up * (h * 0.5f - 0.6f); go.transform.position = new Vector3(go.transform.position.x, y0 + h * 0.5f - 0.6f, go.transform.position.z);
        go.transform.rotation = Quaternion.LookRotation(d.normalized); go.AddComponent<BoxCollider>().size = new Vector3(thick, h, d.magnitude + thick);
    }
    static bool Free(Vector2 p, float r)
    {
        foreach (Transform b in tBlock) { var c = b.GetComponent<CapsuleCollider>(); if (c && Vector2.Distance(p, new Vector2(b.position.x, b.position.z)) < c.radius + r) return false; }
        foreach (var (cp, _) in Corners) if (Vector2.Distance(p, cp) < r + 3f) return false;
        foreach (var s in Slots) if (Vector2.Distance(p, s) < r + 2.5f) return false;
        return true;
    }

    public static void Build() => BuildField(false);

    [MenuItem("Gravemarch/March/Build Scorchmoor")]
    public static void Scorchmoor() => BuildField(true);

    static void BuildField(bool scorched)
    {
        if (scorched)
        {
            Gravemarch.WorldEditor.MarchFieldCapture.InEditorScenes(BuildScorchedHeath);
            return;
        }
        rng = new System.Random(Seed); notes.Clear(); missing.Clear();
        Directory.CreateDirectory(GenDir); AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        root = new GameObject("Battle_GallowsHeath").transform;
        tProps = Group(root, "Props"); tDress = Group(root, "Dressing"); tBack = Group(root, "Backdrop"); tBlock = Group(root, "Blockers");
        tLights = Group(root, "Lights"); tFx = Group(root, "Fx"); tMarks = Group(root, "Markers"); tSky = Group(root, "Lighting");
        Ground();
        Gallows();
        Edge();
        Dressing();
        Backdrop();
        Markers();
        Lighting();
        foreach (var t in tBlock.GetComponentsInChildren<Transform>()) { t.gameObject.layer = 0; t.gameObject.isStatic = true; }
        notes.Add(MergeShadows(root, "GallowsHeath", tBack));
        File.WriteAllLines("docs/import/heath_report.txt", Stats("Gallows Heath build report (HeathBuilder, seed " + Seed + ")", root, notes));
        EditorSceneManager.SaveScene(scene, ScenePath); AssetDatabase.SaveAssets();
        Debug.Log("[HeathBuilder] built " + ScenePath + (missing.Count > 0 ? "  MISSING: " + string.Join(", ", missing) : ""));
    }

    // ------------------------------------------------------------------ the set: the gallows tree, gibbets, gallows, cages, the cart

    static void Lantern(Vector3 at, string name)
    {
        var l = Put(DFP + "Props/SM_Prop_Lantern_01", tProps, at, R(0, 360), 1.2f, false, true);
        PointLight(tLights, "Light_Lantern_" + name, at + Vector3.down * 0.2f, Torch, 12f, 4.5f);
        EmberCore(at + Vector3.down * 0.25f, Torch, 0.09f);
    }
    static void EmberCore(Vector3 pos, Color c, float radius)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = "EmberCore"; Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(tFx, false); go.transform.position = pos; go.transform.localScale = Vector3.one * radius * 2f;
        var r = go.GetComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.sharedMaterial = Lit("World_Ember_" + ColorUtility.ToHtmlStringRGB(c), c, 0f, c, 6f);
    }

    // round 31 (owner note 13, "the tree in the middle is floating. there's no strings to hold the items"): every piece that
    // hangs is found a real point to hang from (an upward probe against the tree's, gibbet's or gallows' own mesh) and is
    // joined to it by an owned Dark Fantasy rope or chain; the tree stands on its own trunk (Put had lifted it by its roots'
    // depth, 1.5 m, and centred its crown, not its trunk, on the rise).
    const int ProbeLayer = 30;
    static readonly List<GameObject> probeCols = new List<GameObject>();
    static System.Random hr;
    static int ropes;
    static void Probe(GameObject host)
    {
        foreach (var mf in host.GetComponentsInChildren<MeshFilter>())
        {
            if (!mf.sharedMesh) continue;
            var go = new GameObject("ProbeCol") { layer = ProbeLayer }; go.transform.SetParent(mf.transform, false);
            go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh; probeCols.Add(go);
        }
        Physics.SyncTransforms();
    }
    static void ClearProbe() { foreach (var g in probeCols) if (g) Object.DestroyImmediate(g); probeCols.Clear(); Physics.SyncTransforms(); }
    /// Points on the probed hosts with a clear drop under them: a 0.3 m sphere rising from 0.3 m above the ground first
    /// touches the host between hMin and hMax above the ground, and a thin ray on the same line meets it within 0.4 m.
    static List<(Vector3 at, float r)> Overhangs(Vector2 c, float rMin, float rMax, float hMin, float hMax)
    {
        var list = new List<(Vector3, float)>();
        for (float r = rMin; r <= rMax + 0.001f; r += 0.2f)
            for (int a = 0; a < 90; a++)
            {
                float ang = a * 4f * Mathf.Deg2Rad; var p = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r; float gy = GroundH(p.x, p.y);
                var o = new Vector3(p.x, gy + 0.3f, p.y);
                if (!Physics.SphereCast(o, 0.3f, Vector3.up, out var sh, hMax + 1f, 1 << ProbeLayer, QueryTriggerInteraction.Ignore)) continue;
                if (!Physics.Raycast(o, Vector3.up, out var th, hMax + 1f, 1 << ProbeLayer, QueryTriggerInteraction.Ignore)) continue;
                if (th.point.y - sh.point.y > 0.4f) continue;
                float hh = th.point.y - gy; if (hh < hMin || hh > hMax) continue;
                list.Add((th.point, r));
                if (r == 0f) break;
            }
        return list;
    }
    static List<Vector3> Spread(List<(Vector3 at, float r)> c, int n, float minGap, System.Func<(Vector3 at, float r), float> score, IEnumerable<Vector3> avoid = null)
    {
        var chosen = new List<Vector3>(); var avoidL = avoid != null ? avoid.ToList() : new List<Vector3>();
        foreach (var x in c.OrderByDescending(score))
        {
            if (chosen.Count >= n) break;
            var q = new Vector2(x.at.x, x.at.z);
            if (chosen.Concat(avoidL).Any(y => Vector2.Distance(q, new Vector2(y.x, y.z)) < minGap)) continue;
            chosen.Add(x.at);
        }
        return chosen;
    }
    static Vector3 TopPoint(GameObject go)
    {
        var best = new Vector3(0, float.MinValue, 0);
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
        {
            if (!mf.sharedMesh) continue; var m = mf.transform.localToWorldMatrix;
            foreach (var v in mf.sharedMesh.vertices) { var w = m.MultiplyPoint3x4(v); if (w.y > best.y) best = w; }
        }
        return best;
    }
    /// A rope or chain from top to bottom: the prefab is stood upright, stretched to the length and centred on the line.
    static GameObject Strand(string path, Vector3 top, Vector3 bottom, float thick = 1f)
    {
        float len = top.y - bottom.y; if (len < 0.05f) return null;
        var go = Put(path, tProps, Vector3.zero, (float)hr.NextDouble() * 360f, 1f, true, true); if (!go) return null;
        var b = BoundsOf(go);
        go.transform.localScale = new Vector3(thick, len / Mathf.Max(0.01f, b.size.y), thick);
        b = BoundsOf(go); go.transform.position += new Vector3(top.x - b.center.x, top.y - b.max.y, top.z - b.center.z);
        ropes++; return go;
    }
    /// Hangs a piece from an anchor: its highest point straight under the anchor, drop metres below it, joined by a strand.
    static GameObject Hang(string path, Vector3 anchor, float drop, string strand, float scale = 1f, float thick = 1f, float sink = 0.08f)
    {
        var go = Put(path, tProps, anchor + Vector3.down * 3f, (float)hr.NextDouble() * 360f, scale, true, true); if (!go) return null;
        var tp = TopPoint(go); go.transform.position += new Vector3(anchor.x - tp.x, anchor.y - drop - tp.y, anchor.z - tp.z);
        Strand(strand, anchor + Vector3.up * 0.12f, anchor + Vector3.down * (drop + sink), thick);
        return go;
    }
    /// A bracket lantern fixed to a post: a level ray from outside finds the post's face at the height; the bracket's back
    /// goes against it, the lamp facing out.
    static bool PostLantern(Vector3 post, float yaw, float height, string name, float reach = 2.5f)
    {
        float gy = GroundH(post.x, post.z); var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        var o = new Vector3(post.x, gy + height, post.z) + dir * reach;
        if (!Physics.Raycast(o, -dir, out var hit, reach + 0.5f, 1 << ProbeLayer, QueryTriggerInteraction.Ignore)) return false;
        var n = hit.normal; n.y = 0; if (n.sqrMagnitude < 0.01f) return false; n.Normalize();
        var l = Put(DFP + "Props/SM_Prop_Lantern_01", tProps, hit.point, 0, 1.2f, false, true); if (!l) return false;
        l.transform.rotation = Quaternion.LookRotation(n);
        var b = BoundsOf(l); var lamp = b.center + Vector3.down * 0.1f;
        PointLight(tLights, "Light_Lantern_" + name, lamp + n * 0.1f, Torch, 12f, 4.5f);
        EmberCore(lamp, Torch, 0.09f);
        return true;
    }
    static void HangLamp(Vector3 anchor, float drop, string name)
    {
        var l = Hang(DFP + "Props/SM_Prop_Lamp_Hanging_01", anchor, drop, DFP + "Props/SM_Prop_Chain_01", 1.1f, 1f, 0.02f); if (!l) return;
        var b = BoundsOf(l); var lamp = new Vector3(b.center.x, b.min.y + b.size.y * 0.3f, b.center.z);
        PointLight(tLights, "Light_Lantern_" + name, lamp + Vector3.down * 0.1f, Torch, 12f, 4.5f);
        EmberCore(lamp, Torch, 0.09f);
    }

    static void Gallows()
    {
        hr = new System.Random(Seed + 31); ropes = 0;
        var hangNotes = new List<string>();
        // the great gallows tree on the middle rise: stood by its own pivot (the trunk's foot) on the rise's top, its roots
        // running on under the ground
        var top = Rises[0].c;
        var tree = Put(DFP + "Environment/SM_Env_Tree_Dead_03", tProps, On(top) + Vector3.down * 0.12f, 30, 1.5f, true, true);
        Blocker("GallowsTree", top, 1.1f, 6f);
        if (tree)
        {
            tree.name = "GallowsTree";
            var tb = BoundsOf(tree);
            notes.Add($"gallows tree: trunk foot at {tree.transform.position:F2} (ground {GroundH(top.x, top.y):F2}), crown top {tb.max.y - GroundH(top.x, top.y):0.0} m above it, bounds {tb.size:F1}");
            Probe(tree);
            // nooses and hanged bodies from the lower limbs (5 to 8 m up), well apart and clear of the trunk
            var limbs = Overhangs(top, 1.8f, 6.5f, 5.0f, 8.0f);
            var hangs = Spread(limbs, 4, 2.4f, x => x.r - Mathf.Abs(x.at.y - GroundH(x.at.x, x.at.z) - 6.0f) * 0.8f);
            for (int i = 0; i < hangs.Count; i++)
            {
                var a = hangs[i]; float gy = GroundH(a.x, a.z), h = a.y - gy;
                if (i % 2 == 0)
                {
                    // a hanged body: its feet 2.3 m or more above the ground, a rope from the limb to its neck
                    var body = Hang(DFP + "Props/" + (i == 0 ? "SM_Prop_Gallows_01_Body_01" : "SM_Prop_Gallows_01_Body_02"), a, Mathf.Max(0.5f, h - 2.3f - 1.85f), DFP + "Props/SM_Prop_Rope_Hanging_01", 1.03f, 0.6f, 0.18f);
                    hangNotes.Add($"tree: body from a limb {h:0.0} m up, feet {(body ? BoundsOf(body).min.y - gy : 0):0.0} m above the ground");
                }
                else
                {
                    var noose = Hang(DFP + "Props/SM_Prop_Noose_01", a, Mathf.Max(0.4f, h - 3.0f - 1.3f), DFP + "Props/SM_Prop_Rope_Hanging_01", 1.1f, 0.6f, 0.05f);
                    hangNotes.Add($"tree: empty noose from a limb {h:0.0} m up, its loop {(noose ? BoundsOf(noose).min.y - gy : 0):0.0} m above the ground");
                }
            }
            // four hanging lamps on chains from other limbs (3.8 to 6.5 m up)
            var lampLimbs = Overhangs(top, 1.6f, 5.5f, 3.8f, 6.5f);
            var lamps = Spread(lampLimbs, 4, 1.4f, x => -Mathf.Abs(x.at.y - GroundH(x.at.x, x.at.z) - 4.8f) + x.r * 0.3f, hangs);
            foreach (var a in lamps) { float h = a.y - GroundH(a.x, a.z); HangLamp(a, Mathf.Max(0.3f, h - 2.4f - 1.35f), "Tree"); }
            hangNotes.Add($"tree: {hangs.Count} rope hangs ({limbs.Count} limb points found), {lamps.Count} lamps on chains ({lampLimbs.Count} points)");
            ClearProbe();
        }
        // gibbets and hanging cages on the west rise: the cage on a chain from the gibbet's arm, a lantern on its post
        var w = Rises[1].c;
        foreach (var (dx, dz, yaw) in new[] { (-2.5f, 1.5f, 70f), (2.8f, -1.2f, 200f), (0.5f, 3.4f, 120f) })
        {
            var p = new Vector2(w.x + dx, w.y + dz);
            string pick = Pick("SM_Prop_Gibbet_01", "SM_Prop_Gibbet_01", "SM_Prop_Gibbet_01_Damaged_01");
            if (pick.Contains("Damaged"))
            {
                // the broken cage lies on the ground where its gibbet fell: nothing hangs, nothing floats
                Put(DFP + "Props/SM_Prop_Gibbet_01_Damaged_01", tProps, On(p) + Vector3.down * 0.08f, yaw, 1.3f);
                Blocker("Gibbet", p, 0.7f, 2f); hangNotes.Add("west rise: a broken cage on the ground");
                continue;
            }
            var g = Put(DFP + "Props/" + pick, tProps, On(p), yaw, 1.5f);
            Blocker("Gibbet", p, 0.45f, 4f);
            if (!g) continue;
            Probe(g);
            var arm = Overhangs(p, 0.6f, 3.2f, 3.5f, 8f);
            // the cage hangs from the arm's far end
            var end = Spread(arm, 1, 0f, x => x.r);
            if (end.Count > 0)
            {
                var a = end[0]; float gy = GroundH(a.x, a.z), h = a.y - gy;
                var cg = Hang(DFP + "Props/" + Pick("SM_Prop_Gibbet_01_Cage_01", "SM_Prop_Cage_Small_01"), a, Mathf.Clamp(h - 2.16f - 1.1f, 0.5f, 2.2f), DFP + "Props/SM_Prop_Chain_02", 1f, 1f, 0.05f);
                hangNotes.Add($"west rise: a cage on a chain from the gibbet's arm {h:0.0} m up, its floor {(cg ? BoundsOf(cg).min.y - gy : 0):0.0} m above the ground");
            }
            else hangNotes.Add("west rise: NO arm point found on a gibbet");
            bool lit = false;
            foreach (float ly in new[] { yaw + 90f, yaw - 90f, yaw + 180f }) if (PostLantern(new Vector3(p.x, 0, p.y), ly, 2.6f, "Gibbet")) { lit = true; break; }
            if (!lit) hangNotes.Add("west rise: no post face found for a lantern");
            ClearProbe();
        }
        Put(DFP + "Props/SM_Prop_Cage_Large_01", tProps, On(w.x - 4.5f, w.y - 3f), 15, 1.35f); Blocker("Cage", new Vector2(w.x - 4.5f, w.y - 3f), 1.0f, 3f);
        // gallows on the east rise: the body on a rope from the beam's middle, a lantern on a post
        var e = Rises[2].c;
        foreach (var (dx, dz, yaw) in new[] { (-1.5f, 0.5f, 100f), (3.2f, 2.8f, 160f) })
        {
            var p = new Vector2(e.x + dx, e.y + dz);
            var g = Put(DFP + "Props/SM_Prop_Gallows_01", tProps, On(p), yaw, 1.45f);
            var dir = Quaternion.Euler(0, yaw, 0) * Vector3.right; var p2 = new Vector2(dir.x, dir.z);
            if (g)
            {
                Probe(g);
                var gb = BoundsOf(g); var gc = new Vector2(gb.center.x, gb.center.z);
                var beam = Overhangs(gc, 0f, 2.0f, 4.0f, 8f);
                var mid = Spread(beam, 1, 0f, x => -x.r);
                if (mid.Count > 0)
                {
                    var a = mid[0]; float gy = GroundH(a.x, a.z), h = a.y - gy;
                    var body = Hang(DFP + "Props/" + Pick("SM_Prop_Gallows_01_Body_01", "SM_Prop_Gallows_01_Body_02"), a, Mathf.Clamp(h - 2.62f - 1.8f, 0.4f, 2.5f), DFP + "Props/SM_Prop_Rope_Hanging_01", 1.45f, 0.6f, 0.2f);
                    hangNotes.Add($"east rise: a body on a rope from the gallows beam {h:0.0} m up, feet {(body ? BoundsOf(body).min.y - gy : 0):0.0} m above the ground");
                }
                else hangNotes.Add("east rise: NO beam point found on a gallows");
                bool lit = false;
                // from outside the end of the beam, along it, onto the outer face of an end post
                // (the posts stand off the bounds' centre line: the braces reach out on one side; try lines across it)
                var across = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                foreach (float ly in new[] { yaw + 90f, yaw - 90f })
                {
                    for (float off = -0.9f; off <= 0.91f && !lit; off += 0.15f)
                        if (PostLantern(new Vector3(gc.x, 0, gc.y) + across * off, ly, 2.4f, "Gallows", 7f)) lit = true;
                    if (lit) break;
                }
                if (!lit) hangNotes.Add("east rise: no post face found for a lantern");
                ClearProbe();
            }
            Blocker("GallowsPost", p + p2 * 1.4f, 0.35f, 4f); Blocker("GallowsPost", p - p2 * 1.4f, 0.35f, 4f);
        }
        Put(DFP + "Props/SM_Prop_Cage_Large_01", tProps, On(e.x + 5f, e.y - 3.5f), 200, 1.35f); Blocker("Cage", new Vector2(e.x + 5f, e.y - 3.5f), 1.0f, 3f);
        // the broken cart on the track
        var cp = new Vector2(10, 10); Put(DFP + "Props/SM_Prop_Wagon_01_Damaged_01", tProps, On(cp), 25, 1f); Blocker("Cart", cp, 1.5f, 2.5f);
        notes.Add("set: gallows tree on the middle rise, gibbets (cages on chains) + a large cage on the west rise, 2 gallows (bodies on ropes) + a cage on the east rise, a broken cart; lanterns on posts and lamps on chains");
        notes.Add($"round 31 hangs: {ropes} ropes and chains");
        notes.AddRange(hangNotes);
    }

    // ------------------------------------------------------------------ the edge: a low ruined dry-stone wall, the barrier on its line

    static readonly Vector2[] Ring = { new Vector2(-CutC, -Half), new Vector2(CutC, -Half), new Vector2(Half, -CutC), new Vector2(Half, CutC), new Vector2(CutC, Half), new Vector2(-CutC, Half), new Vector2(-Half, CutC), new Vector2(-Half, -CutC) };

    static Material dryStone;
    static Mesh StoneBoxes(List<(Vector3 min, Vector3 max)> boxes)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
        void Q(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector2 s0, Vector2 s1) { int i = v.Count; v.AddRange(new[] { p0, p1, p2, p3 }); uv.AddRange(new[] { s0, new Vector2(s1.x, s0.y), s1, new Vector2(s0.x, s1.y) }); tr.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 }); }
        foreach (var (a, b) in boxes)
        {
            Q(new Vector3(a.x, b.y, a.z), new Vector3(b.x, b.y, a.z), new Vector3(b.x, b.y, b.z), new Vector3(a.x, b.y, b.z), new Vector2(a.x, a.z) * 0.6f, new Vector2(b.x, b.z) * 0.6f);
            Q(new Vector3(a.x, a.y, a.z), new Vector3(a.x, b.y, a.z), new Vector3(a.x, b.y, b.z), new Vector3(a.x, a.y, b.z), new Vector2(a.z, a.y) * 0.6f, new Vector2(b.z, b.y) * 0.6f);
            Q(new Vector3(b.x, a.y, b.z), new Vector3(b.x, b.y, b.z), new Vector3(b.x, b.y, a.z), new Vector3(b.x, a.y, a.z), new Vector2(a.z, a.y) * 0.6f, new Vector2(b.z, b.y) * 0.6f);
            Q(new Vector3(b.x, a.y, a.z), new Vector3(b.x, b.y, a.z), new Vector3(a.x, b.y, a.z), new Vector3(a.x, a.y, a.z), new Vector2(a.x, a.y) * 0.6f, new Vector2(b.x, b.y) * 0.6f);
            Q(new Vector3(a.x, a.y, b.z), new Vector3(a.x, b.y, b.z), new Vector3(b.x, b.y, b.z), new Vector3(b.x, a.y, b.z), new Vector2(a.x, a.y) * 0.6f, new Vector2(b.x, b.y) * 0.6f);
        }
        var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); return m;
    }

    static bool InGateGap(Vector2 a, Vector2 d, float u0, float u1, float half)
    {
        foreach (var (gat, _, _) in Gates)
        {
            if (Mathf.Abs(Vector2.Dot(gat - a, new Vector2(d.y, -d.x))) > 0.2f) continue;
            float ug = Vector2.Dot(gat - a, d); if (u1 > ug - half && u0 < ug + half) return true;
        }
        return false;
    }

    static void Edge()
    {
        // dry stone: a rough cobble texture in warm grey-brown
        const int N = 256; var tx = new Texture2D(N, N, TextureFormat.RGB24, true);
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float u = x / (float)N * 3f, w = y / (float)N * 3f; float e = Slab(u, w, 0.7f, 0.42f, 0.08f, out float tone);
                tx.SetPixel(x, y, Color.Lerp(Hex("2A2220"), Color.Lerp(Hex("7A6656"), Hex("5A4A44"), tone) * (0.9f + 0.15f * Mathf.PerlinNoise(u * 5, w * 5)), e));
            }
        tx.Apply(); dryStone = Lit("GallowsHeath_DryStone", Color.white, 0.08f, null, 0, SaveTexture("GallowsHeath_DryStone", tx, false));
        string[] pieces = { "SM_Bld_Wall_Ruin_01", "SM_Bld_Wall_Ruin_02", "SM_Bld_Wall_Ruin_03", "SM_Bld_Wall_Ruin_04", "SM_Bld_Wall_Ruin_05" };
        float depthMax = 0, topMin = 99, topMax = 0;
        for (int i = 0; i < 8; i++)
        {
            Vector2 a = Ring[i], b = Ring[(i + 1) % 8]; float len = (b - a).magnitude; var d = (b - a).normalized;
            int count = Mathf.Max(1, Mathf.RoundToInt(len / 2.6f));
            for (int k = 0; k < count; k++)
            {
                var p0 = a + d * (k * len / count); var p1 = a + d * ((k + 1) * len / count); var c = (p0 + p1) * 0.5f;
                string piece = Pick(pieces);
                if (InGateGap(a, d, k * len / count, (k + 1) * len / count, 2.3f)) continue;   // round 31: the gate stands here
                var go = Put(DFP + "Building/" + piece, tDress, On(c), 0, 1f);
                if (!go) continue;
                // fit: height 1.0 to 1.35 m, stretched to fill the step, long axis along the run, centred on the line
                var bd = BoundsOf(go); bool alongZ = bd.size.z > bd.size.x; float h = R(1.0f, 1.35f), s = h / Mathf.Max(0.01f, bd.size.y);
                float L = (alongZ ? bd.size.z : bd.size.x) * s; float yaw = alongZ ? Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg : -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                go.transform.rotation = Quaternion.Euler(0, yaw + (rng.NextDouble() < 0.5 ? 180 : 0), 0);
                go.transform.localScale = alongZ ? new Vector3(s, s, s * (len / count + 0.25f) / L) : new Vector3(s * (len / count + 0.25f) / L, s, s);
                bd = BoundsOf(go); float gy = Mathf.Min(GroundH(p0.x, p0.y), GroundH(p1.x, p1.y));
                go.transform.position += new Vector3(c.x - bd.center.x, gy - 0.15f - bd.min.y, c.y - bd.center.z);
                bd = BoundsOf(go); var n = new Vector3(d.y, 0, -d.x);
                depthMax = Mathf.Max(depthMax, Mathf.Abs(Vector3.Dot(bd.size, new Vector3(Mathf.Abs(n.x), 0, Mathf.Abs(n.z))))); topMin = Mathf.Min(topMin, bd.max.y - gy); topMax = Mathf.Max(topMax, bd.max.y - gy);
            }
            // the dry-stone base: one unbroken course 0.55 m high and 0.8 m deep on the line (the barrier's own footprint), in
            // 2 m steps that follow the ground, so the edge never opens where a ruin piece is broken
            int steps = Mathf.Max(1, Mathf.CeilToInt(len / 2f));
            var boxes = new List<(Vector3, Vector3)>();
            for (int k = 0; k < steps; k++)
            {
                float u0 = k * len / steps, u1 = (k + 1) * len / steps; var q0 = a + d * u0; var q1 = a + d * u1;
                float gy = Mathf.Min(GroundH(q0.x, q0.y), GroundH(q1.x, q1.y), GroundH((q0.x + q1.x) * 0.5f, (q0.y + q1.y) * 0.5f));
                float top = gy + R(0.5f, 0.6f);
                // round 31: the course opens for a gate (3.6 m between its posts)
                bool cut = false;
                foreach (var (gat, _, _) in Gates)
                {
                    if (Mathf.Abs(Vector2.Dot(gat - a, new Vector2(d.y, -d.x))) > 0.2f) continue;
                    float ug = Vector2.Dot(gat - a, d); if (u1 + 0.05f < ug - 1.85f || u0 - 0.05f > ug + 1.85f) continue;
                    cut = true;
                    if (ug - 1.85f - (u0 - 0.05f) > 0.05f) boxes.Add((new Vector3(-0.4f, gy - 0.4f, u0 - 0.05f), new Vector3(0.4f, top, ug - 1.85f)));
                    if ((u1 + 0.05f) - (ug + 1.85f) > 0.05f) boxes.Add((new Vector3(-0.4f, gy - 0.4f, ug + 1.85f), new Vector3(0.4f, top, u1 + 0.05f)));
                }
                if (!cut) boxes.Add((new Vector3(-0.4f, gy - 0.4f, u0 - 0.05f), new Vector3(0.4f, top, u1 + 0.05f)));
            }
            var bgo = new GameObject("DryStone_" + i); bgo.transform.SetParent(tDress, false);
            bgo.transform.SetPositionAndRotation(new Vector3(a.x, 0, a.y), Quaternion.LookRotation(new Vector3(d.x, 0, d.y)));
            bgo.AddComponent<MeshFilter>().sharedMesh = SaveMesh("GallowsHeath_DryStone_" + i, StoneBoxes(boxes));
            bgo.AddComponent<MeshRenderer>().sharedMaterial = dryStone;
            GameObjectUtility.SetStaticEditorFlags(bgo, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
            BoxB("Edge_" + i, On(a), On(b), 0.8f, 6f);
        }
        foreach (var (gat, inw, id) in Gates) { var hg = WorldRounds31.CemeteryGate(tDress, id, On(gat), new Vector3(inw.x, 0, inw.y), 1.0f); if (hg) notes.Add($"gate {id} at {gat} (The Rounds), leaves {hg.hinges.Length}"); }
        notes.Add($"edge: dry-stone wall on the field's line (square with cut corners at 35 m), tops {topMin:0.00} to {topMax:0.00} m above the ground, depth up to {depthMax:0.00} m; barrier 0.8 m thick on the same line");
    }

    // ------------------------------------------------------------------ dressing: grass, heather, rocks; dead trees only in the outer 8 m

    static void Dressing()
    {
        int trees = 0, tufts = 0, rocks = 0;
        // dead trees: in a band 2 to 7 m beyond the wall (round 27 proof: inside the field they stood between the camera and a
        // hero at the wall); none inside the field, so the fight area stays clear
        for (int i = 0; i < 400 && trees < 40; i++)
        {
            float x = R(-Half - 8f, Half + 8f), z = R(-Half - 8f, Half + 8f);
            float outD = Mathf.Max(Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - Half, ((Mathf.Abs(x) + Mathf.Abs(z)) - (CutC + Half)) * 0.7071f);
            if (outD < 2f || outD > 7f) continue;
            var p = new Vector2(x, z);
            var t = Put(DFP + "Environment/" + Pick("SM_Env_Tree_Dead_01", "SM_Env_Tree_Dead_02", "SM_Env_Tree_Dead_04"), tDress, On(p) + Vector3.down * 0.1f, R(0, 360), 1f);
            if (t) FitHeight(t, R(5f, 8.5f)); trees++;
        }
        for (int i = 0; i < 900; i++)
        {
            float x = R(-Half + 1, Half - 1), z = R(-Half + 1, Half - 1); var p = new Vector2(x, z);
            if (TrackD(x, z) < 1.6f || !Free(p, 0.4f)) continue;
            bool heather = Mathf.PerlinNoise(x * 0.032f + 30, z * 0.032f + 17) > 0.52f;
            string pf = heather ? SWE + Pick("SM_Env_Bush_Bramble_01", "SM_Env_Bush_Bramble_02") : SWE + Pick("SM_Env_SwampGrass_Small_01", "SM_Env_SwampGrass_Group_01", "SM_Env_Grass_Swamp_01");
            var g = Put(pf, tDress, On(p), R(0, 360), R(0.6f, 1.0f), false); if (!g) continue;
            if (BoundsOf(g).size.y > 0.7f) FitHeight(g, R(0.35f, 0.65f));
            tufts++; if (tufts > 420) break;
        }
        for (int i = 0; i < 60; i++)
        {
            float x = R(-Half + 3, Half - 3), z = R(-Half + 3, Half - 3); var p = new Vector2(x, z); if (!Free(p, 1.4f) || TrackD(x, z) < 2f) continue;
            bool big = rng.NextDouble() < 0.25; var r0 = Put(DFP + "Environment/" + (big ? Pick("SM_Env_Rock_01", "SM_Env_Rock_02", "SM_Env_Rock_03") : Pick("SM_Env_Rocks_Small_01", "SM_Env_Rocks_Small_02")), tDress, On(p) + Vector3.down * 0.15f, R(0, 360), 1f);
            if (r0) { FitHeight(r0, big ? R(0.9f, 1.4f) : R(0.25f, 0.45f)); if (big) Blocker("Rock", p, Mathf.Max(0.5f, BoundsOf(r0).extents.x * 0.8f), 2f); }
            rocks++;
        }
        // Pale Court burial cairns: where the dead come up (the field's grave spawns), each with a green pool
        // round 31 (owner note 11): the pools were plain green quads, "perfectly square"; now a soft pool with a ragged rim
        var pool = Glow("GallowsHeath_GravePool", new Color(0.24f, 1f, 0.54f, 0.7f), 0.7f, true, SoftPoolTex("GallowsHeath_GravePoolTex", 2731));
        foreach (var gp in GravePts)
        {
            var b = Put(DFP + "Environment/SM_Env_Rocks_Small_01", tDress, On(gp) + Vector3.down * 0.1f, R(0, 360), 1f); if (b) FitHeight(b, 0.4f);
            var disc = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(disc.GetComponent<Collider>()); disc.name = "GravePool";
            disc.transform.SetParent(tFx, false); disc.transform.position = On(gp) + Vector3.up * 0.06f; disc.transform.rotation = Quaternion.Euler(90, R(0, 360), 0); disc.transform.localScale = new Vector3(R(3.4f, 4.0f), R(2.6f, 3.2f), 1);
            disc.GetComponent<MeshRenderer>().sharedMaterial = pool; disc.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            PointLight(tLights, "Light_Grave", On(gp) + Vector3.up * 0.7f, Wight, 6f, 2.0f);
        }
        notes.Add($"dressing: {trees} dead trees (2 to 7 m beyond the wall), {tufts} grass / heather tufts (no collider), {rocks} rocks, {GravePts.Length} cairns with green pools");
    }
    static readonly Vector2[] GravePts = { new Vector2(-9, 9), new Vector2(10, -1), new Vector2(-2, -9), new Vector2(-21, 12), new Vector2(22, 18), new Vector2(-3, 24) };

    static void Backdrop()
    {
        // the moor beyond the wall: dead trees and rocks rising toward the far hills (no colliders)
        for (int i = 0; i < 90; i++)
        {
            float ang = R(0, Mathf.PI * 2), d = R(Half + 12f, 90f); var p = new Vector2(Mathf.Cos(ang) * d, Mathf.Sin(ang) * d);
            var t = Put(DFP + "Environment/" + Pick("SM_Env_Tree_Dead_01", "SM_Env_Tree_Dead_02", "SM_Env_Tree_Dead_03", "SM_Env_Rock_Cliff_01", "SM_Env_Rock_02"), tBack, On(p) + Vector3.down * 0.2f, R(0, 360), 1f, false);
            if (t) FitHeight(t, R(4f, 10f));
        }
        var crows = Put(DFA + "FX/FX_Bats_01", tFx, On(Rises[0].c) + Vector3.up * 14f, 0, 1.3f, false, true); if (crows) { crows.name = "Crows"; TintParticles(crows, Hex("120C14")); }
        var crows2 = Put(DFA + "FX/FX_Bats_01", tFx, On(Rises[1].c) + Vector3.up * 11f, 0, 0.9f, false, true); if (crows2) { crows2.name = "Crows"; TintParticles(crows2, Hex("120C14")); }
        foreach (var p in new[] { new Vector3(-55, 1, 10), new Vector3(50, 1, -20), new Vector3(0, 1, 60) }) TintParticles(Put(DFA + "FX/FX_Fog_01", tFx, p, 0, 1.4f, false, true), Hex("8A5A3A"), 0.3f);
    }

    // ------------------------------------------------------------------ markers

    static Transform Marker(string name, Vector2 p, float yaw) { var t = new GameObject(name).transform; t.SetParent(tMarks, false); t.position = On(p); t.rotation = Quaternion.Euler(0, yaw, 0); return t; }

    static void Markers()
    {
        Physics.SyncTransforms();
        var bm = root.gameObject.AddComponent<BattleMarkers>();
        bm.provinceId = "gallows_heath"; bm.provinceName = "Gallows Heath"; bm.kind = "Arena";
        bm.centre = Vector3.zero; bm.radius = 33f; bm.halfExtents = new Vector2(Half, Half);
        var corners = Corners.Select(c => Marker("StartCorner_" + c.tag, c.p, YawTo(c.p.x, c.p.y, 0, 0))).ToArray();
        bm.startCorners = corners; bm.heroStart = Marker("HeroStart", Corners[0].p, YawTo(Corners[0].p.x, Corners[0].p.y, 0, 0));
        bm.captainSpot = Marker("CaptainSpot", new Vector2(0, 15), 180); bm.gate = Marker("Gate", new Vector2(0, Half - 1.5f), 180);
        Marker("Banner", Vector2.zero, 0);
        var edge = new List<Transform>(); int k = 0;
        foreach (var a in new[] { 15f, 50f, 90f, 130f, 165f, 200f, 235f, 270f, 305f, 340f })
        {
            float r = a * Mathf.Deg2Rad; var dir = new Vector2(Mathf.Sin(r), Mathf.Cos(r)); float scale = 31.5f / Mathf.Max(Mathf.Abs(dir.x), Mathf.Abs(dir.y));
            var p = dir * Mathf.Min(scale, 31.5f * 1.1f); p = Vector2.ClampMagnitude(p, 37f); if (Mathf.Abs(p.x) + Mathf.Abs(p.y) > CutC + Half - 5f) p *= (CutC + Half - 5f) / (Mathf.Abs(p.x) + Mathf.Abs(p.y));
            edge.Add(Marker($"Spawn_Edge_{++k:00}", p, YawTo(p.x, p.y, 0, 0)));
        }
        bm.edgeSpawns = edge.ToArray();
        bm.graveSpawns = GravePts.Select((g, i) => Marker($"Spawn_Grave_{i + 1:00}", g, YawTo(g.x, g.y, 0, 0))).ToArray();
        bm.placeSlots = Slots.Select((s, i) => Marker($"PlaceSlot_{i + 1:00}", s, 0)).ToArray();
        notes.Add("markers: HeroStart = StartCorner_SW; StartCorner_SW (-25,-25), _SE (25,-25), _N (0,27); 10 edge spawns 31.5 m out; 6 cairn graves; 8 place slots");
    }

    // ------------------------------------------------------------------ light: just after sunset

    static Material SunsetSky()
    {
        const int W = 2048, Hh = 1024; var t = new Texture2D(W, Hh, TextureFormat.RGB24, false);
        Color zen = Hex("0C0A2E"), high = Hex("2A1858"), mid = Hex("4A2C6A"), lowW = Hex("FF8A3A"), lowW2 = Hex("FFB25A"), lowE = Hex("2E2A6A"), cloud = Hex("22183E"), cloudLit = Hex("E8823C");
        for (int y = 0; y < Hh; y++)
        {
            float el = (y / (Hh - 1f)) * 180f - 90f;   // -90 .. 90
            for (int x = 0; x < W; x++)
            {
                float az = x / (float)W * 360f;            // 0 = +z (north) in Unity's panoramic mapping, 90 = east? (u=0.75 faces -x for this mapping: checked by render)
                float west = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(az * Mathf.Deg2Rad)), 1.4f);   // Unity's lat-long panorama: u = 0 (and 1) faces -x, the west
                Color c;
                if (el < 0) c = Color.Lerp(Hex("1A1020"), Hex("2E1A2A"), SS(-30, 0, el));
                else
                {
                    var horizon = Color.Lerp(lowE, Color.Lerp(lowW, lowW2, SS(0.7f, 1f, west)), west);
                    c = Color.Lerp(horizon, mid, SS(0f, 14f, el)); c = Color.Lerp(c, high, SS(10f, 38f, el)); c = Color.Lerp(c, zen, SS(35f, 85f, el));
                    // round 31 (owner note 12, a seam in the sky): the clouds' noise did not wrap at u = 0 / 1. It is now read round a
                    // circle in the noise plane (the circle slides with the elevation), so the image's two edges are the same sky,
                    // with no fold (a first try with two noises on cos and sin mirrored the clouds into a V at the seam)
                    float th = x / (float)W * Mathf.PI * 2f;
                    float Ring(float rad, float off, float yy) => Mathf.PerlinNoise(Mathf.Cos(th) * rad + yy + off, Mathf.Sin(th) * rad + off * 1.7f);
                    float cl = Ring(1.3f, 3f, y * 0.03f) * Ring(3.6f, 11f, y * 0.02f);
                    float band = SS(3f, 9f, el) * SS(26f, 14f, el);
                    c = Color.Lerp(c, Color.Lerp(cloud, cloudLit, west * SS(18f, 6f, el)), SS(0.22f, 0.36f, cl) * band * 0.85f);
                }
                t.SetPixel(x, y, c);
            }
        }
        t.Apply();
        var saved = SaveTexture("GallowsHeath_SkyPano", t, false, false, 2048);
        // round 31: no mip maps on the panorama: at the wrap the shader's u jumps from 1 to 0 and picked the smallest mip,
        // drawing a thin dotted line down the sky
        var sti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(saved)); sti.mipmapEnabled = false; sti.SaveAndReimport();
        saved = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GetAssetPath(saved));
        return Mat("GallowsHeath_Sky", "Skybox/Panoramic", m => { m.SetTexture("_MainTex", saved); m.SetFloat("_Exposure", 1.0f); m.SetFloat("_Rotation", 0f); m.SetFloat("_ImageType", 0f);
            // round 31: latitude-longitude mapping, set by its keyword too (the float alone left the 6-frames keyword free to
            // come on, which drew dark cube-face wedges over the sky)
            m.SetFloat("_Mapping", 1f); m.DisableKeyword("_MAPPING_6_FRAMES_LAYOUT"); m.EnableKeyword("_MAPPING_LATITUDE_LONGITUDE_LAYOUT"); });
    }

    static void Lighting()
    {
        var sunGo = new GameObject("Sun"); sunGo.transform.SetParent(tSky, false);
        var sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.color = Hex("FFBC78"); sun.intensity = 2.3f;
        sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.75f; sunGo.transform.rotation = Quaternion.Euler(13, 95, 0);   // low, from the west, shining east
        RenderSettings.sun = sun;
        var skyGo = new GameObject("DuskFill"); skyGo.transform.SetParent(tSky, false);
        var fill = skyGo.AddComponent<Light>(); fill.type = LightType.Directional; fill.color = Hex("6A5AE0"); fill.intensity = 0.42f; fill.shadows = LightShadows.None; skyGo.transform.rotation = Quaternion.Euler(35, 250, 0);
        RenderSettings.skybox = SunsetSky();
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("3E4AA0") * 0.9f; RenderSettings.ambientEquatorColor = Hex("B8743A") * 0.8f; RenderSettings.ambientGroundColor = Hex("3A2430") * 0.9f;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 95f; RenderSettings.fogEndDistance = 330f; RenderSettings.fogColor = Hex("A0663E");
        RenderSettings.reflectionIntensity = 0.5f;
        PostVolume(tSky, "GallowsHeath_PostProfile", new Grade
        {
            exposure = 0.3f, contrast = 22f, saturation = 16f, shadows = new Vector4(0.96f, 0.95f, 1.10f, 0f), highlights = new Vector4(1.06f, 1.0f, 0.94f, 0f),
            bloom = 0.75f, bloomThreshold = 1.0f, bloomScatter = 0.7f, vignette = 0.3f, vignetteColor = Hex("0A0410"),
        });
    }

    // ------------------------------------------------------------------ editor stills (building only; the proof is the player)

    public static void Render()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        string outDir = System.IO.Path.GetFullPath(ShotDir); Directory.CreateDirectory(outDir);
        var cam = new GameObject("ShotCamera").AddComponent<Camera>(); cam.fieldOfView = 50; cam.nearClipPlane = 0.1f; cam.farClipPlane = 600; cam.allowHDR = true;
        var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        SimulateParticles(6f);
        cam.transform.position = new Vector3(-30, 14, -36); cam.transform.LookAt(new Vector3(0, 0, 4)); WarmUp(cam, outDir);
        Shot(cam, outDir, "heath_01_from_sw");
        cam.transform.position = new Vector3(6, 3, 2); cam.transform.LookAt(new Vector3(-40, 3, 0)); Shot(cam, outDir, "heath_02_facing_sunset");
        cam.transform.position = new Vector3(20, 4, -26); cam.transform.LookAt(new Vector3(0, 3, 4)); Shot(cam, outDir, "heath_03_tree");
        RenderSettings.fog = false; cam.orthographic = true; cam.orthographicSize = 40; cam.transform.position = new Vector3(0, 150, 0); cam.transform.rotation = Quaternion.Euler(90, 0, 0);
        Shot(cam, outDir, "heath_00_top", 1600, 1600);
    }
}
