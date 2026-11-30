using System;
using System.Linq;
using System.Text;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class GMRunesScreen
{
    // Domain bonuses remain earned after points fall. Shares and deltas use the live, uncapped totals.
    int lastThreshold;
    DominionDef[][] domainBonuses;
    readonly TMP_Text[] rowTitles = new TMP_Text[4];
    readonly GMDomainCounter[] counters = new GMDomainCounter[4];
    readonly RectTransform[] fills = new RectTransform[4], changes = new RectTransform[4];
    readonly Image[] changePaint = new Image[4];
    float detailWidth;
    RectTransform detailContent;

    void BuildDomains(RectTransform panel)
    {
        // Build the display data after all static fields in the partial class are initialized.
        var bonuses = BuildData.Dominions?.Where(bonus => bonus != null && bonus.rank > 0).ToArray()
            ?? Array.Empty<DominionDef>();
        lastThreshold = bonuses.Select(bonus => bonus.rank).DefaultIfEmpty(1).Max();
        domainBonuses = Domains.Select(domain => bonuses.Where(bonus => bonus.domain == domain)
            .OrderBy(bonus => bonus.rank).ToArray()).ToArray();

        Label(panel, "DOMAIN POINTS", 25, 13, 608, 40, 33, heading: true);
        float rowHeight = small ? 45 : 44;
        for (int i = 0; i < Domains.Length; i++)
        {
            var domain = Domains[i];
            var row = Node(panel, domain + " points", 23, 64 + i * rowHeight, 614, rowHeight);
            Picture(row, GMUIStyle.DomainIcon(domain), 0, 5, 33, 33, GMDomainLedger.Accent(domain));
            var title = rowTitles[i] = Label(row, "", 40, 0, 325, rowHeight, BodySize);
            var reserve = Label(row, "", 0, 0, 0, 0, BodySize);
            counters[i] = new GMDomainCounter(row, domain, title, reserve, false);
            reserve.gameObject.SetActive(false);
            GMBuildSheet.TL(title.rectTransform, 43, 0, 321, rowHeight);
            title.fontSize = BodySize;
            var rail = (RectTransform)row.Find("Point scale");
            GMBuildSheet.TL(rail, 333, 16, 259, 12);
            fills[i] = (RectTransform)rail.Find("Current points");
            changes[i] = GMDomainLedger.Rect(rail, "Preview change");
            changePaint[i] = GMDomainLedger.Paint(changes[i], GMDomainLedger.Accent(domain));

            foreach (var bonus in domainBonuses[i])
            {
                float x = 333 + 259 * Fraction(bonus.rank);
                var label = row.Find("Threshold " + bonus.rank);
                if (label) label.gameObject.SetActive(false);
                var notch = (RectTransform)row.Find("Notch " + bonus.rank);
                if (notch) GMBuildSheet.TL(notch, x - 4, 11, 8, 22);
            }
            Bind(row, FirstRow + i, Layer(row, sprites.plate, WithAlpha(Bronze, .65f), true));
        }

        float shareY = 64 + rowHeight * Domains.Length + 5;
        swordShare = Label(panel, "", 28, shareY, 604, 65, BodySize, Muted);
        float detailY = shareY + 70;
        var plate = Plate(panel, "One Domain's bonuses", 18, detailY, 624, panel.sizeDelta.y - detailY - 18);
        var viewport = Node(plate, "Detail viewport", 15, 11, 594, plate.sizeDelta.y - 22);
        viewport.gameObject.AddComponent<RectMask2D>();
        var scrollHit = viewport.gameObject.AddComponent<Image>();
        scrollHit.color = Color.clear;
        detailContent = Node(viewport, "Scrollable details", 0, 0, 594, viewport.sizeDelta.y);
        detailWidth = 580;
        detailText = Label(detailContent, "", 3, 0, detailWidth, 1, BodySize);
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
            counters[i].Refresh();
        }
        swordShare.text = share.Length == 0 ? "Your sword adds nothing yet." :
            (pointPreview ? "Your sword would add:\n" : "Your sword adds:\n") + share;
        if (detailDomain != domain || detailIsPreview != pointPreview)
        {
            detailDomain = domain;
            detailIsPreview = pointPreview;
            detailScroll.verticalNormalizedPosition = 1;
        }
        int index = domain.HasValue ? Array.IndexOf(Domains, domain.Value) : -1;
        string nextDetail = index >= 0 ? DomainDetails(index) : "Point at a rune to see what it gives.";
        if (previousDetail != nextDetail)
        {
            float scroll = detailScroll.verticalNormalizedPosition;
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
        var text = new StringBuilder($"<color=#D5AE78>{d.ToUpperInvariant()}</color>   {points} {(points == 1 ? "point" : "points")}");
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
        float progress = Mathf.Clamp01((Time.unscaledTime - seatAt) / Mathf.Max(.01f, effectTime));
        for (int i = 0; i < Domains.Length; i++)
        {
            float shownPoints = !pointPreview && progress < 1 ? Mathf.Lerp(beforeTotals[i], totals[i], progress) : totals[i];
            int live = Mathf.RoundToInt(shownPoints);
            int after = projected[i];
            bool changed = pointPreview && after != live;
            bool loss = changed && after < live;
            string stat = changed ? $"{live} > {after}" : live.ToString();
            string suffix = loss ? "  <color=#E5DAC0>↓ lose</color>" : "";
            rowTitles[i].text = $"{Domains[i]}  {stat}{suffix}";
            float currentFill = Fraction(loss ? after : shownPoints);
            fills[i].anchorMax = new Vector2(currentFill, 1);
            changes[i].anchorMin = new Vector2(currentFill, 0);
            changes[i].anchorMax = new Vector2(changed ? Fraction(Mathf.Max(live, after)) : currentFill, 1);
            changePaint[i].enabled = changed && changes[i].anchorMax.x > currentFill;
            changePaint[i].color = loss ? new Color32(229, 218, 192, 255) :
                WithAlpha(GMDomainLedger.Accent(Domains[i]), .47f + .53f * pulse);
        }
    }

    float Fraction(float value) => Mathf.Clamp01(value / lastThreshold);
}
