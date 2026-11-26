using UnityEngine;
using UnityEngine.EventSystems;

/// Gravemarch UI (round 17c): a hover text for anything on the Build Sheet that is not a skill tile.
public class GMHoverTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public string title = "", body = "";
    public Color accent = Color.white;
    public void OnPointerEnter(PointerEventData e) { Show(); }
    public void OnPointerExit(PointerEventData e) { if (GMSkillTip.Instance) GMSkillTip.Instance.Hide(); }
    public void OnSelect(BaseEventData e) { Show(); }
    public void OnDeselect(BaseEventData e) { if (GMSkillTip.Instance) GMSkillTip.Instance.Hide(); }
    public void Show()
    {
        var tip = GMSkillTip.Instance;
        if (tip == null) return;
        string t = title ?? "", b = body ?? "";
        if (t.Length > 0 || b.Length > 0) tip.ShowText(t, b, accent, (RectTransform)transform);
    }
}
