using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static R35FieldKit;
using static WorldKit;
using static ArenaDemon;

/// The Chained Ring (Hex). Indigo basalt flags with umber joints, scattered rune carvings and scorched stone.
/// The great ring stands beyond the north rim, chained to the rock and lit by sulphur fire.
/// Build: Tools\RunUnity.ps1 -Method ArenaRing.Build   (all three: ArenaDemon.BuildAll)
public static class ArenaRing
{
    static readonly Color Sulphur = Hex("D8C040"), FireGold = Hex("FFB45A"), MoonBlue = Hex("A0C5F2");
    static readonly Vector3[] Graves = { Polar(60, 13), Polar(300, 13), Polar(110, 21), Polar(250, 21), Polar(25, 21), Polar(335, 21) };
    static readonly string[] Thorns = { FEnv + "SM_Env_Thorns_01", FEnv + "SM_Env_Thorns_02", FEnv + "SM_Env_Thorns_03", FEnv + "SM_Env_Thorns_04", FEnv + "SM_Env_Thorns_05", FEnv + "SM_Env_Thorns_06", FEnv + "SM_Env_Thorns_07" };
    static readonly string[] Flags = { Props + "SM_Prop_Flag_Witch_01", Props + "SM_Prop_Flag_Witch_02", Props + "SM_Prop_Flag_Witch_03", Props + "SM_Prop_Flag_Witch_Damaged_01", Props + "SM_Prop_Flag_Witch_Damaged_02", Props + "SM_Prop_Flag_Witch_Damaged_03", Props + "SM_Prop_Flag_Witch_Damaged_04" };
    static string Cliff() => Pick(DRE + "SM_Env_Rock_Cliff_01", DRE + "SM_Env_Rock_Cliff_02", DRE + "SM_Env_Rock_Cliff_03");
    static R35FieldKit current;

    public static void Build()
    {
        var f = new R35FieldKit("ChainedRing", "chainedring", "The Chained Ring", "Arena", 53301, "A53");
        current = f;
        System.IO.Directory.CreateDirectory(WorkDir);
        Ground(f, "RingFloor", Surface, Grounds, 0.22f);
        RimWalls(f);
        Bank(f, BankPaint);
        Runes(f);
        Rubble(f);

        // Account for the 26 draws the old rune layout made before the seeded rim dressing.
        for (int i = 0; i < 26; i++)
            rng.Next(79);

        HellRim(f);
        Lanes(f, LaneDress, 3.2f);
        TheRing(f);
        Beyond(f);
        UseBasaltRockMaterials(f);
        FloorLights(f);
        Markers(f, At(0, -13), At(0, 13), Graves, new[] { 30f, 70f, 140f, 220f, 290f, 330f }, 27.3f);
        Night(f, new NightLook
        {
            key = "FFB45A", keyPower = 0.60f, keyEuler = new Vector3(50, 150, 0),
            rim = "D8C040", rimPower = 0.42f, rimEuler = new Vector3(17, 195, 0),
            fill = "A0C5F2", fillPower = 0.36f, fillEuler = new Vector3(42, 24, 0),
            ambSky = "405572", ambEquator = "394D61", ambGround = "2D251A", fog = "13282D", fogStart = 40f, fogEnd = 175f, reflection = 0.20f,
            skyTop = "06090C", skyHorizon = "13282D", skyGlow = "563C1A", glowBearing = 0, glowWidth = 0.3f,
            grade = new Grade
            {
                exposure = 0.65f, saturation = 15, contrast = 10,
                shadows = new Vector4(0.98f, 1.0f, 1.04f, 0), highlights = new Vector4(1.04f, 1.01f, 0.93f, 0),
                bloom = 0.5f, bloomThreshold = 1.0f, bloomScatter = 0.62f, bloomTint = new Color(1f, 0.92f, 0.72f),
                vignette = 0.22f, vignetteColor = Hex("03060A")
            }
        });
        Finish(f, "chainedring", probes: new[] { Vector3.zero, At(0, -13), At(19, 12), At(-21, -9) });
    }

    // ------------------------------------------------------------------ the floor: basalt flags and scorched stone

    static (Color albedo, Color glow) Surface(float x, float z)
    {
        float d = Edge(x, z);
        float grit = N(x, z, 3.4f, 42, 12), fine = N(x, z, 1.1f, 17, 64), mid = N(x, z, 0.2f, 31, 77), big = N(x, z, 0.035f, 91, 3);
        // Irregular basalt slabs with warm umber joints.
        float be = CellEdge(x + (fine - 0.5f) * 0.25f, z + (grit - 0.5f) * 0.1f, 1.8f, 23, out float tone);
        var stone = Color.Lerp(Hex("23344B"), Hex("39516C"), tone * 0.5f + mid * 0.3f + fine * 0.2f);
        stone = Color.Lerp(stone, Hex("465F78"), SS(0.75f, 0.95f, grit) * 0.3f);
        stone = Color.Lerp(stone, Hex("131C2B"), SS(0.6f, 0.85f, big * 0.6f + mid * 0.4f) * 0.4f);
        var c = Color.Lerp(Hex("403021"), stone, SS(0.0f, 0.06f, be));
        c = Color.Lerp(c, Hex("57402B"), SS(0.0f, 0.02f, be) * (1 - SS(0.02f, 0.06f, be)) * 0.4f);

        // Scorch scars break across individual flags around the grave spawns.
        var sample = new Vector2(x, z);
        foreach (var s in Graves)
        {
            float ds = Vector2.Distance(sample, new Vector2(s.x, s.z));
            if (ds > 3.6f) continue;
            ds += (N(x, z, 0.8f, s.x, s.z) - 0.5f) * 2.2f;
            float soot = SS(2.5f, 0.7f, ds) * (0.65f + fine * 0.3f);
            c = Color.Lerp(c, Hex("151817"), soot);
        }

        c *= 0.92f + 0.16f * big;
        if (d > -0.5f)
        {
            var scree = Color.Lerp(Hex("202A35"), Hex("35444D"), fine * 0.6f + grit * 0.4f);
            scree = Color.Lerp(scree, Hex("3A2A1C"), SS(0.6f, 0.8f, N(x, z, 0.3f, 44, 4)) * 0.4f);
            var outside = Color.Lerp(scree, c, LaneF(x, z) * 0.95f);
            c = Color.Lerp(c, outside, SS(-0.5f, 2.5f, d + (grit - 0.5f) * 1.2f));
        }
        return (c, Color.black);
    }

    static Color Grounds(float x, float z)
    {
        float d = Edge(x, z);
        if (d < 16f) return Surface(x, z).albedo;
        float fine = N(x, z, 1.1f, 17, 64), mid = N(x, z, 0.08f, 3, 3);
        var rock = Color.Lerp(Hex("151F2A"), Hex("303D46"), mid * 0.6f + fine * 0.4f);
        rock = Color.Lerp(rock, Hex("3A2A1C"), SS(0.65f, 0.85f, N(x, z, 0.05f, 33, 71)) * 0.35f);
        var near = Surface(Mathf.Clamp(x, -60, 60), Mathf.Clamp(z, -60, 60)).albedo;
        return Color.Lerp(near, rock, SS(16f, 22f, d));
    }

    static Color BankPaint(float x, float z, float deg, float dd)
    {
        float a = N(x, z, 0.3f, 3, 3), b = N(x, z, 1.2f, 9, 9), g = N(x, z, 4f, 21, 21);
        var c = Color.Lerp(Hex("1C2934"), Hex("354750"), a * 0.55f + b * 0.3f + g * 0.15f);
        c = Color.Lerp(c, Hex("3A2A1C"), SS(0.62f, 0.8f, N(x, z, 0.25f, 33, 7)) * 0.5f);
        return c;
    }

    // ------------------------------------------------------------------ floor dressing

    static void Runes(R35FieldKit f)
    {
        var g = Group(f.props, "Runes");
        int count = 0;
        foreach (var (symbol, p, yaw, scale) in new[]
        {
            ("07", At(-7, -18), 35f, 1.2f), ("16", At(8, -8), 112f, 1.15f),
            ("43", At(-9, 3), 70f, 1.3f), ("44", At(3, 15), 162f, 1.2f),
            ("50", At(16, -3), 24f, 1.1f), ("53", At(-15, 14), 125f, 1.15f)
        })
        {
            var go = f.Model(DRR + "SM_Rune_Symbol_" + symbol, g, p, yaw, 90, scale);
            if (!go) continue;
            foreach (var renderer in go.GetComponentsInChildren<Renderer>())
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            go.transform.position += Vector3.up * (0.025f - BoundsOf(go).max.y);
            count++;
        }
        f.notes.Add($"Runes: {count} flush carvings (Dungeon Realms rune symbols, laid flat).");
    }

    static void Rubble(R35FieldKit f)
    {
        var g = Group(f.props, "Floor rubble");
        foreach (var (p, yaw) in new[] { (At(-20, -13, -0.02f), 35f), (At(22, 7, -0.02f), 110f), (At(-8, 24, -0.02f), 225f) })
        {
            f.Fit(DRE + "SM_Env_Rock_Small_02", g, p, new Vector3(0.55f, 0.19f, 0.46f), yaw);
            f.Fit(DRE + "SM_Env_Rock_Small_04", g, p + Polar(yaw, 0.66f), new Vector3(0.31f, 0.11f, 0.25f), yaw + 47f);
        }
    }

    static void UseBasaltRockMaterials(R35FieldKit f)
    {
        const string materials = "Assets/Synty/PolygonDungeonRealms/Materials/Alts/";
        var stock = AssetDatabase.LoadAssetAtPath<Material>(materials + "PolygonDungeonRealms_01_A.mat");
        var basalt = AssetDatabase.LoadAssetAtPath<Material>(materials + "PolygonDungeonRealms_01_C.mat");
        if (!stock || !basalt || basalt.shader != stock.shader)
        {
            Debug.LogWarning("The Chained Ring could not find the matching Dungeon Realms rock colourway.");
            return;
        }

        // Apply the darker atlas colourway to rock instances. Other props share this atlas.
        foreach (var rock in f.root.GetComponentsInChildren<Transform>())
        {
            if (!rock.name.StartsWith("SM_Env_Rock_", System.StringComparison.Ordinal)) continue;
            foreach (var renderer in rock.GetComponentsInChildren<MeshRenderer>())
            {
                if (renderer.sharedMaterial == stock)
                    renderer.sharedMaterial = basalt;
            }
        }
    }

    // ------------------------------------------------------------------ the rim: hell fence between hell pillars, the coven's dressing

    static void HellRim(R35FieldKit f)
    {
        var rim = Group(f.architecture, "Hell rim");
        // the fence: panels on a circle just past the bank's crest, pillars between them
        const float FenceR = Rad + 2.6f;
        for (int q = 0; q < 4; q++)
        {
            float a0 = q * 90 + 11f, a1 = q * 90 + 79f;
            float arc = (a1 - a0) * Mathf.Deg2Rad * FenceR;
            int n = Mathf.Max(3, Mathf.RoundToInt(arc / 3.6f));
            for (int k = 0; k < n; k++)
            {
                float b0 = Mathf.Lerp(a0, a1, k / (float)n), b1 = Mathf.Lerp(a0, a1, (k + 1) / (float)n);
                Vector3 p0 = Polar(b0, FenceR), p1 = Polar(b1, FenceR), mid = (p0 + p1) * 0.5f;
                float yaw = Quaternion.LookRotation(p1 - p0).eulerAngles.y;
                var panel = f.Fit(DRP + "SM_Prop_Hell_Fence_05", rim, mid + Vector3.up * BankAt(mid) * 0.9f, new Vector3(0.5f, 2.0f, Vector3.Distance(p0, p1) - 0.5f), yaw);
                if (panel) Push(panel);
                var pil = P(f, Pick(DRP + "SM_Prop_Hell_Pillar_01", DRP + "SM_Prop_Hell_Pillar_02", DRP + "SM_Prop_Hell_Pillar_03"), rim, p0, yaw, R(3.0f, 3.6f));
            }
            P(f, Pick(DRP + "SM_Prop_Hell_Pillar_01", DRP + "SM_Prop_Hell_Pillar_02"), rim, Polar(a1, FenceR), 0, 3.3f);
        }
        // the coven's dressing between the bank and the fence, and out beyond it
        int last = -1;
        for (float deg = 0; deg < 360; deg += R(5f, 8f))
        {
            if (ToMouth(deg) < 12f) continue;
            int kind; do kind = rng.Next(9); while (kind == last);
            last = kind;
            var p = Polar(deg + R(-1f, 1f), Rad + R(4.5f, 7.5f));
            switch (kind)
            {
                case 0: P(f, Pick(DRP + "SM_Prop_Hell_Symbol_01", DRP + "SM_Prop_Hell_Symbol_02", DRP + "SM_Prop_Hell_Symbol_03", DRP + "SM_Prop_Hell_Symbol_04", DRP + "SM_Prop_Hell_Symbol_05"), rim, p, deg + 180, R(2.4f, 3.2f)); break;
                case 1: P(f, DRP + "SM_Prop_Hell_Symbol_Frame_01", rim, Polar(deg, Rad + R(7f, 9f)), deg + 180, R(4f, 5f)); break;
                case 2: SulphurBowl(f, rim, p); break;
                case 3: for (int k = 0; k < 3; k++) P(f, Pick(DRP + "SM_Prop_Hell_Spike_Skull_01", DRP + "SM_Prop_Hell_Spike_Skull_02", DRP + "SM_Prop_Hell_Spike_Skull_03"), rim, p + Polar(R(0, 360), R(0.4f, 1.4f)), R(0, 360), R(2.2f, 2.9f)); break;
                case 4: P(f, Props + "SM_Prop_Demon_Ward_01", rim, p, deg + 180, R(2.6f, 3.1f)); break;
                case 5: Gargoyle(f, rim, deg, Rad + R(4.5f, 6f)); break;
                case 6: P(f, Props + "SM_Prop_Demon_Ward_01", rim, p, deg + 180 + R(-15, 15), R(2.2f, 2.8f)); break;
                case 7: SulphurBowl(f, rim, Polar(deg, Rad + R(7f, 9f))); break;
                default: P(f, Props + "SM_Prop_Pyre_Stake_01_Demon_01", rim, Polar(deg, Rad + R(7f, 9f)), deg + 180, R(4f, 4.6f)); break;
            }
        }
        // the gargoyles that matter for the roster (Ring Sentinels later): one either side of every stair
        for (int i = 0; i < 4; i++)
            foreach (int hand in new[] { -1, 1 })
                Gargoyle(f, rim, i * 90 + hand * 13.5f, Rad + 3.8f);
        f.notes.Add("Rim: Hell_Fence_05 panels between Prop_Hell_Pillar_01-03 (the Env pillars are 28 m: used only as the far ring).");
    }

    static void Gargoyle(R35FieldKit f, Transform g, float deg, float r)
    {
        var b = P(f, Pick(Props + "SM_Prop_Gargoyle_Base_01", Props + "SM_Prop_Gargoyle_Base_02"), g, Polar(deg, r), deg + 180, 1.1f);
        if (!b) return;
        var bb = BoundsOf(b);
        var s = f.Prop(Pick(Props + "SM_Prop_Gargoyle_Statue_01", Props + "SM_Prop_Gargoyle_Statue_Alt_01"), g, new Vector3(bb.center.x, bb.max.y - 0.04f, bb.center.z), deg + 180, 1.5f);
        if (s && !Ok(BoundsOf(s)))
        {
            // move both outward together until the statue passes the rule
            var before = s.transform.position;
            Push(s);
            var moved = s.transform.position - before;
            b.transform.position += moved;
        }
    }

    static void SulphurBowl(R35FieldKit f, Transform g, Vector3 p)
    {
        var bowl = P(f, Pick(DRP + "SM_Prop_Hell_Circle_01", DRP + "SM_Prop_Hell_Circle_02"), g, p, R(0, 360), R(0.9f, 1.2f));
        if (!bowl) return;
        var b = BoundsOf(bowl);
        var top = new Vector3(b.center.x, b.max.y - 0.1f, b.center.z);
        Flame(f, PFX + "FX_Fire_Small_02", top, 0.6f, Sulphur, 0.9f);
        var o = new Vector3(top.x, 0, top.z);
        PointLight(f.lights, "Sulphur bowl", top + Vector3.up * 1.1f - o.normalized * 1.6f, FireGold, 13f, 5f);
    }

    static void LaneDress(Transform t, Vector3 p, float s, float laneYaw)
    {
        var f = current;
        float roll = R(0, 1);
        if (roll < 0.3f) P(f, Pick(DRE + "SM_Env_Rock_Flat_01", DRE + "SM_Env_Rock_Flat_02"), t, p, R(0, 360), Mathf.Min(0.8f + s * 0.1f, 2f));
        else if (roll < 0.5f) P(f, Pick(DRE + "SM_Env_Rock_Small_01", DRE + "SM_Env_Rock_Small_02", DRE + "SM_Env_Rock_Small_03"), t, p, R(0, 360), R(0.5f, 1.1f));
        else if (roll < 0.7f) P(f, Pick(Thorns), t, p, R(0, 360), R(0.6f, 1.0f), false);
        else if (roll < 0.85f) P(f, Pick(DRP + "SM_Prop_Hell_Spike_Skull_01", DRP + "SM_Prop_Hell_Spike_Skull_02"), t, p, R(0, 360), Mathf.Min(1.2f + s * 0.2f, 2.6f));
        else P(f, Pick(DRE + "SM_Env_Rock_Small_04", DRE + "SM_Env_Rock_Small_05"), t, p, R(0, 360), R(0.6f, 1.2f));
        if (s > 2f && s < 3.5f) SulphurBowl(f, t, p);
    }

    // ------------------------------------------------------------------ north: the great ring standing, chained to the ground

    static void TheRing(R35FieldKit f)
    {
        var g = Group(f.architecture, "The great ring");
        // stood on its edge, facing the field, sunk a little into the rock; the chains at the same pose
        var foot = At(0, 47f, -2.2f);
        var ring = f.Model(DRE + "SM_Env_Hell_Ring_01", g, foot, 0, 90, 0.82f);
        if (ring) { Push(ring); var b = BoundsOf(ring); f.notes.Add($"Great ring at {b.center:F1}, size {b.size:F1}, nearest edge {Near(b):F1} m."); }
        var rb = ring ? BoundsOf(ring) : new Bounds(At(0, 47, 9), Vector3.one * 20);
        // anchor chains: from rocks on the ground in front and to the sides, up into the ring's lower rim
        foreach (var (dx, dz, yaw, tilt) in new[] { (-9f, -6f, 30f, 38f), (9f, -6f, -30f, 38f), (-14f, 1f, 70f, 42f), (14f, 1f, -70f, 42f) })
        {
            var at = new Vector3(rb.center.x + dx, -0.4f, rb.center.z + dz);
            var ch = f.Model(Pick(DRE + "SM_Env_Hell_Chains_04", DRE + "SM_Env_Hell_Chains_05", DRE + "SM_Env_Hell_Chains_06"), g, at, yaw, tilt, 0.55f);
            if (ch) Push(ch);
            P(f, Pick(DRE + "SM_Env_Rock_Flat_01", DRE + "SM_Env_Rock_Flat_02"), g, at, R(0, 360), R(1.4f, 2f));
        }
        // the sulphur fire at its foot: what camera C sees of it
        var fireAt = new Vector3(rb.center.x, 0.2f, rb.min.z - 0.5f);
        Flame(f, PFX + "FX_Fire_Big_01", fireAt, 0.8f, Sulphur, 0.9f);
        Flame(f, PFX + "FX_Fire_Small_02", fireAt + Vector3.left * 3.5f, 0.9f, Sulphur, 0.9f);
        Flame(f, PFX + "FX_Fire_Small_02", fireAt + Vector3.right * 3.5f, 0.9f, Sulphur, 0.9f);
        PointLight(f.lights, "Ring fire", fireAt + At(0, -2.5f, 2.5f), FireGold, 26f, 12f);
        PointLight(f.lights, "Ring fire (inside)", new Vector3(rb.center.x, rb.center.y, rb.center.z - 1f), Sulphur, 22f, 8f);
        // the ritual ground in front of it: a circle, pyre stakes, the coven's flags, gargoyles
        SulphurBowl(f, g, new Vector3(rb.center.x, 0, rb.min.z - 6f));
        foreach (int hand in new[] { -1, 1 })
        {
            P(f, Props + "SM_Prop_Pyre_Stake_01_Demon_01", g, new Vector3(rb.center.x + hand * 8f, 0, rb.min.z - 3f), 180 + hand * 20, 4.4f);
            Gargoyle(f, g, Bearing(rb.center.x + hand * 5f, rb.min.z - 9f), Vector2.Distance(Vector2.zero, new Vector2(rb.center.x + hand * 5f, rb.min.z - 9f)));
            P(f, Props + "SM_Prop_Demon_Ward_01", g, new Vector3(rb.center.x + hand * 11f, 0, rb.min.z - 1f), 180, 3.0f);
        }
    }

    // ------------------------------------------------------------------ beyond: bare rock, thorns, the far pillars

    static void Beyond(R35FieldKit f)
    {
        var g = Group(f.architecture, "Bare rock");
        for (float deg = -180; deg < 180; deg += R(10f, 15f))
        {
            if (ToMouth(deg) < 9f || Mathf.Abs(Mathf.DeltaAngle(deg, 0)) < 16f) continue;
            float r = R(48f, 56f);
            var cl = f.Prop(Cliff(), g, Polar(deg, r, -1.5f), deg + 180 + R(-25, 25), R(12f, 20f));
            if (cl) Push(cl);
            if (R(0, 1) < 0.5f) P(f, Pick(DRE + "SM_Env_Rock_Peak_01", DRE + "SM_Env_Rock_Peak_02"), g, Polar(deg + R(-5, 5), R(Rad + 9f, Rad + 14f)), R(0, 360), R(3f, 6f));
            if (R(0, 1) < 0.6f) P(f, Pick(Thorns), g, Polar(deg + R(-4, 4), R(Rad + 3.5f, Rad + 8f)), R(0, 360), R(0.9f, 1.6f), false);
        }
        foreach (float deg in new[] { 120f, 240f })
        {
            var arch = f.Prop(Pick(DRE + "SM_Env_Rock_Cliff_Arch_01", DRE + "SM_Env_Rock_Cliff_Arch_02"), g, Polar(deg, 46f), deg + 90, 11f);
            if (arch) Push(arch);
        }
        // the far ring of hell pillars, behind the rock
        foreach (float deg in new[] { 35f, 95f, 155f, 205f, 265f, 325f })
        {
            var pil = f.Prop(Pick(DRE + "SM_Env_Hell_Pillar_01", DRE + "SM_Env_Hell_Pillar_02", DRE + "SM_Env_Hell_Pillar_03", DRE + "SM_Env_Hell_Pillar_04"), g, Polar(deg, 62f, -1f), deg + 180, R(16f, 20f));
            if (pil) Push(pil);
        }
        foreach (var o in Out)
        {
            var side = Vector3.Cross(Vector3.up, o);
            var dust = Flame(f, Fx + "FX_Dust_Spots_01", o * (Rad + 6f) + side * 12f + Vector3.up * 2.5f, 1.0f, Hex("C8C0A0"), 0.4f);
            if (dust) dust.name = "Dust";
        }
    }

    // ------------------------------------------------------------------ moonlight across the fight floor

    static void FloorLights(R35FieldKit f)
    {
        foreach (var p in new[] { At(0f, 0f), At(-12f, 6f), At(12f, -6f), At(6f, 14f), At(-6f, -15f), At(20f, 10f), At(-20f, -10f), At(-18f, 14f), At(18f, -14f) })
            PointLight(f.lights, "Moon bounce", p + Vector3.up * 4f, MoonBlue, 15f, 1.4f, false);
    }
}
