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
        Action<string> showReason = null, bool compact = false, Piece? icon = null, bool verticalMenu = false,
        bool dressed = false)
    {
        dressed |= icon.HasValue;
        var rect = Node(parent, text, x, y, width, height);
        Hit(rect);
        var button = rect.gameObject.AddComponent<GMMenuButton>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.transition = Selectable.Transition.None;
        var back = Layer(rect, Art.plateBack, Iron, true, BarTrimScale);
        Image wash = null, bloom = null, glyph = null;
        if (dressed)
        {
            back.material = Dressing.MaterialFor(Finish.Neutral);
            if (verticalMenu || tab || primary) wash = SelectionWash(rect, out bloom);
        }
        var rim = Edge(rect, tab ? IronTrim : PlateTrim);
        var focus = Edge(rect, Gold);
        if (dressed) rim.material = focus.material = Dressing.MaterialFor(Finish.Neutral);
        bool displayTitle = tab && !compact;
        float labelSize = displayTitle ? PanelTitleSize : primary && (!icon.HasValue || height >= 72) ? BodySize : CaptionSize;
        var label = Label(rect, text, 26, 0, width - 52, height, labelSize,
            center: true, heading: displayTitle);
        if (icon.HasValue)
        {
            if (verticalMenu) label.fontSize = label.fontSizeMax = BodySize;
            float size = height >= 72 ? 36 : 30;
            glyph = Dress(rect, icon.Value, 0, 0, size, size, tab ? Muted : Bronze);
        }
        button.Bind(back, rim, focus, label, tab, primary, glyph, wash, bloom, verticalMenu, icon == Piece.Next);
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

    // Settings rows keep their existing Slider behavior and references.
    internal void SkinSlider(Slider slider, Image rail, Image fill, Image handle)
    {
        rail.color = Track;
        fill.color = Bronze;
        handle.sprite = Art.pip;
        handle.color = Color.white;
        handle.rectTransform.sizeDelta = new Vector2(36, 36);
        handle.preserveAspect = true;
        slider.targetGraphic = handle;
        slider.transition = Selectable.Transition.ColorTint;
        var colors = slider.colors;
        colors.normalColor = PlateTrim;
        colors.highlightedColor = colors.selectedColor = colors.pressedColor = Gold;
        colors.disabledColor = Disabled;
        slider.colors = colors;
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
    Image back, rim, focus, icon, wash, bloom;
    TMP_Text label;
    bool tab, picked, primary, verticalMenu, iconAfterLabel;
    float labelY;
    SelectionState state;

    internal void Bind(Image surface, Image edge, Image hover, TMP_Text text, bool railCell, bool main,
        Image glyph, Image glow, Image flare, bool list, bool trailingIcon)
    {
        back = surface;
        rim = edge;
        focus = hover;
        label = text;
        tab = railCell;
        primary = main;
        icon = glyph;
        wash = glow;
        bloom = flare;
        verticalMenu = list;
        iconAfterLabel = trailingIcon;
        LayoutCaption();
        labelY = label.rectTransform.anchoredPosition.y;
        Paint();
    }

    internal void SetPicked(bool active) { picked = active; Paint(); }
    internal void SetCaption(string text)
    {
        label.text = text;
        LayoutCaption();
        Paint();
    }

    void LayoutCaption()
    {
        if (icon)
            GMMenuStyle.LayoutIconLabel((RectTransform)transform, label, icon.rectTransform, 12, iconAfterLabel);
    }
    internal void SetLabelTop(float y) { labelY = -y; Paint(); }
    protected override void DoStateTransition(SelectionState next, bool instant)
    {
        state = next;
        Paint();
    }

    void Paint()
    {
        if (!back) return;
        bool disabled = !interactable || state == SelectionState.Disabled;
        bool pressed = state == SelectionState.Pressed;
        bool pointed = state is SelectionState.Highlighted or SelectionState.Selected;
        back.enabled = rim.enabled = !tab || picked || pointed || pressed;
        back.color = disabled || pressed ? GMMenuStyle.InsetIron :
            verticalMenu ? GMMenuStyle.WithAlpha(GMMenuStyle.Iron, .92f) : GMMenuStyle.Iron;
        rim.color = disabled ? GMMenuStyle.Disabled : pressed ? GMMenuStyle.Bronze :
            tab ? GMMenuStyle.IronTrim : GMMenuStyle.PlateTrim;
        focus.enabled = !disabled && !pressed && (picked || primary || pointed && !tab && !verticalMenu);
        label.color = disabled ? GMMenuStyle.WithAlpha(GMMenuStyle.Muted, .6f) :
            tab && !picked && !pointed && !pressed ? GMMenuStyle.Muted : GMMenuStyle.Parchment;
        if (icon)
            icon.color = disabled ? GMMenuStyle.WithAlpha(GMMenuStyle.Muted, .6f) :
                picked || pointed && !tab && !verticalMenu || pressed ? GMMenuStyle.Gold :
                tab ? GMMenuStyle.Muted : GMMenuStyle.Bronze;
        if (wash)
        {
            float strength = disabled ? 0 : picked ? 1 : primary ? .5f : 0;
            wash.enabled = strength > 0;
            wash.color = GMMenuStyle.WithAlpha(GMMenuStyle.Ember, .22f * strength);
            if (bloom)
            {
                bloom.enabled = wash.enabled;
                bloom.color = GMMenuStyle.WithAlpha(GMMenuStyle.Ember, .1f * strength);
            }
        }
        var position = label.rectTransform.anchoredPosition;
        position.y = labelY - (pressed ? 2 : 0);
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
