using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// Gravemarch UI: the level-up choice. Three cards from GameEvents.LevelUpOffered; answer with GameRequests.ChooseCard.
/// The cards pop up one after another on UNSCALED time (the game sets timeScale to 0 here).
public class GMLevelUpScreen : MonoBehaviour
{
    public GMCard[] cards = new GMCard[0];
    public TMP_Text heading, legend;
    [Header("Header (round 17)")]
    public TMP_Text caption;              // "LEVEL UP", centred on the diamond's centre line by its drawn letters
    [Header("Round 21: choices that are not a level-up (GameState.ChoiceKind)")]
    public GameObject choicePlate;        // replaces the level diamond for the altar and the guard call
    public TMP_Text choiceTitle, choiceLine;
    string shownKind = null;
    [Header("Round 26: the Arena's banked pickers")]
    public GameObject queuedPlate;        // "2 more cards" beside the level diamond while more pickers wait
    public TMP_Text queuedLabel;
    int shownQueued = -1;
    public Vector2 captionHome;
    public RectTransform badge;           // the level diamond; the number is centred on it by its drawn digits
    public GameObject debugCross;         // harness only
    public float stagger = 0.11f;
    int count;
    float t;

    public void Show(List<CardView> offered)
    {
        count = offered != null ? Mathf.Min(offered.Count, cards.Length) : 0;
        for (int i = 0; i < cards.Length; i++)
        {
            if (!cards[i]) continue;
            cards[i].Set(i < count ? offered[i] : null, i);
            // two cards (the guard call) or one sit centred; only x changes, the height is always the built one (round 22)
            cards[i].PlaceX((i - (count - 1) * 0.5f) * 1130f);
        }
#if GM_SANDBOX
        if (caption && Gravemarch.Core.MarchRun.Active)
            caption.text = Gravemarch.Core.MarchRun.BreakCard ? "WAVE PICK" : "LEVEL UP";
#endif
        SetLevel(GameState.Level);
        Choice();
        Queued();
        if (legend) legend.text = BuildLegend(offered);
        t = 0f;
        Evaluate(0f);
    }

    /// The altar's pacts and the lord's guard call come through the same cards; the header says which it is.
    void Choice()
    {
        string k = GameState.ChoiceKind ?? "";
        shownKind = k;
        bool on = k == "gift" || k == "altar" || k == "guard" || k == "wager";
        if (choicePlate && choicePlate.activeSelf != on) choicePlate.SetActive(on);
        if (badge && badge.gameObject.activeSelf == on) badge.gameObject.SetActive(!on);
        if (caption && caption.gameObject.activeSelf == on) caption.gameObject.SetActive(!on);
        if (!on) return;
        if (choiceTitle) choiceTitle.text = k == "gift" ? "Shrine gift" : k == "altar" ? "The Altar" : k == "wager" ? "Wager" : "The Guard";
        if (choiceLine) choiceLine.text = k == "gift" ? "Choose one gift." : k == "altar" ? "Choose a pact, or walk away."
            : k == "wager" ? "Take a curse until the Arena ends for richer spoils from the Champion, or refuse. Dying loses the wagered loot."
            : "Call the guard for a harder last minute, or let them sleep.";
    }

    /// Round 26: in an Arena the levels earned in a wave are paid in the break, one picker after another. While more
    /// pickers wait after this one, a plain line beside the level diamond says how many ("2 more cards").
    void Queued()
    {
        int n = GMArena.IsArena && string.IsNullOrEmpty(GameState.ChoiceKind) ? GMArena.QueuedPicks : 0;
        shownQueued = n;
        bool on = n > 0;
        if (queuedPlate && queuedPlate.activeSelf != on) queuedPlate.SetActive(on);
        if (on && queuedLabel) queuedLabel.text = GMArena.MoreCards(n);
    }

    /// The level number in the diamond, centred by its glyphs (so 1, 9, 14 and 100 all sit in the middle).
    public void SetLevel(int level)
    {
        if (heading) { heading.text = level.ToString(); GMUIStyle.CentreInk(heading, Vector2.zero); }
        if (caption) GMUIStyle.CentreInk(caption, captionHome);
    }

    /// Places every card at time t of the pop-up (the screenshot harness calls this directly).
    public void Evaluate(float time)
    {
        t = time;
        for (int i = 0; i < cards.Length; i++)
            if (cards[i] && cards[i].gameObject.activeSelf) cards[i].SetAnim(time - i * stagger);
    }

    /// The legend explains exactly what is on the cards in front of the player: the kinds offered, and what the colour means.
    static string BuildLegend(List<CardView> offered)
    {
        var sb = new System.Text.StringBuilder();
        var seen = new HashSet<string>();
        if (offered != null)
            foreach (var c in offered)
            {
                if (c == null) continue;
                string tag = GMCard.CardTag(c);
                if (!seen.Add(tag)) continue;
                if (sb.Length > 0) sb.Append("     ");
                sb.Append("<color=").Append(GMUIStyle.Hex(GMUIStyle.TagColor(tag == "CAPSTONE" ? "MASTERY" : tag))).Append(">").Append(tag).Append("</color>  ").Append(tag == "CAPSTONE" ? "A major skill upgrade." : GMUIStyle.TagGloss(tag));
            }
        if (!string.IsNullOrEmpty(GameState.ChoiceKind)) return sb.ToString();   // pacts and the guard call are not Domain cards
        if (offered != null && offered.Exists(c => c != null && c.kind != CardKind.Boon && c.kind != CardKind.Keystone && !GMSkillStats.Neutral(c)))
            sb.Append("\nCards tied to a Domain show its name at the bottom.");
        return sb.ToString();
    }

    void OnEnable() { t = 0f; Evaluate(0f); }
    void LateUpdate()
    {
        if ((GameState.ChoiceKind ?? "") != shownKind) Choice();
        int q = GMArena.IsArena && string.IsNullOrEmpty(GameState.ChoiceKind) ? GMArena.QueuedPicks : 0;
        if (q != shownQueued) Queued();
    }

    static void ChooseShortcut(int index)
    {
        Gravemarch.Core.GMAudioButton.Click();
        GameRequests.ChooseCard?.Invoke(index);
    }

    void Update()
    {
        if (t < 2f) Evaluate(t + Time.unscaledDeltaTime);
        if (t < 0.4f) return;      // no accidental pick while the cards are still rising
        var kb = Keyboard.current;
        if (kb == null) return;
        if (count > 0 && kb.digit1Key.wasPressedThisFrame) ChooseShortcut(0);
        else if (count > 1 && kb.digit2Key.wasPressedThisFrame) ChooseShortcut(1);
        else if (count > 2 && kb.digit3Key.wasPressedThisFrame) ChooseShortcut(2);
    }
}
