namespace Gravemarch.CoreEditor
{
    /// Step 8A (Opus Core A): the Build/ build after the lead's go. Round 40's preparation, then the step 8 Inventory UI,
    /// the HUD goal plate again (the Inventory rebuild regenerates GMUIRoot), the Look lane's effects, sounds and icons,
    /// the item renders, then Build/. BuildExe's KeepPrevious mirrors Build/ into Build_previous/ first and refuses while
    /// Gravemarch.exe runs from either folder.
    public static class GMCoreBuildStep8A
    {
        public static void PlayerFinal()
        {
            GMCoreBuildR40.Prepare();
            GMStep8Inventory.Rebuild();
            GMR40Hud.Prepare();
            GMStep8Look.Prepare();
            GMItemRenders.All();
            GMCoreBuild.BuildExe(false, "Build/Gravemarch.exe");
        }

        // Build_previous/ holds round 40 for comparison.
        public static void PlayerFinalNoMirror()
        {
            GMCoreBuild.EnsurePlayersStopped();
            GMCoreBuildR40.Prepare();
            GMStep8Inventory.Rebuild();
            GMR40Hud.Prepare();
            GMStep8Look.Prepare();
            GMItemRenders.All();
            GMCoreBuild.BuildExe(false, "Build/Gravemarch.exe", keepPrevious: false);
        }
    }
}
