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
        static readonly string[] NewSpells = { "glyph", "bloodray", "redtide" };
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
        }

        static void CheckCleave()
        {
            var b = Battle.Build = new Build();
            var rng = new Random(8081);
            var attack = b.attack;
            Check(!SkillTracks.HasCleave(attack), "Fresh conquest already cleaves");
            List<Offer> Big() => b.RollOffers(rng, only: CardKind.Mastery);
            Offer Small() => b.RollOffers(rng, only: CardKind.SkillLevel).Single(o => o.skill == attack.def);
            for (int n = 0; n < 3; n++)
            {
                Check(!Big().Any(o => o.skill == attack.def), "Early cleave Mastery");
                b.Apply(Small());
            }
            var mastery = Big().Single(o => o.skill == attack.def);
            Check(mastery.view.subtitle == "Marshal's Cleave" && mastery.track < 0, "Wrong first Mastery");
            Debug.Log($"[Seam] cleaveMasteryAfter={attack.Upgrades} small attack cards");
            b.Apply(mastery);
            Check(SkillTracks.HasCleave(attack) && !SkillTracks.HasShockwave(attack), "Cleave and Shockwave gates");
            var wave = Big().Single(o => o.skill == attack.def);
            Check(wave.track == SkillTracks.Extra && wave.view.rarity == 2 && wave.view.subtitle == "Shockwave", "Wrong Shockwave card");
            b.Apply(wave);
            Check(SkillTracks.HasShockwave(attack), "Shockwave failed to unlock");
            for (int n = 3; n < 6; n++)
            {
                Check(!Big().Any(o => o.capstone) && !b.RollOffers(rng, only: CardKind.Evolution).Any(o => o.evo != null), "Early final card");
                b.Apply(Small());
            }
            var cap = Big().Single(o => o.capstone);
            var evolution = b.RollOffers(rng, only: CardKind.Evolution).Single(o => o.evo != null);
            Check(cap.view.subtitle == "Relentless" && evolution.view.title == "Weapon Attack" &&
                evolution.view.subtitle == "Sundering Verdict" && evolution.evo.id == "verdict", "Missing final cards");
            b.Apply(cap);
            Check(SkillTracks.CleaveEvery(attack) == 2, "Relentless cadence");
        }
    }
}
