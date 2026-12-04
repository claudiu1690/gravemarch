using System;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using Gravemarch.CoreEditor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public sealed class GMLooksSandboxBuild : IProcessSceneWithReport
{
    const string ScenePath = "Assets/Gravemarch/World/Scenes/Battle_Blackfen.unity";
    const string Root = "Assets/Gravemarch/Sandbox/Looks/";
    const string Product = "Gravemarch Looks Sandbox";
    const string Characters = "Assets/Synty/SidekickCharacters/Characters";

    [MenuItem("Gravemarch/Sandbox/Build Blackfen Looks")]
    public static void Player()
    {
        if (!AssetDatabase.LoadAssetAtPath<Material>(GMCoreBuild.Root + "Generated/Materials/hero_template.mat"))
            GMCoreBuild.LitMat("hero_template", null, Color.black, false);
        string original = PlayerSettings.productName;
        try
        {
            PlayerSettings.productName = Product;
            const string path = "Builds/Sandbox_Looks/Gravemarch.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { ScenePath }, target = BuildTarget.StandaloneWindows64,
                locationPathName = path, extraScriptingDefines = new[] { "GM_LOOKS" }
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Looks player build " + report.summary.result);
        }
        finally { PlayerSettings.productName = original; }
    }

    public int callbackOrder => 90;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        if (report == null || scene.path != ScenePath || PlayerSettings.productName != Product) return;
        var catalogue = KnightLooksBuild.Install(scene).GetComponent<KnightLooks>();
        KnightFxBuild.Install(scene);
        var go = new GameObject("Blackfen Looks");
        SceneManager.MoveGameObjectToScene(go, scene);
        var viewer = go.AddComponent<LooksViewer>();
        viewer.outfits = catalogue;
        viewer.legacyBody = Require<Material>(GMCoreBuild.Root + "Generated/Materials/hero_template.mat");
        viewer.packMaterials = AssetDatabase.FindAssets("t:Material", new[] { Characters })
            .Select(guid => Require<Material>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
        viewer.packColourMaps = viewer.packMaterials.Select(GMCoreBuild.SourceTexture).ToArray();
        if (viewer.packMaterials.Any(m => !m.shader || !m.HasProperty("_ColorMap")))
            Debug.LogWarning("Looks: Sidekick shader dependency missing. The viewer identifies unavailable character comparisons on screen.");
        viewer.ice = Require<GameObject>("Assets/Synty/PolygonParticleFX/Prefabs/FX_ShardIce_Explosion_01.prefab");
        viewer.bloodWard = Require<GameObject>("Assets/Gravemarch/FX/Sigil/FX_Sigil_ward_blood.prefab");
        viewer.bloodBurst = Require<GameObject>("Assets/Gravemarch/FX/Sigil/FX_Sigil_burst_blood.prefab");
        var light = go.AddComponent<LooksLighting>();
        foreach (var root in scene.GetRootGameObjects())
            foreach (var field in root.GetComponentsInChildren<BattleFieldLighting>(true))
                UnityEngine.Object.DestroyImmediate(field);
        light.afterPost = Require<VolumeProfile>(Root + "R35_Blackfen_After.asset");
        light.sky = Require<Material>("Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Materials/Skybox_Swamp_Mat_01.mat");
        var renderer = Require<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
        light.ao = renderer.rendererFeatures.Single(f => f && f.name == "ScreenSpaceAmbientOcclusion");
        // Preserve the installed URP version's other SSAO settings. Serialize only its settings object.
        var copy = UnityEngine.Object.Instantiate(light.ao);
        try
        {
            var so = new SerializedObject(copy);
            var settings = so.FindProperty("m_Settings");
            settings.FindPropertyRelative("Intensity").floatValue = 1.2f;
            settings.FindPropertyRelative("Radius").floatValue = .35f;
            settings.FindPropertyRelative("DirectLightingStrength").floatValue = .4f;
            so.ApplyModifiedPropertiesWithoutUndo();
            light.aoAfter = JsonUtility.ToJson(copy);
        }
        finally { UnityEngine.Object.DestroyImmediate(copy); }
    }

    static T Require<T>(string path) where T : UnityEngine.Object =>
        AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new BuildFailedException("Looks requires " + path);
}
