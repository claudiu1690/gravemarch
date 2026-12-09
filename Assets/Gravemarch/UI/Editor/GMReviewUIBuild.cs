using UnityEditor;

/// Review fixes, UI lane (2026-12-05): a proof player for the UI fixes only, never Build/. Run through
/// Tools\RunUnity.ps1 -Method GMReviewUIBuild.Player. No scene preparation: the Combat lane's final build does that.
public static class GMReviewUIBuild
{
    public static void Player() =>
        Gravemarch.CoreEditor.GMCoreBuild.BuildExe(false, "Builds/Player_review_ui/Gravemarch.exe", keepPrevious: false);
}
