using UnityEngine;
using UnityEngine.InputSystem;

/// Step 2's focus path and keys (C2, design charsel_design3_v2 §3 "Back and Escape" and §5 "Keyboard and controller
/// focus path"). Spatial: arrows / WASD, the d-pad and the left stick move between the top row (BACK, DEEDS, HERO plate),
/// the seven cards, the two rune sockets, Night / Storm (when they can be picked) and the second and main buttons; the
/// mouse focuses what it points at. Keys and the pad landing on an open card choose it (new march, start anew). Coming
/// up or down onto the card row lands on the chosen card, so leaving the bottom row never changes the Loadout.
/// Enter / Space / pad South runs the focused cell: a card or the main button runs MARCH (CONTINUE when running).
/// Esc / pad East follows the Back table, one layer per press: the confirm dialog closes (KEEP IT); start anew goes back
/// to running (KEEP MY MARCH); else the screen shuts (onBack: step 1, or wherever the caller opened it from).
/// No key caps anywhere.
internal sealed partial class GMLoadoutScreen
{
    /// Set by the -loadoutshot capture: the mouse never takes focus there.
    internal static bool IgnoreMouse;

    // A resting cursor does not take focus: hover focuses only after the mouse has moved since the screen opened (or
    // since the last key or pad input), as the setup picker. `hovered` is the cell under the cursor, focused once it moves.
    bool mouseLive;
    int hovered = -1;
    bool MouseLive => mouseLive && !IgnoreMouse;

    void HoverCell(RectTransform rect, int index)
    {
        GMMenuStyle.Hook(rect, UnityEngine.EventSystems.EventTriggerType.PointerEnter, _ =>
        {
            hovered = index;
            if (MouseLive) Focus(index, false);
        });
        GMMenuStyle.Hook(rect, UnityEngine.EventSystems.EventTriggerType.PointerExit, _ => { if (hovered == index) hovered = -1; });
    }

    void TrackMouse(Keyboard key, Gamepad pad)
    {
        if (IgnoreMouse) return;
        if (key?.anyKey.wasPressedThisFrame == true || pad != null && pad.wasUpdatedThisFrame && PadPressed(pad))
        {
            mouseLive = false;
            return;
        }
        var mouse = Mouse.current;
        if (mouse == null || mouse.delta.ReadValue().sqrMagnitude < .01f) return;
        mouseLive = true;
        if (!confirm && hovered >= 0 && hovered < cells.Count && hovered != focus) Focus(hovered, false);
    }

    static bool PadPressed(Gamepad pad) =>
        pad.dpad.ReadValue() != Vector2.zero || pad.leftStick.ReadValue().sqrMagnitude > .13f ||
        pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame;

    void Update()
    {
        UpdateStages();
        if (closing || leaving || Time.frameCount == openedFrame || GMDeedsScreen.Busy) return;
        var key = Keyboard.current;
        var pad = Gamepad.current;
        TrackMouse(key, pad);
        bool back = key?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true;
        bool submit = key?.enterKey.wasPressedThisFrame == true || key?.numpadEnterKey.wasPressedThisFrame == true ||
            key?.spaceKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true;
        if (confirm)
        {
            // The dialog owns the keys while it is up; the frame it opened in is skipped (the press that opened it).
            if (Time.frameCount == confirmFrame) return;
            if (back)
            {
                CloseConfirm();
                return;
            }
            var step = Direction(key, pad);
            if (step.x != 0) FocusDialog(step.x < 0 ? 0 : 1);
            if (submit && dialogFocus >= 0 && dialogFocus < dialogCells.Count) dialogCells[dialogFocus].submit?.Invoke();
            return;
        }
        if (back)
        {
            Back();
            return;
        }
        if (!Ready) return;
        var direction = Direction(key, pad);
        // C5: left / right on the LOOK row step the looks; up and down leave it.
        bool onLook = focus >= 0 && focus < cells.Count && cells[focus].key == LookKey;
        if (onLook && direction.x != 0) StepLook(direction.x < 0 ? -1 : 1);
        else if (direction != Vector2.zero) Move(direction);
        if (submit && focus >= 0 && focus < cells.Count) cells[focus].submit?.Invoke();
    }

    /// The Back table: start anew → running; else shut (the dialog is handled in Update).
    void Back()
    {
        if (mode == Mode.StartAnew) KeepMarch();
        else Close();
    }

    void Move(Vector2 direction)
    {
        if (focus < 0 || focus >= cells.Count) { Focus(0, true); return; }
        var from = Centre(cells[focus].rect);
        var d = new Vector2(direction.x, -direction.y); // y grows downwards on the screen
        int best = -1;
        float bestScore = float.MaxValue;
        for (int i = 0; i < cells.Count; i++)
        {
            if (i == focus) continue;
            var delta = Centre(cells[i].rect) - from;
            float along = Vector2.Dot(delta, d);
            if (along <= 4) continue;
            float across = Mathf.Abs(d.x != 0 ? delta.y : delta.x);
            float score = along + 2.2f * across;
            if (score < bestScore) { bestScore = score; best = i; }
        }
        if (best < 0) return;
        // Up from the bottom row or down from the top row: land on the chosen card, never choose the one that happens
        // to sit above (the design: "Opens on the chosen card"; the gold card only changes by moving along the row).
        if (d.y != 0 && cells[best].card != null && cells[focus].card == null)
        {
            int chosen = cells.FindIndex(c => c.card != null && c.card.setup == selected);
            if (chosen >= 0) best = chosen;
        }
        Focus(best, true);
    }

    Vector2 Centre(RectTransform rect)
    {
        var world = rect.TransformPoint(rect.rect.center);
        var local = screen.InverseTransformPoint(world);
        return new Vector2(local.x, -local.y);
    }

    /// Focus a cell by its key ("card.<id>", "socket0", "socket1", "night", "storm", "main", "second", "back", ...).
    internal bool FocusKey(string key)
    {
        int index = cells.FindIndex(c => c.key == key);
        if (index < 0) return false;
        Focus(index, false);
        return true;
    }

    Vector2 Direction(Keyboard key, Gamepad pad)
    {
        if (key?.leftArrowKey.wasPressedThisFrame == true || key?.aKey.wasPressedThisFrame == true ||
            pad?.dpad.left.wasPressedThisFrame == true) return Vector2.left;
        if (key?.rightArrowKey.wasPressedThisFrame == true || key?.dKey.wasPressedThisFrame == true ||
            pad?.dpad.right.wasPressedThisFrame == true) return Vector2.right;
        if (key?.upArrowKey.wasPressedThisFrame == true || key?.wKey.wasPressedThisFrame == true ||
            pad?.dpad.up.wasPressedThisFrame == true) return Vector2.up;
        if (key?.downArrowKey.wasPressedThisFrame == true || key?.sKey.wasPressedThisFrame == true ||
            pad?.dpad.down.wasPressedThisFrame == true) return Vector2.down;
        if (pad == null) return Vector2.zero;
        var stick = pad.leftStick.ReadValue();
        if (stick.sqrMagnitude < .13f) stickRepeating = false;
        if (stick.sqrMagnitude <= .35f || stickRepeating && Time.unscaledTime < nextMove) return Vector2.zero;
        nextMove = Time.unscaledTime + (stickRepeating ? .12f : .29f);
        stickRepeating = true;
        return Mathf.Abs(stick.x) > Mathf.Abs(stick.y) ? new Vector2(Mathf.Sign(stick.x), 0) : new Vector2(0, Mathf.Sign(stick.y));
    }

    // ------------------------------------------------------------------ the confirm dialog's two buttons

    void FocusDialog(int index)
    {
        if (index < 0 || index >= dialogCells.Count) return;
        dialogFocus = index;
        for (int i = 0; i < dialogCells.Count; i++)
            if (dialogCells[i].button) dialogCells[i].button.SetFocusHighlight(i == index);
    }
}
