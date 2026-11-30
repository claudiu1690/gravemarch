namespace Gravemarch.CoreEditor
{
    /// Step 8A: round 40's preparation includes the HUD goal plate. Then bind the Look lane's effects, sounds and icons.
    /// The UI root opens RUNES at runtime in both the campaign and sandbox.
    public static class GMCoreBuildStep8A
    {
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
