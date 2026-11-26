using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gravemarch.Core
{
    // Bind inactive controls as well. Their screen scripts can replace onClick listeners
    // when cards, province tags and opening hands are rebound.
    [DisallowMultipleComponent]
    public sealed class GMAudioButton : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, ISubmitHandler
    {
        Selectable control;
        bool card;
        public static void Bind(Transform root)
        {
            foreach (var control in root.GetComponentsInChildren<Selectable>(true))
            {
                if (!(control is Button || control is Toggle)) continue;
                if (!control.TryGetComponent<GMAudioButton>(out _)) control.gameObject.AddComponent<GMAudioButton>();
            }
        }
        void Awake() { control = GetComponent<Selectable>(); card = GetComponentInParent<GMCard>(true) != null; }
        public void OnPointerEnter(PointerEventData data) { if (control.IsInteractable()) GMAudio.Play("hover"); }
        public void OnPointerClick(PointerEventData data) { if (data.button == PointerEventData.InputButton.Left) Click(); }
        public void OnSubmit(BaseEventData data) => Click();
        void Click() { if (!card && control.IsInteractable()) GMAudio.Play("click"); }
    }
}
