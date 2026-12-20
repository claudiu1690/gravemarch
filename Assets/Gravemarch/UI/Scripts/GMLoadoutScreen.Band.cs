using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static GMMenuStyle;
using Art = GMDeedsArt.Art;
using Piece = GMMenuDressingArt.Piece;

/// Step 2's bottom band (C2, mockups charsel_redesign v2_2 .. v2_5, v2_7, v2_8; generators _build/v2_a.py, v2_b.py,
/// v2_c.py; modes and Back table: charsel_design3_v2 §3 and §5):
///  - the kit box (72, 800, 700 x 240): what the focused Loadout gives (the setup picker's own words: skill title and
///    Build.SkillDescription, Setups.Sentence / SentenceHeading / RuleSentence), the lock sentence on a locked card, or
///    the focused rune (name, Lord, its text) on a rune socket;
///  - RUNES (788, 800, 440 x 240): view only, the slot's two sockets by name;
///  - DIFFICULTY (1244, 800, 604 wide): Night and Storm;
///  - the summary row and the buttons: MARCH (new march), CONTINUE + START ANEW (running), MARCH + KEEP MY MARCH
///    (start anew), and the START ANEW confirm dialog (the hall's sentence; no difficulty pick in it).
/// Words on screen come from the game (Setups, DeedsCatalogue, RuneBook, the hall's campaign row and confirm sentence)
/// or the design's new lines; no hidden numbers.
internal sealed partial class GMLoadoutScreen
{
    internal enum Mode { New, Running, StartAnew }

    Mode mode;
    int tier = 1, dialogFocus, confirmFrame = -1;
    RectTransform frame, kit, confirm;
    string kitKey;
    readonly List<Cell> dialogCells = new();

    static readonly Color BandFill = Hex("#171c22"), SentenceInk = Hex("#e6dcc2"), DividerInk = Hex("#5a5d66");

    // The mockups' boxes in the 1920 x 1080 frame.
    const float BlockY = 800, BlockH = 240, KitX = 72, KitW = 700, RunesX = 788, RunesW = 440, DiffX = 1244, DiffW = 604;
    // Band sentences sit a little over the mockups' 24 (the body font draws small, lead's C1 check) and shrink to fit,
    // never under 24.
    const float SentenceSize = MinType, SmallSize = MinType; // C7: 24 px after the 80% scale

    internal Mode CurrentMode => mode;
    internal int Tier => tier;
    internal bool ConfirmOpen => confirm;
    internal RectTransform ConfirmRoot => confirm;

    bool StormOpen => slot?.StormOpen == true;
    int RunningTier => slot != null ? Mathf.Clamp(slot.Tier, 1, 2) : 1;
    bool CanChoose => mode != Mode.Running && !confirm && !closing && !leaving;
    SetupDef MarchSetup() => Setups.Resolve(hero, slot?.SetupId);

    /// The battle the running march stands at (the hall's own count).
    int BattleNumber => slot == null ? 1 : Mathf.Clamp((slot.march?.cleared ?? slot.taken) + 1, 1, MarchRun.Steps);

    // ------------------------------------------------------------------ building the band

    void BuildBand()
    {
        // A full-frame node, so every box below uses the mockups' own coordinates.
        frame = Node(band, "Band frame", -BandX, -BandY, 1920, 1080);
        kit = Node(frame, "Kit", KitX, BlockY, KitW, BlockH);
        kitKey = null;
        BuildRunes();
        float bottom = BuildDifficulty();
        BuildActions(bottom);
    }

    // ------------------------------------------------------------------ the kit box

    /// Draws the kit for the focused cell: a rune socket holding a rune shows the rune; a card shows its own kit (a locked
    /// card: its first half and the lock sentence); anything else shows the chosen Loadout.
    void RefreshKit()
    {
        if (!kit) return;
        var cell = focus >= 0 && focus < cells.Count ? cells[focus] : null;
        var rune = cell?.rune;
        var card = cell?.card;
        var setup = card?.setup ?? selected;
        bool locked = card != null && !card.open;
        // C5: the LOOK row on a locked Lord look shows that look and the Deed that opens it.
        bool lookLocked = cell != null && cell.key == LookKey && PreviewLocked;
        string key = rune != null ? "rune." + rune.Id : lookLocked ? $"look.{shownLook}" : $"setup.{setup?.Id}.{locked}";
        if (key == kitKey) return;
        kitKey = key;
        for (int i = kit.childCount - 1; i >= 0; i--)
        {
            var child = kit.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
        GMDeedsScreen.Plate(kit, "Kit plate", 0, 0, KitW, BlockH, BandFill, Art.DetailFrame);
        if (rune != null) KitRune(rune);
        else if (lookLocked) KitLook();
        else if (setup != null) KitFor(setup, locked);
    }

    void KitFor(SetupDef setup, bool locked)
    {
        var colours = PaletteOf(setup);
        string attack = DeedsCatalogue.AttackId(hero), weapon = DeedsCatalogue.WeaponName(hero);
        // Left: what he holds at the start (the picker's first section).
        if (setup.HasDomain)
            Section(0, "YOU BEGIN WITH", SkillIcon(setup.StarterId), null, colours, DeedsCatalogue.SkillTitle(setup.StarterId),
                SkillText(setup.StarterId), false);
        else if (setup.Rule)
            Section(0, "THE RULE", GMDeedsArt.Get(RuleIcon(setup)), GoldInk, colours, setup.Name, Setups.RuleSentence(setup), false);
        else
            Section(0, "YOU BEGIN WITH", SkillIcon(attack), null, colours, weapon, SkillText(attack), false);

        var rod = GMDeedsScreen.Img(kit, Art.Rod, 346, 30, 12, 180, DividerInk, slice: 1, scale: .2f);
        rod.preserveAspect = false;

        // Right: the lock on a locked card, else the picker's second section.
        if (locked) LockHalf(NoBreak(Setups.LockSentence(hero, setup) ?? ""));
        else if (setup.HasDomain)
        {
            // The Paths count only when the weapon sentence leaves its row free (the Knight's Bone sentence runs long).
            string sentence = Setups.Sentence(setup) ?? "";
            bool roomForFoot = Measure(NoBreak(sentence), SmallSize, KitW - 28 - (366 + 84 + 14)).y <= 132;
            Section(1, Setups.SentenceHeading(setup), GMDeedsArt.Get(Art.IconNone), colours.ink, colours, null,
                sentence, roomForFoot && PathsFoot(setup, colours));
        }
        else if (setup.Rule)
            Section(1, "YOU BEGIN WITH", SkillIcon(attack), null, colours, null, $"Your {weapon} and no skill in hand.", false);
        else
            Section(1, "YOUR SKILLS", GMDeedsArt.Get(Art.Mark), colours.ink, colours, null,
                $"No skill in hand. All {Number(Gravemarch.Core.Build.MaxSlots)} skill slots are your choice.", false);
    }

    /// One half of the kit box (v2_c.py kitband): caption with its rule, an 84 px badge, then a name (36) over the sentence,
    /// or the sentence alone beside the badge. footed: the right half keeps its foot row for the Paths count.
    void Section(int column, string caption, Sprite icon, Color? iconTint, GMDeedsScreen.Palette colours, string title,
        string sentence, bool footed)
    {
        float c = column == 0 ? 26 : 366, capW = column == 0 ? 312 : 308, d = 84, tx = c + d + 14;
        float tw = column == 0 ? 340 - tx : KitW - 28 - tx;
        Cap(kit, caption, c, 24, capW, BronzeInk);
        var glow = GMDeedsScreen.Img(kit, Art.Glow, c + d / 2 - 70, 76 + d / 2 - 70, 140, 140, WithAlpha(colours.ink, .25f));
        glow.preserveAspect = false;
        Badge(kit, icon, c, 76, d, colours.seal, dim: false, gold: false, iconTint: iconTint);
        if (!string.IsNullOrEmpty(title))
        {
            var name = Text(kit, title.ToUpperInvariant(), tx, 62, tw, 46, 36, ParchmentInk, heading: true, wrap: false);
            GMDeedsScreen.FitHeading(name, 26);
            if (!string.IsNullOrEmpty(sentence))
            {
                var line = Text(kit, sentence, tx, 110, tw, BlockH - 110 - 10, SentenceSize, SentenceInk, align: TextAlignmentOptions.TopLeft);
                Fit(line, BlockH - 110 - 10);
            }
        }
        else if (!string.IsNullOrEmpty(sentence))
        {
            // Beside the badge, centred on it (v2_c: y 66, 120 tall); above the foot row when there is one.
            float top = footed ? 50 : 40, h = footed ? 132 : 172;
            var line = Text(kit, NoBreak(sentence), tx, top, tw, h, SentenceSize, SentenceInk);
            Fit(line, h);
        }
    }

    /// "Frost Paths 4 of 6" under the weapon sentence (the picker's count: the hero's Paths of that Domain, done of all).
    bool PathsFoot(SetupDef setup, GMDeedsScreen.Palette colours)
    {
        var rows = DeedsCatalogue.Banner(hero, setup.Domain).ToList();
        if (rows.Count == 0) return false;
        int done = rows.Count(d => DeedsStore.IsDone(d.Id));
        float x = 366 + 84 + 14, w = KitW - 26 - x;
        GMDeedsScreen.Img(kit, Art.Line, x, 186, 200, 10, WithAlpha(FootRuleInk, .9f), scale: .22f);
        var foot = Text(kit, $"<color=#{ColorUtility.ToHtmlStringRGB(colours.ink)}>{setup.Domain} Paths</color> {done} of {rows.Count}",
            x, 194, w, 32, SmallSize, GoldInk, wrap: false);
        foot.name = "Paths count";
        FitWidth(foot);
        return true;
    }

    /// A locked card's right half: the padlock and the one sentence that opens it.
    void LockHalf(string sentence)
    {
        const float c = 366;
        var shadow = GMDeedsScreen.Img(kit, Art.Glow, c + 22 - 40, 120 - 40, 80, 80, new Color(0, 0, 0, .7f));
        shadow.preserveAspect = false;
        GMDeedsScreen.Img(kit, Art.Lock, c, 98, 44, 44, WithAlpha(ParchmentInk, .95f));
        var line = Text(kit, sentence, c + 60, 30, KitW - 28 - (c + 60), 180, SentenceSize, ParchmentInk);
        Fit(line, 180);
    }

    /// A focused rune (v2_b.py band_rune): the stone badge, its name, its Lord, a rule and what it does.
    void KitRune(DomainRune rune)
    {
        var colours = GMDeedsScreen.Colours(GMDeedsScreen.WardOf(rune.Domain));
        const float bx = 30, by = 30, d = 104;
        var glow = GMDeedsScreen.Img(kit, Art.Glow, bx + d / 2 - d * .95f, by + d / 2 - d * .95f, d * 1.9f, d * 1.9f,
            WithAlpha(colours.ink, .28f));
        glow.preserveAspect = false;
        Badge(kit, style.Art ? style.Art.RuneStone(rune.Domain) : null, bx, by, d, colours.seal, dim: false, gold: false,
            iconTint: colours.ink);
        float tx = bx + d + 26, tw = KitW - 28 - tx;
        // C7: the name never under MinType (the type floor would lift a smaller fit back over the Lord's row).
        var name = Text(kit, rune.Name.ToUpperInvariant(), tx, 16, tw, 46, 36, ParchmentInk, heading: true, wrap: false);
        GMDeedsScreen.FitHeading(name, MinType);
        var lord = Text(kit, rune.Lord, tx, 68, tw, 32, SmallSize, BronzeInk, wrap: false);
        FitWidth(lord);
        GMDeedsScreen.Img(kit, Art.Line, tx, 106, KitW - 40 - tx, 10, WithAlpha(RuleInk, .85f), scale: .22f);
        var line = Text(kit, rune.Line, 30, 120, KitW - 60, 110, SentenceSize, SentenceInk);
        Fit(line, 110);
    }

    // ------------------------------------------------------------------ RUNES

    void BuildRunes()
    {
        const float X = RunesX, Y = BlockY, W = RunesW;
        GMDeedsScreen.Plate(frame, "Runes plate", X, Y, W, BlockH, BandFill, Art.DetailFrame);
        if (mode == Mode.StartAnew) CaptionWithClause("RUNES ·", "lost when you start anew", X + 26, Y + 24, W - 52);
        else Cap(frame, "RUNES", X + 26, Y + 24, W - 52, BronzeInk);
        var pouch = slot?.Runes;
        bool any = pouch != null && (pouch.Socketed(0) != null || pouch.Socketed(1) != null || pouch.SaveOwned().Count > 0);
        if (!any)
        {
            var none = Text(frame, "No runes yet. Win them from Lords and Captains on the march.", X + 30, Y + 66, W - 60, 150,
                SentenceSize, MutedInk, align: TextAlignmentOptions.Midline);
            Fit(none, 150);
            return;
        }
        bool staff = hero == DeedsCatalogue.Sorcerer;
        for (int i = 0; i < RuneBook.SocketCount; i++)
            SocketRow(i, staff ? (i == 0 ? "HEAD" : "SHAFT") : (i == 0 ? "HILT" : "TIP"), pouch.Socketed(i), X, Y + 66 + 74 * i, W);
    }

    /// One socket (v2_c.py runes): the socket ring, its name, then the rune's name in gold, or "Empty" and where runes
    /// are socketed. The whole row is one focus cell; a held rune fills the kit box while it is focused.
    void SocketRow(int index, string socketName, DomainRune rune, float X, float ry, float W)
    {
        var glow = GMDeedsScreen.Img(frame, Art.Glow, X + 10, ry - 14, W - 20, 84, WithAlpha(GoldInk, .26f));
        glow.preserveAspect = false;
        glow.enabled = false;
        float cy = rune != null ? ry + 28 : ry + 32;
        if (rune != null)
        {
            var colours = GMDeedsScreen.Colours(GMDeedsScreen.WardOf(rune.Domain));
            style.Socket(frame, X + 27, cy - 29, 58, style.Art ? style.Art.RuneStone(rune.Domain) : null, Bronze, colours.ink);
        }
        else style.Socket(frame, X + 27, cy - 29, 58, null, Bronze);
        var label = Text(frame, socketName, X + 98, ry, 90, rune != null ? 56 : 32, SmallSize, BronzeInk, wrap: false);
        label.characterSpacing = 1;
        float lw = Mathf.Ceil(label.GetPreferredValues(socketName, 9999, 9999).x) + 2;
        label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, lw);
        float nx = X + 98 + Mathf.Max(60, lw) + 14, nw = X + W - 20 - nx;
        if (rune != null)
        {
            // C7 (owner rule: rune names stay whole): the full name wraps to two rows, set a little tighter so both
            // rows sit inside the socket's 74 px row.
            var name = Text(frame, rune.Name, nx, ry - 4, nw, 76, SmallSize, GoldInk);
            name.lineSpacing = -12;
            Fit(name, 76);
        }
        else
        {
            Text(frame, "Empty", nx, ry, nw, 32, SmallSize, MutedInk, wrap: false);
            var hint = Text(frame, "Socket a rune on the march.", X + 98, ry + 34, W - 116, 32, SmallSize, MutedInk, wrap: false);
            FitWidth(hint);
        }
        var area = Node(frame, "Socket " + socketName, X + 14, ry - 8, W - 28, 70);
        var cell = AddAreaCell(area, "socket" + index, glow);
        cell.socket = index;
        cell.rune = rune;
    }

    /// "RUNES ·" in bronze, the clause in parchment, then the diamond and the rule (v2_c.py cap2 with extra).
    void CaptionWithClause(string caption, string clause, float x, float y, float w)
    {
        var head = Text(frame, caption, x, y, w, 28, SmallSize, BronzeInk, wrap: false);
        head.characterSpacing = 2;
        float hw = Mathf.Ceil(head.GetPreferredValues(caption, 9999, 9999).x) + 4;
        head.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, hw);
        var tail = Text(frame, clause, x + hw + 6, y, w - hw - 6, 28, SmallSize, ParchmentInk, wrap: false);
        float cw = Mathf.Ceil(tail.GetPreferredValues(clause, 9999, 9999).x) + 4;
        tail.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Min(cw, w - hw - 6));
        float end = hw + 6 + cw;
        if (end + 22 > w) return;
        GMDeedsScreen.Img(frame, Art.Pip, x + end + 6, y + 9, 10, 10, BronzeInk);
        if (end + 74 <= w) GMDeedsScreen.Img(frame, Art.Line, x + end + 26, y + 7, w - end - 26, 14, WithAlpha(BronzeInk, .85f), scale: .22f);
    }

    // ------------------------------------------------------------------ DIFFICULTY

    string DifficultyText()
    {
        if (mode == Mode.Running) return $"This campaign: {(tier == 2 ? "Storm" : "Night")}";
        if (!StormOpen) return "Defeat the Pale Regent to open the Storm.";
        return tier == 2
            ? "Tougher foes. More elite battles. A captain in every last wave. Elite battles give Domain points. Lord wins are marked on the DOMAINS tab."
            : "Storm: tougher foes. Elite battles give Domain points.";
    }

    /// Night and Storm (v2_b.py difficulty): the picked one gold, Storm padlocked until the Pale Regent falls; running,
    /// the plates do not react. Returns the box's foot (the summary row sits under it).
    float BuildDifficulty()
    {
        const float X = DiffX, Y = BlockY, W = DiffW;
        bool running = mode == Mode.Running, open = StormOpen;
        string words = DifficultyText();
        float textH = Mathf.Ceil(Measure(words, SmallSize, W - 52).y);
        // New march: the mockups' 156 (one or two rows); running and start anew: 108 for one row, so the summary row
        // and its second button fit above the main button (v2_c.py); taller only when the words need it.
        float h = mode == Mode.New ? Mathf.Max(156, 66 + textH + 14) : Mathf.Max(108, 66 + textH + 12);
        GMDeedsScreen.Plate(frame, "Difficulty plate", X, Y, W, h, BandFill, Art.DetailFrame);
        CaptionWithPip("DIFFICULTY", X + 24, Y + 26);

        var night = style.Button(frame, "Night", X + 196, Y + 14, 176, () => ChooseTier(1), 52);
        Caption(night, 26);
        // C7: Storm 210 wide, room for the lock and 24 px words.
        var storm = style.Button(frame, "Storm", X + 384, Y + 14, 210, () => ChooseTier(2), 52,
            icon: open ? (Piece?)null : Piece.Lock);
        Caption(storm, 26);
        night.interactable = !running || tier == 1;
        storm.interactable = open && (!running || tier == 2);
        var picked = tier == 2 ? storm : night;
        picked.SetPicked(true);
        picked.SetFocusHighlight(true); // the picked difficulty is gold, as the mockups
        if (!running)
        {
            var nightCell = AddButtonCell(night, "night", () => ChooseTier(1));
            nightCell.keepLit = tier == 1;
            if (open)
            {
                var stormCell = AddButtonCell(storm, "storm", () => ChooseTier(2));
                stormCell.keepLit = tier == 2;
            }
        }

        var line = Text(frame, words, X + 26, Y + 66, W - 52, h - 66 - 10, SmallSize,
            running || !open ? MutedInk : SentenceInk, align: TextAlignmentOptions.Midline);
        line.name = "Difficulty words";
        NoWidow(line);
        return Y + h;
    }

    /// A caption with its diamond and no rule (v2_a.py cap2 tail=False).
    void CaptionWithPip(string caption, float x, float y)
    {
        var label = Text(frame, caption, x, y, 300, 28, SmallSize, BronzeInk, wrap: false);
        label.characterSpacing = 2;
        float tw = Mathf.Ceil(label.GetPreferredValues(caption, 9999, 9999).x) + 4;
        label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, tw);
        GMDeedsScreen.Img(frame, Art.Pip, x + tw + 6, y + 9, 10, 10, BronzeInk);
    }

    void ChooseTier(int value)
    {
        if (!CanChoose || value == tier || value == 2 && !StormOpen) return;
        GMAudioButton.Click();
        tier = value;
        Rebuild(value == 2 ? "storm" : "night");
    }

    // ------------------------------------------------------------------ summary row and buttons

    void BuildActions(float top)
    {
        const float X = DiffX, W = DiffW;
        if (mode == Mode.New)
        {
            // v2_a.py marchrow: the summary centred over a full-width MARCH.
            float sy = top + 4;
            var summary = Text(frame, $"{DeedsCatalogue.HeroName(hero)} · {selected?.Name} · {(tier == 2 ? "Storm" : "Night")}",
                X, sy, W, 32, SmallSize, ParchmentInk, align: TextAlignmentOptions.Midline, wrap: false);
            summary.name = "Summary";
            FitWidth(summary);
            float my = sy + 36;
            MainButton("MARCH", X, my, W, Mathf.Clamp(1072 - my, 52, 64));
            return;
        }
        // v2_c.py actions: the summary on the left, the 220 x 52 second button on its right, the main button under them.
        bool running = mode == Mode.Running;
        float ry = top + 8;
        string words = running ? RunningLine() : $"Ends your march at battle {BattleNumber}.";
        var row = Text(frame, words, X + 4, ry, 372, 52, SmallSize, ParchmentInk, wrap: false);
        row.name = "Summary";
        FitWidth(row);
        Action second = running ? (Action)EnterStartAnew : KeepMarch;
        var button = style.Button(frame, running ? "START ANEW" : "KEEP MY MARCH", X + W - 220, ry, 220, second, 52);
        Caption(button, SmallSize);
        AddButtonCell(button, "second", second);
        float mainY = ry + 60;
        MainButton(running ? "CONTINUE" : "MARCH", X, mainY, W, Mathf.Clamp(1074 - mainY, 48, 64));
    }

    void MainButton(string caption, float x, float y, float w, float h)
    {
        var main = style.Button(frame, caption, x, y, w, March, h);
        Caption(main, 34);
        main.SetPicked(true);
        main.SetFocusHighlight(true); // the main action is always lit gold (the mockups' focus plate)
        var cell = AddButtonCell(main, "main", March);
        cell.keepLit = true;
        var glow = GMDeedsScreen.Img(frame, Art.Glow, x - 40, y - 26, w + 80, h + 52, WithAlpha(GoldInk, .3f));
        glow.preserveAspect = false;
        glow.transform.SetSiblingIndex(main.transform.GetSiblingIndex());
        glow.enabled = false;
        cell.glow = glow;
    }

    /// The hall's CAMPAIGN row: "Battle 5 of 14 · Level 12 · Rimebound" (GMMusterHall, A5).
    string RunningLine()
    {
        // C3: one row with step 1 ("On the march"); a march from before Loadouts reads as the plain Loadout.
        return GMHeroStep.MarchLine(hero, slot);
    }

    // ------------------------------------------------------------------ modes

    /// START ANEW (running): opens no dialog; the cards and difficulty become choosable. A new march opens on Night.
    void EnterStartAnew()
    {
        if (mode != Mode.Running || closing || leaving) return;
        GMAudioButton.Click();
        mode = Mode.StartAnew;
        tier = 1;
        Debug.Log($"[Loadout] start anew hero={hero}");
        Rebuild(CardKey(selected));
    }

    /// KEEP MY MARCH (and Esc in start anew): back to running, the march's own Loadout and difficulty.
    void KeepMarch()
    {
        if (mode != Mode.StartAnew || closing || leaving) return;
        CloseConfirm();
        GMAudioButton.Click();
        mode = Mode.Running;
        tier = RunningTier;
        selected = MarchSetup();
        Rebuild("second");
    }

    void Continue()
    {
        if (closing || leaving || confirm || mode != Mode.Running) return;
        leaving = true;
        MarkSeen();
        Debug.Log($"[Loadout] continue hero={hero} look={look}");
        proceed?.Invoke();
    }

    /// MARCH in start anew: the hall's START ANEW dialog with its difficulty pick removed; opens on KEEP IT.
    void OpenConfirm()
    {
        if (confirm || closing || leaving || mode != Mode.StartAnew) return;
        GMAudioButton.Click();
        string message = NoBreak($"This ends the {DeedsCatalogue.HeroName(hero)}’s campaign at battle {BattleNumber}. " +
            "His Deeds and looks are kept. His runes are lost.");
        var window = style.Dialog(screen, "START ANEW", message, out var shade, 60);
        confirm = shade;
        confirm.SetAsLastSibling();
        dialogCells.Clear();
        var end = style.Button(window, "END IT AND START ANEW", 32, 310, 432, ConfirmStartAnew, 64);
        Caption(end, 26);
        var keep = style.Button(window, "KEEP IT", 480, 310, 244, CloseConfirm, 64);
        Caption(keep, 26);
        AddDialogCell(end, ConfirmStartAnew);
        AddDialogCell(keep, CloseConfirm);
        FloorType(window);
        FocusDialog(1);
        confirmFrame = Time.frameCount;
        GMAudioButton.Bind(confirm);
    }

    void AddDialogCell(GMMenuButton button, Action submit)
    {
        var rect = (RectTransform)button.transform;
        int index = dialogCells.Count;
        Hook(rect, EventTriggerType.PointerEnter, _ => { if (MouseLive) FocusDialog(index); });
        dialogCells.Add(new Cell { rect = rect, button = button, submit = submit, key = "dialog" + index });
    }

    /// KEEP IT / Esc: the dialog shuts; the screen stays in start anew.
    void CloseConfirm()
    {
        if (!confirm) return;
        var shade = confirm;
        confirm = null;
        dialogCells.Clear();
        shade.gameObject.SetActive(false);
        Destroy(shade.gameObject);
        if (focus >= 0 && focus < cells.Count) Paint(cells[focus], true);
    }

    void ConfirmStartAnew()
    {
        if (!confirm || closing || leaving) return;
        string id = selected.Id;
        leaving = true;
        MarkSeen();
        CloseConfirm();
        Debug.Log($"[Loadout] end and start anew hero={hero} loadout={id} tier={tier} look={look}");
        startAnew?.Invoke(id, tier, look);
    }

    // ------------------------------------------------------------------ cells and words

    /// A focus cell with no button (a rune socket row): hover focuses it; it does nothing on Enter (runes are view only).
    Cell AddAreaCell(RectTransform rect, string key, Image glow)
    {
        Hit(rect);
        var cell = new Cell { rect = rect, key = key, glow = glow };
        HoverCell(rect, cells.Count);
        cells.Add(cell);
        return cell;
    }

    /// Shrinks a wrapping label (never under 24) until it fits its height; returns the height it takes.
    static float Fit(TMP_Text label, float maxH)
    {
        float w = label.rectTransform.rect.width;
        float h = label.GetPreferredValues(label.text, w, 9999).y;
        while (h > maxH + .5f && label.fontSize > SmallSize)
        {
            label.fontSize = label.fontSizeMax = Mathf.Max(SmallSize, label.fontSize - 1);
            h = label.GetPreferredValues(label.text, w, 9999).y;
        }
        NoWidow(label);
        return h;
    }

    /// The owner's rule: no word alone on a wrapped label's last row. When it would be, the last two words are joined by a
    /// non-breaking space so the word before comes down with it.
    internal static void NoWidow(TMP_Text label)
    {
        if (!label || label.textWrappingMode == TextWrappingModes.NoWrap) return;
        label.ForceMeshUpdate();
        var info = label.textInfo;
        if (info == null || info.lineCount < 2 || info.lineInfo[info.lineCount - 1].wordCount != 1) return;
        string text = label.text;
        int last = text.TrimEnd().LastIndexOf(' ');
        if (last <= 0) return;
        int rows = info.lineCount;
        label.text = text.Substring(0, last) + "\u00A0" + text.Substring(last + 1);
        label.ForceMeshUpdate();
        // Undo it when the join only moves the lone word up a row ("Finish any Blood Path / with / the Knight-Marshal.")
        // or adds a row: a lone word in the middle is no better than one at the end.
        info = label.textInfo;
        bool lone = info.lineCount > rows;
        for (int i = 0; i < info.lineCount && !lone; i++) lone = info.lineInfo[i].wordCount <= 1 && info.lineCount > 1;
        if (lone) { label.text = text; label.ForceMeshUpdate(); }
    }

    /// Shrinks a one-row label (never under 24) until it fits its width.
    static void FitWidth(TMP_Text label)
    {
        float w = label.rectTransform.rect.width;
        while (label.GetPreferredValues(label.text, 9999, 9999).x > w + .5f && label.fontSize > SmallSize)
            label.fontSize = label.fontSizeMax = Mathf.Max(SmallSize, label.fontSize - 1);
    }

    // The skill words (SkillText, SkillIcon, Number), first written for the old picker C6 removed.
    static string SkillText(string id) => BuildData.Skill(id) is SkillDef skill ? Gravemarch.Core.Build.SkillDescription(skill) : "";

    static Sprite SkillIcon(string id)
    {
        var skill = id == null ? null : BuildData.Skill(id);
        var icon = skill != null ? Gravemarch.Core.Build.SkillIcon(skill) : null;
        return icon ? icon : GMDeedsArt.Get(Art.Trophy);
    }

    static string Number(int n) => n switch
    {
        2 => "two", 3 => "three", 4 => "four", 5 => "five", 6 => "six", 7 => "seven", 8 => "eight", 9 => "nine",
        _ => n.ToString(),
    };

    // ------------------------------------------------------------------ what the capture (and C3 tests) drive

    /// Choose a Loadout by setup id, as a click would (new march and start anew only).
    internal bool ChooseLoadout(string id)
    {
        var setup = Setups.Find(id);
        if (setup == null || !setup.For(hero)) return false;
        if (setup != selected) Choose(setup);
        return selected == setup;
    }

    internal void PressMain() => cells.Find(c => c.key == "main")?.submit?.Invoke();
    internal void PressSecond() => cells.Find(c => c.key == "second")?.submit?.Invoke();
}
