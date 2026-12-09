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

/// Redwater Ford as an arena (radius 29 m): the crossing of a wide winter river at a cold gold dawn. The river runs west to
/// east through the whole floor; the fight is on the ford itself: a broad bar of shingle and big flat stones crossing
/// north to south through thick river ice, the ice dark and clear where it is deep, white with frost and old snow where it
/// is thin, cracked in long pressure ridges, with black open leads at the east and west edges. North and south: the
/// shingle banks, frosted mud and dead reeds. The river runs on past the rim: open black water and ice floes east and
/// west, the broken stone bridge upstream (west), the ferry barge frozen in downstream (east). Corners: the mill and its
/// frozen wheel (NE), the toll house and its bar (NW), the drowned dead (SW), the ferry landing (SE). Rust, bronze and
/// warm brazier light; the water is cold and dark, never red. Four mouths (N, E, S, W): the road north and south, the ice
/// shelf east and west, 8 m wide and 10 m deep.
public static partial class ArenaFord
{
    const float Rad = 29f, Lane = 10f, WaterY = -0.34f;
    static readonly float Mouth = Rad * Mathf.Sin(8f * Mathf.Deg2Rad);   // 4.04 m: half the mouth
    static readonly Vector3[] Out = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
    static readonly string[] Compass = { "N", "E", "S", "W" };
    // Fire is yellow-orange (a red-orange on blue ice mixes to lilac); the cold light in the ice holes is ice-blue, never violet.
    static readonly Color Fire = Hex("FFAE4C"), Lamp = Hex("FFC676"), Rime = Hex("A6E0FF");
    // Holes broken up through the ice (river) and frost-split pits (banks): the grave spawns.
    static readonly Vector3[] Graves = { At(-14f, 11.5f), At(15.5f, 10f), At(-21f, -4.5f), At(21f, 4f), At(-11.5f, -19.5f), At(12f, -19f) };
    static Material bankMat, waterMat, iceMat, snowMat, leadMat;

    static float Edge(float x, float z) => Mathf.Sqrt(x * x + z * z) - Rad;
    static float N(float x, float z, float f, float ox, float oz) => Mathf.PerlinNoise(x * f + ox, z * f + oz);
    static Vector3 Polar(float deg, float r, float y = 0) => new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * r, y, Mathf.Cos(deg * Mathf.Deg2Rad) * r);
    static float Bearing(float x, float z) => Mathf.Repeat(Mathf.Atan2(x, z) * Mathf.Rad2Deg, 360f);
    static float ToMouth(float deg) { float m = Mathf.Repeat(deg + 45f, 90f) - 45f; return Mathf.Abs(m); }
    static float ToCorner(float deg) { float m = Mathf.Repeat(deg, 90f) - 45f; return Mathf.Abs(m); }
    static float Hash01(int a, int b, int s) { float v = Mathf.Sin(a * 127.1f + b * 311.7f + s * 74.7f) * 43758.5453f; return v - Mathf.Floor(v); }
    static float CellEdge(float x, float z, float cell, int seed, out float tone)
    {
        float gx = x / cell, gz = z / cell; int ix = Mathf.FloorToInt(gx), iz = Mathf.FloorToInt(gz);
        float f1 = 9, f2 = 9; tone = 0;
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
            {
                int cx = ix + dx, cz = iz + dz;
                float px = cx + 0.1f + 0.8f * Hash01(cx, cz, seed), pz = cz + 0.1f + 0.8f * Hash01(cz, cx, seed + 7);
                float d = (px - gx) * (px - gx) + (pz - gz) * (pz - gz);
                if (d < f1) { f2 = f1; f1 = d; tone = Hash01(cx * 3 + 1, cz * 5 + 2, seed + 13); } else if (d < f2) f2 = d;
            }
        return (Mathf.Sqrt(f2) - Mathf.Sqrt(f1)) * cell * 0.5f;
    }

    // The river: centre line and half width (it runs west to east; the floor sits in it, the banks north and south).
    static float RiverZ(float x) => 1.3f * Mathf.Sin(x * 0.045f + 0.5f) - 0.6f;
    static float RiverHalf(float x) => 13.5f + 1.6f * Mathf.PerlinNoise(x * 0.05f + 3f, 1.7f);
    static float RiverD(float x, float z) => Mathf.Abs(z - RiverZ(x)) - RiverHalf(x);   // < 0 in the river
    // The ford: the crossing's line north to south, and its half width.
    static float FordX(float z) => 1.1f * Mathf.Sin(z * 0.09f + 0.7f) + 0.4f;
    const float FordHalf = 5.2f;

    // Lanes: 1 in a passage (out to past the lane end).
    static float LaneF(float x, float z)
    {
        float lane = 0;
        foreach (var o in Out)
        {
            float along = x * o.x + z * o.z, across = Mathf.Abs(x * o.z - z * o.x);
            if (along < Rad - 4) continue;
            lane = Mathf.Max(lane, SS(Mouth + 2.6f, Mouth + 1.0f, across) * SS(Rad + Lane + 9, Rad + Lane + 5, along));
        }
        return lane;
    }
    // Ground height: the floor at 0; outside the rim the river bed drops under the water, the banks stay up and the lanes
    // (the road and the ice shelf) stay level.
    static float Low(float x, float z)
    {
        float d = Edge(x, z);
        if (d <= 0.3f) return 0;
        float river = SS(1.5f, -2.5f, RiverD(x, z));
        return -1.1f * SS(0.3f, 6f, d) * river * (1 - LaneF(x, z));
    }

    // The bank round the floor: on the banks a frozen earth bank with reeds, crest 0.7 to 1.5 m; on the river arcs, pack ice
    // shoved up against the ford, lower. Gone at the mouths; never above 0.85 x the distance from the rim + 0.2.
    static float BankTop(float deg, float river) => Mathf.Lerp(0.75f + 0.55f * Mathf.PerlinNoise(deg / 17f, 3.7f) + 0.3f * Mathf.PerlinNoise(deg / 5.5f, 9.1f),
        0.45f + 0.4f * Mathf.PerlinNoise(deg / 7f, 2.2f) + 0.25f * Mathf.PerlinNoise(deg / 2.4f, 6.6f), river);
    static float BankLip(float deg) => 0.2f + 1.2f * SS(0.3f, 0.8f, Mathf.PerlinNoise(deg / 13f, 5.5f));
    static float RiverAt(float x, float z) => SS(1f, -1.5f, RiverD(x, z));
    static float BankY(float x, float z)
    {
        float d = Edge(x, z), deg = Bearing(x, z), river = RiverAt(x, z);
        float dd = d - BankLip(deg), top = BankTop(deg, river);
        float back = Mathf.Lerp(top - 0.12f, top - Low(x, z) + 0.1f, river);
        float prof = dd <= 0 ? 0 : top * SS(0, 2.6f, dd) - back * SS(3.5f, 8.5f, dd);
        prof = Mathf.Min(prof, d * 0.85f + 0.2f);
        float m = SS(9.5f, 15f, ToMouth(deg));
        return Mathf.Lerp(Low(x, z) - 0.06f, prof - 0.04f, m);
    }
    static float BankAt(Vector3 p) { float d = Edge(p.x, p.z); return d <= 0 || d > 12 ? 0 : Mathf.Max(0, BankY(p.x, p.z)); }

    public static void Build()
    {
        drifts.Clear();
        var f = new R35FieldKit("RedwaterFord", "redwater", "Redwater Ford", "Arena", 52211, "A45");
        Directory.CreateDirectory(WorkDir);
        Materials(f);
        Ground(f);
        Water(f);
        Rim(f);
        Lanes(f);
        Bridge(f);
        Barge(f);
        Corners(f);
        Valley(f);
        FloorLitter(f);
        Markers(f);
        Dawn(f);
        var errors = CameraRule(f);
        if (f.bm.stairSpawns.Length != 4 || f.bm.stairFeet.Length != 4 || f.bm.archerSpots.Length != 6 || f.bm.graveSpawns.Length != 6 || !f.bm.edgeSpawns.SequenceEqual(f.bm.stairSpawns))
            errors.Add("Arena marker contract incomplete");
        if (f.bm.IsRoad) errors.Add("Redwater Ford still has a road route");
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
        f.Finish("ford", errors, WorkDir);
    }

    // ------------------------------------------------------------------ generated materials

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
        ti.wrapMode = TextureWrapMode.Repeat; ti.SaveAndReimport();
    }
    static void Matte(Material m)
    {
        m.SetFloat("_EnvironmentReflections", 0); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        m.SetFloat("_SpecularHighlights", 0); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        EditorUtility.SetDirty(m);
    }

    static void Materials(R35FieldKit f)
    {
        // Snow on drifts, floes and caps: white with a cold blue undertone and fine sparkle (tiles).
        var snow = f.Paint("Snow", 512, 512, (u, v) =>
        {
            float x = u * 512, z = v * 512;
            float a = Tile(x, z, 0.031f, 3), b = Tile(x, z, 0.11f, 9), g = Tile(x, z, 0.47f, 21);
            var c = Color.Lerp(Hex("C9D8E6"), Hex("F2F6FA"), a * 0.55f + b * 0.3f + g * 0.15f);
            if (g > 0.82f) c = Color.Lerp(c, Color.white, 0.6f);
            return c;
        });
        Repeat(snow);
        snowMat = Lit(f.key + "_Snow", Color.white, 0.28f, tex: snow);
        Matte(snowMat);
        // Pack ice for the floes: white crust over blue-green ice, cracked (tiles).
        var pack = f.Paint("PackIce", 512, 512, (u, v) =>
        {
            float x = u * 512, z = v * 512;
            float a = Tile(x, z, 0.04f, 13), b = Tile(x, z, 0.16f, 5), g = Tile(x, z, 0.6f, 31);
            var c = Color.Lerp(Hex("7FB4C8"), Hex("B6D8E4"), a * 0.6f + g * 0.4f);
            c = Color.Lerp(c, Hex("EAF2F6"), SS(0.45f, 0.65f, b * 0.7f + g * 0.3f) * 0.8f);
            return c;
        });
        Repeat(pack);
        iceMat = Lit(f.key + "_PackIce", Color.white, 0.55f, tex: pack);
        iceMat.SetFloat("_EnvironmentReflections", 0); iceMat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        EditorUtility.SetDirty(iceMat);

        // Black river water: near-black, cold teal in its depth, glossy, a slow ripple normal so the braziers break up on it.
        float Hgt(float x, float z) => Tile(x * 2.5f, z, 0.035f, 3) * 0.55f + Tile(x * 2f, z, 0.11f, 11) * 0.3f + Tile(x, z, 0.33f, 29) * 0.15f;
        var nrm = f.Paint("WaterNormal", 512, 512, (u, v) =>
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
        var body = f.Paint("WaterBody", 512, 512, (u, v) =>
        {
            float x = u * 512, z = v * 512;
            float a = Tile(x, z, 0.02f, 5), slush = SS(0.62f, 0.78f, Tile(x * 3f, z, 0.05f, 50) * 0.7f + Tile(x, z, 0.4f, 9) * 0.3f);
            var c = Color.Lerp(Hex("0E2128"), Hex("1E3E48"), a);
            return Color.Lerp(c, Hex("5E7C88"), slush * 0.35f);   // grey-blue slush drifting
        });
        Repeat(body);
        waterMat = Lit(f.key + "_RiverWater", Color.white, 0.92f, tex: body);
        waterMat.SetTexture("_BumpMap", nrm); waterMat.SetFloat("_BumpScale", 0.4f); waterMat.EnableKeyword("_NORMALMAP");
        waterMat.SetFloat("_EnvironmentReflections", 1); waterMat.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        waterMat.SetFloat("_SpecularHighlights", 1); waterMat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
        EditorUtility.SetDirty(waterMat);
        // The open leads on the floor: the same black water as a wet film (no sky reflection: specular only).
        leadMat = Lit(f.key + "_LeadWater", Color.white, 0.9f, tex: body);
        leadMat.SetTexture("_BumpMap", nrm); leadMat.SetFloat("_BumpScale", 0.35f); leadMat.EnableKeyword("_NORMALMAP");
        leadMat.SetFloat("_EnvironmentReflections", 0); leadMat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        leadMat.SetFloat("_SpecularHighlights", 1); leadMat.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
        EditorUtility.SetDirty(leadMat);
    }

    // ------------------------------------------------------------------ ground: the ford, the ice, the banks

    static (Color albedo, Color glow) Surface(float x, float z)
    {
        float d = Edge(x, z);
        float grit = N(x, z, 3.3f, 42, 12), fine = N(x, z, 1.1f, 17, 64), mid = N(x, z, 0.19f, 31, 77), big = N(x, z, 0.03f, 91, 3);
        float rd = RiverD(x, z) + (mid - 0.5f) * 2.2f + (fine - 0.5f) * 0.5f;
        float fx = Mathf.Abs(x - FordX(z)) + (mid - 0.5f) * 2.6f;
        // --- the banks: shingle at the water, then frozen mud, hoarfrost, old snow and dead reeds
        float shingleBand = SS(4.5f, 1.0f, rd);
        float pebE = CellEdge(x + (fine - 0.5f) * 0.12f, z + (grit - 0.5f) * 0.12f, 0.24f, 17, out float pebTone);
        var peb = Color.Lerp(Hex("5E5650"), Hex("9A8E80"), pebTone);
        peb = Color.Lerp(peb, Hex("6E7A80"), SS(0.7f, 0.95f, Mathf.Repeat(pebTone * 3.7f, 1f)) * 0.6f);   // blue-grey slate pebbles
        peb = Color.Lerp(peb, Hex("8E5A32"), SS(0.62f, 0.8f, N(x, z, 0.35f, 7, 41)) * SS(0.4f, 0.8f, pebTone) * 0.55f);                     // rust-stained
        var grav = Color.Lerp(Hex("4A433E"), Hex("7A7068"), N(x, z, 7.5f, 3, 8) * 0.6f + grit * 0.4f);                                     // fine gravel between
        float pebOn = SS(0.35f, 0.55f, Mathf.Repeat(pebTone * 7.31f, 1f) * 0.7f + mid * 0.5f);
        peb = Color.Lerp(peb * 0.82f, peb, SS(0.0f, 0.04f, pebE));                                                                          // soft shade at the edge
        peb = Color.Lerp(grav, peb, pebOn * SS(0.0f, 0.02f, pebE));
        peb = Color.Lerp(peb, Hex("DDE8EE"), SS(0.55f, 0.8f, N(x, z, 0.9f, 3, 3) * 0.6f + grit * 0.4f) * 0.45f);                           // frost on the stones
        var mud = Color.Lerp(Hex("3A3028"), Hex("5A4A3A"), mid * 0.6f + fine * 0.4f);
        float frost = SS(0.4f, 0.7f, N(x, z, 0.18f, 22, 9) * 0.65f + grit * 0.35f);
        mud = Color.Lerp(mud, Color.Lerp(Hex("B6C8D4"), Hex("E6EEF2"), grit), frost * 0.7f);                                               // hoarfrost
        float snowP = SS(0.55f, 0.66f, N(x, z, 0.09f, 61, 5) * 0.75f + fine * 0.25f);
        mud = Color.Lerp(mud, Color.Lerp(Hex("C8D8E4"), Hex("F0F5F8"), fine), snowP * 0.9f);                                                // old snow lying
        float reeds = SS(0.6f, 0.82f, N(x * 4f, z * 0.8f, 0.9f, 9, 3) * 0.6f + grit * 0.4f) * SS(0.45f, 0.7f, N(x, z, 0.14f, 55, 21)) * (1 - snowP);
        mud = Color.Lerp(mud, Color.Lerp(Hex("6A5634"), Hex("A08A5A"), fine), reeds * 0.75f);                                               // flattened dead reeds
        var bank = Color.Lerp(mud, peb, shingleBand);
        // the road up the bank: the ford's shingle carried on, cart ruts
        float road = SS(FordHalf + 1.2f, FordHalf - 0.8f, fx) * SS(-1f, 1f, rd);
        if (road > 0)
        {
            var trod = Color.Lerp(peb, Hex("6C625A"), 0.35f);
            foreach (float off in new[] { -1.0f, 1.0f })
            {
                float rut = Mathf.Abs(x - FordX(z) - off + (grit - 0.5f) * 0.1f);
                trod = Color.Lerp(trod, Hex("3E3630"), SS(0.26f, 0.08f, rut) * 0.6f * SS(0.35f, 0.55f, N(0, z, 0.12f, 4, 17)));
            }
            trod = Color.Lerp(trod, Hex("D2DEE6"), SS(0.62f, 0.8f, N(x, z, 0.4f, 31, 2)) * 0.5f);
            bank = Color.Lerp(bank, trod, road * 0.85f);
        }
        // --- the river ice
        var deep = Color.Lerp(Hex("15384A"), Hex("2E6A80"), SS(0.25f, 0.8f, N(x, z, 0.32f, 8, 21)) * 0.7f + fine * 0.3f);
        // thickness: darker, clearer ice mid-stream; milky white ice toward the banks
        float milky = SS(-7f, -1f, rd) * 0.7f + SS(0.55f, 0.8f, N(x * 0.6f, z * 1.8f, 0.16f, 3, 70)) * 0.45f;
        deep = Color.Lerp(deep, Hex("8DB8C8"), Mathf.Clamp01(milky) * 0.75f);
        float streak = SS(0.5f, 0.78f, N(x * 0.18f, z * 1.9f, 0.6f, 13, 5) * 0.7f + fine * 0.3f);                                      // wind-blown frost along the flow
        deep = Color.Lerp(deep, Hex("DCE8EE"), streak * 0.55f);
        float snowIce = SS(0.6f, 0.72f, N(x, z, 0.075f, 18, 44) * 0.8f + fine * 0.2f);
        deep = Color.Lerp(deep, Color.Lerp(Hex("D4E2EA"), Hex("F4F7FA"), grit), snowIce * 0.85f);                                          // old snow on the ice
        float warp = N(x, z, 0.45f, 71, 13) - 0.5f;
        float main = CellEdge(x + 1.6f * warp + 0.4f * mid, z - 1.2f * warp + 0.3f * fine, 3.6f, 11, out _), small = CellEdge(x + 0.6f * warp + 0.3f * mid, z + 0.4f * warp, 1.2f, 23, out _);
        float showMain = SS(0.4f, 0.56f, N(x, z, 0.2f, 7, 70)), showSmall = SS(0.5f, 0.68f, N(x, z, 0.3f, 2, 2));
        float crack = Mathf.Max(SS(0.02f, 0.004f, main) * showMain, SS(0.011f, 0.002f, small) * showSmall * 0.7f);
        deep = Color.Lerp(deep, Hex("E2EEF4"), SS(0.32f, 0.03f, main) * showMain * (1 - crack) * 0.35f);                                    // white bruise along a fracture
        deep = Color.Lerp(deep, Hex("10283A"), crack * 0.6f);
        // long pressure ridges across the flow (north-south), broken: white rubble lines
        float ridgeLine = Mathf.Abs(Mathf.Sin((x + (mid - 0.5f) * 9f) * 0.21f));
        float ridge = SS(0.06f, 0.0f, ridgeLine) * SS(0.55f, 0.7f, N(x, z, 0.12f, 40, 8)) * SS(0.3f, 0.6f, grit + 0.2f);
        deep = Color.Lerp(deep, Hex("EEF4F8"), ridge * 0.8f);
        if (grit > 0.86f && fine > 0.5f) deep = Color.Lerp(deep, Hex("B4D6E4"), 0.45f);                                                   // trapped bubbles
        // leaves and reed stalks frozen in the ice: warm specks
        float caught = SS(0.86f, 0.92f, N(x, z, 4.8f, 8, 88)) * SS(0.55f, 0.75f, N(x, z, 0.14f, 63, 7));
        deep = Color.Lerp(deep, Color.Lerp(Hex("7A5A2E"), Hex("A88A4A"), fine), caught * 0.7f);
        // --- the ford across the ice: shingle bars and big flat stones, rust from old iron, ice in between
        float ford = SS(FordHalf + 1.5f, FordHalf - 1.5f, fx);
        float stoneE = CellEdge(x + (fine - 0.5f) * 0.3f, z, 1.15f, 41, out float stoneTone);
        float stoneOn = SS(0.03f, 0.12f, stoneE) * SS(0.55f, 0.7f, Mathf.Repeat(stoneTone * 5.13f, 1f) + ford * 0.25f);
        var flat = Color.Lerp(Hex("6A6460"), Hex("8E867C"), stoneTone);
        flat = Color.Lerp(flat, Hex("5C6A72"), SS(0.75f, 0.95f, stoneTone) * 0.6f);
        flat *= Mathf.Lerp(0.86f, 1f, SS(0.03f, 0.3f, stoneE));
        flat = Color.Lerp(flat, Hex("E6EEF2"), SS(0.6f, 0.85f, N(x, z, 1.2f, 6, 6)) * 0.4f);                                               // frost caps
        flat = Color.Lerp(flat, Hex("9A6034"), SS(0.66f, 0.82f, N(x, z, 0.5f, 77, 3)) * 0.5f);                                             // rust weeping from old iron
        var bar = Color.Lerp(peb, deep, SS(0.5f, 0.66f, N(x, z, 0.55f, 4, 9) * 0.7f + fine * 0.3f) * 0.6f);                                                  // shingle with ice between
        bar = Color.Lerp(bar, flat, stoneOn);
        var ice = Color.Lerp(deep, bar, ford);
        // black open leads at the east and west edges of the floor (wet films, walkable)
        float leadN = N(x, z, 0.16f, 12, 90) * 0.7f + fine * 0.3f;
        float lead = SS(0.58f, 0.62f, leadN) * SS(17f, 22f, Mathf.Abs(x)) * SS(-3f, -0.5f, -d - 0.6f) * (1 - ford);
        var g = Color.black;
        // the river against the bank: ice on the water side, a white crust of shore-ice at the edge
        float inRiver = SS(0.6f, -0.6f, rd);
        var c = Color.Lerp(bank, ice, inRiver);
        c = Color.Lerp(c, Hex("E8F0F4"), SS(0.9f, 0.1f, Mathf.Abs(rd)) * 0.55f * (1 - ford));
        c = Color.Lerp(c, Hex("0B1A1F"), lead);
        c = Color.Lerp(c, Hex("E6EEF2"), SS(0.5f, 0.1f, Mathf.Abs(leadN - 0.6f) * 6f) * SS(17f, 22f, Mathf.Abs(x)) * SS(-3f, -0.5f, -d - 0.6f) * (1 - ford) * 0.6f);
        // Holes broken up through the ice and pits torn in the frozen bank: black water or earth, shards, cold light.
        for (int i = 0; i < Graves.Length; i++)
        {
            var s = Graves[i];
            float wob = (N(x, z, 0.6f, s.x, s.z) - 0.5f) * 0.9f;
            float dg = Vector2.Distance(new Vector2(x, z), new Vector2(s.x, s.z)) + wob;
            if (dg > 3f) continue;
            bool wet = RiverD(s.x, s.z) < 0;
            var pit = wet ? Color.Lerp(Hex("06101A"), Hex("102430"), fine) : Color.Lerp(Hex("1E1814"), Hex("362C24"), fine);
            var shards = wet ? Color.Lerp(Hex("BCDCEA"), Hex("F2F7FA"), grit) : Color.Lerp(Hex("4E4236"), Hex("7A6A58"), grit);
            shards = Color.Lerp(shards, Hex("D6E4EC"), wet ? 0 : SS(0.62f, 0.8f, N(x, z, 2.7f, 5, 5)) * 0.65f);
            float ring = SS(2.8f, 1.7f, dg) * SS(0.35f, 0.6f, N(x, z, 1.6f, 8, 1) * 0.6f + grit * 0.4f);
            float cr = SS(0.025f, 0.005f, CellEdge(x, z, 0.5f, 7 + i, out _)) * SS(2.9f, 1.4f, dg);
            c = Color.Lerp(c, shards, ring * 0.85f);
            c = Color.Lerp(c, Hex("0C2230"), cr * 0.7f);
            c = Color.Lerp(c, pit, SS(1.35f, 0.9f, dg));
            float glow = SS(1.0f, 0.2f, dg) * SS(0.45f, 0.75f, N(x, z, 2.1f, 3, 9) * 0.6f + grit * 0.4f) * 0.55f;
            if (glow > g.maxColorComponent) g = Rime * glow;
        }
        // broad value variation so the floor never reads flat from the game camera
        c *= 0.9f + 0.2f * big;
        // Outside the rim: the banks go on under snow; the lanes keep their look.
        if (d > -0.5f)
        {
            var field = Color.Lerp(Hex("C4D6E2"), Hex("EEF4F8"), N(x, z, 0.07f, 3, 3) * 0.6f + fine * 0.4f);
            field = Color.Lerp(field, mud, SS(0.66f, 0.8f, N(x, z, 0.2f, 44, 4)) * 0.3f);
            field = Color.Lerp(field, ice, inRiver);
            float keep = LaneF(x, z) * 0.95f;
            var outside = Color.Lerp(field, c, keep);
            c = Color.Lerp(c, outside, SS(-0.5f, 3f, d + (grit - 0.5f) * 1.2f));
            g *= 1 - SS(0, 1.5f, d);
        }
        return (c, g);
    }

    // The far ground: snowfields on the banks, the river bed under the water (cheaper than the floor's sampler).
    static Color Grounds(float x, float z)
    {
        float d = Edge(x, z);
        if (d < 18f) return Surface(x, z).albedo;
        float fine = N(x, z, 1.1f, 17, 64);
        var snow = Color.Lerp(Hex("B8CCDA"), Hex("ECF2F6"), N(x, z, 0.05f, 3, 3) * 0.6f + fine * 0.4f);
        snow = Color.Lerp(snow, Hex("6A5C4C"), SS(0.7f, 0.82f, N(x, z, 0.11f, 44, 4) * 0.7f + fine * 0.3f) * 0.3f);   // earth showing
        snow = Color.Lerp(snow, Hex("A8BED0"), SS(0.5f, 0.8f, N(x * 0.4f, z, 0.05f, 9, 19)) * 0.3f);                // wind-scoured streaks
        var bed = Color.Lerp(Hex("1A2A30"), Hex("2E3E44"), fine);
        var c = Color.Lerp(snow, bed, SS(1f, -2f, RiverD(x, z)));
        var near = Surface(Mathf.Clamp(x, -60, 60), Mathf.Clamp(z, -60, 60)).albedo;
        return Color.Lerp(near, c, SS(18f, 24f, d));
    }

    static void Ground(R35FieldKit f)
    {
        const float S = 80f;
        var court = f.Grid("Floor", 120, 120, (u, v) => { float x = (u - 0.5f) * S, z = (v - 0.5f) * S; return At(x, z, Low(x, z)); });
        var floor = f.PaintFloor(court, new Vector2(S, S), "FordIce", "FordColdLight", 4096, 4096, (u, v) => Surface((u - 0.5f) * S, (v - 0.5f) * S), "Floor");
        const float A = 300f;
        var apron = f.Grid("Valley", 150, 150, (u, v) => { float x = (u - 0.5f) * A, z = (v - 0.5f) * A; return At(x, z, Low(x, z) - 0.03f); });
        var land = f.PaintFloor(apron, new Vector2(A, A), "ValleyAlbedo", null, 2048, 2048, (u, v) => (Grounds((u - 0.5f) * A, (v - 0.5f) * A), Color.black), "Valley");
        // A faint sheen on the ice in the low sun (specular only: sky reflections stay off, they turn the floor lilac).
        floor.SetFloat("_Smoothness", 0.34f);
        floor.SetFloat("_SpecularHighlights", 1); floor.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
        foreach (var m in new[] { floor, land })
        {
            m.SetFloat("_DetailAlbedoMapScale", 0.5f);
            m.SetFloat("_DetailNormalMapScale", 0.4f);
            EditorUtility.SetDirty(m);
        }
        var visuals = f.ground.Cast<Transform>().Where(t => t.name == "GroundVisual").ToArray();
        visuals[1].name = "Valley ground";
        f.GroundBox(Vector3.zero, At(100, 100, 2));
        f.notes.Add("Ground: 80 m floor at 4096 px, 300 m valley at 2048 px, ground box 100 m.");
    }

    // ------------------------------------------------------------------ the river beyond the rim: black water and floes

    static void Water(R35FieldKit f)
    {
        var g = Group(f.ground, "River");
        // The river: one strip west to east under everything; the floor and the banks stand above it. Faces up: its
        // corners run west to east along u and south to north along v (Grid's winding).
        var mesh = f.Grid("RiverWater", 200, 6, (u, v) =>
        {
            float x = (u - 0.5f) * 640f;
            float hw = RiverHalf(x) + 9f;
            return At(x, RiverZ(x) + (v - 0.5f) * 2f * hw, WaterY);
        });
        mesh.uv = mesh.vertices.Select(p => new Vector2(p.x, p.z) / 9f).ToArray();
        mesh.RecalculateNormals(); mesh.RecalculateTangents();
        EditorUtility.SetDirty(mesh);
        var water = f.MeshObject("Black river", g, mesh, waterMat);
        water.isStatic = true;
        // Floes on the open river east and west: broken plates of snow-topped ice, packed toward the banks and the rim.
        int placed = 0, tries = 0;
        var spots = new List<Vector3>();
        while (placed < 150 && tries++ < 6000)
        {
            float x = R(-200f, 200f), z = RiverZ(x) + R(-1f, 1f) * (RiverHalf(x) + 6f);
            float d = Edge(x, z);
            if (d < 3f || RiverD(x, z) > -0.5f || LaneF(x, z) > 0.1f) continue;
            float size = Mathf.Lerp(R(2.5f, 6.5f), R(1.2f, 3f), SS(20f, 120f, d)) * (Mathf.Abs(x) < 60 ? 1f : 1.3f);
            var p = At(x, z, WaterY + 0.02f);
            if (spots.Any(q => (q - p).sqrMagnitude < size * size * 0.8f)) continue;
            Floe(f, g, p, R(0, 360), size * R(1.0f, 1.6f), size, R(0.12f, 0.28f), R(-4f, 4f));
            spots.Add(p); placed++;
        }
        f.notes.Add($"River: {placed} floes.");
    }

    static readonly Dictionary<int, Mesh> drifts = new Dictionary<int, Mesh>();
    // A ragged mound, unit size (about -0.5 to 0.5 in x and z, top at 1): snow drifts, floes, ice slabs.
    static Mesh DriftMesh(R35FieldKit f, int variant, bool flat)
    {
        int key = variant + (flat ? 100 : 0);
        if (drifts.TryGetValue(key, out var m) && m) return m;
        float o = variant * 13.7f;
        m = f.Grid((flat ? "Floe_" : "Drift_") + variant, 36, 9, (u, v) =>
        {
            float a = u * Mathf.PI * 2, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            float rim = 0.5f * (0.7f + 0.3f * Mathf.PerlinNoise(sa * (flat ? 2.6f : 1.4f) + o, ca * (flat ? 2.6f : 1.4f) + o));
            if (flat) rim *= 0.85f + 0.15f * Mathf.Abs(Mathf.Sin(a * 3 + o));   // angular breaks
            float x = sa * v * rim, z = ca * v * rim;
            float h = flat ? (v < 0.86f ? 1f - 0.12f * Mathf.PerlinNoise(x * 6 + o, z * 6 + o) : Mathf.Lerp(1f, -0.2f, (v - 0.86f) / 0.14f))
                           : Mathf.Pow(1 - v * v, 1.7f) * (0.78f + 0.32f * Mathf.PerlinNoise(x * 4f + o, z * 4f + o)) * (1 + 0.35f * x);
            return new Vector3(x, h - (flat ? 0 : 0.06f * v), z);
        });
        drifts[key] = m;
        return m;
    }

    static GameObject Drift(R35FieldKit f, Transform group, Vector3 at, float yaw, float length, float width, float height)
    {
        if (Mathf.Abs(at.y) < 0.001f) at.y = Mathf.Max(BankAt(at), Low(at.x, at.z)) - 0.05f;
        var go = f.MeshObject("Snow drift", group, DriftMesh(f, rng.Next(6), false), snowMat);
        go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
        go.transform.localScale = new Vector3(length, height, width);
        go.isStatic = true;
        if (height > 0.6f) go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
        return go;
    }

    static GameObject Floe(R35FieldKit f, Transform group, Vector3 at, float yaw, float length, float width, float height, float tilt)
    {
        var go = f.MeshObject("Ice floe", group, DriftMesh(f, rng.Next(6), true), iceMat);
        go.transform.SetPositionAndRotation(at, Quaternion.Euler(tilt, yaw, R(-3f, 3f)));
        go.transform.localScale = new Vector3(length, height, width);
        go.isStatic = true;
        return go;
    }

    // ------------------------------------------------------------------ the rim: blockers, the bank, its dressing

    static void Bank(R35FieldKit f)
    {
        // A non-repeating texture round the whole ring: frozen earth and reeds on the banks, pack ice on the river arcs.
        var tex = f.Paint("BankRing", 2048, 256, (u, v) =>
        {
            float deg = u * 360f, dd = 0.2f + v * 11.8f;
            var p = Polar(deg, Rad + dd);
            float x = p.x, z = p.z;
            float a = N(x, z, 0.3f, 3, 3), b = N(x, z, 1.2f, 9, 9), g = N(x, z, 4f, 21, 21);
            var earth = Color.Lerp(Hex("3A2E24"), Hex("5E4C3A"), a * 0.6f + b * 0.25f + g * 0.15f);
            earth = Color.Lerp(earth, Color.Lerp(Hex("6E5A38"), Hex("A48E5E"), g), SS(0.5f, 0.7f, N(x * 3, z, 0.8f, 40, 4) * 0.6f + g * 0.4f) * 0.7f);   // dead reeds and grass
            float lie = 0.5f - 0.35f * SS(2f, 10f, dd);
            earth = Color.Lerp(earth, Color.Lerp(Hex("C8D8E4"), Hex("F2F6F8"), g), SS(lie - 0.08f, lie + 0.08f, N(x, z, 0.18f, 7, 61) * 0.7f + b * 0.3f) * 0.9f);   // snow, deeper outward
            earth = Color.Lerp(earth, Hex("D8E4EC"), SS(0.6f, 0.85f, g) * 0.3f);                                                                         // frost
            var ice = Color.Lerp(Hex("6FA6BC"), Hex("B4D6E2"), a * 0.6f + g * 0.4f);
            ice = Color.Lerp(ice, Hex("EEF4F8"), SS(0.4f, 0.6f, b * 0.7f + g * 0.3f) * 0.8f);
            ice = Color.Lerp(ice, Hex("1E4A5C"), SS(0.03f, 0.0f, CellEdge(x, z, 1.4f, 5, out _)) * 0.6f);
            return Color.Lerp(earth, ice, RiverAt(x, z));
        });
        var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex));
        ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp; ti.SaveAndReimport();
        bankMat = Lit(f.key + "_Bank", Color.white, 0.2f, tex: tex);
        Matte(bankMat);
        var mesh = f.Grid("BankMesh", 360, 18, (u, v) =>
        {
            float deg = u * 360f, d = 0.2f + v * 11.8f;
            float r = Rad + d + (Mathf.PerlinNoise(u * 40f, 1.3f) - 0.5f) * 0.4f * SS(0.5f, 2f, d);
            var p = Polar(deg, r);
            p.y = BankY(p.x, p.z);
            return p;
        });
        var go = f.MeshObject("Ford bank", f.props, mesh, bankMat);
        go.isStatic = true;
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
    }

    static string Reed() => Pick(SWE + "SM_Env_Reeds_01", SWE + "SM_Env_Reeds_02", SWE + "SM_Env_SwampGrass_Tall_01", SWE + "SM_Env_SwampGrass_Medium_01", SWE + "SM_Env_Toetoe_01", SWE + "SM_Env_Toetoe_02");
    static string Rock() => Pick(Env + "SM_Env_Rock_01", Env + "SM_Env_Rock_02", Env + "SM_Env_Rock_03");
    static readonly string[] Corpses = { Props + "SM_Prop_Body_Skeleton_01", Props + "SM_Prop_Body_Skeleton_02", Props + "SM_Prop_Body_Skeleton_03" };
    static readonly string[] Planks = { FEnv + "SM_Env_Rubble_Plank_01", FEnv + "SM_Env_Rubble_Plank_02", FEnv + "SM_Env_Rubble_Plank_03" };

    static void Rim(R35FieldKit f)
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
        Bank(f);
        // On the bank: on the land arcs reeds, rocks, snow drifts, stakes, the frozen dead, wrack; on the river arcs pack ice
        // shoved up in slabs, floes, the drowned dead caught in it, broken boats' planks.
        for (float deg = 0; deg < 360; deg += R(1.4f, 2.4f))
        {
            if (ToMouth(deg) < 12.5f) continue;
            var probe = Polar(deg, Rad + 2f);
            bool river = RiverAt(probe.x, probe.z) > 0.5f;
            float roll = R(0, 1);
            bool setPiece = ToCorner(deg) < 9f;
            if (setPiece && roll > 0.55f) continue;
            if (river)
            {
                if (roll < 0.4f)
                {
                    var p = Polar(deg + R(-0.6f, 0.6f), Rad + R(1.0f, 4.0f));
                    p.y = BankAt(p) - R(0.1f, 0.3f);
                    float s = R(1.4f, 3.2f);
                    Floe(f, rim, p, R(0, 360), s * R(1f, 1.5f), s, R(0.18f, 0.35f), R(-22f, 22f));
                }
                else if (roll < 0.47f) Sunk(f, rim, Pick(Corpses), Polar(deg, Rad + R(1.2f, 3.5f)), R(0.35f, 0.45f), 0.22f);
                else if (roll < 0.6f) P(f, Pick(Planks), rim, Polar(deg, Rad + R(1f, 3f)), R(0, 360), R(0.12f, 0.2f), false);
                else if (roll < 0.7f) Stake(f, rim, Polar(deg, Rad + R(2.2f, 4.5f)), R(1.4f, 2.4f));
                else if (roll < 0.82f) P(f, Reed(), rim, Polar(deg, Rad + R(2.5f, 5f)), R(0, 360), R(0.9f, 1.6f), false);
                else if (roll < 0.9f) P(f, Pick(Env + "SM_Env_Rock_02", Env + "SM_Env_Rock_03"), rim, Polar(deg, Rad + R(1.5f, 3.5f)), R(0, 360), R(0.4f, 0.8f));
            }
            else
            {
                if (roll < 0.3f)
                {
                    var p = Polar(deg + R(-0.6f, 0.6f), Rad + R(1.5f, 4.5f));
                    P(f, Reed(), rim, p, R(0, 360), R(1.0f, 1.9f), false);
                    if (R(0, 1) < 0.5f) Drift(f, rim, p + Polar(deg, 0.3f), deg + R(-30, 30), R(1.4f, 2.4f), R(0.9f, 1.4f), R(0.18f, 0.32f));
                }
                else if (roll < 0.44f) RockP(f, rim, Polar(deg + R(-1, 1), Rad + R(2.4f, 5f)), R(0, 360), R(0.8f, 1.8f));
                else if (roll < 0.56f) Drift(f, rim, Polar(deg, Rad + R(1.2f, 3.2f)), deg + R(-25, 25), R(2.2f, 4.5f), R(1.2f, 2.0f), R(0.3f, 0.7f));
                else if (roll < 0.64f) Stake(f, rim, Polar(deg, Rad + R(2.5f, 4.5f)), R(1.5f, 2.6f));
                else if (roll < 0.72f)
                {
                    var p = Polar(deg, Rad + R(1.5f, 3.2f));
                    P(f, Pick(Corpses), rim, p, R(0, 360), R(0.35f, 0.45f), false);
                    Drift(f, rim, p + Polar(deg + 90, R(-0.4f, 0.4f)), R(0, 360), R(1.4f, 2.0f), R(0.8f, 1.1f), R(0.16f, 0.26f));
                }
                else if (roll < 0.8f) P(f, Pick(FEnv + "SM_Env_Bush_Dead_01", FEnv + "SM_Env_Bush_Dead_02", FEnv + "SM_Env_Bush_Dead_03"), rim, Polar(deg, Rad + R(2f, 5f)), R(0, 360), R(0.9f, 1.7f), false);
                else if (roll < 0.86f) P(f, Pick(SWE + "SM_Env_Swamp_Log_01", SWE + "SM_Env_Swamp_Log_02"), rim, Polar(deg, Rad + R(2.5f, 5f)), deg + 90 + R(-30, 30), R(0.5f, 0.8f));
                else if (roll < 0.92f) P(f, Pick(Planks), rim, Polar(deg, Rad + R(1f, 3f)), R(0, 360), R(0.12f, 0.2f), false);
            }
        }
        // Braziers and lanterns round the bank: warm pools on the ice. Kinds alternate so neighbours differ.
        int li = 0;
        foreach (float bearing in new[] { 24f, 64f, 116f, 157f, 203f, 246f, 294f, 337f })
        {
            float deg = bearing + R(-4, 4);
            var p = Polar(deg, Rad + R(1.6f, 2.6f));
            switch (li++ % 2)
            {
                case 0: Brazier(f, rim, p, R(1.3f, 1.6f), 11f, 10f); break;
                default: LanternPost(f, rim, p, deg, 2.2f); break;
            }
        }
    }

    // Something sunk in ice or water: its foot below the surface it lies in.
    static GameObject Sunk(R35FieldKit f, Transform g, string path, Vector3 at, float height, float sink, float yaw = -1, bool shadow = false)
    {
        var go = f.Prop(path, g, at, yaw < 0 ? R(0, 360) : yaw, height, shadow);
        if (!go) return null;
        var b = BoundsOf(go);
        float surface = Edge(at.x, at.z) > 0.5f ? Mathf.Max(BankAt(at), WaterY) : 0;
        go.transform.position += Vector3.up * (surface - sink - b.min.y);
        Push(go);
        return go;
    }

    // A sharpened stake driven in at a lean.
    static void Stake(R35FieldKit f, Transform g, Vector3 p, float h)
    {
        var go = f.Prop(Pick(DRP + "SM_Prop_Camp_Wood_Pole_01", DRP + "SM_Prop_Camp_Wood_Pole_02", Props + "SM_Prop_Post_01"), g, p, R(0, 360), h);
        if (!go) return;
        var b = BoundsOf(go);
        var foot = new Vector3(b.center.x, b.min.y, b.center.z);
        go.transform.RotateAround(foot, Polar(Bearing(p.x, p.z) + 90, 1), R(-28f, -12f));
        go.transform.position += Vector3.up * (Mathf.Max(BankAt(p), Low(p.x, p.z)) - 0.3f - BoundsOf(go).min.y);
        Push(go);
    }

    static GameObject P(R35FieldKit f, string path, Transform group, Vector3 at, float yaw, float height, bool shadow = true)
    {
        var go = f.Prop(path, group, at, yaw, height, shadow);
        if (!go) return null;
        Slope(go);
        return go;
    }

    static void Slope(GameObject go)
    {
        var bb = BoundsOf(go);
        if (!Ok(bb))
        {
            var c = bb.center;
            go.transform.RotateAround(c, Vector3.up, 90);
            var b2 = BoundsOf(go);
            if (Near(b2) < Near(bb)) go.transform.RotateAround(c, Vector3.up, -90);
        }
        float baseY = BoundsOf(go).min.y;
        var c0 = BoundsOf(go).center;
        go.transform.position += Vector3.up * (baseY + Lift(c0) - BoundsOf(go).min.y);
        Push(go);
    }

    static float Need(Bounds b) => Mathf.Max(0.35f, (b.max.y - 0.25f) / 1.1f);
    static bool Ok(Bounds b) { float n = Near(b); return b.max.y <= 0.5f || n > 0 && (n >= 15 || b.max.y <= Mathf.Max(0.6f, n * 1.1f) + 0.25f); }
    static float Near(Bounds b) => Edge(Mathf.Clamp(0, b.min.x, b.max.x), Mathf.Clamp(0, b.min.z, b.max.z));
    static float Lift(Vector3 c) { float bank = BankAt(c); if (bank > 0.05f) return bank - 0.12f; float d = Edge(c.x, c.z); return d > 0.5f ? Mathf.Max(Low(c.x, c.z), WaterY - 0.1f) : 0; }

    static void Push(GameObject go)
    {
        for (int k = 0; k < 40; k++)
        {
            var b = BoundsOf(go);
            if (Ok(b)) return;
            float gap = Mathf.Max(0.1f, Need(b) - Near(b));
            var o = new Vector3(b.center.x, 0, b.center.z);
            var outward = o.sqrMagnitude > 0.01f ? o.normalized : Vector3.forward;
            float before = Lift(b.center);
            go.transform.position += outward * (gap + 0.1f);
            go.transform.position += Vector3.up * (Lift(BoundsOf(go).center) - before);
        }
    }

    static void Lean(GameObject go, float maxDeg)
    {
        if (!go) return;
        var b = BoundsOf(go);
        var foot = new Vector3(b.center.x, b.min.y, b.center.z);
        go.transform.RotateAround(foot, Vector3.right, R(-maxDeg, maxDeg));
        go.transform.RotateAround(foot, Vector3.forward, R(-maxDeg, maxDeg));
        Push(go);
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

    static GameObject Brazier(R35FieldKit f, Transform group, Vector3 p, float height, float range, float power)
    {
        var go = P(f, Pick(Props + "SM_Prop_Brazier_01", FProps + "SM_Prop_Brazier_02"), group, p, R(0, 360), height);
        if (!go) return null;
        var b = BoundsOf(go);
        var top = new Vector3(b.center.x, b.max.y - 0.1f, b.center.z);
        Flame(f, PFX + "FX_Fire_Small_02", top, 0.5f, Fire);
        var o = new Vector3(top.x, 0, top.z);
        PointLight(f.lights, "Brazier", top + Vector3.up * 0.5f - (o.sqrMagnitude > 1 ? o.normalized : Vector3.zero) * 1.0f, Fire, range, power);
        return go;
    }

    // A ferryman's post with an iron lantern hung from it.
    static GameObject LanternPost(R35FieldKit f, Transform group, Vector3 p, float yaw, float height)
    {
        var post = P(f, Props + "SM_Prop_Post_01", group, p, yaw + 180 + R(-20, 20), height);
        if (!post) return null;
        var b = BoundsOf(post);
        var lamp = f.Prop(Pick(FProps + "SM_Prop_Lantern_01", Props + "SM_Prop_Lantern_01"), group, new Vector3(b.center.x, b.max.y - 0.75f, b.center.z) - Polar(Bearing(p.x, p.z), 0.35f), yaw, 0.55f, false);
        var lp = lamp ? BoundsOf(lamp).center : new Vector3(b.center.x, b.max.y - 0.5f, b.center.z);
        Flame(f, Fx + "FX_Candle_Flame_01", lp, 1.2f, Lamp);
        PointLight(f.lights, "Lantern", lp - Polar(Bearing(p.x, p.z), 0.8f), Lamp, 9f, 6f);
        return post;
    }

    static GameObject RockP(R35FieldKit f, Transform group, Vector3 p, float yaw, float height)
    {
        var go = P(f, Rock(), group, p, yaw, height);
        SnowCap(f, group, go);
        return go;
    }

    static void SnowCap(R35FieldKit f, Transform group, GameObject go)
    {
        if (!go) return;
        var b = BoundsOf(go);
        if (b.size.y < 0.8f) return;
        float thick = Mathf.Clamp(b.size.y * 0.2f, 0.2f, 4f);
        Drift(f, group, new Vector3(b.center.x, b.max.y - b.size.y * 0.17f, b.center.z), R(0, 360), b.size.x * 0.52f, b.size.z * 0.52f, thick);
    }

    static void Cap(R35FieldKit f, Transform group, GameObject on, float thick, float sink = 0.12f)
    {
        if (!on) return;
        var b = BoundsOf(on);
        float len = Mathf.Max(b.size.x, b.size.z), wid = Mathf.Min(b.size.x, b.size.z);
        float along = b.size.x >= b.size.z ? 0 : 90;
        Drift(f, group, new Vector3(b.center.x, b.max.y - sink, b.center.z), along, len * 0.8f, wid * 0.8f, thick);
    }

    // ------------------------------------------------------------------ the four lanes: the road north and south, the ice shelf east and west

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
            float laneYaw = Quaternion.LookRotation(dir).eulerAngles.y;
            bool shelf = i == 1 || i == 3;
            foreach (int hand in new[] { -1, 1 })
                for (float s = 1.2f; s < Lane + 4; s += R(1.6f, 2.5f))
                {
                    var p = dir * (Rad + s) + side * (hand * (Mouth + R(1.2f, 2.2f)));
                    float roll = R(0, 1);
                    if (shelf)
                    {
                        // the ice shelf: slabs shoved up either side, floes beyond, a stake or a drowned man
                        p.y = WaterY + 0.05f;
                        if (roll < 0.55f) { float sz = R(1.6f, 3f); Floe(f, t, p + Vector3.up * Mathf.Min(s * 0.05f, 0.3f), R(0, 360), sz * 1.3f, sz, R(0.25f, 0.45f), R(-25f, 25f)); }
                        else if (roll < 0.7f) Stake(f, t, p, R(1.5f, 2.6f));
                        else if (roll < 0.78f) Sunk(f, t, Pick(Corpses), p, 0.4f, 0.22f);
                        else P(f, Reed(), t, p + side * hand * 0.8f, R(0, 360), R(1.0f, 1.6f), false);
                    }
                    else
                    {
                        // the road up the bank: reeds and drifts, the toll road's posts, a rock
                        if (roll < 0.35f) { P(f, Reed(), t, p, R(0, 360), R(1.0f, Mathf.Min(1.2f + s * 0.1f, 2.0f)), false); Drift(f, t, p, laneYaw + 90, R(1.8f, 2.6f), R(1.2f, 1.8f), Mathf.Min(0.25f + s * 0.06f, 0.8f)); }
                        else if (roll < 0.55f) Drift(f, t, p, laneYaw + 90 + R(-10, 10), R(2.6f, 3.6f), R(1.6f, 2.4f), Mathf.Min(0.35f + s * 0.1f, 1.3f));
                        else if (roll < 0.75f) RockP(f, t, p + side * hand * R(0.5f, 1.5f), R(0, 360), Mathf.Min(0.8f + s * 0.15f, 2.2f));
                        else Stake(f, t, p, R(1.4f, 2.2f));
                    }
                }
            // A brazier each side of the mouth: the warm key of each passage.
            foreach (int hand in new[] { -1, 1 })
                Brazier(f, t, dir * (Rad + 2.3f) + side * (hand * (Mouth + 1.7f)), 1.45f, 11f, 9f);
        }
    }

    // ------------------------------------------------------------------ west, upstream: the broken stone bridge

    static void Bridge(R35FieldKit f)
    {
        var g = Group(f.architecture, "Broken bridge");
        float bx = -(Rad + 22f);
        float zc = RiverZ(bx), hw = RiverHalf(bx) + 3f;
        // Arches stepping across the river south to north; the two middle spans are down in the water.
        int spans = 6;
        for (int k = 0; k < spans; k++)
        {
            float z = zc - hw + (k + 0.5f) * (2f * hw / spans);
            bool broken = k == 2 || k == 3;
            string kind = broken ? Bld + "SM_Bld_Bridge_Base_01_Damaged_02" : (k == 1 || k == 4 ? Bld + "SM_Bld_Bridge_Base_01_Damaged_01" : Bld + "SM_Bld_Bridge_Base_01");
            var arch = f.Prop(kind, g, At(bx, z, WaterY - 0.6f), 90, broken ? R(4.5f, 6.5f) : 8.2f);
            if (!arch) continue;
            var ab = BoundsOf(arch);
            if (!broken) { Cap(f, g, arch, 0.28f, 0.12f); Icicles(f, g, new Vector3(ab.max.x + 0.03f, ab.max.y - 1.3f, ab.min.z + 0.4f), new Vector3(ab.max.x + 0.03f, ab.max.y - 1.3f, ab.max.z - 0.4f), R(0.7f, 1.3f)); }
            else
            {
                // the fallen span: blocks of the deck lying in the river, iced
                for (int j = 0; j < 3; j++)
                {
                    var blk = Sunk(f, g, Bld + "SM_Bld_Bridge_Base_01_Damaged_03", At(bx + R(-3f, 3f), z + R(-2f, 2f)), R(1.4f, 2.2f), R(0.3f, 0.7f));
                    if (blk) { blk.transform.Rotate(R(-15, 15), R(0, 360), R(-15, 15)); Cap(f, g, blk, 0.18f, 0.1f); }
                }
                Floe(f, g, At(bx + R(2f, 4f), z, WaterY + 0.05f), R(0, 360), 4f, 3f, 0.3f, R(-10, 10));
            }
        }
        // Railings and a toppled pillar on the standing ends; lanterns long out on the ruin.
        foreach (int end in new[] { -1, 1 })
        {
            var p = At(bx, zc + end * (hw + 2f));
            P(f, Bld + "SM_Bld_Bridge_Railing_01_Damaged_01", g, p + Vector3.right * 2.5f, 0, 1.3f);
            Brazier(f, g, p + Vector3.right * 3.5f + Vector3.forward * end * 1.5f, 1.4f, 16f, 10f);
        }
        f.notes.Add($"Bridge at x {bx:0}, {spans} spans.");
    }

    // ------------------------------------------------------------------ east, downstream: the ferry barge locked in the ice

    static void Barge(R35FieldKit f)
    {
        var g = Group(f.architecture, "Ferry barge");
        var at = At(Rad + 15f, RiverZ(Rad + 15f) - 5.5f);
        var boat = f.Prop(DD + "SM_Veh_Boat_01", g, at, 72, 3.0f);
        if (boat)
        {
            var b = BoundsOf(boat);
            boat.transform.position += Vector3.up * (WaterY - 0.9f - b.min.y);
            boat.transform.RotateAround(BoundsOf(boat).center, Vector3.forward, 11f);
            boat.transform.RotateAround(BoundsOf(boat).center, Vector3.right, -6f);
            Push(boat);
            b = BoundsOf(boat);
            // pack ice heaped against the hull, snow in the bed, icicles off the gunwale
            for (int k = 0; k < 7; k++)
            {
                float a = k * 51f + R(-10, 10);
                Floe(f, g, new Vector3(b.center.x, WaterY + R(0.05f, 0.3f), b.center.z) + Polar(a, Mathf.Max(b.extents.x, b.extents.z) * R(0.7f, 1.1f)), R(0, 360), R(2f, 3.4f), R(1.5f, 2.4f), R(0.25f, 0.45f), R(-25, 25));
            }
            Drift(f, g, new Vector3(b.center.x, b.min.y + b.size.y * 0.55f, b.center.z), boat.transform.eulerAngles.y, b.size.z * 0.5f, b.size.x * 0.4f, 0.35f);
            f.Prop(DD + "SM_Prop_Oar_01", g, new Vector3(b.max.x + 0.6f, WaterY + 0.05f, b.center.z + 1f), R(0, 360), 0.12f, false);
            var lamp = f.Prop(FProps + "SM_Prop_Lantern_01", g, new Vector3(b.center.x, b.max.y + 0.1f, b.center.z), 0, 0.6f, false);
            if (lamp) { var lp = BoundsOf(lamp).center; Flame(f, Fx + "FX_Candle_Flame_01", lp, 1.3f, Lamp); PointLight(f.lights, "Barge lantern", lp + Vector3.up * 0.6f - Vector3.right * 1.5f, Lamp, 12f, 7f); }
        }
        // The ferry rope's posts on both banks, the rope gone slack into the ice.
        foreach (int s in new[] { -1, 1 })
        {
            var p = At(Rad + 15f + R(-1, 1), RiverZ(Rad + 15f) + s * (RiverHalf(Rad + 15f) + 1.5f));
            var post = P(f, Props + "SM_Prop_Post_01", g, p, 90, 2.6f);
            if (post) f.Prop(Pick(GEN + "Props/SM_Gen_Prop_Rope_01", GEN + "Props/SM_Gen_Prop_Rope_02"), g, p + Vector3.up * 1.6f - Vector3.forward * s * 1.2f, 0, 0.5f, false);
        }
        // A canoe frozen in, a sunk skiff's planks, the drowned.
        Sunk(f, g, SWP + "SM_Prop_Canoe_01", At(Rad + 9f, RiverZ(Rad + 9f) + 7f), 0.7f, 0.35f, 30);
        for (int k = 0; k < 3; k++) Sunk(f, g, Pick(Corpses), at + Polar(R(0, 360), R(4f, 8f)), 0.4f, 0.22f);
        for (int k = 0; k < 3; k++) P(f, Pick(Planks), g, at + Polar(R(0, 360), R(3f, 7f)), R(0, 360), 0.15f, false);
    }

    static Mesh icicleMesh;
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

    static void Icicles(R35FieldKit f, Transform group, Vector3 a, Vector3 b, float len)
    {
        float l = Vector3.Distance(a, b);
        if (l < 0.2f) return;
        var go = f.MeshObject("Icicles", group, IcicleMesh(f), iceMat);
        go.transform.SetPositionAndRotation(a, Quaternion.FromToRotation(Vector3.right, (b - a).normalized));
        go.transform.localScale = new Vector3(l, len, 1);
        go.isStatic = true;
    }

    // ------------------------------------------------------------------ the four corners

    static void Corners(R35FieldKit f)
    {
        var g = Group(f.architecture, "Corners");
        Vector3 C(float deg, float dist, float lateral) => Polar(deg, Rad + dist) + Polar(deg + 90, lateral);
        // North-east: the mill. Its walls broken, its great wheel frozen into the mill-race, a hoist leaning over it.
        {
            var t = Group(g, "Mill");
            // the mill house: a roofless timber ruin on the race, a stone stack behind it
            var mill = f.Prop(SWE + "SM_Bld_Shack_Ruins_01", t, C(45, 12.5f, -2f), 225 + R(-6, 6), 5.6f);
            if (mill) { Push(mill); Cap(f, t, mill, 0.25f, 0.6f); }
            var stack = f.Prop(FEnv + "SM_Env_Ruin_02", t, C(45, 16f, 5f), 225 + 90, 5.5f);
            if (stack) { Push(stack); SnowCap(f, t, stack); }
            var wheelAt = C(45, 8.5f, -2.5f);
            var wheel = f.Prop(SWP + "SM_Prop_Junk_Wheel_01", t, wheelAt, 135, 5.2f);
            if (wheel)
            {
                var wb = BoundsOf(wheel);
                wheel.transform.position += Vector3.up * (Mathf.Max(BankAt(wheelAt), 0) - 0.9f - wb.min.y);
                Push(wheel);
                wb = BoundsOf(wheel);
                Drift(f, t, new Vector3(wb.center.x, 0, wb.center.z), 135, wb.size.x * 1.3f, 1.6f, 0.7f);
                P(f, Bld + "SM_Bld_Beam_01", t, wheelAt + Polar(135, 1.6f), 135, 3.2f);
            }
            var hoist = f.Prop(FProps + "SM_Prop_Crane_01", t, C(45, 18f, -1f), 225 + 30, 7.5f);
            if (hoist) Push(hoist);
            foreach (var (dd, lat) in new[] { (5f, 3.5f), (6.5f, 5.5f), (7.5f, 2f) })
                Cap(f, t, P(f, Pick(Props + "SM_Prop_Crate_01", Props + "SM_Prop_Sack_02", Props + "SM_Prop_Barrel_01", FProps + "SM_Prop_Crate_Destroyed_01"), t, C(45, dd, lat), R(0, 360), R(0.7f, 1.0f)), 0.18f);
            var fireAt = C(45, 4.2f, -0.5f);
            Brazier(f, t, fireAt, 1.4f, 13f, 12f);
        }
        // North-west: the toll house. A shack on posts by the road, its bar down across nothing, banners of the bridge-wardens.
        {
            var t = Group(g, "Toll house");
            var house = f.Prop(SWE + "SM_Bld_Shack_Swamp_01", t, C(315, 13.5f, 1.5f), 315 + 180 + R(-8, 8), 6.2f);
            if (house)
            {
                Push(house);
                var hb = BoundsOf(house);
                Drift(f, t, new Vector3(hb.center.x, hb.max.y - 0.6f, hb.center.z), 315, hb.size.x * 0.85f, hb.size.z * 0.7f, 0.5f);
                var win = new Vector3(hb.center.x, hb.min.y + hb.size.y * 0.45f, hb.center.z) - Polar(315, hb.extents.z + 0.6f);
                PointLight(f.lights, "Toll house window", win, Lamp, 10f, 6f);
            }
            // the toll bar: a pole across two posts, down
            var a = C(315, 6.5f, -3.5f); var b = C(315, 6.5f, 2.5f);
            P(f, Props + "SM_Prop_Post_01", t, a, 315, 1.8f);
            P(f, Props + "SM_Prop_Post_01", t, b, 315, 1.8f);
            var bar = f.Prop(DRP + "SM_Prop_Camp_Wood_Pole_01", t, (a + b) * 0.5f, 0, 6.2f, true);
            if (bar)
            {
                var bb = BoundsOf(bar);
                bar.transform.RotateAround(bb.center, Vector3.Cross(Vector3.up, (b - a).normalized), 90);
                bar.transform.position += new Vector3(0, BankAt((a + b) * 0.5f) + 1.35f - BoundsOf(bar).center.y, 0);
                Push(bar);
            }
            foreach (var (dd, lat) in new[] { (9f, -6f), (9.5f, 6f) })
            {
                var pole = P(f, Props + "SM_Prop_Flag_Pole_01", t, C(315, dd, lat), 315, 5.5f);
                if (pole) { var pb = BoundsOf(pole); f.Prop(Pick(Props + "SM_Prop_Flag_Dark_Damaged_01", Props + "SM_Prop_Flag_Dark_Damaged_02", Props + "SM_Prop_Flag_Dark_Damaged_03"), t, new Vector3(pb.center.x, pb.max.y - 2.6f, pb.center.z), 315 + 90, 2.4f, false); }
            }
            LanternPost(f, t, C(315, 4.2f, 0.5f), 315, 2.4f);
            Cap(f, t, P(f, Props + "SM_Prop_Barrel_01", t, C(315, 8f, -2f), R(0, 360), 1.0f), 0.18f);
            P(f, Pick(Corpses), t, C(315, 5.5f, 4f), R(0, 360), 0.4f, false);
        }
        // South-west: the drowned dead. Those the river took, frozen at the shore, half out of the ice; stakes where they
        // were bound; a cold light under it.
        {
            var t = Group(g, "Drowned dead");
            for (int k = 0; k < 6; k++) Sunk(f, t, Pick(Corpses), C(225, R(3.5f, 11f), R(-7f, 7f)), R(0.38f, 0.45f), R(0.18f, 0.26f));
            Sunk(f, t, FEnv + "SM_Env_Bones_02", C(225, 9f, -1f), 0.3f, 0.1f);
            foreach (var (dd, lat, h) in new[] { (5f, -3f, 3.0f), (7.5f, 2.5f, 3.4f), (10f, -1f, 3.6f) })
                Stake(f, t, C(225, dd, lat), h * 0.8f);
            for (int k = 0; k < 5; k++) Stake(f, t, C(225, R(4f, 12f), R(-8f, 8f)), R(1.6f, 2.6f));
            for (int k = 0; k < 6; k++) { var p = C(225, R(3f, 12f), R(-8f, 8f)); p.y = BankAt(p) - 0.2f; float s = R(1.4f, 2.6f); Floe(f, t, p, R(0, 360), s * 1.3f, s, R(0.2f, 0.35f), R(-15, 15)); }
            PointLight(f.lights, "Cold light under the ice", C(225, 6f, 0) + Vector3.up * 0.8f, Rime, 12f, 3.5f, false);
            Brazier(f, t, C(225, 3.4f, 4.2f), 1.3f, 11f, 10f);
        }
        // South-east: the ferry landing. A broken jetty out over the ice, the ferryman's shelter, coils and barrels.
        {
            var t = Group(g, "Ferry landing");
            for (int k = 0; k < 4; k++)
            {
                var j = f.Prop(SWP + (k == 3 ? "SM_Prop_Jetty_Broken_02" : k == 2 ? "SM_Prop_Jetty_Broken_01" : "SM_Prop_Jetty_01"), t, C(135, 5f + k * 2.8f, -6.5f) + Vector3.up * (WaterY - 0.6f), 135 + 90, 2.2f);
                if (j) { Push(j); Cap(f, t, j, 0.15f, 0.05f); }
            }
            var shelter = f.Prop(FProps + "SM_Prop_Shelter_01", t, C(135, 13f, 3f), 135 + 180, 4.4f);
            if (shelter) { Push(shelter); Cap(f, t, shelter, 0.35f, 0.25f); }
            foreach (var (dd, lat) in new[] { (5f, 2.5f), (6f, 4.2f), (7.5f, 1.5f), (9f, 5f) })
                Cap(f, t, P(f, Pick(Props + "SM_Prop_Barrel_01", Props + "SM_Prop_Crate_02", SWP + "SM_Prop_Barrel_02", Props + "SM_Prop_Sack_01"), t, C(135, dd, lat), R(0, 360), R(0.7f, 1.0f)), 0.15f);
            Sunk(f, t, SWP + "SM_Prop_Canoe_01", C(135, 8f, -2f), 0.7f, 0.25f, 135 + 60);
            LanternPost(f, t, C(135, 3.6f, -3.6f), 135, 2.4f);
            Brazier(f, t, C(135, 4.5f, 4.5f), 1.3f, 11f, 10f);
        }
    }

    // ------------------------------------------------------------------ the valley: snowfields, pines, cliffs, far peaks

    static void Valley(R35FieldKit f)
    {
        var g = Group(f.architecture, "Valley");
        var spots = new List<Vector2>();
        int placed = 0, tries = 0;
        while (placed < 230 && tries++ < 30000)
        {
            float x = R(-140, 140), z = R(-140, 140), d = Edge(x, z);
            if (d < 14f || d > 110f) continue;
            if (RiverD(x, z) < 4f) continue;                                                           // keep the river open
            if (ToMouth(Bearing(x, z)) < 9f + 40f / Mathf.Max(d, 1)) continue;
            var p = new Vector2(x, z);
            if (spots.Any(q => Vector2.Distance(q, p) < (d < 30 ? 6f : 9f))) continue;
            float h = Mathf.Min(d - 1f, R(5f, 10f) + d * 0.1f);
            float roll = R(0, 1);
            GameObject go;
            if (roll < 0.46f) go = f.Prop(GENV + "SM_Gen_Env_Tree_Pine_0" + Pick("1", "2", "3"), g, At(x, z, -0.2f), R(0, 360), h * R(1.0f, 1.4f));
            else if (roll < 0.66f) go = f.Prop(Rock(), g, At(x, z, -0.4f), R(0, 360), h * R(0.35f, 0.6f));
            else if (roll < 0.8f) go = f.Prop(Pick(Env + "SM_Env_Tree_Dead_01", Env + "SM_Env_Tree_Dead_03", FEnv + "SM_Env_Tree_Dead_01", DRE + "SM_Env_Tree_Dead_Windswept_01"), g, At(x, z, -0.2f), R(0, 360), h * R(0.8f, 1.1f));
            else go = f.Prop(Reed(), g, At(x, z, -0.1f), R(0, 360), R(1.2f, 2.2f), false);
            if (!go) continue;
            if (go.name.Contains("Rock")) SnowCap(f, g, go);
            var b = BoundsOf(go);
            if (!go.name.Contains("Reed") && !go.name.Contains("Grass") && !go.name.Contains("Toetoe"))
                Drift(f, g, At(x, z), R(0, 360), Mathf.Max(b.size.x, 2.5f) * 1.2f, Mathf.Max(b.size.z, 2f) * 1.1f, Mathf.Min(1.2f, b.size.y * 0.15f + 0.3f));
            if (placed % 11 == 5 && d > 18 && d < 55) Brazier(f, g, At(x + 2f, z - 2f), 1.5f, 16f, 14f);
            spots.Add(p); placed++;
        }
        // Reed beds along both banks of the open river, west and east.
        for (float x = -160; x < 160; x += R(2.2f, 4f))
            foreach (int s in new[] { -1, 1 })
            {
                if (Mathf.Abs(x) < Rad + 6) continue;
                float z = RiverZ(x) + s * (RiverHalf(x) + R(-0.5f, 2.5f));
                if (LaneF(x, z) > 0.05f) continue;
                f.Prop(Reed(), g, At(x, z, Low(x, z) - 0.2f), R(0, 360), R(1.3f, 2.4f), false);
            }
        // The valley walls north and south, and the far peaks past the fog's start; real pack cliffs and ranges.
        for (int k = 0; k < 34; k++)
        {
            float deg = k * 10.6f + R(-3, 3), r = R(120, 165);
            var p = Polar(deg, r, -1.5f);
            if (RiverD(p.x, p.z) < 14f) continue;                                                      // the river runs out through the gap
            var go = f.Prop(Pick(Env + "SM_Env_Rock_01", Env + "SM_Env_Rock_02", Env + "SM_Env_Rock_03", Env + "SM_Env_Rock_Cliff_02", Env + "SM_Env_Rock_Cliff_04"), g, p, deg + 180 + R(-25, 25), R(11, 19), false);
            if (go) { SnowCap(f, g, go); var b = BoundsOf(go); Drift(f, g, new Vector3(b.center.x, 0, b.center.z), R(0, 360), Mathf.Max(b.size.x, b.size.z) * 1.1f, Mathf.Min(b.size.x, b.size.z) * 1.1f, 2.5f); }
        }
        foreach (float a in new[] { 15f, 60f, 130f, 175f, 205f, 250f, 330f })
        {
            var go = f.Prop(FEnv + "SM_Env_MountainRange_01", g, Polar(a + R(-8, 8), R(230f, 280f), -3f), a + 180 + R(-20, 20), R(45f, 70f), false);
            if (go) { var b = BoundsOf(go); if (b.size.x < 120) { go.transform.localScale *= 160f / Mathf.Max(b.size.x, b.size.z); FitHeight(go, R(45f, 70f)); } }
        }
        // Snow on the wind over the banks (never over the floor), mist on the open water.
        foreach (var o in Out)
        {
            var side = Vector3.Cross(Vector3.up, o);
            foreach (int hand in new[] { -1, 1 })
            {
                var sn = Flame(f, Fx + "FX_Snow_01", o * (Rad + 12f) + side * hand * 20f + Vector3.up * 12f, 0.8f, Hex("EEF4FA"), 0.7f);
                if (sn) sn.name = "Snowfall";
            }
        }
        foreach (int s in new[] { -1, 1 })
            for (int k = 0; k < 4; k++)
            {
                float x = s * (Rad + 14f + k * 18f);
                var mist = f.Fx(SWF + "FX_Fog_01", At(x, RiverZ(x) + R(-6, 6), WaterY + 0.4f), R(1.2f, 1.6f), Hex("9AAEB8"), 0.18f);
                if (mist) mist.name = "River mist";
            }
    }

    // ------------------------------------------------------------------ low litter on the floor (no colliders)

    static void FloorLitter(R35FieldKit f)
    {
        var g = Group(f.props, "Litter");
        bool Clear(float x, float z, float grave) => Vector3.Distance(At(x, z), At(0, -18)) > 3f && Graves.All(s => Vector3.Distance(s, At(x, z)) > grave);
        int placed = 0, tries = 0;
        // Ice chunks shoved up on the river, pebbles and rocks on the ford and the shingle, bones, planks, an oar, arrows.
        while (placed < 120 && tries++ < 9000)
        {
            float x = R(-28, 28), z = R(-28, 28), d = Edge(x, z);
            if (d > -0.8f || ToMouth(Bearing(x, z)) < 12f && d > -6f || !Clear(x, z, 2.6f)) continue;
            bool river = RiverD(x, z) < -0.5f, ford = Mathf.Abs(x - FordX(z)) < FordHalf;
            float roll = R(0, 1);
            if (river && !ford && roll < 0.16f)
            {
                float s = R(0.4f, 1.1f);
                Floe(f, g, At(x, z, -0.04f), R(0, 360), s * R(1f, 1.6f), s, R(0.08f, 0.22f), R(-18f, 18f));
            }
            else if (roll < 0.55f) f.Prop(Pick(GENV + "SM_Gen_Env_Rock_Pebbles_01", GENV + "SM_Gen_Env_Rock_Pebbles_02", GENV + "SM_Gen_Env_Rock_Pebbles_03", DRE + "SM_Env_Rock_Small_01", DRE + "SM_Env_Rock_Small_03", DRP + "SM_Prop_Rock_Small_02"), g, At(x, z), R(0, 360), R(0.1f, 0.28f), false);
            else if (roll < 0.72f) f.Prop(Pick(Props + "SM_Prop_Skull_01", Props + "SM_Prop_Skull_03", FProps + "SM_Prop_Bone_01", FProps + "SM_Prop_Bone_02", FEnv + "SM_Env_Bones_02", FEnv + "SM_Env_Bones_Hand_01"), g, At(x, z), R(0, 360), R(0.08f, 0.2f), false);
            else if (roll < 0.86f) f.Prop(Pick(Planks), g, At(x, z), R(0, 360), R(0.08f, 0.14f), false);
            else if (roll < 0.92f) f.Prop(Pick(DRW + "SM_Wep_Shield_02", DRW + "SM_Wep_Shield_04", DD + "SM_Prop_Oar_01", FProps + "SM_Prop_Chain_Pile_01"), g, At(x, z), R(0, 360), R(0.1f, 0.2f), false);
            else if (roll < 0.95f) Sunk(f, g, Pick(Corpses), At(x, z), R(0.34f, 0.4f), R(0.2f, 0.26f));
            placed++;
        }
        // Frosted reed tufts and drifted snow along the banks' water line and at the floor's edge.
        int tufts = 0; tries = 0;
        while (tufts < 70 && tries++ < 9000)
        {
            float x = R(-28.5f, 28.5f), z = R(-28.5f, 28.5f), d = Edge(x, z);
            if (d > -0.5f || !Clear(x, z, 2f)) continue;
            float rd = RiverD(x, z);
            if (Mathf.Abs(x - FordX(z)) < FordHalf + 0.5f && rd < 3f) continue;
            float want = SS(3.5f, 0.5f, Mathf.Abs(rd)) * 0.8f + SS(-6f, -1f, d) * 0.5f;
            if (R(0, 1) > want) continue;
            if (rd > -0.3f && R(0, 1) < 0.6f) f.Prop(Pick(SWE + "SM_Env_SwampGrass_Small_01", SWE + "SM_Env_Grass_Swamp_01", SWE + "SM_Env_Grass_Swamp_02", GENV + "SM_Gen_Env_Grass_03"), g, At(x, z), R(0, 360), R(0.25f, 0.5f), false);
            else if (d > -3.5f) Drift(f, g, At(x, z, 0.001f) - Vector3.up * 0.04f, R(0, 360), R(0.9f, 2.2f), R(0.6f, 1.2f), R(0.06f, 0.14f));
            tufts++;
        }
        // Low drifts at the floor's edge so the rim melts into the ford.
        for (float deg = 5; deg < 360; deg += R(8, 14))
        {
            if (ToMouth(deg) < 11f) continue;
            var p = Polar(deg, Rad - R(0.4f, 1.4f));
            if (RiverAt(p.x, p.z) > 0.5f) { if (R(0, 1) < 0.3f) { float s = R(1.0f, 1.8f); Floe(f, g, p - Vector3.up * 0.06f, R(0, 360), s * 1.4f, s, R(0.1f, 0.18f), R(-8, 8)); } }
            else if (R(0, 1) < 0.6f) Drift(f, g, p + Vector3.up * 0.001f, deg + R(-20, 20), R(2.5f, 4.5f), R(1.4f, 2.2f), R(0.1f, 0.2f));
        }
        // A few braziers' worth of warm light on the ford itself (no props: lights only), and cold light in the holes.
        foreach (var p in new[] { At(-6f, 4f), At(7f, -5f), At(0.5f, 14f), At(-1f, -10f) })
            PointLight(f.lights, "Warm bounce", p + Vector3.up * 3f, Lamp, 9f, 0.9f, false);
        foreach (var s in Graves)
            PointLight(f.lights, "Cold light in the hole", s + Vector3.up * 0.6f, Rime, 6f, 2.4f, false);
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

    // ------------------------------------------------------------------ dawn: a low pale-gold sun, a clear cold sky

    static void Dawn(R35FieldKit f)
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
        RenderSettings.sun = Sun("Winter sun", "FFE0A8", 1.05f, new Vector3(24, 248, 0), true);
        Sun("Cold sky fill", "8CB8DA", 0.38f, new Vector3(60, 70, 0), false);
        Sun("Snow bounce", "C8DCEA", 0.12f, new Vector3(-20, 160, 0), false);
        RenderSettings.skybox = Sky(f.key + "_Sky");
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("5C84A6");
        RenderSettings.ambientEquatorColor = Hex("6A7C88");
        RenderSettings.ambientGroundColor = Hex("3A4650");
        RenderSettings.reflectionIntensity = 0.3f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Hex("7E9AB0");
        RenderSettings.fogStartDistance = 80f;
        RenderSettings.fogEndDistance = 330f;
        PostVolume(f.lights, f.key + "_Post", new Grade
        {
            exposure = 0.12f, saturation = 16, contrast = 24,
            shadows = new Vector4(0.95f, 1.0f, 1.07f, 0),
            midtones = new Vector4(1.0f, 1.0f, 1.0f, 0),
            highlights = new Vector4(1.04f, 1.01f, 0.95f, 0),
            bloom = 0.3f, bloomThreshold = 1.05f, bloomScatter = 0.55f, bloomTint = new Color(1f, 0.95f, 0.86f),
            vignette = 0.24f, vignetteColor = Hex("04080C")
        });
    }

    // Winter dawn: a clear cold blue zenith, a pale gold band low in the west-south-west where the sun sits, a cool
    // blue-grey horizon the other way, thin high cloud lit gold from below. Gold never passes through pink.
    static Material Sky(string name)
    {
        const int W = 2048, H = 1024;
        var px = new Color[W * H];
        var sun = new Vector3(Mathf.Sin(68 * Mathf.Deg2Rad), 0.1f, Mathf.Cos(68 * Mathf.Deg2Rad)).normalized;   // the sun light comes from yaw 248 + 180
        for (int v = 0; v < H; v++)
        {
            float el = ((v + .5f) / H - .5f) * Mathf.PI, y = Mathf.Sin(el), rr = Mathf.Cos(el);
            for (int u = 0; u < W; u++)
            {
                float az = (.5f - (u + .5f) / W) * Mathf.PI * 2;
                var d = new Vector3(rr * Mathf.Cos(az), y, rr * Mathf.Sin(az));
                float t = Mathf.Clamp01(y);
                var flat = new Vector3(d.x, 0, d.z).normalized;
                float toward = Mathf.Clamp01(Vector3.Dot(flat, new Vector3(sun.x, 0, sun.z).normalized) * 0.5f + 0.5f);
                float glowSide = Mathf.Pow(toward, 2.4f);
                var horizon = Color.Lerp(Hex("8EA8BC"), Hex("C8C4A4"), SS(0.25f, 0.7f, glowSide));
                horizon = Color.Lerp(horizon, Hex("F0D08C"), SS(0.65f, 0.98f, glowSide));
                var c = Color.Lerp(horizon, Hex("5E8EB6"), SS(0.0f, 0.2f + 0.1f * glowSide, t));
                c = Color.Lerp(c, Hex("1E4A78"), SS(0.25f, 0.9f, t));
                float ang = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d, sun), -1, 1)) * Mathf.Rad2Deg;
                c += Hex("FFE2A0") * (Mathf.Exp(-ang / 5f) * 0.6f + Mathf.Exp(-ang / 26f) * 0.16f) * SS(0.4f, 0f, t);
                if (ang < 1.6f) c = Color.Lerp(c, Hex("FFF6DE"), 1 - SS(1.4f, 1.6f, ang));
                float cloud = Mathf.PerlinNoise(d.x / (y + 0.1f) * 0.6f + 20, d.z / (y + 0.1f) * 2.6f + 50) * SS(0.03f, 0.1f, y) * (1 - SS(0.4f, 0.7f, y));
                float cl = SS(0.52f, 0.66f, cloud);
                var cloudCol = Color.Lerp(Hex("8A9EB2"), Hex("E8C482"), SS(0.45f, 0.95f, glowSide) * SS(0.35f, 0.05f, t));
                c = Color.Lerp(c, cloudCol, cl * 0.6f);
                if (y < 0) c = Color.Lerp(horizon, Hex("6E8496"), SS(0, -0.15f, y));
                c.a = 1;
                px[v * W + u] = c;
            }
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

    static List<string> CameraRule(R35FieldKit f)
    {
        var bad = new List<string>();
        int examined = 0;
        var skip = new HashSet<string> { "GroundVisual", "Valley ground", "Ford bank", "Black river" };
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
        look("close_bridge", new Vector3(-24f, 4.5f, -6f), new Vector3(-50f, 3f, 0f), 50);
        look("close_barge", new Vector3(22f, 4f, -10f), new Vector3(44f, 0.5f, -6f), 50);
        look("close_mill", Polar(45, 22f, 3.4f), Polar(45, 37f, 2f), 50);
        look("close_toll", Polar(315, 22f, 3.2f), Polar(315, 40f, 2.5f), 50);
        look("close_drowned", Polar(225, 22f, 3.0f), Polar(225, 35f, 0.5f), 50);
        look("close_landing", Polar(135, 22f, 3.2f), Polar(135, 38f, 1f), 50);
        look("close_floor", new Vector3(-12f, 2.6f, -12f), new Vector3(-4f, 0f, -3f), 55);
        look("close_hole", Graves[0] + new Vector3(3.5f, 2.4f, -3f), Graves[0], 50);
    }
}
