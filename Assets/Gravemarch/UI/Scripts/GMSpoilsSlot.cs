using UnityEngine;
using UnityEngine.EventSystems;

/// Gravemarch UI (round 21): the pointer over a Spoils card compares it with the piece worn in that slot.
public class GMSpoilsSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public GMSpoils owner;
    public int index;
    public void OnPointerEnter(PointerEventData e) { if (owner) owner.Hover(index, true); }
    public void OnPointerExit(PointerEventData e) { if (owner) owner.Hover(index, false); }
    public void OnSelect(BaseEventData e) { if (owner) owner.Hover(index, true); }
    public void OnDeselect(BaseEventData e) { if (owner) owner.Hover(index, false); }
}
