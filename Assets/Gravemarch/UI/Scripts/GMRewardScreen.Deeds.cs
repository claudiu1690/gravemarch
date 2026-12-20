using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuDressingArt;
using static GMMenuStyle;
using DeedArt = GMDeedsArt.Art;

/// Deeds + Setups A7 (18 Dec): the reward screen's DEEDS DONE page (docs/briefs/deeds_visuals/pieces_b.png, pieces.py
/// reward "b") and a setup's New look page. After a battle in which Deeds were done, the spoils go Rune, Skill, DEEDS
/// DONE, then a New look page for each banner this battle filled (the setup's own look is worn from the next march begun
/// with it), then the Lord's New look. The DEEDS DONE page lists the Deeds (up to three large rows, compact rows past
/// that) and, when one opened a setup, a NEW SETUP half: what it puts in hand, its sentence, and its look under a lock
/// until the whole banner is done. No key hints; the only control is Continue.
internal sealed partial class GMRewardScreen
{
    internal const int DeedsPage = 5;
    static readonly Color DeedRowFill = GMDeedsScreen.Hex("#161a20"), DimLook = new(.5f, .5f, .53f, 1f);

    GMDeedsNews news;
    readonly List<SetupDef> setupLooks = new();
    bool deedsPending, skillDone, lookShown;

    static HeroLook CampaignLook => GM.I && GM.I.campaign != null ? GM.I.campaign.look : new HeroLook();
    static int LookIndex => GM.I && GM.I.campaign != null ? GM.I.campaign.KnightLookIndex : 0;

    SetupDef TakeSetupLook()
    {
        var setup = setupLooks[0];
        setupLooks.RemoveAt(0);
        return setup;
    }

    // ------------------------------------------------------------------ DEEDS DONE

    void ShowDeeds()
    {
        deedsPending = false;
        OpenPage(DeedsPage, "Deeds done", SpoilsSize);
        TitlePlate("DEEDS DONE", 44, 26, 520, 68, 42, GMDeedsArt.Get(DeedArt.Trophy), Gold);
        if (reward?.territory != null)
            DeedText(page, $"{reward.territory.Name} · {GMMapWords.BattleProgress(MarchRun.Stage + 1)}", 590, 26, 640, 68, 24, Muted);
        Divider(page, 44, 104, SpoilsSize.x - 88, 16, Bronze);

        var opened = news.opened.Count > 0 ? news.opened[0].setup : null;
        bool half = opened != null;
        // The Deeds that opened a setup first, then the rest as they were done.
        var rows = news.deeds.Where(d => news.Opens(d) != null).Concat(news.deeds.Where(d => news.Opens(d) == null)).ToList();
        int columns = half ? 1 : 2;
        bool compact = rows.Count > 3 * columns;
        int perColumn = compact ? half ? 6 : 5 : 3;
        rows = rows.Take(perColumn * columns).ToList();
        for (int i = 0; i < rows.Count; i++)
        {
            int column = i / perColumn, place = i % perColumn;
            DeedRow(rows[i], 44 + 782 * column, 132 + place * (compact ? 100 : 190), compact, news.Opens(rows[i]));
        }
        if (half) NewSetup(opened, news.hero);

        int index = Choice("Continue", page, 1246, 710, 330, 56, 26, 0, Continue);
        cancel = () => Submit(index);
        SetFocus(index);
    }

    /// One Deed: its lit seal in its Domain colour, its sentence, and under it the setup it opened (gold) or "Seal".
    void DeedRow(DeedDef deed, float x, float y, bool compact, SetupDef opens)
    {
        const float Width = 750;
        float height = compact ? 92 : 176, seal = compact ? 68 : 110, tx = compact ? 100 : 146, tw = Width - tx - 24;
        var row = GMDeedsScreen.Block(page, deed.Id, x, y, Width, height, DeedRowFill);
        GMDeedsScreen.Seal(row, compact ? 50 : 72, height / 2, seal, GMDeedsNews.WardOf(deed), GMDeedsScreen.SealState.Lit);
        var sentence = DeedText(row, deed.Sentence, tx, 0, tw, 40, compact ? 24 : 26, Parchment, wrap: true);
        float sentenceHeight = Mathf.Ceil(sentence.GetPreferredValues(deed.Sentence, tw, 9999).y) + 2;
        var under = DeedText(row, opens != null ? "Loadout: " + opens.Name : "Seal", tx, 0, tw, 30, 24, opens != null ? Gold : Muted);
        float total = sentenceHeight + 4 + 30;
        if (total > height - 8)
        {
            // A long sentence in a compact row: the sentence keeps the row, the note under it goes.
            under.gameObject.SetActive(false);
            total = sentenceHeight;
        }
        float top = Mathf.Max(4, (height - total) / 2);
        GMBuildSheet.TL(sentence.rectTransform, tx, top, tw, sentenceHeight);
        GMBuildSheet.TL(under.rectTransform, tx, top + sentenceHeight + 4, tw, 30);
    }

    /// The NEW SETUP half (x 826 to 1576): the setup's look (locked until its banner is full), and in the text column its
    /// name, what it puts in hand and its sentence (a rule setup: its rule).
    void NewSetup(SetupDef setup, string hero)
    {
        var ward = setup.HasDomain ? GMDeedsScreen.WardOf(setup.Domain) : GMDeedsScreen.Ward.None;
        var colours = GMDeedsScreen.Colours(ward);
        const float tx = 1180, tw = 372;
        if (setup.HasDomain) SetupLookPreview(setup, hero, colours);
        else GMDeedsScreen.Badge(page, GMDeedsScreen.SetupIcon(hero, setup), 900, 200, 200, colours.seal);

        DeedText(page, "NEW LOADOUT", tx, 150, tw, 32, 26, Gold).characterSpacing = 2;
        var name = DeedText(page, setup.Name.ToUpperInvariant(), tx, 184, tw, 60, 48, Parchment, heading: true);
        name.characterSpacing = 1;
        GMDeedsScreen.FitHeading(name, 30);
        if (setup.HasDomain)
        {
            Cap("YOU BEGIN WITH", tx, 260, tw, Bronze, Bronze);
            var glow = GMDeedsScreen.Img(page, DeedArt.Glow, tx - 24, 278, 108, 108, WithAlpha(colours.ink, .25f));
            glow.preserveAspect = false;
            GMDeedsScreen.Badge(page, GMDeedsScreen.SetupIcon(hero, setup), tx, 302, 60, colours.seal);
            var skill = DeedText(page, DeedsCatalogue.SkillTitle(setup.StarterId), tx + 72, 302, tw - 72, 60, 32, Parchment, heading: true);
            GMDeedsScreen.FitHeading(skill, 24);
            Cap(Setups.SentenceHeading(setup), tx, 376, tw, colours.ink, colours.ink);
            Sentence(Setups.Sentence(setup), tx, 410, tw, 152, Parchment);
        }
        else
        {
            Cap("THE RULE", tx, 260, tw, Bronze, Bronze);
            Sentence(Setups.RuleSentence(setup), tx, 296, tw, 266, Parchment);
        }
        GMDeedsScreen.Img(page, DeedArt.Line, tx, 576, tw, 14, WithAlpha(Bronze, .85f), scale: .22f);
        Sentence("Choose it when you start a march.", tx, 596, tw, 64, Muted);
    }

    /// The setup's look on its cloth, dimmed under a lock while the banner is not full, with the banner's count and what
    /// opens it.
    void SetupLookPreview(SetupDef setup, string hero, GMDeedsScreen.Palette colours)
    {
        const float px = 850, py = 150, pw = 300, ph = 280;
        bool sorcerer = hero == DeedsCatalogue.Sorcerer;
        var banner = DeedsCatalogue.Banner(hero, setup.Domain).ToList();
        int got = banner.Count(d => DeedsStore.IsDone(d.Id)), of = Mathf.Max(1, banner.Count);
        bool full = Setups.BannerFull(hero, setup);

        var flag = GMDeedsScreen.Img(page, DeedArt.Flag, px, py, pw, ph, colours.cloth);
        flag.preserveAspect = false;
        var portrait = portraits[0] = new RenderTexture((int)(pw - 60) * 2, (int)(ph - 30) * 2, 24, RenderTextureFormat.ARGB32)
            { name = "New setup look portrait", antiAliasing = 4 };
        portrait.Create();
        var figure = figures[0] = HeroPreview.Create(CampaignLook, portrait, 180);
        figure.DressForSetup(sorcerer, LookIndex, setup.Id, RuneBook.Socketed(0), RuneBook.Socketed(1));
        figure.cam.orthographic = true;
        figure.cam.orthographicSize = 1.36f;
        figure.rotating = false;
        var picture = Node(page, "New setup look", px + 30, py + 14, pw - 60, ph - 30).gameObject.AddComponent<RawImage>();
        picture.texture = portrait;
        picture.color = full ? Color.white : DimLook;
        picture.raycastTarget = false;
        if (!full)
        {
            GMDeedsScreen.Img(page, DeedArt.Glow, px + pw - 122, py - 8, 120, 120, new Color(0, 0, 0, .6f)).preserveAspect = false;
            GMDeedsScreen.Img(page, DeedArt.Lock, px + pw - 90, py + 24, 56, 56, Muted);
        }

        float ty = py + ph + 14;
        GMDeedsScreen.Img(page, colours.icon, px + 2, ty + 3, 28, 28, colours.ink);
        DeedText(page, $"{setup.Domain} Paths", px + 38, ty, 170, 34, 24, colours.ink);
        DeedText(page, $"{got} of {of}", px + pw - 110, ty, 110, 34, 24, Gold).alignment = TextAlignmentOptions.MidlineRight;
        GMDeedsScreen.Bar(page, px + 4, ty + 42, pw - 8, 16, got / (float)of, colours.ink);
        if (full)
        {
            Sentence($"Worn when you begin a march as {setup.Name}.", px, ty + 70, pw, 96, Parchment);
            return;
        }
        float used = Sentence($"Finish every {setup.Domain} Path with the {DeedsCatalogue.HeroName(hero)}.", px, ty + 70, pw, 64, Parchment);
        Sentence("Until then you wear your own armour.", px, ty + 70 + Mathf.Max(used, 0) + 8, pw, 64, Muted);
    }

    // ------------------------------------------------------------------ a setup's New look

    /// The banner this battle filled: its setup's own look, beside the look worn now. One Continue.
    void ShowSetupLook(SetupDef setup)
    {
        int worn = LookIndex;
        string newName = (SetupLooks.Name(setup.Id) ?? setup.Name).ToUpperInvariant();
        string oldName = KnightLooks.NameOf(worn, IsSorcerer).ToUpperInvariant();
        string title = $"NEW LOOK · {newName}";
        OpenPage(3, title, Large);
        var titlePlate = style.DressedTitle(page, title, 54, 25, 852, 76, Piece.Helmet, Gold);
        var titleLabel = titlePlate.GetComponentInChildren<TMP_Text>();
        var glyph = (RectTransform)titlePlate.GetChild(titlePlate.childCount - 1);
        float titleWidth = Mathf.Ceil(titleLabel.GetPreferredValues(title).x) + 8 + 2 * TextPadding + IconGap + glyph.rect.width;
        if (titleWidth > titlePlate.rect.width)
        {
            titlePlate.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, titleWidth);
            LayoutIconLabel(titlePlate, titleLabel, glyph, IconGap);
        }
        titleLabel.enableAutoSizing = false;
        style.BrassRule(page, Large.x / 2, 112, 1692, 18);
        BuildFigure(0, worn, 250, 133, 440, 637);
        BuildFigure(1, worn, 900, 118, 560, 682, setup.Id);
        style.Dress(page, Piece.RightArrow, 751, 389, 90, 90, Gold);
        style.Label(page, $"NOW: {oldName}", 250, 775, 440, 42, 27, Muted, center: true);
        style.Label(page, $"NEW: {newName}", 900, 801, 560, 39, 27, Gold, center: true);
        style.Label(page, $"Worn when you begin a march as {setup.Name}.", 425, 838, 950, 37, 27, Parchment, center: true);
        LookChoice("Continue", (Large.x - 420) / 2, Continue);
        cancel = Continue;
        selection = style.SelectionMark(page, 420, 64, false);
        SetFocus(0);
    }

    // ------------------------------------------------------------------ text at its own size (24 px and up, no shrinking)

    TMP_Text DeedText(Transform parent, string text, float x, float y, float w, float h, float size, Color ink,
        bool heading = false, bool wrap = false)
    {
        var label = style.Label(parent, text, x, y, w, h, size, ink, heading: heading);
        label.enableAutoSizing = false;
        label.fontSize = label.fontSizeMax = Mathf.Max(24, size);
        label.alignment = wrap ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        return label;
    }

    /// A wrapped sentence fitted to its height; left out (returns -1) when it would need more than max.
    float Sentence(string text, float x, float y, float w, float max, Color ink)
    {
        if (string.IsNullOrEmpty(text)) return -1;
        var label = DeedText(page, text, x, y, w, 30, 24, ink, wrap: true);
        float used = GMDeedsScreen.Flow(label, max);
        if (used < 0) label.gameObject.SetActive(false);
        return used;
    }

    /// A section caption: its words, a small diamond and a rule to the column's end.
    void Cap(string text, float x, float y, float w, Color ink, Color ruleInk)
    {
        var label = DeedText(page, text, x, y, w, 28, 24, ink);
        label.characterSpacing = 1;
        float textWidth = Mathf.Ceil(label.GetPreferredValues(text).x) + 12;
        label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, textWidth);
        GMDeedsScreen.Img(page, DeedArt.Pip, x + textWidth + 4, y + 9, 10, 10, ruleInk);
        GMDeedsScreen.Img(page, DeedArt.Line, x + textWidth + 26, y + 7, Mathf.Max(20, w - textWidth - 26), 14,
            WithAlpha(ruleInk, .85f), scale: .22f);
    }

#if GM_DEBUG || DEVELOPMENT_BUILD
    // ------------------------------------------------------------------ audits (-rewardaudit)

    /// The DEEDS DONE page for this news, built on host (a 1920 x 1080 node) as the march shows it after a battle.
    internal static GMRewardScreen AuditDeeds(RectTransform host, GMDeedsNews shown)
    {
        var screen = AuditModal(host);
        screen.news = shown;
        screen.deedsPending = true;
        screen.ShowDeeds();
        return screen;
    }

    /// A setup's New look page on host.
    internal static GMRewardScreen AuditSetupLook(RectTransform host, SetupDef setup)
    {
        var screen = AuditModal(host);
        screen.ShowSetupLook(setup);
        return screen;
    }

    static GMRewardScreen AuditModal(RectTransform host)
    {
        var modal = Node(host, "March reward (audit)", 0, 0, 0, 0);
        Stretch(modal);
        var screen = modal.gameObject.AddComponent<GMRewardScreen>();
        screen.style = new GMMenuStyle(GMUIRoot.Instance);
        screen.shade = modal;
        screen.scrim = Layer(modal, null, Color.clear);
        screen.scrim.raycastTarget = true;
        Layer(modal, Sprite(GMRewardScreenArt.Art.Vignette), new Color(0, 0, 0, .6f));
        screen.skillDone = screen.lookShown = true;
        return screen;
    }

    /// The page order after a battle that brought a rune, a skill, Deeds, a filled banner and a Lord look: the pages
    /// Continue opens, in turn (no page is built).
    internal static string AuditOrder()
    {
        var screen = new GameObject("Reward order (audit)").AddComponent<GMRewardScreen>();
        var trail = new List<string>();
        try
        {
            screen.reward = new MarchReward { skillOffers = new CardView[1], lookIndex = 0 };
            screen.runePending = true;
            screen.deedsPending = true;
            if (Setups.For(DeedsCatalogue.Knight).FirstOrDefault(s => s.HasDomain) is SetupDef setup) screen.setupLooks.Add(setup);
            for (int guard = 0; guard < 8; guard++)
            {
                var step = screen.NextStep();
                if (step == RewardStep.Done) break;
                trail.Add(step.ToString());
                // What showing each page settles (ShowRune's return, FinishSkill, ShowDeeds, the look pages).
                if (step == RewardStep.Rune) screen.runePending = false;
                else if (step == RewardStep.Skill) screen.skillDone = true;
                else if (step == RewardStep.Deeds) screen.deedsPending = false;
                else if (step == RewardStep.SetupLook) screen.TakeSetupLook();
                else screen.lookShown = true;
            }
        }
        finally
        {
            screen.gameObject.SetActive(false);
            Destroy(screen.gameObject);
        }
        return string.Join(" -> ", trail);
    }
#endif
}
