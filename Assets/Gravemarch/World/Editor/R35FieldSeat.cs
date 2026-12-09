using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static R35FieldKit;
using static WorldKit;

/// The Cinder Seat's forge court. The four casting bridges connect to a throne stair and three ruined foundry roads.
public static class R35FieldSeat
{
    const string Env = DR + "Environments/", Tools = DR + "Props/";
    const float Half = 30f, Chamfer = 8f, Mouth = 4f;
    const float YardY = -1.15f, YardSize = 300f, BridgeLength = 10.25f, RoadEnd = 67f;
    static readonly Vector3[] Out =
    {
        Vector3.forward,
        Vector3.right,
        Vector3.back,
        Vector3.left
    };
    static readonly string[] Compass =
    {
        "N",
        "E",
        "S",
        "W"
    };
    static readonly Vector3[] Scars =
    {
        At(-16, 16),
        At(16, 16),
        At(-19, -2),
        At(19, -2),
        At(-10, -21),
        At(10, -21)
    };
    static readonly Vector3[] MouthLights =
    {
        At(-52, 32),
        At(55, 15),
        At(52, -52)
    };
    static readonly Color Oxide = Hex("563527"), Brass = Hex("835D36"), Ash = Hex("302527"), Hot = Hex("FFAC46"), Crust = Hex("422022"), Melt = Hex("DF5918");
    static readonly Color Temper = Hex("91502B"), Coal = Hex("CA5221"), CourtBasalt = Hex("57454B"), KilnStone = Hex("856044"), Iron = Hex("3E3538");
    // Footprints for the fractured basalt repairs, in court metres.
    static readonly (float x, float z, float halfWidth, float halfDepth)[] Repairs =
    {
        (-4.6f, -16.2f, 1.52f, 0.84f), (-2.04f, -16.2f, 0.99f, 0.84f), (-4.1f, -14.76f, 1.32f, 0.55f),
        (5.4f, -21.4f, 1.29f, 0.63f), (5.14f, -20.08f, 1.04f, 0.64f),
        (15.1f, 2.6f, 1.02f, 1.62f), (17.22f, 3.13f, 1.04f, 1.10f),
        (-16.6f, 8.3f, 1.58f, 0.76f), (-16.94f, 6.81f, 1.17f, 0.68f),
        (-3.3f, 18.2f, 1.46f, 0.82f), (-0.72f, 18.41f, 1.07f, 0.60f)
    };
    static readonly (float x, float z, float radiusX, float radiusZ)[] SootBeds =
    {
        (6.7f, -21.9f, 3.7f, 2.3f), (-7.3f, -22.4f, 2.1f, 3.4f),
        (21.8f, 6.3f, 2.8f, 4.0f), (-20.9f, 8.8f, 3.1f, 2.0f), (-8.1f, 22.6f, 3.5f, 2.7f)
    };
    const float BowlDepth = 23.8f, BowlOffset = 7.8f;
    static float Edge(float x, float z) => Mathf.Max(Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - Half, (Mathf.Abs(x) + Mathf.Abs(z) - (2 * Half - Chamfer)) * 0.70710678f);
    static Vector3 Corner(int i, float inset = 0)
    {
        // Parallel offsets, with mitred joins at the chamfer.
        float h = Half + inset, a = h - Chamfer - inset * 0.58578644f;
        return (i % 8) switch
        {
            0 => At(-a, h),
            1 => At(a, h),
            2 => At(h, a),
            3 => At(h, -a),
            4 => At(a, -h),
            5 => At(-a, -h),
            6 => At(-h, -a),
            _ => At(-h, a)};
    }

    [MenuItem("Gravemarch/Round 35/Build the Cinder Seat")]
    public static void Build()
    {
        var f = new R35FieldKit("CinderSeat", "cinder_seat", "The Cinder Seat", "Arena", 35023);
        Paving(f);
        Yard(f);
        Channels(f);
        Entries(f);
        Foundry(f);
        Outskirts(f);
        CourtMarkers(f);
        FurnaceNight(f);
        var errors = CameraRule(f);
        if (f.bm.stairSpawns.Length != 4 || f.bm.stairFeet.Length != 4 || f.bm.archerSpots.Length != 6 || f.bm.graveSpawns.Length != 6 || !f.bm.edgeSpawns.SequenceEqual(f.bm.stairSpawns))
            errors.Add("Arena marker contract incomplete");
        Physics.SyncTransforms();
        foreach (Transform m in f.markers)
            if (!Physics.Raycast(m.position + Vector3.up, Vector3.down, out var hit, 2, 1) || Mathf.Abs(hit.point.y) > 0.02f)
                errors.Add("No level floor under " + m.name);
        f.Finish("seat", errors);
    }

    static Vector3 Court(float u, float v)
    {
        float z = (v - 0.5f) * 60;
        float halfWidth = Half - Mathf.Max(0, Mathf.Abs(z) - (Half - Chamfer));
        return At((u * 2 - 1) * halfWidth, z);
    }

    static FloorCracks CastingFaults()
    {
        var f = new FloorCracks();
        f.Trace(0.105f, (-8, -24), (-6.4f, -21.5f), (-3.8f, -20.8f), (-2.7f, -18.6f), (0.4f, -17.5f), (1.7f, -14.8f), (4, -14.2f));
        f.Trace(0.072f, (-4.5f, -21.2f), (-3.8f, -20.8f), (-4.9f, -18), (-4.3f, -16.2f));
        f.Trace(0.12f, (24, -8), (20.6f, -8.8f), (17, -6.1f), (14, -6.8f), (11, -4.1f), (7.5f, -4.4f), (5.4f, -2.7f));
        f.Trace(0.075f, (18, -7), (17, -6.1f), (16, -3.3f), (13.8f, -2.2f));
        f.Trace(0.11f, (-24, 7), (-20, 8.1f), (-18.5f, 5.4f), (-14.7f, 5.1f), (-12.8f, 2.6f), (-8.8f, 2), (-5.1f, -0.6f));
        f.Trace(0.068f, (-14.7f, 5.1f), (-13.7f, 7), (-10.8f, 8.1f));
        f.Trace(0.10f, (8, 24), (6.1f, 20.7f), (7, 17.2f), (4.7f, 14.1f), (4.9f, 11.5f), (2.7f, 9));
        foreach (var s in Scars)
            f.Trace(0.082f, (s.x - 1.6f, s.z - 0.55f), (s.x - 0.85f, s.z - 0.19f), (s.x - 0.25f, s.z - 0.31f),
                (s.x + 0.45f, s.z + 0.21f), (s.x + 1.38f, s.z + 0.32f));
        return f;
    }

    static void Paving(R35FieldKit f)
    {
        // Unequal courses of quenched basalt, with chipped edges, soot and cart grooves.
        var faults = CastingFaults();
        var courtMesh = f.Grid("Court", 60, 60, Court);
        var cool = new Color(0.88f, 0.78f, 0.87f);
        var goldLight = new Color(1.32f, 1.17f, 0.89f);
        var floor = f.PaintFloor(courtMesh, new Vector2(60, 60), "CourtPaving", "BankedHeat", 2048, 2048, (u, v) =>
        {
            var p = Court(u, v);
            float x = p.x, z = p.z;
            float n = Mathf.PerlinNoise(x * 0.31f + 72, z * 0.36f + 98), grit = Mathf.PerlinNoise(x * 3.7f + 42, z * 3.7f + 12);
            float radius = Mathf.Sqrt(x * x + z * z), angle = Mathf.Atan2(z, x);
            float course = Mathf.Floor((z + n * 0.15f) / 0.56f);
            float courseWidth = 0.69f + 0.62f * Mathf.PerlinNoise(course * 2.14f + 110, 35.6f);
            float slab = Slab(x + 0.28f * n + 0.09f * grit, z + 0.15f * n, courseWidth, 0.56f, 0.067f, out float tone);
            float trim = SS(0.12f, 0.039f, Mathf.Abs(Edge(x, z) + 2.1f));
            float disc = SS(9.8f, 9.4f, radius), joints = Slab(angle * 8, radius + n * 0.12f, 1.61f, 0.63f, 0.075f, out float wedge);
            var c = Color.Lerp(CourtBasalt, KilnStone, 0.56f * tone + 0.30f * n) * Mathf.Lerp(0.58f, 1.07f, slab);
            for (int i = 0; i < Repairs.Length; i++)
            {
                var stone = Repairs[i];
                float dx = x - stone.x, dz = z - stone.z;
                if (Mathf.Abs(dx) > stone.halfWidth * 1.30f || Mathf.Abs(dz) > stone.halfDepth * 1.30f) continue;
                float a = dx / stone.halfWidth * (i % 2 == 0 ? 1 : -1);
                float b = dz / stone.halfDepth * (i % 3 == 0 ? -1 : 1);
                // Oblique splits remove different amounts from each corner. The existing mortar
                // shows through the breaks. Only the interior fractures get a dark line.
                float edge = Mathf.Min(1 - Mathf.Abs(a + 0.12f * b), 1 - Mathf.Abs(b - 0.17f * a));
                edge = Mathf.Min(edge, 1.04f + 0.11f * (i % 3) - 0.84f * a - 0.86f * b);
                edge = Mathf.Min(edge, 1.10f + 0.91f * a + 0.53f * b);
                edge = Mathf.Min(edge, 1.06f - 0.53f * a + 0.78f * b);
                float coverage = SS(0.005f, 0.15f, edge + (grit - 0.5f) * 0.16f);
                float split = 0.15f * (i % 3 - 1) + 0.32f * a - 0.57f * Mathf.Abs(a + 0.32f) + 0.72f * Mathf.Max(0, a - 0.24f);
                float grain = (grit - 0.5f) * 0.056f;
                float crack = SS(0.052f, 0.012f, Mathf.Abs((b - split) * stone.halfDepth + grain)) * SS(-0.78f, -0.27f, a);
                float branch = SS(0.043f, 0.01f, Mathf.Abs((b - split - (a - 0.20f) * 0.94f) * stone.halfDepth + grain));
                crack = Mathf.Max(crack, branch * SS(-0.56f, -0.31f, a) * SS(0.26f, 0.20f, a));
                float heart = SS(0.76f, 0.06f, (a + 0.12f) * (a + 0.12f) + b * b);
                var basalt = Color.Lerp(CourtBasalt, KilnStone, 0.13f + n * 0.32f + grit * 0.1f);
                c = Color.Lerp(c, basalt * (0.92f - 0.13f * heart - 0.34f * crack), coverage);
            }
            c = Color.Lerp(c, Color.Lerp(CourtBasalt, KilnStone, wedge * 0.78f) * Mathf.Lerp(0.58f, 1.02f, joints), disc);
            float ring = Mathf.Min(Mathf.Abs(radius - 7.6f), Mathf.Abs(radius - 9.6f));
            float teeth = SS(0.07f, 0.012f, Mathf.Abs(Mathf.Sin(angle * 24))) * SS(8.3f, 8.5f, radius) * SS(9.6f, 9.2f, radius);
            float gold = Mathf.Max(trim, Mathf.Max(teeth, SS(0.12f, 0.035f, ring)));
            float lane = Mathf.Min(Mathf.Abs(x), Mathf.Abs(z));
            c = Color.Lerp(c, Brass, gold * (0.21f + 0.33f * grit));
            float grooves = SS(0.11f, 0.021f, Mathf.Abs(lane - 2.25f + 0.18f * n)) * SS(8, 13, radius);
            c *= (1 - 0.32f * grooves) * (1 - 0.26f * SS(0.45f, 0.75f, n + 0.1f * grit));
            float hotEdge = SS(-6, 0, Edge(x, z) + 1.5f * n);
            c = Color.Lerp(c, Temper, hotEdge * (0.23f + 0.30f * tone) * slab);
            foreach (var soot in SootBeds)
            {
                float dx = (x - soot.x) / soot.radiusX, dz = (z - soot.z) / soot.radiusZ;
                float coverage = SS(1.14f, 0.15f, dx * dx + dz * dz + (n - 0.5f) * 0.7f);
                c = Color.Lerp(c, Ash * (0.75f + 0.4f * grit), coverage * (0.41f + n * 0.23f));
            }
            foreach (var s in Scars)
            {
                float dx = x - s.x, dz = z - s.z;
                if (Mathf.Abs(dx) < 2.9f && Mathf.Abs(dz) < 1.9f)
                    c *= Mathf.Lerp(0.42f, 1, SS(0.4f, 1.8f, Mathf.Sqrt(dx * dx * 0.45f + dz * dz) + n * 0.48f));
            }

            // A flush annulus of black iron, narrow brass lips and twelve cuts filled with banked slag.
            float rune = 0;
            if (radius > 1.57f && radius < 2.20f)
            {
                float annulus = SS(1.57f, 1.63f, radius) * SS(2.20f, 2.14f, radius);
                float lips = SS(0.065f, 0.018f, Mathf.Min(Mathf.Abs(radius - 1.65f), Mathf.Abs(radius - 2.12f)));
                float arc = Mathf.Repeat(angle * (6 / Mathf.PI) + 0.5f, 1) - 0.5f;
                float radial = radius - 1.88f;
                float slash = Mathf.Abs(arc - radial * 1.10f);
                float spur = Mathf.Abs(radial - 0.04f + arc * 0.48f);
                rune = Mathf.Max(SS(0.047f, 0.012f, slash) * SS(0.18f, 0.12f, Mathf.Abs(radial)),
                    SS(0.038f, 0.009f, spur) * SS(-0.02f, 0.03f, arc) * SS(0.25f, 0.20f, arc));
                c = Color.Lerp(c, Color.Lerp(Iron, Brass, lips) * (0.89f + 0.23f * grit), annulus);
            }
            float fromBowl = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - BowlDepth;
            float acrossBowl = lane - BowlOffset;
            float pool = SS(142, 0, fromBowl * fromBowl + acrossBowl * acrossBowl);
            float seam = faults.Sample(x, z, grit);
            float sparks = SS(0.76f, 0.88f, grit) * SS(0.54f, 0.75f, n);
            c *= 0.85f + 0.18f * n + 0.15f * grit;
            var bounce = c * Color.Lerp(cool, goldLight, pool) * (0.82f + 0.06f * hotEdge);
            float embers = Mathf.Max(rune * 0.83f, Mathf.Max(seam * (0.63f + 0.34f * grit), sparks * 0.65f));
            return (c, Color.Lerp(bounce, Coal, embers));
        });
        floor.SetColor("_BaseColor", new Color(.85f, .85f, .85f));
        floor.SetColor("_EmissionColor", new Color(.65f, .65f, .65f));
        Clinker(f);
        f.GroundBox(Vector3.zero, At(60, 60, 2));
    }

    static void Yard(R35FieldKit f)
    {
        var yard = f.Grid("OuterYard", 12, 12, (u, v) => At((u - 0.5f) * YardSize, (v - 0.5f) * YardSize, YardY));
        var ashWash = f.Paint("FoundryYard", 1024, 1024, (u, v) =>
        {
            float x = (u - 0.5f) * YardSize, z = (v - 0.5f) * YardSize;
            float soot = Mathf.PerlinNoise(80 + x * 0.11f, 37 + z * 0.08f);
            float grit = Mathf.PerlinNoise(31 + x * 0.8f, 55 + z * 0.8f);
            float drift = Mathf.PerlinNoise(43 + x * 0.076f, 51 + z * 0.056f);
            float fragments = Mathf.PerlinNoise(16 + x * 1.64f, 29 + z * 1.64f);
            var c = Color.Lerp(Ash, Oxide, soot * 0.58f);
            c = Color.Lerp(c, Hex("705034"), SS(0.40f, 0.82f, drift) * (0.28f + 0.32f * grit));
            c = Color.Lerp(c, Hex("271A14"), SS(0.60f, 0.86f, soot + fragments * 0.16f) * 0.48f);
            // Ground wear stays beside the race and under the paved roads.
            float ring = SS(1.4f, 0.15f, Mathf.Abs(Edge(x, z) - 9.7f + 0.32f * soot));
            float track = SS(0.42f, 0.10f, Mathf.Abs(Mathf.Min(Mathf.Abs(x), Mathf.Abs(z)) - 1.45f))
                * SS(RoadEnd, RoadEnd - 6, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)));
            return c * (0.79f + 0.27f * grit + 0.12f * fragments + 0.17f * ring - 0.19f * track);
        });
        var bed = Lit(f.key + "_FoundryBed", Color.white, 0.18f, tex: ashWash);
        GroundDetail(bed, new Vector2(40, 40));
        f.MeshObject("Furnace yard", f.ground, yard, bed);
    }

    static void Clinker(R35FieldKit f)
    {
        for (int i = 0; i < 4; i++)
        {
            var side = Vector3.Cross(Vector3.up, Out[i]);
            for (int j = 0; j < 3; j++)
            {
                var p = Out[i] * (12 + j * 6.3f) + side * (j == 1 ? -5.3f : 5.3f);
                for (int k = 0; k < 3; k++)
                {
                    var clinker = p + side * (0.97f + 0.47f * k) - Out[i] * (0.6f + 0.22f * k * k);
                    f.Fit(DFA + "Environment/SM_Env_Basalt_03", f.props, clinker, At(0.28f + j * 0.07f, 0.68f - k * 0.12f, 0.15f - k * 0.03f), 67 * i + 43 * k, shadow: false);
                }
            }
        }
    }

    static void Channels(R35FieldKit f)
    {
        var channels = Group(f.architecture, "Slag race");
        // Eight mitred reaches form one continuous surface, including the portions underneath the bridges.
        var texture = f.Paint("SlagCrust", 1024, 256, (u, v) =>
        {
            float eddy = Mathf.PerlinNoise(17 + u * 7.6f, 32 + v * 2.7f);
            float eddy2 = Mathf.PerlinNoise(22 + u * 29 + eddy * 2.4f, 24 + v * 6.8f);
            float edge = Mathf.Min(v, 1 - v);
            float molten = SS(0.42f, 0.62f, eddy + 0.28f * eddy2) * SS(0, 0.15f, edge);
            float seam = SS(0.082f, 0.014f, Mathf.Abs(eddy2 - 0.54f)) * SS(0.04f, 0.18f, edge);
            return Color.Lerp(Color.Lerp(Crust, Melt, molten), Hot, seam * 0.86f);
        });
        var melt = Lit(f.key + "_MoltenSlag", Color.white, 0.21f, Color.white, 1.27f, texture);
        melt.SetTexture("_EmissionMap", texture);
        var ring = f.Grid("RaceSurface", 8, 1, (u, v) =>
        {
            int k = Mathf.RoundToInt(u * 8);
            return Corner(k, Mathf.Lerp(0.15f, 5.1f, v)) - Vector3.up * 0.055f;
        });
        var uv = ring.uv;
        for (int i = 0; i < uv.Length; i++)
            uv[i].x *= 8;
        ring.uv = uv;
        EditorUtility.SetDirty(ring);
        var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));
        importer.wrapModeU = TextureWrapMode.Mirror;
        importer.SaveAndReimport();
        f.MeshObject("Molten sluice", channels, ring, melt);
        for (int i = 0; i < 8; i++)
        {
            var a = Corner(i);
            var b = Corner(i + 1);
            var d = (b - a).normalized;
            float len = Vector3.Distance(a, b), yaw = Quaternion.LookRotation(d).eulerAngles.y;
            int n = Mathf.CeilToInt(len / 3.4f);
            for (int k = 0; k < n; k++)
            {
                var p = Vector3.Lerp(a, b, (k + 0.5f) / n);
                f.Fit(Env + "SM_Env_Dwarf_Floor_02", channels, p - Vector3.up * 0.38f, At(0.63f, len / n - 0.04f, 0.41f), yaw, shadow: false);
                var q = Vector3.Lerp(Corner(i, 5.1f), Corner(i + 1, 5.1f), (k + 0.5f) / n);
                f.Fit(DFO + "Buildings/SM_Bld_Floor_Damaged_01", channels, q - Vector3.up * 0.85f, At(0.9f, Vector3.Distance(Corner(i, 5.1f), Corner(i + 1, 5.1f)) / n + 0.04f, 0.77f), yaw, shadow: false);
            }

            // A visible curb closes the fight area. The four bridge thresholds use the terrace's player-only ward.
            var mid = (a + b) / 2;
            int side = (12 - i) % 8; // Keep Terrace numbers its sides from the south edge.
            if (i % 2 == 0)
            {
                f.Wall("Parapet_" + side, a, mid - d * Mouth, 0.64f, 1.4f);
                f.Wall("Ward_" + side, mid - d * Mouth, mid + d * Mouth, 0.64f, 1.4f, 2);
                f.Wall("Parapet_" + side, mid + d * Mouth, b, 0.64f, 1.4f);
            }
            else
                f.Wall("Parapet_" + side, a, b, 0.64f, 1.4f);
        }

        // Thin rafts of black scale ride the current. Native Unity particles move even with no script in a player.
        var crustTexture = f.Paint("Scale", 64, 64, (u, v) =>
        {
            float x = u * 2 - 1, z = v * 2 - 1, r = Mathf.Abs(x) * 0.8f + Mathf.Abs(z) * 0.9f;
            float n = Mathf.PerlinNoise(15 + u * 5, 27 + v * 4);
            var c = Color.Lerp(Crust, Melt, SS(0.4f, 0.9f, r) * 0.45f);
            c.a = SS(1f, 0.7f, r + n * 0.22f);
            return c;
        }, true);
        var skin = Glow(f.key + "_FloatingScale", Color.white, 1, false, crustTexture);
        for (int i = 0; i < 8; i++)
        {
            var a = Corner(i, 2.5f);
            var b = Corner(i + 1, 2.5f);
            var t = Group(channels, "Drifting furnace scale");
            var dir = (b - a).normalized;
            t.SetPositionAndRotation(a - Vector3.up * 0.036f, Quaternion.LookRotation(dir));
            var ps = t.gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.loop = true;
            m.prewarm = true;
            m.startSpeed = 0;
            m.startLifetime = Vector3.Distance(a, b) / 1.35f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.76f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            m.maxParticles = 48;
            m.simulationSpace = ParticleSystemSimulationSpace.Local;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(3.4f, 0.005f, 0.05f);
            var flow = ps.velocityOverLifetime;
            flow.enabled = true;
            flow.space = ParticleSystemSimulationSpace.Local;
            flow.x = 0;
            flow.y = 0;
            flow.z = 1.35f;
            var e = ps.emission;
            e.rateOverTime = 0.85f;
            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            pr.sharedMaterial = skin;
            pr.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    static (Mesh mesh, Material material) BridgePaving(R35FieldKit f)
    {
        const float length = BridgeLength;
        var verts = new List<Vector3>();
        var uv = new List<Vector2>();
        var indices = new List<int>();
        void Quad(int a, int b, int c, int d)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
            indices.Add(a); indices.Add(c); indices.Add(d);
        }
        void Plate(float left, float right, float near, float far)
        {
            int start = verts.Count;
            for (int tier = 0; tier < 3; tier++)
            {
                float inset = tier == 2 ? 0.065f : 0.012f;
                float y = tier == 0 ? -0.18f : tier == 1 ? -0.038f : -0.004f;
                for (int j = 0; j < 4; j++)
                {
                    float x = j < 2 ? left + inset : right - inset;
                    float z = j == 0 || j == 3 ? near + inset : far - inset;
                    verts.Add(At(x, z, y));
                    uv.Add(new Vector2((x + 4) / 8f, z / length));
                }
            }
            for (int j = 0; j < 8; j++)
            {
                int next = j % 4 == 3 ? j - 3 : j + 1;
                Quad(start + j, start + next, start + next + 4, start + j + 4);
            }
            Quad(start + 8, start + 9, start + 10, start + 11);
        }
        for (int row = 0; row < 9; row++)
        {
            float a = length * row / 9, b = length * (row + 1) / 9;
            float first = -1.55f + 0.70f * Mathf.Sin(row * 1.93f);
            float second = 1.45f + 0.65f * Mathf.Cos(row * 2.36f);
            Plate(-4, first, a, b);
            Plate(first, second, a, b);
            Plate(second, 4, a, b);
        }
        var mesh = new Mesh();
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(indices, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh = f.Asset("CastingDeck", mesh);
        var iron = Hex("483C3C");
        var burnished = Hex("876A51");
        var oxide = Hex("AF6338");
        var finish = f.Paint("DeckPatina", 768, 1024, (u, v) =>
        {
            float x = (u - 0.5f) * 8, z = v * length;
            float grain = Mathf.PerlinNoise(51 + x * 4.1f, 37 + z * 3.2f);
            float stain = Mathf.PerlinNoise(21 + x * 0.53f, 75 + z * 0.71f);
            float edge = SS(2.6f, 4, Mathf.Abs(x));
            var c = Color.Lerp(CourtBasalt, KilnStone, 0.34f * grain + 0.42f * stain);
            c = Color.Lerp(c, oxide, edge * (0.16f + 0.59f * SS(0.36f, 0.70f, stain)));
            float dx = Mathf.Abs(x) - 2.64f, dz = Mathf.Repeat(z + 0.15f, 0.94f) - 0.47f;
            float band = SS(0.155f, 0.133f, Mathf.Abs(dx));
            float rivet = SS(0.0064f, 0.0032f, dx * dx + dz * dz);
            c = Color.Lerp(c, Color.Lerp(iron, burnished, rivet * (0.63f + dx * 2)), band);
            return c * (0.81f + 0.30f * grain + 0.12f * stain);
        });
        var mat = Lit(f.key + "_CastingDeck", Color.white, 0.2f, tex: finish);
        mat.SetFloat("_SpecularHighlights", 0);
        mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        mat.SetFloat("_EnvironmentReflections", 0);
        mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        SurfaceEmission(mat, finish, 0.29f);
        return (mesh, mat);
    }

    static void Entries(R35FieldKit f)
    {
        var deck = BridgePaving(f);
        for (int i = 0; i < 4; i++)
        {
            var dir = Out[i];
            var side = Vector3.Cross(Vector3.up, dir);
            float yaw = i * 90;
            var t = Group(f.architecture, "Casting bridge " + Compass[i]);
            f.Fit(DFA + "Building/SM_Bld_Bridge_Base_01", t, dir * (Half + BridgeLength * 0.5f) - Vector3.up * 0.82f,
                At(8, BridgeLength, 0.64f), yaw);
            // A masonry abutment sits in the yard below the last stretch of bridge.
            const float raceEdge = Half + 5.14f;
            float bridgeEnd = Half + BridgeLength;
            f.Fit(Env + "SM_Env_Dwarf_Floor_02", t,
                dir * ((raceEdge + bridgeEnd) * 0.5f) + Vector3.up * (YardY - 0.08f),
                At(7.7f, bridgeEnd - raceEdge + 0.10f, 0.45f), yaw);
            Approach(f, dir, side, yaw, Compass[i], bridgeEnd);
            var paving = f.MeshObject("Riveted basalt treads", t, deck.mesh, deck.material);
            paving.transform.SetPositionAndRotation(dir * Half, Quaternion.LookRotation(dir));

            foreach (int hand in new[] { -1, 1 })
            {
                for (int k = 0; k < 3; k++)
                    f.Fit(Env + "SM_Env_Dwarf_Forge_Beam_01", t, dir * (Half + 1.7f + k * 3.25f) + side * (hand * 4.08f) - Vector3.up * 0.48f, At(0.43f, 3.25f, 0.77f), yaw);
                var brazier = dir * (Half + 7.6f) + side * (hand * 5.15f);
                f.Fit(Env + "SM_Env_Dwarf_Floor_02", t, brazier + Vector3.up * (YardY - 0.08f),
                    At(2.2f, 2.45f, 0.56f), yaw);
                f.Bowl(brazier - Vector3.up * 0.7f, 1.95f);
                // Cast-in iron straps lock the bridge head into the paving. They give the
                // high camera a material transition before a single enemy has arrived.
                for (int j = 0; j < 3; j++)
                    f.Fit(Env + "SM_Env_Dwarf_Forge_Beam_01", t, dir * (Half - 0.46f - j * 0.94f) + side * (hand * 3.5f), At(0.24f, 1.2f, 0.11f), yaw + 90, shadow: false);
            }

            int terraceSide = (12 - 2 * i) % 8;
            var ramp = Group(f.blockers, "B_Ramp_" + terraceSide);
            ramp.SetPositionAndRotation(dir * (Half + 3.1f) - Vector3.up * 0.5f, Quaternion.LookRotation(dir));
            ramp.gameObject.AddComponent<BoxCollider>().size = new Vector3(8, 1, 6.2f);
            var landing = Group(f.blockers, "B_Landing_" + terraceSide);
            landing.SetPositionAndRotation(dir * (Half + 8.15f) - Vector3.up * 0.5f, ramp.rotation);
            landing.gameObject.AddComponent<BoxCollider>().size = new Vector3(8, 1, 3.9f);
        }
    }

    static void Approach(R35FieldKit f, Vector3 dir, Vector3 side, float yaw, string compass, float bridgeEnd)
    {
        bool throne = compass == "N";
        var road = Group(f.architecture, throne ? "Throne approach" : "Foundry road " + compass);
        int steps = throne ? 3 : 6;
        float stepLength = throne ? 2.2f : 1.44f;
        for (int step = 0; step < steps; step++)
        {
            float top = throne ? -0.08f - 0.09f * step : -0.13f - 0.17f * step;
            var centre = dir * (bridgeEnd + (step + 0.5f) * stepLength);
            // Each tread is a solid course seated in the yard.
            f.Fit(Env + "SM_Env_Dwarf_Floor_02", road, centre + Vector3.up * (YardY - 0.08f),
                At(8, stepLength + 0.12f, top - YardY + 0.08f), yaw);
        }
        // The north treads meet the first course of the throne dais.
        if (throne) return;

        float start = bridgeEnd + steps * stepLength;
        const int Slabs = 8;
        float slabLength = (RoadEnd - start) / Slabs;
        for (int i = 0; i < Slabs; i++)
            for (int hand = -1; hand <= 1; hand += 2)
            {
                var p = dir * (start + (i + 0.5f) * slabLength) + side * (hand * 1.98f);
                f.Fit(Env + "SM_Env_Dwarf_Floor_02", road, p + Vector3.up * (YardY - 0.10f),
                    At(4, slabLength + 0.10f, 0.25f), yaw + (hand > 0 ? 180 : 0));
            }

        var gate = Group(road, "Collapsed furnace gate");
        var end = dir * RoadEnd + Vector3.up * (YardY - 0.12f);
        f.Fit(DFO + "Buildings/SM_Bld_Wall_L_Gate_01", gate, end + dir * 1.2f, At(3.2f, 14f, 8.5f), yaw + 90);
        f.Fit(DFA + "Environment/SM_Env_Cliff_Basalt_02", gate, end - dir * 0.8f,
            At(4.6f, 9.6f, 3.1f), yaw + 90);
        for (int hand = -1; hand <= 1; hand += 2)
        {
            var shoulder = end + side * (hand * 5.2f);
            f.Prop(Tools + "SM_Prop_Hell_Pillar_01", gate, shoulder, yaw + 180, 6.7f);
            f.Prop(Env + "SM_Env_Ore_Pile_01", gate, shoulder - dir * 3.4f, yaw + hand * 58f, 0.75f);
            var fire = shoulder - dir * 5.8f;
            f.Bowl(fire, 1.25f, yaw);
            f.Fx(DR + "FX/FX_Lava_Steam_01", end + side * (hand * 2f) + Vector3.up * 2.8f,
                0.52f, Hex("725843"), 0.17f);
        }
    }

    static void Outskirts(R35FieldKit f)
    {
        const string Basalt = DFA + "Environment/SM_Env_Cliff_Basalt_";
        var shelves = Group(f.architecture, "Slag banks and ruined walls");
        var skyline = Group(f.architecture, "Outer furnace ruins");
        for (int i = 0; i < Out.Length; i++)
        {
            var dir = Out[i];
            var side = Vector3.Cross(Vector3.up, dir);
            float yaw = i * 90f;
            var corner = (dir + side) * (Half + 8.5f) + Vector3.up * (YardY - 0.13f);
            f.Fit(Basalt + "04", shelves, corner, At(7.5f, 16.5f, 5.2f), yaw + 132f);
            f.Fit(Basalt + "03", shelves, corner + (dir + side) * 6.7f,
                At(12f, 18f, 7.7f), yaw + 149f);
            f.Fit(Env + "SM_Env_Ore_Pile_01", shelves, corner - (dir + side) * 4.1f,
                At(4.7f, 6.3f, 1.08f), yaw + 58f);
            for (int hand = -1; hand <= 1; hand += 2)
            {
                // Slag has accumulated at the base of each retaining wall.
                var foot = dir * (Half + 13.8f) + side * (hand * (20.5f + 1.2f * i)) + Vector3.up * (YardY - 0.10f);
                f.Fit(Basalt + "03", shelves, foot, At(6.6f, 13f, 4.2f), yaw + 90 + hand * 13);
                var wall = foot + dir * 5.8f + side * (hand * 2.1f);
                f.Fit(DFO + "Buildings/SM_Bld_Wall_L_Damaged_01", shelves, wall,
                    At(2.2f, 11.6f, 7.4f), yaw + 90 + hand * 12);
                var pillar = wall - dir * 1.15f + side * (hand * 3.9f);
                f.Fit(Tools + "SM_Prop_Hell_Pillar_02", shelves, pillar, At(2.15f, 2.2f, 7.2f), yaw);
                f.Fit(Env + "SM_Env_Hell_Chains_01", shelves, pillar - dir * 1.04f + Vector3.up * 0.4f,
                    At(0.7f, 0.7f, 6.35f), yaw, shadow: false);
                for (int shard = 0; shard < 4; shard++)
                {
                    var p = foot - dir * (4.4f + 1.7f * (shard % 2)) + side * (hand * (shard * 2.3f - 4.1f));
                    f.Fit(Env + "SM_Env_Ore_Pile_02", shelves, p, At(2.1f, 3.3f, 0.56f + 0.19f * shard),
                        yaw + shard * 41, shadow: false);
                }
                f.Fit(DFO + "Environment/SM_Env_Rubble_Brick_01", shelves,
                    foot - dir * 4.8f + side * (hand * 3.5f), At(2.8f, 5.5f, 0.85f), yaw + hand * 37);
                f.Fx(DR + "FX/FX_Lava_Steam_01", wall - dir * 2.6f + Vector3.up * 2.1f,
                    0.62f, Hex("84664E"), 0.14f);

                // Layer irregular cliff shoulders and broken towers behind the yard.
                var far = dir * (71f + i * 2f) + side * (hand * (23f + i * 3f)) + Vector3.up * (YardY - 0.8f);
                f.Fit(Basalt + (hand < 0 ? "01" : "04"), skyline, far, At(17f, 29f, 16f + i * 1.7f), yaw + 90 + hand * 14);
                f.Fit(Basalt + "02", skyline, far + side * (hand * 21f) - dir * 5.4f,
                    At(15f, 24f, 13f + i * 1.6f), yaw + 90 - hand * 21);
                var tower = far + dir * 13.5f + side * (hand * 6.1f);
                f.Fit(DFO + "Buildings/SM_Bld_Corner_Tower_03", skyline, tower,
                    At(8.5f, 10.2f, 27f + 2.1f * i), yaw + 17 * hand);
                f.Fit(Env + "SM_Env_Hell_Pillar_03", skyline, tower + side * (hand * 9.6f) + dir * 4,
                    At(4.2f, 4.5f, 22f), yaw + hand * 28);
            }
        }
        f.notes.Add("Outer yard: four supported bridge approaches, a throne stair, three collapsed furnace gates, slag banks and layered ruins.");
    }

    static void Foundry(R35FieldKit f)
    {
        var mill = Group(f.architecture, "Wheel house");
        var hub = Group(mill, "Axle");
        hub.SetPositionAndRotation(At(-28, 54, 7.6f), Quaternion.Euler(0, 150, 0));
        var turning = Group(hub, "Turning wheel");
        var wheel = f.Prop(Env + "SM_Env_Dwarf_Lava_Wheel_01", turning, hub.position, 0, 14);
        if (wheel)
        {
            var size = BoundsOf(wheel).size;
            wheel.transform.rotation = hub.rotation * Quaternion.Euler(0, size.x < size.z ? 90 : 0, 0);
            wheel.transform.position += hub.position - BoundsOf(wheel).center;
            foreach (var t in wheel.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            var clip = new AnimationClip
            {
                legacy = true,
                wrapMode = WrapMode.Loop,
                frameRate = 30
            };
            for (int c = 0; c < 4; c++)
            {
                var keys = new Keyframe[17];
                for (int k = 0; k < 17; k++)
                {
                    // A continuous quaternion half-angle, including the negative identity at 360 degrees.
                    float a = k * Mathf.PI / 16;
                    keys[k] = new Keyframe(k * 2, c == 2 ? Mathf.Sin(a) : c == 3 ? Mathf.Cos(a) : 0);
                }

                var curve = new AnimationCurve(keys);
                for (int k = 0; k < keys.Length; k++)
                    curve.SmoothTangents(k, 0);
                clip.SetCurve("", typeof(Transform), "localRotation." + "xyzw"[c], curve);
            }

            clip = f.Asset("WheelRevolution", clip, ".anim");
            var anim = turning.gameObject.AddComponent<Animation>();
            anim.AddClip(clip, "Turn");
            anim.clip = clip;
            anim.playAutomatically = true;
            anim.cullingType = AnimationCullingType.AlwaysAnimate;
            f.notes.Add("Great wheel: SM_Env_Dwarf_Lava_Wheel_01; centred, animated axle, 32 s per revolution.");
        }

        f.Prop(Env + "SM_Env_Dwarf_Lava_Wheel_Bracket_01", mill, At(hub.position.x, hub.position.z, YardY) - hub.forward * 3f, 150, 12);
        // The wheel feeds a narrow stone flume back into the north race.
        var head = At(-26, 51);
        var outlet = At(-21, 34.6f);
        var run = outlet - head;
        var middle = (head + outlet) * 0.5f;
        var cross = Vector3.Cross(Vector3.up, run.normalized);
        float fallYaw = Quaternion.LookRotation(run).eulerAngles.y;
        f.Fit(Env + "SM_Env_Dwarf_Floor_02", mill, middle - Vector3.up * 1.15f, At(2.6f, run.magnitude, 1.02f), fallYaw);
        foreach (int bank in new[] { -1, 1 })
            f.Fit(Env + "SM_Env_Dwarf_Floor_02", mill, middle + cross * (1.12f * bank) - Vector3.up * 0.15f, At(0.42f, run.magnitude, 0.23f), fallYaw);
        f.Fit(Env + "SM_Env_Lava_Plane_01", mill, middle - Vector3.up * 0.10f, At(1.95f, run.magnitude, 0.04f), fallYaw, shadow: false);
        f.Fit(Env + "SM_Env_Lava_Flow_01", mill, head - Vector3.up * 0.10f, At(1.45f, 2.5f, 4.7f), fallYaw, shadow: false);
        for (int i = 0; i < MouthLights.Length; i++)
        {
            var p = MouthLights[i];
            float yaw = YawTo(p.x, p.z, 0, 0);
            var rot = Quaternion.Euler(0, yaw, 0);
            var t = Group(f.architecture, "Smelter " + (i + 1));
            f.Prop(i == 1 ? Env + "SM_Env_Dwarf_Forge_Smelter_01" : Env + "SM_Env_Dwarf_Forge_Smelter_02", t, p + Vector3.up * YardY, yaw, i == 1 ? 11 : 9);
            for (int k = 0; k < 3; k++)
            {
                var q = p + rot * At(-8 + k * 4, -8, -1.1f);
                f.Fit(Env + "SM_Env_Dwarf_Lava_Duct_Pillar_01", t, q, At(2.7f, 3.1f, 10 + 2 * k), yaw);
                f.Prop(Tools + "SM_Prop_Ore_Insert_Large_01", t, p + rot * At(7 + k * 1.8f, 2, YardY), yaw, R(0.55f, 1.2f));
            }

            f.Fit(Env + "SM_Env_Dwarf_Lava_Duct_01", t, p + rot * At(0, 5, -0.5f), At(3, 9, 2), yaw);
            f.Fit(Env + "SM_Env_Lava_Plane_01", t, p + rot * At(0, 9, -0.81f), At(5, 6, 0.1f), yaw, shadow: false);
            f.Fit(Env + "SM_Env_Lava_Flow_01", t, p + rot * At(0, 8, -0.83f), At(1.35f, 3.2f, 1.5f), yaw, shadow: false);
            f.Prop(Tools + "SM_Prop_Dwarf_Cart_01", t, p + rot * At(8, 4, YardY), yaw + 28, 1.7f);
            f.Prop(Tools + "SM_Prop_Anvil_01", t, p + rot * At(-7, 4, YardY), yaw + 72, 1.4f);
            for (int k = 0; k < 3; k++)
            {
                var bench = p + rot * At(-8 + k * 2f, 6, YardY);
                f.Fit(Env + "SM_Env_Dwarf_Floor_02", t, bench, At(1.7f, 2f, 0.78f), yaw);
                f.Prop(k == 1 ? Tools + "SM_Prop_Forge_Hammer_02" : Tools + "SM_Prop_Forge_Tongs_01", t, bench + Vector3.up * 0.78f, yaw + 26 + k * 37, 0.24f, false);
                f.Prop(DFO + "Props/SM_Prop_Chain_Pile_02", t, bench + rot * At(0, 1.5f), yaw + 14, 0.32f, false);
            }
        }

        f.Prop(DFO + "Vehicles/SM_Veh_Fire_Siphon_01", f.props, At(42, -17, YardY), -65, 4.65f);
        f.Prop(Tools + "SM_Prop_Dwarf_Crane_01", f.architecture, At(-57, -24, YardY), 135, 12.4f);
        var dais = Group(f.architecture, "The Tyrant's seat");
        for (int i = 0; i < 4; i++)
            f.Fit(Env + "SM_Env_Dwarf_Floor_04", dais, At(0, 52 + i * 0.5f, YardY - 0.04f + i * 0.78f),
                At(11 - i, 20 - i * 2.2f, 0.88f), 90);
        f.Prop(DFO + "Props/SM_Prop_Throne_01", dais, At(0, 54, 2.02f), 180, 6.2f);
        foreach (int side in new[] { -1, 1 })
        {
            f.Prop(Tools + "SM_Prop_Hell_Fountain_01", dais, At(side * 9, 53, YardY), 180, 4.7f);
            f.Prop(DFA + "Props/SM_Prop_Flag_Dark_Damaged_02", dais, At(side * 6.4f, 58, YardY), side * 15, 8.2f);
            f.Prop(Env + "SM_Env_Dwarf_Pillar_03", dais, At(side * 8, 61, YardY), 180, 13.3f);
            f.Fit(Env + "SM_Env_Dwarf_Floor_02", dais, At(side * 5.7f, 48, 0.44f), At(2.5f, 2.7f, 0.84f), 90);
            f.Bowl(At(side * 5.7f, 48, 1.24f), 2);
        }

        var debris = Group(f.props, "Castings and clinker");
        for (int i = 0; i < 72; i++)
        {
            float x = R(-29, 29), z = R(-29, 29);
            if (Edge(x, z) > -1.4f || Mathf.Min(Mathf.Abs(x), Mathf.Abs(z)) < 3.9f || x * x + z * z < 100)
                continue;
            f.Prop(i % 4 == 0 ? DFO + "Props/SM_Prop_Chain_Pile_01" : DFO + "Environment/SM_Env_Rubble_Brick_01", debris, At(x, z), R(0, 360), R(0.07f, 0.19f), false);
        }

        for (int i = 0; i < 44; i++)
        {
            var d = Quaternion.Euler(0, i * 360f / 44 + R(-3, 3), 0) * Vector3.forward;
            var p = d * R(84, 112) - Vector3.up * 3;
            float yaw = R(0, 360), height = R(11, 25);
            // Cut two saddles in the distant ridge behind the throne and the wheel.
            if (d.z > 0.75f && (Mathf.Abs(d.x) < 0.13f || Mathf.Abs(d.x + 0.38f) < 0.14f))
                height *= 0.36f;
            f.Prop(DFA + "Environment/SM_Env_Cliff_Basalt_01", f.architecture, p, yaw, height);
        }
    }

    static void CourtMarkers(R35FieldKit f)
    {
        var bm = f.bm;
        bm.centre = Vector3.zero;
        bm.radius = 28.5f;
        bm.halfExtents = Vector2.one * Half;
        bm.heroStart = f.Mark("HeroStart", At(0, -18), Vector3.forward);
        bm.captainSpot = f.Mark("CaptainSpot", At(0, 16), Vector3.back);
        f.Mark("Banner", Vector3.zero, Vector3.forward);
        bm.stairSpawns = Out.Select((d, i) => f.Mark("Spawn_Stair_" + Compass[i], d * Half, -d)).ToArray();
        bm.stairFeet = Out.Select((d, i) => f.Mark("StairFoot_" + Compass[i], d * (Half + 8.2f), -d)).ToArray();
        bm.edgeSpawns = bm.stairSpawns;
        bm.gate = bm.stairSpawns[0];
        bm.archerSpots = new[] { -22, -15, -8, 8, 15, 22 }.Select((x, i) => f.Mark($"ArcherSpot_{i + 1:00}", At(x, 25.5f), Vector3.back)).ToArray();
        bm.graveSpawns = Scars.Select((p, i) => f.Mark($"Spawn_Grave_{i + 1:00}", p, -p)).ToArray();
    }

    // All light, weather, ember and steam settings for the normal-tier court.
    internal static void ApplyFurnaceHaze()
    {
        RenderSettings.fogColor = new Color(0.22f, 0.11f, 0.05f);
        RenderSettings.ambientSkyColor = new Color(0.12f, 0.10f, 0.08f);
        RenderSettings.ambientEquatorColor = new Color(0.15f, 0.11f, 0.08f);
        RenderSettings.ambientGroundColor = new Color(0.15f, 0.086f, 0.045f);
        RenderSettings.reflectionIntensity = 0.2f;
    }

    static void FurnaceNight(R35FieldKit f)
    {
        f.Night("B3AB9E", 0.70f, "FF9A4F", "C76B2E", "382014", 68, 310, 155, 0.12f, 1.52f, -0.16f);
        ApplyFurnaceHaze();
        foreach (var p in f.flames)
        {
            var fire = f.Fx(DFO + "FX/FX_Fire_01", p, 0.66f, Hex("FF852E"), 0.83f);
            if (fire)
                foreach (var ps in fire.GetComponentsInChildren<ParticleSystem>())
                {
                    var main = ps.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                }
            PointLight(f.lights, "Bridge and throne fire", p + Vector3.up * 0.70f, Hex("FFD49B"), 12, 22);
        }

        foreach (var p in MouthLights)
        {
            var vapour = f.Fx(DR + "FX/FX_Lava_Steam_01", p + Vector3.up * 7, 0.48f, Hex("635449"), 0.15f);
            if (vapour)
                foreach (var ps in vapour.GetComponentsInChildren<ParticleSystem>())
                {
                    var main = ps.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    main.startSize = new ParticleSystem.MinMaxCurve(1.1f, 2.2f);
                    main.startLifetime = 2.2f;
                    main.maxParticles = 7;
                    var shape = ps.shape;
                    shape.scale = Vector3.one;
                    shape.radius = 0.35f;
                }
            f.Fx(DR + "FX/FX_Dust_Embers_Large_01", p + Vector3.up * 3, 0.48f, Hex("FF9D3B"), 0.6f);
            PointLight(f.lights, "Smelter mouth", p + Vector3.up * 3, Hex("FF8938"), 18, 48);
        }

        foreach (var s in Scars)
            PointLight(f.lights, "Ember under the stone", s + Vector3.up * 0.55f, Hex("FFC47A"), 6, 3.8f, false);
        CourtBowls(f);

        for (int i = 0; i < 8; i++)
        {
            var p = Vector3.Lerp(Corner(i, 2.7f), Corner(i + 1, 2.7f), 0.27f);
            f.Fx(DR + "FX/FX_Lava_Bubbles_01", p - Vector3.up * 0.05f, 0.38f, Melt, 0.74f);
            PointLight(f.lights, "Race spill", p + Vector3.up * 0.95f, Hex("FF7F31"), 12, 28, false);
        }

        PointLight(f.lights, "Throne backlight", At(1, 59, 5.6f), Hex("FF883B"), 19, 79, false);
        PointLight(f.lights, "Throne fire on iron", At(-4.8f, 50, 4.2f), Hex("FFD298"), 13, 42, false);
        PointLight(f.lights, "Furnace under wheel", At(-26, 49, 4.9f), Hex("FF8637"), 19, 118, false);
        PointLight(f.lights, "Fire on the seal", At(-2, 1, 4.3f), Hex("FFD59A"), 12, 14, false);
    }

    static void CourtBowls(R35FieldKit f)
    {
        var skin = f.Paint("CoalBed", 128, 128, (u, v) =>
        {
            float coarse = Mathf.PerlinNoise(5 + u * 8, 24 + v * 8);
            float chip = Mathf.PerlinNoise(13 + u * 24, 53 + v * 24);
            float split = SS(0.12f, 0.025f, Mathf.Abs(coarse + 0.16f * chip - 0.60f));
            return Color.Lerp(Crust * (0.6f + chip * 0.5f), Hot, split * (0.48f + 0.50f * chip));
        });
        var embers = Lit(f.key + "_CoalBed", Color.white, 0.12f, tex: skin);
        SurfaceEmission(embers, skin);
        var mesh = f.Grid("CoalBed", 32, 4, (u, v) =>
        {
            float a = u * Mathf.PI * 2, r = v * (0.49f + 0.012f * Mathf.Sin(5 * a));
            return At(r * Mathf.Sin(a), r * Mathf.Cos(a), 0.35f - 0.025f * v);
        });
        var uv = mesh.uv;
        var vertices = mesh.vertices;
        for (int i = 0; i < uv.Length; i++)
            uv[i] = new Vector2(0.5f + vertices[i].x, 0.5f + vertices[i].z);
        mesh.uv = uv;
        mesh.RecalculateTangents();
        EditorUtility.SetDirty(mesh);
        foreach (var dir in Out)
            foreach (int hand in new[] { -1, 1 })
            {
                var p = dir * BowlDepth + Vector3.Cross(Vector3.up, dir) * (hand * BowlOffset);
                // Sink the pedestal and leave the open iron cup and its coal bed above the paving.
                f.Fit(DFO + "Props/SM_Prop_Brazier_04", f.props, p - Vector3.up * 1.11f, At(1.48f, 1.48f, 1.47f), hand * 22);
                f.MeshObject("Coals in the fire pit", f.props, mesh, embers).transform.position = p;
                PointLight(f.lights, "Banked forge coals", p - dir * 0.7f + Vector3.up * 1.35f, Hex("FFDBA2"), 15, 42, false);
            }
    }

    static List<string> CameraRule(R35FieldKit f)
    {
        var bad = new List<string>();
        int examined = 0;
        float highest = 0;
        foreach (var r in f.root.GetComponentsInChildren<MeshRenderer>())
        {
            if (!r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
                continue;
            var b = r.bounds;
            if (b.max.y <= 0)
                continue;
            float near = Edge(Mathf.Clamp(0, b.min.x, b.max.x), Mathf.Clamp(0, b.min.z, b.max.z));
            examined++;
            if (near <= 0)
                highest = Mathf.Max(highest, b.max.y);
            if (near <= 0 && b.max.y > 0.50f || near > 0 && near < 15 && b.max.y > Mathf.Max(0.5f, near) + 0.05f)
                bad.Add($"Camera rule: {r.name} at {b.center:F2}, nearest edge {near:F2} m, top {b.max.y:F2} m");
        }

        f.notes.Add($"Camera rule: {examined} above-floor renderer bounds; highest inside {highest:F2} m; {bad.Count} violations.");
        return bad;
    }
}
