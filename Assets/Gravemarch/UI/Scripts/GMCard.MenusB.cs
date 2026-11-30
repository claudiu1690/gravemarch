using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class GMCard
{
    GMMenuStyle ironStyle;
    Image ironRing, ironFocus;
    RectTransform ironStats, ironDomain;
    bool ironHovered, ironFocused;

    internal static GMCard CreateIron(RectTransform window, GMMenuStyle style, GMCard template)
    {
        const float width = 540, height = 706;
        var rect = GMMenuStyle.Node(window, "Choice card", 0, 0, width, height);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
        rect.anchoredPosition = new Vector2(0, -57);
        var card = rect.gameObject.AddComponent<GMCard>();
        card.ironStyle = style;
        card.layoutHome = rect.anchoredPosition;
        card.hasLayoutHome = true;
        card.group = rect.gameObject.AddComponent<CanvasGroup>();
        GMMenuStyle.Hit(rect);
        card.button = rect.gameObject.AddComponent<Button>();
        card.button.transition = Selectable.Transition.None;
        card.button.onClick.AddListener(card.Choose);
        card.body = style.Surface(rect);
        card.ironFocus = style.Edge(rect, GMMenuStyle.Gold, GMMenuStyle.PanelTrimScale);
        GMMenuStyle.Picture(rect, style.Art.recess, 218, 26, 104, 104, GMMenuStyle.Recess);
        card.icon = GMMenuStyle.Picture(rect, null, 239, 47, 62, 62, Color.white);
        card.ironRing = GMMenuStyle.Picture(rect, style.Art.socket, 218, 26, 104, 104, GMMenuStyle.IronTrim);
        card.kindLabel = style.Label(rect, "", 36, 138, 468, 42, 24, GMMenuStyle.Bronze, center: true);
        card.titleLabel = style.Label(rect, "", 36, 182, 468, 54, 34, center: true);
        card.subtitleLabel = style.Label(rect, "", 36, 238, 468, 46, 27, GMMenuStyle.Muted, center: true);
        style.Rule(rect, 36, 286, 468);
        card.effectLabel = style.Label(rect, "", 40, 300, 460, 100, center: true);
        card.ironStats = style.Panel(rect, "Card stats", 36, 358, 468, 144);
        card.ironDomain = GMMenuStyle.Node(rect, "Domain", 92, 563, 356, 58);
        style.Bar(card.ironDomain, GMMenuStyle.IronTrim);
        card.domainIcon = GMMenuStyle.Picture(card.ironDomain, null, 26, 13, 32, 32, Color.white);
        card.footerLabel = style.Label(card.ironDomain, "", 68, 0, 262, 58, 24, center: true);
        var select = GMMenuStyle.Node(rect, "Choose plate", 124, 631, 292, 60);
        style.Bar(select, GMMenuStyle.PlateTrim);
        card.keyLabel = style.Label(select, "", 26, 0, 240, 60, 24, center: true);
        card.neutralIcon = template.neutralIcon;
        card.iconBlood = template.iconBlood;
        card.iconDue = template.iconDue;
        card.iconWalk = template.iconWalk;
        card.iconGuard = template.iconGuard;
        card.iconSleep = template.iconSleep;
        GMMenuStyle.Hook(rect, EventTriggerType.PointerEnter, _ => { card.ironHovered = true; card.PaintIronFocus(); });
        GMMenuStyle.Hook(rect, EventTriggerType.PointerExit, _ => { card.ironHovered = false; card.PaintIronFocus(); });
        GMMenuStyle.Hook(rect, EventTriggerType.Select, _ => { card.ironFocused = true; card.PaintIronFocus(); });
        GMMenuStyle.Hook(rect, EventTriggerType.Deselect, _ => { card.ironFocused = false; card.PaintIronFocus(); });
        return card;
    }

    void SetIron(CardView card)
    {
        string tag = CardTag(card);
        choice = !string.IsNullOrEmpty(GameState.ChoiceKind);
        bool neutral = choice || GMSkillStats.Neutral(card);
        bool domain = !neutral;
        rarity = GMSkillStats.Rarity(card);
        accent = domain ? GMMenuStyle.DomainInk(card.domain) : GMMenuStyle.Parchment;
        body.color = domain ? Color.Lerp(GMMenuStyle.InsetIron, accent, .18f) : GMMenuStyle.InsetIron;
        ironRing.color = domain ? accent : GMMenuStyle.IronTrim;
        icon.sprite = card.icon ? card.icon : choice ? ChoiceIcon(card) : neutral ? neutralIcon : GMUIStyle.DomainIcon(card.domain);
        icon.color = card.icon ? Color.white : accent;
        icon.enabled = icon.sprite;
        GMRuleMarkers.ShowLeechDrop(icon, tag == "GIFT" && card.icon == Gravemarch.Core.ShrineGifts.Icon(Gravemarch.Core.Gift.Leech));
        kindLabel.text = tag;
        kindLabel.color = rarity == 2 ? GMMenuStyle.Gold : GMMenuStyle.Bronze;
        titleLabel.text = card.title ?? "";
        subtitleLabel.text = GMUIStyle.NoRanks(GMUIStyle.Plain(card.subtitle));
        subtitleLabel.gameObject.SetActive(!string.IsNullOrEmpty(subtitleLabel.text));
        effectLabel.text = GMUIStyle.NoRanks(GMUIStyle.Plain(card.effect));
        ironDomain.gameObject.SetActive(domain);
        domainIcon.sprite = GMUIStyle.DomainIcon(card.domain);
        domainIcon.color = footerLabel.color = accent;
        footerLabel.text = GMUIStyle.DomainName(card.domain).ToUpperInvariant();
        keyLabel.text = $"CHOOSE ({index + 1})";
        ironHovered = ironFocused = false;
        PaintIronFocus();

        var rows = GMSkillStats.For(card);
        float effectHeight = GMMenuStyle.TextHeight(effectLabel, 460, 48);
        ironStats.anchoredPosition = new Vector2(36, -Mathf.Max(358, 306 + effectHeight));
        ironStats.gameObject.SetActive(rows.Count > 0);
        var content = ironStats.Find("Readouts");
        if (content)
        {
            content.gameObject.SetActive(false);
            Destroy(content.gameObject);
        }
        if (rows.Count == 0) return;
        var readouts = GMMenuStyle.Node(ironStats, "Readouts", 0, 0, 0, 0);
        GMMenuStyle.Stretch(readouts);
        float y = 20;
        foreach (var row in rows)
        {
            var label = ironStyle.Label(readouts, row.label, 26, y, 143, 50, 24, GMMenuStyle.Muted);
            string valueText = GMMenuStyle.StatValue(row);
            var value = ironStyle.Label(readouts, valueText, 188, y, 254, 50, 24);
            value.alignment = TextAlignmentOptions.MidlineRight;
            float h = Mathf.Max(GMMenuStyle.TextHeight(label, 143, 40), GMMenuStyle.TextHeight(value, 254, 40));
            label.rectTransform.sizeDelta = new Vector2(143, h);
            value.rectTransform.sizeDelta = new Vector2(254, h);
            y += h;
        }
        ironStats.sizeDelta = new Vector2(468, y + 22);
    }

    void PaintIronFocus()
    {
        ironFocus.enabled = rarity == 2 || ironHovered || ironFocused;
        if (hasLayoutHome && group.interactable)
            ((RectTransform)transform).anchoredPosition = layoutHome + Vector2.up * (ironHovered || ironFocused ? 8f : 0f);
    }
}
