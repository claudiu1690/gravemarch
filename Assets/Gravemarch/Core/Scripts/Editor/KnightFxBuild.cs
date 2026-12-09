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
    public sealed partial class KnightFxBuild : IProcessSceneWithReport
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

        static readonly (string key, string path)[] BaseKits = {
            ("rimesweep.primary", Hovl + "Sword Slash 13"),
            ("rimesweep.foe", Fx + "Hewn/FX_Hewn_frost_hit"),
            ("shatterblow.foe", Brush + "frost_hit"),
            ("rendingflurry.primary", Hovl + "Sword Slash 11"),
            ("rendingflurry.foe", Particles + "SwordSlash_01"),
            ("bonebreaker.primary", Particles + "Grenade_Flash_01"),
            ("bonebreaker.boot", Rivals + "FX_Sparks_01"),
            ("bonebreaker.foe", Step8("bone_chips")),
            ("harvest.primary", Hovl + "Sword Slash 7"),
            ("cleave.base.slash", Hovl + "Sword Slash 4"),
            ("cleave.primary", Toolkit + "Slash Blue"),
            ("cleave.foe", Fx + "Knight/CleaveContact"),
            ("cleave.ground", Fx + "Knight/CleaveWave"),
            // Wave 2 (docs/briefs/knight_skill_vfx_design_wave2.md, owner answers 2026-12-04): no rings, no violet,
            // no embers, no wine. The optional cold-hanging steam is left out (Dungeon Realms FX_Steam_01 draws
            // default-material spheres, the reason the Sorcerer lane dropped it too).
            ("rimestomp.boot", Particles + "Trail_Exhaust_01"),
            ("rimestomp.spray", Particles + "Impact_Water_01"),
            ("rimestomp.tongue", Generic + "FX_Waterfall_Foam_01"),
            ("rimestomp.foe", Brush + "lance_cast"),
            ("aegis.shell", Step8("ward_blood")),
            ("aegis.break", Step8("burst_blood"))
        };

        internal static readonly (string key, string path)[] Kits;

        static readonly string[] SunderingAuditionPrefabs =
        {
            Hovl + "Spatial section",
            Particles + "ShardVine_Explosion_01",
            Particles + "Grenade_Explosive_01",
            Particles + "Wind_Hard_01"
        };

        static KnightFxBuild()
        {
            Kits = BaseKits.Concat(ForkKits2).Concat(ForkKits3).Concat(ForkKits4)
                .Concat(PathLooks.Select(look => (look.Key, look.Source))).ToArray();
        }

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
            var kit = Kits;
            bool includeAudition = PlayerSettings.productName.EndsWith(GMSandboxBuild.ProductSuffix, StringComparison.Ordinal);
#if GM_SANDBOX
            includeAudition |= Application.isPlaying && Environment.GetCommandLineArgs().Contains("-sunderaudition");
#endif
            if (includeAudition)
                kit = kit.Concat(SunderingAuditionPrefabs.Select((path, i) => ($"sunder_audition_{i + 1}", path))).ToArray();
            int textureChecks = 0;
            catalogue.sources = new KnightFxSources.Source[kit.Length];
            for (int i = 0; i < kit.Length; i++)
            {
                var (key, path) = kit[i];
                path += ".prefab";
                var prefab = SelectBoundPrefab(key, Require<GameObject>(path));
                if (PathLooksByKey.TryGetValue(key, out var look))
                {
                    prefab = PreparePathLook(look, prefab, out int checkedRenderers);
                    path = AssetDatabase.GetAssetPath(prefab);
                    textureChecks += checkedRenderers;
                }
                else if (key is "gravecircle.b.stakes" or "gravecircle.b.rise" or "bulwark.a.plate")
                {
                    if (!prefab.TryGetComponent<Renderer>(out var renderer) || !HasPathTexture(renderer.sharedMaterial))
                        throw new BuildFailedException($"Knight FX texture check failed for {key} at {path}.");
                    textureChecks++;
                }
                catalogue.sources[i] = new KnightFxSources.Source {
                    key = key, path = path, guid = AssetDatabase.AssetPathToGUID(path),
                    prefab = prefab
                };
            }
            Debug.Log($"[Knight FX texture check] PASS: {textureChecks} rendered Path layers.");
            catalogue.wardBand = Require<Texture>(Fx + "Textures/T_BrushBand.asset");
            catalogue.wardRing = Require<Texture>(Fx + "Textures/T_Ring.asset");
            return go;
        }

        internal static GameObject SelectBoundPrefab(string key, GameObject prefab)
        {
            var layer = key switch
            {
                "rendingflurry.foe" => "FX_SwordSlash_Sparks_Sideways_01",
                "aegis.b.break" => "FX_Explosion_Body_Blood_01",
                _ => null
            };
            return layer == null ? prefab : prefab.GetComponentsInChildren<ParticleSystemRenderer>(true)
                .Single(renderer => renderer.name == layer).gameObject;
        }

        static T Require<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new BuildFailedException("Missing Knight FX asset: " + path);
            return asset;
        }
    }
}
