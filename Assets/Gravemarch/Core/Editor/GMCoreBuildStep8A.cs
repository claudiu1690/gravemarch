namespace Gravemarch.CoreEditor
{
    /// Step 8A: round 40's preparation includes the HUD goal plate. Then bind the Look lane's effects, sounds and icons.
    /// The UI root opens RUNES at runtime in both the campaign and sandbox.
    public static class GMCoreBuildStep8A
    {
        // Code-only proof build for Tools/DebugPanelProof.ps1, before promoting to Build/.
        public static void PlayerDebugPanelProof() => GMCoreBuild.BuildExe(false, "Builds/Player_debug_fix/Gravemarch.exe");

        // March step (2026-12-08): test player for the march proof and the owner's play, never Build/.
        public static void PlayerMarchTest()
        {
            GMCoreBuildR40.Prepare();
            GMStep8Look.Prepare();
            // Own product name = own save folder, so the owner's real save is never touched by the test build.
            string original = UnityEditor.PlayerSettings.productName;
            try
            {
                UnityEditor.PlayerSettings.productName = original + " March Test";
                GMCoreBuild.BuildExe(false, "Builds/MarchPlay/Gravemarch.exe");
            }
            finally { UnityEditor.PlayerSettings.productName = original; }
        }

        public static void PlayerFinal()
        {
            GMCoreBuildR40.Prepare();
            GMStep8Look.Prepare();
            GMCoreBuild.BuildExe(false, "Build/Gravemarch.exe");
        }

        // Build_previous/ holds round 40 for comparison.
        public static void PlayerFinalNoMirror()
        {
            GMCoreBuild.EnsurePlayersStopped();
            GMCoreBuildR40.Prepare();
            GMStep8Look.Prepare();
            GMCoreBuild.BuildExe(false, "Build/Gravemarch.exe", keepPrevious: false);
        }
    }
}
