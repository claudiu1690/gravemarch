// Round 37 (domains lane): the lane's one test player, as round 36's anim lane player (prepare, gear looks, generate,
// type check), into Builds/Player_r37_domains. Never Build/.
using Gravemarch.CoreEditor;
using UnityEngine;

public static class GMDomainBuild
{
    public static void Player()
    {
        try { Gravemarch.Core.Editor.GMAudioAudit.Check(); } catch (System.Exception ex) { Debug.LogWarning("[GMDomainBuild] audio audit (not this lane): " + ex.Message); }
        GMR21C.Prepare(); GMGearLooksBuild.Generate(); GMCoreBuild.Generate(); GMR20.TypeCheck();
        GMCoreBuild.BuildExe(false, "Builds/Player_r37_domains/Gravemarch.exe");
    }
}
