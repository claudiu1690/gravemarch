using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static GMMenuStyle;
using static GMMenuDressingArt;

[DefaultExecutionOrder(-100)]
public sealed partial class GMPauseScreen : MonoBehaviour
{
    // Serialized on older UI prefabs. The map and the editor proof tools still use the sheet's art.
    public Button resume, options, quitToTitle, armoury;
    public GMUIRoot root;
    public GMBuildSheet sheet;
    public static Func<List<string>> Keystones;

    internal const string QuitMessage = "You’ll lose your progress in this battle.";
    internal static readonly string[] TabNames = { "SKILLS", "STATS", "DOMAINS", "RUNES" };
    readonly GMMenuButton[] tabs = new GMMenuButton[4], footer = new GMMenuButton[3];
    readonly List<Entry> entries = new();
    GMMenuStyle style;
    GMRunesScreen runes;
    RectTransform window, body, dialog, dialogShade;
    CanvasGroup interaction;
    TMP_Text header, hint, previousKey, nextKey;
    RectTransform pauseTitle, roadTitle;
    GMMenuButton roadBack;
    Action backToRoad;
    HeroPreview statsHero;
    internal bool RoadOpen => backToRoad != null;
    GMMenuButton keepPlaying, confirmQuit;
    ScrollRect details;
    int currentTab, opened, focused = -1, hovered = -1, footerFocus = -1, firstItem;
    float nextMove;
    RectTransform belt;
    Vector2 beltPivot, beltPosition;
    Vector3 beltScale;
    bool suspended, dialogOpen, controller, stickRepeating, resumeQueued, quitting;

    sealed class Entry
    {
        internal RectTransform rect;
        internal Image edge;
        internal GMDomainBanner banner;
        internal Action detail;
        internal ScrollRect list;
        internal int rune;
    }

    public void Wire()
    {
        if (style != null || !Application.isPlaying || !root) return;
        style = new GMMenuStyle(root);
        var oldMenu = transform.Find("Panel_Menu");
        if (oldMenu) oldMenu.gameObject.SetActive(false);
        if (sheet) sheet.gameObject.SetActive(false);

        var shade = Node(transform, "Pause shade", 0, 0, 0, 0);
        Stretch(shade);
        style.Shade(shade);
        window = style.DressedWindow(shade, "Pause window", Large);
        style.FrameOrnaments(window, 88, 60, 48, 60, 48, crest: 132);
        interaction = window.gameObject.AddComponent<CanvasGroup>();
        pauseTitle = style.DressedTitle(window, "PAUSED", LeftColumn, 16, 192, 76, Piece.Resume);
        roadTitle = style.DressedTitle(window, "YOUR BUILD", LeftColumn, 16, 280, 76, Piece.Skills);
        roadTitle.gameObject.SetActive(false);
        float summaryLeft = LeftColumn + pauseTitle.rect.width + TextPadding;
        header = style.Label(window, "", summaryLeft, 18, 800 - summaryLeft, 72, color: Muted, name: "Battle summary");
        header.enableAutoSizing = true;

        var rail = Node(window, "Tab crossbar", LeftColumn, 93, FrameWidth - 2 * LeftColumn, 58);
        style.Bar(rail, IronTrim, InsetIron);
        previousKey = KeyCap(rail, "Q", 0, () => SelectTab((currentTab + 3) % 4));
        nextKey = KeyCap(rail, "E", 1098, () => SelectTab((currentTab + 1) % 4));
        style.Dress(rail, Piece.Rule, rail.rect.width - 324, 11, 300, 36, WithAlpha(Brass, .45f), stretch: true);
        var tabIcons = new[] { Piece.Skills, Piece.Stats, Piece.Domains, Piece.Runes };
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            float x = 58 + i * 260;
            tabs[i] = style.Button(rail, TabNames[i], x, 0, 260, () => SelectTab(index), tab: true, icon: tabIcons[i]);
            if (i > 0) style.Rule(rail, x - 2, 8, 4, 42);
        }
        armoury = tabs[3];

        body = Node(window, "Pause tab body", 0, 0, FrameWidth, FrameHeight);
        runes = GMRunesScreen.Create(root, window, true, Resume);
        style.Rule(window, LeftColumn, FooterTop, FrameWidth - 2 * LeftColumn);
        footer[0] = style.Button(window, "RESUME", 54, FooterButtonTop, 222, Resume, primary: true, icon: Piece.Resume);
        footer[1] = style.Button(window, "OPTIONS", 291, FooterButtonTop, 222, root.OpenOptions, icon: Piece.Settings);
        footer[2] = style.Button(window, "QUIT TO TITLE", 1476, FooterButtonTop, 270, OpenQuit, icon: Piece.Quit);
        roadBack = style.Button(window, "Back to the road", 54, FooterButtonTop, 334, Resume, primary: true, icon: Piece.Back);
        roadBack.gameObject.SetActive(false);
        hint = style.Label(window, "", 560, FooterButtonTop, 850, ButtonHeight, CaptionSize, Muted, center: true,
            name: "Pause keys");

        keepPlaying = style.DressedQuitDialog(shade, root.canvas, "QUIT TO TITLE", QuitMessage,
            "KEEP PLAYING", Piece.Resume, CloseQuit, Quit, out dialogShade, out confirmQuit);
        dialog = (RectTransform)keepPlaying.transform.parent;
        dialogShade.gameObject.SetActive(false);
    }

    TMP_Text KeyCap(RectTransform rail, string key, float x, Action action)
    {
        // A cap has a compact label area and the same plate and pointer states as the footer.
        var cap = style.Button(rail, key, x, 0, 58, action);
        var label = cap.GetComponentInChildren<TMP_Text>();
        GMBuildSheet.TL(label.rectTransform, 6, 0, 46, 58);
        return label;
    }

    void OnEnable()
    {
        Wire();
        if (!window) return;
        opened = Time.frameCount;
        currentTab = 0;
        if (!RoadOpen) LiftBelt();
        Refresh();
    }

    void OnDisable()
    {
        if (!window) return;
        ClearHighlights();
        details = null;
        ReleaseStatsHero();
        RestoreBelt();
        if (runes) runes.gameObject.SetActive(false);
        dialogOpen = suspended = resumeQueued = quitting = false;
        dialogShade.gameObject.SetActive(false);
        interaction.blocksRaycasts = interaction.interactable = true;
    }

    internal void OpenRoad(int tab, Action close)
    {
        if (RoadOpen) return;
        Wire();
        backToRoad = close;
        ConfigureRoad(true);
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
        SelectTab(tab);
    }

    internal void CloseRoad()
    {
        if (!RoadOpen) return;
        backToRoad = null;
        gameObject.SetActive(false);
        ConfigureRoad(false);
    }

    void ConfigureRoad(bool road)
    {
        pauseTitle.gameObject.SetActive(!road);
        roadTitle.gameObject.SetActive(road);
        header.gameObject.SetActive(!road);
        foreach (var button in footer) button.gameObject.SetActive(!road);
        roadBack.gameObject.SetActive(road);
        runes.AllowRoadEdits(road);
    }

    void ReleaseStatsHero()
    {
        if (!statsHero) return;
        statsHero.gameObject.SetActive(false);
        Destroy(statsHero.gameObject);
        statsHero = null;
    }

    void LiftBelt()
    {
        if (!root.battle || !root.battle.socketsCanvas) return;
        belt = (RectTransform)root.battle.socketsCanvas.transform;
        beltPivot = belt.pivot;
        beltPosition = belt.anchoredPosition;
        beltScale = belt.localScale;
        belt.pivot = new Vector2(.5f, 0);
        // Keep the real sockets in the bottom margin, below the window and its buttons.
        belt.localScale = beltScale * .5f;
        belt.anchoredPosition = beltPosition + Vector2.down * 124;
    }

    void RestoreBelt()
    {
        if (!belt) return;
        belt.pivot = beltPivot;
        belt.anchoredPosition = beltPosition;
        belt.localScale = beltScale;
        belt = null;
    }

    public void Refresh()
    {
        if (!window || !isActiveAndEnabled) return;
        var campaign = GM.I ? GM.I.campaign : null;
        string hero = HeroDisplayName(campaign?.look);
        string province = Battle.I ? Battle.I.provinceName : campaign?.Find(GameState.SelectedProvinceId)?.name;
        int elapsed = Battle.I ? Mathf.Max(0, (int)Battle.I.time) : 0;
        header.text = $"{hero} · " +
            $"{(string.IsNullOrWhiteSpace(province) ? "Battle" : province)} · {elapsed / 60}:{elapsed % 60:00} · Level {GameState.Level}";
        ShowInput(GameInput.UsingGamepad);
        SelectTab(currentTab);
    }

    void ShowInput(bool pad)
    {
        controller = pad;
        previousKey.text = pad ? "LB" : "Q";
        nextKey.text = pad ? "RB" : "E";
        hint.text = RoadOpen ? (pad ? "B: back     LB / RB: change tab" : "Esc / Tab: back     Q / E: change tab") :
            pad ? "B: resume     LB / RB: change tab" : "Esc: resume     Q / E: change tab";
    }

    internal void SelectTab(int index)
    {
        ClearFocus();
        currentTab = index;
        PaintActiveTab(!suspended && !resumeQueued);
        runes.gameObject.SetActive(false);
        ReleaseStatsHero();
        entries.Clear();
        firstItem = 0;
        ClearChildren(body);
        details = null;
        switch (index)
        {
            case 0: BuildSkills(); break;
            case 1: BuildStats(); break;
            case 2: BuildDomains(); break;
            case 3:
                runes.gameObject.SetActive(true);
                details = runes.PauseDetail;
                foreach (var item in runes.PauseItems) entries.Add(new Entry { rect = item.rect, rune = item.id });
                break;
        }
        if (!suspended && !resumeQueued) FocusFirst();
    }

    void PaintActiveTab(bool show)
    {
        for (int i = 0; i < tabs.Length; i++) tabs[i].SetPicked(show && i == currentTab);
    }

    static void ClearChildren(Transform parent)
    {
        foreach (Transform child in parent)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    void ClearFocus()
    {
        focused = hovered = footerFocus = -1;
        foreach (var entry in entries) if (entry.edge) entry.edge.enabled = false;
        if (runes && runes.isActiveAndEnabled) runes.FocusInPause(-1);
        if (details && currentTab != 3) ClearChildren(details.content);
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        if (root.skillTip) root.skillTip.Hide();
        if (root.battle)
            foreach (var slot in root.battle.slots)
                if (slot) slot.ClearMenuHighlight();
    }

    void ClearHighlights()
    {
        ClearFocus();
        PaintActiveTab(false);
    }

    internal void Suspend(bool active)
    {
        if (!window || suspended == active) return;
        suspended = active;
        interaction.blocksRaycasts = interaction.interactable = !active && !dialogOpen;
        if (active) ClearHighlights();
        else
        {
            opened = Time.frameCount;
            PaintActiveTab(true);
            FocusFirst();
        }
    }

    internal void OpenQuit()
    {
        if (dialogOpen || suspended) return;
        ClearFocus();
        dialogOpen = true;
        interaction.blocksRaycasts = interaction.interactable = false;
        keepPlaying.interactable = confirmQuit.interactable = true;
        dialogShade.gameObject.SetActive(true);
        dialog.localScale = Vector3.one * Scale(root.canvas);
        keepPlaying.Select();
        opened = Time.frameCount;
    }

    void CloseQuit()
    {
        dialogOpen = false;
        dialogShade.gameObject.SetActive(false);
        interaction.blocksRaycasts = interaction.interactable = true;
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        FocusFirst();
        opened = Time.frameCount;
    }

    void Quit()
    {
        if (quitting) return;
        quitting = true;
        ClearFocus();
        keepPlaying.interactable = confirmQuit.interactable = false;
        GameRequests.QuitToTitle?.Invoke();
    }

    internal void Resume()
    {
        ClearHighlights();
        resumeQueued = true;
    }

    // Let UI and battle Update read the closing press while gameplay input is still locked.
    void LateUpdate()
    {
        if (!resumeQueued) return;
        resumeQueued = false;
        if (RoadOpen)
        {
            var close = backToRoad;
            CloseRoad();
            close();
        }
        else GameRequests.Resume?.Invoke();
    }

    void Update()
    {
        if (!window) return;
        window.localScale = Vector3.one * Scale(root.canvas);
        if (dialogOpen) dialog.localScale = window.localScale;
        if (suspended || quitting || Time.frameCount == opened) return;

        var key = Keyboard.current;
        var pad = Gamepad.current;
        if (GameInput.UsingGamepad != controller) ShowInput(GameInput.UsingGamepad);
        bool back = key?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true;
        bool start = pad?.startButton.wasPressedThisFrame == true;
        var direction = Direction(key, pad);
        if (dialogOpen)
        {
            if (back) CloseQuit();
            else if (direction.x != 0) (direction.x < 0 ? keepPlaying : confirmQuit).Select();
            return;
        }
        if (back || start || RoadOpen && key?.tabKey.wasPressedThisFrame == true)
        {
            if (back && RoadOpen && currentTab == 3 && runes.RuneHeld) runes.DropHeldRune();
            else Resume();
            return;
        }
        if (RoadOpen && currentTab != 3 && key?.gKey.wasPressedThisFrame == true) { SelectTab(3); return; }
        int step = key?.qKey.wasPressedThisFrame == true || pad?.leftShoulder.wasPressedThisFrame == true ? -1 :
            key?.eKey.wasPressedThisFrame == true || pad?.rightShoulder.wasPressedThisFrame == true ? 1 : 0;
        int direct = key?.digit1Key.wasPressedThisFrame == true ? 0 : key?.digit2Key.wasPressedThisFrame == true ? 1 :
            key?.digit3Key.wasPressedThisFrame == true ? 2 : key?.digit4Key.wasPressedThisFrame == true ? 3 : -1;
        if (step != 0 || direct >= 0)
        {
            int next = step != 0 ? (currentTab + step + 4) % 4 : direct;
            if (next != currentTab) SelectTab(next);
            return;
        }
        if (RoadOpen && currentTab == 3) return;
        if (direction != Vector2.zero) Move(direction);
        if (!details) return;
        float scroll = (pad?.rightStick.y.ReadValue() ?? 0) * Time.unscaledDeltaTime * 1.7f;
        if (Mathf.Abs(pad?.rightStick.y.ReadValue() ?? 0) < .3f) scroll = 0;
        if (key?.pageUpKey.wasPressedThisFrame == true) scroll += .75f;
        if (key?.pageDownKey.wasPressedThisFrame == true) scroll -= .75f;
        if (scroll != 0) details.verticalNormalizedPosition = Mathf.Clamp01(details.verticalNormalizedPosition + scroll);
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

    void Move(Vector2 direction)
    {
        if (footerFocus >= 0)
        {
            if (direction.x != 0 && !RoadOpen)
            {
                footerFocus = Mathf.Clamp(footerFocus + (int)direction.x, 0, footer.Length - 1);
                footer[footerFocus].Select();
            }
            else if (direction.y > 0) Focus(focused < 0 ? firstItem : focused);
            return;
        }
        int from = hovered >= 0 ? hovered : focused;
        if (from < 0) { FocusFirst(); return; }
        if (currentTab == 2)
        {
            int step = direction.x != 0 ? (int)direction.x : -(int)direction.y;
            Focus((from + step + entries.Count) % entries.Count);
            return;
        }
        var origin = Center(entries[from].rect);
        int best = -1;
        float nearest = float.MaxValue;
        for (int i = 0; i < entries.Count; i++)
        {
            var delta = Center(entries[i].rect) - origin;
            float forward = Vector2.Dot(delta, direction);
            float side = Mathf.Abs(delta.x * direction.y - delta.y * direction.x);
            if (forward <= 4 || side > 2.5f * forward || direction.y < 0 && side > 510) continue;
            float cost = forward + 2 * side + side * side / forward;
            if (cost >= nearest) continue;
            nearest = cost;
            best = i;
        }
        if (best >= 0) Focus(best);
        else if (direction.y < 0)
        {
            hovered = -1;
            footerFocus = 0;
            DrawFocus();
            (RoadOpen ? roadBack : footer[0]).Select();
        }
    }

    Vector2 Center(RectTransform rect) => window.InverseTransformPoint(rect.TransformPoint(rect.rect.center));

    void FocusFirst() { if (entries.Count > 0) Focus(firstItem); }

    void Focus(int index)
    {
        hovered = footerFocus = -1;
        focused = index;
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        var entry = entries[index];
        if (entry.list)
        {
            float height = entry.list.viewport.rect.height;
            float range = entry.list.content.rect.height - height;
            if (range > 0)
            {
                float current = (1 - entry.list.verticalNormalizedPosition) * range;
                float top = -entry.rect.anchoredPosition.y;
                float bottom = top + entry.rect.rect.height;
                if (top < current || bottom > current + height)
                    entry.list.verticalNormalizedPosition = 1 - Mathf.Clamp01((top < current ? top : bottom - height) / range);
            }
        }
        DrawFocus();
    }

    void DrawFocus()
    {
        int index = hovered >= 0 ? hovered : focused;
        for (int i = 0; i < entries.Count; i++)
        {
            bool active = i == index && footerFocus < 0;
            if (entries[i].edge) entries[i].edge.enabled = active;
            if (entries[i].banner) entries[i].banner.Highlight(active);
        }
        if (currentTab == 3)
        {
            runes.FocusInPause(index >= 0 && footerFocus < 0 ? entries[index].rune : -1);
        }
        else if (index >= 0)
        {
            ClearChildren(details.content);
            entries[index].detail();
            details.verticalNormalizedPosition = 1;
        }
    }

    void AddEntry(RectTransform rect, Action detail, bool tile = false, ScrollRect list = null, GMDomainBanner banner = null)
    {
        int index = entries.Count;
        var edge = banner ? null : style.Edge(rect, Gold, tile ? PanelTrimScale : BarTrimScale);
        if (edge)
        {
            edge.name = "Focus edge";
            edge.enabled = false;
        }
        entries.Add(new Entry { rect = rect, edge = edge, detail = detail, list = list, banner = banner });
        Hit(rect);
        Hook(rect, EventTriggerType.PointerClick, data =>
        {
            if (!suspended && !dialogOpen && ((PointerEventData)data).button == PointerEventData.InputButton.Left) Focus(index);
        });
        var pointer = rect.gameObject.AddComponent<GMMenuHover>();
        pointer.Enter = () =>
        {
            if (suspended || dialogOpen) return;
            if (footerFocus >= 0)
            {
                footerFocus = -1;
                if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            }
            hovered = index;
            DrawFocus();
        };
        pointer.Exit = () =>
        {
            if (hovered != index || suspended || dialogOpen || !rect.gameObject.activeInHierarchy) return;
            hovered = -1;
            DrawFocus();
        };
    }
}
