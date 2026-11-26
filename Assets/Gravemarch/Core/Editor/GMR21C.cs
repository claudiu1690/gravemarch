using System.IO;
using System.Linq;
using System.Collections.Generic;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    /// Round 21, Core C (places on the field, the Reaping, the lord's guard): the props library and the test player.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMR21C.PlayerR21cTest -Log docs/core_c_r21_build.log
    /// Test players go to Builds/Player_r21c (never Build/). The core library (GMCoreLibrary) is not regenerated here.
    public static class GMR21C
    {
        const string Out = "Assets/Gravemarch/Core/Generated/FieldPlaces/";
        const string DF = "Assets/Synty/PolygonDarkFortress/Prefabs/Props/";

        public static void Prepare()
        {
            Directory.CreateDirectory(Out);
            var path = "Assets/Gravemarch/Core/Resources/GMFieldPlaces.asset";
            var lib = AssetDatabase.LoadAssetAtPath<FieldPlacesLib>(path);
            if (!lib) { lib = ScriptableObject.CreateInstance<FieldPlacesLib>(); AssetDatabase.CreateAsset(lib, path); }
            GameObject L(string n) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(DF + n + ".prefab"); if (!g) Debug.LogWarning("[GMR21C] missing " + n); return g; }
            lib.urns = new[] { "SM_Prop_Urn_01", "SM_Prop_Urn_02", "SM_Prop_Urn_03", "SM_Prop_Urn_04", "SM_Prop_Urn_05", "SM_Prop_Urn_06" }.Select(L).Where(g => g).ToArray();
            lib.urnsBroken = new[] { "SM_Prop_Urn_Damaged_01", "SM_Prop_Urn_Damaged_02", "SM_Prop_Urn_01_Damaged_01" }.Select(L).Where(g => g).ToArray();
            lib.reliquary = L("SM_Prop_Chest_01");
            lib.brazier = L("SM_Prop_Brazier_01");
            lib.altar = L("SM_Prop_Altar_01");
            lib.ring = Mat("place_ring", "Legacy Shaders/Particles/Alpha Blended");
            lib.mapMark = Mat("place_mapmark", "Legacy Shaders/Particles/Alpha Blended");
            EditorUtility.SetDirty(lib); AssetDatabase.SaveAssets();
            Debug.Log($"[GMR21C] field places library: urns {lib.urns.Length}, broken {lib.urnsBroken.Length}, reliquary {(lib.reliquary ? "ok" : "MISSING")}, brazier {(lib.brazier ? "ok" : "MISSING")}, altar {(lib.altar ? "ok" : "MISSING")}, ring {(lib.ring ? lib.ring.shader.name : "MISSING")}");
        }

        static Material Mat(string name, string shader)
        {
            var p = Out + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            var sh = Shader.Find(shader);
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
            else if (sh) m.shader = sh;
            if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            EditorUtility.SetDirty(m);
            return m;
        }

        public static void PlayerR21cTest() { Prepare(); BuildExe("Builds/Player_r21c/Gravemarch.exe"); }
        /// Round 26: Keep Terrace (scene rebuilt by World's TerraceBuilder first), core library regenerated, test player.
        public static void PlayerR26() { TerraceBuilder.Build(); Prepare(); GMCoreBuild.Generate(); BuildExe("Builds/Player_r26_corec/Gravemarch.exe"); }
        /// Round 27: Gallows Heath, the Pale Keep, Keep Terrace (rebuilt), the start-corner / road-end markers; then the player.
        public static void PlayerR27() { HeathBuilder.Build(); TerraceBuilder.Build(); TerraceBuilder.BuildBoss(); WorldMarkers27.Patch(); Prepare(); GMCoreBuild.Generate(); BuildExe("Builds/Player_r27_corec/Gravemarch.exe"); }
        /// Round 31 (Core C): Gallows Heath (pools, sky, the tree and its hangs), Keep Terrace and the Pale Keep (box faces, the dais) rebuilt.
        public static void PlayerR31() { HeathBuilder.Build(); TerraceBuilder.Build(); TerraceBuilder.BuildBoss(); Prepare(); GMCoreBuild.Generate(); BuildExe("Builds/Player_r31_corec/Gravemarch.exe"); }
        /// Round 31 (Core C), second build: Gallows Heath rebuilt (sky mapping, gates), The Rounds' slots and gates on the three Hold fields.
        public static void PlayerR31b() { HeathBuilder.Build(); WorldRounds31.Patch(); Prepare(); GMCoreBuild.Generate(); BuildExe("Builds/Player_r31_corec/Gravemarch.exe"); }
        public static void PlayerR21cQuick() { BuildExe("Builds/Player_r21c/Gravemarch.exe"); }
        /// With the core library regenerated (registers VFX's new place keys: shrine_dark, altar_awake, altar_pact_due, reliquary_guard).
        public static void PlayerR21cFull() { Prepare(); GMCoreBuild.Generate(); BuildExe("Builds/Player_r21c/Gravemarch.exe"); }

        static void BuildExe(string path)
        {
            const string Root = "Assets/Gravemarch/Core/";
            var list = new List<string> { Root + "Scenes/Boot.unity" };
            if (Directory.Exists("Assets/Gravemarch/World/Scenes"))
                list.AddRange(Directory.GetFiles("Assets/Gravemarch/World/Scenes", "*.unity", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')));
            list.Add(Root + "Scenes/GM_StandIn_Battle.unity");
            list.Add(Root + "Scenes/GM_StandIn_Map.unity");
            var scenes = list.Where(File.Exists).ToArray();
            PlayerSettings.enableFrameTimingStats = true;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes, locationPathName = path, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
            Debug.Log($"[GMR21C] player {r.summary.result}, {r.summary.totalSize / 1048576f:0.0} MB, {r.summary.totalErrors} errors -> {path}");
            if (r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
