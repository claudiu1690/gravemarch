using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        readonly string purgeProof = Arg("-purgeproof");
        internal static readonly bool PurgeLoad = Requested() && Arg("-purgeproof") == "fps";
        readonly bool purgeShots = ArgInt("-purgeshots", 0) == 1;
        Battle.FieldPack filmedPurgePack;
        int filmedPulls;
        float filmBegan = -1, proofScale = 1f;
        int scaleApplications;
        readonly HashSet<string> purgePictures = new();
        static void ProofLine(FormattableString row) => Debug.Log("[Purge] " + FormattableString.Invariant(row));

        internal Campaign.Province PurgeProofProvince(Campaign.Province province)
        {
            if (purgeProof == null || province == null) return province;
            var row = province.Clone();
            row.army = BattlePlan.Muster; row.eventName = "";
            row.risksTaken.Clear(); row.kind = "Treasure";
            return row;
        }

        internal void DrivePurge(Hero h, Battle b)
        {
            if (b.over || b.duelPhase != 0 || GameState.Flow != FlowState.Battle) return;
            if (plan == "idle" && purgeProof == null) return;
#if GM_DEBUG
            if (PassiveForLoss) return;
#endif
            var it = h.intent;
            it.Clear();
            if (PurgeLoad) { Hero.Manual = true; return; }
            Hero.Manual = false;
            bool film = purgeProof == "film";
            if (film && filmedPurgePack == null)
                filmedPurgePack = b.field.Where(g => g.Living == 2 && !g.captain)
                    .OrderBy(g => b.nav.PathDist(g.home)).FirstOrDefault();
            if (film && (filmBegan < 0 || b.OpeningAge - filmBegan < 2f || filmedPurgePack == null || filmedPurgePack.Living == 0)) return;
            if (h.Hp < h.HpMax * .45f && h.Flasks > 0) it.flask = true;

            // Keep walking to the same visible encounter; reassess when a nearer fight
            // starts or a pack leashes. Once the captain arrives his guard is a real target too.
            if (!botQuarry || botQuarry.serial != botLife || !botQuarry.Alive || Time.time >= repath)
            {
                float best = float.PositiveInfinity;
                botQuarry = null;
                foreach (var e in Enemy.All)
                {
                    if (!e || !e.Alive || e.inTell || e.returningHome || film && e.pack != filmedPurgePack) continue;
                    float score = b.nav.PathDist(e.Pos);
                    if (e.pack != null && !e.pack.alert) score += 150f;
                    if (score < best) { botQuarry = e; best = score; }
                }
                repath = Time.time + .45f;
                botStep = 0; botRoute.Clear();
                if (!botQuarry) return;
                botLife = botQuarry.serial;
                if (!b.FieldClear(h.transform.position, botQuarry.Pos))
                    b.FieldRoute(h.transform.position, botQuarry.Pos, botRoute);
            }
            var pos = h.transform.position;
            var heading = OpeningFlat(botQuarry.Pos - pos);
            h.aimPoint = botQuarry.Pos; h.hasAimPoint = true; it.aim = heading.normalized;
            if (heading.sqrMagnitude > .1f)
                GM.I.rig.yaw = Mathf.MoveTowardsAngle(GM.I.rig.yaw, Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg, 100f * Time.deltaTime);
            if (botQuarry.state == Enemy.State.Tell && !NoRoll && h.Dodges > 0 && heading.sqrMagnitude < 12f &&
                botQuarry.timer >= botQuarry.hitTime - .28f)
            {
                it.move = Vector3.Cross(Vector3.up, it.aim); it.dodge = true;
                return;
            }
            if (heading.sqrMagnitude <= 2.9f) return;
            while (botStep < botRoute.Count && OpeningFlat(botRoute[botStep] - pos).sqrMagnitude < .38f) botStep++;
            if (botStep < botRoute.Count) heading = OpeningFlat(botRoute[botStep] - pos);
            it.move = heading.normalized;
        }

        bool scouting;
        internal void ScoutPurge(Battle b)
        {
            if (!scouting && !PurgeLoad && purgeProof != "film" && plan != "idle") StartCoroutine(ScoutEmptyField(b));
        }

        IEnumerator ScoutEmptyField(Battle b)
        {
            scouting = true;
            var eof = new WaitForEndOfFrame();
            var route = new List<Vector3>();
            int step = 0;
            while (b && Hero.I && !b.over && b.SecondLine > 0 && GameState.FieldLeft == b.SecondLine)
            {
                yield return eof;
                if (!b || !Hero.I || b.over || GameState.Flow != FlowState.Battle || GameState.FieldLeft != b.SecondLine) break;
                var h = Hero.I;
                var p = h.transform.position;
                if (step >= route.Count) { b.FieldRoute(p, b.ScoutPoint(p), route); step = 0; }
                while (step < route.Count && OpeningFlat(route[step] - p).sqrMagnitude < .38f) step++;
                if (step < route.Count) h.intent.move = OpeningFlat(route[step] - p).normalized;
            }
            scouting = false;
        }

        IEnumerator PurgeProof()
        {
            var frameEnd = new WaitForEndOfFrame();
            // Keep the gameplay camera for this proof. The old Hold runner cuts to its
            // own high views and Warden close-ups even during a new encounter.
            r33Hooked = true;
            r33Shot.UnionWith(new[] { "warden", "0030", "0200", "end", "altar" });
            string requestedScale = Arg("-proofscale");
            if (requestedScale != null && (!Requested() || purgeProof != "run" ||
                !float.TryParse(requestedScale, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out proofScale) ||
                float.IsNaN(proofScale) || float.IsInfinity(proofScale) || proofScale < 1f))
            { FailPurge("proofscale requires an autotest hunt and a finite number >= 1"); yield break; }
            double deadline = Time.realtimeSinceStartupAsDouble + 150;
            while (GameState.Flow != FlowState.Battle || !Battle.I || !Hero.I || GM.I.LoadingScene)
            {
                if (Time.realtimeSinceStartupAsDouble >= deadline) { FailPurge("battle did not start"); yield break; }
                yield return null;
            }
            var b = Battle.I;
            if (!b.purge || Screen.width != 1920 || Screen.height != 1080)
            { FailPurge("expected a planned Purge at 1920x1080"); yield break; }
            if (PurgeLoad) { yield return PurgeFrameTimes(b); yield break; }
            // The placement search uses the opening camera pose. Check the first
            // presented frame independently against the player's actual camera.
            do { yield return frameEnd; } while (b.OpeningAge <= 0f);
            int visibleEntry = b.field.Count(g => g.entryPack &&
                g.members.Any(e => e && e.Alive && e.pack == g && Battle.FieldVisible(e.Pos)));
            b.entryRosterOk &= visibleEntry == 2;
            ProofLine($"entryView age={b.OpeningAge:F3} visiblePacks={visibleEntry} expected=2");
            if (purgeProof == "film")
            {
                filmBegan = b.OpeningAge;
                Time.captureFramerate = 30;
                Directory.CreateDirectory(Path.Combine(dir, "frames"));
                for (int i = 0; i < 450; i++)
                {
                    yield return frameEnd;
                    SaveFieldFrame(Path.Combine("frames", $"frame_{i:D4}.jpg"), true);
                }
                ProofLine($"film frames=450 fps=30 pulls={filmedPulls} target={filmedPurgePack?.id ?? -1} cleared={filmedPurgePack?.Living == 0}");
                if (filmedPulls != 1 || filmedPurgePack == null || filmedPurgePack.Living != 0 || errors.Count > 0)
                    FailPurge("film must show one complete pack pull");
                else Application.Quit(0);
                yield break;
            }
            ProofLine($"clock scale={proofScale:F2} times=game");
            try
            {
                while (b && !b.over)
                {
                    // The game owns pause, hit-stop and picker transitions. Reapply only
                    // when the game has explicitly resumed ordinary speed.
                    if (proofScale != 1f && Time.timeScale == 1f && GameState.Flow == FlowState.Battle)
                    { Time.timeScale = proofScale; scaleApplications++; }
                    yield return frameEnd;
                    if (!b || !purgeShots || GameState.Flow != FlowState.Battle) continue;
                    CapturePurge(b, "005", b.OpeningAge >= 5);
                    CapturePurge(b, "120", b.OpeningAge >= 120);
                    CapturePurge(b, "arrival", b.arrivalAge >= 0);
                    CapturePurge(b, "call", b.callsRaised > 0);
                    CapturePurge(b, "last_eight", b.lastMarch);
                }
            }
            finally
            {
                if (proofScale > 1f && Time.timeScale == proofScale) Time.timeScale = 1f;
            }
        }

        void CapturePurge(Battle b, string name, bool due)
        {
            if (!due || !purgePictures.Add(name)) return;
            SaveFieldFrame("purge_" + name + ".png", false);
            ProofLine($"shot name={name} age={b.OpeningAge:F3} left={GameState.FieldLeft} calls={b.callsRaised}");
        }

        IEnumerator PurgeFrameTimes(Battle b)
        {
            var eof = new WaitForEndOfFrame();
            Time.captureFramerate = 0;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            do
            {
                nextShot = float.PositiveInfinity;
                yield return eof;
            } while (b.OpeningAge < 6 || Time.realtimeSinceStartup - lastShotAt < .75f);
            int shotsAtStart = shots;
            var samples = new List<double>(3000);
            double first = Time.realtimeSinceStartupAsDouble, previous = first;
            int minStanding = int.MaxValue, maxStanding = 0;
            do
            {
                yield return eof;
                double now = Time.realtimeSinceStartupAsDouble;
                samples.Add(now - previous); previous = now;
                int standing = b.FieldIdle;
                minStanding = Mathf.Min(minStanding, standing); maxStanding = Mathf.Max(maxStanding, standing);
            } while (previous - first < 20);
            samples.Sort();
            int slowCount = Mathf.Max(1, Mathf.CeilToInt(samples.Count * .01f));
            double avg = samples.Count / (previous - first), low = slowCount / samples.Skip(samples.Count - slowCount).Sum();
            int sampleShots = shots - shotsAtStart;
            bool pass = minStanding == 104 && maxStanding == 104 && avg >= 60 && low >= 50 &&
                sampleShots == 0 && errors.Count == 0;
            ProofLine($"fps scene={SceneManager.GetActiveScene().name} radius={b.fieldRadius:F1} width={Screen.width} height={Screen.height} standingMin={minStanding} standingMax={maxStanding} seconds={previous - first:F3} frames={samples.Count} sampleShots={sampleShots} average={avg:F2} low1={low:F2} errors={errors.Count} pass={pass}");
            Application.Quit(pass ? 0 : 1);
        }

        static void FailPurge(string reason)
        {
            Debug.LogError("[Purge] FAIL " + reason);
            Application.Quit(1);
        }

        internal void PurgeResult(Battle b, RunResult result)
        {
            if (purgeProof != "run") return;
            var p = BattlePlan.Current;
            int levels = result.level - b.entryLevel;
            float life = b.slainAge - b.arrivalAge, cleanup = b.clearAge - b.slainAge;
            int plannedPicks = BuildData.BattlePicks(b.taken);
            float mean = b.FieldGapCount > 0 ? b.GapSum / b.FieldGapCount : 0;
            bool pacing = result.time >= 300 && result.time <= 360 && life >= 60 && life <= 120 && cleanup >= 0 && cleanup < 75;
            bool threshold = b.rollAtHerald == Mathf.CeilToInt(p.Roll * BattlePlan.CaptainShare) &&
                b.arrivalAge >= b.shareAge && b.shareAge >= 0;
            bool gaps = b.FieldGapCount > 0 && mean <= 5 && b.gapsOverEight * 3 <= b.FieldGapCount && b.LongestGap <= 12;
            bool roster = b.entryRosterOk && result.won && b.PlacedDead == p.Roll && b.SecondLine == 0 && GameState.FieldLeft == 0 &&
                b.callsRaised == p.Calls && b.summoned == p.CallSizes.Sum() && b.peakAlive <= b.crowdCap &&
                p.PackSpacing >= 12f && b.nearestCallBody >= 2.749f && b.badPlacements == 0 && b.offscreenWakes == 0;
            bool pulls = b.LargestPull > 0 && b.LargestPull <= p.PackMax && (p.Number != 1 || b.quietChasingPeak <= 4);
            bool count = result.kills == p.KillsToWin;
            bool xp = p.Number == 1 ? levels >= 9 && levels <= 12 : Mathf.Abs(levels - plannedPicks) <= 1;
            int sites = p.beats.Count(beat => beat.kind == "shrine");
            int claimed = b.places ? b.places.shrines.Count(site => site.shrineBeat != null &&
                site.guardsSlain == site.shrineBeat.guards && site.view.state == "taken") : 0;
            ProofLine($"rewards shrines={claimed}/{sites} killXp={b.HoldKillXp} depthXp={b.DepthBonusXp} levels={levels} target={plannedPicks}");
            bool reaped = result.reapKills == result.kills - b.killsAtArrival;
            ProofLine($"reaping actual={result.reapKills} sinceArrival={result.kills - b.killsAtArrival} plan={(b.FixturePlan ? "fixture" : "merged")} match={reaped}");
            bool shotsOk = !purgeShots || purgePictures.Count == 5;
            ProofLine($"gaps count={b.FieldGapCount} mean={mean:F3} over8={b.gapsOverEight} max={b.LongestGap:F3} pass={gaps}");
            ProofLine($"result seed={Seed} scene={SceneManager.GetActiveScene().name} battle={p.Number} scale={proofScale:F2} scaleApplications={scaleApplications} win={result.won} total={result.time:F3} threshold={b.shareAge:F3} arrival={b.arrivalAge:F3} life={life:F3} cleanup={cleanup:F3} clear={b.clearAge:F3} rollDead={b.PlacedDead} kills={result.kills} planKills={p.KillsToWin} thresholdKills={b.rollAtHerald} levels={levels} plannedLevels={plannedPicks} levelsAtArrival={b.levelsAtArrival} largestPull={b.LargestPull} quietChasing={b.quietChasingPeak} peak={b.peakAlive} nearestSummon={b.nearestCallBody:F2} unsafePlacements={b.badPlacements} offscreenWakes={b.offscreenWakes} calls={b.callsRaised} summoned={b.summoned} liveCalls={b.liveCaptainCalls} guardBlocks={b.guardBlocks}");
            ProofLine($"checks roster={roster} pacing={pacing} threshold={threshold} clock={proofScale == 1f || scaleApplications > 0} gaps={gaps} pulls={pulls} levelUps={xp} shrines={claimed == sites} table={count} reaping={reaped} shots={shotsOk} errors={errors.Count}");
        }
    }
}
