namespace Gravemarch.CoreEditor
{
    /// Round 36 (Opus Core A): integration players and the final build. Run through Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMCoreBuildR36.<name>
    public static class GMCoreBuildR36
    {
        /// The body-lighting player (-lightshots, AutoPilotR36.cs; BodyLight.cs); scripts and scenes as they are now.
        public static void PlayerR36Light() { GMCoreBuild.BuildExe(false, "Builds/Player_r36_light/Gravemarch.exe"); }

        /// The Regent ending preview player (Builds/Player_r36_ending, the Ending lane's entry) after the Regent's materials are
        /// rebuilt (visor emission): R36Regent.Build() then RegentEndingBuild.Player(). No GMCoreBuild.Generate here.
        public static void EndingPreview() { R36Regent.Build(); Gravemarch.Editor.RegentEndingBuild.Player(); }

        /// The shared preparation, in the order the lanes require (lead, round 36):
        /// Core's library (GMR21C, gear looks, GMCoreBuild.Generate) -> R36Regent.Build (Generate rebuilds the old Colossus under
        /// the Regent's key, so the blackened king must be re-applied after every Generate) -> RegentEndingSetup (kit + ten cues)
        /// -> the GMAudio audit -> the UI type check. The battle scenes are packaged as the lanes saved them (no World builders).
        internal static void Prepare()
        {
            GMR21C.Prepare();
            GMGearLooksBuild.Generate();
            GMCoreBuild.Generate();
            R36Regent.Build();
            Gravemarch.Editor.RegentEndingSetup.Install();
            Gravemarch.Core.Editor.GMAudioAudit.Check();
            GMR20.TypeCheck();
        }

        /// The round 36 integration proof player (GM_DEBUG), never Build/.
        public static void PlayerR36Test() { Prepare(); GMCoreBuild.BuildExe(false, "Builds/Player_r36_test/Gravemarch.exe"); }

        /// Scripts-only rebuild of the proof player.
        public static void PlayerR36Quick() { GMCoreBuild.BuildExe(false, "Builds/Player_r36_test/Gravemarch.exe"); }

        /// Round 36 final (ONLY after the lead's go): the preparation, item renders and the UI prefab check, then the player into
        /// Build/. BuildExe's KeepPrevious mirrors Build/ into Build_previous/ (robocopy /MIR) just before writing, and refuses
        /// (writing nothing) while Gravemarch.exe runs from either folder.
        public static void PlayerR36Final()
        {
            Prepare();
            GMItemRenders.All();
            GMUIPrefabCheck.Run();
            GMCoreBuild.BuildExe(false, "Build/Gravemarch.exe");
        }
    }
}
