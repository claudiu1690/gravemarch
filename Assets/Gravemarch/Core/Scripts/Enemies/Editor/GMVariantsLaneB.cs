using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Lane B (enemy variants, 2026-12-05): fills Resources/EnemyVariantAssets with the owned sounds, effects and clips,
    /// then runs the editor test. Batch: Tools\RunUnity.ps1 -Method Gravemarch.Core.GMVariantsLaneB.BuildAndTest
    public static class GMVariantsLaneB
    {
        const string AssetPath = "Assets/Gravemarch/Core/Scripts/Enemies/Resources/EnemyVariantAssets.asset";
        const string Snd = "Assets/Gravemarch/Audio/Clips/";
        const string Kevin = "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/";

        [MenuItem("Gravemarch/Variants/Lane B: build assets and test")]
        public static void BuildAndTest()
        {
            BuildAssets();
            string report = VariantLaneBTests.Run(out int fails);
            Directory.CreateDirectory("Logs/variants");
            File.WriteAllText("Logs/variants/laneB_test.log", report);
            Debug.Log("[LaneB]\n" + report);
            if (fails > 0 && Application.isBatchMode) EditorApplication.Exit(3);
        }

        public static void BuildAssets()
        {
            var a = AssetDatabase.LoadAssetAtPath<VariantAssets>(AssetPath);
            if (!a) { a = ScriptableObject.CreateInstance<VariantAssets>(); AssetDatabase.CreateAsset(a, AssetPath); }
            a.shieldBlockSound = Clip(Snd + "Variants/metal_drum_impact_thud_03.wav");
            a.shieldBlockFx = Fx("FX_Impact_Metal_01");
            a.shieldBlockClip = Anim(Kevin + "Shield/HumanM@BlockShield01 - Hit.fbx");
            a.halberdSound = Clip(Snd + "Variants/whoosh_slow_deep_04.wav");
            a.halberdTipFx = Fx("FX_Impact_Dirt_01");
            a.polearmAttackClip = Anim(Kevin + "Polearm/HumanM@AttackPolearm01.fbx");
            a.sentinelWakeSound = Clip(Snd + "Variants/rock_door_slide_block_move_drag_02.wav");
            var shards = Fx("FX_Grenade_Explosive_Toss_01");
            a.sentinelShardsFx = shards ? shards.GetComponentsInChildren<ParticleSystemRenderer>(true)
                .Single(renderer => renderer.name == "FX_Grenade_Explosive_Debris_01").gameObject : null;
            a.sentinelDustFx = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Synty/PolygonDungeonRealms/Prefabs/FX/FX_FallingDust_01.prefab");
            a.coffinOpenSound = Clip(Snd + "Variants/door_creak_short_03.wav");
            a.coffinSplintersFx = Fx("FX_Impact_Wood_01");
            a.bellTollSound = Clip(Snd + "UI/bell_med_ringing_02.wav");
            a.bellDustFx = Fx("FX_Dust_Big_01");
            a.hasteTrailFx = Fx("FX_Trail_Dust_01");
            a.pyreIgniteSound = Clip(Snd + "Variants/gas_small_flame_ignite_01.wav");
            a.pyreFireFx = Fx("FX_Fire_Small_02");
            a.pyreEmbersFx = Fx("FX_Embers_01");
            EditorUtility.SetDirty(a);
            AssetDatabase.SaveAssets();
            var missing = new System.Collections.Generic.List<string>();
            foreach (var f in typeof(VariantAssets).GetFields())
                if (f.GetValue(a) is Object o ? !o : true) missing.Add(f.Name);
            Debug.Log("[LaneB] EnemyVariantAssets built; missing: " + (missing.Count == 0 ? "none" : string.Join(", ", missing)));
        }

        static AudioClip Clip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        static GameObject Fx(string name)
        {
            var guid = AssetDatabase.FindAssets(name + " t:Prefab", new[] { "Assets/Synty/PolygonParticleFX" })
                .FirstOrDefault(g => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == name);
            return guid == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
        }

        static AnimationClip Anim(string fbx) => AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
    }
}
