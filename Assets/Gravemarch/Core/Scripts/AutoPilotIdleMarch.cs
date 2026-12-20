using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        // Idle march test (2026-12-09)
#if GM_SANDBOX
        internal static readonly bool IdleMarchRequested = false; // The fork sandbox player has no march scenes.
#else
        internal static readonly bool IdleMarchRequested =
            Environment.GetCommandLineArgs().Contains("-autotest") &&
            Environment.GetCommandLineArgs().Contains("-idlemarch");
#endif

        float idleLifeMinPct = 100f;
        int idleLastBattle;

        IEnumerator PlayIdleMarch()
        {
            var gm = GM.I;
            Hero.AutoAim = true;
            if (Seed < 0) Seed = 7;
            yield return WaitFlow(FlowState.Title);
            RequireFlow(FlowState.Title);
            // The Muster Hall has no create-hero step: StartKnightForTest begins the march at once.
            UnityEngine.Random.InitState(Seed);
            gm.StartKnightForTest();
            yield return WaitFlow(FlowState.MarchRoute, 90f);
            RequireFlow(FlowState.MarchRoute);
            Note($"March setup: {Setups.Describe(Setups.Current)}");   // A2: -setup <id>

            float travelDeadline = Time.realtimeSinceStartup + 90f;
            while (true)
            {
                if (!gm.LoadingScene)
                {
                    switch (GameState.Flow)
                    {
                        case FlowState.MarchRoute:
                            idleLifeMinPct = 100f;
                            // -idlesafe: take the last offer (elites are dealt first) so the idle run avoids elite battles
                            gm.MarchMapView.PickNumber(Arg("-idlesafe") != null ? Mathf.Max(0, gm.MarchMapView.ChoiceCount - 1) : 0);
                            break;
                        case FlowState.LevelUp:
                            SampleIdleLife();
                            if (gm.CurrentCards?.Count > 0) GameRequests.ChooseCard?.Invoke(0);
                            break;
                        case FlowState.Battle:
                            SampleIdleLife();
                            break;
                        case FlowState.MarchTravel:
                            var reward = gm.MarchMapView.RewardScreen;
                            if (reward)
                            {
                                // Keep earned runes in the pouch. Only advance the required reward screens.
                                if (reward.PageNumber == 2) reward.Back();
                                else reward.SubmitFocused();
                            }
                            break;
                        case FlowState.MarchResult:
                            string died = gm.LastResult.won ? "false" : "true";
                            WriteIdleMarchLine($"[IdleMarch] result: reached line {idleLastBattle}, died={died}");
                            FinishPlayerTest();
                            yield break;
                        default:
                            throw new InvalidOperationException($"Idle march stopped in {GameState.Flow}.");
                    }
                }

                if (GameState.Flow is FlowState.Battle or FlowState.LevelUp)
                    travelDeadline = Time.realtimeSinceStartup + 90f;
                else if (Time.realtimeSinceStartup > travelDeadline)
                    throw new InvalidOperationException($"Idle march timed out in {GameState.Flow} after line {MarchRun.Stage + 1}.");
                yield return null;
            }
        }

        float SampleIdleLife()
        {
            var hero = Hero.I;
            float life = Mathf.Clamp01(hero.Hp / hero.HpMax) * 100f;
            idleLifeMinPct = Mathf.Min(idleLifeMinPct, life);
            return life;
        }

        internal void RecordIdleMarchBattle(Battle battle, RunResult result)
        {
            if (!IdleMarchRequested) return;
            float lifeEndPct = SampleIdleLife();
            minHp01 = Mathf.Min(minHp01, idleLifeMinPct / 100f);
            int timedWaves = battle.MarchWaveResults.Count(wave => wave.endReason == "safety timer");
            string won = result.won ? "true" : "false";
            idleLastBattle = MarchRun.Current.Line;
            WriteIdleMarchLine(FormattableString.Invariant(
                $"[IdleMarch] line={idleLastBattle} field={result.provinceName} won={won} seconds={result.time:F1} lifeMinPct={idleLifeMinPct:F1} lifeEndPct={lifeEndPct:F1} kills={result.kills} wavesEndedByTimer={timedWaves}/4 heroLevel={result.level}"));
        }

        void WriteIdleMarchLine(string line)
        {
            battleStats.Add(line);
            Debug.Log(line);
        }
    }
}
