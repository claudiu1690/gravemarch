// Owner: Core A. Batch proofs use the production deal and the round 40 player bot.
using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using UnityEngine;
using Random = System.Random;

namespace Gravemarch.CoreEditor
{
    public static partial class GMStep8Seam
    {
        const int Hands = 200;
        public static void IntegratedPlayer() =>
            GMCoreBuild.BuildExe(false, "Builds/Player_step8_integrate/Gravemarch.exe", debugPanel: false);
        public static void Player8AFix1() =>
            GMCoreBuild.BuildExe(false, "Builds/Player_step8_8a_fix1/Gravemarch.exe");

        static readonly string[] OldSpells = { "lance", "hoarfrost", "witchmark", "spikes", "shards" };
        static readonly string[] NewSpells = { "glyph", "bloodray", "redtide", "bloodstones", "glacierheart", "witchfall", "charnelskull" };
        static readonly string[] Shared = { "bulwark", "gravecircle", "aegis" };
        static readonly string[] KnightSkills = { "harvest", "rimesweep", "shatterblow", "markingthrust", "headsmansleap",
            "rendingflurry", "bonebreaker", "gravequake", "rimestomp", "doomingblow", "warcry" };

        static void Check(bool pass, string message)
        {
            if (!pass) throw new InvalidOperationException("[Seam] FAIL " + message);
        }

        public static void DealCheck()
        {
            var points = Stats.Points;
            var domains = Build.AllowedDomains;
            var build = Battle.Build;
            bool on = Abilities.On, noPersist = Gear.NoPersist;
            try
            {
                Check(!Application.isPlaying && !Stats.OldStart && !Battle.OldThreat, "Run DealCheck in edit mode with default battle rules.");
                Gear.NoPersist = true;
                Abilities.On = true;
                foreach (var id in new[] { "rimestomp", "doomingblow", "warcry" })
                    Check(BuildData.Skill(id)?.hero == "knight" && Techniques.Owns(id), "Wave 2 technique is not offered: " + id);
                CheckKit("knight", false);
                CheckKit("knight", true);
                CheckKit("sorcerer", false);
                HeroKit.Configure(new[] { "-hero", "sorcerer", "-oldknight" });
                Check(!HeroKit.OldKnight && new Build().attack.def.id == "bolt", "Legacy mode leaked to Sorcerer");
                Debug.Log("[Seam] PASS");
            }
            finally
            {
                HeroKit.Configure(Environment.GetCommandLineArgs());
                Stats.Points = points; Build.AllowedDomains = domains; Battle.Build = build;
                Abilities.On = on; Gear.NoPersist = noPersist;
            }
        }

        static void CheckKit(string hero, bool legacy)
        {
            HeroKit.Configure(legacy ? new[] { "-hero", hero, "-oldknight" } : new[] { "-hero", hero });
            bool sorcerer = hero == "sorcerer";
            string attack = sorcerer ? "bolt" : "cleave";
            Check(HeroKit.OldKnight == legacy && GameState.HeroId == hero && new Build().attack.def.id == attack, "Wrong hero or attack");
            var crowd = sorcerer ? new[] { "spikes", "hoarfrost", "gravecircle", "redtide" } :
                legacy ? new[] { "spikes", "hoarfrost", "gravecircle", "harvest" } :
                new[] { "harvest", "gravecircle", "rimesweep", "gravequake" };
            Check(new HashSet<string>(HeroKit.Current.Crowd).SetEquals(crowd), "Wrong crowd list");
            Check(HeroKit.Current.life == (sorcerer ? 240 : 320) && HeroKit.Current.ranged == sorcerer, "Wrong base kit");
            if (legacy)
            {
                var old = new Build().attack;
                Check(SkillTracks.HasCleave(old) && SkillTracks.Get(old).mastery == "Shockwave" &&
                    SkillTracks.Get(old).tracks.Single(t => t.index == SkillTracks.Extra).cap == 2, "Legacy cleave table");
            }
            var expected = new HashSet<string>(Shared);
            expected.UnionWith(sorcerer ? OldSpells.Concat(NewSpells) : legacy ? OldSpells.Append("harvest") : KnightSkills);
            var seen = new SortedSet<string>(StringComparer.Ordinal);
            var passives = new HashSet<string>();
            var rng = new Random(8037);
            foreach (bool fresh in new[] { true, false })
            {
                int spells = 0, techniques = 0, attacks = 0, weapon = 0, crowdFirst = 0;
                for (int i = 0; i < Hands; i++)
                {
                    // Simulate province Domains and at least one point in each. Rotate all four through the sample.
                    Build.AllowedDomains = BuildData.Domains.OrderBy(_ => rng.Next()).Take(rng.Next(1, 4)).ToArray();
                    Stats.Points = Build.AllowedDomains.ToDictionary(d => d, d => rng.Next(1, 5));
                    var b = Battle.Build = new Build();
                    if (!fresh)
                    {
                        int picks = rng.Next(5, 25);
                        for (int n = 0; n < picks; n++)
                        {
                            b.level++;
                            var setup = b.RollOffers(rng);
                            b.Apply(setup[rng.Next(setup.Count)]);
                        }
                    }
                    else b.level++; // The first picker opens on reaching level two.
                    var hand = b.RollOffers(rng);
                    Check(hand.Count == 3, "Incomplete hand");
                    if (fresh && hand.Any(o => o.kind == CardKind.NewSkill && crowd.Contains(o.skill.id))) crowdFirst++;
                    foreach (var o in hand)
                    {
                        if (o.passive != null)
                        {
                            passives.Add(o.passive.id);
                            Check(sorcerer || o.passive.id is not ("marrow" or "splinters"), "Knight projectile passive");
                        }
                        if (o.skill == null) continue;
                        string id = o.skill.id;
                        Check(id == attack && o.kind != CardKind.NewSkill || expected.Contains(id), $"Illegal {id} for {hero}");
                        Check(!sorcerer || o.kind is not (CardKind.Fork or CardKind.Side), "Fork dealt to the Sorcerer");
                        if (o.kind == CardKind.NewSkill)
                            Check(o.skill.noDomain || Build.AllowedDomains.Contains(o.skill.domain), "Off-domain " + id);
                        seen.Add(id);
                        if (OldSpells.Contains(id) || NewSpells.Contains(id) || id == "bolt") spells++;
                        if (KnightSkills.Contains(id) && (id != "harvest" || !legacy)) techniques++;
                        if (id == attack) attacks++;
                        if (id == "cleave") weapon++;
                    }
                }
                Check(!fresh || crowdFirst == Hands, $"Missing first-hand crowd card for {hero}");
                Debug.Log($"[Seam] hero={hero} hands={Hands} spellCards={spells} techniqueCards={techniques} attackCards={attacks} crowdFirst={crowdFirst} oldknight={legacy} phase={(fresh ? "first" : "mid")} weaponAttackCards={weapon}");
            }
            Check(expected.All(seen.Contains), $"Missing skill for {hero}: " + string.Join(",", expected.Except(seen)));
            Check(passives.Count == (sorcerer ? 16 : 14), $"Passive coverage for {hero}: {string.Join(",", passives)}");
            Debug.Log($"[Seam] hero={hero} oldknight={legacy} skillIds={string.Join(",", seen)} passives={passives.Count}");
            if (!sorcerer && !legacy) CheckCleave();
            if (sorcerer) CheckSharedMasteries();
        }

        static void CheckCleave()
        {
            var b = Battle.Build = new Build();
            var rng = new Random(8081);
            var attack = b.attack;
            Check(!SkillTracks.HasCleave(attack) && !SkillTracks.HasShockwave(attack), "Fresh conquest has a weapon fork");
            List<Offer> ForkPair() => b.RollOffers(rng, only: CardKind.Fork).Where(o => o.skill == attack.def).ToList();
            Offer Small() => b.RollOffers(rng, only: CardKind.SkillLevel).Single(o => o.skill == attack.def);
            Offer SideCard() => b.RollOffers(rng, only: CardKind.Side).Single(o => o.skill == attack.def);
            void FinishSide(string prefix, string finalName)
            {
                var taken = new HashSet<string>();
                string finalId = prefix + "last";
                for (int n = 0; n < 3; n++)
                {
                    var card = SideCard();
                    Check(card.view.cardId.StartsWith(prefix, StringComparison.Ordinal) &&
                        card.view.cardId != finalId && taken.Add(card.view.cardId), "Wrong weapon side card: " + prefix);
                    b.Apply(card);
                }
                Check(SkillTracks.CleaveEvery(attack) == 2, "Weapon fork cadence: " + prefix);
                var last = SideCard();
                Check(last.view.cardId == finalId && last.sideCard.name == finalName, "Missing final side card: " + finalName);
                b.Apply(last);
            }

            for (int n = 0; n < Forks.Gate; n++)
            {
                Check(ForkPair().Count == 0, "Early weapon fork");
                b.Apply(Small());
            }
            var pair = ForkPair();
            Check(pair.Count == 2 && pair[0].fork == ForkSide.A && pair[0].view.title == "Marshal's Cleave" &&
                pair[1].fork == ForkSide.B && pair[1].view.title == "Sundering Blow", "Wrong weapon fork pair");
            Debug.Log($"[Seam] weaponForkAfter={attack.Upgrades} small attack cards");
            b.Apply(pair[0]);
            Check(ForkPair().Count == 0 && SkillTracks.HasCleave(attack) && !SkillTracks.HasShockwave(attack), "Cleave fork gates");
            FinishSide("cleave.a.", "Earthshaker");
            while (attack.Upgrades < 6) b.Apply(Small());
            Check(!b.RollOffers(rng, only: CardKind.Mastery).Any(o => o.skill == attack.def) &&
                !b.RollOffers(rng, only: CardKind.Evolution).Any(o => o.skill == attack.def), "Retired weapon card dealt");

            b = Battle.Build = new Build();
            attack = b.attack;
            for (int n = 0; n < Forks.Gate; n++) b.Apply(Small());
            b.Apply(ForkPair().Single(o => o.fork == ForkSide.B));
            Check(ForkPair().Count == 0 && !SkillTracks.HasCleave(attack) && SkillTracks.HasShockwave(attack), "Sundering fork gates");
            FinishSide("cleave.b.", "Sundering Verdict");
        }

        static void CheckSharedMasteries()
        {
            var rng = new Random(8082);
            foreach (var (id, name) in new[] { ("bulwark", "Second Ward"), ("gravecircle", "Grave Pulse"), ("aegis", "Seeping Shield") })
            {
                var b = Battle.Build = new Build();
                var skill = new OwnedSkill { def = BuildData.Skill(id) };
                b.skills.Add(skill);
                skill.up[SkillTracks.Dmg] = Forks.Gate;
                var mastery = b.RollOffers(rng, only: CardKind.Mastery).Single(o => o.skill == skill.def);
                Check(mastery.view.subtitle == name && !string.IsNullOrEmpty(mastery.view.effect), "Missing Sorcerer Mastery: " + name);
                Check(!b.RollOffers(rng, only: CardKind.Fork).Any(o => o.skill == skill.def), "Sorcerer shared skill has a fork: " + id);
                b.Apply(mastery);
                Check(skill.mastery, "Shared Mastery was not applied: " + name);
                if (id == "bulwark") Check(SkillTracks.BulwarkCharges(skill) == 2, "Sorcerer Second Ward charges");
                if (id == "gravecircle")
                {
                    float before = SkillTracks.Every(skill);
                    // Leave Faster Pulse as the only open shared upgrade.
                    skill.up[SkillTracks.Area] = SkillTracks.Get(skill).tracks.Single(t => t.index == SkillTracks.Area).cap;
                    var faster = b.RollOffers(rng, only: CardKind.SkillLevel).Single(o => o.skill == skill.def);
                    Check(faster.track == SkillTracks.Speed, "Sorcerer Faster Pulse card");
                    b.Apply(faster);
                    Check(SkillTracks.Every(skill) < before, "Faster Pulse did not shorten the cooldown");
                }
            }
        }
    }
}
