using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Gravemarch UI: one slot of the battle skill bar (icon, key, cooldown sweep, level, rune sockets).
public class GMSkillSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    /// The skill shown now (null when the slot is empty); the hover panel reads its numbers.
    public SkillView Current { get; private set; }

    /// Round 17: while paused or levelling up, the mouse on a socket shows the skill's numbers above it.
    /// No panel while fighting: the mouse aims there.
    public void OnPointerEnter(PointerEventData e)
    {
        if (Current == null || GMSkillTip.Instance == null) return;
        if (GameState.Flow != FlowState.LevelUp) return;
        Gravemarch.Core.GMAudioHover.Hover();
        GMSkillTip.Instance.Show(Current, (RectTransform)transform);
        SetHighlight(true);
        GMBuildSheet.LightTile(Current.id, true);
    }

    public void OnPointerExit(PointerEventData e)
    {
        if (GMSkillTip.Instance != null) GMSkillTip.Instance.Hide();
        SetHighlight(false);
        if (Current != null) GMBuildSheet.LightTile(Current.id, false);
    }

    /// Round 17c: lit while its tile on the Build Sheet is hovered (and while the socket itself is hovered).
    bool highlighted;
    internal void ClearMenuHighlight()
    {
        flashAt = -9f;
        SetHighlight(false);
    }

    public void SetHighlight(bool on)
    {
        highlighted = on;
        transform.localScale = Vector3.one * (on ? 1.14f : 1f);
        if (fireFlash) { var c = fireFlash.color; c.a = on ? 0.55f : 0f; fireFlash.color = c; fireFlash.rectTransform.localScale = Vector3.one * (on ? 1.15f : 1f); }
    }

    public Image icon;
    public Image cooldown;          // radial filled dark sweep over the icon
    public Image domainGem;         // small mark tinted with the Domain colour
    public Image evolvedGlow;
    public Image cooldownBar;       // fills left to right as the ability comes back; full and gold when it is about to fire
    public Image backdrop;          // slot background, tinted with a dark shade of the Domain colour
    public TMP_Text keyLabel, levelLabel;
    public Image[] runeSockets = new Image[0];
    public Image[] levelPips = new Image[0];   // one small diamond per level
    public Image fireFlash;                    // flares for a moment when the ability fires
    float lastCd, flashAt = -9f;
    public CanvasGroup group;

    /// since = seconds after the ability fired: a quick flare that fades over 0.35 s (the harness calls this directly).
    public void SetFlash(float since)
    {
        if (!fireFlash) return;
        float k = Mathf.Clamp01(since / 0.35f);
        var c = fireFlash.color; c.a = (1f - k) * 0.9f; fireFlash.color = c;
        fireFlash.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.5f, k);
    }

    public void Set(SkillView s, string fallbackKey, bool showKeys = true)
    {
        bool has = s != null && !string.IsNullOrEmpty(s.id);
        Current = has ? s : null;
        bool neutral = has && Gravemarch.Core.BuildData.Skill(s.id)?.noDomain == true;
        // an ability has just fired when its cooldown jumps back up
        float cdNow = has ? Mathf.Clamp01(s.cooldown01) : 0f;
        if (has && cdNow > lastCd + 0.25f && Application.isPlaying) flashAt = Time.unscaledTime;
        lastCd = cdNow;
        if (fireFlash && !highlighted) SetFlash(Application.isPlaying ? Time.unscaledTime - flashAt : 9f);
        for (int p = 0; p < levelPips.Length; p++)
        {
            if (!levelPips[p]) continue;
            levelPips[p].enabled = has;
            levelPips[p].color = has && p < s.level ? (s.evolved ? new Color32(0xFF, 0x8A, 0x2E, 255) : GMUIStyle.Gold) : new Color(0.03f, 0.02f, 0.06f, 0.85f);
        }
        // the key comes only from Core's SkillView.key; an empty slot shows no key at all
        if (keyLabel)
        {
            bool showKey = showKeys && has && !string.IsNullOrEmpty(s.key);
            keyLabel.text = showKey ? s.key : "";
            var plate = keyLabel.transform.parent.gameObject;
            if (plate != gameObject && plate.activeSelf != showKey) plate.SetActive(showKey);
        }
        if (icon)
        {
            icon.enabled = has;
            if (has)
            {
                bool own = s.icon != null;
                icon.sprite = own ? s.icon : GMUIStyle.DomainIcon(s.domain);
                icon.color = own ? Color.white : GMUIStyle.DomainColor(s.domain);
            }
        }
        if (cooldown) { cooldown.enabled = has && s.cooldown01 > 0.01f; if (has) cooldown.fillAmount = Mathf.Clamp01(s.cooldown01); }
        if (cooldownBar) { cooldownBar.enabled = has; if (has) { float r = 1f - Mathf.Clamp01(s.cooldown01); cooldownBar.fillAmount = r; cooldownBar.color = r >= 0.999f ? GMUIStyle.Gold : new Color32(0x9A, 0x8C, 0xC8, 255); } }
        if (domainGem) { domainGem.enabled = has && !neutral; if (domainGem.enabled) domainGem.color = GMUIStyle.DomainColor(s.domain); }
        if (evolvedGlow) evolvedGlow.enabled = has && s.evolved;
        if (backdrop)
        {
            var dc = neutral ? GMUIStyle.NeutralAccent : has ? GMUIStyle.DomainColor(s.domain) : new Color(0.25f, 0.2f, 0.22f);
            backdrop.color = new Color(dc.r * 0.42f, dc.g * 0.42f, dc.b * 0.42f, 1f);
        }
        if (levelLabel) levelLabel.text = has ? (s.evolved ? "MAX" : "Lv " + s.level) : "";
        int runes = has && s.runes != null ? s.runes.Count : 0;
        for (int i = 0; i < runeSockets.Length; i++)
        {
            if (!runeSockets[i]) continue;
            runeSockets[i].enabled = has;
            runeSockets[i].color = i < runes ? GMUIStyle.Gold : new Color(0.08f, 0.06f, 0.07f, 0.9f);
        }
        if (group) group.alpha = has ? 1f : 0.6f;
    }
}
