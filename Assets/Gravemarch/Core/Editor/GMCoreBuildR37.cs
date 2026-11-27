namespace Gravemarch.CoreEditor
{
    /// Round 37 (Opus Core A): integration players and builds. Run through Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMCoreBuildR37.<name>
    public static class GMCoreBuildR37
    {
        /// The quick lane's checks (sound notes 1-3): the GMAudio audit (94 cues, 190 WAVs, 5 groups) and the one-click /
        /// one-hover menu check ("R37 menu audio OK | 184 controls"), then the UI type check. No generators: the quick lane
        /// changed scripts and the tracked sound bank only, so round 36's generated content stands.
        static void Checks()
        {
            Gravemarch.Core.Editor.GMAudioAudit.Check();
            Gravemarch.Core.Editor.GMAudioR37Quick.CheckMenu();
            GMR20.TypeCheck();
        }

        /// Round 37 integration proof player (GM_DEBUG), never Build/.
        public static void PlayerR37Test() { Checks(); GMCoreBuild.BuildExe(false, "Builds/Player_r37_corea/Gravemarch.exe"); }

        /// Round 37 step 6 integration player (carry merged): round 36's full preparation (Core library, gear looks, Generate,
        /// the Regent re-applied, ending kit, audio audit, type check), the menu sound check and the UI prefab check, then the
        /// test player. Never Build/.
        public static void PlayerR37Step6Test()
        {
            GMCoreBuildR36.Prepare();
            Gravemarch.Core.Editor.GMAudioR37Quick.CheckMenu();
            GMUIPrefabCheck.Run();
            GMCoreBuild.BuildExe(false, "Builds/Player_r37_corea/Gravemarch.exe");
        }

        /// Round 37 fast build of the quick fixes (ONLY after the lead's go): the checks and the UI prefab check, then the player
        /// into Build/. BuildExe's KeepPrevious mirrors Build/ into Build_previous/ (robocopy /MIR) just before writing, and
        /// refuses (writing nothing) while Gravemarch.exe runs from either folder.
        public static void PlayerR37Quick()
        {
            Checks();
            GMUIPrefabCheck.Run();
            GMCoreBuild.BuildExe(false, "Build/Gravemarch.exe");
        }
    }
}
