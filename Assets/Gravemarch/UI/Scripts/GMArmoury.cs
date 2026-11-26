using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI (round 19): the Armoury (gear brief section 6). Opened from the map (button and G) and from the pause
/// menu (read-only: gear changes only between battles). The hero with six sockets, the stash of 12 with filters, the
/// selected piece beside the worn one with every line compared, Equip / Take off / Salvage (hold) / Temper (preview
/// first), Grave-iron, the hero's stats, the ledger of 40 items x 4 rarities, and the drop odds.
public class GMArmoury : MonoBehaviour
{
    [Serializable] public class LedgerCell
    {
        public RectTransform rt; public Image back, icon; public TMP_Text name, sub, source; public Image[] pips = new Image[4];
    }

    public GMUIRoot root;
    public RawImage preview; public GameObject previewMissing;
    public AspectRatioFitter previewFit;
    public GMItemTile[] sockets = new GMItemTile[6], tiles = new GMItemTile[12];
    public Button[] filters = new Button[7]; public Image[] filterPlates = new Image[7];
    public TMP_Text stashTitle, graveIronLabel, selectedHeading, wornHeading, readOnlyLine, noteLine;
    public GMItemCard selectedCard, wornCard;
    public Button equip, takeOff, temper; public GMHoldButton salvage;
    public TMP_Text equipLabel, takeOffLabel, salvageLabel, temperLabel;
    public Image[] buttonPlates = new Image[0];
    public Button tabGear, tabLedger, oddsButton, oddsClose, closeButton;
    public Image tabGearPlate, tabLedgerPlate;
    public GameObject gearRoot, ledgerRoot, oddsPanel;
    public LedgerCell[] cells = new LedgerCell[40];
    public TMP_Text ledgerTitle, oddsTierLine;
    public Image[] oddsRows = new Image[4];
    public TMP_Text[] statLabels = new TMP_Text[10], statValues = new TMP_Text[10];

    public bool readOnly;
    int filter = -1, selStash = -1, selWorn = -1;
    GMGearItem hover;
    bool temperPreview, ledger, wired;
    List<GMGearItem> worn = new List<GMGearItem>(), stash = new List<GMGearItem>(), shown = new List<GMGearItem>();

    static Color C(int rgb, float a = 1f) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a); }

    public void Wire()
    {
        if (wired) return;
        wired = true;
        for (int i = 0; i < tiles.Length; i++)
        {
            var t = tiles[i]; if (!t) continue; t.Index = i;
            t.onClick = x => { selStash = x.Index; selWorn = -1; temperPreview = false; Refresh(); };
            t.onEnter = x => { hover = x.Item; Refresh(); };
            t.onExit = x => { if (hover == x.Item) { hover = null; Refresh(); } };
        }
        for (int i = 0; i < sockets.Length; i++)
        {
            var s = sockets[i]; if (!s) continue; s.Index = i;
            s.onClick = x => { selWorn = x.Index; selStash = -1; temperPreview = false; Refresh(); };
            s.onEnter = x => { hover = x.Item; Refresh(); };
            s.onExit = x => { if (hover == x.Item) { hover = null; Refresh(); } };
        }
        for (int i = 0; i < filters.Length; i++) { int k = i; if (filters[i]) filters[i].onClick.AddListener(() => { filter = k - 1; selStash = -1; Refresh(); }); }
        if (equip) equip.onClick.AddListener(() => { var g = Selected(); if (g != null && selStash >= 0) GMGear.Request("Equip", g.id); After(); });
        if (takeOff) takeOff.onClick.AddListener(() => { if (selWorn >= 0) GMGear.Request("TakeOff", selWorn); After(); });
        if (salvage) salvage.onHeld = () => { var g = Selected(); if (g != null) GMGear.Request("Salvage", g.id); selStash = -1; selWorn = -1; After(); };
        if (temper) temper.onClick.AddListener(() =>
        {
            var g = Selected(); if (g == null) return;
            if (!temperPreview) { temperPreview = true; Refresh(); return; }
            GMGear.Request("Temper", g.id); temperPreview = false; After();
        });
        if (tabGear) tabGear.onClick.AddListener(() => { ledger = false; Refresh(); });
        if (tabLedger) tabLedger.onClick.AddListener(() => { ledger = true; Refresh(); });
        if (oddsButton) oddsButton.onClick.AddListener(() => { if (oddsPanel) oddsPanel.SetActive(!oddsPanel.activeSelf); });
        if (oddsClose) oddsClose.onClick.AddListener(() => { if (oddsPanel) oddsPanel.SetActive(false); });
        if (closeButton) closeButton.onClick.AddListener(() => { if (root) root.CloseOverlays(); });
    }

    void After() { hover = null; Refresh(); }

    public void Open(bool readOnlyMode)
    {
        Wire();
        readOnly = readOnlyMode; ledger = false; temperPreview = false; hover = null; selStash = -1; selWorn = -1; filter = -1;
        if (oddsPanel) oddsPanel.SetActive(false);
        Refresh();
    }

    // round 22: GameState.ArmouryOpen was never written, so Core never rendered the live hero into HeroPreviewRT
    void OnEnable() { Wire(); GameState.ArmouryOpen = true; GameEvents.GearChanged += OnGearChanged; Refresh(); }
    void OnDisable() { GameEvents.GearChanged -= OnGearChanged; GameState.GearHover = ""; GameState.ArmouryOpen = false; }
    void Update() { if (preview && preview.texture != GameState.HeroPreviewRT) Refresh(); if (readOnly != GameState.GearLocked) Refresh(); }
    void OnGearChanged() { if (isActiveAndEnabled) { hover = null; Refresh(); } }

    GMGearItem Selected()
    {
        if (selStash >= 0 && selStash < shown.Count) return shown[selStash];
        if (selWorn >= 0 && selWorn < worn.Count) return worn[selWorn];
        return null;
    }

    // ---- harness hooks
    public void HarnessSelectStash(int i) { selStash = i; selWorn = -1; temperPreview = false; hover = null; Refresh(); }
    public void HarnessSelectWorn(int s) { selWorn = s; selStash = -1; temperPreview = false; hover = null; Refresh(); }
    public void HarnessHover(int i) { hover = i >= 0 && i < shown.Count ? shown[i] : null; Refresh(); }
    public void HarnessTemperPreview() { temperPreview = true; Refresh(); }
    public void HarnessLedger(bool on) { ledger = on; Refresh(); }
    public void HarnessOdds(bool on) { if (oddsPanel) oddsPanel.SetActive(on); }

    public void Refresh()
    {
        // round 22 (owner: gear can change in battle too): read-only only while Core says gear is locked
        if (Application.isPlaying) readOnly = GameState.GearLocked;
        worn = GMGear.Worn(); stash = GMGear.Stash();
        shown = new List<GMGearItem>();
        foreach (var g in stash) if (filter < 0 || g.slot == filter) shown.Add(g);
        if (gearRoot) gearRoot.SetActive(!ledger);
        if (ledgerRoot) ledgerRoot.SetActive(ledger);
        if (tabGearPlate) tabGearPlate.color = !ledger ? C(0x8E1420) : C(0x2A1A0C);
        if (tabLedgerPlate) tabLedgerPlate.color = ledger ? C(0x8E1420) : C(0x2A1A0C);
        int gi = GMGear.GraveIron();
        if (graveIronLabel) graveIronLabel.text = "Grave-iron  <color=#FFF6E4>" + gi + "</color>";
        if (readOnlyLine) readOnlyLine.gameObject.SetActive(readOnly);
        if (preview)
        {
            preview.texture = GameState.HeroPreviewRT;
            preview.enabled = preview.texture != null;
            // round 21: the texture's own aspect (it was squeezed into a portrait frame)
            if (previewFit && preview.texture) previewFit.aspectRatio = preview.texture.width / (float)preview.texture.height;
            if (previewMissing) previewMissing.SetActive(preview.texture == null);
        }
        if (ledger) { RefreshLedger(); return; }

        var sel = Selected();
        // Core previews the hero's stats with the hovered / selected piece (GameState.HeroStatsIf)
        var focus = hover ?? sel;
        string want = focus != null ? focus.id : "";
        if (GameState.GearHover != want) GameState.GearHover = want;
        for (int i = 0; i < sockets.Length; i++) if (sockets[i]) sockets[i].Set(i < worn.Count ? worn[i] : null, selWorn == i);
        for (int i = 0; i < tiles.Length; i++) if (tiles[i]) tiles[i].Set(i < shown.Count ? shown[i] : null, selStash == i);
        for (int i = 0; i < filterPlates.Length; i++) if (filterPlates[i]) filterPlates[i].color = filter == i - 1 ? C(0x8E1420) : C(0x2A1A0C);
        if (stashTitle) stashTitle.text = "STASH, " + stash.Count + " OF " + GMGear.StashSize + (stash.Count >= GMGear.StashSize ? "   (full: salvage one to take new pieces)" : "");

        // the cards: the piece under the pointer, else the selected one; beside it, the piece worn in that slot
        var show = hover ?? sel;
        bool fromStash = show != null && !worn.Contains(show);
        if (show == null)
        {
            selectedCard.Set(null); wornCard.Set(null);
            if (selectedHeading) selectedHeading.text = "Choose a piece";
            if (wornHeading) wornHeading.text = "";
        }
        else if (temperPreview && show == sel)
        {
            var next = Mathf.Min(3, sel.rarity + 1);
            selectedCard.Set(sel, sel, sel.temperLines != null && sel.temperLines.Count > 0 ? sel.temperLines : sel.lines, next);
            if (selectedHeading) selectedHeading.text = "AFTER TEMPERING";
            wornCard.Set(sel);
            if (wornHeading) wornHeading.text = "NOW";
        }
        else
        {
            var w = worn[Mathf.Clamp(show.slot, 0, 5)];
            selectedCard.Set(show, fromStash ? w : null);
            if (selectedHeading) selectedHeading.text = fromStash ? (show == hover && show != sel ? "UNDER THE POINTER" : "SELECTED") : "WORN NOW";
            if (fromStash) { wornCard.Set(w); if (wornHeading) wornHeading.text = w != null ? "WORN NOW" : "NOTHING WORN AS " + GMGear.SlotName(show.slot).ToUpperInvariant(); }
            else { wornCard.Set(null); if (wornHeading) wornHeading.text = ""; }
        }

        // buttons, each with its word and its cost
        bool canAct = !readOnly && sel != null;
        Enable(equip, equipLabel, canAct && selStash >= 0, "Equip");
        Enable(takeOff, takeOffLabel, canAct && selWorn >= 0, "Take off");
        if (salvage)
        {
            salvage.interactable = canAct;
            if (salvageLabel) { salvageLabel.text = sel != null ? "Salvage (hold)  <color=#F2C25A>+" + GMGear.Salvage(sel) + " Grave-iron</color>" : "Salvage (hold)"; salvageLabel.color = canAct ? GMUIStyle.Parchment : GMUIStyle.Dim; }
        }
        if (sel != null)
        {
            int cost = GMGear.Temper(sel);
            bool top = sel.rarity >= 3 || !sel.canTemper;
            string word = top ? "Temper: at its best now" : gi < cost ? "Temper: needs " + cost + " Grave-iron" : temperPreview ? "Confirm temper  (" + cost + " Grave-iron)" : "Temper  <color=#F2C25A>" + cost + " Grave-iron</color>";
            Enable(temper, temperLabel, canAct && !top && gi >= cost, word);
        }
        else Enable(temper, temperLabel, false, "Temper");
        if (noteLine) noteLine.text = readOnly ? "" : sel == null ? "Click a piece to choose it." : "";

        // the hero's stats; when Core can say what a piece would change, the rows show "now -> next"
        var rows = (hover != null || selStash >= 0) ? GMGear.StatsPreview() : new List<GMStatLine>();
        if (rows.Count == 0) foreach (var h in GMSkillStats.HeroStats()) rows.Add(new GMStatLine(h.label, h.now));
        foreach (var r in rows) if (r.next == r.now) r.next = "";   // only what would change shows "now -> next"
        for (int i = 0; i < statLabels.Length; i++)
        {
            bool on = i < rows.Count;
            if (statLabels[i]) { statLabels[i].transform.parent.gameObject.SetActive(on); if (on) statLabels[i].text = rows[i].label; }
            if (on && statValues[i]) statValues[i].text = GMSkillStats.Value(rows[i]);
        }
    }

    static void Enable(Button b, TMP_Text label, bool on, string word)
    {
        if (b) b.interactable = on;
        if (label) { label.text = word; label.color = on ? GMUIStyle.Parchment : GMUIStyle.Dim; }
    }

    void RefreshLedger()
    {
        var list = GMGear.Ledger();
        int found = 0;
        foreach (var e in list) foreach (var o in e.owned) if (o) found++;
        if (ledgerTitle) ledgerTitle.text = "THE LEDGER: " + found + " OF " + (list.Count * 4) + " FOUND";
        for (int i = 0; i < cells.Length; i++)
        {
            var c = cells[i]; if (c == null || !c.rt) continue;
            bool on = i < list.Count;
            c.rt.gameObject.SetActive(on); if (!on) continue;
            var e = list[i];
            bool any = false; foreach (var o in e.owned) any |= o;
            var acc = e.hasDomain ? GMUIStyle.DomainColor(e.domain) : GMUIStyle.NeutralAccent;
            if (c.back) c.back.color = any ? new Color(GMUIStyle.CardBody(e.domain, !e.hasDomain).r, GMUIStyle.CardBody(e.domain, !e.hasDomain).g, GMUIStyle.CardBody(e.domain, !e.hasDomain).b, 0.9f) : C(0x0E0804, 0.85f);
            if (c.icon) { c.icon.sprite = e.icon != null ? e.icon : GMGear.SlotIcons[Mathf.Clamp(e.slot, 0, 5)]; c.icon.color = any ? (e.icon != null ? Color.white : acc) : C(0x000000, 0.9f); }
            if (c.name) { c.name.text = e.name; c.name.color = any ? (e.relic ? C(0xFFE6A8) : C(0xFFF6E4)) : C(0x8A7558); }
            if (c.sub) c.sub.text = GMGear.SlotName(e.slot) + (e.hasDomain ? ", " + GMUIStyle.DomainName(e.domain) : "") + (e.relic ? ", relic" : "");
            if (c.source) { c.source.gameObject.SetActive(!any || e.relic); c.source.text = e.source.Length > 0 ? e.source : "Found in Warden's chests and vaults"; }
            for (int k = 0; k < 4; k++) if (c.pips[k]) c.pips[k].color = e.owned[k] ? GMGear.RarityColor(k) : C(0x0E0804, 0.9f);
        }
    }
}
