namespace Gravemarch.CoreEditor
{
    public static class GMR40Battle1
    {
        public static void Player()
        {
            // Core A: the round 39 build preparation first (without the Gate rebuild; its scene is committed).
            GMCoreBuildR36.Prepare(); GMCoreBuildR38.IncludeMapArt();
            Gravemarch.Core.Editor.GMAudioAudit.Check(); Gravemarch.Core.Editor.GMAudioR37Quick.CheckMenu(); GMUIPrefabCheck.Run(); RulesR37Build.SaveChecks();
            GMCoreBuild.BuildExe(false, "Builds/Player_r40_battle1/Gravemarch.exe");
        }
    }
}
