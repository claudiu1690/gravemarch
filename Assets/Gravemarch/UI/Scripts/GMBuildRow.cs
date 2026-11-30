using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI: one owned skill on the pause sheet: icon, name, runes, and (round 17) every number on one line,
/// "Damage 65,   How often Every 3rd swing,   Reach 4 m", read from the numbers Core computes (GMSkillStats).
public class GMBuildRow : MonoBehaviour
{
    public Image icon, plate;
    public TMP_Text keyLabel, nameLabel, levelLabel, runesLabel, statsLabel;

    public void Set(SkillView s, string fallbackKey)
    {
        bool has = s != null && !string.IsNullOrEmpty(s.id);
        gameObject.SetActive(has);
        if (!has) return;
        var dc = GMUIStyle.DomainColor(s.domain);
        if (plate) plate.color = new Color(dc.r * 0.42f, dc.g * 0.42f, dc.b * 0.42f, 1f);
        if (icon)
        {
            bool own = s.icon != null;
            icon.sprite = own ? s.icon : GMUIStyle.DomainIcon(s.domain);
            icon.color = own ? Color.white : dc;
        }
        if (keyLabel) keyLabel.text = "";   // skills fire on their own: no key to show
        if (nameLabel) { nameLabel.text = s.name + (s.evolved ? "  <size=70%><color=#F2C25A>Evolved</color></size>" : ""); nameLabel.color = Color.Lerp(dc, Color.white, 0.25f); }
        if (levelLabel) levelLabel.text = s.evolved ? "Evolved" : "Level " + s.level;
        if (statsLabel)
        {
            var rows = GMSkillStats.For(s);
            statsLabel.text = rows.Count > 0 ? GMSkillStats.OneLine(rows) : (string.IsNullOrEmpty(s.effect) ? "" : s.effect);
        }
        if (runesLabel)
        {
            int n = s.runes != null ? s.runes.Count : 0;
            runesLabel.text = n == 0 ? "No modifiers yet" : (n == 1 ? "Modifier: " : "Modifiers: ") + string.Join(", ", s.runes);
            runesLabel.color = n == 0 ? GMUIStyle.Dim : GMUIStyle.Gold;
        }
    }
}
