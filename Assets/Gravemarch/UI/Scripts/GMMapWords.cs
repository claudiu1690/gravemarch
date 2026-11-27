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
    { this.title = title; this.body = body; this.ink = ink ?? GMUIStyle.Parchment; this.icon = icon; }
}

internal static class GMMapWords
{
    internal static readonly Color Ember = new Color32(255, 122, 46, 255), Red = new Color32(255, 110, 93, 255),
        Dead = new Color32(140, 240, 176, 255), Bronze = new Color32(195, 151, 94, 255);
    internal static IEnumerable<ProvinceView> Provinces => GameState.Provinces ?? Enumerable.Empty<ProvinceView>();
    internal static int Points(Domain d) => GMDomainLedger.Points(d);
    internal static Sprite DomainIcon(Domain d)
    {
        var icons = GMUIStyle.DomainIcons;
        return GMMapUi.Option == MapUiOption.B && icons != null && (uint)d < icons.Length
            ? icons[(int)d] : GMUIStyle.DomainIcon(d);
    }
    internal static int GearPoints(Domain d) => GameState.GearDomainPoints != null && GameState.GearDomainPoints.TryGetValue(d, out int n) ? n : 0;
    internal static int Taken => GM.I?.campaign?.taken ?? Math.Max(0, GameState.MapProvincesHeld - 1);
    internal static int Gain(ProvinceView p, Domain d) => p == null ? 0 :
        (p.pointsA == d ? p.amountA : 0) + (p.pointsB == d ? p.amountB : 0);
    internal static IEnumerable<Domain> Pays(ProvinceView p) => BuildData.Domains.Where(d => Gain(p, d) > 0);
    internal static IEnumerable<ProvinceView> Sources(Domain d) => Provinces.Where(p => !p.held && Gain(p, d) > 0)
        .OrderByDescending(p => p.attackable).ThenBy(p => p.name, StringComparer.Ordinal);
    internal static IEnumerable<DominionDef> Bonuses(Domain d) => BuildData.Dominions.Where(b => b.domain == d);
    internal static IEnumerable<DominionDef> Unlocks(Domain d, int gain) => Bonuses(d)
        .Where(b => !GMDomainLedger.On(d, b.rank) && Points(d) + gain >= b.rank);
    internal static string Switches(ProvinceView p, string empty)
    {
        var lines = Pays(p).SelectMany(d => Unlocks(d, Gain(p, d))).Select(b => b.name + ". " + b.line).ToArray();
        return lines.Length == 0 ? empty : string.Join("\n", lines);
    }
    internal static string Change(Domain d, int gain) => $"{d} {Points(d)} → {Points(d) + gain}";
    internal static DominionDef Next(Domain d, int after) => Bonuses(d).FirstOrDefault(b => !GMDomainLedger.On(d, b.rank) && b.rank > after);
    internal static string Now(Domain d) => Points(d) == 0 ?
        $"You have no {d} points. No {d} skills or cards are offered yet." :
        $"You have now: {Stats.Describe(d, Points(d))}.\nNew {d} skills and cards can be offered in battle.";
    internal static string Split(Domain d) => $"provinces {Points(d) - GearPoints(d)}, worn gear {GearPoints(d)}";
    internal static MapTip DomainTip(Domain d)
    {
        int pts = Points(d);
        var lines = new List<string> { $"({Split(d)})\nEach point: {Stats.Each(d)}.\n{Now(d)}" };
        foreach (var b in Bonuses(d))
        {
            bool on = GMDomainLedger.On(d, b.rank);
            string state = on ? "On · " : b == Next(d, pts) ? "Next · " : "";
            string more = on ? "" : $", {b.rank - pts} more";
            lines.Add($"<b>{state}{b.name}</b> ({b.rank} points{more})\n{b.line}");
        }
        string sources = string.Join(", ", Sources(d).Select(p => $"{p.name} +{Gain(p, d)}"));
        lines.Add($"Points past 9 still add the per-point bonus.\n{d} from here: {(sources.Length > 0 ? sources : "none")}");
        return DomainText(d, $"{d} · {pts} point{(pts == 1 ? "" : "s")}", string.Join("\n\n", lines));
    }
    internal static MapTip DomainText(Domain d, string title, string body) => new(title, body, GMUIStyle.DomainColor(d), DomainIcon(d));
    internal static string BonusState(DominionDef b) => GMDomainLedger.On(b.domain, b.rank) ? "On" : $"{b.rank - Points(b.domain)} more points";
    internal static MapTip Threshold(Domain d, int rank)
    {
        var b = BuildData.Dominion(d, rank);
        string state = GMDomainLedger.On(d, rank) ? "On." : $"Not on yet. You have {Points(d)} {d}. {rank - Points(d)} more points.";
        string status = d switch { Domain.Frost => "Cold", Domain.Hex => "Cursed", Domain.Blood => "Bleeding", _ => "BrokenBones" };
        return new MapTip($"{b.name} · {d} {rank}", state + "\n" + b.line, GMUIStyle.DomainColor(d),
            GMMapArt.Current.Sprite("ICON_DarkFantasy_Status_" + status + "_01_Clean"));
    }
    internal static MapTip Pip(Domain d, int n)
    {
        int left = n;
        string source = "Not earned yet.";
        if (n <= Points(d))
        {
            source = "From worn gear.";
            foreach (var p in Provinces.Where(p => p.held && p.kind != "Home").OrderBy(p => p.name))
                if ((left -= Gain(p, d)) <= 0) { source = "From " + p.name + "."; break; }
            if (left > 0)
            {
                foreach (var piece in Gear.WornPieces)
                {
                    var item = GearTable.Get(piece.id);
                    if ((left -= Mathf.RoundToInt(item.Value("domain:" + d, piece.rarity))) <= 0)
                    { source = "From " + item.name + "."; break; }
                }
            }
        }
        return DomainText(d, $"Point {n} of {d}", $"{source} It adds {Stats.Describe(d, 1)}." +
            (d == Domain.Bone && n % Stats.ProjectileInterval == 0 ? " It also adds one projectile." : ""));
    }
    internal static MapTip Reward(ProvinceView p, Domain d)
    {
        int gain = Gain(p, d), after = Points(d) + gain;
        if (p.held) return DomainText(d, $"+{gain} {d}", $"Yours. Its points are counted.\n{Now(d)}");
        var next = Next(d, after);
        string delta = Stats.Describe(d, gain);
        if (d == Domain.Bone && (after / Stats.ProjectileInterval - Points(d) / Stats.ProjectileInterval) > gain / Stats.ProjectileInterval)
            delta += ", +1 projectile";
        return DomainText(d, $"Win here: +{gain} {d}", Change(d, gain) + "\nAdds " + delta.Replace(", +", " and +") + "." +
            (Points(d) == 0 ? $"\n{d} skills and cards can be offered from then on." : "") +
            string.Concat(Unlocks(d, gain).Select(b => "\nSwitches on: " + b.name + ". " + b.line)) +
            (next == null ? "" : $"\nNext: {next.name} at {next.rank} ({next.rank - after} more after this)."));
    }
    internal static string Kind(ProvinceView p) => p.kind == "Elite" ? "Champion" : p.kind == "Boss" ? "Regent" : p.kind;
    internal static bool Ranked(ProvinceView p) => p.kind == "Elite" || p.kind == "Lord" || p.kind == "Boss";
    internal static int Skulls(ProvinceView p) => GM.I?.campaign?.Find(p.id)?.skulls ?? 0;
    internal static string SkullCount(int n) => n == 0 ? "no skulls" : n + (n == 1 ? " skull" : " skulls");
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
            ", a " + Captain(p) + ", the Warden.", demon ? Ember : Dead);
    }
    internal static string Captain(ProvinceView p) => (Demons(p) ? EnemyKind.CinderCaptain : EnemyKind.Captain).name;
    internal static MapTip Tag(ProvinceView p)
    {
        string state = GMProvinceTag.StateWords(p).ToLowerInvariant();
        string reward = p.held ? "Yours. Its points are counted." : "Win: " + string.Join(", ", Pays(p).Select(d => Change(d, Gain(p, d)))) +
            "\nSwitches on: " + Switches(p, "nothing yet");
        return new(p.name, $"{p.battle} · {Kind(p)} · {state}\n{reward}\nDanger {p.danger} · {SkullCount(Skulls(p))}\nClick to see the battle");
    }
    internal static string SkullEffect(ProvinceView p)
    {
        bool two = Skulls(p) > 1;
        if (p.battle == "Arena") return $"One more {Captain(p)} in wave {Progression.CaptainWave}" +
            (two ? $" and {Progression.SkullEliteCount} more elites in wave {Progression.EliteWave}." : ".");
        string when = GMUIStyle.Clock(Progression.SkullCaptainAt);
        if (p.battle == "March") when += " or when the first gate opens";
        return two ? $"One more {Captain(p)} at {when} and {Progression.SkullEliteCount} more elites at {GMUIStyle.Clock(Progression.SkullElitesAt)}." :
            $"One more {Captain(p)} rises here at {when}.";
    }
    static Campaign lossCampaign;
    static readonly Dictionary<string, string> lossSources = new();
    internal static void ObserveLoss(Campaign campaign)
    {
        if (campaign != lossCampaign) { lossSources.Clear(); lossCampaign = campaign; }
        if (campaign?.lastLoss == null) return;
        var lost = campaign.Find(campaign.lastLoss);
        if (lost != null) foreach (var id in campaign.skullGains) lossSources[id] = lost.name;
    }
    internal static MapTip Skull(ProvinceView p)
    {
        string origin = lossSources.TryGetValue(p.id, out string lost) ?
            $"You lost at {lost}, which borders this province and shares its Domain." :
            "You lost at a bordering province that shares its Domain.";
        return new(SkullCount(Skulls(p)), SkullEffect(p) + "\n" + origin + "\nThe skull stays until you take this province. " +
            (Progression.SkullCap == 2 ? "Two" : Progression.SkullCap.ToString()) + " at most.", Red,
            GMMapUi.Option == MapUiOption.B ? Library.Icon("dead") : GMMapArt.Current.Sprite(GMMapArt.Skull));
    }
    internal static MapTip Danger(ProvinceView p)
    {
        float step = Battle.MapThreat(p.depth, Taken);
        int hp = Mathf.RoundToInt(100 * (Battle.ThreatHealth(step) / Battle.ThreatHealth(0) - 1));
        int dmg = Mathf.RoundToInt(100 * (Battle.ThreatDamage(step) / Battle.ThreatDamage(0) - 1));
        return new($"Danger {p.danger}", $"At this threat, horde enemies have {hp}% more health than at Danger 1 and hit {dmg}% harder.\nDanger grows with distance from Home and with every province you take ({Taken} taken).", Ember);
    }
    internal static MapTip Lord(ProvinceView p) => new("Lord: " + p.lordName,
        "Break the horde, then duel him. Win and you take a Lord’s Sigil, a piece of gear and " +
        string.Join(", ", Pays(p).Select(d => $"+{Gain(p, d)} {d}")) + ".", Red, GMMapArt.Current.Sprite(GMMapArt.Helm));
    internal static string BattleLine(ProvinceView p) => p.battle == "March" ? "March: fight up the road to the site. XP comes only from what stands ahead." :
        p.battle == "Arena" ? "Arena: fight through the waves. Cards are dealt between waves." :
        p.kind == "Boss" ? "Defeat the three banner-bearers, then kill the Pale Regent." : p.battle + ": " + GMUIStyle.KindHint(p);
    internal static MapTip Level() => new("Level " + GameState.Level, $"You are level {GameState.Level}. Levels and cards carry through this conquest. A lost battle keeps none of its levels.");
    internal static string GearPieces(Domain d) => string.Join(", ", Gear.WornPieces.Where(p => GearTable.Get(p.id).Value("domain:" + d, p.rarity) > 0)
        .Select(p => GearTable.Get(p.id).name));
    internal static MapTip Armoury()
    {
        string worn = string.Join(", ", BuildData.Domains.Where(d => GearPoints(d) > 0).Select(d => $"+{GearPoints(d)} {d}"));
        return new("Armoury", $"Change your worn gear. Gear gives up to {Gear.DomainPointCap} Domain points. Yours gives: {(worn.Length == 0 ? "none" : worn)}.");
    }
    internal static readonly string[] Keys = { "Yours", "Open to attack", "Locked", "Home", "Lord", "Treasure", "Champion", "Regent", "Loss skull", "Land" };
    internal static MapTip Key(string key) => new(key, key switch
    {
        "Yours" => "Its points are already counted.",
        "Open to attack" => "Open to attack: it borders a province you hold.",
        "Locked" => "Take a province that borders it first.",
        "Home" => "Where your conquest began.",
        "Lord" => "Break the horde, then duel the Lord.",
        "Treasure" => "Open the vault and choose a piece of gear.",
        "Champion" => "A champion leads the horde here.",
        "Regent" => "Defeat the Pale Regent to take the kingdom.",
        "Loss skull" => "A loss in a bordering province calls reinforcements here.",
        _ => "Ember land is yours. Green edge: the dead. Red edge: demons."
    });
}
