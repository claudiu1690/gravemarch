using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMapWidgets;
using static GMMenuDressingArt;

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
        const int columns = 3;
        const float cellWidth = 183, rowHeight = 80;
        const float panelWidth = 597, panelHeight = 448;
        float x = Option == MapUiOption.A ? 342 : Option == MapUiOption.C ? 1896 - panelWidth : 224;
        float y = Option == MapUiOption.A ? 1056 - panelHeight : Option == MapUiOption.C ? 78 : 620;
        var panel = w.Box(layout, "Map key", x, y, panelWidth, panelHeight);
        w.Style.DressedFrame(panel, window: true);
        GMMenuStyle.Hit(panel);
        w.Style.FrameOrnaments(panel, 56, x, y, 1920 - x - panelWidth, 1080 - y - panelHeight,
            crown: true, foot: false);
        w.Style.DressedTitle(panel, "MAP KEY", 32, 33, 218, 70, Piece.Report);
        w.Style.BrassRule(panel, panelWidth / 2, 111, panelWidth - 80, 16);
        for (int i = 0; i < GMMapWords.Keys.Length; i++)
        {
            string key = GMMapWords.Keys[i];
            var cell = w.Box(panel, key, 24 + i % columns * cellWidth, 118 + i / columns * rowHeight, cellWidth, rowHeight);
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
            var tint = key is "Lord" or "Champion" or "Regent" ? GMMapWords.Red : Bronze;
            w.Style.DressedIcon(cell, sprite, 15, 26, 28, tint);
            w.Style.Label(cell, key, 52, 4, cellWidth - 68, 72, 24);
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
            var d = domains[i]; var c = GMMenuStyle.DomainInk(d);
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
        const float left = 32, top = 199, width = 176;
        float cellTop = 94;
        var rail = w.Box(layout, "Domain rail", left, top, width, 760);
        w.Style.DressedFrame(rail, window: false);
        GMMenuStyle.Hit(rail);
        w.Style.Title(rail, "DOMAINS", 16, 29, 144, 64, 28);
        var province = Selected;
        for (int i = 0; i < domains.Length; i++)
        {
            var d = domains[i];
            int gain = province != null && !province.held ? GMMapWords.Gain(province, d) : 0;
            float height = gain > 0 ? 168 : 148;
            var med = w.Box(rail, d.ToString(), 10, cellTop, 156, height);
            var hit = Bind(med, "domain/" + d, () => GMMapWords.DomainTip(d), action: () => DomainClick(d), domain: d);
            Gauge(med, d, 28, 0, 100, gain, true);
            var focusRim = w.Box(med, "Focus ring", 23, -5, 110, 110);
            w.Arc(focusRim, 0, 360, 3, GMMenuStyle.Gold);
            hit.focusRing = focusRim.gameObject;
            hit.focusRing.SetActive(false);
            if (gain > 0)
                w.Style.Label(med, GMMapWords.Change(d, gain), 18, 119, 120, 44, 24, center: true);
            float labelHeight = gain > 0 ? 36 : 40;
            var name = w.Style.Label(med, d.ToString(), 0, 0, 120, labelHeight, 24, GMMenuStyle.DomainInk(d), name: "Domain name");
            float titleWidth = name.GetPreferredValues(d.ToString()).x + 6;
            float nameLeft = (156 - titleWidth - 34) / 2;
            GMBuildSheet.TL(name.rectTransform, nameLeft + 34, 101, titleWidth, labelHeight);
            w.Style.DressedIcon(med, GMMapWords.DomainIcon(d), nameLeft, 101 + (labelHeight - 24) / 2, 24, GMMenuStyle.DomainInk(d));
            if (i < domains.Length - 1)
            {
                ClassicRule(med, 17, height - 5, 122);
                w.Style.Dress(med, Piece.Pip, 72, height - 8, 12, 12, GMMenuStyle.Gold);
            }
            cellTop += height;
        }
        rail.sizeDelta = new Vector2(width, cellTop + 1);
        w.Style.FrameOrnaments(rail, 56, left, top, 1920 - left - width, 1080 - top - rail.rect.height,
            crown: true, foot: false);
        float buttonsTop = top + rail.rect.height + 44;
        Runes(layout, left, buttonsTop, width, 58);
        Button(layout, "key", "Map key (K)", left, buttonsTop + 64, width, 58, () => new("Map key", "Read the marks and land colours."), ToggleKey);
        if (drawer.HasValue) Drawer(drawer.Value);
    }
    void Gauge(Transform p, Domain d, float x, float y, float size, int gain, bool primary)
    {
        int points = GMMapWords.Points(d);
        var color = GMMenuStyle.DomainInk(d);
        var ring = w.Box(p, "Gauge", x, y, size, size);
        bool classic = primary && w.Classic;
        if (!classic && GMMapWords.Unlocks(d, gain).Any()) w.Prefab(ring, GMMapArt.Greeble, -4, -4, size + 8, size + 8);
        GMMenuStyle.Picture(ring, w.Style.Art.recess, 0, 0, size, size, GMMenuStyle.Recess);
        GMMenuStyle.Picture(ring, w.Style.Art.socket, 0, 0, size, size, GMMenuStyle.IronTrim);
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
        if (classic)
            w.Style.InkWash(ring, color, .12f, size * .22f, size * .34f, size * .56f, size * .51f);
        else
            w.Icon(ring, GMMapWords.DomainIcon(d), (size - iconSize) / 2, size * .19f, iconSize, color);
        string label = !classic && gain > 0 ? $"{points} → {points + gain}" : points.ToString();
        var count = w.Text(ring, label, size * .17f, size * .46f, size * .66f, size * .26f,
            gain > 0 && !classic ? 21 : 25, Paper, true, TextAlignmentOptions.Center);
        if (classic)
            GMBuildSheet.TL(count.rectTransform, 23, 45, size - 46, 39);
        count.textWrappingMode = TextWrappingModes.NoWrap;
        float sealSize = classic ? 52 : primary && smallKey ? 28 : 22;
        for (int n = 3; n <= 9; n += 3)
        {
            float ang = n * 40 * Mathf.Deg2Rad;
            float sealTop = size * (.5f - .44f * Mathf.Cos(ang)) - sealSize / 2;
            float sealX = classic && n < 9 ? (n == 3 ? size : 0) - sealSize / 2 : size * (.5f + .44f * Mathf.Sin(ang)) - sealSize / 2;
            if (classic) sealTop = n == 9 ? Mathf.Max(2, sealTop) : size * .78f - sealSize / 2;
            Point(ring, d, n, sealX, sealTop,
                sealSize, gain, primary ? "" : "ledger-");
        }
    }
    void Point(Transform p, Domain d, int n, float x, float y, float size, int gain, string prefix = "")
    {
        int points = GMMapWords.Points(d); bool threshold = n % 3 == 0;
        var r = w.Box(p, (threshold ? "Seal " : "Point ") + n, x, y, size, size);
        bool lit = threshold ? GMDomainLedger.On(d, n) : points >= n;
        bool ghost = !lit && n <= points + gain;
        var color = lit ? GMMenuStyle.DomainInk(d) : ghost ? Paper : Hollow;
        if (threshold && w.Classic)
        {
            var frame = SealArt(r, lit ? GMMenuStyle.Gold : ghost ? Paper : GMMenuStyle.Disabled);
            if (ghost) ghosts.Add(frame);
            w.Style.Label(r, n.ToString(), 0, 0, size, size, 24, center: true);
            if (lit) w.Style.Dress(r, Piece.Pip, (size - 10) / 2, size - 13, 10, 10, GMMenuStyle.Gold);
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
    const float SourcePagerHeight = 58, SourcePagerGap = 6;
    void Drawer(Domain d)
    {
        const float width = 540, maxHeight = 896, bodyTop = 91, bottom = 22;
        var panel = w.Panel(layout, "Domain drawer", 224, 156, width, maxHeight);
        w.Style.Title(panel, "DOMAIN LEDGER", 24, 14, 304, 64, 30);
        Button(panel, "drawer-close", "Close", width - 162, 16, 134, 58, () => new("Close", "Return to the map."),
            () => { drawer = null; dirty = true; });
        var body = w.Box(panel, "Domain details", 26, bodyTop, width - 52, maxHeight - bodyTop - bottom);
        float used = DomainDetails(body, d, 0, body.rect.width, true);
        body.sizeDelta = new Vector2(body.rect.width, used);
        panel.sizeDelta = new Vector2(width, bodyTop + used + bottom);
    }

    // C — ledger and route planner share the Domain plaques and sources with the B drawer.
    Domain? ledgerJump;
    void CampaignBar()
    {
        var bar = w.Box(layout, "Campaign bar", 0, 0, 1920, 60);
        w.Image(bar, null, Oak).raycastTarget = true; w.Skin(bar);
        HeroPlate(bar, 8, 0, 344, true);
        for (int i = 0; i < domains.Length; i++)
        {
            var d = domains[i]; var c = GMMenuStyle.DomainInk(d);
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
            w.Icon(content, GMUIStyle.DomainIcon(d), 6, at + 2, 23, GMMenuStyle.DomainInk(d));
            var change = w.Text(content, GMMapWords.Change(d, gain), 37, at, 160, 29, 22, Paper);
            Bind(change.rectTransform, "plan/" + d, () => GMMapWords.DomainTip(d), domain: d);
            float line = at;
            foreach (var bonus in GMMapWords.Unlocks(d, gain))
            {
                var label = w.Text(content, "Unlocks " + bonus.name, 201, line, 443, 29, 21, GMMenuStyle.DomainInk(d), true);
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
        float y = top;
        int points = GMMapWords.Points(d);
        Color ink = GMMenuStyle.DomainInk(d);
        w.Icon(parent, GMMapWords.DomainIcon(d), 20, y + 22, 35, ink);
        var head = w.Style.Label(parent, $"{d} \u00b7 {points} points", 69, y + 10, width - 94, 60, 30, ink);
        Bind(head.rectTransform, "detail/" + d, () => GMMapWords.DomainTip(d), domain: d);
        y += 67;
        var runes = w.Style.Label(parent, GMMapWords.RuneSource(d), 20, y, width - 40, 45, 24, Dim);
        Bind(runes.rectTransform, "runes/" + d, () => GMMapWords.DomainText(d, "Socketed runes", $"{GMMapWords.RunePoints(d)} {d} points from runes."));
        y += 53;
        var stats = Detail("Each point adds " + Stats.Each(d) + ".\n" + GMMapWords.Now(d), "details-stats/" + d,
            () => GMMapWords.DomainTip(d));
        y += stats + 10;
        foreach (var b in GMMapWords.Bonuses(d))
        {
            bool on = GMDomainLedger.On(d, b.rank);
            var plaque = w.Panel(parent, b.name, 0, y, width, 134, true);
            w.Style.Socket(plaque, 24, 21, 33, GMMapWords.Threshold(d, b.rank).icon, on ? ink : GMMenuStyle.IronTrim);
            w.Style.Label(plaque, b.name + (on ? " (active)" : " (locked)"), 69, 14, width - 95, 50, 24, on ? ink : Paper);
            var effect = w.Style.Label(plaque, b.line, 27, 62, width - 54, 60, 24, Dim);
            float h = 62 + GMMenuStyle.TextHeight(effect, width - 54, 40) + 22;
            plaque.sizeDelta = new Vector2(width, h);
            Bind(plaque, "bonus/" + b.name, () => GMMapWords.Threshold(d, b.rank), domain: d);
            y += h + 8;
        }
        var sources = GMMapWords.Sources(d).ToArray();
        if (sources.Length == 0) return y + 20;
        w.Style.Label(parent, "PROVINCE SOURCES", 20, y, width - 40, 50, 24, Bronze);
        y += 52;
        const float sourceStep = 82;
        int pages = 1;
        if (single)
        {
            var body = (RectTransform)parent;
            int capacity = Mathf.Max(1, Mathf.FloorToInt((body.rect.height - y - 20) / sourceStep));
            if (sources.Length > capacity)
            {
                capacity = Mathf.Max(1, Mathf.FloorToInt((body.rect.height - y - SourcePagerHeight - SourcePagerGap - 20) / sourceStep));
                pages = (sources.Length + capacity - 1) / capacity;
                sourcePage = Mathf.Clamp(sourcePage, 0, pages - 1);
                sources = sources.Skip(sourcePage * capacity).Take(capacity).ToArray();
            }
        }
        foreach (var p in sources)
        {
            var row = w.Panel(parent, p.name, 0, y, width, 76, small: true);
            var kind = w.Box(row, "Province kind", 16, 15, 35, 43);
            w.Icon(kind, KindIcon(p), 2, 8, 29, GMMapWords.Ranked(p) ? GMMapWords.Red : Bronze);
            if (p.kind == "Lord") Bind(kind, $"source-lord/{d}/{p.id}", () => GMMapWords.Lord(p), province: p.id);
            w.Style.Label(row, $"{p.name} +{GMMapWords.Gain(p, d)}", 62, 12, width - 146, 34, 24);
            w.Style.Label(row, $"{(p.attackable ? "Open" : "Locked")} \u00b7 {GMMapWords.Kind(p)} \u00b7 Danger {p.danger}",
                62, 38, width - 146, 32, 24, Dim);
            int skulls = GMMapWords.Skulls(p);
            if (skulls > 0)
            {
                var socket = w.Box(row, "Loss skulls", width - 81, 13, 70, 50);
                w.Icon(socket, Library.Icon("dead"), 5, 12, 24, Bronze);
                w.Style.Label(socket, skulls.ToString(), 34, 0, 25, 50, 24, Bronze);
                Bind(socket, $"source-skull/{d}/{p.id}", () => GMMapWords.Skull(p), province: p.id);
            }
            var hit = Bind(row, single ? "source/" + p.id : $"source/{d}/{p.id}", () => GMMapWords.Tag(p), 0,
                () => SelectProvince(p), province: p.id);
            hit.menuRim = w.Style.Edge(row, GMMenuStyle.IronTrim);
            y += sourceStep;
        }
        if (pages > 1)
        {
            PageButtons((RectTransform)parent, "sources", 16, y + SourcePagerGap, width - 32, sourcePage, pages,
                n => { sourcePage = n; dirty = true; });
            y += SourcePagerGap + SourcePagerHeight;
        }
        return y + 20;

        float Detail(string value, string id, Func<MapTip> tip)
        {
            var label = w.Style.Label(parent, value, 20, y, width - 40, 60, 24);
            float height = GMMenuStyle.TextHeight(label, width - 40, 54);
            Bind(label.rectTransform, id, tip, domain: d);
            return height;
        }
    }
}
