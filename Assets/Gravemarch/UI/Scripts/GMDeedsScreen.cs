using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static GMMenuStyle;
using Art = GMDeedsArt.Art;

/// Deeds + Setups A5 (18 Dec): the DEEDS page, style B "The Standards" (docs/briefs/deeds_visuals/design.md section 5).
/// One full-screen overlay opened from the title (Deeds button), the Muster Hall (DEEDS beside BACK) and the pause
/// menu's fifth tab. Everything on it is read from DeedsCatalogue, DeedsStore and Setups: no count or name is typed here.
/// Layout in the 1920 x 1080 reference space; every label is 24 px or more there.
internal sealed partial class GMDeedsScreen : MonoBehaviour
{
    internal enum Page { Paths, Lords, Domains, Feats }
    internal enum Filter { Knight, Sorcerer, Both }
    internal static readonly string[] PageNames = { "PATHS", "LORDS", "DOMAINS", "FEATS" };

    internal static GMDeedsScreen Current { get; private set; }
    internal static bool IsOpen => Current;

    /// The frame the page shut on: screens under it ignore that frame's Esc / Back so one press does not close two.
    internal static int ClosedFrame { get; private set; } = -1;

    /// Open now, or shut this frame.
    internal static bool Busy => IsOpen || ClosedFrame == Time.frameCount;

    /// The hero the game has in hand now (the page opens on his Deeds).
    internal static string HeroNow => HeroKit.Current == HeroKit.Sorcerer ? DeedsCatalogue.Sorcerer : DeedsCatalogue.Knight;

    // Style B colours (design.md section 5).
    static readonly Color WindowFill = Hex("#262b2e"), PlateFill = Hex("#141a20"), RowFill = Hex("#1b2026"),
        RowAlt = Hex("#20262d"), RecessFill = Hex("#111316"), SelectedFill = Hex("#4A3513"), ParchmentInk = Hex("#F1E3C2"),
        MutedInk = Hex("#BDB7AA"), GoldInk = Hex("#F2C25A"), BronzeInk = Hex("#B98C58"), PositiveInk = Hex("#8FD6A6");

    sealed class Cell
    {
        public RectTransform rect;
        public Image frame, glow;
        public GMMenuButton button;
        public Action show;
        public Action submit;
        public string key;
    }

    readonly List<Cell> cells = new();
    Action closed;
    Canvas canvas;
    GMMenuStyle style;
    RectTransform screen, detail;
    Page page;
    Filter filter;
    int focus = -1, openedFrame, firstContent;
    bool closing, stickRepeating;
    float nextMove;

    // ------------------------------------------------------------------ open and close

    /// Opens the page on this hero's Deeds ("knight" / "sorcerer"). closed runs after the page is gone.
    internal static GMDeedsScreen Open(string hero, Action closed)
    {
        if (Current) return Current;
        var host = new GameObject("DEEDS page", typeof(RectTransform));
        var page = host.AddComponent<GMDeedsScreen>();
        page.closed = closed;
        page.filter = hero == DeedsCatalogue.Sorcerer ? Filter.Sorcerer : Filter.Knight;
        Current = page;
        page.BuildScreen();
        return page;
    }

    void BuildScreen()
    {
        openedFrame = Time.frameCount;
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 350; // over the Muster Hall (300) and the pause menu
        gameObject.AddComponent<GraphicRaycaster>();
        if (!EventSystem.current)
        {
            var input = new GameObject("DEEDS input", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            input.transform.SetParent(transform, false);
        }
        style = new GMMenuStyle(GMUIRoot.Instance);
        var shade = Node(transform, "DEEDS shade", 0, 0, 0, 0);
        Stretch(shade);
        var veil = shade.gameObject.AddComponent<Image>();
        veil.color = new Color(0, 0, 0, .74f);
        veil.raycastTarget = true;
        // C7: a full-screen backdrop of the window's own panel texture (Frame_Box_Large_04_Background, sliced), so no
        // game world shows around the 16:9 frame at any window size. The frame itself stays on top.
        // The sprite has a transparent rim, so it reaches 12% past every screen edge: the rim falls off screen.
        var backdrop = Img(shade, Art.WindowBack, 0, 0, 0, 0, WindowFill, scale: .2f);
        Stretch(backdrop.rectTransform);
        backdrop.rectTransform.anchorMin = new Vector2(-.12f, -.12f);
        backdrop.rectTransform.anchorMax = new Vector2(1.12f, 1.12f);
        backdrop.type = Image.Type.Simple;
        backdrop.preserveAspect = false;
        backdrop.raycastTarget = false;
        var dim = Img(shade, Art.Vignette, 0, 0, 0, 0, new Color(0, 0, 0, .55f));
        dim.preserveAspect = false;
        Stretch(dim.rectTransform);
        dim.raycastTarget = false;
        Rebuild(null);
    }

    internal void Close()
    {
        if (closing) return;
        closing = true;
        ClosedFrame = Time.frameCount;
        DeedsStore.MarkAllRead();
        if (Current == this) Current = null;
        var then = closed;
        closed = null;
        gameObject.SetActive(false);
        Destroy(gameObject);
        then?.Invoke();
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    // ------------------------------------------------------------------ the page

    void SetPage(Page next)
    {
        if (next == page) return;
        page = next;
        Rebuild("tab" + (int)next);
    }

    void SetFilter(Filter next)
    {
        if (next == filter) return;
        filter = next;
        Rebuild("hero" + (int)next);
    }

    /// Builds the whole page again for the chosen page and hero; focus goes to the cell with this key, else the first row.
    void Rebuild(string focusKey)
    {
        if (screen)
        {
            screen.gameObject.SetActive(false);
            Destroy(screen.gameObject);
        }
        cells.Clear();
        focus = -1;
        screen = Node(transform, "DEEDS screen", 0, 0, 1920, 1080);
        screen.anchorMin = screen.anchorMax = screen.pivot = new Vector2(.5f, .5f);
        screen.anchoredPosition = Vector2.zero;
        FitMenu(screen, canvas);
        // C7 (owner: "background is not fully to the edges"): the window's panel texture, tiled far past every side of the
        // 1920x1080 page, as the page's first child, so no game world shows around the frame at any window shape.
        var backdrop = Img(screen, Art.WindowBack, -1500, -1500, 4920, 4080, Color.Lerp(WindowFill, Color.black, .35f));
        backdrop.type = Image.Type.Tiled;
        backdrop.preserveAspect = false;
        backdrop.raycastTarget = false;
        backdrop.transform.SetAsFirstSibling();
        BuildWindow();
        BuildHeader();
        BuildTabs();
        detail = Node(screen, "Detail", 1496, 222, 348, 728);
        firstContent = cells.Count;
        switch (page)
        {
            case Page.Paths: if (filter == Filter.Both) BuildPathsBoth(); else BuildPaths(Hero(filter)); break;
            case Page.Lords: BuildLords(); break;
            case Page.Domains: BuildDomains(); break;
            default: BuildFeats(); break;
        }
        var back = style.Button(screen, "BACK", 76, 962, 220, Close, 48, icon: GMMenuDressingArt.Piece.Back);
        var backCell = AddCell((RectTransform)back.transform, null, null, Close, "back");
        backCell.button = back;
        int index = focusKey == null ? -1 : cells.FindIndex(c => c.key == focusKey);
        Focus(index >= 0 ? index : Mathf.Min(firstContent, cells.Count - 1));
        // Focus on a tab or a hero choice: the panel still shows the page's first row.
        if (focus >= 0 && cells[focus].show == null && firstContent < cells.Count) cells[firstContent].show?.Invoke();
    }

    static string Hero(Filter filter) => filter == Filter.Sorcerer ? DeedsCatalogue.Sorcerer : DeedsCatalogue.Knight;

    IEnumerable<DeedDef> Shown => filter == Filter.Both ? DeedsCatalogue.All : DeedsCatalogue.For(Hero(filter));

    static DeedKind[] KindsOf(Page page) => page switch
    {
        Page.Paths => new[] { DeedKind.Path },
        Page.Lords => new[] { DeedKind.Lord, DeedKind.LordWins },
        Page.Domains => new[] { DeedKind.Domain },
        _ => new[] { DeedKind.Feat },
    };

    void BuildWindow()
    {
        // Frame_Box_Large_04 (+ _Background tinted #262b2e), the mock's window at 40, 50, 1840 x 980.
        Img(screen, Art.WindowBack, 54, 64, 1812, 952, WindowFill, scale: .2f);
        Grain(screen, 96, 106, 1728, 868);
        var vignette = Img(screen, Art.Vignette, 56, 66, 1808, 948, new Color(0, 0, 0, .38f));
        vignette.preserveAspect = false;
        Img(screen, Art.WindowFrame, 18, 28, 1884, 1024, Color.white, scale: .2f);
    }

    void BuildHeader()
    {
        Img(screen, Art.Emblem, 76, 64, 72, 72, Color.white);
        Text(screen, "DEEDS", 160, 60, 230, 76, 52, ParchmentInk, heading: true);
        int done = DeedsStore.DoneCount, total = DeedsCatalogue.Count;
        Text(screen, $"{done} of {total}", 400, 62, 300, 44, 30, GoldInk, heading: true);
        Bar(screen, 400, 112, 300, 16, total == 0 ? 0 : done / (float)total, GoldInk);
        Text(screen, "SHOW DEEDS FOR", 846, 92, 266, 52, 24, BronzeInk, align: TextAlignmentOptions.MidlineRight);
        for (int i = 0; i < 3; i++)
        {
            var which = (Filter)i;
            bool on = which == filter;
            float x = 1124 + 240 * i;
            var rect = Node(screen, "Hero " + which, x, 92, 232, 52);
            Img(rect, Art.SegmentBack, 4, 4, 224, 44, on ? SelectedFill : RowFill, scale: .19f);
            Img(rect, Art.Segment, 0, 0, 232, 52, on ? GoldInk : Color.white, scale: .203f);
            string name = which == Filter.Both ? "Both" : DeedsCatalogue.HeroName(Hero(which));
            Text(rect, name, 12, 0, 208, 52, 24, on ? GoldInk : MutedInk, align: TextAlignmentOptions.Midline);
            AddCell(rect, null, null, () => SetFilter(which), "hero" + i, Art.FocusBar);
        }
    }

    void BuildTabs()
    {
        var shown = Shown.ToList();
        for (int i = 0; i < PageNames.Length; i++)
        {
            var which = (Page)i;
            bool on = which == page;
            var kinds = KindsOf(which);
            var rows = shown.Where(d => kinds.Contains(d.Kind)).ToList();
            int done = rows.Count(d => DeedsStore.IsDone(d.Id));
            float x = 76 + 308 * i;
            // C7: the thin spiked tab bar held only half the words' height; the tabs now use the hero filter's owned
            // segment plate (Frame_Bar_Medium, sliced), whose inside fits 24 px words, the count on the same baseline.
            var rect = Node(screen, "Tab " + PageNames[i], x, 156, 300, 56);
            Img(rect, Art.SegmentBack, 4, 4, 292, 48, on ? SelectedFill : RowFill, scale: .19f);
            Img(rect, Art.Segment, 0, 0, 300, 56, on ? GoldInk : Color.white, scale: .203f);
            string count = Ink($"<size=24>{done} of {rows.Count}</size>", on ? GoldInk : MutedInk);
            Text(rect, $"{PageNames[i]}  {count}", 24, 0, 236, 56, 26, on ? GoldInk : ParchmentInk, heading: true,
                align: TextAlignmentOptions.Midline, wrap: false);
            if (rows.Any(d => DeedsStore.IsUnread(d.Id))) Pip(rect, 270, 6, 18);
            AddCell(rect, null, null, () => SetPage(which), "tab" + i, Art.FocusBar);
        }
        var rail = Img(screen, Art.Rail, 76, 222, 1400, 18, Color.white);
        rail.preserveAspect = false;
    }

    // ------------------------------------------------------------------ focus and input

    Cell AddCell(RectTransform rect, Action show, string deed, Action submit = null, string key = null, Art? frame = null,
        float pad = 4)
    {
        var cell = new Cell { rect = rect, show = show, submit = submit, key = key ?? deed };
        float w = rect.rect.width, h = rect.rect.height;
        cell.glow = Img(rect, Art.Glow, -40, -26, w + 80, h + 52, WithAlpha(GoldInk, .42f));
        cell.glow.preserveAspect = false;
        cell.glow.transform.SetAsFirstSibling();
        cell.glow.enabled = false;
        if (frame is Art art)
        {
            cell.frame = art == Art.FocusBar
                ? Img(rect, art, -pad, -pad, w + 2 * pad, h + 2 * pad, GoldInk, scale: Mathf.Min(.09f, (h + 2 * pad) / 377f))
                : Img(rect, art, -pad, -pad, w + 2 * pad, h + 2 * pad, GoldInk, slice: 248, scale: .14f);
            cell.frame.enabled = false;
        }
        Hit(rect);
        int index = cells.Count;
        Hook(rect, EventTriggerType.PointerEnter, _ => Focus(index));
        if (submit != null) Hook(rect, EventTriggerType.PointerClick, _ => submit());
        cells.Add(cell);
        return cell;
    }

    void Focus(int index)
    {
        if (index < 0 || index >= cells.Count) return;
        if (focus >= 0 && focus < cells.Count) Paint(cells[focus], false);
        focus = index;
        var cell = cells[index];
        Paint(cell, true);
        if (cell.show != null)
        {
            ClearDetail();
            cell.show();
        }
    }

    static void Paint(Cell cell, bool on)
    {
        if (cell.glow) cell.glow.enabled = on && !cell.button;
        if (cell.frame) cell.frame.enabled = on;
        if (cell.button) cell.button.SetPicked(on);
    }

    void ClearDetail()
    {
        foreach (Transform child in detail)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    void Move(Vector2 direction)
    {
        if (focus < 0 || focus >= cells.Count) { Focus(firstContent); return; }
        var from = Centre(cells[focus].rect);
        // y grows downwards on the page; input up means a smaller y.
        var d = new Vector2(direction.x, -direction.y);
        int best = -1;
        float bestScore = float.MaxValue;
        for (int i = 0; i < cells.Count; i++)
        {
            if (i == focus) continue;
            var delta = Centre(cells[i].rect) - from;
            float along = Vector2.Dot(delta, d);
            if (along <= 4) continue;
            float across = Mathf.Abs(d.x != 0 ? delta.y : delta.x);
            float score = along + 2.2f * across;
            if (score < bestScore) { bestScore = score; best = i; }
        }
        if (best >= 0) Focus(best);
    }

    Vector2 Centre(RectTransform rect)
    {
        var world = rect.TransformPoint(rect.rect.center);
        var local = screen.InverseTransformPoint(world);
        return new Vector2(local.x, -local.y);
    }

    void Update()
    {
        if (closing || Time.frameCount == openedFrame) return;
        var key = Keyboard.current;
        var pad = Gamepad.current;
        if (key?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true ||
            pad?.startButton.wasPressedThisFrame == true)
        {
            Close();
            return;
        }
        int step = key?.qKey.wasPressedThisFrame == true || pad?.leftShoulder.wasPressedThisFrame == true ? -1 :
            key?.eKey.wasPressedThisFrame == true || pad?.rightShoulder.wasPressedThisFrame == true ? 1 : 0;
        if (step != 0)
        {
            SetPage((Page)(((int)page + step + PageNames.Length) % PageNames.Length));
            return;
        }
        int hero = pad?.leftTrigger.wasPressedThisFrame == true ? -1 : pad?.rightTrigger.wasPressedThisFrame == true ? 1 : 0;
        if (hero != 0)
        {
            SetFilter((Filter)(((int)filter + hero + 3) % 3));
            return;
        }
        var direction = Direction(key, pad);
        if (direction != Vector2.zero) Move(direction);
        if (key?.enterKey.wasPressedThisFrame == true || key?.numpadEnterKey.wasPressedThisFrame == true ||
            key?.spaceKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true)
            if (focus >= 0 && focus < cells.Count) cells[focus].submit?.Invoke();
    }

    Vector2 Direction(Keyboard key, Gamepad pad)
    {
        if (key?.leftArrowKey.wasPressedThisFrame == true || key?.aKey.wasPressedThisFrame == true ||
            pad?.dpad.left.wasPressedThisFrame == true) return Vector2.left;
        if (key?.rightArrowKey.wasPressedThisFrame == true || key?.dKey.wasPressedThisFrame == true ||
            pad?.dpad.right.wasPressedThisFrame == true) return Vector2.right;
        if (key?.upArrowKey.wasPressedThisFrame == true || key?.wKey.wasPressedThisFrame == true ||
            pad?.dpad.up.wasPressedThisFrame == true) return Vector2.up;
        if (key?.downArrowKey.wasPressedThisFrame == true || key?.sKey.wasPressedThisFrame == true ||
            pad?.dpad.down.wasPressedThisFrame == true) return Vector2.down;
        if (pad == null) return Vector2.zero;
        var stick = pad.leftStick.ReadValue();
        if (stick.sqrMagnitude < .13f) stickRepeating = false;
        if (stick.sqrMagnitude <= .35f || stickRepeating && Time.unscaledTime < nextMove) return Vector2.zero;
        nextMove = Time.unscaledTime + (stickRepeating ? .12f : .29f);
        stickRepeating = true;
        return Mathf.Abs(stick.x) > Mathf.Abs(stick.y) ? new Vector2(Mathf.Sign(stick.x), 0) : new Vector2(0, Mathf.Sign(stick.y));
    }

    // ------------------------------------------------------------------ drawing helpers

    internal static Color Hex(string html) => ColorUtility.TryParseHtmlString(html, out var colour) ? colour : Color.magenta;

    /// A pack sprite in its own colour (the shared Picture() keeps most pack frames white; this page tints them).
    internal static Image Img(Transform parent, Art art, float x, float y, float w, float h, Color tint, float slice = 0, float scale = 0)
    {
        var sprite = slice > 0 ? GMDeedsArt.Sliced(art, slice) : GMDeedsArt.Get(art);
        var image = Picture(parent, sprite, x, y, w, h, tint);
        image.color = tint;
        if (scale > 0)
        {
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f / scale;
            image.preserveAspect = false;
        }
        return image;
    }

    /// Leather grain multiplied over a plate (the card leather the map plates use).
    internal static void Grain(Transform parent, float x, float y, float w, float h)
    {
        var leather = GMPickCardArt.Load();
        if (!leather || !leather.grainMultiply) return;
        var grain = Node(parent, "Leather grain", x, y, w, h).gameObject.AddComponent<RawImage>();
        grain.texture = leather.LeatherTexture;
        grain.material = leather.LeatherMultiply;
        grain.uvRect = new Rect(0, 0, w / 1024f, h / 1024f);
        grain.raycastTarget = false;
    }

    /// A tinted cloth banner, leather grain clipped to its shape.
    internal static Image Cloth(Transform parent, float x, float y, float w, float h, Color tint)
    {
        var banner = Img(parent, Art.Banner, x, y, w, h, tint);
        banner.preserveAspect = false;
        banner.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        Grain(banner.transform, 0, 0, w, h);
        return banner;
    }

    /// A plate: Frame_Box_Medium_23 background tinted, grain, and a pack frame.
    internal static RectTransform Plate(Transform parent, string name, float x, float y, float w, float h, Color fill, Art frame = Art.CardFrame)
    {
        var rect = Node(parent, name, x, y, w, h);
        Img(rect, Art.PlateBack, 6, 6, w - 12, h - 12, fill, slice: 120, scale: .14f);
        Grain(rect, 12, 12, w - 24, h - 24);
        Img(rect, frame, 0, 0, w, h, Color.white, slice: 248, scale: .14f);
        return rect;
    }

    /// A skill or row block: Box_Medium_Parchment_01 9-sliced and tinted.
    internal static RectTransform Block(Transform parent, string name, float x, float y, float w, float h, Color fill)
    {
        var rect = Node(parent, name, x, y, w, h);
        Img(rect, Art.Block, 0, 0, w, h, fill, scale: .2f);
        return rect;
    }

    internal static void Bar(Transform parent, float x, float y, float w, float h, float fill, Color ink)
    {
        float scale = h / 128f;
        Img(parent, Art.CountBarBack, x, y, w, h, RecessFill, scale: scale);
        float filled = Mathf.Clamp01(fill) * w;
        if (filled >= 2 * h) Img(parent, Art.CountBarBack, x, y, filled, h, ink, scale: scale);
        Img(parent, Art.CountBar, x, y, w, h, Color.white, scale: scale);
    }

    /// The new-Deed dot: a gold glow dot and a small diamond.
    internal static void Pip(Transform parent, float x, float y, float size)
    {
        var glow = Img(parent, Art.GlowDot, x - size * .6f, y - size * .6f, size * 2.2f, size * 2.2f, WithAlpha(GoldInk, .7f));
        glow.name = "New Deed glow";
        var mark = Img(parent, Art.Pip, x, y, size, size, GoldInk);
        mark.name = "New Deed";
    }

    void Rule(Transform parent, float x, float y, float w, Color tint) =>
        Img(parent, Art.Line, x, y, w, 14, WithAlpha(tint, .85f), scale: .22f);

    TMP_Text Caption(Transform parent, string text, float x, float y, float w, Color? ink = null)
    {
        var label = Text(parent, text, x, y, w, 28, 24, ink ?? BronzeInk, wrap: false);
        label.characterSpacing = 2;
        return label;
    }

    TMP_Text Text(Transform parent, string text, float x, float y, float w, float h, float size, Color ink,
        bool heading = false, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, bool wrap = true)
    {
        var label = style.Label(parent, text, x, y, w, h, size, ink, heading: heading);
        label.enableAutoSizing = false;
        label.fontSize = label.fontSizeMax = Mathf.Max(24, size);
        label.alignment = align;
        label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        return label;
    }

    /// Shrinks a heading toward 30 px (never under 24) until it fits on its box.
    internal static void FitHeading(TMP_Text label, float smallest = 30)
    {
        var box = label.rectTransform.rect;
        while (label.fontSize > smallest)
        {
            var size = label.GetPreferredValues(label.text, label.textWrappingMode == TextWrappingModes.NoWrap ? 9999 : box.width, 9999);
            if (size.x <= box.width + .5f && size.y <= box.height + .5f) return;
            label.fontSize = label.fontSizeMax = Mathf.Max(smallest, label.fontSize - 2);
        }
    }

    /// True when the text fits on its box (used to leave out an optional sentence rather than spill it).
    internal static bool Fits(TMP_Text label)
    {
        var box = label.rectTransform.rect;
        var size = label.GetPreferredValues(label.text, box.width, 9999);
        return size.y <= box.height + .5f;
    }

    static void DropIfLong(TMP_Text label)
    {
        if (label && !Fits(label)) label.gameObject.SetActive(false);
    }
}
