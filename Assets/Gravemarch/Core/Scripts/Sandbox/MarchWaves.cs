#if GM_SANDBOX
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;
using StepKind = Gravemarch.Core.MarchRun.StepKind;

namespace Gravemarch.Core
{
    internal sealed class MarchWaves
    {
        internal readonly float health, damage;
        internal readonly (int density, int kills)[] waves;

        MarchWaves(float health, float damage, params (int density, int kills)[] waves)
        {
            this.health = health;
            this.damage = damage;
            this.waves = waves;
        }

        // Ordered pairs are the nearby population and the number of earned kills, by wave.
        static readonly Dictionary<(int, StepKind), MarchWaves> Steps = new()
        {
            [(0, StepKind.Battle)] = new(.60f, .26f, (20, 24), (28, 42), (36, 68), (45, 105)),
            [(1, StepKind.Battle)] = new(.78f, .38f, (25, 30), (33, 50), (41, 79), (49, 117)),
            [(2, StepKind.Lord)]   = new(.96f, .54f, (32, 36), (49, 60)),
            [(3, StepKind.Battle)] = new(1.16f, .64f, (36, 40), (44, 66), (52, 95), (57, 136)),
            [(4, StepKind.Battle)] = new(1.38f, .75f, (40, 45), (48, 71), (56, 103), (61, 147)),
            [(5, StepKind.Lord)]   = new(1.62f, .87f, (49, 49), (63, 77)),
            [(6, StepKind.Battle)] = new(1.88f, 1.00f, (55, 53), (61, 83), (66, 116), (70, 165)),
            [(7, StepKind.Lord)]   = new(2.16f, 1.14f, (64, 58), (74, 90)),
            [(8, StepKind.Keep)]   = new(2.48f, 1.30f, (68, 64), (75, 96), (82, 132)),
        };

        internal static MarchWaves Current => Steps[(MarchRun.Stage, MarchRun.Current.Kind)];
        internal static readonly float[] Seconds = { 25f, 35f, 45f, 60f };

        internal static float CapSpecialDamage(float damage, float maxHp, Enemy source, int projectileRank)
        {
            if (!MarchRun.Active || MarchRun.Stage < 0 || MarchRun.Stage > 1) return damage;
            // Projectiles carry the shooter's rank at release: captain (1), elite (2), or warden (3).
            bool special = source
                ? (source.kind.captain || source.kind.elite) && (source.curAttack == "e_slam_elite" || source.curAttack == "e_slam")
                : projectileRank >= 1 && projectileRank <= 3;
            return special ? Mathf.Min(damage, .15f * maxHp) : damage;
        }
    }

    [Serializable]
    internal sealed class MarchWaveResult
    {
        public int wave, densityTarget, killTarget, kills, wiped, spawns, peakAliveWithin20m;
        public float targetSeconds, seconds, averageAliveWithin20m, secondsWithZeroWithin10m;
        public float minSpawnDistance, averageSpawnDistance;
        public float firstReachableWithin10mAt = -1f, longestReachableGapAfterContact;
        public string endReason = "in progress";
    }

    public partial class Battle
    {
        internal readonly List<MarchWaveResult> MarchWaveResults = new();
        MarchWaveResult marchWave;
        MarchWaves marchStep;
        internal float MarchWaveAge => marchWave != null && marchWave.endReason == "in progress" ? time - waveStart : -1f;
        internal float MarchDuelSeconds
        {
            get
            {
                if (regent && regentAlone) return (regentDeathAt >= 0f ? regentDeathAt : time) - finalStart;
                return lordSpawnAt >= 0f ? (lordDiedAt >= 0f ? lordDiedAt : time) - lordSpawnAt : 0f;
            }
        }
        bool MarchCourtInProgress => regent && marchWave != null;
        float lastMarchGroup, nextMarchGroup, nextMarchMark, nextMarchReveal, marchAliveSeconds, marchSpawnMetres, marchGap, lastMarchKill;
        int marchGroupLeft, marchGroupSlot, marchSummons;
        long marchWaveXp;
        const float MarchWarningSeconds = 1f;
        readonly List<(float at, Vector3 spot, EnemyKind kind, bool unpaid, GameObject mark)> marchWarnings = new();
        readonly Stack<GameObject> marchMarks = new();
        readonly List<ParticleSystem> marchDust = new();
        NavMeshData marchNavData;
        NavMeshDataInstance marchNavInstance;

        // The scenes ship with a collider-derived walk grid. On an unbaked field, bake its walkable
        // strips once during loading. Box sources also work with player meshes that have CPU reads disabled.
        void PrepareMarchNavigation()
        {
            if (NavMesh.SamplePosition(heroStart, out _, 2f, NavMesh.AllAreas)) return;
            var sources = new List<NavMeshBuildSource>();
            var bounds = new Bounds(heroStart, Vector3.one);
            if (nav != null)
            {
                for (int row = 0; row < nav.w * nav.h; row += nav.w)
                {
                    for (int cell = row; cell < row + nav.w; cell++)
                    {
                        if (!nav.IsWalk(cell)) continue;
                        Vector3 first = nav.Centre(cell);
                        int last = cell;
                        while (last + 1 < row + nav.w && nav.IsWalk(last + 1) &&
                            Mathf.Abs(nav.Centre(last + 1).y - first.y) < .15f) last++;
                        Vector3 end = nav.Centre(last);
                        bounds.Encapsulate(first);
                        bounds.Encapsulate(end);
                        sources.Add(new NavMeshBuildSource
                        {
                            shape = NavMeshBuildSourceShape.Box,
                            transform = Matrix4x4.Translate((first + end) * .5f - Vector3.up * .15f),
                            size = new Vector3((last - cell + 1) * NavGrid.Cell, .3f, NavGrid.Cell)
                        });
                        cell = last;
                    }
                }
                bounds.Expand(4f);
            }
            else
            {
                bounds = new Bounds(centre, new Vector3(fieldRadius * 2f, 60f, fieldRadius * 2f));
                NavMeshBuilder.CollectSources(bounds, Horde.GroundMask, NavMeshCollectGeometry.PhysicsColliders,
                    0, new List<NavMeshBuildMarkup>(), sources);
            }
            marchNavData = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0), sources, bounds, Vector3.zero, Quaternion.identity);
            if (!marchNavData) throw new InvalidOperationException("Could not build march spawn NavMesh for " + provinceName);
            marchNavInstance = NavMesh.AddNavMeshData(marchNavData);
        }

        void ReleaseMarchNavigation()
        {
            if (marchNavInstance.valid) marchNavInstance.Remove();
            if (marchNavData) Destroy(marchNavData);
        }

        void BeginMarchWave(int number)
        {
            marchStep = MarchWaves.Current;
            var spec = marchStep.waves[number - 1];
            marchWave = new MarchWaveResult
            {
                wave = number, killTarget = spec.kills, densityTarget = spec.density,
                targetSeconds = MarchWaves.Seconds[number - 1]
            };
            MarchWaveResults.Add(marchWave);
            marchWaveXp = (long)Math.Round(RemainingBudget(number / (double)marchStep.waves.Length));
            marchAliveSeconds = marchSpawnMetres = marchGap = 0f;
            marchGroupLeft = marchSummons = 0;
            lastMarchGroup = time - 1.5f;
            lastMarchKill = time;
            nextMarchGroup = nextMarchMark = nextMarchReveal = time;
            GameState.ArenaWaves = marchStep.waves.Length;
            GameState.ObjectiveText = MarchKillObjective();
            ArenaWaveStarted?.Invoke(number, Array.Empty<Vector3>());
        }

        string MarchKillObjective() => $"WAVE {wave}   KILLS {marchWave.kills} / {marchWave.killTarget}";

        void TickMarchCourt(float dt)
        {
            if (!MarchCourtInProgress)
            {
                SendBearer();
                StartWave(++courtWave);
            }
            int index = courtWave - 1;
            var bearer = bearers[index];
            bool alive = bearer && bearer.Alive && bearer.kind == kBearer;
            GameState.BearerAlive = alive;
            GameState.BearerPos = alive ? bearer.Pos : Vector3.zero;
            GameState.NextBearerIn = 0f;
            if (!alive && !bearerDown[index])
            {
                // A pooled captain model can return to this same wave as ordinary infantry.
                bearers[index] = null;
                RecordBrokenBanner(index);
            }
            if (breakOn) TickMarchBreak(dt);
            else TickMarchWave();
        }

        bool IsMarchObjective(Enemy e) => e == regentE || (regent && e.kind == kBearer);

        void TickMarchWave()
        {
            if (marchWave.endReason == "in progress")
            {
                var hero = Hero.I.transform.position;
                int near = 0, close = 0, reachable = 0, all = 0, objectives = 0;
                foreach (var e in Enemy.All)
                {
                    if (!e.Alive) continue;
                    if (IsMarchObjective(e)) { objectives++; continue; }
                    all++;
                    float d2 = Flat2(e.Pos - hero).sqrMagnitude;
                    if (d2 <= 400f) near++;
                    if (d2 > 100f) continue;
                    close++;
                    if (!e.inTell && !e.warded && !(e.state == Enemy.State.Rising && e.timer < .25f) &&
                        (nav == null || nav.PathDist(e.Pos) <= 12f)) reachable++;
                }
                // Keep one group of slots free when the hero has left a crowd behind. Despawn only
                // distant bodies, in reverse order because returning one to the pool removes its list entry.
                int cap = Mathf.Min(Mathf.CeilToInt(marchWave.densityTarget * 1.3f), crowdCap - objectives);
                if (all + marchWarnings.Count >= cap && near < marchWave.densityTarget)
                {
                    for (int i = Enemy.All.Count - 1; i >= 0 && all + marchWarnings.Count > cap - 8; i--)
                    {
                        var e = Enemy.All[i];
                        if (!e.Alive || IsMarchObjective(e) || Flat2(e.Pos - hero).sqrMagnitude <= 400f) continue;
                        horde.Despawn(e);
                        all--;
                    }
                }
                SampleMarchCrowd(near, close, reachable);
                // Give a still-progressing court its kills. Keep the bailout for a genuinely stalled fight.
                float grace = marchWave.targetSeconds * .5f;
                if (marchWave.seconds >= marchWave.targetSeconds + grace && (!regent || time - lastMarchKill >= grace))
                    WipeMarchWave("safety timer");
                else
                {
                    MarchStream(hero, near, reachable, all, cap);
                    return;
                }
            }

            if (regent && GameState.BearerAlive)
            {
                GameState.ObjectiveText = "KILL THE BANNER-BEARER";
                return;
            }
            // Pay the last field's card and banked levels on the next field, as in the original march.
            waveCleared = true;
            if (!regent && !lordDuel && wave == WaveCount)
            {
                MarchRun.BankedPicks = pendingLevels + 1;
                pendingLevels = 0;
                Win();
            }
            else OpenBreak();
        }

        void SampleMarchCrowd(int near, int close, int reachable)
        {
            float age = time - waveStart;
            float dt = Mathf.Max(0f, age - marchWave.seconds);
            marchWave.seconds = age;
            marchAliveSeconds += dt * near;
            marchWave.averageAliveWithin20m = age > 0f ? marchAliveSeconds / age : 0f;
            marchWave.peakAliveWithin20m = Mathf.Max(marchWave.peakAliveWithin20m, near);
            if (close == 0) marchWave.secondsWithZeroWithin10m += dt;
            if (reachable > 0)
            {
                if (marchWave.firstReachableWithin10mAt < 0f) marchWave.firstReachableWithin10mAt = age;
                marchGap = 0f;
            }
            else if (marchWave.firstReachableWithin10mAt >= 0f)
            {
                marchGap += dt;
                marchWave.longestReachableGapAfterContact = Mathf.Max(marchWave.longestReachableGapAfterContact, marchGap);
            }
        }

        void MarchStream(Vector3 hero, int near, int reachable, int all, int cap)
        {
            // Reserve capacity for every warning. Even after a long frame only one body may emerge per tick.
            if (marchWarnings.Count > 0 && time >= marchWarnings[0].at && time >= nextMarchReveal)
            {
                var warning = marchWarnings[0];
                marchWarnings.RemoveAt(0);
                ReturnMarchMark(warning.mark);
                if (all < cap && !MarchSpotSafe(warning.spot, hero, 6f))
                {
                    // The hero or camera moved into the mark. Warn for a full second at the replacement.
                    if (FindMarchSpot(hero, reachable < 3, out var replacement))
                        marchWarnings.Add((time + MarchWarningSeconds, replacement, warning.kind, warning.unpaid, TakeMarchMark(replacement)));
                }
                else if (all < cap)
                {
                    var e = SpawnMarchEnemy(warning.kind, warning.spot, warning.unpaid);
                    if (e)
                    {
                        all++;
                        near++;
                        nextMarchReveal = time + .075f;
                        float distance = Flat2(e.Pos - hero).magnitude;
                        marchSpawnMetres += distance;
                        marchWave.spawns++;
                        if (marchWave.spawns == 1 || distance < marchWave.minSpawnDistance) marchWave.minSpawnDistance = distance;
                        marchWave.averageSpawnDistance = marchSpawnMetres / marchWave.spawns;
                    }
                }
            }

            int reserved = near + marchWarnings.Count;
            if (reachable < 3) nextMarchGroup = Mathf.Min(nextMarchGroup, lastMarchGroup + 1.5f);
            if (time >= nextMarchGroup && marchGroupLeft == 0)
            {
                int deficit = marchWave.densityTarget - reserved;
                float pressure = Mathf.Clamp01(deficit / 8f);
                int size = Mathf.Clamp(Mathf.Min(deficit, 4 + wave + Mathf.RoundToInt(3f * pressure)), 4, 8);
                // Allow a close pack when a ranged back line fills the outer ring.
                if (deficit >= 4 || reachable < 2)
                {
                    marchGroupLeft = Mathf.Max(0, Mathf.Min(size, cap - all - marchWarnings.Count));
                    lastMarchGroup = time;
                    marchGroupSlot = 0;
                }
                nextMarchGroup = time + Mathf.Lerp(2.5f, 1.5f, pressure);
            }
            if (marchGroupLeft <= 0 || time < nextMarchMark || all + marchWarnings.Count >= cap) return;
            nextMarchMark = time + Random.Range(.09f, .14f);
            bool closeSpot = marchGroupSlot < 2 || reachable < 3;
            if (!FindMarchSpot(hero, closeSpot, out var spot)) return;
            bool unpaid = marchSummons > 0;
            var kind = unpaid ? kHorde : MarchEnemyKind();
            if (unpaid) marchSummons--;
            var mark = TakeMarchMark(spot);
            marchWarnings.Add((time + MarchWarningSeconds, spot, kind, unpaid, mark));
            marchGroupLeft--;
            marchGroupSlot++;
        }

        bool FindMarchSpot(Vector3 hero, bool close, out Vector3 spot)
        {
            for (int attempt = 0; attempt < 18; attempt++)
            {
                float angle = Random.value * 2f * Mathf.PI;
                bool opening = marchWave.spawns == 0 && marchWarnings.Count < 2;
                float radius = close ? Random.Range(7f, opening ? 7.8f : 9.3f) : Random.Range(8f, 18f);
                var p = hero + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                if (nav != null && !nav.Snap(p, 1.5f, out p)) continue;
                if (!NavMesh.SamplePosition(p, out var hit, 1.5f, NavMesh.AllAreas)) continue;
                p = hit.position;
                if (!MarchSpotSafe(p, hero, 7f) || close && Flat2(p - hero).sqrMagnitude > 100f) continue;
                // Prefer a visible first runner. At a wall, try the other safe flanks too.
                if (opening && attempt < 10 && GM.I.cam)
                {
                    var view = GM.I.cam.WorldToViewportPoint(p + Vector3.up);
                    if (view.z <= 0f || view.x < .04f || view.x > .96f || view.y < .04f || view.y > .96f) continue;
                }
                bool occupied = false;
                foreach (var warning in marchWarnings)
                    if (Flat2(warning.spot - p).sqrMagnitude < 1.5f) { occupied = true; break; }
                if (occupied) continue;
                spot = p;
                return true;
            }
            spot = default;
            return false;
        }

        bool MarchSpotSafe(Vector3 p, Vector3 hero, float minimum)
        {
            float distance2 = Flat2(p - hero).sqrMagnitude;
            if (distance2 < minimum * minimum || distance2 > 18f * 18f) return false;
            if (nav != null && (!nav.Reached(p) || !nav.Clear(hero, p))) return false;
            if (nav == null && (Flat2(p - centre).sqrMagnitude > fieldRadius * fieldRadius ||
                !NavMesh.SamplePosition(hero, out var from, 2f, NavMesh.AllAreas) ||
                NavMesh.Raycast(from.position, p, out _, NavMesh.AllAreas))) return false;
            if (Mathf.Abs(Horde.GroundY(p, p.y) - p.y) > .65f) return false;
            var cam = GM.I.cam;
            if (!cam) return true;
            // Keep the near camera and its sightline to the knight clear, including tall brutes.
            var cameraPos = Flat2(cam.transform.position - hero);
            var offset = Flat2(p - hero);
            float along = Mathf.Clamp01(Vector3.Dot(offset, cameraPos) / Mathf.Max(.01f, cameraPos.sqrMagnitude));
            return (offset - cameraPos * along).sqrMagnitude > 2.4f * 2.4f;
        }

        GameObject TakeMarchMark(Vector3 spot)
        {
            var mark = marchMarks.Count == 0 ? Instantiate(Library.Fx("spawn_grave"), transform) : marchMarks.Pop();
            mark.transform.SetPositionAndRotation(spot + Vector3.up * .05f, Quaternion.Euler(0, Random.value * 360f, 0));
            mark.SetActive(true);
            // The owned grave prefab has multiple sibling particle systems, including the ground crack.
            mark.GetComponentsInChildren(false, marchDust);
            foreach (var ps in marchDust)
            {
                ps.Clear(false);
                ps.Play(false);
            }
            return mark;
        }

        void ReturnMarchMark(GameObject mark)
        {
            mark.SetActive(false);
            marchMarks.Push(mark);
        }

        EnemyKind MarchEnemyKind()
        {
            int index = marchWave.spawns + marchWarnings.Count;
            if (index == 0) return Runner;
            if (index == 2) return Archer;
            if (index == 4) return aArmoured;
            if (index == 11) return kCaptain;
            if (index == 15 && (wave >= 3 || lordDuel || regent)) return kElite;
            float roll = Random.value;
            float strength = Mathf.Clamp01((MarchRun.Stage + wave - 1) / 10f);
            if (roll < .004f + .015f * strength) return Random.value < .25f ? kWarden : kElite;
            if (roll < .025f + .045f * strength) return kCaptain;
            if (roll < .075f + .09f * strength)
            {
                int heavy = Random.Range(0, 4);
                return heavy == 0 ? aBigBrute : heavy == 1 ? aBehemoth : kHeavy;
            }
            if (roll < .16f + .13f * strength) return aArmoured;
            if (roll < .26f + .14f * strength) return Random.value < .7f ? Archer : aWraith;
            if (roll < .44f + .12f * strength) return Runner;
            return kHorde;
        }

        Enemy SpawnMarchEnemy(EnemyKind kind, Vector3 spot, bool unpaid)
        {
            float previousTell = Horde.NextTell;
            try
            {
                // The full warning has played. Start the faction's actual rise/step-out immediately.
                Horde.NextTell = .1f;
                var e = horde.Spawn(kind, spot, Look(spot), true,
                    marchStep.health * (1f + .08f * (wave - 1)) * TierHp,
                    marchStep.damage * (1f + .06f * (wave - 1)) * TierDmg);
                if (e) { e.noXp = unpaid; e.xpWorth = 0; }
                return e;
            }
            finally { Horde.NextTell = previousTell; }
        }

        void RequestMarchSummons(int count)
        {
            // A necromancer spends slots in the next groups. Its raised troops use the same warning and cap.
            if (MarchWaveAge >= 0f) marchSummons = Mathf.Min(4, marchSummons + count);
        }

        void CreditMarchWaveKill(Enemy e)
        {
            if (MarchWaveAge < 0f || IsMarchObjective(e)) return;
            lastMarchKill = time;
            int k = ++marchWave.kills, target = marchWave.killTarget;
            if (!e.noXp) e.xpWorth = (int)(marchWaveXp * k / target - marchWaveXp * (k - 1) / target);
            if (k == target) WipeMarchWave("kill target");
            else GameState.ObjectiveText = MarchKillObjective();
        }

        void WipeMarchWave(string reason)
        {
            marchWave.endReason = reason;
            marchWave.seconds = time - waveStart;
            foreach (var warning in marchWarnings) ReturnMarchMark(warning.mark);
            marchWarnings.Clear();
            marchGroupLeft = marchSummons = 0;
            bool previousSweep = sweeping;
            sweeping = true;
            try
            {
                foreach (var e in Enemy.All)
                {
                    if (!e.Alive || IsMarchObjective(e)) continue;
                    marchWave.wiped++;
                    e.Die(e.Pos + e.transform.forward);
                }
            }
            finally { sweeping = previousSweep; }
            ArenaLog.Add($"wave {wave}: {reason} at {marchWave.seconds:F1}s, {marchWave.kills} killed, {marchWave.wiped} wiped");
        }

        void TickMarchBreak(float dt)
        {
            GameState.ArenaQueuedPicks = Mathf.Max(0, pendingLevels);
            if (!cardsPhase || pendingLevels > 0 || levelUpAt >= 0f || GameState.Flow != FlowState.Battle) return;
            if (breakLeft < 0f) breakLeft = 2f;
            breakLeft -= dt;
            GameState.ArenaBreakLeft = Mathf.Max(0f, breakLeft);
            if (breakLeft > 0f) return;
            GameState.ArenaBreak = breakOn = cardsPhase = false;
            if (regent)
            {
                marchWave = null;
                BeginBannerDuel();
            }
            else if (lordDuel && wave == WaveCount)
            {
                GameState.BattleKind = "Lord";
                DuelDirector();
            }
            else StartWave(wave + 1);
        }
    }
}
#endif
