using System;

/// Owner map review 2026-12-06: rebuilds the arenas the review touched, then renders camera shots.
/// Run through Tools\RunUnity.ps1 -Method ReviewDec6.<name>
public static class ReviewDec6
{
    public static void BuildAll()
    {
        ArenaRing.Build(); ArenaThornwald.Build(); ArenaIronmaw.Build(); R35FieldSeat.Build();
        ArenaBlackfen.Build(); ArenaVesper.Build(); ArenaCinderwick.Build();
    }

    static void Pass(string scenes)
    {
        Environment.SetEnvironmentVariable("GM_ARENA_PASS", "dec6");
        Environment.SetEnvironmentVariable("GM_ARENA_SCENES", scenes);
    }

    public static void BuildAndShots()
    {
        BuildAll();
        Pass("Battle_Ironmaw,Battle_Thornwald,Battle_ChainedRing,Battle_CinderSeat"); ArenaDemon.Shots();
        Pass(null); ArenaBlackfen.Shots(); ArenaVesper.Shots(); ArenaCinderwick.Shots();
    }

    public static void Wave2()
    {
        ArenaRing.Build();
        Gravemarch.WorldEditor.ArenaVariantsBuild.RunAll();
        Pass(null);
        Gravemarch.WorldEditor.ArenaVariantsBuild.ShotsAll();
    }

    public static void Wave3()
    {
        ArenaBlackfen.Build(); ArenaRing.Build();
        Gravemarch.WorldEditor.ArenaVariantsBuild.RunAll();
        Pass(null);
        Gravemarch.WorldEditor.ArenaVariantsBuild.ShotsAll();
    }

    public static void UndeadShots() { Pass(null); ArenaBlackfen.Shots(); ArenaVesper.Shots(); ArenaCinderwick.Shots(); }

    /// Owner review 2 (6 Dec evening): Vesper grass lift, Cinderwick outer ground.
    public static void Wave4() { ArenaVesper.Build(); ArenaCinderwick.Build(); }
    public static void Wave4Shots() { Environment.SetEnvironmentVariable("GM_ARENA_PASS", "dec6b"); Environment.SetEnvironmentVariable("GM_ARENA_SCENES", null); ArenaCinderwick.Shots(); ArenaVesper.Shots(); }
}
