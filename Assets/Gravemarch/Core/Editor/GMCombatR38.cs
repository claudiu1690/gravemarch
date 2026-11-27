using System.IO;
using System.Text.RegularExpressions;
using Gravemarch.WorldEditor;

namespace Gravemarch.CoreEditor
{
    public static class GMCombatR38
    {
        public static void PlayerBefore()
        {
            R37Gate.Build();
            GMCoreBuild.BuildExe(false, "Builds/Player_r38_combat_before/Gravemarch.exe");
        }

        public static void Player()
        {
            const string reportDir = "docs/shots/round38/combat/after2";
            Gravemarch.FXEditor.GMFxKit.RefreshImpactMaterials();
            R37Gate.BuildForReport(reportDir);
            string path = Path.Combine(reportDir, "gate_report.txt");
            var total = Regex.Match(File.ReadAllText(path), @"(?m)^TOTAL\s+(\d+)\s+(\d+)[ \t]*\r?$");
            if (!total.Success) throw new InvalidDataException("Missing Gate LOD0 totals.");
            const int baseline = 1852938;
            int triangles = int.Parse(total.Groups[2].Value);
            File.AppendAllText(path, $"R38 LOD0 triangles: {baseline} before, {triangles} after, delta {triangles-baseline} ({(triangles-baseline)*100f/baseline:F2}%).\n");
            File.AppendAllText(path, $"Phase 2 LOD0 triangles: 2043160, Phase 3 delta {triangles-2043160}.\n");
            GMUIPrefabCheck.Run();
            GMCoreBuild.BuildExe(false, "Builds/Player_r38_combat/Gravemarch.exe");
        }
    }
}
