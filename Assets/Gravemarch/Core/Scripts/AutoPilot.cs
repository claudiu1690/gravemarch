using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;

namespace Gravemarch.Core
{
    /// Player autotest: `Gravemarch.exe -autotest <dir> -savedir <dir> [-knightlook N] [-autotestStep 1] [-battles 1] [-fxshots all] [-rostershots]`.
    /// Plays Title -> Muster Hall (hero select) -> march route -> battle, picks cards, writes report.txt (fps, kills, level,
    /// level-up timing, errors) and screenshots into <dir>, then quits. A weak player on purpose: it tests systems.
    public partial class AutoPilot : MonoBehaviour
    {
        public static AutoPilot I;
        public static int CrowdCap;
        public static bool NoPrewarm;
        string wantProvince;
        readonly List<string> slowFrames = new(), typicalFrames = new();
        // round 14: every hitch (dt over 1.5 refresh intervals) with 90+ alive, and GPU / triangle / shadow-caster load at 100+ alive
        readonly List<string> hitchFrames = new();
        readonly List<float> heavyGpu = new(); double heavyTris, heavyShadow; int heavyN;
        readonly FrameTiming[] timings4 = new FrameTiming[4];
        bool sweeping;
        int lastGc, lastEnemyInst, lastFxInst, lastKills; string prevFrameNote = "";
        ProfilerRecorder recBatches, recSetPass, recShadow, recGcAlloc, recTris;
        readonly FrameTiming[] timings = new FrameTiming[1];

        // round 8: per-marker time of the previous frame (development builds only: markers are not recorded in release)
        readonly List<(string n, ProfilerRecorder r)> marks = new();
        void StartMarkers()
        {
            if (!Debug.isDebugBuild) return;
            var hs = new List<ProfilerRecorderHandle>(); ProfilerRecorderHandle.GetAvailable(hs);
            string[] pre = { "Initialization.", "EarlyUpdate.", "FixedUpdate.", "PreUpdate.", "Update.", "PreLateUpdate.", "PostLateUpdate.", "TimeUpdate.",
                "PlayerLoop", "Gfx.", "Shader.", "CreateGPUProgram", "GC.", "Loading.", "WaitForTargetFPS", "RenderPipelineManager", "Inl_", "Physics.",
                "Director.", "ParticleSystem.", "Camera.", "Culling", "Animat", "MeshSkinning", "Main Thread", "Render Thread", "ScreenCapture", "Audio" };
            foreach (var h in hs)
            {
                var d = ProfilerRecorderHandle.GetDescription(h);
                if (d.UnitType != ProfilerMarkerDataUnit.TimeNanoseconds || string.IsNullOrEmpty(d.Name)) continue;
                bool want = false; foreach (var p in pre) if (d.Name.StartsWith(p)) { want = true; break; }
                if (!want) continue;
                marks.Add((d.Name, ProfilerRecorder.StartNew(d.Category, d.Name, 1)));
                if (marks.Count >= 700) break;
            }
            Note($"profiler markers recorded: {marks.Count} (development build)");
        }
        string MarkNote()
        {
            if (marks.Count == 0) return "";
            var top = new List<(string n, double ms)>();
            foreach (var m in marks) if (m.r.Valid && m.r.LastValue > 400000) top.Add((m.n, m.r.LastValue / 1e6));
            return " | markers ms: " + string.Join(", ", top.OrderByDescending(x => x.ms).Take(14).Select(x => $"{x.n} {x.ms:0.0}"));
        }

        string RenderNote()
        {
            string R(ProfilerRecorder r) => r.Valid ? r.LastValue.ToString() : "n/a";
            FrameTimingManager.CaptureFrameTimings();
            string ft = FrameTimingManager.GetLatestTimings(1, timings) > 0 ? $"cpu {timings[0].cpuFrameTime:0.0} ms (main {timings[0].cpuMainThreadFrameTime:0.0}, render {timings[0].cpuRenderThreadFrameTime:0.0}), gpu {timings[0].gpuFrameTime:0.0} ms" : "frame timing n/a";
            var h = Hero.I;
            return $"{ft}{MarkNote()}, batches {R(recBatches)}, setpass {R(recSetPass)}, shadow casters {R(recShadow)}, tris {R(recTris)}, gc alloc {R(recGcAlloc)} B, fx live {FxPool.LiveCount}, dying {Enemy.All.Count(e => !e.Alive)}, hero {(h ? h.transform.position.ToString("F0") : "-")}";
        }
        string dir, plan = "random";
        int battles = 1;
        readonly List<string> errors = new();
        readonly List<float> frameMs = new();
        readonly List<string> log = new();
        int peakAlive; float fpsAtPeakSum; int fpsAtPeakN; float minFpsHeavy = 999f;
        readonly List<float> marchCrowdFrameMs = new();
        float lastShotAt = -10f, battleWorstHeavy = 999f, hitchSec = 1f / 60f; int slowHeavy, hitchHeavy; string worstAt = "-";
        readonly List<float> battleMs = new(); readonly List<string> battleStats = new();
        int shots; float nextShot;
        System.Random rng = new(7);
        public static int Seed = -1;
        public static bool ForceSigil => Environment.GetCommandLineArgs().Any(a => a == "-lordsigil");   // round 8: -seed N fixes card offers, picks and the start of the spawn sequence
        float lastLevelOfferAt; readonly List<string> cardLog = new();
        bool tookPassiveLevel;
        readonly List<float> offerDelays = new(), landMargins = new();
        float t0, minHp01 = 1f;

        internal static bool QuickSaveProof => Requested() && Arg("-savedir") != null && Environment.GetCommandLineArgs().Contains("-quickproof");
        public static bool Requested() => StoreShotsRequested || Environment.GetCommandLineArgs().Any(a => a == "-autotest");

        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }

        void Awake()
        {
            I = this;
#if GM_SANDBOX
            if (!StoreShotsRequested && MarchRun.TestRequested)
            {
                InitMarchTest();
                return;
            }
#endif
            dir = Arg("-autotest") ?? "autotest";
            if (!Path.IsPathRooted(dir)) dir = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, dir));   // relative to where the exe was started
            Directory.CreateDirectory(dir);
            plan = Arg("-plan") ?? "random";
            if (int.TryParse(Arg("-seed") ?? "", out var sd)) { Seed = sd; rng = new System.Random(sd); GM.I?.SeedOffers(sd); }
            int.TryParse(Arg("-crowd") ?? "0", out CrowdCap);
            NoPrewarm = Environment.GetCommandLineArgs().Any(a => a == "-noprewarm");
            Application.runInBackground = true;
            recDir = Arg("-recordclips");
            ReadSwap();
            if (recDir != null && !Path.IsPathRooted(recDir)) recDir = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, recDir));
            wantProvince = Arg("-autotestProvince");
            if (!int.TryParse(Arg("-battles") ?? "2", out battles)) battles = 2;
            Application.logMessageReceived += OnLog;
            recBatches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            recSetPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            recShadow = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
            recTris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            recGcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            GameEvents.LevelUpOffered += OnCards;
            t0 = Time.realtimeSinceStartup;
        }

        void OnDestroy() { Application.logMessageReceived -= OnLog; GameEvents.LevelUpOffered -= OnCards; }

        void OnLog(string msg, string stack, LogType type)
        {
#if GM_SANDBOX
            if (marchTesting && type == LogType.Error && msg == "Particle Velocity curves must all be in the same mode")
            {
                marchReport.RecordWarning(msg);
                return;
            }
#endif
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                if (errors.Count < 40) errors.Add($"[{type}] {msg.Split('\n')[0]} {(stack ?? "").Split('\n').FirstOrDefault()}");
#if GM_DEBUG
            // An unhandled exception in a capture coroutine stops it before it can finish its receipt.
            if (combatProof != null && type == LogType.Exception) Application.Quit(1);
#endif
        }

        void Start()
        {
            if (IdleMarchRequested) { StartCoroutine(RunWithReport(PlayIdleMarch())); return; }
            if (StoreShotsRequested) { StartCoroutine(RunWithReport(RunStoreShots())); return; }
#if GM_SANDBOX
            if (MarchRun.TestRequested)
            {
                if (marchTesting) StartCoroutine(PlayMarch());
                return;
            }
#endif
            if (Environment.GetCommandLineArgs().Contains("-autoaim")) Hero.AutoAim = true;
            if (Environment.GetCommandLineArgs().Contains("-step8acontinue")) { StartCoroutine(Step8AContinue()); return; }
#if GM_DEBUG
            if (!PrepareCombatProof()) return;
            if (Arg("-carrytest") != null) { StartCoroutine(RunCarryProof()); return; }
#endif
            StartCoroutine(RunWithReport(Run()));
        }

        IEnumerator WaitFlow(FlowState f, float timeout = 30f)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while ((GameState.Flow != f || GM.I.LoadingScene) && Time.realtimeSinceStartup < end) yield return null;
            if (GameState.Flow != f || GM.I.LoadingScene) Note($"TIMEOUT waiting for {f} (flow is {GameState.Flow})");
        }

        /// -hallhero 1: the bot picks the Sorcerer in the Muster Hall (the plain march bot, not the Sorcerer proof).
        static int HallHero => Arg("-hallhero") == "1" ? 1 : 0;

        IEnumerator WaitHall(float timeout = 60f)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (!(GM.I.HeroPicker && GM.I.HeroPicker.Ready) && Time.realtimeSinceStartup < end) yield return null;
            if (!(GM.I.HeroPicker && GM.I.HeroPicker.Ready)) Note("TIMEOUT waiting for the Muster Hall");
            Debug.Log("[AutoPilot] Muster Hall ready: " + (GM.I.HeroPicker ? GM.I.HeroPicker.Describe() : "missing"));
        }

        IEnumerator Run()
        {
            ReadKnightLook();
            ReadFxShots();
            yield return WaitFlow(FlowState.Title);
            RequireFlow(FlowState.Title);
            if (EnrageShots)
            {
                yield return CaptureEnrageShots();
                FinishPlayerTest();
                yield break;
            }
            // VFX redesign (2026-12-09)
            if (VfxShotsRequested)
            {
                yield return CaptureVfxRedesign();
                FinishPlayerTest();
                yield break;
            }
            yield return new WaitForSecondsRealtime(2.5f);
            Shot("01_title");
            yield return new WaitForSecondsRealtime(0.5f);   // the capture happens at the end of the frame: let it land first
            GameRequests.StartNewGame?.Invoke();
            yield return WaitFlow(FlowState.ChooseHero);
            RequireFlow(FlowState.ChooseHero);
            // The Muster Hall (no create-hero step): wait for the dais and the look row, then BEGIN.
            yield return WaitHall();
            if (SorcererProof)
            {
                yield return PlaySorcererProof();
                FinishPlayerTest();
                yield break;
            }
            if (HallHero == 1) GM.I.HeroPicker.Choose(1);
            yield return new WaitForSecondsRealtime(1.0f);
            GM.I.HeroPicker.VerifyTextFit();
            Shot(HallHero == 1 ? "02_hall_sorcerer" : "02_hall_knight");
            if (QuickSaveProof) Gear.ForcePersist = true;
#if (GM_DEBUG || DEBUG) && !UNITY_EDITOR && !GM_SANDBOX
            if (wantProvince != null) GM.I.AuditConquest = true;
#endif
            GM.I.HeroPicker.Select(HallHero, true);
            if (!GM.I.AuditConquest)
            {
                yield return PlayPlayerMarch();
                FinishPlayerTest();
                yield break;
            }
            yield return WaitFlow(FlowState.ConquestMap);
            RequireFlow(FlowState.ConquestMap);
            yield return new WaitForSecondsRealtime(2f);
            Shot("03_map");
#if GM_DEBUG
            if (combatProof != null)
            {
                yield return RunCombatProof();
                Report();
                if (errors.Count == 0 && proofComplete) Note("R38 PASS " + combatProof);
                Application.Quit(errors.Count == 0 && proofComplete ? 0 : 1);
                yield break;
            }
#endif
            if (QuickSaveProof)
            {
                yield return QuickPlayProof();
                Report(); Application.Quit(); yield break;
            }
            // round 15: -mapdragclip records a scripted click-drag across the map, then a wheel zoom
            if (recDir != null && Environment.GetCommandLineArgs().Any(a => a == "-mapdragclip") && MapPan.I)
            {
                float w = Screen.width, hh = Screen.height;
                StartCoroutine(Record("map_drag", 6.5f));
                yield return MapPan.I.Demo(new Vector2(w * 0.55f, hh * 0.45f), new Vector2(w * 0.25f, hh * 0.7f), 1.6f, 0.6f);
                yield return MapPan.I.Demo(new Vector2(w * 0.3f, hh * 0.6f), new Vector2(w * 0.7f, hh * 0.35f), 1.6f, 1f);
                yield return new WaitForSecondsRealtime(0.5f);
                Shot("03_map_after_drag");
            }
            Note("provinces: " + string.Join(", ", GameState.Provinces.Select(p => $"{p.name}({p.domain}{(p.held ? ",held" : "")}{(p.attackable ? ",attackable" : "")}{(p.isStronghold ? ",stronghold" : "")})")));

            for (int b = 0; b < battles; b++)
            {
                // round 12: choose by points: the attackable province (not the Boss) paying the most Domain points; a Lord wins ties
                var open = GameState.Provinces.Where(p => p.attackable && !p.isStronghold).ToList();
                ProvinceView target = null;   // (declared here so the per-battle line can name it)
                if (b == 0 && !string.IsNullOrEmpty(wantProvince))
                {
                    var want = GameState.Provinces.FirstOrDefault(p => string.Equals(p.name, wantProvince, StringComparison.OrdinalIgnoreCase) || string.Equals(p.id, wantProvince, StringComparison.OrdinalIgnoreCase));
                    if (want == null) Note($"-autotestProvince {wantProvince}: no such province");
                    else
                    {
                        if (!want.attackable) { GM.I.DevOpen(want.id); Note($"opened {want.name} for the test (the shortest path from Home marked held: {string.Join(", ", GameState.Provinces.Where(p => p.held).Select(p => p.name))})"); }
                        target = GameState.Provinces.First(p => p.id == want.id);
                    }
                }
                target ??= open.Where(p => p.kind != "Boss").OrderByDescending(p => p.amountA + p.amountB + (p.kind == "Lord" ? 0.5f : 0f)).FirstOrDefault();
                target ??= open.FirstOrDefault() ?? GameState.Provinces.FirstOrDefault(p => p.attackable);
                if (target == null) { Note("no attackable province"); break; }
                if (b == 0) ProgressionDebug.PrepareMap(GM.I.campaign, target.id);
                target = GameState.Provinces.First(p => p.id == target.id);
                // round 27: -domains a,b,c chooses the battle's three Domains (when the province card offers the row)
                GameRequests.SelectProvince?.Invoke(target.id);
                if (GameState.BattleDomainPool.Count >= 4)
                {
                    var want3 = DomainsArg();
                    if (want3 != null) GameRequests.ChooseBattleDomains?.Invoke(want3);
                    Note($"Domains for this battle: pool {string.Join("/", GameState.BattleDomainPool)}; chosen {string.Join("/", GameState.BattleDomains)}");
                }
                else Note($"Domains for this battle: no row (pool {GameState.BattleDomainPool.Count})");
                GameRequests.SelectProvince?.Invoke(target.id);
                // Fight logs the resolved card pool once the battle has installed its Domain selection.
                var heldPoints = GameState.DomainPoints.Where(kv => kv.Value > 0).Select(kv => kv.Key + " " + kv.Value);
                Note($"attacking {target.name}: {target.kind}, pays {target.amountA} {target.pointsA} + {target.amountB} {target.pointsB}; Domain points before {string.Join(", ", heldPoints.DefaultIfEmpty("none"))}");
#if GM_DEBUG
                StepBeginAttempt(b + 1);   // round 39: the whole-step proof (AutoPilotR39Step.cs)
#endif
                GameRequests.AttackProvince?.Invoke(target.id);
                yield return WaitFlow(FlowState.Battle, 60f);
                if (b == 0)
                {
                    if (StartKnightLookIndex.HasValue) yield return CaptureArmour();
                    if (fxShots.Count > 0) yield return CaptureKnightEffects();
                    if (RosterShots) yield return CaptureRoster();
                    if (RosterShots || fxShots.Count > 0) { FinishPlayerTest(); yield break; }
                }
                yield return Fight();
                FlushAimSecond();
                {
                    var ms = battleMs.OrderBy(x => x).ToList();
                    string kind = Battle.I && Battle.I.regent ? "BOSS" : "ARENA";
                    if (ms.Count > 0) battleStats.Add($"battle {b + 1} ({kind} {target.name}): fps average {1000f / ms.Average():0}, 1% low {1000f / ms[Mathf.Min(ms.Count - 1, (int)(ms.Count * 0.99f))]:0}, worst frame with 100+ alive {(battleWorstHeavy < 999 ? battleWorstHeavy.ToString("0") : "-")} fps at {worstAt}, frames under 60 fps with 100+ alive: {slowHeavy}, hitches (frames over {hitchSec * 1000f:0.0} ms) with 100+ alive: {hitchHeavy}");
                    if (Battle.I)
                    {
                        var bi = Battle.I;
                        battleStats.Add($"battle {b + 1} walk grid: {(bi.nav != null ? $"{bi.nav.Walkable} m2, built {bi.nav.BuildMs:0} ms, last flow {bi.nav.LastFlowMs:0.00} ms" : "none")}; gap walls {bi.gapWalls}, solid props {bi.solidProps}; enemies off the grid: max {bi.offGridMax} at once, {bi.offGridSamples} body-seconds; hero's farthest from his start {bi.heroFarthest:0} m");
                        battleStats.Add($"battle {b + 1} faction {bi.faction}: bodies of the other faction {bi.wrongFaction}; spawned by kind: {string.Join(", ", bi.spawnedByKind.OrderByDescending(kv => kv.Value).Select(kv => kv.Key + " " + kv.Value))}");
                        // round 19 (brief r19_gear, test hooks): gear worn, the sword's reach, and the swings
                        battleStats.Add($"battle {b + 1} gear: {Gear.WornLine()}; budget {Gear.BudgetWorn():0.#}; gear Domain points {string.Join(", ", Gear.DomainPoints().Select(kv => kv.Key + " " + kv.Value))}{(Stats.OldStart ? "; -oldstart" : "")}");
                        battleStats.Add($"battle {b + 1} swings: {Hero.SwingsN}, average foes hit per swing {(Hero.SwingsN > 0 ? Hero.SwingFoes / (float)Hero.SwingsN : 0):0.00}, swings that killed 3+: {Hero.SwingCount3}, the first at {(Hero.FirstTriple >= 0 ? $"{(int)(Hero.FirstTriple / 60)}:{(int)(Hero.FirstTriple % 60):00}" : "never")}");
                        if (Hero.DeathLog.Length > 0) battleStats.Add($"battle {b + 1} " + Hero.DeathLog);   // round 21
                        battleStats.Add($"battle {b + 1} cards offered by Domain: {string.Join(", ", offeredDomains.Select(kv => kv.Key + " " + kv.Value))}; battle Domains {(GameState.BattleDomains.Count > 0 ? string.Join("/", GameState.BattleDomains) : "no row")}");   // round 27
                        if (bi.regent) { battleStats.Add($"battle {b + 1} REGENT: banners broken {bi.bannersBroken} of 3, level {(Battle.Build != null ? Battle.Build.level : 0)} at {bi.time:0} s"); foreach (var l in Battle.RegentLog) battleStats.Add("    regent " + l); }   // round 27
                        if (bi.arena) { battleStats.Add($"battle {b + 1} ARENA: reached wave {bi.wave} of {Battle.ArenaWaveCount}, level {(Battle.Build != null ? Battle.Build.level : 0)} at {bi.time:0} s, wagers {bi.wagers.Count}"); foreach (var l in Battle.ArenaLog) battleStats.Add("    arena " + l); foreach (var l in Battle.PortalLog) battleStats.Add("    portal " + l); }   // round 26
                        battleStats.Add($"battle {b + 1} motion: {Hero.MotionLine()}");   // round 21: jerk
                        battleStats.Add($"battle {b + 1} {gaitLine}"); gaitChecked = false;
                        // round 20 (brief r19_weapon_types, test hooks): the weapon type and how it did
                        float mins = Mathf.Max(0.1f, bi.time / 60f);
                        battleStats.Add($"battle {b + 1} weapon: {Hero.TypeName}{(swapped ? $" (swapped from Sword at {swapAt:0} s)" : "")}; typed swings {Hero.TypeSwings}, foes per swing {(Hero.TypeSwings > 0 ? Hero.TypeFoes / (float)Hero.TypeSwings : 0):0.00}, swing dps on the Warden {(wardenAlive > 0.5f ? Hero.WardenSwingDmg / wardenAlive : 0):0} over {wardenAlive:0} s, kills per minute {bi.kills / mins:0.0} (swing kills {Hero.TypeKills / mins:0.0}), staggers {Enemy.Staggers}, Bleed kills {Enemy.BleedKills}");
                    }
                    if (heavyGpu.Count > 0)
                    {
                        var gs = heavyGpu.OrderBy(x => x).ToList();
                        battleStats.Add($"battle {b + 1} GPU with 100+ alive: average {gs.Average():0.0} ms, median {gs[gs.Count / 2]:0.0}, 95th {gs[(int)(gs.Count * 0.95f)]:0.0}, 99th {gs[Mathf.Min(gs.Count - 1, (int)(gs.Count * 0.99f))]:0.0}, max {gs[gs.Count - 1]:0.0} ms over {gs.Count} frames; triangles average {heavyTris / Math.Max(1, heavyN):0}, shadow casters average {heavyShadow / Math.Max(1, heavyN):0}");
                    }
                    heavyGpu.Clear(); heavyTris = heavyShadow = 0; heavyN = 0;
                    battleMs.Clear(); wardenAlive = 0f; swapped = false; Weapons.Override = null; Enemy.Staggers = Enemy.BleedKills = 0; battleWorstHeavy = 999f; slowHeavy = 0; hitchHeavy = 0; worstAt = "-";
                }
                yield return WaitFlow(FlowState.Result, 20f);
                R31Write(Battle.I);   // round 31
                yield return new WaitForSecondsRealtime(1.5f);
                Shot($"08_result_{b + 1}");
                if (GameState.SpoilsChoice.Count > 0)
                {
                    Note("Vault offers " + string.Join(", ", GameState.SpoilsChoice.Select(g => g.title)));
                    Shot("37_vault_choices");
                    yield return new WaitForEndOfFrame();
                    GM.I.TakeBestSpoil();
                }
                var r = GM.I.LastResult;
                if (Hero.DamageBy.Count > 0) Note("damage taken by source: " + string.Join(", ", Hero.DamageBy.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key} {kv.Value:0}")));
                if (r != null) Note($"RESULT {r.battle.ToUpperInvariant()} {(r.won ? "WON" : "LOST")} {r.provinceName} time {r.time:0} level {r.level} kills {r.kills} elites {r.elitesSlain} damageTaken {r.damageTaken} flasks {r.flasksUsed} ranks {string.Join(" ", r.ranks.Select(k => k.Key + "=" + k.Value))} share {string.Join(", ", r.damageShare.Select(s => $"{s.skill} {s.share:P0}"))}");
                if (r != null && r.fieldLines.Count > 0) Note($"field: {string.Join("; ", r.fieldLines)}");   // round 21 (Core C)
                if (r != null) Note($"gear found: {(r.gearFound.Count > 0 ? string.Join(", ", r.gearFound.Select(g => $"{g.title} [{g.source}]")) : "none")}");
                Note($"after {target.name}: {(r != null && r.won ? "taken" : "not taken")}{(r != null && r.won && !string.IsNullOrEmpty(GM.I.lastLoot) ? ", loot " + GM.I.lastLoot : "")}; loot kept {string.Join(", ", GameState.Loot)}; Domain points {string.Join(", ", GameState.DomainPoints.Where(kv => kv.Value > 0).Select(kv => kv.Key + " " + kv.Value))}; Sigils {string.Join(", ", GameState.Sigils.Select(s => s.name))} (carried {GameState.CarriedSigilId})");
                GameRequests.ReturnToMap?.Invoke();
                float until = Time.realtimeSinceStartup + 30f;
                while (GameState.Flow != FlowState.ConquestMap && GameState.Flow != FlowState.LevelUp && Time.realtimeSinceStartup < until) yield return null;
                if (r != null && !r.won && Environment.GetCommandLineArgs().Contains("-lossseq"))
                    yield return LossReturnProof(target.id);
                else yield return new WaitForSecondsRealtime(1.0f);
                if (r != null && !r.won && GM.I.campaign.skullGains.Count > 0)
                    GameRequests.SelectProvince?.Invoke(GM.I.campaign.skullGains[0]);
                if (GameState.Flow == FlowState.LevelUp) { yield return new WaitForSecondsRealtime(0.8f); Shot($"09_site_cards_{b + 1}"); Pick(); yield return null; }
                yield return new WaitForSecondsRealtime(1.5f);
                GM.I.AutoEquip();   // round 19: wear the better pieces, as a player would between battles
                Note($"gear worn now: {Gear.WornLine()} (budget {Gear.BudgetWorn():0.#}); stash {GameState.GearStash.Count}, waiting {GameState.GearWaiting.Count}, Grave-iron {GameState.GraveIron}");
                Shot($"09_map_after_{b + 1}");
                Note("provinces after: " + string.Join(", ", GameState.Provinces.Select(p => $"{p.name}{(p.held ? "(held)" : "")}")));
            }
            Report();
#if GM_DEBUG
            if (Environment.GetCommandLineArgs().Contains("-soundreturntitle"))
            {
                GameRequests.QuitToTitle?.Invoke();
                yield return WaitFlow(FlowState.Title, 30f);
                yield return new WaitForSecondsRealtime(3f);
            }
#endif
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        // Exercise the title's real Continue button with a copy-local legacy fixture.
        IEnumerator Step8AContinue()
        {
            if (!GMMapShots.Isolated(dir) || !GMMapShots.Isolated(Arg("-savedir")) || !Campaign.HasSave)
            {
                Debug.LogError("[8A] Continue proof requires an isolated fixture");
                Application.Quit(2); yield break;
            }
            yield return WaitFlow(FlowState.Title);
            while (GM.I.LoadingScene) yield return null;
            var ui = GMUIRoot.Instance;
            if (HeroKit.Current != HeroKit.Knight || HeroKit.OldKnight || !ui.title.continueGame.gameObject.activeInHierarchy)
            {
                Debug.LogError("[8A] Expected Knight and visible Continue");
                Application.Quit(2); yield break;
            }
            Shot("8a_title"); yield return new WaitForEndOfFrame();
            ui.title.continueGame.onClick.Invoke();
            yield return WaitFlow(FlowState.ConquestMap, 90f);
            if (GameState.Flow != FlowState.ConquestMap || GM.I.campaign == null)
            {
                Debug.LogError("[8A] Continue did not reach the map");
                Application.Quit(2); yield break;
            }
            var c = GM.I.campaign;
            Debug.Log($"[8A] continued hero={HeroKit.Current.id} name={c.look.name} level={c.build.level} xp={c.build.xp} skills={string.Join(",", c.build.skills.Select(s => s.def.id))}");
            c.Save(); // A second save must preserve the original pre-upgrade bytes.
            Shot("8a_map"); yield return new WaitForEndOfFrame();
            ui.OpenArmoury(false);
            yield return new WaitForSecondsRealtime(.6f);
            if (!GameState.ArmouryOpen || !ui.armoury.gameObject.activeInHierarchy) { Application.Quit(2); yield break; }
            Shot("8a_inventory"); yield return new WaitForEndOfFrame();
            ui.CloseOverlays();
            var province = GameState.Provinces.First(p => p.attackable && !p.isStronghold);
            GameRequests.AttackProvince.Invoke(province.id);
            yield return WaitFlow(FlowState.Battle, 90f);
            if (GameState.Flow == FlowState.Battle)
            {
                GameRequests.Pause.Invoke();
                yield return new WaitForSecondsRealtime(.6f);
                Shot("8a_pause"); yield return new WaitForEndOfFrame();
                if (GameState.Flow != FlowState.Paused) { Application.Quit(2); yield break; }
                GameRequests.Resume.Invoke();
                yield return new WaitForSecondsRealtime(.5f);
                Shot("8a_resumed"); yield return new WaitForEndOfFrame();
            }
            bool passed = GameState.Flow == FlowState.Battle && Hero.I && Battle.Build == c.build && errors.Count == 0;
            Debug.Log($"[8A] Continue to battle pass={passed} errors={errors.Count}");
            Application.Quit(passed ? 0 : 2);
        }

        IEnumerator LossReturnProof(string lost)
        {
            var map = GM.I.campaign;
            float timeout = Time.realtimeSinceStartup + 8f;
            while (GMRuleMarkers.LossShownSince(map, lost) < 0f && Time.realtimeSinceStartup < timeout) yield return null;
            float start = GMRuleMarkers.LossShownSince(map, lost);
            if (start < 0f) { Note("Loss animation did not start"); yield break; }
            float[] times = { .3f, 1.2f, 2.8f };
            for (int i = 0; i < times.Length; i++)
            {
                while (Time.unscaledTime - start < times[i]) yield return null;
                Shot("37_loss_seq_" + (i + 1));
                Note($"loss sequence frame {i + 1} at {Time.unscaledTime - start:F3}s");
                yield return new WaitForEndOfFrame();
            }
            if (map.skullGains.Count > 0) GameRequests.SelectProvince?.Invoke(map.skullGains[0]);
            if (MapPan.I) MapPan.I.FrameProvinceForProof(map.Find(lost).mapPos);
            yield return null;
            yield return new WaitForEndOfFrame();
            Shot("37_loss_map");
        }

        IEnumerator QuickPlayProof()
        {
            var gm = GM.I;
            var original = gm.campaign;
            var build = original.build;
            GameRequests.SelectProvince?.Invoke("redwater");
            string selection = GameState.SelectedProvinceId;
            Gear.AddGraveIron(7); original.Save();
            string json = original.ToJson(), gear = Gear.Snapshot();
            string[] paths = { Campaign.SavePath, Gear.SavePath };
            var files = paths.Select(File.ReadAllBytes).ToArray();
            var stamps = paths.Select(File.GetLastWriteTimeUtc).ToArray();
            foreach (bool won in new[] { true, false })
            {
                gm.QuickPlay("cold_harrow", "", "", "", 1, 6);
                yield return WaitFlow(FlowState.Battle, 90f);
                if (!GM.QuickPlayActive || gm.campaign == original || !Battle.I || Battle.Build.level != 6) { Note("Quick Play entry failed"); yield break; }
                Gear.AddGraveIron(31);
                gm.campaign.Find("graven_hollow").skulls = 2;
                Battle.I.DebugFinish(won);
                yield return WaitFlow(FlowState.Result);
                GameRequests.ReturnToMap?.Invoke();
                yield return WaitFlow(FlowState.ConquestMap, 60f);
                bool disk = paths.Select((path, i) => File.Exists(path) && File.GetLastWriteTimeUtc(path) == stamps[i] && File.ReadAllBytes(path).SequenceEqual(files[i])).All(ok => ok);
                bool memory = !GM.QuickPlayActive && !Gear.NoPersist && gm.campaign == original && original.build == build &&
                    GameState.SelectedProvinceId == selection && original.ToJson() == json && Gear.Snapshot() == gear;
                Note($"Quick Play {(won ? "win" : "loss")} restored campaign and gear {memory}, save and gear files untouched {disk}");
                if (!memory || !disk) yield break;
            }
            // Exercise the ordinary pause exit through the same request a menu sends.
            GameRequests.AttackProvince?.Invoke("cold_harrow");
            yield return WaitFlow(FlowState.Battle, 90f);
            if (!Battle.I || GameState.Flow != FlowState.Battle) yield break;
            int entry = original.build.level;
            Battle.Build.level += 2;
            GameRequests.Pause?.Invoke();
            GameRequests.ReturnToMap?.Invoke();
            yield return WaitFlow(FlowState.ConquestMap, 60f);
            bool restored = gm.campaign == original && original.build == build && original.build.level == entry &&
                original.provinces.All(p => p.skulls == 0) && original.lastLoss == null && GameState.Flow == FlowState.ConquestMap;
            Note($"Voluntary return restored entry build and awarded zero skulls {restored}");
        }

        static readonly float MarchQuickWin = float.TryParse(Arg("-marchquickwin") ?? "", System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var quick) ? quick : 0f;

        Battle quickWinNoted;

        IEnumerator Fight()
        {
            var hero = Hero.I;
            if (hero) hero.autopilot = true;
#if GM_DEBUG
            // Exercise one genuine enemy contact before equipping the proof loadout.
            if (SeekSoundContact && hero && Battle.I)
            {
                bool manual = Hero.Manual;
                Hero.Manual = true;
                try
                {
                    while (Battle.I && Battle.I.time < 14f && GameState.Flow == FlowState.Battle &&
                           !hero.Dead && !GMAudio.HeardEnemyHit)
                    {
                        hero.intent.Clear();
                        var target = Horde.I ? Horde.I.Nearest(hero.transform.position, 50f) : null;
                        if (target)
                        {
                            Vector3 towards = target.Pos - hero.transform.position;
                            towards.y = 0f;
                            hero.intent.move = hero.intent.aim = towards.normalized;
                        }
                        yield return null;
                    }
                }
                finally { Hero.Manual = manual; }
            }
#endif
            // round 10 test: -startskills a,b gives the build these skills from the start (e.g. the zones for the clips)
            var ss = Arg("-startskills");
            if (ss != null && Battle.Build != null)
                foreach (var id in ss.Split(','))
                {
                    var def = BuildData.Skill(id.Trim());
                    if (HeroKit.CanDeal(def) && Battle.Build.Owned(def.id) == null && Battle.Build.skills.Count < Build.Slots)
                        Battle.Build.skills.Add(new OwnedSkill { def = def });
                }
            // -startmax gives every owned ability 4 damage upgrades and its Mastery for the FPS check.
            if (Environment.GetCommandLineArgs().Any(a => a == "-startmax") && Battle.Build != null)
                foreach (var sk in Battle.Build.AllAbilities)
                {
                    sk.up[SkillTracks.Dmg] = 4;
                    if (Forks.UsesForks(sk.def.id)) Forks.DebugTake(Battle.Build, sk.def.id, ForkSide.A);
                    else sk.mastery = true;
                    sk.Relevel();
                }
            if (Seed >= 0) UnityEngine.Random.InitState(Seed);
            if (marks.Count == 0) StartMarkers();
            // measure uncapped by default (the UI's options apply the saved vsync setting, on by default).
            // round 8: -fpscap N or -vsync measure the way a player runs it. Uncapped and windowed, the slow frames were
            // Present blocking (Gfx.WaitForPresentOnGfxThread 10-31 ms) while the game's own frame work stayed at 4-6 ms.
            bool vs = Environment.GetCommandLineArgs().Any(a => a == "-vsync");
            int.TryParse(Arg("-fpscap") ?? "-1", out int cap);
            QualitySettings.vSyncCount = vs ? 1 : 0; Application.targetFrameRate = vs ? -1 : cap;
            hitchSec = vs ? 1.5f / Mathf.Max(30f, (float)Screen.currentResolution.refreshRateRatio.value) : 1f / 60f;
            if (vs || cap > 0) Note($"frame pacing: {(vs ? "vsync on" : $"capped at {cap} fps")}, display {Screen.currentResolution.refreshRateRatio.value:0.#} Hz");
            float startReal = Time.realtimeSinceStartup;
            nextShot = Time.time + 6f;
            bool tookPeak = false, tookLevel = false;
            float battleStart = Time.time;
            if (Battle.I && Battle.Build != null)
                Note($"battle start: threat {Battle.I.threat}, plan {plan}, depth {Battle.I.depth}, skills {string.Join(", ", Battle.Build.skills.Select(s => s.def.name + " L" + s.level))}, card pool {string.Join("/", (Build.AllowedDomains ?? new Domain[0]).Select(d => d.ToString()))}, level {Battle.Build.level}");
            while (GameState.Flow == FlowState.Battle || GameState.Flow == FlowState.LevelUp)
            {
                float wallLimit = 1500f;
                if (Time.realtimeSinceStartup - startReal > wallLimit)
                {
                    if (Battle.I && Battle.I.regent) Battle.I.LogRegentResult("timeout");
                    Note("battle wall-clock timeout");
                    break;
                }
                if (MarchRun.Active && GameState.SigilChoiceOpen)
                {
                    GameRequests.ResolveSigilChoice?.Invoke(true);
                    yield return null;
                    continue;
                }
                if (GameState.Flow == FlowState.LevelUp)
                {
                    yield return new WaitForSecondsRealtime(0.7f);
#if GM_DEBUG
                    if (proofBattle == 2 && !pickerShot && string.IsNullOrEmpty(GameState.ChoiceKind))
                    {
                        yield return new WaitForSecondsRealtime(0.32f); // let even the third legendary card land
                        CarryShot("battle_2_picker");
                        pickerShot = true;
                        yield return null; // capture at frame end before Pick closes the screen
                    }
#endif
                    if (SorcererProof && !sorcererCardShot && GM.I.CurrentCards.Any(c => Spells.Owns(c.skillId)))
                    {
                        yield return new WaitForEndOfFrame();
                        SaveProofFrame("levelup_sorcerer", 1920, 1080);
                        sorcererCardShot = true;
                    }
                    if (!tookLevel) { tookLevel = true; Shot("05_levelup"); }
                    // UI fix 1 (2026-12-09): save the first fully dealt Passive offer before choosing a card.
                    if (!tookPassiveLevel && string.IsNullOrEmpty(GameState.ChoiceKind) &&
                        GM.I.CurrentCards?.Any(card => card.kind == CardKind.Passive) == true)
                    {
                        yield return new WaitForEndOfFrame();
                        SaveProofFrame("05b_levelup_passive", Screen.width, Screen.height);
                        tookPassiveLevel = true;
                        lastShotAt = Time.realtimeSinceStartup;
                        shotFramesLeft = 2;
                        shots++;
                        Note("shot 05b_levelup_passive");
                    }
                    Pick();
                    yield return null;
                    continue;
                }
                float dt = Time.unscaledDeltaTime;
                // round 14: a screenshot is written at the end of its frame; if the write is slow (busy disk) the stall lands in the
                // next frame's dt even after 0.25 s, and was counted as a game hitch. Skip the two frames after every shot, and log them apart.
                bool shotFrame = Time.realtimeSinceStartup - lastShotAt < 0.25f || recording || shotFramesLeft > 0;
                if (shotFramesLeft > 0) { if (dt > hitchSec) shotStalls.Add($"{(Battle.I ? Battle.I.time : 0):0.0}s {dt * 1000f:0} ms"); shotFramesLeft--; }
                if (Time.time > 2f && !shotFrame) { frameMs.Add(dt * 1000f); battleMs.Add(dt * 1000f); }
                int alive = Horde.I ? Horde.I.Alive : 0;
                if (marchReview && alive >= 80 && !shotFrame && dt > 0f) marchCrowdFrameMs.Add(dt * 1000f);
                if (SorcererProof && !sorcererBattleShot && spellRenderers.Count >= 3)
                {
                    yield return new WaitForEndOfFrame();
                    CaptureOverlappingSpells();
                }
                if (alive > peakAlive) peakAlive = alive;
                int gc = GC.CollectionCount(0), ei = Horde.Instantiated, fi = FxPool.Instantiated, ki = Battle.I ? Battle.I.kills : 0;
                string frameNote = $"gc+{gc - lastGc} newEnemies+{ei - lastEnemyInst} newFx+{fi - lastFxInst} kills+{ki - lastKills}";
                lastGc = gc; lastEnemyInst = ei; lastFxInst = fi; lastKills = ki;
                if (alive >= 100 && !shotFrame && dt > 1f / 60f && slowFrames.Count < 40)
                    slowFrames.Add($"{(Battle.I ? Battle.I.time : 0),6:0.0}s {dt * 1000f,5:0.0} ms, {alive} alive | previous frame: {prevFrameNote} | this frame: {frameNote} | {RenderNote()}");
                if (alive >= 100 && !shotFrame && Time.frameCount % 600 == 0 && typicalFrames.Count < 12) typicalFrames.Add($"{(Battle.I ? Battle.I.time : 0),6:0.0}s {dt * 1000f,5:0.0} ms, {alive} alive | {RenderNote()}");
                if (alive >= 90 && !shotFrame && dt > hitchSec && hitchFrames.Count < 80)
                {
                    FrameTimingManager.CaptureFrameTimings(); uint n4 = FrameTimingManager.GetLatestTimings(4, timings4);
                    double g = 0, c = 0, mn = 0, rn = 0; for (int i = 0; i < n4; i++) { g = Math.Max(g, timings4[i].gpuFrameTime); c = Math.Max(c, timings4[i].cpuFrameTime); mn = Math.Max(mn, timings4[i].cpuMainThreadFrameTime); rn = Math.Max(rn, timings4[i].cpuRenderThreadFrameTime); }
                    hitchFrames.Add($"{(Battle.I ? Battle.I.time : 0),6:0.0}s {dt * 1000f,5:0.0} ms, {alive} alive | last 4 frames max: cpu {c:0.0} (main {mn:0.0}, render {rn:0.0}), gpu {g:0.0} ms | previous frame: {prevFrameNote} | this frame: {frameNote} | {RenderNote()}{(sweeping ? " | (during the GPU sweep)" : "")}");
                }
                if (alive >= 100 && !shotFrame && !sweeping)
                {
                    FrameTimingManager.CaptureFrameTimings();
                    if (FrameTimingManager.GetLatestTimings(1, timings) > 0 && timings[0].gpuFrameTime > 0) heavyGpu.Add((float)timings[0].gpuFrameTime);
                    if (recTris.Valid) heavyTris += recTris.LastValue; if (recShadow.Valid) heavyShadow += recShadow.LastValue; heavyN++;
                }
                if (!sweeping && !sweepDone && alive >= 95 && Environment.GetCommandLineArgs().Any(a => a == "-gpusweep")) StartCoroutine(GpuSweep());
                if (sweeping) RenderTuning.ApplySkeletonShadows();
                prevFrameNote = frameNote;
                if (alive >= 100 && !shotFrame && dt > hitchSec) hitchHeavy++;
                if (alive >= 100 && !shotFrame) { if (dt > 1f / 60f) slowHeavy++; if (1f / Mathf.Max(dt, 1e-4f) < battleWorstHeavy) { battleWorstHeavy = 1f / Mathf.Max(dt, 1e-4f); worstAt = $"{(Battle.I ? Battle.I.time : 0):0} s, {alive} alive"; } }
                if (alive >= 100 && !shotFrame) { fpsAtPeakSum += 1f / Mathf.Max(dt, 1e-4f); fpsAtPeakN++; minFpsHeavy = Mathf.Min(minFpsHeavy, 1f / Mathf.Max(dt, 1e-4f)); }
                if (!tookPeak && alive >= Mathf.Min(100, CrowdCap > 0 ? CrowdCap - 5 : 100)) { tookPeak = true; Shot($"06_crowd_{alive}"); }
                if (Time.time >= nextShot) { nextShot = Time.time + 40f; Shot($"04_battle_{Mathf.RoundToInt(Battle.I ? Battle.I.time : 0):000}s"); }
                var bt = Battle.I;
                // -marchquickwin <s>: a march proof plays each battle for s seconds, then wins it (to cross the map fast)
                if (MarchQuickWin > 0f && MarchRun.Active) Hero.ClipInvulnerable = true;   // the map proof crosses every line
                if (bt && MarchRun.Active && MarchQuickWin > 0f && bt.time >= MarchQuickWin && GameState.Flow == FlowState.Battle)
                {
                    if (quickWinNoted != bt) Note($"march quick win after {bt.time:0} s of battle (kills {bt.kills})");
                    quickWinNoted = bt;
                    bt.DebugFinish(true);
                    yield return null;
                    continue;
                }
                if (AutoZoom >= 0f && !r36LightStarted && CameraRig.I) CameraRig.I.SetZoom(AutoZoom, true);   // round 24 (-autozoom 0 = close third person)
                // round 26: the Arena's waves 1, 5, 10, 15 and 20, 4 s after each starts (and the break after wave 1)
                if (bt && bt.arena && !portalHooked) { portalHooked = true; Battle.ArenaPortal += OnPortal; }
                if (bt && bt.arena && GameState.ArenaWave != lastArenaWave)
                {
                    lastArenaWave = GameState.ArenaWave; int aw = lastArenaWave;
                    if (aw == 1 || aw == 3 || aw == 6 || aw == 10 || aw == 11 || aw == 15 || aw == 20) arenaShotAt = Time.time + 4f;   // round 27: the approved table's checks
                    // round 29: a high view over the whole terrace as waves 1, 5, 6, 9, 12 come up all four stairs (rising, then 2 s on)
                    if (aw == 1 || aw == 5 || aw == 6 || aw == 9 || aw == 12) { StartCoroutine(HighArenaShot(bt, $"29_arena_high_wave_{aw:00}_a", 1.1f)); StartCoroutine(HighArenaShot(bt, $"29_arena_high_wave_{aw:00}_b", 3.2f)); }
                    // and the spawn itself, close at a stair top (the grave rise / the flame rift; a portal side is shot by OnPortal)
                    if ((aw == 1 || aw == 6) && bt.stairs.Length > 1) { var st = bt.stairs[1]; var inn = bt.centre - st; inn.y = 0; inn.Normalize(); StartCoroutine(PortalShot(st, inn, $"29_spawn_wave_{aw:00}_stair1_a", 0.7f)); StartCoroutine(PortalShot(st, inn, $"29_spawn_wave_{aw:00}_stair1_b", 1.6f)); }
                }
                if (arenaShotAt > 0f && Time.time >= arenaShotAt) { arenaShotAt = -1f; Shot($"11_arena_wave_{lastArenaWave:00}"); }
                // round 27: the Pale Regent at minute 1, 5 s into each duel, 5 s into the final fight
                if (bt && bt.regent)
                {
                    if (!regentMin1 && bt.time >= 60f) { regentMin1 = true; Shot("12_regent_minute1"); }
                    // round 30: 0:20 (no bearer yet, the timer showing), each bearer 6 s after he comes, the first Hex, the final
                    // fight's spells 20 s and 40 s in
                    if (!r30At20 && bt.time >= 20f) { r30At20 = true; Shot("30_regent_0020_timer"); Note($"0:20: bearer alive {GameState.BearerAlive}, next bearer in {GameState.NextBearerIn:0.0} s, objective {GameState.ObjectiveText}"); }
                    if (GameState.BearerAlive && !r30BearerWas) { r30Bearers++; r30BearerShotAt = Time.time + 6f; }
                    r30BearerWas = GameState.BearerAlive;
                    if (r30BearerShotAt > 0f && Time.time >= r30BearerShotAt) { r30BearerShotAt = -1f; Shot($"30_bearer_{r30Bearers}"); Note($"bearer {r30Bearers}: bar {GameState.BossName} {GameState.Boss01:0.00}, at {GameState.BearerPos:F0}"); }
                    if (GameState.Hexed && !r30HexShot) { r30HexShot = true; r30HexAt = Time.time + 0.5f; }
                    if (r30HexAt > 0f && Time.time >= r30HexAt) { r30HexAt = -1f; Shot("30_hexed"); Note($"Hexed: {GameState.HexedLeft:0.0} s left"); }
                    if (GameState.RegentBannersBroken >= 3 && r30FinalAt < 0f && !r30FinalDone) r30FinalAt = Time.time + 20f;
                    if (r30FinalAt > 0f && Time.time >= r30FinalAt) { r30FinalAt = Time.time + 20f; r30FinalN++; Shot($"30_final_{r30FinalN}"); if (r30FinalN >= 3) { r30FinalAt = -1f; r30FinalDone = true; } }
                    string ot = GameState.ObjectiveText ?? "";
                    if (ot != lastRegentObj)
                    {
                        lastRegentObj = ot;
                        if (ot == "SLAY THE PALE REGENT") regentShotAt = Time.time + 5f;
                    }
                    if (regentShotAt > 0f && Time.time >= regentShotAt) { regentShotAt = -1f; regentShots++; Shot(GameState.RegentBannersBroken >= 3 ? "12_regent_final" : $"12_regent_duel_{regentShots}"); }
                }
                if (bt) DuelNotes(bt, hero, alive);
                R31Tick(bt, hero, alive);   // round 31 (AutoPilotR31.cs)
                if (Time.realtimeSinceStartup > nextBeat) { nextBeat = Time.realtimeSinceStartup + 30f; Note($"beat: battle time {(bt ? bt.time : -1):0} s, flow {GameState.Flow}, timeScale {Time.timeScale}, dt {Time.deltaTime:0.000}, alive {alive}, hero {(hero ? (hero.Dead ? "dead" : hero.state.ToString()) : "none")}"); }
                if (recDir != null && bt && hero && !recording) RecordTriggers(bt, hero, alive);
                // round 20 (-swapweapon <sec>:<type>): the weapon changes mid-battle, as a chest pickup would (owner's clip)
                if (bt && swapAt > 0f && !swapped && bt.time >= swapAt) { swapped = true; Weapons.Override = swapTo; Note($"weapon swapped to {swapTo} at {bt.time:0.0} s"); }
                if (bt && Enemy.All.Any(e => e.Alive && e.kind != null && e.kind.warden)) wardenAlive += dt;
                // round 22 (-hitshots: owner, "when I get hit I get red"): a screenshot on the frame of each of the first 6 blows
                if (hitShots && Hero.Hits > lastHitN && hitShotN < 6) { hitShotN++; Shot($"hit_{hitShotN}_{(bt ? bt.time : 0):0}s"); }
                lastHitN = Hero.Hits;
                // round 21 (owner: the enemies run now; are their gaits in step?): once, at 60 s, how spread the running
                // bodies' run cycles are. R = 1: all in step; R near 0: spread evenly
                if (bt && !gaitChecked && bt.time >= 60f)
                {
                    gaitChecked = true; float cx = 0, cy = 0; int gn = 0;
                    foreach (var e in Enemy.All) { if (!e || !e.Alive || e.state != Enemy.State.Chase || e.anim == null) continue; float ph = e.anim.GaitPhase * Mathf.PI * 2f; cx += Mathf.Cos(ph); cy += Mathf.Sin(ph); gn++; }
                    gaitLine = gn > 1 ? $"gait at 60 s: {gn} bodies chasing, phase spread R = {Mathf.Sqrt(cx * cx + cy * cy) / gn:0.00} (1 = all in step, about {1f / Mathf.Sqrt(gn):0.00} = random)" : "gait at 60 s: too few bodies";
                }
                if (hero)
                {
                    Drive(hero);
                    if (MarchRun.Active) FollowMarchAim(hero);
                    if (!hero.Dead) { minHp01 = Mathf.Min(minHp01, hero.Hp / hero.HpMax); }
                }
                if (MarchBattleCapture(bt, hero) is IEnumerator capture) yield return capture;
                yield return null;
            }
        }

        void OnCards(List<CardView> cards)
        {
            lastLevelOfferAt = Time.time;
            if (Battle.I && GameState.Flow == FlowState.LevelUp && !Battle.I.over)
            {
                offerDelays.Add(Time.time - Battle.I.lastLevelAt);
                landMargins.Add(Time.time - Battle.I.lastKillLand);
            }
        }

        void Pick()
        {
            var cards = GM.I.CurrentCards;
            if (cards == null || cards.Count == 0) return;
            if (GameState.ChoiceKind == "wager")   // round 26: -wagers N takes the first curse offered at the first N Wagers
            {
                bool take = Battle.I && Battle.I.wagers.Count < ArenaWagersArg;
                int wi = take ? 0 : cards.Count - 1;
                cardLog.Add($"L{GameState.Level} wager: {string.Join(" | ", cards.Select(c => c.title))} -> {cards[wi].title}");
                GameRequests.ChooseCard?.Invoke(wi); return;
            }
            foreach (var c in cards) if (!c.noDomain && c.kind != CardKind.Boon) { offeredDomains.TryGetValue(c.domain, out var nn); offeredDomains[c.domain] = nn + 1; }   // round 27
            int best = StartingPick(cards, GameState.Level, rng);
            if (SorcererProof && string.IsNullOrEmpty(GameState.ChoiceKind))
            {
                int learn = cards.FindIndex(c => c.kind == CardKind.NewSkill && Spells.Owns(c.skillId));
                if (learn >= 0) best = learn;
            }
            if (string.IsNullOrEmpty(GameState.ChoiceKind)) best = AutoPilotSetupSweep.Filter(cards, best);   // A4: sweep extra runs
            cardLog.Add($"L{GameState.Level}: {string.Join(" | ", cards.Select(c => (c.kind == CardKind.Fork ? "Path" : c.kind.ToString()) + ":" + c.title))} -> {cards[best].title}");
#if GM_DEBUG
            if (waitForLossCard && Battle.Build.level > lossEntry)
                lossCard = cards[best].title;
#endif
            int picksBefore = MarchRun.Picks;
            GameRequests.ChooseCard?.Invoke(best);
            if (cards[best].kind is CardKind.Fork or CardKind.Side && Battle.Build != null)
            {
                int opened = Battle.Build.AllAbilities.Count(s => s.fork != ForkSide.None);
                int finished = Battle.Build.AllAbilities.Count(s => Forks.PickedSide(s) is ForkSideDef side &&
                    side.cards.All(card => s.side.Contains(card.id)) && (side.last == null || s.side.Contains(side.last.id)));
                cardLog.Add($"  {cards[best].cardId} | Paths opened: {opened} | sides finished: {finished}");
            }
            if (SorcererProof)
            {
                sorcererPicks += MarchRun.Picks - picksBefore;
                RecordHeldSpells();
            }
        }

        // ------------------------------------------------------------------ driving the hero

        // ------------------------------------------------------------------ round 9: the lord duel, clips

        internal static int StartingPick(List<CardView> cards, int level, System.Random fallback)
        {
            string plan = I ? I.plan : "random";
            int best = 0; float bs = -1;
            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                // picks use their own generator per level, so the same seed gives the same build whatever the frame timing
                float s = Seed >= 0 ? (float)new System.Random(Seed * 31 + level * 7 + i).NextDouble() : (float)fallback.NextDouble();
                if (plan == "strike" && c.kind != CardKind.Keystone && c.form == Form.Strike) s += 2f;
                if (c.kind == CardKind.Evolution) s += 5;
                if (c.kind is CardKind.Mastery or CardKind.Fork) s += 3;
                if (c.kind == CardKind.Side) s += c.rarity == 2 ? 5 : 2;   // round 17: the Mastery is the power spike
                if (c.kind == CardKind.Keystone && c.title == "Bloodprice") s += plan == "blood" ? 3 : -0.5f;
                if (c.kind == CardKind.Keystone && c.title == "Unmoved") s -= 2f;   // the autopilot relies on dodges
                if (plan != "random" && c.domain.ToString().ToLowerInvariant() == plan && c.kind != CardKind.Keystone) s += 1.5f;
                if (c.kind == CardKind.NewSkill) s += 0.6f;
                if (s > bs) { bs = s; best = i; }
            }
            return best;
        }

        int lastDuelPhase; float duelDmg0; int duelHits0, duelDodges0; bool duelLostNoted, duelShot, duelShot2;
        void DuelNotes(Battle bt, Hero h, int alive)
        {
            if (bt.duelPhase != lastDuelPhase)
            {
                if (bt.duelPhase == 1) Note($"duel: the horde recedes at {bt.time:0} s ({alive} alive crumble)");
                if (bt.duelPhase == 2) { duelDmg0 = Hero.Dmg; duelHits0 = Hero.Hits; duelDodges0 = Hero.DodgesUsed; Note($"duel: the lord rises at {bt.time:0} s ({(bt.lord ? bt.lord.maxHp : 0):0} hp); hero at {(h ? h.Hp / h.HpMax : 0):P0}, flasks {(h ? h.Flasks : 0)}"); }
                if (bt.duelPhase == 3) Note($"DUEL WON: the lord fell after {bt.lordDiedAt - bt.lordSpawnAt:0.0} s; hero took {Hero.Dmg - duelDmg0:0} damage in {Hero.Hits - duelHits0} hits, rolled {Hero.DodgesUsed - duelDodges0} times, ended at {(h ? h.Hp / h.HpMax : 0):P0} with {(h ? h.Flasks : 0)} flasks");
                lastDuelPhase = bt.duelPhase;
            }
            if (bt.duelPhase == 2 && !duelShot && bt.time > bt.lordSpawnAt + 6f) { duelShot = true; Shot("10_duel"); }
            if (bt.duelPhase == 2 && !duelShot2 && bt.time > bt.lordSpawnAt + 15f) { duelShot2 = true; Shot("10_duel_b"); }
            if (bt.duelPhase == 2 && h && h.Dead && !duelLostNoted)
            {
                duelLostNoted = true;
                Note($"DUEL LOST after {bt.time - bt.lordSpawnAt:0.0} s: the lord at {(bt.lord ? bt.lord.hp / bt.lord.maxHp : 0):P0}; hero took {Hero.Dmg - duelDmg0:0} damage in {Hero.Hits - duelHits0} hits, rolled {Hero.DodgesUsed - duelDodges0} times");
            }
        }

        float circleSign = 1f, nextBeat;
        static readonly bool NoRoll = Environment.GetCommandLineArgs().Any(a => a == "-noroll");   // test: never roll the lord's blows
        string recDir; bool recording; readonly HashSet<string> recorded = new();
        // round 20: the mid-battle weapon swap and the Warden's lifetime (dps on the Warden)
        float swapAt = -1f, wardenAlive; bool swapped; WeaponType swapTo;
        bool gaitChecked; string gaitLine = "";
        static readonly float AutoZoom = AutoZoomArg();
        static float AutoZoomArg() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-autozoom"); return i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var z) ? z : -1f; }
        static readonly int ArenaWagersArg = ArenaWagersParse();
        static int ArenaWagersParse() { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-wagers"); return i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out var n) ? n : 0; }
        int lastArenaWave = -1; float arenaShotAt = -1f; bool portalHooked;
        readonly Dictionary<Domain, int> offeredDomains = new();   // round 27: the Domains of every skill card offered (bring three)
        bool regentMin1; string lastRegentObj = ""; float regentShotAt = -1f; int regentShots;
        bool r30At20, r30BearerWas, r30HexShot, r30FinalDone; float r30BearerShotAt = -1f, r30HexAt = -1f, r30FinalAt = -1f; int r30Bearers, r30FinalN;
        static List<Domain> DomainsArg()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-domains"); if (i < 0 || i + 1 >= a.Length) return null;
            var l = new List<Domain>(); foreach (var n in a[i + 1].Split(',')) if (Enum.TryParse<Domain>(n.Trim(), true, out var d)) l.Add(d);
            return l.Count == 3 ? l : null;
        }
        public static int ArgInt(string name, int def) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out var n) ? n : def; }
        static readonly bool hitShots = Environment.GetCommandLineArgs().Contains("-hitshots"); int lastHitN, hitShotN;
        void ReadSwap()
        {
            var a = Arg("-swapweapon"); if (string.IsNullOrEmpty(a)) return;
            var p = a.Split(':');
            if (p.Length == 2 && float.TryParse(p[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var t) && Enum.TryParse<WeaponType>(p[1], true, out var w)) { swapAt = t; swapTo = w; }
        }
        void RecordTriggers(Battle bt, Hero h, int alive)
        {
            // round 10 (auto-aim) clips
            // round 12: the province endings
            if (!recorded.Contains("treasure_ending") && bt.endKind == "Treasure" && bt.time >= bt.duration - 0.2f) { StartCoroutine(Record("treasure_ending", 7f)); return; }
            if (!recorded.Contains("elite_ending") && bt.endKind == "Elite" && bt.time >= bt.duration + 1f) { StartCoroutine(Record("elite_ending", 8f)); return; }
            if (recDir != null && Environment.GetCommandLineArgs().Any(a => a == "-endingsonly")) return;
            // round 20 (-typeclip [sec]): 8 s of the worn type in a crowd (40+ alive), from that time on (default 70 s)
            if (Environment.GetCommandLineArgs().Any(a => a == "-typeclip"))
            {
                float from = float.TryParse(Arg("-typeclip") ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var tc) ? tc : 70f;
                if (!recorded.Contains("type") && bt.time >= from && alive >= 40) { recorded.Add("type"); StartCoroutine(Record("type_" + Hero.TypeName.ToLowerInvariant().Replace(" ", "_").Replace("(", "").Replace(")", ""), 8f)); }
                return;
            }
            // round 20 (-swapweapon): 12 s before and 12 s after the swap, one clip
            if (swapAt > 0f)
            {
                if (!recorded.Contains("swap") && bt.time >= swapAt - 12f) { recorded.Add("swap"); StartCoroutine(Record("swap_sword_to_" + swapTo.ToString().ToLowerInvariant(), 24f)); }
                return;
            }
            // round 19 (-chestclip): the Warden's chest piece: from the drop to the pickup
            if (Environment.GetCommandLineArgs().Any(a => a == "-chestclip"))
            {
                return;
            }
            // round 19 (-startclip): the start cut's before / after clip of map 1 battle 1: 0:40-0:52 and 2:20-2:32
            if (Environment.GetCommandLineArgs().Any(a => a == "-startclip"))
            {
                if (!recorded.Contains("start_a") && bt.time >= 40f) StartCoroutine(Record("start_a", 12f));
                else if (!recorded.Contains("start_b") && bt.time >= 140f) StartCoroutine(Record("start_b", 12f));
                return;
            }
            if (!recorded.Contains("autoaim_crowd") && alive >= 50) { StartCoroutine(Record("autoaim_crowd", 5f)); return; }
            if (!recorded.Contains("facing_kite") && bt.time >= 75f && bt.duelPhase == 0) { StartCoroutine(Record("facing_kite", 5f)); return; }
            if (!recorded.Contains("zones_clusters") && bt.duelPhase == 0 && Battle.Build != null && Battle.Build.skills.Any(s => s.def.form == Form.Zone && s.def.id == "hoarfrost" && s.cd <= 0.3f) && alive >= 30)
            { StartCoroutine(Record("zones_clusters", 5f)); return; }
            if (!recorded.Contains("autofire_aim") && bt.time >= 30f) StartCoroutine(Record("autofire_aim", 5f));
            else if (!recorded.Contains("high_crowd") && alive >= 100) StartCoroutine(Record("high_crowd", 5f));
            else if (!recorded.Contains("lord_sigil_horde") && Hero.LordSigilOwned && h.SigilReady && alive >= 60 && Horde.I && Horde.I.CountNear(h.transform.position, 9f) >= 15)
            { StartCoroutine(Record("lord_sigil_horde", 4f)); }
            else if (!recorded.Contains("horde_recede") && bt.duelPhase == 1) StartCoroutine(Record("horde_recede", 5f));
            else if (!recorded.Contains("lord_duel") && bt.duelPhase == 2 && bt.time > bt.lordSpawnAt + 3f) StartCoroutine(Record("lord_duel", 12f));
        }

        bool sweepDone;
        /// Round 14 (-gpusweep): at 95+ alive, hold each render setting for 4.5 s and average the GPU frame time over the last
        /// 3 s, twice round, on the same crowd. In memory only; everything is put back at the end.
        IEnumerator GpuSweep()
        {
            sweeping = true; sweepDone = true;
            Note("gpu sweep: " + RenderTuning.SceneNote());
            var configs = new (string name, Action on)[]
            {
                ("base", () => { }),
                ("skeleton shadows off", () => { RenderTuning.SkeletonShadowsOff = true; }),
                ("point/spot light shadows off", () => RenderTuning.AdditionalShadows(false)),
                ("2 cascades", () => RenderTuning.Shadows(-1, 2)),
                ("shadow distance 35 m", () => RenderTuning.Shadows(35, -1)),
                ("MSAA off", () => RenderTuning.Msaa(1)),
                ("all four off", () => { RenderTuning.SkeletonShadowsOff = true; RenderTuning.AdditionalShadows(false); RenderTuning.Shadows(-1, 2); RenderTuning.Msaa(1); }),
            };
            var sums = new Dictionary<string, List<float>>();
            for (int round = 0; round < 2; round++)
                foreach (var (name, on) in configs)
                {
                    RenderTuning.Reset(); on(); RenderTuning.ApplySkeletonShadows();
                    yield return new WaitForSecondsRealtime(1.5f);
                    var g = new List<float>(); double tris = 0, sh = 0, al = 0; int n = 0;
                    float end = Time.realtimeSinceStartup + 3f;
                    while (Time.realtimeSinceStartup < end)
                    {
                        yield return null;
                        FrameTimingManager.CaptureFrameTimings();
                        if (FrameTimingManager.GetLatestTimings(1, timings) > 0 && timings[0].gpuFrameTime > 0) g.Add((float)timings[0].gpuFrameTime);
                        if (recTris.Valid) tris += recTris.LastValue; if (recShadow.Valid) sh += recShadow.LastValue; al += Horde.I ? Horde.I.Alive : 0; n++;
                    }
                    if (!sums.TryGetValue(name, out var l)) sums[name] = l = new List<float>();
                    if (g.Count > 0) l.Add(g.Average());
                    Note($"gpu sweep {round + 1}: {name,-30} gpu {(g.Count > 0 ? g.Average() : 0):0.0} ms (max {(g.Count > 0 ? g.Max() : 0):0.0}), triangles {tris / Math.Max(1, n):0}, shadow casters {sh / Math.Max(1, n):0}, alive {al / Math.Max(1, n):0}");
                }
            RenderTuning.Reset();
            Note("gpu sweep averages: " + string.Join("; ", sums.Select(kv => $"{kv.Key} {(kv.Value.Count > 0 ? kv.Value.Average() : 0):0.0} ms")));
            sweeping = false;
        }

        IEnumerator Record(string name, float seconds)
        {
            recording = true; recorded.Add(name);
            string od = Path.Combine(recDir, name); Directory.CreateDirectory(od);
            int frames = Mathf.RoundToInt(seconds * 30f);
            Time.captureFramerate = 30;
            var cam = Camera.main;
            for (int f = 0; f < frames; f++)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(od, $"f_{f:0000}.png"));
                // round 18 probe (lead: "untextured enemies"): what each body on screen is wearing in this frame
                if (cam)
                {
                    var sb = new System.Text.StringBuilder();
                    foreach (var e in Enemy.All)
                    {
                        if (!e || e.model == null) continue;
                        var sp = cam.WorldToScreenPoint(e.Pos + Vector3.up * 1f);
                        if (sp.z < 0 || sp.x < 0 || sp.y < 0 || sp.x > Screen.width || sp.y > Screen.height) continue;
                        sb.AppendLine($"{sp.x:0},{Screen.height - sp.y:0},{e.model.key},{e.MatProbe}");
                    }
                    File.WriteAllText(Path.Combine(od, $"f_{f:0000}.txt"), sb.ToString());
                }
                yield return null;
            }
            Time.captureFramerate = 0;
            recording = false;
            Note($"clip {name}: {frames} frames at 30 fps");
        }

#if GM_DEBUG
        static readonly bool SeekSoundContact = Environment.GetCommandLineArgs().Contains("-soundcontact");
#endif
        void Drive(Hero h)
        {
            var it = h.intent; it.Clear();
#if GM_DEBUG
            if (StayForLoss(h)) return;
#endif
            if (camPassActive) return;   // round 34: the camera pass moves the hero itself
            if (h.Dead || Horde.I == null) return;
            if (plan == "idle" && Battle.I && Battle.I.time >= 120f) return;   // round 17 (pacing brief): from 2:00 stand still; no move, roll or flask
            Vector3 p = h.transform.position;
            Enemy target = null; float bd = float.MaxValue; int close = 0; bool danger = false; Vector3 crowd = Vector3.zero;
            foreach (var e in Enemy.All)
            {
                if (!e.Alive || e.state == Enemy.State.Rising) continue;
                Vector3 d = e.Pos - p; d.y = 0; float m = d.magnitude;
                float score = m - (e.kind.elite || e.kind.boss || e.kind.captain ? 3f : 0f);
                if (MarchRun.Active && Battle.I.regent)
                {
                    if (e.warded) continue;
                    if (e == Battle.I.ExposedRegent || e.kind.id == "oathbearer") score -= 50f;
                }
                if (score < bd) { bd = score; target = e; }
                if (m < 3f) { close++; crowd += d; }
                if (e.state == Enemy.State.Tell && m < e.kind.range * e.scaleMul + 1.2f && e.timer > e.hitTime - 0.3f) danger = true;
                if (e.curAttack != null && e.curAttack.StartsWith("e_slam") && e.state == Enemy.State.Tell && (h.transform.position - e.slamAt).sqrMagnitude < 20f) danger = true;
            }
            bool firstLord = marchReview && MarchRun.Current.Line == 3 && Battle.I.Named is Enemy named &&
                named.kind.behaviour == "lord";
            if (h.Hp < h.HpMax * (firstLord ? .60f : .40f) && h.Flasks > 0) it.flask = true;
            if (!target) { it.move = (Battle.I ? Battle.I.centre - p : Vector3.zero); it.move.y = 0; it.move = Vector3.ClampMagnitude(it.move * 0.2f, 1f); it.aim = h.transform.forward; return; }
            Vector3 to = target.Pos - p; to.y = 0; float dist = to.magnitude;
            it.aim = dist > 0.01f ? to / dist : h.transform.forward;
            h.aimPoint = target.Pos; h.hasAimPoint = true;       // round 9: the "cursor" sits on the target
            if (!Hero.SigilInputTest && h.SigilReady && (Horde.I.CountNear(p, 8f) > 0 || target.kind.behaviour == "lord" && dist < 7f)) it.sigil = true;
            // the lord: roll his committed blows, the leap's mark and the spike lanes
            Vector3 lAway = Vector3.zero; bool lordDanger = false;
            foreach (var e in Enemy.All)
            {
                if (!e.Alive || e.kind.behaviour != "lord" || e.state != Enemy.State.Tell || e.timer < e.hitTime - 0.38f) continue;
                if (e.curAttack == "l_leap") { Vector3 d = p - e.slamAt; d.y = 0; if (d.magnitude < 4.2f) { lordDanger = true; lAway = d.sqrMagnitude > 0.01f ? d : -it.aim; } }
                else if (e.curAttack != "l_spikes" && (e.Pos - p).magnitude < 5.2f) { Vector3 d = p - e.Pos; d.y = 0; lordDanger = true; lAway = Vector3.Cross(Vector3.up, d) + d * 0.6f; }
            }
            if (Horde.I.LaneThreat(p, firstLord ? .65f : .4f, out var ld))
            {
                float side = firstLord ? circleSign : rng.NextDouble() < .5 ? -1f : 1f;
                lAway = Vector3.Cross(Vector3.up, ld) * side;
                if (firstLord && !lordDanger && !Horde.I.LaneThreat(p, .25f, out _) && !NoRoll)
                {
                    // Step across the lane as soon as it is marked, saving the roll for the rising spikes.
                    it.move = lAway;
                    return;
                }
                lordDanger = true;
            }
            if (lordDanger && !NoRoll)
            {
                it.move = lAway.sqrMagnitude > 0.01f ? lAway.normalized : -it.aim;
                if (h.Dodges > 0) it.dodge = true;
                return;
            }
            var build = Battle.Build;
            // A8: the Penitent never has a flask and heals by killing, so its bot keeps fighting at low life like a player would
            bool lowHp = h.Hp < h.HpMax * 0.3f && h.Flasks == 0 && !Setups.PenitentBattle;
            if ((danger || close >= 7) && h.Dodges > 0 && rng.NextDouble() < 0.5)
            {
                Vector3 away = crowd.sqrMagnitude > 0.01f ? -crowd.normalized : -it.aim;
                it.move = Quaternion.Euler(0, (float)(rng.NextDouble() * 60 - 30), 0) * away; it.dodge = true; return;
            }
            if (lowHp) { Vector3 away = crowd.sqrMagnitude > 0.01f ? -crowd.normalized : -it.aim; it.move = away; }
            for (int i = 0; build != null && i < build.skills.Count; i++)
            {
                var s = build.skills[i];
                if (s.cd > 0) continue;
                bool useful = s.def.form == Form.Ward ? close > 0 || h.Hp < h.HpMax * 0.6f : s.def.form == Form.Projectile ? dist < 18f : dist < (s.def.form == Form.Zone ? 8f : 4f);
                // round 8b: like a player, don't commit to a Strike skill's wind-up while a blow is about to land
                if (useful && s.def.form == Form.Strike && danger) continue;
                if (useful) { it.skill[i] = true; break; }
            }
            if (h.ultimate01 >= 1f && close > 0) it.ult = true;
            if (!Hero.Manual)
            {
                // round 9, auto-fire: play it like a survivors game: the sword and spells fire on their own, so keep moving,
                // back off and circle when the ring closes, close in on a lone target (the lord) and circle it at reach
                Vector3 c = crowd.sqrMagnitude > 0.01f ? crowd.normalized : it.aim;
                Vector3 tang = Vector3.Cross(Vector3.up, c) * (circleSign);
                if (close >= 3 || lowHp) it.move = (-c * 0.8f + tang * 0.6f).normalized;
                else if (dist > 2.6f) it.move = it.aim;
                else it.move = tang * 0.6f;
                // round 17: an archer within 16 m: walk at it (it dies to a few blows), unless crowded or low
                if (!lowHp && close < 4)
                {
                    Enemy arch = null; float ad = 16f;
                    foreach (var e in Enemy.All) { if (!e.Alive || e.kind.behaviour != "archer") continue; Vector3 dv = e.Pos - p; dv.y = 0; float m = dv.magnitude; if (m < ad) { ad = m; arch = e; } }
                    if (arch) { Vector3 ta = arch.Pos - p; ta.y = 0; it.move = (ta.normalized * 0.8f + it.move * 0.3f).normalized; }
                }
                if (rng.NextDouble() < 0.004) circleSign = -circleSign;
                return;
            }
            if (dist > 2.3f && !lowHp) it.move = it.aim;
            else if (!lowHp) { if (rng.NextDouble() < 0.08) it.heavy = true; else it.attack = true; }
        }

        // ------------------------------------------------------------------ output

        int shotFramesLeft; readonly List<string> shotStalls = new();
        void Shot(string name)
        {
            lastShotAt = Time.realtimeSinceStartup; shotFramesLeft = 2;
            if (AutoPilotSetupSweep.SkipShots) return;   // A4: the setup sweep takes no screenshots
            shots++;
            string path = Path.Combine(dir, name + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Note($"shot {name}");
        }

        /// Round 29: VFX's demon portal at a real stair top, from the terrace: opening (0.5 s), demons coming through (1.8 s),
        /// closing (3.6 s after the call: hold 2.9 s, so the close starts at 3.9 s; the last shot at 4.1 s).
        int portalShots;
        void OnPortal(Vector3 pos, Vector3 into, float hold)
        {
            if (portalShots >= 1) return;   // one portal (four open at once on a big wave: one camera)
            int n = ++portalShots; var bt = Battle.I; if (!bt) return;
            float close = Gravemarch.FX.GMFxPortal.OpenTime + hold;
            StartCoroutine(PortalShot(pos, into, $"29_portal_{n}_a_opening", 0.5f));
            StartCoroutine(PortalShot(pos, into, $"29_portal_{n}_b_coming_through", 1.9f));
            StartCoroutine(PortalShot(pos, into, $"29_portal_{n}_c_closing", close + 0.25f));
        }
        IEnumerator PortalShot(Vector3 pos, Vector3 into, string name, float after)
        {
            yield return new WaitForSeconds(after);
            var rig = CameraRig.I; var cam = GM.I ? GM.I.cam : Camera.main; if (!cam) yield break;
            while (Time.realtimeSinceStartup - lastShotAt < 0.2f) yield return null;
            var keepPos = cam.transform.localPosition; var keepRot = cam.transform.localRotation; float keepFov = cam.fieldOfView;
            bool rigOn = rig && rig.enabled; if (rig) rig.enabled = false;
            Vector3 side = Vector3.Cross(Vector3.up, into);
            Vector3 cp = pos + into * 10f + side * 3f + Vector3.up * 5.5f;
            cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(pos + Vector3.up * 1.4f + into * 1.5f - cp));
            cam.fieldOfView = 50f;
            yield return null;
            Shot(name);
            yield return new WaitForEndOfFrame();
            yield return null;
            cam.fieldOfView = keepFov; cam.transform.localPosition = keepPos; cam.transform.localRotation = keepRot;
            if (rig) rig.enabled = rigOn;
        }

        /// Round 29: the whole terrace from high above (the game camera is moved for one frame, then given back).
        IEnumerator HighArenaShot(Battle bt, string name, float after)
        {
            yield return new WaitForSeconds(after);
            var rig = CameraRig.I; var cam = GM.I ? GM.I.cam : Camera.main; if (!cam || !bt) yield break;
            while (Time.realtimeSinceStartup - lastShotAt < 0.2f) yield return null;
            Vector3 c = bt.centre, toHero = bt.heroStart - c; toHero.y = 0; toHero = toHero.sqrMagnitude > 0.01f ? toHero.normalized : Vector3.back;
            var keepPos = cam.transform.localPosition; var keepRot = cam.transform.localRotation; float keepFov = cam.fieldOfView;
            bool rigOn = rig && rig.enabled; if (rig) rig.enabled = false;
            Vector3 cp = c + toHero * bt.fieldRadius * 0.3f + Vector3.up * bt.fieldRadius * 2.0f;
            cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(c - cp));
            cam.fieldOfView = 58f;
            // the HUD off for this one frame (it covers the near stair)
            var hud = FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(cv => cv.enabled).ToList();
            foreach (var cv in hud) cv.enabled = false;
            yield return null;
            Shot(name);
            yield return new WaitForEndOfFrame();
            yield return null;
            foreach (var cv in hud) if (cv) cv.enabled = true;
            cam.fieldOfView = keepFov; cam.transform.localPosition = keepPos; cam.transform.localRotation = keepRot;
            if (rig) rig.enabled = rigOn;
        }

        // One row per battle second containing an aim decision while the Regent can take damage.
        // Any missed eligible choice makes the second "other", even if another attack chose him.
        int aimSecond = -1, aimEligible, aimRegent;
        string aimAttack;
        float aimDist, aimReach;
        internal void AimChoice(Enemy target, float reach, string attack)
        {
            var bt = Battle.I;
            var regent = bt ? bt.ExposedRegent : null;
            if (!regent || !Hero.I) return;
            int second = Mathf.FloorToInt(bt.time);
            if (second != aimSecond) { FlushAimSecond(); aimSecond = second; }
            Vector3 delta = regent.Pos - Hero.I.transform.position;
            delta.y = 0;
            float dist = delta.magnitude;
            bool eligible = dist <= reach;
            if (aimAttack == null || eligible && (aimEligible == 0 || target != regent))
            {
                aimAttack = attack; aimDist = dist; aimReach = reach;
            }
            if (!eligible) return;
            aimEligible++;
            if (target == regent) aimRegent++;
        }

        void FlushAimSecond()
        {
            if (aimSecond < 0) return;
            string choice = aimEligible > 0 && aimEligible == aimRegent ? "Regent" : "other";
            Debug.Log($"[AutoAim] t={aimSecond} target={choice} dist={aimDist:F2} attack={aimAttack} reach={aimReach:F2} eligibleChoices={aimEligible} regentChoices={aimRegent}");
            aimSecond = -1; aimEligible = aimRegent = 0; aimAttack = null;
        }

        void Note(string s) { log.Add($"{Time.realtimeSinceStartup - t0,7:0.0}s {s}"); Debug.Log("[AutoPilot] " + s); }

        void Report()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Gravemarch autotest {DateTime.Now:yyyy-MM-dd HH:mm}  plan {plan}  crowd cap {(CrowdCap > 0 ? CrowdCap : 110)}  {Screen.width}x{Screen.height}  {SystemInfo.graphicsDeviceName}");
            if (frameMs.Count > 0)
            {
                var s = frameMs.OrderBy(x => x).ToList();
                float avg = 1000f / s.Average();
                float p99 = 1000f / s[Mathf.Min(s.Count - 1, (int)(s.Count * 0.99f))];
                sb.AppendLine($"fps: average {avg:0} | 1% low {p99:0} | frames {s.Count}");
            }
            foreach (var l in battleStats) sb.AppendLine(l);
            sb.AppendLine($"enemies: peak alive {peakAlive} | fps while 100+ alive: average {(fpsAtPeakN > 0 ? fpsAtPeakSum / fpsAtPeakN : 0):0} over {fpsAtPeakN} frames, min {(fpsAtPeakN > 0 ? minFpsHeavy : 0):0}");
            if (marchCrowdFrameMs.Count > 0)
            {
                marchCrowdFrameMs.Sort();
                float p99 = marchCrowdFrameMs[(int)(marchCrowdFrameMs.Count * .99f)];
                sb.AppendLine($"fps while 80+ alive: average {1000f / marchCrowdFrameMs.Average():0} | 1% low {1000f / p99:0} | frames {marchCrowdFrameMs.Count}");
            }
            var b = GM.I?.campaign?.build;
            if (b != null)
            {
                sb.AppendLine($"level {b.level}  skills: {string.Join("; ", b.skills.Select(x => $"{b.Name(x)} L{x.level}{(x.runes.Count > 0 ? " [" + string.Join(",", x.runes.Select(r => r.name)) + "]" : "")}"))}  keystones: {string.Join(",", b.keystones.Select(k => k.name))}");
                sb.AppendLine("ranks: " + string.Join(" ", b.RankTable().Select(k => k.Key + "=" + k.Value)));
            }
            var hh = Hero.I;
            sb.AppendLine($"exposure: locked in strikes {Hero.StrikeTime:0.0} s, in spells {Hero.SpellTime:0.0} s; hits taken {Hero.Hits} (during strikes {Hero.StrikeHits}, during spells {Hero.SpellHits}); damage {Hero.Dmg:0} (during strikes {Hero.StrikeDmg:0} = {(Hero.Dmg > 0 ? Hero.StrikeDmg / Hero.Dmg : 0):P0}, during spells {Hero.SpellDmg:0}); seed {Seed}, plan {plan}, legacy anims {Hero.LegacyAnim}");
            sb.AppendLine($"flasks: refilled from kills {Hero.FlasksRefilled}, left at the end {(Hero.I ? Hero.I.Flasks : 0)}; abilities {(Abilities.On ? "always-on" : "cast")}");
            sb.AppendLine($"hero: lowest health {minHp01:P0} of max during battle (below half: {(minHp01 < 0.5f ? "yes" : "no")}), flasks used {(GM.I?.LastResult?.flasksUsed ?? 0)}, damage taken {(GM.I?.LastResult?.damageTaken ?? 0)}");
            sb.AppendLine($"pool pre-warm: {(NoPrewarm ? "OFF (profiling run)" : "on")}; slow frames with 100+ alive (dt > 16.7 ms), with what the frame before did:");
            foreach (var l in slowFrames) sb.AppendLine("  " + l);
            sb.AppendLine($"screenshot stalls (the autotest's own PNG writes, not counted as hitches): {shotStalls.Count}{(shotStalls.Count > 0 ? ": " + string.Join(", ", shotStalls) : "")}");
            sb.AppendLine($"hitch frames with 90+ alive (dt > {hitchSec * 1000f:0.0} ms): {hitchFrames.Count}{(hitchFrames.Count >= 80 ? " (first 80)" : "")}");
            foreach (var l in hitchFrames) sb.AppendLine("  " + l);
            sb.AppendLine("typical frames with 100+ alive, for comparison:");
            foreach (var l in typicalFrames) sb.AppendLine("  " + l);
            sb.AppendLine($"level-up offers: {offerDelays.Count}, delay after the levelling kill: {(offerDelays.Count > 0 ? string.Join(", ", offerDelays.Select(d => d.ToString("0.00"))) : "-")} s");
            sb.AppendLine($"cards shown after the last levelling-blow victim landed by: {(landMargins.Count > 0 ? string.Join(", ", landMargins.Select(d => d.ToString("0.00"))) : "-")} s (must be >= 0)");
            sb.AppendLine("cards:"); foreach (var c in cardLog) sb.AppendLine("  " + c);
            if (fxShots.Count > 0)
                sb.AppendLine("FX cases with 0 live particles at peak: " + (zeroParticleFx.Count == 0 ? "none" : string.Join(", ", zeroParticleFx)));
            sb.AppendLine($"errors: {errors.Count}"); foreach (var e in errors) sb.AppendLine("  " + e);
            sb.AppendLine("log:"); foreach (var l in log) sb.AppendLine("  " + l);
            File.WriteAllText(Path.Combine(dir, "report.txt"), sb.ToString());
        }
    }
}
