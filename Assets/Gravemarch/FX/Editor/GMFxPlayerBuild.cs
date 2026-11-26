using UnityEditor;
using UnityEngine;

namespace Gravemarch.FXEditor
{
    /// Round 23: the FX lane's proof player (never Build/): the scenes Core last set in the build settings, into
    /// Builds/Player_r23_vfx. Run: Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxPlayerBuild.PlayerR23Vfx
    public static class GMFxPlayerBuild
    {
        public static void PlayerR23Vfx() { GMFxPursuitBuild.BuildOnly(); Register(); Build("Builds/Player_r23_vfx/Gravemarch.exe"); }

        /// Adds any FX_Sigil_* prefab missing from Core's library (what GMCoreBuild.Generate does for every Sigil prefab).
        static void Register()
        {
            var lib = Gravemarch.Core.Library.I; int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("FX_Sigil_ t:Prefab", new[] { "Assets/Gravemarch/FX/Sigil" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid); var key = System.IO.Path.GetFileNameWithoutExtension(path).Substring("FX_Sigil_".Length);
                if (lib.fx.Exists(f => f.key == key)) continue;
                lib.fx.Add(new Gravemarch.Core.Library.Named { key = key, prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path) }); n++;
            }
            EditorUtility.SetDirty(lib); AssetDatabase.SaveAssets();
            Debug.Log($"[GMFxPlayerBuild] {n} Sigil effects added to the library");
        }
        public static void PlayerR23VfxQuick() { Build("Builds/Player_r23_vfx/Gravemarch.exe"); }
        public static void PlayerR24Vfx() { Register(); Build("Builds/Player_r24_vfx/Gravemarch.exe"); }
        public static void PlayerR30bVfx() { GMFxRegentBuild.BuildOnly(); Register(); Build("Builds/Player_r30_vfx/Gravemarch.exe"); }
        public static void PlayerR30Vfx() { GMFxRegentBuild.BuildOnly(); Register(); Build("Builds/Player_r30_vfx/Gravemarch.exe"); }
        public static void PlayerR31Vfx() { GMFxGroundBuild.BuildOnly(); GMFxPlaces.BuildOnly(); Register(); Build("Builds/Player_r31_vfx/Gravemarch.exe"); }
        /// Compile check and prefabs only (no player): Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxPlayerBuild.R31Prefabs
        public static void R31Prefabs() { GMFxGroundBuild.BuildOnly(); GMFxPlaces.BuildOnly(); Register(); }
        public static void PlayerR29Vfx() { GMFxPortalBuild.BuildOnly(); Register(); Build("Builds/Player_r29_vfx/Gravemarch.exe"); }
        public static void PlayerR27Vfx() { GMFxRegentBuild.BuildOnly(); Register(); Build("Builds/Player_r27_vfx/Gravemarch.exe"); }
        public static void PlayerR26Vfx() { GMFxArenaBuild.BuildOnly(); Register(); Build("Builds/Player_r26_vfx/Gravemarch.exe"); }

        static void Build(string path)
        {
            var scenes = System.Array.ConvertAll(System.Array.FindAll(EditorBuildSettings.scenes, s => s.enabled), s => s.path);
            var opts = new BuildPlayerOptions { scenes = scenes, locationPathName = path, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None };
            var r = UnityEditor.BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[GMFxPlayerBuild] {r.summary.result}, {r.summary.totalErrors} errors, into {path}, scenes: {string.Join(", ", scenes)}");
            if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
