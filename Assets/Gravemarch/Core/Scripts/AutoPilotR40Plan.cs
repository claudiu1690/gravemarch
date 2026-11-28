using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallPurgePlanProof()
        {
            if (!Requested() || Arg("-r40plan") == null) return;
            var host = new GameObject("Purge plan proof");
            DontDestroyOnLoad(host);
            host.AddComponent<PurgePlanProof>();
        }

        internal void SelectProofLord(string id) => wantProvince = id;
    }

    sealed class PurgePlanProof : MonoBehaviour
    {
        bool started, live, captainSeen, emptySeen, done;
        string output;
        float deadline;

        void Awake() => deadline = Time.realtimeSinceStartup + 180f;

        void LateUpdate()
        {
            if (done) return;
            try
            {
                if (Time.realtimeSinceStartup > deadline) throw new TimeoutException("Purge proof timed out");
                if (!started && AutoPilot.I && GM.I && !GM.I.LoadingScene && GameState.Flow == FlowState.ConquestMap)
                    StartOnMap();
                if (live && Battle.I && !Battle.I.over) ObserveLord(Battle.I);
            }
            catch (Exception e)
            {
                done = true;
                Debug.LogError("[PurgePlan] FAIL " + e);
                Application.Quit(2);
            }
        }

        static string Arg(string key)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, key);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        internal static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
        }

        void StartOnMap()
        {
            started = true;
            var map = GM.I.campaign;
            Check(map.mapSeed == AutoPilot.Seed, "Wrong campaign seed");
            Check(GameState.KindWord == "Purge", "Wrong Hold display word");
            string root = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "docs", "shots", "round40", "purge", "plan"));
            output = Path.GetFullPath(Arg("-autotest"));
            Check(output.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase), "Wrong proof directory");
            if (Arg("-r40plan") == "table")
            {
                var wide = map.Find("cold_harrow");
                var abbey = map.Find("vesper_abbey");
                var cinder = map.Find("emberford");
                // Encounters can swap at map creation. Stage the field on clones of the rolled provinces.
                foreach (var row in PurgePlanCases.Tables(wide, abbey, cinder)) Debug.Log("[PurgePlan] " + row);
                foreach (var p in map.provinces.Where(p => !p.start && !p.stronghold && p.battle == "Hold").OrderBy(p => p.id, StringComparer.Ordinal))
                    Debug.Log("[PurgePlan] seed=" + map.mapSeed + " province=" + p.id + " " + PurgePlanCases.Print("map", BattlePlan.For(7, p)));
                var rows = PurgePlanCases.LegacyRows().ToArray();
                File.WriteAllLines(Path.Combine(output, "legacy-plans.txt"), rows);
                Debug.Log($"[PurgePlan] TABLE PASS seed={map.mapSeed} legacyRows={rows.Length}");
                done = true;
                Application.Quit(0);
                return;
            }

            Check(Arg("-r40plan") == "lord", "Expected table or lord");
            var lord = map.provinces.Where(p => !p.stronghold && !p.held && p.battle == "Hold" && p.kind == "Lord")
                .OrderBy(p => p.battleScene == "Battle_VesperAbbey" || p.battleScene == "Battle_Cinderwick")
                .ThenBy(p => p.id, StringComparer.Ordinal).First();
            AutoPilot.I.SelectProofLord(lord.id);
            Debug.Log($"[PurgePlan] playing seed={map.mapSeed} Lord={lord.id} scene={lord.battleScene}");
            deadline = Time.realtimeSinceStartup + 1500;
            live = true;
            Battle.Finished += FinishedLord;
        }

        void ObserveLord(Battle battle)
        {
            var plan = BattlePlan.Current;
            if (!plan.IsPurge || !battle.lordDuel) return;
            if (!captainSeen && GameState.CaptainCame && Enemy.All.Any(e => e && e.Alive && e.kind == battle.kCaptain))
            {
                Check(battle.duelPhase == 0 && GameState.FieldRoll == plan.Roll, "Captain arrived outside the field phase");
                Check(battle.kills >= Mathf.CeilToInt(plan.Roll * BattlePlan.CaptainShare), "Captain arrived before three quarters");
                captainSeen = true;
                Debug.Log($"[PurgePlan] captain seed={AutoPilot.Seed} roll={plan.Roll} kills={battle.kills} left={GameState.FieldLeft}");
                ScreenCapture.CaptureScreenshot(Path.Combine(output, "captain.png"));
            }
            if (battle.reaping != null && battle.reaping.started) Check(GameState.CaptainCame, "Reaping before the captain");
            if (captainSeen && !emptySeen && GameState.FieldLeft == 0 && battle.kills >= plan.KillsToWin - 1 &&
                !Enemy.All.Any(e => e && e.Alive && e != battle.lord))
            {
                Check(battle.reaping != null && battle.reaping.started && battle.reaping.kills > 0, "Missing Reaping tally");
                Check(battle.places && battle.places.shrines.Count == plan.beats.Count(x => x.kind == "shrine")
                    && battle.places.shrines.All(s => s.guardsSlain == s.shrineBeat.guards && s.view.state == "taken"),
                    "Field cleared without eight credited guard kills per shrine");
                emptySeen = true;
                Debug.Log($"[PurgePlan] empty seed={AutoPilot.Seed} fieldLeft=0 others=0 kills={battle.kills} reaped={battle.reaping.kills} shrinesTaken={battle.places.shrines.Count}");
            }
            if (battle.duelPhase == 0) return;
            Check(emptySeen, "Duel before a cleared field and all required field kills");
            if (battle.duelPhase != 2 || !battle.lord || !battle.lord.Alive) return;
            Check(!Enemy.All.Any(e => e && e.Alive && e != battle.lord), "An enemy joined the Lord duel");
            Debug.Log($"[PurgePlan] DUEL PASS seed={AutoPilot.Seed} lord={battle.lord.kind.name} others=0");
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "duel.png"));
            live = false;
            // Let the stock bot finish so the captures are flushed before the player exits.
        }

        void FinishedLord(RunResult result)
        {
            if (live || !emptySeen)
            {
                done = true;
                Debug.LogError("[PurgePlan] FAIL battle ended before an observed Lord duel");
                Application.Quit(2);
            }
            else done = true;
        }

        void OnDestroy() => Battle.Finished -= FinishedLord;
    }

    static class PurgePlanCases
    {
        static void Check(bool ok, string reason) => PurgePlanProof.Check(ok, reason);

        static Campaign.Province Plain(Campaign.Province source, string scene)
        {
            var p = source.Clone();
            p.start = p.held = p.stronghold = false;
            p.battle = "Hold";
            p.kind = "Treasure";
            p.battleScene = scene;
            p.army = BattlePlan.Muster;
            p.eventName = "";
            p.skulls = 0;
            p.risksTaken.Clear();
            return p;
        }

        internal static string Print(string tag, BattlePlan plan)
        {
            var captain = plan.beats.Single(x => x.kind == "captain" && !x.placed);
            var places = plan.beats.Where(x => x.placed).Select(x => $"{x.kind}x{x.count}+{x.guards}g({x.source}/{x.station})").ToList();
            if (plan.Camp) places.Add("reliquaryx1+8g");
            string packs = string.Join(",", plan.PackSizes.GroupBy(i => i).Select(g => $"{g.Count()}x{g.Key}"));
            var roster = plan.PackMembers.SelectMany(pack => pack).ToArray();
            string members = string.Join(",", roster.GroupBy(m => m).OrderBy(g => g.Key).Select(g => $"{g.Key}x{g.Count()}"));
            int rosterHash = roster.Aggregate(17, (hash, m) => unchecked(hash * 31 + (int)m));
            return FormattableString.Invariant(
                $"{tag} b={plan.Number} army={plan.Army} event={plan.Event} riskCount={plan.RiskCount} roll={plan.Roll} standing={plan.Standing} secondLine={plan.Roll-plan.Standing} openingGroups={plan.OpeningGroupBodies} packs={packs} members={members} rosterHash={rosterHash:X8} spacing={plan.PackSpacing:0}m placed={string.Join(",", places)} rangers={plan.RangersPerPack}/{plan.RangersEvery} wraithEvery={plan.WraithEvery} heavy={plan.HeavyShare:0.00} runners={plan.RunnerShare:0.00} arrival={captain.count}+{captain.guards}g@{captain.share:0.00} calls={string.Join(",", plan.CallSizes)} killsToWin={plan.KillsToWin} final={plan.beats.Last().kind} clockBeats={plan.beats.Count(x => x.at >= 0 || x.heraldAt >= 0)}");
        }

        static void Verify(BattlePlan p)
        {
            Check(p.IsPurge && p.beats.All(x => x.at == -1 && x.heraldAt == -1), "Clock in Purge");
            Check(p.PackSizes.Sum() == p.Roll && p.PackSizes.All(i => i >= p.PackMin && i <= p.PackMax)
                && p.PackSizes.SequenceEqual(p.PackSizes.OrderBy(i => i)), "Pack size, order or roll");
            var members = p.PackMembers.SelectMany(pack => pack).ToArray();
            Check(p.PackSizes.SequenceEqual(p.PackMembers.Select(pack => pack.Length)), "Missing pack members");
            Check(members.Count(m => m == BattlePlan.Member.Heavy) == Mathf.RoundToInt(p.Roll * p.HeavyShare)
                && members.Count(m => m == BattlePlan.Member.Runner) == Mathf.RoundToInt(p.Roll * p.RunnerShare), "Member shares");
            for (int i = 0; i < p.PackMembers.Length; i++)
            {
                var pack = p.PackMembers[i];
                int rangers = p.RangersEvery > 0 && (i + 1) % p.RangersEvery == 0 ? p.RangersPerPack : 0;
                int wraiths = p.WraithEvery > 0 && (i + 1) % p.WraithEvery == 0 ? 1 : 0;
                Check(pack.Count(m => m == BattlePlan.Member.Ranger) == rangers
                    && pack.Count(m => m == BattlePlan.Member.Wraith) == wraiths, "Ranged pack cadence");
            }
            Check(p.Standing <= p.Roll && p.Standing <= 110 && p.TargetAlive(0) == 0 && p.TargetAlive(360) == 0 && !p.TwoSides, "Crowd curve");
            var arrival = p.beats.Single(x => x.kind == "captain" && !x.placed);
            Check(arrival.station == "gate" && p.beats.Where(x => x.placed).All(x => x.station != null)
                && p.beats.Where(x => x.kind == "warden").All(x => x.station == "placeMiddle")
                && p.beats.Where(x => x.kind == "elites").All(x => x.station == "farThird"), "Named positions");
            Check(BattlePlan.CallHealthShares.SequenceEqual(new[] {.8f,.6f,.4f,.2f})
                && BattlePlan.FirstCallDistance == 15f && BattlePlan.CallRadius == 4f, "Call triggers");
            Check(arrival.share == .75f && p.beats.Single(x => x.kind == "act2").share == .4f
                && p.beats.Single(x => x.kind == "act3").onCaptainArrival && p.beats.Single(x => x.kind == "reaping").onCaptainArrival, "Act and Reaping triggers");
            Check(p.beats.All(x => x.placed || x.share >= 0 || x.onCaptainArrival || x.afterClear)
                && p.beats.Last().afterClear && !p.beats.Any(x => x.kind == "surge"), "Unbound or clock encounter");
            Check(p.beats.Where(x => x.kind == "shrine").All(x => x.placed && x.guards == 8 && x.shrineGuards != null), "Guarded shrine");
            Check(p.beats.Where(x => x.kind == "captain" && x.placed).All(x => x.guards == 4), "Placed captain escort");
            Check(p.Calls == 5 && p.CallSizes.Length == 5 && p.KillsToWin ==
                p.Roll + arrival.count + arrival.guards + p.CallSizes.Sum() + (p.beats.Last().kind == "lord" ? 1 : 0), "Kill ledger");
        }

        internal static IEnumerable<string> Tables(Campaign.Province field, Campaign.Province abbey, Campaign.Province cinder)
        {
            var wide = Plain(field, "Battle_ColdHarrow");
            var roads = new[] { Plain(abbey, "Battle_VesperAbbey"), Plain(cinder, "Battle_Cinderwick") };
            int[] rolls = { 80, 100, 120, 144 }, standing = { 80, 90, 100, 104 }, narrow = { 24, 30, 34, 36 };
            int[] kills = { 123, 153, 173, 207 }, calls = { 8, 10, 10, 12 }, spacing = { 13, 13, 15, 17 };
            for (int n = 1; n <= 7; n++)
            {
                int i = Math.Min(n, 4) - 1;
                foreach (var site in new[] { wide, roads[0], roads[1] })
                {
                    bool road = site != wide;
                    var p = BattlePlan.For(n, site);
                    Verify(p);
                    Check(p.Roll == rolls[i] && p.Standing == (road ? narrow[i] : standing[i]) && p.KillsToWin == kills[i]
                        && p.CallSizes.All(s => s == calls[i]) && p.PackSpacing == (road ? n < 4 ? 11 : 13 : spacing[i]), "Numbers b" + n);
                    Check(p.beats.Count(x => x.kind == "shrine") == (n < 3 ? 1 : 2)
                        && p.beats.Count(x => x.kind == "warden" && x.placed && x.guards == 8) == (n < 2 ? 0 : 1)
                        && p.beats.Count(x => x.kind == "elites" && x.placed && x.count >= 2 && x.count <= 4) == (n < 3 ? 0 : 2)
                        && p.beats.Count(x => x.kind == "captain" && x.placed) == (n < 5 ? 0 : 1), "Placed roster b" + n);
                    if (n == 1) Check(p.PackSizes.Count(s => s == 1) == 20 && p.PackSizes.Count(s => s == 2) == 18 && p.PackSizes.Count(s => s == 3) == 8, "Opening packs");
                    if (n >= 4) Check(p.PackSizes.Length == 36, "Late packs");
                    yield return Print(site.battleScene, p);
                }
            }

            foreach (string army in new[] { BattlePlan.Muster, BattlePlan.Flood, BattlePlan.Rangers, BattlePlan.Guard })
            {
                var site = wide.Clone(); site.army = army;
                var p = BattlePlan.For(7, site); Verify(p);
                switch (army)
                {
                    case BattlePlan.Flood:
                        Check(p.Roll == 173 && p.PackMin == 5 && p.PackMax == 8 && p.RangersEvery == 0 && p.RunnerShare == 0 && p.HeavyShare == 0, "Flood"); break;
                    case BattlePlan.Rangers:
                        Check(p.Roll == 94 && p.RangersEvery == 1 && p.RangersPerPack == 2, "Rangers"); break;
                    case BattlePlan.Guard:
                        Check(p.Roll == 108 && p.HeavyShare == .3f && p.beats.Single(x => x.kind == "captain" && !x.placed).count == 2
                            && p.beats.Count(x => x.kind == "heavy" && x.placed) == 1, "Guard"); break;
                    default:
                        Check(p.Roll == 144 && p.RangersEvery == 3 && p.RangersPerPack == 1 && p.HeavyShare == .12f && p.RunnerShare == .25f, "Muster"); break;
                }
                yield return Print("army", p);
            }

            foreach (string evt in BattlePlan.Events)
            {
                var site = wide.Clone(); site.eventName = evt;
                var p = BattlePlan.For(7, site); Verify(p);
                switch (evt)
                {
                    case BattlePlan.SecondSurge:
                        Check(p.CallSizes.SequenceEqual(new[] {24,12,24,12,12}) && BattlePlan.MapLine(evt, site) == "The captain calls twice as many.", "Second Surge"); break;
                    case BattlePlan.RunnerPacks:
                        Check(p.beats.Count(x => x.kind == "runners" && x.placed && x.count == 10) == 3, "Runner Packs"); break;
                    case BattlePlan.CaptainsGuard:
                        Check(p.beats.Single(x => x.kind == "captain" && !x.placed).guards == 8, "Captain's Guard"); break;
                    case BattlePlan.RestlessShrine:
                        Check(p.beats.Count(x => x.kind == "shrine") == 3, "Restless Shrine"); break;
                }
                yield return Print("event", p);
            }

            for (int mask = 0; mask < 4; mask++)
                for (int skulls = 0; skulls <= 2; skulls++)
                {
                    var site = wide.Clone(); site.eventName = BattlePlan.RestlessShrine; site.skulls = skulls;
                    site.risksTaken.AddRange(BattlePlan.Risks.Where((risk, i) => (mask & (1 << i)) != 0));
                    var p = BattlePlan.For(7, site); Verify(p);
                    Check(p.RiskCount == site.risksTaken.Count && p.beats.Count(x => x.kind == "shrine") == ((mask & 1) == 0 ? 3 : 0)
                        && p.beats.Count(x => x.placed && x.kind == "captain" && x.source == BattlePlan.TwoCaptains) == ((mask & 2) == 0 ? 0 : 2)
                        && p.beats.Count(x => x.kind == "captain" && x.placed && x.source == "skull") == (skulls > 0 ? 1 : 0)
                        && p.beats.Count(x => x.kind == "elites" && x.placed && x.source == "skull") == (skulls == 2 ? 1 : 0), "Risk / skull stacking");
                    yield return Print($"riskMask={mask} skulls={skulls}", p);
                }

            foreach (int n in new[] { 10, 15 })
            {
                var p = BattlePlan.For(n, wide); Verify(p);
                Check(p.Roll == 144 && p.WraithEvery == 5 && p.HeavyShare == (n == 15 ? .24f : .12f)
                    && p.beats.Count(x => x.kind == "captain" && x.placed) == n / 5, "Late kinds and captains");
                yield return Print("late", p);
            }
            var lord = wide.Clone(); lord.kind = "Lord";
            var duel = BattlePlan.For(7, lord); Verify(duel);
            Check(duel.Roll == 115 && duel.beats.Last().kind == "lord" && duel.beats.Last().afterClear, "Lord after clear");
            yield return Print("lord", duel);
        }

        internal static IEnumerable<string> LegacyRows()
        {
            foreach (int n in Enumerable.Range(1, 7))
                foreach (string mode in new[] { "March", "Arena", "Keep" })
                    foreach (string army in new[] { BattlePlan.Muster, BattlePlan.Flood, BattlePlan.Rangers, BattlePlan.Guard })
                        foreach (string evt in new[] { "", BattlePlan.RunnerPacks, BattlePlan.CaptainsGuard })
                        {
                            var site = new Campaign.Province { battle = mode == "Keep" ? "Hold" : mode, stronghold = mode == "Keep",
                                kind = mode == "Keep" ? "Boss" : "Treasure", army = army, eventName = evt };
                            var p = BattlePlan.For(n, site);
                            Check(!p.IsPurge, "Purge leaked into " + mode);
                            string beats = string.Join(",", p.beats.Select(x => $"{x.kind}@{x.at:0}/{x.count}/{x.source}/{x.HasHerald}"));
                            string targets = string.Join(",", new[] { 0,30,90,200,300 }.Select(t => p.TargetAlive(t)));
                            yield return $"{n}|{mode}|{army}|{evt}|{p.Army}|{p.Event}|{p.Peak}|{p.TwoSides}|{p.Camp}|{p.Altar}|{p.GuardChoice}|{p.RiskCount}|{targets}|{beats}";
                        }
        }
    }
}
