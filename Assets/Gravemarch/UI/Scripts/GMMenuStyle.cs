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
    // Inside the opaque straight rails, in sprite pixels (left, bottom, right, top).
    // The rim draws over this overlap, including the antialiased edge of its opening.
    static readonly Vector4 WindowInnerEdge = new(180, 144, 180, 144);
    static readonly Vector4 PanelInnerEdge = new(124, 84, 120, 84);
    internal static readonly Vector2 Large = new(FrameWidth, FrameHeight), Medium = new(1100, 760), Small = new(760, 380);
    internal static Color Iron => GMUITheme.Current.Window;
    internal static Color InsetIron => GMUITheme.Current.Inset;
    internal static Color IronTrim => GMUITheme.Current.Frame;
    internal static Color PlateTrim => GMUITheme.Current.PlateTrim;
    internal static Color Parchment => GMUITheme.Current.Body;
    internal static Color Muted => GMUITheme.Current.Muted;
    internal static Color Bronze => GMUITheme.Current.Accent;
    internal static Color Gold => GMUITheme.Current.Gold;
    internal static Color Positive => GMUITheme.Current.Positive;
    internal static Color Negative => GMUITheme.Current.Negative;
    internal static Color Empty => GMUITheme.Current.Empty;
    internal static Color Recess => GMUITheme.Current.Recess;
    internal static Color Track => GMUITheme.Current.Track;
    internal static Color Disabled => GMUITheme.Current.Disabled;
    internal static readonly Domain[] Domains = { Domain.Frost, Domain.Hex, Domain.Blood, Domain.Bone };
    internal readonly RuneTabArt Art;
    internal readonly Sprite StepArrow;
    readonly TMP_FontAsset display, body;
    readonly Sprite grain;
    readonly float grainScale, minimumTypeSize;

    internal static string HeroDisplayName(HeroLook look) => !string.IsNullOrWhiteSpace(look?.name)
        ? look.name : SorcererCombat.IsSorcerer ? HeroKit.Sorcerer.name : "Knight";

    internal GMMenuStyle(GMUIRoot root, bool buildWindow = false)
    {
        minimumTypeSize = buildWindow ? 16 : CaptionSize;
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
        Domain.Frost => GMUITheme.Frost,
        Domain.Hex => GMUITheme.Hex,
        Domain.Blood => GMUITheme.Blood,
        Domain.Bone => GMUITheme.Bone,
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

        if (GMUITheme.Current.IsOriginal) image.sprite = Art.vignette;
        image.color = GMUITheme.Current.Shade;
        image.raycastTarget = block;
        return image;
    }

    static RectTransform FillArea(RectTransform rect, Vector4 edge, float slice, Color backing)
    {
        var fill = Node(rect, "Frame interior", 0, 0, 0, 0);
        Stretch(fill);
        fill.offsetMin = new Vector2(edge.x, edge.y) / slice;
        fill.offsetMax = -new Vector2(edge.z, edge.w) / slice;
        // The textured backing sprites have transparent margins of their own.
        var ground = fill.gameObject.AddComponent<Image>();
        ground.color = backing;
        ground.raycastTarget = false;
        return fill;
    }

    internal RectTransform Window(Transform parent, string name, Vector2 size)
    {
        var rect = Node(parent, name, 0, 0, size.x, size.y);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
        rect.anchoredPosition = Vector2.zero;
        var fill = FillArea(rect, WindowInnerEdge, OuterTrimScale, Iron);
        Layer(fill, Art.oak, Iron, true, 2).color = Iron;
        Grain(fill, 0);
        if (!GMUITheme.Current.IsOriginal)
        {
            Layer(fill, Dressing[GMMenuDressingArt.Piece.Vignette], WithAlpha(Color.black, .35f));
            var header = Layer(fill, Dressing[GMMenuDressingArt.Piece.HeaderGradient], WithAlpha(GMUITheme.Current.Grain, .25f));
            header.rectTransform.anchorMin = Vector2.up;
            header.rectTransform.offsetMin = new Vector2(0, -Mathf.Clamp(120 + fill.offsetMax.y, 0, fill.rect.height));
            header.rectTransform.offsetMax = Vector2.zero;
        }
        Layer(rect, Art.frame, IronTrim, true, OuterTrimScale).color = IronTrim;
        return rect;
    }

    internal RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, Color? backing = null,
        Sprite surface = null, float slice = PanelTrimScale)
    {
        var rect = Node(parent, name, x, y, w, h);
        var fill = FillArea(rect, PanelInnerEdge, slice, backing ?? InsetIron);
        Layer(fill, surface ? surface : Art.plateBack, backing ?? InsetIron, true, slice);
        Grain(fill, 0);
        if (!GMUITheme.Current.IsOriginal)
            Layer(fill, Dressing[GMMenuDressingArt.Piece.Vignette], WithAlpha(Color.black, .35f));
        Layer(rect, Art.plate, IronTrim, true, slice).color = IronTrim;
        return rect;
    }

    internal Image BuildCard(RectTransform card, Color backing, Color frame, GMMenuDressingArt.Piece framePiece, bool chosen = false)
    {
        const float frameSlice = 24, backingSlice = 32;
        var ink = chosen ? Color.Lerp(backing, Gold, .09f) : backing;
        // All three frames have transparent margins. Start the backing beneath the painted trim.
        var fill = FillArea(card, new Vector4(52, 80, 52, 80), frameSlice, ink);
        Layer(fill, Art.plateBack, ink, true, backingSlice);
        Grain(fill, 0);
        var edge = Layer(card, Dressing[framePiece], frame, true, frameSlice);
        edge.fillCenter = false;
        edge.color = frame;
        return edge;
    }

    internal void SectionCrest(RectTransform parent, float centerX, float centerY)
    {
        // Compensate for the transparent margins to paint a 64 x 18 crest.
        Dress(parent, GMMenuDressingArt.Piece.SectionCrest, centerX - 37, centerY - 11, 74, 21,
            Bronze, stretch: true).color = Bronze;
    }

    internal RectTransform BuildDetailFrame(RectTransform parent)
    {
        var pane = Node(parent, "Details", 828, 128, 496, 672);
        var fill = FillArea(pane, PanelInnerEdge, BarTrimScale, InsetIron);
        Grain(fill, 0);
        var frame = Layer(pane, Art.plate, IronTrim, true, BarTrimScale);
        frame.color = IronTrim;
        frame.fillCenter = false;
        return pane;
    }

    internal RectTransform Inset(Transform parent, string name, float x, float y, float w, float h, Sprite smallBacking = null)
    {
        var rect = Node(parent, name, x, y, w, h);
        var surface = GMUITheme.Current.IsOriginal ? Art.plateBack : Dressing[GMMenuDressingArt.Piece.Cloth];
        Layer(rect, smallBacking ? smallBacking : surface, InsetIron, true, BarTrimScale);
        if (!GMUITheme.Current.IsOriginal)
        {
            Grain(rect, 2);
            Layer(rect, Dressing[GMMenuDressingArt.Piece.Vignette], WithAlpha(Color.black, .35f));
        }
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

    internal void Grain(RectTransform rect, float inset, Color? tint = null)
    {
        if (!grain) return;
        var image = Layer(rect, grain, tint ?? GMUITheme.Current.Grain);
        image.color = tint ?? GMUITheme.Current.Grain;
        image.type = Image.Type.Tiled;
        image.pixelsPerUnitMultiplier = grainScale;
        image.rectTransform.offsetMin = Vector2.one * inset;
        image.rectTransform.offsetMax = -image.rectTransform.offsetMin;
    }

    internal Image Bar(RectTransform rect, Color trim, Color? backing = null)
    {
        var fill = FillArea(rect, PanelInnerEdge, BarTrimScale, backing ?? Iron);
        Layer(fill, Art.plateBack, backing ?? Iron, true, BarTrimScale);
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
        backing = Layer(rect, Dressing[GMMenuDressingArt.Piece.ButtonBacking], GMUITheme.Current.ButtonBacking, true, slice);
        backing.rectTransform.offsetMin = new Vector2(5 - 102 * frameScale, 4 - 118 * fillScaleY);
        backing.rectTransform.offsetMax = new Vector2(95 * frameScale - 5, 127 * fillScaleY - 4);
        Grain(rect, height * .21f);
        var rim = Layer(rect, Dressing[GMMenuDressingArt.Piece.ButtonFrame], trim, true, slice);
        rim.rectTransform.offsetMin = new Vector2(-64, -57) * frameScale;
        rim.rectTransform.offsetMax = new Vector2(60, 76) * frameScale;
        return rim;
    }

    internal void CardPlate(RectTransform rect, GMMenuDressingArt.Piece frame, Color fill, Color trim, float inset, float slice, Color grainTint)
    {
        var backing = Layer(rect, Dressing[GMMenuDressingArt.Piece.CardPlateBacking], fill, true, slice);
        backing.rectTransform.offsetMin = Vector2.one * inset;
        backing.rectTransform.offsetMax = -backing.rectTransform.offsetMin;
        Grain(rect, inset + 2, grainTint);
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
        label.fontSize = label.fontSizeMax = Mathf.Max(minimumTypeSize, size);
        label.fontSizeMin = minimumTypeSize;
        label.color = color ?? Parchment;
        label.alignment = center ? TextAlignmentOptions.Midline : TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false;
        return label;
    }

    internal void Rule(RectTransform parent, float x, float y, float w, float h = 6)
    {
        var line = Picture(parent, Art.line, x, y, w, h, GMUITheme.Current.Rule);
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

    internal Image Socket(RectTransform parent, float x, float y, float size, Sprite icon, Color ring, Color? ink = null)
    {
        Picture(parent, Art.recess, x, y, size, size, Recess);
        Image glyph = icon ? Picture(parent, icon, x + size * .2f, y + size * .2f, size * .6f, size * .6f, ink ?? Color.white) : null;
        Picture(parent, Art.socket, x, y, size, size, ring);
        return glyph;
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
