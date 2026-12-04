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
        Button stock = null;
        Image glyph = null;
        var prefab = Dressing.ButtonPrefab(verticalMenu, primary);
        if (prefab)
        {
            stock = UnityEngine.Object.Instantiate(prefab, rect, false).GetComponent<Button>();
            stock.enabled = false; // The surrounding GM button owns navigation and the action.
            foreach (var graphic in stock.GetComponentsInChildren<Graphic>(true))
            {
                graphic.raycastTarget = false;
                if (graphic is TMP_Text) graphic.gameObject.SetActive(false);
            }
            if (!verticalMenu && stock.transform.Find("Content") is RectTransform content)
            {
                foreach (var layout in content.GetComponents<Behaviour>())
                    if (layout is LayoutGroup or ContentSizeFitter) layout.enabled = false;
                Stretch(content);
                content.offsetMin = new Vector2(22, 38);
                content.offsetMax = new Vector2(-22, -38);
            }
        }
        else Bar(rect, PlateTrim);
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
        button.Bind(stock, label, tab, glyph, icon == Piece.Next);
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
    RectTransform stockRect;
    Animator stockAnimator;
    AnimationTriggers stockTriggers;
    bool tab, picked, iconAfterLabel;
    string lastTrigger;
    float labelY;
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

    protected override void OnEnable()
    {
        base.OnEnable();
        lastTrigger = null;
        Paint();
    }

    internal TMP_Text Caption => label;

    internal void SetPicked(bool active) { picked = active; Paint(); }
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
        if (icon)
            GMMenuStyle.LayoutIconLabel(rect, label, icon.rectTransform, 12, iconAfterLabel);
        else
        {
            GMBuildSheet.TL(label.rectTransform, 12, 0, rect.rect.width - 24, rect.rect.height);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Min(18, label.fontSizeMax);
        }
    }
    internal void SetLabelTop(float y) { labelY = -y; Paint(); }
    protected override void DoStateTransition(SelectionState next, bool instant)
    {
        state = next;
        Paint();
    }

    void Paint()
    {
        if (!label) return;
        bool disabled = !interactable || state == SelectionState.Disabled;
        bool pressed = state == SelectionState.Pressed;
        bool pointed = state is SelectionState.Highlighted or SelectionState.Selected;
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
        label.color = disabled ? GMMenuStyle.WithAlpha(GMMenuStyle.Muted, .6f) :
            tab && !picked && !pointed && !pressed ? GMMenuStyle.Muted : GMMenuStyle.Parchment;
        if (icon)
            icon.color = GMMenuStyle.SpriteInk(icon.sprite, disabled ? GMMenuStyle.WithAlpha(GMMenuStyle.Muted, .6f) :
                picked || pointed || pressed ? GMMenuStyle.Gold : tab ? GMMenuStyle.Muted : GMMenuStyle.Bronze);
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
