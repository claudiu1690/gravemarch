using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gravemarch.Core
{
    // Screen scripts replace onClick listeners when cards and province tags are rebound.
    public sealed class GMAudioButton : GMAudioHover, IPointerUpHandler, IPointerClickHandler, ISubmitHandler
    {
        public static void Bind(Transform root)
        {
            var controls = root.GetComponentsInChildren<MonoBehaviour>(true);
            foreach (var c in controls)
            {
                if (!(c is Button || c is Toggle || c is Slider || c is Scrollbar ||
                      c is TMPro.TMP_InputField || c is GMItemTile)) continue;
                if (!c.TryGetComponent<GMAudioButton>(out _)) c.gameObject.AddComponent<GMAudioButton>();
            }
            foreach (var c in controls)
            {
                if (!(c is GMHoldButton || c is GMHoverTip || c is GMSkillTile || c is GMSpoilsSlot)) continue;
                if (!c.TryGetComponent<GMAudioHover>(out _)) c.gameObject.AddComponent<GMAudioHover>();
            }
        }

        // Unity dispatches pointer-up before click. A button action can disable itself or
        // close the screen before this component receives the same click.
        int releasedFrame = -1;
        bool enabledAtRelease;
        public void OnPointerUp(PointerEventData data)
        {
            releasedFrame = Time.frameCount;
            enabledAtRelease = Available;
        }

        public static void Click() => GMAudio.Play("click");
        public void OnPointerClick(PointerEventData data)
        {
            bool available = releasedFrame == Time.frameCount ? enabledAtRelease : Available;
            if (data.button == PointerEventData.InputButton.Left && available &&
                !(MapPan.SwallowClick && GetComponentInParent<GMProvinceTag>())) Click();
        }
        public void OnSubmit(BaseEventData data) { if (Available) Click(); }
    }
}
