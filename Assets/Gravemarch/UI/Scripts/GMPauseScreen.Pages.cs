using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuStyle;

public sealed partial class GMPauseScreen
{
    const float TileWidth = (LeftWidth - Step) / 2;
    const float DetailInset = 34, DetailTop = 29, DetailWidth = RightWidth - 2 * DetailInset;
    float detailY;

    void BuildDetailPane()
    {
        var pane = style.Panel(body, "Details", DomainColumn, BodyTop, RightWidth, BodyHeight);
        style.PanelCap(pane);
        details = Scroll(pane, DetailInset, DetailTop, DetailWidth, BodyHeight - 2 * DetailTop);
    }

    void DetailTitle(string title, string right = "", Color? ink = null, Sprite icon = null, bool loss = false)
    {
        title = title.ToUpperInvariant();
        float width = string.IsNullOrEmpty(right) ? DetailWidth : 375;
        const float titleHeight = 73;
        var plate = style.Title(details.content, title, 0, 0, width, titleHeight, PanelTitleSize);
        var label = plate.GetComponentInChildren<TMP_Text>();
        float needed = Mathf.Clamp(label.GetPreferredValues().x + 80, 146, width);
        plate.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, needed);
        GMBuildSheet.TL(label.rectTransform, 22, 0, needed - 44, titleHeight);
        if (!string.IsNullOrEmpty(right))
        {
            float left = width + (icon ? 44 : 16);
            var value = RightLabel(details.content, right, left, 7, DetailWidth - left, 55, ink ?? Parchment);
            if (icon)
                Picture(details.content, icon, DetailWidth - value.GetPreferredValues().x - 26 - IconGap,
                    22, 26, 26, ink ?? Parchment);
            if (loss)
                style.Arrow(details.content, DetailWidth - value.GetPreferredValues().x - 30, 25, 20, Negative);
        }
        detailY = 81;
    }

    void DetailText(string words, Color? color = null, float size = BodySize)
    {
        if (string.IsNullOrWhiteSpace(words)) return;
        var label = style.Label(details.content, words, 0, detailY, DetailWidth, 56, size, color);
        float height = Mathf.Max(36, label.GetPreferredValues(words, DetailWidth, 0).y + 4);
        GMBuildSheet.TL(label.rectTransform, 0, detailY, DetailWidth, height);
        detailY += height + Step;
    }

    void DetailCaption(string name)
    {
        detailY += Step;
        style.Caption(details.content, name, 0, detailY, DetailWidth);
        detailY += 36 + Step;
    }

    void DetailRow(string name, string value, Color? valueInk = null)
    {
        const float nameWidth = 343;
        var left = style.Label(details.content, name, 0, detailY, nameWidth, 40, color: Muted);
        var right = RightLabel(details.content, value, nameWidth + TextPadding, detailY,
            DetailWidth - nameWidth - TextPadding, 40, valueInk ?? Parchment);
        float h = Mathf.Max(44, left.GetPreferredValues().y + 6, right.GetPreferredValues().y + 6);
        left.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, h);
        right.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, h);
        detailY += h;
    }

    void EndDetail()
    {
        details.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(detailY, details.viewport.rect.height));
    }

    TMP_Text RightLabel(RectTransform parent, string text, float x, float y, float w, float h, Color color,
        float size = BodySize)
    {
        var label = style.Label(parent, text, x, y, w, h, size, color);
        label.alignment = TextAlignmentOptions.MidlineRight;
        return label;
    }

    void BuildSkills()
    {
        BuildDetailPane();
        var attack = (GM.I ? GM.I.campaign?.build : null)?.attack ?? Battle.Build?.attack;
        var kind = HeroKit.Current.ranged ? Weapons.Staff : Weapons.Kind;
        var weapon = style.Panel(body, "Weapon", LeftColumn, BodyTop, LeftWidth, 112);
        style.Socket(weapon, 32, 16, 80, Library.Icon(attack?.def.icon ?? "attack"), IronTrim);
        style.Label(weapon, kind.name.ToUpperInvariant(), 126, 23, 860, 35);
        var firstSwing = kind.combo?.FirstOrDefault();
        string targets = firstSwing == null ? "" : Stats.OldStart ? "Hits every foe in reach" :
            $"Hits up to {Weapons.Foes(firstSwing)} foes";
        string attackLine = HeroKit.Current.ranged ? "Casts a bolt at a nearby foe" :
            $"Swing speed {Stats.AttackSpeed * 100:0}% · {targets}";
        style.Label(weapon, attackLine, 126, 55, 856, 35, color: Muted);
        AddEntry(weapon, () =>
        {
            DetailTitle(kind.name);
            DetailText(kind.line);
            if (attack != null)
            {
                var attackRows = SkillTracks.Rows(attack, Hero.I);
                DetailCaption("When it fires");
                DetailText(attackRows.FirstOrDefault(r => r.label == "How often")?.now ??
                    (HeroKit.Current.ranged ? "When you cast, or automatically with auto-attack on." :
                        "When you attack, or automatically with auto-attack on."));
                DetailCaption("Numbers");
                foreach (var row in attackRows.Where(r => r.label != "How often")) DetailRow(row.label, row.now);
                var track = SkillTracks.Get(attack);
                if (!string.IsNullOrEmpty(track?.masteryLine))
                {
                    DetailCaption("Mastery");
                    DetailText(track.mastery + ": " + track.masteryLine);
                }
            }
            EndDetail();
        }, tile: true);

        var skills = GameState.Skills;
        if (skills != null && skills.Any(skill => skill != null && !string.IsNullOrEmpty(skill.id)))
            firstItem = 1 + skills.FindIndex(skill => skill != null && !string.IsNullOrEmpty(skill.id));
        if (firstItem > 6) firstItem = 0;
        for (int i = 0; i < 6; i++)
        {
            var skill = skills != null && i < skills.Count ? skills[i] : null;
            if (string.IsNullOrEmpty(skill?.id)) skill = null;
            bool neutral = skill == null || BuildData.Skill(skill.id)?.noDomain == true;
            string title = skill?.name ?? "Empty slot";
            var tile = style.Panel(body, title, LeftColumn + (i % 2) * (TileWidth + Step),
                BodyTop + 112 + Step + (i / 2) * (196 + Step), TileWidth, 196);
            style.Socket(tile, 30, 50, 96, skill?.icon ?? (neutral ? null : GMUIStyle.DomainIcon(skill.domain)),
                skill == null ? Empty : neutral ? IronTrim : DomainInk(skill.domain));
            style.Label(tile, title, 140, skill == null ? 72 : 30, 333, 49, color: skill == null ? Muted : Parchment);
            string fire = skill == null ? "" : FireLine(skill);
            if (skill != null)
            {
                for (int j = 0; j < skill.maxLevel; j++)
                    Picture(tile, style.Art.pip, 140 + 27 * j, 83, 20, 20, j < skill.level ? Gold : Empty);
                if (skill.mastery) RightLabel(tile, "Mastered", 288, 70, 185, 46, Gold, CaptionSize);
                style.Label(tile, fire, 140, 116, 333, 50, color: Muted);
            }
            AddEntry(tile, () => SkillDetail(skill, title, neutral, fire), tile: true);
        }
    }

    static string FireLine(SkillView skill)
    {
        string timing = skill.stats?.FirstOrDefault(r => r.label == "How often")?.now;
        if (!string.IsNullOrEmpty(timing))
            return timing.StartsWith("Every ", StringComparison.Ordinal) ?
                (timing.EndsWith(" kills", StringComparison.Ordinal) ? "Fires after " : "Ready every ") + timing.Substring(6) : timing;
        var def = BuildData.Skill(skill.id);
        return def != null && def.cooldown > 0 ? $"Fires every {def.cooldown:0.##} s" : "Fires on its own";
    }

    void SkillDetail(SkillView skill, string title, bool neutral, string fire)
    {
        DetailTitle(title, neutral ? "" : skill.domain.ToString(), neutral ? Parchment : DomainInk(skill.domain),
            neutral ? null : GMUIStyle.DomainIcon(skill.domain));
        if (skill == null) DetailText("Empty slot. Choose a skill when you level up.", Muted);
        else
        {
            DetailText(skill.effect);
            DetailCaption("When it fires");
            DetailText(Techniques.Owns(skill.id) ? "When a foe is in reach. " + fire + "." : fire + ".");
            DetailCaption("Numbers");
            foreach (var row in skill.stats.Where(r => r.label != "How often")) DetailRow(row.label, row.now);
            DetailRow("Level", $"{skill.level} of {skill.maxLevel}");
            var live = (GM.I ? GM.I.campaign?.build : null)?.Owned(skill.id) ?? Battle.Build?.Owned(skill.id);
            var track = live != null ? SkillTracks.Get(live) : null;
            string effect = skill.mastery ? skill.masteryEffect : track?.masteryLine;
            string mastery = skill.mastery ? skill.masteryName : track?.mastery;
            if (!string.IsNullOrWhiteSpace(effect))
            {
                DetailCaption("Mastery");
                DetailText(string.IsNullOrWhiteSpace(mastery) ? effect : mastery + ": " + effect);
            }
        }
        EndDetail();
    }

    static readonly string[] AttackStats =
        { "Damage", "Attack speed", "Critical hit chance", "Area", "Foes per swing", "Reach" };
    static readonly string[] StaffStats =
        { "Damage", "Attack speed", "Critical hit chance", "Area", "Projectile damage", "Extra projectiles" };
    static readonly string[] SurvivalStats = { "Life", "Flasks", "Damage taken", "Life steal" };

    void BuildStats()
    {
        BuildDetailPane();
        var stats = GMSkillStats.HeroStats();
        Group("ATTACK", LeftColumn, HeroKit.Current.ranged ? StaffStats : AttackStats);
        Group("SURVIVAL", LeftColumn + TileWidth + Step, SurvivalStats);

        var pane = style.Panel(body, "Bonuses", LeftColumn, BodyTop + 428 + Step, LeftWidth, 296);
        style.Title(pane, "BONUSES", 25, 11, 200, 69, PanelTitleSize);
        var bonuses = GameState.PassiveViews.Concat(GameState.Keystones)
            .Select(b => (b.name, b.line, icon: Library.Icon(b.icon), gift: false)).ToList();
        if (Battle.I)
            bonuses.AddRange(Battle.I.gifts.Held.Select(g => ("Shrine gift: " + ShrineGifts.Name(g),
                ShrineGifts.Effect(g), ShrineGifts.Icon(g), true)));
        if (bonuses.Count == 0)
        {
            style.Label(pane, "No bonuses yet. Level-up cards and shrines give them.", 34, 96, 950, 58, color: Muted);
            return;
        }
        var list = Scroll(pane, 34, 88, LeftWidth - 68, 179);
        float column = (list.viewport.rect.width - Step) / 2;
        const float entryHeight = 86;
        list.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
            Mathf.Max(list.viewport.rect.height, Mathf.CeilToInt(bonuses.Count / 2f) * entryHeight));
        for (int i = 0; i < bonuses.Count; i++)
        {
            var bonus = bonuses[i];
            var row = Node(list.content, bonus.name, i % 2 * (column + Step), i / 2 * entryHeight, column, entryHeight);
            style.Socket(row, 20, 19, 48, bonus.icon, IronTrim);
            style.Label(row, bonus.name, 82, bonus.gift ? 7 : 20, column - 106, 44);
            if (bonus.gift) style.Label(row, "Until the battle ends", 82, 45, column - 106, 31, CaptionSize, Muted);
            AddEntry(row, () =>
            {
                DetailTitle(bonus.name);
                DetailText(bonus.line);
                if (bonus.gift) DetailText("Until the battle ends.", Muted);
                else DetailText("Lasts for this march.", Muted);
                EndDetail();
            }, list: list);
        }

        void Group(string title, float x, IEnumerable<string> names)
        {
            var panel = style.Panel(body, title, x, BodyTop, TileWidth, 428);
            style.Title(panel, title, 25, 11, 200, 69, PanelTitleSize);
            float y = 81;
            foreach (string name in names)
            {
                var stat = stats.Find(s => s.label == name);
                if (stat == null) continue;
                string value = stat.now.Split(new[] { " (" }, StringSplitOptions.None)[0];
                int change = StatChange(stat, value);
                bool loss = change < 0;
                Color ink = loss ? Negative : change > 0 ? Positive : Parchment;
                if (loss) value += name == "Damage taken" ? " · lose protection" : " · less";
                var row = Node(panel, name, 28, y, TileWidth - 56, 56);
                float split = loss ? 206 : 300;
                style.Label(row, name, 19, 0, split - 35, 56, color: Muted);
                var number = RightLabel(row, value, split, 0, row.rect.width - split - 19, 56, ink);
                if (loss) style.Arrow(row, row.rect.width - 19 - number.GetPreferredValues().x - 30, 18, 20, Negative);
                AddEntry(row, () => StatDetail(stat, value, ink, loss));
                y += 56;
            }
        }
    }

    static int StatChange(GMHeroStat stat, string value)
    {
        if (!value.EndsWith("%", StringComparison.Ordinal) ||
            !float.TryParse(value.TrimEnd('%'), NumberStyles.Float, CultureInfo.InvariantCulture, out float percent))
            return stat.changed ? 1 : 0;
        return stat.label switch
        {
            "Critical hit chance" => percent.CompareTo(10f),
            "Life steal" => percent.CompareTo(0f),
            "Damage taken" => 100f.CompareTo(percent),
            "Attack speed" or "Area" or "Projectile damage" => percent.CompareTo(100f),
            _ => stat.changed ? 1 : 0
        };
    }

    void StatDetail(GMHeroStat stat, string value, Color ink, bool loss)
    {
        DetailTitle(stat.label, value, ink, loss: loss);
        DetailText(stat.label switch
        {
            "Damage" => "Your base damage before each attack or skill applies its own strength.",
            "Attack speed" => "How fast your weapon attacks.",
            "Critical hit chance" => "The chance that a hit deals extra damage.",
            "Area" => "How much ground your area skills cover.",
            "Foes per swing" => stat.now.Contains("(") ? $"Light, finishing and heavy swings hit different numbers of foes. {stat.now}." :
                "How many foes a light swing can hit.",
            "Reach" => "How far a light swing can reach.",
            "Life" => "How much life you have left, and how much you can hold.",
            "Flasks" => "How many flask charges you have left, and how many you can hold.",
            "Damage taken" => "How much of each incoming hit you take.",
            "Life steal" => "How much of the damage you deal comes back as life.",
            "Projectile damage" => "How much damage your projectiles deal.",
            _ => "How many extra projectiles your skills fire."
        });
        DetailCaption("Where it comes from");
        var sources = stat.source.Split(new[] { "; " }, StringSplitOptions.RemoveEmptyEntries)
            .Where(s => s != "Your base value." && !s.StartsWith("Base ", StringComparison.Ordinal)).ToList();
        var gift = stat.label switch
        {
            "Damage" => Gift.Damage, "Attack speed" => Gift.Swings, "Area" => Gift.Area,
            "Flasks" => Gift.Flask, "Damage taken" => Gift.Protection, "Life steal" => Gift.Leech, _ => (Gift?)null
        };
        if (gift.HasValue && ShrineGifts.Has(gift.Value))
            sources.Add("Shrine gift: " + ShrineGifts.Effect(gift.Value));
        if (sources.Count == 0) DetailText("Nothing adds to this yet.", Muted);
        foreach (string source in sources)
        {
            int colon = source.IndexOf(": ", StringComparison.Ordinal);
            if (colon >= 0) DetailRow(source.Substring(0, colon), source.Substring(colon + 2));
            else DetailRow(source, "");
        }
        EndDetail();
    }

    void BuildDomains()
    {
        BuildDetailPane();
        firstItem = Array.IndexOf(Domains, Domains.OrderByDescending(GMMapWords.Points).First());
        for (int i = 0; i < Domains.Length; i++)
        {
            var domain = Domains[i];
            var ink = DomainInk(domain);
            var icon = GMUIStyle.DomainIcon(domain);
            int points = GMMapWords.Points(domain);
            var bonuses = GMMapWords.Bonuses(domain).OrderBy(b => b.rank).ToArray();
            var earned = bonuses.Where(b => GMDomainLedger.On(domain, b.rank)).ToArray();
            var pending = bonuses.Except(earned).ToArray();
            var next = pending.FirstOrDefault();
            var panel = style.Panel(body, domain.ToString(), LeftColumn, BodyTop + i * (177 + Step), LeftWidth, 177);
            style.Socket(panel, 34, 25, 80, icon, ink, ink);
            style.Label(panel, domain.ToString().ToUpperInvariant(), 128, 31, 188, 58, PanelTitleSize, ink, heading: true);
            style.Label(panel, Points(points), 332, 31, 180, 58);
            GMDomainCounter.IronBar(panel, domain, 592, 55, 380, points);
            string summary = earned.Length == 0 ? "" : "Earned: " + Ink(string.Join(", ", earned.Select(b => b.name)), Gold);
            if (next != null) summary += (summary.Length == 0 ? "" : "     ") + $"Next: {next.name}, {Mathf.Max(0, next.rank - points)} more {(next.rank - points == 1 ? "point" : "points")}";
            else summary += (summary.Length == 0 ? "" : "     ") + $"Every {domain} bonus is yours.";
            style.Label(panel, summary, 128, 98, 846, 50, CaptionSize, Muted);
            AddEntry(panel, () => DomainDetail(domain, points, earned, pending), tile: true);
        }
    }

    void DomainDetail(Domain domain, int points, DominionDef[] earned, DominionDef[] pending)
    {
        DetailTitle(domain.ToString(), Points(points), DomainInk(domain), GMUIStyle.DomainIcon(domain));
        if (earned.Length > 0)
        {
            DetailCaption("You have now");
            foreach (var bonus in earned) Describe(bonus);
        }
        if (pending.Length == 0)
        {
            DetailText($"Every {domain} bonus is yours.");
            DetailText($"{domain} is full. More {domain} points add nothing.");
        }
        else
        {
            DetailCaption("Next");
            var next = pending[0];
            int more = Mathf.Max(0, next.rank - points);
            DetailRow(next.name, $"{more} more {domain} {(more == 1 ? "point" : "points")}", Muted);
            DetailText(next.line);
            if (pending.Length > 1)
            {
                DetailCaption("Later");
                foreach (var bonus in pending.Skip(1)) Describe(bonus);
            }
        }
        DetailCaption("Points come from");
        int sword = GMMapWords.RunePoints(domain);
        if (sword > 0) DetailRow("Your sword", sword.ToString());
        if (sword == 0) DetailText($"Nothing gives {domain} points yet.", Muted);
        EndDetail();

        void Describe(DominionDef bonus)
        {
            DetailText(bonus.name, Gold);
            DetailText(bonus.line);
        }
    }

    static string Points(int n) => n + (n == 1 ? " point" : " points");
}
