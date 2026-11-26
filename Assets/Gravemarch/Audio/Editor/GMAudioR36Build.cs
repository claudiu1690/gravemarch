namespace Gravemarch.Core.Editor
{
    /// Round 36 Audio lane (Claude dispatcher): the audio check, then the lane test player. Never Build/.
    public static class GMAudioR36Build
    {
        public static void Player()
        {
            GMAudioAudit.Check();
            Gravemarch.CoreEditor.GMCoreBuild.BuildExe(false, "Builds/Player_r36_audio/Gravemarch.exe");
        }
    }
}
