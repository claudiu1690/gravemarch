#if UNITY_EDITOR
using System.Reflection;
using UnityEngine;

/// Gravemarch UI (round 23): the UI lane's own test player (standing rule: proof in Builds/Player_r23_<lane>).
/// Rebuilds the UI prefab, then Core's player build into Builds/Player_r23_ui (never Build/).
///   Tools/RunUnity.ps1 -Method GMUIBuild.PlayerR23UI
public static class GMUIBuild
{
    public static void PlayerR23UI() { Player("Builds/Player_r23_ui"); }
    public static void PlayerR24UI() { Player("Builds/Player_r24_ui"); }
    public static void PlayerR26UI() { Player("Builds/Player_r26_ui"); }
    public static void PlayerR27UI() { Player("Builds/Player_r27_ui"); }
    public static void PlayerR30UI() { Player("Builds/Player_r30_ui"); }
    public static void PlayerR31UI() { Player("Builds/Player_r31_ui"); }
    public static void PlayerR31UIb() { Player("Builds/Player_r31_ui_b"); }
    public static void PlayerR32UI() { Player("Builds/Player_r32_ui"); }

    static void Player(string folder)
    {
        GMUIBuilder.Build();
        var t = System.Type.GetType("Gravemarch.CoreEditor.GMCoreBuild, Assembly-CSharp-Editor");
        var m = t?.GetMethod("BuildExe", BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(bool), typeof(string) }, null);
        if (m == null) { Debug.LogError("[GMUI] GMCoreBuild.BuildExe(bool, string) not found"); return; }
        m.Invoke(null, new object[] { false, folder + "/Gravemarch.exe" });
        Debug.Log("[GMUI] test player built into " + folder);
    }
}
#endif
