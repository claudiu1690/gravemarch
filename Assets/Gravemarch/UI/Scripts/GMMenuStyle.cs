using System;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Shared iron menu components. Coordinates are in the 1920 × 1080 reference space.
internal sealed partial class GMMenuStyle
{
    internal const float FrameWidth = 1800, FrameHeight = 984, LeftWidth = 1018, RightWidth = 654;
    internal const float LeftColumn = 54, DomainColumn = 1092, BodyTop = 156, BodyHeight = 732;
    internal const float FooterTop = 897, FooterButtonTop = 904, ButtonHeight = 58;
    internal const float Step = 8, TextPadding = 16, ColumnGap = 20, IconGap = 14;
    internal const float WindowTitleSize = 37, PanelTitleSize = 30, BodySize = 27, CaptionSize = 24;
    internal const float PanelTrimScale = 8, OuterTrimScale = 8, BarTrimScale = 18;
    internal const float PanelRail = 12, FrameRail = 20, BarRail = 5;
    internal static readonly Vector2 Large = new(FrameWidth, FrameHeight), Medium = new(1100, 760), Small = new(760, 380);
    internal static readonly Color Iron = new Color32(25, 27, 30, 255), InsetIron = new Color32(17, 19, 22, 255),
        IronTrim = new Color32(117, 121, 127, 255), PlateTrim = new Color32(149, 144, 140, 255),
        Parchment = new Color32(241, 227, 194, 255), Muted = new Color32(189, 183, 170, 255),
        Bronze = new Color32(185, 140, 88, 255), Gold = new Color32(242, 194, 90, 255),
        Positive = new Color32(143, 214, 166, 255), Negative = new Color32(229, 218, 192, 255),
        Empty = new Color32(61, 63, 70, 255), Recess = new Color32(42, 44, 49, 255),
        Track = new Color32(51, 51, 57, 255), Disabled = new Color32(86, 85, 86, 255);
    internal static readonly Domain[] Domains = { Domain.Frost, Domain.Hex, Domain.Blood, Domain.Bone };
    internal readonly RuneTabArt Art;
    internal readonly Sprite StepArrow;
    readonly TMP_FontAsset display, body;
    readonly Sprite grain;
    readonly float grainScale;

    internal static string HeroDisplayName(HeroLook look) => !string.IsNullOrWhiteSpace(look?.name)
        ? look.name : SorcererCombat.IsSorcerer ? HeroKit.Sorcerer.name : "Knight";

    internal GMMenuStyle(GMUIRoot root)
    {
        Art = RuneTabArt.Load();
        StepArrow = root.placeMarkers ? root.placeMarkers.arrow : null;
        var legacyTitle = root.pause ? root.pause.transform.Find("Panel_Menu/Label_Header")?.GetComponent<TMP_Text>() : null;
        var legacyButton = root.pause && root.pause.resume is GMMenuButton button ? button.Caption :
            root.pause && root.pause.resume ? root.pause.resume.GetComponentInChildren<TMP_Text>(true) : null;
        display = root.runeArt?.display ? root.runeArt.display : legacyTitle ? legacyTitle.font : null;
        body = root.runeArt?.body ? root.runeArt.body : legacyButton ? legacyButton.font : null;
        var sheet = root.pause ? root.pause.sheet : null;
        var legacyGrain = sheet && sheet.ground ? sheet.ground.transform.Find("SPR_Grain")?.GetComponent<Image>() : null;
        grain = legacyGrain ? legacyGrain.sprite : null;
        grainScale = legacyGrain ? 2 * legacyGrain.pixelsPerUnitMultiplier : 1;
    }

    internal static Color DomainInk(Domain domain) => domain switch
    {
        Domain.Frost => new Color32(143, 215, 255, 255),
        Domain.Hex => new Color32(177, 141, 247, 255),
        Domain.Blood => new Color32(218, 141, 163, 255),
        Domain.Bone => new Color32(242, 230, 196, 255),
        _ => Muted
    };

    // Blood has a painted jewel. The other three use tint-ready pack gem silhouettes.
    internal static Color JewelInk(Domain domain) => domain == Domain.Blood ? Color.white : DomainInk(domain);

    internal static Color SpriteInk(Sprite sprite, Color tint)
    {
        if (!sprite) return tint;
        string name = sprite.name;
        bool pack = name.StartsWith("SPR_DarkFantasy", StringComparison.Ordinal) ||
            name.StartsWith("SPR_HUD_DarkFantasy", StringComparison.Ordinal) ||
            name.StartsWith("SPR_FX_DarkFantasy", StringComparison.Ordinal) ||
            name.StartsWith("ICON_DarkFantasy", StringComparison.Ordinal) ||
            name.StartsWith("ICON_SM_", StringComparison.Ordinal);
        // Only the neutral texture families used by these views take vertex colour.
        if (!pack || name.EndsWith("_Clean", StringComparison.Ordinal) || name.Contains("Sigil_") ||
            name.Contains("FX_Glow") || name.Contains("Gradient_") || name.Contains("Vignette_") ||
            name.Contains("Greeble_Banner_") || name.Contains("Line_Horizontal") || name.Contains("Box_01") ||
            name.Contains("Box_Medium_02_Background") || name.Contains("Box_Large_Parchment_0") ||
            name.Contains("Bar_Large_05_Background") || name.Contains("Bar_Large_17") ||
            name.Contains("Box_Medium_23_Background") || name.Contains("Diamond_01_Background") ||
            name.Contains("Diamond_04_Background") ||
            name.Contains("Ring_Large_01_Background") || name.Contains("Ring_Small_12_Background") ||
            name.Contains("Frame_Ring_07_Background"))
            return tint;
        return WithAlpha(Color.white, tint.a);
    }

    internal static Color WithAlpha(Color tint, float alpha) => new(tint.r, tint.g, tint.b, alpha);
    internal static string Ink(string text, Color color) => $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";
    internal static float Scale(Canvas canvas) =>
        Mathf.Min(canvas.pixelRect.width / 1920f, canvas.pixelRect.height / 1080f) / canvas.scaleFactor;

    internal static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        GMBuildSheet.TL(rect, x, y, w, h);
        return rect;
    }

    internal static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    internal static Image Picture(Transform parent, Sprite sprite, float x, float y, float w, float h, Color tint)
    {
        var image = Node(parent, sprite ? sprite.name : "Image", x, y, w, h).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = SpriteInk(sprite, tint);
        image.preserveAspect = sprite;
        image.raycastTarget = false;
        return image;
    }

    internal static Image Layer(RectTransform parent, Sprite sprite, Color color, bool sliced = false, float multiplier = 2.3f)
    {
        var image = Picture(parent, sprite, 0, 0, 0, 0, color);
        image.preserveAspect = false;
        Stretch(image.rectTransform);
        if (sliced)
        {
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = multiplier;
        }
        return image;
    }

    internal Image Shade(RectTransform rect, bool block = true)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = Art.vignette;
        image.color = new Color32(8, 10, 14, 239);
        image.raycastTarget = block;
        return image;
    }

    internal RectTransform Window(Transform parent, string name, Vector2 size)
    {
        var rect = Node(parent, name, 0, 0, size.x, size.y);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
        rect.anchoredPosition = Vector2.zero;
        Layer(rect, Art.oak, Iron, true, 2);
        Grain(rect, 18);
        Layer(rect, Art.frame, IronTrim, true, OuterTrimScale);
        return rect;
    }

    internal RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, Color? backing = null,
        Sprite surface = null)
    {
        var rect = Node(parent, name, x, y, w, h);
        Layer(rect, surface ? surface : Art.plateBack, backing ?? InsetIron, true, PanelTrimScale);
        Grain(rect, 10);
        Layer(rect, Art.plate, IronTrim, true, PanelTrimScale);
        return rect;
    }

    internal RectTransform Inset(Transform parent, string name, float x, float y, float w, float h, Sprite smallBacking = null)
    {
        var rect = Node(parent, name, x, y, w, h);
        Layer(rect, smallBacking ? smallBacking : Art.plateBack, InsetIron, true, BarTrimScale);
        return rect;
    }

    internal Image Arrow(RectTransform parent, float x, float y, float size, Color ink, float rotation = -90)
    {
        if (!StepArrow) return null;
        var arrow = Picture(parent, StepArrow, x, y, size, size, ink);
        arrow.rectTransform.pivot = Vector2.one * .5f;
        arrow.rectTransform.anchoredPosition = new Vector2(x + size / 2, -y - size / 2);
        arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, rotation);
        return arrow;
    }

    void Grain(RectTransform rect, float inset)
    {
        if (!grain) return;
        var image = Layer(rect, grain, new Color32(48, 51, 56, 62));
        image.type = Image.Type.Tiled;
        image.pixelsPerUnitMultiplier = grainScale;
        image.rectTransform.offsetMin = Vector2.one * inset;
        image.rectTransform.offsetMax = -image.rectTransform.offsetMin;
    }

    internal Image Bar(RectTransform rect, Color trim, Color? backing = null)
    {
        Layer(rect, Art.plateBack, backing ?? Iron, true, BarTrimScale);
        return Edge(rect, trim);
    }

    // UI redesign (2026-12-09): button frames use the pointed iron bar. Bar() still dresses headers and chips.
    internal Image ButtonPlate(RectTransform rect, Color trim) => ButtonPlate(rect, trim, out _);

    internal Image ButtonPlate(RectTransform rect, Color trim, out Image backing)
    {
        float height = rect.rect.height;
        // The imported bars include transparent margins. Fit their painted silhouettes to the button.
        float frameScale = Mathf.Max(1f, height) / 379f;
        float fillScaleY = Mathf.Max(1f, height - 8) / 267f;
        float slice = 1f / frameScale;
        backing = Layer(rect, Dressing[GMMenuDressingArt.Piece.ButtonBacking], new Color32(28, 35, 43, 255), true, slice);
        backing.rectTransform.offsetMin = new Vector2(5 - 102 * frameScale, 4 - 118 * fillScaleY);
        backing.rectTransform.offsetMax = new Vector2(95 * frameScale - 5, 127 * fillScaleY - 4);
        Grain(rect, height * .21f);
        var rim = Layer(rect, Dressing[GMMenuDressingArt.Piece.ButtonFrame], trim, true, slice);
        rim.rectTransform.offsetMin = new Vector2(-64, -57) * frameScale;
        rim.rectTransform.offsetMax = new Vector2(60, 76) * frameScale;
        return rim;
    }

    internal void CardPlate(RectTransform rect, GMMenuDressingArt.Piece frame, Color fill, Color trim, float inset, float slice)
    {
        var backing = Layer(rect, Dressing[GMMenuDressingArt.Piece.CardPlateBacking], fill, true, slice);
        backing.rectTransform.offsetMin = Vector2.one * inset;
        backing.rectTransform.offsetMax = -backing.rectTransform.offsetMin;
        Grain(rect, inset + 2);
        Layer(rect, Dressing[frame], trim, true, slice).color = trim;
    }

    internal Image Edge(RectTransform rect, Color tint, float slice = BarTrimScale) =>
        Layer(rect, Art.plate, tint, true, slice);

    internal RectTransform Title(Transform parent, string text, float x, float y, float width, float height, float size,
        bool heading = true)
    {
        var rect = Node(parent, text + " title plate", x, y, width, height);
        Bar(rect, IronTrim);
        Label(rect, text, 24, 0, width - 48, height, size, center: true, heading: heading);
        return rect;
    }

    internal TMP_Text Label(Transform parent, string text, float x, float y, float w, float h, float size = BodySize,
        Color? color = null, bool center = false, bool heading = false, string name = null)
    {
        var label = Node(parent, name ?? text, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        // An inactive menu can measure the label before TMP's Awake sets this for uGUI.
        label.isOrthographic = true;
        var font = heading ? display : body;
        if (font)
        {
            label.font = font;
            if (Dressing.TextPreset(font) is Material preset) label.fontSharedMaterial = preset;
        }
        label.text = text;
        label.fontSize = label.fontSizeMax = Mathf.Max(CaptionSize, size);
        label.fontSizeMin = CaptionSize;
        label.color = color ?? Parchment;
        label.alignment = center ? TextAlignmentOptions.Midline : TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false;
        return label;
    }

    internal void Rule(RectTransform parent, float x, float y, float w, float h = 6)
    {
        var line = Picture(parent, Art.line, x, y, w, h, new Color32(114, 112, 106, 190));
        if (h > w)
        {
            GMBuildSheet.TL(line.rectTransform, x, y, h, w);
            line.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
        }
        line.preserveAspect = false;
    }

    internal void Caption(RectTransform parent, string text, float x, float y, float width)
    {
        var label = Label(parent, text.ToUpperInvariant(), x, y, width, 36, CaptionSize, Bronze);
        label.margin = new Vector4(4, 0, 4, 0);
        float start = label.GetPreferredValues().x + TextPadding + 4;
        if (width > start) Rule(parent, x + start, y + 16, width - start);
    }

    internal void Socket(RectTransform parent, float x, float y, float size, Sprite icon, Color ring, Color? ink = null)
    {
        Picture(parent, Art.recess, x, y, size, size, Recess);
        if (icon) Picture(parent, icon, x + size * .2f, y + size * .2f, size * .6f, size * .6f, ink ?? Color.white);
        Picture(parent, Art.socket, x, y, size, size, ring);
    }

    internal static void Hook(RectTransform rect, EventTriggerType type, Action<BaseEventData> callback)
    {
        var trigger = rect.GetComponent<EventTrigger>() ?? rect.gameObject.AddComponent<EventTrigger>();
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(data => callback(data));
        trigger.triggers.Add(entry);
    }

    internal static void Hit(RectTransform rect)
    {
        var image = rect.GetComponent<Image>() ?? rect.gameObject.AddComponent<Image>();
        image.color = Color.clear;
        image.raycastTarget = true;
    }

    internal static ScrollRect Scroll(RectTransform panel, float x, float y, float w, float h)
    {
        var viewport = Node(panel, "Viewport", x, y, w, h);
        viewport.gameObject.AddComponent<RectMask2D>();
        Hit(viewport);
        var scroll = panel.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = Node(viewport, "Content", 0, 0, w, h);
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 38;
        return scroll;
    }
}
