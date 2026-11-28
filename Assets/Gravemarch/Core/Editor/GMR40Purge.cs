namespace Gravemarch.CoreEditor
{
    public static class GMR40Purge
    {
        public static void Player()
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
            GMCoreBuild.BuildExe(false, "Builds/Player_r40_purge_core/Gravemarch.exe");
        }
    }
}
