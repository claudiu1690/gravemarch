using System;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuStyle;

public sealed partial class GMRunesScreen
{
    float detailWidth;
    RectTransform detailContent;
    Image detailIcon;

    void BuildRuneDetail(RectTransform panel)
    {
        TitlePlate(panel, "THE RUNE", 25, 11, 286, 69, 30);
        detailIcon = Picture(panel, null, 36, 82, 64, 64, Parchment);
        const float detailY = 156;
        var plate = detailPlate = Plate(panel, "Rune detail panel", 24, detailY, 606, panel.rect.height - detailY - 28);
        var viewport = Node(plate, "Detail viewport", 34, 29, plate.rect.width - 68, plate.rect.height - 58);
        viewport.gameObject.AddComponent<RectMask2D>();
        var scrollHit = viewport.gameObject.AddComponent<Image>();
        scrollHit.color = Color.clear;
        detailWidth = viewport.rect.width - 8;
        detailContent = Node(viewport, "Scrollable details", 0, 0, viewport.rect.width, viewport.rect.height);
        detailText = Label(detailContent, "", 2, 0, detailWidth, 1, 25, name: "Rune detail text");
        detailText.enableAutoSizing = false;
        detailText.alignment = TextAlignmentOptions.TopLeft;
        detailScroll = plate.gameObject.AddComponent<ScrollRect>();
        detailScroll.content = detailContent;
        detailScroll.viewport = viewport;
        detailScroll.horizontal = false;
        detailScroll.movementType = ScrollRect.MovementType.Clamped;
        detailScroll.scrollSensitivity = 31;
    }

    void UpdateRuneDetail(DomainRune rune)
    {
        detailIcon.enabled = rune != null;
        if (rune != null)
        {
            detailIcon.sprite = rune.Icon ? rune.Icon : GMUIStyle.DomainIcon(rune.Domain);
            detailIcon.color = RuneCatalogue.StoneInk(rune.Domain);
        }

        string text = "Point at a rune to read it.";
        if (rune != null)
        {
            string location = actual[Hilt] == rune ? (layoutStaff ? "In the head socket." : "In the hilt socket.") :
                actual[Tip] == rune ? (layoutStaff ? "In the shaft socket." : "In the tip socket.") : "In the pouch.";
            text = $"{TipTitle(rune)}\n\n{rune.Line}\n\nCarried by {rune.Lord}.\n{location}";
            if (rune.Id == RuneHooks.RedPact && string.IsNullOrEmpty(GM.I?.campaign?.carried))
                text += "\nYou carry no Sigil yet.";
        }

        if (previousDetail == text) return;
        previousDetail = detailText.text = text;
        float size = detailText.GetPreferredValues(text, detailWidth, 0).y + 10;
        detailText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size);
        detailContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(size, detailScroll.viewport.rect.height));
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
