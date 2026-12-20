using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuStyle;
using Art = GMDeedsArt.Art;
using Ward = GMDeedsScreen.Ward;

/// Step 2's seven cards (C1): plain (Oathsworn / Unbound), the four Domain Loadouts and the two Hard loadouts, in the
/// order Setups.For gives them. Every word is read from the game: the name (Setups), what it puts in hand (the skill's
/// title, "Greatsword only"), the rule (Setups.RuleSentence), the lock sentence (Setups.LockSentence: the Deeds' own
/// wording) and the look's name (SetupLooks.Name / GMMusterHall.LookName). Card layout: v2_a.py card() and v2_b.py card().
internal sealed partial class GMLoadoutScreen
{
    sealed class Card
    {
        public SetupDef setup;
        public int slot;
        /// Open for this hero (a locked card is drawn locked even in the sandbox, where it can still be chosen).
        public bool open;
        /// The card shows the Loadout's own armour: worn (banner full), or locked (a preview, lit low).
        public bool armour;
    }

    readonly List<Card> cards = new();

    // Opaque box of the full-canvas pack cloth (Flag_01): left, top, right, bottom in sprite pixels (the picker's FlagBox).
    static readonly Vector4 FlagBox = new(205, 28, 819, 1003);
    static readonly Color LowLit = new(.5f, .5f, .53f, 1f);

    const float Pad = 12, PictureW = CardW - 2 * Pad, PictureMax = 336, PictureMin = 180, BadgeSize = 80;

    // Card type sizes in the 1080 frame (lead's C1 check: the body font draws smaller than the mockups' at the same
    // size, so these sit above the mockups' 24 / 26 to match their cap height; never under 24).
    // C7: never under MinType (24 px after the 80% scale).
    // C7: the card words keep 20 px from the card's sides (12 inside its frame).
    const float TextSide = 20;
    const float OneRowSize = MinType, WrapSize = MinType, FootSize = MinType, LookSize = MinType, ArrowRoom = 36;

    void CollectCards()
    {
        cards.Clear();
        fresh.Clear();
        var all = Setups.For(hero).ToList();
        int slotIndex = 0;
        foreach (var setup in all.Where(s => !s.Rule).Concat(all.Where(s => s.Rule)))
        {
            bool open = Setups.Unlocked(hero, setup);
            cards.Add(new Card { setup = setup, slot = slotIndex++, open = open, armour = DefaultArmour(setup, open) });
            if (GMDeedsScreen.SetupIsNew(hero, setup)) fresh.Add(setup.Id);
        }
    }

    void BuildCards()
    {
        SyncShown(); // C5: the LOOK row's preview belongs to the chosen card only (GMLoadoutScreen.Look.cs)
        // The chosen card last, so its glow sits over its neighbours.
        foreach (var card in cards.Where(c => c.setup != selected)) BuildCard(card);
        foreach (var card in cards.Where(c => c.setup == selected)) BuildCard(card);
        // The focus path is spatial (Move): the cells' list order does not matter.
    }

    static GMDeedsScreen.Palette PaletteOf(SetupDef setup) =>
        GMDeedsScreen.Colours(setup != null && setup.HasDomain ? GMDeedsScreen.WardOf(setup.Domain) : Ward.None);

    /// Under the name: the lock sentence when locked, the rule for a Hard loadout, else what it puts in hand.
    string BodyOf(Card card)
    {
        var setup = card.setup;
        if (!card.open) return NoBreak(Setups.LockSentence(hero, setup) ?? "");
        if (setup.Rule) return Setups.RuleSentence(setup) ?? "";
        if (setup.HasDomain) return DeedsCatalogue.SkillTitle(setup.StarterId);
        return $"{DeedsCatalogue.WeaponName(hero)} only";
    }

    /// Keeps hyphenated names ("Knight-Marshal") on one row: TMP would otherwise break after the hyphen.
    internal static string NoBreak(string text) =>
        System.Text.RegularExpressions.Regex.Replace(text, @"\w+(?:-\w+)+", "<nobr>$0</nobr>");

    /// The foot: the Domain word (with its icon), "Pure Steel" / "Pure Arcane" (C7, the owner's words for the plain
    /// Loadouts: Oathsworn and Unbound) or "Hard loadout".
    static string FootOf(SetupDef setup) => setup.HasDomain ? setup.Domain.ToString() : setup.Rule ? "Hard loadout"
        : setup.Hero == DeedsCatalogue.Sorcerer ? "Pure Arcane" : "Pure Steel";

    /// The look a card shows now: the Loadout's armour when shown, else his own Lord look (on the chosen card, the LOOK row's
    /// look, which may be a locked preview).
    string LookNameOf(Card card) =>
        card.armour && SetupLooks.Name(card.setup.Id) is string name ? name : GMMusterHall.LookName(heroIndex, StageLook(card));

    void BuildCard(Card card)
    {
        var setup = card.setup;
        float x = CardX + card.slot * CardStep, w = CardW, h = CardH, cx = w / 2;
        bool chosen = setup == selected, locked = !card.open, isNew = card.open && fresh.Contains(setup.Id);
        bool lookLocked = chosen && PreviewLocked; // C5: a locked Lord look previewed on the chosen card
        var colours = PaletteOf(setup);
        var rect = Node(screen, "Card " + setup.Id, x, CardY, w, h);
        if (chosen)
        {
            var glow = GMDeedsScreen.Img(rect, Art.Glow, -60, -50, w + 120, h + 100, WithAlpha(GoldInk, .45f));
            glow.preserveAspect = false;
        }
        GMDeedsScreen.Img(rect, Art.PlateBack, 6, 6, w - 12, h - 12, locked ? LockedFill : CardFill, slice: 120, scale: .14f);
        GMDeedsScreen.Grain(rect, 12, 12, w - 24, h - 24);

        // ---- measure the text first: the picture takes what the words leave (The Lone Hand's rule runs four rows)
        string body = BodyOf(card);
        bool oneRow = card.open && !setup.Rule, bodyWrap = !oneRow;
        float bodySize = oneRow ? OneRowSize : WrapSize, bodyH;
        if (oneRow && Measure(body, OneRowSize, 9999).x <= w - 2 * TextSide) bodyH = 40;
        else
        {
            bodyWrap = true;
            bodySize = WrapSize;
            bodyH = Mathf.Ceil(Measure(body, WrapSize, w - 2 * TextSide).y) + 2;
        }
        string lookName = chosen ? LookNameOf(card) ?? "" : null;
        float lookRowH = 0, lookH = 0;
        if (chosen)
        {
            // C5: the row fits the longest look the arrows reach, so stepping never moves the picture.
            foreach (string stepName in LookSteps(card).Select(step => step == ArmourStep ? SetupLooks.Name(setup.Id) : GMMusterHall.LookName(heroIndex, step))
                .Append(lookName).Where(text => !string.IsNullOrEmpty(text)))
                lookRowH = Mathf.Max(lookRowH, Measure(stepName, LookSize, 9999).x <= w - 2 * ArrowRoom ? 44
                    : Mathf.Ceil(Measure(stepName, LookSize, w - 2 * ArrowRoom).y) + 8);
            lookH = 6 + 34 + lookRowH;
        }
        float footRule = h - 60;
        // Under the picture: half the badge + 6, the name row 48, the rule 18 (v2_a.py card()).
        float ph = Mathf.Clamp(footRule - 6 - lookH - bodyH - 124, PictureMin, PictureMax);

        // ---- the picture: the Loadout's cloth and the live portrait (Stages.cs) over it
        float px = Pad, py = Pad, pw = PictureW;
        var clothTint = locked ? new Color(colours.seal.r * .45f, colours.seal.g * .45f, colours.seal.b * .45f, 1f) : colours.seal;
        Cloth(rect, Art.Flag, FlagBox, px, py, pw, ph, clothTint);
        var picture = Node(rect, "Portrait", px, py, pw, ph).gameObject.AddComponent<RawImage>();
        picture.raycastTarget = false;
        picture.color = locked || lookLocked ? LowLit : Color.white;
        picture.uvRect = PortraitUv(pw, ph);
        BindPicture(setup.Id, picture);
        if (isNew)
        {
            var beams = GMDeedsScreen.Img(rect, Art.Beams, cx - 110, py, 220, 180, WithAlpha(GoldInk, .35f));
            beams.preserveAspect = false;
        }
        if (locked || lookLocked)
        {
            var shadow = GMDeedsScreen.Img(rect, Art.Glow, w - 40 - 34, 40 - 34, 68, 68, new Color(0, 0, 0, .7f));
            shadow.preserveAspect = false;
            GMDeedsScreen.Img(rect, Art.Lock, w - 40 - 17, 40 - 17, 34, 34, WithAlpha(ParchmentInk, .95f));
        }
        else if (isNew)
        {
            GMDeedsScreen.Img(rect, Art.LockOpen, w - 40 - 17, 40 - 17, 34, 34, GoldInk);
            Text(rect, "New", w - 40 - 17 - 76, 40 - 17, 70, 34, 24, GoldInk, align: TextAlignmentOptions.MidlineRight, wrap: false);
        }
        // The frame over the picture's edges: iron, or gold on the chosen card.
        GMDeedsScreen.Img(rect, Art.DetailFrame, 0, 0, w, h, chosen ? GoldInk : Color.white, slice: 248, scale: .14f);

        // ---- the badge on the picture's foot: the skill's icon, the plain attack's, or the rule's (gold)
        float by = py + ph;
        var under = GMDeedsScreen.Img(rect, Art.Glow, cx - BadgeSize * .8f, by - BadgeSize * .8f, BadgeSize * 1.6f, BadgeSize * 1.6f,
            new Color(0, 0, 0, .8f));
        under.preserveAspect = false;
        Sprite icon = setup.Rule ? GMDeedsArt.Get(RuleIcon(setup)) : GMDeedsScreen.SetupIcon(hero, setup);
        Badge(rect, icon, cx - BadgeSize / 2, by - BadgeSize / 2, BadgeSize, colours.seal, dim: locked, gold: chosen,
            iconTint: setup.Rule ? (locked ? WithAlpha(GoldInk, .6f) : GoldInk) : (Color?)null);

        // ---- the name, a rule, the words under it
        float ny = by + BadgeSize / 2 + 6;
        var name = Text(rect, setup.Name.ToUpperInvariant(), 6, ny, w - 12, 44, 34,
            chosen ? GoldInk : locked ? MutedInk : ParchmentInk, heading: true, align: TextAlignmentOptions.Midline, wrap: false);
        GMDeedsScreen.FitHeading(name, 26);
        GMDeedsScreen.Img(rect, Art.Line, 40, ny + 48, w - 80, 12, WithAlpha(RuleInk, .85f), scale: .22f);
        float ty = ny + 48 + 18;
        Color bodyInk = locked ? MutedInk : chosen && oneRow ? GoldInk : ParchmentInk;
        if (bodyWrap) NoWidow(Text(rect, body, TextSide, ty, w - 2 * TextSide, bodyH, bodySize, bodyInk, align: TextAlignmentOptions.Top));
        else Text(rect, body, TextSide, ty, w - 2 * TextSide, bodyH, bodySize, bodyInk, align: TextAlignmentOptions.Midline, wrap: false);

        // ---- LOOK on the chosen card: the caption, the look shown and the arrows (C5: GMLoadoutScreen.Look.cs)
        if (chosen) BuildLookRow(rect, card, lookName, w, ty + bodyH + 6, lookRowH);

        // ---- the foot: the Domain (icon and word), "Pure Steel" / "Pure Arcane" or "Hard loadout", on every card's bottom row
        GMDeedsScreen.Img(rect, Art.Line, 22, footRule, w - 44, 10, WithAlpha(FootRuleInk, .9f), scale: .22f);
        float fy = footRule + 12;
        string foot = FootOf(setup);
        Color footInk = locked ? MutedInk : setup.HasDomain ? colours.ink : BronzeInk;
        if (setup.HasDomain)
        {
            float ww = Mathf.Ceil(Measure(foot, FootSize, 9999).x) + 42;
            float fx = cx - ww / 2;
            var mark = GMDeedsScreen.Img(rect, colours.icon, fx, fy + 3, 30, 30, footInk);
            mark.preserveAspect = true;
            Text(rect, foot, fx + 38, fy, ww - 30, 36, FootSize, footInk, wrap: false);
        }
        else
        {
            var label = Text(rect, foot, 0, fy, w, 36, FootSize, footInk, align: TextAlignmentOptions.Midline, wrap: false);
            label.characterSpacing = 1;
        }

        AddCardCell(rect, card);
    }

    /// The LOOK arrows on the chosen card (C5: they step through the looks).
    internal Image lookLeft, lookRight;

    static Art RuleIcon(SetupDef setup) => setup.Id == Setups.Penitent ? Art.IconPotion : Art.IconHand;

    // ------------------------------------------------------------------ drawing helpers (the picker's, copied)

    /// A full-canvas pack sprite placed so its opaque box (box: left, top, right, bottom in sprite pixels) fills x, y, w, h.
    static Image Fitted(Transform parent, Art art, Vector4 box, float canvasW, float canvasH, float x, float y, float w, float h,
        Color tint)
    {
        float sx = w / (box.z - box.x), sy = h / (box.w - box.y);
        var image = GMDeedsScreen.Img(parent, art, x - box.x * sx, y - box.y * sy, canvasW * sx, canvasH * sy, tint);
        image.preserveAspect = false;
        return image;
    }

    /// A tinted pack cloth with the card leather's grain clipped to its shape.
    static void Cloth(Transform parent, Art art, Vector4 box, float x, float y, float w, float h, Color tint)
    {
        var cloth = Fitted(parent, art, box, 1024, 1024, x, y, w, h, tint);
        cloth.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        var rect = cloth.rectTransform.rect;
        GMDeedsScreen.Grain(cloth.transform, 0, 0, rect.width, rect.height);
    }

    /// A Loadout or skill badge: the rune-socket ring, its recess in the Domain's dark colour and the icon inside.
    static void Badge(Transform parent, Sprite icon, float x, float y, float size, Color fill, bool dim, bool gold,
        Color? iconTint = null)
    {
        if (gold)
        {
            var glow = GMDeedsScreen.Img(parent, Art.Glow, x - size * .5f, y - size * .5f, size * 2, size * 2, WithAlpha(GoldInk, .5f));
            glow.preserveAspect = false;
        }
        GMDeedsScreen.Img(parent, Art.RingBack, x + size * .1f, y + size * .1f, size * .8f, size * .8f, fill);
        if (icon)
        {
            var glyph = Picture(parent, icon, x + size * .22f, y + size * .22f, size * .56f, size * .56f, Color.white);
            var tint = iconTint ?? Color.white;
            glyph.color = new Color(tint.r, tint.g, tint.b, tint.a * (dim ? .35f : 1f));
        }
        GMDeedsScreen.Img(parent, Art.RingFrame, x, y, size, size, gold ? GoldInk : dim ? new Color(.6f, .6f, .6f, 1) : Color.white);
    }
}
