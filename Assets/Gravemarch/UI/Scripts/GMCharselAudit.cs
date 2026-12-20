#if GM_DEBUG && !GM_SANDBOX
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// C6: the character select audit (replaces the setup picker's -setupaudit). Debug players only:
///   -charselaudit <dir inside the project> -savedir <dir inside the project> [-charselmock <state>]
/// From the title it opens step 1 as NEW GAME does and captures the eight mockup states (design charsel_design3_v2 §7:
/// v2_1 .. v2_8; -charselmock v2_3 or a full name captures one) at 1280x720, 1920x1080 and 3840x2160 (when the player
/// window reaches it), running GMTextAudit on each (the forbidden words include "setup"). The states are mocked in
/// memory only: DeedsStore.UseMock (none, mid, all), hall slots held in memory (GM.MockHallSlot: a fake running march at
/// battle 5 and fake rune sockets). Then, at 1920x1080, it drives the keys and the pad through the Input System's
/// virtual devices: the step 1 and step 2 focus paths (arrows, WASD, 1 / 2, d-pad, stick), the LOOK arrows, the rune
/// sockets, Night / Storm, every row of the Back table (DEEDS, step 2, HERO plate, START ANEW, the dialog, step 1),
/// START ANEW → the dialog → KEEP IT and END IT (a real march begins in the -savedir save), and the march end: Change
/// Loadout → Esc → the march end, then R (March again). Each check logs a PASS or FAIL line ("[CharselAudit]") into
/// charsel_audit.txt; shots are charsel_<state>_<w>x<h>.png. Quits 0 when clean, 2 otherwise. Never LocalLow.
internal sealed class GMCharselAudit : MonoBehaviour
{
    internal static readonly System.Text.RegularExpressions.Regex Forbidden = new(
        @"\b(?:forks?|pays?|lines?|setups?|at rank|empty socket|first battle|no domain)\b|→|…",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    static readonly string[] States =
    {
        "v2_1_step1_first_launch", "v2_2_step2_first_launch", "v2_3_step2_mid", "v2_4_step2_strict_vow",
        "v2_5_step2_sorcerer", "v2_6_step1_march_running", "v2_7_step2_continue", "v2_8_step2_start_anew",
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (!Environment.GetCommandLineArgs().Any(a => string.Equals(a, "-charselaudit", StringComparison.OrdinalIgnoreCase))) return;
        string dir = GMMapUi.Argument("-charselaudit"), save = GMMapUi.Argument("-savedir");
        if (!GMMapShots.Isolated(save) || !GMMapShots.Isolated(dir))
        {
            Debug.LogError("[CharselAudit] Supply -charselaudit and -savedir folders inside the project (never the player's own saves).");
            Application.Quit(2);
            return;
        }
        var host = new GameObject("Charsel audit");
        DontDestroyOnLoad(host);
        var audit = host.AddComponent<GMCharselAudit>();
        GMHeroStep.IgnoreMouse = true;
        GMLoadoutScreen.IgnoreMouse = true;
        audit.output = Directory.CreateDirectory(dir).FullName;
    }

    readonly List<string> report = new();
    readonly WaitForEndOfFrame end = new();
    string output;
    int violations, width, height;
    float deadline;
    bool finished;
    Keyboard keyboard;
    Gamepad pad;

    void Awake()
    {
        Application.runInBackground = true;
        deadline = Time.realtimeSinceStartup + 900;
        Application.logMessageReceived += OnLog;
    }

    void OnDestroy()
    {
        Application.logMessageReceived -= OnLog;
        if (keyboard != null) InputSystem.RemoveDevice(keyboard);
        if (pad != null) InputSystem.RemoveDevice(pad);
    }

    void OnLog(string line, string stack, LogType type)
    {
        if (type is not (LogType.Exception or LogType.Assert)) return;
        report.Add("FAIL exception: " + line + "\n" + stack);
        violations++;
        Finish();
    }

    void Update()
    {
        if (!finished && Time.realtimeSinceStartup > deadline)
        {
            Check(false, "the audit finished in time (stuck in " + GameState.Flow + ")");
            Finish();
        }
    }

    // ------------------------------------------------------------------ helpers

    void Note(string line)
    {
        report.Add(line);
        Debug.Log("[CharselAudit] " + line);
    }

    bool Check(bool ok, string what)
    {
        Note((ok ? "PASS " : "FAIL ") + what);
        if (!ok) violations++;
        return ok;
    }

    static IEnumerator Until(Func<bool> done, float seconds)
    {
        float giveUp = Time.realtimeSinceStartup + seconds;
        while (!done() && Time.realtimeSinceStartup < giveUp) yield return null;
    }

    static GMMusterHall Hall => GM.I ? GM.I.HeroPicker : null;
    static GMHeroStep Step1 => GMHeroStep.Current;
    static GMLoadoutScreen Step2 => GMLoadoutScreen.Current;

    static SetupDef Named(string hero, string name) =>
        Setups.For(hero).FirstOrDefault(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase));

    static SetupDef OfDomain(string hero, Domain domain) =>
        Setups.For(hero).FirstOrDefault(s => s.HasDomain && s.Domain == domain);

    /// A hero's slot held in memory only: a new campaign, or (running) a march at battle 5, level 12, on his Frost
    /// Loadout (GMHeroStepShot.FakeMarch); the Storm open when asked; runes socketed in order (HILT / HEAD first).
    internal static Campaign FakeSlot(string hero, bool running, bool storm, params string[] runes)
    {
        var before = HeroKit.Current;
        HeroKit.Set(hero); // Campaign.HeroId is read from HeroKit when it is made
        Campaign campaign;
        try { campaign = running ? GMHeroStepShot.FakeMarch(hero) : new Campaign(); }
        finally { if (before != null) HeroKit.Set(before.id); }
        if (storm) campaign.OpenStorm();
        for (int i = 0; i < runes.Length; i++)
        {
            var rune = RuneBook.Find(runes[i]);
            if (rune != null && campaign.Runes.Grant(rune)) campaign.Runes.Socket(rune, i);
        }
        return campaign;
    }

    static bool HasText(RectTransform root, string words)
    {
        if (!root) return false;
        foreach (var label in root.GetComponentsInChildren<TMP_Text>())
        {
            if (!label.isActiveAndEnabled) continue;
            string text = label.GetParsedText().Replace('\u00A0', ' ');
            if (text.IndexOf(words, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        }
        return false;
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

    IEnumerator Capture(string state, RectTransform root)
    {
        yield return new WaitForSecondsRealtime(.5f);
        yield return end;
        int before = violations;
        violations += GMTextAudit.Check(root, $"{state} {width}x{height}", report, Forbidden);
        Check(violations == before, $"text {state} {width}x{height}");
        var frame = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            if (Check(frame && frame.width == width && frame.height == height, $"capture {state} {width}x{height}"))
                File.WriteAllBytes(Path.Combine(output, $"charsel_{state}_{width}x{height}.png"), frame.EncodeToPNG());
        }
        finally { if (frame) Destroy(frame); }
    }

    // ------------------------------------------------------------------ the eight states

    /// Step 2 shut and step 1 up (one layer at a time, as Esc would).
    IEnumerator BackToStep1()
    {
        if (Step2)
        {
            Step2.Close();
            yield return Until(() => !Step2 && Step1 && Step1.Shown, 10);
        }
        yield return null;
    }

    IEnumerator OpenStep2(int hero)
    {
        Hall.OpenLoadout(hero);
        yield return Until(() => Step2 && Step2.Ready, 30);
        yield return new WaitForSecondsRealtime(.3f);
    }

    void Mock(DeedsStore.MockLevel level, Campaign knight, Campaign sorcerer)
    {
        DeedsStore.UseMock(level);
        GM.I.MockHallSlot(0, knight);
        GM.I.MockHallSlot(1, sorcerer);
    }

    /// Sets up state `index` (0 = v2_1) and returns the root to audit through `root`.
    IEnumerator Show(int index, Action<RectTransform> root)
    {
        string knight = DeedsCatalogue.Knight, sorcerer = DeedsCatalogue.Sorcerer;
        yield return BackToStep1();
        switch (index)
        {
            case 0:
            case 1:
                Mock(DeedsStore.MockLevel.None, null, null);
                break;
            case 2:
            case 3:
                Mock(DeedsStore.MockLevel.Mid, FakeSlot(knight, false, false, RuneHooks.FirstBlow), null);
                break;
            case 4:
                Mock(DeedsStore.MockLevel.All, null, FakeSlot(sorcerer, false, true, RuneHooks.RedPact, RuneHooks.OpenWound));
                break;
            default:
                Mock(DeedsStore.MockLevel.Mid, FakeSlot(knight, true, false, RuneHooks.FirstBlow), null);
                break;
        }
        Step1.FocusKey(index == 4 ? "hero1" : "hero0");
        Step1.Refresh();
        yield return new WaitForSecondsRealtime(.8f);
        string state = States[index];
        if (index == 0 || index == 5)
        {
            if (index == 0) Check(HasText(Step1.ScreenRoot, "Loadouts open 1 of 7"), $"{state}: \"Loadouts open 1 of 7\"");
            else Check(HasText(Step1.ScreenRoot, "On the march"), $"{state}: \"On the march\" on the Knight-Marshal");
            root(Step1.ScreenRoot);
            yield break;
        }
        yield return OpenStep2(index == 4 ? 1 : 0);
        var screen = Step2;
        if (!Check(screen && screen.Ready, $"{state}: step 2 opens")) { root(null); yield break; }
        switch (index)
        {
            case 1:
                Check(screen.Selected != null && screen.Selected.Plain, $"{state}: the plain Loadout is chosen");
                Check(HasText(screen.ScreenRoot, "No runes yet"), $"{state}: \"No runes yet\"");
                break;
            case 2:
            {
                var rime = Named(knight, "Rimebound") ?? OfDomain(knight, Domain.Frost);
                Check(rime != null && screen.ChooseLoadout(rime.Id), $"{state}: Rimebound chosen");
                yield return new WaitForSecondsRealtime(.4f);
                Check(rime != null && screen.ShownLookName == SetupLooks.Name(rime.Id),
                    $"{state}: LOOK shows the Loadout armour ({screen.ShownLookName})");
                break;
            }
            case 3:
            {
                var penitent = Setups.Find(Setups.Penitent);
                Check(penitent != null && screen.ChooseLoadout(penitent.Id), $"{state}: The Penitent chosen");
                break;
            }
            case 4:
            {
                var tide = Named(sorcerer, "Tide-Caller") ?? OfDomain(sorcerer, Domain.Blood);
                Check(tide != null && screen.ChooseLoadout(tide.Id), $"{state}: Tide-Caller chosen");
                Check(screen.PressCell("storm") && screen.Tier == 2, $"{state}: Storm picked");
                Check(screen.FocusKey("socket0"), $"{state}: the HEAD socket focused");
                Check(HasText(screen.ScreenRoot, "Rune of the Red Pact"), $"{state}: the band shows the Red Pact");
                break;
            }
            case 6:
                Check(screen.CurrentMode == GMLoadoutScreen.Mode.Running, $"{state}: running mode (CONTINUE)");
                Check(HasText(screen.ScreenRoot, "This campaign: Night"), $"{state}: \"This campaign: Night\"");
                break;
            case 7:
            {
                screen.PressSecond(); // START ANEW
                yield return null;
                screen = Step2;
                var headsman = Named(knight, "Headsman") ?? OfDomain(knight, Domain.Hex);
                Check(headsman != null && screen.ChooseLoadout(headsman.Id), $"{state}: Headsman chosen");
                yield return null; // the band is rebuilt on the next frame
                yield return null;
                Check(HasText(screen.ScreenRoot, "lost when you start anew"), $"{state}: \"RUNES · lost when you start anew\"");
                int before = violations;
                violations += GMTextAudit.Check(screen.ScreenRoot, $"{state} behind the dialog {width}x{height}", report, Forbidden);
                Check(violations == before, $"text {state} behind the dialog {width}x{height}");
                screen.PressMain();
                yield return null;
                Check(screen.ConfirmOpen && screen.DialogFocusKey == "keep", $"{state}: MARCH opens the dialog on KEEP IT");
                root(screen.ConfirmRoot);
                yield break;
            }
        }
        root(screen.ScreenRoot);
    }

    // ------------------------------------------------------------------ input through the virtual devices

    IEnumerator Press(Key key)
    {
        yield return end;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        yield return end;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
        yield return null;
        yield return new WaitForSecondsRealtime(.15f);
    }

    IEnumerator Press(GamepadButton button)
    {
        yield return end;
        InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
        yield return null;
        yield return end;
        InputSystem.QueueStateEvent(pad, new GamepadState());
        yield return null;
        yield return null;
        yield return new WaitForSecondsRealtime(.15f);
    }

    IEnumerator Stick(Vector2 to)
    {
        yield return end;
        InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = to });
        yield return null;
        yield return end;
        InputSystem.QueueStateEvent(pad, new GamepadState());
        yield return null;
        yield return new WaitForSecondsRealtime(.4f); // the stick's repeat delay
    }

    static readonly HashSet<string> BottomRow = new() { "socket0", "socket1", "night", "storm", "main", "second" };
    static readonly HashSet<string> TopRow = new() { "back", "deeds", "hero", "tab" };

    IEnumerator Step1Keys()
    {
        Mock(DeedsStore.MockLevel.Mid, FakeSlot(DeedsCatalogue.Knight, false, true, RuneHooks.FirstBlow), null);
        Step1.Refresh();
        Step1.FocusKey("hero0");
        yield return new WaitForSecondsRealtime(.6f);
        yield return Press(Key.RightArrow); Check(Step1.FocusedKey == "hero1" && Hall.Chosen == 1, "step 1: Right moves to the Sorcerer");
        yield return Press(Key.LeftArrow); Check(Step1.FocusedKey == "hero0" && Hall.Chosen == 0, "step 1: Left moves to the Knight-Marshal");
        yield return Press(Key.D); Check(Step1.FocusedKey == "hero1", "step 1: D moves right");
        yield return Press(Key.A); Check(Step1.FocusedKey == "hero0", "step 1: A moves left");
        yield return Press(Key.Digit2); Check(Step1.FocusedKey == "hero1", "step 1: 2 focuses the Sorcerer");
        yield return Press(Key.Digit1); Check(Step1.FocusedKey == "hero0", "step 1: 1 focuses the Knight-Marshal");
        yield return Press(Key.UpArrow); Check(Step1.FocusedKey == "deeds", "step 1: Up goes to DEEDS");
        yield return Press(Key.LeftArrow); Check(Step1.FocusedKey == "back", "step 1: Left goes to BACK");
        yield return Press(Key.RightArrow); Check(Step1.FocusedKey == "deeds", "step 1: Right goes back to DEEDS");
        yield return Press(Key.DownArrow); Check(Step1.FocusedKey == "hero0", "step 1: Down returns to the hero");
        yield return Press(Key.W); Check(Step1.FocusedKey == "deeds", "step 1: W goes up");
        yield return Press(Key.S); Check(Step1.FocusedKey == "hero0", "step 1: S comes down");
        yield return Press(GamepadButton.DpadRight); Check(Step1.FocusedKey == "hero1", "step 1: d-pad right");
        yield return Stick(Vector2.left); Check(Step1.FocusedKey == "hero0", "step 1: stick left");
        yield return Press(GamepadButton.DpadUp); Check(Step1.FocusedKey == "deeds", "step 1: d-pad up");
        yield return Press(GamepadButton.DpadDown); Check(Step1.FocusedKey == "hero0", "step 1: d-pad down");

        // Back table: DEEDS over step 1 shuts back to step 1.
        Step1.FocusKey("deeds");
        yield return Press(Key.Enter);
        yield return Until(() => GMDeedsScreen.IsOpen, 10);
        Check(GMDeedsScreen.IsOpen, "step 1: Enter on DEEDS opens the DEEDS page");
        yield return new WaitForSecondsRealtime(.5f);
        yield return Press(Key.Escape);
        yield return Until(() => !GMDeedsScreen.IsOpen, 10);
        Check(!GMDeedsScreen.IsOpen && Step1 && Step1.Shown, "Back table: Esc on DEEDS returns to step 1");
    }

    IEnumerator Step2Keys()
    {
        string knight = DeedsCatalogue.Knight;
        Step1.FocusKey("hero0");
        yield return Press(GamepadButton.South);
        yield return Until(() => Step2 && Step2.Ready, 30);
        var screen = Step2;
        if (!Check(screen && screen.Ready, "step 1: pad A opens step 2 for the Knight-Marshal")) yield break;
        yield return new WaitForSecondsRealtime(.4f);
        string start = screen.FocusedKey;
        Check(start == "card." + screen.Selected?.Id, $"step 2 opens on the chosen card ({start})");
        yield return Press(Key.RightArrow); screen = Step2;
        Check(screen.FocusedKey != start && (screen.FocusedKey ?? "").StartsWith("card.", StringComparison.Ordinal), $"step 2: Right moves along the cards ({screen.FocusedKey}, chosen {screen.Selected?.Id})");
        yield return Press(Key.LeftArrow); screen = Step2;
        Check(screen.FocusedKey == start, "step 2: Left moves back");

        var rime = Named(knight, "Rimebound") ?? OfDomain(knight, Domain.Frost);
        if (rime != null) screen.ChooseLoadout(rime.Id);
        screen = Step2;
        screen.FocusKey("card." + screen.Selected?.Id);
        yield return Press(Key.DownArrow); screen = Step2;
        Check(screen.FocusedKey == "look", "step 2: Down from the chosen card goes to LOOK");
        string look0 = screen.ShownLookName;
        yield return Press(Key.RightArrow); screen = Step2;
        string look1 = screen.ShownLookName;
        Check(look1 != look0 && screen.FocusedKey == "look", $"LOOK: Right steps the look ({look0} -> {look1}{(screen.ShownLookLocked ? ", locked preview" : "")})");
        yield return Press(Key.LeftArrow); screen = Step2;
        Check(screen.ShownLookName == look0, "LOOK: Left steps back");
        yield return Press(GamepadButton.DpadRight); screen = Step2;
        Check(screen.ShownLookName == look1, "LOOK: d-pad right steps the look");
        yield return Press(GamepadButton.DpadLeft); screen = Step2;
        Check(screen.ShownLookName == look0, "LOOK: d-pad left steps back");
        yield return Press(Key.DownArrow); screen = Step2;
        Check(BottomRow.Contains(screen.FocusedKey ?? ""), $"step 2: Down from LOOK goes to the bottom row ({screen.FocusedKey})");
        yield return Press(Key.UpArrow); screen = Step2;
        Check(screen.FocusedKey == "look" || (screen.FocusedKey ?? "").StartsWith("card.", StringComparison.Ordinal),
            $"step 2: Up from the bottom row comes back up ({screen.FocusedKey})");

        // The rune sockets (HILT holds the First Blow).
        Check(screen.FocusKey("socket0") && HasText(screen.ScreenRoot, "Rune of the First Blow"), "RUNES: the HILT socket focuses and shows its rune");
        yield return Press(Key.RightArrow); screen = Step2;
        Check(screen.FocusedKey != "socket0", $"RUNES: Right leaves the socket ({screen.FocusedKey})");

        // Night and Storm (this slot has the Storm open).
        Check(screen.FocusKey("night"), "DIFFICULTY: Night is in the focus path");
        yield return Press(Key.RightArrow); screen = Step2;
        Check(screen.FocusedKey == "storm", "DIFFICULTY: Right goes to Storm");
        yield return Press(Key.Enter); screen = Step2;
        Check(screen.Tier == 2, "DIFFICULTY: Enter on Storm picks it");
        screen.FocusKey("night");
        yield return Press(GamepadButton.South); screen = Step2;
        Check(screen.Tier == 1, "DIFFICULTY: pad A on Night picks it");

        // Up from the cards: the top row.
        screen.FocusKey("card." + screen.Selected?.Id);
        yield return Press(Key.UpArrow); screen = Step2;
        Check(TopRow.Contains(screen.FocusedKey ?? ""), $"step 2: Up from the cards goes to the top row ({screen.FocusedKey})");

        // Back table: DEEDS over step 2 → step 2; Esc → step 1; HERO plate → step 1; pad B → step 1.
        screen.FocusKey("deeds");
        yield return Press(Key.Enter);
        yield return Until(() => GMDeedsScreen.IsOpen, 10);
        Check(GMDeedsScreen.IsOpen, "step 2: Enter on DEEDS opens the DEEDS page");
        yield return new WaitForSecondsRealtime(.5f);
        yield return Press(Key.Escape);
        yield return Until(() => !GMDeedsScreen.IsOpen, 10);
        Check(!GMDeedsScreen.IsOpen && Step2 && Step2.Ready, "Back table: Esc on DEEDS returns to step 2");
        yield return Press(Key.Escape);
        yield return Until(() => !Step2 && Step1 && Step1.Shown, 10);
        Check(!Step2 && Step1 && Step1.Shown, "Back table: Esc on step 2 returns to step 1");

        Step1.FocusKey("hero0");
        yield return Press(Key.Enter);
        yield return Until(() => Step2 && Step2.Ready, 30);
        Check(Step2 && Step2.FocusKey("hero"), "step 2: the HERO plate is in the focus path");
        yield return Press(Key.Enter);
        yield return Until(() => !Step2 && Step1 && Step1.Shown, 10);
        Check(!Step2 && Step1 && Step1.Shown, "Back table: the HERO plate returns to step 1");

        Step1.FocusKey("hero0");
        yield return Press(GamepadButton.South);
        yield return Until(() => Step2 && Step2.Ready, 30);
        yield return Press(GamepadButton.East);
        yield return Until(() => !Step2 && Step1 && Step1.Shown, 10);
        Check(!Step2 && Step1 && Step1.Shown, "Back table: pad B on step 2 returns to step 1");
    }

    IEnumerator TitleAndBack()
    {
        Step1.FocusKey("hero0");
        var before = Step1;
        yield return Press(Key.Escape);
        yield return Until(() => GameState.Flow == FlowState.Title && !GM.I.LoadingScene, 30);
        Check(GameState.Flow == FlowState.Title, "Back table: Esc on step 1 returns to the title");
        yield return new WaitForSecondsRealtime(1f);
        GameRequests.StartNewGame?.Invoke();
        yield return Until(() => Step1 && Step1 != before && Step1.Ready && Step1.Shown && Hall && Hall.Ready, 120);
        Check(Step1 && Step1 != before && Step1.Ready, "NEW GAME opens step 1 again");
        yield return new WaitForSecondsRealtime(.5f);
    }

    IEnumerator RunningKeys()
    {
        string knight = DeedsCatalogue.Knight;
        Mock(DeedsStore.MockLevel.Mid, FakeSlot(knight, true, false, RuneHooks.FirstBlow), null);
        Step1.Refresh();
        Step1.FocusKey("hero0");
        yield return new WaitForSecondsRealtime(.6f);
        yield return Press(Key.Enter);
        yield return Until(() => Step2 && Step2.Ready, 30);
        var screen = Step2;
        if (!Check(screen && screen.CurrentMode == GMLoadoutScreen.Mode.Running, "step 2 opens in running mode for a march")) yield break;

        int worn = screen.Look;
        screen.FocusKey("look");
        yield return Press(Key.RightArrow); screen = Step2;
        Check(screen.Look == worn, $"LOOK in running mode is view only (shows {screen.ShownLookName}, wears look {screen.Look})");

        screen.PressSecond(); screen = Step2;
        Check(screen.CurrentMode == GMLoadoutScreen.Mode.StartAnew, "START ANEW unlocks the screen");
        yield return Press(Key.Escape); screen = Step2;
        Check(screen && screen.CurrentMode == GMLoadoutScreen.Mode.Running, "Back table: Esc in start anew is KEEP MY MARCH");

        var headsman = Named(knight, "Headsman") ?? OfDomain(knight, Domain.Hex);
        screen.PressSecond(); screen = Step2;
        Check(headsman != null && screen.ChooseLoadout(headsman.Id), "start anew: Headsman chosen");
        screen.PressMain();
        yield return null;
        Check(screen.ConfirmOpen && screen.DialogFocusKey == "keep", "MARCH in start anew opens the dialog on KEEP IT");
        yield return Press(Key.Escape);
        Check(!screen.ConfirmOpen && screen.CurrentMode == GMLoadoutScreen.Mode.StartAnew, "Back table: Esc shuts the dialog only");
        screen.PressMain();
        yield return null;
        yield return Press(Key.Enter);
        Check(!screen.ConfirmOpen && screen.CurrentMode == GMLoadoutScreen.Mode.StartAnew, "dialog: Enter on KEEP IT keeps the march");
        screen.PressMain();
        yield return null;
        yield return Press(Key.LeftArrow);
        Check(screen.DialogFocusKey == "end", "dialog: Left goes to END IT AND START ANEW");
        yield return Press(Key.RightArrow);
        Check(screen.DialogFocusKey == "keep", "dialog: Right goes to KEEP IT");
        yield return Press(GamepadButton.DpadLeft);
        Check(screen.DialogFocusKey == "end", "dialog: d-pad left goes to END IT");
        yield return Press(GamepadButton.South);
        yield return Until(() => GameState.Flow == FlowState.MarchRoute && !GM.I.LoadingScene && GM.I.MarchMapView, 120);
        Check(GameState.Flow == FlowState.MarchRoute, "END IT AND START ANEW begins a new march (the -savedir save)");
        Check(GM.I.campaign != null && string.Equals(GM.I.campaign.SetupId, headsman?.Id, StringComparison.OrdinalIgnoreCase),
            $"the new march wears the Loadout picked in start anew ({GM.I.campaign?.SetupId})");
    }

    IEnumerator MarchEndKeys()
    {
        string marchSetup = GM.I.campaign?.SetupId;
        yield return new WaitForSecondsRealtime(1f);
        GM.I.MarchMapView.PickNumber(0);
        yield return Until(() => GameState.Flow == FlowState.Battle && !GM.I.LoadingScene && Battle.I, 120);
        if (!Check(GameState.Flow == FlowState.Battle && Battle.I, "battle 1 loads")) yield break;
        yield return new WaitForSecondsRealtime(1.5f);
        Battle.I.DebugFinish(false);
        yield return Until(() => GameState.Flow == FlowState.MarchResult && GM.I.MarchPage && !GM.I.LoadingScene, 120);
        if (!Check(GameState.Flow == FlowState.MarchResult, "the march end comes up")) yield break;
        yield return new WaitForSecondsRealtime(1f);
        var buttons = GM.I.MarchPage.GetComponentsInChildren<GMMenuButton>(true);
        var change = buttons.FirstOrDefault(b => b.name == "Change Loadout");
        Check(buttons.Any(b => b.name == "March again") && change && buttons.Any(b => b.name == "Main menu"),
            "march end: March again · Change Loadout · Main menu");
        if (!change) yield break;
        change.onClick.Invoke();
        yield return Until(() => Step2 && Step2.Ready, 30);
        var screen = Step2;
        Check(screen && screen.CurrentMode == GMLoadoutScreen.Mode.New &&
              string.Equals(screen.Selected?.Id, marchSetup, StringComparison.OrdinalIgnoreCase),
            $"Change Loadout opens step 2 over the march map in new-march mode on the last Loadout ({screen?.Selected?.Id})");
        yield return new WaitForSecondsRealtime(.4f);
        if (screen) yield return Capture("march_end_change_loadout", screen.ScreenRoot);
        yield return Press(Key.Escape);
        yield return Until(() => !Step2, 10);
        yield return new WaitForSecondsRealtime(.3f);
        var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        Check(!Step2 && GameState.Flow == FlowState.MarchResult && selected && selected.name == "Change Loadout",
            "Back table: Esc on Change Loadout returns to the march end (Change Loadout selected)");
        yield return Press(Key.R);
        yield return Until(() => GameState.Flow == FlowState.MarchRoute && !GM.I.LoadingScene, 120);
        Check(GameState.Flow == FlowState.MarchRoute && string.Equals(GM.I.campaign?.SetupId, marchSetup, StringComparison.OrdinalIgnoreCase),
            "march end: R is still March again (same Loadout)");
    }

    // ------------------------------------------------------------------ the run

    IEnumerator Start()
    {
        Note($"Character select audit (C6). Forbidden words include \"setup\". Output {output}.");
        yield return Until(() => GM.I && !GM.I.LoadingScene && GameState.Flow == FlowState.Title && GMUIRoot.Instance, 120);
        if (!Check(GameState.Flow == FlowState.Title, "the title comes up")) { Finish(); yield break; }
        yield return new WaitForSecondsRealtime(.6f);
        GameRequests.StartNewGame?.Invoke();
        yield return Until(() => Step1 && Step1.Ready && Step1.Shown && Hall && Hall.Ready, 120);
        if (!Check(Step1 && Step1.Ready, "NEW GAME opens step 1")) { Finish(); yield break; }

        string only = GMMapUi.Argument("-charselmock");
        var wanted = Enumerable.Range(0, States.Length)
            .Where(i => only == null || States[i].StartsWith(only, StringComparison.OrdinalIgnoreCase)).ToList();
        if (wanted.Count == 0) { Check(false, $"-charselmock {only} names a state (v2_1 .. v2_8)"); Finish(); yield break; }

        foreach (var size in new[] { (1280, 720), (1920, 1080), (3840, 2160) })
        {
            bool reached = false;
            yield return Resize(size.Item1, size.Item2, ok => reached = ok);
            if (!reached)
            {
                Note($"SKIP {size.Item1}x{size.Item2}: the player window could not reach it on this screen.");
                continue;
            }
            foreach (int index in wanted)
            {
                RectTransform root = null;
                yield return Show(index, r => root = r);
                if (root) yield return Capture(States[index], root);
            }
        }
        yield return BackToStep1();

        // The keys and the pad, at 1920x1080 (step 2 and the march end need a hall and a real march).
        bool full = false;
        yield return Resize(1920, 1080, ok => full = ok);
        if (!full) Note("NOTE the input tests run at " + Screen.width + "x" + Screen.height + ".");
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        keyboard = InputSystem.AddDevice<Keyboard>();
        pad = InputSystem.AddDevice<Gamepad>();
        yield return Step1Keys();
        yield return Step2Keys();
        yield return TitleAndBack();
        if (Step1) yield return RunningKeys();
        if (GameState.Flow == FlowState.MarchRoute) yield return MarchEndKeys();
        DeedsStore.UseMock(null);
        Finish();
    }

    void Finish()
    {
        if (finished) return;
        finished = true;
        report.Add(violations == 0 ? "Character select audit clean." : $"Character select audit: {violations} finding(s).");
        try { File.WriteAllLines(Path.Combine(output ?? ".", "charsel_audit.txt"), report); }
        catch (Exception e) { Debug.LogError("[CharselAudit] " + e.Message); }
        Debug.Log("[CharselAudit] " + report.Last());
        Application.Quit(violations == 0 ? 0 : 2);
    }
}

/// C6: the hall sandbox's launch files (tools/CharselSandbox/*.bat, copied beside the exe by
/// GMMusterHallBuild.SandboxPlayer). -charselstate <state> sets up a state from real play, in the -savedir save the launch
/// file names beside the exe (never LocalLow), so MARCH afterwards is a normal session:
///   first, mid      nothing to do (the launch file's -deedsmock / -hallwins make the state);
///   all             both heroes' hall slots open the Storm (held in memory; put back on every visit to the hall);
///   knightmarch     a real march for the Knight-Marshal on Rimebound, then back to step 1 ("On the march");
///   bothmarch       the same for both heroes (the Sorcerer on Tide-Caller);
///   marchend        a real march, battle 1 ended at once (a loss), then Change Loadout opens on the march end.
internal sealed class GMCharselState : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        string state = GMMapUi.Argument("-charselstate");
        if (string.IsNullOrEmpty(state)) return;
        if (!Environment.GetCommandLineArgs().Any(a => string.Equals(a, "-savedir", StringComparison.OrdinalIgnoreCase)))
        {
            Debug.LogError("[CharselState] -charselstate needs a -savedir beside the exe (never the player's own saves).");
            return;
        }
        var host = new GameObject("Charsel state");
        DontDestroyOnLoad(host);
        host.AddComponent<GMCharselState>().state = state.ToLowerInvariant();
    }

    string state;
    GMMusterHall mocked;

    static void Log(string line) => Debug.Log("[CharselState] " + line);

    static IEnumerator Until(Func<bool> done, float seconds)
    {
        float giveUp = Time.realtimeSinceStartup + seconds;
        while (!done() && Time.realtimeSinceStartup < giveUp) yield return null;
    }

    static bool StepOneUp => GMHeroStep.Current && GMHeroStep.Current.Ready && GMHeroStep.Current.Shown &&
                             GM.I && GM.I.HeroPicker && GM.I.HeroPicker.Ready;

    IEnumerator Start()
    {
        Log("state " + state);
        if (state is "first" or "mid") yield break;
        if (state == "all") yield break; // Update puts the Storm slots in on every hall visit
        yield return Until(() => StepOneUp, 180);
        if (!StepOneUp) { Log("step 1 never came up"); yield break; }
        if (state is "knightmarch" or "bothmarch" or "marchend")
        {
            yield return BeginMarch(0, "Rimebound", Domain.Frost);
            if (state == "bothmarch")
            {
                yield return BackToStepOne();
                yield return BeginMarch(1, "Tide-Caller", Domain.Blood);
            }
            if (state == "marchend") yield return EndMarch();
            else yield return BackToStepOne();
        }
        Log("ready: " + state);
    }

    void Update()
    {
        if (state != "all" || !StepOneUp || GM.I.HeroPicker == mocked) return;
        mocked = GM.I.HeroPicker;
        GM.I.MockHallSlot(0, GMCharselAudit.FakeSlot(DeedsCatalogue.Knight, false, true));
        GM.I.MockHallSlot(1, GMCharselAudit.FakeSlot(DeedsCatalogue.Sorcerer, false, true));
        Log("all: the Storm is open for both heroes");
    }

    /// From step 1: the hero's step 2, the Loadout chosen (when open), MARCH, and wait for the march route.
    IEnumerator BeginMarch(int hero, string loadout, Domain domain)
    {
        yield return Until(() => StepOneUp, 120);
        if (GM.I.HeroPicker.SlotOf(hero)?.CanContinue == true) { Log($"hero {hero} already marches"); yield break; }
        GMHeroStep.Current.PressHero(hero);
        yield return Until(() => GMLoadoutScreen.Current && GMLoadoutScreen.Current.Ready, 30);
        var screen = GMLoadoutScreen.Current;
        if (!screen) { Log("step 2 never opened"); yield break; }
        string heroId = hero == 1 ? DeedsCatalogue.Sorcerer : DeedsCatalogue.Knight;
        var setup = Setups.For(heroId).FirstOrDefault(s => string.Equals(s.Name, loadout, StringComparison.OrdinalIgnoreCase)) ??
                    Setups.For(heroId).FirstOrDefault(s => s.HasDomain && s.Domain == domain);
        if (setup != null && !screen.ChooseLoadout(setup.Id)) Log($"{loadout} is locked here: the march begins on {screen.Selected?.Id}");
        yield return new WaitForSecondsRealtime(.3f);
        screen.PressMain();
        yield return Until(() => GameState.Flow == FlowState.MarchRoute && !GM.I.LoadingScene && GM.I.MarchMapView, 120);
        yield return new WaitForSecondsRealtime(.6f);
        Log($"hero {hero} marches on {GM.I.campaign?.SetupId}");
    }

    static IEnumerator BackToStepOne()
    {
        if (GameState.Flow == FlowState.MarchRoute) GameRequests.QuitToTitle?.Invoke();
        yield return Until(() => GameState.Flow == FlowState.Title && GM.I && !GM.I.LoadingScene, 60);
        yield return new WaitForSecondsRealtime(.5f);
        GameRequests.StartNewGame?.Invoke();
        yield return Until(() => StepOneUp, 120);
    }

    static IEnumerator EndMarch()
    {
        if (GameState.Flow != FlowState.MarchRoute) yield break;
        GM.I.MarchMapView.PickNumber(0);
        yield return Until(() => GameState.Flow == FlowState.Battle && !GM.I.LoadingScene && Battle.I, 120);
        yield return new WaitForSecondsRealtime(1f);
        if (Battle.I) Battle.I.DebugFinish(false);
        yield return Until(() => GameState.Flow == FlowState.MarchResult && GM.I.MarchPage && !GM.I.LoadingScene, 120);
        yield return new WaitForSecondsRealtime(1f);
        if (GM.I.MarchMapView) GM.I.MarchMapView.OpenChangeLoadout();
    }
}
#endif
