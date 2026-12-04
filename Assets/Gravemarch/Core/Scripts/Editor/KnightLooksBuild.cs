using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravemarch.CoreEditor
{
    public sealed class KnightLooksBuild : IProcessSceneWithReport
    {
        internal const string Boot = "Assets/Gravemarch/Core/Scenes/Boot.unity";
        const string Outfits = "Assets/Synty/SidekickCharacters/Resources/Meshes/Outfits/";
        const string DarkFortress = "PolygonDarkFortress";
        const string DarkFantasy = "PolygonDarkFantasy";

        static readonly KnightLooks.Set[] Sets =
        {
            Look("Worn soldier", "Weathered iron, dark leather and a charcoal hood", false, 2,
                DarkFantasy, "Sword_03", .039f, -.067f, .165f, 0f,
                "S06 22AHED 11AUPL 12AUPR", "K05 10TORS 17HIPS",
                "S02 13ALWL 14ALWR 15HNDL 16HNDR 18LEGL 19LEGR 20FOTL 21FOTR"),
            Look("Knight", "Dark iron, charcoal cloth and steel trim", false, 4,
                DarkFortress, "Sword_02", .060f, -.093f, .34f, 90f,
                "K02 22AHED 10TORS 11AUPL 12AUPR 13ALWL 14ALWR 15HNDL 16HNDR 17HIPS 20FOTL 21FOTR 29ASHL 30ASHR 31AEBL 32AEBR",
                "K01 18LEGL 19LEGR"),
            WithPartPalette(Look("Dark knight", "Gunmetal, charcoal and dark iron trim", true, 2,
                DarkFortress, "Sword_03", .043f, -.107f, .34f, 90f,
                "K04 22AHED 29ASHL 30ASHR 33AKNL 34AKNR", "K02 24ABAC",
                "K03 10TORS 11AUPL 12AUPR 13ALWL 14ALWR 15HNDL 16HNDR 17HIPS 18LEGL 19LEGR 20FOTL 21FOTR 31AEBL 32AEBR"),
                4, "13ALWL", "14ALWR"),
            WithPartPalette(Look("Grave champion", "Blackened steel, antique pewter and worn leather", true, 5,
                DarkFantasy, "Sword_01", .045f, -.093f, .32f, 90f,
                "K07 22AHED", "K04 10TORS 17HIPS 20FOTL 21FOTR 25AHPF 27AHPL 28AHPR",
                "K05 29ASHL 30ASHR", "K01 11AUPL 12AUPR 13ALWL 14ALWR 15HNDL 16HNDR 31AEBL 32AEBR",
                "K02 18LEGL 19LEGR 33AKNL 34AKNR", "K11 24ABAC"),
                2, "17HIPS"),
        };

        // Keep the shipped colour maps. These parts use different palette cells for their trim.
        static KnightLooks.Set WithPartPalette(KnightLooks.Set set, int colourSet, params string[] slots)
        {
            foreach (string slot in slots)
                set.parts.Single(part => part.path.EndsWith($"_{slot}_HU01.fbx", StringComparison.Ordinal))
                    .colourSetOverride = colourSet;
            return set;
        }

        static KnightLooks.Set Look(string name, string finish, bool closed,
            int colourSet, string pack, string sword,
            float rightY, float leftY, float bladeY, float roll, params string[] groups)
        {
            var parts = new List<KnightLooks.Part>();
            foreach (string group in groups)
            {
                string[] tokens = group.Split(' ');
                string variant = tokens[0].Substring(1);
                bool sorcerer = tokens[0][0] == 'S';
                string folder = sorcerer ? "FantasySorcerers" : "FantasyKnights";
                string code = sorcerer ? "SORC" : "KNGT";
                for (int i = 1; i < tokens.Length; ++i)
                    parts.Add(new() { path = $"{Outfits}{folder}/SK_FANT_{code}_{variant}_{tokens[i]}_HU01.fbx", sorcerer = sorcerer });
            }
            // Seats and rolls are in the source mesh's coordinates (metres, blade along +Y).
            return new()
            {
                name = name, finish = finish, closedHelm = closed, parts = parts.ToArray(),
                colourSet = colourSet,
                swordPath = $"Assets/Synty/{pack}/Prefabs/Weapons/SM_Wep_{sword}.prefab",
                rightGripY = rightY, leftGripY = leftY, bladeStartY = bladeY,
                swordRotation = Quaternion.Euler(0f, roll, 0f),
            };
        }

        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report != null && scene.path == Boot) Install(scene);
        }

        [InitializeOnLoadMethod]
        static void InstallForEditorPlay()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode) return;
                var boot = SceneManager.GetSceneByPath(Boot);
                if (boot.IsValid() && boot.isLoaded)
                {
                    var looks = Install(boot);
                    var effects = KnightFxBuild.Install(boot);
                    var sorcerer = SorcererSandboxBuild.Install(boot);
                    UnityEngine.Object.DontDestroyOnLoad(sorcerer);
                    UnityEngine.Object.DontDestroyOnLoad(looks);
                    UnityEngine.Object.DontDestroyOnLoad(effects);
                }
            };
        }

        internal static GameObject Install(Scene scene)
        {
            var library = AssetDatabase.LoadAssetAtPath<Library>(GMCoreBuild.Root + "Resources/GMCoreLibrary.asset");
            if (!library || !library.heroSkeleton)
                throw new BuildFailedException("Knight looks require the GMCoreLibrary hero skeleton.");
            var skeleton = UnityEngine.Object.Instantiate(library.heroSkeleton);
            try
            {
                var animator = skeleton.GetComponentInChildren<Animator>(true);
                if (!animator || !animator.isHuman)
                    throw new BuildFailedException("Knight looks require the humanoid Sidekick hero skeleton.");
                GMCoreBuild.Grip(animator, out var rightPalm, out var rotation);
                var left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                var middle = animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
                var index = animator.GetBoneTransform(HumanBodyBones.LeftIndexProximal);
                var little = animator.GetBoneTransform(HumanBodyBones.LeftLittleProximal);
                if (!little) little = animator.GetBoneTransform(HumanBodyBones.LeftRingProximal);
                if (GMCoreBuild.GripFallback || !left || !middle || !index || !little)
                    throw new BuildFailedException("Knight looks require the Sidekick hero's mapped hand and finger bones.");
                Vector3 normal = Vector3.Cross(index.position - little.position, middle.position - left.position).normalized;
                Vector3 leftPalm = left.InverseTransformPoint(Vector3.Lerp(left.position, middle.position, .7f) + normal * .025f);

                foreach (var set in Sets)
                {
                    set.rightPalm = rightPalm;
                    set.leftPalm = leftPalm;
                    set.preset = GMCoreBuild.SidekickPreset("FantasyKnights", set.colourSet);
                    set.knightMap = set.sorcererMap = set.preset.GetTexture("_ColorMap") as Texture2D;
                    CheckArmour(set.preset, set.knightMap, set.name);
                    set.sword = Load(set.swordPath);
                    if (!set.sword.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials)
                        .Any(m => m && m.HasProperty("_Albedo_Map") && m.GetTexture("_Albedo_Map") is Texture2D))
                        throw new BuildFailedException("Knight sword has no Synty albedo map: " + set.swordPath);
                    foreach (var part in set.parts)
                    {
                        string path = part.path;
                        if (AssetDatabase.IsValidFolder(SidekickBuildResources.Staged))
                            path = path.Replace(SidekickBuildResources.Source + "/", SidekickBuildResources.Staged + "/");
                        part.prefab = Load(path);
                        if (part.colourSetOverride != 0)
                        {
                            var preset = GMCoreBuild.SidekickPreset("FantasyKnights", part.colourSetOverride);
                            part.colourMapOverride = preset.GetTexture("_ColorMap") as Texture2D;
                            CheckArmour(preset, part.colourMapOverride, part.path);
                        }
                    }
                }

                var catalogue = new GameObject("Knight looks");
                SceneManager.MoveGameObjectToScene(catalogue, scene);
                var looks = catalogue.AddComponent<KnightLooks>();
                looks.handRotation = rotation;
                looks.sets = Sets;
                return catalogue;
            }
            finally { UnityEngine.Object.DestroyImmediate(skeleton); }
        }

        static void CheckArmour(Material material, Texture2D map, string name)
        {
            if (!material || !material.HasProperty("_ColorMap") || !map ||
                map.width != 32 || map.height != 32)
                throw new BuildFailedException(name + " requires its Sidekick material and a shipped 32 x 32 colour map.");
        }

        static GameObject Load(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!asset) throw new BuildFailedException("Missing Knight look asset: " + path);
            return asset;
        }
    }
}
