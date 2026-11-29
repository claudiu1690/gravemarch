using UnityEditor;

namespace Gravemarch.CoreEditor
{
    /// Round 40 (Opus Core A, the owner's round 39 review and the Purge): the merged proof player and the fast build. Run
    /// through Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMCoreBuildR40.<name>
    public static class GMCoreBuildR40
    {
        /// Round 39's preparation, then the round 40 field growth (Cold Harrow and Gallows Heath to 100 m), the edge dressing of
        /// every battle field (after the Gate rebuild and the growth), and the top HUD's goal plate on GMUIRoot.
        internal static void Prepare()
        {
            GMCoreBuildR36.Prepare();
            Gravemarch.WorldEditor.R37Gate.Build();
            GMCoreBuildR38.IncludeMapArt();
            Gravemarch.Core.Editor.GMAudioAudit.Check();
            Gravemarch.Core.Editor.GMAudioR37Quick.CheckMenu();
            GMUIPrefabCheck.Run();
            RulesR37Build.SaveChecks();
            Gravemarch.WorldEditor.R40Grow.Build();
            Gravemarch.WorldEditor.R40Edges.Build();
            GMR40Hud.Prepare();
        }

        /// Round 40 proof player (GM_DEBUG as round 39's), never Build/.
        public static void PlayerR40() { Prepare(); GMCoreBuild.BuildExe(false, "Builds/Player_r40/Gravemarch.exe"); }

        /// Round 40 fast build (ONLY after the lead's go): the preparation and item renders, then Build/. BuildExe's KeepPrevious
        /// mirrors Build/ into Build_previous/ first and refuses while Gravemarch.exe runs from either folder.
        public static void PlayerR40Final()
        {
            Prepare();
            GMItemRenders.All();
            GMCoreBuild.BuildExe(false, "Build/Gravemarch.exe");
        }
    }
}
