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
    // Deeds + Setups A5: DEEDS is the fifth tab. It opens the full DEEDS page over the pause menu (GMDeedsScreen), so
    // the pause body itself only ever shows tabs 0 to 3 and currentTab never becomes DeedsTab.
    internal static readonly string[] TabNames = { "SKILLS", "STATS", "DOMAINS", "RUNES", "DEEDS" };
    internal const int RunesTab = 3, DeedsTab = 4;
    readonly Button[] tabs = new Button[TabNames.Length];
    readonly Image[] underlines = new Image[TabNames.Length];
    readonly TMP_Text[] tabLabels = new TMP_Text[TabNames.Length];
    readonly GMMenuButton[] footer = new GMMenuButton[3];
    readonly List<Entry> entries = new();
    GMMenuStyle style;
    GMRunesScreen runes;
    RectTransform window, body, dialog, dialogShade;
    CanvasGroup interaction;
    TMP_Text header, quitCopy;
    internal static readonly Vector2 BuildWindowSize = new(1360, 912);
    GMMenuButton roadBack;
    Action backToRoad;
    internal bool RoadOpen => backToRoad != null;
    bool OnMarchMap => RoadOpen || (GM.I && GM.I.MarchPaused);
    GMMenuButton keepPlaying, confirmQuit;
    ScrollRect details;
    int currentTab, opened, focused = -1, hovered = -1, footerFocus = -1, firstItem;
    float nextMove;
    RectTransform belt, hiddenObjective;
    Vector2 beltPivot, beltPosition;
    Vector3 beltScale;
    bool suspended, dialogOpen, stickRepeating, resumeQueued, quitting;

    sealed class Entry
    {
        internal RectTransform rect;
        internal Image edge, wash;
        internal GMDomainBanner banner;
        internal Action detail;
        internal ScrollRect list;
        internal int rune;
    }

    public void Wire()
    {
        if (style != null || !Application.isPlaying || !root) return;
        style = new GMMenuStyle(root, buildWindow: true);
        var oldMenu = transform.Find("Panel_Menu");
        if (oldMenu) oldMenu.gameObject.SetActive(false);
        if (sheet) sheet.gameObject.SetActive(false);

        var shade = Node(transform, "Pause shade", 0, 0, 0, 0);
        Stretch(shade);
        style.Shade(shade);
        window = style.DressedWindow(shade, "Pause window", BuildWindowSize);
        float marginY = (1080 - BuildWindowSize.y) / 2;
        style.FrameOrnaments(window, 74, 280, marginY, 280, marginY, crest: 100, foot: false);
        interaction = window.gameObject.AddComponent<CanvasGroup>();
        style.Label(window, "YOUR BUILD", 32, 10, 408, 56, 34, GMUITheme.Current.Heading, heading: true).margin = new Vector4(6, 0, 0, 0);
        header = RightLabel(window, "", 924, 22, 400, 32, Parchment, 22);
        var rail = Node(window, "Tabs", 36, 68, 744, 44);
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            string name = System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(TabNames[i].ToLowerInvariant());
            var tab = Node(rail, TabNames[i], i * TabStep, 0, TabWidth, 44);
            Hit(tab);
            tabs[i] = tab.gameObject.AddComponent<Button>();
            tabs[i].transition = Selectable.Transition.None;
            tabs[i].navigation = new Navigation { mode = Navigation.Mode.None };
            tabs[i].onClick.AddListener(() => SelectTab(index));
            tabLabels[i] = style.Label(tab, name, 0, 0, TabWidth, 40, 22, Muted, center: true, heading: true);
            underlines[i] = Picture(tab, null, 0, 41, TabWidth, 3, GMUITheme.Current.Selection);
        }
        armoury = tabs[RunesTab];
        style.Dress(window, Piece.CardRule, 36, 114, 1288, 2, Bronze, stretch: true);
        Picture(window, null, 811, 128, 2, 672, WithAlpha(Bronze, .4f));
        const float footerTop = 808;
        body = Node(window, "Pause tab body", 0, 0, BuildWindowSize.x, footerTop);
        runes = GMRunesScreen.Create(root, window, true, Resume);
        var footerRow = Node(window, "Build footer", 36, footerTop, 1288, BuildWindowSize.y - footerTop - 24);
        style.Dress(footerRow, Piece.CardRule, 0, 0, footerRow.rect.width, 2, Bronze, stretch: true);
        const float buttonHeight = 48;
        float buttonTop = 2 + (footerRow.rect.height - 2 - buttonHeight) / 2;
        footer[0] = style.Button(footerRow, "RESUME", 0, buttonTop, 280, Resume, buttonHeight, icon: Piece.Resume);
        footer[1] = style.Button(footerRow, "OPTIONS", 304, buttonTop, 180, root.OpenOptions, buttonHeight);
        footer[2] = style.Button(footerRow, "QUIT TO TITLE", 1058, buttonTop, 230, OpenQuit, buttonHeight);
        roadBack = style.Button(footerRow, "Back to the road", 0, buttonTop, 280, Resume, buttonHeight, icon: Piece.Back);
        roadBack.gameObject.SetActive(false);

        keepPlaying = style.DressedQuitDialog(shade, root.canvas, "QUIT TO TITLE", QuitMessage,
            "KEEP PLAYING", Piece.Resume, CloseQuit, Quit, out dialogShade, out confirmQuit);
        dialog = (RectTransform)keepPlaying.transform.parent;
        quitCopy = dialog.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(label => label.text == QuitMessage);
        dialogShade.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        Wire();
        if (!window) return;
        opened = Time.frameCount;
        currentTab = 0;
        if (!OnMarchMap)
        {
            LiftBelt();
            if (root.battle && root.battle.goalPlate && root.battle.goalPlate.gameObject.activeSelf)
            {
                hiddenObjective = root.battle.goalPlate;
                hiddenObjective.gameObject.SetActive(false);
            }
        }
        Refresh();
    }

#if GM_DEBUG || DEVELOPMENT_BUILD
    internal void MockTab(int tab, int entry = -1)
    {
        ConfigureRoad(OnMarchMap);
        interaction.blocksRaycasts = false;
        runes.MockInput = true;
        SelectTab(tab);
        if (entry >= 0) Focus(entry);
    }

    internal GMRunesScreen MockRunes => runes;
#endif

    void OnDisable()
    {
        if (!window) return;
        ClearHighlights();
        details = null;
        RestoreBelt();
        if (hiddenObjective) hiddenObjective.gameObject.SetActive(true);
        hiddenObjective = null;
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
        foreach (var button in footer) button.gameObject.SetActive(!road);
        roadBack.gameObject.SetActive(road);
        runes.AllowRoadEdits(road);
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
        UpdateHeroLine();
        SelectTab(currentTab);
    }

    void UpdateHeroLine()
    {
        var campaign = GM.I ? GM.I.campaign : null;
        string hero = HeroDisplayName(campaign?.look);
        header.text = hero + " · " + Ink($"Level {GameState.Level}", Bronze);
        header.enableAutoSizing = true;
        header.fontSizeMin = 16;
    }

    // Five tabs share the 744-wide rail (was four at 180 / 188).
    const float TabWidth = 140, TabStep = 148;

    /// The DEEDS tab: the pause menu steps back while the DEEDS page is open and keeps the tab it was on.
    void OpenDeeds()
    {
        if (GMDeedsScreen.IsOpen || !root || quitting || dialogOpen) return;
        Suspend(true);
        root.OpenDeeds(null, () => { if (this && window) Suspend(false); });
    }

    internal void SelectTab(int index)
    {
        if (index == DeedsTab)
        {
            OpenDeeds();
            return;
        }
        ClearFocus();
        currentTab = index;
        PaintActiveTab(!suspended && !resumeQueued);
        runes.gameObject.SetActive(false);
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
        for (int i = 0; i < tabs.Length; i++)
        {
            bool selected = show && i == currentTab;
            underlines[i].enabled = selected;
            tabLabels[i].color = selected ? Gold : Muted;
        }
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
        foreach (var entry in entries)
        {
            if (entry.edge) entry.edge.enabled = false;
            if (entry.wash) entry.wash.enabled = false;
        }
        if (runes && runes.isActiveAndEnabled) runes.FocusInPause(-1);
        if (details && currentTab != RunesTab) ClearChildren(details.content);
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
        if (quitCopy) quitCopy.text = OnMarchMap ? "Return to the title screen?" : QuitMessage;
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
            if (back && RoadOpen && currentTab == RunesTab && runes.RuneHeld) runes.DropHeldRune();
            else Resume();
            return;
        }
        if (RoadOpen && currentTab != RunesTab && key?.gKey.wasPressedThisFrame == true) { SelectTab(RunesTab); return; }
        int step = key?.qKey.wasPressedThisFrame == true || pad?.leftShoulder.wasPressedThisFrame == true ? -1 :
            key?.eKey.wasPressedThisFrame == true || pad?.rightShoulder.wasPressedThisFrame == true ? 1 : 0;
        int direct = key?.digit1Key.wasPressedThisFrame == true ? 0 : key?.digit2Key.wasPressedThisFrame == true ? 1 :
            key?.digit3Key.wasPressedThisFrame == true ? 2 : key?.digit4Key.wasPressedThisFrame == true ? 3 :
            key?.digit5Key.wasPressedThisFrame == true ? DeedsTab : -1;
        if (step != 0 || direct >= 0)
        {
            int next = step != 0 ? (currentTab + step + tabs.Length) % tabs.Length : direct;
            if (next != currentTab) SelectTab(next);
            return;
        }
        if (RoadOpen && currentTab == RunesTab) return;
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
            if (entries[i].wash) entries[i].wash.enabled = active;
            if (entries[i].banner) entries[i].banner.Highlight(active);
        }
        if (currentTab == RunesTab)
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

    void AddEntry(RectTransform rect, Action detail, ScrollRect list = null, GMDomainBanner banner = null)
    {
        int index = entries.Count;
        Image edge = null, wash = null;
        if (!banner)
        {
            var background = Node(rect, "Selection wash", 0, 0, rect.rect.width, rect.rect.height);
            wash = background.gameObject.AddComponent<GMSelectionWash>();
            wash.color = WithAlpha(GMUITheme.Current.Selection, .22f);
            wash.raycastTarget = false;
            wash.transform.SetAsFirstSibling();
            edge = Picture(rect, null, 0, 0, 3, rect.rect.height, GMUITheme.Current.Selection);
            edge.enabled = wash.enabled = false;
            style.Dress(rect, Piece.Rule, 0, rect.rect.height - 1, rect.rect.width, 1, WithAlpha(Bronze, .35f), stretch: true);
        }
        entries.Add(new Entry { rect = rect, edge = edge, wash = wash, detail = detail, list = list, banner = banner });
        Hit(rect);
        Hook(rect, EventTriggerType.PointerClick, data =>
        {
            if (!suspended && !dialogOpen && ((PointerEventData)data).button == PointerEventData.InputButton.Left) Focus(index);
        });
        if (list)
        {
            Hook(rect, EventTriggerType.Scroll, e => list.OnScroll((PointerEventData)e));
            Hook(rect, EventTriggerType.BeginDrag, e => list.OnBeginDrag((PointerEventData)e));
            Hook(rect, EventTriggerType.Drag, e => list.OnDrag((PointerEventData)e));
            Hook(rect, EventTriggerType.EndDrag, e => list.OnEndDrag((PointerEventData)e));
        }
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
            if (currentTab == 0) focused = index;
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

internal sealed class GMSelectionWash : Image
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        base.OnPopulateMesh(mesh);
        var vertex = UIVertex.simpleVert;
        var rect = GetPixelAdjustedRect();
        for (int i = 0; i < mesh.currentVertCount; i++)
        {
            mesh.PopulateUIVertex(ref vertex, i);
            float fade = 1 - Mathf.InverseLerp(rect.xMin, rect.xMax, vertex.position.x);
            vertex.color.a = (byte)Mathf.RoundToInt(vertex.color.a * fade);
            mesh.SetUIVertex(vertex, i);
        }
    }
}
