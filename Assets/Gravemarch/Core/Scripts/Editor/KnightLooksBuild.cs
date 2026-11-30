using System;
using System.Collections.Generic;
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
        const string Arena = "Assets/Gravemarch/World/Scenes/Battle_ColdHarrow.unity";
        const string Outfits = "Assets/Synty/SidekickCharacters/Resources/Meshes/Outfits/";
        const string Dungeon = "PolygonDungeonRealms";

        static readonly KnightLooks.Set[] Sets =
        {
            Look("Worn soldier", "Weathered iron, dark leather and umber cloth", false,
                new(.43f, .40f, .36f), new(.32f, .24f, .17f), new(.39f, .31f, .22f), new(.46f, .41f, .35f),
                Dungeon, "Sword_Large_03", .054f, -.0715f, .30f, 0f,
                new(.91f, .87f, .80f), new(.85f, .79f, .70f),
                "S06 22AHED 11AUPL 12AUPR", "K05 10TORS 17HIPS",
                "S02 13ALWL 14ALWR 15HNDL 16HNDR 18LEGL 19LEGR 20FOTL 21FOTR"),
            Look("Knight", "Steel and slate blue with aged brass sword trim", false,
                new(.62f, .66f, .70f), new(.25f, .22f, .18f), new(.30f, .40f, .54f), new(.48f, .51f, .55f),
                Dungeon, "Sword_Large_02", .045f, -.083f, .25f, 0f,
                new(.95f, .98f, 1f), new(.86f, .77f, .62f),
                "K02 22AHED 10TORS 11AUPL 12AUPR 13ALWL 14ALWR 15HNDL 16HNDR 17HIPS 20FOTL 21FOTR 29ASHL 30ASHR 31AEBL 32AEBR",
                "K01 18LEGL 19LEGR"),
            Look("Dark knight", "Gunmetal, charcoal and dark iron trim", true,
                new(.34f, .37f, .41f), new(.19f, .17f, .15f), new(.25f, .25f, .27f), new(.40f, .42f, .46f),
                "PolygonDarkFortress", "Sword_03", .043f, -.107f, .34f, 90f,
                new(.80f, .85f, .91f), new(.73f, .77f, .82f),
                "K04 22AHED 29ASHL 30ASHR 33AKNL 34AKNR", "K02 24ABAC",
                "K03 10TORS 11AUPL 12AUPR 13ALWL 14ALWR 15HNDL 16HNDR 17HIPS 18LEGL 19LEGR 20FOTL 21FOTR 31AEBL 32AEBR"),
            Look("Grave champion", "Blackened steel, antique pewter and bone cloth", true,
                new(.23f, .25f, .29f), new(.19f, .17f, .14f), new(.75f, .70f, .59f), new(.59f, .57f, .52f),
                "PolygonDarkFantasy", "Sword_01", .045f, -.093f, .32f, 90f,
                new(.79f, .83f, .89f), new(.88f, .86f, .80f),
                "K07 22AHED", "K04 10TORS 17HIPS 20FOTL 21FOTR 25AHPF 27AHPL 28AHPR",
                "K05 29ASHL 30ASHR", "K01 11AUPL 12AUPR 13ALWL 14ALWR 15HNDL 16HNDR 31AEBL 32AEBR",
                "K02 18LEGL 19LEGR 33AKNL 34AKNR", "K11 24ABAC"),
        };

        static KnightLooks.Set Look(string name, string finish, bool closed,
            Color metal, Color leather, Color cloth, Color trim, string pack, string sword,
            float rightY, float leftY, float bladeY, float roll, Color bladeTint, Color swordTrim, params string[] groups)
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
                palette = new GearLooks.Palette { metal = metal, leather = leather, cloth = cloth, trim = trim },
                swordPath = $"Assets/Synty/{pack}/Prefabs/Weapons/SM_Wep_{sword}.prefab",
                rightGripY = rightY, leftGripY = leftY, bladeStartY = bladeY,
                swordRotation = Quaternion.Euler(0f, roll, 0f), bladeTint = bladeTint, swordTrim = swordTrim,
            };
        }

        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null) return;
            bool sandbox = PlayerSettings.productName.EndsWith(" Knight Sandbox", StringComparison.Ordinal);
            if (scene.path == (sandbox ? Arena : Boot)) Install(scene);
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
                    UnityEngine.Object.DontDestroyOnLoad(looks);
                    UnityEngine.Object.DontDestroyOnLoad(effects);
                }
            };
        }

        static GameObject Install(Scene scene)
        {
            var library = AssetDatabase.LoadAssetAtPath<Library>(GMCoreBuild.Root + "Resources/GMCoreLibrary.asset");
            var gear = AssetDatabase.LoadAssetAtPath<GearLooks>(GMGearLooksBuild.AssetPath);
            if (!library || !library.heroSkeleton || !gear)
                throw new BuildFailedException("Knight looks require GMCoreLibrary and GMGearLooks.");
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
                    set.knightMap = gear.Find("helm_B")?.baseMap;
                    set.sorcererMap = gear.Find("helm_A")?.baseMap;
                    if (!set.knightMap || !set.sorcererMap)
                        throw new BuildFailedException("Knight looks require the approved armour colour maps.");
                    set.sword = Load(set.swordPath);
                    foreach (var part in set.parts) part.prefab = Load(part.path);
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

        static GameObject Load(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!asset) throw new BuildFailedException("Missing Knight look asset: " + path);
            return asset;
        }
    }
}
