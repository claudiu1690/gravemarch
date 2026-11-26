using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class Campaign
    {
        Build beforeBattle;
        Dictionary<string, int> priorPassives;
        List<string> priorLines;
        List<PassiveView> priorViews, priorKeystones;
        List<string> pendingSkulls;
        readonly Dictionary<string, string> encounterOverrides = new();
        public string lastLoss;
        public readonly List<string> skullGains = new();

        public void SnapshotBuild()
        {
            beforeBattle = build;
            build = build.CopyForBattle();
            priorPassives = new Dictionary<string, int>(Stats.PassiveCounts);
            priorLines = new List<string>(GameState.Passives);
            priorViews = new List<PassiveView>(GameState.PassiveViews);
            priorKeystones = new List<PassiveView>(GameState.Keystones);
        }

        public void SettleBuild(bool won)
        {
            if (beforeBattle == null) return;
            if (!won)
            {
                build = beforeBattle;
                Stats.PassiveCounts.Clear();
                foreach (var pair in priorPassives) Stats.PassiveCounts.Add(pair.Key, pair.Value);
                GameState.Passives = priorLines;
                GameState.PassiveViews = priorViews;
                GameState.Keystones = priorKeystones;
            }
            beforeBattle = null;
        }

        IEnumerable<Province> Borders(Province p) => provinces.Where(q => q != p &&
            (p.neighbours.Contains(q.id) || q.neighbours.Contains(p.id))).OrderBy(q => q.id, StringComparer.Ordinal);

        public void TakeProvince(Province p)
        {
            if (!p.held) taken++;
            p.held = true;
            p.skulls = 0;
            if (p.stronghold || p.kind == "Boss") regionTaken = true;
        }

        public string LoseProvince(Province lost)
        {
            lastLoss = lost.id;
            skullGains.Clear();
            var details = new List<string>();
            foreach (var p in Borders(lost))
            {
                int old = p.skulls;
                if (!p.held && p.domain == lost.domain && old < Progression.SkullCap)
                {
                    p.skulls++;
                    skullGains.Add(p.id);
                }
                details.Add($"{p.id} {p.domain} held={p.held} {old}->{p.skulls}");
            }
            return $"[Rules] lost {lost.id} {lost.domain}, own skulls {lost.skulls}; borders {string.Join(", ", details)}";
        }

        // Follow roads breadth first. Borders sorts equal-distance candidates by stable province id.
        Province NearestTreasure(Province from, HashSet<Province> frontier)
        {
            var seen = new HashSet<Province> { from };
            var queue = new Queue<Province>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                foreach (var p in Borders(queue.Dequeue()))
                {
                    if (!seen.Add(p)) continue;
                    if (!frontier.Contains(p) && !p.start && !p.stronghold && !p.endClaimed && p.kind == "Treasure" && p.battle != "Arena") return p;
                    queue.Enqueue(p);
                }
            }
            return null;
        }

        void RememberEncounter(Province p) => encounterOverrides[p.id] =
            string.Join("|", p.id, p.kind, p.battle, p.battleScene, p.lordName, p.amountB.ToString());

        void FinishMapRules()
        {
            LoadLoot();
            Debug.Log(ResolveHomeEncounters());
            RestoreSkulls();
            RollLoot();
            Debug.Log("[Campaign] kinds: " + string.Join(", ", provinces.Select(x => x.id + "=" + x.kind + (x.endKind.Length > 0 ? "/" + x.endKind : ""))) + "; Lord " + provinces.Count(x => x.kind == "Lord") + ", Elite " + provinces.Count(x => x.kind == "Elite") + ", Treasure " + provinces.Count(x => x.kind == "Treasure"));
        }

        string ResolveHomeEncounters()
        {
            foreach (string entry in encounterOverrides.Values)
            {
                var bits = entry.Split('|');
                if (bits.Length != 6) continue;
                var p = Find(bits[0]);
                if (p == null) continue;
                p.kind = bits[1];
                if (!p.forcedMarch) { p.battle = bits[2]; p.battleScene = bits[3]; }
                p.lordName = bits[4];
                int.TryParse(bits[5], out p.amountB);
            }

            var home = provinces.FirstOrDefault(p => p.start);
            var frontier = home == null ? new HashSet<Province>() : Borders(home).ToHashSet();
            foreach (var p in frontier.OrderBy(p => p.id, StringComparer.Ordinal))
            {
                if (p.endClaimed || (p.kind != "Lord" && p.kind != "Elite" && p.battle != "Arena")) continue;
                var q = NearestTreasure(p, frontier);
                if (q == null) { Debug.LogWarning($"[Rules] no unpaid safe swap for {p.id}"); continue; }
                (p.kind, q.kind) = (q.kind, p.kind);
                (p.battle, q.battle) = (q.battle, p.battle);
                (p.battleScene, q.battleScene) = (q.battleScene, p.battleScene);
                (p.amountB, q.amountB) = (q.amountB, p.amountB);
                p.lordName = "";
                if (q.kind == "Lord") q.lordName = LordName(q, new System.Random(mapSeed ^ Hash(q.id)));
                RememberEncounter(p);
                RememberEncounter(q);
            }
            // A Lord keeps his province's terrain. The battle director already supports a Hold on a road field.
            foreach (var p in provinces.Where(p => p.kind == "Lord" && !p.endClaimed && !p.forcedMarch)) p.battle = "Hold";
            return $"[Rules] seed {mapSeed} Home borders {string.Join(", ", frontier.Select(p => $"{p.id} {p.kind}/{p.battle}"))}; totals {string.Join(", ", provinces.GroupBy(p => p.kind).Select(g => g.Key + "=" + g.Count()))}, Arena={provinces.Count(p => p.battle == "Arena")}";
        }

        void RestoreSkulls()
        {
            if (pendingSkulls != null)
            {
                foreach (var entry in pendingSkulls)
                {
                    var bits = entry.Split('|');
                    if (bits.Length == 2 && Find(bits[0]) is Province p && !p.held && int.TryParse(bits[1], out int n)) p.skulls = Mathf.Clamp(n, 0, Progression.SkullCap);
                }
                pendingSkulls = null;
            }
        }
    }
}
