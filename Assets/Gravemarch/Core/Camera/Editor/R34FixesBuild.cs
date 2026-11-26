using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Gravemarch.Editor
{
    public static class R34FixesBuild
    {
        public static void Player()
        {
            const string output = "Builds/Player_r34_fixes/Gravemarch.exe";
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.FirstOrDefault() != "Assets/Gravemarch/Core/Scenes/Boot.unity")
                throw new InvalidOperationException("Expected the Gravemarch Boot scene first in Build Settings.");

            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                target = BuildTarget.StandaloneWindows64,
                locationPathName = output,
                extraScriptingDefines = new[] { "GM_DEBUG" }
            });
            Debug.Log($"[R34Fixes] {output}: {report.summary.result}, {report.summary.totalErrors} errors");
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
