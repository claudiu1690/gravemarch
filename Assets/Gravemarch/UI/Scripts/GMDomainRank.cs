using Gravemarch.Core;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI: one Domain with its icon, name and rank.
public class GMDomainRank : MonoBehaviour
{
    public Domain domain;
    GMDomainCounter counter;
    public Image icon;
    public TMP_Text rankLabel, nameLabel;
    public TMP_Text givesLabel;          // what the player's points in this Domain give right now (GameState.DomainStats)
    public TMP_Text milestoneLabel;      // "next at 3": Domain milestones are at ranks 3 and 6
    public CanvasGroup group;

    public void Set(int rank)
    {
        var c = GMDomainLedger.Accent(domain);
        if (icon) { icon.sprite = GMUIStyle.DomainIcon(domain); icon.color = c; }
        if (rankLabel) { rankLabel.text = rank.ToString(); rankLabel.color = rank > 0 ? Color.white : GMUIStyle.Dim; }
        if (nameLabel) { nameLabel.text = GMUIStyle.DomainName(domain); nameLabel.color = c; }
        if (givesLabel)
        {
            string now = null, each = null;
            if (GameState.DomainStats != null) GameState.DomainStats.TryGetValue(domain, out now);
            if (GameState.DomainStatEach != null) GameState.DomainStatEach.TryGetValue(domain, out each);
            givesLabel.text = rank > 0 && !string.IsNullOrEmpty(now) ? now : !string.IsNullOrEmpty(each) ? "Each point: " + each : GMUIStyle.PointsGive(domain);
        }
        if (milestoneLabel) milestoneLabel.text = rank < 3 ? "next at 3" : rank < 6 ? "next at 6" : rank < 9 ? "next at 9" : "complete";
        if (group) group.alpha = rank > 0 ? 1f : 0.55f;
    }

    public static void SetMapRows(GMDomainRank[] rows)
    {
        foreach (var badge in rows)
        {
            if (!badge) continue;
            int index = System.Array.IndexOf(BuildData.Domains, badge.domain);
            var row = (RectTransform)badge.transform.parent;
            row.gameObject.SetActive(index >= 0);
            if (index < 0) continue;
            if (badge.counter == null)
            {
                GMBuildSheet.TL(row, 24, 72 + 183 * index, 512, 178);
                GMBuildSheet.TL((RectTransform)badge.transform, 2, 4, 58, 58);
                badge.icon.sprite = GMUIStyle.DomainIcon(badge.domain);
                badge.icon.color = GMDomainLedger.Accent(badge.domain);
                badge.icon.rectTransform.offsetMin = Vector2.one * 8;
                badge.icon.rectTransform.offsetMax = Vector2.one * -8;
                badge.rankLabel.transform.parent.gameObject.SetActive(false);
                badge.transform.Find("SPR_Background").GetComponent<Image>().color = new Color32(58, 37, 20, 255);
                var ring = badge.transform.Find("SPR_Frame").GetComponent<Image>();
                ring.color = new Color32(186, 146, 92, 255);
                badge.counter = new GMDomainCounter(row, badge.domain, badge.nameLabel, badge.givesLabel, false);
            }
            badge.counter.Refresh();
        }
    }

    public static void SetAll(GMDomainRank[] list, Dictionary<Domain, int> ranks)
    {
        if (list == null) return;
        foreach (var r in list)
        {
            if (!r) continue;
            int index = System.Array.IndexOf(BuildData.Domains, r.domain);
            if (r.gameObject.activeSelf != (index >= 0)) r.gameObject.SetActive(index >= 0);
            if (index < 0) continue;
            int v = 0;
            if (ranks != null) ranks.TryGetValue(r.domain, out v);
            r.Set(v);
        }
    }
}

/// Shared map and Build Sheet scale. The fill follows today's points. Each notch follows its earned bonus.
internal sealed class GMDomainCounter
{
    readonly Domain domain;
    readonly TMP_Text title, bonuses;
    readonly bool sheet;
    readonly RectTransform fill;
    readonly Image[] notches = new Image[3];
    readonly Color accent;
    int lastPoints = -1, lastEarned = -1;

    internal static RectTransform IronBar(RectTransform row, Domain domain, float x, float y, float width, int points,
        int maximum = 9)
    {
        var rail = GMMenuStyle.Node(row, "Point scale", x, y, width, 11);
        GMDomainLedger.Paint(rail, GMMenuStyle.Track);
        var fill = GMDomainLedger.Rect(rail, "Current points", right: Mathf.Clamp01((float)points / maximum));
        GMDomainLedger.Paint(fill, GMMenuStyle.DomainInk(domain));
        for (int threshold = 3; threshold <= maximum; threshold += 3)
        {
            var notch = GMMenuStyle.Node(row, "Notch " + threshold, x + width * threshold / maximum - 4, y - 4, 8, 19);
            GMDomainLedger.Paint(notch, GMMenuStyle.IronTrim);
        }
        return fill;
    }

    public GMDomainCounter(RectTransform row, Domain domain, TMP_Text title, TMP_Text bonuses, bool sheet)
    {
        this.domain = domain; this.title = title; this.bonuses = bonuses; this.sheet = sheet;
        accent = GMDomainLedger.Accent(domain);
        float width = row.sizeDelta.x;
        GMBuildSheet.TL(title.rectTransform, sheet ? 60 : 67, 0, 186, sheet ? 45 : 62);
        title.enableAutoSizing = false; title.fontSize = sheet ? 46 : 50; title.color = accent;
        title.alignment = TextAlignmentOptions.MidlineLeft;
        title.textWrappingMode = TextWrappingModes.NoWrap;
        GMBuildSheet.TL(bonuses.rectTransform, 2, sheet ? 50 : 67, width - 4, sheet ? 37 : 108);
        bonuses.font = title.font;
        bonuses.fontSize = sheet ? 42 : 46; bonuses.lineSpacing = -4;
        bonuses.enableAutoSizing = sheet;
        if (sheet)
        {
            // Keep the 14 px type at 720p and fit long pending lines into the inset column.
            bonuses.fontSizeMin = bonuses.fontSizeMax = 42;
            bonuses.characterWidthAdjustment = 14;
        }
        if (bonuses.font) bonuses.fontSharedMaterial = bonuses.font.material;
        bonuses.color = GMUIStyle.Parchment;
        bonuses.alignment = sheet ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.TopLeft;
        bonuses.textWrappingMode = sheet ? TextWrappingModes.NoWrap : TextWrappingModes.Normal;

        float start = sheet ? 276 : 254;
        float length = width - start - (sheet ? 40 : 28);
        var rail = GMDomainLedger.Rect(row, "Point scale");
        GMBuildSheet.TL(rail, start, sheet ? 36 : 43, length, sheet ? 8 : 12);
        GMDomainLedger.Paint(rail, new Color32(87, 58, 32, 255));
        fill = GMDomainLedger.Rect(rail, "Current points");
        GMDomainLedger.Paint(fill, accent);
        for (int i = 0; i < 3; i++)
        {
            int rank = (i + 1) * 3;
            float x = start + length * rank / 9f;
            var markLabel = GMDomainLedger.Rect(row, "Threshold " + rank);
            GMBuildSheet.TL(markLabel, x - 32, sheet ? 0 : -8, 64, sheet ? 27 : 48);
            var tint = sheet ? new Color32(182, 158, 127, 255) : new Color32(222, 194, 154, 255);
            GMDomainLedger.Label(markLabel, title.font, sheet ? 32 : 42, tint, i == 2 ? "9+" : rank.ToString())
                .alignment = sheet ? TextAlignmentOptions.Midline : TextAlignmentOptions.Center;
            var socket = GMDomainLedger.Rect(row, "Notch " + rank);
            GMBuildSheet.TL(socket, x - 10, sheet ? 34 : 36, 20, sheet ? 12 : 26);
            GMDomainLedger.Paint(socket, new Color32(164, 127, 78, 255));
            notches[i] = GMDomainLedger.Paint(GMDomainLedger.Rect(socket, "Mark", .16f, .1f, .84f, .9f), accent);
        }
    }

    public void Refresh()
    {
        int points = GMDomainLedger.Points(domain);
        int earned = GMDomainLedger.On(domain, 9) ? 9 : GMDomainLedger.On(domain, 6) ? 6 : GMDomainLedger.On(domain, 3) ? 3 : 0;
        if (points == lastPoints && earned == lastEarned) return;
        lastPoints = points; lastEarned = earned;
        title.text = domain + " " + points;
        fill.anchorMax = new Vector2(Mathf.Clamp01(points / 9f), 1);
        Color litMark = accent;
        string litName = ColorUtility.ToHtmlStringRGB(accent);
        var names = new List<string>(3);
        for (int i = 0; i < 3; i++)
        {
            int rank = (i + 1) * 3;
            bool on = earned >= rank;
            notches[i].color = on ? litMark : new Color32(42, 26, 16, 255);
            string name = BuildData.Dominion(domain, rank)?.name;
            if (string.IsNullOrEmpty(name)) continue;
            if (!sheet)
            {
                if (on) names.Add($"<nobr>{name}</nobr>");
                continue;
            }
            string color = on ? litName : "B89C79";
            if (rank == earned + 3) name = (earned == 0 ? "Next: " : "") + name + " at " + rank;
            names.Add($"<color=#{color}>{name}</color>");
        }
        bonuses.text = string.Join(", ", names);
    }
}
