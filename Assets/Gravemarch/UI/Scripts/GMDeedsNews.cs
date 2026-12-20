using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using UnityEngine;

/// Deeds + Setups A7 (18 Dec): what was done since the last battle began, for the screens that announce it: the battle
/// plate (GMDeedPlate), the reward screen's DEEDS DONE page and the march-end block (GMDeedsReport). Read from the Deeds
/// as they are recorded (DeedsStore.Earned) and from the march tracker; nothing here is saved.
internal sealed class GMDeedsNews
{
    internal string hero;
    internal readonly List<DeedDef> deeds = new();
    /// Setups opened by these Deeds, in picker order; the Deed that opened each.
    internal readonly List<(SetupDef setup, DeedDef by)> opened = new();
    /// Domain setups whose banner these Deeds filled (their own look is now worn), with a look built for them.
    internal readonly List<SetupDef> looks = new();

    internal bool Any => deeds.Count > 0;

    /// The setup this Deed opened, or null.
    internal SetupDef Opens(DeedDef deed)
    {
        foreach (var (setup, by) in opened)
            if (by == deed) return setup;
        return null;
    }

    // ------------------------------------------------------------------ the battle in progress

    static readonly List<string> battle = new();
    static bool hooked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        if (hooked) return;
        hooked = true;
        DeedsStore.Earned += OnEarned;
        Forks.BattleStarted += battle.Clear;
    }

    static void OnEarned(DeedDef deed)
    {
        if (deed == null || battle.Contains(deed.Id)) return;
        battle.Add(deed.Id);
        GMDeedPlate.Enqueue(deed);
    }

    /// "knight" or "sorcerer" from any spelling of the hero id.
    internal static string HeroKey(string hero) =>
        string.Equals(hero, DeedsCatalogue.Sorcerer, StringComparison.OrdinalIgnoreCase) ? DeedsCatalogue.Sorcerer : DeedsCatalogue.Knight;

    /// The hero of the campaign being played.
    internal static string HeroNow => HeroKey(GM.I && GM.I.campaign != null ? GM.I.campaign.HeroId : HeroKit.Current?.id);

    /// Deeds done since the battle that just ended began (its Paths, then the Lord, Domain and Feats its win brought).
    internal static GMDeedsNews ThisBattle() => From(HeroNow, battle);

    /// Deeds done in the hero's march that just ended (or is running).
    internal static GMDeedsNews ThisMarch(string hero) => From(HeroKey(hero), DeedsStore.MarchDeeds(HeroKey(hero)));

    static GMDeedsNews From(string hero, IEnumerable<string> ids)
    {
        var news = new GMDeedsNews { hero = hero };
        foreach (string id in ids)
            if (DeedsCatalogue.Find(id) is DeedDef deed && !news.deeds.Contains(deed)) news.deeds.Add(deed);
        news.Derive();
        return news;
    }

    /// Which setups these Deeds opened, and which banners they filled.
    void Derive()
    {
        opened.Clear();
        looks.Clear();
        foreach (var setup in Setups.For(hero))
        {
            if (setup.Plain || !Setups.Unlocked(hero, setup)) continue;
            DeedDef by = null;
            if (setup.Rule) by = Setups.OpenedBy(setup) is DeedDef feat && deeds.Contains(feat) ? feat : null;
            else if (GMDeedsScreen.OpenerOf(hero, setup) is string opener) by = deeds.FirstOrDefault(d => d.Id == opener);
            if (by != null) opened.Add((setup, by));
            if (setup.HasDomain && Setups.BannerFull(hero, setup) && SetupLooks.Name(setup.Id) != null &&
                deeds.Any(d => d.Kind == DeedKind.Path && d.Hero == hero && !d.NoDomain && d.Domain == setup.Domain))
                looks.Add(setup);
        }
    }

    /// The first setup this hero has not opened (picker order: the Domain setups, then the rule setups), leaving out
    /// the ones just opened. Null when every setup is open.
    internal SetupDef NextSetup() => Setups.For(hero).FirstOrDefault(s => !s.Plain && !Setups.Unlocked(hero, s) &&
        !opened.Any(o => o.setup == s));

    /// What a setup puts in hand, in a few words ("Bonebreaker in hand", "No flask").
    internal static string Holds(string hero, SetupDef setup)
    {
        if (setup == null) return "";
        if (setup.HasDomain) return DeedsCatalogue.SkillTitle(setup.StarterId) + " in hand";
        if (setup.Plain) return DeedsCatalogue.WeaponName(hero) + " only";
        return "";
    }

    /// How to open a setup, short enough for one result row ("Finish any Hex Path.", the Feat's own sentence).
    internal static string ShortLock(SetupDef setup)
    {
        if (setup == null || setup.Plain) return "";
        if (setup.HasDomain) return $"Finish any {setup.Domain} Path.";
        return Setups.OpenedBy(setup)?.Sentence ?? "";
    }

    /// The Domain colour a Deed's seal takes (Paths and Lords their Domain; Domain-free rows, look rows and Feats gold).
    internal static GMDeedsScreen.Ward WardOf(DeedDef deed)
    {
        if (deed == null) return GMDeedsScreen.Ward.None;
        return deed.Kind switch
        {
            DeedKind.Path => deed.NoDomain ? GMDeedsScreen.Ward.None : GMDeedsScreen.WardOf(deed.Domain),
            DeedKind.Lord or DeedKind.Domain => GMDeedsScreen.WardOf(deed.Domain),
            _ => GMDeedsScreen.Ward.None,
        };
    }

    /// A Deed's short name for the battle plate: the Path, the Lord, the Domain bonus, the Lord count; null for a Feat
    /// (the plate then shows its sentence).
    internal static string ShortName(DeedDef deed) => deed?.Kind switch
    {
        DeedKind.Path => deed.PathName,
        DeedKind.Lord => deed.Lord,
        DeedKind.Domain => BuildData.Dominion(deed.Domain, deed.Rank)?.name,
        DeedKind.LordWins => deed.Wins == 1 ? "First Lord" : $"{deed.Wins} Lords",
        _ => null,
    };

    // ------------------------------------------------------------------ the mock (audits, -deedsmock)

    /// The pieces_b sample for the audits: a Knight battle that finished a Bone Path (opening Gravebreaker), earned a Bone
    /// bonus and felled a Lord. withSetup false: the same battle with no new setup. march: the march-end sample.
    internal static GMDeedsNews Mock(bool withSetup, bool march)
    {
        string hero = DeedsCatalogue.Knight;
        var news = new GMDeedsNews { hero = hero };
        var bone = DeedsCatalogue.Banner(hero, Domain.Bone).ToList();
        var frost = DeedsCatalogue.Banner(hero, Domain.Frost).ToList();
        var lords = DeedsCatalogue.OfKind(DeedKind.Lord).ToList();
        void Add(DeedDef deed)
        {
            if (deed != null && !news.deeds.Contains(deed)) news.deeds.Add(deed);
        }
        Add(bone.FirstOrDefault());
        if (march) Add(bone.Skip(1).FirstOrDefault());
        if (march) Add(frost.LastOrDefault());
        Add(DeedsCatalogue.Find(DeedsCatalogue.DomainId(Domain.Bone, 3)));
        Add(lords.FirstOrDefault(l => l.Domain == Domain.Bone) ?? lords.FirstOrDefault());
        if (march) Add(lords.FirstOrDefault(l => l.Domain == Domain.Frost));
        if (withSetup && Setups.Find(Setups.Gravebreaker) is SetupDef gravebreaker && bone.Count > 0)
            news.opened.Add((gravebreaker, bone[0]));
        return news;
    }
}
