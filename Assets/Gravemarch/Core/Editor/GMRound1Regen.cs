using System;
using System.IO;
using System.Linq;
using Gravemarch.FXEditor;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravemarch.CoreEditor
{
    public static class GMRound1Regen
    {
        public static void Run()
        {
            Step("GMPackUrpConvert.Run", GMPackUrpConvert.Run);
            Step("EnemyBuilder.Build", () =>
            {
                EnemyBuilder.Build();
                CheckReport("docs/import/enemy_roster.txt", line => line.Contains(": MISSING ") ||
                    line.Contains("humanoid: NO:") || line.Contains("merge: no skinned mesh"));
            });
            Step("R35Looks.Build", R35Looks.Build);

            // Core registers the Sigil prefabs in the library during Generate.
            Step("GMFxRegentBuild.BuildOnly", GMFxRegentBuild.BuildOnly);
            Step("GMGearLooksBuild.Generate", () =>
            {
                GMGearLooksBuild.Generate();
                CheckReport("docs/shots/round19/gear_survey/gear_looks_build.txt", MissingInput);
            });
            Step("GMCoreBuild.Generate", () =>
            {
                GMCoreBuild.Generate();
                CheckReport("docs/core_generate.txt", MissingInput);
            });
            Step("RegentEndingSetup.Install", Gravemarch.Editor.RegentEndingSetup.Install);

            // Prepare regenerates Step 8 FX and rebinds the tables Core reset.
            Step("GMStep8Look.Prepare", GMStep8Look.Prepare);
            Step("GMFxCinderPools.Apply", () =>
            {
                GMFxCinderPools.Apply();
                if (SceneManager.GetActiveScene().isDirty)
                    throw new BuildFailedException("Cinderwick scene changes were not saved.");
            });

            // Use the same in-place refresh as PlayerFinal's pre-build hook.
            Step("GMUIBuilderDressing.OnPreprocessBuild", () => new GMUIBuilderDressing().OnPreprocessBuild(null));
            Step("AssetDatabase.SaveAssets", AssetDatabase.SaveAssets);
            Step("AssetDatabase.Refresh", () => AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport));
            Debug.Log("[Round1Regen] Complete");
        }

        static bool MissingInput(string line) => line.StartsWith("MISSING ", StringComparison.Ordinal);

        // Some generators skip missing inputs and only report them in their output files.
        static void CheckReport(string path, Func<string, bool> failed)
        {
            var failure = File.ReadLines(path).FirstOrDefault(failed);
            if (failure != null)
                throw new BuildFailedException($"[Round1Regen] {path}: {failure}");
        }

        static void Step(string name, Action run)
        {
            Debug.Log("[Round1Regen] " + name);
            string error = null;
            void RecordError(string message, string stackTrace, LogType type)
            {
                if (type is LogType.Error or LogType.Assert or LogType.Exception)
                    error ??= message;
            }

            Application.logMessageReceived += RecordError;
            try
            {
                run();
                if (error != null)
                    throw new BuildFailedException($"[Round1Regen] {name} failed: {error}");
            }
            finally
            {
                Application.logMessageReceived -= RecordError;
            }
        }
    }
}
