using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Gravemarch.Core;

internal static class RulesChecks
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static object Call(Campaign map, string name, params object[] args) =>
        typeof(Campaign).GetMethod(name, Private).Invoke(map, args);
    static void Check(bool pass, string message)
    {
        if (!pass) throw new InvalidOperationException(message);
    }

    static Campaign Map(string sceneText, int seed)
    {
        var c = new Campaign { mapSeed = seed };
        var anchors = (HashSet<string>)typeof(Campaign).GetField("anchorKind", Private).GetValue(c);
        foreach (var block in sceneText.Split(new[] { "m_EditorClassIdentifier: Assembly-CSharp::ProvinceAnchor" }, StringSplitOptions.None).Skip(1))
        {
            string Field(string name) => Regex.Match(block, "^  " + name + @": *([^\r\n]*)", RegexOptions.Multiline).Groups[1].Value;
            var p = new Campaign.Province { id = Field("id"), name = Field("displayName"), kind = Field("kind"),
                domain = (Domain)int.Parse(Field("domain")), start = Field("isStart") == "1", stronghold = Field("isStronghold") == "1",
                battle = Field("battle"), battleScene = Field("battleScene"), lordName = Field("lordName"),
                neighbours = Regex.Matches(Regex.Match(block, @"  neighbours:\r?\n((?:  - [^\r\n]+\r?\n)*)").Groups[1].Value, @"  - (\w+)")
                    .Cast<Match>().Select(m => m.Groups[1].Value).ToArray() };
            p.held = p.start;
            anchors.Add(p.id);
            c.provinces.Add(p);
            Call(c, "ApplyKindOverrides", p);
        }
        Check(c.provinces.Count == 20, "map anchor count");
        Call(c, "RollAll");
        Call(c, "ApplyFields", (Func<string,bool>)(name => File.Exists("Assets/Gravemarch/World/Scenes/" + name + ".unity")));
        return c;
    }

    static void MapRules(string scene)
    {
        foreach (int seed in new[] { 1, 37, 12345 })
        {
            var c = Map(scene, seed);
            Console.WriteLine(Call(c, "ResolveHomeEncounters"));
            Check(c.provinces.Count(p => p.kind == "Lord") == 5 && c.provinces.Count(p => p.kind == "Elite") == 6 &&
                c.provinces.Count(p => p.kind == "Treasure") == 7 && c.provinces.Count(p => p.battle == "Arena") == 3, "encounter totals");
            foreach (var id in c.provinces.Single(p => p.start).neighbours)
                Check(c.Find(id).kind == "Treasure" && c.Find(id).battle != "Arena", "unsafe Home border");
        }
        var map = Map(scene, 37);
        var lost = map.Find("cold_harrow");
        Console.WriteLine(map.LoseProvince(lost));
        Check(map.skullGains.SequenceEqual(new[] { "graven_hollow" }), "wrong skull frontier");
        Console.WriteLine(map.LoseProvince(lost));
        Console.WriteLine(map.LoseProvince(lost));
        Check(lost.skulls == 0 && map.provinces.Sum(p => p.skulls) == 2, "skull count or cap");
        var target = map.Find("graven_hollow");
        map.TakeProvince(target);
        map.TakeProvince(target);
        Check(target.skulls == 0 && map.taken == 1, "claim did not clear skulls exactly once");
        Check(!map.LoseProvince(lost).Contains("0->1"), "held neighbour was penalised");
        target.held = false;
        typeof(Campaign).GetField("pendingSkulls", Private).SetValue(map, new List<string> { "graven_hollow|2", "gallowgate|2" });
        Call(map, "RestoreSkulls");
        Check(target.skulls == 2 && map.Find("gallowgate").skulls == 0, "skull load");

        var bad = Map(scene, 37);
        var first = bad.Find("cold_harrow"); var arena = bad.Find("rimewatch");
        (first.kind, arena.kind) = (arena.kind, first.kind);
        (first.battle, arena.battle) = (arena.battle, first.battle);
        (first.battleScene, arena.battleScene) = (arena.battleScene, first.battleScene);
        Console.WriteLine("Legacy swapped Arena: " + Call(bad, "ResolveHomeEncounters"));
        Check(first.kind == "Treasure" && first.battle != "Arena" && bad.Find("emberford").battle == "Arena", "nearest safe swap");
        Check(bad.provinces.Count(p => p.battle == "Arena") == 3, "arena count changed");
        first.kind = "Elite"; first.battle = "Arena"; bad.Find("emberford").battle = "Hold";
        Call(bad, "ResolveHomeEncounters");
        Check(first.kind == "Treasure" && bad.Find("emberford").battle == "Arena", "encounter override reapplied");
        var paid = Map(scene, 37); paid.Find("cold_harrow").kind = "Lord"; paid.Find("cold_harrow").endClaimed = true;
        Call(paid, "ResolveHomeEncounters");
        Check(paid.Find("cold_harrow").kind == "Lord", "paid ending moved");

        var stand = new Campaign { mapSeed = 37 }; Call(stand, "StandIn");
        foreach (var p in stand.provinces) Call(stand, "ApplyKindOverrides", p);
        Call(stand, "RollAll");
        Call(stand, "ApplyFields", (Func<string,bool>)(name => File.Exists("Assets/Gravemarch/World/Scenes/" + name + ".unity")));
        Console.WriteLine("Stand-in: " + Call(stand, "ResolveHomeEncounters"));
        Check(stand.provinces.Where(p => stand.Find("gallowgate").neighbours.Contains(p.id)).All(p => p.kind == "Treasure" && p.battle != "Arena"), "stand-in frontier");

        map.FixFirstLoot(lost);
        Console.WriteLine($"First vault: chest slot {lost.chestSlot}, keys {string.Join(", ", lost.endKeys)}");
        Check(lost.chestSlot == -1 && lost.chestKey == "" && lost.endKind == "vault" && lost.endKeys
            .Select(k => GearTable.Get(k.Split(':')[0]).slot).SequenceEqual(new[] { GearSlot.Armour, GearSlot.Weapon, GearSlot.Gloves }), "first-vault contents");
    }

    static void BuildAndTuning()
    {
        var c = new Campaign();
        c.build.level = 34; c.build.xp = 93; c.build.skills[0].up[1] = 2;
        c.build.skills[0].mastery = true;
        c.build.skills[0].runes.Add(BuildData.Runes[0]);
        Stats.PassiveCounts["whetstone"] = 2;
        c.SnapshotBuild();
        c.build.level = 40; c.build.xp = 8; c.build.skills[0].up[1] = 3;
        c.build.skills[0].runes.Clear(); c.build.skills.Clear(); c.build.keystones.Add(BuildData.Keystones[0]);
        Stats.PassiveCounts["whetstone"] = 3;
        c.SettleBuild(false);
        Check(c.build.level == 34 && c.build.xp == 93 && c.build.skills.Count == 1 && c.build.skills[0].up[1] == 2 &&
            c.build.skills[0].mastery && c.build.skills[0].runes.Count == 1 && c.build.keystones.Count == 0 &&
            Stats.Pass("whetstone") == 2, "build rollback incomplete");
        Console.WriteLine("Rollback: entered L34 +93 XP, lost at L40 +8 XP, restored L34 +93 XP, tracks / mastery / runes / passives verified.");
        c.SnapshotBuild(); c.build.level++; c.SettleBuild(true);
        Check(c.build.level == 35, "win discarded level");
        var draw = typeof(ShrineGifts).GetMethod("Draw", Private);
        for (int seed = 0; seed < 100; seed++)
        {
            var gifts = new ShrineGifts();
            var rng = new Random(seed);
            Gift[] Deal() => (Gift[])draw.Invoke(gifts, new object[] { rng });
            var first = Deal(); var second = Deal();
            Check(first.Length == 3 && second.Length == 3 && first.Concat(second).Distinct().Count() == 6 &&
                Deal().Length == 0, "shrine repeats a gift or offers a third reward");
        }
        Console.WriteLine("100 seeds: two shrine hands of three unique gifts, six distinct offers per battle, no third hand.");
        int level = 1;
        for (int held = 0; held < 20; held++)
        {
            Check(Progression.ExpectedLevel(held) == level, "start-level table mismatch");
            int picks = Progression.Picks(held);
            int previous = 0;
            for (int w = 1; w <= 20; w++)
            {
                int due = Progression.ArenaPicksDue(held, w, 20);
                Check(due >= previous && due - previous <= 1, "unexpected break allocation");
                previous = due;
            }
            Check(previous == picks, "Arena pick budget mismatch");
            level += picks;
        }
        Check(level == 97, "conquest pick count");
        foreach (int held in new[] { 3, 10 })
            Console.WriteLine($"Lord Night, {held} held, expected L{Progression.ExpectedLevel(held)}: HP {Progression.LordHealth(held):F0}, base blow {EnemyKind.Lord.damage * Progression.LordBlows(held):F2} (x{Progression.LordBlows(held):F3}).");
        foreach (int held in new[] { 5, 14 })
            foreach (int tier in new[] { 1, 2, 3 })
                Console.WriteLine($"Regent baseline, {held} held, tier {tier}: HP {Battle.RegentHealth(tier,false):F0}, base blow {EnemyKind.Colossus.damage * Battle.RegentBlows(tier):F2}.");
        Console.WriteLine($"XP from L40 for five picks: {Progression.XpFor(40,5)}. Table total: 96 picks.");
    }

    static void Main(string[] args)
    {
        MapRules(File.ReadAllText(args[0]));
        BuildAndTuning();
        Console.WriteLine("PASS: managed rules checks. No player loop or renderer was run.");
    }
}
