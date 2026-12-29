using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI: the battle HUD. Reads GameState every frame; writes nothing.
[DefaultExecutionOrder(100)] // Read Core's LateUpdate boss publication before the canvas is drawn.
public partial class GMBattleHud : MonoBehaviour
{
    [Header("Hero")]
    public Image healthFill;
    public Image resourceFill, xpFill;
    public Slider healthSlider, resourceSlider;      // Synty flasks are driven by sliders
    public TMP_Text healthLabel, levelLabel, resourceLabel;
    public CanvasGroup lowHealth;

    [Header("Ultimate")]
    public Image ultimateFill;
    public Image ultimateIcon, ultimateReadyGlow;
    public TMP_Text ultimateKey, ultimateState;

    [Header("Skills, flasks, dodge")]
    public GMSkillSlot[] slots = new GMSkillSlot[0];
    public Image[] flaskPips = new Image[0];
    public Image[] dodgePips = new Image[0];
    public TMP_Text flaskLabel, dodgeLabel;

    [Header("Domains")]
    public GMDomainRank[] ranks = new GMDomainRank[0];

    [Header("Battle")]
    public TMP_Text provinceLabel;
    public TMP_Text timerLabel, objectiveLabel, objectiveTimeLabel, killsLabel;
    public Image objectiveFill;
    public GameObject holdBar;
    [SerializeField] GameObject roadBar; // Hidden on HUD prefabs made before arena-only battles.
    [Header("Round 23: March")]
    public GameObject timerIcon;
    /// Round 31: the battle being fought is a Lord province (a Lord's Sigil can be won here). The Pale Keep, Marches,
    /// Arenas, Elite and Treasure provinces have none.
    public static bool BattleHasLord
    {
        get
        {
            var ps = GameState.Provinces; if (ps == null) return false;
            foreach (var p in ps) if (p != null && p.id == GameState.SelectedProvinceId) return p.kind == "Lord";
            return false;
        }
    }
    [Header("Lord's Sigil and auto-fire")]
    public bool autoFire = true;                 // skills fire on their own: no per-skill key labels
    public GameObject sigilOwned, sigilLocked;   // the slot's two faces
    public Image sigilCooldown, sigilReadyGlow, sigilCharge;
    public TMP_Text sigilState;
    public GameObject sigilKeyPlate;
    TMP_Text sigilKeyLabel;
    public Image sigilIcon;
    public TMP_Text sigilName;
    public Image flaskFill;                      // progress to the next flask charge, drawn inside the flask
    public TMP_Text flaskKey, dodgeKey;          // key labels read from GameInput, so they follow keyboard or gamepad
    public CanvasGroup autoAim;                  // dimmed when auto-aim is off
    public TMP_Text autoAimLabel;
    TMP_Text autoAimKey;
    bool keyLabelsFitted;
    [Header("Objective feedback")]
    public Image objectivePlate;
    public Image objectiveIcon, objectiveIconPlate;
    public Sprite marchIcon; // Icon assigned by older HUD prefabs.
    public RectTransform objectivePulse;         // the plate and icon scale up briefly when the objective changes
    public Image objectiveFlash;                 // a gold or crimson flash across the plate at the same moment
    public GameObject bossBar;
    public Image bossFill;
    public Slider bossSlider;
    public TMP_Text bossPercent;
    public TMP_Text bossName;
    [Header("War Belt sockets")]
    public Canvas socketsCanvas;
    public GraphicRaycaster socketsRaycaster;    // on only then: in battle the mouse aims and the HUD takes no pointer
    [HideInInspector] public int liftedSortingOrder = 105; // Serialized by existing HUD prefabs and players.
    [Header("Round 17: three-act battles")]
    public RectTransform eventPips, objectiveBarRT;
    public Image[] eventPipFills = new Image[0];
    public TMP_Text eventLabel;
    public GameObject shrinePlate;
    public GameObject reapingPlate;                // round 21: the Reaping tally, 5:00 to 6:00


    [Header("Round 40 goal plate")]
    public RectTransform goalPlate;
    public TMP_Text goalCountLabel;   // Optional trailing count on the goal row
    string shownProvince;
    bool shownStorm;
    int shownAct, shownWave;
    string shownCount;
    Goal shownGoal = (Goal)(-1);

    internal enum Goal
    {
        Lord, Regent, Bearer, Court, Wave, NextWave, Champion, Sigil, ChooseSigil, Named
    }

    internal static string Heading(string province, int act) =>
        province + " - " + (act >= 3 ? "Act III" : act == 2 ? "Act II" : "Act I");

    internal static string GoalLine(Goal goal, int wave) => goal switch
    {
        Goal.Lord => "Duel the Lord",
        Goal.Sigil => "Take the Lord's Sigil",
        Goal.ChooseSigil => "Choose your Sigil",
        Goal.Wave => "Clear wave " + wave,
        Goal.Court => "Hold off the court",
        Goal.Regent => "Defeat the Pale Regent",
        Goal.Bearer => "Kill the banner-bearer",
        Goal.NextWave => "Prepare for wave " + wave,
        Goal.Champion => "Defeat the champion",
        Goal.Named => "Defeat " + Battle.I.Named.kind.name,
        _ => throw new System.ArgumentOutOfRangeException(nameof(goal))
    };

    static Goal CurrentGoal(out float progress)
    {
        progress = -1f;
        string order = GameState.ObjectiveText;
        var boss = GameState.HudBoss;
        if (order == "CHOOSE YOUR SIGIL") return Goal.ChooseSigil;
        if (order == "THE LORD IS FALLEN") return Goal.Sigil;
        if (GameState.RegentBanners > 0)
        {
            if (order == "SLAY THE PALE REGENT" ||
                (!Gravemarch.Core.MarchRun.Active && GameState.RegentBannersBroken >= GameState.RegentBanners))
                return Goal.Regent;
            progress = GameState.RegentBannersBroken / (float)GameState.RegentBanners;
            return GameState.BearerAlive ? Goal.Bearer : Goal.Court;
        }
        if (MarchRun.Active && Battle.I && !Battle.I.lordDuel && Battle.I.Named) return Goal.Named;
        if (boss.role == "lord" || order == "THE LORD COMES") return Goal.Lord;
        if (boss.role == "regent") return Goal.Regent;
        progress = GameState.Objective01;
        if (GameState.ArenaBreak) return Goal.NextWave;
        return order == "SLAY THE CHAMPION" ? Goal.Champion : Goal.Wave;
    }

    void RefreshGoal()
    {
        int act = Mathf.Clamp(GameState.ActIndex, 1, 3);
        bool storm = MarchRun.Active && GM.I && GM.I.campaign?.Tier == 2;
        if (shownProvince != GameState.ProvinceName || shownAct != act || shownStorm != storm)
        {
            shownProvince = GameState.ProvinceName;
            shownAct = act;
            shownStorm = storm;
            provinceLabel.text = Heading(shownProvince, act) + (storm ? " · Storm" : "");
        }
        var goal = CurrentGoal(out float progress);
        int wave = Mathf.Clamp(GameState.ArenaWave + (GameState.ArenaBreak ? 1 : 0), 1, Mathf.Max(1, GameState.ArenaWaves));
        if (goal != shownGoal || wave != shownWave)
        {
            shownGoal = goal;
            shownWave = wave;
            objectiveLabel.text = GoalLine(goal, wave);
        }
        var battle = Gravemarch.Core.Battle.I;
        int target = Gravemarch.Core.MarchRun.Active && battle ? battle.MarchKillTarget : 0;
        string count = target > 0 ? $"Kills: {battle.MarchWaveKills} / {target}" : null;
        if (goalCountLabel && (count != shownCount || goalCountLabel.gameObject.activeSelf != (count != null)))
        {
            shownCount = count;
            goalCountLabel.gameObject.SetActive(count != null);
            if (count != null) goalCountLabel.text = count;
            if (ironHud && objectiveLabel)
                objectiveLabel.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, count != null ? 402 : 680);
        }
        if (holdBar.activeSelf != (progress >= 0)) holdBar.SetActive(progress >= 0);
        objectiveFill.fillAmount = Mathf.Clamp01(progress);
        bool banners = goal is Goal.Bearer or Goal.Court;
        if (eventPips.gameObject.activeSelf != banners) eventPips.gameObject.SetActive(banners);
        if (banners)
        {
            for (int i = 0; i < eventPipFills.Length; i++)
            {
                var pip = eventPipFills[i];
                bool show = i + 1 < GameState.RegentBanners;
                pip.enabled = show;
                if (!show) continue;
                float x = (i + 1f) / GameState.RegentBanners;
                pip.rectTransform.anchorMin = pip.rectTransform.anchorMax = new Vector2(x, .5f);
                pip.color = i < GameState.RegentBannersBroken ? GMUIStyle.Gold : GMUIStyle.Parchment;
            }
        }
        if (roadBar && roadBar.activeSelf) roadBar.SetActive(false);
    }

    void LateUpdate() => Refresh();

    string lastObjective;
    float changedAt = -99f;
    static readonly Color PlateCalm = GMMenuStyle.Iron;

    void ObjectiveFeedback()
    {
        if (GameState.ObjectiveText != lastObjective)
        {
            if (lastObjective != null) changedAt = Time.unscaledTime;
            lastObjective = GameState.ObjectiveText;
        }
        if (objectivePlate) objectivePlate.color = PlateCalm;
        if (objectiveLabel) objectiveLabel.color = GMMenuStyle.Parchment;
        if (objectiveIcon) objectiveIcon.sprite = marchIcon;
        if (objectiveIconPlate) objectiveIconPlate.color = PlateCalm;
        SetPulse(Application.isPlaying ? Time.unscaledTime - changedAt : 99f);
    }

    /// k seconds after the objective changed: a quick swell and a flash that fades over 0.9 s (the harness calls this directly).
    void SetPulse(float since)
    {
        float k = Mathf.Clamp01(since / 0.9f);
        if (objectivePulse) objectivePulse.localScale = Vector3.one * (1f + 0.14f * Mathf.Sin(Mathf.Clamp01(since / 0.45f) * Mathf.PI));
        if (objectiveFlash)
        {
            var c = GMMenuStyle.Gold;
            objectiveFlash.color = new Color(c.r, c.g, c.b, (1f - k) * .16f);
        }
    }

    public void Refresh()
    {
        bool hover = GameState.Flow == FlowState.LevelUp && !GMSigilChoice.IsOpen;
        if (socketsRaycaster && socketsRaycaster.enabled != hover) socketsRaycaster.enabled = hover;
        float hp01 = GameState.HpMax > 0f ? Mathf.Clamp01(GameState.Hp / GameState.HpMax) : 0f;
        if (healthFill) healthFill.fillAmount = hp01;
        if (healthSlider) healthSlider.normalizedValue = hp01;
        if (resourceSlider) resourceSlider.normalizedValue = Mathf.Clamp01(GameState.Resource01);
        if (healthLabel) healthLabel.text = GMBattleNumber.Format(Mathf.CeilToInt(Mathf.Max(0f, GameState.Hp)))
            + " <size=70%>/ " + GMBattleNumber.Format(Mathf.CeilToInt(GameState.HpMax)) + "</size>";
        if (resourceFill) resourceFill.fillAmount = Mathf.Clamp01(GameState.Resource01);
        if (resourceLabel) resourceLabel.text = Mathf.RoundToInt(Mathf.Clamp01(GameState.Resource01) * 100f) + "%";
        if (xpFill) xpFill.fillAmount = Mathf.Clamp01(GameState.Xp01);
        if (levelLabel) levelLabel.text = "Level " + GameState.Level;
        if (lowHealth) lowHealth.alpha = hp01 < 0.3f && GameState.HpMax > 0f ? Mathf.Lerp(0.6f, 0.15f, hp01 / 0.3f) : 0f;

        var ult = GameState.Ultimate;
        float u = Mathf.Clamp01(GameState.Ultimate01);
        bool ready = u >= 0.999f;
        if (ultimateFill) ultimateFill.fillAmount = u;
        if (ultimateReadyGlow) ultimateReadyGlow.enabled = ready;
        if (ultimateIcon)
        {
            bool has = ult != null;
            ultimateIcon.enabled = has;
            if (has)
            {
                bool own = ult.icon != null;
                ultimateIcon.sprite = own ? ult.icon : GMUIStyle.DomainIcon(ult.domain);
                var c = own ? Color.white : GMUIStyle.DomainColor(ult.domain);
                ultimateIcon.color = ready ? c : new Color(c.r * 0.55f, c.g * 0.55f, c.b * 0.55f, 1f);
            }
        }
        if (ultimateKey) ultimateKey.text = ult != null && !string.IsNullOrEmpty(ult.key) ? ult.key : "";
        if (ultimateState)
        {
            ultimateState.text = ready ? "READY" : Mathf.FloorToInt(u * 100f) + "%";
            ultimateState.color = ready ? GMUIStyle.Gold : GMUIStyle.Parchment;
        }

        var skills = GameState.Skills;
        int open = Gravemarch.Core.Build.Slots;   // A8: the Lone Hand's bar shows three sockets; the others are hidden
        for (int i = 0; i < slots.Length; i++)
        {
            if (!slots[i]) continue;
            bool shown = i < open;
            if (slots[i].gameObject.activeSelf != shown) slots[i].gameObject.SetActive(shown);
            if (shown) slots[i].Set(skills != null && i < skills.Count ? skills[i] : null, "", !autoFire);
        }

        bool sigil = GameState.HasLordSigil;
        bool redPact = sigil && RuneBook.Has(RuneHooks.RedPact);
        bool pactReady = redPact && Hero.I && Hero.I.SigilReady;
        bool lowLife = redPact && Hero.I && !RuneHooks.CanAffordPact(Hero.I);
        SigilView carried = null;
        if (GameState.Sigils != null)
            foreach (var sv in GameState.Sigils) if (sv != null && sv.id == GameState.CarriedSigilId) { carried = sv; break; }
        if (sigilName) sigilName.text = sigil && carried != null && !string.IsNullOrEmpty(carried.name) ? carried.name.ToUpperInvariant() : "LORD\u2019S SIGIL";
        if (sigilIcon)
        {
            var dom = carried != null ? carried.domain : Domain.Bone;
            bool ownIcon = carried != null && carried.icon != null;
            sigilIcon.sprite = ownIcon ? carried.icon : GMUIStyle.DomainIcon(dom);
            sigilIcon.color = ownIcon ? Color.white : GMUIStyle.DomainColor(dom);
            if (lowLife) sigilIcon.color *= new Color(.55f, .55f, .55f, .6f);
        }
        RefreshFlaskShown();   // A8: the Penitent has no flask: the flask, its charges and its key are hidden
        if (flaskFill) flaskFill.fillAmount = GameState.FlasksMax > 0 && GameState.Flasks >= GameState.FlasksMax ? 1f : Mathf.Clamp01(GameState.FlaskFill01);
        if (!keyLabelsFitted)
        {
            keyLabelsFitted = true;
            if (autoAim)
                foreach (var text in autoAim.GetComponentsInChildren<TMP_Text>(true)) if (text != autoAimLabel) autoAimKey = text;
            if (sigilKeyPlate && !sigilKeyLabel) sigilKeyLabel = sigilKeyPlate.GetComponentInChildren<TMP_Text>(true);
            foreach (var key in new[] { flaskKey, dodgeKey, sigilKeyLabel, autoAimKey })
                if (key) { key.textWrappingMode = TextWrappingModes.NoWrap; key.overflowMode = TextOverflowModes.Overflow; }
        }
        if (flaskKey) flaskKey.text = GameInput.Glyph(Act.Flask);
        if (dodgeKey) dodgeKey.text = GameInput.Glyph(Act.Dodge);
        if (autoAimKey) autoAimKey.text = KeyBinds.ShortName(Bind.AutoAim);
        if (autoAim) autoAim.alpha = GameState.AutoAim ? 1f : 0.45f;
        if (autoAimLabel) autoAimLabel.text = GameState.AutoAim ? "AUTO-AIM ON" : "AUTO-AIM OFF";
        float s01 = redPact ? (pactReady ? 1f : 0f) : Mathf.Clamp01(GameState.LordSigil01);
        bool sReady = redPact ? pactReady : sigil && s01 >= 0.999f;
        if (sigilOwned && sigilOwned.activeSelf != sigil) sigilOwned.SetActive(sigil);
        if (sigilLocked && sigilLocked.activeSelf == sigil) sigilLocked.SetActive(!sigil);
        if (sigilCooldown) { sigilCooldown.enabled = sigil && !redPact && !sReady; sigilCooldown.fillAmount = 1f - s01; }
        if (sigilCharge) { sigilCharge.enabled = sigil; sigilCharge.fillAmount = s01; }
        if (sigilReadyGlow) sigilReadyGlow.enabled = sReady;
        // round 31 (lead): with no Sigil yet, the "LORD'S SIGIL / SLAY THE LORD" caption shows only in a battle that has a Lord
        bool caption = sigil || BattleHasLord;
        bool showKey = caption;
#if GM_SANDBOX
        showKey &= !SandboxArena.Current;
#endif
        if (sigilKeyPlate)
        {
            if (sigilKeyPlate.activeSelf != showKey) sigilKeyPlate.SetActive(showKey);
            if (showKey)
            {
                if (!sigilKeyLabel) sigilKeyLabel = sigilKeyPlate.GetComponentInChildren<TMP_Text>(true);
                string binding = Hero.Manual ? "T" : KeyBinds.ShortName(Bind.Sigil) + " / RMB";
                if (sigilKeyLabel && sigilKeyLabel.text != binding) sigilKeyLabel.text = binding;
            }
        }
        if (sigilName && sigilName.gameObject.activeSelf != caption) sigilName.gameObject.SetActive(caption);
        if (sigilState && sigilState.gameObject.activeSelf != caption) sigilState.gameObject.SetActive(caption);
        if (sigilState)
        {
            sigilState.text = !sigil ? "SLAY THE LORD" : sReady ? "READY" : lowLife ? "LOW LIFE" : Mathf.FloorToInt(s01 * 100f) + "%";
            sigilState.color = sReady ? GMUIStyle.Gold : GMUIStyle.Parchment;
        }

        Pips(flaskPips, GameState.Flasks, GameState.FlasksMax);
        Pips(dodgePips, GameState.DodgeCharges, GameState.DodgeChargesMax);
        if (flaskLabel) flaskLabel.text = GameState.Flasks.ToString();
        if (dodgeLabel) dodgeLabel.text = GameState.DodgeCharges.ToString();

        GMDomainRank.SetAll(ranks, GameState.Ranks);
        RefreshBones();   // Deeds + Setups A4: the Bone setups' bones held (GMBattleHud.Bones.cs)

        if (goalPlate) RefreshGoal();
        else RefreshLegacyPlate();   // previously generated HUDs and their editor harnesses
        RefreshArena(GMArena.IsArena);
        RefreshWagers(GMArena.IsArena);
        RefreshRegent();

        var boss = GameState.HudBoss;
        bool showBoss = boss.role != null;
        if (bossBar && bossBar.activeSelf != showBoss) bossBar.SetActive(showBoss);
        if (!showBoss) return;
        if (bossFill) bossFill.fillAmount = boss.hp01;
        if (bossSlider) bossSlider.normalizedValue = boss.hp01;
        if (bossPercent && bossPercent.isActiveAndEnabled) bossPercent.text = Mathf.CeilToInt(boss.hp01 * 100f) + "%";
        if (bossName) bossName.text = boss.name;
    }

    void RefreshLegacyPlate()
    {
        if (provinceLabel) provinceLabel.text = GameState.ProvinceName ?? "";
        if (timerLabel) timerLabel.text = GMUIStyle.Clock(GameState.RunTime);
        if (objectiveLabel) objectiveLabel.text = GameState.ObjectiveText ?? "";
        float o01 = Mathf.Clamp01(GameState.Objective01);
        if (objectiveFill) objectiveFill.fillAmount = o01;
        ObjectiveFeedback();
        if (holdBar && !holdBar.activeSelf) holdBar.SetActive(true);
        if (roadBar && roadBar.activeSelf) roadBar.SetActive(false);
        bool arena = GMArena.IsArena;
        if (objectiveTimeLabel) objectiveTimeLabel.text = arena
            ? "Wave " + Mathf.Clamp(GMArena.Break ? GMArena.Wave + 1 : GMArena.Wave, 1, GMArena.Waves) + " of " + GMArena.Waves
            : GameState.ObjectiveTimeLeft > 0f ? GMUIStyle.Clock(GameState.ObjectiveTimeLeft) + " left" : "";
        if (timerLabel && timerLabel.gameObject.activeSelf == arena) timerLabel.gameObject.SetActive(!arena);
        if (timerIcon && timerIcon.activeSelf == arena) timerIcon.SetActive(!arena);
        if (killsLabel) killsLabel.text = GameState.Kills.ToString("N0");
        if (objectivePlate) objectivePlate.rectTransform.sizeDelta = new Vector2(objectivePlate.rectTransform.sizeDelta.x, 180f);
        if (objectiveBarRT) objectiveBarRT.anchoredPosition = new Vector2(objectiveBarRT.anchoredPosition.x, 26f);
        if (objectiveTimeLabel) objectiveTimeLabel.rectTransform.anchoredPosition = new Vector2(objectiveTimeLabel.rectTransform.anchoredPosition.x, 20f);
        foreach (var pip in eventPipFills) if (pip) pip.transform.parent.gameObject.SetActive(false);
        if (eventLabel) eventLabel.gameObject.SetActive(false);
        if (shrinePlate) shrinePlate.SetActive(false);
        if (reapingPlate) reapingPlate.SetActive(false);
    }

    [Header("Round 26: the Arena's active wagers (GMArena.Wagers)")]
    public GameObject wagerRow; public GameObject[] wagerSlots = new GameObject[0]; public TMP_Text[] wagerLabels = new TMP_Text[0]; public Image[] wagerMarks = new Image[0];

    /// A curse's short name, from its text: the same names as its Wager card (Core A's CurseName).
    public static string WagerShort(string text)
    {
        string t = (text ?? "").ToLowerInvariant();
        if (t.Contains("move faster")) return "Swift Foes";
        if (t.Contains("hit harder")) return "Heavy Blows";
        if (t.Contains("heal half")) return "Bitter Wounds";
        if (t.Contains("more elite")) return "Another Elite";
        if (t.Contains("two cards")) return "Thin Hands";
        return text ?? "";
    }

    void RefreshWagers(bool arena)
    {
        var w = arena ? GMArena.Wagers : null;
        int n = w != null ? Mathf.Min(w.Count, wagerSlots.Length) : 0;
        if (wagerRow && wagerRow.activeSelf != (n > 0)) wagerRow.SetActive(n > 0);
        for (int i = 0; i < wagerSlots.Length; i++)
        {
            if (!wagerSlots[i]) continue;
            bool on = i < n;
            if (wagerSlots[i].activeSelf != on) wagerSlots[i].SetActive(on);
            if (on && i < wagerLabels.Length && wagerLabels[i]) wagerLabels[i].text = WagerShort(w[i]);
            if (on && i < wagerMarks.Length && wagerMarks[i])
            {
                var sp = Gravemarch.FX.GMFxArena.Mark(w[i]);   // VFX's mark for this curse
                if (wagerMarks[i].sprite != sp) wagerMarks[i].sprite = sp;
                wagerMarks[i].enabled = sp;
            }
        }
    }

    /// Round 27: the Pale Regent's battle. While banners stand, the objective plate's second row counts them:
    /// "Banners broken: 1 of 3" (spec r27 section 3). Gone once the last falls (the objective then says SLAY THE PALE REGENT).
    [Header("Round 30: the Hexed status")]
    public GameObject hexedPlate; public TMP_Text hexedLeft;

    void RefreshRegent()
    {
        // the Hexed status (any battle; the Regent's Witchmark today)
        bool hexed = GMArena.Hexed;
        if (hexedPlate && hexedPlate.activeSelf != hexed) hexedPlate.SetActive(hexed);
        if (hexed && hexedLeft) hexedLeft.text = Mathf.CeilToInt(Mathf.Max(0f, GMArena.HexedLeft)) + " s";

        if (goalPlate) return;

        // round 30 (r30 section 1): "Banners: 1 of 3" by the bar; "Banner-bearer coming: 0:08" under it while one is on his way
        int total = GMArena.RegentBanners, broken = Mathf.Clamp(GMArena.RegentBannersBroken, 0, Mathf.Max(0, total));
        if (total <= 0 || broken >= total || !eventLabel) return;
        if (objectiveTimeLabel) objectiveTimeLabel.text = "Banners: " + broken + " of " + total;
        float next = GMArena.NextBearerIn;
        bool coming = next > 0.05f;
        float extra = coming ? 60f : 0f;   // the row holds 56-unit text (28 px at 1080p; the canvas is 2160 tall)
        if (objectivePlate) objectivePlate.rectTransform.sizeDelta = new Vector2(objectivePlate.rectTransform.sizeDelta.x, 180f + extra);
        if (objectiveBarRT) objectiveBarRT.anchoredPosition = new Vector2(objectiveBarRT.anchoredPosition.x, 26f + extra);
        if (objectiveTimeLabel) objectiveTimeLabel.rectTransform.anchoredPosition = new Vector2(objectiveTimeLabel.rectTransform.anchoredPosition.x, 20f + extra);
        if (eventLabel.gameObject.activeSelf != coming) eventLabel.gameObject.SetActive(coming);
        if (!coming) return;
        eventLabel.text = "Banner-bearer coming: " + GMUIStyle.Clock(next);
        eventLabel.fontSize = 56f; eventLabel.color = GMUIStyle.Gold;   // the waiting part's one line: read at a glance (about 28 px at 1080p)
        eventLabel.rectTransform.sizeDelta = new Vector2(900f, 64f);
        eventLabel.rectTransform.anchoredPosition = new Vector2(110f + 450f, 38f);
    }

    // round 36 (owner note 6): the plate tracks waves cleared. The shared banner counts down to the incoming wave.
    void RefreshArena(bool arena)
    {
        var banner = GMUIRoot.Instance ? GMUIRoot.Instance.banner : null;
        if (!arena) { if (banner) banner.EndCountdown(); return; }
        int wave = GMArena.Wave, waves = GMArena.Waves;
        bool brk = GMArena.Break;
        int plateWave = Mathf.Max(1, wave);
        if (!goalPlate && objectiveFill) objectiveFill.fillAmount = Mathf.Clamp01((brk ? plateWave : plateWave - 1) / (float)waves);
        if (!banner) return;
        float left = GMArena.BreakLeft;
        if (!brk || wave >= waves || left <= 0.05f || GMArena.QueuedPicks > 0) banner.EndCountdown();
        else if (GameState.Flow == FlowState.Battle)
            banner.ShowCountdown(Mathf.Max(1, Mathf.CeilToInt(left)), wave + 1, waves);   // 5, 4, 3, 2, 1 like a clock (dispatcher)
    }

    static void Pips(Image[] pips, int have, int max)
    {
        for (int i = 0; i < pips.Length; i++)
        {
            if (!pips[i]) continue;
            bool exists = i < max;
            // each pip image sits inside its own socket object; the socket is what appears or disappears
            var socket = pips[i].transform.parent.gameObject;
            if (socket.activeSelf != exists) socket.SetActive(exists);
            var c = pips[i].color;
            c.a = i < have ? 1f : 0.12f;
            pips[i].color = c;
        }
    }
}
