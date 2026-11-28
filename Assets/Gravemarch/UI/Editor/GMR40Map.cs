using System;
using Gravemarch.CoreEditor;
using UnityEditor;
using UnityEngine;

public static class GMR40Map
{
    public static void Before() => Build("Player_r40_map_before");
    public static void Player() => Build("Player_r40_map");

    static void Build(string folder)
    {
        // Core A: the round 39 build preparation first (generated scenes, Gate, map art, audio and UI checks).
        GMCoreBuildR36.Prepare(); GMCoreBuildR38.IncludeMapArt();
        Gravemarch.Core.Editor.GMAudioAudit.Check(); Gravemarch.Core.Editor.GMAudioR37Quick.CheckMenu(); GMUIPrefabCheck.Run(); RulesR37Build.SaveChecks();
        var art = AssetDatabase.LoadAssetAtPath<GMMapArt>("Assets/Gravemarch/UI/Resources/GMMapArt.asset");
        if (!art || !art.Sprite(GMMapArt.Swords))
            throw new InvalidOperationException("The prepared B2 map catalog must contain the swords mark.");
        Debug.Log("[R40 Map] B2 art verified for " + folder);
        GMCoreBuild.BuildExe(false, "Builds/" + folder + "/Gravemarch.exe");
    }
}
