#if GM_SANDBOX
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        [Serializable] sealed class MarchBattleRecord
        {
            public int battle, stepIndex, entryLevel, entryXp, level, xp, wavesReached, picksMade;
            public float seconds, damageTaken, duelSeconds;
            public string battlefield, faction, stepKind, outcome;
            public string[] waveLog;
            public MarchWaveResult[] waves;
        }

        [Serializable] sealed class MarchWarning
        {
            public string message;
            public int count;
        }

        [Serializable] sealed class MarchReport
        {
            public int seed;
            public string outcome = "running";
            public List<MarchBattleRecord> battles = new();
            public List<string> screenshots = new();
            public List<string> errors = new();
            public List<MarchWarning> warnings = new();

            public void RecordWarning(string message)
            {
                var warning = warnings.Find(entry => entry.message == message);
                if (warning == null)
                    warnings.Add(new MarchWarning { message = message, count = 1 });
                else
                    warning.count++;
            }
        }

        readonly MarchReport marchReport = new();
        bool marchTesting;
        readonly bool forceMarchDeath = MarchRun.HasFlag("-marchdie");
        float marchDeadline;

        void InitMarchTest()
        {
            try
            {
                string output = GMMapUi.Argument("-marchtest");
                if (string.IsNullOrWhiteSpace(output)) throw new ArgumentException("-marchtest requires an output directory.");
                dir = Path.GetFullPath(output);
                Directory.CreateDirectory(dir);
                Seed = ArgInt("-seed", 7);
                marchReport.seed = Seed;
                rng = new System.Random(Seed);
                GM.I.SeedOffers(Seed);
                UnityEngine.Random.InitState(Seed);
                Application.runInBackground = true;
                Application.logMessageReceived += OnLog;
                marchTesting = true;
                WriteMarchReport();
            }
            catch (Exception ex) { StopMarchTest(ex.Message, 2); }
        }

        void WriteMarchReport()
        {
            marchReport.errors = errors;
            File.WriteAllText(Path.Combine(dir, "march-results.json"), JsonUtility.ToJson(marchReport, true));
        }

        Build previousBuild;
        string previousCards;

        internal void CheckMarchEntry(Hero hero)
        {
            if (!marchTesting) return;
            if (hero.Hp != hero.HpMax)
                StopMarchTest("battle started without full health", 2);
            else if (previousBuild != null && (previousBuild != Battle.Build ||
                previousCards != JsonUtility.ToJson(Carry.Capture(Battle.Build))))
                StopMarchTest("build changed between battles", 2);
        }

        internal void RecordMarchBattle(Battle battle, RunResult result)
        {
            if (!marchTesting) return;
            previousBuild = Battle.Build;
            previousCards = JsonUtility.ToJson(Carry.Capture(Battle.Build));
            var waves = battle.MarchWaveResults.ToArray();
            if (waves.Length > 0 && waves[waves.Length - 1].endReason == "in progress")
                waves[waves.Length - 1].endReason = result.won ? "battle ended" : "hero died";
            marchReport.battles.Add(new MarchBattleRecord
            {
                battle = MarchRun.Stage + 1, stepIndex = MarchRun.Stage, stepKind = MarchRun.Current.Kind.ToString(),
                battlefield = result.provinceName, faction = battle.faction,
                entryLevel = battle.entryLevel, entryXp = battle.entryXp, level = result.level, xp = Battle.Build.xp,
                wavesReached = battle.MarchWavesReached, seconds = result.time, damageTaken = result.damageTaken,
                waves = waves, duelSeconds = battle.MarchDuelSeconds,
                waveLog = battle.regent ? Battle.RegentLog.ToArray() : Battle.ArenaLog.ToArray(),
                picksMade = MarchRun.Picks, outcome = result.won ? "win" : "loss"
            });
            foreach (var w in waves)
            {
                if (w.endReason == "hero died") continue;
                string label = $"Step {MarchRun.Stage}, wave {w.wave}";
                if (w.spawns == 0 || w.minSpawnDistance < 6f)
                    errors.Add(label + " had no valid spawn stream or breached the 6 m minimum distance.");
                if (w.secondsWithZeroWithin10m >= .1f * w.seconds)
                    marchReport.RecordWarning(label + " spent at least 10% of combat time without an enemy within 10 m.");
                if (w.firstReachableWithin10mAt < 0f || w.firstReachableWithin10mAt > 3f || w.longestReachableGapAfterContact > 2f)
                    marchReport.RecordWarning(label + " missed the opening contact or reachable-target gap target.");
            }
            try { WriteMarchReport(); }
            catch (Exception ex) { StopMarchTest(ex.Message, 2); }
        }

        void StopMarchTest(string outcome, int code)
        {
            marchTesting = false;
            marchReport.outcome = outcome;
            try { if (!string.IsNullOrEmpty(dir)) WriteMarchReport(); }
            catch (Exception ex) { Debug.LogError("[March test] " + ex.Message); code = 2; }
            Debug.Log("[March test] " + outcome);
            Application.Quit(code);
        }

        IEnumerator MarchWatchdog()
        {
            while (marchTesting)
            {
                if (errors.Count != 0 || Time.realtimeSinceStartup > marchDeadline)
                {
                    StopMarchTest(errors.Count != 0 ? errors[0] : $"timeout in {GameState.Flow}, battle {MarchRun.Stage + 1}", 2);
                    yield break;
                }
                yield return null;
            }
        }

        IEnumerator MarchShot(string name)
        {
            yield return new WaitForEndOfFrame();
            Texture2D frame = null;
            try
            {
                frame = ScreenCapture.CaptureScreenshotAsTexture();
                if (!frame) throw new IOException("No rendered frame for " + name);
                File.WriteAllBytes(Path.Combine(dir, name + ".png"), frame.EncodeToPNG());
                marchReport.screenshots.Add(name + ".png");
            }
            catch (Exception ex) { StopMarchTest(ex.Message, 2); }
            finally { if (frame) Destroy(frame); }
        }

        IEnumerator PlayMarch()
        {
            Hero.AutoAim = true;
            marchDeadline = Time.realtimeSinceStartup + 120f;
            StartCoroutine(MarchWatchdog());
            bool breakShot = false, lordShot = false, keepShot = false, takenShot = false;
            bool wave1Shot = false, wave4Shot = false, forcedDeath = false;
            int stage = -1;
            while (marchTesting)
            {
                if (GM.I.LoadingScene) { yield return null; continue; }
                var flow = GameState.Flow;
                var battle = Battle.I;
                if (flow == FlowState.MarchResult)
                {
                    yield return new WaitForSecondsRealtime(.55f);
                    if (!GM.I.LastResult.won)
                    {
                        yield return MarchShot("death");
                        if (!marchTesting) yield break;
                        bool expected = wave1Shot && wave4Shot && forcedDeath && MarchRun.Stage == 1 && takenShot && breakShot &&
                            marchReport.screenshots.Contains("fork-1.png");
                        StopMarchTest(expected ? "forced death" : "loss", expected ? 0 : 1);
                    }
                    else if (wave1Shot && wave4Shot && !forceMarchDeath && marchReport.battles.Count == MarchRun.Route.Length && takenShot && breakShot &&
                        lordShot && keepShot && marchReport.screenshots.Contains("fork-1.png") && marchReport.screenshots.Contains("fork-2.png"))
                        StopMarchTest("win", 0);
                    else StopMarchTest("incomplete evidence", 2);
                    yield break;
                }
                if (flow == FlowState.MarchRoute)
                {
                    yield return new WaitForSecondsRealtime(.55f); // evidence after the road has finished drawing
                    if (MarchRun.Stage < 2) yield return MarchShot("fork-" + (MarchRun.Stage + 1));
                    if (!marchTesting) yield break;
                    int choices = MarchRun.Route[MarchRun.Stage + 1].Length;
                    int side = choices > 1 ? Seed & 1 : 0;
                    GM.I.ChooseMarchNode(side);
                }
                else if (!takenShot && flow == FlowState.MarchTravel && GM.I.MarchTakenVisible)
                {
                    yield return MarchShot("taken");
                    takenShot = true;
                }
                else if (flow == FlowState.LevelUp)
                {
                    yield return new WaitForSecondsRealtime(.9f);
                    if (MarchRun.BreakCard && !breakShot)
                    {
                        yield return MarchShot("break-pick");
                        breakShot = true;
                    }
                    if (marchTesting) Pick();
                }
                else if (flow == FlowState.Battle && battle && Hero.I)
                {
                    if (stage != MarchRun.Stage)
                    {
                        stage = MarchRun.Stage;
                        marchDeadline = Time.realtimeSinceStartup + (battle.regent ? 1500f : 720f);
                    }
                    if (forceMarchDeath && stage == 1 && battle.MarchWavesReached > 0)
                    {
                        if (!Hero.I.Dead)
                        {
                            Hero.I.Hp = 1;
                            Hero.I.TakeHit(Hero.I.HpMax * 4, null);
                            forcedDeath = Hero.I.Dead;
                        }
                    }
                    else if (GameState.SigilChoiceOpen) GameRequests.ResolveSigilChoice?.Invoke(true);
                    else
                    {
                        Drive(Hero.I);
                        // Turn the normal follow camera as a player would. Knight skills check what's on screen.
                        Vector3 aim = Hero.I.intent.aim;
                        if (aim.sqrMagnitude > .01f)
                        {
                            var rig = GM.I.rig;
                            float heading = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
                            rig.yaw = rig.highYaw = Mathf.MoveTowardsAngle(rig.yaw, heading, 240f * Time.deltaTime);
                        }
                    }
                    if (stage == 0 && battle.MarchWaveAge >= 10f)
                    {
                        if (battle.wave == 1 && !wave1Shot) { yield return MarchShot("wave1-busy"); wave1Shot = true; }
                        if (battle.wave == 4 && !wave4Shot) { yield return MarchShot("wave4-busy"); wave4Shot = true; }
                    }
                    if (!lordShot && battle.lord && battle.lord.Alive && battle.duelPhase == 2 && battle.time >= battle.lordSpawnAt + 1.5f)
                    {
                        yield return MarchShot("lord-battle"); lordShot = true;
                    }
                    if (!keepShot && battle.regent && battle.Regent && battle.time >= 4f)
                    {
                        yield return MarchShot("pale-keep"); keepShot = true;
                    }
                }
                yield return null;
            }
        }
    }
}
#endif
