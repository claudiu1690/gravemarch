using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI: one Domain with its icon, name and rank.
public class GMDomainRank : MonoBehaviour
{
    public Domain domain;
    public Image icon;
    public TMP_Text rankLabel, nameLabel;
    public TMP_Text givesLabel;          // what the player's points in this Domain give right now (GameState.DomainStats)
    public TMP_Text milestoneLabel;      // "next at 3": Domain milestones are at ranks 3 and 6
    public CanvasGroup group;

    public void Set(int rank)
    {
        var c = GMUIStyle.DomainColor(domain);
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
        if (milestoneLabel) milestoneLabel.text = rank < 3 ? "next at 3" : rank < 6 ? "next at 6" : "complete";
        if (group) group.alpha = rank > 0 ? 1f : 0.55f;
    }

    public static void SetAll(GMDomainRank[] list, Dictionary<Domain, int> ranks)
    {
        if (list == null) return;
        foreach (var r in list)
        {
            if (!r) continue;
            int v = 0;
            if (ranks != null) ranks.TryGetValue(r.domain, out v);
            r.Set(v);
        }
    }
}
