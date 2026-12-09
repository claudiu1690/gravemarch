using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using UnityEngine;

internal readonly struct MapTip
{
    internal readonly string title, body;
    internal readonly Color ink;
    internal readonly Sprite icon;
    internal MapTip(string title, string body, Color? ink = null, Sprite icon = null)
    { this.title = title; this.body = body; this.ink = ink ?? GMMenuStyle.Parchment; this.icon = icon; }
}

internal static class GMMapWords
{
    internal static readonly Color Ember = GMMenuStyle.Bronze, Red = new Color32(255, 110, 93, 255),
        Dead = new Color32(140, 240, 176, 255), Bronze = GMMenuStyle.Bronze;
    internal static IEnumerable<ProvinceView> Provinces => GameState.Provinces ?? Enumerable.Empty<ProvinceView>();
    internal static int Points(Domain d) => GMDomainLedger.Points(d);
    internal static Sprite DomainIcon(Domain d)
    {
        var icons = GMUIStyle.DomainIcons;
        return GMMapUi.Option == MapUiOption.B && icons != null && (uint)d < icons.Length
            ? icons[(int)d] : GMUIStyle.DomainIcon(d);
    }
    internal static int Taken => GM.I?.campaign?.taken ?? Math.Max(0, GameState.MapProvincesHeld - 1);
    internal static int Gain(ProvinceView p, Domain d) => p == null ? 0 :
        (p.pointsA == d ? p.amountA : 0) + (p.pointsB == d ? p.amountB : 0);
    internal static IEnumerable<Domain> Pays(ProvinceView p) => BuildData.Domains.Where(d => Gain(p, d) > 0);
    internal static IEnumerable<ProvinceView> Sources(Domain d) => Provinces.Where(p => !p.held && Gain(p, d) > 0)
        .OrderByDescending(p => p.attackable).ThenBy(p => p.name, StringComparer.Ordinal);
    internal static IEnumerable<DominionDef> Bonuses(Domain d) => BuildData.Dominions.Where(b => b.domain == d);
    internal static Color MarchInk(Domain domain) => domain switch
    {
        Domain.Hex => new Color32(222, 174, 99, 255),
        Domain.Blood => new Color32(220, 159, 106, 255),
        _ => GMMenuStyle.DomainInk(domain)
    };
    internal static string BonusLine(DominionDef bonus) => (bonus.domain, bonus.rank) switch
    {
        (Domain.Frost, 3) => "Foes freeze sooner: after three Chills, not four.",
        (Domain.Frost, 6) => "Frozen foes shatter when they die and Chill the foes around them.",
        (Domain.Frost, 9) => "Every 8 seconds a freezing blast bursts from you.",
        (Domain.Hex, 3) => $"Cursed foes take {Mathf.RoundToInt(DomainRules.MarkedDamage * 100)}% more damage.",
        (Domain.Hex, 6) => "When a Cursed foe dies, its Curse jumps to another foe.",
        (Domain.Hex, 9) => "Cursed foes burst when they die and hurt the foes around them.",
        (Domain.Blood, 3) => "Bleeding foes heal you.",
        (Domain.Blood, 6) => "Killing a Bleeding foe makes all your skills ready sooner.",
        (Domain.Blood, 9) => "Bleeding foes burst when they die. The foes around them Bleed three times as hard.",
        (Domain.Bone, 3) => "Brittle lasts twice as long, and Brittle foes take 30% more damage instead of 20%.",
        (Domain.Bone, 6) => "A Brittle foe that dies throws a bone shard at the nearest foe.",
        (Domain.Bone, 9) => "Every 15th kill, grave spikes burst around you.",
        _ => bonus.line
    };
    internal static IEnumerable<DominionDef> Unlocks(Domain d, int gain) => Bonuses(d)
        .Where(b => !GMDomainLedger.On(d, b.rank) && Points(d) + gain >= b.rank);
    internal static string Change(Domain d, int gain) => $"{d} {Points(d)} -> {Points(d) + gain}";
    internal static DominionDef Next(Domain d, int after) => Bonuses(d).FirstOrDefault(b => !GMDomainLedger.On(d, b.rank) && b.rank > after);
    internal static string Now(Domain d) => Points(d) == 0 ?
        $"Win a {d} battle that lists points as spoils." :
        $"You have now: {Stats.Describe(d, Points(d))}.\nNew {d} skills and cards can be offered in battle.";
    internal static MapTip DomainTip(Domain d)
    {
        int pts = Points(d);
        return DomainText(d, $"{d} \u00b7 {pts} point{(pts == 1 ? "" : "s")}",
            $"Each point adds {Stats.Each(d)}.\n{Now(d)}\nBonuses unlock at 3, 6, and 9 points.");
    }
    internal static MapTip DomainText(Domain d, string title, string body) => new(title, body, GMMenuStyle.DomainInk(d), DomainIcon(d));
    internal static string BonusState(DominionDef b) => GMDomainLedger.On(b.domain, b.rank) ? "On" : $"{b.rank - Points(b.domain)} more points";
    internal static MapTip Threshold(Domain d, int rank)
    {
        var b = BuildData.Dominion(d, rank);
        string state = GMDomainLedger.On(d, rank) ? "On." : $"Not on yet. You have {Points(d)} {d}. {rank - Points(d)} more points.";
        string status = d switch { Domain.Frost => "Cold", Domain.Hex => "Cursed", Domain.Blood => "Bleeding", _ => "BrokenBones" };
        return new MapTip($"{b.name} · {d} {rank}", state + "\n" + BonusLine(b), GMMenuStyle.DomainInk(d),
            GMMapArt.Current.Sprite("ICON_DarkFantasy_Status_" + status + "_01_Clean"));
    }
    internal static MapTip Pip(Domain d, int n)
    {
        string source = n <= Points(d) ? "Earned in battle." : "Not earned yet.";
        return DomainText(d, $"Point {n} of {d}", $"{source} It adds {Stats.Describe(d, 1)}." +
            (d == Domain.Bone && n % Stats.ProjectileInterval == 0 ? " It also adds one projectile." : ""));
    }
    internal static MapTip Reward(ProvinceView p, Domain d)
    {
        int gain = Gain(p, d), after = Points(d) + gain;
        if (p.held) return DomainText(d, $"+{gain} {d}", $"Yours. Its points are counted.\n{Now(d)}");
        string delta = Stats.Describe(d, gain);
        if (d == Domain.Bone && (after / Stats.ProjectileInterval - Points(d) / Stats.ProjectileInterval) > gain / Stats.ProjectileInterval)
            delta += ", +1 projectile";
        return DomainText(d, $"Win here: +{gain} {d}", Change(d, gain) + "\nAdds " + delta.Replace(", +", " and +") + "." +
            (Points(d) == 0 ? $"\n{d} skills and cards can be offered from then on." : "") +
            string.Concat(Unlocks(d, gain).Select(b => "\nUnlocks " + b.name + ": " + b.line)));
    }
    internal static MapTip Unlock(DominionDef b)
    {
        var threshold = Threshold(b.domain, b.rank);
        return new(threshold.title, $"Win here and {b.name} turns on. {b.line}", threshold.ink, threshold.icon);
    }

    internal static IEnumerable<(string label, MapTip tip)> RuneRewards(ProvinceView view)
    {
        if (!view.held && view.lootEnd == "lord" && RuneBook.ForLord(view.lordName) is DomainRune rune)
            yield return (rune.Name, new(rune.Name, rune.Line, icon: rune.Icon));
    }
    internal static MapTip RuneRewardTip(ProvinceView p) => new("Rune rewards", string.Join("\n", RuneRewards(p).Select(r => r.label)));

    internal static string BattleWord(ProvinceView p) => p.isStronghold ? "Boss" : "Arena";
    internal static string TagName(ProvinceView p) => p.name;

    internal static string Kind(ProvinceView p) => p.kind == "Elite" ? "Champion" : p.kind == "Boss" ? "Regent" : p.kind;
    internal static bool Ranked(ProvinceView p) => p.kind == "Elite" || p.kind == "Lord" || p.kind == "Boss";
    internal static int Skulls(ProvinceView p) => GM.I?.campaign?.Find(p.id)?.skulls ?? 0;
    internal const string SkullTitle = "Reinforced after your loss";
    static string SkullCount(int n) => n switch { 0 => "no skulls", 1 => "one skull", 2 => "two skulls", _ => n + " skulls" };
    internal static bool Demons(ProvinceView p) => p.faction != null && p.faction.Contains("Cinder");
    internal static string EnemyLabel(ProvinceView p) => p.kind == "Home" ? "Home garrison" : "Enemy: " + (Demons(p) ? "demons" : "the dead");
    internal static MapTip Enemy(ProvinceView p)
    {
        if (p.kind == "Home") return new("Home garrison", "This is your home province.");
        bool demon = Demons(p);
        var runner = demon ? EnemyKind.CinderRunner : EnemyKind.PaleRunner;
        var archer = demon ? EnemyKind.CinderHurler : Library.GetModel("SkeletonArcher") != null ? EnemyKind.SkeletonArcher : EnemyKind.GraveWraith;
        var kinds = new[] { demon ? EnemyKind.CinderThrall : EnemyKind.Skeleton, Library.GetModel(runner.models[0]) != null ? runner : null,
            archer, demon ? EnemyKind.CinderBrute : EnemyKind.PaleBrute };
        return new(EnemyLabel(p), string.Join(", ", kinds.Where(k => k != null).Select(k => k.name + "s")) +
            ", a " + Captain(p) + ", the Warden.", GMMenuStyle.Parchment);
    }
    internal static string Captain(ProvinceView p) => (Demons(p) ? EnemyKind.CinderCaptain : EnemyKind.Captain).name;
    internal static MapTip Tag(ProvinceView p)
    {
        string state = GMProvinceTag.StateWords(p).ToLowerInvariant();
        string rewards = string.Join("\n", RuneRewards(p).Select(r => r.label));
        if (rewards.Length > 0) rewards += "\n";
        string loss = Skulls(p) > 0 ? "\n" + SkullDescription(p) : "";
        return new(p.name, $"{BattleWord(p)} · {Kind(p)} · {state}\n{rewards}{DangerWords(p)}{loss}");
    }
    internal static string SkullEffect(ProvinceView p) => Reinforcements(p, Skulls(p) > 1);
    static string Reinforcements(ProvinceView p, bool twoSkulls)
    {
        string effect = $"One more {(p == null ? "captain" : Captain(p))} joins the next battle {CaptainTime(p)}.";
        return twoSkulls ? $"{effect} The second skull brings {EliteCount()} more elites {EliteTime(p)}." : effect;
    }
    static string EliteCount() => Progression.SkullEliteCount == 2 ? "two" : Progression.SkullEliteCount.ToString();
    static string EliteTime(ProvinceView p) => p?.battle == "Arena" ? $"in wave {Progression.EliteWave}" : $"at {GMUIStyle.Clock(Progression.SkullElitesAt)}";
    static string CaptainTime(ProvinceView p) => p?.battle == "Arena" ? $"in wave {Progression.CaptainWave}" :
        $"at {GMUIStyle.Clock(Progression.SkullCaptainAt)}";
    internal static string SkullRow(ProvinceView p) => (Skulls(p) == 1 ? "Loss skull: " : "2 loss skulls: ") +
        $"one more {Captain(p)} {CaptainTime(p)}" + (Skulls(p) > 1 ? $" and {Progression.SkullEliteCount} more elites {EliteTime(p)}" : "") + ".";
    static Campaign lossCampaign;
    static readonly Dictionary<string, string> lossSources = new();
    internal static void ObserveLoss(Campaign campaign)
    {
        if (campaign != lossCampaign) { lossSources.Clear(); lossCampaign = campaign; }
        string origin = campaign?.lastLoss ?? campaign?.pendingDefeat;
        if (string.IsNullOrEmpty(origin)) return;
        var lost = campaign.Find(origin);
        if (lost != null) foreach (var id in campaign.skullGains) lossSources[id] = lost.name;
    }
    internal static string SkullDescription(ProvinceView p)
    {
        if (!lossSources.TryGetValue(p.id, out string lost) && GM.I?.campaign is Campaign map && map.Find(p.id) is Campaign.Province site)
        {
            // Older saves retain the count. A single eligible neighbour identifies the battle unambiguously.
            var neighbours = map.provinces.Where(q => !q.start && q != site && q.domain == site.domain &&
                (site.neighbours.Contains(q.id) || q.neighbours.Contains(p.id))).Take(2).ToArray();
            if (neighbours.Length == 1) lost = neighbours[0].name;
        }
        int n = Skulls(p);
        string origin = lost == null ? "a loss in a bordering province" : $"your loss at {lost}";
        return $"After {origin}, {p.name} has {SkullCount(n)}.\n{SkullEffect(p)}\nTake this province to clear {(n == 1 ? "the skull" : "both skulls")}.";
    }
    internal static MapTip Skull(ProvinceView p) => new(SkullTitle, SkullDescription(p), Bronze,
            GMMapUi.Option == MapUiOption.B ? Library.Icon("dead") : GMMapArt.Current.Sprite(GMMapArt.Skull));
    static string DangerWords(ProvinceView p) => p.danger <= 5 ? $"Danger {p.danger} of 5" : $"Danger {p.danger}";

    internal static MapTip Danger(ProvinceView p)
    {
        float step = Battle.MapThreat(p.depth, Taken);
        int hp = Mathf.RoundToInt(100 * (Battle.ThreatHealth(step) / Battle.ThreatHealth(0) - 1));
        int dmg = Mathf.RoundToInt(100 * (Battle.ThreatDamage(step) / Battle.ThreatDamage(0) - 1));
        return new(DangerWords(p), $"At this threat, horde enemies have {hp}% more health than at Danger 1 and hit {dmg}% harder.\nDanger grows with distance from Home and with every province you take ({Taken} taken).", Ember);
    }
    internal static MapTip Lord(ProvinceView p) => new("Lord: " + p.lordName,
        "Clear the field, then duel him. Win and you take a Lord’s Sigil and a rune.", Red, GMMapArt.Current.Sprite(GMMapArt.Helm));
    internal static string BattleLine(ProvinceView p) => p.isStronghold
        ? "Boss: break the three banners and defeat the Pale Regent."
        : "Arena: fight through the waves. Cards are dealt between waves.";
    internal static MapTip Level() => new("Level " + GameState.Level, $"You are level {GameState.Level}. Levels and cards carry through this conquest. A lost battle keeps none of its levels.");
    internal static readonly string[] Keys = { "Yours", "Open to attack", "Locked", "Home", "Lord", "Treasure", "Champion", "Regent", "Loss skull", "Land" };
    internal static MapTip Key(string key) => new(key == "Loss skull" ? SkullTitle : key, key switch
    {
        "Yours" => "Its points are already counted.",
        "Open to attack" => "Open to attack: it borders a province you hold.",
        "Locked" => "Take a bordering province first.",
        "Home" => "Where your conquest began.",
        "Lord" => "Clear the field, then duel the Lord.",
            "Treasure" => "Take the vault.",
        "Champion" => "A champion leads the horde here.",
        "Regent" => "Defeat the Pale Regent to take the kingdom.",
        "Loss skull" => "A loss can leave a skull on each bordering province of the same Domain.\n" +
            Reinforcements(null, true) + " " +
            $"In an Arena, they join in waves {Progression.CaptainWave} and {Progression.EliteWave}.\n" +
            "Take the marked province to clear its skulls.",
        _ => "Ember land is yours. Green edge: the dead. Red edge: demons."
    });
}
