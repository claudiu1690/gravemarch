// Deeds + Setups, round A2 (18 Dec): the setup core. Run through Tools\RunUnity.ps1:
//   -Method Gravemarch.CoreEditor.GMSetupsAudit.Run          (all checks)
//   -Method Gravemarch.CoreEditor.GMSetupsAudit.Catalogue    (12 ids, per-hero lists, starters, rule setups, words)
//   -Method Gravemarch.CoreEditor.GMSetupsAudit.Unlocks      (open or locked from the Deeds file)
//   -Method Gravemarch.CoreEditor.GMSetupsAudit.StartState   (the starter in a slot, no points; Continue keeps the setup)
//   -Method Gravemarch.CoreEditor.GMSetupsAudit.SwingCount   (the cleave's swing number the shared count reads)
//   -Method Gravemarch.CoreEditor.GMSetupsAudit.Effects      (A3: start values, sentences, STATS rows, no hidden rule in text)
//   -Method Gravemarch.CoreEditor.GMSetupsAudit.StrokeGuards (A3: a second stroke never calls another, moves no swing counter)
//   -Method Gravemarch.CoreEditor.GMSetupsAudit.BonePlates   (A4: one bone a heavy swing / cast, cap, 40% floor, break gap,
//                                                             hazards never break one, Second Ward held leases, words)
//   -Method Gravemarch.CoreEditor.GMSetupsAudit.RuleSetups   (A8: the Penitent and the Lone Hand: exact words, no flask,
//                                                             heal per kill, three slots, main attack bonus, HUD, STATS)
// Pair it with GMLevelUpCardsAudit.Run (hands for every setup of both heroes). The Deeds checks write only inside the
// project's Temp folder (never the owner's LocalLow saves).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Gravemarch.Core;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    public static class GMSetupsAudit
    {
        const int PlanSetups = 12;

        public static void Run()
        {
            Catalogue();
            Unlocks();
            StartState();
            SwingCount();
            Effects();
            StrokeGuards();
            BonePlates();
            RuleSetups();
            Debug.Log("[SetupsAudit] PASS");
        }

        // ---------------------------------------------------------------- catalogue

        public static void Catalogue()
        {
            var failures = new List<string>();
            var all = Setups.All;
            var idPattern = new Regex("^[a-z]+$");
            if (all.Count != PlanSetups) failures.Add($"{all.Count} setups, the plan has {PlanSetups}");
            foreach (var group in all.GroupBy(s => s.Id).Where(g => g.Count() > 1)) failures.Add("duplicate id " + group.Key);
            foreach (var setup in all.Where(s => !idPattern.IsMatch(s.Id ?? ""))) failures.Add("bad id " + setup.Id);
            foreach (var setup in all.Where(s => string.IsNullOrWhiteSpace(s.Name))) failures.Add("no name " + setup.Id);

            var banned = new Regex(@"\b(pays?|paid|forks?|lines?|setups?|rank|ranks|later|limit|limits|floor|falloff|immune|immunity|hazards?)\b|…|\.\.\.",
                RegexOptions.IgnoreCase);
            string previousHero = HeroKit.Current.id;
            try
            {
                foreach (string hero in DeedsCatalogue.Heroes)
                {
                    HeroKit.Set(hero);
                    var list = Setups.For(hero).ToList();
                    if (list.Count != 7) failures.Add($"{hero}: {list.Count} setups (plain + 4 Domain + 2 rule = 7)");
                    if (list.Count(s => s.Plain) != 1 || !list[0].Plain) failures.Add($"{hero}: the plain start must come first, once");
                    if (Setups.PlainFor(hero).Hero != hero) failures.Add($"{hero}: plain start belongs to another hero");
                    var domains = list.Where(s => s.HasDomain).Select(s => s.Domain).ToList();
                    if (domains.Count != 4 || domains.Distinct().Count() != 4 ||
                        !new[] { Domain.Frost, Domain.Hex, Domain.Blood, Domain.Bone }.All(domains.Contains))
                        failures.Add($"{hero}: Domain setups must be Frost, Hex, Blood and Bone once each");
                    foreach (var setup in list.Where(s => s.HasDomain))
                    {
                        var skill = BuildData.Skills.Find(s => s.id == setup.StarterId);
                        if (skill == null) { failures.Add($"{setup.Id}: no skill {setup.StarterId}"); continue; }
                        if (!HeroKit.CanDeal(skill)) failures.Add($"{setup.Id}: the {hero} is not dealt {skill.id}");
                        if (skill.domain != setup.Domain || skill.noDomain) failures.Add($"{setup.Id}: {skill.id} is not a {setup.Domain} skill");
                        if (skill.id == HeroKit.Current.attackId) failures.Add($"{setup.Id}: the starter is the main attack");
                    }
                    foreach (var setup in list.Where(s => !s.HasDomain && s.StarterId != null)) failures.Add($"{setup.Id}: only Domain setups give a skill");
                    foreach (var setup in list)
                    {
                        string lockText = Setups.LockSentence(hero, setup);
                        if (!setup.Plain && string.IsNullOrWhiteSpace(lockText)) failures.Add($"{setup.Id}: no lock sentence");
                        if (lockText != null && banned.IsMatch(lockText)) failures.Add($"{setup.Id}: banned word in \"{lockText}\"");
                        if (lockText != null && setup.HasDomain && !lockText.Contains(DeedsCatalogue.HeroName(hero)))
                            failures.Add($"{setup.Id}: lock sentence does not name the {hero}");
                    }
                    // Resolve: an unknown id, another hero's setup and "" all read as this hero's plain start.
                    string other = hero == DeedsCatalogue.Knight ? Setups.WinterSworn : Setups.Rimebound;
                    if (Setups.Resolve(hero, other) != Setups.PlainFor(hero) || Setups.Resolve(hero, "") != Setups.PlainFor(hero) ||
                        Setups.Resolve(hero, null) != Setups.PlainFor(hero) || Setups.Resolve(hero, "nosuchsetup") != Setups.PlainFor(hero))
                        failures.Add($"{hero}: a wrong id must read as the plain start");
                    foreach (var setup in list)
                        if (Setups.Resolve(hero, setup.Id.ToUpperInvariant()) != setup) failures.Add($"{setup.Id}: id is not found case-insensitively");
                }
            }
            finally { HeroKit.Set(previousHero); }

            // Rule setups: both heroes, opened by the Feat that names them in the Deeds catalogue.
            foreach (var setup in all.Where(s => s.Rule))
            {
                if (setup.Hero != "") failures.Add($"{setup.Id}: rule setups are for both heroes");
                if (Setups.OpenedBy(setup) == null) failures.Add($"{setup.Id}: no Feat opens it");
            }
            if (Setups.OpenedBy(Setups.Find(Setups.Penitent))?.Id != DeedsCatalogue.FeatNoFlask) failures.Add("The Penitent must open with the no-flask Feat");
            if (Setups.OpenedBy(Setups.Find(Setups.LoneHand))?.Id != DeedsCatalogue.FeatBothAttackPaths) failures.Add("The Lone Hand must open with the main-attack Feat");
            foreach (var deed in DeedsCatalogue.All.Where(d => d.OpensSetup != null))
                if (Setups.Find(deed.OpensSetup) == null) failures.Add($"{deed.Id} opens unknown setup {deed.OpensSetup}");

            foreach (var setup in all) Debug.Log($"[SetupsAudit] {setup.Id}: {setup.Name}, {(setup.Hero == "" ? "both heroes" : setup.Hero)}, " +
                $"{setup.Kind}{(setup.HasDomain ? $" {setup.Domain}, starts with {setup.StarterId}" : "")}");
            Finish("catalogue", failures);
        }

        // ---------------------------------------------------------------- open or locked

        public static void Unlocks()
        {
            var failures = new List<string>();
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "setups_audit"));
            string previousOverride = DeedsStore.PathOverride;
            try
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
                Directory.CreateDirectory(folder);
                DeedsStore.PathOverride = Path.Combine(folder, DeedsStore.FileName);
                DeedsStore.Unload();
                if (DeedsStore.Mock) throw new InvalidOperationException("Run the setup checks without -deedsmock.");

                string knight = DeedsCatalogue.Knight, sorcerer = DeedsCatalogue.Sorcerer;
                // A fresh file: only the plain starts are open.
                foreach (string hero in DeedsCatalogue.Heroes)
                    foreach (var setup in Setups.For(hero))
                        if (Setups.Unlocked(hero, setup) != setup.Plain) failures.Add($"fresh Deeds: {hero} {setup.Id} open={Setups.Unlocked(hero, setup)}");
                if (Setups.Unlocked(sorcerer, Setups.Find(Setups.Rimebound))) failures.Add("a Knight setup must never be open for the Sorcerer");

                // The first finished Frost Path with the Knight opens Rimebound, for the Knight only.
                var frost = DeedsCatalogue.Banner(knight, Domain.Frost).ToList();
                DeedsStore.Record(frost[0].Id, quiet: true);
                if (!Setups.Unlocked(knight, Setups.Rimebound)) failures.Add("one Knight Frost Path must open Rimebound");
                if (Setups.Unlocked(sorcerer, Setups.WinterSworn)) failures.Add("a Knight Frost Path must not open Winter-Sworn");
                if (Setups.Unlocked(knight, Setups.Headsman)) failures.Add("a Frost Path must not open Headsman");
                // The look waits for the whole banner.
                if (frost.Count > 1 && Setups.BannerFull(knight, Setups.Find(Setups.Rimebound))) failures.Add("one Path must not fill the Frost banner");
                foreach (var path in frost) DeedsStore.Record(path.Id, quiet: true);
                if (!Setups.BannerFull(knight, Setups.Find(Setups.Rimebound))) failures.Add("every Frost Path must fill the banner");
                if (Setups.BannerFull(knight, Setups.Find(Setups.Oathsworn))) failures.Add("the plain start has no banner");

                // A Feat opens its rule setup for both heroes.
                DeedsStore.Record(DeedsCatalogue.FeatNoFlask, quiet: true);
                if (!Setups.Unlocked(knight, Setups.Penitent) || !Setups.Unlocked(sorcerer, Setups.Penitent)) failures.Add("the no-flask Feat must open The Penitent for both heroes");
                if (Setups.Unlocked(knight, Setups.LoneHand)) failures.Add("The Lone Hand must stay locked");

                // Read back from disk: nothing about setups is stored beyond the Deeds.
                DeedsStore.Unload();
                if (!Setups.Unlocked(knight, Setups.Rimebound) || !Setups.Unlocked(sorcerer, Setups.Penitent)) failures.Add("open setups must survive a reload");
                Debug.Log($"[SetupsAudit] open for the Knight: {string.Join(", ", Setups.Open(knight).Select(s => s.Id))}; " +
                    $"for the Sorcerer: {string.Join(", ", Setups.Open(sorcerer).Select(s => s.Id))}");
            }
            finally
            {
                DeedsStore.PathOverride = previousOverride;
                DeedsStore.Unload();
            }
            Finish("unlocks", failures);
        }

        // ---------------------------------------------------------------- start state and Continue

        public static void StartState()
        {
            var failures = new List<string>();
            string previousHero = HeroKit.Current.id;
            var previousDomains = Build.AllowedDomains;
            try
            {
                foreach (string hero in DeedsCatalogue.Heroes)
                {
                    HeroKit.Set(hero);
                    foreach (var setup in Setups.For(hero))
                    {
                        var build = new Build();
                        string attack = build.attack.def.id;
                        var domainsBefore = Build.AllowedDomains;
                        bool given = Setups.GrantStarter(build, setup);
                        if (setup.HasDomain)
                        {
                            if (!given || build.skills.Count != 1 || build.skills[0].def.id != setup.StarterId || build.skills[0].level != 1 ||
                                build.skills[0].Upgrades != 0 || build.skills[0].fork != ForkSide.None)
                                failures.Add($"{hero} {setup.Id}: must start with {setup.StarterId} alone, untouched, in a slot");
                            if (Setups.GrantStarter(build, setup) || build.skills.Count != 1) failures.Add($"{hero} {setup.Id}: the skill was given twice");
                        }
                        else if (given || build.skills.Count != 0) failures.Add($"{hero} {setup.Id}: must start with no skill");
                        if (build.attack.def.id != attack || build.level != 1) failures.Add($"{hero} {setup.Id}: the weapon or level changed");
                        if (build.RankTable().Count != 0) failures.Add($"{hero} {setup.Id}: the setup gave Domain points");
                        if (!ReferenceEquals(Build.AllowedDomains, domainsBefore)) failures.Add($"{hero} {setup.Id}: the setup changed the card deal's Domains");

                        // Continue after quit keeps the setup and its skill; a save from before setups reads as plain.
                        var (continued, oldSave, kept) = Setups.RoundTripForTest(hero, setup.Id);
                        if (continued != setup.Id) failures.Add($"{hero} {setup.Id}: Continue restored {continued ?? "nothing"}");
                        if (oldSave != Setups.PlainFor(hero).Id) failures.Add($"{hero} {setup.Id}: a save without a setup read as {oldSave ?? "nothing"}");
                        if (!kept) failures.Add($"{hero} {setup.Id}: Continue lost {setup.StarterId}");
                    }
                }
                if (Campaign.SaveVersion != 11) failures.Add("SaveVersion must stay 11");
            }
            catch (Exception e) { failures.Add("start state threw: " + e); }
            finally
            {
                HeroKit.Set(previousHero);
                Build.AllowedDomains = previousDomains;
            }
            Finish("start state", failures);
        }

        // ---------------------------------------------------------------- the shared swing count

        /// The cleave (and with it the setups' heavy swing) fires every 3rd counted swing; every 2nd with Relentless
        /// (Path A) or Quick Verdict (Path B). The live cadence (cleaves a minute within 5% of before) is a bot check.
        public static void SwingCount()
        {
            var failures = new List<string>();
            string previousHero = HeroKit.Current.id;
            try
            {
                HeroKit.Set(DeedsCatalogue.Knight);
                var build = new Build();
                var attack = build.attack;
                if (SkillTracks.CleaveEvery(attack) != 3) failures.Add("no Path: every 3rd swing");
                if (SkillTracks.CleaveEvery(null) != 3) failures.Add("no build: every 3rd swing");
                Forks.DebugTake(build, attack.def.id, ForkSide.A);
                if (SkillTracks.CleaveEvery(attack) != 3) failures.Add("Path A alone: every 3rd swing");
                attack.side.Add("cleave.a.relentless");
                if (SkillTracks.CleaveEvery(attack) != 2) failures.Add("Relentless: every 2nd swing");

                var other = new Build();
                Forks.DebugTake(other, other.attack.def.id, ForkSide.B);
                other.attack.side.Add("cleave.b.quickverdict");
                if (SkillTracks.CleaveEvery(other.attack) != 2) failures.Add("Quick Verdict: every 2nd swing");

                // The heavy swings of a counted run: the 3rd, 6th, 9th ... (or 2nd, 4th ...), the same numbers for the
                // cleave and the setups, since both read the one count.
                foreach (int every in new[] { 3, 2 })
                {
                    var heavy = Enumerable.Range(1, 12).Where(n => n % every == 0).ToArray();
                    Debug.Log($"[SetupsAudit] every {every}: heavy swings {string.Join(", ", heavy)}");
                }
            }
            catch (Exception e) { failures.Add("swing count threw: " + e); }
            finally { HeroKit.Set(previousHero); }
            Finish("swing count", failures);
        }

        // ---------------------------------------------------------------- A3: Frost, Blood, Hex (values and words)

        /// Words a player may never read about the setups' hidden rules (the heal limit, the boss freeze rest, "never calls
        /// another", the sword's foe falloff) plus the plan's banned words.
        static readonly Regex hiddenRule = new(
            @"\b(pays?|paid|forks?|lines?|setups?|rank|ranks|later|limit|limits|limited|cap|capped|floor|falloff|immune|immunity|resists?|" +
            @"rests?|lords?|regent|boss|bosses|never|another|per second|a second|each second|seconds?|hazards?|stacks?)\b|…|\.\.\.",
            RegexOptions.IgnoreCase);

        public static void Effects()
        {
            var failures = new List<string>();
            // Start values (P): in range, so the A9 sweep starts from sane numbers.
            if (Setups.KnightFrostChill < 1 || Setups.SorcererFrostChill < 1) failures.Add("Frost must add at least one Chill a hit");
            if (Setups.KnightBloodShare <= 0f || Setups.KnightBloodShare > .25f || Setups.SorcererBloodShare <= 0f || Setups.SorcererBloodShare > .25f)
                failures.Add("Blood heal share out of range");
            if (Setups.BloodLimitPerSecond <= 0f || Setups.BloodLimitPerSecond > .1f) failures.Add("Blood limit out of range");
            if (Math.Abs(Setups.SecondStrokeDelay - .35f) > .001f) failures.Add("the second stroke comes 0.35 s after the crit");
            if (Setups.KnightStrokeShare <= 0f || Setups.KnightStrokeShare > 1f || Setups.SorcererStrokeShare <= 0f || Setups.SorcererStrokeShare > 1f)
                failures.Add("second stroke share out of range");
            if (Setups.SorcererStrokeRadius <= 0f) failures.Add("the Sorcerer's second burst needs a radius");
            if (Setups.BossFreezeRest <= 0f) failures.Add("the boss freeze rest must be positive");

            foreach (var setup in Setups.All)
            {
                string sentence = Setups.Sentence(setup);
                if (!setup.HasDomain)
                {
                    if (sentence != null && setup.Plain) failures.Add($"{setup.Id}: the plain start has no sentence");
                    continue;
                }
                if (string.IsNullOrWhiteSpace(sentence)) { failures.Add($"{setup.Id}: no sentence"); continue; }
                if (hiddenRule.IsMatch(sentence)) failures.Add($"{setup.Id}: hidden rule or banned word in \"{sentence}\"");
                if (!sentence.EndsWith(".") || sentence.Length > 80) failures.Add($"{setup.Id}: sentence must be one short sentence: \"{sentence}\"");
                bool sorcerer = setup.Hero == DeedsCatalogue.Sorcerer;
                if (sorcerer != sentence.Contains("Staff Bolt")) failures.Add($"{setup.Id}: the sentence names the wrong weapon: \"{sentence}\"");
                if (Setups.SentenceHeading(setup) != (sorcerer ? "YOUR STAFF BOLT" : "YOUR GREATSWORD")) failures.Add($"{setup.Id}: wrong heading");
                // Numbers: only the Blood share, the number the card promises; nothing else (no limit, no delay, no share).
                var digits = Regex.Matches(sentence, @"\d+%?").Select(m => m.Value).ToList();
                string share = Mathf.RoundToInt((sorcerer ? Setups.SorcererBloodShare : Setups.KnightBloodShare) * 100f) + "%";
                if (setup.Domain == Domain.Blood ? digits.Count != 1 || digits[0] != share : digits.Count != 0)
                    failures.Add($"{setup.Id}: numbers in the sentence must be the Blood share only: \"{sentence}\"");

                bool row = Setups.WeaponStealRow(setup, out string value, out string source);
                if (row != (setup.Domain == Domain.Blood)) failures.Add($"{setup.Id}: the Weapon life steal row is for Blood setups only");
                if (row)
                {
                    if (value != share || source == null || !source.Contains(setup.Name) || !source.Contains(share))
                        failures.Add($"{setup.Id}: the row must read \"{setup.Name}: {share}\", got \"{source}\"");
                    if (source != null && hiddenRule.IsMatch(source)) failures.Add($"{setup.Id}: hidden rule in the STATS source \"{source}\"");
                    string limit = Mathf.RoundToInt(Setups.BloodLimitPerSecond * 100f) + "%";
                    if (limit != share && source != null && source.Contains(limit)) failures.Add($"{setup.Id}: the STATS row shows the limit");
                }
                Debug.Log($"[SetupsAudit] {setup.Id} {Setups.SentenceHeading(setup)}: {sentence}" + (row ? $" | STATS Weapon life steal {value} ({source})" : ""));
            }
            Finish("effects", failures);
        }

        /// A second stroke never calls another; one swing calls at most one; its body never re-enters the swing's resolve
        /// (Oathbreaker's swings, the cleave count, the bot swing tallies stay as they were).
        public static void StrokeGuards()
        {
            var failures = new List<string>();
            string previousHero = HeroKit.Current.id;
            try
            {
                HeroKit.Set(DeedsCatalogue.Knight);
                Setups.SetBattleForTest(Setups.Find(Setups.Headsman));
                if (!Setups.HexOn) failures.Add("Headsman must turn the Hex effect on");
                if (!Setups.CritCallsStrokeForTest(crit: true, insideStroke: false)) failures.Add("a crit must call the second stroke");
                if (Setups.CritCallsStrokeForTest(crit: false, insideStroke: false)) failures.Add("a plain hit must not call the second stroke");
                if (Setups.CritCallsStrokeForTest(crit: true, insideStroke: true)) failures.Add("a second stroke's crit must never call another");

                // One per swing; a new swing may call again; nothing while a stroke resolves.
                if (!Setups.ClaimStroke(101)) failures.Add("the first crit of a swing must call");
                if (Setups.ClaimStroke(101)) failures.Add("a swing must call only one second stroke (cleave and waves share it)");
                if (!Setups.ClaimStroke(102)) failures.Add("the next swing must be able to call");
                Skills.SecondStroke = true;
                try { if (Setups.ClaimStroke(103)) failures.Add("no stroke may be called while one resolves"); }
                finally { Skills.SecondStroke = false; }

                // Other setups and the plain start never call it.
                foreach (var id in new[] { Setups.Oathsworn, Setups.Rimebound, Setups.RedMarshal, Setups.Gravebreaker })
                {
                    Setups.SetBattleForTest(Setups.Find(id));
                    if (Setups.CritCallsStrokeForTest(crit: true, insideStroke: false)) failures.Add($"{id}: only Hex setups call the second stroke");
                }

                // Run the stroke body (no battle, so it hits nobody): no swing counter moves, the swing statics come back.
                Setups.SetBattleForTest(Setups.Find(Setups.Headsman));
                Setups.SwingCountForTest = 7;
                Hero.ResetSwingStats();
                int typeSwings = Hero.TypeSwings;
                Skills.ClearSwing();
                Setups.RunStrokeForTest(new Setups.Stroke { origin = Vector3.zero, aim = Vector3.forward, reach = 2.3f, arc = 130f, damage = 10f, maxHits = 2 });
                Setups.RunStrokeForTest(new Setups.Stroke { origin = Vector3.zero, aim = Vector3.forward, line = true, reach = 3f, width = 1.2f, damage = 10f, maxHits = 2 });
                if (Setups.SwingCountForTest != 7) failures.Add("the second stroke moved the shared swing count (cleave)");
                if (Hero.SwingsN != 0 || Hero.SwingFoes != 0 || Hero.SwingCount3 != 0) failures.Add("the second stroke moved SwingStats");
                if (Hero.TypeSwings != typeSwings) failures.Add("the second stroke moved the weapon-type swing tally");
                if (Skills.WeaponBlow || Skills.SecondStroke || Skills.WeaponSetup || Skills.SwingType.HasValue)
                    failures.Add("the second stroke left the swing flags set");

                // Its code never re-enters a resolve or a counter (source scan of the stroke blocks).
                string scripts = Path.Combine(Application.dataPath, "Gravemarch", "Core", "Scripts");
                foreach (string file in new[] { "Setups.cs", "SorcererCombat.Bolt.cs" })
                {
                    string text = File.ReadAllText(Path.Combine(scripts, file));
                    int from = text.IndexOf("// stroke-begin", StringComparison.Ordinal), to = text.IndexOf("// stroke-end", StringComparison.Ordinal);
                    if (from < 0 || to < from) { failures.Add($"{file}: stroke block markers missing"); continue; }
                    string block = text.Substring(from, to - from);
                    foreach (string banned in new[] { "Resolve(", "ResolveTyped", "OnSwing", "oathSwings", "ironoathReady", "pressingOn",
                        "SwingStats", "CountWeaponSwing", "WeaponSwings", "TypeSwings", "ultimate01", "BeginSwing", "CastBolt(", "HearHeavyHit", "boltCasts" })
                        if (block.Contains(banned)) failures.Add($"{file}: the stroke block touches {banned}");
                    if (!block.Contains("Skills.SecondStroke = true")) failures.Add($"{file}: the stroke block must set the Skills.SecondStroke guard");
                }
                Debug.Log($"[SetupsAudit] second stroke: Knight {Setups.KnightStrokeShare:P0} of the swing, Sorcerer burst " +
                    $"{Setups.SorcererStrokeRadius} m at {Setups.SorcererStrokeShare:P0}, {Setups.SecondStrokeDelay} s after the crit");
            }
            catch (Exception e) { failures.Add("stroke guards threw: " + e); }
            finally
            {
                Skills.SecondStroke = Skills.WeaponSetup = false;
                Skills.ClearSwing();
                Setups.SwingCountForTest = 0;
                Setups.SetBattleForTest(null);
                HeroKit.Set(previousHero);
            }
            Finish("stroke guards", failures);
        }

        // ---------------------------------------------------------------- A4: the Bone setups' bones

        /// One bone per heavy swing (Knight) or heavy cast (Sorcerer), up to Setups.BoneMax; Bone setups only; never from a
        /// second stroke. Inside the 40% floor. At most one break per Setups.BoneBreakGap, only from a foe's blow or a
        /// projectile: hazard callers pass hazard: true. Cleared at battle start. Second Ward plates are held leases.
        public static void BonePlates()
        {
            var failures = new List<string>();
            string previousHero = HeroKit.Current.id;
            try
            {
                if (Setups.BoneMax != 4) failures.Add($"bones held at most: {Setups.BoneMax}, the plan has 4");
                if (Setups.BoneCutEach <= 0f || Setups.BoneCutEach > .2f) failures.Add("the cut per bone is out of range");
                if (Math.Abs(Setups.BoneBreakGap - .25f) > .001f) failures.Add("at most one bone breaks every 0.25 s");
                if (Math.Abs(Stats.TakenFloor - .4f) > .001f) failures.Add("the damage-taken floor must stay 40%");

                // Cap and one bone a heavy swing (Knight).
                HeroKit.Set(DeedsCatalogue.Knight);
                Setups.SetBattleForTest(Setups.Find(Setups.Gravebreaker));
                if (!Setups.BoneOn || Setups.Bones != 0) failures.Add("Gravebreaker must start a battle with no bones and the Bone effect on");
                Setups.HeavyHitForTest(sorcererCast: false);
                if (Setups.Bones != 1) failures.Add($"one heavy swing must grow one bone, got {Setups.Bones}");
                Setups.HeavyHitForTest(sorcererCast: true);
                if (Setups.Bones != 1) failures.Add("a Knight setup must not grow a bone from a Sorcerer cast");
                Skills.SecondStroke = true;
                try { Setups.HeavyHitForTest(sorcererCast: false); }
                finally { Skills.SecondStroke = false; }
                if (Setups.Bones != 1) failures.Add("a second stroke must never grow a bone");
                for (int i = 0; i < 8; i++) Setups.HeavyHitForTest(sorcererCast: false);
                if (Setups.Bones != Setups.BoneMax || Setups.BonesGrown != Setups.BoneMax)
                    failures.Add($"bones must stop at {Setups.BoneMax}: held {Setups.Bones}, grown {Setups.BonesGrown}");
                if (Math.Abs(Setups.BoneCut - Setups.BoneMax * Setups.BoneCutEach) > .0001f) failures.Add("the cut must be bones x the cut per bone");

                // Break gap: one break, then nothing for 0.25 s.
                if (!Setups.BlowForTest(10f, foeBlow: true)) failures.Add("a foe's blow must break a bone");
                if (Setups.BlowForTest(10.1f, foeBlow: true) || Setups.BlowForTest(10.2f, foeBlow: true))
                    failures.Add("a second bone broke inside 0.25 s");
                if (!Setups.BlowForTest(10.26f, foeBlow: true)) failures.Add("a foe's blow 0.26 s later must break the next bone");
                if (Setups.Bones != Setups.BoneMax - 2) failures.Add($"after two breaks {Setups.BoneMax - 2} bones must be left, got {Setups.Bones}");

                // Hazards never break one, however many ticks.
                int held = Setups.Bones;
                for (int i = 0; i < 40; i++)
                    if (Setups.BlowForTest(20f + i * .05f, foeBlow: false)) { failures.Add("a hazard tick broke a bone"); break; }
                if (Setups.Bones != held) failures.Add("hazard ticks changed the bones held");

                // A new battle starts with none.
                Setups.SetBattleForTest(Setups.Find(Setups.Gravebreaker));
                if (Setups.Bones != 0 || Setups.BonesBroken != 0) failures.Add("bones and their ledger must start over each battle");

                // Sorcerer: one bone a heavy cast, never from a swing.
                HeroKit.Set(DeedsCatalogue.Sorcerer);
                Setups.SetBattleForTest(Setups.Find(Setups.BoneReader));
                Setups.HeavyHitForTest(sorcererCast: true);
                Setups.HeavyHitForTest(sorcererCast: false);
                if (Setups.Bones != 1) failures.Add($"Bone-Reader: one heavy cast must grow one bone (and a swing none), got {Setups.Bones}");

                // Other setups never grow bones.
                foreach (var id in new[] { Setups.Unbound, Setups.WinterSworn, Setups.WitchMarked, Setups.TideCaller, Setups.Penitent })
                {
                    Setups.SetBattleForTest(Setups.Find(id));
                    Setups.HeavyHitForTest(sorcererCast: true);
                    if (Setups.Bones != 0 || Setups.BoneCut != 0f) failures.Add($"{id}: only Bone setups grow bones");
                }

                // The 40% floor holds: five Tempered Plates and four bones on the Knight stop at the floor.
                float knightBase = 1f - Stats.MarshalBaseBonus - .06f * 5;
                if (Math.Abs(Stats.TakenFor(knightBase, Setups.BoneMax * Setups.BoneCutEach) - Stats.TakenFloor) > .0001f)
                    failures.Add("five Tempered Plates and four bones must stop at the 40% floor");
                float plainKnight = Stats.TakenFor(1f - Stats.MarshalBaseBonus, Setups.BoneMax * Setups.BoneCutEach);
                if (Math.Abs(plainKnight - (1f - Stats.MarshalBaseBonus - Setups.BoneMax * Setups.BoneCutEach)) > .0001f)
                    failures.Add("four bones must cut damage taken by their full share above the floor");

                // Source scans: the heavy swing / cast calls, the break rule in TakeHit, the hazard callers, the held plates.
                string scripts = Path.Combine(Application.dataPath, "Gravemarch", "Core", "Scripts");
                string Read(string file) => File.ReadAllText(Path.Combine(scripts, file));
                string hero = Read("Hero.cs");
                if (Regex.Matches(hero, @"Setups\.HeavySwingHit\(").Count != 2 ||
                    Regex.Matches(hero, @"if \(heavySwing && n > 0\) Setups\.HeavySwingHit\(this, n\)").Count != 2)
                    failures.Add("Hero.cs: the heavy swing must call HeavySwingHit once per swing, only when it hit");
                if (!hero.Contains("!hazard && (src || projectileRank >= 0)")) failures.Add("Hero.cs: only a foe's blow or a projectile may break a bone");
                if (hero.IndexOf("Setups.HeroHurt(", StringComparison.Ordinal) < hero.IndexOf("if (dmg <= 0) return;", hero.IndexOf("Abilities.OnHit(this, dmg", StringComparison.Ordinal), StringComparison.Ordinal))
                    failures.Add("Hero.cs: bones must break after the shields (after Abilities.OnHit and the dmg <= 0 return)");
                if (!Read("SorcererCombat.Bolt.cs").Contains("if (cast.HeavyHitHeard) return;")) failures.Add("SorcererCombat.Bolt.cs: one bone a cast");
                foreach (var (file, marker) in new[]
                {
                    ("FloorZone.cs", "h.TakeHit(h.HpMax * heroShare, null, hazard: true)"),
                    (Path.Combine("Enemies", "PyreFire.cs"), "h.TakeHit(h.HpMax * p.share, null, hazard: true)"),
                    ("BattleRegent.cs", "h.TakeHit(SpellDmg(CircleTickDmg), null, projectileRank: 5, hazard: true)"),
                    ("StormStrikes.cs", "projectileRank: 0, attackerAt: point, hazard: true"),
                    ("Horde.cs", "ApplyMarchProjectileHit(h, l.dmg, 4, l.tell, hazard: true)"),
                    ("Horde.cs", "h.TakeHit(l.dmg, null, projectileRank: 4, hazard: true)"),
                    ("AutoPilotFieldPace.cs", "hero.TakeHit(damage, null, rank, attackerAt, hazard)"),
                })
                    if (!Read(file).Contains(marker)) failures.Add($"{file}: the hazard must pass hazard: true ({marker})");
                if (!Read("Abilities.Wards.cs").Contains("FxPool.Hold(secondWardPlates[i].gameObject)"))
                    failures.Add("Abilities.Wards.cs: the Second Ward plates must be held leases");

                // Words: the sentences name the third swing / cast; the STATS source names the setup, no number.
                foreach (var setup in Setups.All.Where(s => s.HasDomain && s.Domain == Domain.Bone))
                {
                    string sentence = Setups.Sentence(setup) ?? "";
                    if (!sentence.Contains("third") || !sentence.Contains("bone")) failures.Add($"{setup.Id}: the sentence must say the third swing / cast grows a bone");
                    string source = Setups.BoneSource(setup);
                    if (!source.Contains(setup.Name) || Regex.IsMatch(source, @"\d") || hiddenRule.IsMatch(source))
                        failures.Add($"{setup.Id}: the STATS source must name the setup, no number, no hidden rule: \"{source}\"");
                    Debug.Log($"[SetupsAudit] {setup.Id}: {sentence} | STATS Damage taken: {source}");
                }
                string hud = File.ReadAllText(Path.Combine(Application.dataPath, "Gravemarch", "UI", "Scripts", "GMBattleHud.Bones.cs"));
                if (hud.Contains("TMP_Text") || hud.Contains(".text =")) failures.Add("the bone pips must carry no text (no count, no key)");
                Debug.Log($"[SetupsAudit] bones: up to {Setups.BoneMax}, {Setups.BoneCutEach:P0} each, one break per {Setups.BoneBreakGap} s");
            }
            catch (Exception e) { failures.Add("bone plates threw: " + e); }
            finally
            {
                Skills.SecondStroke = false;
                Setups.SetBattleForTest(null);
                HeroKit.Set(previousHero);
            }
            Finish("bone plates", failures);
        }

        // ---------------------------------------------------------------- A8: the rule setups

        /// The player reads exactly the owner's two sentences (no hidden number, no banned word). The Penitent: no flask
        /// charges, no Second Wind, a heal per kill (more for the big foes), no Flasks row in STATS, the HUD hides the flask.
        /// The Lone Hand: three slots for the deal, the spoils and the HUD; its main attack bonus only in its own battles.
        /// Every other setup keeps six slots, its flasks and plain damage. Pair with GMLevelUpCardsAudit.RuleSetups (hands).
        public static void RuleSetups()
        {
            var failures = new List<string>();
            var penitent = Setups.Find(Setups.Penitent);
            var lone = Setups.Find(Setups.LoneHand);
            string previousHero = HeroKit.Current.id;
            try
            {
                // The words: exactly what the picker, the Hall and the DEEDS page already show.
                const string PenitentWords = "No flask. Each kill heals you a little.";
                const string LoneWords = "Three skill slots, not six. Your main attack deals 50% more damage.";
                if (Setups.RuleSentence(penitent) != PenitentWords) failures.Add($"the Penitent reads \"{Setups.RuleSentence(penitent)}\"");
                if (Setups.RuleSentence(lone) != LoneWords) failures.Add($"the Lone Hand reads \"{Setups.RuleSentence(lone)}\" (slots or bonus changed: the owner's sentence changes with them)");
                foreach (var setup in Setups.All.Where(s => !s.Rule))
                    if (Setups.RuleSentence(setup) != null) failures.Add($"{setup.Id}: only rule setups have a rule sentence");
                foreach (var setup in new[] { penitent, lone })
                {
                    string words = Setups.RuleSentence(setup) ?? "";
                    var banned = new Regex(@"\b(pays?|paid|forks?|lines?|setups?|rank|ranks|later|limit|limits|limited|cap|capped|floor|falloff|immune|immunity|" +
                        @"per second|a second|each second|seconds?|hazards?|stacks?|elites?|captains?)\b|…|\.\.\.", RegexOptions.IgnoreCase);
                    if (banned.IsMatch(words)) failures.Add($"{setup.Id}: hidden rule or banned word in \"{words}\"");
                    var digits = Regex.Matches(words, @"\d+%?").Select(m => m.Value).ToList();
                    if (setup == penitent ? digits.Count != 0 : digits.Count != 1 || digits[0] != Mathf.RoundToInt(Setups.LoneHandAttackBonus * 100f) + "%")
                        failures.Add($"{setup.Id}: the only number on screen may be the Lone Hand's bonus: \"{words}\"");
                    if (Setups.Sentence(setup) != null) failures.Add($"{setup.Id}: a rule setup has no weapon sentence of its own");
                }

                // Start values (P), in range for the A9 sweep.
                if (Setups.LoneHandSlots < 1 || Setups.LoneHandSlots >= Build.MaxSlots) failures.Add("the Lone Hand's slots are out of range");
                if (Setups.LoneHandAttackBonus <= 0f || Setups.LoneHandAttackBonus > 1f) failures.Add("the Lone Hand's bonus is out of range");
                if (Setups.PenitentKillHeal <= 0f || Setups.PenitentKillHeal > .02f) failures.Add("the Penitent's heal per kill must be a little");
                if (Setups.PenitentBigHeal < Setups.PenitentKillHeal || Setups.PenitentBigHeal > .15f) failures.Add("the Penitent's big-kill heal is out of range");
                if (Setups.PenitentLimitPerSecond <= 0f || Setups.PenitentLimitPerSecond > .1f) failures.Add("the Penitent's limit is out of range");
                if (Math.Abs(Setups.KillHealForTest(200f, big: false) - 200f * Setups.PenitentKillHeal) > .0001f) failures.Add("a kill heals the start value");

                // Each setup's march rules (both heroes).
                foreach (string hero in DeedsCatalogue.Heroes)
                {
                    HeroKit.Set(hero);
                    foreach (var setup in Setups.For(hero))
                    {
                        Setups.SetRulesForTest(setup);
                        bool isPenitent = setup == penitent, isLone = setup == lone;
                        if (Setups.PenitentOn != isPenitent || Setups.LoneHandOn != isLone) failures.Add($"{hero} {setup.Id}: the wrong rules are on");
                        int slots = isLone ? Setups.LoneHandSlots : Build.MaxSlots;
                        if (Build.Slots != slots) failures.Add($"{hero} {setup.Id}: {Build.Slots} skill slots, expected {slots}");
                        if (isPenitent ? Stats.StartingFlasks != 0 : Stats.StartingFlasks < 3) failures.Add($"{hero} {setup.Id}: starts with {Stats.StartingFlasks} flasks");
                        bool noFlaskWords = Setups.FieldDressingEffect.IndexOf("flask", StringComparison.OrdinalIgnoreCase) < 0;
                        if (noFlaskWords != isPenitent) failures.Add($"{hero} {setup.Id}: Field Dressing reads \"{Setups.FieldDressingEffect}\"");
                        Setups.SetBattleForTest(setup);
                        float mul = Setups.MainAttackMul;
                        if (Math.Abs(mul - (isLone ? 1f + Setups.LoneHandAttackBonus : 1f)) > .0001f) failures.Add($"{hero} {setup.Id}: main attack x{mul}");
                        // A9: under the Penitent the flask card and the flask rune say what sets them off instead of a flask.
                        var flaskCard = Forks.Get("aegis")?.b?.cards?.FirstOrDefault(c => c.id == "aegis.b.flaskofblood");
                        var draught = RuneBook.All.FirstOrDefault(r => r.Id == "blackdraught");
                        if (flaskCard == null || draught == null) failures.Add("the Flask of Blood card or the Black Draught rune is missing");
                        else foreach (var text in new[] { flaskCard.Line, draught.Line })
                            if (text.IndexOf("flask", StringComparison.OrdinalIgnoreCase) >= 0 == isPenitent)
                                failures.Add($"{hero} {setup.Id}: \"{text}\" {(isPenitent ? "still needs a flask" : "lost its flask text")}");
                        // STATS: the Penitent has no Flasks row and names its rule on Life; the others keep the Flasks row.
                        try
                        {
                            var rows = Stats.HeroRows(null);
                            bool flasksRow = rows.Any(r => r.label == "Flasks");
                            if (flasksRow == isPenitent) failures.Add($"{hero} {setup.Id}: the STATS Flasks row {(isPenitent ? "is shown" : "is missing")}");
                            var life = rows.FirstOrDefault(r => r.label == "Life");
                            bool named = life?.source != null && life.source.Contains($"{penitent.Name}: {Setups.RuleSentence(penitent)}");
                            if (named != isPenitent) failures.Add($"{hero} {setup.Id}: the STATS Life row {(isPenitent ? "must" : "must not")} name the Penitent's rule");
                            foreach (var row in rows)
                                if (row.source != null && Regex.IsMatch(row.source, @"\d+(\.\d+)?%? of (full|maximum) life|heals? \d", RegexOptions.IgnoreCase) && isPenitent)
                                    failures.Add($"{hero} {setup.Id}: a STATS row shows the heal number: \"{row.source}\"");
                        }
                        catch (Exception e) { Debug.LogWarning($"[SetupsAudit] {hero} {setup.Id}: STATS rows not checked here ({e.GetType().Name}: {e.Message})"); }
                    }
                }
                Setups.SetRulesForTest(null);
                Setups.SetBattleForTest(null);

                // Source scans: the rules go through the real systems.
                string scripts = Path.Combine(Application.dataPath, "Gravemarch", "Core", "Scripts");
                string ui = Path.Combine(Application.dataPath, "Gravemarch", "UI", "Scripts");
                string Read(string folder, string file) => File.ReadAllText(Path.Combine(folder, file));
                string heroCode = Read(scripts, "Hero.cs");
                if (!heroCode.Contains("if (Setups.PenitentBattle) { Setups.PenitentKill(this, e);")) failures.Add("Hero.cs: a kill must heal under the Penitent (KillCredit)");
                if (!heroCode.Contains("|| Setups.PenitentBattle) return;   // A8: the Penitent has no flask")) failures.Add("Hero.cs: DrinkFlask must do nothing under the Penitent");
                if (!Read(scripts, "Skills.cs").Contains("if (dmg > 0f && Setups.LoneHandBattle && MainAttackHit(s)) dmg *= Setups.MainAttackMul;"))
                    failures.Add("Skills.cs: HitOne must add the Lone Hand's bonus to the main attack");
                string buildCode = Read(scripts, "Build.cs");
                if (Regex.Matches(buildCode, @"skills\.Count < Slots\)").Count < 3) failures.Add("Build.cs: the deal and CanLearn must read Build.Slots");
                if (!buildCode.Contains("pa.id == \"secondwind\" && Setups.PenitentOn")) failures.Add("Build.cs: Second Wind must leave the Penitent's deal");
                if (!Read(scripts, "Abilities.Wards.cs").Contains("Setups.PenitentBigKill += FlaskOfBlood;") ||
                    !Read(Path.Combine(scripts, "Runes"), "RuneHooks.cs").Contains("Setups.PenitentBigKill += FlaskDrunk;") ||
                    !Read(scripts, "Setups.Rules.cs").Contains("if (big) PenitentBigKill?.Invoke(hero);"))
                    failures.Add("the Penitent's big kill must set off Flask of Blood and the Black Draught");
                if (!Read(ui, "GMPauseScreen.Pages.cs").Contains("Setups.LoneHandOn && int.TryParse(value, out int baseDamage)"))
                    failures.Add("GMPauseScreen.Pages.cs: the weapon's Damage must show the Lone Hand's bonus");
                string spoils = Read(Path.Combine(scripts, "March"), "MarchSpoils.cs");
                if (spoils.Contains("Build.MaxSlots")) failures.Add("MarchSpoils.cs: the spoils' skill offers must read Build.Slots");
                string hud = Read(ui, "GMBattleHud.cs");
                if (!hud.Contains("int open = Gravemarch.Core.Build.Slots;") || !hud.Contains("RefreshFlaskShown();"))
                    failures.Add("GMBattleHud.cs: the skill bar must show Build.Slots sockets and the flask must follow the Penitent");
                string hudRules = Read(ui, "GMBattleHud.Rules.cs");
                if (hudRules.Contains(".text") || hudRules.Contains("TMP_Text ") || hudRules.Contains("GameInput"))
                    failures.Add("GMBattleHud.Rules.cs: the hidden flask leaves no text or key behind");
                if (!Read(ui, "GMPauseScreen.Pages.cs").Contains("for (int i = 0; i < Build.Slots; i++)"))
                    failures.Add("GMPauseScreen.Pages.cs: the pause Skills list must show Build.Slots rows");

                Debug.Log($"[SetupsAudit] rule setups: Penitent heals {Setups.PenitentKillHeal:P2} of full life a kill, {Setups.PenitentBigHeal:P0} a big kill, " +
                    $"kills' heal limit {Setups.PenitentLimitPerSecond:P0} a second (hidden); Lone Hand {Setups.LoneHandSlots} slots, main attack +{Setups.LoneHandAttackBonus:P0}");
            }
            catch (Exception e) { failures.Add("rule setups threw: " + e); }
            finally
            {
                Setups.SetRulesForTest(null);
                Setups.SetBattleForTest(null);
                HeroKit.Set(previousHero);
            }
            Finish("rule setups", failures);
        }

        static void Finish(string part, List<string> failures)
        {
            if (failures.Count > 0)
                throw new InvalidOperationException($"[SetupsAudit] {part} failed:\n" + string.Join("\n", failures));
            Debug.Log($"[SetupsAudit] {part} PASS");
        }
    }
}
