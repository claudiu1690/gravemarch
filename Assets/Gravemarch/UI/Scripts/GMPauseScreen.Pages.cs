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
    const float DetailWidth = 464;
    float detailY;

    void BuildDetailPane()
    {
        var pane = style.BuildDetailFrame(body);
        details = Scroll(pane, 16, 16, DetailWidth, 640);
    }

    void Section(RectTransform parent, string title, float x, float y, float width, bool crest = false)
    {
        var label = style.Label(parent, title.ToUpperInvariant(), x, y, width, 24, 16, Bronze);
        float start = label.GetPreferredValues(title.ToUpperInvariant()).x + 12;
        if (start < width) style.Rule(parent, x + start, y + 12, width - start, 1);
        if (crest) style.SectionCrest(parent, x + (start + width) / 2, y + 12);
    }

    void DetailTitle(string title, string right = "", Color? ink = null, Sprite icon = null)
    {
        float x = icon ? 38 : 0;
        if (icon) Picture(details.content, icon, 0, 7, 32, 32, ink ?? Gold);
        float valueWidth = right.Length == 0 ? 0 : 152;
        var name = style.Label(details.content, title, x, 0, DetailWidth - valueWidth - x, 54, 30, GMUITheme.Current.Heading, heading: true);
        Fit(name);
        if (valueWidth > 0) Fit(RightLabel(details.content, right, DetailWidth - valueWidth, 0, valueWidth, 54, ink ?? Parchment, 30));
        detailY = 62;
    }

    static void Fit(TMP_Text label)
    {
        label.enableAutoSizing = true;
        label.fontSizeMin = 16;
    }

    void DetailText(string words, float size = 18)
    {
        if (string.IsNullOrWhiteSpace(words)) return;
        var label = style.Label(details.content, words, 0, detailY, DetailWidth, 32, size, Parchment);
        float height = TextHeight(label, DetailWidth, 28);
        label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        detailY += height + 6;
    }

    void DetailCaption(string name)
    {
        Section(details.content, name, 0, detailY, DetailWidth);
        detailY += 28;
    }

    void DetailRow(string name, string value, Color? valueInk = null, Domain? stone = null, bool earned = false)
    {
        float x = stone.HasValue ? 32 : 0;
        if (stone.HasValue) Picture(details.content, GMUIStyle.DomainIcon(stone.Value), 0, detailY + 4, 26, 26, DomainInk(stone.Value));
        float split = value.Length == 0 ? DetailWidth : 244;
        Fit(style.Label(details.content, name, x, detailY, split - x, 34, 18, earned ? Gold : Parchment));
        if (value.Length > 0) Fit(RightLabel(details.content, value, split + 6, detailY, DetailWidth - split - 6, 34, valueInk ?? Parchment));
        detailY += 34;
    }

    void EndDetail() => details.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
        Mathf.Max(detailY, details.viewport.rect.height));

    TMP_Text RightLabel(RectTransform parent, string text, float x, float y, float w, float h, Color color, float size = 18)
    {
        var label = style.Label(parent, text, x, y, w, h, size, color);
        label.alignment = TextAlignmentOptions.MidlineRight;
        return label;
    }

    void BuildSkills()
    {
        BuildDetailPane();
        Section(body, "Weapon", 36, 128, 760);
        var build = (GM.I ? GM.I.campaign?.build : null) ?? Battle.Build;
        var attack = build?.attack;
        var weapon = HeroKit.Current.ranged ? Weapons.Staff : Weapons.Kind;
        Sprite icon = attack == null ? Library.Icon("attack") : Build.SkillIcon(attack.def);
        var weaponView = new SkillView();
        if (attack != null) Build.FillForkView(attack, weaponView);
        var weaponRow = Node(body, "Weapon", 36, 152, 760, 88);
        RowHeader(weaponRow, weapon.name, GMSkillStats.SideName(weaponView) ?? "Path not chosen", icon, null);
        AddEntry(weaponRow, () =>
        {
            SkillHeader(weapon.name, "Weapon", icon, null, null, HeroKit.Current.ranged
                ? "Staff. Casts homing Staff Bolts: one, then two, then three. The third cast bursts on impact." : weapon.line);
            var stats = GMSkillStats.HeroStats();
            string[] keys = HeroKit.Current.ranged ? new[] { "Damage", "Attack speed", "Projectile damage", "Extra projectiles" }
                : new[] { "Damage", "Attack speed", "Critical hit chance", "Reach" };
            for (int i = 0; i < keys.Length; i++)
            {
                var stat = stats.Find(item => item.label == keys[i]);
                string value = stat == null ? "—" : StatValue(stat);
                // A9: the Lone Hand's main attack deals 50% more; the weapon's own Damage shows it (skills keep the base).
                if (i == 0 && Setups.LoneHandOn && int.TryParse(value, out int baseDamage))
                    value = Mathf.RoundToInt(baseDamage * (1f + Setups.LoneHandAttackBonus)).ToString();
                StatCell(i, keys[i], value, stat != null && StatChange(stat, value) > 0);
            }
            Paths(weaponView);
            EndDetail();
        });

        Section(body, "Skills", 36, 248, 760);
        bool firstEmpty = true;
        for (int i = 0; i < Build.Slots; i++)   // A8: three rows under the Lone Hand
        {
            var skills = GameState.Skills;
            var skill = skills != null && i < skills.Count ? skills[i] : null;
            var row = Node(body, skill?.name ?? "Empty", 36, 272 + i * 84, 760, 84);
            if (string.IsNullOrEmpty(skill?.id))
            {
                RowHeader(row, "Empty", firstEmpty ? "Your next level-up can fill this." : "", null, null);
                style.Rule(row, 0, 83, 760, 1);
                firstEmpty = false;
                continue;
            }
            Domain? domain = BuildData.Skill(skill.id)?.noDomain == true ? null : skill.domain;
            RowHeader(row, skill.name, GMSkillStats.SideName(skill) ?? "Path not chosen", skill.icon, domain);
            int slots = Mathf.Max(skill.upgradeCount, skill.upgradeSlots);
            int columns = Mathf.Min(12, slots);
            for (int j = 0; j < slots; j++)
            {
                float y = 36 + (j / columns - (Mathf.CeilToInt((float)slots / columns) - 1) * .5f) * 16;
                UpgradePip(row, 700 - (columns - j % columns) * 18 + 6, y, j < skill.upgradeCount);
            }
            var rowName = row.Find("Skill name")?.GetComponent<TMP_Text>();
            if (rowName) rowName.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                Mathf.Min(560, 700 - columns * 18 - 84));
            if (domain.HasValue) Picture(row, GMUIStyle.DomainIcon(domain.Value), 720, 28, 28, 28, DomainInk(domain.Value));
            AddEntry(row, () =>
            {
                SkillHeader(skill.name, domain.HasValue ? domain + " skill" : "Skill", skill.icon, domain, skill, skill.effect);
                var owned = build?.Owned(skill.id);
                var rows = owned == null ? skill.stats : SkillTracks.Rows(owned, Hero.I);
                var used = new HashSet<StatRow>();
                SkillStat(0, "Damage", "Damage", "Damage per Bolt", "Cleave Damage", "Pulse Damage");
                SkillStat(1, "Cooldown", "Cooldown", "Pulse Cooldown", "Casting Speed", "Kills to Cast", "Cleave");
                SkillStat(2, "Range", "Range", "Leap Reach", "Frost Road Length", "Radius", "Reach", "Width", "Spike Radius", "Cleave Reach", "Quake Radius");
                var extra = rows?.FirstOrDefault(row => !used.Contains(row));
                if (extra != null) StatCell(3, extra.label, extra.now, extra.changed);
                else style.Dress(details.content, GMMenuDressingArt.Piece.Rule, 240, detailY + 67, 224, 1,
                    WithAlpha(GMUITheme.Current.Rule, .35f), stretch: true);
                Paths(skill);
                EndDetail();

                void SkillStat(int cell, string title, params string[] aliases)
                {
                    var stat = aliases.Select(key => rows?.FirstOrDefault(r => r.label == key)).FirstOrDefault(r => r != null);
                    if (stat != null) used.Add(stat);
                    StatCell(cell, stat?.label == "Casting Speed" ? "Casting speed" : title, stat == null ? "—" : stat.label == "Kills to Cast" ? stat.now + " kills" : stat.now,
                        stat?.changed == true);
                }
            });
        }
    }

    void RowHeader(RectTransform row, string name, string sub, Sprite icon, Domain? domain)
    {
        if (icon)
        {
            var glyph = Picture(row, icon, 12, 14, 56, 56, Parchment);
            if (domain.HasValue) glyph.color = GMUIStyle.DomainColor(domain.Value);
        }
        else Picture(row, style.Art.socket, 12, 14, 56, 56, WithAlpha(Muted, .45f));
        var label = style.Label(row, name, 84, 10, 560, 32, 20, icon ? Parchment : Muted, name: "Skill name");
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        style.Label(row, sub, 84, 42, 390, 28, 16, Muted);
    }

    void SkillHeader(string name, string kind, Sprite icon, Domain? domain, SkillView skill, string description)
    {
        // The scroll content begins at pane-local (16,16).
        var pane = details.content;
        Picture(pane, style.Art.recess, 0, 0, 80, 80, Recess).color = Recess;
        Picture(pane, style.Art.socket, 0, 0, 80, 80, IronTrim).color = IronTrim;
        Color ink = domain.HasValue ? DomainInk(domain.Value) : Parchment;
        if (icon) Picture(pane, icon, 8, 8, 64, 64, ink).color = ink;
        var title = style.Label(pane, name, 96, -2, 368, 40, 30, Parchment, heading: true);
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.enableAutoSizing = true;
        title.fontSizeMin = 22;
        title.overflowMode = TextOverflowModes.Ellipsis;
        if (domain.HasValue) Picture(pane, GMUIStyle.DomainIcon(domain.Value), 96, 43, 22, 22, ink).color = ink;
        style.Label(pane, kind, domain.HasValue ? 124 : 96, 42, 140, 24, 16);
        int slots = skill == null ? 0 : Mathf.Max(skill.upgradeCount, skill.upgradeSlots);
        for (int i = 0; i < slots; i++)
        {
            int columns = Mathf.Min(12, slots);
            UpgradePip(pane, 452 - (columns - 1 - i % columns) * 18, 48 + i / columns * 14, i < skill.upgradeCount);
        }
        style.Dress(pane, GMMenuDressingArt.Piece.CardRule, 0, 92, 464, 2, GMUITheme.Current.Rule, stretch: true);
        var text = style.Label(pane, "<line-height=26px>" + description, 0, 104, 464, 104, 18);
        text.alignment = TextAlignmentOptions.TopLeft;
        float height = Mathf.Clamp(Mathf.Ceil(text.GetPreferredValues(text.text, 464, Mathf.Infinity).y / 26) * 26, 52, 104);
        text.rectTransform.sizeDelta = new Vector2(464, height);
        Fit(text);
        detailY = 104 + height + 16;
        DetailCaption("Stats");
    }

    void UpgradePip(RectTransform parent, float x, float y, bool owned)
    {
        if (owned)
            Picture(parent, GMPickCardArt.Load().diamondBack, x, y, 12, 12, Bronze).color = Bronze;
        Color trim = owned ? Bronze : WithAlpha(Muted, .45f);
        Picture(parent, style.Art.pip, x, y, 12, 12, trim).color = trim;
    }

    void StatCell(int index, string title, string value, bool raised)
    {
        float x = index / 2 * 240, y = detailY + index % 2 * 34;
        var amount = RightLabel(details.content, value, x, y, 224, 34, raised ? Positive : Parchment);
        float width = Mathf.Clamp(amount.GetPreferredValues(value).x + 4, 36, 160);
        amount.rectTransform.anchoredPosition = new Vector2(x + 224 - width, -y);
        amount.rectTransform.sizeDelta = new Vector2(width, 34);
        Fit(amount);
        Fit(style.Label(details.content, title, x, y, 218 - width, 34, 18));
        style.Dress(details.content, GMMenuDressingArt.Piece.Rule, x, y + 33, 224, 1, WithAlpha(GMUITheme.Current.Rule, .35f), stretch: true);
    }

    void Paths(SkillView skill)
    {
        if (string.IsNullOrEmpty(skill.sideAName)) return;
        var pane = details.content;
        string status = GMSkillStats.SideName(skill) ?? "Not chosen yet";
        var caption = RightLabel(pane, status, 240, 380, 224, 24, skill.forkSide == 0 ? Muted : Gold, 16);
        Section(pane, "Path", 0, 380, 464 - caption.GetPreferredValues(status).x - 10, crest: true);
        Card(1, skill.sideAName, skill.sideALine);
        Card(2, skill.sideBName, skill.sideBLine);

        void Card(int side, string name, string text)
        {
            bool stacked = GMUITheme.Paths == GMUITheme.PathLayout.Stacked;
            bool chosen = skill.forkSide == side, dim = skill.forkSide != 0 && !chosen;
            float w = stacked ? 464 : 226;
            var card = Node(pane, name, !stacked && side == 2 ? 238 : 0, stacked && side == 2 ? detailY + 12 : 412, w, stacked ? 108 : 228);
            style.BuildCard(card, Iron, chosen ? Gold : IronTrim, GMMenuDressingArt.Piece.PathFrame, chosen);
            // The asymmetrically padded sprite paints a 56 x 20 crest centered on the top trim.
            if (chosen) style.Dress(card, GMMenuDressingArt.Piece.PathCrest, w / 2 - 29, -15, 71, 34,
                Gold, stretch: true).color = Gold;
            if (dim) card.gameObject.AddComponent<CanvasGroup>().alpha = .45f;
            const float pad = 18;
            if (chosen) Picture(card, GMPickCardArt.Load().diamondBack, pad, pad + 5, 16, 16, Gold).color = Gold;
            float x = chosen ? pad + 22 : pad;
            Fit(style.Label(card, name, x, pad, w - x - pad, 26, 20, chosen ? Gold : Parchment));
            if (!stacked) style.Dress(card, GMMenuDressingArt.Piece.Rule, pad, 56, w - 2 * pad, 1, WithAlpha(GMUITheme.Current.Rule, .35f), stretch: true);
            float top = stacked ? 46 : 68;
            var copy = style.Label(card, "<line-height=22px>" + text, pad, top, w - 2 * pad, card.rect.height - top - pad, 16);
            copy.alignment = TextAlignmentOptions.TopLeft;
            float height = TextHeight(copy, w - 2 * pad, copy.rectTransform.rect.height);
            card.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, top + height + pad);
            detailY = Mathf.Max(detailY, -card.anchoredPosition.y + card.rect.height);
        }
    }

    static readonly string[] AttackStats =
        { "Damage", "Attack speed", "Critical hit chance", "Area", "Reach" };
    static readonly string[] StaffStats =
        { "Damage", "Attack speed", "Critical hit chance", "Area", "Projectile damage", "Extra projectiles" };
    void BuildStats()
    {
        BuildDetailPane();
        string hero = HeroDisplayName(GM.I ? GM.I.campaign?.look : null);
        var name = style.Label(body, hero, 36, 128, 580, 56, 30, GMUITheme.Current.Heading, heading: true);
        float nameWidth = Mathf.Min(580, name.GetPreferredValues(hero).x + 8);
        name.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, nameWidth);
        Fit(name);
        style.Label(body, $"Level {GameState.Level}", 48 + nameWidth, 128, 156, 56, 22, Bronze);
        var stats = GMSkillStats.HeroStats();
        Vital("Life", 196, true);
        // A8: no Flasks row under the Penitent; everything below moves up into its band and the Bonuses list grows by it
        // (the Life row ends at 255; the rule then sits at 266, the same 10 px gap the Flasks row left above it)
        float lift = Vital("Flasks", 256, false) ? 0 : 48;
        style.Rule(body, 36, 314 - lift, 760, 2);
        Group("Offense", 36, HeroKit.Current.ranged ? StaffStats : AttackStats);
        Group("Survival", 428, new[] { "Damage taken", "Life steal" });
        BuildBonuses(36, 760, lift);

        bool Vital(string key, float y, bool life)
        {
            var stat = stats.Find(item => item.label == key);
            if (stat == null) return false;
            ReadSplitValue(StatValue(stat), out int current, out int maximum);
            if (life && OnMarchMap) current = maximum;
            string value = life ? $"{current} / {maximum}" : $"{current} of {maximum}";
            var row = Node(body, key, 36, y, 760, life ? 59 : 48);
            style.Label(row, key, 6, 0, 100, life ? 28 : 48, 18);
            Color ink = stat.changed ? Positive : Parchment;
            RightLabel(row, value, 560, 0, 194, life ? 28 : 48, ink);
            if (life) LifeBar(row, maximum > 0 ? (float)current / maximum : 0);
            else Flasks(row, current, maximum);
            AddEntry(row, () => StatDetail(stat, value, ink));
            return true;
        }

        void Group(string title, float x, string[] keys)
        {
            Section(body, title, x, 328 - lift, 368);
            float y = 356 - lift;
            foreach (string key in keys)
            {
                var stat = stats.Find(item => item.label == key);
                if (stat == null) continue;
                string value = StatValue(stat);
                int change = StatChange(stat, value);
                Color ink = change > 0 ? Positive : change < 0 ? Negative : Parchment;
                var row = Node(body, key, x, y, 368, 34);
                style.Label(row, key, 6, 0, 218, 34, 18);
                Fit(RightLabel(row, value, 224, 0, 138, 34, ink));
                if (key == "Damage") firstItem = entries.Count;
                AddEntry(row, () => StatDetail(stat, value, ink));
                y += 34;
            }
        }
    }

    static string StatValue(GMHeroStat stat) => stat.now.Split(new[] { " (" }, StringSplitOptions.None)[0];

    static int EarnedRank(Domain domain) => GMDomainLedger.On(domain, 9) ? 9 :
        GMDomainLedger.On(domain, 6) ? 6 : GMDomainLedger.On(domain, 3) ? 3 : 0;

    static void ReadSplitValue(string value, out int current, out int maximum)
    {
        string[] parts = value.Split('/');
        int.TryParse(parts[0].Trim(), out current);
        maximum = current;
        if (parts.Length > 1 && int.TryParse(parts[1].Trim(), out int parsed)) maximum = parsed;
    }

    void LifeBar(RectTransform row, float fraction)
    {
        var hud = root.battle;
        if (!hud || !hud.healthFill) return;
        var mask = hud.healthFill.GetComponentInParent<Mask>(true);
        if (!mask || !(mask.transform.parent is RectTransform art)) return;

        // Keep the sliced frame, mask and tip-to-tip fill span in HUD coordinates.
        var size = art.rect.size;
        if (size.x <= 0 || size.y <= 0) return;
        var bar = Node(row, "Life bar", 0, 28, size.x, size.y);
        bar.localScale = Vector3.one * (row.rect.width / size.x);
        foreach (Transform layer in art)
        {
            if (hud.healthLabel && layer == hud.healthLabel.transform) continue;
            var copy = Instantiate(layer, bar, false);
            if (layer != mask.transform) continue;
            var fill = copy.Find("Fill_Span/SPR_Fill").GetComponent<Image>();
            fill.color = GMBattleHud.HealthRed;
            fill.fillAmount = Mathf.Clamp01(fraction);
        }
    }

    void Flasks(RectTransform row, int current, int maximum)
    {
        var glass = root.battle ? root.battle.flaskFill : null;
        var shell = glass ? glass.transform.parent.Find("SPR_Flask_Body")?.GetComponent<Image>() : null;
        if (!glass || !shell) return;
        float step = Mathf.Min(44, 420f / Mathf.Max(1, maximum));
        for (int i = 0; i < maximum; i++)
        {
            float x = 120 + i * step;
            Picture(row, shell.sprite, x, 4, 40, 40, IronTrim).color = IronTrim;
            var tint = i < current ? GMUITheme.Current.FullGlass : GMUITheme.Current.SpentGlass;
            Picture(row, glass.sprite, x, 4, 40, 40, tint).color = tint;
        }
    }

    /// lift (A8): the Penitent's STATS page has no Flasks row; the pane starts that much higher and its list is that much taller.
    void BuildBonuses(float x, float width, float lift = 0)
    {
        var pane = Node(body, "Bonuses", x, 576 - lift, width, 198 + lift);
        Section(pane, "Bonuses", 0, 0, width);
        var bonuses = GameState.PassiveViews.Concat(GameState.Keystones)
            .Select(bonus =>
            {
                var (label, value) = SkillTracks.PassiveRow(bonus.id, bonus.count);
                label = label switch
                {
                    "Maximum Life" => "Max Life",
                    _ => label
                };
                string effect = label.Length == 0 ? "" : value.Split(' ')[0] + " " + label;
                if (bonus.id == "bitingcold") effect = $"+{bonus.count * 10}% Chill Slow";
                if (bonus.id == "fragile") effect = $"+{bonus.count * 5}% Damage\nto Brittle";
                if (bonus.id == "bloodprice") effect = "No cooldowns";
                if (bonus.id == "unmoved") effect = "25% Damage Reduction";
                return (bonus.name, bonus.line, icon: Library.Icon(bonus.icon), bonus.count,
                    ring: bonus.noDomain ? Bronze : DomainInk(bonus.domain), effect);
            }).ToList();
        if (bonuses.Count == 0)
        {
            style.Label(pane, "No bonuses yet.", 6, 28, width - 12, 34, 18, Muted);
            return;
        }
        var list = Scroll(pane, 0, 28, width, 170 + lift);
        list.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(170 + lift, (bonuses.Count + 1) / 2 * 34));
        for (int i = 0; i < bonuses.Count; i++)
        {
            var bonus = bonuses[i];
            var chip = Node(list.content, bonus.name, i % 2 * 392, i / 2 * 34, 368, 34);
            style.Socket(chip, 6, 3, 28, bonus.icon, bonus.ring);
            string stack = bonus.count > 1 ? " ×" + bonus.count : "";
            Fit(style.Label(chip, bonus.name + stack, 40, 0, 170, 34, 18));
            Fit(RightLabel(chip, bonus.effect.Replace("\n", " "), 210, 0, 152, 34, Positive, 16));
            AddEntry(chip, () =>
            {
                DetailTitle(bonus.name);
                DetailText(bonus.line);
                EndDetail();
            }, list: list);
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

    void StatDetail(GMHeroStat stat, string value, Color ink)
    {
        DetailTitle(stat.label, value, ink);
        DetailText(stat.label switch
        {
            "Damage" => "Your base damage before each attack or skill applies its own strength.",
            "Attack speed" => "How fast your weapon attacks.",
            "Critical hit chance" => "The chance that a hit deals extra damage.",
            "Area" => "How much ground your area skills cover.",
            "Reach" => "How far your swings reach.",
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
        if (sources.Count == 0) DetailRow("Base value", value);
        foreach (string source in sources.Take(8))
        {
            int colon = source.IndexOf(": ", StringComparison.Ordinal);
            string label = colon < 0 ? source : source.Substring(0, colon);
            string amount = colon < 0 ? "" : source.Substring(colon + 2);
            Domain? domain = null;
            foreach (var candidate in Domains)
                if (label.StartsWith(candidate + " ", StringComparison.Ordinal)) domain = candidate;
            DetailRow(label, amount, stone: domain);
        }
        EndDetail();
    }

    void BuildDomains()
    {
        BuildDetailPane();
        var campaign = GM.I ? GM.I.campaign : null;
        firstItem = Array.IndexOf(Domains, Domains.OrderByDescending(GMMapWords.Points).First());
        var pane = Node(body, "Domain banners", 36, 128, 760, 672);
        var banners = Node(pane, "Banner drop area", 0, 0, 760, 672);
        banners.gameObject.AddComponent<RectMask2D>();
        for (int i = 0; i < Domains.Length; i++)
        {
            var domain = Domains[i];
            int points = GMMapWords.Points(domain);
            var bonuses = GMMapWords.Bonuses(domain).OrderBy(b => b.rank).ToArray();
            var banner = GMDomainBanner.Create(style, banners, i, points, bonuses, EarnedRank(domain));
            // Domain points polish (2026-12-09)
            var lords = campaign?.StormOpen == true ? RuneBook.OfDomain(domain).ToArray() : Array.Empty<DomainRune>();
            if (lords.Length > 0) BuildStormMarks(banner.Cloth, campaign, lords);
            AddEntry((RectTransform)banner.transform, () => DomainDetail(domain, points), banner: banner);
        }
    }

    void BuildStormMarks(RectTransform cloth, Campaign campaign, DomainRune[] lords)
    {
        float width = cloth.rect.width;
        style.Label(cloth, "Storm marks", 8, 460, width - 16, 27, 18, Parchment, center: true);
        for (int i = 0; i < lords.Length; i++)
        {
            var lord = lords[i];
            bool marked = campaign.HasStormMark(lord);
            var icon = lord.Icon;
            if (!icon) icon = style.Dressing[GMMenuDressingArt.Piece.Elite];
            float x = (width - 100) / 2 + i * 56;
            style.Dress(cloth, GMMenuDressingArt.Piece.Pip, x, 492, 44, 44, marked ? Gold : WithAlpha(Muted, .45f));
            Picture(cloth, icon, x + 7, 499, 30, 30, marked ? Parchment : WithAlpha(Muted, .36f));
        }
    }

    void DomainDetail(Domain domain, int points)
    {
        var campaign = GM.I ? GM.I.campaign : null;
        var lords = campaign?.StormOpen == true ? RuneBook.OfDomain(domain).ToArray() : Array.Empty<DomainRune>();
        var bonuses = GMMapWords.Bonuses(domain).OrderBy(b => b.rank).ToArray();
        var earned = bonuses.Where(b => GMDomainLedger.On(domain, b.rank)).ToArray();
        var pending = bonuses.Except(earned).ToArray();
        DetailTitle(domain.ToString(), Points(points), DomainInk(domain), GMUIStyle.DomainIcon(domain));
        if (lords.Length > 0)
        {
            DetailCaption("Storm marks");
            foreach (var lord in lords)
            {
                bool marked = campaign.HasStormMark(lord);
                DetailRow(lord.Lord, marked ? "Won" : "Win in Storm", marked ? Gold : Parchment, earned: marked);
            }
        }
        if (earned.Length > 0)
        {
            DetailCaption("You have now");
            foreach (var bonus in earned) Describe(bonus, true);
        }
        if (pending.Length == 0)
            DetailText($"Every {domain} bonus is yours.");
        else
        {
            DetailCaption("Next");
            var next = pending[0];
            DetailRow(next.name, GMMapWords.MorePoints(domain, next.rank - points), Parchment, domain);
            DetailText(next.line);
            if (pending.Length > 1)
            {
                DetailCaption("Later");
                foreach (var bonus in pending.Skip(1)) Describe(bonus, false);
            }
        }
        if (campaign?.march != null)
        {
            DetailCaption("Battle spoils");
            DetailRow("Ordinary battle", $"+{MarchSpoils.OrdinaryPoints} {domain}");
            DetailRow("Lord", $"+{MarchSpoils.LordPoints} {domain}");
            if (campaign.Tier == 2)
                DetailText($"Storm elite battles give +{MarchSpoils.StormNewRunePoints} {domain} with a new rune, or +{MarchSpoils.StormOwnedRunePoints} if you own the rune.");
            DetailText("Domain points reset each march.");
        }
        EndDetail();

        void Describe(DominionDef bonus, bool lit)
        {
            DetailRow(bonus.name, "", stone: domain, earned: lit);
            DetailText(bonus.line);
        }
    }

    static string Points(int n) => n + (n == 1 ? " point" : " points");
}
