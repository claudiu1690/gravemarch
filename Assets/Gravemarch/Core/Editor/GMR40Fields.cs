using Gravemarch.WorldEditor;

namespace Gravemarch.CoreEditor
{
    public static class GMR40Fields
    {
        static void Prepare()
        {
            GMCoreBuildR36.Prepare();
            R37Gate.Build();
            GMCoreBuildR38.IncludeMapArt();
            Gravemarch.Core.Editor.GMAudioAudit.Check();
            Gravemarch.Core.Editor.GMAudioR37Quick.CheckMenu();
            GMUIPrefabCheck.Run();
            RulesR37Build.SaveChecks();
        }

        public static void Before()
        {
            Prepare();
            R40Grow.RestoreSmallFields();
            R40Edges.Build();
            GMCoreBuild.BuildExe(false,"Builds/Player_r40_purge_fields_before/Gravemarch.exe");
        }

        public static void After()
        {
            Prepare();
            R40Grow.Build();
            R40Edges.Build();
            GMCoreBuild.BuildExe(false,"Builds/Player_r40_purge_fields/Gravemarch.exe");
        }
    }
}
