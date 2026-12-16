using System;
using System.Collections;
using System.IO;
using Gravemarch.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        // Runes panel polish (2026-12-09)
        // Gravemarch.exe -autotest <output-directory> -runespanel
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallRunesPanelProof()
        {
            if (!HasArg("-autotest") || !HasArg("-runespanel")) return;
#if GM_SANDBOX
            Debug.LogError("-runespanel needs the march player for the Knight and Sorcerer weapons.");
            Application.Quit(2);
#else
            if (!I || !GM.I)
            {
                Debug.LogError("-runespanel could not find the player autotest. Run it without another proof switch.");
                Application.Quit(2);
                return;
            }
            GM.I.StartCoroutine(I.StartRunesPanelProof());
#endif
        }

        IEnumerator StartRunesPanelProof()
        {
            // The existing autotest starts its default scenario in Start. Take over during its title wait.
            yield return null;
            StopAllCoroutines();
            yield return RunWithReport(PlayRunesPanelProof());
        }

        IEnumerator PlayRunesPanelProof()
        {
            var mouse = InputSystem.AddDevice<Mouse>("RunesPanelMouse");
            var pad = InputSystem.AddDevice<Gamepad>("RunesPanelPad");
            var background = InputSystem.settings.backgroundBehavior;
            try
            {
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                string shots = Path.Combine(dir, "runes-panel");
                foreach (var (width, height, staff) in new[]
                {
                    (1920, 1080, false), (1920, 1080, true),
                    (1280, 720, false), (1280, 720, true)
                })
                {
                    yield return WaitFlow(FlowState.Title, 90);
                    RequireFlow(FlowState.Title);
                    if (Screen.width != width || Screen.height != height)
                    {
                        Screen.SetResolution(width, height, FullScreenMode.Windowed);
                        float deadline = Time.realtimeSinceStartup + 10f;
                        while ((Screen.width != width || Screen.height != height) && Time.realtimeSinceStartup < deadline)
                            yield return null;
                        if (Screen.width != width || Screen.height != height)
                            throw new InvalidOperationException($"Expected {width}x{height}, got {Screen.width}x{Screen.height}.");
                    }
                    GameRequests.StartNewGame?.Invoke();
                    yield return WaitFlow(FlowState.ChooseHero);
                    RequireFlow(FlowState.ChooseHero);
                    yield return WaitHall();
                    GM.I.HeroPicker.Select(staff ? 1 : 0, true);
                    yield return WaitFlow(FlowState.MarchRoute, 90);
                    RequireFlow(FlowState.MarchRoute);
                    var ui = GMUIRoot.Instance;
                    string output = Path.Combine(shots, staff ? "sorcerer" : "knight", $"{width}x{height}");
                    Directory.CreateDirectory(output);
                    foreach (var rune in RuneBook.All) RuneBook.Grant(rune.Id);
                    foreach (bool controller in new[] { false, true })
                    {
                        GMRunesScreen.PreparePanelProof();
                        GM.I.MarchMapView.OpenRunes();
                        yield return new WaitForSecondsRealtime(.55f);
                        var runes = ui.pause.GetComponentInChildren<GMRunesScreen>();
                        if (!ui.pause.RoadOpen || !runes || runes.ShowsStaff != staff)
                            throw new InvalidOperationException("The runes panel did not open with the selected weapon.");
                        yield return runes.ProveEditablePanel(output, controller, mouse, pad, Note);
                        ui.pause.Resume();
                        yield return null;
                        yield return null;
                        if (ui.pause.RoadOpen) throw new InvalidOperationException("The runes panel did not close.");
                    }
                    yield return PickTerritory(0);
                    yield return WaitFlow(FlowState.Battle, 90);
                    RequireFlow(FlowState.Battle);
                    GameRequests.Pause?.Invoke();
                    RequireFlow(FlowState.Paused);
                    ui.OpenRunes();
                    yield return new WaitForSecondsRealtime(.55f);
                    var viewing = ui.canvas.GetComponentInChildren<GMRunesScreen>();
                    if (!ui.RunesOpen || !viewing || viewing.ShowsStaff != staff)
                        throw new InvalidOperationException("The look-only runes panel did not open with the selected weapon.");
                    yield return viewing.ProveLookOnlyPanel(output, mouse, pad);
                    ui.CloseOverlays();
                    GameRequests.QuitToTitle?.Invoke();
                }
                Note("Runes panel proof complete. Captured both weapons and input methods at 1920x1080 and 1280x720.");
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(pad);
                InputSystem.settings.backgroundBehavior = background;
            }
            FinishPlayerTest();
        }
    }
}

public sealed partial class GMRunesScreen
{
    internal static void PreparePanelProof()
    {
        for (int i = 0; i < RuneBook.SocketCount; i++)
            if (RuneBook.Socketed(i) != null) RuneBook.Unsocket(i);
        RequirePanel(RuneBook.Place(RuneHooks.MarrowCrown, Hilt), "initial socket loadout");
        RequirePanel(RuneBook.Place(RuneHooks.RedPact, Tip), "second socket loadout");
    }

    internal IEnumerator ProveEditablePanel(string output, bool controller, Mouse mouse, Gamepad pad, Action<string> note)
    {
        string prefix = controller ? "pad_" : "mouse_";
        int frost = FirstStone + PouchIndex(RuneBook.Find(RuneHooks.StillWinter));
        int hex = FirstStone + PouchIndex(RuneBook.Find(RuneHooks.BlackDraught));
        yield return MoveMouse(mouse, ScreenPoint(handSpot));
        RequirePanel(held == null && Selected < 0 && !lookOnly, "idle");
        RequirePanel(sockets[Hilt].name.text == "Marrow Crown" && sockets[Hilt].replacement.text == "" &&
            sockets[Tip].name.text == "Red Pact" && sockets[Tip].replacement.text == "", "idle socket captions");
        RequirePanel(detailHeading.text == WeaponTitle && !contextDetail.rect.gameObject.activeSelf, "idle detail heading");
        RequireRuneDetail(bladeDetails[Hilt], actual[Hilt]);
        RequireRuneDetail(bladeDetails[Tip], actual[Tip]);
        AuditPanelCaptions(note);
        yield return Shot("idle_two_socketed");

        if (controller) yield return PressPad(pad, GamepadButton.DpadDown);
        else yield return MoveMouse(mouse, ScreenPoint(pouch[frost - FirstStone].setting));
        RequirePanel(Selected == frost && pointPreview, "pouch rune hover or focus");
        RequirePanel(detailHeading.text == WeaponTitle && contextDetail.heading.text == TheRune &&
            contextDetail.rect.anchoredPosition.y <= bladeDetails[Tip].rect.anchoredPosition.y - bladeDetails[Tip].rect.rect.height,
            "pouch details follow the socket details");
        RequireRuneDetail(contextDetail, StoneAt(frost));
        yield return Shot("hover_rune");

        yield return MoveMouse(mouse, ScreenPoint(handSpot));
        SetFocus(-1);
        RequirePanel(RuneBook.Unsocket(Tip), "empty the second socket");
        RequirePanel(detailHeading.text == WeaponTitle && bladeDetails[Tip].name.text == "Empty." &&
            !bladeDetails[Tip].effect.gameObject.activeSelf, "empty socket details");
        RequireRuneDetail(bladeDetails[Hilt], actual[Hilt]);
        yield return Shot("idle_one_empty");

        if (controller)
        {
            yield return PressPad(pad, GamepadButton.DpadDown);
            yield return PressPad(pad, GamepadButton.South);
            RequirePanel(focus == Tip && carryByFocus, "focus jumps to first empty socket");
            yield return PressPad(pad, GamepadButton.DpadDown);
        }
        else yield return ClickMouse(mouse, ScreenPoint(pouch[frost - FirstStone].setting));
        RequirePanel(held?.Id == RuneHooks.StillWinter && heldFrom == frost, "holding the pouch rune");
        RequirePanel(handJewel.ring.isActiveAndEnabled && handJewel.recess.isActiveAndEnabled &&
            handJewel.ring.sprite == pouch[frost - FirstStone].ring.sprite &&
            handJewel.recess.sprite == pouch[frost - FirstStone].recess.sprite &&
            handJewel.setting.rect.width >= StoneSize, "held rune uses the pouch setting");
        RequirePanel(sockets[Tip].name.text == "Empty" && sockets[Tip].replacement.text == "Fits here",
            "empty socket caption while holding");
        RequirePanel(detailHeading.text == InHand && contextDetail.rect.anchoredPosition.y == 0, "hand details are on top");
        RequireRuneDetail(contextDetail, held, inHand: true);
        yield return Shot("holding_rune");

        if (controller) yield return PressPad(pad, GamepadButton.DpadUp);
        else yield return MoveMouse(mouse, ScreenPoint(sockets[Tip].setting));
        RequirePanel(Selected == Tip && pointPreview && actual[Tip] == null, "over an empty socket");
        yield return Shot("hover_empty_socket");
        if (controller) yield return PressPad(pad, GamepadButton.South);
        else yield return ClickMouse(mouse, ScreenPoint(sockets[Tip].setting));
        RequirePanel(held == null && actual[Tip]?.Id == RuneHooks.StillWinter, "place");
        note($"Runes {prefix}place passed.");
        yield return new WaitForSecondsRealtime(.55f);

        if (controller)
        {
            // Starting at the placed socket, travel down into the pouch and across to Black Draught.
            yield return PressPad(pad, GamepadButton.DpadDown);
            RequirePanel(IsStone(focus), "controller reached the pouch from a socket");
            for (int n = 0; focus != hex && n < pouch.Length; n++)
                yield return PressPad(pad, focus < hex ? GamepadButton.DpadRight : GamepadButton.DpadLeft);
            RequirePanel(focus == hex, "controller reached Black Draught");
            yield return PressPad(pad, GamepadButton.South);
            RequirePanel(focus == Hilt, "focus falls back to the first socket when both sockets are full");
        }
        else
        {
            yield return ClickMouse(mouse, ScreenPoint(pouch[hex - FirstStone].setting));
            yield return MoveMouse(mouse, ScreenPoint(sockets[Hilt].setting));
        }
        RequirePanel(held?.Id == RuneHooks.BlackDraught && Selected == Hilt && pointPreview &&
            bladeDetails[Hilt].heading.text == ComesOut, "over a socket that replaces a rune");
        RequireRuneDetail(bladeDetails[Hilt], actual[Hilt]);
        RequirePanel(sockets[Hilt].name.text == "Marrow Crown" &&
            sockets[Hilt].replacement.text == "Swap: Marrow Crown back to the pouch", "occupied socket caption while holding");
        yield return Shot("hover_replaces");
        if (controller) yield return PressPad(pad, GamepadButton.South);
        else yield return ClickMouse(mouse, ScreenPoint(sockets[Hilt].setting));
        RequirePanel(held == null && actual[Hilt]?.Id == RuneHooks.BlackDraught && RuneBook.Available(RuneBook.Find(RuneHooks.MarrowCrown)) == 1,
            "replace and return to the pouch");
        yield return new WaitForSecondsRealtime(.55f);
        yield return Shot("after_swap");
        note($"Runes {prefix}replace passed.");
        if (!controller) yield break;

        RequirePanel(focus == Hilt && sockets[Hilt].upper.enabled, "focus stays on the swapped socket");
        yield return PressPad(pad, GamepadButton.South);
        RequirePanel(heldFrom == Hilt && held?.Id == RuneHooks.BlackDraught, "take the rune from the first socket");
        yield return PressPad(pad, layoutStaff ? GamepadButton.DpadLeft : GamepadButton.DpadRight);
        RequirePanel(focus == Tip, "move from the first socket to the second");
        yield return PressPad(pad, GamepadButton.South);
        RequirePanel(held == null && actual[Hilt] == null && actual[Tip]?.Id == RuneHooks.BlackDraught, "move between sockets");
        note("Runes pad move passed.");
        yield return new WaitForSecondsRealtime(.55f);
        yield return ReturnSocketWithPad(Tip, RuneHooks.BlackDraught);

        yield return PressPad(pad, GamepadButton.DpadDown);
        yield return PressPad(pad, GamepadButton.South);
        yield return PressPad(pad, GamepadButton.South);
        RequirePanel(held == null && actual[Hilt]?.Id == RuneHooks.StillWinter, "place a rune in the first socket");
        yield return new WaitForSecondsRealtime(.55f);
        yield return ReturnSocketWithPad(Hilt, RuneHooks.StillWinter);

        yield return PressPad(pad, GamepadButton.DpadDown);
        yield return PressPad(pad, GamepadButton.South);
        RequirePanel(held?.Id == RuneHooks.StillWinter, "pickup before cancel");
        yield return PressPad(pad, GamepadButton.East);
        RequirePanel(isActiveAndEnabled && held == null && Selected < 0 && RuneBook.Available(RuneBook.Find(RuneHooks.StillWinter)) == 1 &&
            actual[Hilt] == null && actual[Tip] == null, "cancel returns to idle without placing or closing");
        note("Runes pad cancel passed.");
        yield return new WaitForSecondsRealtime(.2f);
        RequirePanel(RuneBook.Place(RuneHooks.RedPact, Hilt), "set a rune for the look-only capture");

        IEnumerator Shot(string name)
        {
            foreach (var block in bladeDetails)
                RequirePanel(-block.rect.anchoredPosition.y + block.rect.rect.height <= detailScroll.viewport.rect.height,
                    $"both socket details are visible in {name}");
            yield return CapturePanel(output, prefix + name);
        }

        IEnumerator ReturnSocketWithPad(int source, string runeId)
        {
            int socket = source + 1;
            RequirePanel(focus == source, $"focus stays on socket {socket}");
            yield return PressPad(pad, GamepadButton.South);
            RequirePanel(heldFrom == source && held?.Id == runeId, $"pick up from socket {socket}");
            yield return PressPad(pad, GamepadButton.DpadDown);
            RequirePanel(focus == PouchTarget && pouchReturn.gameObject.activeSelf, "pouch destination");
            yield return PressPad(pad, GamepadButton.South);
            RequirePanel(held == null && actual[source] == null && RuneBook.Available(RuneBook.Find(runeId)) == 1,
                $"return from socket {socket} to the pouch");
            note($"Runes pad return from socket {socket} passed.");
            yield return new WaitForSecondsRealtime(.35f);
        }
    }

    internal IEnumerator ProveLookOnlyPanel(string output, Mouse mouse, Gamepad pad)
    {
        yield return ClickMouse(mouse, ScreenPoint(sockets[Hilt].setting));
        RequirePanel(lookOnly && held == null && !sockets[Hilt].upper.enabled && actual[Hilt]?.Id == RuneHooks.RedPact,
            "mouse can read without lifting in battle");
        RequireRuneDetail(bladeDetails[Hilt], actual[Hilt]);
        yield return CapturePanel(output, "mouse_look_only");
        yield return MoveMouse(mouse, ScreenPoint(handSpot));
        yield return PressPad(pad, GamepadButton.DpadDown);
        yield return PressPad(pad, GamepadButton.South);
        RequirePanel(lookOnly && IsStone(focus) && held == null && !pouch[focus - FirstStone].upper.enabled,
            "pad can read without lifting in battle");
        yield return CapturePanel(output, "pad_look_only");
    }

    static void RequireRuneDetail(RuneDetailBlock block, DomainRune rune, bool inHand = false)
    {
        RequirePanel(rune != null && block.rect.gameObject.activeInHierarchy &&
            (inHand || block.icon.isActiveAndEnabled && block.icon.sprite) &&
            block.name.text == rune.Name && block.effect.text == rune.Line, "complete rune details");
        foreach (var label in new[] { block.name, block.effect })
        {
            var rect = label.rectTransform.rect;
            var preferred = label.GetPreferredValues(label.text, rect.width, Mathf.Infinity);
            RequirePanel(preferred.y <= rect.height && preferred.x <= rect.width + 1, $"detail text fits for {rune.Name}");
        }
    }

    void AuditPanelCaptions(Action<string> note)
    {
        // Runes panel polish fix (2026-12-09)
        foreach (var tile in sockets)
        {
            foreach (var rune in RuneBook.All)
            {
                Check(tile.name, rune.ShortName, 1);
                Check(tile.replacement, FitCaption(rune.ShortName), 1);
            }
            Check(tile.name, "Empty", 1);
            Check(tile.replacement, FitCaption(null), 1);
            var outcome = tile.replacement.rectTransform;
            var caption = (RectTransform)outcome.parent;
            RequirePanel(caption.rect.height + outcome.anchoredPosition.y - outcome.rect.height >= 20,
                "socket caption has bottom padding");
        }
        for (int i = 0; i < pouch.Length; i++) Check(pouch[i].name, RuneBook.All[i].ShortName, 2);
        note($"Runes caption measurements passed for all eight names at {Screen.width}x{Screen.height}.");

        static void Check(TMPro.TMP_Text label, string text, int lines)
        {
            var rect = label.rectTransform.rect;
            float oneLine = label.GetPreferredValues("Black Draught", rect.width, Mathf.Infinity).y;
            var size = label.GetPreferredValues(text, rect.width, Mathf.Infinity);
            RequirePanel(!label.enableAutoSizing && label.fontSize >= 24f && size.y <= rect.height + 1 &&
                size.y <= lines * oneLine + 1 && (lines > 1 || size.x + 8 <= rect.width),
                $"caption fits in {lines} line(s): {text} ({size.x:F1}x{size.y:F1} in {rect.width:F1}x{rect.height:F1})");
        }
    }

    Vector2 ScreenPoint(RectTransform rect) => RectTransformUtility.WorldToScreenPoint(
        canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, rect.position);

    static IEnumerator MoveMouse(Mouse mouse, Vector2 position)
    {
        mouse.MakeCurrent();
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
        yield return null;
        yield return null;
    }

    static IEnumerator ClickMouse(Mouse mouse, Vector2 position)
    {
        yield return MoveMouse(mouse, position);
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position }.WithButton(MouseButton.Left));
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
        yield return null;
        yield return null;
    }

    static IEnumerator PressPad(Gamepad pad, GamepadButton button)
    {
        pad.MakeCurrent();
        InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
        yield return null;
        InputSystem.QueueStateEvent(pad, new GamepadState());
        yield return null;
        yield return null;
    }

    static IEnumerator CapturePanel(string output, string name)
    {
        yield return new WaitForEndOfFrame();
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            RequirePanel(image && Path.GetFileName(output) == $"{image.width}x{image.height}", $"capture resolution for {name}");
            File.WriteAllBytes(Path.Combine(output, name + ".png"), image.EncodeToPNG());
        }
        finally { if (image) Destroy(image); }
    }

    static void RequirePanel(bool condition, string check)
    {
        if (!condition) throw new InvalidOperationException("Runes panel proof failed: " + check);
    }
}
