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
        Copy(page, $"{reward.territory.Name} · {GMMapWords.BattleProgress(MarchRun.Stage + 1)}", 770, 34, 420, 68, 22, Muted);
        Copy(page, "BATTLE SPOILS", 1260, 34, 316, 68, 20, Bronze,
            alignment: TextAlignmentOptions.MidlineRight).characterSpacing = 3;
        Divider(page, 44, 112, 1532, 16, Bronze);
        GMDomainBanner.Create(style, page, reward.domain, showedSpoils ? reward.pointsAfter : reward.pointsBefore,
            reward.pointsAfter, 49);
        // Domain points polish (2026-12-09)
        if (reward.pointsAfter > reward.pointsBefore && GMMapWords.ToNextBonus(reward.domain, reward.pointsAfter) is string next)
            Copy(page, next, 84, 520, 172, 50, 18, Parchment, alignment: TextAlignmentOptions.Center, wrap: true);

        statTiles.Clear();
        spoilRows.Clear();
        counting = !showedSpoils;
        countFrom = Time.unscaledTime + .12f;
        if (counting) acceptAt = Time.unscaledTime + .5f;
        showedSpoils = true;
        BuildBattleStats();

        bool choosing = reward.sigilChoiceNeeded && reward.resolveSigil != null;
        int sigilAction = BuildSpoils(choosing, out float spoilsEnd);
        float extra = Mathf.Max(0, spoilsEnd - 698);
        var size = SpoilsSize + Vector2.up * extra;
        page.sizeDelta = window.sizeDelta = size;
        window.localScale = Vector3.one * Mathf.Min(1, 1010 / size.y);
        Divider(page, 44, 698 + extra, 1532, 12, FootRule);
        if (reward.bankedCards > 0)
        {
            Picture(page, Sprite(Art.Notification), 53, 733 + extra, 26, 26, Gold);
            Copy(page, $"Cards waiting: {reward.bankedCards}", 88, 726 + extra, 300, 40, 22, Parchment);
        }

        int continueAction = Choice("Continue", page, 1240, 716 + extra, 330, 62, 26, 2, Continue, enabled: !choosing);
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
        // A8: the Penitent has no flask, so no "Flasks used" tile (the battle just fought decides; the march may be over)
        bool penitent = Setups.ThisBattle != null ? Setups.ThisBattle.Id == Setups.Penitent : Setups.PenitentOn;
        if (!penitent) StatTile(5, "Flasks used", result.flasksUsed, Number, Sprite(Art.Potions), Parchment);

        Section("TOP DAMAGE", 330, 514, 560, Bronze);
        var panel = style.Panel(page, "Damage sources", 330, 548, 560, 150, Slate);
        // UI fix 1 (2026-12-09): keep all three columns inside the frame and inset each fill in its track.
        const float padding = 40, trackX = 252, trackWidth = 180, trackInset = 2, pctX = 444;   // 16 Dec: text clear of the frame edges
        var sources = result.damageShare.Where(source => source.share > 0).Take(3).ToArray();
        if (sources.Length == 0)
        {
            Copy(panel, "No damage recorded.", padding, 18, 560 - 2 * padding, 30, 23, Parchment);
            return;
        }

        for (int i = 0; i < sources.Length; i++)
        {
            var (name, share) = sources[i];
            float y = 24 + i * 34;   // 15-16 Dec: three rows stay clear of the frame (owner saw them overlap)
            Color ink = i == 0 ? Gold : Parchment;
            Copy(panel, name, padding, y, trackX - padding - 12, 30, 21, ink);
            Copy(panel, Mathf.RoundToInt(share * 100) + "%", pctX, y, 560 - padding - pctX, 30, 21, ink,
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

    int BuildSpoils(bool choosing, out float end)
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
        float y = 184;
        // The nine-slice has transparent margins and a wider rail at the sides.
        const float left = 96, sideInset = 52, padding = 42, width = 640 - left - sideInset;
        RectTransform row = null;
        float cursor = 0;

        void Begin(string title, Sprite icon, Color ink)
        {
            row = style.Panel(page, title, 930, y, 640, 100, RewardLeather);
            Socket(row, 24, 28, 54, icon, ink);
            var fade = row.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = counting ? 0 : 1;
            spoilRows.Add(fade);
            cursor = padding;
            AddLine(title, 25, Gold);
        }

        TMP_Text AddLine(string text, float size, Color ink, float lineWidth = width)
        {
            var label = style.Label(row, text, left, cursor, lineWidth, 32, size, ink);
            label.fontSize = size;
            label.enableAutoSizing = false;
            float height = Mathf.Ceil(label.GetPreferredValues(text, lineWidth, Mathf.Infinity).y) + 4;
            label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            cursor += height + 4;
            return label;
        }

        void End()
        {
            float height = Mathf.Max(100, cursor - 4 + padding);
            row.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            y += height + 8;
        }

        if (gain > 0)
        {
            Begin($"+{gain} {reward.domain}", DomainGlyph(reward.domain), RewardInk(reward.domain));
            foreach (string change in PointChanges(reward.domain, reward.pointsBefore, reward.pointsAfter))
                AddLine(change, 21, Parchment);
            if (cards.Length > 0)
                AddLine($"{reward.domain} skills can now appear on your cards: {cards}", 20, Parchment);
            End();
        }

        if (reward.bonusCrossed != null)
        {
            var bonus = reward.bonusCrossed;
            Begin("Unlocked · " + bonus.name, Sprite(Art.Unlock), Gold);
            AddLine(GMMapWords.BonusLine(bonus), 21, Parchment);
            AddLine("It lasts for the rest of this march.", 20, Parchment);
            if (missing != null) AddLine(missing, 20, Parchment);
            End();
        }

        int sigilAction = -1;
        if (hasSigil)
        {
            string name = Battle.SigilName(reward.sigil);
            Begin(choosing ? "CHOOSE YOUR SIGIL" : $"Sigil taken · {name}", style.Dressing[Piece.Sigil], Gold);
            string earned = Battle.SigilLine(reward.sigil);
            var line = AddLine(earned, 21, Parchment);
            if (choosing)
            {
                string current = GM.I.campaign.carried;
                string kept = Battle.SigilLine(current);
                float height = Mathf.Max(line.rectTransform.rect.height,
                    Mathf.Ceil(line.GetPreferredValues(kept, width, Mathf.Infinity).y) + 4);
                cursor += height - line.rectTransform.rect.height + 6;
                line.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
                sigilAction = Choice("Take " + name, row, sideInset, cursor, 260, 48, 19, 0, () => Resolve(true));
                int keep = Choice("Keep " + Battle.SigilName(current), row, 328, cursor, 260, 48, 19, 0, () => Resolve(false));
                onFocus = index => line.text = index == keep ? kept : earned;
                cursor += 52;
            }
            End();
        }

        if (hasRune)
        {
            var visibleRune = rune ?? RuneBook.Find(reward.territory.RuneId);
            string title = visibleRune != null ? "Rune taken · " + visibleRune.Name : "Rune taken";
            if (reward.runeAlreadyOwned && visibleRune != null) title = visibleRune.Name;
            Begin(title, RuneIcon(style, visibleRune), RewardInk(visibleRune?.Domain ?? reward.domain));
            string copy = reward.runeAlreadyOwned ? reward.kind == MarchSpoils.Kind.Lord
                ? "You already own his rune." : "You already own this rune." : visibleRune?.Line;
            float actionY = cursor;
            if (!string.IsNullOrEmpty(copy)) AddLine(copy, 20, Parchment, runePending ? 264 : width);
            if (runePending)
            {
                Choice("Choose a socket", row, 376, actionY, 212, 44, 21, 1, ShowRune);
                cursor = Mathf.Max(cursor, actionY + 48);
            }
            End();
        }
        else if (reward.kind == MarchSpoils.Kind.Elite && string.IsNullOrEmpty(reward.territory.RuneId))
        {
            Begin($"You own both {reward.domain} runes", DomainGlyph(reward.domain), RewardInk(reward.domain));
            End();
        }

        end = y;
        return sigilAction;

        void Resolve(bool swap)
        {
            reward.resolveSigil(swap);
            reward.sigilChoiceNeeded = false;
            ShowDomain();
        }
    }

    static Sprite DomainGlyph(Domain domain) => Sprite(domain switch
    {
        Domain.Frost => Art.Frost,
        Domain.Hex => Art.Hex,
        Domain.Blood => Art.Blood,
        _ => Art.Bone
    });

    static Color RewardInk(Domain domain) => domain == Domain.Blood ? new Color32(220, 159, 106, 255) : DomainInk(domain);

    static IEnumerable<string> PointChanges(Domain domain, int before, int after)
    {
        string[] captions = domain switch
        {
            Domain.Frost => new[] { "Area", "Slow strength" },
            Domain.Hex => new[] { "Critical hit chance", "Damage to Cursed foes" },
            Domain.Blood => new[] { "Life stolen", "Attack speed" },
            Domain.Bone => new[] { "Projectile damage" },
            _ => Array.Empty<string>()
        };
        // Stats.Describe owns the per-point percentages. Counts cross thresholds on the total.
        var gains = Regex.Matches(Stats.Describe(domain, after - before), @"\d+%");
        for (int i = 0; i < Mathf.Min(captions.Length, gains.Count); i++)
            if (gains[i].Value != "0%")
                yield return captions[i] + " " + Ink("+" + gains[i].Value, Gold);

        int extra = after / Stats.ProjectileInterval - before / Stats.ProjectileInterval;
        if (domain == Domain.Bone && extra > 0)
            yield return "Extra projectiles " + Ink("+" + extra, Gold);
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
