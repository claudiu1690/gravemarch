using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static R35FieldKit;
using static WorldKit;

public static partial class R35FieldFord
{
    static readonly Vector3[] Way =
    {
        At(0, 0),
        At(0, 27),
        At(9, 54),
        At(-8, 82),
        At(-15, 108),
        At(1, 135),
        At(14, 159),
        At(8, 185),
        At(8, 211)
    };
    static readonly Vector3 Site = Way[8];
    const float Left = -148, Width = 296, South = -35, Length = 286;
    static readonly Color Peat = Hex("33221B"), Brush = Hex("29341F"), Shingle = Hex("966E48"), Road = Hex("785537"), Slate = Hex("71544B"), Silt = Hex("432C2B");
    static readonly Color Ash = Hex("674832"), Scorch = Hex("513224"), Ember = Hex("DE602A");
    // Same eight Catmull-Rom samples per leg that Core uses to seal a March corridor.
    sealed class RoadLine
    {
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<float> metres = new List<float>();
        readonly float[] rowX = new float[Mathf.CeilToInt(Site.z) + 1], normalX = new float[Mathf.CeilToInt(Site.z) + 1];
        internal float Total => metres[metres.Count - 1];

        internal RoadLine()
        {
            for (int i = 0; i < Way.Length - 1; ++i)
            {
                var a = Way[Mathf.Max(0, i - 1)];
                var b = Way[i];
                var c = Way[i + 1];
                var d = Way[Mathf.Min(Way.Length - 1, i + 2)];
                for (int j = 0; j < 8; ++j)
                {
                    float t = j / 8f;
                    points.Add(0.5f * (2 * b + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (-a + 3 * b - 3 * c + d) * t * t * t));
                }
            }

            points.Add(Site);
            metres.Add(0);
            for (int i = 1; i < points.Count; ++i)
                metres.Add(Total + Vector3.Distance(points[i - 1], points[i]));
            int leg = 0;
            for (int z = 0; z < rowX.Length; ++z)
            {
                while (leg < points.Count - 2 && points[leg + 1].z < z)
                    leg++;
                var a = points[leg];
                var b = points[leg + 1];
                rowX[z] = Mathf.Lerp(a.x, b.x, Mathf.InverseLerp(a.z, b.z, z));
                normalX[z] = (b - a).normalized.z;
            }
        }

        internal float CentreX(float z, out float normal)
        {
            int i = Mathf.Clamp(Mathf.FloorToInt(z), 0, rowX.Length - 2);
            normal = normalX[i];
            return Mathf.Lerp(rowX[i], rowX[i + 1], z - i);
        }

        internal float Distance(float x, float z) => Mathf.Abs(x - CentreX(z, out float normal)) * normal;

        internal Vector3 Sample(float s, float side, out Vector3 facing)
        {
            int i = metres.BinarySearch(Mathf.Clamp(s, 0, Total));
            i = Mathf.Clamp(i < 0 ? ~i : i, 1, points.Count - 1);
            facing = (points[i] - points[i - 1]).normalized;
            var p = Vector3.Lerp(points[i - 1], points[i], Mathf.InverseLerp(metres[i - 1], metres[i], s));
            return p + Vector3.Cross(Vector3.up, facing) * side;
        }
    }

    [MenuItem("Gravemarch/Round 35/Build Redwater Ford")]
    public static void Build()
    {
        throw new System.InvalidOperationException("Battle_RedwaterFord is an arena since 2026-12-05; rebuild it with ArenaFord.Build, not as a march road.");
#pragma warning disable CS0162
        var f = new R35FieldKit("RedwaterFord", "redwater", "Redwater Ford", "Arena", 35011);
        var road = new RoadLine();
        var lanterns = new List<Vector3>();
        for (float s = 4; s < road.Total; s += 17)
            lanterns.Add(road.Sample(s, lanterns.Count % 2 == 0 ? -6 : 6, out _));
        Landscape(f, road, lanterns);
        var wakes = new List<Vector3>();
        var piers = new List<Vector3>();
        DrownedBridge(f, piers, wakes);
        int pierLights = f.glints.Count;
        LandingAndWreck(f,wakes);
        FarBank(f);
        DressBanks(f, road, lanterns);
        FloodWrack(f, road);
        FordWater(f, road, piers, wakes);
        MarkRoad(f, road);
        MoonOverRedwater(f, road, pierLights, lanterns);
        f.notes.Add($"Road {road.Total:F1} m; road width 11 m, shelves 10 m, rails at 18 m; gravel bar r16, stake line r15.");
        var errors = new List<string>();
        if (f.bm.route.Length != 9 || f.bm.ambushSpawns.Length != 17 || f.bm.edgeSpawns.Length != 4 || f.bm.graveSpawns.Length != 3 || f.bm.gate != f.bm.site || !f.bm.roadEndStart || !f.bm.roadEndSite)
            errors.Add("March marker contract incomplete");
        Physics.SyncTransforms();
        foreach (Transform t in f.markers)
            if (!Physics.Raycast(t.position + Vector3.up, Vector3.down, out var hit, 2, 1) || hit.collider.name != "Ground" || Physics.CheckCapsule(t.position + Vector3.up * 0.5f, t.position + Vector3.up * 1.65f, 0.4f, 1))
                errors.Add("Obstructed March marker " + t.name);
        if (f.root.GetComponentsInChildren<Collider>(true).Length != 86)
            errors.Add("Ford requires its original 86 colliders");
        f.Finish("ford", errors, R36Ford.ReportDir);
    }
#pragma warning restore CS0162

    static float SouthBank(float x) => -9 + 13 * Mathf.Exp(-x * x / 82) + 2.7f * Mathf.Sin(x * 0.085f);
    static float NorthBank(float x) => 162 + 0.065f * x + 3.8f * Mathf.Sin(x * 0.087f);
    static float Shore(float x, float z) => Mathf.Min(z - SouthBank(x), NorthBank(x) - z);
    static float Bar(float x, float z) => Mathf.Sqrt((x + 8) * (x + 8) * 0.95f + (z - 82) * (z - 82) * 1.08f);
    static float Noise(float x, float z) => Mathf.PerlinNoise(x + 241.6f, z + 310.2f);
    static readonly Color WetSilt = Hex("34494A"), FordSand = Hex("827969"),
        WetShingle = Hex("786F61"), WetCrown = Hex("978A75");
    // Uneven, overlapping river stones. Each cell seeds one tilted, chipped pebble;
    // the gaps between stones expose silt and the fine detail layer beneath it.
    static float StoneFace(float x, float z, float grit, out float tone, out float lip, out float nearest)
    {
        // Sediment shifts the spacing and orientation of the pebbles in small patches.
        float drift = Noise(x * 0.47f,z * 0.64f) - 0.5f;
        float u = (x * 0.89f + z * 0.46f) * 3.65f + drift * 1.55f;
        float v = (z * 0.89f - x * 0.46f) * 4.12f + (grit - 0.5f) * 0.35f;
        int cx = Mathf.FloorToInt(u), cy = Mathf.FloorToInt(v);
        nearest = 2;
        tone = lip = 0;
        for (int j = cy - 1; j <= cy + 1; j++)
            for (int i = cx - 1; i <= cx + 1; i++)
            {
                uint h = unchecked((uint)i * 0x9E3779B9u ^ (uint)j * 0x85EBCA6Bu);
                h = unchecked((h ^ (h >> 16)) * 0x7FEB352Du);
                h ^= h >> 15;
                float dx = u - (i + 0.06f + 0.88f * (h & 255) / 255f);
                float dz = v - (j + 0.06f + 0.88f * ((h >> 8) & 255) / 255f);
                float tilt = ((h >> 16) & 15) / 15f - 0.5f;
                float sx = (dx + tilt * dz) / (0.19f + 0.39f * ((h >> 20) & 15) / 15f);
                float sz = (dz - tilt * dx) / (0.15f + 0.28f * ((h >> 24) & 15) / 15f);
                float d = Mathf.Max(Mathf.Abs(sx), Mathf.Abs(sz));
                d = Mathf.Max(d, Mathf.Abs(sx * 0.79f + sz * 0.66f));
                d = Mathf.Max(d, Mathf.Abs(sx * 0.57f - sz * 0.82f));
                if (d >= nearest) continue;
                nearest = d;
                tone = (h >> 28) / 15f;
                lip = Mathf.Clamp01(0.5f + 0.6f * sz - 0.4f * sx);
            }
        return SS(1.04f, 0.95f, nearest + 0.07f * (grit - 0.5f));
    }

    static Color RiverStones(float x, float z, float grit, float shoal, float wet)
    {
        Color gravel = default;
        if (wet > 0)
        {
            float face = StoneFace(1.48f*x,1.48f*z,grit,out float tone,out float lip,out _);
            var pebble = Color.Lerp(WetShingle,WetCrown,tone) * (0.97f + 0.04f*grit + 0.025f*lip);
            gravel = Color.Lerp(FordSand * (0.97f + 0.06f*grit),pebble,face * (0.85f + 0.12f*shoal));
            if (wet >= 1) return gravel;
        }
        float dryFace = StoneFace(x,z,grit,out float dryTone,out float dryLip,out float nearest);
        float bevel = SS(0.76f,0.93f,nearest) * (dryLip - 0.40f);
        var stones = Color.Lerp(Shingle,StoneCrown,dryTone) * (0.94f + 0.18f*grit + 0.10f*dryLip + 0.32f*bevel);
        var dry = Color.Lerp(Color.Lerp(ClayGap,Clay,0.28f + 0.60f*grit),stones,dryFace * (0.77f + 0.23f*shoal));
        return Color.Lerp(dry,gravel,wet);
    }

    static FloorCracks CampCracks()
    {
        var fire = new FloorCracks();
        fire.Trace(0.17f, (-12, 8), (-9, 6.7f), (-8, 4.4f), (-5.6f, 4), (-4.8f, 1.8f), (-2.1f, 1));
        fire.Trace(0.12f, (-8.8f, 7), (-8, 4.4f), (-9.2f, 2.8f), (-8.9f, 0.9f));
        fire.Trace(0.16f, (12, 11), (9.1f, 8), (8.7f, 5.3f), (6, 4), (4.7f, 0.7f));
        fire.Trace(0.12f, (5.5f, -8), (4.2f, -5.8f), (1.7f, -5.1f), (0.8f, -2.8f));
        return fire;
    }

    static void Landscape(R35FieldKit f, RoadLine road, List<Vector3> lanterns)
    {
        Vector3 Bed(float x, float z) => At(x, z, BedHeight(road, x, z));
        var fire = CampCracks();
        var coolBounce = new Color(0.86f, 0.81f, 0.85f);
        var fireBounce = new Color(1.10f, 0.98f, 0.72f);
        var submergedAlbedo = new Color(0.64f, 0.97f, 0.94f);
        var shallowBounce = new Color(0.38f, 0.98f, 1.10f);
        (Color albedo, Color bounce) Paint(float x, float z)
        {
            float d = road.Distance(x, z);
            float fleck = Noise(x * 5.2f, z * 5.2f), patch = Noise(x * 0.21f, z * 0.18f);
            float shore = Shore(x, z);
            float river = SS(-3, 3, shore + patch);
            float bar = Bar(x,z);
            float wet = river * SS(8.8f,14.2f,bar);
            var bank = Color.Lerp(Peat, Brush, SS(0.32f, 0.72f, patch));
            bank = Color.Lerp(bank, Color.Lerp(Color.Lerp(Clay,WetSilt,wet * 0.93f), DeepBed, SS(12, 28, d)), river);
            float bankLip = Mathf.Lerp(2.75f,1.52f,SS(5.5f,9,d));
            float inland = -shore - bankLip + (patch - 0.5f) * 0.45f;
            float wetBand = SS(-0.18f,0.10f,inland) * SS(1.55f,1.22f,inland);
            bank = Color.Lerp(bank, WetMud * 0.65f, wetBand);
            float pocket = Mathf.Max(SS(17, 15, bar), SS(16, 14, Vector2.Distance(new Vector2(x, z), new Vector2(14, 159))));
            float yard = SS(17, 14, Vector2.Distance(new Vector2(x, z), new Vector2(8, 211)));
            float lane = Mathf.Max(pocket, Mathf.Max(SS(6.3f, 4.9f, d + patch - 0.5f), yard));
            float approach = PavedArm(x, z);
            lane = Mathf.Max(lane, approach);
            float shoal = SS(0.29f,0.63f,patch);
            float deposit = wet * SS(3.5f,6,d) * SS(18,8,d) * (0.62f + 0.12f*patch);
            if (lane <= 0 && deposit <= 0) return (bank * (0.84f + 0.32f * patch), Color.black);
            float landing = SS(12,5,z);
            float stoneBed = Mathf.Max(river,landing * (0.38f + 0.46f * patch));
            var stones = stoneBed > 0 ? RiverStones(x,z,fleck,shoal,wet) : bank;
            bank = Color.Lerp(bank,stones * submergedAlbedo * 0.70f,deposit);
            if (lane <= 0) return (bank * (0.84f + 0.32f * patch), Color.black);
            var tread = Color.Lerp(Road, Shingle, patch * 0.62f) * (0.86f + 0.30f * fleck);
            if (stoneBed > 0)
            {
                var loose = Color.Lerp(Road, Shingle, 0.3f + 0.65f * fleck) * (0.88f + 0.2f * shoal);
                stones = Color.Lerp(stones, loose, SS(13, 6, bar) * (0.09f + 0.12f * patch));
                tread = Color.Lerp(tread, stones, stoneBed);
            }
            if (river < 1 && z > 12)
            {
                float slab = Slab(x + 0.5f * patch, z + 0.25f * patch, 1.13f, 0.68f, 0.087f, out float tone);
                var flag = Color.Lerp(Shingle, StoneCrown, tone) * Mathf.Lerp(0.58f, 1.07f, slab);
                tread = Color.Lerp(tread, flag, (1 - river) * SS(0.56f, 0.76f, patch + 0.13f * fleck));
            }
            tread = Color.Lerp(tread, Color.Lerp(Silt,WetSilt,wet), river * SS(4, 6.8f, d) * SS(13, 18, bar) * 0.54f);
            float crack = 0;
            if (yard > 0)
            {
                float sx = x - Site.x, sz = z - Site.z;
                // Circular scorch beds under the actual braziers leave clean ash between the fires.
                float dx = Mathf.Abs(sx) - 6.2f, dz = sz - 10.6f;
                float burn = dx * dx + dz * dz;
                burn = Mathf.Min(burn, (sx - 6) * (sx - 6) + (sz + 0.7f) * (sz + 0.7f));
                burn = Mathf.Min(burn, (sx + 6) * (sx + 6) + (sz - 5.8f) * (sz - 5.8f));
                float charred = SS(14, 1, burn + 4 * (patch - 0.5f));
                var cinder = Color.Lerp(Ash, Scorch, charred) * (0.82f + 0.28f * fleck);
                crack = fire.Sample(sx, sz, fleck);
                tread = Color.Lerp(tread, cinder, yard * (0.75f + 0.20f * charred));
            }
            if (approach > 0)
            {
                float slab = Slab(x + 0.10f * patch, z, 1.12f, 0.62f, 0.07f, out float tone);
                var flags = Color.Lerp(Slate, Road, tone * 0.68f) * Mathf.Lerp(0.57f, 1.14f, slab);
                tread = Color.Lerp(tread, flags, approach * (1 - yard * 0.85f));
            }
            tread = Color.Lerp(tread, WetMud * 0.65f, wetBand * 0.45f);
            float rut = Rut(d, z, shore);
            tread = Color.Lerp(tread, ClayGap, rut * 0.85f);
            var c = Color.Lerp(bank, tread, lane) * (0.87f + 0.16f * patch + 0.14f * fleck);
            float gold = 0;
            foreach (var lamp in lanterns)
            {
                float dz = z - lamp.z;
                if (Mathf.Abs(dz) > 6) continue;
                float dx = x - lamp.x;
                gold = Mathf.Max(gold, SS(36, 0, dx * dx + dz * dz));
            }
            var bounce = c * Color.Lerp(coolBounce,fireBounce,gold) * (lane * Mathf.Lerp(0.85f,0.72f,yard));
            // The pale shoal ends at the kerb. Use the shingle's own variation in the
            // existing indirect-light map so the stones show through the moving water.
            float shoalLight = SS(6.35f,4.75f,d + (patch - 0.5f) * 0.45f);
            var wetBounce = c * Color.Lerp(shallowBounce,fireBounce * 0.80f,gold * 0.70f) * shoalLight;
            bounce = Color.Lerp(bounce,wetBounce,wet);
            return (Color.Lerp(c,c * submergedAlbedo,wet), Color.Lerp(bounce, Ember, crack * (0.56f + fleck * 0.36f)));
        }

        // A metre lattice across the ford resolves the ruts and the shallow gravel crown.
        void Patch(string name, string lightMap, float left, float south, float width, float length, int pixelsX, int pixelsZ)
        {
            var mesh = f.Grid(name, Mathf.RoundToInt(width / (lightMap == null ? 2 : 1)), Mathf.RoundToInt(length),
                // Every row is on an integer metre. Match it exactly on both sides of a tile seam
                // before CentreX chooses the row's road normal with FloorToInt.
                (u, v) => Bed(Mathf.Round(left + width * u), Mathf.Round(south + length * v)));
            var vertices = mesh.vertices;
            var normals = new Vector3[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                float x = vertices[i].x, z = vertices[i].z;
                float dx = Bed(x - 2, z).y - Bed(x + 2, z).y;
                float dz = Bed(x, z - 2).y - Bed(x, z + 2).y;
                normals[i] = new Vector3(dx, 4, dz).normalized;
            }
            mesh.normals = normals;
            mesh.RecalculateTangents();
            EditorUtility.SetDirty(mesh);
            var floor = f.PaintFloor(mesh, new Vector2(width, length), name, lightMap, pixelsX, pixelsZ,
                (u, v) => Paint(left + width * u, south + length * v), name == "Banks" ? "Ground" : name + "Ground",
                new Vector2(left - Left, south - South) / 6f);
            floor.SetColor("_BaseColor", new Color(.82f, .82f, .82f));
            if (lightMap != null) floor.SetColor("_EmissionColor", new Color(.45f, .45f, .45f));
        }
        const float halfStrip = 32;
        Patch("BanksWest", null, Left, South, -halfStrip - Left, Length, 1024, 2048);
        Patch("BanksEast", null, halfStrip, South, Left + Width - halfStrip, Length, 1024, 2048);
        Patch("Banks", "RoadLight", -halfStrip, South, 2 * halfStrip, 96, 2048, 4096);
        Patch("Bar", "BarLight", -halfStrip, South + 96, 2 * halfStrip, 96, 2048, 4096);
        Patch("HostBank", "HostLight", -halfStrip, South + 192, 2 * halfStrip, Length - 192, 2048, 4096);
        f.GroundBox(At(0, 104), new Vector3(300, 2, 330));
    }

    static void LandingAndWreck(R35FieldKit f,List<Vector3> wakes)
    {
        var landing = Group(f.props, "The landing");
        foreach (int s in new[] { -1, 1 })
        {
            f.Prop(SWP + "SM_Prop_Canoe_01", landing, At(s > 0 ? 12 : 15, s > 0 ? -3 : -6), s * 22, 0.86f);
            if (s > 0) f.Prop(DFA + "Props/SM_Prop_Flag_Dark_02", landing, At(9, -3), 18, 4.1f);
            f.Bowl(At(s * 6, -3.8f), 1.2f);
            f.Prop(DR + "Props/SM_Prop_Crate_Stack_01", landing, At(s * 15, -6), 33 * s, 1.44f);
            f.Prop(DFA + "Props/SM_Prop_Sack_02", landing, At(s * 13, -4), 73 * s, 0.5f);
        }

        f.Prop(DFO + "Props/SM_Prop_Chain_Pile_01", landing, At(-5.8f, -0.6f), 42, 0.24f, false);
        f.Prop(DFA + "Props/SM_Prop_Barrel_Open_01", landing, At(8.5f, -4.2f), 19, 0.9f);
        var bar = Group(f.props, "Wreck on the gravel bar");
        var wreck = Way[3] + At(10, -1.8f);
        var wagon = f.Fit(DFA + "Vehicles/SM_Veh_Wagon_01", bar, wreck - Vector3.up * 0.55f, At(2.3f, 5.4f, 2.3f), -32, 32);
        if (DownstreamContact(wagon,out var foot)) wakes.Add(foot);
        var fore = Quaternion.Euler(0, -32, 0) * Vector3.forward;
        f.Wall("Wagon", wreck - fore * 2.2f, wreck + fore * 2.2f, 2.15f, 1.6f);
        f.Prop(DFO + "Props/SM_Prop_Wheel_01", bar, wreck + At(2.7f, 2), 64, 0.72f);
        for (int i = 0; i < 10; i++)
        {
            var p = wreck + At(R(-2.3f, 3.6f), R(-5, -2));
            f.Prop(i % 3 == 0 ? DFO + "Props/SM_Prop_Crate_Destroyed_01" : DFO + "Environment/SM_Env_Rubble_Plank_02", bar, p, R(-45, 40), R(0.14f, 0.42f), false);
        }
    }

    static void FarBank(R35FieldKit f)
    {
        var camp = Group(f.architecture, "Host encampment");
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 9; i++)
            {
                var p = Way[6] + At(side * (17.8f + 0.42f * i), i * 2.1f - 8);
                f.Prop(DFA + "Props/SM_Prop_Pyre_Stake_01", camp, p, side * 74 + R(-11, 11), R(1.65f, 3.1f));
            }

            for (int i = 0; i < 4; i++)
            {
                var p = At(8 + side * (26 + 5 * (i % 2)), 176 + i * 12);
                f.Prop(i % 2 == 0 ? DR + "Buildings/SM_Bld_Camp_Tent_01" : DR + "Buildings/SM_Bld_Camp_Tent_Round_01", camp, p, -side * 80 + R(-20, 20), R(4, 5.7f));
                f.Prop(DR + "Props/SM_Prop_Barrel_Stack_01", camp, p + At(-side * 2.7f, -3.2f), 21, 1.4f);
            }

            var breach = Way[6] + At(side * 7.3f, -1.4f);
            f.Fit(DFO + "Environment/SM_Env_Rubble_Plank_01", camp, breach,
                At(0.35f, 3.1f, 0.21f), side * 61, shadow: false);
            f.Prop(DFO + "Props/SM_Prop_Chain_Pile_02", camp, breach + At(side * 0.9f, 0.8f), side * 35, 0.20f, false);
            f.Bowl(Way[6] + At(side * 13, 4), 1.4f);
            f.Prop(DFA + "Props/SM_Prop_Flag_Dark_Damaged_02", camp, Site + At(side * 17, 13), side * 19, 5.3f);
            f.Bowl(Site + At(side * 6.2f, 10.6f), 1.6f);
        }

        // The high follow camera sees the northern corners of the pocket above the actor.
        f.Fit(DFO + "Vehicles/SM_Veh_Catapult_01", camp, Site + At(-9.8f, 6.9f), At(3.5f, 5.4f, 3.8f), 152);
        f.Fit(DR + "Buildings/SM_Bld_Camp_Tent_01", camp, Site + At(9.5f, 8.4f), At(3.8f, 5.1f, 3.2f), -104);
        foreach (int sign in new[] { -1, 1 })
        {
            f.Prop(DFA + "Props/SM_Prop_Pyre_Stake_01_Burnt_01", camp, Site + At(sign * 7.45f, 4.2f), -sign * 17, 2.4f);
            f.Prop(DR + "Props/SM_Prop_Barrel_Stack_01", camp, Site + At(sign * 8.4f, 1.2f), sign * 29, 1.1f);
            f.Fit(DFO + "Environment/SM_Env_Rubble_Brick_02", camp, Site + At(sign * 6.2f, 4.1f), At(0.9f, 2.3f, 0.14f), sign * 23, shadow: false);
            f.Prop(DFA + "Props/SM_Prop_Flag_Dark_Damaged_02", camp, Site + At(sign * 6.9f, 13.8f), -sign * 18, 4.5f);
            f.Prop(DFA + "Props/SM_Prop_Pyre_Stake_02_Burnt_01", camp, Site + At(sign * 8.3f, 13.2f), sign * 52, 2.4f);
            f.Prop(DFA + "Props/SM_Prop_Sack_05", camp, Site + At(sign * 7.4f, 2.5f), sign * 41, 0.68f);
            f.Prop(DFA + "Props/SM_Prop_Sack_02", camp, Site + At(sign * 6.8f, 2.7f), -sign * 21, 0.46f);
        }
        var rack = Site + At(-6.9f, 0.3f);
        f.Fit(DFA + "Props/SM_Prop_Rack_Weapon_01", camp, rack, At(0.82f, 2.35f, 1.4f), 18);
        for (int i = 0; i < 3; i++)
            f.Fit(DFA + "Weapons/SM_Wep_Halberd_01", camp, rack + At(0.18f + i * 0.15f, -0.72f + i * 0.65f),
                At(0.17f, 0.39f, 2.1f + 0.15f * i), 105, -9 + i * 4);
        f.Bowl(Site + At(6.0f, -0.7f), 1.1f, 14);
        f.Bowl(Site + At(-6.0f, 5.8f), 1.15f, 36);
        f.Prop(DFA + "Props/SM_Prop_Pyre_Stake_01_Demon_01", camp, Site + At(0, 19), 180, 8f);
        f.Prop(DFA + "Props/SM_Prop_Campfire_Setup_01", camp, Site + At(0, 18), 9, 1.25f);
    }

    static void DressBanks(R35FieldKit f, RoadLine road, List<Vector3> lanterns)
    {
        var banks = Group(f.props, "Flood wrack and reeds");
        var horizon = Group(f.architecture, "Basalt watershed");
        for (int i = 0; i < 67; i++)
        {
            float x = R(-72, 72), s = i % 2 == 0 ? 1 : -1;
            var p = At(x, (s > 0 ? NorthBank(x) : SouthBank(x)) - s * R(0.15f, 0.94f));
            if (road.Distance(p.x, p.z) < 7)
                continue;
            p.y = BedHeight(road, p.x, p.z);
            f.Prop(i % 3 == 0 ? SWE + "SM_Env_Reeds_02" : SWE + "SM_Env_Reeds_01", banks, p, R(0, 360), R(0.5f, 1.5f), false);
        }

        foreach (var p in lanterns)
        {
            var at = p;
            if (Shore(p.x,p.z) > 1 && Bar(p.x,p.z) > 12)
            {
                // A lantern in the water rests on a flat stone above the clay bed.
                at.y = WaterLevel + 0.06f;
                float bottom = BedHeight(road,p.x,p.z) - 0.07f;
                f.Fit(DR + "Environments/SM_Env_Rock_Flat_02",banks,At(p.x,p.z,bottom),
                    At(0.56f,0.78f,at.y-bottom),14,shadow:false);
            }
            f.Prop(DR + "Props/SM_Prop_Camp_Lantern_01",banks,at,22 + p.z * 2,0.92f);
        }

        for (int i = 0; i < 26; i++)
        {
            float side = i % 2 == 0 ? 1 : -1;
            var p = road.Sample(12 + i * (road.Total - 30) / 26, side * R(16.3f, 20.5f), out _);
            BloodCrystal(f, banks, p, R(0, 360), R(0.95f, 1.8f));
        }

        for (int i = 0; i < 48; i++)
        {
            float z = R(-28, 247), side = i % 2 == 0 ? 1 : -1;
            var p = At(side * R(59, 101), z, -1.5f);
            if (Shore(p.x, z) > -2)
                continue;
            f.Prop(i % 3 == 0 ? DFA + "Environment/SM_Env_Tree_Dead_02" : DFA + "Environment/SM_Env_Cliff_Basalt_02", horizon, p, R(0, 360), R(10, 24));
        }

        for (int i = 0; i < 13; i++)
            f.Prop(DFA + "Environment/SM_Env_Cliff_Basalt_01", horizon, At(-97 + 16 * i, 251 + R(0, 12), -2), R(0, 360), R(17, 32));
    }

    static void BloodCrystal(R35FieldKit f, Transform bank, Vector3 p, float yaw, float height)
    {
        var rot = Quaternion.Euler(0, yaw, 0);
        f.Prop(DFO + "Props/SM_Prop_Crystal_01", bank, p, yaw, height);
        f.Fit(DFO + "Props/SM_Prop_Crystal_02", bank, p + rot * At(0.44f, 0.27f), At(0.45f, 0.57f, 0.73f) * height, yaw + 51, 18, false);
        f.Fit(DFO + "Props/SM_Prop_Crystal_03", bank, p + rot * At(-0.55f, -0.17f), At(0.40f, 0.54f, 0.51f) * height, yaw - 23, -26, false);
        f.glints.Add(p);
    }

    static void FloodWrack(R35FieldKit f, RoadLine road)
    {
        var wrack = Group(f.props, "Drift caught on the drowned towpath");
        for (int i = 0; i < 18; i++)
        {
            int side = i % 2 == 0 ? -1 : 1;
            var bank = road.Sample(8 + i * 10, side * R(21, 25), out var forward);
            var along = Vector3.Cross(Vector3.up, forward);
            var post = bank + forward * R(-1.3f, 1.7f);
            post.y = Mathf.Min(-0.22f,BedHeight(road,post.x,post.z));
            f.Fit(DFA + "Props/SM_Prop_Post_01", wrack, post, At(0.38f, 0.49f, R(1.2f, 2.7f)), R(-12, 16), side * 12);
            var reedBed = bank - forward * 1.4f;
            reedBed.y = BedHeight(road,reedBed.x,reedBed.z);
            f.Prop(SWE + "SM_Env_Reeds_02", wrack, reedBed, i * 41, R(0.95f, 1.8f), false);
            var masonry = bank + along * side * 2.2f;
            masonry.y = BedHeight(road,masonry.x,masonry.z) - 0.08f;
            f.Fit(DFO + "Environment/SM_Env_Rubble_Brick_03", wrack, masonry,
                At(R(1.4f, 2.3f), R(2.7f, 4.6f), R(0.55f, 1.1f)), 71 + R(-17, 17), side * 7);
            if (i % 4 == 1)
                f.Fit(SWP + "SM_Prop_Wreckage_01", wrack, bank + along * side * 4.2f - Vector3.up * 0.19f, At(2.2f, 5.6f, 1.1f), 67 - i, side * 13);
            else
                f.Fit(SWE + "SM_Prop_Swamp_Log_03", wrack, bank + forward * 2.7f - Vector3.up * 0.14f, At(0.72f, 4.9f, 0.46f), 72 + R(-19, 19), shadow: false);
        }

        // Small windrows sit on the inside shelf where the overhead camera can resolve them.
        // Follow the road normal for each piece, keeping the pavement and the ambush line clear.
        for (int i = 0; i < 11; i++)
        {
            int side = i % 2 == 0 ? 1 : -1;
            for (int k = 0; k < 3; k++)
            {
                var p = road.Sample(5 + 19 * i + k, side * (7.9f + k * 0.46f), out var forward);
                float yaw = Quaternion.LookRotation(forward).eulerAngles.y + side * (13 + 8 * k);
                if (k == 0)
                    f.Fit(DFO + "Environment/SM_Env_Rubble_Plank_02", wrack, p, At(0.47f, 2.3f, 0.17f), yaw, shadow: false);
                else
                {
                    p.y = BedHeight(road,p.x,p.z) - 0.035f;
                    f.Fit(DR + "Props/SM_Prop_Rock_Small_02", wrack, p, At(0.50f, 0.85f + k * 0.28f, 0.12f + k * 0.05f), yaw, shadow: false);
                }
            }
        }
    }

    static void MarkRoad(R35FieldKit f, RoadLine road)
    {
        var bm = f.bm;
        bm.centre = Site;
        bm.radius = 16;
        bm.halfExtents = new Vector2(18, 18);
        bm.heroStart = f.Mark("HeroStart", Way[0], Vector3.forward);
        bm.route = Way.Select((p, i) => f.Mark($"Route_{i + 1:00}", p, i < 8 ? Way[i + 1] - p : Vector3.forward)).ToArray();
        bm.site = bm.gate = f.Mark("Site", Site + At(0, 3.5f), Vector3.back);
        bm.captainSpot = f.Mark("CaptainSpot", Site + Vector3.back, Vector3.back);
        bm.roadEndStart = f.Mark("RoadEnd_Start", Site, Way[7] - Site);
        bm.roadEndSite = f.Mark("RoadEnd_Site", Way[0], Vector3.forward);
        var amb = new List<Transform>();
        for (float s = 20; s < road.Total - 22; s += 11)
        {
            var p = road.Sample(s, (amb.Count % 2 == 0 ? -1 : 1) * 12.5f, out _);
            var c = road.Sample(s, 0, out _);
            amb.Add(f.Mark($"Spawn_Ambush_{amb.Count + 1:00}", p, c - p));
        }

        bm.ambushSpawns = amb.ToArray();
        bm.edgeSpawns = new[] { At(-14, -7), At(14, -7), At(-15, 2), At(15, 2) }.Select((p, i) => f.Mark($"Spawn_Edge_{i + 1:00}", Site + p, -p)).ToArray();
        bm.graveSpawns = new[] { At(-7.5f, -3), At(7.5f, -3), At(0, -10) }.Select((p, i) => f.Mark($"Spawn_Grave_{i + 1:00}", Site + p, -p)).ToArray();
        foreach (int side in new[] { -1, 1 })
        {
            Vector3 p = Way[0] + At(side * 18, -11.16f);
            for (float s = 0; s < road.Total; s += 6)
            {
                var q = road.Sample(s, side * 18, out _);
                f.Wall("Rail", p, q, 1.1f, 6);
                p = q;
            }

            f.Wall("Rail", p, Site + At(side * 18, 0), 1.1f, 6);
            f.Wall("Rail", Site + At(side * 18, 0), Site + At(side * 18, 18), 1.1f, 6);
        }

        f.Wall("Cap_South", At(-18, -11.16f), At(18, -11.16f), 1.1f, 6);
        f.Wall("Cap_North", Site + At(-18, 18), Site + At(18, 18), 1.1f, 6);
    }

    // The field's look profile: sky, three lights, fire, crystal light, air, fog and post.
    static void MoonOverRedwater(R35FieldKit f, RoadLine road, int pierLights, List<Vector3> lanterns)
    {
        f.Night("A49AD6", 0.76f, "FF7645", "B77851", "15263C", 55, 330, 125, 0.20f, 1.32f, -0.12f);
        RenderSettings.sun.shadowStrength = 0.64f;
        // Correct the lavender key on the river's specular lobe. Matching its
        // direction keeps the existing crest highlights and amber reflections in place.
        var waterMoon = Group(f.lights, "Moon on water").gameObject.AddComponent<Light>();
        waterMoon.type = LightType.Directional;
        waterMoon.transform.rotation = RenderSettings.sun.transform.rotation;
        waterMoon.color = Hex("41F56D");
        waterMoon.intensity = 0.31f;
        waterMoon.shadows = LightShadows.None;
        waterMoon.bounceIntensity = 0;
        waterMoon.GetUniversalAdditionalLightData().renderingLayers = WaterLightLayer;
        f.notes.Add("Water tiles receive the moon colour correction on rendering layer 2. One additional unshadowed directional light.");
        foreach (var p in f.flames)
        {
            f.Fx(DFO + "FX/FX_Fire_01", p, 0.79f, Torch, 0.88f);
            bool bankFire = p.y < 3;
            PointLight(f.lights, "Brazier pool", p + Vector3.up * 0.64f, Hex("FFD28E"), bankFire ? 10 : 12, bankFire ? 17 : 22);
        }

        for (int i = 0; i < f.glints.Count; i++)
        {
            var p = f.glints[i];
            // Each abutment and pier has a cold shard light at its foot.
            if (i < pierLights)
                PointLight(f.lights, "Light under the arch", p + At(0, -1.7f, 2.1f), i % 2 == 0 ? Hex("FF923E") : Hex("4FA7A0"), 20, 148, false);
            PointLight(f.lights, "Crystal underlight", p + Vector3.up * 0.65f, Hex("3E8F8A"), 6, 16, false);
        }
        foreach (int s in new[] { -1, 1 })
            for (int j = 0; j < 3; j++)
                f.Fx(SWF + "FX_Fog_01", At(s * (48 + j * 8), 27 + j * 43, 0.45f), 0.43f, Hex("48676C"), 0.13f);
        foreach (var p in lanterns)
        {
            bool overWater = Shore(p.x,p.z) >= -5 && BedHeight(road,p.x,p.z) < WaterLevel;
            PointLight(f.lights, "Gold on the crossing", p + Vector3.up * 1.30f, Hex(overWater ? "FFCA92" : "FFD598"), 9.5f, 16, false);
        }

        var pyre = Site + At(0, 18, 1);
        f.Fx(DFA + "FX/FX_Fire_01", pyre, 3.4f, Hex("FF9353"));
        f.Fx(DFA + "FX/FX_Smoke_Large_01", pyre + Vector3.up * 4.8f, 1.7f, Hex("6B4970"), 0.55f);
        f.Fx(DFA + "FX/FX_Fire_Embers_Large_01", pyre + Vector3.up * 2, 2.3f, Hex("FFBE79"));
        PointLight(f.lights, "Pyre on the far bank", pyre + Vector3.up * 3.2f, Hex("FFAB79"), 30, 36);
        // Tapered, ragged column above the live flame; fades entirely at its top and sides.
        var beam = f.Paint("Cinders", 128, 512, (u, v) =>
        {
            float gust = Noise(u * 2, v * 6), dx = (u - 0.5f - 0.12f * Mathf.Sin(v * 8)) * 4.5f;
            float a = Mathf.Exp(-dx * dx * 4f) * SS(0, 0.05f, v) * Mathf.Pow(1 - v, 1.8f) * (0.12f + 0.40f * gust);
            return new Color(1, 0.54f + 0.22f * gust, 0.29f, a);
        }, true);
        var glow = Glow(f.key + "_PyreGlow", Color.white, 1.2f, true, beam);
        glow.SetFloat("_Cull", 0);
        var card = f.Grid("FireColumn", 1, 1, (u, v) => new Vector3((u - 0.5f) * 19, v * 79, 0));
        for (int i = 0; i < 3; i++)
        {
            var go = f.MeshObject("Wind over the pyre", f.air, card, glow);
            go.transform.SetPositionAndRotation(pyre, Quaternion.Euler(0, i * 60, 0));
        }
    }
}
