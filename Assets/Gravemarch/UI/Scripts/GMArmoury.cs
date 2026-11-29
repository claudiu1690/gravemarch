using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

/// Inventory overlay for the current conquest and the paused battle.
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
    public TMP_Text stashTitle, graveIronLabel, readOnlyLine, noteLine;
    public GMItemTip itemTip, compareTip;
    public RectTransform tipLayer;
    // Older capture tools inspect the shared item-card fields on these tips.
    public GMItemCard selectedCard, wornCard;
    public Button equip, takeOff, temper; public GMHoldButton salvage;
    public TMP_Text equipLabel, takeOffLabel, salvageLabel, temperLabel;
    public Selectable salvageFocus;
    bool holdingSubmit;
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
    GMItemTile hover;
    string chosenUid;
    GMItemTile tipAnchor;
    int openedAt;
    bool requestedReadOnly;
    List<StatRow> lastStats;

    bool temperPreview, ledger, wired;
    List<GMGearItem> worn = new List<GMGearItem>(), stash = new List<GMGearItem>(), shown = new List<GMGearItem>();

    static Color C(int rgb, float a = 1f) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a); }

    public void Wire()
    {
        if (wired) return;
        wired = true;
        for (int i = 0; i < tiles.Length; i++) Bind(tiles[i], i);
        for (int i = 0; i < sockets.Length; i++) Bind(sockets[i], i);
        for (int i = 0; i < filters.Length; i++)
        {
            int k = i;
            if (filters[i]) filters[i].onClick.AddListener(() => {
                filter = k - 1; hover = null; Refresh();
            });
        }
        if (equip) equip.onClick.AddListener(() => { var g = Selected(); if (!readOnly && g != null && selStash >= 0) GMGear.Request("Equip", g.id); After(); });
        if (takeOff) takeOff.onClick.AddListener(() => { if (!readOnly && selWorn >= 0) GMGear.Request("TakeOff", selWorn); After(); });
        if (salvage) salvage.onHeld = () => { var g = Selected(); if (!readOnly && salvage.interactable && g != null) GMGear.Request("Salvage", g.id); After(); };
        if (temper) temper.onClick.AddListener(() =>
        {
            var g = Selected(); if (readOnly || g == null || !temper.interactable) return;
            if (!temperPreview) { temperPreview = true; Refresh(); return; }
            GMGear.Request("Temper", g.id); temperPreview = false; After();
        });
        if (tabGear) tabGear.onClick.AddListener(() => { ledger = false; Refresh(); });
        if (tabLedger) tabLedger.onClick.AddListener(() => { ledger = true; Refresh(); });
        if (oddsButton) oddsButton.onClick.AddListener(() => { if (oddsPanel) oddsPanel.SetActive(!oddsPanel.activeSelf); });
        if (oddsClose) oddsClose.onClick.AddListener(() => { if (oddsPanel) oddsPanel.SetActive(false); });
        if (closeButton) closeButton.onClick.AddListener(() => { if (root) root.CloseOverlays(); });
    }

    void Bind(GMItemTile tile, int index)
    {
        if (!tile) return;
        tile.Index = index;
        tile.onClick = Choose;
        tile.onEnter = t => { hover = t; Refresh(); };
        tile.onExit = t => { if (hover == t) { hover = null; Refresh(); } };
    }

    void Choose(GMItemTile tile)
    {
        chosenUid = tile ? tile.Item?.id : null;
        selWorn = tile && tile.round ? tile.Index : -1;
        temperPreview = false;
        Refresh();
    }

    void After() { hover = null; temperPreview = false; Refresh(); }

    public void Open(bool readOnlyMode)
    {
        Wire();
        requestedReadOnly = readOnlyMode;
        ledger = false; temperPreview = false; hover = null;
        chosenUid = null; selStash = selWorn = filter = -1;
        if (oddsPanel) oddsPanel.SetActive(false);
        // Root.Apply restores the normal screens and the pause dimmer on close.
        if (root)
        {
            if (root.dim) root.dim.SetActive(false);
            if (root.map)
            {
                if (root.map.conquest) root.map.conquest.RemoveTip();
                root.map.gameObject.SetActive(false);
            }
            if (root.battle) root.battle.gameObject.SetActive(false);
        }
        Refresh();
        if (EventSystem.current && !EventSystem.current.alreadySelecting && filters[0]) filters[0].Select();
    }

    void OnEnable()
    {
        Wire(); openedAt = Time.frameCount;
        GameState.ArmouryOpen = true; GameEvents.GearChanged += OnGearChanged; Refresh();
    }
    void OnDisable()
    {
        if (salvage) salvage.OnPointerUp(null);
        holdingSubmit = false;
        GameEvents.GearChanged -= OnGearChanged;
        GameState.GearHover = ""; GameState.ArmouryOpen = false;
    }
    void LateUpdate()
    {
        if (Time.frameCount != openedAt && Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame && root)
        {
            root.CloseOverlays(); return;
        }
        if ((preview && preview.texture != GameState.HeroPreviewRT) || readOnly != (requestedReadOnly || GameState.GearLocked)) Refresh();
        if (lastStats != GameState.HeroStatsIf) RefreshStats();
        PlaceTips();
        // Let a held keyboard/pad submit drive the existing fill and hold threshold.
        var es = EventSystem.current;
        bool focused = salvageFocus && salvage.interactable && es && es.currentSelectedGameObject == salvageFocus.gameObject;
        var submit = (es?.currentInputModule as UnityEngine.InputSystem.UI.InputSystemUIInputModule)?.submit?.action;
        if (focused && submit != null && submit.WasPressedThisFrame())
        {
            holdingSubmit = true;
            salvage.OnPointerDown(new PointerEventData(es) { button = PointerEventData.InputButton.Left });
        }
        if (holdingSubmit && (!focused || submit == null || !submit.IsPressed()))
        {
            holdingSubmit = false; salvage.OnPointerUp(null);
        }
    }
    void OnGearChanged() { if (isActiveAndEnabled) Refresh(); }

    GMGearItem Selected()
    {
        if (selStash >= 0 && selStash < shown.Count) return shown[selStash];
        if (selWorn >= 0 && selWorn < worn.Count) return worn[selWorn];
        return null;
    }

    public void HarnessSelectStash(int i) { hover = i >= 0 && i < tiles.Length ? tiles[i] : null; Choose(hover); }
    public void HarnessSelectWorn(int s) { hover = s >= 0 && s < sockets.Length ? sockets[s] : null; Choose(hover); }
    public void HarnessHover(int i) { hover = i >= 0 && i < tiles.Length ? tiles[i] : null; Refresh(); }
    public void HarnessTemperPreview() { temperPreview = Selected() != null; Refresh(); }
    public void HarnessLedger(bool on) { ledger = on; Refresh(); }
    public void HarnessOdds(bool on) { if (oddsPanel) oddsPanel.SetActive(on); }

    public void Refresh()
    {
        // round 22 (owner: gear can change in battle too): read-only only while Core says gear is locked
        readOnly = requestedReadOnly || GameState.GearLocked;
        worn = GMGear.Worn(); stash = GMGear.Stash();
        shown = new List<GMGearItem>();
        foreach (var g in stash) if (filter < 0 || g.slot == filter) shown.Add(g);
        shown.Sort(GMGear.CompareStash);
        selStash = chosenUid == null || selWorn >= 0 ? -1 : shown.FindIndex(x => x.id == chosenUid);
        if (selWorn >= 0 && worn[selWorn]?.id != chosenUid) selWorn = -1;
        if (selWorn < 0 && selStash < 0) { chosenUid = null; temperPreview = false; }
        if (gearRoot) gearRoot.SetActive(!ledger);
        if (ledgerRoot) ledgerRoot.SetActive(ledger);
        if (tabGearPlate) tabGearPlate.color = !ledger ? C(0x8E1420) : C(0x2A1A0C);
        if (tabLedgerPlate) tabLedgerPlate.color = ledger ? C(0x8E1420) : C(0x2A1A0C);
        int gi = GMGear.GraveIron();
        if (graveIronLabel) graveIronLabel.text = "Grave-iron  <color=#FFF6E4>" + gi + "</color>";
        if (readOnlyLine) readOnlyLine.transform.parent.gameObject.SetActive(readOnly);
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
        for (int i = 0; i < sockets.Length; i++) if (sockets[i]) sockets[i].Set(i < worn.Count ? worn[i] : null, selWorn == i);
        for (int i = 0; i < tiles.Length; i++) if (tiles[i]) tiles[i].Set(i < shown.Count ? shown[i] : null, selStash == i);
        for (int i = 0; i < filterPlates.Length; i++) if (filterPlates[i]) filterPlates[i].color = filter == i - 1 ? C(0x624321) : C(0x2A1A0C);
        if (stashTitle) stashTitle.text = "STASH, " + stash.Count + " OF " + GMGear.StashSize + ", BEST FIRST" + (stash.Count >= GMGear.StashSize ? "   (full: salvage one to take new pieces)" : "");

        GameState.GearHover = hover ? hover.Item?.id ?? "" : sel?.id ?? "";
        tipAnchor = temperPreview ? (selStash >= 0 ? tiles[selStash] : selWorn >= 0 ? sockets[selWorn] : null) : hover;
        if (itemTip && compareTip)
        {
            itemTip.gameObject.SetActive(tipAnchor != null);
            compareTip.gameObject.SetActive(false);
            if (tipAnchor)
            {
                var item = tipAnchor.Item;
                if (temperPreview && sel != null)
                {
                    itemTip.Show("AFTER TEMPERING", sel, sel, after: true);
                    compareTip.Show("NOW", sel);
                }
                else if (item == null)
                    itemTip.Show(tipAnchor.round ? EmptySlot(tipAnchor.slot) : "Empty stash box", null);
                else
                {
                    var other = worn[item.slot];
                    itemTip.Show(tipAnchor.round ? "WORN NOW" : "", item, tipAnchor.round ? null : other, choose: true);
                    if (!tipAnchor.round) compareTip.Show(other == null ? EmptySlot(item.slot) : "WORN NOW", other);
                }
                PlaceTips();
            }
        }

        // buttons, each with its word and its cost
        bool canAct = !readOnly && sel != null;
        Enable(equip, equipLabel, canAct && selStash >= 0, "Equip");
        Enable(takeOff, takeOffLabel, canAct && selWorn >= 0 && !sel.starter && stash.Count < GMGear.StashSize, "Take off");
        if (salvage)
        {
            salvage.interactable = canAct && !sel.starter;
            if (salvageFocus) salvageFocus.interactable = salvage.interactable;
            if (salvageLabel) { salvageLabel.text = sel != null ? "Salvage (hold)  <color=#F2C25A>+" + GMGear.Salvage(sel) + " Grave-iron</color>" : "Salvage (hold)"; salvageLabel.color = salvage.interactable ? GMUIStyle.Parchment : GMUIStyle.Dim; }
        }
        if (sel != null)
        {
            int cost = GMGear.Temper(sel);
            bool top = sel.rarity >= 3 || cost <= 0;
            string word = top ? "Temper: at its best now" : gi < cost ? "Temper: needs " + cost + " Grave-iron" : temperPreview ? "Confirm temper  (" + cost + " Grave-iron)" : "Temper  <color=#F2C25A>" + cost + " Grave-iron</color>";
            Enable(temper, temperLabel, canAct && sel.canTemper && !top && gi >= cost, word);
        }
        else Enable(temper, temperLabel, false, "Temper");
        for (int i = 6; i < tiles.Length; i++)
        {
            if (!tiles[i]) continue;
            var selectable = tiles[i].GetComponent<Selectable>();
            var nav = selectable.navigation;
            nav.selectOnDown = i >= 9 && temper.interactable ? temper : equip.interactable ? equip :
                takeOff.interactable ? takeOff : salvageFocus && salvageFocus.interactable ? salvageFocus : closeButton;
            selectable.navigation = nav;
        }
        if (noteLine) noteLine.transform.parent.gameObject.SetActive(!readOnly && sel == null);
        RefreshStats();
    }

    static string EmptySlot(int slot) => "NOTHING WORN AS " + GMGear.SlotName(slot).ToUpperInvariant();

    void PlaceTips()
    {
        if (!tipLayer || !tipAnchor || !itemTip || !itemTip.gameObject.activeSelf) return;
        var pointer = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        if (Mouse.current != null) RectTransformUtility.ScreenPointToLocalPointInRectangle(tipLayer,
            Mouse.current.position.ReadValue(), root && root.canvas.renderMode != RenderMode.ScreenSpaceOverlay ? root.canvas.worldCamera : null, out pointer);
        GMItemTip.Place(tipLayer, (RectTransform)tipAnchor.transform, itemTip,
            compareTip.gameObject.activeSelf ? compareTip : null, pointer);
    }

    void RefreshStats()
    {
        lastStats = GameState.HeroStatsIf;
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
