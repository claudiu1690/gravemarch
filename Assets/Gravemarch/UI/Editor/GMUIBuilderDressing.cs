#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

// Keep the runtime art references available to every player build, including code-only builds.
public sealed class GMUIBuilderDressing : IPreprocessBuildWithReport
{
    public int callbackOrder => -100;

    public void OnPreprocessBuild(BuildReport report)
    {
        GMMenuDressingArt.BuildPlayerArt();
        GMUIBuilder.BuildReviewCardArt();
        RefreshStockBindings();
    }

    // Patch the existing generated prefab in place so hand-tuned layout and bindings survive.
    [MenuItem("Gravemarch/UI/Refresh Stock Pack Bindings")]
    public static void RefreshStockBindings()
    {
        const string path = "Assets/Gravemarch/UI/GMUIRoot.prefab";
        var prefab = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var art = AssetDatabase.LoadAssetAtPath<GMMenuDressingArt>(
                "Assets/Gravemarch/UI/Resources/GMMenuDressingArt.asset");
            if (art.RestoreLegacyArt(prefab.transform)) PrefabUtility.SaveAsPrefabAsset(prefab, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefab);
        }
    }
}
#endif
