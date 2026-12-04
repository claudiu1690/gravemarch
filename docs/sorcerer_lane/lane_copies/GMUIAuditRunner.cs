#if (GM_DEBUG || DEBUG) && !UNITY_EDITOR && !GM_SANDBOX
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Gravemarch.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Runs the existing player UI against a disposable campaign.
internal sealed class GMUIAuditRunner : MonoBehaviour
{
    const string ReportFile = "layout_audit_current.txt";
    const string MenusAReportFile = "menusA_layout_audit.txt";
    static string save, output, reportDirectory;
    static bool menusAOnly, marchOnly;
    internal static Action<string> EndingCue;
    GMUIRoot root;
    int width, height, pictures;
    int menusAViolations, menusAMissing;
    string MenusAReport => Path.Combine(output, "after", MenusAReportFile);
    static readonly HashSet<string> MenusA = new(StringComparer.Ordinal)
    {
        "title", "title_continue", "title_continue_battle", "options_title", "options_pause", "credits",
        "march_lines_drawing", "march_road", "march_continue_road", "march_continue_battle", "march_runes", "march_result",
        "march_level_up", "march_keep", "march_victory", "march_opening_glide", "march_far_zoom",
        "march_zoom_out", "march_zoom_in", "march_panned",
        "march_keep_zoom_out", "march_keep_zoom_in", "march_keep_panned",
        "march_runes_empty", "march_runes_filled", "march_skills_empty", "march_skills_filled", "march_stats",
        "march_lord_fork", "march_mid_fork", "march_step8_lord",
        "march_domains_zero", "march_domains_partial", "march_domains_full",
        "hero_creation", "hero_preview_loading", "hero_name_empty",
        "conquest_runes", "conquest_runes_empty",
        "confirm_title_quit", "confirm_pause_quit", "confirm_sigil", "confirm_defeat_report", "confirm_regent_quit",
        "loading_battle_transition", "regent_fall", "regent_courtyard", "regent_loading_cloud",
        "regent_keep_fallen", "regent_keep_lightning", "regent_result", "regent_conquered_map",
    };
    readonly HashSet<string> states = new(StringComparer.Ordinal);
    readonly Dictionary<string, string> unavailable = new(StringComparer.Ordinal);
    readonly List<string> menusB = new();
    int menusBViolations, menusBCaptures, modalViolations, pickerMissing;
    static readonly string[] PickerProofs =
    {
        "battle_auto_aim_on", "level_up", "level_up_mid_deal", "level_up_hover", "level_up_burst", "level_up_fly",
        "level_up_tiers", "shrine_gift", "altar_pact", "arena_wager"
    };
    readonly WaitForEndOfFrame endOfFrame = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void CheckArguments()
    {
        var args = Environment.GetCommandLineArgs();
        if (!args.Contains("-uiaudit", StringComparer.OrdinalIgnoreCase)) return;
        marchOnly = args.Contains("-uiaudit-march", StringComparer.OrdinalIgnoreCase);
        menusAOnly = marchOnly || args.Contains("-uiaudit-menusA", StringComparer.OrdinalIgnoreCase);
#if !GM_DEBUG
        if (!Debug.isDebugBuild) return;
#endif
        try
        {
            // Validate before Boot or another proof can read, archive or load a campaign.
            if (args.Count(a => a.Equals("-savedir", StringComparison.OrdinalIgnoreCase)) != 1 ||
                args.Any(a => a.Equals("-autotest", StringComparison.OrdinalIgnoreCase) ||
                    a.StartsWith("-endingtest", StringComparison.OrdinalIgnoreCase) ||
                    a.StartsWith("-endingcontinue", StringComparison.OrdinalIgnoreCase) ||
                    a.StartsWith("-clip", StringComparison.OrdinalIgnoreCase) ||
                    a.StartsWith("-inventoryshots", StringComparison.OrdinalIgnoreCase) ||
                    a.StartsWith("-mapui", StringComparison.OrdinalIgnoreCase) ||
                    a.StartsWith("-mapr", StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("Run -uiaudit by itself with one -savedir.");
            string requested = GMMapUi.Argument("-savedir");
            if (!GMMapShots.Isolated(requested))
                throw new ArgumentException("-uiaudit requires an isolated -savedir inside the player project.");
            string resolvedSave = Path.GetFullPath(requested);
            if (File.Exists(resolvedSave) ||
                Directory.Exists(resolvedSave) && Directory.EnumerateFileSystemEntries(resolvedSave).Any())
                throw new ArgumentException("-savedir must be a new or empty directory.");
            var project = new DirectoryInfo(Environment.CurrentDirectory);
            if (!File.Exists(Path.Combine(project.FullName, "Assets", "Gravemarch", "UI", "GMUIRoot.prefab")) ||
                !resolvedSave.StartsWith(project.FullName + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Launch -uiaudit from the Gravemarch project with a save directory inside it.");
            var auditDocs = Path.Combine(project.FullName, "docs", "ui_audit");
            if (resolvedSave.TrimEnd(Path.DirectorySeparatorChar).Equals(auditDocs, StringComparison.OrdinalIgnoreCase) ||
                resolvedSave.StartsWith(auditDocs + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Keep -savedir outside docs/ui_audit.");
            save = resolvedSave;
            output = Directory.CreateDirectory(Path.Combine(save, "ui_audit")).FullName;
            if (!menusAOnly) reportDirectory = Directory.CreateDirectory(Path.Combine(auditDocs, "after")).FullName;
        }
        catch (Exception e)
        {
            Debug.LogError("[UI audit] " + e.Message);
            Environment.Exit(2);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (save == null) return;
        var host = new GameObject("UI audit runner");
        DontDestroyOnLoad(host);
        host.AddComponent<GMUIAuditRunner>();
    }

    IEnumerator Start()
    {
        bool failed = false;
        yield return Drive(Run(), e =>
        {
            failed = true;
            Debug.LogError("[UI audit] FAILED " + e);
            File.AppendAllText(MenusAReport, "FAILED " + e.Message + Environment.NewLine);
        });
        if (!menusAOnly)
        {
            menusB.Insert(0, $"Gravemarch menusB layout audit. Captured {menusBCaptures} frames. TMP glyph bounds and stock plate insets.");
            menusB.Add(failed || pickerMissing > 0
                ? $"INCOMPLETE: {menusBViolations} violations across the frames reached, {pickerMissing} required captures missing."
                : $"VIOLATIONS: {menusBViolations}");
            File.WriteAllLines(Path.Combine(reportDirectory, "menusB_layout_audit.txt"), menusB);
        }
        Application.Quit(failed || menusAMissing > 0 || menusAViolations > 0 ? 2 :
            menusBViolations > 0 || modalViolations > 0 || pickerMissing > 0 ? 1 : 0);
    }

    // Unity schedules nested enumerators separately. Drive them here so a failed screen can
    // return control to the route that opened it and let that route close its UI.
    static IEnumerator Drive(IEnumerator routine, Action<Exception> failed)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(routine);
        try
        {
            while (stack.Count > 0)
            {
                object instruction;
                try
                {
                    var step = stack.Peek();
                    if (!step.MoveNext()) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                    instruction = step.Current;
                    if (instruction is IEnumerator child) { stack.Push(child); continue; }
                }
                catch (Exception e)
                {
                    failed(e);
                    yield break;
                }
                yield return instruction;
            }
        }
        finally
        {
            while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose();
        }
    }

    IEnumerator Attempt(IEnumerator routine, params string[] screens) => Drive(routine, e =>
    {
        if (screens.Length == 0) Record(e.Message);
        foreach (string screen in screens) Unavailable(screen, e.Message);
    });

    void Unavailable(string screen, string reason)
    {
        if (!states.Contains(screen)) unavailable.TryAdd(screen, reason);
    }

    IEnumerator Run()
    {
        Application.runInBackground = true;
        Directory.CreateDirectory(Path.GetDirectoryName(MenusAReport));
        File.WriteAllText(MenusAReport,
            "Gravemarch menusA. Rendered TMP glyphs, 16 px reference padding, text and control overlaps." +
            Environment.NewLine + "The conquered-map capture audits the Pale Keep plate. The shared map UI is covered by the conquest audit." +
            Environment.NewLine);
        if (!menusAOnly) File.WriteAllText(Path.Combine(output, ReportFile),
            "Gravemarch UI layout audit. Rendered TMP glyphs, 16 px reference padding, text and control overlaps." +
            Environment.NewLine + "Measurements are in screen pixels. Review intentional layers against their PNGs." +
            Environment.NewLine);
        yield return Until(() => GMUIRoot.Instance && Is(FlowState.Title), "title and GMUIRoot");
        Require(string.Equals(Path.GetFullPath(Campaign.SavePath), Path.Combine(save, "gravemarch_save.json"),
                    StringComparison.OrdinalIgnoreCase) &&
                string.Equals(Path.GetFullPath(Gear.SavePath), Path.Combine(save, "gravemarch_gear.json"),
                    StringComparison.OrdinalIgnoreCase), "Boot did not use the requested save override.");
        root = GMUIRoot.Instance;
        Require(EventSystem.current, "Missing EventSystem.");
        foreach (var module in EventSystem.current.GetComponents<BaseInputModule>()) module.enabled = false;
        root.handleEscape = false;
        Hero.ClipInvulnerable = true;

        foreach (var size in new[] { (1920, 1080), (1280, 720) })
        {
            (width, height) = size;
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            yield return Until(() => Screen.width == width && Screen.height == height, "requested resolution");
            yield return new WaitForSecondsRealtime(.35f);
            states.Clear();
            unavailable.Clear();
            yield return CampaignPass();
            foreach (string screen in MenusA.Where(s => !marchOnly || IsMarchAuditState(s)).OrderBy(s => s, StringComparer.Ordinal))
                if (!states.Contains(screen))
                {
                    menusAMissing++;
                    string reason = unavailable.TryGetValue(screen, out var cause) ? cause : "the capture route did not reach this state";
                    File.AppendAllText(MenusAReport, $"[{width}x{height}] UNAVAILABLE {screen} ({reason})" + Environment.NewLine);
                }
            foreach (var (screen, reason) in unavailable)
                if (!states.Contains(screen))
                {
                    string message = $"UNAVAILABLE {screen} ({reason})";
                    Record(message);
                    if (!menusAOnly && MenusBState(screen)) menusB.Add($"[{width}x{height}] {message}");
                }
            if (!menusAOnly)
                foreach (string screen in PickerProofs)
                    if (!states.Contains(screen))
                    {
                        pickerMissing++;
                        menusB.Add($"[{width}x{height}] REQUIRED CAPTURE MISSING: {screen}");
                    }
            // Card pagination and the available hover targets can change with the layout.
            Record("Captured " + states.Count + " frames at this resolution.");
        }
        string done = $"COMPLETE: {pictures} PNGs across both resolutions. Modal layering violations: {modalViolations}.";
        if (!menusAOnly) File.AppendAllText(Path.Combine(output, ReportFile), done + Environment.NewLine);
        File.AppendAllText(MenusAReport, $"UNAVAILABLE: {menusAMissing}{Environment.NewLine}VIOLATIONS: {menusAViolations}{Environment.NewLine}");
        Debug.Log("[UI audit] " + done);
    }

    static bool IsMarchAuditState(string state) => state.StartsWith("march_", StringComparison.Ordinal) ||
        state is "title" or "title_continue" or "title_continue_battle" or "options_title" or "credits" or
            "confirm_title_quit" or "hero_creation" or "hero_preview_loading" or "hero_name_empty";

    IEnumerator CampaignPass()
    {
        UnityEngine.Random.InitState(10);
        GM.I.SeedOffers(10);
        yield return Attempt(TitleShots(), "title", "options_title", "credits", "confirm_title_quit", "debug_panel");
        Unavailable("legacy_gear", "fixed gear has no gear pickup, Armoury, Spoils or gear confirmation");
        Unavailable("guard_picker", "requires the retired gear system");
        Unavailable("hero_select", "there is no player route for this placeholder");
        Unavailable("alternative_map_layouts", "requires a review flag or the missing-UI fallback");
        Unavailable("editor_mockups", "available only in the Unity Editor");

        yield return MarchPass();
        if (marchOnly) yield break;

        // The retired conquest screens are still covered by the existing isolated fixture.
        GM.I.AuditConquest = true;
        GameRequests.StartNewGame();
        GameRequests.ConfirmHero(GameState.HeroDraft);
        GM.I.campaign.mapSeed = 10;
        yield return Until(() => Is(FlowState.ConquestMap), "legacy audit fixture");
        yield return Attempt(PlayFixture());
        yield return Attempt(StageFrontier());
        yield return Attempt(ContinueFixture());
        if (menusAOnly)
        {
            yield return Attempt(DressedMapRunes(), "conquest_runes", "conquest_runes_empty");
        }
        else yield return Attempt(Map(), MapScreens());

        yield return Attempt(Hold(), new[]
        {
            "loading_battle_transition", "battle_opening_notice", "battle_hold", "battle_damage_numbers",
            "battle_rune_notice", "level_up", "shrine_gift", "altar_pact", "result_defeat", "confirm_defeat_report", "result_quit_dialog",
        }.Concat(PauseScreens).ToArray());
        if (!menusAOnly)
        {
            yield return Attempt(March(), "battle_march", "result_victory", "result_rune_finds");
            yield return Attempt(Arena(), "battle_arena", "arena_wager");
        }
        yield return Attempt(Lord(), "confirm_sigil", "result_lord_rune");
        yield return Attempt(Regent(), "battle_regent_boss_bar", "regent_fall", "regent_courtyard",
            "regent_loading_cloud", "regent_keep_fallen", "regent_keep_lightning", "regent_result", "confirm_regent_quit", "regent_conquered_map");

        yield return Attempt(ReturnToTitle());
        GM.I.AuditConquest = false;
    }

    IEnumerator MarchPass()
    {
        GameRequests.StartNewGame();
        yield return Until(() => Is(FlowState.CreateHero), "hero creation");
        yield return Attempt(HeroCreationShot(), "hero_creation");
        GameRequests.ConfirmHero(new HeroLook { name = "Aldren" });
        yield return Until(() => Is(FlowState.MarchRoute) && GM.I.MarchPage, "starting road");
        Require(GM.I.MarchMapView.Opening, "New game did not start the castle glide");
        yield return new WaitForSecondsRealtime(.8f);
        Require(GM.I.MarchMapView.Opening, "the camera settled before the glide midpoint");
        yield return Shot("march_opening_glide", GM.I.MarchPage);
        yield return Until(() => !GM.I.MarchMapView.Opening, "the opening glide settles");
        yield return RoadBuildShot(0, "march_skills_empty");
        yield return RoadBuildShot(1, "march_stats");
        yield return RoadBuildShot(2, "march_domains_zero");
        yield return RoadBuildShot(3, "march_runes_empty");

        GM.I.ChooseMarchNode(0);
        yield return Until(() => Is(FlowState.Battle) && Battle.I && Hero.I, "opening march battle");
        GM.I.OfferCards(CardKind.NewSkill, null);
        yield return Until(() => Is(FlowState.LevelUp) && GM.I.CurrentCards?.Count > 0, "march level-up");
        yield return new WaitForSecondsRealtime(.65f);
        yield return Shot("march_level_up", root.levelUp.transform);
        GameRequests.ChooseCard(0);
        string skill = GM.I.campaign.build.skills.Single().def.id;
        Hero.I.Hp = Hero.I.HpMax - 23;
        float carryHp = Hero.I.Hp;
        Battle.I.DebugFinish(true);
        yield return Until(() => Is(FlowState.MarchRoute) && GM.I.MarchPage, "first fork");
        var map = GM.I.MarchMapView;
        yield return Until(() => map.RoadDrawProgress >= .45f, "the step 2 roads are halfway through drawing");
        yield return Shot("march_lines_drawing", map.Page);
        yield return Until(() => map.RoadDrawProgress >= 1, "the step 2 roads finish drawing");
        yield return Shot("march_road", map.Page);

        GameRequests.QuitToTitle();
        yield return Until(() => Is(FlowState.Title), "title with road checkpoint");
        yield return ContinueShot();
        GameRequests.ContinueGame();
        yield return Until(() => Is(FlowState.MarchRoute) && GM.I.MarchPage, "continued march road");
        Require(MarchRun.Stage == 0 && GMDomainLedger.Points(Domain.Bone) == 3 &&
            GM.I.campaign.build.Owned(skill) != null, "Continue lost Domain points or a level-up pick");
        Require(map.RoadDrawProgress >= 1, "Continue replayed the road reveal");
        yield return new WaitForSecondsRealtime(.55f);
        yield return Shot("march_continue_road", GM.I.MarchPage);

        GM.I.MarchMapView.SetAuditView(wide: true);
        yield return Shot("march_far_zoom", GM.I.MarchPage);
        yield return MarchInput(keep: false);
        yield return RoadBuildShot(0, "march_skills_filled");
        yield return RoadBuildShot(2, "march_domains_partial");
        yield return RoadBuildShot(3, "march_runes");

        GM.I.ChooseMarchNode(1);
        yield return Until(() => Is(FlowState.Battle) && Battle.I && Hero.I, "second march battle");
        Require(Mathf.Approximately(Hero.I.Hp, carryHp), "the next battle lost the hero's carried HP");
        GameRequests.Pause();
        GameRequests.QuitToTitle();
        yield return Until(() => Is(FlowState.Title), "title with battle checkpoint");
        yield return ContinueShot("title_continue_battle");
        GameRequests.ContinueGame();
        yield return Until(() => Is(FlowState.Battle) && Battle.I && Hero.I && Battle.I.MarchKillTarget > 0,
            "continued march battle");
        Require(MarchRun.Stage == 1 && MarchRun.Path[1] == 1 && Mathf.Approximately(Hero.I.Hp, carryHp),
            "Continue lost the chosen fork or the entry HP");
        yield return Until(() => root.battle.goalCountLabel && root.battle.goalCountLabel.gameObject.activeInHierarchy &&
            root.battle.goalCountLabel.text.StartsWith("Kills: ", StringComparison.Ordinal), "march wave kill counter");
        yield return Until(() => root.banner.subtitle.text == $"Clear {GMArena.Waves} waves.", "march opening banner");
        yield return new WaitForSecondsRealtime(.25f);
        yield return Shot("march_continue_battle", root.battle.transform);

        Battle.I.DebugFinish(true);
        yield return Until(() => Is(FlowState.MarchRoute) && GM.I.MarchPage, "the first Lord fork");
        Require(RuneBook.Socketed(0)?.Domain == Domain.Blood, "the chosen rune reward was not socketed");
        GM.I.campaign.Runes.Grant(RuneBook.Find("blood:greater"));
        GM.I.campaign.Runes.Grant(RuneBook.Find("blood:greater"));
        var frostTip = RuneBook.Catalog.First(rune => rune.Domain == Domain.Frost && rune.Grade == RuneGrade.Greater);
        GM.I.campaign.Runes.Grant(frostTip);
        Require(RuneBook.Socket(frostTip, 1), "could not fill the tip socket for the Runes capture");
        yield return Until(() => map.RoadDrawProgress >= 1, "the Lord fork roads finish drawing");
        yield return Shot("march_lord_fork", GM.I.MarchPage);
        yield return RoadBuildShot(3, "march_runes_filled");
        GM.I.ChooseMarchNode(0);
        yield return Until(() => Is(FlowState.Battle) && Battle.I && Hero.I, "opening Lord battle");

        Battle.I.DebugFinish(false);
        yield return Until(() => Is(FlowState.MarchResult) && GM.I.MarchPage, "march result");
        yield return new WaitForSecondsRealtime(.25f);
        yield return Shot("march_result", GM.I.MarchPage);
        GameRequests.QuitToTitle();
        yield return Until(() => Is(FlowState.Title), "title after march");
        Require(!GameState.HasSave, "a finished march still offers Continue");

        // Use the ordinary Continue route to light a mid-march fork and then the last Lord.
        var mid = new Campaign { look = new HeroLook { name = "Aldren" }, march = new MarchRun.Checkpoint() };
        mid.march.path.AddRange(new[] { 0, 1, 0 });
        mid.march.cleared = mid.march.path.Count;
        mid.march.hp = HeroKit.Current.life;
        mid.RestoreMarchRoad();
        mid.Save();
        GameRequests.ContinueGame();
        yield return Until(() => Is(FlowState.MarchRoute) && GM.I.MarchPage, "the middle fork on the road");
        yield return new WaitForSecondsRealtime(.65f);
        yield return Shot("march_mid_fork", GM.I.MarchPage);
        GameRequests.QuitToTitle();
        yield return Until(() => Is(FlowState.Title), "title after the middle fork");

        // Stage a late checkpoint and cross the last Lord and the Pale Keep through the real result path.
        var late = new Campaign { look = new HeroLook { name = "Aldren" }, march = new MarchRun.Checkpoint() };
        late.march.path.AddRange(new[] { 0, 1, 0, 0, 0, 0, 1 });
        Require(late.KnightLookIndex == 0 && KnightLooks.NameOf(0) == "Worn soldier", "the fresh march did not start as Worn soldier");
        Require(late.RecordLordWin() && !late.RecordLordWin() && late.KnightLookIndex == 1 && KnightLooks.NameOf(1) == "Knight",
            "the first two Lord wins did not leave the Knight look equipped");
        Require(late.RecordLordWin() && !late.RecordLordWin() && late.KnightLookIndex == 2 && KnightLooks.NameOf(2) == "Dark knight",
            "the third and fourth Lord wins did not leave the Dark knight look equipped");
        late.march.cleared = late.march.path.Count;
        late.march.hp = HeroKit.Current.life;
        late.RestoreMarchRoad();
        late.Save();
        GameRequests.QuitToTitle();
        yield return Until(() => Is(FlowState.Title) && GameState.HasSave, "title with Pale Keep checkpoint");
        GameRequests.ContinueGame();
        yield return Until(() => Is(FlowState.MarchRoute) && GM.I.MarchPage, "the last Lord on the road");
        yield return new WaitForSecondsRealtime(.65f);
        yield return Shot("march_step8_lord", GM.I.MarchPage);
        var realPoints = GameState.DomainPoints;
        try
        {
            GameState.DomainPoints = BuildData.Domains.Where(d => d is Domain.Frost or Domain.Hex or Domain.Blood or Domain.Bone)
                .ToDictionary(d => d, _ => 9);
            yield return RoadBuildShot(2, "march_domains_full");
        }
        finally { GameState.DomainPoints = realPoints; }
        GM.I.ChooseMarchNode(0);
        yield return Until(() => Is(FlowState.Battle) && Battle.I && Hero.I, "last Lord battle");
        Require(MarchRun.Current.Lord == "Malachar Gravecant", "the gate forgot the prior fork");
        Battle.I.DebugFinish(true);
        yield return Until(() => Is(FlowState.MarchRoute) && GM.I.MarchPage, "the Pale Keep on the road");
        Require(map.RoadDrawProgress < 1, "the fixed Pale Keep step skipped the road reveal");
        Require(GM.I.campaign.KnightLookIndex == 3 && KnightLooks.NameOf(3) == "Grave champion" &&
            RuneBook.Socketed(0)?.Domain == Domain.Hex &&
            RuneBook.Catalog.Any(rune => rune.Domain == Domain.Hex && RuneBook.Available(rune) > 0),
            "the fifth Lord did not pay both runes and unlock Grave champion");
        yield return new WaitForSecondsRealtime(.65f);
        yield return Shot("march_keep", GM.I.MarchPage);
        yield return MarchInput(keep: true);
        GM.I.ChooseMarchNode(0);
        yield return Until(() => Is(FlowState.Battle) && Battle.I && Battle.I.regent && Hero.I, "Pale Keep battle");
        Battle.I.DebugFinish(true);
        yield return Until(() => Is(FlowState.MarchResult) && GM.I.MarchPage, "Pale Keep victory");
        yield return new WaitForSecondsRealtime(.25f);
        yield return Shot("march_victory", GM.I.MarchPage);
        Click(GM.I.MarchPage.GetComponentsInChildren<Button>().Single(button => button.name == "Main menu"));
        yield return Until(() => Is(FlowState.Title), "title after Pale Keep");
        Require(!GameState.HasSave, "a victorious march still offers Continue");
    }

    IEnumerator RoadBuildShot(int tab, string state)
    {
        GM.I.MarchMapView.OpenBuild(tab);
        yield return Until(() => root.pause.RoadOpen && root.pause.isActiveAndEnabled, "road build window");
        var runes = tab == 3 ? root.pause.GetComponentInChildren<GMRunesScreen>() : null;
        yield return new WaitForSecondsRealtime(tab == 2 ? GMDomainBanner.CaptureDelay : .18f);
        yield return Shot(state, root.pause.AuditWindow, runes: runes);
        Click(root.pause.GetComponentsInChildren<Button>().Single(button => button.name == "Back to the road"));
        yield return Until(() => GM.I.MarchPage && GM.I.MarchPage.gameObject.activeInHierarchy, "road after Your Build");
        Require(GM.I.MarchMapView.RoadDrawProgress >= 1, "reopening the march map replayed the road reveal");
    }

    IEnumerator TitleShots()
    {
        bool priorSave = GameState.HasSave;
        GameState.HasSave = false;
        root.title.Refresh();
        yield return Shot("title");
        yield return Attempt(QuitConfirmation(root.title.quit, () => root.title.QuitDialog, "confirm_title_quit"), "confirm_title_quit");
        GameState.HasSave = priorSave;
        yield return Attempt(MenuOverlay(() => root.title.options, () => root.options.transform, "options_title"), "options_title");
        yield return Attempt(MenuOverlay(() => root.title.credits, () => root.credits.transform, "credits"), "credits");
#if GM_DEBUG
        if (DebugPanel.I)
        {
            DebugPanel.I.open = true;
            yield return Shot("debug_panel");
            DebugPanel.I.open = false;
        }
        else Unavailable("debug_panel", "the GM_DEBUG panel was not installed");
#else
        Unavailable("debug_panel", "requires a GM_DEBUG player");
#endif
    }

    IEnumerator QuitConfirmation(Button open, Func<RectTransform> shade, string state)
    {
        Click(open);
        var dialog = shade();
        Require(dialog && dialog.gameObject.activeInHierarchy, "Quit confirmation did not open.");
        var keep = dialog.GetComponentsInChildren<Button>().Single(b => b.name == "KEEP PLAYING");
        try
        {
            Require(EventSystem.current.currentSelectedGameObject == keep.gameObject, "Keep Playing did not hold focus.");
            yield return Shot(state, dialog);
        }
        finally { if (CanClick(keep)) Click(keep); }
    }

    IEnumerator MenuOverlay(Func<Button> open, Func<Transform> panel, string state)
    {
        try
        {
            Click(open());
            yield return Shot(state, panel());
        }
        finally { root.CloseOverlays(); }
    }

    IEnumerator HeroCreationShot()
    {
        yield return Until(() => GameState.HeroPreviewRT, "hero preview", 5);
        var preview = GameState.HeroPreviewRT;
        try
        {
            GameState.HeroPreviewRT = null;
            root.createHero.Refresh();
            yield return Shot("hero_preview_loading", root.createHero.transform);
        }
        finally
        {
            GameState.HeroPreviewRT = preview;
            root.createHero.Refresh();
        }
        root.createHero.nameField.text = "";
        root.createHero.Refresh();
        yield return Shot("hero_name_empty", root.createHero.transform);
        root.createHero.nameField.text = "Aldren";
        root.createHero.Refresh();
        yield return Shot("hero_creation", root.createHero.transform);
    }

    IEnumerator PlayFixture()
    {
        yield return MapReady();
        var campaign = GM.I.campaign;
        var opening = campaign.Find("cold_harrow");
        if (!campaign.Attackable(opening) || opening.battle != "Hold")
            opening = campaign.provinces.FirstOrDefault(p => p.battle == "Hold" && campaign.Attackable(p));
        Require(opening != null, "Fixture has no opening Hold for level-up picks.");

        // Socket two Domains outside the opening province's main Domain to widen its card pool.
        foreach (var rune in RuneBook.Catalog.Where(r => r.Grade != RuneGrade.Grand))
            campaign.Runes.Grant(rune);
        SocketDomains(BuildData.Domains.Where(d => d != opening.pointsA).Take(2).ToArray());

        yield return Attack(opening.id, autoplay: false);
        const int picks = 20;
        Battle.I.GiveLevels(picks);
        for (int i = 0; i < picks; i++)
        {
            yield return Until(() => GameState.Flow == FlowState.LevelUp && GM.I.CurrentCards?.Count > 0,
                "fixture level-up pick " + (i + 1), 8);
            var cards = GM.I.CurrentCards;
            int pick = cards.FindIndex(c => c.kind == CardKind.NewSkill);
            if (pick < 0 && campaign.build.passives.Count < 2) pick = cards.FindIndex(c => c.kind == CardKind.Passive);
            GameRequests.ChooseCard(Math.Max(0, pick));
        }

        // Win through the regular result path so the chosen cards survive battle carry.
        Battle.I.DebugFinish(true);
        yield return ReturnToMap();
    }

    IEnumerator StageFrontier()
    {
        yield return MapReady();
        var campaign = GM.I.campaign;
        // The sixth battle unlocks risks. Keep a Hold, March, Arena and Lord on the map for capture.
        while (campaign.taken < 5)
        {
            var next = campaign.provinces.Where(p => !p.start && !p.stronghold && campaign.Attackable(p) &&
                    p.battle != "Arena" && p.kind != "Lord")
                .Where(p => campaign.provinces.Count(q => !q.held && !q.stronghold && q.battle == p.battle && q.kind != "Lord") > 1)
                .OrderBy(p => p.id == "mirewake").ThenBy(p => campaign.Depth(p))
                .ThenBy(p => p.id, StringComparer.Ordinal).FirstOrDefault();
            if (next == null) break;
            TakeProvince(campaign, next);
        }

        // A province with two reward Domains can supply the other half of the four-Domain toggle pool.
        var dual = campaign.provinces.Where(p => campaign.Attackable(p) && !p.stronghold &&
                p.amountA > 0 && p.amountB > 0 && p.pointsA != p.pointsB)
            .OrderBy(p => p.pointsA == Domain.Frost || p.pointsB == Domain.Frost)
            .ThenBy(p => campaign.Depth(p)).FirstOrDefault();
        if (dual != null)
            SocketDomains(BuildData.Domains.Where(d => d != dual.pointsA && d != dual.pointsB).ToArray());
        if (!campaign.sigils.Contains("blood")) campaign.sigils.Add("blood");
        campaign.carried = "blood";

        PublishFrontier(campaign);
        campaign.Save();
        Record($"Staged level {campaign.build.level}, {campaign.build.skills.Count} skills, {campaign.taken} conquered provinces, " +
            string.Join(", ", BuildData.Domains.Select(d => $"{d} {GMDomainLedger.Points(d)}")));
    }

    static void SocketDomains(Domain[] domains)
    {
        var stones = domains.Take(RuneBook.SocketCount).Select((domain, index) =>
        {
            var grade = index == 0 ? RuneGrade.Grand : RuneGrade.Greater;
            return RuneBook.Catalog.First(r => r.Domain == domain && r.Grade == grade);
        }).ToArray();
        // Release moved stones before reserving them in their new sockets.
        for (int i = 0; i < stones.Length; i++)
            if (RuneBook.Socketed(i) != stones[i]) RuneBook.Unsocket(i);
        for (int i = 0; i < stones.Length; i++)
        {
            if (RuneBook.Socketed(i) != stones[i])
            {
                if (RuneBook.Available(stones[i]) == 0) GM.I.campaign.Runes.Grant(stones[i]);
                Require(RuneBook.Socket(stones[i], i), "could not socket " + stones[i].Name);
            }
        }
    }

    static void TakeProvince(Campaign campaign, Campaign.Province province)
    {
        campaign.TakeProvince(province);
        province.endClaimed = true;
    }

    static void PublishFrontier(Campaign campaign)
    {
        GameState.Provinces = campaign.Views();
        GM.I.PublishMap();
    }

    IEnumerator ContinueFixture()
    {
        yield return MapReady();
        GameRequests.QuitToTitle();
        yield return Until(() => Is(FlowState.Title), "title with staged save");
        GameRequests.ContinueGame();
        yield return Until(() => Is(FlowState.ConquestMap), "continued conquest");
    }

    IEnumerator ContinueShot(string state = "title_continue")
    {
        yield return Until(() => GameState.HasSave && root.title.continueGame.gameObject.activeInHierarchy,
            "Continue is missing from the title", 5);
        yield return Shot(state);
    }

    IEnumerator Hold()
    {
        yield return MapReady();
        var hold = FindBattle(p => !p.isStronghold && p.battle == "Hold" && p.kind != "Lord", "Hold", "mirewake");
        yield return Attack(hold.id, loadingShot: true, autoplay: false);
        yield return new WaitForSecondsRealtime(1.3f);
        if (menusAOnly)
        {
            GameRequests.Pause();
            yield return Until(() => Is(FlowState.Paused), "pause for menusA", 5);
            yield return Attempt(PauseOptions(), "options_pause");
            yield return Attempt(PauseQuit(), "confirm_pause_quit");
            GameRequests.Resume();
            Battle.I.DebugFinish(false);
            yield return ReturnToMap();
            yield return Attempt(DefeatReport(), "confirm_defeat_report");
            yield break;
        }
        root.banner.ShowNow(GameState.ProvinceName, "Clear the field.");
        yield return Shot("battle_opening_notice");
        if (!menusAOnly)
        {
            bool autoAim = GameState.AutoAim;
            try
            {
                GameState.AutoAim = true;
                yield return null;
                yield return Shot("battle_auto_aim_on", root.battle.transform);
            }
            finally { GameState.AutoAim = autoAim; }
        }
        yield return Attempt(HoldHud(), "battle_hold");
        yield return Attempt(DamageNumbers(), "battle_damage_numbers");
        yield return Attempt(RuneNotice(), "battle_rune_notice");
        yield return Attempt(Pause(), PauseScreens);
        root.CloseOverlays();
        if (Is(FlowState.Paused)) GameRequests.Resume();

        yield return Attempt(OfferCards("level_up", "", () => Battle.I.GiveLevels(1), 0), "level_up");
        yield return Attempt(OfferCards("shrine_gift", "gift", () => Battle.I.gifts.Offer(), 0), "shrine_gift");
        yield return Attempt(OfferCards("altar_pact", "altar", () =>
        {
            var altar = FindAnyObjectByType<FieldPlaces>();
            Require(altar, "The battlefield's place controller is missing.");
            altar.AuditOfferAltar();
        }, -1), "altar_pact");

        ResolveCards();
        Battle.I.DebugFinish(false);
        yield return Attempt(Result("result_defeat", won: false), "result_defeat");
        yield return Attempt(ResultQuit(), "result_quit_dialog");
        yield return ReturnToMap();
        yield return Attempt(DefeatReport(), "confirm_defeat_report");
    }

    IEnumerator HoldHud()
    {
        yield return Until(() => GameState.RunTime >= 15, "Hold HUD after the opening camera", 35);
        yield return Shot("battle_hold");
    }

    IEnumerator DamageNumbers()
    {
        root.damageNumbers.show = true;
        Vector3 TextPoint(float x) => GM.I.cam.ViewportToWorldPoint(new Vector3(x, .57f, 18f)) - 1.8f * Vector3.up;
        GameEvents.DamageNumber?.Invoke(TextPoint(.43f), 72, false);
        GameEvents.DamageNumber?.Invoke(TextPoint(.59f), 183, true);
        yield return new WaitForSecondsRealtime(.18f);
        yield return Shot("battle_damage_numbers");
    }

    IEnumerator RuneNotice()
    {
        RuneBook.GrantFromChest(1, Hero.I.transform.position);
        Transform Notice() => root.canvas.transform.Find("Rune finds/Rune found notice");
        yield return Until(() => Notice(), "rune found notice", 5);
        yield return new WaitForSecondsRealtime(.4f);
        yield return Shot("battle_rune_notice", Notice());
    }

    IEnumerator DefeatReport()
    {
        yield return Until(() => root.map.DefeatClose, "defeat acknowledgement", 5);
        yield return Shot("confirm_defeat_report", root.map.DefeatClose.transform.parent.parent);
        Click(root.map.DefeatClose);
    }

    IEnumerator March()
    {
        yield return MapReady();
        yield return Attack(FindBattle(p => !p.isStronghold && p.battle == "March", "March").id);
        yield return new WaitForSecondsRealtime(1.3f);
        yield return Shot("battle_march");
        RuneBook.GrantFromChest(1, Hero.I.transform.position);
        ResolveCards();
        Battle.I.DebugFinish(true);
        yield return Result("result_victory", won: true);
        var finds = root.result.RuneFinds;
        Require(finds && finds.gameObject.activeInHierarchy, "Victory did not show the rune finds.");
        yield return Shot("result_rune_finds", root.result.transform);
        yield return ReturnToMap();
    }

    IEnumerator Arena()
    {
        yield return MapReady();
        yield return Attack(FindBattle(p => !p.isStronghold && p.battle == "Arena", "Arena").id);
        yield return new WaitForSecondsRealtime(1.3f);
        yield return Shot("battle_arena");
        yield return Attempt(OfferCards("arena_wager", "wager", () => Battle.I.AuditOfferWager(), -1), "arena_wager");
        ResolveCards();
        Battle.I.DebugFinish(false);
        yield return ReturnToMap();
    }

    IEnumerator Lord()
    {
        yield return MapReady();
        yield return Attack(FindBattle(p => !p.isStronghold && p.kind == "Lord", "Lord").id);
        Battle.I.AuditOfferSigil();
        yield return Attempt(SigilShot(), "confirm_sigil");
        if (GameState.SigilChoiceOpen) GameRequests.ResolveSigilChoice(false);
        // The normal Lord victory advances the Knight's fixed gear and grants the tier's rune.
        yield return Attempt(LordReward(), "result_lord_rune");
        yield return ReturnToMap();
    }

    IEnumerator SigilShot()
    {
        yield return Until(() => root.sigilChoice && root.sigilChoice.panel.activeInHierarchy, "Sigil choice panel", 5);
        yield return Shot("confirm_sigil", root.sigilChoice.panel.transform);
    }

    IEnumerator LordReward()
    {
        yield return Until(() => Is(FlowState.Result) && GM.I.LastResult?.won == true, "Lord victory");
        Transform FindReward() => root.canvas.GetComponentsInChildren<RectTransform>()
            .FirstOrDefault(rect => rect.name == "Lord's rune reward");
        yield return Until(() => FindReward(), "Lord rune reward", 5);
        var panel = FindReward();
        yield return new WaitForSecondsRealtime(.45f);
        yield return Shot("result_lord_rune", panel);
        Click(panel.GetComponentsInChildren<Button>().FirstOrDefault(b => b.name == "CONTINUE"));
    }

    static bool Is(FlowState state) => GM.I && !GM.I.LoadingScene && GameState.Flow == state;

    static readonly (string prefix, string state)[] ProvinceTips =
    {
        ("reward/", "conquest_reward_tooltip"),
        ("card-loot/", "conquest_loot_tooltip"),
        ("card-army", "conquest_army_tooltip"),
        ("card-event", "conquest_event_tooltip"),
        ("unlock/", "conquest_unlock_tooltip"),
        ("sigil", "conquest_sigil_tooltip"),
        ("risk/", "conquest_risk_tooltip"),
        ("toggle/", "conquest_battle_domain_tooltip"),
    };

    static string[] MapScreens() => new[]
    {
        "conquest_map", "conquest_key", "conquest_key_tooltip", "conquest_domain_drawer", "conquest_domain_tooltip", "conquest_domain_bonus_tooltip",
        "conquest_province_tooltip", "conquest_risks_on", "conquest_risk_enabled_tooltip", "conquest_runes", "conquest_runes_tooltip",
    }.Concat(ProvinceTips.Select(t => t.state)).Concat(GameState.Provinces.Select(p => "province_" + p.id)).ToArray();

    IEnumerator Map()
    {
        yield return MapReady();
        yield return Until(() => root.map && root.map.conquest, "conquest panels");
        var ui = root.map.conquest;
        if (MapPan.I) MapPan.I.enabled = false;
        ui.ResetView();
        yield return new WaitForSecondsRealtime(.4f);
        yield return Shot("conquest_map");
        yield return Attempt(MapKey(ui), "conquest_key", "conquest_key_tooltip");
        ui.ResetView();
        yield return Attempt(MapDomain(ui), "conquest_domain_drawer", "conquest_domain_tooltip", "conquest_domain_bonus_tooltip");
        ui.ResetView();

        yield return Attempt(MapTip(ui, "tag/", "conquest_province_tooltip"), "conquest_province_tooltip");
        foreach (var province in GameState.Provinces.OrderBy(p => p.id, StringComparer.Ordinal).ToArray())
            yield return Attempt(ProvinceCard(ui, province), "province_" + province.id);
        if (!states.Contains("conquest_reward_tooltip") || !states.Contains("conquest_unlock_tooltip"))
            yield return Attempt(MapRewardFixture(ui), "conquest_reward_tooltip", "conquest_unlock_tooltip");
        foreach (var (_, state) in ProvinceTips)
        {
            string reason = state is "conquest_reward_tooltip" or "conquest_unlock_tooltip" &&
                GameState.Provinces.All(p => p.amountA == 0 && p.amountB == 0)
                ? "the live province cards expose rune loot and have no Domain-point reward rows"
                : "no visible target on a province card";
            Unavailable(state, reason);
        }

        ui.ResetView();
        yield return Attempt(MapRisk(ui), "conquest_risks_on", "conquest_risk_enabled_tooltip");
        ui.ResetView();
        yield return Attempt(MapRunes(ui), "conquest_runes", "conquest_runes_tooltip");
        root.CloseOverlays();
        yield return null;
    }

    IEnumerator MapKey(GMConquestUI ui)
    {
        Click(ui.hits["key"]);
        yield return null;
        yield return Shot("conquest_key");
        yield return Attempt(MapTip(ui, "key/", "conquest_key_tooltip"), "conquest_key_tooltip");
        Click(ui.hits["key"]);
    }

    IEnumerator MapDomain(GMConquestUI ui)
    {
        var domain = BuildData.Domains.FirstOrDefault(d => RuneBook.DomainPoints(d) > 0);
        Click(ui.hits["domain/" + domain]);
        yield return null;
        yield return Shot("conquest_domain_drawer");
        string source = FindTip(ui, "source/") ? "source/" : "runes/" + domain;
        yield return Attempt(MapTip(ui, source, "conquest_domain_tooltip"), "conquest_domain_tooltip");
        yield return Attempt(MapTip(ui, "bonus/", "conquest_domain_bonus_tooltip"), "conquest_domain_bonus_tooltip");
        Click(ui.hits["drawer-close"]);
    }

    IEnumerator ProvinceCard(GMConquestUI ui, ProvinceView province)
    {
        ui.ResetView();
        GameRequests.SelectProvince(province.id);
        if (MapPan.I) MapPan.I.CentreOn(province.mapPosition, .48f);
        ui.Sync();
        yield return new WaitForSecondsRealtime(.25f);
        Require(ui.Selected?.id == province.id, "Province card did not open: " + province.id);
        string state = "province_" + province.id;
        for (int page = 1; ; page++)
        {
            yield return Shot(page == 1 ? state : state + "_page" + page);
            foreach (var (prefix, name) in ProvinceTips)
                if (!states.Contains(name) && FindTip(ui, prefix)) yield return Attempt(MapTip(ui, prefix, name), name);
            if (!ui.hits.TryGetValue("battle/Next", out var next) || !next.IsInteractable()) break;
            string following = state + "_page" + (page + 1);
            if (page >= ui.pageRows.Count)
            {
                Unavailable(following, "province pagination did not end");
                break;
            }
            yield return Attempt(ClickNext(next), following);
            if (unavailable.ContainsKey(following)) break;
        }
    }

    static IEnumerator ClickNext(Button next)
    {
        Click(next);
        yield return null;
    }

    IEnumerator MapRisk(GMConquestUI ui)
    {
        var province = GameState.Provinces.FirstOrDefault(p => p.attackable && p.risks.Count > 0);
        Require(province != null, "no attackable province with risks");
        GameRequests.SelectProvince(province.id);
        ui.Sync();
        yield return null;
        // The risk row can be on a later page at the smaller resolution.
        var risk = FindTip(ui, "risk/");
        for (int page = 1; !risk && page < ui.pageRows.Count; page++)
        {
            if (!ui.hits.TryGetValue("battle/Next", out var next) || !next.IsInteractable()) break;
            Click(next);
            yield return null;
            risk = FindTip(ui, "risk/");
        }
        Require(risk, "no visible risk toggle on " + province.id);
        string key = risk.id;
        Click(risk);
        yield return null;
        yield return Shot("conquest_risks_on");
        yield return Attempt(MapTip(ui, key, "conquest_risk_enabled_tooltip"), "conquest_risk_enabled_tooltip");
        Click(ui.hits["risk-off/" + key.Substring("risk/".Length)]);
    }

    IEnumerator MapRewardFixture(GMConquestUI ui)
    {
        ui.ResetView();
        var province = GameState.Provinces.FirstOrDefault(p => p.attackable && !p.held);
        var bonus = BuildData.Dominions.FirstOrDefault(b => !GMDomainLedger.On(b.domain, b.rank));
        Require(province != null && bonus != null, "no province or locked bonus for the Domain reward fixture");
        GameRequests.SelectProvince(province.id);
        var live = GameState.Provinces;
        var view = ui.Selected;
        Require(view != null, "reward fixture province could not be selected");
        var prior = (view.pointsA, view.amountA);
        try
        {
            // Live conquests pay in runes. Stage the old point-reward view without changing the campaign.
            view.pointsA = bonus.domain;
            view.amountA = bonus.rank - GMMapWords.Points(bonus.domain);
            GameState.Provinces = new List<ProvinceView>(live);
            ui.Sync();
            menusB.Add($"[{width}x{height}] Domain-point reward and unlock tooltips use a staged province view. Live conquests pay in runes.");
            for (int page = 0; page < ui.pageRows.Count; page++)
            {
                foreach (var (prefix, state) in ProvinceTips.Where(t => t.prefix is "reward/" or "unlock/"))
                    if (!states.Contains(state) && FindTip(ui, prefix)) yield return MapTip(ui, prefix, state);
                if (states.Contains("conquest_reward_tooltip") && states.Contains("conquest_unlock_tooltip")) break;
                if (!ui.hits.TryGetValue("battle/Next", out var next) || !next.IsInteractable()) break;
                yield return ClickNext(next);
                ui.Sync();
            }
        }
        finally
        {
            (view.pointsA, view.amountA) = prior;
            GameState.Provinces = live;
            ui.ResetView();
        }
    }

    IEnumerator MapRunes(GMConquestUI ui)
    {
        Click(ui.hits["runes"]);
        yield return Until(() => root.RunesOpen, "map Runes", 5);
        var runes = root.canvas.GetComponentInChildren<GMRunesScreen>();
        Require(runes, "Map Runes overlay is missing.");
        yield return Shot("conquest_runes", runes: runes);
        yield return EmptyRunes(runes);
        yield return RuneTip("conquest_runes_tooltip", runes);
    }

    IEnumerator DressedMapRunes()
    {
        yield return MapReady();
        yield return Until(() => root.map && root.map.conquest, "conquest panels");
        try { yield return MapRunes(root.map.conquest); }
        finally { root.CloseOverlays(); }
    }

    IEnumerator EmptyRunes(GMRunesScreen runes)
    {
        var hilt = RuneBook.Socketed(0);
        var tip = RuneBook.Socketed(1);
        try
        {
            RuneBook.Unsocket(0);
            RuneBook.Unsocket(1);
            Require(RuneBook.Socketed(0) == null && RuneBook.Socketed(1) == null, "Could not empty the audit sword.");
            yield return new WaitForSecondsRealtime(.18f);
            yield return Shot("conquest_runes_empty", runes: runes);
        }
        finally
        {
            if (hilt != null) RuneBook.Socket(hilt, 0);
            if (tip != null) RuneBook.Socket(tip, 1);
        }
    }

    IEnumerator MapTip(GMConquestUI ui, string prefix, string state)
    {
        var hit = FindTip(ui, prefix);
        Require(hit, "no visible " + prefix + " target in this fixture");
        try
        {
            ui.RevealTarget(hit);
            yield return null;
            var tip = ui.ShowTip(hit);
            Require(tip, "the map tooltip did not appear");
            yield return Shot(state, ui.surface);
        }
        finally { ui.RemoveTip(); }
    }

    static GMMapHit FindTip(GMConquestUI ui, string prefix) => ui.hits.Values.FirstOrDefault(b =>
        b && b.isActiveAndEnabled && b.tip != null && b.id.StartsWith(prefix, StringComparison.Ordinal));

    static readonly string[] PauseScreens =
    {
        "pause_skills", "pause_skill_tooltip", "war_belt_skill_tooltip", "pause_stats", "pause_stat_tooltip",
        "pause_domains", "pause_domain_ledger", "pause_runes", "pause_runes_tooltip", "options_pause",
    };

    IEnumerator Pause()
    {
        ResolveCards();
        GameRequests.Pause();
        yield return Until(() => Is(FlowState.Paused), "pause", 5);
        yield return null;
        yield return Attempt(PauseSkills(), "pause_skills", "pause_skill_tooltip");
        yield return Attempt(PauseStats(), "pause_stats", "pause_stat_tooltip");
        yield return Attempt(PauseDomains(), "pause_domains", "pause_domain_ledger");
        yield return Attempt(PauseRunes(), "pause_runes", "pause_runes_tooltip");
        yield return Attempt(PauseOptions(), "options_pause");
        yield return Attempt(PauseQuit(), "confirm_pause_quit");
    }

    void PauseTab(string tab)
    {
        var control = root.pause.GetComponentsInChildren<Button>().FirstOrDefault(b => b.name == tab);
        Require(control, "missing pause tab " + tab);
        Click(control);
    }

    IEnumerator PauseSkills()
    {
        PauseTab("SKILLS");
        yield return Shot("pause_skills", root.pause.transform);
        root.pause.AuditHover(0);
        yield return Shot("pause_skill_tooltip", root.pause.AuditWindow);
    }

    IEnumerator PauseStats()
    {
        PauseTab("STATS");
        yield return Shot("pause_stats", root.pause.transform);
        root.pause.AuditHover(1);
        yield return Shot("pause_stat_tooltip", root.pause.AuditWindow);
    }

    IEnumerator SkillTip(Component target, string state, string missing, float wait = 0)
    {
        Require(target, missing);
        try
        {
            Pointer(target, ExecuteEvents.pointerEnterHandler);
            if (wait > 0) yield return new WaitForSecondsRealtime(wait);
            else yield return null;
            Require(root.skillTip.panel.gameObject.activeInHierarchy, "the tooltip did not appear");
            yield return Shot(state, root.skillTip.panel);
        }
        finally
        {
            Pointer(target, ExecuteEvents.pointerExitHandler);
            if (root.skillTip) root.skillTip.Hide();
        }
    }

    IEnumerator PauseDomains()
    {
        PauseTab("DOMAINS");
        yield return new WaitForSecondsRealtime(GMDomainBanner.CaptureDelay);
        yield return Shot("pause_domains", root.pause.transform);
        root.pause.AuditHover(2);
        yield return new WaitForSecondsRealtime(.28f);
        yield return Shot("pause_domain_ledger", root.pause.AuditWindow);
    }

    IEnumerator PauseRunes()
    {
        PauseTab("RUNES");
        var runes = root.pause.GetComponentInChildren<GMRunesScreen>();
        Require(runes && runes.isActiveAndEnabled, "Pause RUNES did not open.");
        yield return Shot("pause_runes", runes: runes);
        yield return RuneTip("pause_runes_tooltip", runes);
    }

    IEnumerator PauseOptions()
    {
        yield return MenuOverlay(() => root.pause.GetComponentsInChildren<Button>().Single(b => b.name == "OPTIONS"),
            () => root.options.transform, "options_pause");
    }

    IEnumerator PauseQuit() => QuitConfirmation(
        root.pause.GetComponentsInChildren<Button>().Single(b => b.name == "QUIT TO TITLE"),
        () => (RectTransform)root.pause.transform.Find("Pause shade/QUIT TO TITLE dialog shade"), "confirm_pause_quit");

    static void Pointer<T>(Component target, ExecuteEvents.EventFunction<T> handler) where T : IEventSystemHandler =>
        ExecuteEvents.Execute(target.gameObject, new PointerEventData(EventSystem.current), handler);

    IEnumerator RuneTip(string state, GMRunesScreen runes)
    {
        var socket = runes.GetComponentsInChildren<EventTrigger>().Single(t => t.name == "Hilt socket");
        try
        {
            Pointer(socket, ExecuteEvents.pointerEnterHandler);
            yield return null;
            var tip = runes.GetComponentsInChildren<RectTransform>().FirstOrDefault(t => t.name == "Rune tooltip");
            Require(tip, "Rune tooltip did not appear.");
            yield return Shot(state, runes: runes);
        }
        finally { if (socket) Pointer(socket, ExecuteEvents.pointerExitHandler); }
    }

    IEnumerator Regent()
    {
        yield return MapReady();
        yield return Attack(FindBattle(p => p.isStronghold, "Regent").id);
        yield return Until(() => Battle.I.EndingTestTarget, "Pale Regent");
        yield return Attempt(BossBar(), "battle_regent_boss_bar");
        var target = Battle.I.EndingTestTarget;
        var hero = Hero.I;
        var standing = target.position - Vector3.forward * 3.7f;
        standing.y = Horde.GroundY(standing, target.position.y);
        var controller = hero.GetComponent<CharacterController>();
        controller.enabled = false;
        hero.transform.SetPositionAndRotation(standing, Quaternion.LookRotation(Vector3.forward));
        controller.enabled = true;
        GM.I.rig.yaw = 0;
        GM.I.rig.lockTarget = target;
        yield return new WaitForSecondsRealtime(3f);

        var cues = new HashSet<string>();
        try
        {
            EndingCue = cue => cues.Add(cue);
            Require(Battle.I.EndingTestStrike(), "The Regent was not defeated by the ending proof strike.");
            // The Regent may offer banked level-ups before the cinematic takes over.
            yield return Until(() =>
            {
                ResolveCards();
                return RegentEnding.Active || Is(FlowState.Result);
            }, "Regent ending or result");
            if (RegentEnding.Active)
            {
                yield return new WaitForSecondsRealtime(.55f);
                yield return EndingShot("Regent collapses / combat camera holds", "regent_fall", 0);
                yield return Attempt(EndingShot("cinematic begins / HUD closed", "regent_courtyard", 1.1f), "regent_courtyard");
                yield return Attempt(EndingShot("map requested under full cover", "regent_loading_cloud", 0), "regent_loading_cloud");
                yield return Attempt(EndingShot("banner: The Pale Keep has fallen", "regent_keep_fallen", .7f), "regent_keep_fallen");
                yield return Attempt(EndingShot("Court light burns inside the gate", "regent_keep_lightning", .2f), "regent_keep_lightning");
            }
            else
            {
                foreach (string screen in new[] { "regent_fall", "regent_courtyard", "regent_loading_cloud",
                    "regent_keep_fallen", "regent_keep_lightning" })
                    Unavailable(screen, "the Regent result opened without the cinematic");
            }
        }
        finally { EndingCue = null; }
        yield return Attempt(Result("regent_result", won: true), "regent_result");
        yield return Attempt(QuitConfirmation(root.result.quitToTitle, () => root.result.RegentQuitDialog,
            "confirm_regent_quit"), "confirm_regent_quit");
        yield return ReturnToMap();
        yield return new WaitForSecondsRealtime(.5f);
        Require(root.RegentMapNotice && root.RegentMapNotice.gameObject.activeInHierarchy, "The Pale Keep plate is missing.");
        yield return Shot("regent_conquered_map", root.RegentMapNotice);
        if (!menusAOnly) yield return Shot("regent_conquered_map_shared_ui");

        IEnumerator EndingShot(string cue, string state, float wait)
        {
            yield return Until(() => cues.Contains(cue) || !RegentEnding.Active, cue);
            Require(cues.Contains(cue), "the ending did not signal " + cue);
            if (wait > 0) yield return new WaitForSecondsRealtime(wait);
            var canvas = FindObjectsByType<Canvas>().FirstOrDefault(c => c.name == "Ending frame");
            Require(canvas && RegentEnding.Active, "Ending canvas is missing: " + state);
            yield return Shot(state, canvas.transform, allowDark: true);
        }
    }

    IEnumerator BossBar()
    {
        yield return Until(() => root.battle.bossBar.activeInHierarchy, "Regent boss HUD", 5);
        yield return new WaitForSecondsRealtime(1.3f);
        yield return Shot("battle_regent_boss_bar");
    }

    void Record(string line)
    {
        string entry = $"[{width}x{height}] {line}";
        if (!menusAOnly) File.AppendAllText(Path.Combine(output, ReportFile), entry + Environment.NewLine);
        Debug.Log("[UI audit] " + entry);
    }
    static IEnumerator Until(Func<bool> ready, string state, float seconds = 75)
    {
        double deadline = Time.realtimeSinceStartupAsDouble + seconds;
        while (!ready())
        {
            if (Time.realtimeSinceStartupAsDouble > deadline)
                throw new TimeoutException($"{state} (flow {GameState.Flow}, scene {SceneManager.GetActiveScene().name})");
            yield return null;
        }
    }
    static void Require(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException(detail);
    }
    static bool CanClick(Button button) => button && button.isActiveAndEnabled && button.IsInteractable();
    static void Click(Button button)
    {
        Require(CanClick(button), "Unavailable button: " + (button ? button.name : "(missing)"));
        button.onClick.Invoke();
    }

    IEnumerator MarchInput(bool keep)
    {
        var map = GM.I.MarchMapView;
        string prefix = keep ? "march_keep_" : "march_";
        Vector2 wheelAt = new(width * .32f, height * .5f);
        int step = MarchRun.Stage + 2;
        var range = map.AuditZoomRange;
        Record($"march_input step {step}, zoom {range.x:F4} to {range.y:F4}");
        int moved = 0;
        map.AuditInputActive = true;
        try
        {
            map.SetAuditView();
            float homeGateDistance = map.AuditHomeGateDistance();
            // Start five input notches above the floor so the first capture reaches the overview.
            map.SetAuditView(wide: true);
            yield return Wheel(1);
            float startZoom = map.AuditZoom;
            moved = 0;
            yield return Wheel(-1);
            float outZoom = map.AuditZoom;
            float drop = 1 - outZoom / startZoom;
            yield return Proof("zoom_out", moved == 5 && drop >= .35f,
                $"Five wheel notches out moved {moved}/5 times, {startZoom:F4} to {outZoom:F4} ({drop:P1} lower).",
                homeGateDistance);

            moved = 0;
            yield return Wheel(1);
            float inZoom = map.AuditZoom;
            yield return Proof("zoom_in", moved == 5 && Mathf.Abs(inZoom - startZoom) < .001f,
                $"Five wheel notches in moved {moved}/5 times, {outZoom:F4} to {inZoom:F4}.");

            Vector2 dragStart = new(width * .5f, height * .5f);
            Vector2 dragPixels = new(-600, 300);
            Vector2 before = map.AuditCentre;
            Vector2 requested = map.PanDelta(dragPixels);
            Vector2 target = before + requested;
            Vector2 clamped = map.ClampCentre(target);
            bool hitEdge = (clamped - target).sqrMagnitude > .01f;
            bool started = map.BeginPan(dragStart);
            map.DragPan(dragStart + dragPixels);
            map.EndPan();
            float fraction = Travel(map.AuditCentre - before);
            bool reachedClamp = hitEdge && Travel(clamped - before) < .25f && (map.AuditCentre - clamped).sqrMagnitude < .01f;
            yield return Proof("panned", started && (fraction >= .25f || reachedClamp),
                $"Drag left 600 px and up 300 px moved centre by {fraction:P1} of the request" +
                (hitEdge ? $" (clamp edge at {clamped:F2})." : "."));

            float Travel(Vector2 delta) => Vector2.Dot(delta, requested) / requested.sqrMagnitude;
        }
        finally
        {
            map.AuditInputActive = false;
            map.SetAuditView();
        }

        IEnumerator Wheel(int notch)
        {
            for (int i = 0; i < 5; i++)
            {
                float before = map.AuditZoom;
                map.ScrollView(wheelAt, notch);
                yield return Until(() => !map.Zooming, "march_input wheel settles", 3);
                if ((map.AuditZoom - before) * notch > .0001f) moved++;
            }
        }

        IEnumerator Proof(string phase, bool passed, string detail, float? homeGateDistance = null)
        {
            string state = prefix + phase;
            yield return Shot(state, map.Page, marchInput: report =>
            {
                int failures = 0;
                var crop = map.AuditCropScale();
                float ratio = map.AuditNodeAspect();
                float sealDistance = map.AuditCardSealDistance(out int fullCards);
                Check(passed, detail);
                Check(crop.x > 0 && Mathf.Abs(crop.x - crop.y) <= .0001f,
                    $"Camera crop m00={crop.x:F4}, m11={crop.y:F4}.");
                Check(map.AuditHideCoversFrame(), "The hide and its feathered sides cover all four framebuffer edges.");
                Check(map.AuditCardsFit(), "Open cards fit clear of the fixed plates.");
                Check(ratio >= .95f && ratio <= 1.05f, $"Visible node rim rendered width/height={ratio:F3}.");
                Check(sealDistance <= 8, $"{fullCards} visible full cards, maximum seal offset {sealDistance:F1} px (limit 8 px).");
                if (homeGateDistance is float distance)
                    Check(distance <= 80, $"Keep node is {distance:F1} px from the projected gate at home zoom (limit 80 px).");
                return failures;

                void Check(bool ok, string message)
                {
                    if (!ok) failures++;
                    string line = $"march_input step {step} {state} {(ok ? "PASS" : "FAIL")} {message}";
                    report.Add($"[{width}x{height}] {line}");
                    Debug.Log($"[UI audit] [{width}x{height}] {line}");
                }
            });
        }
    }

    IEnumerator Shot(string state, Transform scope = null, GMRunesScreen runes = null, bool allowDark = false,
        Func<ICollection<string>, int> marchInput = null)
    {
        if (menusAOnly && !MenusA.Contains(state)) yield break;
        yield return Attempt(Capture(state, scope, runes, allowDark, marchInput), state);
    }

    IEnumerator Capture(string state, Transform scope, GMRunesScreen runes, bool allowDark, Func<ICollection<string>, int> marchInput)
    {
        Require(!states.Contains(state), "Duplicate capture: " + state);
        yield return endOfFrame;
        Require(ReferenceEquals(scope, null) || (scope && scope.gameObject.activeInHierarchy), "Inactive capture scope: " + state);
        Require(ReferenceEquals(runes, null) || (runes && runes.isActiveAndEnabled), "Inactive Runes capture: " + state);
        var frame = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            Require(frame && frame.width == width && frame.height == height, "Wrong framebuffer size: " + state);
            bool lit = false;
            for (int x = 1; x <= 5 && !lit; x++)
                for (int y = 1; y <= 4 && !lit; y++)
                    lit = frame.GetPixel(frame.width * x / 6, frame.height * y / 5).maxColorComponent > .05f;
            Require(lit || allowDark, "Empty frame: " + state);
            var audit = new List<string>();
            int violations = 0;
            if (runes) violations = runes.AuditLayout(width, height, state, audit);
            else if (root.pause.RoadOpen || scope && (scope == root.pause.transform || scope == root.pause.AuditWindow))
                violations = root.pause.Audit(width, height, state, audit);
            else violations = UILayoutAudit.Run(scope ? scope : root.canvas.transform, state, width, height, audit);
            if (marchInput != null) violations += marchInput(audit);
            var marchMap = GM.I.MarchMapView;
            if (marchMap && scope == marchMap.Page && marchMap.AuditHasRoad)
            {
                string check;
                bool passed;
                if (state == "march_lines_drawing")
                {
                    int drawing = marchMap.AuditDrawingRoads;
                    passed = MarchRun.Stage == 0 && drawing == 2;
                    check = $"Step {MarchRun.Stage + 2}, {drawing}/2 dotted roads drawing.";
                }
                else
                {
                    float distance = marchMap.AuditDottedRoadEndpoints(out int endpoints);
                    passed = distance <= 12 && (state != "march_road" || endpoints >= 4);
                    check = $"{endpoints} dotted road endpoints, maximum distance to a node centre {distance:F1} px (limit 12 px).";
                }
                string line = $"[{width}x{height} {state}] {(passed ? "PASS" : "FAIL")} {check}";
                audit.Add(line);
                Debug.Log($"[UI audit] {line}");
                if (!passed) violations++;
            }
            bool marchHome = state is "march_road" or "march_continue_road" or "march_lord_fork" or
                "march_keep" or "march_mid_fork" or "march_step8_lord";
            if (marchHome || state is "march_far_zoom" or "march_opening_glide")
            {
                var map = GM.I.MarchMapView;
                bool fits = map.AuditCardsFit();
                audit.Add($"[{width}x{height} {state}] {(fits ? "PASS" : "FAIL")} All open cards fit clear of the fixed plates.");
                if (!fits) violations++;
                float distance = map.AuditCardSealDistance(out int fullCards);
                bool sealedCards = distance <= 8;
                audit.Add($"[{width}x{height} {state}] {(sealedCards ? "PASS" : "FAIL")} {fullCards} visible full cards, maximum seal offset {distance:F1} px (limit 8 px).");
                if (!sealedCards) violations++;
                if (marchHome)
                {
                    bool choicesShown = fullCards == map.AuditChoiceCount;
                    audit.Add($"[{width}x{height} {state}] {(choicesShown ? "PASS" : "FAIL")} Home shows {fullCards}/{map.AuditChoiceCount} full cards.");
                    if (!choicesShown) violations++;
                }
            }
            if (state is "march_opening_glide" or "march_road" or "march_continue_road" or "march_lord_fork" or
                "march_keep" or "march_far_zoom" or "march_result" or "march_victory" or "march_mid_fork" or "march_step8_lord")
            {
                bool covered = GM.I.MarchMapView.AuditHideCoversFrame();
                audit.Add($"[{width}x{height} {state}] {(covered ? "PASS" : "FAIL")} The hide covers all four edges of the framebuffer.");
                if (!covered) violations++;
            }
            if (state is "march_keep" or "march_victory")
            {
                bool fitted = GM.I.MarchMapView.AuditKeepFraming();
                audit.Add($"[{width}x{height} {state}] {(fitted ? "PASS" : "FAIL")} Keep and step 8 fit the frame.");
                if (!fitted) violations++;
            }
            if (state == "battle_auto_aim_on")
            {
                var label = root.battle.autoAimLabel;
                label.ForceMeshUpdate();
                if (label.text != "AUTO-AIM ON" || label.textInfo.lineCount != 1)
                {
                    audit.Insert(audit.Count - 1, $"[{width}x{height}] {state}: AUTO-AIM ON did not render on one line");
                    violations++;
                }
            }
            if (state is "level_up" or "level_up_tiers" or "shrine_gift" or "altar_pact" or "arena_wager")
                violations += AuditPickerGeometry(state, audit);
            int layering = AuditModalLayers(state, scope, audit);
            modalViolations += layering;
            violations += layering;
            string loadingText = state switch
            {
                "loading_battle_transition" => "LOADING",
                "hero_preview_loading" => "Loading preview",
                "regent_loading_cloud" => "LOADING THE CONQUEST MAP",
                _ => null
            };
            if (loadingText != null) violations += UILayoutAudit.RunLoadingCenter(scope, loadingText, state, width, height, audit);
            string file = $"{state}_{width}x{height}.png";
            string directory = menusAOnly ? Path.GetDirectoryName(MenusAReport) : output;
            File.WriteAllBytes(Path.Combine(directory, file), frame.EncodeToPNG());
            Transform dressingScope = state switch
            {
                "title" or "title_continue" or "title_continue_battle" => root.title.transform,
                "confirm_title_quit" => root.title.QuitDialog,
                "hero_creation" or "hero_preview_loading" or "hero_name_empty" => root.createHero.transform,
                "conquest_runes" or "conquest_runes_empty" => runes ? runes.transform : null,
                "march_runes" or "march_runes_empty" or "march_runes_filled" or "march_stats" or
                "march_domains_zero" or "march_domains_partial" or "march_domains_full" or
                "pause_domains" or "pause_domain_ledger" => root.pause.AuditWindow,
                _ => null
            };
            if (dressingScope)
                yield return GMMenuDressingAudit.Capture(dressingScope, frame, state, audit, failed => violations += failed);
            if (!menusAOnly)
            {
                File.AppendAllLines(Path.Combine(output, ReportFile), audit);
                if (MenusBState(state))
                {
                    menusBCaptures++;
                    menusBViolations += violations;
                    menusB.AddRange(audit);
                }
            }
            if (MenusA.Contains(state))
            {
                menusAViolations += violations;
                File.AppendAllLines(MenusAReport, audit);
            }
            states.Add(state);
            pictures++;
            if (violations > 0)
            {
                foreach (string failure in audit.Where(line => line.Contains("] FAIL ")))
                    Debug.Log($"[UI audit] {file}: {failure}");
                Debug.Log($"[UI audit] {file}: {violations} violations.");
            }
            else Debug.Log($"[UI audit] {file}: {audit.Last()}");
        }
        finally { if (frame) Destroy(frame); }
    }

    int AuditPickerGeometry(string state, ICollection<string> report)
    {
        var window = root.levelUp.PickerWindow;
        var cards = root.levelUp.cards.Where(card => card && card.gameObject.activeInHierarchy).ToArray();
        var camera = root.canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.canvas.worldCamera;
        float scale = Mathf.Min(width / 1920f, height / 1080f);
        var corners = new Vector3[4];
        bool Matches(RectTransform rect, Vector2 size)
        {
            rect.GetWorldCorners(corners);
            var extent = RectTransformUtility.WorldToScreenPoint(camera, corners[2]) -
                RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            return (extent - size * scale).sqrMagnitude <= 1;
        }

        bool correct = window && Matches(window, new Vector2(1400, 720)) && cards.Length == GM.I.CurrentCards.Count &&
            cards.All(card => Matches((RectTransform)card.transform, new Vector2(GMCard.FaceWidth, GMCard.FaceHeight)));
        report.Add($"[{width}x{height} {state}] {(correct ? "PASS" : "FAIL")} 1400 ? 720 window, {cards.Length} equal 400 ? 540 cards.");
        return correct ? 0 : 1;
    }

    int AuditModalLayers(string state, Transform scope, ICollection<string> report)
    {
        var hud = new[]
        {
            root.battle?.transform, root.damageNumbers?.transform, root.banner?.transform, root.pickupNotice?.transform,
            root.canvas.GetComponentInChildren<GMRankMarkers>()?.transform,
            root.skillTip && root.skillTip.FromBattleHud ? root.skillTip.transform : null,
        };
        var modals = new[]
        {
            root.dim?.transform, root.levelUp?.transform, root.pause?.transform, root.result?.transform,
            root.options?.transform, root.credits?.transform, root.spoils?.transform, root.sigilChoice?.panel?.transform,
            root.RunesOpen ? root.canvas.GetComponentInChildren<GMRunesScreen>()?.transform : null,
            GMDomainLedger.Current?.transform, root.LoadingMenu,
            state.StartsWith("confirm_", StringComparison.Ordinal) || state.StartsWith("regent_", StringComparison.Ordinal)
                ? scope : null,
        };
        return UILayoutAudit.RunModalLayers(hud, modals, state, width, height, report);
    }

    IEnumerator Attack(string id, bool loadingShot = false, bool autoplay = true)
    {
        var campaign = GM.I.campaign;
        var target = campaign.Find(id);
        Require(target != null && !target.held && !campaign.regionTaken, "cannot attack " + id);
        if (!campaign.Attackable(target)) OpenRoute(campaign, target);
        Require(campaign.Attackable(target), "no connected frontier to " + id);
        GameRequests.SelectProvince(id);
        GameRequests.AttackProvince(id);
        if (loadingShot)
        {
            if (GM.I.LoadingScene && root.LoadingMenu)
                yield return Shot("loading_battle_transition", root.LoadingMenu, allowDark: true);
            else Unavailable("loading_battle_transition", "the load did not expose a frame");
        }
        Require(GM.I.LoadingScene || GameState.Flow == FlowState.Battle, "attack did not start: " + id);
        yield return Until(() => Is(FlowState.Battle) && Battle.I && Hero.I, "battle " + id);
        Hero.I.autopilot = autoplay;
        Hero.I.intent.Clear();
    }

    static void OpenRoute(Campaign campaign, Campaign.Province target)
    {
        // Walk from the target to a held neighbor using the same direction as Attackable.
        // Claim the route in reverse order so each new conquest borders the existing frontier.
        var frontier = new Queue<Campaign.Province>();
        var towardTarget = new Dictionary<Campaign.Province, Campaign.Province> { [target] = null };
        frontier.Enqueue(target);
        while (frontier.Count > 0)
        {
            var province = frontier.Dequeue();
            if (province.held)
            {
                for (var next = towardTarget[province]; next != target; next = towardTarget[next])
                    TakeProvince(campaign, next);
                PublishFrontier(campaign);
                return;
            }
            foreach (var id in province.neighbours.OrderBy(n => n, StringComparer.Ordinal))
            {
                var neighbor = campaign.Find(id);
                if (neighbor != null && !neighbor.stronghold && towardTarget.TryAdd(neighbor, province))
                    frontier.Enqueue(neighbor);
            }
        }
    }

    static ProvinceView FindBattle(Func<ProvinceView, bool> predicate, string kind, string preferred = null)
    {
        var battle = GameState.Provinces.Where(p => !p.held && predicate(p)).OrderByDescending(p => p.attackable)
            .ThenByDescending(p => p.id == preferred).ThenBy(p => p.depth).ThenBy(p => p.id, StringComparer.Ordinal)
            .FirstOrDefault();
        Require(battle != null, "no unheld " + kind + " province");
        return battle;
    }

    IEnumerator MapReady()
    {
        yield return Until(() => GM.I && !GM.I.LoadingScene && !RegentEnding.Active, "ready to return to conquest");
        root.CloseOverlays();
        ResolveCards();
        if (GameState.SigilChoiceOpen) GameRequests.ResolveSigilChoice?.Invoke(false);
        if (Is(FlowState.Paused)) GameRequests.Resume();
        if (Is(FlowState.Battle) && Battle.I)
        {
            Battle.I.DebugFinish(false);
            yield return Until(() => Is(FlowState.Result), "finish previous battle");
        }
        if (Is(FlowState.Result)) yield return ReturnToMap();
        if (Is(FlowState.Title) && GameState.HasSave) GameRequests.ContinueGame();
        yield return Until(() => Is(FlowState.ConquestMap), "conquest map");
        if (root.map && CanClick(root.map.DefeatClose)) Click(root.map.DefeatClose);
        else if (!string.IsNullOrEmpty(GM.I.campaign.pendingDefeat)) GM.I.CloseDefeat();
    }

    static void ResolveCards()
    {
        while (GameState.Flow == FlowState.LevelUp && GM.I.CurrentCards?.Count > 0)
        {
            int pick = GameState.ChoiceKind is "altar" or "wager" ? GM.I.CurrentCards.Count - 1 : 0;
            GameRequests.ChooseCard(pick);
        }
    }

    IEnumerator OfferCards(string state, string choice, Action offer, int pick)
    {
        ResolveCards();
        Require(Is(FlowState.Battle), "battle is unavailable for " + state);
        offer();
        yield return Until(() => GameState.Flow == FlowState.LevelUp && GM.I.CurrentCards?.Count > 0 &&
            (GameState.ChoiceKind ?? "") == choice, "picker " + state, 5);
        var picker = root.levelUp;
        int choiceIndex = pick < 0 ? GM.I.CurrentCards.Count - 1 : pick;
        if (state == "level_up" && !menusAOnly)
        {
            Require(picker.cards.Take(GM.I.CurrentCards.Count).All(card => card.button.IsInteractable()),
                "card input is unavailable during the deal");
            picker.Evaluate(.20f);
            yield return Shot("level_up_mid_deal", picker.transform);
        }

        yield return new WaitForSecondsRealtime(.65f);
        yield return Shot(state, picker.transform);
        var common = state == "level_up" && !menusAOnly
            ? GM.I.CurrentCards.FirstOrDefault(card => card.rarity == 0) : null;
        GameRequests.ChooseCard(choiceIndex);
        yield return Until(() => Is(FlowState.Battle), "close " + state, 5);
        if (state == "level_up" && !menusAOnly)
            yield return Attempt(TierChoiceProof(common), "level_up_tiers", "level_up_hover", "level_up_burst", "level_up_fly");
    }

    IEnumerator TierChoiceProof(CardView common)
    {
        var build = GM.I.campaign.build;
        var socket = root.battle.slots.Where(slot => slot && slot.gameObject.activeInHierarchy &&
            slot.Current != null && SkillTracks.Get(build.Owned(slot.Current.id)) != null)
            .OrderBy(slot => build.Owned(slot.Current.id).def.noDomain).FirstOrDefault();
        Require(socket, "the War Belt has no visible skill socket for the Legendary mastery");
        var skill = build.Owned(socket.Current.id);
        var mastery = SkillTracks.Get(skill);
        var passive = SkillTracks.Passives.First(p => p.id == "secondwind");
        var (label, _) = SkillTracks.PassiveRow(passive.id, 0);
        var (_, next) = SkillTracks.PassiveRow(passive.id, 1);

        // Stage fixed tiers with live skill art and copy. The callback keeps this preview out of the audit build's progression.
        var tiers = new List<CardView>
        {
            common ?? new CardView { kind = CardKind.Boon, title = "Field Dressing", subtitle = "A breather",
                effect = "Heal 35% of your life and fill half a flask charge.", icon = Library.Icon("vampiric"), noDomain = true },
            new CardView { kind = CardKind.Passive, rarity = passive.rarity, title = passive.name, subtitle = passive.sub,
                noDomain = true, icon = Library.Icon(SkillTracks.PassiveIcon(passive.id)),
                stats = new List<StatRow> { new StatRow { label = label, next = next } } },
            new CardView { kind = CardKind.Mastery, rarity = 2, skillId = skill.def.id, title = skill.def.name,
                subtitle = mastery.mastery, effect = mastery.masteryLine, icon = socket.Current.icon,
                domain = skill.def.domain, form = skill.def.form, noDomain = skill.def.noDomain }
        };
        var picker = root.levelUp;
        int picked = -1;
        GM.I.OfferChoice(tiers, index => picked = index);
        try
        {
            yield return Until(() => Is(FlowState.LevelUp) && GM.I.CurrentCards == tiers, "tier picker", 5);
            yield return new WaitForSecondsRealtime(.65f);
            Require(picker.cards.Take(tiers.Count).Select(card => card.Rarity).SequenceEqual(new[] { 0, 1, 2 }),
                "the picker did not render all three rarities");
            yield return Shot("level_up_tiers", picker.transform);
            yield return Attempt(SkillTip(socket, "war_belt_skill_tooltip", "the War Belt has no visible occupied socket"),
                "war_belt_skill_tooltip");
            const int legendary = 2;
            var card = picker.cards[legendary];
            Pointer(card, ExecuteEvents.pointerEnterHandler);
            yield return new WaitForSecondsRealtime(.13f);
            yield return Shot("level_up_hover", picker.transform);
            Pointer(card, ExecuteEvents.pointerExitHandler);
            Click(card.button);
            try
            {
                var target = (RectTransform)socket.transform;
                Require(picker.ShowChoiceAuditFrame(.075f), "the choice flash, frame flare or unchosen card exits did not activate");
                yield return Shot("level_up_burst", picker.transform);
                Require(picker.ShowChoiceAuditFrame(.45f, target), "the chosen icon did not end on its own War Belt socket");
                Require(picker.ShowChoiceAuditFrame(.35f, target), "the icon and streak did not fly with the picker hidden");
                yield return Shot("level_up_fly", picker.transform);
            }
            finally { picker.ResumeChoiceAfterAudit(); }
            yield return Until(() => Is(FlowState.Battle), "close tier picker", 5);
            Require(picked == legendary && socket.transform.Find(GMPickBeltPulse.GlintName),
                "the Legendary choice did not complete with a glint on its socket");
        }
        finally
        {
            if (Is(FlowState.LevelUp) && GM.I.CurrentCards == tiers) GameRequests.ChooseCard(0);
        }
    }

    IEnumerator Result(string state, bool won)
    {
        yield return Until(() => Is(FlowState.Result) && GM.I.LastResult?.won == won, state);
        yield return new WaitForSecondsRealtime(1.6f);
        root.result.Evaluate(4f);
        yield return Shot(state, root.result.transform);
    }

    IEnumerator ResultQuit()
    {
        Click(root.result.quitToTitle);
        yield return null;
        var dialog = root.result.GetComponentsInChildren<Button>().Single(b => b.name == "KEEP PLAYING");
        yield return Shot("result_quit_dialog", dialog.transform.parent);
        Click(dialog);
    }

    static bool MenusBState(string state) => state.StartsWith("march_", StringComparison.Ordinal) || state.StartsWith("province_", StringComparison.Ordinal) ||
        (state.StartsWith("conquest_", StringComparison.Ordinal) && !state.StartsWith("conquest_runes", StringComparison.Ordinal)) ||
        state.StartsWith("result_", StringComparison.Ordinal) || PickerProofs.Contains(state) ||
        state is "battle_opening_notice" or "battle_hold" or "battle_march" or "battle_arena" or
            "battle_damage_numbers" or "battle_rune_notice" or "battle_regent_boss_bar" or "war_belt_skill_tooltip" or
            "confirm_defeat_report" or
            "regent_result" or "regent_conquered_map";

    IEnumerator ReturnToMap()
    {
        yield return Until(() => Is(FlowState.Result), "result before return to map");
        if (root.result && CanClick(root.result.returnToMap)) Click(root.result.returnToMap);
        else GameRequests.ReturnToMap();
        yield return Until(() => Is(FlowState.ConquestMap), "return to conquest");
        yield return null;
    }

    IEnumerator ReturnToTitle()
    {
        yield return Until(() => !GM.I.LoadingScene && !RegentEnding.Active, "ready to return to title");
        GameRequests.QuitToTitle();
        yield return Until(() => Is(FlowState.Title), "return to title");
    }
}
#endif
