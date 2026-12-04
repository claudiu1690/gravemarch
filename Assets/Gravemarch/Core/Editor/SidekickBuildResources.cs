using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Gravemarch.CoreEditor
{
    // Keep references to individual equipped parts valid by moving the folder with its GUID.
    // The authoring window still has its ordinary Resources paths outside player builds.
    public sealed class SidekickBuildResources : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        const string Root = "Assets/Synty/SidekickCharacters/";
        internal const string Source = Root + "Resources";
        internal const string Staged = Root + "ToolResources";
        const string FolderGuid = "cd7a8b36de71d1a4c9d7494e31bc2f84";

        public int callbackOrder => -10000;

        static void Move(string from, string to)
        {
            if (AssetDatabase.AssetPathToGUID(from) != FolderGuid || Directory.Exists(to))
                throw new BuildFailedException("Cannot relocate the Sidekick authoring folder from " + from + " to " + to);
            string error = AssetDatabase.MoveAsset(from, to);
            if (!string.IsNullOrEmpty(error)) throw new BuildFailedException(error);
        }

        internal static void Stage()
        {
            if (AssetDatabase.GUIDToAssetPath(FolderGuid) != Staged) Move(Source, Staged);
        }

        internal static void Restore()
        {
            if (AssetDatabase.GUIDToAssetPath(FolderGuid) == Staged) Move(Staged, Source);
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            Stage();
            EditorApplication.delayCall += RestoreWhenIdle;
        }

        public void OnPostprocessBuild(BuildReport report) => Restore();

        // Postprocess is skipped on cancellation and some build failures. Also recover on editor restart.
        [InitializeOnLoadMethod]
        static void ScheduleRecovery() => EditorApplication.delayCall += RestoreWhenIdle;

        static void RestoreWhenIdle()
        {
            if (BuildPipeline.isBuildingPlayer) EditorApplication.delayCall += RestoreWhenIdle;
            else Restore();
        }
    }
}
