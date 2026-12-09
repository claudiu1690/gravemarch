using System;
using System.Collections;
using System.Collections.Generic;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuStyle;

// UI redesign (2026-12-09): route chrome, territory sockets and the single visible THREAT/SPOILS card.
internal sealed partial class GMMarchMap
{
    const float DetailWidth = 470;
    static readonly Color Slate = new Color32(16, 21, 27, 255), ThreatSlate = new Color32(42, 15, 14, 255),
        ThreatInk = new Color32(216, 70, 60, 255);
    static readonly Rect MarchHeader = new(40, 34, 420, 152), RoutePrompt = new(707, 34, 506, 68);
    static readonly Vector2[] CardSides = { Vector2.right, Vector2.left, Vector2.down, Vector2.up };
    readonly List<Rect> routeObstacles = new(17);
    Image detailTick;
    RouteButton[] routeButtons;

    sealed class RouteButton
    {
        internal RectTransform rect;
        internal Image frame, back, glow;
        internal TMP_Text label;
        internal float top;
    }

    void RouteHeader(int next)
    {
        // UI fix 1 (2026-12-09): all route controls and overlays share the hideable map layer.
        var header = MapPlate(routeUi, "March progress", MarchHeader.x, MarchHeader.y, MarchHeader.width, 92, Slate, out _);
        RouteLabel(header, $"Battle {next + 1} of {MarchRun.Steps}", 24, 6, 235, 44, 28, Parchment);
        var march = RouteLabel(header, "THE MARCH", 218, 6, 180, 44, 18, Bronze);
        march.alignment = TextAlignmentOptions.MidlineRight;
        march.characterSpacing = 2;
        for (int i = 0; i < MarchRun.Steps; i++)
        {
            float x = 38 + i * 43;
            bool keep = i == MarchRun.Steps - 1;
            bool threat = MarchDeal.IsLordLine(i + 1) || keep;
            float size = i == next || keep ? 26 : i < next ? 22 : 19;
            Color ink = i < next ? new Color32(95, 174, 107, 255) : i == next ? Gold :
                threat ? new Color32(181, 58, 48, 255) : new Color32(86, 90, 99, 255);
            if (i == next) Glow(header, x - 28, 36, 56, 56, WithAlpha(Gold, .7f));
            MapImage(header, SpriteFor(RouteArt.DiamondBack), x - size / 2, 64 - size / 2, size, size, ink);
            MapImage(header, SpriteFor(RouteArt.Diamond), x - 15, 49, 30, 30, WithAlpha(Color.white, .9f));
        }

        // UI fix 2 (2026-12-09)
        routeButtons = new[]
        {
            BuildRouteButton(0, "Runes", 44, 138, 180, 21),
            BuildRouteButton(1, "Skills and stats", 230, 138, 230, 19),
        };
        var prompt = MapPlate(routeUi, "Choose next battle", RoutePrompt.x, RoutePrompt.y, RoutePrompt.width,
            RoutePrompt.height, Slate, out _);
        int offered = 0;
        for (int slot = 0; slot < MarchRun.Choices(next); slot++)
            if (MarchRun.Offered(next, slot)) offered++;
        string instruction = offered == MarchRun.Choices(next) ? "Choose your next battle" :
            offered == 1 ? "One unused arena remains" : $"Choose from {offered} unused arenas";
        RouteLabel(prompt, instruction, 20, 0, RoutePrompt.width - 40, RoutePrompt.height, 27,
            Parchment, center: true);
    }

    RouteButton BuildRouteButton(int index, string label, float x, float y, float width, float size)
    {
        var rect = Node(routeUi, label, x, y, width, 48);
        var result = new RouteButton { rect = rect, top = y };
        result.glow = Glow(rect, -30, -22, width + 60, 92, Color.clear);
        result.back = Fill(rect, SpriteFor(RouteArt.ButtonBack), Slate, true, 8, 3);
        result.frame = Fill(rect, SpriteFor(RouteArt.Button), Color.white, true, 8);
        result.label = RouteLabel(rect, label, 18, 0, width - 36, 48, size, Parchment, center: true);
        Hit(rect);
        var button = rect.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => PressRouteButton(index));
        var hover = rect.gameObject.AddComponent<GMMenuHover>();
        hover.Enter = () =>
        {
            // review R3 (2026-12-09): mouse ownership replaces navigation focus and ends on exit.
            hoveredButton = index;
            FocusRouteButton(-1);
            GMAudioHover.Hover();
        };
        hover.Exit = () => { if (hoveredButton == index) hoveredButton = -1; };
        return result;
    }

    void DrawRouteButtons()
    {
        if (routeButtons == null) return;
        for (int i = 0; i < routeButtons.Length; i++)
        {
            var button = routeButtons[i];
            bool down = pressedButton == i;
            bool lit = hoveredButton == i || focusedButton == i;
            var position = button.rect.anchoredPosition;
            button.rect.anchoredPosition = new Vector2(position.x, -button.top - (down ? 2 : 0));
            button.back.color = down ? new Color32(49, 35, 18, 255) : lit ?
                new Color32(74, 53, 19, 255) : new Color32(28, 35, 43, 255);
            button.frame.color = lit ? Gold : Color.white;
            button.glow.color = WithAlpha(Gold, lit ? .42f : 0);
            button.label.color = lit ? new Color32(255, 243, 207, 255) : Parchment;
        }
    }

    void FocusRouteButton(int index)
    {
        if (index >= 0)
        {
            if (focusedButton != index && hoveredButton != index) GMAudioHover.Hover();
            hoveredButton = -1;
        }
        focusedButton = index;
        pointerFocused = false;
        SetDetail(-1, 0, false);
        if (land) land.Hover(-1);
    }

    void PressRouteButton(int index)
    {
        if (!page || !page.gameObject.activeSelf || choices == null || pressedButton >= 0 ||
            GameState.Flow != FlowState.MarchRoute) return;
        pressedButton = index;
        DrawRouteButtons();
        StartCoroutine(OpenAfterPress(page, index));
    }

    IEnumerator OpenAfterPress(RectTransform pressedPage, int index)
    {
        yield return new WaitForSecondsRealtime(.08f);
        if (page != pressedPage) yield break;
        pressedButton = -1;
        if (index == 0) OpenRunes();
        else OpenBuild(0);
    }

    void BuildChoice(Choice choice, int slot)
    {
        var field = choice.field;
        bool threat = choice.kind != MarchSpoils.Kind.Ordinary;
        string number = (choice.order + 1).ToString();
        choice.node = Node(routeUi, "Choice_" + number, 0, 0, 0, 0);
        choice.nodeFade = choice.node.gameObject.AddComponent<CanvasGroup>();
        choice.glow = Glow(choice.node, -85, -85, 170, 170, Color.clear);
        choice.socket = Node(choice.node, "Battle socket", -34, -34, 68, 68);
        Centre(choice.socket);
        choice.socket.anchoredPosition = Vector2.zero;
        choice.marker = KindSocket(choice.socket, 0, 0, 68, choice.kind);

        Hit(Node(choice.node, "Socket hit area", -54, -38, 115, 81));
        SpoilSocket(choice.node, 23, 5, 38, field.Keep ? KeepSpoilIcon : DomainIcon(field.Domain),
            field.Keep ? Gold : SpoilInk(field.Domain));

        float width = 30 + field.Name.Length * 15;
        var tag = choice.tag = MapPlate(choice.node, "Territory name", -width / 2, 50, width, 36, threat ? ThreatSlate : Slate,
            out choice.nameFrame, 14f, 3f);
        choice.nameLabel = RouteLabel(tag, field.Name.ToUpperInvariant(), 8, 0, width - 16, 36, 25, Parchment,
            heading: true, center: true);
        choice.nameLabel.characterSpacing = 1;
        Hit(tag);
        Target(choice.node, slot);
        choice.detail = ChoiceDetails(choice);
        choice.detailFade = choice.detail.gameObject.AddComponent<CanvasGroup>();
        choice.detailFade.blocksRaycasts = false;
        choice.detail.gameObject.SetActive(false);
    }

    RectTransform ChoiceDetails(Choice choice)
    {
        var field = choice.field;
        var spoils = MarchSpoils.For(field);
        var kind = spoils.kind;
        bool threat = kind != MarchSpoils.Kind.Ordinary;
        bool elite = kind == MarchSpoils.Kind.Elite;
        string boss = field.Keep ? "The Pale Regent" : field.Lord != null ? "Lord " + field.Lord :
            string.IsNullOrEmpty(spoils.captain) ? null : "Captain " + spoils.captain;
        string[] rewards = MarchSpoils.SpoilsLines(field);
        string runeDetail = MarchSpoils.DetailLine(field);
        var rune = RuneBook.Find(spoils.runeId);
        bool hasRuneRow = !string.IsNullOrEmpty(runeDetail);
        bool awardedRune = rune != null && !RuneBook.Owns(rune.Id);
        // Elite spoils already list the rune by name. Draw it once in the tall, icon-led row.
        bool listsRune = rune != null && (elite || kind == MarchSpoils.Kind.Lord && awardedRune);
        int rewardCount = rewards.Length - (hasRuneRow && listsRune ? 1 : 0);
        float height = 266 + (boss == null ? 0 : 38) + rewardCount * 42 + (hasRuneRow ? (rune != null ? 84 : 42) : 0);
        var card = MapPlate(routeUi, "Territory details", 0, 0, DetailWidth, height, new Color32(18, 22, 28, 255), out _);

        KindSocket(card, 13, 19, 62, kind);
        var title = RouteLabel(card, field.Name.ToUpperInvariant(), 86, 18, 364, 40, 36, Gold, heading: true);
        title.characterSpacing = 1;
        MapImage(card, flagIcon, 89, 63, 18, 18, Muted);
        RouteLabel(card, FieldName(field.Field) + " field", 114, 60, elite ? 176 : 336, 26, 18, Muted);
        if (elite)
        {
            var band = Node(card, "Elite tag", 302, 58, 150, 28);
            Fill(band, SpriteFor(RouteArt.TagBack), new Color32(83, 22, 17, 255), true, 5);
            Fill(band, SpriteFor(RouteArt.TagFrame), ThreatInk, true, 5);
            var label = RouteLabel(band, MarchSpoils.Tag(field), 5, 0, 140, 28, 16, new Color32(255, 227, 218, 255), center: true);
            label.characterSpacing = 1;
        }

        float y = 102;
        DetailsCaption(card, "THREAT", y, threat ? new Color32(217, 138, 124, 255) : Bronze);
        y += 34;
        if (boss != null)
        {
            DetailsRow(card, KindIcon(kind), ThreatInk, boss, y, Parchment);
            y += 38;
        }
        bool cinder = field.Faction == "Cinder Host";
        DetailsRow(card, field.Keep ? KindIcon(kind) : cinder ? MonsterIcon : SpriteFor(RouteArt.Dead),
            Parchment, $"Held by {(field.Keep ? "The Pale Regent" : field.Faction)}", y, Parchment);
        y += 38;
        DetailsRow(card, SpriteFor(RouteArt.Attack), Parchment, MarchSpoils.BattleLine(field), y, Parchment);
        y += 46;

        DetailsCaption(card, "SPOILS", y, Gold);
        y += 34;
        for (int i = 0; i < rewardCount; i++, y += 42)
            DetailsRow(card, field.Keep ? KeepSpoilIcon : DomainIcon(field.Domain), field.Keep ? Gold : SpoilInk(field.Domain),
                rewards[i], y, Gold, 26);

        if (hasRuneRow && rune != null)
        {
            SpoilSocket(card, 18, y, 44, rune.Icon ? rune.Icon : art.RuneStone(rune.Domain), SpoilInk(rune.Domain));
            RouteLabel(card, rune.Name, 70, y + 2, 380, 34, 22, Gold);
            RouteLabel(card, runeDetail, 70, y + 34, 380, 48, 18, Parchment, wrap: true)
                .alignment = TextAlignmentOptions.TopLeft;
        }
        else if (hasRuneRow)
        {
            DetailsRow(card, DomainIcon(field.Domain), SpoilInk(field.Domain), runeDetail, y, Parchment);
        }
        return card;
    }

    void DetailsCaption(RectTransform card, string title, float y, Color ink)
    {
        var label = RouteLabel(card, title, 20, y, 76, 26, 17, ink);
        label.characterSpacing = 1;
        MapImage(card, style.Dressing[GMMenuDressingArt.Piece.Pip], 100, y + 8, 10, 10, ink);
        MapImage(card, SpriteFor(RouteArt.Rule), 122, y + 7, 328, 12, ink, preserveAspect: false);
    }

    void DetailsRow(RectTransform card, Sprite sprite, Color tint, string text, float y, Color ink, float size = 22)
    {
        MapImage(card, sprite, 25, y + 2, 30, 30, tint);
        RouteLabel(card, text, 70, y, 380, 34, size, ink);
    }

    Image KindSocket(RectTransform parent, float x, float y, float size, MarchSpoils.Kind kind)
    {
        bool threat = kind != MarchSpoils.Kind.Ordinary;
        return Diamond(parent, x, y, size, threat ? ThreatSlate : new Color32(20, 23, 29, 255), KindIcon(kind),
            threat ? new Color32(255, 217, 207, 255) : Parchment, threat);
    }

    Image Diamond(RectTransform parent, float x, float y, float size, Color backing, Sprite icon, Color ink, bool threat = false)
    {
        MapImage(parent, SpriteFor(RouteArt.DiamondBack), x + size * .04f, y + size * .04f, size * .92f, size * .92f, backing);
        var rim = MapImage(parent, SpriteFor(threat ? RouteArt.ThreatDiamond : RouteArt.Diamond), x, y, size, size, Color.white);
        if (icon) MapImage(parent, icon, x + size * .29f, y + size * .29f, size * .42f, size * .42f, ink);
        return rim;
    }

    void SpoilSocket(RectTransform parent, float x, float y, float size, Sprite icon, Color ink)
    {
        MapImage(parent, SpriteFor(RouteArt.RingBack), x + size * .1f, y + size * .1f, size * .8f, size * .8f, Slate);
        MapImage(parent, SpriteFor(RouteArt.Ring), x, y, size, size, Color.white);
        MapImage(parent, icon, x + size * .25f, y + size * .25f, size * .5f, size * .5f, ink);
    }

    Sprite KindIcon(MarchSpoils.Kind kind) => kind switch
    {
        MarchSpoils.Kind.Elite => style.Dressing[GMMenuDressingArt.Piece.Kills],
        MarchSpoils.Kind.Lord => style.Dressing[GMMenuDressingArt.Piece.Helmet],
        MarchSpoils.Kind.Keep => SpriteFor(RouteArt.Keep),
        _ => SpriteFor(RouteArt.Attack),
    };

    Sprite flagIcon => style.Dressing[GMMenuDressingArt.Piece.Flag];
    Sprite MonsterIcon => style.Dressing[GMMenuDressingArt.Piece.Elite];
    Sprite KeepSpoilIcon => style.Dressing[GMMenuDressingArt.Piece.Sigil];
    Sprite DomainIcon(Domain domain) => SpriteFor(domain switch
    {
        Domain.Frost => RouteArt.Frost,
        Domain.Hex => RouteArt.Hex,
        Domain.Blood => RouteArt.Blood,
        _ => RouteArt.Bone,
    });

    // UI redesign (2026-12-09): use copper for Blood's spoil icon to reserve red for threats and keep rose off the map.
    static Color SpoilInk(Domain domain) => domain == Domain.Blood ? new Color32(211, 157, 85, 255) : DomainInk(domain);

    RectTransform MapPlate(RectTransform parent, string name, float x, float y, float width, float height, Color back,
        out Image frame, float slice = 7, float inset = 6)
    {
        var plate = Node(parent, name, x, y, width, height);
        Fill(plate, SpriteFor(RouteArt.PlateBack), back, true, slice, inset);
        var leather = GMPickCardArt.Load();
        if (leather && leather.grainMultiply)
        {
            var grain = Node(plate, "Leather grain", inset, inset, width - 2 * inset, height - 2 * inset)
                .gameObject.AddComponent<RawImage>();
            grain.texture = leather.LeatherTexture;
            grain.material = leather.LeatherMultiply;
            grain.raycastTarget = false;
        }
        frame = Fill(plate, SpriteFor(RouteArt.Plate), Color.white, true, slice);
        return plate;
    }

    TMP_Text RouteLabel(RectTransform parent, string text, float x, float y, float width, float height, float size, Color ink,
        bool heading = false, bool center = false, bool wrap = false)
    {
        var label = Label(parent, text, x, y, width, height, size, ink, heading,
            center ? TextAlignmentOptions.Midline : TextAlignmentOptions.MidlineLeft);
        var font = heading ? (land && land.displayFont ? land.displayFont : root.runeArt?.display) : routeBody;
        if (font)
        {
            label.font = font;
            if (style.Dressing.TextPreset(font) is Material preset) label.fontSharedMaterial = preset;
        }
        label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        return label;
    }

    Image Glow(RectTransform parent, float x, float y, float width, float height, Color ink) =>
        MapImage(parent, style.Dressing[GMMenuDressingArt.Piece.Glow], x, y, width, height, ink, preserveAspect: false);

    static Image MapImage(RectTransform parent, Sprite sprite, float x, float y, float width, float height, Color tint,
        bool preserveAspect = true)
    {
        var image = Picture(parent, sprite, x, y, width, height, tint);
        image.color = tint;
        image.preserveAspect = preserveAspect;
        image.enabled = sprite;
        return image;
    }
}
