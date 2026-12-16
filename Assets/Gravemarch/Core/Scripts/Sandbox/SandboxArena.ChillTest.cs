#if GM_SANDBOX
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        internal const string ChillTestFlag = "-chilltest";
        internal const int ChillCrowdSize = 150;
        enum ChillPhase { Stacks, Crowd, Lineup, Curse, Elite }

        ChillPhase chillPhase;
        bool chillTest, chillTestReady, chillTestFailed, movedDuringSoak;
        Enemy chillWitness, frozenWitness, cleanWitness;
        int chillStep, cleanFrames, runeFrames, peakRime, peakIce;
        float chillPhaseAt, chillNext, cleanSeconds, runeSeconds;
        Vector3 frozenPosition;

        void BeginChillTest()
        {
            try
            {
                var hero = Hero.I;
                RequireChill(hero && battle && Horde.I && CameraRig.I && CameraRig.I.cam &&
                    GameState.Flow == FlowState.Battle, "The gameplay hero, horde, battle and camera are required.");
                Horde.I.RequireChillArt();
                RuneEffects.RequireStillWinterArt();
                RuneBook.Grant(RuneHooks.StillWinter);
                RequireChill(RuneBook.Has(RuneHooks.StillWinter) || RuneBook.Place(RuneHooks.StillWinter, 0),
                    "Could not equip Still Winter.");
                RequireChill(Enemy.FreezeThreshold == 4, "The stack audition needs the standard four-stack threshold.");
                battle.ClearSandboxFoes();
                hero.autopilot = false;
                hero.intent.Clear();
                chillTestReady = true;
                StartChillPhase(hero);
            }
            catch (Exception error) { FailChill(error); }
        }

        void StartChillPhase(Hero hero)
        {
            battle.ClearForkCrowd();
            RuneEffects.StopWinter();
            chillTestFailed = movedDuringSoak = false;
            chillWitness = frozenWitness = cleanWitness = null;
            chillPhaseAt = Time.time;
            chillNext = Time.time + .6f;
            chillStep = cleanFrames = runeFrames = peakRime = peakIce = 0;
            cleanSeconds = runeSeconds = 0;

            switch (chillPhase)
            {
                case ChillPhase.Stacks:
                    chillWitness = battle.SpawnChillWitnesses(false, false)[0];
                    ChillNote("One foe. Watch three growing patches, the fourth-stack freeze, then thaw and erosion.");
                    break;
                case ChillPhase.Crowd:
                    battle.SpawnChillSoak(hero);
                    ChillNote($"Still Winter equipped. Stand still for the {ChillCrowdSize}-foe comparison.");
                    break;
                case ChillPhase.Lineup:
                    var row = battle.SpawnChillWitnesses(true, false);
                    chillWitness = row[0];
                    frozenWitness = row[1];
                    cleanWitness = row[2];
                    chillWitness.ApplyChill(2);
                    frozenWitness.ApplyChill(Enemy.FreezeThreshold);
                    ChillNote("Left to right: Chilled, Frozen, clean.");
                    break;
                case ChillPhase.Curse:
                    chillWitness = battle.SpawnChillWitnesses(false, false)[0];
                    chillWitness.ApplyChill(2);
                    chillWitness.ApplyCurse(25f);
                    ChillNote("Cursed and Chilled. Compare the magenta mark with the white patch.");
                    break;
                case ChillPhase.Elite:
                    chillWitness = battle.SpawnChillWitnesses(false, true)[0];
                    chillWitness.ApplyChill(Enemy.FreezeThreshold - 1);
                    ChillNote("Elite one stack short. Watch its largest patch, head-height breath and red weapon tell.");
                    break;
            }
        }

        void TickChillTest(Hero hero)
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) { Application.Quit(chillTestFailed ? 1 : 0); return; }
            if (!chillTestReady || Time.deltaTime <= 0f || GameState.Flow != FlowState.Battle) return;
            try
            {
                if (keyboard != null && keyboard.nKey.wasPressedThisFrame)
                {
                    chillPhase = chillPhase == ChillPhase.Elite ? ChillPhase.Stacks : chillPhase + 1;
                    StartChillPhase(hero);
                    return;
                }
                if (keyboard != null && keyboard.rKey.wasPressedThisFrame) { StartChillPhase(hero); return; }
                if (chillTestFailed) return;

                if (chillPhase == ChillPhase.Crowd) { TickChillSoak(hero); return; }
                RequireChill(chillWitness && chillWitness.Alive, "The audition foe is missing. Press R to replay.");
                if (chillPhase != ChillPhase.Stacks)
                {
                    // Hold the comparison statuses open while the owner looks around.
                    chillWitness.chillUntil = Time.time + 3f;
                    if (frozenWitness) frozenWitness.frozenUntil = Time.time + 1.8f;
                    if (chillPhase == ChillPhase.Curse && !chillWitness.Cursed) chillWitness.ApplyCurse(25f);
                }
                if (Time.time < chillNext) return;
                if (chillPhase == ChillPhase.Stacks) TickSingleChill(chillWitness);
                else
                {
                    RequireRimeCount(1, frozenWitness ? 1 : 0);
                    RequireChill(!chillWitness.Frozen && (!cleanWitness || cleanWitness.chill == 0 && !cleanWitness.Frozen)
                        && (!frozenWitness || frozenWitness.Frozen), "The staged statuses differ from the requested comparison.");
                    RequireChill(chillPhase != ChillPhase.Curse || chillWitness.Cursed && chillWitness.mark,
                        "The Cursed and Chilled foe is missing its curse mark.");
                    chillNext = float.PositiveInfinity;
                    Debug.Log($"[ChillTest] {chillPhase} status and particle checks passed.");
                }
            }
            catch (Exception error) { FailChill(error); }
        }

        void TickSingleChill(Enemy foe)
        {
            int step = ++chillStep;
            if (step <= 4)
            {
                RequireRimeCount(step == 1 ? 0 : 1, 0);
                foe.ApplyChill(1);
                RequireChill(step == 4 ? foe.Frozen && foe.chill == 0 : !foe.Frozen && foe.chill == step,
                    $"Unexpected status after stack {step}.");
                frozenPosition = foe.Pos;
                chillNext = Time.time + (step == 4 ? .5f : .85f);
                ChillNote(step == 4 ? "Stack 4. Frozen body, chips and jagged footing." : $"Stack {step}. The patch grows.");
            }
            else if (step == 5)
            {
                RequireRimeCount(0, 1);
                RequireChill(foe.Frozen && (foe.Pos - frozenPosition).sqrMagnitude < .01f,
                    "The Frozen foe moved or thawed early.");
                foe.ApplyChill(1);
                chillNext = foe.frozenUntil + .35f;
                ChillNote("Added one stack during Frozen. The patch returns on thaw.");
            }
            else if (step == 6)
            {
                RequireRimeCount(1, 0);
                RequireChill(!foe.Frozen && foe.chill == 1, "The foe did not thaw back to one stack.");
                chillNext = foe.chillUntil + .45f;
                ChillNote("Thawed. Watch the light patch erode as Chill expires.");
            }
            else
            {
                RequireRimeCount(0, 0);
                chillNext = float.PositiveInfinity;
                ChillNote("Stack, freeze, thaw and expiry checks passed.");
            }
        }

        void TickChillSoak(Hero hero)
        {
            float age = Time.time - chillPhaseAt;
            if (age < 4f)
            {
                if (age >= 1f) { cleanSeconds += Time.unscaledDeltaTime; cleanFrames++; }
                return;
            }

            Forks.RaiseTicked(hero, Time.deltaTime);
            if (chillStep != 0 || age < 7f) return;
            if (age < 16f)
            {
                if (hero.RuneInMotion && !movedDuringSoak)
                {
                    movedDuringSoak = true;
                    Debug.LogWarning("[ChillTest] Hero moved during the soak. Press R to repeat the timing sample.");
                }
                peakRime = Mathf.Max(peakRime, Horde.I.VisibleRimePatches);
                peakIce = Mathf.Max(peakIce, Horde.I.VisibleIceFootings);
                runeSeconds += Time.unscaledDeltaTime;
                runeFrames++;
                return;
            }

            chillStep++;
            RequireChill(cleanFrames > 0 && runeFrames > 0, "The soak timing windows captured no frames.");
            RequireChill(movedDuringSoak || peakRime == ChillCrowdSize && peakIce > 0,
                $"The Still Winter soak showed {peakRime}/{ChillCrowdSize} patches and {peakIce} Frozen footings.");
            ChillNote(FormattableString.Invariant(
                $"Soak {(movedDuringSoak ? "interrupted" : "complete")}. Peak patches {peakRime}, footings {peakIce}. Mean frame time clean {1000f * cleanSeconds / cleanFrames:F2} ms, with rune {1000f * runeSeconds / runeFrames:F2} ms."));
        }

        static void RequireRimeCount(int patches, int ice)
        {
            var horde = Horde.I;
            if (horde.VisibleRimePatches != patches || horde.VisibleIceFootings != ice)
                throw new InvalidOperationException($"Expected {patches} patches and {ice} footings, found {horde.VisibleRimePatches} and {horde.VisibleIceFootings}.");
        }

        static void RequireChill(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        void FailChill(Exception error)
        {
            chillTestFailed = true;
            status = "Chill audition failed. See the [ChillTest] error in the player log.";
            Debug.LogError($"[ChillTest] ERROR {chillPhase}: {error}");
        }

        void ChillNote(string message)
        {
            status = message;
            Debug.Log($"[ChillTest] {message}");
        }

        void DrawChillTest()
        {
            GUI.Label(new Rect(20, 15, Screen.width - 40, 26), status);
            GUI.Label(new Rect(20, 39, Screen.width - 40, 26), "N  Next setup     R  Replay setup     Esc  Quit");
        }
    }

    public partial class Battle
    {
        internal Enemy[] SpawnChillWitnesses(bool row, bool elite)
        {
            var hero = Hero.I.transform;
            var forward = CameraRig.I.Forward;
            int count = row ? 3 : 1;
            var spots = new Vector3[count];
            for (int attempt = 0; attempt < 36; attempt++)
            {
                float angle = (attempt % 2 == 0 ? 1 : -1) * ((attempt % 9 + 1) / 2) * 8f;
                var facing = Quaternion.Euler(0, angle, 0) * forward;
                var right = Vector3.Cross(Vector3.up, facing);
                var centre = hero.position + facing * ((row ? 4.5f : 5.5f) + .55f * (attempt / 9));
                bool fits = true;
                for (int i = 0; i < count; i++)
                {
                    var desired = centre + right * ((i - (count - 1) * .5f) * 1.75f);
                    if (SandboxSpot(desired, out spots[i]) && Flat(spots[i] - desired).sqrMagnitude < .36f) continue;
                    fits = false;
                    break;
                }
                if (!fits) continue;
                var foes = new Enemy[count];
                for (int i = 0; i < count; i++)
                {
                    var foe = SpawnChillWitness(elite ? EnemyKind.Champion : kHorde, spots[i], row);
                    foe.cooldownUntil = elite ? Time.time : float.PositiveInfinity;
                    foe.specialAt = foe.special2At = float.PositiveInfinity;
                    foes[i] = foe;
                }
                return foes;
            }
            throw new InvalidOperationException("Could not place the Chill witnesses in front of the gameplay camera.");
        }

        internal void SpawnChillSoak(Hero hero)
        {
            const float spacing = .66f, maxRadius = 4.9f;
            const int count = SandboxArena.ChillCrowdSize;
            var start = hero.transform.position;
            var spots = new List<Vector3>(count);
            for (int attempt = 0; attempt <= 24; attempt++)
            {
                float radius = 3f * ((attempt + 7) / 8);
                var offset = Quaternion.Euler(0, 45f * attempt, 0) * Vector3.forward * radius;
                if (nav == null || !nav.Snap(start + offset, 1.5f, out var centre) || !nav.Reached(centre)
                    || !CaptainBodyFits(centre)) continue;
                spots.Clear();
                for (int row = -8; row <= 8 && spots.Count < count; row++)
                for (int col = -12; col <= 12 && spots.Count < count; col++)
                {
                    var delta = new Vector3(col + .5f * row, 0f, .8660254f * row) * spacing;
                    if (delta.sqrMagnitude < 1.55f * 1.55f || delta.sqrMagnitude > maxRadius * maxRadius) continue;
                    var desired = centre + delta;
                    if (nav.Snap(desired, .3f, out var at) && nav.Reached(at) && CaptainBodyFits(at)
                        && Flat(at - desired).sqrMagnitude < .09f && Flat(at - centre).sqrMagnitude <= 25f
                        && !spots.Exists(other => Flat(other - at).sqrMagnitude < .48f * .48f)) spots.Add(at);
                }
                if (spots.Count < count) continue;
                hero.transform.position = centre;
                foreach (var spot in spots) SpawnChillWitness(kHorde, spot, true);
                return;
            }
            throw new InvalidOperationException($"No room to place {count} foes within Still Winter's radius.");
        }

        Enemy SpawnChillWitness(EnemyKind kind, Vector3 pos, bool held)
        {
            var foe = horde.Spawn(kind, pos, Look(pos), false, HpMul(), DmgMul(), prewarned: true);
            if (!foe) throw new InvalidOperationException($"Could not spawn {kind.name} for the Chill audition.");
            foe.held = foe.sorcProofStation = held;
            return foe;
        }
    }
}
#endif
