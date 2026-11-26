using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static WorldKit;

/// Gravemarch World (2026-11-17): builds the MARCH battlefields. One builder, four places:
///   Fen     Battle_Blackfen      a causeway through the fen to the Drowned Shrine            (Hex, Shrine)
///   Cinder  Battle_Cinderwick    the burning street of a forge-town, up to the Great Forge   (Ash, Forge)
///   Rime    Battle_Rimewatch     a pass between snow slopes, up to the watch-tower armoury   (Frost, Armoury)
///   Vesper  Battle_VesperAbbey   the pilgrim road through graves and shrines to the abbey    (Iron, Shrine)
///   MarchBuilder.BuildT(theme) / RenderT(theme); Build() and Render() are the Fen.
/// Every march has the same skeleton, so Core's pacing holds: 9 waypoints, 220 to 232 m of road 11 m wide, a start
/// pocket, two pockets on the way (waypoints 4 and 7) and the site's pocket (radius 17) at the end; a walkable shelf
/// 10 m wide each side that the ambushers cross; invisible rails 18 m either side of the centre line; one flat ground
/// collider at y = 0. The way always reads the same: the road is a different colour from its surroundings, orange or
/// gold lights stand every 17 m, green pools mark where the dead come up, and a column of light stands over the site.
public static class MarchBuilder
{
    public enum Theme { Fen, Cinder, Rime, Vesper }

    class Def { public string scene, id, name, key; public Vector2[] way; }
    static readonly Dictionary<Theme, Def> Defs = new Dictionary<Theme, Def>
    {
        { Theme.Fen, new Def { scene = "Battle_Blackfen", id = "blackfen", name = "Blackfen", key = "Blackfen",
            way = new[] { new Vector2(0, 0), new Vector2(0, 28), new Vector2(-14, 52), new Vector2(-18, 80), new Vector2(-4, 104), new Vector2(16, 124), new Vector2(22, 150), new Vector2(10, 174), new Vector2(0, 196) } } },
        { Theme.Cinder, new Def { scene = "Battle_Cinderwick", id = "cinderwick", name = "Cinderwick", key = "Cinderwick",
            way = new[] { new Vector2(0, 0), new Vector2(0, 30), new Vector2(14, 56), new Vector2(16, 84), new Vector2(2, 108), new Vector2(-16, 128), new Vector2(-18, 156), new Vector2(-6, 180), new Vector2(0, 204) } } },
        { Theme.Rime, new Def { scene = "Battle_Rimewatch", id = "rimewatch", name = "Rimewatch", key = "Rimewatch",
            way = new[] { new Vector2(0, 0), new Vector2(0, 26), new Vector2(22, 46), new Vector2(30, 72), new Vector2(10, 96), new Vector2(-16, 112), new Vector2(-22, 140), new Vector2(-4, 164), new Vector2(6, 186) } } },
        { Theme.Vesper, new Def { scene = "Battle_VesperAbbey", id = "vesper_abbey", name = "Vesper Abbey", key = "Vesper",
            way = new[] { new Vector2(0, 0), new Vector2(0, 30), new Vector2(-10, 58), new Vector2(-12, 86), new Vector2(-2, 112), new Vector2(12, 136), new Vector2(14, 164), new Vector2(6, 188), new Vector2(0, 210) } } },
    };
    static readonly float[] Pocket = { 10f, 0, 0, 13f, 0, 0, 12f, 0, 17f };

    public const string ScenePath = SceneDir + "Battle_Blackfen.unity";
    public static string ScenePathOf(Theme t) => SceneDir + Defs[t].scene + ".unity";
    public const string ShotDir = "docs/shots/world/round4";
    const int Seed = 3317;
    const float WaterY = -0.3f, RoadHalf = 5.5f, Shelf = 10f, Lat = 18f;
    static float X0 = -85f, X1 = 85f, Z0 = -34f, Z1 = 244f;       // the painted ground

    static Theme T; static Def D; static Vector2[] Way; static Vector2 End;
    static Transform root, tArch, tProps, tDress, tFen, tBack, tBlock, tLights, tFx, tMarks, tSky;
    static readonly List<string> notes = new List<string>();
    static Vector2[] path; static float[] cum; static float total;
    static float[,] field; const float FStep = 1f; static int fw, fh;
    static readonly List<Vector3> ambush = new List<Vector3>();   // x, z, yaw

    // ------------------------------------------------------------------ entry points

    public static void Build() { BuildT(Theme.Fen); }
    public static void Render() { RenderT(Theme.Fen); }

    public static void BuildT(Theme t)
    {
        T = t; D = Defs[t]; Way = D.way; End = Way[Way.Length - 1]; Z1 = End.y + 50f;
        rng = new System.Random(Seed + (int)t * 101); notes.Clear(); missing.Clear(); ambush.Clear();
        Directory.CreateDirectory(GenDir); Directory.CreateDirectory(SceneDir); AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        root = new GameObject(D.scene).transform;
        tArch = Group(root, "Architecture"); tProps = Group(root, "Props"); tDress = Group(root, "Dressing"); tFen = Group(root, "Surround"); tBack = Group(root, "Backdrop");
        tBlock = Group(root, "Blockers"); tLights = Group(root, "Lights"); tFx = Group(root, "Fx"); tMarks = Group(root, "Markers"); tSky = Group(root, "Lighting");

        BuildPath();
        Ground();
        Landing();
        Road();
        switch (T)
        {
            case Theme.Fen: Hamlet(); EffigyRing(); Shrine(); break;
            case Theme.Cinder: CinderPockets(); Forge(); break;
            case Theme.Rime: RimePockets(); Armoury(); break;
            case Theme.Vesper: VesperPockets(); Abbey(); break;
        }
        Ambushes();
        switch (T)
        {
            case Theme.Fen: Fen(); break;
            case Theme.Cinder: Town(); break;
            case Theme.Rime: Pass(); break;
            case Theme.Vesper: Heath(); break;
        }
        FarPeaks();
        Boundary();
        Markers();
        Lighting();

        foreach (var tr in tBlock.GetComponentsInChildren<Transform>()) { tr.gameObject.layer = 0; tr.gameObject.isStatic = true; }
        notes.Add($"road length {total:0} m, {Way.Length} waypoints, {ambush.Count} ambush spawns");
        notes.Add(MergeShadows(root, D.scene.Replace("Battle_", ""), tBack));
        File.WriteAllLines("docs/import/march_report_" + D.key + ".txt", Stats(D.name + " march battlefield build report (MarchBuilder, " + T + ")", root, notes));
        EditorSceneManager.SaveScene(scene, ScenePathOf(t));
        AssetDatabase.SaveAssets();
        Debug.Log("[MarchBuilder] built " + ScenePathOf(t) + (missing.Count > 0 ? "  MISSING: " + string.Join(", ", missing) : ""));
    }

    // ------------------------------------------------------------------ the road as maths

    static void BuildPath()
    {
        var o = new List<Vector2>(); const int sub = 8;
        for (int i = 0; i + 1 < Way.Length; i++)
        {
            Vector2 p0 = Way[Mathf.Max(i - 1, 0)], p1 = Way[i], p2 = Way[i + 1], p3 = Way[Mathf.Min(i + 2, Way.Length - 1)];
            for (int s = 0; s < sub; s++)
            {
                float t = (float)s / sub, t2 = t * t, t3 = t2 * t;
                o.Add(0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
            }
        }
        o.Add(Way[Way.Length - 1]);
        path = o.ToArray(); cum = new float[path.Length]; total = 0;
        for (int i = 1; i < path.Length; i++) { total += Vector2.Distance(path[i - 1], path[i]); cum[i] = total; }
        fw = Mathf.CeilToInt((X1 - X0) / FStep) + 2; fh = Mathf.CeilToInt((Z1 - Z0) / FStep) + 2; field = new float[fw, fh];
        for (int j = 0; j < fh; j++)
            for (int i = 0; i < fw; i++)
                field[i, j] = RoadDExact(new Vector2(X0 + i * FStep, Z0 + j * FStep));
    }

    static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
        return Vector2.Distance(p, a + ab * t);
    }

    static float RoadDExact(Vector2 p)
    {
        float d = 1e9f; for (int i = 0; i + 1 < path.Length; i++) d = Mathf.Min(d, SegDist(p, path[i], path[i + 1]));
        d -= RoadHalf;
        for (int i = 0; i < Way.Length; i++) if (Pocket[i] > 0) d = Mathf.Min(d, Vector2.Distance(p, Way[i]) - Pocket[i]);
        return d;
    }

    /// Signed distance to the road or a pocket: below 0 on the paving, 0..10 on the shelf, beyond that out of bounds.
    static float RoadD(float x, float z)
    {
        float fx = Mathf.Clamp((x - X0) / FStep, 0, fw - 1.001f), fz = Mathf.Clamp((z - Z0) / FStep, 0, fh - 1.001f);
        int ix = (int)fx, iz = (int)fz; float tx = fx - ix, tz = fz - iz;
        return Mathf.Lerp(Mathf.Lerp(field[ix, iz], field[ix + 1, iz], tx), Mathf.Lerp(field[ix, iz + 1], field[ix + 1, iz + 1], tx), tz);
    }

    /// A point at arc length s along the road, pushed sideways (positive = right of the way of travel); yaw = the road's heading.
    static Vector3 At(float s, float side, out float yaw)
    {
        s = Mathf.Clamp(s, 0, total - 0.01f); int i = 1; while (i < path.Length - 1 && cum[i] < s) i++;
        Vector2 a = path[i - 1], b = path[i]; float t = Mathf.InverseLerp(cum[i - 1], cum[i], s); var dir = (b - a).normalized;
        var p = Vector2.Lerp(a, b, t) + new Vector2(dir.y, -dir.x) * side; yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
        return new Vector3(p.x, 0, p.y);
    }

    static float N(float x, float z, float f, float o = 0) => Mathf.PerlinNoise(x * f + 300f + o, z * f + 300f + o * 1.7f);

    // ------------------------------------------------------------------ helpers

    static void Blocker(string name, float x, float z, float radius, float height = 4f)
    {
        var go = new GameObject("B_" + name); go.transform.SetParent(tBlock, false); go.transform.position = new Vector3(x, 0, z);
        var c = go.AddComponent<CapsuleCollider>(); c.radius = radius; c.height = Mathf.Max(height, radius * 2); c.center = new Vector3(0, c.height * 0.5f, 0); c.direction = 1;
    }

    static void WallBox(string name, Vector3 a, Vector3 b, float thickness = 1.5f, float height = 6f)
    {
        var go = new GameObject("B_" + name); go.transform.SetParent(tBlock, false);
        var d = b - a; go.transform.position = (a + b) * 0.5f + Vector3.up * height * 0.5f;
        go.transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        go.AddComponent<BoxCollider>().size = new Vector3(thickness, height, d.magnitude);
    }

    static Transform Marker(string name, float x, float z, float yaw)
    {
        var t = new GameObject(name).transform; t.SetParent(tMarks, false);
        t.position = new Vector3(x, 0, z); t.rotation = Quaternion.Euler(0, yaw, 0);
        return t;
    }

    static void Brazier(string name, float x, float z, Color c, float range, float intensity, string bowlName = "SM_Prop_Brazier_04", float scale = 1.45f)
    {
        var bowl = Put(DFO + "Props/" + bowlName, tProps, new Vector3(x, 0, z), R(0, 360), scale);
        float top = bowl ? BoundsOf(bowl).max.y : 1.6f;
        if (bowl && bowlName == "SM_Prop_Brazier_04") Put(DFO + "Props/SM_Prop_Brazier_04_Insert_01", tProps, new Vector3(x, top - 0.22f, z), 0, scale, false);
        var fx = Put(DFO + "FX/FX_Fire_01", tFx, new Vector3(x, top - 0.1f, z), 0, 1.1f, false, true);
        if (fx) { fx.name = "Flame_" + name; if (c != Torch && c != TorchDeep) TintParticles(fx, c); }
        PointLight(tLights, "Light_" + name, new Vector3(x, top + 0.8f, z), c, range, intensity);
        Blocker(name, x, z, 0.5f, 2f);
    }

    static void Ember(Vector3 pos, Color c, float radius, float power = 6f)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = "Ember"; Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(tFx, false); go.transform.position = pos; go.transform.localScale = new Vector3(radius * 1.5f, radius * 2.4f, radius * 1.5f);
        var r = go.GetComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        r.sharedMaterial = Lit("World_Ember_" + ColorUtility.ToHtmlStringRGB(c), c, 0f, c, power);
    }

    /// A square tower of Dark Fortress wall modules (5 x 6 m each at scale 1) with battlements and, if asked, a spire.
    static void Tower(float x, float z, int levels, float s, bool spire, Transform parent, bool door = false)
    {
        float w = 5f * s;
        (Vector3 off, float yaw)[] sides = { (new Vector3(0, 0, -w / 2), 0), (new Vector3(0, 0, w / 2), 180), (new Vector3(w / 2, 0, 0), 90), (new Vector3(-w / 2, 0, 0), -90) };
        int si = 0;
        foreach (var (off, yaw) in sides)
        {
            for (int l = 0; l < levels; l++)
                Put(DFO + "Buildings/" + (l == 0 && si == 0 && door ? "SM_Bld_Wall_L_Door_01" : l == levels - 1 ? "SM_Bld_Wall_L_02" : Pick("SM_Bld_Wall_L_01", "SM_Bld_Wall_L_03")), parent, new Vector3(x, l * 6f * s, z) + off, yaw, s);
            Put(DFO + "Buildings/SM_Bld_Battlements_01", parent, new Vector3(x, levels * 6f * s - 0.6f * s, z) + off * 1.02f, yaw, s);
            si++;
        }
        if (spire) Put(DFA + "Building/SM_Bld_Roof_Cap_Large_01", parent, new Vector3(x, levels * 6f * s - 0.2f, z), 0, w * 0.98f / 3.9f);
    }

    // ------------------------------------------------------------------ ground

    static float GroundH(float x, float z)
    {
        float rd = RoadD(x, z);
        switch (T)
        {
            case Theme.Fen: return Mathf.Lerp(0f, -1.6f, SS(Shelf, Shelf + 4.5f, rd));
            case Theme.Cinder: return SS(13f, 30f, rd) * (1.0f + 3.2f * N(x, z, 0.06f, 5));                                         // ash dunes and rubble mounds
            case Theme.Rime: return SS(13f, 36f, rd) * (6f + 11f * N(x, z, 0.035f, 5)) + SS(13f, 20f, rd) * 1.5f * N(x, z, 0.2f, 9);   // the walls of the pass
            default: return SS(13f, 42f, rd) * (1.2f + 5f * N(x, z, 0.03f, 5));                                                   // rolling heath
        }
    }

    static Color GroundColor(float x, float z)
    {
        float rd = RoadD(x, z); float n1 = N(x, z, 0.07f), n2 = N(x, z, 0.33f, 11), n3 = N(x, z, 1.4f, 23);
        float onRoad = 1f - SS(-0.5f, 0.4f, rd + (n3 - 0.5f) * 1.2f), kerb = (1f - SS(0f, 0.3f, Mathf.Abs(rd + 0.45f))) * 0.7f, outK = SS(Shelf - 1f, Shelf + 2.5f, rd);
        float siteK = (1f - SS(15.5f, 17f, Vector2.Distance(new Vector2(x, z), End))) * 0.85f;
        Color col, road, kerbC, site, outside;
        switch (T)
        {
            case Theme.Fen:
                col = Color.Lerp(Hex("1E2A16"), Hex("2A6A34"), SS(0.44f, 0.56f, n2));
                col = Color.Lerp(col, Hex("3C7426"), SS(0.60f, 0.72f, n1) * 0.6f);
                col = Color.Lerp(col, Hex("0C3A36"), SS(0.62f, 0.66f, n1 * 0.4f + n3 * 0.6f) * SS(2f, 4f, rd));
                road = Color.Lerp(Color.Lerp(Hex("4A3A26"), Hex("6A5638"), SS(0.40f, 0.50f, n3)), Color.Lerp(Hex("5C3E22"), Hex("7A5630"), n3), SS(0.52f, 0.62f, n2) * 0.7f);
                kerbC = Hex("9A7E52"); site = Hex("3A2C5A"); outside = Hex("0C1A16");
                break;
            case Theme.Cinder:
                // soot and ash, cracked with ember; the street is violet-dark cobble; nothing here is neutral grey
                col = Color.Lerp(Hex("1C1216"), Hex("34202A"), SS(0.42f, 0.56f, n2));
                col = Color.Lerp(col, Hex("5A3A4A"), SS(0.62f, 0.74f, n1) * 0.5f);
                col = Color.Lerp(col, Hex("FF6A1A"), SS(0.022f, 0.006f, Mathf.Abs(n2 - 0.45f)) * SS(0.46f, 0.6f, n1));
                road = Color.Lerp(Color.Lerp(Hex("2E2434"), Hex("4C3C52"), SS(0.40f, 0.50f, n3)), Hex("4A2E22"), SS(0.55f, 0.66f, n2) * 0.6f);
                kerbC = Hex("8A5A4A"); site = Hex("4A2A26");
                outside = Color.Lerp(Hex("1E1014"), Hex("7A2A10"), SS(0.60f, 0.70f, n1) * 0.55f);
                outside = Color.Lerp(outside, Hex("FF5A12"), SS(0.02f, 0.006f, Mathf.Abs(n2 - 0.5f)) * 0.8f);
                break;
            case Theme.Rime:
                // snow in blue and lilac with teal drift-shadows (never flat white), dark wet road
                col = Color.Lerp(Hex("6E8EC2"), Hex("A4C0E8"), SS(0.40f, 0.56f, n1 + (n3 - 0.5f) * 0.2f));
                col = Color.Lerp(col, Hex("4E78A4"), SS(0.56f, 0.74f, n2) * 0.42f);
                col = Color.Lerp(col, Hex("C8B8F0"), SS(0.66f, 0.76f, n3) * 0.35f);
                road = Color.Lerp(Color.Lerp(Hex("342C36"), Hex("52443C"), SS(0.40f, 0.50f, n3)), Hex("5E7090"), SS(0.60f, 0.70f, n2) * 0.55f);
                kerbC = Hex("C4DCF4"); site = Hex("46507A");
                float hgt = GroundH(x, z);
                outside = Color.Lerp(Color.Lerp(Hex("34345A"), Hex("4A4A78"), n3), Color.Lerp(Hex("8AA8D8"), Hex("BCD4F0"), n1), SS(0.42f, 0.58f, n2 + hgt * 0.02f));
                break;
            default:
                // dusk heath: deep green, heather, dry gold grass; the pilgrim road is pale gold stone
                col = Color.Lerp(Hex("24401E"), Hex("3A5E28"), SS(0.40f, 0.56f, n1));
                col = Color.Lerp(col, Hex("6A2E7A"), SS(0.60f, 0.70f, n2) * 0.75f);
                col = Color.Lerp(col, Hex("8A7428"), SS(0.66f, 0.76f, n3 * 0.5f + n1 * 0.5f) * 0.55f);
                road = Color.Lerp(Color.Lerp(Hex("5A4830"), Hex("86703E"), SS(0.40f, 0.50f, n3)), Hex("3E5A2A"), SS(0.62f, 0.72f, n2) * 0.4f);
                kerbC = Hex("C0A060"); site = Hex("6A5434");
                outside = Color.Lerp(Color.Lerp(Hex("1C3418"), Hex("2E4C22"), n1), Hex("5A2A6A"), SS(0.56f, 0.68f, n2) * 0.7f);
                break;
        }
        col = Color.Lerp(col, road, onRoad);
        col = Color.Lerp(col, kerbC, kerb);
        col = Color.Lerp(col, Color.Lerp(site * 0.8f, site * 1.2f, SS(0.42f, 0.5f, n3)), siteK);
        // round 15, read from above: the road and the site are slabs with joints; flecks of blade and stone on the rest
        float paved = Mathf.Max(onRoad, siteK);
        if (paved > 0.3f)
        {
            float k = Slab(x, z, 1.4f, 0.9f, 0.07f, out float tone);
            col = Color.Lerp(col, col * (0.80f + 0.40f * tone), paved); col = Color.Lerp(col, col * 0.42f, (1f - k) * paved);
        }
        col = Color.Lerp(col, outside, outK);
        float f1 = Mathf.PerlinNoise(x * 4.7f + 811f, z * 4.7f + 813f), f2 = Mathf.PerlinNoise(x * 7.9f + 911f, z * 7.9f + 917f);
        col = Color.Lerp(col, col * 1.32f, SS(0.66f, 0.70f, f1) * (1f - paved) * 0.8f);
        col = Color.Lerp(col, col * 0.62f, SS(0.68f, 0.72f, f2) * (1f - paved) * 0.8f);
        col *= 0.92f + n3 * 0.16f; col.a = 1; return col;
    }

    static void Ground()
    {
        const float step = 2f; int nx = Mathf.RoundToInt((X1 - X0) / step), nz = Mathf.RoundToInt((Z1 - Z0) / step);
        var verts = new Vector3[(nx + 1) * (nz + 1)]; var uv = new Vector2[verts.Length]; var tris = new int[nx * nz * 6];
        for (int j = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++)
            {
                float x = X0 + i * step, z = Z0 + j * step;
                verts[j * (nx + 1) + i] = new Vector3(x, GroundH(x, z), z); uv[j * (nx + 1) + i] = new Vector2((float)i / nx, (float)j / nz);
            }
        int q = 0;
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, e = c + 1;
                tris[q++] = a; tris[q++] = c; tris[q++] = b; tris[q++] = b; tris[q++] = c; tris[q++] = e;
            }
        var mesh = new Mesh { vertices = verts, uv = uv, triangles = tris }; mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        SaveMesh(D.key + "_Ground", mesh);
        /* about 14 px a metre (was 7): the camera is high now */ int TH = 4080, TW = Mathf.RoundToInt(TH * (X1 - X0) / (Z1 - Z0)); var tex = new Texture2D(TW, TH, TextureFormat.RGB24, true); var px = new Color[TW * TH];
        for (int v = 0; v < TH; v++)
            for (int u = 0; u < TW; u++)
                px[v * TW + u] = GroundColor(X0 + (u + 0.5f) / TW * (X1 - X0), Z0 + (v + 0.5f) / TH * (Z1 - Z0));
        tex.SetPixels(px); tex.Apply();
        var saved = SaveTexture(D.key + "_Ground", tex, true, false, 4096);
        var go = new GameObject("GroundVisual"); go.transform.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var gm = Lit(D.key + "_Ground", Color.white, 0.1f, null, 0, saved); GroundDetail(gm, new Vector2((X1 - X0) / 6f, (Z1 - Z0) / 6f));
        var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = gm; mr.shadowCastingMode = ShadowCastingMode.Off;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        // the walkable ground: one flat box, Default layer, top face at y = 0
        var col = new GameObject("Ground"); col.transform.SetParent(root, false); col.layer = 0; col.isStatic = true;
        var bc = col.AddComponent<BoxCollider>(); bc.size = new Vector3(400, 2, 520); bc.center = new Vector3(0, -1, 105);
        if (T != Theme.Fen) return;
        // the fen's water: a dark teal plane with a matt surface and no specular highlight (a glossy one turned to pale ice under the moon)
        var bed = GameObject.CreatePrimitive(PrimitiveType.Plane); bed.name = "FenWaterBed"; Object.DestroyImmediate(bed.GetComponent<Collider>());
        bed.transform.SetParent(tFen, false); bed.transform.position = new Vector3(0, WaterY - 0.05f, 105); bed.transform.localScale = new Vector3(60, 1, 70);
        var br = bed.GetComponent<MeshRenderer>(); br.shadowCastingMode = ShadowCastingMode.Off;
        var wm = Lit("Blackfen_Water", Hex("062A2C"), 0.2f, Hex("0E7A68"), 0.22f); wm.SetFloat("_SpecularHighlights", 0f); wm.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); wm.SetFloat("_EnvironmentReflections", 0f); wm.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        br.sharedMaterial = wm;
    }

    // ------------------------------------------------------------------ the landing (start): orange is behind you

    static void Landing()
    {
        if (T == Theme.Fen)
        {
            Put(SWP + "SM_Prop_Canoe_01", tProps, new Vector3(-4.5f, WaterY - 0.1f, -21.5f), 20, 1.5f);
            Put(SWP + "SM_Prop_Canoe_01", tProps, new Vector3(3.8f, WaterY - 0.1f, -22.5f), -15, 1.5f);
            Put(SWP + "SM_Prop_Jetty_01", tProps, new Vector3(0, -0.9f, -13f), 0, 1.3f);
        }
        else
        {
            Put(DFA + "Props/SM_Prop_Barricade_02", tProps, new Vector3(-3.5f, 0, -9.2f), 5, 1.2f); Put(DFA + "Props/SM_Prop_Barricade_03", tProps, new Vector3(3.5f, 0, -9.2f), -6, 1.2f);
            Put(DFO + "Props/SM_Prop_Tent_03", tBack, new Vector3(-14f, GroundH(-14f, -22f), -22f), 30, 1.1f, false);
            Put(DFO + "Props/SM_Prop_Tent_01", tBack, new Vector3(12f, GroundH(12f, -25f), -25f), -20, 1f, false);
        }
        foreach (int s in new[] { -1, 1 })
        {
            Put(DFA + "Props/SM_Prop_Flag_Dark_01", tProps, new Vector3(s * 5.2f, 0, -4f), 0, 1.7f, false); Blocker("Standard", s * 5.2f, -4f, 0.35f, 4f);
            Brazier("Landing_" + (s < 0 ? "W" : "E"), s * 6.2f, 3.5f, Torch, 13f, 24f);
        }
        Put(SWP + "SM_Prop_Crate_01", tProps, new Vector3(-7.2f, 0, -5.5f), 20, 1.3f); Put(SWP + "SM_Prop_Barrel_01", tProps, new Vector3(-6.2f, 0, -6.8f), 0, 1.3f); Blocker("Stores", -6.8f, -6.1f, 1.3f, 2f);
        Put(DFO + "Props/SM_Prop_Tent_02", tProps, new Vector3(7f, 0, -6.5f), 200, 1.1f); Blocker("Tent", 7f, -6.5f, 2.4f, 3f);
    }

    // ------------------------------------------------------------------ the road: paving, lights, things that mark the way

    static void RoadLight(Vector3 p, float yaw, float side)
    {
        switch (T)
        {
            case Theme.Fen:
                var lan = Put(SWP + Pick("SM_Prop_Swamp_Lantern_01", "SM_Prop_Swamp_Lantern_02"), tProps, new Vector3(p.x, 0, p.z), yaw + (side > 0 ? -90 : 90), 1.35f);
                PointLight(tLights, "Light_Lantern", new Vector3(p.x, (lan ? BoundsOf(lan).max.y : 3f) * 0.75f, p.z), Torch, 14f, 34f);
                Blocker("Lantern", p.x, p.z, 0.4f, 3f);
                break;
            case Theme.Cinder: Brazier("Street", p.x, p.z, TorchDeep, 14f, 34f, "SM_Prop_Brazier_03", 1.3f); break;       // street fires in iron bowls
            case Theme.Rime: Brazier("Pass", p.x, p.z, Torch, 15f, 40f); break;                                          // watch-fires: the only warmth in the pass
            default:
                var cd = Put(DFA + "Props/SM_Prop_Candelabra_03", tProps, new Vector3(p.x, 0, p.z), yaw + 90, 1.25f);       // pilgrims' candles, gold
                float top = cd ? BoundsOf(cd).max.y : 3.9f;
                Ember(new Vector3(p.x, top + 0.1f, p.z), Gold, 0.16f); PointLight(tLights, "Light_Candles", new Vector3(p.x, top + 0.3f, p.z), Gold, 14f, 34f);
                Blocker("Candelabra", p.x, p.z, 0.45f, 3f);
                break;
        }
    }

    static void Road()
    {
        for (float s = 4f; s < total - 14f; s += R(2.2f, 3.6f))
        {
            var p = At(s, R(-4.2f, 4.2f), out float yaw);
            Put(DFO + "Environment/" + Pick("SM_Env_Path_Tiles_01", "SM_Env_Path_Tiles_02", "SM_Env_Path_Tiles_03", "SM_Env_Path_Tiles_04", "SM_Env_Path_Tiles_05"), tDress, new Vector3(p.x, -0.1f, p.z), R(0, 360), R(0.8f, 1.1f), false);
        }
        // a light every 17 m, alternate sides, standing on the kerb: follow the lights
        int k = 0;
        for (float s = 12f; s < total - 20f; s += 17f, k++)
        {
            float side = (k % 2 == 0 ? 1 : -1) * (RoadHalf + 0.9f);
            var p = At(s, side, out float yaw);
            if (RoadD(p.x, p.z) < -2f) continue;                      // inside a pocket: the pocket has its own lights
            RoadLight(p, yaw, side);
        }
        // kerb stones along both edges (no colliders: the shelf beyond is walkable)
        for (float s = 6f; s < total - 16f; s += R(3.5f, 6.5f))
            foreach (int sd in new[] { -1, 1 })
            {
                if (rng.NextDouble() < 0.4) continue;
                var p = At(s, sd * (RoadHalf + R(0.1f, 0.7f)), out float yaw);
                if (RoadD(p.x, p.z) < -1.5f) continue;
                string stone = T == Theme.Cinder ? DFO + "Environment/" + Pick("SM_Env_Rubble_Brick_02", "SM_Env_Rubble_Brick_04", "SM_Env_Rubble_Brick_01") : DFA + "Environment/" + Pick("SM_Env_Rocks_Small_01", "SM_Env_Rocks_Small_02", "SM_Env_Rock_03");
                Put(stone, tDress, new Vector3(p.x, -0.08f, p.z), R(0, 360), R(0.7f, 1.1f), false);
            }
        // what is left of others who came this way (flat things only: nothing to snag on)
        for (int i = 0; i < 14; i++)
        {
            var p = At(R(20f, total - 25f), R(-4.5f, 4.5f), out float yaw);
            string thing = T == Theme.Cinder ? Pick(DFA + "Props/SM_Prop_Rubble_Pile_Burnt_01", DFA + "Props/SM_Prop_Rubble_Pile_Burnt_03", DFA + "Props/SM_Prop_Body_Burnt_01", DFO + "Environment/SM_Env_Rubble_Plank_01")
                : Pick(DFA + "Props/SM_Prop_Bone_Pile_02", DFO + "Environment/SM_Env_Bones_03", SWP + "SM_Prop_Bone_Ribcage_01", SWP + "SM_Prop_Bone_Skull_01");
            var go = Put(thing, tDress, new Vector3(p.x, -0.02f, p.z), R(0, 360), 1f, false);
            if (go) { var b = BoundsOf(go); if (b.size.y > 0.35f) go.transform.localScale *= 0.35f / b.size.y; }
        }
        var w = At(40f, -RoadHalf - 2.2f, out float wy);
        Put(DFA + "Props/SM_Prop_Wagon_01_Damaged_01", tProps, new Vector3(w.x, -0.15f, w.z), wy + 70, 1f, true, false, 1f, 8f); Blocker("Wagon", w.x, w.z, 1.9f, 2f);
    }

    // ------------------------------------------------------------------ ambush points beside the road (all marches)

    // round 18 (VFX, lead-approved): the Cinder Host's spawn pools (ambush points and grave markers) are ember, not Wight green.
    // Same values as the hand edit of Battle_Cinderwick on 2026-11-20 (FX/Editor/GMFxCinderPools.cs); other themes unchanged.
    static Color PoolLight => T == Theme.Cinder ? new Color(1f, 0.45f, 0.16f) : Wight;
    static void CinderPool(GameObject pool)
    {
        if (T != Theme.Cinder || !pool) return;
        var ember = AssetDatabase.LoadAssetAtPath<Material>("Assets/Gravemarch/FX/Materials/SpiritPool_Ember.mat");
        if (!ember) { Debug.LogWarning("[MarchBuilder] SpiritPool_Ember.mat missing: Cinder pools stay green"); return; }
        foreach (var r in pool.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) if (mats[i] && mats[i].name == "Soul_Water_05") mats[i] = ember;
            r.sharedMaterials = mats;
        }
    }

    static void Ambushes()
    {
        // every 11 m, alternate sides, 12.5 m from the centre line (on the shelf, inside the rails), facing the road
        int k = 0;
        for (float s = 20f; s < total - 22f; s += 11f, k++)
        {
            float side = (k % 2 == 0 ? -1 : 1) * 12.5f;
            var p = At(s, side, out float yaw);
            if (RoadD(p.x, p.z) < 2f) continue;                       // too close to a pocket's paving
            ambush.Add(new Vector3(p.x, p.z, yaw + (side > 0 ? -90 : 90)));
            var pool = Put(DFO + "Environment/SM_Env_Spirit_Pool_01", tDress, new Vector3(p.x, -0.02f, p.z), R(0, 360), 0.42f, false);
            if (pool) { var sc = pool.transform.localScale; pool.transform.localScale = new Vector3(sc.x, sc.y * 0.35f, sc.z); }
            CinderPool(pool);
            PointLight(tLights, "Light_Wight_Ambush", new Vector3(p.x, 1.1f, p.z), PoolLight, 8.5f, 13f, false);
            string grave = T == Theme.Cinder ? Pick(DFA + "Props/SM_Prop_Body_Pile_Burnt_01", DFA + "Props/SM_Prop_Rubble_Pile_Burnt_02")
                : T == Theme.Fen ? Pick(DFO + "Props/SM_Prop_Coffin_01_Damaged_01", SWP + "SM_Prop_Tombstone_02", SWP + "SM_Prop_Tombstone_04")
                : Pick(DFO + "Props/SM_Prop_Coffin_01_Damaged_01", DFA + "Props/SM_Prop_Tomb_Stone_05", DFA + "Props/SM_Prop_Tomb_Stone_06");
            var g = Put(grave, tDress, new Vector3(p.x + R(-1.6f, 1.6f), -0.05f, p.z + R(-1.6f, 1.6f)), R(0, 360), 1.1f, false, false, 1f, R(-10, 10));
            if (g) { var b = BoundsOf(g); if (b.size.y > 0.6f) g.transform.localScale *= 0.6f / b.size.y; }
        }
    }

    // ================================================================== FEN: Blackfen

    static void Hamlet()
    {
        Vector2 c = Way[3];
        Put(SWE + "SM_Bld_Shack_Ruins_01", tArch, new Vector3(c.x - 10.5f, -0.2f, c.y + 3f), 70, 1.15f); Blocker("ShackRuin", c.x - 10.5f, c.y + 3f, 2.8f, 4f);
        Put(SWE + "SM_Bld_Shack_Swamp_01", tArch, new Vector3(c.x + 10.5f, -0.2f, c.y - 4f), 250, 1.1f); Blocker("Shack", c.x + 10.5f, c.y - 4f, 3.2f, 5f);
        Put(SWE + "SM_Bld_Outhouse_01", tArch, new Vector3(c.x - 8.5f, 0, c.y - 8f), 30, 1.1f); Blocker("Outhouse", c.x - 8.5f, c.y - 8f, 1.2f, 3f);
        Put(SWP + "SM_Prop_Wreckage_01", tProps, new Vector3(c.x + 16f, WaterY - 0.3f, c.y + 6f), 40, 1f);
        Put(SWP + "SM_Prop_Jetty_Broken_01", tProps, new Vector3(c.x - 16.5f, -0.9f, c.y - 2f), 90, 1.2f);
        Put(SWP + "SM_Prop_Wooden_Table_01", tProps, new Vector3(c.x + 6.5f, 0, c.y + 8.5f), 20, 1.2f); Blocker("Table", c.x + 6.5f, c.y + 8.5f, 1.1f, 1.5f);
        PointLight(tLights, "Light_Hamlet_Hearth", new Vector3(c.x - 9.5f, 1.6f, c.y + 2.5f), TorchDeep, 11f, 16f);
        Put(DFA + "Props/SM_Prop_Well_01", tProps, new Vector3(c.x + 1.5f, 0, c.y + 1f), 0, 0.9f); Blocker("Well", c.x + 1.5f, c.y + 1f, 1.7f, 2f);
        PointLight(tLights, "Light_Hamlet_Well", new Vector3(c.x + 1.5f, 1.6f, c.y + 1f), Wight, 10f, 16f, false);
        Put(DFO + "Environment/SM_Env_Spirit_Pool_01", tDress, new Vector3(c.x + 1.5f, 0.55f, c.y + 1f), 0, 0.26f, false);
    }

    static void EffigyRing()
    {
        Vector2 c = Way[6];
        for (int i = 0; i < 7; i++)
        {
            float a = (i * 360f / 7f + 12f) * Mathf.Deg2Rad; float x = c.x + Mathf.Sin(a) * 10.2f, z = c.y + Mathf.Cos(a) * 10.2f;
            if (RoadD(x, z) > -0.8f && Mathf.Abs(Mathf.Sin(a)) < 0.45f) continue;      // keep the road's mouths clear
            Put(SWP + Pick("SM_Prop_Effigy_01", "SM_Prop_Effigy_02"), tProps, new Vector3(x, 0, z), a * Mathf.Rad2Deg + 180, 1.3f); Blocker("Effigy", x, z, 0.5f, 4f);
            if (i % 2 == 0) PointLight(tLights, "Light_Effigy", new Vector3(x, 2.4f, z) + new Vector3(c.x - x, 0, c.y - z).normalized * 1.2f, Hexfire, 8f, 12f);
        }
        Put(DFA + "Props/SM_Prop_Pyre_Stake_01_Burnt_01", tProps, new Vector3(c.x - 3f, 0, c.y + 2f), 20, 1f); Blocker("Stake", c.x - 3f, c.y + 2f, 0.5f, 3f);
        foreach (var (dx, dz) in new[] { (5f, -6f), (-6f, -3f), (2f, 7f) })
            Put(SWP + Pick("SM_Prop_Shrunken_Head_01", "SM_Prop_Shrunken_Head_02", "SM_Prop_DreamCatcher_01"), tDress, new Vector3(c.x + dx, 0, c.y + dz), R(0, 360), 1.4f, false);
    }

    static void Shrine()
    {
        Vector2 c = End;
        var sh = Put(DFO + "Props/SM_Prop_Shrine_01", tArch, new Vector3(c.x, 0, c.y + 9.5f), 180, 1.7f); Blocker("Shrine", c.x, c.y + 9.5f, 4.6f, 8f);
        float top = sh ? BoundsOf(sh).max.y : 15f;
        for (int i = 0; i < 9; i++)
        {
            float a = (-110f + i * 27.5f) * Mathf.Deg2Rad; float x = c.x + Mathf.Sin(a) * 16.5f, z = c.y + 3f + Mathf.Cos(a) * 15f;
            var col = Put(DFA + "Environment/" + Pick("SM_Env_Basalt_01", "SM_Env_Basalt_02", "SM_Env_Basalt_03", "SM_Env_Basalt_04", "SM_Env_Basalt_05"), tArch, new Vector3(x, -0.6f, z), R(0, 360), 1f);
            FitHeight(col, R(10f, 17f) * (1f - 0.25f * Mathf.Abs(i - 4) / 4f)); Blocker("Basalt", x, z, 2.2f, 8f);
            if (i % 2 == 1) PointLight(tLights, "Light_Hex_Basalt", new Vector3(x, 3f, z) + new Vector3(c.x - x, 0, c.y - z).normalized * 3f, Hexfire, 12f, 20f, false);
        }
        Put(DFA + "Props/SM_Prop_Ritual_Circle_01", tDress, new Vector3(c.x, -0.42f, c.y - 1f), 0, 1.5f, false);
        foreach (int s in new[] { -1, 1 })
        {
            Brazier("Shrine_" + (s < 0 ? "W" : "E"), c.x + s * 6.5f, c.y + 5f, Hexfire, 14f, 30f);
            Put(DFA + "Props/SM_Prop_Flag_Witch_01", tProps, new Vector3(c.x + s * 9.5f, 0, c.y - 6f), 180, 1.8f, false); Blocker("WitchBanner", c.x + s * 9.5f, c.y - 6f, 0.35f, 4f);
            Put(DFO + "Props/SM_Prop_Statue_02", tProps, new Vector3(c.x + s * 12.5f, 0, c.y + 1f), s > 0 ? -90 : 90, 1.2f); Blocker("Statue", c.x + s * 12.5f, c.y + 1f, 1.6f, 6f);
        }
        PointLight(tLights, "Light_Hex_ShrineHeart", new Vector3(c.x, 5f, c.y + 6.5f), Hexfire, 22f, 60f, false);
        PointLight(tLights, "Light_Hex_Circle", new Vector3(c.x, 1.4f, c.y - 1f), Hexfire, 12f, 22f);
        PointLight(tLights, "Light_Blood_Crystal", new Vector3(c.x, top * 0.55f, c.y + 8.2f), Blood, 9f, 16f, false);
        WorldKit.Wightlight(tSky, new Vector3(c.x, top - 1.5f, c.y + 9.5f), 28f, 120f, Hexfire, "Hex");   // the hexlight over the shrine
    }

    static void Fen()
    {
        int placed = 0, tries = 0;
        while (placed < 150 && tries++ < 6000)
        {
            float x = R(X0 + 20f, X1 - 20f), z = R(Z0 + 6f, Z1 - 16f); float rd = RoadD(x, z);
            if (rd < 4.5f || rd > Shelf + 6f) continue;
            if (ambush.Any(a => Vector2.Distance(new Vector2(a.x, a.y), new Vector2(x, z)) < 3.2f)) continue;
            Put(SWE + Pick("SM_Env_Reeds_01", "SM_Env_Reeds_02", "SM_Env_Toetoe_02", "SM_Env_SwampGrass_Tall_01", "SM_Env_SwampGrass_Medium_01", "SM_Env_SwampGrass_Small_01", "SM_Env_Grass_Swamp_01"), tFen, new Vector3(x, rd > Shelf ? WaterY - 0.2f : -0.05f, z), R(0, 360), R(0.8f, 1.2f), false);
            placed++;
        }
        placed = 0; tries = 0; var spots = new List<Vector2>();
        while (placed < 170 && tries++ < 12000)
        {
            float x = R(X0 + 4f, X1 - 4f), z = R(Z0 + 2f, Z1 - 4f); float rd = RoadD(x, z); var p = new Vector2(x, z);
            if (rd < Shelf + 3.5f || rd > 46f || spots.Any(s => Vector2.Distance(s, p) < 4.2f)) continue;
            bool great = placed % 12 == 0 && rd < Shelf + 12f;
            string name = great ? "SM_Env_Tree_Swamp_03" : Pick("SM_Env_Tree_Mangrove_01", "SM_Env_Tree_Mangrove_02", "SM_Env_Tree_Mangrove_03", "SM_Env_Tree_Swamp_04", "SM_Env_Tree_Swamp_04", "SM_Env_Tree_Dead_01", "SM_Env_Tree_Dead_02");
            var go = Put(SWE + name, tFen, new Vector3(x, WaterY - 0.7f, z), R(0, 360), 1f, rd < 30f);
            FitHeight(go, great ? R(14f, 18f) : R(8f, 14f));
            spots.Add(p); placed++;
        }
        for (int i = 0; i < 46; i++)
        {
            float x = R(X0 + 20f, X1 - 20f), z = R(Z0 + 6f, Z1 - 10f); float rd = RoadD(x, z);
            if (rd < Shelf + 3.5f || rd > 34f) continue;
            Put(SWE + Pick("SM_Env_LillyPads_02", "SM_Env_LillyPads_03", "SM_Env_LillyPads_04", "SM_Env_Swamp_Scum_03", "SM_Env_Swamp_Scum_04"), tFen, new Vector3(x, WaterY + 0.015f, z), R(0, 360), R(0.9f, 1.6f), false);
        }
        for (int i = 0; i < 9; i++)
        {
            float x = R(X0 + 25f, X1 - 25f), z = R(Z0 + 10f, Z1 - 20f); float rd = RoadD(x, z);
            if (rd < Shelf + 3f || rd > 30f) continue;
            Put(SWE + Pick("SM_Prop_Swamp_Log_01", "SM_Prop_Swamp_Log_03", "SM_Prop_Swamp_Log_05"), tFen, new Vector3(x, WaterY - 0.3f, z), R(0, 360), 1f, false);
        }
        for (float z = Z0; z <= Z1 + 20f; z += R(7f, 10f))
            foreach (int s in new[] { -1, 1 })
            {
                var card = Put(SWE + Pick("SM_Env_Background_Tree_01", "SM_Env_Background_Tree_02"), tBack, new Vector3(s * R(86f, 96f), WaterY - 1f, z), 90 + R(-20f, 20f), 1f, false);
                FitHeight(card, R(24f, 34f));
            }
        for (float x = -84f; x <= 84f; x += R(7f, 10f))
        {
            var card = Put(SWE + Pick("SM_Env_Background_Tree_01", "SM_Env_Background_Tree_02"), tBack, new Vector3(x, WaterY - 1f, Z1 + R(14f, 26f)), R(-20f, 20f), 1f, false);
            FitHeight(card, R(26f, 36f));
        }
        for (float s = 10f; s < total; s += 34f)
            foreach (int sd in new[] { -1, 1 })
            {
                var p = At(s, sd * 34f, out float yaw);
                PointLight(tLights, "Light_Marsh_Glow", new Vector3(p.x, 3.5f, p.z), Hex("36E0C0"), 24f, 26f, false);
            }
        for (float s = 18f; s < total; s += 30f)
        {
            var p = At(s, (rng.NextDouble() < 0.5 ? -1 : 1) * 10f, out float yaw);
            Put(SWF + Pick("FX_Fireflies_01", "FX_Fireflies_02"), tFx, new Vector3(p.x, 1.4f, p.z), 0, 1f, false, true);
        }
        for (float s = 30f; s < total; s += 60f)
        {
            var p = At(s, (rng.NextDouble() < 0.5 ? -1 : 1) * 42f, out float yaw);
            TintParticles(Put(SWF + "FX_Fog_01", tFx, new Vector3(p.x, WaterY + 0.3f, p.z), 0, 1f, false, true), Hex("2C8A7A"), 0.6f);
        }
    }

    // ================================================================== CINDER: Cinderwick

    /// What is left of a house: a front of three wall modules with a door, two side walls, part of an upper floor,
    /// fallen beams; if it still burns, a fire and its light inside. Stands outside the rails: no collider.
    static void Shell(Vector3 at, float yaw, bool burning)
    {
        const float s = 1.6f, m = 2.5f * s; var rot = Quaternion.Euler(0, yaw, 0);
        Vector3 W(float lx, float ly, float lz) => at + rot * new Vector3(lx, ly, lz);
        string[] front = { "SM_Bld_Wall_Ruin_01", "SM_Bld_Wall_Ruin_02", "SM_Bld_Window_Village_01", "SM_Bld_Wall_Window_03", "SM_Bld_Wall_Ruin_07" };
        for (int i = -1; i <= 1; i++)
        {
            Put(DFA + "Building/" + (i == 0 ? "SM_Bld_Wall_Door_Ruin_02" : Pick(front)), tFen, W(i * m, GroundH(at.x, at.z) - 0.3f, 0), yaw, s);
            if (rng.NextDouble() < 0.55) Put(DFA + "Building/" + Pick("SM_Bld_Wall_Ruin_04", "SM_Bld_Wall_Ruin_05", "SM_Bld_Wall_Ruin_06", "SM_Bld_Wall_Ruin_03"), tFen, W(i * m, GroundH(at.x, at.z) - 0.3f + 3f * s, 0), yaw, s);
        }
        foreach (int sd in new[] { -1, 1 })
            for (int j = 0; j < 2; j++)
                if (rng.NextDouble() < 0.8) Put(DFA + "Building/" + Pick("SM_Bld_Wall_Ruin_01", "SM_Bld_Wall_Ruin_04", "SM_Bld_Wall_Ruin_05"), tFen, W(sd * 1.5f * m, GroundH(at.x, at.z) - 0.3f, (j + 0.5f) * m), yaw + 90, s);
        Put(DFA + "Building/SM_Bld_Beam_Broken_01", tFen, W(R(-2f, 2f), 2.4f, m * 0.8f), yaw + R(-30, 30), 1.5f, true, false, 1f, R(15f, 35f));
        Put(DFA + "Props/" + Pick("SM_Prop_Rubble_Pile_Burnt_01", "SM_Prop_Rubble_Pile_Burnt_02"), tFen, W(R(-2f, 2f), GroundH(at.x, at.z), m), R(0, 360), 2.2f, false);
        if (!burning) return;
        var f = W(0, GroundH(at.x, at.z) + 0.4f, m * 0.9f);
        var fx = Put(DFO + "FX/" + Pick("FX_Fire_Large_01", "FX_Fire_Huge_01"), tFx, f, 0, 1.3f, false, true); if (fx) fx.name = "Flame_House";
        PointLight(tLights, "Light_House_Fire", f + Vector3.up * 2.5f - rot * Vector3.forward * 2f, rng.NextDouble() < 0.5 ? Torch : TorchDeep, 20f, 46f);
    }

    static void Town()
    {
        // house shells line the street just outside the rails, their doors to the road; two in three still burn
        int k = 0;
        for (float s = 16f; s < total - 26f; s += 15.5f, k++)
            foreach (int sd in new[] { -1, 1 })
            {
                if ((k + (sd > 0 ? 1 : 0)) % 4 == 3) continue;                     // gaps: a town, not a wall
                var p = At(s + (sd > 0 ? 6f : 0f), sd * (Lat + 3.5f), out float yaw);
                if (RoadD(p.x, p.z) < 13.5f) continue;
                Shell(p, yaw + (sd > 0 ? -90 : 90) + 180, (k + sd) % 3 != 0);
            }
        // further out: burnt trees, pyre stakes, rubble, and fires glowing behind the houses
        int placed = 0, tries = 0; var spots = new List<Vector2>();
        while (placed < 70 && tries++ < 6000)
        {
            float x = R(X0 + 6f, X1 - 6f), z = R(Z0 + 4f, Z1 - 6f); float rd = RoadD(x, z); var p = new Vector2(x, z);
            if (rd < 27f || rd > 62f || spots.Any(q => Vector2.Distance(q, p) < 6f)) continue;
            string thing = Pick(DFA + "Environment/SM_Env_Tree_Dead_02", DFA + "Environment/SM_Env_Tree_Dead_04", DFO + "Environment/SM_Env_Tree_Dead_02", DFA + "Props/SM_Prop_Pyre_Stake_01", DFA + "Building/SM_Bld_Ruin_02", DFO + "Environment/SM_Env_Ruin_03", DFA + "Building/SM_Bld_Ruin_01");
            Put(thing, tFen, new Vector3(x, GroundH(x, z) - 0.3f, z), R(0, 360), R(1.0f, 1.5f), rd < 40f);
            if (placed % 6 == 0) PointLight(tLights, "Light_Far_Fire", new Vector3(x, GroundH(x, z) + 3f, z), TorchDeep, 24f, 40f);
            spots.Add(p); placed++;
        }
        // ash and embers in the air along the street, smoke standing over the town (beyond the rails)
        for (float s = 20f; s < total; s += 44f)
        {
            var p = At(s, 0, out float yaw);
            Put(DFA + "FX/FX_Fire_Embers_Large_01", tFx, new Vector3(p.x, 0.5f, p.z), 0, 1f, false, true);
            Put(DFA + "FX/FX_Ash_01", tFx, new Vector3(p.x, 6f, p.z), 0, 1f, false, true);
            var q = At(s + 20f, (rng.NextDouble() < 0.5 ? -1 : 1) * 30f, out float y2);
            TintParticles(Put(DFA + "FX/FX_Smoke_Large_01", tFx, new Vector3(q.x, 4f, q.z), 0, 1.5f, false, true), Hex("5A2A30"), 0.7f);
        }
    }

    static void CinderPockets()
    {
        // the market square: a well, the town gallows, a toppled stall
        Vector2 c = Way[3];
        Put(DFA + "Props/SM_Prop_Well_01", tProps, new Vector3(c.x - 8.5f, 0, c.y + 4f), 20, 0.9f); Blocker("Well", c.x - 8.5f, c.y + 4f, 1.7f, 2f);
        Put(DFA + "Props/SM_Prop_Gallows_01", tProps, new Vector3(c.x + 9.5f, 0, c.y - 2f), 90, 1f); Blocker("Gallows_A", c.x + 9.5f, c.y + 0.6f, 0.7f); Blocker("Gallows_B", c.x + 9.5f, c.y - 4.6f, 0.7f);
        Put(DFA + "Props/SM_Prop_Notice_Board_01", tProps, new Vector3(c.x - 7f, 0, c.y - 8.5f), 40, 1.1f); Blocker("Board", c.x - 7f, c.y - 8.5f, 1.2f, 3f);
        Brazier("Market", c.x + 7.5f, c.y + 8.5f, TorchDeep, 15f, 34f, "SM_Prop_Brazier_03", 1.3f);
        // the pyre yard: the Court burnt the town's people here
        c = Way[6];
        Put(DFA + "Props/SM_Prop_Pyre_01_Burnt_01", tProps, new Vector3(c.x - 8f, 0, c.y + 3.5f), 0, 0.9f); Blocker("Pyre", c.x - 8f, c.y + 3.5f, 2.9f, 3f);
        Put(DFA + "Props/SM_Prop_Pyre_Stake_01", tProps, new Vector3(c.x + 8.5f, 0, c.y + 5f), 200, 1.1f); Blocker("Stake", c.x + 8.5f, c.y + 5f, 0.9f, 4f);
        Put(DFA + "Props/SM_Prop_Pyre_Stake_01_Burnt_01", tProps, new Vector3(c.x + 9.5f, 0, c.y - 4f), 150, 1.1f); Blocker("Stake", c.x + 9.5f, c.y - 4f, 0.9f, 4f);
        var fx = Put(DFO + "FX/FX_Fire_Large_01", tFx, new Vector3(c.x - 8f, 0.9f, c.y + 3.5f), 0, 1.2f, false, true); if (fx) fx.name = "Flame_Pyre";
        PointLight(tLights, "Light_Pyre", new Vector3(c.x - 6.5f, 2.6f, c.y + 3f), Torch, 16f, 40f);
    }

    static void Forge()
    {
        // the Great Forge: a furnace mouth between two chimney stacks, still lit
        Vector2 c = End;
        var fur = Put(DFO + "Props/SM_Prop_Fireplace_01", tArch, new Vector3(c.x, 0, c.y + 11f), 180, 2.3f); Blocker("Furnace", c.x, c.y + 11.5f, 6.2f, 8f);
        float top = fur ? BoundsOf(fur).max.y : 10f;
        var fx = Put(DFO + "FX/FX_Fire_Huge_01", tFx, new Vector3(c.x, 1.2f, c.y + 9.5f), 0, 1.5f, false, true); if (fx) fx.name = "Flame_Furnace";
        PointLight(tLights, "Light_Furnace", new Vector3(c.x, 3.5f, c.y + 6f), Torch, 26f, 90f);
        foreach (int s in new[] { -1, 1 })
        {
            Tower(c.x + s * 11.5f, c.y + 13.5f, 4, 1.05f, false, tArch); Blocker("Stack", c.x + s * 11.5f, c.y + 13.5f, 3.9f, 8f);
            var sf = Put(DFO + "FX/FX_Fire_Large_01", tFx, new Vector3(c.x + s * 11.5f, 4 * 6f * 1.05f + 0.3f, c.y + 13.5f), 0, 1.6f, false, true); if (sf) sf.name = "Flame_Stack";
            PointLight(tLights, "Light_Stack", new Vector3(c.x + s * 11.5f, 4 * 6f * 1.05f + 3f, c.y + 13.5f), TorchDeep, 30f, 70f);
            Put(DFO + "Props/SM_Prop_Cauldron_02", tProps, new Vector3(c.x + s * 12.5f, 0, c.y + 1f), s * 30, 1.3f); Blocker("Cauldron", c.x + s * 12.5f, c.y + 1f, 2.0f, 3f);
            Put(DFA + "Props/SM_Prop_Rack_Weapon_01", tProps, new Vector3(c.x + s * 9f, 0, c.y - 8.5f), s * 40, 1.6f); Blocker("Rack", c.x + s * 9f, c.y - 8.5f, 1.2f, 2f);
            Put(DFO + "Props/SM_Prop_Chain_Pile_01", tDress, new Vector3(c.x + s * 5f, 0, c.y + 4f), R(0, 360), 1.6f, false);
        }
        Put(DFO + "Props/SM_Prop_Banner_05", tProps, new Vector3(c.x - 5.2f, top * 0.42f, c.y + 7.6f), 180, 1.5f, false);
        Put(DFO + "Props/SM_Prop_Banner_05", tProps, new Vector3(c.x + 5.2f, top * 0.42f, c.y + 7.6f), 180, 1.5f, false);
        WorldKit.Wightlight(tSky, new Vector3(c.x, top - 1f, c.y + 12f), 28f, 120f, TorchDeep, "Ember");                    // the forge-glow standing over the town
        notes.Add($"furnace top {top:0.0} m");
    }

    // ================================================================== RIME: Rimewatch

    static void Pass()
    {
        // crags stand out of the snow on both walls of the pass; the nearest ring the rails, so the edge is rock, not air
        int placed = 0, tries = 0; var spots = new List<Vector2>();
        while (placed < 95 && tries++ < 9000)
        {
            float x = R(X0 + 4f, X1 - 4f), z = R(Z0 + 2f, Z1 - 4f); float rd = RoadD(x, z); var p = new Vector2(x, z);
            if (rd < 14.5f || rd > 56f || spots.Any(q => Vector2.Distance(q, p) < (rd < 24f ? 6.5f : 9f))) continue;
            var go = Put(DFA + "Environment/" + Pick("SM_Env_Rock_Cliff_01", "SM_Env_Rock_Cliff_04", "SM_Env_Rock_Cliff_05", "SM_Env_Rock_Cliff_06", "SM_Env_Rock_Cliff_03", "SM_Env_Basalt_02", "SM_Env_Basalt_04"), tFen, new Vector3(x, GroundH(x, z) - 1.2f, z), R(0, 360), 1f, rd < 34f);
            FitHeight(go, rd < 24f ? R(4.5f, 8f) : R(7f, 15f));
            spots.Add(p); placed++;
        }
        // frost-killed trees and thorn on the lower slopes
        placed = 0; tries = 0;
        while (placed < 34 && tries++ < 4000)
        {
            float x = R(X0 + 10f, X1 - 10f), z = R(Z0 + 4f, Z1 - 8f); float rd = RoadD(x, z);
            if (rd < 13.5f || rd > 38f || spots.Any(q => Vector2.Distance(q, new Vector2(x, z)) < 3.5f)) continue;
            Put(Pick(DFA + "Environment/SM_Env_Tree_Dead_02", DFA + "Environment/SM_Env_Tree_Dead_04", DFA + "Environment/SM_Env_Tree_Dead_01", DFO + "Environment/SM_Env_Bush_Dead_02"), tFen, new Vector3(x, GroundH(x, z) - 0.4f, z), R(0, 360), R(0.9f, 1.4f), false);
            placed++;
        }
        // small rocks and dead brush on the shelf (no colliders)
        for (int i = 0; i < 70; i++)
        {
            float x = R(X0 + 20f, X1 - 20f), z = R(Z0 + 6f, Z1 - 16f); float rd = RoadD(x, z);
            if (rd < 4.5f || rd > Shelf + 2f || ambush.Any(a => Vector2.Distance(new Vector2(a.x, a.y), new Vector2(x, z)) < 3.2f)) continue;
            var go = Put(Pick(DFA + "Environment/SM_Env_Rocks_Small_01", DFA + "Environment/SM_Env_Rocks_Small_02", DFO + "Environment/SM_Env_Bush_Dead_01", DFO + "Environment/SM_Env_Bush_Dead_03"), tFen, new Vector3(x, -0.05f, z), R(0, 360), R(0.8f, 1.2f), false);
            if (go) { var b = BoundsOf(go); if (b.size.y > 0.7f) go.transform.localScale *= 0.7f / b.size.y; }
        }
        // cold light in the drifts so the snow is blue and teal, never flat; snow in the air
        for (float s = 10f; s < total; s += 30f)
            foreach (int sd in new[] { -1, 1 })
            {
                var p = At(s, sd * 30f, out float yaw);
                PointLight(tLights, "Light_Ice_Glow", new Vector3(p.x, GroundH(p.x, p.z) + 4f, p.z), sd > 0 ? Hex("36C8E0") : Hex("7A6CFF"), 26f, 30f, false);
            }
        for (float s = 15f; s < total; s += 50f) { var p = At(s, 0, out float yaw); Put(DFA + "FX/FX_Snow_01", tFx, new Vector3(p.x, 14f, p.z), 0, 1f, false, true); }
    }

    static void RimePockets()
    {
        // a frozen camp: the last patrol that tried the pass
        Vector2 c = Way[3];
        Put(DFO + "Props/SM_Prop_Tent_02", tProps, new Vector3(c.x + 9.5f, 0, c.y + 3f), 250, 1.2f); Blocker("Tent", c.x + 9.5f, c.y + 3f, 2.5f, 3f);
        Put(DFO + "Props/SM_Prop_Tent_02", tProps, new Vector3(c.x - 9.5f, 0, c.y - 4f), 70, 1.2f); Blocker("Tent", c.x - 9.5f, c.y - 4f, 2.5f, 3f);
        Put(DFA + "Props/SM_Prop_Campfire_Setup_01", tProps, new Vector3(c.x - 6f, 0, c.y + 7.5f), 0, 1.2f); Blocker("Campfire", c.x - 6f, c.y + 7.5f, 1.0f, 2f);
        PointLight(tLights, "Light_Camp_Embers", new Vector3(c.x - 6f, 1.2f, c.y + 7.5f), TorchDeep, 10f, 16f);
        Put(DFO + "Props/SM_Prop_Barricade_02", tProps, new Vector3(c.x + 7f, 0, c.y - 9f), 30, 1.3f); Blocker("Barricade", c.x + 7f, c.y - 9f, 1.6f, 2f);
        // the ballista ledge: the tower's outwork
        c = Way[6];
        foreach (int s in new[] { -1, 1 })
        {
            Put(DFO + "Props/SM_Prop_Ballista_01", tProps, new Vector3(c.x + s * 9f, 0, c.y + 2f), 180 + s * 25, 1.2f); Blocker("Ballista", c.x + s * 9f, c.y + 2f, 2.2f, 3f);
            Put(DFO + "Props/SM_Prop_Banner_04", tProps, new Vector3(c.x + s * 9.5f, 0, c.y - 6.5f), 180, 1.4f, false); Blocker("Banner", c.x + s * 9.5f, c.y - 6.5f, 0.4f, 4f);
        }
        Brazier("Ledge", c.x - 3f, c.y + 9.5f, Wight, 13f, 24f, "SM_Prop_Brazier_03", 1.3f);
    }

    static void Armoury()
    {
        // the watch-tower armoury: a tall tower with a door, curtain walls into the rock, racks and engines before it
        Vector2 c = End; const float s = 1.5f;
        Tower(c.x, c.y + 12.5f, 4, s, true, tArch, true); Blocker("Tower", c.x, c.y + 12.5f, 5.6f, 8f);
        foreach (int sd in new[] { -1, 1 })
        {
            for (int i = 0; i < 2; i++)
            {
                float x = c.x + sd * (3.75f + (i + 0.5f) * 7.5f);
                Put(DFO + "Buildings/" + Pick("SM_Bld_Wall_L_01", "SM_Bld_Wall_L_03"), tArch, new Vector3(x, 0, c.y + 13.5f), 0, s);
                Put(DFO + "Buildings/SM_Bld_Battlements_01", tArch, new Vector3(x, 6f * s - 0.6f * s, c.y + 13.5f), 0, s);
            }
            Put(DFO + "Props/SM_Prop_Banner_02", tProps, new Vector3(c.x + sd * 2.2f, 9f, c.y + 8.6f), 180, 1.7f, false);
            Brazier("Tower_" + (sd < 0 ? "W" : "E"), c.x + sd * 6f, c.y + 6.5f, Wight, 15f, 34f, "SM_Prop_Brazier_02", 1.0f);
            Put(DFA + "Props/SM_Prop_Rack_Weapon_01", tProps, new Vector3(c.x + sd * 11f, 0, c.y + 9.5f), sd * 20, 1.7f); Blocker("Rack", c.x + sd * 11f, c.y + 9.5f, 1.3f, 2f);
            Put(DFO + "Props/SM_Prop_Ballista_01", tProps, new Vector3(c.x + sd * 12.5f, 0, c.y - 2f), 180 + sd * 20, 1.2f); Blocker("Ballista", c.x + sd * 12.5f, c.y - 2f, 2.2f, 3f);
        }
        WallBox("Curtain", new Vector3(c.x - 19f, 0, c.y + 13.5f), new Vector3(c.x + 19f, 0, c.y + 13.5f), 1.6f, 8f);
        float top = 4 * 6f * s;
        Ember(new Vector3(c.x, top + 1.2f, c.y + 12.5f), Frost, 0.9f, 5f);
        PointLight(tLights, "Light_Frost_Crown", new Vector3(c.x, top + 2f, c.y + 9f), Frost, 34f, 80f, false);
        PointLight(tLights, "Light_Frost_Door", new Vector3(c.x, 3.5f, c.y + 6.5f), Frost, 16f, 30f, false);
        WorldKit.Wightlight(tSky, new Vector3(c.x, top + 6f, c.y + 12.5f), 26f, 110f, Frost, "Frost");                       // the frost-light over the tower
    }

    // ================================================================== VESPER: Vesper Abbey

    static void Heath()
    {
        // a cemetery fence runs along both rails: the reason you cannot leave the road
        const float w = 2.53f;
        for (float s = 2f; s < total - 6f; s += w)
            foreach (int sd in new[] { -1, 1 })
            {
                var p = At(s, sd * (Lat - 0.3f), out float yaw);
                if (RoadD(p.x, p.z) < 11f) continue;
                Put(DFA + "Building/" + Pick("SM_Bld_Fence_Cemetary_01", "SM_Bld_Fence_Cemetary_02"), tFen, new Vector3(p.x, 0, p.z), yaw + 90, 1f, false, false, 1f, R(-2f, 2f));
                if (Mathf.RoundToInt(s / w) % 5 == 0) Put(DFA + "Building/SM_Bld_Fence_Pillar_Cemetary_01", tFen, new Vector3(p.x, 0, p.z), yaw + 90, 1.05f);
            }
        // beyond the fence: the pilgrims' dead in rows, mourning statues, bare trees
        int placed = 0, tries = 0; var spots = new List<Vector2>();
        while (placed < 150 && tries++ < 9000)
        {
            float x = R(X0 + 6f, X1 - 6f), z = R(Z0 + 4f, Z1 - 6f); float rd = RoadD(x, z); var p = new Vector2(x, z);
            if (rd < 14f || rd > 44f || spots.Any(q => Vector2.Distance(q, p) < 2.6f)) continue;
            string st = Pick("SM_Prop_Tomb_Stone_01", "SM_Prop_Tomb_Stone_02", "SM_Prop_Tomb_Stone_03", "SM_Prop_Tomb_Stone_04", "SM_Prop_Tomb_Stone_Basic_01", "SM_Prop_Tomb_Stone_Basic_02");
            Put(DFA + "Props/" + st, tFen, new Vector3(x, GroundH(x, z) - 0.06f, z), R(-25, 25), R(1.1f, 1.5f), rd < 28f, false, 1f, R(-8f, 8f));
            spots.Add(p); placed++;
        }
        placed = 0; tries = 0;
        while (placed < 40 && tries++ < 5000)
        {
            float x = R(X0 + 6f, X1 - 6f), z = R(Z0 + 4f, Z1 - 6f); float rd = RoadD(x, z); var p = new Vector2(x, z);
            if (rd < 15f || rd > 60f || spots.Any(q => Vector2.Distance(q, p) < 5f)) continue;
            bool tree = placed % 3 != 0;
            var go = Put(tree ? Pick(DFA + "Environment/SM_Env_Tree_Dead_02", DFA + "Environment/SM_Env_Tree_Dead_04", DFO + "Environment/SM_Env_Tree_Dead_01", DFA + "Environment/SM_Env_Tree_Dead_03") : Pick(DFA + "Props/SM_Prop_Statue_01", DFA + "Props/SM_Prop_Statue_02", DFA + "Props/SM_Prop_Tomb_01", DFA + "Props/SM_Prop_Tomb_02"),
                tFen, new Vector3(x, GroundH(x, z) - 0.2f, z), R(0, 360), tree ? R(0.9f, 1.3f) : R(1.4f, 1.9f));
            if (!tree && placed % 6 == 0) PointLight(tLights, "Light_Grave_Candle", new Vector3(x, GroundH(x, z) + 1.6f, z), Gold, 9f, 10f);
            spots.Add(p); placed++;
        }
        // heather and fern on the shelf (no colliders)
        for (int i = 0; i < 110; i++)
        {
            float x = R(X0 + 20f, X1 - 20f), z = R(Z0 + 6f, Z1 - 16f); float rd = RoadD(x, z);
            if (rd < 4.5f || rd > Shelf + 1.5f || ambush.Any(a => Vector2.Distance(new Vector2(a.x, a.y), new Vector2(x, z)) < 3.2f)) continue;
            Put(DFA + "Environment/" + Pick("SM_Env_Plant_Grass_01", "SM_Env_Plant_Grass_02", "SM_Env_Plant_Fern_01", "SM_Env_Plant_Fern_02", "SM_Env_Plant_Grass_Patch_01"), tFen, new Vector3(x, -0.05f, z), R(0, 360), R(0.7f, 1.1f), false);
        }
        // the last light of the day lies violet in the hollows
        for (float s = 10f; s < total; s += 32f)
            foreach (int sd in new[] { -1, 1 })
            {
                var p = At(s, sd * 32f, out float yaw);
                PointLight(tLights, "Light_Dusk_Glow", new Vector3(p.x, GroundH(p.x, p.z) + 4f, p.z), sd > 0 ? Hexfire : Hex("FF9A4A"), 26f, 24f, false);
            }
        foreach (var (hx, hz, hs) in new[] { (-70f, 60f, 3f), (72f, 120f, 3.4f), (-74f, 190f, 3.2f), (70f, 235f, 3f) })
            Put(DFA + "Environment/" + Pick("SM_Env_BackgroundHill_01", "SM_Env_BackgroundHill_02"), tBack, new Vector3(hx, 1f, hz), R(0, 360), hs, false);
    }

    static void VesperPockets()
    {
        // the first station: a wayside shrine with its mourners
        Vector2 c = Way[3];
        Put(DFO + "Props/SM_Prop_Shrine_01", tArch, new Vector3(c.x - 9.5f, 0, c.y + 2f), 100, 0.75f); Blocker("Wayshrine", c.x - 9.5f, c.y + 2f, 2.6f, 5f);
        PointLight(tLights, "Light_Wayshrine", new Vector3(c.x - 7f, 2.6f, c.y + 2f), Gold, 13f, 26f);
        Put(DFA + "Props/SM_Prop_Statue_People_01", tProps, new Vector3(c.x + 9f, 0, c.y + 5.5f), 240, 1.4f); Blocker("Mourner", c.x + 9f, c.y + 5.5f, 0.7f, 3f);
        Put(DFA + "Props/SM_Prop_Statue_People_02", tProps, new Vector3(c.x + 10f, 0, c.y - 3.5f), 290, 1.4f); Blocker("Mourner", c.x + 10f, c.y - 3.5f, 0.7f, 3f);
        Put(DFA + "Props/SM_Prop_Candle_Rack_01", tProps, new Vector3(c.x - 6f, 0, c.y - 8.5f), 30, 1.3f); Blocker("Candles", c.x - 6f, c.y - 8.5f, 1.3f, 2f);
        PointLight(tLights, "Light_Candle_Rack", new Vector3(c.x - 6f, 1.8f, c.y - 8.5f), Gold, 9f, 14f);
        // the second station: the court of saints, four tall statues at the rim
        c = Way[6];
        foreach (var (dx, dz) in new[] { (-8.5f, 6f), (8.5f, 6f), (-9.5f, -5f), (9.5f, -5f) })
        {
            Put(DFO + "Props/SM_Prop_Statue_02", tProps, new Vector3(c.x + dx, 0, c.y + dz), YawTo(c.x + dx, c.y + dz, c.x, c.y), 1.25f); Blocker("Saint", c.x + dx, c.y + dz, 1.7f, 6f);
            PointLight(tLights, "Light_Saint", new Vector3(c.x + dx * 0.8f, 2.2f, c.y + dz * 0.8f), dx * dz > 0 ? Gold : Hexfire, 9f, 12f);
        }
    }

    static void Abbey()
    {
        // the abbey's west front: a great door between tall windows and two towers; gold within, violet in the glass
        Vector2 c = End; float fz = c.y + 12.5f;
        var door = Put(DFA + "Building/SM_Bld_Wall_Door_Large_02", tArch, new Vector3(c.x, 0, fz), 180, 1.05f);
        float dh = door ? BoundsOf(door).extents.x : 4.1f, top = door ? BoundsOf(door).max.y : 14.7f;
        foreach (int sd in new[] { -1, 1 })
        {
            for (int i = 0; i < 2; i++)
            {
                float x = c.x + sd * (dh + 2.5f + i * 5f);
                Put(DFA + "Building/SM_Bld_Wall_Window_Tall_03", tArch, new Vector3(x, 0, fz), 180, 2f);
                PointLight(tLights, "Light_Abbey_Glass", new Vector3(x, 6f, fz + 2.2f), Hexfire, 12f, 34f, false);
                PointLight(tLights, "Light_Abbey_Spill", new Vector3(x, 3f, fz - 3f), Hexfire, 8f, 8f, false);
            }
            Tower(c.x + sd * (dh + 15.5f), fz + 1.5f, 4, 1.2f, true, tArch);
            Put(DFO + "Props/SM_Prop_Statue_02", tProps, new Vector3(c.x + sd * 8.5f, 0, c.y + 5f), 180, 1.2f); Blocker("Statue", c.x + sd * 8.5f, c.y + 5f, 1.6f, 6f);
            var cd = Put(DFA + "Props/SM_Prop_Candelabra_03", tProps, new Vector3(c.x + sd * 4.6f, 0, c.y + 9f), 0, 1.3f); Blocker("Candelabra", c.x + sd * 4.6f, c.y + 9f, 0.45f, 3f);
            Ember(new Vector3(c.x + sd * 4.6f, (cd ? BoundsOf(cd).max.y : 4f) + 0.1f, c.y + 9f), Gold, 0.18f);
            Put(DFA + "Props/SM_Prop_Flag_Light_01", tProps, new Vector3(c.x + sd * 12.5f, 0, c.y - 5f), 180, 1.8f, false); Blocker("Banner", c.x + sd * 12.5f, c.y - 5f, 0.35f, 4f);
        }
        WallBox("Abbey_Front", new Vector3(c.x - 24f, 0, fz + 0.8f), new Vector3(c.x + 24f, 0, fz + 0.8f), 3f, 8f);
        PointLight(tLights, "Light_Abbey_Door", new Vector3(c.x, 4.5f, fz - 3.5f), Gold, 24f, 80f, false);
        PointLight(tLights, "Light_Abbey_Step", new Vector3(c.x, 1.5f, c.y + 2f), Gold, 12f, 20f);
        WorldKit.Wightlight(tSky, new Vector3(c.x, top + 1f, fz + 3f), 28f, 120f, Gold, "Gold");                              // the vesper-light over the abbey
        notes.Add($"abbey door top {top:0.0} m, half width {dh:0.0} m");
    }

    // ------------------------------------------------------------------ far peaks, collision boundary, markers

    static void FarPeaks()
    {
        foreach (float a in new[] { -60f, -20f, 20f, 60f, 110f, 180f, 250f })
        {
            float rad = a * Mathf.Deg2Rad;
            var m = Put(DFO + "Environment/SM_Env_MountainRange_01", tBack, new Vector3(Mathf.Sin(rad) * 250f, -3f, 105f + Mathf.Cos(rad) * 280f), R(0, 360), R(5.2f, 6.8f), false);
            if (T == Theme.Rime && m) m.transform.localScale *= 1.7f;      // the pass is among real mountains
        }
    }

    static void Boundary()
    {
        const float step = 12f;
        for (float s = 0; s < total; s += step)
            foreach (int sd in new[] { -1, 1 })
            {
                var a = At(s - 3f, sd * Lat, out float y0); var b = At(Mathf.Min(s + step + 3f, total), sd * Lat, out float y1);
                if (Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)) > 0.5f) WallBox("Rail", a, b);
            }
        WallBox("Cap_South", new Vector3(-Lat - 2f, 0, -Lat * 0.62f), new Vector3(Lat + 2f, 0, -Lat * 0.62f));
        Vector2 e = End;
        WallBox("Cap_North", new Vector3(e.x - Lat - 2f, 0, e.y + Lat), new Vector3(e.x + Lat + 2f, 0, e.y + Lat));
        WallBox("Cap_North_W", new Vector3(e.x - Lat, 0, e.y - 4f), new Vector3(e.x - Lat, 0, e.y + Lat)); WallBox("Cap_North_E", new Vector3(e.x + Lat, 0, e.y - 4f), new Vector3(e.x + Lat, 0, e.y + Lat));
        WallBox("Cap_South_W", new Vector3(-Lat, 0, -Lat * 0.62f), new Vector3(-Lat, 0, 3f)); WallBox("Cap_South_E", new Vector3(Lat, 0, -Lat * 0.62f), new Vector3(Lat, 0, 3f));
    }

    static void Markers()
    {
        var bm = root.gameObject.AddComponent<BattleMarkers>();
        Vector2 e = End;
        bm.provinceId = D.id; bm.provinceName = D.name; bm.kind = "March";
        bm.centre = new Vector3(e.x, 0, e.y); bm.radius = 16f; bm.halfExtents = new Vector2(Lat, Lat);
        bm.heroStart = Marker("HeroStart", Way[0].x, Way[0].y, 0);
        var route = new List<Transform>();
        for (int i = 0; i < Way.Length; i++)
        {
            Vector2 a = Way[i], b = i + 1 < Way.Length ? Way[i + 1] : new Vector2(e.x, e.y + 9.5f);
            route.Add(Marker($"Route_{i + 1:00}", a.x, a.y, YawTo(a.x, a.y, b.x, b.y)));
        }
        bm.route = route.ToArray();
        bm.site = Marker("Site", e.x, e.y + 3.5f, 180);              // before the site's landmark, facing back down the road
        bm.gate = bm.site;
        bm.captainSpot = Marker("CaptainSpot", e.x, e.y - 1f, 180);
        var amb = new List<Transform>();
        for (int i = 0; i < ambush.Count; i++) amb.Add(Marker($"Spawn_Ambush_{i + 1:00}", ambush[i].x, ambush[i].y, ambush[i].z));
        bm.ambushSpawns = amb.ToArray();
        // the last stand at the site uses the hold-style spawns: four on the pocket's rim, three bursts on the paving
        var edge = new List<Transform>(); var grave = new List<Transform>();
        foreach (var (dx, dz) in new[] { (-14f, -7f), (14f, -7f), (-15.5f, 2f), (15.5f, 2f) }) edge.Add(Marker($"Spawn_Edge_{edge.Count + 1:00}", e.x + dx, e.y + dz, YawTo(e.x + dx, e.y + dz, e.x, e.y)));
        foreach (var (dx, dz) in new[] { (-7.5f, -3f), (7.5f, -3f), (0f, -10f) })
        {
            grave.Add(Marker($"Spawn_Grave_{grave.Count + 1:00}", e.x + dx, e.y + dz, YawTo(e.x + dx, e.y + dz, e.x, e.y)));
            var pool = Put(DFO + "Environment/SM_Env_Spirit_Pool_01", tDress, new Vector3(e.x + dx, -0.02f, e.y + dz), R(0, 360), 0.42f, false);
            if (pool) { var sc = pool.transform.localScale; pool.transform.localScale = new Vector3(sc.x, sc.y * 0.35f, sc.z); }
            CinderPool(pool);
            PointLight(tLights, "Light_Wight_Grave", new Vector3(e.x + dx, 1.1f, e.y + dz), PoolLight, 8f, 11f, false);
        }
        bm.edgeSpawns = edge.ToArray(); bm.graveSpawns = grave.ToArray();
    }

    // ------------------------------------------------------------------ lighting: each place its own night

    static void Lighting()
    {
        Light Dir(string n, Color c, float i, Vector3 e, bool shadow)
        {
            var g = new GameObject(n); g.transform.SetParent(tSky, false); var l = g.AddComponent<Light>(); l.type = LightType.Directional; l.color = c; l.intensity = i;
            l.shadows = shadow ? LightShadows.Soft : LightShadows.None; l.shadowStrength = 0.78f; g.transform.rotation = Quaternion.Euler(e); return l;
        }
        Material Sky(string name, float rotation, Color tint, float expo)
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>(GenDir + "ColdHarrow_Sky.mat");
            return src ? Mat(name, "Skybox/Panoramic", m => { m.CopyPropertiesFromMaterial(src); m.SetFloat("_Rotation", rotation); m.SetColor("_Tint", tint); m.SetFloat("_Exposure", expo); }) : null;
        }
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.reflectionIntensity = 0.5f;
        float exposure = 0.25f, sat = 12f;
        switch (T)
        {
            case Theme.Fen:
                RenderSettings.sun = Dir("Moon", Hex("9FC0FF"), 1.4f, new Vector3(40, 150, 0), true);          // a bluer moon than Cold Harrow's, so the fen stays green
                Dir("HexRim", Hexfire, 0.2f, new Vector3(14, 180, 0), false);                                   // the shrine's violet from the north
                Dir("EmberFill", Hex("C8527A"), 0.24f, new Vector3(32, 8, 0), false);
                RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(GenDir + "ColdHarrow_Sky.mat");
                RenderSettings.ambientSkyColor = Hex("2A3A96") * 0.75f; RenderSettings.ambientEquatorColor = Hex("176A54") * 0.8f; RenderSettings.ambientGroundColor = Hex("26283C") * 0.8f;
                RenderSettings.fogStartDistance = 50f; RenderSettings.fogEndDistance = 280f; RenderSettings.fogColor = Hex("14304E");
                break;
            case Theme.Cinder:
                RenderSettings.sun = Dir("SmokeMoon", Hex("FF9468"), 1.15f, new Vector3(38, 150, 0), true);    // the moon seen through smoke: copper
                Dir("ForgeRim", Hex("FF5A1F"), 0.5f, new Vector3(12, 180, 0), false);                           // the forge's glare from the north, where you are going
                Dir("NightFill", Hex("5A4AE0"), 0.42f, new Vector3(40, 20, 0), false);                          // indigo night from behind: the cool half of every surface
                RenderSettings.skybox = Sky("Cinderwick_Sky", 70f, new Color(0.62f, 0.34f, 0.30f, 0.5f), 0.9f);
                RenderSettings.ambientSkyColor = Hex("40245E") * 0.8f; RenderSettings.ambientEquatorColor = Hex("6A2A1C") * 0.8f; RenderSettings.ambientGroundColor = Hex("2A1020") * 0.8f;
                RenderSettings.fogStartDistance = 45f; RenderSettings.fogEndDistance = 230f; RenderSettings.fogColor = Hex("3C1614");
                break;
            case Theme.Rime:
                RenderSettings.sun = Dir("Moon", Hex("A8DCFF"), 1.55f, new Vector3(42, 150, 0), true);          // hard, cold moonlight
                Dir("IceRim", Hex("36E0C0"), 0.28f, new Vector3(14, 180, 0), false);                            // teal off the ice ahead
                Dir("EmberFill", Hex("D06A6A"), 0.2f, new Vector3(32, 8, 0), false);
                RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(GenDir + "ColdHarrow_Sky.mat");
                RenderSettings.ambientSkyColor = Hex("2C4CB0") * 0.8f; RenderSettings.ambientEquatorColor = Hex("1C5E78") * 0.8f; RenderSettings.ambientGroundColor = Hex("2A2C56") * 0.8f;
                RenderSettings.fogStartDistance = 50f; RenderSettings.fogEndDistance = 270f; RenderSettings.fogColor = Hex("183A62");
                exposure = 0.05f; sat = 16f;
                break;
            default:
                RenderSettings.sun = Dir("LastSun", Hex("FFB05A"), 1.35f, new Vector3(16, 118, 0), true);       // the sun is nearly down in the west: long gold light across the road
                Dir("DuskSky", Hex("7A58F0"), 0.5f, new Vector3(50, -70, 0), false);                            // violet from the eastern sky
                Dir("EmberFill", Hex("E06A8A"), 0.18f, new Vector3(32, 8, 0), false);
                RenderSettings.skybox = Sky("Vesper_Sky", 180f, new Color(0.60f, 0.44f, 0.56f, 0.5f), 1.25f);  // turned so the ember horizon lies ahead, behind the abbey
                RenderSettings.ambientSkyColor = Hex("4A3AA6") * 0.85f; RenderSettings.ambientEquatorColor = Hex("7A3E72") * 0.8f; RenderSettings.ambientGroundColor = Hex("2E1C40") * 0.8f;
                RenderSettings.fogStartDistance = 50f; RenderSettings.fogEndDistance = 270f; RenderSettings.fogColor = Hex("40245A");
                break;
        }
        PostVolume(tSky, D.key + "_PostProfile", new Grade
        {
            exposure = exposure, contrast = 22f, saturation = sat,
            shadows = new Vector4(0.95f, 0.98f, 1.10f, 0f), highlights = new Vector4(1.04f, 1.0f, 0.96f, 0f),
            bloom = 0.7f, bloomThreshold = 1.0f, bloomScatter = 0.7f, vignette = 0.3f, vignetteColor = Hex("05030F"),
        });
    }

    // ------------------------------------------------------------------ renders

    static void Orbit(Camera cam, Vector3 heroPos, float yaw, float pitch, float back = 5.5f)
    {
        var rot = Quaternion.Euler(pitch, yaw, 0);
        var pivot = heroPos + Vector3.up * 1.55f + rot * Vector3.right * 0.35f;
        cam.transform.SetPositionAndRotation(pivot - rot * Vector3.forward * back, rot);
    }

    public static void RenderT(Theme t)
    {
        EditorSceneManager.OpenScene(ScenePathOf(t), OpenSceneMode.Single);
        string key = Defs[t].key.ToLowerInvariant();
        string outDir = System.IO.Path.GetFullPath(ShotDir); Directory.CreateDirectory(outDir);
        var cam = new GameObject("ShotCamera").AddComponent<Camera>();
        cam.fieldOfView = 60; cam.nearClipPlane = 0.1f; cam.farClipPlane = 700; cam.clearFlags = CameraClearFlags.Skybox; cam.allowHDR = true;
        var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var bm = Object.FindObjectsByType<BattleMarkers>(FindObjectsSortMode.None)[0];
        SimulateParticles(6f);
        Orbit(cam, bm.heroStart.position, 0, 10); WarmUp(cam, outDir);
        // the gameplay camera: 5.5 m behind and above where a 1.8 m hero stands (no figure in the stills)
        Shot(cam, outDir, key + "_01_start");
        var r4 = bm.route[4]; Orbit(cam, r4.position, r4.eulerAngles.y, 10); Shot(cam, outDir, key + "_02_mid_road");
        var r3 = bm.route[3]; Orbit(cam, r3.position - r3.forward * 9f, r3.eulerAngles.y, 11); Shot(cam, outDir, key + "_03_pocket");
        var last = bm.route[bm.route.Length - 1]; Orbit(cam, last.position - Vector3.forward * 9f, 0, 6); Shot(cam, outDir, key + "_04_site");
        // top-down of the whole route, lit as in game (fog off), with route, ambush points, blockers and rails marked
        RenderSettings.fog = false;
        cam.orthographic = true; cam.orthographicSize = 132; cam.farClipPlane = 900; cam.transform.position = new Vector3(0, 400, 104); cam.transform.rotation = Quaternion.Euler(90, 0, 0);
        void Disc(Vector3 p, float r, Color c) { var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.position = p + Vector3.up * 80; g.transform.localScale = new Vector3(r * 2, 0.05f, r * 2); g.GetComponent<Renderer>().sharedMaterial = UnlitColor(c); }
        foreach (var tr in bm.route) Disc(tr.position, 2.2f, new Color(1f, 0.85f, 0.3f));
        foreach (var tr in bm.ambushSpawns) Disc(tr.position, 1.6f, new Color(0.3f, 1f, 0.5f));
        foreach (var tr in bm.edgeSpawns) Disc(tr.position, 1.4f, new Color(0.3f, 0.8f, 1f));
        Disc(bm.site.position, 3f, new Color(0.8f, 0.4f, 1f));
        foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
        {
            if (!c.name.StartsWith("B_")) continue;
            if (c is CapsuleCollider cc) Disc(c.transform.position, cc.radius, new Color(1f, 0.25f, 0.2f));
            else if (c is BoxCollider bc) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetPositionAndRotation(c.transform.position + Vector3.up * 78, c.transform.rotation); g.transform.localScale = new Vector3(0.6f, 0.05f, bc.size.z); g.GetComponent<Renderer>().sharedMaterial = UnlitColor(new Color(1f, 0.25f, 0.2f)); }
        }
        Shot(cam, outDir, key + "_00_top_down_route", 1600, 1600);
        Debug.Log("[MarchBuilder] renders in " + outDir);
    }
}
