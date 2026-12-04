using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed partial class GMMenuStyle
{
    internal RectTransform MenuWindow(Transform parent, Canvas canvas, string title, float titleWidth, Vector2 size)
    {
        var shade = Node(parent, title + " shade", 0, 0, 0, 0);
        Stretch(shade);
        Shade(shade);
        var window = Window(shade, title + " window", size);
        FitMenu(window, canvas);
        Title(window, title, LeftColumn, 16, titleWidth, 76, WindowTitleSize);
        Rule(window, LeftColumn, 93, size.x - 2 * LeftColumn);
        Rule(window, LeftColumn, size.y - 98, size.x - 2 * LeftColumn);
        return window;
    }

    internal static void FitMenu(RectTransform reference, Canvas canvas)
    {
        reference.gameObject.AddComponent<GMMenuFit>().Bind(reference, canvas);
    }

    internal static void HidePrefabChildren(Transform parent)
    {
        foreach (Transform child in parent) child.gameObject.SetActive(false);
    }

    internal static void Navigate(Selectable from, Selectable left, Selectable right, Selectable up, Selectable down)
    {
        from.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit, selectOnLeft = left, selectOnRight = right,
            selectOnUp = up, selectOnDown = down
        };
    }

    internal Slider MenuSlider(RectTransform control, float initial)
    {
        var slider = Object.Instantiate(Dressing.SliderPrefab, control, false).GetComponent<Slider>();
        var rect = (RectTransform)slider.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one * .5f;
        rect.sizeDelta = new Vector2(control.rect.width * 2 - 20, 40);
        slider.minValue = 0;
        slider.maxValue = 1;
        slider.wholeNumbers = false;
        slider.SetValueWithoutNotify(initial);
        return slider;
    }

    internal Button PickerArrow(RectTransform parent, string name, float x, float y, bool next)
    {
        var control = Node(parent, name, x, y, ButtonHeight, ButtonHeight);
        var button = Object.Instantiate(Dressing.ArrowPrefab(next), control, false).GetComponent<Button>();
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
        rect.anchoredPosition = Vector2.zero;
        float longest = Mathf.Max(rect.rect.width, rect.rect.height);
        if (longest > 0) rect.localScale = Vector3.one * (ButtonHeight / longest);
        if (button.TryGetComponent<Animator>(out var animator)) animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        return button;
    }

    internal (Toggle on, Toggle off) MenuTogglePair(RectTransform control)
    {
        var row = Object.Instantiate(Dressing.ToggleRowPrefab, control, false);
        var group = (RectTransform)row.transform.Find("Content/Toggle_Group");
        group.SetParent(control, false);
        group.anchorMin = group.anchorMax = group.pivot = Vector2.one * .5f;
        group.anchoredPosition = Vector2.zero;
        group.localScale = Vector3.one * .5f;
        group.sizeDelta = new Vector2(control.rect.width * 2, 96);
        row.SetActive(false);
        Object.Destroy(row);
        foreach (var animator in group.GetComponentsInChildren<Animator>(true))
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        var on = group.Find("Toggle_00").GetComponent<Toggle>();
        var off = group.Find("Toggle_01").GetComponent<Toggle>();
        return (on, off);
    }

    internal TMP_InputField MenuInput(RectTransform parent, float x, float y, float width, int limit)
    {
        const float height = 74;
        var rect = Node(parent, "Name input", x, y, width, height);
        Hit(rect);
        Bar(rect, PlateTrim, InsetIron);
        var focus = Edge(rect, Gold);
        focus.enabled = false;
        const float pad = 16, textInset = 18;
        var input = rect.gameObject.AddComponent<TMP_InputField>();
        var area = Node(rect, "Text viewport", pad, 0, width - 2 * pad, height);
        area.gameObject.AddComponent<RectMask2D>();
        var hint = Label(area, "Enter a name", textInset, 0, area.rect.width - 2 * textInset, height, color: Muted);
        var text = Label(area, "", textInset, 0, area.rect.width - 2 * textInset, height, name: "Entered name");
        text.richText = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        input.textViewport = area;
        input.textComponent = text;
        input.placeholder = hint;
        input.characterLimit = limit;
        input.richText = false;
        input.caretColor = Gold;
        input.customCaretColor = true;
        input.selectionColor = WithAlpha(Gold, .32f);
        input.targetGraphic = rect.GetComponent<Image>();
        input.transition = Selectable.Transition.None;
        Hook(rect, EventTriggerType.Select, _ => focus.enabled = true);
        Hook(rect, EventTriggerType.Deselect, _ => focus.enabled = false);
        return input;
    }
}

internal sealed class GMMenuFit : MonoBehaviour
{
    RectTransform reference;
    Canvas canvas;

    internal void Bind(RectTransform target, Canvas owner)
    {
        reference = target;
        canvas = owner;
        LateUpdate();
    }

    void LateUpdate()
    {
        if (!canvas || canvas.scaleFactor <= 0 || canvas.pixelRect.height <= 0) return;
        float scale = GMMenuStyle.Scale(canvas);
        if (!Mathf.Approximately(reference.localScale.x, scale)) reference.localScale = Vector3.one * scale;
    }
}
