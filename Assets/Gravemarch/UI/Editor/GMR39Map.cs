using System;
using Gravemarch.CoreEditor;
using UnityEditor;
using UnityEngine;

public static class GMR39Map
{
    public static void Player()
    {
        // The lane already has Core A's prepared scenes and the shipped B2 art catalog.
        var art = AssetDatabase.LoadAssetAtPath<GMMapArt>("Assets/Gravemarch/UI/Resources/GMMapArt.asset");
        if (!art || !art.Sprite(GMMapArt.Swords))
            throw new InvalidOperationException("The prepared B2 map catalog must contain the swords mark.");
        Debug.Log("[R39 Map] B2 swords mark present");
        GMCoreBuild.BuildExe(false, "Builds/Player_r39_map/Gravemarch.exe");
    }
}
