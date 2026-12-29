using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static GMMenuDressingArt;
using static GMMenuStyle;

/// Settings (2026-12-29): the page that changes keys. Click an action, then press its new key; Esc leaves it as it was.
public partial class GMOptionsScreen
{
    static readonly (Bind bind, string caption)[] KeyRows =
    {
        (Bind.MoveUp, "Move up"), (Bind.MoveLeft, "Move left"), (Bind.MoveDown, "Move down"), (Bind.MoveRight, "Move right"),
        (Bind.TurnLeft, "Camera left"), (Bind.TurnRight, "Camera right"),
        (Bind.Dodge, "Dodge"), (Bind.Flask, "Drink flask"), (Bind.Sigil, "Lord's Sigil"), (Bind.LockOn, "Lock on"),
        (Bind.AutoAim, "Auto-aim")
    };
    const int LeftKeyRows = 6;

    readonly GMMenuButton[] keyButtons = new GMMenuButton[KeyRows.Length];
    GMMenuButton keysButton, keysBack;
    GameObject[] settingsPage, keysPage;
    int listening = -1, listenedAt;
    bool KeysOpen => keysPage != null && keysPage[0].activeSelf;

    void BuildKeysPage(GMMenuStyle style, RectTransform window, float panelHeight, float height)
    {
        const float rowWidth = 908, firstRow = 74, rowHeight = 60, rowStep = 76, columnWidth = 434, buttonWidth = 220;
        var panel = style.Panel(window, "Keys", LeftColumn, DressedBodyTop, Medium.x - 2 * LeftColumn, panelHeight);
        style.CaptionPip(panel, "KEYS", 42, 22, rowWidth);
        for (int i = 0; i < KeyRows.Length; i++)
        {
            int index = i, line = i % LeftKeyRows;
            float x = i < LeftKeyRows ? 42 : 42 + rowWidth - columnWidth, y = firstRow + rowStep * line;
            if (line > 0) style.Rule(panel, x, y - 11, columnWidth);
            var row = Node(panel, KeyRows[i].caption, x, y, columnWidth, rowHeight);
            style.Label(row, KeyRows[i].caption, 2, 0, columnWidth - buttonWidth - TextPadding, rowHeight);
            keyButtons[i] = style.DressedAction(row, KeyBinds.Name(KeyRows[i].bind), columnWidth - buttonWidth, 1, buttonWidth,
                () => Listen(index), null);
        }
        keysBack = FooterButton(style, window, height, "BACK", LeftColumn, Piece.Back, () => ShowKeys(false), false);
        var reset = FooterButton(style, window, height, "RESET KEYS", LeftColumn, Piece.Refresh, () =>
        {
            StopListening();
            KeyBinds.Reset();
            PaintKeys();
        }, true);
        int last = KeyRows.Length - 1;
        for (int i = 0; i < KeyRows.Length; i++)
        {
            bool left = i < LeftKeyRows;
            Selectable foot = left ? keysBack : reset;
            Navigate(keyButtons[i], left ? null : keyButtons[i - LeftKeyRows],
                left ? keyButtons[Mathf.Min(i + LeftKeyRows, last)] : null,
                i % LeftKeyRows == 0 ? foot : keyButtons[i - 1], i == LeftKeyRows - 1 || i == last ? foot : keyButtons[i + 1]);
        }
        Navigate(keysBack, null, reset, keyButtons[LeftKeyRows - 1], keyButtons[0]);
        Navigate(reset, keysBack, null, keyButtons[last], keyButtons[LeftKeyRows]);
        keysPage = new[] { panel.gameObject, keysBack.gameObject, reset.gameObject };
        foreach (var part in keysPage) part.SetActive(false);
    }

    void ShowKeys(bool show, bool focus = true)
    {
        if (keysPage == null) return;
        StopListening();
        foreach (var part in settingsPage) part.SetActive(!show);
        foreach (var part in keysPage) part.SetActive(show);
        if (show) PaintKeys();
        if (focus) (show ? (Selectable)keyButtons[0] : keysButton).Select();
    }

    /// Esc and the gamepad's Back: first stop waiting for a key, then leave the keys page. False closes Options.
    internal bool StepBack()
    {
        if (listening >= 0) { StopListening(); return true; }
        if (!KeysOpen) return false;
        ShowKeys(false);
        return true;
    }

    void Listen(int index)
    {
        StopListening();
        listening = index;
        listenedAt = Time.frameCount;
        keyButtons[index].SetCaption("PRESS A KEY");
        if (EventSystem.current) EventSystem.current.sendNavigationEvents = false;   // Space and WASD are keys to pick here
    }

    void StopListening()
    {
        if (listening < 0) return;
        listening = -1;
        PaintKeys();
        if (isActiveAndEnabled) StartCoroutine(ReturnMenuKeys());
        else ReturnMenuKeysNow();
    }

    IEnumerator ReturnMenuKeys()
    {
        yield return null;   // the key just pressed must not also press a button
        if (listening < 0) ReturnMenuKeysNow();
    }

    static void ReturnMenuKeysNow() { if (EventSystem.current) EventSystem.current.sendNavigationEvents = true; }

    void OnDisable()
    {
        listening = -1;
        ReturnMenuKeysNow();
    }

    void Update()
    {
        if (listening < 0 || Time.frameCount == listenedAt || Keyboard.current == null) return;
        foreach (var key in Keyboard.current.allKeys)
        {
            if (key == null || !key.wasPressedThisFrame || !KeyBinds.Allowed(key.keyCode)) continue;
            KeyBinds.Set(KeyRows[listening].bind, key.keyCode);
            StopListening();
            return;
        }
    }

    void PaintKeys()
    {
        for (int i = 0; i < keyButtons.Length; i++)
            if (keyButtons[i]) keyButtons[i].SetCaption(KeyBinds.Name(KeyRows[i].bind));
    }
}
