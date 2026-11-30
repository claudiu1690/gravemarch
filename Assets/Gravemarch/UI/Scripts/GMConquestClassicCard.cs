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
    // The serialized card and its controls are loaned to the conquest layout while visible.
    // Restore them before discarding a layout, so subsequent selections still
    // populate the original references (including the persistent toggle listeners).
    readonly List<Action> returnCardParts = new();
    int cardPage, sourcePage;
    ProvinceView cardProvince;
    RectTransform provinceCardFrame;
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
            if (tagViews[i].province != views[i] || (w.Classic && tagViews[i].armyMark != SpecialArmy(views[i]))) return false;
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
        provinceCardFrame = null;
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

    void ProvinceCard(ProvinceView p)
    {
        const float inset = 15;
        const float riskSide = 6, riskGap = 8, tickSlot = 50, stateWidth = 56, padding = 12;
        int risks = RiskCount(p);
        float width = p.isStronghold ? 616 : 488;
        if (risks > 0)
        {
            // Each of the paired plates has its own state and check mark. Measure
            // the longest caption in the prefab font before reserving those slots.
            var type = screen.domainChipLabels[0];
            float labelWidth = p.risks.Max(r => type.GetPreferredValues(GMMapWords.RiskLabel(r), Mathf.Infinity, Mathf.Infinity).x);
            width = Mathf.Max(width, Mathf.Ceil(labelWidth) + padding * 2 + tickSlot + stateWidth + 2 * (riskSide + inset) + riskGap);
        }
        float inner = width - 2 * inset;
        float top = Option == MapUiOption.C ? 72 : 20, maxHeight = 1058 - top;
        screen.RefreshProvince(p);
        cardProvince = p;
        cardArmy = p.army;
        cardEvent = p.eventName;
        var shell = w.Box(layout, "Province card", 1920 - width - 24, top, width, maxHeight);
        provinceCardFrame = shell;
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
        void Detail(string label, string id, Func<MapTip> tip, Color ink, Sprite icon = null, bool singleLine = false)
        {
            var row = Row(id, 34);
            w.ClassicPlate(row, screen.rewardChips[0].GetComponent<Image>());
            float left = icon ? 43 : 10, available = inner - left - 10;
            var text = w.Text(row, label, left, 3, available, 28, 20, ink);
            if (singleLine)
                FitLine(text);
            else
            {
                text.enableAutoSizing = false;
                text.textWrappingMode = TextWrappingModes.Normal;
                float h = Mathf.Max(28, FitHeight(text, available));
                text.rectTransform.sizeDelta = new Vector2(available, h);
                row.sizeDelta = new Vector2(inner, h + 6);
            }
            if (icon) w.Icon(row, icon, 9, (row.rect.height - 26) / 2, 26, ink);
            Bind(row, id, tip, 2);
        }
        void CaptionPlate(RectTransform row, string label)
        {
            w.ClassicPlate(row, screen.lootBlock.GetComponent<Image>());
            var caption = Instantiate(screen.lootBlock.transform.Find("Caption").GetComponent<TMP_Text>(), row, false);
            caption.gameObject.SetActive(true);
            caption.text = label.ToUpperInvariant();
            NativePosition(caption.rectTransform, 9, 0, inner - 18, row.rect.height);
            caption.enableAutoSizing = false;
        }
        void Heading(string label, string id, Func<MapTip> tip)
        {
            var row = Row(label, 33);
            CaptionPlate(row, label);
            Bind(row, id, tip, 2);
        }

        var summary = Row("Battle and danger", 36);
        w.ClassicPlate(summary, screen.kindLabel.transform.parent.GetComponent<Image>());
        float dangerWidth = 171, kindWidth = inner - dangerWidth;
        var kind = w.Box(summary, "Battle kind", 0, 0, kindWidth, 36);
        Bind(kind, "card-kind", () => new(GMMapWords.Kind(p), GMMapWords.BattleLine(p)), 2);
        var mark = w.Icon(kind, KindIcon(p), 9, 5, 26, GMMapWords.Ranked(p) ? GMMapWords.Red : Bronze);
        if (p.kind == "Lord") Bind(mark.rectTransform, "card-lord-mark", () => GMMapWords.Lord(p), 2);
        FitLine(w.Text(kind, GMMapWords.BattleWord(p) + " · " + GMMapWords.Kind(p), 43, 0, kindWidth - 48, 36, 22, Paper, true));
        var danger = w.Box(summary, "Danger", kindWidth, 0, dangerWidth, 36);
        Bind(danger, "card-danger/" + p.id, () => GMMapWords.Danger(p), 2);
        FitLine(w.Text(danger, "Danger " + p.danger, 0, 0, 78, 36, 19, Paper));
        for (int i = 0; i < screen.dangerPips.Length; i++)
            Borrow(screen.dangerPips[i].rectTransform, danger, 80 + i * 17, 10, 16, 16);
        Detail(GMMapWords.EnemyLabel(p), "card-enemy", () => GMMapWords.Enemy(p), screen.factionLabel.color);
        if (!string.IsNullOrEmpty(p.lordName))
            Detail(p.lordName, "card-lord", () => p.kind == "Lord" ? GMMapWords.Lord(p) : GMMapWords.Key("Regent"), GMMapWords.Red);
        if (p.held || !p.attackable)
            Detail(p.held ? "Yours. " + (p.kind == "Home" ? "This is your home province." : "Its points are counted: " +
                string.Join(", ", GMMapWords.Pays(p).Select(d => $"+{GMMapWords.Gain(p, d)} {d}")) + ".") :
                "Locked. Take a province that borders it first.", "card-state", () => GMMapWords.Tag(p), Paper);

        if (!p.held)
        {
            Heading("Rewards", "card-win", () => new("Rewards", "What you take when you win this battle. Domain points are rolled per province, so some pay more."));
            foreach (var d in GMMapWords.Pays(p))
            {
                int gain = GMMapWords.Gain(p, d), after = GMMapWords.Points(d) + gain;
                var next = GMMapWords.Next(d, after);
                var row = Row("Reward " + d, next == null ? 34 : 56);
                w.ClassicPlate(row, screen.rewardChips[0].GetComponent<Image>());
                var color = GMUIStyle.DomainColor(d);
                w.Icon(row, GMMapWords.DomainIcon(d), 9, 4, 26, color);
                FitLine(w.Text(row, $"+{gain} {d}", 43, 1, 135, 30, 21, color, true));
                FitLine(w.Text(row, GMMapWords.Change(d, gain), 184, 1, inner - 195, 30, 21, Paper, true, TextAlignmentOptions.Right));
                if (next != null)
                {
                    var label = w.Text(row, $"{next.rank - after} more for {next.name}", 43, 30, inner - 54, 24, 19, Dim);
                    FitLine(label);
                    Bind(label.rectTransform, "reward-threshold/" + d, () => GMMapWords.Threshold(d, next.rank), 2);
                }
                Bind(row, "reward/" + d, () => GMMapWords.Reward(p, d), 2);
            }
            foreach (var b in GMMapWords.Pays(p).SelectMany(d => GMMapWords.Unlocks(d, GMMapWords.Gain(p, d))))
            {
                var tip = GMMapWords.Unlock(b);
                Detail("Unlocks " + b.name, "unlock/" + b.name, () => tip, tip.ink, tip.icon, true);
            }
            int i = 0;
            foreach (var reward in GMMapWords.RuneRewards(p))
                Detail(reward.label, "card-loot/" + i++, () => reward.tip, Paper, reward.tip.icon, true);
        }
        Heading("The fight", "card-battle", () => new(GMMapWords.BattleWord(p), GMMapWords.BattleLine(p)));
        Detail(GMMapWords.BattleLine(p), "card-battle-line", () => new(GMMapWords.BattleWord(p), GMMapWords.BattleLine(p)), Paper, KindIcon(p));
        if (!string.IsNullOrEmpty(p.army))
            Detail($"Army: {p.army}. {p.armyLine}", "card-army", () => ArmyTip(p), Paper, GMMapArt.Current.Sprite(GMMapArt.Swords));
        if (!string.IsNullOrEmpty(p.eventName))
            Detail($"Event: {p.eventName}. {p.eventLine}", "card-event", () => new("Event: " + p.eventName, p.eventLine),
                Paper, GMMapArt.Current.Sprite(GMMapArt.Mark + "Flag_01_Clean"));
        if (GMMapWords.Skulls(p) > 0)
            Detail(GMMapWords.SkullRow(p), "card-skulls", () => GMMapWords.Skull(p), Paper, GMMapWords.Skull(p).icon);

        if (p.attackable && !p.held && GameState.BattleDomainPool?.Count >= 4)
        {
            var original = (RectTransform)screen.domainBlock.transform;
            float h = original.sizeDelta.y / 2;
            var row = Row("Card Domains this battle", h);
            Borrow(original, row, 0, 0, inner, h);
            screen.domainCaption.enableAutoSizing = false;
            screen.domainCaption.fontSize = screen.domainCaption.fontSizeMax;
            screen.domainCaption.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, inner * 2 - 40);
            int columns = GMMapScreen.DomainColumns;
            float step = (inner * 2 - 16) / columns;
            for (int i = 0; i < GameState.BattleDomainPool.Count && i < screen.domainChips.Length; i++)
            {
                var d = GameState.BattleDomainPool[i];
                bool on = GameState.BattleDomains.Contains(d);
                var chip = (RectTransform)screen.domainChips[i].transform;
                screen.domainChipIcons[i].sprite = GMMapWords.DomainIcon(d);
                GMBuildSheet.TL(chip, 12 + i % columns * step, screen.domainHeaderHeight + i / columns * screen.domainRowHeight, step - 8, 64);
                var label = screen.domainChipLabels[i];
                FitLine(label);
                label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, chip.rect.width - 112);
                Inspect(chip, "toggle/" + d, () => GMMapWords.DomainText(d, d.ToString(), (on ? "On. " : "Off. ") +
                    d + " skills and cards " + (on ? "can" : "cannot") + " be offered in this battle. Three Domains at most."),
                    () => screen.ToggleBattleDomain(d));
            }
            screen.domainWarn.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, inner * 2 - 40);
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
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            float needed = row.rect.height;
            if ((row.name == "Rewards" || row.name == "The fight") && i + 1 < rows.Count)
                needed += gap + rows[i + 1].rect.height;
            if (y > bodyTop && y + needed > end) { page++; y = bodyTop; }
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
            CaptionPlate(w.Box(group, "Heading", 0, 0, inner, riskHeader - 3), "Risks");
            float chipWidth = (inner - 2 * riskSide - riskGap) / 2;
            // Spare Domain chips retain the prefab's neutral plate when the live chips take their Domain colours.
            var chipPlate = screen.domainChipPlates.FirstOrDefault(im => im && !im.transform.parent.gameObject.activeSelf)
                ?? screen.domainChipPlates[0];
            for (int i = 0; i < risks; i++)
            {
                string risk = p.risks[i];
                var chip = w.Box(group, risk, riskSide + i % 2 * (chipWidth + riskGap), riskHeader + i / 2 * riskStep, chipWidth, riskHeight);
                var native = GMDomainLedger.Rect(chip, "Domain chip");
                NativePosition(native, 0, 0, chipWidth, riskHeight);
                // Borrow only the Domain chip's visual parts. Its button has a saved Domain listener.
                var plate = Instantiate(chipPlate, native, false);
                var frame = plate.GetComponent<Outline>();
                frame.useGraphicAlpha = false;
                var label = Instantiate(screen.domainChipLabels[0], native, false);
                label.text = GMMapWords.RiskLabel(risk);
                label.enableAutoSizing = false;
                label.fontSize = label.fontSizeMax;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.color = Paper;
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
                Bind(chip, "risk/" + risk, () => GMMapWords.Risk(p, risk),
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

    static void FitLine(TMP_Text text)
    {
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.fontSizeMin = .7f * text.fontSizeMax;
        text.enableAutoSizing = true;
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
