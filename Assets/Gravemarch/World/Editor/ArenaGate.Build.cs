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

/// Redwater Gate as an arena (radius 29 m): the killing ground before a fortress gate at the end of a failed winter siege.
/// North, past the rim: the great frozen gatehouse in the fortress wall, its iron portcullis down, the ram broken in front
/// of it, watch fires burning on the towers, icicles hanging from the battlements, a breach torn in the wall to the
/// north-east with its rubble spilling toward the floor. The floor: trampled snow and frozen mud churned by the assault,
/// the old gate road's broken setts, burnt patches, volleys of arrows standing in the snow. Round the rim: burnt
/// barricades, sharpened stakes, the dead. Corners: the broken siege tower (NW), the breach (NE), the siege camp and its
/// catapult (SW), the ballista battery frozen in its pit (SE). Overcast winter dusk, heavy snow, smoke; the fires are
/// yellow-orange, never red. Four mouths (N, E, S, W), 8 m wide and 10 m deep.
public static partial class ArenaGate
{
    const float Rad = 29f, Lane = 10f, WallZ = Rad + 19f;
    static readonly float Mouth = Rad * Mathf.Sin(8f * Mathf.Deg2Rad);
    static readonly Vector3[] Out = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
    static readonly string[] Compass = { "N", "E", "S", "W" };
    static readonly Color Fire = Hex("FFA848"), Lamp = Hex("FFC070"), Rime = Hex("A6DCFF");
    // Frost-split mass graves torn open in the frozen ground: the grave spawns.
    static readonly Vector3[] Graves = { At(-13f, 12f), At(14f, 13f), At(-21f, -3f), At(21.5f, -2f), At(-10f, -20f), At(11f, -20.5f) };
    static Material bankMat, snowMat, iceMat;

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
    // The old gate road: north to south through the floor, toward the gate.
    static float RoadX(float z) => 0.8f * Mathf.Sin(z * 0.07f + 1.3f);
    const float RoadHalf = 4.6f;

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

    // The bank round the floor: heaped snow, earth and the wreck of the assault, crest 0.8 to 1.5 m; gone at the mouths.
    static float BankTop(float deg) => 0.85f + 0.45f * Mathf.PerlinNoise(deg / 15f, 3.7f) + 0.25f * Mathf.PerlinNoise(deg / 5f, 9.1f);
    static float BankLip(float deg) => 0.2f + 1.1f * SS(0.3f, 0.8f, Mathf.PerlinNoise(deg / 12f, 5.5f));
    static float BankY(float x, float z)
    {
        float d = Edge(x, z), deg = Bearing(x, z);
        float dd = d - BankLip(deg), top = BankTop(deg);
        float prof = dd <= 0 ? 0 : top * SS(0, 2.8f, dd) - (top - 0.15f) * SS(4f, 9f, dd);
        prof = Mathf.Min(prof, d * 0.85f + 0.2f);
        float m = SS(9.5f, 15f, ToMouth(deg));
        return Mathf.Lerp(-0.06f, prof - 0.04f, m);
    }
    static float BankAt(Vector3 p) { float d = Edge(p.x, p.z); return d <= 0 || d > 12 ? 0 : Mathf.Max(0, BankY(p.x, p.z)); }

    public static void Build()
    {
        drifts.Clear();
        var f = new R35FieldKit("RedwaterGate", "redwater", "Redwater Gate", "Arena", 46613, "A46");
        Directory.CreateDirectory(WorkDir);
        Materials(f);
        Ground(f);
        Rim(f);
        Lanes(f);
        Fortress(f);
        Corners(f);
        Valley(f);
        FloorLitter(f);
        Markers(f);
        Dusk(f);
        var errors = CameraRule(f);
        if (f.bm.stairSpawns.Length != 4 || f.bm.stairFeet.Length != 4 || f.bm.archerSpots.Length != 6 || f.bm.graveSpawns.Length != 6 || !f.bm.edgeSpawns.SequenceEqual(f.bm.stairSpawns))
            errors.Add("Arena marker contract incomplete");
        if (f.bm.IsRoad) errors.Add("Redwater Gate still has a road route");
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
        f.Finish("gate", errors, WorkDir);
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
        var snow = f.Paint("Snow", 512, 512, (u, v) =>
        {
            float x = u * 512, z = v * 512;
            float a = Tile(x, z, 0.031f, 3), b = Tile(x, z, 0.11f, 9), g = Tile(x, z, 0.47f, 21);
            var c = Color.Lerp(Hex("C2D0DC"), Hex("EEF2F6"), a * 0.55f + b * 0.3f + g * 0.15f);
            if (g > 0.82f) c = Color.Lerp(c, Color.white, 0.6f);
            return c;
        });
        Repeat(snow);
        snowMat = Lit(f.key + "_Snow", Color.white, 0.25f, tex: snow);
        Matte(snowMat);
        var ice = f.Paint("Ice", 256, 256, (u, v) =>
        {
            float x = u * 256, z = v * 256;
            float a = Tile(x * 2, z * 2, 0.05f, 13), g = Tile(x * 2, z * 2, 0.5f, 31);
            return Color.Lerp(Hex("8CC4DA"), Hex("D8EEF6"), a * 0.6f + g * 0.4f);
        });
        Repeat(ice);
        iceMat = Lit(f.key + "_Ice", Color.white, 0.7f, tex: ice);
        iceMat.SetFloat("_EnvironmentReflections", 0); iceMat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        EditorUtility.SetDirty(iceMat);
    }

    // ------------------------------------------------------------------ the floor: the killing ground

    static (Color albedo, Color glow) Surface(float x, float z)
    {
        float d = Edge(x, z);
        float grit = N(x, z, 3.3f, 42, 12), fine = N(x, z, 1.1f, 17, 64), mid = N(x, z, 0.19f, 31, 77), big = N(x, z, 0.035f, 91, 3);
        // trampled snow: grey-blue slush where the assault went over it, clean white in the lee, boot prints
        var snow = Color.Lerp(Hex("B2B6B8"), Hex("E6E8E6"), fine * 0.5f + grit * 0.2f + mid * 0.3f);
        float trod = SS(0.22f, 0.5f, N(x, z, 0.13f, 5, 33) * 0.7f + fine * 0.3f);
        var slush = Color.Lerp(Hex("5C5248"), Hex("8C7E6E"), grit * 0.6f + mid * 0.4f);
        float prints = SS(0.75f, 0.9f, N(x, z, 2.6f, 19, 2)) * trod;
        slush = Color.Lerp(slush, Hex("463C34"), prints * 0.5f);
        var c = Color.Lerp(snow, slush, trod * 0.85f);
        // frozen mud churned through it
        float mudF = SS(0.40f, 0.62f, N(x, z, 0.09f, 61, 5) * 0.6f + mid * 0.25f + fine * 0.15f);
        var mud = Color.Lerp(Hex("3E3026"), Hex("6A5440"), fine * 0.6f + grit * 0.4f);
        mud = Color.Lerp(mud, Hex("C8CCCC"), SS(0.7f, 0.9f, grit) * 0.3f);                                // hoarfrost on the clods
        c = Color.Lerp(c, mud, mudF * 0.9f);
        // cart and ram ruts down the old road toward the gate, and the road's broken setts
        float rx = Mathf.Abs(x - RoadX(z)) + (mid - 0.5f) * 1.4f;
        float road = SS(RoadHalf + 1.2f, RoadHalf - 0.6f, rx);
        if (road > 0)
        {
            float setE = CellEdge(x + (fine - 0.5f) * 0.15f, z * 0.8f, 0.55f, 31, out float setTone);
            float present = SS(0.35f, 0.55f, Mathf.Repeat(setTone * 6.17f, 1f) * 0.6f + N(x, z, 0.25f, 9, 9) * 0.6f);
            var sett = Color.Lerp(Hex("564C44"), Hex("86786A"), setTone);
            sett = Color.Lerp(sett, Hex("6A6058"), SS(0.7f, 0.95f, setTone) * 0.5f);
            sett *= Mathf.Lerp(0.8f, 1f, SS(0.0f, 0.08f, setE));
            sett = Color.Lerp(sett, Hex("C8CCCC"), SS(0.72f, 0.86f, N(x, z, 0.9f, 3, 3)) * 0.2f);   // snow in the joints, frost
            var joint = Color.Lerp(Hex("4A4440"), Hex("98A4AE"), SS(0.5f, 0.75f, N(x, z, 1.3f, 5, 2)));
            var r = Color.Lerp(c, Color.Lerp(joint, sett, SS(0.0f, 0.03f, setE)), present);
            foreach (float off in new[] { -1.1f, 1.1f })
            {
                float rut = Mathf.Abs(x - RoadX(z) - off + (grit - 0.5f) * 0.12f);
                r = Color.Lerp(r, Hex("2E2824"), SS(0.3f, 0.08f, rut) * 0.65f * SS(0.3f, 0.5f, N(0, z, 0.1f, 4, 17)));
            }
            c = Color.Lerp(c, r, road * 0.92f);
        }
        // frozen puddles in the ruts and hollows
        float pud = SS(0.7f, 0.74f, N(x, z, 0.22f, 12, 90) * 0.75f + fine * 0.25f);
        var pice = Color.Lerp(Hex("3E6478"), Hex("8AB4C6"), grit * 0.5f + fine * 0.5f);
        pice = Color.Lerp(pice, Hex("E4EEF4"), SS(0.012f, 0.0f, CellEdge(x, z, 0.4f, 3, out _)) * 0.6f);
        c = Color.Lerp(c, pice, pud * 0.85f);
        c = Color.Lerp(c, Hex("DDE8EE"), SS(0.66f, 0.7f, N(x, z, 0.22f, 12, 90) * 0.75f + fine * 0.25f) * (1 - pud) * 0.5f);
        // burnt patches round the old fires and fallen pitch: soot, ash, charred timber specks
        float burn = SS(0.62f, 0.76f, N(x, z, 0.075f, 33, 71) * 0.8f + fine * 0.2f);
        var soot = Color.Lerp(Hex("1E1B1A"), Hex("3A3532"), grit);
        soot = Color.Lerp(soot, Hex("8A8682"), SS(0.7f, 0.9f, N(x, z, 1.7f, 8, 8)) * 0.4f);                  // pale ash
        c = Color.Lerp(c, soot, burn * 0.85f);
        // old snow lying in drifts across it, scoured by wind (west to east)
        float drift = SS(0.6f, 0.7f, N(x * 0.5f, z * 1.4f, 0.09f, 18, 44) * 0.8f + fine * 0.2f);
        c = Color.Lerp(c, Color.Lerp(Hex("D6DADA"), Hex("F2F3F2"), grit), drift * 0.3f * (1 - road * 0.8f));
        // frost-split graves: black earth, frozen clods round the lip, cold light in the crack
        var g = Color.black;
        for (int i = 0; i < Graves.Length; i++)
        {
            var s = Graves[i];
            float wob = (N(x, z, 0.6f, s.x, s.z) - 0.5f) * 1.0f;
            float dx = x - s.x, dz = z - s.z;
            float dg = Mathf.Sqrt(dx * dx * 0.55f + dz * dz) + wob;   // long pits, east-west
            if (dg > 3.2f) continue;
            var pit = Color.Lerp(Hex("141210"), Hex("2A241E"), fine);
            var lip = Color.Lerp(Hex("4A3E32"), Hex("6E6052"), grit);
            lip = Color.Lerp(lip, Hex("D0DCE4"), SS(0.6f, 0.8f, N(x, z, 2.7f, 5, 5)) * 0.6f);
            float ring = SS(3.0f, 1.8f, dg) * SS(0.35f, 0.6f, N(x, z, 1.6f, 8, 1) * 0.6f + grit * 0.4f);
            c = Color.Lerp(c, lip, ring * 0.85f);
            c = Color.Lerp(c, pit, SS(1.4f, 0.9f, dg));
            float glow = SS(1.0f, 0.2f, dg) * SS(0.45f, 0.75f, N(x, z, 2.1f, 3, 9) * 0.6f + grit * 0.4f) * 0.5f;
            if (glow > g.maxColorComponent) g = Rime * glow;
        }
        c *= 0.9f + 0.2f * big;
        if (d > -0.5f)
        {
            var field = Color.Lerp(Hex("BCCAD6"), Hex("EAF0F4"), N(x, z, 0.07f, 3, 3) * 0.6f + fine * 0.4f);
            field = Color.Lerp(field, mud, SS(0.66f, 0.8f, N(x, z, 0.2f, 44, 4)) * 0.35f);
            var outside = Color.Lerp(field, c, LaneF(x, z) * 0.95f);
            c = Color.Lerp(c, outside, SS(-0.5f, 3f, d + (grit - 0.5f) * 1.2f));
            g *= 1 - SS(0, 1.5f, d);
        }
        return (c, g);
    }

    static Color Grounds(float x, float z)
    {
        float d = Edge(x, z);
        if (d < 18f) return Surface(x, z).albedo;
        float fine = N(x, z, 1.1f, 17, 64);
        var snow = Color.Lerp(Hex("B0C0CE"), Hex("E6EEF4"), N(x, z, 0.05f, 3, 3) * 0.6f + fine * 0.4f);
        snow = Color.Lerp(snow, Hex("5A4C40"), SS(0.7f, 0.82f, N(x, z, 0.11f, 44, 4) * 0.7f + fine * 0.3f) * 0.3f);
        snow = Color.Lerp(snow, Hex("2C2824"), SS(0.72f, 0.82f, N(x, z, 0.04f, 33, 71)) * 0.35f);           // old burns
        // the trampled approach to the wall
        snow = Color.Lerp(snow, Hex("8A949C"), SS(WallZ + 12f, WallZ - 4f, z) * SS(WallZ - 30f, WallZ - 10f, z) * 0.4f);
        var near = Surface(Mathf.Clamp(x, -60, 60), Mathf.Clamp(z, -60, 60)).albedo;
        return Color.Lerp(near, snow, SS(18f, 24f, d));
    }

    static void Ground(R35FieldKit f)
    {
        const float S = 80f;
        var court = f.Grid("Floor", 80, 80, (u, v) => At((u - 0.5f) * S, (v - 0.5f) * S));
        var floor = f.PaintFloor(court, new Vector2(S, S), "KillingGround", "KillingGroundLight", 4096, 4096, (u, v) => Surface((u - 0.5f) * S, (v - 0.5f) * S), "Floor");
        const float A = 300f;
        var apron = f.Grid("Approach", 120, 120, (u, v) => At((u - 0.5f) * A, (v - 0.5f) * A, -0.03f));
        var land = f.PaintFloor(apron, new Vector2(A, A), "ApproachAlbedo", null, 2048, 2048, (u, v) => (Grounds((u - 0.5f) * A, (v - 0.5f) * A), Color.black), "Approach");
        floor.SetFloat("_Smoothness", 0.22f);
        floor.SetFloat("_SpecularHighlights", 1); floor.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
        foreach (var m in new[] { floor, land })
        {
            m.SetFloat("_DetailAlbedoMapScale", 0.5f);
            m.SetFloat("_DetailNormalMapScale", 0.45f);
            EditorUtility.SetDirty(m);
        }
        var visuals = f.ground.Cast<Transform>().Where(t => t.name == "GroundVisual").ToArray();
        visuals[1].name = "Approach ground";
        f.GroundBox(Vector3.zero, At(100, 100, 2));
        f.notes.Add("Ground: 80 m floor at 4096 px, 300 m approach at 2048 px, ground box 100 m.");
    }

    // ------------------------------------------------------------------ drifts and icicles

    static readonly Dictionary<int, Mesh> drifts = new Dictionary<int, Mesh>();
    static Mesh DriftMesh(R35FieldKit f, int variant)
    {
        if (drifts.TryGetValue(variant, out var m) && m) return m;
        float o = variant * 13.7f;
        m = f.Grid("Drift_" + variant, 36, 9, (u, v) =>
        {
            float a = u * Mathf.PI * 2, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            float rim = 0.5f * (0.7f + 0.3f * Mathf.PerlinNoise(sa * 1.4f + o, ca * 1.4f + o));
            float x = sa * v * rim, z = ca * v * rim;
            float h = Mathf.Pow(1 - v * v, 1.7f) * (0.78f + 0.32f * Mathf.PerlinNoise(x * 4f + o, z * 4f + o)) * (1 + 0.35f * x);
            return new Vector3(x, h - 0.06f * v, z);
        });
        drifts[variant] = m;
        return m;
    }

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

    // Icicles in runs of about a metre with gaps, so a wall edge never gets one long comb.
    static void Icicles(R35FieldKit f, Transform group, Vector3 a, Vector3 b, float len)
    {
        float l = Vector3.Distance(a, b);
        if (l < 0.2f) return;
        var dir = (b - a) / l;
        for (float s = R(0f, 0.6f); s < l - 0.3f; s += R(1.4f, 2.6f))
        {
            float run = Mathf.Min(R(0.6f, 1.4f), l - s);
            var go = f.MeshObject("Icicles", group, IcicleMesh(f), iceMat);
            go.transform.SetPositionAndRotation(a + dir * s, Quaternion.FromToRotation(Vector3.right, dir));
            go.transform.localScale = new Vector3(run, len * R(0.6f, 1.2f), 1);
            go.isStatic = true;
        }
    }

    // ------------------------------------------------------------------ the rim

    static void Bank(R35FieldKit f)
    {
        var tex = f.Paint("BankRing", 2048, 256, (u, v) =>
        {
            float deg = u * 360f, dd = 0.2f + v * 11.8f;
            var p = Polar(deg, Rad + dd);
            float x = p.x, z = p.z;
            float a = N(x, z, 0.3f, 3, 3), b = N(x, z, 1.2f, 9, 9), g = N(x, z, 4f, 21, 21);
            var earth = Color.Lerp(Hex("2E2722"), Hex("54463A"), a * 0.6f + b * 0.25f + g * 0.15f);
            earth = Color.Lerp(earth, Hex("1C1A19"), SS(0.62f, 0.78f, N(x, z, 0.25f, 33, 7)) * 0.7f);                                      // burnt
            float lie = 0.52f - 0.32f * SS(2f, 10f, dd);
            earth = Color.Lerp(earth, Color.Lerp(Hex("C0CED8"), Hex("EEF2F6"), g), SS(lie - 0.08f, lie + 0.08f, N(x, z, 0.18f, 7, 61) * 0.7f + b * 0.3f) * 0.9f);
            earth = Color.Lerp(earth, Hex("D4DEE6"), SS(0.62f, 0.86f, g) * 0.3f);
            return earth;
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
        var go = f.MeshObject("Siege bank", f.props, mesh, bankMat);
        go.isStatic = true;
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
    }

    static string Rock() => Pick(GENV + "SM_Gen_Env_Rock_01", GENV + "SM_Gen_Env_Rock_02", GENV + "SM_Gen_Env_Rock_03", GENV + "SM_Gen_Env_Rock_04", GENV + "SM_Gen_Env_Rock_05");
    static readonly string[] Dead = { Props + "SM_Prop_Body_Burnt_01", Props + "SM_Prop_Body_Burnt_02", Props + "SM_Prop_Body_Burnt_03", Props + "SM_Prop_Body_Skeleton_01", Props + "SM_Prop_Body_Skeleton_02", Props + "SM_Prop_Body_Skeleton_03" };
    static readonly string[] Planks = { FEnv + "SM_Env_Rubble_Plank_01", FEnv + "SM_Env_Rubble_Plank_02", FEnv + "SM_Env_Rubble_Plank_03" };
    static string Barricade() => Pick(Props + "SM_Prop_Barricade_01", Props + "SM_Prop_Barricade_02", Props + "SM_Prop_Barricade_03", Props + "SM_Prop_Barricade_04", FProps + "SM_Prop_Barricade_01", FProps + "SM_Prop_Barricade_02");
    static string Rubble() => Pick(FEnv + "SM_Env_Rubble_Pile_01", FEnv + "SM_Env_Rubble_Pile_02", FEnv + "SM_Env_Rubble_Pile_03");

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
        // The wreck of the assault on the bank: burnt barricades, stakes, the dead, rubble, snow; kinds rotate so neighbours differ.
        int last = -1;
        for (float deg = 0; deg < 360; deg += R(1.6f, 2.8f))
        {
            if (ToMouth(deg) < 12.5f) continue;
            if (ToCorner(deg) < 9f && R(0, 1) > 0.5f) continue;
            int kind; do kind = rng.Next(8); while (kind == last);
            last = kind;
            var p = Polar(deg + R(-0.6f, 0.6f), Rad + R(1.4f, 4.5f));
            switch (kind)
            {
                case 0: { var b = P(f, Barricade(), rim, p, deg + 90 + R(-20, 20), R(1.1f, 1.5f)); if (R(0, 1) < 0.3f) Cap(f, rim, b, 0.1f); break; }
                case 1: Stake(f, rim, p, R(1.5f, 2.6f)); Stake(f, rim, p + Polar(deg + 90, R(0.6f, 1.2f)), R(1.4f, 2.2f)); break;
                case 2: { var d = P(f, Pick(Dead), rim, p, R(0, 360), R(0.35f, 0.45f), false); if (d) Drift(f, rim, p + Polar(deg, 0.4f), R(0, 360), R(1.3f, 2f), R(0.7f, 1.1f), R(0.14f, 0.24f)); break; }
                case 3: RockP(f, rim, Polar(deg, Rad + R(2.4f, 5f)), R(0, 360), R(0.8f, 1.7f)); break;
                case 4: Drift(f, rim, p + Polar(deg, 1.2f), deg + R(-25, 25), R(2.2f, 4.5f), R(1.2f, 2.0f), R(0.25f, 0.5f)); break;
                case 5: { var r = P(f, Rubble(), rim, p, R(0, 360), R(0.6f, 1.2f)); break; }
                case 6: P(f, Pick(Planks), rim, p, R(0, 360), R(0.14f, 0.22f), false); P(f, Pick(Planks), rim, p + Polar(R(0, 360), 0.8f), R(0, 360), R(0.12f, 0.2f), false); break;
                default: P(f, Pick(FEnv + "SM_Env_Bush_Dead_01", FEnv + "SM_Env_Bush_Dead_02", FEnv + "SM_Env_Thorns_01", FEnv + "SM_Env_Thorns_03"), rim, p, R(0, 360), R(0.9f, 1.6f), false); break;
            }
        }
        // Fire pots and torches round the bank.
        int li = 0;
        foreach (float bearing in new[] { 26f, 66f, 114f, 156f, 204f, 244f, 296f, 334f })
        {
            float deg = bearing + R(-4, 4);
            var p = Polar(deg, Rad + R(1.6f, 2.6f));
            if (li++ % 2 == 0) Brazier(f, rim, p, R(1.3f, 1.6f), 11f, 10f);
            else Torch(f, rim, p, deg);
        }
    }

    static void Stake(R35FieldKit f, Transform g, Vector3 p, float h)
    {
        var go = f.Prop(Pick(DRP + "SM_Prop_Camp_Wood_Pole_01", DRP + "SM_Prop_Camp_Wood_Pole_02", Props + "SM_Prop_Post_01"), g, p, R(0, 360), h);
        if (!go) return;
        var b = BoundsOf(go);
        var foot = new Vector3(b.center.x, b.min.y, b.center.z);
        go.transform.RotateAround(foot, Polar(Bearing(p.x, p.z) + 90, 1), R(-30f, -14f));   // leaning out toward the attackers
        go.transform.position += Vector3.up * (BankAt(p) - 0.3f - BoundsOf(go).min.y);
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
    static float Lift(Vector3 c) { float bank = BankAt(c); return bank > 0.05f ? bank - 0.12f : 0; }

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

    static GameObject Brazier(R35FieldKit f, Transform group, Vector3 p, float height, float range, float power)
    {
        var go = P(f, Pick(Props + "SM_Prop_Brazier_01", FProps + "SM_Prop_Brazier_02"), group, p, R(0, 360), height);
        if (!go) return null;
        var b = BoundsOf(go);
        var top = new Vector3(b.center.x, b.max.y - 0.1f, b.center.z);
        Flame(f, PFX + "FX_Fire_Small_02", top, 0.55f, Fire);
        var o = new Vector3(top.x, 0, top.z);
        PointLight(f.lights, "Fire pot", top + Vector3.up * 0.5f - (o.sqrMagnitude > 1 ? o.normalized : Vector3.zero) * 1.0f, Fire, range, power);
        return go;
    }

    static GameObject Torch(R35FieldKit f, Transform group, Vector3 p, float yaw)
    {
        var go = P(f, FProps + Pick("SM_Prop_Torch_02", "SM_Prop_Torch_05"), group, p, yaw + 180, 2.3f);
        if (!go) return null;
        var b = BoundsOf(go);
        var top = new Vector3(b.center.x, b.max.y - 0.15f, b.center.z);
        Flame(f, PFX + "FX_Fire_Small_02", top, 0.35f, Fire);
        PointLight(f.lights, "Torch", top - Polar(Bearing(p.x, p.z), 0.8f), Lamp, 9f, 6f);
        return go;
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

    // ------------------------------------------------------------------ lanes: the gate road north, the camp road south, the wall's foot east and west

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
            foreach (int hand in new[] { -1, 1 })
                for (float s = 1.2f; s < Lane + 3; s += R(1.8f, 2.8f))
                {
                    var p = dir * (Rad + s) + side * (hand * (Mouth + R(1.2f, 2.0f)));
                    float roll = R(0, 1);
                    if (roll < 0.3f) { var b = P(f, Barricade(), t, p, laneYaw + R(-15, 15), Mathf.Min(1.0f + s * 0.08f, 1.6f)); }
                    else if (roll < 0.5f) Drift(f, t, p, laneYaw + 90 + R(-10, 10), R(2.4f, 3.4f), R(1.4f, 2.2f), Mathf.Min(0.3f + s * 0.09f, 1.2f));
                    else if (roll < 0.68f) Stake(f, t, p, R(1.6f, 2.4f));
                    else if (roll < 0.82f) { var r = P(f, Rubble(), t, p, R(0, 360), Mathf.Min(0.7f + s * 0.1f, 1.6f)); }
                    else P(f, Pick(Dead), t, p, R(0, 360), 0.4f, false);
                }
            foreach (int hand in new[] { -1, 1 })
                Brazier(f, t, dir * (Rad + 2.3f) + side * (hand * (Mouth + 1.7f)), 1.45f, 11f, 9f);
        }
    }

    // ------------------------------------------------------------------ north: the fortress wall, the gatehouse, the breach

    static void Fortress(R35FieldKit f)
    {
        var g = Group(f.architecture, "Fortress");
        const float WallH = 12f;
        // The gatehouse astride the gate road.
        var gate = f.Prop(FBld + "SM_Bld_Wall_L_Gate_02", g, At(0, WallZ + 4f), 180, 15f);
        float gateHalf = 9f;
        if (gate)
        {
            var gb = BoundsOf(gate);
            gate.transform.position += new Vector3(-gb.center.x, 0, WallZ + gb.extents.z - 1f - gb.center.z);
            gb = BoundsOf(gate);
            gateHalf = gb.extents.x;
            // the portcullis down in the arch, iron, rimed
            var grate = f.Prop(FBld + "SM_Bld_Drawbridge_Grate_01", g, At(0, gb.min.z - 0.2f), 0, 0.4f, true);
            if (grate)
            {
                grate.transform.rotation = Quaternion.Euler(-90, 0, 0);
                FitHeight(grate, 7.5f);
                var rb = BoundsOf(grate);
                grate.transform.position += new Vector3(-rb.center.x, -rb.min.y, gb.min.z - 0.25f - rb.max.z);
            }
            Icicles(f, g, new Vector3(gb.min.x + 0.5f, gb.max.y - 2.2f, gb.min.z - 0.08f), new Vector3(gb.max.x - 0.5f, gb.max.y - 2.2f, gb.min.z - 0.08f), 1.3f);
            // the murder holes' work: boiling-oil cauldrons on the gate's crown, smoke
            foreach (float x in new[] { -3.5f, 3.5f })
            {
                var oil = f.Prop(FProps + "SM_Prop_Boiling_Oil_01", g, new Vector3(x, gb.max.y - 0.2f, gb.min.z + 1.6f), 180, 1.8f, false);
                if (oil) Flame(f, PFX + "FX_Smoke_White_Small_01", BoundsOf(oil).center + Vector3.up * 1.2f, 1.2f, Hex("9AA4AC"), 0.4f);
            }
            WatchFire(f, g, new Vector3(0, gb.max.y + 0.2f, gb.min.z + 2.5f), 2.2f, 34f, 26f);
        }
        // Towers flanking the gate.
        foreach (int s in new[] { -1, 1 })
        {
            var tw = f.Prop(FBld + "SM_Bld_Corner_Tower_03_Alt_01", g, At(s * (gateHalf + 4.5f), WallZ + 3f), s < 0 ? 90 : 180, 17.5f);
            if (!tw) continue;
            var tb = BoundsOf(tw);
            Icicles(f, g, new Vector3(tb.min.x + 0.6f, tb.max.y - 4f, tb.min.z - 0.1f), new Vector3(tb.max.x - 0.6f, tb.max.y - 4f, tb.min.z - 0.1f), 1.5f);
            WatchFire(f, g, new Vector3(tb.center.x, tb.max.y + 0.2f, tb.center.z), 2.6f, 40f, 30f);
            Cap(f, g, tw, 0.4f, 0.3f);
        }
        // The curtain wall east and west: whole pieces, damaged ones, the breach to the north-east where it fell.
        foreach (int s in new[] { -1, 1 })
        {
            float x = s * (gateHalf + 9f);
            int piece = 0;
            while (Mathf.Abs(x) < 150f)
            {
                bool breach = s > 0 && x > 26f && x < 44f;
                string kind = breach ? (piece % 2 == 0 ? FBld + "SM_Bld_Wall_L_Rubble_01" : FBld + "SM_Bld_Wall_L_Damaged_Double_01")
                                     : Pick(FBld + "SM_Bld_45_Wall_L_01", FBld + "SM_Bld_45_Wall_L_02", FBld + "SM_Bld_45_Wall_L_03", FBld + "SM_Bld_45_Wall_L_01", FBld + "SM_Bld_Wall_L_Damaged_03", FBld + "SM_Bld_Wall_L_Damaged_05");
                var w = f.Prop(kind, g, At(x, WallZ), 180, breach ? R(5f, 7f) : WallH, true);
                if (!w) break;
                var wb = BoundsOf(w);
                if (wb.size.z > wb.size.x * 1.3f) { w.transform.Rotate(0, 90, 0); wb = BoundsOf(w); }
                float width = wb.size.x;
                w.transform.position += new Vector3(x + s * width * 0.5f - wb.center.x, 0, WallZ + wb.extents.z - wb.center.z);
                wb = BoundsOf(w);
                if (!breach)
                {
                    Icicles(f, g, new Vector3(wb.min.x + 0.2f, wb.max.y - 1.0f, wb.min.z - 0.06f), new Vector3(wb.max.x - 0.2f, wb.max.y - 1.0f, wb.min.z - 0.06f), R(0.7f, 1.4f));
                    var bat = f.Prop(Pick(FBld + "SM_Bld_Battlements_Damaged_01", FBld + "SM_Bld_Battlements_Damaged_02", FBld + "SM_Bld_Battlements_01", FBld + "SM_Bld_Battlements_Damaged_03"), g, new Vector3(wb.center.x, wb.max.y - 0.1f, wb.min.z + 0.8f), 180, 1.8f, false);
                    if (bat) { var bb = BoundsOf(bat); if (bb.size.x > 0.1f) bat.transform.localScale *= Mathf.Clamp(width / bb.size.x, 0.6f, 2.5f); }
                    Drift(f, g, new Vector3(wb.center.x, 0, wb.min.z - 1.2f), 0, width * 1.1f, R(2.5f, 4f), R(0.8f, 1.6f));   // snow banked at the foot
                }
                else
                {
                    for (int k = 0; k < 3; k++)
                    {
                        var r = f.Prop(Rubble(), g, new Vector3(wb.center.x + R(-3, 3), 0, wb.min.z - R(1f, 7f)), R(0, 360), R(1.5f, 3.2f));
                        if (r) { Push(r); Cap(f, g, r, 0.25f, 0.2f); }
                    }
                }
                if (piece % 4 == 3 && !breach)
                {
                    var tower = f.Prop(Pick(DRB + "SM_Bld_Ruin_Tower_01", FBld + "SM_Bld_Corner_Tower_03_Alt_01"), g, new Vector3(wb.center.x, 0, WallZ + 2.5f), 180, 17f);
                    if (tower) { var tb = BoundsOf(tower); Cap(f, g, tower, 0.4f, 0.3f); if (Mathf.Abs(wb.center.x) < 80) WatchFire(f, g, new Vector3(tb.center.x, tb.max.y + 0.1f, tb.center.z), 2f, 30f, 18f); }
                }
                x += s * width;
                piece++;
            }
        }
        // The battering ram, broken in front of the portcullis; the dead round it.
        var ramAt = At(5.5f, Rad + Lane + 2.2f);
        var cart = f.Prop(Props + "SM_Prop_Wagon_01_Damaged_01", g, ramAt, 165, 2.2f);
        if (cart)
        {
            var cb = BoundsOf(cart);
            var log = f.Prop(GENV + "SM_Gen_Env_Log_01", g, new Vector3(cb.center.x, cb.max.y - 0.4f, cb.center.z), 165, 1.3f);
            if (log) { var lb = BoundsOf(log); if (lb.size.x > lb.size.z) log.transform.Rotate(0, 90, 0); log.transform.localScale = Vector3.Scale(log.transform.localScale, new Vector3(1, 1, 1.8f)); Cap(f, g, log, 0.15f, 0.08f); }
            Cap(f, g, cart, 0.2f, 0.5f);
        }
        for (int k = 0; k < 5; k++) P(f, Pick(Dead), g, ramAt + Polar(R(0, 360), R(2f, 5f)), R(0, 360), 0.4f, false);
        // Ladders thrown against the wall, some fallen.
        foreach (float x in new[] { -38f, -27f, 21f, 52f, 63f })
        {
            var l = f.Prop(FProps + "SM_Prop_Ladder_02", g, At(x, WallZ - 2.6f), 0, 8.5f);
            if (!l) continue;
            var lb = BoundsOf(l);
            l.transform.RotateAround(new Vector3(lb.center.x, 0, lb.center.z), Vector3.right, R(14f, 20f));
            if (R(0, 1) < 0.35f) l.transform.RotateAround(new Vector3(lb.center.x, 0, lb.center.z), Vector3.forward, R(-12f, 12f));
        }
        f.notes.Add($"Fortress: wall at z {WallZ:0}, gate half-width {gateHalf:0.0}.");
    }

    static void WatchFire(R35FieldKit f, Transform g, Vector3 at, float scale, float range, float power)
    {
        Flame(f, PFX + "FX_Fire_Big_01", at, scale * 0.5f, Fire);
        PointLight(f.lights, "Watch fire", at + Vector3.up * 1.2f + Vector3.back * 2f, Fire, range, power);
    }

    // ------------------------------------------------------------------ the corners

    static void Corners(R35FieldKit f)
    {
        var g = Group(f.architecture, "Corners");
        Vector3 C(float deg, float dist, float lateral) => Polar(deg, Rad + dist) + Polar(deg + 90, lateral);
        // North-west: the siege tower, burnt and broken, fallen against the bank; its ladders and planks round it.
        {
            var t = Group(g, "Siege tower");
            var a = f.Prop(FProps + "SM_Prop_Scaffolding_04_Damaged_01", t, C(315, 12f, 0), 315 + 180, 4.6f);
            if (a) { Push(a); var ab = BoundsOf(a);
                var b2 = f.Prop(FProps + "SM_Prop_Scaffolding_05_Damaged_01", t, new Vector3(ab.center.x, ab.max.y - 0.3f, ab.center.z), 315 + 160, 3.4f);
                if (b2) { var bb = BoundsOf(b2); b2.transform.RotateAround(new Vector3(bb.center.x, bb.min.y, bb.center.z), Polar(315 + 90, 1), 14f); }
                Flame(f, PFX + "FX_Fire_Big_01", new Vector3(ab.center.x, ab.max.y * 0.6f, ab.center.z), 0.9f, Fire);
                PointLight(f.lights, "Burning siege tower", new Vector3(ab.center.x, 3.5f, ab.center.z) - Polar(315, 3f), Fire, 26f, 22f);
            }
            var c = f.Prop(FProps + "SM_Prop_Scaffolding_02_Damaged_01", t, C(315, 8f, 5.5f), 315 + 70, 3.6f);
            if (c) { var cb = BoundsOf(c); c.transform.RotateAround(new Vector3(cb.center.x, cb.min.y, cb.center.z), Polar(315, 1), 62f); c.transform.position += Vector3.up * (BankAt(C(315, 8f, 5.5f)) - BoundsOf(c).min.y - 0.2f); Push(c); }
            for (int k = 0; k < 5; k++) P(f, Pick(Planks), t, C(315, R(3f, 9f), R(-6f, 6f)), R(0, 360), R(0.15f, 0.25f), false);
            for (int k = 0; k < 3; k++) P(f, Pick(Dead), t, C(315, R(3f, 8f), R(-6f, 6f)), R(0, 360), 0.4f, false);
            P(f, FProps + "SM_Prop_Ladder_02", t, C(315, 5f, -4f), 315 + 90, 0.35f, false);
        }
        // North-east: the breach's spill, rubble down to the bank, a crossbow-bolt cart, the dead.
        {
            var t = Group(g, "Breach spill");
            for (int k = 0; k < 8; k++) P(f, Rubble(), t, C(45, R(3f, 11f), R(-7f, 7f)), R(0, 360), R(0.8f, 2.2f));
            var wall = f.Prop(FBld + "SM_Bld_Wall_L_Damaged_07", t, C(45, 10f, -3f), 45 + 180 + 20, 4.5f);
            if (wall) { Push(wall); var wb = BoundsOf(wall); wall.transform.RotateAround(new Vector3(wb.center.x, wb.min.y, wb.center.z), Polar(45 + 90, 1), 18f); Cap(f, t, wall, 0.25f, 0.4f); }
            P(f, FProps + "SM_Prop_Arrow_Basket_01", t, C(45, 5f, 4f), R(0, 360), 1.0f);
            for (int k = 0; k < 4; k++) P(f, Pick(Dead), t, C(45, R(3f, 9f), R(-6f, 6f)), R(0, 360), 0.4f, false);
            Brazier(f, t, C(45, 3.6f, -4f), 1.4f, 12f, 11f);
        }
        // South-west: the siege camp: its catapult, tents, the fire pit, barricades.
        {
            var t = Group(g, "Siege camp");
            var cat = f.Prop(FVeh + "SM_Veh_Catapult_01", t, C(225, 13f, -2f), 45 + R(-10, 10), 5.2f);
            if (cat) { Push(cat); Cap(f, t, cat, 0.2f, 1.2f); }
            foreach (var (dd, lat, tent) in new[] { (11f, 7f, "SM_Bld_Camp_Tent_01"), (16f, -7f, "SM_Bld_Camp_Tent_03") })
            {
                var tn = f.Prop(DRB + tent, t, C(225, dd, lat), 45 + R(-20, 20), 3.8f);
                if (tn) { Push(tn); Cap(f, t, tn, 0.3f, 0.5f); }
            }
            var pit = P(f, Props + "SM_Prop_Fire_Pit_01", t, C(225, 6f, 3f), R(0, 360), 0.6f);
            if (pit) { var pb = BoundsOf(pit); var top = new Vector3(pb.center.x, pb.max.y, pb.center.z); Flame(f, PFX + "FX_Fire_01", top, 0.6f, Fire); PointLight(f.lights, "Camp fire", top + Vector3.up * 1.2f, Fire, 14f, 12f); }
            foreach (var (dd, lat) in new[] { (5f, -4f), (8.5f, -1f), (7f, 6f) })
                Cap(f, t, P(f, Pick(Props + "SM_Prop_Crate_01", Props + "SM_Prop_Barrel_01", FProps + "SM_Prop_Arrow_Basket_01", Props + "SM_Prop_Sack_02"), t, C(225, dd, lat), R(0, 360), R(0.8f, 1.1f)), 0.15f);
            var b = P(f, DR + "Props/SM_Prop_Banner_Damaged_01", t, C(225, 9f, -6f), 45, 5.5f);
        }
        // South-east: the ballista battery frozen in its pit behind a burnt palisade.
        {
            var t = Group(g, "Ballista battery");
            foreach (var (dd, lat, yaw) in new[] { (9f, -3f, 315f + 15f), (12f, 4f, 315f - 10f) })
            {
                var bal = f.Prop(FProps + "SM_Prop_Ballista_01", t, C(135, dd, lat), yaw, 2.4f);
                if (bal) { Push(bal); Cap(f, t, bal, 0.15f, 0.4f); var bb = BoundsOf(bal); Icicles(f, t, new Vector3(bb.min.x, bb.center.y, bb.min.z), new Vector3(bb.max.x, bb.center.y, bb.min.z), 0.4f); }
            }
            var launcher = f.Prop(FVeh + "SM_Veh_Arrow_Launcher_01", t, C(135, 15f, -6f), 315, 3f);
            if (launcher) { Push(launcher); Cap(f, t, launcher, 0.2f, 0.4f); }
            for (int k = 0; k < 6; k++) Stake(f, t, C(135, R(4f, 7f), -8f + k * 3f), R(1.8f, 2.6f));
            for (int k = 0; k < 3; k++) P(f, Pick(Dead), t, C(135, R(3f, 10f), R(-6f, 6f)), R(0, 360), 0.4f, false);
            Torch(f, t, C(135, 3.5f, 4.5f), 135);
        }
    }

    // ------------------------------------------------------------------ beyond: the snowfield, the dead woods, the far mountains

    static void Valley(R35FieldKit f)
    {
        var g = Group(f.architecture, "Field");
        var spots = new List<Vector2>();
        int placed = 0, tries = 0;
        while (placed < 200 && tries++ < 30000)
        {
            float x = R(-150, 150), z = R(-150, 150), d = Edge(x, z);
            if (d < 14f || d > 120f) continue;
            if (z > WallZ - 6f) continue;                                         // the wall's side is the fortress
            if (ToMouth(Bearing(x, z)) < 9f + 40f / Mathf.Max(d, 1)) continue;
            var p = new Vector2(x, z);
            if (spots.Any(q => Vector2.Distance(q, p) < (d < 30 ? 6f : 9f))) continue;
            float h = Mathf.Min(d - 1f, R(5f, 10f) + d * 0.1f);
            float roll = R(0, 1);
            GameObject go;
            if (roll < 0.34f) go = f.Prop(Pick(FEnv + "SM_Env_Tree_Dead_01", FEnv + "SM_Env_Tree_Dead_02", Env + "SM_Env_Tree_Dead_01", DRE + "SM_Env_Tree_Dead_Windswept_01"), g, At(x, z, -0.2f), R(0, 360), h * R(0.75f, 0.95f));
            else if (roll < 0.56f) go = f.Prop(GENV + "SM_Gen_Env_Tree_Pine_0" + Pick("1", "2", "3"), g, At(x, z, -0.2f), R(0, 360), h * R(1.0f, 1.3f));
            else if (roll < 0.72f) go = f.Prop(Rock(), g, At(x, z, -0.4f), R(0, 360), h * R(0.3f, 0.5f));
            else if (roll < 0.84f) go = f.Prop(Barricade(), g, At(x, z), R(0, 360), R(1.2f, 1.7f));
            else if (roll < 0.92f) go = f.Prop(Pick(Props + "SM_Prop_Pyre_Stake_01_Burnt_01", Props + "SM_Prop_Pyre_Stake_02_Burnt_02"), g, At(x, z), R(0, 360), R(2.6f, 3.4f));
            else go = f.Prop(DRB + "SM_Bld_Camp_Tent_0" + Pick("1", "2", "4", "5"), g, At(x, z), R(0, 360), R(3f, 4f));
            if (!go) continue;
            if (go.name.Contains("Rock")) SnowCap(f, g, go);
            var b = BoundsOf(go);
            Drift(f, g, At(x, z), R(0, 360), Mathf.Max(b.size.x, 2.5f) * 1.2f, Mathf.Max(b.size.z, 2f) * 1.1f, Mathf.Min(1.0f, b.size.y * 0.15f + 0.3f));
            if (placed % 9 == 4 && d > 18 && d < 70) Brazier(f, g, At(x + 2f, z - 2f), 1.5f, 16f, 14f);
            spots.Add(p); placed++;
        }
        // The far mountains behind the fortress and round the field.
        foreach (float a in new[] { 0f, 40f, 95f, 150f, 200f, 255f, 315f })
        {
            var go = f.Prop(FEnv + "SM_Env_MountainRange_01", g, Polar(a + R(-8, 8), R(240f, 290f), -3f), a + 180 + R(-20, 20), R(50f, 75f), false);
            if (go) { var b = BoundsOf(go); if (b.size.x < 120) { go.transform.localScale *= 170f / Mathf.Max(b.size.x, b.size.z); FitHeight(go, R(50f, 75f)); } }
        }
        // Heavy snow on the wind, smoke drifting off the wall.
        foreach (var o in Out)
        {
            var side = Vector3.Cross(Vector3.up, o);
            foreach (int hand in new[] { -1, 1 })
            {
                var sn = Flame(f, Fx + "FX_Snow_01", o * (Rad + 12f) + side * hand * 20f + Vector3.up * 12f, 0.9f, Hex("E8EEF4"), 0.8f);
                if (sn) sn.name = "Snowfall";
            }
        }
    }

    // ------------------------------------------------------------------ the floor's litter (no colliders): arrows, the dead, wreck

    static void FloorLitter(R35FieldKit f)
    {
        var g = Group(f.props, "Litter");
        bool Clear(float x, float z, float grave) => Vector3.Distance(At(x, z), At(0, -18)) > 3f && Graves.All(s => Vector3.Distance(s, At(x, z)) > grave);
        // Volleys: arrows standing in the snow in clusters where they fell, leaning the way they flew (from the wall, north).
        int volleys = 0, tries = 0;
        while (volleys < 18 && tries++ < 4000)
        {
            float x = R(-26, 26), z = R(-26, 26);
            if (Edge(x, z) > -2f || !Clear(x, z, 3f)) continue;
            int n = rng.Next(5, 12);
            for (int k = 0; k < n; k++)
            {
                var p = At(x + R(-1.6f, 1.6f), z + R(-1.6f, 1.6f));
                var a = f.Prop("Assets/Synty/AnimationBowCombat/Prefabs/Arrows/Wep_Arrow_Medieval_01", g, p, 0, 0.8f, false);
                if (!a) continue;
                // stand it up (its mesh's longest axis to vertical), then lean it the way it flew (from the wall, north)
                var mf = a.GetComponentInChildren<MeshFilter>();
                if (mf && mf.sharedMesh)
                {
                    var ms = mf.sharedMesh.bounds.size;
                    var axis = ms.x >= ms.y && ms.x >= ms.z ? Vector3.right : ms.y >= ms.z ? Vector3.up : Vector3.forward;
                    var world = mf.transform.TransformDirection(axis);
                    a.transform.rotation = Quaternion.FromToRotation(world, Vector3.up) * a.transform.rotation;
                }
                a.transform.rotation = Quaternion.AngleAxis(R(0f, 360f), Vector3.up) * a.transform.rotation;
                a.transform.rotation = Quaternion.AngleAxis(R(40f, 58f), Quaternion.Euler(0, R(-25f, 25f), 0) * Vector3.right) * a.transform.rotation;
                var b2 = BoundsOf(a);
                a.transform.position += Vector3.up * (-0.2f - b2.min.y);
                b2 = BoundsOf(a);
                if (b2.max.y > 0.52f) a.transform.position += Vector3.down * (b2.max.y - 0.52f);
            }
            volleys++;
        }
        // The dead, wreck, weapons, rubble; low drifts.
        int placed = 0; tries = 0;
        while (placed < 90 && tries++ < 9000)
        {
            float x = R(-28, 28), z = R(-28, 28), d = Edge(x, z);
            if (d > -0.8f || ToMouth(Bearing(x, z)) < 12f && d > -6f || !Clear(x, z, 2.6f)) continue;
            float roll = R(0, 1);
            if (roll < 0.22f) f.Prop(Pick(GENV + "SM_Gen_Env_Rock_Pebbles_01", GENV + "SM_Gen_Env_Rock_Pebbles_02", DRE + "SM_Env_Rock_Small_01", FEnv + "SM_Env_Rubble_Brick_02"), g, At(x, z), R(0, 360), R(0.12f, 0.3f), false);
            else if (roll < 0.4f) f.Prop(Pick(Props + "SM_Prop_Skull_01", FProps + "SM_Prop_Bone_01", FEnv + "SM_Env_Bones_02", FEnv + "SM_Env_Bones_Hand_01", FEnv + "SM_Env_Bones_Ribs_01"), g, At(x, z), R(0, 360), R(0.08f, 0.2f), false);
            else if (roll < 0.56f) f.Prop(Pick(Planks), g, At(x, z), R(0, 360), R(0.08f, 0.14f), false);
            else if (roll < 0.68f) f.Prop(Pick(DRW + "SM_Wep_Shield_02", DRW + "SM_Wep_Shield_04", DRW + "SM_Wep_Axe_Small_01", FProps + "SM_Prop_Chain_Pile_01"), g, At(x, z), R(0, 360), R(0.1f, 0.18f), false);
            else if (roll < 0.86f) { var dd = f.Prop(Pick(Dead), g, At(x, z), R(0, 360), R(0.32f, 0.4f), false); if (dd) { var b = BoundsOf(dd); dd.transform.position += Vector3.up * (-0.08f - b.min.y); } }
            else if (d > -5f) Drift(f, g, At(x, z, 0.001f) - Vector3.up * 0.04f, R(0, 360), R(1.2f, 2.4f), R(0.7f, 1.2f), R(0.06f, 0.14f));
            placed++;
        }
        for (float deg = 5; deg < 360; deg += R(9, 15))
        {
            if (ToMouth(deg) < 11f) continue;
            Drift(f, g, Polar(deg, Rad - R(0.4f, 1.4f)) + Vector3.up * 0.001f, deg + R(-20, 20), R(2.5f, 4.5f), R(1.4f, 2.2f), R(0.1f, 0.2f));
        }
        foreach (var p in new[] { At(-7f, 5f), At(8f, -4f), At(0.5f, 15f), At(-2f, -11f), At(-15f, -6f), At(15f, 7f), At(-12f, 14f), At(13f, -13f), At(0f, 0f) })
            PointLight(f.lights, "Warm bounce", p + Vector3.up * 3.5f, Lamp, 12f, 1.5f, false);
        foreach (var s in Graves)
            PointLight(f.lights, "Cold light in the grave", s + Vector3.up * 0.6f, Rime, 6f, 2.4f, false);
    }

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

    // ------------------------------------------------------------------ overcast winter dusk, heavy snow, fires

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
            l.shadowStrength = 0.7f;
            return l;
        }
        RenderSettings.sun = Sun("Dusk under the cloud", "C4D4E2", 0.72f, new Vector3(34, 215, 0), true);
        Sun("Fire glow off the wall", "FFB060", 0.22f, new Vector3(12, 180, 0), false);
        Sun("Sky fill", "7A94AC", 0.2f, new Vector3(60, 40, 0), false);
        RenderSettings.skybox = Sky(f.key + "_Sky");
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("465A6C");
        RenderSettings.ambientEquatorColor = Hex("3E4A54");
        RenderSettings.ambientGroundColor = Hex("2A3038");
        RenderSettings.reflectionIntensity = 0.25f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Hex("3A4654");
        RenderSettings.fogStartDistance = 70f;
        RenderSettings.fogEndDistance = 300f;
        PostVolume(f.lights, f.key + "_Post", new Grade
        {
            exposure = 0.2f, saturation = 14, contrast = 26,
            shadows = new Vector4(0.96f, 1.0f, 1.06f, 0),
            midtones = new Vector4(1.0f, 1.0f, 1.0f, 0),
            highlights = new Vector4(1.05f, 1.01f, 0.94f, 0),
            bloom = 0.4f, bloomThreshold = 1.0f, bloomScatter = 0.6f, bloomTint = new Color(1f, 0.92f, 0.8f),
            vignette = 0.28f, vignetteColor = Hex("05080C")
        });
    }

    // Overcast dusk: low heavy cloud, steel blue-grey, a dull amber band low in the north where the fortress burns.
    static Material Sky(string name)
    {
        const int W = 2048, H = 1024;
        var px = new Color[W * H];
        for (int v = 0; v < H; v++)
        {
            float el = ((v + .5f) / H - .5f) * Mathf.PI, y = Mathf.Sin(el), rr = Mathf.Cos(el);
            for (int u = 0; u < W; u++)
            {
                float az = (.5f - (u + .5f) / W) * Mathf.PI * 2;
                var d = new Vector3(rr * Mathf.Cos(az), y, rr * Mathf.Sin(az));
                float t = Mathf.Clamp01(y);
                var flat = new Vector3(d.x, 0, d.z).normalized;
                float north = Mathf.Clamp01(Vector3.Dot(flat, Vector3.forward) * 0.5f + 0.5f);
                var horizon = Color.Lerp(Hex("5E6E7C"), Hex("8C7A5E"), SS(0.7f, 1f, north) * 0.7f);
                var c = Color.Lerp(horizon, Hex("3E4E5E"), SS(0.0f, 0.25f, t));
                c = Color.Lerp(c, Hex("1E2A38"), SS(0.3f, 0.9f, t));
                float cloud = Mathf.PerlinNoise(d.x / (y + 0.15f) * 1.1f + 20, d.z / (y + 0.15f) * 1.1f + 50) * 0.7f + Mathf.PerlinNoise(d.x / (y + 0.15f) * 3.3f, d.z / (y + 0.15f) * 3.3f) * 0.3f;
                float cl = SS(0.4f, 0.7f, cloud) * SS(0.0f, 0.06f, y);
                var cloudCol = Color.Lerp(Hex("4A5664"), Hex("6E6A60"), SS(0.65f, 1f, north) * SS(0.3f, 0.02f, t));
                c = Color.Lerp(c, cloudCol, cl * 0.7f);
                if (y < 0) c = Color.Lerp(horizon, Hex("3A4654"), SS(0, -0.15f, y));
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
        var skip = new HashSet<string> { "GroundVisual", "Approach ground", "Siege bank" };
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
        look("close_gate", new Vector3(-6f, 4.5f, 22f), new Vector3(0f, 7f, WallZ + 2f), 55);
        look("close_breach", Polar(45, 22f, 3.4f), new Vector3(34f, 2f, WallZ - 2f), 55);
        look("close_tower", Polar(315, 22f, 3.2f), Polar(315, 41f, 2.5f), 50);
        look("close_camp", Polar(225, 22f, 3.0f), Polar(225, 41f, 1.5f), 50);
        look("close_battery", Polar(135, 22f, 3.2f), Polar(135, 40f, 1f), 50);
        look("close_floor", new Vector3(-12f, 2.6f, -12f), new Vector3(-4f, 0f, -3f), 55);
        look("close_arrows", new Vector3(5f, 2.2f, -6f), new Vector3(9f, 0f, 0f), 50);
        look("close_grave", Graves[1] + new Vector3(3.5f, 2.4f, -3f), Graves[1], 50);
    }
}
