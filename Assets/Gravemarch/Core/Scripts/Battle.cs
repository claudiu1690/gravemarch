using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Runs an arena or the Pale Regent encounter and owns kill credit and level picks.
    public partial class Battle : MonoBehaviour
    {
        public static Battle I;
        public static Build Build;
        public static bool Quiet; // Sandbox and capture: a still field with combat control.

        public float duration = 210f;
        public int depth = 1;                    // round 13: steps from Home (sets enemy strength)
        // round 15: the province's faction picks the roster (the Pale Court's undead, or the Cinder Host's demons)
        public EnemyKind kHorde = EnemyKind.Skeleton, kHeavy = EnemyKind.PaleBrute, kCaptain = EnemyKind.Captain, kElite = EnemyKind.Necromancer, kChampion = EnemyKind.Champion;
        public EnemyKind kArcher = EnemyKind.GraveWraith;   // round 17
        public int peakAlive; public float peakTarget;      // round 17: is the crowd reaching its target (Blackfen)?
        public string faction = "Pale Court";
        // round 18 (owner, 2026-11-20: OWN FACTION ONLY): the round-17 "other faction joins at 1:50" mix and the skeleton
        // archer in every province are gone. Variety on the timer comes from the faction's own kinds (brief r18 B).
        public EnemyKind kRunner, kArcher2, kWarden;
        public bool Host => faction.Contains("Cinder");
        public void UseFaction(string f)
        {
            faction = string.IsNullOrEmpty(f) ? "Pale Court" : f;
            bool host = faction.Contains("Cinder");
            kHorde = host ? EnemyKind.CinderThrall : EnemyKind.Skeleton;
            kHeavy = host ? EnemyKind.CinderBrute : EnemyKind.PaleBrute;   // round 17: both factions
            kArcher = host ? EnemyKind.CinderHurler : EnemyKind.SkeletonArcher;
            kArcher2 = host ? EnemyKind.CinderHurler : EnemyKind.GraveWraith;   // 4:30 second ranged type (the Host owns none: a second hurler pack)
            kRunner = host ? EnemyKind.CinderRunner : EnemyKind.PaleRunner;
            if (Library.GetModel(kRunner.models[0]) == null) kRunner = null;   // no body built: no runners
            kCaptain = host ? EnemyKind.CinderCaptain : EnemyKind.Captain;
            kElite = host ? EnemyKind.CinderWitch : EnemyKind.Necromancer;
            kWarden = host ? EnemyKind.CinderWarden : EnemyKind.PaleWarden;
            kChampion = host ? EnemyKind.CinderTyrant : EnemyKind.Champion;
            Horde.RiseStyle = OldThreat ? 0 : host ? 2 : 1;
        }
        /// Autotest: bodies of the other faction spawned this battle (must be 0), bodies by kind, enemies seen standing off
        /// the walk grid (sampled each second), the hero's farthest point from his start.
        public int wrongFaction, offGridMax, offGridSamples; public float heroFarthest;
        public readonly Dictionary<string, int> spawnedByKind = new();
        float nextNavSample;
        public void CountSpawn(Enemy e)
        {
            if (!e || e.kind == null) return;
            spawnedByKind.TryGetValue(e.kind.name, out var n); spawnedByKind[e.kind.name] = n + 1;
            if (MarchRun.Active && lordDuel && e.kind.behaviour == "lord") BeginLordProbe(e);

            if (!MarchRun.Active && arena && !broughtGuard && e.kind == kCaptain && BattlePlan.Current.Event == BattlePlan.CaptainsGuard)
            {
                broughtGuard = true;
                Vector3 p = e.Pos;
                After(0f, () => { if (!over) { MakeRoom(8); SpawnWedge(p, 8); } });
            }
            if (!e.kind.boss && e.kind.behaviour != "lord" && IsHostBody(e) != Host) wrongFaction++;
        }
        void SampleNav()
        {
            if (Time.time < nextNavSample) return; nextNavSample = Time.time + 1f;
            if (Hero.I) heroFarthest = Mathf.Max(heroFarthest, Vector3.Distance(Hero.I.transform.position, heroStart));
            if (nav == null) return;
            int off = 0; foreach (var e in Enemy.All) if (e && e.Alive && !e.inTell && !nav.IsWalk(e.Pos)) off++;
            offGridMax = Mathf.Max(offGridMax, off); offGridSamples += off;
        }
        public static bool IsHostBody(Enemy e) => e && e.model != null &&
            (e.model.key.StartsWith("CH_") || e.model.key.StartsWith("V_H") ||
                e.model.key is "CinderHurler" or "CinderLegionary" or "EmberCaptain" or "AshWitch" or "CinderTyrant" or "CinderWarden" or "V_Warden");
        public int tier;                         // provinces already taken: enemies get tougher
        public int crowdCap = 110;
        public Vector3[] edge = new Vector3[0], graves = new Vector3[0];
        public Vector3 captainSpot, heroStart, centre;
        public float fieldRadius = 33f;
        public string provinceName = "Cold Harrow";
        public Domain domain = Domain.Bone;
        public string siteName = "";

        public float time; public int kills, elitesSlain; public bool over;
        readonly Dictionary<string, float> share = new();
        Horde horde;
        float levelUpAt = -1f; int pendingLevels;
        Enemy boss;
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        readonly List<(float at, Action a)> timers = new();
        readonly List<float> recentLands = new();
        public float lastFps, lastLevelAt, lastKillLand;

        public static Action<RunResult> Finished;

        // The legacy conquest and the march's comparison switch use the duel.
        public bool lordDuel;
        public string endKind = "Lord"; public Domain lordDomain = Domain.Bone; public string lordName = "";
        public static System.Action<string> SigilGranted;   // GM: add the Sigil (by Domain id) to the campaign
        public int duelPhase;                  // 0 waves, 1 the horde recedes, 2 the duel, 3 the Lord has fallen
        public float duelStart = -1, lordSpawnAt = -1, lordDiedAt = -1;
        public Enemy lord;
        public Enemy Named => MarchNamedKind != null
            ? namedMarchFoe && namedMarchFoe.Alive && namedMarchFoe.serial == namedMarchSerial ? namedMarchFoe : null
            : lord && lord.Alive ? lord : null;
        Vector3 duelCentre; GameObject ringFx, orbFx; Vector3 orbPos; bool orbFlying, sweeping;

        void Awake() { I = this; }
        void OnDestroy()
        {
            StopNamedBurn();
            ReleaseMarchNavigation();
            if (I == this) I = null;
            if (NavGrid.I == nav) NavGrid.I = null;
            ZoneFx.Clear();
            Missile.Clear();
        }

        public void Begin(Horde h, Campaign.Province province = null)
        {
            horde = h; horde.centre = centre; horde.radius = fieldRadius + 1.5f;
            gapWalls = NavGrid.CloseMarchGaps();
            solidProps = NavGrid.Solidify();
            nav = NavGrid.I = NavGrid.Build(heroStart, fieldRadius);
            if (nav.Walkable < 60) { nav = NavGrid.I = null; Debug.LogWarning("[Battle] no walk grid: the horde keeps the field disc"); }
            horde.nav = nav; horde.clampToDisc = nav == null;
            if (MarchRun.Active) PrepareMarchNavigation();
            if (MarchRun.Active)
            {
                PrepareColdMarch();
                PrepareNamedMarchBattle();
            }
            BattlePlan.Current = BattlePlan.For(taken + 1, province);
            SetEntryXpBudget();
            forcedLossAt = ProgressionDebug.LoseAt;
            time = 0; kills = 0; over = false; share.Clear();
            GameState.SigilChoiceOpen = false; SigilLog.Clear(); CourtLog.Clear();
            Horde.SpeedMul = regent ? 1.31f : 1.15f + 0.04f * DK;   // round 15: the dead keep up with a hero who swings on the run
            GameState.ProvinceName = provinceName;
            GMAudio.BeginBattle(provinceName);
            GameState.ObjectiveText = regent ? "KILL THE BANNER-BEARER" : "THE GAUNTLET";
            GameState.Kills = 0; GameState.Boss01 = -1; GameState.BossName = null;
            GameState.BattleKind = regent ? "Boss" : "Arena";
            GameState.RegentBanners = 0; GameState.RegentBannersBroken = 0;
            GameState.BearerAlive = false; GameState.NextBearerIn = 0f; GameState.Hexed = false; GameState.HexedLeft = 0f; Hero.HexedUntil = 0f;   // round 30
            if (Quiet) return;
            if (regent) BeginRegent();
            else if (arena) BeginArena();
        }

        public static void After(float seconds, Action a)
        {
            if (I) I.timers.Add((Time.time + seconds, a));
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            RestoreHeraldFrameLimit();
            FxPool.Tick();
            ZoneFx.TickAll();
            Missile.TickAll(dt);
            for (int i = timers.Count - 1; i >= 0; i--)
            {
                var timer = timers[i];
                if (Time.time < timer.at) continue;
                timers.RemoveAt(i);
                try { timer.a(); }
                catch (Exception e) { Debug.LogException(e); }
            }
            if (over || marchVictoryPicking) { Publish(); return; }
            if (AutoPilot.I && AutoPilot.I.CapturingFx) return;

            if (MarchRun.Active && Hero.I && Hero.I.Dead)
            {
                time += dt;
                RevealMarchMarks();
                return; // Let the death timer finish before opening a picker.
            }
            time += dt;
            if (AutoPilot.StoreFormationActive) { Publish(); return; }
            if (forcedLossAt >= 0 && time >= forcedLossAt) { End(false); return; }
            if (!MarchRun.Active && regent) SkullReinforcements();
            if (Quiet) { Publish(); return; }
            TickNamedEnrage();
            if (!MarchRun.Active && arena && duelPhase == 0)
            {
                GameState.ActIndex = time < BattlePlan.Act2 ? 1 : time < BattlePlan.Act3 ? 2 : 3;
                PlanEvents();
            }
            if (arena) ArenaDirector(dt);
            else if (regent) RegentDirector(dt);
            if (over || marchVictoryPicking) { Publish(); return; }   // the Regent can open the final banked picker on this frame
            SampleNav();
            if (GameState.Flow == FlowState.Battle) LevelUpGate();
            Publish();
            if (GameState.Flow == FlowState.LevelUp || GameState.SigilChoiceOpen) return;
            if (orbFlying) OrbTick(dt);
        }

        // ------------------------------------------------------------------ the horde over time

        /// Round 9b (owner: the first map is too hard): Cold Harrow as the first province holds about half the crowd
        /// (55 at most), ramps slower, and its first elite (the captain) comes at 2:00.
        /// Round 13 scaled the crowd with province depth. Depth 1 uses the round-11 first-province curve (up to 75 alive).
        // round 17 (owner approved): threat step = max(depth - 1, 0.75 x provinces taken on this map, Home not counted)
        public static float MapThreat(int depth, int taken) => OldThreat ? Mathf.Max(0, depth - 1) : Mathf.Max(depth - 1, 0.75f * taken);
        float DK => MapThreat(depth, taken);
        public int taken;                        // provinces taken before this battle (GM)
        public float ThreatStep => DK;
        /// Round 17: enemy strength by depth only for now (the lead: "threat follows provinces taken" waits for the owner).
        public int threat = 1;
        public static bool OldThreat { get; } = Environment.GetCommandLineArgs().Any(a => a == "-oldthreat");   // round-15 numbers, for comparison
        float TT =>
#if GM_SANDBOX
            Quiet ? 0f :
#endif
            Mathf.Clamp01(time / Mathf.Max(1f, duration));
        int UnreservedPlannedLimit => crowdCap - arenaPortalReservations;
        bool broughtGuard;
        Enemy warden;

        public void GrantPick() { pendingLevels++; if (levelUpAt < 0) levelUpAt = Time.time + 0.4f; }

        void PlanEvents()
        {
            foreach (var beat in BattlePlan.Current.beats)
            {
                if (beat.complete || time < beat.at) continue;
                beat.complete = true;
                if (kRunner == null) continue;
                MakeRoom(beat.count);
                Vector3 hp = Hero.I ? Hero.I.transform.position : heroStart;
                var pos = RingPoint(hp, out var p) ? p : captainSpot;
                for (int i = 0; i < beat.count; i++)
                {
                    var offset = Quaternion.Euler(0, i * 137f, 0) * Vector3.forward * (i == 0 ? 0 : 1f + i * .25f);
                    var q = pos + offset;
                    if (nav != null && !nav.Snap(q, 2f, out q)) q = pos;
                    RiseAt(kRunner, q, unpaid: true);
                }
            }
        }


        float savedHeraldFrameLimit;
        Enemy champion;

        bool WaitingForArrival(float arrival)
        {
            float remaining = arrival - time;
            if (remaining <= 0f) return false;
            float limit = Mathf.Max(remaining, Mathf.Max(Time.fixedDeltaTime, .1f));
            if (limit < Time.maximumDeltaTime)
            {
                if (savedHeraldFrameLimit == 0f) savedHeraldFrameLimit = Time.maximumDeltaTime;
                Time.maximumDeltaTime = limit;
            }
            return true;
        }

        void RestoreHeraldFrameLimit()
        {
            if (savedHeraldFrameLimit == 0f) return;
            Time.maximumDeltaTime = savedHeraldFrameLimit;
            savedHeraldFrameLimit = 0f;
        }

        void OnDisable() => RestoreHeraldFrameLimit();

        Enemy RiseAt(EnemyKind kind, Vector3 p, float hp = 1f, bool unpaid = false)
        {
            Horde.NextTell = .8f;
            var e = horde.Spawn(kind, p, Look(p), true, HpMul() * hp, DmgMul());
            if (e && unpaid)
            {
                e.xpWorth = 0;
            }
            return e;
        }

        int LiveBodies()
        {
            int n = 0;
            foreach (var e in Enemy.All) if (e && e.Alive) n++;
            return n;
        }

        // Keep the peak inclusive of camps, timed packs, captains and summons. If the
        // player killed nothing during a herald, retire distant ordinary bodies without kill credit.
        void MakeRoom(int count)
        {
            int excess = LiveBodies() + count - UnreservedPlannedLimit;
            if (excess <= 0) return;
            Vector3 hp = Hero.I ? Hero.I.transform.position : centre;
            foreach (var e in Enemy.All.Where(e => e && e.Alive && !e.inTell && e.state != Enemy.State.Rising &&
                !e.kind.captain && !e.kind.elite && !e.kind.boss && !e.kind.warden)
                .OrderByDescending(e => e.kind == kHorde).ThenByDescending(e => (e.Pos - hp).sqrMagnitude).Take(excess).ToArray()) horde.Despawn(e);
        }

        void SpawnWedge(Vector3 p, int count)
        {
            Vector3 toward = FlatV((Hero.I ? Hero.I.transform.position : centre) - p);
            Vector3 side = Vector3.Cross(Vector3.up, toward);
            for (int i = 0; i < count; i++)
            {
                int row = i / 3 + 1, col = i % 3 - 1;
                Vector3 q = p + toward * (1.2f + 1.6f * (3 - row)) + side * (col * .9f * row);
                if (nav != null && !nav.Snap(q, 2f, out q)) q = p;
                RiseAt(kHorde, q, unpaid: arena);
            }
        }

        static float ChestScale => CameraRig.I && CameraRig.I.Zoom01 > .6f ? 1.35f : 1f;

        internal void OpenRuneChest(Vector3 at, Vector3 toHero)
        {
            var spot = ClearSpot(at);
            var face = toHero.sqrMagnitude > .01f ? toHero : Vector3.forward;
            var rotation = Quaternion.LookRotation(face);
            GMAudio.Play("chest", spot);
            if (Library.Fx("chest_open"))
            {
                var chest = Gravemarch.FX.GMFxLoot.Open(spot, rotation, 0, null, ChestScale);
                After(Gravemarch.FX.GMFxLoot.FadeAt, () => Gravemarch.FX.GMFxLoot.Fade(chest, 0, null));
            }
            else FxPool.Play("chest", spot, rotation, 1.4f, 4f);
        }

        /// Round 21 (lead: "a prop blocks the chest in this clip"): the nearest spot to `c`, up to 4 m away, that is walkable
        /// on the walk grid, has no collider and no prop (renderer over 0.6 m tall) within 1.2 m, and that the camera sees
        /// (no prop's box on the line from the camera to the chest). Falls back to the best-scoring spot, else `c`.
        public Vector3 ClearSpot(Vector3 c)
        {
            var cam = CameraRig.I ? CameraRig.I.transform.position : c + Vector3.up * 15f;
            var near = new List<Bounds>();
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || r.forceRenderingOff) continue;
                int L = r.gameObject.layer; if (L == 2 || L == 5 || L == 8 || L == 9) continue;
                var b = r.bounds; float m = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (b.size.y < 0.6f || m > 30f) continue;   // ground, floors, terrain pieces, the sky
                var be = b; be.Expand(8f); if (b.SqrDistance(c) > 64f && !be.IntersectRay(new Ray(cam, (c - cam).normalized))) continue;
                if (r.GetComponentInParent<Enemy>() || r.GetComponentInParent<Hero>() || r.GetComponentInParent<Gravemarch.FX.GMFxLootDriver>()) continue;
                near.Add(b);
            }
            int mask = CameraRig.CameraMask & ~(1 << CameraOccluders.CameraWallLayer);
            Vector3 best = c; float bestScore = float.MinValue;
            for (int ring = 0; ring <= 8; ring++)
            {
                float rad = ring * 0.5f; int steps = ring == 0 ? 1 : 12;
                for (int k = 0; k < steps; k++)
                {
                    float a = k * Mathf.PI * 2f / steps;
                    Vector3 p = c + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * rad;
                    if (nav != null && !nav.IsWalk(p)) continue;
                    p.y = Horde.GroundY(p, c.y);
                    float score = -rad;
                    bool clear = !Physics.CheckCapsule(p + Vector3.up * 1.55f, p + Vector3.up * 2.3f, 1.2f, mask, QueryTriggerInteraction.Ignore);
                    Vector3 top = p + Vector3.up * 0.8f; var ray = new Ray(cam, (top - cam).normalized); float len = (top - cam).magnitude;
                    foreach (var b in near)
                    {
                        var bb = b; bb.Expand(0.1f);
                        Vector3 q = bb.ClosestPoint(p); q.y = p.y;
                        if ((q - p).sqrMagnitude < 1.44f && b.max.y > p.y + 0.4f) { clear = false; score -= 2f; }
                        if (bb.IntersectRay(ray, out var d) && d < len - 0.8f && !bb.Contains(p)) { clear = false; score -= 3f; }
                    }
                    if (clear) { Debug.Log($"[Battle] chest spot: clear, {rad:0.0} m from the drop point"); return p; }
                    if (score > bestScore) { bestScore = score; best = p; }
                }
            }
            Debug.Log($"[Battle] chest spot: no clear spot within 4 m, best at {(best - c).magnitude:0.0} m");
            return best;
        }

        Quaternion Look(Vector3 p) { Vector3 d = (Hero.I ? Hero.I.transform.position : centre) - p; d.y = 0; return d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d) : Quaternion.identity; }
        // round 13b: depth 1 starts at 1.2x hp and 2x damage (round 13a: 234 damage and 100% health at 8:00 at 1x)
        // round 15 (the hero now moves while swinging; kiting took 0-190 damage per hold): hp 1.35x, damage 2.4x at depth 1
        // round 17: a gentler first minute and a deadlier last one (standing still must end badly): damage 1.8x rising to
        // 2.8x over the 8 minutes, hp 1.2x rising to 2.0x, +0.3 per threat step. Round 15: hp 1.35x + 0.35 t, damage 2.4x.
        // round 17 (Fable's pacing brief, section 5): hp (1.2 + 0.35 DK) x (1 + t^1.5), damage (2.0 + 0.3 DK) x (1 + 0.5 t):
        // softer at the start (round 15: 1.35 / 2.4), much tougher at the end (depth 1: 2.4 / 3.0)
        // round 17 tuning (autotest: the brief's 1.2/2.0 starts lost the 2nd battle at the Warden, level 8): hp
        // (1.0 + 0.3 DK) x (1 + t^1.5), damage (1.8 + 0.25 DK) x (1 + 0.5 t)
        // round 19 (brief r19_gear, section 4): the difficulty tier multiplies enemy health / damage (tier 2 x1.6 / x1.3, tier 3
        // x2.4 / x1.7, tier 4 x3.4 / x2.2); the tier ladder (roadmap step 5) is not built, so -geartier N sets it for tests
        static float TierHp => Progression.TierHp(Gear.EnemyTier);
        static float TierDmg => Progression.TierDamage(Gear.EnemyTier);
        public static float ThreatHealth(float step, float time01 = 0f) => OldThreat ? 1.35f + 0.3f * step + 0.35f * time01 : (1f + 0.3f * step) * (1f + Mathf.Pow(time01, 1.5f));
        float HpMul() => ThreatHealth(DK, TT) * TierHp;
        // round 18 tune (owner: "first map was pretty hard"; seed 1 lost Cold Harrow at 3:29 to the plain horde): x0.88 at threat step 0
        public static float ThreatDamage(float step, float time01 = 0f) => OldThreat ? 2.4f + 0.3f * step : (1.7f + 0.25f * step) * (1f + 0.5f * time01) * (step < 0.5f ? (Stats.OldStart ? 0.88f : 0.82f) : 1f);
        float DmgMul() => ThreatDamage(DK, TT) * TierDmg;
        float DuelDmg() => Progression.LordBlows(taken) * TierDmg;

        // ------------------------------------------------------------------ round 18 (brief A): where bodies appear

        public NavGrid nav; public int solidProps, gapWalls;
        const float MinSpawnDist = 14f;

        static bool OnScreen(Camera c, Vector3 q)
        {
            if (!c) return false;
            for (int k = 0; k < 2; k++)
            {
                var v = c.WorldToViewportPoint(q + Vector3.up * (k == 0 ? 0.1f : 2.2f));
                if (v.z > 0 && v.x > -0.02f && v.x < 1.02f && v.y > -0.02f && v.y < 1.02f) return true;
            }
            return false;
        }

        /// Ground the hero could walk to, reached by the flow field (or, with no walk grid, the old disc and ray checks).
        bool Usable(Vector3 hp, ref Vector3 q, float straight)
        {
            if (nav != null)
            {
                if (!nav.Snap(q, 1.5f, out q)) return false;
                float pd = nav.PathDist(q);
                return pd < float.MaxValue && pd <= straight * 1.7f + 8f;
            }
            Vector3 off = q - centre; off.y = 0;
            if (off.magnitude > fieldRadius * 0.95f) return false;
            if (!Physics.Raycast(q + Vector3.up * 6f, Vector3.down, out var hit, 14f, Horde.GroundMask, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y - hp.y) > 2.5f) return false;
            q = hit.point; return true;
        }

        /// A point extraMin..extraMax beyond the camera's view edge, at least 14 m from the hero, on walkable ground the
        /// horde can walk from; optionally within a sector round `sector`.
        bool OffScreenPoint(Vector3 hp, float extraMin, float extraMax, out Vector3 p, Vector3 sector = default, float half = 0f)
        {
            var cam = Camera.main;
            for (int t = 0; t < 18; t++)
            {
                float a = sector != default ? Mathf.Atan2(sector.x, sector.z) + UnityEngine.Random.Range(-half, half) : UnityEngine.Random.value * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                float edge = 22f;
                if (cam) { edge = 46f; for (float r0 = MinSpawnDist; r0 < 46f; r0 += 1.5f) if (!OnScreen(cam, hp + d * r0)) { edge = r0; break; } }
                float r = Mathf.Max(MinSpawnDist, edge) + UnityEngine.Random.Range(extraMin, extraMax);
                var q = hp + d * r;
                if (!Usable(hp, ref q, r)) continue;
                if ((q - hp).magnitude < MinSpawnDist || OnScreen(cam, q)) continue;
                p = q; return true;
            }
            p = default; return false;
        }

        /// Specials (captain, elites, archer packs): a visible rise 15-19 m out on walkable ground, else off-screen.
        bool SpecialPoint(Vector3 hp, out Vector3 p)
        {
            for (int t = 0; t < 12; t++)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2f, r = UnityEngine.Random.Range(15f, 19f);
                var q = hp + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r;
                if (Usable(hp, ref q, r) && (q - hp).magnitude >= MinSpawnDist) { p = q; return true; }
            }
            return OffScreenPoint(hp, 0f, 4f, out p);
        }
        bool RingPoint(Vector3 hp, out Vector3 p) => SpecialPoint(hp, out p);

        /// Necromancer's summon: n skeletons claw out of the ground round a point.
        public void Raise(Vector3 at, int n, float r)
        {
            if (MarchRun.Active) { RequestMarchSummons(n); return; }
            if (!OldThreat || arenaPortalReservations > 0)
                n = Mathf.Min(n, Mathf.Max(0, UnreservedPlannedLimit - LiveBodies()));
            for (int i = 0; i < n; i++)
            {
                float angle = i * 2f * Mathf.PI / n + UnityEngine.Random.value;
                Vector3 p = at + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * r;
                if (nav != null && !nav.Snap(p, 2f, out p)) continue;
                RiseAt(kHorde, p);
            }
        }


        // ------------------------------------------------------------------ kills, XP, level-ups

        public static void OnEnemyKilled(Enemy e)
        {
            var b = I;
            if (MarchRun.Active && b && !b.over && !b.sweeping) b.RecordMarchFoeDeath(e);
            if (MarchRun.Active && b && !b.over && !b.sweeping) b.CreditMarchWaveKill(e);
#if GM_SANDBOX
            if (b && !b.over && !b.sweeping) b.SandboxEnemyDied(e);
#endif
            if (b && !b.over && !b.sweeping) { Abilities.OnKill(e); Hero.I?.KillCredit(e); Relics.OnKill(e); }   // round 19: relics   // round 11 (also in clip capture)
            if (b && !b.over && !b.sweeping && SorcererCombat.Active && e.Cursed)
                SorcererCombat.Active.MarkDeath(e);
            if (!b || b.over || Quiet || b.sweeping) return;     // the end-of-battle sweep (and the recede) is not kills
            int killNumber = ++b.kills; // r37 domains: nested death effects keep their own kill ordinal.
            if (e.kind.elite || e.kind.boss || e.kind.captain) { b.elitesSlain++; Hero.I?.RefillFlask(1); FxPool.Play("elite_death", e.Pos + Vector3.up, 1.4f, 2f); }
            b.recentLands.Add(e.landsAt);
            var build = Build;
            if (build != null)
            {
                if (e.Frozen && build.Dominion(Domain.Frost, 6)) { FxPool.Play("frost_hit", e.Pos + Vector3.up, 1.2f, 1.2f); int n = Skills.Area(e.Pos, DomainRules.ShatterRadius, 0f, e.Pos, null, chill: DomainRules.ShatterChill); build.LogBonus(Domain.Frost, 6, "shattered near", n); }
                if (e.Cursed)
                {
                    int baseSpread = Abilities.CurseJumps(1);
                    if (SorcererCombat.Active && build.Owned("witchmark") != null) baseSpread = 0;
                    int spread = baseSpread + (build.Dominion(Domain.Hex, 6) ? DomainRules.ContagionExtra : 0), cursed = 0;
                    var list = new List<Enemy>(); Horde.I?.Query(e.Pos, DomainRules.ContagionRadius, list);
                    foreach (var o in list.Where(o => o != e && !o.Cursed).OrderBy(o => (o.Pos - e.Pos).sqrMagnitude).Take(spread)) { cursed++; o.ApplyCurse(DomainRules.ContagionSeconds); FxPool.Play("curse_hit", o.Pos + Vector3.up, 0.6f, 1f); }
                    if (cursed > baseSpread) build.LogBonus(Domain.Hex, 6, "curse spread to", cursed);
                    if (build.Dominion(Domain.Hex, 9)) Skills.LastRite(e.Pos);
                }
                if (e.Brittle && build.Dominion(Domain.Bone, 6))
                {
                    var shards = build.Owned("shards") ?? new OwnedSkill { def = BuildData.Skill("shards") };
                    var t = Horde.I ? Horde.I.Nearest(e.Pos, DomainRules.ShardRange, e) : null;
                    if (t) { build.LogBonus(Domain.Bone, 6, "fired a shard"); Vector3 d = t.Pos - e.Pos; d.y = 0; Missile.Fire(shards, e.Pos + Vector3.up, d.normalized, Skills.Base(Hero.I), false); }
                }
                if (build.Dominion(Domain.Bone, 9) && killNumber % DomainRules.SpikeKills == 0 && Hero.I)
                {
                    var hp = Hero.I.transform.position;
                    for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; var c = hp + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 3.2f; FxPool.Play("bone_burst", c, 0.8f, 1.2f); }
                    build.LogBonus(Domain.Bone, 9, "grave spikes on kill", killNumber);
                    Skills.Area(hp, DomainRules.SpikeRadius, Skills.Base(Hero.I) * DomainRules.SpikeDamage, hp, build.Owned("spikes"), stagger: true, knock: 1.5f);
                }
                if (e.Bleeding)
                {
                    if (build.Dominion(Domain.Blood, 6))
                    {
                        int n = Abilities.ShortenCooldowns(build, DomainRules.CooldownCut);
                        if (n > 0) build.LogBonus(Domain.Blood, 6, "shortened cooldowns", n);
                    }
                    if (build.Dominion(Domain.Blood, 9)) { FxPool.Play("burst_blood", e.Pos + Vector3.up, 0.8f, 1.2f); int n = Skills.Area(e.Pos, DomainRules.BurstRadius, 0f, e.Pos, null, bleed: e.bleedDps * DomainRules.BurstBleed); build.LogBonus(Domain.Blood, 9, "burst near", n); }
                }
                if (b.over) return;
                int gain = e.noXp ? 0 : Mathf.Max(0, e.xpWorth);
                if (gain > 0) GMAudio.Play("pickup");
                if (SorcererCombat.Active && SorcererCombat.Active.BankUndertowXp(e.Pos, gain)) return;
                b.GiveXp(gain);
            }
        }

        /// Give nearby deaths time to land before pausing for a card. The battle runs for 0.4 to 0.8 s meanwhile.
        /// 2026-12-05 review (one card per level): levels gained this run, logged against GM.PicksOffered.
        internal static int LevelsGained;
        void ArmLevelUp()
        {
            LevelsGained++;
            Debug.Log($"[Picks] level up to {Build?.level} (levels gained {LevelsGained}, owed {pendingLevels})");
            float now = Time.time;
            float land = now + 0.4f;
            lastLevelAt = now; lastKillLand = now;
            foreach (var t in recentLands) if (t > now - 0.5f) { land = Mathf.Max(land, t + 0.1f); lastKillLand = Mathf.Max(lastKillLand, t); }
            land = Mathf.Min(land, now + 0.8f);
            if (levelUpAt < 0) levelUpAt = land;
            GMPickCardArt.SparkKnight(GMMenuStyle.Ember);
            if (Hero.I) { float gain = 12f * Mathf.Pow(1.12f, Stats.Pass("vigour")); Hero.I.HpMax += gain; Hero.I.Heal(gain); }
        }

        void LevelUpGate()
        {
            recentLands.RemoveAll(t => t < Time.time - 2f);
            if (levelUpAt < 0 || Time.time < levelUpAt || pendingLevels <= 0) return;
            if (GameState.Flow != FlowState.Battle || GameState.SigilChoiceOpen) return;
            if (Hero.I && Hero.I.Dead) return;
            if (MarchRun.Active && (NamedMarchWon || (lordDuel && duelPhase == 3))) return;
            if (MarchRun.Active && regent && MarchCourtInProgress && !cardsPhase) return;
            levelUpAt = -1f;
            OfferPendingLevel();
        }

        internal int PendingLevelPicks => pendingLevels;

        internal bool OfferPendingLevel()
        {
            if (pendingLevels <= 0 || !GM.I) return false;
            pendingLevels--;
            if (MarchRun.Active)
            {
                GM.I.OfferCards(null, () => { if (pendingLevels > 0) levelUpAt = Time.time + 0.25f; });
                return true;
            }
            if (GM.I.OfferCards(null, null, banked: true)) return true;
            if (pendingLevels > 0) levelUpAt = Time.time + .25f;
            return false;
        }

        public static void ReportDamage(string source, float amount)
        {
            if (!I || string.IsNullOrEmpty(source)) source = "Sword";
            if (!I) return;
            I.share[source] = (I.share.TryGetValue(source, out var v) ? v : 0) + amount;
            // round 12: the old ultimate is removed (no charge)
        }

        // ------------------------------------------------------------------ ending

        // ------------------------------------------------------------------ the lord duel (round 9)

        void DuelDirector()
        {
            if (duelPhase == 0)
            {
                duelPhase = 1; duelStart = time;
                GameEvents.Banner?.Invoke(Host ? "THE DEMONS FALL BACK" : "THE DEAD FALL BACK", "Their lord comes for you.");   // round 23: the faction's own word
                GameState.ObjectiveText = "THE LORD COMES";
                Crumble();
                duelCentre = OpenCentre();
                var hh = Hero.I;
                if (hh)
                {
                    Vector3 d = duelCentre - hh.transform.position; d.y = 0;
                    Vector3 to = duelCentre - (d.sqrMagnitude > 0.25f ? d.normalized : Vector3.forward) * 3f;
                    After(0.5f, () => { if (Hero.I && !Hero.I.Dead) Hero.I.SigilStep(to, 1.0f); });
                }
                ringFx = FxPool.Play("duel_ring", duelCentre, Quaternion.identity, 1f, 900f);
                return;
            }
            if (duelPhase == 1)
            {
                if (WaitingForArrival(duelStart + BattlePlan.LordEntrance)) return;
                duelPhase = 2;
                foreach (var e in Enemy.All.ToArray()) if (e.Alive && !e.kind.boss && horde) horde.Despawn(e);   // nothing may join the duel
                var h = Hero.I;
                if (h && !h.Dead) h.RefillLife();
                Vector3 hp = h ? h.transform.position : centre;
                // the lord rises on the far side of the ring's centre from the hero, 5 m past it
                Vector3 away = duelCentre - hp; away.y = 0; away = away.sqrMagnitude > 0.25f ? away.normalized : Vector3.forward;
                Vector3 lp = duelCentre + away * 5f;
                lp.y = Horde.GroundY(lp, duelCentre.y);
                horde.centre = duelCentre; horde.radius = Hero.RingRadius; horde.clampToDisc = true;   // the lord stays inside the ring too
                Hero.RingActive = true; Hero.RingCentre = duelCentre;
                var lk = EnemyKind.LordFor(lordDomain, lordName);
                int duelLevel = Progression.ExpectedLevel(taken);
                float lordHealth = LordHp();
                float lordBlows = DuelDmg();
                if (MarchRun.Active)
                {
                    duelLevel = Build.level;
                    // Seed 8 dealt 127 DPS to Ysolde. Brand also recovers 2% of his maximum per blood cast.
                    float hpPerLevel = MarchWaves.EarlyLordBattle ? 300f : lk.lordSpecial == "blood" ? 780f : 950f;
                    lordHealth = hpPerLevel * duelLevel * TierHp;
                    lordBlows = (1f + .034f * (duelLevel - 1)) * TierDmg;
                }
                lord = horde.Spawn(lk, lp, Look(lp), true, lordHealth / lk.hp, lordBlows);
                if (lord) { Debug.Log($"[Rules] Lord held {taken}, expected {duelLevel}, hero {Build.level}, hp {lord.maxHp:F0}, blow {lk.damage * lord.dmgMult:F2}"); GMAudio.LordEntrance(); }
                if (lord && MarchRun.Active) BeginNamedFight(lord);
                lordSpawnAt = time;
                GameState.BossName = lk.name; GameState.Boss01 = 1f;
                GameState.ObjectiveText = ("DEFEAT " + lk.name).ToUpperInvariant();
                CameraRig.Duel = true; CameraRig.DuelFoe = lord ? lord.transform : null;
                return;
            }
            if (duelPhase == 2 && lord)
            {
                GameState.Boss01 = lord.Alive ? Mathf.Clamp01(lord.hp / lord.maxHp) : 0f;
                if (!lord.Alive)
                {
                    duelPhase = 3;
                    lordDiedAt = time;
                    if (MarchRun.Active)
                        RuneBook.FlySpoils(MarchRun.Current.RuneId, lord.Pos, () => FinishMarchWithPicks(LordFalls));
                    else LordFalls();
                }
            }
        }

        float LordHp() => Progression.LordHealth(taken) * TierHp;

        /// The most open spot near the field centre: candidates on a 3 m grid within 12 m of it, scored by how much of a
        /// 14 m disc round them is walkable ground near their height with nothing tall standing on it (24 rays x 4 rings).
        Vector3 OpenCentre()
        {
            Vector3 best = centre; float bestScore = float.MinValue;
            Vector3 c0 = centre; c0.y = Horde.GroundY(c0, heroStart.y);
            for (int gx = -4; gx <= 4; gx++)
                for (int gz = -4; gz <= 4; gz++)
                {
                    Vector3 c = c0 + new Vector3(gx * 3f, 0, gz * 3f);
                    if ((c - c0).sqrMagnitude > 144f) continue;
                    if (!Physics.Raycast(c + Vector3.up * 8f, Vector3.down, out var ch, 20f, Horde.GroundMask, QueryTriggerInteraction.Ignore)) continue;
                    c = ch.point;
                    int open = 0, total = 0;
                    foreach (float r in new[] { 3.5f, 7f, 10.5f, 14f })
                        for (int k = 0; k < 24; k++)
                        {
                            total++;
                            float a = k / 24f * Mathf.PI * 2f;
                            Vector3 p = c + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r;
                            if (!Physics.Raycast(p + Vector3.up * 8f, Vector3.down, out var hit, 20f, Horde.GroundMask, QueryTriggerInteraction.Ignore)) continue;
                            if (Mathf.Abs(hit.point.y - c.y) > 0.9f) continue;          // a roof, a wall top or a pit
                            if (Physics.CheckCapsule(hit.point + Vector3.up * 0.6f, hit.point + Vector3.up * 2.4f, 0.45f, Horde.GroundMask, QueryTriggerInteraction.Ignore)) continue;
                            open++;
                        }
                    float score = open / (float)total - (c - c0).magnitude * 0.004f;
                    if (score > bestScore) { bestScore = score; best = c; }
                }
            Debug.Log($"[Battle] duel centre {best} (open {bestScore:P0} of the 14 m disc)");
            lastDuelOpen = bestScore;
            return best;
        }
        public float lastDuelOpen;

        public static string SigilId(Domain d) => d switch { Domain.Frost => "frost", Domain.Hex => "hex", Domain.Blood => "blood", Domain.Ash => "blood", Domain.Iron => "iron", _ => "bone" };
        public static string SigilName(string id) => id switch { "frost" => "Winter's Breath", "hex" => "Black Verdict", "blood" => "Red Tide", "iron" => "Iron Oath", _ => "Bone Storm" };
        public static string SigilLine(string id) => id switch
        {
            "frost" => "Three rings of frost spread from you, Chilling everything they touch.",
            "hex" => "A burst of grave-light Curses everything within 8 m.",
            "blood" => "A blood burst makes everything near you Bleed and heals you a fifth.",
            "iron" => "An iron shockwave staggers and throws back everything within 7 m.",
            _ => "A 9 m storm of bone round you, four waves as it spreads.",
        };

        /// The horde crumbles (no XP), outward from the hero.
        void Crumble()
        {
            Vector3 hp = Hero.I ? Hero.I.transform.position : centre;
            sweeping = true;
            foreach (var e in Enemy.All.ToArray())
            {
                if (!e.Alive || e.kind.boss || e == champion) continue;
                var ee = e; float d = (e.Pos - hp).magnitude;
                After(0.05f + Mathf.Min(d, 35f) * 0.035f, () =>
                {
                    if (!ee || !ee.Alive) return;
                    FxPool.Play("horde_recede", ee.Pos, Quaternion.identity, 1f, 0.8f);
                    ee.Die(ee.Pos + ee.transform.forward);
                });
            }
            After(1.6f, () => sweeping = false);
        }

        static Vector3 FlatV(Vector3 v) { v.y = 0; return v.sqrMagnitude > 0.0001f ? v : Vector3.forward; }

        void LordFalls()
        {
            if (over || !Hero.I || Hero.I.Dead) return;
            Hero.RingActive = false;
            FxPool.Stop(ringFx, 0f); ringFx = null;
            if (!NamedMarchWon) FxPool.Play("duel_ring_end", duelCentre, Quaternion.identity, 1f, 3f);
            Vector3 lp = lord ? lord.Pos : duelCentre;
            GMAudio.Play("sigil.orb", lp);
            FxPool.Play("lord_sigil_drop", lp, Quaternion.identity, 1f, 1.6f);
            orbPos = lp + Vector3.up * 3.2f;
            orbFx = FxPool.Play("lord_sigil_orb", orbPos, Quaternion.identity, 1f, 30f);
            orbFlying = true;
            GameState.ObjectiveText = "THE LORD IS FALLEN";
            GameEvents.Banner?.Invoke("THE LORD IS FALLEN", "Take his Sigil.");
        }

        void OrbTick(float dt)
        {
            var h = Hero.I;
            Vector3 chest = h ? h.transform.position + Vector3.up * 1.3f : orbPos;
            orbPos = Vector3.MoveTowards(orbPos, chest, 9f * dt);
            if (orbFx) orbFx.transform.position = orbPos;
            if ((orbPos - chest).sqrMagnitude > 0.16f) return;
            orbFlying = false;
            FxPool.Stop(orbFx, 0f); orbFx = null;
            FxPool.Play("lord_sigil_take", chest, Quaternion.identity, 1f, 2f);
            string sid = SigilId(lordDomain);
            if (MarchRun.Active) { Win(); return; }
            // round 31 (owner note 17): carrying none, the Sigil is simply taken; carrying the same one, nothing to choose;
            // carrying another, "Choose your Sigil" (UI's panel) opens with the battle paused until Take or Keep is pressed
            if (Hero.LordSigilOwned && Hero.CarriedSigil != sid) { OpenSigilChoice(sid, Hero.CarriedSigil); return; }
            SigilGranted?.Invoke(sid);
            bool had = Hero.LordSigilOwned;
            if (!had) { Hero.LordSigilOwned = true; Hero.CarriedSigil = sid; }
            if (h) h.sigilCd = 0f;
            GameEvents.Banner?.Invoke(had ? "YOU ALREADY CARRY " + SigilName(sid).ToUpperInvariant() : SigilName(sid).ToUpperInvariant() + " IS YOURS", "R or right mouse casts it.");
            SigilLog.Add($"Lord's Sigil {sid}: {(had ? "already carried" : "taken (none carried)")}");
            After2(2.2f, Win);
        }

        // ------------------------------------------------------------------ round 31: "Choose your Sigil" (owner note 17)
        public static Action<string> SigilCarry;                 // GM: carry this Sigil (adds it to the collection too)
        public static readonly List<string> SigilLog = new();    // autotest
        string sigilOffer, sigilCurrent; float sigilChoiceAt;
#if (GM_DEBUG || DEBUG) && !UNITY_EDITOR && !GM_SANDBOX
        internal void AuditOfferSigil() => OpenSigilChoice(Hero.CarriedSigil == "frost" ? "hex" : "frost",
            Hero.CarriedSigil);
#endif

        void OpenSigilChoice(string offer, string current)
        {
            sigilOffer = offer; sigilCurrent = current; sigilChoiceAt = Time.realtimeSinceStartup;
            GameState.SigilOfferId = offer; GameState.SigilCurrentId = current;
            GameState.SigilOfferName = SigilName(offer); GameState.SigilCurrentName = SigilName(current);
            GameState.SigilOfferLine = SigilLine(offer); GameState.SigilCurrentLine = SigilLine(current);
            GameState.SigilChoiceOpen = true;
            GameRequests.ResolveSigilChoice = ResolveSigilChoice;
            Time.timeScale = 0f; GameInput.Locked = true;
            GameState.ObjectiveText = "CHOOSE YOUR SIGIL";
            SigilLog.Add($"choice opened at {time:0} s: offer {offer}, carried {current}");
        }

        void ResolveSigilChoice(bool take)
        {
            if (!GameState.SigilChoiceOpen) return;
            GameState.SigilChoiceOpen = false;
            GameRequests.ResolveSigilChoice = null;
            string keep = take ? sigilOffer : sigilCurrent;
            if (take) { SigilCarry?.Invoke(sigilOffer); Hero.CarriedSigil = sigilOffer; }
            else { SigilGranted?.Invoke(sigilOffer); SigilCarry?.Invoke(sigilCurrent); }   // kept: the Lord's Sigil goes to your collection, the campaign carries yours on (also when a test flag set only the hero's)
            Hero.LordSigilOwned = true;
            if (Hero.I) Hero.I.sigilCd = 0f;
            if (GameState.Flow == FlowState.Battle) Time.timeScale = 1f;
            GameInput.Locked = GameState.Flow != FlowState.Battle;
            GameState.ObjectiveText = "THE LORD IS FALLEN";
            GameEvents.Banner?.Invoke(SigilName(keep).ToUpperInvariant() + " IS YOURS", "R or right mouse casts it.");
            SigilLog.Add($"choice: {(take ? "Take " + SigilName(sigilOffer) : "Keep " + SigilName(sigilCurrent))} after {Time.realtimeSinceStartup - sigilChoiceAt:0.0} s real time; carried now {Hero.CarriedSigil}");
            if (MarchRun.Active) Win(); else After2(2.2f, Win);
        }

        /// Round 28 (debug panel test only): end the battle now, as a win or a loss, through the normal ending.
        public void DebugFinish(bool won) { if (over) return; if (won) Win(); else End(false); }
        public static void OnHeroDied()
        {
            var battle = I;
#if GM_SANDBOX
            if (!MarchRun.Active)
            {
                if (battle) battle.After2(2.2f, () => { if (Hero.I && Hero.I.Dead) Hero.I.SandboxRevive(); });
                return;
            }
#endif
            if (battle && !battle.over)
            {
                battle.RecordMarchHeroDeath();
                battle.After2(2.2f, () => { if (!battle.over) battle.End(false); });
            }
        }
        void After2(float s, Action a) { timers.Add((Time.time + s, a)); }

        bool marchVictoryPicking;

        void FinishMarchWithPicks(Action finish)
        {
            if (over || marchVictoryPicking || !Hero.I || Hero.I.Dead) return;
            marchVictoryPicking = true;

            // Stop new shard drops before settling the victory sweep.
            bool wasSweeping = sweeping;
            sweeping = true;
            horde.KillAll(false);
            sweeping = wasSweeping;
            Missile.Clear();
            StartCoroutine(ChooseMarchVictoryPicks(finish));
        }

        IEnumerator ChooseMarchVictoryPicks(Action finish)
        {
            if (SettleMarchVictoryXp(Hero.I))
                yield return new WaitForSecondsRealtime(.25f);

            while (!over && Hero.I && !Hero.I.Dead)
            {
                if (GameState.Flow == FlowState.Battle && !GameState.SigilChoiceOpen)
                {
                    if (pendingLevels <= 0 || !GM.I)
                    {
                        marchVictoryPicking = false;
                        finish();
                        yield break;
                    }

                    levelUpAt = -1f;
                    pendingLevels--;
                    if (GM.I.OfferCards(null, null, banked: false))
                        Debug.Log($"[Picks] end-of-battle offer level={Build?.level} owed={pendingLevels}");
                }
                yield return null;
            }
            marchVictoryPicking = false;
        }

        void Win()
        {
            if (over || (Hero.I && Hero.I.Dead)) return;
            if (MarchRun.Active && !regent)
            {
                // The regular final wave still stages its picks here. Keep only the WavePick bonus banked.
                if (!NamedMarchWon && MarchRun.BankedPicks > 0)
                {
                    int bonus = ReviewFlags.WavePick ? 1 : 0;
                    pendingLevels += MarchRun.BankedPicks - bonus;
                    MarchRun.BankedPicks = bonus;
                }
                FinishMarchWithPicks(CompleteWin);
                return;
            }
            CompleteWin();
        }

        void CompleteWin()
        {
            over = true;
            // review R2 (2026-12-09): Close the draught window as soon as combat stops.
            RuneHooks.EndBlackDraught();
            // UI redesign (2026-12-09): give march victories their field beat before returning to the road.
            GameEvents.Banner?.Invoke("THE FIELD IS YOURS", provinceName);
            horde.KillAll(false);
            if (MarchRun.Active) Missile.Clear();
            After2(MarchRun.Active ? 2f : 2.5f, () => End(true));
        }

        bool resultSent;
        void End(bool won)
        {
            if (resultSent) return;
            over = true;
            StopNamedBurn();
            RuneHooks.EndBlackDraught();
            if (won && pendingLevels > 0 && GM.I)
            {
                pendingLevels--;
                GM.I.OfferCards(null, () => End(true));
                return;
            }
            resultSent = true;
            LogMarchBattleProbe(won);
            if (MarchRun.Active)
            {
                CancelMarchMarks();
                Debug.Log($"[March] marks placed={MarchWaveResults.Sum(w => w.marksPlaced)} " +
                    $"revealed={MarchWaveResults.Sum(w => w.marksRevealed)} dropped={MarchWaveResults.Sum(w => w.marksDropped)} " +
                    $"cancelled={MarchWaveResults.Sum(w => w.marksCancelled)} " +
                    $"pending={marchWarnings.Count}");
            }
            CameraRig.BossArena = false; CameraRig.Duel = false; Hero.RingActive = false;
            if (ringFx) { FxPool.Stop(ringFx, 0f); ringFx = null; }
            if (orbFx) { FxPool.Stop(orbFx, 0f); orbFx = null; }
            if (arena) EndArena();
            var r = new RunResult
            {
                won = won, provinceName = provinceName, domain = domain, battle = regent ? "Boss" : "Arena", siteName = siteName, time = time, level = Build?.level ?? 1, kills = kills, elitesSlain = elitesSlain,
                damageTaken = Hero.I ? Hero.I.damageTaken : 0, flasksUsed = Hero.I ? Hero.I.flasksUsed : 0,
                ranks = Build != null ? Build.RankTable() : new Dictionary<Domain, int>(),
            };
            float total = r.damageDealt = share.Values.Sum(); // UI redesign (2026-12-09): store the untrimmed total.
            foreach (var kv in share.OrderByDescending(k => k.Value).Take(6)) r.damageShare.Add((kv.Key, total > 0 ? kv.Value / total : 0));
            Debug.Log($"[Rules] {r.battle} at {provinceName}, held {taken}, level {entryLevel}->{r.level}, table {Progression.Picks(taken)}, time {time:F1}, won {won}" +
                (lordSpawnAt > 0f ? $", duel {(lordDiedAt > 0f ? lordDiedAt : time) - lordSpawnAt:F1} s" : ""));
            if (regent) LogRegentResult(won ? "win" : "loss");
            Setups.BattleEnded(this, won);   // A3: the setup's ledger line (bots)
            AutoPilot.I?.PlanResult(this, r);
            Finished?.Invoke(r);
        }

        void Publish()
        {
            GameState.RunTime = time;
            if (regent)
            {
                GameState.ObjectiveTimeLeft = 0f;
                GameState.Objective01 = regentAlone && regentE ? 1f - Mathf.Clamp01(regentE.hp / regentE.maxHp) : bannersBroken / 3f;
            }
            else if (arena)
            {
                GameState.ObjectiveTimeLeft = 0f;
                GameState.Objective01 = wave <= 0 ? 0f : Mathf.Clamp01((wave - (breakOn || waveCleared ? 0f : 1f)) / WaveCount);
                GameState.ArenaQueuedPicks = Mathf.Max(0, pendingLevels);
            }
            GameState.Kills = kills;
            if (NamedMarchWon) GameState.Boss01 = 0f;
            else if (namedMarchFoe && Named) GameState.Boss01 = Mathf.Clamp01(Named.hp / Named.maxHp);
            if (Build != null)
            {
                GameState.Level = Build.level;
                GameState.Xp01 = Mathf.Clamp01(Build.xp / (float)BuildData.XpToNext(Build.level));
            }
        }
    }
}
