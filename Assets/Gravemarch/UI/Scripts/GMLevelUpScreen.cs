using System.Collections.Generic;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static GMMenuDressingArt;

/// Gravemarch UI: the level-up choice. Three cards from GameEvents.LevelUpOffered; answer with GameRequests.ChooseCard.
/// The cards pop up one after another on UNSCALED time (the game sets timeScale to 0 here).
public partial class GMLevelUpScreen : MonoBehaviour
{
    public GMCard[] cards = new GMCard[0];
    public TMP_Text heading, legend;
    [Header("Header (round 17)")]
    public TMP_Text caption;              // "LEVEL UP", centred on the diamond's centre line by its drawn letters
    [Header("Round 21: choices that are not a level-up (GameState.ChoiceKind)")]
    public GameObject choicePlate;        // replaces the level diamond for the altar and the guard call
    public TMP_Text choiceTitle, choiceLine;
    string shownKind = null;
    [Header("Round 26: the Arena's banked pickers")]
    public GameObject queuedPlate;        // "2 more cards" beside the level diamond while more pickers wait
    public TMP_Text queuedLabel;
    int shownQueued = -1;
    public Vector2 captionHome;
    public RectTransform badge;           // the level diamond; the number is centred on it by its drawn digits
    public GameObject debugCross;         // harness only
    public float stagger = 0.11f;
    int count;
    float t;
    RectTransform ironWindow;
    GMMenuStyle ironStyle;
    const float DealGap = .08f;
    const float ChoiceTime = .45f;
    const float FoldStart = .15f, FlightStart = .27f;
    // UI fix 2 (2026-12-09)
    const float PickerHeight = 676, CardCenterY = -38;
    RectTransform space, headerRule;
    internal RectTransform PickerWindow => ironWindow;
    CanvasGroup windowGroup;
    GMPickCardArt art;
    Image shadeImage, beltFocus, flyingIcon, flightStreak;
    List<CardView> offer;
    GMCard focus;
    float lastHover = -10, choiceTime;
    int chosen = -1;
    bool keyboardFocus, continuousWindow;
    RectTransform choiceTarget;
    float? auditChoiceFrame;

    void BuildIronPicker()
    {
        var root = GMUIRoot.Instance;
        if (ironWindow || !root) return;
        var style = ironStyle = new GMMenuStyle(root);
        art = GMPickCardArt.Load();
        var templates = cards;
        GMMenuStyle.HideChildren(transform);
        var shade = GMMenuStyle.Node(transform, "Picker shade", 0, 0, 0, 0);
        GMMenuStyle.Stretch(shade);
        shadeImage = shade.gameObject.AddComponent<Image>();
        shadeImage.raycastTarget = false;
        space = GMMenuStyle.Reference(transform, "Picker reference");
        ironWindow = style.DressedWindow(space, "Card picker", new Vector2(1400, PickerHeight));
        windowGroup = ironWindow.gameObject.AddComponent<CanvasGroup>();
        GMMenuStyle.Hit(ironWindow);
        ironWindow.anchoredPosition = new Vector2(0, 60);
        style.FrameOrnaments(ironWindow, 72, 64, 32, 64, 44, crown: true, foot: false);
        caption = style.DressedTitle(ironWindow, "LEVEL UP", 52, 16, 300, 76, Piece.Star).GetComponentInChildren<TMP_Text>();
        choicePlate = null;
        badge = null;
        choiceTitle = caption;
        heading = style.Label(ironWindow, "", 440, 16, 710, 76, 27, name: "Level");
        choiceLine = style.Label(ironWindow, "", 440, 16, 870, 76, name: "Choice instructions");
        queuedPlate = null;
        queuedLabel = null;

        headerRule = GMMenuStyle.Node(ironWindow, "Header rule", 60, 90, 1280, 20);
        headerRule.anchorMin = headerRule.anchorMax = new Vector2(.5f, 1);
        headerRule.pivot = Vector2.one * .5f;
        headerRule.anchoredPosition = new Vector2(0, -100);
        style.BrassRule(headerRule, 640, 10, 1280, 16);
        cards = new GMCard[templates.Length];
        for (int i = 0; i < cards.Length; i++)
            if (templates[i]) cards[i] = GMCard.CreateFace(ironWindow, style, templates[i], i, index => Take(index));

        beltFocus = OverlayImage("War Belt focus", style.DressingSprite(Piece.DomainSigilRing), new Vector2(84, 84));
        beltFocus.material = style.Dressing.HudAdditive;
        flightStreak = OverlayImage("Flying icon streak", style.DressingSprite(Piece.Glow), Vector2.zero);
        flightStreak.preserveAspect = false;
        flightStreak.material = style.Dressing.MenusAdditive;
        flyingIcon = OverlayImage("Flying card icon", null, Vector2.zero);
    }

    Image OverlayImage(string name, Sprite sprite, Vector2 size)
    {
        var image = GMMenuStyle.Picture(space, sprite, 0, 0, size.x, size.y, Color.white);
        image.name = name;
        image.preserveAspect = true;
        var r = image.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = Vector2.one * .5f;
        image.enabled = false;
        return image;
    }

    public void Show(List<CardView> offered)
    {
        if (Application.isPlaying) BuildIronPicker();
        continuousWindow = chosen >= 0;
        offer = offered;
        count = offered != null ? Mathf.Min(offered.Count, cards.Length) : 0;
        for (int i = 0; i < cards.Length; i++)
        {
            if (!cards[i]) continue;
            cards[i].Set(i < count ? offered[i] : null, i);
            cards[i].PlaceX((i - (count - 1) * .5f) * (ironWindow ? 436 : 1130));
        }

        if (ironWindow) PlaceForkHand();
        chosen = -1;
        keyboardFocus = GameInput.UsingGamepad;
        focus = null;
        if (ironWindow) PlaceCards();
        SetLevel(GameState.Level);
        Choice();
        Queued();
        if (caption && MarchRun.Active && MarchRun.BreakCard)
            caption.text = "WAVE PICK";
        if (legend && !ironWindow) legend.text = BuildLegend(offered);
        Evaluate(0);
    }

    void PlaceCards()
    {
        ironWindow.gameObject.SetActive(true);
        beltFocus.enabled = false;
        flightStreak.enabled = flyingIcon.enabled = false;
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        for (int i = 0; i < count; i++)
        {
            var card = cards[i];
            card.transform.SetAsLastSibling();
            card.layoutHome.y = forkHand ? ForkCardCenterY : CardCenterY;
            card.SetAnim(0);
            card.group.interactable = card.group.blocksRaycasts = true;
            card.button.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = i > 0 ? cards[i - 1].button : null,
                selectOnRight = i + 1 < count ? cards[i + 1].button : null
            };
        }
        if (count > 0) cards[0].button.Select();
    }

    /// The altar's pacts and the lord's guard call come through the same cards; the header says which it is.
    void Choice()
    {
        string k = GameState.ChoiceKind ?? "";
        shownKind = k;
        bool on = k == "gift" || k == "altar" || k == "guard" || k == "wager";
        if (ironWindow)
        {
            string title = k switch
            {
                "gift" => "SHRINE GIFT", "altar" => "ALTAR PACT", "wager" => "ARENA WAGER",
                "guard" => "THE GUARD", _ => "LEVEL UP"
            };
            var piece = k is "wager" or "guard" ? Piece.Attack : Piece.Star;
            var sprite = k == "gift" ? ironStyle.ExtraIcon(2, Piece.Skills) :
                k == "altar" ? ironStyle.ExtraIcon(3, Piece.Sigil) : null;
            ironStyle.UpdateDressedTitle(caption, title, piece, sprite: sprite);
            caption.transform.parent.gameObject.SetActive(!forkHand);
            heading.gameObject.SetActive(!on && !forkHand);
            choiceLine.gameObject.SetActive(on);
            choiceLine.text = k switch
            {
                "gift" => "Choose one gift.",
                "altar" => "Choose a pact or walk away.",
                "wager" => "Take a curse for better Champion loot. If you die, you lose the wagered loot.",
                "guard" => "Call the guard for a harder final minute, or let them sleep.",
                _ => ""
            };
            return;
        }
        if (choicePlate && choicePlate.activeSelf != on) choicePlate.SetActive(on);
        if (badge && badge.gameObject.activeSelf == on) badge.gameObject.SetActive(!on);
        if (caption && caption.gameObject.activeSelf == on) caption.gameObject.SetActive(!on);
        if (!on) return;
        if (choiceTitle) choiceTitle.text = k == "gift" ? "Shrine gift" : k == "altar" ? "The Altar" : k == "wager" ? "Wager" : "The Guard";
        if (choiceLine) choiceLine.text = k == "gift" ? "Choose one gift." : k == "altar" ? "Choose a pact, or walk away."
            : k == "wager" ? "Take a curse until the Arena ends for richer spoils from the Champion, or refuse. Dying loses the wagered loot."
            : "Call the guard for a harder last minute, or let them sleep.";
    }

    /// Round 26: in an Arena the levels earned in a wave are paid in the break, one picker after another. While more
    /// pickers wait after this one, a plain line beside the level diamond says how many ("2 more cards").
    void Queued()
    {
        int n = QueuedPicks();
        shownQueued = n;
        bool on = n > 0;
        if (queuedPlate && queuedPlate.activeSelf != on) queuedPlate.SetActive(on);
        if (on && queuedLabel) queuedLabel.text = GMArena.MoreCards(n);
        if (ironWindow) SetLevel(GameState.Level);
    }

    static int QueuedPicks()
    {
        if (!string.IsNullOrEmpty(GameState.ChoiceKind)) return 0;
        int pending = GM.I ? GM.I.MoreLevelPicks : 0;
        if (MarchRun.Active && GMArena.IsArena) return GMArena.QueuedPicks;
        return pending;
    }

    /// The level number in the diamond, centred by its glyphs (so 1, 9, 14 and 100 all sit in the middle).
    public void SetLevel(int level)
    {
        if (ironWindow)
        {
            heading.text = "Level " + level + (shownQueued > 0 ? "  |  " + shownQueued + " more to choose" : "");
            return;
        }
        if (heading) { heading.text = level.ToString(); GMUIStyle.CentreInk(heading, Vector2.zero); }
        if (caption) GMUIStyle.CentreInk(caption, captionHome);
    }

    /// Places every card at time t of the pop-up (the screenshot harness calls this directly).
    public void Evaluate(float time)
    {
        t = time;
        if (ironWindow)
        {
            UpdateWindow(0);
            for (int i = 0; i < count; i++) cards[i].PresentFace(t - i * DealGap, false, 0);
            PaintFork(-1);
            return;
        }
        for (int i = 0; i < cards.Length; i++)
            if (cards[i] && cards[i].gameObject.activeSelf) cards[i].SetAnim(time - i * stagger);
    }

    /// The legend explains exactly what is on the cards in front of the player: the kinds offered, and what the colour means.
    static string BuildLegend(List<CardView> offered)
    {
        var sb = new System.Text.StringBuilder();
        var seen = new HashSet<string>();
        if (offered != null)
            foreach (var c in offered)
            {
                if (c == null) continue;
                string tag = GMCard.CardTag(c);
                if (!seen.Add(tag)) continue;
                if (sb.Length > 0) sb.Append("     ");
                sb.Append("<color=").Append(GMUIStyle.Hex(GMUIStyle.TagColor(tag == "CAPSTONE" ? "MASTERY" : tag))).Append(">").Append(tag).Append("</color>  ").Append(tag == "CAPSTONE" ? "A major skill upgrade." : GMUIStyle.TagGloss(tag));
            }
        if (!string.IsNullOrEmpty(GameState.ChoiceKind)) return sb.ToString();   // pacts and the guard call are not Domain cards
        if (offered != null && offered.Exists(c => c != null && c.kind != CardKind.Boon && c.kind != CardKind.Keystone && !GMSkillStats.Neutral(c)))
            sb.Append("\nCards tied to a Domain show its name at the bottom.");
        return sb.ToString();
    }

    void OnEnable() { t = 0f; }

    void OnDisable()
    {
        chosen = -1;
        auditChoiceFrame = null;
        focus = null;
        if (beltFocus) beltFocus.enabled = false;
        var selected = EventSystem.current?.currentSelectedGameObject;
        if (selected && selected.transform.IsChildOf(transform)) EventSystem.current.SetSelectedGameObject(null);
    }

    void UpdateWindow(float fade)
    {
        bool visible = fade < 1f;
        if (ironWindow.gameObject.activeSelf != visible) ironWindow.gameObject.SetActive(visible);
        shadeImage.enabled = visible;
        float settle = continuousWindow ? 1f : Mathf.Clamp01(t / .15f);
        float eased = 1 - (1 - settle) * (1 - settle);
        windowGroup.alpha = settle * (1 - fade);
        ironWindow.localScale = Vector3.one * Mathf.Lerp(.94f, 1f, eased);
        shadeImage.color = new Color(0, 0, 0, .60f * (continuousWindow ? 1f : Mathf.Clamp01(t / .2f)) * (1 - fade));
        headerRule.localScale = new Vector3(continuousWindow ? 1f : Mathf.Clamp01(t / .2f), 1, 1);
    }

    void LateUpdate()
    {
        var root = GMUIRoot.Instance;
        if (!ironWindow || !root || offer == null) return;
        space.localScale = Vector3.one * GMMenuStyle.Scale(root.canvas);
        if (chosen >= 0)
        {
            if (auditChoiceFrame is float frame) DrawChoice(frame);
            else PresentChoice(Time.unscaledDeltaTime);
            return;
        }
        if ((GameState.ChoiceKind ?? "") != shownKind) Choice();
        int q = QueuedPicks();
        if (q != shownQueued) Queued();

        GMCard next = null;
        for (int i = 0; i < count; i++)
        {
            var card = cards[i];
            if (keyboardFocus ? card.CardFocused : card.CardHovered) { next = card; break; }
        }
        if (next != focus && next && Time.unscaledTime - lastHover >= .08f)
        {
            GMAudio.PlayPicker(art.hover, -20);
            lastHover = Time.unscaledTime;
        }
        focus = next;
        int focusIndex = System.Array.IndexOf(cards, focus);
        RectTransform destination = focus ? BeltTarget(offer[focusIndex], hover: true) : null;
        beltFocus.enabled = destination;
        if (destination)
        {
            beltFocus.rectTransform.anchoredPosition = InPicker(destination);
            beltFocus.color = GMMenuStyle.Gold;
        }

        t += Time.unscaledDeltaTime;
        UpdateWindow(0);
        for (int i = 0; i < count; i++)
        {
            var card = cards[i];
            bool landed = card.IsLanded;
            card.PresentFace(t - i * DealGap, card == focus, Time.unscaledDeltaTime);
            if (landed || !card.IsLanded) continue;
            GMAudio.PlayPicker(art.deal, -15, Mathf.Pow(2, i / 12f));
            if (card.Rarity == 1) GMAudio.PlayPicker(art.rare, -23);
            if (card.Rarity == 2)
            {
                GMAudio.PlayPicker(art.legendary, -13, maxSeconds: .85f);
                GMAudio.PlayPicker(art.blood, -21);
            }
        }
        PaintFork(focusIndex);
    }

    RectTransform BeltTarget(CardView card, bool hover)
    {
        var hud = GMUIRoot.Instance.battle;
        if (!hud || !hud.gameObject.activeInHierarchy || !Hero.I) return null;
        if (card.kind == CardKind.NewSkill)
            foreach (var slot in hud.slots)
                if (slot && slot.gameObject.activeInHierarchy && slot.Current == null) return (RectTransform)slot.transform;
        if (!string.IsNullOrEmpty(card.skillId))
        {
            foreach (var slot in hud.slots)
                if (slot && slot.gameObject.activeInHierarchy && slot.Current?.id == card.skillId) return (RectTransform)slot.transform;
            if (GM.I?.campaign?.build?.attack?.def?.id != card.skillId) return null;
        }
        return hover || !hud.sigilLocked ? null : (RectTransform)hud.sigilLocked.transform.parent;
    }

    Vector2 InPicker(RectTransform target) => space.InverseTransformPoint(target.TransformPoint(target.rect.center));

    internal bool Take(int index)
    {
        if (!isActiveAndEnabled || GameState.Flow != FlowState.LevelUp || chosen >= 0 || index < 0 || index >= count)
            return false;
        if (!ironWindow)
        {
            GameRequests.ChooseCard?.Invoke(index);
            return true;
        }

        chosen = index;
        choiceTime = 0;
        auditChoiceFrame = null;
        var card = cards[index];
        choiceTarget = BeltTarget(offer[index], hover: false);
        card.transform.SetAsLastSibling();
        beltFocus.enabled = false;
        foreach (var offered in cards)
            if (offered && offered.gameObject.activeSelf)
            {
                offered.BeginFaceChoice();
                offered.group.interactable = false;
            }
        GMAudio.PlayPicker(art.impact, -9);
        GMAudio.PlayPicker(art.Accent(card.InkDomain), -19, maxSeconds: .55f);
        flyingIcon.sprite = card.icon.sprite;
        t = Mathf.Max(t, .2f);
        return true;
    }

    void PresentChoice(float dt)
    {
        if (choiceTime >= ChoiceTime) return;
        choiceTime += dt;
        DrawChoice(choiceTime);
        if (choiceTime < ChoiceTime) return;

        bool anotherLevel = GM.I && GM.I.MoreLevelPicks > 0;
        int index = chosen;
        var picked = cards[index];
        var target = choiceTarget;
        var sprite = beltFocus.sprite;
        if (target) GMPickBeltPulse.Play(target, sprite, beltFocus.material, flightStreak.sprite, flightStreak.material);
        if (!anotherLevel && string.IsNullOrEmpty(shownKind) && Hero.I)
        {
            GMPickCardArt.SparkKnight(picked.InkDomain is Domain domain ? GMMenuStyle.DomainInk(domain) : GMMenuStyle.Ember,
                picked.Rarity == 2);
            GMAudio.PlayPicker(art.returnWhoosh, -19);
        }
        GameRequests.ChooseCard?.Invoke(index);
    }

    void DrawChoice(float elapsed)
    {
        bool detachIcon = choiceTarget && elapsed >= FoldStart;
        float fold = Mathf.InverseLerp(FoldStart, FlightStart, elapsed);
        for (int i = 0; i < count; i++) cards[i].PresentChoice(elapsed, i == chosen, fold, detachIcon);
        UpdateWindow(forkHand ? 0f : fold);
        PaintFork(chosen, elapsed);
        flyingIcon.enabled = detachIcon;
        flightStreak.enabled = detachIcon && elapsed > FlightStart && elapsed < ChoiceTime;
        if (!detachIcon) return;

        var source = cards[chosen].icon.rectTransform;
        Vector2 start = InPicker(source);
        Vector2 end = InPicker(choiceTarget);
        float progress = Mathf.InverseLerp(FlightStart, ChoiceTime, elapsed);
        Vector2 head = FlightPosition(start, end, progress);
        float iconSize = space.InverseTransformVector(source.TransformVector(Vector3.up * source.rect.height)).magnitude;
        flyingIcon.rectTransform.anchoredPosition = head;
        flyingIcon.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(iconSize, 34, progress);

        // Stretch the painted falloff along the recent flight path so the icon has a single soft wake.
        if (!flightStreak.enabled) return;
        Vector2 tail = FlightPosition(start, end, Mathf.Max(0, progress - .27f));
        Vector2 segment = head - tail;
        var streak = flightStreak.rectTransform;
        streak.anchoredPosition = (head + tail) * .5f;
        streak.sizeDelta = new Vector2(segment.magnitude + 38, Mathf.Lerp(36, 20, progress));
        streak.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(segment.y, segment.x) * Mathf.Rad2Deg);
        flightStreak.color = GMMenuStyle.WithAlpha(cards[chosen].BurstInk, Mathf.Sin(Mathf.PI * progress) * .9f);
    }

    static Vector2 FlightPosition(Vector2 start, Vector2 end, float progress) =>
        Vector2.Lerp(start, end, progress) + Vector2.right * (52 * Mathf.Sin(Mathf.PI * progress));

    internal bool ShowChoiceAuditFrame(float elapsed, RectTransform expectedTarget = null)
    {
        if (chosen < 0) return false;
        auditChoiceFrame = elapsed;
        DrawChoice(elapsed);
        if (elapsed < FoldStart)
        {
            if (!cards[chosen].BurstVisible) return false;
            for (int i = 0; i < count; i++)
                if (i != chosen && !cards[i].IsExiting) return false;
            return true;
        }
        if (!choiceTarget || choiceTarget != expectedTarget || ironWindow.gameObject.activeSelf || shadeImage.enabled ||
            !flyingIcon.enabled || !flyingIcon.sprite) return false;
        var position = flyingIcon.rectTransform.anchoredPosition;
        float toSocket = (position - InPicker(expectedTarget)).sqrMagnitude;
        if (elapsed >= ChoiceTime) return !flightStreak.enabled && toSocket < 1;
        return flightStreak.enabled && flightStreak.sprite && flightStreak.color.a > 0 && toSocket > 1 &&
            (position - InPicker(cards[chosen].icon.rectTransform)).sqrMagnitude > 1;
    }

    internal void ResumeChoiceAfterAudit()
    {
        if (auditChoiceFrame is float elapsed) choiceTime = elapsed;
        auditChoiceFrame = null;
    }

    void Update()
    {
        if (!ironWindow && t < 2f) Evaluate(t + Time.unscaledDeltaTime);
        var kb = Keyboard.current;
        // UI redesign (2026-12-09): a stationary pointer must not hide keyboard or controller focus.
        var pad = Gamepad.current;
        if (kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) ||
            pad != null && (pad.dpad.left.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame ||
                pad.leftStick.left.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame))
            keyboardFocus = true;
        else if (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0)
            keyboardFocus = false;
        if (kb == null) return;
        if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) Take(0);
        else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) Take(1);
        else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) Take(2);
    }
}

internal sealed class GMPickBeltPulse : MonoBehaviour
{
    internal const string GlintName = "Card lands in belt";
    Image ring, glint;
    float elapsed;

    internal static void Play(RectTransform target, Sprite sprite, Material ringMaterial, Sprite glow, Material additive)
    {
        var effect = GMMenuStyle.Node(target, GlintName, 0, 0, 0, 0);
        GMMenuStyle.Stretch(effect);
        effect.pivot = Vector2.one * .5f;
        var pulse = effect.gameObject.AddComponent<GMPickBeltPulse>();
        pulse.ring = GMMenuStyle.Layer(effect, sprite, GMMenuStyle.Gold);
        pulse.ring.preserveAspect = true;
        pulse.ring.material = ringMaterial;
        pulse.glint = GMMenuStyle.Layer(effect, glow, GMMenuStyle.Parchment);
        pulse.glint.material = additive;
        pulse.glint.rectTransform.pivot = Vector2.one * .5f;
        pulse.glint.rectTransform.localRotation = Quaternion.Euler(0, 0, 18);
        pulse.Draw(0);
    }

    void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(elapsed / .20f);
        Draw(k);
        if (k >= 1) Destroy(gameObject);
    }

    void Draw(float k)
    {
        float fade = (1 - k) * (1 - k);
        ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(1, 1.4f, k);
        ring.color = GMMenuStyle.WithAlpha(GMMenuStyle.Gold, .8f * fade);
        glint.rectTransform.localScale = new Vector3(Mathf.Lerp(1, 1.45f, k), .25f, 1);
        glint.color = GMMenuStyle.WithAlpha(GMMenuStyle.Parchment, fade);
    }
}
