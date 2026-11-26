using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI: the title menu. Continue (only when GameState.HasSave), New game, Options, Credits, Quit.
public class GMTitleScreen : MonoBehaviour
{
    public Button continueGame, newGame, options, credits, quit;
    public GMUIRoot root;
    public float top = -230f, stepFive = 190f, stepFour = 215f;
    bool wired;
    int shownState = -1;

    public void Wire()
    {
        if (wired) return;
        wired = true;
        if (continueGame) continueGame.onClick.AddListener(() => GameRequests.ContinueGame?.Invoke());
        if (newGame) newGame.onClick.AddListener(() => GameRequests.StartNewGame?.Invoke());
        if (options) options.onClick.AddListener(() => root.OpenOptions());
        if (credits) credits.onClick.AddListener(() => root.OpenCredits());
        if (quit) quit.onClick.AddListener(Application.Quit);
    }

    void OnEnable() { Refresh(); }
    void Update() { Refresh(); }

    /// Shows Continue above New Game when there is a save, and spaces the items evenly either way.
    public void Refresh()
    {
        int state = GameState.HasSave ? 1 : 0;
        if (state == shownState) return;
        shownState = state;
        if (continueGame) continueGame.gameObject.SetActive(state == 1);
        var items = new[] { continueGame, newGame, options, credits, quit };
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
