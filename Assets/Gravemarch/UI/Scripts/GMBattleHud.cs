using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI: the battle HUD. Reads GameState every frame; writes nothing.
[DefaultExecutionOrder(100)] // Read Core's LateUpdate boss publication before the canvas is drawn.
public class GMBattleHud : MonoBehaviour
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
    public GameObject holdBar, roadBar;          // a hold shows a filling bar; a march shows a road with a walker and the site at its end
    public Image roadFill;
    [Header("Round 23: March")]
    public RectTransform[] roadWalls = new RectTransform[0];
    public Image[] roadWallPlates = new Image[0], roadWallIcons = new Image[0];
    public Sprite wallClosed, wallOpen;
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
    public Image sigilIcon;
    public TMP_Text sigilName;
    public Image flaskFill;                      // progress to the next flask charge, drawn inside the flask
    public TMP_Text flaskKey, dodgeKey;          // key labels read from GameInput, so they follow keyboard or gamepad
    public CanvasGroup autoAim;                  // dimmed when auto-aim is off
    public TMP_Text autoAimLabel;
    [Header("Objective feedback")]
    public Image objectivePlate;                 // tinted crimson while an ambush bars the road
    public Image objectiveIcon, objectiveIconPlate;
    public Sprite marchIcon, ambushIcon;
    public RectTransform objectivePulse;         // the plate and icon scale up briefly when the objective changes
    public Image objectiveFlash;                 // a gold or crimson flash across the plate at the same moment
    public RectTransform roadWalker;
    public float roadLength = 600f;
    public GameObject bossBar;
    public Image bossFill;
    public Slider bossSlider;
    public TMP_Text bossPercent;
    public TMP_Text bossName;
    [Header("Round 17: sockets over the level-up and pause screens")]
    public Canvas socketsCanvas;                 // lifted above the dim while paused or levelling up, so the sockets can be hovered
    public GraphicRaycaster socketsRaycaster;    // on only then: in battle the mouse aims and the HUD takes no pointer
    public int liftedSortingOrder = 105;
    public static bool OverlayOpen;              // set by GMUIRoot.Apply: Options or Credits are open
    [Header("Round 17: three-act battles")]
    public RectTransform eventPips, objectiveBarRT, roadRT;
    public Image[] eventPipFills = new Image[0];
    public TMP_Text eventLabel;
    public GameObject shrinePlate;
    public GameObject reapingPlate;                // round 21: the Reaping tally, 5:00 to 6:00
    public TMP_Text reapingLabel, reapingTimeLabel;
    public TMP_Text shrineLabel, shrineTimeLabel;


    [Header("Round 40 goal plate")]
    public RectTransform goalPlate;
    public TMP_Text goalCountLabel;   // Optional trailing count on the goal row
    string shownProvince;
    int shownAct, shownWave, shownLeft = -1;
    string shownKindWord;

    // Core publishes a non-negative remainder for the entire Purge, including the empty field.
    internal static bool PurgeActive => GameState.BattleKind == "Hold" && GameState.FieldLeft >= 0;
    Goal shownGoal = (Goal)(-1);

    internal enum Goal
    {
        Hold, BoneCaptain, EmberCaptain, Captain, Warden, Lord, Regent, Bearer, Court,
        Shrine, Surge, MarchGate, MarchSite, Ambush, Guardians, Wave, NextWave,
        Champion, Vault, Sigil, ChooseSigil, Reaping, HoldGate
    }

    internal static string Heading(string province, int act) =>
        province + " - " + (act >= 3 ? "Act III" : act == 2 ? "Act II" : "Act I");

    internal static string GoalLine(Goal goal, int wave) => goal switch
    {
        Goal.Hold => "Hold the field",
        Goal.BoneCaptain => "Kill the Bone Captain",
        Goal.EmberCaptain => "Kill the Ember Captain",
        Goal.Captain => "Defeat the captain",
        Goal.Warden => "Defeat the Warden",
        Goal.Lord => "Duel the Lord",
        Goal.Regent => "Defeat the Pale Regent",
        Goal.Bearer => "Kill the banner-bearer",
        Goal.Court => "Hold off the court",
        Goal.Shrine => "Slay foes in the shrine",
        Goal.Surge => "Survive the surge",
        Goal.MarchGate => "Reach the next gate",
        Goal.MarchSite => "Reach the site",
        Goal.Ambush => "Break the ambush",
        Goal.Guardians => "Defeat the site guardians",
        Goal.Wave => "Clear wave " + wave,
        Goal.NextWave => "Prepare for wave " + wave,
        Goal.Champion => "Defeat the champion",
        Goal.Vault => "Claim the vault",
        Goal.Sigil => "Take the Lord's Sigil",
        Goal.ChooseSigil => "Choose your Sigil",
        Goal.Reaping => "Reap the field",
        Goal.HoldGate => "Hold the gate",
        _ => throw new System.ArgumentOutOfRangeException(nameof(goal))
    };

    static Goal CurrentGoal(out float progress)
    {
        progress = -1f;  // Only draw progress with a measurable target. Elapsed Hold time is never progress here.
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
        if (order == "CLAIM THE VAULT") return Goal.Vault;
        if (boss.role == "lord" || order == "THE LORD COMES") return Goal.Lord;
        if (boss.role == "regent") return Goal.Regent;
        if (PurgeActive) return Goal.Hold;
        if (GameState.BattleKind == "Arena")
        {
            progress = GameState.Objective01; // waves cleared / waves in the Gauntlet
            if (GameState.ArenaBreak) return Goal.NextWave;
            return order == "SLAY THE CHAMPION" ? Goal.Champion : Goal.Wave;
        }
        if (GameState.BattleKind == "March" && IsAmbush())
        { progress = GameState.Objective01; return Goal.Ambush; }
        if (boss.role == "warden") return Goal.Warden;
        if (GameState.SurgeActive) return Goal.Surge;
        if (boss.role == "captain")
            return boss.name switch { "Bone Captain" => Goal.BoneCaptain, "Ember Captain" => Goal.EmberCaptain, _ => Goal.Captain };
        if (GameState.ShrineActive)
        {
            if (GameState.ShrineNeed > 0) progress = (float)GameState.ShrineKills / GameState.ShrineNeed;
            return Goal.Shrine;
        }
        if (order == "SLAY THE CHAMPION")
        {
            progress = GameState.Objective01;
            return Goal.Champion;
        }
        if (GameState.BattleKind == "March")
        {
            if (order != null && order.StartsWith("BREAK THE GUARDIANS", System.StringComparison.Ordinal)) return Goal.Guardians;
            progress = GameState.Objective01;
            if (GameState.MarchWallsOpen != null && System.Array.IndexOf(GameState.MarchWallsOpen, false) >= 0)
                return Goal.MarchGate;
            return Goal.MarchSite;
        }
        if (GameState.Grounds != null)
            foreach (var ground in GameState.Grounds)
                if (ground != null && ground.main && ground.kind == "gate" && ground.state == "lit") return Goal.HoldGate;
        return GameState.ReapingActive ? Goal.Reaping : Goal.Hold;
    }

    void RefreshGoal()
    {
        int act = Mathf.Clamp(GameState.ActIndex, 1, 3);
        if (shownProvince != GameState.ProvinceName || shownAct != act)
        {
            shownProvince = GameState.ProvinceName;
            shownAct = act;
            provinceLabel.text = Heading(shownProvince, act);
        }
        var goal = CurrentGoal(out float progress);
        int wave = Mathf.Clamp(GameState.ArenaWave + (GameState.ArenaBreak ? 1 : 0), 1, Mathf.Max(1, GameState.ArenaWaves));
        string kindWord = goal == Goal.Hold && PurgeActive ? GameState.KindWord : null;
        if (goal != shownGoal || wave != shownWave || kindWord != shownKindWord)
        {
            shownGoal = goal;
            shownWave = wave;
            shownKindWord = kindWord;
            objectiveLabel.text = kindWord == null ? GoalLine(goal, wave) : kindWord.ToUpperInvariant() + " THE FIELD";
        }
        int left = kindWord == null ? -1 : GameState.FieldLeft;
        if (goalCountLabel && left != shownLeft)
        {
            shownLeft = left;
            goalCountLabel.gameObject.SetActive(left >= 0);
            if (left >= 0) goalCountLabel.text = "Dead left: " + left;
        }
        if (holdBar.activeSelf != (progress >= 0)) holdBar.SetActive(progress >= 0);
        objectiveFill.fillAmount = Mathf.Clamp01(progress);
        bool gates = goal is Goal.MarchGate or Goal.MarchSite or Goal.Ambush;
        bool banners = goal is Goal.Bearer or Goal.Court;
        if (eventPips.gameObject.activeSelf != (gates || banners)) eventPips.gameObject.SetActive(gates || banners);
        if (gates || banners)
        {
            var walls = GameState.MarchWalls01;
            var open = GameState.MarchWallsOpen;
            for (int i = 0; i < eventPipFills.Length; i++)
            {
                var pip = eventPipFills[i];
                bool show = gates ? walls != null && i < walls.Length : i + 1 < GameState.RegentBanners;
                pip.enabled = show;
                if (!show) continue;
                float x = gates ? walls[i] : (i + 1f) / GameState.RegentBanners;
                pip.rectTransform.anchorMin = pip.rectTransform.anchorMax = new Vector2(x, .5f);
                bool passed = gates ? open != null && i < open.Length && open[i] : i < GameState.RegentBannersBroken;
                pip.color = passed ? GMUIStyle.Gold : GMUIStyle.Parchment;
            }
        }
        bool road = goal == Goal.MarchGate || goal == Goal.MarchSite;
        if (roadBar.activeSelf != road) roadBar.SetActive(road);
        RoadSiteArrow(road);
    }

    void LateUpdate() { Refresh(); GMRuleMarkers.DrawGifts(this); }

    string lastObjective;
    float changedAt = -99f;
    static readonly Color PlateCalm = new Color32(0x1C, 0x14, 0x40, 0xF6), PlateDanger = new Color32(0x6A, 0x0A, 0x16, 0xF6);
    static readonly Color Danger = new Color32(0xFF, 0x5A, 0x4A, 255);

    /// The contract has no "ambush" flag, so danger is read from the objective text Core sets ("BREAK THE AMBUSH").
    public static bool IsAmbush() => GameState.ObjectiveText == "BREAK THE AMBUSH";

    void ObjectiveFeedback(bool march)
    {
        bool ambush = IsAmbush();
        if (GameState.ObjectiveText != lastObjective)
        {
            if (lastObjective != null) changedAt = Time.unscaledTime;
            lastObjective = GameState.ObjectiveText;
        }
        if (objectivePlate) objectivePlate.color = ambush ? PlateDanger : PlateCalm;
        if (objectiveLabel) objectiveLabel.color = ambush ? GMUIStyle.Parchment : GMUIStyle.Gold;
        if (objectiveIcon) { objectiveIcon.sprite = ambush ? ambushIcon : marchIcon; }
        if (objectiveIconPlate) objectiveIconPlate.color = Gravemarch.Core.BattleSky.IsHold ? PlateCalm :
            ambush ? Danger : new Color32(0xBE, 0x30, 0x30, 255);
        if (roadFill) roadFill.color = ambush ? Danger : GMUIStyle.Gold;
        SetPulse(Application.isPlaying ? Time.unscaledTime - changedAt : 99f, ambush);
    }

    /// k seconds after the objective changed: a quick swell and a flash that fades over 0.9 s (the harness calls this directly).
    public void SetPulse(float since, bool ambush)
    {
        float k = Mathf.Clamp01(since / 0.9f);
        if (objectivePulse) objectivePulse.localScale = Vector3.one * (1f + 0.14f * Mathf.Sin(Mathf.Clamp01(since / 0.45f) * Mathf.PI));
        if (objectiveFlash)
        {
            var c = ambush ? Danger : GMUIStyle.Gold;
            objectiveFlash.color = new Color(c.r, c.g, c.b, (1f - k) * (ambush ? 0.3f : 0.16f));
        }
    }

    public void Refresh()
    {
        bool lift = (GameState.Flow == FlowState.Paused || GameState.Flow == FlowState.LevelUp) && !OverlayOpen;
        if (socketsCanvas && socketsCanvas.isActiveAndEnabled && socketsCanvas.overrideSorting != lift)
        {
            socketsCanvas.overrideSorting = lift;
            if (lift) socketsCanvas.sortingOrder = liftedSortingOrder;
            else if (GMSkillTip.Instance) GMSkillTip.Instance.Hide();
        }
        bool hover = GameState.Flow == FlowState.LevelUp && !OverlayOpen;
        if (socketsRaycaster && socketsRaycaster.enabled != hover) socketsRaycaster.enabled = hover;
        float hp01 = GameState.HpMax > 0f ? Mathf.Clamp01(GameState.Hp / GameState.HpMax) : 0f;
        if (healthFill) healthFill.fillAmount = hp01;
        if (healthSlider) healthSlider.normalizedValue = hp01;
        if (resourceSlider) resourceSlider.normalizedValue = Mathf.Clamp01(GameState.Resource01);
        if (healthLabel) healthLabel.text = Mathf.CeilToInt(Mathf.Max(0f, GameState.Hp)) + " <size=70%>/ " + Mathf.CeilToInt(GameState.HpMax) + "</size>";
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
        for (int i = 0; i < slots.Length; i++)
            if (slots[i]) slots[i].Set(skills != null && i < skills.Count ? skills[i] : null, "", !autoFire);

        bool sigil = GameState.HasLordSigil;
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
        }
        if (flaskFill) flaskFill.fillAmount = GameState.FlasksMax > 0 && GameState.Flasks >= GameState.FlasksMax ? 1f : Mathf.Clamp01(GameState.FlaskFill01);
        if (flaskKey) flaskKey.text = GameInput.Glyph(Act.Flask);
        if (dodgeKey) dodgeKey.text = GameInput.Glyph(Act.Dodge);
        if (autoAim) autoAim.alpha = GameState.AutoAim ? 1f : 0.45f;
        if (autoAimLabel) autoAimLabel.text = GameState.AutoAim ? "AUTO-AIM ON" : "AUTO-AIM OFF";
        float s01 = Mathf.Clamp01(GameState.LordSigil01);
        bool sReady = sigil && s01 >= 0.999f;
        if (sigilOwned && sigilOwned.activeSelf != sigil) sigilOwned.SetActive(sigil);
        if (sigilLocked && sigilLocked.activeSelf == sigil) sigilLocked.SetActive(!sigil);
        if (sigilKeyPlate && sigilKeyPlate.activeSelf != sigil) sigilKeyPlate.SetActive(sigil);
        if (sigilCooldown) { sigilCooldown.enabled = sigil && !sReady; sigilCooldown.fillAmount = 1f - s01; }
        if (sigilCharge) { sigilCharge.enabled = sigil; sigilCharge.fillAmount = s01; }
        if (sigilReadyGlow) sigilReadyGlow.enabled = sReady;
        // round 31 (lead): with no Sigil yet, the "LORD'S SIGIL / SLAY THE LORD" caption shows only in a battle that has a Lord
        bool caption = sigil || BattleHasLord;
        if (sigilName && sigilName.gameObject.activeSelf != caption) sigilName.gameObject.SetActive(caption);
        if (sigilState && sigilState.gameObject.activeSelf != caption) sigilState.gameObject.SetActive(caption);
        if (sigilState)
        {
            sigilState.text = !sigil ? "SLAY THE LORD" : sReady ? "READY" : Mathf.FloorToInt(s01 * 100f) + "%";
            sigilState.color = sReady ? GMUIStyle.Gold : GMUIStyle.Parchment;
        }

        Pips(flaskPips, GameState.Flasks, GameState.FlasksMax);
        Pips(dodgePips, GameState.DodgeCharges, GameState.DodgeChargesMax);
        if (flaskLabel) flaskLabel.text = GameState.Flasks.ToString();
        if (dodgeLabel) dodgeLabel.text = GameState.DodgeCharges.ToString();

        GMDomainRank.SetAll(ranks, GameState.Ranks);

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
        bool march = GameState.BattleKind == "March";
        bool hold = Gravemarch.Core.BattleSky.IsHold;
        ObjectiveFeedback(march);
        bool showBar = !march && !hold;
        if (holdBar && holdBar.activeSelf != showBar) holdBar.SetActive(showBar);
        if (roadBar && roadBar.activeSelf != march) roadBar.SetActive(march);
        if (march)
        {
            if (roadFill) roadFill.fillAmount = o01;
            if (roadWalker) roadWalker.anchoredPosition = new Vector2(o01 * roadLength, roadWalker.anchoredPosition.y);
            RoadWalls();
        }
        RoadSiteArrow(march);
        // round 23: no clock in a March (spec section 2); the road says how far
        // round 26: no clock in an Arena either (spec section 3); "Wave 7 of 20" stands in its place
        bool arena = GMArena.IsArena, noClock = march || arena || hold;
        if (objectiveTimeLabel) objectiveTimeLabel.text = hold ? "" : march ? Mathf.RoundToInt(o01 * 100f) + "%" : arena ? "Wave " + Mathf.Clamp(GMArena.Break ? GMArena.Wave + 1 : GMArena.Wave, 1, GMArena.Waves) + " of " + GMArena.Waves :   /* round 36 Core A: in the break the plate names the coming wave, as the countdown banner does */ GameState.ObjectiveTimeLeft > 0f ? GMUIStyle.Clock(GameState.ObjectiveTimeLeft) + " left" : "";
        if (timerLabel && timerLabel.gameObject.activeSelf == noClock) timerLabel.gameObject.SetActive(!noClock);
        if (timerIcon && timerIcon.activeSelf == noClock) timerIcon.SetActive(!noClock);
        if (killsLabel) killsLabel.text = GameState.Kills.ToString("N0");
        RefreshEvents(noClock);
        RefreshShrine();
        RefreshReaping();
    }

    /// Round 17: the battle's moments (Captain, Shrine, Warden ...) as pips on the hold bar. Passed ones go dim; the next
    /// one is named under its pip with the time until it ("The Warden in 1:12"). The plate grows a line only when there are events.
    void RefreshEvents(bool march)
    {
        if (eventLabel) { eventLabel.fontSize = 42f; eventLabel.color = GMUIStyle.Parchment; eventLabel.rectTransform.sizeDelta = new Vector2(360f, 44f); }
        var times = GameState.EventTimes; var names = GameState.EventNames;
        int n = !march && times != null ? Mathf.Min(times.Count, eventPipFills.Length) : 0;
        float extra = n > 0 ? 40f : 0f;
        if (objectivePlate) objectivePlate.rectTransform.sizeDelta = new Vector2(objectivePlate.rectTransform.sizeDelta.x, (Gravemarch.Core.BattleSky.IsHold ? 106f : 180f) + extra);
        if (objectiveBarRT) objectiveBarRT.anchoredPosition = new Vector2(objectiveBarRT.anchoredPosition.x, 26f + extra);
        if (roadRT) roadRT.anchoredPosition = new Vector2(roadRT.anchoredPosition.x, 26f + extra);
        if (objectiveTimeLabel) objectiveTimeLabel.rectTransform.anchoredPosition = new Vector2(objectiveTimeLabel.rectTransform.anchoredPosition.x, 20f + extra);
        float duration = GameState.ObjectiveTimeLeft > 0f ? GameState.RunTime + GameState.ObjectiveTimeLeft : 360f;
        if (n > 0) duration = Mathf.Max(duration, times[n - 1]);
        int next = -1;
        for (int i = 0; i < eventPipFills.Length; i++)
        {
            var f = eventPipFills[i]; if (!f) continue;
            var sock = (RectTransform)f.transform.parent;
            bool on = i < n;
            if (sock.gameObject.activeSelf != on) sock.gameObject.SetActive(on);
            if (!on) continue;
            float x = Mathf.Clamp01(times[i] / Mathf.Max(1f, duration));
            sock.anchorMin = sock.anchorMax = new Vector2(x, 1f);
            bool passed = GameState.RunTime >= times[i];
            if (!passed && next < 0) next = i;
            string nm = names != null && i < names.Count ? names[i] : "";
            var c = nm == "Warden" ? Danger : nm == "Shrine" || nm == "Ending" ? GMUIStyle.Gold : GMUIStyle.Parchment;
            f.color = passed ? new Color(c.r, c.g, c.b, 0.3f) : c;
            sock.localScale = Vector3.one * (i == next ? 1.25f : 1f);
        }
        if (eventLabel)
        {
            bool show = next >= 0;
            if (eventLabel.gameObject.activeSelf != show) eventLabel.gameObject.SetActive(show);
            if (show && eventPips && objectiveBarRT)
            {
                string nm = names != null && next < names.Count ? EventWords(names[next]) : "Next";
                eventLabel.text = nm + " in " + GMUIStyle.Clock(times[next] - GameState.RunTime);
                // under its pip, kept inside the plate
                float px = eventPips.offsetMin.x + objectiveBarRT.anchoredPosition.x + eventPips.rect.width * Mathf.Clamp01(times[next] / Mathf.Max(1f, duration));
                float half = eventLabel.rectTransform.sizeDelta.x * 0.5f;
                px = Mathf.Clamp(px, objectiveBarRT.anchoredPosition.x + half - 20f, objectiveBarRT.anchoredPosition.x + objectiveBarRT.sizeDelta.x - half + 60f);
                eventLabel.rectTransform.anchoredPosition = new Vector2(px, 26f);
            }
        }
    }

    /// Core's event names in plain words for the label.
    public static string EventWords(string name)
    {
        switch (name)
        {
            case "Warden": return "The Warden";
            case "Ending": return "The end";
            case "Surge": return "The surge";
            case "Elites": return "Elites";
            case "Archers": return "Archers";
            case "Captain": return "A captain";
            case "Shrine": return "A shrine";
            default: return name;
        }
    }

    public RectTransform roadSiteArrow;          // round 24: the site pointer while the site is off screen (GMObjectiveMarker)

    void RoadSiteArrow(bool march)
    {
        if (!roadSiteArrow) return;
        bool on = march && GameState.HasObjectivePoint && GMObjectiveMarker.SiteOffscreen;
        if (roadSiteArrow.gameObject.activeSelf != on) roadSiteArrow.gameObject.SetActive(on);
        if (!on) return;
        var n = GMObjectiveMarker.SiteDir;
        float pulse = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 4f);
        roadSiteArrow.anchoredPosition = n * (goalPlate ? 20f : 50f) * pulse;
        roadSiteArrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg);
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

    static readonly float[] DefaultWalls = { 0.25f, 0.5f, 0.75f };

    /// The rune walls on the road: GameState.MarchWalls01 (positions 0-1) and MarchWallsOpen (read by name, Core round 23).
    void RoadWalls()
    {
        var pos = GameState.MarchWalls01 != null && GameState.MarchWalls01.Length > 0 ? new System.Collections.Generic.List<float>(GameState.MarchWalls01) : null;
        var open = GameState.MarchWallsOpen != null && GameState.MarchWallsOpen.Length > 0 ? new System.Collections.Generic.List<bool>(GameState.MarchWallsOpen) : null;
        for (int i = 0; i < roadWalls.Length; i++)
        {
            var w = roadWalls[i]; if (!w) continue;
            float p = pos != null && i < pos.Count ? pos[i] : i < DefaultWalls.Length ? DefaultWalls[i] : -1f;
            bool on = p >= 0f && (pos == null || i < pos.Count);
            if (w.gameObject.activeSelf != on) w.gameObject.SetActive(on);
            if (!on) continue;
            w.anchoredPosition = new Vector2(p * roadLength, w.anchoredPosition.y);
            bool isOpen = open != null && i < open.Count ? open[i] : GameState.Objective01 > p + 0.005f;
            if (i < roadWallIcons.Length && roadWallIcons[i]) { roadWallIcons[i].sprite = isOpen ? wallOpen : wallClosed; roadWallIcons[i].color = isOpen ? GMUIStyle.Gold : GMUIStyle.Parchment; }
            if (i < roadWallPlates.Length && roadWallPlates[i]) roadWallPlates[i].color = isOpen ? new Color32(0x4A, 0x36, 0x14, 255) : new Color32(0x3A, 0x2A, 0x1C, 255);
            w.localScale = Vector3.one * (isOpen ? 0.85f : 1f);
        }
    }

    void RefreshReaping()
    {
        bool on = GameState.ReapingActive;
        if (reapingPlate && reapingPlate.activeSelf != on) reapingPlate.SetActive(on);
        if (!on || !reapingPlate) return;   // an older prefab has no plate: never throw
        // under the shrine line when a shrine is open at the same time
        var rt = (RectTransform)reapingPlate.transform;
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, GameState.ShrineActive && !Gravemarch.Core.BattleSky.IsHold ? -675f : -575f);
        if (reapingLabel) reapingLabel.text = "Reaping: " + GameState.ReapingKills.ToString("N0") + " kills";
        if (reapingTimeLabel) reapingTimeLabel.text = GMUIStyle.Clock(GameState.ReapingTimeLeft) + " left";
    }

    void RefreshShrine()
    {
        bool on = GameState.ShrineActive && !Gravemarch.Core.BattleSky.IsHold;
        if (shrinePlate && shrinePlate.activeSelf != on) shrinePlate.SetActive(on);
        if (!on) return;
        if (shrineLabel) shrineLabel.text = "Shrine: " + GameState.ShrineKills + " / " + GameState.ShrineNeed + " kills";
        if (shrineTimeLabel) shrineTimeLabel.text = GMUIStyle.Clock(GameState.ShrineTimeLeft) + " left";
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
