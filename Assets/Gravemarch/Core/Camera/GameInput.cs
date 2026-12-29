using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public enum Act { Attack, Heavy, Skill1, Skill2, Skill3, Skill4, Skill5, Skill6, Ult, Dodge, Flask, LockOn, Interact, Pause, Submit, Back, Alt, Reset, Sigil }

/// Keyboard + mouse and gamepad, polled directly from Input System devices. Bindings live in one table.
/// Kept from the earlier prototype; actions renamed for Gravemarch (2026-11-17): LMB sword chain, RMB heavy,
/// six skill slots Q E R F 1 2, V ultimate, SPACE/SHIFT dodge, X flask, MMB/TAB lock-on.
public static class GameInput
{
    public static bool Locked;          // true while a menu owns input
    public static float MouseSensitivity = 1f;
    public static bool UsingGamepad;    // last device that produced input

    static ButtonControl Key(Act a)
    {
        var k = Keyboard.current; if (k == null) return null;
        return a switch
        {
            Act.Skill1 => k.qKey,
            Act.Skill2 => k.eKey,
            Act.Skill3 => k.rKey,
            Act.Skill4 => k.fKey,
            Act.Skill5 => k.digit1Key,
            Act.Skill6 => k.digit2Key,
            Act.Ult => null,                // round 12 (owner): the old ultimate (V) is removed; the Lord's Sigil is the only pressed spell
            Act.Dodge => KeyBinds.Control(Bind.Dodge),
            Act.Flask => KeyBinds.Control(Bind.Flask),
            Act.LockOn => KeyBinds.Control(Bind.LockOn),
            Act.Interact => k.gKey,
            Act.Pause => k.escapeKey,
            Act.Submit => k.enterKey,
            Act.Back => k.escapeKey,
            Act.Reset => k.rKey,
            Act.Sigil => KeyBinds.Control(Bind.Sigil),            // round 9: the Lord's Sigil (auto-fire controls; skills fire on their own)
            _ => null
        };
    }

    static ButtonControl Key2(Act a)
    {
        var k = Keyboard.current; if (k == null) return null;
        return a switch
        {
            Act.Submit => k.spaceKey,
            Act.Dodge => KeyBinds.Taken(UnityEngine.InputSystem.Key.LeftShift) ? null : k.leftShiftKey,
            _ => null
        };
    }

    static ButtonControl MouseB(Act a)
    {
        var m = Mouse.current; if (m == null) return null;
        return a switch
        {
            Act.Attack => m.leftButton,
            Act.Heavy => m.rightButton,
            Act.LockOn => m.middleButton,
            Act.Alt => m.rightButton,
            Act.Sigil => m.rightButton,
            _ => null
        };
    }

    static ButtonControl Pad(Act a)
    {
        var g = Gamepad.current; if (g == null) return null;
        return a switch
        {
            Act.Attack => g.buttonWest,
            Act.Heavy => g.buttonNorth,
            Act.Dodge => g.buttonEast,
            Act.Skill1 => g.rightShoulder,
            Act.Skill2 => g.rightTrigger,
            Act.Skill3 => g.leftShoulder,
            Act.Skill4 => g.leftTrigger,
            Act.Skill5 => g.dpad.left,
            Act.Skill6 => g.dpad.right,
            Act.Flask => g.dpad.up,
            Act.LockOn => g.rightStickButton,
            Act.Interact => g.dpad.down,
            Act.Pause => g.startButton,
            Act.Submit => g.buttonSouth,
            Act.Back => g.buttonEast,
            Act.Alt => g.buttonWest,
            Act.Reset => g.buttonNorth,
            _ => null
        };
    }

    static bool MenuAct(Act a) => a == Act.Pause || a == Act.Submit || a == Act.Back || a == Act.Alt || a == Act.Reset;

    /// Ultimate on gamepad: LB + RB together.
    static bool PadUlt()
    {
        var g = Gamepad.current; if (g == null) return false;
        return g.leftShoulder.isPressed && g.rightShoulder.isPressed && (g.leftShoulder.wasPressedThisFrame || g.rightShoulder.wasPressedThisFrame);
    }

    public static bool Down(Act a) => Down(a, readKeyboard: true);

    internal static bool Down(Act a, bool readKeyboard)
    {
        if (Locked && !MenuAct(a)) return false;
        bool mouseOk = (a != Act.Attack && a != Act.Heavy) || Cursor.lockState != CursorLockMode.None || Locked;
        if (readKeyboard && (Pressed(Key(a)) || Pressed(Key2(a))) || (mouseOk && Pressed(MouseB(a)))) { UsingGamepad = false; return true; }
        if (a == Act.Ult) return false;
        if (Pressed(Pad(a)))
        {
            var g = Gamepad.current;
            if ((a == Act.Skill1 || a == Act.Skill3) && g != null && g.leftShoulder.isPressed && g.rightShoulder.isPressed) return false;
            UsingGamepad = true; return true;
        }
        return false;
    }

    public static bool Held(Act a)
    {
        if (Locked && !MenuAct(a)) return false;
        return IsHeld(Key(a)) || IsHeld(Key2(a)) || IsHeld(MouseB(a)) || IsHeld(Pad(a));
    }

    static bool Pressed(ButtonControl b) => b != null && b.wasPressedThisFrame;
    static bool IsHeld(ButtonControl b) => b != null && b.isPressed;

    public static Vector2 Move
    {
        get
        {
            if (Locked) return Vector2.zero;
            Vector2 v = Vector2.zero;
            var k = Keyboard.current;
            if (k != null)
            {
                if (IsHeld(KeyBinds.Control(Bind.MoveUp)) || k.upArrowKey.isPressed) v.y += 1;
                if (IsHeld(KeyBinds.Control(Bind.MoveDown)) || k.downArrowKey.isPressed) v.y -= 1;
                if (IsHeld(KeyBinds.Control(Bind.MoveRight)) || k.rightArrowKey.isPressed) v.x += 1;
                if (IsHeld(KeyBinds.Control(Bind.MoveLeft)) || k.leftArrowKey.isPressed) v.x -= 1;
                if (v.sqrMagnitude > 0) UsingGamepad = false;
            }
            var g = Gamepad.current;
            if (g != null)
            {
                Vector2 s = g.leftStick.ReadValue();
                if (s.magnitude < 0.15f) s = Vector2.zero;
                if (s.sqrMagnitude > v.sqrMagnitude) { v = s; UsingGamepad = true; }
            }
            return Vector2.ClampMagnitude(v, 1f);
        }
    }

    public static Vector2 Look
    {
        get
        {
            if (Locked) return Vector2.zero;
            Vector2 v = Vector2.zero;
            var m = Mouse.current;
            if (m != null && Cursor.lockState == CursorLockMode.Locked) v += m.delta.ReadValue() * 0.08f * MouseSensitivity;
            var g = Gamepad.current;
            if (g != null)
            {
                var s = g.rightStick.ReadValue();
                if (s.magnitude > 0.12f) v += s * 2.8f * Time.unscaledDeltaTime * 60f * MouseSensitivity;
            }
            return v;
        }
    }

    /// Switching lock-on targets: mouse wheel or a right-stick flick (-1 left, +1 right, 0 none).
    public static int SwitchTarget
    {
        get
        {
            if (Locked) return 0;
            var g = Gamepad.current;
            if (g != null)
            {
                if (g.rightStick.right.wasPressedThisFrame) return 1;
                if (g.rightStick.left.wasPressedThisFrame) return -1;
            }
            var m = Mouse.current;
            if (m != null)
            {
                float sy = m.scroll.ReadValue().y;
                if (Mathf.Abs(sy) > 0.01f) return sy < 0 ? 1 : -1;
            }
            return 0;
        }
    }

    /// Round 21 (owner: "Yes, Q/E turns it"): Q (-1) / E (+1) held, turning the war-table camera round the hero. Only while
    /// the auto skills are on (Abilities.On), where Q / E are not skill keys (the -castskills test keeps them as skills).
    public static float CamTurn
    {
        get
        {
            if (Locked || !Gravemarch.Core.Abilities.On) return 0f;
            return (IsHeld(KeyBinds.Control(Bind.TurnRight)) ? 1f : 0f) - (IsHeld(KeyBinds.Control(Bind.TurnLeft)) ? 1f : 0f);
        }
    }

    /// Round 9: mouse-wheel notches this frame (+1 = toward the hero / zoom in), for the camera zoom.
    public static int ZoomSteps
    {
        get
        {
            if (Locked) return 0;
            var m = Mouse.current; if (m == null) return 0;
            float sy = m.scroll.ReadValue().y;
            return Mathf.Abs(sy) > 0.01f ? (sy > 0 ? 1 : -1) : 0;
        }
    }

    /// Round 9: the mouse position in screen pixels (the cursor aims in the high camera).
    public static Vector2 Pointer { get { var m = Mouse.current; return m != null ? m.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f); } }

    /// Round 10: F switches auto-aim (auto-fire controls only; F is a skill key in -manual).
    public static bool AutoAimToggleDown => !Locked && Pressed(KeyBinds.Control(Bind.AutoAim));

    /// Round 9: the Lord's Sigil in manual combat (R is a skill key there).
    public static bool SigilManualDown { get { var k = Keyboard.current; return !Locked && k != null && k.tKey.wasPressedThisFrame; } }

    public static Vector2 MenuNav
    {
        get
        {
            Vector2 v = Vector2.zero;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) v.y += 1;
                if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) v.y -= 1;
                if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) v.x += 1;
                if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) v.x -= 1;
                if (v != Vector2.zero) UsingGamepad = false;
            }
            var g = Gamepad.current;
            if (g != null)
            {
                Vector2 p = Vector2.zero;
                if (g.dpad.up.wasPressedThisFrame || g.leftStick.up.wasPressedThisFrame) p.y += 1;
                if (g.dpad.down.wasPressedThisFrame || g.leftStick.down.wasPressedThisFrame) p.y -= 1;
                if (g.dpad.right.wasPressedThisFrame || g.leftStick.right.wasPressedThisFrame) p.x += 1;
                if (g.dpad.left.wasPressedThisFrame || g.leftStick.left.wasPressedThisFrame) p.x -= 1;
                if (p != Vector2.zero) { UsingGamepad = true; v = p; }
            }
            return v;
        }
    }

    public static string Glyph(Act a)
    {
        if (UsingGamepad)
            return a switch
            {
                Act.Attack => "X", Act.Heavy => "Y", Act.Dodge => "B", Act.Skill1 => "RB", Act.Skill2 => "RT", Act.Skill3 => "LB", Act.Skill4 => "LT",
                Act.Skill5 => "D-LT", Act.Skill6 => "D-RT", Act.Ult => "LB+RB", Act.Flask => "D-UP", Act.LockOn => "R3", Act.Interact => "D-DN",
                Act.Pause => "MENU", Act.Submit => "A", Act.Back => "B", Act.Alt => "X", Act.Reset => "Y", _ => "?"
            };
        return a switch
        {
            Act.Attack => "LMB", Act.Heavy => "RMB", Act.Skill1 => "Q", Act.Skill2 => "E", Act.Skill3 => "R", Act.Skill4 => "F", Act.Skill5 => "1", Act.Skill6 => "2",
            Act.Ult => "V", Act.Dodge => KeyBinds.ShortName(Bind.Dodge), Act.Flask => KeyBinds.ShortName(Bind.Flask), Act.Sigil => KeyBinds.ShortName(Bind.Sigil), Act.LockOn => "MMB", Act.Interact => "G",
            Act.Pause => "ESC", Act.Submit => "ENTER", Act.Back => "ESC", Act.Alt => "RMB", Act.Reset => "R", _ => "?"
        };
    }

    public static bool AnyGamepad => Gamepad.current != null;
}
