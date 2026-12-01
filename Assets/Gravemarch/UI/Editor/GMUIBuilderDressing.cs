#if UNITY_EDITOR
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

// Keep the runtime art references available to every player build, including code-only builds.
public sealed class GMUIBuilderDressing : IPreprocessBuildWithReport
{
    public int callbackOrder => -100;

    public void OnPreprocessBuild(BuildReport report) => GMMenuDressingArt.BuildPlayerArt();
}
#endif
