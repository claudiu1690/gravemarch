using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuDressingArt;

internal sealed partial class GMMenuStyle
{
    internal static readonly Color Ember = new Color32(226, 128, 52, 255), Brass = new Color32(196, 154, 92, 255),
        Cloth = new Color32(62, 44, 28, 255), Bone = new Color32(222, 212, 190, 255);
    static readonly Color BayCloth = new Color32(35, 26, 18, 255);
    internal static readonly Color TitleShade = new Color32(8, 10, 14, 255);
    internal const float TitleSkullOverhang = 79;
    GMMenuDressingArt dressing;
    internal GMMenuDressingArt Dressing => dressing ? dressing : dressing = GMMenuDressingArt.Load();

    internal Image Dress(Transform parent, Piece piece, float x, float y, float w, float h, Color tint,
        bool stretch = false, bool flip = false, Finish finish = Finish.Neutral)
    {
        var sprite = Dressing[piece];
        var image = Picture(parent, sprite, x, y, w, h, tint);
        if (finish == Finish.Additive) image.material = Dressing.EffectMaterial(piece);
        image.preserveAspect = !stretch;
        if (flip)
        {
            image.rectTransform.localScale = new Vector3(-1, 1, 1);
            image.rectTransform.anchoredPosition += Vector2.right * w;
        }
        return image;
    }

    internal RectTransform DressedWindow(Transform parent, string name, Vector2 size)
    {
        var rect = Window(parent, name, size);
        rect.gameObject.AddComponent<GMMenuDressingWindow>();
        return rect;
    }

    internal RectTransform DressedTitle(Transform parent, string text, float x, float y, float width,
        float height, Piece icon, Color? ink = null)
    {
        var plate = Node(parent, text + " title plate", x, y, width + 48, height);
        Bar(plate, IronTrim);
        var label = Label(plate, text, 0, 0, width + 48, height, WindowTitleSize, heading: true, center: true);
        var glyph = Dress(plate, icon, 0, 0, 34, 34, ink ?? Brass);
        LayoutIconLabel(plate, label, glyph.rectTransform, IconGap);
        return plate;
    }

    internal static void LayoutIconLabel(RectTransform plate, TMP_Text label, RectTransform icon, float gap, bool trailing = false)
    {
        label.textWrappingMode = TextWrappingModes.NoWrap;
        // The string overload parses newly assigned text before its first canvas rebuild.
        // Reserve room for glyph overhang and the font material's padding.
        label.enableAutoSizing = false;
        label.fontSize = label.fontSizeMax;
        float iconWidth = icon.rect.width;
        float preferredWidth = Mathf.Ceil(label.GetPreferredValues(label.text).x) + 8;
        float available = plate.rect.width - 2 * TextPadding - gap - iconWidth;
        float labelWidth = Mathf.Min(preferredWidth, available);
        label.enableAutoSizing = true;
        float left = (plate.rect.width - labelWidth - gap - iconWidth) / 2;
        GMBuildSheet.TL(label.rectTransform, trailing ? left : left + iconWidth + gap, 0, labelWidth, plate.rect.height);
        GMBuildSheet.TL(icon, trailing ? left + labelWidth + gap : left, (plate.rect.height - icon.rect.height) / 2,
            iconWidth, icon.rect.height);
    }

    internal void Crest(RectTransform window, float size, bool defeated = false)
    {
        var crest = Node(window, "GMCrest", (window.rect.width - size) / 2, -.4f * size, size, size);
        if (!Mark(crest, GMMenuOrnament.Top)) return;
        if (!defeated)
            Dress(crest, Piece.Glow, -.25f * size, -.25f * size, 1.5f * size, 1.5f * size, WithAlpha(Ember, .2f), finish: Finish.Additive);
        Dress(crest, Piece.Swords, 0, 0, size, size, new Color32(205, 200, 190, 255));
        Dress(crest, Piece.ShieldFill, .18f * size, .18f * size, .64f * size, .64f * size, Cloth);
        Dress(crest, Piece.ShieldRim, .18f * size, .18f * size, .64f * size, .64f * size, Brass);
        float emblem = (defeated ? .3f : .28f) * size;
        Dress(crest, defeated ? Piece.SkullMark : Piece.Flag, (size - emblem) / 2, (size - emblem) / 2 - .02f * size,
            emblem, emblem, defeated ? Bone : new Color32(242, 194, 90, 255));
    }

    internal void FrameOrnaments(RectTransform window, float size, float left, float top, float right, float bottom,
        float crest = 0, bool crown = false, bool foot = true, bool skulls = false, bool defeated = false, Color? ink = null)
    {
        float w = window.rect.width, h = window.rect.height;
        var tint = ink ?? IronTrim;
        Corner(Piece.TopLeft, 0, 0, left, top);
        Corner(Piece.TopRight, w, 0, right, top);
        Corner(Piece.BottomLeft, 0, h, left, bottom);
        Corner(Piece.BottomRight, w, h, right, bottom);
        if (crest > 0 && top >= 48) Crest(window, crest, defeated);
        else if ((crown || crest > 0) && top >= 30)
        {
            float width = size >= 88 ? 240 : size >= 72 ? 180 : 132;
            Ornament(Piece.Crown, (w - width) / 2, -Mathf.Min(width * .3f, top), width, width / 2, GMMenuOrnament.Top);
        }
        if (foot && bottom >= 30)
        {
            float width = skulls ? 176 : size >= 88 ? 168 : 128;
            // Leave room for the bottom focus bracket on the title and for the footer hint on pause.
            float height = width / 2;
            float outside = Mathf.Min(bottom, skulls ? TitleSkullOverhang : width / 2 * .7f);
            float y = skulls ? h + outside - height : h - FrameRail;
            if (!skulls) height = Mathf.Min(height, bottom + FrameRail);
            Ornament(skulls ? Piece.Skulls : Piece.Foot, (w - width) / 2, y, width, height,
                GMMenuOrnament.Foot, skulls ? Bone : IronTrim, bottomAnchor: true);
        }

        void Corner(Piece piece, float x, float y, float horizontal, float vertical)
        {
            if (horizontal < 30 || vertical < 30) return;
            Ornament(piece, x - size / 2, y - size / 2, size, size, GMMenuOrnament.Corner,
                WithAlpha(tint, .95f), bottomAnchor: y > 0);
        }

        Image Ornament(Piece piece, float x, float y, float width, float height, GMMenuOrnament kind,
            Color? color = null, bool bottomAnchor = false)
        {
            var image = Dress(window, piece, x, y, width, height, color ?? tint);
            if (bottomAnchor)
            {
                var rect = image.rectTransform;
                rect.anchorMin = rect.anchorMax = Vector2.zero;
                rect.anchoredPosition = new Vector2(x, h - y);
            }
            Mark(image.rectTransform, kind);
            return image;
        }
    }

    internal void PanelCap(RectTransform panel) =>
        Mark(Dress(panel, Piece.Cap, (panel.rect.width - 96) / 2, -12, 96, 24, IronTrim).rectTransform, GMMenuOrnament.Cap);

    internal void BrassRule(RectTransform parent, float center, float y, float width, float maxHeight = 48, Color? accent = null)
    {
        float h = Mathf.Min(maxHeight, width / 8);
        var rule = Node(parent, "Brass rule", center - width / 2, y - h / 2, width, h);
        if (!Mark(rule, GMMenuOrnament.Rule)) return;
        var ink = WithAlpha(Brass, .9f);
        Dress(rule, Piece.Rule, 0, 0, width / 2, h, ink, stretch: true, flip: true);
        Dress(rule, Piece.Rule, width / 2, 0, width / 2, h, ink, stretch: true);
        float pip = Mathf.Min(h, 22);
        Dress(rule, Piece.Pip, (width - pip) / 2, (h - pip) / 2, pip, pip, accent ?? Gold);
    }

    internal void CaptionPip(RectTransform parent, string text, float x, float y, float width)
    {
        var label = Label(parent, text, x, y, width, 36, CaptionSize, Bronze);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        float labelWidth = Mathf.Ceil(label.GetPreferredValues(text).x) + 4;
        GMBuildSheet.TL(label.rectTransform, x, y, Mathf.Min(labelWidth, width), 36);
        float start = labelWidth + TextPadding;
        if (start + 12 >= width) return;
        Rule(parent, x + start + 6, y + 15, width - start - 6);
        Dress(parent, Piece.Pip, x + start, y + 12, 12, 12, Gold);
    }

    internal void IconWell(RectTransform parent, Piece icon, float x, float y)
    {
        Picture(parent, Art.recess, x, y, 44, 44, Recess);
        Picture(parent, Art.socket, x, y, 44, 44, IronTrim);
        Dress(parent, icon, x + 9, y + 9, 26, 26, Bronze);
    }

    internal Image SelectionWash(RectTransform plate, out Image bloom, float alpha = .22f, bool withBloom = true)
    {
        var mask = Node(plate, "Ember wash", 0, 0, 0, 0);
        Stretch(mask);
        mask.offsetMin = Vector2.one * BarRail;
        mask.offsetMax = -mask.offsetMin;
        mask.gameObject.AddComponent<RectMask2D>();
        var wash = Layer(mask, Dressing[Piece.Gradient], WithAlpha(Ember, alpha));
        wash.material = Dressing.MenusAdditive;
        bloom = null;
        if (withBloom)
        {
            bloom = Layer(mask, Dressing[Piece.Glow], WithAlpha(Ember, .1f));
            bloom.material = Dressing.MenusAdditive;
            bloom.rectTransform.anchorMin = new Vector2(-.2f, -.6f);
            bloom.rectTransform.anchorMax = new Vector2(1.2f, 1.6f);
        }
        return wash;
    }

    internal GMSelectMark SelectionMark(RectTransform parent, float width, float height, bool arrows, Color? accent = null)
    {
        var group = Node(parent, "GMSelectMark", 0, 0, width, height);
        if (!Mark(group, GMMenuOrnament.Selection)) return null;
        var tint = WithAlpha(accent ?? Gold, .9f);
        Dress(group, Piece.TopBracket, width * .125f, -13, width * .75f, 14, tint, stretch: true);
        var bottom = Dress(group, Piece.BottomBracket, width * .125f, 0, width * .75f, 14, tint,
            stretch: true, flip: true).rectTransform;
        bottom.anchorMin = bottom.anchorMax = Vector2.zero;
        bottom.anchoredPosition += Vector2.up;
        if (arrows)
        {
            Dress(group, Piece.RightArrow, -48, height / 2 - 10, 40, 20, Gold, stretch: true);
            Dress(group, Piece.LeftArrow, width + 8, height / 2 - 10, 40, 20, Gold, stretch: true);
        }
        group.gameObject.SetActive(false);
        return group.gameObject.AddComponent<GMSelectMark>();
    }

    internal GMDisplayBay DisplayBay(RectTransform parent, string name, float x, float y, float w, float h,
        Vector2 spotlight, Vector2 lightCenter, byte spotlightAlpha = 38, Color? plate = null, float edgeShade = .7f)
    {
        var bay = Node(parent, name, x, y, w, h);
        bay.gameObject.AddComponent<RectMask2D>();
        if (plate.HasValue)
        {
            // 16 Dec (owner: the weapon sat on an ugly black box): the textured stone plate the other panels use.
            Layer(bay, null, plate.Value);
            Layer(bay, Art.plateBack, plate.Value, true, PanelTrimScale);
            Grain(bay, 0);
        }
        else
        {
            Layer(bay, null, BayCloth);
            Layer(bay, Dressing[Piece.Cloth], BayCloth, true, PanelTrimScale);
        }
        if (grain && !plate.HasValue)
        {
            var weave = Layer(bay, grain, new Color32(95, 73, 52, 28));
            weave.type = Image.Type.Tiled;
            weave.pixelsPerUnitMultiplier = grainScale;
        }
        Dress(bay, Piece.Glow, lightCenter.x - spotlight.x / 2, lightCenter.y - spotlight.y / 2,
            spotlight.x, spotlight.y, new Color32(255, 190, 120, spotlightAlpha), stretch: true, finish: Finish.Additive);
        Layer(bay, Dressing[Piece.EdgeShade], new Color(0, 0, 0, edgeShade));
        Layer(bay, Dressing[Piece.Frame], Brass, true, PanelTrimScale);
        return bay.gameObject.AddComponent<GMDisplayBay>();
    }

    internal RawImage BayRender(GMDisplayBay bay, RectTransform parent, string name, float x, float y,
        float w, float h, Color tint, Finish finish)
    {
        var raw = Node(parent, name, x, y, w, h).gameObject.AddComponent<RawImage>();
        raw.color = tint;
        // The iron kit's neutral sprite grade is monochrome. Live neutral renders keep their RGB.
        if (finish != Finish.Neutral) raw.material = Dressing.MaterialFor(finish);
        raw.raycastTarget = false;
        if (finish is Finish.Weapon or Finish.Portrait) bay.Subject = raw;
        return raw;
    }

    internal static bool Mark(RectTransform rect, GMMenuOrnament kind)
    {
        var owner = GMMenuOrnamentMark.OwnerOf(rect);
        if (owner.TryGetComponent<GMMenuDressingWindow>(out var window) && !window.HasRoom(kind))
        {
            rect.gameObject.SetActive(false);
            if (Application.isPlaying) Object.Destroy(rect.gameObject);
            else Object.DestroyImmediate(rect.gameObject);
            return false;
        }
        rect.gameObject.AddComponent<GMMenuOrnamentMark>().Kind = kind;
        return true;
    }
}

internal enum GMMenuOrnament { Top, Corner, Foot, Cap, Rule, Selection }

internal sealed class GMMenuOrnamentMark : MonoBehaviour
{
    internal GMMenuOrnament Kind;

    internal static Transform OwnerOf(Transform mark)
    {
        for (var parent = mark.parent; parent; parent = parent.parent)
            if (parent.GetComponent<GMMenuDressingWindow>() || parent.name == "Title layout") return parent;
        return mark.root;
    }
}

internal sealed class GMMenuDressingWindow : MonoBehaviour
{
    internal static readonly int[] OrnamentLimit = { 1, 4, 1, 2, 1, 1 };

    internal bool HasRoom(GMMenuOrnament kind)
    {
        int index = (int)kind;
        int count = 0;
        foreach (var mark in GetComponentsInChildren<GMMenuOrnamentMark>(true))
        {
            if (mark.Kind != kind || GMMenuOrnamentMark.OwnerOf(mark.transform) != transform) continue;
            bool shown = true;
            for (var node = mark.transform; node != transform && shown; node = node.parent)
                shown = node.gameObject.activeSelf || node == mark.transform && kind == GMMenuOrnament.Selection;
            if (shown && ++count >= OrnamentLimit[index]) return false;
        }
        return true;
    }
}

internal sealed class GMDisplayBay : MonoBehaviour
{
    internal RawImage Subject;
    internal RectTransform Rect => (RectTransform)transform;
    internal bool IsSword;
}

internal sealed class GMSelectMark : MonoBehaviour
{
    RectTransform rect;
    Vector2 from, to;
    float movedAt;

    internal void Follow(RectTransform plate)
    {
        if (!rect) rect = (RectTransform)transform;
        if (!plate) { gameObject.SetActive(false); return; }
        var next = plate.anchoredPosition;
        if (gameObject.activeSelf && next == to) return;
        from = gameObject.activeSelf ? rect.anchoredPosition : next;
        to = next;
        movedAt = Time.unscaledTime;
        rect.anchoredPosition = from;
        gameObject.SetActive(true);
    }

    void LateUpdate() => rect.anchoredPosition = Vector2.Lerp(from, to, (Time.unscaledTime - movedAt) / .1f);
}
