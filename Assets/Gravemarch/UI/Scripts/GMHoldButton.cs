using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Gravemarch UI (round 19): a button that acts only when held (Salvage): the fill runs while the pointer is down.
public class GMHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public Image fill;
    public float seconds = 0.8f;
    public Action onHeld;
    public bool interactable = true;
    float t; bool down;

    public void OnPointerDown(PointerEventData e) { if (interactable && e.button == PointerEventData.InputButton.Left) { down = true; t = 0f; } }
    public void OnPointerUp(PointerEventData e) { down = false; t = 0f; SetFill(0f); }
    public void OnPointerExit(PointerEventData e) { down = false; t = 0f; SetFill(0f); }

    void Update()
    {
        if (!down) return;
        t += Time.unscaledDeltaTime;
        SetFill(t / seconds);
        if (t >= seconds) { down = false; SetFill(0f); Gravemarch.Core.GMAudioButton.Click(); onHeld?.Invoke(); }
    }

    public void SetFill(float k) { if (fill) fill.fillAmount = Mathf.Clamp01(k); }
}
