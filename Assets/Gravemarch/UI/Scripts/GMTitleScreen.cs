using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static GMMenuDressingArt;
using static GMMenuStyle;

/// Gravemarch UI: the title menu. Continue (only when GameState.HasSave), New game, Deeds, Options, Credits, Quit.
public class GMTitleScreen : MonoBehaviour
{
    public Button continueGame, newGame, options, credits, quit;
    // Deeds + Setups A5 (18 Dec): DEEDS between NEW GAME and OPTIONS, with the new-Deed dot while a Deed is unread.
    Button deeds;
    GameObject deedsPip;
    internal bool DeedsPipShown => deedsPip && deedsPip.activeSelf;
    const float PanelTop = 213; // 49 higher than before, so the six-button panel stays clear of the bottom edge
    public GMUIRoot root;
    public float top = -230f, stepFive = 190f, stepFour = 215f;
    bool wired;
    static bool testPressed;
    internal static readonly bool TestNewGame = System.Array.Exists(System.Environment.GetCommandLineArgs(),
        arg => string.Equals(arg, "-titlenewgame", System.StringComparison.OrdinalIgnoreCase));
    int shownState = -1;
    RectTransform ironPanel, quitShade, panelShadow;
    CanvasGroup menuInput;
    Button keepPlaying;
    GMMenuButton[] main;
    GMMenuButton focused;
    GMSelectMark marker;
    TMP_Text saveSummary;
    int quitOpened;
    const float MainWidth = 392, ButtonLeft = (520 - MainWidth) / 2;

    void BuildIronMenu()
    {
        var oldPanel = transform.Find("Panel_Menu");
        if (oldPanel) oldPanel.gameObject.SetActive(false);
        var oldRule = transform.Find("SPR_Rule");
        if (oldRule) oldRule.gameObject.SetActive(false);
        var oldVignette = root.menuBackdrop ? root.menuBackdrop.transform.Find("SPR_Vignette") : null;
        if (oldVignette) oldVignette.gameObject.SetActive(false);
        var style = new GMMenuStyle(root);
        var layout = Node(transform, "Title layout", 0, 0, 1920, 1080);
        layout.anchorMin = layout.anchorMax = layout.pivot = Vector2.one * .5f;
        layout.anchoredPosition = Vector2.zero;
        FitMenu(layout, root.canvas);
        var vignette = style.Dress(layout, Piece.Vignette, 0, 0, 1920, 1080, WithAlpha(TitleShade, .45f), stretch: true);
        Stretch(vignette.rectTransform);
        style.Dress(layout, Piece.Gradient, 0, 0, 820, 1080, WithAlpha(TitleShade, .78f), stretch: true);
        var shadow = style.Dress(layout, Piece.Cloth, 98, PanelTop - 2, 544, 774, new Color(0, 0, 0, .55f), stretch: true);
        shadow.sprite = style.Art.oak;
        shadow.type = Image.Type.Sliced;
        shadow.pixelsPerUnitMultiplier = 2;
        panelShadow = shadow.rectTransform;
        ironPanel = style.DressedWindow(layout, "Main menu", new Vector2(520, 750));
        GMBuildSheet.TL(ironPanel, 110, PanelTop, 520, 750);
        style.FrameOrnaments(ironPanel, 72, 110, PanelTop, 1290, 1080 - PanelTop - 750, crest: 200, skulls: true, ink: Brass);
        style.BrassRule(ironPanel, 260, 132, 340);
        menuInput = ironPanel.gameObject.AddComponent<CanvasGroup>();
        main = new[] { MainButton("CONTINUE", Piece.Flag), MainButton("NEW GAME", Piece.NewGame), MainButton("DEEDS", Piece.Trophy),
            MainButton("OPTIONS", Piece.Settings), MainButton("CREDITS", Piece.Scroll), MainButton("QUIT", Piece.Quit) };
        continueGame = main[0];
        newGame = main[1];
        deeds = main[2];
        options = main[3];
        credits = main[4];
        quit = main[5];
        var pip = Node((RectTransform)deeds.transform, "New Deed", MainWidth - 64, 24, 24, 24);
        GMDeedsScreen.Pip(pip, 3, 3, 18);
        deedsPip = pip.gameObject;
        saveSummary = style.Label(continueGame.transform, "", TextPadding, 29, MainWidth - 2 * TextPadding, 30,
            CaptionSize, Muted, center: true, name: "Checkpoint summary");
        saveSummary.textWrappingMode = TextWrappingModes.NoWrap;
        marker = style.SelectionMark(ironPanel, MainWidth, 72, arrows: true);
        // 2026-12-11 owner cleanup: title navigation uses focus without an input legend.
        var version = style.Label(layout, Application.version, 1510, 1018, 386, 38, CaptionSize, Muted);
        version.alignment = TextAlignmentOptions.MidlineRight;
        shownState = -1;

        var logoArt = style.Dressing ? style.Dressing.TitleLogo : null;
        var logo = transform.Find("Label_Logo")?.GetComponent<TMP_Text>();
        if (logoArt)
        {
            // 2026-12-05: the picture logo (sword and gravestone over GRAVEMARCH) replaces the text wordmark.
            // 1100 wide (57% of 1920), centred where the wordmark was (x 1270), the sword tip 40 below the top edge,
            // and clear of the menu column (x 110 to 630).
            if (logo) logo.gameObject.SetActive(false);
            var picture = Node(layout, "Title logo", 720, 40, 1100, 1100 * logoArt.rect.height / logoArt.rect.width);
            var image = picture.gameObject.AddComponent<Image>();
            image.sprite = logoArt;
            image.preserveAspect = true;
            image.raycastTarget = false;
            logo = null;
        }
        var header = Node(layout, "Wordmark header", 700, 84, 1140, 300);
        if (logo)
        {
            logo.transform.SetParent(header, false);
            logo.fontSize = logo.fontSizeMax = 200;
            logo.fontSizeMin = 100;
            logo.enableAutoSizing = true;
            logo.alignment = TextAlignmentOptions.Midline;
            logo.textWrappingMode = TextWrappingModes.NoWrap;
            GMBuildSheet.TL(logo.rectTransform, 0, 0, header.rect.width, 264);
            logo.margin = Vector4.zero;
        }
        // the brass rule sits under the wordmark (under the picture logo when it is shown)
        float ruleY = logoArt ? 40 + 1100 * logoArt.rect.height / logoArt.rect.width + 18 - 84 : 272;
        style.BrassRule(header, header.rect.width / 2, ruleY, 760);

        keepPlaying = style.DressedQuitDialog(transform, root.canvas, "QUIT GAME", "Close Gravemarch?",
            "KEEP PLAYING", Piece.Resume, CloseQuit, Application.Quit, out quitShade, out _);
        quitShade.gameObject.SetActive(false);

        GMMenuButton MainButton(string caption, Piece icon)
        {
            var button = style.Button(ironPanel, caption, ButtonLeft, 0, MainWidth, () => { },
                height: 72, icon: icon, verticalMenu: true);
            // review R3 (2026-12-09): only the stock title prefab needs this legacy pointer selection.
            if (!button.UsesPlate)
                Hook((RectTransform)button.transform, EventTriggerType.PointerEnter, _ =>
                {
                    if (!quitShade || !quitShade.gameObject.activeSelf) button.Select();
                });
            return button;
        }
    }

    internal RectTransform QuitDialog => quitShade;

    void OpenQuit()
    {
        if (!quitShade) { Application.Quit(); return; }
        menuInput.interactable = menuInput.blocksRaycasts = false;
        quitOpened = Time.frameCount;
        quitShade.gameObject.SetActive(true);
        keepPlaying.Select();
    }

    internal void CloseQuit()
    {
        if (!quitShade || !quitShade.gameObject.activeSelf) return;
        quitShade.gameObject.SetActive(false);
        menuInput.interactable = menuInput.blocksRaycasts = true;
        if (isActiveAndEnabled) quit.Select();
    }

    public void Wire()
    {
        if (wired) return;
        if (Application.isPlaying && root) BuildIronMenu();
        wired = true;
        if (continueGame) continueGame.onClick.AddListener(() => GameRequests.ContinueGame?.Invoke());
        if (newGame) newGame.onClick.AddListener(() => GameRequests.StartNewGame?.Invoke());
        if (deeds) deeds.onClick.AddListener(() => root.OpenDeeds());
        if (options) options.onClick.AddListener(() => root.OpenOptions());
        if (credits) credits.onClick.AddListener(() => root.OpenCredits());
        if (quit) quit.onClick.AddListener(OpenQuit);
    }

    void OnEnable() { shownState = -1; Refresh(); RefreshDeedsPip(); }

    void RefreshDeedsPip()
    {
        if (deedsPip) deedsPip.SetActive(DeedsStore.UnreadCount > 0);
    }
    void OnDisable() { CloseQuit(); }

    void Update()
    {
        if (root && root.HeroTravelCovered) return;
        Refresh();
        if (TestNewGame && !testPressed && wired && GameState.Flow == FlowState.Title &&
            GM.I && !GM.I.LoadingScene && GameState.HasSave && Campaign.SavePathOverride != null && newGame && newGame.IsInteractable())
        {
            testPressed = true;
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)newGame.transform;
            var canvas = newGame.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var system = EventSystem.current;
            if (system)
            {
                var pointer = new PointerEventData(system) {
                    position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center))
                };
                var hits = new System.Collections.Generic.List<RaycastResult>();
                system.RaycastAll(pointer, hits);
                if (hits.Count == 0 || hits[0].gameObject.GetComponentInParent<Button>() != newGame)
                    Debug.LogError("[Title] New Game mouse hit: " + (hits.Count == 0 ? "none" : hits[0].gameObject.name));
            }
            else Debug.LogError("[Title] New Game has no EventSystem.");
            newGame.onClick.Invoke();
            return;
        }
        if (marker && !quitShade.gameObject.activeSelf)
        {
            var system = EventSystem.current;
            var selection = system && system.currentSelectedGameObject ?
                system.currentSelectedGameObject.GetComponent<GMMenuButton>() : null;
            if (!selection || System.Array.IndexOf(main, selection) < 0 || !selection.isActiveAndEnabled)
            {
                selection = main[shownState == 1 ? 0 : 1];
                selection.Select();
            }
            if (focused != selection)
            {
                if (focused) focused.SetPicked(false);
                focused = selection;
                focused.SetPicked(true);
            }
            if (marker) marker.Follow((RectTransform)focused.transform);
        }
        if (quitShade && quitShade.gameObject.activeSelf && Time.frameCount > quitOpened &&
            (Keyboard.current?.escapeKey.wasPressedThisFrame == true || Gamepad.current?.buttonEast.wasPressedThisFrame == true))
            CloseQuit();
    }

    /// Shows Continue above New Game when there is a save, and spaces the items evenly either way.
    public void Refresh()
    {
        int state = GameState.HasSave ? 1 : 0;
        if (state == shownState) return;
        shownState = state;
        if (continueGame) continueGame.gameObject.SetActive(state == 1);
        var items = new[] { continueGame, newGame, deeds, options, credits, quit };
        if (ironPanel)
        {
            float row = 166;
            float panelHeight = state == 1 ? 750 : 652;
            ironPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, panelHeight);
            panelShadow.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, panelHeight + 24);
            var summary = state == 1 ? Campaign.TitleSaveSummary() : "";
            saveSummary.text = summary;
            saveSummary.gameObject.SetActive(summary.Length != 0);
            main[0].SetLabelTop(summary.Length == 0 ? 0 : -13);
            Button previous = null;
            for (int i = state == 1 ? 0 : 1; i < items.Length; i++)
            {
                var button = items[i];
                GMBuildSheet.TL((RectTransform)button.transform, ButtonLeft, row, MainWidth, 72);
                Navigate(button, null, null, previous, i + 1 < items.Length ? items[i + 1] : null);
                previous = button;
                row += 98;
            }
            if (focused) focused.SetPicked(false);
            focused = main[state == 1 ? 0 : 1];
            focused.SetPicked(true);
            focused.Select();
            if (marker) marker.Follow((RectTransform)focused.transform);
            return;
        }
        float step = state == 1 ? stepFive : stepFour;
        float y = state == 1 ? top : top - 60f;
        foreach (var b in items)
        {
            if (!b || !b.gameObject.activeSelf) continue;
            var rt = (RectTransform)b.transform;
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
            y -= step;
        }
    }
}
