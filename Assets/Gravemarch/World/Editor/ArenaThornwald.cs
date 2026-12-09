using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static R35FieldKit;
using static WorldKit;
using static ArenaDemon;
using Object = UnityEngine.Object;

/// Thornwald (Hex). A lantern-lit ride winds through two glades under the hag-tree.
/// Low briar and mushrooms dress the leaf mould. Wattle, roots and mangroves close in around the rim.
/// Build: Tools\RunUnity.ps1 -Method ArenaThornwald.Build   (all three: ArenaDemon.BuildAll)
public static class ArenaThornwald
{
    const float RideHalf = 4f;
    const float BriarTarget = 0.60f;
    static readonly Color Amber = Hex("FFB45A"), Sulphur = Hex("D8C040"), Ember = Hex("E8963A");
    static readonly Vector3 GladeS = At(RideX(-17f), -17f), GladeN = At(RideX(17f), 17f);
    const float GladeSR = 5f, GladeNR = 6f;
    static float clearT = 0.3f;                 // clearing threshold, calibrated in Build to hit BriarTarget
    static Vector3[] graves = new Vector3[0];
    static R35FieldKit current;

    static readonly string[] ThornCards = { FEnv + "SM_Env_Thorns_01", FEnv + "SM_Env_Thorns_02", FEnv + "SM_Env_Thorns_03", FEnv + "SM_Env_Thorns_04", FEnv + "SM_Env_Thorns_05", FEnv + "SM_Env_Thorns_06", FEnv + "SM_Env_Thorns_07" };
    static readonly string[] DeadBush = { FEnv + "SM_Env_Bush_Dead_01", FEnv + "SM_Env_Bush_Dead_02", FEnv + "SM_Env_Bush_Dead_03", FEnv + "SM_Env_Bush_Dead_04" };
    static readonly string[] Brambles = { DRE + "SM_Env_Bramble_01", DRE + "SM_Env_Bramble_02", DRE + "SM_Env_Bramble_03" };
    static readonly string[] Ferns = { Env + "SM_Env_Plant_Fern_01", Env + "SM_Env_Plant_Fern_02" };
    static readonly string[] Mushrooms = { DD + "SM_Env_Mushroom_Small_01", DD + "SM_Env_Mushroom_Small_02", DD + "SM_Env_Mushroom_Small_03", DD + "SM_Env_Mushroom_Patch_01", DD + "SM_Env_Mushroom_Patch_02" };
    static readonly string[] Mangroves = { SWM + "SM_Env_Tree_Mangrove_01", SWM + "SM_Env_Tree_Mangrove_02", SWM + "SM_Env_Tree_Mangrove_03" };
    static readonly string[] DeadTrees = { Env + "SM_Env_Tree_Dead_01", Env + "SM_Env_Tree_Dead_02", Env + "SM_Env_Tree_Dead_03", Env + "SM_Env_Tree_Dead_04" };
    static readonly string[] Webs = { DRE + "SM_Env_SpiderWeb_01", DRE + "SM_Env_SpiderWeb_02", DRE + "SM_Env_SpiderWeb_03", DRE + "SM_Env_SpiderWeb_04", DRE + "SM_Env_SpiderWeb_05", DRE + "SM_Env_SpiderWeb_06" };
    static readonly string[] Flags = { Props + "SM_Prop_Flag_Witch_01", Props + "SM_Prop_Flag_Witch_02", Props + "SM_Prop_Flag_Witch_03", Props + "SM_Prop_Flag_Witch_Damaged_01", Props + "SM_Prop_Flag_Witch_Damaged_02" };

    // ------------------------------------------------------------------ the ride and the briar (one function for paint and props)

    internal static float RideX(float z) => 9f * Mathf.Sin(2f * Mathf.PI * z / 58f);
    static float RideSlope(float z) => 9f * 2f * Mathf.PI / 58f * Mathf.Cos(2f * Mathf.PI * z / 58f);
    static float RideDist(float x, float z) { float s = RideSlope(z); return Mathf.Abs(x - RideX(z)) / Mathf.Sqrt(1 + s * s); }

    /// How open the ground is (1 = ride, glade or clearing; 0 = briar), before the clearings.
    static float Way(float x, float z)
    {
        float wob = (N(x, z, 0.35f, 13, 71) - 0.5f) * 0.9f;
        float ride = SS(RideHalf + 0.7f, RideHalf - 0.5f, RideDist(x, z) + wob) * SS(3f, 0f, Edge(x, z));
        float gs = SS(GladeSR + 0.8f, GladeSR - 0.6f, Vector2.Distance(new Vector2(x, z), new Vector2(GladeS.x, GladeS.z)) + wob);
        float gn = SS(GladeNR + 0.8f, GladeNR - 0.6f, Vector2.Distance(new Vector2(x, z), new Vector2(GladeN.x, GladeN.z)) + wob);
        // The north and south lanes carry the pale dirt out to the stairs.
        float lanes = 0;
        foreach (var o in new[] { Vector3.forward, Vector3.back })
        {
            float along = x * o.x + z * o.z, across = Mathf.Abs(x * o.z - z * o.x);
            if (along > Rad - 3) lanes = Mathf.Max(lanes, SS(Mouth + 1.2f, Mouth - 0.4f, across + wob));
        }
        return Mathf.Max(Mathf.Max(ride, lanes), Mathf.Max(gs, gn));
    }

    static float Clearing(float x, float z) => SS(clearT + 0.05f, clearT - 0.05f, N(x, z, 0.12f, 57, 23) * 0.8f + N(x, z, 0.5f, 5, 91) * 0.2f);

    /// Briar cover for the floor paint and loose dressing.
    internal static float Briar(float x, float z) => 1f - Mathf.Max(Way(x, z), Clearing(x, z));

    static float FloorBriarShare()
    {
        double sum = 0; int n = 0;
        for (float x = -Rad; x <= Rad; x += 0.75f)
            for (float z = -Rad; z <= Rad; z += 0.75f)
                if (Edge(x, z) < 0) { sum += Briar(x, z); n++; }
        return (float)(sum / Mathf.Max(1, n));
    }

    static void Calibrate(R35FieldKit f)
    {
        float lo = 0f, hi = 0.8f;
        for (int i = 0; i < 18; i++)
        {
            clearT = (lo + hi) * 0.5f;
            if (FloorBriarShare() > BriarTarget) lo = clearT; else hi = clearT;
        }
        clearT = (lo + hi) * 0.5f;
        f.notes.Add($"Briar: clearing threshold {clearT:F3}, briar share of the floor {FloorBriarShare():P1} (target {BriarTarget:P0}); ride {2 * RideHalf:0} m.");
    }

    // ------------------------------------------------------------------ build

    public static void Build()
    {
        var f = new R35FieldKit("Thornwald", "thornwald", "Thornwald", "Arena", 52201, "A52");
        current = f;
        System.IO.Directory.CreateDirectory(WorkDir);
        Calibrate(f);
        graves = PickInBriar(new[] { (70f, 12f), (250f, 12.5f), (120f, 21f), (300f, 21f), (200f, 22f), (40f, 23f) }, GladeS, 7f);
        var archers = PickInBriar(new[] { (35f, 22.5f), (100f, 22.5f), (150f, 22.5f), (215f, 22.5f), (270f, 22.5f), (325f, 22.5f) }, GladeS, 6f)
            .Select(p => Bearing(p.x, p.z)).ToArray();
        Ground(f, "WoodFloor", Surface, Grounds, 0.1f);
        RimWalls(f);
        Bank(f, BankPaint);
        WattleRim(f);
        Lanes(f, LaneDress, 2.3f);
        BriarPatches(f);
        RideLanterns(f);
        HagTree(f);
        Wood(f);
        Markers(f, GladeS, GladeN, graves, archers, 22.5f);
        Night(f, new NightLook
        {
            key = "C4CCD6", keyPower = 0.34f, keyEuler = new Vector3(42, 150, 0),
            rim = "FFB45A", rimPower = 0.30f, rimEuler = new Vector3(14, 195, 0),
            fill = "6A4A30", fillPower = 0.18f,
            ambSky = "2E2620", ambEquator = "36261A", ambGround = "1A120C", fog = "2A1A10", fogStart = 32f, fogEnd = 160f,
            skyTop = "0C0908", skyHorizon = "2A1A10", skyGlow = "5A3418", glowBearing = 15, glowWidth = 0.4f,
            grade = new Grade
            {
                exposure = 0.34f, saturation = 14, contrast = 20,
                shadows = new Vector4(1.0f, 0.98f, 0.95f, 0), highlights = new Vector4(1.05f, 1.0f, 0.92f, 0),
                bloom = 0.55f, bloomThreshold = 1.0f, bloomScatter = 0.6f, bloomTint = new Color(1f, 0.86f, 0.66f),
                vignette = 0.3f, vignetteColor = Hex("070504")
            }
        });
        Finish(f, "thornwald", probes: new[] { Vector3.zero, GladeS, GladeN, At(-20, 8) });
    }

    /// Planned (bearing, radius) spots nudged into thick briar, clear of the hero's glade and of each other.
    static Vector3[] PickInBriar((float deg, float r)[] plan, Vector3 avoid, float avoidR)
    {
        var got = new List<Vector3>();
        foreach (var (deg, r) in plan)
        {
            Vector3 best = Polar(deg, r); float bestS = -1;
            for (int k = 0; k <= 12 && bestS < 0.95f; k++)
                foreach (int sgn in new[] { 1, -1 })
                    foreach (float dr in new[] { 0f, -2f, 2f })
                    {
                        var p = Polar(deg + sgn * k * 3f, Mathf.Min(r + dr, Rad - 5f));
                        if (Vector3.Distance(p, avoid) < avoidR || got.Any(q => Vector3.Distance(q, p) < 6f)) continue;
                        float s = Briar(p.x, p.z);
                        if (s > bestS) { bestS = s; best = p; }
                    }
            got.Add(best);
        }
        return got.ToArray();
    }

    // ------------------------------------------------------------------ the floor: pale ride, copper leaves, black thorn over leaf-mould

    static (Color albedo, Color glow) Surface(float x, float z)
    {
        float d = Edge(x, z);
        float grit = N(x, z, 3.1f, 42, 12), fine = N(x, z, 1.2f, 17, 64), mid = N(x, z, 0.2f, 31, 77), big = N(x, z, 0.04f, 91, 3);
        float b = Briar(x, z), way = Way(x, z);
        // the ride: packed pale earth, trodden in two lines, copper leaves pressed into it
        var earth = Color.Lerp(Hex("7E6444"), Hex("9A7C54"), mid * 0.5f + fine * 0.3f + grit * 0.2f);
        float rd = RideDist(x, z);
        earth = Color.Lerp(earth, Hex("6A5236"), SS(0.7f, 0.2f, Mathf.Abs(rd - 1.3f)) * 0.3f * way);   // the two trodden lines
        float leaf = SS(0.62f, 0.8f, N(x, z, 2.6f, 7, 3) * 0.7f + grit * 0.3f);
        earth = Color.Lerp(earth, Color.Lerp(Hex("8A4E24"), Hex("A8622C"), grit), leaf * 0.6f);
        earth = Color.Lerp(earth, Hex("5A3E24"), SS(0.62f, 0.85f, big) * 0.3f);
        // a clearing that is not the ride: leaf litter, darker and unlit
        var litter = Color.Lerp(Hex("3A2616"), Hex("6A4024"), fine * 0.5f + grit * 0.5f);
        litter = Color.Lerp(litter, Hex("8A4E24"), leaf * 0.5f);
        var open = Color.Lerp(litter, earth, SS(0.2f, 0.8f, way));
        // the briar floor: black leaf-mould, thorn litter, a few dull copper leaves
        var mould = Color.Lerp(Hex("14110E"), Hex("2A1C12"), fine * 0.5f + mid * 0.3f + grit * 0.2f);
        mould = Color.Lerp(mould, Hex("5A3418"), SS(0.8f, 0.92f, N(x, z, 3.7f, 3, 33)) * 0.45f);
        mould = Color.Lerp(mould, Hex("0C0A08"), SS(0.55f, 0.8f, N(x, z, 1.6f, 61, 6)) * 0.5f);
        // the tangle: thin ridged strands of black-brown thorn and copper briar stems over the mould
        float s1 = 1f - Mathf.Abs(2f * N(x * 0.8f + z * 0.6f, z * 0.8f - x * 0.6f, 1.4f, 11, 5) - 1f);
        float s2 = 1f - Mathf.Abs(2f * N(x, z, 2.3f, 71, 29) - 1f);
        mould = Color.Lerp(mould, Hex("4A2C18"), SS(0.9f, 0.97f, s1) * 0.7f);
        mould = Color.Lerp(mould, Hex("6A3A1C"), SS(0.92f, 0.98f, s2) * 0.55f);
        var c = Color.Lerp(open, mould, SS(0.25f, 0.75f, b + (grit - 0.5f) * 0.15f));
        // rift scars at the graves: charred, a dull amber in the crack (never red)
        var g = Color.black;
        foreach (var s in graves)
        {
            float ds = Vector2.Distance(new Vector2(x, z), new Vector2(s.x, s.z)) + (N(x, z, 0.8f, s.x, s.z) - 0.5f) * 1.6f;
            if (ds > 3f) continue;
            c = Color.Lerp(c, Hex("0E0A08"), SS(2.5f, 1.0f, ds) * 0.85f);
            float glow = SS(1.1f, 0.2f, ds) * SS(0.45f, 0.75f, N(x, z, 2.3f, 3, 9) * 0.6f + grit * 0.4f) * 0.35f;
            if (glow > g.maxColorComponent) g = Ember * glow;
        }
        c *= 0.92f + 0.16f * big;
        if (d > -0.5f)
        {
            var bankFoot = Color.Lerp(Hex("1E140C"), Hex("3E2816"), fine * 0.6f + grit * 0.4f);
            var outside = Color.Lerp(bankFoot, c, LaneF(x, z) * 0.95f);
            c = Color.Lerp(c, outside, SS(-0.5f, 2.5f, d + (grit - 0.5f) * 1.2f));
            g *= 1 - SS(0, 1.5f, d);
        }
        return (c, g);
    }

    static Color Grounds(float x, float z)
    {
        float d = Edge(x, z);
        if (d < 16f) return Surface(x, z).albedo;
        float fine = N(x, z, 1.1f, 17, 64), mid = N(x, z, 0.08f, 3, 3);
        var mould = Color.Lerp(Hex("120E0A"), Hex("3A2616"), mid * 0.6f + fine * 0.4f);
        mould = Color.Lerp(mould, Hex("6A3A1C"), SS(0.7f, 0.88f, N(x, z, 0.6f, 7, 7)) * 0.35f);
        var near = Surface(Mathf.Clamp(x, -60, 60), Mathf.Clamp(z, -60, 60)).albedo;
        return Color.Lerp(near, mould, SS(16f, 22f, d));
    }

    static Color BankPaint(float x, float z, float deg, float dd)
    {
        float a = N(x, z, 0.3f, 3, 3), b = N(x, z, 1.2f, 9, 9), g = N(x, z, 4f, 21, 21);
        var c = Color.Lerp(Hex("1A120C"), Hex("3E2816"), a * 0.55f + b * 0.3f + g * 0.15f);
        c = Color.Lerp(c, Hex("7A4420"), SS(0.72f, 0.9f, g) * 0.35f);
        return c;
    }

    // ------------------------------------------------------------------ the briar: knee-high pieces where Briar() is thick

    static void BriarPatches(R35FieldKit f)
    {
        var g = Group(f.props, "Briar");
        int n = 0, tris = 0;
        for (float x = -Rad - 10; x <= Rad + 10; x += 1.1f)
            for (float z = -Rad - 10; z <= Rad + 10; z += 1.1f)
            {
                float px = x + R(-0.6f, 0.6f), pz = z + R(-0.6f, 0.6f), d = Edge(px, pz);
                if (d > -0.4f && LaneF(px, pz) < 0.5f) continue;        // inside the floor, or on a lane floor
                if (d > 9f) continue;
                if (graves.Any(s => Vector3.Distance(s, At(px, pz)) < 2.2f)) continue;
                float s = Briar(px, pz);
                if (s < 0.78f || R(0, 1) > 0.86f) continue;
                var p = At(px, pz);
                float roll = R(0, 1);
                GameObject go;
                if (roll < 0.34f) go = f.Fit(Pick(ThornCards), g, p, new Vector3(R(0.3f, 0.8f), R(0.42f, 0.72f), R(1.4f, 2.3f)), R(0, 360), R(-35f, 35f), false);
                else if (roll < 0.44f) go = f.Prop(Pick(DeadBush), g, p, R(0, 360), R(0.5f, 0.74f));
                else if (roll < 0.72f) go = f.Fit(Pick(Brambles), g, p, new Vector3(R(1.1f, 1.7f), R(0.5f, 0.74f), R(1.1f, 1.7f)), R(0, 360));
                else if (roll < 0.92f) go = f.Prop(Pick(Ferns), g, p, R(0, 360), R(0.4f, 0.6f));
                else go = f.Fit(Pick(Brambles), g, p, new Vector3(R(1.1f, 1.7f), R(0.5f, 0.74f), R(1.1f, 1.7f)), R(0, 360));   // (swamp Bush_Bramble is 3k triangles a piece)
                if (!go) continue;
                // Put removes prefab colliders. Seat the remaining foliage below the knee.
                var bounds = BoundsOf(go);
                if (bounds.size.y > 0.52f)
                    FitHeight(go, 0.52f);
                go.transform.position += Vector3.up * (-0.04f - BoundsOf(go).min.y);
                n++;
                tris += go.GetComponentsInChildren<MeshFilter>().Where(m => m.sharedMesh).Sum(m => m.sharedMesh.triangles.Length / 3);
            }
        f.notes.Add($"Briar pieces: {n}, {tris} triangles (static, batched in the player).");
        // mushrooms where the briar meets the open ground
        var m = Group(f.props, "Mushrooms");
        int k = 0, tries = 0;
        while (k < 40 && tries++ < 4000)
        {
            float x = R(-Rad, Rad), z = R(-Rad, Rad);
            if (Edge(x, z) > -0.8f) continue;
            float s = Briar(x, z);
            if (s < 0.4f || s > 0.75f) continue;
            var go = f.Prop(Pick(Mushrooms), m, At(x, z), R(0, 360), R(0.14f, 0.3f), false);
            if (go) k++;
        }
    }

    // ------------------------------------------------------------------ amber lanterns set on the ground along the ride

    static void RideLanterns(R35FieldKit f)
    {
        var g = Group(f.props, "Ride lanterns");
        int n = 0, side = 1;
        for (float z = -26f; z <= 26f; z += 4.6f)
        {
            float s = RideSlope(z), len = Mathf.Sqrt(1 + s * s);
            var c = At(RideX(z), z);
            var nrm = new Vector3(1, 0, -s) / len;
            var p = c + nrm * side * (RideHalf + 0.5f);
            side = -side;
            if (Edge(p.x, p.z) > -1.5f) continue;
            if (Vector3.Distance(p, GladeS) < GladeSR - 0.5f || Vector3.Distance(p, GladeN) < GladeNR - 0.5f) continue;
            Lantern(f, g, p, 7.5f, 3.6f);
            n++;
        }
        // the glades: a ring of lanterns at each one's edge
        foreach (var (gc, gr, count) in new[] { (GladeS, GladeSR, 4), (GladeN, GladeNR, 5) })
            for (int i = 0; i < count; i++)
            {
                var p = gc + Polar(i * 360f / count + 20f, gr + 0.4f);
                if (Edge(p.x, p.z) > -1.5f) continue;
                Lantern(f, g, p, 8f, 3.2f);
                n++;
            }
        f.notes.Add($"Ride lanterns: {n} on the ground (amber), each with a point light.");
    }

    static void Lantern(R35FieldKit f, Transform g, Vector3 p, float range, float power)
    {
        var go = f.Prop(DRP + "SM_Prop_Camp_Lantern_01", g, p, R(0, 360), 0.48f, false);
        if (!go) return;
        var b = BoundsOf(go);
        Flame(f, Fx + "FX_Candle_Flame_01", new Vector3(b.center.x, b.min.y + b.size.y * 0.45f, b.center.z), 0.6f, Amber);
        PointLight(f.lights, "Ride lantern", new Vector3(p.x, 1.1f, p.z), Amber, range, power);
    }

    // ------------------------------------------------------------------ the rim: a low wattle and dry-stone line

    static void WattleRim(R35FieldKit f)
    {
        var rim = Group(f.architecture, "Wattle line");
        for (float deg = 0; deg < 360; deg += R(5.2f, 6.6f))
        {
            if (ToMouth(deg) < 11f) continue;
            P(f, Pick(Props + "SM_Prop_Barricade_01", Props + "SM_Prop_Barricade_02", Props + "SM_Prop_Barricade_03", Props + "SM_Prop_Barricade_04"), rim, Polar(deg, Rad + 1.0f), deg + 90 + R(-8, 8), R(0.85f, 1.1f));
        }
        // the hollow-way mouths: roots and witch flags either side of every stair
        for (int i = 0; i < 4; i++)
        {
            float laneDeg = i * 90;
            foreach (int hand in new[] { -1, 1 })
            {
                P(f, Pick(SWM + "SM_Env_Swamp_Tree_Root_Preset_01", SWM + "SM_Env_Swamp_Tree_Root_Preset_02"), rim, Polar(laneDeg + hand * 14f, Rad + 4f), R(0, 360), R(2.2f, 3f));
                P(f, Pick(Flags), rim, Polar(laneDeg + hand * 11.5f, Rad + 2.2f), laneDeg + 180, R(2.2f, 2.8f), false);
            }
        }
    }

    static void LaneDress(Transform t, Vector3 p, float s, float laneYaw)
    {
        var f = current;
        float roll = R(0, 1);
        if (roll < 0.3f) P(f, Pick(SWM + "SM_Env_Swamp_Tree_Root_Preset_01", SWM + "SM_Env_Swamp_Tree_Root_Preset_02"), t, p, R(0, 360), Mathf.Min(1.2f + s * 0.15f, 3f));
        else if (roll < 0.5f) P(f, Pick(DeadBush), t, p, R(0, 360), R(0.8f, 1.2f));
        else if (roll < 0.7f) P(f, Pick(Ferns), t, p, R(0, 360), R(0.6f, 0.9f));
        else if (roll < 0.85f) P(f, Pick(DeadTrees), t, p, R(0, 360), Mathf.Min(1.5f + s * 0.25f, 4f));
        else P(f, Pick(Mushrooms), t, p, R(0, 360), R(0.25f, 0.45f), false);
        if (s > 2f && s < 3.5f) Lantern(f, t, p + Vector3.right * 0.01f, 8f, 3.4f);
    }

    // ------------------------------------------------------------------ north: the hag-tree, the stone table, two cauldrons of witchfire

    static void HagTree(R35FieldKit f)
    {
        var g = Group(f.architecture, "The hag-tree");
        float bearing = Bearing(GladeN.x, GladeN.z);       // straight behind the northern glade
        var tree = f.Prop(DRE + "SM_Env_Tree_Big_01", g, Polar(bearing, 40f), bearing + 180, 13.5f);
        if (tree) { Push(tree); var b = BoundsOf(tree); f.notes.Add($"Hag-tree at {b.center:F1}, size {b.size:F1}, nearest edge {Near(b):F1} m."); }
        var second = f.Prop(DRE + "SM_Env_Tree_Big_02", g, Polar(bearing - 32f, 50f), R(0, 360), 12f);
        if (second) Push(second);
        // the table and the cauldrons between the glade and the tree, low enough for the rule at the rim
        var tableAt = Polar(bearing, Rad + 3.2f);
        var table = P(f, FProps + "SM_Prop_Altar_01", g, tableAt, bearing + 90, 0.66f);
        foreach (int hand in new[] { -1, 1 })
        {
            var cp = Polar(bearing + hand * 7.5f, Rad + 2.6f);
            var c = P(f, Pick(FProps + "SM_Prop_Cauldron_01", FProps + "SM_Prop_Cauldron_02"), g, cp, R(0, 360), 0.62f);
            if (!c) continue;
            var cb = BoundsOf(c);
            var top = new Vector3(cb.center.x, cb.max.y - 0.05f, cb.center.z);
            Flame(f, PFX + "FX_Fire_Small_02", top, 0.45f, Sulphur, 0.9f);
            PointLight(f.lights, "Witchfire", top + Vector3.up * 0.7f - Polar(bearing, 0.8f), Sulphur, 9f, 4.5f);
        }
        // charms on the table, bones at the roots
        if (table)
        {
            var tb = BoundsOf(table);
            for (int i = 0; i < 3; i++)
                f.Prop(DRP + "SM_Prop_Charm_0" + (1 + i), g, new Vector3(tb.center.x + R(-0.7f, 0.7f), tb.max.y, tb.center.z + R(-0.3f, 0.3f)), R(0, 360), R(0.25f, 0.4f), false);
        }
        // the tree lit from the glade so camera C reads its trunk, roots and the hung charms
        PointLight(f.lights, "Hag-tree lantern light", Polar(bearing, Rad + 5f, 2.5f), Amber, 16f, 7f);
        if (tree)
        {
            Hang(f, tree, g, new[] { DRP + "SM_Prop_Charm_Hanging_01", DRP + "SM_Prop_Charm_Hanging_02", DRP + "SM_Prop_Charm_Hanging_03" }, 14, 0.6f, 1.1f);
            Hang(f, tree, g, new[] { FProps + "SM_Prop_Skull_Hanging_01" }, 4, 1.0f, 1.4f);
        }
        foreach (int hand in new[] { -1, 1 })
            P(f, Pick(Flags), g, Polar(bearing + hand * 13f, Rad + 4.5f), bearing + 180, R(2.6f, 3.2f), false);
    }

    /// Charms and skulls hung under the tree's own branches: rays up from below find the underside of a branch.
    static void Hang(R35FieldKit f, GameObject tree, Transform g, string[] paths, int count, float hMin, float hMax)
    {
        var cols = new List<Collider>();
        foreach (var mf in tree.GetComponentsInChildren<MeshFilter>())
            if (mf.sharedMesh) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; cols.Add(mc); }
        Physics.SyncTransforms();
        var b = BoundsOf(tree);
        int placed = 0, tries = 0;
        while (placed < count && tries++ < 600)
        {
            var o = new Vector3(R(b.min.x, b.max.x), 0.3f, R(b.min.z, b.max.z));
            var hits = Physics.RaycastAll(o, Vector3.up, b.max.y);
            if (hits.Length == 0) continue;
            var hit = hits.Where(h => cols.Contains(h.collider)).OrderBy(h => h.distance).FirstOrDefault();
            if (!hit.collider || hit.point.y < 2.6f || hit.point.y > 7.5f) continue;
            float h = R(hMin, hMax);
            var go = f.Prop(Pick(paths), g, hit.point - Vector3.up * (h + 0.02f), R(0, 360), h, false);
            if (go) placed++;
        }
        foreach (var c in cols) Object.DestroyImmediate(c);
        f.notes.Add($"Hung {placed} of {count} ({System.IO.Path.GetFileName(paths[0])}) under the hag-tree's branches.");
    }

    // ------------------------------------------------------------------ the wood: black trunks close behind the wattle, the hut

    static void Wood(R35FieldKit f)
    {
        var g = Group(f.architecture, "The wood");
        float hag = Bearing(GladeN.x, GladeN.z);
        // close trunks: mangroves and dead trees, roots between
        for (float deg = 0; deg < 360; deg += R(7f, 11f))
        {
            if (ToMouth(deg) < 10f || Mathf.Abs(Mathf.DeltaAngle(deg, hag)) < 9f) continue;
            P(f, Pick(Mangroves), g, Polar(deg, R(Rad + 5f, Rad + 9f)), R(0, 360), R(6.5f, 8.5f));
            if (R(0, 1) < 0.7f) P(f, Pick(DeadTrees), g, Polar(deg + R(2f, 5f), R(Rad + 2.5f, Rad + 5f)), R(0, 360), R(2.6f, 4.2f));
            if (R(0, 1) < 0.35f) P(f, Pick(SWM + "SM_Env_Swamp_Tree_Root_Preset_01", SWM + "SM_Env_Swamp_Tree_Root_Preset_02"), g, Polar(deg + R(-3f, 3f), R(Rad + 6f, Rad + 12f)), R(0, 360), R(2.5f, 3.6f));
            if (R(0, 1) < 0.3f) P(f, Pick(Webs), g, Polar(deg + R(-2f, 2f), R(Rad + 3.5f, Rad + 6f)), deg + 90, R(1.2f, 1.8f), false);
        }
        // the second row, deeper
        for (float deg = 0; deg < 360; deg += R(9f, 14f))
        {
            if (ToMouth(deg) < 7f) continue;
            P(f, Pick(Mangroves), g, Polar(deg, R(Rad + 14f, Rad + 22f)), R(0, 360), R(7.5f, 9f));
            if (R(0, 1) < 0.5f) P(f, Pick(DeadTrees), g, Polar(deg + R(3f, 6f), R(Rad + 12f, Rad + 20f)), R(0, 360), R(4f, 6f));
        }
        // three great swamp trees well back (heavy: 55k triangles each)
        foreach (float deg in new[] { 125f, 215f, 300f })
            P(f, Pick(SWM + "SM_Env_Tree_Swamp_01", SWM + "SM_Env_Tree_Swamp_02", SWM + "SM_Env_Tree_Swamp_03", SWM + "SM_Env_Tree_Swamp_04"), g, Polar(deg + R(-6, 6), R(56f, 62f)), R(0, 360), R(18f, 22f));
        // the far wall of the wood
        foreach (float deg in new[] { 0f, 90f, 180f, 270f, 45f, 135f, 225f, 315f })
        {
            var wall = f.Prop(SWM + "SM_Env_Background_Trees_01", g, Polar(deg, deg % 90 == 0 ? 86f : 96f), deg, R(22f, 28f), false);
            if (wall) Push(wall);
        }
        // the hut at the north-east corner, a ruin beside it
        var hut = P(f, SWM + "SM_Bld_Shack_Swamp_01", g, Polar(hag + 32f, 44f), hag + 32f + 180, 6f);
        P(f, SWM + "SM_Bld_Shack_Ruins_01", g, Polar(hag + 46f, 41f), hag + 46f + 180, 3f);
        if (hut) { var hb = BoundsOf(hut); PointLight(f.lights, "Hut window", hb.center - Polar(hag + 32f, hb.extents.z + 0.6f), Amber, 10f, 4f); }
        // fireflies over the briar, leaves drifting down the ride
        foreach (float deg in new[] { 60f, 140f, 230f, 320f })
        {
            var ff = Flame(f, Fx + "FX_Fireflies_01", Polar(deg, 18f, 1.2f), 1.0f, Hex("FFD27A"), 0.9f);
            if (ff) ff.name = "Fireflies";
        }
        foreach (var p in new[] { At(RideX(-8), -8, 5f), At(RideX(10), 10, 5f), At(0, 30, 6f) })
        {
            var lv = Flame(f, Fx + "FX_Leaves_01", p, 1.0f, Hex("A8622C"), 0.9f);
            if (lv) lv.name = "Falling leaves";
        }
        // soft amber bounce over the ride so it reads lighter than the briar from far away
        for (float z = -22f; z <= 22f; z += 11f)
            PointLight(f.lights, "Ride bounce", At(RideX(z), z, 4.5f), Amber, 12f, 1.2f, false);
        foreach (var s in graves)
            PointLight(f.lights, "Ember in the rift", s + Vector3.up * 0.6f, Ember, 4.5f, 1.2f, false);
    }
}
