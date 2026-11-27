using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static WorldKit;

/// Gravemarch World (2026-11-17): builds the conquest map of the Pale Court region "The Harrowmark" as a tabletop
/// diorama: a painted miniature landscape (42 x 26 units) made of scaled-down Synty pieces, standing on a war table.
///   ConquestBuilder.Build            Assets/Gravemarch/World/Scenes/Conquest_Harrowmark.unity + docs/import/conquest_report.txt
///   ConquestBuilder.Render           docs/shots/world/conquest_*.png
///   ConquestBuilder.BuildAndRender   both
/// Axes: +z north (the Pale Keep, top of the screen), +x east. One unit is roughly 5 cm of table. Each province has a
/// banner anchor with a ProvinceAnchor component; neighbours are derived from the painted borders, so data = picture.
public static class ConquestBuilder
{
    public const string RegionName = "The Harrowmark";
    /// Which presentation is being built. All four share the provinces, the links and the ProvinceAnchor contract.
    ///   A  the war table: a relief diorama in an oak frame, candle-lit                      Conquest_Harrowmark
    ///   B  the war-hide: a flat map burnt and gilded on dark leather, the pieces stand on it  Conquest_Harrowmark_B
    ///   C  the long march: the land itself at night, seen from our camp toward the Wightlight Conquest_Harrowmark_C
    ///   D  the reliquary: provinces carved as stone slabs standing in a sea of wightfire      Conquest_Harrowmark_D
    public static char V = 'A';
    ///   W  the wide war-hide: map B's style grown to 20 provinces and two enemy factions     Conquest_Harrowmark_Wide  (the game's map)
    static string Sfx => V == 'A' ? "" : V == 'W' ? "_Wide" : "_" + V;
    static bool Hide => V == 'B' || V == 'W';       // the flat leather-map presentation
    static string Pfx => "Harrowmark" + Sfx + "_";
    public const string ArchiveDir = "Assets/Gravemarch/World/Archive/";      // maps A, C, D: kept, but outside World/Scenes so nothing loads or lists them
    public static string ScenePath => (V == 'W' ? SceneDir : ArchiveDir) + "Conquest_Harrowmark" + Sfx + ".unity";
    public const string ShotDir = "docs/shots/world";
    public const string ShotDirV2 = "docs/shots/world/maps_v2";
    const int Seed = 2217;
    static float HX = 21f, HZ = 13f;          // half size of the board
    const float WaterY = 0.22f, PlazaY = 0.44f;

    class Prov
    {
        public string id, name; public Domain domain; public ProvinceSite site; public Vector2 pos; public bool start, stronghold;
        public Color a, b, c;      // biome: base, second tone, accent blotch
        public Color light;        // domain accent light
        public List<string> neighbours = new List<string>();
        // the wide map
        public string faction = "Pale Court", kind, look, scene; public Domain pa, pb; public bool two;
    }

    // domain colours (also in README): Bone ivory-green, Frost ice, Hex violet, Ash ember, Blood crimson, Iron gold
    static readonly Dictionary<Domain, Color> DomainColor = new Dictionary<Domain, Color>
    {
        { Domain.Bone, Hex("B9FFB0") }, { Domain.Frost, Hex("7FD4FF") }, { Domain.Hex, Hex("B45CFF") },
        { Domain.Ash, Hex("FF6A2B") }, { Domain.Blood, Hex("E0203A") }, { Domain.Iron, Hex("FFC24A") },
    };

    static Prov W(string id, string name, string faction, string kind, Domain pa, Domain pb, float x, float z, string look) =>
        new Prov { id = id, name = name, faction = faction, kind = kind, pa = pa, pb = pb, domain = pa, pos = new Vector2(x, z), look = look, two = true,
            start = kind == "Home", stronghold = kind == "Boss", site = kind == "Boss" ? ProvinceSite.Keep : ProvinceSite.Muster };

    const string PC = "Pale Court", CH = "Cinder Host", MH = "Marshal's Host";
    /// The wide map: home at the bottom, the Pale Court in the west and the top, the Cinder Host in the east, the
    /// river between them, the Pale Keep at the top. Five rows; neighbours are derived from the painted borders.
    static readonly Prov[] ProvsWide =
    {
        W("gallowgate", "Gallowgate", MH, "Home", Domain.Bone, Domain.Frost, 0f, -16.5f, "camp"),
        W("blackfen", "Blackfen", PC, "Elite", Domain.Hex, Domain.Bone, -17f, -9.5f, "fen"),
        W("cold_harrow", "Cold Harrow", PC, "Treasure", Domain.Bone, Domain.Frost, -6f, -9.5f, "graves"),
        W("redwater", "Redwater Gate", CH, "Treasure", Domain.Blood, Domain.Bone, 6f, -9.5f, "ford"),
        W("cinderwick", "Cinderwick", CH, "Elite", Domain.Frost, Domain.Blood, 17f, -9.5f, "forge"),
        W("mirewake", "Mirewake", PC, "Treasure", Domain.Hex, Domain.Frost, -23f, -3f, "fen"),
        W("graven_hollow", "Graven Hollow", PC, "Lord", Domain.Bone, Domain.Hex, -11.5f, -3f, "shrine"),
        W("emberford", "Emberford", CH, "Treasure", Domain.Blood, Domain.Frost, 0f, -3f, "pyre"),
        W("brandholt", "Brandholt", CH, "Lord", Domain.Frost, Domain.Blood, 11.5f, -3f, "forge"),
        W("scorchmoor", "Scorchmoor", CH, "Treasure", Domain.Blood, Domain.Hex, 23f, -3f, "pyre"),
        W("rimewatch", "Rimewatch", PC, "Elite", Domain.Frost, Domain.Bone, -17f, 3.5f, "tower"),
        W("hollowfane", "Hollowfane", PC, "Elite", Domain.Hex, Domain.Frost, -6f, 3.5f, "shrine"),
        W("vesper_abbey", "Vesper Abbey", CH, "Elite", Domain.Hex, Domain.Blood, 6f, 3.5f, "abbey"),
        W("ironmaw", "Ironmaw", CH, "Treasure", Domain.Frost, Domain.Blood, 17f, 3.5f, "tower"),
        W("hoarfell", "Hoarfell", PC, "Treasure", Domain.Frost, Domain.Hex, -23f, 10f, "tower"),
        W("marrowgate", "Marrowgate", PC, "Lord", Domain.Bone, Domain.Frost, -11.5f, 10f, "graves"),
        W("pale_causeway", "The Pale Causeway", PC, "Lord", Domain.Bone, Domain.Hex, 0f, 9.5f, "gate"),
        W("sanguine_stair", "The Sanguine Stair", CH, "Lord", Domain.Blood, Domain.Bone, 11.5f, 10f, "ford"),
        W("cinder_seat", "The Cinder Seat", CH, "Elite", Domain.Blood, Domain.Frost, 23f, 10f, "seat"),
        W("pale_keep", "The Pale Keep", PC, "Boss", Domain.Bone, Domain.Hex, 0f, 15f, "keep"),
    };
    static readonly string[] BattleScenes = { "Battle_ColdHarrow", "Battle_Blackfen", "Battle_Cinderwick", "Battle_Rimewatch", "Battle_VesperAbbey" };
    static readonly HashSet<(int, int)> linkSet = new HashSet<(int, int)>();
    static Prov[] Provs;

    static readonly Prov[] ProvsStd =
    {
        new Prov { id = "gallowgate", name = "Gallowgate", domain = Domain.Bone, site = ProvinceSite.Muster, pos = new Vector2(-15.5f, -8f), start = true, a = Hex("4C6624"), b = Hex("627A2C"), c = Hex("54401F") },
        new Prov { id = "cold_harrow", name = "Cold Harrow", domain = Domain.Bone, site = ProvinceSite.Crypt, pos = new Vector2(-6.5f, -7f), a = Hex("22492A"), b = Hex("2E5E2E"), c = Hex("2A1F1C") },
        new Prov { id = "blackfen", name = "Blackfen", domain = Domain.Hex, site = ProvinceSite.Shrine, pos = new Vector2(-13.5f, 0.5f), a = Hex("163C32"), b = Hex("1D5238"), c = Hex("2A2046") },
        new Prov { id = "redwater", name = "Redwater Gate", domain = Domain.Blood, site = ProvinceSite.Muster, pos = new Vector2(-0.5f, 0f), a = Hex("59201F"), b = Hex("712A26"), c = Hex("3C2C1C") },
        new Prov { id = "cinderwick", name = "Cinderwick", domain = Domain.Blood, site = ProvinceSite.Forge, pos = new Vector2(8f, -7.5f), a = Hex("221A1E"), b = Hex("30232A"), c = Hex("5E2412") },
        new Prov { id = "rimewatch", name = "Rimewatch", domain = Domain.Frost, site = ProvinceSite.Armoury, pos = new Vector2(-5f, 8f), a = Hex("93AEC6"), b = Hex("7896BA"), c = Hex("516C9E") },
        new Prov { id = "vesper_abbey", name = "Vesper Abbey", domain = Domain.Hex, site = ProvinceSite.Shrine, pos = new Vector2(9.5f, 0.5f), a = Hex("63571F"), b = Hex("7A6B28"), c = Hex("465022") },
        new Prov { id = "pale_keep", name = "The Pale Keep", domain = Domain.Bone, site = ProvinceSite.Keep, pos = new Vector2(13f, 7f), stronghold = true, a = Hex("262244"), b = Hex("332F58"), c = Hex("185644") },
    };

    static Vector2[] River = { new Vector2(-10f, 13.5f), new Vector2(-8.5f, 7f), new Vector2(-5.5f, 3f), new Vector2(-3.5f, -1.5f), new Vector2(-0.5f, -5f), new Vector2(0.5f, -9f), new Vector2(2f, -13.5f) };
    static Vector2[] Stream = { new Vector2(-12.2f, 5.2f), new Vector2(-9.8f, 5.9f), new Vector2(-7.4f, 5.4f) };
    static Vector3[] Lake = { new Vector3(-15.8f, 4.2f, 2.5f), new Vector3(-13.3f, 5.4f, 1.9f), new Vector3(-17f, 6.3f, 1.7f) };   // x, z, radius
    static Vector4[] Peaks =   // x, z, radius, height
    {
        new Vector4(-11f, 11f, 4.2f, 2.3f), new Vector4(-6.5f, 12f, 3.2f, 1.9f), new Vector4(-16.5f, 10.8f, 3.0f, 1.8f), new Vector4(-1.5f, 12.2f, 3.0f, 1.3f),
        new Vector4(5f, 12.4f, 3.0f, 1.5f), new Vector4(17.5f, 11.5f, 4.0f, 2.3f), new Vector4(20f, 6f, 3.0f, 1.9f), new Vector4(20f, -1.5f, 2.6f, 1.1f), new Vector4(-20f, -2.5f, 2.6f, 1.0f),
    };

    // the links are fixed (the same campaign graph on every map); a road is painted for each
    static readonly (string a, string b)[] Links =
    {
        ("gallowgate", "cold_harrow"), ("gallowgate", "blackfen"), ("cold_harrow", "blackfen"), ("cold_harrow", "redwater"), ("cold_harrow", "cinderwick"), ("blackfen", "rimewatch"),
        ("redwater", "cinderwick"), ("redwater", "rimewatch"), ("redwater", "vesper_abbey"), ("cinderwick", "vesper_abbey"), ("rimewatch", "pale_keep"), ("vesper_abbey", "pale_keep"),
    };
    /// Which provinces are a MARCH (fight along a road to the site) and which a HOLD (the arena). See README section 5.
    static readonly Dictionary<string, string> Marches = new Dictionary<string, string>
    {
        { "blackfen", "Battle_Blackfen" }, { "cinderwick", "Battle_Cinderwick" }, { "rimewatch", "Battle_Rimewatch" }, { "vesper_abbey", "Battle_VesperAbbey" },
    };
    public const string HoldScene = "Battle_ColdHarrow";

    static bool Linked(int i, int j) { if (V == 'W') return linkSet.Contains((Mathf.Min(i, j), Mathf.Max(i, j))); string a = Provs[i].id, b = Provs[j].id; foreach (var l in Links) if ((l.a == a && l.b == b) || (l.a == b && l.b == a)) return true; return false; }
    static int Ix(string id) { for (int i = 0; i < Provs.Length; i++) if (Provs[i].id == id) return i; return 0; }

    /// Sets the layout of the land for a variant. A, B and D share the west-to-east layout; C runs south to north.
    static void Setup(char v)
    {
        V = v; Provs = v == 'W' ? ProvsWide : ProvsStd;
        if (v == 'W')
        {
            HX = 28.5f; HZ = 20f;
            // the river is the border between the two factions; it weaves down the middle of the map
            River = new[] { new Vector2(5.75f, 20.5f), new Vector2(5.75f, 10f), new Vector2(0.3f, 3.5f), new Vector2(-5.75f, -3f), new Vector2(0f, -9.5f), new Vector2(6.5f, -14.5f), new Vector2(9f, -20.5f) };
            Stream = new[] { new Vector2(5.75f, 10f), new Vector2(5.75f, 10.2f), new Vector2(5.75f, 10.4f) };
            Lake = new[] { new Vector3(-21f, -12.5f, 1.8f), new Vector3(-26.2f, -6.2f, 1.6f) };
            Peaks = new[] { new Vector4(-26.5f, 17f, 3.4f, 2.2f), new Vector4(-17f, 18.6f, 2.8f, 1.8f), new Vector4(26.5f, 17f, 3.4f, 2.2f), new Vector4(17f, 18.6f, 2.8f, 1.8f),
                new Vector4(-28f, 3.5f, 2.2f, 1.4f), new Vector4(28f, 3.5f, 2.2f, 1.4f), new Vector4(-27.5f, -15.5f, 2.6f, 1.0f), new Vector4(27.5f, -15.5f, 2.6f, 1.0f) };
            foreach (var q in Provs)
            {
                // land colour from the first Domain it pays in, so the factions' lands read as blocks: green, blue and teal in the west, red and gold in the east
                switch (q.pa)
                {
                    case Domain.Bone: q.a = Hex("2F6E34"); q.b = Hex("47883A"); break;
                    case Domain.Frost: q.a = Hex("5E86B4"); q.b = Hex("8AAEDC"); break;
                    case Domain.Hex: q.a = Hex("1E5A4A"); q.b = Hex("4A2E7A"); break;
                    case Domain.Blood: q.a = Hex("4E161A"); q.b = Hex("66201E"); break;
                    default: q.a = Hex("5A4A1A"); q.b = Hex("74621E"); break;
                }
                if (q.kind == "Home") { q.a = Hex("4C6624"); q.b = Hex("627A2C"); }
                if (q.look == "forge") { q.a = Hex("4A2A22"); q.b = Hex("6A3A1E"); }
                q.c = q.a;
            }
            return;
        }
        void Pos(string id, float x, float z) { Provs[Ix(id)].pos = new Vector2(x, z); }
        if (v == 'C')
        {
            HX = 16f; HZ = 20f;
            Pos("gallowgate", 0f, -16f); Pos("blackfen", -7f, -8.5f); Pos("cold_harrow", 6f, -9.5f); Pos("rimewatch", -9f, 1.5f); Pos("redwater", 0.5f, -0.5f); Pos("cinderwick", 10f, -1f);
            Pos("vesper_abbey", 7.5f, 8f); Pos("pale_keep", -1f, 13.5f);
            River = new[] { new Vector2(-16.5f, 7f), new Vector2(-9.5f, 5.8f), new Vector2(-4f, 3.5f), new Vector2(-3f, -4.5f), new Vector2(-0.5f, -11.5f), new Vector2(3f, -13.5f), new Vector2(16.5f, -15f) };
            Stream = new[] { new Vector2(-9.6f, -4f), new Vector2(-6f, -3.4f), new Vector2(-3.2f, -3f) };
            Lake = new[] { new Vector3(-11.5f, -6f, 2.0f), new Vector3(-10f, -4.3f, 1.5f) };
            Peaks = new[] { new Vector4(-12f, 17f, 4f, 2.4f), new Vector4(9f, 17.5f, 4f, 2.4f), new Vector4(-14.5f, 9.5f, 3f, 1.8f), new Vector4(14.5f, 13f, 3f, 1.8f), new Vector4(-14.5f, 3f, 2.6f, 1.8f),
                new Vector4(15f, 4f, 2.4f, 1.2f), new Vector4(-14f, -15.5f, 2.6f, 1.0f), new Vector4(14f, -18f, 2.6f, 1.0f) };
            return;
        }
        HX = 21f; HZ = 13f;
        Pos("gallowgate", -15.5f, -8f); Pos("cold_harrow", -6.5f, -7f); Pos("blackfen", -13.5f, 0.5f); Pos("redwater", -0.5f, 0f); Pos("cinderwick", 8f, -7.5f); Pos("rimewatch", -5f, 8f);
        Pos("vesper_abbey", 9.5f, 0.5f); Pos("pale_keep", 13f, 7f);
        River = v == 'D' ? new Vector2[0] : new[] { new Vector2(-10f, 13.5f), new Vector2(-8.5f, 7f), new Vector2(-5.5f, 3f), new Vector2(-3.5f, -1.5f), new Vector2(-0.5f, -5f), new Vector2(0.5f, -9f), new Vector2(2f, -13.5f) };
        Stream = v == 'D' ? new Vector2[0] : new[] { new Vector2(-12.2f, 5.2f), new Vector2(-9.8f, 5.9f), new Vector2(-7.4f, 5.4f) };
        Lake = v == 'D' ? new Vector3[0] : new[] { new Vector3(-15.8f, 4.2f, 2.5f), new Vector3(-13.3f, 5.4f, 1.9f), new Vector3(-17f, 6.3f, 1.7f) };
        Peaks = new[] { new Vector4(-11f, 11f, 4.2f, 2.3f), new Vector4(-6.5f, 12f, 3.2f, 1.9f), new Vector4(-16.5f, 10.8f, 3.0f, 1.8f), new Vector4(-1.5f, 12.2f, 3.0f, 1.3f),
            new Vector4(5f, 12.4f, 3.0f, 1.5f), new Vector4(17.5f, 11.5f, 4.0f, 2.3f), new Vector4(20f, 6f, 3.0f, 1.9f), new Vector4(20f, -1.5f, 2.6f, 1.1f), new Vector4(-20f, -2.5f, 2.6f, 1.0f) };
    }

    static Transform root, tTerrain, tMinis, tBanners, tTable, tLights, tFx, tSky;
    static readonly List<string> notes = new List<string>();
    static float[,] roadField, riverField; const float FieldStep = 0.1f; static int fw, fh;
    static readonly List<Vector2[]> roads = new List<Vector2[]>();
    static readonly List<Vector3> keepOut = new List<Vector3>();   // x, z, radius: where scatter must not go

    // ------------------------------------------------------------------ entry points

    public static void BuildAndRender() { Build(); Render(); }
    public static void Build() { BuildV('W'); }      // the wide war-hide is the game's conquest map (owner's choice of style 2026-11-17, of size 2026-11-18)

    public static void BuildV(char v)
    {
        Setup(v);
        rng = new System.Random(Seed); notes.Clear(); missing.Clear(); roads.Clear(); keepOut.Clear();
        foreach (var p in Provs) { p.neighbours.Clear(); p.light = DomainColor[p.domain]; }
        Directory.CreateDirectory(GenDir); Directory.CreateDirectory(SceneDir); Directory.CreateDirectory(ArchiveDir); AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        root = new GameObject("Conquest_Harrowmark" + Sfx).transform;
        tTerrain = Group(root, "Terrain"); tMinis = Group(root, "Miniatures"); tBanners = Group(root, "Provinces"); tTable = Group(root, "Table");
        tLights = Group(root, "Lights"); tFx = Group(root, "Fx"); tSky = Group(root, "Lighting");

        Fields();
        if (V == 'W') AssignScenes();
        Terrain();
        if (V == 'C') Sea(); else Table();
        Landmarks();
        Scatter();
        var anchors = Banners();
        var cam = MakeCamera();
        Lighting();

        var cm = root.gameObject.AddComponent<ConquestMap>(); cm.regionName = RegionName; cm.faction = "Pale Court"; cm.conquestCamera = cam; cm.provinces = anchors;
        cm.ResetOwnership();

        notes.Add("provinces (id | name | domain | site | map position | neighbours):");
        foreach (var a in anchors) notes.Add($"  {a.id} | {a.displayName} | {a.domain} | {a.site} | {a.transform.position} | {string.Join(", ", a.neighbours)}{(a.isStart ? " | START" : "")}{(a.isStronghold ? " | STRONGHOLD" : "")}");
        notes.Add($"camera: pos {cam.transform.position} rot {cam.transform.eulerAngles} fov {cam.fieldOfView}");
        File.WriteAllLines("docs/import/conquest_report" + Sfx + ".txt", Stats("Harrowmark conquest map " + V + " build report (ConquestBuilder, seed " + Seed + ")", root, notes));
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[ConquestBuilder] built " + ScenePath + (missing.Count > 0 ? "  MISSING: " + string.Join(", ", missing) : ""));
    }

    // ------------------------------------------------------------------ map maths

    static float N(float x, float z, float f, float ox = 0, float oz = 0) => Mathf.PerlinNoise(x * f + 100f + ox, z * f + 100f + oz);

    static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
        return Vector2.Distance(p, a + ab * t);
    }

    static float PolyDist(Vector2 p, Vector2[] line) { float d = 1e9f; for (int i = 0; i + 1 < line.Length; i++) d = Mathf.Min(d, SegDist(p, line[i], line[i + 1])); return d; }

    static Vector2[] Smooth(Vector2[] pts, int sub = 6)
    {
        var o = new List<Vector2>();
        for (int i = 0; i + 1 < pts.Length; i++)
        {
            Vector2 p0 = pts[Mathf.Max(i - 1, 0)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(i + 2, pts.Length - 1)];
            for (int s = 0; s < sub; s++)
            {
                float t = (float)s / sub, t2 = t * t, t3 = t2 * t;
                o.Add(0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
            }
        }
        o.Add(pts[pts.Length - 1]);
        return o.ToArray();
    }

    /// The two nearest provinces to a point (borders are warped by noise so they wander like real ones).
    static void Nearest(float x, float z, out int i1, out int i2, out float d1, out float d2)
    {
        float wx = x + (N(x, z, 0.33f, 3, 7) - 0.5f) * 2.6f + (N(x, z, 1.1f, 40, 9) - 0.5f) * 0.5f, wz = z + (N(x, z, 0.33f, 17, 23) - 0.5f) * 2.6f + (N(x, z, 1.1f, 5, 77) - 0.5f) * 0.5f;
        i1 = i2 = 0; d1 = d2 = 1e9f;
        for (int i = 0; i < Provs.Length; i++)
        {
            float d = Vector2.Distance(new Vector2(wx, wz), Provs[i].pos);
            if (d < d1) { d2 = d1; i2 = i1; d1 = d; i1 = i; } else if (d < d2) { d2 = d; i2 = i; }
        }
    }

    static float LakeD(float x, float z)
    {
        float d = 1e9f; float w = (N(x, z, 0.8f, 9, 4) - 0.5f) * 0.9f;
        foreach (var c in Lake) d = Mathf.Min(d, Vector2.Distance(new Vector2(x, z), new Vector2(c.x, c.y)) - c.z);
        return d + w;
    }

    static float Field(float[,] f, float x, float z)
    {
        float fx = Mathf.Clamp((x + HX) / FieldStep, 0, fw - 1.001f), fz = Mathf.Clamp((z + HZ) / FieldStep, 0, fh - 1.001f);
        int ix = (int)fx, iz = (int)fz; float tx = fx - ix, tz = fz - iz;
        return Mathf.Lerp(Mathf.Lerp(f[ix, iz], f[ix + 1, iz], tx), Mathf.Lerp(f[ix, iz + 1], f[ix + 1, iz + 1], tx), tz);
    }

    static float PeakH(float x, float z)
    {
        float h = 0;
        foreach (var p in Peaks)
        {
            float d = Vector2.Distance(new Vector2(x, z), new Vector2(p.x, p.y));
            float k = 1f - SS(0f, p.z, d + (N(x, z, 0.9f, 2, 2) - 0.5f) * 1.2f);
            h = Mathf.Max(h, k * p.w * (0.55f + 0.9f * N(x, z, 1.3f, 8, 1)));
        }
        return h;
    }

    static float BannerD(float x, float z) { float d = 1e9f; foreach (var p in Provs) d = Mathf.Min(d, Vector2.Distance(new Vector2(x, z), p.pos)); return d; }

    /// D: the height of a province's slab (the Keep's stands highest).
    static float Top(int i) => 0.95f + 0.2f * ((i * 5) % 4) + (Provs[i].stronghold ? 0.75f : 0f);
    static float EdgeE(float x, float z) { Nearest(x, z, out _, out _, out float d1, out float d2); return d2 - d1; }

    static float Height(float x, float z)
    {
        if (Hide) return 0.30f + 0.02f * N(x, z, 0.9f, 3, 3);                 // the hide lies flat
        if (V == 'D')
        {
            Nearest(x, z, out int i1, out _, out float e1, out float e2); float eD = e2 - e1;
            float rim = Mathf.Min(HX - Mathf.Abs(x), HZ - Mathf.Abs(z));
            float top = Top(i1) + 0.05f * N(x, z, 1.2f, 30, 30) + PeakH(x, z) * 0.5f;
            top = Mathf.Lerp(Top(i1), top, SS(1.35f, 2.4f, BannerD(x, z)));
            return Mathf.Lerp(0.03f, top, SS(0.24f, 0.5f, eD) * SS(0.35f, 0.8f, rim));
        }
        float h = 0.34f + 0.26f * N(x, z, 0.28f) + 0.07f * N(x, z, 1.2f, 30, 30);
        h += PeakH(x, z);
        float river = Field(riverField, x, z);
        h = Mathf.Lerp(0.06f, h, SS(0.28f, 0.95f, river));
        float lake = LakeD(x, z);
        h = Mathf.Lerp(0.05f, h, SS(-0.25f, 0.55f, lake));
        h = Mathf.Lerp(PlazaY, h, SS(1.35f, 2.4f, BannerD(x, z)));
        float edge = Mathf.Min(HX - Mathf.Abs(x), HZ - Mathf.Abs(z));
        h = Mathf.Lerp(Mathf.Min(h, 0.30f), h, SS(0.15f, 1.1f, edge));
        return Mathf.Max(h, 0.04f);
    }

    /// One of the five battlefields for each province: the five that have their own keep it, the rest take the
    /// least-used scene that no neighbour has.
    static void AssignScenes()
    {
        var own = new Dictionary<string, string> { { "cold_harrow", "Battle_ColdHarrow" }, { "blackfen", "Battle_Blackfen" }, { "cinderwick", "Battle_Cinderwick" }, { "rimewatch", "Battle_Rimewatch" }, { "vesper_abbey", "Battle_VesperAbbey" }, { "pale_keep", "Battle_ColdHarrow" } };   // the boss is fought before the Wight Gate
        foreach (var p in Provs) p.scene = own.TryGetValue(p.id, out var sc) ? sc : null;
        foreach (var p in Provs)
        {
            if (p.scene != null) continue;
            var taken = new HashSet<string>(p.neighbours.Select(n => P(n).scene).Where(x => x != null));
            p.scene = BattleScenes.Where(b => !taken.Contains(b)).OrderBy(b => Provs.Count(q => q.scene == b)).FirstOrDefault() ?? BattleScenes[0];
        }
    }

    static void Fields()
    {
        var pairs = new List<(int, int)>(); linkSet.Clear();
        if (V == 'W')
        {
            // neighbours from the painted borders: two provinces are neighbours when they share enough border
            var count = new Dictionary<(int, int), int>();
            for (float z = -HZ; z <= HZ; z += 0.1f)
                for (float x = -HX; x <= HX; x += 0.1f)
                {
                    Nearest(x, z, out int i1, out int i2, out float d1, out float d2);
                    if (d2 - d1 > 0.25f) continue;
                    var key = (Mathf.Min(i1, i2), Mathf.Max(i1, i2)); count.TryGetValue(key, out int cnt); count[key] = cnt + 1;
                }
            foreach (var kv in count.OrderBy(k => k.Key))
            {
                notes.Add($"border {Provs[kv.Key.Item1].id} - {Provs[kv.Key.Item2].id}: {kv.Value} cells{(kv.Value >= 70 ? "" : " (too short: not neighbours)")}");
                if (kv.Value >= 70) { pairs.Add(kv.Key); linkSet.Add(kv.Key); }
            }
        }
        else foreach (var l in Links) pairs.Add((Ix(l.a), Ix(l.b)));
        foreach (var (ia, ib) in pairs)
        { Prov a = Provs[ia], b = Provs[ib]; a.neighbours.Add(b.id); b.neighbours.Add(a.id);
            // the road between them: a gentle S through the midpoint
            Vector2 d = b.pos - a.pos, nrm = new Vector2(-d.y, d.x).normalized; float bend = d.magnitude * 0.10f * (((ia + ib) % 2 == 0) ? 1 : -1);
            roads.Add(Smooth(new[] { a.pos, a.pos + d * 0.33f + nrm * bend, a.pos + d * 0.66f - nrm * bend * 0.6f, b.pos }, 8));
        }
        bool hasRiver = River.Length > 1;
        var river = hasRiver ? Smooth(River, 8) : null; var stream = hasRiver ? Smooth(Stream, 6) : null;
        fw = Mathf.CeilToInt(2 * HX / FieldStep) + 2; fh = Mathf.CeilToInt(2 * HZ / FieldStep) + 2;
        roadField = new float[fw, fh]; riverField = new float[fw, fh];
        for (int j = 0; j < fh; j++)
            for (int i = 0; i < fw; i++)
            {
                var p = new Vector2(-HX + i * FieldStep, -HZ + j * FieldStep);
                float rd = 1e9f; foreach (var r in roads) rd = Mathf.Min(rd, PolyDist(p, r));
                roadField[i, j] = rd;
                riverField[i, j] = hasRiver ? Mathf.Min(PolyDist(p, river), PolyDist(p, stream) + 0.22f) : 99f;
            }
    }

    // ------------------------------------------------------------------ terrain: mesh, painted map, water

    static readonly Color Ink = Hex("0E090C"), BorderGold = Hex("D9B45A"), Road = Hex("A8885A"), RoadEdge = Hex("3E2C1C"), Rock = Hex("3E3C5C"), RockDark = Hex("2A2848"), Snow = Hex("B4CCE4"),
        Shore = Hex("7E6A44"), Deep = Hex("082C3A"), Plaza = Hex("48465C"), PlazaDark = Hex("3A384C"), Plank = Hex("6E4E2C"), Lava = Hex("FF6A1A");

    static readonly Color Gilt = Hex("E0AE48"), Burnt = Hex("120806");

    /// B: the war-hide. Dark leather, each province a jewel-toned wash, borders burnt and gilded, water inked teal.
    static Color HideColor(float x, float z)
    {
        Nearest(x, z, out int i1, out int i2, out float d1, out float d2); var p = Provs[i1]; float e = d2 - d1;
        float n1 = N(x, z, 0.5f, 11, 3), n2 = N(x, z, 1.7f, 50, 60), n3 = N(x, z, 5f, 5, 5);
        Color hide = Color.Lerp(Hex("2A110D"), Hex("45200F"), n1) * (0.85f + 0.3f * n3);
        Color.RGBToHSV(Color.Lerp(p.a, p.b, n2), out float hh, out float ss, out float vv);
        Color wash = Color.HSVToRGB(hh, Mathf.Clamp01(ss * 1.2f + 0.12f), Mathf.Clamp(vv * 1.2f, 0.24f, 0.6f));
        Color col = Color.Lerp(hide, wash, V == 'W' ? 0.12f + 0.46f * SS(0.0f, 1.0f, e) : 0.14f + 0.6f * SS(0.0f, 1.0f, e));      // on the wide map more leather shows, so the ember wash of held land stands out
        col *= 0.9f + 0.2f * n3;
        float ph = PeakH(x, z);
        if (ph > 0.25f)
        {
            float hatch = Mathf.Round(Mathf.Repeat((x - z) * 3.2f + ph * 2f, 1f));
            col = Color.Lerp(col, Hex("6A4A22"), 0.55f * SS(0.25f, 0.6f, ph));
            col = Color.Lerp(col, Gilt, hatch * 0.45f * SS(0.3f, 0.7f, ph));
            col = Color.Lerp(col, Hex("D8E4F0"), SS(1.15f, 1.5f, ph) * 0.75f);
        }
        float river = Field(riverField, x, z), lake = LakeD(x, z);
        float w = Mathf.Max(1f - SS(0.26f, 0.32f, river), 1f - SS(-0.05f, 0.02f, lake));
        float bank = Mathf.Max(1f - SS(0.34f, 0.40f, river), 1f - SS(0.04f, 0.12f, lake));
        col = Color.Lerp(col, Gilt, bank * 0.8f);
        col = Color.Lerp(col, Color.Lerp(Hex("0C5268"), Hex("10687E"), Mathf.Round(Mathf.Repeat(z * 2.2f + Mathf.Sin(x * 1.5f) * 0.6f, 1f))), w);
        float rd = Field(roadField, x, z); float dot = Mathf.Round(Mathf.Repeat((x * 0.8f + z * 0.6f) * 2.4f, 1f));
        if (w < 0.5f) col = Color.Lerp(col, Gilt, (1f - SS(0.07f, 0.11f, rd)) * dot);
        col = Color.Lerp(col, Burnt, (1f - SS(0.14f, 0.2f, e)) * 0.85f);
        col = Color.Lerp(col, Gilt, (1f - SS(0.035f, 0.055f, e)) * (Linked(i1, i2) ? 1f : 0.3f));
        float bd = BannerD(x, z);
        col = Color.Lerp(col, Hex("1A0A08"), 1f - SS(1.25f, 1.33f, bd));
        col = Color.Lerp(col, Gilt, 1f - SS(0f, 0.05f, Mathf.Abs(bd - 1.3f)));
        col = Color.Lerp(col, Gilt, (1f - SS(0f, 0.03f, Mathf.Abs(bd - 0.8f))) * 0.8f);
        float rim = Mathf.Min(HX - Mathf.Abs(x), HZ - Mathf.Abs(z));
        col = Color.Lerp(col, Hex("1A0A08"), 1f - SS(0.5f, 0.9f, rim));
        col = Color.Lerp(col, Gilt, (1f - SS(0f, 0.05f, Mathf.Abs(rim - 0.7f))) * Mathf.Round(Mathf.Repeat((x + z) * 2f, 1f)));
        col.a = 1; return col;
    }

    /// D: the reliquary. Each province is a slab of violet stone stained with its land's colour and cut in terraces;
    /// brass roads are inlaid across the tops.
    static Color StoneColor(float x, float z)
    {
        Nearest(x, z, out int i1, out _, out float d1, out float d2); var p = Provs[i1]; float e = d2 - d1;
        float n1 = N(x, z, 0.5f, 11, 3), n2 = N(x, z, 1.7f, 50, 60), n3 = N(x, z, 5f, 5, 5);
        Color stone = Color.Lerp(Hex("24223A"), Hex("36345A"), n1);
        Color.RGBToHSV(Color.Lerp(p.a, p.b, n2), out float hh, out float ss, out float vv);
        Color biome = Color.HSVToRGB(hh, Mathf.Clamp01(ss * 1.15f + 0.1f), Mathf.Clamp(vv * 1.1f, 0.2f, 0.6f));
        Color col = Color.Lerp(stone, biome, 0.66f) * (0.85f + 0.3f * n3);
        float groove = 1f - SS(0f, 0.05f, Mathf.Abs(Mathf.Repeat(e * 0.9f, 1f) - 0.5f));
        col = Color.Lerp(col, col * 0.4f, groove * 0.7f * SS(0.5f, 0.7f, e));
        float ph = PeakH(x, z);
        if (ph > 0.3f) col = Color.Lerp(col, p.domain == Domain.Frost ? Snow : Rock, SS(0.3f, 0.8f, ph) * 0.8f);
        float rd = Field(roadField, x, z), onTop = SS(0.3f, 0.5f, e);
        col = Color.Lerp(col, Hex("0E0C18"), (1f - SS(0.15f, 0.19f, rd)) * 0.8f * onTop);
        col = Color.Lerp(col, Hex("D09A38"), (1f - SS(0.08f, 0.11f, rd)) * onTop);
        float bd = BannerD(x, z);
        col = Color.Lerp(col, Hex("1C1A30"), 1f - SS(1.25f, 1.33f, bd));
        col = Color.Lerp(col, Hex("D09A38"), 1f - SS(0f, 0.05f, Mathf.Abs(bd - 1.3f)));
        col = Color.Lerp(Hex("14122A"), col, SS(0.36f, 0.52f, e));               // the cut sides of the slab
        float rim = Mathf.Min(HX - Mathf.Abs(x), HZ - Mathf.Abs(z));
        col = Color.Lerp(Hex("14122A"), col, SS(0.5f, 0.85f, rim));
        col.a = 1; return col;
    }

    static Color MapColor(float x, float z)
    {
        if (Hide) return HideColor(x, z);
        if (V == 'D') return StoneColor(x, z);
        Nearest(x, z, out int i1, out int i2, out float d1, out float d2);
        var p = Provs[i1];
        float n1 = N(x, z, 0.45f, 11, 3), n2 = N(x, z, 1.6f, 50, 60), n3 = N(x, z, 4.5f, 5, 5);
        Color col = Color.Lerp(p.a, p.b, SS(0.38f, 0.60f, n1 + (n3 - 0.5f) * 0.15f));
        col = Color.Lerp(col, p.c, SS(0.64f, 0.74f, n2 + (n3 - 0.5f) * 0.12f) * 0.55f);
        if (p.domain == Domain.Ash) col = Color.Lerp(col, Lava, SS(0.018f, 0.006f, Mathf.Abs(n2 - 0.42f)) * SS(0.52f, 0.66f, n1));   // a few ember cracks
        col *= 0.86f + n3 * 0.26f;
        col *= Mathf.Lerp(0.62f, 1f, SS(0.1f, 1.5f, d2 - d1));          // each province darkens toward its border, as on an inked map
        // mountains: violet rock, snow caps (Rimewatch is snow from the foot up)
        float ph = PeakH(x, z);
        if (ph > 0.05f)
        {
            Color rock = Color.Lerp(RockDark, Rock, SS(0.4f, 0.5f, n2));
            col = Color.Lerp(col, rock, SS(0.10f, 0.45f, ph));
            col = Color.Lerp(col, Snow, SS(p.domain == Domain.Frost ? 0.35f : 1.05f, p.domain == Domain.Frost ? 0.6f : 1.3f, ph + (n3 - 0.5f) * 0.3f));
        }
        // water: shore sand, then the bed (the water plane sits above it)
        float river = Field(riverField, x, z), lake = LakeD(x, z);
        float wet = Mathf.Max(1f - SS(0.55f, 0.85f, river), 1f - SS(0.10f, 0.45f, lake));
        col = Color.Lerp(col, Shore * (0.8f + n3 * 0.3f), wet * 0.8f);
        float bed = Mathf.Max(1f - SS(0.30f, 0.50f, river), 1f - SS(-0.25f, 0.05f, lake));
        col = Color.Lerp(col, Deep, bed);
        // roads: pale dirt with a dark edge; planks where a road crosses water
        float rd = Field(roadField, x, z) + (n3 - 0.5f) * 0.05f;
        float roadK = 1f - SS(0.13f, 0.17f, rd), edgeK = (1f - SS(0.20f, 0.25f, rd)) * (1f - roadK);
        Color roadCol = bed > 0.3f ? Plank * (0.8f + 0.4f * Mathf.Round(Mathf.Repeat((x + z) * 6f, 1f))) : Road * (0.88f + n3 * 0.24f);
        col = Color.Lerp(col, RoadEdge, edgeK * 0.75f);
        col = Color.Lerp(col, roadCol, roadK);
        // borders: an ink line with gold dashes
        float e = d2 - d1;
        if (bed < 0.5f && !Linked(i1, i2)) col = Color.Lerp(col, RockDark * 0.6f, 1f - SS(0.22f, 0.36f, e));   // no way across: a dark ridge, no dashes
        else if (bed < 0.5f)
        {
            col = Color.Lerp(col, Ink, (1f - SS(0.12f, 0.18f, e)) * 0.9f);
            float dash = Mathf.Round(Mathf.Repeat((x * 0.7f + z * 0.9f) * 2.2f, 1f));
            col = Color.Lerp(col, BorderGold, (1f - SS(0.04f, 0.06f, e)) * dash);
        }
        // the paved round under each banner
        float bd = BannerD(x, z);
        if (bd < 1.5f)
        {
            float joint = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(z - p.pos.y, x - p.pos.x) * 8f / (2f * Mathf.PI) + (bd > 0.75f ? 0.5f : 0f), 1f) - 0.5f);
            Color pv = Color.Lerp(PlazaDark, Plaza, n3) * (bd > 0.75f ? 0.9f : 1.05f);
            pv = Color.Lerp(pv, Ink, (1f - SS(0.0f, 0.04f, Mathf.Abs(bd - 0.75f))) * 0.8f);
            pv = Color.Lerp(pv, Ink, (1f - SS(0.0f, 0.03f, joint * bd)) * 0.6f);
            col = Color.Lerp(col, pv, 1f - SS(1.28f, 1.36f, bd));
            col = Color.Lerp(col, Ink, (1f - SS(0.0f, 0.06f, Mathf.Abs(bd - 1.36f))) * 0.9f);
        }
        col.a = 1; return col;
    }

    static void Terrain()
    {
        const float step = 0.2f; int nx = Mathf.RoundToInt(2 * HX / step), nz = Mathf.RoundToInt(2 * HZ / step);
        var verts = new Vector3[(nx + 1) * (nz + 1)]; var uv = new Vector2[verts.Length]; var tris = new int[nx * nz * 6];
        for (int j = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++)
            {
                float x = -HX + i * step, z = -HZ + j * step;
                verts[j * (nx + 1) + i] = new Vector3(x, Height(x, z), z); uv[j * (nx + 1) + i] = new Vector2((float)i / nx, (float)j / nz);
            }
        int q = 0;
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, e = c + 1;
                tris[q++] = a; tris[q++] = c; tris[q++] = b; tris[q++] = b; tris[q++] = c; tris[q++] = e;
            }
        var mesh = new Mesh { indexFormat = IndexFormat.UInt32, vertices = verts, uv = uv, triangles = tris }; mesh.RecalculateNormals(); mesh.RecalculateBounds();
        SaveMesh(Pfx + "Terrain", mesh);

        int TW = HX >= HZ ? 2048 : Mathf.RoundToInt(2048 * HX / HZ), TH = HX >= HZ ? Mathf.RoundToInt(2048 * HZ / HX) : 2048; var tex = new Texture2D(TW, TH, TextureFormat.RGB24, true); var px = new Color[TW * TH];
        for (int v = 0; v < TH; v++)
            for (int u = 0; u < TW; u++)
                px[v * TW + u] = MapColor(-HX + (u + 0.5f) / TW * 2 * HX, -HZ + (v + 0.5f) / TH * 2 * HZ);
        tex.SetPixels(px); tex.Apply();
        var saved = SaveTexture(Pfx + "Map", tex, true, false, 2048);

        var go = new GameObject("MapTerrain"); go.transform.SetParent(tTerrain, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = Lit(Pfx + "Map", Color.white, Hide ? 0.34f : V == 'D' ? 0.3f : 0.12f, null, 0, saved); mr.shadowCastingMode = ShadowCastingMode.On;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;      // so Core can raycast the map (hover, click)
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);

        // water: one glossy plane under the whole board; it shows wherever the terrain dips below it
        var water = GameObject.CreatePrimitive(PrimitiveType.Plane); water.name = "MapWater"; Object.DestroyImmediate(water.GetComponent<Collider>());
        water.transform.SetParent(tTerrain, false); water.transform.position = new Vector3(0, WaterY, 0); float ws = V == 'C' ? 40f : 1f; water.transform.localScale = new Vector3(2 * HX / 10f * ws, 1, 2 * HZ / 10f * ws);
        var wr = water.GetComponent<MeshRenderer>(); wr.shadowCastingMode = ShadowCastingMode.Off;
        wr.sharedMaterial = V == 'D' ? Lit(Pfx + "Water", Hex("0A5A3A"), 0.9f, Wight, 1.7f)          // the sea of wightfire between the slabs
            : V == 'C' ? Lit(Pfx + "Water", Hex("04202C"), 0.93f, Hex("0A4A5A"), 0.04f) : Lit(Pfx + "Water", Hex("0C5466"), 0.92f, Hex("0E7C8C"), 0.16f);
    }

    static float GroundY(float x, float z) => Height(x, z);

    // ------------------------------------------------------------------ the war table around the board

    static float TableY => Hide ? 0.2f : -0.5f;

    /// C has no table: the land stands in black water under the night sky, ringed by far mountains.
    static void Sea()
    {
        foreach (float a in new[] { -70f, -35f, 0f, 35f, 70f, 125f, 180f, 235f })
        {
            float rad = a * Mathf.Deg2Rad; var m = Put(DFO + "Environment/SM_Env_MountainRange_01", tTable, new Vector3(Mathf.Sin(rad) * 62f, -0.4f, 8f + Mathf.Cos(rad) * 62f), R(0, 360), 1.6f, false);
            FitHeight(m, Mathf.Abs(a) < 80f ? R(7f, 10f) : R(4f, 6f));
        }
    }

    /// The wide board's table: candles at the corners, daggers pinning the hide, a marshal's things at the sides.
    static void TableWide()
    {
        float TY = TableY; const float L = 7.5f;
        var top = GameObject.CreatePrimitive(PrimitiveType.Plane); top.name = "TableTop"; Object.DestroyImmediate(top.GetComponent<Collider>());
        top.transform.SetParent(tTable, false); top.transform.position = new Vector3(0, TY, 0); top.transform.localScale = new Vector3(20, 1, 14);
        top.GetComponent<MeshRenderer>().sharedMaterial = Lit(Pfx + "Table", Hex("1E100B"), 0.42f);
        foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
        {
            var c = Put(DFO + "Props/SM_Prop_Candle_Stand_01", tTable, new Vector3(sx * (HX + 4.8f), TY, sz * (HZ + 1.5f)), R(0, 360), L);
            Candle(new Vector3(sx * (HX + 4.8f), (c ? BoundsOf(c).max.y : 5.5f) + 0.35f, sz * (HZ + 1.5f)), 26f, 110f, 0.42f);
            Put(DFO + "Props/SM_Prop_Knife_01", tTable, new Vector3(sx * (HX - 0.5f), 0.34f, sz * (HZ - 0.5f)), sx * sz * 40f + 90f, L * 1.3f);
        }
        foreach (var (x, z) in new[] { (-HX - 3.2f, -8f), (HX + 3.4f, 6f), (-HX - 3.6f, 9f), (HX + 3f, -10f) })
        {
            var c = Put(DFA + "Props/" + Pick("SM_Prop_Candle_01", "SM_Prop_Candle_03"), tTable, new Vector3(x, TY, z), R(0, 360), L * 0.8f);
            Candle(new Vector3(x, (c ? BoundsOf(c).max.y : 2f) + 0.22f, z), 16f, 60f, 0.26f);
        }
        Put(DFO + "Props/SM_Prop_Scroll_Open_01", tTable, new Vector3(-HX - 5f, TY, -1f), 24, L * 1.2f);
        Put(DFA + "Props/SM_Prop_Skull_01", tTable, new Vector3(HX + 4.6f, TY, -2f), 115, L * 1.1f);
        Put(DFO + "Props/SM_Prop_Goblet_01", tTable, new Vector3(HX + 5f, TY, 12f), 0, L);
    }

    static void Table()
    {
        if (V == 'W') { TableWide(); return; }
        float TY = TableY;
        var top = GameObject.CreatePrimitive(PrimitiveType.Plane); top.name = "TableTop"; Object.DestroyImmediate(top.GetComponent<Collider>());
        top.transform.SetParent(tTable, false); top.transform.position = new Vector3(0, TY, 0); top.transform.localScale = new Vector3(16, 1, 12);
        top.GetComponent<MeshRenderer>().sharedMaterial = V == 'D' ? Lit(Pfx + "Table", Hex("15131F"), 0.5f) : Lit(Pfx + "Table", Hide ? Hex("1E100B") : Hex("2A1710"), 0.42f);
        // the frame: Synty oak beams round the board, hiding the terrain's edge
        const float bs = 2f, bl = 5.02f * bs;
        int nLong = 5, nShort = 3; float lenX = 2 * HX + 2.0f, lenZ = 2 * HZ + 2.0f;
        if (V == 'A') for (int i = 0; i < nLong; i++)
            foreach (int side in new[] { -1, 1 })
                Put(DFA + "Building/SM_Bld_Beam_02", tTable, new Vector3(-lenX / 2 + (i + 0.5f) * lenX / nLong, TY, side * (HZ + 0.45f)), 0, bs, true, false, lenX / (nLong * bl));
        if (V == 'A') for (int i = 0; i < nShort; i++)
            foreach (int side in new[] { -1, 1 })
                Put(DFA + "Building/SM_Bld_Beam_02", tTable, new Vector3(side * (HX + 0.45f), TY, -lenZ / 2 + (i + 0.5f) * lenZ / nShort), 90, bs, true, false, lenZ / (nShort * bl));
        // things a marshal leaves on a war table (life-size against the miniature land): candles, a skull, orders, a cup
        const float L = 7.5f;
        foreach (var (x, z, name) in new[] { (-25.5f, -15.2f, "SM_Prop_Candle_Stand_01"), (25.5f, -15.4f, "SM_Prop_Candle_Stand_01"), (-25.5f, 15.5f, "SM_Prop_Candle_Stand_01"), (25.8f, 15.2f, "SM_Prop_Candle_Stand_01") })
        {
            var c = Put(DFO + "Props/" + name, tTable, new Vector3(x, TY, z), R(0, 360), L);
            float topY = c ? BoundsOf(c).max.y : 5.5f;
            Candle(new Vector3(x, topY + 0.35f, z), 22f, 150f, 0.42f);
        }
        foreach (var (x, z, s) in new[] { (-23.6f, -16.6f, 0.75f), (-27.3f, -13.6f, 0.9f), (24f, -16.8f, 0.8f), (27.2f, -13.8f, 0.7f) })
        {
            var c = Put(DFA + "Props/" + Pick("SM_Prop_Candle_01", "SM_Prop_Candle_03", "SM_Prop_Candle_02"), tTable, new Vector3(x, TY, z), R(0, 360), L * s);
            float topY = c ? BoundsOf(c).max.y : 2f;
            Candle(new Vector3(x, topY + 0.22f, z), 12f, 40f, 0.26f);
        }
        if (Hide)   // daggers pin the corners of the hide
            foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
                Put(DFO + "Props/SM_Prop_Knife_01", tTable, new Vector3(sx * (HX - 0.5f), 0.34f, sz * (HZ - 0.5f)), sx * sz * 40f + 90f, L * 1.3f);
        Put(DFO + "Props/SM_Prop_Scroll_Open_01", tTable, new Vector3(-27.5f, TY, -5.5f), 24, L * 1.2f);
        Put(DFO + "Props/SM_Prop_Scroll_Open_02", tTable, new Vector3(27.2f, TY, 3.5f), -70, L * 1.2f);
        Put(DFO + "Props/SM_Prop_Book_Stack_02", tTable, new Vector3(27.6f, TY, -7f), 30, L);
        Put(DFA + "Props/SM_Prop_Skull_01", tTable, new Vector3(-26.8f, TY, 4.2f), 115, L * 1.1f);
        Put(DFO + "Props/SM_Prop_Goblet_01", tTable, new Vector3(-26.2f, TY, 9.5f), 0, L);
        Put(DFO + "Props/SM_Prop_Knife_01", tTable, new Vector3(9f, TY, -16.6f), 70, L * 1.4f);
        Put(DFO + "Props/SM_Prop_Treasure_01", tTable, new Vector3(-9f, TY, -16.4f), 15, L);
    }

    static void Candle(Vector3 pos, float range, float intensity, float r)
    {
        Ember(pos, Torch, r);
        PointLight(tLights, "Light_Candle", pos + Vector3.up * 0.6f, Hex("FFA24A"), range, intensity);
    }

    static GameObject Ember(Vector3 pos, Color c, float radius, float power = 6f)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = "Ember"; Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(tFx, false); go.transform.position = pos; go.transform.localScale = new Vector3(radius * 1.5f, radius * 2.4f, radius * 1.5f);
        var r = go.GetComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        r.sharedMaterial = Lit("World_Ember_" + ColorUtility.ToHtmlStringRGB(c), c, 0f, c, power);
        return go;
    }

    // ------------------------------------------------------------------ miniatures

    const float MS = 0.14f;   // base miniature scale: a 6 m wall module is 0.84 units tall

    static GameObject Mini(string path, float x, float z, float yaw = 0, float scale = MS, float sink = 0.02f, bool shadow = true, float tilt = 0)
    {
        return OneLod(Put(path, tMinis, new Vector3(x, GroundY(x, z) - sink, z), yaw, scale, shadow, false, 1f, tilt));
    }

    /// Miniatures lose their LOD groups: a scaled-down tree would otherwise drop to a card or be culled. Keeps the
    /// lowest real mesh (the level before the last, which is a card on Synty trees).
    static GameObject OneLod(GameObject go)
    {
        if (!go) return go;
        foreach (var lg in go.GetComponentsInChildren<LODGroup>())
        {
            var lods = lg.GetLODs(); if (lods.Length == 0) { Object.DestroyImmediate(lg); continue; }
            int keepI = lods.Length >= 3 ? lods.Length - 2 : 0;
            var keep = new HashSet<Renderer>(lods[keepI].renderers);
            var all = lg.GetComponentsInChildren<Renderer>();
            Object.DestroyImmediate(lg);
            foreach (var r in all) if (r && !keep.Contains(r)) Object.DestroyImmediate(r.gameObject == go ? (Object)r : r.gameObject);
            foreach (var r in keep) if (r) { r.enabled = true; r.gameObject.SetActive(true); }
        }
        return go;
    }

    static GameObject MiniH(string path, float x, float z, float height, float yaw = 0, float sink = 0.03f)
    {
        var go = OneLod(Put(path, tMinis, new Vector3(x, GroundY(x, z) - sink, z), yaw, 1f));
        FitHeight(go, height);
        return go;
    }

    static void Lamp(string name, float x, float z, float y, Color c, float range, float intensity, float ember = 0f)
    {
        var p = new Vector3(x, GroundY(x, z) + y, z);
        PointLight(tLights, "Light_" + name, p, c, range, intensity, ember > 0);
        if (ember > 0) Ember(p - Vector3.up * 0.15f, c, ember);
    }

    static void MiniTower(float x, float z, int levels, float s, bool cap = true)
    {
        float w = 5f * s; float y0 = GroundY(x, z) - 0.05f;
        (Vector3 off, float yaw)[] sides = { (new Vector3(0, 0, -w / 2), 0), (new Vector3(0, 0, w / 2), 180), (new Vector3(w / 2, 0, 0), 90), (new Vector3(-w / 2, 0, 0), -90) };
        foreach (var (off, yaw) in sides)
        {
            for (int l = 0; l < levels; l++)
                Put(DFO + "Buildings/" + (l == levels - 1 ? "SM_Bld_Wall_L_02" : Pick("SM_Bld_Wall_L_01", "SM_Bld_Wall_L_03")), tMinis, new Vector3(x, y0 + l * 6f * s, z) + off, yaw, s);
            Put(DFO + "Buildings/SM_Bld_Battlements_01", tMinis, new Vector3(x, y0 + levels * 6f * s - 0.6f * s, z) + off * 1.02f, yaw, s);
        }
        if (cap) Put(DFA + "Building/SM_Bld_Roof_Cap_Large_01", tMinis, new Vector3(x, y0 + levels * 6f * s - 0.2f * s, z), 0, w * 0.98f / 3.9f);
    }

    static void MiniWall(Vector2 a, Vector2 b, float s)
    {
        float len = (b - a).magnitude; float w = 5f * s; int count = Mathf.Max(1, Mathf.RoundToInt(len / w)); float stretch = len / (count * w);
        var dir = (b - a).normalized; float yaw = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;
        for (int i = 0; i < count; i++)
        {
            var c = a + dir * (i + 0.5f) * (len / count); float y0 = GroundY(c.x, c.y) - 0.08f;
            Put(DFO + "Buildings/" + Pick("SM_Bld_Wall_L_01", "SM_Bld_Wall_L_03", "SM_Bld_Wall_L_02"), tMinis, new Vector3(c.x, y0, c.y), yaw, s, true, false, stretch);
            Put(DFO + "Buildings/SM_Bld_Battlements_01", tMinis, new Vector3(c.x, y0 + 6f * s - 0.6f * s, c.y), yaw, s, true, false, stretch);
        }
    }

    static Prov P(string id) => Provs.First(p => p.id == id);

    /// The wide map's landmarks: a small kit per province, set SOUTH of the banner (toward the camera, lower on the
    /// screen) so the space above every banner stays clear for the UI's tag.
    static void Kit(Prov p)
    {
        Vector2 c = p.pos; float m = Ix(p.id) % 2 == 0 ? 1f : -1f;      // every other province is mirrored
        void M(string path, float dx, float dz, float yaw = 0, float scale = MS, float sink = 0.02f) { Mini(path, c.x + dx * m, c.y + dz, yaw * m, scale, sink); }
        void L(string n, float dx, float dz, float y, Color col, float range, float inten, float ember = 0f) { Lamp(n + "_" + p.id, c.x + dx * m, c.y + dz, y, col, range, inten, ember); }
        switch (p.look)
        {
            case "camp":
                M(DFO + "Props/SM_Prop_Tent_01", -2.7f, -1.5f, 15, 0.16f); M(DFO + "Props/SM_Prop_Tent_03", 2.7f, -1.4f, -30, 0.17f); M(DFO + "Props/SM_Prop_Tent_02", 0.4f, -2.9f, 200, 0.2f);
                M(DFA + "Props/SM_Prop_Barricade_02", -3.0f, -3.0f, 20, 0.2f); M(DFA + "Props/SM_Prop_Barricade_03", 3.1f, -2.9f, -20, 0.2f);
                L("Camp", 1.4f, -2.2f, 0.35f, Torch, 5f, 8f, 0.1f);
                break;
            case "graves":
                M(DFA + "Building/SM_Bld_Wall_Window_Tall_03", -2.7f, -1.3f, 0, 0.3f); M(DFA + "Building/SM_Bld_Wall_Window_Tall_03", -1.95f, -1.3f, 0, 0.3f); M(DFA + "Building/SM_Bld_Wall_Door_Ruin_02", -3.3f, -1.75f, 90, 0.34f);
                for (int i = 0; i < 9; i++) Mini(DFA + "Props/" + Pick("SM_Prop_Tomb_Stone_01", "SM_Prop_Tomb_Stone_02", "SM_Prop_Tomb_Stone_03", "SM_Prop_Tomb_Stone_04"), c.x + R(1.1f, 3.5f) * m, c.y + R(-3.3f, -0.7f), 180 + R(-20, 20), 0.3f, 0.02f, false, R(-8, 8));
                M(DFO + "Environment/SM_Env_Spirit_Pool_01", 2.3f, -2.0f, 0, 0.16f, 0f); L("Graves", 2.3f, -2.0f, 0.5f, Wight, 5f, 8f);
                break;
            case "fen":
                M(DFA + "Props/SM_Prop_Ritual_Circle_01", -2.5f, -2.2f, 0, 0.3f, 0.12f); L("Fen", -2.5f, -2.2f, 0.7f, Hexfire, 5.5f, 10f, 0.09f);
                MiniH(SWE + "SM_Bld_Shack_Swamp_01", c.x + 2.7f * m, c.y - 2.0f, 1.1f, 120 * m); M(SWP + "SM_Prop_Effigy_01", 1.5f, -3.1f, 180, 0.3f);
                break;
            case "shrine":
                M(DFO + "Props/SM_Prop_Shrine_01", -2.7f, -1.8f, 180, 0.17f); M(DFA + "Props/SM_Prop_Statue_02", 2.6f, -1.6f, 180, 0.4f); M(DFA + "Props/SM_Prop_Statue_01", 1.6f, -3.0f, 200, 0.4f);
                L("Shrine", -2.7f, -2.4f, 1.0f, Hexfire, 5.5f, 10f);
                break;
            case "tower":
                MiniTower(c.x - 2.8f * m, c.y - 1.6f, 3, 0.17f); M(DFO + "Props/SM_Prop_Ballista_01", 2.5f, -1.8f, 180, 0.3f); M(DFA + "Props/SM_Prop_Rack_Weapon_01", 1.5f, -3.0f, 180, 0.6f);
                L("Tower", -2.8f, -2.7f, 1.2f, p.pa == Domain.Frost ? Frost : Gold, 6f, 10f); L("TowerTop", -2.8f, -1.6f, 3.9f, p.pa == Domain.Frost ? Frost : TorchDeep, 5f, 8f, 0.12f);
                break;
            case "gate":
                M(DFO + "Buildings/SM_Bld_Wall_L_Gate_01", -3.1f, -1.7f, 180, 0.15f); M(DFO + "Props/SM_Prop_Brazier_02", 2.4f, -1.7f, 180, 0.24f); M(DFO + "Props/SM_Prop_Corpse_Spike_01", 1.5f, -3.0f, 0, 0.3f); M(DFO + "Props/SM_Prop_Head_Spike_02", 3.1f, -2.9f, 0, 0.3f);
                L("Gate", -3.1f, -2.5f, 0.8f, Wight, 5.5f, 11f); L("GateBrazier", 2.4f, -1.7f, 0.75f, Wight, 4.5f, 8f, 0.1f);
                break;
            case "ford":
                M(DFO + "Props/SM_Prop_Crystal_01", -2.5f, -2.0f, 20, 0.75f, 0.05f); M(DFO + "Props/SM_Prop_Crystal_02", -3.1f, -2.7f, 80, 0.7f, 0.05f); L("Ford", -2.6f, -2.3f, 0.8f, Blood, 6f, 12f);
                M(DFO + "Props/SM_Prop_Corpse_Spike_01", 2.2f, -1.4f, 30, 0.3f); M(DFO + "Props/SM_Prop_Corpse_Spike_02", 3.0f, -2.2f, 100, 0.3f); M(DFO + "Props/SM_Prop_Head_Spike_01", 1.6f, -2.9f, 0, 0.3f); M(DFO + "Props/SM_Prop_Barricade_02", 2.6f, -3.3f, 20, 0.28f);
                break;
            case "forge":
                M(DFO + "Props/SM_Prop_Brazier_01", -2.7f, -1.9f, 180, 0.3f); L("Forge", -2.7f, -1.9f, 1.0f, Hex("FF6A2B"), 7f, 18f, 0.2f);
                M(DFA + "Building/SM_Bld_Ruin_02", 2.6f, -1.6f, 30, 0.26f); M(DFO + "Environment/SM_Env_Ruin_03", 1.6f, -3.1f, 200, 0.24f);
                break;
            case "pyre":
                M(DFA + "Props/SM_Prop_Pyre_01", -2.7f, -2.0f, 0, 0.2f); L("Pyre", -2.7f, -2.0f, 0.45f, Torch, 4.5f, 7f, 0.1f);
                M(DFA + "Props/SM_Prop_Pyre_Stake_01", 2.4f, -1.6f, 160, 0.3f); M(DFA + "Props/SM_Prop_Pyre_Stake_01_Burnt_01", 1.5f, -3.0f, 200, 0.3f);
                break;
            case "abbey":
                M(DFA + "Building/SM_Bld_Wall_Window_Huge_01", -2.7f, -1.3f, 180, 0.3f); M(DFA + "Building/SM_Bld_Wall_Window_Tall_03", -3.7f, -1.9f, 90, 0.28f); M(DFA + "Building/SM_Bld_Wall_Window_Tall_03", -1.7f, -1.9f, 90, 0.28f);
                M(DFO + "Props/SM_Prop_Shrine_01", 2.6f, -1.8f, 180, 0.16f); L("Abbey", -2.7f, -2.3f, 1.2f, Gold, 6f, 14f);
                break;
            case "seat":
                MiniTower(c.x - 2.9f * m, c.y - 1.5f, 2, 0.17f); MiniTower(c.x + 2.9f * m, c.y - 1.5f, 2, 0.17f);
                M(DFO + "Props/SM_Prop_Throne_01", 0f, -3.1f, 180, 0.45f); L("Seat", 0f, -2.6f, 1.0f, Blood, 6f, 12f); L("SeatFire", -2.9f, -1.5f, 2.6f, TorchDeep, 5f, 8f, 0.12f);
                break;
            case "keep":
                // the Pale Keep stands behind its banner at the top of the map: gatehouse, curtain wall, towers, the great keep
                float ks = 0.2f, wz = c.y + 2.1f;
                var gate = Put(DFO + "Buildings/SM_Bld_Wall_L_Gate_02", tMinis, new Vector3(c.x, GroundY(c.x, wz) - 0.06f, wz), 180, ks);
                float gh = gate ? BoundsOf(gate).extents.x : 1.5f;
                MiniTower(c.x - gh - 0.55f, wz + 0.4f, 3, ks); MiniTower(c.x + gh + 0.55f, wz + 0.4f, 3, ks);
                MiniWall(new Vector2(c.x - gh - 3.2f, wz), new Vector2(c.x - gh - 1.1f, wz), ks); MiniWall(new Vector2(c.x + gh + 1.1f, wz), new Vector2(c.x + gh + 3.2f, wz), ks);
                MiniTower(c.x, wz + 1.9f, 4, 0.3f); MiniTower(c.x - 2.3f, wz + 1.7f, 3, 0.22f); MiniTower(c.x + 2.3f, wz + 1.7f, 3, 0.22f);
                Lamp("KeepThroat", c.x, wz + 0.3f, 0.7f, Wight, 5f, 12f); Lamp("KeepCrown", c.x, wz + 1.5f, 5.8f, Wight, 9f, 26f, 0.3f); Lamp("KeepFace", c.x, wz - 1.4f, 2.4f, WightDeep, 8f, 12f);
                break;
        }
    }

    static void LandmarksWide()
    {
        foreach (var p in Provs) { Kit(p); keepOut.Add(new Vector3(p.pos.x, p.pos.y - 1.6f, 3.6f)); }
        keepOut.Add(new Vector3(P("pale_keep").pos.x, P("pale_keep").pos.y + 3f, 4.5f));
        foreach (var pk in Peaks)
        {
            int n = Mathf.RoundToInt(pk.z * 1.3f);
            for (int i = 0; i < n; i++)
            {
                float a = R(0, Mathf.PI * 2), rr = R(0, pk.z * 0.55f); float x = pk.x + Mathf.Cos(a) * rr, z = pk.y + Mathf.Sin(a) * rr;
                if (Mathf.Abs(x) > HX - 0.9f || Mathf.Abs(z) > HZ - 0.9f || BannerD(x, z) < 3.0f) continue;
                var go = Put(DFA + "Environment/" + Pick("SM_Env_Rock_Cliff_04", "SM_Env_Rock_Cliff_05", "SM_Env_Rock_Cliff_01", "SM_Env_Rock_Cliff_06"), tMinis, new Vector3(x, GroundY(x, z) - 0.25f, z), R(0, 360), 1f);
                FitHeight(go, R(0.9f, 1.8f) * Mathf.Lerp(0.7f, 1.2f, pk.w / 2.3f));
            }
        }
    }

    static void Landmarks()
    {
        if (V == 'W') { LandmarksWide(); return; }
        Vector2 c;

        // ---- Gallowgate (start, Muster): our war camp. Tents, palisade, a gallows, cookfires.
        c = P("gallowgate").pos;
        Mini(DFO + "Props/SM_Prop_Tent_01", c.x - 0.6f, c.y + 2.6f, 15, 0.16f);
        Mini(DFO + "Props/SM_Prop_Tent_03", c.x + 1.9f, c.y + 2.1f, -30, 0.17f);
        Mini(DFO + "Props/SM_Prop_Tent_02", c.x - 2.4f, c.y + 1.2f, 200, 0.2f);
        Mini(DFO + "Props/SM_Prop_Tent_02", c.x + 2.7f, c.y + 0.3f, 140, 0.2f);
        Mini(DFA + "Props/SM_Prop_Gallows_01", c.x - 2.6f, c.y - 1.2f, 30, 0.17f);
        foreach (float a in new[] { 200f, 235f, 270f, 305f, 340f })
            Mini(DFA + "Props/" + Pick("SM_Prop_Barricade_02", "SM_Prop_Barricade_03", "SM_Prop_Barricade_04"), c.x + Mathf.Cos(a * Mathf.Deg2Rad) * 3.3f, c.y + Mathf.Sin(a * Mathf.Deg2Rad) * 2.6f, 90 - a, 0.2f);
        Mini(DFA + "Props/SM_Prop_Flag_Dark_01", c.x - 1.6f, c.y + 1.9f, 180, 0.3f);
        Mini(DFA + "Props/SM_Prop_Flag_Dark_01", c.x + 0.9f, c.y + 1.5f, 180, 0.3f);
        Lamp("Camp", c.x + 0.6f, c.y + 1.4f, 0.35f, Torch, 5.5f, 9f, 0.10f);
        Lamp("Camp2", c.x - 1.7f, c.y + 0.6f, 0.3f, TorchDeep, 4f, 5f, 0.07f);
        keepOut.Add(new Vector3(c.x, c.y + 0.8f, 3.6f));

        // ---- Cold Harrow (Crypt): the grave-field. Crypts, stones in files, cemetery gates, wightfire.
        c = P("cold_harrow").pos;
        Mini(DFA + "Building/SM_Bld_Ruin_02", c.x - 1.6f, c.y + 2.4f, 150, 0.24f);            // the lych-house ruins, as on the battlefield
        Mini(DFA + "Building/SM_Bld_Wall_Door_Ruin_02", c.x + 1.5f, c.y + 2.9f, 10, 0.34f);
        Mini(DFA + "Building/SM_Bld_Wall_Ruin_02", c.x + 2.35f, c.y + 2.5f, 100, 0.34f);
        Mini(DFA + "Props/SM_Prop_Tomb_01", c.x + 1.7f, c.y + 2.1f, 200, 0.3f);
        Mini(DFA + "Building/SM_Bld_Wall_Window_Tall_03", c.x - 0.6f, c.y + 3.3f, 0, 0.3f);      // the lych-house gable with its tall windows, as on the battlefield
        Mini(DFA + "Building/SM_Bld_Wall_Window_Tall_03", c.x + 0.15f, c.y + 3.3f, 0, 0.3f);
        Mini(DFA + "Building/SM_Bld_Wall_Window_Tall_02", c.x - 1.0f, c.y + 2.9f, 90, 0.3f);
        Mini(DFA + "Building/SM_Bld_Gates_Cemetary_01", c.x, c.y - 1.9f, 0, 0.28f);
        for (int i = 0; i < 22; i++)
        {
            float gx = c.x + R(-3.2f, 3.2f), gz = c.y + R(-1.2f, 3.4f);
            if (Vector2.Distance(new Vector2(gx, gz), c) < 1.5f) continue;
            Mini(DFA + "Props/" + Pick("SM_Prop_Tomb_Stone_01", "SM_Prop_Tomb_Stone_02", "SM_Prop_Tomb_Stone_03", "SM_Prop_Tomb_Stone_04"), gx, gz, 180 + R(-20, 20), 0.3f, 0.02f, false, R(-8, 8));
        }
        Mini(DFO + "Environment/SM_Env_Spirit_Pool_01", c.x + 0.2f, c.y + 2.2f, 0, 0.16f, 0.0f, false);
        Lamp("Harrow", c.x + 0.2f, c.y + 2.2f, 0.5f, Wight, 5.5f, 9f);
        keepOut.Add(new Vector3(c.x, c.y + 1.2f, 3.6f));

        // ---- Blackfen (Shrine): the drowned shrine. Ritual circle on the shore, a shack, violet light on black water.
        c = P("blackfen").pos;
        Mini(DFA + "Props/SM_Prop_Ritual_Circle_01", c.x + 1.2f, c.y + 2.3f, 0, 0.3f, 0.12f);
        Lamp("Fen", c.x + 1.2f, c.y + 2.3f, 0.7f, Hexfire, 6f, 12f, 0.09f);
        MiniH(SWE + "SM_Bld_Shack_Swamp_01", c.x - 2.6f, c.y + 1.6f, 1.1f, 120);
        Mini(SWP + "SM_Prop_Effigy_01", c.x - 1.3f, c.y + 2.0f, 180, 0.3f);
        Mini(SWP + "SM_Prop_Effigy_02", c.x + 2.9f, c.y + 1.2f, 200, 0.3f);
        if (Lake.Length > 1)
        {
            Lamp("FenLake", Lake[0].x + 0.4f, Lake[0].y + 0.4f, 0.6f, Hexfire, Hide ? 4.5f : 6.5f, Hide ? 3f : 8f);
            Lamp("FenLake2", Lake[1].x, Lake[1].y, 0.5f, Wight, Hide ? 3f : 4f, Hide ? 1.5f : 4f);
        }
        keepOut.Add(new Vector3(c.x, c.y + 1.2f, 3.2f));

        // ---- Redwater Ford (Muster): the killing ground at the crossing. Spiked dead, barricades, blood crystal.
        c = P("redwater").pos;
        foreach (var (dx, dz) in new[] { (-2.2f, 1.6f), (-1.4f, 2.4f), (-0.3f, 2.7f), (1.0f, 2.5f), (2.0f, 1.8f), (2.6f, 0.6f) })
            Mini(DFO + "Props/" + Pick("SM_Prop_Corpse_Spike_01", "SM_Prop_Corpse_Spike_02", "SM_Prop_Corpse_Spike_03", "SM_Prop_Head_Spike_01"), c.x + dx, c.y + dz, R(0, 360), 0.3f, 0.02f, true, R(-6, 6));
        Mini(DFO + "Props/SM_Prop_Barricade_02", c.x - 2.6f, c.y - 0.6f, 60, 0.3f);
        Mini(DFO + "Props/SM_Prop_Barricade_01", c.x + 2.5f, c.y - 1.2f, -50, 0.3f);
        Mini(DFO + "Props/SM_Prop_Crystal_01", c.x + 0.4f, c.y + 1.9f, 20, 0.75f, 0.05f);
        Mini(DFO + "Props/SM_Prop_Crystal_02", c.x - 0.5f, c.y + 2.0f, 80, 0.7f, 0.05f, true, 14);
        Mini(DFO + "Props/SM_Prop_Tent_03", c.x + 1.7f, c.y + 3.3f, 20, 0.14f);
        Lamp("Redwater", c.x, c.y + 1.9f, 0.8f, Blood, 6.5f, 14f);
        keepOut.Add(new Vector3(c.x, c.y + 1.2f, 3.4f));

        // ---- Cinderwick (Forge): the burning forge-town. A great brazier, ruins, pyres, ember light.
        c = P("cinderwick").pos;
        Mini(DFO + "Props/SM_Prop_Brazier_01", c.x + 0.3f, c.y + 2.5f, 180, 0.32f);
        Lamp("Forge", c.x + 0.3f, c.y + 2.5f, 1.0f, Hex("FF6A2B"), 8f, 22f, 0.22f);
        Mini(DFA + "Building/SM_Bld_Ruin_02", c.x - 2.3f, c.y + 1.8f, 30, 0.26f);
        Mini(DFO + "Environment/SM_Env_Ruin_03", c.x + 2.6f, c.y + 1.6f, 200, 0.26f);
        Mini(DFA + "Building/SM_Bld_Ruin_01", c.x + 1.9f, c.y + 3.6f, 170, 0.26f);
        Mini(DFA + "Props/SM_Prop_Pyre_01", c.x - 2.9f, c.y - 0.6f, 0, 0.2f);
        Mini(DFA + "Props/SM_Prop_Pyre_02", c.x + 3.0f, c.y - 0.4f, 0, 0.26f);
        Lamp("Pyre1", c.x - 2.9f, c.y - 0.6f, 0.45f, Torch, 4f, 6f, 0.1f);
        Lamp("Pyre2", c.x + 3.0f, c.y - 0.4f, 0.45f, TorchDeep, 4f, 6f, 0.1f);
        keepOut.Add(new Vector3(c.x, c.y + 1.4f, 3.8f));

        // ---- Rimewatch (Armoury): the frozen watch under the peaks. A tower-armoury, weapon racks, ballistae.
        c = P("rimewatch").pos;
        MiniTower(c.x - 0.2f, c.y + 2.5f, 3, 0.2f);
        MiniWall(new Vector2(c.x - 2.9f, c.y + 2.4f), new Vector2(c.x - 0.75f, c.y + 2.4f), 0.2f);
        MiniWall(new Vector2(c.x + 0.35f, c.y + 2.4f), new Vector2(c.x + 2.5f, c.y + 2.4f), 0.2f);
        Mini(DFO + "Props/SM_Prop_Ballista_01", c.x - 2.2f, c.y + 0.9f, 200, 0.3f);
        Mini(DFO + "Props/SM_Prop_Ballista_01", c.x + 2.3f, c.y + 0.8f, 160, 0.3f);
        Mini(DFA + "Props/SM_Prop_Rack_Weapon_01", c.x + 1.5f, c.y + 1.6f, 180, 0.6f);
        Lamp("Rime", c.x - 0.2f, c.y + 1.6f, 1.2f, Frost, 7f, 12f);
        Lamp("RimeTop", c.x - 0.2f, c.y + 2.5f, 4.4f, Frost, 5f, 9f, 0.12f);
        keepOut.Add(new Vector3(c.x, c.y + 1.6f, 3.6f));

        // ---- Vesper Abbey (Shrine): a roofless abbey of tall windows round a great shrine. Gold light.
        c = P("vesper_abbey").pos;
        Mini(DFO + "Props/SM_Prop_Shrine_01", c.x + 0.2f, c.y + 3.0f, 180, 0.2f);
        foreach (int side in new[] { -1, 1 })
            for (int i = 0; i < 3; i++)
                Mini(DFA + "Building/SM_Bld_Wall_Window_Tall_03", c.x + 0.2f + side * 1.6f, c.y + 1.5f + i * 0.7f, side > 0 ? -90 : 90, 0.28f);
        Mini(DFA + "Building/SM_Bld_Wall_Window_Huge_01", c.x + 0.2f, c.y + 3.9f, 180, 0.3f);
        Mini(DFA + "Props/SM_Prop_Statue_02", c.x - 2.9f, c.y + 0.3f, 120, 0.4f);
        Mini(DFA + "Props/SM_Prop_Statue_01", c.x + 3.2f, c.y + 0.3f, 240, 0.4f);
        Lamp("Abbey", c.x + 0.2f, c.y + 2.6f, 1.2f, Gold, 7f, 16f);
        Lamp("AbbeyCrystal", c.x + 0.2f, c.y + 3.0f, 1.0f, Blood, 2.5f, 4f);
        keepOut.Add(new Vector3(c.x, c.y + 2.0f, 3.8f));

        // ---- The Pale Keep (stronghold): gatehouse, curtain wall, flanking towers and the great keep behind. Wightfire.
        c = P("pale_keep").pos;
        float ks = 0.2f; float wz = c.y + 2.6f;
        var gate = Put(DFO + "Buildings/SM_Bld_Wall_L_Gate_02", tMinis, new Vector3(c.x, GroundY(c.x, wz) - 0.06f, wz), 180, ks);
        float gh = gate ? BoundsOf(gate).extents.x : 1.5f;
        MiniTower(c.x - gh - 0.55f, wz + 0.4f, 3, ks); MiniTower(c.x + gh + 0.55f, wz + 0.4f, 3, ks);
        MiniWall(new Vector2(c.x - gh - 4.2f, wz), new Vector2(c.x - gh - 1.1f, wz), ks);
        MiniWall(new Vector2(c.x + gh + 1.1f, wz), new Vector2(c.x + gh + 4.2f, wz), ks);
        MiniTower(c.x - gh - 4.6f, wz + 0.2f, 2, ks); MiniTower(c.x + gh + 4.6f, wz + 0.2f, 2, ks);
        MiniTower(c.x, wz + 2.6f, 4, 0.34f);                                   // the great keep: the tallest thing on the map
        MiniTower(c.x - 2.4f, wz + 2.2f, 3, 0.24f); MiniTower(c.x + 2.5f, wz + 2.3f, 3, 0.24f);
        foreach (int side in new[] { -1, 1 })
        {
            Mini(DFO + "Props/SM_Prop_Brazier_02", c.x + side * 1.1f, wz - 0.9f, 180, 0.24f);
            Lamp("KeepBrazier", c.x + side * 1.1f, wz - 0.9f, 0.75f, Wight, 4.5f, 8f, 0.1f);
            Put(DFO + "Props/SM_Prop_Banner_05", tMinis, new Vector3(c.x + side * (gh + 0.55f), GroundY(c.x, wz) + 1.3f, wz - 0.48f), 180, 0.34f, false);
        }
        Lamp("KeepThroat", c.x, wz + 0.3f, 0.7f, Wight, 5f, 12f);
        Lamp("KeepCrown", c.x, wz + 2.0f, 6.6f, Wight, 9f, 26f, 0.3f);
        Lamp("KeepFace", c.x, wz - 1.6f, 2.6f, WightDeep, 8f, 12f);
        keepOut.Add(new Vector3(c.x, wz + 0.8f, 6.2f));
        foreach (var (dx, dz) in new[] { (-3.4f, -0.6f), (3.6f, -0.4f), (-4.6f, 1.0f), (4.8f, 1.2f) })
            Mini(DFO + "Props/" + Pick("SM_Prop_Corpse_Spike_01", "SM_Prop_Head_Spike_02"), c.x + dx, c.y + dz, R(0, 360), 0.3f);

        if (V == 'C') WorldKit.Wightlight(tFx, new Vector3(c.x, 6.5f, wz + 2.6f), 2.6f, 44f);     // the beacon: this map looks straight at it

        // ---- D: a beam bridges the wightfire wherever a road crosses between two slabs, lit green from below
        if (V == 'D')
            foreach (var road in roads)
            {
                Vector2 best = road[0]; float be = 1e9f; int bi = 0;
                for (int i = 0; i < road.Length; i++) { float e = EdgeE(road[i].x, road[i].y); if (e < be) { be = e; best = road[i]; bi = i; } }
                var dir = (road[Mathf.Min(bi + 1, road.Length - 1)] - road[Mathf.Max(bi - 1, 0)]).normalized;
                float y = Mathf.Min(GroundY(best.x + dir.x * 0.9f, best.y + dir.y * 0.9f), GroundY(best.x - dir.x * 0.9f, best.y - dir.y * 0.9f));
                Put(DFA + "Building/SM_Bld_Beam_02", tMinis, new Vector3(best.x, y - 0.1f, best.y), Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg, 0.42f);
                PointLight(tLights, "Light_Wight_Channel", new Vector3(best.x, 0.55f, best.y), Wight, 4.5f, 6f, false);
            }

        // ---- the ford and the bridges: stepping stones where the roads cross the river
        var river = River.Length > 1 ? Smooth(River, 8) : new Vector2[0];
        if (river.Length > 1) foreach (var road in roads)
            for (int i = 0; i + 1 < road.Length; i++)
            {
                var m = (road[i] + road[i + 1]) * 0.5f;
                if (PolyDist(m, river) < 0.35f)
                    Put(DFO + "Environment/" + Pick("SM_Env_Path_Tiles_01", "SM_Env_Path_Tiles_02"), tMinis, new Vector3(m.x, WaterY - 0.02f, m.y), R(0, 360), 0.28f, false);
            }

        // ---- peaks: Synty cliffs standing on the painted mountains
        foreach (var pk in Peaks)
        {
            int n = Mathf.RoundToInt(pk.z * 1.3f);
            for (int i = 0; i < n; i++)
            {
                float a = R(0, Mathf.PI * 2), rr = R(0, pk.z * 0.55f); float x = pk.x + Mathf.Cos(a) * rr, z = pk.y + Mathf.Sin(a) * rr;
                if (V == 'D' && EdgeE(x, z) < 0.9f) continue;
                if (Mathf.Abs(x) > HX - 0.9f || Mathf.Abs(z) > HZ - 0.9f || BannerD(x, z) < 3.0f || keepOut.Any(k => Vector2.Distance(new Vector2(x, z), new Vector2(k.x, k.y)) < k.z * 0.8f)) continue;
                var go = Put(DFA + "Environment/" + Pick("SM_Env_Rock_Cliff_04", "SM_Env_Rock_Cliff_05", "SM_Env_Rock_Cliff_01", "SM_Env_Rock_Cliff_06"), tMinis, new Vector3(x, GroundY(x, z) - 0.25f, z), R(0, 360), 1f);
                FitHeight(go, R(0.9f, 1.9f) * Mathf.Lerp(0.7f, 1.2f, pk.w / 2.3f));
            }
        }
    }

    // ------------------------------------------------------------------ scatter: woods, rocks, dead trees by biome

    static readonly string[] GreenTrees = { SWE + "SM_Env_Tree_Swamp_03", SWE + "SM_Env_Tree_Swamp_04", SWE + "SM_Env_Tree_Swamp_04", SWE + "SM_Env_Tree_Mangrove_01", SWE + "SM_Env_Tree_Mangrove_02", SWE + "SM_Env_Tree_Mangrove_03" };
    static readonly string[] DeadTrees = { DFA + "Environment/SM_Env_Tree_Dead_02", DFA + "Environment/SM_Env_Tree_Dead_04", DFO + "Environment/SM_Env_Tree_Dead_01", DFO + "Environment/SM_Env_Tree_Dead_02", DFA + "Environment/SM_Env_Tree_Dead_03" };

    static void Scatter()
    {
        int placed = 0, tries = 0; var spots = new List<Vector2>();
        int want = V == 'W' ? 90 : Hide ? 55 : V == 'D' ? 80 : 120;
        while (placed < want && tries++ < 9000)
        {
            float x = R(-HX + 1f, HX - 1f), z = R(-HZ + 1f, HZ - 1f); var p = new Vector2(x, z);
            if (BannerD(x, z) < 2.0f || Field(roadField, x, z) < 0.45f || Field(riverField, x, z) < 0.8f || PeakH(x, z) > 0.7f) continue;
            if (keepOut.Any(k => Vector2.Distance(p, new Vector2(k.x, k.y)) < k.z) || spots.Any(s => Vector2.Distance(s, p) < 0.75f)) continue;
            Nearest(x, z, out int i1, out _, out _, out _); var pr = Provs[i1];
            float lake = LakeD(x, z);
            // woods clump: noise decides where the trees stand
            float wood = N(x, z, 0.55f, 70, 20);
            float density; bool green;
            if (V == 'W')
            {
                // woods by the land's first Domain: fen and graves are wooded, frost and blood lands are bare
                switch (pr.pa)
                {
                    case Domain.Hex: density = 0.8f; green = true; break;
                    case Domain.Bone: density = wood > 0.5f ? 0.6f : 0.08f; green = rng.NextDouble() < 0.6; break;
                    case Domain.Frost: density = 0.18f; green = false; break;
                    case Domain.Blood: density = 0.14f; green = false; break;
                    default: density = wood > 0.5f ? 0.45f : 0.05f; green = rng.NextDouble() < 0.6; break;
                }
            }
            else switch (pr.id)
            {
                case "blackfen": density = 0.95f; green = true; break;
                case "gallowgate": density = wood > 0.5f ? 0.7f : 0.08f; green = true; break;
                case "cold_harrow": density = wood > 0.48f ? 0.65f : 0.1f; green = rng.NextDouble() < 0.6; break;
                case "vesper_abbey": density = wood > 0.5f ? 0.6f : 0.06f; green = rng.NextDouble() < 0.7; break;
                case "redwater": density = wood > 0.55f ? 0.4f : 0.06f; green = false; break;
                case "cinderwick": density = 0.3f; green = false; break;
                case "rimewatch": density = 0.22f; green = false; break;
                default: density = 0.35f; green = false; break;
            }
            if (lake < 0.2f && (pr.id != "blackfen" || Hide)) continue;
            if (V == 'D' && EdgeE(x, z) < 0.8f) continue;
            if (lake < -0.9f) continue;
            if (rng.NextDouble() > density) continue;
            string path = green ? Pick(GreenTrees) : Pick(DeadTrees);
            var go = OneLod(Put(path, tMinis, new Vector3(x, (lake < 0.1f ? WaterY : GroundY(x, z)) - 0.06f, z), R(0, 360), 1f));
            FitHeight(go, green ? R(1.3f, 2.0f) : R(0.9f, 1.5f));
            spots.Add(p); placed++;
        }
        notes.Add("trees placed: " + placed);
        // rocks and lily pads
        for (int i = 0; i < 46; i++)
        {
            float x = R(-HX + 1f, HX - 1f), z = R(-HZ + 1f, HZ - 1f);
            if (BannerD(x, z) < 1.8f || Field(roadField, x, z) < 0.3f || Field(riverField, x, z) < 0.6f || LakeD(x, z) < 0.2f) continue;
            if (V == 'D' && EdgeE(x, z) < 0.8f) continue;
            Mini(DFA + "Environment/" + Pick("SM_Env_Rock_01", "SM_Env_Rock_02", "SM_Env_Rock_03", "SM_Env_Rocks_Small_01"), x, z, R(0, 360), R(0.22f, 0.4f), 0.03f, false);
        }
        for (int i = 0; i < 14 && Lake.Length > 0 && !Hide; i++)
        {
            var c = Lake[rng.Next(Lake.Length)]; float a = R(0, Mathf.PI * 2), rr = R(0, c.z * 0.8f); float x = c.x + Mathf.Cos(a) * rr, z = c.y + Mathf.Sin(a) * rr;
            if (LakeD(x, z) > -0.3f) continue;
            OneLod(Put(SWE + Pick("SM_Env_LillyPads_02", "SM_Env_LillyPads_03", "SM_Env_LillyPads_04", "SM_Env_Swamp_Scum_03"), tMinis, new Vector3(x, WaterY + 0.01f, z), R(0, 360), R(0.28f, 0.4f), false));
        }
    }

    // ------------------------------------------------------------------ provinces: banner anchors

    /// One mesh per province, draped on the map: its whole territory. u = distance from the border (0 at the border,
    /// 1 at 1.6 units in), so one gradient texture gives a bright border band and a soft fill.
    static Mesh[] Territories()
    {
        const float st = 0.25f; int n = Provs.Length; float lift = Hide ? 0.012f : 0.035f;
        var vs = new List<Vector3>[n]; var us = new List<Vector2>[n]; var ts = new List<int>[n];
        for (int i = 0; i < n; i++) { vs[i] = new List<Vector3>(); us[i] = new List<Vector2>(); ts[i] = new List<int>(); }
        var cpx = new float[4]; var cpz = new float[4]; var ce = new float[4]; var ch = new float[4]; var cj = new int[4];
        for (float z = -HZ; z < HZ - 0.001f; z += st)
            for (float x = -HX; x < HX - 0.001f; x += st)
            {
                float cx = x + st / 2, cz = z + st / 2;
                if ((V == 'A' || V == 'C') && (Field(riverField, cx, cz) < 0.42f || LakeD(cx, cz) < 0f)) continue;   // water stays water
                if (V == 'D' && Height(cx, cz) < 0.3f) continue;                                                  // so does the wightfire
                // a cell goes to every province that owns one of its corners; a corner the province does not own gets
                // u = 0, where the gradient is clear, so the edge of the tint is a smooth line and not a staircase
                for (int k = 0; k < 4; k++)
                {
                    cpx[k] = x + (k % 2) * st; cpz[k] = z + (k / 2) * st;
                    Nearest(cpx[k], cpz[k], out cj[k], out _, out float d1, out float d2); ce[k] = Mathf.Clamp01((d2 - d1) / 1.6f); ch[k] = Height(cpx[k], cpz[k]) + lift;
                }
                for (int k = 0; k < 4; k++)
                {
                    int pi = cj[k]; bool seen = false; for (int q = 0; q < k; q++) if (cj[q] == pi) seen = true;
                    if (seen) continue;
                    int b = vs[pi].Count;
                    for (int q = 0; q < 4; q++) { vs[pi].Add(new Vector3(cpx[q], ch[q], cpz[q])); us[pi].Add(new Vector2(cj[q] == pi ? ce[q] : 0f, 0.5f)); }
                    ts[pi].AddRange(new[] { b, b + 2, b + 1, b + 1, b + 2, b + 3 });
                }
            }
        var meshes = new Mesh[n];
        for (int i = 0; i < n; i++)
        {
            var m = new Mesh { indexFormat = IndexFormat.UInt32 }; m.SetVertices(vs[i]); m.SetUVs(0, us[i]); m.SetTriangles(ts[i], 0); m.RecalculateNormals(); m.RecalculateBounds();
            meshes[i] = SaveMesh(Pfx + "Territory_" + Provs[i].id, m);
        }
        return meshes;
    }

    /// The territory gradient: alpha along u. Ours: a bright ember band on the border and a warm wash inside.
    /// Theirs: only a faint green line, so held land is the thing that stands out.
    static Material TerritoryMat(bool ours)
    {
        var tex = new Texture2D(64, 4, TextureFormat.RGBA32, false);
        for (int x = 0; x < 64; x++)
        {
            float u = x / 63f;
            float a = SS(0f, 0.045f, u) * (ours ? Mathf.Lerp(0.95f, 0.22f, SS(0.09f, 0.24f, u)) : 0.26f * (1f - SS(0.06f, 0.15f, u)));
            for (int y = 0; y < 4; y++) tex.SetPixel(x, y, new Color(1, 1, 1, a));
        }
        tex.Apply();
        var saved = SaveTexture(ours ? "World_Territory_Ours_Grad" : "World_Territory_Theirs_Grad", tex, true, true, 64);
        return ours ? Glow("World_Territory_Ours", new Color(1f, 0.44f, 0.07f, 1f), 1.2f, false, saved) : Glow("World_Territory_Theirs", new Color(Wight.r, Wight.g, Wight.b, 1f), 0.8f, false, saved);
    }

    static ProvinceAnchor[] Banners()
    {
        var terr = Territories(); Material terrOurs = TerritoryMat(true), terrTheirs = TerritoryMat(false);
        var ring = SaveMesh("Harrowmark_SealRing", RingMesh(1.08f, 1.24f, 72));
        var disc = SaveMesh("Harrowmark_SealDisc", RingMesh(0.66f, 0.74f, 48));
        var sel = SaveMesh("Harrowmark_SelectRing", RingMesh(1.44f, 1.62f, 72));
        var ours = Glow("Harrowmark_Seal_Ours", Hex("FF8A24").WithA(0.9f), 2.2f, true);
        var theirs = Glow("Harrowmark_Seal_Theirs", Wight.WithA(0.9f), 1.5f, true);
        var theirsCinder = Glow("Harrowmark_Seal_Cinder", Hex("E0203A").WithA(0.9f), 1.8f, true);      // the Cinder Host's seal is blood red
        var terrCinder = Glow("World_Territory_Cinder", new Color(0.88f, 0.12f, 0.22f, 1f), 0.9f, false, AssetDatabase.LoadAssetAtPath<Texture2D>(GenDir + "World_Territory_Theirs_Grad.png"));
        var selMat = Glow("Harrowmark_Seal_Selected", Hex("FFF2C0").WithA(1f), 3.2f, true);
        var list = new List<ProvinceAnchor>();
        foreach (var p in Provs)
        {
            float s = p.stronghold ? 0.82f : 0.62f;
            float PlazaY = GroundY(p.pos.x, p.pos.y) + 0.004f;      // the banner stands on whatever this map's ground is here
            var go = new GameObject("Province_" + p.id); go.transform.SetParent(tBanners, false);
            go.transform.position = new Vector3(p.pos.x, PlazaY, p.pos.y);
            var a = go.AddComponent<ProvinceAnchor>();
            a.id = p.id; a.displayName = p.name; a.domain = p.domain; a.faction = p.faction; a.site = p.site; a.neighbours = p.neighbours.ToArray();
            bool cinder = p.faction == CH;
            a.kind = p.two ? p.kind : p.start ? "Home" : p.stronghold ? "Boss" : "Treasure"; a.pointsA = p.two ? p.pa : p.domain; a.pointsB = p.two ? p.pb : p.domain;
            a.isStronghold = p.stronghold; a.isStart = p.start; a.battle = p.two ? "Hold" : Marches.ContainsKey(p.id) ? "March" : "Hold"; a.battleScene = p.two ? p.scene : Marches.TryGetValue(p.id, out var marchScene) ? marchScene : HoldScene;
            var pick = go.AddComponent<SphereCollider>(); pick.isTrigger = true; pick.radius = 1.7f; pick.center = new Vector3(0, 1.0f, 0);

            // the pole, and both cloths on it: ours crimson, theirs the Court's pale gold-trimmed white
            var pole = Put(DFA + "Props/SM_Prop_Flag_Pole_01", go.transform, new Vector3(p.pos.x, PlazaY, p.pos.y), 0, s, true, false, 1f, 0f, false);
            var oursCloth = Put(DFA + "Props/" + (p.two ? "SM_Prop_Flag_Hero_02" : "SM_Prop_Flag_Dark_02"), go.transform, new Vector3(p.pos.x, PlazaY + 2.35f * s, p.pos.y - 0.22f * s), 180, s, true, false, 1f, 0f, false);
            var theirsCloth = Put(DFA + "Props/" + (cinder ? "SM_Prop_Flag_Dark_02" : "SM_Prop_Flag_Light_02"), go.transform, new Vector3(p.pos.x, PlazaY + 2.35f * s, p.pos.y - 0.22f * s), 180, s, true, false, 1f, 0f, false);
            if (oursCloth) oursCloth.name = "Banner_Ours"; if (theirsCloth) theirsCloth.name = "Banner_Theirs";
            a.oursVisual = oursCloth; a.theirsVisual = theirsCloth;

            GameObject Flat(string n, Mesh m, Material mat, float y, float scale)
            {
                var f = new GameObject(n); f.transform.SetParent(go.transform, false); f.transform.localPosition = new Vector3(0, y, 0); f.transform.localScale = Vector3.one * scale;
                f.AddComponent<MeshFilter>().sharedMesh = m; var r = f.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                return f;
            }
            float k = p.stronghold ? 1.25f : 1f;
            var r1 = Flat("Seal_Ring", ring, theirs, 0.03f, k).GetComponent<Renderer>();
            var r2 = Flat("Seal_Inner", disc, theirs, 0.025f, k).GetComponent<Renderer>();
            a.tinted = p.stronghold ? new[] { r1, r2, Flat("Seal_Ring_Outer", ring, theirs, 0.028f, k * 1.32f).GetComponent<Renderer>() } : new[] { r1, r2 };
            a.oursMaterial = ours; a.theirsMaterial = theirs;
            a.selectedVisual = Flat("Selected", sel, selMat, 0.04f, k); a.selectedVisual.SetActive(false);
            var lg = new GameObject("Glow"); lg.transform.SetParent(go.transform, false); lg.transform.localPosition = new Vector3(0, 0.9f, -0.5f);
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 3.6f * k; l.intensity = 4f; l.shadows = LightShadows.None; a.glow = l;
            a.oursGlow = Hex("FF9A2E"); a.theirsGlow = cinder ? Hex("E0203A") : Wight;
            if (cinder) { foreach (var tr0 in a.tinted) tr0.sharedMaterial = theirsCinder; a.theirsMaterial = theirsCinder; }
            a.oursGlowIntensity = 9f; a.theirsGlowIntensity = 3.5f;
            // the whole territory: ember when ours
            var tg = new GameObject("Territory"); tg.transform.SetParent(go.transform, false); tg.transform.position = Vector3.zero; tg.transform.rotation = Quaternion.identity;
            tg.AddComponent<MeshFilter>().sharedMesh = terr[Ix(p.id)]; var tr = tg.AddComponent<MeshRenderer>(); tr.sharedMaterial = cinder ? terrCinder : terrTheirs; tr.shadowCastingMode = ShadowCastingMode.Off;
            a.territory = new Renderer[] { tr }; a.oursTerritory = terrOurs; a.theirsTerritory = cinder ? terrCinder : terrTheirs;
            // planted round the banner: our crimson standards and a campfire, or the Court's spiked heads and a wightfire
            var mine = new GameObject("Ours_Planted"); mine.transform.SetParent(go.transform, false);
            var court = new GameObject("Theirs_Planted"); court.transform.SetParent(go.transform, false);
            foreach (int side in new[] { -1, 1 })
            {
                Put(DFA + "Props/" + (p.two ? "SM_Prop_Flag_Hero_01" : "SM_Prop_Flag_Dark_01"), mine.transform, new Vector3(p.pos.x + side * 1.5f * k, PlazaY, p.pos.y + 0.2f), 180, 0.4f * k, true, false, 1f, 0f, false);
                Put(DFO + "Props/SM_Prop_Head_Spike_01", court.transform, new Vector3(p.pos.x + side * 1.5f * k, PlazaY, p.pos.y + 0.2f), R(0, 360), 0.36f * k, true, false, 1f, 0f, false);
            }
            Ember(new Vector3(p.pos.x, PlazaY + 0.16f, p.pos.y - 1.0f * k), Torch, 0.13f).transform.SetParent(mine.transform, true);
            Ember(new Vector3(p.pos.x, PlazaY + 0.14f, p.pos.y - 1.0f * k), Wight, 0.08f, 4f).transform.SetParent(court.transform, true);
            a.oursOnly = new[] { mine }; a.theirsOnly = new[] { court };
            var focus = new GameObject("CameraFocus"); focus.transform.SetParent(go.transform, false); focus.transform.localPosition = new Vector3(0, 0.8f, 1.2f); a.cameraFocus = focus.transform;
            // a small domain-coloured gem light over the landmark, so each province carries its Domain's colour
            PointLight(tLights, "Light_Domain_" + p.id, new Vector3(p.pos.x, PlazaY + 2.6f, p.pos.y + 1.6f), p.light, 6.5f, 4f, false);
            list.Add(a);
        }
        return list.ToArray();
    }

    static Color WithA(this Color c, float a) => new Color(c.r, c.g, c.b, a);

    // ------------------------------------------------------------------ camera and lighting

    static Camera MakeCamera()
    {
        var go = new GameObject("ConquestCamera"); go.transform.SetParent(root, false); go.tag = "MainCamera";
        var cam = go.AddComponent<Camera>(); cam.fieldOfView = 30f; cam.nearClipPlane = 1f; cam.farClipPlane = 200f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Hex("05040C"); cam.allowHDR = true;
        var data = go.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        if (V == 'C')
        {
            // from behind our camp, low, looking up the march at the Keep and its beacon; the night sky shows above the land
            cam.fieldOfView = 44f; cam.farClipPlane = 700f; cam.clearFlags = CameraClearFlags.Skybox;
            go.transform.position = new Vector3(0, 15f, -34f); go.transform.LookAt(new Vector3(0, 0, 3f));     // the horizon sits just above the frame: land, black water, far peaks, the beacon
            return cam;
        }
        if (V == 'W') { cam.fieldOfView = 40f; }      // a shorter, wider lens keeps the whole 57 x 40 board inside the shadow distance
        var target = V == 'W' ? new Vector3(0, 0.3f, -0.6f) : Hide ? new Vector3(0, 0.3f, -0.2f) : V == 'D' ? new Vector3(0, 0.9f, -0.6f) : new Vector3(0, 0.6f, -0.9f);
        float pitch = Hide ? 72f : V == 'D' ? 60f : 56f, dist = V == 'A' ? 50.5f : V == 'W' ? 58f : 52f;
        var rot = Quaternion.Euler(pitch, 0, 0);
        go.transform.SetPositionAndRotation(target - rot * Vector3.forward * dist, rot);
        return cam;
    }

    static void Lighting()
    {
        if (V == 'C') { LightingMarch(); return; }
        Color keyC = Hide ? Hex("FFD2A0") : V == 'D' ? Hex("B8A8FF") : Hex("FFD9B0"), fillC = V == 'D' ? Hex("C8527A") : Hex("6C7CFF");
        Vector3 keyR = Hide ? new Vector3(58, 35, 0) : V == 'D' ? new Vector3(50, 40, 0) : new Vector3(46, 52, 0);
        // key: warm, as if from a great window west of the table; it gives the land its relief
        var keyGo = new GameObject("Key"); keyGo.transform.SetParent(tSky, false);
        var key = keyGo.AddComponent<Light>(); key.type = LightType.Directional; key.color = keyC; key.intensity = V == 'D' ? 1.15f : KeyIntensity; key.shadows = LightShadows.Soft; key.shadowStrength = 0.72f;
        keyGo.transform.rotation = Quaternion.Euler(keyR);
        RenderSettings.sun = key;
        // fill: cool violet-blue from the other side
        var fillGo = new GameObject("Fill"); fillGo.transform.SetParent(tSky, false);
        var fill = fillGo.AddComponent<Light>(); fill.type = LightType.Directional; fill.color = fillC; fill.intensity = FillIntensity; fill.shadows = LightShadows.None;
        fillGo.transform.rotation = Quaternion.Euler(52, -128, 0);

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("4A4AA8") * AmbientMul; RenderSettings.ambientEquatorColor = Hex("265A68") * AmbientMul; RenderSettings.ambientGroundColor = Hex("32183E") * AmbientMul;
        RenderSettings.fog = false;
        RenderSettings.reflectionIntensity = 0.4f;

        PostVolume(tSky, Pfx + "PostProfile", new Grade
        {
            exposure = Exposure, contrast = 20f, saturation = 10f,
            shadows = new Vector4(0.96f, 0.97f, 1.08f, 0f), highlights = new Vector4(1.04f, 1.0f, 0.96f, 0f),
            bloom = 0.7f, bloomThreshold = 1.0f, bloomScatter = 0.7f, vignette = 0.42f, vignetteColor = Hex("05030C"),
        });
    }

    const float KeyIntensity = 1.3f, FillIntensity = 0.34f, AmbientMul = 0.68f, Exposure = 0.18f;

    /// C: the battlefield's own night. Lavender moon, the green rim of the Wightlight from the north, ember from our side.
    static void LightingMarch()
    {
        Light Dir(string n, Color c, float i, Vector3 e, bool shadow)
        {
            var g = new GameObject(n); g.transform.SetParent(tSky, false); var l = g.AddComponent<Light>(); l.type = LightType.Directional; l.color = c; l.intensity = i;
            l.shadows = shadow ? LightShadows.Soft : LightShadows.None; l.shadowStrength = 0.75f; g.transform.rotation = Quaternion.Euler(e); return l;
        }
        RenderSettings.sun = Dir("Moon", Hex("A99BFF"), 1.5f, new Vector3(42, 140, 0), true);
        Dir("WightRim", Wight, 0.4f, new Vector3(14, 180, 0), false);
        Dir("EmberFill", Hex("E0683A"), 0.5f, new Vector3(34, 8, 0), false);
        RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(GenDir + "ColdHarrow_Sky.mat");
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("33299A") * 0.85f; RenderSettings.ambientEquatorColor = Hex("1A4C6C") * 0.85f; RenderSettings.ambientGroundColor = Hex("301644") * 0.85f;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 46f; RenderSettings.fogEndDistance = 130f; RenderSettings.fogColor = Hex("0B1436");
        RenderSettings.reflectionIntensity = 0.4f;
        PostVolume(tSky, Pfx + "PostProfile", new Grade
        {
            exposure = 0.3f, contrast = 20f, saturation = 12f,
            shadows = new Vector4(0.95f, 0.98f, 1.10f, 0f), highlights = new Vector4(1.04f, 1.0f, 0.96f, 0f),
            bloom = 0.7f, bloomThreshold = 1.0f, bloomScatter = 0.7f, vignette = 0.36f, vignetteColor = Hex("05030F"),
        });
    }

    // ------------------------------------------------------------------ renders

    /// The comparison stills, the same for every variant: campaign start, and mid-campaign (two held, one selected).
    public static void RenderV(char v)
    {
        Setup(v);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        string outDir = Path.GetFullPath(ShotDirV2); Directory.CreateDirectory(outDir);
        var main = GameObject.Find("ConquestCamera").GetComponent<Camera>();
        var map = Object.FindObjectsByType<ConquestMap>(FindObjectsSortMode.None)[0];
        SimulateParticles(4f);
        WarmUp(main, outDir);
        map.ResetOwnership();
        Shot(main, outDir, "map_" + v + "_01_start");
        foreach (var id in new[] { "gallowgate", "cold_harrow" }) map.Find(id).SetOwner(true);
        map.Find("redwater").SetSelected(true);
        Shot(main, outDir, "map_" + v + "_02_mid_2held_1selected");
        var cgo = new GameObject("CloseCamera"); var cam = cgo.AddComponent<Camera>(); cam.CopyFrom(main); cam.fieldOfView = 34f;
        var data = cgo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var held = map.Find("cold_harrow").transform.position; var foe = map.Find("redwater").transform.position;
        var mid = (held + foe) * 0.5f; var side = Vector3.Cross(Vector3.up, (foe - held).normalized);
        cam.transform.position = mid - side * 13f + Vector3.up * 7.5f; cam.transform.LookAt(mid + Vector3.up * 0.6f);
        Shot(cam, outDir, "map_" + v + "_03_close_held_vs_enemy");
    }

    /// Step 3 stills of the wide map: the full map at the start and mid-campaign, a close view, the top boss.
    public static void RenderStep3()
    {
        Setup('W');
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        string outDir = Path.GetFullPath("docs/shots/world/step3"); Directory.CreateDirectory(outDir);
        var main = GameObject.Find("ConquestCamera").GetComponent<Camera>();
        var map = Object.FindObjectsByType<ConquestMap>(FindObjectsSortMode.None)[0];
        SimulateParticles(4f); WarmUp(main, outDir);
        map.ResetOwnership();
        Shot(main, outDir, "wide_01_full_start");
        foreach (var id in new[] { "gallowgate", "cold_harrow", "redwater", "graven_hollow", "emberford" }) map.Find(id).SetOwner(true);
        map.Find("hollowfane").SetSelected(true);
        Shot(main, outDir, "wide_02_full_mid_5held_1selected");
        var cgo = new GameObject("CloseCamera"); var cam = cgo.AddComponent<Camera>(); cam.CopyFrom(main); cam.fieldOfView = 34f;
        var data = cgo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        void Close(string name, Vector3 pos, Vector3 look) { cam.transform.position = pos; cam.transform.LookAt(look); Shot(cam, outDir, name); }
        Close("wide_03_close_front_line", new Vector3(-1f, 15f, -24f), new Vector3(-1f, 0.3f, -6f));
        Close("wide_04_top_boss", new Vector3(0f, 11f, 2f), new Vector3(0f, 1.2f, 15.5f));
    }

    /// Round 3 stills of map B: the overview mid-campaign and two close-ups.
    public static void RenderRound3()
    {
        Setup('B');
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        string outDir = Path.GetFullPath("docs/shots/world/round3"); Directory.CreateDirectory(outDir);
        var main = GameObject.Find("ConquestCamera").GetComponent<Camera>();
        var map = Object.FindObjectsByType<ConquestMap>(FindObjectsSortMode.None)[0];
        SimulateParticles(4f); WarmUp(main, outDir);
        map.ResetOwnership();
        Shot(main, outDir, "mapB_01_overview_start");
        foreach (var id in new[] { "gallowgate", "cold_harrow", "blackfen" }) map.Find(id).SetOwner(true);
        map.Find("redwater").SetSelected(true);
        Shot(main, outDir, "mapB_02_overview_mid_3held_1selected");
        var cgo = new GameObject("CloseCamera"); var cam = cgo.AddComponent<Camera>(); cam.CopyFrom(main); cam.fieldOfView = 34f;
        var data = cgo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        void Close(string name, Vector3 pos, Vector3 look) { cam.transform.position = pos; cam.transform.LookAt(look); Shot(cam, outDir, name); }
        Close("mapB_03_close_front_line_ours_vs_theirs", new Vector3(-9.5f, 8.5f, -19f), new Vector3(-5.5f, 0.4f, -4.5f));
        Close("mapB_04_close_pale_keep", new Vector3(5.5f, 6.5f, -3.5f), new Vector3(12.6f, 1.4f, 8.2f));
    }

    public static void Render()
    {
        Setup('B');
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        string outDir = Path.GetFullPath(ShotDir); Directory.CreateDirectory(outDir);
        var main = GameObject.Find("ConquestCamera").GetComponent<Camera>();
        var map = Object.FindObjectsByType<ConquestMap>(FindObjectsSortMode.None)[0];
        SimulateParticles(4f);
        WarmUp(main, outDir);
        // 1. the full camera view, campaign start: only Gallowgate is ours
        map.ResetOwnership();
        Shot(main, outDir, "conquest_01_full_start");
        // 2. the same view mid-campaign: three provinces taken, Redwater selected
        foreach (var id in new[] { "gallowgate", "cold_harrow", "blackfen" }) map.Find(id).SetOwner(true);
        map.Find("redwater").SetSelected(true);
        Shot(main, outDir, "conquest_02_full_midcampaign");
        // close-ups from a second, temporary camera
        var cgo = new GameObject("CloseCamera"); var cam = cgo.AddComponent<Camera>(); cam.CopyFrom(main); cam.fieldOfView = 34f;
        var data = cgo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        void Close(string name, Vector3 pos, Vector3 look) { cam.transform.position = pos; cam.transform.LookAt(look); Shot(cam, outDir, name); }
        Close("conquest_03_closeup_pale_keep", new Vector3(4.2f, 4.4f, 1.6f), new Vector3(13.2f, 1.9f, 9.6f));
        Close("conquest_04_closeup_front_line", new Vector3(-13.5f, 6.5f, -17.5f), new Vector3(-7.2f, 0.6f, -5.2f));
        Close("conquest_05_closeup_blackfen", new Vector3(-9.0f, 5.0f, -5.5f), new Vector3(-14.2f, 0.6f, 3.2f));
        map.ResetOwnership(); map.Find("redwater").SetSelected(false);
        Debug.Log("[ConquestBuilder] renders in " + outDir);
        // the scene is not saved: ownership changes above are for the stills only
    }
}

/// One call for both scenes and all stills: Tools\RunUnity.ps1 -Method WorldBuild.All
/// Each step is guarded, so one failing step still leaves the others' output; failures go to docs/import/world_errors.txt.
public static class WorldBuild
{
    static void Try(string name, System.Action step)
    {
        try { step(); }
        catch (System.Exception e) { Debug.LogError("[WorldBuild] " + name + " failed: " + e); File.AppendAllText("docs/import/world_errors.txt", name + ": " + e + System.Environment.NewLine + System.Environment.NewLine); }
    }
    static void Begin() { Directory.CreateDirectory("docs/import"); File.WriteAllText("docs/import/world_errors.txt", ""); }
    public static void All() { Begin(); Try("battle build", BattleBuilder.Build); Try("battle render", BattleBuilder.Render); Try("conquest build", ConquestBuilder.Build); Try("conquest render", ConquestBuilder.Render); }
    public static void Battle() { Begin(); Try("battle build", BattleBuilder.Build); Try("battle render", BattleBuilder.Render); }
    public static void Conquest() { Begin(); Try("conquest build", ConquestBuilder.Build); Try("conquest render", ConquestBuilder.RenderStep3); }
    public static void Step3() { Conquest(); }
    public static void AllWithMapRef() { Begin(); Try("map demo", WorldSurvey.MapDemo); Try("battle build", BattleBuilder.Build); Try("battle render", BattleBuilder.Render); Try("conquest build", ConquestBuilder.Build); Try("conquest render", ConquestBuilder.Render); }
    /// The four conquest maps and their comparison stills (docs/shots/world/maps_v2).
    public static void Maps()
    {
        Begin();
        foreach (char v in "ABCD") { char vv = v; Try("map " + vv + " build", () => ConquestBuilder.BuildV(vv)); Try("map " + vv + " render", () => ConquestBuilder.RenderV(vv)); }
        Try("conquest render", ConquestBuilder.Render);
    }
    public static void V2() { Begin(); Try("battle build", BattleBuilder.Build); Try("battle render", BattleBuilder.Render); Try("title", BattleBuilder.BuildTitle); Maps2(); }
    static void Maps2() { foreach (char v in "ABCD") { char vv = v; Try("map " + vv + " build", () => ConquestBuilder.BuildV(vv)); Try("map " + vv + " render", () => ConquestBuilder.RenderV(vv)); } Try("conquest render", ConquestBuilder.Render); }
    public static void V2b() { Begin(); Try("title", BattleBuilder.BuildTitle); Maps2(); }
    public static void MapC() { Begin(); Try("map C build", () => ConquestBuilder.BuildV('C')); Try("map C render", () => ConquestBuilder.RenderV('C')); }
    /// Round 3: map B (the game's map), the march battlefield, the title backdrop, and the stills in docs/shots/world/round3.
    public static void Round3()
    {
        Begin();
        Try("map B build", () => ConquestBuilder.BuildV('B')); Try("map B render", ConquestBuilder.RenderRound3);
        Try("march build", MarchBuilder.Build); Try("march render", MarchBuilder.Render);
        Try("title", BattleBuilder.BuildTitle);
    }
    /// Round 4: the four march battlefields with stills, Cold Harrow (lych-house), and map B with each province's own scene.
    public static void Round4()
    {
        Begin();
        foreach (MarchBuilder.Theme t in System.Enum.GetValues(typeof(MarchBuilder.Theme))) { var tt = t; Try("march " + tt + " build", () => MarchBuilder.BuildT(tt)); Try("march " + tt + " render", () => MarchBuilder.RenderT(tt)); }
        Try("battle build", BattleBuilder.Build); Try("battle render", BattleBuilder.Render);
        Try("map B build", () => ConquestBuilder.BuildV('B'));
    }
    public static void Marches3() { Begin(); foreach (var t in new[] { MarchBuilder.Theme.Cinder, MarchBuilder.Theme.Rime, MarchBuilder.Theme.Vesper }) { var tt = t; Try("march " + tt + " build", () => MarchBuilder.BuildT(tt)); Try("march " + tt + " render", () => MarchBuilder.RenderT(tt)); } }
    public static void MarchRime() { Begin(); Try("march Rime build", () => MarchBuilder.BuildT(MarchBuilder.Theme.Rime)); Try("march Rime render", () => MarchBuilder.RenderT(MarchBuilder.Theme.Rime)); }
    /// Round 15: the ground detail on all five battlefields, the Cinder Host roster, and the comparison stills.
    public static void Round15()
    {
        Begin();
        Try("enemy build", EnemyBuilder.Build);
        Try("battle build", BattleBuilder.Build);
        foreach (MarchBuilder.Theme t in System.Enum.GetValues(typeof(MarchBuilder.Theme))) { var tt = t; Try("march " + tt + " build", () => MarchBuilder.BuildT(tt)); }
        Try("ground after", EnemyBuilder.GroundAfter);
        Try("line-up", EnemyBuilder.LineUp);
    }
    public static void Round15Shots() { Begin(); Try("ground after", EnemyBuilder.GroundAfter); Try("line-up", EnemyBuilder.LineUp); }
    public static void Round15b() { Begin(); Try("enemy build", EnemyBuilder.Build); Try("line-up", EnemyBuilder.LineUp); Try("heights", EnemyBuilder.HeightLineUp); Try("shadow report", EnemyBuilder.ShadowReport); }
    public static void Round15c()
    {
        Begin();
        Try("battle build", BattleBuilder.Build);
        foreach (MarchBuilder.Theme t in System.Enum.GetValues(typeof(MarchBuilder.Theme))) { var tt = t; Try("march " + tt + " build", () => MarchBuilder.BuildT(tt)); }
        Try("shadow check stills", () => EnemyBuilder.GroundShots("shadowcheck"));
        Try("heights", EnemyBuilder.HeightLineUp); Try("shadow report", EnemyBuilder.ShadowReport);
        Try("title", BattleBuilder.BuildTitle);
    }
    public static void Round15LineUp() { Begin(); Try("line-up", EnemyBuilder.LineUp); }
    public static void Round15a() { Begin(); Try("enemy survey", EnemyBuilder.Survey); Try("ground before", EnemyBuilder.GroundBefore); }
    public static void March() { Begin(); Try("march build", MarchBuilder.Build); Try("march render", MarchBuilder.Render); }
    public static void TitleOnly() { Begin(); Try("title", BattleBuilder.BuildTitle); }
    public static void RenderOnly() { Begin(); Try("battle render", BattleBuilder.Render); Try("conquest render", ConquestBuilder.Render); }
    public static void SurveyAndAll() { Begin(); Try("survey", WorldSurvey.Run); Try("battle build", BattleBuilder.Build); Try("battle render", BattleBuilder.Render); Try("conquest build", ConquestBuilder.Build); Try("conquest render", ConquestBuilder.Render); }
}
