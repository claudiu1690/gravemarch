using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static GMMenuDressingArt;

internal sealed partial class GMMenuStyle
{
    internal GMMenuButton Button(RectTransform parent, string text, float x, float y, float width, Action action,
        float height = ButtonHeight, bool primary = false, bool tab = false, string disabledReason = "",
        Action<string> showReason = null, bool compact = false, Piece? icon = null, bool verticalMenu = false)
    {
        var rect = Node(parent, text, x, y, width, height);
        Hit(rect);
        var button = rect.gameObject.AddComponent<GMMenuButton>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.transition = Selectable.Transition.None;
        var colors = button.colors;
        colors.fadeDuration = .08f;
        button.colors = colors;
        Button stock = null;
        Image glyph = null, rim = null, backing = null, glow = null, key = null;
        RectTransform content = rect;
        var prefab = verticalMenu ? Dressing.ButtonPrefab(verticalMenu, primary) : null;
        if (prefab)
        {
            stock = UnityEngine.Object.Instantiate(prefab, rect, false).GetComponent<Button>();
            stock.enabled = false; // The surrounding GM button owns navigation and the action.
            foreach (var graphic in stock.GetComponentsInChildren<Graphic>(true))
            {
                graphic.raycastTarget = false;
                if (graphic is TMP_Text) graphic.gameObject.SetActive(false);
            }
        }
        else
        {
            // UI redesign (2026-12-09): paint the new button states without moving the hit target.
            var plate = Node(rect, "Button plate", 0, 0, width, height);
            Stretch(plate);
            glow = Dress(plate, Piece.Glow, -50, -30, width + 100, height + 60, Color.clear, stretch: true);
            rim = ButtonPlate(plate, Color.white, out backing);
            content = Node(plate, "Caption and icon", 0, 0, width, height);
            key = Picture(plate, Dressing[Piece.ButtonEnter], 0, 0, 0, 0, Parchment);
        }
        bool displayTitle = tab && !compact;
        float labelSize = displayTitle ? PanelTitleSize : primary && (!icon.HasValue || height >= 72) ? BodySize : CaptionSize;
        var label = Label(content, text, 26, 0, width - 52, height, labelSize,
            center: true, heading: displayTitle);
        if (icon.HasValue)
        {
            if (verticalMenu) label.fontSize = label.fontSizeMax = BodySize;
            float size = height >= 72 ? 36 : 30;
            glyph = Dress(content, icon.Value, 0, 0, size, size, tab ? Muted : Bronze);
        }
        button.Bind(stock, label, tab, glyph, icon == Piece.Next);
        if (rim) button.BindPlate(rim, backing, glow, key, Dressing[Piece.ButtonGamepad]);
        button.onClick.AddListener(() => action());
        if (showReason != null)
        {
            Hook(rect, EventTriggerType.PointerEnter, _ => { if (!button.interactable) showReason(disabledReason); });
            Hook(rect, EventTriggerType.PointerExit, _ => showReason(""));
        }
        return button;
    }

    internal RectTransform Dialog(Transform parent, string title, string message, out RectTransform shade, float extraHeight = 0)
    {
        shade = Node(parent, title + " dialog shade", 0, 0, 0, 0);
        Stretch(shade);
        Shade(shade);
        var window = Window(shade, title + " dialog", Small + Vector2.up * extraHeight);
        Title(window, title, LeftColumn, 36, 304, 80, WindowTitleSize);
        Label(window, message, LeftColumn, 135, Small.x - 2 * LeftColumn, 98 + extraHeight, center: true);
        return window;
    }

    internal RectTransform Tooltip(Transform parent, string name, float x, float y, float w, float h, out TMP_Text text)
    {
        var card = Panel(parent, name, x, y, Mathf.Min(w, 592), h);
        text = Label(card, "", 34, 27, card.rect.width - 68, h - 54, CaptionSize, name: name + " text");
        return card;
    }

    internal Image RowEdge(RectTransform row, bool selected = false) =>
        Edge(row, selected ? Gold : WithAlpha(IronTrim, .65f));

    internal RectTransform OptionRow(RectTransform parent, string caption, float x, float y, float width,
        out RectTransform control, out TMP_Text value)
    {
        var row = Node(parent, caption, x, y, width, 60);
        float controlX = width - 420 - 120 - ColumnGap;
        Label(row, caption, 0, 0, controlX - TextPadding, 60);
        control = Node(row, "Control", controlX, 1, 420, 58);
        value = Label(row, "", width - 120, 0, 120, 60, name: "Value");
        value.alignment = TextAlignmentOptions.MidlineRight;
        return row;
    }

    internal void Toggle(RectTransform parent, float x, float y, bool on, Action<bool> changed)
    {
        GMMenuButton yes = null, off = null;
        yes = Button(parent, "ON", x, y, 210, () => Set(true), tab: true, compact: true);
        off = Button(parent, "OFF", x + 210, y, 210, () => Set(false), tab: true, compact: true);
        yes.SetPicked(on);
        off.SetPicked(!on);
        void Set(bool value)
        {
            yes.SetPicked(value);
            off.SetPicked(!value);
            changed(value);
        }
    }

    internal GMMenuButton Dropdown(RectTransform window, float x, float y, float width, IReadOnlyList<string> values,
        int selected, Sprite downArrow, Action<int> changed)
    {
        if (values.Count == 0) throw new ArgumentException("A dropdown requires at least one choice.", nameof(values));
        float height = 60 * values.Count + 56;
        var list = Panel(window, "Choices", x, y + ButtonHeight + height <= window.rect.height - 36 ? y + ButtonHeight : y - height,
            width, height);
        Hit(list);
        list.gameObject.SetActive(false);
        var button = Button(window, values[selected], x, y, width, () =>
        {
            list.SetAsLastSibling();
            list.gameObject.SetActive(!list.gameObject.activeSelf);
        });
        Picture((RectTransform)button.transform, downArrow, width - 45, 16, 26, 26, PlateTrim);
        var marks = new Image[values.Count];
        for (int i = 0; i < values.Count; i++)
        {
            int choice = i;
            var row = Button(list, values[i], 32, 28 + 60 * i, width - 64, () =>
            {
                marks[selected].enabled = false;
                selected = choice;
                marks[selected].enabled = true;
                button.SetCaption(values[selected]);
                list.gameObject.SetActive(false);
                button.Select();
                changed(selected);
            }, height: 60, tab: true, compact: true);
            marks[i] = Picture((RectTransform)row.transform, Art.pip, 12, 21, 18, 18, Gold);
            marks[i].enabled = i == selected;
        }
        return button;
    }
}

internal sealed class GMMenuButton : Button
{
    Image icon;
    TMP_Text label;
    Image rim, backing, glow, key;
    Sprite enter, gamepad;
    RectTransform stockRect;
    Animator stockAnimator;
    AnimationTriggers stockTriggers;
    bool tab, picked, iconAfterLabel;
    bool showingKey, padKey;
    static GMMenuButton hoveredPlate;
    bool pointerSelection, manualFocus;
    string lastTrigger;
    float labelY, pressUntil;
    SelectionState state;

    internal void Bind(Button stock, TMP_Text text, bool railCell, Image glyph, bool trailingIcon)
    {
        if (stock)
        {
            stockRect = (RectTransform)stock.transform;
            stockAnimator = stock.GetComponent<Animator>();
            stockTriggers = stock.animationTriggers;
            if (stockAnimator) stockAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
        }
        label = text;
        tab = railCell;
        icon = glyph;
        iconAfterLabel = trailingIcon;
        LayoutCaption();
        labelY = label.rectTransform.anchoredPosition.y;
        Paint();
    }

    internal void BindPlate(Image frame, Image fill, Image focusGlow, Image keyCap, Sprite padCap)
    {
        rim = frame;
        backing = fill;
        glow = focusGlow;
        key = keyCap;
        enter = key.sprite;
        gamepad = padCap;
        Paint();
    }

    void LateUpdate()
    {
        if (showingKey && padKey != (GameInput.UsingGamepad && gamepad)) Paint();
        if (pressUntil > 0f && Time.unscaledTime >= pressUntil)
        {
            pressUntil = 0f;
            Paint();
        }
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        lastTrigger = null;
        pointerSelection = false;
        pressUntil = 0f;
        Paint();
    }

    // review R3 (2026-12-09): a pointer selection anchors navigation but stops lighting the plate on exit.
    public override void OnPointerEnter(PointerEventData eventData)
    {
        if (rim && IsInteractable())
        {
            var previous = hoveredPlate;
            hoveredPlate = this;
            if (previous && previous != this) previous.Paint();
            pointerSelection = true;
            var system = EventSystem.current;
            if (system && !system.alreadySelecting)
                system.SetSelectedGameObject(navigation.mode == Navigation.Mode.None ? null : gameObject, eventData);
        }
        base.OnPointerEnter(eventData);
        if (rim) Paint();
    }

    public override void OnPointerExit(PointerEventData eventData)
    {
        if (hoveredPlate == this) hoveredPlate = null;
        base.OnPointerExit(eventData);
        if (rim) Paint();
    }

    public override void OnPointerDown(PointerEventData eventData)
    {
        if (rim && eventData.button == PointerEventData.InputButton.Left) pointerSelection = true;
        base.OnPointerDown(eventData);
    }

    public override void OnSelect(BaseEventData eventData)
    {
        if (rim)
        {
            pointerSelection = eventData is PointerEventData;
            ClearOtherPlateHover();
        }
        base.OnSelect(eventData);
    }

    public override void OnDeselect(BaseEventData eventData)
    {
        if (hoveredPlate == this && eventData is not PointerEventData) hoveredPlate = null;
        base.OnDeselect(eventData);
    }

    public override void OnMove(AxisEventData eventData)
    {
        if (rim) pointerSelection = false;
        base.OnMove(eventData);
        if (rim) Paint();
    }

    public override void OnSubmit(BaseEventData eventData)
    {
        if (rim) pointerSelection = false;
        base.OnSubmit(eventData);
    }

    public override void Select()
    {
        if (rim) pointerSelection = false;
        base.Select();
        if (rim) Paint();
    }

    protected override void OnDisable()
    {
        if (hoveredPlate == this) hoveredPlate = null;
        base.OnDisable();
    }

    internal TMP_Text Caption => label;
    internal bool UsesPlate => rim;

    internal void SetPicked(bool active) { picked = active; Paint(); }
    internal void SetFocusHighlight(bool active)
    {
        manualFocus = active;
        if (active) ClearOtherPlateHover();
        Paint();
    }

    void ClearOtherPlateHover()
    {
        var previous = hoveredPlate;
        if (!previous || previous == this) return;
        hoveredPlate = null;
        previous.Paint();
    }
    internal void SetCaption(string text)
    {
        label.text = text;
        LayoutCaption();
        Paint();
    }

    void LayoutCaption()
    {
        var rect = (RectTransform)transform;
        if (stockRect)
        {
            stockRect.anchorMin = stockRect.anchorMax = stockRect.pivot = Vector2.one * .5f;
            stockRect.anchoredPosition = Vector2.zero;
            stockRect.localScale = Vector3.one * .5f;
            stockRect.sizeDelta = rect.rect.size * 2;
        }
        var content = (RectTransform)label.transform.parent;
        if (rim)
        {
            float w = rect.rect.width, h = rect.rect.height;
            float cap = h * .58f;
            float keyWidth = padKey ? cap : cap * 1.34f;
            float inset = Mathf.Min(h * .45f, w * .14f);
            GMBuildSheet.TL(glow.rectTransform, -50, -30, w + 100, h + 60);
            GMBuildSheet.TL(key.rectTransform, inset, (h - cap) / 2, keyWidth, cap);
            float left = showingKey ? keyWidth + 8 : 0;
            GMBuildSheet.TL(content, left, 0, w - left, h);
        }
        if (icon)
            GMMenuStyle.LayoutIconLabel(content, label, icon.rectTransform, 12, iconAfterLabel);
        else
        {
            GMBuildSheet.TL(label.rectTransform, 12, 0, content.rect.width - 24, content.rect.height);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Min(18, label.fontSizeMax);
        }
        if (rim) label.overflowMode = TextOverflowModes.Ellipsis;
    }
    internal void SetLabelTop(float y) { labelY = -y; Paint(); }
    protected override void DoStateTransition(SelectionState next, bool instant)
    {
        state = next;
        if (rim && next == SelectionState.Pressed) pressUntil = Time.unscaledTime + .08f;
        Paint();
    }

    void Paint()
    {
        if (!label) return;
        bool disabled = !interactable || state == SelectionState.Disabled;
        bool pressed = !disabled && (state == SelectionState.Pressed || Time.unscaledTime < pressUntil);
        bool pointed = state is SelectionState.Highlighted or SelectionState.Selected;
        if (rim)
        {
            pointed = hoveredPlate == this || manualFocus || state == SelectionState.Selected && !pointerSelection;
            bool hot = !disabled && pointed;
            rim.color = disabled ? new Color(.55f, .55f, .55f) :
                hot ? GMMenuStyle.Gold : picked ? GMMenuStyle.Bronze : Color.white;
            backing.color = disabled ? new Color32(27, 28, 31, 255) :
                pressed ? new Color32(50, 36, 15, 255) : hot ? new Color32(74, 53, 19, 255) : new Color32(28, 35, 43, 255);
            glow.color = GMMenuStyle.WithAlpha(GMMenuStyle.Gold, hot ? .42f : 0f);
            ((RectTransform)rim.transform.parent).anchoredPosition = pressed ? Vector2.down * 2 : Vector2.zero;
            bool showKey = hot && ((RectTransform)transform).rect.width >= 160;
            bool usePad = GameInput.UsingGamepad && gamepad;
            if (showingKey != showKey || padKey != usePad)
            {
                showingKey = showKey;
                padKey = usePad;
                key.sprite = padKey ? gamepad : enter;
                LayoutCaption();
            }
            key.enabled = showKey && key.sprite;
        }
        if (stockAnimator && stockAnimator.isActiveAndEnabled && stockTriggers != null)
        {
            var trigger = disabled ? stockTriggers.disabledTrigger : pressed ? stockTriggers.pressedTrigger :
                picked || state == SelectionState.Selected ? stockTriggers.selectedTrigger :
                pointed ? stockTriggers.highlightedTrigger : stockTriggers.normalTrigger;
            if (trigger != lastTrigger)
            {
                if (!string.IsNullOrEmpty(lastTrigger)) stockAnimator.ResetTrigger(lastTrigger);
                stockAnimator.SetTrigger(trigger);
                lastTrigger = trigger;
            }
        }
        label.color = rim ? disabled ? new Color32(107, 106, 105, 255) : GMMenuStyle.Parchment :
            disabled ? GMMenuStyle.WithAlpha(GMMenuStyle.Muted, .6f) :
            tab && !picked && !pointed && !pressed ? GMMenuStyle.Muted : GMMenuStyle.Parchment;
        if (icon)
            icon.color = GMMenuStyle.SpriteInk(icon.sprite, disabled ? GMMenuStyle.WithAlpha(GMMenuStyle.Muted, .6f) :
                picked || pointed || pressed ? GMMenuStyle.Gold : tab ? GMMenuStyle.Muted : GMMenuStyle.Bronze);
        var position = label.rectTransform.anchoredPosition;
        position.y = labelY - (pressed && !rim ? 2 : 0);
        label.rectTransform.anchoredPosition = position;
        if (icon)
        {
            var glyph = icon.rectTransform;
            glyph.anchoredPosition = new Vector2(glyph.anchoredPosition.x,
                position.y - (label.rectTransform.rect.height - glyph.rect.height) / 2);
        }
    }
}

internal sealed class GMMenuHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    internal Action Enter, Exit;
    public void OnPointerEnter(PointerEventData eventData) => Enter?.Invoke();
    public void OnPointerExit(PointerEventData eventData) => Exit?.Invoke();
}
