using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI: one level-up card (cards v2, docs/briefs/r17_cards_v2.md, on the owner's pick "option 1").
/// The Domain is the colour of the card (Lit / Body / Edge cloth with grain, wear and the Domain's sigil); the skill's
/// type is the emblem and the icon plate; the kind is the tag at the top; how powerful it is (Common / Rare /
/// Legendary) is the frame metal, the glow, a sheen and embers. Numbers sit in a stat panel that is always drawn.
/// Pop-up and effects run on UNSCALED time (the game is paused on the level-up screen).
public partial class GMCard : MonoBehaviour
{
    /// Kept for old callers: option 1 is the only card look now (option 0 and 2 were removed after the owner's pick).
    public static int BackgroundOption = 1;

    public Button button;
    public Image icon, iconGlow, kindRibbon, domainIcon;
    public TMP_Text kindLabel, titleLabel, subtitleLabel, effectLabel, footerLabel, keyLabel;
    public CanvasGroup group;
    public RectTransform glint;
    public CanvasGroup glintGroup;

    [Header("Cloth")]
    public Image body, litPool, lowerFall, fireLight, wear, emblem, watermark, vignette;
    public Sprite[] emblems = new Sprite[6];      // Strike, Projectile, Zone, Summon, Ward, Passive
    public Sprite[] sigils = new Sprite[7];       // Domain order (Bone, Frost, Hex, Ash, Blood, Iron), then no Domain
    public Image plateBack, plateFrame;
    public Sprite[] plateBacks = new Sprite[6], plateFrames = new Sprite[6];
    public float[] plateTurns = new float[6];
    public Sprite neutralIcon;
    [Header("Round 21: altar pacts and the guard call (GameState.ChoiceKind set)")]
    public Sprite iconBlood, iconDue, iconWalk, iconGuard, iconSleep;
    bool choice;
    Vector2 effectSize;
    public Image brackets;

    [Header("Frame and rarity")]
    public Image frame, frameShadow;
    public Sprite[] frames = new Sprite[3], frameShadows = new Sprite[3];   // Common, Rare, Legendary
    public float[] frameMult = new float[3];
    public Vector4[] frameOffsets = new Vector4[3];                         // left, bottom, right, top (units beyond the card)
    public Image[] innerRule = new Image[0];
    public Image crown, footPiece, flankLeft, flankRight;
    public Image ribbonGradient, ribbonRule;
    public Image glowRare, glowOuter, glowInner, sheen, flash;
    public Image sheenMask;                     // a copy of the frame used as a stencil, so the sheen only lights the metal
    public Image[] embers = new Image[0];
    public Image domainRowPlate, domainRowRule;
    public Image divider;

    [Header("Numbers")]
    public RectTransform statPanel;
    public Image statFill, statRim;
    public Image[] statRules = new Image[0];
    public TMP_Text[] statLabels = new TMP_Text[0], statValues = new TMP_Text[0];
    public float panelTopWithSentence = -786f, panelTopNoSentence = -642f, panelBottom = -1060f;

    int index, rarity;
    bool homeSet;
    Vector2 home, ribbonSize;
    float animT;
    Color accent;

    static Color Hex(int rgb, float a = 1f) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a); }
    static Color A(Color c, float a) { return new Color(c.r, c.g, c.b, a); }

    // The seam used existing generic icon keys. Bind the new art once for every card, belt and sheet consumer.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void BindSkillIcons()
    {
        foreach (var def in Gravemarch.Core.BuildData.Skills)
            if (Gravemarch.Core.Library.Icon("skill." + def.id)) def.icon = "skill." + def.id;
    }

    public static string CardTag(CardView c)
    {
        if (string.IsNullOrEmpty(GameState.ChoiceKind) && c.kind == CardKind.Mastery)
        {
            var def = Gravemarch.Core.BuildData.Skills.Find(s => s.name == c.title);
            if (def != null && Gravemarch.Core.SkillTracks.Defs.TryGetValue(def.id, out var tracks) &&
                !string.IsNullOrEmpty(tracks.capstone) && tracks.capstone == c.subtitle) return "CAPSTONE";
        }
        return GMSkillStats.Tag(c);
    }

    public void Set(CardView c, int i)
    {
        index = i;
        gameObject.SetActive(c != null);
        if (c == null) return;
        if (ironStyle != null) { SetIron(c); return; }
        string tag = CardTag(c);
        // a choice (the altar's pacts, the guard call) is not a Domain card: no Domain colour, icon or foot band
        choice = !string.IsNullOrEmpty(GameState.ChoiceKind);
        bool neutral = choice || GMSkillStats.Neutral(c);
        rarity = GMSkillStats.Rarity(c);
        accent = neutral ? GMUIStyle.NeutralAccent : GMUIStyle.DomainColor(c.domain);
        var kc = GMUIStyle.TagColor(tag == "CAPSTONE" ? "MASTERY" : tag);
        bool boon = tag == "BOON";

        if (titleLabel) { titleLabel.text = c.title ?? ""; titleLabel.color = rarity == 2 ? Hex(0xFFE6A8) : Hex(0xFFF6E4); }
        if (subtitleLabel) subtitleLabel.text = GMUIStyle.NoRanks(GMUIStyle.Plain(c.subtitle));
        string sentence = GMUIStyle.NoRanks(GMUIStyle.Plain(c.effect));
        if (effectLabel) { effectLabel.text = sentence; effectLabel.gameObject.SetActive(sentence.Length > 0); }
        if (footerLabel)
        {
            bool hasDomain = !neutral && tag != "KEYSTONE" && !boon;
            var row = footerLabel.transform.parent.gameObject;
            if (row != gameObject && row.activeSelf != hasDomain) row.SetActive(hasDomain);
            footerLabel.text = hasDomain ? GMUIStyle.DomainName(c.domain) : "";
            footerLabel.color = Color.Lerp(accent, Color.white, 0.5f);
        }
        if (keyLabel) keyLabel.text = (i + 1).ToString();
        if (icon)
        {
            bool own = c.icon != null;
            icon.sprite = own ? c.icon : choice ? ChoiceIcon(c) : neutral && neutralIcon ? neutralIcon : GMUIStyle.DomainIcon(c.domain);
            icon.color = own ? Color.white : accent;
            GMRuleMarkers.ShowLeechDrop(icon, tag == "GIFT" && own && c.icon == Gravemarch.Core.ShrineGifts.Icon(Gravemarch.Core.Gift.Leech));
        }
        if (iconGlow) iconGlow.color = A(accent, iconGlow.color.a);
        if (domainIcon) { domainIcon.sprite = GMUIStyle.DomainIcon(c.domain); domainIcon.color = accent; }

        Cloth(c, tag, neutral);
        Tier(c, tag, kc, neutral);
        SetStats(GMSkillStats.For(c), sentence.Length > 0);
        animT = 0f; Animate(0f);

        if (button)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(Choose);
        }
    }

    void Cloth(CardView c, string tag, bool neutral)
    {
        var lit = GMUIStyle.CardLit(c.domain, neutral);
        var bodyC = GMUIStyle.CardBody(c.domain, neutral);
        var edge = GMUIStyle.CardEdge(c.domain, neutral);
        if (body) body.color = bodyC;
        if (litPool) litPool.color = GameState.ChoiceKind == "gift" ? new Color(.07f, .38f, .38f, .85f) : choice ? new Color(0.56f, 0.08f, 0.13f, 0.85f) : A(lit, rarity == 0 ? 0.85f : 1f);   // the altar's crimson light
        if (lowerFall) lowerFall.color = A(edge, 0.7f);
        if (fireLight) fireLight.gameObject.SetActive(rarity == 2);
        if (wear) wear.color = A(accent, 0.07f);
        int form = tag == "PASSIVE" ? 5 : Mathf.Clamp((int)c.form, 0, 4);
        if (emblem) { emblem.sprite = form < emblems.Length ? emblems[form] : null; emblem.enabled = emblem.sprite != null; emblem.color = A(accent, 0.18f); }
        int di = neutral ? 6 : Mathf.Clamp((int)c.domain, 0, 5);
        if (watermark) { watermark.sprite = di < sigils.Length ? sigils[di] : null; watermark.enabled = watermark.sprite != null; watermark.color = A(accent, 0.09f); }
        if (vignette) vignette.color = A(edge, 0.85f);
        if (plateFrame && form < plateFrames.Length && plateFrames[form] != null)
        {
            plateFrame.sprite = plateFrames[form];
            if (plateBack && form < plateBacks.Length) plateBack.sprite = plateBacks[form];
            var turn = Quaternion.Euler(0, 0, form < plateTurns.Length ? plateTurns[form] : 0f);
            plateFrame.rectTransform.localRotation = turn;
            if (plateBack) plateBack.rectTransform.localRotation = turn;
        }
        if (divider) divider.color = A(accent, 0.75f);
        if (statFill) statFill.color = A(edge, 0.78f);
        if (statRim) statRim.color = A(accent, 0.28f);
        foreach (var r in statRules) if (r) r.color = A(accent, 0.12f);
        if (domainRowPlate) domainRowPlate.color = A(edge, 0.9f);
        if (domainRowRule) domainRowRule.color = A(accent, 0.4f);
    }

    void Tier(CardView c, string tag, Color kc, bool neutral)
    {
        var metal = GMUIStyle.CardMetal(c.domain, neutral);
        int shape = rarity;   // the frame grows with rarity: plate, star corners, studded hooks (owner's pick, variant A)
        if (frame && shape < frames.Length && frames[shape] != null)
        {
            frame.sprite = frames[shape];
            frame.pixelsPerUnitMultiplier = frameMult[shape];
            var o = frameOffsets[shape];
            frame.rectTransform.offsetMin = new Vector2(-o.x, -o.y); frame.rectTransform.offsetMax = new Vector2(o.z, o.w);
            if (frameShadow)
            {
                frameShadow.sprite = frameShadows[shape];
                frameShadow.color = new Color(0.02f, 0.012f, 0.04f, 0.85f);
                frameShadow.pixelsPerUnitMultiplier = frameMult[shape];
                frameShadow.rectTransform.offsetMin = new Vector2(-o.x, -o.y - 10f); frameShadow.rectTransform.offsetMax = new Vector2(o.z, o.w - 10f);
            }
        }
        if (sheenMask && frame)
        {
            sheenMask.sprite = frame.sprite; sheenMask.pixelsPerUnitMultiplier = frame.pixelsPerUnitMultiplier;
            sheenMask.rectTransform.offsetMin = frame.rectTransform.offsetMin; sheenMask.rectTransform.offsetMax = frame.rectTransform.offsetMax;
            sheenMask.gameObject.SetActive(rarity == 2);
        }
        if (frame) frame.color = choice || rarity == 2 ? GMUIStyle.EmberGold : rarity == 1 ? metal : new Color(metal.r * 0.85f, metal.g * 0.85f, metal.b * 0.85f, 1f);
        if (brackets) brackets.color = A(rarity == 2 ? GMUIStyle.EmberGold : metal, 0.55f);
        // the inner rule is Legendary only: on Rare cards it read as a debug outline (lead's review, round 17b)
        var rule = Hex(0xFFE9B8, 0.5f);   // brief 80%: read as a stark white box in the render
        foreach (var r in innerRule) if (r) { r.gameObject.SetActive(rarity == 2); r.color = rule; }
        if (crown) { crown.gameObject.SetActive(rarity == 2); crown.color = GMUIStyle.EmberGold; }
        if (footPiece) { footPiece.gameObject.SetActive(rarity == 2); footPiece.color = GMUIStyle.EmberGold; }
        if (flankLeft) { flankLeft.gameObject.SetActive(rarity == 2); flankLeft.color = GMUIStyle.EmberGold; }
        if (flankRight) { flankRight.gameObject.SetActive(rarity == 2); flankRight.color = GMUIStyle.EmberGold; }
        if (glowRare) { glowRare.gameObject.SetActive(rarity == 1); glowRare.color = A(accent, 0.3f); }
        if (glowOuter) glowOuter.gameObject.SetActive(rarity == 2);
        if (glowInner) glowInner.gameObject.SetActive(rarity == 2);
        if (sheen) sheen.gameObject.SetActive(rarity == 2);
        foreach (var e in embers) if (e) e.gameObject.SetActive(rarity == 2);
        if (flash) flash.gameObject.SetActive(rarity == 2);

        // the tag: Common dark with kind-coloured text and rule; Rare solid kind colour; Legendary wide gold
        if (kindRibbon)
        {
            if (ribbonSize == Vector2.zero) ribbonSize = kindRibbon.rectTransform.sizeDelta;
            kindRibbon.rectTransform.sizeDelta = rarity == 2 ? new Vector2(ribbonSize.x * 1.2f, ribbonSize.y) : ribbonSize;
            kindRibbon.color = rarity == 0 ? Hex(0x140C12, 0.92f) : rarity == 1 ? kc : Hex(0xE0861C);
        }
        if (ribbonGradient) { ribbonGradient.gameObject.SetActive(rarity == 2); ribbonGradient.color = Hex(0xFFD98A); }
        if (ribbonRule)
        {
            bool keystone = tag == "KEYSTONE";
            ribbonRule.gameObject.SetActive(rarity == 0 || keystone);
            ribbonRule.color = keystone ? Hex(0xFF6A3C) : kc;
        }
        if (kindLabel) { kindLabel.text = tag; kindLabel.color = rarity == 0 ? kc : rarity == 1 ? Hex(0x1A1014) : Hex(0x2A1404); }
    }

    /// An icon for an altar pact or a guard choice, by its title (Core's own icon wins when it sends one).
    Sprite ChoiceIcon(CardView c)
    {
        string t = (c.title ?? "").ToLowerInvariant();
        // round 26: a Wager curse shows the same mark as in the HUD once taken (VFX's GMFxArena.Mark, from the curse text)
        if (GameState.ChoiceKind == "wager" && !t.Contains("no wager")) { var m = Gravemarch.FX.GMFxArena.Mark(c.effect); if (m) return m; }
        if (t.Contains("blood")) return iconBlood;
        if (t.Contains("due")) return iconDue;
        if (t.Contains("walk") || t.Contains("no wager")) return iconWalk;
        if (t.Contains("sleep")) return iconSleep;
        if (t.Contains("guard")) return iconGuard;
        return neutralIcon;
    }

    void SetStats(List<GMStatLine> rows, bool hasSentence)
    {
        int n = Mathf.Min(rows.Count, statLabels.Length);
        if (!statPanel) return;
        // no numbers: no empty panel; the sentence takes the space, larger
        if (effectLabel)
        {
            var er = effectLabel.rectTransform;
            if (effectSize == Vector2.zero) effectSize = er.sizeDelta;
            er.sizeDelta = n == 0 ? new Vector2(effectSize.x, 360f) : effectSize;
            effectLabel.fontSize = n == 0 ? 60f : 54f; effectLabel.fontSizeMax = effectLabel.fontSize;
        }
        statPanel.gameObject.SetActive(n > 0);
        if (n == 0) return;
        float top = hasSentence ? panelTopWithSentence : panelTopNoSentence;
        statPanel.anchoredPosition = new Vector2(0, top);
        float h = top - panelBottom;
        statPanel.sizeDelta = new Vector2(statPanel.sizeDelta.x, h);
        float w = statPanel.sizeDelta.x;
        for (int k = 0; k < statLabels.Length; k++)
        {
            bool on = k < n;
            var l = statLabels[k]; var v = k < statValues.Length ? statValues[k] : null;
            if (l) l.gameObject.SetActive(on);
            if (v) v.gameObject.SetActive(on);
            if (!on || !l || !v) continue;
            l.text = rows[k].label; v.text = GMSkillStats.Value(rows[k]);
            if (n == 1)
            {
                // the hero number: the label small on top, the value large under it
                Place(l, 0f, 70f, w - 60f, 60f, TextAlignmentOptions.Center, 44f, Hex(0xB9A88C));
                Place(v, 0f, -30f, w - 60f, 140f, TextAlignmentOptions.Center, 110f, Hex(0xFFF6E4));
                // round 22: a long value ("slows 10% more, lasts 1 s longer -> ...") wraps onto two lines and shrinks to fit
                v.fontSizeMin = 32f; v.textWrappingMode = TMPro.TextWrappingModes.Normal; v.overflowMode = TMPro.TextOverflowModes.Ellipsis;
                v.rectTransform.sizeDelta = new Vector2(w - 60f, 170f);
            }
            else
            {
                float rowH = h / n, y = h * 0.5f - rowH * (k + 0.5f);
                float lf = n == 2 ? 48f : 44f, vf = n == 2 ? 60f : 52f;
                Place(l, -w * 0.5f + 40f + w * 0.21f, y, w * 0.42f, rowH, TextAlignmentOptions.Left, lf, Hex(0xF1E3C2));
                Place(v, w * 0.5f - 40f - w * 0.26f, y, w * 0.52f, rowH, TextAlignmentOptions.Right, vf, Hex(0xFFF6E4));
                v.textWrappingMode = TMPro.TextWrappingModes.NoWrap; v.overflowMode = TMPro.TextOverflowModes.Overflow;
            }
        }
        for (int k = 0; k < statRules.Length; k++)
        {
            if (!statRules[k]) continue;
            bool on = n > 1 && k < n - 1;
            statRules[k].gameObject.SetActive(on);
            if (on) statRules[k].rectTransform.anchoredPosition = new Vector2(0, h * 0.5f - h / n * (k + 1));
        }
    }

    static void Place(TMP_Text t, float x, float y, float w, float h, TextAlignmentOptions al, float size, Color col)
    {
        var r = t.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h);
        t.alignment = al; t.fontSize = size; t.fontSizeMax = size; t.fontSizeMin = size * 0.7f; t.enableAutoSizing = true;
        t.color = col;
    }

    void Update()
    {
        if (rarity == 0) return;
        animT += Time.unscaledDeltaTime;
        Animate(animT);
    }

    /// The living part of Rare and Legendary cards at time t (seconds, unscaled): glow pulse, sheen, embers.
    /// The screenshot harness calls this directly to catch the peak and the low of the pulse.
    public void Animate(float t)
    {
        const float TAU = Mathf.PI * 2f;
        if (rarity == 1 && glowRare)
            glowRare.color = A(accent, Mathf.Lerp(0.22f, 0.38f, 0.5f + 0.5f * Mathf.Sin(TAU * t / 3.2f)));
        if (rarity != 2) return;
        float p = 0.5f + 0.5f * Mathf.Sin(TAU * t / 2.4f);
        if (glowOuter) glowOuter.color = Hex(0xFF9A2E, Mathf.Lerp(0.40f, 0.70f, p));
        if (glowInner) glowInner.color = Hex(0xFFF1D0, Mathf.Lerp(0.35f, 0.55f, p));
        if (sheen)
        {
            float s = Mathf.Repeat(t, 4f) / 0.6f;   // 0..1 during the first 0.6 s of every 4 s
            bool on = s <= 1f;
            sheen.enabled = on;
            if (on)
            {
                sheen.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(-760f, 860f), new Vector2(760f, -860f), s);
                sheen.color = Hex(0xFFE9B8, 0.35f * Mathf.Sin(s * Mathf.PI));
            }
        }
        // embers: each on its own loop, placed from time alone, rising up the sides just outside the card
        for (int i = 0; i < embers.Length; i++)
        {
            var e = embers[i];
            if (!e) continue;
            float phase = (i * 0.618034f) % 1f, life = 2.5f;
            float k = Mathf.Repeat(t / life + phase, 1f);
            bool left = (i & 1) == 0;
            float rnd = (i * 0.754877f) % 1f, speed = 50f + 30f * ((i * 0.37f) % 1f);
            float x = (left ? -1f : 1f) * (514f + 26f * rnd) + Mathf.Sin(t * 1.7f + i) * 6f;
            float y = -560f + 380f * ((i * 0.29f) % 1f) + k * life * speed;
            var rt = e.rectTransform;
            rt.anchoredPosition = new Vector2(x, y);
            float size = 8f + 6f * rnd;
            rt.sizeDelta = new Vector2(size, size);
            var col = k < 0.5f ? Color.Lerp(Hex(0xFFC060), Hex(0xFF5A1E), k * 2f) : Hex(0xFF5A1E);
            col.a = 0.95f * Mathf.Min(1f, k * 8f) * (k < 0.5f ? 1f : 1f - (k - 0.5f) * 2f);
            e.color = col;
        }
    }

    /// t = seconds since this card started to appear (negative: not yet). Rise, scale and fade in, then a glint crosses
    /// the frame. A Legendary lands a touch large (1.05 to 1.0 over 0.35 s) with a white-gold flash.
    /// The landing spot as built (GMUIBuilder.BuildLevelUp). Round 22: the round 21 centring read the card's current
    /// position back as its new home while the pop-up had it 240 units low, so every level-up landed 240 lower.
    public Vector2 layoutHome; public bool hasLayoutHome;

    /// Moves the landing spot sideways only (one, two or three cards centred); the height stays the built one.
    public void PlaceX(float x)
    {
        if (!hasLayoutHome) { layoutHome = homeSet ? home : ((RectTransform)transform).anchoredPosition; hasLayoutHome = true; }
        layoutHome.x = x; home = layoutHome; homeSet = true;
    }

    public void SetAnim(float t)
    {
        var rt = (RectTransform)transform;
        if (hasLayoutHome) { home = layoutHome; homeSet = true; }
        else if (!homeSet) { home = rt.anchoredPosition; homeSet = true; }
        float k = Mathf.Clamp01(t / 0.38f);
        float e = 1f - (1f - k) * (1f - k) * (1f - k);
        if (group) { group.alpha = Mathf.Clamp01(t / 0.2f); group.interactable = k >= 1f; group.blocksRaycasts = k >= 1f; }
        if (ironStyle != null)
        {
            rt.anchoredPosition = home + Vector2.up * ((ironHovered || ironFocused ? 8f : 0f) - 48f * (1f - e));
            return;
        }
        rt.anchoredPosition = home + new Vector2(0f, -240f * (1f - e));
        float scale = Mathf.Lerp(0.82f, 1f, e) + 0.05f * Mathf.Sin(k * Mathf.PI);
        float land = Mathf.Clamp01((t - 0.38f) / 0.35f);
        if (rarity == 2 && t >= 0.38f) scale = Mathf.Lerp(1.05f, 1f, 1f - (1f - land) * (1f - land));
        rt.localScale = Vector3.one * scale;
        if (flash) flash.color = Hex(0xFFF1D0, rarity == 2 && t >= 0.38f ? 0.4f * (1f - land) : 0f);
        float g = Mathf.Clamp01((t - 0.3f) / 0.5f);
        // round 22 (lead): no landing glint across the card; only a Legendary's sheen, on its frame metal, stays
        if (glint) glint.anchoredPosition = new Vector2(Mathf.Lerp(-800f, 800f, g), 0f);
        if (glintGroup) glintGroup.alpha = 0f;
    }

    public int Rarity { get { return rarity; } }

    /// For the sheets: forget the landed position so the card can be placed somewhere else.
    public void ResetHome() { homeSet = false; hasLayoutHome = false; }

    public void Choose() { GameRequests.ChooseCard?.Invoke(index); }
}
