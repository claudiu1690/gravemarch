using System.Collections.Generic;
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
    public Image[] levelPips = new Image[0];   // authored diamond row
    GMSkillPipRow upgradePips;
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
        upgradePips ??= new GMSkillPipRow(levelPips);
        int pipCount = upgradePips.SetCount(has ? s.upgradeCount : 0);
        if (pipCount > 0)
        {
            Color filled = GMSkillPipRow.Filled(s.evolved, GMUIStyle.Gold);
            for (int p = 0; p < pipCount; p++) upgradePips[p].color = filled;
        }
        // 2026-12-11 owner cleanup: legacy slots can still have a serialized key plate.
        if (keyLabel)
        {
            keyLabel.text = "";
            var plate = keyLabel.transform.parent.gameObject;
            if (plate != gameObject && plate.activeSelf) plate.SetActive(false);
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

/// Reuses the authored diamond images and adds copies as upgrades are earned.
internal sealed class GMSkillPipRow
{
    readonly List<Image> images = new();
    readonly RectTransform parent;
    readonly Vector2 start;
    readonly Vector3 scale;
    readonly float anchorX, size, preferredStep, minStep;
    readonly bool centered;
    int visible = -1;
    float lastWidth = -1f;

    internal GMSkillPipRow(Image[] authored, bool centered = false)
    {
        foreach (var image in authored) if (image) images.Add(image);
        if (images.Count == 0) return;
        var first = images[0].rectTransform;
        var last = images[images.Count - 1].rectTransform;
        parent = (RectTransform)first.parent;
        start = first.anchoredPosition;
        scale = first.localScale;
        size = first.rect.width * scale.x;
        anchorX = first.anchorMin.x;
        float authoredStep = images.Count > 1 ? (last.anchoredPosition.x - start.x) / (images.Count - 1) : size;
        // The HUD diamond and its underlay have transparent margins, so their rects can overlap.
        minStep = size * .625f;
        preferredStep = Mathf.Max(minStep, authoredStep - size * .15f);
        this.centered = centered || anchorX == .5f;
    }

    internal Image this[int index] => images[index];
    internal float BottomFromFirstCenter { get; private set; }

    internal int SetCount(int count)
    {
        if (images.Count == 0) return 0;
        float parentWidth = parent.rect.width;
        float left = centered ? -parentWidth * anchorX : start.x - size / 2f;
        float width = parentWidth * (1f - anchorX) - left;
        if (count == visible && width == lastWidth) return count;
        visible = count;
        lastWidth = width;
        while (images.Count < count)
            images.Add(Object.Instantiate(images[0], parent, false));

        var layout = new GMSkillPipLayout(count, width, size, preferredStep, minStep);
        BottomFromFirstCenter = count > 0 ? layout.CenterYOffset(count - 1) + layout.Size / 2f : 0f;
        for (int i = 0; i < images.Count; i++)
        {
            var image = images[i];
            image.gameObject.SetActive(i < count);
            if (i >= count) continue;
            var rt = image.rectTransform;
            rt.anchoredPosition = new Vector2(left + layout.CenterX(i, centered), start.y - layout.CenterYOffset(i));
            rt.localScale = scale * layout.Scale;
        }
        return count;
    }

    internal static Color Filled(bool evolved, Color gold) => evolved ? new Color32(0xFF, 0x8A, 0x2E, 255) : gold;
}

internal readonly struct GMSkillPipLayout
{
    const float MinScale = .7f, RowGap = 2f;
    readonly int count, columns;
    readonly float width, step;
    internal readonly float Size, Scale;

    internal GMSkillPipLayout(int count, float width, float size, float preferredStep, float minStep)
    {
        this.count = count;
        this.width = width;
        int gaps = Mathf.Max(0, count - 1);
        step = gaps > 0 ? Mathf.Clamp((width - size) / gaps, minStep, preferredStep) : preferredStep;
        Scale = Mathf.Clamp(width / (size + gaps * step), MinScale, 1f);
        Size = size * Scale;
        step *= Scale;
        columns = Mathf.Max(1, count);
        if (count > 1 && Size + gaps * step > width + .001f)
        {
            int capacity = Mathf.Max(1, 1 + Mathf.FloorToInt((width - Size + .001f) / step));
            int rows = (count + capacity - 1) / capacity;
            columns = Mathf.Max(1, (count + rows - 1) / rows);
            if (columns > 1) step = Mathf.Min(preferredStep * Scale, (width - Size) / (columns - 1));
        }
    }

    internal float CenterX(int index, bool centered = true)
    {
        int rowStart = index / columns * columns;
        int inRow = Mathf.Min(columns, count - rowStart);
        float rowWidth = Size + (inRow - 1) * step;
        float span = centered ? width : Size + (Mathf.Min(count, columns) - 1) * step;
        return (span - rowWidth + Size) / 2f + (index - rowStart) * step;
    }

    internal float CenterYOffset(int index) => index / columns * (Size + RowGap);
}
