using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    /// Gravemarch's game flow (Title -> CreateHero -> ConquestMap -> Battle -> Result -> ConquestMap), the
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
        HeroPreview preview;
        Hero hero; Horde horde; Battle battle;
        string pendingSite; bool loading;
        Campaign.Province attacking;
        public float fps;

        void Awake()
        {
            if (I && I != this) { Destroy(gameObject); return; }
            if (GMMapShots.Requested && !GMMapShots.Isolated(GMMapUi.Argument("-savedir")))
            {
                Debug.LogError("[Map UI] Supply an isolated -savedir in the lane.");
                enabled = false; Application.Quit(2); return;
            }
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
            GameRequests.ChooseRisks = ChooseRisks;
            GameRequests.ChooseCard = ChooseCard;
            GameRequests.ChooseBattleDomains = ChooseBattleDomains;   // round 27
            GameRequests.ChooseSigil = ChooseSigil;
            Battle.SigilGranted = id => { if (campaign != null && !campaign.sigils.Contains(id)) campaign.sigils.Add(id); if (campaign != null && string.IsNullOrEmpty(campaign.carried)) campaign.carried = id; PublishMap(); };
            Battle.SigilCarry = id => { if (campaign == null || string.IsNullOrEmpty(id)) return; if (!campaign.sigils.Contains(id)) campaign.sigils.Add(id); campaign.carried = id; PublishMap(); };   // round 31: "Take <Sigil>"
            GameRequests.StartNewGame = StartNewGame;
            GameRequests.ConfirmHero = ConfirmHero;
            GameRequests.AttackProvince = AttackProvince;
            GameRequests.Pause = Pause;
            GameRequests.Resume = Resume;
            GameRequests.QuitToTitle = QuitToTitle;
            GameRequests.ReturnToMap = ReturnToMap;
            GameRequests.SelectProvince = SelectProvince;
            GameRequests.ContinueGame = ContinueGame;
            // round 19 (gear): changes only between battles; the Armoury and the result screen call these
            GameRequests.Equip = uid => { if (!GearOpen) return; if (Gear.Equip(uid)) AfterGear(); };
            // round 21 (UI): the Armoury hero is dressed after any gear change, whoever made it (equip, take off, temper,
            // salvage, the stash, a pickup)
            GameEvents.GearChanged += () => { if (preview && preview.body) DressBody(preview.body); MapHeroStats(); };
            GameRequests.TakeOff = slot => { if (!GearOpen) return; if (Gear.TakeOff(slot)) AfterGear(); };
            GameRequests.Salvage = uid => { if (!GearOpen) return; if (Gear.Salvage(uid)) AfterGear(); };
            GameRequests.Temper = uid => { if (!GearOpen) return; if (Gear.Temper(uid)) AfterGear(); };
            GameRequests.ChooseSpoil = ChooseSpoil;
            GameRequests.ToStash = uid => { if (!GearOpen) return; if (Gear.ToStash(uid)) AfterGear(); };
            Battle.GearPickup = OnGearPickup;
            // round 35 (Ending): recovery needs the isolated gear and campaign paths before either first read.
#if GM_SANDBOX
            SandboxArena.OpenSaveFolder();
#else
            { var sa = Environment.GetCommandLineArgs(); int si = Array.FindIndex(sa, a => string.Equals(a, "-savedir", StringComparison.OrdinalIgnoreCase)); if (si >= 0 && si < sa.Length - 1) { System.IO.Directory.CreateDirectory(sa[si + 1]); Campaign.SavePathOverride = System.IO.Path.Combine(sa[si + 1], "gravemarch_save.json"); Gear.SavePathOverride = System.IO.Path.Combine(sa[si + 1], "gravemarch_gear.json"); Debug.Log("[GM] test save folder " + sa[si + 1]); } }
#endif
            Gear.EnsureLoaded(); Gear.Publish();
            // the UI's pause screen lists the march's keystones through this hook
            global::GMPauseScreen.Keystones = () => campaign?.build.keystones.Select(k => k.name).ToList() ?? new List<string>();
            GameState.HasSave = Campaign.HasSave;
            if (lib)
            {
                GameState.HeroLimits = new HeroLookLimits
                {
                    heads = 10, hairs = lib.hairs.Count + 1, beards = lib.beards.Count + 1,   // hair/beard 0 = none
                    skinTones = HeroBody.SkinTones.Length, hairColours = HeroBody.HairColours.Length,
                    skinToneSwatches = HeroBody.SkinTones, hairColourSwatches = HeroBody.HairColours,
                };
            }
            GameState.HeroDraftChanged = () => { if (preview) preview.Rebuild(GameState.HeroDraft); };
            Battle.Finished = OnBattleFinished;
            MakeCamera();
            HasUI = FindAnyObjectByType<Canvas>(FindObjectsInactive.Include) != null;
            if (!HasUI) gameObject.AddComponent<FallbackUI>();
            if (ClipCapture.Requested()) gameObject.AddComponent<ClipCapture>();
            else if (TerraceProof.Requested()) gameObject.AddComponent<TerraceProof>();   // round 26 (Core C): Keep Terrace proof (with -autotest, which keeps saves untouched)
            else if (AutoPilot.Requested()) gameObject.AddComponent<AutoPilot>();
            if (Environment.GetCommandLineArgs().Contains("-legacyanim")) Hero.LegacyAnim = true;
            // round 9: -manual = round-8 manual combat; -lordsigil = start with the Lord's Sigil (to try it on the horde)
            if (Environment.GetCommandLineArgs().Contains("-manual")) Hero.Manual = true;
            if (Environment.GetCommandLineArgs().Contains("-lordsigil")) Hero.LordSigilOwned = true;
            if (Environment.GetCommandLineArgs().Contains("-castskills")) Abilities.On = false;   // round 11: the round-10 cast skills
            // round 10: auto-aim is the saved setting (default on); -mouseaim forces mouse aim for a test
            Hero.AutoAim = PlayerPrefs.GetInt("gm_autoaim", 1) == 1 && !Environment.GetCommandLineArgs().Contains("-mouseaim");
            { var av = Environment.GetCommandLineArgs(); int ri = Array.IndexOf(av, "-runvariant"); if (ri >= 0 && ri < av.Length - 1) Hero.RunVariant = av[ri + 1]; }
        }

        internal bool LoadingScene => loading;
        void Start()
        {
#if GM_SANDBOX
            StartSandbox();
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
            data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            rig = go.AddComponent<CameraRig>();
            rig.cam = cam;
            rig.mode = CameraRig.Mode.Orbit;
        }

        void Update()
        {
            if (RegentEnding.Active) return; // round 35 (Ending): the shot owns the cursor and game input
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 1e-4f), 0.05f);
            var f = GameState.Flow;
            ArmouryPreview();   // round 19
            GameInput.Locked = f != FlowState.Battle || GameState.SigilChoiceOpen;   // round 31: the Sigil choice owns input
            // round 9: the high camera aims with a visible cursor (confined to the window); third person locks it
            bool high = CameraRig.I && CameraRig.I.CursorAims && !(Hero.I && Hero.I.AutoAimOn);   // round 23 (Core B): the cursor aims only with -oldmouse   // auto-aim: the cursor stays free for the menus
            bool lockCursor = f == FlowState.Battle && !GameState.SigilChoiceOpen && Application.isFocused && !(AutoPilot.I) && !high;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : (f == FlowState.Battle && high && Application.isFocused && !(AutoPilot.I) ? CursorLockMode.Confined : CursorLockMode.None);
            Cursor.visible = !lockCursor;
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
#if !GM_SANDBOX
            b.FillViews(GameState.Skills); // The campaign belt has six slots. The sandbox draws its full loadout.
#endif
            GameState.Ultimate = null; GameState.Ultimate01 = 0f;   // round 12 (owner): the old ultimate (V) is removed
            GameState.Level = b.level;
            GameState.Xp01 = Mathf.Clamp01(b.xp / (float)BuildData.XpToNext(b.level));
        }

        public void SetFlow(FlowState f)
        {
            GameState.Flow = f;
            if (campaign != null) GameState.GearLocked = !GearOpen;   // round 22: open in the pause menu mid-battle too
            Time.timeScale = f == FlowState.LevelUp || f == FlowState.Paused || GameState.SigilChoiceOpen ? 0f : 1f;   // round 31: the Sigil choice keeps the battle paused
            GameEvents.FlowChanged?.Invoke(f);
        }

        // ------------------------------------------------------------------ requests

        void Title()
        {
            campaign = null;
            Battle.Build = null;
            if (preview) Destroy(preview.gameObject);
            GameState.Skills.Clear(); GameState.Ranks = new Dictionary<Domain, int>(); GameState.Boss01 = -1;
            bool titleOk = !string.IsNullOrEmpty(titleScene) && Application.CanStreamedLevelBeLoaded(titleScene);
            StartCoroutine(Load(titleOk ? titleScene : MapSceneName(), () =>
            {
                rig.target = null; rig.lockTarget = null;
                if (titleOk && UseMapCamera(true)) { SetFlow(FlowState.Title); return; }   // World's TitleCamera pose
                UseMapCamera(false);
                var map = FindAnyObjectByType<ConquestMap>();
                Vector3 c = map && map.provinces.Length > 0 ? map.provinces.Where(p => p).Aggregate(Vector3.zero, (a, p) => a + p.transform.position) / map.provinces.Count(p => p) : Vector3.zero;
                rig.orbitCenter = c; rig.orbitRadius = 34f; rig.orbitHeight = 16f; rig.orbitSpeed = 3f; rig.orbitLookHeight = 0f;
                rig.SetMode(CameraRig.Mode.Orbit, 0f);
                SetFlow(FlowState.Title);
            }));
        }

        void StartNewGame()
        {
            if (GameState.Flow != FlowState.Title) return;
            GameState.HeroDraft ??= new HeroLook();
            if (preview) { Destroy(preview.gameObject); preview = null; }   // round 19: the Armoury's dressed hero is not the creation preview
            preview = HeroPreview.Create(GameState.HeroDraft);
            if (preview.cam) preview.cam.enabled = true;
            SetFlow(FlowState.CreateHero);
        }

        /// Title -> ConquestMap with the saved march (JSON in Application.persistentDataPath).
        void ContinueGame()
        {
            if (GameState.Flow != FlowState.Title) return;
            var c = Campaign.Load();
            if (c == null) { GameState.HasSave = false; return; }
            campaign = c;
            GameState.Skills.Clear();
            ToMap();
        }

        void ConfirmHero(HeroLook look)
        {
            if (GameState.Flow != FlowState.CreateHero) return;
            campaign = new Campaign { look = look ?? GameState.HeroDraft ?? new HeroLook() };
            if (AutoPilot.I && AutoPilot.Seed >= 0) campaign.mapSeed = AutoPilot.Seed;
            Stats.PublishPassives();   // r37 carry: a new campaign has a fresh build (passives live on it)
            freshEndingCampaign = true; // round 35 (Ending)
            if (preview) { Destroy(preview.gameObject); preview = null; }
            GameState.Skills.Clear();
            ToMap();
        }

        bool CanSaveCampaign => !QuickPlayActive && !ClipCapture.Active && (!AutoPilot.I || AutoPilot.QuickSaveProof
#if GM_DEBUG
            || AutoPilot.I.PersistLossProof
#endif
        );

        void ToMap() => LoadConquestMap(campaign?.pendingDefeat, true);

        internal void CloseDefeat()
        {
            if (GameState.Flow != FlowState.ConquestMap || string.IsNullOrEmpty(campaign?.pendingDefeat)) return;
            campaign.pendingDefeat = null;
            if (CanSaveCampaign) campaign.Save();
        }

        void LoadConquestMap(string selection, bool save)
        {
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
                if (save && CanSaveCampaign) { campaign.Save(); GameState.HasSave = true; }
                if (EndingMapReady(map)) return; // round 35 (Ending)
                SetFlow(FlowState.ConquestMap);
                if (pendingSite != null) { var s = pendingSite; pendingSite = null; SiteReward(s); }
            }));
        }

        /// Round 12: the map-level state the UI reads: Domain points (your stats), Sigils, the carried one, progress.
        // ------------------------------------------------------------------ round 19: gear (brief r19_gear)

        // round 22 (owner: "why can't I change gear during battle? I should be able to do that"): gear changes whenever the
        // game is not running a fight frame: the map, the result screen, and the pause menu in battle (paused, so the ~13 ms
        // body swap is free). Not while a level-up card is up.
        bool GearOpen => GameState.Flow != FlowState.Battle && GameState.Flow != FlowState.LevelUp;
        void AfterGear()
        {
            PublishMap();
            if (campaign != null) GameState.Provinces = campaign.Views();
            if (preview && campaign != null) DressBody(preview.body);
            GearInBattle();
            // r37 domains: keep gear-earned bonuses even if the player swaps back and quits here.
            if (campaign != null && !QuickPlayActive && !AutoPilot.I && !ClipCapture.Active) campaign.SaveEarnedDomains();
        }

        /// Round 22 (Core B): a gear change in the pause menu mid-battle counts at once: stats and foes / reach (Gear sums,
        /// live), life / flasks / rolls, the Domain points from gear (Stats.Points; the card pool follows from the next level-up,
        /// nothing already picked changes), the hero's look, the weapon type with its stance, grip and effects, and a fresh
        /// combo for the new weapon.
        void GearInBattle()
        {
            if (!battle || battle.over || !Hero.I || campaign == null) return;
            Stats.Points = campaign.DomainPoints();
            Build.AllowedDomains = AllowedDomains(Stats.Points, attacking);
            var chosen3 = ChosenDomains(attacking); if (chosen3 != null) Build.AllowedDomains = chosen3;   // round 27: bring three Domains
            DressBody(Hero.I.body);
            Hero.I.GearSwapped();
            if (Hero.UseTypes) PrewarmType(Weapons.Current);
            GameState.HeroStats = Stats.HeroRows(Hero.I);
            Debug.Log($"[GM] gear changed mid-battle: {Gear.WornLine()}; weapon {Weapons.Current}");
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

        readonly List<Gear.Piece> spoilChoice = new();
        string spoilSource = "";

        internal void TakeBestSpoil()
        {
            if (spoilChoice.Count == 0) return;
            float Budget(Gear.Piece p) => GearTable.Budget(GearTable.Get(p.id), p.rarity);
            int best = 0;
            for (int i = 1; i < spoilChoice.Count; i++)
                if (Budget(spoilChoice[i]) > Budget(spoilChoice[best])) best = i;
            ChooseSpoil(best);
        }

        void ChooseSpoil(int i)
        {
            if (QuickPlayActive || i < 0 || i >= spoilChoice.Count) return;
            var p = spoilChoice[i];
            spoilChoice.Clear(); GameState.SpoilsChoice = new List<GearView>();
            string where = Gear.Add(p, true, spoilSource);
            EndingSpoilChosen(); // round 35 (Ending): acknowledge after the gear save
            LastResult?.gearFound.Add(Gear.View(p));
            Debug.Log($"[GM] spoil kept: {GearTable.Get(p.id).name} ({(Rarity)p.rarity}) -> {where}");
            AfterGear();
        }

        /// The Warden's chest piece was walked over: kept at once (equipped if its slot is empty), win or lose.
        void OnGearPickup()
        {
            var p = attacking; if (p == null || p.chestClaimed || p.chestSlot < 0) return;
            var piece = Gear.FromKey(p.chestKey, "Warden's chest, " + p.name);
            if (piece == null) return;
            p.chestClaimed = true;
            string where = Gear.Add(piece, true);
            var v = Gear.View(piece);
            battleFound.Add(v);
            GameEvents.GearFound?.Invoke(v, true);
            if (CanSaveCampaign) campaign.Save();
            Debug.Log($"[GM] Warden's chest: {v.title} -> {where}");
            if (where == "worn" && Hero.I) { Hero.I.ResetGearLive(); DressBody(Hero.I.body, GearTable.Get(piece.id).slot); }   // the one slot: on the hero now
        }
        readonly List<GearView> battleFound = new();

        /// Round 21 (Core B): what VFX's chests need to look right: the Warden's piece (its rarity colour, Domain and the model
        /// that drops out) and the vault's best offer (the colour of the light in the vault chest).
        void ChestLooks(Campaign.Province p)
        {
            battle.chestItem = ""; battle.chestRarity = 0; battle.chestDomain = null; battle.vaultRarity = 0;
            if (p == null) return;
            var f = (p.chestKey ?? "").Split(':');
            var d = GearTable.Get(f[0]);
            if (d != null) { battle.chestItem = d.id; battle.chestRarity = f.Length > 1 && int.TryParse(f[1], out var r) ? Mathf.Clamp(r, 0, 3) : 0; battle.chestDomain = d.noDomain ? (Domain?)null : d.domain; }
            foreach (var k in p.endKeys) { var e = k.Split(':'); if (e.Length > 1 && int.TryParse(e[1], out var er)) battle.vaultRarity = Mathf.Max(battle.vaultRarity, Mathf.Clamp(er, 0, 3)); }
        }

        /// The battle's ending pays: vault 1 of 3, champion (piece or relic, plus Grave-iron), lord (relic or piece), boss
        /// (1 of 3 and a relic). Pieces go onto empty slots, else the stash, else the waiting list.
        void PayEnding(RunResult r)
        {
            var p = attacking; if (p == null || p.endClaimed || p.endKind.Length == 0) return;
            p.endClaimed = true;
            string src = p.endKind switch { "vault" => "Vault, ", "champion" => "Champion, ", "lord" => "Lord, ", "boss" => "The boss, ", _ => "" } + p.name;
            var found = new List<GearView>();
            void Take(Gear.Piece piece) { if (piece == null) return; StepUp(piece); Gear.Add(piece, true, src); found.Add(Gear.View(piece)); }
            string relic = Campaign.RelicFor(p);
            switch (p.endKind)
            {
                case "vault":
                case "boss":
                    spoilChoice.Clear(); spoilSource = src;
                    foreach (var k in p.endKeys) { var o = Gear.Offer(k, src); if (o != null) { StepUp(o); spoilChoice.Add(o); } }
                    if (p.endKind == "boss" && relic.Length > 0) Take(Gear.NewPiece(relic, Gear.BossRarity(Gear.LootTier), src));
                    break;
                case "champion":
                {
                    // round 26: an Arena's wagers: one rarity better per "rarity" curse, one more piece per "piece" curse (Ancient
                    // at most); dying in the Arena never gets here, so the wagered loot is lost with the battle
                    int up = Battle.LastWagerRarity, more = Battle.LastWagerPieces; Battle.LastWagerRarity = Battle.LastWagerPieces = 0;
                    var champ = relic.Length > 0 ? Gear.NewPiece(relic, Gear.RollRarity(new System.Random(campaign.mapSeed ^ p.id.Length), true), src) : Gear.FromKey(p.endKeys.FirstOrDefault() ?? "", src);
                    if (champ != null && up > 0) champ.rarity = Mathf.Min(3, champ.rarity + up);
                    Take(champ);
                    var wr = new System.Random(campaign.mapSeed ^ p.id.Length ^ 0x3a6e);
                    for (int i = 0; i < more; i++)
                    {
                        var extra = Gear.FromKey(Gear.Key(Gear.Roll(wr, null, Mathf.Min(3, Gear.RollRarity(wr, true) + up))), src);
                        Take(extra);
                    }
                    Gear.AddGraveIron(3);
                    battle.championIron = 3;
                    break;
                }
                case "lord":
                    Take(relic.Length > 0 ? Gear.NewPiece(relic, 0, src) : Gear.FromKey(p.endKeys.FirstOrDefault() ?? "", src));
                    break;
            }
            r.gearFound.AddRange(found);
            Debug.Log($"[GM] ending paid for {p.name} ({p.kind}, {p.endKind}): {string.Join(", ", found.Select(g => g.title + " r" + g.rarity))}");   // round 26
            GameState.SpoilsChoice = spoilChoice.Select(Gear.View).ToList();
            var shown = found.Concat(GameState.SpoilsChoice).ToList();
            if (shown.Count > 0 && !FirstRegentVictory(r)) GameEvents.SpoilsOffered?.Invoke(shown, spoilChoice.Count > 0); // round 35 (Ending)
            // the autopilot (and a test run with no UI) keeps the offer with the biggest budget
            if (AutoPilot.I && spoilChoice.Count > 0 && !(battle && battle.firstVault)) TakeBestSpoil();
        }

        /// The autopilot wears whatever has more budget than the worn piece of its slot (a player would compare too).
        public void AutoEquip()
        {
            foreach (var v in GameState.GearStash.Concat(GameState.GearWaiting).ToList()) if (v.better) Gear.Equip(v.uid);
            AfterGear();
        }

        /// Round 19: puts the worn gear's look families on a body (helm, armour, gloves, boots, weapon; trinkets have no model).
        /// A full outfit costs ~13 ms, so it runs at battle start, in the Armoury, and for the one slot a chest piece fills.
        public static void DressBody(HeroBody b, GearSlot? only = null)
        {
            if (!b) return;
            foreach (var (gs, look) in new[] { (GearSlot.Helm, HeroBody.Look.Helm), (GearSlot.Armour, HeroBody.Look.Armour), (GearSlot.Gloves, HeroBody.Look.Gloves), (GearSlot.Boots, HeroBody.Look.Boots) })
            {
                if (only.HasValue && only.Value != gs) continue;
                var (fam, r, id) = Gear.WornLook(gs);
                if (fam.Length == 0) { if (b.LookOf(look) != null) b.ClearGear(look); continue; }
                var d = GearTable.Get(id);
                b.ApplyGear(look, fam, r, d.noDomain ? (Domain?)null : d.domain);
            }
            if (!only.HasValue || only.Value == GearSlot.Weapon)
            {
                var (wf, wr, wid) = Gear.WornLook(GearSlot.Weapon);
                if (wf.Length == 0) { if (b.WeaponOf != null) b.ResetWeapon(); }
                else { var d = GearTable.Get(wid); b.ApplyWeapon(wf, wr, d.noDomain ? (Domain?)null : d.domain); }
                // round 21 (owner, the Armoury hero: "animated in idle and reflecting whatever it has equipped"): the worn
                // type's hold (the greatsword scaled to 1.6 m with both hands on the grip) and its combat idle. The battle
                // hero sets its own stance (Hero.ApplyStance); this covers the Armoury's turntable body.
                var wd = wid.Length > 0 ? GearTable.Get(wid) : null;
                var wk = Weapons.Of(wd != null ? wd.weaponType : WeaponType.Sword);
                b.SetHeld(wk.twoHand ? wk.heldLength : 0f, wk.twoHand);
                if (b.anim != null && !(Hero.I && Hero.I.body == b))
                {
                    var idle = Library.AnimClip(wk.twoHand ? "l_idle" : "k_idle");
                    if (idle) b.anim.SetStance(idle, null);
                }
            }
        }

        /// The Armoury's turntable hero (GameState.HeroPreviewRT): made on the map, dressed on every gear change, and rendered
        /// only while the UI says the Armoury is open (GameState.ArmouryOpen).
        string lastHover = "";
        void ArmouryPreview()
        {
            // round 22: also in the pause menu mid-battle (the Armoury works there now); the stage is 4 km off, lit on its own
            if (GameState.Flow == FlowState.Battle && preview && preview.cam && preview.cam.enabled) preview.cam.enabled = false;   // never render it while fighting
            if (campaign == null || !(GameState.Flow == FlowState.ConquestMap || (GameState.Flow == FlowState.Paused && battle))) return;
            if (!preview) { preview = HeroPreview.Create(campaign.look); DressBody(preview.body); }
            if (preview.cam) preview.cam.enabled = GameState.ArmouryOpen;
            // the stats as if the hovered piece were worn (the map's Domain points, gear included)
            if (GameState.GearHover != lastHover)
            {
                lastHover = GameState.GearHover;
                if (string.IsNullOrEmpty(lastHover)) GameState.HeroStatsIf = new List<StatRow>();
                else
                {
                    var keep = Stats.Points;
                    // r37 domains: a preview cannot unlock a conquest bonus.
                    GameState.HeroStatsIf = Gear.StatsIf(lastHover, () => { Stats.Points = campaign.DomainPoints(observe: false); return Stats.HeroRows(null); });
                    Stats.Points = keep;
                }
            }
        }

        /// Round 22 (final check in the player: the map's Armoury kept the stats from before an equip): YOUR STATS on the map
        /// are the values a battle would start with, from the gear worn now and the map's Domain points. Runs before the UI's
        /// own GearChanged refresh (GM subscribed first). In a battle the hero's live rows stand (GearInBattle).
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
            GameState.GearLocked = !GearOpen; Gear.Publish();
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
            GameState.Loot = campaign.loot.ToList();
            var sel = campaign.Find(GameState.SelectedProvinceId ?? "");
            if (sel != null) GameState.ProvinceDepth = campaign.Depth(sel);
        }

        void ChooseRisks(List<string> selected)
        {
            if (GameState.Flow != FlowState.ConquestMap || campaign == null || loading) return;
            var p = campaign.Find(GameState.SelectedProvinceId);
            int n = ProgressionDebug.Held(campaign.provinces.Count(q => q.held && !q.start)) + 1;
            if (p == null || p.held || !BattlePlan.CanChoose(n, p)) return;
            p.risksTaken = BattlePlan.Risks.Intersect(selected ?? Enumerable.Empty<string>()).ToList();
            GameState.Provinces = campaign.Views();
            if (CanSaveCampaign) campaign.Save();
        }

        void ChooseSigil(string id)
        {
            if (campaign == null || string.IsNullOrEmpty(id) || !campaign.sigils.Contains(id)) return;
            campaign.carried = id; PublishMap();
            if (CanSaveCampaign) campaign.Save();
        }

        void AttackProvince(string id)
        {
            if (GameState.Flow != FlowState.ConquestMap || campaign == null || loading) return;
            var p = campaign.Find(id);
            if (p == null || !campaign.Attackable(p)) { Debug.LogWarning("[GM] province not attackable: " + id); return; }
            attacking = p;
            campaign.lastProvince = id;
            GameState.SelectedProvinceId = id;
            // round 27: the map's boss fights on Battle_PaleKeep (Keep Terrace's boss dressing); Keep Terrace stands in
            if (p.stronghold && !Environment.GetCommandLineArgs().Contains("-oldregent")) p.battleScene = Application.CanStreamedLevelBeLoaded("Battle_PaleKeep") ? "Battle_PaleKeep" : "Battle_KeepTerrace";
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
            battle.stronghold = attacking != null && attacking.stronghold;
            // round 12: the ending follows the province's kind; 8-minute battles (owner); stats from Domain points
            battle.endKind = attacking != null ? attacking.kind : "Lord";
            { var ea = Environment.GetCommandLineArgs(); int ei = Array.IndexOf(ea, "-endkind"); if (ei >= 0 && ei < ea.Length - 1) battle.endKind = ea[ei + 1]; }   // round 21 test (Core B): force the ending (Treasure = the vault chest)
            battle.lordDuel = battle.endKind == "Lord" || battle.endKind == "Boss";
            battle.stronghold = false;
            // round 27: the map's boss is the Pale Regent's court fight (-oldregent: round 26's Colossus duel)
            battle.regent = attacking != null && attacking.stronghold && !Environment.GetCommandLineArgs().Contains("-oldregent");
            if (battle.regent) battle.lordDuel = false;
            battle.lordDomain = attacking != null ? attacking.domain : Domain.Bone;
            battle.lordName = attacking != null ? attacking.lordName : "";
            battle.UseFaction(attacking != null ? attacking.faction : "Pale Court");   // round 15: the Cinder Host's demons
            battle.duration = Battle.OldThreat ? 480f : 360f;   // round 17 (owner approved option A): 6:00 in three acts
            // round 19: an offer left open on the map is settled before the next battle (the best budget kept, nothing dropped)
            if (!QuickPlayActive && spoilChoice.Count > 0) TakeBestSpoil();
            // On a fresh ledger the first piece is the vault choice.
            battle.firstVault = attacking != null && !attacking.endClaimed && Gear.LedgerEmpty &&
                ProgressionDebug.Held(campaign.provinces.Count(p => p.held && !p.start)) == 0 && attacking.kind == "Treasure";
            if (battle.firstVault)
            {
                campaign.FixFirstLoot(attacking);
                Debug.Log($"[Rules] first vault {attacking.id}: chest slot {attacking.chestSlot}, choices {string.Join(", ", attacking.endKeys)}");
            }
            battle.chestReady = attacking != null && attacking.chestSlot >= 0 && !attacking.chestClaimed;
            ChestLooks(attacking);   // round 21 (Core B): the chest piece's rarity / Domain / model and the vault's light
            battleFound.Clear(); Hero.ResetSwingStats();
            GameState.GearLocked = true;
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
            GameState.ProvinceDanger = Mathf.RoundToInt(battle.ThreatStep) + 1;
            GameState.EventTimes.Clear(); GameState.EventNames.Clear(); GameState.ActIndex = 1; GameState.ShrineActive = false;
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
                if (markers.kind == "March")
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
            // round 12: every province battle is a Hold now (World); the old march scenes are fought as holds too
            bool wantMarch = attacking != null && attacking.battle == "March" && !attacking.stronghold;
            if (wantMarch)
            {
                battle.march = true;
                battle.siteLabel = ((attacking != null ? attacking.domain.ToString() + " " + attacking.site : "SITE")).ToUpperInvariant();
                if (markers && markers.kind == "March" && markers.route.Length > 0)
                {
                    battle.route = markers.route.Where(t => t).Select(t => t.position).ToArray();
                    battle.site = markers.site ? markers.site.position : battle.route[battle.route.Length - 1];
                    battle.ambush = markers.ambushSpawns.Where(t => t).Select(t => t.position).Concat(battle.graves).ToArray();
                }
                else TemporaryRoute();
            }
            // round 27 (spec r23 section 4, "cheap variety"): a Hold field starts from one of World's three start corners and
            // a March may run its road the other way; both seeded by the province (-startcorner N / -roadreverse 0|1 for tests)
            Quaternion? faceOverride = null;
            if (markers && attacking != null && !attacking.stronghold && attacking.battle != "Arena")
            {
                int seed = 0; unchecked { foreach (char ch in attacking.id) seed = seed * 31 + ch; } seed &= 0x7fffffff;
                Transform TF(string f) { var fi = markers.GetType().GetField(f); return fi != null ? fi.GetValue(markers) as Transform : null; }
                if (battle.march)
                {
                    var rs = TF("roadEndStart"); var re = TF("roadEndSite");
                    int fr = AutoPilot.ArgInt("-roadreverse", -1);
                    bool reverse = rs && re && battle.route.Length > 1 && (fr >= 0 ? fr == 1 : (seed & 1) == 1);
                    if (reverse)
                    {
                        battle.route = battle.route.Reverse().ToArray();
                        battle.heroStart = rs.position; battle.site = re.position; faceOverride = rs.rotation;
                        battle.marchReversed = true;
                    }
                    Debug.Log($"[GM] March {attacking.name}: road {(reverse ? "run backwards (from the site's end)" : "run as built")}");
                }
                else
                {
                    var fi = markers.GetType().GetField("startCorners");
                    var corners = fi != null && fi.GetValue(markers) is Transform[] cs ? cs.Where(t => t).ToArray() : new Transform[0];
                    if (corners.Length > 0)
                    {
                        int fc = AutoPilot.ArgInt("-startcorner", -1);
                        int ci = fc >= 0 ? Mathf.Clamp(fc, 0, corners.Length - 1) : seed % corners.Length;
                        battle.heroStart = corners[ci].position; faceOverride = corners[ci].rotation;
                        battle.startCorner = ci;
                        Debug.Log($"[GM] Hold {attacking.name}: start corner {ci} of {corners.Length} at {corners[ci].position}");
                    }
                }
            }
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
            if (attacking != null && attacking.battle == "Arena" && !attacking.stronghold && !battle.march)
            {
                battle.arena = true;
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
            Quaternion face = faceOverride ?? (markers && markers.heroStart ? markers.heroStart.rotation : Quaternion.LookRotation(battle.centre - battle.heroStart + Vector3.forward * 0.01f));
            hgo.transform.SetPositionAndRotation(battle.heroStart + Vector3.up * 0.05f, Quaternion.Euler(0, face.eulerAngles.y, 0));
            hero = hgo.AddComponent<Hero>();
            hero.floorY = battle.heroStart.y;
            var body = HeroBody.Create(hgo.transform, campaign.look);
            DressBody(body);   // round 19: the worn gear's looks (the survey agent's HeroBody API)
            hero.Init(body);
            hero.ResetForBattle(campaign.build.level);
            hero.autopilot = AutoPilot.I;
            rig.target = hgo.transform; rig.lockTarget = null;
            rig.SetMode(CameraRig.Mode.Follow, 0f);
            rig.SnapBehindTarget();
            if (!rig.GetComponent<CameraOccluders>()) { } // occluders live on the camera object per battle
            var occ = cam.GetComponent<CameraOccluders>(); if (occ) Destroy(occ);
            cam.gameObject.AddComponent<CameraOccluders>().target = hgo.transform;
            if (!AutoPilot.NoPrewarm) Prewarm(battle.stronghold);
            // the HUD reads these the moment the flow turns to Battle (UI: a march must never flash the hold bar)
            GameState.BattleKind = battle.arena ? "Arena" : battle.march ? "March" : "Hold";
            GameState.ObjectiveText = battle.arena ? "THE GAUNTLET" : battle.march ? "MARCH TO THE " + battle.siteLabel : battle.regent ? "KILL THE BANNER-BEARER" : battle.stronghold ? "BREAK THE THREE BANNERS" : "HOLD THE FIELD";
            if (battle.arena) { GameState.ArenaWave = 0; GameState.ArenaWaves = Battle.ArenaWaveCount; GameState.ArenaBreak = true; GameState.ArenaBreakLeft = 0f; GameState.ArenaQueuedPicks = 0; GameState.ArenaWagers = new List<string>(); }
            GameState.HasObjectivePoint = false;
            SetFlow(FlowState.Battle);
            if (QuickPlayActive) QuickStartLevel();   // budget the encounter from the granted level
            if (ProgressionDebug.StartLevel > 0)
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
            battle.Begin(horde, attacking);
        }

        /// A stand-in march on an arena: from the hero start, weaving through the field, to the gate (the site).
        /// Used only while the province's own march scene does not exist; logged so it is never mistaken for World's route.
        void TemporaryRoute()
        {
            Vector3 a = battle.heroStart, c = battle.centre;
            var markers = FindAnyObjectByType<BattleMarkers>();
            Vector3 end = markers && markers.gate ? markers.gate.position : battle.captainSpot;
            Vector3 dir = end - a; dir.y = 0; Vector3 side = Vector3.Cross(Vector3.up, dir.normalized);
            battle.route = new[] { a, a + dir * 0.25f + side * 9f, c - side * 8f, a + dir * 0.72f + side * 7f, end - dir.normalized * 6f };
            for (int i = 0; i < battle.route.Length; i++) battle.route[i].y = Horde.GroundY(battle.route[i], a.y);
            battle.site = end - dir.normalized * 3f; battle.site.y = Horde.GroundY(battle.site, a.y);
            battle.ambush = battle.graves.Concat(battle.edge).ToArray();
            Debug.Log("[GM] march: temporary route across " + SceneManager.GetActiveScene().name + " (World's march scene not present)");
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

        /// Autotest: make a province a March before World's map marks one.
        public void ForceMarch(string id) { var p = campaign?.Find(id); if (p != null) { p.battle = "March"; p.forcedMarch = true; GameState.Provinces = campaign.Views(); } }

        /// Pool pre-warm (round 4 profiling: hold-battle dips came from pool misses mid-fight; see the report).
        void Prewarm(bool stronghold)
        {
            float t0 = Time.realtimeSinceStartup;
            horde.Prewarm(battle ? battle.kHorde : EnemyKind.Skeleton, 240);   // round 16: per model (random picks drained one model at 190)   // round 15: 110 alive + ~40 dying reached 150 (a pool miss at depth 4)
            if (battle && battle.kHeavy != null) horde.Prewarm(battle.kHeavy, 24);
            if (battle && battle.kArcher != null) horde.Prewarm(battle.kArcher, 24);   // round 17
            if (battle && battle.kRunner != null) horde.Prewarm(battle.kRunner, 40);   // round 18: own faction only (the round-17 other-faction mix is gone)
            if (battle && battle.kArcher2 != null) horde.Prewarm(battle.kArcher2, 12);
            if (battle && battle.kWarden != null) horde.Prewarm(battle.kWarden, 1);
            horde.Prewarm(battle ? battle.kCaptain : EnemyKind.Captain, 2);
            horde.Prewarm(battle ? battle.kElite : EnemyKind.Necromancer, 2);
            if (stronghold) horde.Prewarm(EnemyKind.Colossus, 1);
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
            Debug.Log($"[GM] pre-warmed {Horde.Instantiated} enemies and {FxPool.Instantiated} effects in {(Time.realtimeSinceStartup - t0) * 1000f:0} ms");
        }

        static Vector3[] FindAll(string prefix) => FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith(prefix)).Select(t => t.position).ToArray();

        void OnBattleFinished(RunResult r)
        {
            if (!r.won || QuickPlayActive || ClipCapture.Active)
            {
                campaign.RevertBattleCarry();
                PublishSkills(); // The defeat verdict reads the retained level as soon as the result opens.
                Stats.PublishPassives();
            }
            LastResult = r;
            r.gearFound.AddRange(battleFound);   // round 19: the Warden's chest piece is kept win or lose
            GameState.GearLocked = false;
            // round 19: a chest piece that dropped but was not walked over, or a Warden still standing at a win: the piece is paid
            if (attacking != null && attacking.chestSlot >= 0 && !attacking.chestClaimed && (r.won || (battle && battle.PickupActive))) { int n0 = battleFound.Count; OnGearPickup(); for (int i = n0; i < battleFound.Count; i++) r.gearFound.Add(battleFound[i]); }
            Battle.Build = campaign.build;
            if (!r.won)
            {
                // Levels only increase inside a battle. The result keeps the peak; carry restored the entry build above.
                Debug.Log($"[Rules] {(leavingBattle ? "voluntary exit" : "loss")}: entry level {battle.entryLevel}, peak level {r.level}, restored level {campaign.build.level} XP {campaign.build.xp}");
                if (!leavingBattle && attacking != null && !QuickPlayActive && !ClipCapture.Active) Debug.Log(campaign.LoseProvince(attacking));
            }
            if (r.won && attacking != null && !QuickPlayActive && !ClipCapture.Active)
            {
                PayEnding(r);
                campaign.TakeProvince(attacking);   // held, taken, skulls cleared, region (rules)
                // A chest paid during settlement can save above. Until the province is held, it must save entry carry.
                campaign.CommitBattleCarry();
                // round 12: provinces pay Domain points (no more site cards); a Treasure province gives a placeholder spoil
                pendingSite = null;
                lastLoot = "";
                // round 19: the round-13 placeholder loot is replaced by gear (PayEnding above)
                lastLoot = string.Join(", ", r.gearFound.Select(g => g.title));
                PublishMap();
                r.ranks = campaign.build.RankTable();
            }
            battle.PayRiskIron(r);
            GameState.Provinces = campaign.Views();
            if (CanSaveCampaign) { campaign.Save(); GameState.HasSave = true; }
            if (leavingBattle) return;
            if (StartRegentEnding(r)) return; // round 35 (Ending): ownership and loot are durable before the shot
            ShowBattleResult(r);
        }

        void ShowBattleResult(RunResult r) // round 35 (Ending)
        {
            Time.timeScale = 1f;
            SetFlow(FlowState.Result);
            AfterGear();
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
            if (GameState.Flow != FlowState.Result && GameState.Flow != FlowState.Paused) return;
            if (!SettlePausedExit()) return;
            if (QuickPlayActive) { EndQuickPlay(); return; }
            if (campaign == null) { Title(); return; }
            if (GameState.Flow == FlowState.Paused) AbandonBattleCarry();
            if (ReturnFromEndingResult()) return; // round 35 (Ending): already on the navigable map
            Time.timeScale = 1f;
            ToMap();
        }

        // ------------------------------------------------------------------ round 28: the debug panel (owner's tool)

        /// Quick play: one battle on the current save's hero, gear, Sigils and Domains (or a new hero), with nothing written:
        /// no province taken, no loot banked, no save or gear file touched; afterwards the campaign is put back as it was.
        public static bool QuickPlayActive;
        public static readonly Dictionary<string, int> QuickArgs = new();   // "-startcorner", "-roadreverse" (read by AutoPilot.ArgInt)
        public static Action QuickPlayEnded;                                 // the panel reopens
        string qpSnapshot; bool qpHadCampaign; FlowState qpFrom; int qpStartLevel = 1, qpSeed = -1;
        public bool QuickReady => !loading && (GameState.Flow == FlowState.Title || GameState.Flow == FlowState.ConquestMap);

        /// provinceId: the province whose battle is played (or the template for a battlefield); scene / mode / faction
        /// override it when not empty (mode: Hold, March, Arena, Boss).
        public void QuickPlay(string provinceId, string scene, string mode, string faction, int startCorner, int roadReverse, int seed, int startLevel)
        {
            if (!QuickReady) return;
            QuickPlayActive = true; Gear.NoPersist = true;
            qpFrom = GameState.Flow; qpHadCampaign = campaign != null; qpSnapshot = campaign?.ToJson();
            QuickArgs.Clear();
            if (startCorner >= 0) QuickArgs["-startcorner"] = startCorner;
            if (roadReverse >= 0) QuickArgs["-roadreverse"] = roadReverse;
            qpStartLevel = Mathf.Clamp(startLevel, 1, 20); qpSeed = seed;
            if (campaign == null) campaign = Campaign.Load() ?? new Campaign { look = GameState.HeroDraft ?? new HeroLook() };
            Debug.Log($"[GM] quick play: {provinceId} scene {scene} mode {mode} faction {faction} corner {startCorner} reverse {roadReverse} seed {seed} level {qpStartLevel}");
            StartCoroutine(QuickGo(provinceId, scene, mode, faction));
        }

        IEnumerator QuickGo(string provinceId, string scene, string mode, string faction)
        {
            if (GameState.Flow != FlowState.ConquestMap)
            {
                GameState.Skills.Clear(); ToMap();
                float end = Time.realtimeSinceStartup + 30f;
                while (GameState.Flow != FlowState.ConquestMap && Time.realtimeSinceStartup < end) yield return null;
            }
            while (loading) yield return null;
            var real = campaign.Find(provinceId) ?? campaign.provinces.FirstOrDefault(p => !p.start);
            if (real == null) { Debug.LogWarning("[GM] quick play: no province " + provinceId); EndQuickPlay(); yield break; }
            var q = real.Clone();
            if (!string.IsNullOrEmpty(mode))
            {
                q.battle = mode == "Boss" ? "Hold" : mode;
                q.stronghold = mode == "Boss";
                if (mode == "Arena") q.kind = "Elite";
                if (mode == "Boss") q.kind = "Boss";
            }
            if (!string.IsNullOrEmpty(faction)) q.faction = faction;
            if (!string.IsNullOrEmpty(scene)) q.battleScene = scene;
            q.held = false;
            attacking = q;
            GameState.SelectedProvinceId = real.id;
            if (qpSeed >= 0) { UnityEngine.Random.InitState(qpSeed); SeedOffers(qpSeed); }
            string sc = q.stronghold && string.IsNullOrEmpty(scene) ? (Application.CanStreamedLevelBeLoaded("Battle_PaleKeep") ? "Battle_PaleKeep" : "Battle_KeepTerrace") : q.battleScene;
            if (string.IsNullOrEmpty(sc) || !Application.CanStreamedLevelBeLoaded(sc)) sc = "Battle_ColdHarrow";
            q.battleScene = sc;
            StartCoroutine(Load(sc, StartBattle));
        }

        bool qpSkipSave;
        bool ConsumeQuickSaveSkip() { if (!qpSkipSave) return false; qpSkipSave = false; return true; }

        void QuickStartLevel()
        {
            var b = campaign?.build; if (b == null || battle == null) return;
            if (qpSeed >= 0) UnityEngine.Random.InitState(qpSeed);
            battle.GiveLevels(qpStartLevel - b.level);
        }

        void EndQuickPlay(bool toTitle = false)
        {
            AbandonBattleCarry();
            QuickPlayActive = false; QuickArgs.Clear(); Time.timeScale = 1f; qpSkipSave = true;   // the map after quick play writes nothing either
            campaign = qpHadCampaign && qpSnapshot != null ? Campaign.FromJson(qpSnapshot) : null;
            Battle.Build = campaign?.build;
            Gear.NoPersist = false; Gear.Unload(); Gear.EnsureLoaded();
            attacking = null;
            if (toTitle || qpFrom == FlowState.Title || campaign == null) { qpSkipSave = false; Title(); } else { GameState.Skills.Clear(); ToMap(); }
            QuickPlayEnded?.Invoke();
        }

        /// "Unlock in the save": copy the save (and the gear file) to <file>.bak_<yyyyMMdd_HHmmss> first; returns the backup path.
        public string BackupSave()
        {
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss"), first = "";
            foreach (var f in new[] { Campaign.SavePath, Gear.SavePath })
                if (System.IO.File.Exists(f)) { var bk = f + ".bak_" + stamp; System.IO.File.Copy(f, bk, true); if (first == "") first = bk; }
            return first;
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
            var baks = System.IO.Directory.GetFiles(dir, System.IO.Path.GetFileName(Campaign.SavePath) + ".bak_*").OrderBy(f => f).ToList();
            if (baks.Count == 0) return "No backup found.";
            var last = baks[baks.Count - 1]; string stamp = last.Substring(last.LastIndexOf(".bak_") + 5);
            System.IO.File.Copy(last, Campaign.SavePath, true);
            var gb = Gear.SavePath + ".bak_" + stamp; if (System.IO.File.Exists(gb)) System.IO.File.Copy(gb, Gear.SavePath, true);
            Gear.Unload(); Gear.EnsureLoaded();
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
            if (GameState.Flow != FlowState.Battle || GameState.SigilChoiceOpen) return;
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
            AbandonBattleCarry();
            Time.timeScale = 1f;
            Title();
        }

        // ------------------------------------------------------------------ cards

        /// Level-up (from Battle) or a province site's spoils (on the map): pause and offer three cards.
        public void OfferCards(CardKind? only, Action after)
        {
            var b = campaign?.build; if (b == null) { after?.Invoke(); return; }
            int count = Battle.TwoCardPicks > 0 && only == null ? 2 : 3;   // round 26: the Arena's "Thin Hands" wager
            offers = b.RollOffers(rng, count, only);
            if (count == 2 && offers.Count > 0) Battle.TwoCardPicks--;
            if (offers.Count == 0) { offers = null; after?.Invoke(); return; }
            afterCards = after;
            beforeCards = GameState.Flow == FlowState.LevelUp ? beforeCards : GameState.Flow;
            GameState.Level = b.level; // The picker reads this synchronously when offered, including the final banked choice.
            SetFlow(FlowState.LevelUp);
            GameEvents.LevelUpOffered?.Invoke(offers.Select(o => o.view).ToList());
        }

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
        /// round 21 (Core C): the ending's reward is raised by the battle's rarity steps (the guard call, the altar's pact)
        static void StepUp(Gear.Piece p) { int st = Mathf.Min(GameState.EndRarityStep, FieldPlaces.RarityCap); if (p != null && st > 0) p.rarity = Mathf.Min(3, p.rarity + st); }   // capped: +1 on tier 1, +2 from tier 2

        void ChooseCard(int i)
        {
            if (choicePick != null && GameState.Flow == FlowState.LevelUp && offers == null)   // round 21 (Core C): the altar / the guard
            {
                var cp = choicePick; choicePick = null; choiceViews = null;
                SetFlow(beforeCards); cp(i); return;
            }
            if (GameState.Flow != FlowState.LevelUp || offers == null || i < 0 || i >= offers.Count) return;
            var o = offers[i]; offers = null;
            campaign.build.Apply(o);
            PublishSkills();
            SetFlow(beforeCards);
            var a = afterCards; afterCards = null; a?.Invoke();
        }

        void SiteReward(string site)
        {
            switch (site)
            {
                case "Forge": GameEvents.Banner?.Invoke("THE FORGE", "Choose a rune."); OfferCards(CardKind.Rune, null); break;
                case "Shrine": GameEvents.Banner?.Invoke("THE SHRINE", "Choose a keystone."); OfferCards(CardKind.Keystone, null); break;
                case "Muster": GameEvents.Banner?.Invoke("THE MUSTER", "Train a skill."); OfferCards(CardKind.SkillLevel, null); break;
                case "Armoury":
                {
                    var lib = Library.I;
                    var next = lib.gear.FirstOrDefault(g => !campaign.armoury.Exists(a => a.slot == g.slot));
                    if (next != null) { campaign.armoury.Add(next); GameEvents.Banner?.Invoke("THE ARMOURY", next.name + " is yours."); }
                    break;
                }
                default: GameEvents.Banner?.Invoke(site.ToUpperInvariant(), "The province is held."); break;
            }
        }

        // ------------------------------------------------------------------ scenes and cameras

        string MapSceneName() => Application.CanStreamedLevelBeLoaded(mapScene) ? mapScene : StandInMap;

        IEnumerator Load(string scene, Action done)
        {
            loading = true;
            Time.timeScale = 1f;
            if (hero) { Destroy(hero.gameObject); hero = null; }
            FxPool.Clear(); ZoneFx.Clear(); Missile.Clear();
            Enemy.All.Clear();
            GameState.HasObjectivePoint = false;
            rig.target = null; rig.lockTarget = null;
            var op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            if (op == null) { Debug.LogError("[GM] cannot load scene " + scene); loading = false; yield break; }
            while (!op.isDone) yield return null;
            yield return null;
            loading = false;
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
