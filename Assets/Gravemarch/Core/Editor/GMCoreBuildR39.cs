using UnityEditor;

namespace Gravemarch.CoreEditor
{
    /// Round 39 (Opus Core A, step 7 "Battles that open quietly and differ"): the merged proof player and the fast build. Run
    /// through Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMCoreBuildR39.<name>
    public static class GMCoreBuildR39
    {
        /// Round 38's preparation (round 36's, the Redwater Gate field, the B2 map art, the audio audit and menu sound check,
        /// the UI prefab check and the rules save checks).
        static void Prepare()
        {
            GMCoreBuildR36.Prepare();
            Gravemarch.WorldEditor.R37Gate.Build();
            GMCoreBuildR38.IncludeMapArt();
            Gravemarch.Core.Editor.GMAudioAudit.Check();
            Gravemarch.Core.Editor.GMAudioR37Quick.CheckMenu();
            GMUIPrefabCheck.Run();
            RulesR37Build.SaveChecks();
        }

        /// Round 39 proof player (GM_DEBUG as round 38's), never Build/.
        public static void PlayerR39() { Prepare(); GMCoreBuild.BuildExe(false, "Builds/Player_r39/Gravemarch.exe"); }

        /// Round 39 fast build (ONLY after the lead's go): the preparation and item renders, then Build/. BuildExe's KeepPrevious
        /// mirrors Build/ into Build_previous/ first and refuses while Gravemarch.exe runs from either folder.
        public static void PlayerR39Final()
        {
            Prepare();
            GMItemRenders.All();
            GMCoreBuild.BuildExe(false, "Build/Gravemarch.exe");
        }
    }
}
