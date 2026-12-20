using System;
using System.Collections;
using System.Collections.Generic;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static GMMenuDressingArt;
using static GMMenuStyle;
using Art = GMRewardScreenArt.Art;

internal sealed partial class GMRewardScreen : MonoBehaviour
{
    // UI redesign (2026-12-09): a modal attached to the live march route, using its 1920x1080 canvas space.
    static readonly Vector2 SpoilsSize = new(1620, 808), RuneSize = new(1120, 718);
    static readonly Vector2 SkillSize = new(1480, 760);
    internal const int SkillPage = 4;
    static readonly Color Slate = new Color32(24, 29, 36, 255), RewardLeather = new Color32(43, 33, 24, 255),
        WarmFill = new Color32(74, 53, 19, 255), FocusTrim = new Color32(255, 197, 107, 255),
        FootRule = new Color32(90, 93, 102, 255), ThreatInk = new Color32(214, 64, 56, 255);
    const float PressSeconds = .08f;
    readonly List<RewardAction> actions = new(4);
    GMMenuStyle style;
    GMMarchMap marchMap;
    RectTransform shade, window, page;
    Image scrim;
    MarchReward reward;
    RunResult result;
    DomainRune rune;
    GMSelectMark selection;
    Action done, cancel;
    Action<int> onFocus;
    int focused, hoveredAction = -1, openedFrame, lastRuneSocket;
    float acceptAt;
    bool busy, navigationFocus, runePending, showedSpoils;

    sealed class RewardAction
    {
        internal Action Invoke;
        internal Action<bool, bool> Paint;
        internal RectTransform Target;
        internal int Row;
        internal bool Enabled;
    }

    internal int PageNumber { get; private set; }
    internal bool IsNamedReward => reward.kind is MarchSpoils.Kind.Lord or MarchSpoils.Kind.Elite;

    internal static void Show(RectTransform route, MarchReward reward, RunResult result, Action done)
    {
        var map = GM.I.MarchMapView;
        var modal = Node(map ? map.RewardHost(route) : route, "March reward", 0, 0, 0, 0);
        Stretch(modal);
        modal.gameObject.AddComponent<GMRewardScreen>().Open(reward, result, done, map);
    }

    void Open(MarchReward value, RunResult battleResult, Action completed, GMMarchMap map)
    {
        reward = value;
        result = battleResult;
        rune = RuneBook.Find(value.runeId);
        runePending = rune != null;
        // A7: the Deeds this battle brought (DEEDS DONE page) and the setup looks it opened (New look pages). A skill page
        // reopened after a reload (no result) shows neither again, nor the Lord look.
        news = battleResult != null ? GMDeedsNews.ThisBattle() : null;
        deedsPending = news != null && news.Any;
        if (news != null) setupLooks.AddRange(news.looks);
        lookShown = battleResult == null;
        done = completed;
        style = new GMMenuStyle(GMUIRoot.Instance);
        marchMap = map;
        shade = (RectTransform)transform;
        scrim = Layer(shade, null, Color.clear);
        scrim.raycastTarget = true;
        scrim.rectTransform.offsetMin = Vector2.one * -1920;
        scrim.rectTransform.offsetMax = Vector2.one * 1920;
        Layer(shade, Sprite(Art.Vignette), new Color(0, 0, 0, .6f));
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        if (result == null) ShowSkill();
        else ShowDomain();
    }

    void OpenPage(int pageNumber, string title, Vector2 size)
    {
        if (window)
        {
            window.gameObject.SetActive(false);
            Destroy(window.gameObject);
        }
        ReleaseStages();
        actions.Clear();
        hoveredAction = -1;
        navigationFocus = false;
        selection = null;
        onFocus = null;
        cancel = null;
        busy = false;
        openedFrame = Time.frameCount;
        acceptAt = Time.unscaledTime;
        PageNumber = pageNumber;
        scrim.color = new Color(.024f, .027f, .039f, pageNumber == 1 ? .3f : .42f);

        // UI fix 1 (2026-12-09): use the same dark oak, grain and iron as the old reward and Runes tab.
        if (marchMap) marchMap.SetRewardOverlay((RectTransform)shade.parent, pageNumber is 1 or 2 or SkillPage or DeedsPage);
        window = style.DressedWindow(shade, title, size);
        if (pageNumber == 3)
            style.FrameOrnaments(window, 72, 60, 48, 60, 48, foot: false, ink: Bronze);
        else
            window.anchoredPosition = new Vector2(0, pageNumber == 1 ? 6 : 5);
        page = Node(window, title + " content", 0, 0, size.x, size.y);
    }

    static Sprite Sprite(Art art) => GMRewardScreenArt.Get(art);

    static Image Slice(RectTransform parent, Art art, Color tint, float scale, float inset = 0)
    {
        var image = Layer(parent, Sprite(art), Color.white, true, scale);
        image.color = tint;
        image.rectTransform.offsetMin = Vector2.one * inset;
        image.rectTransform.offsetMax = -image.rectTransform.offsetMin;
        return image;
    }

    static Image Socket(RectTransform parent, float x, float y, float size, Sprite glyph, Color ink)
    {
        Picture(parent, Sprite(Art.SocketBack), x + .1f * size, y + .1f * size, .8f * size, .8f * size,
            new Color32(20, 20, 24, 255));
        var ring = Picture(parent, Sprite(Art.Socket), x, y, size, size, Color.white);
        if (glyph) Picture(parent, glyph, x + .25f * size, y + .25f * size, .5f * size, .5f * size, ink);
        return ring;
    }

    TMP_Text Copy(Transform parent, string text, float x, float y, float w, float h, float size, Color ink,
        bool heading = false, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft, bool wrap = false)
    {
        var label = style.Label(parent, text, x, y, w, h, size, ink, heading: heading);
        label.alignment = alignment;
        label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        FitCopy(label, text, size, w, h, wrap);
        return label;
    }

    static void FitCopy(TMP_Text label, string text, float size, float width, float height, bool wrap)
    {
        label.text = text;
        label.fontSize = size;
        var preferred = label.GetPreferredValues(text, wrap ? width : float.PositiveInfinity, float.PositiveInfinity);
        while ((preferred.x > width - 2 || preferred.y > height) && label.fontSize > 14)
        {
            label.fontSize--;
            preferred = label.GetPreferredValues(text, wrap ? width : float.PositiveInfinity, float.PositiveInfinity);
        }
    }

    void TitlePlate(string title, float x, float y, float w, float h, float size, Sprite glyph, Color ink)
    {
        var titlePlate = Node(page, title, x, y, w, h);
        style.Bar(titlePlate, IronTrim, new Color32(13, 21, 19, 255));
        Picture(titlePlate, glyph, 25, (h - 38) / 2, 38, 38, ink);
        var label = Copy(titlePlate, title, 78, 0, w - 98, h, size, Parchment, heading: true);
        label.characterSpacing = 1;
        FitCopy(label, title, size, w - 98, h, false);
    }

    static void Divider(RectTransform parent, float x, float y, float w, float h, Color ink)
    {
        Picture(parent, Sprite(Art.Rule), x, y, w, h, ink).preserveAspect = false;
    }

    void Section(string title, float x, float y, float width, Color ink, float size = 20)
    {
        var label = Copy(page, title, x, y, width, 26, size, ink);
        label.characterSpacing = 1;
        float textWidth = label.GetPreferredValues(title).x + 14;
        Picture(page, Sprite(Art.Pip), x + textWidth, y + 8, 10, 10, ink);
        Divider(page, x + textWidth + 24, y + 7, width - textWidth - 24, 12, ink);
    }

    // UI fix 2 (2026-12-09)
    Action<bool, bool> DrawButton(RectTransform rect, string text, float size)
    {
        float w = rect.rect.width, h = rect.rect.height;
        var glow = style.Dress(rect, Piece.Glow, -50, -30, w + 100, h + 60,
            WithAlpha(Gold, .42f), stretch: true, finish: Finish.Additive);
        var face = Node(rect, "Button plate", 0, 0, w, h);
        var frame = style.ButtonPlate(face, Color.white, out var fill);
        float inset = h * .45f;
        var label = Copy(face, text, inset, 0, w - 2 * inset, h, size, Parchment,
            alignment: TextAlignmentOptions.Midline);

        return (highlight, pressed) =>
        {
            bool enabled = rect.GetComponentInParent<Button>().interactable;
            label.color = enabled ? Parchment : WithAlpha(Muted, .55f);
            frame.color = enabled ? highlight ? FocusTrim : Color.white : Color.white * .55f;
            fill.color = pressed ? new Color32(47, 33, 15, 255) : highlight ? WarmFill : Slate;
            glow.enabled = highlight;
            face.anchoredPosition = new Vector2(0, pressed ? -2 : 0);
        };
    }

    int Choice(string text, RectTransform parent, float x, float y, float width, float height, float size,
        int row, Action action, bool enabled = true)
    {
        var rect = Node(parent, text, x, y, width, height);
        var paint = DrawButton(rect, text, size);
        return BindAction(rect, row, action, paint, enabled);
    }

    int BindAction(RectTransform target, int row, Action action, Action<bool, bool> paint, bool enabled = true)
    {
        int index = actions.Count;
        var hit = target.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        var button = target.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.interactable = enabled;
        button.onClick.AddListener(() => Submit(index));
        BindPointerFocus(target, index);
        actions.Add(new RewardAction { Target = target, Row = row, Enabled = enabled, Invoke = action, Paint = paint });
        return index;
    }

    // review R3 (2026-12-09): keep the navigation cursor for input, but give painting to one input source.
    void BindPointerFocus(RectTransform target, int index)
    {
        Hook(target, EventTriggerType.PointerEnter, _ => SetFocus(index, pointer: true));
        Hook(target, EventTriggerType.PointerExit, _ =>
        {
            if (hoveredAction != index) return;
            hoveredAction = -1;
            PaintActions();
            if (!busy) onFocus?.Invoke(-1);
        });
    }

    void SetFocus(int index, bool pointer = false)
    {
        if (busy || index < 0 || index >= actions.Count || !actions[index].Enabled) return;
        focused = index;
        hoveredAction = pointer ? index : -1;
        navigationFocus = !pointer;
        PaintActions();
        if (selection) selection.Follow(actions[index].Target);
        onFocus?.Invoke(index);
    }

    void PaintActions(bool pressed = false)
    {
        int lit = navigationFocus ? focused : hoveredAction;
        for (int i = 0; i < actions.Count; i++)
            actions[i].Paint(actions[i].Enabled && i == lit, pressed && i == focused);
        if (selection) selection.gameObject.SetActive(lit >= 0);
    }

    // The march proof submits the same action that is highlighted for the player.
    internal void SubmitFocused()
    {
        SetFocus(focused);
        Submit(focused);
    }
    internal void Back() => cancel?.Invoke();

    void Submit(int index)
    {
        if (busy || actions.Count == 0 || Time.unscaledTime < acceptAt || openedFrame == Time.frameCount ||
            !actions[index].Enabled) return;
        focused = index;
        var action = actions[index].Invoke;
        if (PageNumber == 3) { action(); return; }
        busy = true;
        PaintActions(pressed: true);
        StartCoroutine(Press());

        IEnumerator Press()
        {
            yield return new WaitForSecondsRealtime(PressSeconds);
            PaintActions();
            busy = false;
            action();
        }
    }

    void MoveFocus(int horizontal, int vertical)
    {
        if (!navigationFocus) SetFocus(focused);
        int row = actions[focused].Row;
        if (vertical != 0)
        {
            int targetRow = row + vertical;
            int candidate = PageNumber == 2 && vertical < 0 ? lastRuneSocket :
                actions.FindIndex(a => a.Enabled && a.Row == targetRow);
            if (candidate < 0 && PageNumber == 1)
                candidate = actions.FindIndex(a => a.Enabled && a.Row == row + 2 * vertical);
            SetFocus(candidate);
        }
        else if (horizontal != 0)
        {
            if (PageNumber == 3)
            {
                SetFocus((focused + horizontal + actions.Count) % actions.Count);
                return;
            }
            for (int next = focused + horizontal; next >= 0 && next < actions.Count && actions[next].Row == row; next += horizontal)
                if (actions[next].Enabled) { SetFocus(next); return; }
        }
    }

    void Update()
    {
        if (actions.Count == 0 || openedFrame == Time.frameCount) return;
        var keyboard = Keyboard.current;
        var pad = Gamepad.current;
        AnimateSpoils(keyboard?.anyKey.wasPressedThisFrame == true || Mouse.current?.leftButton.wasPressedThisFrame == true ||
            (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame ||
                pad.dpad.up.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame ||
                pad.dpad.left.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame)));
        UpdateSocketHint();
        if (busy || Time.unscaledTime < acceptAt) return;
        bool left = keyboard?.leftArrowKey.wasPressedThisFrame == true || pad?.dpad.left.wasPressedThisFrame == true;
        bool right = keyboard?.rightArrowKey.wasPressedThisFrame == true || pad?.dpad.right.wasPressedThisFrame == true;
        bool up = keyboard?.upArrowKey.wasPressedThisFrame == true || pad?.dpad.up.wasPressedThisFrame == true;
        bool down = keyboard?.downArrowKey.wasPressedThisFrame == true || pad?.dpad.down.wasPressedThisFrame == true;
        if (left || right || up || down)
            MoveFocus(right ? 1 : left ? -1 : 0, down ? 1 : up ? -1 : 0);
        if (keyboard?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true)
            Back();
        else if (keyboard?.enterKey.wasPressedThisFrame == true || keyboard?.numpadEnterKey.wasPressedThisFrame == true ||
            pad?.buttonSouth.wasPressedThisFrame == true) SubmitFocused();
    }

    /// The pages after the spoils, in order (tech review item 9): Rune, Skill, DEEDS DONE, a setup's New look, the Lord's
    /// New look.
    void Continue()
    {
        switch (NextStep())
        {
            case RewardStep.Rune: ShowRune(); break;
            case RewardStep.Skill: ShowSkill(); break;
            case RewardStep.Deeds: ShowDeeds(); break;
            case RewardStep.SetupLook: ShowSetupLook(TakeSetupLook()); break;
            case RewardStep.Look: lookShown = true; ShowLook(); break;
            default: Complete(); break;
        }
    }

    enum RewardStep { Rune, Skill, Deeds, SetupLook, Look, Done }

    RewardStep NextStep() =>
        runePending ? RewardStep.Rune :
        !skillDone && reward != null && reward.skillOffers.Length > 0 ? RewardStep.Skill :
        deedsPending ? RewardStep.Deeds :
        setupLooks.Count > 0 ? RewardStep.SetupLook :
        !lookShown && reward != null && reward.lookIndex >= 0 ? RewardStep.Look :
        RewardStep.Done;

    void ShowSkill()
    {
        OpenPage(SkillPage, "Skill in the spoils", SkillSize);
        var domain = reward.territory.SpoilSkillDomain;
        var icon = reward.territory.Line != 1 && MarchSpoils.IsSkillDomain(domain)
            ? DomainGlyph(domain) : style.Dressing[Piece.Skills];
        TitlePlate(reward.SkillTitle.ToUpperInvariant(), 44, 26, 700, 68, 42, icon, Gold);
        Copy(page, "BATTLE SPOILS", 1136, 26, 300, 68, 20, Bronze,
            alignment: TextAlignmentOptions.MidlineRight).characterSpacing = 3;
        Divider(page, 44, 100, SkillSize.x - 88, 16, Bronze);

        var template = GMUIRoot.Instance.levelUp.cards[0];
        int count = reward.skillOffers.Length;
        for (int i = 0; i < count; i++)
        {
            int cardIndex = i;
            var card = GMCard.CreateFace(page, style, template, i, Submit);
            card.Set(reward.skillOffers[i], i);
            card.PlaceX((i - (count - 1) * .5f) * 436f);
            card.layoutHome.y = -20;
            card.SetAnim(0);
            card.button.navigation = new Navigation { mode = Navigation.Mode.None };
            var rect = (RectTransform)card.transform;
            BindPointerFocus(rect, i);
            actions.Add(new RewardAction
            {
                Target = rect, Row = 0, Enabled = true,
                Invoke = () => FinishSkill(cardIndex),
                Paint = (highlight, _) => card.PresentFace(.65f, highlight, .1f),
            });
        }

        int leave = Choice("Leave it", page, (SkillSize.x - 230) / 2, 689, 230, 48, 23, 1, () => FinishSkill(-1));
        cancel = () => Submit(leave);
        SetFocus(leave);
    }

    void FinishSkill(int index)
    {
        reward.resolveSkill(index);
        skillDone = true;
        Continue();
    }

    void Complete()
    {
        busy = true;
        var completed = done;
        done = null;
        gameObject.SetActive(false);
        Destroy(gameObject);
        completed?.Invoke();
    }

    internal static Sprite RuneIcon(GMMenuStyle style, DomainRune rune) => rune == null ? null : rune.Icon
        ? rune.Icon : style.Art.Stone(Array.IndexOf(Domains, rune.Domain));

    internal void VerifyTextFit()
    {
        Canvas.ForceUpdateCanvases();
        foreach (var label in page.GetComponentsInChildren<TMP_Text>())
        {
            if (string.IsNullOrEmpty(label.text)) continue;
            label.ForceMeshUpdate();
            if (label.isTextTruncated || label.textBounds.size.x > label.rectTransform.rect.width + 2 ||
                label.textBounds.size.y > label.rectTransform.rect.height + 2)
                throw new InvalidOperationException($"Reward text exceeds its box at {Screen.width}x{Screen.height}. {label.text}");
        }
    }

    void OnDisable()
    {
        if (marchMap && shade) marchMap.SetRewardOverlay((RectTransform)shade.parent, false);
        ReleaseStages();
    }
}
