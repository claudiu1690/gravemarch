using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gravemarch.Core
{
    [DisallowMultipleComponent]
    public class GMAudioHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        Selectable selectable;
        GMHoldButton hold;
        bool inside;

        protected virtual void Awake()
        {
            selectable = GetComponent<Selectable>();
            hold = GetComponent<GMHoldButton>();
        }

        protected bool Available => (!selectable || selectable.IsInteractable()) && (!hold || hold.interactable);

        public static void Hover() => GMAudio.Play("hover");
        public void OnPointerEnter(PointerEventData data)
        {
            if (inside) return;
            inside = true;
            if (Available) Hover();
        }

        public void OnPointerExit(PointerEventData data) => inside = false;
        void OnDisable() => inside = false;
    }
}
