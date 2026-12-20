using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Gravemarch.Core;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    public static class GMLevelUpCardsAudit
    {
        public static void Run()
        {
            string previousHero = HeroKit.Current.id;
            var previousDomains = Build.AllowedDomains;
            try
            {
                Build.AllowedDomains = new[] { Domain.Frost, Domain.Bone, Domain.Blood, Domain.Hex };
                foreach (string hero in new[] { "sorcerer", "knight" })
                {
                    HeroKit.Set(hero);
                    EdgeCases();
                    // A2: every setup of the hero (plain, four Domain setups, two rule setups) starts its march as
                    // Setups.BeginMarch builds it: the setup's skill in a slot, no points.
                    // A8: the rule setups' rules are played (the Lone Hand's three slots, the Penitent's missing flask).
                    foreach (var setup in Setups.For(hero))
                    {
                        Setups.SetRulesForTest(setup);
                        try { RollHands(hero, setup); }
                        finally { Setups.SetRulesForTest(null); }
                    }
                    RuleEdges(hero);
                    Samples(hero);
                }
            }
            finally
            {
                Setups.SetRulesForTest(null);
                HeroKit.Set(previousHero);
                Build.AllowedDomains = previousDomains;
            }
        }

        /// A8 only: both heroes' rule-setup hands (run with Run too).
        public static void RuleSetups()
        {
            string previousHero = HeroKit.Current.id;
            var previousDomains = Build.AllowedDomains;
            try
            {
                Build.AllowedDomains = new[] { Domain.Frost, Domain.Bone, Domain.Blood, Domain.Hex };
                foreach (string hero in new[] { "sorcerer", "knight" })
                {
                    HeroKit.Set(hero);
                    foreach (var setup in Setups.For(hero).Where(s => s.Rule))
                    {
                        Setups.SetRulesForTest(setup);
                        try { RollHands(hero, setup); }
                        finally { Setups.SetRulesForTest(null); }
                    }
                    RuleEdges(hero);
                }
            }
            finally
            {
                Setups.SetRulesForTest(null);
                HeroKit.Set(previousHero);
                Build.AllowedDomains = previousDomains;
            }
        }

        /// A8: a full Lone Hand build is never offered a new skill and cannot learn one; a plain build with three skills
        /// still is. The Penitent's filler heals without a flask; a plain start's filler keeps the flask half.
        static void RuleEdges(string hero)
        {
            var lone = Setups.Find(Setups.LoneHand);
            var penitent = Setups.Find(Setups.Penitent);
            try
            {
                Setups.SetRulesForTest(lone);
                if (Build.Slots != Setups.LoneHandSlots) throw new InvalidOperationException($"{hero}: the Lone Hand has {Build.Slots} slots, not {Setups.LoneHandSlots}.");
                // Learnable skills of this hero (dealt, not the main attack, in the audit's open Domains).
                var learnable = BuildData.Skills.Where(s => HeroKit.CanDeal(s) && s.id != "cleave" && s.id != "bolt" &&
                    (s.noDomain || Array.IndexOf(Build.AllowedDomains, s.domain) >= 0)).ToList();
                if (learnable.Count <= Setups.LoneHandSlots) throw new InvalidOperationException($"{hero}: too few skills to test the Lone Hand.");
                var build = new Build { level = 5 };
                foreach (var skill in learnable.Take(Setups.LoneHandSlots)) build.Apply(new Offer { kind = CardKind.NewSkill, skill = skill });
                if (build.skills.Count != Setups.LoneHandSlots) throw new InvalidOperationException($"{hero}: could not fill the Lone Hand's {Setups.LoneHandSlots} slots.");
                var extra = learnable[Setups.LoneHandSlots];
                build.Apply(new Offer { kind = CardKind.NewSkill, skill = extra });
                if (build.skills.Count != Setups.LoneHandSlots) throw new InvalidOperationException($"{hero}: the Lone Hand learnt a fourth skill.");
                var rng = new System.Random(808);
                for (int i = 0; i < 200; i++)
                {
                    // A filtered roll with nothing to offer returns the Field Dressing filler (Build.RollOffers17), so only a
                    // new-skill card counts as an offer here.
                    var filtered = build.RollOffers(rng, only: CardKind.NewSkill);
                    if (filtered.Any(o => o.kind == CardKind.NewSkill))
                        throw new InvalidOperationException($"{hero}: the Lone Hand was offered a fourth skill ({string.Join(", ", filtered.Select(o => o.skill?.id))}).");
                    if (filtered.Any(o => o.kind != CardKind.Boon)) throw new InvalidOperationException($"{hero}: a filtered new-skill roll on a full Lone Hand build dealt {filtered[0].kind}.");
                    var hand = build.RollOffers(rng);
                    if (hand.Count != 3 || hand.Any(o => o.kind == CardKind.NewSkill)) throw new InvalidOperationException($"{hero}: bad Lone Hand hand with three skills.");
                }

                Setups.SetRulesForTest(Setups.PlainFor(hero));
                if (Build.Slots != Build.MaxSlots) throw new InvalidOperationException($"{hero}: the plain start must keep {Build.MaxSlots} slots.");
                var plain = new Build { level = 5 };
                foreach (var skill in learnable.Take(Setups.LoneHandSlots + 1)) plain.Apply(new Offer { kind = CardKind.NewSkill, skill = skill });
                if (plain.skills.Count != Setups.LoneHandSlots + 1) throw new InvalidOperationException($"{hero}: a plain build with three skills must still learn a fourth.");
                if (!Setups.FieldDressingEffect.Contains("Flask")) throw new InvalidOperationException("the plain filler lost its flask half");
                if (Stats.StartingFlasks < 3) throw new InvalidOperationException("the plain start must carry its flasks");

                Setups.SetRulesForTest(penitent);
                if (Setups.FieldDressingEffect.IndexOf("flask", StringComparison.OrdinalIgnoreCase) >= 0) throw new InvalidOperationException("the Penitent's filler mentions a flask");
                if (Stats.StartingFlasks != 0) throw new InvalidOperationException($"the Penitent starts with {Stats.StartingFlasks} flasks");
                if (Build.Slots != Build.MaxSlots) throw new InvalidOperationException("the Penitent keeps every slot");
                // Both Field Dressing views read Setups.FieldDressingEffect (no typed flask sentence left in Build.cs).
                string buildCode = File.ReadAllText(Path.Combine(Application.dataPath, "Gravemarch", "Core", "Scripts", "Build.cs"));
                if (buildCode.Contains("half a Flask Charge") || Regex.Matches(buildCode, @"v\.effect = Setups\.FieldDressingEffect;").Count != 2)
                    throw new InvalidOperationException("Build.cs: both Field Dressing cards must read Setups.FieldDressingEffect");
                Debug.Log($"[CardsAudit] {hero} rule edges: Lone Hand {Build.MaxSlots} -> {Setups.LoneHandSlots} slots, no fourth skill; " +
                    $"Penitent filler \"{Setups.FieldDressingEffect}\", {Stats.StartingFlasks} flasks");
            }
            finally { Setups.SetRulesForTest(null); }
        }

        /// 17 Dec: only the Knight card samples (the sword's new cards).
        public static void KnightSamples()
        {
            string previousHero = HeroKit.Current.id;
            try { HeroKit.Set("knight"); Samples("knight"); }
            finally { HeroKit.Set(previousHero); }
        }

        static Build NewBuild(SetupDef setup)
        {
            var build = new Build();
            Setups.GrantStarter(build, setup);
            if (setup.StarterId != null && build.Owned(setup.StarterId) == null)
                throw new InvalidOperationException($"{setup.Id}: the march does not start with {setup.StarterId}.");
            return build;
        }

        static void RollHands(string hero, SetupDef setup)
        {
            const int trials = 1000;
            var rng = new System.Random((hero == "knight" ? 3701 : 3702) * 31 + setup.Id.Sum(c => c));
            int eligible = 0, hits = 0, mostSkills = 0;
            Build build = null;
            for (int i = 0; i < trials; i++)
            {
                int level = 2 + i % 9;
                if (level == 2) build = NewBuild(setup);
                build.level = level;
                // Filtered rolls independently query each legal upgrade kind.
                bool available = upgradeKinds.Any(kind => build.RollOffers(new System.Random(i), only: kind)
                    .Any(o => o.kind == kind && o.skill != null && build.Owned(o.skill.id) != null));
                var hand = build.RollOffers(rng);
                // A2: the "crowd skill by level 5" check is gone (the owner removed that deal rule on 15 Dec).
                // A8: the Lone Hand never holds or is offered a fourth skill; the Penitent is never dealt a flask card (Second
                // Wind, or a Field Dressing with its flask half). Path cards stay as dealt (a Path needs all its cards).
                if (build.skills.Count > Build.Slots)
                    throw new InvalidOperationException($"{setup.Id}: holds {build.skills.Count} skills, the march has {Build.Slots} slots.");
                if (build.skills.Count >= Build.Slots && hand.Any(o => o.kind == CardKind.NewSkill))
                    throw new InvalidOperationException($"{setup.Id}: offered a new skill with every slot full ({build.skills.Count}).");
                if (setup.Id == Setups.Penitent && hand.Any(o => o.kind == CardKind.Passive && o.passive?.id == "secondwind" ||
                    o.kind == CardKind.Boon && o.view?.effect?.IndexOf("flask", StringComparison.OrdinalIgnoreCase) >= 0))
                    throw new InvalidOperationException($"{setup.Id}: dealt a flask card at level {level}.");
                if (setup.StarterId != null && hand.Any(o => o.kind == CardKind.NewSkill && o.skill?.id == setup.StarterId))
                    throw new InvalidOperationException($"{setup.Id}: offered {setup.StarterId} as a new skill while holding it.");
                bool hit = hand.Any(o => upgradeKinds.Contains(o.kind) && o.skill != null && build.Owned(o.skill.id) != null);
                if (available) { eligible++; if (hit) hits++; }
                if (hand.Count != 3 || (!hand.Any(o => o.kind == CardKind.Fork) &&
                    hand.Where(o => o.skill != null).GroupBy(o => o.skill.id).Any(g => g.Count() > 1)))
                    throw new InvalidOperationException($"Illegal {hero} hand at level {level}, trial {i}.");
                // Passives affect live hero state. The audit needs only their ownership count.
                var pick = hand[rng.Next(hand.Count)];
                if (pick.kind == CardKind.Passive) build.passives[pick.passive.id] = build.PassiveCount(pick.passive.id) + 1;
                else build.Apply(pick);
                mostSkills = Math.Max(mostSkills, build.skills.Count);
            }
            Debug.Log($"[CardsAudit] {hero} {setup.Id} levels 2–10: {trials} hands, {hits}/{eligible} eligible hands with an upgrade ({100.0 * hits / eligible:F2}%), " +
                $"most skills held {mostSkills} of {Build.Slots}.");
            if (mostSkills > Build.Slots) throw new InvalidOperationException($"{setup.Id}: held {mostSkills} skills, the march has {Build.Slots} slots.");
            if (setup.Id == Setups.LoneHand && mostSkills != Setups.LoneHandSlots)
                throw new InvalidOperationException($"{setup.Id}: the Lone Hand never filled its {Setups.LoneHandSlots} slots (most {mostSkills}).");
            if (eligible == 0 || hits != eligible) throw new InvalidOperationException("Owned upgrade guarantee failed.");
        }

        static readonly CardKind[] upgradeKinds = { CardKind.SkillLevel, CardKind.Mastery, CardKind.Side, CardKind.Evolution, CardKind.Fork };

        static void EdgeCases()
        {
            var rng = new System.Random(348);
            var build = new Build { level = 5 };
            if (build.RollOffers(rng, only: CardKind.NewSkill).Any(o => o.kind != CardKind.NewSkill))
                throw new InvalidOperationException("The guarantee changed a filtered hand.");
            var attack = build.attack;
            foreach (var track in SkillTracks.Get(attack).tracks) attack.up[track.index] = track.cap;
            attack.Relevel();
            var fork = build.RollOffers(rng);
            if (fork[0].kind != CardKind.Fork || fork[1].kind != CardKind.Fork ||
                fork[0].skill != attack.def || fork[1].skill != attack.def || fork[0].fork == fork[1].fork)
                throw new InvalidOperationException("The path-choice pair was displaced.");
            var path = Forks.Get(attack.def.id).a;
            Forks.DebugTake(build, attack.def.id, ForkSide.A);
            foreach (var card in path.cards) attack.side.Add(card.id);
            if (path.last != null) attack.side.Add(path.last.id);
            if (build.RollOffers(rng).Any(o => upgradeKinds.Contains(o.kind)))
                throw new InvalidOperationException("Offered an upgrade for a maxed build.");
        }

        static void Samples(string hero)
        {
            var build = new Build();
            var rng = new System.Random(214);
            if (hero == "sorcerer")
            {
                Sample(CardKind.SkillLevel, "bolt", "Damage per Bolt", "+25%", SkillTracks.Dmg);
                Sample(CardKind.NewSkill, "glacierheart", "Range", "14 m");
                build.skills.Add(new OwnedSkill { def = BuildData.Skill("charnelskull") });
                Sample(CardKind.SkillLevel, "charnelskull", "Bounces", "+1", SkillTracks.Count);
                Sample(CardKind.SkillLevel, "charnelskull", "Cooldown", "−10%", SkillTracks.Speed);
            }
            else
            {
                Sample(CardKind.SkillLevel, "cleave", "Damage", "+12%", SkillTracks.Dmg);
                Sample(CardKind.SkillLevel, "cleave", "Finisher Damage", "+25%", SkillTracks.Area);      // 17 Dec: Heavier Finisher
                Sample(CardKind.SkillLevel, "cleave", "Attack Speed After a Kill", "+15%", SkillTracks.Count);   // 17 Dec: Pressing On
                Sample(CardKind.NewSkill, "rimesweep", "Cooldown", null);
                Forks.DebugTake(build, "bulwark", ForkSide.A);
                Sample(CardKind.Side, "bulwark", "Charges", "+1", sideId: "bulwark.a.thirdward");
            }

            void Sample(CardKind kind, string id, string label, string expected, int track = -1, string sideId = null)
            {
                for (int i = 0; i < 250; i++)
                {
                    var offer = build.RollOffers(rng, only: kind).FirstOrDefault(o => o.kind == kind && o.skill.id == id &&
                        (track < 0 || o.track == track) && (sideId == null || o.sideCard.id == sideId));
                    if (offer == null) continue;
                    var rows = offer.view.stats;
                    string Value(StatRow row) => string.IsNullOrEmpty(row.next) ? row.now : row.next;
                    string sample = string.Join(" | ", rows.Select(r => r.label + " " + Value(r)));
                    Debug.Log($"[CardsAudit] {id} {kind}: {sample}");
                    if (rows.Count > 4 || !rows.Any(r => r.label == label && (expected == null || Value(r) == expected)))
                        throw new InvalidOperationException($"Expected {label} {expected} in {sample}");
                    return;
                }
                throw new InvalidOperationException($"Missing sample {kind} {id}.");
            }
        }
    }
}
