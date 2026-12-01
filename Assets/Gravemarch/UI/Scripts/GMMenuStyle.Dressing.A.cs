using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuDressingArt;

internal sealed partial class GMMenuStyle
{
    internal const float DressedBodyTop = 118;
    internal const float DressedFooterHeight = 126;

    internal RectTransform DressedMedium(Transform parent, Canvas canvas, string title, float titleWidth,
        float height, Piece icon, bool crown = true, float crest = 0, bool foot = true, bool footer = true,
        float width = 1100, float corners = 72)
    {
        var shade = Node(parent, title + " shade", 0, 0, 0, 0);
        Stretch(shade);
        Shade(shade);
        var window = DressedWindow(shade, title + " window", new Vector2(width, height));
        FitMenu(window, canvas);
        float marginY = (1080 - height) / 2;
        FrameOrnaments(window, corners, (1920 - width) / 2, marginY, (1920 - width) / 2, marginY,
            crest: crest, crown: crown, foot: foot);
        DressedTitle(window, title, LeftColumn, 16, titleWidth, 66, icon);
        BrassRule(window, width / 2, 96, 720, 24);
        if (footer) Rule(window, LeftColumn, height - 99, width - 2 * LeftColumn);
        return window;
    }

    internal void FitDressedAction(GMMenuButton button, bool trailing = false)
    {
        var rect = (RectTransform)button.transform;
        var label = button.GetComponentInChildren<TMP_Text>(true);
        float glyphSize = rect.rect.height >= 72 ? 36 : 30;
        float width = ActionWidth(label, glyphSize);
        float x = rect.anchoredPosition.x;
        TLAction(button, trailing ? x + rect.rect.width - width : x, -rect.anchoredPosition.y, width);
    }

    internal GMMenuButton DressedAction(RectTransform parent, string text, float x, float y, float width,
        Action action, Piece? icon, float height = ButtonHeight, bool primary = false, bool toggle = false)
    {
        var button = Button(parent, text, x, y, width, action, height, primary, tab: toggle, compact: toggle,
            icon: icon, dressed: true);
        button.GetComponentInChildren<TMP_Text>(true).fontSizeMin = 18;
        return button;
    }

    static float ActionWidth(TMP_Text label, float glyphSize)
    {
        label.enableAutoSizing = false;
        label.fontSize = label.fontSizeMax;
        return Mathf.Ceil(label.GetPreferredValues(label.text).x) + 8 + glyphSize + 12 + 80;
    }

    static void TLAction(GMMenuButton button, float x, float y, float width)
    {
        var rect = (RectTransform)button.transform;
        GMBuildSheet.TL(rect, x, y, width, rect.rect.height);
        button.SetCaption(button.GetComponentInChildren<TMP_Text>(true).text);
    }

    internal GMMenuButton DressedQuitDialog(Transform parent, Canvas canvas, string title, string message,
        string stayLabel, Piece stayIcon, Action stay, Action quit, out RectTransform shade, out GMMenuButton leave)
    {
        shade = Node(parent, title + " dialog shade", 0, 0, 0, 0);
        Stretch(shade);
        Shade(shade);
        const float messageTop = 150;
        float innerWidth = Small.x - 2 * LeftColumn;
        var window = DressedWindow(shade, title + " dialog", Small);
        var copy = Label(window, message, LeftColumn, messageTop, innerWidth, 76, center: true);
        float copyHeight = Mathf.Max(76, Mathf.Ceil(copy.GetPreferredValues(message, innerWidth, 0).y) + 24);
        copy.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, copyHeight);
        float height = Small.y + copyHeight - 76;
        window.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        FitMenu(window, canvas);
        float top = (1080 - height) / 2;
        FrameOrnaments(window, 56, (1920 - Small.x) / 2, top, (1920 - Small.x) / 2, top, crown: true, foot: false);
        DressedTitle(window, title, LeftColumn, 24, 304, 84, Piece.Quit);
        BrassRule(window, Small.x / 2, 120, 600, 24);
        float y = height - ButtonHeight - 48;
        var safe = DressedAction(window, stayLabel, 0, y, 270, stay, stayIcon, primary: true);
        leave = DressedAction(window, title, 0, y, 270, quit, Piece.Quit);
        float width = Mathf.Max(ActionWidth(safe.GetComponentInChildren<TMP_Text>(true), 30),
            ActionWidth(leave.GetComponentInChildren<TMP_Text>(true), 30));
        const float gap = 20;
        float left = (Small.x - 2 * width - gap) / 2;
        TLAction(safe, left, y, width);
        TLAction(leave, left + width + gap, y, width);
        Navigate(safe, null, leave, null, null);
        Navigate(leave, safe, null, null, null);
        return safe;
    }

    internal RectTransform DressedStoryPlate(Transform parent, string text, float width, bool loading = false)
    {
        const float crownHeight = 90, textTop = crownHeight / 2 + TextPadding;
        const float textHeight = WindowTitleSize + 12, height = textTop + textHeight + TextPadding;
        var plate = Node(parent, text + " caption", 0, 0, width, height);
        plate.gameObject.AddComponent<GMMenuDressingWindow>();
        Dress(plate, Piece.Glow, -.2f * width, -42, 1.4f * width, height + 84,
            WithAlpha(TitleShade, .45f), stretch: true);
        DressedLayer(plate, null, Iron);
        DressedLayer(plate, Art.plateBack, Iron, true, BarTrimScale);
        DressedLayer(plate, Art.plate, IronTrim, true, BarTrimScale);
        var crown = Dress(plate, Piece.Crown, (width - 180) / 2, -crownHeight / 2, 180, crownHeight, IronTrim);
        Mark(crown.rectTransform, GMMenuOrnament.Top);
        if (loading)
        {
            const float flagSize = 34, inset = TextPadding + flagSize + IconGap;
            var label = Label(plate, text, inset, (height - textHeight) / 2, width - 2 * inset, textHeight,
                WindowTitleSize, center: true, heading: true);
            label.alignment = TextAlignmentOptions.MidlineGeoAligned;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            float textWidth = Mathf.Min(label.GetPreferredValues(text).x, label.rectTransform.rect.width);
            Dress(plate, Piece.Flag, (width - textWidth) / 2 - IconGap - flagSize,
                (height - flagSize) / 2, flagSize, flagSize, Brass);
            label.enableAutoSizing = true;
        }
        else Label(plate, text, TextPadding, textTop, width - 2 * TextPadding, textHeight,
            WindowTitleSize, center: true, heading: true);
        BrassRule(plate, width / 2, height + 14, width * .8f, 24);
        return plate;
    }

    internal Image NeutralPicture(RectTransform parent, Sprite sprite, float x, float y, float size, Color ink)
    {
        var image = Picture(parent, sprite, x, y, size, size, ink);
        image.material = Dressing.MaterialFor(Finish.Neutral);
        return image;
    }

    internal void Neutralize(Transform group)
    {
        foreach (var image in group.GetComponentsInChildren<Image>(true))
            if (image.sprite) image.material = Dressing.MaterialFor(Finish.Neutral);
    }

}
