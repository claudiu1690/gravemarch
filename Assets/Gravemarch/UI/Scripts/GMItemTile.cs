using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Stash or worn slot with rarity on its edge and a parchment Domain glyph.
public class GMItemTile : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
{
    public bool round;
    public int slot = -1;                      // a socket's slot (for the empty look)
    public Image back, icon, frame, rim, selected, domainMark, newDot;
    public Image glow, crown, smallBack;
    public Sprite mediumFrame;
    public TMP_Text slotLabel;
    public Sprite[] frames = new Sprite[3];
    public float[] mults = new float[3];
    public Action<GMItemTile> onClick, onEnter, onExit;
    public float renderInset, iconInset;   // round 21: a render fills more of the tile than a flat icon

    public GMGearItem Item { get; private set; }
    public int Index;

    static Color C(int rgb, float a = 1f) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a); }

    public void Set(GMGearItem g, bool isSelected)
    {
        Item = g;
        bool has = g != null;
        var tint = has ? GMGear.RarityColor(g.rarity) : C(0x745C40);
        if (back) back.color = C(0x2A1A0C);
        if (glow) { glow.enabled = has && g.rarity >= 2; glow.color = new Color(tint.r, tint.g, tint.b, .32f); }
        if (crown) crown.enabled = has && g.rarity == 3;
        if (smallBack) smallBack.enabled = !has || GMGear.FrameShape(g.rarity) == 0;
        if (icon)
        {
            var render = has ? GMGear.Render(g) : null;
            icon.sprite = render != null ? render : has ? GMGear.Icon(g) : GMGear.SlotIcons[Mathf.Clamp(slot, 0, 5)];
            icon.enabled = icon.sprite != null && (has || slot >= 0);
            icon.color = render != null ? Color.white : has ? (g.icon != null ? Color.white : GMUIStyle.Parchment) : C(0x8A7558, 0.45f);
            icon.preserveAspect = true;
            if (renderInset > 0f) icon.rectTransform.offsetMin = icon.rectTransform.offsetMax = Vector2.zero;
            if (render != null && renderInset > 0f) { icon.rectTransform.offsetMin = new Vector2(renderInset, renderInset); icon.rectTransform.offsetMax = new Vector2(-renderInset, -renderInset); }
            else if (renderInset > 0f) { float k = iconInset; icon.rectTransform.offsetMin = new Vector2(k, k); icon.rectTransform.offsetMax = new Vector2(-k, -k); }
        }
        if (frame && !round)
        {
            int shape = has ? GMGear.FrameShape(g.rarity) : 0;
            frame.sprite = frames[shape]; frame.pixelsPerUnitMultiplier = mults[shape];
            frame.color = tint;
        }
        if (rim) rim.color = tint;
        if (domainMark) { domainMark.gameObject.SetActive(has && g.hasDomain); if (has && g.hasDomain) { domainMark.sprite = GMUIStyle.DomainIcon(g.domain); domainMark.color = GMUIStyle.Parchment; } }
        if (newDot) newDot.gameObject.SetActive(has && g.isNew);
        if (selected) selected.gameObject.SetActive(isSelected);
        if (slotLabel && slot >= 0) slotLabel.text = GMGear.SlotName(slot);
    }

    public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) onClick?.Invoke(this); }
    public void OnSubmit(BaseEventData e) { onClick?.Invoke(this); }
    public void OnPointerEnter(PointerEventData e) { onEnter?.Invoke(this); }
    public void OnPointerExit(PointerEventData e) { onExit?.Invoke(this); }
    public void OnSelect(BaseEventData e) { onEnter?.Invoke(this); }
    public void OnDeselect(BaseEventData e) { onExit?.Invoke(this); }
}
