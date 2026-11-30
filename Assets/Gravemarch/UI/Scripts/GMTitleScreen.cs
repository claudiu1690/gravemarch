using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static GMMenuStyle;

/// Gravemarch UI: the title menu. Continue (only when GameState.HasSave), New game, Options, Credits, Quit.
public class GMTitleScreen : MonoBehaviour
{
    public Button continueGame, newGame, options, credits, quit;
    public GMUIRoot root;
    public float top = -230f, stepFive = 190f, stepFour = 215f;
    bool wired;
    int shownState = -1;
    RectTransform ironPanel, quitShade;
    CanvasGroup menuInput;
    Button keepPlaying;
    int quitOpened;

    void BuildIronMenu()
    {
        var oldPanel = transform.Find("Panel_Menu");
        if (oldPanel) oldPanel.gameObject.SetActive(false);
        var style = new GMMenuStyle(root);
        var layout = Node(transform, "Title layout", 0, 0, 1920, 1080);
        layout.anchorMin = layout.anchorMax = layout.pivot = Vector2.one * .5f;
        layout.anchoredPosition = Vector2.zero;
        FitMenu(layout, root.canvas);
        ironPanel = style.Panel(layout, "Main menu", 94, 206, 520, 560);
        menuInput = ironPanel.gameObject.AddComponent<CanvasGroup>();
        continueGame = MainButton("CONTINUE", true);
        newGame = MainButton("NEW GAME");
        options = MainButton("OPTIONS");
        credits = MainButton("CREDITS");
        quit = MainButton("QUIT");
        shownState = -1;

        var logo = transform.Find("Label_Logo")?.GetComponent<TMP_Text>();
        if (logo)
        {
            logo.transform.SetParent(layout, false);
            logo.fontSize = 200; // Original logo size in the 1920 × 1080 reference space.
            logo.alignment = TextAlignmentOptions.MidlineLeft;
            logo.textWrappingMode = TextWrappingModes.NoWrap;
            GMBuildSheet.TL(logo.rectTransform, 730, 94, 1140, 260);
            logo.margin = new Vector4(20, 0, 0, 0);
        }

        var dialog = style.Dialog(transform, "QUIT GAME", "Close Gravemarch?", out quitShade);
        FitMenu(dialog, root.canvas);
        keepPlaying = style.Button(dialog, "KEEP PLAYING", 100, 269, 270, CloseQuit);
        var confirm = style.Button(dialog, "QUIT GAME", 390, 269, 270, Application.Quit);
        Navigate(keepPlaying, null, confirm, null, null);
        Navigate(confirm, keepPlaying, null, null, null);
        quitShade.gameObject.SetActive(false);

        Button MainButton(string caption, bool primary = false) =>
            style.Button(ironPanel, caption, 50, 0, 420, () => { }, height: 72, primary: primary);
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
        if (options) options.onClick.AddListener(() => root.OpenOptions());
        if (credits) credits.onClick.AddListener(() => root.OpenCredits());
        if (quit) quit.onClick.AddListener(OpenQuit);
    }

    void OnEnable() { Refresh(); }
    void OnDisable() { CloseQuit(); }

    void Update()
    {
        Refresh();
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
        var items = new[] { continueGame, newGame, options, credits, quit };
        if (ironPanel)
        {
            float row = state == 1 ? 60 : 106;
            Button previous = null;
            for (int i = state == 1 ? 0 : 1; i < items.Length; i++)
            {
                var button = items[i];
                GMBuildSheet.TL((RectTransform)button.transform, 50, row, 420, 72);
                Navigate(button, null, null, previous, i + 1 < items.Length ? items[i + 1] : null);
                previous = button;
                row += 92;
            }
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
