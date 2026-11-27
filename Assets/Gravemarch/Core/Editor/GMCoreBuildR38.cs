namespace Gravemarch.CoreEditor
{
    /// Round 38 (Opus Core A): the review-fix proof player and the fast build. Run through
    /// Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMCoreBuildR38.<name>
    public static class GMCoreBuildR38
    {
        /// Round 36's full preparation (Core library, gear looks, Generate with the rules icon binder, the Regent, ending kit,
        /// audio audit, type check), the Redwater Gate field, the menu sound check, the UI prefab check and the rules save checks.
        static void Prepare()
        {
            GMCoreBuildR36.Prepare();
            Gravemarch.WorldEditor.R37Gate.Build();
            Gravemarch.Core.Editor.GMAudioAudit.Check();
            Gravemarch.Core.Editor.GMAudioR37Quick.CheckMenu();
            GMUIPrefabCheck.Run();
            RulesR37Build.SaveChecks();
        }

        /// Round 38 proof player (GM_DEBUG), never Build/.
        public static void PlayerR38() { Prepare(); GMCoreBuild.BuildExe(false, "Builds/Player_r38/Gravemarch.exe"); }

        /// Round 38 fast build (ONLY after the lead's go): the preparation and item renders, then Build/. BuildExe's KeepPrevious
        /// mirrors Build/ into Build_previous/ first and refuses while Gravemarch.exe runs from either folder.
        public static void PlayerR38Final()
        {
            Prepare();
            GMItemRenders.All();
            GMCoreBuild.BuildExe(false, "Build/Gravemarch.exe");
        }
    }
}
