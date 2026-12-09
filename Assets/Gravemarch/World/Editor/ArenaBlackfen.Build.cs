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

/// Blackfen as an arena: a round island of black peat (radius 29 m) standing out of the drowned fen. A sunken causeway
/// of old stones and rotten boardwalk crosses it west to east; a broken boardwalk comes in from the south. Shallow black
/// pools lie on the floor (walkable, no colliders). A peat bank with reeds, leaning headstones and bone rings the floor;
/// beyond it, black water. North: the half-sunk chapel. Corners: the drowned ribcage (NE), the fen-watch hut (SE), the
/// bog dead and their pyre (SW), the drowned graveyard (NW). Four causeways taper into reed-fringed shallows.
public static partial class ArenaBlackfen
{
    const float Rad = 29f, Lane = 10f, WaterY = -0.1f;
    static readonly float Mouth = Rad * Mathf.Sin(8f * Mathf.Deg2Rad);   // 4.04 m: half the mouth
    static readonly Vector3[] Out = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
    static readonly string[] Compass = { "N", "E", "S", "W" };
    // Warm fire is yellow-orange (a red-orange on the cold moonlight mixes towards lilac). Corpse-light is a pale
    // green-grey, never the saturated grave-green of Cold Harrow and never violet.
    static readonly Color Fire = Hex("FFA548"), Lamp = Hex("FFB866"), Corpse = Hex("A9DCC0");
    static readonly Vector3[] Graves = { At(-14.5f, 13.5f), At(16f, 13f), At(-21f, -7.5f), At(21f, 7f), At(-11f, -20.5f), At(11.5f, -19.5f) };
    // Shallow pools on the floor: x, z (in y) and mean radius (in z).
    static readonly Vector3[] Pools = { new Vector3(-11f, -8.5f, 2.3f), new Vector3(12.5f, 8.5f, 2.0f), new Vector3(-6f, 14.5f, 1.7f) };   // floor polish 2026-12-05: three, smaller
    static Material bankMat, waterMat, poolMat;

    static float Edge(float x, float z) => Mathf.Sqrt(x * x + z * z) - Rad;
    static float N(float x, float z, float f, float ox, float oz) => Mathf.PerlinNoise(x * f + ox, z * f + oz);
    static Vector3 Polar(float deg, float r, float y = 0) => new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * r, y, Mathf.Cos(deg * Mathf.Deg2Rad) * r);
    static float Bearing(float x, float z) => Mathf.Repeat(Mathf.Atan2(x, z) * Mathf.Rad2Deg, 360f);
    static float ToMouth(float deg) { float m = Mathf.Repeat(deg + 45f, 90f) - 45f; return Mathf.Abs(m); }
    // The sunken causeway (west to east) and the south boardwalk.
    static float CauseZ(float x) => 2.6f * Mathf.Sin(x * 0.07f + 0.9f) + 1.0f * Mathf.Sin(x * 0.19f + 2.2f) - 1.2f;
    static float CauseHalf(float x) => 2.2f + 0.6f * Mathf.PerlinNoise(x * 0.06f + 3, 7.7f);
    static float WalkX(float z) => 0.9f * Mathf.Sin(z * 0.09f + 0.5f) - 0.3f;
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
    // A tone per jittered cell (one stone, one shade).
    static float CellTone(float x, float z, float cell, int seed)
    {
        float gx = x / cell, gz = z / cell; int ix = Mathf.FloorToInt(gx), iz = Mathf.FloorToInt(gz);
        float best = 9, tone = 0;
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
            {
                int cx = ix + dx, cz = iz + dz;
                float px = cx + 0.1f + 0.8f * Hash01(cx, cz, seed), pz = cz + 0.1f + 0.8f * Hash01(cz, cx, seed + 7);
                float d = (px - gx) * (px - gx) + (pz - gz) * (pz - gz);
                if (d < best) { best = d; tone = Hash01(cx * 3 + 1, cz * 5 + 2, seed + 13); }
            }
        return tone;
    }

    // Break the raised roadbed into shallows beyond the portal lanes. Each end narrows and floods at a different point.
    static float LaneF(float x, float z)
    {
        float lane = 0;
        foreach (var o in Out)
        {
            float along = x * o.x + z * o.z, lateral = x * o.z - z * o.x;
            if (along < Rad - 4) continue;
            const float laneEnd = Rad + Lane;
            float shoal = SS(laneEnd + 1f, laneEnd + 12f, along);
            float across = Mathf.Abs(lateral - shoal * (o.x - o.z) * 2f);
            float end = laneEnd + 10f + (o.x + o.z) * 1.2f - across * 0.6f;
            float broken = along + shoal * (N(x, z, 0.7f, 4, 17) - 0.5f) * 2.1f;
            lane = Mathf.Max(lane, SS(Mouth + 2.6f - 3f * shoal, Mouth + 1f - 3f * shoal, across)
                * SS(end + 1f, end - 7f, broken));
        }
        return lane;
    }
    // Ground height: the floor at 0; the land falls under the black water outside the bank; the causeways stay up.
    static float Low(float x, float z)
    {
        float d = Edge(x, z);
        if (d <= 0.3f) return 0;
        return -0.42f * SS(0.3f, 7f, d) * (1 - LaneF(x, z));
    }

    // The peat bank round the floor: an irregular lip, a crest 0.7 to 1.5 m, falling into the water behind; gone at the
    // mouths; never above 0.85 x the distance from the rim + 0.2 (the camera rule).
    static float BankTop(float deg) => 0.7f + 0.55f * Mathf.PerlinNoise(deg / 18f, 3.7f) + 0.3f * Mathf.PerlinNoise(deg / 6f, 9.1f);
    static float BankLip(float deg) => 0.2f + 1.3f * SS(0.3f, 0.8f, Mathf.PerlinNoise(deg / 14f, 5.5f));
    static float BankY(float x, float z)
    {
        float d = Edge(x, z), deg = Bearing(x, z);
        float dd = d - BankLip(deg), top = BankTop(deg);
        float prof = dd <= 0 ? 0 : top * SS(0, 2.8f, dd) - (top + 0.42f) * SS(3.5f, 8.5f, dd);
        prof = Mathf.Min(prof, d * 0.85f + 0.2f);
        float m = SS(9.5f, 15f, ToMouth(deg));
        return Mathf.Lerp(Low(x, z) - 0.06f, prof - 0.04f, m);
    }
    static float PoolR(int i, float ang) => Pools[i].z * (0.78f + 0.36f * Mathf.PerlinNoise(Mathf.Cos(ang) * 1.3f + i * 7.1f, Mathf.Sin(ang) * 1.3f + i * 3.3f));
    static float PoolSd(int i, float x, float z)
    {
        float dx = x - Pools[i].x, dz = z - Pools[i].y;
        return Mathf.Sqrt(dx * dx + dz * dz) - PoolR(i, Mathf.Atan2(dz, dx));
    }

    public static void Build()
    {
        var f = new R35FieldKit("Blackfen", "blackfen", "Blackfen", "Arena", 51711, "A43");
        Directory.CreateDirectory(WorkDir);
        Materials(f);
        Ground(f);
        Water(f);
        Bank(f);
        using (var ground = new GroundSnap(f.ground.Find("GroundVisual"), f.ground.Find("Fen ground"),
                   f.ground.Find("Black water/Black water"), f.props.Find("Peat bank")))
        {
            Rim(f, ground);
            Lanes(f, ground);
            Chapel(f, ground);
            Corners(f, ground);
            Fen(f, ground);
        }
        FloorLitter(f);
        Markers(f);
        Night(f);
        var errors = CameraRule(f);
        if (f.bm.stairSpawns.Length != 4 || f.bm.stairFeet.Length != 4 || f.bm.archerSpots.Length != 6 || f.bm.graveSpawns.Length != 6 || !f.bm.edgeSpawns.SequenceEqual(f.bm.stairSpawns))
            errors.Add("Arena marker contract incomplete");
        if (f.bm.IsRoad) errors.Add("Blackfen still has a road route");
        Physics.SyncTransforms();
        foreach (Transform m in f.markers)
            if (!Physics.Raycast(m.position + Vector3.up, Vector3.down, out var hit, 2, 1) || Mathf.Abs(hit.point.y) > 0.02f)
                errors.Add("No level floor under " + m.name);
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
        if (leaks > 0) errors.Add($"Containment: {leaks} rays leave the floor");
        f.Finish("blackfen", errors, WorkDir);
    }

    // ------------------------------------------------------------------ generated materials: peat bank, black water

    static float Tile(float x, float z, float fr, float o)
    {
        const float S = 512;
        float a = Mathf.PerlinNoise(x * fr + o, z * fr + o), b = Mathf.PerlinNoise((x - S) * fr + o, z * fr + o);
        float c = Mathf.PerlinNoise(x * fr + o, (z - S) * fr + o), d = Mathf.PerlinNoise((x - S) * fr + o, (z - S) * fr + o);
        float tx = x / S, tz = z / S;
        return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), tz);
    }

    static void Materials(R35FieldKit f)
    {
        // The bank: peat with moss, dead-reed straw (tiles).
        var tex = f.Paint("PeatBank", 512, 512, (u, v) =>
        {
            float x = u * 512, z = v * 512;
            float a = Tile(x, z, 0.03f, 3), b = Tile(x, z, 0.12f, 9), g = Tile(x, z, 0.5f, 21);
            var c = Color.Lerp(Hex("1E1712"), Hex("44352A"), a * 0.6f + b * 0.25f + g * 0.15f);
            float moss = SS(0.5f, 0.66f, Tile(x, z, 0.045f, 40) * 0.7f + g * 0.3f);
            c = Color.Lerp(c, Color.Lerp(Hex("2C3A1C"), Hex("55602E"), g), moss * 0.8f);
            float straw = SS(0.62f, 0.8f, Tile(x * 0.5f, z * 3f, 0.4f, 7)) * SS(0.45f, 0.65f, b);
            return Color.Lerp(c, Hex("8A7650"), straw * 0.45f);
        });
        var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex));
        ti.wrapMode = TextureWrapMode.Repeat; ti.SaveAndReimport();
        bankMat = Lit(f.key + "_PeatBank", Color.white, 0.22f, tex: tex);
        bankMat.mainTextureScale = new Vector2(80, 5);
        bankMat.SetFloat("_EnvironmentReflections", 0); bankMat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        bankMat.SetFloat("_SpecularHighlights", 0); bankMat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        EditorUtility.SetDirty(bankMat);

        // Black water: near-black peat water, glossy, with a slow ripple normal so the moon and the lanterns break up on
        // it instead of lying as flat discs; faint scum in the body.
        float Hgt(float x, float z) => Tile(x, z, 0.035f, 3) * 0.55f + Tile(x, z, 0.11f, 11) * 0.3f + Tile(x, z, 0.33f, 29) * 0.15f;
        var nrm = f.Paint("BlackWaterNormal", 512, 512, (u, v) =>
        {
            float x = u * 512, z = v * 512;
            float dx = Hgt(x + 1, z) - Hgt(x - 1, z), dz = Hgt(x, z + 1) - Hgt(x, z - 1);
            var n = new Vector3(-dx * 9f, -dz * 9f, 1f).normalized;
            return new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f);
        });
        string np = AssetDatabase.GetAssetPath(nrm);
        var ni = (TextureImporter)AssetImporter.GetAtPath(np);
        ni.textureType = TextureImporterType.NormalMap; ni.wrapMode = TextureWrapMode.Repeat; ni.sRGBTexture = false; ni.SaveAndReimport();
        nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(np);
        var body = f.Paint("BlackWaterBody", 512, 512, (u, v) =>
        {
            float x = u * 512, z = v * 512;
            float a = Tile(x, z, 0.02f, 5), scum = SS(0.6f, 0.75f, Tile(x, z, 0.06f, 50) * 0.7f + Tile(x, z, 0.4f, 9) * 0.3f);
            var c = Color.Lerp(Hex("0A0D0C"), Hex("141A15"), a);
            return Color.Lerp(c, Hex("2A3220"), scum * 0.5f);
        });
        var bi = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(body));
        bi.wrapMode = TextureWrapMode.Repeat; bi.SaveAndReimport();
        waterMat = Lit(f.key + "_BlackWater", Color.white, 0.9f, tex: body);
        waterMat.SetTexture("_BumpMap", nrm);
        waterMat.SetFloat("_BumpScale", 0.45f);
        waterMat.EnableKeyword("_NORMALMAP");
        waterMat.SetFloat("_EnvironmentReflections", 1); waterMat.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        waterMat.SetFloat("_SpecularHighlights", 1); waterMat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
        EditorUtility.SetDirty(waterMat);

        // Shallow pools on the floor: peat-stained but see-through-looking, a lighter teal-brown body with the same ripple,
        // so they read as water over mud rather than holes.
        var shallow = f.Paint("ShallowPoolBody", 256, 256, (u, v) =>
        {
            float x = u * 256, z = v * 256;
            float a = Tile(x, z, 0.03f, 6), silt = Tile(x, z, 0.12f, 17);
            var c = Color.Lerp(Hex("2C3632"), Hex("45524A"), a * 0.6f + silt * 0.4f);
            return Color.Lerp(c, Hex("4C5536"), SS(0.62f, 0.78f, Tile(x, z, 0.07f, 44)) * 0.5f);
        });
        var si = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(shallow));
        si.wrapMode = TextureWrapMode.Repeat; si.SaveAndReimport();
        poolMat = Lit(f.key + "_ShallowPool", Color.white, 0.93f, tex: shallow);
        poolMat.SetTexture("_BumpMap", nrm);
        poolMat.SetFloat("_BumpScale", 0.6f);
        poolMat.EnableKeyword("_NORMALMAP");
        poolMat.SetFloat("_EnvironmentReflections", 1); poolMat.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        poolMat.SetFloat("_SpecularHighlights", 1); poolMat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
        EditorUtility.SetDirty(poolMat);
    }

    // ------------------------------------------------------------------ ground

    static (Color albedo, Color glow) Surface(float x, float z)
    {
        float d = Edge(x, z);
        float n = N(x, z, 0.19f, 31, 77), n2 = N(x, z, 0.061f, 5, 13), grit = N(x, z, 3.3f, 42, 12), big = N(x, z, 0.027f, 91, 3);
        float fine = N(x, z, 1.1f, 17, 64);
        // Peat: wet black-brown hollows, drier brown hummocks, olive moss, dead-reed straw, standing wet.
        var c = Color.Lerp(Hex("2A2119"), Hex("4E3D2D"), SS(0.15f, 0.8f, n * 0.5f + n2 * 0.3f + big * 0.2f));
        c = Color.Lerp(c, Hex("6E5A42"), SS(0.6f, 0.86f, n2 * 0.6f + fine * 0.4f) * 0.6f);
        float moss = SS(0.56f, 0.72f, N(x, z, 0.085f, 18, 44) * 0.7f + fine * 0.3f);
        c = Color.Lerp(c, Color.Lerp(Hex("2B3519"), Hex("4F5A2A"), grit * 0.7f + fine * 0.3f), moss * 0.75f);
        float straw = SS(0.68f, 0.8f, N(x, z, 0.12f, 55, 21)) * SS(0.6f, 0.86f, N(x * 2.2f, z * 7.5f, 1f, 9, 3) * 0.6f + grit * 0.4f);
        c = Color.Lerp(c, Hex("8C7A52"), straw * 0.5f);
        c = Color.Lerp(c, Hex("1C1611"), SS(0.7f, 0.86f, N(x, z, 0.23f, 70, 12)) * 0.3f);
        // Trodden ground: paler, packed mud in broad patches where feet have worn the moss away.
        float trod = SS(0.55f, 0.75f, N(x, z, 0.05f, 61, 29) * 0.75f + fine * 0.25f);
        c = Color.Lerp(c, Color.Lerp(Hex("6A5842"), Hex("85715A"), grit), trod * 0.45f);
        // Roots: thin pale-brown runs where a noise field crosses its middle.
        float rootN = N(x, z, 0.32f, 33, 66) * 0.8f + N(x, z, 1.7f, 2, 5) * 0.2f;
        float root = SS(0.035f, 0.0f, Mathf.Abs(rootN - 0.5f)) * SS(0.5f, 0.7f, N(x, z, 0.09f, 14, 3));
        c = Color.Lerp(c, Hex("5C4630"), root * 0.75f);
        // Grit: small stones and pebbles.
        float peb = SS(0.86f, 0.92f, N(x, z, 4.2f, 27, 19)) * SS(0.4f, 0.7f, N(x, z, 0.4f, 6, 2));
        c = Color.Lerp(c, Color.Lerp(Hex("5E5B50"), Hex("8A8673"), fine), peb * 0.85f);
        // Wet: darker, cooler damp streaks (the floor material carries a soft moon sheen).
        float damp = SS(0.6f, 0.78f, N(x, z, 0.14f, 72, 40));
        c = Color.Lerp(c, Hex("231E19"), damp * 0.35f);
        // Scattered bone: pale fragments in a few patches.
        float bones = SS(0.8f, 0.9f, N(x, z, 1.9f, 3, 81)) * SS(0.62f, 0.78f, N(x, z, 0.13f, 17, 6));
        c = Color.Lerp(c, Hex("D2CBB2"), bones * 0.8f);

        // The sunken causeway: old stones, half of them under the mud, rotten boardwalk over some stretches.
        float lane = LaneF(x, z);
        float dc = Mathf.Abs(z - CauseZ(x)) + (n - 0.5f) * 0.9f, hw = CauseHalf(x);
        float causeFade = SS(Rad + Lane + 10f, Rad + Lane + 2f, Mathf.Abs(x) + (n - 0.5f) * 2f);
        float cause = Mathf.Max(SS(hw + 0.35f, hw - 0.35f, dc) * causeFade, lane * SS(0.35f, 0.55f, N(x, z, 0.21f, 4, 4) * 0.6f + 0.4f));
        // The south boardwalk: from the south causeway to the crossing.
        float dw = Mathf.Abs(x - WalkX(z)) + (grit - 0.5f) * 0.1f;
        float walk = SS(1.45f, 1.3f, dw) * SS(CauseZ(0) - 1.5f, CauseZ(0) - 3f, z) * SS(-(Rad + Lane + 10f), -(Rad + Lane + 2f), z + (n - 0.5f) * 2f);
        float boardSec = SS(0.5f, 0.56f, N(x * 0.05f, 3.1f, 1f, 2, 0)) * SS(hw - 0.2f, hw - 0.6f, dc);
        if (cause > 0.01f)
        {
            float joint = SS(0.0f, 0.06f, CellEdge(x + 0.3f * n, z, 0.85f, 31)), tone = CellTone(x + 0.3f * n, z, 0.85f, 31);
            var stone = Color.Lerp(Hex("4B4D45"), Hex("77755F"), tone * 0.6f + fine * 0.4f);
            stone = Color.Lerp(stone, Hex("66724A"), SS(0.6f, 0.85f, N(x, z, 0.9f, 8, 8)) * 0.45f);     // lichen
            var paved = Color.Lerp(Hex("15110E"), stone, joint);
            float present = SS(0.36f, 0.52f, N(x, z, 0.32f, 12, 50) * 0.7f + grit * 0.3f);
            var mud = Color.Lerp(Hex("1A1511"), Hex("2E241C"), fine);
            var surf = Color.Lerp(mud, paved, present);
            if (boardSec > 0.01f)
            {
                float k = x / 0.34f; int ki = Mathf.FloorToInt(k); float fr = k - ki;
                float gap = SS(0.0f, 0.12f, fr) * SS(1f, 0.9f, fr);
                float pt = Hash01(ki, 7, 3);
                bool missing = Hash01(ki, 11, 5) > 0.8f;
                var plank = Color.Lerp(Hex("3E3125"), Hex("6E5A42"), pt * 0.6f + N(x * 6f, z * 0.5f, 1f, ki, 1) * 0.4f);
                plank = Color.Lerp(plank, Hex("221A14"), SS(0.6f, 0.8f, N(x, z, 1.4f, ki, 9)) * 0.6f);      // rot
                plank = Color.Lerp(Hex("0F0C0A"), plank, gap);
                surf = Color.Lerp(surf, missing ? Hex("0E0C0A") : plank, boardSec);
            }
            c = Color.Lerp(c, surf, cause * 0.92f);
        }
        if (walk > 0.01f)
        {
            float k = z / 0.3f; int ki = Mathf.FloorToInt(k); float fr = k - ki;
            float gap = SS(0.0f, 0.13f, fr) * SS(1f, 0.88f, fr);
            float pt = Hash01(ki, 3, 9);
            bool missing = Hash01(ki, 5, 2) > 0.84f || Hash01(Mathf.FloorToInt(ki / 3f), 8, 1) > 0.86f;
            float ragged = SS(1.3f, 1.0f, dw + (Hash01(ki, 4, 4) - 0.5f) * 0.6f);
            var plank = Color.Lerp(Hex("433528"), Hex("75604A"), pt * 0.6f + N(x * 0.5f, z * 6f, 1f, ki, 3) * 0.4f);
            plank = Color.Lerp(plank, Hex("231B15"), SS(0.62f, 0.8f, N(x, z, 1.3f, 1, ki)) * 0.6f);
            plank = Color.Lerp(Hex("100C0A"), plank, gap);
            if (missing) plank = Color.Lerp(Hex("0D0B09"), Hex("221A14"), fine);
            c = Color.Lerp(c, plank, walk * ragged);
        }
        // Shallow pools: a wet black rim and moss at the edge (the water itself is a mesh).
        for (int i = 0; i < Pools.Length; i++)
        {
            float sd = PoolSd(i, x, z);
            if (sd > 1.6f) continue;
            c = Color.Lerp(c, Color.Lerp(Hex("5E5040"), Hex("7A6A54"), fine), SS(1.5f, 0.5f, sd) * SS(-0.1f, 0.25f, sd) * 0.6f);   // pale silt rim
            c = Color.Lerp(c, Hex("4A5A2C"), SS(1.3f, 0.8f, sd) * SS(0.5f, 0.9f, sd) * SS(0.35f, 0.65f, fine) * 0.7f);              // moss
            c = Color.Lerp(c, Hex("3A3226"), SS(0.25f, -0.1f, sd) * 0.6f);                                                         // the wet lip
        }
        // Drowned graves: a sodden pit, black water in it, rotten boards and pale bone; corpse-light in the water.
        var g = Color.black;
        foreach (var s in Graves)
        {
            float wob = (N(x, z, 0.55f, s.x, s.z) - 0.5f) * 0.9f;
            float dg = Vector2.Distance(new Vector2(x, z), new Vector2(s.x, s.z)) + wob;
            if (dg > 2.8f) continue;
            var clods = Color.Lerp(Hex("2A2119"), Hex("6A6252"), grit);
            float ring = SS(2.7f, 1.7f, dg) * SS(0.35f, 0.6f, N(x, z, 1.6f, 8, 1) * 0.6f + grit * 0.4f);
            c = Color.Lerp(c, clods, ring * 0.8f);
            var pit = Color.Lerp(Hex("0A0C0B"), Hex("1A1D18"), fine);
            float boards = SS(0.72f, 0.82f, N(x * 0.6f, z * 5f, 1.2f, s.x, 2)) * SS(1.5f, 1.1f, dg);
            pit = Color.Lerp(pit, Hex("4A3A2A"), boards * 0.7f);
            float bone = SS(0.82f, 0.9f, N(x, z, 2.6f, s.z, 4)) * SS(1.3f, 0.6f, dg);
            pit = Color.Lerp(pit, Hex("D8D0B6"), bone * 0.85f);
            c = Color.Lerp(c, pit, SS(1.45f, 0.95f, dg));
            float glow = SS(1.0f, 0.2f, dg) * SS(0.45f, 0.75f, N(x, z, 2.1f, 3, 9) * 0.6f + grit * 0.4f) * 0.8f * (1 - bone);
            if (glow > g.maxColorComponent) g = Corpse * glow;
        }
        // Outside the rim: wet mud going under the water; the causeways keep their stones.
        if (d > -1f)
        {
            var wet = Color.Lerp(Hex("15110D"), Hex("2A2219"), n2 * 0.6f + grit * 0.4f);
            wet = Color.Lerp(wet, Hex("34401E"), moss * 0.5f);
            var outside = Color.Lerp(wet, c, Mathf.Max(lane, Mathf.Max(cause * 0.8f, walk)) * 0.9f);
            c = Color.Lerp(c, outside, SS(-1f, 2f, d + (grit - 0.5f) * 0.8f));
            g *= 1 - SS(0, 1.5f, d);
        }
        return (c, g);
    }

    static void Ground(R35FieldKit f)
    {
        const float S = 72f;
        var court = f.Grid("Floor", 72, 72, (u, v) => { float x = (u - 0.5f) * S, z = (v - 0.5f) * S; return At(x, z, Low(x, z)); });
        var floor = f.PaintFloor(court, new Vector2(S, S), "FloorPeat", "FloorCorpseLight", 2048, 2048, (u, v) => Surface((u - 0.5f) * S, (v - 0.5f) * S), "Floor");
        const float A = 240f;
        var apron = f.Grid("Fenland", 120, 120, (u, v) => { float x = (u - 0.5f) * A, z = (v - 0.5f) * A; return At(x, z, Low(x, z) - 0.03f); });
        var land = f.PaintFloor(apron, new Vector2(A, A), "FenlandAlbedo", null, 2048, 2048, (u, v) =>
        {
            var s = Surface((u - 0.5f) * A, (v - 0.5f) * A);
            return (s.albedo, Color.black);
        }, "Fenland");
        // A soft moon sheen on the wet peat (specular only: sky reflections stay off, they turn mud lilac).
        floor.SetFloat("_Smoothness", 0.34f);
        floor.SetFloat("_SpecularHighlights", 1); floor.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
        foreach (var m in new[] { floor, land })
        {
            m.SetFloat("_DetailAlbedoMapScale", 0.7f);
            m.SetFloat("_DetailNormalMapScale", 0.45f);
            EditorUtility.SetDirty(m);
        }
        var visuals = f.ground.Cast<Transform>().Where(t => t.name == "GroundVisual").ToArray();
        visuals[1].name = "Fen ground";
        f.GroundBox(Vector3.zero, At(100, 100, 2));
        f.notes.Add("Ground: 72 m floor at 2048 px, 240 m fenland at 2048 px, ground box 100 m.");
    }

    // ------------------------------------------------------------------ black water: the fen and the shallow pools

    static void Water(R35FieldKit f)
    {
        var g = Group(f.ground, "Black water");
        // The fen: an annulus from the rim out to 450 m; UVs in world metres / 9 so the ripple normal is continuous.
        var mesh = f.Grid("FenWater", 180, 24, (u, v) => Polar(u * 360f, Rad + 0.5f + Mathf.Pow(v, 2.2f) * 420f, WaterY));
        mesh.uv = mesh.vertices.Select(p => new Vector2(p.x, p.z) / 9f).ToArray();
        mesh.RecalculateNormals(); mesh.RecalculateTangents();
        EditorUtility.SetDirty(mesh);
        f.MeshObject("Black water", g, mesh, waterMat).isStatic = true;
        // The shallow pools on the floor: films of water 1.2 cm up, walkable (no colliders).
        for (int i = 0; i < Pools.Length; i++)
        {
            int k = i;
            var pm = f.Grid("Pool_" + i, 40, 5, (u, v) =>
            {
                float a = (1 - u) * Mathf.PI * 2, r = PoolR(k, a) * v;   // (1 - u): faces up (pass 3 had them culled from above)
                return new Vector3(Pools[k].x + Mathf.Cos(a) * r, 0.012f, Pools[k].y + Mathf.Sin(a) * r);
            });
            pm.uv = pm.vertices.Select(p => new Vector2(p.x, p.z) / 9f).ToArray();
            pm.RecalculateNormals(); pm.RecalculateTangents();
            EditorUtility.SetDirty(pm);
            f.MeshObject("Black water pool", g, pm, poolMat).isStatic = true;
        }
    }

    // ------------------------------------------------------------------ the rim: blockers, the peat bank, its dressing

    static void Bank(R35FieldKit f)
    {
        var mesh = f.Grid("PeatBankMesh", 360, 16, (u, v) =>
        {
            float deg = u * 360f, d = 0.2f + v * 11.8f;
            float r = Rad + d + (Mathf.PerlinNoise(u * 40f, 1.3f) - 0.5f) * 0.4f * SS(0.5f, 2f, d);
            var p = Polar(deg, r);
            p.y = BankY(p.x, p.z);
            return p;
        });
        var go = f.MeshObject("Peat bank", f.props, mesh, bankMat);
        go.isStatic = true;
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
    }

    // The swamp Foliage graph shows pink on reeds, brush and tree cards in the review renderer.
    // Dress this scene with the Dark Fantasy plant meshes and keep their original materials.
    static readonly string[] Reeds = { Env + "SM_Env_Plant_Grass_01", Env + "SM_Env_Plant_Grass_02",
        Env + "SM_Env_Plant_Grass_Patch_01", Env + "SM_Env_Plant_Fern_01", Env + "SM_Env_Plant_Fern_02" };
    static readonly string[] Stones = { SWP + "SM_Prop_Tombstone_01", SWP + "SM_Prop_Tombstone_02", SWP + "SM_Prop_Tombstone_03", SWP + "SM_Prop_Tombstone_04", DFA + "Props/SM_Prop_Tomb_Stone_01", DFA + "Props/SM_Prop_Tomb_Stone_02", DFA + "Props/SM_Prop_Tomb_Stone_03", DFA + "Props/SM_Prop_Tomb_Stone_04", DFA + "Props/SM_Prop_Tomb_Stone_05", DFA + "Props/SM_Prop_Tomb_Stone_06", DFA + "Props/SM_Prop_Tomb_Stone_Basic_01", DFA + "Props/SM_Prop_Tomb_Stone_Basic_02", DFO + "Props/SM_Prop_Grave_01" };
    static readonly string[] Logs = { SWE + "SM_Env_Swamp_Log_01", SWE + "SM_Env_Swamp_Log_02", SWE + "SM_Prop_Swamp_Log_01", SWE + "SM_Prop_Swamp_Log_02", SWE + "SM_Prop_Swamp_Log_03", SWE + "SM_Prop_Swamp_Log_04", SWE + "SM_Prop_Swamp_Log_05", SWE + "SM_Prop_Swamp_Log_06", SWE + "SM_Prop_Swamp_Log_07", SWE + "Swamp_Tree_Root_01", SWE + "Swamp_Tree_Root_02", SWE + "Swamp_Tree_Root_04", SWE + "Swamp_Tree_Root_05" };
    static readonly string[] BonePiles = { SWP + "SM_Prop_Bone_Pile_01", SWP + "SM_Prop_Bone_Pile_02", SWP + "SM_Prop_Bone_Ribcage_01", DFA + "Props/SM_Prop_Bone_Pile_01", DFA + "Props/SM_Prop_Bone_Pile_02", DFA + "Props/SM_Prop_Skull_Pile_01", DFA + "Props/SM_Prop_Skull_Pile_02", DFA + "Props/SM_Prop_Skull_Pile_03", DFO + "Props/SM_Prop_Bone_Pile_01", DFO + "Environment/SM_Env_Bones_01", DFO + "Environment/SM_Env_Bones_04", DFO + "Environment/SM_Env_Bones_06" };
    static readonly string[] DeadTrees = { SWE + "SM_Env_Tree_Dead_01", SWE + "SM_Env_Tree_Dead_02", DFA + "Environment/SM_Env_Tree_Dead_01", DFA + "Environment/SM_Env_Tree_Dead_02", DFA + "Environment/SM_Env_Tree_Dead_03", DFA + "Environment/SM_Env_Tree_Dead_04", DR + "Environments/SM_Env_Tree_Dead_01", DR + "Environments/SM_Env_Tree_Dead_02", DR + "Environments/SM_Env_Tree_Dead_Windswept_01", DR + "Environments/SM_Env_Tree_Dead_Windswept_02", GEN + "Environment/SM_Gen_Env_Tree_Dead_01", GEN + "Environment/SM_Gen_Env_Tree_Dead_02", GEN + "Environment/SM_Gen_Env_Tree_Dead_03", DFO + "Environment/SM_Env_Tree_Dead_01", DFO + "Environment/SM_Env_Tree_Dead_02" };

    // A leaning piece: placed, then tipped about its foot.
    static void Lean(GroundSnap ground, GameObject go, float maxDeg)
    {
        if (!go) return;
        var b = BoundsOf(go);
        if (!ground.TryHeight(b, out float y))
        {
            Object.DestroyImmediate(go);
            return;
        }
        float sink = y - b.min.y;
        var foot = new Vector3(b.center.x, b.min.y, b.center.z);
        go.transform.RotateAround(foot, Vector3.right, R(-maxDeg, maxDeg));
        go.transform.RotateAround(foot, Vector3.forward, R(-maxDeg, maxDeg));
        Seat(ground, go, sink);   // a tilt changes the footprint and can bring it closer to the floor
    }

    static void Rim(R35FieldKit f, GroundSnap ground)
    {
        var rim = Group(f.architecture, "Rim");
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
        // On the bank: reed beds, leaning headstones, moss, logs and roots, bone, dead brush, broken fences, the dead.
        for (float deg = 0; deg < 360; deg += R(1.1f, 2.0f))
        {
            if (ToMouth(deg) < 12.5f) continue;
            float roll = R(0, 1);
            bool setPiece = Mathf.Abs(Mathf.DeltaAngle(deg, 45 + Mathf.Round((deg - 45) / 90f) * 90)) < 10f;
            if (setPiece && roll > 0.45f) continue;
            if (roll < 0.34f)
                Lean(ground, P(f, ground, Pick(Reeds), rim, Polar(deg + R(-0.6f, 0.6f), Rad + R(1.2f, 4.5f)), R(0, 360), R(1.1f, 2.4f), false), 6);
            else if (roll < 0.44f)
                Lean(ground, P(f, ground, Pick(Stones), rim, Polar(deg, Rad + R(1.4f, 3.6f), -R(0.08f, 0.3f)), deg + 180 + R(-35, 35), R(0.8f, 1.35f)), 16);
            else if (roll < 0.51f)
                P(f, ground, SWE + Pick("SM_Env_MossMound_01", "SM_Env_MossMound_02", "SM_Env_MossMound_03"), rim, Polar(deg, Rad + R(0.7f, 3f)), R(0, 360), R(0.25f, 0.6f), false);
            else if (roll < 0.59f)
                P(f, ground, Pick(Logs), rim, Polar(deg, Rad + R(2.2f, 5f), -0.1f), R(0, 360), R(0.5f, 1.3f));
            else if (roll < 0.66f)
                P(f, ground, Pick(BonePiles), rim, Polar(deg, Rad + R(1.0f, 3.0f)), R(0, 360), R(0.25f, 0.6f), false);
            else if (roll < 0.72f)
                P(f, ground, Pick(FEnv + "SM_Env_Bush_Dead_01", FEnv + "SM_Env_Bush_Dead_02", FEnv + "SM_Env_Bush_Dead_03", FEnv + "SM_Env_Bush_Dead_04"), rim, Polar(deg, Rad + R(1.6f, 4f)), R(0, 360), R(0.8f, 1.7f), false);
            else if (roll < 0.77f)
                Lean(ground, P(f, ground, Pick(SWP + "SM_Prop_Fence_Broken_01", SWP + "SM_Prop_Fence_01", SWP + "SM_Prop_Fence_03", SWP + "SM_Prop_CemeteryFence_01", SWP + "SM_Prop_CemeteryFence_02"), rim, Polar(deg, Rad + R(2.2f, 4f)), deg + 90 + R(-20, 20), R(0.9f, 1.3f)), 12);
            else if (roll < 0.82f)
                P(f, ground, Pick(Props + "SM_Prop_Body_Skeleton_01", Props + "SM_Prop_Body_Skeleton_02", Props + "SM_Prop_Body_Skeleton_03", FProps + "SM_Prop_Coffin_01_Damaged_01", DRP + "SM_Prop_DeadBody_Nomad_01", DRP + "SM_Prop_DeadBody_Nomad_03"), rim, Polar(deg, Rad + R(1.2f, 2.8f)), R(0, 360), R(0.35f, 0.6f), false);
            else if (roll < 0.87f)
                Lean(ground, P(f, ground, Pick(SWP + "SM_Prop_Jetty_Support_01", SWP + "SM_Prop_Jetty_Support_02", FProps + "SM_Prop_Grave_01"), rim, Polar(deg, Rad + R(2.6f, 4.5f), -0.2f), R(0, 360), R(1.3f, 2.3f)), 14);
        }
        // Lanterns round the bank: warm pools on the wet ground. Three kinds, so neighbours differ.
        string[] lamps = { SWP + "SM_Prop_Swamp_Lantern_02", FProps + "SM_Prop_Torch_05", SWP + "SM_Prop_Swamp_Lantern_02", FProps + "SM_Prop_Candle_Stand_02" };
        int li = 0;
        foreach (float bearing in new[] { 26f, 63f, 113f, 156f, 204f, 247f, 294f, 336f })
        {
            float deg = bearing + R(-4, 4);
            var p = Polar(deg, Rad + R(1.4f, 2.6f));
            string kind = lamps[li++ % lamps.Length];
            bool torch = kind.Contains("Torch"), candle = kind.Contains("Candle");
            var lamp = P(f, ground, kind, rim, p, deg + 180 + R(-20, 20), candle ? 1.5f : R(2.0f, 2.4f));
            if (!lamp) continue;
            var tb = BoundsOf(lamp);
            var top = new Vector3(tb.center.x, tb.max.y - (torch || candle ? 0.05f : 0.35f), tb.center.z);
            Flame(f, PFX + "FX_Fire_Small_02", top, torch ? 0.55f : 0.3f, Fire);
            PointLight(f.lights, "Rim lantern", top + Vector3.up * 0.4f - p.normalized * 1.2f, Lamp, 10f, 9f);
        }
    }

    static GameObject P(R35FieldKit f, GroundSnap ground, string path, Transform group, Vector3 at, float yaw, float height, bool shadow = true)
    {
        return Wet(f, ground, path, group, at, yaw, height, Mathf.Max(0.06f, -at.y), shadow);
    }

    static GameObject Seat(GroundSnap ground, GameObject go, float sink)
    {
        if (!go) return null;
        if (!ground.TrySeat(go, sink))
        {
            Object.DestroyImmediate(go);
            return null;
        }

        var bb = BoundsOf(go);
        if (!Ok(bb))
        {
            var c = bb.center;
            go.transform.RotateAround(c, Vector3.up, 90);
            var b2 = BoundsOf(go);
            if (Near(b2) < Near(bb)) go.transform.RotateAround(c, Vector3.up, -90);
        }

        for (int k = 0; k < 40; k++)
        {
            if (!ground.TrySeat(go, sink)) break;
            var b = BoundsOf(go);
            if (Ok(b)) return go;
            float gap = Mathf.Max(0.1f, (b.max.y - 0.25f) / 1.1f - Near(b));
            var o = new Vector3(b.center.x, 0, b.center.z);
            var outward = o.sqrMagnitude > 0.01f ? o.normalized : Vector3.forward;
            go.transform.position += outward * (gap + 0.1f);
        }
        Object.DestroyImmediate(go);
        return null;
    }

    // The camera rule (CameraRule below) with a 5 cm margin: low pieces may stand anywhere.
    static bool Ok(Bounds b) { float n = Near(b); return b.max.y <= 0.5f || n > 0 && (n >= 15 || b.max.y <= Mathf.Max(0.6f, n * 1.1f) + 0.25f); }
    static float Near(Bounds b) => Edge(Mathf.Clamp(0, b.min.x, b.max.x), Mathf.Clamp(0, b.min.z, b.max.z));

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

    // Seat against the higher of the peat and water, with enough burial for roots, stilts and drowned ruins.
    static GameObject Wet(R35FieldKit f, GroundSnap ground, string path, Transform group, Vector3 at, float yaw, float height, float sink, bool shadow = true)
    {
        return Seat(ground, f.Prop(path, group, at, yaw, height, shadow), sink);
    }

    // ------------------------------------------------------------------ the four causeways (portal mouths)

    static void Lanes(R35FieldKit f, GroundSnap ground)
    {
        for (int i = 0; i < 4; i++)
        {
            var dir = Out[i];
            var side = Vector3.Cross(Vector3.up, dir);
            var t = Group(f.architecture, "Causeway " + Compass[i]);
            float start = Rad * Mathf.Cos(8f * Mathf.Deg2Rad);
            foreach (int hand in new[] { -1, 1 })
                f.Wall($"Lane_{Compass[i]}_{(hand < 0 ? "L" : "R")}", dir * start + side * (hand * (Mouth + 0.4f)), dir * (Rad + Lane) + side * (hand * (Mouth + 0.4f)), 0.8f, 2.2f);
            f.Wall($"Lane_{Compass[i]}_End", dir * (Rad + Lane) - side * (Mouth + 0.8f), dir * (Rad + Lane) + side * (Mouth + 0.8f), 0.8f, 2.2f);
            float laneYaw = Quaternion.LookRotation(dir).eulerAngles.y;
            // The causeway's edges: old mooring posts leaning out of the water, reeds, a drowned headstone.
            foreach (int hand in new[] { -1, 1 })
                for (float s = 1.2f; s < Lane + 6; s += R(1.6f, 2.6f))
                {
                    var p = dir * (Rad + s) + side * (hand * (Mouth + R(1.6f, 2.6f)));
                    float roll = R(0, 1);
                    if (roll < 0.35f) Lean(ground, Wet(f, ground, Pick(SWP + "SM_Prop_Jetty_Support_01", SWP + "SM_Prop_Jetty_Support_02"), t, p, R(0, 360), Mathf.Min(0.8f + s * 0.18f, 2.4f), 0.3f), 10);
                    else if (roll < 0.75f) Wet(f, ground, Pick(Reeds), t, p + side * hand * R(0, 1.5f), R(0, 360), Mathf.Min(0.7f + s * 0.16f, 2.2f), 0.15f, false);
                    else Lean(ground, Wet(f, ground, Pick(Stones), t, p, laneYaw + R(-40, 40), R(0.7f, 1.1f), 0.25f), 18);
                }
            // Lanterns at the mouth: the warm key of each causeway.
            foreach (int hand in new[] { -1, 1 })
            {
                var p = dir * (Rad + 2.0f) + side * (hand * (Mouth + 1.7f));
                var lamp = P(f, ground, SWP + "SM_Prop_Swamp_Lantern_02", t, p, laneYaw + (hand < 0 ? 90 : -90) + R(-15, 15), R(2.0f, 2.3f));
                if (!lamp) continue;
                var tb = BoundsOf(lamp);
                var top = new Vector3(tb.center.x, tb.max.y - 0.35f, tb.center.z);
                Flame(f, PFX + "FX_Fire_Small_02", top, 0.3f, Fire);
                PointLight(f.lights, "Causeway lantern", top + Vector3.up * 0.3f - dir * 1.0f, Lamp, 11f, 9f);
            }
            // Fragments of the old road continue across each flooded end, with reeds in the gaps.
            var shallows = Group(t, "Flooded causeway");
            for (int k = 0; k < 9; k++)
            {
                float dist = 3.2f + k * 0.95f + R(-0.4f, 0.4f);
                float offset = Mathf.Lerp(0f, (dir.x - dir.z) * 2f, k / 8f) + R(-1.8f, 1.8f);
                var p = dir * (Rad + Lane + dist) + side * offset;
                var rock = f.Fit(Env + Pick("SM_Env_Rock_01", "SM_Env_Rock_02", "SM_Env_Rock_03"), shallows,
                    p, At(R(0.9f, 1.65f), R(0.8f, 1.6f), R(0.38f, 0.58f)), laneYaw + R(-45, 45), shadow: false);
                Seat(ground, rock, Mathf.Lerp(0.10f, 0.34f, k / 8f));
                if (k % 2 == 0)
                    Wet(f, ground, Pick(Reeds), shallows, p + side * (k % 4 == 0 ? 2f : -2f), R(0, 360), R(0.6f, 1.15f), 0.14f, false);
            }
        }
        // A canoe drawn up by the west causeway, another adrift by the east.
        Wet(f, ground, SWP + "SM_Prop_Canoe_01", f.props, At(-(Rad + 6f), Mouth + 3.4f), 70, 0.7f, 0.25f);
        Wet(f, ground, SWP + "SM_Prop_Canoe_01", f.props, At(Rad + 13f, -(Mouth + 4.5f)), 200, 0.7f, 0.3f);
    }

    // ------------------------------------------------------------------ north: the half-sunk chapel

    static void Chapel(R35FieldKit f, GroundSnap ground)
    {
        var g = Group(f.architecture, "Drowned chapel");
        float zc = Rad + Lane + 9f;
        var chapel = Wet(f, ground, Props + "SM_Prop_Crypt_01", g, At(0, zc), 180, 11.5f, 1.1f);
        if (chapel)
        {
            var b = BoundsOf(chapel);
            var foot = new Vector3(b.center.x, b.min.y, b.center.z);
            chapel.transform.RotateAround(foot, Vector3.forward, 4.5f);
            chapel.transform.RotateAround(foot, Vector3.right, -2.5f);
            chapel = Seat(ground, chapel, 1.1f);
        }
        if (chapel)
        {
            var b = BoundsOf(chapel);
            var door = new Vector3(b.center.x, 1.4f, b.min.z + 0.8f);
            PointLight(f.lights, "Chapel candles", door + Vector3.forward * 0.6f, Lamp, 12f, 14f);
            PointLight(f.lights, "Chapel glow", new Vector3(b.center.x, b.max.y * 0.55f, b.min.z - 2.5f), Hex("FF9E50"), 16f, 6f, false);
            var rackAt = door - Vector3.forward * 1.2f + Vector3.right * 1.8f;
            rackAt.y = 0;
            var rack = P(f, ground, Props + "SM_Prop_Candle_Rack_01", g, rackAt, 180, 1.2f);
            if (rack) { var rb = BoundsOf(rack); Flame(f, Fx + "FX_Candle_Flame_01", new Vector3(rb.center.x, rb.max.y - 0.05f, rb.center.z), 1f, Fire); }
        }
        // Ruined walls of the old nave either side, sunk and leaning; a broken arch over the water.
        foreach (var (x, z, kind, h, yaw) in new[] { (-10.5f, zc - 1f, "SM_Bld_Ruin_02", 7.5f, 170f), (11f, zc + 1.5f, "SM_Bld_Ruin_01", 8.5f, 195f), (-17f, zc + 4f, "SM_Bld_Ruin_04", 3.2f, 150f), (17.5f, zc - 3f, "SM_Bld_Ruin_05", 3.6f, 215f), (6.5f, zc + 9f, "SM_Bld_Ruin_03", 9f, 180f) })
            Lean(ground, Wet(f, ground, Bld + kind, g, At(x, z), yaw, h, R(0.5f, 1.1f)), 4);
        var win = Wet(f, ground, Bld + "SM_Bld_Wall_Window_Tall_01", g, At(-6f, zc + 6f), 175, 7f, 0.9f);
        if (win)
        {
            var wb = BoundsOf(win);
            PointLight(f.lights, "Window light", new Vector3(wb.center.x, wb.center.y, wb.max.z + 1.2f), Lamp, 8f, 7f, false);
        }
        // The chapel yard under water: headstones and a gate.
        Wet(f, ground, Bld + "SM_Bld_Gates_Cemetary_01", g, At(0.5f, zc - 8.5f), 180 + R(-4, 4), 4.4f, 0.6f);
        for (int k = 0; k < 9; k++)
            Lean(ground, Wet(f, ground, Pick(Stones), g, At(R(-16, 16), zc - R(3, 9)), 180 + R(-30, 30), R(0.9f, 1.4f), R(0.2f, 0.5f)), 18);
    }

    // ------------------------------------------------------------------ the four corners: set pieces

    static void Corners(R35FieldKit f, GroundSnap ground)
    {
        var g = Group(f.architecture, "Corners");
        Vector3 C(float deg, float dist, float lateral) => Polar(deg, Rad + dist) + Polar(deg + 90, lateral);
        // North-east: the drowned ribcage of something vast, its skull half under the water.
        {
            var t = Group(g, "Drowned ribcage");
            for (int k = 0; k < 5; k++)
            {
                float lat = -5f + k * 2.4f, h = 7.5f - Mathf.Abs(k - 1.5f) * 1.1f + R(-0.4f, 0.4f);
                foreach (int sd in new[] { -1, 1 })
                {
                    var p = C(45, 11f + sd * 2.2f, lat);
                    Lean(ground, Wet(f, ground, DRE + "SM_Env_Bone_Rib_0" + (1 + (k * 2 + (sd > 0 ? 1 : 0)) % 6), t, p, 45 + (sd > 0 ? 180 : 0) + R(-8, 8), h, R(0.6f, 1.0f)), 5);
                }
            }
            Wet(f, ground, DRE + "SM_Env_Skull_Huge_01", t, C(45, 11f, -9f), 45 - 90 + R(-10, 10), 4.2f, 1.4f);
            foreach (var (dd, lat) in new[] { (3.0f, -2f), (4.2f, 3f), (2.4f, 5.5f) })
                P(f, ground, Pick(BonePiles), t, C(45, dd, lat), R(0, 360), R(0.4f, 0.7f), false);
            PointLight(f.lights, "Corpse-light in the ribs", C(45, 11f, 0) + Vector3.up * 1.2f, Corpse, 13f, 5f, false);
        }
        // South-east: the fen-watch hut on its stilts, a jetty to it, a lamp in the door.
        {
            var t = Group(g, "Fen-watch hut");
            var hut = Wet(f, ground, SWE + "SM_Bld_Shack_Swamp_01", t, C(135, 10.5f, 0), 135 + 180, 6.2f, 0.6f);
            if (hut)
            {
                var hb = BoundsOf(hut);
                PointLight(f.lights, "Hut lamp", new Vector3(hb.center.x, hb.min.y + hb.size.y * 0.45f, hb.center.z) - Polar(135, 3.2f), Lamp, 12f, 7f);
                f.Fx(Fx + "FX_Smoke_Small_01", new Vector3(hb.center.x, hb.max.y + 0.3f, hb.center.z), 0.8f, Hex("4E5652"), 0.4f);
            }
            Wet(f, ground, SWP + "SM_Prop_Jetty_01", t, C(135, 5.2f, 0.5f), 135 + 90, 1.5f, 0.45f);
            Wet(f, ground, SWP + "SM_Prop_Jetty_Stairs_01", t, C(135, 3.0f, 0.4f), 135 + 90, 1.2f, 0.3f);
            Wet(f, ground, SWP + "SM_Prop_Canoe_01", t, C(135, 7f, 4.5f), R(0, 360), 0.7f, 0.25f);
            foreach (var (dd, lat) in new[] { (2.4f, -3.2f), (3.0f, -4.2f), (2.2f, 3.6f) })
                P(f, ground, SWP + Pick("SM_Prop_Barrel_01", "SM_Prop_Barrel_02", "SM_Prop_Crate_01", "SM_Prop_Crate_02"), t, C(135, dd, lat), R(0, 360), R(0.7f, 1.0f));
            P(f, ground, SWP + "SM_Prop_Wooden_Ladder_01", t, C(135, 4.2f, -2.2f), 135 + R(-30, 30), 2.4f);
        }
        // South-west: the bog dead. The fen folk burn what they pull out of the peat on a bone pyre.
        {
            var t = Group(g, "Bog pyre");
            var pyre = P(f, ground, SWP + "SM_Prop_Swamp_RitualPyre_01 (1)", t, C(225, 6.5f, 0.5f), 225 + 180, 5.2f);
            if (pyre)
            {
                var pb = BoundsOf(pyre);
                var fireAt = new Vector3(pb.center.x, pb.min.y + 0.4f, pb.center.z);
                Flame(f, FFx + "FX_Fire_01", fireAt, 0.7f, Fire);
                PointLight(f.lights, "Pyre fire", fireAt + Vector3.up * 1.4f - Polar(225, 1.5f), Fire, 15f, 18f);
                f.Fx(PFX + "FX_Smoke_White_01", fireAt + Vector3.up * 3.5f, 0.8f, Hex("4A524E"), 0.35f);
            }
            var tree = P(f, ground, SWP + "SM_Prop_Swamp_Lantern_01", t, C(225, 9.5f, -5f), R(0, 360), 4.4f);
            if (tree)
            {
                var tb = BoundsOf(tree);
                PointLight(f.lights, "Lantern tree", new Vector3(tb.center.x, tb.max.y * 0.7f, tb.center.z) - Polar(225, 1.2f), Lamp, 10f, 8f);
            }
            foreach (var (dd, lat, kind) in new[] { (2.4f, -2.6f, "SM_Prop_Body_Skeleton_01"), (3.2f, 3.4f, "SM_Prop_Body_Skeleton_03"), (4.5f, -4.4f, "SM_Prop_Skull_Pile_02"), (2.2f, 1.2f, "SM_Prop_Bone_Pile_02") })
                P(f, ground, Props + kind, t, C(225, dd, lat), R(0, 360), kind.Contains("Body") ? 0.5f : 0.55f, false);
            Wet(f, ground, SWP + "SM_Prop_Effigy_02", t, C(225, 9f, 5f), 225 + 180, 3.4f, 0.3f);
            P(f, ground, Props + "SM_Prop_Gibbet_01", t, C(225, 11.5f, 2.5f), 225 + 90, 5.0f);
        }
        // North-west: the drowned graveyard. Headstones lean out of the black water inside a sunken railing.
        {
            var t = Group(g, "Drowned graveyard");
            for (int k = 0; k < 16; k++)
            {
                var p = C(315, R(3.2f, 13f), R(-7f, 7f));
                var s = Edge(p.x, p.z) < 4 ? P(f, ground, Pick(Stones), t, p, 315 + 180 + R(-30, 30), R(0.8f, 1.2f)) : Wet(f, ground, Pick(Stones), t, p, 315 + 180 + R(-30, 30), R(0.9f, 1.5f), R(0.15f, 0.5f));
                Lean(ground, s, 20);
            }
            Wet(f, ground, Props + "SM_Prop_Crypt_02", t, C(315, 10f, -3.5f), 315 + 180 + 12, 2.6f, 0.7f);
            Wet(f, ground, Props + "SM_Prop_Tomb_01", t, C(315, 7.5f, 3.8f), 315 + 70, 1.6f, 0.35f);
            Wet(f, ground, Props + "SM_Prop_Tomb_02", t, C(315, 12.5f, 2.2f), 315 + 100, 1.5f, 0.45f);
            for (int k = 0; k < 5; k++)
                Lean(ground, Wet(f, ground, Bld + Pick("SM_Bld_Fence_Cemetary_01", "SM_Bld_Fence_Cemetary_02"), t, C(315, 14.5f + R(-0.6f, 0.6f), -8f + k * 3.6f), 315 + R(-6, 6), R(1.6f, 2.0f), R(0.3f, 0.7f)), 9);
            var rack = P(f, ground, Props + "SM_Prop_Candle_Rack_01", t, C(315, 3.6f, 1.5f), 315 + 180, 1.1f);
            if (rack)
            {
                var rb = BoundsOf(rack);
                Flame(f, Fx + "FX_Candle_Flame_01", new Vector3(rb.center.x, rb.max.y - 0.05f, rb.center.z), 1f, Fire);
                PointLight(f.lights, "Grave candles", new Vector3(rb.center.x, rb.max.y + 0.4f, rb.center.z) - Polar(315, 0.8f), Lamp, 9f, 8f);
            }
            PointLight(f.lights, "Corpse-light over the graves", C(315, 9f, 0) + Vector3.up * 1.0f, Corpse, 12f, 4.5f, false);
        }
    }

    // ------------------------------------------------------------------ the fen beyond: drowned trees, wreck, mist

    static void Fen(R35FieldKit f, GroundSnap ground)
    {
        var g = Group(f.architecture, "The fen");
        var spots = new List<Vector2>();
        var setPieces = new[] { 45f, 135f, 225f, 315f }.Select(a => { var p = Polar(a, Rad + 10f); return new Vector2(p.x, p.z); }).ToArray();
        string[] pads = { "SM_Env_LillyPads_01", "SM_Env_LillyPads_02", "SM_Env_LillyPads_03", "SM_Env_LillyPads_04", "SM_Env_Swamp_Scum_01", "SM_Env_Swamp_Scum_02", "SM_Env_Swamp_Scum_03", "SM_Env_Swamp_Scum_04" };
        int placed = 0, tries = 0;
        while (placed < 170 && tries++ < 20000)
        {
            float x = R(-130, 130), z = R(-130, 130), d = Edge(x, z);
            if (d < 9f || d > 100f) continue;
            if (z > Rad + 4 && z < Rad + 34 && Mathf.Abs(x) < 22) continue;                       // the chapel
            float deg = Bearing(x, z);
            if (ToMouth(deg) < 8f + 40f / Mathf.Max(d, 1)) continue;                             // keep the causeways' view open
            var p = new Vector2(x, z);
            if (setPieces.Any(s => Vector2.Distance(s, p) < 9f)) continue;
            if (spots.Any(q => Vector2.Distance(q, p) < (d < 30 ? 4.5f : 8f))) continue;
            float h = Mathf.Min(d * 1.05f, R(5f, 11f) + d * 0.06f);
            float roll = R(0, 1);
            GameObject go;
            if (roll < 0.46f) go = Wet(f, ground, Pick(DeadTrees), g, At(x, z), R(0, 360), h * R(0.9f, 1.3f), 0.5f);
            else if (roll < 0.56f) go = Wet(f, ground, Env + "SM_Env_Tree_Dead_04", g, At(x, z), R(0, 360), h * R(1.0f, 1.3f), 0.5f);
            else if (roll < 0.66f) go = Wet(f, ground, SWE + Pick("SM_Env_Swamp_Tree_Root_Preset_01", "SM_Env_Swamp_Tree_Root_Preset_02", "SM_Prop_Swamp_Trunk_01", "Swamp_Tree_Root_03", "Swamp_Tree_Roots_01"), g, At(x, z), R(0, 360), Mathf.Min(h, R(2.5f, 5f)), 0.3f);
            else if (roll < 0.80f) go = Wet(f, ground, Pick(Reeds), g, At(x, z), R(0, 360), R(1.4f, 2.6f), 0.15f, false);
            else if (roll < 0.86f) { go = Wet(f, ground, Pick(Stones), g, At(x, z), R(0, 360), R(0.9f, 1.5f), R(0.2f, 0.5f)); Lean(ground, go, 22); }
            else if (roll < 0.90f) go = Wet(f, ground, Pick(Logs), g, At(x, z), R(0, 360), R(0.6f, 1.4f), 0.35f);
            else go = Pad(ground, g, SWE + Pick(pads), At(x, z));
            if (!go) continue;
            spots.Add(p); placed++;
        }
        // Lily pads and scum close to the bank, where the camera sees the water.
        for (int k = 0; k < 70; k++)
        {
            float deg = R(0, 360), d = R(6.5f, 20f);
            if (ToMouth(deg) < 9f + 30f / d) continue;
            Pad(ground, g, SWE + Pick(pads), Polar(deg, Rad + d));
        }
        // Two gibbets far out in the water, their cages long gone.
        foreach (var (deg, dist) in new[] { (100f, 24f), (262f, 27f) })
            Wet(f, ground, Props + "SM_Prop_Gibbet_01", g, Polar(deg, Rad + dist), deg + 90, 5.2f, 0.6f);
        // The far fen: a drowned tree line in a ring past the fog's start.
        for (float a = 0; a < 360; a += R(4f, 7f))
            Wet(f, ground, Env + Pick("SM_Env_Tree_Dead_02", "SM_Env_Tree_Dead_03"), g,
                Polar(a, R(100f, 140f)), a + 180 + R(-25, 25), R(22f, 34f), 0.5f, false);
        // The emitter is tangential to the rim. Its spread and lifetime travel fit inside the water band.
        for (int k = 0; k < 16; k++)
        {
            float deg = k * 22.5f + R(-4, 4);
            var at = Polar(deg, Rad + R(14f, 23f), WaterY + 0.35f);
            if (!ground.TryHeight(at, out float y) || y > WaterY + 0.025f) continue;
            MarshMist(f, at, deg);
        }
        // Corpse-lights out in the fen: a faint will-o'-the-wisp here and there.
        foreach (var (deg, dist) in new[] { (75f, 30f), (170f, 36f), (288f, 33f), (20f, 44f), (205f, 48f) })
        {
            var at = Polar(deg, Rad + dist, 1.4f);
            // Light only: Synty's spirit fire reads as a wall of saturated green flame at any useful size (pass 1).
            PointLight(f.lights, "Wisp", at + Vector3.up * 0.4f, Corpse, 9f, 3f, false);
        }
        // Bubbles rising in the water by the bank.
        for (int k = 0; k < 6; k++)
            f.Fx(SWF + "FX_Swamp_Bubbles_01", Polar(k * 60 + 30 + R(-12, 12), Rad + R(8f, 12f), WaterY + 0.02f), 1f, Hex("8FA090"), 0.6f);
    }

    static void MarshMist(R35FieldKit f, Vector3 at, float yaw)
    {
        var mist = f.Fx(Fx + "FX_Fog_01", at, 1f, Hex("79AF9C"), 0.48f);
        if (!mist) return;
        mist.name = "Marsh mist";
        mist.transform.rotation = Quaternion.Euler(0, yaw, 0);
        foreach (var ps in mist.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startSpeed = 0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(15f, 23f);
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(3.2f, 6.4f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            main.startSizeZ = new ParticleSystem.MinMaxCurve(2.4f, 4.2f);
            main.maxParticles = 30;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.rotation = Vector3.zero;
            shape.scale = new Vector3(8f, 0.16f, 4f);

            var flow = ps.velocityOverLifetime;
            flow.enabled = true;
            flow.space = ParticleSystemSimulationSpace.Local;
            flow.x = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
            flow.y = new ParticleSystem.MinMaxCurve(0f, 0.008f);
            flow.z = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);

            var emission = ps.emission;
            emission.rateOverTime = 1.1f;
        }
    }

    // Lily pads and scum sit just above the water surface. Their footprints have to be entirely wet.
    static GameObject Pad(GroundSnap ground, Transform g, string path, Vector3 at)
    {
        var go = Put(path, g, at, R(0, 360), R(1.2f, 2.4f), false);
        if (!go) return null;
        if (ground.TrySeat(go, -0.012f, WaterY + 0.025f)) return go;
        Object.DestroyImmediate(go);
        return null;
    }

    // ------------------------------------------------------------------ low litter on the floor (no colliders)

    static void FloorLitter(R35FieldKit f)
    {
        var g = Group(f.props, "Litter");
        int placed = 0, tries = 0;
        while (placed < 70 && tries++ < 6000)
        {
            float x = R(-28, 28), z = R(-28, 28), d = Edge(x, z);
            if (d > -0.8f || Vector3.Distance(At(x, z), At(0, -18)) < 3f) continue;   // the whole floor now (polish pass)
            if (Pools.Any(q => PoolSd(System.Array.IndexOf(Pools, q), x, z) < 0.3f)) continue;
            if (ToMouth(Bearing(x, z)) < 12f) continue;
            if (Graves.Any(s => Vector3.Distance(s, At(x, z)) < 2.8f)) continue;
            f.Prop(Pick(Props + "SM_Prop_Skull_01", Props + "SM_Prop_Skull_03", SWP + "SM_Prop_Bone_Skull_01", SWP + "SM_Prop_Bone_01", SWP + "SM_Prop_Bone_Hip_01", SWP + "SM_Prop_Bone_Spine_01",
                FEnv + "SM_Env_Bones_02", Props + "SM_Prop_Bones_Rotten_01"),
                g, At(x, z), R(0, 360), R(0.1f, 0.3f), false);
            placed++;
        }
        // Low moss and short sedge at the floor's edge, so the bank grows into the floor.
        for (float deg = 3; deg < 360; deg += R(4, 9))
        {
            if (ToMouth(deg) < 11f) continue;
            var p = Polar(deg, Rad - R(0.3f, 1.6f));
            if (R(0, 1) < 0.5f) f.Prop(SWE + Pick("SM_Env_MossMound_01", "SM_Env_MossMound_02", "SM_Env_MossMound_03"), g, p, R(0, 360), R(0.12f, 0.3f), false);
            else f.Prop(Pick(Reeds), g, p, R(0, 360), R(0.3f, 0.5f), false);
        }
        // Tufts across the floor: low moss, short sedge and dead grass, never taller than the camera rule allows.
        int tufts = 0; tries = 0;
        while (tufts < 90 && tries++ < 6000)
        {
            float x = R(-28, 28), z = R(-28, 28), d = Edge(x, z);
            if (d > -0.6f || Vector3.Distance(At(x, z), At(0, -18)) < 2.5f || LaneF(x, z) > 0.5f) continue;
            if (Graves.Any(s => Vector3.Distance(s, At(x, z)) < 1.6f)) continue;
            bool poolEdge = false;
            for (int i = 0; i < Pools.Length; i++) { float sd = PoolSd(i, x, z); if (sd < 0.15f) { poolEdge = true; break; } }
            if (poolEdge) continue;
            if (R(0, 1) < 0.4f) f.Prop(SWE + Pick("SM_Env_MossMound_01", "SM_Env_MossMound_02", "SM_Env_MossMound_03"), g, At(x, z), R(0, 360), R(0.08f, 0.2f), false);
            else f.Prop(Pick(Reeds), g, At(x, z), R(0, 360), R(0.22f, 0.45f), false);
            tufts++;
        }
        // Reeds and sedge round the pools' edges (low; walkable).
        for (int i = 0; i < Pools.Length; i++)
            for (float a = R(0, 40); a < 360; a += R(28, 52))
            {
                float rad = PoolR(i, a * Mathf.Deg2Rad) + R(-0.1f, 0.35f);
                var at = At(Pools[i].x + Mathf.Cos(a * Mathf.Deg2Rad) * rad, Pools[i].y + Mathf.Sin(a * Mathf.Deg2Rad) * rad);
                f.Prop(Pick(Reeds), g, at, R(0, 360), R(0.3f, 0.5f), false);
            }
        // Grave candles: a few stubs burning on the clods of three drowned graves, warm points in the middle.
        foreach (int gi in new[] { 0, 3, 4 })
        {
            var s = Graves[gi];
            var at = s + Polar(R(0, 360), 2.0f);
            var cnd = f.Prop(Pick(Props + "SM_Prop_Candle_01", Props + "SM_Prop_Candle_03", Props + "SM_Prop_Candle_05"), g, at, R(0, 360), 0.3f, false);
            if (!cnd) continue;
            var cb = BoundsOf(cnd);
            Flame(f, Fx + "FX_Candle_Flame_01", new Vector3(cb.center.x, cb.max.y - 0.03f, cb.center.z), 0.8f, Fire);
            PointLight(f.lights, "Grave candle", new Vector3(cb.center.x, 0.8f, cb.center.z), Lamp, 5f, 1.6f, false);
        }
        // A few lily pads in the floor's pools.
        for (int i = 0; i < Pools.Length; i += 2)
            Put(SWE + "SM_Env_LillyPads_0" + (2 + i % 3), g, At(Pools[i].x + R(-0.6f, 0.6f), Pools[i].y + R(-0.6f, 0.6f), 0.02f), R(0, 360), R(0.8f, 1.2f), false);
        // Corpse-light in the drowned graves: faint, pale green-grey.
        foreach (var s in Graves)
            PointLight(f.lights, "Corpse-light in the grave", s + Vector3.up * 0.7f, Corpse, 6.5f, 2.8f, false);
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

    // ------------------------------------------------------------------ night: cold moon on black water, warm lamps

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
        RenderSettings.sun = Sun("Moon over the fen", "BCD0D8", 1.25f, new Vector3(36, 145, 0), true);
        Sun("Lamp rim", "FF9A52", 0.14f, new Vector3(16, 200, 0), false);
        Sun("Sky fill", "6E948C", 0.24f, new Vector3(55, 320, 0), false);
        RenderSettings.skybox = Sky(f.key + "_Sky");
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("3E5A5C");
        RenderSettings.ambientEquatorColor = Hex("364A42");
        RenderSettings.ambientGroundColor = Hex("2E271F");
        RenderSettings.reflectionIntensity = 0.35f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Hex("193D34");
        RenderSettings.fogStartDistance = 68f;
        RenderSettings.fogEndDistance = 178f;
        PostVolume(f.lights, f.key + "_Post", new Grade
        {
            exposure = 0.5f, saturation = 12, contrast = 24,
            shadows = new Vector4(0.97f, 1.0f, 1.03f, 0),
            midtones = new Vector4(1.0f, 1.0f, 0.99f, 0),
            highlights = new Vector4(1.03f, 1.0f, 0.96f, 0),
            bloom = 0.34f, bloomThreshold = 1.05f, bloomScatter = 0.55f, bloomTint = new Color(1f, 0.94f, 0.86f),
            vignette = 0.27f, vignetteColor = Hex("030605")
        });
    }

    // A clear night over the fen: green-black zenith, a dark teal horizon, a pale moon, stars. No violet.
    static Material Sky(string name)
    {
        const int W = 2048, H = 1024;
        var px = new Color[W * H];
        var moon = new Vector3(Mathf.Sin(145 * Mathf.Deg2Rad), 0.58f, Mathf.Cos(145 * Mathf.Deg2Rad)).normalized;
        for (int v = 0; v < H; v++)
        {
            float el = ((v + .5f) / H - .5f) * Mathf.PI, y = Mathf.Sin(el), rr = Mathf.Cos(el);
            for (int u = 0; u < W; u++)
            {
                float az = (.5f - (u + .5f) / W) * Mathf.PI * 2;
                var d = new Vector3(rr * Mathf.Cos(az), y, rr * Mathf.Sin(az));
                float t = Mathf.Clamp01(y);
                var c = Color.Lerp(Hex("2A4442"), Hex("13242A"), SS(0.0f, 0.16f, t));
                c = Color.Lerp(c, Hex("060C10"), SS(0.14f, 0.7f, t));
                float cloud = Mathf.PerlinNoise(d.x / (y + 0.12f) * 0.8f + 20, d.z / (y + 0.12f) * 2.2f + 50) * SS(0.02f, 0.1f, y) * (1 - SS(0.3f, 0.6f, y));
                c = Color.Lerp(c, Hex("1C2C2E"), SS(0.5f, 0.62f, cloud) * 0.7f);
                float ang = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d, moon), -1, 1)) * Mathf.Rad2Deg;
                c += Hex("9CB8C0") * (Mathf.Exp(-ang / 7f) * 0.32f + Mathf.Exp(-ang / 25f) * 0.1f);
                if (ang < 3.0f) c = Color.Lerp(c, Hex("EEF2EE"), 1 - SS(2.8f, 3.0f, ang));
                if (y < 0) c = Color.Lerp(Hex("2A4442"), Hex("16262A"), SS(0, -0.2f, y));
                c.a = 1;
                px[v * W + u] = c;
            }
        }
        var r = new System.Random(5207);
        for (int i = 0; i < 2400; i++)
        {
            int u = r.Next(W), v = H / 2 + 40 + r.Next(H / 2 - 40);
            float b = (float)Math.Pow(r.NextDouble(), 3) * 0.8f + 0.1f;
            px[v * W + u] += new Color(0.9f, 0.94f, 0.92f) * b;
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
    // distance from the rim). Ground, bank and water lie under the slope and are skipped.
    static List<string> CameraRule(R35FieldKit f)
    {
        var bad = new List<string>();
        int examined = 0;
        var skip = new HashSet<string> { "GroundVisual", "Fen ground", "Peat bank", "Black water", "Black water pool" };
        foreach (var r in f.root.GetComponentsInChildren<MeshRenderer>())
        {
            if (!r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
            var b = r.bounds;
            if (b.max.y <= 0 || skip.Contains(r.name)) continue;
            float near = Edge(Mathf.Clamp(0, b.min.x, b.max.x), Mathf.Clamp(0, b.min.z, b.max.z));
            examined++;
            if (near <= 0 && b.max.y > 0.55f || near > 0 && near < 15 && b.max.y > Mathf.Max(0.6f, near * 1.1f) + 0.3f)
                bad.Add($"Camera rule: {r.name} at {b.center:F1}, nearest edge {near:F2} m, top {b.max.y:F2} m");
        }
        f.notes.Add($"Camera rule: {examined} renderers, {bad.Count} violations.");
        foreach (var b in bad) f.notes.Add(b);
        return bad.Count > 25 ? new List<string> { $"Camera rule: {bad.Count} violations" } : new List<string>();
    }

    static void CloseShots(Action<string, Vector3, Vector3, float> look)
    {
        look("close_chapel", new Vector3(3f, 4.5f, 24f), new Vector3(0f, 3.5f, 46f), 50);
        look("close_ribs", Polar(45, 22f, 3.4f), Polar(45, 39f, 2.5f), 50);
        look("close_hut", Polar(135, 22f, 3.2f), Polar(135, 38f, 2.0f), 50);
        look("close_pyre", Polar(225, 22f, 3.0f), Polar(225, 35f, 1.5f), 50);
        look("close_graves", Polar(315, 22f, 3.0f), Polar(315, 38f, 0.8f), 50);
        look("close_floor", new Vector3(-16f, 2.6f, -14f), new Vector3(-7f, 0f, -5f), 55);
    }
}
