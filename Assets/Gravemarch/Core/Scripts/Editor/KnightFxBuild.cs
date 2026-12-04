using System;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Gravemarch.CoreEditor
{
    // Register the approved FX art in the build copy of Boot. The asset references
    // survive scene changes with GM and are reachable for stripping in release builds.
    public sealed class KnightFxBuild : IProcessSceneWithReport
    {
        const string Fx = "Assets/Gravemarch/FX/";
        const string Brush = Fx + "Brushwork/FX_Brushwork_";
        const string Hovl = "Assets/Hovl Studio/Sword slash VFX/Prefabs/";
        const string Toolkit = "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/";
        const string Particles = "Assets/Synty/PolygonParticleFX/Prefabs/FX_";
        const string Rivals = "Assets/Synty/PolygonFantasyRivals/Prefabs/FX/";
        const string Generic = "Assets/Synty/PolygonGeneric/Prefabs/FX/";
        const string Dungeon = "Assets/Synty/PolygonDungeonRealms/Prefabs/FX/";
        const string DarkFantasy = "Assets/Synty/PolygonDarkFantasy/Prefabs/FX/";

        static string Step8(string key)
        {
            var path = Gravemarch.FXEditor.GMStep8Fx.PathFor(key, "original");
            return path.Substring(0, path.Length - ".prefab".Length);
        }

        internal static readonly (string key, string path)[] Kits = {
            ("rimesweep.primary", Hovl + "Sword Slash 13"),
            ("rimesweep.foe", Fx + "Hewn/FX_Hewn_frost_hit"),
            ("rimesweep.ground", Fx + "Knight/RimeWake"),
            ("shatterblow.primary", Particles + "ShardIce_Shooting_01"),
            ("shatterblow.blade", Hovl + "Sword Slash 8"),
            ("shatterblow.foe", Brush + "frost_hit"),
            ("shatterblow.frozen", Particles + "ShardIce_Explosion_01"),
            ("markingthrust.primary", Step8("swing_sword_thrust")),
            ("markingthrust.tip", Hovl + "Prick 5"),
            ("markingthrust.foe", Fx + "Hewn/FX_Hewn_curse_hit"),
            ("headsmansleap.primary", Hovl + "Spikes attack"),
            ("headsmansleap.foe", Toolkit + "Purple Impact"),
            ("rendingflurry.primary", Hovl + "Sword Slash 11"),
            ("rendingflurry.foe", Step8("hit_sword_crit")),
            ("bonebreaker.primary", Step8("gate_open")),
            ("bonebreaker.boot", Rivals + "FX_Sparks_01"),
            ("bonebreaker.foe", Step8("bone_chips")),
            ("gravequake.ground", Particles + "GroundCrack_Blast_01"),
            ("gravequake.primary", Particles + "ShardRock_Explosion_01"),
            ("gravequake.spikes", Step8("bone_burst_t3")),
            ("gravequake.foe", Particles + "Impact_Stone_01"),
            ("harvest.primary", Hovl + "Sword Slash 7"),
            ("harvest.foe", Particles + "Explosion_Body_Bloody_01"),
            ("cleave.primary", Toolkit + "Slash Blue"),
            ("cleave.foe", Fx + "Knight/CleaveContact"),
            ("cleave.ground", Fx + "Knight/CleaveWave"),
            ("weapon.slash", Hovl + "Sword Slash 1"),
            ("weapon.hit", Toolkit + "Blue Impact"),
            // Wave 2 (docs/briefs/knight_skill_vfx_design_wave2.md, owner answers 2026-12-04): no rings, no violet,
            // no embers, no wine. The optional cold-hanging steam is left out (Dungeon Realms FX_Steam_01 draws
            // default-material spheres, the reason the Sorcerer lane dropped it too).
            ("rimestomp.boot", Particles + "Trail_Exhaust_01"),
            ("rimestomp.spray", Particles + "Impact_Water_01"),
            ("rimestomp.tongue", Generic + "FX_Waterfall_Foam_01"),
            ("rimestomp.foe", Brush + "lance_cast"),
            ("doomingblow.blade", Hovl + "Sword Slash 5"),
            ("doomingblow.star", Toolkit + "Gun Muzzle Flash"),
            ("doomingblow.feet", Particles + "Gunshot_Heavy_Repeating_Tracers_Impact_01"),
            ("doomingblow.strand", DarkFantasy + "FX_Incense_01"),
            ("doomingblow.spread", Particles + "Smoke_Black_01"),
            ("warcry.mouth", Particles + "CannonShot_01"),
            ("warcry.air", Rivals + "FX_EnergyPush_01"),
            ("warcry.foe", Dungeon + "FX_FallingDust_Small_01"),
            ("aegis.shell", Step8("ward_blood")),
            ("aegis.break", Step8("burst_blood"))
        };

        public int callbackOrder => 1;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report != null && scene.path == KnightLooksBuild.Boot &&
                !PlayerSettings.productName.EndsWith(Gravemarch.CoreEditor.GMSandboxBuild.ProductSuffix, StringComparison.Ordinal))
                Install(scene);
        }

        internal static GameObject Install(Scene scene)
        {
            Gravemarch.FXEditor.GMStep8Fx.EnsureSigilSources();
            var go = new GameObject("Knight effect sources");
            SceneManager.MoveGameObjectToScene(go, scene);
            var catalogue = go.AddComponent<KnightFxSources>();
            catalogue.sources = new KnightFxSources.Source[Kits.Length];
            for (int i = 0; i < Kits.Length; i++)
            {
                var (key, path) = Kits[i];
                path += ".prefab";
                var prefab = Require<GameObject>(path);
                catalogue.sources[i] = new KnightFxSources.Source {
                    key = key, path = path, guid = AssetDatabase.AssetPathToGUID(path),
                    prefab = prefab
                };
            }
            catalogue.wardBand = Require<Texture>(Fx + "Textures/T_BrushBand.asset");
            catalogue.wardRing = Require<Texture>(Fx + "Textures/T_Ring.asset");
            return go;
        }

        static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new BuildFailedException("Missing Knight FX asset: " + path);
            return asset;
        }
    }
}
