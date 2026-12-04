using System;
using System.Linq;
using System.Text;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuStyle;

public sealed partial class GMRunesScreen
{
    // Domain bonuses remain earned after points fall. Shares and deltas use the live, uncapped totals.
    DominionDef[][] domainBonuses;
    readonly GMDomainPointRow[] domainRows = new GMDomainPointRow[4];
    float detailWidth;
    RectTransform detailContent;

    void BuildDomains(RectTransform panel)
    {
        domainBonuses = Domains.Select(domain => GMMapWords.Bonuses(domain).OrderBy(bonus => bonus.rank).ToArray()).ToArray();
        TitlePlate(panel, "DOMAIN POINTS", 25, 11, 286, 69, 30);
        for (int i = 0; i < Domains.Length; i++)
        {
            var row = domainRows[i] = new GMDomainPointRow(style, panel, Domains[i], 25, 84 + 88 * i);
            Bind(row.Rect, FirstRow + i, style.RowEdge(row.Rect));
        }

        swordShare = Label(panel, "", 36, 440, 582, 40, CaptionSize, Muted, name: "Sword contribution");
        const float detailY = 484;
        var plate = detailPlate = Plate(panel, "Domain detail panel", 24, detailY, 606, panel.rect.height - detailY - 28);
        var viewport = Node(plate, "Detail viewport", 34, 29, plate.rect.width - 68, plate.rect.height - 58);
        viewport.gameObject.AddComponent<RectMask2D>();
        var scrollHit = viewport.gameObject.AddComponent<Image>();
        scrollHit.color = Color.clear;
        detailWidth = viewport.rect.width - 8;
        detailContent = Node(viewport, "Scrollable details", 0, 0, viewport.rect.width, viewport.rect.height);
        detailText = Label(detailContent, "", 2, 0, detailWidth, 1, 25, name: "Domain detail text");
        detailText.enableAutoSizing = false;
        detailText.alignment = TextAlignmentOptions.TopLeft;
        detailScroll = plate.gameObject.AddComponent<ScrollRect>();
        detailScroll.content = detailContent;
        detailScroll.viewport = viewport;
        detailScroll.horizontal = false;
        detailScroll.movementType = ScrollRect.MovementType.Clamped;
        detailScroll.scrollSensitivity = 31;
    }

    static int CurrentEarned(Domain domain)
    {
        var build = GM.I ? GM.I.campaign?.build : null;
        return build == null ? 0 : build.earned[(int)domain];
    }

    int Share(Domain domain, DomainRune[] pair)
    {
        int hilt = pair[Hilt]?.Points ?? 0;
        int tip = Mathf.Min(RuneBook.PointCap - hilt, pair[Tip]?.Points ?? 0);
        return (pair[Hilt]?.Domain == domain ? hilt : 0) + (pair[Tip]?.Domain == domain ? tip : 0);
    }

    void UpdateDomains(Domain? domain)
    {
        var all = GM.I ? GM.I.campaign?.DomainPoints(observe: false) : null;
        var share = new StringBuilder();
        for (int i = 0; i < Domains.Length; i++)
        {
            var d = Domains[i];
            totals[i] = all != null && all.TryGetValue(d, out int points) ? points : 0;
            int current = Share(d, actual);
            int shownShare = pointPreview ? Share(d, trial) : current;
            projected[i] = totals[i] - current + shownShare;
            earned[i] = CurrentEarned(d);
            if (shownShare > 0)
            {
                if (share.Length > 0) share.Append(", ");
                share.Append(shownShare).Append(' ').Append(d);
            }
        }
        string weapon = layoutStaff ? "Your staff" : "Your sword";
        swordShare.text = share.Length == 0 ? weapon + " adds nothing yet." :
            weapon + (pointPreview ? " would add " : " adds ") + share + ".";
        bool resetScroll = previousDetail == null || detailDomain != domain || detailIsPreview != pointPreview;
        detailDomain = domain;
        detailIsPreview = pointPreview;
        int index = domain.HasValue ? Array.IndexOf(Domains, domain.Value) : -1;
        string nextDetail = index >= 0 ? DomainDetails(index) : "Point at a rune to see what it gives.";
        if (previousDetail != nextDetail)
        {
            float scroll = resetScroll ? 1 : detailScroll.verticalNormalizedPosition;
            previousDetail = detailText.text = nextDetail;
            float size = detailText.GetPreferredValues(nextDetail, detailWidth, 0).y + 10;
            detailText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size);
            detailContent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(size, detailScroll.viewport.rect.height));
            detailScroll.verticalNormalizedPosition = scroll;
        }
        AnimateDomains(1);
    }

    string DomainDetails(int index)
    {
        string d = Domains[index].ToString();
        int points = projected[index];
        var ink = ColorUtility.ToHtmlStringRGB(DomainInk(Domains[index]));
        var text = new StringBuilder($"<color=#{ink}>{d.ToUpperInvariant()}</color>   {points} {(points == 1 ? "point" : "points")}");
        var bonuses = domainBonuses[index];
        if (bonuses.Length == 0) return text.Append("\nNo bonus information available.").ToString();
        if (pointPreview)
        {
            var gains = bonuses.Where(bonus => bonus.rank > earned[index] && bonus.rank <= points).ToArray();
            var keep = bonuses.Where(bonus => bonus.rank <= earned[index]).ToArray();
            int added = points - totals[index];
            if (added > 0 || gains.Length > 0)
            {
                text.Append("\n<color=#D5AE78>You gain</color>");
                if (added > 0) WritePoints(added, Domains[index]);
                foreach (var bonus in gains) WriteBonus(bonus);
            }
            bool wroteLoss = false;
            for (int i = 0; i < Domains.Length; i++)
            {
                int delta = projected[i] - totals[i];
                if (delta >= 0) continue;
                if (!wroteLoss) text.Append("\n<color=#D5AE78>You lose</color>");
                wroteLoss = true;
                WritePoints(-delta, Domains[i]);
            }
            if (keep.Length > 0)
            {
                text.Append("\n<color=#D5AE78>You keep</color>");
                foreach (var bonus in keep) WriteBonus(bonus);
            }
        }
        else
        {
            int rank = bonusDomain == Domains[index] && Time.unscaledTime < bonusAt ? previousBonusRank : earned[index];
            var keep = bonuses.Where(bonus => bonus.rank <= rank).ToArray();
            if (keep.Length > 0)
            {
                text.Append("\n<color=#D5AE78>You have now</color>");
                foreach (var bonus in keep) WriteBonus(bonus);
            }
            var next = bonuses.FirstOrDefault(bonus => bonus.rank > rank);
            if (next != null)
            {
                text.Append("\n<color=#D5AE78>Next</color>");
                WriteBonus(next);
                int more = Mathf.Max(0, next.rank - points);
                if (more > 0) text.Append('\n').Append(more).Append(" more ").Append(d).Append(more == 1 ? " point" : " points");
            }
            else text.Append("\nEvery ").Append(d).Append(" bonus is yours.");
        }
        return text.ToString();

        void WriteBonus(DominionDef bonus)
        {
            bool glint = !pointPreview && bonusDomain == Domains[index] && Time.unscaledTime >= bonusAt &&
                bonus.rank > previousBonusRank && bonus.rank <= newBonusRank;
            text.Append(glint ? "\n<color=#FFD48A><b>" : "\n<b>").Append(bonus.name)
                .Append(glint ? "</b></color>\n" : "</b>\n").Append(bonus.line);
        }

        void WritePoints(int count, Domain domain) =>
            text.Append('\n').Append(count).Append(' ').Append(domain).Append(count == 1 ? " point" : " points");
    }

    void AnimateDomains(float pulse)
    {
        float progress = Mathf.Clamp01((Time.unscaledTime - seatAt) / .3f);
        for (int i = 0; i < Domains.Length; i++)
        {
            float points = !pointPreview && progress < 1 ? Mathf.Lerp(beforeTotals[i], totals[i], progress) : totals[i];
            bool flash = bonusDomain == Domains[i] && Time.unscaledTime >= bonusAt;
            float age = flash ? Time.unscaledTime - bonusAt : 1;
            int rank = bonusDomain == Domains[i] && Time.unscaledTime < bonusAt ? previousBonusRank : earned[i];
            domainRows[i].Paint(points, pointPreview ? projected[i] : null, rank, pulse, age,
                flash ? previousBonusRank : rank);
        }
    }

}

// The Runes, Domains and Stats pages use the same persistent threshold sockets.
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
