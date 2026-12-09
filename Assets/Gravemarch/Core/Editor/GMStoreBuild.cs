using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;

namespace Gravemarch.CoreEditor
{
    public static class GMStoreBuild
    {
        public static void Player()
        {
            string defines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone);
            if (defines.Split(';').Select(symbol => symbol.Trim()).Contains("GM_SANDBOX", StringComparer.Ordinal))
                throw new BuildFailedException("Remove GM_SANDBOX from the Standalone player defines for the store build.");

            GMCoreBuild.BuildExe(false, "Builds/StoreShots/Gravemarch.exe", debugPanel: false);
        }
    }
}
