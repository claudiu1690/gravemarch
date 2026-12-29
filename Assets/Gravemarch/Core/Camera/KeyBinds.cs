using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public enum Bind { MoveUp, MoveLeft, MoveDown, MoveRight, TurnLeft, TurnRight, Dodge, Flask, Sigil, LockOn, AutoAim }

/// The keys a player can change in Settings (2026-12-29), saved as "gm.key.<action>". The arrow keys always move the hero,
/// and the mouse buttons and the gamepad keep their fixed actions.
public static class KeyBinds
{
    static readonly Key[] Defaults =
        { Key.W, Key.A, Key.S, Key.D, Key.Q, Key.E, Key.Space, Key.X, Key.R, Key.Tab, Key.F };
    static Key[] keys;

    static string Pref(Bind b) => "gm.key." + b;

    static Key[] Keys
    {
        get
        {
            if (keys != null) return keys;
            keys = (Key[])Defaults.Clone();
            for (int i = 0; i < keys.Length; i++)
                if (Enum.TryParse(PlayerPrefs.GetString(Pref((Bind)i), ""), out Key saved) && Allowed(saved)) keys[i] = saved;
            return keys;
        }
    }

    public static Key Get(Bind b) => Keys[(int)b];

    public static ButtonControl Control(Bind b) => Keyboard.current?[Get(b)];

    public static bool Taken(Key key) => Array.IndexOf(Keys, key) >= 0;

    /// Keys the menus, the window or Windows itself need.
    public static bool Allowed(Key key) => key is not (Key.None or Key.Escape or Key.Enter or Key.NumpadEnter or
        Key.LeftAlt or Key.RightAlt or Key.LeftMeta or Key.RightMeta or Key.ContextMenu or Key.PrintScreen or
        Key.UpArrow or Key.DownArrow or Key.LeftArrow or Key.RightArrow or Key.F10 or Key.F11 or Key.IMESelected);

    /// A key already in use swaps places, so no action is ever left without a key.
    public static void Set(Bind b, Key key)
    {
        if (!Allowed(key)) return;
        int other = Array.IndexOf(Keys, key);
        if (other >= 0) Store((Bind)other, Get(b));
        Store(b, key);
        PlayerPrefs.Save();
    }

    static void Store(Bind b, Key key)
    {
        Keys[(int)b] = key;
        PlayerPrefs.SetString(Pref(b), key.ToString());
    }

    public static void Reset()
    {
        foreach (Bind b in Enum.GetValues(typeof(Bind))) PlayerPrefs.DeleteKey(Pref(b));
        PlayerPrefs.Save();
        keys = null;
    }

    /// The key's name on the player's own keyboard layout.
    public static string Name(Bind b)
    {
        string name = Control(b)?.displayName;
        if (string.IsNullOrWhiteSpace(name)) name = Get(b).ToString();
        return name.ToUpperInvariant().Replace("CONTROL", "CTRL");
    }

    /// For the small key labels in battle: "L SHIFT".
    public static string ShortName(Bind b) => Name(b).Replace("LEFT ", "L ").Replace("RIGHT ", "R ").Replace("NUMPAD ", "NUM ");
}
