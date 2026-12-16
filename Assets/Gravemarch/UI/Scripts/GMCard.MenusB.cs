using System.Collections.Generic;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static GMMenuDressingArt;

public partial class GMCard
{
    // The painted level-up cards retain their own metal, leather and lettering.
    internal static class CardInk
    {
        internal static readonly Color Grain = new Color32(48, 51, 56, 62);
        internal static readonly Color Iron = new Color32(25, 27, 30, 255);
        internal static readonly Color InsetIron = new Color32(17, 19, 22, 255);
        internal static readonly Color IronTrim = new Color32(117, 121, 127, 255);
        internal static readonly Color PlateTrim = new Color32(149, 144, 140, 255);
        internal static readonly Color Parchment = new Color32(241, 227, 194, 255);
        internal static readonly Color Muted = new Color32(189, 183, 170, 255);
        internal static readonly Color Bronze = new Color32(185, 140, 88, 255);
        internal static readonly Color Gold = new Color32(242, 194, 90, 255);
        internal static readonly Color Positive = new Color32(143, 214, 166, 255);
        internal static readonly Color Negative = new Color32(229, 218, 192, 255);
        internal static readonly Color Recess = new Color32(42, 44, 49, 255);
    }

    internal const float FaceWidth = 400, FaceHeight = 540;
    const float TextInset = 32, TextWidth = FaceWidth - 2 * TextInset;
    const float DomainChipTop = 457, DomainChipHeight = 52, DomainIconSize = 22;
    GMMenuStyle ironStyle;
    GMPickCardArt art;
    RectTransform face, socket;
    CanvasGroup faceGroup;
    Image frameLight, bannerCloth, runeCircle, kindTrim, domainTrim, sigilLight;
    readonly Image[] domainRail = new Image[4];
    readonly RawImage[] railGlow = new RawImage[4];
    RawImage leatherGrain;
    Color lightInk, railInk;
    RectTransform kindPlate, domainChip, levelPipsNode, cardRule;
    readonly List<Image> facePips = new();
    TMP_Text skillStatsLabel, costLabel, numberLabel, numberValue, passiveCopy, passiveFoot;
    RectTransform leatherField, passiveKind, passiveStats, passiveRule;
    Image passiveGlow;
    bool passiveFace;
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
        const float railInset = 24, railWidth = 3;
        const float railSpanX = FaceWidth - 2 * railInset, railSpanY = FaceHeight - 2 * railInset;
        var field = card.leatherField = GMMenuStyle.Node(face, "Leather field", railInset, railInset, railSpanX, railSpanY);
        field.gameObject.AddComponent<RectMask2D>();
        card.body = GMMenuStyle.Layer(field, art.leather, CardInk.InsetIron, true, 6);
        var grain = card.leatherGrain = GMMenuStyle.Node(field, "Leather grain", 0, 0, railSpanX, railSpanY)
            .gameObject.AddComponent<RawImage>();
        grain.raycastTarget = false;
        grain.texture = art.LeatherTexture;
        grain.material = art.LeatherMultiply;
        card.litPool = style.Dress(field, Piece.Glow, -4, -66, 360, 360, Color.clear, finish: Finish.Additive);
        card.wear = GMMenuStyle.Layer(field, art.scratches, Color.white);
        card.wear.material = style.Dressing.MaterialFor(Finish.Additive);
        card.sigils = template.sigils;
        card.vignette = GMMenuStyle.Layer(field, art.vignette, new Color(0, 0, 0, .45f), true, 4);
        card.BuildLegendaryFoil(field);
        card.bannerCloth = GMMenuStyle.Picture(field, art.banner, 108, 16, 136, 110, Color.white);
        card.bannerCloth.preserveAspect = false;
        card.domainRail[0] = GMMenuStyle.Picture(face, null, railInset, railInset, railSpanX, railWidth, Color.clear);
        card.domainRail[1] = GMMenuStyle.Picture(face, null, railInset, FaceHeight - railInset - railWidth, railSpanX, railWidth, Color.clear);
        card.domainRail[2] = GMMenuStyle.Picture(face, null, railInset, railInset + railWidth, railWidth, railSpanY - 2 * railWidth, Color.clear);
        card.domainRail[3] = GMMenuStyle.Picture(face, null, FaceWidth - railInset - railWidth, railInset + railWidth,
            railWidth, railSpanY - 2 * railWidth, Color.clear);
        var glowSprite = art.EdgeLight;
        var glowTexture = glowSprite.texture;
        var glowUV = glowSprite.rect;
        for (int i = 0; i < card.domainRail.Length; i++)
        {
            var rail = card.domainRail[i].rectTransform;
            Vector2 size = rail.sizeDelta;
            Vector2 position = rail.anchoredPosition;
            bool horizontal = i < 2;
            var glow = card.railGlow[i] = GMMenuStyle.Node(face, "Edge light",
                position.x - (horizontal ? 0 : 10), -position.y - (horizontal ? 10 : 0),
                horizontal ? size.x : 23, horizontal ? 23 : size.y).gameObject.AddComponent<RawImage>();
            glow.texture = glowTexture;
            glow.raycastTarget = false;
            glow.color = Color.clear;
            // Sample the middle of the box along the rail, where its falloff is uniform.
            glow.uvRect = new Rect((glowUV.x + (horizontal ? glowUV.width * .48f : 0)) / glowTexture.width,
                (glowUV.y + (horizontal ? 0 : glowUV.height * .48f)) / glowTexture.height,
                glowUV.width * (horizontal ? .04f : 1) / glowTexture.width,
                glowUV.height * (horizontal ? 1 : .04f) / glowTexture.height);
            glow.material = style.Dressing.MaterialFor(Finish.Additive);
            glow.transform.SetSiblingIndex(rail.GetSiblingIndex());
        }
        card.frame = GMMenuStyle.Layer(face, style.Art.frame, CardInk.IronTrim, true, GMMenuStyle.OuterTrimScale);
        card.frameLight = GMMenuStyle.Layer(face, glowSprite, Color.clear, true, 6);
        card.frameLight.fillCenter = false;
        card.frameLight.material = style.Dressing.MaterialFor(Finish.Additive);
        card.crown = style.Dress(face, Piece.Crown, 134, -26, 132, 66, CardInk.Gold);
        card.watermark = GMMenuStyle.Picture(face, null, 60, -2, 280, 280, Color.clear);
        card.watermark.preserveAspect = true;
        card.sigilLight = GMMenuStyle.Picture(face, null, 60, -2, 280, 280, Color.clear);
        card.sigilLight.preserveAspect = true;
        card.sigilLight.material = style.Dressing.MenusAdditive;
        card.runeCircle = GMMenuStyle.Picture(face, art.rune, 105, 43, 190, 190, Color.white);
        card.runeCircle.material = style.Dressing.HudAdditive;
        card.runeCircle.rectTransform.pivot = Vector2.one * .5f;
        card.runeCircle.rectTransform.anchoredPosition = new Vector2(200, -138);
        var socket = card.socket = GMMenuStyle.Node(face, "Diamond icon frame", 136, 74, 128, 128);
        socket.anchorMin = socket.anchorMax = new Vector2(.5f, 1);
        socket.pivot = Vector2.one * .5f;
        socket.anchoredPosition = new Vector2(0, -138);
        card.plateBack = GMMenuStyle.Layer(socket, art.diamondBack, CardInk.Recess);
        card.plateFrame = GMMenuStyle.Layer(socket, art.diamond, GMMenuStyle.Brass);
        card.icon = GMMenuStyle.Picture(socket, null, 0, 0, 0, 0, Color.white);
        card.icon.preserveAspect = true;
        GMMenuStyle.Stretch(card.icon.rectTransform);
        card.icon.rectTransform.offsetMin = Vector2.one * 32;
        card.icon.rectTransform.offsetMax = -Vector2.one * 32;

        card.kindPlate = GMMenuStyle.Node(face, "Kind plate", 90, 12, 220, 44);
        card.kindTrim = style.Bar(card.kindPlate, CardInk.Gold, CardInk.Iron);
        card.BuildRareFoil();
        card.kindLabel = style.Label(face, "", 90, 12, 220, 44, color: CardInk.Parchment, center: true, name: "Kind");
        card.levelPipsNode = GMMenuStyle.Node(face, "Skill level pips", 0, 210, width, 16);

        card.titleLabel = style.Label(face, "", TextInset, 0, TextWidth, 0, 32, color: CardInk.Parchment, center: true, name: "Name");
        card.subtitleLabel = style.Label(face, "", TextInset, 0, TextWidth, 0, GMMenuStyle.CaptionSize,
            color: CardInk.Muted, center: true, name: "Summary");
        card.cardRule = GMMenuStyle.Node(face, "Card divider", 0, 0, width, 16);
        style.BrassRule(card.cardRule, 200, 8, 320, 16, CardInk.Gold);
        card.effectLabel = style.Label(face, "", TextInset, 0, TextWidth, 0, GMMenuStyle.CaptionSize, color: CardInk.Parchment, center: true, name: "Effect");
        card.skillStatsLabel = style.Label(face, "", TextInset, 0, TextWidth, 0, 24, color: CardInk.Parchment, center: true, name: "Skill stats");
        card.costLabel = style.Label(face, "", TextInset, 0, TextWidth, 0, GMMenuStyle.CaptionSize,
            color: CardInk.Negative, center: true, name: "Cost");
        card.domainChip = GMMenuStyle.Node(face, "Domain chip", 80, DomainChipTop, 240, DomainChipHeight);
        card.domainTrim = style.Bar(card.domainChip, CardInk.PlateTrim, CardInk.Iron);
        card.domainIcon = style.DressedIcon(card.domainChip, null, 38, (DomainChipHeight - DomainIconSize) / 2, DomainIconSize, Color.white);
        card.footerLabel = style.Label(card.domainChip, "", 68, 0, 138, DomainChipHeight, GMMenuStyle.CaptionSize, color: CardInk.Parchment, center: true, name: "Domain");

        card.neutralIcon = template.neutralIcon;
        card.iconBlood = template.iconBlood;
        card.iconDue = template.iconDue;
        card.iconWalk = template.iconWalk;
        card.iconGuard = template.iconGuard;
        card.iconSleep = template.iconSleep;
        card.BuildPassiveFace(template);
        card.BuildFaceMotion();
        card.focusMark = style.SelectionMark(face, width, FaceHeight, arrows: false, accent: CardInk.Gold);
        if (card.focusMark) card.focusMark.enabled = false;
        return card;
    }

    void SetIron(CardView card)
    {
        string tag = CardTag(card);
        choice = !string.IsNullOrEmpty(GameState.ChoiceKind);
        bool forkCopy = card.kind is CardKind.Fork or CardKind.Side;
        bool hasDomain = !forkCopy && !GMSkillStats.Neutral(card) && (!choice || GameState.ChoiceKind == "altar");
        InkDomain = hasDomain ? card.domain : null;
        rarity = GMSkillStats.Rarity(card);
        accent = hasDomain ? GMMenuStyle.DomainInk(card.domain) : GMMenuStyle.Ember;
        bool legendary = rarity == 2;
        bool learn = card.kind == CardKind.NewSkill;
        bool passive = passiveFace = card.kind == CardKind.Passive;
        // UI redesign (2026-12-09): keep passive rarity in the metal and any Domain in the footer.
        body.color = LeatherTint(passive && card.domain == Domain.Blood ? null : InkDomain);
        int domainIndex = (int)card.domain;
        lightInk = passive ? tierMetal : legendary ? CardInk.Gold : forkCopy ? GMMenuStyle.Brass : accent;
        frame.color = passive || forkCopy ? lightInk : CardInk.IronTrim;
        wear.color = A(lightInk, .09f);
        var sigil = hasDomain && (uint)domainIndex < (uint)sigils.Length ? sigils[domainIndex] : null;
        watermark.sprite = sigilLight.sprite = sigil;
        watermark.enabled = sigilLight.enabled = !passive && sigil;
        watermark.color = A(lightInk, .10f);
        litPool.color = A(Color.Lerp(lightInk, CardInk.Parchment, .3f), .28f);
        var grainSize = leatherGrain.rectTransform.sizeDelta * 2;
        var texture = leatherGrain.texture;
        var span = new Vector2(grainSize.x / texture.width, grainSize.y / texture.height);
        var window = new Rect((index & 1) == 0 ? 0 : 1 - span.x, (index & 2) == 0 ? 1 - span.y : 0, span.x, span.y);
        leatherGrain.uvRect = window;
        foilMaterial.SetVector("_FoilWindow", new Vector4(window.x, window.y, window.width, window.height));
        railInk = lightInk;
        foreach (var rail in domainRail) rail.color = A(railInk, passive ? 0f : .90f);
        crown.gameObject.SetActive(rarity > 0);
        if (rarity == 1) GMBuildSheet.TL(crown.rectTransform, 162, -16, 76, 30);
        else GMBuildSheet.TL(crown.rectTransform, 134, -44, 132, 66);
        bannerCloth.color = A(Color.white, .34f);
        bannerCloth.gameObject.SetActive(learn);
        runeCircle.color = A(lightInk, .22f);
        runeCircle.gameObject.SetActive(learn);
        var rows = GMSkillStats.For(card);
        bool skillBlock = rows.Count > 0 && card.kind is (CardKind.NewSkill or CardKind.SkillLevel or CardKind.Mastery
            or CardKind.Fork or CardKind.Side or CardKind.Evolution);
        float size = skillBlock ? 84 : !passive && (learn || legendary) ? 128 : 112;
        socket.sizeDelta = Vector2.one * size;
        socket.anchoredPosition = new Vector2(0, skillBlock ? -102 : passive ? -144 : -138);
        // Keep the entire rotating rune and the pulsing icon inside the skill illustration.
        float sigilSize = skillBlock ? 100 : 280;
        float sigilY = skillBlock ? 52 : -2;
        GMBuildSheet.TL(watermark.rectTransform, (FaceWidth - sigilSize) / 2, sigilY, sigilSize, sigilSize);
        GMBuildSheet.TL(sigilLight.rectTransform, (FaceWidth - sigilSize) / 2, sigilY, sigilSize, sigilSize);
        runeCircle.rectTransform.sizeDelta = Vector2.one * (skillBlock ? 70 : 190);
        runeCircle.rectTransform.anchoredPosition = new Vector2(200, skillBlock ? -102 : -138);
        GMBuildSheet.TL(levelPipsNode, 0, skillBlock ? 155 : 210, FaceWidth, 16);
        plateBack.color = GMMenuStyle.SpriteInk(plateBack.sprite, passive ? new Color32(22, 26, 34, 255) : CardInk.Recess);
        icon.rectTransform.offsetMin = Vector2.one * (size * .24f);
        icon.rectTransform.offsetMax = -icon.rectTransform.offsetMin;
        icon.sprite = card.icon ? card.icon : choice ? ChoiceIcon(card) : hasDomain ? GMUIStyle.DomainIcon(card.domain) : neutralIcon;
        if (!icon.sprite) icon.sprite = ironStyle.DressingSprite(Piece.Pip);
        icon.color = GMMenuStyle.SpriteInk(icon.sprite, CardInk.Parchment);

        kindLabel.text = tag;
        kindLabel.color = learn || legendary ? CardInk.Gold : CardInk.Bronze;
        kindPlate.gameObject.SetActive(!passive);
        kindLabel.gameObject.SetActive(!passive);
        cardRule.gameObject.SetActive(!passive);
        PaintPassiveParts(passive);
        float extraPipHeight = SetPips(card);

        if (!forkCopy) RestoreRegularTypography();
        SetText(titleLabel, card.title ?? "");
        titleLabel.color = legendary && !passive ? CardInk.Gold : CardInk.Parchment;
        bool wraps = titleLabel.GetPreferredValues(titleLabel.text, Mathf.Infinity, Mathf.Infinity).x > TextWidth;
        string summary = wraps && !forkCopy ? "" : Plain(card.subtitle);
        SetText(subtitleLabel, passive ? "" : summary);
        string sentence = Plain(card.effect);
        string cost = "";
        if (forkCopy) sentence = card.effect ?? "";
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
        SetText(costLabel, forkCopy ? card.closes ?? "" : cost);
        costLabel.color = forkCopy ? GMMenuStyle.Brass : CardInk.Negative;
        SetText(skillStatsLabel, skillBlock ? StatRows(rows) : "");
        if (skillBlock && card.kind == CardKind.SkillLevel && (summary.StartsWith("+") || summary.StartsWith("-")))
            SetText(subtitleLabel, "");
        if (!skillBlock && !passive && sentence.Length == 0 && cost.Length == 0 && rows.Count > 0) sentence = StatRows(rows);
        SetText(effectLabel, passive ? "" : sentence);
        if (passive) LayoutPassiveCopy(rows, sentence, Plain(card.subtitle));
        else if (skillBlock) LayoutSkillCopy(hasDomain, extraPipHeight);
        else if (forkCopy) LayoutForkCopy(extraPipHeight);
        else LayoutCopy(hasDomain, extraPipHeight);
        domainChip.gameObject.SetActive(hasDomain);
        if (hasDomain)
        {
            domainIcon.sprite = GMUIStyle.DomainIcon(card.domain);
            domainIcon.color = footerLabel.color = passive ?
                card.domain == Domain.Blood ? CardInk.Bronze : GMMenuStyle.DomainInk(card.domain) : lightInk;
            footerLabel.text = GMUIStyle.DomainName(card.domain).ToUpperInvariant();
        }
        hovered = focused = false;
        ResetFaceMotion();
    }

    // UI redesign (2026-12-09): the 364 × 506 leather face is centred in the existing picker slot.
    void BuildPassiveFace(GMCard template)
    {
        var style = ironStyle;
        passiveGlow = style.Dress(face, Piece.Glow, -52, -54, 504, 646, Color.clear, stretch: true);
        passiveGlow.transform.SetAsFirstSibling();
        var sprite = template.emblems != null && template.emblems.Length > 5 ? template.emblems[5] : null;
        emblem = GMMenuStyle.Picture(face, sprite, 95, 39, 210, 210, A(CardInk.Parchment, .14f));
        emblem.transform.SetSiblingIndex(socket.GetSiblingIndex());

        passiveKind = GMMenuStyle.Node(face, "Passive kind plate", 92, 6, 216, 42);
        style.CardPlate(passiveKind, Piece.CardKindFrame, new Color32(13, 21, 19, 255),
            new Color32(184, 184, 184, 255), 3, 14f, CardInk.Grain);
        var tag = style.Label(passiveKind, "PASSIVE", 0, 0, 216, 42, color: CardInk.Parchment, center: true);
        tag.fontSize = 21;
        tag.characterSpacing = 1;
        passiveRule = GMMenuStyle.Picture(face, style.DressingSprite(Piece.CardRule), 52, 274, 296, 14,
            CardInk.Bronze).rectTransform;
        passiveRule.GetComponent<Image>().preserveAspect = false;
        const float statsTop = 300, statsHeight = DomainChipTop - statsTop - 34;
        passiveStats = GMMenuStyle.Node(face, "Passive stat plate", 52, statsTop, 296, statsHeight);
        style.CardPlate(passiveStats, Piece.CardStatFrame, new Color32(18, 21, 26, 255), Color.white, 5, 8.33f, CardInk.Grain);
        numberValue = style.Label(passiveStats, "", 10, 12, 276, 54, 56, CardInk.Positive, center: true, name: "Value");
        numberLabel = style.Label(passiveStats, "", 10, 67, 276, 44, color: CardInk.Parchment, center: true, name: "Stat");
        passiveCopy = style.Label(passiveStats, "", 14, 12, 268, statsHeight - 24, color: CardInk.Parchment, center: true, name: "Effect");
        var foot = style.Label(face, "Always on", 52, statsTop + statsHeight + 3, 296, 26, color: CardInk.Muted, center: true);
        foot.gameObject.SetActive(false);
        passiveFoot = foot;
        foot.fontSize = 18;
        foot.characterSpacing = 1;
    }

    void PaintPassiveParts(bool passive)
    {
        passiveKind.gameObject.SetActive(passive);
        passiveRule.gameObject.SetActive(passive);
        passiveStats.gameObject.SetActive(passive);
        passiveFoot.gameObject.SetActive(passive);
        passiveGlow.enabled = passive;
        emblem.enabled = passive && emblem.sprite;
        var inset = passive ? new Vector2(6, 5) : Vector2.zero;
        frame.rectTransform.offsetMin = frameLight.rectTransform.offsetMin = sheenMask.rectTransform.offsetMin = inset;
        frame.rectTransform.offsetMax = frameLight.rectTransform.offsetMax = sheenMask.rectTransform.offsetMax = -inset;
        faceSweepClip.SetSiblingIndex(passive ? leatherField.GetSiblingIndex() + 1 : activeSweepLayer);
    }

    void LayoutPassiveCopy(List<GMStatLine> rows, string sentence, string summary)
    {
        GMBuildSheet.TL(titleLabel.rectTransform, 34, 222, 332, 44);
        FitPassive(titleLabel, 31, 20, wrap: false);
        bool single = rows.Count == 1;
        string value = single ? PassiveValue(rows[0]) : "";
        SetText(numberValue, value.Replace(", ", "\n"));
        FitPassive(numberValue, value.Contains(", ") ? 28 : 56, 20, wrap: true);
        SetText(numberLabel, single ? rows[0].label : "");
        FitPassive(numberLabel, 23, 16, wrap: true);
        string copy = sentence;
        if (rows.Count > 1)
            copy = string.Join("\n", rows.ConvertAll(row => (PassiveValue(row) + " " + row.label).Trim()));
        else if (copy.Length == 0)
            copy = summary;
        SetText(passiveCopy, single ? "" : copy);
        FitPassive(passiveCopy, rows.Count > 1 ? 28 : 22, 14, wrap: true);
    }

    static string PassiveValue(GMStatLine row) => Plain(string.IsNullOrEmpty(row.next) ? row.now : row.next);

    static void FitPassive(TMP_Text text, float max, float min, bool wrap)
    {
        text.fontSize = text.fontSizeMax = max;
        text.fontSizeMin = min;
        text.enableAutoSizing = true;
        text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
    }

    static Color LeatherTint(Domain? domain) => domain switch
    {
        Domain.Frost => new Color32(38, 78, 110, 255),
        Domain.Hex => new Color32(74, 48, 112, 255),
        Domain.Blood => new Color32(104, 38, 62, 255),
        Domain.Bone => new Color32(104, 86, 54, 255),
        _ => new Color32(86, 66, 44, 255)
    };

    void RestoreRegularTypography()
    {
        Restore(titleLabel, 32);
        Restore(subtitleLabel, GMMenuStyle.CaptionSize);
        Restore(effectLabel, GMMenuStyle.CaptionSize);
        Restore(costLabel, GMMenuStyle.CaptionSize);

        static void Restore(TMP_Text text, float size)
        {
            text.enableAutoSizing = false;
            text.fontSize = size;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
        }
    }

    void LayoutSkillCopy(bool hasDomain, float extraPipHeight)
    {
        // A 16-unit gap is 12 screen pixels on the 1440-wide canvas.
        const float gap = 16, inset = 42, width = FaceWidth - 2 * inset;
        float top = levelPipsNode.gameObject.activeSelf ? 171 + extraPipHeight + gap : 152 + gap;
        Fit(titleLabel, top, 30, 30, 18);
        top += 30 + gap;
        if (subtitleLabel.gameObject.activeSelf)
        {
            Fit(subtitleLabel, top, 23, 21, 15);
            top += 23 + gap;
        }
        GMBuildSheet.TL(cardRule, 0, top, FaceWidth, 16);
        top += 16 + gap;
        float bottom = hasDomain ? DomainChipTop - gap : FaceHeight - inset;
        if (costLabel.gameObject.activeSelf)
        {
            bottom -= 28;
            Fit(costLabel, bottom, 28, 21, 14);
            bottom -= gap;
        }
        if (effectLabel.gameObject.activeSelf)
        {
            // Reserve room for every stat before assigning the description its wrapped height.
            float available = bottom - top - gap;
            float description, stats;
            int size = 18;
            do
            {
                description = Measure(effectLabel, size);
                stats = Measure(skillStatsLabel, size);
                if (description + stats <= available || size == 12) break;
                size--;
            } while (true);
            float height = Mathf.Min(description, available * description / (description + stats));
            Fit(effectLabel, top, height, 20, 12, true);
            top += height + gap;
        }
        Fit(skillStatsLabel, top, bottom - top, 21, 12, true);

        static float Measure(TMP_Text label, float size)
        {
            label.enableAutoSizing = false;
            label.fontSize = size;
            label.textWrappingMode = TextWrappingModes.Normal;
            return Mathf.Ceil(label.GetPreferredValues(label.text, width, Mathf.Infinity).y) + 2;
        }

        static void Fit(TMP_Text label, float y, float height, float max, float min, bool wrap = false)
        {
            GMBuildSheet.TL(label.rectTransform, inset, y, width, height);
            label.fontSize = label.fontSizeMax = max;
            label.fontSizeMin = min;
            label.enableAutoSizing = true;
            label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
        }
    }

    void LayoutForkCopy(float extraPipHeight)
    {
        GMBuildSheet.TL(cardRule, 0, 306, FaceWidth, 16);
        Fit(titleLabel, 213 + extraPipHeight, 57 - extraPipHeight, 32, 23, wrap: false);
        Fit(subtitleLabel, 270, 34, 26, 19, wrap: false);
        Fit(effectLabel, 323, 143, 28, 20, wrap: true);
        Fit(costLabel, 471, 40, 24, 18, wrap: false);

        static void Fit(TMP_Text label, float top, float height, float max, float min, bool wrap)
        {
            PlaceCopy(label, top, height);
            label.fontSizeMax = max;
            label.fontSizeMin = min;
            label.enableAutoSizing = true;
            label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Truncate;
        }
    }

    void LayoutCopy(bool hasDomain, float extraPipHeight)
    {
        const float minDividerTop = 321;
        float nameTop = 231 + extraPipHeight;
        float bottom = hasDomain ? DomainChipTop - 6 : 504;
        float nameHeight, summaryHeight, costHeight, effectHeight, dividerTop;
        for (int reduction = 0; ; reduction++)
        {
            titleLabel.fontSize = 32 - reduction;
            subtitleLabel.fontSize = costLabel.fontSize = effectLabel.fontSize = Mathf.Max(17, GMMenuStyle.CaptionSize - reduction);
            nameHeight = CopyHeight(titleLabel);
            summaryHeight = CopyHeight(subtitleLabel);
            costHeight = CopyHeight(costLabel);
            effectHeight = CopyHeight(effectLabel);
            dividerTop = Mathf.Max(minDividerTop, nameTop + nameHeight + summaryHeight + 4);
            if (dividerTop + 22 + costHeight + effectHeight <= bottom || reduction == 10) break;
        }

        dividerTop = Mathf.Min(dividerTop, bottom - 22 - Mathf.Min(costHeight + effectHeight, 64));
        PlacePair(titleLabel, subtitleLabel, nameTop, dividerTop - 4, nameHeight, summaryHeight);
        GMBuildSheet.TL(cardRule, 0, dividerTop, FaceWidth, 16);
        float top = dividerTop + 22;
        top += Mathf.Max(0, (bottom - top - costHeight - effectHeight) * .5f);
        PlacePair(costLabel, effectLabel, top, bottom, costHeight, effectHeight);

        static void PlacePair(TMP_Text first, TMP_Text second, float top, float bottom, float firstHeight, float secondHeight)
        {
            float total = firstHeight + secondHeight;
            float scale = total > bottom - top ? (bottom - top) / total : 1;
            PlaceCopy(first, top, firstHeight * scale);
            PlaceCopy(second, top + firstHeight * scale, secondHeight * scale);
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
        for (int i = 0; i < lines.Length; i++) lines[i] = rows[i].label + "  " + GMMenuStyle.StatValue(rows[i], CardInk.Muted, CardInk.Positive);
        return string.Join("\n", lines);
    }

    static void SetText(TMP_Text label, string value)
    {
        label.text = value;
        label.gameObject.SetActive(!string.IsNullOrWhiteSpace(value));
    }

    float SetPips(CardView card)
    {
        bool upgrade = card.kind is CardKind.SkillLevel or CardKind.Mastery or CardKind.Evolution or CardKind.Fork or CardKind.Side;
        var skill = upgrade ? GM.I?.campaign?.build?.Owned(card.skillId) : null;
        levelPipsNode.gameObject.SetActive(skill != null);
        previewPip = -1;
        if (skill == null) return 0f;
        previewPip = skill.UpgradeCount;
        int count = previewPip + 1;
        const float size = 14f;
        var layout = new GMSkillPipLayout(count, TextWidth, size, 18f, size);
        float top = (size - layout.Size) / 2f;
        Color filled = GMSkillPipRow.Filled(skill.evolved, CardInk.Gold);
        while (facePips.Count < count)
            facePips.Add(ironStyle.Dress(levelPipsNode, Piece.Pip, 0, 0, size, size, CardInk.Gold));
        for (int i = 0; i < facePips.Count; i++)
        {
            var pip = facePips[i];
            pip.gameObject.SetActive(i < count);
            if (i >= count) continue;
            GMBuildSheet.TL(pip.rectTransform, TextInset + layout.CenterX(i) - layout.Size / 2f,
                top + layout.CenterYOffset(i), layout.Size, layout.Size);
            pip.color = i == previewPip ? CardInk.Gold : filled;
        }
        return Mathf.Max(0f, top + layout.CenterYOffset(previewPip) + layout.Size - size);
    }
}
