using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI (round 19): "Spoils" after a battle (gear brief section 6). Every piece found lies face down and turns
/// over one at a time (about 0.4 s each), the frame lighting in its rarity. Each piece offers "Equip" and "To the stash";
/// a small arrow marks a piece better than the worn one, "New" one never owned. A vault shows three face up under
/// "Choose one to keep". Runs on unscaled time over the result screen.
public class GMSpoils : MonoBehaviour
{
    public RectTransform[] slots = new RectTransform[4];        // each holds a card and its back
    public GMItemCard[] cards = new GMItemCard[4];
    public GameObject[] backs = new GameObject[4];
    public Button[] equipButtons = new Button[4], stashButtons = new Button[4], keepButtons = new Button[4];
    public TMP_Text[] statusLabels = new TMP_Text[4];
    public TMP_Text title, subtitle;
    public TMP_Text[] fullLabels = new TMP_Text[4];      // "Stash full: salvage a piece first"
    public TMP_Text[] compareLabels = new TMP_Text[4];   // "Compared with your Marshal's Longsword, Tempered"
    public Button done;
    public CanvasGroup group;

    readonly List<GMGearItem> items = new List<GMGearItem>();
    bool chooseOne, wired;
    int chosen = -1;
    float t;
    readonly string[] status = new string[4];

    public void Wire()
    {
        if (wired) return; wired = true;
        for (int i = 0; i < 4; i++)
        {
            int k = i;
            if (equipButtons[i]) equipButtons[i].onClick.AddListener(() => { if (k < items.Count) { GMGear.Request("Equip", items[k].id); status[k] = "On your hero now"; Layout(); } });
            if (stashButtons[i]) stashButtons[i].onClick.AddListener(() => { if (k < items.Count) { GMGear.Request("ToStash", items[k].id); status[k] = "In the stash"; Layout(); } });
            if (keepButtons[i]) keepButtons[i].onClick.AddListener(() => { if (chosen < 0) { chosen = k; GMGear.Request("ChooseSpoil", k); status[k] = "Kept"; Layout(); } });
        }
        if (done) done.onClick.AddListener(() => gameObject.SetActive(false));
    }

    /// From GameEvents.SpoilsOffered (any list of GearView) through GMGear.Hook.
    public void ShowObjects(object views, bool chooseOneOfThem)
    {
        var l = new List<GMGearItem>();
        if (views is IEnumerable e) foreach (var o in e) { var g = GMGear.Item(o); if (g != null) l.Add(g); }
        Show(l, chooseOneOfThem);
    }

    public void Show(List<GMGearItem> found, bool chooseOneOfThem)
    {
        Wire();
        items.Clear(); if (found != null) items.AddRange(found);
        chooseOne = chooseOneOfThem; chosen = -1; t = 0f;
        for (int i = 0; i < 4; i++) status[i] = "";
        gameObject.SetActive(items.Count > 0);
        if (items.Count == 0) return;
        var worn = GMGear.Worn();
        int n = Mathf.Min(4, items.Count);
        float w = 640f, gap = 60f, x0 = -(n * w + (n - 1) * gap) * 0.5f + w * 0.5f;
        for (int i = 0; i < 4; i++)
        {
            bool on = i < n;
            if (slots[i]) { slots[i].gameObject.SetActive(on); if (on) slots[i].anchoredPosition = new Vector2(x0 + i * (w + gap), slots[i].anchoredPosition.y); }
            if (on && cards[i]) { cards[i].Set(items[i], null); var cg = cards[i].GetComponent<CanvasGroup>(); if (cg) cg.alpha = 1f; }
            if (i < compareLabels.Length && compareLabels[i]) compareLabels[i].gameObject.SetActive(false);
        }
        if (title) title.text = chooseOne ? "Choose one to keep" : "Spoils";
        if (subtitle) subtitle.text = chooseOne ? "The vault holds three pieces. The other two stay behind." : n == 1 ? "One piece found in this battle." : n + " pieces found in this battle.";
        Layout();
        Evaluate(0f);
    }

    void Layout()
    {
        for (int i = 0; i < 4; i++)
        {
            bool on = i < items.Count;
            bool handled = status[i].Length > 0;
            if (equipButtons[i]) equipButtons[i].gameObject.SetActive(on && !chooseOne && !handled);
            if (stashButtons[i]) stashButtons[i].gameObject.SetActive(on && !chooseOne && !handled);
            if (keepButtons[i]) keepButtons[i].gameObject.SetActive(on && chooseOne && chosen < 0);
            if (statusLabels[i]) { statusLabels[i].gameObject.SetActive(on && handled); statusLabels[i].text = status[i]; }
            if (cards[i]) { var g = cards[i].GetComponent<CanvasGroup>(); if (g) g.alpha = 1f; }   // never faded (owner, round 21)
            if (chooseOne && chosen >= 0 && i != chosen && statusLabels[i]) { statusLabels[i].gameObject.SetActive(on); statusLabels[i].text = "Left in the vault"; }
            bool full = GMGear.Stash().Count >= GMGear.StashSize;
            if (on && !chooseOne && !handled && stashButtons[i]) { stashButtons[i].interactable = !full; }
            if (on && fullLabels != null && i < fullLabels.Length && fullLabels[i]) fullLabels[i].gameObject.SetActive(!chooseOne && !handled && full);
        }
    }

    void OnEnable() { if (GMUIRoot.Instance && GMUIRoot.Instance.result) GMUIRoot.Instance.result.EndingSpoilsVisible(true); }
    void OnDisable() { if (GMUIRoot.Instance && GMUIRoot.Instance.result) GMUIRoot.Instance.result.EndingSpoilsVisible(false); }
    void Update()
    {
        if (t < 3f) Evaluate(t + (Gravemarch.Core.GM.ShowingEndingResult ? Gravemarch.Core.RegentEnding.Dt : Time.unscaledDeltaTime));
    }

    /// Round 21: the pointer on a piece shows every line against the piece worn in that slot (old -> new, as in the Armoury).
    public void Hover(int i, bool on)
    {
        if (i < 0 || i >= items.Count || !cards[i]) return;
        var g = items[i];
        var worn = GMGear.Worn()[Mathf.Clamp(g.slot, 0, 5)];
        bool cmp = on && worn != null && worn.id != g.id;
        cards[i].Set(g, cmp ? worn : null);
        if (i < compareLabels.Length && compareLabels[i])
        {
            compareLabels[i].gameObject.SetActive(on);
            compareLabels[i].text = !on ? "" : worn == null ? "Nothing worn as " + GMGear.SlotName(g.slot).ToLowerInvariant() + ". All its stats are new" : worn.id == g.id ? "On your hero now" : "Against your <color=#" + ColorUtility.ToHtmlStringRGB(GMGear.RarityColor(worn.rarity)) + ">" + GMGear.FullName(worn) + "</color>";
        }
    }

    /// The cards at time t: each turns over 0.4 s after the one before (a vault shows its three face up at once).
    public void Evaluate(float time)
    {
        t = time;
        if (group) group.alpha = Mathf.Clamp01(t / 0.25f);
        for (int i = 0; i < 4 && i < items.Count; i++)
        {
            float start = chooseOne ? 0.2f : 0.35f + 0.45f * i;
            float k = Mathf.Clamp01((t - start) / 0.4f);
            bool front = k >= 0.5f;
            if (backs[i]) backs[i].SetActive(!front);
            if (cards[i]) cards[i].gameObject.SetActive(front);
            if (slots[i]) slots[i].localScale = new Vector3(Mathf.Max(0.02f, Mathf.Abs(Mathf.Cos(k * Mathf.PI))), 1f, 1f);
            bool buttons = k >= 1f;
            if (equipButtons[i] && equipButtons[i].gameObject.activeSelf) equipButtons[i].interactable = buttons;
            if (stashButtons[i] && stashButtons[i].gameObject.activeSelf) stashButtons[i].interactable = buttons;
        }
    }
}
