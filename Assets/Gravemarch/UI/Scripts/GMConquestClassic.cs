using System;
using System.Collections.Generic;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMapWidgets;

public sealed partial class GMConquestUI
{
    // All layout measurements here are at 1080p. Native prefab subtrees keep their
    // 2160p typography, materials and layout groups under one half-scale transform.
    static void NativePosition(RectTransform rect, float x, float y, float width, float height, float scale = .5f)
    {
        GMBuildSheet.TL(rect, x, y, width / scale, height / scale);
        rect.localScale = Vector3.one * scale;
    }

    GMMapHit Face(RectTransform rect, string id, Func<MapTip> tip, int group,
        Action action = null, Domain? domain = null, string province = null)
    {
        var face = GMDomainLedger.Rect(rect, "Inspect");
        if (rect.GetComponent<LayoutGroup>()) face.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        return Bind(face, id, tip, group, action, domain, province);
    }

    void ClassicRule(RectTransform parent, float x, float y, float width)
    {
        var source = screen.pointsColumn.transform.Find("SPR_Rule").GetComponent<Image>();
        var rule = Instantiate(source, parent, false);
        NativePosition(rule.rectTransform, x, y, width, 3);
        rule.raycastTarget = false;
    }

    Image SealArt(RectTransform slot, Color rim)
    {
        var template = screen.sigilBlock.transform.Find("Icon_Frame");
        Instantiate(template.Find("SPR_Background").GetComponent<Image>(), slot, false).raycastTarget = false;
        var frame = Instantiate(template.Find("SPR_Frame").GetComponent<Image>(), slot, false);
        frame.color = rim; frame.raycastTarget = false;
        return frame;
    }

    void ClassicTag(ProvinceView p)
    {
        var root = w.Box(tags, p.name, 0, 0, 1, 1);
        var tag = Instantiate(screen.tags[0], root, false);
        tag.gameObject.SetActive(true);
        tag.Set(p, false, inlineSkulls: false);
        tag.button.enabled = false;
        tag.kindIcon.sprite = KindIcon(p);
        if (p.kind == "Lord") tag.kindIcon.color = GMMapWords.Red;
        tag.nameLabel.textWrappingMode = TextWrappingModes.NoWrap;
        tag.nameLabel.enableAutoSizing = false;
        var nameSize = tag.nameLabel.GetPreferredValues(p.name);
        var nameSlot = tag.nameLabel.gameObject.AddComponent<LayoutElement>();
        nameSlot.minWidth = Mathf.Ceil(nameSize.x) + 2;
        nameSlot.minHeight = Mathf.Ceil(nameSize.y) + 2;
        var native = (RectTransform)tag.transform;
        native.pivot = native.anchorMin = native.anchorMax = new Vector2(0, 1);
        native.anchoredPosition = Vector2.zero;
        native.localScale = Vector3.one * .5f;
        bool armyMark = SpecialArmy(p);
        if (armyMark)
        {
            // Share the name line. The chips below already set the width of most tags.
            var name = tag.nameLabel.rectTransform;
            var line = GMDomainLedger.Rect(name.parent, "Province and army");
            line.SetSiblingIndex(name.GetSiblingIndex());
            var group = line.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.childAlignment = TextAnchor.MiddleLeft;
            group.childForceExpandWidth = group.childForceExpandHeight = false;
            group.spacing = 6;
            name.SetParent(line, false);
            var mark = Instantiate(tag.kindIcon, line, false);
            mark.name = "Army mark";
            mark.sprite = GMMapArt.Current.Sprite(GMMapArt.Swords);
            mark.preserveAspect = true;
            mark.color = GMProvinceTag.InkColor(p);
            var slot = mark.GetComponent<LayoutElement>();
            slot.minWidth = slot.preferredWidth = slot.minHeight = slot.preferredHeight = 42;
            Bind(mark.rectTransform, "army-mark/" + p.id, () => ArmyTip(p), 1, province: p.id);
        }
        var face = Face(native, "tag/" + p.id, () => GMMapWords.Tag(p), 1, () => SelectProvince(p), province: p.id);
        face.transform.SetAsFirstSibling(); // chips and kind own their smaller targets
        Bind(tag.kindIcon.rectTransform, "kind/" + p.id,
            () => p.kind == "Lord" ? GMMapWords.Lord(p) : GMMapWords.Key(GMMapWords.Kind(p)), 1, province: p.id);
        if (!p.held)
        {
            Chip(tag.chipA, tag.chipAIcon, p.pointsA, p.amountA);
            Chip(tag.chipB, tag.chipBIcon, p.pointsB, p.amountB);
            if (tag.lootChip.activeSelf) Bind((RectTransform)tag.lootChip.transform, "loot/" + p.id,
                () => new("Loot", string.Join("\n", GMGear.Loot(p))), 1, province: p.id);
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(native);
        root.sizeDelta = native.rect.size * .5f;
        float width = root.sizeDelta.x, height = root.sizeDelta.y;
        tag.selectedRing.enabled = true;
        var view = new TagView { province = p, root = root, plate = tag.plate, ring = tag.selectedRing.rectTransform, armyMark = armyMark };
        view.markerRoot = w.Box(groundMarks, p.name, 0, 0, width, height);
        view.ring.SetParent(GMMapWidgets.NativeArt(view.markerRoot), false);
        var ground = w.Box(view.markerRoot, "Province ring", (width - 66) / 2, height + 2, 66, 23);
        view.landRing = w.Image(ground, Library.Icon("rules.rim"), Paper);
        view.rowRing = Instantiate(tag.selectedRing, view.landRing.transform, false);
        view.rowRing.enabled = true;
        view.rowRing.rectTransform.offsetMin = new Vector2(-9, -6);
        view.rowRing.rectTransform.offsetMax = new Vector2(9, 6);
        view.amount = w.Panel(root, "Paying amount", width - 53, -33, 53, 27, true);
        view.amount.GetComponent<Image>().raycastTarget = false;
        view.value = w.Text(view.amount, "", 0, 0, 53, 27, 21, Paper, true, TextAlignmentOptions.Center);

        if (p.attackable)
        {
            const float step = 9;
            var danger = w.Box(root, "Danger", (width - step * 5) / 2, height - 3, step * 5, 10);
            view.danger = danger;
            for (int i = 0; i < 5; i++)
                w.Icon(danger, screen.dangerPips[i].sprite, step * i, 0, 10, i < p.danger ? GMMapWords.Ember : Hollow);
            Bind(danger, "tag-danger/" + p.id, () => GMMapWords.Danger(p), 1, province: p.id);
        }
        int losses = GMMapWords.Skulls(p);
        if (losses > 0) view.tokens = w.Box(root, "Loss tokens", width, height + 8, 0, 0);
        for (int i = 0; i < losses; i++)
        {
            var token = w.Box(view.tokens, "Loss skull", -(i + 1) * 45, 0, 45, 45);
            view.newestSkull = token;
            w.Icon(token, Library.Icon("rules.socket"), 0, 0, 45, new Color32(39, 22, 18, 255));
            w.Icon(token, Library.Icon("rules.rim"), 0, 0, 45, GMMapWords.Red);
            w.Icon(token, Library.Icon("dead"), 3, 3, 39, GMMapWords.Red);
            Bind(token, $"skull/{p.id}/{i}", () => GMMapWords.Skull(p), 1, province: p.id);
        }
        tagViews.Add(view);

        void Chip(GameObject chip, Image icon, Domain d, int amount)
        {
            if (amount <= 0) return;
            icon.sprite = GMMapWords.DomainIcon(d);
            Bind((RectTransform)chip.transform, $"chip/{p.id}/{d}", () => GMMapWords.Reward(p, d), 1, domain: d, province: p.id);
        }
    }

    readonly List<Rect> occupiedTagRects = new();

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
        tagTipLeft = MapRect((RectTransform)hits["armoury"].transform).xMax;
        tagTipRight = surface.rect.width;
        foreach (string name in ClassicPanelNames)
        {
            if (!(layout.Find(name) is RectTransform panel)) continue;
            var rect = MapRect(panel);
            openPanelRects.Add(rect);
            if (name == "Province card") tagTipRight = rect.xMin;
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
            if (view.danger) view.parts.Add(MapRect(view.danger));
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

        const float gap = 12, inset = 8;
        float minX = inset, maxX = surface.rect.width - size.x - inset;
        if (hit.group == 1 && size.x + 2 * gap <= tagTipRight - tagTipLeft)
        {
            minX = tagTipLeft + gap;
            maxX = tagTipRight - size.x - gap;
        }
        float right = target.xMax + gap, left = target.xMin - size.x - gap;
        float below = target.yMax + gap, above = target.yMin - size.y - gap;
        Rect best = default;
        var bestScore = (coversTarget: true, tags: int.MaxValue, panels: int.MaxValue);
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
            var score = (candidate.Overlaps(target), coveredTags, coveredPanels);
            if (score.CompareTo(bestScore) >= 0) return;
            bestScore = score;
            best = candidate;
        }
    }

    void ClassicHero()
    {
        var hero = Instantiate((RectTransform)screen.heroName.transform.parent, layout, false);
        NativePosition(hero, 24, 18, 280, 75);
        hero.gameObject.SetActive(true);
        var name = hero.Find(screen.heroName.name).GetComponent<TMP_Text>();
        string heroName = GM.I?.campaign?.look?.name ?? GameState.HeroDraft?.name;
        name.text = string.IsNullOrWhiteSpace(heroName) ? "Marshal" : heroName;
        name.enableAutoSizing = false;
        name.textWrappingMode = TextWrappingModes.NoWrap;
        float nameWidth = Mathf.Max(390, Mathf.Ceil(name.GetPreferredValues(name.text).x) + 4);
        name.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, nameWidth);
        hero.sizeDelta = new Vector2(170 + nameWidth, 150);
        var level = hero.Find(screen.heroLevel.name).GetComponent<TMP_Text>();
        level.text = "Level " + GameState.Level;
        Bind(level.rectTransform, "level", GMMapWords.Level, 3);
        var held = Instantiate((RectTransform)screen.heldLabel.transform.parent, layout, false);
        NativePosition(held, 24, 97, 280, 48);
        held.gameObject.SetActive(true);
        held.Find(screen.heldLabel.name).GetComponent<TMP_Text>().text = $"{GameState.MapProvincesHeld} / {GameState.MapProvincesTotal}";
        Bind(held, "held", () => new("Provinces", $"You hold {GameState.MapProvincesHeld} of {GameState.MapProvincesTotal} provinces, including Home."), 3);
    }
}
