using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using static GMMenuStyle;
using Art = GMDeedsArt.Art;

/// C5: LOOK on the chosen card (design charsel_design3_v2 "LOOK on the chosen card", plan §1.3 "Loadout armour as a LOOK
/// choice"). The arrows step through his Lord looks, open and locked, in KnightLooks / SorcererCatalogue order, plus the
/// Loadout's armour when that armour is earned (a full banner: SetupLooks). Left / right while the LOOK row is focused, or
/// a click on an arrow; up and down leave the row (Focus.cs).
/// An open look is worn at once, as the hall's look row did (GMMusterHall.SetLook: the slot wears it and saves it; with
/// no hall, the march-end path, the look goes into the march MARCH begins). On a Loadout with earned armour, an own look
/// saves DeedsStore.SetOwnLook(hero, id, true) and the armour sets it back to false. A locked Lord look is a preview only:
/// the portrait wears it lit low with the padlock, the band shows its name and its Deed's sentence, and MARCH keeps the
/// last open look. Running mode: the arrows only preview; nothing is worn.
/// "New" by the LOOK caption while a Lord look has opened that the arrows have not reached (DeedsStore.LooksSeen: the
/// highest Lord look index reached so far).
internal sealed partial class GMLoadoutScreen
{
    const string LookKey = "look";
    /// The Loadout's own armour in the step list (Lord looks are 0..).
    const int ArmourStep = -1;

    /// The Lord look shown on the chosen card (may be locked: a preview); `look` is the one he wears.
    int shownLook;
    /// The Loadout the shown look belongs to (SyncShown puts a card back when the chosen card changes).
    SetupDef shownFor;
    /// Lord wins for the look locks: the hall's count (it holds the sandbox's mock wins), else the slot's.
    int lordWins;

    GMMusterHall Hall
    {
        get
        {
            var step = GMHeroStep.Current;
            var hall = step ? step.Hall : null;
            return hall && hall.Chosen == heroIndex ? hall : null;
        }
    }

    int LordLookCount
    {
        get
        {
            int count = KnightLooks.LastIndex + 1;
            if (heroIndex != 1) return count;
            var catalogue = SorcererCatalogue.Current;
            return catalogue && catalogue.looks != null ? Mathf.Clamp(catalogue.looks.Length, 1, count) : 1;
        }
    }

    bool LookOpen(int index) => index >= 0 && index <= GMMusterHall.Unlocked(lordWins);

    /// The card's picture by default: the Loadout's armour when worn (or, locked, as a preview); else his own look.
    bool DefaultArmour(SetupDef setup, bool open) =>
        setup != null && setup.HasDomain && SetupLooks.Name(setup.Id) != null && (!open || SetupLooks.Worn(hero, setup.Id));

    bool DefaultArmour(Card card) => card != null && DefaultArmour(card.setup, card.open);

    /// The Loadout's armour can be chosen: its banner is full (worn now, or put off for his own look).
    bool ArmourEarned(SetupDef setup) =>
        setup != null && setup.HasDomain && SetupLooks.Name(setup.Id) != null && Setups.Unlocked(hero, setup) &&
        (SetupLooks.Worn(hero, setup.Id) || DeedsStore.WearsOwnLook(hero, setup.Id) && Setups.BannerFull(hero, setup));

    List<int> LookSteps(Card card)
    {
        var steps = new List<int>();
        for (int i = 0; i < LordLookCount; i++) steps.Add(i);
        if (card != null && ArmourEarned(card.setup)) steps.Add(ArmourStep);
        return steps;
    }

    Card ChosenCard => cards.FirstOrDefault(c => c.setup == selected);

    /// The chosen card shows a locked Lord look (a preview he cannot wear).
    bool PreviewLocked
    {
        get
        {
            var card = ChosenCard;
            return card != null && !card.armour && !LookOpen(shownLook);
        }
    }

    /// A Lord look opened that the arrows have not reached yet.
    bool LooksNew => GMMusterHall.Unlocked(lordWins) > DeedsStore.LooksSeen(hero);

    /// The Lord look a card's portrait wears: the shown one on the chosen card, else the worn one.
    int StageLook(Card card) => card != null && card.setup == selected ? shownLook : look;

    /// The Deed sentence that opens Lord look `index` ("Defeat 8 Lords as the Knight-Marshal.").
    string LookLock(int index) =>
        DeedsCatalogue.OfKind(DeedKind.LordWins).FirstOrDefault(d => d.Hero == hero && d.OpensLook == index)?.Sentence;

    /// What the chosen card's LOOK row and the band show now.
    internal string ShownLookName
    {
        get
        {
            var card = ChosenCard;
            return card == null ? null : LookNameOf(card);
        }
    }

    internal bool ShownLookLocked => PreviewLocked;

    /// Before the cards are drawn: when the chosen card changed, the old one goes back to what it wears and the new one
    /// shows what it wears.
    void SyncShown()
    {
        if (shownFor == selected) return;
        var old = cards.FirstOrDefault(c => c.setup == shownFor);
        bool oldPreviewed = old != null && (old.armour != DefaultArmour(old) || shownLook != look);
        shownFor = selected;
        shownLook = look;
        if (old != null)
        {
            old.armour = DefaultArmour(old);
            if (oldPreviewed) Restage(old);
        }
        var card = ChosenCard;
        if (card != null && card.armour != DefaultArmour(card))
        {
            card.armour = DefaultArmour(card);
            Restage(card);
        }
    }

    /// The LOOK arrows (keys while the LOOK row is focused, or a click): the next look in the list, round.
    void StepLook(int direction)
    {
        var card = ChosenCard;
        if (card == null || direction == 0 || !Ready || closing || leaving || confirm) return;
        var steps = LookSteps(card);
        if (steps.Count < 2) return;
        int at = steps.IndexOf(card.armour ? ArmourStep : shownLook);
        if (at < 0) at = 0;
        int next = steps[((at + (direction > 0 ? 1 : -1)) % steps.Count + steps.Count) % steps.Count];
        ShowLook(card, next);
    }

    void ShowLook(Card card, int step)
    {
        bool armour = step == ArmourStep;
        bool open = armour || LookOpen(step);
        // Running: view only. New march and start anew: an open look is worn at once (the hall's rule).
        bool wear = open && mode != Mode.Running;
        int before = look;
        card.armour = armour;
        shownLook = armour ? look : step;
        bool clicked = false;
        if (wear)
        {
            if (ArmourEarned(card.setup)) DeedsStore.SetOwnLook(hero, card.setup.Id, !armour);
            if (!armour && step != look)
            {
                look = step;
                var hall = Hall;
                if (hall)
                {
                    hall.SetLook(step); // the hall's look row: the slot wears it and saves it, the hall's body and step 1 follow
                    clicked = true;
                }
            }
        }
        if (!clicked) GMAudioButton.Click();
        // "New" by LOOK goes once the arrows reach a newly opened Lord look.
        if (!armour && step > 0 && LookOpen(step) && step > DeedsStore.LooksSeen(hero)) DeedsStore.MarkLooksSeen(hero, step);
        Debug.Log($"[Loadout] look hero={hero} loadout={card.setup.Id} shown={(armour ? "armour" : step.ToString())} " +
            $"name=\"{LookNameOf(card)}\" open={open} worn={look} {(wear ? "wearing" : "preview")}");
        Restage(card);
        Rebuild(LookKey);
        // Every other card shows his own look unless it wears its armour: they follow a new Lord look.
        if (look != before) StartCoroutine(RestageOthers(card));
    }

    /// A card's portrait again, at its old place on the stage row (after its look changed).
    void Restage(Card card)
    {
        if (card == null || !stages.TryGetValue(card.setup.Id, out var old) || old == null) return;
        int index = old.index;
        old.Release();
        stages.Remove(card.setup.Id);
        MakeStage(card, index);
    }

    IEnumerator RestageOthers(Card except)
    {
        foreach (var card in cards.ToList())
        {
            if (card == except || card.armour) continue;
            if (closing || leaving) yield break;
            Restage(card);
            yield return null;
        }
    }

    /// The LOOK row on the chosen card: the caption ("New" beside it), the look's name and the arrows, one focus cell.
    void BuildLookRow(RectTransform rect, Card card, string lookName, float w, float ly, float lookRowH)
    {
        // Centred in the middle of the card, clear of "New" on the right.
        var caption = Text(rect, "LOOK", 72, ly, w - 144, 32, LookSize, BronzeInk, align: TextAlignmentOptions.Midline, wrap: false);
        caption.characterSpacing = 2;
        if (LooksNew)
            Text(rect, "New", w - 8 - 62, ly, 62, 32, MinType, GoldInk, align: TextAlignmentOptions.MidlineRight, wrap: false);
        float ay = ly + 34;
        bool lockedLook = PreviewLocked;
        Text(rect, lookName, ArrowRoom, ay, w - 2 * ArrowRoom, lookRowH, LookSize, lockedLook ? MutedInk : ParchmentInk,
            align: TextAlignmentOptions.Midline, wrap: lookRowH > 44);
        // Inside the card, beside the name, at the mockup's size (about 26 x 34); stretched to the box so the sprite's own
        // margins cannot shrink it to a sliver.
        float arrowY = ay + lookRowH / 2 - 17;
        bool steps = LookSteps(card).Count > 1;
        var arrowInk = steps ? Color.white : WithAlpha(Color.white, .35f);
        lookLeft = style.Dress(rect, GMMenuDressingArt.Piece.LeftArrow, 8, arrowY, 26, 34, arrowInk, stretch: true);
        lookRight = style.Dress(rect, GMMenuDressingArt.Piece.RightArrow, w - 34, arrowY, 26, 34, arrowInk, stretch: true);
        lookLeft.raycastTarget = lookRight.raycastTarget = false;

        // The focus cell: the row under the caption (its glow behind the name), with a click target on each arrow.
        var row = Node(rect, "Look row", 0, ay - 4, w, lookRowH + 8);
        var glow = GMDeedsScreen.Img(row, Art.Glow, -20, -14, w + 40, lookRowH + 36, WithAlpha(GoldInk, .3f));
        glow.preserveAspect = false;
        glow.raycastTarget = false;
        glow.enabled = false;
        Hit(row);
        var cell = new Cell { rect = row, key = LookKey, glow = glow, submit = () => SubmitCard(card) };
        int index = cells.Count;
        HoverCell(row, index);
        cells.Add(cell);
        ArrowHit(row, "Look left", 0, -1, lookRowH + 8);
        ArrowHit(row, "Look right", w - ArrowRoom - 6, 1, lookRowH + 8);
    }

    void ArrowHit(RectTransform row, string name, float x, int direction, float h)
    {
        var hit = Node(row, name, x, 0, ArrowRoom + 6, h);
        Hit(hit);
        Hook(hit, EventTriggerType.PointerClick, _ =>
        {
            if (!Ready) return;
            FocusKey(LookKey);
            StepLook(direction);
        });
    }

    /// The band for a locked Lord look on the focused LOOK row: its name on the left, the padlock and its Deed's sentence on
    /// the right (the locked card's half).
    void KitLook()
    {
        Cap(kit, "LOOK", 26, 24, 312, BronzeInk);
        var name = Text(kit, ShownLookName ?? "", 26, 62, 312, 150, 30, ParchmentInk, align: TextAlignmentOptions.TopLeft);
        Fit(name, 150);
        var rod = GMDeedsScreen.Img(kit, Art.Rod, 346, 30, 12, 180, DividerInk, slice: 1, scale: .2f);
        rod.preserveAspect = false;
        LockHalf(NoBreak(LookLock(shownLook) ?? ""));
    }

    // ------------------------------------------------------------------ what the capture (and C5 tests) drive

    /// The LOOK arrows, as a key press on the focused LOOK row (direction -1 left, 1 right).
    internal void PressLook(int direction)
    {
        FocusKey(LookKey);
        StepLook(direction);
    }

    // ------------------------------------------------------------------ C6: what the charsel audit reads and drives

    /// The focused cell's key ("card.<id>", "look", "socket0", "night", "storm", "main", "second", "back", "deeds", "hero").
    internal string FocusedKey => focus >= 0 && focus < cells.Count ? cells[focus].key : null;

    /// The confirm dialog's focused button: "end" (END IT AND START ANEW) or "keep" (KEEP IT); null when shut.
    internal string DialogFocusKey => !confirm || dialogFocus < 0 || dialogFocus >= dialogCells.Count ? null
        : dialogFocus == 0 ? "end" : "keep";

    /// Runs a cell as Enter on it would (null when there is no such cell).
    internal bool PressCell(string key)
    {
        var cell = cells.Find(c => c.key == key);
        if (cell?.submit == null) return false;
        cell.submit();
        return true;
    }

    /// A cell's box on the screen (for a mouse test), or null.
    internal RectTransform CellRect(string key) => cells.Find(c => c.key == key)?.rect;

    /// C5: the caller takes the screen down after MARCH (the march-end path; over the hall, the hall's travel does it).
    internal void Dismiss()
    {
        if (closing) return;
        closing = true;
        ClosedFrame = Time.frameCount;
        MarkSeen();
        if (Current == this) Current = null;
        back = null;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
