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
    // The serialized card and its controls are loaned to B's layout while visible.
    // Restore them before discarding a layout, so subsequent selections still
    // populate the original references (including the persistent toggle listeners).
    readonly List<Action> returnCardParts = new();
    int cardPage, sourcePage;
    ProvinceView cardProvince;
    string cardArmy, cardEvent;
    readonly List<(string risk, Toggle toggle, TMP_Text state, Outline frame)> riskButtons = new();

    static bool SpecialArmy(ProvinceView p) => !string.IsNullOrEmpty(p.army) && p.army != "The Muster";
    static MapTip ArmyTip(ProvinceView p) => new("Army: " + p.army, p.armyLine);
    static int RiskCount(ProvinceView p) => p.attackable && !p.held ? p.risks?.Count ?? 0 : 0;

    // Plan can publish a new view list or change the selected view in place.
    bool SyncBattleRows()
    {
        var views = GameState.Provinces;
        if (tagViews.Count != (views?.Count ?? 0)) return false;
        for (int i = 0; i < tagViews.Count; i++)
            if (tagViews[i].province != views[i] || tagViews[i].armyMark != SpecialArmy(views[i])) return false;
        var p = cardProvince;
        if (p == null) return true;
        if (p.army != cardArmy || p.eventName != cardEvent || RiskCount(p) != riskButtons.Count) return false;
        for (int i = 0; i < riskButtons.Count; i++)
        {
            var (risk, toggle, state, frame) = riskButtons[i];
            if (p.risks[i] != risk) return false;
            bool on = p.risksTaken?.Contains(risk) == true;
            if (toggle.isOn != on) toggle.SetIsOnWithoutNotify(on);
            string value = on ? "On" : "Off";
            if (state.text == value) continue;
            state.text = value;
            toggle.graphic.gameObject.SetActive(on);
            frame.effectColor = on ? GMUIStyle.Gold : Bronze;
        }
        return true;
    }

    void SetRisk(string province, string risk, bool on)
    {
        var p = Selected;
        if (p == null || p.id != province || RiskCount(p) == 0 || !p.risks.Contains(risk)) return;
        var choice = p.risks.Where(name => p.risksTaken?.Contains(name) == true).ToList();
        if (choice.Contains(risk) == on) return;
        if (on) choice.Add(risk);
        else choice.Remove(risk);
        GameRequests.ChooseRisks?.Invoke(choice);
        if (controllerHints && lastProvinces != GameState.Provinces) focusAfterBuild = "risk/" + risk;
    }

    void ReturnCard()
    {
        for (int i = returnCardParts.Count - 1; i >= 0; --i) returnCardParts[i]();
        returnCardParts.Clear();
        riskButtons.Clear();
        cardProvince = null;
    }

    void Borrow(RectTransform part, Transform parent, float x, float y, float width, float height, float scale = .5f)
    {
        var home = part.parent;
        var min = part.anchorMin; var max = part.anchorMax; var pivot = part.pivot;
        var pos = part.anchoredPosition; var size = part.sizeDelta; var originalScale = part.localScale;
        bool active = part.gameObject.activeSelf;
        returnCardParts.Add(() =>
        {
            part.SetParent(home, false);
            part.anchorMin = min; part.anchorMax = max; part.pivot = pivot;
            part.sizeDelta = size; part.anchoredPosition = pos; part.localScale = originalScale;
            part.gameObject.SetActive(active);
        });
        part.SetParent(parent, false);
        NativePosition(part, x, y, width, height, scale);
        part.gameObject.SetActive(true);
    }

    void ClassicProvinceCard(ProvinceView p)
    {
        const float width = 396, inset = 15, inner = width - 2 * inset, maxHeight = 1038;
        screen.RefreshProvince(p);
        cardProvince = p;
        cardArmy = p.army;
        cardEvent = p.eventName;
        var shell = w.Box(layout, "Province card", 1920 - width - 24, 20, width, maxHeight);
        w.Image(shell, null, Oak).raycastTarget = true;
        var panel = (RectTransform)screen.provincePanel.transform;
        Borrow(panel, shell, 0, 0, width, maxHeight);
        foreach (Transform part in panel)
        {
            if (part.name == "Texture" || part.name == "SPR_Rule") continue;
            bool active = part.gameObject.activeSelf;
            returnCardParts.Add(() => part.gameObject.SetActive(active));
            part.gameObject.SetActive(false);
        }

        Borrow(screen.stateRibbon.rectTransform, shell, (width - 280) / 2, 10, 280, 31);
        var title = screen.provinceName;
        title.enableAutoSizing = false;
        title.fontSize = title.fontSizeMax;
        title.textWrappingMode = TextWrappingModes.Normal;
        float titleHeight = Mathf.Ceil(title.GetPreferredValues(p.name, inner * 2, Mathf.Infinity).y * .5f) + 5;
        Borrow(title.rectTransform, shell, inset, 45, inner, titleHeight);
        float bodyTop = 48 + titleHeight;
        var rows = new List<RectTransform>();
        RectTransform Row(string name, float height)
        {
            var row = w.Box(shell, name, inset, 0, inner, height);
            rows.Add(row);
            return row;
        }
        GMMapHit Inspect(RectTransform native, string id, Func<MapTip> tip, Action action = null)
        {
            var hit = Face(native, id, tip, 2, action);
            returnCardParts.Add(() => Discard(hit));
            return hit;
        }
        RectTransform OriginalRow(TMP_Text field, string id, Func<MapTip> tip)
        {
            var original = (RectTransform)field.transform.parent;
            var row = Row(original.name, 33);
            Borrow(original, row, 0, 0, inner, 33);
            Inspect(original, id, tip);
            return original;
        }
        void Line(string label, string id, Func<MapTip> tip, Color ink)
        {
            var row = Row(id, 30);
            var text = w.Text(row, label, 9, 2, inner - 18, 30, 19, ink);
            float h = FitHeight(text, inner - 18);
            row.sizeDelta = new Vector2(inner, h + 4);
            Bind(row, id, tip, 2);
        }
        void Heading(string label, string id, Func<MapTip> tip)
        {
            var row = Row(label, 33);
            w.ClassicPlate(row, screen.lootBlock.GetComponent<Image>());
            var caption = Instantiate(screen.lootBlock.transform.Find("Caption").GetComponent<TMP_Text>(), row, false);
            caption.text = label.ToUpperInvariant();
            NativePosition(caption.rectTransform, 9, 0, inner - 18, 33);
            caption.enableAutoSizing = false;
            Bind(row, id, tip, 2);
        }

        OriginalRow(screen.kindLabel, "card-kind", () => new(GMMapWords.Kind(p), GMMapWords.BattleLine(p)));
        screen.kindLabel.text = p.battle + " · " + GMMapWords.Kind(p);
        screen.kindIcon.sprite = KindIcon(p);
        if (p.kind == "Lord")
        {
            var mark = Inspect(screen.kindIcon.rectTransform, "card-lord-mark", () => GMMapWords.Lord(p));
            mark.transform.parent.SetAsLastSibling();
        }
        if (!string.IsNullOrEmpty(p.lordName))
        {
            OriginalRow(screen.lordLabel, "card-lord", () => p.kind == "Lord" ? GMMapWords.Lord(p) : GMMapWords.Key("Regent"));
            // Leave the caption its own column even for the longest Lord name.
            GMBuildSheet.TL(screen.lordLabel.rectTransform, 128, 0, inner * 2 - 149, 66);
        }
        var faction = OriginalRow(screen.factionLabel, "card-enemy", () => GMMapWords.Enemy(p));
        faction.Find("Caption").GetComponent<TMP_Text>().text = "Enemy";
        screen.factionLabel.text = p.kind == "Home" ? "Home garrison" : GMMapWords.Demons(p) ? "The demons" : "The dead";
        var danger = OriginalRow(screen.dangerLabel, "card-danger/" + p.id, () => GMMapWords.Danger(p));
        danger.Find("Caption").GetComponent<TMP_Text>().text = "Danger " + p.danger;
        if (p.held || !p.attackable)
            Line(p.held ? "Yours. " + (p.kind == "Home" ? "This is your home province." : "Its points are counted: " +
                string.Join(", ", GMMapWords.Pays(p).Select(d => $"+{GMMapWords.Gain(p, d)} {d}")) + ".") :
                "Locked. Take a province that borders it first.", "card-state", () => GMMapWords.Tag(p), Paper);

        if (!p.held)
        {
            Heading("If you win", "card-win", () => new("If you win", "Points are rolled for each province, so some pay more than others."));
            foreach (var d in GMMapWords.Pays(p))
            {
                int gain = GMMapWords.Gain(p, d), after = GMMapWords.Points(d) + gain;
                var row = Row("Reward " + d, 51);
                w.ClassicPlate(row, screen.rewardChips[0].GetComponent<Image>());
                var color = GMUIStyle.DomainColor(d);
                w.Icon(row, GMMapWords.DomainIcon(d), 9, 6, 24, color);
                w.Text(row, $"+{gain} {d}", 38, 1, 124, 26, 21, color, true);
                w.Text(row, GMMapWords.Change(d, gain), 162, 1, inner - 172, 26, 21, Paper, true, TextAlignmentOptions.Right);
                var next = GMMapWords.Next(d, after);
                var label = w.Text(row, next == null ? "All thresholds reached" : $"{next.rank - after} more for {next.name}",
                    38, 26, inner - 46, 25, 19, Dim);
                if (next != null) Bind(label.rectTransform, "reward-threshold/" + d, () => GMMapWords.Threshold(d, next.rank), 2);
                Bind(row, "reward/" + d, () => GMMapWords.Reward(p, d), 2);
            }
            var gains = GMMapWords.Pays(p).SelectMany(d => GMMapWords.Unlocks(d, GMMapWords.Gain(p, d))).ToArray();
            if (gains.Length == 0) Line("Switches on now: nothing", "card-bonuses", () => GMMapWords.Tag(p), Dim);
            foreach (var b in gains) Line("Switches on now: <b>" + b.name + "</b>. " + b.line, "unlock/" + b.name,
                () => GMMapWords.Threshold(b.domain, b.rank), Paper);

            var loot = GMGear.Loot(p);
            if (loot.Count > 0)
            {
                var original = (RectTransform)screen.lootBlock.transform;
                var lines = new List<TMP_Text>(loot.Count);
                float yLoot = 54;
                for (int i = 0; i < loot.Count; i++)
                {
                    var text = i == 0 ? screen.lootText : Instantiate(screen.lootText, original, false);
                    lines.Add(text);
                    if (i > 0) returnCardParts.Add(() => Discard(text));
                    string line = loot[i];
                    text.text = line; text.enableAutoSizing = false; text.textWrappingMode = TextWrappingModes.Normal;
                    float h = FitHeight(text, inner * 2 - 44);
                    GMBuildSheet.TL(text.rectTransform, 22, yLoot, inner * 2 - 44, h);
                    yLoot += h;
                }
                var row = Row("Loot", (yLoot + 8) / 2);
                Borrow(original, row, 0, 0, inner, row.rect.height);
                // Add hit faces after cloning the text so no clone inherits another line's action.
                for (int i = 0; i < lines.Count; i++)
                {
                    string line = lines[i].text;
                    Inspect(lines[i].rectTransform, "card-loot/" + i, () => new("Loot here", line));
                }
            }
            Line($"Levels: about {Progression.Picks(GMMapWords.Taken)} picks here", "card-levels", GMMapWords.Level, Paper);
        }
        Heading("The battle", "card-battle", () => new(p.battle, GMMapWords.BattleLine(p)));
        Line(GMMapWords.BattleLine(p), "card-battle-line", () => new(p.battle, GMMapWords.BattleLine(p)), Paper);
        int skulls = GMMapWords.Skulls(p);
        Line(skulls > 0 ? $"Skulls: {skulls}. " + GMMapWords.SkullEffect(p) : "Skulls: none", "card-skulls",
            () => skulls > 0 ? GMMapWords.Skull(p) : new("Skulls: none", "No reinforcements from a lost battle."), skulls > 0 ? GMMapWords.Red : Dim);
        void BattleRow(string label, string id, Func<MapTip> tip)
        {
            var row = Row(label, 33);
            w.ClassicPlate(row, screen.factionLabel.transform.parent.GetComponent<Image>());
            w.Text(row, label, 9, 1, inner - 18, 31, 22, Paper);
            Bind(row, id, tip, 2);
        }
        if (!string.IsNullOrEmpty(p.army)) BattleRow("Army: " + p.army, "card-army", () => ArmyTip(p));
        if (!string.IsNullOrEmpty(p.eventName))
            BattleRow("Event: " + p.eventName, "card-event", () => new("Event: " + p.eventName, p.eventLine));

        if (p.attackable && !p.held && GameState.BattleDomainPool?.Count >= 4)
        {
            var original = (RectTransform)screen.domainBlock.transform;
            float h = original.sizeDelta.y / 2;
            var row = Row("Domains for this battle", h);
            Borrow(original, row, 0, 0, inner, h);
            screen.domainCaption.enableAutoSizing = false;
            screen.domainCaption.fontSize = screen.domainCaption.fontSizeMax;
            screen.domainCaption.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, inner * 2 - 40);
            for (int i = 0; i < GameState.BattleDomainPool.Count && i < screen.domainChips.Length; i++)
            {
                var d = GameState.BattleDomainPool[i];
                bool on = GameState.BattleDomains.Contains(d);
                var chip = (RectTransform)screen.domainChips[i].transform;
                screen.domainChipIcons[i].sprite = GMMapWords.DomainIcon(d);
                GMBuildSheet.TL(chip, 12 + i % 3 * (inner * 2 - 24) / 3, 56 + i / 3 * 72, (inner * 2 - 44) / 3, 64);
                var label = screen.domainChipLabels[i];
                label.enableAutoSizing = false; label.fontSize = label.fontSizeMax;
                label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, chip.rect.width - 112);
                Inspect(chip, "toggle/" + d, () => GMMapWords.DomainText(d, d.ToString(), (on ? "On. " : "Off. ") +
                    d + " skills and cards " + (on ? "can" : "cannot") + " be offered in this battle. Three Domains at most."),
                    () => screen.ToggleBattleDomain(d));
            }
            screen.domainHint.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, inner * 2 - 40);
        }
        if (p.attackable && GameState.Sigils?.Count > 0)
        {
            var original = (RectTransform)screen.sigilBlock.transform;
            var name = screen.sigilName;
            name.enableAutoSizing = false; name.fontSize = name.fontSizeMax;
            name.textWrappingMode = TextWrappingModes.Normal;
            float textWidth = inner * 2 - 150;
            float nameHeight = FitHeight(name, textWidth);
            GMBuildSheet.TL(name.rectTransform, 134, 50, textWidth, nameHeight);
            var effect = screen.sigilEffect;
            effect.enableAutoSizing = false;
            effect.fontSize = effect.fontSizeMax;
            float effectHeight = FitHeight(effect, textWidth);
            float effectTop = 54 + nameHeight;
            GMBuildSheet.TL(effect.rectTransform, 134, effectTop, textWidth, effectHeight);
            var row = Row("Sigil", Mathf.Max(95, (effectTop + effectHeight + 10) / 2));
            Borrow(original, row, 0, 0, inner, row.rect.height);
            MapTip SigilTip() => new(screen.sigilName.text, effect.text);
            Inspect(screen.sigilName.rectTransform, "sigil", SigilTip, () => screen.sigilNext.onClick.Invoke());
            Inspect(effect.rectTransform, "sigil-effect", SigilTip);
            if (GameState.Sigils.Count > 1)
            {
                Inspect((RectTransform)screen.sigilPrev.transform, "sigil-previous", SigilTip, () => screen.sigilPrev.onClick.Invoke());
                Inspect((RectTransform)screen.sigilNext.transform, "sigil-next", SigilTip, () => screen.sigilNext.onClick.Invoke());
            }
        }

        const float navigation = 42, gap = 3;
        int risks = RiskCount(p);
        const float riskHeader = 30, riskStep = 40, riskHeight = 32;
        // The Attack frame extends 60 native units above its hit area at .625 scale.
        // Reserve that ornament and a gap below the last chip, on every card page.
        const float attackWithSpikes = 77 + 60 * .625f + 16;
        float riskRowsHeight = riskHeader + ((risks + 1) / 2) * riskStep;
        float footer = risks > 0 ? attackWithSpikes + riskRowsHeight : 96;
        float natural = rows.Sum(row => row.rect.height + gap);
        float height = Mathf.Min(maxHeight, bodyTop + natural + footer);
        shell.sizeDelta = new Vector2(width, height);
        panel.sizeDelta = shell.sizeDelta * 2;
        bool pages = natural > maxHeight - bodyTop - footer;
        float end = height - footer - (pages ? navigation : 0);
        var viewport = w.Box(shell, "Battle details", inset, bodyTop, inner, end - bodyTop);
        var pageOf = new List<int>();
        int page = 0;
        float y = bodyTop;
        foreach (var row in rows)
        {
            if (y > bodyTop && y + row.rect.height > end) { page++; y = bodyTop; }
            row.anchoredPosition = new Vector2(inset, -y);
            pageRows.Add((viewport, row));
            y += row.rect.height + gap;
            pageOf.Add(page);
        }
        cardPage = Mathf.Clamp(cardPage, 0, page);
        for (int i = 0; i < rows.Count; i++) rows[i].gameObject.SetActive(pageOf[i] == cardPage);
        if (pages) PageButtons(shell, "battle", inset, height - footer - navigation, inner, cardPage, page + 1,
            n => { cardPage = n; dirty = true; });

        if (risks > 0)
        {
            var group = w.Box(shell, "Risks", inset, height - footer, inner, riskRowsHeight);
            w.Text(group, "Risks", 9, 0, inner - 18, riskHeader, 22, GMUIStyle.Gold, true);
            const float side = 6, between = 8;
            float chipWidth = (inner - 2 * side - between) / 2;
            // Spare Domain chips retain the prefab's neutral plate when the live chips take their Domain colours.
            var chipPlate = screen.domainChipPlates.FirstOrDefault(im => im && !im.transform.parent.gameObject.activeSelf)
                ?? screen.domainChipPlates[0];
            for (int i = 0; i < risks; i++)
            {
                int index = i;
                string risk = p.risks[i];
                var chip = w.Box(group, risk, side + i % 2 * (chipWidth + between), riskHeader + i / 2 * riskStep, chipWidth, riskHeight);
                var native = GMDomainLedger.Rect(chip, "Domain chip");
                NativePosition(native, 0, 0, chipWidth, riskHeight);
                // Borrow only the Domain chip's visual parts. Its button has a saved Domain listener.
                var plate = Instantiate(chipPlate, native, false);
                var frame = plate.GetComponent<Outline>();
                frame.useGraphicAlpha = false;
                var label = Instantiate(screen.domainChipLabels[0], native, false);
                label.text = risk;
                label.enableAutoSizing = false;
                label.fontSize = label.fontSizeMax;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.color = Paper;
                const float tickSlot = 50, stateWidth = 56, padding = 12;
                float stateX = native.rect.width - tickSlot - stateWidth;
                GMBuildSheet.TL(label.rectTransform, padding, 0, stateX - padding, native.rect.height);
                var state = Instantiate(label, native, false);
                state.name = "State";
                state.text = "";
                state.alignment = TextAlignmentOptions.Center;
                GMBuildSheet.TL(state.rectTransform, stateX, 0, stateWidth, native.rect.height);
                var tick = Instantiate(screen.domainChipTicks[0], native, false);
                var toggle = native.gameObject.AddComponent<Toggle>();
                toggle.graphic = tick;
                toggle.targetGraphic = plate;
                toggle.transition = Selectable.Transition.None;
                toggle.toggleTransition = Toggle.ToggleTransition.None;
                toggle.navigation = new Navigation { mode = Navigation.Mode.None };
                toggle.onValueChanged.AddListener(on => SetRisk(p.id, risk, on));
                riskButtons.Add((risk, toggle, state, frame));
                // The B2 hit handles pointer, submit and hover for the complete chip.
                foreach (var art in native.GetComponentsInChildren<Graphic>(true)) art.raycastTarget = false;
                Bind(chip, "risk/" + risk, () => new(risk, index < (p.riskLines?.Count ?? 0) ? p.riskLines[index] : ""),
                    2, () => toggle.isOn = !toggle.isOn);
            }
            SyncBattleRows();
        }
        bool can = p.attackable && !p.held && !GMMapScreen.NoDomainOn;
        Borrow((RectTransform)screen.attack.transform, shell, (width - 300) / 2, height - 77, 300, 62.5f, .625f);
        var action = Inspect((RectTransform)screen.attack.transform, "attack",
            () => new(screen.attackLabel.text, can ? "Attack " + p.name + "." : GMProvinceTag.StateWords(p)), () => screen.attack.onClick.Invoke());
        action.interactable = can;
    }

    static float FitHeight(TMP_Text label, float width)
    {
        float height = Mathf.Ceil(label.GetPreferredValues(label.text, width, Mathf.Infinity).y) + 5;
        label.rectTransform.sizeDelta = new Vector2(width, height);
        return height;
    }

    void PageButtons(RectTransform parent, string id, float x, float y, float width, int page, int count, Action<int> show)
    {
        bool sources = id == "sources";
        float buttonWidth = sources ? 134 : 108, height = sources ? SourcePagerHeight : 38;
        w.Text(parent, $"{page + 1} / {count}", x + buttonWidth, y, width - 2 * buttonWidth, height, 20, Paper, true, TextAlignmentOptions.Center);
        Page("Previous", x, -1);
        Page("Next", x + width - buttonWidth, 1);
        void Page(string caption, float left, int step)
        {
            int n = page + step;
            var hit = Button(parent, id + "/" + caption, caption, left, y, buttonWidth, height,
                () => new(caption, "Change page."), () => { ClearPin(); show(n); focusAfterBuild = id + "/" + (n + step < 0 || n + step >= count ? (step > 0 ? "Previous" : "Next") : caption); });
            hit.interactable = n >= 0 && n < count;
        }
    }
}
