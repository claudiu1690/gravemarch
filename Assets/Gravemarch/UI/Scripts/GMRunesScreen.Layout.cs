using System;
using Gravemarch.Core;
using Gravemarch.FX;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed partial class GMRunesScreen
{
    const float FrameWidth = 1800, LeftWidth = 1050, RightWidth = 660, BodySize = 27;
    static readonly string[] PauseTabs = { "SKILLS", "STATS", "DOMAINS", "RUNES" };

    bool Reflow()
    {
        float height = canvas ? canvas.pixelRect.height : Screen.height;
        float width = canvas ? canvas.pixelRect.width : Screen.width;
        float scale = Mathf.Min(height / 1080f, width / 1920f) / (canvas ? canvas.scaleFactor : 1);
        bool compact = height < 900f;
        if (panel && compact == small)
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
        small = compact;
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
            shield.color = Color.clear;
            Hook(hitShield, EventTriggerType.PointerClick, _ => CancelHold());
        }

        panel = Node(transform, "Oak and bronze frame", 0, 0, FrameWidth, 984);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, .5f);
        panel.anchoredPosition = Vector2.zero;
        Surface(panel, true);
        bool pauseTab = selectTab != null;
        float bodyTop = pauseTab ? 170 : 132;
        float swordHeight = small ? 375 : 380;
        float pouchHeight = small ? 225 : 230;
        float hintHeight = small ? 54 : 44;

        Label(panel, pauseTab ? "Paused" : "RUNES", 30, 23, 245, 59, 52, heading: true);
        string hero = GM.I && GM.I.campaign != null ? GM.I.campaign.look?.name : null;
        Label(panel, (string.IsNullOrWhiteSpace(hero) ? "Knight" : hero) + " · Level " + GameState.Level,
            295, 28, 610, 50, BodySize, Muted);
        Line(panel, 30, 88, 1740, 10);
        if (pauseTab) BuildTabs(panel, selectTab, 3);

        var swordBand = Plate(panel, "Your greatsword", 30, bodyTop, LeftWidth, swordHeight);
        var decorativeMask = swordBand.gameObject.AddComponent<RectMask2D>();
        decorativeMask.padding = new Vector4(1, 1, 1, 1);
        Label(swordBand, "YOUR GREATSWORD", 24, 12, 720, 34, 33, heading: true);
        lookLabel = Label(swordBand, "", 24, 47, 720, 32, BodySize, Muted);
        previewLabel = Label(swordBand, "Preview", 891, 15, 135, 31, BodySize, GMUIStyle.Gold);
        swordImage = Node(swordBand, "Sword only", 46, 64, 958, 128).gameObject.AddComponent<RawImage>();
        swordImage.raycastTarget = false;
        if (sword == null) sword = new SwordView(swordImage);
        else sword.Attach(swordImage);

        float socketSize = small ? 108 : 120;
        for (int i = 0; i < sockets.Length; i++)
        {
            float x = i == Hilt ? 376 : 730;
            Line(swordBand, x - 3, 129, 6, 45);
            float top = small ? 149 : 141;
            var tile = sockets[i] = MakeJewel(swordBand, i, x - socketSize / 2, top, socketSize, true);
            float below = top + socketSize - 2;
            Label(swordBand, i == Hilt ? "HILT SOCKET" : "TIP SOCKET", x - 150, below, 300, 27,
                BodySize, Bronze, true);
            // The available label box is separate from the socket hit target.
            tile.name = Label(swordBand, "", x - 246, below + 24, 492, 34, BodySize, center: true);
            tile.points = Label(swordBand, "", x - 246, below + 55, 492, 36, BodySize, Muted, true);
        }
        if (!lookOnly)
        {
            var button = BuildButton(swordBand, "SWAP THE TWO", 397, swordHeight - 39, 256, 35, SwapSockets, Swap);
            swapPlate = button.GetChild(2).GetComponent<Image>();
        }

        float pouchY = bodyTop + swordHeight + 15;
        var pouchBand = Plate(panel, "Rune pouch", 30, pouchY, LeftWidth, pouchHeight);
        Label(pouchBand, "RUNE POUCH", 24, 10, 675, 37, 33, heading: true);
        float groupWidth = small ? 247.5f : 250;
        float size = small ? 72 : 96;
        float step = small ? 81 : 84;
        for (int group = 0; group < Domains.Length; group++)
        {
            float left = 25 + group * 250;
            Label(pouchBand, Domains[group].ToString().ToUpperInvariant(), left, 51, groupWidth, 30, BodySize,
                GMDomainLedger.Accent(Domains[group]), true);
            if (group > 0) Line(pouchBand, left - 4, 63, 6, pouchHeight - 79);
            for (int grade = 0; grade < 3; grade++)
            {
                int n = group * 3 + grade;
                float x = left + groupWidth / 2 - size / 2 + (grade - 1) * step;
                var tile = pouch[n] = MakeJewel(pouchBand, n + FirstStone, x, small ? 95 : 87, size, false);
                tile.count = Label(pouchBand, "", x, small ? 172 : 184, size, 33, BodySize, center: true);
            }
        }
        hint = Label(panel, "", 38, pouchY + pouchHeight + 7, LeftWidth - 16, hintHeight, BodySize, Muted);

        var domains = Plate(panel, "Domain points", 1110, bodyTop, RightWidth, swordHeight + pouchHeight + hintHeight + 23);
        BuildDomains(domains);

        Line(panel, 30, 894, 1740, 12);
        if (pauseTab)
        {
            BuildButton(panel, "RESUME", 34, 916, 222, 49, RequestClose, Back);
            BuildButton(panel, "OPTIONS", 272, 916, 222, 49, () =>
            {
                selectTab(0);
                root.OpenOptions();
            }, Options);
            BuildButton(panel, "QUIT TO TITLE", 510, 916, 270, 49, () =>
            {
                selectTab(0);
                GameRequests.QuitToTitle?.Invoke();
            }, Quit);
        }
        else BuildButton(panel, "BACK", 34, 916, 217, 49, RequestClose, Back);

        tipCard = Plate(panel, "Rune tooltip", 0, 0, 470, 186);
        tipText = Label(tipCard, "", 21, 12, 428, 160, BodySize, center: false);
        tipText.alignment = TextAlignmentOptions.TopLeft;
        tipCard.gameObject.SetActive(false);
    }

    RectTransform Plate(Transform parent, string name, float x, float y, float width, float height)
    {
        var rect = Node(parent, name, x, y, width, height);
        Surface(rect, false);
        return rect;
    }

    void Surface(RectTransform rect, bool main)
    {
        Layer(rect, main ? sprites.oak : sprites.plateBack, main ? Oak : Dark, true);
        Layer(rect, sprites.grain, new Color(.88f, .59f, .32f, main ? .19f : .11f));
        Layer(rect, sprites.vignette, new Color(.09f, .04f, .02f, .55f));
        Layer(rect, main ? sprites.frame : sprites.plate, Bronze, true);
    }

    Tile MakeJewel(RectTransform parent, int id, float x, float y, float size, bool socket)
    {
        var tile = new Tile { rect = Node(parent, socket ? id == Hilt ? "Hilt socket" : "Tip socket" : StoneAt(id).Name,
            x, y, size, size) };
        tile.recess = Layer(tile.rect, sprites.recess, socket ? Dark : new Color32(41, 25, 16, 255));
        tile.recess.preserveAspect = true;
        if (socket) tile.ring = Layer(tile.rect, sprites.socket, Bronze);
        else
        {
            float gradeSize = size * (StoneAt(id).Grade == RuneGrade.Lesser ? .51f : StoneAt(id).Grade == RuneGrade.Greater ? .63f : .76f);
            float inset = (size - gradeSize) / 2;
            var outline = sprites.stones[Array.IndexOf(Domains, StoneAt(id).Domain)];
            Picture(tile.rect, outline, inset, inset + 1, gradeSize, gradeSize, new Color32(119, 79, 44, 210))
                .material = sprites.StoneMaterial;
            tile.imprint = Picture(tile.rect, outline, inset + 1, inset, gradeSize - 2, gradeSize - 2, new Color32(22, 13, 8, 255));
            tile.imprint.material = sprites.StoneMaterial;
        }
        tile.jewel = Node(tile.rect, "Stone and setting", 0, 0, size, size);
        tile.jewel.anchorMin = tile.jewel.anchorMax = tile.jewel.pivot = Vector2.one * .5f;
        tile.jewel.anchoredPosition = Vector2.zero;
        if (!socket) tile.ring = Layer(tile.jewel, sprites.bronzeRing, Bronze);
        tile.stone = Picture(tile.jewel, null, size * .12f, size * .12f, size * .76f, size * .76f, Color.white);
        tile.stone.material = sprites.StoneMaterial;
        tile.mark = Picture(tile.jewel, null, size * .33f, size * .33f, size * .34f, size * .34f, Color.white);
        tile.sheen = Picture(tile.jewel, sprites.sheen, size * .12f, size * .12f, size * .76f, size * .76f, Color.white);
        if (socket)
        {
            tile.flash = Picture(tile.rect, sprites.bronzeRing, 0, 0, size, size, Color.white);
            tile.flash.rectTransform.pivot = Vector2.one * .5f;
            tile.flash.rectTransform.anchoredPosition = new Vector2(size / 2, -size / 2);
            tile.flash.enabled = false;
        }
        Bind(tile.rect, id, Layer(tile.rect, sprites.bronzeRing, GMUIStyle.Gold));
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

    RectTransform BuildButton(Transform parent, string caption, float x, float y, float w, float h, Action action, int id = -1)
    {
        var rect = Node(parent, caption, x, y, w, h);
        Layer(rect, sprites.buttonBack, Oak, true);
        Layer(rect, sprites.grain, new Color(.90f, .61f, .34f, .16f));
        var rim = Layer(rect, sprites.button, Bronze, true);
        Label(rect, caption, 0, 0, w, h, BodySize, center: true);
        if (id >= 0)
        {
            var edge = Layer(rect, sprites.button, GMUIStyle.Gold, true);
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
        return rect;
    }

    void BuildTabs(Transform parent, Action<int> action, int active)
    {
        for (int i = 0; i < PauseTabs.Length; i++)
        {
            int index = i;
            var tab = BuildButton(parent, PauseTabs[i], 34 + i * 230, 102, 215, 49, () => action(index));
            if (i == active) tab.GetChild(2).GetComponent<Image>().color = GMUIStyle.Gold;
        }
    }

    void UpdateTip(int id)
    {
        string text = "";
        if (IsStone(id))
        {
            var rune = StoneAt(id);
            int n = RuneBook.Available(rune);
            text = rune.Name.ToUpperInvariant() + (n == 0 ? "\nYou have none. Lords and treasure chests carry runes." :
                $"\nGives {PointsText(rune)}.\nGlows {GlowWords(rune.Domain)}.\nYou have {n}." +
                (lookOnly ? "" : "\nClick to pick it up."));
        }
        else if (IsSocket(id))
        {
            var rune = actual[id];
            text = rune == null ? "Empty socket. Pick a rune from the pouch to fill it." :
                $"{rune.Name.ToUpperInvariant()}\nGives {PointsText(rune)}.\nGlows {GlowWords(rune.Domain)}." +
                (lookOnly ? "" : "\nRight-click to take it out.");
        }
        else if (id == Swap && FirstEmpty() >= 0) text = "Needs a rune in both sockets.";
        tipCard.gameObject.SetActive(text.Length > 0);
        if (text.Length == 0) return;
        tipText.text = text;
        tipCard.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, tipText.GetPreferredValues(text, 428, 0).y + 26);
        PlaceTip();
    }

    static string GlowWords(Domain domain) => domain switch
    {
        Domain.Frost => "glacier blue", Domain.Hex => "violet", Domain.Blood => "dark wine", _ => "ivory"
    };

    void PlaceTip()
    {
        int id = hover >= 0 ? hover : focus;
        if (!hits.TryGetValue(id, out var item)) return;
        Vector2 pointer;
        if (hover >= 0 && Mouse.current != null)
            RectTransformUtility.ScreenPointToLocalPointInRectangle(panel, Mouse.current.position.ReadValue(), null, out pointer);
        else pointer = panel.InverseTransformPoint(item.rect.TransformPoint(item.rect.rect.center));
        var size = tipCard.rect.size;
        var bounds = panel.rect;
        float x = pointer.x + 24;
        if (x + size.x > bounds.xMax - 16) x = pointer.x - size.x - 22;
        float y = pointer.y - 21;
        tipCard.anchoredPosition = new Vector2(Mathf.Clamp(x, bounds.xMin + 16, bounds.xMax - size.x - 16) - bounds.xMin,
            Mathf.Clamp(y, bounds.yMin + size.y + 16, bounds.yMax - 16) - bounds.yMax);
    }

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

    static Image Layer(RectTransform parent, Sprite sprite, Color color, bool sliced = false)
    {
        var image = Picture(parent, sprite, 0, 0, 0, 0, color);
        image.preserveAspect = false;
        Stretch(image.rectTransform);
        if (sliced)
        {
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2.3f;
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
        var line = Picture(parent, sprites.line, x, y, w, h, Bronze);
        if (h > w)
        {
            GMBuildSheet.TL(line.rectTransform, x, y, h, w);
            line.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
        }
        line.preserveAspect = false;
    }

    TMP_Text Label(Transform parent, string text, float x, float y, float w, float h, float size,
        Color? color = null, bool center = false, bool heading = false)
    {
        var label = Node(parent, "Label", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        var type = heading ? display : body;
        if (type) label.font = type;
        label.text = text;
        label.fontSize = size;
        label.color = color ?? GMUIStyle.Parchment;
        label.alignment = center ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        return label;
    }
}
