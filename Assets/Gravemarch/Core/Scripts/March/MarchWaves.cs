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
        internal readonly float health, damage, rangedDamage, groupIntervalScale;
        internal readonly (int density, int? kills)[] waves;

        MarchWaves(float health, float damage, float rangedDamage, float groupIntervalScale, params (int density, int? kills)[] waves)
        {
            this.health = health;
            this.damage = damage;
            this.rangedDamage = rangedDamage;
            this.groupIntervalScale = groupIntervalScale;
            this.waves = waves;
        }

        // The long march (sections 5 and 9). Reuse the nearest old wave profile of the same kind.
        // Profile pairs give nearby foes and each wave's kill quota (as today's rows).
        static readonly (int density, int kills)[] OpeningField = { (25, 36), (35, 63), (45, 102), (56, 158) };
        static readonly (int density, int kills)[] EarlyField = { (31, 45), (41, 75), (51, 119), (61, 176) };
        static readonly (int density, int kills)[] MiddleField = { (45, 45), (54, 71), (62, 103), (68, 147) };
        static readonly (int density, int kills)[] LateField = { (71, 53), (79, 83), (86, 116), (94, 165) };
        static readonly (int density, int kills)[] EarlyLord = { (40, 36), (61, 60) };
        static readonly (int density, int kills)[] LateLord = { (85, 58), (95, 90) };
        static readonly (int density, int kills)[] KeepCourt = { (85, 64), (92, 96), (98, 132) };

        static MarchWaves Step(float health, float damage, float ranged, float interval, (int density, int kills)[] profile)
        {
            var waves = new (int density, int? kills)[profile.Length];
            // 2026-12-10 lead fix: the old rows are per-wave quotas (battle 1 = 36+63+102+158 = 359 kills), not milestones.
            for (int i = 0; i < profile.Length; i++) waves[i] = (profile[i].density, profile[i].kills);
            return new MarchWaves(health, damage, ranged, interval, waves);
        }

        static readonly MarchWaves[] Steps =
        {
            Step( .80f,  .44f,  .26f, .78f, OpeningField),
            Step(1.05f,  .60f,  .38f, .82f, EarlyField),
            Step(1.28f,  .74f,  .50f, .82f, EarlyField),
            Step(1.62f,  .89f,  .61f, .88f, EarlyLord),
            Step(2.08f,  .97f,  .82f, .88f, EarlyLord),
            Step(2.40f, 1.00f, 1.00f, .90f, MiddleField),
            Step(4.20f, 2.15f, 2.15f, .90f, MiddleField),
            Step(6.00f, 2.45f, 2.45f, .65f, LateField),
            Step(7.20f, 2.64f, 2.64f, .65f, LateField),
            Step(8.80f, 2.93f, 2.93f, .59f, LateLord),
            Step(10.0f, 3.17f, 3.17f, .59f, LateLord),
            Step(11.2f, 3.40f, 3.40f, .65f, LateField),
            Step(13.0f, 3.75f, 3.75f, .59f, LateLord),
            Step(14.8f, 4.10f, 4.10f, .56f, KeepCourt),
        };
        static readonly int[] ExperienceTargets =
        {
            370, 800, 1000, 1470, 2400, 2900, 3200, 3500, 3750, 3200, 3300, 3900, 3600, 4760
        };
        internal static int ExperienceTarget(int battle) =>
            Storm ? Mathf.RoundToInt(ExperienceTargets[battle - 1] * StormXp) : ExperienceTargets[battle - 1];
        // A fast clear can sustain roughly four escort kills per second until enrage.
        internal const double ExpectedNamedEscortKills = 4d * Battle.StandardNamedEnrageDelay;
        internal static double NamedEscortWorth(int target) => Math.Max(1d, .20d * target / ExpectedNamedEscortKills);
        // Longer battles (2026-12-23): field and Captain battles after the first get a fifth wave. An early Captain
        // (battles 2 and 3) keeps four: that fight already lasts about three minutes and ends most bot marches.
        const bool ExtendLordBattles = false;
        internal static bool ExtraFieldWave(MarchRun.Node node, int battle) => !ReviewFlags.FourWaves &&
            node.Kind == StepKind.Battle && (!node.Elite || battle >= 6) && battle is 2 or 3 or 6 or 7 or 8 or 9 or 12;

        internal const float StormHealth = 1.25f; // Tier 2 enemy HP.
        internal const float StormDamage = 1.30f; // Tier 2 damage stays at its previous value.
        internal const float StormMoveRate = 1.15f; // Regular chase and ranged movement.
        internal const float StormAttackTime = .85f; // Shorter attack timing.
        internal const float StormDensity = 1.20f; // Nearby density, crowd limit and kill quotas.
        // Storm tune (21 Dec, owner chose option A): numbers only.
        internal const float StormStrikeShare = .11f; // A lightning strike takes this share of full life (was .18).
        internal const float StormXp = 1.20f; // XP per Storm battle, so Path cards arrive in time.
        internal const int StormLadderLead = 3;
        internal const int StormSpecialDebut = 6;
        internal const int StormCasterDebut = 7;
        const float WaveHealthStep = .08f; // Extra HP per wave after wave 1.
        internal const float WaveDamageStep = .06f; // Extra damage per wave after wave 1.
        internal const float NamedDensity = .70f; // Named wave density relative to the preceding wave.
        internal const float CrowdHeadroom = 1.30f; // Local allowance for foes outside the nearby count.
        internal static readonly (Role role, int step)[] StormPaleLadder = {
            (Role.Ranged, 1), (Role.Fast, 1),   // Rangers lead the opening, then runners enter in wave 3.
            (Role.Armour, 2), (Role.Second, 3),
            (Role.Brute, 4), (Role.Captain, StormSpecialDebut), (Role.Caster, StormCasterDebut),
            (Role.Giant, 8),
        };
        internal static bool Storm => Gear.EnemyTier == 2;
        internal static int BattleNumber => MarchRun.Stage + 1;
        internal static bool EarlyLordBattle => BattleNumber is 4 or 5;

        internal float HealthAt(int wave) => health * (1f + WaveHealthStep * (wave - 1));
        internal bool HasNamedWave => !waves[^1].kills.HasValue;

        static readonly Dictionary<(int, StepKind, bool), MarchWaves> Variants = new();

        internal static MarchWaves Current
        {
            get
            {
                var node = MarchRun.Current;
                bool named = node.Elite || node.Lord != null && !ReviewFlags.LordDuel;
                int battle = BattleNumber;
                var original = Steps[battle - 1];
                bool extra = node.Kind == StepKind.Lord ? ExtendLordBattles : ExtraFieldWave(node, battle);
                bool retune = ReviewFlags.MarchRetune && battle is 2 or 3 or 4 or 5 or 6;
                if (!named && !extra && !retune) return original;
                var key = (battle, node.Kind, named);
                if (Variants.TryGetValue(key, out var cached)) return cached;

                int namedLordWave = node.Lord != null && named ? 1 : 0;
                var waves = new (int density, int? kills)[original.waves.Length + namedLordWave + (extra ? 1 : 0)];
                Array.Copy(original.waves, waves, original.waves.Length);
                if (extra) waves[original.waves.Length] = original.waves[^1];
                if (retune)
                {
                    // Candidate for the first density pass. Spawn geometry, quotas and strength stay at baseline.
                    (waves[0].density, waves[1].density) = battle switch
                    {
                        2 or 3 => (22, 28),
                        4 or 5 => (28, 43),
                        _ => (31, 38),
                    };
                }
                if (named)
                    waves[^1] = (Mathf.FloorToInt(NamedDensity * waves[^2].density + .5f), null);
                return Variants[key] = new MarchWaves(original.health, original.damage, original.rangedDamage, original.groupIntervalScale, waves);
            }
        }
        internal static readonly float[] Seconds = { 25f, 35f, 45f, 60f };

        // BattlePlaces supplies the territory row. Stage also covers standalone battle previews.
        internal static (double factor, int namedWorth) Experience(int _, bool elite, bool lordDuel)
        {
            int battle = BattleNumber;
            int target = ExperienceTarget(battle);
            var step = Current;
            int kills = 0;
            foreach (var (_, quota) in step.waves) kills += quota ?? 0;

            // Reserve room for the foe's bounty and an enrage window of reinforcements. The
            // one-XP escort minimum takes a larger share of the earliest Captain targets.
            if (elite || step.HasNamedWave)
            {
                double fieldBudget = .85d * target - NamedEscortWorth(target) * ExpectedNamedEscortKills;
                return (fieldBudget / kills, 0);
            }

            // Expected raw XP in a Night clear of the base profile, from the field kill mix.
            // Battles 8 and 9 ran below the old estimate. By 12 the later roster pays more.
            var (profile, fieldWorth, duelWorth) = battle switch
            {
                1 => (OpeningField, 359d, 0),
                2 or 3 => (EarlyField, 445.38, 0),
                4 or 5 => (EarlyLord, 99.59, 31),
                6 or 7 => (MiddleField, 427.18, 0),
                8 => (LateField, 600d, 0),
                9 => (LateField, 545d, 0),
                10 or 11 or 13 => (LateLord, 248.19, 75),
                12 => (LateField, 732.12, 0),
                _ => (KeepCourt, 537.18, 0)
            };
            int baseKills = 0;
            foreach (var (_, quota) in profile) baseKills += quota;
            int namedWorth = lordDuel ? duelWorth : 0;
            return (target / (kills * (fieldWorth / baseKills) + namedWorth), namedWorth);
        }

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
            return special ? Mathf.Min(damage, .15f * maxHp * (source ? source.NamedEnrageDamage : 1f)) : damage;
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
        // Enemy variety polish (2026-12-09)
        static readonly (Role role, int step)[] Pale = {
            (Role.Fast, 1), (Role.Ranged, 2), (Role.Armour, 3), (Role.Second, 5),
            (Role.Brute, 7), (Role.Captain, 9), (Role.Caster, 10), (Role.Giant, 11)
        };
        static readonly (Role role, int step)[] Host = {
            (Role.Fast, 3), (Role.Ranged, 5), (Role.Armour, 7), (Role.Second, 8),
            (Role.Captain, 9), (Role.Brute, 10), (Role.Caster, 10), (Role.Giant, 11)
        };
        static (Role role, int step)[] Ladder(bool host) => host ? Host : MarchWaves.Storm ? MarchWaves.StormPaleLadder : Pale;

        internal static Role DebutRole(Role role) => role is Role.FrostShield or Role.FrostHalberd ? Role.Armour : role;
        internal static bool IsRosterDebut(Role role) => role is not (Role.Basic or Role.Named or Role.Bearer or Role.Champion);
        internal static bool CanDebut(bool host, Role role, int step)
        {
            foreach (var (candidate, earliest) in Ladder(host))
            {
                if (candidate != role) continue;
                int debut = earliest;
                if (host && MarchWaves.Storm)
                    debut = role switch
                    {
                        Role.Captain => MarchWaves.StormSpecialDebut,
                        Role.Caster => MarchWaves.StormCasterDebut,
                        _ => Math.Max(2, earliest - MarchWaves.StormLadderLead)
                    };
                return step >= debut;
            }
            return role == Role.Warden && !host && step >= 13;
        }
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

        internal static Role[] NamedCourt(int battle, MarchRun.Node node)
        {
            if (node.Lord != null)
            {
                var court = new List<Role> { Role.Named };
                if (node.Faction == "Cinder Host" && node.Line is 6 or 8) court.AddRange(CaptainCourt(true));
                else court.AddRange(Opening(battle, 2, node));
                if (Gear.EnemyTier >= 2) court.Add(Role.Captain);
                return court.ToArray();
            }
            var escort = node.Domain switch
            {
                Domain.Frost => new[] { Role.Named, Role.FrostShield, Role.FrostHalberd, Role.FrostHalberd, Role.FrostShield },
                Domain.Hex => new[] { Role.Named, Role.Brute, Role.Brute },
                _ => new[] { Role.Named, Role.Armour, Role.Armour, Role.Armour, Role.Armour },
            };
            // A giant makes its first appearance with the named Captain's guard.
            bool host = node.Faction == "Cinder Host";
            if (CanDebut(host, Role.Giant, battle) && !Met(host, Role.Giant)) escort[1] = Role.Giant;
            return escort;
        }

        internal static Role NewestRole(bool host, int battle, bool allowDebut)
        {
            var ladder = Ladder(host);
            for (int i = ladder.Length - 1; i >= 0; i--)
            {
                var role = ladder[i].role;
                if (CanDebut(host, role, battle) && (Met(host, role) || allowDebut && role != Role.Giant)) return role;
            }
            return Role.Basic;
        }

        static Role[] DebutFormation(Role role)
        {
            if (role == Role.Captain) return new[] { role, Role.Basic, Role.Basic, Role.Basic, Role.Basic };
            int count = role switch
            {
                Role.Fast => 5, Role.Ranged or Role.Armour => 4,
                Role.Second => 3, Role.Brute => 2, _ => 1,
            };
            var group = new Role[count];
            Array.Fill(group, role);
            return group;
        }

        internal static Role[] Opening(int step, int wave, MarchRun.Node node)
        {
            bool host = node.Faction == "Cinder Host";
            if (node.Keep)
                return wave == 3
                    ? new[] { Role.Bearer, Role.Armour, Role.Armour, Role.Armour, Role.Armour, Role.Champion }
                    : new[] { Role.Bearer, Role.Armour, Role.Armour, Role.Armour, Role.Armour };
            if (wave == 1)
            {
                if (MarchWaves.Storm && !host && step == 1) return new[] { Role.Ranged, Role.Ranged, Role.Ranged, Role.Ranged };
                if (MarchWaves.Storm && !host && step == 4 && !Met(false, Role.Brute)) return DebutFormation(Role.Brute);
                return Array.Empty<Role>();
            }
            if (node.Kind == StepKind.Lord && !host)
            {
                if (node.Line == 3) return DebutFormation(Role.Armour);
                if (node.Line == 8) return new[] { Role.Warden, Role.Captain, Role.Captain };
                return CaptainCourt(false);
            }
            if (step == 1 && wave != 3) return Array.Empty<Role>();
            if (!node.Elite && wave == 4 && CanDebut(host, Role.Giant, step) && !Met(host, Role.Giant))
                return DebutFormation(Role.Giant);
            foreach (var (role, _) in Ladder(host))
            {
                if (!CanDebut(host, role, step) || Met(host, role) || role == Role.Giant ||
                    (role == Role.Caster && wave == 2 && step < 13)) continue;
                return DebutFormation(role);
            }
            return host && node.Kind == StepKind.Lord && node.Line is 6 or 8 ? CaptainCourt(true) : Array.Empty<Role>();
        }

    }

    [Serializable]
    internal sealed class MarchKindCount
    {
        public string kind;
        public int count;
        // Enemy variety polish (2026-12-09)
        internal readonly Dictionary<string, int> bodies = new(StringComparer.Ordinal);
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
        internal bool bodyMixLogged;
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
        int carriedAtBoundary, killsAcrossBreak, mixBodies, mixBasics;
        int BasicFloor => wave == 1 && MarchRun.Stage > 0 ? 70 : regent ? 40 : 50;
        bool firstHostCourt;
        int marchDebutSlots;
        bool stormMarchCourt;
        readonly HashSet<Role> keepDebuts = new();
        Role[] marchOpening;
        Vector3[] openingSpots;
        float mixStartsAt;
        const float FormationAttemptSeconds = 5f;
        int singleOpeningIndex;
        string marchSpawnHold;
        int MarchCap
        {
            get
            {
                int limit = MarchWaves.Storm && AutoPilot.CrowdCap <= 0
                    ? Mathf.RoundToInt(crowdCap * MarchWaves.StormDensity) : crowdCap;
                return marchWave == null ? limit : Mathf.Min(Mathf.CeilToInt(marchWave.densityTarget * MarchWaves.CrowdHeadroom), limit);
            }
        }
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
            var node = MarchRun.Current;
            int battle = MarchWaves.BattleNumber;
            var spec = marchStep.waves[number - 1];
            bool storm = MarchWaves.Storm;
            if (storm)
            {
                spec.density = Mathf.RoundToInt(spec.density * MarchWaves.StormDensity);
                if (spec.kills.HasValue)
                {
                    // Round the milestone so a full Storm battle is 20% larger within rounding.
                    int previous = 0;
                    for (int i = 0; i < number - 1; i++) previous += marchStep.waves[i].kills ?? 0;
                    spec.kills = Mathf.RoundToInt((previous + spec.kills.Value) * MarchWaves.StormDensity) -
                        Mathf.RoundToInt(previous * MarchWaves.StormDensity);
                }
            }
            if (number == 1)
            {
                Debug.Log(FormattableString.Invariant($"[Difficulty] line={battle} hpMul={marchStep.health * TierHp:F2} dmgMul={marchStep.damage * TierDmg:F2} density={spec.density}"));
                PrepareMarchRoster();
                marchDebutSlots = storm || battle >= 9 ? 2 : 1;
                // The first Soldier is the baseline. A newly encountered faction's basic unit takes a slot.
                if (battle > 1 && !MarchRoster.Met(Host, Role.Basic)) marchDebutSlots--;
                if (regent)
                {
                    // The Keep's banner court gets first call on the remaining regular roster debuts.
                    foreach (var role in new[] { Role.Armour, Role.Fast, Role.Ranged, Role.Second, Role.Brute, Role.Captain, Role.Caster })
                        if (keepDebuts.Count < marchDebutSlots && !MarchRoster.Met(Host, role)) keepDebuts.Add(role);
                }
            }
            marchWave = new MarchWaveResult
            {
                wave = number, killTarget = spec.kills ?? -1, densityTarget = spec.density,
                namedTarget = spec.kills.HasValue ? null : node.Lord ?? node.Captain,
                targetSeconds = MarchWaves.Seconds[Mathf.Min(number, MarchWaves.Seconds.Length) - 1],
                leftoversCarriedIn = carriedAtBoundary, killsDuringBreak = killsAcrossBreak,
                aliveAfterBreak = MarchSurvivorCount(), kills = spec.kills.HasValue ? Mathf.Min(spec.kills.Value, killsAcrossBreak) : 0,
            };
            MarchWaveResults.Add(marchWave);
            carriedAtBoundary = killsAcrossBreak = mixBodies = mixBasics = 0;
            stormMarchCourt = node.Kind == StepKind.Battle && !node.Elite && Gear.EnemyTier >= 2 && number == WaveCount &&
                (!storm || battle >= MarchWaves.StormSpecialDebut);
            bool captainCourt = node.Elite && number is 2 or 3 || stormMarchCourt;
            forcedMarchCourt = NamedMarchWave || captainCourt;
            marchOpening = NamedMarchWave ? MarchRoster.NamedCourt(battle, node) : captainCourt ? MarchRoster.CaptainCourt(Host) :
                (marchDebutSlots > 0 || node.Kind != StepKind.Battle ? MarchRoster.Opening(battle, number, node) : Array.Empty<Role>());
            // Storm elite fields can spend both debut slots before the named wave.
            if (node.Elite && (number == 2 || storm && number == 3) && marchDebutSlots > 0)
            {
                var debut = MarchRoster.Opening(battle, number, node);
                if (debut.Length > 0)
                {
                    marchOpening = debut;
                    forcedMarchCourt = false;
                }
            }
            if (number == 5 && !NamedMarchWave && MarchWaves.ExtraFieldWave(node, battle))
                AddExtraFieldOpening(battle);
            LimitMarchOpeningDebuts();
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

        void AddExtraFieldOpening(int battle)
        {
            if (Array.IndexOf(marchOpening, Role.Giant) >= 0) return;
            var newest = MarchRoster.NewestRole(Host, battle, marchDebutSlots > 0);
            if (Array.Exists(marchOpening, role => MarchRoster.DebutRole(role) == newest)) return;
            int lead = forcedMarchCourt ? 1 : 0;
            var opening = new Role[marchOpening.Length + 1];
            Array.Copy(marchOpening, opening, lead);
            opening[lead] = newest;
            Array.Copy(marchOpening, lead, opening, lead + 1, marchOpening.Length - lead);
            marchOpening = opening;
        }

        void LimitMarchOpeningDebuts()
        {
            int slots = marchDebutSlots;
            int step = MarchWaves.BattleNumber;
            var admitted = new HashSet<Role>();
            for (int i = 0; i < marchOpening.Length; i++)
            {
                var role = MarchRoster.DebutRole(marchOpening[i]);
                if (!MarchRoster.IsRosterDebut(role) || MarchRoster.Met(Host, role) || admitted.Contains(role) ||
                    IsStormMarchEscort(role)) continue;
                if (slots > 0 && MarchRoster.CanDebut(Host, role, step) && (!regent || keepDebuts.Contains(role)))
                {
                    admitted.Add(role);
                    slots--;
                }
                else marchOpening[i] = Role.Basic;
            }
        }

        void ReserveNamedCourt()
        {
            // The new, smaller density still needs room for its opening. Keep the nearest survivors.
            var survivors = new List<Enemy>();
            foreach (var e in Enemy.All)
                if (e && e.Alive) survivors.Add(e);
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
                    if (!bearerOpen[index])
                    {
                        SendBearer(index);
                        if (bearers[index]) RecordMarchSpawn(bearers[index]);
                    }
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
            LogMarchBodyMix();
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
            // opening can start below the floor; basics then fill the shortfall. Named waves
            // include summons in their density mix as before.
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
            marchWarnings.Enqueue((time + MarchWarningSeconds, spot, facing, kind, unpaid, opening, TakeMarchMark(spot, facing), far ? distance : 0f));
            if (far) marchFarMarked++;
            marchWave.minMarkDistance = marchWave.marksPlaced++ == 0 ? distance : Mathf.Min(marchWave.minMarkDistance, distance);
        }

        void CancelMarchMarks()
        {
            LogMarchBodyMix();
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
                RecordMarchSpawn(e, warning.opening);
                if (warning.farDistance > 0f)
                    marchWave.averageFarDistance += (warning.farDistance - marchWave.averageFarDistance) / ++marchWave.farSpawns;
                if (warning.opening is not Role role) continue;
                if (role == Role.Named) EnterNamedMarchFoe(e);
                else if (NamedMarchWave) namedMarchCourt.Add((e, e.serial));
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
            if (MarchWaves.Storm)
                foreach (var kind in marchKinds.Values) kind.ApplyStormAttackPace();
            firstHostCourt = Host && MarchRun.Current.Lord != null && !MarchRoster.Met(true, Role.Basic);
            kHorde = marchKinds[Role.Basic];

            // XP from kills (2026-12-09)
            var worths = new List<string>(marchKinds.Count);
            foreach (var (role, kind) in marchKinds)
                worths.Add($"{role}={kind.name}:{kind.xp}");
            Debug.Log($"[XpKinds] line={MarchWaves.BattleNumber} {string.Join(", ", worths)}");
        }

        // Shares after the opening group. The route examples refine the general weights.
        void SetMarchShares()
        {
            marchShares.Clear();
            int step = MarchWaves.BattleNumber;
            bool Available(Role r) => MarchRosterAvailable(r) || !forcedMarchCourt && Array.IndexOf(marchOpening, r) >= 0;
            void Add(Role r, float weight)
            {
                if (Available(r)) marchShares.Add((r, weight));
            }
            if (firstHostCourt) return;
            float fast = wave >= 4 ? (step == 1 ? 30 : 25) : 20;
            float ranged = 12, armour = 12, second = Host ? 8 : 4, brute = 6;
            if (Host && marchDebut == Role.Armour) fast = 20;
            if (wave == 1 && step == 2 && !Host) fast = 25;
            if (wave == 1 && !Host && step == 5)
            {
                fast = 15; ranged = 8; armour = 7;
            }
            if (marchDebut == Role.Ranged && !Host) ranged = 10;
            // Catch-up debuts without an explicit road example get a stronger first showing.
            if (marchDebut == Role.Brute && step != 7) brute = 20;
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
            if (role == Role.Captain) return count + MarchPopulation(role) <= (MarchWaves.BattleNumber >= 12 ? 2 : 1);
            if (role == Role.Caster) return count + MarchPopulation(role) <= (regent ? 2 : 1);
            return true;
        }

        bool MarchRosterAvailable(Role role) => MarchRoster.Met(Host, role) || regent && keepDebuts.Contains(role);

        bool MarchSpecialDue(Role role)
        {
            if (!MarchRosterAvailable(role) || !CanAddMarchRole(role, 1)) return false;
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
            if ((wave >= 3 || (wave == 2 && (regent || MarchWaves.BattleNumber == 13))) && MarchSpecialDue(Role.Caster))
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
                    (Array.IndexOf(marchOpening, role) == i && !CanMarkMarchOpening(role, OpeningCount(role))))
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
            if (room <= 0 || time < mixStartsAt || !Horde.CanSpawn(kind) || !CanMarkMarchOpening(role, 1) ||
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

        bool CanMarkMarchOpening(Role role, int count) =>
            forcedMarchCourt && (role != Role.Captain || MarchWaves.Storm) || CanAddMarchRole(role, count);

        Enemy SpawnMarchEnemy(EnemyKind kind, Vector3 spot, Quaternion facing, bool unpaid)
        {
            float previousTell = Horde.NextTell;
            try
            {
                // The full warning has played. Start the faction's actual rise/step-out immediately.
                Horde.NextTell = Host ? .02f : .1f;
                float hp = marchStep.HealthAt(wave) * TierHp;
                float damage = kind.behaviour == "archer" ? marchStep.rangedDamage : marchStep.damage;
                float blows = damage * (1f + MarchWaves.WaveDamageStep * (wave - 1)) * TierDmg;
                if (kind == MarchNamedKind)
                {
                    int level = Build.level;
                    // The first pair arrives before the march has its later damage ranks and Sigils.
                    float hpPerLevel = kind.behaviour != "lord" ? 380f : MarchWaves.EarlyLordBattle ? 300f :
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

        bool IsStormMarchEscort(Role role) => role == Role.Captain &&
            (stormMarchCourt || NamedMarchWave && Gear.EnemyTier >= 2 && MarchRun.Current.Lord != null);

        void RecordMarchSpawn(Enemy e, Role? opening = null)
        {
            var count = marchWave.kinds.Find(entry => entry.kind == e.kind.name);
            if (count == null)
            {
                count = new MarchKindCount { kind = e.kind.name };
                marchWave.kinds.Add(count);
                if (e.kind == kHorde) MarchRoster.Meet(Host, Role.Basic);
                else if (opening is Role role) RecordMarchDebut(role);
                else
                    foreach (var pair in marchKinds)
                        if (pair.Value == e.kind) { RecordMarchDebut(pair.Key); break; }
            }
            count.count++;
            string body = e.model?.key ?? "unknown";
            count.bodies.TryGetValue(body, out int bodyCount);
            count.bodies[body] = bodyCount + 1;
            float distance = Flat2(e.Pos - Hero.I.transform.position).magnitude;
            marchSpawnMetres += distance;
            marchWave.spawns++;
            if (marchWave.spawns == 1 || distance < marchWave.minSpawnDistance) marchWave.minSpawnDistance = distance;
            marchWave.averageSpawnDistance = marchSpawnMetres / marchWave.spawns;
        }

        void RecordMarchDebut(Role role)
        {
            role = MarchRoster.DebutRole(role);
            if (!IsStormMarchEscort(role) && MarchRoster.IsRosterDebut(role) && MarchRoster.Meet(Host, role)) marchDebutSlots--;
        }

        void LogMarchBodyMix()
        {
            if (MarchWaveResults.Count == 0) return;
            var result = MarchWaveResults[^1];
            if (result.bodyMixLogged) return;
            result.bodyMixLogged = true;
            var entries = new List<string>();
            foreach (var kind in result.kinds)
                foreach (var body in kind.bodies)
                    entries.Add($"{kind.kind} -> {body.Key} -> {body.Value}");
            entries.Sort(StringComparer.Ordinal);
            Debug.Log($"[BodyMix] battle={MarchWaves.BattleNumber} field={MarchRun.Current.Name} wave={result.wave} " +
                (entries.Count == 0 ? "no spawns" : string.Join("; ", entries)));
        }

        void CreditMarchWaveKill(Enemy e)
        {
            // XP from kills (2026-12-09)
            bool paysXp = !Quiet && !e.noXp && e.xpWorth != 0;
            e.xpWorth = 0; // The shared death handler still pays instant XP for non-march battles.
            if (NamedMarchWave)
            {
                // RecordMarchFoeDeath already verified the named foe and ended the wave.
                if (e == namedMarchFoe && e.serial == namedMarchSerial)
                {
                    if (!Quiet && NamedMarchWon) marchXp?.DropNamedFoe(e);
                }
                else
                {
                    if (!Quiet) marchXp?.DropNamedEscort(e);
                    if (!NamedMarchWon) marchWave.kills++;
                }
                return;
            }

            if (e == regentE && regentAlone)
            {
                // The live Keep ending snapshots the result on the fall. Settle the XP before that
                // snapshot and let the existing shards finish their flight during the ending.
                if (Hero.I && !Hero.I.Dead && marchXp)
                    CollectMarchXp(marchXp.SettleKeepVictory(Hero.I), victory: true);
                return;
            }
            if (lordDuel && duelPhase == 2)
            {
                if (e == lord)
                {
                    if (!Quiet) marchXp?.Drop(e, marchXp.NamedWorth, allowUndertow: false);
                }
                else if (paysXp) marchXp?.Drop(e, e.kind.xp);
                return;
            }
            if (marchWave == null || IsMarchObjective(e)) return;

            if (MarchWaveAge < 0f)
            {
                // A single swing can cross the boundary. Credit the remaining hits and combat
                // during the picker break to the next target, before its first mark is placed.
                if (wave < WaveCount)
                {
                    killsAcrossBreak++;
                    if (paysXp) marchXp?.Drop(e, e.kind.xp);
                }
                else if (paysXp) marchXp?.Drop(e, e.kind.xp);
                return;
            }
            if (paysXp) marchXp?.Drop(e, e.kind.xp);
            int killsThisWave = ++marchWave.kills, target = marchWave.killTarget;
            if (killsThisWave >= target) EndMarchWave("kill target");
            else GameState.ObjectiveText = MarchKillObjective();
        }

        void EndMarchWave(string reason)
        {
            marchWave.endReason = reason;
            marchWave.seconds = time - waveStart;
            marchGroupLeft = marchSummons = 0;
            if (wave < WaveCount)
            {
                carriedAtBoundary = MarchSurvivorCount();
                foreach (var warning in marchWarnings)
                    if (warning.opening != Role.Bearer) carriedAtBoundary++;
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
