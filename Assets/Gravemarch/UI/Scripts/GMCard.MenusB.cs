using System.Collections.Generic;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static GMMenuDressingArt;

public partial class GMCard
{
    internal const float FaceWidth = 400, FaceHeight = 540;
    const float TextInset = 32, TextWidth = FaceWidth - 2 * TextInset;
    GMMenuStyle ironStyle;
    GMPickCardArt art;
    RectTransform face, socket;
    CanvasGroup faceGroup;
    Image frameLight, bannerCloth, runeCircle, kindTrim, domainTrim;
    readonly Image[] domainRail = new Image[4];
    RectTransform kindPlate, domainChip, levelPipsNode, cardRule;
    Image[] facePips;
    TMP_Text costLabel, numberLabel, numberValue;
    GMSelectMark focusMark;
    bool hovered, focused;
    int previewPip;
    internal bool CardHovered => hovered;
    internal bool CardFocused => focused;
    internal Domain? InkDomain { get; private set; }

    internal static GMCard CreateFace(RectTransform window, GMMenuStyle style, GMCard template, int index, System.Action<int> select)
    {
        const float width = FaceWidth;
        var rect = GMMenuStyle.Node(window, "Choice card " + (index + 1), 0, 0, width, FaceHeight);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
        var card = rect.gameObject.AddComponent<GMCard>();
        card.ironStyle = style;
        var art = card.art = GMPickCardArt.Load();
        card.group = rect.gameObject.AddComponent<CanvasGroup>();
        GMMenuStyle.Hit(rect);
        card.button = rect.gameObject.AddComponent<Button>();
        card.button.transition = Selectable.Transition.None;
        card.button.onClick.AddListener(() => select(index));
        GMMenuStyle.Hook(rect, EventTriggerType.PointerEnter, _ => card.hovered = true);
        GMMenuStyle.Hook(rect, EventTriggerType.PointerExit, _ => card.hovered = false);
        GMMenuStyle.Hook(rect, EventTriggerType.Select, _ => card.focused = true);
        GMMenuStyle.Hook(rect, EventTriggerType.Deselect, _ => card.focused = false);

        var face = card.face = GMMenuStyle.Node(rect, "Card face", 0, 0, width, FaceHeight);
        GMMenuStyle.Stretch(face);
        face.pivot = Vector2.one * .5f;
        card.faceGroup = face.gameObject.AddComponent<CanvasGroup>();
        face.gameObject.AddComponent<GMMenuDressingWindow>();
        face.gameObject.AddComponent<Canvas>(); // Dynamic effects rebuild the individual face.
        card.body = GMMenuStyle.Layer(face, art.leather, GMMenuStyle.InsetIron, true, 6);
        style.Neutralize(card.body);
        card.body.rectTransform.offsetMin = Vector2.one * 8;
        card.body.rectTransform.offsetMax = -Vector2.one * 8;
        var field = GMMenuStyle.Node(face, "Leather field", 24, 24, 352, 492);
        field.gameObject.AddComponent<RectMask2D>();
        var grain = GMMenuStyle.Layer(field, art.grain, Color.white);
        grain.type = Image.Type.Tiled;
        grain.material = art.grainMultiply;
        card.wear = GMMenuStyle.Layer(field, art.scratches, Color.white);
        card.wear.material = style.Dressing.MaterialFor(Finish.Additive);
        card.watermark = GMMenuStyle.Picture(field, null, 248, 48, 96, 96, Color.white);
        card.watermark.preserveAspect = true;
        style.Neutralize(card.watermark);
        card.sigils = template.sigils;
        card.vignette = GMMenuStyle.Layer(field, art.vignette, new Color(0, 0, 0, .45f), true, 4);
        card.bannerCloth = GMMenuStyle.Picture(field, art.banner, 61, 16, 230, 300, Color.white);
        card.bannerCloth.preserveAspect = false;
        style.Neutralize(card.bannerCloth);
        card.brackets = GMMenuStyle.Layer(face, template.brackets ? template.brackets.sprite : null,
            GMMenuStyle.WithAlpha(GMMenuStyle.IronTrim, .5f), true, 6);
        style.Neutralize(card.brackets);
        card.brackets.rectTransform.offsetMin = Vector2.one * 22;
        card.brackets.rectTransform.offsetMax = -Vector2.one * 22;
        const float railInset = 24, railWidth = 3;
        const float railSpanX = FaceWidth - 2 * railInset, railSpanY = FaceHeight - 2 * railInset;
        card.domainRail[0] = GMMenuStyle.Picture(face, null, railInset, railInset, railSpanX, railWidth, Color.clear);
        card.domainRail[1] = GMMenuStyle.Picture(face, null, railInset, FaceHeight - railInset - railWidth, railSpanX, railWidth, Color.clear);
        card.domainRail[2] = GMMenuStyle.Picture(face, null, railInset, railInset + railWidth, railWidth, railSpanY - 2 * railWidth, Color.clear);
        card.domainRail[3] = GMMenuStyle.Picture(face, null, FaceWidth - railInset - railWidth, railInset + railWidth,
            railWidth, railSpanY - 2 * railWidth, Color.clear);
        card.frame = GMMenuStyle.Layer(face, style.Art.frame, GMMenuStyle.IronTrim, true, GMMenuStyle.OuterTrimScale);
        style.Neutralize(card.frame);
        card.frameLight = GMMenuStyle.Layer(face, style.Art.frame, Color.clear, true, GMMenuStyle.OuterTrimScale);
        card.frameLight.material = style.Dressing.MaterialFor(Finish.Additive);
        card.crown = style.Dress(face, Piece.Crown, 134, -26, 132, 66, GMMenuStyle.Gold);
        card.iconGlow = style.Dress(face, Piece.Glow, 80, 10, 240, 240, Color.white, finish: Finish.Additive);
        card.runeCircle = GMMenuStyle.Picture(face, art.rune, 105, 43, 190, 190, Color.white);
        card.runeCircle.rectTransform.pivot = Vector2.one * .5f;
        card.runeCircle.rectTransform.anchoredPosition = new Vector2(200, -138);
        var socket = card.socket = GMMenuStyle.Node(face, "Diamond icon frame", 136, 74, 128, 128);
        socket.anchorMin = socket.anchorMax = new Vector2(.5f, 1);
        socket.pivot = Vector2.one * .5f;
        socket.anchoredPosition = new Vector2(0, -138);
        card.plateBack = GMMenuStyle.Layer(socket, art.diamondBack, GMMenuStyle.Recess);
        card.plateFrame = GMMenuStyle.Layer(socket, art.diamond, GMMenuStyle.Brass);
        style.Neutralize(card.plateFrame);
        card.icon = GMMenuStyle.Picture(socket, null, 0, 0, 0, 0, Color.white);
        card.icon.preserveAspect = true;
        GMMenuStyle.Stretch(card.icon.rectTransform);
        card.icon.rectTransform.offsetMin = Vector2.one * 32;
        card.icon.rectTransform.offsetMax = -Vector2.one * 32;

        card.kindPlate = GMMenuStyle.Node(face, "Kind plate", 90, 12, 220, 44);
        card.kindTrim = style.Bar(card.kindPlate, GMMenuStyle.Gold);
        card.kindLabel = style.Label(face, "", 90, 12, 220, 44, center: true, name: "Kind");
        card.kindLeft = style.Dress(face, Piece.Pip, 0, 28, 12, 12, GMMenuStyle.Gold);
        card.kindRight = style.Dress(face, Piece.Pip, 0, 28, 12, 12, GMMenuStyle.Gold);
        card.levelPipsNode = GMMenuStyle.Node(face, "Skill level pips", 0, 210, width, 16);
        card.facePips = new Image[12];
        for (int i = 0; i < card.facePips.Length; i++)
            card.facePips[i] = style.Dress(card.levelPipsNode, Piece.Pip, 0, 0, 14, 14, GMMenuStyle.Gold);

        card.titleLabel = style.Label(face, "", TextInset, 0, TextWidth, 0, 32, center: true, name: "Name");
        card.subtitleLabel = style.Label(face, "", TextInset, 0, TextWidth, 0, GMMenuStyle.CaptionSize,
            color: GMMenuStyle.Muted, center: true, name: "Summary");
        card.cardRule = GMMenuStyle.Node(face, "Card divider", 0, 0, width, 16);
        style.BrassRule(card.cardRule, 200, 8, 320, 16);
        card.effectLabel = style.Label(face, "", TextInset, 0, TextWidth, 0, GMMenuStyle.CaptionSize, center: true, name: "Effect");
        card.costLabel = style.Label(face, "", TextInset, 0, TextWidth, 0, GMMenuStyle.CaptionSize,
            color: GMMenuStyle.Negative, center: true, name: "Cost");
        card.numberLabel = style.Label(face, "", TextInset, 0, TextWidth, 0, GMMenuStyle.CaptionSize,
            color: GMMenuStyle.Muted, center: true, name: "Stat");
        card.numberValue = style.Label(face, "", TextInset, 0, TextWidth, 0, 37, GMMenuStyle.Positive, center: true, name: "Value");
        const float chipHeight = 52;
        card.domainChip = GMMenuStyle.Node(face, "Domain chip", 80, 457, 240, chipHeight);
        card.domainTrim = style.Bar(card.domainChip, GMMenuStyle.PlateTrim);
        style.Neutralize(card.domainTrim);
        card.domainIcon = style.DressedIcon(card.domainChip, null, 38, 15, 22, Color.white);
        card.footerLabel = style.Label(card.domainChip, "", 68, 0, 138, chipHeight, GMMenuStyle.CaptionSize, center: true, name: "Domain");

        card.neutralIcon = template.neutralIcon;
        card.iconBlood = template.iconBlood;
        card.iconDue = template.iconDue;
        card.iconWalk = template.iconWalk;
        card.iconGuard = template.iconGuard;
        card.iconSleep = template.iconSleep;
        card.BuildFaceMotion();
        card.focusMark = style.SelectionMark(face, width, FaceHeight, arrows: false);
        if (card.focusMark) card.focusMark.enabled = false;
        return card;
    }

    Image kindLeft, kindRight;

    void SetIron(CardView card)
    {
        string tag = CardTag(card);
        choice = !string.IsNullOrEmpty(GameState.ChoiceKind);
        bool hasDomain = !GMSkillStats.Neutral(card) && (!choice || GameState.ChoiceKind == "altar");
        InkDomain = hasDomain ? card.domain : null;
        rarity = GMSkillStats.Rarity(card);
        accent = hasDomain ? GMMenuStyle.DomainInk(card.domain) : GMMenuStyle.Ember;
        bool legendary = rarity == 2;
        bool learn = card.kind == CardKind.NewSkill;
        bool upgrade = card.kind == CardKind.SkillLevel;
        bool gift = GameState.ChoiceKind == "gift";
        bool passive = card.kind == CardKind.Passive || gift;
        body.color = LeatherTint(InkDomain);
        wear.color = A(hasDomain ? accent : GMMenuStyle.Muted, .09f);
        int domainIndex = (int)card.domain;
        watermark.sprite = hasDomain && domainIndex < sigils.Length ? sigils[domainIndex] : null;
        watermark.enabled = watermark.sprite;
        watermark.color = A(accent, .075f);
        frame.color = tierMetal;
        Color railInk = legendary || !hasDomain ? tierMetal : accent;
        foreach (var rail in domainRail) rail.color = A(railInk, legendary ? .8f : rarity == 1 ? .55f : .28f);
        plateFrame.color = hasDomain ? Color.Lerp(tierMetal, accent, .35f) : tierMetal;
        crown.gameObject.SetActive(rarity > 0);
        crown.color = legendary ? GMMenuStyle.Gold : GMMenuStyle.Brass;
        if (rarity == 1) GMBuildSheet.TL(crown.rectTransform, 162, -16, 76, 30);
        else GMBuildSheet.TL(crown.rectTransform, 134, -44, 132, 66);
        bannerCloth.color = new Color(accent.r * .35f, accent.g * .35f, accent.b * .35f, .9f);
        bannerCloth.gameObject.SetActive(learn);
        runeCircle.color = A(accent, .22f);
        runeCircle.gameObject.SetActive(learn);
        float size = learn || legendary ? 128 : passive ? 88 : 112;
        socket.sizeDelta = Vector2.one * size;
        icon.rectTransform.offsetMin = Vector2.one * (size * .24f);
        icon.rectTransform.offsetMax = -icon.rectTransform.offsetMin;
        icon.sprite = card.icon ? card.icon : choice ? ChoiceIcon(card) : hasDomain ? GMUIStyle.DomainIcon(card.domain) : neutralIcon;
        if (!icon.sprite) icon.sprite = ironStyle.DressingSprite(Piece.Pip);
        icon.color = Color.white;
        GMRuleMarkers.ShowLeechDrop(icon, gift && card.icon == ShrineGifts.Icon(Gift.Leech));

        kindLabel.text = tag;
        kindLabel.color = (learn || legendary) ? GMMenuStyle.Gold : passive ? GMMenuStyle.Muted : GMMenuStyle.Bronze;
        kindPlate.gameObject.SetActive(!passive || legendary);
        kindTrim.color = (learn || legendary) ? GMMenuStyle.Gold : GMMenuStyle.PlateTrim;
        kindLeft.gameObject.SetActive(passive && !legendary);
        kindRight.gameObject.SetActive(passive && !legendary);
        float halfTag = kindLabel.GetPreferredValues(tag).x * .5f;
        GMBuildSheet.TL(kindLeft.rectTransform, 200 - halfTag - 28, 28, 12, 12);
        GMBuildSheet.TL(kindRight.rectTransform, 200 + halfTag + 16, 28, 12, 12);
        SetPips(card, upgrade);

        SetText(titleLabel, card.title ?? "");
        bool wraps = titleLabel.GetPreferredValues(titleLabel.text, Mathf.Infinity, Mathf.Infinity).x > TextWidth;
        string summary = wraps ? "" : Plain(card.subtitle);
        SetText(subtitleLabel, summary);
        string sentence = Plain(card.effect);
        const string giftDuration = " Until this battle ends.";
        if (gift && summary == "Until this battle ends" && sentence.EndsWith(giftDuration, System.StringComparison.Ordinal))
            sentence = sentence.Substring(0, sentence.Length - giftDuration.Length);
        string cost = "";
        if ((tag == "PACT" && rarity > 0) || tag == "CURSE")
        {
            int stop = sentence.IndexOf(". ", System.StringComparison.Ordinal);
            if (stop >= 0)
            {
                cost = "↓ " + sentence.Substring(0, stop + 1);
                sentence = sentence.Substring(stop + 2);
            }
            else { cost = "↓ " + sentence; sentence = ""; }
        }
        var rows = GMSkillStats.For(card);
        bool heroNumber = passive && rows.Count == 1;
        if (heroNumber && gift) sentence = "";
        SetText(costLabel, cost);
        SetText(numberLabel, heroNumber ? rows[0].label : "");
        SetText(numberValue, heroNumber ? GMMenuStyle.StatValue(rows[0]) : "");
        if (!heroNumber && sentence.Length == 0 && cost.Length == 0 && rows.Count > 0) sentence = StatRows(rows);
        SetText(effectLabel, sentence);
        LayoutCopy(hasDomain);
        domainChip.gameObject.SetActive(hasDomain);
        if (hasDomain)
        {
            domainIcon.sprite = GMUIStyle.DomainIcon(card.domain);
            domainIcon.color = footerLabel.color = accent;
            domainTrim.color = Color.Lerp(GMMenuStyle.PlateTrim, accent, .4f);
            footerLabel.text = GMUIStyle.DomainName(card.domain).ToUpperInvariant();
        }
        hovered = focused = false;
        ResetFaceMotion();
    }

    static Color LeatherTint(Domain? domain) => domain switch
    {
        Domain.Frost => new Color32(54, 74, 88, 255),
        Domain.Hex => new Color32(71, 58, 86, 255),
        Domain.Blood => new Color32(88, 53, 61, 255),
        Domain.Bone => new Color32(85, 76, 62, 255),
        _ => new Color32(72, 66, 59, 255)
    };

    void LayoutCopy(bool hasDomain)
    {
        const float nameTop = 231, minDividerTop = 321;
        float nameHeight = CopyHeight(titleLabel);
        float summaryHeight = CopyHeight(subtitleLabel);
        PlaceCopy(titleLabel, nameTop, nameHeight);
        PlaceCopy(subtitleLabel, nameTop + nameHeight, summaryHeight);
        float dividerTop = Mathf.Max(minDividerTop, nameTop + nameHeight + summaryHeight + 4);
        GMBuildSheet.TL(cardRule, 0, dividerTop, FaceWidth, 16);

        var labels = new[] { costLabel, numberLabel, numberValue, effectLabel };
        var heights = new float[labels.Length];
        float blockHeight = 0;
        for (int i = 0; i < labels.Length; i++)
        {
            heights[i] = CopyHeight(labels[i]);
            blockHeight += heights[i];
        }
        float top = dividerTop + 22;
        float bottom = hasDomain ? 454 : 504;
        float y = top + Mathf.Max(0, (bottom - top - blockHeight) * .5f);
        for (int i = 0; i < labels.Length; i++)
        {
            PlaceCopy(labels[i], y, heights[i]);
            y += heights[i];
        }
    }

    static float CopyHeight(TMP_Text label) => label.gameObject.activeSelf
        ? Mathf.Ceil(label.GetPreferredValues(label.text, TextWidth, Mathf.Infinity).y) + 4
        : 0;

    static void PlaceCopy(TMP_Text label, float top, float height) =>
        GMBuildSheet.TL(label.rectTransform, TextInset, top, TextWidth, height);

    static string Plain(string text) => GMUIStyle.NoRanks(GMUIStyle.Plain(text));

    static string StatRows(List<GMStatLine> rows)
    {
        var lines = new string[rows.Count];
        for (int i = 0; i < lines.Length; i++) lines[i] = rows[i].label + "  " + GMMenuStyle.StatValue(rows[i]);
        return string.Join("\n", lines);
    }

    static void SetText(TMP_Text label, string value)
    {
        label.text = value;
        label.gameObject.SetActive(!string.IsNullOrWhiteSpace(value));
    }

    void SetPips(CardView card, bool upgrade)
    {
        var skill = upgrade ? GM.I?.campaign?.build?.Owned(card.skillId) : null;
        levelPipsNode.gameObject.SetActive(skill != null);
        previewPip = -1;
        if (skill == null) return;
        int cap = Mathf.Min(facePips.Length, Mathf.Max(skill.level + 1, 5));
        previewPip = Mathf.Min(skill.level, cap - 1);
        for (int i = 0; i < facePips.Length; i++)
        {
            var pip = facePips[i];
            pip.gameObject.SetActive(i < cap);
            GMBuildSheet.TL(pip.rectTransform, (FaceWidth - (22 * cap - 8)) / 2 + i * 22, 0, 14, 14);
            pip.color = i <= previewPip ? GMMenuStyle.Gold : GMMenuStyle.Empty;
        }
    }
}
