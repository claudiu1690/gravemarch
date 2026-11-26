using System.Collections.Generic;
using UnityEngine;
using static R35FieldKit;
using static WorldKit;

public static partial class R35FieldFord
{
    static readonly Vector3 SouthPier = At(-30, -4), NorthPier = At(-47, 166);
    static readonly Color Clay = Hex("7A4630"), ClayGap = Hex("4A2A20"), StoneCrown = Hex("B08A60");
    static readonly Color DeepBed = Hex("1A2A2E"), WetMud = Hex("5A3A2A");
    // The last stretch of each approach is on the bridge axis, straight through the ramp.
    static readonly Vector2[] SouthArm = { new(0,-35), new(0,-13), new(-1,-9), new(-6,-4.5f),
        new(-11,-4.8f), new(-17,-12), new(-25,-16), new(-28.8f,-16), new(-30,-4) };
    static readonly Vector2[] NorthArm = { new(-47,166), new(-48.1f,177), new(-44,180),
        new(-32,180), new(-16,177), new(1,174), new(10,174), new(10,181), new(8,187), new(8,228) };

    static float PavedArm(float x, float z)
    {
        if ((z > 0 && z < 163) || x < -51 || x > 15) return 0;
        var arm = z <= 0 ? SouthArm : NorthArm;
        var p = new Vector2(x,z);
        float closest = 16;
        for (int i = 1; i < arm.Length; ++i)
        {
            var a = arm[i-1];
            var v = arm[i] - a;
            var offset = p - a;
            float t = Mathf.Clamp01(Vector2.Dot(offset, v) / v.sqrMagnitude);
            closest = Mathf.Min(closest, (offset - v * t).sqrMagnitude);
        }
        return SS(13.7f, 9.3f, closest);
    }

    static float Rut(float roadOffset, float z, float shore)
    {
        float bank = SS(17, 4, Mathf.Abs(shore)) * (z < 50 ? SS(-11,-6,z) : SS(176,170,z));
        return bank * SS(0.60f, 0.12f, Mathf.Abs(roadOffset - 1.9f - 0.12f * Mathf.Sin(z * 0.34f)));
    }

    static float BedHeight(RoadLine road, float x, float z)
    {
        float d = road.Distance(x,z), shore = Shore(x,z), n = Noise(x * 0.57f,z * 0.51f);
        float tread = Mathf.Lerp(-0.058f,-0.024f,n);
        float bed = Mathf.Lerp(tread,-0.10f,SS(4.3f,5.5f,d));
        // The high camera sees the first few metres of shelf on either side of the tread.
        bed = Mathf.Lerp(bed,-0.43f,SS(5.5f,8.5f,d));
        bed = Mathf.Lerp(bed,-0.61f,SS(8.5f,15.5f,d));
        bed = Mathf.Lerp(bed, -1.60f, SS(15.5f,30,d));
        bed = Mathf.Lerp(bed, -2.50f, SS(30,38,d));
        bed = Mathf.Lerp(bed, 0.087f + n * 0.032f, SS(15.5f,8.8f,Bar(x,z)));
        // The dry shoulder stands above the water. The rut lips just clear the sheet,
        // letting the last three metres run up the wheel grooves on both banks.
        float land = Mathf.Lerp(0.105f,0.40f,SS(5.5f,9,d));
        land += SS(33,60,d) * (2 + 5.5f * Noise(x * 0.053f,z * 0.041f));
        float lip = Mathf.Lerp(-0.10f, land, SS(0,4,-shore));
        float inland = Mathf.Lerp(lip,-0.024f,SS(5,12,-shore) * SS(32,18,d));
        float y = Mathf.Lerp(inland, bed, SS(0,5,shore));
        float inletX = (x - (NorthPier.x + 4.05f)) / 4.2f;
        float inletZ = (z - (NorthPier.z - 1.6f)) / 7.5f;
        float inlet = SS(1,0.26f,inletX * inletX + inletZ * inletZ);
        y = Mathf.Lerp(y,Mathf.Min(y,-0.37f),inlet);
        return y - 0.16f * Rut(d,z,shore) * SS(6.2f,5.0f,-shore);
    }

    static void DrownedBridge(R35FieldKit f, List<Vector3> piers, List<Vector3> wakes)
    {
        var group = Group(f.architecture,"Drowned Bridge and the two bridgeheads");
        const string fort = DFO + "Buildings/SM_Bld_Bridge_L_";
        const string ruin = DR + "Buildings/SM_Bld_Ruin_Bridge_";
        var axis = (NorthPier - SouthPier).normalized;
        var east = Vector3.Cross(Vector3.up,axis);
        float yaw = Quaternion.LookRotation(axis).eulerAngles.y;
        Vector3 Pier(float index) => Vector3.Lerp(SouthPier,NorthPier,index / 6f);
        const float deck = 11.35f;
        for (int i = 0; i <= 6; ++i)
        {
            var p = Pier(i);
            const float footing = -2.65f;
            f.Fit(fort + "Pillar_01", group, p + Vector3.up * footing,
                At(8.1f,4.4f,(i == 5 ? 5.45f : 11.45f) - footing),yaw);
            var foot = p + east * 4.1f;
            piers.Add(foot);
            BloodCrystal(f,group,foot,i * 57,1.7f);
        }
        foreach (int bay in new[] { 0, 2, 5 })
        {
            var mid = Pier(bay + 0.5f);
            f.Fit(fort + "01",group,mid + Vector3.down * 0.75f,At(7.3f,27.2f,12.1f),yaw);
            foreach (int side in new[] { -1, 1 })
                for (int j = -1; j <= 1; ++j)
                {
                    string rail = bay == 0 && j == 1 ? DFA + "Building/SM_Bld_Bridge_Railing_01_Damaged_01" : DFO + "Buildings/SM_Bld_Railing_01";
                    f.Fit(rail,group,mid + axis * (j * 8.9f) + east * (side * 3.32f) + Vector3.up * deck,At(0.50f,8.8f,1.16f),yaw);
                }
            for (int j = -1; j <= 1; j += 2)
                f.Fx(SWF + "FX_Fog_01",mid + axis * (j * 6.3f) + Vector3.up * 0.28f,0.44f,Hex("3E6A72"),0.12f);
        }
        f.Prop(ruin + "Pillar_Large_01", group, Pier(2) + east * 2.7f + Vector3.up * deck,yaw,5.6f);
        foreach (int side in new[]{-1,1})
            f.Prop(DFA + "Props/SM_Prop_Flag_Dark_Damaged_02",group,Pier(5.85f) + east * (side * 3.04f) + Vector3.up * deck,yaw + side * 18,4.1f);
        f.Bowl(Pier(5.77f) + east * 2.48f + Vector3.up * deck,1.35f);

        void Fallen(string path, Vector3 centre, Vector3 size, float heading, float tilt)
        {
            var piece = f.Fit(path,group,centre,size,heading,tilt);
            if (DownstreamContact(piece,out var foot)) wakes.Add(foot);
        }
        Fallen(fort + "Broken_01", Pier(1.53f) + At(4,0,-1.65f),At(5.6f,20.5f,4.6f),yaw + 21,18);
        Fallen(ruin + "02", Pier(1.75f) + At(8,0,-0.56f),At(3.1f,6.4f,1.55f),yaw + 37,15);
        Fallen(fort + "Broken_01", Pier(3.18f) + At(1.2f,0,-1.20f),At(4.6f,10.2f,3.5f),yaw - 12,-24);
        // The free end drifted east from the break at pier 3 onto the upstream shoal.
        Fallen(ruin + "02", Pier(3) + At(7,-4.5f,-0.65f),At(3.2f,6.8f,1.9f),yaw + 64,19);

        Vector3[] blocks = { At(-26,29),At(-24,42),At(-18,48),At(-19,58),At(-24,66),
            At(-34,87),At(-37,105),At(31,57),At(16,91) };
        for (int i = 0; i < blocks.Length; ++i)
        {
            float scale = i < 7 ? 1.05f - 0.065f * i : 0.52f;
            f.Fit(i % 3 == 0 ? ruin + "02" : DFO + "Environment/SM_Env_Rubble_Brick_03",group,
                blocks[i] + Vector3.down * 0.32f,At(1.8f,3.6f,1.25f) * scale,50 + i * 19,7 + i % 4 * 5);
        }
        var cart = At(-24.6f,78.5f,-0.45f);
        var tipped = f.Fit(DR + "Props/SM_Prop_Dwarf_Cart_01",group,cart,At(1.85f,3.8f,1.95f),-56,41);
        if (DownstreamContact(tipped,out var cartFoot)) wakes.Add(cartFoot);
        foreach (int side in new[]{-1,1})
        {
            var post = At(side * 6.7f,SouthBank(side * 6.7f) + 0.55f,-0.18f);
            f.Fit(DFA + "Props/SM_Prop_Post_01",group,post,At(0.38f,0.44f,2.3f),side * 9,side * 4);
        }

        void Ramp(Vector3 abutment, Vector3 towardDeck)
        {
            Vector3 centre = abutment - towardDeck * 5.8f;
            var ramp = f.Fit(fort + "Ramp_01",group,centre,At(7.1f,11.6f,deck),Quaternion.LookRotation(towardDeck).eulerAngles.y);
            if (!ramp) return;
            // The kit exports its ramp sideways. Measure the two ends after fitting so the high end meets the deck.
            float positive = 0, negative = 0;
            foreach (var filter in ramp.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                if (!mesh) continue;
                foreach (var v in mesh.vertices)
                {
                    var world = filter.transform.TransformPoint(v);
                    float station = Vector3.Dot(world - centre,towardDeck);
                    if (station > 3.8f) positive = Mathf.Max(positive,world.y);
                    if (station < -3.8f) negative = Mathf.Max(negative,world.y);
                }
            }
            if (negative > positive) ramp.transform.RotateAround(centre,Vector3.up,180);
        }
        Ramp(SouthPier,axis);
        Ramp(NorthPier,-axis);
        void Barricade(Vector3 centre,float heading)
        {
            var cross = Quaternion.Euler(0,heading,0) * Vector3.right;
            for (int s = -1; s <= 1; s += 2)
            {
                var at = centre + cross * (s * 2.1f);
                f.Fit(DFA + "Props/SM_Prop_Post_01",group,at,At(0.39f,0.44f,1.7f),heading,s * 14);
                f.Fit(DFO + "Environment/SM_Env_Rubble_Plank_02",group,centre + cross * (s * 1.1f) + Vector3.up * (0.40f + 0.16f * s),
                    At(0.31f,3.05f,0.45f),heading + 74 + s * 15,s * 9);
            }
        }
        Barricade(At(-8.1f,-4.4f),-76);
        f.Prop(DFA + "Props/SM_Prop_Flag_Dark_02",group,At(-8.5f,-2.1f),21,3.8f);
        Barricade(NorthPier + axis * 12.8f,yaw + 180);
        f.Bowl(NorthPier + axis * 12.2f + east * 3.3f,1.36f);
        f.notes.Add("Bridge A (-30,-4) to B (-47,166), 2 m west of nominal to clear the swept rail at pier 4. Seven piers, pier 5 short. Bays standing / fallen / isolated / split / gone / Host. Nine scattered masonry pieces, two wrecks and six new under-bridge fog patches.");
    }
}
