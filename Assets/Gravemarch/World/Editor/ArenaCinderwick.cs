using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static R35FieldKit;
using static WorldKit;
using Object = UnityEngine.Object;

/// Arena conversion 1 of 6 (2026-12-04): Cinderwick stops being a march road and becomes an Arena like the Cinder Seat.
/// The burnt market square of a forge-town held by the Hex coven: soot-black cobbles, charred house shells on every side,
/// witch pyres, sickly green-gold witchfire against orange house fires. The fighting floor stays flat and clear (the
/// Cinder Seat's camera rule), the dressing climbs away from the rim, and four streets (N, E, S, W) are the portal mouths.
/// Build:  Tools\RunUnity.ps1 -Method ArenaCinderwick.Build      Shots: ArenaCinderwick.Shots (Logs/arena_cinderwick/work)
public static class ArenaCinderwick
{
    const string Scene = "Battle_Cinderwick";
    internal const string WorkDir = "Logs/arena_cinderwick/work";
    const string Bld = DFA + "Building/", Props = DFA + "Props/", Env = DFA + "Environment/", Fx = DFA + "FX/";
    const string FBld = DFO + "Buildings/", FProps = DFO + "Props/", FEnv = DFO + "Environment/", FFx = DFO + "FX/";
    const string PFX = "Assets/Synty/PolygonParticleFX/Prefabs/";
    const string DirtMaterial = "Assets/Synty/PolygonGeneric/Materials/Generic_Dirt.mat";
    const float Half = 30f, Chamfer = 8f, Mouth = 4f, Street = 10f;
    static readonly Vector3[] Out = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
    static readonly string[] Compass = { "N", "E", "S", "W" };
    // Witchfire: sickly green-gold (MarchLandBuilder.Witch), never violet. House fire: the warm key of the square.
    static readonly Color Witch = Hex("B8C43C"), WitchHot = Hex("D8E05A"), HouseFire = Hex("FF8A3A"), Ember = Hex("FFB46A");
    static readonly Vector3[] Scars = { At(-16, 15), At(16, 14), At(-20, -2), At(20, -3), At(-11, -20), At(11, -21) };

    // Signed distance to the cut-corner court (positive outside).
    static float Edge(float x, float z) => Mathf.Max(Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - Half, (Mathf.Abs(x) + Mathf.Abs(z) - (2 * Half - Chamfer)) * 0.70710678f);
    static Vector3 Corner(int i, float inset = 0)
    {
        float h = Half + inset, a = h - Chamfer - inset * 0.58578644f;
        return (i % 8) switch
        {
            0 => At(-a, h), 1 => At(a, h), 2 => At(h, a), 3 => At(h, -a),
            4 => At(a, -h), 5 => At(-a, -h), 6 => At(-h, -a), _ => At(-h, a)
        };
    }
    static float N(float x, float z, float f, float ox, float oz) => Mathf.PerlinNoise(x * f + ox, z * f + oz);

    [MenuItem("Gravemarch/Arenas/Build Cinderwick")]
    public static void Build()
    {
        var f = new R35FieldKit("Cinderwick", "cinderwick", "Cinderwick", "Arena", 41207, "A41");
        Directory.CreateDirectory(WorkDir);
        Ground(f);
        Rim(f);
        Streets(f);
        Houses(f);
        Corners(f);
        var townSites = Skyline(f);
        FloorLitter(f);
        Surroundings(f, townSites);
        Markers(f);
        Night(f);
        var errors = CameraRule(f);
        if (f.bm.stairSpawns.Length != 4 || f.bm.stairFeet.Length != 4 || f.bm.archerSpots.Length != 6 || f.bm.graveSpawns.Length != 6 || !f.bm.edgeSpawns.SequenceEqual(f.bm.stairSpawns))
            errors.Add("Arena marker contract incomplete");
        if (f.bm.IsRoad) errors.Add("Cinderwick still has a road route");
        Physics.SyncTransforms();
        foreach (Transform m in f.markers)
            if (!Physics.Raycast(m.position + Vector3.up, Vector3.down, out var hit, 2, 1) || Mathf.Abs(hit.point.y) > 0.02f)
                errors.Add("No level floor under " + m.name);
        // The hero never leaves the square: every ray out of it, at knee and chest height, meets a blocker (layer 0 or
        // the player-only ward on layer 2) before the street ends.
        int leaks = 0;
        foreach (var from in new[] { Vector3.zero, At(0, -18), At(20, 12), At(-22, -10) })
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
        if (leaks > 0) errors.Add($"Containment: {leaks} rays leave the square");
        f.Finish("cinderwick", errors, WorkDir);
    }

    // ------------------------------------------------------------------ ground

    // The square's cobbles; outside the rim they break into ash, cinders and the street setts.
    static (Color albedo, Color glow) Surface(float x, float z, FloorCracks cracks, FloorCracks halo)
    {
        float d = Edge(x, z);
        float n = N(x, z, 0.21f, 31, 77), n2 = N(x, z, 0.067f, 5, 13), grit = N(x, z, 3.1f, 42, 12), big = N(x, z, 0.031f, 91, 3);
        // Cobbles: small setts, uneven courses, some fired-brick red, soot in every joint.
        float course = Mathf.Floor((z + n * 0.18f) / 0.29f);
        float width = 0.34f + 0.2f * Mathf.PerlinNoise(course * 1.93f + 11, 7.3f);
        float joint = Slab(x + 0.16f * n + 0.05f * grit, z + 0.1f * n, width, 0.29f, 0.048f, out float tone);
        var stone = Color.Lerp(Hex("5A4A3A"), Hex("76624C"), tone * 0.35f + n * 0.65f);
        if (tone > 0.93f) stone = Color.Lerp(stone, Hex("6E442E"), 0.45f);            // fired brick mended in
        else if (tone < 0.025f) stone = Color.Lerp(stone, Hex("2A2018"), 0.55f);       // a stone burnt out, ash in the hole
        // worn lighter where carts ran; darker in the hollows
        stone *= (0.84f + 0.24f * grit) * (0.9f + 0.22f * SS(0.35f, 0.7f, N(x, z, 0.12f, 66, 4)));
        var c = Color.Lerp(Hex("1A1512"), stone, joint);
        // Soot: drifts of black ash blown across the square from the houses.
        float soot = SS(0.55f, 0.78f, n2 * 0.65f + big * 0.35f) * 0.48f;
        soot = Mathf.Max(soot, SS(-6f, 1.5f, d) * 0.55f);
        c = Color.Lerp(c, Hex("15110E") * (0.8f + 0.4f * grit), soot);
        // Pale ash flecks only in patches (warm, never a grey wash).
        c = Color.Lerp(c, Hex("7A6A58"), SS(0.70f, 0.86f, N(x, z, 0.9f, 7, 61)) * 0.22f * (1 - soot));
        // The great burn where the witch-pyre stood.
        float r = Mathf.Sqrt(x * x + z * z);
        float burn = SS(5.6f, 2.0f, r + (n - 0.5f) * 2.4f);
        c = Color.Lerp(c, Hex("1C1410") * (0.8f + 0.5f * grit), burn * 0.72f);
        // Witchfire seams: a narrow hot core in a wider charred, faintly lit margin (embers, not lightning).
        float margin = halo.Sample(x, z, grit);
        c = Color.Lerp(c, Hex("0E0A08"), margin * 0.6f);
        float glow = Mathf.Max(cracks.Sample(x, z, grit) * 0.6f, margin * 0.16f * (0.5f + grit));
        // The six grave scars: charred blots that still smoulder with witchfire.
        foreach (var s in Scars)
        {
            float ds = Vector2.Distance(new Vector2(x, z), new Vector2(s.x, s.z)) + (N(x, z, 0.9f, s.x, s.z) - 0.5f) * 2.2f + (grit - 0.5f) * 0.5f;
            c = Color.Lerp(c, Hex("120D0A"), SS(2.6f, 0.9f, ds) * 0.85f);
            glow = Mathf.Max(glow, SS(1.3f, 0.2f, ds) * SS(0.42f, 0.72f, N(x, z, 2.3f, 3, 9) * 0.6f + grit * 0.4f) * 0.7f);
        }
        // Outside the rim: ash ground, cinders and the four cobbled streets.
        if (d > -0.5f)
        {
            float street = 0;
            for (int i = 0; i < 4; i++)
            {
                var o = Out[i];
                float along = x * o.x + z * o.z, across = Mathf.Abs(x * o.z - z * o.x);
                street = Mathf.Max(street, SS(Mouth + 1.6f, Mouth + 0.2f, across + (n - 0.5f) * 1.5f) * SS(Half - 2, Half + 1, along));
            }
            var ash = Color.Lerp(Hex("2A221C"), Hex("44382C"), n2 * 0.7f + grit * 0.3f);
            ash = Color.Lerp(ash, Hex("17120F"), SS(0.45f, 0.7f, big) * 0.7f);
            ash = Color.Lerp(ash, Hex("3E3322"), SS(0.62f, 0.8f, N(x, z, 0.35f, 17, 3)) * 0.5f);  // scorched turf
            var outside = Color.Lerp(ash, c, street * 0.85f);
            c = Color.Lerp(c, outside, SS(-0.5f, 1.8f, d + (grit - 0.5f) * 0.8f));
            glow *= 1 - SS(0, 2, d);
        }
        var g = Color.Lerp(Witch, WitchHot, glow) * glow;
        c = Color.Lerp(c, Color.Lerp(Hex("6E7424"), Hex("A6AE3A"), glow), glow * 0.75f);
        return (c, g);
    }

    static FloorCracks WitchSeams(float w)
    {
        var f = new FloorCracks();
        // (Seams were tried and read as lightning from the game camera: none.)
        return f;
    }

    static void Ground(R35FieldKit f)
    {
        var seams = WitchSeams(1.15f); var halo = WitchSeams(4.5f);
        // The square and its rim: 72 m at 2048 px (3.5 cm a pixel).
        const float S = 72f;
        var court = f.Grid("Square", 72, 72, (u, v) => At((u - 0.5f) * S, (v - 0.5f) * S));
        f.PaintFloor(court, new Vector2(S, S), "SquareCobbles", "SquareWitchfire", 2048, 2048, (u, v) =>
        {
            float x = (u - 0.5f) * S, z = (v - 0.5f) * S;
            return Surface(x, z, seams, halo);
        }, "Square");
        // One continuous ash surface covers the battle camera's far ground and rolls into low hills beyond town.
        const float A = 380f;
        var apron = f.Grid("Town", 100, 100, (u, v) =>
        {
            float x = (u - 0.5f) * A, z = (v - 0.5f) * A;
            float hills = N(x, z, 0.028f, 19, 57) * 0.75f + N(x, z, 0.067f, 3, 21) * 0.25f;
            float rise = SS(70f, 138f, Mathf.Sqrt(x * x + z * z));
            return At(x, z, -0.03f + rise * (0.6f + 10f * SS(0.33f, 0.76f, hills)));
        });
        var dirt = AssetDatabase.LoadAssetAtPath<Material>(DirtMaterial);
        if (!dirt)
            throw new FileNotFoundException("Missing owned Synty dirt material", DirtMaterial);

        const float DirtTileSize = 6f;
        Vector2 townTiles = Vector2.one * (A / DirtTileSize);
        // Keep the painted streets and ash drifts. Tile the owned dirt maps over them at ground scale.
        var town = f.PaintFloor(apron, new Vector2(A, A), "TownAsh", null, 2048, 2048, (u, v) =>
        {
            float x = (u - 0.5f) * A, z = (v - 0.5f) * A;
            var s = Surface(x, z, seams, halo);
            return (s.albedo, Color.black);
        }, "Town", detailOffset: -townTiles * 0.5f);
        town.SetTexture("_DetailAlbedoMap", dirt.GetTexture("_Albedo_Map"));
        town.SetTexture("_DetailNormalMap", dirt.GetTexture("_Normal_Map"));
        town.SetTextureScale("_DetailAlbedoMap", townTiles);
        town.SetTextureScale("_DetailNormalMap", townTiles);
        town.SetFloat("_DetailAlbedoMapScale", 0.25f);
        town.SetFloat("_DetailNormalMapScale", 0.75f);
        town.DisableKeyword("_DETAIL_MULX2");
        town.EnableKeyword("_DETAIL_SCALED");
        EditorUtility.SetDirty(town);

        var visuals = f.ground.Cast<Transform>().Where(t => t.name == "GroundVisual").ToArray();
        visuals[0].name = "GroundVisual";            // the square (R40-style tools read the fighting floor by this name)
        visuals[1].name = "Town ground";
        // Under the skyline, continue the same dirt at the same scale on the far ground.
        const float FarSize = 900f;
        var far = f.Grid("FarAsh", 4, 4, (u, v) => At((u - 0.5f) * FarSize, (v - 0.5f) * FarSize, -0.12f));
        Vector2 farTiles = Vector2.one * (FarSize / DirtTileSize);
        var farMat = new Material(dirt);
        farMat.SetColor("_BaseColor", new Color(0.5f, 0.44f, 0.36f));
        farMat.SetFloat("_Smoothness", 0.05f);
        farMat.SetTextureScale("_Albedo_Map", farTiles);
        farMat.SetTextureScale("_Normal_Map", farTiles);
        farMat.SetTextureOffset("_Albedo_Map", -farTiles * 0.5f);
        farMat.SetTextureOffset("_Normal_Map", -farTiles * 0.5f);
        f.MeshObject("Far ash", f.ground, far, f.Asset("FarAsh", farMat, ".mat"));
        f.GroundBox(Vector3.zero, At(100, 100, 2));
        f.notes.Add("Ground: 72 m square, 380 m ash apron and 900 m far dirt; ground box 100 m.");
    }

    // ------------------------------------------------------------------ the rim: blockers, kerb, low debris

    static void Rim(R35FieldKit f)
    {
        var rim = Group(f.architecture, "Rim");
        for (int i = 0; i < 8; i++)
        {
            var a = Corner(i);
            var b = Corner(i + 1);
            var d = (b - a).normalized;
            var outward = Vector3.Cross(d, Vector3.up).normalized;   // corners run clockwise seen from above
            if (Vector3.Dot(outward, (a + b) * 0.5f) < 0) outward = -outward;
            var mid = (a + b) / 2;
            bool mouth = i % 2 == 0;
            // Blockers: the hero never leaves the square. Mouths close with the player-only ward (layer 2).
            if (mouth)
            {
                f.Wall("Rim_" + i, a, mid - d * Mouth, 0.7f, 2.2f);
                f.Wall("Ward_" + i, mid - d * Mouth, mid + d * Mouth, 0.7f, 2.2f, 2);
                f.Wall("Rim_" + i, mid + d * Mouth, b, 0.7f, 2.2f);
            }
            else f.Wall("Rim_" + i, a, b, 0.7f, 2.2f);
            // Posts seal the mitred corners (two boxes meeting at 135 degrees leave a sliver).
            var post = Group(f.blockers, "B_Post_" + i);
            post.position = a + Vector3.up * 1.1f;
            post.gameObject.isStatic = true;
            post.gameObject.AddComponent<BoxCollider>().size = new Vector3(1.3f, 2.2f, 1.3f);

            // A broken kerb of fire-blackened stone traces the edge (the rim reads without a single sign).
            float len = Vector3.Distance(a, b);
            int n = Mathf.CeilToInt(len / 2.6f);
            float yaw = Quaternion.LookRotation(d).eulerAngles.y;
            for (int k = 0; k < n; k++)
            {
                float t = (k + 0.5f) / n;
                var p = Vector3.Lerp(a, b, t);
                if (mouth && Mathf.Abs((t - 0.5f) * len) < Mouth + 1.0f) continue;
                if (R(0, 1) < 0.18f) continue;                                          // gaps: a ruin, not a wall
                f.Fit(Pick(FEnv + "SM_Env_Rubble_Pile_01", FEnv + "SM_Env_Rubble_Pile_02", FEnv + "SM_Env_Rubble_Pile_03", FBld + "SM_Bld_Wall_Rubble_Flat_01"), rim,
                    p + outward * R(0.55f, 0.9f) - Vector3.up * 0.12f, At(R(0.7f, 1.0f), len / n * R(0.85f, 1.05f), R(0.3f, 0.45f)), yaw + R(-4, 4), shadow: false);
            }
            // Behind the kerb: barricades, burnt rubble, crates and the dead, kept under the camera's slope.
            int m = Mathf.Max(2, Mathf.RoundToInt(len / 4.5f));
            for (int k = 0; k < m; k++)
            {
                float t = (k + R(0.2f, 0.8f)) / m;
                if (mouth && Mathf.Abs((t - 0.5f) * len) < Mouth + 1.8f) continue;
                var p = Vector3.Lerp(a, b, t);
                float roll = R(0, 1);
                if (roll < 0.28f)
                    P(f, Props + Pick("SM_Prop_Barricade_01", "SM_Prop_Barricade_02", "SM_Prop_Barricade_03", "SM_Prop_Barricade_04"), rim, p + outward * R(2.0f, 2.6f), yaw + R(-12, 12) + (R(0, 1) < 0.5f ? 180 : 0), R(1.3f, 1.7f));
                else if (roll < 0.56f)
                    P(f, Props + Pick("SM_Prop_Rubble_Pile_Burnt_01", "SM_Prop_Rubble_Pile_Burnt_02", "SM_Prop_Rubble_Pile_Burnt_03"), rim, p + outward * R(1.4f, 2.4f), R(0, 360), R(0.7f, 1.2f));
                else if (roll < 0.72f)
                    P(f, FEnv + Pick("SM_Env_Rubble_Plank_01", "SM_Env_Rubble_Plank_02", "SM_Env_Rubble_Plank_03", "SM_Env_Rubble_Brick_01", "SM_Env_Rubble_Brick_03"), rim, p + outward * R(1.0f, 2.0f), R(0, 360), R(0.4f, 0.8f), false);
                else if (roll < 0.86f)
                {
                    var q = p + outward * R(2.0f, 2.8f);
                    P(f, Props + Pick("SM_Prop_Barrel_01", "SM_Prop_Crate_01", "SM_Prop_Crate_02", "SM_Prop_Sack_02", "SM_Prop_Barrel_Open_01"), rim, q, R(0, 360), R(0.8f, 1.2f));
                    P(f, Props + Pick("SM_Prop_Sack_01", "SM_Prop_Sack_03", "SM_Prop_Crate_02"), rim, q + d * R(0.9f, 1.3f) + outward * R(-0.3f, 0.4f), R(0, 360), R(0.5f, 0.8f));
                }
                else
                    P(f, Props + Pick("SM_Prop_Body_Burnt_01", "SM_Prop_Body_Burnt_02", "SM_Prop_Body_Burnt_03", "SM_Prop_Body_Burnt_04", "SM_Prop_Body_Burnt_05"), rim, p + outward * R(0.8f, 1.6f), R(0, 360), R(0.3f, 0.5f), false);
            }
        }
    }


    // Places a prop and keeps it under the camera's slope: a long piece lying across the rim is turned along it, then
    // anything still too close (or reaching onto the floor) is pushed straight out from the square.
    static GameObject P(R35FieldKit f, string path, Transform group, Vector3 at, float yaw, float height, bool shadow = true)
    {
        var go = f.Prop(path, group, at, yaw, height, shadow);
        if (!go) return null;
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
        for (int k = 0; k < 12; k++)
        {
            var b = BoundsOf(go);
            float gap = Need(b) - Near(b);
            if (gap <= 0) break;
            var o = new Vector3(b.center.x, 0, b.center.z);
            float e = Edge(o.x, o.z), ex = Edge(o.x + 0.1f, o.z) - e, ez = Edge(o.x, o.z + 0.1f) - e;
            var outward = new Vector3(ex, 0, ez).normalized;
            if (outward.sqrMagnitude < 0.5f) outward = o.normalized;
            go.transform.position += outward * (gap + 0.05f);
        }
        return go;
    }


    // A pack fire, tinted, scaling with its transform (the Cinder Seat's braziers do the same).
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

    // ------------------------------------------------------------------ the four streets (portal mouths)

    static void Streets(R35FieldKit f)
    {
        for (int i = 0; i < 4; i++)
        {
            var dir = Out[i];
            var side = Vector3.Cross(Vector3.up, dir);
            float yaw = i * 90;
            var t = Group(f.architecture, "Street " + Compass[i]);
            // Blockers: the street walls and the barricade at its end; enemies walk in through the ward.
            foreach (int hand in new[] { -1, 1 })
                f.Wall($"Street_{Compass[i]}_{(hand < 0 ? "L" : "R")}", dir * Half + side * (hand * (Mouth + 0.4f)), dir * (Half + Street) + side * (hand * (Mouth + 0.4f)), 0.8f, 2.2f);
            f.Wall($"Street_{Compass[i]}_End", dir * (Half + Street) - side * (Mouth + 0.8f), dir * (Half + Street) + side * (Mouth + 0.8f), 0.8f, 2.2f);
            // The street's end: a cart dragged across it and a pile of burnt timber.
            f.Prop(Props + "SM_Prop_Wagon_01_Damaged_01", t, dir * (Half + Street + 1.6f) + side * R(-1.5f, 1.5f), yaw + 90 + R(-14, 14), 2.4f);
            f.Prop(Props + Pick("SM_Prop_Rubble_Pile_Burnt_01", "SM_Prop_Rubble_Pile_Burnt_03"), t, dir * (Half + Street + 0.4f) + side * (Mouth - 0.6f) * (R(0, 1) < 0.5f ? 1 : -1), R(0, 360), 1.6f);
            // Witchfire on iron at the street mouths: the coven's lamps (green-gold, the Hex Domain's colour).
            foreach (int hand in new[] { -1, 1 })
            {
                var p = dir * (Half + 2.4f) + side * (hand * (Mouth + 1.9f));
                var bowl = P(f, Props + "SM_Prop_Brazier_01", t, p, R(0, 360), 1.6f);
                if (!bowl) continue;
                var top = new Vector3(p.x, BoundsOf(bowl).max.y - 0.1f, p.z);
                var fire = Flame(f, FFx + "FX_SpiritFire_01", top, 0.085f, Witch, 0.75f);
                Flame(f, FFx + "FX_Fire_01", top, 0.35f, WitchHot, 0.6f);
                if (fire) fire.name = "Witchfire";
                PointLight(f.lights, "Witchfire brazier", top + Vector3.up * 0.6f - dir * 0.8f, Witch, 11f, 9f);
            }
        }
    }

    // ------------------------------------------------------------------ house shells round the square

    // What is left of a house: a front of wall modules with a door, side walls, fallen beams, burnt rubble; most still
    // burn inside and throw their light on the square. Front foot at `at`, local +z points away from the square.
    static void Shell(R35FieldKit f, Transform group, Vector3 at, float yaw, bool burning, int bays, bool storey)
    {
        const float s = 1.3f; float m = 2.5f * s; var rot = Quaternion.Euler(0, yaw, 0);
        Vector3 W(float lx, float ly, float lz) => at + rot * new Vector3(lx, ly, lz);
        var t = Group(group, "House shell");
        string[] front = { "SM_Bld_Wall_Ruin_07", "SM_Bld_Wall_Window_03", "SM_Bld_Wall_Ruin_05", "SM_Bld_Wall_Ruin_06", "SM_Bld_Wall_Ruin_07", "SM_Bld_Wall_Ruin_04" };
        float half = (bays - 1) * 0.5f;
        int door = rng.Next(bays);
        for (int i = 0; i < bays; i++)
        {
            float lx = (i - half) * m;
            f.Model(Bld + (i == door ? "SM_Bld_Wall_Door_Ruin_01" : Pick(front)), t, W(lx, -0.25f, 0), yaw, scale: s);
            // the back wall, taller: a second storey survives only away from the square
            f.Model(Bld + Pick("SM_Bld_Wall_Ruin_07", "SM_Bld_Wall_Ruin_05", "SM_Bld_Wall_Window_03", "SM_Bld_Wall_Ruin_06"), t, W(lx, -0.25f, 2 * m), yaw + 180, scale: s);
            if (storey && R(0, 1) < 0.7f)
                f.Model(Bld + Pick("SM_Bld_Wall_Ruin_06", "SM_Bld_Wall_Ruin_End_02", "SM_Bld_Wall_Ruin_End_04", "SM_Bld_Wall_Ruin_05"), t, W(lx, -0.25f + 3f * s, 2 * m), yaw + 180, scale: s);
        }
        foreach (int sd in new[] { -1, 1 })
            for (int j = 0; j < 2; j++)
            {
                if (R(0, 1) < 0.15f) continue;
                f.Model(Bld + Pick("SM_Bld_Wall_Ruin_07", "SM_Bld_Wall_Ruin_04", "SM_Bld_Wall_Ruin_05", "SM_Bld_Wall_Window_03"), t, W(sd * (half + 0.5f) * m, -0.25f, (j + 0.5f) * m), yaw + 90, scale: s);
                if (storey && j == 1 && R(0, 1) < 0.6f)
                    f.Model(Bld + Pick("SM_Bld_Wall_Ruin_End_02", "SM_Bld_Wall_Ruin_End_04", "SM_Bld_Wall_Ruin_06"), t, W(sd * (half + 0.5f) * m, -0.25f + 3f * s, (j + 0.5f) * m), yaw + 90, scale: s);
            }
        // Charred rafters fallen across the house, the floor of the upper room in the rubble.
        for (int k = 0; k < 2 + bays / 2; k++)
            f.Model(Bld + Pick("SM_Bld_Beam_Broken_01", "SM_Bld_Beam_01"), t, W(R(-half * m, half * m), R(1.0f, 2.6f), R(0.8f, 2.0f) * m), yaw + R(-40, 40), R(5, 35), 1.4f);
        if (storey)
            f.Model(Bld + Pick("SM_Bld_Roof_Ruin_Straight_02", "SM_Bld_Roof_Ruin_Straight_04", "SM_Bld_Roof_Ruin_End_01"), t, W(R(-0.5f, 0.5f) * m, 3f * s + 0.3f, 1.6f * m), yaw + 180, R(-8, 8), s);
        f.Prop(Props + Pick("SM_Prop_Rubble_Pile_Burnt_01", "SM_Prop_Rubble_Pile_Burnt_02", "SM_Prop_Rubble_Pile_Burnt_03"), t, W(R(-half, half) * m, 0, m * 1.1f), R(0, 360), R(1.6f, 2.4f), false);
        f.Prop(Props + Pick("SM_Prop_Rubble_Pile_Burnt_02", "SM_Prop_Rubble_Pile_Burnt_03"), t, W((door - half) * m, 0, R(-1.3f, -0.6f)), R(0, 360), R(0.6f, 0.9f), false);
        if (!burning) return;
        var p = W(R(-half, half) * m * 0.6f, 0.3f, m * 0.95f);
        var fire = Flame(f, FFx + Pick("FX_Fire_Large_01", "FX_Fire_Huge_01"), p, R(0.8f, 1.0f), Hex("FF8A3A"), 1f);
        if (fire) fire.name = "House fire";
        // The light leans out of the door onto the cobbles: the warm side of the square.
        PointLight(f.lights, "House fire", W((door - half) * m, 2.6f, -1.2f), R(0, 1) < 0.5f ? HouseFire : Hex("FF7430"), 21f, R(30, 38));
        var smoke = f.Fx(Fx + "FX_Smoke_Large_01", p + Vector3.up * 5f, 1.3f, Hex("2B2420"), 0.7f);
        if (smoke) smoke.name = "House smoke";
    }

    static void Houses(R35FieldKit f)
    {
        var g = Group(f.architecture, "Houses");
        // Two houses on every straight side, one each side of the street mouth.
        for (int i = 0; i < 4; i++)
        {
            var dir = Out[i];
            var side = Vector3.Cross(Vector3.up, dir);
            float yaw = Quaternion.LookRotation(dir).eulerAngles.y;   // local +z away from the square
            foreach (int hand in new[] { -1, 1 })
            {
                float lateral = hand * R(13.5f, 15.5f);
                int bays = 3;
                bool burning = (i + (hand > 0 ? 1 : 0)) % 3 != 1;
                Shell(f, g, dir * (Half + 4.6f + R(0, 0.8f)) + side * lateral, yaw + R(-6, 6), burning, bays, true);
            }
        }
    }

    // ------------------------------------------------------------------ the four corners: set pieces

    static void Corners(R35FieldKit f)
    {
        var g = Group(f.architecture, "Corners");
        Vector3 C(int chamfer, float dist, float lateral)
        {
            var a = Corner(chamfer); var b = Corner(chamfer + 1);
            var mid = (a + b) / 2; var o = mid.normalized; var s = Vector3.Cross(Vector3.up, o);
            return mid + o * dist + s * lateral;
        }
        // North-east: the witch pyre. A burnt pyre among the stakes, still smouldering green-gold.
        {
            var t = Group(g, "Witch pyre");
            var p = C(1, 7.5f, 0);
            var pyre = P(f, Props + "SM_Prop_Pyre_02_Burnt_01", t, p, 35, 2.2f);
            if (pyre) { var pb = BoundsOf(pyre); p = new Vector3(pb.center.x, 0, pb.center.z); }
            var fire = Flame(f, FFx + "FX_SpiritFire_01", p + Vector3.up * 0.6f, 0.2f, Witch, 0.75f);
            if (fire) fire.name = "Witchfire pyre";
            PointLight(f.lights, "Witchfire pyre", p + Vector3.up * 1.8f - p.normalized * 2.5f, Witch, 14f, 14f);
            foreach (var (dd, lat, h) in new[] { (3.6f, -3.8f, 3.0f), (4.4f, 3.6f, 3.2f), (9.5f, -4.6f, 3.4f), (10.5f, 4.0f, 3.6f), (12.5f, 0.6f, 3.8f) })
                P(f, Props + Pick("SM_Prop_Pyre_Stake_01_Burnt_01", "SM_Prop_Pyre_Stake_01_Burnt_02", "SM_Prop_Pyre_Stake_02_Burnt_01", "SM_Prop_Pyre_Stake_02_Burnt_03"), t, C(1, dd, lat), R(0, 360), h);
            P(f, Props + "SM_Prop_Body_Pile_Burnt_01", t, C(1, 3.0f, 0.8f), 70, 0.6f, false);
        }
        // North-west: the town gallows and a gibbet.
        {
            var t = Group(g, "Gallows");
            P(f, Props + "SM_Prop_Gallows_01_Body_01", t, C(7, 7.2f, 0.5f), 45, 4.6f);
            P(f, Props + "SM_Prop_Gibbet_01_Body_02", t, C(7, 5.0f, -4.2f), 120, 3.6f);
            P(f, Props + "SM_Prop_Gibbet_01_Damaged_01", t, C(7, 10.0f, 4.6f), 200, 3.8f);
            P(f, Props + Pick("SM_Prop_Skull_Pile_01", "SM_Prop_Bone_Pile_01"), t, C(7, 2.6f, 1.2f), R(0, 360), 0.5f, false);
            PointLight(f.lights, "Gallows torch", C(7, 4.5f, 2.5f) + Vector3.up * 2.2f, Ember, 10f, 10f);
            P(f, Props + "SM_Prop_Torch_02", t, C(7, 4.5f, 2.5f), 0, 2.2f);
            Flame(f, PFX + "FX_Fire_Small_02", C(7, 4.5f, 2.5f) + Vector3.up * 2.15f, 0.5f, HouseFire);
        }
        // South-east: the town well and an overturned cart.
        {
            var t = Group(g, "Well");
            P(f, Props + "SM_Prop_Well_01", t, C(3, 5.6f, -1.2f), 15, 2.6f);
            P(f, Props + "SM_Prop_Wagon_01_Damaged_01", t, C(3, 10.5f, 3.2f), 130, 2.4f);
            P(f, Props + "SM_Prop_Barrel_01", t, C(3, 3.0f, 3.0f), 0, 0.95f);
            P(f, Props + "SM_Prop_Barrel_Open_01", t, C(3, 3.4f, 4.1f), 40, 0.9f);
            Flame(f, PFX + "FX_Fire_Small_02", C(3, 10.5f, 3.2f) + Vector3.up * 0.6f, 1.2f, HouseFire);
            PointLight(f.lights, "Cart fire", C(3, 9.0f, 2.6f) + Vector3.up * 1.6f, HouseFire, 13f, 16f);
        }
        // South-west: the forge, cold furnace mouth, anvil-side cauldron, a weapon rack.
        {
            var t = Group(g, "Forge");
            var p = C(5, 9.5f, 0);
            var furnace = P(f, FProps + "SM_Prop_Fireplace_01", t, p, Quaternion.LookRotation(-p.normalized).eulerAngles.y, 4.4f);
            if (furnace)
            {
                var fb = BoundsOf(furnace); p = new Vector3(fb.center.x, 0, fb.center.z);
                Flame(f, FFx + "FX_Fire_Large_01", p - p.normalized * 0.6f + Vector3.up * 0.4f, 0.8f, Hex("FF7A30"));
                PointLight(f.lights, "Forge mouth", p - p.normalized * 2.6f + Vector3.up * 1.6f, Hex("FF7A30"), 15f, 26f);
            }
            P(f, FProps + "SM_Prop_Cauldron_02", t, C(5, 3.6f, -3.4f), 40, 1.2f);
            P(f, Props + "SM_Prop_Rack_Weapon_01", t, C(5, 4.6f, 3.8f), 20, 2.0f);
            P(f, FProps + "SM_Prop_Chain_Pile_01", t, C(5, 2.2f, 0.6f), R(0, 360), 0.35f, false);
        }
    }

    // ------------------------------------------------------------------ the burnt town beyond

    static List<Vector2> Skyline(R35FieldKit f)
    {
        var g = Group(f.architecture, "Burnt town");
        using var ground = new GroundSnap(f.ground.Find("Town ground"));
        var spots = new List<Vector2>();
        int placed = 0, tries = 0;
        while (placed < 96 && tries++ < 12000)
        {
            float x = R(-110, 110), z = R(-110, 110), d = Edge(x, z);
            if (d < 15f || d > 82f) continue;
            var p = new Vector2(x, z);
            bool street = false;
            for (int i = 0; i < 4; i++) { var o = Out[i]; if (Mathf.Abs(x * o.z - z * o.x) < 7f && x * o.x + z * o.z > 0) street = true; }
            if (street || spots.Any(q => Vector2.Distance(q, p) < (d < 30 ? 8f : 11f))) continue;
            float yaw = YawTo(x, z, 0, 0) + 180 + R(-25, 25), h = Mathf.Min(d - 1f, R(5f, 9f) + d * 0.08f);
            float roll = R(0, 1);
            GameObject go;
            if (roll < 0.42f) go = f.Prop(Pick(Bld + "SM_Bld_Ruin_01", Bld + "SM_Bld_Ruin_02", Bld + "SM_Bld_Ruin_03", Bld + "SM_Bld_Ruin_04", Bld + "SM_Bld_Ruin_05", FEnv + "SM_Env_Ruin_01", FEnv + "SM_Env_Ruin_03", FEnv + "SM_Env_Ruin_04"), g, At(x, z, -0.2f), yaw, h);
            else if (roll < 0.72f) go = f.Prop(Pick(Env + "SM_Env_Tree_Dead_01", Env + "SM_Env_Tree_Dead_02", Env + "SM_Env_Tree_Dead_04", FEnv + "SM_Env_Tree_Dead_01", FEnv + "SM_Env_Tree_Dead_02"), g, At(x, z, -0.2f), R(0, 360), h * R(0.9f, 1.25f));
            else if (roll < 0.86f) go = f.Prop(Props + Pick("SM_Prop_Pyre_Stake_01_Burnt_02", "SM_Prop_Pyre_Stake_02_Burnt_02", "SM_Prop_Pyre_Stake_02_Burnt_04"), g, At(x, z), R(0, 360), R(3.2f, 4.2f));
            else go = f.Prop(Props + Pick("SM_Prop_Rubble_Pile_Burnt_01", "SM_Prop_Rubble_Pile_Burnt_02"), g, At(x, z), R(0, 360), R(1.6f, 2.8f), false);
            if (!go) continue;
            if (!ground.TrySeat(go, 0.18f))
            {
                Object.DestroyImmediate(go);
                continue;
            }
            if (placed % 6 == 1 && d < 60 && ground.TryHeight(At(x, z), out float y))
            {
                Flame(f, FFx + Pick("FX_Fire_Large_01", "FX_Fire_01"), At(x, z, y + 0.3f), R(1.0f, 1.5f), HouseFire);
                PointLight(f.lights, "Town fire", At(x, z, y + 3f), Pick(HouseFire, Hex("FF6A28")), 24f, 30f);
                f.Fx(Fx + "FX_Smoke_Large_01", At(x, z, y + 1.6f), 1.8f, Hex("473224"), 0.58f);
            }
            spots.Add(p); placed++;
        }
        // The coven's chapel to the north, behind the gate street: a burnt nave with witchfire inside.
        {
            var t = Group(g, "Coven chapel");
            float z = Half + 26f;
            foreach (int hand in new[] { -1, 1 })
            {
                for (int k = 0; k < 3; k++)
                    f.Model(Bld + Pick("SM_Bld_Wall_Window_Tall_02", "SM_Bld_Wall_Window_Tall_03"), t, At(hand * 6.5f, z + k * 5.2f, -0.2f), hand * 90, scale: 1.6f);
            }
            f.Model(Bld + "SM_Bld_Wall_Archway_01", t, At(0, z - 2.4f, -0.2f), 0, scale: 1.8f);
            f.Model(Bld + "SM_Bld_Wall_Window_Huge_01", t, At(0, z + 15.5f, -0.2f), 180, scale: 1.5f);
            var p = At(0, z + 7f, 0.4f);
            Flame(f, FFx + "FX_SpiritFire_01", p, 0.45f, Witch, 0.75f);
            f.Fx(Fx + "FX_Smoke_Large_01", p + Vector3.up * 9f, 2.2f, Hex("2A2A1A"), 0.6f);
            PointLight(f.lights, "Witchfire in the chapel", p + Vector3.up * 3f, Witch, 26f, 40f);
            PointLight(f.lights, "Witchfire on the nave", At(0, z - 4f, 5f), WitchHot, 16f, 12f);
        }
        // Ash and embers in the air over the square.
        // Embers lift off the burning houses (not over the floor, where they would read as confetti from above).
        foreach (var o in Out)
            Flame(f, R35FieldKit.DR + "FX/FX_Dust_Embers_Large_01", o * (Half + 9f) + Vector3.Cross(Vector3.up, o) * 14f + Vector3.up * 3f, 0.5f, Ember, 0.6f);
        return spots;
    }

    static void Surroundings(R35FieldKit f, List<Vector2> townSites)
    {
        using var ground = new GroundSnap(f.ground.Find("Town ground"));
        var streets = Group(f.architecture, "Burnt street yards");
        var skyline = Group(f.architecture, "Distant town and ridges");

        GameObject Seat(GameObject prop, float sink)
        {
            if (!prop) return null;
            if (ground.TrySeat(prop, sink)) return prop;
            Object.DestroyImmediate(prop);
            return null;
        }

        GameObject Prop(string path, Transform group, Vector3 at, float yaw, float height, float sink = 0.12f)
            => Seat(f.Prop(path, group, at, yaw, height, false), sink);

        // Dress either side of the four street ends. Put another burnt shell where there is room behind each yard.
        for (int i = 0; i < Out.Length; i++)
        {
            var dir = Out[i];
            var side = Vector3.Cross(Vector3.up, dir);
            float yaw = i * 90f;
            int hand = i % 2 == 0 ? 1 : -1;
            var yard = dir * (Half + 13.5f) + side * (hand * 7.8f);
            Prop(Props + "SM_Prop_Wagon_01_Damaged_01", streets, yard, yaw + hand * 24f, R(1.8f, 2.3f));
            Prop(Props + "SM_Prop_Rubble_Pile_Burnt_03", streets, yard + dir * 3f + side * (hand * 2.2f), yaw + R(-30, 30), 0.9f);
            var gateSide = dir * (Half + 15.5f) - side * (hand * 7.8f);
            Prop(Bld + "SM_Bld_Fence_Cemetary_02", streets, gateSide + dir * 1.5f, yaw + 90f + R(-10, 10), 1.5f);
            var bowl = Prop(FProps + "SM_Prop_Brazier_02", streets, gateSide - side * (hand * 1.8f), yaw, 1.4f);
            if (bowl)
            {
                var b = BoundsOf(bowl);
                var top = At(b.center.x, b.center.z, b.max.y - 0.12f);
                Flame(f, PFX + "FX_Fire_Small_02", top, 0.4f, HouseFire, 0.8f);
                Flame(f, Fx + "FX_Fire_Embers_01", top, 0.48f, Ember, 0.65f);
                PointLight(f.lights, "Street yard brazier", top + Vector3.up * 0.35f, HouseFire, 7f, 5f, false);
            }

            foreach (int flank in new[] { -1, 1 })
                for (int row = 0; row < 4; row++)
                {
                    var site = dir * (Half + 20f + row * 4.5f) + side * (flank * (12f + row * 2f));
                    if (i == 0 && Mathf.Abs(site.x) < 17f) continue;  // leave the chapel's nave clear
                    var p = new Vector2(site.x, site.z);
                    if (townSites.Any(q => (q - p).sqrMagnitude < 49f)) continue;
                    var house = Prop(Bld + Pick("SM_Bld_Ruin_01", "SM_Bld_Ruin_02", "SM_Bld_Ruin_03"), streets,
                        site, yaw + R(-18, 18), R(5.5f, 8.5f), 0.24f);
                    if (!house) continue;
                    townSites.Add(p);
                    Prop(Props + "SM_Prop_Rubble_Pile_Burnt_01", streets, site - dir * 3.2f, R(0, 360), 1.1f);
                    break;
                }
        }

        // Stagger the tall masonry and the rough ridge behind it in every direction around Camera C.
        for (int i = 0; i < 12; i++)
        {
            float angle = i * 30f + R(-8, 8);
            var outward = Quaternion.Euler(0, angle, 0) * Vector3.forward;
            var side = Vector3.Cross(Vector3.up, outward);
            var towerAt = outward * R(68f, 92f) + side * R(-4f, 6f);
            string masonry = i % 3 == 0
                ? FBld + "SM_Bld_Wall_L_Damaged_04"
                : FBld + Pick("SM_Bld_Corner_Tower_02", "SM_Bld_Corner_Tower_03_Alt_01");
            Seat(f.Fit(masonry, skyline, towerAt, At(R(5f, 10f), R(4f, 8f), R(10f, 20f)), angle + R(-25, 25), shadow: false), 0.36f);

            var ridgeAt = outward * R(102f, 137f) - side * R(6f, 17f);
            Seat(f.Fit(Env + Pick("SM_Env_BackgroundHill_01", "SM_Env_BackgroundHill_02", "SM_Env_Rock_Cliff_03", "SM_Env_Rock_Cliff_05"),
                skyline, ridgeAt, At(R(29f, 49f), R(15f, 29f), R(12f, 24f)), angle + R(-24, 24), shadow: false), 0.8f);

            if (i % 3 == 1) continue;
            var chimneyAt = outward * R(59f, 81f) + side * R(8f, 15f);
            var chimney = Prop(FProps + "SM_Prop_Fireplace_01", skyline, chimneyAt, angle + 180f, R(6f, 10f), 0.32f);
            if (!chimney) continue;
            var b = BoundsOf(chimney);
            var smoke = f.Fx(Fx + "FX_Smoke_Large_01", At(b.center.x, b.center.z, b.max.y - 0.35f), 1f, Hex("725039"), 0.62f);
            if (!smoke) continue;
            smoke.name = "Chimney smoke";
            foreach (var ps in smoke.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.maxParticles = 48;
                main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 14f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.65f, 1.3f);
                var shape = ps.shape;
                shape.radius = 0.7f;
                shape.angle = 12f;
                var flow = ps.velocityOverLifetime;
                flow.enabled = true;
                flow.space = ParticleSystemSimulationSpace.World;
                flow.x = 0.26f;
                flow.z = 0.12f;
                var emission = ps.emission;
                emission.rateOverTime = 2.2f;
            }
        }
    }

    // ------------------------------------------------------------------ low litter on the floor (no colliders)

    static void FloorLitter(R35FieldKit f)
    {
        var g = Group(f.props, "Litter");
        int placed = 0, tries = 0;
        while (placed < 34 && tries++ < 3000)
        {
            float x = R(-29, 29), z = R(-29, 29), d = Edge(x, z);
            // Mostly near the rim and the burnt houses; the middle of the square stays clean for the fight.
            if (d > -0.8f || d < -7f || Vector3.Distance(At(x, z), At(0, -18)) < 5f) continue;
            if (Out.Any(o => Mathf.Abs(x * o.z - z * o.x) < Mouth + 1.5f && x * o.x + z * o.z > 20)) continue;
            f.Prop(Pick(Props + "SM_Prop_Skull_01", Props + "SM_Prop_Skull_03", FEnv + "SM_Env_Rubble_Plank_01", FEnv + "SM_Env_Rubble_Plank_02",
                FEnv + "SM_Env_Rubble_Brick_02", FEnv + "SM_Env_Bones_02", Props + "SM_Prop_Bones_Rotten_01", Props + "SM_Prop_Skull_02"),
                g, At(x, z), R(0, 360), R(0.12f, 0.36f), false);
            placed++;
        }
        // Smoulder over each grave scar: low witchfire, faint.
        foreach (var s in Scars)
        {
            var fx = Flame(f, FFx + "FX_SpiritFire_01", s + Vector3.up * 0.05f, 0.07f, Witch, 0.6f);
            if (fx) fx.name = "Scar smoulder";
            PointLight(f.lights, "Witchfire under the scar", s + Vector3.up * 0.6f, Witch, 6f, 3.2f, false);
        }
    }

    // ------------------------------------------------------------------ markers (the Cinder Seat's arena contract)

    static void Markers(R35FieldKit f)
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
        bm.route = new Transform[0];
        bm.ambushSpawns = new Transform[0];
    }

    // ------------------------------------------------------------------ night: cold moon, warm fires, witchfire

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
            l.shadowStrength = 0.78f;
            return l;
        }
        RenderSettings.sun = Sun("Moon through the smoke", "A8BCD4", 0.66f, new Vector3(42, 150, 0), true);
        Sun("Town fire rim", "FF8C42", 0.42f, new Vector3(14, 20, 0), false);
        Sun("Witchfire bounce", "A8B448", 0.10f, new Vector3(30, 260, 0), false);
        RenderSettings.skybox = WorldSky.BuildSmoke(f.key + "_Sky");
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("343E4A");
        RenderSettings.ambientEquatorColor = Hex("4A3828");
        RenderSettings.ambientGroundColor = Hex("261B12");
        RenderSettings.reflectionIntensity = 0.18f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Hex("4B3020");
        RenderSettings.fogStartDistance = 58f;
        RenderSettings.fogEndDistance = 168f;
        PostVolume(f.lights, f.key + "_Post", new Grade
        {
            exposure = 0.55f, saturation = 16, contrast = 20,
            shadows = new Vector4(0.96f, 1.0f, 1.06f, 0),
            midtones = new Vector4(1.02f, 1.0f, 0.97f, 0),
            highlights = new Vector4(1.05f, 1.0f, 0.93f, 0),
            bloom = 0.34f, bloomThreshold = 1.0f, bloomScatter = 0.55f, bloomTint = new Color(1f, 0.93f, 0.82f),
            vignette = 0.28f, vignetteColor = Hex("070503")
        });
    }

    // The Cinder Seat's rule: nothing taller than 0.5 m on the floor; within 15 m outside the rim nothing taller than
    // its distance from it, so the high camera never loses the hero behind dressing.
    static List<string> CameraRule(R35FieldKit f)
    {
        var bad = new List<string>();
        int examined = 0;
        foreach (var r in f.root.GetComponentsInChildren<MeshRenderer>())
        {
            if (!r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
            var b = r.bounds;
            if (b.max.y <= 0 || r.name == "GroundVisual" || r.name == "Town ground") continue;
            float near = Edge(Mathf.Clamp(0, b.min.x, b.max.x), Mathf.Clamp(0, b.min.z, b.max.z));
            examined++;
            if (near <= 0 && b.max.y > 0.55f || near > 0 && near < 15 && b.max.y > Mathf.Max(0.6f, near * 1.1f) + 0.3f)
                bad.Add($"Camera rule: {r.name} at {b.center:F1}, nearest edge {near:F2} m, top {b.max.y:F2} m");
        }
        f.notes.Add($"Camera rule: {examined} renderers, {bad.Count} violations.");
        foreach (var b in bad) f.notes.Add(b);
        // Report only: the review shots decide; a handful of over-height beams is a warning, a wall of them an error.
        return bad.Count > 25 ? new List<string> { $"Camera rule: {bad.Count} violations" } : new List<string>();
    }

    // ------------------------------------------------------------------ review renders (editor, game cameras)

    [MenuItem("Gravemarch/Arenas/Render Cinderwick and references")]
    public static void Shots()
    {
        string pass = Environment.GetEnvironmentVariable("GM_ARENA_PASS");
        if (string.IsNullOrWhiteSpace(pass)) pass = "pass1";
        string scenes = Environment.GetEnvironmentVariable("GM_ARENA_SCENES");
        var list = string.IsNullOrWhiteSpace(scenes) ? new[] { Scene } : scenes.Split(',');
        bool old = ShaderUtil.allowAsyncCompilation;
        try
        {
            ShaderUtil.allowAsyncCompilation = false;
            foreach (var s in list) Review(s.Trim(), Path.Combine(WorkDir, pass));
        }
        finally { ShaderUtil.allowAsyncCompilation = old; }
    }

    static void Review(string scene, string dir)
    {
        var sc = EditorSceneManager.OpenScene(SceneDir + scene + ".unity", OpenSceneMode.Single);
        var bm = sc.GetRootGameObjects().Select(g => g.GetComponent<BattleMarkers>()).FirstOrDefault(b => b);
        var temp = new GameObject("Review only") { hideFlags = HideFlags.DontSave };
        var owned = new List<Object>();
        try
        {
            var cam = Group(temp.transform, "Review camera").gameObject.AddComponent<Camera>();
            cam.tag = "MainCamera"; cam.allowHDR = true; cam.nearClipPlane = 0.1f; cam.farClipPlane = 620; cam.clearFlags = CameraClearFlags.Skybox;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            Vector3 c = bm ? bm.centre : Vector3.zero, start = bm && bm.heroStart ? bm.heroStart.position : c;
            float rad = bm ? bm.radius : 28f;
            var hero = Figure(temp.transform, WorldKit.Hex("BCA783"), 1.8f, owned);
            var foes = Enumerable.Range(0, 7).Select(i => Figure(temp.transform, WorldKit.Hex("5A3A30"), 1.9f, owned)).ToArray();
            SimulateParticles(6);
            WarmUp(cam, dir);
            string key = scene.Replace("Battle_", "");
            void Place(Vector3 p)
            {
                hero.position = p;
                for (int i = 0; i < foes.Length; i++)
                {
                    float a = i * 51f * Mathf.Deg2Rad;
                    foes[i].position = p + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (2.6f + (i % 3) * 1.4f);
                }
            }
            void High(string id, Vector3 p, Vector3 face)
            {
                Place(p);
                R35FieldShots.GamePose(cam, p, Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg, true);
                Shot(cam, dir, key + "_" + id);
            }
            void Look(string id, Vector3 eye, Vector3 at, float fov)
            {
                cam.fieldOfView = fov;
                cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
                Shot(cam, dir, key + "_" + id);
            }
            High("high_start", start, (c - start).sqrMagnitude > 1 ? (c - start).normalized : Vector3.forward);
            High("high_mid", c + Vector3.right * 3, Vector3.forward);
            High("high_edge_n", c + Vector3.forward * (rad - 4), Vector3.forward);
            High("high_edge_e_out", c + Vector3.right * (rad - 3), Vector3.right);
            High("high_edge_w_in", c + Vector3.left * (rad - 5), Vector3.right);
            High("high_corner", c + new Vector3(-17, 0, 17), new Vector3(-1, 0, 1).normalized);
            if (scene == Scene) CameraCSweep(cam, c, rad, Place, id => Shot(cam, dir, key + "_" + id));
            Place(c + Vector3.forward * 200);
            Look("wide", c + new Vector3(-38, 34, -46), c + Vector3.forward * 4, 50);
            Look("wide_b", c + new Vector3(44, 26, 30), c + new Vector3(-6, 0, -4), 50);
            Look("third_n", start + new Vector3(0.4f, 1.6f, -5), start + new Vector3(0, 2.2f, 30), 60);
            Look("edge_low", c + new Vector3(18, 2.2f, 20), c + new Vector3(26, 2.5f, 34), 55);
            if (scene == Scene)
            {
                Look("close_pyre", new Vector3(23.5f, 2.6f, 21.5f), new Vector3(31f, 1.2f, 31f), 50);
                Look("close_house", new Vector3(9f, 3.2f, 24f), new Vector3(14.5f, 2.2f, 35.5f), 50);
                Look("close_mouth", new Vector3(0f, 4.5f, 18f), new Vector3(0f, 1.0f, 31f), 55);
            }
        }
        finally
        {
            Object.DestroyImmediate(temp);
            foreach (var o in owned) if (o) Object.DestroyImmediate(o);
        }
    }

    // CameraRig style C at its far zoom. Each of the eight rim shots looks out of the arena.
    internal static void CameraCSweep(Camera cam, Vector3 centre, float radius, Action<Vector3> place, Action<string> capture)
    {
        cam.fieldOfView = 58f;
        for (int yaw = 0; yaw < 360; yaw += 45)
        {
            var forward = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            var feet = centre + forward * (radius - 4f);
            place(feet);
            var rotation = Quaternion.Euler(37.5f, yaw, 0);
            var focus = feet + Vector3.up + forward * 2.5f;
            cam.transform.SetPositionAndRotation(focus + rotation * Vector3.back * 18f, rotation);
            capture($"camc_rim_{yaw:000}");
        }
    }


    // Review only: a lineup of candidate pack pieces under plain light, to pick the burnt-town kit by eye.
    public static void Lineup()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        string[] names = {
            Bld+"SM_Bld_Wall_Ruin_01", Bld+"SM_Bld_Wall_Ruin_02", Bld+"SM_Bld_Wall_Ruin_03", Bld+"SM_Bld_Wall_Ruin_04", Bld+"SM_Bld_Wall_Ruin_05", Bld+"SM_Bld_Wall_Ruin_06", Bld+"SM_Bld_Wall_Ruin_07",
            Bld+"SM_Bld_Wall_Ruin_End_01", Bld+"SM_Bld_Wall_Ruin_End_02", Bld+"SM_Bld_Window_Village_01", Bld+"SM_Bld_Window_Village_02", Bld+"SM_Bld_Wall_Window_03", Bld+"SM_Bld_Wall_Door_Ruin_01", Bld+"SM_Bld_Wall_Door_Ruin_02",
            Bld+"SM_Bld_Wall_Brick_Greeble_01", Bld+"SM_Bld_Ruin_01", Bld+"SM_Bld_Ruin_02", Bld+"SM_Bld_Ruin_03", Bld+"SM_Bld_Ruin_04", Bld+"SM_Bld_Ruin_05", FEnv+"SM_Env_Ruin_01",
            FEnv+"SM_Env_Ruin_02", FEnv+"SM_Env_Ruin_03", FEnv+"SM_Env_Ruin_04", FEnv+"SM_Env_Ruin_05", FBld+"SM_Bld_Wall_Rubble_Flat_01", FEnv+"SM_Env_Rubble_Pile_01", FEnv+"SM_Env_Rubble_Pile_02",
            FEnv+"SM_Env_Rubble_Brick_02", Bld+"SM_Bld_Railing_01_Damaged_01", Bld+"SM_Bld_Fence_Cemetary_01", FBld+"SM_Bld_Railing_Spikes_01", Props+"SM_Prop_Boarded_Wood_02", Props+"SM_Prop_Barricade_03", FBld+"SM_Bld_Base_Wall_Half_01",
        };
        var root = new GameObject("Lineup").transform;
        var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.2f; sun.transform.rotation = Quaternion.Euler(40, 150, 0);
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.45f);
        var cam = new GameObject("Cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.2f, 0.2f, 0.22f); cam.orthographic = true;
        ShaderUtil.allowAsyncCompilation = false;
        for (int page = 0; page < 5; page++)
        {
            foreach (Transform c in root.Cast<Transform>().ToArray()) Object.DestroyImmediate(c.gameObject);
            var batch = names.Skip(page * 7).Take(7).ToArray();
            if (batch.Length == 0) break;
            for (int i = 0; i < batch.Length; i++)
            {
                var go = Put(batch[i], root, new Vector3(i * 9f, 0, 0), 180);
                if (go) FitHeight(go, Mathf.Min(BoundsOf(go).size.y, 7f));
            }
            cam.orthographicSize = 6f; cam.transform.SetPositionAndRotation(new Vector3(27, 5, -40), Quaternion.Euler(8, 0, 0));
            cam.aspect = 16f / 9;
            Shot(cam, Path.Combine(WorkDir, "lineup"), "lineup_" + page);
            File.WriteAllLines(Path.Combine(WorkDir, "lineup", "lineup_" + page + ".txt"), batch.Select(Path.GetFileName));
        }
    }


    // Quick editor test: 300 dealt marches; every Hex territory (Cinderwick field) fights on Battle_Cinderwick, and
    // nothing else does. MarchDeal is internal to the game assembly, so it is reached by reflection.
    public static void DealCheck()
    {
        var deal = typeof(BattleMarkers).Assembly.GetType("Gravemarch.Core.MarchDeal");
        var m = deal.GetMethod("Deal", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        int own = 0, wrong = 0, total = 0;
        for (int seed = 1; seed <= 300; seed++)
            foreach (var t in (System.Collections.IEnumerable)m.Invoke(null, new object[] { new System.Random(seed) }))
            {
                var ty = t.GetType();
                int field = (int)ty.GetField("field").GetValue(t);
                string scene = (string)ty.GetField("scene").GetValue(t);
                total++;
                bool cw = (MarchLand.Field)field == MarchLand.Field.Cinderwick;
                if (cw && scene == "Cinderwick") own++;
                else if (cw || scene == "Cinderwick") wrong++;
            }
        Debug.Log($"[ArenaCinderwick] DealCheck: {total} territories, {own} Cinderwick on its own arena, {wrong} wrong");
        if (own == 0 || wrong != 0) throw new InvalidOperationException("DealCheck failed");
        Debug.Log("[ArenaCinderwick] DealCheck PASS");
    }


    /// The proof player for this conversion (never Build/ or Build_previous/).
    public static void Player() => Gravemarch.CoreEditor.GMCoreBuild.BuildExe(false, "Builds/Player_arena_cinderwick/Gravemarch.exe");

    static Transform Figure(Transform parent, Color color, float height, List<Object> owned)
    {
        var t = Group(parent, "Figure");
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.transform.SetParent(t, false);
        Object.DestroyImmediate(body.GetComponent<Collider>());
        body.transform.localScale = new Vector3(height * 0.38f, height / 2, height * 0.38f);
        body.transform.localPosition = Vector3.up * (height / 2);
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        owned.Add(m);
        m.SetColor("_BaseColor", color);
        body.GetComponent<Renderer>().sharedMaterial = m;
        return t;
    }
}
