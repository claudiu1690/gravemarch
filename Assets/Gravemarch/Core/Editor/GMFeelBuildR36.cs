namespace Gravemarch.CoreEditor
{
    /// Round 36, Codex Feel lane (notes 3 and 6: the roll's end, the Arena's next-wave banner): the lane's proof player,
    /// scripts-only, never Build/. Run: Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMFeelBuildR36.Player
    public static class GMFeelBuildR36
    {
        public static void Player() { GMCoreBuild.BuildExe(false, "Builds/Player_r36_feel/Gravemarch.exe"); }
    }
}
