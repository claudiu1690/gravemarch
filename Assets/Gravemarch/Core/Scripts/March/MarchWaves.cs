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
        internal readonly float health, damage, groupIntervalScale;
        internal readonly (int density, int? kills)[] waves;

        MarchWaves(float health, float damage, float groupIntervalScale, params (int density, int? kills)[] waves)
        {
            this.health = health;
            this.damage = damage;
            this.groupIntervalScale = groupIntervalScale;
            this.waves = waves;
        }

        // Ordered pairs are the nearby population and the number of earned kills, by wave.
        static readonly Dictionary<(int, StepKind), MarchWaves> Steps = new()
        {
            [(0, StepKind.Battle)] = new( .60f,  .26f, 1f,  (20, 24), (28, 42), (36, 68), (45, 105)),
            [(1, StepKind.Battle)] = new( .78f,  .38f, 1f,  (25, 30), (33, 50), (41, 79), (49, 117)),
            [(2, StepKind.Lord)]   = new( .96f,  .54f, 1f,  (32, 36), (49, 60)),
            [(3, StepKind.Battle)] = new(1.16f,  .64f, 1f,  (36, 40), (44, 66), (52, 95), (57, 136)),
            [(4, StepKind.Battle)] = new(1.72f, 1.00f, .90f, (45, 45), (54, 71), (62, 103), (68, 147)),
            [(5, StepKind.Lord)]   = new(4.55f, 2.15f, .68f, (64, 49), (81, 77)),
            [(6, StepKind.Battle)] = new(6.50f, 2.45f, .65f, (71, 53), (79, 83), (86, 116), (94, 165)),
            [(7, StepKind.Lord)]   = new(8.00f, 2.70f, .59f, (85, 58), (95, 90)),
            [(8, StepKind.Keep)]   = new(9.40f, 3.05f, .56f, (85, 64), (92, 96), (98, 132)),
        };

        static readonly Dictionary<(int, StepKind, bool), MarchWaves> Variants = new();

        internal static MarchWaves Current
        {
            get
            {
                var node = MarchRun.Current;
                bool named = node.Elite || node.Lord != null && !ReviewFlags.LordDuel;
                var original = Steps[(MarchRun.Stage, node.Kind)];
                bool retune = ReviewFlags.MarchRetune && node.Line is >= 2 and <= 4;
                if (!named && !retune) return original;
                var key = (node.Line, node.Kind, named);
                if (Variants.TryGetValue(key, out var cached)) return cached;

                var waves = new (int density, int? kills)[node.Lord != null && named ? 3 : original.waves.Length];
                Array.Copy(original.waves, waves, original.waves.Length);
                if (retune)
                {
                    // Candidate for the first density pass. Spawn geometry, quotas and strength stay at baseline.
                    (waves[0].density, waves[1].density) = node.Line switch
                    {
                        2 => (22, 28),
                        3 => (28, 43),
                        _ => (31, 38),
                    };
                }
                if (named)
                    waves[^1] = (Mathf.FloorToInt(.7f * waves[^2].density + .5f), null);
                return Variants[key] = new MarchWaves(original.health, original.damage, original.groupIntervalScale, waves);
            }
        }
        internal static readonly float[] Seconds = { 25f, 35f, 45f, 60f };

        internal static float CapSpecialDamage(float damage, float maxHp, Enemy source, int projectileRank)
        {
            if (Battle.I)
            {
                Battle.I.RecordMarchHit(source, projectileRank, damage);
                if (Battle.I.NamedMarchWon) return 0f;
            }
            if (!MarchRun.Active || MarchRun.Stage < 0 || MarchRun.Stage > 1) return damage;
            // Projectiles carry the shooter's rank at release: captain (1), elite (2), or warden (3).
            bool special = source
                ? (source.kind.captain || source.kind.elite) && (source.curAttack == "e_slam_elite" || source.curAttack == "e_slam")
                : projectileRank >= 1 && projectileRank <= 3;
            return special ? Mathf.Min(damage, .15f * maxHp) : damage;
        }
    }

    internal enum MarchRole
    {
        Basic, Fast, Ranged, Armour, Second, Brute, Captain, Caster, Giant, Warden, Bearer, Champion,
        Named, FrostShield, FrostHalberd
    }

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

        internal static Role[] CaptainCourt(bool host) => host
            ? new[] { Role.Captain, Role.Brute, Role.Brute }
            : new[] { Role.Captain, Role.Armour, Role.Armour, Role.Armour, Role.Armour };

        internal static Role[] NamedCourt(MarchRun.Node node)
        {
            if (node.Lord != null)
            {
                var court = new List<Role> { Role.Named };
                court.AddRange(Opening(node.Line, 2, node));
                if (Gear.EnemyTier >= 2) court.Add(Role.Captain);
                return court.ToArray();
            }
            return node.Domain switch
            {
                Domain.Frost => new[] { Role.Named, Role.FrostShield, Role.FrostHalberd, Role.FrostHalberd, Role.FrostShield },
                Domain.Hex => new[] { Role.Named, Role.Brute, Role.Brute },
                _ => new[] { Role.Named, Role.Armour, Role.Armour, Role.Armour, Role.Armour },
            };
        }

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
                // The Warden is an undead body; a demon Lord at the gates keeps the Host's court.
                if (step == 8 && !host) return new[] { Role.Warden, Role.Captain, Role.Captain };
                return CaptainCourt(host);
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
        public float minSpawnDistance, averageSpawnDistance, minMarkDistance;
        public int farSpawns;
        public float averageFarDistance; // Horizontal hero-to-mark distance when the promise was made.
        public int marksPlaced, marksRevealed, marksDropped, marksCancelled;
        public float firstReachableWithin10mAt = -1f, longestReachableGapAfterContact;
        public int leftoversCarriedIn, killsDuringBreak, aliveAfterBreak;
        public List<MarchKindCount> kinds = new();
        public string endReason = "in progress";
        public string namedTarget;
    }

    public partial class Battle
    {
        internal readonly List<MarchWaveResult> MarchWaveResults = new();
        MarchWaveResult marchWave;
        MarchWaves marchStep;
        bool NamedMarchWave => marchWave != null && marchWave.killTarget < 0;
        bool forcedMarchCourt;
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
        float lastMarchGroup, nextMarchGroup, nextMarchMark, marchAliveSeconds, marchSpawnMetres, marchGap;
        int marchGroupLeft, marchGroupSlot, marchSummons, marchFarMarked;
        long marchWaveXp, nextMarchWaveXp;
        int carriedAtBoundary, killsAcrossBreak, mixBodies, mixBasics;
        int BasicFloor => wave == 1 && MarchRun.Stage > 0 ? 70 : regent ? 40 : 50;
        bool firstHostCourt;
        Role[] marchOpening;
        Vector3[] openingSpots;
        float mixStartsAt;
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
                var foe = regentAlone ? regentE : regent && courtWave > 0 ? bearers[courtWave - 1] : Named;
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
                $"safetyLeft={(marchWave == null || NamedMarchWave ? 0f : Mathf.Max(0f, waveStart + marchWave.targetSeconds * 1.5f - time)):F1} " +
                $"breakLeft={breakLeft:F1} breakKills={killsAcrossBreak} mixIn={Mathf.Max(0f, mixStartsAt - time):F1} " +
                $"opening={marchOpening?.Length ?? 0} singleIndex={singleOpeningIndex} warnings={marchWarnings.Count} " +
                $"duel={duelPhase} objectiveHp={MarchObjectiveHp} banners={bannersBroken}";
        }
        Role? marchDebut;
        readonly Dictionary<Role, EnemyKind> marchKinds = new();
        readonly List<(Role role, float share)> marchShares = new();
        const float MarchWarningSeconds = 1f;
        const float MarchFarShare = .25f, MarchFarMin = 20f, MarchFarMax = 35f;
        readonly Queue<(float at, Vector3 spot, Quaternion facing, EnemyKind kind, bool unpaid, Role? opening, GameObject mark, float farDistance)> marchWarnings = new();
        readonly Stack<GameObject> marchMarks = new();
        readonly List<ParticleSystem> marchDust = new();
        // 2026-12-05 (owner review: "that fire that demons spawn from... it changed and it looks bad"): the Cinder Host's
        // rift was switched off at the reveal, so its flare, flash, ash and cooling scorch never played and the demon walked
        // out of nothing. The rift now starts so its flare lands on the reveal (its own tell is 0.8 s, the march's warning
        // 1 s) and plays out its full life before it goes back to the pool.
        const float RiftTell = .8f, RiftTail = 1.6f;
        readonly List<(GameObject mark, float playAt, float returnAt)> riftMarks = new();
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
            var node = MarchRun.Current;
            marchWave = new MarchWaveResult
            {
                wave = number, killTarget = spec.kills ?? -1, densityTarget = spec.density,
                namedTarget = spec.kills.HasValue ? null : node.Lord ?? node.Captain,
                targetSeconds = MarchWaves.Seconds[number - 1],
                leftoversCarriedIn = carriedAtBoundary, killsDuringBreak = killsAcrossBreak,
                aliveAfterBreak = MarchSurvivorCount(), kills = spec.kills.HasValue ? Mathf.Min(spec.kills.Value, killsAcrossBreak) : 0,
            };
            MarchWaveResults.Add(marchWave);
            marchWaveXp = number == 1 || NamedMarchWave ? MarchBudget(number) : nextMarchWaveXp;
            carriedAtBoundary = killsAcrossBreak = mixBodies = mixBasics = 0;
            bool captainCourt = node.Elite && number is 2 or 3 ||
                node.Kind == StepKind.Battle && !node.Elite && Gear.EnemyTier >= 2 && number == WaveCount;
            forcedMarchCourt = NamedMarchWave || captainCourt;
            marchOpening = NamedMarchWave ? MarchRoster.NamedCourt(node) : captainCourt ? MarchRoster.CaptainCourt(Host) :
                MarchRoster.Opening(node.Line, number, node);
            if (NamedMarchWave) ReserveNamedCourt();
            marchDebut = marchOpening.Length > 0 && !forcedMarchCourt && node.Lord == null && !regent ? marchOpening[0] : (Role?)null;
            openingSpots = new Vector3[marchOpening.Length];
            singleOpeningIndex = 0;
            marchSpawnHold = "wave start";
            mixStartsAt = time;
            SetMarchShares();
            marchAliveSeconds = marchSpawnMetres = marchGap = 0f;
            marchGroupLeft = marchSummons = marchFarMarked = 0;
            lastMarchGroup = time - 1.5f;
            nextMarchGroup = nextMarchMark = time;
            GameState.ArenaWaves = marchStep.waves.Length;
            GameState.ObjectiveText = NamedMarchWave ? MarchNamedObjective : MarchKillObjective();
            ArenaWaveStarted?.Invoke(number, Array.Empty<Vector3>());
            if (!NamedMarchWave && marchWave.kills >= marchWave.killTarget) EndMarchWave("kill target");
        }

        void ReserveNamedCourt()
        {
            // The new, smaller density still needs room for its opening. Keep the nearest survivors.
            var survivors = new List<Enemy>();
            foreach (var e in Enemy.All)
                if (e && e.Alive) { e.noXp = true; e.xpWorth = 0; survivors.Add(e); }
            int keep = Mathf.Max(0, MarchCap - marchOpening.Length);
            if (survivors.Count <= keep) return;
            var hero = Hero.I.transform.position;
            survivors.Sort((a, b) => Flat2(a.Pos - hero).sqrMagnitude.CompareTo(Flat2(b.Pos - hero).sqrMagnitude));
            for (int i = keep; i < survivors.Count; i++)
            {
                horde.Despawn(survivors[i]);
                marchWave.wiped++;
            }
        }

        internal int MarchKillTarget => marchWave != null && !NamedMarchWave && !breakOn && duelPhase == 0 && !regentAlone
            ? marchWave.killTarget : 0;
        internal int MarchWaveKills => marchWave?.kills ?? 0;

        string MarchKillObjective() => $"WAVE {wave}   KILLS {marchWave.kills} / {marchWave.killTarget}";
        string MarchNamedObjective => ("Defeat " + marchWave.namedTarget).ToUpperInvariant();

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

        bool IsMarchObjective(Enemy e) => e == regentE || (regent && e.kind == kBearer) || e == Named;

        void TickMarchWave()
        {
            TickRiftMarks();
            // A hit/XP callback can open a modal earlier in the same frame.
            if (GameState.Flow != FlowState.Battle || GameState.SigilChoiceOpen) return;
            RevealMarchMarks();
            if (NamedMarchWon) { TickNamedMarchEnding(); return; }
            bool expired = !NamedMarchWave && time - waveStart >= marchWave.targetSeconds * 1.5f;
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

            // Let the promised bodies become visible and finish rising before a break or sweep.
            if (marchWarnings.Count > 0) return;
            foreach (var e in Enemy.All)
                if (e && e.Alive && e.prewarnedRise && e.state == Enemy.State.Rising) return;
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
                ClearMarchSurvivors();
                // 2026-12-05 owner review: one card per level only; the free last-field card (+1) is gone (-wavepick keeps it).
                MarchRun.BankedPicks = pendingLevels + (ReviewFlags.WavePick ? 1 : 0);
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
            int room = cap - all - marchWarnings.Count;
            if (marchOpening.Length > 0)
            {
                if (marchWave.seconds < FormationAttemptSeconds)
                {
                    TryMarkMarchFormation(hero, room);
                    return;
                }
                // A cramped site can introduce its formation one body at a time.
                if (TryMarkSingleMarchOpening(hero, room)) return;
            }
            if (time < mixStartsAt) { marchSpawnHold = "opening formation"; return; }

            float fastInterval = 1.5f * marchStep.groupIntervalScale;
            if (reachable < 3) nextMarchGroup = Mathf.Min(nextMarchGroup, lastMarchGroup + fastInterval);
            if (time >= nextMarchGroup && marchGroupLeft == 0)
            {
                int reserved = near;
                foreach (var warning in marchWarnings)
                    if (warning.farDistance == 0f || Flat2(warning.spot - hero).sqrMagnitude <= 400f) reserved++;
                int deficit = marchWave.densityTarget - reserved;
                float pressure = Mathf.Clamp01(deficit / 8f);
                int size = Mathf.Clamp(Mathf.Min(deficit, 4 + wave + Mathf.RoundToInt(3f * pressure)), 4, 8);
                // Allow a close pack when a ranged back line fills the outer ring.
                if (deficit >= 4 || reachable < 2)
                {
                    marchGroupLeft = Mathf.Max(0, Mathf.Min(size, room));
                    lastMarchGroup = time;
                    marchGroupSlot = 0;
                }
                nextMarchGroup = time + Mathf.Lerp(2.5f * marchStep.groupIntervalScale, fastInterval, pressure);
            }
            if (room <= 0) { marchSpawnHold = "density cap"; return; }
            if (marchGroupLeft <= 0 || time < nextMarchMark) { marchSpawnHold = "group cadence"; return; }
            nextMarchMark = time + Random.Range(.09f, .14f);
            bool closeSpot = marchGroupSlot < 2 || reachable < 3;
            bool unpaid = marchSummons > 0;
            var kind = unpaid ? kHorde : PickMarchKind(Random.value);
            int bodies = Host && kind == marchKinds[Role.Second] ? 3 : 1;
            if (kind != kHorde && !EnoughMarchBasics(bodies)) kind = kHorde;
            if (!Horde.CanSpawn(kind)) kind = kHorde;
            if (!Horde.CanSpawn(kind)) { marchSpawnHold = "no spawn model"; return; }
            // Count promises toward the wave's share, and leave the first two slots of each group nearby.
            bool wantsFar = !unpaid && kind == kHorde && marchGroupSlot >= 2 &&
                marchFarMarked < Mathf.FloorToInt((marchWave.marksPlaced + 1) * MarchFarShare);
            Vector3 spot = default;
            bool far = wantsFar && FindMarchSpot(hero, false, out spot, far: true);
            if (!far && !FindMarchSpot(hero, closeSpot, out spot)) { marchSpawnHold = "no safe mark"; return; }
            marchSpawnHold = "none";
            int sizeMarked = 1;
            if (Host && kind == marchKinds[Role.Second])
            {
                if (room >= 3 && MarkGargoyleFlanks(hero, spot, kind)) sizeMarked = 3;
                else kind = kHorde;
            }
            MarkMarchEnemy(spot, kind, unpaid, far: far);
            if (unpaid) marchSummons--;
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
                if (warning.unpaid && !NamedMarchWave) continue;
                total++;
                if (warning.kind == kHorde) basics++;
            }
            return basics * 100 >= total * BasicFloor;
        }

        void MarkMarchEnemy(Vector3 spot, EnemyKind kind, bool unpaid, Role? opening = null, bool far = false)
        {
            if (!far) spot.y = Horde.GroundY(spot, spot.y);
            var facing = Look(spot);
            float distance = Flat2(spot - Hero.I.transform.position).magnitude;
            marchWarnings.Enqueue((time + MarchWarningSeconds, spot, facing, kind, unpaid || NamedMarchWave, opening, TakeMarchMark(spot, facing), far ? distance : 0f));
            if (far) marchFarMarked++;
            marchWave.minMarkDistance = marchWave.marksPlaced++ == 0 ? distance : Mathf.Min(marchWave.minMarkDistance, distance);
        }

        void CancelMarchMarks()
        {
            if (marchWarnings.Count == 0) return;
            var waveWithMarks = marchWave ?? MarchWaveResults[^1];
            while (marchWarnings.Count > 0)
            {
                ReturnMarchMark(marchWarnings.Dequeue().mark);
                waveWithMarks.marksCancelled++;
            }
        }

        void RevealMarchMarks()
        {
            while (marchWarnings.Count > 0 && time >= marchWarnings.Peek().at)
            {
                var warning = marchWarnings.Dequeue();
                ReturnMarchMark(warning.mark);
                var e = SpawnMarchEnemy(warning.kind, warning.spot, warning.facing, warning.unpaid);
                if (!e)
                {
                    marchWave.marksDropped++;
                    Debug.LogError("[March] A reserved mark could not spawn " + warning.kind.name);
                    if (warning.opening == Role.Named)
                    {
                        marchOpening = new[] { Role.Named };
                        openingSpots = new Vector3[1];
                        singleOpeningIndex = 0;
                    }
                    continue;
                }

                marchWave.marksRevealed++;
                RecordMarchSpawn(e);
                if (warning.farDistance > 0f)
                    marchWave.averageFarDistance += (warning.farDistance - marchWave.averageFarDistance) / ++marchWave.farSpawns;
                if (warning.opening is not Role role) continue;
                if (role == Role.Named) EnterNamedMarchFoe(e);
                else if (NamedMarchWave) namedMarchCourt.Add((e, e.serial));
                if (!forcedMarchCourt) MarchRoster.Meet(Host, role);
                if (role != Role.Bearer) continue;
                bearers[courtWave - 1] = e;
                bearerOpen[courtWave - 1] = true;
                GameState.BearerAlive = true;
                GMAudio.Play("bell");
            }
        }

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

        bool FindMarchSpot(Vector3 hero, bool close, out Vector3 spot, bool rangedOpening = false, bool far = false)
        {
            for (int attempt = 0; attempt < 18; attempt++)
            {
                float angle = Random.value * 2f * Mathf.PI;
                bool opening = marchWave.spawns == 0 && marchWarnings.Count < 2;
                float radius = far ? Random.Range(MarchFarMin, MarchFarMax) : rangedOpening ? Random.Range(11f, 14f) :
                    close ? Random.Range(7f, opening ? 7.8f : 9.3f) : Random.Range(8f, 18f);
                var p = hero + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
                if (nav != null && !nav.Snap(p, 1.5f, out p)) continue;
                if (!NavMesh.SamplePosition(p, out var hit, 1.5f, NavMesh.AllAreas)) continue;
                p = hit.position;
                if (far)
                {
                    if (!FarMarchSpotSafe(hero, ref p)) continue;
                }
                else
                {
                    if (rangedOpening && Flat2(p - hero).sqrMagnitude is < 121f or > 196f) continue;
                    if (!MarchSpotSafe(p, hero, 7f) || close && Flat2(p - hero).sqrMagnitude > 100f) continue;
                    // Prefer the edge of view, then accept any reachable flank if terrain limits the choice.
                    if (attempt < 10 && GM.I.cam && OnScreen(GM.I.cam, p) && !NearMarchViewEdge(p)) continue;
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

        bool FarMarchSpotSafe(Vector3 hero, ref Vector3 p)
        {
            float distance2 = Flat2(p - hero).sqrMagnitude;
            if (distance2 < MarchFarMin * MarchFarMin || distance2 > MarchFarMax * MarchFarMax) return false;
            // The horde follows the walk grid around obstacles. Without that grid it steers straight.
            if (nav != null ? !nav.Reached(p) :
                Flat2(p - centre).sqrMagnitude > fieldRadius * fieldRadius ||
                !NavMesh.SamplePosition(hero, out var from, 2f, NavMesh.AllAreas) ||
                NavMesh.Raycast(from.position, p, out _, NavMesh.AllAreas)) return false;
            if (!Physics.Raycast(p + Vector3.up * 4f, Vector3.down, out var ground, 12f, Horde.GroundMask, QueryTriggerInteraction.Ignore) ||
                Mathf.Abs(ground.point.y - (nav?.Height(p, p.y) ?? p.y)) > .65f) return false;
            p = ground.point;
            return !OnScreen(GM.I.cam, p) && !Physics.CheckCapsule(p + Vector3.up * .6f, p + Vector3.up * 1.65f,
                .45f, Horde.GroundMask, QueryTriggerInteraction.Ignore);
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

        bool RiftMarks => Host && !ReviewFlags.OldRift && Library.Fx("spawn_rift");

        GameObject TakeMarchMark(Vector3 spot, Quaternion facing)
        {
            var fx = Host ? Library.Fx("spawn_rift") : null;
            if (!fx) fx = Library.Fx("spawn_grave");
            var mark = marchMarks.Count == 0 ? Instantiate(fx, transform) : marchMarks.Pop();
            mark.transform.SetPositionAndRotation(spot + Vector3.up * .05f,
                Host ? facing : Quaternion.Euler(0, Random.value * 360f, 0));
            mark.SetActive(true);
            var licks = Host ? mark.transform.Find("licks") : null;   // the fire rising from the crack (2026-12-05)
            if (licks) licks.gameObject.SetActive(!ReviewFlags.OldRift);
            // The owned grave prefab has multiple sibling particle systems, including the ground crack.
            mark.GetComponentsInChildren(false, marchDust);
            foreach (var ps in marchDust)
            {
                ps.Clear(false);
                if (RiftMarks) ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                else ps.Play(false);
            }
            if (RiftMarks)
                riftMarks.Add((mark, time + Mathf.Max(0f, MarchWarningSeconds - RiftTell), float.MaxValue));
            if (Host) { LastRiftSpot = spot; LastRiftAt = Time.time; }   // the review proof's captures
            return mark;
        }

        internal static Vector3 LastRiftSpot; internal static float LastRiftAt = -99f;

        void ReturnMarchMark(GameObject mark)
        {
            if (RiftMarks)
            {
                // the rift keeps burning past the reveal: flare, flash, ash, then the scorch cools (TickRiftMarks returns it)
                for (int i = 0; i < riftMarks.Count; i++)
                    if (riftMarks[i].mark == mark) { riftMarks[i] = (mark, riftMarks[i].playAt, time + RiftTail); return; }
            }
            mark.SetActive(false);
            marchMarks.Push(mark);
        }

        void TickRiftMarks()
        {
            for (int i = riftMarks.Count - 1; i >= 0; i--)
            {
                var (mark, playAt, returnAt) = riftMarks[i];
                if (!mark) { riftMarks.RemoveAt(i); continue; }
                if (playAt >= 0f && time >= playAt)
                {
                    mark.GetComponentsInChildren(false, marchDust);
                    foreach (var ps in marchDust) { ps.Clear(false); ps.Play(false); }
                    riftMarks[i] = (mark, -1f, returnAt);
                }
                if (time >= returnAt)
                {
                    riftMarks.RemoveAt(i);
                    mark.SetActive(false);
                    marchMarks.Push(mark);
                }
            }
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
            if (MarchRun.Current.Elite && MarchRun.Current.Domain == Domain.Frost)
            {
                marchKinds[Role.FrostShield] = aArmoured.With(aArmoured.id, aArmoured.name,
                    new[] { "V_P10a", "V_P10b" }, aArmoured.scale, aArmoured.models);
                marchKinds[Role.FrostHalberd] = aArmoured.With(aArmoured.id, aArmoured.name,
                    new[] { "V_P11a", "V_P11b" }, aArmoured.scale, aArmoured.models);
            }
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
            if (MarchNamedKind != null) marchKinds[Role.Named] = MarchNamedKind;
            firstHostCourt = Host && MarchRun.Current.Lord != null && !MarchRoster.Met(true, Role.Basic);
            kHorde = marchKinds[Role.Basic];
        }

        // Shares after the opening group. The route examples refine the general weights.
        void SetMarchShares()
        {
            marchShares.Clear();
            int step = MarchRun.Stage + 1;
            bool Available(Role r) => regent || MarchRoster.Met(Host, r) || !forcedMarchCourt && Array.IndexOf(marchOpening, r) >= 0;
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
            if (marchDebut == Role.Armour && !Host && MarchRun.Current.Lord == null) armour = 20;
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
                if (valid && (attempt >= 16 || !GM.I.cam || NearMarchViewEdge(openingSpots[0]))) return true;
            }
            return false;
        }

        static bool NearMarchViewEdge(Vector3 p)
        {
            var view = GM.I.cam.WorldToViewportPoint(p + Vector3.up);
            return view.z > 0 && (view.x < .25f || view.x > .75f || view.y < .25f || view.y > .75f);
        }

        int OpeningCount(Role role)
        {
            int count = 0;
            foreach (var member in marchOpening) if (member == role) count++;
            return count;
        }

        void TryMarkMarchFormation(Vector3 hero, int room)
        {
            if (room < marchOpening.Length) { marchSpawnHold = "formation capacity"; return; }
            for (int i = 0; i < marchOpening.Length; i++)
            {
                var role = marchOpening[i];
                if (!Horde.CanSpawn(marchKinds[role]) ||
                    (!forcedMarchCourt && Array.IndexOf(marchOpening, role) == i && !CanAddMarchRole(role, OpeningCount(role))))
                { marchSpawnHold = "formation role unavailable"; return; }
            }
            if (!PlaceMarchOpening(hero)) { marchSpawnHold = "no formation site"; return; }

            for (int i = 0; i < marchOpening.Length; i++)
                MarkMarchEnemy(openingSpots[i], marchKinds[marchOpening[i]], false, marchOpening[i]);
            mixStartsAt = time + MarchWarningSeconds + (NamedMarchWave ? 0f : 3f);
            marchSpawnHold = "formation warning";
            marchOpening = Array.Empty<Role>();
        }

        bool TryMarkSingleMarchOpening(Vector3 hero, int room)
        {
            var role = marchOpening[singleOpeningIndex];
            var kind = marchKinds[role];
            if (room <= 0 || time < mixStartsAt || !Horde.CanSpawn(kind) || !forcedMarchCourt && !CanAddMarchRole(role, 1) ||
                !FindMarchSpot(hero, false, out var spot, kind.behaviour == "archer")) return false;

            MarkMarchEnemy(spot, kind, false, role);
            mixStartsAt = time + MarchWarningSeconds;
            marchSpawnHold = "single opening warning";
            if (++singleOpeningIndex == marchOpening.Length)
            {
                if (!NamedMarchWave && mixBodies + marchWarnings.Count == marchOpening.Length) mixStartsAt += 3f;
                marchOpening = Array.Empty<Role>();
            }
            return true;
        }

        Enemy SpawnMarchEnemy(EnemyKind kind, Vector3 spot, Quaternion facing, bool unpaid)
        {
            float previousTell = Horde.NextTell;
            try
            {
                // The full warning has played. Start the faction's actual rise/step-out immediately.
                Horde.NextTell = Host ? .02f : .1f;
                float hp = marchStep.health * (1f + .08f * (wave - 1)) * TierHp;
                float blows = marchStep.damage * (1f + .06f * (wave - 1)) * TierDmg;
                if (kind == MarchNamedKind)
                {
                    int level = Build.level;
                    // The first Lord arrives before the march has its later damage ranks and Sigils.
                    float hpPerLevel = kind.behaviour != "lord" ? 380f : MarchRun.Current.Line == 3 ? 300f :
                        kind.lordSpecial == "blood" ? 780f : 950f;
                    hp = hpPerLevel * level * TierHp / kind.hp;
                    blows = (1f + .034f * (level - 1)) * TierDmg;
                }
                if (kind == kBearer) { hp = HpMulR(time); blows = DmgMulR(time); }
                if (regent && kind == marchKinds[Role.Champion]) hp = .4f * regentE.maxHp / kind.hp;
                var e = horde.Spawn(kind, spot, facing, true, hp, blows, prewarned: true);
                if (e)
                {
                    e.noXp = unpaid;
                    e.xpWorth = 0;
                    if (!unpaid || NamedMarchWave)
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
            if (NamedMarchWave)
            {
                e.noXp = true;
                return;
            }
            if (MarchWaveAge < 0f)
            {
                // A single swing can cross the boundary. Credit the remaining hits and combat
                // during the picker break to the next target, before its first mark is placed.
                if (wave < WaveCount)
                {
                    int k = ++killsAcrossBreak;
                    if (!e.noXp)
                        e.xpWorth = marchStep.waves[wave].kills is int nextTarget && k <= nextTarget
                            ? MarchKillXp(nextMarchWaveXp, k, nextTarget) : 0;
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
            marchGroupLeft = marchSummons = 0;
            if (wave < WaveCount)
            {
                carriedAtBoundary = MarchSurvivorCount();
                foreach (var warning in marchWarnings)
                    if (warning.opening != Role.Bearer) carriedAtBoundary++;
                nextMarchWaveXp = Math.Max(0, MarchBudget(wave + 1) - xpBeingAwarded);
            }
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
            TickRiftMarks();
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
