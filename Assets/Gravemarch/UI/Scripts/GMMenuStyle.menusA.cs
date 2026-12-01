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
        Hit(control);
        var slider = control.gameObject.AddComponent<Slider>();
        var track = Inset(control, "Slider track", 18, 22, control.rect.width - 36, 14);
        var rail = Layer(track, Art.plateBack, Track, true, BarTrimScale);
        var fillArea = Node(track, "Fill area", 0, 0, track.rect.width, track.rect.height);
        var fill = Layer(fillArea, Art.plateBack, Bronze, true, BarTrimScale);
        var handleArea = Node(control, "Handle travel", 18, 0, control.rect.width - 36, 58);
        var handle = Picture(handleArea, Art.pip, 0, 0, 36, 36, PlateTrim);
        // The Slider drives the horizontal anchors. Keep the diamond centred on those anchors.
        var rect = handle.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0, .5f);
        rect.pivot = Vector2.one * .5f;
        rect.anchoredPosition = Vector2.zero;
        slider.fillRect = fill.rectTransform;
        slider.handleRect = rect;
        SkinSlider(slider, rail, fill, handle);
        slider.SetValueWithoutNotify(initial);
        return slider;
    }

    internal Button PickerArrow(RectTransform parent, string name, float x, float y, bool next)
    {
        var button = Button(parent, "", x, y, ButtonHeight, () => { });
        button.name = name;
        var rect = (RectTransform)button.transform;
        if (StepArrow)
        {
            var arrow = Arrow(rect, 16, 16, 26, PlateTrim, next ? 0 : 180);
            Hook(rect, EventTriggerType.PointerEnter, _ => arrow.color = Gold);
            Hook(rect, EventTriggerType.PointerExit, _ => arrow.color = PlateTrim);
            Hook(rect, EventTriggerType.Select, _ => arrow.color = Gold);
            Hook(rect, EventTriggerType.Deselect, _ => arrow.color = PlateTrim);
        }
        else Label(rect, next ? ">" : "<", 0, 0, 58, 58, center: true);
        return button;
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
