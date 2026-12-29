using System.Collections.Generic;
using Gravemarch.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// Gravemarch UI root: one prefab (Assets/Gravemarch/UI/GMUIRoot.prefab) that holds every screen and switches
/// them on GameState.Flow / GameEvents.FlowChanged. The UI only READS GameState, listens to GameEvents and
/// calls GameRequests. Core instantiates the prefab once in the Boot scene.
public partial class GMUIRoot : MonoBehaviour
{
    public Canvas canvas;
    [Header("Screens")]
    public GameObject menuBackdrop;        // Synty plate behind Title and Create Hero
    public GameObject titlePlate, heroPlate;
    public GameObject dim;                 // dark veil behind LevelUp / Pause / Result
    public GMTitleScreen title;
    public GMMapScreen map;
    public GMBattleHud battle;
    public GMLevelUpScreen levelUp;
    public GMPauseScreen pause;
    public GMResultScreen result;
    public GMOptionsScreen options;
    public GameObject credits;
    public Button creditsBack;
    public GMDamageNumbers damageNumbers;
    public GMBannerView banner;
    public GMPlaceMarkers placeMarkers;    // round 21: places on the field (Core C)
    public GMSkillTip skillTip;            // round 17: the hover panel over War Belt sockets (paused / level-up only)
    [Header("Round 19: gear")]
    public GMArmoury armoury;              // legacy prefab reference for hiding the retired screen
    public GMSpoils spoils;                // the loot reveal over the result screen
    public GMPickupNotice pickupNotice;    // the small notice when a piece is picked up in battle
    public GMSigilChoice sigilChoice;      // round 31: "Choose your Sigil" after a Lord kill (owner note 17)
    public Sprite[] slotIcons = new Sprite[6];
    public GMRunesScreen.Art runeArt;
    public static GMUIRoot Instance;
    GMRunesScreen runes;
    public bool RunesOpen => runesOpen;
    [Header("Shared art")]
    public Sprite[] domainIcons = new Sprite[6];
    public Sprite[] kindIcons = new Sprite[5];      // Home, Lord, Treasure, Elite, Boss
    [Tooltip("Esc pauses in battle or on the march route and closes Options / Credits. Turn off if Core handles Esc itself.")]
    public bool handleEscape = true;

    FlowState shown = (FlowState)(-1);
    bool optionsOpen, creditsOpen, runesOpen, wired;
    CanvasGroup dimInput;
    System.Delegate hookFound, hookSpoils;

    void Awake()
    {
        Init();
        if (EventSystem.current == null && FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("GMUI_EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(transform, false);
        }
        GMOptionsScreen.ApplySaved();
    }

    /// Sets the shared style and wires the buttons. Safe to call more than once (the screenshot harness calls it in edit mode).
    public void Init()
    {
        GMUIStyle.DomainIcons = domainIcons;
        GMUIStyle.KindIcons = kindIcons;
        if (skillTip) { GMSkillTip.Instance = skillTip; skillTip.Hide(); }
        Instance = this;
        if (slotIcons != null && slotIcons.Length == 6) GMGear.SlotIcons = slotIcons;
        if (Gear.ItemsEnabled)
        {
            GMGear.OnFound = (v, mid) => { if (pickupNotice) pickupNotice.ShowObject(v, mid); };
            GMGear.OnSpoils = (v, one) => { if (spoils) spoils.ShowObjects(v, one); };
        }
        if (Application.isPlaying) GMRankMarkers.Ensure(canvas);
        if (Application.isPlaying) GMUITestShots.Ensure(this);   // round 22: player-side UI screenshots, only with -uishots   // round 18 (Core, brief C): rank icons over special enemies
        if (Application.isPlaying) GMMapShots.Ensure(this);
#if GM_DEBUG
        if (Application.isPlaying) GMPauseAudit.Ensure();
        if (Application.isPlaying) GMDeedsPageAudit.Ensure();
        if (Application.isPlaying) GMRewardDeedsAudit.Ensure();   // A7: -rewardaudit
#endif
        if (wired) return;
        wired = true;
        if (Application.isPlaying) GMMenuDressingArt.Load().RestoreLegacyArt(transform);
        if (battle && battle.socketsCanvas) battle.socketsCanvas.overrideSorting = false;
        if (dim) dimInput = dim.GetComponent<CanvasGroup>() ?? dim.AddComponent<CanvasGroup>();
        if (title) { title.root = this; title.Wire(); }
        if (pause) { pause.root = this; pause.Wire(); }
        if (options) { options.root = this; options.Wire(); }
        if (map) map.Wire();
        if (result) result.Wire();
        if (Application.isPlaying)
        {
            BuildIronCredits();
            Gravemarch.Core.GMAudioButton.Bind(transform);
        }
        if (creditsBack) creditsBack.onClick.AddListener(CloseOverlays);
        ApplyOptions();
    }

    void OnEnable()
    {
        GameEvents.FlowChanged += OnFlow;
        GameEvents.LevelUpOffered += OnLevelUp;
        GameEvents.RunEnded += OnRunEnded;
        GameEvents.Banner += OnBanner;
        GameEvents.DamageNumber += OnDamage;
        if (Gear.ItemsEnabled)
        {
            hookFound = GMGear.Hook("GearFound");
            hookSpoils = GMGear.Hook("SpoilsOffered");
        }
        Apply(GameState.Flow);
    }

    void OnDisable()
    {
        GameEvents.FlowChanged -= OnFlow;
        GameEvents.LevelUpOffered -= OnLevelUp;
        GameEvents.RunEnded -= OnRunEnded;
        GameEvents.Banner -= OnBanner;
        GameEvents.DamageNumber -= OnDamage;
        if (Gear.ItemsEnabled)
        {
            GMGear.Unhook("GearFound", hookFound);
            GMGear.Unhook("SpoilsOffered", hookSpoils);
        }
    }

    void OnFlow(FlowState f) { Apply(f); }
    void OnLevelUp(List<CardView> cards) { if (levelUp) levelUp.Show(cards); }
    void OnRunEnded(RunResult r) { if (result) result.Show(r); }
    void OnBanner(string a, string b) { if (banner) banner.Show(a, b); }
    void OnDamage(Vector3 pos, float amount, bool crit) { if (damageNumbers) damageNumbers.Spawn(pos, amount, crit); }

    void Update()
    {
        if (GameState.Flow != shown) Apply(GameState.Flow);
        if (RegentMapNotice && shown == FlowState.ConquestMap) SetRegentMapNotice(!runesOpen);
        var kb = Keyboard.current;
        // F11 or Alt+Enter switches full screen / window (Unity's own Alt+Enter is off in Player Settings so it doesn't fire twice).
        if (kb != null && (kb.f11Key.wasPressedThisFrame || (kb.enterKey.wasPressedThisFrame && (kb.leftAltKey.isPressed || kb.rightAltKey.isPressed))))
        {
            GMOptionsScreen.ToggleFullscreen();
            if (optionsOpen && options) options.Load();
        }
        if (!handleEscape || HeroTravelCovered) return;
        if (GMDeedsScreen.Busy) return; // the DEEDS page reads its own Esc / Back
        bool escape = kb?.escapeKey.wasPressedThisFrame == true;
        var pad = Gamepad.current;
        bool back = escape || pad?.buttonEast.wasPressedThisFrame == true;
        bool pausePressed = escape || pad?.startButton.wasPressedThisFrame == true;
        if (runesOpen && back)
        {
            CloseOverlays();
            return;
        }
        if (GMSigilChoice.IsOpen)
        {
            if (sigilChoice && back) sigilChoice.KeepFromCancel();
            return;
        }
        if (optionsOpen || creditsOpen)
        {
            if (back && optionsOpen && options && options.StepBack()) return;
            if (back || (GM.I && GM.I.MarchPaused && pausePressed)) CloseOverlays();
            return;
        }
        if (escape && GMDomainLedger.Current)
        {
            if (!map || !map.conquest || !map.conquest.DismissLedgerPin()) GMDomainLedger.Current.Close();
            return;
        }
        // 2026-12-11 owner cleanup: Start and Back open the route pause without taking over modal input.
        if ((shown == FlowState.Battle && pausePressed) ||
            (shown == FlowState.MarchRoute && !runesOpen && (pausePressed || back)))
            GameRequests.Pause?.Invoke();
    }

    public void OpenOptions() { optionsOpen = true; creditsOpen = false; Apply(shown); }
    public void OpenCredits() { creditsOpen = true; optionsOpen = false; Apply(shown); }
    public void CloseOverlays() { optionsOpen = creditsOpen = runesOpen = false; Apply(shown); }

    /// Deeds + Setups A5: the DEEDS page over the title, the Muster Hall or the pause menu ("knight" / "sorcerer").
    /// closed runs after the page shuts (the pause menu uses it to take its focus back).
    public void OpenDeeds(string hero = null, System.Action closed = null)
    {
        if (GMDeedsScreen.IsOpen) return;
        GMDeedsScreen.Open(hero ?? GMDeedsScreen.HeroNow, () =>
        {
            Apply(shown);
            closed?.Invoke();
        });
        Apply(shown);
    }

    public void OpenRunes()
    {
        if (!RuneBook.CanOpen || GMSigilChoice.IsOpen) return;
        if (!runes) runes = GMRunesScreen.Create(this);
        if (skillTip) skillTip.Hide();
        optionsOpen = creditsOpen = false;
        runesOpen = true;
        Apply(GameState.Flow);
    }

    /// Retired inventory entry point for the capture tools.
    public void OpenArmoury(bool readOnly) { }

    public void ApplyOptions()
    {
        if (damageNumbers) damageNumbers.show = GMOptionsScreen.ShowDamageNumbers;
    }

    /// Shows the screens that belong to a flow state. Public so the screenshot harness can drive it.
    public void Apply(FlowState f)
    {
        if (f != shown)
        {
            if (skillTip) skillTip.Hide();
            // overlays only live on the screens that opened them
            if (f is not (FlowState.ConquestMap or FlowState.MarchRoute or FlowState.Paused or FlowState.Result)) runesOpen = false;
            if (!(f == FlowState.Title || f == FlowState.Paused)) optionsOpen = creditsOpen = false;
            if (f != FlowState.Battle && f != FlowState.LevelUp && f != FlowState.Paused)
            {
                if (damageNumbers) damageNumbers.Clear();
                if (banner) banner.Hide();
            }
        }
        shown = f;
        bool overlay = optionsOpen || creditsOpen || runesOpen;
        bool marchPaused = f == FlowState.Paused && GM.I && GM.I.MarchPaused;
        bool inBattle = f == FlowState.Battle || f == FlowState.LevelUp || (f == FlowState.Paused && !marchPaused);
        bool menuBack = f == FlowState.Title;
        Set(menuBackdrop, menuBack);
        Set(titlePlate, f == FlowState.Title);
        Set(heroPlate, false);
        Set(title, f == FlowState.Title && !overlay && !GMDeedsScreen.IsOpen);
        Set(map, f == FlowState.ConquestMap && !runesOpen);
        if (Application.isPlaying) SetRegentMapNotice(f == FlowState.ConquestMap && !overlay);
        Set(battle, inBattle);
        Set(damageNumbers, inBattle);
        if (dimInput) dimInput.blocksRaycasts = f != FlowState.LevelUp || overlay;
        Set(dim, (f == FlowState.LevelUp && !Application.isPlaying) || f == FlowState.Result ||
            (overlay && f != FlowState.Title && f != FlowState.Paused));
        Set(levelUp, f == FlowState.LevelUp);
        if (marchPaused && pause) pause.transform.SetAsLastSibling();
        Set(pause, f == FlowState.Paused && !runesOpen || f == FlowState.MarchRoute && pause && pause.RoadOpen);
        if (pause && f == FlowState.Paused) pause.Suspend(optionsOpen || creditsOpen || GMDeedsScreen.IsOpen);
        Set(result, f == FlowState.Result);
        if (optionsOpen && options) options.transform.SetAsLastSibling();
        Set(options, optionsOpen);
        Set(credits, creditsOpen);
        Set(armoury, false);
        Set(runes, runesOpen);
        if (spoils && (!Gear.ItemsEnabled || f != FlowState.Result)) Set(spoils, false);
        if (pickupNotice && (!Gear.ItemsEnabled || f != FlowState.Battle)) Set(pickupNotice, false);
    }

    static void Set(Component c, bool on) { if (c) Set(c.gameObject, on); }
    static void Set(GameObject go, bool on) { if (go && go.activeSelf != on) go.SetActive(on); }
}
