using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static GMMenuStyle;
using Art = GMDeedsArt.Art;

/// Character select C1 (2026-12-19): step 2, LOADOUT ("The Two Steps", docs/briefs/charsel_design3_v2_2026-12-19.md,
/// mockups charsel_redesign/v2_2 .. v2_5, generators _build/v2_a.py and v2_b.py). A stand-alone overlay canvas drawn in
/// the 1920 x 1080 frame and scaled like the setup picker (FitMenu): the top row (BACK, DEEDS, HERO plate, LOADOUT tab),
/// the LOADOUTS / HARD LOADOUTS captions and the seven cards built from Setups, DeedsStore and SetupLooks, each with its
/// own live portrait stage (GMLoadoutScreen.Stages.cs). The bottom band (kit, RUNES, DIFFICULTY, MARCH) is C2's: this
/// round only keeps its area (y 800 and down) empty. C3: the Muster Hall opens it from step 1 (GMMusterHall.OpenLoadout).
/// Code names stay Setups / SetupDef; the screen never shows the word (it says Loadout).
internal sealed partial class GMLoadoutScreen : MonoBehaviour
{
    internal static GMLoadoutScreen Current { get; private set; }
    internal static bool IsOpen => Current;

    /// The frame the screen shut on: a screen under it ignores that frame's Esc / Back so one press does not close two.
    internal static int ClosedFrame { get; private set; } = -1;

    /// Open now, or shut this frame.
    internal static bool Busy => IsOpen || ClosedFrame == Time.frameCount;

    // The mockups' colours (charsel_redesign/_build/lib.py).
    static readonly Color ParchmentInk = Hex("#F1E3C2"), MutedInk = Hex("#BDB7AA"), GoldInk = Hex("#F2C25A"),
        BronzeInk = Hex("#B98C58"), CardFill = Hex("#1a1f25"), LockedFill = Hex("#15181c"), RuleInk = Hex("#6d6458"),
        FootRuleInk = Hex("#4d4a46");

    // The mockups' layout (v2_a.py / v2_b.py), in the 1920 x 1080 frame.
    const float TopY = 24, TopH = 56, CaptionY = 96, CardX = 72, CardStep = 256, CardY = 130, CardW = 240, CardH = 640;

    /// The bottom band's area (kit, RUNES, DIFFICULTY, summary and buttons): C2 draws into Band.
    internal const float BandX = 72, BandY = 800, BandW = 1776, BandH = 260;

    /// C7 (owner: "character select is huge"): both steps draw at 80% of the 1920 x 1080 frame, centred, so the hall
    /// shows around them. One factor on the content root scales cards, bands, buttons, the dialog and the stages'
    /// pictures together.
    internal const float CharselScale = .8f;

    /// The smallest type size in the frame: 24 px on a 1080 screen after the 80% scale (24 / .8).
    internal const float MinType = 30;

    /// Puts the 80% scale on a step's content root (stretched over the screen; the scale pivots on its centre).
    internal static void ScaleContent(RectTransform content)
    {
        content.pivot = new Vector2(.5f, .5f);
        content.localScale = new Vector3(CharselScale, CharselScale, 1);
    }

    /// Lifts every label under root that would draw under 24 px after the scale (button captions, the dialog) to MinType.
    internal static void FloorType(Transform root)
    {
        if (!root) return;
        foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (label.fontSize >= MinType - .01f) continue;
            label.enableAutoSizing = false;
            label.fontSizeMin = Mathf.Min(label.fontSizeMin, MinType);
            label.fontSize = label.fontSizeMax = MinType;
            // C7: a one-row caption laid out at its old size (button captions next to an icon) grows to fit the new size
            // instead of ending in "…"; it grows evenly on both sides so a centred caption stays centred.
            if (label.textWrappingMode == TextWrappingModes.NoWrap || label.overflowMode == TextOverflowModes.Ellipsis)
            {
                float need = Mathf.Ceil(label.GetPreferredValues(label.text, 9999, 9999).x) + 4;
                var r = label.rectTransform;
                if (need > r.rect.width) r.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, need);
            }
        }
    }

    sealed class Cell
    {
        public RectTransform rect;
        public Image glow;
        public GMMenuButton button;
        public Card card;
        public Action submit;
        public string key;
        public bool keepLit;
        /// C2: a RUNES socket row (-1 none) and the rune it holds (null when empty).
        public int socket = -1;
        public DomainRune rune;
    }

    readonly List<Cell> cells = new();
    readonly HashSet<string> fresh = new(), seen = new();
    string hero, lastUsed, openOn;
    int heroIndex, look, focus = -1, openedFrame;
    Campaign slot;
    SetupDef selected;
    // C2: MARCH (new march), CONTINUE, END IT AND START ANEW. The caller (C3) does the game's work; this screen never
    // begins or ends a march itself.
    Action<string, int, int> march, startAnew;
    Action proceed;
    Action back;
    HeroDef heroBefore;   // C3: HeroKit as it was before this screen set it to its hero (put back on Back)
    Canvas canvas;
    CanvasGroup fade;
    GMMenuStyle style;
    RectTransform content, screen, band;
    bool closing, leaving, stickRepeating;
    float nextMove;

    // ------------------------------------------------------------------ what later rounds read and hook

    /// DEEDS: when set, the button runs this instead of opening the DEEDS page over the screen (C3).
    internal Action DeedsRequested;

    /// The HERO plate: when set, the plate runs this (C3: back to step 1); else it shuts the screen as BACK does.
    internal Action HeroRequested;

    /// The focused card changed (a locked card is focused but never chosen): C2 shows its kit in the band.
    internal event Action<SetupDef> FocusChanged;

    /// The chosen (gold) card changed.
    internal event Action<SetupDef> ChosenChanged;

    /// The stages are built and the opening fade is done: input is live.
    internal bool Ready { get; private set; }

    internal string Hero => hero;
    internal int HeroIndex => heroIndex;
    internal int Look => look;
    internal Campaign Slot => slot;
    internal SetupDef Selected => selected;
    internal SetupDef Focused => focus >= 0 && focus < cells.Count ? cells[focus].card?.setup : null;
    internal RectTransform ScreenRoot => screen;

    /// The empty area C2 fills (BandX, BandY, BandW, BandH in the 1920 x 1080 frame); made again on every rebuild.
    internal RectTransform Band => band;

    /// Runs after every rebuild of the screen (C2 draws its band here).
    internal event Action<RectTransform> Rebuilt;

    // ------------------------------------------------------------------ open and close

    /// Opens step 2 for a hero (0 the Knight-Marshal, 1 the Sorcerer) wearing his Lord look `look`, with his saved slot
    /// (runes on the portraits; null when none). onMarch gets the chosen Loadout's setup id; onBack runs after the screen
    /// shuts. The short form the hall used before C5 (C6 removed the old picker it mirrored).
    internal static GMLoadoutScreen Open(int heroIndex, int look, Campaign slot, Action<string> onMarch, Action onBack) =>
        Open(heroIndex, look, slot, (id, _, _) => onMarch?.Invoke(id), null, null, onBack);

    /// C2: the full shape. A slot whose march runs (Campaign.CanContinue) opens in running mode (CONTINUE, START ANEW);
    /// else new-march mode on `tier` (1 Night, 2 Storm when open; a new march opens on Night). Callbacks get the chosen
    /// Loadout's setup id, the difficulty (1 or 2) and the look index:
    /// onMarch (new march), onContinue (running), onStartAnew (after END IT AND START ANEW in the confirm dialog).
    /// C5: newMarch opens in new-march mode whatever the slot holds (Change Loadout on the march end); openOn chooses that
    /// Loadout when it can be begun (the last march's), else the last used one as before.
    internal static GMLoadoutScreen Open(int heroIndex, int look, Campaign slot, Action<string, int, int> onMarch,
        Action onContinue, Action<string, int, int> onStartAnew, Action onBack, int tier = 1, bool newMarch = false,
        string openOn = null)
    {
        if (Current) return Current;
        var host = new GameObject("Loadout screen", typeof(RectTransform));
        var screen = host.AddComponent<GMLoadoutScreen>();
        screen.heroIndex = Mathf.Clamp(heroIndex, 0, 1);
        screen.hero = screen.heroIndex == 1 ? DeedsCatalogue.Sorcerer : DeedsCatalogue.Knight;
        screen.look = Mathf.Max(0, look);
        screen.slot = slot;
        screen.march = onMarch;
        screen.proceed = onContinue;
        screen.startAnew = onStartAnew;
        screen.back = onBack;
        screen.mode = !newMarch && slot?.CanContinue == true ? Mode.Running : Mode.New;
        screen.openOn = openOn;
        screen.tier = screen.mode == Mode.Running ? screen.RunningTier : tier == 2 && slot?.StormOpen == true ? 2 : 1;
        // C3: the rune sentences read HeroKit.Current (DomainRune.Line), so the screen's hero is the game's hero while it
        // is open; Back puts the old one back, MARCH leaves it (GM.BeginHeroMarch sets the same hero).
        screen.heroBefore = HeroKit.Current;
        HeroKit.Set(screen.hero);
        Current = screen;
        screen.BuildScreen();
        return screen;
    }

    /// A Loadout can be begun: open for this hero; the sandbox exe may begin any ("pick any", as the picker).
    bool Pickable(SetupDef setup)
    {
#if GM_SANDBOX
        return setup != null;
#else
        return setup != null && Setups.Unlocked(hero, setup);
#endif
    }

    void BuildScreen()
    {
        openedFrame = Time.frameCount;
        CollectCards();
        // The Loadout last used is chosen (if it can still be begun), else the plain one (the picker's rule).
        var last = Setups.Find(DeedsStore.LastSetup(hero));
        lastUsed = last != null && last.For(hero) ? last.Id : null;
        selected = last != null && last.For(hero) && Pickable(last) ? last : Setups.PlainFor(hero);
        if (mode == Mode.Running) selected = MarchSetup(); // running: the march's own Loadout is the gold card
        else if (Setups.Find(openOn) is SetupDef wanted && wanted.For(hero) && Pickable(wanted)) selected = wanted;
        // C5: the look locks count the hall's Lord wins (its sandbox mock included), else the slot's.
        var hall = Hall;
        lordWins = hall ? hall.WinsOf(heroIndex) : slot?.LordWins ?? 0;
        if (!LookOpen(look)) look = 0;

        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 320; // over the Muster Hall (300), under the DEEDS page (350) and the travel cover (400)
        gameObject.AddComponent<GraphicRaycaster>();
        if (!EventSystem.current)
        {
            var input = new GameObject("Loadout screen input", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            input.transform.SetParent(transform, false);
        }
        style = new GMMenuStyle(GMUIRoot.Instance);
        var shade = Node(transform, "Loadout shade", 0, 0, 0, 0);
        Stretch(shade);
        var veil = shade.gameObject.AddComponent<Image>();
        // Lead's C1 check: the hall's crests glowed through at .62; the mockups' room reads at about a third.
        veil.color = new Color(.024f, .027f, .04f, .74f);
        veil.raycastTarget = true;
        var vignette = Picture(shade, GMDeedsArt.Get(Art.Vignette), 0, 0, 0, 0, Color.white);
        vignette.color = new Color(0, 0, 0, .75f);
        vignette.preserveAspect = false;
        Stretch(vignette.rectTransform);
        GMHeroStep.TopShade(shade); // C3: the hall's wall shields (3D) stay under the veil behind the top row

        // Everything but the shade fades in once the portrait stages are built (one a frame, Stages.cs).
        content = Node(transform, "Loadout content", 0, 0, 0, 0);
        Stretch(content);
        ScaleContent(content);
        fade = content.gameObject.AddComponent<CanvasGroup>();
        fade.alpha = 0;
        fade.blocksRaycasts = fade.interactable = false;

        Rebuild(CardKey(selected));
        StartCoroutine(OpenStages());
        Debug.Log($"[Loadout] open hero={hero} chosen={selected.Id} last={lastUsed ?? "none"} " +
            $"open={string.Join(",", cards.Where(c => c.open).Select(c => c.setup.Id))} new={string.Join(",", fresh)}");
    }

    /// Back (Esc, pad East, BACK): the screen shuts and onBack runs.
    internal void Close()
    {
        if (closing || leaving) return;
        closing = true;
        ClosedFrame = Time.frameCount;
        MarkSeen();
        if (Current == this) Current = null;
        var then = back;
        back = null;
        if (heroBefore != null && HeroKit.Current != heroBefore) HeroKit.Set(heroBefore.id);
        gameObject.SetActive(false);
        Destroy(gameObject);
        then?.Invoke();
    }

    /// The main button (MARCH / CONTINUE) and Enter on the chosen card. New march: begin with the chosen Loadout. Running:
    /// CONTINUE. Start anew: the confirm dialog first. The screen stays up with its input off until the caller takes it down.
    internal void March()
    {
        if (closing || leaving || confirm) return;
        if (mode == Mode.Running)
        {
            Continue();
            return;
        }
        if (!Pickable(selected)) return;
        if (mode == Mode.StartAnew)
        {
            OpenConfirm();
            return;
        }
        leaving = true;
        MarkSeen();
        Debug.Log($"[Loadout] march hero={hero} loadout={selected.Id} tier={tier} look={look}");
        march?.Invoke(selected.Id, tier, look);
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
        ReleaseStages();
    }

    // A newly opened Loadout stays "New" until it has been focused here; its opening Deed is read when the screen shuts.
    void Seen(Card card)
    {
        if (card != null && card.open && fresh.Contains(card.setup.Id)) seen.Add(card.setup.Id);
    }

    void MarkSeen()
    {
        foreach (string id in seen)
        {
            var setup = Setups.Find(id);
            if (setup == null) continue;
            string deed = setup.Rule ? Setups.OpenedBy(setup)?.Id : GMDeedsScreen.OpenerOf(hero, setup);
            if (deed != null) DeedsStore.MarkRead(deed);
        }
        seen.Clear();
    }

    // ------------------------------------------------------------------ the screen

    static string CardKey(SetupDef setup) => "card." + setup?.Id;

    /// Choose this Loadout (a click, or keys landing on an open card). Locked cards are never chosen.
    void Choose(SetupDef setup)
    {
        if (setup == null || setup == selected || !CanChoose || !Pickable(setup)) return;
        GMAudioButton.Click();
        selected = setup;
        Seen(cards.FirstOrDefault(c => c.setup == setup));
        Rebuild(CardKey(setup));
        ChosenChanged?.Invoke(setup);
    }

    /// Builds the whole screen again; focus goes to the cell with this key, else the chosen card. The portrait stages
    /// live outside the screen, so a rebuild keeps their pictures.
    void Rebuild(string focusKey)
    {
        if (screen)
        {
            screen.gameObject.SetActive(false);
            Destroy(screen.gameObject);
        }
        cells.Clear();
        hovered = -1;
        pictures.Clear();
        focus = -1;
        screen = Node(content, "Loadout screen frame", 0, 0, 1920, 1080);
        screen.anchorMin = screen.anchorMax = screen.pivot = new Vector2(.5f, .5f);
        screen.anchoredPosition = Vector2.zero;
        FitMenu(screen, canvas);
        BuildTopRow();
        BuildCaptions();
        BuildCards();
        band = Node(screen, "Bottom band", BandX, BandY, BandW, BandH);
        confirm = null;
        BuildBand(); // C2: kit, RUNES, DIFFICULTY, summary and buttons (GMLoadoutScreen.Band.cs)
        FloorType(screen);
        int index = focusKey == null ? -1 : cells.FindIndex(c => c.key == focusKey);
        if (index < 0) index = cells.FindIndex(c => c.card != null && c.card.setup == selected);
        Focus(Mathf.Max(0, index), false);
        Rebuilt?.Invoke(band);
        GMAudioButton.Bind(screen);
    }

    /// BACK · DEEDS · "HERO · <name>" · LOADOUT (v2_b.py topbar, step 2).
    void BuildTopRow()
    {
        var backButton = style.Button(screen, "BACK", 28, TopY, 170, Back, TopH); // the Back table (Focus.cs)
        Caption(backButton, 26);
        AddButtonCell(backButton, "back", Back);

        var deeds = style.Button(screen, "DEEDS", 210, TopY, 250, OpenDeeds, TopH, icon: GMMenuDressingArt.Piece.Trophy);
        Caption(deeds, 26);
        AddButtonCell(deeds, "deeds", OpenDeeds);
        if (DeedsStore.UnreadCount > 0)
            GMDeedsScreen.Pip(Node((RectTransform)deeds.transform, "New Deed", 228, -6, 20, 20), 0, 0, 16);

        string heroText = "HERO · " + DeedsCatalogue.HeroName(hero);
        float heroW = Mathf.Ceil(Measure(heroText, 24, 9999).x) + 90;
        var heroPlate = style.Button(screen, heroText, 490, TopY, heroW, OpenHero, TopH);
        Caption(heroPlate, 24);
        AddButtonCell(heroPlate, "hero", OpenHero);

        GMDeedsScreen.Img(screen, Art.Pip, 490 + heroW + 8, 46, 12, 12, BronzeInk);
        var tab = style.Button(screen, "LOADOUT", 490 + heroW + 28, TopY, 200, () => { }, TopH);
        Caption(tab, 26);
        tab.SetPicked(true);
        tab.SetFocusHighlight(true); // the step he is on: gold, as the mockups' LOADOUT tab
        var tabCell = AddButtonCell(tab, "tab", null);
        tabCell.keepLit = true;
    }

    void OpenDeeds()
    {
        if (closing || leaving || GMDeedsScreen.IsOpen) return;
        if (DeedsRequested != null)
        {
            DeedsRequested();
            return;
        }
        // The DEEDS page draws over this screen (350 over 320) and reads its own keys; this screen waits (Update).
        string focusKey = focus >= 0 && focus < cells.Count ? cells[focus].key : null;
        GMDeedsScreen.Open(hero, () => { if (this && !closing && !leaving) Rebuild(focusKey); });
    }

    void OpenHero()
    {
        if (closing || leaving) return;
        if (HeroRequested != null) HeroRequested();
        else Back(); // the design's Back table: the HERO plate does what BACK does
    }

    /// LOADOUTS over the plain and Domain cards, HARD LOADOUTS over the rule ones (read from the card list).
    void BuildCaptions()
    {
        int firstRule = cards.FindIndex(c => c.setup.Rule);
        if (firstRule < 0) firstRule = cards.Count;
        float split = CardX + firstRule * CardStep;
        if (firstRule > 0) Cap(screen, "LOADOUTS", CardX, CaptionY, split - 16 - CardX, BronzeInk);
        if (firstRule < cards.Count)
            Cap(screen, "HARD LOADOUTS", split, CaptionY, CardX + (cards.Count - 1) * CardStep + CardW - split, BronzeInk);
    }

    // ------------------------------------------------------------------ focus and input

    Cell AddButtonCell(GMMenuButton button, string key, Action submit)
    {
        var rect = (RectTransform)button.transform;
        var cell = new Cell { rect = rect, button = button, key = key, submit = submit };
        HoverCell(rect, cells.Count);
        cells.Add(cell);
        return cell;
    }

    Cell AddCardCell(RectTransform rect, Card card)
    {
        var cell = new Cell { rect = rect, card = card, key = CardKey(card.setup) };
        cell.submit = () => SubmitCard(card);
        float w = rect.rect.width, h = rect.rect.height;
        cell.glow = GMDeedsScreen.Img(rect, Art.Glow, -40, -26, w + 80, h + 52, WithAlpha(GoldInk, .28f));
        cell.glow.preserveAspect = false;
        cell.glow.transform.SetAsFirstSibling();
        cell.glow.enabled = false;
        Hit(rect);
        HoverCell(rect, cells.Count);
        Hook(rect, EventTriggerType.PointerClick, _ => { if (Ready) Choose(card.setup); });
        cells.Add(cell);
        return cell;
    }

    /// Enter / South on a card: choose it if open, march when it is already the chosen one; a locked card does nothing.
    /// Running: any open card runs CONTINUE (the design's Confirm row).
    void SubmitCard(Card card)
    {
        if (card == null) return;
        if (mode == Mode.Running)
        {
            if (card.open || card.setup == selected) March();
            return;
        }
        if (!Pickable(card.setup)) return;
        if (card.setup != selected) Choose(card.setup);
        else March();
    }

    /// Focus moves the highlight. Keys and the pad also choose the open card they land on (select); the mouse chooses
    /// by clicking. A locked card is focused (FocusChanged: C2 previews its kit) but never chosen.
    void Focus(int index, bool select)
    {
        if (index < 0 || index >= cells.Count) return;
        if (focus >= 0 && focus < cells.Count) Paint(cells[focus], false);
        bool moved = index != focus;
        focus = index;
        var cell = cells[index];
        Paint(cell, true);
        Seen(cell.card);
        if (select && CanChoose && cell.card != null && cell.card.setup != selected && Pickable(cell.card.setup))
        {
            Choose(cell.card.setup); // rebuilds; the new screen's Focus raises FocusChanged
            return;
        }
        RefreshKit(); // C2: the kit band follows the focused card or rune socket
        if (moved) FocusChanged?.Invoke(cell.card?.setup);
    }

    static void Paint(Cell cell, bool on)
    {
        if (cell.glow) cell.glow.enabled = on;
        if (cell.button && !cell.keepLit) cell.button.SetFocusHighlight(on);
    }

    // ------------------------------------------------------------------ drawing helpers

    static Color Hex(string html) => ColorUtility.TryParseHtmlString(html, out var colour) ? colour : Color.magenta;

    /// A section caption: bronze words, a diamond and the pack rule to the right edge (the picker's Cap).
    void Cap(Transform parent, string text, float x, float y, float w, Color ruleInk)
    {
        var label = Text(parent, text, x, y, w, 28, 24, BronzeInk, wrap: false);
        label.characterSpacing = 2;
        float tw = Mathf.Ceil(label.GetPreferredValues(text, 9999, 9999).x) + 4;
        label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Min(w, tw));
        if (tw + 46 > w) return;
        GMDeedsScreen.Img(parent, Art.Pip, x + tw + 6, y + 9, 10, 10, ruleInk);
        GMDeedsScreen.Img(parent, Art.Line, x + tw + 26, y + 7, w - tw - 26, 14, WithAlpha(ruleInk, .85f), scale: .22f);
    }

    static void Caption(GMMenuButton button, float size)
    {
        var label = button.Caption;
        if (!label) return;
        float type = Mathf.Max(MinType, size);
        label.enableAutoSizing = false;
        label.fontSize = label.fontSizeMax = label.fontSizeMin = type;
        button.LayoutCaption(); // C7: re-measure at the new size, else "DEEDS" ends in "…"
        label.enableAutoSizing = false;
        label.fontSize = label.fontSizeMax = label.fontSizeMin = type;
    }

    TMP_Text Text(Transform parent, string text, float x, float y, float w, float h, float size, Color ink,
        bool heading = false, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, bool wrap = true)
    {
        var label = style.Label(parent, text, x, y, w, h, size, ink, heading: heading);
        label.enableAutoSizing = false;
        label.fontSize = label.fontSizeMax = Mathf.Max(MinType, size);
        label.alignment = align;
        label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        return label;
    }

    /// The text's size at this type size, wrapped at width (9999: one row), in the same fonts the labels use.
    Vector2 Measure(string text, float size, float width, bool heading = false)
    {
        var probe = style.Label(transform, text, 0, 0, Mathf.Min(width, 4000), 40, size, heading: heading);
        probe.enableAutoSizing = false;
        probe.fontSize = probe.fontSizeMax = Mathf.Max(MinType, size);
        probe.textWrappingMode = width >= 9999 ? TextWrappingModes.NoWrap : TextWrappingModes.Normal;
        var preferred = probe.GetPreferredValues(text, width, 9999);
        probe.gameObject.SetActive(false);
        Destroy(probe.gameObject);
        return preferred;
    }
}

#if GM_DEBUG
/// C1 check (lead): -loadoutshot <dir inside the project> [-loadouthero knight|sorcerer] -savedir <dir inside the project>
/// [-deedsmock]. Goes from the title to the Muster Hall as NEW GAME does, opens step 2 over it for the hero (both when
/// -loadouthero is left out), waits for the portrait stages and the fade, runs GMTextAudit (plus "setup") and saves
/// loadout_<hero>_<mode>_1920.png and _1280.png (when the window reaches 1280 x 720) and loadout_shot.txt;
/// quits 0 when clean, 2 on any finding. Installs itself (RuntimeInitializeOnLoadMethod): no other file calls it.
/// C2 options (all in memory: the fake campaign below is never saved, and nothing here writes LocalLow):
///   -loadoutmode new|running|startanew|dialog  (default new). running / startanew / dialog: a fake running march at
///       battle 5, level 12, on -loadoutmarch <setupId> (default: the hero's Frost Loadout). startanew presses START
///       ANEW; dialog then presses MARCH (the confirm).
///   -loadoutpick <setupId>  new / startanew / dialog: choose this Loadout; running: the march's own Loadout.
///   -loadouttier storm|open  storm: the Storm is open and picked (running: the campaign's own tier); open: open, Night.
///   -loadoutrunes  socket runes (Knight: First Blow in HILT; Sorcerer: Red Pact in HEAD, Open Wound in SHAFT).
///   -loadoutfocus <cell key>  focus a cell before the shot: socket0, socket1, card.<setupId>, main, second, look, ...
///   -loadoutlook <n>  C5: step the chosen card's LOOK arrows right n times (focus on the LOOK row), e.g. 1 on a first
///       launch shows the second Lord look as a locked preview with its Deed sentence in the band. The shot is named _look<n>.
internal sealed class GMLoadoutShot : MonoBehaviour
{
    static readonly System.Text.RegularExpressions.Regex Forbidden = new(
        @"\b(?:forks?|pays?|lines?|setups?|at rank|empty socket|first battle|no domain)\b|→|…",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (!Environment.GetCommandLineArgs().Any(a => string.Equals(a, "-loadoutshot", StringComparison.OrdinalIgnoreCase))) return;
        string dir = GMMapUi.Argument("-loadoutshot"), save = GMMapUi.Argument("-savedir");
        if (!GMMapShots.Isolated(save) || !GMMapShots.Isolated(dir))
        {
            Debug.LogError("[LoadoutShot] Supply -loadoutshot and -savedir folders inside the project (never the player's own saves).");
            Application.Quit(2);
            return;
        }
        var host = new GameObject("Loadout shot");
        DontDestroyOnLoad(host);
        var shot = host.AddComponent<GMLoadoutShot>();
        GMLoadoutScreen.IgnoreMouse = true; // the shot's focus is the chosen card or -loadoutfocus, never a resting cursor
        shot.output = System.IO.Directory.CreateDirectory(dir).FullName;
    }

    readonly List<string> report = new();
    readonly WaitForEndOfFrame end = new();
    string output, modeArg = "new", pickArg, tierArg, focusArg, marchArg;
    bool runesArg;
    int lookArg;

    /// The hero's campaign for the shot, held in memory only (never saved): null for a first launch (no runes, Storm shut),
    /// else a fresh Campaign with the Storm opened, runes socketed and, for the running modes, a march at battle 5.
    Campaign FakeSlot(int heroIndex)
    {
        bool running = modeArg != "new";
        if (!running && !runesArg && tierArg == null) return null;
        string hero = heroIndex == 1 ? DeedsCatalogue.Sorcerer : DeedsCatalogue.Knight;
        var campaign = new Campaign();
        if (tierArg is "storm" or "open") campaign.OpenStorm();
        if (running)
        {
            campaign.march = new MarchRun.Checkpoint { cleared = 4 };
            string marchId = (modeArg == "running" ? pickArg : null) ?? marchArg ??
                Setups.For(hero).FirstOrDefault(s => s.HasDomain && s.Domain == Domain.Frost)?.Id;
            campaign.SetupId = Setups.Resolve(hero, marchId).Id;
            campaign.build.level = 12;
            campaign.Tier = tierArg == "storm" ? 2 : 1;
        }
        if (runesArg)
        {
            string[] ids = heroIndex == 1 ? new[] { "redpact", "openwound" } : new[] { "firstblow" };
            for (int i = 0; i < ids.Length; i++)
            {
                var rune = RuneBook.Find(ids[i]);
                if (rune != null && campaign.Runes.Grant(rune)) campaign.Runes.Socket(rune, i);
            }
        }
        return campaign;
    }
    int violations, width, height;
    float deadline;
    bool finished;

    void Awake()
    {
        Application.runInBackground = true;
        deadline = Time.realtimeSinceStartup + 300;
        Application.logMessageReceived += OnLog;
    }

    void OnDestroy() => Application.logMessageReceived -= OnLog;

    void OnLog(string line, string stack, LogType type)
    {
        if (type is not (LogType.Exception or LogType.Assert)) return;
        report.Add(line + "\n" + stack);
        Finish(violations + 1);
    }

    void Update()
    {
        if (!finished && Time.realtimeSinceStartup > deadline)
        {
            report.Add("Timed out in " + GameState.Flow);
            Finish(violations + 1);
        }
    }

    IEnumerator Start()
    {
        report.Add("Loadout screen (C2) capture. Mock Deeds: " + DeedsStore.Mock + ", " + DeedsStore.DoneCount + " of " +
            DeedsCatalogue.Count + " done.");
        while (!GM.I || GM.I.LoadingScene || GameState.Flow != FlowState.Title || !GMUIRoot.Instance) yield return null;
        yield return new WaitForSecondsRealtime(.5f);
        GameRequests.StartNewGame?.Invoke();
        float giveUp = Time.realtimeSinceStartup + 120;
        while (!(GM.I.HeroPicker && GM.I.HeroPicker.Ready) && Time.realtimeSinceStartup < giveUp) yield return null;
        var hall = GM.I.HeroPicker;
        if (!hall || !hall.Ready)
        {
            report.Add("FAIL NEW GAME did not reach the Muster Hall.");
            Finish(violations + 1);
            yield break;
        }
        string wanted = GMMapUi.Argument("-loadouthero");
        var heroes = wanted == null ? new[] { 0, 1 }
            : new[] { string.Equals(wanted, "sorcerer", StringComparison.OrdinalIgnoreCase) ? 1 : 0 };
        modeArg = (GMMapUi.Argument("-loadoutmode") ?? "new").ToLowerInvariant();
        if (modeArg is not ("new" or "running" or "startanew" or "dialog"))
        {
            report.Add($"FAIL unknown -loadoutmode {modeArg} (new, running, startanew or dialog).");
            Finish(violations + 1);
            yield break;
        }
        pickArg = GMMapUi.Argument("-loadoutpick");
        tierArg = GMMapUi.Argument("-loadouttier")?.ToLowerInvariant();
        focusArg = GMMapUi.Argument("-loadoutfocus");
        marchArg = GMMapUi.Argument("-loadoutmarch");
        runesArg = Environment.GetCommandLineArgs().Any(a => string.Equals(a, "-loadoutrunes", StringComparison.OrdinalIgnoreCase));
        if (!int.TryParse(GMMapUi.Argument("-loadoutlook") ?? "0", out lookArg)) lookArg = 0;
        report.Add($"Mode {modeArg}, pick {pickArg ?? "-"}, tier {tierArg ?? "-"}, runes {(runesArg ? "yes" : "no")}, focus {focusArg ?? "-"}.");
        foreach (var size in new[] { (1920, 1080), (1280, 720) })
        {
            bool reached = false;
            yield return Resize(size.Item1, size.Item2, ok => reached = ok);
            if (!reached)
            {
                report.Add($"Skipped {size.Item1}x{size.Item2}: the player window could not reach it on this screen.");
                continue;
            }
            foreach (int heroIndex in heroes)
            {
                hall.Choose(heroIndex);
                yield return new WaitForSecondsRealtime(.6f);
                // C3: step 1 stands down under step 2, as the hall does when a hero is picked.
                if (GMHeroStep.Current) GMHeroStep.Current.Hide();
                string tag = heroIndex == 1 ? "sorcerer" : "knight";
                var fake = FakeSlot(heroIndex);
                int startTier = tierArg == "storm" ? 2 : 1;
                var screen = GMLoadoutScreen.Open(heroIndex, hall.LookOf(heroIndex), fake, (_, _, _) => { }, () => { },
                    (_, _, _) => { }, () => { }, startTier);
                float wait = Time.realtimeSinceStartup + 30;
                while (screen && !screen.Ready && Time.realtimeSinceStartup < wait) yield return null;
                if (!screen || !screen.Ready)
                {
                    report.Add($"FAIL {tag}: the Loadout screen did not get ready.");
                    violations++;
                    continue;
                }
                if (modeArg is "startanew" or "dialog")
                {
                    screen.PressSecond(); // START ANEW: rebuilds the screen unlocked
                    yield return null;
                }
                if (pickArg != null && modeArg != "running" && !screen.ChooseLoadout(pickArg))
                {
                    report.Add($"FAIL {tag}: could not choose {pickArg} (locked or another hero's; try -deedsmock).");
                    violations++;
                }
                if (modeArg == "dialog")
                {
                    yield return null;
                    screen.PressMain(); // MARCH in start anew: the confirm dialog
                    if (!screen.ConfirmOpen)
                    {
                        report.Add($"FAIL {tag}: MARCH did not open the START ANEW dialog.");
                        violations++;
                    }
                }
                if (lookArg > 0)
                {
                    for (int i = 0; i < lookArg; i++)
                    {
                        screen.PressLook(1);
                        yield return null;
                    }
                    report.Add($"{tag}: LOOK stepped {lookArg}: \"{screen.ShownLookName}\" " +
                        $"{(screen.ShownLookLocked ? "locked (a preview)" : "open")}, wears look {screen.Look}.");
                }
                if (focusArg != null && !screen.FocusKey(focusArg)) report.Add($"{tag}: no cell {focusArg} to focus.");
                yield return new WaitForSecondsRealtime(.4f);
                yield return end;
                // The dialog's own words are checked on their own (the screen under it was checked in the startanew shot; the
                // shade would count every label under the window as an overlap).
                var audited = modeArg == "dialog" && screen.ConfirmRoot ? screen.ConfirmRoot : screen.ScreenRoot;
                violations += GMTextAudit.Check(audited, $"{tag} {modeArg} {width}x{height}", report, Forbidden);
                report.Add($"{tag} {modeArg}: mode {screen.CurrentMode}, chosen {screen.Selected?.Id}, tier {screen.Tier}, " +
                    $"dialog {(screen.ConfirmOpen ? "open" : "shut")}, {screen.StagesLive} of {screen.StageCount} cameras live.");
                tag += "_" + modeArg + (lookArg > 0 ? "_look" + lookArg : "");
                var frame = ScreenCapture.CaptureScreenshotAsTexture();
                try
                {
                    if (!frame || frame.width != width || frame.height != height)
                    {
                        violations++;
                        report.Add($"FAIL no capture at {width}x{height} for {tag}.");
                    }
                    else
                        System.IO.File.WriteAllBytes(System.IO.Path.Combine(output, $"loadout_{tag}_{width}.png"), frame.EncodeToPNG());
                }
                finally { if (frame) Destroy(frame); }
                screen.Close();
                yield return null;
            }
        }
        Finish(violations);
    }

    IEnumerator Resize(int w, int h, Action<bool> done)
    {
        width = w;
        height = h;
        foreach (var mode in new[] { FullScreenMode.Windowed, FullScreenMode.FullScreenWindow })
        {
            Screen.SetResolution(width, height, mode);
            float giveUp = Time.realtimeSinceStartup + 8;
            while (Time.realtimeSinceStartup < giveUp)
            {
                yield return end;
                if (Screen.width == width && Screen.height == height)
                {
                    yield return end;
                    done(true);
                    yield break;
                }
            }
        }
        done(false);
    }

    void Finish(int failed)
    {
        if (finished) return;
        finished = true;
        report.Add(failed == 0 ? "Loadout capture clean." : $"{failed} finding(s).");
        try { System.IO.File.WriteAllLines(System.IO.Path.Combine(output ?? ".", "loadout_shot.txt"), report); }
        catch (Exception e) { Debug.LogError("[LoadoutShot] " + e.Message); }
        Debug.Log("[LoadoutShot] " + report.Last());
        Application.Quit(failed == 0 ? 0 : 2);
    }
}
#endif
