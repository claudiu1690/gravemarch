using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;
using Role = Gravemarch.Core.MarchRole;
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

    internal enum MarchRole { Basic, Fast, Ranged, Armour, Second, Brute, Captain, Caster, Giant, Warden, Bearer, Champion }

    internal static class MarchRoster
    {
        static readonly HashSet<(bool host, Role role)> met = new();
        static readonly (Role role, int step)[] Pale = {
            (Role.Fast, 1), (Role.Ranged, 2), (Role.Armour, 4), (Role.Second, 4),
            (Role.Brute, 5), (Role.Captain, 7), (Role.Caster, 7), (Role.Giant, 7)
        };
        static readonly (Role role, int step)[] Host = {
            (Role.Fast, 4), (Role.Ranged, 4), (Role.Armour, 4), (Role.Second, 4),
            (Role.Caster, 7), (Role.Giant, 7), (Role.Brute, 7)
        };
        internal static int Capture(bool host)
        {
            int mask = 0;
            foreach (var seen in met)
                if (seen.host == host) mask |= 1 << (int)seen.role;
            return mask;
        }

        internal static void Restore(int pale, int host)
        {
            met.Clear();
            foreach (Role role in Enum.GetValues(typeof(Role)))
            {
                int bit = 1 << (int)role;
                if ((pale & bit) != 0) met.Add((false, role));
                if ((host & bit) != 0) met.Add((true, role));
            }
        }
        internal static bool Met(bool host, Role role) => met.Contains((host, role));
        internal static bool Meet(bool host, Role role) => met.Add((host, role));

        internal static string Name(bool host, Role role) => role switch
        {
            Role.Basic => host ? "Cinder Thrall" : "Risen Soldier",
            Role.Fast => host ? "Ember Runner" : "Grave Runner",
            Role.Ranged => host ? "Cinder Hurler" : "Grave Ranger",
            Role.Armour => host ? "Cinder Legionary" : "Grave Guard",
            Role.Second => host ? "Gargoyle" : "Grave Wraith",
            Role.Brute => host ? "Cinder Fiend" : "Grave Behemoth",
            Role.Captain => host ? "Ember Captain" : "Bone Captain",
            Role.Caster => host ? "Ash Witch" : "Necromancer",
            Role.Giant => host ? "Slag Golem" : "Tomb-bearer",
            Role.Warden => "The Warden",
            Role.Bearer => "Banner-bearer",
            Role.Champion => "The Champion",
            _ => throw new ArgumentOutOfRangeException(nameof(role))
        };

        // Step and wave numbers here match the printed road. Courts are fixed even on a first visit.
        internal static Role[] Opening(int step, int wave, MarchRun.Node node)
        {
            bool host = node.Faction == "Cinder Host";
            if (node.Keep)
                return wave == 3
                    ? new[] { Role.Bearer, Role.Armour, Role.Armour, Role.Armour, Role.Armour, Role.Champion }
                    : new[] { Role.Bearer, Role.Armour, Role.Armour, Role.Armour, Role.Armour };
            if (wave == 1) return Array.Empty<Role>();
            if (node.Kind == StepKind.Lord)
            {
                if (step == 3) return new[] { Role.Armour, Role.Armour, Role.Armour, Role.Armour };
                if (step == 8) return new[] { Role.Warden, Role.Captain, Role.Captain };
                return host ? new[] { Role.Captain, Role.Brute, Role.Brute }
                    : new[] { Role.Captain, Role.Armour, Role.Armour, Role.Armour, Role.Armour };
            }
            if (step == 1 && wave != 3) return Array.Empty<Role>();
            foreach (var (role, earliest) in host ? Host : Pale)
            {
                if (step < earliest || Met(host, role) || (role == Role.Giant && wave != 4)) continue;
                if (role == Role.Captain) return new[] { role, Role.Basic, Role.Basic, Role.Basic, Role.Basic };
                int count = role switch { Role.Fast => 5, Role.Ranged or Role.Armour => 4,
                    Role.Second => 3, Role.Brute => 2, _ => 1 };
                var group = new Role[count];
                Array.Fill(group, role);
                return group;
            }
            return Array.Empty<Role>();
        }

        internal static string Preview(int step, MarchRun.Node node)
        {
            bool host = node.Faction == "Cinder Host";
            if (host && !Met(true, Role.Basic)) return Name(true, Role.Basic);
            int waves = node.Keep ? 3 : MarchRun.Waves(node.Kind == StepKind.Lord);
            for (int w = 1; w <= waves; w++)
                foreach (var role in Opening(step, w, node))
                    if (!Met(host, role)) return Name(host, role);
            return null;
        }
    }

    [Serializable]
    internal sealed class MarchKindCount
    {
        public string kind;
        public int count;
    }

    [Serializable]
    internal sealed class MarchWaveResult
    {
        public int wave, densityTarget, killTarget, kills, wiped, spawns, peakAliveWithin20m;
        public float targetSeconds, seconds, averageAliveWithin20m, secondsWithZeroWithin10m;
        public float minSpawnDistance, averageSpawnDistance;
        public float firstReachableWithin10mAt = -1f, longestReachableGapAfterContact;
        public int leftoversCarriedIn, killsDuringBreak, aliveAfterBreak;
        public List<MarchKindCount> kinds = new();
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
        float lastMarchGroup, nextMarchGroup, nextMarchMark, nextMarchReveal, marchAliveSeconds, marchSpawnMetres, marchGap;
        int marchGroupLeft, marchGroupSlot, marchSummons;
        long marchWaveXp, nextMarchWaveXp;
        int carriedAtBoundary, killsAcrossBreak, mixBodies, mixBasics;
        int BasicFloor => wave == 1 && MarchRun.Stage > 0 ? 70 : regent ? 40 : 50;
        bool firstHostCourt;
        Role[] marchOpening;
        Vector3[] openingSpots;
        GameObject[] openingMarks;
        float openingRevealAt, mixStartsAt, nextSingleOpeningAttempt;
        const float FormationAttemptSeconds = 5f;
        int singleOpeningIndex;
        string marchSpawnHold;
        int MarchCap => marchWave == null ? crowdCap : Mathf.Min(Mathf.CeilToInt(marchWave.densityTarget * 1.3f), crowdCap);
        string MarchPhase => over ? "ending" : regentAlone ? "regent duel" : duelPhase > 0 ? "lord duel" :
            breakOn ? "break" : marchWave == null ? "entering" :
            regent && MarchWaveAge < 0f && !bearerDown[courtWave - 1] ? "await bearer" : marchWave.endReason;

        int MarchObjectiveHp
        {
            get
            {
                var foe = regentAlone ? regentE : regent && courtWave > 0 ? bearers[courtWave - 1] : lord;
                return foe && foe.Alive ? Mathf.CeilToInt(foe.hp) : 0;
            }
        }

        // Exclude ticking clocks, mark retries and short spawn cadence from the progress comparison.
        internal (string phase, int wave, int kills, int spawns, int alive, int pending, int breakKills, int bossHp, int banners)
            MarchProgress => (MarchPhase, wave, marchWave?.kills ?? 0, marchWave?.spawns ?? 0, horde ? horde.Alive : 0,
                pendingLevels, killsAcrossBreak, MarchObjectiveHp, bannersBroken);

        internal string MarchWatchDetails()
        {
            string hold = GameState.Flow == FlowState.LevelUp ? "picker" : GameState.SigilChoiceOpen ? "sigil choice" :
                Time.timeScale <= 0f ? "paused" : breakOn ? "break" : MarchWaveAge < 0f ? MarchPhase : marchSpawnHold;
            return $"phase={MarchPhase} wave={wave} kills={marchWave?.kills ?? 0}/{marchWave?.killTarget ?? 0} " +
                $"alive={(horde ? horde.Alive : 0)} cap={MarchCap} spawnHold='{hold}' pendingPicks={pendingLevels} " +
                $"breakCard={MarchRun.BreakCard} cardsPhase={cardsPhase} pickDue={levelUpAt:F1} sigil={GameState.SigilChoiceOpen} " +
                $"timerPaused={Time.timeScale <= 0f} scale={Time.timeScale:F2} battleTime={time:F1} waveAge={MarchWaveAge:F1} " +
                $"safetyLeft={(marchWave == null ? 0f : Mathf.Max(0f, waveStart + marchWave.targetSeconds * 1.5f - time)):F1} " +
                $"breakLeft={breakLeft:F1} breakKills={killsAcrossBreak} mixIn={Mathf.Max(0f, mixStartsAt - time):F1} " +
                $"opening={marchOpening?.Length ?? 0} singleIndex={singleOpeningIndex} warnings={marchWarnings.Count} " +
                $"duel={duelPhase} objectiveHp={MarchObjectiveHp} banners={bannersBroken}";
        }
        Role? marchDebut;
        readonly Dictionary<Role, EnemyKind> marchKinds = new();
        readonly List<(Role role, float share)> marchShares = new();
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
            if (number == 1) PrepareMarchRoster();
            marchWave = new MarchWaveResult
            {
                wave = number, killTarget = spec.kills, densityTarget = spec.density,
                targetSeconds = MarchWaves.Seconds[number - 1],
                leftoversCarriedIn = carriedAtBoundary, killsDuringBreak = killsAcrossBreak,
                aliveAfterBreak = MarchSurvivorCount(), kills = Mathf.Min(spec.kills, killsAcrossBreak)
            };
            MarchWaveResults.Add(marchWave);
            marchWaveXp = number == 1 ? MarchBudget(number) : nextMarchWaveXp;
            carriedAtBoundary = killsAcrossBreak = mixBodies = mixBasics = 0;
            marchOpening = MarchRoster.Opening(MarchRun.Stage + 1, number, MarchRun.Current);
            marchDebut = marchOpening.Length > 0 && !lordDuel && !regent ? marchOpening[0] : (Role?)null;
            openingSpots = new Vector3[marchOpening.Length];
            openingMarks = new GameObject[marchOpening.Length];
            openingRevealAt = -1f;
            singleOpeningIndex = -1;
            nextSingleOpeningAttempt = time;
            marchSpawnHold = "wave start";
            mixStartsAt = time;
            SetMarchShares();
            marchAliveSeconds = marchSpawnMetres = marchGap = 0f;
            marchGroupLeft = marchSummons = 0;
            lastMarchGroup = time - 1.5f;
            nextMarchGroup = nextMarchMark = nextMarchReveal = time;
            GameState.ArenaWaves = marchStep.waves.Length;
            GameState.ObjectiveText = MarchKillObjective();
            ArenaWaveStarted?.Invoke(number, Array.Empty<Vector3>());
            if (marchWave.kills >= marchWave.killTarget) EndMarchWave("kill target");
        }

        internal int MarchKillTarget => marchWave != null && !breakOn && duelPhase == 0 && !regentAlone
            ? marchWave.killTarget : 0;
        internal int MarchWaveKills => marchWave?.kills ?? 0;

        string MarchKillObjective() => $"WAVE {wave}   KILLS {marchWave.kills} / {marchWave.killTarget}";

        void TickMarchCourt(float dt)
        {
            if (!MarchCourtInProgress) StartWave(++courtWave);
            int index = courtWave - 1;
            var bearer = bearers[index];
            bool alive = bearer && bearer.Alive && bearer.kind == kBearer;
            GameState.BearerAlive = alive;
            GameState.BearerPos = alive ? bearer.Pos : Vector3.zero;
            GameState.NextBearerIn = 0f;
            if (bearerOpen[index] && !alive && !bearerDown[index])
            {
                bearers[index] = null;
                RecordBrokenBanner(index);
            }
            if (breakOn) TickMarchBreak(dt);
            else TickMarchWave();
        }

        bool IsMarchObjective(Enemy e) => e == regentE || (regent && e.kind == kBearer);

        void TickMarchWave()
        {
            // A hit/XP callback can open a modal earlier in the same frame.
            if (GameState.Flow != FlowState.Battle || GameState.SigilChoiceOpen) return;
            bool expired = time - waveStart >= marchWave.targetSeconds * 1.5f;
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
                int cap = MarchCap - objectives;
                SampleMarchCrowd(near, close, reachable);
                if (expired)
                    EndMarchWave("safety timer");
                else
                {
                    MarchStream(hero, near, reachable, all, cap);
                    return;
                }
            }

            if (regent && !bearerDown[courtWave - 1])
            {
                int index = courtWave - 1;
                if (!expired)
                {
                    // Carried kills can finish the quota before its bearer has entered.
                    if (!bearerOpen[index]) SendBearer(index);
                    GameState.ObjectiveText = "KILL THE BANNER-BEARER";
                    return;
                }
                // The court retreats on the hard deadline, including an unplaced or unreachable bearer.
                var bearer = bearers[index];
                if (bearer && bearer.Alive && bearer.kind == kBearer) horde.Despawn(bearer);
                bearers[index] = null;
                GameState.BearerAlive = false;
                RecordBrokenBanner(index);
                RegentLog.Add($"court {courtWave}: banner forfeited at the safety deadline");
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
            if (marchOpening.Length > 0)
            {
                if (marchWave.seconds < FormationAttemptSeconds)
                {
                    TickMarchOpening(hero, cap - all);
                    return;
                }
                // At a wall or a crowded boundary, warn each required body independently.
                // Once the formation window expires a missing slot or spot cannot lock the mix.
                if (singleOpeningIndex < 0)
                {
                    ClearOpeningMarks();
                    singleOpeningIndex = 0;
                }
                if (TickSingleMarchOpening(hero, cap - all - marchWarnings.Count)) return;
            }
            if (time < mixStartsAt) { marchSpawnHold = "debut alone"; return; }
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
            if (all + marchWarnings.Count >= cap) { marchSpawnHold = "density cap"; return; }
            if (marchGroupLeft <= 0 || time < nextMarchMark) { marchSpawnHold = "group cadence"; return; }
            nextMarchMark = time + Random.Range(.09f, .14f);
            bool closeSpot = marchGroupSlot < 2 || reachable < 3;
            if (!FindMarchSpot(hero, closeSpot, out var spot)) { marchSpawnHold = "no safe mark"; return; }
            marchSpawnHold = "none";
            bool unpaid = marchSummons > 0;
            var kind = unpaid ? kHorde : PickMarchKind(Random.value);
            if (unpaid) marchSummons--;
            int bodies = Host && kind == marchKinds[Role.Second] ? 3 : 1;
            if (kind != kHorde && !EnoughMarchBasics(bodies)) kind = kHorde;
            int sizeMarked = 1;
            if (Host && kind == marchKinds[Role.Second])
            {
                if (cap - all - marchWarnings.Count >= 3 && MarkGargoyleFlanks(hero, spot, kind)) sizeMarked = 3;
                else kind = kHorde;
            }
            MarkMarchEnemy(spot, kind, unpaid);
            marchGroupLeft = Mathf.Max(0, marchGroupLeft - sizeMarked);
            marchGroupSlot += sizeMarked;
        }

        bool EnoughMarchBasics(int incoming)
        {
            // Reserve the floor against the paid stream, including telegraphed bodies. A compulsory
            // opening can start below the floor; basics then fill the shortfall. Summons have no share.
            int basics = mixBasics, total = mixBodies + incoming;
            foreach (var warning in marchWarnings)
            {
                if (warning.unpaid) continue;
                total++;
                if (warning.kind == kHorde) basics++;
            }
            return basics * 100 >= total * BasicFloor;
        }

        void MarkMarchEnemy(Vector3 spot, EnemyKind kind, bool unpaid) =>
            marchWarnings.Add((time + MarchWarningSeconds, spot, kind, unpaid, TakeMarchMark(spot)));

        bool MarkGargoyleFlanks(Vector3 hero, Vector3 centreSpot, EnemyKind kind)
        {
            Vector3 side = Vector3.Cross(Vector3.up, Flat2(centreSpot - hero).normalized) * 1.8f;
            bool Flank(Vector3 p, out Vector3 flank)
            {
                flank = default;
                if ((nav != null && !nav.Snap(p, 1f, out p)) ||
                    !NavMesh.SamplePosition(p, out var hit, 1f, NavMesh.AllAreas)) return false;
                flank = hit.position;
                if (!MarchSpotSafe(flank, hero, 7f) || Flat2(flank - centreSpot).sqrMagnitude < 1.5f) return false;
                foreach (var warning in marchWarnings)
                    if (Flat2(warning.spot - flank).sqrMagnitude < 1.5f) return false;
                return true;
            }
            if (!Flank(centreSpot - side, out var left) || !Flank(centreSpot + side, out var right) ||
                Flat2(left - right).sqrMagnitude < 1.5f) return false;
            MarkMarchEnemy(left, kind, false);
            MarkMarchEnemy(right, kind, false);
            return true;
        }

        bool FindMarchSpot(Vector3 hero, bool close, out Vector3 spot, bool rangedOpening = false)
        {
            for (int attempt = 0; attempt < 18; attempt++)
            {
                float angle = Random.value * 2f * Mathf.PI;
                bool opening = marchWave.spawns == 0 && marchWarnings.Count < 2;
                float radius = rangedOpening ? Random.Range(11f, 14f) :
                    close ? Random.Range(7f, opening ? 7.8f : 9.3f) : Random.Range(8f, 18f);
                var p = hero + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                if (nav != null && !nav.Snap(p, 1.5f, out p)) continue;
                if (!NavMesh.SamplePosition(p, out var hit, 1.5f, NavMesh.AllAreas)) continue;
                p = hit.position;
                if (rangedOpening && Flat2(p - hero).sqrMagnitude is < 121f or > 196f) continue;
                if (!MarchSpotSafe(p, hero, 7f) || close && Flat2(p - hero).sqrMagnitude > 100f) continue;
                // Prefer a visible first mark. At a wall, try the other safe flanks too.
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

        void PrepareMarchRoster()
        {
            // Clone only the march variants. The campaign can still use its pooled variant and fallback bodies.
            void Add(Role role, EnemyKind source)
            {
                var name = MarchRoster.Name(Host, role);
                marchKinds[role] = source.With(source.id, name, new[] { source.models[0] }, source.scale);
            }
            Add(Role.Basic, kHorde);
            Add(Role.Fast, Host ? EnemyKind.CinderRunner : EnemyKind.PaleRunner);
            Add(Role.Ranged, Host ? EnemyKind.CinderHurler : EnemyKind.SkeletonArcher);
            Add(Role.Armour, aArmoured);
            Add(Role.Second, aWraith);
            if (Host)
            {
                var fiend = EnemyKind.CinderBrute.With("fiend", "Cinder Fiend", new[] { "CH_Fiend" }, 1.2f);
                fiend.hp *= 1.5f;
                Add(Role.Brute, fiend);
            }
            else Add(Role.Brute, kHeavy);
            Add(Role.Captain, kCaptain);
            Add(Role.Caster, kElite);
            Add(Role.Giant, aBigBrute);
            if (!Host)
            {
                Add(Role.Warden, kWarden);
                Add(Role.Champion, kChampion);
                if (regent)
                {
                    Add(Role.Bearer, kBearer);
                    kBearer = marchKinds[Role.Bearer];
                }
            }
            firstHostCourt = Host && lordDuel && !MarchRoster.Met(true, Role.Basic);
            kHorde = marchKinds[Role.Basic];
        }

        // Shares after the opening group. The route examples refine the general weights.
        void SetMarchShares()
        {
            marchShares.Clear();
            int step = MarchRun.Stage + 1;
            bool Available(Role r) => regent || MarchRoster.Met(Host, r) || Array.IndexOf(marchOpening, r) >= 0;
            void Add(Role r, float weight)
            {
                if (Available(r)) marchShares.Add((r, weight));
            }
            if (firstHostCourt) return;
            float fast = wave == 4 ? (step == 1 ? 30 : 25) : 20;
            float ranged = 12, armour = 12, second = Host ? 8 : 4, brute = 6;
            if (Host && marchDebut == Role.Armour) fast = 20;
            if (wave == 1 && step == 2 && !Host) fast = 25;
            if (wave == 1 && !Host && step == 4)
            {
                fast = 15; ranged = 8; armour = 7;
            }
            if (marchDebut == Role.Ranged && !Host) ranged = 10;
            // Catch-up debuts without an explicit road example get a stronger first showing.
            if (marchDebut == Role.Brute && step != 5) brute = 20;
            if (marchDebut == Role.Armour && !Host && !lordDuel) armour = 20;
            Add(Role.Fast, fast);
            if (!Host && Available(Role.Second))
            {
                second = ranged / 3;
                ranged -= second;
            }
            Add(Role.Ranged, ranged);
            Add(Role.Armour, armour);
            Add(Role.Second, second);
            Add(Role.Brute, brute);

            float total = 0;
            foreach (var entry in marchShares) total += entry.share;
            float max = 100 - BasicFloor;
            if (total > max)
                for (int i = 0; i < marchShares.Count; i++)
                    marchShares[i] = (marchShares[i].role, marchShares[i].share * max / total);
        }

        int MarchPopulation(Role role)
        {
            var kind = marchKinds[role];
            int count = 0;
            foreach (var e in Enemy.All)
                if (e.Alive && e.kind == kind) count++;
            foreach (var warning in marchWarnings)
                if (warning.kind == kind) count++;
            return count;
        }

        bool CanAddMarchRole(Role role, int count)
        {
            if (role == Role.Ranged || (!Host && role == Role.Second))
                return count + MarchPopulation(Role.Ranged) + (Host ? 0 : MarchPopulation(Role.Second)) <= 6;
            if (role == Role.Brute) return count + MarchPopulation(role) <= 3;
            if (role == Role.Captain) return count + MarchPopulation(role) <= (MarchRun.Stage >= 7 ? 2 : 1);
            if (role == Role.Caster) return count + MarchPopulation(role) <= (regent ? 2 : 1);
            return true;
        }

        bool MarchSpecialDue(Role role)
        {
            if (!(regent || MarchRoster.Met(Host, role)) || !CanAddMarchRole(role, 1)) return false;
            var kind = marchKinds[role];
            foreach (var entry in marchWave.kinds)
                if (entry.kind == kind.name) return false;
            foreach (var warning in marchWarnings)
                if (warning.kind == kind) return false;
            return true;
        }

        EnemyKind PickMarchKind(float draw)
        {
            if ((wave >= 3 || (regent && wave == 2)) && MarchSpecialDue(Role.Captain))
                return marchKinds[Role.Captain];
            if ((wave >= 3 || (wave == 2 && (regent || MarchRun.Stage == 7))) && MarchSpecialDue(Role.Caster))
                return marchKinds[Role.Caster];

            // A gargoyle draw places three bodies. Weight the draw by one third so the share counts bodies.
            float drawTotal = 100;
            foreach (var entry in marchShares)
                if (Host && entry.role == Role.Second) drawTotal -= entry.share * 2 / 3;
            float roll = draw * drawTotal;
            foreach (var (role, share) in marchShares)
            {
                bool trio = Host && role == Role.Second;
                roll -= trio ? share / 3 : share;
                if (roll >= 0) continue;
                if (!CanAddMarchRole(role, 1)) break;
                return marchKinds[role];
            }
            return kHorde;
        }

        static bool MarchVisible(Vector3 p)
        {
            if (!GM.I.cam) return false;
            var view = GM.I.cam.WorldToViewportPoint(p + Vector3.up);
            return view.z > 0 && view.x >= .04f && view.x <= .96f && view.y >= .04f && view.y <= .96f;
        }

        bool OpeningSpotSafe(int i, Vector3 hero, float minimum)
        {
            Vector3 p = openingSpots[i];
            if (!MarchSpotSafe(p, hero, minimum) || !MarchVisible(p)) return false;
            if (marchKinds[marchOpening[i]].behaviour != "archer") return true;
            float range = Flat2(p - hero).magnitude;
            return range >= 11 && range <= 14;
        }

        bool PlaceMarchOpening(Vector3 hero)
        {
            // Face the formation towards the hero. Ranks use one shared axis even on a visible flank.
            Vector3 forward = Flat2(Hero.I.transform.forward).normalized;
            bool ranged = marchKinds[marchOpening[0]].behaviour == "archer";
            bool escort = marchOpening.Length > 1 && marchOpening[0] != marchOpening[1];
            for (int attempt = 0; attempt < 30; attempt++)
            {
                float angle = Random.Range(-110f, 110f);
                Vector3 away = Quaternion.Euler(0, angle, 0) * forward;
                Vector3 right = Vector3.Cross(Vector3.up, away);
                Vector3 anchor = hero + away * (ranged ? 12.4f : Random.Range(8.5f, 11f));
                bool valid = true;
                for (int i = 0; i < marchOpening.Length; i++)
                {
                    Vector3 p = anchor;
                    if (!escort) p += right * ((i - (marchOpening.Length - 1) * .5f) * 1.6f);
                    else if (i > 0)
                    {
                        int guards = regent ? 4 : marchOpening.Length - 1;
                        if (i > guards) p += away * 3.8f;
                        else p += right * ((i - (guards + 1) * .5f) * 2.4f) + away * (guards == 2 ? .4f : 1.9f);
                    }
                    if ((nav != null && !nav.Snap(p, 1f, out p)) ||
                        !NavMesh.SamplePosition(p, out var hit, 1f, NavMesh.AllAreas)) { valid = false; break; }
                    openingSpots[i] = hit.position;
                    if (!OpeningSpotSafe(i, hero, 7f)) { valid = false; break; }
                    for (int j = 0; j < i; j++)
                        if (Flat2(openingSpots[j] - hit.position).sqrMagnitude < 1f) { valid = false; break; }
                    if (!valid) break;
                }
                if (valid) return true;
            }
            return false;
        }

        void ClearOpeningMarks()
        {
            for (int i = 0; i < openingMarks.Length; i++)
                if (openingMarks[i]) { ReturnMarchMark(openingMarks[i]); openingMarks[i] = null; }
            openingRevealAt = -1f;
        }

        int OpeningCount(Role role)
        {
            int count = 0;
            foreach (var member in marchOpening) if (member == role) count++;
            return count;
        }

        void TickMarchOpening(Vector3 hero, int room)
        {
            if (room < marchOpening.Length) { marchSpawnHold = "formation capacity"; return; }
            if (openingRevealAt < 0f)
            {
                for (int i = 0; i < marchOpening.Length; i++)
                {
                    var role = marchOpening[i];
                    if (Array.IndexOf(marchOpening, role) == i && !CanAddMarchRole(role, OpeningCount(role)))
                    { marchSpawnHold = "formation role cap"; return; }
                }
                if (!PlaceMarchOpening(hero)) { marchSpawnHold = "no formation site"; return; }
                for (int i = 0; i < openingSpots.Length; i++) openingMarks[i] = TakeMarchMark(openingSpots[i]);
                openingRevealAt = time + MarchWarningSeconds;
                marchSpawnHold = "formation warning";
                return;
            }
            if (time < openingRevealAt) return;
            ClearOpeningMarks();
            for (int i = 0; i < marchOpening.Length; i++)
                if (!OpeningSpotSafe(i, hero, 6f)) { marchSpawnHold = "formation site moved"; return; }
            var names = new List<string>();
            for (int i = 0; i < marchOpening.Length; i++)
                RevealMarchRole(i, names);
            if (names.Count > 0) StartCoroutine(ShowMarchNames(names));
            mixStartsAt = time + 3f;
            marchOpening = Array.Empty<Role>();
        }

        bool TickSingleMarchOpening(Vector3 hero, int room)
        {
            int i = singleOpeningIndex;
            if (openingRevealAt < 0f)
            {
                if (time < nextSingleOpeningAttempt || room <= 0 || !CanAddMarchRole(marchOpening[i], 1)) return false;
                bool ranged = marchKinds[marchOpening[i]].behaviour == "archer";
                if (!FindMarchSpot(hero, false, out openingSpots[i], ranged)) return false;
                openingMarks[i] = TakeMarchMark(openingSpots[i]);
                openingRevealAt = time + MarchWarningSeconds;
                marchSpawnHold = "single opening warning";
                return true;
            }
            if (time < openingRevealAt) return true;
            ClearOpeningMarks();
            if (room <= 0 || !MarchSpotSafe(openingSpots[i], hero, 6f))
            {
                // Give the ordinary stream enough time to mark and reveal between failed retries.
                nextSingleOpeningAttempt = time + MarchWarningSeconds + 1.5f;
                return false;
            }
            var names = new List<string>();
            RevealMarchRole(i, names);
            if (names.Count > 0) StartCoroutine(ShowMarchNames(names));
            if (++singleOpeningIndex == marchOpening.Length)
            {
                if (marchWarnings.Count == 0 && mixBodies == marchOpening.Length) mixStartsAt = time + 3f;
                marchOpening = Array.Empty<Role>();
            }
            return true;
        }

        void RevealMarchRole(int i, List<string> names)
        {
            var role = marchOpening[i];
            var e = SpawnMarchEnemy(marchKinds[role], openingSpots[i], false);
            if (!e) throw new InvalidOperationException("Missing march showcase body: " + marchKinds[role].models[0]);
            if (role == Role.Bearer)
            {
                bearers[courtWave - 1] = e;
                bearerOpen[courtWave - 1] = true;
                GameState.BearerAlive = true;
                GMAudio.Play("bell");
            }
            if (MarchRoster.Meet(Host, role))
            {
                string name = MarchRoster.Name(Host, role);
                if (OpeningCount(role) > 1)
                    name = name.EndsWith("Legionary") ? "Cinder Legionaries" : name + "s";
                names.Add(name.ToUpperInvariant());
            }
        }

        System.Collections.IEnumerator ShowMarchNames(List<string> names)
        {
            var banner = GMUIRoot.Instance ? GMUIRoot.Instance.banner : null;
            if (!banner) yield break;
            foreach (var name in names)
            {
                banner.ShowNow(name, "");
                yield return new WaitForSecondsRealtime(1.5f);
                if (banner && banner.title && banner.title.text == name) banner.Hide();
            }
        }

        Enemy SpawnMarchEnemy(EnemyKind kind, Vector3 spot, bool unpaid)
        {
            float previousTell = Horde.NextTell;
            try
            {
                // The full warning has played. Start the faction's actual rise/step-out immediately.
                Horde.NextTell = .1f;
                float hp = marchStep.health * (1f + .08f * (wave - 1)) * TierHp;
                float blows = marchStep.damage * (1f + .06f * (wave - 1)) * TierDmg;
                if (kind == kBearer) { hp = HpMulR(time); blows = DmgMulR(time); }
                if (regent && kind == marchKinds[Role.Champion]) hp = .4f * regentE.maxHp / kind.hp;
                var e = horde.Spawn(kind, spot, Look(spot), true, hp, blows);
                if (e)
                {
                    e.noXp = unpaid;
                    e.xpWorth = 0;
                    if (!unpaid)
                    {
                        mixBodies++;
                        if (kind == kHorde) mixBasics++;
                    }
                }
                return e;
            }
            finally { Horde.NextTell = previousTell; }
        }

        void RequestMarchSummons(int count)
        {
            // A necromancer spends slots in the next groups. Its raised troops use the same warning and cap.
            if (MarchWaveAge >= 0f) marchSummons = Mathf.Min(4, marchSummons + count);
        }

        void RecordMarchSpawn(Enemy e)
        {
            if (MarchWaveAge < 0f) return;
            var count = marchWave.kinds.Find(entry => entry.kind == e.kind.name);
            if (count == null)
            {
                count = new MarchKindCount { kind = e.kind.name };
                marchWave.kinds.Add(count);
            }
            count.count++;
            if (e.kind == kHorde) MarchRoster.Meet(Host, Role.Basic);
            float distance = Flat2(e.Pos - Hero.I.transform.position).magnitude;
            marchSpawnMetres += distance;
            marchWave.spawns++;
            if (marchWave.spawns == 1 || distance < marchWave.minSpawnDistance) marchWave.minSpawnDistance = distance;
            marchWave.averageSpawnDistance = marchSpawnMetres / marchWave.spawns;
        }

        long MarchBudget(int number) => (long)Math.Round(RemainingBudget(number / (double)marchStep.waves.Length));
        static int MarchKillXp(long budget, int k, int target) =>
            (int)(budget * k / target - budget * (k - 1) / target);

        void CreditMarchWaveKill(Enemy e)
        {
            if (marchWave == null || IsMarchObjective(e)) return;
            if (MarchWaveAge < 0f)
            {
                // A single swing can cross the boundary. Credit the remaining hits and combat
                // during the picker break to the next target, before its first mark is placed.
                if (wave < WaveCount)
                {
                    int k = ++killsAcrossBreak;
                    int nextTarget = marchStep.waves[wave].kills;
                    if (!e.noXp) e.xpWorth = k <= nextTarget ? MarchKillXp(nextMarchWaveXp, k, nextTarget) : 0;
                }
                return;
            }
            int killsThisWave = ++marchWave.kills, target = marchWave.killTarget;
            if (!e.noXp) e.xpWorth = MarchKillXp(marchWaveXp, killsThisWave, target);
            if (killsThisWave >= target) EndMarchWave("kill target", e.noXp ? 0 : e.xpWorth);
            else GameState.ObjectiveText = MarchKillObjective();
        }

        void EndMarchWave(string reason, int xpBeingAwarded = 0)
        {
            marchWave.endReason = reason;
            marchWave.seconds = time - waveStart;
            ClearOpeningMarks();
            foreach (var warning in marchWarnings) ReturnMarchMark(warning.mark);
            marchWarnings.Clear();
            marchGroupLeft = marchSummons = 0;
            if (wave < WaveCount)
            {
                carriedAtBoundary = MarchSurvivorCount();
                nextMarchWaveXp = Math.Max(0, MarchBudget(wave + 1) - xpBeingAwarded);
            }
            else if (!lordDuel && !regent) ClearMarchSurvivors();
            var log = regent ? RegentLog : ArenaLog;
            log.Add($"wave {wave}: {reason} at {marchWave.seconds:F1}s, {marchWave.kills} killed");
        }

        int MarchSurvivorCount()
        {
            int alive = 0;
            foreach (var e in Enemy.All)
                if (e.Alive && !IsMarchObjective(e)) alive++;
            return alive;
        }

        void ClearMarchSurvivors()
        {
            bool previousSweep = sweeping;
            sweeping = true;
            try
            {
                foreach (var e in Enemy.All)
                {
                    if (!e.Alive || IsMarchObjective(e)) continue;
                    marchWave.wiped++;
                    e.noXp = true;
                    e.xpWorth = 0;
                    e.Die(e.Pos + e.transform.forward);
                }
            }
            finally { sweeping = previousSweep; }
        }

        void TickMarchBreak(float dt)
        {
            GameState.ArenaQueuedPicks = Mathf.Max(0, pendingLevels);
            if (GameState.Flow != FlowState.Battle || GameState.SigilChoiceOpen) return;
            // The picker has returned (including an empty offer). Only owed picks can hold the break.
            if (!cardsPhase) { MarchRun.BreakCard = false; StartCards(); }
            if (pendingLevels > 0)
            {
                if (levelUpAt < 0f) levelUpAt = Time.time;
                return;
            }
            levelUpAt = -1f;
            if (breakLeft < 0f) breakLeft = 2f;
            breakLeft -= dt;
            GameState.ArenaBreakLeft = Mathf.Max(0f, breakLeft);
            if (breakLeft > 0f) return;
            GameState.ArenaBreak = breakOn = cardsPhase = false;
            if (regent)
            {
                if (wave < WaveCount) StartWave(++courtWave);
                else
                {
                    ClearMarchSurvivors();
                    marchWave = null;
                    StandAlone();
                }
            }
            else if (lordDuel && wave == WaveCount)
            {
                ClearMarchSurvivors();
                GameState.BattleKind = "Lord";
                DuelDirector();
            }
            else StartWave(wave + 1);
        }
    }
}
