using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        static readonly string[] MeasuredSorcererSpells =
        {
            "bolt", "hoarfrost", "glacierheart", "witchmark", "witchfall", "redtide", "bloodstones",
            "spikes", "charnelskull", "bulwark", "gravecircle", "aegis"
        };
        internal const string WitchmarkDart = "Witchmark: Plague Dart", WitchmarkRot = "Witchmark: Rot";

        sealed class SorcererMetrics
        {
            internal readonly Dictionary<string, double> Damage = new(StringComparer.Ordinal);
            internal readonly List<string> Paths = new();
            internal readonly int[] PairLevels = new int[SorcererBuilds.Length];
            internal double Total, Cursed, SampleSeconds, EnemySeconds, IdleSeconds;
            internal double LordSeconds, CursedLordSeconds, EliteSeconds, CursedEliteSeconds;
            internal double Seconds;
            internal int Deaths, WitchfallCursedHits, PlagueDarts, SideCards, FinishedPaths;

            internal void AddDamage(string id, double amount) => Damage[id] = From(id) + amount;
            internal double From(string id) => Damage.TryGetValue(id, out double amount) ? amount : 0;
        }

        readonly SorcererMetrics sorcererMarchMetrics = new();
        readonly HashSet<string> sorcererOpened = new(StringComparer.Ordinal);
        readonly Dictionary<string, string> sorcererDamageSources = new(StringComparer.Ordinal);
        readonly List<string> sorcererRows = new();
        SorcererMetrics sorcererBattleMetrics;
        Battle measuredSorcererBattle;
        float sorcererSampleAt;
        int sorcererEntryLevel, sorcererBattlesWon;
        bool sorcererReachedKeep;

        void BeginSorcererBattle()
        {
            measuredSorcererBattle = Battle.I;
            sorcererBattleMetrics = new SorcererMetrics();
            sorcererSampleAt = measuredSorcererBattle.time;
            sorcererEntryLevel = Battle.Build.level;
            foreach (string id in MeasuredSorcererSpells)
                if (BuildData.Skill(id) is SkillDef skill) sorcererDamageSources[skill.name] = id;
            RecordSorcererProgress();
        }

        void RecordSorcererProgress()
        {
            var build = GM.I.campaign.build;
            int cards = 0, finished = 0;
            foreach (var skill in build.AllAbilities)
            {
                var side = Forks.A(skill) ? ForkSide.A : Forks.B(skill) ? ForkSide.B : ForkSide.None;
                if (side == ForkSide.None) continue;
                if (sorcererOpened.Add(skill.def.id))
                {
                    string path = $"{skill.def.id}={side}@{build.level}";
                    sorcererBattleMetrics.Paths.Add(path);
                    sorcererMarchMetrics.Paths.Add(path);
                    Debug.Log($"[SorcPath] {path}");
                }
                if (Forks.PickedSide(skill) is not ForkSideDef picked) continue;
                int taken = picked.cards.Count(card => Forks.Has(card.id));
                bool lastTaken = picked.last != null && Forks.Has(picked.last.id);
                cards += taken + (lastTaken ? 1 : 0);
                if (taken == picked.cards.Length && (lastTaken || picked.last == null)) finished++;
            }
            sorcererBattleMetrics.SideCards += cards - sorcererMarchMetrics.SideCards;
            sorcererBattleMetrics.FinishedPaths += finished - sorcererMarchMetrics.FinishedPaths;
            sorcererMarchMetrics.SideCards = cards;
            sorcererMarchMetrics.FinishedPaths = finished;
            for (int i = 0; i < SorcererBuilds.Length; i++)
            {
                if (sorcererMarchMetrics.PairLevels[i] != 0) continue;
                var pair = SorcererBuilds[i];
                if (build.Owned(pair.First) == null || build.Owned(pair.Second) == null) continue;
                sorcererBattleMetrics.PairLevels[i] = sorcererMarchMetrics.PairLevels[i] = build.level;
                Debug.Log($"[SorcPair] {pair.Name} level={build.level}");
            }
        }

        // Damage is measured at the hit, after mitigation, before hit-triggered runes can change Curse.
        internal void RecordSorcererDamage(Enemy foe, string source, float amount)
        {
            if (!SorcererMarchRequested || !measuredSorcererBattle || amount <= 0f) return;
            var stats = sorcererBattleMetrics;
            stats.Total += amount;
            if (foe.Cursed) stats.Cursed += amount;
            if (source == "Bleed")
            {
                stats.AddDamage("bleed", amount);
                return;
            }
            if (source == null) return;
            if (source == WitchmarkDart || source == WitchmarkRot)
            {
                stats.AddDamage("witchmark.indirect", amount);
                return;
            }
            if (!sorcererDamageSources.TryGetValue(source, out string id)) return;
            stats.AddDamage(id, amount);
            if (id == "witchfall" && foe.Cursed) stats.WitchfallCursedHits++;
        }

        // TODO(SorcererHexPathTelemetry): the Hex Path implementation should call this at launch
        // and label Plague Dart and Rot damage with the two Witchmark sources above.
        internal void RecordSorcererPlagueDart()
        {
            if (SorcererMarchRequested && measuredSorcererBattle) sorcererBattleMetrics.PlagueDarts++;
        }

        void SampleSorcererBattle(Battle battle, Hero hero)
        {
            if (!battle || battle != measuredSorcererBattle || !hero) return;
            var stats = sorcererBattleMetrics;
            if (hero.Dead) { stats.Deaths = 1; return; }
            float elapsed = battle.time - sorcererSampleAt;
            if (elapsed <= 0f) return;
            sorcererSampleAt = battle.time;
            stats.SampleSeconds += elapsed;

            Vector3 position = hero.transform.position;
            int nearby = 0;
            bool inReach = false;
            float boltReach = Forks.Has("bolt.b.road") ? 18f : 14f;
            foreach (var foe in Enemy.All)
            {
                if (!foe || !foe.Alive) continue;
                var offset = foe.Pos - position;
                float distanceSquared = offset.x * offset.x + offset.z * offset.z;
                if (distanceSquared <= 36f) nearby++;
                float reach = boltReach + foe.Radius;
                if (!inReach && distanceSquared <= reach * reach && !foe.inTell && !foe.warded &&
                    !(foe.state == Enemy.State.Rising && foe.timer < .25f) &&
                    (battle.nav == null || battle.nav.Clear(position, foe.Pos))) inReach = true;

                if (foe.kind.behaviour == "lord")
                {
                    stats.LordSeconds += elapsed;
                    if (foe.Cursed) stats.CursedLordSeconds += elapsed;
                }
                else if (foe.kind.elite || foe.kind.captain)
                {
                    stats.EliteSeconds += elapsed;
                    if (foe.Cursed) stats.CursedEliteSeconds += elapsed;
                }
            }
            stats.EnemySeconds += nearby * elapsed;
            if (!inReach) stats.IdleSeconds += elapsed;
        }

        internal void RecordSorcererMarchBattle(Battle battle, RunResult result)
        {
            if (!SorcererMarchRequested || battle != measuredSorcererBattle) return;
            SampleSorcererBattle(battle, Hero.I);
            RecordSorcererProgress();
            measuredSorcererBattle = null;
            sorcererBattleMetrics.Seconds = result.time;
            if (result.won) sorcererBattlesWon++;
            sorcererReachedKeep = MarchRun.Current.Keep;
        }

        void WriteSorcererBattle(int battle, RunResult result)
        {
            var stats = sorcererBattleMetrics;
            var total = sorcererMarchMetrics;
            foreach (var entry in stats.Damage) total.AddDamage(entry.Key, entry.Value);
            total.Total += stats.Total;
            total.Cursed += stats.Cursed;
            total.Seconds += stats.Seconds;
            total.SampleSeconds += stats.SampleSeconds;
            total.EnemySeconds += stats.EnemySeconds;
            total.IdleSeconds += stats.IdleSeconds;
            total.LordSeconds += stats.LordSeconds;
            total.CursedLordSeconds += stats.CursedLordSeconds;
            total.EliteSeconds += stats.EliteSeconds;
            total.CursedEliteSeconds += stats.CursedEliteSeconds;
            total.Deaths += stats.Deaths;
            total.WitchfallCursedHits += stats.WitchfallCursedHits;
            total.PlagueDarts += stats.PlagueDarts;
            sorcererRows.Add($"battle\t{Seed}\t{plan}\t{battle}\t{result.provinceName}\t" + (result.won ? "won" : "lost") +
                $"\t{sorcererEntryLevel}\t{result.level}\t" + SorcererMetricColumns(stats));
            Debug.Log($"[SorcBattle] {sorcererRows[^1]}");
        }

        void WriteSorcererSummary()
        {
            const string headers = "scope\tseed\tplan\tbattles\tprovince\toutcome\tentry_level\tlevel\tseconds\tdamage\tdeaths" +
                "\twitchmark_direct_share\twitchmark_witchfall_share\tcursed_damage_share" +
                "\tlord_curse_uptime\telite_curse_uptime\tlord_elite_curse_uptime\tlord_seconds\telite_seconds" +
                "\twitchfall_cursed_hits\tplague_darts_per_min\tavg_enemies_within_6m\tidle_seconds\tpaths_opened\tpath_levels" +
                "\tside_cards_taken\tpaths_finished\tbleed_share";
            string outcome = sorcererBattlesWon < sorcererRows.Count ? "lost" :
                sorcererReachedKeep ? "won" : sorcererRows.Count == battles ? "limit_reached" : "incomplete";
            string row = $"march\t{Seed}\t{plan}\t{sorcererRows.Count}\t\t{outcome}\t1\t{GM.I.campaign.build.level}\t" +
                SorcererMetricColumns(sorcererMarchMetrics);
            File.WriteAllLines(Path.Combine(dir, "sorcerer-march.tsv"),
                new[] { headers + "\t" + string.Join("\t", SorcererBuilds.Select(b => b.Name + "_level")) +
                    "\t" + string.Join("\t", MeasuredSorcererSpells.Select(id => id + "_share")) }
                    .Concat(sorcererRows).Append(row));
            Debug.Log($"[SorcMarch] {row}");
        }

        static string SorcererMetricColumns(SorcererMetrics stats)
        {
            string N(double value) => value.ToString("0.####", CultureInfo.InvariantCulture);
            string Ratio(double amount, double total) => total > 0 ? N(amount / total) : "";
            double SpellDamage(string id) => stats.From(id) + (id == "witchmark" ? stats.From("witchmark.indirect") : 0);

            return string.Join("\t", new[]
            {
                N(stats.Seconds), N(stats.Total), N(stats.Deaths),
                Ratio(stats.From("witchmark"), stats.Total),
                Ratio(SpellDamage("witchmark") + SpellDamage("witchfall"), stats.Total),
                Ratio(stats.Cursed, stats.Total),
                Ratio(stats.CursedLordSeconds, stats.LordSeconds), Ratio(stats.CursedEliteSeconds, stats.EliteSeconds),
                Ratio(stats.CursedLordSeconds + stats.CursedEliteSeconds, stats.LordSeconds + stats.EliteSeconds),
                N(stats.LordSeconds), N(stats.EliteSeconds), N(stats.WitchfallCursedHits),
                Ratio(60 * stats.PlagueDarts, stats.Seconds),
                Ratio(stats.EnemySeconds, stats.SampleSeconds), N(stats.IdleSeconds),
                N(stats.Paths.Count), string.Join(",", stats.Paths), N(stats.SideCards), N(stats.FinishedPaths),
                Ratio(stats.From("bleed"), stats.Total)
            }.Concat(stats.PairLevels.Select(level => level == 0 ? "" : N(level)))
                .Concat(MeasuredSorcererSpells.Select(id => Ratio(SpellDamage(id), stats.Total))));
        }
    }
}
