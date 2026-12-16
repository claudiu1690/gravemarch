using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed partial class GMMenuStyle
{
    // The existing HUD and prefab are authored at twice the menu reference size.
    internal static RectTransform Reference(Transform parent, string name, float width = 1920, float height = 1080)
    {
        var rect = Node(parent, name, 0, 0, width, height);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
        rect.anchoredPosition = Vector2.zero;
        rect.localScale = Vector3.one * 2;
        return rect;
    }

    internal Image Surface(RectTransform rect, bool window = false, Color? backing = null)
    {
        var tint = backing ?? (window ? Iron : InsetIron);
        var inside = FillArea(rect, window ? WindowInnerEdge : PanelInnerEdge, window ? OuterTrimScale : PanelTrimScale, tint);
        var fill = Layer(inside, window ? Art.oak : Art.plateBack, tint,
            true, window ? 2 : PanelTrimScale);
        Grain(inside, 0);
        Layer(rect, window ? Art.frame : Art.plate, IronTrim, true, window ? OuterTrimScale : PanelTrimScale);
        return fill;
    }

    internal void Restyle(TMP_Text text, float size, Color ink, bool heading = false)
    {
        if (!text) return;
        var font = heading ? display : body;
        if (font)
        {
            if (text.font != font)
            {
                text.font = font;
                text.fontSharedMaterial = Dressing.TextPreset(font);
            }
        }
        text.fontStyle = FontStyles.Normal;
        text.characterSpacing = 0;
        text.enableAutoSizing = false;
        text.fontSize = text.fontSizeMax = text.fontSizeMin = size;
        text.color = ink;
        text.margin = Vector4.zero;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
    }

    internal static float TextHeight(TMP_Text text, float width, float minimum = 0)
    {
        float height = Mathf.Max(minimum, Mathf.Ceil(text.GetPreferredValues(text.text, width, Mathf.Infinity).y) + 8);
        text.rectTransform.sizeDelta = new Vector2(width, height);
        return height;
    }

    internal static string StatValue(GMStatLine row, Color? muted = null, Color? positive = null) => string.IsNullOrEmpty(row.next) ? row.now :
        (string.IsNullOrEmpty(row.now) ? "" : Ink(row.now, muted ?? Muted) + "  →  ") + Ink(row.next, positive ?? Positive);

    internal static void HideChildren(Transform parent)
    {
        foreach (Transform child in parent) child.gameObject.SetActive(false);
    }

}
