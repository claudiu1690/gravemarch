using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuStyle;
using Art = GMDeedsArt.Art;

/// The four pages of the DEEDS screen and the detail panel (style B, design.md section 5).
internal sealed partial class GMDeedsScreen
{
    internal enum Ward { None, Frost, Hex, Blood, Bone }
    internal enum SealState { Lit, Empty, Locked }

    internal struct Palette
    {
        public Color ink, cloth, seal;
        public Art icon;
    }

    static readonly Ward[] Banners = { Ward.None, Ward.Frost, Ward.Hex, Ward.Blood, Ward.Bone };
    const float ColumnStep = 282, ColumnWidth = 272, BlockTop = 420, BlockHeight = 98, BlockStep = 103, CardBottom = 950;

    internal static Palette Colours(Ward ward) => ward switch
    {
        Ward.Frost => new Palette { ink = Hex("#8FD7FF"), seal = Hex("#1d3340"), cloth = Hex("#3d6d86"), icon = Art.IconFrost },
        Ward.Hex => new Palette { ink = Hex("#B18DF7"), seal = Hex("#2a2147"), cloth = Hex("#54408a"), icon = Art.IconHex },
        Ward.Blood => new Palette { ink = Hex("#DA8DA3"), seal = Hex("#3d1a24"), cloth = Hex("#7a2a3c"), icon = Art.IconBlood },
        Ward.Bone => new Palette { ink = Hex("#F2E6C4"), seal = Hex("#241a12"), cloth = Hex("#5e563f"), icon = Art.IconBone },
        _ => new Palette { ink = Hex("#F2C25A"), seal = Hex("#3a2c12"), cloth = Hex("#50545a"), icon = Art.IconNone },
    };

    internal static Ward WardOf(Domain domain) => domain switch
    {
        Domain.Frost => Ward.Frost,
        Domain.Hex => Ward.Hex,
        Domain.Blood => Ward.Blood,
        Domain.Bone => Ward.Bone,
        _ => Ward.None,
    };

    static Domain DomainOf(Ward ward) => ward switch
    {
        Ward.Frost => Domain.Frost,
        Ward.Hex => Domain.Hex,
        Ward.Blood => Domain.Blood,
        Ward.Bone => Domain.Bone,
        _ => Domain.Iron,
    };

    /// C7 (owner's words): the Paths without a Domain are "Pure Steel" for the Knight-Marshal, "Pure Arcane" for the
    /// Sorcerer and "Pure" when both heroes show (hero null).
    static string WardName(Ward ward, string hero) => ward != Ward.None ? ward.ToString()
        : hero == DeedsCatalogue.Knight ? "Pure Steel" : hero == DeedsCatalogue.Sorcerer ? "Pure Arcane" : "Pure";

    static List<DeedDef> BannerRows(string hero, Ward ward) => ward == Ward.None
        ? DeedsCatalogue.Banner(hero, Domain.Iron, true).ToList()
        : DeedsCatalogue.Banner(hero, DomainOf(ward)).ToList();

    static SetupDef SetupFor(string hero, Ward ward) => Setups.For(hero)
        .FirstOrDefault(s => ward == Ward.None ? s.Plain : s.HasDomain && s.Domain == DomainOf(ward));

    static int DoneOf(IEnumerable<DeedDef> rows) => rows.Count(d => DeedsStore.IsDone(d.Id));

    static string SkillName(string id) => DeedsCatalogue.SkillTitle(id);

    /// The Path that opened a Domain setup: the first finished Path on its banner, in the order they were done.
    internal static string OpenerOf(string hero, SetupDef setup)
    {
        if (setup == null || !setup.HasDomain) return null;
        var ids = new HashSet<string>(DeedsCatalogue.Banner(hero, setup.Domain).Select(d => d.Id));
        return DeedsStore.Done.FirstOrDefault(ids.Contains);
    }

    /// Open, and the Deed that opened it is still unread.
    internal static bool SetupIsNew(string hero, SetupDef setup)
    {
        if (setup == null || setup.Plain || !Setups.Unlocked(hero, setup)) return false;
        if (setup.Rule) return Setups.OpenedBy(setup) is DeedDef feat && DeedsStore.IsUnread(feat.Id);
        return OpenerOf(hero, setup) is string opener && DeedsStore.IsUnread(opener);
    }

    /// What the setup puts in hand, in a few words ("Rime Sweep in hand", "Greatsword only").
    static string Holds(string hero, SetupDef setup)
    {
        if (setup.HasDomain) return SkillName(setup.StarterId) + " in hand";
        if (setup.Plain) return SkillName(DeedsCatalogue.AttackId(hero)) + " only";
        return "";
    }

    internal static Sprite SetupIcon(string hero, SetupDef setup)
    {
        string id = setup.HasDomain ? setup.StarterId : setup.Plain ? DeedsCatalogue.AttackId(hero) : null;
        var skill = id == null ? null : BuildData.Skill(id);
        var icon = skill != null ? Gravemarch.Core.Build.SkillIcon(skill) : null;
        return icon ? icon : GMDeedsArt.Get(Art.Trophy);
    }

    // ------------------------------------------------------------------ shared pieces

    internal static RectTransform Seal(Transform parent, float cx, float cy, float size, Ward ward, SealState state)
    {
        var colours = Colours(ward);
        var rect = Node(parent, "Seal", cx - size / 2, cy - size / 2, size, size);
        if (state == SealState.Lit)
        {
            var glow = Img(rect, Art.Glow, -size * .3f, -size * .3f, size * 1.6f, size * 1.6f, WithAlpha(colours.ink, .3f));
            glow.preserveAspect = false;
        }
        Img(rect, Art.SealBack, 0, 0, size, size, state == SealState.Lit ? colours.seal : RecessFill);
        if (state == SealState.Lit)
        {
            Img(rect, Art.Mark, size * .27f, size * .27f, size * .46f, size * .46f, colours.ink);
            Img(rect, Art.Sheen, size * .18f, size * .18f, size * .64f, size * .64f, new Color(1, 1, 1, .22f));
        }
        else if (state == SealState.Empty)
        {
            float dot = Mathf.Max(6, size * .2f);
            Img(rect, Art.Pip, (size - dot) / 2, (size - dot) / 2, dot, dot, WithAlpha(colours.ink, .5f));
        }
        else
        {
            float lockSize = size * .45f;
            Img(rect, Art.Lock, (size - lockSize) / 2, (size - lockSize) / 2, lockSize, lockSize, MutedInk);
        }
        float mount = state == SealState.Lit ? 1 : .55f;
        Img(rect, Art.Seal, 0, 0, size, size, new Color(mount, mount, mount, 1));
        return rect;
    }

    static SealState StateOf(DeedDef deed) => DeedsStore.IsDone(deed.Id) ? SealState.Lit : SealState.Empty;

    /// A skill or setup badge: the rune-socket ring with the icon inside.
    internal static void Badge(Transform parent, Sprite icon, float x, float y, float size, Color ring, bool dim = false)
    {
        Img(parent, Art.RingBack, x + size * .1f, y + size * .1f, size * .8f, size * .8f, ring);
        if (icon)
        {
            var glyph = Picture(parent, icon, x + size * .22f, y + size * .22f, size * .56f, size * .56f, Color.white);
            glyph.color = new Color(1, 1, 1, dim ? .35f : 1);
        }
        Img(parent, Art.RingFrame, x, y, size, size, dim ? new Color(.6f, .6f, .6f, 1) : Color.white);
    }

    void BannerHead(float x, float w, Ward ward, string count)
    {
        var colours = Colours(ward);
        Cloth(screen, x, 232, w, 180, colours.cloth);
        Img(screen, colours.icon, x + (w - 48) / 2, 244, 48, 48, colours.ink);
        var name = Text(screen, WardName(ward, filter == Filter.Both ? null : Hero(filter)).ToUpperInvariant(), x + 8, 292, w - 16, 42, 34, ParchmentInk, heading: true,
            align: TextAlignmentOptions.Midline, wrap: false);
        FitHeading(name);
        Text(screen, count, x + 8, 336, w - 16, 30, 24, ParchmentInk, align: TextAlignmentOptions.Midline, wrap: false);
    }

    void Done(Transform parent, float x, float y, float w, float h)
    {
        Img(parent, Art.Pip, x, y + (h - 16) / 2, 16, 16, PositiveInk);
        Text(parent, "Done", x + 24, y, w - 24, h, 24, PositiveInk, wrap: false);
    }

    // ------------------------------------------------------------------ PATHS

    void BuildPaths(string hero)
    {
        for (int i = 0; i < Banners.Length; i++)
        {
            var ward = Banners[i];
            float x = 76 + ColumnStep * i;
            var rows = BannerRows(hero, ward);
            BannerHead(x, ColumnWidth, ward, $"{DoneOf(rows)} of {rows.Count}");
            float y = BlockTop;
            foreach (var skill in rows.GroupBy(d => d.SkillId))
            {
                var block = Block(screen, "Skill " + skill.Key, x, y, ColumnWidth, BlockHeight, RowFill);
                var def = BuildData.Skill(skill.Key);
                Badge(block, def != null ? Gravemarch.Core.Build.SkillIcon(def) : null, 8, 3, 36, Colours(ward).seal);
                Text(block, skill.First().SkillName, 52, 3, 212, 36, 24, ParchmentInk, wrap: false);
                int j = 0;
                foreach (var deed in skill)
                {
                    var row = Node(block, deed.PathName, 10, 37 + 29 * j, 252, 30);
                    Seal(row, 18, 15, 28, ward, StateOf(deed));
                    bool done = DeedsStore.IsDone(deed.Id);
                    Text(row, deed.PathName, 40, 0, 212, 30, 24, done ? ParchmentInk : MutedInk, wrap: false);
                    if (DeedsStore.IsUnread(deed.Id)) Pip(row, 28, 0, 12);
                    var shown = deed;
                    AddCell(row, () => ShowPath(hero, shown, ward), deed.Id, frame: Art.FocusBar, pad: 2);
                    j++;
                }
                y += BlockStep;
            }
            var setup = SetupFor(hero, ward);
            if (setup != null) SetupCard(hero, setup, ward, x, y + 6, ColumnWidth, CardBottom - (y + 6));
        }
    }

    void SetupCard(string hero, SetupDef setup, Ward ward, float x, float top, float w, float h)
    {
        bool open = Setups.Unlocked(hero, setup);
        bool fresh = SetupIsNew(hero, setup);
        var card = Plate(screen, "Setup " + setup.Id, x, top, w, h, PlateFill);
        if (fresh)
        {
            var glow = Img(card, Art.Glow, -30, -20, w + 60, h + 40, WithAlpha(GoldInk, .3f));
            glow.preserveAspect = false;
            glow.transform.SetAsFirstSibling();
        }
        bool tall = h >= 200;
        float y = 10;
        if (tall)
        {
            Caption(card, "LOADOUT", 16, y, w - 32);
            y += 32;
        }
        float badge = tall ? 48 : 34;
        Badge(card, SetupIcon(hero, setup), 12, y, badge, Colours(ward).seal, !open);
        if (!open) Img(card, Art.Lock, 12 + badge - 20, y + badge - 22, 22, 22, MutedInk);
        var name = Text(card, setup.Name, 20 + badge, y, w - 32 - badge, badge, tall ? 34 : 30, open ? ParchmentInk : MutedInk,
            heading: true, wrap: false);
        FitHeading(name, 26);
        y += badge + 4;
        string state = !open ? "Locked" : fresh ? "New" : "Open";
        Text(card, state, 16, y, w - 32, 28, 24, !open ? MutedInk : fresh ? GoldInk : PositiveInk, wrap: false);
        if (fresh) Pip(card, 76, y + 6, 16);
        y += 30;
        if (tall && (setup.Plain || setup.HasDomain))
        {
            var holds = Text(card, Holds(hero, setup), 16, y, w - 32, 30, 24, MutedInk);
            float used = Flow(holds, 60);
            if (used < 0) holds.gameObject.SetActive(false);
            else y += used + 2;
        }
        float lookY = Mathf.Max(y, h - 38);
        string sentence = setup.HasDomain ? Setups.Sentence(setup) : null;
        if (tall && !string.IsNullOrEmpty(sentence) && lookY - y >= 70)
        {
            Rule(card, 16, y + 2, w - 32, BronzeInk);
            var line = Text(card, sentence, 16, y + 18, w - 32, lookY - y - 24, 24, ParchmentInk);
            line.alignment = TextAlignmentOptions.TopLeft;
            DropIfLong(line);
        }
        LookLine(card, hero, setup, 16, lookY, w - 32);
        AddCell(card, () => ShowSetup(hero, setup, ward), null, key: "setup." + setup.Id + "." + hero, frame: Art.CardFrame, pad: 2);
    }

    void LookLine(Transform card, string hero, SetupDef setup, float x, float y, float w)
    {
        Caption(card, "LOOK", x, y, 72);
        if (!setup.HasDomain)
        {
            Text(card, "Own armour", x + 76, y, w - 76, 28, 24, MutedInk, wrap: false);
            return;
        }
        if (Setups.BannerFull(hero, setup))
        {
            Text(card, "Open", x + 76, y, w - 76, 28, 24, PositiveInk, wrap: false);
            return;
        }
        var rows = DeedsCatalogue.Banner(hero, setup.Domain).ToList();
        Img(card, Art.Lock, x + 76, y + 2, 24, 24, MutedInk);
        Text(card, $"{DoneOf(rows)} of {rows.Count}", x + 106, y, w - 106, 28, 24, ParchmentInk, wrap: false);
    }

    /// Hero filter "Both": per banner, one section per hero with a seal per Path and the hero's setup.
    void BuildPathsBoth()
    {
        for (int i = 0; i < Banners.Length; i++)
        {
            var ward = Banners[i];
            float x = 76 + ColumnStep * i;
            var all = DeedsCatalogue.Heroes.SelectMany(hero => BannerRows(hero, ward)).ToList();
            BannerHead(x, ColumnWidth, ward, $"{DoneOf(all)} of {all.Count}");
            float y = BlockTop;
            foreach (string hero in DeedsCatalogue.Heroes)
            {
                HeroSection(hero, ward, x, y, ColumnWidth);
                y += 206;
            }
        }
    }

    void HeroSection(string hero, Ward ward, float x, float y, float w)
    {
        var rows = BannerRows(hero, ward);
        var block = Block(screen, "Section " + hero, x, y, w, 196, RowFill);
        Text(block, DeedsCatalogue.HeroName(hero), 14, 6, 178, 30, 24, BronzeInk, wrap: false);
        Text(block, $"{DoneOf(rows)} of {rows.Count}", 192, 6, 66, 30, 24, ParchmentInk, align: TextAlignmentOptions.MidlineRight,
            wrap: false);
        const float seal = 26;
        float stepX = rows.Count > 1 ? Mathf.Min(34, (w - 28 - seal) / (rows.Count - 1)) : 0;
        for (int j = 0; j < rows.Count; j++)
        {
            var deed = rows[j];
            var spot = Node(block, deed.PathName, 14 + stepX * j, 40, seal, seal);
            Seal(spot, seal / 2, seal / 2, seal, ward, StateOf(deed));
            if (DeedsStore.IsUnread(deed.Id)) Pip(spot, seal - 6, -4, 10);
            AddCell(spot, () => ShowPath(hero, deed, ward), deed.Id);
        }
        Rule(block, 14, 70, w - 28, BronzeInk);
        var setup = SetupFor(hero, ward);
        if (setup == null) return;
        var area = Node(block, "Setup " + setup.Id, 4, 80, w - 8, 112);
        bool open = Setups.Unlocked(hero, setup);
        bool fresh = SetupIsNew(hero, setup);
        Badge(area, SetupIcon(hero, setup), 10, 4, 34, Colours(ward).seal, !open);
        if (!open) Img(area, Art.Lock, 26, 20, 20, 20, MutedInk);
        var name = Text(area, setup.Name, 52, 2, w - 68, 38, 30, open ? ParchmentInk : MutedInk, heading: true, wrap: false);
        FitHeading(name, 26);
        Text(area, !open ? "Locked" : fresh ? "New" : "Open", 10, 44, 120, 28, 24, !open ? MutedInk : fresh ? GoldInk : PositiveInk,
            wrap: false);
        if (fresh) Pip(area, 70, 50, 16);
        LookLine(area, hero, setup, 10, 76, w - 28);
        AddCell(area, () => ShowSetup(hero, setup, ward), null, key: "setup." + setup.Id + "." + hero, frame: Art.CardFrame, pad: 2);
    }

    // ------------------------------------------------------------------ LORDS

    void BuildLords()
    {
        Caption(screen, "LORDS", 76, 248, 680);
        float y = 282;
        int n = 0;
        foreach (var deed in DeedsCatalogue.OfKind(DeedKind.Lord))
        {
            var row = Block(screen, deed.Id, 76, y, 680, 72, n++ % 2 == 0 ? RowFill : RowAlt);
            Seal(row, 38, 36, 44, WardOf(deed.Domain), StateOf(deed));
            Text(row, deed.Sentence, 72, 0, 470, 72, 24, DeedsStore.IsDone(deed.Id) ? ParchmentInk : MutedInk);
            RowEnd(row, deed, 680, 72);
            var shown = deed;
            AddCell(row, () => ShowLord(shown), deed.Id, frame: Art.FocusBar, pad: 2);
            y += 80;
        }
        Caption(screen, "LORD VICTORIES", 776, 248, 700);
        y = 282;
        n = 0;
        foreach (var deed in Shown.Where(d => d.Kind == DeedKind.LordWins))
        {
            var row = Block(screen, deed.Id, 776, y, 700, 96, n++ % 2 == 0 ? RowFill : RowAlt);
            Seal(row, 38, 48, 44, Ward.None, StateOf(deed));
            Text(row, deed.Sentence, 72, 8, 480, 50, 24, DeedsStore.IsDone(deed.Id) ? ParchmentInk : MutedInk);
            Text(row, $"Opens {LookPhrase(deed)}.", 72, 58, 480, 30, 24, BronzeInk, wrap: false);
            RowEnd(row, deed, 700, 96);
            var shown = deed;
            AddCell(row, () => ShowLordWins(shown), deed.Id, frame: Art.FocusBar, pad: 2);
            y += 104;
        }
    }

    void RowEnd(Transform row, DeedDef deed, float w, float h)
    {
        if (DeedsStore.IsDone(deed.Id)) Done(row, w - 120, 0, 104, h);
        if (DeedsStore.IsUnread(deed.Id)) Pip(row, w - 26, 8, 14);
    }

    static string LookName(DeedDef deed)
    {
        string name = GMMusterHall.LookName(deed.Hero == DeedsCatalogue.Sorcerer ? 1 : 0, deed.OpensLook);
        return string.IsNullOrEmpty(name) || name == "Knight" || name == "Sorcerer" ? null : name;
    }

    static string LookPhrase(DeedDef deed) => LookName(deed) is string name ? $"the {name} look" : "a new look";

    // ------------------------------------------------------------------ DOMAINS

    void BuildDomains()
    {
        var wards = new[] { Ward.Frost, Ward.Hex, Ward.Blood, Ward.Bone };
        for (int i = 0; i < wards.Length; i++)
        {
            var ward = wards[i];
            float x = 76 + 350 * i;
            var rows = DeedsCatalogue.OfKind(DeedKind.Domain).Where(d => d.Domain == DomainOf(ward)).ToList();
            BannerHead(x, 340, ward, $"{DoneOf(rows)} of {rows.Count}");
            float y = BlockTop + 4;
            foreach (var deed in rows)
            {
                var row = Block(screen, deed.Id, x, y, 340, 100, RowFill);
                Seal(row, 40, 50, 44, ward, StateOf(deed));
                var name = Text(row, BonusName(deed), 76, 10, 250, 44, 30, ParchmentInk, heading: true, wrap: false);
                FitHeading(name, 26);
                bool done = DeedsStore.IsDone(deed.Id);
                if (done) Done(row, 76, 56, 160, 32);
                else Text(row, "Not earned yet", 76, 56, 250, 32, 24, MutedInk, wrap: false);
                if (DeedsStore.IsUnread(deed.Id)) Pip(row, 314, 8, 14);
                var shown = deed;
                AddCell(row, () => ShowDomain(shown), deed.Id, frame: Art.FocusBar, pad: 2);
                y += 110;
            }
        }
    }

    static string BonusName(DeedDef deed) => BuildData.Dominion(deed.Domain, deed.Rank)?.name ?? "";

    // ------------------------------------------------------------------ FEATS

    void BuildFeats()
    {
        var feats = Shown.Where(d => d.Kind == DeedKind.Feat).ToList();
        int perColumn = (feats.Count + 1) / 2;
        for (int i = 0; i < feats.Count; i++)
        {
            var deed = feats[i];
            float x = i < perColumn ? 76 : 786;
            float y = 246 + 108 * (i < perColumn ? i : i - perColumn);
            var row = Block(screen, deed.Id, x, y, 690, 100, i % 2 == 0 ? RowFill : RowAlt);
            bool locked = FeatLocked(deed);
            Seal(row, 40, 50, 44, Ward.None, locked ? SealState.Locked : StateOf(deed));
            var sentence = Text(row, deed.Sentence, 76, 6, 480, 60, 24, DeedsStore.IsDone(deed.Id) ? ParchmentInk : MutedInk);
            string under = locked ? deed.LockSentence : Setups.Find(deed.OpensSetup) is SetupDef setup ? $"Opens the Loadout {setup.Name}." : null;
            string count = FeatCount(deed);
            bool counting = under == null && count != null;
            if (counting) under = count;
            if (!string.IsNullOrEmpty(under))
                Text(row, under, 76, 64, 480, 30, 24, locked || counting ? MutedInk : GoldInk, wrap: false);
            else sentence.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 88);
            RowEnd(row, deed, 690, 100);
            var shown = deed;
            AddCell(row, () => ShowFeat(shown), deed.Id, frame: Art.FocusBar, pad: 2);
        }
    }

    /// How far a counted Feat has come ("3 of 6 Captains defeated."), from what the Deeds keep across marches; null when
    /// the Feat is done or has no count kept outside a march.
    static string FeatCount(DeedDef deed)
    {
        if (deed == null || DeedsStore.IsDone(deed.Id)) return null;
        if (deed.Id == DeedsCatalogue.FeatCaptains && DeedsCatalogue.Captains.Count > 0)
        {
            int met = DeedsStore.CaptainsDefeated.Count(name => DeedsCatalogue.Captains.Contains(name));
            return $"{met} of {DeedsCatalogue.Captains.Count} Captains defeated.";
        }
        return null;
    }

    static bool FeatLocked(DeedDef deed) => deed.StormLocked && !DeedsStore.IsDone(deed.Id) &&
        !DeedsStore.IsDone(DeedsCatalogue.FeatRegent(deed.Hero));

    // ------------------------------------------------------------------ the detail panel

    void Detail(Ward ward, SealState seal, Sprite badge, string title, string tag, string caption, string text,
        string noteCaption = null, string note = null, string opens = null, Sprite opensBadge = null, string opensTitle = null,
        string opensText = null, string state = null, Color? stateInk = null)
    {
        var colours = Colours(ward);
        Plate(detail, "Detail plate", 0, 0, 348, 728, PlateFill, Art.DetailFrame);
        Img(detail, Art.RingFx, 64, -14, 220, 220, WithAlpha(colours.ink, .25f));
        if (badge) Badge(detail, badge, 119, 41, 110, colours.seal, seal == SealState.Locked);
        else Seal(detail, 174, 96, 130, ward, seal);
        if (badge && seal == SealState.Locked) Img(detail, Art.Lock, 190, 112, 34, 34, MutedInk);
        var name = Text(detail, title, 20, 174, 308, 50, 40, ParchmentInk, heading: true, align: TextAlignmentOptions.Midline,
            wrap: false);
        FitHeading(name);
        if (!string.IsNullOrEmpty(tag))
            Text(detail, tag, 20, 228, 308, 30, 24, colours.ink, align: TextAlignmentOptions.Midline, wrap: false);
        Rule(detail, 20, 266, 308, BronzeInk);
        Caption(detail, caption, 20, 282, 308);
        float y = 314;
        var body = Text(detail, text, 20, y, 308, 30, 24, ParchmentInk);
        body.alignment = TextAlignmentOptions.TopLeft;
        float used = Flow(body, 92);
        if (used < 0) body.gameObject.SetActive(false);
        else y += used + 10;
        if (!string.IsNullOrEmpty(note))
        {
            float noteTop = y;
            TMP_Text heading = null;
            if (!string.IsNullOrEmpty(noteCaption))
            {
                heading = Caption(detail, noteCaption, 20, y, 308);
                y += 32;
            }
            var line = Text(detail, note, 20, y, 308, 30, 24, MutedInk);
            line.alignment = TextAlignmentOptions.TopLeft;
            float noteUsed = Flow(line, 512 - y);
            if (noteUsed < 0)
            {
                // Too long for the panel: leave it out rather than spill over the block under it.
                line.gameObject.SetActive(false);
                if (heading) heading.gameObject.SetActive(false);
                y = noteTop;
            }
            else y += noteUsed;   // A7 fix: the LOOK block below starts under the note, not over it
        }
        if (!string.IsNullOrEmpty(opens))
        {
            // A7 (lead's A6 check): the block sits under the text above it, not at the panel's foot with a gap between.
            float top = Mathf.Min(520, y + 18);
            Caption(detail, opens, 20, top, 308, GoldInk);
            if (opensBadge) Badge(detail, opensBadge, 20, top + 36, 48, colours.seal);
            float tx = opensBadge ? 80 : 20;
            if (!string.IsNullOrEmpty(opensTitle))
            {
                var opensLabel = Text(detail, opensTitle, tx, top + 42, 328 - tx, 36, 26, GoldInk, wrap: false);
                FitHeading(opensLabel, 24);
            }
            if (!string.IsNullOrEmpty(opensText))
            {
                var line = Text(detail, opensText, 20, top + 90, 308, 30, 24, ParchmentInk);
                line.alignment = TextAlignmentOptions.TopLeft;
                if (Flow(line, Mathf.Max(64, 672 - (top + 90))) < 0) line.gameObject.SetActive(false);
            }
        }
        if (!string.IsNullOrEmpty(state))
        {
            var ink = stateInk ?? PositiveInk;
            Img(detail, Art.Pip, 20, 690, 16, 16, ink);
            Text(detail, state, 44, 680, 284, 36, 28, ink, wrap: false);
        }
    }

    /// Fits the label's height to its text; -1 when it would need more than max.
    internal static float Flow(TMP_Text label, float max)
    {
        var box = label.rectTransform.rect;
        float height = Mathf.Ceil(label.GetPreferredValues(label.text, box.width, 9999).y) + 2;
        if (height > max) return -1;
        label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        return height;
    }

    void ShowPath(string hero, DeedDef deed, Ward ward)
    {
        bool done = DeedsStore.IsDone(deed.Id);
        var fork = Forks.Defs.FirstOrDefault(f => f.skill == deed.SkillId);
        var side = fork == null ? null : deed.Side == ForkSide.A ? fork.a : fork.b;
        string opens = null, opensTitle = null, opensText = null;
        Sprite opensBadge = null;
        var setup = SetupFor(hero, ward);
        if (setup != null && setup.HasDomain)
        {
            string opener = OpenerOf(hero, setup);
            if (opener == deed.Id) opens = "OPENED";
            else if (opener == null && !done) opens = "OPENS";
            if (opens != null)
            {
                opensBadge = SetupIcon(hero, setup);
                opensTitle = "Loadout: " + setup.Name;
                opensText = $"You begin with {SkillName(setup.StarterId)} in hand.";
            }
        }
        string tag = filter == Filter.Both
            ? $"{DeedsCatalogue.HeroName(hero)} · {WardName(ward, hero)}"
            : $"{WardName(ward, hero)} · {deed.SkillName}";
        Detail(ward, StateOf(deed), null, deed.PathName, tag, "THE DEED", deed.Sentence, note: side?.line,
            opens: opens, opensBadge: opensBadge, opensTitle: opensTitle, opensText: opensText, state: done ? "Done" : null);
    }

    void ShowSetup(string hero, SetupDef setup, Ward ward)
    {
        bool open = Setups.Unlocked(hero, setup);
        string tag = setup.HasDomain ? $"{setup.Domain} · {DeedsCatalogue.HeroName(hero)}" : DeedsCatalogue.HeroName(hero);
        string look, lookText;
        if (!setup.HasDomain)
        {
            look = "Your own armour";
            lookText = "This Loadout keeps the look you wear.";
        }
        else if (Setups.BannerFull(hero, setup) && DeedsStore.WearsOwnLook(hero, setup.Id))
        {
            // C4: the player chose his own look for this Loadout (DeedsStore.SetOwnLook).
            look = "Open";
            lookText = "This Loadout keeps the look you wear.";
        }
        else if (Setups.BannerFull(hero, setup))
        {
            look = "Open";
            lookText = "This Loadout wears its own look.";
        }
        else
        {
            var rows = DeedsCatalogue.Banner(hero, setup.Domain).ToList();
            look = $"{DoneOf(rows)} of {rows.Count} Paths";
            lookText = $"Finish every {setup.Domain} Path to open its look.";
        }
        // No word alone on the last row (owner rule): the last two words travel together.
        int join = lookText.LastIndexOf(' ');
        if (join > 0) lookText = lookText.Substring(0, join) + "\u00A0" + lookText.Substring(join + 1);
        if (!open)
        {
            // The locked card says what the setup does too ("YOUR GREATSWORD" and its sentence), under how to open it.
            string rule = setup.HasDomain ? Setups.Sentence(setup) : setup.Rule ? Setups.RuleSentence(setup) : null;
            Detail(ward, SealState.Locked, SetupIcon(hero, setup), setup.Name, tag, "TO OPEN IT", Setups.LockSentence(hero, setup),
                noteCaption: rule == null ? null : setup.HasDomain ? Setups.SentenceHeading(setup) : "THE RULE", note: rule,
                opens: "LOOK", opensTitle: look, opensText: lookText, state: "Locked", stateInk: MutedInk);
            return;
        }
        bool fresh = SetupIsNew(hero, setup);
        string holds = setup.HasDomain ? $"{SkillName(setup.StarterId)} in hand." : setup.Plain
            ? $"{SkillName(DeedsCatalogue.AttackId(hero))} only." : "Your usual start.";
        string sentence = setup.HasDomain ? Setups.Sentence(setup) : null;
        Detail(ward, SealState.Lit, SetupIcon(hero, setup), setup.Name, tag, "YOU BEGIN WITH", holds,
            noteCaption: sentence != null ? Setups.SentenceHeading(setup) : null, note: sentence,
            opens: "LOOK", opensTitle: look, opensText: lookText,
            state: fresh ? "New" : "Open", stateInk: fresh ? GoldInk : PositiveInk);
    }

    void ShowLord(DeedDef deed)
    {
        bool done = DeedsStore.IsDone(deed.Id);
        Detail(WardOf(deed.Domain), StateOf(deed), null, deed.Lord, $"{deed.Domain} Lord", "THE DEED", deed.Sentence,
            state: done ? "Done" : null);
    }

    void ShowLordWins(DeedDef deed)
    {
        bool done = DeedsStore.IsDone(deed.Id);
        string title = deed.Wins == 1 ? "First Lord" : $"{deed.Wins} Lords";
        string look = LookName(deed);
        Detail(Ward.None, StateOf(deed), null, title, DeedsCatalogue.HeroName(deed.Hero), "THE DEED", deed.Sentence,
            opens: done ? "OPENED" : "OPENS", opensBadge: GMDeedsArt.Get(Art.Trophy),
            opensTitle: look != null ? "Look: " + look : "A new look",
            opensText: $"A new look for the {DeedsCatalogue.HeroName(deed.Hero)}.", state: done ? "Done" : null);
    }

    void ShowDomain(DeedDef deed)
    {
        bool done = DeedsStore.IsDone(deed.Id);
        var bonus = BuildData.Dominion(deed.Domain, deed.Rank);
        Detail(WardOf(deed.Domain), StateOf(deed), null, BonusName(deed), $"{deed.Domain} bonus", "THE DEED", deed.Sentence,
            note: bonus?.line, state: done ? "Done" : null);
    }

    void ShowFeat(DeedDef deed)
    {
        bool done = DeedsStore.IsDone(deed.Id);
        bool locked = FeatLocked(deed);
        string tag = string.IsNullOrEmpty(deed.Hero) ? "Either hero" : DeedsCatalogue.HeroName(deed.Hero);
        string opens = null, opensTitle = null, opensText = null;
        Sprite opensBadge = null;
        if (Setups.Find(deed.OpensSetup) is SetupDef setup)
        {
            opens = done ? "OPENED" : "OPENS";
            opensBadge = GMDeedsArt.Get(Art.Trophy);
            opensTitle = "Loadout: " + setup.Name;
            // A7: what the rule setup does, in its own words.
            opensText = Setups.RuleSentence(setup) is string rule && rule.Length > 0 ? rule : "A Hard loadout for either hero.";
        }
        Detail(Ward.None, locked ? SealState.Locked : StateOf(deed), null, "Feat", tag, "THE DEED", deed.Sentence,
            note: locked ? deed.LockSentence : FeatCount(deed), opens: opens, opensBadge: opensBadge, opensTitle: opensTitle,
            opensText: opensText, state: done ? "Done" : locked ? "Locked" : null, stateInk: done ? PositiveInk : MutedInk);
    }
}
