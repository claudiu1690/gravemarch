using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuDressingArt;
using static GMMenuStyle;

internal sealed class GMDomainBanner : MonoBehaviour
{
    const float Width = 178, Height = 640, Gap = 16, Top = 16;
    const float ClothTop = 19, ClothHeight = Height - ClothTop, SpriteInset = -14;
    const float RailTop = 205, RailBottom = 373, RailX = 26;
    const float TextLeft = 44, TextWidth = 124, GemSize = 26;
    const float DropSeconds = .25f, Stagger = .09f, SettleSeconds = .16f;
    const float FillStart = .12f, FillSeconds = .34f, GlintSeconds = .23f;
    const float IdleSway = .5f, FocusSway = 1.65f;
    internal const float CaptureDelay = 3 * Stagger + .65f;

    readonly Gem[] gems = new Gem[3];
    readonly Image[] motes = new Image[4];
    Image[] rewardPips;
    int startingPoints;
    RectTransform hanging, selection, thread;
    CanvasGroup entrance;
    Image sigil, halo;
    Color ink;
    float openedAt, delay, sway;
    bool highlighted;

    internal int Points { get; private set; }
    internal int EarnedRank { get; private set; }
    internal RectTransform Cloth { get; private set; }

    struct Gem
    {
        internal Image glint;
        internal float x, y, start;
    }

    internal static GMDomainBanner Create(GMMenuStyle style, RectTransform pane, int index, int points,
        DominionDef[] bonuses, int earnedRank)
    {
        var rect = Node(pane, Domains[index] + " banner", (Width + Gap) * index, Top, Width, Height);
        var banner = rect.gameObject.AddComponent<GMDomainBanner>();
        banner.Build(style, rect, index, points, bonuses, earnedRank);
        return banner;
    }

    internal static void Create(GMMenuStyle style, RectTransform pane, Domain domain, int before, int after, float x = 83)
    {
        // UI redesign (2026-12-09): let spoils position the existing standard in its narrower column.
        const float rewardWidth = 242;
        var rect = Node(pane, domain + " banner", x, 140, rewardWidth, 560);
        var banner = rect.gameObject.AddComponent<GMDomainBanner>();
        banner.Points = after;
        banner.startingPoints = before;
        banner.ink = GMMapWords.MarchInk(domain);
        banner.openedAt = Time.unscaledTime;
        banner.Cloth = Node(rect, "Banner cloth", 0, ClothTop, rewardWidth, 541);
        Color dye = domain switch
        {
            Domain.Frost => new Color32(31, 83, 141, 255),
            Domain.Hex => new Color32(92, 63, 26, 255),
            Domain.Blood => new Color32(87, 50, 29, 255),
            _ => new Color32(123, 92, 57, 255)
        };
        var cloth = style.Dress(banner.Cloth, Piece.DomainCloth, SpriteInset, 0, rewardWidth - 2 * SpriteInset, 541,
            dye, stretch: true);
        cloth.type = Image.Type.Sliced;
        cloth.pixelsPerUnitMultiplier = 4.5f;
        style.Dress(rect, Piece.DomainChain, 7, 0, rewardWidth - 14, 42, Bronze, stretch: true);
        banner.BuildHead(style, domain);
        banner.halo.color = WithAlpha(banner.ink, .32f);
        banner.sigil.color = WithAlpha(banner.ink, .46f);
        style.Label(banner.Cloth, $"{after} {(after == 1 ? "point" : "points")}", 17, 222, rewardWidth - 34, 48, 30,
            Parchment, center: true);
        banner.rewardPips = new Image[9];
        for (int i = 0; i < banner.rewardPips.Length; i++)
            banner.rewardPips[i] = style.Dress(banner.Cloth, Piece.Pip, 60 + i % 3 * 48, 271 + i / 3 * 30,
                26, 26, WithAlpha(banner.ink, i < before ? 1f : .22f));
    }

    void Build(GMMenuStyle style, RectTransform rect, int index, int points, DominionDef[] bonuses, int earnedRank)
    {
        var domain = Domains[index];
        Points = points;
        EarnedRank = earnedRank;
        ink = DomainInk(domain);
        openedAt = Time.unscaledTime;
        delay = index * Stagger;

        hanging = Node(rect, "Hanging standard", Width / 2, 0, Width, Height);
        hanging.pivot = new Vector2(.5f, 1);
        entrance = hanging.gameObject.AddComponent<CanvasGroup>();
        entrance.alpha = 0;
        entrance.blocksRaycasts = false;

        Cloth = Node(hanging, "Banner cloth", 0, ClothTop, Width, ClothHeight);
        Color tint = domain switch
        {
            Domain.Frost => new Color32(31, 83, 141, 255),
            Domain.Hex => new Color32(80, 46, 128, 255),
            Domain.Blood => new Color32(129, 36, 67, 255),
            _ => new Color32(163, 128, 86, 255)
        };
        var cloth = style.Dress(Cloth, Piece.DomainCloth, SpriteInset, 0, Width - 2 * SpriteInset, ClothHeight,
            WithAlpha(Color.Lerp(tint * .79f, tint, Mathf.Clamp01(points / 9f)), 1), stretch: true);
        // Stretch the straight middle of the authored nine-slice and keep the pointed hem short.
        cloth.type = Image.Type.Sliced;
        cloth.pixelsPerUnitMultiplier = 4.5f;
        style.Dress(hanging, Piece.DomainChain, 7, 0, Width - 14, 42,
            IronTrim, stretch: true);

        for (int i = 0; i < motes.Length; i++)
        {
            float size = 5 + i * 2;
            motes[i] = style.Dress(Cloth, Piece.DomainGlint, 0, 0, size, size, Color.clear, finish: Finish.Additive);
        }

        BuildFocus();
        BuildHead(style, domain);
        var total = style.Label(Cloth, points.ToString(System.Globalization.CultureInfo.InvariantCulture),
            16, 187, Width - 32, 54, 30, Color.Lerp(Parchment, ink, .72f), center: true, name: "Total points");
        total.fontStyle = FontStyles.Bold;
        total.textWrappingMode = TextWrappingModes.NoWrap;
        total.enableAutoSizing = true;
        total.fontSizeMin = CaptionSize;
        total.margin = new Vector4(3, 0, 3, 0);

        Picture(Cloth, null, RailX - 2, RailTop, 4, RailBottom - RailTop, InsetIron);
        thread = Node(Cloth, "Current points", RailX - 6, RailTop, 12, 0);
        var threadGlow = style.Dress(thread, Piece.Glow, 0, 0, 0, 0, WithAlpha(ink, .65f),
            stretch: true, finish: Finish.Additive);
        Stretch(threadGlow.rectTransform);
        var core = Picture(thread, null, 0, 0, 0, 0, WithAlpha(ink, .82f)).rectTransform;
        Stretch(core);
        core.offsetMin = new Vector2(5, 0);
        core.offsetMax = new Vector2(-5, 0);

        bool nextShown = false;
        for (int i = 0; i < Mathf.Min(bonuses.Length, gems.Length); i++)
        {
            var bonus = bonuses[i];
            bool lit = bonus.rank <= earnedRank;
            bool next = !lit && !nextShown;
            nextShown |= next;
            BuildGem(style, domain, bonus, i, lit, next);
        }
    }

    void BuildHead(GMMenuStyle style, Domain domain)
    {
        float centerY = hanging ? 76 : 102, ringSize = hanging ? 96 : 122;
        float width = Cloth.rect.width;
        float centerX = width / 2;
        halo = style.Dress(Cloth, Piece.Glow, centerX - 100, centerY - 100, 200, 200, Color.clear,
            finish: Finish.Additive);
        var wheel = Node(Cloth, "Rotating Domain sigil", centerX, centerY, 170, 170);
        wheel.pivot = new Vector2(.5f, .5f);
        sigil = style.Dress(wheel, Piece.DomainSigilRing, 0, 0, 170, 170, Color.clear, finish: Finish.Additive);

        float x = centerX - ringSize / 2, y = centerY - ringSize / 2;
        style.Dress(Cloth, Piece.DomainRingBack, x, y, ringSize, ringSize, hanging ? InsetIron : new Color32(26, 24, 31, 255));
        Picture(Cloth, GMUIStyle.DomainIcon(domain), centerX - 36, centerY - 36, 72, 72, ink);
        style.Dress(Cloth, Piece.DomainRing, x, y, ringSize, ringSize, hanging ? IronTrim : new Color32(207, 204, 198, 255));

        float titleY = hanging ? 137 : 167;
        float left = hanging ? 16 : 30;
        var title = style.Label(Cloth, domain.ToString().ToUpperInvariant(), left, titleY, width - 2 * left,
            hanging ? 42 : 54, hanging ? 26 : 38, ink,
            center: true, heading: true);
        title.textWrappingMode = TextWrappingModes.NoWrap;
    }

    void BuildFocus()
    {
        // Banner 03 has 48 transparent pixels on either side of its 512 px texture.
        // Its pointed hem ends 28 source pixels above the bottom of the sliced image.
        float inset = SpriteInset + (Width - 2 * SpriteInset) * 48 / 512f;
        float width = Width - 2 * inset;
        float height = ClothHeight - 28 / 4.5f;
        selection = Node(Cloth, "Selected banner", inset, 0, width, height);
        var ink = GMUITheme.Current.Selection;
        Picture(selection, null, 0, 0, 2, height, ink);
        Picture(selection, null, width - 2, 0, 2, height, ink);
        Picture(selection, null, 0, 0, width, 2, ink);
        Picture(selection, null, 0, height - 2, width, 2, ink);
        selection.gameObject.SetActive(false);
    }

    void BuildGem(GMMenuStyle style, Domain domain, DominionDef bonus, int index, bool lit, bool next)
    {
        float x = RailX - GemSize / 2;
        float y = Mathf.Lerp(RailTop, RailBottom, bonus.rank / 9f);
        if (lit)
            style.Dress(Cloth, Piece.Glow, RailX - 37, y - 37, 74, 74, WithAlpha(ink, .68f), finish: Finish.Additive);

        var gem = domain == Domain.Blood ? style.DressingSprite(Piece.DomainGem)
            : style.Art.Stone(System.Array.IndexOf(Domains, domain));
        Picture(Cloth, gem, x, y - GemSize / 2, GemSize, GemSize, WithAlpha(JewelInk(domain), lit ? 1 : .35f));
        if (lit)
        {
            gems[index] = new Gem
            {
                x = RailX - 14, y = y - 19, start = DropSeconds + index * .075f,
                glint = style.Dress(Cloth, Piece.DomainGlint, RailX - 14, y - 19, 26, 26, Color.clear,
                    finish: Finish.Additive)
            };
        }

        var name = style.Label(Cloth, bonus.name, TextLeft, y - 25, TextWidth, 34, 16,
            lit ? Parchment : next ? ink : Muted, name: "Domain bonus name");
        name.margin = new Vector4(3, 0, 3, 0);
        name.lineSpacing = -6;
        if (lit) return;
        int more = bonus.rank - Points;
        var hint = style.Label(Cloth, more == 1 ? "1 more point" : $"{more} more points",
            TextLeft, y + 9, TextWidth, 22, 16, Muted, name: "Next bonus points");
        hint.margin = name.margin;
        hint.textWrappingMode = TextWrappingModes.NoWrap;
    }

    internal void Highlight(bool active)
    {
        highlighted = active;
        selection.gameObject.SetActive(active);
    }

#if GM_DEBUG || (DEBUG && !UNITY_EDITOR && !GM_SANDBOX)
    // Banner 03 has straight sides and no holes in this part of the rendered nine-slice.
    // The alpha gutter and the pointed, cut-out hem are outside the text plate.
    internal static Rect ClothTextArea => Rect.MinMaxRect(8, -600, Width - 8, -6);
    internal bool IsHighlighted => highlighted;
#endif

    void Update()
    {
        if (rewardPips != null)
        {
            int lit = Mathf.Min(Points, startingPoints + Mathf.FloorToInt((Time.unscaledTime - openedAt) / .25f));
            for (int i = startingPoints; i < lit && i < rewardPips.Length; i++)
                rewardPips[i].color = SpriteInk(rewardPips[i].sprite, ink);
            return;
        }
        float elapsed = Time.unscaledTime - openedAt - delay;
        float drop = Mathf.Clamp01(elapsed / DropSeconds);
        float remaining = 1 - drop;
        float settle = Mathf.Clamp01((elapsed - DropSeconds) / SettleSeconds);
        float bob = 5 * Mathf.Sin(settle * Mathf.PI) * (1 - settle);
        hanging.anchoredPosition = new Vector2(Width / 2, 132 * remaining * remaining * remaining - bob);
        entrance.alpha = Mathf.Clamp01(elapsed / .12f);
        sway = Mathf.MoveTowards(sway, highlighted ? FocusSway : IdleSway, 6 * Time.unscaledDeltaTime);
        float phase = elapsed * .65f + delay * 12;
        hanging.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(phase) * sway * drop);

        float fill = Mathf.Clamp01(Points / 9f) * Mathf.Clamp01((elapsed - FillStart) / FillSeconds);
        thread.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, (RailBottom - RailTop) * fill);

        float power = Mathf.Max(fill, EarnedRank / 9f);
        sigil.color = WithAlpha(ink, Mathf.Lerp(.17f, .86f, power));
        halo.color = WithAlpha(ink, Mathf.Lerp(.12f, .5f, power));
        sigil.transform.parent.localRotation = Quaternion.Euler(0, 0, Mathf.Repeat(elapsed * 3, 360));

        for (int i = 0; i < motes.Length; i++)
        {
            float drift = Mathf.Repeat(elapsed / (6 + i * .8f) + i * .31f, 1);
            float x = 20 + i * 41 + 5 * Mathf.Sin(drift * 2 * Mathf.PI + i);
            motes[i].rectTransform.anchoredPosition = new Vector2(x, -Mathf.Lerp(550, 68, drift));
            motes[i].color = WithAlpha(ink, Mathf.Sin(drift * Mathf.PI) * (.2f + .18f * power));
        }
        foreach (var gem in gems)
        {
            if (!gem.glint) continue;
            float age = elapsed - gem.start;
            gem.glint.enabled = age >= 0 && age < GlintSeconds;
            if (!gem.glint.enabled) continue;
            float progress = age / GlintSeconds;
            gem.glint.color = WithAlpha(Color.Lerp(ink, Parchment, .68f), Mathf.Sin(progress * Mathf.PI));
            gem.glint.rectTransform.anchoredPosition = new Vector2(gem.x + 12 * progress, -gem.y + 6 * progress);
        }
    }
}
