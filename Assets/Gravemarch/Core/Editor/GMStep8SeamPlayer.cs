// Owner: Core A. This proof build entry also compiles on the pre-seam commit.
namespace Gravemarch.CoreEditor
{
    public static partial class GMStep8Seam
    {
        public static void Player() => GMCoreBuild.BuildExe(false, "Builds/Player_step8_seam/Gravemarch.exe");
        /// Step 8A: the owner-review player (the standard Build/ flags), never Build/.
        public static void Player8A() => GMCoreBuild.BuildExe(false, "Builds/Player_8A/Gravemarch.exe");
    }
}
