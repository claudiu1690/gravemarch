using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static GMMenuDressingArt;

public partial class GMCard
{
    internal const float IronWidth = 540;
    GMMenuStyle ironStyle;
    Image ironRing, ironFocus, ironWash, kindLeft, kindRight;
    RectTransform ironStats, ironDomain, ironRule;
    GMMenuButton ironChoose;
    bool ironHovered, ironFocused, ironActive;
    internal bool IronHovered => ironHovered;
    internal bool IronFocused => ironFocused;
    internal RectTransform IronRect => (RectTransform)transform;
    internal float IronContentHeight { get; private set; }

    internal static GMCard CreateIron(RectTransform window, GMMenuStyle style, GMCard template)
    {
        const float width = IronWidth;
        var rect = GMMenuStyle.Node(window, "Choice card", 0, 0, width, 420);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
        var card = rect.gameObject.AddComponent<GMCard>();
        card.ironStyle = style;
        card.group = rect.gameObject.AddComponent<CanvasGroup>();
        GMMenuStyle.Hit(rect);
        card.body = style.Surface(rect);
        style.Neutralize(card.body);
        rect.gameObject.AddComponent<GMMenuDressingWindow>();
        style.PanelCap(rect);
        card.ironWash = style.InkWash(rect, GMMenuStyle.Ember, .14f);
        var wash = card.ironWash.rectTransform;
        wash.anchorMin = new Vector2(0, 0);
        wash.anchorMax = new Vector2(1, 1f / 3);
        wash.offsetMin = Vector2.one * GMMenuStyle.PanelRail;
        wash.offsetMax = new Vector2(-GMMenuStyle.PanelRail, 0);
        card.ironFocus = style.Edge(rect, GMMenuStyle.Gold, GMMenuStyle.PanelTrimScale);
        style.Neutralize(card.ironFocus);
        GMMenuStyle.Picture(rect, style.Art.recess, 218, 26, 104, 104, GMMenuStyle.Recess);
        card.iconGlow = style.Dress(rect, Piece.Glow, 160, -32, 220, 220,
            GMMenuStyle.WithAlpha(GMMenuStyle.Ember, .16f), finish: Finish.Additive);
        card.icon = style.DressedIcon(rect, null, 239, 47, 62, Color.white);
        card.ironRing = GMMenuStyle.Picture(rect, style.Art.socket, 218, 26, 104, 104, GMMenuStyle.IronTrim);
        card.kindLabel = style.Label(rect, "", 36, 138, 468, 36, 24, GMMenuStyle.Bronze, center: true);
        card.kindLeft = style.Dress(rect, Piece.Pip, 0, 150, 12, 12, GMMenuStyle.Gold);
        card.kindRight = style.Dress(rect, Piece.Pip, 0, 150, 12, 12, GMMenuStyle.Gold);
        card.titleLabel = style.Label(rect, "", 36, 174, 468, 44, 34, center: true);
        card.subtitleLabel = style.Label(rect, "", 36, 0, 468, 40, 27, GMMenuStyle.Muted, center: true);
        card.effectLabel = style.Label(rect, "", 40, 0, 460, 40, center: true);
        card.ironRule = GMMenuStyle.Node(rect, "Card summary rule", 0, 0, width, 42);
        style.BrassRule(card.ironRule, width / 2, 21, width - 80, 24);
        card.ironStats = style.Panel(rect, "Card stats", 36, 0, 468, 80);
        card.ironDomain = GMMenuStyle.Node(rect, "Domain", 92, 0, 356, 58);
        style.Bar(card.ironDomain, GMMenuStyle.IronTrim);
        card.domainIcon = style.DressedIcon(card.ironDomain, null, 26, 16, 26, Color.white);
        card.footerLabel = style.Label(card.ironDomain, "", 68, 0, 262, 58, 24, center: true);
        card.ironChoose = style.Button(rect, "CHOOSE", 124, 0, 292, card.Choose, icon: Piece.Hand);
        card.button = card.ironChoose;
        card.neutralIcon = template.neutralIcon;
        card.iconBlood = template.iconBlood;
        card.iconDue = template.iconDue;
        card.iconWalk = template.iconWalk;
        card.iconGuard = template.iconGuard;
        card.iconSleep = template.iconSleep;
        GMMenuStyle.Hook(rect, EventTriggerType.PointerEnter, _ => { card.ironHovered = true; });
        GMMenuStyle.Hook(rect, EventTriggerType.PointerExit, _ => { card.ironHovered = false; });
        GMMenuStyle.Hook(rect, EventTriggerType.PointerClick, e =>
        {
            if (card.group.interactable && e is PointerEventData pointer && pointer.button == PointerEventData.InputButton.Left)
                card.ironChoose.onClick.Invoke();
        });
        var choose = (RectTransform)card.ironChoose.transform;
        GMMenuStyle.Hook(choose, EventTriggerType.Select, _ => { card.ironFocused = true; });
        GMMenuStyle.Hook(choose, EventTriggerType.Deselect, _ => { card.ironFocused = false; });
        return card;
    }

    void SetIron(CardView card)
    {
        string tag = CardTag(card);
        choice = !string.IsNullOrEmpty(GameState.ChoiceKind);
        bool domain = !choice && !GMSkillStats.Neutral(card);
        rarity = GMSkillStats.Rarity(card);
        accent = domain ? GMMenuStyle.DomainInk(card.domain) : GMMenuStyle.Parchment;
        body.color = domain ? Color.Lerp(GMMenuStyle.InsetIron, accent, .18f) : GMMenuStyle.InsetIron;
        ironRing.color = domain ? accent : GMMenuStyle.IronTrim;
        iconGlow.color = GMMenuStyle.WithAlpha(domain ? accent : GMMenuStyle.Ember, .16f);
        icon.sprite = card.icon ? card.icon : choice ? ChoiceIcon(card) : domain ? GMUIStyle.DomainIcon(card.domain) : neutralIcon;
        icon.color = card.icon ? Color.white : accent;
        icon.enabled = icon.sprite;
        GMRuleMarkers.ShowLeechDrop(icon, tag == "GIFT" && card.icon == Gravemarch.Core.ShrineGifts.Icon(Gravemarch.Core.Gift.Leech));
        kindLabel.text = tag;
        kindLabel.color = rarity == 2 ? GMMenuStyle.Gold : GMMenuStyle.Bronze;
        float kindHalf = kindLabel.GetPreferredValues(tag).x / 2;
        GMBuildSheet.TL(kindLeft.rectTransform, IronWidth / 2 - kindHalf - 26, 150, 12, 12);
        GMBuildSheet.TL(kindRight.rectTransform, IronWidth / 2 + kindHalf + 14, 150, 12, 12);

        float y = Fit(titleLabel, card.title ?? "", 36, 174, 468, 44);
        y = Fit(subtitleLabel, GMUIStyle.NoRanks(GMUIStyle.Plain(card.subtitle)), 36, y, 468, 36);
        y = Fit(effectLabel, GMUIStyle.NoRanks(GMUIStyle.Plain(card.effect)), 40, y + 8, 460, 38);

        var rows = GMSkillStats.For(card);
        ironRule.gameObject.SetActive(rows.Count > 0);
        ironStats.gameObject.SetActive(rows.Count > 0);
        var previous = ironStats.Find("Readouts");
        if (previous) GMConquestUI.Discard(previous);
        if (rows.Count > 0)
        {
            GMBuildSheet.TL(ironRule, 0, y + 4, IronWidth, 42);
            var readouts = GMMenuStyle.Node(ironStats, "Readouts", 0, 0, 468, 0);
            float rowTop = 16;
            foreach (var row in rows)
            {
                const float labelWidth = 143, valueWidth = 237;
                var label = ironStyle.Label(readouts, row.label, 60, rowTop, labelWidth, 40);
                var value = ironStyle.Label(readouts, GMMenuStyle.StatValue(row), 209, rowTop, valueWidth, 40);
                value.alignment = TextAlignmentOptions.MidlineRight;
                float height = Mathf.Max(GMMenuStyle.TextHeight(label, labelWidth, 40),
                    GMMenuStyle.TextHeight(value, valueWidth, 40));
                label.rectTransform.sizeDelta = new Vector2(labelWidth, height);
                value.rectTransform.sizeDelta = new Vector2(valueWidth, height);
                string stat = row.label.ToLowerInvariant();
                var mark = stat.Contains("speed") ? ironStyle.ExtraIcon(4, Piece.Pip) :
                    stat.Contains("damage") ? ironStyle.DressingSprite(Piece.Attack) :
                    stat.Contains("armor") || stat.Contains("defense") ? ironStyle.ExtraIcon(5, Piece.Pip) :
                    ironStyle.DressingSprite(Piece.Pip);
                ironStyle.DressedIcon(readouts, mark, 22, rowTop + (height - 26) / 2, 26, GMMenuStyle.Bronze);
                rowTop += height;
            }
            readouts.sizeDelta = new Vector2(468, rowTop + 16);
            GMBuildSheet.TL(ironStats, 36, y + 46, 468, rowTop + 16);
            y += 62 + rowTop;
        }

        ironDomain.gameObject.SetActive(domain);
        if (domain)
        {
            domainIcon.sprite = GMUIStyle.DomainIcon(card.domain);
            domainIcon.color = footerLabel.color = accent;
            footerLabel.text = GMUIStyle.DomainName(card.domain).ToUpperInvariant();
            GMBuildSheet.TL(ironDomain, 92, y + 16, 356, 58);
            y += 74;
        }
        ironChoose.SetCaption($"CHOOSE ({index + 1})");
        IronContentHeight = y + 16;
        ironHovered = ironFocused = false;
        SetIronHighlight(false);

        static float Fit(TMP_Text label, string text, float x, float y, float width, float minimum)
        {
            label.text = text;
            label.gameObject.SetActive(!string.IsNullOrWhiteSpace(text));
            if (!label.gameObject.activeSelf) return y;
            float height = GMMenuStyle.TextHeight(label, width, minimum);
            GMBuildSheet.TL(label.rectTransform, x, y, width, height);
            return y + height;
        }
    }

    internal void FitIronCard(float height, float rowY)
    {
        IronRect.sizeDelta = new Vector2(IronWidth, height);
        GMBuildSheet.TL((RectTransform)ironChoose.transform, 124, height - 90, 292, GMMenuStyle.ButtonHeight);
        layoutHome = new Vector2(layoutHome.x, rowY);
        hasLayoutHome = true;
    }

    internal void SetIronHighlight(bool active)
    {
        ironFocus.enabled = rarity == 2 || active;
        ironWash.enabled = active;
        if (ironActive == active) return;
        ironActive = active;
        if (hasLayoutHome && group.interactable)
            IronRect.anchoredPosition = layoutHome + Vector2.up * (active ? 8f : 0f);
    }
}
