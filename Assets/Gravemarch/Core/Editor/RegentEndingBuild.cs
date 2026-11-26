using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Gravemarch.Editor
{
    public static class RegentEndingBuild
    {
        public static void Player()
        {
            const string output = "Builds/Player_r36_ending/Gravemarch.exe";
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.FirstOrDefault() != "Assets/Gravemarch/Core/Scenes/Boot.unity" ||
                !scenes.Any(p => Path.GetFileName(p) == "Conquest_Harrowmark_Wide.unity") ||
                !scenes.Any(p => Path.GetFileName(p) == "Battle_PaleKeep.unity"))
                throw new InvalidOperationException("Expected Boot first, the Pale Keep and the wide conquest map.");
            RegentEndingSetup.Install();
            Gravemarch.Core.Editor.GMAudioAudit.Check();
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes, target = BuildTarget.StandaloneWindows64,
                locationPathName = output, extraScriptingDefines = new[] { "GM_DEBUG" } });
            Debug.Log($"[RegentEnding] {output} {report.summary.result}, {report.summary.totalErrors} errors");
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
