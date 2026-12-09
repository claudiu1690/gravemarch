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
        const float inkInset = 4;
        float width = DetailWidth - 2 * inkInset;
        var label = style.Label(details.content, words, inkInset, detailY, width, 56, size, color);
        label.margin = new Vector4(inkInset, 0, inkInset, 0);
        float height = Mathf.Max(40, Mathf.Ceil(label.GetPreferredValues(words, width - 2 * inkInset, 0).y) + 10);
        GMBuildSheet.TL(label.rectTransform, inkInset, detailY, width, height);
        detailY += height + Step;
    }

    void DetailCaption(string name)
    {
        detailY += Step;
        style.Caption(details.content, name, 8, detailY, DetailWidth - 16);
        detailY += 40 + Step;
    }

    void DetailRow(string name, string value, Color? valueInk = null, Domain? stone = null, bool earned = false)
    {
        const float nameWidth = 343;
        float inset = stone.HasValue ? 52 : 0;
        var left = style.Label(details.content, name, inset, detailY, nameWidth - inset, 40, color: earned ? Gold : Muted);
        var right = RightLabel(details.content, value, nameWidth + TextPadding, detailY,
            DetailWidth - nameWidth - TextPadding, 40, valueInk ?? Parchment);
        float h = Mathf.Max(44, left.GetPreferredValues().y + 6, right.GetPreferredValues().y + 6);
        left.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, h);
        right.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, h);
        if (stone.HasValue)
        {
            var sprite = style.Art.Stone(Array.IndexOf(Domains, stone.Value));
            Picture(details.content, sprite, 0, detailY + (h - 40) / 2, 40, 40,
                WithAlpha(JewelInk(stone.Value), earned ? 1 : .25f));
        }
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
        var heroStats = GMSkillStats.HeroStats();
        var kind = HeroKit.Current.ranged ? Weapons.Staff : Weapons.Kind;
        var weapon = style.Panel(body, "Weapon", LeftColumn, BodyTop, LeftWidth, 112);
        var attack = (GM.I ? GM.I.campaign?.build : null)?.attack ?? Battle.Build?.attack;
        var attackView = new SkillView();
        if (attack != null) Build.FillForkView(attack, attackView);
        style.Socket(weapon, 32, 16, 80, attack == null ? Library.Icon("attack") : Build.SkillIcon(attack.def), IronTrim);
        ForkTag(weapon, GMSkillStats.SideName(attackView), LeftWidth - 296, 36, 264, 42);
        style.Label(weapon, kind.name.ToUpperInvariant(), 126, 23, 860, 35);
        var speed = heroStats.Find(stat => stat.label == "Attack speed");
        var foes = heroStats.Find(stat => stat.label == "Foes per swing");
        string targets = foes == null || foes.now == "no limit" ? "Hits every foe in reach" :
            $"Hits up to {StatValue(foes)} foes";
        string attackLine = HeroKit.Current.ranged ? "Casts a bolt at a nearby foe" :
            $"Attack Speed {speed?.now ?? "100%"} · {targets}";
        style.Label(weapon, attackLine, 126, 55, 856, 35, color: Muted);
        AddEntry(weapon, () =>
        {
            DetailTitle(kind.name);
            DetailText(kind.line);
            DetailCaption("Stats");
            foreach (string name in HeroKit.Current.ranged ?
                new[] { "Damage", "Attack speed", "Projectile damage", "Extra projectiles" } :
                new[] { "Damage", "Attack speed", "Foes per swing", "Reach" })
            {
                var stat = heroStats.Find(value => value.label == name);
                if (stat == null) continue;
                DetailRow(name == "Attack speed" ? "Attack Speed" : name == "Foes per swing" ? "Targets per Swing" : name, StatValue(stat));
            }
            if (!string.IsNullOrEmpty(attackView.sideAName))
            {
                DetailCaption(attack.def.name);
                ForkDetail(attackView);
            }
            EndDetail();
        }, tile: true);

        var skills = GameState.Skills;
        bool firstEmpty = true;
        for (int i = 0; i < 6; i++)
        {
            var skill = skills != null && i < skills.Count ? skills[i] : null;
            if (string.IsNullOrEmpty(skill?.id)) skill = null;
            bool neutral = skill == null || BuildData.Skill(skill.id)?.noDomain == true;
            string title = skill?.name ?? "Empty";
            var tile = style.Panel(body, title, LeftColumn + (i % 2) * (TileWidth + Step),
                BodyTop + 112 + Step + (i / 2) * (196 + Step), TileWidth, 196);
            if (skill == null)
            {
                style.Socket(tile, 30, 54, 88, GMMapArt.Current.Sprite(GMMapArt.Swords), WithAlpha(IronTrim, .6f),
                    WithAlpha(Parchment, .2f));
                style.Label(tile, title, 140, firstEmpty ? 54 : 73, 333, 49, color: Muted);
                if (firstEmpty)
                    style.Label(tile, "Your next level-up can fill this.", 140, 103, 333, 40, CaptionSize, Muted);
                firstEmpty = false;
                continue;
            }
            if (!neutral)
            {
                var stripe = Picture(tile, style.Art.line, 18, 30, 6, 136, DomainInk(skill.domain));
                stripe.preserveAspect = false;
            }
            style.Socket(tile, 30, 54, 88, skill.icon, neutral ? IronTrim : DomainInk(skill.domain));
            style.Label(tile, title, 140, 30, 333, 49);
            string fire = FireLine(skill);
            for (int j = 0; j < skill.maxLevel; j++)
                Picture(tile, style.Art.pip, 140 + 27 * j, 83, 20, 20, j < skill.level ? Gold : Empty);
            string side = GMSkillStats.SideName(skill);
            if (!string.IsNullOrEmpty(side)) ForkTag(tile, side, 284, 77, TileWidth - 304, 38);
            else if (skill.mastery) RightLabel(tile, "Mastered", 288, 70, 185, 46, Gold, CaptionSize);
            style.Label(tile, fire, 140, 116, 333, 50, color: Muted);
            AddEntry(tile, () => SkillDetail(skill, title, neutral, fire), tile: true);
        }
    }

    static string FireLine(SkillView skill)
    {
        // review fixes 2026-12-05 (wording brief 4.2): the rows say Cooldown / Kills to Cast / Cleave
        var timing = skill.stats?.FirstOrDefault(r => r.label is "Cooldown" or "Kills to Cast" or "Cleave");
        if (timing != null && !string.IsNullOrEmpty(timing.now))
            return timing.label switch
            {
                "Cooldown" => "Cooldown " + timing.now,
                "Kills to Cast" => $"Fires after {timing.now} kills",
                _ => timing.now
            };
        var def = BuildData.Skill(skill.id);
        return def != null && def.cooldown > 0 ? $"Cooldown {def.cooldown:0.##} s" : "Always active";
    }

    void SkillDetail(SkillView skill, string title, bool neutral, string fire)
    {
        DetailTitle(title, neutral ? "" : skill.domain.ToString(), neutral ? Parchment : DomainInk(skill.domain),
            neutral ? null : GMUIStyle.DomainIcon(skill.domain));
        if (skill == null) DetailText("Empty slot. Choose a skill when you level up.", Muted);
        else
        {
            DetailText(skill.effect);
            DetailCaption("Trigger");
            DetailText(Techniques.Owns(skill.id) ? "Fires when a foe is in reach. " + fire + "." : fire + ".");
            DetailCaption("Stats");
            foreach (var row in skill.stats.Where(r => r.label is not ("Cooldown" or "Kills to Cast"))) DetailRow(row.label, row.now);
            if (!string.IsNullOrEmpty(skill.sideAName))
            {
                ForkDetail(skill);
                EndDetail();
                return;
            }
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

    void ForkTag(RectTransform parent, string side, float x, float y, float width, float height)
    {
        if (string.IsNullOrEmpty(side)) return;
        var plate = Node(parent, side + " side tag", x, y, width, height);
        style.Bar(plate, Brass);
        var label = style.Label(plate, side, 10, 0, width - 20, height, CaptionSize, Gold, center: true);
        label.enableAutoSizing = true;
        label.fontSizeMin = 16f;
        label.fontSizeMax = CaptionSize;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Truncate;
    }

    void ForkDetail(SkillView skill)
    {
        const float gap = 14f, pad = 14f;
        float width = (DetailWidth - gap) * .5f;
        DetailCaption("Path");
        float a = SidePanel(1, skill.sideAName, skill.sideALine);
        float b = SidePanel(2, skill.sideBName, skill.sideBLine);
        detailY += Mathf.Max(a, b) + Step;

        float SidePanel(int side, string name, string line)
        {
            bool taken = skill.forkSide == side;
            bool closed = skill.forkSide != 0 && !taken;
            Color nameInk = taken ? Gold : closed ? Muted : Parchment;
            Color copyInk = closed ? Muted : Parchment;
            var panel = style.Panel(details.content, name, (side - 1) * (width + gap), detailY, width, 170);
            float y = pad;
            y = Copy(name, y, nameInk, CaptionSize);
            if (closed) y = Copy("Closed", y, Muted, CaptionSize);
            y = Copy(line, y + 6, copyInk, CaptionSize);
            if (taken)
                foreach (var card in skill.sideCards)
                {
                    Color ink = card.last ? Gold : card.taken ? Brass : Parchment;
                    y = Copy(card.name, y + 12, ink, CaptionSize);
                    y = Copy(card.taken ? "Taken" : "Not yet taken", y, card.taken ? Gold : Muted, CaptionSize);
                    y = Copy(card.line, y, card.last ? Gold : copyInk, CaptionSize);
                }
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, y + pad);
            return y + pad;

            float Copy(string text, float top, Color ink, float size)
            {
                var label = style.Label(panel, text, pad, top, width - 2 * pad, 42, size, ink);
                float height = TextHeight(label, width - 2 * pad, size + 8);
                GMBuildSheet.TL(label.rectTransform, pad, top, width - 2 * pad, height);
                return top + height;
            }
        }
    }

    static readonly string[] AttackStats =
        { "Damage", "Attack speed", "Critical hit chance", "Area", "Foes per swing", "Reach" };
    static readonly string[] StaffStats =
        { "Damage", "Attack speed", "Critical hit chance", "Area", "Projectile damage", "Extra projectiles" };
    static readonly string[] SurvivalStats = { "Life", "Flasks", "Damage taken", "Life steal" };

    void BuildStats()
    {
        var detail = style.Panel(body, "Stat details", DomainColumn, BodyTop, RightWidth, BodyHeight);
        style.PanelCap(detail);
        details = Scroll(detail, DetailInset, DetailTop, DetailWidth, 448);
        style.Rule(detail, 34, 485, DetailWidth);
        style.Caption(detail, "DOMAINS", 34, 493, DetailWidth);
        for (int i = 0; i < Domains.Length; i++)
        {
            var domain = Domains[i];
            var row = new GMDomainPointRow(style, detail, domain, 34, 523 + i * 46, compact: true);
            row.Paint(GMMapWords.Points(domain), null, EarnedRank(domain));
        }

        const float heroWidth = 330, statWidth = 324;
        float attackX = LeftColumn + heroWidth + ColumnGap;
        float survivalX = attackX + statWidth + ColumnGap;
        var bay = style.DisplayBay(body, "Hero figure", LeftColumn, BodyTop, heroWidth, BodyHeight,
            new Vector2(430, 680), new Vector2(165, 310), spotlightAlpha: 6);
        var look = GM.I ? GM.I.campaign?.look : null;
        if (look != null)
        {
            statsHero = HeroPreview.CreateStats(look);
            var renderGroup = Node(bay.Rect, "Hero figure render", 0, 20, heroWidth, 630);
            var portrait = style.BayRender(bay, renderGroup, "Live hero figure", 0, 0, heroWidth, 630, Color.white,
                GMMenuDressingArt.Finish.Neutral);
            portrait.texture = statsHero.cam.targetTexture;
            bay.Subject = portrait;
        }
        string name = HeroDisplayName(look);
        var title = style.Title(bay.Rect, $"{name} · Level {GameState.Level}", 26, 632, 278, 74, PanelTitleSize, heading: false);
        var nameLabel = title.GetComponentInChildren<TMP_Text>();
        nameLabel.fontStyle = FontStyles.Bold;
        nameLabel.enableAutoSizing = true;
        nameLabel.textWrappingMode = TextWrappingModes.NoWrap;
        nameLabel.overflowMode = TextOverflowModes.Ellipsis;

        var stats = GMSkillStats.HeroStats();
        Group("ATTACK", attackX, HeroKit.Current.ranged ? StaffStats : AttackStats);
        Group("SURVIVAL", survivalX, SurvivalStats);
        BuildBonuses(attackX);

        void Group(string title, float x, string[] names)
        {
            var panel = style.Panel(body, title, x, BodyTop, statWidth, 400);
            style.Title(panel, title, 26, 6, 184, 72, PanelTitleSize);
            float y = 78;
            foreach (string key in names)
            {
                var stat = stats.Find(s => s.label == key);
                if (stat == null) continue;
                string value = StatValue(stat);
                Color ink = StatChange(stat, value) > 0 ? Positive : Parchment;
                bool life = key == "Life", flasks = key == "Flasks";
                float h = life ? 94 : flasks ? 84 : 50;
                var row = Node(panel, key, 18, y, 288, h);
                if (life || flasks)
                {
                    ReadSplitValue(value, out int current, out int maximum);
                    style.Label(row, key, 16, 9, 250, 32, CaptionSize, Muted);
                    if (life)
                    {
                        if (RoadOpen) current = maximum;
                        value = $"{current} / {maximum}";
                        LifeBar(row, maximum > 0 ? (float)current / maximum : 0);
                        style.Label(row, value, 6, 47, 276, 38, CaptionSize, ink, center: true);
                    }
                    else Flasks(row, current, maximum);
                }
                else
                {
                    style.Label(row, key, 16, 0, 190, h, CaptionSize, Muted);
                    RightLabel(row, value, 204, 0, 68, h, ink, CaptionSize);
                }
                AddEntry(row, () => StatDetail(stat, value, ink));
                y += h;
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
        var hudFill = root.battle ? root.battle.healthFill : null;
        if (!hudFill) return;
        var hudBar = (RectTransform)root.battle.healthLabel.rectTransform.parent;
        // The battle HUD adds a full-size wrapper to its art on first use. Clone the art itself.
        var source = hudBar.Find("Health art") as RectTransform ?? hudBar;
        var bar = Instantiate(source, row, false);
        bar.localScale = Vector3.one;
        bar.name = "Battle HUD life bar";
        GMBuildSheet.TL(bar, 6, 55, 276, 22);
        foreach (var label in bar.GetComponentsInChildren<TMP_Text>(true)) label.gameObject.SetActive(false);
        foreach (var image in bar.GetComponentsInChildren<Image>(true))
        {
            image.raycastTarget = false;
            if (image.name == hudFill.name)
            {
                image.fillAmount = fraction;
                image.color = GMBattleHud.HealthRed;   // review fixes 2026-12-05: life reads red, as on the HUD
            }
            if (image.type == Image.Type.Sliced) image.pixelsPerUnitMultiplier = 3;
        }
    }

    void Flasks(RectTransform row, int current, int maximum)
    {
        var glass = root.battle ? root.battle.flaskFill : null;
        var shell = glass ? glass.transform.parent.Find("SPR_Flask_Body")?.GetComponent<Image>() : null;
        if (!glass || !shell || maximum <= 0) return;
        float step = Mathf.Min(44, 252f / maximum), size = Mathf.Min(48, step + 4);
        for (int i = 0; i < maximum; i++)
        {
            float x = 16 + i * step;
            Picture(row, glass.sprite, x, 34, size, size, i < current ? GMMenuDressingArt.FlaskPipRed : InsetIron);
            Picture(row, shell.sprite, x, 34, size, size, i < current ? Parchment : IronTrim);
        }
    }

    void BuildBonuses(float x)
    {
        var pane = style.Panel(body, "Bonuses", x, 576, 668, 312);
        style.Title(pane, "BONUSES", 25, 6, 200, 70, PanelTitleSize);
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
            style.Label(pane, "No bonuses yet. Level-up cards add them.", 30, 120, 608, 58, color: Muted, center: true);
            return;
        }
        var list = Scroll(pane, 16, 76, 636, 208);
        const float column = 318, stride = 60;
        list.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
            Mathf.Max(list.viewport.rect.height, Mathf.CeilToInt(bonuses.Count / 2f) * stride));
        for (int i = 0; i < bonuses.Count; i++)
        {
            var bonus = bonuses[i];
            var chip = Node(list.content, "Bonus chip: " + bonus.name, i % 2 * column, i / 2 * stride, column, stride);
            style.Socket(chip, 18, 8, 44, bonus.icon, bonus.ring, bonus.ring);
            float nameWidth = string.IsNullOrEmpty(bonus.effect) ? 225 : 112;
            string stack = bonus.count > 1 ? " " + Ink("x" + bonus.count, Muted) : "";
            var label = style.Label(chip, bonus.name + stack, 66, 0, nameWidth, stride, CaptionSize);
            label.lineSpacing = -9;
            if (!string.IsNullOrEmpty(bonus.effect))
            {
                var value = RightLabel(chip, bonus.effect, 179, 0, 122, stride, Positive, CaptionSize);
                value.lineSpacing = -9;
            }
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
            "Damage taken" => 0,
            "Attack speed" or "Area" or "Projectile damage" => percent.CompareTo(100f),
            _ => stat.changed ? 1 : 0
        };
    }

    void StatDetail(GMHeroStat stat, string value, Color ink)
    {
        DetailTitle(stat.label);
        const float valueWidth = 267;
        const float valueSize = 48;
        var headerValue = style.Label(details.content, value, DetailWidth - valueWidth, 0, valueWidth, 73, valueSize, ink);
        headerValue.fontStyle = FontStyles.Bold;
        headerValue.alignment = TextAlignmentOptions.MidlineRight;
        headerValue.enableAutoSizing = true;
        headerValue.fontSizeMin = PanelTitleSize;
        headerValue.fontSizeMax = valueSize;
        headerValue.margin = new Vector4(4, 4, 6, 4);
        headerValue.textWrappingMode = TextWrappingModes.NoWrap;
        var title = (RectTransform)details.content.GetChild(0);
        title.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, DetailWidth - valueWidth - 4);
        var titleLabel = title.GetComponentInChildren<TMP_Text>();
        GMBuildSheet.TL(titleLabel.rectTransform, 22, 0, title.rect.width - 44, title.rect.height);
        titleLabel.enableAutoSizing = true;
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
        if (sources.Count == 0) DetailText("Base value. Nothing adds to it yet.", Muted);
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
        var pane = style.Panel(body, "Domain banners", LeftColumn, BodyTop, LeftWidth, BodyHeight);
        var banners = Node(pane, "Banner drop area", 0, 0, LeftWidth, BodyHeight);
        banners.gameObject.AddComponent<RectMask2D>();
        for (int i = 0; i < Domains.Length; i++)
        {
            var domain = Domains[i];
            int points = GMMapWords.Points(domain);
            var bonuses = GMMapWords.Bonuses(domain).OrderBy(b => b.rank).ToArray();
            var earned = bonuses.Where(b => GMDomainLedger.On(domain, b.rank)).ToArray();
            var pending = bonuses.Except(earned).ToArray();
            var banner = GMDomainBanner.Create(style, banners, i, points, bonuses, EarnedRank(domain));
            AddEntry((RectTransform)banner.transform, () => DomainDetail(domain, points, earned, pending), banner: banner);
        }
    }

    void DomainDetail(Domain domain, int points, DominionDef[] earned, DominionDef[] pending)
    {
        DetailTitle(domain.ToString(), Points(points), DomainInk(domain), GMUIStyle.DomainIcon(domain));
        if (earned.Length > 0)
        {
            DetailCaption("You have now");
            foreach (var bonus in earned) Describe(bonus, true);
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
            DetailRow(next.name, $"{more} more {domain} {(more == 1 ? "point" : "points")}", Muted, domain);
            DetailText(next.line);
            if (pending.Length > 1)
            {
                DetailCaption("Later");
                foreach (var bonus in pending.Skip(1)) Describe(bonus, false);
            }
        }
        DetailCaption("Points come from");
        if (points > 0) DetailRow("Battles won", points.ToString());
        else DetailText($"Nothing gives {domain} points yet.", Muted);
        EndDetail();

        void Describe(DominionDef bonus, bool lit)
        {
            DetailRow(bonus.name, "", stone: domain, earned: lit);
            DetailText(bonus.line);
        }
    }

    static string Points(int n) => n + (n == 1 ? " point" : " points");
}
