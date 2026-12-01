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
    int cardPage, sourcePage;
    ProvinceView cardProvince;
    RectTransform provinceCardFrame;
    string cardArmy, cardEvent;
    readonly List<(string risk, Image off, Image on)> riskButtons = new();

    static bool SpecialArmy(ProvinceView p) => !string.IsNullOrEmpty(p.army) && p.army != "The Muster";
    static MapTip ArmyTip(ProvinceView p) => new("Army: " + p.army, p.armyLine);
    static int RiskCount(ProvinceView p) => p.attackable && !p.held ? p.risks?.Count ?? 0 : 0;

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
            var (risk, off, on) = riskButtons[i];
            if (p.risks[i] != risk) return false;
            bool selected = p.risksTaken?.Contains(risk) == true;
            off.color = selected ? GMMenuStyle.PlateTrim : GMMenuStyle.Gold;
            on.color = selected ? GMMenuStyle.Gold : GMMenuStyle.PlateTrim;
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
        if (controllerHints && lastProvinces != GameState.Provinces)
            focusAfterBuild = (on ? "risk/" : "risk-off/") + risk;
    }

    void ReturnCard()
    {
        riskButtons.Clear();
        cardProvince = null;
        provinceCardFrame = null;
    }

    void ProvinceCard(ProvinceView p)
    {
        const float width = 632, inset = 36, inner = width - 2 * inset;
        const float bodyTop = 179, rowGap = 8, pager = 66;
        float top = Option == MapUiOption.C ? 72 : 20;
        float maxHeight = 1058 - top;
        screen.RefreshProvince(p);
        cardProvince = p;
        cardArmy = p.army;
        cardEvent = p.eventName;
        var shell = w.Box(layout, "Province card", 1920 - width - 24, top, width, maxHeight);
        provinceCardFrame = shell;
        w.Style.Surface(shell, window: true);
        GMMenuStyle.Hit(shell);
        w.Style.Title(shell, p.name.ToUpperInvariant(), inset, 25, inner, 76, GMMenuStyle.WindowTitleSize);
        w.Style.Rule(shell, inset, 107, inner);
        w.Style.Label(shell, GMProvinceTag.StateWords(p), inset, 119, inner, 43, 24, Dim);

        var body = w.Panel(shell, "Battle details", inset, bodyTop, inner, 120);
        var rows = new List<RectTransform>();
        const float rowWidth = inner - 50;
        RectTransform Row(string name, float height)
        {
            var row = w.Box(body, name, 25, 0, rowWidth, height);
            rows.Add(row);
            return row;
        }
        void Detail(string label, string id, Func<MapTip> tip, Color ink, Sprite icon = null)
        {
            var row = Row(id, 66);
            float left = icon ? 66 : 22, available = rowWidth - left - 22;
            var text = w.Style.Label(row, label, left, 16, available, 34, 24, ink);
            float h = GMMenuStyle.TextHeight(text, available, 34) + 32;
            row.sizeDelta = new Vector2(rowWidth, h);
            if (icon) w.Icon(row, icon, 23, (h - 28) / 2, 28, ink);
            Bind(row, id, tip, 2);
        }
        void Heading(string label, string id, Func<MapTip> tip)
        {
            var row = Row(label, 60);
            w.Style.Bar(row, GMMenuStyle.IronTrim);
            w.Style.Label(row, label.ToUpperInvariant(), 24, 0, rowWidth - 48, 60, 30, heading: true).margin =
                new Vector4(6, 0, 0, 0);
            Bind(row, id, tip, 2);
        }

        var summary = Row("Battle and danger", 62);
        var kind = w.Box(summary, "Battle kind", 0, 0, 284, 62);
        w.Icon(kind, KindIcon(p), 22, 18, 26, GMMapWords.Ranked(p) ? GMMapWords.Red : Bronze);
        w.Style.Label(kind, GMMapWords.BattleWord(p) + " · " + GMMapWords.Kind(p), 60, 0, 205, 62, 24);
        Bind(kind, "card-kind", () => p.kind == "Lord" ? GMMapWords.Lord(p) : new(GMMapWords.Kind(p), GMMapWords.BattleLine(p)), 2);
        var danger = w.Box(summary, "Danger", 286, 0, rowWidth - 286, 62);
        w.Style.Label(danger, "Danger " + p.danger, 24, 0, 100, 62, 24);
        for (int i = 0; i < screen.dangerPips.Length; i++)
            w.Icon(danger, w.Style.Art.pip, 122 + i * 15, 25, 12, i < p.danger ? Bronze : Hollow);
        Bind(danger, "card-danger/" + p.id, () => GMMapWords.Danger(p), 2);
        Detail(GMMapWords.EnemyLabel(p), "card-enemy", () => GMMapWords.Enemy(p), Paper);
        if (!string.IsNullOrEmpty(p.lordName))
            Detail(p.lordName, "card-lord", () => p.kind == "Lord" ? GMMapWords.Lord(p) : GMMapWords.Key("Regent"), GMMapWords.Red);
        if (p.held || !p.attackable)
            Detail(p.held ? (p.kind == "Home" ? "This is your home province." : "You hold this province.") :
                "Take a bordering province to open this battle.", "card-state", () => GMMapWords.Tag(p), Paper);

        if (!p.held)
        {
            var pays = GMMapWords.Pays(p).ToArray();
            var loot = GMMapWords.RuneRewards(p).ToArray();
            if (pays.Length + loot.Length > 0)
                Heading("Rewards", "card-win", () => new("Rewards", "Earn these rewards by winning here."));
            foreach (var d in pays)
            {
                int gain = GMMapWords.Gain(p, d);
                Detail($"+{gain} {d}  ·  {GMMapWords.Points(d)} to {GMMapWords.Points(d) + gain}",
                    "reward/" + d, () => GMMapWords.Reward(p, d), GMMenuStyle.DomainInk(d), GMMapWords.DomainIcon(d));
            }
            foreach (var b in pays.SelectMany(d => GMMapWords.Unlocks(d, GMMapWords.Gain(p, d))))
            {
                var tip = GMMapWords.Unlock(b);
                Detail("Unlocks " + b.name, "unlock/" + b.name, () => tip, tip.ink, tip.icon);
            }
            int i = 0;
            foreach (var reward in loot)
                Detail(reward.label, "card-loot/" + i++, () => reward.tip, Paper, reward.tip.icon);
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
            Heading("Card Domains", "card-domains", () => new("Card Domains", "Choose up to three Domains for this battle."));
            var pool = GameState.BattleDomainPool;
            var row = Row("Card Domains this battle", 156 + 62 * ((pool.Count - 1) / 2));
            w.Style.Label(row, string.IsNullOrEmpty(screen.DomainWarning) ? "Choose up to three Domains." : screen.DomainWarning,
                22, 16, rowWidth - 44, 52, 24, Dim);
            const float chipWidth = 224;
            for (int i = 0; i < pool.Count; i++)
            {
                var d = pool[i];
                bool on = GameState.BattleDomains.Contains(d);
                var chip = w.Box(row, d.ToString(), 22 + i % 2 * 242, 70 + i / 2 * 62, chipWidth, 58);
                w.Style.Bar(chip, on ? GMMenuStyle.Gold : GMMenuStyle.PlateTrim);
                w.Icon(chip, GMMapWords.DomainIcon(d), 20, 15, 28, GMMenuStyle.DomainInk(d));
                w.Style.Label(chip, $"{d} · {(on ? "ON" : "OFF")}", 60, 0, 140, 58, 24, GMMenuStyle.DomainInk(d));
                Bind(chip, "toggle/" + d, () => GMMapWords.DomainText(d, d.ToString(), on ?
                    "These cards can be offered in this battle." : "These cards are off for this battle."),
                    2, () => screen.ToggleBattleDomain(d));
            }
        }
        if (p.attackable && GameState.Sigils?.Count > 0)
        {
            var row = Row("Sigil", 135);
            var sigil = screen.sigilName.text;
            var effect = screen.sigilEffect.text;
            MapTip SigilTip() => new(sigil, effect);
            w.Style.Socket(row, 22, 25, 60, screen.sigilIcon.sprite, GMMenuStyle.IronTrim);
            w.Style.Label(row, screen.sigilCount.text, 100, 17, rowWidth - 124, 44, 24, Bronze);
            var name = w.Style.Label(row, sigil, 100, 63, rowWidth - 124, 44, 27);
            Bind(name.rectTransform, "sigil", SigilTip, 2, () => screen.sigilNext.onClick.Invoke());
            var detail = w.Style.Label(row, effect, 24, 116, rowWidth - 48, 44, 24, Dim);
            float end = 116 + GMMenuStyle.TextHeight(detail, rowWidth - 48, 40);
            Bind(detail.rectTransform, "sigil-effect", SigilTip, 2);
            if (GameState.Sigils.Count > 1)
            {
                Button(row, "sigil-previous", "PREVIOUS SIGIL", 24, end + 6, 221, 58, SigilTip,
                    () => screen.sigilPrev.onClick.Invoke(), 2);
                Button(row, "sigil-next", "NEXT SIGIL", rowWidth - 245, end + 6, 221, 58, SigilTip,
                    () => screen.sigilNext.onClick.Invoke(), 2);
                end += 64;
            }
            row.sizeDelta = new Vector2(rowWidth, end + 20);
        }

        int risks = RiskCount(p);
        float riskHeight = risks > 0 ? 56 + risks * 60 : 0;
        float footer = 104 + riskHeight;
        float natural = rows.Sum(row => row.rect.height + rowGap) + 44;
        bool pages = natural > maxHeight - bodyTop - footer;
        float height = Mathf.Min(maxHeight, bodyTop + natural + footer);
        float bodyHeight = height - bodyTop - footer - (pages ? pager : 0);
        shell.sizeDelta = new Vector2(width, height);
        body.sizeDelta = new Vector2(inner, bodyHeight);
        var pageOf = new List<int>();
        int page = 0;
        float y = 20;
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            float needed = row.rect.height;
            if ((row.name == "Rewards" || row.name == "The fight" || row.name == "Card Domains") && i + 1 < rows.Count)
                needed += rowGap + rows[i + 1].rect.height;
            if (y > 20 && y + needed > bodyHeight - 20) { page++; y = 20; }
            row.anchoredPosition = new Vector2(25, -y);
            pageRows.Add((body, row));
            y += row.rect.height + rowGap;
            pageOf.Add(page);
        }
        cardPage = Mathf.Clamp(cardPage, 0, page);
        for (int i = 0; i < rows.Count; i++) rows[i].gameObject.SetActive(pageOf[i] == cardPage);
        if (page > 0) PageButtons(shell, "battle", inset, height - footer - pager + 4, inner, cardPage, page + 1,
            n => { cardPage = n; dirty = true; });

        if (risks > 0)
        {
            var group = w.Panel(shell, "Risks", inset, height - footer, inner, riskHeight);
            w.Style.Caption(group, "Risks", 29, 13, inner - 58);
            for (int i = 0; i < risks; i++)
            {
                string risk = p.risks[i];
                float rowY = 44 + i * 60;
                w.Style.Label(group, GMMapWords.RiskLabel(risk), 29, rowY, 240, 56, 24);
                var off = RiskChoice(false, 308);
                var on = RiskChoice(true, 418);
                riskButtons.Add((risk, off, on));
                Image RiskChoice(bool active, float x)
                {
                    var toggle = w.Box(group, active ? "On" : "Off", x, rowY, 106, 56);
                    var frame = w.Style.Bar(toggle, GMMenuStyle.PlateTrim);
                    w.Style.Label(toggle, active ? "ON" : "OFF", 23, 0, 60, 56, 24, center: true);
                    Bind(toggle, (active ? "risk/" : "risk-off/") + risk, () => GMMapWords.Risk(p, risk), 2,
                        () => SetRisk(p.id, risk, active));
                    return frame;
                }
            }
            SyncBattleRows();
        }
        bool can = p.attackable && !p.held && !GMMapScreen.NoDomainOn;
        var action = Button(shell, "attack", screen.attackLabel.text, (width - 300) / 2, height - 90, 300, 66,
            () => new(screen.attackLabel.text, can ? $"Fight at {p.name}." : p.held ? "You already hold this province." :
                GMMapScreen.NoDomainOn ? "Choose a Domain first." : "Take a bordering province first."),
            () => screen.attack.onClick.Invoke(), 2, primary: can);
        action.interactable = can;
    }

    void PageButtons(RectTransform parent, string id, float x, float y, float width, int page, int count, Action<int> show)
    {
        const float buttonWidth = 150, height = 58;
        w.Style.Label(parent, $"Page {page + 1} of {count}", x + buttonWidth + 8, y, width - 2 * buttonWidth - 16,
            height, 24, center: true);
        Page("Previous", x, -1);
        Page("Next", x + width - buttonWidth, 1);
        void Page(string caption, float left, int step)
        {
            int n = page + step;
            var hit = Button(parent, id + "/" + caption, caption, left, y, buttonWidth, height,
                () => new(caption, "Change page."), () =>
                {
                    ClearPin();
                    show(n);
                    focusAfterBuild = id + "/" + (n + step < 0 || n + step >= count ? (step > 0 ? "Previous" : "Next") : caption);
                });
            w.Style.Arrow((RectTransform)hit.transform, step < 0 ? 11 : buttonWidth - 32, 19, 20,
                GMMenuStyle.PlateTrim, step < 0 ? 90 : -90);
            hit.interactable = n >= 0 && n < count;
        }
    }
}
