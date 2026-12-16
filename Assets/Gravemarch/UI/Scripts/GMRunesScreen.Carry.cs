using System.Collections.Generic;
using Gravemarch.Core;
using Gravemarch.FX;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static GMMenuStyle;

public sealed partial class GMRunesScreen
{
    // Runes panel polish (2026-12-09)
    Tile carry, flight, flightTarget;
    RectTransform handSpot;
    TMPro.TMP_Text pouchReturn;
    (Image upper, Image lower) pouchBracket;
    readonly List<RaycastResult> pointerHits = new();
    int heldFrom = -1, outsideClickFrame = -1;
    bool carryByFocus;
    Vector2 lastPointer, flightFrom;
    DomainRune flightRune;
    float flightStart, flightDuration;
    bool flightArcs;

    void ReadPointer()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;
        var position = mouse.position.ReadValue();
        if (held != null && carryByFocus && (lastPointer != position || mouse.leftButton.wasPressedThisFrame))
        {
            // Switching back to a stationary mouse should also recover the target under it.
            carryByFocus = false;
            Point(PointerTarget(position));
            focus = -1;
            Refresh();
        }
        lastPointer = position;
        if (held == null) return;
        if (mouse.rightButton.wasPressedThisFrame)
        {
            CancelHold();
            return;
        }
        if (!mouse.leftButton.wasReleasedThisFrame) return;
        int id = PointerTarget(position);
        if (IsSocket(id) || IsStone(id) || id == PouchTarget) return;
        outsideClickFrame = Time.frameCount;
        CancelHold();
    }

    int PointerTarget(Vector2 position)
    {
        if (!EventSystem.current) return -1;
        pointerHits.Clear();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, pointerHits);
        if (pointerHits.Count == 0) return -1;
        var target = pointerHits[0].gameObject.transform;
        foreach (var entry in hits)
            if (entry.Key != PouchTarget && target.IsChildOf(entry.Value.rect)) return entry.Key;
        return target.IsChildOf(hits[PouchTarget].rect) ? PouchTarget : -1;
    }

    void PickUp(int id, bool byFocus)
    {
        var rune = IsSocket(id) ? actual[id] : StoneAt(id);
        if (rune == null || !IsSocket(id) && RuneBook.Available(rune) == 0) return;
        FinishFlight();
        held = rune;
        heldFrom = id;
        carryByFocus = byFocus;
        recentSlot = -1;
        GMAudio.Play("pickup", boostDb: -6f);
        if (byFocus) SetFocus(PreferredSocket());
        else Refresh();
        PositionCarry();
    }

    void ClearHand()
    {
        held = null;
        heldFrom = -1;
        carryByFocus = false;
        if (carry != null) carry.rect.gameObject.SetActive(false);
    }

    void ResetCarry()
    {
        ClearHand();
        flightRune = null;
        flightTarget = null;
        outsideClickFrame = -1;
        if (flight != null) flight.rect.gameObject.SetActive(false);
        if (hitShield) hitShield.gameObject.SetActive(standalone);
    }

    void CancelHold()
    {
        if (held == null) return;
        var source = IsSocket(heldFrom) ? sockets[heldFrom] : pouch[heldFrom - FirstStone];
        StartFlight(held, carry.setting.position, source, .15f);
        ClearHand();
        hover = focus = recentSlot = pressedStone = holdA = -1;
        Refresh();
    }

    void ReturnToPouch()
    {
        if (!IsSocket(heldFrom)) { CancelHold(); return; }
        var rune = held;
        int source = heldFrom;
        if (!RuneBook.Unsocket(source)) return;
        StartFlight(rune, carry.setting.position, pouch[PouchIndex(rune)], .30f, arc: true);
        ClearHand();
        hover = focus = recentSlot = -1;
        effect = source == Hilt ? RuneBladeGlow.Change.RemoveHilt : RuneBladeGlow.Change.RemoveTip;
        effectAt = seatAt = Time.unscaledTime;
        effectTime = .3f;
        feedbackRune = null;
        Refresh();
    }

    void PlaceRune(DomainRune rune, int slot)
    {
        if (lookOnly || !RuneBook.CanEdit) return;
        if (slot == heldFrom) { CancelHold(); return; }
        var replaced = actual[slot];
        // Runes panel polish fix (2026-12-09)
        // Saving a socket rebuilds the road pause tab and clears its focus.
        bool restoreFocus = focus >= 0;
        if (replaced == rune || !RuneBook.Socket(rune, slot)) return;
        ClearHand();
        hover = -1;
        if (restoreFocus) focus = slot;
        recentSlot = restoreFocus ? -1 : slot;
        effect = slot == Hilt ? RuneBladeGlow.Change.SeatHilt : RuneBladeGlow.Change.SeatTip;
        effectSlot = slot;
        effectAt = Time.unscaledTime;
        seatAt = effectAt + .12f;
        effectTime = .4f;
        feedbackRune = rune;
        if (replaced != null)
            StartFlight(replaced, sockets[slot].setting.position, pouch[PouchIndex(replaced)], .30f, arc: true, delay: .12f);
        Refresh();
    }

    void PositionCarry()
    {
        if (held == null) return;
        var parent = (RectTransform)carry.setting.parent.parent;
        if (carryByFocus) carry.setting.position = handSpot.position;
        else if (Mouse.current is Mouse mouse && RectTransformUtility.ScreenPointToWorldPointInRectangle(parent,
            mouse.position.ReadValue(), canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out var world))
            carry.setting.position = world;
        else carry.setting.position = handSpot.position;
    }

    void StartFlight(DomainRune rune, Vector3 from, Tile target, float duration, bool arc = false, float delay = 0)
    {
        FinishFlight();
        flightRune = rune;
        flightFrom = ((RectTransform)flight.rect.parent).InverseTransformPoint(from);
        flightTarget = target;
        flightStart = Time.unscaledTime + delay;
        flightDuration = duration;
        flightArcs = arc;
        PaintJewel(flight, rune);
        flight.light.color = WithAlpha(RuneCatalogue.StoneInk(rune.Domain), .45f);
        flight.setting.localScale = Vector3.one * 1.25f;
        flight.setting.position = from;
        flight.rect.gameObject.SetActive(true);
    }

    void FinishFlight()
    {
        if (flightRune == null) return;
        if (flightArcs) flightTarget.arrival = Time.unscaledTime;
        flightRune = null;
        flightTarget = null;
        flight.rect.gameObject.SetActive(false);
        GMAudio.Play("click", boostDb: -14f);
        Refresh();
    }

    // Runes panel polish fix (2026-12-09)
    static string FitCaption(string occupant) => occupant == null ? "Fits here" : $"Swap: {occupant} back to the pouch";

    void RefreshTiles(int id)
    {
        var handInk = held == null ? Gold : RuneCatalogue.StoneInk(held.Domain);
        bool fromSocket = held != null && IsSocket(heldFrom);
        pouchReturn.gameObject.SetActive(fromSocket);
        PaintBrackets(pouchBracket.upper, pouchBracket.lower, fromSocket, id == PouchTarget ? Gold : handInk);
        hitShield.gameObject.SetActive(standalone || held != null);
        carry.rect.gameObject.SetActive(held != null);
        if (held != null)
        {
            PaintJewel(carry, held);
            carry.setting.localScale = Vector3.one * 1.25f;
            carry.light.color = WithAlpha(handInk, .82f);
        }

        bool empty = true;
        int packed = 0;
        for (int i = 0; i < pouch.Length; i++)
        {
            var rune = RuneBook.All[i];
            var tile = pouch[i];
            int stoneId = i + FirstStone;
            bool present = RuneBook.Available(rune) > 0;
            bool source = heldFrom == stoneId;
            bool hot = !lookOnly && held == null && id == stoneId;
            empty &= !present;
            tile.rect.gameObject.SetActive(present || source);
            if (present && !tile.present && flightTarget != tile) tile.arrival = Time.unscaledTime;
            tile.present = present;
            tile.group.alpha = held != null && !source ? .55f : 1;
            if (!standalone && (present || source))
            {
                tile.rect.anchoredPosition = namePlates ? new Vector2(packed % 4 * 192, -(packed / 4) * 88)
                    : new Vector2(20 + packed * 90, -16);
                packed++;
                if (tile.plateFrame) tile.plateFrame.color = hot || source ? Gold : IronTrim;
            }
            tile.setting.localScale = Vector3.one * (hot && !tile.plateFrame ? 1.12f : 1);
            tile.name.enabled = !source && flightTarget != tile;
            PaintJewel(tile, present && !source && flightTarget != tile ? rune : null);
            PaintBrackets(tile.upper, tile.lower, !tile.plateFrame && (hot || source), Gold);
        }
        int found = 0;
        if (!standalone)
        {
            foreach (var rune in RuneBook.All) if (RuneBook.Owns(rune.Id)) found++;
            bagCount.text = found == 0 ? "" : $"{found} of {RuneBook.All.Count} found";
            float ruleEnd = fromSocket ? 568 : found > 0 ? 688 : 796;
            pouchRule.sizeDelta = new Vector2(ruleEnd - 138, 1);
            tray.gameObject.SetActive(!empty);
            pouchSentence.gameObject.SetActive(empty);
            pouchSentence.text = found == 0 ? "No runes yet. Lords and elite battles carry them." : "Every rune you have is set.";
            float height = empty ? 56 : tray.rect.height;
            bagTarget.sizeDelta = new Vector2(760, height);
            pouchBracket.lower.rectTransform.anchoredPosition = new Vector2(760, 22 - height);
        }
        for (int i = 0; i < sockets.Length; i++)
        {
            var tile = sockets[i];
            var occupant = i == heldFrom ? null : actual[i];
            bool target = held != null && id == i;
            tile.setting.localScale = Vector3.one * (target ? 1.15f : 1);
            tile.jewel.anchoredPosition = Vector2.zero;
            tile.name.text = occupant?.ShortName ?? (standalone ? "Empty" : "");
            tile.name.color = occupant == null ? Muted : Parchment;
            tile.replacement.text = held != null ? FitCaption(occupant?.ShortName) : standalone ? "" :
                occupant != null ? SocketEffect(occupant) : found == 0 ? "" :
                lookOnly ? "Set a rune here on the map." : "Pick a rune from the pouch.";
            if (!standalone) tile.replacement.color = occupant == null && held == null ? Muted : Parchment;
            if (standalone) PaintJewel(tile, flightTarget == tile ? null : occupant);
            else PaintSocket(tile, flightTarget == tile ? null : occupant);
            PaintBrackets(tile.upper, tile.lower, held != null || !lookOnly && id == i && recentSlot < 0,
                target || held == null ? Gold : handInk);
        }
        notice.text = standalone && lookOnly ? "You can change runes on the map." :
            empty && actual[Hilt] == null && actual[Tip] == null ? "No runes yet. Lords and elite battles carry them." : "";
        if (!standalone) notice.text = found == 0 ? "" : lookOnly ? "You can change runes on the map." : "Pick a rune, then pick a socket.";
        if (hits.TryGetValue(Back, out var back)) back.rect.GetComponent<GMMenuButton>().SetFocusHighlight(focus == Back);
    }

    // The full effect, including class-specific bonuses, stays in the detail pane.
    static string SocketEffect(DomainRune rune) => rune.Id switch
    {
        RuneHooks.StillWinter => "Stand still to spread frost and Chill nearby foes.",
        RuneHooks.BreakingIce => "Roll to Chill foes. Frozen foes shatter for triple damage.",
        RuneHooks.FirstBlow => "Your first hit Curses each foe for 6 seconds.",
        RuneHooks.BlackDraught => "Drink a flask to Curse foes with your hits for 6 seconds.",
        RuneHooks.RedPact => "Your Sigil costs a quarter of your full life and has no cooldown.",
        RuneHooks.OpenWound => "Below half life, your hits make foes Bleed for 4 seconds.",
        RuneHooks.MarrowCrown => "When hit, release spikes that leave nearby foes Brittle.",
        RuneHooks.Ossuary => "Collect an XP shard to fire a bone shard at a nearby foe.",
        _ => rune.Line
    };

    static void PaintBrackets(Image upper, Image lower, bool visible, Color ink)
    {
        upper.enabled = lower.enabled = visible;
        upper.color = lower.color = ink;
    }

    void PaintSocket(Tile tile, DomainRune rune)
    {
        PaintJewel(tile, rune);
        if (tile.sigil)
        {
            tile.sigil.enabled = rune != null;
            if (rune != null) tile.sigil.color = WithAlpha(DomainInk(rune.Domain), .35f);
        }
        else tile.light.color = rune == null ? Color.clear : WithAlpha(DomainInk(rune.Domain), .45f);
        if (rune != null) return;
        tile.stone.enabled = true;
        tile.stone.sprite = sprites.stones[0];
        tile.stone.color = WithAlpha(Muted, .25f);
    }

    void PaintJewel(Tile tile, DomainRune rune)
    {
        tile.stone.enabled = rune != null;
        tile.mark.enabled = standalone && rune != null;
        if (rune == null) return;
        var ink = RuneCatalogue.StoneInk(rune.Domain);
        tile.stone.sprite = sprites.RuneStone(rune.Domain);
        tile.stone.color = standalone ? Color.Lerp(Recess, ink, .35f) : DomainInk(rune.Domain);
        if (standalone)
        {
            tile.mark.sprite = rune.Icon ? rune.Icon : GMUIStyle.DomainIcon(rune.Domain);
            tile.mark.color = ink;
        }
    }

    void Animate()
    {
        PositionCarry();
        float now = Time.unscaledTime;
        if (flightRune != null)
        {
            float t = Mathf.Clamp01((now - flightStart) / flightDuration);
            var parent = flight.rect.parent;
            Vector2 to = parent.InverseTransformPoint(flightTarget.setting.position);
            Vector2 at = Vector2.Lerp(flightFrom, to, t * (2 - t));
            if (flightArcs) at.y += 99 * Mathf.Sin(Mathf.PI * t);
            flight.setting.position = parent.TransformPoint(at);
            flight.setting.localScale = Vector3.one * Mathf.Lerp(1.25f, 1, t);
            if (t >= 1) FinishFlight();
        }

        float pulse = .5f + .5f * Mathf.Sin(now * 3.4f);
        for (int i = 0; i < pouch.Length; i++)
        {
            var tile = pouch[i];
            float remaining = 1 - Mathf.Clamp01((now - tile.arrival) / .3f);
            tile.flash.enabled = remaining > 0 && tile != flightTarget && heldFrom != i + FirstStone;
            tile.flash.color = WithAlpha(Gold, remaining);
        }
        foreach (var tile in sockets)
        {
            if (standalone) tile.light.color = held == null ? Color.clear :
                WithAlpha(RuneCatalogue.StoneInk(held.Domain), .45f + pulse * .45f);
            tile.flash.enabled = false;
        }
        if (feedbackRune != null && effectSlot >= 0)
        {
            var socket = sockets[effectSlot];
            float since = now - seatAt;
            socket.jewel.anchoredPosition = Vector2.up * (Mathf.Clamp01(-since / .12f) * 13);
            if (since >= 0 && since < .15f)
            {
                float t = since / .15f;
                socket.flash.enabled = true;
                socket.flash.color = WithAlpha(RuneCatalogue.StoneInk(feedbackRune.Domain), 1 - t);
                socket.flash.rectTransform.localScale = Vector3.one * Mathf.Lerp(.72f, 1.14f, t);
            }
            if (since >= 0 && effectAt < seatAt)
            {
                effectAt = seatAt;
                Play(sprites.seat, .7f);
                Play(sprites.DomainSound(System.Array.IndexOf(Domains, feedbackRune.Domain)), .48f);
            }
            if (since >= .49f) feedbackRune = null;
        }
        if (now >= seatAt + effectTime && effect != RuneBladeGlow.Change.Preview)
        {
            effect = RuneBladeGlow.Change.Preview;
            effectTime = .15f;
            Refresh();
        }
    }
}
