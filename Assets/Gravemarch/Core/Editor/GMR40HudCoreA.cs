using UnityEditor;

namespace Gravemarch.CoreEditor
{
    /// Round 40 (Core A): the HUD proof player with the round 39 preparation first, then GMR40Hud.Prepare.
    public static class GMR40HudCoreA
    {
        public static void Player()
        {
            GMCoreBuildR36.Prepare();
            GMCoreBuildR38.IncludeMapArt();
            Gravemarch.Core.Editor.GMAudioAudit.Check();
            Gravemarch.Core.Editor.GMAudioR37Quick.CheckMenu();
            GMUIPrefabCheck.Run();
            RulesR37Build.SaveChecks();
            GMR40Hud.Prepare();
            GMCoreBuild.BuildExe(false, "Builds/Player_r40_hud/Gravemarch.exe");
        }
    }
}
