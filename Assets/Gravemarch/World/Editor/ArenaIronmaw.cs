using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using static R35FieldKit;
using static WorldKit;
using static ArenaDemon;

/// Ironmaw (Blood). An open quarry bench with iron-strapped slabs in the weighing yard, cart ruts and chisel courses.
/// The golem, crane and scaffolds sit in the north quarry face, beyond cages and brass lamps on the rim.
/// Build: Tools\RunUnity.ps1 -Method ArenaIronmaw.Build   (all three: ArenaDemon.BuildAll)
public static class ArenaIronmaw
{
    const float YardRadius = 15f;
    static readonly Color Brass = Hex("C89A3C"), LanternGold = Hex("FFC46A"), Ember = Hex("FF8A3A"), FireY = Hex("FFB050");
    // The Cinder Seat's distributed rift and archer layout, scaled to this court's radius.
    const float CourtScale = Rad / 30f;
    static readonly Vector3[] Graves =
    {
        At(-16, 16) * CourtScale, At(16, 16) * CourtScale,
        At(-19, -2) * CourtScale, At(19, -2) * CourtScale,
        At(-10, -21) * CourtScale, At(10, -21) * CourtScale
    };
    static readonly string[] Dead = { FProps + "SM_Prop_Corpse_Prisoner_01", FProps + "SM_Prop_Corpse_Prisoner_02", FProps + "SM_Prop_Corpse_Prisoner_03", FProps + "SM_Prop_Corpse_Prisoner_04", FProps + "SM_Prop_Corpse_Prisoner_05" };
    static readonly string[] Tools = { DRP + "SM_Prop_Forge_Pickaxe_01", DRP + "SM_Prop_Forge_Pickaxe_02", DRP + "SM_Prop_Forge_Pickaxe_03", DRP + "SM_Prop_Forge_Spade_01", DRP + "SM_Prop_Forge_Spade_02" };
    static string Cliff() => Pick(DRE + "SM_Env_Rock_Cliff_01", DRE + "SM_Env_Rock_Cliff_02", DRE + "SM_Env_Rock_Cliff_03", DRE + "SM_Env_Rock_Cliff_Cut_01");
    static string Ore() => Pick(DRE + "SM_Env_Ore_Pile_01", DRE + "SM_Env_Ore_Pile_02");
    static string Brazier() => Pick(FProps + "SM_Prop_Brazier_01", FProps + "SM_Prop_Brazier_02", FProps + "SM_Prop_Brazier_03", FProps + "SM_Prop_Brazier_04", FProps + "SM_Prop_Brazier_05");

    public static void Build()
    {
        var f = new R35FieldKit("Ironmaw", "ironmaw", "Ironmaw", "Arena", 51101, "A51");
        current = f;
        System.IO.Directory.CreateDirectory(WorkDir);
        Ground(f, "QuarryYard", Surface, Grounds, 0.16f);
        RimWalls(f);
        Bank(f, BankPaint);
        RimDressing(f);
        Lanes(f, LaneDress, 3.2f);
        Giant(f);
        Quarry(f);
        FloorLitter(f);
        var archers = new[] { -22, -15, -8, 8, 15, 22 }
            .Select(x => At(x, 25.5f) * CourtScale)
            .Select(p => Vector3.ClampMagnitude(p, Rad - 2f))
            .ToArray();
        Markers(f, At(0, -9), At(0, 9), Graves, archers);
        Night(f, new NightLook
        {
            key = "D9C7A4", keyPower = 0.55f, keyEuler = new Vector3(40, 140, 0),
            rim = "FFA850", rimPower = 0.34f, rimEuler = new Vector3(12, 180, 0),
            fill = "7A5A44", fillPower = 0.18f,
            ambSky = "3A3024", ambEquator = "44362A", ambGround = "221A10", fog = "2E2216", fogStart = 48f, fogEnd = 210f,
            skyTop = "100C08", skyHorizon = "2E2216", skyGlow = "7A4A22", glowBearing = 0, glowWidth = 0.35f,
            grade = new Grade
            {
                exposure = 0.3f, saturation = 6, contrast = 22,
                shadows = new Vector4(1.02f, 0.99f, 0.96f, 0), highlights = new Vector4(1.04f, 1.0f, 0.94f, 0),
                bloom = 0.5f, bloomThreshold = 1.0f, bloomScatter = 0.6f, bloomTint = new Color(1f, 0.88f, 0.72f),
                vignette = 0.28f, vignetteColor = Hex("080504")
            }
        });
        Finish(f, "ironmaw", probes: new[] { Vector3.zero, At(0, -21), At(19, 12), At(-21, -9) });
    }

    // ------------------------------------------------------------------ the floor: quarry bench, weighing yard

    static (Color albedo, Color glow) Surface(float x, float z)
    {
        float d = Edge(x, z), r = Mathf.Sqrt(x * x + z * z);
        float grit = N(x, z, 3.3f, 42, 12), fine = N(x, z, 1.1f, 17, 64), mid = N(x, z, 0.19f, 31, 77), big = N(x, z, 0.035f, 91, 3);
        // the bench: big cut blocks, chisel courses across each one, dark joints
        float be = CellEdge(x * 0.92f + (fine - 0.5f) * 0.3f, z * 1.08f, 3.4f, 11, out float tone);
        var rock = Color.Lerp(Hex("6A5232"), Hex("8E7046"), tone * 0.45f + mid * 0.35f + fine * 0.2f);
        rock = Color.Lerp(rock, Hex("A08458"), SS(0.72f, 0.92f, grit) * 0.25f);                                  // pale tool-struck rock
        float ang = tone * Mathf.PI;
        float course = Mathf.Sin((x * Mathf.Cos(ang) + z * Mathf.Sin(ang)) * 7.5f + tone * 30f);
        rock *= 1f - SS(0.75f, 0.98f, course) * 0.16f;
        rock = Color.Lerp(rock, Hex("3A2C1C"), SS(0.55f, 0.82f, big * 0.7f + mid * 0.3f) * 0.45f);                // shadow rock in the hollows
        var c = Color.Lerp(Hex("2A2016"), rock, SS(0.0f, 0.07f, be));
        // ochre dust lying in drifts
        c = Color.Lerp(c, Color.Lerp(Hex("9A7A4C"), Hex("B08C58"), grit), SS(0.6f, 0.8f, N(x, z, 0.12f, 8, 41) * 0.7f + fine * 0.3f) * 0.32f);
        // ore glints: brass-gold specks
        c = Color.Lerp(c, Hex("C89A3C"), SS(0.9f, 0.96f, N(x, z, 4.1f, 3, 77)) * 0.55f);
        // cart ruts: round the ring road, and along the four approaches to the yard
        foreach (float rr in new[] { 21.0f, 22.6f })
        {
            float rut = Mathf.Abs(r - rr + (mid - 0.5f) * 0.5f);
            c = Color.Lerp(c, Hex("2E1E14"), SS(0.28f, 0.06f, rut) * 0.6f * SS(0.3f, 0.55f, N(x, z, 0.2f, 4, 17)));
        }
        foreach (var o in Out)
        {
            float along = x * o.x + z * o.z, across = x * o.z - z * o.x;
            if (along < 6f) continue;
            foreach (float off in new[] { -0.75f, 0.75f })
                c = Color.Lerp(c, Hex("2E1E14"), SS(0.24f, 0.05f, Mathf.Abs(across - off + (grit - 0.5f) * 0.1f)) * 0.55f * SS(6f, 9f, along));
        }
        // the weighing yard: iron-strapped slabs
        float yard = SS(YardRadius - 0.4f, YardRadius - 1.4f, r + (fine - 0.5f) * 0.4f);
        if (yard > 0)
        {
            float joint = Slab(x + (fine - 0.5f) * 0.04f, z, 1.9f, 1.25f, 0.09f, out float st);
            var slab = Color.Lerp(Hex("5A4630"), Hex("7E6444"), st * 0.6f + mid * 0.4f) * (0.84f + 0.26f * grit);
            slab = Color.Lerp(slab, Hex("3A2C1C"), SS(0.62f, 0.8f, N(x, z, 0.5f, 9, 9)) * 0.3f);                     // worn and stained
            var strap = Color.Lerp(Hex("16120E"), Hex("2A221A"), grit);                                                // black iron
            float rivet = SS(0.06f, 0.02f, Mathf.Abs(Mathf.Repeat(x + 0.31f, 0.62f) - 0.31f)) * (1 - joint) * SS(0.3f, 0.7f, 1 - joint);
            strap = Color.Lerp(strap, Hex("C89A3C"), rivet * 0.85f);                                                   // brass rivets
            var y = Color.Lerp(strap, slab, joint);
            c = Color.Lerp(c, y, yard);
        }
        // rift scars at the graves: charred, a dull ember in the crack (orange, never red)
        var g = Color.black;
        foreach (var s in Graves)
        {
            float ds = Vector2.Distance(new Vector2(x, z), new Vector2(s.x, s.z)) + (N(x, z, 0.8f, s.x, s.z) - 0.5f) * 1.8f;
            if (ds > 3f) continue;
            c = Color.Lerp(c, Hex("1A120C"), SS(2.6f, 1.0f, ds) * 0.85f);
            float glow = SS(1.2f, 0.2f, ds) * SS(0.45f, 0.75f, N(x, z, 2.3f, 3, 9) * 0.6f + grit * 0.4f) * 0.45f;
            if (glow > g.maxColorComponent) g = Ember * glow;
        }
        c *= 0.92f + 0.16f * big;
        if (d > -0.5f)
        {
            var scree = Color.Lerp(Hex("4A3824"), Hex("7A5E3C"), fine * 0.6f + grit * 0.4f);
            scree = Color.Lerp(scree, Hex("2A1A10"), SS(0.6f, 0.8f, N(x, z, 0.3f, 44, 4)) * 0.5f);
            var outside = Color.Lerp(scree, c, LaneF(x, z) * 0.95f);
            c = Color.Lerp(c, outside, SS(-0.5f, 3f, d + (grit - 0.5f) * 1.2f));
            g *= 1 - SS(0, 1.5f, d);
        }
        return (c, g);
    }

    static Color Grounds(float x, float z)
    {
        float d = Edge(x, z);
        if (d < 18f) return Surface(x, z).albedo;
        float fine = N(x, z, 1.1f, 17, 64), mid = N(x, z, 0.08f, 3, 3);
        var rock = Color.Lerp(Hex("3E2E1C"), Hex("74583A"), mid * 0.6f + fine * 0.4f);
        rock = Color.Lerp(rock, Hex("24160E"), SS(0.62f, 0.8f, N(x, z, 0.04f, 33, 71)) * 0.5f);
        rock = Color.Lerp(rock, Hex("A07040"), SS(0.75f, 0.9f, N(x, z, 0.15f, 7, 7)) * 0.25f);
        var near = Surface(Mathf.Clamp(x, -60, 60), Mathf.Clamp(z, -60, 60)).albedo;
        return Color.Lerp(near, rock, SS(18f, 24f, d));
    }

    static Color BankPaint(float x, float z, float deg, float dd)
    {
        float a = N(x, z, 0.3f, 3, 3), b = N(x, z, 1.2f, 9, 9), g = N(x, z, 4f, 21, 21);
        var c = Color.Lerp(Hex("4A3824"), Hex("806442"), a * 0.55f + b * 0.3f + g * 0.15f);
        c = Color.Lerp(c, Hex("2A1A10"), SS(0.6f, 0.78f, N(x, z, 0.25f, 33, 7)) * 0.6f);
        c = Color.Lerp(c, Hex("A87A48"), SS(0.7f, 0.9f, g) * 0.25f);
        return c;
    }

    // ------------------------------------------------------------------ the rim: the tithe (cages, the dead, tools), braziers

    static void RimDressing(R35FieldKit f)
    {
        var rim = Group(f.architecture, "Rim");
        int last = -1;
        for (float deg = 0; deg < 360; deg += R(2.2f, 3.6f))
        {
            if (ToMouth(deg) < 12.5f) continue;
            int kind; do kind = rng.Next(8); while (kind == last);
            last = kind;
            var p = Polar(deg + R(-0.6f, 0.6f), Rad + R(1.4f, 4.5f));
            switch (kind)
            {
                case 0: P(f, Pick(FProps + "SM_Prop_Cage_01", FProps + "SM_Prop_Cage_02", FProps + "SM_Prop_Cage_03"), rim, p, deg + 180 + R(-20, 20), R(1.9f, 2.4f)); break;
                case 1: P(f, Pick(Dead), rim, p, R(0, 360), R(0.4f, 0.55f), false); break;
                case 2: P(f, Ore(), rim, p, R(0, 360), R(0.6f, 1.1f)); break;
                case 3: P(f, Pick(Tools), rim, p, R(0, 360), R(0.5f, 0.8f), false); P(f, Pick(Tools), rim, p + Polar(R(0, 360), 0.6f), R(0, 360), R(0.5f, 0.8f), false); break;
                case 4: P(f, Pick(DRP + "SM_Prop_Dwarf_Forge_Golem_Arm_01", DRP + "SM_Prop_Dwarf_Forge_Golem_Arm_02", DRP + "SM_Prop_Dwarf_Forge_Golem_Head_01", DRP + "SM_Prop_Dwarf_Forge_Golem_Chest_01"), rim, Polar(deg, Rad + R(3f, 5f)), R(0, 360), R(1.4f, 2.2f)); break;
                case 5: P(f, FProps + "SM_Prop_Wheel_Barrow_01", rim, p, R(0, 360), 0.8f); break;
                case 6: P(f, Pick(DRE + "SM_Env_Rock_Flat_01", DRE + "SM_Env_Rock_Flat_02"), rim, Polar(deg, Rad + R(2.5f, 5f)), R(0, 360), R(0.9f, 1.6f)); break;
                default: P(f, FProps + "SM_Prop_Plinth_01_Cage_01", rim, Polar(deg, Rad + R(3f, 5f)), deg + 180, R(2.6f, 3.2f)); break;
            }
        }
        foreach (float bearing in new[] { 24f, 66f, 114f, 156f, 204f, 246f, 294f, 336f })
            Lamp(f, rim, Brazier(), Polar(bearing + R(-3, 3), Rad + R(1.6f, 2.4f)), R(1.2f, 1.5f), FireY, LanternGold, 12f, 9f, 0.55f);
        // brass lanterns hung on posts between the braziers
        foreach (float bearing in new[] { 45f, 135f, 225f, 315f })
        {
            var pole = P(f, Pick(DRP + "SM_Prop_Camp_Wood_Pole_01", DRP + "SM_Prop_Camp_Wood_Pole_02"), rim, Polar(bearing, Rad + 3.5f), R(0, 360), 2.25f);
            if (!pole) continue;
            var pb = BoundsOf(pole);
            var lantern = f.Prop(DRP + "SM_Prop_Camp_Lantern_01", rim, new Vector3(pb.center.x, pb.max.y - 0.9f, pb.center.z) - Polar(bearing, 0.3f), R(0, 360), 0.7f, false);
            if (lantern) PointLight(f.lights, "Brass lantern", BoundsOf(lantern).center - Polar(bearing, 0.6f), LanternGold, 10f, 5f);
        }
    }

    static void LaneDress(Transform t, Vector3 p, float s, float laneYaw)
    {
        var f = current;
        float roll = R(0, 1);
        if (roll < 0.3f) P(f, Ore(), t, p, R(0, 360), Mathf.Min(0.6f + s * 0.08f, 1.4f));
        else if (roll < 0.5f) P(f, Pick(DRE + "SM_Env_Rock_Flat_01", DRE + "SM_Env_Rock_Flat_02"), t, p, R(0, 360), Mathf.Min(0.8f + s * 0.1f, 2f));
        else if (roll < 0.65f) P(f, Pick(FProps + "SM_Prop_Cage_01", FProps + "SM_Prop_Cage_03"), t, p, laneYaw + R(-20, 20), 2.2f);
        else if (roll < 0.8f) P(f, Pick(Dead), t, p, R(0, 360), 0.5f, false);
        else P(f, DD + Pick("SM_Env_Gold_Ore_Small_01", "SM_Env_Gold_Ore_Small_02", "SM_Env_Gold_Ore_Small_03"), t, p, R(0, 360), R(0.4f, 0.7f));
        if (s > 2f && s < 3.5f) Lamp(f, t, Brazier(), p, 1.4f, FireY, LanternGold, 11f, 8f, 0.5f);
    }
    static R35FieldKit current;

    // ------------------------------------------------------------------ north: the giant in the quarry face

    static void Giant(R35FieldKit f)
    {
        var g = Group(f.architecture, "The giant");
        const float S = 0.42f;
        // chest sunk in the face, head lying forward on the bench, one arm reaching out along the ground toward the yard
        var chest = f.Model(DRE + "SM_Env_GiantGolem_Chest_01", g, At(0f, 60f, -3.5f), 180, -10, S);
        var head = f.Model(DRE + "SM_Env_GiantGolem_Head_01", g, At(-1f, 46.5f, -0.6f), 180, 0, 0.55f);
        var armU = f.Model(DRE + "SM_Env_GiantGolem_Arm_R_Upper_01", g, At(14f, 54f, -1.0f), 205, 0, S);
        var armL = f.Model(DRE + "SM_Env_GiantGolem_Arm_R_Lower_01", g, At(15f, 45.5f, -0.8f), 200, 4, S);
        var leg = f.Model(DRE + "SM_Env_GiantGolem_Leg_L_Lower_01", g, At(-19f, 54f, -2.0f), 150, 10, S);
        foreach (var part in new[] { head, armL }) if (part) Push(part);
        foreach (var part in new[] { chest, head, armU, armL, leg })
            if (part) { var b = BoundsOf(part); f.notes.Add($"Giant part {part.name}: centre {b.center:F1}, size {b.size:F1}"); }
        // chains holding it to the rock, scaffolding round its head and chest, a crane over it
        foreach (var (p, yaw, h) in new[] { (At(-12f, 47f), 160f, 11f), (At(9f, 44f), 200f, 10f), (At(22f, 52f), 230f, 12f), (At(-22f, 52f), 130f, 12f) })
        {
            var ch = f.Prop(Pick(DRE + "SM_Env_Hell_Chains_04", DRE + "SM_Env_Hell_Chains_05", DRE + "SM_Env_Hell_Chains_06"), g, p, yaw, h);
            if (ch) Push(ch);
        }
        foreach (var (p, yaw, kind) in new[] { (At(-8f, 44.5f), 180f, "01"), (At(-2f, 43.5f), 180f, "03"), (At(5f, 44f), 175f, "02"), (At(-13f, 50f), 160f, "05"), (At(10f, 50f), 200f, "06") })
        {
            var sc = f.Prop(FProps + "SM_Prop_Scaffolding_" + kind + (R(0, 1) < 0.4f ? "_Damaged_01" : ""), g, p, yaw, R(5.5f, 8f));
            if (sc) Push(sc);
        }
        var crane = f.Prop(FProps + "SM_Prop_Crane_01", g, At(-17f, 44f), 150, 9.5f);
        if (crane) Push(crane);
        // the smelter behind it: ember light rims the giant's outline, fire and smoke above the face
        foreach (var (p, range, power) in new[] { (At(0f, 72f, 6f), 46f, 30f), (At(-16f, 66f, 4f), 30f, 16f), (At(17f, 64f, 4f), 30f, 16f) })
        {
            PointLight(f.lights, "Smelter glow", p, Ember, range, power);
            var baseAt = new Vector3(p.x, -0.10f, p.z);
            var hearth = p.y > 5f
                ? f.Fit(DRE + "SM_Env_Dwarf_Forge_Smelter_02", g, baseAt, At(5.2f, 5.2f, 3.2f), 180)
                : f.Prop(FProps + "SM_Prop_Brazier_03", g, baseAt, 180, 1.15f);
            if (hearth)
            {
                var bounds = BoundsOf(hearth);
                var fireAt = new Vector3(bounds.center.x, bounds.max.y - 0.12f, bounds.center.z);
                Flame(f, PFX + "FX_Fire_Big_01", fireAt, 1.4f, Hex("FF9A40"));
            }
        }
        // braziers at the giant's foot, low and close so camera C sees them with its hand
        foreach (var p in new[] { At(-6f, 40.5f), At(7f, 40f), At(18f, 41f) })
            Lamp(f, g, Brazier(), p, 1.5f, FireY, LanternGold, 14f, 12f, 0.6f);
    }

    // ------------------------------------------------------------------ the quarry face round the field, tracks, carts, ore

    static void Quarry(R35FieldKit f)
    {
        var g = Group(f.architecture, "Quarry");
        // the cut face: a ring of cliffs from 44 m out (north side), lower walls and flats to the south
        for (float deg = -180; deg < 180; deg += R(9f, 14f))
        {
            if (ToMouth(deg) < 9f) continue;
            float north = Mathf.Cos(deg * Mathf.Deg2Rad);
            float r = Mathf.Lerp(50f, 44f, north * 0.5f + 0.5f) + R(-2f, 3f);
            float h = Mathf.Lerp(9f, 24f, north * 0.5f + 0.5f) * R(0.8f, 1.15f);
            if (Mathf.Abs(Mathf.DeltaAngle(deg, 0)) < 30) { r += 8f; h += 4f; }     // behind the giant
            var cl = f.Prop(Cliff(), g, Polar(deg, r, -1.5f), deg + 180 + R(-25, 25), h);
            if (cl) Push(cl);
            if (R(0, 1) < 0.6f)
            {
                var w = f.Prop(Pick(DD + "SM_Env_Cave_Wall_01", DD + "SM_Env_Cave_Wall_02", DD + "SM_Env_Cave_Wall_Curved_01", DD + "SM_Env_Cave_Wall_Curved_02"), g, Polar(deg + R(-4, 4), r - R(5f, 8f)), deg + 180, R(4f, 6.5f));
                if (w) Push(w);
            }
        }
        // Rails run on the level quarry bench beyond the bank. Ore spill covers the rail ends at each lane.
        const float TrackRadius = Rad + 12.8f;
        for (int q = 0; q < 4; q++)
        {
            float first = q * 90f + 13f, last = first + 64f;
            const int RailSections = 10;
            for (int section = 0; section < RailSections; section++)
            {
                var a = Polar(Mathf.Lerp(first, last, section / (float)RailSections), TrackRadius);
                var b = Polar(Mathf.Lerp(first, last, (section + 1f) / RailSections), TrackRadius);
                var mid = (a + b) * 0.5f;
                float yaw = Quaternion.LookRotation(b - a).eulerAngles.y;
                f.Fit(DD + "SM_Env_Mine_Track_Straight_01", g, mid - Vector3.up * 0.055f,
                    new Vector3(1.3f, 0.2f, Vector3.Distance(a, b) + 0.08f), yaw);
                if (rng.Next(9) == 0)
                    f.Prop(DD + "SM_Prop_Cart_01", g, mid + Vector3.up * 0.10f, yaw, 1.1f);
            }
            foreach (float end in new[] { first, last })
                f.Prop(DRE + "SM_Env_Ore_Pile_01", g, Polar(end, TrackRadius, -0.09f), end, 0.65f);
        }
        for (int k = 0; k < 70; k++)
        {
            float deg = R(0, 360), r = R(Rad + 5f, 70f);
            if (ToMouth(deg) < 9f + 40f / r) continue;
            float roll = R(0, 1);
            if (roll < 0.35f) P(f, Ore(), g, Polar(deg, r), R(0, 360), R(0.8f, 1.8f));
            else if (roll < 0.6f) P(f, Pick(DRE + "SM_Env_Rock_Flat_01", DRE + "SM_Env_Rock_Flat_02", DRE + "SM_Env_Rock_Peak_01", DRE + "SM_Env_Rock_Peak_02"), g, Polar(deg, r, -0.3f), R(0, 360), R(1.5f, 4.5f));
            else if (roll < 0.75f) P(f, DD + Pick("SM_Env_Gold_Ore_Small_01", "SM_Env_Gold_Ore_Small_02", "SM_Env_Gold_Ore_Small_03", "SM_Env_Gold_Ore_Small_04"), g, Polar(deg, r), R(0, 360), R(0.5f, 1f));
            else if (roll < 0.85f) P(f, FProps + "SM_Prop_Scaffolding_0" + Pick("1", "2", "4", "7"), g, Polar(deg, r), deg + 180, R(4f, 6f));
            else if (roll < 0.93f) P(f, Pick(FProps + "SM_Prop_Cage_01", FProps + "SM_Prop_Cage_02"), g, Polar(deg, r), R(0, 360), 2.3f);
            else Lamp(f, g, Brazier(), Polar(deg, r), 1.5f, FireY, LanternGold, 14f, 10f, 0.55f);
        }
        // dust in the air, low
        foreach (var o in Out)
        {
            var side = Vector3.Cross(Vector3.up, o);
            var dust = Flame(f, Fx + "FX_Ash_01", o * (Rad + 8f) + side * 14f + Vector3.up * 4f, 1.0f, Hex("C89A6A"), 0.5f);
            if (dust) dust.name = "Quarry dust";
        }
    }

    // ------------------------------------------------------------------ the floor's litter (no colliders)

    static void FloorLitter(R35FieldKit f)
    {
        var g = Group(f.props, "Litter");
        bool Clear(float x, float z) => Vector3.Distance(At(x, z), At(0, -9)) > 3f && Graves.All(s => Vector3.Distance(s, At(x, z)) > 2.6f);
        int placed = 0, tries = 0;
        while (placed < 70 && tries++ < 8000)
        {
            float x = R(-28, 28), z = R(-28, 28), d = Edge(x, z);
            if (d > -0.8f || ToMouth(Bearing(x, z)) < 12f && d > -6f || !Clear(x, z)) continue;
            float roll = R(0, 1);
            if (roll < 0.3f) f.Prop(Pick(DRE + "SM_Env_Rock_Small_01", DRE + "SM_Env_Rock_Small_02", GENV + "SM_Gen_Env_Rock_Pebbles_01", GENV + "SM_Gen_Env_Rock_Pebbles_02"), g, At(x, z), R(0, 360), R(0.12f, 0.3f), false);
            else if (roll < 0.5f) f.Prop(Pick(Tools), g, At(x, z), R(0, 360), R(0.12f, 0.2f), false);
            else if (roll < 0.62f) f.Prop(DD + Pick("SM_Env_Gold_Ore_Small_01", "SM_Env_Gold_Ore_Small_02"), g, At(x, z), R(0, 360), R(0.15f, 0.3f), false);
            else if (roll < 0.78f) f.Prop(Pick(FProps + "SM_Prop_Chain_Pile_01", Props + "SM_Prop_Skull_01", FProps + "SM_Prop_Bone_01"), g, At(x, z), R(0, 360), R(0.1f, 0.22f), false);
            else { var dd = f.Prop(Pick(Dead), g, At(x, z), R(0, 360), R(0.3f, 0.4f), false); if (dd) { var b = BoundsOf(dd); dd.transform.position += Vector3.up * (-0.08f - b.min.y); } }
            placed++;
        }
        foreach (var p in new[] { At(-7f, 5f), At(8f, -4f), At(0.5f, 12f), At(-2f, -11f), At(-19f, -8f), At(19f, 9f), At(-14f, 17f), At(15f, -17f), At(0f, 0f), At(-20f, 12f), At(21f, -10f) })
            PointLight(f.lights, "Lantern bounce", p + Vector3.up * 3.5f, LanternGold, 12f, 1.4f, false);
        foreach (var s in Graves)
            PointLight(f.lights, "Ember in the rift", s + Vector3.up * 0.6f, Ember, 5f, 1.6f, false);
    }
}
