using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    /// Gravemarch's game flow (Title -> Muster Hall -> MarchRoute -> Battle), the
    /// GameRequests the UI calls, and the in-memory campaign. Lives in the Boot scene and persists.
    public partial class GM : MonoBehaviour // round 35 (Ending): result and recovery bridge in RegentEndingFlow
    {
        public static GM I;
        public Campaign campaign;
        public CameraRig rig;
        public Camera cam;
        public string[] battleScenes = { "Battle_ColdHarrow" };
        public string mapScene = "Conquest_Harrowmark_Wide";   // round 12: World's 20-province step-3 map
        public string titleScene;
        public const string StandInBattle = "GM_StandIn_Battle", StandInMap = "GM_StandIn_Map";
        public bool HasUI;

        FlowState beforeCards = FlowState.Battle, beforePause = FlowState.Battle;
        List<Offer> offers; Action afterCards;
        System.Random rng = new();
        /// Autotest -seed: card offers come from this generator.
        public void SeedOffers(int seed) { rng = new System.Random(seed); }
        Hero hero; Horde horde; Battle battle;
        string pendingSite; bool loading, startFreshOnTitle;
        Campaign.Province attacking;
        public float fps;

        void Awake()
        {
            if (I && I != this) { Destroy(gameObject); return; }
#if GM_SANDBOX
            Gear.NoPersist = true;
            if (AutoPilot.StoreShotsRequested && !AutoPilot.OpenIsolatedSaveFolder())
            {
                enabled = false; Application.Quit(2); return;
            }
#else
            bool autotest = AutoPilot.Requested() || GMTitleScreen.TestNewGame || LordSigilTest.Requested;
#if GM_DEBUG
            if (DebugPanel.TestRequested && !autotest)
            {
                Debug.LogError("[DebugPanel test] Supply -autotest and an isolated -savedir.");
                enabled = false; Application.Quit(2); return;
            }
#endif
            if (autotest && !AutoPilot.OpenIsolatedSaveFolder())
            {
                enabled = false; Application.Quit(2); return;
            }
            if (LordSigilTest.Requested && !LordSigilTest.Configure())
            {
                enabled = false; Application.Quit(2); return;
            }
            if (GMMapShots.Requested && !GMMapShots.Isolated(GMMapUi.Argument("-savedir")))
            {
                Debug.LogError("[Map UI] Supply an isolated -savedir in the lane.");
                enabled = false; Application.Quit(2); return;
            }
#endif
            I = this;
            // the Boot scene's other roots (the UI root, an EventSystem) live as long as GM does
            foreach (var g in gameObject.scene.GetRootGameObjects()) if (g != gameObject) DontDestroyOnLoad(g);
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            var lib = Library.I;
            if (lib && lib.sceneNames != null && lib.sceneNames.Count > 0)
            {
                var b = lib.sceneNames.Where(s => s.StartsWith("Battle_")).ToArray();
                if (b.Length > 0) battleScenes = b;
                // map A until the owner picks one of World's four maps
                // the owner chose map B (2026-11-17)
                var m = lib.sceneNames.Contains("Conquest_Harrowmark_Wide") ? "Conquest_Harrowmark_Wide" : lib.sceneNames.Contains("Conquest_Harrowmark_B") ? "Conquest_Harrowmark_B" : lib.sceneNames.Contains("Conquest_Harrowmark") ? "Conquest_Harrowmark" : lib.sceneNames.FirstOrDefault(s => s.StartsWith("Conquest"));
                if (m != null) mapScene = m;
                titleScene = lib.sceneNames.FirstOrDefault(s => s.StartsWith("Title_"));
            }
            GameRequests.ChooseCard = ChooseCard;
            GameRequests.ChooseBattleDomains = ChooseBattleDomains;   // round 27
            GameRequests.ChooseSigil = ChooseSigil;
            Battle.SigilGranted = id => { if (campaign != null && !campaign.sigils.Contains(id)) campaign.sigils.Add(id); if (campaign != null && string.IsNullOrEmpty(campaign.carried)) campaign.carried = id; PublishMap(); };
            Battle.SigilCarry = id => { if (campaign == null || string.IsNullOrEmpty(id)) return; if (!campaign.sigils.Contains(id)) campaign.sigils.Add(id); campaign.carried = id; PublishMap(); };   // round 31: "Take <Sigil>"
            GameRequests.StartNewGame = StartNewGame;
            GameRequests.AttackProvince = AttackProvince;
            GameRequests.Pause = Pause;
            GameRequests.Resume = Resume;
            GameRequests.QuitToTitle = QuitToTitle;
            GameRequests.ReturnToMap = ReturnToMap;
            GameRequests.SelectProvince = SelectProvince;
            GameRequests.ContinueGame = ContinueGame;
            // Resolve the save paths before archiving any pre-fixed-gear files.
#if GM_SANDBOX
            GameState.HasSave = false;
#else
            if (!autotest) { var sa = Environment.GetCommandLineArgs(); int si = Array.FindIndex(sa, a => string.Equals(a, "-savedir", StringComparison.OrdinalIgnoreCase)); if (si >= 0 && si < sa.Length - 1) { System.IO.Directory.CreateDirectory(sa[si + 1]); Campaign.SavePathOverride = System.IO.Path.Combine(sa[si + 1], "gravemarch_save.json"); Gear.SavePathOverride = System.IO.Path.Combine(sa[si + 1], "gravemarch_gear.json"); Debug.Log("[GM] test save folder " + sa[si + 1]); } }
#if GM_HALL_SANDBOX
            // The Muster Hall sandbox keeps its saves beside the exe, never in the owner's save folder.
            if (!autotest && Campaign.SavePathOverride == null)
            {
                string hallSaves = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "SandboxSave");
                System.IO.Directory.CreateDirectory(hallSaves);
                Campaign.SavePathOverride = System.IO.Path.Combine(hallSaves, "gravemarch_save.json");
                Gear.SavePathOverride = System.IO.Path.Combine(hallSaves, "gravemarch_gear.json");
            }
#endif
            bool testRun = AutoPilot.Requested() || ClipCapture.Requested();
            if (!testRun && Campaign.SavePathOverride == null) SaveFiles.CarryOverRename();
#if GM_DEBUG
            // Tests the rename copy between two test folders: -savedir <new> -carryfrom <old>.
            else if (GMMapUi.Argument("-carryfrom") is { Length: > 0 } oldSaves && Campaign.SavePathOverride != null)
                SaveFiles.CarryOver(oldSaves, System.IO.Path.GetDirectoryName(Campaign.SavePathOverride));
#endif
            if (!LordSigilTest.Requested && (!testRun || Campaign.SavePathOverride != null)) Campaign.RecoverSaves();
            if (!LordSigilTest.Requested && (!testRun || Campaign.SavePathOverride != null))
                startFreshOnTitle = Campaign.ArchiveOldSaves() && !testRun;
            GameState.HasSave = Campaign.HasSave;
#endif
            GameState.GearLocked = true;
            // the UI's pause screen lists the march's keystones through this hook
            global::GMPauseScreen.Keystones = () => campaign?.build.keystones.Select(k => k.name).ToList() ?? new List<string>();
            Battle.Finished = OnBattleFinished;
            MakeCamera();
            HasUI = FindAnyObjectByType<Canvas>(FindObjectsInactive.Include) != null;
            if (!HasUI) gameObject.AddComponent<FallbackUI>();
            if (AutoPilot.StoreShotsRequested) gameObject.AddComponent<AutoPilot>();
#if !GM_SANDBOX
            else if (AutoPilot.CaptainFxShotsRequested) gameObject.AddComponent<AutoPilot>().StartCaptainFxShots();
            else if (ClipCapture.Requested()) gameObject.AddComponent<ClipCapture>();
            else if (TerraceProof.Requested()) gameObject.AddComponent<TerraceProof>();   // round 26 (Core C): Keep Terrace proof (with -autotest, which keeps saves untouched)
            else if (AutoPilot.Requested()
#if GM_DEBUG
                && !DebugPanel.TestRequested
#endif
            ) gameObject.AddComponent<AutoPilot>();
#endif
#if GM_DEBUG
            if (GMMusterHallProof.Requested) gameObject.AddComponent<GMMusterHallProof>();
#endif
            if (HeroKit.Current.ranged && Environment.GetCommandLineArgs().Contains("-legacyanim")) Hero.LegacyAnim = true;
            // round 9: -manual = round-8 manual combat; -lordsigil = start with the Lord's Sigil (to try it on the horde)
            if (Environment.GetCommandLineArgs().Contains("-manual")) Hero.Manual = true;
            if (Environment.GetCommandLineArgs().Contains("-lordsigil")) Hero.LordSigilOwned = true;
            if (Environment.GetCommandLineArgs().Contains("-castskills")) Abilities.On = false;   // round 11: the round-10 cast skills
            // round 10: auto-aim is the saved setting (default on); -mouseaim forces mouse aim for a test
            Hero.AutoAim = PlayerPrefs.GetInt("gm_autoaim", 1) == 1 && !Environment.GetCommandLineArgs().Contains("-mouseaim");
            { var av = Environment.GetCommandLineArgs(); int ri = Array.IndexOf(av, "-runvariant"); if (ri >= 0 && ri < av.Length - 1) Hero.RunVariant = av[ri + 1]; }
        }

        internal bool LoadingScene => loading;
        // 2026-12-11 owner cleanup: the pause window uses the scene we paused from.
        internal bool MarchPaused => GameState.Flow == FlowState.Paused && beforePause == FlowState.MarchRoute;
        void Start()
        {
            GMOptionsScreen.ApplyFrameRate();   // Awake order must not undo the saved frame rate
            if (AutoPilot.StoreShotsRequested) { Title(); return; }
#if !GM_SANDBOX
            if (GMUIRoot.Instance) marchMap = GMMarchMap.Install(GMUIRoot.Instance);
            if (LordSigilTest.Requested)
            {
                HeroKit.Set("knight");
                Hero.ClipInvulnerable = true;
                StartMarch(new HeroLook { name = HeroKit.Knight.name });
                return;
            }
#endif
#if GM_LOOKS_PORT
            var args = Environment.GetCommandLineArgs();
            int shotArg = Array.IndexOf(args, "-portshots");
            if (shotArg >= 0 && shotArg + 1 < args.Length)
            {
                portShots = System.IO.Path.GetFullPath(args[shotArg + 1]);
                System.IO.Directory.CreateDirectory(portShots);
            }
            StartLooksPort();
            if (portShots != null) StartCoroutine(PortShots());
#elif GM_SANDBOX
            StartForkSandbox();
#else
            Title();
#endif
        }

        void MakeCamera()
        {
            var go = new GameObject("CameraRig");
            DontDestroyOnLoad(go);
            var camGo = new GameObject("MainCamera") { tag = "MainCamera" };
            camGo.transform.SetParent(go.transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 60f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 600f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<GMMasterPeakLimiter>();
            var data = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.requiresDepthTexture = true;   // round 7: Sigil ground pieces (Gravemarch/FX/Ground) read the camera depth
            data.requiresColorTexture = true;   // Hovl's scene-colour distortion also runs on quality tiers without an opaque copy.
            data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            rig = go.AddComponent<CameraRig>();
            rig.cam = cam;
            rig.mode = CameraRig.Mode.Orbit;
        }

        void Update()
        {
            if (RegentEnding.Active) return; // round 35 (Ending): the shot owns the cursor and game input
#if GM_LOOKS_PORT
            if (portShots == null) LooksPortKeys();
            else if (!loading && GameState.Flow == FlowState.LevelUp) ChooseCard(0);
#endif
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 1e-4f), 0.05f);
            var f = GameState.Flow;
            bool stagingShot = AutoPilot.I && AutoPilot.I.StagingStoreShot;
            GameInput.Locked = (AutoPilot.I && AutoPilot.IdleMarchRequested) || stagingShot ||
                (GMUIRoot.Instance && GMUIRoot.Instance.HeroTravelCovered) ||
                f != FlowState.Battle || GameState.SigilChoiceOpen;
            // round 9: the high camera aims with a visible cursor (confined to the window); third person locks it
            bool high = CameraRig.I && CameraRig.I.CursorAims && !(Hero.I && Hero.I.AutoAimOn);   // round 23 (Core B): the cursor aims only with -oldmouse   // auto-aim: the cursor stays free for the menus
            bool lockCursor = f == FlowState.Battle && !GameState.SigilChoiceOpen && Application.isFocused && !(AutoPilot.I) && !high;
#if GM_SANDBOX
            if (SandboxArena.Current)
            {
                // 12 Dec owner: "the camera is stuck". The Sorcerer Paths sandbox plays like a real battle:
                // the cursor locks so the mouse turns the camera. Other sandbox modes keep a free cursor for their panels.
                if (!SandboxArena.Current.PlaysLikeBattle) lockCursor = false;
                GameInput.Locked |= SandboxArena.Current.ForkReviewRunning;
            }
#endif
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : (f == FlowState.Battle && high && Application.isFocused && !(AutoPilot.I) ? CursorLockMode.Confined : CursorLockMode.None);
            Cursor.visible = !lockCursor && !stagingShot;
            // the UI root handles ESC itself (GMUIRoot.handleEscape); Core only does it when there is no UI
            if (!HasUI)
            {
                if (f == FlowState.Battle && GameInput.Down(Act.Pause)) Pause();
                else if (f == FlowState.Paused && UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame) Resume();
            }
            if (campaign != null)
            {
                GameState.Ranks = campaign.Ranks();
                if (f != FlowState.Battle && f != FlowState.LevelUp && f != FlowState.Paused) PublishSkills();
            }
            if (f == FlowState.Battle || f == FlowState.LevelUp || f == FlowState.Paused) PublishSkills();
        }

        void PublishSkills()
        {
            var b = campaign?.build; if (b == null) return;
#if GM_SANDBOX
            if (MarchRun.Active) b.FillViews(GameState.Skills);
#else
            b.FillViews(GameState.Skills); // The campaign belt has six slots. The sandbox draws its full loadout.
#endif
            GameState.Ultimate = null; GameState.Ultimate01 = 0f;   // round 12 (owner): the old ultimate (V) is removed
            GameState.Level = b.level;
            GameState.Xp01 = Mathf.Clamp01(b.xp / (float)BuildData.XpToNext(b.level));
        }

        public void SetFlow(FlowState f)
        {
            GameState.Flow = f;
            Time.timeScale = f == FlowState.LevelUp || f == FlowState.Paused || GameState.SigilChoiceOpen ? 0f : 1f;   // round 31: the Sigil choice keeps the battle paused
            GameEvents.FlowChanged?.Invoke(f);
        }

        // ------------------------------------------------------------------ requests

#if GM_LOOKS_PORT
        void StartLooksPort()
        {
            campaign = new Campaign { look = new HeroLook() };
            QuickPlayActive = true;
            Gear.NoPersist = true;
            var field = MarchDeal.Battlefield(LooksPortScenes[looksPortIndex]);
            StartQuickBattle(field.Preview(1, qpSeed));
        }

        // looks port sandbox: PageUp / PageDown switch the battlefield (all 12 with the new light)
        internal static readonly string[] LooksPortScenes = {
            "Battle_Blackfen", "Battle_Rimewatch", "Battle_Cinderwick", "Battle_PaleKeep", "Battle_ColdHarrow", "Battle_KeepTerrace",
            "Battle_VesperAbbey", "Battle_GallowsHeath", "Battle_RedwaterFord", "Battle_RedwaterGate", "Battle_CinderSeat", "Battle_Scorchmoor", "Battle_Ironmaw", "Battle_Thornwald", "Battle_ChainedRing" };
        static int looksPortIndex;
        void LooksPortKeys()
        {
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k == null || loading || GameState.Flow != FlowState.Battle) return;
            int step = k.pageDownKey.wasPressedThisFrame ? 1 : k.pageUpKey.wasPressedThisFrame ? -1 : 0;
            if (step == 0) return;
            looksPortIndex = (looksPortIndex + step + LooksPortScenes.Length) % LooksPortScenes.Length;
            EndQuickPlay();
        }
        string portShots;
        IEnumerator PortShots()
        {
            bool wasProtected = Hero.ClipInvulnerable;
            Hero.ClipInvulnerable = true;
            var endOfFrame = new WaitForEndOfFrame();
            for (int i = 0; i < LooksPortScenes.Length; i++)
            {
                while (loading || GameState.Flow != FlowState.Battle) yield return null;
                string n = LooksPortScenes[looksPortIndex].Replace("Battle_", "");
                string prefix = System.IO.Path.Combine(portShots, $"{i + 1:00}_{n}_");
                float start = Time.time, highYaw = rig.yaw, highPitch = rig.pitch;
                rig.SetZoom(1f, true);
                int frames = 0;
                float measured = 0, worst = 0;
                // Read the completed frame before changing the camera. Defer PNG encoding until after b.
                var shots = new List<(string suffix, Texture2D frame)>(3);
                yield return FightFrameAt(6f, "a");
                yield return FightFrameAt(14f);
                rig.SetZoom(0f, true);
                FramePortEnemies();
                yield return FightFrameAt(15f);
                if (!horde.Nearest(hero.transform.position, 7f))
                    FramePortEnemies();
                yield return FightFrameAt(15f, "c");
                rig.yaw = rig.highYaw = highYaw;
                rig.pitch = highPitch;
                rig.SetZoom(1f, true);
                yield return FightFrameAt(25f, "b");
                try
                {
                    foreach (var shot in shots)
                        System.IO.File.WriteAllBytes(prefix + shot.suffix + ".png", shot.frame.EncodeToPNG());
                }
                finally
                {
                    foreach (var shot in shots) Destroy(shot.frame);
                }
                Debug.Log($"[PortShots] {n}: mean fps {frames / measured:0.0}, worst frame {worst * 1000f:0} ms, enemies {Enemy.All.Count}");
                if (i == LooksPortScenes.Length - 1) break;
                looksPortIndex = (looksPortIndex + 1) % LooksPortScenes.Length;
                EndQuickPlay();

                IEnumerator FightFrameAt(float seconds, string suffix = null)
                {
                    do
                    {
                        yield return endOfFrame;
                        if (GameState.Flow == FlowState.Battle && Time.time - start >= 6f)
                        {
                            frames++;
                            measured += Time.unscaledDeltaTime;
                            worst = Mathf.Max(worst, Time.unscaledDeltaTime);
                        }
                    } while (GameState.Flow != FlowState.Battle || Time.time - start < seconds);
                    if (suffix != null) shots.Add((suffix, ScreenCapture.CaptureScreenshotAsTexture()));
                }
            }
            Hero.ClipInvulnerable = wasProtected;
            Debug.Log("[PortShots] done");
            Application.Quit();
        }

        void FramePortEnemies()
        {
            Vector3 p = hero.transform.position;
            var foe = horde.Nearest(p, 7f);
            if (!foe)
            {
                // A stationary hero can wait outside the first road group's sight for the whole capture.
                foreach (float side in new[] { -1.5f, 1.5f })
                {
                    var site = p + rig.Forward * 5f + rig.Right * side;
                    var nav = battle.nav;
                    if (nav != null && (!nav.Snap(site, 4f, out site) || !nav.Reached(site)) &&
                        !nav.RandomReached(p, 3f, 6f, out site)) continue;
                    var extra = horde.Spawn(EnemyKind.Skeleton, site, Quaternion.LookRotation(p - site), false, 1f, 1f);
                    if (!foe) foe = extra;
                }
            }
            if (foe)
            {
                Vector3 d = foe.Pos - p;
                rig.yaw = rig.highYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            }
            rig.pitch = 14f;
        }

        void OnGUI()
        {
            if (portShots != null) return;
            var st = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            GUI.Label(new Rect(12, 8, 900, 28), $"Battle {looksPortIndex + 1}/12: {LooksPortScenes[looksPortIndex].Replace("Battle_", "")}   (PageUp / PageDown to change)", st);
        }
#endif

        void Title()
        {
            MarchRun.Attach(null);
            campaign = null;
            GameState.HasSave = Campaign.HasSave;
            Battle.Build = null;
            GameState.Skills.Clear(); GameState.Ranks = new Dictionary<Domain, int>(); GameState.Boss01 = -1;
            bool titleOk = !string.IsNullOrEmpty(titleScene) && Application.CanStreamedLevelBeLoaded(titleScene);
            StartCoroutine(Load(titleOk ? titleScene : MapSceneName(), () =>
            {
                rig.target = null; rig.lockTarget = null;
                if (titleOk && UseMapCamera(true)) { ShowTitle(); return; }   // World's TitleCamera pose
                UseMapCamera(false);
                var map = FindAnyObjectByType<ConquestMap>();
                Vector3 c = map && map.provinces.Length > 0 ? map.provinces.Where(p => p).Aggregate(Vector3.zero, (a, p) => a + p.transform.position) / map.provinces.Count(p => p) : Vector3.zero;
                rig.orbitCenter = c; rig.orbitRadius = 34f; rig.orbitHeight = 16f; rig.orbitSpeed = 3f; rig.orbitLookHeight = 0f;
                rig.SetMode(CameraRig.Mode.Orbit, 0f);
                ShowTitle();
            }));
        }

        void ShowTitle()
        {
            SetFlow(FlowState.Title);
#if GM_HALL_SANDBOX
            // The hall sandbox opens straight on the Muster Hall (once; BACK shows the title).
            if (hallSandboxFirst && !AutoPilot.I) { hallSandboxFirst = false; startFreshOnTitle = false; StartNewGame(); return; }
#endif
            if (!startFreshOnTitle && !newGameRequested) return;
            startFreshOnTitle = false;
            StartNewGame();
        }

        /// The Muster Hall (roadmap step 11): New Game opens the hall scene; the player picks a hero and a look on the dais.
        internal GMMusterHall HeroPicker { get; private set; }
        public const string MusterHallScene = "MusterHall";
        Campaign hallKnight, hallSorcerer;
#if GM_HALL_SANDBOX
        bool hallSandboxFirst = true;
#endif

        void CloseHeroPicker()
        {
            if (!HeroPicker) return;
            HeroPicker.gameObject.SetActive(false);
            Destroy(HeroPicker.gameObject);
            HeroPicker = null;
        }

        void LoadHeroSlots()
        {
            var current = Campaign.Load();
            hallKnight = Campaign.LoadSlot("knight", current);
            hallSorcerer = Campaign.LoadSlot("sorcerer", current);
            // Deeds (A1): rows the saves already prove (Lord-win milestones, an open Storm), filled in quietly.
            if (DeedsTriggers.Live) { DeedsTriggers.Backfill(hallKnight); DeedsTriggers.Backfill(hallSorcerer); }
        }

        /// C6 (debug players): a hero's hall slot held in memory, never saved (the charsel sandbox's "all open with Storm"
        /// and the charsel audit); MARCH and START ANEW in the hall begin from it as from a saved slot.
        internal void MockHallSlot(int hero, Campaign slot)
        {
            if (hero == 1) hallSorcerer = slot; else hallKnight = slot;
            if (HeroPicker) HeroPicker.MockSlot(hero, slot);
        }

        bool newGameRequested;

        void StartNewGame()
        {
            if (GameState.Flow != FlowState.Title) return;
            if (loading) { newGameRequested = true; return; }
            newGameRequested = false;
            var ui = GMUIRoot.Instance;
            if (ui && ui.HeroTravelCovered) return;
            LoadHeroSlots();
            StartCoroutine(TravelToHall(ui));
        }

        IEnumerator TravelToHall(GMUIRoot ui)
        {
            if (ui) ui.SetHeroTravelCover(true);
            try
            {
                if (ui) yield return ui.FadeHeroTravelCover(0, 1);
                SetFlow(FlowState.ChooseHero);
                yield return Load(MusterHallScene, OpenMusterHall);
                if (ui) yield return ui.FadeHeroTravelCover(1, 0);
            }
            finally
            {
                if (ui) ui.SetHeroTravelCover(false);
            }
        }

        void OpenMusterHall()
        {
            UseMapCamera(false);
            rig.enabled = false;   // the hall drives the camera itself
            HeroPicker = new GameObject("Muster Hall", typeof(RectTransform)).AddComponent<GMMusterHall>();
            HeroPicker.Show(cam, () => { CloseHeroPicker(); rig.enabled = true; Title(); }, BeginHero, hallKnight, hallSorcerer,
                HeroKit.Current == HeroKit.Sorcerer ? 1 : 0, GMMusterHall.MockWins,
                onWear: slot => { if (CanSaveCampaign) slot.SaveWornLook(); });
            Debug.Log("[Title] new game -> " + SceneManager.GetActiveScene().name);
        }

        /// BEGIN / CONTINUE / START ANEW from the hall, with the chosen difficulty (1 Night, 2 Storm) for a new campaign.
        /// There is no create-hero step: heroes are titles only.
        void BeginHero(string id, bool fresh, int lookIndex, int tier) => BeginHero(id, fresh, lookIndex, tier, null);

        /// Setups (A2 seam for the A6 picker): setupId is the setup a new march begins with (ignored by CONTINUE, which
        /// keeps the saved march's setup); null = the -setup flag, else the plain start.
        internal void BeginHero(string id, bool fresh, int lookIndex, int tier, string setupId)
        {
            var ui = GMUIRoot.Instance;
            if (HeroPicker && ui)
            {
                if (!ui.HeroTravelCovered) StartCoroutine(TravelFromHall(ui, id, fresh, lookIndex, tier, setupId));
                return;
            }
            BeginHeroMarch(id, fresh, lookIndex, tier, setupId);
        }

        // 2026-12-11 owner cleanup: cover the hall before changing its camera and hold through the load callback.
        IEnumerator TravelFromHall(GMUIRoot ui, string id, bool fresh, int lookIndex, int tier, string setupId)
        {
            ui.SetHeroTravelCover(true);
            try
            {
                yield return ui.FadeHeroTravelCover(0, 1);
                yield return null;
                BeginHeroMarch(id, fresh, lookIndex, tier, setupId);
                while (loading) yield return null;
                yield return null; // Let the destination camera and UI render once behind the cover.
                yield return ui.FadeHeroTravelCover(1, 0);
            }
            finally
            {
                if (ui) ui.SetHeroTravelCover(false);
            }
        }

        void BeginHeroMarch(string id, bool fresh, int lookIndex, int tier, string setupId = null)
        {
            CloseHeroPicker();
            rig.enabled = true;
            HeroKit.Set(id);
            var slot = id == "knight" ? hallKnight : hallSorcerer;
            GameState.Skills.Clear();
            if (!fresh && slot?.CanContinue == true)
            {
                campaign = slot;
                campaign.ChooseLook(lookIndex);
                if (CanSaveCampaign) campaign.Save();
                if (slot.march != null) ContinueMarch(); else ToMap();
                return;
            }
            if (AuditConquest && id == "knight") { StartConquestAudit(); return; }
            StartMarch(new HeroLook { name = HeroKit.Current.name }, slot, tier, lookIndex, GMMusterHall.MockWins, keepRunes: !fresh,
                setupId: setupId);
        }

        /// Tests: the Knight-Marshal starts a fresh march from the title, as BEGIN in the hall does (no hall scene load).
        /// The march begins with the -setup flag's setup (Setups.BeginMarch), else plain.
        internal void StartKnightForTest() => StartHeroForTest("knight");

        internal void StartHeroForTest(string heroId)
        {
            if (GameState.Flow != FlowState.Title) return;
            LoadHeroSlots();
            BeginHero(heroId, true, -1, 1);
        }

        void ContinueGame()
        {
            if (GameState.Flow != FlowState.Title) return;
            var c = Campaign.Load();
            if (c?.CanContinue != true) { GameState.HasSave = false; return; }
            HeroKit.Set(c.HeroId);
            campaign = c;
            GameState.Skills.Clear();
            if (c.march != null) ContinueMarch();
            else if (AuditConquest) ToMap();
        }

        /// The legacy UI audit's conquest fixture (debug players only).
        void StartConquestAudit()
        {
            campaign = new Campaign { look = new HeroLook { name = HeroKit.Knight.name } };
            AutoPilot.I?.SeedKnightLook(campaign);
            if (AutoPilot.I && AutoPilot.Seed >= 0) campaign.mapSeed = AutoPilot.Seed;
            Stats.PublishPassives();   // r37 carry: a new campaign has a fresh build (passives live on it)
            freshEndingCampaign = true; // round 35 (Ending)
            ToMap();
        }

#if (GM_DEBUG || DEBUG) && !UNITY_EDITOR && !GM_SANDBOX
        // Disposable conquest fixture used by the legacy half of the UI audit.
        internal bool AuditConquest { get; set; }
#else
        internal bool AuditConquest => false;
#endif

#if GM_SANDBOX
        internal bool CanSaveCampaign => false;
#else
        internal bool CanSaveCampaign =>
            !QuickPlayActive && !ClipCapture.Active && (!AutoPilot.I || AutoPilot.QuickSaveProof || AutoPilot.SorcererProof && AutoPilot.IsolatedSaveFolder != null
#if GM_DEBUG
            || AutoPilot.I.PersistLossProof
#endif
        );
#endif

        void ToMap() => LoadConquestMap(campaign?.pendingDefeat, true);

        internal void CloseDefeat()
        {
            if (GameState.Flow != FlowState.ConquestMap || string.IsNullOrEmpty(campaign?.pendingDefeat)) return;
            campaign.pendingDefeat = null;
            if (CanSaveCampaign) campaign.Save();
        }

        void LoadConquestMap(string selection, bool save)
        {
            if (!AuditConquest) return;
            StartCoroutine(Load(MapSceneName(), () =>
            {
                var map = FindAnyObjectByType<ConquestMap>();
                campaign.SyncFromMap(map);
                PublishSkills(); // Continue and rollback must be visible on the first map frame.
                GameState.Provinces = campaign.Views();
                PublishMap();
                var first = selection != null && campaign.Find(selection) != null ? selection : GameState.Provinces.FirstOrDefault(p => p.attackable)?.id;
                GameState.SelectedProvinceId = first;
                if (first != null) SelectProvince(first);
                UseMapCamera(true);
                var lost = campaign.Find(campaign.pendingDefeat ?? "");
                if (lost != null && MapPan.I)
                {
                    var centre = new Bounds(lost.mapPos, Vector3.zero);
                    foreach (var id in campaign.skullGains)
                        if (campaign.Find(id) is Campaign.Province site) centre.Encapsulate(site.mapPos);
                    MapPan.I.CentreOn(centre.center, .36f);
                }
                if (save && CanSaveCampaign) { campaign.Save(); GameState.HasSave = Campaign.HasSave; }
                if (EndingMapReady(map)) return; // round 35 (Ending)
                SetFlow(FlowState.ConquestMap);
                if (pendingSite != null) { var s = pendingSite; pendingSite = null; SiteReward(s); }
            }));
        }

        // The rune lane can refresh the same Domain effects after sockets change on the map or while paused.
        internal void RefreshRuneDomains()
        {
            PublishMap();
            if (campaign == null) return;
            if (battle && !battle.over && Hero.I)
            {
                Stats.Points = campaign.DomainPoints();
                Build.AllowedDomains = ChosenDomains(attacking) ?? AllowedDomains(Stats.Points, attacking);
                GameState.HeroStats = Stats.HeroRows(Hero.I);
            }
            if (CanSaveCampaign) campaign.SaveEarnedDomains();
        }

        /// The worn weapon type's effects (round 20; round 22: also when the weapon changes mid-battle).
        static void PrewarmType(WeaponType wt)
        {
            foreach (var (k, n) in new[] { ("swing_" + wt.ToString().ToLowerInvariant(), 4), ("hit_spark", 8), ("hit_spark_lordly", 4), ("hit_puff", 6) }) FxPool.Prewarm(k, n);
            var per = wt switch
            {
                WeaponType.Sword => new[] { ("hit_sword_crit", 2), ("swing_sword_thrust", 2) },
                WeaponType.Axe => new[] { ("hit_axe_blood", 6), ("swing_axe_chop", 2), ("bleed_drip", 12) },
                WeaponType.Mace => new[] { ("mace_blow", 3), ("mace_ring", 3), ("hit_mace_stagger", 6) },
                _ => new[] { ("gs_dust_wave", 2), ("hit_gs_push", 8) },
            };
            foreach (var (k, n) in per) FxPool.Prewarm(k, n);
        }

        // ------------------------------------------------------------------ round 27: bring three Domains (spec r23 section 8)

        /// The battle's three when its pool holds four or more: the last choice where it fits, filled with your highest
        /// points (ties in Domain order). null = no row (fewer than four: today's rule).
        // round 31 (UI lane, owner note 15: the row is a plain toggle, 0 to 3 on): once the player has used the toggle
        // (marker "set" in battleDomains) the choice is kept exactly as made, with no filling; forceFill fills anyway.
        Domain[] ChosenDomains(Campaign.Province p, bool forceFill = false)
        {
            if (campaign == null || p == null) return null;
            var pts = campaign.DomainPoints();
            var pool = AllowedDomains(pts, p).ToList();
            if (pool.Count < 4) return null;
            var pick = new List<Domain>();
            foreach (var n in campaign.battleDomains) if (Enum.TryParse<Domain>(n, out var d) && pool.Contains(d) && !pick.Contains(d) && pick.Count < 3) pick.Add(d);
            if (campaign.battleDomains.Contains("set") && !forceFill) return pick.ToArray();
            foreach (var d in pool.OrderByDescending(x => pts.TryGetValue(x, out var v) ? v : 0).ThenBy(x => (int)x)) { if (pick.Count >= 3) break; if (!pick.Contains(d)) pick.Add(d); }
            return pick.ToArray();
        }
        void PublishBattleDomains()
        {
            var p = campaign?.Find(GameState.SelectedProvinceId ?? "");
            var chosen = ChosenDomains(p);
            GameState.BattleDomainPool = chosen == null || p == null ? new List<Domain>() : AllowedDomains(campaign.DomainPoints(), p).OrderBy(x => (int)x).ToList();
            GameState.BattleDomains = chosen == null ? new List<Domain>() : chosen.ToList();
        }
        void ChooseBattleDomains(List<Domain> three)
        {
            if (campaign == null || three == null) return;
            var p = campaign.Find(GameState.SelectedProvinceId ?? ""); if (p == null) return;
            var pool = AllowedDomains(campaign.DomainPoints(), p);
            var pick = three.Distinct().Where(d => Array.IndexOf(pool, d) >= 0).Take(3).ToList();
            if (three.Distinct().Count() > 3) return;   // round 31: 0 to 3 (UI toggle); never more than three
            campaign.battleDomains.Clear(); campaign.battleDomains.Add("set"); campaign.battleDomains.AddRange(pick.Select(d => d.ToString()));
            PublishBattleDomains();
        }

        // r37 lead default: attacked province's Domains also open new skills; owner may change.
        static Domain[] AllowedDomains(Dictionary<Domain, int> points, Campaign.Province attacked = null)
        {
            var allowed = points.Where(kv => kv.Value > 0).Select(kv => kv.Key).ToList();
            if (attacked != null)
            {
                if (attacked.amountA > 0 && !allowed.Contains(attacked.pointsA)) allowed.Add(attacked.pointsA);
                if (attacked.amountB > 0 && !allowed.Contains(attacked.pointsB)) allowed.Add(attacked.pointsB);
            }
            return allowed.ToArray();
        }

        // Old capture/autopilot entry points. There are no choices or equipment to apply.
        internal void TakeBestSpoil() { }
        public void AutoEquip() { }

        void ClaimWardenChest()
        {
            var p = attacking;
            if (p == null || QuickPlayActive || ClipCapture.Active || AutoPilot.I || p.chestClaimed || p.chestSlot < 0) return;
            p.chestClaimed = true;
            if (CanSaveCampaign) campaign.Save();
        }

        void PayEnding(RunResult result)
        {
            var p = attacking;
            if (p.held || p.endClaimed) return;
            p.endClaimed = true;
            if (p.kind == "Lord")
            {
                if (!AutoPilot.I && RuneBook.ForLord(p.lordName) is DomainRune rune) RuneBook.Grant(rune.Id);
                RecordLordLook(result, out _);
            }
        }

        // The march reward offers the look after recording ownership.
        string RecordLordLook(RunResult result, out int lookIndex)
        {
            lookIndex = campaign.RecordLordWin();
            if (lookIndex < 0) return null;
            string message = "New look unlocked: " + KnightLooks.NameOf(lookIndex, SorcererCombat.IsSorcerer);
            result.fieldLines.Insert(0, message);
            return message;
        }

        internal void WearRewardLook(int index)
        {
            campaign.WearLook(index);
            SaveMarch();
        }

        internal void SaveRewardChoices() => SaveMarch();

        public static void DressBody(HeroBody body)
        {
            if (!body) return;
            // Setups (A2 seam, B3 fills): a setup whose whole banner is full wears its own look; else the Lord look below.
            if (SetupLooks.Resolve(body, HeroKit.Current.id, Setups.CurrentId, menu: false)) return;
            if (SorcererCombat.IsSorcerer)
            {
                body.DressSorcerer(I?.campaign?.KnightLookIndex ?? 0, RuneBook.Socketed(0), RuneBook.Socketed(1));
                return;
            }
            int lookIndex = I?.campaign?.KnightLookIndex ?? AutoPilot.I?.StartKnightLookIndex ?? 0;
            if (!KnightLooks.Dress(body, lookIndex) && body.WeaponOf != "sword_G")
                body.ApplyWeapon("sword_G", -1, null);
            body.SetHeld(KnightLooks.HeldLength, true);
            if (body.anim != null && !(Hero.I && Hero.I.body == body))
            {
                var idle = Library.AnimClip("l_idle");
                if (idle) body.anim.SetStance(idle, null);
            }
        }

        void MapHeroStats()
        {
            if (campaign == null || (battle && !battle.over)) return;
            var keep = Stats.Points;
            Stats.Points = campaign.DomainPoints();
            GameState.HeroStats = Stats.HeroRows(null);
            Stats.Points = keep;
        }

        internal void PublishMap()
        {
            MapHeroStats();
            if (campaign == null) return;
            GameState.DomainPoints = campaign.DomainPoints();
            // round 15: Domain points are your stats: say what they give, in plain words (UI shows it after the reset)
            GameState.DomainStats = new(); GameState.DomainStatEach = new();
            // r37 domains: only the four conquest Domains have stat rows.
            foreach (Domain d in BuildData.Domains)
            {
                GameState.DomainStatEach[d] = Stats.Each(d);
                GameState.DomainStats[d] = Stats.Describe(d, GameState.DomainPoints.TryGetValue(d, out var pv) ? pv : 0);
            }
            GameState.Sigils = campaign.sigils.Select(id => new SigilView
            {
                id = id, name = Battle.SigilName(id), lordName = "", effect = Battle.SigilLine(id), icon = Library.Icon("ultimate"),
                // r37 domains: the earned Iron Oath keeps its ability and follows Brandholt into Frost.
                domain = id switch { "frost" => Domain.Frost, "hex" => Domain.Hex, "blood" => Domain.Blood, "iron" => Domain.Frost, _ => Domain.Bone },
            }).ToList();
            GameState.CarriedSigilId = campaign.carried ?? "";
            GameState.MapProvincesHeld = campaign.provinces.Count(p => p.held);
            GameState.MapProvincesTotal = campaign.provinces.Count;
            PublishBattleDomains();
            GameState.HandOptions.Clear();
            GameState.HandPicks.Clear();
            GameState.HandSize = 0;
            Stats.PublishPassives();
            var sel = campaign.Find(GameState.SelectedProvinceId ?? "");
            if (sel != null) GameState.ProvinceDepth = campaign.Depth(sel);
        }

        void ChooseSigil(string id)
        {
            if (campaign == null || string.IsNullOrEmpty(id) || !campaign.sigils.Contains(id)) return;
            campaign.carried = id; PublishMap();
            if (CanSaveCampaign && !MarchRun.Active) campaign.Save();
        }

        void AttackProvince(string id)
        {
            // The conquest route is retained for the legacy audit fixture.
            if (!AuditConquest || GameState.Flow != FlowState.ConquestMap || campaign == null || loading) return;
            var p = campaign.Find(id);
            if (p == null || !campaign.Attackable(p)) { Debug.LogWarning("[GM] province not attackable: " + id); return; }
            attacking = p;
            campaign.lastProvince = id;
            GameState.SelectedProvinceId = id;
            // round 27: the map's boss fights on Battle_PaleKeep (Keep Terrace's boss dressing); Keep Terrace stands in
            if (p.stronghold) p.battleScene = Application.CanStreamedLevelBeLoaded("Battle_PaleKeep") ? "Battle_PaleKeep" : "Battle_KeepTerrace";
            string scene = !string.IsNullOrEmpty(p.battleScene) && Application.CanStreamedLevelBeLoaded(p.battleScene) ? p.battleScene
                : Application.CanStreamedLevelBeLoaded("Battle_ColdHarrow") ? "Battle_ColdHarrow" : battleScenes.FirstOrDefault(Application.CanStreamedLevelBeLoaded) ?? StandInBattle;
            { var sa = Environment.GetCommandLineArgs(); int si = Array.IndexOf(sa, "-battlescene"); if (si >= 0 && si < sa.Length - 1 && Application.CanStreamedLevelBeLoaded(sa[si + 1])) scene = sa[si + 1]; }   // round 26 test (Core B): fight in a given scene
            StartCoroutine(Load(scene, StartBattle));
        }

        void StartBattle()
        {
            UseMapCamera(false);
            FxPool.Clear();
            var markers = FindAnyObjectByType<BattleMarkers>();
            var root = new GameObject("[Battle]");
            horde = root.AddComponent<Horde>();
            battle = root.AddComponent<Battle>();
            if (!QuickPlayActive && !ClipCapture.Active)
            {
                campaign.lastLoss = campaign.pendingDefeat = null;
                campaign.skullGains.Clear();
            }
            // r37 Core A: the rollback is carry's checkpoint (campaign.BeginBattleCarry below), not a rules snapshot.
            Battle.Build = campaign.build;
            battle.provinceName = attacking?.name ?? "Cold Harrow";
            ArenaVariant.Select(battle.provinceName);
            battle.endKind = attacking?.kind ?? "Elite";
            battle.lordDuel = battle.endKind == "Lord";
            // round 27: the map's boss is the Pale Regent's court fight
            battle.regent = attacking?.stronghold == true;
            battle.arena = !battle.regent;
            battle.lordDomain = attacking != null ? attacking.domain : Domain.Bone;
            battle.lordName = attacking != null ? attacking.lordName : "";
            battle.UseFaction(attacking != null ? attacking.faction : "Pale Court");   // round 15: the Cinder Host's demons
            battle.duration = Battle.OldThreat ? 480f : 360f;   // round 17 (owner approved option A): 6:00 in three acts
#if GM_SANDBOX
            if (MarchRun.Active) KnightFx.Begin();
#else
            KnightFx.Begin();
#endif
            Hero.ResetSwingStats();
            Stats.Points = campaign.DomainPoints();
            campaign.BeginBattleCarry();
            Build.AllowedDomains = AllowedDomains(Stats.Points, attacking);
            {
                var c3 = ChosenDomains(attacking);
                if (c3 != null && c3.Length == 0) c3 = ChosenDomains(attacking, true);   // round 31: none on (the map blocks Attack then; safety only)
                if (c3 != null) Build.AllowedDomains = c3;
                GameState.BattleDomains = c3 != null ? c3.ToList() : new List<Domain>();
                Debug.Log($"[GM] Domains for this battle: {(c3 != null ? string.Join("/", c3) : "no row (" + string.Join("/", Build.AllowedDomains) + ")")}");
            }
            int depth = campaign.Depth(attacking);
            var av = Environment.GetCommandLineArgs(); int di = Array.IndexOf(av, "-depth");
            if (di >= 0 && di < av.Length - 1 && int.TryParse(av[di + 1], out var dOv)) depth = dOv;   // test override
            battle.depth = Mathf.Max(1, depth); GameState.ProvinceDepth = battle.depth;
            battle.threat = battle.depth;
            battle.taken = ProgressionDebug.Held(campaign.provinces.Count(p => p.held && !p.start));   // round 17 (owner approved): threat follows provinces taken too
            if (MarchRun.Active)
            {
                battle.depth = battle.threat = GameState.ProvinceDepth = MarchRun.Stage + 1;
                battle.taken = MarchRun.Stage;
            }
            GameState.ProvinceDanger = Mathf.RoundToInt(battle.ThreatStep) + 1;
            GameState.ActIndex = 1;
            Hero.LordSigilOwned = AutoPilot.ForceSigil || !string.IsNullOrEmpty(campaign.carried);
            Hero.CarriedSigil = !string.IsNullOrEmpty(campaign.carried) ? campaign.carried : "bone";
            { var ca = Environment.GetCommandLineArgs(); int ci = Array.IndexOf(ca, "-carrysigil"); if (ci >= 0 && ci < ca.Length - 1) { Hero.LordSigilOwned = true; Hero.CarriedSigil = ca[ci + 1]; } }   // round 31 test: carry this Sigil (the choice on a Lord kill)
            if (attacking != null) { battle.domain = attacking.domain; battle.siteName = "the " + attacking.domain + " " + attacking.site; }
            battle.tier = battle.depth - 1;   // round 13: enemies scale with the province's depth, not with provinces taken
            battle.crowdCap = AutoPilot.CrowdCap > 0 ? AutoPilot.CrowdCap : 110;   // round 13: at 100+ alive the GPU is at 11-12 ms; 120 dropped vsync to 30 fps
            if (markers)
            {
                battle.centre = markers.centre; battle.fieldRadius = markers.radius;
                battle.heroStart = markers.heroStart ? markers.heroStart.position : markers.centre;
                battle.captainSpot = markers.captainSpot ? markers.captainSpot.position : markers.centre + Vector3.forward * 20f;
                battle.edge = markers.edgeSpawns.Where(t => t).Select(t => t.position).ToArray();
                battle.graves = markers.graveSpawns.Where(t => t).Select(t => t.position).ToArray();
                if (markers.IsRoad)
                {
                    // round 12: an old march scene fought as a hold: the field is a 30 m circle round the hero's start (its
                    // markers' centre lies down the road, where the horde could never reach him)
                    battle.centre = battle.heroStart; battle.fieldRadius = 30f;
                    battle.edge = new Vector3[0];
                    battle.graves = battle.graves.Where(g => (g - battle.heroStart).magnitude < 26f).ToArray();
                    battle.captainSpot = battle.heroStart + (markers.heroStart ? markers.heroStart.forward : Vector3.forward) * 18f;
                }
            }
            else
            {
                var hs = GameObject.Find("HeroStart"); var cs = GameObject.Find("CaptainSpot");
                battle.heroStart = hs ? hs.transform.position : Vector3.zero;
                battle.captainSpot = cs ? cs.transform.position : new Vector3(0, 0, 22f);
                battle.edge = FindAll("Spawn_Edge_"); battle.graves = FindAll("Spawn_Grave_");
                battle.centre = Vector3.zero;
            }
            // MARCH: World's route, or (until World's march scene exists) a temporary route laid across the arena
            // round 27: the Pale Regent's dressing (World's Battle_PaleKeep markers, read by name)
            if (battle.regent && markers)
            {
                Transform TR(string f) { var fi = markers.GetType().GetField(f); return fi != null ? fi.GetValue(markers) as Transform : null; }
                Vector3[] TA(string f) { var fi = markers.GetType().GetField(f); return fi != null && fi.GetValue(markers) is Transform[] ts ? ts.Where(t => t).Select(t => t.position).ToArray() : new Vector3[0]; }
                var seat = TR("bossSeat"); if (seat) battle.bossSeat = seat.position;
                var thr = TR("throne"); if (thr) battle.throne = thr.position;
                battle.oathSpots = TA("oathSpots"); if (battle.oathSpots.Length < 3) battle.oathSpots = new Vector3[0];
                battle.stairs = TA("stairSpawns");
                if (!seat) battle.bossSeat = Vector3.zero;   // stand-in dais from the terrace's far stair
                Debug.Log($"[GM] the Pale Regent on {SceneManager.GetActiveScene().name}: {(seat ? "World's dais" : "a stand-in dais")}, {battle.oathSpots.Length} Oath-bearer spots, {battle.stairs.Length} stairs");
            }
            // round 26: the ARENA (spec section 3). Keep Terrace's markers (kind "Arena": stairSpawns, archerSpots, read by
            // name so World's file can add them in its own time); on any other field the stairs stand in from its edge.
            if (battle.arena)
            {
                if (markers)
                {
                    Vector3[] T(string field) { var f = markers.GetType().GetField(field); return f != null && f.GetValue(markers) is Transform[] ts ? ts.Where(t => t).Select(t => t.position).ToArray() : new Vector3[0]; }
                    battle.stairs = T("stairSpawns"); battle.archerSpots = T("archerSpots");
                }
                Debug.Log($"[GM] Arena on {SceneManager.GetActiveScene().name}: {(battle.stairs.Length > 0 ? battle.stairs.Length + " stairs from World's markers" : "stand-in stairs from the field's edge")}");
            }
            // the hero
            var hgo = new GameObject("Hero") { layer = 8 };
            var cc = hgo.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.4f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.4f; cc.slopeLimit = 50f;
            Quaternion face = markers && markers.heroStart ? markers.heroStart.rotation : Quaternion.LookRotation(battle.centre - battle.heroStart + Vector3.forward * 0.01f);
            hgo.transform.SetPositionAndRotation(battle.heroStart + Vector3.up * 0.05f, Quaternion.Euler(0, face.eulerAngles.y, 0));
            hero = hgo.AddComponent<Hero>();
            hero.floorY = battle.heroStart.y;
            var body = HeroBody.Create(hgo.transform, campaign.look);
            DressBody(body);
            AutoPilot.I?.DressStoreShotWeapon(body);
            hero.Init(body);
            if (SorcererCombat.IsSorcerer
#if GM_SANDBOX
                && MarchRun.Active
#endif
                ) hgo.AddComponent<SorcererCombat>().Bind(battle);
            hero.ResetForBattle(campaign.build.level);
            hero.autopilot = AutoPilot.I;
            rig.target = hgo.transform; rig.lockTarget = null;
            rig.SetMode(CameraRig.Mode.Follow, 0f);
            rig.SnapBehindTarget();
            if (!rig.GetComponent<CameraOccluders>()) { } // occluders live on the camera object per battle
            var occ = cam.GetComponent<CameraOccluders>(); if (occ) Destroy(occ);
            cam.gameObject.AddComponent<CameraOccluders>().target = hgo.transform;
            if (!AutoPilot.NoPrewarm) Prewarm();
            // The HUD reads these as soon as the flow turns to Battle.
            GameState.BattleKind = battle.regent ? "Boss" : "Arena";
            GameState.ObjectiveText = battle.regent ? "KILL THE BANNER-BEARER" : "THE GAUNTLET";
            if (battle.arena) { GameState.ArenaWave = 0; GameState.ArenaWaves = battle.WaveCount; GameState.ArenaBreak = true; GameState.ArenaBreakLeft = 0f; GameState.ArenaQueuedPicks = 0; GameState.ArenaWagers = new List<string>(); }
            if (QuickPlayActive)
            {
                QuickStartLevel();
                PublishSkills();
            }
            if (!AutoPilot.StoreShotsRequested && ProgressionDebug.StartLevel > 0)
            {
                ProgressionDebug.Deal(campaign.build, ProgressionDebug.StartLevel, rng, hero);
                // r37 Core A: carry's checkpoint is the one rollback; the simulated incoming build becomes its baseline.
                campaign.CommitBattleCarry(); campaign.BeginBattleCarry();
                Battle.Build = campaign.build;
                PublishSkills();
            }
            battle.skulls = ProgressionDebug.Skulls(attacking?.skulls ?? 0);
            battle.entryLevel = campaign.build.level;
            battle.entryXp = campaign.build.xp;
            hero.HpMax = Stats.StartingLife(battle.entryLevel);
            hero.RefillLife();
            SetFlow(FlowState.Battle);
            battle.Begin(horde, attacking);
        }

        /// Autotest: make a province attackable by marking one of its neighbours held.
        public void DevOpen(string id)
        {
            var p = campaign?.Find(id); if (p == null || campaign.Attackable(p)) return;
            // round 13: hold the shortest path from Home (a realistic state for a deep province: its points, its hand size)
            int d = campaign.Depth(p);
            var cur = p;
            for (int step = d - 1; step >= 1 && cur != null; step--)
            {
                var c0 = cur;
                cur = campaign.provinces.Where(q => !q.stronghold && campaign.Depth(q) == step && (q.neighbours.Contains(c0.id) || c0.neighbours.Contains(q.id)))
                    .OrderByDescending(q => q.amountA + q.amountB).FirstOrDefault();
                if (cur != null) cur.held = true;
            }
            if (!campaign.Attackable(p)) { var n = p.neighbours.Select(campaign.Find).FirstOrDefault(q => q != null && !q.stronghold); if (n != null) n.held = true; }
            GameState.Provinces = campaign.Views();
            PublishMap();
        }


        /// Pool pre-warm (round 4 profiling: hold-battle dips came from pool misses mid-fight; see the report).
        void Prewarm()
        {
            float t0 = Time.realtimeSinceStartup;
            int enemiesBefore = Horde.Instantiated, effectsBefore = FxPool.Instantiated;
            int basicReserve = MarchRun.Active && battle ? Mathf.Min(240, battle.crowdCap) : 240;
            horde.Prewarm(battle ? battle.kHorde : EnemyKind.Skeleton, basicReserve);
            if (battle && battle.kHeavy != null) horde.Prewarm(battle.kHeavy, 24);
            if (battle && battle.kArcher != null) horde.Prewarm(battle.kArcher, 24);   // round 17
            if (battle && battle.kRunner != null) horde.Prewarm(battle.kRunner, 40);   // round 18: own faction only (the round-17 other-faction mix is gone)
            if (battle && battle.kArcher2 != null) horde.Prewarm(battle.kArcher2, 12);
            if (battle && battle.kWarden != null) horde.Prewarm(battle.kWarden, 1);
            horde.Prewarm(battle ? battle.kCaptain : EnemyKind.Captain, 2);
            horde.Prewarm(battle ? battle.kElite : EnemyKind.Necromancer, 2);
            if (battle && battle.lordDuel && battle.endKind == "Lord") horde.Prewarm(EnemyKind.LordFor(battle.lordDomain, battle.lordName), 1);
            if (battle && battle.endKind == "Elite") horde.Prewarm(battle.kChampion, 1);
            if (battle && battle.endKind == "Boss") horde.Prewarm(EnemyKind.Colossus, 1);
            if (battle && battle.regent) { foreach (var (k, n) in new[] { ("oath_ward", 3), ("regent_ward", 1), ("oath_unward", 2), ("regent_sweep", 2), ("regent_lunge", 1), ("regent_runes", 2) }) FxPool.Prewarm(k, n); horde.Prewarm(EnemyKind.Captain, 3); horde.Prewarm(battle.kRunner ?? battle.kHorde, 30); horde.Prewarm(battle.kArcher ?? EnemyKind.GraveWraith, 20); }
            foreach (var (k, n) in new[] { ("slash", 8), ("slash_big", 8), ("crack", 6), ("burst", 8), ("burst_blood", 4), ("frost_hit", 12), ("curse_hit", 12), ("nova_frost", 3),
                ("missile_frost", 8), ("missile_hex", 8), ("missile_enemy", 4), ("missile_bone", 12), ("bone_burst", 8), ("bone_hit", 10), ("zone_frost", 3), ("blizzard", 3),
                ("zone_hex", 3), ("fissure", 9), ("rise", 24), ("summon_tell", 2), ("bolt_tell", 2), ("slam_tell", 2), ("slam", 2), ("heal", 2), ("levelup", 2),
                ("ward_iron", 1), ("ward_blood", 1), ("spark", 8), ("dash", 2), ("elite_death", 2),
                ("k_slash", 8), ("k_hit", 8), ("k_wave", 3), ("k_slash_blood", 4), ("e_tell_glint", 14),
                // round 7 Sigil hooks
                ("lance_cast", 2), ("hex_cast", 2), ("frost_cast", 1), ("bone_cast", 2), ("iron_cast", 1), ("blood_cast", 1),
                ("curse_mark", 24), ("frozen_snap", 12), ("frozen_crust", 24), ("zone_frost", 2), ("zone_frost_tick", 3), ("zone_frost_end", 2),
                ("zone_hex_tick", 3), ("zone_hex_end", 2), ("ward_iron_end", 1), ("burst_frost", 2), ("burst_hex", 2), ("burst_iron", 4),
                // round 9: the lord duel and the Lord's Sigil
                ("horde_recede", 120), ("duel_ring", 1), ("duel_ring_end", 1), ("lord_spikes", 6), ("lord_sigil_drop", 1), ("lord_sigil_orb", 1),
                ("lord_sigil_take", 1), ("lord_bone", 1), ("lord_bone_cast", 1), ("chest", 1),
                // round 21 (Core B, docs/vfx_state_r21.md): VFX's chest and the loot drop
                ("chest_open", 1), ("chest_fade", 1), ("loot_land", 1), ("loot_beam", 1), ("loot_streak", 1), ("loot_pickup", 1),
                // round 15: VFX rank tiers (pool misses mid-fight would instantiate up to 8 systems at once)
                ("missile_frost_t2", 6), ("missile_frost_t3", 6), ("missile_frost_evo", 6), ("missile_hex_t2", 6), ("missile_hex_t3", 6),
                ("zone_frost_t2", 2), ("zone_frost_t3", 2), ("zone_hex_t2", 1), ("zone_hex_t3", 1), ("ward_blood_t2", 1), ("ward_blood_t3", 1), ("ward_iron_t2", 1),
                ("bone_burst_t2", 8), ("bone_burst_t3", 8), ("harvest", 2), ("harvest_t2", 2), ("harvest_t3", 2), ("crack_evo", 3),
                ("arrow", 12), ("duel_ring", 1), ("bone_chips", 12) })
                FxPool.Prewarm(k, n);
            // round 18 (VFX's counts, docs/vfx_state_r18.md): this battle's faction only
            bool hostFx = battle && battle.Host;
            foreach (var (k, n) in hostFx
                ? new[] { ("spawn_rift", 16), ("spawn_rift_fast", 8), ("archer_aim_cinder", 8), ("spawn_edge_banner_cinder", 1) }
                : new[] { ("spawn_grave", 16), ("spawn_grave_fast", 8), ("archer_aim", 8), ("spawn_edge_banner", 1) })
                FxPool.Prewarm(k, n);
            foreach (var k in new[] { "shrine_circle", "shrine_circle_end", "shrine_circle_fade", "rank_ring_warden", "rank_ring_champion", hostFx ? "warden_enter_cinder" : "warden_enter_pale" }) FxPool.Prewarm(k, 1);
            FxPool.Prewarm("rank_ring_captain", 2); FxPool.Prewarm("rank_ring_elite", 2);
            if (battle && battle.arena) FxPool.Prewarm("arena_wave_cue", 4);   // round 26 (VFX): the wave-start cue
            // round 20 (docs/vfx_state_r20.md): the worn weapon type's effects
            if (Hero.UseTypes) PrewarmType(Weapons.Current);
            Debug.Log($"[GM] pre-warmed {Horde.Instantiated - enemiesBefore} enemies and {FxPool.Instantiated - effectsBefore} effects in {(Time.realtimeSinceStartup - t0) * 1000f:0} ms");
        }

        static Vector3[] FindAll(string prefix) => FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith(prefix)).Select(t => t.position).ToArray();

        void OnBattleFinished(RunResult r)
        {
            if (QuickPlayActive)
            {
                campaign.RevertBattleCarry();
                PublishSkills();
                Stats.PublishPassives();
                LastResult = r;
                if (!leavingBattle) ShowBattleResult(r);
                return;
            }
            if (MarchRun.Active) { FinishMarchBattle(r); return; }
            if (!r.won || ClipCapture.Active)
            {
                campaign.RevertBattleCarry();
                PublishSkills(); // The defeat verdict reads the retained level as soon as the result opens.
                Stats.PublishPassives();
            }
            LastResult = r;
            if (r.won) ClaimWardenChest();
            Battle.Build = campaign.build;
            if (!r.won)
            {
                // Levels only increase inside a battle. The result keeps the peak; carry restored the entry build above.
                Debug.Log($"[Rules] {(leavingBattle ? "voluntary exit" : "loss")}: entry level {battle.entryLevel}, peak level {r.level}, restored level {campaign.build.level} XP {campaign.build.xp}");
                if (!leavingBattle && attacking != null && !ClipCapture.Active) Debug.Log(campaign.LoseProvince(attacking));
            }
            if (r.won && attacking != null && !ClipCapture.Active)
            {
                PayEnding(r);
                campaign.TakeProvince(attacking);   // held, taken, skulls cleared, region (rules)
                campaign.CommitBattleCarry();
                pendingSite = null;
                lastLoot = "";
                PublishMap();
                r.ranks = campaign.build.RankTable();
            }
            GameState.Provinces = campaign.Views();
            if (CanSaveCampaign) { campaign.Save(); GameState.HasSave = Campaign.HasSave; }
            if (leavingBattle) return;
            if (StartRegentEnding(r)) return; // round 35 (Ending): ownership and loot are durable before the shot
            ShowBattleResult(r);
        }

        void ShowBattleResult(RunResult r) // round 35 (Ending)
        {
            Time.timeScale = 1f;
            SetFlow(FlowState.Result);
            GameEvents.RunEnded?.Invoke(r);
            LastResult = r;
        }
        public RunResult LastResult;
        public string lastLoot = "";

        bool leavingBattle;
        bool SettlePausedExit()
        {
            if (GameState.Flow != FlowState.Paused || !battle || battle.over) return true;
            // A death already in progress still follows the ordinary defeat flow.
            if (hero && hero.Dead) { battle.DebugFinish(false); return false; }
            leavingBattle = true;
            try { battle.DebugFinish(false); }
            finally { leavingBattle = false; }
            return true;
        }

        void ReturnToMap()
        {
            if (QuickPlayActive)
            {
                if ((GameState.Flow is FlowState.Result or FlowState.Paused) && SettlePausedExit()) EndQuickPlay();
                return;
            }
            if (MarchRun.Active) { LeaveMarch(); return; }
            if (GameState.Flow != FlowState.Result && GameState.Flow != FlowState.Paused) return;
            if (!SettlePausedExit()) return;
            if (campaign == null) { Title(); return; }
            if (GameState.Flow == FlowState.Paused) AbandonBattleCarry();
            if (ReturnFromEndingResult()) return; // round 35 (Ending): already on the navigable map
            Time.timeScale = 1f;
            ToMap();
        }

        // ------------------------------------------------------------------ round 28: the debug panel (owner's tool)

        /// Quick play runs one test battle and restores the active campaign afterwards.
        public static bool QuickPlayActive;
        public static Action QuickPlayEnded;                                 // the panel reopens
        Campaign qpCampaign;
        FlowState qpFrom;
        string qpSelection, qpGear;
        bool qpGearNoPersist;
        System.Random qpOffers;
        UnityEngine.Random.State qpRandom;
        Dictionary<Domain, int> qpStats;
        (bool breakCard, int picks, int bankedPicks, int lastWave) qpMarchPicks;
        (int pale, int host) qpMarchRoster;
        int qpStartLevel = 1, qpSeed = -1;
        public bool QuickReady => !loading && !QuickPlayActive &&
            GameState.Flow is FlowState.Title or FlowState.ConquestMap or FlowState.MarchRoute;

        /// setupId (A2): the debug panel's setup; null = the -setup flag, else the setup of the march it was opened from.
        internal void QuickPlay(MarchDeal.BattleOption option, int line, int seed, int startLevel, string setupId = null)
        {
            if (!QuickReady || !Application.CanStreamedLevelBeLoaded(option.Scene)) return;
            var previous = campaign ?? Campaign.Load();
            var scratch = new Campaign { look = previous?.look ?? GameState.HeroDraft ?? new HeroLook() };
            scratch.InheritLooks(previous);
            Setups.BeginQuick(scratch, setupId, previous);
            BeginQuickPlay(scratch, seed, startLevel);
            // Start the preview at an exact level, with picks earned during this battle.
            scratch.build.level = qpStartLevel;
            StartQuickBattle(option.Preview(line, qpSeed));
        }

        /// Legacy audit entry point. The resolved battlefield now supplies the encounter and faction.
        public void QuickPlay(string provinceId, string scene, string mode, string faction, int seed, int startLevel,
            string fieldName = null, Domain? fieldDomain = null)
        {
            if (!QuickReady) return;
            var scratch = campaign == null ? Campaign.Load() : Campaign.FromJson(campaign.ToJson());
            scratch ??= new Campaign { look = GameState.HeroDraft ?? new HeroLook() };
            Setups.BeginQuick(scratch, null, null);   // A2: the -setup flag, else the copied march's own setup
            BeginQuickPlay(scratch, seed, startLevel);
            StartCoroutine(QuickGo(provinceId, scene, fieldName));
        }

        void BeginQuickPlay(Campaign scratch, int seed, int startLevel)
        {
            qpCampaign = campaign;
            qpFrom = GameState.Flow;
            qpSelection = GameState.SelectedProvinceId;
            qpGear = Gear.Snapshot(); qpGearNoPersist = Gear.NoPersist;
            qpOffers = rng; qpRandom = UnityEngine.Random.state; qpStats = Stats.Points;
            QuickPlayActive = true;
            Gear.NoPersist = true;
            qpStartLevel = Mathf.Clamp(startLevel, 1, 20);
            qpSeed = seed >= 0 ? seed : Environment.TickCount & int.MaxValue;
            SeedOffers(qpSeed);
            campaign = scratch;
            if (qpFrom == FlowState.MarchRoute)
            {
                qpMarchPicks = (MarchRun.BreakCard, MarchRun.Picks, MarchRun.BankedPicks, MarchRun.LastWave);
                qpMarchRoster = (MarchRoster.Capture(false), MarchRoster.Capture(true));
                if (marchMap) marchMap.Hide();
                MarchRun.Attach(null);
                SetFlow(FlowState.MarchTravel);
            }
        }

        IEnumerator QuickGo(string provinceId, string scene, string fieldName)
        {
            if (GameState.Flow != FlowState.ConquestMap)
                yield return Load(MapSceneName(), () => campaign.SyncFromMap(FindAnyObjectByType<ConquestMap>()));
            else campaign.SyncFromMap(FindAnyObjectByType<ConquestMap>());
            while (loading) yield return null;
            var real = campaign.Find(provinceId) ?? campaign.provinces.FirstOrDefault(p => !p.start);
            if (real == null) { Debug.LogWarning("[GM] quick play: no province " + provinceId); EndQuickPlay(); yield break; }
            bool useProvince = string.IsNullOrEmpty(scene);
            string requested = useProvince ? (real.stronghold ? "Battle_PaleKeep" : real.battleScene) : scene;
            var field = MarchDeal.Battlefield(requested);
            if (field.Scene == null || !Application.CanStreamedLevelBeLoaded(field.Scene))
                field = MarchDeal.Battlefield("Battle_ColdHarrow");
            string name = fieldName ?? (useProvince ? real.name : field.Name);
            var option = new MarchDeal.BattleOption(name, field.Scene, field.Field, field.Domain);
            StartQuickBattle(option.Preview(1, qpSeed));
        }

        void StartQuickBattle(MarchRun.Node node)
        {
            MarchRun.AttachPreview(node);
            attacking = node.Province(MarchRun.Stage);
            campaign.provinces.Add(attacking);
            GameState.SelectedProvinceId = attacking.id;
            if (qpSeed >= 0) UnityEngine.Random.InitState(qpSeed);
            Debug.Log($"[GM] quick play: {node.Name} line {node.Line} scene {node.Scene} seed {qpSeed} level {qpStartLevel}");
            StartCoroutine(Load(node.Scene, StartBattle));
        }

        void QuickStartLevel()
        {
            var b = campaign?.build; if (b == null || battle == null) return;
            if (qpSeed >= 0) UnityEngine.Random.InitState(qpSeed);
            battle.GiveLevels(qpStartLevel - b.level);
        }

        void EndQuickPlay(bool toTitle = false)
        {
            AbandonBattleCarry();
            MarchRun.Attach(null);
            Hero.RingActive = CameraRig.BossArena = CameraRig.Duel = false;
            GameState.SigilChoiceOpen = false;
            GameRequests.ResolveSigilChoice = null;
            offers = null; afterCards = null; bankedLevelOffer = false;
#if GM_LOOKS_PORT
            Time.timeScale = 1f;
            StartLooksPort();
            return;
#else
            QuickPlayActive = false; Time.timeScale = 1f;
            campaign = qpCampaign; qpCampaign = null;
            Gear.RestoreSnapshot(qpGear); qpGear = null;
            Gear.NoPersist = qpGearNoPersist;
            rng = qpOffers; qpOffers = null;
            UnityEngine.Random.state = qpRandom;
            Stats.Points = qpStats; qpStats = null;
            Battle.Build = campaign?.build;
            attacking = null;
            if (qpFrom == FlowState.MarchRoute)
            {
                BeginMarchFlow();
                (MarchRun.BreakCard, MarchRun.Picks, MarchRun.BankedPicks, MarchRun.LastWave) = qpMarchPicks;
                MarchRoster.Restore(qpMarchRoster.pale, qpMarchRoster.host);
                LoadMarchRoad();
            }
            else if (toTitle || qpFrom == FlowState.Title || campaign == null) Title();
            else LoadConquestMap(qpSelection, save: false);
            QuickPlayEnded?.Invoke();
#endif
        }

        /// Debug backup of the active conquest checkpoint.
        public string BackupSave()
        {
            if (!Campaign.HasSave) return "";
            string backup = Campaign.SavePath + ".bak_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
            System.IO.File.Copy(Campaign.SavePath, backup, true);
            return backup;
        }
        public string UnlockAllProvinces()
        {
            var c = campaign ?? Campaign.Load();
            if (c == null) return "No saved campaign yet: start one first.";
            string bak = BackupSave();
            c.unlockAll = true; c.Save(); GameState.HasSave = true;
            if (campaign != null) { GameState.Provinces = campaign.Views(); PublishMap(); }
            return "Every province can now be attacked. Backup: " + (bak == "" ? "(no file to back up)" : bak);
        }
        /// Every built difficulty open on the land screen. Only Night is built today, and it is always open.
        public string UnlockAllDifficulties()
        {
            const int builtTiers = 1;
            string bak = BackupSave();
            return (builtTiers <= 1 ? "Only Night is built today, and it is already open: nothing to change." : $"Difficulties open up to tier {builtTiers}.") + " Backup: " + (bak == "" ? "(no file to back up)" : bak);
        }
        public string RestoreLastBackup()
        {
            string dir = System.IO.Path.GetDirectoryName(Campaign.SavePath);
            if (!System.IO.Directory.Exists(dir)) return "No backup found.";
            var baks = System.IO.Directory.GetFiles(dir, System.IO.Path.GetFileName(Campaign.SavePath) + ".bak_*")
                .Where(Campaign.IsCurrentCheckpoint).OrderBy(f => f).ToList();
            if (baks.Count == 0) return "No backup found.";
            var last = baks[baks.Count - 1];
            System.IO.File.Copy(last, Campaign.SavePath, true);
            if (campaign != null) { campaign = Campaign.Load(); if (GameState.Flow == FlowState.ConquestMap) { GameState.Skills.Clear(); ToMap(); } }
            return "Restored " + last;
        }

        void SelectProvince(string id)
        {
            if (campaign == null || campaign.Find(id) == null) return;
            if (MapPan.SwallowClick) return;   // round 15: the press that ended a map drag does not select
            GameState.SelectedProvinceId = id;
            GameState.ProvinceDepth = campaign.Depth(campaign.Find(id));
            PublishBattleDomains();   // round 27
            foreach (var a in FindObjectsByType<ProvinceAnchor>(FindObjectsSortMode.None)) a.SetSelected(a.id == id);
        }

        void Pause()
        {
            // 2026-12-11 owner cleanup: only the interactive route can open the PAUSED window.
            if (loading || GameState.SigilChoiceOpen || (GMUIRoot.Instance && GMUIRoot.Instance.HeroTravelCovered)) return;
            if (GameState.Flow != FlowState.Battle &&
                (GameState.Flow != FlowState.MarchRoute || !marchMap || !marchMap.CanPause)) return;
            beforePause = GameState.Flow;
            campaign?.build.FillViews(GameState.Skills, true);
            SetFlow(FlowState.Paused);
        }
        void Resume() { if (GameState.Flow != FlowState.Paused) return; SetFlow(beforePause); }
        void AbandonBattleCarry()
        {
            if (battle)
            {
                if (battle.arena) { Battle.TwoCardPicks = 0; Hero.HealMul = 1f; }
                battle.over = true;
                battle.enabled = false;
            }
            campaign?.RevertBattleCarry();
        }

        void QuitToTitle()
        {
            if (QuickPlayActive) { EndQuickPlay(true); return; }
            if (MarchRun.Active) { LeaveMarch(); return; }
            AbandonBattleCarry();
            Time.timeScale = 1f;
            Title();
        }

        // ------------------------------------------------------------------ cards

        /// Level-up (from Battle) or a province site's spoils (on the map): pause and offer three cards.
        public void OfferCards(CardKind? only, Action after) => OfferCards(only, after, banked: false);

        bool bankedLevelOffer;
        internal int MoreLevelPicks => bankedLevelOffer && battle ? battle.PendingLevelPicks : 0;

        internal bool OfferCards(CardKind? only, Action after, bool banked)
        {
            var b = campaign?.build; if (b == null) { after?.Invoke(); return false; }
            int count = Battle.TwoCardPicks > 0 && only == null ? 2 : 3;   // round 26: the Arena's "Thin Hands" wager
            offers = b.RollOffers(rng, count, only);
            if (count == 2 && offers.Count > 0) Battle.TwoCardPicks--;
            if (offers.Count == 0) { offers = null; after?.Invoke(); return false; }
            afterCards = after;
            bankedLevelOffer = banked;
            GameState.Level = b.level; // The picker reads this synchronously, including the final banked choice.
            if (only == null && battle)
            {
                int owed = battle.PendingLevelPicks;
                if (battle.arena || battle.regent) GameState.ArenaQueuedPicks = owed;
                PicksOffered++;
                Debug.Log(FormattableString.Invariant(
                    $"[Picks] offered at battle t={battle.time:F2} wave={battle.wave} level={b.level} owed={owed}"));
            }
            if (GameState.Flow != FlowState.LevelUp)
            {
                beforeCards = GameState.Flow;
                SetFlow(FlowState.LevelUp);
            }
            GameEvents.LevelUpOffered?.Invoke(offers.Select(o => o.view).ToList());
            return true;
        }
        /// 2026-12-05 review (one card per level): battle card offers this run, compared with Battle.LevelsGained in the bot log.
        internal static int PicksOffered;

        public List<CardView> CurrentCards => offers?.Select(o => o.view).ToList() ?? choiceViews;

        // round 21 (Core C, FieldPlaces / Reaping): a choice on the card screen that is not a level-up (the altar's pacts, the
        // lord's guard). GameState.ChoiceKind says which; ChooseCard answers it; the battle is paused meanwhile as for cards.
        List<CardView> choiceViews; Action<int> choicePick;
        public void OfferChoice(List<CardView> views, Action<int> pick)
        {
            if (views == null || views.Count == 0 || offers != null) { pick?.Invoke(-1); return; }
            choiceViews = views; choicePick = pick;
            beforeCards = GameState.Flow == FlowState.LevelUp ? beforeCards : GameState.Flow;
            SetFlow(FlowState.LevelUp);
            GameEvents.LevelUpOffered?.Invoke(views);
        }
        void ChooseCard(int i)
        {
            if (choicePick != null && GameState.Flow == FlowState.LevelUp && offers == null)   // round 21 (Core C): the altar / the guard
            {
                var cp = choicePick; choicePick = null; choiceViews = null;
                SetFlow(beforeCards); cp(i); return;
            }
            if (GameState.Flow != FlowState.LevelUp || offers == null || i < 0 || i >= offers.Count) return;
            var hand = offers; var o = offers[i]; offers = null;
            campaign.build.PassedOn(hand, o);   // 15 Dec: new skills passed on rest for 3 hands
            campaign.build.Apply(o);
            if (MarchRun.Active) MarchRun.Picks++;
            if (MarchRun.Active && DeedsTriggers.Live) DeedsTriggers.CardTaken(campaign, o);   // Deeds (A1): a Path's last card
            PublishSkills();
            var after = afterCards;
            afterCards = null;
            bool banked = bankedLevelOffer;
            bankedLevelOffer = false;
            if (banked && battle && battle.OfferPendingLevel()) return;
            SetFlow(beforeCards);
            after?.Invoke();
        }

        void SiteReward(string site)
        {
            switch (site)
            {
                case "Forge": GameEvents.Banner?.Invoke("THE FORGE", "Choose a skill modifier."); OfferCards(CardKind.Rune, null); break;
                case "Shrine": GameEvents.Banner?.Invoke("THE SHRINE", "Choose a keystone."); OfferCards(CardKind.Keystone, null); break;
                case "Muster": GameEvents.Banner?.Invoke("THE MUSTER", "Train a skill."); OfferCards(CardKind.SkillLevel, null); break;
                default: GameEvents.Banner?.Invoke(site.ToUpperInvariant(), "The province is held."); break;
            }
        }

        // ------------------------------------------------------------------ scenes and cameras

        string MapSceneName() => Application.CanStreamedLevelBeLoaded(mapScene) ? mapScene : StandInMap;

        IEnumerator Load(string scene, Action done)
        {
            loading = true;
            if (!RegentEnding.Active && GMUIRoot.Instance) GMUIRoot.Instance.SetLoadingMenu(true);
            Time.timeScale = 1f;
            if (hero) { Destroy(hero.gameObject); hero = null; }
            FxPool.Clear(); ZoneFx.Clear(); Missile.Clear();
            Enemy.All.Clear();
            rig.target = null; rig.lockTarget = null;
            try
            {
                var op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
                if (op == null)
                {
                    Debug.LogError("[GM] cannot load scene " + scene);
                    yield break;
                }
                while (!op.isDone) yield return null;
                yield return null;
            }
            finally
            {
                loading = false;
                if (GMUIRoot.Instance) GMUIRoot.Instance.SetLoadingMenu(false);
            }
            try { done?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
        }

        /// On the map our camera takes the pose of World's fixed ConquestCamera (which is switched off), so
        /// Camera.main (used by the UI for province tags) is always ours. Elsewhere the rig drives it.
        bool UseMapCamera(bool on)
        {
            var map = FindAnyObjectByType<ConquestMap>();
            Camera mapCam = map ? map.conquestCamera : null;
            if (!mapCam) { var g = GameObject.Find("ConquestCamera") ?? GameObject.Find("TitleCamera"); mapCam = g ? g.GetComponent<Camera>() : null; }
            if (!mapCam) mapCam = FindObjectsByType<Camera>(FindObjectsSortMode.None).FirstOrDefault(c => c != cam && c.targetTexture == null && c.CompareTag("MainCamera"));
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (c != cam && c.targetTexture == null) c.enabled = false;
            foreach (var l in FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) if (l.gameObject != cam.gameObject) l.enabled = false;
            cam.enabled = true;
            if (on && mapCam && FindAnyObjectByType<MarchLand>())
            {
                // the march map: a fixed view, nothing to drag or zoom
                rig.enabled = false;
                { var pan = rig.GetComponent<MapPan>(); if (pan) pan.End(); }
                rig.transform.SetPositionAndRotation(mapCam.transform.position, mapCam.transform.rotation);
                cam.transform.localPosition = Vector3.zero; cam.transform.localRotation = Quaternion.identity;
                cam.fieldOfView = mapCam.fieldOfView; cam.nearClipPlane = mapCam.nearClipPlane; cam.farClipPlane = mapCam.farClipPlane;
                cam.clearFlags = mapCam.clearFlags; cam.backgroundColor = mapCam.backgroundColor;
                return true;
            }
            if (on && mapCam)
            {
                rig.enabled = false;
                rig.transform.SetPositionAndRotation(mapCam.transform.position, mapCam.transform.rotation);
                cam.transform.localPosition = Vector3.zero; cam.transform.localRotation = Quaternion.identity;
                cam.fieldOfView = mapCam.fieldOfView; cam.nearClipPlane = mapCam.nearClipPlane; cam.farClipPlane = mapCam.farClipPlane;
                cam.clearFlags = mapCam.clearFlags; cam.backgroundColor = mapCam.backgroundColor;
                // round 15: click-drag panning and wheel zoom on the map (only while the flow is the map; the title keeps its pose)
                var mp = rig.GetComponent<MapPan>() ?? rig.gameObject.AddComponent<MapPan>();
                var pts = campaign != null && campaign.provinces.Count > 0 ? campaign.provinces.Select(p => p.mapPos).ToList()
                    : FindObjectsByType<ProvinceAnchor>(FindObjectsSortMode.None).Select(a => a.transform.position).ToList();
                mp.Begin(cam, mapCam.transform.position, mapCam.transform.rotation, pts);
                return true;
            }
            { var mp = rig.GetComponent<MapPan>(); if (mp) mp.End(); }
            rig.enabled = true;
            cam.transform.localPosition = Vector3.zero; cam.transform.localRotation = Quaternion.identity;
            cam.clearFlags = RenderSettings.skybox ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.02f, 0.05f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 600f;
            if (on)
            {
                var c = campaign != null && campaign.provinces.Count > 0 ? campaign.provinces.Aggregate(Vector3.zero, (a, p) => a + p.mapPos) / campaign.provinces.Count : Vector3.zero;
                rig.orbitCenter = c; rig.orbitRadius = 30f; rig.orbitHeight = 22f; rig.orbitSpeed = 0.6f; rig.orbitLookHeight = 0f;
                rig.SetMode(CameraRig.Mode.Orbit, 0.6f);
            }
            return false;
        }
    }
}
