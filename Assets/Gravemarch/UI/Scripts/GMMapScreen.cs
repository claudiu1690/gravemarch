using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// Gravemarch UI: the overlay on the conquest map (the 3D map itself belongs to World).
/// Province tags, the province panel (kind, lord, the Domain points it pays, Attack), the Domain points the player
/// has and what they give, provinces held, and the Sigil carried into the next battle.
public class GMMapScreen : MonoBehaviour
{
    [Header("Province panel")]
    public GameObject provincePanel;
    // The panel docks on the side of the screen away from the selected province. Docked left it takes the place of the
    // Domain points column (which hides while it is there); docked right it sits at the top-right corner.
    public Vector2 dockLeft = new Vector2(-1560f, -314f), dockRight = new Vector2(1560f, -40f);
    public GameObject pointsColumn;
    public Image[] dangerPips = new Image[0];
    public TMP_Text dangerLabel;

    [Header("Opening hand (abilities to start the battle with)")]
    public GameObject handBlock;
    public TMP_Text handCaption, handNames;
    public GMHandOption[] handOptions = new GMHandOption[0];
    public float blocksTopY = -740f, handHeaderHeight = 54f, handRowHeight = 84f, handFooterHeight = 84f, attackAreaHeight = 190f;
    public GameObject[] rewardChips = new GameObject[2];
    public Image[] rewardIcons = new Image[2];
    public TMP_Text[] rewardLabels = new TMP_Text[2];
    public GameObject noSelection;
    public TMP_Text provinceName, stateLabel, kindLabel, lordLabel, factionLabel, paysLabel, hintLabel;
    TMP_Text bonusPreview;
    Button domainBonuses;
    float previewHeight;
    float BlocksTop => blocksTopY - previewHeight;
    public GameObject lordRow;
    public Image stateRibbon, kindIcon;
    public Button attack;
    public TMP_Text attackLabel;
    public Image[] attackPlates = new Image[0];

    [Header("Sigil to carry (shown when one is owned; arrows when two or more are)")]
    public GameObject sigilBlock;
    public Image sigilIcon;
    public TMP_Text sigilName, sigilEffect, sigilCount;
    public Button sigilPrev, sigilNext;

    [Header("Round 19: loot and the Armoury")]
    [Header("Round 27: Domains for this battle (GameState.BattleDomainPool / BattleDomains)")]
    public GameObject domainBlock;
    public Button[] domainChips = new Button[0];
    public Image[] domainChipPlates = new Image[0], domainChipIcons = new Image[0], domainChipTicks = new Image[0];
    public TMP_Text[] domainChipLabels = new TMP_Text[0];
    public float domainRowHeight = 72f, domainHeaderHeight = 56f, domainFooterHeight = 52f;
    [Header("Round 31: the Domain row is a plain toggle (owner note 15)")]
    public TMP_Text domainCaption, domainHint, domainWarn;
    public float domainWarnHeight = 44f, domainWarnSeconds = 4f;
    public const string AtMostLine = "Three Domains at most. Switch one off first.";
    public const string NoneOnLine = "Switch on at least one Domain to attack.";
    float domainWarnUntil = -1f;
    /// Round 31: true while the row is up with no Domain on (Attack waits for one).
    public static bool NoDomainOn => GameState.BattleDomainPool != null && GameState.BattleDomainPool.Count >= 4 && (GameState.BattleDomains == null || GameState.BattleDomains.Count == 0);
    public static string LastDomainClick = "";
    /// Round 31: Holds are fought as The Rounds unless the game runs with -norounds (spec r31_rounds_spec).
    static bool RoundsHold => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-rounds") >= 0 && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-norounds") < 0 && GMGrounds.RoundsBuilt;   // round 33: The Rounds is off unless -rounds (test)
    readonly System.Collections.Generic.List<Domain> chipDomain = new();
    public GameObject lootBlock;
    public TMP_Text lootText;
    public Button armouryButton;
    System.Collections.Generic.List<string> currentLoot = new System.Collections.Generic.List<string>();

    [Header("Realm")]
    public TMP_Text heldLabel;
    public TMP_Text heroName, heroLevel;
    public GMDomainRank[] points = new GMDomainRank[0];

    [Header("Tags over the map")]
    public RectTransform tagArea;
    public GMProvinceTag[] tags = new GMProvinceTag[0];

    Camera cam;
    string attackId;
    bool wired;
    RectTransform defeatShade;
    bool defeatLayoutDirty;
    internal Button DefeatClose { get; private set; }
    internal TMP_Text DefeatMessage { get; private set; }
    internal TMP_Text DefeatTitle { get; private set; }

    internal const float EndingSlideSeconds=.44f;
    readonly System.Collections.Generic.List<(RectTransform panel, Vector2 rest, Vector2 offset)> endingPanels=new();
    CanvasGroup tagFade;
    float tagAlpha;
    bool sliding;
    internal bool EndingSlideActive => sliding;

    internal void BeginEndingSlide()
    {
        Refresh();
        Canvas.ForceUpdateCanvases();
        var root=conquest ? conquest.PanelLayer : (RectTransform)transform;
        var visibleTags=conquest ? conquest.TagLayer : tagArea;
        var screen=root.rect;
        var corners=new Vector3[4];
        foreach (Transform child in root)
        {
            if (!(child is RectTransform panel) || panel==visibleTags || !panel.gameObject.activeSelf) continue;
            panel.GetWorldCorners(corners);
            Vector2 lo=root.InverseTransformPoint(corners[0]), hi=root.InverseTransformPoint(corners[2]);
            float left=hi.x-screen.xMin, right=screen.xMax-lo.x;
            float bottom=hi.y-screen.yMin, top=screen.yMax-lo.y;
            float closest=Mathf.Min(Mathf.Min(left,right),Mathf.Min(top,bottom));
            Vector2 offset=closest==left ? Vector2.left*(left+8f) : closest==right ? Vector2.right*(right+8f) :
                closest==top ? Vector2.up*(top+8f) : Vector2.down*(bottom+8f);
            endingPanels.Add((panel,panel.anchoredPosition,offset));
        }
        if (visibleTags)
        {
            tagFade=visibleTags.GetComponent<CanvasGroup>() ?? visibleTags.gameObject.AddComponent<CanvasGroup>();
            tagAlpha=tagFade.alpha;
        }
        sliding=true;
        PositionEndingSlide(0);
    }

    internal void PositionEndingSlide(float seconds)
    {
        float left=1f-Mathf.Clamp01(seconds/EndingSlideSeconds);
        float offset=left*left*left;
        foreach (var p in endingPanels) p.panel.anchoredPosition=p.rest+p.offset*offset;
        if (tagFade) tagFade.alpha=tagAlpha*(1f-left*left);
    }

    internal void EndEndingSlide()
    {
        if (!sliding) return;
        PositionEndingSlide(EndingSlideSeconds);
        endingPanels.Clear();
        sliding=false;
    }

    void OnDisable()
    {
        EndEndingSlide();
        if (defeatShade) Destroy(defeatShade.gameObject);
        defeatShade = null;
        DefeatClose = null;
        DefeatTitle = DefeatMessage = null;
    }

    public void Wire()
    {
        if (wired) return;
        wired = true;
        if (attack) attack.onClick.AddListener(() => { if (!string.IsNullOrEmpty(attackId)) GameRequests.AttackProvince?.Invoke(attackId); });
        if (sigilPrev) sigilPrev.onClick.AddListener(() => StepSigil(-1));
        if (sigilNext) sigilNext.onClick.AddListener(() => StepSigil(1));
        if (armouryButton) armouryButton.onClick.AddListener(() => { if (GMUIRoot.Instance) GMUIRoot.Instance.OpenArmoury(false); });
    }

    void OnEnable() { Wire(); ShowPendingDefeat(); }
    internal GMConquestUI conquest;
    void Update()
    {
        if (sliding || GMDomainLedger.Current) return;
        Refresh();
        if (defeatShade) return;
        // G opens the Armoury from the map (gear changes only here, between battles)
        var kb = Keyboard.current;
        if (kb != null && kb.gKey.wasPressedThisFrame && GMUIRoot.Instance && GameState.Flow == FlowState.ConquestMap) GMUIRoot.Instance.OpenArmoury(false);
    }

    static int CarriedIndex()
    {
        var list = GameState.Sigils;
        if (list == null) return -1;
        for (int i = 0; i < list.Count; i++) if (list[i] != null && list[i].id == GameState.CarriedSigilId) return i;
        return list.Count > 0 ? 0 : -1;
    }


    /// Click on an ability: picked ones are dropped; new ones are added, replacing the oldest pick when the hand is full.
    public void ToggleHand(string id)
    {
        var picks = new System.Collections.Generic.List<string>(GameState.HandPicks ?? new System.Collections.Generic.List<string>());
        int size = Mathf.Max(1, GameState.HandSize);
        if (picks.Contains(id)) picks.Remove(id);
        else
        {
            while (picks.Count >= size) picks.RemoveAt(0);
            picks.Add(id);
        }
        GameRequests.ChooseHand?.Invoke(picks);
    }

    /// Lays out the starting-skill list, then stacks the Sigil block under it and sizes the panel to fit.
    void RefreshHand(bool can)
    {
        var opts = GameState.HandOptions;
        int n = opts != null ? Mathf.Min(opts.Count, handOptions.Length) : 0;
        bool show = can && n > 0;
        if (handBlock && handBlock.activeSelf != show) handBlock.SetActive(show);
        float y = BlocksTop;
        // round 19: the province's loot, in plain lines ("Warden's chest: Helm", "Vault: choose 1 of 3")
        bool loot = currentLoot.Count > 0;
        if (lootBlock)
        {
            var caption = lootBlock.transform.Find("Caption");
            if (caption) caption.gameObject.SetActive(false);
            if (lootBlock.activeSelf != loot) lootBlock.SetActive(loot);
            if (loot)
            {
                if (lootText)
                {
                    lootText.text = string.Join("\n", currentLoot);
                    GMBuildSheet.TL(lootText.rectTransform, 70, 8, 526, lootText.GetPreferredValues(lootText.text, 526, Mathf.Infinity).y + 4);
                }
                float lh = 16 + (lootText ? lootText.rectTransform.rect.height : 44f * currentLoot.Count);
                var lrt = (RectTransform)lootBlock.transform;
                lrt.sizeDelta = new Vector2(lrt.sizeDelta.x, lh);
                lrt.anchoredPosition = new Vector2(lrt.anchoredPosition.x, y);
                y -= lh + 12f;
            }
        }
        y = RefreshDomains(can, y);
        if (show)
        {
            var picks = GameState.HandPicks;
            int size = Mathf.Clamp(GameState.HandSize, 1, n);
            if (handCaption) handCaption.text = size == 1 ? "CHOOSE YOUR STARTING SKILL" : "CHOOSE " + size + " STARTING SKILLS";
            for (int i = 0; i < handOptions.Length; i++)
            {
                if (!handOptions[i]) continue;
                var s = i < n ? opts[i] : null;
                handOptions[i].Set(s, s != null && picks != null && picks.Contains(s.id), this);
            }
            float h = handHeaderHeight + n * handRowHeight + handFooterHeight;
            var hrt = (RectTransform)handBlock.transform;
            hrt.sizeDelta = new Vector2(hrt.sizeDelta.x, h);
            hrt.anchoredPosition = new Vector2(hrt.anchoredPosition.x, y);
            y -= h + 12f;
        }
        var sigils = GameState.Sigils;
        bool showSigil = can && sigils != null && sigils.Count > 0;
        if (sigilBlock)
        {
            var srt = (RectTransform)sigilBlock.transform;
            srt.anchoredPosition = new Vector2(srt.anchoredPosition.x, y);
            if (showSigil) y -= srt.sizeDelta.y + 12f;
        }
        FitCard(showSigil);
    }

    /// Round 30 (owner bug: the card ran off the bottom and Attack could not be clicked). The card never grows past the
    /// screen: the Attack button stays pinned to its bottom, and when the content is taller than the space the middle
    /// blocks (loot, Domains, starting skills, Sigil) tighten together, down to 62%; only past that does the whole card
    /// shrink, so the button is always on screen. The canvas scales by height, so the space is the same at every 16:9
    /// and 16:10 resolution in canvas units; it is read from the parent rect so any other shape works too.
    public float cardTopMargin = 40f, cardBottomMargin = 40f, minBlockScale = 0.62f;
    void FitCard(bool showSigil)
    {
        if (!provincePanel) return;
        var prt = (RectTransform)provincePanel.transform;
        var blocks = new System.Collections.Generic.List<RectTransform>();
        foreach (var b in new[] { lootBlock, domainBlock, handBlock, showSigil ? sigilBlock : null })
            if (b && b.activeSelf) blocks.Add((RectTransform)b.transform);
        float natural = 0f; foreach (var b in blocks) natural += b.sizeDelta.y + 12f;
        var parent = prt.parent as RectTransform;
        float space = (parent ? parent.rect.height : 2160f) - cardTopMargin - cardBottomMargin;
        float fixedPart = -BlocksTop + attackAreaHeight;
        float k = natural <= 0f ? 1f : Mathf.Clamp((space - fixedPart) / natural, minBlockScale, 1f);
        float y = BlocksTop;
        foreach (var b in blocks)
        {
            b.localScale = Vector3.one * k;
            b.anchoredPosition = new Vector2(b.anchoredPosition.x, y);
            y -= (b.sizeDelta.y + 12f) * k;
        }
        float h = -y + attackAreaHeight;
        prt.sizeDelta = new Vector2(prt.sizeDelta.x, h);
        prt.localScale = Vector3.one * Mathf.Min(1f, space / Mathf.Max(1f, h));   // last resort: never past the screen
        LastCardFit = $"natural {(-BlocksTop + natural + attackAreaHeight):0}, space {space:0}, blocks x{k:0.00}, card {h:0} x{prt.localScale.x:0.00}";
    }
    public static string LastCardFit = "";

    /// Round 27 (spec r23 section 8): when the battle's pool holds four or more Domains, pick the three this battle draws
    /// its cards and opening hand from. Three are always chosen (Core fills from the last choice, then your highest);
    /// clicking another drops the oldest pick, as the starting skills do. Returns the y below the block.
    internal static int DomainColumns => Screen.width < 1600 ? 2 : 3;
    float RefreshDomains(bool can, float y)
    {
        var pool = GameState.BattleDomainPool; var chosen = GameState.BattleDomains;
        bool on = can && pool != null && pool.Count >= 4 && domainBlock;
        if (domainBlock && domainBlock.activeSelf != on) domainBlock.SetActive(on);
        if (!on) return y;
        chipDomain.Clear();
        int n = Mathf.Min(pool.Count, domainChips.Length);
        for (int i = 0; i < domainChips.Length; i++)
        {
            var b = domainChips[i]; if (!b) continue;
            bool vis = i < n;
            if (b.gameObject.activeSelf != vis) b.gameObject.SetActive(vis);
            chipDomain.Add(vis ? pool[i] : default);
            if (!vis) continue;
            if (!B2Map)
            {
                float step = (((RectTransform)domainBlock.transform).rect.width - 16) / DomainColumns;
                GMBuildSheet.TL((RectTransform)b.transform, 12 + i % DomainColumns * step, domainHeaderHeight + i / DomainColumns * domainRowHeight, step - 8, 64);
                var label = domainChipLabels[i];
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.fontSizeMin = .7f * label.fontSizeMax;
                label.enableAutoSizing = true;
                label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, step - 120);
            }
            var d = pool[i]; bool picked = chosen != null && chosen.Contains(d);
            var c = GMDomainLedger.Accent(d);
            // Selected chips use the Domain fill and tick. Unselected chips use warm parchment.
            if (i < domainChipIcons.Length && domainChipIcons[i]) { domainChipIcons[i].sprite = GMUIStyle.DomainIcon(d); domainChipIcons[i].color = picked ? Color.white : new Color32(193, 157, 113, 175); }
            if (i < domainChipLabels.Length && domainChipLabels[i]) { domainChipLabels[i].text = GMUIStyle.DomainName(d); domainChipLabels[i].color = picked ? new Color32(0xFB, 0xF4, 0xE4, 255) : new Color32(211, 178, 139, 198); }
            if (i < domainChipPlates.Length && domainChipPlates[i])
            {
                domainChipPlates[i].color = picked ? new Color(c.r * 0.62f, c.g * 0.62f, c.b * 0.62f, 1f) : new Color(0, 0, 0, 0.18f);
                var ol = domainChipPlates[i].GetComponent<Outline>();
                if (ol) ol.effectColor = picked ? new Color(Mathf.Min(1f, c.r * 1.2f), Mathf.Min(1f, c.g * 1.2f), Mathf.Min(1f, c.b * 1.2f), 1f) : new Color32(161, 121, 75, 110);
            }
            if (i < domainChipTicks.Length && domainChipTicks[i] && domainChipTicks[i].gameObject.activeSelf != picked) domainChipTicks[i].gameObject.SetActive(picked);
        }
        int onCount = chosen != null ? chosen.Count : 0;
        if (domainCaption) domainCaption.text = "CARD DOMAINS THIS BATTLE  (up to 3)";
        // round 31: the warning line ("at most", or none on) sits under the chips, above the hint; it takes room only when shown
        string warn = Time.unscaledTime < domainWarnUntil ? AtMostLine : onCount == 0 ? NoneOnLine : "";
        bool showWarn = warn.Length > 0 && domainWarn;
        if (domainWarn) { if (domainWarn.gameObject.activeSelf != showWarn) domainWarn.gameObject.SetActive(showWarn); domainWarn.text = warn; }
        int rows = (n + DomainColumns - 1) / DomainColumns;
        float h = domainHeaderHeight + rows * domainRowHeight + domainFooterHeight + (showWarn ? domainWarnHeight : 0f);
        if (domainWarn) ((RectTransform)domainWarn.transform).anchoredPosition = new Vector2(20, -(domainHeaderHeight + rows * domainRowHeight) + 2f);
        var rt = (RectTransform)domainBlock.transform;
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, h);
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
        return y - h - 12f;
    }

    /// Round 31 (owner note 15): a plain toggle. Click an off chip to switch it on, click an on chip to switch it off.
    /// At most three on: a click on an off chip while three are on changes nothing and shows the "at most" line.
    /// Sends the exact set (0 to 3) through ChooseBattleDomains; the battle draws only from those.
    public void ToggleDomain(int chip)
    {
        if (chip < 0 || chip >= chipDomain.Count) return;
        ToggleBattleDomain(chipDomain[chip]);
    }

    internal string DomainWarning => Time.unscaledTime < domainWarnUntil ? AtMostLine : NoDomainOn ? NoneOnLine : "";
    internal void ToggleBattleDomain(Domain d)
    {
        var picks = new System.Collections.Generic.List<Domain>(GameState.BattleDomains ?? new System.Collections.Generic.List<Domain>());
        if (picks.Contains(d)) { picks.Remove(d); domainWarnUntil = -1f; LastDomainClick = "off " + d; }
        else if (picks.Count >= 3) { domainWarnUntil = Time.unscaledTime + domainWarnSeconds; LastDomainClick = "refused " + d; Refresh(); return; }
        else { picks.Add(d); domainWarnUntil = -1f; LastDomainClick = "on " + d; }
        GameRequests.ChooseBattleDomains?.Invoke(picks);
        Refresh();
    }

    static string BattleWord(ProvinceView p) { return string.IsNullOrEmpty(p.battle) ? "Hold" : p.battle; }

    void StepSigil(int d)
    {
        var list = GameState.Sigils;
        if (list == null || list.Count < 2) return;
        int i = ((CarriedIndex() + d) % list.Count + list.Count) % list.Count;
        GameRequests.ChooseSigil?.Invoke(list[i].id);
    }

    void RefreshBonusPreview(ProvinceView province)
    {
        string gains = "";
        if (!province.held)
        {
            foreach (var bonus in BuildData.Dominions)
            {
                int gain = (bonus.domain == province.pointsA ? province.amountA : 0) +
                           (bonus.domain == province.pointsB ? province.amountB : 0);
                if (gain <= 0 || GMDomainLedger.On(bonus.domain, bonus.rank) ||
                    GMDomainLedger.Points(bonus.domain) + gain < bonus.rank) continue;
                string color = ColorUtility.ToHtmlStringRGB(GMDomainLedger.Accent(bonus.domain));
                gains += (gains.Length > 0 ? "\n" : "") + $"<color=#{color}>Unlocks {bonus.name}</color>";
            }
        }
        if (gains.Length == 0 || !hintLabel)
        {
            previewHeight = 0f;
            if (bonusPreview && bonusPreview.gameObject.activeSelf) bonusPreview.gameObject.SetActive(false);
            return;
        }
        string text = gains;
        if (bonusPreview && bonusPreview.gameObject.activeSelf && bonusPreview.text == text) return;
        if (!bonusPreview)
        {
            bonusPreview = Instantiate(hintLabel, hintLabel.transform.parent);
            bonusPreview.name = "BonusPreview";
            bonusPreview.color = GMUIStyle.Parchment;
            bonusPreview.font = stateLabel.font;
            bonusPreview.enableAutoSizing = false; bonusPreview.fontSize = 44;
            bonusPreview.fontSharedMaterial = bonusPreview.font.material;
            bonusPreview.lineSpacing = 0; bonusPreview.richText = true;
            bonusPreview.alignment = TextAlignmentOptions.TopLeft;
        }
        bonusPreview.gameObject.SetActive(true);
        bonusPreview.text = text;
        var rt = bonusPreview.rectTransform;
        previewHeight = 12f + bonusPreview.GetPreferredValues(bonusPreview.text, rt.rect.width, 0f).y;
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, previewHeight);
        rt.anchoredPosition = new Vector2(hintLabel.rectTransform.anchoredPosition.x, blocksTopY);
    }

    public void Refresh()
    {
        GMMapWords.ObserveLoss(GM.I?.campaign);
        if (B2Map)
        {
            if (!conquest) conquest = GMConquestUI.Create(this);
            conquest.Sync();
            // r38 Core A: the defeat report is made after the B2 map exists (Create switches off the screen's older
            // children) and stays its last sibling, on its own canvas above the map, the rail, the card and the tips.
            ShowPendingDefeat();
            if (defeatShade && defeatShade.GetSiblingIndex() != transform.childCount - 1) defeatShade.SetAsLastSibling();
            if (defeatLayoutDirty && DefeatClose) FitDefeat();
            return;
        }
        ShowPendingDefeat();
        var list = GameState.Provinces;
        int held = 0, total = list != null ? list.Count : 0;
        ProvinceView sel = null;
        for (int i = 0; i < total; i++)
        {
            if (list[i].held) held++;
            if (list[i].id == GameState.SelectedProvinceId) sel = list[i];
        }
        if (heldLabel)
            heldLabel.text = GameState.MapProvincesTotal > 0 ? GameState.MapProvincesHeld + " / " + GameState.MapProvincesTotal : held + " / " + total;

        if (provincePanel && provincePanel.activeSelf != (sel != null)) provincePanel.SetActive(sel != null);
        if (noSelection && noSelection.activeSelf != (sel == null)) noSelection.SetActive(sel == null);
        RefreshProvince(sel);

        var d = GameState.HeroDraft;
        if (heroName) heroName.text = d != null && !string.IsNullOrEmpty(d.name) ? d.name : "Marshal";
        if (heroLevel) heroLevel.text = "Level " + GameState.Level;
        if (pointsColumn && !domainBonuses)
        {
            var column = pointsColumn.transform;
            var oldHint = column.Find("Caption_Hint");
            if (oldHint) oldHint.gameObject.SetActive(false);
            var caption = column.Find("Caption").GetComponent<TMP_Text>();
            caption.fontSize = 42; caption.color = GMUIStyle.Parchment;
            GMBuildSheet.TL(caption.rectTransform, 24, 9, 512, 54);
            domainBonuses = GMDomainLedger.SectionButton(column, caption.font, 33, 827, 494, 83);
        }
        GMDomainRank.SetMapRows(points);

        if (!cam) cam = Camera.main;
        var canvas = tagArea ? tagArea.GetComponentInParent<Canvas>() : null;
        var uiCamera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        float selX = 0f; bool selSeen = false;
        for (int i = 0; i < tags.Length; i++)
        {
            if (!tags[i]) continue;
            bool on = i < total;
            Vector2 local = Vector2.zero;
            if (on)
            {
                var p = list[i];
                if (cam)
                {
                    Vector3 sp = cam.WorldToScreenPoint(p.mapPosition);
                    on = sp.z > 0f;
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(tagArea, sp, uiCamera, out local);
                }
                else local = new Vector2(p.mapPosition.x, p.mapPosition.z);   // no camera (UI harness): map x,z is canvas x,y
                if (on && p.id == GameState.SelectedProvinceId) { selX = local.x; selSeen = true; }
                if (on) { tags[i].Set(p, p.id == GameState.SelectedProvinceId); ((RectTransform)tags[i].transform).anchoredPosition = local; }
            }
            if (tags[i].gameObject.activeSelf != on) tags[i].gameObject.SetActive(on);
        }
        // the owner asked for the panel to stay on the right, always
        if (pointsColumn && !pointsColumn.activeSelf) pointsColumn.SetActive(true);
        if (defeatLayoutDirty && DefeatClose) FitDefeat();
    }

    internal void RefreshProvince(ProvinceView sel)
    {
        attackId = null;
        if (sel != null)
        {
            if (provinceName) provinceName.text = sel.name;
            if (factionLabel) factionLabel.color = GMMapWords.Demons(sel) ? GMMapWords.Ember : sel.faction == "Pale Court" ? new Color32(0x8C, 0xF0, 0xB0, 255) : GMUIStyle.Parchment;
            if (factionLabel) factionLabel.text = GMMapWords.EnemyLabel(sel);
            // round 23: the battle type and the kind ("March \u00B7 Treasure")
            if (kindLabel) kindLabel.text = BattleWord(sel) + "  \u00B7  " + GMUIStyle.KindWords(sel.kind);
            if (kindIcon) kindIcon.sprite = GMUIStyle.KindIcon(sel.kind);
            bool lord = !string.IsNullOrEmpty(sel.lordName);
            if (lordRow && lordRow.activeSelf != lord) lordRow.SetActive(lord);
            if (lordLabel) lordLabel.text = sel.lordName;
            // the reward as chips, filled from the right: Domain icon, Domain name, amount ("Bone +2")
            int slot = rewardChips.Length - 1;
            for (int k = 1; k >= 0; k--)
            {
                int amount = k == 0 ? sel.amountA : sel.amountB;
                var dm = k == 0 ? sel.pointsA : sel.pointsB;
                if (amount <= 0 || slot < 0) continue;
                var c = GMDomainLedger.Accent(dm);
                if (rewardChips[slot]) rewardChips[slot].SetActive(true);
                if (rewardIcons[slot]) { rewardIcons[slot].sprite = GMUIStyle.DomainIcon(dm); rewardIcons[slot].color = c; }
                if (rewardLabels[slot]) { rewardLabels[slot].text = "+" + amount + " " + GMUIStyle.DomainName(dm); rewardLabels[slot].color = c; }
                slot--;
            }
            for (; slot >= 0; slot--) if (rewardChips[slot]) rewardChips[slot].SetActive(false);
            if (hintLabel) hintLabel.text = sel.held ? "This province is yours. Its points are already counted." : !sel.attackable ? "Locked. Take a province that borders it first."
                : GMUIStyle.IsMarch(sel) ? "March: fight up the road to the site. XP comes only from what stands ahead. What follows you gives nothing."
                : sel.battle == "Arena" ? "Arena: 20 waves, no clock. Cards are dealt between waves."
                : sel.kind == "Boss" && (sel.name ?? "") == "The Pale Keep" ? "Boss: The Pale Regent. Kill his three banner-bearers, then kill him."
                : RoundsHold && sel.kind != "Boss" ? GMGrounds.CardHold + (sel.kind == "Lord" ? " " + GMUIStyle.KindHint(sel) : "")   // round 31: The Rounds
                : GMUIStyle.KindHint(sel);
            RefreshBonusPreview(sel);
            if (stateLabel) { stateLabel.text = GMProvinceTag.StateWords(sel).ToUpperInvariant(); stateLabel.color = GMProvinceTag.InkColor(sel); }
            if (stateRibbon) stateRibbon.color = GMProvinceTag.PlateColor(sel);
            bool open = sel.attackable && !sel.held;          // the card's blocks show for any province you can fight
            bool can = open && !NoDomainOn;                  // round 31: Attack waits while no Domain is on
            if (attack) attack.interactable = can;
            if (attackLabel) { attackLabel.text = sel.held ? "Yours" : can ? "Attack" : sel.attackable && NoDomainOn ? "Choose a Domain" : "Locked"; attackLabel.color = can ? GMUIStyle.Parchment : GMUIStyle.Dim; }
            if (can) attackId = sel.id;
            foreach (var im in attackPlates) if (im) im.color = can ? new Color32(0xCC, 0x37, 0x14, 255) : new Color32(0x4A, 0x3A, 0x2A, 255);

            int depth = sel.danger;
            for (int i = 0; i < dangerPips.Length; i++)
                if (dangerPips[i]) dangerPips[i].color = i < depth ? new Color32(0xFF, 0x7A, 0x2E, 255) : new Color32(0x4A, 0x3A, 0x2A, 255);
            if (dangerLabel) dangerLabel.text = depth > dangerPips.Length ? "+" + (depth - dangerPips.Length) : "";
            currentLoot.Clear();
            if (!B2Map && !sel.held)
            {
                if (GM.I?.campaign?.Find(sel.id) == null) currentLoot.AddRange(GMGear.Loot(sel));
                else foreach (var reward in GMMapWords.GearRewards(sel)) currentLoot.Add(reward.label);
                GMRuleMarkers.AddSkullLine(sel.id, currentLoot);
            }
            RefreshHand(open);

            // the Sigil carried into this battle
            var sigils = GameState.Sigils;
            int n = sigils != null ? sigils.Count : 0;
            bool showSigil = n > 0 && open;
            if (sigilBlock && sigilBlock.activeSelf != showSigil) sigilBlock.SetActive(showSigil);
            if (showSigil)
            {
                int ci = Mathf.Max(0, CarriedIndex());
                var s = sigils[ci];
                var dc = GMUIStyle.DomainColor(s.domain);
                if (sigilIcon) { bool own = s.icon != null; sigilIcon.sprite = own ? s.icon : GMUIStyle.DomainIcon(s.domain); sigilIcon.color = own ? Color.white : dc; }
                if (sigilName) { sigilName.text = s.name; sigilName.color = dc; }
                if (sigilEffect) sigilEffect.text = s.effect;
                if (sigilCount) sigilCount.text = n > 1 ? "SIGIL TO CARRY   " + (ci + 1) + " of " + n : "SIGIL YOU CARRY";
                if (sigilPrev) sigilPrev.gameObject.SetActive(n > 1);
                if (sigilNext) sigilNext.gameObject.SetActive(n > 1);
            }
        }

    }

    bool B2Map => Application.isPlaying && GMMapArt.Current;

    void ShowPendingDefeat()
    {
        if (GameState.Flow != FlowState.ConquestMap || defeatShade || B2Map && !conquest) return;
        var map = GM.I?.campaign;
        if (string.IsNullOrEmpty(map?.pendingDefeat) || !provinceName) return;
        var lost = map.Find(map.pendingDefeat);
        if (lost == null) return;
        var font = stateLabel.font;
        var rows = new System.Collections.Generic.List<string> { $"Level back to {map.build.level}." };
        foreach (var id in map.skullGains)
        {
            var p = GameState.Provinces?.Find(view => view.id == id);
            if (p != null) rows.Add($"{p.name} gained a skull (now {GMMapWords.Skulls(p)}/2): {GMMapWords.SkullEffect(p)}");
        }
        if (rows.Count == 1)
            rows.Add($"No bordering {lost.domain} province qualified, so no province gained a skull.");

        defeatShade = GMDomainLedger.Rect(transform, "Defeat result");
        GMDomainLedger.Paint(defeatShade, new Color(.085f, .042f, .018f, .30f)).raycastTarget = true;
        if (B2Map)
        {
            conquest.Overlay(defeatShade, 3);   // above the B2 tips (1) and the proof cursor (2)
            defeatShade.gameObject.AddComponent<GraphicRaycaster>();
        }
        if (GMSkillTip.Instance) GMSkillTip.Instance.Hide();
        var panel = GMDomainLedger.Rect(defeatShade, "Report", 0, 0, 0, 0);
        panel.pivot = Vector2.zero;
        DefeatTitle = GMDomainLedger.Label(GMDomainLedger.Rect(panel, "Province"), provinceName.font, 54,
            GMUIStyle.Parchment, $"Defeat at {lost.name}.");
        DefeatMessage = GMDomainLedger.Label(GMDomainLedger.Rect(panel, "Consequences"), font, 44,
            GMUIStyle.Parchment, string.Join("\n", rows));
        var source = GetComponentInParent<GMUIRoot>().pause.sheet.ground;
        var oak = Instantiate(source.transform.parent.gameObject, panel, false);
        oak.transform.SetAsFirstSibling();
        var cloth = oak.GetComponentInChildren<GMCloth>(true);
        cloth.Set(new Color32(97, 68, 42, 255), new Color32(54, 34, 23, 255),
            new Color32(35, 21, 15, 255), new Color32(184, 144, 90, 255));
        var glow = cloth.lit.rectTransform;
        glow.anchorMin = Vector2.zero; glow.anchorMax = Vector2.one;
        glow.offsetMin = glow.offsetMax = Vector2.zero;
        DefeatClose = GMDomainLedger.MenuButton(panel, "Close", font);
        defeatLayoutDirty = true;
        FitDefeat(); // first visible frame; Refresh positions the map tags and sheet next
        defeatLayoutDirty = true;
        DefeatClose.navigation = new Navigation { mode = Navigation.Mode.None };
        DefeatClose.onClick.AddListener(() => {
            GM.I.CloseDefeat();
            defeatShade.gameObject.SetActive(false);
            Destroy(defeatShade.gameObject);
            defeatShade = null;
            DefeatClose = null;
            DefeatTitle = DefeatMessage = null;
            if (attack && attack.interactable) attack.Select();
        });
        DefeatClose.Select();
    }
    void OnRectTransformDimensionsChange()
    {
        defeatLayoutDirty = true;
    }

    static Rect BoundsIn(RectTransform child, RectTransform area)
    {
        var corners = new Vector3[4];
        child.GetWorldCorners(corners);
        Vector2 lo = area.InverseTransformPoint(corners[0]), hi = area.InverseTransformPoint(corners[2]);
        return Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
    }

    System.Collections.Generic.List<Rect> MapHudRects()
    {
        var hud = new System.Collections.Generic.List<Rect>();
        if (B2Map && conquest && conquest.PanelLayer)
        {
            // B2: the rail, the province card, the buttons, the key and any drawer are the panel layer's children.
            var screen = defeatShade.rect;
            foreach (Transform child in conquest.PanelLayer)
                if (child is RectTransform r && r.gameObject.activeInHierarchy)
                {
                    var b = BoundsIn(r, defeatShade);
                    if (b.width * b.height < screen.width * screen.height * .5f) hud.Add(b);
                }
            return hud;
        }
        foreach (Transform child in transform)
            if (child is RectTransform r && r != tagArea && r != defeatShade && r.gameObject.activeSelf)
                hud.Add(BoundsIn(r, defeatShade));
        return hud;
    }

    void FitDefeat()
    {
        const float screenMargin = 32f;
        var viewport = defeatShade.rect;
        var area = Rect.MinMaxRect(viewport.xMin + screenMargin, viewport.yMin + screenMargin,
                                   viewport.xMax - screenMargin, viewport.yMax - screenMargin);
        if (area.width <= 0 || area.height <= 0) return;
        defeatLayoutDirty = false;
        var panel = (RectTransform)DefeatTitle.transform.parent;
        var hud = MapHudRects();
        var plates = new System.Collections.Generic.List<Rect>();
        foreach (var tag in tags)
            if (tag && tag.isActiveAndEnabled) plates.Add(BoundsIn((RectTransform)tag.transform, defeatShade));
        if (B2Map && conquest && conquest.TagLayer)
            foreach (Transform child in conquest.TagLayer)
                if (child is RectTransform r && r.gameObject.activeInHierarchy && r.rect.width < 600) plates.Add(BoundsIn(r, defeatShade));
        // The oak rails occupy about 48 design units inside the nominal panel edge.
        const float rail = 48, innerPadding = 28, pad = rail + innerPadding, gap = 22;
        // Match the rendered size of the ordinary map button, including its prefab scale.
        var buttonSize = armouryButton ? BoundsIn((RectTransform)armouryButton.transform, defeatShade).size : Vector2.zero;
        float buttonW = buttonSize.x > 0 ? buttonSize.x : 494;
        float buttonH = buttonSize.y > 0 ? buttonSize.y : 83;
        float desired = Mathf.Max(DefeatMessage.preferredWidth, DefeatTitle.preferredWidth + gap + buttonW) + 2 * pad;
        float w = Mathf.Clamp(desired, 920, Mathf.Max(920, Mathf.Min(1560, area.width * .40f)));
        float textW = w - 2 * pad;
        float titleW = textW - gap - buttonW;
        float headerH = Mathf.Max(buttonH, DefeatTitle.GetPreferredValues(DefeatTitle.text, titleW, 0).y);
        float bodyH = DefeatMessage.GetPreferredValues(DefeatMessage.text, textW, 0).y + 8;
        float h = 2 * pad + headerH + gap + bodyH;
        panel.sizeDelta = new Vector2(w, h);
        GMBuildSheet.TL(DefeatTitle.rectTransform, pad, pad, titleW, headerH);
        GMBuildSheet.TL((RectTransform)DefeatClose.transform, w-pad-buttonW, pad+(headerH-buttonH)*.5f, buttonW, buttonH);
        GMBuildSheet.TL(DefeatMessage.rectTransform, pad, pad+headerH+gap, textW, bodyH);

        // The first child is the oak backdrop. Its stretched frame and shadow extend
        // beyond the panel on different sides. Place their full footprint on the map.
        Vector2 frameMin = Vector2.zero, frameMax = Vector2.zero;
        foreach (RectTransform layer in panel.GetChild(0))
        {
            frameMin = Vector2.Min(frameMin, layer.offsetMin);
            frameMax = Vector2.Max(frameMax, layer.offsetMax);
        }
        Vector2 footprint = panel.sizeDelta + frameMax - frameMin;
        float scale = Mathf.Min(1, area.height / footprint.y, area.width / footprint.x);
        Vector2 best = area.min;
        for (; scale > .05f; scale *= .88f)
        {
            float width = footprint.x*scale, height = footprint.y*scale;
            var xs = new System.Collections.Generic.List<float> { area.center.x-width*.5f, area.xMin, area.xMax-width };
            var ys = new System.Collections.Generic.List<float> { area.yMin, area.yMax-height };
            foreach (var rect in hud)
            {
                xs.Add(rect.xMax+gap); xs.Add(rect.xMin-width-gap);
                ys.Add(rect.yMax+gap); ys.Add(rect.yMin-height-gap);
            }
            foreach (var tag in plates)
            {
                xs.Add(tag.xMax+gap); xs.Add(tag.xMin-width-gap);
                ys.Add(tag.yMax+gap); ys.Add(tag.yMin-height-gap);
            }
            int fewestTags = int.MaxValue;
            float bestScore = float.PositiveInfinity;
            foreach (float x in xs)
                foreach (float y in ys)
                {
                    var candidate = new Rect(x, y, width, height);
                    if (candidate.xMin < area.xMin || candidate.yMin < area.yMin ||
                        candidate.xMax > area.xMax || candidate.yMax > area.yMax) continue;
                    bool blocked = false;
                    foreach (var rect in hud) if (candidate.Overlaps(rect)) { blocked = true; break; }
                    if (blocked) continue;
                    float score = (y-area.yMin)*.01f + Mathf.Abs(candidate.center.x-area.center.x)*.001f;
                    int count = 0;
                    foreach (var tag in plates)
                    {
                        if (!candidate.Overlaps(tag)) continue;
                        count++;
                        score += (Mathf.Min(candidate.xMax,tag.xMax)-Mathf.Max(candidate.xMin,tag.xMin)) *
                                 (Mathf.Min(candidate.yMax,tag.yMax)-Mathf.Max(candidate.yMin,tag.yMin));
                    }
                    if (count < fewestTags || count == fewestTags && score < bestScore)
                    {
                        fewestTags = count; bestScore = score; best = candidate.min;
                    }
                }
            if (float.IsFinite(bestScore)) break;
        }
        panel.localScale = Vector3.one * scale;
        panel.anchoredPosition = best - viewport.min - frameMin * scale;
    }

#if GM_DEBUG
    internal bool DefeatClearOfHud()
    {
        var box = BoundsIn((RectTransform)DefeatTitle.transform.parent, defeatShade);
        foreach (var r in MapHudRects()) if (r.Overlaps(box)) return false;
        return box.xMin >= defeatShade.rect.xMin && box.xMax <= defeatShade.rect.xMax &&
               box.yMin >= defeatShade.rect.yMin && box.yMax <= defeatShade.rect.yMax;
    }
#endif
}
