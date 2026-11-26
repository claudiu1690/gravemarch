using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI: one starting skill in the picker on the map: icon, name and one line on what it does.
public class GMHandOption : MonoBehaviour
{
    public Button button;
    public Image icon, plate, frame, tick;
    public TMP_Text nameLabel, descLabel;
    [System.NonSerialized] public GMMapScreen screen;
    [System.NonSerialized] public string id;

    // SkillView has no description yet. When Core adds a string field called "effect" (or "description"), it shows here
    // with no further UI change; until then the line names the Domain.
    static readonly FieldInfo EffectField = typeof(SkillView).GetField("effect") ?? typeof(SkillView).GetField("description");

    public static string Describe(SkillView s)
    {
        string t = EffectField != null ? EffectField.GetValue(s) as string : null;
        return string.IsNullOrEmpty(t) ? GMUIStyle.DomainName(s.domain) + " skill" : GMUIStyle.Plain(t);
    }

    public void Set(SkillView s, bool picked, GMMapScreen owner)
    {
        screen = owner;
        gameObject.SetActive(s != null);
        if (s == null) return;
        id = s.id;
        var dc = GMUIStyle.DomainColor(s.domain);
        if (icon)
        {
            bool own = s.icon != null;
            icon.sprite = own ? s.icon : GMUIStyle.DomainIcon(s.domain);
            icon.color = own ? Color.white : dc;
        }
        if (nameLabel) { nameLabel.text = s.name; nameLabel.color = dc; }
        if (descLabel) descLabel.text = Describe(s);
        if (plate) plate.color = picked ? new Color(dc.r * 0.42f, dc.g * 0.42f, dc.b * 0.42f, 1f) : new Color(0.055f, 0.04f, 0.125f, 0.85f);
        if (frame) frame.color = picked ? new Color32(0xFF, 0xD8, 0x6A, 255) : new Color32(0x5E, 0x54, 0x4A, 255);
        if (tick) tick.enabled = picked;
        if (button)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => { if (screen) screen.ToggleHand(id); });
        }
    }
}
