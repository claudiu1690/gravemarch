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
    void HeroPlate(Transform parent, float x, float y, float width, bool joined)
    {
        var plate = w.Panel(parent, "Hero", x, y, width, 64);
        w.Prefab(plate, GMMapArt.Crest, 10, 7, 39, 49);
        string name = GM.I?.campaign?.look?.name ?? GameState.HeroDraft?.name;
        w.Text(plate, string.IsNullOrWhiteSpace(name) ? "Marshal" : name, 56, 2, width - 66, 33, 27, Paper, true);
        var level = w.Text(plate, "Level " + GameState.Level, 56, 32, 98, 28, 21, Bronze, true);
        Bind(level.rectTransform, "level", GMMapWords.Level, 3);
        var bar = joined ? plate : w.Panel(parent, "Provinces", x, y + 72, width, 40);
        float bx = joined ? 147 : 16;
        var held = w.Text(bar, $"Provinces {GameState.MapProvincesHeld} / {GameState.MapProvincesTotal}", bx, joined ? 32 : 3, width - bx - 10, joined ? 28 : 34, 21, Dim);
        Bind(held.rectTransform, "held", () => new("Provinces", $"You hold {GameState.MapProvincesHeld} of {GameState.MapProvincesTotal} provinces, including Home."), 3);
    }
    void Runes(Transform p, float x, float y, float width, float height)
    {
        Button(p, "runes", "Runes (G)", x, y, width, height, RunesTip, () => GMUIRoot.Instance.OpenRunes());
    }
    static MapTip RunesTip() => new("Runes", "Socket runes in your greatsword to gain Domain points.");
    void KeyButton(Transform p, float x, float y, float width, float height)
    {
        Button(p, "key", Option == MapUiOption.B ? "Map key\n(K)" : "Map key (K)", x, y, width, height, () => new("Map key", "Read the marks and land colours."), ToggleKey);
    }
    void MapKey()
    {
        bool strip = Option == MapUiOption.A;
        int cols = strip ? 5 : 3;
        float cellWidth = smallKey ? 186 : 150, rowHeight = smallKey ? 80 : 60;
        float panelWidth = 24 + cols * cellWidth;
        float firstRow = strip ? 8 : 46;
        float height = firstRow + Mathf.CeilToInt((float)GMMapWords.Keys.Length / cols) * rowHeight + 8;
        var r = w.Panel(layout, "Map key", strip ? 24 : Option == MapUiOption.C ? 1896 - panelWidth : 200,
            strip ? 1056 - height : Option == MapUiOption.C ? 66 : 620, panelWidth, height);
        var keys = GMMapWords.Keys;
        if (!strip) w.Text(r, "Map key", 18, 9, 410, 32, 26, Bronze, true);
        for (int i = 0; i < keys.Length; i++)
        {
            string key = keys[i];
            var cell = w.Box(r, key, 12 + (i % cols) * cellWidth, firstRow + (i / cols) * rowHeight, cellWidth, rowHeight);
            if (w.Classic && (key == "Yours" || key == "Locked" || key == "Open to attack"))
            {
                var original = screen.transform.Find("Legend/Chip_" + key.Replace(" ", ""));
                var chip = Instantiate((RectTransform)original, cell, false);
                NativePosition(chip, 0, (rowHeight - 29) / 2, 29, 29);
            }
            else
            {
                string icon = key switch
                {
                    "Lord" => GMMapArt.Helm,
                    "Champion" => GMMapArt.Swords,
                    "Loss skull" => GMMapArt.Skull,
                    "Locked" => GMMapArt.Mark + "Lock_01_Clean",
                    "Home" => GMMapArt.Mark + "Home_01_Clean",
                    "Treasure" => GMMapArt.Mark + "Treasure_01_Clean",
                    "Open to attack" => GMMapArt.Swords,
                    "Land" => GMMapArt.Pip,
                    _ => GMMapArt.Mark + "Flag_01_Clean"
                };
                var sprite = key == "Regent" ? GMUIStyle.KindIcon("Boss") : GMMapArt.Current.Sprite(icon);
                if (w.Classic && key == "Champion") sprite = GMUIStyle.KindIcon("Elite");
                if (w.Classic && key == "Loss skull") sprite = Library.Icon("dead");
                var tint = key == "Lord" || key == "Champion" || key == "Regent" || key == "Loss skull" ? GMMapWords.Red : key == "Open to attack" ? GMUIStyle.Gold : Bronze;
                w.Icon(cell, sprite, 0, (rowHeight - 28) / 2, 28, tint);
            }
            var label = w.Text(cell, key == "Open to attack" ? "Open to\nattack" : key, 32, 0, cellWidth - 36, rowHeight,
                smallKey ? 32 : 24, Paper, true);
            label.enableAutoSizing = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            Bind(cell, "key/" + key, () => key == "Loss skull" && Selected is ProvinceView site && GMMapWords.Skulls(site) > 0
                ? GMMapWords.Skull(site) : GMMapWords.Key(key), 3);
        }
    }

    // A — the fixed column, straight tracks, full-page bonus ledger and bottom map key.
    void Seats()
    {
        HeroPlate(layout, 24, 20, 300, false);
        var column = w.Panel(layout, "Domain points", 24, 140, 300, 550);
        for (int i = 0; i < domains.Length; i++)
        {
            var d = domains[i]; var c = GMUIStyle.DomainColor(d);
            var row = w.Box(column, d.ToString(), 10, 10 + 100 * i, 280, 96);
            w.Icon(row, GMUIStyle.DomainIcon(d), 9, 5, 44, c);
            w.Text(row, d.ToString(), 61, 2, 140, 48, 31, c, true);
            w.Text(row, GMMapWords.Points(d).ToString(), 204, 1, 62, 47, 39, Paper, true, TextAlignmentOptions.Right);
            Bind(row, "domain/" + d, () => GMMapWords.DomainTip(d), domain: d);
            for (int n = 1; n <= 9; n++)
            {
                float x = 10 + (n - 1) * 30;
                if (n % 3 == 0)
                {
                    int point = n;
                    var pip = w.Box(row, "Point " + point, x + 5, 46, 15, 15);
                    w.Art(pip, GMMapArt.Pip, 2, 2, 11, 11, point <= GMMapWords.Points(d) ? c : Hollow);
                    Bind(pip, "pip/" + d + "/" + point, () => GMMapWords.Pip(d, point), domain: d);
                }
                Point(row, d, n, x, n % 3 == 0 ? 61 : 53, 25, 0);
            }
            if (i < 3) w.Prefab(row, GMMapArt.Break, 6, 89, 266, 6);
        }
        Button(column, "ledger", "All Domains", 10, 428, 280, 48, () => new("All Domains", "Inspect every Domain bonus."), OpenLedgerA);
        Runes(column, 10, 484, 280, 56);
    }
    void OpenLedgerA()
    {
        if (!hits.TryGetValue("ledger", out var opener) || GMDomainLedger.Current) return;
        ClearPin(); hovered = null;
        GMDomainLedger.Open(opener);
        var panel = GMDomainLedger.Current.transform.Find("Ledger");
        foreach (var d in domains)
        {
            var row = panel.Find(d.ToString()); if (!row) continue;
            Bind((RectTransform)row, "ledger-domain/" + d, () => GMMapWords.DomainTip(d), domain: d);
            foreach (var b in GMMapWords.Bonuses(d))
            {
                var cell = (RectTransform)row.Find(b.name);
                if (cell) Bind(cell, "ledger-bonus/" + b.name, () => GMMapWords.Threshold(d, b.rank), domain: d);
            }
        }
    }

    // B — the medallion rail with a single Domain drawer.
    void Rail()
    {
        ClassicHero();
        const float nameSize = 25, lineHeight = 32;
        float cellTop = 5;
        var rail = w.Panel(layout, "Medallion rail", 24, 151, 154, 10);
        var province = Selected;
        for (int i = 0; i < domains.Length; i++)
        {
            var d = domains[i];
            int gain = province != null && !province.held ? GMMapWords.Gain(province, d) : 0;
            float extra = gain > 0 ? 44 : 0;
            float height = 170 + extra;
            var med = w.Box(rail, d.ToString(), 5, cellTop, 144, height);
            var hit = Bind(med, "domain/" + d, () => GMMapWords.DomainTip(d), action: () => DomainClick(d), domain: d);
            Gauge(med, d, 14, 13, 116, gain, true);
            var focusRim = w.Box(med, "Controller focus", 7, 6, 130, 130);
            w.Arc(focusRim, 0, 360, 7, Oak);
            var gold = GMDomainLedger.Rect(focusRim, "Gold rim");
            gold.offsetMin = Vector2.one; gold.offsetMax = -Vector2.one;
            w.Arc(gold, 0, 360, 4, GMUIStyle.Gold);
            hit.focusRing = focusRim.gameObject;
            hit.focusRing.SetActive(false);
            if (gain > 0)
            {
                int points = GMMapWords.Points(d);
                w.Text(med, $"{points} → {points + gain}", 2, 140, 140, lineHeight, nameSize, Paper, true, TextAlignmentOptions.Center);
            }
            w.Text(med, d.ToString(), 2, 132 + extra, 140, lineHeight, nameSize, GMUIStyle.DomainColor(d), true, TextAlignmentOptions.Center);
            if (i < domains.Length - 1) ClassicRule(med, 12, height - 2, 120);
            cellTop += height;
        }
        rail.sizeDelta = new Vector2(rail.rect.width, cellTop + 5);
        float buttonsTop = 151 + rail.rect.height + 6;
        Runes(layout, 2, buttonsTop, 198, 64);
        Button(layout, "key", "Map key (K)", 2, buttonsTop + 67, 198, 64, () => new("Map key", "Read the marks and land colours."), ToggleKey);
        if (drawer.HasValue) Drawer(drawer.Value);
    }
    void Gauge(Transform p, Domain d, float x, float y, float size, int gain, bool primary)
    {
        int points = GMMapWords.Points(d);
        var color = GMUIStyle.DomainColor(d);
        var ring = w.Box(p, "Gauge", x, y, size, size);
        bool classic = primary && w.Classic;
        if (!classic && GMMapWords.Unlocks(d, gain).Any()) w.Prefab(ring, GMMapArt.Greeble, -4, -4, size + 8, size + 8);
        w.Art(ring, GMMapArt.Ring + "_Background", 0, 0, size, size, classic ? new Color32(83, 56, 35, 255) : Oak);
        w.Art(ring, GMMapArt.Ring, 0, 0, size, size, classic ? new Color32(213, 175, 122, 255) : Hollow);
        for (int n = 1; n <= 9; n++)
        {
            int point = n;
            float mid = (n * 40 - 20) * Mathf.Deg2Rad;
            float px = size * (.5f + .42f * Mathf.Sin(mid)), py = size * (.5f - .42f * Mathf.Cos(mid));
            var pip = w.Box(ring, "Point " + n, px - 8, py - 8, 16, 16);
            Bind(pip, (primary ? "" : "ledger-") + "pip/" + d + "/" + n, () => GMMapWords.Pip(d, point), domain: d);
            var rt = w.Box(pip, "Arc", 8 - px + 3, 8 - py + 3, size - 6, size - 6);
            bool ghost = n > points && n <= points + gain;
            if (classic) GMBuildSheet.TL(rt, 8 - px, 8 - py, size, size);
            var arc = classic ? w.Arc(rt, (n - 1) * 40 + 2, 36, size * .25f,
                n <= points ? color : ghost ? Paper : Color.clear, relief: GMMapArt.Current.Sprite(GMMapArt.Ring)) : w.Arc(rt, (n - 1) * 40 + 2, 36, 8, n <= points ? color : ghost ? Paper : Hollow, ghost);
            arc.raycastTarget = true;
            if (ghost) ghosts.Add(arc);
            if (n <= points && n > points - GMMapWords.RunePoints(d))
            {
                if (classic) w.Icon(pip, screen.dangerPips[0].sprite, 5, 5, 7, Bronze);
                else w.Diamond(pip, 6, Bronze);
            }
        }
        float iconSize = size * (classic ? .22f : .30f);
        w.Icon(ring, GMMapWords.DomainIcon(d), (size - iconSize) / 2, size * (classic ? .28f : .19f), iconSize, color);
        string label = !classic && gain > 0 ? $"{points} → {points + gain}" : points.ToString();
        var count = w.Text(ring, label, size * .17f, size * .46f, size * .66f, size * .26f,
            gain > 0 && !classic ? 21 : 25, Paper, true, TextAlignmentOptions.Center);
        if (classic)
        {
            float countWidth = Mathf.Ceil(count.GetPreferredValues(label).x) + 4;
            GMBuildSheet.TL(count.rectTransform, (size - countWidth) / 2, size * .49f, countWidth, size * .27f);
        }
        else count.fontSizeMin = 14;
        count.textWrappingMode = TextWrappingModes.NoWrap;
        float sealSize = classic ? 30 : primary && smallKey ? 28 : 22;
        for (int n = 3; n <= 9; n += 3)
        {
            float ang = n * 40 * Mathf.Deg2Rad;
            float sealTop = size * (.5f - .44f * Mathf.Cos(ang)) - sealSize / 2;
            Point(ring, d, n, size * (.5f + .44f * Mathf.Sin(ang)) - sealSize / 2, classic ? Mathf.Max(2, sealTop) : sealTop,
                sealSize, gain, primary ? "" : "ledger-");
        }
    }
    void Point(Transform p, Domain d, int n, float x, float y, float size, int gain, string prefix = "")
    {
        int points = GMMapWords.Points(d); bool threshold = n % 3 == 0;
        var r = w.Box(p, (threshold ? "Seal " : "Point ") + n, x, y, size, size);
        bool lit = threshold ? GMDomainLedger.On(d, n) : points >= n;
        bool ghost = !lit && n <= points + gain;
        var color = lit ? GMUIStyle.DomainColor(d) : ghost ? Paper : Hollow;
        if (threshold && w.Classic)
        {
            var frame = SealArt(r, lit ? color : ghost ? Paper : Bronze);
            if (ghost) ghosts.Add(frame);
            w.Text(r, n.ToString(), 0, 0, size, size, 21, Paper, true, TextAlignmentOptions.Center);
        }
        else if (threshold)
        {
            w.Art(r, GMMapArt.Seal + "_Background", 0, 0, size, size, Oak);
            w.Art(r, GMMapArt.Seal, -1, -1, size + 2, size + 2, lit ? color : Bronze);
            var rim = w.Diamond(r, size - 1, lit || ghost ? color : Bronze);
            w.Diamond(r, size - 5, lit ? Color.Lerp(Oak, color, .38f) : Oak);
            if (ghost) ghosts.Add(rim);
            w.Text(r, n.ToString(), 0, 0, size, size, size * .72f, Paper, true, TextAlignmentOptions.Center);
        }
        else
        {
            w.Art(r, GMMapArt.Seal + "_Background", 0, 0, size, size, Oak);
            w.Art(r, GMMapArt.Pip, 0, 0, size, size, color);
        }
        Bind(r, prefix + (threshold ? "seal/" : "pip/") + d + "/" + n, () => threshold ? GMMapWords.Threshold(d, n) : GMMapWords.Pip(d, n), domain: d);
    }
    const float SourcePagerHeight = 52, SourcePagerGap = 6;
    void Drawer(Domain d)
    {
        const float width = 480, maxHeight = 906, bodyTop = 92, bottom = 38;
        var panel = w.Box(layout, "Domain drawer", 224, 151, width, maxHeight);
        w.Image(panel, null, Oak).raycastTarget = true;
        var sheet = GMUIRoot.Instance.pause.sheet;
        var ground = Instantiate((RectTransform)sheet.ground.transform.parent, GMMapWidgets.NativeArt(panel), false);
        ground.offsetMin = Vector2.one * 12; ground.offsetMax = Vector2.one * -12;
        var header = w.Box(panel, "Ledger title", 60, 32, 236, 46);
        w.ClassicPlate(header, screen.stateRibbon).color = GMUIStyle.Gold;
        var title = w.Text(header, "Domain ledger", 16, 2, header.rect.width - 32, 42, 25, Oak, true, TextAlignmentOptions.Center);
        title.fontSharedMaterial = title.font.material;
        Button(panel, "drawer-close", "Close", width - 166, 28, 106, 54, () => new("Close", "Return to the map."), () => { drawer = null; dirty = true; });
        var body = w.Box(panel, "Domain details", 20, bodyTop, width - 40, maxHeight - bodyTop - bottom);
        float used = DomainDetails(body, d, 0, body.rect.width, true);
        body.sizeDelta = new Vector2(body.rect.width, used);
        panel.sizeDelta = new Vector2(width, bodyTop + used + bottom);
    }

    // C — ledger and route planner share the Domain plaques and sources with the B drawer.
    Domain? ledgerJump;
    void CampaignBar()
    {
        var bar = w.Box(layout, "Campaign bar", 0, 0, 1920, 60);
        w.Image(bar, null, Oak).raycastTarget = true; w.Skin(bar, GMMapArt.Bar, GMMapArt.Bar + "_Background");
        HeroPlate(bar, 8, 0, 344, true);
        for (int i = 0; i < domains.Length; i++)
        {
            var d = domains[i]; var c = GMUIStyle.DomainColor(d);
            var counter = w.Panel(bar, d.ToString(), 560 + 208 * i, 8, 200, 44, true);
            Bind(counter, "domain/" + d, () => GMMapWords.DomainTip(d), action: () => DomainClick(d), domain: d);
            w.Icon(counter, GMUIStyle.DomainIcon(d), 5, 7, 29, c);
            w.Text(counter, d.ToString(), 37, 1, 60, 40, 23, c, true);
            w.Text(counter, GMMapWords.Points(d).ToString(), 99, 0, 25, 40, 25, Paper, true);
            int gain = Planned(d);
            for (int n = 3; n <= 9; n += 3) Point(counter, d, n, 124 + (n / 3 - 1) * 24, 11, 22, gain);
        }
        Button(bar, "ledger", "Ledger", 1403, 7, 156, 46, () => new("Campaign ledger", "Inspect the Domains and plan a route."),
            () => { if (drawer.HasValue) { drawer = null; dirty = true; } else DomainClick(Domain.Bone); });
        Runes(bar, 1562, 7, 166, 46);
        KeyButton(bar, 1731, 7, 175, 46);
        if (!drawer.HasValue) return;
        ledgerPanel = w.Panel(layout, "Campaign ledger", 0, 60, 720, 1020);
        w.Prefab(ledgerPanel, GMMapArt.Crest, 21, 9, 49, 61);
        w.Text(ledgerPanel, "Campaign ledger", 81, 11, 465, 54, 36, Paper, true);
        Button(ledgerPanel, "drawer-close", "Close", 606, 18, 94, 40, () => new("Close", "Return to the map."), () => { drawer = null; dirty = true; });
        int domainsPlanned = domains.Count(d => Planned(d) > 0);
        float foot = plan.Count == 0 ? 92 : Mathf.Min(390, 147 + domainsPlanned * 29 + Mathf.CeilToInt(plan.Count / 5f) * 27);
        var sc = w.Scroll(ledgerPanel, "Four Domains", 20, 80, 680, 918 - foot); ledgerScroll = sc.scroll;
        float y = 0, sectionTop = 0;
        foreach (var d in domains)
        {
            sectionTop = y;
            if (d == ledgerJump) ledgerOffset = sectionTop;
            y = DomainDetails(sc.content, d, sectionTop + 8, 666, false) + 15;
        }
        // Even the last heading must be able to reach the viewport top on a short Domain list.
        sc.content.sizeDelta = new Vector2(680, Mathf.Max(y, sectionTop + sc.scroll.viewport.rect.height));
        ledgerJump = null;
        PlanFooter(1020 - foot, foot);
    }
    int Planned(Domain d) => GMMapWords.Provinces.Where(p => !p.held && plan.Contains(p.id)).Sum(p => GMMapWords.Gain(p, d));
    void Mark(string id)
    {
        if (Option != MapUiOption.C || !drawer.HasValue || !GMMapWords.Provinces.Any(p => p.id == id && !p.held)) return;
        if (!plan.Remove(id)) plan.Add(id);
        ClearPin(); dirty = true;
    }
    void PlanFooter(float y, float h)
    {
        var foot = w.Panel(ledgerPanel, "Route plan", 14, y, 692, h - 11, true);
        var ordered = plan.Select(id => GMMapWords.Provinces.FirstOrDefault(p => p.id == id && !p.held)).Where(p => p != null).ToArray();
        if (ordered.Length == 0)
        {
            w.Text(foot, "Your plan", 13, 6, 650, 30, 25, Bronze, true);
            w.Text(foot, "Right-click an unheld province to mark it. Controller: X.", 13, 35, 660, 33, 21, Paper); return;
        }
        var sc = w.Scroll(foot, "Planned route", 10, 5, 672, h - 66);
        var content = sc.content;
        string path = "Your plan: " + string.Join(", then ", ordered.Select(p => p.name));
        var header = w.Text(content, path, 5, 0, 654, 52, 25, Bronze, true);
        float at = Mathf.Max(header.GetPreferredValues(path, 654, 0).y + 6, 35);
        header.rectTransform.sizeDelta = new Vector2(654, at);
        foreach (var d in domains.Where(d => Planned(d) > 0))
        {
            int gain = Planned(d);
            w.Icon(content, GMUIStyle.DomainIcon(d), 6, at + 2, 23, GMUIStyle.DomainColor(d));
            var change = w.Text(content, GMMapWords.Change(d, gain), 37, at, 160, 29, 22, Paper);
            Bind(change.rectTransform, "plan/" + d, () => GMMapWords.DomainTip(d), domain: d);
            float line = at;
            foreach (var bonus in GMMapWords.Unlocks(d, gain))
            {
                var label = w.Text(content, "Unlocks " + bonus.name, 201, line, 443, 29, 21, GMUIStyle.DomainColor(d), true);
                Bind(label.rectTransform, "plan-bonus/" + bonus.name, () => GMMapWords.Threshold(d, bonus.rank), domain: d);
                line += 29;
            }
            at = Mathf.Max(at + 29, line);
        }
        w.Text(content, $"Highest Danger on the way: {ordered.Max(p => p.danger)}. Skulls on the way: {ordered.Sum(GMMapWords.Skulls)}.",
            5, at, 655, 32, 21, Dim);
        content.sizeDelta = new Vector2(672, Mathf.Max(at + 36, h - 66));
        Button(foot, "clear-plan", "Clear plan", 15, h - 56, 150, 37, () => new("Clear plan", "Remove the numbered pennants."), () => { plan.Clear(); dirty = true; });
    }

    float DomainDetails(Transform parent, Domain d, float top, float width, bool single)
    {
        float y = top; int points = GMMapWords.Points(d); var c = GMUIStyle.DomainColor(d);
        float inset = single ? 5 : 118;
        if (!single) Gauge(parent, d, 6, y + 3, 100, Planned(d), false);
        else w.Icon(parent, GMMapWords.DomainIcon(d), 6, y + 7, 34, c);
        var head = w.Text(parent, $"{d} · {points} points", single ? 47 : inset, y, width - inset - 47, 43, 30, c, true);
        Bind(head.rectTransform, "detail/" + d, () => GMMapWords.DomainTip(d), domain: d); y += 41;
        var runeSources = w.Text(parent, GMMapWords.RuneSource(d), inset, y, width - inset - 8, 31, 21, Dim);
        Bind(runeSources.rectTransform, "runes/" + d, () => GMMapWords.DomainText(d, "Socketed runes", $"{GMMapWords.RunePoints(d)} {d} points from runes."));
        y += single ? 35 : 67;
        Body("Each point: " + Stats.Each(d) + ".\n" + GMMapWords.Now(d), 0, Paper);
        foreach (var b in GMMapWords.Bonuses(d))
        {
            float start = y;
            var plaque = w.Panel(parent, b.name, 0, y, width, 100, true);
            bool on = GMDomainLedger.On(d, b.rank);
            if (single) SealArt(w.Box(plaque, "Bonus seal", 8, 6, 26, 26), on ? c : Bronze);
            else w.Art(plaque, GMMapArt.Seal, 9, 7, 24, 24, on ? c : Bronze);
            w.Text(plaque, $"{b.name} · {GMMapWords.BonusState(b)}", 40, 4, width - 48, 32, 23, on ? c : Paper, true);
            var effect = w.Text(plaque, b.line, 12, 38, width - 24, 60, 20, Dim);
            float textHeight = Mathf.Ceil(effect.GetPreferredValues(b.line, width - 24, 0).y) + 4;
            effect.rectTransform.sizeDelta = new Vector2(width - 24, textHeight);
            float h = 43 + textHeight; plaque.sizeDelta = new Vector2(width, h);
            Bind(plaque, "bonus/" + b.name, () => GMMapWords.Threshold(d, b.rank), domain: d); y = start + h + 4;
        }
        var sources = GMMapWords.Sources(d).ToArray();
        if (sources.Length == 0) return y;
        w.Text(parent, "Where " + d + " comes from", 5, y, width - 10, 34, 24, Bronze, true); y += 35;
        float sourceTop = y;
        int pages = 1;
        RectTransform sourceRows = null;
        if (single)
        {
            var body = (RectTransform)parent;
            int capacity = Mathf.Max(1, Mathf.FloorToInt((body.rect.height - y) / 54));
            if (sources.Length > capacity)
            {
                capacity = Mathf.Max(1, Mathf.FloorToInt((body.rect.height - y - SourcePagerHeight - SourcePagerGap) / 54));
                pages = (sources.Length + capacity - 1) / capacity;
                sourcePage = Mathf.Clamp(sourcePage, 0, pages - 1);
                sources = sources.Skip(sourcePage * capacity).Take(capacity).ToArray();
            }
            sourceRows = w.Box(body, "Province sources", 0, y, width, sources.Length * 54);
        }
        foreach (var p in sources)
        {
            var row = w.Box(sourceRows ? sourceRows : parent, p.name, 0, single ? y - sourceTop : y, width, 52);
            if (single)
            {
                w.ClassicPlate(row, screen.rewardChips[0].GetComponent<Image>());
                pageRows.Add((sourceRows, row));
            }
            var kind = w.Icon(row, KindIcon(p), 4, 6, 24, GMMapWords.Ranked(p) ? GMMapWords.Red : Bronze);
            if (p.kind == "Lord") Bind(kind.rectTransform, $"source-lord/{d}/{p.id}", () => GMMapWords.Lord(p), province: p.id);
            int skulls = GMMapWords.Skulls(p);
            w.Text(row, $"{p.name} +{GMMapWords.Gain(p, d)}", 34, 0, width - 96, 27, 22, Paper, true);
            w.Text(row, $"{(p.attackable ? "open" : "locked")} · {GMMapWords.Kind(p)} · Danger {p.danger}",
                34, 25, width - 48, 25, 20, Dim);
            if (skulls > 0)
            {
                var socket = w.Box(row, "Loss skulls", width - 55, 1, 48, 26);
                w.Icon(socket, single ? Library.Icon("dead") : GMMapArt.Current.Sprite(GMMapArt.Skull), 0, 1, 23, GMMapWords.Red);
                w.Text(socket, skulls.ToString(), 24, 0, 22, 26, 21, GMMapWords.Red, true);
                Bind(socket, $"source-skull/{d}/{p.id}", () => GMMapWords.Skull(p), province: p.id);
            }
            Bind(row, single ? "source/" + p.id : $"source/{d}/{p.id}", () => GMMapWords.Tag(p), 0, () => SelectProvince(p), province: p.id);
            y += 54;
        }
        if (pages > 1)
        {
            PageButtons((RectTransform)parent, "sources", 40, y + SourcePagerGap, width - 80, sourcePage, pages,
                n => { sourcePage = n; dirty = true; });
            y += SourcePagerGap + SourcePagerHeight;
        }
        return y;
        void Body(string value, float x, Color ink)
        {
            var t = w.Text(parent, value, x + 5, y, width - x - 10, 50, 21, ink);
            float h = Mathf.Ceil(t.GetPreferredValues(value, width - x - 10, 0).y) + 6;
            t.rectTransform.sizeDelta = new Vector2(width - x - 10, h); y += h + 6;
            Bind(t.rectTransform, "details-stats/" + d, () => GMMapWords.DomainTip(d), domain: d);
        }
    }
}
