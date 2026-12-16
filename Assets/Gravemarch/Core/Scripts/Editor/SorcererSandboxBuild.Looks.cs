using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    public sealed partial class SorcererSandboxBuild
    {
        const string Parts = "Assets/Synty/SidekickCharacters/Resources/Meshes/Outfits/FantasySorcerers/";
        static readonly string[] Names = { "Hedge sorcerer", "Grave scholar", "Witch-warden", "Gravecaller" };
        static void InstallLooks(SorcererCatalogue cat)
        {
            var lib = Load<Library>(GMCoreBuild.Root + "Resources/GMCoreLibrary.asset");
            var skeleton = UnityEngine.Object.Instantiate(lib.heroSkeleton);
            try
            {
                var animator = skeleton.GetComponentInChildren<Animator>(true);
                GMCoreBuild.Grip(animator, out var palm, out _);
                var left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                var middle = animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
                var leftPalm = left.InverseTransformPoint(Vector3.Lerp(left.position,middle.position,.72f));
                string proofPick = Path.Combine(Options,"ray_hold_pick.txt");
                string measuredPick=File.Exists(proofPick) ? File.ReadAllText(proofPick).Trim() : "A";
                string pick = (Environment.GetEnvironmentVariable("GM_SORC_RAY_PICK") ?? measuredPick).ToUpperInvariant();
                if (pick!="A" && pick!="B" && pick!="C") throw new BuildFailedException("Expected ray pick A, B or C");
                cat.rayHold = "s_c_ray_" + pick.ToLowerInvariant();
                if (Environment.GetEnvironmentVariable("GM_SORC_RAY_STRAFE")=="1")
                {
                    const string dir="Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/";
                    string[] dirs={"Forward","ForwardRight","Right","BackwardRight","Backward","BackwardLeft","Left","ForwardLeft"};
                    cat.rayStrafe=dirs.Select(d=>{
                        string path=dir+(d=="Forward" || d=="Backward" ? "Run/HumanM@Run01_" :
                            "Strafe/StrafeRun/HumanM@StrafeRun01_")+d+".fbx";
                        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview"));
                    }).ToArray();
                }
                cat.thinWitherSmoke=Environment.GetEnvironmentVariable("GM_SORC_THIN_SMOKE")=="1";
                cat.useFallbackIce = Environment.GetEnvironmentVariable("GM_SORC_ICE_PICK") == "B";
                var grip = AssetDatabase.LoadAllAssetsAtPath("Assets/Kevin Iglesias/Human Animations/Animations/Masked Poses/HumanM@WeaponHoldPolearm01.fbx")
                    .OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview"));
                grip.SampleAnimation(animator.gameObject,0);
                cat.gripBones = Enumerable.Range((int)HumanBodyBones.LeftThumbProximal,
                    (int)HumanBodyBones.RightLittleDistal-(int)HumanBodyBones.LeftThumbProximal+1)
                    .Select(n=>(HumanBodyBones)n).Where(b=>animator.GetBoneTransform(b)).ToArray();
                cat.gripRotations=cat.gripBones.Select(b=>animator.GetBoneTransform(b).localRotation).ToArray();
                var idle = Library.AnimClip("s_idle_cast");
                var legs = Library.AnimClip("k_idle");
                if (!idle || !legs) throw new BuildFailedException("Missing the Sorcerer staff sheet idle clips.");
                var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                var fingers = animator.gameObject.AddComponent<HandGrip>();
                fingers.Setup();
                SorcererStaffSheet.Pose(animator, legs, idle, idle.length * .35f, casting: false);
                fingers.ApplyNow();
                float heldPalmHeight = hand.TransformPoint(palm).y - skeleton.transform.position.y;
                var baseParts = ReadOutfit(3);
                baseParts.Remove("ABAC");
                int palette=2; // The midnight set keeps the wide hat dark under the battle grade.
                string selectedPalette=Environment.GetEnvironmentVariable("GM_SORC_PALETTE");
                if (!string.IsNullOrEmpty(selectedPalette) && (!int.TryParse(selectedPalette,out palette) || palette<1 || palette>4))
                    throw new BuildFailedException("Expected garment palette 1..4");
                cat.looks = new KnightLooks.Set[Names.Length];
                cat.staffGrips = new SorcererCatalogue.StaffGrip[Names.Length];
                var staves = new[]
                {
                    ("PolygonDarkFantasy", "01"), ("PolygonDarkFantasy", "01"),
                    ("PolygonDarkFortress", "01"), ("PolygonDungeonRealms", "06")
                };
                for (int i = 0; i < staves.Length; i++)
                {
                    var parts = i == 0 ? WizardPartsFor(1,true,2,3) : new Dictionary<string, string>(baseParts);
                    if (i >= 1) { parts.Remove("AFAC"); Replace("04_10TORS 06_22AHED 02_13ALWL 02_14ALWR 02_15HNDL 02_16HNDR 02_20FOTL 02_21FOTR"); }
                    if (i == 2) Replace("07_22AHED 07_11AUPL 07_12AUPR 05_27AHPL 05_28AHPR 02_29ASHL 02_30ASHR");
                    if (i == 3)
                    {
                        parts.Remove("AHPL"); parts.Remove("AHPR");
                        Replace("07_22AHED 01_10TORS 01_17HIPS 03_11AUPL 03_12AUPR 03_29ASHL 03_30ASHR");
                    }
                    var (pack, num) = staves[i];
                    var staff = Load<GameObject>($"Assets/Synty/{pack}/Prefabs/Weapons/SM_Wep_Staff_{num}.prefab");
                    var held = UnityEngine.Object.Instantiate(staff, hand, false);
                    try
                    {
                        var up = (Vector3.up + skeleton.transform.right * .20f).normalized;
                        held.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(skeleton.transform.forward, up), up);
                        cat.staffGrips[i] = SorcererStaffSheet.MeasureGrip(held.transform, heldPalmHeight);
                    }
                    finally { UnityEngine.Object.DestroyImmediate(held); }
                    cat.looks[i] = new KnightLooks.Set
                    {
                        name = Names[i],
                        rightPalm = palm, leftPalm = leftPalm,
                        sword = staff,
                        parts = parts.Values.Select(n => new KnightLooks.Part { prefab = Load<GameObject>(Parts + n + ".fbx"), sorcerer = true }).ToArray(),
                        // Owner (2026-12-05, hero select): the charcoal robe, Synty's shipped FantasyKnights_02 material
                        // on the clothing parts of every look (hall and battle share these presets); the beard and hair
                        // keep the shipped Sorcerer material of the chosen palette so the beard stays white.
                        preset = GMCoreBuild.SidekickPreset("FantasyKnights", 2),
                        hairPreset = RobePreset(palette-1)
                    };
                    void Replace(string list)
                    {
                        foreach (var token in list.Split(' ')) { string name = "SK_FANT_SORC_" + token + "_HU01"; parts[HeroBody.Code(name)] = name; }
                    }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(skeleton); }
            cat.staffSurvey = new[] { ("PolygonDungeonRealms", 6), ("PolygonDarkFortress", 3), ("PolygonDarkFantasy", 1) }
                .SelectMany(pack => Enumerable.Range(1, pack.Item2).Select(n => Load<GameObject>($"Assets/Synty/{pack.Item1}/Prefabs/Weapons/SM_Wep_Staff_{n:00}.prefab")))
                .ToArray();
            cat.cardIcons = new[]{"ICON_DarkFantasyMenus_Sword_01_Clean","ICON_SM_Wep_Staff_01_DarkFantasy_Clean",
                "SPR_DarkFantasyMenus_Icon_Swords_01","ICON_DarkFantasyMenus_Spell_02_Clean",
                "SPR_DarkFantasy_Greeble_Banner_01","SPR_DarkFantasyMenus_Sigil_Diamond_Medium_01"}.Select(name =>
                AssetDatabase.FindAssets(name + " t:Sprite").Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => Path.GetFileNameWithoutExtension(p) == name).Select(Load<Sprite>).First()).ToArray();
        }

        // Matching shipped materials for the Sidekick Tool's Fantasy Sorcerers
        // clothing presets. Preset 03 has olive torso and hip swatches.
        static Material RobePreset(int palette) =>
            GMCoreBuild.SidekickPreset("FantasySorcerers", new[] { 6, 2, 3, 5 }[palette]);

        static readonly string[] PaletteNames = { "Sorcerers 06 bronze", "Sorcerers 02 midnight", "Sorcerers 03 olive", "Sorcerers 05 dark violet" };
        static string OutfitDir(int n) => $"Assets/Synty/SidekickCharacters/Characters/FantasySorcerers/FantasySorcerers_{n:00}";
        static Dictionary<string,string> ReadOutfit(int n) =>
            File.ReadLines($"{OutfitDir(n)}/FantasySorcerers_{n:00}.sk").Where(l=>l.StartsWith("- Name: SK_FANT_SORC_"))
                .Select(l=>l.Substring(8).Trim()).ToDictionary(HeroBody.Code);
        static Dictionary<string,string> WizardPartsFor(int outfit,bool longSkirt,int beard,int hat)
        {
            var parts=ReadOutfit(outfit);
            foreach(var code in new[]{"AFAC","AHED","FCHR","ABAC","ASHL","ASHR"}) parts.Remove(code);
            if(longSkirt) Set("01_17HIPS");
            if(beard!=0) Set($"{beard:00}_09FCHR");
            if(hat!=0) { parts.Remove("HAIR"); Set($"{hat:00}_22AHED"); }
            void Set(string token) { string name="SK_FANT_SORC_"+token+"_HU01"; parts[HeroBody.Code(name)]=name; }
            return parts;
        }

        // These weapons use a shared colour atlas. Sample the model's real UVs in the build
        // scene to put the glow at the red facets, including an off-centre crooked branch.
        static bool FindGem(GameObject staff, out Vector3 centre)
        {
            var bounds = new Bounds();
            bool found = false;
            foreach (var filter in staff.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                var mat = filter.GetComponent<Renderer>()?.sharedMaterial;
                if (!mesh || !mat) continue;
                var texture = mat.HasProperty("_Albedo_Map") ? mat.GetTexture("_Albedo_Map") : mat.mainTexture;
                if (!texture) continue;
                using var data = MeshUtility.AcquireReadOnlyMeshData(mesh);
                using var positions = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Temp);
                using var uv = new NativeArray<Vector2>(mesh.vertexCount, Allocator.Temp);
                data[0].GetVertices(positions); data[0].GetUVs(0, uv);
                var rt = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var prev = RenderTexture.active;
                var pixels = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
                try
                {
                    Graphics.Blit(texture, rt); RenderTexture.active = rt;
                    pixels.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    var transform = staff.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                    for (int i = 0; i < mesh.vertexCount; i++)
                    {
                        if (positions[i].y < mesh.bounds.center.y) continue;
                        var c = pixels.GetPixelBilinear(uv[i].x, uv[i].y);
                        if (c.r < .30f || c.r < c.g * 1.8f || c.r < c.b * 1.5f) continue;
                        var at = transform.MultiplyPoint3x4(positions[i]);
                        if (!found) { bounds = new Bounds(at, Vector3.zero); found = true; } else bounds.Encapsulate(at);
                    }
                }
                finally { RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.DestroyImmediate(pixels); }
            }
            centre = bounds.center; return found;
        }
    }
}
