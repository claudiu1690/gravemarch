using System;
using System.Linq;
using Gravemarch.Core;
using Gravemarch.CoreEditor;
using UnityEditor;
using UnityEngine;

public static class GMR40Signals
{
    public static void Before() => Build("Player_r40_purge_signals_before");
    public static void Player() => Build("Player_r40_purge_signals");

    static void Build(string folder)
    {
        GMCoreBuildR36.Prepare();
        GMCoreBuildR38.IncludeMapArt();
        Gravemarch.Core.Editor.GMAudioAudit.Check();
        Gravemarch.Core.Editor.GMAudioR37Quick.CheckMenu();
        GMUIPrefabCheck.Run();
        RulesR37Build.SaveChecks();
        GMR40Hud.Prepare();

        var art = AssetDatabase.LoadAssetAtPath<GMMapArt>("Assets/Gravemarch/UI/Resources/GMMapArt.asset");
        var bank = Resources.Load<GMSoundBank>("GMSoundBank");
        var bones = bank.cues.Single(c => c.id == "soldier.startle");
        string[] takes = Enumerable.Range(1, 4).Select(i => $"bone_break_neck_snap_crack_{i:00}").ToArray();
        if (!art || !art.Sprite(GMMapArt.Swords) ||
            !bones.variants.Select(c => c ? c.name : "").SequenceEqual(takes) ||
            bones.layers.Single().clip.name != "wood_block_sticks_hit_clap_rattle_05" ||
            bank.cues.Single(c => c.id == "war.horn").variants.Length != 9)
            throw new InvalidOperationException("Missing B2 art or Gamemaster horn/bone/rattle recordings");
        Debug.Log("[R40 Signals] assets PASS " + folder);
        GMCoreBuild.BuildExe(false, "Builds/" + folder + "/Gravemarch.exe");
    }
}
