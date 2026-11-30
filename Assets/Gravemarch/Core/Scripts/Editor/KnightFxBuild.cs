using System;
using System.Linq;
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
        const string Sigil = Fx + "Sigil/FX_Sigil_";
        const string Brush = Fx + "Brushwork/FX_Brushwork_";
        const string Hovl = "Assets/Hovl Studio/Sword slash VFX/Prefabs/";
        const string Toolkit = "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/";
        const string Particles = "Assets/Synty/PolygonParticleFX/Prefabs/FX_";
        const string Rivals = "Assets/Synty/PolygonFantasyRivals/Prefabs/FX/";

        static readonly (string key, string path, string layers, float cap)[] Kits = {
            ("rimesweep.primary", Hovl + "Sword Slash 13", "Sword Slash 13|Slash2|SlashSmoke|Sparks", 1.4f),
            ("rimesweep.foe", Fx + "Hewn/FX_Hewn_frost_hit", "burst|chips", 1f),
            ("rimesweep.ground", Sigil + "gs_dust_wave", "dust", 1f),
            ("shatterblow.primary", Particles + "ShardIce_Shooting_01",
                "FX_ShardIce_Shooting_01|FX_ShardIce_Smaller_Trail_01|FX_ShardIce_Debris_02|FX_ShardIce_Blast_Trail_01|FX_ShardIce_Dust_Trail_01", 1f),
            ("shatterblow.blade", Hovl + "Sword Slash 8", "Sword Slash 8|Trail|Cut|Sparks", 1f),
            ("shatterblow.foe", Brush + "frost_hit", "star|spikes", 1f),
            ("shatterblow.frozen", Particles + "ShardIce_Explosion_01",
                "FX_ShardIce_Explosion_01|FX_ShardIce_Smaller_01|FX_ShardIce_Debris_End_01|FX_ShardIce_Debris_End_02", 1f),
            ("markingthrust.primary", Sigil + "swing_sword_thrust", "fin_streak", 1.3f),
            ("markingthrust.tip", Fx + "Step8/FX_Step8_t_mark_prick_prick5", "Prick 5|Trail|Sparks", 1f),
            ("markingthrust.foe", Fx + "Hewn/FX_Hewn_curse_hit", "burst|chips", 1f),
            ("headsmansleap.primary", Hovl + "Spikes attack", "Spikes attack|Spikes|SparksLong|SmokeDark", 1.5f),
            ("headsmansleap.foe", Toolkit + "Purple Impact", "Purple Impact|Sparks", 1f),
            ("headsmansleap.ground", Particles + "MagicBlast_02", "FX_MagicBlast_Ground_02", 1f),
            ("rendingflurry.primary", Hovl + "Sword Slash 11", "Sword Slash 11|SlashSmoke|Sparks", 1.3f),
            ("rendingflurry.foe", Sigil + "hit_sword_crit", "fin_line|fin_sparks", 1f),
            ("bonebreaker.primary", Sigil + "gate_open", "dust|fall", 1f),
            ("bonebreaker.boot", Rivals + "FX_Sparks_01", "FX_Sparks_01", 1f),
            ("bonebreaker.foe", Sigil + "bone_chips", "chips", 1.3f),
            ("gravequake.ground", Particles + "GroundCrack_Blast_01", "FX_GroundCrack_01|FX_GroundCrack_Dust_01", 1.4f),
            ("gravequake.primary", Particles + "ShardRock_Explosion_01",
                "FX_ShardRock_Smaller_01|FX_ShardRock_Debris_End_01|FX_ShardRock_Debris_End_02", 1f),
            ("gravequake.spikes", Sigil + "bone_burst_t3", "main|sides|clods|crumbs", 1f),
            ("gravequake.foe", Particles + "Impact_Stone_01", "FX_Impact_Stone_01|FX_Impact_Dust_01", 1f),
            ("harvest.primary", Hovl + "Sword Slash 7", "Sword Slash 7|Slash|Slashes", 1f),
            ("harvest.foe", Particles + "Explosion_Body_Bloody_01", "FX_Explosion_Body_Bloody_01|FX_Explosion_Body_Blood_01", 1f),
            ("cleave.primary", Toolkit + "Slash Blue", "Slash|Core|Sparks", 1f),
            ("cleave.foe", Sigil + "hit_spark", "fin_flash|fin_sparks", 1.5f),
            ("cleave.ground", Sigil + "hit_gs_push", "dust|streaks", 1f)
        };

        public int callbackOrder => 1;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report != null && scene.path == KnightLooksBuild.Boot &&
                !PlayerSettings.productName.EndsWith(" Knight Sandbox", StringComparison.Ordinal))
                Install(scene);
        }

        internal static GameObject Install(Scene scene)
        {
            var go = new GameObject("Knight effect sources");
            SceneManager.MoveGameObjectToScene(go, scene);
            var catalogue = go.AddComponent<KnightFxSources>();
            catalogue.sources = new KnightFxSources.Source[Kits.Length];
            for (int i = 0; i < Kits.Length; i++)
            {
                var (key, path, layers, cap) = Kits[i];
                path += ".prefab";
                var prefab = Require<GameObject>(path);
                var renderers = prefab.GetComponentsInChildren<Renderer>(true);
                foreach (string layer in layers.Split('|'))
                    if (!renderers.Any(r => r.name == layer && r.sharedMaterial))
                        throw new BuildFailedException($"{key}: missing renderer/material {layer} in {path}");
                catalogue.sources[i] = new KnightFxSources.Source {
                    key = key, path = path, guid = AssetDatabase.AssetPathToGUID(path),
                    prefab = prefab, layers = layers.Split('|'), scaleCap = cap
                };
            }
            catalogue.spriteShader = Require<Shader>(Fx + "Shaders/GMFxSprite.shader");
            catalogue.facetShader = Require<Shader>(Fx + "Shaders/GMFxFacet.shader");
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
