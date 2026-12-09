using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using static GMMenuDressingArt;
using static GMMenuStyle;
using Art = GMRewardScreenArt.Art;

internal sealed partial class GMRewardScreen
{
    // UI redesign (2026-12-09): one battle summary, with an earned-only list and the existing domain standard.
    readonly List<(TMP_Text label, float value, Func<float, string> format)> statTiles = new(6);
    readonly List<CanvasGroup> spoilRows = new(4);
    float countFrom;
    bool counting;

    void ShowDomain()
    {
        string title = reward.kind switch
        {
            MarchSpoils.Kind.Lord => $"{reward.territory.Lord} IS FALLEN",
            MarchSpoils.Kind.Elite => $"ELITE BATTLE WON · {reward.territory.Name}",
            _ => $"FIELD TAKEN · {reward.territory.Name}"
        };
        bool lord = reward.kind == MarchSpoils.Kind.Lord;
        Sprite badge = style.Dressing[lord ? Piece.Elite : IsNamedReward ? Piece.Kills : Piece.Flag];
        OpenPage(1, "Battle spoils", SpoilsSize);
        TitlePlate(title.ToUpperInvariant(), 44, 34, 700, 68, 42, badge, IsNamedReward ? ThreatInk : Gold);
        Copy(page, $"{reward.territory.Name} · Battle {reward.territory.Line} of {MarchRun.Steps}", 770, 34, 420, 68, 22, Muted);
        Copy(page, "BATTLE SPOILS", 1260, 34, 316, 68, 20, Bronze,
            alignment: TextAlignmentOptions.MidlineRight).characterSpacing = 3;
        Divider(page, 44, 112, 1532, 16, Bronze);
        GMDomainBanner.Create(style, page, reward.domain, showedSpoils ? reward.pointsAfter : reward.pointsBefore,
            reward.pointsAfter, 49);

        statTiles.Clear();
        spoilRows.Clear();
        counting = !showedSpoils;
        countFrom = Time.unscaledTime + .12f;
        if (counting) acceptAt = Time.unscaledTime + .5f;
        showedSpoils = true;
        BuildBattleStats();

        bool choosing = reward.sigilChoiceNeeded && reward.resolveSigil != null;
        int sigilAction = BuildSpoils(choosing);
        Divider(page, 44, 698, 1532, 12, FootRule);
        if (reward.bankedCards > 0)
        {
            Picture(page, Sprite(Art.Notification), 53, 733, 26, 26, Gold);
            Copy(page, $"Cards waiting: {reward.bankedCards}", 88, 726, 300, 40, 22, Parchment);
        }

        int continueAction = Choice("Continue", page, 1240, 716, 330, 62, 26, 2, Continue, enabled: !choosing);
        if (!choosing) cancel = () => Submit(continueAction);
        SetFocus(choosing ? sigilAction : continueAction);
    }

    void BuildBattleStats()
    {
        Section("THE BATTLE", 330, 146, 560, Bronze);
        StatTile(0, "Kills", result.kills, Number, style.Dressing[Piece.Kills], Parchment);
        StatTile(1, "Battle time", result.time, Clock, style.Dressing[Piece.Time], Parchment);
        StatTile(2, "Damage dealt", result.damageDealt, Number, Sprite(Art.Attack), Parchment);
        StatTile(3, "Damage taken", result.damageTaken, Number, Sprite(Art.Defense), Parchment);
        StatTile(4, "Elites slain", result.elitesSlain, Number, style.Dressing[Piece.Elite], ThreatInk);
        StatTile(5, "Flasks used", result.flasksUsed, Number, Sprite(Art.Potions), Parchment);

        Section("TOP DAMAGE", 330, 514, 560, Bronze);
        var panel = style.Panel(page, "Damage sources", 330, 548, 560, 150, Slate);
        // UI fix 1 (2026-12-09): keep all three columns inside the frame and inset each fill in its track.
        const float padding = 24, trackX = 262, trackWidth = 196, trackInset = 2;
        var sources = result.damageShare.Where(source => source.share > 0).Take(3).ToArray();
        if (sources.Length == 0)
        {
            Copy(panel, "No damage recorded.", padding, 18, 560 - 2 * padding, 30, 23, Parchment);
            return;
        }

        for (int i = 0; i < sources.Length; i++)
        {
            var (name, share) = sources[i];
            float y = 18 + i * 40;
            Color ink = i == 0 ? Gold : Parchment;
            Copy(panel, name, padding, y, trackX - padding - 12, 30, 23, ink);
            Copy(panel, Mathf.RoundToInt(share * 100) + "%", 470, y, 560 - padding - 470, 30, 23, ink,
                alignment: TextAlignmentOptions.MidlineRight);
            var track = Node(panel, name + " damage track", trackX, y + 8, trackWidth, 14);
            Layer(track, null, new Color32(10, 12, 15, 255));
            float width = (trackWidth - 2 * trackInset) * Mathf.Clamp01(share / sources[0].share);
            Picture(track, null, trackInset, trackInset, width, 10,
                i == 0 ? Gold : new Color32(155, 143, 120, 255));
        }
    }

    void StatTile(int index, string caption, float value, Func<float, string> format, Sprite icon, Color ink)
    {
        var tile = style.Panel(page, caption, 330 + index % 2 * 286, 184 + index / 2 * 106, 274, 96, Slate);
        Socket(tile, 18, 18, 60, icon, ink);
        var number = Copy(tile, format(counting ? 0 : value), 90, 10, 174, 48, 38, Parchment);
        Copy(tile, caption, 90, 56, 174, 28, 22, Parchment);
        statTiles.Add((number, value, format));
    }

    static string Number(float value)
    {
        if (value >= 999500) return (value / 1000000).ToString("0.#", CultureInfo.InvariantCulture) + "M";
        if (value >= 10000) return (value / 1000).ToString("0", CultureInfo.InvariantCulture) + "k";
        return value.ToString("N0", CultureInfo.InvariantCulture);
    }

    static string Clock(float value)
    {
        int seconds = Mathf.FloorToInt(value);
        return $"{seconds / 60}:{seconds % 60:00}";
    }

    void AnimateSpoils(bool skip)
    {
        if (PageNumber != 1 || !counting) return;
        float elapsed = Time.unscaledTime - countFrom;
        for (int i = 0; i < statTiles.Count; i++)
        {
            var (label, value, format) = statTiles[i];
            float progress = skip ? 1 : Mathf.Clamp01((elapsed - .08f * i) / .6f);
            string text = format(Mathf.Lerp(0, value, progress));
            if (label.text != text) label.text = text;
        }

        for (int i = 0; i < spoilRows.Count; i++)
            spoilRows[i].alpha = skip ? 1 : Mathf.Clamp01((elapsed - .1f * i) / .34f);

        if (skip || elapsed >= 1f) counting = false;
    }

    int BuildSpoils(bool choosing)
    {
        Section("SPOILS", 930, 146, 640, Gold);
        int gain = reward.pointsAfter - reward.pointsBefore;
        bool hasSigil = !string.IsNullOrEmpty(reward.sigil);
        bool hasRune = rune != null || reward.runeAlreadyOwned;
        var build = GM.I.campaign.build;
        var skills = BuildData.Skills.Where(s => !s.noDomain && s.domain == reward.domain && HeroKit.CanDeal(s)).ToArray();
        string cards = reward.firstPoints
            ? string.Join(", ", skills.Where(s => build.Owned(s.id) == null).Select(s => s.name))
            : "";
        string missing = reward.bonusCrossed != null ? MissingStatus(reward.bonusCrossed, skills, build) : null;
        float pointsExtra = cards.Length > 0 ? 44 : 0;
        float bonusExtra = missing != null ? 40 : 0;
        float height = (gain > 0 ? 120 + pointsExtra : 0) +
            (reward.bonusCrossed != null ? 120 + bonusExtra : 0) +
            (hasSigil ? choosing ? 158 : 96 : 0) + (hasRune ? 126 : 0);
        bool compact = height > 522;
        float y = 184;

        if (gain > 0)
        {
            var row = RewardRow($"+{gain} {reward.domain}", y, (compact ? 88 : 112) + pointsExtra,
                DomainGlyph(reward.domain), RewardInk(reward.domain), compact);
            WriteStats(row, compact);
            if (cards.Length > 0)
            {
                float hintY = (compact ? 86 : 105);
                Copy(row, $"{reward.domain} skills can now appear on your cards: {cards}", 88, hintY, 528, 39, 21, Parchment,
                    alignment: TextAlignmentOptions.TopLeft, wrap: true);
            }
            y += row.rect.height + 8;
        }

        if (reward.bonusCrossed != null)
        {
            var bonus = reward.bonusCrossed;
            var row = RewardRow("Unlocked · " + bonus.name, y, (compact ? 84 : 112) + bonusExtra,
                Sprite(Art.Unlock), Gold, compact);
            Copy(row, GMMapWords.BonusLine(bonus), 88, compact ? 33 : 44, 528, compact ? 28 : 34, 22, Parchment, wrap: true);
            Copy(row, "It lasts for the rest of this march.", 88, compact ? 61 : 78, 528, 24, 21, Parchment);
            if (missing != null)
                Copy(row, missing, 88, compact ? 84 : 106, 528, 36, 21, Parchment,
                    alignment: TextAlignmentOptions.TopLeft, wrap: true);
            y += row.rect.height + 8;
        }

        int sigilAction = -1;
        if (hasSigil)
        {
            var row = BuildSigil(y, choosing, compact, out sigilAction);
            y += row.rect.height + 8;
        }

        if (hasRune)
        {
            var visibleRune = rune ?? RuneBook.Find(reward.territory.RuneId);
            string title = visibleRune != null ? "Rune taken · " + visibleRune.Name : "Rune taken";
            if (reward.runeAlreadyOwned && visibleRune != null) title = visibleRune.Name;
            var row = RewardRow(title, y, compact ? 100 : 118, RuneIcon(style, visibleRune),
                RewardInk(visibleRune?.Domain ?? reward.domain), compact);
            string copy = reward.runeAlreadyOwned ? reward.kind == MarchSpoils.Kind.Lord
                ? "You already carry his rune." : "You already carry this rune." : visibleRune?.Line;
            if (!string.IsNullOrEmpty(copy))
                Copy(row, copy, 88, compact ? 34 : 44, runePending ? 312 : 528, compact ? 56 : 62, 22, Parchment,
                    alignment: TextAlignmentOptions.TopLeft, wrap: true);
            if (runePending) Choice("Choose a socket", row, 408, compact ? 34 : 38, 212, 44, 21, 1, ShowRune);
        }
        return sigilAction;
    }

    RectTransform RewardRow(string title, float y, float height, Sprite icon, Color ink, bool compact)
    {
        var row = style.Panel(page, title, 930, y, 640, height, RewardLeather);
        Socket(row, 16, compact ? 9 : 14, 60, icon, ink);
        Copy(row, title, 88, compact ? 4 : 10, 530, compact ? 30 : 34, 27, Gold);
        var fade = row.gameObject.AddComponent<CanvasGroup>();
        fade.alpha = counting ? 0 : 1;
        spoilRows.Add(fade);
        return row;
    }

    static Sprite DomainGlyph(Domain domain) => Sprite(domain switch
    {
        Domain.Frost => Art.Frost,
        Domain.Hex => Art.Hex,
        Domain.Blood => Art.Blood,
        _ => Art.Bone
    });

    static Color RewardInk(Domain domain) => domain == Domain.Blood ? new Color32(220, 159, 106, 255) : DomainInk(domain);

    void WriteStats(RectTransform row, bool compact)
    {
        var captions = reward.domain switch
        {
            Domain.Frost => new[] { "Area", "Slow strength" },
            Domain.Hex => new[] { "Critical hit chance", "Damage to Cursed foes" },
            Domain.Blood => new[] { "Life stolen", "Attack speed" },
            _ => new[] { "Projectile damage", "Extra projectiles" }
        };
        var before = PointValues(reward.domain, reward.pointsBefore);
        var after = PointValues(reward.domain, reward.pointsAfter);
        for (int i = 0; i < captions.Length; i++)
        {
            float y = (compact ? 34 : 44) + i * (compact ? 23 : 27);
            Copy(row, captions[i], 88, y, 340, 26, 22, Parchment);
            Copy(row, $"{before[i]} → {Ink(after[i], Gold)}", 440, y, 180, 26, 22, Parchment,
                alignment: TextAlignmentOptions.MidlineRight);
        }
    }

    RectTransform BuildSigil(float y, bool choosing, bool compact, out int firstAction)
    {
        string name = Battle.SigilName(reward.sigil);
        float height = choosing ? compact ? 122 : 150 : compact ? 76 : 88;
        var row = RewardRow(choosing ? "CHOOSE YOUR SIGIL" : $"Sigil taken · {name}", y, height,
            style.Dressing[Piece.Sigil], Gold, compact);
        var line = Copy(row, Battle.SigilLine(reward.sigil), 88, compact ? 34 : 44, 528, choosing && compact ? 30 : 38,
            22, Parchment, wrap: true);
        firstAction = -1;
        if (!choosing) return row;

        string current = GM.I.campaign.carried;
        firstAction = Choice("Take " + name, row, 32, height - 57, 280, 48, 19, 0, () => Resolve(true));
        int keepAction = Choice("Keep " + Battle.SigilName(current), row, 328, height - 57, 280, 48, 19, 0, () => Resolve(false));
        onFocus = index => FitCopy(line, Battle.SigilLine(index == keepAction ? current : reward.sigil), 22, 528,
            line.rectTransform.rect.height, true);
        return row;

        void Resolve(bool swap)
        {
            reward.resolveSigil(swap);
            reward.sigilChoiceNeeded = false;
            ShowDomain();
        }
    }

    // Stats owns the per-point numbers and exposes the two totals in display order.
    static string[] PointValues(Domain domain, int points)
    {
        var percentages = Regex.Matches(Stats.Describe(domain, points), @"\d+%");
        string Value(int slot) => slot < percentages.Count ? percentages[slot].Value : "0%";
        return new[] { Value(0), domain == Domain.Bone ? (points / Stats.ProjectileInterval).ToString() : Value(1) };
    }

    static string MissingStatus(DominionDef bonus, SkillDef[] skills, Build build)
    {
        string verb;
        string[] sources;
        switch (bonus.domain, bonus.rank)
        {
            case (Domain.Frost, 3):
            case (Domain.Frost, 6):
                verb = bonus.rank == 3 ? "Chills foes" : "freezes foes";
                sources = new[] { "rimesweep", "rimestomp", "lance", "hoarfrost", "glacierheart" };
                break;
            case (Domain.Hex, _):
                verb = "Curses foes";
                sources = new[] { "markingthrust", "headsmansleap", "doomingblow", "witchmark", "gravecircle", "glyph" };
                break;
            case (Domain.Blood, _):
                verb = "makes foes Bleed";
                sources = new[] { "harvest", "rendingflurry", "aegis", "bloodray", "redtide", "bloodstones" };
                break;
            case (Domain.Bone, 3):
            case (Domain.Bone, 6):
                verb = "makes foes Brittle";
                sources = new[] { "bonebreaker", "gravequake", "spikes", "shards", "charnelskull" };
                break;
            default:
                return null;
        }
        if (sources.Any(id => build.Owned(id) != null)) return null;
        var names = skills.Where(s => sources.Contains(s.id)).Select(s => s.name).Take(2).ToArray();
        return names.Length == 2 ? $"None of your skills {verb} yet. {names[0]} and {names[1]} do." : null;
    }
}
