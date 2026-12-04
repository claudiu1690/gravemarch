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
    const float PouchBottom = 785, TipTop = 787, TipWidth = 650, TipHeight = 107;

    bool layoutStaff;

    bool Reflow()
    {
        float scale = Scale(canvas);
        if (panel && layoutLookOnly == lookOnly && layoutStaff == SorcererCombat.IsSorcerer)
        {
            if (standalone) panel.localScale = Vector3.one * scale;
            return false;
        }

        if (panel)
        {
            panel.gameObject.SetActive(false);
            Destroy(panel.gameObject);
            hits.Clear();
            focus = hover = drag = -1;
        }
        layoutStaff = SorcererCombat.IsSorcerer;
        layoutLookOnly = lookOnly;
        swordLabel = null;
        previousDetail = null;
        BuildLayout();
        if (standalone) panel.localScale = Vector3.one * scale;
        return true;
    }

    void BuildLayout()
    {
        if (standalone && !hitShield)
        {
            hitShield = (RectTransform)transform;
            style.Shade(hitShield);
            Hook(hitShield, EventTriggerType.PointerClick, _ => CancelHold());
        }

        panel = standalone ? style.DressedWindow(transform, "RUNES frame", Large) :
            Node(transform, "Runes content", 0, 0, FrameWidth, FrameHeight);
        float bodyTop = standalone ? 112 : BodyTop;
        const float socketTop = 252, socketSize = 68, swordBottom = 576, pouchTop = 584;

        if (standalone)
        {
            style.FrameOrnaments(panel, 88, 60, 48, 60, 48, crest: 132);
            style.DressedTitle(panel, "RUNES", LeftColumn, 16, 192, 76, Piece.Runes);
            Label(panel, HeroDisplayName(GM.I ? GM.I.campaign?.look : null) + " · Level " + GameState.Level,
                310, 25, 490, 58, BodySize, Muted);
            style.BrassRule(panel, LeftColumn + 120, 101, 240, 18);
        }

        var swordBand = Plate(panel, "Greatsword panel", LeftColumn, bodyTop, LeftWidth, swordBottom - bodyTop);
        bool staff = layoutStaff;
        TitlePlate(swordBand, staff ? "YOUR STAFF" : "YOUR GREATSWORD", 25, 11, 310, 69, 30);
        lookLabel = Label(swordBand, "", 357, 16, 457, 50, BodySize, Muted, name: "Greatsword look");
        previewLabel = Label(swordBand, "Preview", 832, 16, 154, 50, BodySize, GMUIStyle.Gold, center: true);
        const float swordTop = 84, socketBottom = 397;
        float centreOffset = standalone && !lookOnly ? (swordBand.rect.height - socketBottom - 16) / 2 : 0;
        var bay = style.DisplayBay(swordBand, "GMDisplayBay · Greatsword", 28, swordTop + centreOffset, 962, 168,
            new Vector2(980, 300), new Vector2(481, 84));
        bay.IsSword = true;
        var layers = Node(bay.Rect, "Greatsword render", 0, 0, 962, 168);
        var shadow = style.BayRender(bay, layers, "Sword shadow", 34, 20, 900, 140,
            new Color(0, 0, 0, .45f), Finish.Silhouette);
        swordHalo = style.BayRender(bay, layers, "Sword halo", 28, 11, 906, 146,
            WithAlpha(Ember, .18f), Finish.Halo);
        bay.Subject = style.BayRender(bay, layers, staff ? "Staff" : "Sword only", 31, 14, 900, 140,
            Color.white, staff ? Finish.Neutral : Finish.Steel);
        if (sword == null) sword = new SwordView(style.Dressing);
        sword.Attach(shadow);
        sword.Attach(swordHalo);
        sword.Attach(bay.Subject);

        for (int i = 0; i < sockets.Length; i++)
        {
            float x = (i == Hilt) == staff ? 697 : 351;
            const float captionWidth = 320;
            float captionX = x - captionWidth / 2;
            Line(swordBand, x - 2, 221 + centreOffset, 4, 36);
            var tile = sockets[i] = MakeJewel(swordBand, i, x - socketSize / 2, socketTop + centreOffset, socketSize, true);
            string socket = staff ? (i == Hilt ? "Head" : "Shaft") : (i == Hilt ? "Hilt" : "Tip");
            Label(swordBand, socket.ToUpperInvariant() + " SOCKET", captionX, 319 + centreOffset, captionWidth, 30, 24, Bronze, true);
            tile.name = Label(swordBand, "", captionX, 339 + centreOffset, captionWidth, 36, BodySize, center: true, name: socket + " rune name");
            tile.points = Label(swordBand, "", captionX, 364 + centreOffset, captionWidth, 33, 24, Muted, true, name: socket + " rune points");
        }

        var pouchBand = Plate(panel, "Rune pouch panel", LeftColumn, pouchTop, LeftWidth, PouchBottom - pouchTop);
        TitlePlate(pouchBand, "RUNE POUCH", 25, 10, 232, 69, 30);
        const float groupWidth = 240, step = 76, stoneTop = 100, size = 56;
        for (int group = 0; group < Domains.Length; group++)
        {
            float left = 29 + group * groupWidth;
            Label(pouchBand, Domains[group].ToString().ToUpperInvariant(), left, 75, groupWidth, 30, 24,
                DomainInk(Domains[group]), true);
            if (group > 0) Line(pouchBand, left - 2, 76, 4, 98);
            for (int grade = 0; grade < 3; grade++)
            {
                int n = group * 3 + grade;
                float x = left + groupWidth / 2 - size / 2 + (grade - 1) * step;
                var tile = pouch[n] = MakeJewel(pouchBand, n + FirstStone, x, stoneTop, size, false);
                var rune = StoneAt(n + FirstStone);
                tile.points = Label(pouchBand, "+" + rune.Points, x - 8, 148, size + 16, 34, CaptionSize,
                    DomainInk(rune.Domain), center: true);
                var count = Node(tile.rect, "Rune count badge", 39, -5, 30, 30);
                Picture(count, sprites.pip, 0, 0, 30, 30, Bronze);
                tile.count = Label(count, "", 0, -4, 30, 38, CaptionSize, Parchment, center: true, name: rune.Name + " count");
                tile.countBadge = count.gameObject;
            }
        }
        var domains = Plate(panel, "Domain points panel", DomainColumn, bodyTop, RightWidth, FooterTop - bodyTop - 9);
        if (!standalone) style.PanelCap(domains);
        BuildDomains(domains);

        hint = Label(panel, "", LeftColumn + 22, TipTop + 12, LeftWidth - TipWidth - 58, 88, BodySize, Muted,
            name: "Pouch instructions");
        if (standalone)
        {
            Line(panel, LeftColumn, FooterTop, FrameWidth - 2 * LeftColumn, 6);
            BuildButton(panel, "BACK", LeftColumn, FooterButtonTop, 204, 58, RequestClose, Back, Piece.Back);
        }

        tipCard = Plate(panel, "Rune tooltip", LeftColumn + LeftWidth - TipWidth, TipTop, TipWidth, TipHeight);
        tipText = Label(tipCard, "", 34, 22, TipWidth - 68, TipHeight - 44, CaptionSize, name: "Rune tooltip text");
        tipText.lineSpacing = -7;
        tipCard.gameObject.SetActive(false);
    }

    RectTransform Plate(Transform parent, string name, float x, float y, float width, float height) =>
        style.Panel(parent, name, x, y, width, height);

    void TitlePlate(Transform parent, string text, float x, float y, float w, float h, float size) =>
        style.Title(parent, text, x, y, w, h, size);

    Tile MakeJewel(RectTransform parent, int id, float x, float y, float size, bool socket)
    {
        var tile = new Tile { rect = Node(parent, socket ? id == Hilt ? "Hilt socket" : "Tip socket" : StoneAt(id).Name,
            x, y, size, size) };
        tile.recess = Layer(tile.rect, sprites.recess, Recess);
        tile.recess.preserveAspect = true;
        var rune = socket ? null : StoneAt(id);
        bool grand = rune?.Grade == RuneGrade.Grand;
        tile.ring = Layer(tile.rect, rune == null ? sprites.socket : style.Dressing.RuneRing(rune.Grade, sprites.socket), IronTrim);
        tile.ring.preserveAspect = true;
        float stoneSize = socket ? size * .76f : rune.Grade == RuneGrade.Lesser ? 34 : grand ? 50 : 42;
        float inset = (size - stoneSize) / 2;
        if (!socket)
        {
            var outline = sprites.Stone(Array.IndexOf(Domains, rune.Domain));
            tile.imprint = Picture(tile.rect, outline, inset, inset, stoneSize, stoneSize, WithAlpha(JewelInk(rune.Domain), .25f));
        }
        tile.jewel = Node(tile.rect, "Stone and setting", 0, 0, size, size);
        tile.jewel.anchorMin = tile.jewel.anchorMax = tile.jewel.pivot = Vector2.one * .5f;
        tile.jewel.anchoredPosition = Vector2.zero;
        tile.stone = Picture(tile.jewel, null, inset, inset, stoneSize, stoneSize, Color.white);
        tile.mark = Picture(tile.jewel, null, size * .33f, size * .33f, size * .34f, size * .34f, Color.white);
        tile.sheen = Picture(tile.jewel, sprites.sheen, inset, inset, stoneSize, stoneSize, Color.white);
        tile.light = style.Dress(tile.rect, Piece.DomainSigilRing, 0, 0, 0, 0, Color.clear, finish: Finish.Additive);
        Stretch(tile.light.rectTransform);
        tile.light.preserveAspect = true;
        tile.flash = style.Dress(tile.rect, Piece.DomainSigilRing, 0, 0, size, size, Color.white, finish: Finish.Additive);
        tile.flash.rectTransform.pivot = Vector2.one * .5f;
        tile.flash.rectTransform.anchoredPosition = new Vector2(size / 2, -size / 2);
        tile.flash.enabled = false;
        var selection = style.Dress(tile.rect, Piece.DomainSigilRing, 0, 0, 0, 0, Gold, finish: Finish.Additive);
        Stretch(selection.rectTransform);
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

    GMMenuButton BuildButton(RectTransform parent, string caption, float x, float y, float w, float h, Action action, int id, Piece icon)
    {
        var button = style.Button(parent, caption, x, y, w, action, h, icon: icon);
        var rect = (RectTransform)button.transform;
        hits[id] = new Hit { rect = rect, action = () => { if (button.interactable) action(); } };
        Hook(rect, EventTriggerType.PointerEnter, _ => Point(id));
        Hook(rect, EventTriggerType.PointerExit, _ => { if (hover == id) Point(-1); });
        return button;
    }

    void UpdateTip(int id)
    {
        string text = "";
        if (IsStone(id))
        {
            var rune = StoneAt(id);
            int n = RuneBook.Available(rune);
            text = TipTitle(rune) + (n == 0 ? "\nNone owned. Lords and treasure chests carry runes." :
                $"\n+{rune.Points} {rune.Domain} · {GlowWords(rune.Domain)} glow · {n} in pouch");
        }
        else if (IsSocket(id))
        {
            var rune = actual[id];
            text = rune == null ? (lookOnly ? "Empty socket" : "Empty socket. Pick a rune from the pouch to fill it.") :
                $"{TipTitle(rune)}\n{PointsText(rune)} · {GlowWords(rune.Domain)} glow" +
                (lookOnly ? "" : " · Right-click to remove");
        }
        tipCard.gameObject.SetActive(text.Length > 0);
        tipText.text = text;
    }

    static string TipTitle(DomainRune rune) =>
        $"<color=#{ColorUtility.ToHtmlStringRGB(DomainInk(rune.Domain))}>{rune.Name.ToUpperInvariant()}</color>";

    static string GlowWords(Domain domain) => domain switch
    {
        Domain.Frost => "glacier blue", Domain.Hex => "violet", Domain.Blood => "dark wine", _ => "ivory"
    };

    void Line(RectTransform parent, float x, float y, float w, float h) => style.Rule(parent, x, y, w, h);

    TMP_Text Label(Transform parent, string text, float x, float y, float w, float h, float size,
        Color? color = null, bool center = false, bool heading = false, string name = null) =>
        style.Label(parent, text, x, y, w, h, size, color, center, heading, name);

#if GM_DEBUG || DEBUG || GM_SANDBOX
    internal int AuditLayout(int width, int height, string state, ICollection<string> report)
    {
        var rails = new HashSet<RectTransform> { panel };
        foreach (var image in panel.GetComponentsInChildren<Image>())
            if (image.isActiveAndEnabled && sprites.plate && image.sprite == sprites.plate)
                rails.Add((RectTransform)image.rectTransform.parent);

        return UILayoutAudit.Run(panel, state, width, height, report, rails,
            hits.Values.Select(hit => hit.rect), tipCard, detailPlate, new Vector2(FrameWidth, FrameHeight), TextPadding);
    }
#endif
}
