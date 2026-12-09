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

/// Vesper Abbey as an arena: the roofless nave of a desecrated abbey at dusk (radius 29 m). The floor is the nave's
/// broken paving: coursed pale limestone, warm in the low sun, with stones lost to earth and grass, moss in the joints,
/// a darker aisle of ledger slabs up the middle to the altar, and six burst floor tombs where the dead come up. A bank of
/// fallen masonry rings the floor; behind it the nave's broken walls, buttresses and column stumps. North, through the
/// choir: the altar on its steps under the broken rose wall. Corners: the fallen bell tower (NE), the overgrown cloister
/// (SE), the ossuary (SW), the tombs and effigies (NW). Beyond the walls, the graveyard and the dusk.
/// Four mouths (N, E, S, W): paved passages 8 m wide, 10 m deep.
public static partial class ArenaVesper
{
    const float Rad = 29f, Lane = 10f;
    static readonly float Mouth = Rad * Mathf.Sin(8f * Mathf.Deg2Rad);   // 4.04 m: half the mouth
    static readonly Vector3[] Out = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
    static readonly string[] Compass = { "N", "E", "S", "W" };
    // Fire is yellow-orange (a red-orange on the cold dusk mixes towards lilac). Corpse-light is a cold pale bone-green,
    // never the saturated grave-green of Cold Harrow and never violet.
    static readonly Color Fire = Hex("FFA548"), Candle = Hex("FFB866"), Corpse = Hex("B8E6D6");
    // Burst floor tombs (the grave spawns): position and the slab's yaw.
    static readonly Vector3[] Graves = { At(-14f, 13f), At(15.5f, 12.5f), At(-21f, -6.5f), At(21f, 6.5f), At(-11.5f, -20f), At(12f, -19.5f) };
    static readonly float[] GraveYaw = { 12f, -18f, 84f, 98f, -8f, 20f };
    const float AisleHalf = 3.3f;
    // Keep low Synty ground cover clear of the paving at grazing camera angles.
    static readonly Vector3 GroundCoverLift = Vector3.up * 0.035f;
    static Material bankMat;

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

    // The bank of fallen masonry round the floor: an irregular lip, a crest 0.6 to 1.4 m, falling back to the ground behind;
    // gone at the mouths; never above 0.85 x the distance from the rim + 0.2 (the camera rule).
    static float BankTop(float deg) => 0.6f + 0.55f * Mathf.PerlinNoise(deg / 17f, 3.7f) + 0.3f * Mathf.PerlinNoise(deg / 5.5f, 9.1f);
    static float BankLip(float deg) => 0.2f + 1.2f * SS(0.3f, 0.8f, Mathf.PerlinNoise(deg / 13f, 5.5f));
    static float BankY(float x, float z)
    {
        float d = Edge(x, z), deg = Bearing(x, z);
        float dd = d - BankLip(deg), top = BankTop(deg);
        float prof = dd <= 0 ? 0 : top * SS(0, 2.6f, dd) - (top - 0.14f) * SS(3.5f, 8.5f, dd);
        prof *= SS(12f, 10.6f, d);
        prof = Mathf.Min(prof, d * 0.85f + 0.2f);
        float m = SS(9.5f, 15f, ToMouth(deg));
        return Mathf.Lerp(-0.06f, prof - 0.04f, m);
    }
    static float BankAt(Vector3 p) { float d = Edge(p.x, p.z); return d <= 0 || d > 12 ? 0 : Mathf.Max(0, BankY(p.x, p.z)); }

    public static void Build()
    {
        var f = new R35FieldKit("VesperAbbey", "vesper_abbey", "Vesper Abbey", "Arena", 61733, "A44");
        Directory.CreateDirectory(WorkDir);
        Materials(f);
        Ground(f);
        Rim(f);
        var trees = new List<GameObject>();
        Lanes(f, trees);
        Nave(f);
        Chancel(f);
        Corners(f, trees);
        Graveyard(f, trees);
        SeatTrees(f, trees);
        FloorLitter(f);
        Markers(f);
        Dusk(f);
        var errors = CameraRule(f);
        if (f.bm.stairSpawns.Length != 4 || f.bm.stairFeet.Length != 4 || f.bm.archerSpots.Length != 6 || f.bm.graveSpawns.Length != 6 || !f.bm.edgeSpawns.SequenceEqual(f.bm.stairSpawns))
            errors.Add("Arena marker contract incomplete");
        if (f.bm.IsRoad) errors.Add("Vesper Abbey still has a road route");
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
        f.Finish("vesper", errors, WorkDir);
    }

    // ------------------------------------------------------------------ generated materials: the masonry bank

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
        // The bank: earth and grass over fallen ashlar, broken stone showing through, moss (tiles).
        var tex = f.Paint("RubbleBank", 512, 512, (u, v) =>
        {
            float x = u * 512, z = v * 512;
            float a = Tile(x, z, 0.03f, 3), b = Tile(x, z, 0.12f, 9), g = Tile(x, z, 0.5f, 21);
            var c = Color.Lerp(Hex("3A2E22"), Hex("5C4834"), a * 0.6f + b * 0.25f + g * 0.15f);
            float stone = SS(0.52f, 0.6f, Tile(x, z, 0.09f, 61) * 0.75f + g * 0.25f);
            var st = Color.Lerp(Hex("857A64"), Hex("B3A584"), Tile(x, z, 0.7f, 13));
            st = Color.Lerp(Hex("2A221A"), st, SS(0.02f, 0.12f, Mathf.Abs(Tile(x, z, 0.25f, 77) - 0.5f)));
            c = Color.Lerp(c, st, stone);
            float grass = SS(0.48f, 0.64f, Tile(x, z, 0.05f, 40) * 0.7f + g * 0.3f);
            c = Color.Lerp(c, Color.Lerp(Hex("3A4A1E"), Hex("6A7232"), g), grass * 0.85f);
            float dry = SS(0.62f, 0.8f, Tile(x * 0.6f, z * 2.6f, 0.4f, 7)) * SS(0.45f, 0.65f, b);
            return Color.Lerp(c, Hex("8E7A4E"), dry * 0.5f);
        });
        var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex));
        ti.wrapMode = TextureWrapMode.Repeat; ti.SaveAndReimport();
        bankMat = Lit(f.key + "_RubbleBank", Color.white, 0.12f, tex: tex);
        bankMat.mainTextureScale = new Vector2(90, 5);
        bankMat.SetFloat("_EnvironmentReflections", 0); bankMat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        bankMat.SetFloat("_SpecularHighlights", 0); bankMat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        EditorUtility.SetDirty(bankMat);
    }

    // ------------------------------------------------------------------ ground: the nave's paving

    // One paving stone: coursed rows (warped so no course runs straight), varied lengths, a tone per stone.
    struct Flag { public float joint, tone, lost, wear; public int id; }
    static Flag Course(float x, float z)
    {
        float wx = x + (N(x, z, 0.045f, 11, 3) - 0.5f) * 1.6f, wz = z + (N(x, z, 0.045f, 5, 17) - 0.5f) * 1.6f;
        const float rowH = 1.05f;
        int r = Mathf.FloorToInt(wz / rowH); float fr = wz / rowH - r;
        float h = rowH * (0.8f + 0.4f * Hash01(r, 3, 1));
        float L = 0.95f + 1.25f * Hash01(r, 1, 2), off = Hash01(r, 2, 3) * L;
        float sx = (wx + off) / L; int k = Mathf.FloorToInt(sx); float fs = sx - k;
        // a stone of every few is split across its length
        bool split = Hash01(r, k, 5) > 0.72f;
        float dz = Mathf.Min(fr, 1 - fr) * rowH, dx = Mathf.Min(fs, 1 - fs) * L;
        if (split) { float sp = 0.35f + 0.3f * Hash01(k, r, 6); dx = Mathf.Min(dx, Mathf.Abs(fs - sp) * L); }
        int id = r * 977 + k * 31 + (split && fs > 0.5f ? 7 : 0);
        float cx = (k + 0.5f) * L - off, cz = (r + 0.5f) * rowH;
        return new Flag { joint = Mathf.Min(dz * (rowH / h), dx), tone = Hash01(id, 7, 11), id = id,
            lost = N(cx, cz, 0.07f, 23, 41) * 0.72f + N(cx, cz, 0.22f, 8, 2) * 0.28f + Hash01(id, 9, 4) * 0.05f,
            wear = Hash01(id, 13, 8) };
    }
    // The aisle up the middle: ledger slabs in two files, long along the nave.
    static Flag Ledger(float x, float z)
    {
        float wz = z + (N(x, z, 0.06f, 7, 7) - 0.5f) * 0.5f;
        float colW = AisleHalf; int c = x < 0 ? -1 : 1;
        float fx = (x + AisleHalf) / colW; fx -= Mathf.Floor(fx);
        float len = 2.25f; float sz = (wz + (c < 0 ? 0.9f : 0)) / len; int k = Mathf.FloorToInt(sz); float fz = sz - k;
        float dx = Mathf.Min(fx, 1 - fx) * colW, dz = Mathf.Min(fz, 1 - fz) * len;
        int id = 50000 + k * 13 + (c < 0 ? 0 : 5);
        return new Flag { joint = Mathf.Min(dx, dz), tone = Hash01(id, 7, 11), id = id, lost = Hash01(id, 3, 3) * 0.5f + N(x, z, 0.12f, 3, 5) * 0.5f, wear = Hash01(id, 13, 8) };
    }

    static Color StonePalette(float t)
    {
        // warm limestone in a narrow band (no patchwork): honey and buff, some cream, a few greyer and ochre stones
        if (t < 0.3f) return Color.Lerp(Hex("A38F6C"), Hex("AE9A76"), t / 0.3f);
        if (t < 0.62f) return Color.Lerp(Hex("B4A07C"), Hex("BCA984"), (t - 0.3f) / 0.32f);
        if (t < 0.8f) return Color.Lerp(Hex("C1AF8C"), Hex("C6B592"), (t - 0.62f) / 0.18f);
        if (t < 0.92f) return Color.Lerp(Hex("9C927E"), Hex("A69B86"), (t - 0.8f) / 0.12f);
        return Color.Lerp(Hex("AA9670"), Hex("B09A72"), (t - 0.92f) / 0.08f);
    }

    static (Color albedo, Color glow) Surface(float x, float z)
    {
        float d = Edge(x, z);
        float grit = N(x, z, 3.3f, 42, 12), fine = N(x, z, 1.1f, 17, 64), mid = N(x, z, 0.19f, 31, 77), big = N(x, z, 0.03f, 91, 3);
        bool aisle = Mathf.Abs(x) < AisleHalf && z > -27.5f && z < 26f && d < -1f;
        var fl = aisle ? Ledger(x, z) : Course(x, z);
        // Earth and grass where the paving is lost.
        var earth = Color.Lerp(Hex("3E3124"), Hex("5E4A34"), mid * 0.6f + fine * 0.4f);
        float grass = SS(0.4f, 0.62f, N(x, z, 0.21f, 18, 44) * 0.6f + fine * 0.4f);
        earth = Color.Lerp(earth, Color.Lerp(Hex("3F4C1E"), Hex("6C7434"), grit * 0.6f + fine * 0.4f), grass * 0.85f);
        earth = Color.Lerp(earth, Hex("8C7A4C"), SS(0.66f, 0.8f, N(x * 2.4f, z * 0.8f, 0.9f, 9, 3)) * (1 - grass) * 0.5f);   // dry stalks
        float frag = CellEdge(x, z, 0.34f, 71, out float fragTone);                                                              // broken stone in the earth
        float fragOn = SS(0.55f, 0.75f, N(x, z, 0.6f, 4, 9) * 0.7f + grit * 0.3f) * SS(0.01f, 0.04f, frag);
        earth = Color.Lerp(earth, Color.Lerp(Hex("6F6452"), Hex("A89878"), fragTone), fragOn * 0.85f);
        // How much of the paving is gone: more near the rim and outside, little in the middle.
        float ruin = 0.6f - 0.12f * SS(-6f, 4f, d) - 0.22f * SS(0f, 14f, d) + (big - 0.5f) * 0.08f;
        if (aisle) ruin += 0.12f;
        float lost = SS(ruin - 0.015f, ruin + 0.015f, fl.lost);
        // The stone: tone per stone, worn faces, dirt and moss at the joints, lichen, cracks.
        var st = StonePalette(fl.tone);
        if (aisle) st = Color.Lerp(Hex("857664"), Hex("968672"), fl.tone);                                                    // the ledgers: a darker, cooler stone
        st *= 0.9f + 0.2f * N(x, z, 0.7f, fl.id * 0.13f, 3);
        st = Color.Lerp(st, st * 1.12f, SS(0.55f, 0.8f, N(x, z, 2.2f, 5, fl.id * 0.07f)) * 0.6f);                                  // pale worn patches
        st = Color.Lerp(st, Hex("5C5244"), SS(0.62f, 0.82f, N(x, z, 1.4f, 66, 12)) * 0.35f);                                       // grime
        float lichen = SS(0.74f, 0.8f, N(x, z, 1.8f, 12, 70)) * SS(0.55f, 0.75f, fl.wear);
        st = Color.Lerp(st, Color.Lerp(Hex("A89C62"), Hex("96A070"), grit), lichen * 0.45f);
        // straight broken cracks (a coarse cell net) in the worn stones only
        float crackE = CellEdge(x + 0.2f * fine, z, 1.5f, 97, out _);
        float crack = SS(0.016f, 0.004f, crackE) * SS(0.62f, 0.7f, fl.wear) * SS(0.45f, 0.6f, N(x, z, 0.5f, 7, 31));
        // ledgers: a worn border cut round each slab
        if (aisle) st = Color.Lerp(st, st * 0.78f, SS(0.16f, 0.18f, fl.joint) * SS(0.24f, 0.22f, fl.joint) * SS(0.3f, 0.6f, N(x, z, 1.6f, 4, 4) + 0.3f));
        float jw = 0.012f + 0.014f * N(x, z, 0.9f, 2, 2) + 0.02f * SS(0.7f, 0.95f, fl.wear);
        float inJoint = SS(jw + 0.018f, jw, fl.joint);
        st *= Mathf.Lerp(0.86f, 1f, SS(0f, 0.12f, fl.joint));                                                                      // dirt at the edges
        var jointCol = Color.Lerp(st * 0.48f, Hex("4E5C28"), SS(0.42f, 0.62f, N(x, z, 0.5f, 31, 9)) * 0.85f);                     // moss in the joints
        jointCol = Color.Lerp(jointCol, Hex("6A7232"), SS(0.65f, 0.8f, N(x, z, 0.3f, 3, 61)) * SS(0.5f, 0.8f, fine) * 0.8f);       // grass in the joints
        var paved = Color.Lerp(st, jointCol, inJoint);
        paved = Color.Lerp(paved, st * 0.5f, crack * 0.75f);
        // Moss creeping over the stones near lost patches and the rim.
        float creep = SS(0.6f, 0.75f, N(x, z, 0.4f, 52, 18) * 0.6f + fine * 0.4f) * (0.35f + 0.65f * SS(-8f, 0f, d) + 0.5f * SS(ruin - 0.12f, ruin, fl.lost));
        paved = Color.Lerp(paved, Color.Lerp(Hex("45561F"), Hex("66702E"), grit), Mathf.Clamp01(creep) * 0.55f);
        var c = Color.Lerp(paved, earth, lost);
        // A broken lip where paving meets the earth.
        c = Color.Lerp(c, Hex("2E261C"), SS(0.03f, 0.0f, Mathf.Abs(fl.lost - ruin)) * 0.5f);
        // Damp: darker, slightly cooler stains in broad patches; warm dust drifted at the walls.
        c = Color.Lerp(c, c * Hex("C4C8C6"), SS(0.62f, 0.8f, N(x, z, 0.12f, 72, 40)) * 0.45f);
        c = Color.Lerp(c, Hex("9C8662"), SS(-6f, -1f, d) * SS(0.55f, 0.7f, N(x, z, 0.25f, 14, 33)) * 0.3f);
        // Fallen leaves: small warm specks in drifts.
        float leaves = SS(0.84f, 0.9f, N(x, z, 5.1f, 8, 88)) * SS(0.55f, 0.75f, N(x, z, 0.16f, 63, 7));
        c = Color.Lerp(c, Color.Lerp(Hex("7A4A22"), Hex("A0702E"), fine), leaves * 0.8f);
        // Bone fragments scattered in a few patches.
        float bones = SS(0.82f, 0.9f, N(x, z, 2.2f, 3, 81)) * SS(0.64f, 0.78f, N(x, z, 0.13f, 17, 6));
        c = Color.Lerp(c, Hex("DDD5BE"), bones * 0.75f);
        // Burst floor tombs: the ledger cracked and shoved aside, a black pit, bone, corpse-light in the dark.
        var g = Color.black;
        for (int i = 0; i < Graves.Length; i++)
        {
            var s = Graves[i];
            float dxw = x - s.x, dzw = z - s.z;
            if (dxw * dxw + dzw * dzw > 16f) continue;
            float yaw = GraveYaw[i] * Mathf.Deg2Rad, cs = Mathf.Cos(yaw), sn = Mathf.Sin(yaw);
            float lx = dxw * cs - dzw * sn, lz = dxw * sn + dzw * cs;
            float wob = (N(x, z, 1.4f, s.x, s.z) - 0.5f) * 0.18f;
            float box = Mathf.Max(Mathf.Abs(lx) - 0.62f, Mathf.Abs(lz) - 1.12f) + wob;                 // the pit
            // the lid, shoved off to one side and broken in two
            float lidX = lx - 1.05f, lidZ = lz + 0.35f;
            float lid = Mathf.Max(Mathf.Abs(lidX) - 0.55f, Mathf.Abs(lidZ) - 1.0f);
            float lidCrack = SS(0.03f, 0f, Mathf.Abs(lidZ + 0.25f * lidX - 0.1f + (grit - 0.5f) * 0.1f));
            var ring = Color.Lerp(Hex("4A3A2A"), Hex("6A5A44"), grit);                                                    // spilled earth and grit
            c = Color.Lerp(c, ring, SS(0.9f, 0.25f, box) * SS(0.35f, 0.6f, N(x, z, 1.9f, 8, 1) * 0.6f + grit * 0.4f) * 0.75f);
            var lidCol = Color.Lerp(Hex("8A8474"), Hex("A29A86"), fine);
            lidCol = Color.Lerp(lidCol, Hex("2A241C"), lidCrack * 0.9f);
            lidCol *= Mathf.Lerp(0.7f, 1f, SS(-0.02f, -0.12f, lid));
            c = Color.Lerp(c, lidCol, SS(0.02f, -0.02f, lid) * SS(-0.15f, 0.05f, box));
            var pit = Color.Lerp(Hex("0E0C0A"), Hex("1E1A15"), fine);
            float bone = SS(0.8f, 0.9f, N(x, z, 2.8f, s.z, 4)) * SS(0.05f, -0.25f, box);
            pit = Color.Lerp(pit, Hex("DCD4BC"), bone * 0.9f);
            c = Color.Lerp(c, pit, SS(0.04f, -0.04f, box));
            float glow = SS(0.0f, -0.4f, box) * SS(0.4f, 0.75f, N(x, z, 2.1f, 3, 9) * 0.6f + grit * 0.4f) * 0.45f * (1 - bone);
            if (glow > g.maxColorComponent) g = Corpse * glow;
        }
        // Outside the rim: the paving thins into the abbey's grass; the passages keep their stones.
        if (d > -0.5f)
        {
            float lane = LaneF(x, z);
            var turf = Color.Lerp(Hex("34401C"), Hex("566228"), N(x, z, 0.07f, 3, 3) * 0.6f + fine * 0.4f);
            turf = Color.Lerp(turf, Hex("7E7244"), SS(0.6f, 0.78f, N(x, z, 0.2f, 44, 4)) * 0.5f);
            turf = Color.Lerp(turf, Hex("4A3A28"), SS(0.66f, 0.8f, N(x, z, 0.09f, 12, 90)) * 0.6f);
            float keep = Mathf.Max(lane * 0.95f, SS(18f, 4f, d) * (1 - lost) * 0.9f);
            var outside = Color.Lerp(turf, c, keep);
            c = Color.Lerp(c, outside, SS(-0.5f, 3f, d + (grit - 0.5f) * 1.2f));
            g *= 1 - SS(0, 1.5f, d);
        }
        return (c, g);
    }

    // The far grounds: grass, earth paths and dry stalks (cheaper than the floor's sampler).
    static Color Grounds(float x, float z)
    {
        float d = Edge(x, z);
        if (d < 20f) return Surface(x, z).albedo;
        float fine = N(x, z, 1.1f, 17, 64);
        var turf = Color.Lerp(Hex("2C3618"), Hex("56622A"), N(x, z, 0.05f, 3, 3) * 0.6f + fine * 0.4f);
        turf = Color.Lerp(turf, Hex("8A7A48"), SS(0.52f, 0.72f, N(x, z, 0.11f, 44, 4)) * 0.7f);
        turf = Color.Lerp(turf, Hex("232A14"), SS(0.6f, 0.75f, N(x, z, 0.4f, 9, 19)) * 0.5f);
        turf = Color.Lerp(turf, Hex("463626"), SS(0.66f, 0.8f, N(x, z, 0.07f, 12, 90)) * 0.6f);
        var near = Surface(Mathf.Clamp(x, -60, 60), Mathf.Clamp(z, -60, 60)).albedo;
        return Color.Lerp(near, turf, SS(20f, 26f, d));
    }

    static void Ground(R35FieldKit f)
    {
        const float S = 80f;
        var court = f.Grid("Floor", 80, 80, (u, v) => At((u - 0.5f) * S, (v - 0.5f) * S, 0));
        var floor = f.PaintFloor(court, new Vector2(S, S), "FloorPaving", "FloorCorpseLight", 4096, 4096, (u, v) => Surface((u - 0.5f) * S, (v - 0.5f) * S), "Floor");
        const float A = 260f;
        var apron = f.Grid("Grounds", 120, 120, (u, v) => At((u - 0.5f) * A, (v - 0.5f) * A, -0.03f));
        var land = f.PaintFloor(apron, new Vector2(A, A), "GroundsAlbedo", null, 2048, 2048, (u, v) => (Grounds((u - 0.5f) * A, (v - 0.5f) * A), Color.black), "Grounds");
        // A faint sheen on the worn stone in the low sun (specular only: sky reflections stay off, they turn stone lilac).
        floor.SetFloat("_Smoothness", 0.22f);
        floor.SetFloat("_SpecularHighlights", 1); floor.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
        foreach (var m in new[] { floor, land })
        {
            m.SetFloat("_DetailAlbedoMapScale", 0.6f);
            m.SetFloat("_DetailNormalMapScale", 0.5f);
            EditorUtility.SetDirty(m);
        }
        var visuals = f.ground.Cast<Transform>().Where(t => t.name == "GroundVisual").ToArray();
        visuals[1].name = "Abbey grounds";
        f.GroundBox(Vector3.zero, At(100, 100, 2));
        f.notes.Add("Ground: 80 m floor at 4096 px, 260 m grounds at 2048 px, ground box 100 m.");
    }

    // ------------------------------------------------------------------ the rim: blockers, the masonry bank, its dressing

    static void Bank(R35FieldKit f)
    {
        var mesh = f.Grid("RubbleBankMesh", 360, 18, (u, v) =>
        {
            float deg = u * 360f, d = 0.2f + v * 11.8f;
            float r = Rad + d + (Mathf.PerlinNoise(u * 40f, 1.3f) - 0.5f) * 0.4f * SS(0.5f, 2f, d);
            var p = Polar(deg, r);
            p.y = BankY(p.x, p.z);
            return p;
        });
        var go = f.MeshObject("Rubble bank", f.props, mesh, bankMat);
        go.isStatic = true;
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
    }

    static readonly string[] Rubble = { FEnv + "SM_Env_Rubble_Pile_01", FEnv + "SM_Env_Rubble_Pile_02", FEnv + "SM_Env_Rubble_Pile_03", FEnv + "SM_Env_Rubble_Brick_01", FEnv + "SM_Env_Rubble_Brick_02", FEnv + "SM_Env_Rubble_Brick_03", FEnv + "SM_Env_Rubble_Brick_04" };
    // No Wall_Ruin_01-04, Wall_Ruin_End_01/03 or Wall_Door_Ruin_02: their Stucco_Brown_02 face reads as an orange-red slab at dusk (pass 2).
    static readonly string[] Stumps = { Bld + "SM_Bld_Ruin_04", Bld + "SM_Bld_Ruin_05", Bld + "SM_Bld_Wall_Ruin_End_02", Bld + "SM_Bld_Wall_Ruin_End_04", Bld + "SM_Bld_Ruin_03" };
    static readonly string[] Stones = { Props + "SM_Prop_Tomb_Stone_01", Props + "SM_Prop_Tomb_Stone_02", Props + "SM_Prop_Tomb_Stone_03", Props + "SM_Prop_Tomb_Stone_04", Props + "SM_Prop_Tomb_Stone_05", Props + "SM_Prop_Tomb_Stone_06", Props + "SM_Prop_Tomb_Stone_Basic_01", Props + "SM_Prop_Tomb_Stone_Basic_02", FProps + "SM_Prop_Grave_01" };
    static readonly string[] BonePiles = { Props + "SM_Prop_Bone_Pile_01", Props + "SM_Prop_Bone_Pile_02", Props + "SM_Prop_Skull_Pile_01", Props + "SM_Prop_Skull_Pile_02", Props + "SM_Prop_Skull_Pile_03", FProps + "SM_Prop_Bone_Pile_01", FProps + "SM_Prop_Skull_Pile_01", FProps + "SM_Prop_Skull_Pile_02", FEnv + "SM_Env_Bones_01", FEnv + "SM_Env_Bones_04", FEnv + "SM_Env_Bones_06" };
    static readonly string[] Greens = { GENV + "SM_Gen_Env_Grass_Tall_01", GENV + "SM_Gen_Env_Grass_Tall_02", GENV + "SM_Gen_Env_Grass_Tall_03", GENV + "SM_Gen_Env_Fern_01", GENV + "SM_Gen_Env_Fern_02", GENV + "SM_Gen_Env_Fern_03", Env + "SM_Env_Plant_Fern_01", Env + "SM_Env_Plant_Fern_02", Env + "SM_Env_Plant_Grass_Patch_01" };
    static readonly string[] Bushes = { GENV + "SM_Gen_Env_Bush_01", GENV + "SM_Gen_Env_Bush_02", GENV + "SM_Gen_Env_Bush_03", GENV + "SM_Gen_Env_Bush_04", FEnv + "SM_Env_Bush_Dead_01", FEnv + "SM_Env_Bush_Dead_02", FEnv + "SM_Env_Bush_Dead_03" };
    // GEN ivy blocks render as solid orange slabs in this light (pass 1): only draped ivy and moss.
    static readonly string[] IvyKinds = { GENV + "SM_Gen_Env_Ivy_Draped_01", GENV + "SM_Gen_Env_Ivy_Draped_02", GENV + "SM_Gen_Env_Ivy_Draped_03" };
    static readonly string[] DeadTrees = { Env + "SM_Env_Tree_Dead_01", Env + "SM_Env_Tree_Dead_02", Env + "SM_Env_Tree_Dead_03", Env + "SM_Env_Tree_Dead_04", FEnv + "SM_Env_Tree_Dead_01", FEnv + "SM_Env_Tree_Dead_02", GENV + "SM_Gen_Env_Tree_Dead_01", GENV + "SM_Gen_Env_Tree_Dead_02", GENV + "SM_Gen_Env_Tree_Dead_03", DRE + "SM_Env_Tree_Dead_01", DRE + "SM_Env_Tree_Dead_02" };
    static readonly string[] Effigies = { Props + "SM_Prop_Statue_People_01", Props + "SM_Prop_Statue_People_02", Props + "SM_Prop_Statue_People_03", Props + "SM_Prop_Statue_People_Damaged_01", Props + "SM_Prop_Statue_People_Damaged_02", FProps + "SM_Prop_Statue_01_Damaged_01", FProps + "SM_Prop_Statue_03_Damaged_01", FProps + "SM_Prop_Statue_04_Damaged_01" };
    // Fallen column lengths. Not Dungeon Realms' broken pillars: their red-banded atlas turns into orange-red blocks when laid down (pass 3).
    static readonly string[] Drums = { Bld + "SM_Bld_Pillar_01", Bld + "SM_Bld_Pillar_05", Bld + "SM_Bld_Pillar_03" };

    // A leaning piece: placed, then tipped about its foot.
    static void Lean(GameObject go, float maxDeg)
    {
        if (!go) return;
        var b = BoundsOf(go);
        var foot = new Vector3(b.center.x, b.min.y, b.center.z);
        go.transform.RotateAround(foot, Vector3.right, R(-maxDeg, maxDeg));
        go.transform.RotateAround(foot, Vector3.forward, R(-maxDeg, maxDeg));
        Push(go);   // a tilt widens the footprint toward the floor: keep the camera rule
    }

    // A fallen piece: laid on its side.
    static GameObject Fallen(R35FieldKit f, string path, Transform group, Vector3 at, float yaw, float length, bool shadow = true)
    {
        var go = f.Prop(path, group, at, 0, length, shadow);
        if (!go) return null;
        var b = BoundsOf(go);
        go.transform.RotateAround(b.center, Vector3.forward, 90 + R(-6, 6));
        go.transform.RotateAround(b.center, Vector3.up, yaw);
        b = BoundsOf(go);
        go.transform.position += new Vector3(at.x - b.center.x, at.y - b.min.y - 0.08f, at.z - b.center.z);
        Slope(go);
        return go;
    }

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
        // On the bank: fallen masonry, column drums, toppled effigies, bone, ivy and grass, broken headstones, candles.
        for (float deg = 0; deg < 360; deg += R(1.0f, 1.9f))
        {
            if (ToMouth(deg) < 12.5f) continue;
            float roll = R(0, 1);
            bool setPiece = ToCorner(deg) < 10f;
            if (setPiece && roll > 0.5f) continue;
            if (roll < 0.2f)
                P(f, Pick(Rubble), rim, Polar(deg + R(-0.6f, 0.6f), Rad + R(1.0f, 4.5f)), R(0, 360), R(0.4f, 1.3f));
            else if (roll < 0.3f)
                P(f, Pick(Greens), rim, Polar(deg, Rad + R(0.8f, 4.0f)) + GroundCoverLift, R(0, 360), R(0.5f, 1.3f), false);
            else if (roll < 0.38f)
                Lean(P(f, Pick(Stumps), rim, Polar(deg, Rad + R(2.0f, 5f), -R(0.05f, 0.25f)), deg + 180 + R(-40, 40), R(1.0f, 2.6f)), 6);
            else if (roll < 0.45f)
                Fallen(f, Pick(Drums), rim, Polar(deg, Rad + R(1.6f, 4f)), deg + 90 + R(-35, 35), R(1.2f, 2.4f));
            else if (roll < 0.52f)
                P(f, Pick(BonePiles), rim, Polar(deg, Rad + R(0.9f, 3.0f)), R(0, 360), R(0.25f, 0.6f), false);
            else if (roll < 0.6f)
                P(f, Pick(Bushes), rim, Polar(deg, Rad + R(2.0f, 5f)), R(0, 360), R(0.9f, 1.9f), false);
            else if (roll < 0.66f)
                P(f, Pick(Env + "SM_Env_Moss_02", Env + "SM_Env_Moss_04", SWE + "SM_Env_MossMound_01", SWE + "SM_Env_MossMound_02"), rim, Polar(deg, Rad + R(1.2f, 3.5f)) + GroundCoverLift, R(0, 360), R(0.2f, 0.5f), false);
            else if (roll < 0.72f)
                Lean(P(f, Pick(Stones), rim, Polar(deg, Rad + R(1.5f, 4f), -R(0.08f, 0.3f)), deg + 180 + R(-35, 35), R(0.8f, 1.3f)), 14);
            else if (roll < 0.77f)
                Fallen(f, Pick(Effigies), rim, Polar(deg, Rad + R(2.2f, 4.5f)), deg + 90 + R(-30, 30), R(1.6f, 2.1f));
            else if (roll < 0.82f)
                P(f, Pick(Props + "SM_Prop_Body_Skeleton_01", Props + "SM_Prop_Body_Skeleton_02", Props + "SM_Prop_Body_Skeleton_03", FProps + "SM_Prop_Coffin_01_Damaged_01", FProps + "SM_Prop_Coffin_01"), rim, Polar(deg, Rad + R(1.2f, 2.8f)), R(0, 360), R(0.35f, 0.6f), false);
            else if (roll < 0.87f)
                P(f, Pick(Env + "SM_Env_Moss_01", Env + "SM_Env_Moss_02", Env + "SM_Env_Moss_03", Env + "SM_Env_Moss_04", Env + "SM_Env_Moss_05"), rim, Polar(deg, Rad + R(0.5f, 3f)) + GroundCoverLift, R(0, 360), R(0.15f, 0.35f), false);
            else if (roll < 0.91f)
                P(f, Pick(GENV + "SM_Gen_Env_Leaves_Pile_01", GENV + "SM_Gen_Env_Leaves_Pile_02"), rim, Polar(deg, Rad + R(0.4f, 2.5f)), R(0, 360), R(0.15f, 0.3f), false);
        }
        // Candles and braziers round the bank: warm pools on the pale stone. Kinds alternate so neighbours differ.
        int li = 0;
        foreach (float bearing in new[] { 24f, 64f, 116f, 157f, 203f, 246f, 294f, 337f })
        {
            float deg = bearing + R(-4, 4);
            var p = Polar(deg, Rad + R(1.3f, 2.4f));
            switch (li++ % 3)
            {
                case 0: Brazier(f, rim, p, R(1.4f, 1.7f), 11f, 9f); break;
                case 1: CandleStand(f, rim, p, deg, 1.6f); break;
                default: CandleCluster(f, rim, p, 5, 0.9f, 7f, 4f); break;
            }
        }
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
    // The camera rule (CameraRule below) with a 5 cm margin: low pieces may stand anywhere.
    static bool Ok(Bounds b) { float n = Near(b); return b.max.y <= 0.5f || n > 0 && (n >= 15 || b.max.y <= Mathf.Max(0.6f, n * 1.1f) + 0.25f); }
    static float Near(Bounds b) => Edge(Mathf.Clamp(0, b.min.x, b.max.x), Mathf.Clamp(0, b.min.z, b.max.z));
    static float Lift(Vector3 c) { float bank = BankAt(c); return bank > 0.05f ? bank - 0.12f : 0; }

    // Walk a piece outward until its top clears the camera rule, riding the bank's height as it goes.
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

    // A brazier with its fire and a warm pool of light.
    static GameObject Brazier(R35FieldKit f, Transform group, Vector3 p, float height, float range, float power)
    {
        var go = P(f, FProps + Pick("SM_Prop_Brazier_03", "SM_Prop_Brazier_02"), group, p, R(0, 360), height);
        if (!go) return null;
        var b = BoundsOf(go);
        var top = new Vector3(b.center.x, b.max.y - 0.08f, b.center.z);
        Flame(f, PFX + "FX_Fire_Small_02", top, 0.42f, Fire);
        var o = new Vector3(top.x, 0, top.z);
        PointLight(f.lights, "Brazier", top + Vector3.up * 0.5f - (o.sqrMagnitude > 1 ? o.normalized : Vector3.zero) * 1.0f, Fire, range, power);
        return go;
    }

    // A tall iron candle stand: flames on its cups, a soft light.
    static GameObject CandleStand(R35FieldKit f, Transform group, Vector3 p, float yaw, float height)
    {
        var go = P(f, Props + Pick("SM_Prop_Candelabra_01", "SM_Prop_Candelabra_02", "SM_Prop_Candelabra_03"), group, p, yaw + R(0, 360), height);
        if (!go) return null;
        var b = BoundsOf(go);
        var top = new Vector3(b.center.x, b.max.y - 0.04f, b.center.z);
        Flame(f, Fx + "FX_Candle_Flame_01", top, 1.1f, Fire);
        var o = new Vector3(top.x, 0, top.z);
        PointLight(f.lights, "Candle stand", top + Vector3.up * 0.3f - (o.sqrMagnitude > 1 ? o.normalized : Vector3.zero) * 0.8f, Candle, 8f, 5f);
        return go;
    }

    // A cluster of candles on the ground or a ledge: varied stubs, a few lit, one light.
    static void CandleCluster(R35FieldKit f, Transform group, Vector3 p, int count, float spread, float range, float power, bool light = true)
    {
        string[] kinds = { "SM_Prop_Candle_01", "SM_Prop_Candle_02", "SM_Prop_Candle_03", "SM_Prop_Candle_04", "SM_Prop_Candle_05", "SM_Prop_Candle_06", "SM_Prop_Candle_07", "SM_Prop_Candle_08", "SM_Prop_Candle_09", "SM_Prop_Candle_Drip_01", "SM_Prop_Candle_Drip_02" };
        float y = p.y;
        for (int k = 0; k < count; k++)
        {
            var at = p + new Vector3(R(-spread, spread), 0, R(-spread, spread)) * 0.6f;
            at.y = Mathf.Max(y, BankAt(at) - 0.1f);
            var c = f.Prop(Props + Pick(kinds), group, at, R(0, 360), R(0.12f, 0.34f), false);
            if (!c || R(0, 1) < 0.25f) continue;
            var cb = BoundsOf(c);
            Flame(f, Fx + "FX_Candle_Flame_01", new Vector3(cb.center.x, cb.max.y - 0.02f, cb.center.z), R(0.6f, 0.9f), Fire);
        }
        if (light) PointLight(f.lights, "Candles", p + Vector3.up * 0.7f, Candle, range, power);
    }

    // ------------------------------------------------------------------ the four passages (portal mouths)

    static void Lanes(R35FieldKit f, List<GameObject> trees)
    {
        for (int i = 0; i < 4; i++)
        {
            var dir = Out[i];
            var side = Vector3.Cross(Vector3.up, dir);
            var t = Group(f.architecture, "Passage " + Compass[i]);
            float start = Rad * Mathf.Cos(8f * Mathf.Deg2Rad);
            foreach (int hand in new[] { -1, 1 })
                f.Wall($"Lane_{Compass[i]}_{(hand < 0 ? "L" : "R")}", dir * start + side * (hand * (Mouth + 0.4f)), dir * (Rad + Lane) + side * (hand * (Mouth + 0.4f)), 0.8f, 2.2f);
            f.Wall($"Lane_{Compass[i]}_End", dir * (Rad + Lane) - side * (Mouth + 0.8f), dir * (Rad + Lane) + side * (Mouth + 0.8f), 0.8f, 2.2f);
            float laneYaw = Quaternion.LookRotation(dir).eulerAngles.y;
            // The passage's sides: broken wall stubs, rubble, grass and a drum or two.
            foreach (int hand in new[] { -1, 1 })
                for (float s = 1.0f; s < Lane + 4; s += R(1.5f, 2.4f))
                {
                    var p = dir * (Rad + s) + side * (hand * (Mouth + R(1.2f, 2.2f)));
                    float roll = R(0, 1);
                    if (roll < 0.3f) P(f, Pick(Rubble), t, p, R(0, 360), R(0.4f, Mathf.Min(0.6f + s * 0.12f, 1.4f)));
                    else if (roll < 0.55f) Lean(P(f, Pick(Stumps), t, p + side * hand * R(0.3f, 1.2f), laneYaw + R(-20, 20), Mathf.Min(0.8f + s * 0.22f, 3.2f)), 5);
                    else if (roll < 0.8f) P(f, Pick(Greens), t, p + GroundCoverLift, R(0, 360), R(0.5f, 1.2f), false);
                    else Fallen(f, Pick(Drums), t, p + side * hand * 0.6f, laneYaw + R(-25, 25), R(1.2f, 2.0f));
                }
            // Braziers at the mouth: the warm key of each passage.
            foreach (int hand in new[] { -1, 1 })
                Brazier(f, t, dir * (Rad + 2.2f) + side * (hand * (Mouth + 1.6f)), 1.5f, 11f, 9f);
            // Past the end of the south, east and west passages: a gateway of the old abbey, a dead tree, the graves beyond.
            if (i != 0)
            {
                var end = dir * (Rad + Lane + 3.5f);
                var arch = f.Prop(Pick(FEnv + "SM_Env_Ruin_03", FEnv + "SM_Env_Ruin_04", FEnv + "SM_Env_Ruin_05"), t, end, laneYaw + 90 + R(-4, 4), R(8.5f, 10f));
                if (arch) Push(arch);
                CandleCluster(f, t, end - dir * 1.5f + side * R(-1.5f, 1.5f), 6, 1.0f, 8f, 4f);
                trees.Add(P(f, Pick(DeadTrees), t, end + dir * 6f + side * R(-6, 6), R(0, 360), R(7f, 10f), false));
            }
        }
    }

    // ------------------------------------------------------------------ the nave: walls, buttresses, column stumps

    static void Nave(R35FieldKit f)
    {
        var g = Group(f.architecture, "Nave walls");
        string[] walls = { Bld + "SM_Bld_Wall_Window_Tall_02", Bld + "SM_Bld_Wall_Window_Tall_01", Bld + "SM_Bld_Wall_Window_Tall_03", Bld + "SM_Bld_Wall_Ruin_06", Bld + "SM_Bld_Wall_Ruin_07", Bld + "SM_Bld_Wall_Ruin_05", Bld + "SM_Bld_Wall_Door_Ruin_01", FEnv + "SM_Env_Ruin_01", FEnv + "SM_Env_Ruin_02" };
        int wi = 0;
        // Bays between the mouths and the corners: a wall (window or broken), a buttress between bays, column stumps in front.
        for (int q = 0; q < 4; q++)
            foreach (float local in new[] { 17f, 29f, 61f, 73f })
            {
                float deg = q * 90 + local + R(-2.5f, 2.5f);
                float r = Rad + R(9.5f, 11.5f);
                string w = walls[(wi++ * 4 + q) % walls.Length];
                var wall = f.Prop(w, g, Polar(deg, r), deg + 180 + R(-5, 5), w.Contains("Window") ? R(8f, 9.5f) : R(5.5f, 8.5f));
                if (wall) { Lean(wall, 1.5f); Ivy(f, g, wall, R(0, 1) < 0.6f); }
                var bt = f.Prop(Pick(Bld + "SM_Bld_Buttress_Pillar_01", Bld + "SM_Bld_Buttress_Pillar_02", Bld + "SM_Bld_Buttress_Pillar_03"), g, Polar(deg + 6.2f, r + 0.6f), deg + 180, R(7.5f, 9.5f));
                if (bt) Push(bt);
                // the arcade: a column stump in front of the bay
                var col = f.Prop(Pick(Bld + "SM_Bld_Pillar_01", Bld + "SM_Bld_Pillar_03", Bld + "SM_Bld_Pillar_05", Bld + "SM_Bld_Ruin_04", Bld + "SM_Bld_Ruin_05"), g, Polar(deg - 4f, Rad + R(4.5f, 6f)), R(0, 360), R(2.5f, 5.5f));
                if (col) { Slope(col); if (R(0, 1) < 0.5f) Ivy(f, g, col, false); }
                // broken tracery and rubble at the wall's foot
                P(f, Pick(Rubble), g, Polar(deg + R(-3, 3), r - R(1.2f, 2.2f)), R(0, 360), R(0.6f, 1.5f));
                if (R(0, 1) < 0.5f) P(f, Pick(Bushes), g, Polar(deg + R(-4, 4), r - R(1.5f, 3f)), R(0, 360), R(1.0f, 2.0f), false);
                if (R(0, 1) < 0.35f) CandleCluster(f, g, Polar(deg + R(-2, 2), r - 1.4f, 0), 5, 0.8f, 7f, 3.5f);
            }
        // An outer wall line behind the corners, so the abbey closes round the yard.
        for (float deg = 5; deg < 360; deg += R(9f, 13f))
        {
            if (ToMouth(deg) < 9f) continue;
            float r = Rad + R(21f, 25f);
            var w = f.Prop(Pick(Bld + "SM_Bld_Ruin_01", Bld + "SM_Bld_Ruin_02", Bld + "SM_Bld_Wall_Ruin_06", Bld + "SM_Bld_Wall_Ruin_07", FEnv + "SM_Env_Ruin_01", FEnv + "SM_Env_Ruin_02", DRB + "SM_Bld_Ruin_Wall_Broken_01"), g, Polar(deg, r), deg + 180 + R(-8, 8), R(4f, 8f));
            if (w) Lean(w, 2f);
        }
        // Light through the window walls: a warm wash at the foot of a few bays.
        foreach (float deg in new[] { 22f, 158f, 205f, 338f })
            PointLight(f.lights, "Bay glow", Polar(deg, Rad + 7f, 2.5f), Candle, 12f, 3.5f, false);
    }

    // Ivy and moss on a piece of masonry.
    static void Ivy(R35FieldKit f, Transform g, GameObject on, bool draped)
    {
        var b = BoundsOf(on);
        var c = new Vector3(b.center.x, 0, b.center.z);
        var inward = c.sqrMagnitude > 0.01f ? -c.normalized : Vector3.back;
        var at = new Vector3(b.center.x, b.min.y + b.size.y * R(0.45f, 0.8f), b.center.z) + inward * (Mathf.Min(b.extents.x, b.extents.z) + 0.05f);
        var go = Put(draped ? Pick(GENV + "SM_Gen_Env_Ivy_Draped_01", GENV + "SM_Gen_Env_Ivy_Draped_02", GENV + "SM_Gen_Env_Ivy_Draped_03", Env + "SM_Env_Vine_Draped_01", Env + "SM_Env_Vine_Draped_02") : Pick(IvyKinds), g, at, Quaternion.LookRotation(-inward).eulerAngles.y + R(-15, 15), 1, false);
        if (go) { FitHeight(go, Mathf.Min(b.size.y * R(0.35f, 0.6f), 4.5f)); Push(go); }
        var foot = new Vector3(b.center.x, b.min.y, b.center.z) + inward * (Mathf.Min(b.extents.x, b.extents.z) + 0.4f);
        P(f, Pick(Greens), g, foot + GroundCoverLift, R(0, 360), R(0.6f, 1.2f), false);
    }

    // ------------------------------------------------------------------ north: the chancel, the altar, the rose wall

    static void Chancel(R35FieldKit f)
    {
        var g = Group(f.architecture, "Chancel");
        float zc = Rad + Lane + 7f;   // 46 m
        // the choir steps up to the altar
        var steps = f.Prop(Bld + "SM_Bld_Stairs_Stage_01", g, At(0, zc - 2.5f), 180, 1.0f);
        if (steps) { var sb = BoundsOf(steps); if (sb.size.x < 6f) { steps.transform.localScale *= 6.5f / Mathf.Max(sb.size.x, 0.1f); FitHeight(steps, 1.0f); } }
        var altar = f.Prop(Props + "SM_Prop_Altar_Table_01", g, At(0, zc + 1.2f, 1.0f), 180, 1.3f);
        if (altar)
        {
            var ab = BoundsOf(altar);
            CandleCluster(f, g, new Vector3(ab.center.x - 0.6f, ab.max.y, ab.center.z), 6, 0.6f, 12f, 9f);
            CandleCluster(f, g, new Vector3(ab.center.x + 0.7f, ab.max.y, ab.center.z), 5, 0.5f, 0, 0, false);
        }
        foreach (int s in new[] { -1, 1 })
        {
            CandleStand(f, g, At(s * 3.2f, zc - 0.4f, 1.0f), 180, 2.6f);
            CandleStand(f, g, At(s * 5.6f, zc - 3.6f), 180, 2.2f);
            var eff = f.Prop(Pick(Effigies), g, At(s * 7.5f, zc + 2.5f), 180 + s * 20, R(3.2f, 3.8f));
            if (eff) Push(eff);
        }
        // the fallen chandelier, broken on the choir floor
        var ch = f.Prop(Props + "SM_Prop_Chandelier_01_Damaged_01", g, At(3.5f, zc - 6.5f), R(0, 360), 0.9f);
        if (ch) Lean(ch, 12);
        // the broken rose wall behind the altar, flanked by broken arches and buttresses
        var rose = f.Prop(Bld + "SM_Bld_Wall_Window_Huge_01", g, At(0, zc + 7f), 180, 15f);
        if (rose)
        {
            var rb = BoundsOf(rose);
            PointLight(f.lights, "Rose light", new Vector3(0, rb.center.y, rb.max.z + 2.5f), Hex("FFB062"), 18f, 6f, false);
            PointLight(f.lights, "Altar wash", At(0, zc - 3f, 3.2f), Candle, 14f, 5f);
        }
        foreach (int s in new[] { -1, 1 })
        {
            var a = f.Prop(Pick(FEnv + "SM_Env_Ruin_03", FEnv + "SM_Env_Ruin_04", FEnv + "SM_Env_Ruin_05"), g, At(s * 12.5f, zc + 4f), 90 + s * 12, R(10f, 12f));
            if (a) Ivy(f, g, a, true);
            f.Prop(Bld + "SM_Bld_Buttress_Pillar_01", g, At(s * 8.2f, zc + 6.6f), 180, 13f);
            f.Prop(Pick(Bld + "SM_Bld_Wall_Window_Tall_02", Bld + "SM_Bld_Wall_Window_Tall_03"), g, At(s * 17.5f, zc - 1f), 180 - s * 70, 10f);
            P(f, Pick(Rubble), g, At(s * R(5, 9), zc + R(-2, 3)), R(0, 360), R(0.7f, 1.4f));
            P(f, Pick(Greens), g, At(s * R(4, 10), zc + R(-5, 1)) + GroundCoverLift, R(0, 360), R(0.6f, 1.1f), false);
        }
    }

    // ------------------------------------------------------------------ the four corners: set pieces

    static void Corners(R35FieldKit f, List<GameObject> trees)
    {
        var g = Group(f.architecture, "Corners");
        Vector3 C(float deg, float dist, float lateral) => Polar(deg, Rad + dist) + Polar(deg + 90, lateral);
        // North-east: the bell tower fell; its stump stands, the great bell lies cracked in the rubble at its foot.
        {
            var t = Group(g, "Fallen bell tower");
            var tower = f.Prop(DRB + "SM_Bld_Ruin_Tower_Round_Broken_01", t, C(45, 15f, 1.5f), R(0, 360), 11f);
            if (tower) { Push(tower); Ivy(f, t, tower, true); Ivy(f, t, tower, true); }
            var bell = P(f, Props + "SM_Prop_Bell_Large_01", t, C(45, 6.0f, -1.2f), R(0, 360), 2.4f);
            if (bell)
            {
                var b = BoundsOf(bell);
                var foot = new Vector3(b.center.x, b.min.y, b.center.z);
                bell.transform.RotateAround(foot, Polar(45 + 90, 1), 68);
                bell.transform.position += Vector3.up * (Lift(foot) + 0.05f - BoundsOf(bell).min.y);
                Push(bell);
            }
            for (int k = 0; k < 7; k++) P(f, Pick(Rubble), t, C(45, R(4.5f, 12f), R(-5f, 5f)), R(0, 360), R(0.6f, 1.8f));
            for (int k = 0; k < 4; k++) Fallen(f, Pick(Drums), t, C(45, R(5f, 11f), R(-6f, 6f)), R(0, 360), R(1.5f, 2.6f));
            Brazier(f, t, C(45, 3.4f, 4.2f), 1.6f, 12f, 9f);
            PointLight(f.lights, "Bell light", C(45, 6f, -1f) + Vector3.up * 2.5f, Candle, 10f, 3f, false);
        }
        // South-east: the cloister. A broken arcade round a garth gone to grass, a dead yew in the middle.
        {
            var t = Group(g, "Cloister");
            for (int k = 0; k < 4; k++)
            {
                var a = f.Prop(FEnv + Pick("SM_Env_Ruin_03", "SM_Env_Ruin_04", "SM_Env_Ruin_05"), t, C(135, 8.5f + k * 0.4f, -7.5f + k * 5f), 135 + R(-6, 6), R(6.5f, 8f));
                if (a) { Push(a); if (k % 2 == 0) Ivy(f, t, a, true); }
            }
            for (int k = 0; k < 3; k++)
            {
                var a = f.Prop(FEnv + Pick("SM_Env_Ruin_03", "SM_Env_Ruin_04", "SM_Env_Ruin_05"), t, C(135, 12f + k * 4.5f, 9.5f), 135 + 90 + R(-6, 6), R(6.5f, 8f));
                if (a) Push(a);
            }
            trees.Add(P(f, Pick(DeadTrees), t, C(135, 15f, 0), R(0, 360), 9f, true));
            for (int k = 0; k < 16; k++) P(f, Pick(Greens.Concat(Bushes).ToArray()), t, C(135, R(10f, 21f), R(-7f, 8f)) + GroundCoverLift, R(0, 360), R(0.8f, 1.8f), false);
            P(f, Props + "SM_Prop_Statue_01", t, C(135, 18.5f, -4f), 135 + 180, 4.5f);
            CandleStand(f, t, C(135, 4f, -3.5f), 135, 1.8f);
            CandleCluster(f, t, C(135, 3.2f, 3.0f), 6, 0.9f, 7f, 4f);
        }
        // South-west: the ossuary. Bones heaped in their thousands against a broken wall, skulls stacked in the niches.
        {
            var t = Group(g, "Ossuary");
            foreach (var (dd, lat, yaw) in new[] { (11f, -5f, 225f + 180f), (12.5f, 1.5f, 225f + 170f), (11.5f, 7f, 225f + 195f) })
            {
                var w = f.Prop(Pick(Bld + "SM_Bld_Ruin_01", Bld + "SM_Bld_Wall_Ruin_06", DRB + "SM_Bld_Ruin_Wall_Broken_01", FEnv + "SM_Env_Ruin_02"), t, C(225, dd, lat), yaw, R(5f, 7f));
                if (w) Push(w);
            }
            for (int k = 0; k < 14; k++) P(f, Pick(BonePiles), t, C(225, R(3.5f, 10f), R(-7f, 8f)), R(0, 360), R(0.4f, 1.2f), false);
            for (int k = 0; k < 6; k++) P(f, Pick(Props + "SM_Prop_Skull_Pile_01", Props + "SM_Prop_Skull_Pile_02", Props + "SM_Prop_Skull_Pile_03", FProps + "SM_Prop_Skull_Pile_03"), t, C(225, R(8.5f, 10.5f), R(-6f, 7f)), 225 + 180 + R(-20, 20), R(1.0f, 1.8f));
            foreach (var (dd, lat) in new[] { (4.5f, -3.5f), (6.5f, 4.5f), (7f, -1f) }) P(f, FProps + Pick("SM_Prop_Coffin_01", "SM_Prop_Coffin_01_Damaged_01"), t, C(225, dd, lat), R(0, 360), 0.55f);
            CandleCluster(f, t, C(225, 3.5f, 0.5f), 7, 1.0f, 8f, 4f);
            PointLight(f.lights, "Corpse-light in the bones", C(225, 8f, 0) + Vector3.up * 1.3f, Corpse, 13f, 4.5f, false);
        }
        // North-west: tombs and effigies. Chest tombs, the abbots in stone, a crypt behind.
        {
            var t = Group(g, "Tombs and effigies");
            foreach (var (dd, lat, kind, h) in new[] { (5.5f, -3f, "SM_Prop_Tomb_01", 1.3f), (6f, 3f, "SM_Prop_Tomb_02", 1.1f), (9.5f, 0f, "SM_Prop_Tomb_01", 1.5f), (8.5f, -6.5f, "SM_Prop_Tomb_02", 1.2f) })
                P(f, Props + kind, t, C(315, dd, lat), 315 + 90 + R(-8, 8), h);
            foreach (var (dd, lat) in new[] { (11f, -4f), (12.5f, 4f), (14f, -1f) })
            {
                var e = f.Prop(Pick(Effigies), t, C(315, dd, lat), 315 + 180 + R(-25, 25), R(3.4f, 4.2f));
                if (e) Push(e);
            }
            var crypt = f.Prop(Props + "SM_Prop_Crypt_02", t, C(315, 19f, 1f), 315 + 180, 7.5f);
            if (crypt) Push(crypt);
            P(f, Props + "SM_Prop_Gargoyle_Statue_01", t, C(315, 8f, 6.5f), 315 + 180, 1.6f);
            var rack = P(f, Props + "SM_Prop_Candle_Rack_01", t, C(315, 3.6f, 1.2f), 315 + 180, 1.0f);
            if (rack)
            {
                var rb = BoundsOf(rack);
                Flame(f, Fx + "FX_Candle_Flame_01", new Vector3(rb.center.x, rb.max.y - 0.05f, rb.center.z), 1f, Fire);
                PointLight(f.lights, "Tomb candles", new Vector3(rb.center.x, rb.max.y + 0.4f, rb.center.z) - Polar(315, 0.8f), Candle, 9f, 6f);
            }
            CandleCluster(f, t, C(315, 7.5f, -1f) + Vector3.up * 1.3f, 5, 0.5f, 0, 0, false);
            PointLight(f.lights, "Corpse-light over the tombs", C(315, 10f, 0) + Vector3.up * 1.2f, Corpse, 11f, 3.5f, false);
        }
    }

    // ------------------------------------------------------------------ beyond the walls: the graveyard, the dusk

    static void Graveyard(R35FieldKit f, List<GameObject> trees)
    {
        var g = Group(f.architecture, "Graveyard");
        var spots = new List<Vector2>();
        int placed = 0, tries = 0;
        while (placed < 220 && tries++ < 20000)
        {
            float x = R(-130, 130), z = R(-130, 130), d = Edge(x, z);
            if (d < 27f || d > 100f) continue;
            if (z > 20 && Mathf.Abs(x) < 26 && d < 40) continue;   // behind the rose wall
            var p = new Vector2(x, z);
            if (spots.Any(q => Vector2.Distance(q, p) < (d < 45 ? 2.6f : 5f))) continue;
            float roll = R(0, 1);
            GameObject go;
            if (roll < 0.5f) { go = P(f, Pick(Stones), g, At(x, z), R(0, 360), R(0.9f, 1.5f)); Lean(go, 14); }
            else if (roll < 0.66f)
            {
                go = P(f, Pick(DeadTrees), g, At(x, z), R(0, 360), R(6f, 12f), d < 60);
                trees.Add(go);
            }
            else if (roll < 0.74f) go = P(f, Pick(Props + "SM_Prop_Tomb_01", Props + "SM_Prop_Tomb_02", Props + "SM_Prop_Crypt_01", Props + "SM_Prop_Crypt_02", Props + "SM_Prop_Statue_01"), g, At(x, z), R(0, 360), R(1.5f, 6f));
            else if (roll < 0.84f) go = P(f, Pick(Bushes), g, At(x, z), R(0, 360), R(1.0f, 2.2f), false);
            else if (roll < 0.92f) go = P(f, Pick(Greens), g, At(x, z) + GroundCoverLift, R(0, 360), R(0.7f, 1.4f), false);
            else { go = P(f, Bld + Pick("SM_Bld_Fence_Cemetary_01", "SM_Bld_Fence_Cemetary_02"), g, At(x, z), Bearing(x, z) + 90 + R(-10, 10), R(1.5f, 1.9f)); Lean(go, 8); }
            if (!go) continue;
            spots.Add(p); placed++;
        }
        // The far edge: a hill line and old trees, past the fog's start.
        for (float a = 0; a < 360; a += R(5f, 9f))
            trees.Add(f.Prop(Pick(GENV + "SM_Gen_Env_Tree_Dead_01", GENV + "SM_Gen_Env_Tree_Dead_02", GENV + "SM_Gen_Env_Tree_Dead_03", Env + "SM_Env_Tree_Dead_03", Env + "SM_Env_Tree_Dead_04"),
                g, Polar(a, R(105f, 135f)), a + 180 + R(-25, 25), R(16f, 26f), false));
        foreach (float a in new[] { 30f, 100f, 170f, 240f, 310f })
            f.Prop(Env + Pick("SM_Env_BackgroundHill_01", "SM_Env_BackgroundHill_02"), g, Polar(a + R(-10, 10), R(170f, 200f), -2f), a + 180, R(25f, 40f), false);
        // Low mist in the graveyard only, never over the floor; candle-lit graves out in it; leaves blowing over the walls.
        for (int k = 0; k < 10; k++)
        {
            float deg = k * 36f + R(-10, 10);
            var mist = f.Fx(SWF + "FX_Fog_01", Polar(deg, Rad + R(30f, 40f), 0.3f), R(1.1f, 1.5f), Hex("8A8478"), 0.22f);
            if (mist) mist.name = "Graveyard mist";
        }
        foreach (var (deg, dist) in new[] { (20f, 36f), (110f, 40f), (200f, 34f), (250f, 44f), (330f, 38f) })
            CandleCluster(f, g, Polar(deg, Rad + dist), 4, 0.6f, 6f, 3f);
    }

    // Keep the existing tree draws and their neighbours, then remove trees that overhang the grounds mesh.
    static void SeatTrees(R35FieldKit f, List<GameObject> trees)
    {
        using var ground = new GroundSnap(f.ground.Find("GroundVisual"), f.ground.Find("Abbey grounds"), f.props.Find("Rubble bank"));
        int seated = 0, dropped = 0;
        foreach (var tree in trees)
        {
            if (!tree) continue;
            if (ground.TrySeat(tree, 0.16f))
                seated++;
            else
            {
                Object.DestroyImmediate(tree);
                dropped++;
            }
        }
        f.notes.Add($"Tree grounding: {seated} seated, {dropped} outside the visible ground.");
    }

    // ------------------------------------------------------------------ low litter on the floor (no colliders)

    static void FloorLitter(R35FieldKit f)
    {
        var g = Group(f.props, "Litter");
        bool Clear(float x, float z, float grave) => Vector3.Distance(At(x, z), At(0, -18)) > 3f && Graves.All(s => Vector3.Distance(s, At(x, z)) > grave);
        int placed = 0, tries = 0;
        // Fallen masonry: chips of ashlar, a broken capital, rubble; bones and skulls; leaves.
        while (placed < 90 && tries++ < 8000)
        {
            float x = R(-28, 28), z = R(-28, 28), d = Edge(x, z);
            if (d > -0.8f || ToMouth(Bearing(x, z)) < 12f && d > -6f || !Clear(x, z, 2.6f)) continue;
            float roll = R(0, 1);
            if (roll < 0.35f) f.Prop(Pick(FEnv + "SM_Env_Rubble_Brick_01", FEnv + "SM_Env_Rubble_Brick_02", FEnv + "SM_Env_Rubble_Brick_03", FEnv + "SM_Env_Rubble_Brick_04"), g, At(x, z), R(0, 360), R(0.12f, 0.32f), false);
            else if (roll < 0.6f) f.Prop(Pick(Props + "SM_Prop_Skull_01", Props + "SM_Prop_Skull_03", FProps + "SM_Prop_Skull_02", FProps + "SM_Prop_Bone_01", FProps + "SM_Prop_Bone_02", FProps + "SM_Prop_Bone_03", FEnv + "SM_Env_Bones_02", FEnv + "SM_Env_Bones_Hand_01", Props + "SM_Prop_Bones_Rotten_01"), g, At(x, z), R(0, 360), R(0.08f, 0.22f), false);
            else f.Prop(Pick(GENV + "SM_Gen_Env_Rock_Pebbles_01", GENV + "SM_Gen_Env_Rock_Pebbles_02", GENV + "SM_Gen_Env_Rock_Pebbles_03"), g, At(x, z), R(0, 360), R(0.08f, 0.18f), false);
            placed++;
        }
        // Grass and moss in the lost paving and the joints, thicker toward the rim.
        int tufts = 0; tries = 0;
        while (tufts < 150 && tries++ < 9000)
        {
            float x = R(-28.5f, 28.5f), z = R(-28.5f, 28.5f), d = Edge(x, z);
            if (d > -0.5f || !Clear(x, z, 1.8f)) continue;
            if (R(0, 1) > 0.3f + 0.7f * SS(-14f, -1f, d)) continue;
            var p = At(x, z) + GroundCoverLift;
            if (R(0, 1) < 0.35f) f.Prop(Pick(Env + "SM_Env_Moss_01", Env + "SM_Env_Moss_02", Env + "SM_Env_Moss_03", Env + "SM_Env_Moss_04", Env + "SM_Env_Moss_05"), g, p, R(0, 360), R(0.05f, 0.12f), false);
            else f.Prop(Pick(Env + "SM_Env_Plant_Grass_01", Env + "SM_Env_Plant_Grass_02", GENV + "SM_Gen_Env_Grass_01", GENV + "SM_Gen_Env_Grass_03", GENV + "SM_Gen_Env_Grass_05", GENV + "SM_Gen_Env_Grass_07"), g, p, R(0, 360), R(0.2f, 0.45f), false);
            tufts++;
        }
        // Low moss and grass at the floor's edge, so the bank grows into the floor.
        for (float deg = 3; deg < 360; deg += R(4, 8))
        {
            if (ToMouth(deg) < 11f) continue;
            var p = Polar(deg, Rad - R(0.3f, 1.4f)) + GroundCoverLift;
            if (R(0, 1) < 0.5f) f.Prop(Pick(Env + "SM_Env_Moss_01", Env + "SM_Env_Moss_03", Env + "SM_Env_Moss_05"), g, p, R(0, 360), R(0.08f, 0.2f), false);
            else f.Prop(Pick(Env + "SM_Env_Plant_Grass_01", GENV + "SM_Gen_Env_Grass_03", GENV + "SM_Gen_Env_Grass_05"), g, p, R(0, 360), R(0.3f, 0.5f), false);
        }
        // Candles left burning on the floor: at four of the burst tombs and in a few clusters across the nave.
        foreach (int gi in new[] { 0, 2, 3, 5 })
            CandleCluster(f, g, Graves[gi] + Polar(R(0, 360), 2.1f), 4, 0.5f, 5f, 1.8f);
        foreach (var p in new[] { At(-7.5f, 4.5f), At(8.5f, -6.5f), At(-4.5f, -10f), At(6f, 19f), At(-19f, 9f), At(19.5f, -12f) })
            CandleCluster(f, g, p, 5, 0.6f, 5.5f, 2.2f);
        // Bone and broken slab beside each burst tomb.
        for (int i = 0; i < Graves.Length; i++)
        {
            var s = Graves[i];
            f.Prop(Pick(FEnv + "SM_Env_Rubble_Brick_01", FEnv + "SM_Env_Rubble_Brick_03"), g, s + Polar(GraveYaw[i] + 180 + R(-40, 40), R(1.4f, 1.8f)), R(0, 360), R(0.15f, 0.3f), false);
            f.Prop(Pick(Props + "SM_Prop_Skull_01", FEnv + "SM_Env_Bones_02", Props + "SM_Prop_Bones_Rotten_01"), g, s + Polar(R(0, 360), R(1.3f, 1.7f)), R(0, 360), R(0.12f, 0.2f), false);
            PointLight(f.lights, "Corpse-light in the tomb", s + Vector3.up * 0.6f, Corpse, 6f, 2.6f, false);
        }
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

    // ------------------------------------------------------------------ dusk: a low warm sun, a cold deep sky, candles

    static void Dusk(R35FieldKit f)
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
            l.shadowStrength = 0.78f;
            return l;
        }
        RenderSettings.sun = Sun("Last sun", "FFB676", 1.15f, new Vector3(17, 62, 0), true);
        Sun("Dusk sky fill", "7E9CB4", 0.3f, new Vector3(58, 250, 0), false);
        Sun("Candle rim", "FFC47E", 0.12f, new Vector3(14, 200, 0), false);
        RenderSettings.skybox = Sky(f.key + "_Sky");
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("40566A");
        RenderSettings.ambientEquatorColor = Hex("5A4C3C");
        RenderSettings.ambientGroundColor = Hex("2E261E");
        RenderSettings.reflectionIntensity = 0.3f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Hex("4A4440");
        RenderSettings.fogStartDistance = 70f;
        RenderSettings.fogEndDistance = 270f;
        PostVolume(f.lights, f.key + "_Post", new Grade
        {
            exposure = 0.42f, saturation = 14, contrast = 22,
            shadows = new Vector4(0.97f, 1.0f, 1.04f, 0),
            midtones = new Vector4(1.01f, 1.0f, 0.98f, 0),
            highlights = new Vector4(1.04f, 1.0f, 0.95f, 0),
            bloom = 0.36f, bloomThreshold = 1.05f, bloomScatter = 0.55f, bloomTint = new Color(1f, 0.93f, 0.84f),
            vignette = 0.26f, vignetteColor = Hex("060504")
        });
    }

    // Dusk over the abbey: a deep blue-teal zenith, the last amber light low in the north-east, slate cloud lit warm from
    // below, a dim blue-grey horizon the other way, a few early stars. The amber never passes through pink or violet.
    static Material Sky(string name)
    {
        const int W = 2048, H = 1024;
        var px = new Color[W * H];
        var sun = new Vector3(Mathf.Sin(242 * Mathf.Deg2Rad), -0.03f, Mathf.Cos(242 * Mathf.Deg2Rad)).normalized;   // just under the horizon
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
                float glowSide = Mathf.Pow(toward, 2.2f);
                // the horizon: amber toward the sun, a dim slate blue away from it (through a dull olive-brown, not pink)
                var horizon = Color.Lerp(Hex("3E4C58"), Hex("6A5E48"), SS(0.2f, 0.6f, glowSide));
                horizon = Color.Lerp(horizon, Hex("D08A44"), SS(0.55f, 0.95f, glowSide));
                var c = Color.Lerp(horizon, Hex("2A4258"), SS(0.0f, 0.22f + 0.12f * glowSide, t));
                c = Color.Lerp(c, Hex("0E1A28"), SS(0.25f, 0.85f, t));
                float ang = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d, sun), -1, 1)) * Mathf.Rad2Deg;
                c += Hex("FFB060") * (Mathf.Exp(-ang / 9f) * 0.45f + Mathf.Exp(-ang / 30f) * 0.12f) * SS(0.35f, 0f, t);
                // long slate clouds, lit warm on their undersides toward the sun
                float cloud = Mathf.PerlinNoise(d.x / (y + 0.1f) * 0.7f + 20, d.z / (y + 0.1f) * 2.4f + 50) * SS(0.02f, 0.08f, y) * (1 - SS(0.35f, 0.65f, y));
                float cl = SS(0.48f, 0.62f, cloud);
                var cloudCol = Color.Lerp(Hex("262C34"), Hex("B46E3A"), SS(0.45f, 0.95f, glowSide) * SS(0.3f, 0.05f, t));
                c = Color.Lerp(c, cloudCol, cl * 0.75f);
                if (y < 0) c = Color.Lerp(horizon, Hex("2A2A28"), SS(0, -0.15f, y));
                c.a = 1;
                px[v * W + u] = c;
            }
        }
        var r = new System.Random(6107);
        for (int i = 0; i < 900; i++)
        {
            int u = r.Next(W), v = H / 2 + 200 + r.Next(H / 2 - 200);
            float b = (float)Math.Pow(r.NextDouble(), 3) * 0.55f + 0.08f;
            px[v * W + u] += new Color(0.92f, 0.94f, 0.9f) * b;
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
    // distance from the rim). Ground and bank lie under the slope and are skipped.
    static List<string> CameraRule(R35FieldKit f)
    {
        var bad = new List<string>();
        int examined = 0;
        var skip = new HashSet<string> { "GroundVisual", "Abbey grounds", "Rubble bank" };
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
        look("close_altar", new Vector3(3f, 4.5f, 24f), new Vector3(0f, 4f, 50f), 50);
        look("close_bell", Polar(45, 22f, 3.4f), Polar(45, 37f, 1.5f), 50);
        look("close_cloister", Polar(135, 22f, 3.2f), Polar(135, 40f, 3.0f), 50);
        look("close_ossuary", Polar(225, 22f, 3.0f), Polar(225, 37f, 1.5f), 50);
        look("close_tombs", Polar(315, 22f, 3.0f), Polar(315, 38f, 1.5f), 50);
        look("close_floor", new Vector3(-16f, 2.6f, -14f), new Vector3(-9f, 0f, -6f), 55);
        look("close_grave", Graves[2] + new Vector3(3.5f, 2.4f, -3f), Graves[2], 50);
    }
}
