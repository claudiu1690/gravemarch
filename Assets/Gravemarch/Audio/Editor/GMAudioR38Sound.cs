namespace Gravemarch.Core.Editor
{
    public static class GMAudioR38Sound
    {
        public static void Player()
        {
            GMAudioR37Quick.CheckOwnerPlayer();
            GMAudioAudit.Check();
            GMAudioR37Quick.CheckMenu();
            GMAudioR37Quick.CheckOwnerPlayer();
            Gravemarch.CoreEditor.GMCoreBuild.BuildExe(false, "Builds/Player_r38_sound/Gravemarch.exe");
        }
    }
}
