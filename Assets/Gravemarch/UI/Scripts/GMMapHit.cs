using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class GMMapHit : Button
{
    internal GMConquestUI owner;
    internal Image menuRim, menuIcon, menuWash, menuBloom;
    internal TMP_Text menuLabel;
    internal bool primary;
    bool picked, pointerLit;

    internal void SetPicked(bool value)
    {
        picked = value;
        PaintMenu(currentSelectionState);
    }

    internal void SetPointer(bool value)
    {
        pointerLit = value;
        PaintMenu(currentSelectionState);
    }
    internal Func<MapTip> tip;
    internal Action action;
    internal string id, province;
    internal Domain? domain;
    internal GameObject focusRing;
    internal int group;
    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        base.DoStateTransition(state, instant);
        PaintMenu(state);
    }

    void PaintMenu(SelectionState state)
    {
        if (!menuRim) return;
        menuRim.color = state switch
        {
            SelectionState.Disabled => GMMenuStyle.Disabled,
            SelectionState.Pressed => GMMenuStyle.Bronze,
            SelectionState.Highlighted or SelectionState.Selected => GMMenuStyle.Gold,
            _ => primary || picked || pointerLit ? GMMenuStyle.Gold : GMMenuStyle.PlateTrim
        };
        if (menuLabel) menuLabel.color = state == SelectionState.Disabled
            ? GMMenuStyle.WithAlpha(GMMenuStyle.Muted, .6f) : GMMenuStyle.Parchment;
        if (menuIcon) menuIcon.color = state == SelectionState.Disabled
            ? GMMenuStyle.WithAlpha(GMMenuStyle.Muted, .6f)
            : state == SelectionState.Normal && !primary && !picked && !pointerLit ? GMMenuStyle.Bronze : GMMenuStyle.Gold;
        float strength = !interactable ? 0 : picked ? 1f : primary ? .5f : 0;
        if (menuWash)
        {
            menuWash.enabled = menuBloom.enabled = strength > 0;
            menuWash.color = GMMenuStyle.WithAlpha(GMMenuStyle.Ember, .22f * strength);
            menuBloom.color = GMMenuStyle.WithAlpha(GMMenuStyle.Ember, .10f * strength);
        }
    }
    public override void OnPointerEnter(PointerEventData e)
    {
        base.OnPointerEnter(e);
        // Unity also sends enter to ancestors of a nested hit. Only the deepest target owns the tip.
        var leaf = e.pointerCurrentRaycast.gameObject;
        if (!leaf || leaf.GetComponentInParent<GMMapHit>() == this) owner.Enter(this, false);
    }
    public override void OnPointerExit(PointerEventData e) { base.OnPointerExit(e); owner.Leave(this); }
    public override void OnSelect(BaseEventData e)
    {
        base.OnSelect(e);
        if (focusRing) focusRing.SetActive(true);
        owner.Enter(this, true);
    }
    public override void OnDeselect(BaseEventData e)
    {
        base.OnDeselect(e);
        if (focusRing) focusRing.SetActive(false);
        owner.Leave(this);
    }
    public override void OnMove(AxisEventData e) { owner.Move(this, e.moveVector); e.Use(); }
    public override void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Right) owner.Alternate(this);
        if (e.button == PointerEventData.InputButton.Left && !Gravemarch.Core.MapPan.SwallowClick) base.OnPointerClick(e);
    }
}
