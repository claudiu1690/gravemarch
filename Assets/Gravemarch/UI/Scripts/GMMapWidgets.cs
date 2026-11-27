using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Geometry is in Fable's 1920 x 1080 coordinates. The parent scales once into the authored canvas.
internal sealed class GMMapWidgets
{
    internal readonly TMP_FontAsset display, body;
    readonly GMMapScreen map;
    internal bool Classic => GMMapUi.Option == MapUiOption.B;
    internal static Color Paper => GMUIStyle.Parchment;
    internal static Color Dim => GMUIStyle.Dim;
    internal static Color Bronze => GMMapWords.Bronze;
    internal static readonly Color Oak = new Color32(43, 27, 18, 255), Hollow = new Color32(86, 61, 42, 255);
    static readonly Color OakGrain = new Color32(59, 39, 25, 255);
    internal GMMapWidgets(GMMapScreen screen)
    {
        map = screen;
        body = screen.hintLabel.font;
        display = screen.heroName.font;
    }
    internal RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var r = GMDomainLedger.Rect(parent, name);
        GMBuildSheet.TL(r, x, y, w, h);
        return r;
    }
    internal Image Image(RectTransform box, Sprite sprite, Color tint, bool sliced = false)
    {
        var im = GMDomainLedger.Paint(box, tint);
        im.sprite = sprite;
        if (sliced && sprite && sprite.border.sqrMagnitude > 0)
        { im.type = UnityEngine.UI.Image.Type.Sliced; im.pixelsPerUnitMultiplier = Mathf.Max(1, sprite.border.x / 13f); }
        return im;
    }
    internal Image Art(Transform p, string sprite, float x, float y, float w, float h, Color tint, bool slice = false) =>
        Image(Box(p, sprite, x, y, w, h), GMMapArt.Current.Sprite(sprite), tint, slice);
    internal Image Icon(Transform p, Sprite sprite, float x, float y, float size, Color tint)
    {
        var icon = Image(Box(p, "Icon", x, y, size, size), sprite, tint);
        icon.preserveAspect = true;
        return icon;
    }
    internal RectTransform Panel(Transform p, string name, float x, float y, float w, float h, bool small = false)
    {
        var r = Box(p, name, x, y, w, h);
        if (Classic)
        {
            var source = small ? map.rewardChips[0] : map.pointsColumn;
            ClassicPlate(r, source.GetComponent<Image>(), !small);
            return r;
        }
        Image(r, null, Oak).raycastTarget = true;
        Skin(r, small ? GMMapArt.Plaque : GMMapArt.Ground, small ? GMMapArt.PlaqueBack : GMMapArt.Ground + "_Background");
        return r;
    }
    // The prefab was authored at 3840 x 2160. Keep its sliced borders, material,
    // mask insets and wear offsets in native units as the surrounding panel grows.
    internal static RectTransform NativeArt(RectTransform parent)
    {
        var native = GMDomainLedger.Rect(parent, "Prefab art", 0, 0, 2, 2);
        native.pivot = Vector2.zero;
        native.offsetMin = native.offsetMax = Vector2.zero;
        native.localScale = Vector3.one * .5f;
        return native;
    }
    internal Image ClassicPlate(RectTransform rect, Image source, bool textured = false)
    {
        Image(rect, null, Color.clear).raycastTarget = true;
        var native = NativeArt(rect);
        var face = Image(native, source.sprite, source.color);
        face.material = source.material;
        face.type = source.type;
        face.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
        if (textured)
            foreach (Transform layer in source.transform)
                if (layer.name == "Texture" || layer.name == "SPR_Rule")
                    UnityEngine.Object.Instantiate(layer, native, false);
        return face;
    }
    internal void Skin(RectTransform r, string frame, string ground)
    {
        // The large Synty ground is almost white. The small plaque already contains dark relief.
        Color tint = ground == GMMapArt.PlaqueBack ? (Color)new Color32(129, 98, 69, 255) : OakGrain;
        var bg = Image(GMDomainLedger.Rect(r, "Oak ground"), GMMapArt.Current.Sprite(ground), tint, true);
        bg.raycastTarget = false;
        Image(GMDomainLedger.Rect(r, "Bronze frame"), GMMapArt.Current.Sprite(frame), Bronze, true);
    }
    internal TMP_Text Text(Transform p, string value, float x, float y, float w, float h, float size, Color tint,
        bool heading = false, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
    {
        var t = GMDomainLedger.Label(Box(p, "Text", x, y, w, h), heading ? display : body, size, tint, value);
        t.alignment = align;
        t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = Mathf.Min(size, 19);
        t.overflowMode = TextOverflowModes.Truncate;
        if (Classic)
        {
            t.enableAutoSizing = false;
            t.fontSharedMaterial = (heading ? map.heroName : map.hintLabel).fontSharedMaterial;
        }
        return t;
    }
    internal void ButtonPlate(RectTransform box, bool padded)
    {
        if (Classic)
        {
            var native = NativeArt(box);
            var armouryFace = map.armouryButton.transform.Find("Content");
            foreach (string piece in new[] { "SPR_Background", "SPR_Frame" })
            {
                var plate = UnityEngine.Object.Instantiate(armouryFace.Find(piece).GetComponent<Image>(), native, false);
                // Keep the frame's transparent margins and bevel out of the caption area.
                if (padded) plate.pixelsPerUnitMultiplier = 7;
                // All of the ornament, including the projecting tips, belongs to the button.
                plate.rectTransform.anchorMin = Vector2.zero;
                plate.rectTransform.anchorMax = Vector2.one;
                plate.rectTransform.offsetMin = plate.rectTransform.offsetMax = Vector2.zero;
                plate.raycastTarget = false;
            }
            return;
        }
        // The prefab's Content layout shrinks to its hidden sample caption. Use its two actual
        // nine-sliced plate sprites at the control's hit size, independent of the caption.
        var content = GMMapArt.Current.Prefab("Button_DarkFantasyMenus_Basic_03").transform.Find("Content");
        Image(box, null, Oak);
        box.gameObject.AddComponent<RectMask2D>();
        foreach (string part in new[] { "SPR_Background", "SPR_Frame" })
        {
            var source = content.Find(part).GetComponent<Image>();
            var region = GMDomainLedger.Rect(box, part);
            // The centre plaque occupies 218 of this sprite's 512 rows; leave its carved ends at the edges.
            region.offsetMin = new Vector2(0, -box.rect.height * .52f);
            region.offsetMax = new Vector2(0, box.rect.height * .52f);
            Image(region, source.sprite, part == "SPR_Frame" ? Bronze : Hollow, true);
        }
    }
    internal GMMapArc Arc(RectTransform rect, float start, float sweep, float thickness, Color ink, bool outline = false, Sprite relief = null)
    {
        var arc = rect.gameObject.AddComponent<GMMapArc>();
        arc.SetBand(start, sweep, thickness, ink, outline, relief);
        return arc;
    }
    internal Image Diamond(Transform parent, float size, Color tint)
    {
        // The diagonal of the rotated square is the seal's specified diameter.
        var rect = Box(parent, "Seal enamel", 0, 0, size * .7071f, size * .7071f);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
        rect.anchoredPosition = Vector2.zero;
        rect.localRotation = Quaternion.Euler(0, 0, 45);
        return Image(rect, null, tint);
    }
    internal RectTransform Prefab(Transform p, string key, float x, float y, float w, float h, bool sample = false)
    {
        var slot = Box(p, key, x, y, w, h);
        var instance = UnityEngine.Object.Instantiate(GMMapArt.Current.Prefab(key), slot, false);
        var r = (RectTransform)instance.transform;
        bool stretchesAcrossParent = r.anchorMax.x > r.anchorMin.x;
        var size = r.rect.size;
        if (size.x <= 1 || size.y <= 1) size = new Vector2(Mathf.Max(100, size.x), Mathf.Max(60, size.y));
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
        r.sizeDelta = size; r.anchoredPosition = Vector2.zero; r.localScale = new Vector3(w / size.x, h / size.y, 1);
        foreach (var b in instance.GetComponentsInChildren<Selectable>(true)) b.enabled = false;
        foreach (var g in instance.GetComponentsInChildren<Graphic>(true))
        {
            g.raycastTarget = false;
            if (sample)
            {
                if (g is MaskableGraphic maskable) maskable.maskable = true;
                if (g is TMP_Text tmp && !string.IsNullOrEmpty(tmp.text) && tmp.text.Length > 1)
                {
                    tmp.text = tmp.text == "Press" ? "" : "Sample";
                    tmp.textWrappingMode = TextWrappingModes.NoWrap;
                    tmp.overflowMode = TextOverflowModes.Truncate;
                    if (tmp.text.Length != 0)
                    {
                        // Native prefab layout groups can otherwise squeeze the caption back to zero.
                        var min = tmp.GetPreferredValues(tmp.text) + new Vector2(4, 4);
                        var item = tmp.GetComponent<LayoutElement>() ?? tmp.gameObject.AddComponent<LayoutElement>();
                        item.minWidth = min.x;
                        item.minHeight = min.y;
                        var rect = tmp.rectTransform;
                        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(rect.rect.width, min.x));
                        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(rect.rect.height, min.y));
                    }
                }
                if (g is Text legacy && !string.IsNullOrEmpty(legacy.text) && legacy.text.Length > 1) { legacy.text = "Sample"; legacy.horizontalOverflow = HorizontalWrapMode.Overflow; }
                continue;
            }
            if (g is TMP_Text || g is Text) g.enabled = false;
            if (g is Image im && im.color.a > 0)
            {
                var tint = im.name.Contains("Background") ? Hollow : Bronze;
                im.color = new Color(tint.r, tint.g, tint.b, im.color.a);
                if (im.name.Contains("DemonSkull")) im.enabled = false;
            }
        }
        foreach (var a in instance.GetComponentsInChildren<Animator>(true)) a.enabled = false;
        foreach (var c in instance.GetComponentsInChildren<CanvasGroup>(true)) { c.blocksRaycasts = false; c.interactable = false; }
        if (sample)
        {
            // Footer/prompt prefabs have a zero-width layout root. Fit the *laid out*
            // contents uniformly so their glyphs and plates keep their native proportions.
            r.localScale = Vector3.one;
            LayoutRebuilder.ForceRebuildLayoutImmediate(r);
            if (stretchesAcrossParent)
            {
                var group = instance.GetComponentInChildren<HorizontalLayoutGroup>();
                if (group)
                {
                    r.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(r.rect.width, group.preferredWidth));
                    LayoutRebuilder.ForceRebuildLayoutImmediate(r);
                }
            }
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(slot, r);
            var scale = Mathf.Min(w / Mathf.Max(1, bounds.size.x), h / Mathf.Max(1, bounds.size.y));
            r.localScale = Vector3.one * scale;
            r.anchoredPosition = ((Vector2)slot.rect.center - (Vector2)bounds.center) * scale;
        }
        return r;
    }
    internal void Hint(Transform p, string key, string label, float x, float y, float width)
    {
        if (Classic)
        {
            Icon(p, GMMapArt.Current.Sprite(key), x, y + 2, 23, Paper);
            Text(p, label, x + 28, y, width - 28, 29, 18, Paper);
            return;
        }
        var prompt = Prefab(p, GMMapArt.Prompt, x, y, width, 29);
        var icon = prompt.Find("Hotkey/ICON");
        if (!icon) icon = prompt.GetComponentsInChildren<Image>(true).FirstOrDefault(im => im.name == "ICON")?.transform;
        if (icon)
        {
            var im = icon.GetComponent<Image>(); im.sprite = GMMapArt.Current.Sprite(key); im.color = Paper; im.enabled = true; im.preserveAspect = true;
            icon.gameObject.SetActive(true);
        }
        var text = prompt.Find("Label_Action")?.GetComponent<TMP_Text>();
        if (text)
        {
            text.enabled = true; text.text = label; text.font = body; text.fontSharedMaterial = body.material; text.color = Paper;
            text.enableAutoSizing = true; text.fontSizeMax = 72; text.fontSizeMin = 48;
        }
    }
    internal (ScrollRect scroll, RectTransform content) Scroll(Transform p, string name, float x, float y, float w, float h)
    {
        var slot = Box(p, name, x, y, w, h);
        Image(slot, null, Color.clear).raycastTarget = true;
        var viewport = GMDomainLedger.Rect(slot, "Viewport");
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = Box(viewport, "Rows", 0, 0, w, h);
        var scroll = slot.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 32;
        var track = Box(slot, "Scroll bar", w - 5, 0, 5, h);
        Image(track, null, Hollow);
        var handle = GMDomainLedger.Rect(track, "Scroll thumb");
        var thumb = Image(handle, null, Bronze); thumb.raycastTarget = true;
        var bar = track.gameObject.AddComponent<Scrollbar>();
        bar.handleRect = handle; bar.targetGraphic = thumb; bar.direction = Scrollbar.Direction.BottomToTop;
        bar.navigation = new Navigation { mode = Navigation.Mode.None };
        scroll.verticalScrollbar = bar; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return (scroll, content);
    }
}
