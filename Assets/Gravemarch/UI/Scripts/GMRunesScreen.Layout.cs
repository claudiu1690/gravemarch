using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static GMMenuStyle;
using static GMMenuDressingArt;

public sealed partial class GMRunesScreen
{
    // Runes panel polish (2026-12-09)
    const float PouchTop = 584, PouchBottom = 866;
    const float StoneSize = 58, SocketSize = 68;

    bool layoutStaff;

    bool Reflow()
    {
        float scale = Scale(canvas);
        if (panel && layoutLookOnly == lookOnly && layoutStaff == SorcererCombat.IsSorcerer &&
            (standalone || namePlates == (GMUITheme.Pouch == GMUITheme.PouchLayout.NamePlates)))
        {
            if (standalone) panel.localScale = Vector3.one * scale;
            return false;
        }

        if (panel)
        {
            panel.gameObject.SetActive(false);
            Destroy(panel.gameObject);
            hits.Clear();
            focus = hover = recentSlot = -1;
            ResetCarry();
        }
        layoutStaff = SorcererCombat.IsSorcerer;
        layoutLookOnly = lookOnly;
        swordLabel = null;
        BuildLayout();
        if (standalone) panel.localScale = Vector3.one * scale;
        return true;
    }

    void BuildLayout()
    {
        if (!hitShield)
        {
            hitShield = Node(transform, "Rune input shield", 0, 0, 0, 0);
            Stretch(hitShield);
            if (standalone) style.Shade(hitShield);
            else GMMenuStyle.Hit(hitShield);
        }
        hitShield.gameObject.SetActive(standalone);
        panel = standalone ? style.DressedWindow(transform, "RUNES frame", Large) :
            Node(transform, "Runes content", 0, 0, FrameWidth, FrameHeight);
        if (!standalone)
        {
            panel.sizeDelta = GMPauseScreen.BuildWindowSize;
            BuildEmbedded();
            BuildMovingRunes();
            return;
        }
        float bodyTop = 112;
        const float socketTop = 224, swordBottom = 576;

        if (standalone)
        {
            style.FrameOrnaments(panel, 88, 60, 48, 60, 48, crest: 132);
            style.DressedTitle(panel, "RUNES", LeftColumn, 16, 192, 76, Piece.Runes);
            Label(panel, HeroDisplayName(GM.I ? GM.I.campaign?.look : null) + " · Level " + GameState.Level,
                310, 22, 765, 64, BodySize, Muted);
            style.BrassRule(panel, LeftColumn + 120, 101, 240, 18);
        }

        var swordBand = Plate(panel, "Weapon panel", LeftColumn, bodyTop, LeftWidth, swordBottom - bodyTop);
        TitlePlate(swordBand, layoutStaff ? "YOUR STAFF" : "YOUR GREATSWORD", 25, 11, 310, 69, 30);
        lookLabel = Label(swordBand, "", 357, 16, 630, 50, BodySize, Muted, name: "Weapon name");
        var bay = style.DisplayBay(swordBand, "GMDisplayBay ? Weapon", 28, 84, 962, 145,
            new Vector2(980, 300), new Vector2(481, 73), spotlightAlpha: 60,
            plate: Color.Lerp(GMUITheme.Current.Inset, Color.white, .10f), edgeShade: .3f);   // 16 Dec: no black box behind the weapon
        bay.IsSword = true;
        var layers = Node(bay.Rect, "Weapon render", 0, 0, 962, 145);
        var shadow = style.BayRender(bay, layers, "Weapon shadow", 34, 10, 900, 125,
            new Color(0, 0, 0, .45f), Finish.Silhouette);
        swordHalo = style.BayRender(bay, layers, "Weapon halo", 28, 3, 906, 140,
            WithAlpha(Gold, .18f), Finish.Halo);
        bay.Subject = style.BayRender(bay, layers, layoutStaff ? "Staff" : "Sword only", 31, 5, 900, 135,
            Color.white, Finish.Weapon);
        if (sword == null) sword = new SwordView();
        sword.Attach(shadow);
        sword.Attach(swordHalo);
        sword.Attach(bay.Subject);
        handSpot = Node(swordBand, "Hand spot", 509, 102, 0, 0);

        for (int i = 0; i < sockets.Length; i++)
        {
            bool right = (i == Hilt) == layoutStaff;
            float x = right ? 697 : 351;
            float left = right ? 515 : 24;
            var socket = Node(swordBand, $"Rune socket {i + 1}", left, socketTop, 479, 188);
            var tile = sockets[i] = MakeJewel(socket, x - left - SocketSize / 2, 0, SocketSize);
            var caption = Plate(socket, "Socket caption", 0, 68, 479, 120);
            // Runes panel polish fix (2026-12-09)
            tile.name = Label(caption, "", 18, 22, 443, 36, 24, center: true, name: "Socket rune");
            tile.replacement = Label(caption, "", 18, 62, 443, 32, 24, center: true, name: "Socket outcome");
            tile.name.textWrappingMode = tile.replacement.textWrappingMode = TextWrappingModes.NoWrap;
            Bind(socket, i);
        }

        var pouchBand = Plate(panel, "Rune pouch panel", LeftColumn, PouchTop, LeftWidth, PouchBottom - PouchTop);
        TitlePlate(pouchBand, "RUNE POUCH", 25, 10, 232, 69, 30);
        pouchReturn = Label(pouchBand, "Back to the pouch.", 285, 20, 470, 48, BodySize, Gold,
            name: "Pouch destination");
        Bind(pouchBand, PouchTarget);
        pouchBracket = AddBrackets(pouchBand, 8, 8, LeftWidth - 16, pouchBand.rect.height - 16, 240);
        const float groupWidth = 242, slotWidth = groupWidth / 2;
        for (int group = 0; group < Domains.Length; group++)
        {
            float left = 25 + group * groupWidth;
            Label(pouchBand, Domains[group].ToString().ToUpperInvariant(), left, 78, groupWidth, 32, 24,
                RuneCatalogue.StoneInk(Domains[group]), true);
            if (group > 0) Line(pouchBand, left - 2, 87, 4, 146);
            for (int stone = 0; stone < 2; stone++)
            {
                int n = group * 2 + stone;
                int id = n + FirstStone;
                var slot = Node(pouchBand, StoneAt(id).Name, left + stone * slotWidth, 114, slotWidth, 132);
                var tile = pouch[n] = MakeJewel(slot, (slotWidth - StoneSize) / 2, 0, StoneSize);
                tile.group = slot.gameObject.AddComponent<CanvasGroup>();
                tile.name = Label(slot, StoneAt(id).ShortName, 4, 66, slotWidth - 8, 64, 24, center: true);
                tile.name.alignment = TextAlignmentOptions.Top;
                Bind(slot, id);
            }
        }
        var runePanel = Plate(panel, "Rune details panel", DomainColumn, bodyTop, RightWidth, FooterTop - bodyTop - 9);
        BuildRuneDetail(runePanel);

        notice = Label(panel, "", LeftColumn + 22, PouchBottom, LeftWidth - 44, 30, CaptionSize, Muted,
            name: "Rune availability");
        if (standalone)
        {
            Line(panel, LeftColumn, FooterTop, FrameWidth - 2 * LeftColumn, 6);
            BuildButton(panel, "BACK", LeftColumn, FooterButtonTop, 156, 58, RequestClose, Back, Piece.Back);
        }

        BuildMovingRunes();
    }

    void BuildMovingRunes()
    {
        var flights = Node(panel, "Runes in motion", 0, 0, FrameWidth, FrameHeight);
        carry = MakeJewel(Node(flights, "Held rune", 0, 0, StoneSize, StoneSize), 0, 0, StoneSize);
        flight = MakeJewel(Node(flights, "Returning rune", 0, 0, StoneSize, StoneSize), 0, 0, StoneSize);
        foreach (var moving in new[] { carry, flight })
        {
            moving.ring.enabled = moving.recess.enabled = false;
            moving.rect.gameObject.SetActive(false);
        }
    }

    RectTransform Plate(Transform parent, string name, float x, float y, float width, float height) =>
        style.Panel(parent, name, x, y, width, height);

    void TitlePlate(Transform parent, string text, float x, float y, float w, float h, float size) =>
        style.Title(parent, text, x, y, w, h, size);

    Tile MakeJewel(RectTransform rect, float x, float y, float size, Piece? ring = null, bool socketSigil = false)
    {
        var tile = new Tile { rect = rect, setting = Node(rect, "Rune setting", x, y, size, size) };
        tile.setting.pivot = Vector2.one * .5f;
        tile.setting.anchoredPosition = new Vector2(x + size / 2, -y - size / 2);
        if (!ring.HasValue)
        {
            tile.recess = Layer(tile.setting, sprites.recess, Recess);
            tile.recess.preserveAspect = true;
            if (!standalone) tile.recess.color = Recess;
        }
        if (socketSigil)
        {
            tile.sigil = style.Dress(tile.setting, Piece.WeaponSocketSigil, -size / 4, -size / 4,
                size * 1.5f, size * 1.5f, IronTrim, finish: Finish.Additive);
            tile.sigil.enabled = false;
        }
        tile.ring = Layer(tile.setting, ring.HasValue ? style.Dressing[ring.Value] : sprites.socket, IronTrim);
        tile.ring.preserveAspect = true;
        if (!standalone) tile.ring.color = IronTrim;
        if (!socketSigil)
            tile.light = style.Dress(tile.setting, Piece.Glow, -size * .30f, -size * .30f, size * 1.6f, size * 1.6f,
                Color.clear, stretch: true, finish: Finish.Additive);
        tile.jewel = Node(tile.setting, "Stone", 0, 0, size, size);
        tile.jewel.anchorMin = tile.jewel.anchorMax = tile.jewel.pivot = Vector2.one * .5f;
        tile.jewel.anchoredPosition = Vector2.zero;
        tile.stone = Picture(tile.jewel, null, size * .12f, size * .12f, size * .76f, size * .76f, Color.white);
        tile.mark = Picture(tile.jewel, null, size * .29f, size * .29f, size * .42f, size * .42f, Color.white);
        tile.flash = style.Dress(tile.setting, Piece.Glow, 0, 0, size, size, Color.white, finish: Finish.Additive);
        tile.flash.rectTransform.pivot = Vector2.one * .5f;
        tile.flash.rectTransform.anchoredPosition = new Vector2(size / 2, -size / 2);
        tile.flash.enabled = false;
        (tile.upper, tile.lower) = AddBrackets(tile.setting, -8, -8, size + 16, size + 16, size + 16);
        return tile;
    }

    (Image upper, Image lower) AddBrackets(RectTransform parent, float x, float y, float width, float height, float artWidth)
    {
        // Use the SelectionMark bracket art for each destination, including when both sockets are lit.
        float left = x + (width - artWidth) / 2;
        var upper = style.Dress(parent, Piece.TopBracket, left, y, artWidth, 22, Gold, stretch: true);
        var lower = style.Dress(parent, Piece.BottomBracket, left, y + height - 22, artWidth, 22, Gold,
            stretch: true, flip: true);
        upper.enabled = lower.enabled = false;
        return (upper, lower);
    }

    void Bind(RectTransform rect, int id)
    {
        GMMenuStyle.Hit(rect);
        hits[id] = new Hit { rect = rect };
        Hook(rect, EventTriggerType.PointerEnter, data =>
        {
            if (id != PouchTarget || ((PointerEventData)data).pointerCurrentRaycast.gameObject == rect.gameObject)
                Point(id);
        });
        Hook(rect, EventTriggerType.PointerExit, _ => { if (hover == id) Point(-1); });
        Hook(rect, EventTriggerType.PointerClick, data => Click(id, (PointerEventData)data));
    }

    GMMenuButton BuildButton(RectTransform parent, string caption, float x, float y, float w, float h, Action action, int id, Piece icon)
    {
        var button = style.Button(parent, caption, x, y, w, action, h, icon: icon);
        var rect = (RectTransform)button.transform;
        hits[id] = new Hit { rect = rect, action = () => { if (button.interactable) action(); } };
        Hook(rect, EventTriggerType.PointerEnter, _ => Point(id));
        Hook(rect, EventTriggerType.PointerExit, _ => { if (hover == id) Point(-1); });
        return button;
    }

    void Line(RectTransform parent, float x, float y, float w, float h) => style.Rule(parent, x, y, w, h);

    TMP_Text Label(Transform parent, string text, float x, float y, float w, float h, float size,
        Color? color = null, bool center = false, bool heading = false, string name = null) =>
        style.Label(parent, text, x, y, w, h, size, color, center, heading, name);

#if GM_DEBUG || DEBUG || GM_SANDBOX
    internal int AuditLayout(int width, int height, string state, ICollection<string> report)
    {
        var rails = new HashSet<RectTransform> { panel };
        foreach (var image in panel.GetComponentsInChildren<Image>())
            if (image.isActiveAndEnabled && image.sprite && (image.sprite == sprites.plate ||
                !standalone && (image.sprite == style.Dressing[Piece.PouchTrayFrame] ||
                                image.sprite == style.Dressing[Piece.PouchPlateFrame])))
                rails.Add((RectTransform)image.rectTransform.parent);

        return UILayoutAudit.Run(panel, state, width, height, report, rails,
            hits.Where(hit => hit.Key != PouchTarget).Select(hit => hit.Value.rect), null, detailPlate, standalone ? Large : GMPauseScreen.BuildWindowSize, TextPadding);
    }
#endif
}
