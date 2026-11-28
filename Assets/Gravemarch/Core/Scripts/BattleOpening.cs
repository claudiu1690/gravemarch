using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    // Included on the processed Boot scene by GMR39Opening. No source scene or importer changes.
    public sealed class BattleOpening : MonoBehaviour
    {
        public AnimationClip[] clips;
        void Awake() => Library.RegisterOpeningClips(clips);
    }

    public partial class Battle
    {
        internal const string LookPrefix = "A_MOD_IDL_Look_";
        static readonly string[] pauseClips = { LookPrefix + "L_Masc", LookPrefix + "R_Masc", LookPrefix + "Down_Masc" };
        const float StartleLength = .5f;
        readonly List<(Enemy body, int life)> openingBodies = new();
        double openingStart;
        int wakeFrame = -1;
        bool openingRunning, summonPending;
        internal float WakeAge { get; private set; } = -1f;
        internal string WakeCause { get; private set; }
        internal float FirstGraveAge { get; private set; } = -1f;
        internal float OpeningAge => (float)(Time.timeAsDouble - openingStart);
        internal bool OpeningPlacesPending => !purge && openingRunning && !march && WakeAge < 0;
        internal bool WaitingForOpening => !purge && openingRunning && WakeAge < 0;
        internal readonly Vector3[] OpeningHomes = new Vector3[2];

        void StartOpeningClock()
        {
            openingStart = Time.timeAsDouble;
            openingRunning = true;
            GameState.BattleWoke = false;
            WakeAge = FirstGraveAge = -1;
            WakeCause = null;
            wakeFrame = -1;
            openingBodies.Clear();
        }

        bool GroundOpening(ref Vector3 p)
        {
            if (nav != null)
                return nav.Snap(p, 1.5f, out p) && nav.Reached(p);
            return Usable(heroStart, ref p, Flat(p - heroStart).magnitude);
        }

        void OpeningBegin()
        {
            StartOpeningClock();
            nav?.TickFlow(heroStart);
            if (purge) { PlacePurge(); return; }
            if (PackRules != null) { PlaceField(); return; }
            // Search the actual walk grid for complete trios before committing either group.
            // At a corner the two approaches can flank the hero without being 180 degrees apart.
            var trios = new List<Vector3[]>();
            float phase = Random.Range(0f, 360f);
            for (int radius = 25; radius <= 35; radius += 2)
            for (int n = 0; n < 72; n++)
            {
                var bearing = Quaternion.Euler(0, phase + 5f * n, 0) * Vector3.forward;
                var middle = heroStart + bearing * radius;
                if (!GroundOpening(ref middle)) continue;
                for (int turn = 0; turn < 3; turn++)
                {
                    var wing = Quaternion.Euler(0, 60f * turn, 0) * Vector3.Cross(Vector3.up, bearing) * 1.8f;
                    var team = new[] { middle, middle - wing + bearing * .7f, middle + wing - bearing * .7f };
                    bool ok = true;
                    for (int i = 0; i < team.Length && ok; i++)
                    {
                        ok = GroundOpening(ref team[i]);
                        float d = Flat(team[i] - heroStart).magnitude;
                        ok &= d >= 25f && d <= 35f;
                        for (int j = 0; j < i; j++)
                            ok &= Flat(team[i] - team[j]).sqrMagnitude >= 1.25f;
                    }
                    if (!ok) continue;
                    trios.Add(team);
                    break;
                }
            }
            int left = -1, right = -1;
            float best = float.NegativeInfinity;
            var side = Hero.I ? Hero.I.transform.right : Vector3.right;
            for (int i = 0; i < trios.Count; i++)
            for (int j = i + 1; j < trios.Count; j++)
            {
                var a = Flat(trios[i][0] - heroStart);
                var b = Flat(trios[j][0] - heroStart);
                if ((a - b).sqrMagnitude < 400f) continue;
                float dot = Vector3.Dot(a.normalized, b.normalized);
                bool flank = Vector3.Dot(a, side) * Vector3.Dot(b, side) < 0;
                if (!flank) continue;
                float score = -dot;
                if (score > best) { best = score; left = i; right = j; }
            }
            if (left < 0)
            {
                Debug.LogError($"[Opening] no legal pair of three-body groups on {provinceName} from {heroStart}");
                return; // The timer still opens the battle on a field with insufficient ground.
            }
            for (int group = 0; group < 2; group++)
            {
                var trio = trios[group == 0 ? left : right];
                OpeningHomes[group] = trio[0];
                foreach (var p in trio)
                {
                    var e = horde.Spawn(kHorde, p, Quaternion.Euler(0, Random.Range(0f, 360f), 0), false, HpMul(), DmgMul());
                    if (e) SetWanderer(e, group, trio[0]);
                }
            }
        }

        void SetWanderer(Enemy e, int group, Vector3 home)
        {
            e.state = Enemy.State.Wander;
            e.openingGroup = group;
            e.wanderHome = home;
            openingBodies.Add((e, e.serial));
            if (!march && (openingBodies.Count & 1) == 0 && WalkToNext(e)) return;
            PauseLook(e);
        }

        void PauseLook(Enemy e, float? duration = null)
        {
            float pause = duration ?? Random.Range(2f, 4f);
            var clip = Library.AnimClip(pauseClips[Random.Range(0, pauseClips.Length)]);
            e.wanderGoal = e.Pos;
            e.pauseUntil = OpeningAge + pause;
            e.anim.Move(0);
            if (clip) e.anim.Play(clip, .08f, clip.length / pause);
        }

        bool WalkToNext(Enemy e)
        {
            for (int i = 0; i < 14; i++)
            {
                var d = Random.insideUnitCircle * 5.9f;
                var p = e.wanderHome + new Vector3(d.x, 0, d.y);
                if (!GroundOpening(ref p) || Flat(p - e.wanderHome).sqrMagnitude > 36 ||
                    Flat(p - e.Pos).sqrMagnitude < 1f || nav != null && !nav.Clear(e.Pos, p)) continue;
                e.wanderGoal = p;
                e.pauseUntil = -1;
                e.anim.Stop(.09f);
                return true;
            }
            return false;
        }

        void WanderStep(Enemy e, float age, float dt)
        {
            if (e.pauseUntil >= 0)
            {
                if (age >= e.pauseUntil && (march || !WalkToNext(e))) PauseLook(e);
                return;
            }
            var to = Flat(e.wanderGoal - e.Pos);
            float speed = .6f * e.kind.speed;
            if (to.sqrMagnitude < .035f) { PauseLook(e); return; }
            var p = e.Pos + Vector3.ClampMagnitude(to, speed * dt);
            if (nav != null && !nav.IsWalk(p)) { PauseLook(e); return; }
            p.y = nav != null ? nav.Height(p, e.Pos.y) : Horde.GroundY(p, e.Pos.y);
            e.transform.SetPositionAndRotation(p, Quaternion.RotateTowards(e.transform.rotation, Quaternion.LookRotation(to), 180f * dt));
            e.groundY = p.y;
            e.anim.Move(speed);
        }

        internal static bool OpeningSees(Vector3 toward, Vector3 forward)
        {
            toward.y = 0;
            float d2 = toward.sqrMagnitude;
            return d2 <= 144f || d2 <= 324f && Vector3.Dot(forward, toward) >= .5f * Mathf.Sqrt(d2);
        }

        internal void OpeningHit(Enemy e)
        {
            if (e.pack != null) { PullPack(e, "hit"); return; }
            if (openingRunning && e.state == Enemy.State.Wander) Startle(e, "hit", OpeningAge);
        }

        void Startle(Enemy e, string cause, float age)
        {
            e.state = Enemy.State.Startle;
            e.startleAt = age;
            e.startleFacing = e.transform.rotation;
            var toward = Flat(Hero.I.transform.position - e.Pos);
            bool left = Vector3.Dot(e.transform.right, toward) < 0;
            e.clipFrom = (left ? 4f : 2f) / 30f;
            var clip = Library.AnimClip(LookPrefix + (left ? "L" : "R") + "_Scared_Masc");
            e.anim.Move(0);
            e.anim.Play(clip, .025f, 0f, e.clipFrom);
            if (WakeAge < 0) WakeOpening(cause, age);
            GameEvents.Startled?.Invoke(e.Pos);
            if (AutoPilot.I) AutoPilot.I.OpeningNoticed(e, cause, age);
            if (AutoPilot.I) Debug.Log($"[Opening] startle {e.serial} group {e.openingGroup} by {cause} at {age:F3} clip {clip?.name} from {e.clipFrom:F3}");
            if (e.pack != null) return; // Field packs relay only to their own members.
            foreach (var other in openingBodies)
            {
                var o = other.body;
                if (!o || o.serial != other.life || o.state != Enemy.State.Wander) continue;
                if (march && o.openingGroup != e.openingGroup) continue;
                float range = Flat(o.Pos - e.Pos).magnitude;
                float due = age + StartleLength;
                if (range > 10f || due >= o.alarmAt) continue;
                o.alarmAt = due;
                o.alarmSent = age;
                o.alarmSource = e.serial;
                o.alarmRange = range;
            }
        }

        void WakeOpening(string cause, float age)
        {
            WakeAge = age;
            WakeCause = cause;
            wakeFrame = Time.frameCount;
            GameState.BattleWoke = true;
            Debug.Log($"[Opening] woke by {cause} at {age:F1}");
            if (march)
            {
                pursuitWake = PursuitWokeAt = age;
                heroS = Project(Hero.I.transform.position);
                frontS = heroS - PursuitBack;
                return;
            }
            if (PackRules != null)
            {
                if (AutoPilot.I) FieldLog($"wake cause={cause} age={age:F3}");
                return;
            }
            summonPending = true;
            foreach (var life in openingBodies)
                if (life.body && life.body.serial == life.life && life.body.state == Enemy.State.Wander)
                    life.body.leftoverAt = age + Random.Range(1.5f, 3f);
        }

        void OpenGrave()
        {
            var hp = Hero.I.transform.position;
            nav?.TickFlow(hp);
            Vector3 spot = default;
            float best = float.PositiveInfinity;
            foreach (var source in sources)
            {
                var p = source;
                float d = Flat(p - hp).magnitude;
                if (d < MinSpawnDist || d > 22 || d >= best || !Usable(hp, ref p, d) || Flat(p - hp).magnitude < MinSpawnDist) continue;
                best = d; spot = p;
            }
            bool atSource = best < float.PositiveInfinity;
            if (!atSource && !RingPoint(hp, out spot))
            {
                // The two homes are already on connected ground. Prefer the one far from the hero.
                spot = Flat(OpeningHomes[0] - hp).sqrMagnitude > Flat(OpeningHomes[1] - hp).sqrMagnitude ? OpeningHomes[0] : OpeningHomes[1];
                if (!GroundOpening(ref spot)) { Debug.LogError("[Opening] first grave has no reachable ground"); return; }
            }
            Horde.NextTell = .8f;
            var raised = horde.Spawn(kHorde, spot, Look(spot), true, HpMul(), DmgMul());
            if (!raised) return;
            spawned++;
            if (atSource) sourceSpawns++; else ringSpawns++;
            if (GM.I && GM.I.cam && OnScreen(GM.I.cam, spot)) spawnedOnScreen++;
            FirstGraveAge = OpeningAge;
            Debug.Log($"[Opening] first {(Host ? "rift" : "grave")} at {FirstGraveAge:F3}, after wake {FirstGraveAge - WakeAge:F3} s, body {raised.serial}, rise style {raised.riseStyle}");
        }

        bool OpeningTick(float dt)
        {
            if (!openingRunning) { GameState.BattleWoke = true; return true; } // existing Arena, Regent and capture seam
            var hero = Hero.I;
            if (!hero || GameState.Flow != FlowState.Battle) return WakeAge >= 0;
            var age = OpeningAge;
            float? forceAt = AutoPilot.OpeningForceAt;
            if (!purge && WakeAge < 0 && age >= (forceAt ?? (march ? float.PositiveInfinity : 30f)))
            {
                if (!march) WakeOpening(forceAt.HasValue ? "forced" : "timer", age);
                else
                {
                    // A forced road wake still goes through a real group and its pursuit signal.
                    var first = openingBodies.Find(life => life.body && life.body.serial == life.life && life.body.state == Enemy.State.Wander);
                    if (first.body) Startle(first.body, "forced", age);
                }
            }
            if (PackRules != null && endPhase == 0 && duelPhase == 0) TickField(dt, age);
            for (int i = openingBodies.Count - 1; i >= 0; i--)
            {
                var (e, life) = openingBodies[i];
                if (!e || e.serial != life || (e.state != Enemy.State.Wander && e.state != Enemy.State.Startle))
                { openingBodies.RemoveAt(i); continue; }
                var toward = Flat(hero.transform.position - e.Pos);
                if (e.state == Enemy.State.Wander)
                {
                    // On the road proximity triggers the group once. Its alerted neighbours
                    // finish their half-second relay even if the hero continues to approach.
                    bool sight = march ? float.IsPositiveInfinity(e.alarmAt) && toward.sqrMagnitude <= 196f : OpeningSees(toward, e.transform.forward);
                    if (age >= e.alarmAt) Startle(e, "alarm", age);
                    else if (sight) Startle(e, "sight", age);
                    else if (age >= e.leftoverAt) Startle(e, "leftover", age);
                    else { WanderStep(e, age, dt); continue; }
                }
                float elapsed = age - e.startleAt;
                if (toward.sqrMagnitude > .0001f)
                    e.transform.rotation = Quaternion.Slerp(e.startleFacing, Quaternion.LookRotation(toward), Mathf.Clamp01(elapsed / .15f));
                e.anim.SeekAction(e.clipFrom + Mathf.Clamp(elapsed, 0, StartleLength));
                if (elapsed + .00001f < StartleLength) continue;
                if (AutoPilot.I) AutoPilot.I.OpeningChased(e, elapsed);
                e.anim.Stop(.04f);
                e.state = Enemy.State.Chase;
                if (AutoPilot.I) Debug.Log($"[Opening] chase {life} at {age:F3} startle length {elapsed:F3}");
                openingBodies.RemoveAt(i);
            }
            if (summonPending)
            {
                summonPending = false;
                // The places (the Reliquary camp) and The Rounds start on the director's first frame after wake
                // (Battle.ActsDirector / Director, round 39 Plan merge), through the plan's place filter.
                OpenGrave();
            }
            return purge || WakeAge >= 0 && wakeFrame != Time.frameCount;
        }
    }
}
