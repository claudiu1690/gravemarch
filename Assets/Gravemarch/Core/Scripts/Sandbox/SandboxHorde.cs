#if GM_SANDBOX
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Gravemarch.Core
{
    public partial class Battle
    {
        const int SandboxCap = 80;
        internal const int SandboxCaptainSecond = 180;
        static readonly float[] hordeScales = { .5f, .75f, 1f, 1.5f, 2f };
        readonly Vector3[] hordeSites = new Vector3[6], candidateSites = new Vector3[6];
        readonly HashSet<Enemy> firstSummons = new();
        int scaleIndex, previousCap, nextSummoner;
        float hordeStart, hordeEnd, refillAt, groupAngle, captainSecond;
        internal bool SandboxHordeRunning { get; private set; }
        internal bool SandboxHordeBroken { get; private set; }
        internal bool SandboxPeakArrived { get; private set; }
        internal int SandboxKills { get; private set; }
        internal int SandboxRaises { get; private set; }
        internal int SandboxLiving => LiveBodies();
        internal float SandboxElapsed => (SandboxHordeBroken ? hordeEnd : Time.time) - hordeStart;
        internal float SandboxScale => hordeScales[scaleIndex];
        internal int SandboxMinimum => SandboxHordeRunning ? SandboxTarget(SandboxElapsed, SandboxScale) : 0;

        internal static int SandboxTarget(float seconds, float scale)
        {
            float count = seconds <= 30 ? Mathf.Lerp(8, 15, seconds / 30) :
                seconds <= 60 ? Mathf.Lerp(15, 22, (seconds - 30) / 30) :
                seconds <= 120 ? Mathf.Lerp(22, 32, (seconds - 60) / 60) :
                Mathf.Lerp(32, 40, (seconds - 120) / 60);
            return Mathf.Min(SandboxCap, Mathf.RoundToInt(count * scale));
        }

        internal void ChangeSandboxScale(int step) =>
            scaleIndex = Mathf.Clamp(scaleIndex + step, 0, hordeScales.Length - 1);

        internal void StartSandboxHorde(float captainAt = SandboxCaptainSecond)
        {
            ClearSandboxFoes();
            previousCap = crowdCap;
            crowdCap = SandboxCap;
            SandboxHordeRunning = true;
            scaleIndex = 2;
            SandboxKills = SandboxRaises = 0;
            hordeStart = Time.time;
            captainSecond = captainAt;
            refillAt = hordeStart + .5f;
            nextSummoner = 60;
            groupAngle = Random.Range(0f, 360f);
            // Put the opening eight on the field at 0:00 in two separate groups.
            SpawnSandboxGroup(4, false);
            SpawnSandboxGroup(4, false);
        }

        void ResetSandboxHorde()
        {
            if (SandboxHordeRunning || SandboxHordeBroken) crowdCap = previousCap;
            SandboxHordeRunning = SandboxHordeBroken = SandboxPeakArrived = false;
            firstSummons.Clear();
        }

        internal void TickSandboxHorde()
        {
            if (!SandboxHordeRunning || Time.time < refillAt) return;
            refillAt += .5f;
            float elapsed = SandboxElapsed;
            if (elapsed >= captainSecond && !SandboxPeakArrived && FindHordeGroup(3, captain: true) && MakeSandboxRoom(3))
            {
                captainArrival = hordeSites[0];
                ArriveSandboxCaptain();
                SandboxPeakArrived = SandboxCaptainArrived;
            }
            if (elapsed >= nextSummoner)
            {
                int alive = 0;
                foreach (var e in Enemy.All)
                    if (e && e.Alive && e.kind == EnemyKind.Necromancer) alive++;
                if (alive >= 2 || SpawnSandboxGroup(Random.Range(3, 6), true)) nextSummoner += 30;
            }
            // Reserve the captain's next call as well as each new caster's first
            // raise. Ordinary refills can continue while a call waits for legal ground.
            int reserved = ReservedHordeSlots;
            if (!MakeSandboxRoom(reserved)) return;
            int living = LiveBodies();
            if (living < Mathf.Min(SandboxMinimum, SandboxCap - reserved))
            {
                int size = Mathf.Clamp(SandboxCap - reserved - living, 3, Random.Range(3, 6));
                SpawnSandboxGroup(size, false);
            }
        }

        bool SpawnSandboxGroup(int size, bool summoner)
        {
            if (!FindHordeGroup(size) || !MakeSandboxRoom(size + ReservedHordeSlots + (summoner ? 4 : 0))) return false;
            for (int i = 0; i < size; i++)
            {
                EnemyKind kind = kHorde;
                if (summoner && i == 0) kind = EnemyKind.Necromancer;
                else if (SandboxElapsed >= 60)
                {
                    int roll = Random.Range(0, 10);
                    if (roll == 0) kind = kArcher ?? kHorde;
                    else if (roll <= 2) kind = kRunner ?? kHorde;
                }
                var e = RiseAt(kind, hordeSites[i]);
                if (kind == EnemyKind.Necromancer)
                {
                    if (!e) return false;
                    firstSummons.Add(e);
                    e.specialAt = Time.time;
                }
                else if (!e && kind != kHorde) RiseAt(kHorde, hordeSites[i]);
            }
            return true;
        }

        // Use the pack formation, walk grid and visibility test. No FieldPack
        // owns these bodies, so Horde takes them straight from Rising to Chase.
        bool FindHordeGroup(int size, bool captain = false)
        {
            var hero = Hero.I.transform.position;
            int fewestVisible = size + 1;
            float nextAngle = groupAngle + 137.5f;
            for (int trial = 0; trial < 32; trial++)
            {
                float angle = nextAngle + trial * 137.5f;
                var radial = Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward;
                if (!SandboxSpot(hero + radial * Random.Range(16f, 24f), out var home)) continue;
                radial = Flat(home - hero).normalized;
                var wing = Vector3.Cross(Vector3.up, radial) * 1.45f;
                int visible = 0;
                bool fits = true;
                for (int i = 0; i < size; i++)
                {
                    // Match ArriveCaptain's two guard posts.
                    var offset = captain && i > 0 ? -radial + Vector3.Cross(Vector3.up, -radial) * (i == 1 ? 1 : -1)
                        : PackOffset(wing, i);
                    var p = home + offset;
                    float d2 = Flat(p - hero).sqrMagnitude;
                    if (d2 < 16 * 16 || d2 > 24 * 24 || !nav.IsWalk(p) || !nav.Reached(p) ||
                        !CaptainBodyFits(p) || !nav.Clear(home, p)) { fits = false; break; }
                    p.y = nav.Height(p, home.y);
                    candidateSites[i] = p;
                    if (FieldVisible(p)) visible++;
                }
                if (!fits || visible >= fewestVisible) continue;
                System.Array.Copy(candidateSites, hordeSites, size);
                groupAngle = Mathf.Repeat(angle, 360f);
                fewestVisible = visible;
                if (visible == 0) break;
            }
            return fewestVisible <= size;
        }

        // Timed arrivals can coincide with a full double-scale field. Retire the
        // farthest ordinary bodies through the pool, without awarding kills.
        bool MakeSandboxRoom(int count)
        {
            for (int excess = LiveBodies() + count - SandboxCap; excess > 0; excess--)
            {
                Enemy farthest = null;
                float best = -1f;
                foreach (var e in Enemy.All)
                {
                    if (!e || !e.Alive || e.kind.elite || e.kind.captain || e.captainGuardSlot != 0) continue;
                    float d = Flat(e.Pos - Hero.I.transform.position).sqrMagnitude;
                    if (d > best) { best = d; farthest = e; }
                }
                if (!farthest) return false;
                horde.Despawn(farthest);
            }
            return true;
        }

        int ReservedHordeSlots => 4 * firstSummons.Count + (pendingCalls.Count == 0 ? 0 : pendingCalls.Peek().size);

        internal bool SandboxCanSummon(Enemy caster) => SandboxHordeRunning &&
            (firstSummons.Contains(caster) || LiveBodies() + ReservedHordeSlots <= SandboxCap - 4);

        internal void SandboxRaise(Enemy caster)
        {
            int reserved = ReservedHordeSlots - (firstSummons.Contains(caster) ? 4 : 0);
            int count = Mathf.Min(Random.Range(4, 7), SandboxCap - LiveBodies() - reserved);
            if (count < 4) return;

            // Validate the whole ring before spending the necromancer's cast.
            int found = 0;
            float phase = Random.Range(0f, 360f);
            for (int i = 0; i < 24 && found < count; i++)
            {
                var dir = Quaternion.AngleAxis(phase + i * 105f, Vector3.up) * Vector3.forward;
                var p = caster.Pos + dir * 3.5f;
                if (!nav.IsWalk(p) || !nav.Reached(p) || !CaptainBodyFits(p) || !nav.Clear(caster.Pos, p)) continue;
                p.y = nav.Height(p, caster.Pos.y);
                hordeSites[found++] = p;
            }
            if (found != count) return;
            int raised = 0;
            for (int i = 0; i < count; i++)
                if (RiseAt(kHorde, hordeSites[i])) raised++;
            if (raised < 4) return;
            firstSummons.Remove(caster);
            SandboxRaises++;
        }

        internal void SandboxHordeDeath(Enemy e)
        {
            if (!SandboxHordeRunning && !SandboxHordeBroken) return;
            SandboxArena.Current?.RecordHordeKill();
            firstSummons.Remove(e);
            if (!SandboxHordeRunning) return;
            SandboxKills++;
            if (!SandboxPeakArrived || e != sandboxCaptain) return;
            hordeEnd = Time.time;
            SandboxHordeRunning = false;
            SandboxHordeBroken = true;
        }
    }
}
#endif
