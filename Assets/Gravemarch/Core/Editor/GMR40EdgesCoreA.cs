using UnityEditor;

namespace Gravemarch.CoreEditor
{
    /// Round 40 (Core A): edge proof players built with the round 39 preparation. Before = no R40Edges pass (run with
    /// BattleSky.cs at the round39 tip); After = the preparation, then R40Edges.Build, then the player.
    public static class GMR40EdgesCoreA
    {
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
        public static void Before() { Prepare(); GMCoreBuild.BuildExe(false, "Builds/Player_r40_edges_before/Gravemarch.exe"); }
        public static void After() { Prepare(); Gravemarch.WorldEditor.R40Edges.Build(); GMCoreBuild.BuildExe(false, "Builds/Player_r40_edges/Gravemarch.exe"); }
    }
}
