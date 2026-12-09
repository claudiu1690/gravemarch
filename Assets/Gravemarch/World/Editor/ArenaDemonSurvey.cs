using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static WorldKit;

/// Demon fields 2026-12-05: measures the owned pieces the three new arena builders use (bounds at scale 1, yaw 0), so the
/// builders size them from facts. Writes Logs/demon_fields/survey.txt. Editor only.
public static class ArenaDemonSurvey
{
    const string DR = "Assets/Synty/PolygonDungeonRealms/Prefabs/";
    static readonly string[] Paths =
    {
        DR + "Environments/SM_Env_Hell_Ring_01", DR + "Environments/SM_Env_Hell_Ring_02", DR + "Environments/SM_Env_Hell_Ring_Chains_01", DR + "Environments/SM_Env_Hell_Ring_Chains_02",
        DR + "Environments/SM_Env_Hell_Pillar_01", DR + "Environments/SM_Env_Hell_Pillar_03", DR + "Props/SM_Prop_Hell_Pillar_01", DR + "Props/SM_Prop_Hell_Pillar_02",
        DR + "Props/SM_Prop_Hell_Fence_01", DR + "Props/SM_Prop_Hell_Fence_03", DR + "Props/SM_Prop_Hell_Fence_05", DR + "Props/SM_Prop_Hell_Symbol_01", DR + "Props/SM_Prop_Hell_Symbol_Frame_01",
        DR + "Props/SM_Prop_Hell_Circle_01", DR + "Environments/SM_Env_Hell_Circle_01", DR + "Props/SM_Prop_Hell_Spike_Skull_01", DR + "Runes/SM_Rune_Symbol_01",
        DR + "Environments/SM_Env_Rock_Cliff_01", DR + "Environments/SM_Env_Rock_Cliff_02", DR + "Environments/SM_Env_Rock_Cliff_Cut_01", DR + "Environments/SM_Env_Rock_Flat_01",
        DR + "Environments/SM_Env_Rock_Peak_01", DR + "Environments/SM_Env_Rock_Cliff_Arch_01", DR + "Environments/SM_Env_Rock_Stairs_01", DR + "Environments/SM_Env_Rock_Stairs_03",
        DR + "Environments/SM_Env_GiantGolem_Head_01", DR + "Environments/SM_Env_GiantGolem_Chest_01", DR + "Environments/SM_Env_GiantGolem_Arm_L_Upper_01", DR + "Environments/SM_Env_GiantGolem_Arm_L_Lower_01",
        DR + "Environments/SM_Env_GiantGolem_Leg_L_Upper_01", DR + "Environments/SM_Env_GiantGolem_Leg_L_Lower_01", DR + "Environments/SM_Env_Hell_Chains_01", DR + "Environments/SM_Env_Hell_Chains_04",
        DR + "Environments/SM_Env_Dwarf_Balustrade_01", DR + "Environments/SM_Env_Dwarf_Balustrade_02", DR + "Environments/SM_Env_Ore_Pile_01", DR + "Environments/SM_Env_Tree_Big_01", DR + "Environments/SM_Env_Tree_Big_02",
        DR + "Environments/SM_Env_Bramble_01", DR + "Environments/SM_Env_Bramble_02", DR + "Props/SM_Prop_Camp_Lantern_01", DR + "Props/SM_Prop_Charm_Hanging_01", DR + "Props/SM_Prop_Dwarf_Forge_Golem_Head_01",
        DR + "Props/SM_Prop_Forge_Pickaxe_01", DR + "Props/SM_Prop_Dwarf_Brazier_01", DR + "FX/FX_Hell_Rocks_Floating_01",
        DFO + "Buildings/SM_Bld_Railing_Spikes_01", DFO + "Buildings/SM_Bld_Railing_Spikes_Pillar_01", DFO + "Props/SM_Prop_Scaffolding_01", DFO + "Props/SM_Prop_Scaffolding_05", DFO + "Props/SM_Prop_Crane_01",
        DFO + "Props/SM_Prop_Cage_01", DFO + "Props/SM_Prop_Brazier_03", DFO + "Props/SM_Prop_Cauldron_01", DFO + "Props/SM_Prop_Altar_01", DFO + "Props/SM_Prop_Skull_Hanging_01",
        DFO + "Environment/SM_Env_Thorns_01", DFO + "Environment/SM_Env_Thorns_04", DFO + "Environment/SM_Env_Thorns_07", DFO + "Environment/SM_Env_Bush_Dead_01",
        DFA + "Props/SM_Prop_Barricade_01", DFA + "Props/SM_Prop_Barricade_03", DFA + "Props/SM_Prop_Gargoyle_Statue_01", DFA + "Props/SM_Prop_Gargoyle_Base_01", DFA + "Props/SM_Prop_Demon_Ward_01",
        DFA + "Props/SM_Prop_Ritual_Circle_01", DFA + "Props/SM_Prop_Flag_Witch_01", DFA + "Props/SM_Prop_Pyre_Stake_01_Demon_01", DFA + "Environment/SM_Env_Rock_Stairs_01", DFA + "Environment/SM_Env_Plant_Fern_01",
        DFA + "Props/SM_Prop_Lantern_01", DFA + "Environment/SM_Env_Tree_Dead_01",
        "Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Prefabs/SM_Env_Tree_Swamp_01", "Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Prefabs/SM_Env_Tree_Mangrove_01",
        "Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Prefabs/SM_Env_Background_Trees_01", "Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Prefabs/SM_Env_Bush_Bramble_01",
        "Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Prefabs/SM_Bld_Shack_Swamp_01", "Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Prefabs/SM_Env_Swamp_Tree_Root_Preset_01",
        "Assets/Synty/PolygonMapsDwarfDungeon/Prefabs/SM_Env_Cave_Wall_01", "Assets/Synty/PolygonMapsDwarfDungeon/Prefabs/SM_Env_Cave_Wall_Curved_01", "Assets/Synty/PolygonMapsDwarfDungeon/Prefabs/SM_Env_Mine_Track_Straight_01",
        "Assets/Synty/PolygonMapsDwarfDungeon/Prefabs/SM_Prop_Cart_01", "Assets/Synty/PolygonMapsDwarfDungeon/Prefabs/SM_Env_Mushroom_Small_01",
    };

    public static void Run()
    {
        var root = new GameObject("Survey").transform;
        var lines = new List<string>();
        foreach (var p in Paths)
        {
            var go = Put(p, root, Vector3.zero, 0, 1, false, true);
            if (!go) { lines.Add(p + " MISSING"); continue; }
            var b = BoundsOf(go);
            int tris = go.GetComponentsInChildren<MeshFilter>().Where(m => m.sharedMesh).Sum(m => m.sharedMesh.triangles.Length / 3);
            string mats = string.Join(",", go.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.name + "[" + (m.shader ? m.shader.name : "?") + "]").Distinct().Take(3));
            lines.Add($"{Path.GetFileName(p)} size {b.size.x:F2} x {b.size.y:F2} x {b.size.z:F2} centre {b.center:F2} tris {tris} mats {mats}");
            Object.DestroyImmediate(go);
        }
        Object.DestroyImmediate(root.gameObject);
        Directory.CreateDirectory("Logs/demon_fields");
        File.WriteAllLines("Logs/demon_fields/survey.txt", lines);
        Debug.Log("[DemonSurvey] " + lines.Count + " pieces; missing " + missing.Count);
    }
}
