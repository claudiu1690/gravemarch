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
            public int farSpawns;
            public float seconds, damageTaken, duelSeconds;
            public float averageFarDistance;
            public float entryLifePercent, minimumLifePercent, averageEnemiesWithin6m, secondsWithoutEnemyInReach;
            public string battlefield, scene, faction, stepKind, outcome;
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
                foreach (var step in MarchRun.Route)
                    foreach (var node in step)
                    {
                        if (node.Faction != "Cinder Host") continue;
                        if (node.Scene is not ("Battle_Scorchmoor" or "Battle_CinderSeat"))
                            throw new InvalidOperationException($"Cinder Host node {node.Name} uses a non-Host field, {node.Scene}.");
                        if (!Application.CanStreamedLevelBeLoaded(node.Scene))
                            throw new InvalidOperationException($"Missing march battlefield {node.Scene} for {node.Name} (Cinder Host).");
                    }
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
        float marchEntryLifePercent, marchMinimumLifePercent, marchSampleTime, marchEnemySeconds, marchIdleSeconds;

        internal void CheckMarchEntry(Hero hero)
        {
            if (!marchTesting) return;
            marchEntryLifePercent = marchMinimumLifePercent = Mathf.Clamp01(hero.Hp / hero.HpMax) * 100f;
            marchSampleTime = marchEnemySeconds = marchIdleSeconds = 0f;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (scene != MarchRun.Current.Scene)
                StopMarchTest($"March loaded {scene}, expected {MarchRun.Current.Scene}.", 2);
            else if (hero.Hp != (MarchRun.Stage == 0 ? hero.HpMax : Mathf.Clamp(GM.I.campaign.march.hp, 1f, hero.HpMax)))
                StopMarchTest("battle started with incorrect carried health", 2);
            else if (previousBuild != null && (previousBuild != Battle.Build ||
                previousCards != JsonUtility.ToJson(Carry.Capture(Battle.Build))))
                StopMarchTest("build changed between battles", 2);
        }

        void SampleMarchBattle(Battle battle, Hero hero)
        {
            marchMinimumLifePercent = Mathf.Min(marchMinimumLifePercent, Mathf.Clamp01(hero.Hp / hero.HpMax) * 100f);
            float elapsed = battle.time - marchSampleTime;
            if (elapsed <= 0f) return;
            marchSampleTime = battle.time;
            int nearby = 0;
            bool inReach = false;
            var position = hero.transform.position;
            float swing = hero.SwingReachForTrigger;
            foreach (var foe in Enemy.All)
            {
                if (!foe || !foe.Alive) continue;
                var offset = foe.Pos - position;
                float distanceSquared = offset.x * offset.x + offset.z * offset.z;
                if (distanceSquared <= 36f) nearby++;
                float reach = swing + foe.Radius;
                if (!inReach && distanceSquared <= reach * reach && !foe.inTell && !foe.warded &&
                    !(foe.state == Enemy.State.Rising && foe.timer < .25f) &&
                    (battle.nav == null || battle.nav.Clear(position, foe.Pos))) inReach = true;
            }
            marchEnemySeconds += nearby * elapsed;
            if (!inReach) marchIdleSeconds += elapsed;
        }

        internal void RecordMarchBattle(Battle battle, RunResult result)
        {
            if (!marchTesting) return;
            if (Hero.I) SampleMarchBattle(battle, Hero.I);
            previousBuild = Battle.Build;
            previousCards = JsonUtility.ToJson(Carry.Capture(Battle.Build));
            var waves = battle.MarchWaveResults.ToArray();
            int farSpawns = 0;
            float farMetres = 0f;
            foreach (var w in waves)
            {
                farSpawns += w.farSpawns;
                farMetres += w.farSpawns * w.averageFarDistance;
            }
            if (waves.Length > 0 && waves[waves.Length - 1].endReason == "in progress")
                waves[waves.Length - 1].endReason = result.won ? "battle ended" : "hero died";
            marchReport.battles.Add(new MarchBattleRecord
            {
                battle = MarchRun.Stage + 1, stepIndex = MarchRun.Stage, stepKind = MarchRun.Current.Kind.ToString(),
                battlefield = result.provinceName, scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                faction = battle.faction,
                entryLevel = battle.entryLevel, entryXp = battle.entryXp, level = result.level, xp = Battle.Build.xp,
                wavesReached = battle.MarchWavesReached, seconds = result.time, damageTaken = result.damageTaken,
                entryLifePercent = marchEntryLifePercent, minimumLifePercent = marchMinimumLifePercent,
                averageEnemiesWithin6m = marchSampleTime > 0f ? marchEnemySeconds / marchSampleTime : 0f,
                secondsWithoutEnemyInReach = marchIdleSeconds,
                farSpawns = farSpawns, averageFarDistance = farSpawns > 0 ? farMetres / farSpawns : 0f,
                waves = waves, duelSeconds = battle.MarchDuelSeconds,
                waveLog = battle.regent ? Battle.RegentLog.ToArray() : Battle.ArenaLog.ToArray(),
                picksMade = MarchRun.Picks, outcome = result.won ? "win" : "loss"
            });
            if (MarchRun.Stage == 0)
                foreach (var kind in battle.spawnedByKind.Keys)
                    if (kind != "Risen Soldier" && kind != "Grave Runner")
                        errors.Add($"Battle 1 spawned forbidden {kind}.");
            if (MarchRun.Stage == 0 && result.won && waves.Length != 4)
                errors.Add($"Battle 1 ended with {waves.Length} waves (expected 4).");
            foreach (var w in waves)
            {
                string label = $"Step {MarchRun.Stage + 1}, wave {w.wave}";
                bool clearedBySurvivors = w.spawns == 0 && w.kills >= w.killTarget &&
                    w.leftoversCarriedIn >= w.killTarget;
                if (MarchRun.Stage == 0)
                {
                    bool soldier = false, runner = false;
                    foreach (var entry in w.kinds)
                    {
                        if (entry.kind == "Risen Soldier") soldier = true;
                        else if (w.wave >= 3 && entry.kind == "Grave Runner") runner = true;
                        else errors.Add($"{label} spawned {entry.count} forbidden {entry.kind}.");
                    }
                    if (w.endReason != "hero died" && !clearedBySurvivors && (!soldier || (w.wave >= 3 && !runner)))
                        errors.Add(label + " missed a required battle 1 kind.");
                }
                if (w.wave < MarchWaves.Current.waves.Length && w.wiped != 0)
                    errors.Add($"{label} wiped {w.wiped} survivors before the final wave.");
                if (w.aliveAfterBreak + w.killsDuringBreak != w.leftoversCarriedIn)
                    errors.Add($"{label} carried {w.leftoversCarriedIn} enemies, credited {w.killsDuringBreak} break kills " +
                        $"and found {w.aliveAfterBreak} survivors at the first mark.");
                if (w.marksDropped != 0 || w.marksPlaced != w.marksRevealed)
                    errors.Add($"{label} placed {w.marksPlaced} marks, revealed {w.marksRevealed}, dropped {w.marksDropped}.");
                if (w.endReason == "hero died") continue;
                if (!clearedBySurvivors && (w.marksPlaced == 0 || w.minMarkDistance < 7f))
                    errors.Add(label + " had no valid marks or breached the 7 m minimum placement distance.");
                if (MarchRun.Current.Keep && w.wave == 3 && w.seconds > 75f)
                    marchReport.RecordWarning(label + " exceeded the 75 s Champion playtest threshold.");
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
            if (code == 0 && errors.Count > 0) { code = 2; outcome = errors[0]; }
            marchReport.outcome = outcome;
            try { if (!string.IsNullOrEmpty(dir)) WriteMarchReport(); }
            catch (Exception ex) { Debug.LogError("[March test] " + ex.Message); code = 2; }
            if (code == 2) Debug.LogError("[March test] " + outcome);
            else Debug.Log("[March test] " + outcome);
            Application.Quit(code);
        }

        IEnumerator MarchWatchdog()
        {
            int stage = -1;
            float nextLine = 0f, changedAt = 0f;
            bool reportedStall = false;
            var previous = (progress: Battle.I ? Battle.I.MarchProgress : default, flow: GameState.Flow,
                picks: MarchRun.Picks, paused: false, sigil: false);
            while (marchTesting)
            {
                float now = Time.realtimeSinceStartup;
                var flow = GameState.Flow;
                if (flow == FlowState.Battle && Battle.I && Hero.I) SampleMarchBattle(Battle.I, Hero.I);
                if (flow is FlowState.Battle or FlowState.LevelUp or FlowState.Paused)
                {
                    var battle = Battle.I;
                    var current = (battle ? battle.MarchProgress : default, flow, MarchRun.Picks,
                        Time.timeScale <= 0f, GameState.SigilChoiceOpen);
                    if (stage != MarchRun.Stage)
                    {
                        stage = MarchRun.Stage;
                        changedAt = now;
                        nextLine = now + 10f;
                        reportedStall = false;
                    }
                    if (current != previous) { changedAt = now; reportedStall = false; }
                    previous = current;
                    bool stalled = now - changedAt >= 30f;
                    if (now >= nextLine || (stalled && !reportedStall))
                    {
                        nextLine = now + 10f;
                        var details = battle ? battle.MarchWatchDetails() :
                            $"phase=missing-battle wave=? kills=?/? alive=? cap=? spawnHold=missing-battle pendingPicks=? timerPaused={Time.timeScale <= 0f}";
                        reportedStall = stalled;
                        string tag = stalled ? "[March stall]" : "[March test]";
                        Debug.Log($"{tag} battle={stage + 1} flow={flow} {details} picksMade={MarchRun.Picks} unchanged={now - changedAt:F1}s");
                    }
                }
                else stage = -1;
                if (errors.Count != 0 || now > marchDeadline)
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
