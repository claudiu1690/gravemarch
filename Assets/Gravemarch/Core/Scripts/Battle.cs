using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    /// One province battle: "HOLD THE FIELD" for 3:30 against a rising Pale Court horde, a captain, an elite and,
    /// at the stronghold, the Colossus. Owns XP and level-ups, and holds the level-up cards back until the enemies
    /// killed by the levelling blow have finished falling (owner, 2026-11-17).
    public partial class Battle : MonoBehaviour
    {
        public static Battle I;
        public static Build Build;
        public static bool Quiet;              // clip capture: a still field, no horde, no XP, no win              // the march's build (owned by GM, set while a battle runs)

        public float duration = 210f;
        public bool stronghold;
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
        int spawnTotal;
        internal bool spawningAmbient;
        float nextNavSample;
        public void CountSpawn(Enemy e)
        {
            if (!e || e.kind == null) return;
            spawnTotal++;
            spawnedByKind.TryGetValue(e.kind.name, out var n); spawnedByKind[e.kind.name] = n + 1;
            AutoPilot.I?.PlanSpawn(this, e);
            if ((march || arena) && !broughtGuard && e.kind == kCaptain && BattlePlan.Current.Event == BattlePlan.CaptainsGuard)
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
        public static bool IsHostBody(Enemy e) => e && e.model != null && e.model.key.StartsWith("CH_") || e && e.model != null && (e.model.key == "CinderHurler" || e.model.key == "CinderLegionary" || e.model.key == "EmberCaptain" || e.model.key == "AshWitch" || e.model.key == "CinderTyrant" || e.model.key == "CinderWarden");
        EnemyKind HordeKind() => BattlePlan.Current.HordeKind(this);
        public int tier;                         // provinces already taken: enemies get tougher
        public int crowdCap = 110;
        public Vector3[] edge = new Vector3[0], graves = new Vector3[0];
        public Vector3 captainSpot, heroStart, centre;
        public float fieldRadius = 33f;
        public string provinceName = "Cold Harrow";
        public Domain domain = Domain.Bone;
        public string siteName = "";
        public int startCorner = -1; public bool marchReversed;   // round 27: which start corner / whether the road runs backwards        // e.g. "the Hex Shrine"

        public float time; public int kills, elitesSlain; public bool over;
        readonly Dictionary<string, float> share = new();
        Horde horde;
        float spawnAcc, levelUpAt = -1f; int pendingLevels;
        bool captainOut, eliteOut, bossOut; Enemy boss;
        readonly List<(float at, Action a, bool carriedSkill)> timers = new();
        bool resolvingCarriedSkill;
        readonly List<float> recentLands = new();
        public float lastFps, lastLevelAt, lastKillLand;

        public static Action<RunResult> Finished;

        // round 9: the lord duel ("a bosses 1v1, not horde + boss vs me")
        public bool lordDuel;
        // round 12: how the province ends at 8:00: "Lord" (duel and Sigil), "Treasure" (the vault), "Elite" (a champion
        // with the horde still on the field), "Boss" (the Colossus, alone). lordDomain picks the lord's model and special.
        public string endKind = "Lord"; public Domain lordDomain = Domain.Bone; public string lordName = "";
        public static System.Action<string> SigilGranted;   // GM: add the Sigil (by Domain id) to the campaign
        int endPhase; float endAt; Enemy champion; GameObject chestFx, vaultChest;
        public int duelPhase;                  // 0 hold, 1 the horde recedes, 2 the duel, 3 the lord has fallen
        public float duelStart = -1, lordSpawnAt = -1, lordDiedAt = -1;
        public Enemy lord;
        Vector3 duelCentre; GameObject ringFx, orbFx; Vector3 orbPos; bool orbFlying, sweeping;

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; if (NavGrid.I == nav) NavGrid.I = null; ZoneFx.Clear(); Missile.Clear(); foreach (var wb in wallBlock) if (wb) Destroy(wb); }

        public void Begin(Horde h, Campaign.Province province = null)
        {
            purge = !Quiet && !march && !arena && !regent && !stronghold && !OldThreat &&
                (province == null || province.battle == "Hold" && !province.stronghold);
            GameState.FieldLeft = -1;
            GameState.FieldRoll = 0;
            GameState.CaptainCame = false;
            GameState.LastPacks.Clear();
            horde = h; horde.centre = centre; horde.radius = fieldRadius + 1.5f;
            // round 18 (owner: "mobs hit an invisible wall", "they go through hills"): the horde walks the hero's ground
            {
                HoldFieldR30();   // round 33: Vesper Abbey's Hold field back to round 30 (before the walk grid is built)
                gapWalls = NavGrid.CloseMarchGaps();
                solidProps = NavGrid.Solidify();
                nav = NavGrid.I = NavGrid.Build(heroStart, fieldRadius);
                if (nav.Walkable < 60) { nav = NavGrid.I = null; Debug.LogWarning("[Battle] no walk grid: the horde keeps the field disc"); }
                horde.nav = nav; horde.clampToDisc = nav == null;
                FindSources();
            }
            // round 9 test: -holdtime N shortens the hold (to reach the lord duel quickly)
            var av = Environment.GetCommandLineArgs(); int hi = Array.IndexOf(av, "-holdtime");
            if (hi >= 0 && hi < av.Length - 1 && float.TryParse(av[hi + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ht)) duration = ht;
            if (purge && AutoPilot.I) province = AutoPilot.I.PurgeProofProvince(province);
            BattlePlan.Current = BattlePlan.For(taken + 1, province, skulls, duration, lordDuel, WardenArg >= 0 ? WardenArg : BattlePlan.Act2);
            if (purge) ConfigurePurge();
            SetEntryXpBudget();
            if (march && (taken < 2 || BattlePlan.Current.Army == BattlePlan.Flood)) kArcher = null;
            forcedLossAt = ProgressionDebug.LoseAt;
            time = 0; kills = 0; over = false; share.Clear();
            GameState.SigilChoiceOpen = false; SigilLog.Clear(); SpotLog.Clear(); CourtLog.Clear();   // round 31
            Horde.SpeedMul = regent ? 1.31f : 1.15f + 0.04f * DK;   // round 15: the dead keep up with a hero who swings on the run
            GameState.ProvinceName = provinceName;
            GMAudio.BeginBattle(provinceName);
            GameState.ObjectiveText = stronghold ? "KILL THE BANNER-BEARER" : "HOLD THE FIELD";
            GameState.Kills = 0; GameState.Boss01 = -1; GameState.BossName = null;
            GameState.HasObjectivePoint = false;
            GameState.BattleKind = arena ? "Arena" : march ? "March" : "Hold";
            GameState.RegentBanners = 0; GameState.RegentBannersBroken = 0;
            GameState.BearerAlive = false; GameState.NextBearerIn = 0f; GameState.Hexed = false; GameState.HexedLeft = 0f; Hero.HexedUntil = 0f;   // round 30
            GameState.ShrineActive = false;
            if (Quiet) return;
            if (arena) { BeginArena(); PublishPlan(); return; }   // round 26
            if (regent) { BeginRegent(); return; }   // round 27: the Pale Regent
            if (march) { BeginMarch(); PublishPlan(); return; }
            if (purge)
            {
                openField = !NoOpenTune && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Battle_GallowsHeath";
                RoundsPrepare();
                rounds = false;
                FieldPlaces.PlanHook = null;
                GameState.ObjectiveText = "PURGE THE FIELD";
                GameEvents.Banner?.Invoke(provinceName.ToUpperInvariant(), "Purge the field. Approach a patrol to engage it.");
                OpeningBegin();
                GameState.SurgeActive = false;
                return;
            }
            bool willRound = PackRules == null && ActsOn && !NoRounds && !stronghold && !FieldPlaces.Off && FindAnyObjectByType<BattleMarkers>() is BattleMarkers bmk && bmk.placeSlots.Count(t => t) >= 6;   // round 32: The Rounds' opening line (spec section 5)
            GameEvents.Banner?.Invoke(provinceName.ToUpperInvariant(), stronghold ? "The Pale Regent holds the Keep. Break his three banners, then kill him."
                : PackRules != null ? "Purge the field. Walk up to a pack to fight it."
                : willRound ? (lordDuel ? "Hold the field until the Lord comes. Fight at the lit ground." : "Hold the field for six minutes. Fight at the lit ground.")
                : "Hold the field until the " + (Host ? "demons stop coming." : "dead stop rising."));
            OpeningBegin();   // round 39 seam: the Opening lane's quiet start (BattleOpening.cs)
            openField = !NoOpenTune && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Battle_GallowsHeath";   // round 32 (Gallows Heath tune)
            RoundsPrepare();   // also clears the previous field's published grounds
            if (PackRules != null && rounds) { rounds = false; FieldPlaces.PlanHook = null; }
            // Places creates its camp bodies. Wait for the first accepted opening tick.
            PublishPlan();
        }

        public static void After(float seconds, Action a)
        {
            if (I) I.timers.Add((Time.time + seconds, a, Hero.AutomaticSkillTick || I.resolvingCarriedSkill));
        }

        internal bool HiddenFromCarriedSkill(Enemy e)
        {
            if (!resolvingCarriedSkill) return false;
            if (!GM.I || !GM.I.cam) return true;
            var chest = GM.I.cam.WorldToViewportPoint(e.Pos + Vector3.up * 1.25f);
            return chest.z <= 0 || chest.x < 0 || chest.x > 1 || chest.y < 0 || chest.y > 1;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            RestoreHeraldFrameLimit();
            FxPool.Tick();
            // A piercing bolt can travel past its target and a spike lands after the cast.
            // A stray automatic impact must not start a second fight outside the camera.
            resolvingCarriedSkill = Abilities.On || !Hero.Manual;
            try { ZoneFx.TickAll(); Missile.TickAll(dt); }
            finally { resolvingCarriedSkill = false; }
            for (int i = timers.Count - 1; i >= 0; i--)
            {
                var timer = timers[i];
                if (Time.time < timer.at) continue;
                timers.RemoveAt(i);
                resolvingCarriedSkill = timer.carriedSkill;
                try { timer.a(); }
                catch (Exception e) { Debug.LogException(e); }
                finally { resolvingCarriedSkill = false; }
            }
            if (over) { Publish(); return; }

            if (!OpeningTick(dt)) { Publish(); return; }   // round 39 seam: before wake the clock waits (BattleOpening.cs)
            time += dt;
            if (forcedLossAt >= 0 && time >= forcedLossAt) { End(false); return; }
            if (PackRules == null && (march || regent || OldThreat)) SkullReinforcements();
            if (Quiet) { Publish(); return; }
            if ((arena || march) && !regent)
            {
                GameState.ActIndex = time < BattlePlan.Act2 ? 1 : time < BattlePlan.Act3 ? 2 : 3;
                PlanEvents();
                if (march && time < surgeUntil && time >= roadSurgeNext && !InClimax && LiveBodies() < PlannedLimit)
                {
                    roadSurgeNext = time + 1f;
                    RiseAt(kHorde, EventPointOnRoad(roadSurgeForward), unpaid: true);
                }
                if (GameState.SurgeActive && time >= surgeUntil) GameState.SurgeActive = false;
            }
            if (arena) ArenaDirector(dt); else if (regent) RegentDirector(dt); else if (march) MarchDirector(dt); else if (purge) PurgeTick(dt); else Director(dt);
            if (over) { Publish(); return; }   // the Regent can open the final banked picker on this frame
            SampleNav();
            PickupTick();
            if (GameState.Flow == FlowState.Battle && !OpenPendingGift()) LevelUpGate();
            if (GameState.Flow == FlowState.Battle) PlacesTick(dt);   // round 21 (Core C): urns, shrine spots, the Reliquary, the altar, the Reaping
            Publish();
            // A picker can pause this very frame. Let the player answer before a Hold ending opens its Sigil choice.
            if (GameState.Flow == FlowState.LevelUp || GameState.SigilChoiceOpen) return;

            if (march || arena || regent) { if (orbFlying) OrbTick(dt); return; }   // a march is won at its site, an Arena at wave 20; never on a timer
            if (orbFlying) OrbTick(dt);
            if (purge)
            {
                if (purgeCleared) PurgeEnding();
                return;
            }
            if (!stronghold && time >= duration)
            {
                if (endKind == "Treasure") TreasureDirector();
                else if (endKind == "Elite") EliteDirector();
                else if (lordDuel) DuelDirector();
                else Win();
            }
            if (stronghold && bossOut && boss && !boss.Alive) Win();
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
        float TT => purge ? 0f : Mathf.Clamp01(time / Mathf.Max(1f, duration));

        int PlannedLimit => arena || regent || march && BattlePlan.Current.Army == BattlePlan.Muster
            ? crowdCap : Mathf.Min(crowdCap, BattlePlan.Current.Peak);
        int TargetAlive() => BattlePlan.Current.TargetAlive(time);
        public bool ActsOn => !OldThreat && !march;
        public int act;
        bool wardenDone, captain1, act3Done, placesStarted, broughtGuard;
        float surgeUntil = -1f, roadSurgeNext;
        bool roadSurgeForward;
        Vector3 surgeDir, announcedSurgeDir;
        Enemy warden;
        public bool shrineActive; public Vector3 shrinePos; float shrineUntil; int shrineKills, shrineNeed;
        GameObject shrineFx;
        const float ShrineRadius = 6f;

        public void GrantPick() { pendingLevels++; if (levelUpAt < 0) levelUpAt = Time.time + 0.4f; }

        void PublishPlan()
        {
            GameState.EventTimes.Clear(); GameState.EventNames.Clear();
            foreach (var beat in BattlePlan.Current.beats)
            {
                GameState.EventTimes.Add(beat.at);
                GameState.EventNames.Add(beat.Name);
            }
            GameState.SurgeActive = false;
        }

        void PublishShrine()
        {
            GameState.ShrineActive = shrineActive; GameState.ShrineKills = shrineKills; GameState.ShrineNeed = shrineNeed;
            GameState.ShrineTimeLeft = shrineActive ? Mathf.Max(0f, shrineUntil - time) : 0f;
            if (shrineActive) { GameState.HasObjectivePoint = true; GameState.ObjectivePoint = shrinePos; }
        }

        void ActsDirector()
        {
            var plan = BattlePlan.Current;
            if (!placesStarted)
            {
                placesStarted = true;
                FieldPlaces.PlanHook += plan.FilterPlaces;
                // Camping guards rise before heavy spawns unlock at 1:00/2:30.
                var heavy = kHeavy;
                kHeavy = null;
                try { BeginPlaces(); }
                finally { kHeavy = heavy; FieldPlaces.PlanHook -= plan.FilterPlaces; }
                RoundsStart();
                if (reaping != null && !plan.GuardChoice) reaping.guardOffered = true;
            }
            int nextAct = time < BattlePlan.Act2 ? 1 : time < BattlePlan.Act3 ? 2 : 3;
            if (act != nextAct)
            {
                act = GameState.ActIndex = nextAct;
                if (act == 2) GameEvents.Banner?.Invoke("ACT II", plan.beats.Any(b => b.kind == "warden") ? "The Warden comes" : purge ? "Purge the field" : "Hold the field");
                if (act == 3) GameEvents.Banner?.Invoke("ACT III", purge ? "The captain comes" : "Hold until the end");
            }
            if (rounds) RoundsTick();
            PlanEvents();
            // Reaping offers its optional guard on the picker. Leave two real slots before it can open.
            if (reaping != null && !reaping.guardOffered && time >= Reaping.From) MakeRoom(2);
            if (plan.Army == BattlePlan.Flood && time >= BattlePlan.Act2) wardenDone = true;
            if (warden)
            {
                if (warden.Alive) GameState.Boss01 = Mathf.Clamp01(warden.hp / warden.maxHp);
                else
                {
                    Vector3 c = warden.Pos; warden = null;
                    GameState.Boss01 = -1f; GameState.BossName = null;
                    bool piece = chestReady;
                    WardenChest(c, Flat((Hero.I ? Hero.I.transform.position : centre) - c));
                    if (Hero.I) Hero.I.RefillFlask(Hero.I.FlasksMax);
                    GameEvents.Banner?.Invoke("THE WARDEN FALLS", piece ? "Gear and a full flask" : "A full flask");
                }
            }
            if (GameState.SurgeActive && time >= surgeUntil) GameState.SurgeActive = false;
            ShrineTick();
            PublishShrine();
        }

        void PlanEvents()
        {
            foreach (var beat in BattlePlan.Current.beats)
            {
                if (beat.complete || time < beat.at - BattlePlan.HeraldLead) continue;
                if (PackRules != null && beat.kind == "captain")
                {
                    if (time < beat.at) continue;
                    AnnounceFieldCaptain(beat);
                    continue;
                }
                if (rounds && beat.source == "table" && beat.kind is ("captain" or "shrine" or "warden" or "elites"))
                { beat.complete = true; continue; }
                if (beat.HasHerald && beat.heraldAt < 0)
                {
                    if (beat.kind == "captain" && CaptainSlotsUsed() >= 4) continue;
                    beat.where = EventPoint(beat);
                    beat.heraldAt = time;
                    GameEvents.Herald?.Invoke(beat.kind, beat.where);
                    AutoPilot.I?.PlanHerald(this, beat);
                }
                if (beat.HasHerald ? WaitingForArrival(beat.heraldAt + BattlePlan.HeraldLead) : time < beat.at) continue;
                if (beat.kind == "lord") continue; // the duel owns the entrance
                beat.complete = true;
                int before = spawnTotal;
                RunBeat(beat);
                AutoPilot.I?.PlanEvent(this, beat, spawnTotal - before);
            }
        }

        // A long render frame can otherwise step straight over an announced arrival.
        // Limit only the incoming simulation frame that could cross it. All actors and
        // the proof observe the same Unity delta, including after a pause or a hitch.
        float savedHeraldFrameLimit;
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

        int CaptainSlotsUsed()
        {
            int used = 0;
            foreach (var e in Enemy.All) if (e && e.Alive && e.kind == kCaptain) used++;
            foreach (var b in BattlePlan.Current.beats)
                if (!b.complete && b.kind == "captain" && b.heraldAt >= 0) used++;
            return used;
        }

        Vector3 EventPoint(BattlePlan.Beat beat)
        {
            Vector3 hp = Hero.I ? Hero.I.transform.position : heroStart;
            if (march)
            {
                if (beat.kind == "surge") roadSurgeForward = surgeDir == default;
                return EventPointOnRoad(beat.kind != "surge" || roadSurgeForward);
            }
            if (beat.kind == "shrine") return ShrinePoint(beat.source == BattlePlan.RestlessShrine);
            if (beat.kind == "lord")
            {
                duelCentre = OpenCentre();
                Vector3 away = FlatV(duelCentre - hp);
                return duelCentre + away * 5f;
            }
            if (beat.kind == "surge")
            {
                announcedSurgeDir = surgeDir == default ? (BattlePlan.Current.TwoSides ? Vector3.right : FlatV(heroStart - centre)) : -surgeDir;
                return hp + announcedSurgeDir * 24f;
            }
            return RingPoint(hp, out var p) ? p : captainSpot;
        }

        Vector3 EventPointOnRoad(bool ahead)
        {
            Vector3 p = PointAt(Mathf.Clamp(heroS + (ahead ? 13f : -13f), 0, routeLen), out _);
            if (nav != null && nav.Snap(p, 4f, out var walk)) return walk;
            return p;
        }

        Enemy RiseAt(EnemyKind kind, Vector3 p, float hp = 1f, bool unpaid = false)
        {
            Horde.NextTell = .8f;
            var e = horde.Spawn(kind, p, Look(p), true, HpMul() * hp, DmgMul());
            if (e && unpaid)
            {
                e.xpWorth = 0;
                if (e.kind == kCaptain) AutoPilot.I?.PlanUnpaidCaptain(this, e);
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
            int excess = LiveBodies() + count - PlannedLimit;
            if (excess <= 0) return;
            Vector3 hp = Hero.I ? Hero.I.transform.position : centre;
            foreach (var e in Enemy.All.Where(e => e && e.Alive && !e.kind.captain && !e.kind.elite && !e.kind.boss && !e.kind.warden && !PlaceDormant(e, float.MaxValue))
                .OrderByDescending(e => e.kind == kHorde).ThenByDescending(e => (e.Pos - hp).sqrMagnitude).Take(excess).ToArray()) horde.Despawn(e);
        }

        void RunBeat(BattlePlan.Beat beat)
        {
            var plan = BattlePlan.Current;
            switch (beat.kind)
            {
                case "captain":
                    bool wedge = !broughtGuard && plan.Event == BattlePlan.CaptainsGuard;
                    MakeRoom(wedge ? 9 : 1);
                    if (wedge) broughtGuard = true; // the planned captain owns this wedge, including on a March
                    if (RiseAt(kCaptain, beat.where, unpaid: beat.source == "skull" || beat.source == BattlePlan.TwoCaptains))
                    {
                        captainOut = captain1 = true;
                        GameEvents.Banner?.Invoke("THE CAPTAIN RISES", kCaptain.name);
                        if (wedge) SpawnWedge(beat.where, 8);
                    }
                    else if (wedge) broughtGuard = false;
                    break;
                case "shrine": OpenShrineAt(beat.where); break;
                case "warden":
                    wardenDone = eliteOut = true;
                    int guards = openField && depth >= 3 ? 6 : 8;
                    MakeRoom(guards + 1);
                    Horde.NextEntrance = Host ? 2 : 1;
                    warden = RiseAt(kWarden, beat.where, 2f);
                    if (warden)
                    {
                        warden.specialAt = float.MaxValue; warden.walkUntil = Time.time + 4.8f;
                        SpawnWedge(beat.where, guards);
                        GameState.BossName = "The Warden"; GameState.Boss01 = 1f;
                    }
                    GameEvents.Banner?.Invoke("THE WARDEN RISES", "His guard comes with him");
                    break;
                case "surge":
                    surgeDir = march ? FlatV(beat.where - (Hero.I ? Hero.I.transform.position : heroStart)) : announcedSurgeDir;
                    surgeUntil = time + 30f;
                    GameState.SurgeFrom = beat.where; GameState.SurgeActive = true;
                    string fx = Host && Library.Fx("spawn_edge_banner_cinder") ? "spawn_edge_banner_cinder" : "spawn_edge_banner";
                    if (Library.Fx(fx)) for (int i = 0; i < 7; i++) After(i * 4f, () => { if (!over) FxPool.Play(fx, beat.where, Look(beat.where), 1f, 4.2f); });
                    GameEvents.Banner?.Invoke(Host ? "THE DEMONS CHARGE" : "THE DEAD CHARGE", "Hold them back");
                    break;
                case "heavy": case "elites": case "runners": case "rangers": case "wraiths":
                    var k = beat.kind switch { "elites" => kElite, "runners" => kRunner, "heavy" => ArenaBigBruteLook(Host, kHeavy),
                        "wraiths" => kArcher2, _ => kArcher };
                    if (k == null) break;
                    MakeRoom(beat.count);
                    if (!beat.HasHerald) beat.where = EventPoint(beat);
                    var pos = beat.where;
                    for (int i = 0; i < beat.count; i++)
                    {
                        var offset = Quaternion.Euler(0, i * 137f, 0) * Vector3.forward * (i == 0 ? 0 : 1f + i * .25f);
                        var q = pos + offset;
                        if (nav != null && !nav.Snap(q, 2f, out q)) q = pos;
                        RiseAt(k, q, unpaid: beat.source == "skull" || arena || march);
                    }
                    if (beat.kind == "elites") GameEvents.Banner?.Invoke(beat.count == 1 ? "AN ELITE RISES" : "TWO ELITES RISE", k.name);
                    break;
            }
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
                RiseAt(kHorde, q, unpaid: arena || march);
            }
        }

        Vector3 ShrinePoint(bool extra)
        {
            Vector3 hp0 = Hero.I ? Hero.I.transform.position : centre;
            Vector3 best = centre; float bestScore = float.MinValue;
            Vector3 spot = centre;
            bool atSpot = !extra && FixedShrine(out spot);
            if (atSpot) best = spot;   // round 21 (Core C): the shrine wakes at its fixed spot
            for (int i = 0; !atSpot && i < 24; i++)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2f, r = UnityEngine.Random.Range(20f, 24f);
                Vector3 p = hp0 + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r;
                // round 18: anywhere the hero can walk (the old 0.85 x field disc kept shrines off most of a march road)
                if (nav != null)
                {
                    if (!nav.Snap(p, 2f, out p) || !nav.Reached(p)) continue;
                    if (extra && places && places.shrines.Any(s => (s.pos - p).sqrMagnitude < 64f)) continue;
                    int open = 0; for (int k = 0; k < 12; k++) { float b = k / 12f * Mathf.PI * 2f; if (nav.IsWalk(p + new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b)) * ShrineRadius * 0.8f)) open++; }
                    float sc = -Mathf.Abs((p - hp0).magnitude - 22f) + open;
                    if (sc > bestScore) { bestScore = sc; best = p; }
                    continue;
                }
                Vector3 off = p - centre; off.y = 0;
                if (off.magnitude > fieldRadius * 0.85f) { p = centre + off.normalized * fieldRadius * 0.85f; }
                if (!Physics.Raycast(p + Vector3.up * 6f, Vector3.down, out var hit, 14f, Horde.GroundMask, QueryTriggerInteraction.Ignore)) continue;
                if (Mathf.Abs(hit.point.y - hp0.y) > 2.5f) continue;
                float score = -Mathf.Abs((hit.point - hp0).magnitude - 22f);
                if (score > bestScore) { bestScore = score; best = hit.point; }
            }
            if (extra && places)
            {
                var shrine = new FieldPlaces.Place();
                shrine.view.id = places.all.Count == 0 ? 1 : places.all.Max(p => p.view.id) + 1;
                shrine.view.kind = "shrine"; shrine.view.state = "dark"; shrine.view.label = "Shrine"; shrine.view.pos = best;
                places.shrines.Add(shrine); places.all.Add(shrine);
            }
            return best;
        }

        void OpenShrineAt(Vector3 best)
        {
            shrinePos = best; shrineActive = true; shrineUntil = time + 45f; shrineKills = 0; shrineNeed = depth >= 3 ? 30 : 25;
            // round 18: VFX's shrine circle (authored at the 6 m radius) when it exists; the duel ring stands in until then
            Vector3 camFwd = Camera.main ? Camera.main.transform.forward : Vector3.forward; camFwd.y = 0; if (camFwd.sqrMagnitude < 0.01f) camFwd = Vector3.forward;
            shrineFx = Library.Fx("shrine_circle") ? FxPool.Play("shrine_circle", shrinePos + Vector3.up * 0.03f, Quaternion.LookRotation(camFwd.normalized), 1f, 47f)
                : FxPool.Play("duel_ring", shrinePos + Vector3.up * 0.03f, Quaternion.identity, ShrineRadius / 14f, 47f);
            GameEvents.Banner?.Invoke("A SHRINE WAKES", gifts.Held.Count < 2 ? $"Kill {shrineNeed} inside its circle for a gift" : $"Kill {shrineNeed} inside its circle to refill your flasks");
        }

        void ShrineTick()
        {
            if (!shrineActive) return;
            if (shrineFx) Gravemarch.FX.GMFxDrive.ShrineFill(shrineFx, shrineKills / (float)Mathf.Max(1, shrineNeed));   // round 18: VFX's progress ring
            if (shrineKills >= shrineNeed)
            {
                shrineActive = false; GameState.HasObjectivePoint = false;
                if (shrineFx) { var rot = shrineFx.transform.rotation; FxPool.Stop(shrineFx, 0f); if (Library.Fx("shrine_circle_end")) FxPool.Play("shrine_circle_end", shrinePos + Vector3.up * 0.03f, rot, 1f, 1.5f); }
                FxPool.Play("lord_sigil_take", shrinePos + Vector3.up * 0.6f, Quaternion.identity, 1f, 2f);
                giftPending = gifts.Held.Count < 2;
                if (!giftPending && Hero.I) Hero.I.RefillFlask(Hero.I.FlasksMax);
                GameEvents.Banner?.Invoke("THE SHRINE IS YOURS", giftPending ? "Choose a gift" : "Your flasks are full");
            }
            else if (time >= shrineUntil)
            {
                shrineActive = false; GameState.HasObjectivePoint = false;
                if (shrineFx) { var rot = shrineFx.transform.rotation; bool vfx = Library.Fx("shrine_circle_fade"); FxPool.Stop(shrineFx, vfx ? 0f : 0.5f); if (vfx) FxPool.Play("shrine_circle_fade", shrinePos + Vector3.up * 0.03f, rot, 1f, 1.2f); }
                if (!rounds) GameEvents.Banner?.Invoke("THE SHRINE FADES", $"{shrineKills} of {shrineNeed}");   // round 32: UI's shrine_failed line says it
            }
        }

        // ------------------------------------------------------------------ round 19: the Warden's chest piece (brief r19_gear, section 2)

        public bool chestReady;                       // GM: this province's Warden carries a piece (not yet taken)
        public static System.Action GearPickup;       // GM: keep it (equip if the slot is empty)
        /// PickupActive: the piece is out of the chest and not yet taken (GM pays it at the battle's end, win or lose, if so).
        public bool PickupActive; public Vector3 PickupPos;
        GameObject pickupFx;
        // round 21 (GM sets these with chestReady): the Warden's piece, for VFX's colour and the model that drops; the
        // vault's best offer, for the colour of the light in its chest
        public string chestItem = ""; public int chestRarity, vaultRarity; public Domain? chestDomain;
        /// Round 21 test: -wardenat S brings the Warden (and his chest) at S seconds instead of 3:00.
        static readonly float WardenArg = float.TryParse(ArgOf("-wardenat") ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var wa) ? wa : -1f;   // round 39 seam: the plan holds the time; -wardenat overrides it
        static string ArgOf(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i < a.Length - 1 ? a[i + 1] : null; }

        /// Round 21 (owner: "the chest needs to open with an effect, the item drops down and it will automatically be picked
        /// up by the player, so the player knows he looted something. after that, the chest needs to fade out"). VFX's
        /// GMFxLoot runs the chest (docs/vfx_state_r21.md): the lid bursts open at 0.12 s, the piece rises out and lands
        /// 1.6 m toward the hero at 1.1 s in its rarity beam, flies to him at 1.75 s and is taken at 2.03 s (the pickup
        /// notice, the hero's look if the slot was empty), the chest dissolves from 2.3 s to 3.75 s. No walking needed.
        /// With no piece the chest still opens and fades.
        /// Round 21 (lead, after the clips): the chest comes 1.0 s after the Warden falls, so his death burst does not cover the
        /// lid; level-up cards that would pop meanwhile wait (queued, not dropped) until the piece is taken.
        public const float ChestDelay = 1.0f;
        float cardHoldUntil = -1f;
        void WardenChest(Vector3 c, Vector3 toHero)
        {
            Vector3 face = toHero.sqrMagnitude > 0.01f ? toHero.normalized : Vector3.forward;
            var rot = Quaternion.LookRotation(face);
            bool vfx = Library.Fx("chest_open");
            if (!chestReady)
            {
                cardHoldUntil = Time.time + ChestDelay + 0.8f;   // the lid opens, then the pick
                After(ChestDelay, () =>
                {
                    c = ClearSpot(c);
                    GMAudio.Play("chest", c);
                    if (vfx) { var ch = Gravemarch.FX.GMFxLoot.Open(c, rot, 0, null, ChestScale); After(Gravemarch.FX.GMFxLoot.FadeAt, () => Gravemarch.FX.GMFxLoot.Fade(ch, 0, null)); }
                    else FxPool.Play("chest", c, rot, 1.4f, 4f);
                    FxPool.Play("lord_sigil_take", c + Vector3.up * 0.6f, Quaternion.identity, 1f, 2f);
                });
                return;
            }
            chestReady = false;
            PickupActive = true;   // from now on the piece is owed (GM pays it at the end if the battle ends first)
            PickupPos = c + face * 1.6f;
            // held until the piece is taken (TakeChestPiece); the cap only matters if something goes wrong
            cardHoldUntil = Time.time + ChestDelay + Gravemarch.FX.GMFxLoot.PickupAt + Gravemarch.FX.GMFxLoot.StreakTime + 1.2f;
            After(ChestDelay, () => { if (!over && PickupActive) PickupPos = LootChest(c, face, chestRarity, chestDomain, chestItem, TakeChestPiece); });
        }

        /// Round 21 (Core B): ANY chest in battle with a piece in it (the Warden's; Core C's Reliquary): opens with VFX's
        /// effect, drops the piece 1.6 m toward the hero in its rarity colour, flies it to him on its own and calls `taken`
        /// (about 2.0 s after this call; grant the piece there), then the chest fades (gone by about 3.75 s). Returns where the
        /// piece lands. `taken` runs exactly once, also if the effect cannot call back (no model): a guard 0.8 s later.
        /// Before VFX's prefabs are in the library: the old prop and the Sigil orb, taken after the same beat.
        public Vector3 LootChest(Vector3 c, Vector3 toHero, int rarity, Domain? domain, string itemId, Action taken)
        {
            Vector3 c0 = c; c = ClearSpot(c);   // round 21 (lead): never behind a prop
            GMAudio.Play("chest", c);
            toHero += c0 - c;   // still faces the hero from where it now stands
            toHero.y = 0; Vector3 face = toHero.sqrMagnitude > 0.01f ? toHero.normalized : Vector3.forward;
            var rot = Quaternion.LookRotation(face);
            Vector3 land = c + face * 1.6f;
            if (nav != null && nav.Snap(land, 2f, out var sp)) land = sp;
            land.y = Horde.GroundY(land, c.y);
            bool done = false;
            void Take() { if (done) return; done = true; try { taken?.Invoke(); } catch (Exception e) { Debug.LogException(e); } }
            float at = Gravemarch.FX.GMFxLoot.PickupAt + Gravemarch.FX.GMFxLoot.StreakTime;
            if (Library.Fx("chest_open"))
            {
                Gravemarch.FX.GMFxLoot.Loot(c, rot, Hero.I ? Hero.I.transform : null, rarity, domain, ItemModel(itemId), land, Take, ChestScale);
                After(at + 0.8f, Take);
            }
            else
            {
                FxPool.Play("chest", c, rot, 1.4f, 4f);
                var orb = FxPool.Play("lord_sigil_orb", land + Vector3.up * 0.9f, Quaternion.identity, 1f, 4f);
                After(at, () => { if (orb) FxPool.Stop(orb, 0.2f); FxPool.Play("lord_sigil_take", (Hero.I ? Hero.I.transform.position : land) + Vector3.up * 1.2f, Quaternion.identity, 1f, 2f); Take(); });
            }
            return land;
        }

        /// Round 21 (lead): the chest's size, 1.35 from the war-table zoom (above 0.6) so it reads in a crowd, else 1.
        static float ChestScale => CameraRig.I && CameraRig.I.Zoom01 > 0.6f ? 1.35f : 1f;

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

        /// The Warden's piece reaches the hero: kept (GM: equipped if the slot is empty, the pickup notice).
        void TakeChestPiece()
        {
            if (!PickupActive) return;
            PickupActive = false; cardHoldUntil = -1f;
            GearPickup?.Invoke();
        }

        /// The model that drops out of the chest: the weapon's own look, a gear family's first part, nothing for a trinket
        /// (VFX shows a cloth bundle then).
        static GameObject ItemModel(string id)
        {
            var d = GearTable.Get(id); var gl = GearLooks.I;
            if (d == null || gl == null || string.IsNullOrEmpty(d.look) || d.slot == GearSlot.Trinket) return null;
            if (d.slot == GearSlot.Weapon) return gl.Weapon(d.look)?.prefab;
            var f = gl.Find(d.look); return f != null && f.parts.Count > 0 ? f.parts[0] : null;
        }

        void PickupTick() { }   // round 21: no walk-over any more (LootChest takes the piece on its own)

        public void ShrineKill(Enemy e)
        {
            if (!shrineActive || !e) return;
            Vector3 d = e.Pos - shrinePos; d.y = 0;
            if (d.magnitude <= ShrineRadius) shrineKills++;
        }

        void Director(float dt)
        {
            if (!horde || duelPhase > 0 || endPhase > 0 && (endKind != "Elite" || endPhase > 1)) return;
            if (PackRules != null)
            {
                ActsDirector(); // clock, sky, shrine, Reaping and the normal ending
                RefillField();
                peakAlive = Mathf.Max(peakAlive, LiveBodies());
                peakTarget = PackRules.cap;
                return;
            }
            if (ActsOn) ActsDirectorFrame(dt);
            else
            {
                if (!placesStarted) { placesStarted = true; BeginPlaces(); RoundsStart(); }
                OldDirector(dt);
            }
        }

        void ActsDirectorFrame(float dt)
        {
            ActsDirector();
            int alive = LiveBodies();
            int target = Mathf.Min(crowdCap, TargetAlive());
            if (reaping != null && !reaping.guardOffered && time >= Reaping.From) target = Mathf.Min(target, PlannedLimit - 2);
            if (BattlePlan.Current.TwoSides)
            {
                if (!firstGroup || alive <= target - 3)
                {
                    int room = firstGroup ? Mathf.Min(PlannedLimit, target + 3) - alive : PlannedLimit - alive;
                    if (room >= 5)
                    {
                        if (SpawnGroup(Mathf.Min(UnityEngine.Random.Range(5, 9), room))) firstGroup = true;
                    }
                }
            }
            else
            {
                float rate = (time < 30f ? 6f : 15f) * (1f + .2f * DK) * (time < surgeUntil ? 2f : 1f);
                spawnAcc = alive < target ? Mathf.Min(8f, spawnAcc + rate * dt) : 0f;
                while (spawnAcc >= 1f && alive < target)
                {
                    spawnAcc--;
                    spawningAmbient = true;
                    try { SpawnOne(UnityEngine.Random.value < .4f); }
                    finally { spawningAmbient = false; }
                    alive = LiveBodies();
                }
            }
            peakAlive = Mathf.Max(peakAlive, LiveBodies());
            peakTarget = Mathf.Max(peakTarget, target);
        }

        bool firstGroup;
        int groupSide;
        bool SpawnGroup(int n)
        {
            Vector3 hp = Hero.I ? Hero.I.transform.position : heroStart;
            Vector3 dir = time < surgeUntil ? surgeDir : (++groupSide % 2 == 0 ? Vector3.left : Vector3.right);
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            // Both approach sectors stay fixed in world space. Try the opposite sector if a wall closes this one.
            for (int attempt = 0; attempt < (time < surgeUntil ? 1 : 2); attempt++, dir = -dir)
                for (int j = 0; j < 18; j++)
                {
                    float r = UnityEngine.Random.Range(14f, 25f);
                    Vector3 p = hp + dir * r + side * UnityEngine.Random.Range(-6f, 6f);
                    if (!Usable(hp, ref p, r)) continue;
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 q = p + side * (i % 3 - 1) * 1.1f + dir * (i / 3) * 1.2f;
                        if (!Usable(hp, ref q, (q - hp).magnitude)) q = p;
                        RiseAt(kHorde, q);
                    }
                    return true;
                }
            return false;
        }

        void OldDirector(float dt)
        {
            float target = TargetAlive();
            // round 13b: the abilities kill about 4-5 a second, so at 5/s the crowd never reached its target (peak 60 of 75)
            float rate = (time < 30f ? 3f : 10f) * (1f + 0.2f * DK);
            if (horde.Alive < target) { spawnAcc += rate * dt; while (spawnAcc >= 1f && horde.Alive < target) { spawnAcc -= 1f; SpawnOne(UnityEngine.Random.value < 0.4f); } }

            if (!captainOut && time >= Mathf.Max(60f, 120f - 15f * DK))
            {
                captainOut = true;
                var c = horde.Spawn(kCaptain, captainSpot, Look(captainSpot), true, HpMul(), DmgMul());
                GameEvents.Banner?.Invoke("THE CAPTAIN RISES", kCaptain.name);
            }
            if (!eliteOut && time >= Mathf.Max(100f, 165f - 15f * DK))
            {
                eliteOut = true;
                Vector3 p = graves.Length > 0 ? graves.OrderByDescending(g => (g - (Hero.I ? Hero.I.transform.position : centre)).sqrMagnitude).First() : captainSpot;
                horde.Spawn(kElite, p, Look(p), true, HpMul(), DmgMul());
                GameEvents.Banner?.Invoke("AN ELITE RISES", kElite.name);
            }
            peakAlive = Mathf.Max(peakAlive, horde.Alive); peakTarget = Mathf.Max(peakTarget, target);
            if (stronghold && !bossOut && time >= 150f)
            {
                bossOut = true;
                boss = horde.Spawn(EnemyKind.Colossus, captainSpot, Look(captainSpot), true, 1f + 0.15f * tier, DmgMul());
                GameState.BossName = EnemyKind.Colossus.name;
                GameState.ObjectiveText = "SLAY THE PALE REGENT";
                GameEvents.Banner?.Invoke("THE PALE REGENT STANDS ALONE", EnemyKind.Colossus.name);
                CameraRig.BossArena = true;
            }
            if (boss) GameState.Boss01 = boss.Alive ? Mathf.Clamp01(boss.hp / boss.maxHp) : 0f;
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
        float DmgMul() => ThreatDamage(DK, TT) * TierDmg * PactDmg * (openField ? OpenFieldDamage : 1f);   // round 32: x0.85 on open ground (Gallows Heath); round 19: x0.82 at step 0 with the start cut; round 21 (Core C): PactDmg (the altar)
        float DuelDmg() => Progression.LordBlows(taken) * TierDmg * PactDmg;

        // ------------------------------------------------------------------ round 18 (brief A): where bodies appear

        public NavGrid nav; public int solidProps, gapWalls;
        readonly List<Vector3> sources = new();      // Pale Court: graves, tombs, bone piles, crypt doors on the field (and the grave markers)
        int spawned, spawnedOnScreen;
        public int fileSpawns, sourceSpawns, ringSpawns, fallbackSpawns;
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

        void FindSources()
        {
            sources.Clear();
            if (Host) return;   // the Host comes through fire rifts (temporary, on the ring) and marches in
            foreach (var g in graves) sources.Add(g);
            string[] names = { "Tomb", "Grave", "Bone_Pile", "Skull_Pile", "Crypt", "Coffin" };
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                string n = tr.name; bool hit = false;
                foreach (var k in names) if (n.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) { hit = true; break; }
                if (!hit || !tr.GetComponent<MeshRenderer>() || tr.GetComponentInParent<Enemy>()) continue;
                var q = tr.position;
                if (nav != null && !nav.Snap(q, 2f, out q)) continue;
                bool near = false; foreach (var o in sources) if ((o - q).sqrMagnitude < 9f) { near = true; break; }
                if (!near) sources.Add(q);
                if (sources.Count >= 60) break;
            }
            Debug.Log($"[Battle] spawn sources: {sources.Count} (grave markers, tombs, bone piles, crypts)");
        }

        void SpawnOne(bool fromGrave)
        {
            Vector3 hp = Hero.I ? Hero.I.transform.position : heroStart;
            bool surge = !OldThreat && time < surgeUntil;
            Horde.NextTell = surge ? 0.6f : 0.8f;
            bool tellRoom = horde.LiveTells < 12;
            spawned++;
            if (RoundsGateSpawn(out var gsp)) { horde.Spawn(HordeKind(), gsp, Look(gsp), false, HpMul(), DmgMul()); return; }   // round 32: the last surge through the gate
            if (OldThreat || Hero.LegacyAnim) { OldSpawnOne(fromGrave, hp); return; }
            // the Cinder Host: about a third of the bodies march in from beyond the edge in files of 4-6 (no rift)
            if (Host && UnityEngine.Random.value < (surge ? 0.3f : 0.09f))
            {
                if (OffScreenPoint(hp, 5f, 9f, out var fp, surge ? surgeDir : default, 0.8f))
                {
                    Vector3 back = fp - hp; back.y = 0; back.Normalize();
                    Vector3 side = Vector3.Cross(Vector3.up, back);
                    int n = Mathf.Min(UnityEngine.Random.Range(4, 7), Mathf.Max(0, Mathf.Min(TargetAlive(), crowdCap) - LiveBodies()));
                    for (int i = 0; i < n; i++)
                    {
                        var q = fp + back * (1.4f * i) + side * (i % 2 == 0 ? 0.35f : -0.35f);
                        if (!Usable(hp, ref q, (q - hp).magnitude)) continue;
                        horde.Spawn(HordeKind(), q, Look(q), false, HpMul(), DmgMul());
                        fileSpawns++;
                    }
                    return;
                }
            }
            // in view only at a source 14 m or more away, about one spawn in five, always with the tell
            if (sources.Count > 0 && tellRoom && spawnedOnScreen * 5 < spawned && !surge)
            {
                for (int t = 0; t < 6; t++)
                {
                    var q = sources[UnityEngine.Random.Range(0, sources.Count)];
                    float d = (q - hp).magnitude; if (d < MinSpawnDist || d > 30f) continue;
                    var j = UnityEngine.Random.insideUnitCircle * 1.2f; q += new Vector3(j.x, 0, j.y);
                    if (!Usable(hp, ref q, d) || (q - hp).magnitude < MinSpawnDist) continue;
                    horde.Spawn(HordeKind(), q, Look(q), true, HpMul(), DmgMul());
                    spawnedOnScreen++; sourceSpawns++;
                    return;
                }
            }
            // the rest: just off-screen (3-8 m past the view edge); the surge from its one edge
            if (OffScreenPoint(hp, 3f, 8f, out var rp, surge ? surgeDir : default, 0.8f))
            {
                horde.Spawn(HordeKind(), rp, Look(rp), tellRoom, HpMul(), DmgMul());
                ringSpawns++;
                return;
            }
            if (surge)
            {
                // Narrow roads may have no offscreen point on the announced side. Keep that sector.
                for (int i = 0; i < 8; i++)
                {
                    var d = Quaternion.Euler(0, UnityEngine.Random.Range(-28f, 28f), 0) * surgeDir;
                    float r = UnityEngine.Random.Range(14f, 23f); var p = hp + d * r;
                    if (!Usable(hp, ref p, r)) continue;
                    horde.Spawn(HordeKind(), p, Look(p), true, HpMul(), DmgMul());
                    break;
                }
                return;
            }
            if (nav != null && nav.RandomReached(hp, 18f, 32f, out var fb) && (fb - hp).magnitude >= MinSpawnDist)
            {
                horde.Spawn(HordeKind(), fb, Look(fb), true, HpMul(), DmgMul());
                fallbackSpawns++;
                return;
            }
            OldSpawnOne(fromGrave, hp);
        }

        /// The round-17 picker (for -oldthreat, legacy animation, and when nothing else fits).
        void OldSpawnOne(bool fromGrave, Vector3 hp)
        {
            Vector3 p;
            if (!fromGrave && !Hero.LegacyAnim && OffScreenPoint(hp, 0f, 4f, out var rp)) { horde.Spawn(HordeKind(), rp, Look(rp), false, HpMul(), DmgMul()); return; }
            var src = fromGrave && graves.Length > 0 ? graves : edge;
            if (src.Length == 0) { float a = UnityEngine.Random.value * Mathf.PI * 2; p = centre + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * fieldRadius * 0.9f; }
            else
            {
                p = src[UnityEngine.Random.Range(0, src.Length)];
                for (int i = 0; i < 4 && (p - hp).sqrMagnitude < 81f; i++) p = src[UnityEngine.Random.Range(0, src.Length)];
                if ((p - hp).sqrMagnitude < 49f) { fromGrave = false; p = edge.Length > 0 ? edge[UnityEngine.Random.Range(0, edge.Length)] : p; }
            }
            var j = UnityEngine.Random.insideUnitCircle * (fromGrave ? 1.2f : 2.5f);
            p += new Vector3(j.x, 0, j.y);
            if (nav != null && nav.Snap(p, 3f, out var sp)) p = sp;
            horde.Spawn(HordeKind(), p, Look(p), fromGrave, HpMul(), DmgMul());
        }

        /// Necromancer's summon: n skeletons claw out of the ground round a point.
        public void Raise(Vector3 at, int n, float r)
        {
            if (purge || PackRules != null) return;
            if (!OldThreat) n = Mathf.Min(n, Mathf.Max(0, PlannedLimit - LiveBodies()));
            Raise(at, n, r, false);
        }

        // A captain raises his wave on walkable arcs around himself. Validate a
        // whole call before spending it so a wall or the hero cannot eat a summon.
        bool Raise(Vector3 at, int n, float radius, bool captainCall)
        {
            var arc = captainCall ? new List<Vector3>(n * 4) : null;
            if (captainCall)
            {
                var hero = Hero.I.transform.position;
                float phase = UnityEngine.Random.value * Mathf.PI * 2f;
                for (int i = 0; i < n * 4; i++)
                {
                    float a = phase + i * (2f * Mathf.PI / (n * 4));
                    var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    for (int ring = 0; ring < 3; ring++)
                    {
                        var p = at + dir * (radius - .8f * ring);
                        if (!nav.IsWalk(p) || !nav.Reached(p) || !PurgeBodyFits(p) ||
                            Flat(p - hero).sqrMagnitude < 2.75f * 2.75f || !nav.Clear(at, p)) continue;
                        p.y = nav.Height(p, at.y);
                        arc.Add(p); break;
                    }
                }
                if (arc.Count == 0) return false;
            }
            // Draw the front rank from around the ring as the wave rises.
            int guardStride = Mathf.Max(1, n / purgeGuardRank.Length);
            for (int i = 0; i < n; i++)
            {
                Vector3 p;
                if (captainCall) p = arc[i * arc.Count / n];
                else
                {
                    float angle = i * 2f * Mathf.PI / n + UnityEngine.Random.value;
                    p = at + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * radius;
                    if (nav != null && !nav.Snap(p, 2f, out p)) continue;
                }
                var e = RiseAt(kHorde, p);
                if (captainCall)
                {
                    if (!e) throw new InvalidOperationException("Missing Purge summon");
                    e.xpWorth = PackRules.soldierXp;
                    e.purgeMarchGroup = callsRaised + 1;
                    if (i % guardStride == 0) EnlistPurgeGuard(e);
                    if (AutoPilot.I) nearestCallBody = Mathf.Min(nearestCallBody, Flat(e.Pos - Hero.I.transform.position).magnitude);
                }
            }
            return true;
        }

        // ------------------------------------------------------------------ kills, XP, level-ups

        public static void OnEnemyKilled(Enemy e)
        {
            var b = I;
            if (b && b.purge && !b.over && !b.sweeping) b.PurgeDeath(e);
            if (b && !b.over && !b.sweeping && !Quiet && e.pack != null) b.FieldBodyKilled(e);
            if (b && !b.over && !b.sweeping) { Abilities.OnKill(e); Hero.I?.KillCredit(e); Relics.OnKill(e); }   // round 19: relics   // round 11 (also in clip capture)
            if (!b || b.over || Quiet || b.sweeping) return;     // the end-of-battle sweep (and the recede) is not kills
            GMAudio.Death(e);
            if (e.pursuer) PursuerKills++;   // round 23: the Pursuit gives nothing (KillXp), counted for the autotest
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
                b.ShrineKill(e);   // round 17
                int gain = b.RoundsXp(e, b.KillXp(e));
                if (!b.march && !b.arena && !b.regent) gain = b.HoldDepthXp(gain);
                if (gain > 0) GMAudio.Play("pickup");
                if (b.march) { if (e.pursuer) PursuerXp += gain; else if (e.noXp) RaisedXp += gain; else RoadXp += gain; }
                b.GiveXp(gain);
            }
        }

        /// The cards wait until every enemy that died in the last moment has hit the ground: 1.2 s at least,
        /// 1.6 s at most. The battle keeps running meanwhile.
        void ArmLevelUp()
        {
            float now = Time.time;
            float land = now + 1.2f;
            lastLevelAt = now; lastKillLand = now;
            foreach (var t in recentLands) if (t > now - 0.5f) { land = Mathf.Max(land, t + 0.1f); lastKillLand = Mathf.Max(lastKillLand, t); }
            land = Mathf.Min(land, now + 1.6f);
            if (levelUpAt < 0) levelUpAt = land;
            FxPool.Play("levelup", Hero.I ? Hero.I.transform.position : centre, Quaternion.identity, 1f, 2f, default, Hero.I ? Hero.I.transform : null);
            if (Hero.I) { float gain = 12f * Mathf.Pow(1.12f, Stats.Pass("vigour")); Hero.I.HpMax += gain; Hero.I.Heal(gain); }
        }

        void LevelUpGate()
        {
            recentLands.RemoveAll(t => t < Time.time - 2f);
            if (levelUpAt < 0 || Time.time < levelUpAt || pendingLevels <= 0) return;
            if (GameState.Flow != FlowState.Battle || GameState.SigilChoiceOpen) return;
            if (Hero.I && Hero.I.Dead) return;
            if (Time.time < cardHoldUntil) return;   // round 21 (Core B): the Warden's chest is giving its piece; the card waits
            if (arena && !cardsPhase) return;        // round 26: no card during a wave; banked levels are paid in the break
            levelUpAt = -1f;
            pendingLevels--;
            GM.I?.OfferCards(null, () => { if (pendingLevels > 0) levelUpAt = Time.time + 0.25f; });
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
                GameState.ObjectiveText = endKind == "Boss" ? "THE PALE REGENT COMES" : "THE LORD COMES";
                Crumble();
                // round 9c: the duel takes the most open spot near the field centre; the hero is carried there by a Sigil step
                bool viaGate = RoundsLordGate(out var gateRing, out roundsLordAt);   // round 32: the ring just inside the open gate
                var lordBeat = BattlePlan.Current.beats.Find(b => b.kind == "lord");
                if (viaGate) duelCentre = gateRing;
                else if (lordBeat == null || lordBeat.heraldAt < 0) duelCentre = OpenCentre();
                roundsLordGate = viaGate;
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
                var lordBeat = BattlePlan.Current.beats.Find(b => b.kind == "lord");
                float arrival = lordBeat?.heraldAt >= 0 ? lordBeat.heraldAt + BattlePlan.HeraldLead : duelStart + BattlePlan.LordEntrance;
                if (WaitingForArrival(arrival)) return;
                duelPhase = 2;
                foreach (var e in Enemy.All.ToArray()) if (e.Alive && !e.kind.boss && horde) horde.Despawn(e);   // nothing may join the duel
                var h = Hero.I;
                Vector3 hp = h ? h.transform.position : centre;
                // the lord rises on the far side of the ring's centre from the hero, 5 m past it
                Vector3 away = duelCentre - hp; away.y = 0; away = away.sqrMagnitude > 0.25f ? away.normalized : Vector3.forward;
                Vector3 lp = duelCentre + away * 5f;
                if (lordBeat?.heraldAt >= 0) lp = lordBeat.where;
                if (roundsLordGate) lp = roundsLordAt;   // round 32: he walks in through the gate
                lp.y = Horde.GroundY(lp, duelCentre.y);
                horde.centre = duelCentre; horde.radius = Hero.RingRadius; horde.clampToDisc = true;   // the lord stays inside the ring too
                Hero.RingActive = true; Hero.RingCentre = duelCentre;
                var lk = endKind == "Boss" ? EnemyKind.Colossus : EnemyKind.LordFor(lordDomain, lordName);
                if (endKind == "Boss" && !string.IsNullOrEmpty(lordName)) lk.name = lordName;
                lord = horde.Spawn(lk, lp, Look(lp), true, LordHp() * (endKind == "Boss" ? 1.6f : 1f) / lk.hp, DuelDmg());
                if (lord) { Debug.Log($"[Rules] Lord held {taken}, expected {Progression.ExpectedLevel(taken)}, hero {Build.level}, hp {lord.maxHp:F0}, blow {lk.damage * lord.dmgMult:F2}"); GMAudio.LordEntrance(); }
                lordSpawnAt = time;
                if (lordBeat != null) { lordBeat.complete = true; AutoPilot.I?.PlanEvent(this, lordBeat, lord ? 1 : 0); }
                GameState.BossName = lk.name; GameState.Boss01 = 1f;
                GameState.ObjectiveText = ("DEFEAT " + lk.name).ToUpperInvariant();
                GameEvents.Banner?.Invoke(lk.name.ToUpperInvariant(), "Face him alone.");
                CameraRig.Duel = true; CameraRig.DuelFoe = lord ? lord.transform : null;
                return;
            }
            if (duelPhase == 2 && lord)
            {
                GameState.Boss01 = lord.Alive ? Mathf.Clamp01(lord.hp / lord.maxHp) : 0f;
                if (!lord.Alive) { duelPhase = 3; lordDiedAt = time; LordFalls(); }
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
            if (purge) return;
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

        /// Treasure: at 8:00 the horde crumbles and a vault chest opens at the open centre (placeholder loot; gear is step 4).
        void TreasureDirector()
        {
            if (endPhase == 0)
            {
                endPhase = 1; endAt = time;
                if (!purge) GameEvents.Banner?.Invoke(Host ? "THE DEMONS FALL BACK" : "THE DEAD FALL BACK", "The vault lies open.");
                GameState.ObjectiveText = "CLAIM THE VAULT";
                Crumble();
                duelCentre = OpenCentre();
                return;
            }
            if (endPhase == 1 && time >= endAt + 1.8f)
            {
                endPhase = 2;
                foreach (var e in Enemy.All.ToArray()) if (e.Alive && horde) horde.Despawn(e);
                // round 21: VFX's chest, front to the hero, lit in the colour of the vault's best offer; fades when claimed
                GMAudio.Play("chest", duelCentre);
                if (Library.Fx("chest_open")) { var vp = ClearSpot(duelCentre); vaultChest = Gravemarch.FX.GMFxLoot.Open(vp, Quaternion.LookRotation(FlatV((Hero.I ? Hero.I.transform.position : centre) - vp)), vaultRarity, null, ChestScale); }
                else chestFx = FxPool.Play("chest", duelCentre, Quaternion.LookRotation(FlatV(duelCentre - (Hero.I ? Hero.I.transform.position : centre))), 1.6f, 30f);
                FxPool.Play("lord_sigil_drop", duelCentre, Quaternion.identity, 1f, 1.6f);
                if (Hero.I) Hero.I.SigilStep(duelCentre - FlatV(duelCentre - Hero.I.transform.position).normalized * 2f, 1.0f);
                return;
            }
            if (endPhase == 2 && time >= endAt + 3.2f)
            {
                endPhase = 3;
                FxPool.Play("lord_sigil_take", duelCentre + Vector3.up * 0.8f, Quaternion.identity, 1f, 2f);
                GameEvents.Banner?.Invoke("THE VAULT IS YOURS", "Its spoils go to your stores.");
                if (vaultChest) { var vc = vaultChest; vaultChest = null; After2(0.4f, () => Gravemarch.FX.GMFxLoot.Fade(vc, vaultRarity, null)); }   // gone at about 1.85 s, before the win at 2.4 s
                After2(2.4f, () => { if (chestFx) FxPool.Stop(chestFx, 0f); Win(); });
            }
        }

        /// Elite: at 8:00 a champion steps in while the horde keeps coming (at 60%); kill him to take the province.
        void EliteDirector()
        {
            if (endPhase == 0)
            {
                endPhase = 1;
                var h = Hero.I; Vector3 hp = h ? h.transform.position : centre;
                Vector3 fwd = CameraRig.I ? Quaternion.Euler(0, CameraRig.I.highYaw, 0) * Vector3.forward : Vector3.forward;
                Vector3 p = hp + fwd * 9f; Vector3 off = p - centre; off.y = 0;
                if (nav != null ? !nav.IsWalk(p) : off.magnitude > fieldRadius * 0.9f) p = hp - fwd * 9f;
                if (nav != null && nav.Snap(p, 6f, out var cp)) p = cp;
                p.y = Horde.GroundY(p, hp.y);
                MakeRoom(1);
                champion = horde.Spawn(kChampion, p, Look(p), true, LordHp() * 0.45f / kChampion.hp, DuelDmg());
                GameState.BossName = kChampion.name + " of " + provinceName; GameState.Boss01 = 1f;
                GameState.ObjectiveText = "SLAY THE CHAMPION";
                GameEvents.Banner?.Invoke("THE CHAMPION COMES", "The horde fights on.");
                return;
            }
            if (endPhase == 1 && champion)
            {
                GameState.Boss01 = champion.Alive ? Mathf.Clamp01(champion.hp / champion.maxHp) : 0f;
                if (!champion.Alive) { endPhase = 2; GameEvents.Banner?.Invoke("THE CHAMPION FALLS", provinceName); Crumble(); After2(2.5f, Win); }
            }
        }

        static Vector3 FlatV(Vector3 v) { v.y = 0; return v.sqrMagnitude > 0.0001f ? v : Vector3.forward; }

        void LordFalls()
        {
            Hero.RingActive = false;
            FxPool.Stop(ringFx, 0f); ringFx = null;
            FxPool.Play("duel_ring_end", duelCentre, Quaternion.identity, 1f, 3f);
            Vector3 lp = lord ? lord.Pos : duelCentre;
            if (endKind == "Boss") { GameEvents.Banner?.Invoke("THE PALE REGENT HAS FALLEN", provinceName); After2(2.5f, Win); return; }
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
            After2(2.2f, Win);
        }

        /// Round 28 (debug panel test only): end the battle now, as a win or a loss, through the normal ending.
        public void DebugFinish(bool won) { if (over) return; if (won) Win(); else End(false); }
        public static void OnHeroDied()
        {
            var battle = I;
#if GM_SANDBOX
            if (battle) battle.After2(2.2f, () => { if (Hero.I && Hero.I.Dead) Hero.I.SandboxRevive(); });
#else
            if (battle && !battle.over) battle.After2(2.2f, () => { if (!battle.over) battle.End(false); });
#endif
        }
        void After2(float s, Action a) { timers.Add((Time.time + s, a, false)); }

        void Win()
        {
            if (over || (Hero.I && Hero.I.Dead)) return;
            over = true;
            GameEvents.Banner?.Invoke(march ? "THE " + siteLabel + " IS TAKEN" : "THE FIELD IS YOURS", provinceName);
            GameState.HasObjectivePoint = false;
            horde.KillAll(false);
            After2(2.5f, () => End(true));
        }

        bool resultSent;
        void End(bool won)
        {
            if (resultSent) return;
            over = true;
            if (won && pendingLevels > 0 && GM.I)
            {
                pendingLevels--;
                GM.I.OfferCards(null, () => End(true));
                return;
            }
            resultSent = true;
            CameraRig.BossArena = false; CameraRig.Duel = false; Hero.RingActive = false;
            if (ringFx) { FxPool.Stop(ringFx, 0f); ringFx = null; }
            if (orbFx) { FxPool.Stop(orbFx, 0f); orbFx = null; }
            if (arena) { EndArena(); if (!won) { ArenaLog.Add($"the hero fell: the wagered loot is lost ({LastWagerPieces} piece(s), +{LastWagerRarity} rarity)"); LastWagerRarity = LastWagerPieces = 0; } }   // dying loses the wagered loot
            else LastWagerRarity = LastWagerPieces = 0;
            var r = new RunResult
            {
                won = won, provinceName = provinceName, domain = domain, battle = arena ? "Arena" : regent ? "Boss" : march ? "March" : "Hold", siteName = siteName, time = time, level = Build?.level ?? 1, kills = kills, elitesSlain = elitesSlain,
                damageTaken = Hero.I ? Hero.I.damageTaken : 0, flasksUsed = Hero.I ? Hero.I.flasksUsed : 0,
                ranks = Build != null ? Build.RankTable() : new Dictionary<Domain, int>(),
            };
            float total = share.Values.Sum();
            foreach (var kv in share.OrderByDescending(k => k.Value).Take(6)) r.damageShare.Add((kv.Key, total > 0 ? kv.Value / total : 0));
            PlacesResult(r);
            RoundsResult(r);   // round 32   // round 21 (Core C): urns, Reliquary piece, pact, the Reaping
            Debug.Log($"[Rules] {r.battle} at {provinceName}, held {taken}, level {entryLevel}->{r.level}, table {Progression.Picks(taken)}, time {time:F1}, won {won}" +
                (lordSpawnAt > 0f ? $", duel {(lordDiedAt > 0f ? lordDiedAt : time) - lordSpawnAt:F1} s" : ""));
            if (regent) LogRegentResult(won ? "win" : "loss");
            if (march) LogMarchResult(r);
            gifts.End();
            AutoPilot.I?.PlanResult(this, r);
            if (purge) AutoPilot.I?.PurgeResult(this, r);
            Finished?.Invoke(r);
        }

        void Publish()
        {
            GameState.RunTime = time;
            if (regent)
            {
                GameState.ObjectiveTimeLeft = 0f;
                GameState.Objective01 = regentAlone && regentE ? 1f - Mathf.Clamp01(regentE.hp / regentE.maxHp) : bannersBroken / 3f;
                GameState.HasObjectivePoint = false;
            }
            else if (arena)
            {
                GameState.ObjectiveTimeLeft = 0f;
                GameState.Objective01 = wave <= 0 ? 0f : Mathf.Clamp01((wave - (breakOn || waveCleared ? 0f : 1f)) / ArenaWaveCount);
                GameState.HasObjectivePoint = false;
                GameState.ArenaQueuedPicks = breakOn ? Mathf.Max(0, pendingLevels) : 0;
            }
            else if (march)
            {
                GameState.ObjectiveTimeLeft = 0f;
                GameState.Objective01 = MarchObjective01();
            }
            else if (purge)
            {
                GameState.ObjectiveTimeLeft = 0;
                GameState.Objective01 = (float)PlacedDead / GameState.FieldRoll;
                if (duelPhase >= 2 && lord) GameState.Objective01 = 1f - Mathf.Clamp01(lord.hp / lord.maxHp);
            }
            else
            {
                GameState.ObjectiveTimeLeft = stronghold && bossOut ? 0 : Mathf.Max(0, duration - time);
                GameState.Objective01 = stronghold && bossOut ? (boss ? 1f - Mathf.Clamp01(boss.hp / boss.maxHp) : 1f) : Mathf.Clamp01(time / duration);
                if (duelPhase >= 2) GameState.Objective01 = lord ? 1f - Mathf.Clamp01(lord.hp / lord.maxHp) : 1f;
                if (endKind == "Elite" && champion) GameState.Objective01 = 1f - Mathf.Clamp01(champion.hp / champion.maxHp);
                GameState.HasObjectivePoint = stronghold && bossOut && boss && boss.Alive;
                if (GameState.HasObjectivePoint) GameState.ObjectivePoint = boss.Pos;
            }
            GameState.Kills = kills;
            if (Build != null)
            {
                GameState.Level = Build.level;
                GameState.Xp01 = Mathf.Clamp01(Build.xp / (float)BuildData.XpToNext(Build.level));
            }
        }
    }
}
