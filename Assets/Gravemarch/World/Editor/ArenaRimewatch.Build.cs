using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static R35FieldKit;
using static WorldKit;
using Object = UnityEngine.Object;

/// Rimewatch as an arena: a round yard of packed snow (radius 29 m) below the frozen watch. A frozen stream crosses the
/// yard west to east (the middle of the floor is ice, not plain snow); the trodden road runs south to the watch gate.
/// North: curtain wall, gate towers, the tall watchtower, all iced. South: the pass road, iced carts. East and west:
/// the stream's frozen channels. Four mouths (N, E, S, W) are the portal lanes, 8 m wide and 10 m deep.
public static partial class ArenaRimewatch
{
    const float Rad = 29f, Lane = 10f;
    static readonly float Mouth = Rad * Mathf.Sin(8f * Mathf.Deg2Rad);   // 4.04 m: half the mouth
    static readonly Vector3[] Out = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
    static readonly string[] Compass = { "N", "E", "S", "W" };
    // Fire is the only warm thing in the yard; the frost light is ice-blue (never violet). The fire is yellow-orange on
    // purpose: a red-orange light on blue snow mixes to lilac.
    static readonly Color Fire = Hex("FFA548"), Ember = Hex("FFC27A"), Rime = Hex("9FDCFF");
    static readonly Vector3[] Graves = { At(-15, 13), At(15, 12.5f), At(-20.5f, -3.5f), At(20.5f, -4), At(-10, -20), At(10.5f, -19.5f) };
    const string GRock = GEN + "Environment/SM_Gen_Env_Rock_", Pine = GEN + "Environment/SM_Gen_Env_Tree_Pine_";
    static Material snowMat, bankMat, iceMat;

    static float Edge(float x, float z) => Mathf.Sqrt(x * x + z * z) - Rad;
    static float N(float x, float z, float f, float ox, float oz) => Mathf.PerlinNoise(x * f + ox, z * f + oz);
    static Vector3 Polar(float deg, float r, float y = 0) => new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * r, y, Mathf.Cos(deg * Mathf.Deg2Rad) * r);
    // Bearing from north (deg, clockwise) and the angular distance to the nearest mouth.
    static float Bearing(float x, float z) => Mathf.Repeat(Mathf.Atan2(x, z) * Mathf.Rad2Deg, 360f);
    static float ToMouth(float deg) { float m = Mathf.Repeat(deg + 45f, 90f) - 45f; return Mathf.Abs(m); }
    // The frozen stream: centre line and half width.
    static float StreamZ(float x) => 2.2f * Mathf.Sin(x * 0.11f + 0.6f) + 1.2f * Mathf.Sin(x * 0.27f + 2f) - 1f;
    static float StreamHalf(float x) => 3.1f + 1.1f * Mathf.PerlinNoise(x * 0.07f + 5, 3.3f);
    // The trodden road from the south mouth to the gate.
    static float RoadX(float z) => 1.4f * Mathf.Sin(z * 0.075f + 0.8f) - 0.4f;
    static string Rock() => GRock + Pick("01", "02", "03", "04", "05", "06", "07", "08", "09", "10");

    // The snow bank round the yard: an irregular inner lip, a crest 1.0 to 2.1 m high, falling away behind; gaps at the
    // mouths; never above 0.85 x the distance from the rim + 0.2 (the camera rule).
    static float BankTop(float deg) => 1.0f + 0.8f * Mathf.PerlinNoise(deg / 20f, 3.7f) + 0.35f * Mathf.PerlinNoise(deg / 6.5f, 9.1f);
    static float BankLip(float deg) => 0.25f + 1.5f * SS(0.3f, 0.8f, Mathf.PerlinNoise(deg / 15f, 5.5f));
    static float BankH(float deg, float d)
    {
        float dd = d - BankLip(deg);
        if (dd <= 0) return 0;
        float top = BankTop(deg);
        float h = top * SS(0, 3.5f, dd) - top * SS(4.5f, 9.5f, dd);
        h *= SS(9.5f, 15f, ToMouth(deg));
        return Mathf.Clamp(Mathf.Min(h, d * 0.85f + 0.2f), 0, 3);
    }
    static float BankAt(Vector3 p) { float d = Edge(p.x, p.z); return d <= 0 ? 0 : BankH(Bearing(p.x, p.z), d); }

    // Jittered-cell noise: distance (m) to the nearest cell border, for ice fractures that run straight and branch.
    static float Hash01(int a, int b, int s) { float v = Mathf.Sin(a * 127.1f + b * 311.7f + s * 74.7f) * 43758.5453f; return v - Mathf.Floor(v); }
    static float CellEdge(float x, float z, float cell, int seed)
    {
        float gx = x / cell, gz = z / cell; int ix = Mathf.FloorToInt(gx), iz = Mathf.FloorToInt(gz);
        float f1 = 9, f2 = 9;
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
            {
                int cx = ix + dx, cz = iz + dz;
                float px = cx + 0.1f + 0.8f * Hash01(cx, cz, seed), pz = cz + 0.1f + 0.8f * Hash01(cz, cx, seed + 7);
                float d = (px - gx) * (px - gx) + (pz - gz) * (pz - gz);
                if (d < f1) { f2 = f1; f1 = d; } else if (d < f2) f2 = d;
            }
        return (Mathf.Sqrt(f2) - Mathf.Sqrt(f1)) * cell * 0.5f;
    }

    public static void Build()
    {
        drifts.Clear(); icicleMesh = null;
        var f = new R35FieldKit("Rimewatch", "rimewatch", "Rimewatch", "Arena", 41311, "A42");
        Directory.CreateDirectory(WorkDir);
        Materials(f);
        Ground(f);
        Rim(f);
        Lanes(f);
        Watch(f);
        Corners(f);
        Skyline(f);
        FloorLitter(f);
        Markers(f);
        Night(f);
        var errors = CameraRule(f);
        if (f.bm.stairSpawns.Length != 4 || f.bm.stairFeet.Length != 4 || f.bm.archerSpots.Length != 6 || f.bm.graveSpawns.Length != 6 || !f.bm.edgeSpawns.SequenceEqual(f.bm.stairSpawns))
            errors.Add("Arena marker contract incomplete");
        if (f.bm.IsRoad) errors.Add("Rimewatch still has a road route");
        Physics.SyncTransforms();
        foreach (Transform m in f.markers)
            if (!Physics.Raycast(m.position + Vector3.up, Vector3.down, out var hit, 2, 1) || Mathf.Abs(hit.point.y) > 0.02f)
                errors.Add("No level floor under " + m.name);
        // The hero never leaves the yard: every ray out of it meets a blocker (layer 0, or the player-only ward on 2).
        int leaks = 0;
        foreach (var from in new[] { Vector3.zero, At(0, -18), At(18, 12), At(-20, -10) })
            for (int a = 0; a < 360; a += 3)
                foreach (float h in new[] { 0.5f, 1.4f })
                {
                    var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                    if (!Physics.Raycast(from + Vector3.up * h, dir, out var wall, 140f, (1 << 0) | (1 << 2)) || !wall.collider.name.StartsWith("B_"))
                    {
                        leaks++;
                        f.notes.Add($"Leak from {from:F0} at {a} deg, {h} m: {(wall.collider ? wall.collider.name + " " + wall.point.ToString("F1") : "nothing")}");
                    }
                }
        f.notes.Add($"Containment: {leaks} leaking rays of {4 * 120 * 2}.");
        foreach (var r in f.root.GetComponentsInChildren<Renderer>())
        {
            var rb = r.bounds; float rd = Edge(rb.center.x, rb.center.z);
            if (rd > -2f && rd < 2f && rb.size.y > 0.6f)
                f.notes.Add($"Near rim: {r.name} ({r.GetType().Name}) under {r.transform.parent?.name}/{r.transform.parent?.parent?.name} at {rb.center:F1} size {rb.size:F1}");
        }
        if (leaks > 0) errors.Add($"Containment: {leaks} rays leave the yard");
        f.Finish("rimewatch", errors, WorkDir);
    }

    // ------------------------------------------------------------------ generated materials: snow, ice

    static void Materials(R35FieldKit f)
    {
        // Snow for the banks and drifts: white with a cold blue undertone, fine sparkle and wind grain (tiles).
        var tex = f.Paint("SnowGrain", 512, 512, (u, v) =>
        {
            float x = u * 512, z = v * 512;
            float a = Tile(x, z, 0.031f, 3), b = Tile(x, z, 0.11f, 9), g = Tile(x, z, 0.47f, 21);
            var c = Color.Lerp(Hex("D3DEEA"), Hex("F4F7FA"), a * 0.55f + b * 0.3f + g * 0.15f);
            if (g > 0.82f) c = Color.Lerp(c, Color.white, 0.6f);
            return c;
        });
        Repeat(tex);
        snowMat = Lit(f.key + "_Snow", Color.white, 0.28f, tex: tex);
        snowMat.SetFloat("_EnvironmentReflections", 0); snowMat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        snowMat.SetFloat("_SpecularHighlights", 0); snowMat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        bankMat = Lit(f.key + "_SnowBank", Color.white, 0.28f, tex: tex);
        bankMat.mainTextureScale = new Vector2(70, 5);
        bankMat.SetFloat("_EnvironmentReflections", 0); bankMat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        bankMat.SetFloat("_SpecularHighlights", 0); bankMat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        EditorUtility.SetDirty(bankMat);
        // Ice for icicles: pale, clear-looking, a faint cold glow so it reads at night.
        iceMat = Lit(f.key + "_Ice", Hex("CFEAF4"), 0.82f, Hex("7FC8E8"), 0.22f);
        EditorUtility.SetDirty(snowMat); EditorUtility.SetDirty(iceMat);
    }

    // Seamless noise on a 512 tile (four-corner blend).
    static float Tile(float x, float z, float fr, float o)
    {
        const float S = 512;
        float a = Mathf.PerlinNoise(x * fr + o, z * fr + o), b = Mathf.PerlinNoise((x - S) * fr + o, z * fr + o);
        float c = Mathf.PerlinNoise(x * fr + o, (z - S) * fr + o), d = Mathf.PerlinNoise((x - S) * fr + o, (z - S) * fr + o);
        float tx = x / S, tz = z / S;
        return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), tz);
    }

    static void Repeat(Texture2D t)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t));
        ti.wrapMode = TextureWrapMode.Repeat;
        ti.SaveAndReimport();
    }

    // ------------------------------------------------------------------ ground

    static (Color albedo, Color glow) Surface(float x, float z)
    {
        float d = Edge(x, z);
        float n = N(x, z, 0.19f, 31, 77), n2 = N(x, z, 0.061f, 5, 13), grit = N(x, z, 3.3f, 42, 12), big = N(x, z, 0.027f, 91, 3);
        float fine = N(x, z, 1.1f, 17, 64);
        // Snow: white with a cold cyan-blue shade in the hollows, wind ripples (warped, so no regular pattern).
        float warp = N(x, z, 0.08f, 2, 9) * 7f;
        float ripple = Mathf.Sin((x * 0.55f + z * 0.95f) * 1.7f + warp) * 0.5f + 0.5f;
        ripple = Mathf.Pow(ripple, 3f) * SS(0.35f, 0.75f, N(x, z, 0.05f, 40, 8));
        var c = Color.Lerp(Hex("BFD3E0"), Hex("EEF4F7"), SS(0.15f, 0.8f, n * 0.5f + n2 * 0.3f + big * 0.2f));
        c = Color.Lerp(c, Hex("A9C2D2"), ripple * 0.5f);
        c = Color.Lerp(c, Hex("F6F9FB"), SS(0.78f, 0.95f, grit) * 0.35f);           // sparkle
        // Wind-scoured hollows: a broad, faint blue shadow that breaks up the open snow.
        c = Color.Lerp(c, Hex("9DB8CA"), SS(0.58f, 0.8f, N(x, z, 0.09f, 18, 44)) * 0.35f);
        // Dry grass and heather poking through the thin snow: dark warm strokes in patches (no props on the floor).
        float tufts = SS(0.66f, 0.78f, N(x, z, 0.13f, 55, 21)) * SS(0.62f, 0.86f, N(x * 2.2f, z * 7.5f, 1f, 9, 3) * 0.6f + grit * 0.4f);
        // The trodden road: compacted snow, sledge ruts that come and go, footprints, earth showing in a few places.
        float rx = Mathf.Abs(x - RoadX(z)) + (n - 0.5f) * 1.2f;
        float road = SS(3.6f, 2.0f, rx) * (z < Rad + Lane + 4 ? 1 : 0);
        if (road > 0)
        {
            var trod = Color.Lerp(Hex("A3BDCB"), Hex("C0D4DE"), fine * 0.6f + grit * 0.4f);
            float prints = SS(0.62f, 0.74f, N(x, z, 2.4f, 7, 1)) * SS(0.3f, 0.7f, N(x, z, 0.6f, 3, 33));
            trod = Color.Lerp(trod, Hex("93ADBC"), prints * 0.35f);
            float runs = SS(0.38f, 0.55f, N(0, z, 0.11f, 4, 17));
            foreach (float lane in new[] { -0.85f, 0.85f })
            {
                float rut = Mathf.Abs(x - RoadX(z) - lane + (grit - 0.5f) * 0.08f);
                trod = Color.Lerp(trod, Hex("8EA8B8"), SS(0.24f, 0.06f, rut) * 0.55f * runs);
            }
            float earth = SS(0.74f, 0.86f, N(x, z, 0.5f, 61, 7)) * SS(0.45f, 0.75f, grit);
            trod = Color.Lerp(trod, Hex("5E5248"), earth * 0.7f);
            c = Color.Lerp(c, trod, road * 0.85f);
            tufts *= 1 - road;
        }
        // The watch's flagstones show through only by the gate, in wind-scoured patches, half under snow.
        float apron = SS(17f, 24f, z) * SS(12f, 6f, Mathf.Abs(x)) * SS(0.42f, 0.6f, N(x, z, 0.28f, 12, 50) * 0.75f + grit * 0.25f) * SS(0.5f, -0.5f, d);
        if (apron > 0.01f)
        {
            float joint = SS(0.0f, 0.05f, CellEdge(x, z, 1.1f, 31)), tone = Hash01(Mathf.FloorToInt(x / 1.1f + 0.5f * n), Mathf.FloorToInt(z / 1.1f), 5);
            var stone = Color.Lerp(Hex("566472"), Hex("74828E"), tone * 0.5f + fine * 0.5f);
            stone = Color.Lerp(stone, Hex("6C6458"), SS(0.85f, 0.97f, tone) * 0.5f);
            var flag = Color.Lerp(Hex("8EA6B6"), stone, joint);
            flag = Color.Lerp(flag, c, SS(0.55f, 0.8f, tone * 0.6f + fine * 0.4f) * 0.8f);            // some stones still snowed over
            c = Color.Lerp(c, flag, apron * 0.85f);
            tufts *= 1 - apron;
        }
        // The frozen stream: dark clear ice, frost dust, straight fractures that branch, a white crust at the banks.
        float ds = Mathf.Abs(z - StreamZ(x)) + (n - 0.5f) * 1.1f + (grit - 0.5f) * 0.18f, hw = StreamHalf(x);
        float ice = SS(hw + 0.35f, hw - 0.35f, ds);
        var g = Color.black;
        if (ice > 0)
        {
            var deep = Color.Lerp(Hex("1C4258"), Hex("3A7590"), SS(0.25f, 0.8f, N(x, z, 0.4f, 8, 21)) * 0.7f + fine * 0.3f);
            deep = Color.Lerp(deep, Hex("5D96AE"), SS(hw * 0.2f, hw * 0.9f, ds) * 0.35f);
            float dust = SS(0.55f, 0.8f, N(x * 0.5f, z * 1.6f, 0.8f, 13, 5) * 0.75f + fine * 0.25f);
            deep = Color.Lerp(deep, Hex("C6DCE6"), dust * 0.5f);
            float main = CellEdge(x + 0.4f * n, z + 0.3f * fine, 3.4f, 11), small = CellEdge(x + 0.3f * n, z, 1.1f, 23);
            float showMain = SS(0.42f, 0.58f, N(x, z, 0.22f, 7, 70)), showSmall = SS(0.55f, 0.7f, N(x, z, 0.3f, 2, 2));
            float crack = Mathf.Max(SS(0.03f, 0.006f, main) * showMain, SS(0.016f, 0.003f, small) * showSmall * 0.8f);
            deep = Color.Lerp(deep, Hex("D8EAF2"), SS(0.3f, 0.03f, main) * showMain * (1 - crack) * 0.3f);   // white bruise along a fracture
            deep = Color.Lerp(deep, Hex("143044"), crack * 0.7f);
            if (grit > 0.86f && fine > 0.5f) deep = Color.Lerp(deep, Hex("A8CCDC"), 0.45f);           // trapped bubbles
            float crust = SS(hw - 0.9f, hw - 0.1f, ds);
            deep = Color.Lerp(deep, Hex("E0EAF0"), crust * 0.85f);
            c = Color.Lerp(c, deep, ice);
            tufts *= 1 - ice;
        }
        else
        {
            float lip = SS(hw + 1.6f, hw + 0.4f, ds);                                                  // blue shadow under the bank lip
            c = Color.Lerp(c, Hex("A6C2D2"), lip * 0.4f);
            tufts = Mathf.Max(tufts, SS(hw + 2.2f, hw + 0.8f, ds) * SS(0.66f, 0.8f, N(x * 2.2f, z * 7.5f, 1f, 9, 3)) * 0.7f);   // reeds on the banks
        }
        c = Color.Lerp(c, Color.Lerp(Hex("5C4A30"), Hex("86704A"), fine), tufts * 0.5f);
        // Graves: a pit of frost-split earth, clods thrown round it, a faint ice-blue light in the deepest cracks.
        foreach (var s in Graves)
        {
            float wob = (N(x, z, 0.55f, s.x, s.z) - 0.5f) * 0.9f;
            float dg = Vector2.Distance(new Vector2(x, z), new Vector2(s.x, s.z)) + wob;
            if (dg > 2.6f) continue;
            var pit = Color.Lerp(Hex("231E1B"), Hex("3A322B"), fine);
            var clods = Color.Lerp(Hex("4E4236"), Hex("7A6A58"), grit);
            clods = Color.Lerp(clods, Hex("C4D6E0"), SS(0.62f, 0.8f, N(x, z, 2.7f, 5, 5)) * 0.65f);   // snow and hoarfrost on the clods
            float ring = SS(2.5f, 1.6f, dg) * SS(0.35f, 0.6f, N(x, z, 1.6f, 8, 1) * 0.6f + grit * 0.4f);
            c = Color.Lerp(c, clods, ring * 0.85f);
            c = Color.Lerp(c, pit, SS(1.35f, 0.9f, dg));
            float glow = SS(0.9f, 0.2f, dg) * SS(0.5f, 0.75f, N(x, z, 2.1f, 3, 9) * 0.6f + grit * 0.4f) * 0.5f;
            if (glow > g.maxColorComponent) g = Rime * glow;
        }
        // Outside the rim: deeper, whiter snow; the four lanes keep the trodden look.
        if (d > -1f)
        {
            float lane = 0;
            for (int i = 0; i < 4; i++)
            {
                var o = Out[i];
                float along = x * o.x + z * o.z, across = Mathf.Abs(x * o.z - z * o.x);
                lane = Mathf.Max(lane, SS(Mouth + 1.4f, Mouth - 0.2f, across + (n - 0.5f) * 1.4f) * SS(Rad - 2, Rad + 1, along));
            }
            var deep = Color.Lerp(Hex("D6E6EE"), Hex("F2F7FA"), n2 * 0.6f + grit * 0.4f);
            deep = Color.Lerp(deep, Hex("BBD3DF"), ripple * 0.4f);
            var outside = Color.Lerp(deep, c, lane * 0.8f);
            c = Color.Lerp(c, outside, SS(-1f, 2f, d + (grit - 0.5f) * 0.8f));
            g *= 1 - SS(0, 1.5f, d);
        }
        return (c, g);
    }

    static void Ground(R35FieldKit f)
    {
        const float S = 72f;
        var court = f.Grid("Yard", 72, 72, (u, v) => At((u - 0.5f) * S, (v - 0.5f) * S));
        var yard = f.PaintFloor(court, new Vector2(S, S), "YardSnow", "YardRime", 2048, 2048, (u, v) => Surface((u - 0.5f) * S, (v - 0.5f) * S), "Yard");
        const float A = 240f;
        var apron = f.Grid("Snowfield", 60, 60, (u, v) => At((u - 0.5f) * A, (v - 0.5f) * A, -0.03f));
        var field = f.PaintFloor(apron, new Vector2(A, A), "SnowfieldAlbedo", null, 2048, 2048, (u, v) =>
        {
            var s = Surface((u - 0.5f) * A, (v - 0.5f) * A);
            return (s.albedo, Color.black);
        }, "Snowfield");
        // The shared detail layer (pebbles, hairline cracks) is for earth; on snow it is kept faint.
        foreach (var m in new[] { yard, field })
        {
            m.SetFloat("_DetailAlbedoMapScale", 0.45f);
            m.SetFloat("_DetailNormalMapScale", 0.3f);
            EditorUtility.SetDirty(m);
        }
        var visuals = f.ground.Cast<Transform>().Where(t => t.name == "GroundVisual").ToArray();
        visuals[0].name = "GroundVisual";
        visuals[1].name = "Snowfield ground";
        var far = f.Grid("FarSnow", 4, 4, (u, v) => At((u - 0.5f) * 900f, (v - 0.5f) * 900f, -0.12f));
        f.MeshObject("Far snow", f.ground, far, Lit(f.key + "_FarSnow", Hex("A9C2D2"), 0.1f));
        f.GroundBox(Vector3.zero, At(100, 100, 2));
        f.notes.Add("Ground: 72 m yard at 2048 px, 240 m snowfield at 2048 px, ground box 100 m.");
    }

    // ------------------------------------------------------------------ procedural snow: drifts, the bank, icicles

    static readonly Dictionary<int, Mesh> drifts = new Dictionary<int, Mesh>();
    // A snow mound, unit size (about -0.5 to 0.5 in x and z, top at 1): a ragged outline, a soft bell, lumpy.
    static Mesh DriftMesh(R35FieldKit f, int variant)
    {
        if (drifts.TryGetValue(variant, out var m) && m) return m;
        float o = variant * 13.7f;
        m = f.Grid("Drift_" + variant, 36, 9, (u, v) =>
        {
            float a = u * Mathf.PI * 2, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            float rim = 0.5f * (0.74f + 0.26f * Mathf.PerlinNoise(sa * 1.4f + o, ca * 1.4f + o));
            float x = sa * v * rim, z = ca * v * rim;
            float h = Mathf.Pow(1 - v * v, 1.7f) * (0.78f + 0.32f * Mathf.PerlinNoise(x * 4f + o, z * 4f + o));
            h *= 1 + 0.35f * x;                          // the wind side is fuller
            return new Vector3(x, h - 0.06f * v, z);
        });
        drifts[variant] = m;
        return m;
    }

    // A mound of snow. On the ground (at.y = 0) it sits on the bank where the bank is.
    static GameObject Drift(R35FieldKit f, Transform group, Vector3 at, float yaw, float length, float width, float height)
    {
        if (Mathf.Abs(at.y) < 0.001f) at.y = BankAt(at) - 0.05f;
        var go = f.MeshObject("Snow drift", group, DriftMesh(f, rng.Next(6)), snowMat);
        go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
        go.transform.localScale = new Vector3(length, height, width);
        go.isStatic = true;
        if (height > 0.6f) go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
        return go;
    }

    static void Bank(R35FieldKit f)
    {
        var mesh = f.Grid("Snowbank", 360, 14, (u, v) =>
        {
            float deg = u * 360f, d = 0.2f + v * 11.8f;
            float r = Rad + d + (Mathf.PerlinNoise(u * 40f, 1.3f) - 0.5f) * 0.4f * SS(0.5f, 2f, d);
            return Polar(deg, r, BankH(deg, d) - 0.045f);
        });
        var go = f.MeshObject("Snowbank", f.props, mesh, bankMat);
        go.isStatic = true;
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
    }
    static Mesh icicleMesh;
    // A strip of hanging icicles one metre long (x 0..1), points down from y = 0; random lengths up to 1.
    static Mesh IcicleMesh(R35FieldKit f)
    {
        if (icicleMesh) return icicleMesh;
        var v = new List<Vector3>(); var t = new List<int>();
        var r = new System.Random(77);
        float x = 0.02f;
        while (x < 0.98f)
        {
            float len = 0.15f + (float)Math.Pow(r.NextDouble(), 1.6) * 0.85f, rad = 0.018f + len * 0.035f;
            int b = v.Count;
            for (int k = 0; k < 5; k++)
            {
                float a = k / 5f * Mathf.PI * 2;
                v.Add(new Vector3(x + Mathf.Cos(a) * rad, 0, Mathf.Sin(a) * rad));
            }
            v.Add(new Vector3(x + ((float)r.NextDouble() - 0.5f) * 0.01f, -len, 0));
            for (int k = 0; k < 5; k++) { t.Add(b + k); t.Add(b + (k + 1) % 5); t.Add(b + 5); }
            x += 0.035f + (float)r.NextDouble() * 0.06f;
        }
        var mesh = new Mesh { vertices = v.ToArray(), triangles = t.ToArray() };
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        icicleMesh = f.Asset("Icicles", mesh);
        return icicleMesh;
    }

    // Icicles along an edge from a to b (same height), hanging up to `len` metres.
    static void Icicles(R35FieldKit f, Transform group, Vector3 a, Vector3 b, float len)
    {
        float l = Vector3.Distance(a, b);
        if (l < 0.2f) return;
        var go = f.MeshObject("Icicles", group, IcicleMesh(f), iceMat);
        go.transform.SetPositionAndRotation(a, Quaternion.FromToRotation(Vector3.right, (b - a).normalized));
        go.transform.localScale = new Vector3(l, len, 1);
        go.isStatic = true;
    }

    // A snow cap on top of a placed piece (a wall top, a cart bed, a crate).
    static void Cap(R35FieldKit f, Transform group, GameObject on, float thick, float sink = 0.12f)
    {
        if (!on) return;
        var b = BoundsOf(on);
        float yaw = on.transform.eulerAngles.y;
        float len = Mathf.Max(b.size.x, b.size.z), wid = Mathf.Min(b.size.x, b.size.z);
        float along = b.size.x >= b.size.z ? 0 : 90;
        Drift(f, group, new Vector3(b.center.x, b.max.y - sink, b.center.z), along, len * 0.8f, wid * 0.8f, thick);
    }

    // ------------------------------------------------------------------ the rim: blockers, the bank, low dressing

    static void Rim(R35FieldKit f)
    {
        var rim = Group(f.architecture, "Rim");
        // Blockers: 4 x 6 chords between the mouths, posts at every corner, a ward across every mouth.
        for (int q = 0; q < 4; q++)
        {
            float from = q * 90 + 8, to = q * 90 + 82;
            for (int k = 0; k < 6; k++)
            {
                float a0 = Mathf.Lerp(from, to, k / 6f), a1 = Mathf.Lerp(from, to, (k + 1) / 6f);
                f.Wall($"Rim_{q}_{k}", Polar(a0, Rad + 0.35f), Polar(a1, Rad + 0.35f), 0.7f, 2.2f);
            }
            for (int k = 0; k <= 6; k++)
            {
                var post = Group(f.blockers, $"B_Post_{q}_{k}");
                post.position = Polar(Mathf.Lerp(from, to, k / 6f), Rad + 0.35f, 1.1f);
                post.gameObject.isStatic = true;
                post.gameObject.AddComponent<BoxCollider>().size = new Vector3(1.0f, 2.2f, 1.0f);
            }
            f.Wall("Ward_" + Compass[q], Polar(q * 90 - 8, Rad + 0.35f), Polar(q * 90 + 8, Rad + 0.35f), 0.7f, 2.2f, 2);
        }
        Bank(f);
        // On and behind the bank: rocks, drifts, broken stakes, spears in the snow, the frozen dead.
        for (float deg = 0; deg < 360; deg += 2.2f)
        {
            if (ToMouth(deg) < 13f) continue;
            float roll = R(0, 1);
            bool setPiece = Mathf.Abs(Mathf.DeltaAngle(deg, 45 + Mathf.Round((deg - 45) / 90f) * 90)) < 11f;   // a corner set piece stands here
            if (setPiece && (roll < 0.17f || roll >= 0.32f && roll < 0.42f || roll >= 0.64f)) continue;
            if (roll < 0.17f)
                RockP(f, rim, Polar(deg + R(-1, 1), Rad + R(2.6f, 5f)), R(0, 360), R(0.9f, 2.0f));
            else if (roll < 0.32f)
                Drift(f, rim, Polar(deg, Rad + R(1.2f, 3.2f)), deg + R(-25, 25), R(2.2f, 4.5f), R(1.2f, 2.0f), R(0.35f, 0.8f));
            else if (roll < 0.42f)
            {
                var p = Polar(deg, Rad + R(1.4f, 3f));
                P(f, Props + Pick("SM_Prop_Barricade_01", "SM_Prop_Barricade_02", "SM_Prop_Barricade_04"), rim, p, deg + 90 + R(-15, 15), R(1.1f, 1.5f));
                Drift(f, rim, p + Polar(deg, 0.4f), deg, R(2.5f, 3.5f), 1.4f, R(0.4f, 0.6f));
            }
            else if (roll < 0.50f)
            {
                var p = Polar(deg, Rad + R(1.5f, 3.2f));
                P(f, FProps + Pick("SM_Prop_Corpse_01", "SM_Prop_Corpse_02", "SM_Prop_Corpse_04", "SM_Prop_Corpse_05", "SM_Prop_Corpse_07", "SM_Prop_Corpse_09"), rim, p, R(0, 360), R(0.35f, 0.5f), false);
                Drift(f, rim, p + Polar(deg + 90, R(-0.4f, 0.4f)), R(0, 360), R(1.4f, 2.0f), R(0.8f, 1.1f), R(0.18f, 0.28f));
            }
            else if (roll < 0.58f)
            {
                var sp = P(f, DRW + Pick("SM_Wep_Spear_01", "SM_Wep_Spear_03", "SM_Wep_Spear_05"), rim, Polar(deg, Rad + R(2.4f, 4f), -0.3f), R(0, 360), R(1.8f, 2.3f), false);
                if (sp) { sp.transform.rotation = Quaternion.Euler(R(-18, 18), R(0, 360), R(-18, 18)); Slope(sp); }
            }
            else if (roll < 0.64f)
                P(f, DRW + Pick("SM_Wep_Shield_01", "SM_Wep_Shield_03", "SM_Wep_Shield_05"), rim, Polar(deg, Rad + R(1.2f, 2.4f)), R(0, 360), R(0.18f, 0.3f), false);
            else if (roll < 0.72f)
                P(f, Props + Pick("SM_Prop_Pyre_Stake_01", "SM_Prop_Pyre_Stake_02"), rim, Polar(deg, Rad + R(3.2f, 5f), -0.2f), R(0, 360), R(2.0f, 3.2f));
            else if (roll < 0.80f)
            {
                var p = Polar(deg, Rad + R(2.0f, 3.5f));
                var box = P(f, Props + Pick("SM_Prop_Crate_01", "SM_Prop_Crate_02", "SM_Prop_Barrel_01", "SM_Prop_Sack_02"), rim, p, R(0, 360), R(0.8f, 1.1f));
                Cap(f, rim, box, 0.22f);
                Drift(f, rim, p + Polar(deg - 90, 0.6f), deg + R(-30, 30), 1.6f, 1.1f, 0.4f);
            }
        }
        // Torches on the bank: warm pools on the snow at the rim.
        foreach (float bearing in new[] { 24f, 61f, 112f, 158f, 203f, 248f, 292f, 338f })
        {
            float deg = bearing + R(-5, 5);
            var p = Polar(deg, Rad + R(1.3f, 2.8f));
            var torch = P(f, FProps + "SM_Prop_Torch_05", rim, p, deg + 180, 2.0f);
            if (!torch) continue;
            var tb = BoundsOf(torch);
            var top = new Vector3(tb.center.x, tb.max.y - 0.05f, tb.center.z);
            Flame(f, PFX + "FX_Fire_Small_02", top, 0.55f, Fire);
            PointLight(f.lights, "Rim torch", top + Vector3.up * 0.4f - p.normalized * 1.2f, Fire, 10f, 9f);
        }
    }

    // Places a prop and keeps it under the camera's slope (ArenaCinderwick.P, for the round yard).
    static GameObject P(R35FieldKit f, string path, Transform group, Vector3 at, float yaw, float height, bool shadow = true)
    {
        var go = f.Prop(path, group, at, yaw, height, shadow);
        if (!go) return null;
        Slope(go);
        return go;
    }

    static void Slope(GameObject go)
    {
        float Need(Bounds b) => Mathf.Max(0.35f, (b.max.y - 0.3f) / 1.1f);
        float Near(Bounds b) => Edge(Mathf.Clamp(0, b.min.x, b.max.x), Mathf.Clamp(0, b.min.z, b.max.z));
        var bb = BoundsOf(go);
        if (Near(bb) < Need(bb))
        {
            var c = bb.center;
            go.transform.RotateAround(c, Vector3.up, 90);
            var b2 = BoundsOf(go);
            if (Near(b2) < Near(bb)) go.transform.RotateAround(c, Vector3.up, -90);
        }
        float baseY = BoundsOf(go).min.y;
        for (int k = 0; k < 12; k++)
        {
            var b0 = BoundsOf(go);
            float bank = BankAt(b0.center);
            float lift = baseY + (bank > 0.05f ? bank - 0.12f : 0) - b0.min.y;
            if (Mathf.Abs(lift) > 0.005f) go.transform.position += Vector3.up * lift;
            var b = BoundsOf(go);
            float gap = Need(b) - Near(b);
            if (gap <= 0) break;
            var o = new Vector3(b.center.x, 0, b.center.z);
            var outward = o.sqrMagnitude > 0.01f ? o.normalized : Vector3.forward;
            go.transform.position += outward * (gap + 0.05f);
        }
    }

    static GameObject Flame(R35FieldKit f, string path, Vector3 p, float scale, Color tint, float alpha = 1f)
    {
        var go = f.Fx(path, p, scale, tint, alpha);
        if (go)
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
        return go;
    }

    static GameObject Brazier(R35FieldKit f, Transform group, Vector3 p, float height, float range, float power, string kind = "SM_Prop_Brazier_03")
    {
        var bowl = P(f, FProps + kind, group, p, R(0, 360), height);
        if (!bowl) return null;
        var bb = BoundsOf(bowl);
        var top = new Vector3(bb.center.x, bb.max.y - 0.12f, bb.center.z);
        var fire = Flame(f, FFx + "FX_Fire_01", top, 0.45f, Fire);
        if (fire) fire.name = "Brazier fire";
        PointLight(f.lights, "Brazier", top + Vector3.up * 0.7f, Fire, range, power);
        return bowl;
    }

    static GameObject RockP(R35FieldKit f, Transform group, Vector3 p, float yaw, float height)
    {
        var go = P(f, Rock(), group, p, yaw, height);
        SnowCap(f, group, go);
        return go;
    }

    // Snow lying on a rock's top: a mound a little inside its footprint, sunk into the crown.
    static void SnowCap(R35FieldKit f, Transform group, GameObject go)
    {
        if (!go) return;
        var b = BoundsOf(go);
        if (b.size.y < 0.8f) return;
        float thick = Mathf.Clamp(b.size.y * 0.2f, 0.2f, 4f);
        Drift(f, group, new Vector3(b.center.x, b.max.y - b.size.y * 0.17f, b.center.z), R(0, 360), b.size.x * 0.52f, b.size.z * 0.52f, thick);
    }

    static GameObject Torch(R35FieldKit f, Transform group, Vector3 p, float height, float range, float power)
    {
        var torch = P(f, FProps + "SM_Prop_Torch_05", group, p, R(0, 360), height);
        if (!torch) return null;
        var tb = BoundsOf(torch);
        var top = new Vector3(tb.center.x, tb.max.y - 0.05f, tb.center.z);
        Flame(f, PFX + "FX_Fire_Small_02", top, 0.55f, Fire);
        PointLight(f.lights, "Torch", top + Vector3.up * 0.4f, Fire, range, power);
        return torch;
    }

    // ------------------------------------------------------------------ the four lanes (portal mouths)

    static void Lanes(R35FieldKit f)
    {
        for (int i = 0; i < 4; i++)
        {
            var dir = Out[i];
            var side = Vector3.Cross(Vector3.up, dir);
            var t = Group(f.architecture, "Lane " + Compass[i]);
            float start = Rad * Mathf.Cos(8f * Mathf.Deg2Rad);
            foreach (int hand in new[] { -1, 1 })
                f.Wall($"Lane_{Compass[i]}_{(hand < 0 ? "L" : "R")}", dir * start + side * (hand * (Mouth + 0.4f)), dir * (Rad + Lane) + side * (hand * (Mouth + 0.4f)), 0.8f, 2.2f);
            f.Wall($"Lane_{Compass[i]}_End", dir * (Rad + Lane) - side * (Mouth + 0.8f), dir * (Rad + Lane) + side * (Mouth + 0.8f), 0.8f, 2.2f);
            // The lane sides: drifts and rocks rising away from the yard.
            float laneYaw = Quaternion.LookRotation(dir).eulerAngles.y;
            foreach (int hand in new[] { -1, 1 })
                for (float s = 1.5f; s < Lane + 3; s += 2.3f)
                {
                    var p = dir * (Rad + s) + side * (hand * (Mouth + R(1.3f, 2.2f)));
                    Drift(f, t, p, laneYaw + 90 + R(-10, 10), R(2.6f, 3.6f), R(1.6f, 2.4f), Mathf.Min(0.35f + s * 0.12f, 1.4f));
                    if (s > 3 && R(0, 1) < 0.55f)
                        RockP(f, t, p + side * hand * R(1.0f, 2.2f), R(0, 360), R(1.0f, 2.2f));
                }
            // A brazier each side of the mouth: the warm key of the yard.
            foreach (int hand in new[] { -1, 1 })
                Brazier(f, t, dir * (Rad + 2.2f) + side * (hand * (Mouth + 1.7f)), 1.5f, 11f, 8f);
        }
        // South: the pass road. Iced carts left where the patrol abandoned them, pines along the road beyond.
        {
            var t = Group(f.architecture, "Pass road");
            IceCart(f, t, P(f, Props + "SM_Prop_Wagon_01_Damaged_01", t, At(R(-1.5f, 1.5f), -(Rad + Lane + 2.0f)), 90 + R(-14, 14), 2.4f));
            IceCart(f, t, P(f, DRP + "SM_Prop_Dwarf_Cart_01", t, At(Mouth + 3.4f, -(Rad + 7.5f)), R(20, 60), 1.4f));
            Torch(f, t, At(-(Mouth + 2.6f), -(Rad + 8.5f)), 2.2f, 9f, 7f);
            for (int k = 0; k < 9; k++)
            {
                float z = -(Rad + Lane + 6 + k * 7f);
                foreach (int hand in new[] { -1, 1 })
                    if (R(0, 1) < 0.8f)
                    {
                        var p = At(hand * R(6, 11), z + R(-2, 2));
                        var go = f.Prop(R(0, 1) < 0.7f ? Pine + Pick("01", "02", "03") : Rock(), t, p, R(0, 360), R(5f, 9f));
                        if (go) { Drift(f, t, p, R(0, 360), 3f, 2.6f, 0.7f); if (go.name.Contains("Rock")) SnowCap(f, t, go); }
                    }
            }
        }
        // East and west: the stream's frozen channels; a broken bridge over the west one, a ruined wall to the east.
        {
            var t = Group(f.architecture, "Channels");
            float bx = -(Rad + Lane + 5f);
            var bridge = f.Prop(FBld + "SM_Bld_Bridge_L_Broken_01", t, At(bx, StreamZ(bx)), 0, 3.2f);
            if (bridge)
            {
                var b = BoundsOf(bridge);
                Icicles(f, t, new Vector3(b.max.x + 0.02f, b.max.y - 0.8f, b.min.z + 0.3f), new Vector3(b.max.x + 0.02f, b.max.y - 0.8f, b.max.z - 0.3f), 0.9f);
                Cap(f, t, bridge, 0.3f, 0.15f);
            }
            float ex = Rad + Lane + 6f;
            var ruin = f.Prop(FEnv + "SM_Env_Ruin_02", t, At(ex, StreamZ(ex) + 6.5f), 270, 5.5f);
            if (ruin) Cap(f, t, ruin, 0.35f, 0.25f);
            foreach (int sx in new[] { -1, 1 })
                for (int k = 0; k < 5; k++)
                {
                    float x = sx * (Rad + Lane + 3 + k * 6.5f);
                    float z = StreamZ(x);
                    foreach (int hand in new[] { -1, 1 })
                    {
                        var p = At(x + R(-1, 1), z + hand * R(5.5f, 7.5f));
                        var go = RockP(f, t, p, R(0, 360), R(1.6f, 3.4f));
                        if (go) Drift(f, t, p, R(0, 360), 2.6f, 2.2f, 0.5f);
                    }
                }
        }
    }

    // A cart left in the snow: snow in the bed, a drift against the wheels, icicles under the bed.
    static void IceCart(R35FieldKit f, Transform t, GameObject cart)
    {
        if (!cart) return;
        var b = BoundsOf(cart);
        // snow lying in the bed: a small mound sunk to the bed, not a lid over the whole cart
        Drift(f, t, new Vector3(b.center.x, b.min.y + b.size.y * 0.42f, b.center.z), cart.transform.eulerAngles.y, Mathf.Max(b.size.x, b.size.z) * 0.45f, Mathf.Min(b.size.x, b.size.z) * 0.45f, b.size.y * 0.25f);
        float yaw = cart.transform.eulerAngles.y;
        var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        Drift(f, t, new Vector3(b.center.x, 0, b.center.z) + fwd * (b.extents.z * 0.3f), yaw + 90, Mathf.Max(b.size.x, b.size.z) * 1.1f, 1.6f, 0.6f);
        var across = b.size.x >= b.size.z ? Vector3.right : Vector3.forward;
        float y = b.min.y + b.size.y * 0.55f, half = Mathf.Max(b.size.x, b.size.z) * 0.35f;
        var c = new Vector3(b.center.x, y, b.center.z);
        Icicles(f, t, c - across * half, c + across * half, 0.35f);
    }

    // ------------------------------------------------------------------ the watch: curtain wall, gate, towers

    static void Watch(R35FieldKit f)
    {
        var g = Group(f.architecture, "The watch");
        float zw = Rad + Lane + 1.2f;   // the curtain wall's face, just behind the north lane's end
        const float s = 1.35f;
        // The gate: closed portcullis behind the lane's end.
        var gate = f.Model(FBld + "SM_Bld_Wall_L_Gate_01", g, At(0, zw + 2.4f), 0, scale: s * 0.86f);
        if (gate) WallDress(f, g, gate);
        float gw = gate ? Mathf.Max(BoundsOf(gate).size.x, 6f) : 8f;
        f.notes.Add($"Gate width {gw:0.0} m");
        // Curtain wall west and east of the gate.
        foreach (int sd in new[] { -1, 1 })
        {
            float x = sd * gw * 0.5f;
            for (int i = 0; i < 6; i++)
            {
                var w = f.Model(FBld + Pick("SM_Bld_Wall_L_01", "SM_Bld_Wall_L_01", "SM_Bld_Wall_L_03", "SM_Bld_Wall_L_Window_01"), g, At(0, zw + 1.5f + i * i * 0.25f), 0, scale: s);
                if (!w) break;
                var wb = BoundsOf(w);
                float width = wb.size.x;
                w.transform.position += new Vector3(x + sd * width * 0.5f - wb.center.x, 0, 0);
                WallDress(f, g, w);
                x += sd * width;
            }
        }
        // Gate towers and the tall watchtower behind.
        foreach (int sd in new[] { -1, 1 })
        {
            var tw = f.Model(FBld + "SM_Bld_Corner_Tower_01", g, At(sd * (gw * 0.5f + 2.2f), zw + 2.2f), sd < 0 ? 0 : 90, scale: s * 1.05f);
            if (tw) { var tb = BoundsOf(tw); Icicles(f, g, new Vector3(tb.min.x, tb.max.y * 0.62f, tb.min.z - 0.05f), new Vector3(tb.max.x, tb.max.y * 0.62f, tb.min.z - 0.05f), 1.1f); }
        }
        var keep = f.Model(FBld + "SM_Bld_Corner_Tower_03", g, At(-17, zw + 14), 0, scale: s * 1.6f);
        if (keep)
        {
            var kb = BoundsOf(keep);
            var crown = new Vector3(kb.center.x, kb.max.y + 0.5f, kb.center.z);
            Flame(f, FFx + "FX_Fire_Large_01", crown - Vector3.up * 1.2f, 1.3f, Fire);
            PointLight(f.lights, "Watch fire", crown + Vector3.up * 1f - Vector3.forward * 3f, Fire, 40f, 36f, false);
            f.Fx(Fx + "FX_Smoke_Large_01", crown + Vector3.up * 4f, 1.6f, Hex("27303C"), 0.55f);
            Icicles(f, g, new Vector3(kb.min.x, kb.max.y * 0.7f, kb.min.z - 0.05f), new Vector3(kb.max.x, kb.max.y * 0.7f, kb.min.z - 0.05f), 1.6f);
        }
        f.Model(FBld + "SM_Bld_Corner_Tower_02", g, At(24, zw + 9), 90, scale: s * 1.2f);
        // Banners on the wall: the watch's teal and white (no lettering), hanging stiff with frost.
        foreach (var (x, kind) in new[] { (-14f, "SM_Prop_Banner_05"), (-7.5f, "SM_Prop_Banner_Damaged_02"), (7.5f, "SM_Prop_Banner_Damaged_02"), (14f, "SM_Prop_Banner_05") })
        {
            var ban = f.Prop(DRP + kind, g, At(x, zw + 0.5f, 2.6f), 180, 4.6f, false);
            if (!ban) continue;
            var bb = BoundsOf(ban);
            Icicles(f, g, new Vector3(bb.min.x, bb.min.y + 0.1f, bb.min.z - 0.02f), new Vector3(bb.max.x, bb.min.y + 0.1f, bb.min.z - 0.02f), 0.22f);
        }
        // Wall torches.
        foreach (float x in new[] { -10.8f, 10.8f, -20f, 20f })
        {
            var p = At(x, zw + 0.3f, 2.8f);
            f.Prop(FProps + "SM_Prop_Torch_02", g, p - Vector3.up * 0.6f, 180, 1.2f);
            Flame(f, PFX + "FX_Fire_Small_02", p + Vector3.up * 0.55f, 0.5f, Fire);
            PointLight(f.lights, "Wall torch", p + Vector3.up * 0.6f - Vector3.forward * 1.4f, Fire, 11f, 12f);
        }
        // Drifts against the wall foot, a ballista under snow, a weapon rack by the gate.
        for (float x = -42; x <= 42; x += R(3.5f, 5f))
            if (Mathf.Abs(x) > Mouth + 2.5f)
                Drift(f, g, At(x, zw - 0.6f), R(-6, 6), R(3.5f, 5.5f), R(2.2f, 3.2f), R(0.9f, 1.8f));
        Cap(f, g, P(f, FProps + "SM_Prop_Ballista_01", g, At(-9, zw - 4.2f), 200, 2.4f), 0.25f, 0.3f);
        P(f, Props + "SM_Prop_Rack_Weapon_01", g, At(9.5f, zw - 3.4f), 190, 1.9f);
        P(f, Props + "SM_Prop_Barrel_01", g, At(11.5f, zw - 3.8f), 40, 1.0f);
    }

    // Snow on the wall's top and icicles off its face.
    static void WallDress(R35FieldKit f, Transform g, GameObject w)
    {
        var b = BoundsOf(w);
        Drift(f, g, new Vector3(b.center.x, b.max.y - 0.3f, b.center.z), 0, b.size.x * 1.0f, Mathf.Max(b.size.z * 0.8f, 1.2f), 0.4f);
        float y = b.max.y * R(0.78f, 0.9f);
        Icicles(f, g, new Vector3(b.min.x + 0.2f, y, b.min.z - 0.04f), new Vector3(b.max.x - 0.2f, y, b.min.z - 0.04f), R(0.6f, 1.3f));
    }

    // ------------------------------------------------------------------ the four corners: set pieces

    static void Corners(R35FieldKit f)
    {
        var g = Group(f.architecture, "Corners");
        Vector3 C(float deg, float dist, float lateral) => Polar(deg, Rad + dist) + Polar(deg + 90, lateral);
        // North-east: the frozen shrine. A warden's statue rimed white, a brazier kept burning before it.
        {
            var t = Group(g, "Shrine");
            var bas = P(f, FProps + "SM_Prop_Statue_Base_01", t, C(45, 9f, 0), 225, 0.9f);
            var st = P(f, FProps + "SM_Prop_Statue_03", t, C(45, 9f, 0) + Vector3.up * (bas ? BoundsOf(bas).max.y - 0.05f : 0), 225, 4.6f);
            Cap(f, t, st, 0.2f, 0.2f);
            Brazier(f, t, C(45, 4.6f, -1.8f), 1.3f, 12f, 14f);
            Drift(f, t, C(45, 6f, 2.5f), 135, 4f, 2f, 0.8f);
            foreach (var (dd, lat) in new[] { (3.2f, 2.6f), (5.8f, -3.6f), (7.5f, 4.2f) })
                P(f, Props + Pick("SM_Prop_Tomb_Stone_01", "SM_Prop_Tomb_Stone_03", "SM_Prop_Tomb_Stone_Basic_01"), t, C(45, dd, lat), 225 + R(-15, 15), R(1.0f, 1.4f));
        }
        // North-west: the undead's warning. The watch's last men on spikes, frozen; a cage; a brazier.
        {
            var t = Group(g, "Spikes");
            foreach (var (dd, lat, h) in new[] { (4.2f, -2.5f, 3.2f), (5.5f, 2.2f, 3.4f), (8.5f, -0.4f, 3.8f), (10.5f, 4.0f, 3.6f) })
            {
                P(f, FProps + Pick("SM_Prop_Corpse_Spike_01", "SM_Prop_Corpse_Spike_02", "SM_Prop_Corpse_Spike_03"), t, C(315, dd, lat), R(0, 360), h);
                Drift(f, t, C(315, dd, lat), R(0, 360), 1.8f, 1.4f, 0.45f);
            }
            P(f, FProps + "SM_Prop_Head_Spike_01", t, C(315, 2.8f, 0.5f), R(0, 360), 2.2f);
            Cap(f, t, P(f, FProps + "SM_Prop_Cage_02", t, C(315, 7f, -5f), 30, 2.6f), 0.2f, 0.1f);
            Brazier(f, t, C(315, 3.4f, 3.6f), 1.3f, 11f, 12f);
        }
        // South-east: the iced supply carts and the stores.
        {
            var t = Group(g, "Stores");
            IceCart(f, t, P(f, Props + "SM_Prop_Wagon_01_Damaged_01", t, C(135, 7.5f, 1.5f), 160, 2.4f));
            IceCart(f, t, P(f, "Assets/Synty/PolygonMapsDwarfDungeon/Prefabs/SM_Prop_Cart_01", t, C(135, 4.2f, -3.8f), 75, 1.5f));
            foreach (var (dd, lat) in new[] { (3.0f, 2.8f), (3.4f, 4.0f), (5.2f, 4.6f), (2.6f, -1.0f) })
                Cap(f, t, P(f, Props + Pick("SM_Prop_Crate_01", "SM_Prop_Crate_02", "SM_Prop_Barrel_01", "SM_Prop_Sack_01"), t, C(135, dd, lat), R(0, 360), R(0.8f, 1.1f)), 0.2f);
            Drift(f, t, C(135, 5f, 0), 45, 5f, 2.2f, 0.9f);
            Torch(f, t, C(135, 3.2f, 0.8f), 2.0f, 9f, 7f);
        }
        // South-west: the frozen patrol camp. Two tents, a fire still burning, a weapon rack, stores.
        {
            var t = Group(g, "Patrol camp");
            var tent1 = P(f, DRB + "SM_Bld_Camp_Tent_Round_01", t, C(225, 10f, -3.0f), 45, 4.2f);
            var tent2 = P(f, FProps + "SM_Prop_Tent_01", t, C(225, 9.5f, 4.5f), 10, 3.4f);
            foreach (var tent in new[] { tent1, tent2 })
                if (tent)
                {
                    var tb = BoundsOf(tent);
                    var foot = new Vector3(tb.center.x, 0, tb.center.z);
                    Drift(f, t, foot - foot.normalized * tb.extents.z, Bearing(foot.x, foot.z), tb.size.x, 1.8f, 0.7f);
                }
            var fireAt = C(225, 4.6f, 0.6f);
            P(f, Props + "SM_Prop_Campfire_Setup_01", t, fireAt, R(0, 360), 0.9f);
            Flame(f, PFX + "FX_Fire_Small_02", fireAt + Vector3.up * 0.25f, 1.0f, Fire);
            PointLight(f.lights, "Camp fire", fireAt + Vector3.up * 1.2f - fireAt.normalized * 1.0f, Fire, 14f, 18f);
            f.Fx(PFX + "FX_Smoke_White_01", fireAt + Vector3.up * 1.6f, 0.7f, Hex("5A6270"), 0.35f);
            P(f, Props + "SM_Prop_Rack_Weapon_01", t, C(225, 6.5f, -5.2f), 200, 1.8f);
            foreach (var (dd, lat) in new[] { (3.0f, -2.4f), (3.5f, 3.0f), (6.2f, 1.4f) })
                P(f, Props + Pick("SM_Prop_Sack_01", "SM_Prop_Barrel_01", "SM_Prop_Crate_02"), t, C(225, dd, lat), R(0, 360), R(0.6f, 0.9f));
            P(f, Props + "SM_Prop_Body_Skeleton_01", t, C(225, 2.4f, -0.8f), R(0, 360), 0.35f, false);
        }
    }

    // ------------------------------------------------------------------ the pass beyond: rock, pines, peaks

    static void Skyline(R35FieldKit f)
    {
        var g = Group(f.architecture, "The pass");
        var spots = new List<Vector2>();
        int placed = 0, tries = 0;
        while (placed < 120 && tries++ < 15000)
        {
            float x = R(-120, 120), z = R(-120, 120), d = Edge(x, z);
            if (d < 13f || d > 90f) continue;
            if (z > Rad + 4 && z < Rad + 40 && Mathf.Abs(x) < 44) continue;                      // the watch
            float deg = Bearing(x, z);
            if (ToMouth(deg) < 9f + 40f / Mathf.Max(d, 1)) continue;                              // keep the lanes' view open
            if (Mathf.Abs(z - StreamZ(x)) < 6 && Mathf.Abs(x) > Rad) continue;                    // the channels
            var p = new Vector2(x, z);
            if (spots.Any(q => Vector2.Distance(q, p) < (d < 30 ? 6.5f : 9.5f))) continue;
            float h = Mathf.Min(d - 1f, R(4.5f, 9f) + d * 0.1f);
            float roll = R(0, 1);
            GameObject go;
            if (roll < 0.50f) go = f.Prop(Pine + Pick("01", "02", "03"), g, At(x, z, -0.2f), R(0, 360), h * R(1.0f, 1.4f));
            else if (roll < 0.74f) go = f.Prop(Rock(), g, At(x, z, -0.4f), R(0, 360), h * R(0.5f, 0.9f));
            else if (roll < 0.84f) go = f.Prop(Pick(Env + "SM_Env_Tree_Dead_01", Env + "SM_Env_Tree_Dead_02", FEnv + "SM_Env_Tree_Dead_02"), g, At(x, z, -0.2f), R(0, 360), h * R(0.9f, 1.2f));
            else go = f.Prop(Pick(FEnv + "SM_Env_Cliff_02", FEnv + "SM_Env_Cliff_04", FEnv + "SM_Env_Cliff_Flat_02", Env + "SM_Env_Rock_Cliff_03"), g, At(x, z, -0.5f), YawTo(x, z, 0, 0) + 180, h * R(0.8f, 1.2f));
            if (!go) continue;
            if (go.name.Contains("Rock") || go.name.Contains("Cliff")) SnowCap(f, g, go);
            var b = BoundsOf(go);
            Drift(f, g, At(x, z), R(0, 360), Mathf.Max(b.size.x, 2.5f) * 1.3f, Mathf.Max(b.size.z, 2f) * 1.2f, Mathf.Min(1.4f, b.size.y * 0.18f + 0.3f));
            if (placed % 9 == 4 && d > 20 && d < 60)
                Brazier(f, g, At(x + 2.5f, z - 2.5f), 1.6f, 18f, 18f);
            spots.Add(p); placed++;
        }
        // The pass walls: crags inside the fog's reach (so they keep their shading), snow banked at their feet.
        for (int k = 0; k < 44; k++)
        {
            float deg = k * (360f / 44) + R(-3, 3), r = R(95, 130);
            var p = Polar(deg, r, -1.5f);
            var go = f.Prop(Pick(GEN + "Environment/SM_Gen_Env_Cliff_01", GEN + "Environment/SM_Gen_Env_Cliff_02", GEN + "Environment/SM_Gen_Env_Cliff_03", GEN + "Environment/SM_Gen_Env_Cliff_04", FEnv + "SM_Env_Cliff_02", Env + "SM_Env_Rock_Cliff_05"), g, p, deg + 180 + R(-25, 25), R(18, 34), false);
            if (go) { var b = BoundsOf(go); SnowCap(f, g, go); Drift(f, g, new Vector3(b.center.x, 0, b.center.z), R(0, 360), Mathf.Max(b.size.x, b.size.z) * 1.2f, Mathf.Min(b.size.x, b.size.z) * 1.2f, 2.5f); }
        }
        // Snow in the air: over the banks and the pass, not over the floor (where it would read as specks).
        foreach (var o in Out)
        {
            var side = Vector3.Cross(Vector3.up, o);
            foreach (int hand in new[] { -1, 1 })
            {
                var sn = Flame(f, Fx + "FX_Snow_01", o * (Rad + 10f) + side * hand * 18f + Vector3.up * 12f, 0.8f, Hex("E8F0F8"), 0.8f);
                if (sn) sn.name = "Snowfall";
            }
        }
    }

    // ------------------------------------------------------------------ low litter on the floor (no colliders)

    static void FloorLitter(R35FieldKit f)
    {
        var g = Group(f.props, "Litter");
        int placed = 0, tries = 0;
        while (placed < 30 && tries++ < 3000)
        {
            float x = R(-28, 28), z = R(-28, 28), d = Edge(x, z);
            if (d > -0.8f || d < -6f || Vector3.Distance(At(x, z), At(0, -18)) < 5f) continue;
            if (ToMouth(Bearing(x, z)) < 12f) continue;
            f.Prop(Pick(Props + "SM_Prop_Skull_01", Props + "SM_Prop_Skull_03", GEN + "Environment/SM_Gen_Env_Rock_Pebbles_01", GEN + "Environment/SM_Gen_Env_Rock_Pebbles_03",
                FEnv + "SM_Env_Bones_02", Props + "SM_Prop_Bones_Rotten_01", DRW + "SM_Wep_Shield_02", Props + "SM_Prop_Skull_02"),
                g, At(x, z), R(0, 360), R(0.12f, 0.34f), false);
            placed++;
        }
        // Small drifts on the floor's edge (low, under 0.5 m) so the rim melts into the yard.
        for (float deg = 5; deg < 360; deg += R(9, 16))
        {
            if (ToMouth(deg) < 11f) continue;
            Drift(f, g, Polar(deg, Rad - R(0.4f, 1.4f)), deg + R(-20, 20), R(2.5f, 5f), R(1.4f, 2.4f), R(0.12f, 0.28f));
        }
        // Cold light in the grave cracks: very faint, ice-blue.
        foreach (var s in Graves)
            PointLight(f.lights, "Rime under the grave", s + Vector3.up * 0.6f, Rime, 5f, 1.6f, false);
    }

    // ------------------------------------------------------------------ markers (the Cinder Seat's arena contract)

    static void Markers(R35FieldKit f)
    {
        var bm = f.bm;
        bm.centre = Vector3.zero;
        bm.radius = Rad - 0.5f;
        bm.halfExtents = Vector2.one * Rad;
        bm.heroStart = f.Mark("HeroStart", At(0, -18), Vector3.forward);
        bm.captainSpot = f.Mark("CaptainSpot", At(0, 16), Vector3.back);
        f.Mark("Banner", Vector3.zero, Vector3.forward);
        bm.stairSpawns = Out.Select((d, i) => f.Mark("Spawn_Stair_" + Compass[i], d * (Rad - 0.2f), -d)).ToArray();
        bm.stairFeet = Out.Select((d, i) => f.Mark("StairFoot_" + Compass[i], d * (Rad + 8.2f), -d)).ToArray();
        bm.edgeSpawns = bm.stairSpawns;
        bm.gate = bm.stairSpawns[0];
        bm.archerSpots = new[] { -54f, -36f, -18f, 18f, 36f, 54f }.Select((a, i) => f.Mark($"ArcherSpot_{i + 1:00}", Polar(a, 24.5f), -Polar(a, 1))).ToArray();
        bm.graveSpawns = Graves.Select((p, i) => f.Mark($"Spawn_Grave_{i + 1:00}", p, -p)).ToArray();
        bm.route = new Transform[0];
        bm.ambushSpawns = new Transform[0];
    }

    // ------------------------------------------------------------------ night: cold moon on snow, warm fire

    static void Night(R35FieldKit f)
    {
        Light Sun(string name, string colour, float intensity, Vector3 euler, bool shadows)
        {
            var t = Group(f.lights, name);
            t.rotation = Quaternion.Euler(euler);
            var l = t.gameObject.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = Hex(colour);
            l.intensity = intensity;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.8f;
            return l;
        }
        RenderSettings.sun = Sun("Moon on the snow", "B0D0EA", 0.8f, new Vector3(38, 145, 0), true);
        Sun("Watch fire rim", "FF9650", 0.16f, new Vector3(16, 200, 0), false);
        Sun("Sky fill", "6A98BC", 0.14f, new Vector3(55, 320, 0), false);
        RenderSettings.skybox = Sky(f.key + "_Sky");
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("34566E");
        RenderSettings.ambientEquatorColor = Hex("2F4A5C");
        RenderSettings.ambientGroundColor = Hex("24323C");
        RenderSettings.reflectionIntensity = 0.2f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Hex("1A2E42");
        RenderSettings.fogStartDistance = 60f;
        RenderSettings.fogEndDistance = 250f;
        PostVolume(f.lights, f.key + "_Post", new Grade
        {
            exposure = 0.25f, saturation = 14, contrast = 22,
            shadows = new Vector4(0.95f, 1.0f, 1.08f, 0),
            midtones = new Vector4(1.0f, 1.0f, 1.0f, 0),
            highlights = new Vector4(1.03f, 1.0f, 0.97f, 0),
            bloom = 0.32f, bloomThreshold = 1.05f, bloomScatter = 0.55f, bloomTint = new Color(1f, 0.94f, 0.86f),
            vignette = 0.26f, vignetteColor = Hex("02050A")
        });
    }

    // A clear winter night: deep navy zenith, cold blue horizon, a pale moon, stars. No violet anywhere.
    static Material Sky(string name)
    {
        const int W = 2048, H = 1024;
        var px = new Color[W * H];
        var moon = new Vector3(Mathf.Sin(145 * Mathf.Deg2Rad), 0.62f, Mathf.Cos(145 * Mathf.Deg2Rad)).normalized;
        for (int v = 0; v < H; v++)
        {
            float el = ((v + .5f) / H - .5f) * Mathf.PI, y = Mathf.Sin(el), rr = Mathf.Cos(el);
            for (int u = 0; u < W; u++)
            {
                float az = (.5f - (u + .5f) / W) * Mathf.PI * 2;
                var d = new Vector3(rr * Mathf.Cos(az), y, rr * Mathf.Sin(az));
                float t = Mathf.Clamp01(y);
                var c = Color.Lerp(Hex("2C4664"), Hex("12233C"), SS(0.0f, 0.18f, t));
                c = Color.Lerp(c, Hex("070E1C"), SS(0.15f, 0.7f, t));
                float cloud = Mathf.PerlinNoise(d.x / (y + 0.12f) * 0.8f + 20, d.z / (y + 0.12f) * 2.2f + 50) * SS(0.02f, 0.1f, y) * (1 - SS(0.3f, 0.6f, y));
                c = Color.Lerp(c, Hex("1A2A40"), SS(0.5f, 0.62f, cloud) * 0.7f);
                float ang = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d, moon), -1, 1)) * Mathf.Rad2Deg;
                c += Hex("8FB0D8") * (Mathf.Exp(-ang / 7f) * 0.35f + Mathf.Exp(-ang / 25f) * 0.12f);
                if (ang < 3.2f) c = Color.Lerp(c, Hex("EEF3FA"), 1 - SS(3.0f, 3.2f, ang));
                if (y < 0) c = Color.Lerp(Hex("2C4664"), Hex("1B2B42"), SS(0, -0.2f, y));
                c.a = 1;
                px[v * W + u] = c;
            }
        }
        var r = new System.Random(4207);
        for (int i = 0; i < 2600; i++)
        {
            int u = r.Next(W), v = H / 2 + 40 + r.Next(H / 2 - 40);
            float b = (float)Math.Pow(r.NextDouble(), 3) * 0.8f + 0.1f;
            px[v * W + u] += new Color(0.85f, 0.92f, 1f) * b;
        }
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.SetPixels(px); tex.Apply();
        var saved = SaveTexture(name, tex, false, false, W);
        string path = AssetDatabase.GetAssetPath(saved);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp; ti.mipmapEnabled = false; ti.SaveAndReimport();
        saved = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        return Mat(name, "Skybox/Panoramic", m =>
        {
            m.SetTexture("_MainTex", saved); m.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f, 0.5f)); m.SetFloat("_Exposure", 1.0f); m.SetFloat("_Rotation", 0f);
            m.SetFloat("_Mapping", 1f); m.SetFloat("_ImageType", 0f); m.SetFloat("_MirrorOnBack", 0f); m.SetFloat("_Layout", 0f);
        });
    }

    // The Cinder Seat's camera rule (nothing over 0.55 m on the floor; within 15 m outside, nothing taller than its
    // distance from the rim). The bank is built under the slope and is skipped here.
    static List<string> CameraRule(R35FieldKit f)
    {
        var bad = new List<string>();
        int examined = 0;
        foreach (var r in f.root.GetComponentsInChildren<MeshRenderer>())
        {
            if (!r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
            var b = r.bounds;
            if (b.max.y <= 0 || r.name == "GroundVisual" || r.name == "Snowfield ground" || r.name == "Snowbank" || r.name == "Far snow") continue;
            float near = Edge(Mathf.Clamp(0, b.min.x, b.max.x), Mathf.Clamp(0, b.min.z, b.max.z));
            examined++;
            if (near <= 0 && b.max.y > 0.55f || near > 0 && near < 15 && b.max.y > Mathf.Max(0.6f, near * 1.1f) + 0.3f)
                bad.Add($"Camera rule: {r.name} at {b.center:F1}, nearest edge {near:F2} m, top {b.max.y:F2} m");
        }
        f.notes.Add($"Camera rule: {examined} renderers, {bad.Count} violations.");
        foreach (var b in bad) f.notes.Add(b);
        return bad.Count > 25 ? new List<string> { $"Camera rule: {bad.Count} violations" } : new List<string>();
    }

    // Close detail renders for this scene.
    static void CloseShots(Action<string, Vector3, Vector3, float> look)
    {
        look("close_gate", new Vector3(3f, 4.5f, 24f), new Vector3(0f, 3.5f, 41f), 50);
        look("close_camp", Polar(225, 24f, 3.2f), Polar(225, 36f, 1.2f), 50);
        look("close_carts", Polar(135, 24f, 3.2f), Polar(135, 35f, 1.0f), 50);
        look("close_stream", new Vector3(-14f, 2.4f, -8f), new Vector3(-4f, 0f, 1f), 55);
    }
}
