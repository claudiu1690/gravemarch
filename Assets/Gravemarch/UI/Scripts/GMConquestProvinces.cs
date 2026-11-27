using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMapWidgets;

public sealed partial class GMConquestUI
{
    sealed class TagView
    {
        internal ProvinceView province;
        internal RectTransform root, markerRoot, amount, ring, tokens, newestSkull, pennant, danger;
        internal Graphic rowRing;
        internal Image plate, landRing;
        internal TMP_Text value;
        internal RewardChip[] chips;
        internal bool projected, behindPanel, armyMark;
        internal readonly List<Rect> parts = new(5);

        internal bool Overlaps(Rect panel)
        {
            foreach (var part in parts)
                if (part.Overlaps(panel)) return true;
            return false;
        }
    }
    sealed class RewardChip
    {
        internal Domain domain;
        internal CanvasGroup ink;
        internal Image icon, shade;
        internal TMP_Text label;
        internal bool dim;

        internal void SetDim(bool value)
        {
            if (dim == value) return;
            dim = value;
            var color = GMUIStyle.DomainColor(domain);
            shade.enabled = dim;
            float light = dim ? .94f : 1;
            icon.color = label.color = new Color(color.r * light, color.g * light, color.b * light, 1);
            ink.alpha = dim ? .94f : 1;
        }
    }
    readonly List<TagView> tagViews = new();
    Camera projectionCamera;
    float cameraShift, cameraScale = 1;
    Sprite KindIcon(ProvinceView p) => p.kind switch
    {
        "Lord" => GMMapArt.Current.Sprite(GMMapArt.Helm),
        "Elite" when Option != MapUiOption.B => GMMapArt.Current.Sprite(GMMapArt.Swords),
        _ => GMUIStyle.KindIcon(p.kind)
    };
    void SelectProvince(ProvinceView p) { GameRequests.SelectProvince?.Invoke(p.id); dirty = true; }
    void BuildTag(ProvinceView p)
    {
        if (w.Classic) { ClassicTag(p); return; }
        var ds = GMMapWords.Pays(p).ToArray();
        float width = p.held ? 148 : 166, height = p.held ? 32 : 57;
        var root = w.Box(tags, p.name, 0, 0, width, height);
        // MapPan recognises a province tag as draggable map surface.
        root.gameObject.AddComponent<GMProvinceTag>();
        var plate = w.Image(root, null, GMProvinceTag.PlateColor(p));
        var ink = GMProvinceTag.InkColor(p);
        const float nameLeft = 31, nameRight = 10;
        var title = w.Text(root, p.name, nameLeft, 2, width, 27, 20, ink, true);
        title.enableAutoSizing = false;
        title.textWrappingMode = TextWrappingModes.NoWrap;
        width = Mathf.Max(width, nameLeft + Mathf.Ceil(title.GetPreferredValues(p.name).x) + nameRight);
        root.sizeDelta = new Vector2(width, height);
        title.rectTransform.sizeDelta = new Vector2(width - nameLeft - nameRight + 2, 27);
        w.Art(root, GMMapArt.PlaqueBack, 0, 0, width, height, new Color(1, .87f, .66f, .14f), true);
        w.Art(root, GMMapArt.Plaque, 0, 0, width, height, GMMapWords.Ranked(p) ? GMMapWords.Red : Bronze, true);
        Bind(root, "tag/" + p.id, () => GMMapWords.Tag(p), 1, () => SelectProvince(p), province: p.id);
        var kindBox = w.Box(root, "Kind", 5, 4, 26, 24);
        w.Icon(kindBox, KindIcon(p), 0, 0, 24, GMMapWords.Ranked(p) ? GMMapWords.Red : ink);
        Bind(kindBox, "kind/" + p.id, () => p.kind == "Lord" ? GMMapWords.Lord(p) : GMMapWords.Key(GMMapWords.Kind(p)), 1, province: p.id);
        title.transform.SetAsLastSibling();
        var view = new TagView { root = root, plate = plate, province = p, chips = new RewardChip[p.held ? 0 : ds.Length] };
        if (!p.held)
        {
            float x = 9;
            for (int i = 0; i < ds.Length; i++)
            {
                var d = ds[i];
                var chip = w.Panel(root, d + " reward", x, 28, 53, 24, true);
                var shade = w.Image(GMDomainLedger.Rect(chip, "Dim plate"), null, new Color32(22, 13, 8, 176));
                shade.enabled = false;
                var content = GMDomainLedger.Rect(chip, "Reward ink");
                view.chips[i] = new RewardChip
                {
                    domain = d, shade = shade, ink = content.gameObject.AddComponent<CanvasGroup>(),
                    icon = w.Icon(content, GMUIStyle.DomainIcon(d), 3, 2, 19, GMUIStyle.DomainColor(d)),
                    label = w.Text(content, "+" + GMMapWords.Gain(p, d), 24, 0, 28, 24, 20, GMUIStyle.DomainColor(d), true)
                };
                Bind(chip, $"chip/{p.id}/{d}", () => GMMapWords.Reward(p, d), 1, domain: d, province: p.id); x += 56;
            }
            if (p.loot != null && p.loot.Count > 0)
            {
                var chest = w.Box(root, "Loot", width - 34, 28, 28, 23);
                w.Icon(chest, GMMapArt.Current.Sprite(GMMapArt.Mark + "Treasure_01_Clean"), 2, 1, 22, ink);
                Bind(chest, "loot/" + p.id, () => new("Loot", string.Join("\n", p.loot)), 1, province: p.id);
            }
            if (p.attackable) DangerPips(root, p, (width - 55) / 2, height - 3, 11, 8, "tag-danger/");
        }
        int losses = GMMapWords.Skulls(p);
        if (losses > 0) view.tokens = w.Box(root, "Loss tokens", width, height + 3, 0, 0);
        for (int i = 0; i < losses; i++)
        {
            const float socket = 54;
            var token = w.Box(view.tokens, "Loss skull", -(i + 1) * socket, 0, socket, socket);
            view.newestSkull = token;
            w.Diamond(token, socket, Bronze);
            w.Diamond(token, socket - 4, Oak);
            w.Art(token, GMMapArt.Seal + "_Background", 0, 0, socket, socket, Oak);
            w.Art(token, GMMapArt.Seal, 0, 0, socket, socket, GMMapWords.Red);
            // The original 256px sprite carries 161px of skull inside its transparent margins.
            w.Art(token, GMMapArt.Skull, -1, -1, 56, 56, GMMapWords.Red);
            Bind(token, $"skull/{p.id}/{i}", () => GMMapWords.Skull(p), 1, province: p.id);
        }
        view.ring = w.Box(root, "Province highlight", -4, -4, width + 8, height + 8);
        w.Image(view.ring, GMMapArt.Current.Sprite(GMMapArt.Plaque), Paper, true);
        view.landRing = w.Art(root, GMMapArt.Ring, (width - 98) / 2, height + 6, 98, 31, Paper);
        view.rowRing = w.Arc(GMDomainLedger.Rect(view.landRing.transform, "Hovered province"), 0, 360, 2, GMUIStyle.Gold);
        view.landRing.transform.SetAsFirstSibling();
        view.amount = w.Panel(root, "Paying amount", -7, -28, 55, 27, true);
        view.amount.GetComponent<Image>().raycastTarget = false;
        view.value = w.Text(view.amount, "", 0, 0, 55, 27, 24, Paper, true, TextAlignmentOptions.Center);
        int order = plan.IndexOf(p.id);
        if (order >= 0)
        {
            view.pennant = w.Box(root, "Plan pennant", width + 3, 1, 44, 48);
            w.Art(view.pennant, GMMapArt.Men + "Flag_" + (1 + order % 6).ToString("00"), 0, 0, 44, 48, Paper);
            w.Text(view.pennant, (order + 1).ToString(), 0, 3, 44, 33, 26, Oak, true, TextAlignmentOptions.Center);
        }
        tagViews.Add(view);
    }
    void DangerPips(Transform parent, ProvinceView p, float x, float y, float step, float size, string prefix)
    {
        var zone = w.Box(parent, "Danger", x, y, step * 5 + (p.danger > 5 ? 62 : 0), size + 3);
        Bind(zone, prefix + p.id, () => GMMapWords.Danger(p), prefix == "tag-danger/" ? 1 : 2, province: p.id);
        for (int i = 0; i < 5; i++) w.Art(zone, GMMapArt.Pip, step * i, 1, size, size, i < p.danger ? GMMapWords.Ember : Hollow);
        if (p.danger > 5) w.Text(zone, "Danger " + p.danger, step * 5, 0, 62, size + 3, 18, GMMapWords.Ember);
    }
    void RestoreProjection()
    {
        if (projectionChanged && projectionCamera) projectionCamera.ResetProjectionMatrix();
        projectionChanged = false; cameraScale = 1; cameraShift = 0;
    }
    void PositionTags()
    {
        var cam = GM.I ? GM.I.cam : Camera.main;
        if (!cam) return;
        if (cam != projectionCamera) { RestoreProjection(); projectionCamera = cam; }
        // B's drawer covers the left of the map. Only the province card changes B's framing.
        bool cardOpen = Selected != null;
        bool insetForDrawer = drawer.HasValue && !w.Classic;
        float left = insetForDrawer ? Option == MapUiOption.C ? 720 : 540 :
            Option == MapUiOption.A ? (cardOpen ? 210 : 100) : 0;
        float right = cardOpen ? (insetForDrawer ? 400 : w.Classic ? 310 : 288) : 0;
        float goalScale = 1 - (left + right) / 2490f, goalShift = (left - right) / 1920f;
        cameraScale = Mathf.MoveTowards(cameraScale, goalScale, Time.unscaledDeltaTime * 3);
        cameraShift = Mathf.MoveTowards(cameraShift, goalShift, Time.unscaledDeltaTime * 3);
        if (cameraScale != 1 || cameraShift != 0)
        {
            cam.ResetProjectionMatrix(); var m = cam.projectionMatrix;
            m.SetRow(0, m.GetRow(0) * cameraScale + m.GetRow(3) * cameraShift);
            m.SetRow(1, m.GetRow(1) * cameraScale);
            cam.projectionMatrix = m; projectionChanged = true;
        }
        else if (projectionChanged) RestoreProjection();
        var canvas = surface.GetComponentInParent<Canvas>().rootCanvas;
        Camera uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        float pixelsPerUnit = Vector2.Distance(RectTransformUtility.WorldToScreenPoint(uiCam, surface.position),
            RectTransformUtility.WorldToScreenPoint(uiCam, surface.TransformPoint(Vector3.right * 100))) / 100;
        float scale = Mathf.Max(insetForDrawer && !cardOpen ? .84f : .73f, cameraScale);
        float markScale = 1 / Mathf.Max(.1f, scale * pixelsPerUnit);
        var campaign = GM.I?.campaign;
        GMMapWords.ObserveLoss(campaign);
        Domain? paying = drawer ?? pinnedDomain;
        foreach (var view in tagViews)
        {
            var p = view.province; var r = view.root;
            var sp = cam.WorldToScreenPoint(p.mapPosition);
            bool visible = sp.z > 0;
            view.projected = visible;
            if (!w.Classic && r.gameObject.activeSelf != visible) r.gameObject.SetActive(visible);
            if (view.markerRoot && view.markerRoot.gameObject.activeSelf != visible) view.markerRoot.gameObject.SetActive(visible);
            if (!visible) continue;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(tags, sp, uiCam, out var pos);
            float tagScale = w.Classic ? (p.id == GameState.SelectedProvinceId ? 1.12f : 1f) : scale;
            r.localScale = Vector3.one * tagScale;
            if (view.tokens) view.tokens.localScale = Vector3.one * (w.Classic ? 1f / (pixelsPerUnit * tagScale) : markScale);
            if (view.pennant) view.pennant.localScale = Vector3.one * markScale;
            r.anchoredPosition = new Vector2(pos.x - tags.rect.xMin - r.rect.width * tagScale * .5f, pos.y - tags.rect.yMax + r.rect.height * tagScale + 6);
            if (view.markerRoot)
            {
                view.markerRoot.anchoredPosition = r.anchoredPosition;
                view.markerRoot.localScale = r.localScale;
            }
            var tint = GMProvinceTag.PlateColor(p);
            if (campaign != null)
            {
                GMRuleMarkers.LossFrame(campaign, p.id, out float drop, out bool flash);
                if (flash) tint = Color.Lerp(tint, Bronze, .85f);
                if (view.newestSkull)
                {
                    view.newestSkull.localScale = Vector3.one * drop;
                    var at = view.newestSkull.anchoredPosition;
                    view.newestSkull.anchoredPosition = new Vector2(at.x, (1 - drop * drop) * 46);
                }
            }
            if (w.Classic) tint.a = 1;
            view.plate.color = tint;
            bool pays = !p.held && paying.HasValue && GMMapWords.Gain(p, paying.Value) > 0;
            bool row = hovered && hovered.group == 0 && hovered.province == p.id;
            bool highlight = (!w.Classic && pays) || row || p.id == GameState.SelectedProvinceId;
            if (view.ring.gameObject.activeSelf != highlight) view.ring.gameObject.SetActive(highlight);
            if (view.landRing.gameObject.activeSelf != highlight) view.landRing.gameObject.SetActive(highlight);
            if (view.rowRing.gameObject.activeSelf != row) view.rowRing.gameObject.SetActive(row);
            if (highlight)
            {
                var color = row || !pays ? Paper : GMUIStyle.DomainColor(paying.Value);
                view.ring.GetComponent<Image>().color = w.Classic ? new Color(color.r, color.g, color.b, .38f) : color;
                view.landRing.color = row ? GMUIStyle.Gold : color;
                view.landRing.transform.localScale = Vector3.one * (row ? 1.22f : 1);
            }
            bool amount = pays && drawer.HasValue && Option == MapUiOption.B;
            if (view.amount.gameObject.activeSelf != amount) view.amount.gameObject.SetActive(amount);
            if (amount) { view.value.SetText("+{0}", GMMapWords.Gain(p, paying.Value)); view.value.color = GMUIStyle.DomainColor(paying.Value); }
            if (!w.Classic)
                foreach (var chip in view.chips) chip.SetDim(paying.HasValue && chip.domain != paying.Value);
        }
        if (w.Classic)
        {
            if (drawer.HasValue) PlacePayingAmounts();
            UpdateClassicTagBounds();
            // An open tip chooses its position against this frame's bounds in LateUpdate.
            if (!tipPanel) SetClassicTagVisibility(null);
        }
    }

    void ProvinceCard(ProvinceView p)
    {
        if (w.Classic) { ClassicProvinceCard(p); return; }
        float top = Option == MapUiOption.C ? 72 : 20;
        const float width = 372, inner = 336;
        float max = 1060 - top;
        var card = w.Panel(layout, "Province card", 1524, top, width, max);
        float y = 14;
        var state = GMProvinceTag.StateWords(p);
        w.Text(card, state.ToUpperInvariant(), 18, y, inner, 26, 19, p.attackable ? GMUIStyle.Gold : Dim, true); y += 26;
        w.Text(card, p.name, 18, y, inner, 47, 37, Paper, true); y += 49;
        var kind = w.Box(card, "Battle kind", 18, y, inner, 33);
        var kindMark = w.Icon(kind, KindIcon(p), 0, 2, 28, GMMapWords.Ranked(p) ? GMMapWords.Red : Bronze);
        if (p.kind == "Lord") Bind(kindMark.rectTransform, "card-lord-mark", () => GMMapWords.Lord(p), 2);
        w.Text(kind, p.battle + " · " + GMMapWords.Kind(p), 35, 0, inner - 35, 33, 23, Paper, true);
        Bind(kind, "card-kind", () => new(GMMapWords.Kind(p), GMMapWords.BattleLine(p)), 2); y += 35;
        if (p.kind == "Lord" || p.kind == "Boss")
        {
            var lord = w.Text(card, p.lordName, 20, y, inner, 32, 24, GMMapWords.Red, true);
            Bind(lord.rectTransform, "card-lord", () => p.kind == "Lord" ? GMMapWords.Lord(p) : GMMapWords.Key("Regent"), 2); y += 33;
        }
        var enemy = w.Text(card, GMMapWords.EnemyLabel(p), 19, y, inner, 30, 22, GMMapWords.Demons(p) ? GMMapWords.Ember : GMMapWords.Dead);
        Bind(enemy.rectTransform, "card-enemy", () => GMMapWords.Enemy(p), 2); y += 32;
        var danger = w.Text(card, "Danger " + p.danger, 19, y, 102, 29, 21, Paper, true);
        Bind(danger.rectTransform, "card-danger-label", () => GMMapWords.Danger(p), 2);
        DangerPips(card, p, 125, y + 4, 23, 19, "card-danger/"); y += 37;
        if (p.held || !p.attackable)
        {
            string counted = string.Join(", ", GMMapWords.Pays(p).Select(d => $"+{GMMapWords.Gain(p, d)} {d}"));
            string stateLine = p.held ? counted.Length > 0 ? "Yours. Its points are counted: " + counted + "." : "Yours. This is your home province." :
                "Locked. Take a province that borders it first.";
            Line(stateLine, () => GMMapWords.Tag(p), "card-state", Paper);
        }
        if (!p.held)
        {
            Section("If you win", "card-win", () => new("If you win", "Points are rolled for each province, so some pay more than others."));
            foreach (var d in GMMapWords.Pays(p))
            {
                int gain = GMMapWords.Gain(p, d), after = GMMapWords.Points(d) + gain;
                var next = GMMapWords.Next(d, after);
                var row = w.Panel(card, "Reward " + d, 18, y, inner, 53, true);
                w.Icon(row, GMUIStyle.DomainIcon(d), 8, 9, 28, GMUIStyle.DomainColor(d));
                w.Text(row, $"+{gain} {d}", 42, 0, 120, 26, 21, GMUIStyle.DomainColor(d), true);
                w.Text(row, GMMapWords.Change(d, gain), 160, 0, 168, 26, 21, Paper, true);
                var threshold = w.Text(row, next != null ? $"{next.rank - after} more for {next.name}" : "All thresholds reached", 42, 25, 282, 25, 20, Dim);
                if (next != null) Bind(threshold.rectTransform, "reward-threshold/" + d, () => GMMapWords.Threshold(d, next.rank), 2, domain: d);
                Bind(row, "reward/" + d, () => GMMapWords.Reward(p, d), 2, domain: d); y += 56;
            }
            var gains = GMMapWords.Pays(p).SelectMany(d => GMMapWords.Unlocks(d, GMMapWords.Gain(p, d))).ToArray();
            if (gains.Length == 0) Line("Switches on now: nothing", () => GMMapWords.Tag(p), "card-bonuses", Dim);
            else foreach (var b in gains) Line("Switches on now: <b>" + b.name + "</b>. " + b.line, () => GMMapWords.Threshold(b.domain, b.rank), "unlock/" + b.name, Paper);
            int i = 0;
            foreach (string loot in GMGear.Loot(p)) Line("Loot: " + loot, () => new("Loot", loot), "card-loot/" + i++, Paper);
            Line($"Levels: about {Progression.Picks(GMMapWords.Taken)} picks here", GMMapWords.Level, "card-levels", Paper);
        }
        Section("The battle", "card-battle", () => new(p.battle, GMMapWords.BattleLine(p)));
        Line(GMMapWords.BattleLine(p), () => new(p.battle, GMMapWords.BattleLine(p)), "card-battle-line", Paper);
        int skulls = GMMapWords.Skulls(p);
        Line(skulls > 0 ? "Skulls: " + skulls + ". " + GMMapWords.SkullEffect(p) : "Skulls: none",
            () => skulls > 0 ? GMMapWords.Skull(p) : new("Skulls: none", "No reinforcements from a lost battle."), "card-skulls", skulls > 0 ? GMMapWords.Red : Dim);
        if (p.attackable && GameState.BattleDomainPool?.Count >= 4)
        {
            int count = GameState.BattleDomains.Count;
            w.Text(card, $"Domains for this battle · {count} of 3 on", 18, y, inner, 31, 21, Paper, true); y += 32;
            for (int i = 0; i < GameState.BattleDomainPool.Count; i++)
            {
                var d = GameState.BattleDomainPool[i]; bool on = GameState.BattleDomains.Contains(d);
                var toggle = w.Box(card, "Toggle " + d, 18 + (i % 2) * 170, y + (i / 2) * 32, 163, 30);
                var skin = w.Prefab(toggle, "Button_DarkFantasyMenus_Toggle_01", 0, 0, 163, 30);
                foreach (var image in skin.GetComponentsInChildren<Image>(true))
                    if (image.name == "SPR_Active") { image.gameObject.SetActive(on); image.color = Bronze; }
                w.Icon(toggle, GMUIStyle.DomainIcon(d), 6, 4, 21, GMUIStyle.DomainColor(d));
                w.Text(toggle, d + (on ? " · On" : " · Off"), 32, 0, 125, 30, 20, on ? Paper : Dim);
                Bind(toggle, "toggle/" + d, () => GMMapWords.DomainText(d, d.ToString(), (on ? "On: " : "Off: ") +
                    d + " skills and cards " + (on ? "can" : "cannot") + " be offered in this battle. Three Domains at most."), 2, () => screen.ToggleBattleDomain(d));
            }
            y += 32 * ((GameState.BattleDomainPool.Count + 1) / 2);
            if (screen.DomainWarning.Length > 0) Line(screen.DomainWarning, () => new("Domains for this battle", screen.DomainWarning), "domain-warning", GMUIStyle.Gold);
        }
        if (p.attackable && GameState.Sigils?.Count > 0)
        {
            var sigils = GameState.Sigils;
            int n = Mathf.Max(0, sigils.FindIndex(s => s.id == GameState.CarriedSigilId));
            var s = sigils[n];
            Button(card, "sigil", "Sigil · " + s.name, 18, y, inner, 37, () => new(s.name, s.effect),
                () => GameRequests.ChooseSigil?.Invoke(sigils[(n + 1) % sigils.Count].id), 2); y += 41;
        }
        // Step 7 will insert Army/Event and Risks here, before the pinned Attack footer.
        float height = Mathf.Min(max, y + 80);
        card.sizeDelta = new Vector2(width, height);
        if (y > height - 75)
        {
            var children = new List<RectTransform>();
            for (int i = 2; i < card.childCount; i++) children.Add((RectTransform)card.GetChild(i));
            var sc = w.Scroll(card, "Battle details", 0, 14, width, height - 89);
            sc.content.sizeDelta = new Vector2(width, y);
            foreach (var child in children) child.SetParent(sc.content, false);
            sc.scroll.verticalNormalizedPosition = 1;
        }
        bool can = p.attackable && !p.held && !GMMapScreen.NoDomainOn;
        string caption = p.held ? "Yours" : !p.attackable ? "Locked" : can ? "Attack" : "Choose a Domain";
        var attack = Button(card, "attack", caption, 25, height - 65, 322, 49, () => new(caption, can ? "Attack " + p.name + "." : state),
            () => { if (can) GameRequests.AttackProvince?.Invoke(p.id); }, 2);
        attack.interactable = can;
        screen.attack = attack;
        if (!can) attack.gameObject.AddComponent<CanvasGroup>().alpha = .65f;
        void Section(string label, string id, Func<MapTip> tip)
        {
            w.Prefab(card, GMMapArt.Break, 18, y, inner, 8); y += 9;
            var t = w.Text(card, label.ToUpperInvariant(), 18, y, inner, 32, 23, Bronze, true);
            Bind(t.rectTransform, id, tip, 2); y += 34;
        }
        void Line(string label, Func<MapTip> tip, string id, Color color)
        {
            var t = w.Text(card, label, 20, y, inner - 4, 30, 21, color);
            t.enableAutoSizing = false;
            float h = Mathf.Ceil(t.GetPreferredValues(label, inner - 4, 0).y) + 5;
            t.rectTransform.sizeDelta = new Vector2(inner - 4, h);
            Bind(t.rectTransform, id, tip, 2); y += h + 3;
        }
    }
}
