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
        var fill = Layer(rect, window ? Art.oak : Art.plateBack, backing ?? (window ? Iron : InsetIron),
            true, window ? 2 : PanelTrimScale);
        Grain(rect, window ? 18 : 10);
        Layer(rect, window ? Art.frame : Art.plate, IronTrim, true, window ? OuterTrimScale : PanelTrimScale);
        return fill;
    }

    internal void Restyle(TMP_Text text, float size, Color ink, bool heading = false)
    {
        if (!text) return;
        var font = heading ? display : body;
        if (font)
        {
            text.font = font;
            text.fontSharedMaterial = font.material;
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

    internal static string StatValue(GMStatLine row) => string.IsNullOrEmpty(row.next) ? row.now :
        (string.IsNullOrEmpty(row.now) ? "" : Ink(row.now, Muted) + "  →  ") + Ink(row.next, Positive);

    internal static void HideChildren(Transform parent)
    {
        foreach (Transform child in parent) child.gameObject.SetActive(false);
    }

    internal void RestyleBar(Image image, float nativeScale = 1)
    {
        if (!image) return;
        image.sprite = Art.plateBack;
        image.material = null;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = BarTrimScale / nativeScale;
        image.color = Iron;
        var edge = Edge(image.rectTransform, IronTrim, BarTrimScale / nativeScale);
        edge.transform.SetAsFirstSibling();
    }
}
