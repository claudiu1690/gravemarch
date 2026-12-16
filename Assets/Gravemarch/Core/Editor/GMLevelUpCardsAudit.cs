using System;
using System.Collections.Generic;
using System.Linq;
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
                    RollHands(hero);
                    Samples(hero);
                }
            }
            finally
            {
                HeroKit.Set(previousHero);
                Build.AllowedDomains = previousDomains;
            }
        }

        static void RollHands(string hero)
        {
            const int trials = 2000;
            var rng = new System.Random(hero == "knight" ? 3701 : 3702);
            int eligible = 0, hits = 0;
            Build build = null;
            for (int i = 0; i < trials; i++)
            {
                int level = 2 + i % 9;
                if (level == 2) build = new Build();
                build.level = level;
                // Filtered rolls independently query each legal upgrade kind.
                bool available = upgradeKinds.Any(kind => build.RollOffers(new System.Random(i), only: kind)
                    .Any(o => o.kind == kind && o.skill != null && build.Owned(o.skill.id) != null));
                var hand = build.RollOffers(rng);
                if (level <= 5 && !build.skills.Any(s => HeroKit.Current.Crowd.Contains(s.def.id)) &&
                    !hand.Any(o => o.kind == CardKind.NewSkill && HeroKit.Current.Crowd.Contains(o.skill.id)))
                    throw new InvalidOperationException($"Missing crowd skill for {hero} at level {level}.");
                bool hit = hand.Any(o => upgradeKinds.Contains(o.kind) && o.skill != null && build.Owned(o.skill.id) != null);
                if (available) { eligible++; if (hit) hits++; }
                if (hand.Count != 3 || (!hand.Any(o => o.kind == CardKind.Fork) &&
                    hand.Where(o => o.skill != null).GroupBy(o => o.skill.id).Any(g => g.Count() > 1)))
                    throw new InvalidOperationException($"Illegal {hero} hand at level {level}, trial {i}.");
                // Passives affect live hero state. The audit needs only their ownership count.
                var pick = hand[rng.Next(hand.Count)];
                if (pick.kind == CardKind.Passive) build.passives[pick.passive.id] = build.PassiveCount(pick.passive.id) + 1;
                else build.Apply(pick);
            }
            Debug.Log($"[CardsAudit] {hero} levels 2–10: {trials} hands, {hits}/{eligible} eligible hands with an upgrade ({100.0 * hits / eligible:F2}%).");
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
