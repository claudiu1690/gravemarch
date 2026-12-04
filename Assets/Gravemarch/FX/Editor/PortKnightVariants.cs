// looks port (lead): Unity-made prefab variants for the Knight roles that need their own asset (replaces hand-written YAML).
using UnityEditor;
using UnityEngine;

public static class PortKnightVariants
{
    static readonly (string dst, string src)[] Map = {
        ("Assets/Gravemarch/FX/Knight/CleaveContact.prefab", "Assets/Gravemarch/FX/Sigil/FX_Sigil_hit_spark.prefab"),
        ("Assets/Gravemarch/FX/Knight/CleaveWave.prefab", "Assets/Gravemarch/FX/Sigil/FX_Sigil_hit_gs_push.prefab"),
        ("Assets/Gravemarch/FX/Knight/RimeWake.prefab", "Assets/Gravemarch/FX/Sigil/FX_Sigil_gs_dust_wave.prefab"),
        ("Assets/Gravemarch/FX/Knight/StompIce.prefab", "Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardIce_Explosion_01.prefab"),
        ("Assets/Gravemarch/FX/Knight/StompRing.prefab", "Assets/Gravemarch/FX/Sigil/FX_Sigil_gs_dust_wave.prefab"),
    };

    public static void Make()
    {
        foreach (var (dst, src) in Map)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(src);
            if (!source) throw new System.Exception("missing source " + src);
            AssetDatabase.DeleteAsset(dst);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(source);
            inst.name = System.IO.Path.GetFileNameWithoutExtension(dst);
            PrefabUtility.SaveAsPrefabAsset(inst, dst);
            Object.DestroyImmediate(inst);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[PortKnightVariants] made " + Map.Length);
    }

    public static void MakeAndBuild()
    {
        Make();
        Gravemarch.CoreEditor.GMSandboxBuild.LooksPort();
    }
}
