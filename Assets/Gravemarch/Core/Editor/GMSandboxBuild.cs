using System.Collections.Generic;
using System.IO;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    public static class GMSandboxBuild
    {
        [MenuItem("Gravemarch/Core/Check Knight Technique Clips")]
        public static void CheckClips()
        {
            var library = AssetDatabase.LoadAssetAtPath<Library>(GMCoreBuild.Root + "Resources/GMCoreLibrary.asset");
            if (!library) throw new BuildFailedException("Cannot check Knight technique clips: GMCoreLibrary is missing.");
            // Read the serialized entries, including changes made by Generate in this editor session.
            AnimationClip Resolve(string key) => library.clips.FindLast(entry => entry.key == key)?.clip;
            var missing = new List<string>();
            var weapons = new[] { WeaponType.Sword, WeaponType.Axe, WeaponType.Mace, WeaponType.Greatsword };
            foreach (var row in Techniques.Clips)
            {
                if (!Techniques.Owns(row.id)) continue;
                foreach (var weapon in weapons)
                {
                    string key = row.MissingClip(weapon, Resolve, out _);
                    if (key != null) missing.Add($"{row.id} ({weapon}): {key}");
                }
            }
            if (missing.Count > 0)
                throw new BuildFailedException("Missing Knight technique clips in GMCoreLibrary:\n" + string.Join("\n", missing));
        }

        [MenuItem("Gravemarch/Core/Build Knight Sandbox")]
        public static void Player()
        {
            CheckClips();
            const string path = "Builds/Sandbox/Gravemarch.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Gravemarch/Core/Scenes/Boot.unity", "Assets/Gravemarch/World/Scenes/Battle_ColdHarrow.unity" },
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
                extraScriptingDefines = new[] { "GM_DEBUG", "GM_SANDBOX" }
            };
            // extraScriptingDefines lasts for this build only, even on exceptions.
            // A separate product also isolates Unity-managed PlayerPrefs and Player.log.
            string originalProduct = PlayerSettings.productName;
            try
            {
                PlayerSettings.productName = originalProduct + " Knight Sandbox";
                var report = BuildPipeline.BuildPlayer(options);
                Debug.Log($"[Sandbox] {path}: {report.summary.result}, {report.summary.totalErrors} errors.");
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Knight sandbox build " + report.summary.result);
            }
            finally { PlayerSettings.productName = originalProduct; }
        }
    }
}
