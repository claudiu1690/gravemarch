using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        static readonly bool PlanProof = Requested() && Environment.GetCommandLineArgs().Contains("-r39plan");
        bool planStaged, firstArenaBody;
        int nextSample = 10, maxPlanAlive, ambientFrom60, heavyFrom60, maxCaptains;
        readonly HashSet<string> planShots = new();
        readonly Dictionary<int, int> arenaSizes = new();
        readonly Dictionary<int, int> arenaHeavies = new();
        readonly List<(string kind, Vector3 where, float time)> heard = new();
        Battle observed;
        float shotCaptainFrom = -1;
        static readonly bool TakePlanShots = PlanProof && ArgInt("-r39shots", 0) == 1;

        // The stock bot still selects, attacks, drives, picks cards and settles the fight.
        // Stage only the requested field/composition before its ordinary Attack request.
        void LateUpdate()
        {
            if (!PlanProof) return;
            if (GameState.Flow == FlowState.ConquestMap)
            {
                if (!planStaged) StagePlan();
                return;
            }
            var b = Battle.I;
            if (!b || !Horde.I || b.time <= 0f || b.over || GameState.Flow != FlowState.Battle) return;
            if (observed != b)
            {
                ambientFrom60 = heavyFrom60 = maxCaptains = 0;
                observed = b; nextSample = 10; maxPlanAlive = 0; heard.Clear(); shotCaptainFrom = -1;
                GameEvents.Herald -= HeardPlanHerald;
                GameEvents.Herald += HeardPlanHerald;
                firstArenaBody = false; arenaSizes.Clear(); arenaHeavies.Clear(); planShots.Clear();
            }
            var plan = BattlePlan.Current;
            int alive = Enemy.All.Count(e => e && e.Alive);
            maxPlanAlive = Mathf.Max(maxPlanAlive, alive);
            if (b.time >= nextSample)
            {
                LogPlan($"[Plan] b{b.taken + 1} t={nextSample} alive={alive} target={plan.TargetAlive(b.time)} actualTime={b.time:F2}");
                if (!b.arena && !b.march && b.taken == 0 && (nextSample == 90 || nextSample == 200 || nextSample == 300))
                    PlanShot("b1_" + nextSample);
                nextSample += 10;
            }
            if (!TakePlanShots) return;
            if (!b.arena && !b.march && b.time >= 300 && alive >= plan.Peak - 5) PlanShot(plan.Army.Replace("The ", "") + "_peak");
            if (shotCaptainFrom >= 0 && b.time - shotCaptainFrom < 12 && InFrame(b.kCaptain.name))
                PlanShot("captain_arrival");
            if (InFrame("Tomb-bearer") && !b.arena) PlanShot("tomb_bearer_hold");
            if (b.arena && b.Host && InFrame("Cinder Hurler")) PlanShot("cinder_seat_hurler");
        }

        void StagePlan()
        {
            planStaged = true;
            var map = GM.I.campaign;
            var p = map.Find(Arg("-autotestProvince") ?? "cold_harrow");
            if (p == null) throw new InvalidOperationException("Missing proof province");
            if (Arg("-r39army") is string army)
                p.army = new[] { BattlePlan.Muster, BattlePlan.Flood, BattlePlan.Rangers, BattlePlan.Guard }
                    .Single(x => string.Equals(x.Substring(4), army, StringComparison.OrdinalIgnoreCase));
            if (int.TryParse(Arg("-r39event"), out int evt)) p.eventName = BattlePlan.Events[evt];
            GameState.Provinces = map.Views();
            GameRequests.SelectProvince?.Invoke(p.id);
            if (int.TryParse(Arg("-r39risk"), out int mask))
                GameRequests.ChooseRisks?.Invoke(BattlePlan.Risks.Where((r, i) => (mask & (1 << i)) != 0).ToList());
            LogPlan($"[Plan] staged seed={Seed} province={p.id} mode={p.battle} army={p.army} event={p.eventName} risks={string.Join(",", p.risksTaken)}");
        }

        bool InFrame(string name)
        {
            var camera = Camera.main;
            if (!camera) return false;
            foreach (var e in Enemy.All)
            {
                if (!e || !e.Alive || e.inTell || e.kind.name != name) continue;
                var screen = camera.WorldToViewportPoint(e.Pos + Vector3.up);
                if (screen.z > 0 && screen.x > .08f && screen.x < .92f && screen.y > .16f && screen.y < .88f)
                    return true;
            }
            return false;
        }

        void PlanShot(string name)
        {
            if (!TakePlanShots || !planShots.Add(name)) return;
            if (Screen.width != 1920 || Screen.height != 1080)
                throw new InvalidOperationException($"Plan shot resolution {Screen.width}x{Screen.height}");
            Shot("plan_" + name);
        }

        static void LogPlan(FormattableString message) => Debug.Log(FormattableString.Invariant(message));

        void HeardPlanHerald(string kind, Vector3 where)
        {
            if (Battle.I) heard.Add((kind, where, Battle.I.time));
        }

        internal void PlanHerald(Battle b, BattlePlan.Beat beat)
        {
            if (PlanProof) LogPlan($"[Plan] herald b{b.taken + 1} kind={beat.kind} t={b.time:F2} where={beat.where:F1} source={beat.source}");
        }

        internal void PlanEvent(Battle b, BattlePlan.Beat beat, int spawned)
        {
            if (!PlanProof) return;
            string lead = "";
            if (beat.HasHerald)
            {
                int i = heard.FindIndex(h => h.kind == beat.kind && (beat.where - h.where).sqrMagnitude < .01f);
                float seconds = i < 0 ? -1 : b.time - heard[i].time;
                if (i >= 0) heard.RemoveAt(i);
                lead = FormattableString.Invariant($" lead={seconds:F2}");
            }
            if (beat.kind == "captain" && b.taken == 0) shotCaptainFrom = b.time;
            LogPlan($"[Plan] event b{b.taken + 1} kind={beat.kind} t={b.time:F2}{lead} source={beat.source} count={beat.count} spawned={spawned} shrineActive={b.shrineActive} where={beat.where:F1}");
        }

        internal void PlanSpawn(Battle b, Enemy e)
        {
            if (!PlanProof) return;
            if (b.spawningAmbient && b.time >= 60f)
            {
                ambientFrom60++;
                if (e.kind == b.kHeavy) heavyFrom60++;
            }
            if (e.kind == b.kCaptain)
                maxCaptains = Mathf.Max(maxCaptains, Enemy.All.Count(body => body && body.Alive && body.kind == b.kCaptain));
            if (b.spawnedByKind[e.kind.name] == 1 || e.kind == b.kCaptain || e.kind == b.kWarden || e.kind.name == "Tomb-bearer" || e.kind.name == "Slag Golem")
                LogPlan($"[Plan] spawn b{b.taken + 1} t={b.time:F2} kind={e.kind.name} model={e.model.key}");
        }

        internal void PlanUnpaidCaptain(Battle b, Enemy e)
        {
            if (PlanProof) LogPlan($"[Plan] extra captain t={b.time:F2} xp={e.xpWorth} serial={e.serial}");
        }

        internal void PlanArenaSpawn(Battle b, int wave, Enemy e)
        {
            if (!PlanProof) return;
            arenaSizes.TryGetValue(wave, out int n); arenaSizes[wave] = n + 1;
            if (!firstArenaBody)
            {
                firstArenaBody = true;
                LogPlan($"[Plan] arena first t={b.time:F2} wave={wave} kind={e.kind.name}");
            }
            if (e.kind.name is "Tomb-bearer" or "Slag Golem")
            {
                arenaHeavies.TryGetValue(wave, out int count); arenaHeavies[wave] = count + 1;
                LogPlan($"[Plan] arena heavy wave={wave} kind={e.kind.name} model={e.model.key}");
            }
        }

        internal void PlanResult(Battle b, RunResult r)
        {
            if (!PlanProof) return;
            var plan = BattlePlan.Current;
            int Count(EnemyKind k) => b.spawnedByKind.TryGetValue(k.name, out int n) ? n : 0;
            LogPlan($"[Plan] result b{b.taken + 1} won={r.won} peak={Mathf.Max(maxPlanAlive, b.peakAlive)} cap={plan.Peak} levels={r.level - b.entryLevel} captains={Count(b.kCaptain)} hurlers={Count(EnemyKind.CinderHurler)} risks={plan.RiskCount}");
            LogPlan($"[Plan] composition ambientFrom60={ambientFrom60} heavyFrom60={heavyFrom60} maxLiveCaptains={maxCaptains} gifts={b.gifts.Held.Count}");
            Debug.Log("[Plan] kinds " + string.Join(" | ", b.spawnedByKind.OrderBy(k => k.Key).Select(k => k.Key + "=" + k.Value)));
            if (b.arena)
                Debug.Log("[Plan] arena waves " + string.Join(" ", arenaSizes.OrderBy(x => x.Key).Select(x => $"{x.Key}={x.Value}")) +
                    " heavies " + string.Join(" ", arenaHeavies.OrderBy(x => x.Key).Select(x => $"{x.Key}={x.Value}")));
            GameEvents.Herald -= HeardPlanHerald;
        }

        internal void PlanIron(int earned, int before, int after)
        {
            if (PlanProof) LogPlan($"[Plan] iron base={earned} bonus={after - before} total={earned + after - before} risks={BattlePlan.Current.RiskCount} walletBeforeBonus={before} walletAfter={after}");
        }
    }
}
