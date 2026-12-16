using System;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuStyle;

public sealed partial class GMRunesScreen
{
    sealed class RuneDetailBlock
    {
        internal RectTransform rect;
        internal Image icon, domainIcon;
        internal Tile jewel;
        internal TMP_Text heading, name, effect, domain;
    }

    // The separate armoury screen retains its existing captions.
    string WeaponTitle => standalone ? "ON YOUR BLADE" : layoutStaff ? "ON YOUR STAFF" : "ON YOUR GREATSWORD";
    const string InHand = "IN YOUR HAND", TheRune = "THE RUNE", ComesOut = "COMES OUT";
    const float DetailGap = 14;
    float DetailIconSize => standalone ? 64 : 72;
    float DetailTextX => DetailIconSize + 14;
    readonly RuneDetailBlock[] bladeDetails = new RuneDetailBlock[RuneBook.SocketCount];
    RuneDetailBlock contextDetail;
    Tile handJewel;
    TMP_Text detailHeading;
    (DomainRune first, DomainRune second, DomainRune hand, DomainRune pouch, int outgoingSlot)? previousDetail;

    RectTransform tray, bagTarget, pouchRule;
    TMP_Text bagCount, pouchSentence, staffNote;
    bool namePlates;
    string SocketName(int index) => layoutStaff ? (index == Hilt ? "HEAD" : "SHAFT") : (index == Hilt ? "HILT" : "TIP");

    void BuildEmbedded()
    {
        Label(panel, layoutStaff ? "YOUR STAFF" : "YOUR GREATSWORD", 36, 128, 180, 28, 16, Bronze);
        lookLabel = Label(panel, "", 224, 128, 572, 28, 18);
        // 16 Dec (owner: "black ugly background, can't glow on it"): the textured stone plate with a warm spotlight
        // and the rune halo, as on the standalone Runes page, instead of the black recess.
        var bay = style.DisplayBay(panel, "Weapon picture", 36, 162, 760, 150, new Vector2(780, 240), new Vector2(380, 75),
            spotlightAlpha: 60, plate: Color.Lerp(GMUITheme.Current.Inset, Color.white, .10f), edgeShade: .3f);
        bay.IsSword = true;
        var strip = bay.Rect;
        var render = Node(strip, "Weapon render", 0, 0, 760, 150);
        swordHalo = style.BayRender(bay, render, "Weapon halo", 6, 0, 748, 150, WithAlpha(Gold, .18f), GMMenuDressingArt.Finish.Halo);
        var picture = style.BayRender(bay, render, "Weapon", 12, 4, 736, 142, Color.white, GMMenuDressingArt.Finish.Weapon);
        sword ??= new SwordView();
        sword.Attach(swordHalo);
        sword.Attach(picture);
        handSpot = Node(strip, "Hand spot", 380, 75, 0, 0);

        for (int i = 0; i < sockets.Length; i++)
        {
            bool right = (i == Hilt) == layoutStaff;
            var slot = Node(panel, $"Rune socket {i + 1}", right ? 428 : 36, 324, 368, 176);
            var tile = sockets[i] = MakeJewel(slot, right ? 146 : 158, 0, 64, GMMenuDressingArt.Piece.WeaponSocketRing, socketSigil: true);
            Label(slot, SocketName(i), 4, 88, 360, 20, 16, Bronze, center: true);
            tile.name = Label(slot, "", 4, 108, 360, 24, 20, center: true);
            tile.name.enableAutoSizing = true;
            tile.name.fontSizeMin = 16;
            tile.replacement = Label(slot, "", 4, 132, 360, 44, 16, center: true);
            Bind(slot, i);
        }
        style.Dress(panel, GMMenuDressingArt.Piece.CardRule, 36, 500, 760, 2, GMUITheme.Current.Rule, stretch: true);
        style.SectionCrest(panel, 416, 501);
        Label(panel, "RUNE POUCH", 36, 516, 140, 24, 16, Bronze);
        pouchRule = style.Dress(panel, GMMenuDressingArt.Piece.Rule, 138, 528, 658, 1, GMUITheme.Current.Rule, stretch: true).rectTransform;
        pouchReturn = Label(panel, "Back to the pouch.", 578, 516, 116, 24, 16, Gold);
        bagCount = Label(panel, "", 698, 516, 98, 24, 16, Muted);
        bagCount.alignment = TextAlignmentOptions.MidlineRight;
        namePlates = GMUITheme.Pouch == GMUITheme.PouchLayout.NamePlates;
        bagTarget = Node(panel, "Pouch destination", 36, 548, 760, 56);
        Bind(bagTarget, PouchTarget);
        tray = Node(bagTarget, "Rune pouch tray", 0, 0, 760, namePlates ? 168 : 132);
        if (!namePlates) style.BuildCard(tray, InsetIron, IronTrim, GMMenuDressingArt.Piece.PouchTrayFrame);
        pouchSentence = Label(bagTarget, "", 0, 8, 760, 40, 18, Muted);
        pouchBracket = AddBrackets(bagTarget, 0, 0, 760, 56, 760);
        for (int i = 0; i < pouch.Length; i++)
        {
            var rune = RuneBook.All[i];
            var slot = Node(tray, rune.Name, 0, 0, namePlates ? 184 : 90, namePlates ? 80 : 100);
            var frame = namePlates ? style.BuildCard(slot, Iron, IronTrim, GMMenuDressingArt.Piece.PouchPlateFrame) : null;
            var tile = pouch[i] = MakeJewel(slot, namePlates ? 8 : 17, namePlates ? 16 : 0, namePlates ? 48 : 56, GMMenuDressingArt.Piece.PouchRing);
            tile.plateFrame = frame;
            tile.group = slot.gameObject.AddComponent<CanvasGroup>();
            tile.name = Label(slot, !namePlates && rune.Id == RuneHooks.BlackDraught ? "Black\nDraught" : rune.ShortName, namePlates ? 64 : 2, namePlates ? 17 : 56,
                namePlates ? 102 : 86, namePlates ? 24 : 44, namePlates ? 18 : 16, center: !namePlates);
            if (namePlates)
            {
                tile.name.textWrappingMode = TextWrappingModes.NoWrap;
                tile.name.enableAutoSizing = true;
                tile.name.fontSizeMin = 16;
                Label(slot, rune.Domain.ToString(), 64, 41, 102, 22, 16, DomainInk(rune.Domain));
            }
            else Picture(tile.setting, GMUIStyle.DomainIcon(rune.Domain), 40, 40, 16, 16, DomainInk(rune.Domain)).color = DomainInk(rune.Domain);
            Bind(slot, FirstStone + i);
        }
        notice = Label(panel, "", 36, 768, 760, 24, 16, Muted);
        BuildRuneDetail(style.BuildDetailFrame(panel));
    }

    void BuildRuneDetail(RectTransform panel)
    {
        previousDetail = null;
        detailHeading = !standalone ? Label(panel, WeaponTitle, 20, 16, 460, 40, 30, Gold, heading: true) : style.Title(panel, WeaponTitle, 25, 11, 286, 69, 30).GetComponentInChildren<TMP_Text>();
        if (!standalone)
        {
            Label(panel, "Runes stay with you when you fall. A new game clears them.", 16, 628, 464, 24, 16, Muted);
        }
        const float detailY = 90;
        var plate = detailPlate = !standalone ? Node(panel, "Rune details", 0, 58, 496, 568) : Plate(panel, "Rune detail panel", 24, detailY, 606, panel.rect.height - detailY - 28);
        var viewport = Node(plate, "Detail viewport", standalone ? 34 : 16, standalone ? 29 : 12, plate.rect.width - (standalone ? 68 : 32), plate.rect.height - (standalone ? 58 : 24));
        viewport.gameObject.AddComponent<RectMask2D>();
        var scrollHit = viewport.gameObject.AddComponent<Image>();
        scrollHit.color = Color.clear;
        var content = Node(viewport, "Scrollable details", 0, 0, viewport.rect.width, viewport.rect.height);
        for (int i = 0; i < bladeDetails.Length; i++)
            bladeDetails[i] = BuildDetailBlock(content, $"Socket {i + 1} details");
        contextDetail = BuildDetailBlock(content, "Rune in hand or pouch");
        if (!standalone)
            staffNote = Label(content, "Your Staff Bolts take the colour of the rune in the head of your staff.", 0, 0, 464, 24, 16, Muted);
        if (standalone) handJewel = MakeJewel(contextDetail.rect, 0, 0, DetailIconSize);
        detailScroll = plate.gameObject.AddComponent<ScrollRect>();
        detailScroll.content = content;
        detailScroll.viewport = viewport;
        detailScroll.horizontal = false;
        detailScroll.movementType = ScrollRect.MovementType.Clamped;
        detailScroll.scrollSensitivity = 31;
    }

    RuneDetailBlock BuildDetailBlock(RectTransform content, string name)
    {
        float width = content.rect.width - (standalone ? 8 : 0);
        var rect = Node(content, name, 2, 0, width, 0);
        var block = new RuneDetailBlock
        {
            rect = rect,
            heading = Label(rect, "", 0, 0, width, 28, CaptionSize, standalone ? Gold : Bronze, heading: standalone, name: "Section heading"),
            icon = Picture(rect, null, 0, 0, DetailIconSize, DetailIconSize, Parchment),
            name = Label(rect, "", DetailTextX, 0, width - DetailTextX, 1, standalone ? 28 : 30, Gold, name: "Rune name"),
            effect = Label(rect, "", DetailTextX, 0, width - DetailTextX, 1, standalone ? 25 : 18, name: "Rune effect")
        };
        if (!standalone)
        {
            block.jewel = MakeJewel(rect, 8, 8, 56, GMMenuDressingArt.Piece.WeaponSocketRing);
            block.heading.fontSize = block.heading.fontSizeMax = 16;
            block.heading.rectTransform.anchoredPosition = new Vector2(DetailTextX, 0);
            block.heading.rectTransform.sizeDelta = new Vector2(width - DetailTextX, 22);
            block.domainIcon = Picture(rect, null, DetailTextX, 0, 20, 20, Muted);
            block.domainIcon.preserveAspect = true;
            block.domain = Label(rect, "", DetailTextX + 26, 0, width - DetailTextX - 26, 24, 16, Muted);
        }
        block.icon.preserveAspect = true;
        block.name.alignment = block.effect.alignment = TextAlignmentOptions.TopLeft;
        return block;
    }

    float PaintDetailBlock(RuneDetailBlock block, DomainRune rune, string heading, float top, bool inHand = false)
    {
        if (!standalone) return PaintEmbeddedDetail(block, rune, heading, top);
        block.rect.anchoredPosition = new Vector2(2, -top);
        block.heading.gameObject.SetActive(heading != null);
        block.heading.text = heading ?? "";
        float rowTop = heading == null ? 0 : TextHeight(block.heading, block.heading.rectTransform.rect.width);
        block.icon.enabled = rune != null && !inHand;
        if (block.icon.enabled)
        {
            block.icon.sprite = rune.Icon ? rune.Icon : GMUIStyle.DomainIcon(rune.Domain);
            block.icon.color = RuneCatalogue.StoneInk(rune.Domain);
            block.icon.rectTransform.anchoredPosition = new Vector2(0, -rowTop);
        }

        block.name.text = rune?.Name ?? "Empty socket";
        block.name.color = rune == null ? Muted : Gold;
        var nameRect = block.name.rectTransform;
        nameRect.anchoredPosition = new Vector2(rune == null ? 0 : DetailTextX, -rowTop);
        float nameHeight = TextHeight(block.name, nameRect.rect.width);
        block.effect.gameObject.SetActive(rune != null);
        float effectTop = rowTop + nameHeight;
        block.effect.text = rune?.Line ?? "";
        block.effect.rectTransform.anchoredPosition = new Vector2(DetailTextX, -effectTop);
        float height = rune == null ? effectTop : Mathf.Max(rowTop + DetailIconSize,
            effectTop + TextHeight(block.effect, block.effect.rectTransform.rect.width));
        block.rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        return top + height + DetailGap;
    }

    float PaintEmbeddedDetail(RuneDetailBlock block, DomainRune rune, string caption, float top)
    {
        block.rect.anchoredPosition = new Vector2(0, -top);
        block.icon.enabled = false;
        PaintSocket(block.jewel, rune);
        block.heading.text = caption ?? "";
        float y = caption == null ? 0 : 22;
        block.name.text = rune?.Name ?? "No rune set";
        block.name.color = rune == null ? Muted : Gold;
        block.name.fontSize = block.name.fontSizeMax = rune == null ? 20 : 30;
        block.name.fontSizeMin = rune == null ? 20 : 22;
        block.name.enableAutoSizing = true;
        block.name.textWrappingMode = TextWrappingModes.NoWrap;
        block.name.rectTransform.anchoredPosition = new Vector2(DetailTextX, -y);
        block.name.rectTransform.sizeDelta = new Vector2(378, 40);
        block.domain.gameObject.SetActive(rune != null);
        block.domainIcon.enabled = rune != null;
        block.effect.gameObject.SetActive(rune != null);
        y += 40;
        if (rune != null)
        {
            block.domain.text = rune.Domain.ToString();
            block.domain.color = block.domainIcon.color = DomainInk(rune.Domain);
            block.domainIcon.sprite = GMUIStyle.DomainIcon(rune.Domain);
            block.domain.rectTransform.anchoredPosition = new Vector2(DetailTextX + 26, -y);
            block.domainIcon.rectTransform.anchoredPosition = new Vector2(DetailTextX, -y - 2);
            y += 24;
            block.effect.text = rune.Line;
            block.effect.rectTransform.anchoredPosition = new Vector2(DetailTextX, -y);
            y += TextHeight(block.effect, 378);
        }
        float height = Mathf.Max(104, y);
        block.rect.sizeDelta = new Vector2(464, height);
        return top + height + DetailGap;
    }

    void UpdateRuneDetail(DomainRune pointedRune, int outgoingSlot)
    {
        var state = (actual[0], actual[1], held, pointedRune, outgoingSlot);
        if (previousDetail == state) return;
        previousDetail = state;
        detailHeading.text = held != null ? InHand : !standalone && pointedRune != null ? "IN YOUR POUCH" : WeaponTitle;
        if (standalone)
        {
            handJewel.setting.gameObject.SetActive(held != null);
            PaintJewel(handJewel, held);
        }
        contextDetail.rect.gameObject.SetActive(held != null || pointedRune != null);
        float top = 0;
        if (held != null)
        {
            contextDetail.rect.SetAsFirstSibling();
            top = PaintDetailBlock(contextDetail, held, null, top, inHand: true);
        }
        for (int row = 0; row < bladeDetails.Length; row++)
        {
            int i = !standalone && layoutStaff ? 1 - row : row;
            bool visible = standalone || pointedRune == null && (held == null || i == outgoingSlot);
            bladeDetails[i].rect.gameObject.SetActive(visible);
            if (visible) top = PaintDetailBlock(bladeDetails[i], actual[i], i == outgoingSlot ? ComesOut : standalone ? null : SocketName(i), top);
        }
        if (pointedRune != null)
        {
            contextDetail.rect.SetAsLastSibling();
            top = PaintDetailBlock(contextDetail, pointedRune, standalone ? TheRune : null, top);
        }

        if (!standalone)
        {
            bool showNote = layoutStaff && held == null && pointedRune == null && (actual[0] != null || actual[1] != null);
            staffNote.gameObject.SetActive(showNote);
            staffNote.rectTransform.anchoredPosition = new Vector2(0, -top);
            if (showNote) top += 24;
        }
        detailScroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(top, detailScroll.viewport.rect.height));
        detailScroll.StopMovement();
        detailScroll.verticalNormalizedPosition = 1;
    }
}

// The Domains and Stats pages use the same persistent threshold sockets.
internal sealed class GMDomainPointRow
{
    internal RectTransform Rect { get; }
    readonly Domain domain;
    readonly Color ink;
    readonly TMP_Text total, bonus;
    readonly Image icon, badge, changePaint;
    readonly Image[] rings = new Image[3], stones = new Image[3], sheens = new Image[3];
    readonly RectTransform fill, change;
    int lastRank = -1;

    internal GMDomainPointRow(GMMenuStyle style, RectTransform parent, Domain domain, float x, float y, bool compact = false)
    {
        this.domain = domain;
        ink = DomainInk(domain);
        float height = compact ? 48 : 88;
        float width = compact ? 586 : 604;
        Rect = Node(parent, (compact ? "Compact " : "") + domain + " points", x, y, width, height);
        float size = compact ? 44 : 64, badgeY = (height - size) / 2;
        Picture(Rect, style.Art.recess, 12, badgeY, size, size, Recess);
        icon = Picture(Rect, GMUIStyle.DomainIcon(domain), 12 + size * .2f, badgeY + size * .2f, size * .6f, size * .6f, ink);
        badge = Picture(Rect, style.Art.socket, 12, badgeY, size, size, ink);
        style.Label(Rect, domain.ToString(), compact ? 72 : 92, compact ? 0 : 11, 150,
            compact ? height : 36, 28, ink, heading: true);
        if (!compact)
        {
            bonus = style.Label(Rect, "", 92, 45, 230, 34, CaptionSize, Muted);
            bonus.textWrappingMode = TextWrappingModes.NoWrap;
            bonus.overflowMode = TextOverflowModes.Ellipsis;
        }
        total = style.Label(Rect, "", 238, compact ? 0 : 4, 82, compact ? height : 60,
                compact ? 34 : 44, ink);
            total.fontStyle = FontStyles.Bold;
        total.alignment = TextAlignmentOptions.MidlineRight;
        total.enableAutoSizing = true;
        total.fontSizeMin = CaptionSize;
        total.fontSizeMax = compact ? 34 : 44;
        total.textWrappingMode = TextWrappingModes.NoWrap;
        float railY = height / 2 - 6, railX = 336, railWidth = compact ? 216 : 236;
        var rail = Node(Rect, "Point scale", railX, railY, railWidth, 12);
        Layer(rail, style.Art.line, Track);
        fill = GMDomainLedger.Rect(rail, "Current points");
        Layer(fill, style.Art.line, ink);
        change = GMDomainLedger.Rect(rail, "Preview change");
        changePaint = Layer(change, style.Art.line, ink);
        int domainIndex = Array.IndexOf(Domains, domain);
        float socketSize = compact ? 36 : 40;
        for (int i = 0; i < 3; i++)
        {
            float sx = railX + railWidth * (i + 1) / 3 - socketSize / 2;
            float sy = (height - socketSize) / 2;
            Picture(Rect, style.Art.recess, sx, sy, socketSize, socketSize, Recess);
            stones[i] = Picture(Rect, style.Art.Stone(domainIndex), sx + 4, sy + 4, socketSize - 8, socketSize - 8, JewelInk(domain));
            var shimmer = Node(Rect, "Threshold sheen", sx + 4, sy + 4, socketSize - 8, socketSize - 8);
            shimmer.gameObject.AddComponent<RectMask2D>();
            sheens[i] = Picture(shimmer, style.Art.sheen, 0, 0, socketSize - 8, socketSize - 8, Parchment);
            rings[i] = Picture(Rect, style.Art.socket, sx, sy, socketSize, socketSize, IronTrim);
        }
    }

    internal void Paint(float points, int? preview, int earned, float pulse = 0, float flashAge = 1, int previousRank = 0)
    {
        int now = Mathf.RoundToInt(points), after = preview ?? now;
        bool changed = after != now, loss = changed && after < now;
        total.text = changed ? $"{now} > {after}" : now.ToString();
        total.color = now == 0 ? Muted : ink;
        icon.color = SpriteInk(icon.sprite, WithAlpha(ink, now == 0 ? .45f : 1));
        badge.color = WithAlpha(Color.white, now == 0 ? .45f : 1);
        if (bonus && lastRank != earned)
        {
            lastRank = earned;
            var latest = BuildData.Dominion(domain, earned);
            bonus.text = latest?.name ?? "No bonus yet";
            bonus.color = latest == null ? Muted : Gold;
        }
        float fraction = Mathf.Clamp01((loss ? after : points) / 9f);
        fill.anchorMax = new Vector2(fraction, 1);
        change.anchorMin = new Vector2(fraction, 0);
        change.anchorMax = new Vector2(changed ? Mathf.Clamp01(Mathf.Max(now, after) / 9f) : fraction, 1);
        changePaint.enabled = changed;
        changePaint.color = loss ? Parchment : WithAlpha(ink, .47f + .53f * pulse);
        for (int i = 0; i < rings.Length; i++)
        {
            int rank = 3 * (i + 1);
            bool on = rank <= earned, aboutToLight = !on && preview.HasValue && rank <= after;
            float flash = on && rank > previousRank ? 1 - Mathf.Clamp01(flashAge / .3f) : 0;
            stones[i].enabled = on || aboutToLight;
            stones[i].color = WithAlpha(JewelInk(domain), on ? 1 : .5f);
            rings[i].color = WithAlpha(Color.white, on ? 1 : aboutToLight ? .55f + .45f * pulse : .55f);
            sheens[i].enabled = flash > 0;
            sheens[i].color = WithAlpha(Parchment, Mathf.Sin(flash * Mathf.PI));
            if (flash > 0) sheens[i].rectTransform.anchoredPosition =
                new Vector2(Mathf.Lerp(-18, 18, 1 - flash), 0);
        }
    }
}
