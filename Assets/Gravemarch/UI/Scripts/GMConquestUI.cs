using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static GMMapWidgets;

public sealed partial class GMConquestUI : MonoBehaviour
{
    internal GMMapWidgets w;
    internal RectTransform surface;
    RectTransform mapLayers, layout, tags, groundMarks, tipPanel, focusFrame, ledgerPanel;
    GMMapScreen screen;
    internal static MapUiOption Option => GMMapUi.Option;
    static readonly Domain[] domains = BuildData.Domains;
    internal readonly Dictionary<string, GMMapHit> hits = new();
    internal readonly List<(RectTransform viewport, RectTransform row)> pageRows = new();
    readonly List<string> plan = new();
    readonly List<Graphic> ghosts = new();
    internal Domain? drawer;
    Domain? pinnedDomain;
    bool keyOpen, dirty = true, focus, projectionChanged, smallKey, narrowChips;
    internal bool controllerHints;
    string pinned, focusAfterBuild, lastSelection, lastWarning, lastSigil;
    GMMapHit hovered, shownTip;
    float entered, ledgerOffset, slideStart = -10;
    ScrollRect ledgerScroll;
    object lastProvinces, lastPoints, lastCampaign;
    int lastMask, lastLevel;
    internal ProvinceView Selected => GMMapWords.Provinces.FirstOrDefault(p => p.id == GameState.SelectedProvinceId);
    internal static GMConquestUI Create(GMMapScreen screen)
    {
        foreach (Transform t in screen.transform) t.gameObject.SetActive(false);
        var r = GMDomainLedger.Rect(screen.transform, "Conquest map");
        var ui = r.gameObject.AddComponent<GMConquestUI>();
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
        r.anchoredPosition = Vector2.zero; r.sizeDelta = new Vector2(1920, 1080);
        ui.screen = screen; ui.surface = r; ui.w = new GMMapWidgets(screen);
        return ui;
    }

    public void Sync()
    {
        var bounds = ((RectTransform)surface.parent).rect.size;
        surface.localScale = Vector3.one * Mathf.Max(.01f, Mathf.Min(bounds.x / 1920f, bounds.y / 1080f));
        if (lastCampaign != GM.I?.campaign) { plan.Clear(); drawer = null; keyOpen = false; pinned = null; dirty = true; }
        lastCampaign = GM.I?.campaign;
        int mask = 0;
        if (GameState.BattleDomains != null) foreach (var d in GameState.BattleDomains) mask |= 1 << (int)d;
        bool needsLargeKeyType = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f) <= 2f / 3;
        if (!dirty && smallKey == needsLargeKeyType && narrowChips == (Screen.width < 1600) && lastSelection == GameState.SelectedProvinceId && lastPoints == GameState.DomainPoints &&
            lastProvinces == GameState.Provinces && lastLevel == GameState.Level && lastMask == mask &&
            lastSigil == GameState.CarriedSigilId && lastWarning == screen.DomainWarning && SyncBattleRows()) return;
        smallKey = needsLargeKeyType;
        narrowChips = Screen.width < 1600;
        if (lastSelection != GameState.SelectedProvinceId) cardPage = 0;
        lastSelection = GameState.SelectedProvinceId; lastPoints = GameState.DomainPoints; lastProvinces = GameState.Provinces;
        lastLevel = GameState.Level; lastMask = mask; lastWarning = screen.DomainWarning; lastSigil = GameState.CarriedSigilId;
        plan.RemoveAll(id => !GMMapWords.Provinces.Any(p => p.id == id && !p.held));
        if (layout)
        {
            if (ledgerScroll) ledgerOffset = ledgerScroll.content.anchoredPosition.y;
            if (focus && hovered && focusAfterBuild == null) focusAfterBuild = hovered.id;
            ReturnCard();
            Discard(mapLayers);
        }
        dirty = false; hovered = null; shownTip = null; RemoveTip();
        hits.Clear(); ghosts.Clear(); tagViews.Clear(); pageRows.Clear(); ledgerScroll = null; ledgerPanel = null;
        mapLayers = GMDomainLedger.Rect(surface, "Map layout");
        tags = GMDomainLedger.Rect(mapLayers, "Province tags");
        if (w.Classic) groundMarks = GMDomainLedger.Rect(tags, "Ground highlights");
        layout = GMDomainLedger.Rect(mapLayers, "Map panels");
        foreach (var p in GMMapWords.Provinces) BuildTag(p);
        switch (Option)
        {
            case MapUiOption.A: Seats(); break;
            case MapUiOption.B: Rail(); break;
            case MapUiOption.C: CampaignBar(); break;
        }
        if (Selected != null) ProvinceCard(Selected);
        else screen.RefreshProvince(null);
        if (keyOpen || Option == MapUiOption.A) MapKey();
        Canvas.ForceUpdateCanvases();
        if (w.Classic) CacheClassicPanels();
        if (ledgerScroll)
        {
            float travel = ledgerScroll.content.rect.height - ledgerScroll.viewport.rect.height;
            ledgerScroll.StopMovement();
            ledgerScroll.verticalNormalizedPosition = 1 - Mathf.Clamp01(ledgerOffset / Mathf.Max(1, travel));
        }
        if (focusAfterBuild != null && hits.TryGetValue(focusAfterBuild, out var target)) target.Select();
        focusAfterBuild = null;
        if (pinned != null && hits.TryGetValue(pinned, out var pinnedHit)) ShowTip(pinnedHit);
        else { pinned = null; pinnedDomain = null; }
    }

    internal static void Discard(Component c)
    {
        if (!c) return;
        c.gameObject.SetActive(false); Destroy(c.gameObject);
    }
    GMMapHit Bind(RectTransform r, string id, Func<MapTip> tip, int group = 0, Action action = null, Domain? domain = null, string province = null)
    {
        var hit = r.gameObject.AddComponent<GMMapHit>();
        hit.owner = this; hit.id = id; hit.tip = tip; hit.action = action; hit.group = group; hit.domain = domain; hit.province = province;
        var graphic = r.GetComponent<Graphic>();
        if (!graphic) graphic = w.Image(r, null, Color.clear);
        graphic.raycastTarget = true; hit.targetGraphic = graphic; hit.transition = Selectable.Transition.None;
        hit.navigation = new Navigation { mode = Navigation.Mode.Explicit };
        hit.onClick.AddListener(() => Activate(hit));
        hits[id] = hit;
        return hit;
    }
    GMMapHit Button(Transform p, string id, string caption, float x, float y, float width, float height, Func<MapTip> tip, Action action, int group = 3)
    {
        var box = w.Box(p, caption, x, y, width, height);
        bool padded = w.Classic && (id == "armoury" || id == "key" || id == "drawer-close" || id.StartsWith("sources/"));
        w.ButtonPlate(box, padded);
        float size = w.Classic && (id == "armoury" || id == "key") ? 26.25f : 22;
        float inset = padded ? 16 : 7;
        var label = w.Text(box, caption, inset, 2, width - 2 * inset, height - 4, size, Paper, true, TextAlignmentOptions.Center);
        if (w.Classic) label.fontSharedMaterial = screen.armouryButton.GetComponentInChildren<TMP_Text>(true).fontSharedMaterial;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return Bind(box, id, tip, group, action);
    }
    void DomainClick(Domain d)
    {
        drawer = d; keyOpen = false;
        if (Option == MapUiOption.C)
        {
            // Set the scroll after the old list's position has been recorded.
            ledgerJump = d; slideStart = ledgerPanel ? -10 : Time.unscaledTime;
        }
        sourcePage = 0;
        dirty = true;
    }
    internal void Enter(GMMapHit hit, bool selected)
    {
        if (!hit || GameState.ArmouryOpen) return;
        if (!selected) controllerHints = false;
        else if (Gamepad.current != null && Gamepad.current.wasUpdatedThisFrame) controllerHints = true;
        if (hovered != hit)
        {
            LightSourceRow(hovered, false);
            if (pinned == null) RemoveTip();
        }
        hovered = hit; focus = selected; entered = Time.unscaledTime;
        LightSourceRow(hit, true);
        if (selected) RevealTarget(hit);
    }
    internal void Leave(GMMapHit hit)
    {
        if (hovered != hit) return;
        LightSourceRow(hit, false);
        hovered = null; focus = false;
        if (pinned == null) RemoveTip();
    }
    static void LightSourceRow(GMMapHit hit, bool lit)
    {
        if (hit && hit.id.StartsWith("source/", StringComparison.Ordinal))
        {
            if (Option == MapUiOption.B)
            {
                var face = hit.transform.Find("Prefab art").GetComponent<Image>();
                face.color = lit ? Color.Lerp(hit.owner.screen.rewardChips[0].GetComponent<Image>().color, Bronze, .48f)
                    : hit.owner.screen.rewardChips[0].GetComponent<Image>().color;
            }
            else hit.targetGraphic.color = lit ? Hollow : Color.clear;
        }
    }
    internal void Activate(GMMapHit hit)
    {
        ClearPin();
        if (hit.action != null) { hovered = null; focus = false; hit.action(); return; }
        pinned = hit.id; pinnedDomain = Option == MapUiOption.A ? hit.domain : null;
        ShowTip(hit);
    }
    internal void Alternate(GMMapHit hit)
    {
        if (hit.province != null) Mark(hit.province);
    }
    internal RectTransform PanelLayer => layout;
    internal RectTransform TagLayer => tags;
    internal RectTransform TipPanel => tipPanel;
    internal void Overlay(RectTransform rect, int offset)
    {
        var root = surface.GetComponentInParent<Canvas>().rootCanvas;
        var canvas = rect.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingLayerID = root.sortingLayerID;
        canvas.sortingOrder = root.sortingOrder + offset;
    }

    internal bool DismissLedgerPin()
    {
        if (pinned == null) return false;
        ClearPin(); hovered = null; return true;
    }
    void ClearPin() { pinned = null; pinnedDomain = null; RemoveTip(); }
    internal void RemoveTip()
    {
        if (tipPanel && isActiveAndEnabled && w.Classic) SetClassicTagVisibility(null);
        Discard(tipPanel); Discard(focusFrame); tipPanel = null; focusFrame = null; shownTip = null;
    }
    internal RectTransform ShowTip(GMMapHit target)
    {
        RemoveTip();
        var tip = target.tip(); shownTip = target;
        float width = w.Classic ? 524 : 440;
        const float margin = 24;
        float titleTop = w.Classic ? 22 : 27;
        tipPanel = w.Panel(surface, "Map tooltip", 0, 0, width, 100, !w.Classic);
        if (w.Classic)
        {
            tipPanel.GetComponent<Image>().color = Oak;
            var face = tipPanel.Find("Prefab art").GetComponent<Image>();
            var ink = face.color;
            ink.a = 1;
            face.color = ink;
            var rim = Instantiate(GMUIRoot.Instance.skillTip.rim, face.transform, false);
            rim.color = Bronze; rim.raycastTarget = false;
        }
        // A full-page ledger sits on the root canvas, above the map.
        Overlay(tipPanel, 1);
        tipPanel.GetComponent<Image>().raycastTarget = false;
        float titleLeft = tip.icon ? 65 : margin;
        float titleWidth = width - titleLeft - margin;
        var title = w.Text(tipPanel, tip.title, titleLeft, titleTop, titleWidth, 38, 27, tip.ink, true);
        float titleHeight = Mathf.Max(38, Mathf.Ceil(title.GetPreferredValues(tip.title, titleWidth, 0).y) + 3);
        title.rectTransform.sizeDelta = new Vector2(titleWidth, titleHeight);
        if (tip.icon) w.Icon(tipPanel, tip.icon, margin, titleTop + 3, 30, tip.ink);
        float bodyTop = titleTop + titleHeight + 3;
        string body = tip.body;
        var text = w.Text(tipPanel, body, margin, bodyTop, width - margin * 2, 100, 21, Paper);
        text.enableAutoSizing = false; text.alignment = TextAlignmentOptions.TopLeft;
        float h = Mathf.Ceil(text.GetPreferredValues(body, width - margin * 2, 0).y) + 5;
        while (w.Classic && bodyTop + h + 53 > 1064 && width < 1880)
        {
            width = Mathf.Min(1880, width + 160);
            h = Mathf.Ceil(text.GetPreferredValues(body, width - margin * 2, Mathf.Infinity).y) + 5;
        }
        if (h > 900 && !w.Classic) { text.fontSize = 19; h = Mathf.Ceil(text.GetPreferredValues(body, width - margin * 2, 0).y) + 5; }
        text.rectTransform.sizeDelta = new Vector2(width - margin * 2, h);
        float foot = bodyTop + h + 5;
        if (w.Classic) ClassicRule(tipPanel, 18, foot, width - 36);
        else w.Prefab(tipPanel, GMMapArt.Break, 18, foot, width - 36, 6);
        string clickIcon = controllerHints ? "ICON_Input_Xbox_Button_A_Clean" : "ICON_Input_PC_Mouse_Left_Clean";
        string action = pinned != null ? "Pinned" : target.id.StartsWith("risk/") ? "Toggle" : target.action != null ? "Open" : "Pin";
        float actionWidth = w.Classic ? (action == "Pin" ? 64 : 94) : 141;
        w.Hint(tipPanel, clickIcon, action, margin, foot + 8, actionWidth);
        float closeX = margin + actionWidth + 12;
        if (controllerHints) w.Hint(tipPanel, "ICON_Input_Xbox_Button_B_Clean", "Close", closeX, foot + 8, w.Classic ? 100 : 123);
        else w.Text(tipPanel, "Esc  Close", closeX, foot + 9, 112, 28, 17, Dim);
        tipPanel.sizeDelta = new Vector2(width, foot + 48);
        PositionTip(target);
        if (focus && hovered == target && !target.focusRing)
        {
            focusFrame = GMDomainLedger.Rect(target.transform, "Focus ring");
            if (target.GetComponent<LayoutGroup>()) focusFrame.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            if (w.Classic)
            {
                var rim = Instantiate(GMUIRoot.Instance.skillTip.rim, focusFrame, false);
                rim.color = GMUIStyle.Gold; rim.raycastTarget = false;
            }
            else w.Image(focusFrame, GMMapArt.Current.Sprite(GMMapArt.Plaque), Paper, true);
        }
        return tipPanel;
    }
    void PositionTip(GMMapHit hit)
    {
        if (w.Classic)
        {
            var placement = ClassicTipRect(hit, tipPanel.sizeDelta);
            tipPanel.anchoredPosition = new Vector2(placement.x, -placement.y);
            SetClassicTagVisibility(placement);
            return;
        }
        var rt = (RectTransform)hit.transform; var box = rt.rect;
        Vector2 lo = surface.InverseTransformPoint(rt.TransformPoint(box.min)), hi = surface.InverseTransformPoint(rt.TransformPoint(box.max));
        float left = 960 + lo.x, right = 960 + hi.x, top = 540 - hi.y, bottom = 540 - lo.y;
        float tw = tipPanel.sizeDelta.x, th = tipPanel.sizeDelta.y;
        float x = right + 12, y = top;
        if (Option == MapUiOption.C && top < 60) { x = left; y = bottom + 10; }
        else if (x + tw > 1912 || (hit.group == 1 && provinceCardFrame && x + tw > MapRect(provinceCardFrame).xMin)) x = left - tw - 12;
        tipPanel.anchoredPosition = new Vector2(Mathf.Clamp(x, 8, 1912 - tw), -Mathf.Clamp(y, 8, 1072 - th));
    }
    internal void RevealTarget(GMMapHit hit)
    {
        var scroll = hit.GetComponentInParent<ScrollRect>();
        if (!scroll || !scroll.content || !scroll.viewport) return;
        var rt = (RectTransform)hit.transform;
        var hitRect = rt.rect;
        Vector2 lo = scroll.viewport.InverseTransformPoint(rt.TransformPoint(hitRect.min));
        Vector2 hi = scroll.viewport.InverseTransformPoint(rt.TransformPoint(hitRect.max));
        var rect = scroll.viewport.rect;
        float dy = hi.y > rect.yMax - 4 ? hi.y - rect.yMax + 4 : lo.y < rect.yMin + 4 ? lo.y - rect.yMin - 4 : 0;
        float span = scroll.content.rect.height - rect.height;
        if (span > 1 && dy != 0)
        {
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + dy / span);
        }
    }
    internal void Move(GMMapHit from, Vector2 direction)
    {
        if (direction == Vector2.zero) return;
        controllerHints = Gamepad.current != null && Gamepad.current.wasUpdatedThisFrame;
        Vector2 Center(GMMapHit h) { var r = (RectTransform)h.transform; return r.TransformPoint(r.rect.center); }
        Vector2 start = Center(from); GMMapHit best = null; float min = float.MaxValue;
        foreach (var h in hits.Values)
        {
            if (!h || h == from || h.group != from.group || !h.isActiveAndEnabled || !h.IsInteractable()) continue;
            if (GMDomainLedger.Current && !h.transform.IsChildOf(GMDomainLedger.Current.transform)) continue;
            if (from.id.StartsWith("tag/") && !h.id.StartsWith("tag/")) continue;
            Vector2 delta = Center(h) - start; float dot = Vector2.Dot(delta.normalized, direction.normalized);
            if (dot < .45f) continue;
            float score = delta.magnitude / (dot * dot);
            if (score < min) { best = h; min = score; }
        }
        if (best) { best.Select(); return; }
        // At the edge of a group the stick can reach the card, the rail and the action buttons.
        if (controllerHints && !GMDomainLedger.Current)
        {
            foreach (var hit in hits.Values)
            {
                if (!hit || hit.group == from.group || !hit.isActiveAndEnabled || !hit.IsInteractable()) continue;
                var delta = Center(hit) - start;
                float dot = Vector2.Dot(delta.normalized, direction.normalized);
                if (dot < .45f) continue;
                float score = delta.magnitude / (dot * dot);
                if (score < min) { best = hit; min = score; }
            }
            if (best) best.Select();
        }
    }
    readonly List<RaycastResult> rayHits = new();
    void LateUpdate()
    {
        if (!surface || GameState.Flow != FlowState.ConquestMap || GameState.ArmouryOpen) { RemoveTip(); return; }
        if (screen.EndingSlideActive) return;
        if (GMDomainLedger.Current)
        {
            if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            {
                var entries = GMDomainLedger.Current.GetComponentsInChildren<Selectable>().Where(h => h.isActiveAndEnabled).ToArray();
                var current = EventSystem.current?.currentSelectedGameObject;
                int index = Array.FindIndex(entries, h => h.gameObject == current);
                if (entries.Length > 0) entries[(index + entries.Length + (Keyboard.current.shiftKey.isPressed ? -1 : 1)) % entries.Length].Select();
            }
            if (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame && !DismissLedgerPin())
                GMDomainLedger.Current.Close();
        }
        else
        {
            Keyboard kb = GMMapShots.Driving ? null : Keyboard.current;
            Gamepad pad = GMMapShots.Driving ? null : Gamepad.current;
            if (kb != null && kb.kKey.wasPressedThisFrame && Option != MapUiOption.A) ToggleKey();
            if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame)) Back();
            if (kb != null && kb.tabKey.wasPressedThisFrame) Tab(kb.shiftKey.isPressed);
            if (pad != null)
            {
                var selected = EventSystem.current?.currentSelectedGameObject;
                if ((!selected || !selected.GetComponent<GMMapHit>()) &&
                    (pad.dpad.ReadValue().sqrMagnitude > .25f || pad.leftStick.ReadValue().sqrMagnitude > .25f) &&
                    hits.TryGetValue("domain/" + domains[0], out var first))
                {
                    controllerHints = true;
                    first.Select();
                }
                int step = pad.rightShoulder.wasPressedThisFrame ? 1 : pad.leftShoulder.wasPressedThisFrame ? -1 : 0;
                if (step != 0)
                {
                    controllerHints = true; var d = domains[(Array.IndexOf(domains, drawer ?? hovered?.domain ?? domains[0]) + step + domains.Length) % domains.Length];
                    if (Option != MapUiOption.A) { DomainClick(d); focus = false; focusAfterBuild = "domain/" + d; } else if (hits.TryGetValue("domain/" + d, out var hit)) hit.Select();
                }
                if (pad.buttonWest.wasPressedThisFrame && hovered) Alternate(hovered);
            }
            if (dirty) Sync();
            if (ledgerPanel && Option == MapUiOption.C) ledgerPanel.anchoredPosition = new Vector2(-720 * Mathf.Pow(1 - Mathf.Clamp01((Time.unscaledTime - slideStart) / .24f), 3), -60);
            PositionTags();
            float pulse = GMMapShots.Driving ? 1 : .85f + .15f * Mathf.Sin(Time.unscaledTime * 3);
            foreach (var g in ghosts) if (g) g.color = new Color(Paper.r, Paper.g, Paper.b, pulse);
        }
        if (!GMMapShots.Driving && Mouse.current != null)
        {
            var mouse = Mouse.current;
            if (pinned != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
            {
                var data = new PointerEventData(EventSystem.current) { position = mouse.position.ReadValue() };
                rayHits.Clear(); EventSystem.current.RaycastAll(data, rayHits);
                var under = rayHits.Count > 0 ? rayHits[0].gameObject.GetComponentInParent<GMMapHit>() : null;
                if (!under || under.id != pinned) ClearPin();
            }
            if (mouse.delta.ReadValue().sqrMagnitude > 0 && EventSystem.current)
            {
                var data = new PointerEventData(EventSystem.current) { position = mouse.position.ReadValue() };
                rayHits.Clear(); EventSystem.current.RaycastAll(data, rayHits);
                var target = rayHits.Count == 0 ? null : rayHits[0].gameObject.GetComponentInParent<GMMapHit>();
                if (target != hovered) { if (hovered) Leave(hovered); if (target && target.owner == this) Enter(target, false); }
            }
            if (drawer.HasValue && Option == MapUiOption.C && mouse.rightButton.wasReleasedThisFrame &&
                EventSystem.current && !EventSystem.current.IsPointerOverGameObject() && projectionCamera &&
                Physics.Raycast(projectionCamera.ScreenPointToRay(mouse.position.ReadValue()), out var hit))
            {
                var marker = hit.collider.GetComponentInParent<ProvinceAnchor>();
                if (marker) Mark(marker.id);
            }
        }
        if (hovered && !tipPanel && pinned == null && Time.unscaledTime - entered >= .15f) ShowTip(hovered);
        if (shownTip && tipPanel) PositionTip(shownTip);
    }
    void ToggleKey() { ClearPin(); hovered = null; keyOpen = !keyOpen; dirty = true; }
    void Tab(bool reverse)
    {
        var go = EventSystem.current?.currentSelectedGameObject;
        var h = go ? go.GetComponent<GMMapHit>() : null;
        if (!reverse && (!h || !focus) && Option != MapUiOption.B)
        {
            if (Option == MapUiOption.A) OpenLedgerA(); else DomainClick(drawer ?? Domain.Bone);
            return;
        }
        int start = h ? h.group : reverse ? 0 : -1;
        for (int i = 1; i <= 4; i++)
        {
            int group = (start + (reverse ? -i : i) + 8) % 4;
            var next = hits.Values.FirstOrDefault(a => a && a.isActiveAndEnabled && a.IsInteractable() && a.group == group);
            if (next) { next.Select(); break; }
        }
    }
    void Back()
    {
        if (pinned != null) ClearPin();
        else if (keyOpen) { keyOpen = false; dirty = true; }
        else if (drawer.HasValue) { drawer = null; dirty = true; }
        else if (Selected != null) DeselectProvince();
        hovered = null; RemoveTip();
    }
    internal void DeselectProvince()
    {
        GameState.SelectedProvinceId = null;
        foreach (var a in FindObjectsByType<ProvinceAnchor>()) a.SetSelected(false);
        dirty = true;
    }
    internal void ResetView()
    {
        ClearPin(); hovered = null; focus = false; controllerHints = false; focusAfterBuild = null;
        EventSystem.current?.SetSelectedGameObject(null);
        drawer = null; keyOpen = false; plan.Clear(); DeselectProvince(); Sync();
    }
    void OnDisable() { ClearPin(); hovered = null; RestoreProjection(); }
    void OnDestroy() => RestoreProjection();
}
