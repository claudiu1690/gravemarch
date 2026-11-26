using Gravemarch.Core;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI: one Domain with its icon, name and rank.
public class GMDomainRank : MonoBehaviour
{
    public Domain domain;
    int shownPoints = -1, shownMilestones = -1;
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
            int points = GMDomainLedger.Points(badge.domain);
            int milestones = GMDomainLedger.On(badge.domain, 9) ? 9 : GMDomainLedger.On(badge.domain, 6) ? 6 : GMDomainLedger.On(badge.domain, 3) ? 3 : 0;
            if (badge.shownPoints == points && badge.shownMilestones == milestones) continue;
            badge.shownPoints = points; badge.shownMilestones = milestones;
            row.anchoredPosition = new Vector2(row.anchoredPosition.x, -62f - 183f * index);
            row.sizeDelta = new Vector2(row.sizeDelta.x, 165f);
            badge.Set(points);
            badge.nameLabel.text = badge.domain + " · " + points;
            if (badge.group) badge.group.alpha = 1f;
            badge.nameLabel.color = GMDomainLedger.Accent(badge.domain);
            badge.givesLabel.text = GMDomainLedger.Marks(badge.domain) + "\nView bonuses";
            badge.givesLabel.rectTransform.sizeDelta = new Vector2(390f, 100f);
            GMDomainLedger.Wire(row, badge.givesLabel, badge.domain);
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
