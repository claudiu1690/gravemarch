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
    void ClassicRule(RectTransform parent, float x, float y, float width) => w.Style.Rule(parent, x, y, width);

    Image SealArt(RectTransform slot, Color rim)
    {
        GMMenuStyle.Layer(slot, w.Style.Art.recess, GMMenuStyle.Recess);
        return GMMenuStyle.Layer(slot, w.Style.Art.socket, rim);
    }

    void ClassicTag(ProvinceView p)
    {
        const float barHeight = 50, iconSize = 26;
        bool army = SpecialArmy(p);
        var rewards = p.held ? Array.Empty<Domain>() : GMMapWords.Pays(p).ToArray();
        bool loot = GMMapWords.RuneRewards(p).Any();
        bool danger = !p.held && p.danger > 0;
        bool lord = !p.held && p.kind == "Lord";
        bool full = (danger ? 1 : 0) + (loot ? 1 : 0) + (lord ? 1 : 0) + rewards.Length >= 2;
        bool attack = p.attackable && !p.held;
        var root = w.Box(tags, p.name, 0, 0, 300, barHeight);
        root.gameObject.AddComponent<GMProvinceTag>();
        var caption = w.Style.Label(root, GMMapWords.TagName(p), 56, 0, 240, barHeight, 24,
            p.held || p.attackable ? Paper : Dim);
        float captionWidth = Mathf.Ceil(caption.GetPreferredValues().x) + 10;
        float width = Mathf.Max(155, 56 + captionWidth + (attack ? 36 : 0) + 24);
        if (full) width = Mathf.Max(width, 36 + (danger ? 98 : 0) + 70 * rewards.Length + (loot ? 40 : 0) + (lord ? 38 : 0));
        float height = full ? 88 : barHeight;
        root.sizeDelta = new Vector2(width, height);
        caption.rectTransform.sizeDelta = new Vector2(captionWidth, barHeight);
        var plate = GMMenuStyle.Layer(root, w.Style.Art.plateBack, GMMenuStyle.Iron, true, GMMenuStyle.BarTrimScale);
        w.Style.Neutralize(plate);
        plate.transform.SetAsFirstSibling();
        var wash = w.Style.SelectionWash(root, out _, .12f, withBloom: false);
        wash.transform.SetSiblingIndex(1);
        wash.enabled = false;
        w.Style.Neutralize(w.Style.Edge(root, GMMenuStyle.IronTrim));
        Bind(root, "tag/" + p.id, () => GMMapWords.Tag(p), 1, () => SelectProvince(p), province: p.id);

        var kind = w.Box(root, "Kind", 16, 6, 34, 38);
        w.Style.DressedIcon(kind, KindIcon(p), 4, 6, iconSize, GMMapWords.Ranked(p) ? GMMapWords.Red : Bronze);
        Bind(kind, "kind/" + p.id, () => p.kind == "Lord" ? GMMapWords.Lord(p) : GMMapWords.Key(GMMapWords.Kind(p)), 1, province: p.id);
        if (attack)
        {
            var mark = w.Box(root, "Attack mark", 56 + captionWidth, 6, 34, 38);
            w.Style.Dress(mark, Piece.Attack, 4, 6, iconSize, iconSize, Bronze);
            Bind(mark, "army-mark/" + p.id, () => army ? ArmyTip(p) : new("Open to attack", GMMapWords.BattleLine(p)),
                1, () => SelectProvince(p), province: p.id);
        }

        float factX = 22;
        if (full && danger)
        {
            var pips = w.Box(root, "Danger", factX, 50, 84, 28);
            for (int i = 0; i < 5; i++)
                w.Style.Dress(pips, Piece.Pip, i * 17, 7, 14, 14, i < p.danger ? GMMenuStyle.Gold : Hollow);
            Bind(pips, "tag-danger/" + p.id, () => GMMapWords.Danger(p), 1, province: p.id);
            factX += 98;
        }
        if (full && loot)
        {
            var reward = w.Box(root, "Rune loot", factX, 50, 26, 28);
            var rune = p.lootEnd == "lord" && !p.lootChest;
            var sprite = rune ? RuneTabArt.Load().Stone(System.Array.IndexOf(GMMenuStyle.Domains, p.domain)) :
                GMMapArt.Current.Sprite(GMMapArt.Mark + "Treasure_01_Clean");
            w.Style.DressedIcon(reward, sprite, 0, 1, 26, rune ? GMMenuStyle.DomainInk(p.domain) : Bronze);
            Bind(reward, "loot/" + p.id, () => GMMapWords.RuneRewardTip(p), 1, province: p.id);
            factX += 40;
        }
        if (full)
            foreach (var d in rewards)
            {
                var chip = w.Box(root, d + " reward", factX, 42, 64, 46);
                var ink = GMMenuStyle.DomainInk(d);
                w.Style.DressedIcon(chip, GMMapWords.DomainIcon(d), 0, 12, 22, ink);
                w.Style.Label(chip, "+" + GMMapWords.Gain(p, d), 25, 0, 39, 46, 24, ink);
                Bind(chip, $"chip/{p.id}/{d}", () => GMMapWords.Reward(p, d), 1, domain: d, province: p.id);
                factX += 70;
            }
        if (full && lord)
        {
            var mark = w.Box(root, "Lord", factX, 50, 24, 28);
            w.Style.Dress(mark, Piece.Helmet, 0, 2, 24, 24, GMMenuStyle.Brass);
            Bind(mark, "lord/" + p.id, () => GMMapWords.Lord(p), 1, province: p.id);
        }

        var view = new TagView { province = p, root = root, plate = plate, armyMark = army, wash = wash };
        view.ring = w.Style.Edge(root, GMMenuStyle.Gold).rectTransform;
        view.markerRoot = w.Box(groundMarks, p.name, 0, 0, width, height);
        var ground = w.Box(view.markerRoot, "Province ring", (width - 66) / 2, height + 2, 66, 23);
        view.landRing = w.Image(ground, Library.Icon("rules.rim"), Paper);
        view.rowRing = w.Arc(GMDomainLedger.Rect(view.landRing.transform, "Hovered province"), 0, 360, 2, GMMenuStyle.Gold);
        view.amount = w.Panel(root, "Paying amount", width - 75, -57, 75, 52, true);
        view.amount.GetComponent<Image>().raycastTarget = false;
        view.value = w.Style.Label(view.amount, "", 16, 0, 43, 52, 24, center: true);

        int losses = GMMapWords.Skulls(p);
        if (losses > 0) view.tokens = w.Box(root, "Loss tokens", width, height + 8, 0, 0);
        for (int i = 0; i < losses; i++)
        {
            var token = w.Box(view.tokens, "Loss skull", -(i + 1) * 45, 0, 45, 45);
            view.newestSkull = token;
            w.Style.Socket(token, 0, 0, 45, Library.Icon("dead"), GMMenuStyle.IronTrim, Bronze);
            Bind(token, $"skull/{p.id}/{i}", () => GMMapWords.Skull(p), 1, province: p.id);
        }
        tagViews.Add(view);
    }

    readonly List<Rect> occupiedTagRects = new();

    void PlaceClassicTags()
    {
        occupiedTagRects.Clear();
        foreach (var view in tagViews.OrderByDescending(v => v.province.id == GameState.SelectedProvinceId))
        {
            if (!view.projected) continue;
            var tag = view.root;
            Vector2 size = tag.rect.size * tag.localScale.x;
            Vector2 origin = tag.anchoredPosition - Vector2.up * size.y;
            var bounds = new Rect(origin, size);
            const float edge = 16, gap = 8;
            float left = edge, right = 1920 - edge - size.x, bottom = -1080 + edge, top = -edge - size.y;
            bounds.position = new Vector2(Mathf.Clamp(origin.x, left, right), Mathf.Clamp(origin.y, bottom, top));
            if (Blocked(bounds))
            {
                var xs = new List<float> { bounds.x, left, right };
                var ys = new List<float> { bounds.y, bottom, top };
                foreach (var other in occupiedTagRects)
                {
                    xs.Add(other.xMin - size.x - gap);
                    xs.Add(other.xMax + gap);
                    ys.Add(other.yMin - size.y - gap);
                    ys.Add(other.yMax + gap);
                }
                float closest = float.PositiveInfinity;
                foreach (float x in xs)
                    foreach (float y in ys)
                    {
                        if (x < left || x > right || y < bottom || y > top) continue;
                        var candidate = new Rect(x, y, size.x, size.y);
                        float distance = (candidate.position - origin).sqrMagnitude;
                        if (distance >= closest || Blocked(candidate)) continue;
                        bounds = candidate;
                        closest = distance;
                    }
            }
            tag.anchoredPosition = new Vector2(bounds.x, bounds.yMax);
            occupiedTagRects.Add(new Rect(bounds.x, bounds.y - gap, bounds.width, bounds.height + 2 * gap));
        }

        bool Blocked(Rect rect)
        {
            foreach (var other in occupiedTagRects)
                if (rect.Overlaps(other)) return true;
            return false;
        }
    }

    // Place badges after projection so the drawer never moves a province. All
    // bounds here use the tag layer's coordinates, including selected-tag scale.
    void PlacePayingAmounts()
    {
        occupiedTagRects.Clear();
        foreach (var view in tagViews)
        {
            var tag = view.root;
            if (!view.projected) continue;
            Vector2 size = tag.rect.size * tag.localScale.x;
            occupiedTagRects.Add(new Rect(tag.anchoredPosition - Vector2.up * size.y, size));
            if (!view.tokens) continue;
            for (int i = 0; i < view.tokens.childCount; ++i)
            {
                var token = (RectTransform)view.tokens.GetChild(i);
                Vector2 min = tags.InverseTransformPoint(token.TransformPoint(token.rect.min));
                Vector2 max = tags.InverseTransformPoint(token.TransformPoint(token.rect.max));
                occupiedTagRects.Add(Rect.MinMaxRect(min.x - tags.rect.xMin, min.y - tags.rect.yMax,
                    max.x - tags.rect.xMin, max.y - tags.rect.yMax));
            }
        }
        foreach (var view in tagViews)
        {
            if (!view.projected || !view.amount.gameObject.activeSelf) continue;
            var tag = view.root;
            float scale = tag.localScale.x;
            float width = tag.rect.width * scale;
            Vector2 top = tag.anchoredPosition;
            Vector2 size = view.amount.rect.size * scale;
            const float gap = 6;
            var badge = new Rect(top + new Vector2(width + gap, -size.y), size);
            bool placed = AlongEdge(top.y + gap) || !Blocker(badge, out _) ||
                AlongEdge(top.y - tag.rect.height * scale - size.y - gap);
            if (!placed)
            {
                // Keep clearing neighbouring plates if an unusually dense rank fills both edges.
                badge.position = top + new Vector2(width - size.x, gap);
                while (Blocker(badge, out var blocker)) badge.y = blocker.yMax + gap;
            }
            occupiedTagRects.Add(badge);
            view.amount.anchoredPosition = (new Vector2(badge.xMin, badge.yMax) - top) / scale;

            bool AlongEdge(float y)
            {
                var candidate = new Rect(top.x + width - size.x, y, size.x, size.y);
                while (candidate.xMax >= top.x)
                {
                    if (!Blocker(candidate, out var blocker)) { badge = candidate; return true; }
                    candidate.x = blocker.xMin - gap - size.x;
                }
                return false;
            }
        }
        bool Blocker(Rect rect, out Rect blocker)
        {
            foreach (var other in occupiedTagRects)
                if (rect.Overlaps(other)) { blocker = other; return true; }
            blocker = default;
            return false;
        }
    }

    // Map panels and tooltip candidates use design units measured from the surface's top left.
    internal Rect MapRect(RectTransform rect)
    {
        Vector2 lo = surface.InverseTransformPoint(rect.TransformPoint(rect.rect.min));
        Vector2 hi = surface.InverseTransformPoint(rect.TransformPoint(rect.rect.max));
        return Rect.MinMaxRect(lo.x - surface.rect.xMin, surface.rect.yMax - hi.y,
            hi.x - surface.rect.xMin, surface.rect.yMax - lo.y);
    }

    internal static readonly string[] ClassicPanelNames = { "Domain drawer", "Province card", "Map key" };
    readonly List<Rect> openPanelRects = new();
    float tagTipLeft, tagTipRight;

    void CacheClassicPanels()
    {
        openPanelRects.Clear();
        tagTipLeft = 16;
        tagTipRight = surface.rect.width;
        foreach (Transform child in layout)
        {
            if (!(child is RectTransform panel) || panel.rect.width <= 0 || panel.rect.height <= 0) continue;
            var rect = MapRect(panel);
            openPanelRects.Add(rect);
            foreach (var mark in panel.GetComponentsInChildren<GMMenuOrnamentMark>())
            {
                if (mark.Kind is not (GMMenuOrnament.Corner or GMMenuOrnament.Top)) continue;
                var art = MapRect((RectTransform)mark.transform);
                const float pad = GMMenuStyle.TextPadding;
                openPanelRects.Add(Rect.MinMaxRect(art.xMin - pad, art.yMin - pad, art.xMax + pad, art.yMax + pad));
            }
            if (panel.name == "Province card") tagTipRight = rect.xMin;
        }
    }

    void UpdateClassicTagBounds()
    {
        foreach (var view in tagViews)
        {
            view.parts.Clear();
            if (!view.projected) continue;
            // Read the parts even when the root was hidden last frame, so a closing or
            // moving panel restores the tag without briefly enabling its hit targets.
            view.parts.Add(MapRect(view.root)); // Sized to the rebuilt native plate in ClassicTag.
            if (view.amount.gameObject.activeSelf) view.parts.Add(MapRect(view.amount));
            if (view.tokens)
                for (int i = 0; i < view.tokens.childCount; ++i)
                    view.parts.Add(MapRect((RectTransform)view.tokens.GetChild(i)));
            view.behindPanel = false;
            foreach (var panel in openPanelRects)
                if (view.Overlaps(panel)) { view.behindPanel = true; break; }
        }
    }

    void SetClassicTagVisibility(Rect? tip)
    {
        foreach (var view in tagViews)
        {
            bool visible = view.projected && !view.behindPanel && !(tip.HasValue && view.Overlaps(tip.Value));
            if (view.root.gameObject.activeSelf != visible) view.root.gameObject.SetActive(visible);
        }
    }

    Rect ClassicTipRect(GMMapHit hit, Vector2 size)
    {
        Rect target = MapRect((RectTransform)hit.transform);
        if (hit.group == 1)
            foreach (var view in tagViews)
                if (view.province.id == hit.province)
                {
                    // A tip for a chip or skull must also leave its own province visible.
                    foreach (var part in view.parts)
                        target = Rect.MinMaxRect(Mathf.Min(target.xMin, part.xMin), Mathf.Min(target.yMin, part.yMin),
                            Mathf.Max(target.xMax, part.xMax), Mathf.Max(target.yMax, part.yMax));
                    break;
                }

        const float gap = 16, inset = 16;
        float minX = inset, maxX = surface.rect.width - size.x - inset;
        if (hit.group == 1 && size.x + 2 * gap <= tagTipRight - tagTipLeft)
        {
            minX = tagTipLeft + gap;
            maxX = tagTipRight - size.x - gap;
        }
        float right = target.xMax + gap, left = target.xMin - size.x - gap;
        float below = target.yMax + gap, above = target.yMin - size.y - gap;
        Rect best = default;
        var bestScore = (coversTarget: true, panels: int.MaxValue, tags: int.MaxValue);
        Try(right, target.yMin);
        Try(left, target.yMin);
        Try(target.center.x - size.x / 2, below);
        Try(target.center.x - size.x / 2, above);
        Try(right, target.yMax - size.y);
        Try(left, target.yMax - size.y);
        Try(target.xMin, below);
        Try(target.xMin, above);
        Try(target.xMax - size.x, below);
        Try(target.xMax - size.x, above);
        foreach (var panel in openPanelRects)
        {
            Try(panel.xMin - size.x - gap, target.yMin);
            Try(panel.xMax + gap, target.yMin);
        }
        if (bestScore.tags > 0)
        {
            // On a dense rank, sliding past a blocking plate can keep every label visible.
            var crowded = best;
            foreach (var view in tagViews)
            {
                if (view.behindPanel) continue;
                foreach (var part in view.parts)
                {
                    if (!part.Overlaps(crowded)) continue;
                    Try(crowded.x, part.yMax + gap);
                    Try(crowded.x, part.yMin - size.y - gap);
                    Try(part.xMax + gap, crowded.y);
                    Try(part.xMin - size.x - gap, crowded.y);
                }
            }
        }
        return best;

        void Try(float x, float y)
        {
            if (bestScore == (false, 0, 0)) return;
            var candidate = new Rect(Mathf.Clamp(x, minX, maxX),
                Mathf.Clamp(y, inset, surface.rect.height - size.y - inset), size.x, size.y);
            int coveredTags = 0, coveredPanels = 0;
            foreach (var view in tagViews)
                if (view.projected && !view.behindPanel && view.Overlaps(candidate)) ++coveredTags;
            foreach (var panel in openPanelRects)
                if (panel.Overlaps(candidate)) ++coveredPanels;
            var score = (candidate.Overlaps(target), coveredPanels, coveredTags);
            if (score.CompareTo(bestScore) >= 0) return;
            bestScore = score;
            best = candidate;
        }
    }

    void ClassicHero()
    {
        const float width = 400, height = 124;
        var hero = w.Box(layout, "Hero summary", 32, 30, width, height);
        w.Style.DressedFrame(hero, window: false);
        GMMenuStyle.Hit(hero);
        w.Style.FrameOrnaments(hero, 56, 32, 30, 0, 926, foot: false);
        w.Style.InsetCrest(hero, 13, 14, 96);
        string name = GM.I?.campaign?.look?.name ?? GameState.HeroDraft?.name;
        var sigil = GameState.Sigils?.Find(s => s != null && s.id == GameState.CarriedSigilId);
        float contentWidth = sigil != null ? 211 : 254;
        var namePlate = w.Style.Title(hero, string.IsNullOrWhiteSpace(name) ? "MARSHAL" : name.ToUpperInvariant(),
            125, 0, contentWidth, 57, 28);
        var title = namePlate.GetComponentInChildren<TMP_Text>();
        title.enableAutoSizing = true;
        title.textWrappingMode = TextWrappingModes.NoWrap;
        w.Style.Dress(hero, Piece.Star, 128, 52, 24, 24, Bronze);
        var level = w.Style.Label(hero, "Level " + GameState.Level, 162, 47, contentWidth - 37, 34, 24);
        Bind(level.rectTransform, "level", GMMapWords.Level, 3);
        w.Style.Dress(hero, Piece.Flag, 128, 86, 24, 24, GMMenuStyle.Gold);
        var held = w.Style.Label(hero, $"Provinces {GameState.MapProvincesHeld} / {GameState.MapProvincesTotal}",
            162, 81, contentWidth - 37, 34, 24);
        Bind(held.rectTransform, "held", () => new("Provinces",
            $"You hold {GameState.MapProvincesHeld} of {GameState.MapProvincesTotal} provinces, including Home."), 3);
        var bar = w.Box(hero, "Province progress", 128, 107, contentWidth - 3, 11);
        GMMenuStyle.Layer(bar, null, GMMenuStyle.Track);
        int total = Mathf.Max(1, GameState.MapProvincesTotal);
        float fill = bar.rect.width * Mathf.Clamp01((float)GameState.MapProvincesHeld / total);
        GMMenuStyle.Picture(bar, null, 0, 0, fill, 11, GMMenuStyle.Gold);
        for (int i = 1; i < total; i++)
            GMMenuStyle.Picture(bar, null, bar.rect.width * i / total - .5f, 0, 1, 11, GMMenuStyle.InsetIron);
        if (sigil != null)
            w.Style.DressedWell(hero, sigil.icon, 342, 43, 44, GMMenuStyle.Bronze);
    }
}
