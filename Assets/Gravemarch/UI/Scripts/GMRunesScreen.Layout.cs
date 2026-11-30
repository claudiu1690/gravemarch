using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class GMRunesScreen
{
    const float FrameWidth = 1800, FrameHeight = 984, LeftWidth = 1018, RightWidth = 654, BodySize = 27;
    const float LeftColumn = 54, DomainColumn = 1092, FooterTop = 897, FooterButtonTop = 904;
    const float TextPadding = 16, PouchBottom = 776, TipTop = 779, TipWidth = 592, TipHeight = 115;
    const float PanelTrimScale = 8, OuterTrimScale = 8, BarTrimScale = 18;
    // The stock sprites have transparent margins. These are the inward depths of the
    // painted rails at the slice multipliers above, in 1080p layout units.
    const float PanelRail = 12, FrameRail = 20, BarRail = 5;
    static readonly Color Iron = new Color32(25, 27, 30, 255);
    static readonly Color InsetIron = new Color32(17, 19, 22, 255);
    static readonly Color IronTrim = new Color32(117, 121, 127, 255);
    static readonly Color PlateTrim = new Color32(149, 144, 140, 255);
    static readonly string[] PauseTabs = { "SKILLS", "STATS", "DOMAINS", "RUNES" };

    bool Reflow()
    {
        float height = canvas ? canvas.pixelRect.height : Screen.height;
        float width = canvas ? canvas.pixelRect.width : Screen.width;
        float scale = Mathf.Min(height / 1080f, width / 1920f) / (canvas ? canvas.scaleFactor : 1);
        if (panel && layoutLookOnly == lookOnly)
        {
            panel.localScale = Vector3.one * scale;
            return false;
        }

        if (panel)
        {
            panel.gameObject.SetActive(false);
            Destroy(panel.gameObject);
            hits.Clear();
            focus = hover = drag = -1;
        }
        layoutLookOnly = lookOnly;
        swordLabel = null;
        swapPlate = null;
        previousDetail = null;
        BuildLayout();
        panel.localScale = Vector3.one * scale;
        return true;
    }

    void BuildLayout()
    {
        if (!hitShield)
        {
            hitShield = (RectTransform)transform;
            var shield = hitShield.gameObject.AddComponent<Image>();
            shield.sprite = sprites.vignette;
            shield.color = new Color32(8, 10, 14, 239);
            Hook(hitShield, EventTriggerType.PointerClick, _ => CancelHold());
        }

        panel = Node(transform, "RUNES frame", 0, 0, FrameWidth, FrameHeight);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f);
        panel.anchoredPosition = Vector2.zero;
        BuildBacking();
        bool pauseTab = selectTab != null;
        float bodyTop = pauseTab ? 156 : 112;
        const float socketTop = 164, socketSize = 104, swordBottom = 558, pouchTop = 566;

        TitlePlate(panel, pauseTab ? "PAUSED" : "RUNES", LeftColumn, 16, 216, 76, 37);
        string hero = GM.I && GM.I.campaign != null ? GM.I.campaign.look?.name : null;
        Label(panel, (string.IsNullOrWhiteSpace(hero) ? "Knight" : hero) + " · Level " + GameState.Level,
            294, 25, 690, 58, BodySize, Muted);
        if (!pauseTab) Line(panel, LeftColumn, 93, FrameWidth - 2 * LeftColumn, 6);
        if (pauseTab) BuildTabs(panel, selectTab, 3);

        var swordBand = Plate(panel, "Greatsword panel", LeftColumn, bodyTop, LeftWidth, swordBottom - bodyTop);
        TitlePlate(swordBand, "YOUR GREATSWORD", 25, 11, 310, 69, 30);
        lookLabel = Label(swordBand, "", 357, 16, 457, 50, BodySize, Muted, name: "Greatsword look");
        previewLabel = Label(swordBand, "Preview", 832, 16, 154, 50, BodySize, GMUIStyle.Gold, center: true);
        swordImage = Node(swordBand, "Sword only", 69, 70, 880, 132).gameObject.AddComponent<RawImage>();
        swordImage.raycastTarget = false;
        if (sword == null) sword = new SwordView(swordImage);
        else sword.Attach(swordImage);

        for (int i = 0; i < sockets.Length; i++)
        {
            float x = i == Hilt ? 351 : 697;
            const float captionWidth = 320;
            float captionX = x - captionWidth / 2;
            Line(swordBand, x - 2, 141, 4, 31);
            var tile = sockets[i] = MakeJewel(swordBand, i, x - socketSize / 2, socketTop, socketSize, true);
            string socket = i == Hilt ? "Hilt" : "Tip";
            Label(swordBand, socket.ToUpperInvariant() + " SOCKET", captionX, 270, captionWidth, 29, 24, Bronze, true);
            tile.name = Label(swordBand, "", captionX, 299, captionWidth, 40, BodySize, center: true, name: socket + " rune name");
            tile.points = Label(swordBand, "", captionX, 337, captionWidth, 39, 24, Muted, true, name: socket + " rune points");
        }
        if (!lookOnly)
            swapPlate = BuildButton(swordBand, "SWAP THE TWO", 379, 376, 260, 58, SwapSockets, Swap);

        var pouchBand = Plate(panel, "Rune pouch panel", LeftColumn, pouchTop, LeftWidth, PouchBottom - pouchTop);
        TitlePlate(pouchBand, "RUNE POUCH", 25, 6, 232, 69, 30);
        const float groupWidth = 240, step = 76, stoneTop = 95, size = 68;
        for (int group = 0; group < Domains.Length; group++)
        {
            float left = 29 + group * groupWidth;
            Label(pouchBand, Domains[group].ToString().ToUpperInvariant(), left, 73, groupWidth, 23, 24,
                DomainInk(Domains[group]), true);
            if (group > 0) Line(pouchBand, left - 2, 76, 4, 98);
            for (int grade = 0; grade < 3; grade++)
            {
                int n = group * 3 + grade;
                float x = left + groupWidth / 2 - size / 2 + (grade - 1) * step;
                var tile = pouch[n] = MakeJewel(pouchBand, n + FirstStone, x, stoneTop, size, false);
                tile.count = Label(pouchBand, "", x, 156, size, 32, 24, center: true,
                    name: StoneAt(n + FirstStone).Name + " count");
            }
        }
        var domains = Plate(panel, "Domain points panel", DomainColumn, bodyTop, RightWidth, FooterTop - bodyTop - 9);
        BuildDomains(domains);

        hint = Label(panel, "", LeftColumn + 22, TipTop + 12, LeftWidth - TipWidth - 58, 88, BodySize, Muted,
            name: "Pouch instructions");
        Line(panel, LeftColumn, FooterTop, FrameWidth - 2 * LeftColumn, 6);
        if (pauseTab)
        {
            BuildButton(panel, "RESUME", LeftColumn, FooterButtonTop, 222, 58, RequestClose, Back);
            BuildButton(panel, "OPTIONS", 291, FooterButtonTop, 222, 58, () =>
            {
                selectTab(0);
                root.OpenOptions();
            }, Options);
            BuildButton(panel, "QUIT TO TITLE", 528, FooterButtonTop, 270, 58, () =>
            {
                selectTab(0);
                GameRequests.QuitToTitle?.Invoke();
            }, Quit);
        }
        else BuildButton(panel, "BACK", LeftColumn, FooterButtonTop, 204, 58, RequestClose, Back);

        tipCard = Plate(panel, "Rune tooltip", LeftColumn + LeftWidth - TipWidth, TipTop, TipWidth, TipHeight);
        tipText = Label(tipCard, "", 34, 27, TipWidth - 68, TipHeight - 54, 23,
            name: "Rune tooltip text");
        tipCard.gameObject.SetActive(false);
    }

    RectTransform Plate(Transform parent, string name, float x, float y, float width, float height)
    {
        var rect = Node(parent, name, x, y, width, height);
        Layer(rect, sprites.plateBack, InsetIron, true, PanelTrimScale);
        AddIronGrain(rect, 10);
        Layer(rect, sprites.plate, IronTrim, true, PanelTrimScale);
        return rect;
    }

    void BuildBacking()
    {
        Layer(panel, root.runeArt?.oak ? root.runeArt.oak : sprites.plateBack, Iron, true, 2);
        AddIronGrain(panel, 18);
        Layer(panel, sprites.frame, IronTrim, true, OuterTrimScale);
    }

    void AddIronGrain(RectTransform rect, float inset)
    {
        var sheet = root.pause ? root.pause.sheet : null;
        var grain = sheet && sheet.ground ? sheet.ground.transform.Find("SPR_Grain")?.GetComponent<Image>() : null;
        if (!grain || !grain.sprite) return;

        // Reuse only the fine grain. Its tile size stays at the Build Sheet's native screen scale.
        var texture = Layer(rect, grain.sprite, new Color32(48, 51, 56, 62));
        texture.type = Image.Type.Tiled;
        texture.pixelsPerUnitMultiplier = 2 * grain.pixelsPerUnitMultiplier;
        texture.rectTransform.offsetMin = new Vector2(inset, inset);
        texture.rectTransform.offsetMax = -texture.rectTransform.offsetMin;
    }

    Image BarPlate(RectTransform rect, Color trim)
    {
        Layer(rect, sprites.plateBack, Iron, true, BarTrimScale);
        return Layer(rect, sprites.plate, trim, true, BarTrimScale);
    }

    void TitlePlate(Transform parent, string text, float x, float y, float w, float h, float size)
    {
        var rect = Node(parent, text + " title plate", x, y, w, h);
        BarPlate(rect, IronTrim);
        Label(rect, text, 24, 0, w - 48, h, size, center: true, heading: true);
    }

    Tile MakeJewel(RectTransform parent, int id, float x, float y, float size, bool socket)
    {
        var tile = new Tile { rect = Node(parent, socket ? id == Hilt ? "Hilt socket" : "Tip socket" : StoneAt(id).Name,
            x, y, size, size) };
        tile.recess = Layer(tile.rect, sprites.recess, new Color32(42, 44, 49, 255));
        tile.recess.preserveAspect = true;
        tile.ring = Layer(tile.rect, sprites.socket, IronTrim);
        tile.ring.preserveAspect = true;
        if (!socket)
        {
            float gradeSize = size * (StoneAt(id).Grade == RuneGrade.Lesser ? .43f : StoneAt(id).Grade == RuneGrade.Greater ? .51f : .61f);
            float inset = (size - gradeSize) / 2;
            var outline = sprites.Stone(Array.IndexOf(Domains, StoneAt(id).Domain));
            tile.imprint = Picture(tile.rect, outline, inset, inset, gradeSize, gradeSize, new Color32(24, 26, 30, 255));
            tile.imprint.material = sprites.StoneMaterial;
        }
        tile.jewel = Node(tile.rect, "Stone and setting", 0, 0, size, size);
        tile.jewel.anchorMin = tile.jewel.anchorMax = tile.jewel.pivot = Vector2.one * .5f;
        tile.jewel.anchoredPosition = Vector2.zero;
        tile.stone = Picture(tile.jewel, null, size * .12f, size * .12f, size * .76f, size * .76f, Color.white);
        tile.stone.material = sprites.StoneMaterial;
        tile.mark = Picture(tile.jewel, null, size * .33f, size * .33f, size * .34f, size * .34f, Color.white);
        tile.sheen = Picture(tile.jewel, sprites.sheen, size * .12f, size * .12f, size * .76f, size * .76f, Color.white);
        tile.light = Layer(tile.rect, sprites.bronzeRing, Color.clear);
        tile.light.preserveAspect = true;
        if (socket)
        {
            tile.flash = Picture(tile.rect, sprites.bronzeRing, 0, 0, size, size, Color.white);
            tile.flash.rectTransform.pivot = Vector2.one * .5f;
            tile.flash.rectTransform.anchoredPosition = new Vector2(size / 2, -size / 2);
            tile.flash.enabled = false;
        }
        var selection = Layer(tile.rect, sprites.bronzeRing, GMUIStyle.Gold);
        selection.preserveAspect = true;
        Bind(tile.rect, id, selection);
        Hook(tile.rect, EventTriggerType.BeginDrag, data => BeginDrag(id, (PointerEventData)data));
        Hook(tile.rect, EventTriggerType.Drag, _ => { }); // EventSystem needs a drag target to send EndDrag.
        Hook(tile.rect, EventTriggerType.EndDrag, data => EndDrag((PointerEventData)data));
        return tile;
    }

    void BeginDrag(int id, PointerEventData data)
    {
        if (lookOnly || data.button != PointerEventData.InputButton.Left) return;
        if (IsStone(id) && RuneBook.Available(StoneAt(id)) > 0) { drag = id; PickUp(id, false); }
        else if (IsSocket(id) && actual[id] != null) drag = id;
    }

    void EndDrag(PointerEventData data)
    {
        int from = drag;
        drag = -1;
        if (from < 0) return;
        int to = -1;
        foreach (var entry in hits)
            if (RectTransformUtility.RectangleContainsScreenPoint(entry.Value.rect, data.position, data.pressEventCamera))
            {
                to = entry.Key;
                break;
            }
        if (IsStone(from) && IsSocket(to) && held != null) PlaceRune(held, to);
        else if (IsSocket(from) && (IsStone(to) ||
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)pouch[0].rect.parent, data.position, data.pressEventCamera)))
            Unsocket(from);
        else if (IsStone(from)) CancelHold();
    }

    void Bind(RectTransform rect, int id, Image edge, Action action = null)
    {
        var hit = rect.GetComponent<Image>();
        if (!hit) hit = rect.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        hit.raycastTarget = true;
        if (edge) edge.enabled = false;
        hits[id] = new Hit { rect = rect, edge = edge, action = action };
        Hook(rect, EventTriggerType.PointerEnter, _ => Point(id));
        Hook(rect, EventTriggerType.PointerExit, _ => { if (hover == id) Point(-1); });
        Hook(rect, EventTriggerType.PointerClick, data => Click(id, (PointerEventData)data));
    }

    Image BuildButton(Transform parent, string caption, float x, float y, float w, float h, Action action, int id = -1,
        bool inventoryArt = true)
    {
        var rect = Node(parent, caption, x, y, w, h);
        Image rim;
        if (inventoryArt) rim = BarPlate(rect, PlateTrim);
        else
        {
            Layer(rect, sprites.buttonBack, Oak, true);
            Layer(rect, sprites.grain, new Color(.90f, .61f, .34f, .16f));
            rim = Layer(rect, sprites.button, Bronze, true);
        }
        if (id >= 0)
        {
            var edge = Layer(rect, rim.sprite, GMUIStyle.Gold, true, rim.pixelsPerUnitMultiplier);
            Bind(rect, id, edge, action);
        }
        else
        {
            var target = rect.gameObject.AddComponent<Image>();
            target.color = Color.clear;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rim;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            button.onClick.AddListener(() => action());
        }
        float inset = inventoryArt ? 26 : 0;
        Label(rect, caption, inset, 0, w - 2 * inset, h, inventoryArt ? 24 : BodySize,
            center: true, name: caption + " button label");
        return rim;
    }

    void BuildTabs(Transform parent, Action<int> action, int active)
    {
        for (int i = 0; i < PauseTabs.Length; i++)
        {
            int index = i;
            var rim = BuildButton(parent, PauseTabs[i], LeftColumn + i * 230, 93, 215, 58, () => action(index));
            if (i == active) rim.color = GMUIStyle.Gold;
        }
    }

    void UpdateTip(int id)
    {
        string text = "";
        if (IsStone(id))
        {
            var rune = StoneAt(id);
            int n = RuneBook.Available(rune);
            text = TipTitle(rune) + (n == 0 ? "\nNone owned. Lords and treasure chests carry runes." :
                $"\n{PointsText(rune)} · {GlowWords(rune.Domain)} glow · {n} in pouch");
        }
        else if (IsSocket(id))
        {
            var rune = actual[id];
            text = rune == null ? "Empty socket. Pick a rune from the pouch to fill it." :
                $"{TipTitle(rune)}\n{PointsText(rune)} · {GlowWords(rune.Domain)} glow" +
                (lookOnly ? "" : " · Right-click to remove");
        }
        else if (id == Swap && FirstEmpty() >= 0) text = "Needs a rune in both sockets.";
        tipCard.gameObject.SetActive(text.Length > 0);
        tipText.text = text;
    }

    static string TipTitle(DomainRune rune) =>
        $"<color=#{ColorUtility.ToHtmlStringRGB(DomainInk(rune.Domain))}>{rune.Name.ToUpperInvariant()}</color>";

    static string GlowWords(Domain domain) => domain switch
    {
        Domain.Frost => "glacier blue", Domain.Hex => "violet", Domain.Blood => "dark wine", _ => "ivory"
    };

    static void Hook(RectTransform rect, EventTriggerType type, Action<BaseEventData> action)
    {
        var trigger = rect.GetComponent<EventTrigger>() ?? rect.gameObject.AddComponent<EventTrigger>();
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(data => action(data));
        trigger.triggers.Add(entry);
    }

    static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        GMBuildSheet.TL(rect, x, y, w, h);
        return rect;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static Image Layer(RectTransform parent, Sprite sprite, Color color, bool sliced = false, float sliceMultiplier = 2.3f)
    {
        var image = Picture(parent, sprite, 0, 0, 0, 0, color);
        image.preserveAspect = false;
        Stretch(image.rectTransform);
        if (sliced)
        {
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = sliceMultiplier;
        }
        return image;
    }

    static Image Picture(Transform parent, Sprite sprite, float x, float y, float w, float h, Color tint)
    {
        var image = Node(parent, sprite ? sprite.name : "Icon", x, y, w, h).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = tint;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    void Line(RectTransform parent, float x, float y, float w, float h)
    {
        var line = Picture(parent, sprites.line, x, y, w, h, new Color32(114, 112, 106, 190));
        if (h > w)
        {
            GMBuildSheet.TL(line.rectTransform, x, y, h, w);
            line.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
        }
        line.preserveAspect = false;
    }

    TMP_Text Label(Transform parent, string text, float x, float y, float w, float h, float size,
        Color? color = null, bool center = false, bool heading = false, string name = null)
    {
        var label = Node(parent, name ?? text, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        var type = heading ? display : body;
        if (type) label.font = type;
        label.text = text;
        label.fontSize = label.fontSizeMax = size;
        label.fontSizeMin = 16;
        label.enableAutoSizing = true;
        label.color = color ?? GMUIStyle.Parchment;
        label.alignment = center ? TextAlignmentOptions.Midline : TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false;
        return label;
    }

#if GM_SANDBOX
    internal int AuditLayout(int width, int height, string state, ICollection<string> report)
    {
        Canvas.ForceUpdateCanvases();
        int violations = 0;
        var lines = new List<(TMP_Text label, Rect bounds)>();
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var screen = new Rect(0, 0, width, height);
        float scale = Mathf.Min(width / 1920f, height / 1080f);
        float padding = TextPadding * scale;
        Rect frame = ScreenRect(panel);
        if (!Contains(screen, frame) || Mathf.Abs(frame.width - FrameWidth * scale) > 1 ||
            Mathf.Abs(frame.height - FrameHeight * scale) > 1)
            Fail(panel.name, $"frame {frame} does not fit the target resolution");

        // EventTrigger controls (including sockets and pouch slots) and standard uGUI buttons.
        var controls = hits.Values.Select(hit => hit.rect)
            .Concat(panel.GetComponentsInChildren<Button>().Where(button => button.isActiveAndEnabled)
                .Select(button => (RectTransform)button.transform))
            .Where(rect => rect.gameObject.activeInHierarchy)
            .Distinct().Select(rect => (rect, bounds: ScreenRect(rect))).ToArray();
        var plateRails = new Dictionary<RectTransform, float> { [panel] = FrameRail };
        foreach (var image in panel.GetComponentsInChildren<Image>())
            if (image.isActiveAndEnabled && sprites.plate && image.sprite == sprites.plate)
                plateRails[(RectTransform)image.rectTransform.parent] =
                    image.pixelsPerUnitMultiplier == BarTrimScale ? BarRail : PanelRail;
        var plates = plateRails.Keys.Where(rect => rect != panel && !controls.Any(control => control.rect == rect))
            .Select(rect => (rect, bounds: ScreenRect(rect))).ToArray();
        Rect detailViewport = ScreenRect(detailScroll.viewport);
        int textCount = 0;
        foreach (var label in panel.GetComponentsInChildren<TMP_Text>())
        {
            if (!label.isActiveAndEnabled || string.IsNullOrWhiteSpace(label.text) ||
                label.color.a * label.canvasRenderer.GetInheritedAlpha() <= 0) continue;

            textCount++;
            label.ForceMeshUpdate();
            if (label.isTextOverflowing || label.isTextTruncated)
                Fail(label.name, "TMP reports overflow or truncation");
            if (label.fontSize < 16)
                Fail(label.name, $"font size {label.fontSize:0.##} is below 16 at the reference scale");

            bool scrolls = label == detailText;
            var owner = scrolls ? detailPlate : (RectTransform)label.transform.parent;
            Rect ownerInset = Padded(owner, ScreenRect(owner));
            Rect labelBox = ScreenRect(label.rectTransform);
            var renderedLines = new Dictionary<int, Rect>();
            var info = label.textInfo;
            bool outsideTextBox = false;
            for (int i = 0; i < info.characterCount; i++)
            {
                var character = info.characterInfo[i];
                if (!character.isVisible || character.color.a == 0) continue;
                var rect = ProjectBounds(label.rectTransform, character.bottomLeft, character.topRight);
                outsideTextBox |= !Contains(labelBox, rect, 1);
                // The Domain text can scroll. Audit its whole text box for overflow and the visible
                // portion of each glyph for plate padding and collisions.
                if (scrolls)
                {
                    if (!rect.Overlaps(detailViewport)) continue;
                    rect = Intersection(rect, detailViewport);
                }
                renderedLines[character.lineNumber] = renderedLines.TryGetValue(character.lineNumber, out var line)
                    ? Union(line, rect) : rect;
            }
            if (renderedLines.Count == 0 && !scrolls) Fail(label.name, "non-empty label renders no characters");
            if (outsideTextBox) Fail(label.name, $"rendered characters overflow the text box {labelBox}");
            foreach (var entry in renderedLines)
            {
                var bounds = entry.Value;
                if (!Contains(ownerInset, bounds))
                    Fail(label.name, $"line {entry.Key + 1} {bounds} breaks the {padding:0.##} px inset of {owner.name} {ownerInset}");
                if (owner != panel && !Contains(Padded(panel, frame), bounds))
                    Fail(label.name, $"line {entry.Key + 1} {bounds} breaks the {padding:0.##} px inset of {panel.name}");
                lines.Add((label, bounds));
            }
        }
        if (textCount == 0) Fail(panel.name, "no visible TMP labels were audited");

        var overlaps = new HashSet<(TMP_Text, TMP_Text)>();
        var covered = new HashSet<(TMP_Text, RectTransform)>();
        for (int i = 0; i < lines.Count; i++)
        {
            var (label, bounds) = lines[i];
            for (int j = i + 1; j < lines.Count; j++)
            {
                var other = lines[j];
                if (label != other.label && bounds.Overlaps(other.bounds) && overlaps.Add((label, other.label)))
                    Fail(label.name, $"text overlaps {other.label.name}");
            }
            foreach (var (rect, control) in controls)
                if (!label.transform.IsChildOf(rect) && bounds.Overlaps(control) && covered.Add((label, rect)))
                    Fail(label.name, $"text overlaps control {rect.name}");
            foreach (var (rect, plate) in plates)
            {
                if (label.transform.IsChildOf(rect))
                {
                    if (label.transform.parent != rect && (label != detailText || rect != detailPlate) &&
                        !Contains(Padded(rect, plate), bounds) && covered.Add((label, rect)))
                        Fail(label.name, $"text breaks the {padding:0.##} px inset of {rect.name}");
                }
                else if (bounds.Overlaps(plate) && covered.Add((label, rect)))
                    Fail(label.name, $"text overlaps plate {rect.name}");
            }
        }
        if (tipCard.gameObject.activeInHierarchy)
        {
            Rect tip = ScreenRect(tipCard);
            if (!Contains(screen, tip)) Fail(tipCard.name, "tooltip extends outside the screen");
            if (tip.Overlaps(ScreenRect(detailPlate))) Fail(tipCard.name, "tooltip covers the Domain detail panel");
            foreach (var (rect, bounds) in controls)
                if (tip.Overlaps(bounds)) Fail(tipCard.name, $"tooltip covers control {rect.name}");
            foreach (var label in lines.Where(line => line.label != tipText && tip.Overlaps(line.bounds))
                .Select(line => line.label).Distinct())
                Fail(tipCard.name, $"tooltip covers {label.name}");
        }
        report.Add($"[{width}x{height} {state}] {textCount} TMP labels checked, {violations} violations.");
        return violations;

        void Fail(string name, string reason)
        {
            violations++;
            report.Add($"[{width}x{height} {state}] {name}: {reason}");
        }

        Rect ScreenRect(RectTransform rect) => ProjectBounds(rect, rect.rect.min, rect.rect.max);

        Rect Padded(RectTransform rect, Rect bounds) =>
            Inset(bounds, padding + (plateRails.TryGetValue(rect, out float rail) ? rail * scale : 0));

        Rect ProjectBounds(RectTransform rect, Vector3 min, Vector3 max)
        {
            var a = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(min));
            var b = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(max));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        static Rect Inset(Rect rect, float pad) => Rect.MinMaxRect(rect.xMin + pad, rect.yMin + pad, rect.xMax - pad, rect.yMax - pad);
        static Rect Union(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin),
            Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
        static Rect Intersection(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin),
            Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));
        static bool Contains(Rect outer, Rect inner, float tolerance = .2f) =>
            inner.xMin >= outer.xMin - tolerance && inner.yMin >= outer.yMin - tolerance &&
            inner.xMax <= outer.xMax + tolerance && inner.yMax <= outer.yMax + tolerance;
    }
#endif
}
