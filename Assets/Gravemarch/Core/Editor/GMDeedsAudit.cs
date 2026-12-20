// Deeds + Setups, round A1 (18 Dec): the Deeds catalogue and save checks. Run through Tools\RunUnity.ps1:
//   -Method Gravemarch.CoreEditor.GMDeedsAudit.Run        (both checks)
//   -Method Gravemarch.CoreEditor.GMDeedsAudit.Catalogue  (rows, ids, Path names, words)
//   -Method Gravemarch.CoreEditor.GMDeedsAudit.Saves      (round trip, START ANEW, an old save, a damaged file)
// The save checks write only inside the project's Temp folder (never the owner's LocalLow saves).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Gravemarch.Core;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    public static class GMDeedsAudit
    {
        // The plan's settled count (Paths 54 + Lords 14 + Domains 12 + Feats 11). The catalogue counts; this only checks.
        const int PlanTotal = 91;

        public static void Run()
        {
            Catalogue();
            Saves();
            Debug.Log("[DeedsAudit] PASS");
        }

        // ---------------------------------------------------------------- catalogue

        public static void Catalogue()
        {
            var all = DeedsCatalogue.All;
            var failures = new List<string>();

            // Unique, stable-looking ids.
            var idPattern = new Regex("^[a-z0-9_.]+$");
            foreach (var group in all.GroupBy(d => d.Id).Where(g => g.Count() > 1)) failures.Add("duplicate id " + group.Key);
            foreach (var deed in all.Where(d => string.IsNullOrEmpty(d.Id) || !idPattern.IsMatch(d.Id))) failures.Add("bad id " + deed.Id);
            foreach (var deed in all.Where(d => string.IsNullOrWhiteSpace(d.Sentence))) failures.Add("no sentence " + deed.Id);

            // Every Path row is a real Path side of a real skill the hero is dealt.
            string previousHero = HeroKit.Current.id;
            try
            {
                foreach (string hero in DeedsCatalogue.Heroes)
                {
                    HeroKit.Set(hero);
                    foreach (var deed in DeedsCatalogue.PathsFor(hero))
                    {
                        var fork = Forks.Defs.FirstOrDefault(f => f.skill == deed.SkillId);
                        var side = fork == null ? null : deed.Side == ForkSide.A ? fork.a : fork.b;
                        var skill = BuildData.Skills.Find(s => s.id == deed.SkillId);
                        if (fork == null || side == null || side.name != deed.PathName || side.cards == null || side.cards.Length == 0)
                            failures.Add($"{deed.Id}: Path '{deed.PathName}' is not in the card data");
                        if (skill == null || !HeroKit.CanDeal(skill))
                            failures.Add($"{deed.Id}: {deed.SkillId} is not dealt to the {hero}");
                        else if (skill.domain != deed.Domain || skill.noDomain != deed.NoDomain)
                            failures.Add($"{deed.Id}: banner does not match the skill's Domain");
                        if (!deed.Sentence.Contains(deed.PathName) && (side?.last == null || !deed.Sentence.Contains(side.last.name)))
                            failures.Add($"{deed.Id}: sentence does not name its Path");
                    }
                    // And every forked skill the hero is dealt has both its rows.
                    foreach (var fork in Forks.Defs)
                    {
                        var skill = BuildData.Skills.Find(s => s.id == fork.skill);
                        if (skill == null || !HeroKit.CanDeal(skill)) continue;
                        foreach (var side in new[] { ForkSide.A, ForkSide.B })
                            if (DeedsCatalogue.Find(DeedsCatalogue.PathId(hero, fork.skill, side)) == null)
                                failures.Add($"{hero} {fork.skill} {side}: no Path row");
                    }
                }
            }
            finally { HeroKit.Set(previousHero); }

            // Lords: one row per Lord in the rune book; Lord-win rows follow KnightLooks' milestones (their wins are counted
            // there, so the sentence must carry the same number).
            foreach (var rune in RuneBook.All)
                if (DeedsCatalogue.Find(DeedsCatalogue.LordId(rune.Id))?.Lord != rune.Lord) failures.Add("no Lord row for " + rune.Lord);
            foreach (var deed in DeedsCatalogue.OfKind(DeedKind.LordWins))
                if (deed.Wins > 1 && !deed.Sentence.Contains(deed.Wins + " Lords")) failures.Add(deed.Id + ": sentence does not match the wins");
            foreach (var bonus in BuildData.Dominions)
                if (DeedsCatalogue.Find(DeedsCatalogue.DomainId(bonus.domain, bonus.rank)) == null) failures.Add("no Domain row for " + bonus.name);

            // Words: owner bans and hidden combat rules never appear on a row.
            var banned = new Regex(@"\b(pays?|paid|forks?|lines?|setups?|rank|ranks|later|limit|limits|floor|falloff|immune|immunity|hazards?|never calls)\b|…|\.\.\.",
                RegexOptions.IgnoreCase);
            foreach (var deed in all)
                foreach (string text in new[] { deed.Sentence, deed.LockSentence })
                    if (!string.IsNullOrEmpty(text) && banned.IsMatch(text))
                        failures.Add($"{deed.Id}: banned word in \"{text}\"");

            // Feats that open rule setups, and the Storm locks.
            if (DeedsCatalogue.Find(DeedsCatalogue.FeatNoFlask)?.OpensSetup != DeedsCatalogue.PenitentSetup) failures.Add("no-flask Feat must open The Penitent");
            if (DeedsCatalogue.Find(DeedsCatalogue.FeatBothAttackPaths)?.OpensSetup != DeedsCatalogue.LoneHandSetup) failures.Add("main-attack Feat must open The Lone Hand");
            foreach (var deed in all.Where(d => d.StormLocked && string.IsNullOrEmpty(d.LockSentence))) failures.Add(deed.Id + ": lock without a sentence");

            // The finish rule: every card of the side, and its final card when it has one.
            foreach (var fork in Forks.Defs)
                foreach (var side in new[] { fork.a, fork.b })
                {
                    if (side?.cards == null || side.cards.Length == 0) continue;
                    var skill = new OwnedSkill { def = BuildData.Skills.Find(s => s.id == fork.skill) };
                    foreach (var card in side.cards) skill.side.Add(card.id);
                    if (side.last != null && DeedsTriggers.Finished(skill, side)) failures.Add($"{fork.skill} {side.name}: finished without its final card");
                    if (side.last != null) skill.side.Add(side.last.id);
                    if (!DeedsTriggers.Finished(skill, side)) failures.Add($"{fork.skill} {side.name}: not finished with every card");
                    skill.side.Remove(side.cards[0].id);
                    if (DeedsTriggers.Finished(skill, side)) failures.Add($"{fork.skill} {side.name}: finished with a card missing");
                }

            // Counts, per kind, hero and banner.
            int paths = DeedsCatalogue.OfKind(DeedKind.Path).Count();
            int lords = DeedsCatalogue.OfKind(DeedKind.Lord).Count(), lordWins = DeedsCatalogue.OfKind(DeedKind.LordWins).Count();
            int domains = DeedsCatalogue.OfKind(DeedKind.Domain).Count(), feats = DeedsCatalogue.OfKind(DeedKind.Feat).Count();
            Debug.Log($"[DeedsAudit] total {DeedsCatalogue.Count}: Paths {paths}, Lords {lords} + {lordWins} Lord-win rows, Domains {domains}, Feats {feats}");
            foreach (string hero in DeedsCatalogue.Heroes)
            {
                var banners = BuildData.Domains.Select(d => $"{d} {DeedsCatalogue.Banner(hero, d).Count()}")
                    .Append($"no Domain {DeedsCatalogue.Banner(hero, Domain.Iron, noDomain: true).Count()}");
                Debug.Log($"[DeedsAudit] {hero}: {DeedsCatalogue.PathsFor(hero).Count()} Paths ({string.Join(", ", banners)}); " +
                    $"rows shown for this hero {DeedsCatalogue.For(hero).Count()}");
            }
            if (DeedsCatalogue.Count != PlanTotal) failures.Add($"total {DeedsCatalogue.Count}, the plan settled {PlanTotal}");

            if (failures.Count > 0)
                throw new InvalidOperationException("[DeedsAudit] catalogue failed:\n" + string.Join("\n", failures));
            Debug.Log("[DeedsAudit] catalogue PASS");
        }

        // ---------------------------------------------------------------- saves

        public static void Saves()
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "deeds_audit"));
            string file = Path.Combine(folder, DeedsStore.FileName);
            string previousOverride = DeedsStore.PathOverride;
            string previousHero = HeroKit.Current.id;
            try
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
                Directory.CreateDirectory(folder);
                DeedsStore.PathOverride = file;
                DeedsStore.Unload();
                if (DeedsStore.Mock) throw new InvalidOperationException("Run the save checks without -deedsmock.");

                // 1. Round trip: done, unread, Captains, last setup.
                string knightPath = DeedsCatalogue.PathsFor(DeedsCatalogue.Knight).First().Id;
                string lord = DeedsCatalogue.OfKind(DeedKind.Lord).First().Id;
                Require(DeedsStore.Record(knightPath), "first record");
                Require(!DeedsStore.Record(knightPath), "a Deed is recorded once");
                Require(DeedsStore.Record(lord, quiet: true), "quiet record");
                DeedsStore.SetLastSetup(DeedsCatalogue.Sorcerer, "unbound");
                DeedsStore.MarkRead(lord);
                Require(File.Exists(file), "the Deeds file is written at once");
                DeedsStore.Unload();
                Require(DeedsStore.IsDone(knightPath) && DeedsStore.IsDone(lord) && DeedsStore.DoneCount == 2, "round trip keeps done rows");
                Require(DeedsStore.IsUnread(knightPath) && !DeedsStore.IsUnread(lord), "round trip keeps unread rows");
                Require(DeedsStore.LastSetup(DeedsCatalogue.Sorcerer) == "unbound" && DeedsStore.LastSetup(DeedsCatalogue.Knight) == "",
                    "round trip keeps the last setup per hero");

                // 2. START ANEW and a new march keep every Deed; only the march tracker starts over.
                HeroKit.Set(DeedsCatalogue.Knight);
                var campaign = new Campaign();
                DeedsTriggers.MarchStarted(campaign);
                Require(DeedsStore.DoneCount == 2 && DeedsStore.MarchDeeds(DeedsCatalogue.Knight).Count == 0 &&
                    DeedsStore.MarchPaths(DeedsCatalogue.Knight) == 0, "a new march keeps Deeds and resets the tracker");
                DeedsStore.Unload();
                Require(DeedsStore.DoneCount == 2, "Deeds survive START ANEW on disk");

                // 3. An old save (SaveVersion 11, no Deeds anywhere) loads unchanged and fills in the rows it proves.
                Require(Campaign.SaveVersion == 11, "SaveVersion stays 11");
                string json = campaign.ToJson();
                json = Regex.Replace(json, "\"lordWins\":\\s*\\d+", "\"lordWins\": 8");
                json = Regex.Replace(json, "\"stormOpen\":\\s*false", "\"stormOpen\": true");
                Require(!json.Contains("deed", StringComparison.OrdinalIgnoreCase), "the checkpoint holds no Deeds field");
                var old = Campaign.FromJson(json);
                Require(old != null && old.LordWins == 8 && old.StormOpen, "an old save loads");
                DeedsTriggers.Backfill(old);
                string hero = DeedsCatalogue.Knight;
                Require(DeedsStore.IsDone(DeedsCatalogue.LordWinsId(hero, 1)) && DeedsStore.IsDone(DeedsCatalogue.LordWinsId(hero, 2)) &&
                    !DeedsStore.IsDone(DeedsCatalogue.LordWinsId(hero, 3)), "Lord-win rows from the save's Lord wins");
                Require(DeedsStore.IsDone(DeedsCatalogue.FeatRegent(hero)), "the Regent row from an open Storm");
                Require(!DeedsStore.IsDone(DeedsCatalogue.FeatRegent(DeedsCatalogue.Sorcerer)), "the other hero's Regent row stays empty");
                DeedsStore.Unload();
                Require(DeedsStore.DoneCount == 5, "backfilled rows are saved");

                // 4. A Deeds file from an older layout (missing lists) reads; a damaged one is set aside, never overwritten.
                File.WriteAllText(file, "{\"done\":[\"" + DeedsCatalogue.FeatRunes + "\"]}");
                DeedsStore.Unload();
                Require(DeedsStore.IsDone(DeedsCatalogue.FeatRunes) && DeedsStore.LastSetup(hero) == "" && DeedsStore.CaptainsDefeated.Count == 0,
                    "a file with missing fields reads");
                File.WriteAllText(file, "{ this is not json");
                DeedsStore.Unload();
                Require(DeedsStore.DoneCount == 0, "a damaged file reads as empty");
                Require(Directory.GetFiles(folder, "*" + "unreadable").Length == 1, "a damaged file is kept aside");

                Debug.Log("[DeedsAudit] saves PASS");
            }
            finally
            {
                HeroKit.Set(previousHero);
                DeedsStore.PathOverride = previousOverride;
                DeedsStore.Unload();
            }
        }

        static void Require(bool ok, string what)
        {
            if (!ok) throw new InvalidOperationException("[DeedsAudit] failed: " + what);
            Debug.Log("[DeedsAudit] ok: " + what);
        }
    }
}
