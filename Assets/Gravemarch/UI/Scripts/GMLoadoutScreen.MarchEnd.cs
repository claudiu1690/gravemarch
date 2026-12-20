#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using UnityEngine;
using UnityEngine.EventSystems;

/// C5 check: -marchendshot <dir inside the project> -savedir <dir inside the project> [-deedsmock]. From the title it plays
/// the real flow into a finished march held in the -savedir test save: NEW GAME → step 1 → Knight-Marshal → step 2 →
/// MARCH (CONTINUE when the test save already holds his march) → the first territory → battle 1, ended at once as a loss
/// (Battle.DebugFinish) → the march-end screen. Then: a shot of the three buttons (March again · Change Loadout · Main
/// menu), Change Loadout → step 2 (shot), BACK → the march end (shot), Change Loadout again → Rimebound chosen (shot; it
/// needs Rimebound open: -deedsmock) → MARCH → the march route → the first territory → battle 1 (shot). Each step writes a
/// "[MarchEndShot]" log line; marchend_<nn>_<screen>.png and marchend_shot.txt go to the folder; quits 0 when every step
/// was reached and the text audits are clean, 2 otherwise. Saves go to -savedir only, never LocalLow.
internal sealed class GMMarchEndShot : MonoBehaviour
{
    static readonly System.Text.RegularExpressions.Regex Forbidden = new(
        @"\b(?:forks?|pays?|lines?|setups?|at rank|empty socket|first battle|no domain)\b|→|…",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (!Environment.GetCommandLineArgs().Any(a => string.Equals(a, "-marchendshot", StringComparison.OrdinalIgnoreCase))) return;
        string dir = GMMapUi.Argument("-marchendshot"), save = GMMapUi.Argument("-savedir");
        if (!GMMapShots.Isolated(save) || !GMMapShots.Isolated(dir))
        {
            Debug.LogError("[MarchEndShot] Supply -marchendshot and -savedir folders inside the project (never the player's own saves).");
            Application.Quit(2);
            return;
        }
        var host = new GameObject("March end shot");
        DontDestroyOnLoad(host);
        var shot = host.AddComponent<GMMarchEndShot>();
        GMHeroStep.IgnoreMouse = true;
        GMLoadoutScreen.IgnoreMouse = true;
        shot.output = System.IO.Directory.CreateDirectory(dir).FullName;
    }

    readonly List<string> report = new();
    readonly WaitForEndOfFrame end = new();
    string output;
    int shots, violations;
    float deadline;
    bool finished;

    void Awake()
    {
        Application.runInBackground = true;
        deadline = Time.realtimeSinceStartup + 480;
        Application.logMessageReceived += OnLog;
    }

    void OnDestroy() => Application.logMessageReceived -= OnLog;

    void OnLog(string line, string stack, LogType type)
    {
        if (type is not (LogType.Exception or LogType.Assert)) return;
        report.Add(line + "\n" + stack);
        Finish(false);
    }

    void Update()
    {
        if (!finished && Time.realtimeSinceStartup > deadline)
        {
            Step("FAIL timed out in " + GameState.Flow);
            Finish(false);
        }
    }

    void Step(string line)
    {
        report.Add(line);
        Debug.Log("[MarchEndShot] " + line);
    }

    IEnumerator Shot(string name)
    {
        yield return end;
        var frame = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            if (frame) System.IO.File.WriteAllBytes(System.IO.Path.Combine(output, $"marchend_{++shots:00}_{name}.png"), frame.EncodeToPNG());
        }
        finally { if (frame) Destroy(frame); }
    }

    static IEnumerator Until(Func<bool> done, float seconds)
    {
        float giveUp = Time.realtimeSinceStartup + seconds;
        while (!done() && Time.realtimeSinceStartup < giveUp) yield return null;
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (!root) return null;
        if (root.name == name) return root;
        foreach (Transform child in root)
            if (FindDeep(child, name) is Transform found) return found;
        return null;
    }

    static GMMenuButton EndButton(string caption)
    {
        var page = GM.I ? GM.I.MarchPage : null;
        return page ? page.GetComponentsInChildren<GMMenuButton>(true).FirstOrDefault(b => b.name == caption) : null;
    }

    bool Fail(string line)
    {
        Step("FAIL " + line);
        Finish(false);
        return false;
    }

    IEnumerator OpenStep2(string label)
    {
        var change = EndButton("Change Loadout");
        if (!change) { Fail("no Change Loadout button on the march end."); yield break; }
        change.onClick.Invoke();
        yield return Until(() => GMLoadoutScreen.Current && GMLoadoutScreen.Current.Ready, 30);
        var screen = GMLoadoutScreen.Current;
        if (!screen || !screen.Ready) { Fail("Change Loadout did not open step 2."); yield break; }
        yield return new WaitForSecondsRealtime(.5f);
        Step($"{label}: step 2 for {screen.Hero}, mode {screen.CurrentMode}, chosen {screen.Selected?.Id}, tier {screen.Tier}, " +
            $"look \"{screen.ShownLookName}\", flow {GameState.Flow}");
        yield return end;
        violations += GMTextAudit.Check(screen.ScreenRoot, label, report, Forbidden);
    }

    IEnumerator Start()
    {
        Step($"March end (C5) capture. Mock Deeds: {DeedsStore.Mock}, {DeedsStore.DoneCount} of {DeedsCatalogue.Count} done.");
        yield return Until(() => GM.I && !GM.I.LoadingScene && GameState.Flow == FlowState.Title && GMUIRoot.Instance, 120);
        if (GameState.Flow != FlowState.Title) { Fail("the title never came up."); yield break; }
        yield return new WaitForSecondsRealtime(.8f);

        // A march for the Knight-Marshal, ended at battle 1: the finished march is the -savedir test save's.
        GameRequests.StartNewGame?.Invoke();
        yield return Until(() => GMHeroStep.Current && GMHeroStep.Current.Ready && GMHeroStep.Current.Shown, 120);
        var step = GMHeroStep.Current;
        if (!step || !step.Ready) { Fail("step 1 never opened."); yield break; }
        step.PressHero(0);
        yield return Until(() => GMLoadoutScreen.Current && GMLoadoutScreen.Current.Ready, 30);
        var loadout = GMLoadoutScreen.Current;
        if (!loadout) { Fail("step 2 did not open for the Knight-Marshal."); yield break; }
        Step($"step 2 from the hall: mode {loadout.CurrentMode}, chosen {loadout.Selected?.Id}");
        loadout.PressMain();
        yield return Until(() => GameState.Flow == FlowState.MarchRoute && GM.I && !GM.I.LoadingScene && GM.I.MarchMapView, 120);
        if (GameState.Flow != FlowState.MarchRoute) { Fail("the march route never came up (flow " + GameState.Flow + ")."); yield break; }
        yield return new WaitForSecondsRealtime(1f);
        GM.I.MarchMapView.PickNumber(0);
        yield return Until(() => GameState.Flow == FlowState.Battle && !GM.I.LoadingScene && Battle.I, 120);
        if (GameState.Flow != FlowState.Battle || !Battle.I) { Fail("battle 1 never loaded (flow " + GameState.Flow + ")."); yield break; }
        yield return new WaitForSecondsRealtime(1.5f);
        Battle.I.DebugFinish(false);
        Step("battle 1 ended as a loss (the march is over)");
        yield return Until(() => GameState.Flow == FlowState.MarchResult && GM.I.MarchPage && !GM.I.LoadingScene, 120);
        if (GameState.Flow != FlowState.MarchResult) { Fail("the march end never came up (flow " + GameState.Flow + ")."); yield break; }
        yield return new WaitForSecondsRealtime(1.2f);

        // The march end: three buttons, their captions on one row at 24 px or more.
        var buttons = new[] { "March again", "Change Loadout", "Main menu" }.Select(EndButton).ToArray();
        if (buttons.Any(b => !b)) { Fail("the march end lacks one of March again / Change Loadout / Main menu."); yield break; }
        foreach (var button in buttons)
        {
            var caption = button.Caption;
            float w = ((RectTransform)button.transform).rect.width;
            float textW = caption ? caption.GetPreferredValues(caption.text, 9999, 9999).x : 0;
            float room = caption ? caption.rectTransform.rect.width : 0;
            bool fits = caption && caption.fontSize >= 24 && textW <= room + .5f;
            if (!fits) violations++;
            Step($"button \"{button.name}\": plate {w:0} px, caption {(caption ? caption.fontSize : 0):0} px, text {textW:0} of {room:0} px" +
                (fits ? "" : " FAIL"));
        }
        Step($"\"New\" on Change Loadout: {(FindDeep(EndButton("Change Loadout").transform, "New Loadout") ? "yes" : "no")}; " +
            $"selected {(EventSystem.current && EventSystem.current.currentSelectedGameObject ? EventSystem.current.currentSelectedGameObject.name : "none")}");
        if (FindDeep(GM.I.MarchPage, "March result") is RectTransform panel)
            violations += GMTextAudit.Check(panel, "march end", report, Forbidden);
        yield return Shot("end");

        // Change Loadout → step 2 over the march map.
        yield return OpenStep2("change loadout");
        if (finished) yield break;
        yield return Shot("step2");

        // BACK → the march end again.
        GMLoadoutScreen.Current.Close();
        yield return Until(() => !GMLoadoutScreen.Current, 10);
        yield return new WaitForSecondsRealtime(.5f);
        if (GMLoadoutScreen.Current || GameState.Flow != FlowState.MarchResult) { Fail("BACK did not return to the march end."); yield break; }
        Step($"BACK -> march end, flow {GameState.Flow}, selected " +
            $"{(EventSystem.current && EventSystem.current.currentSelectedGameObject ? EventSystem.current.currentSelectedGameObject.name : "none")}");
        yield return Shot("end_again");

        // Change Loadout → Rimebound → MARCH → the route → battle 1.
        yield return OpenStep2("change loadout again");
        if (finished) yield break;
        var screen = GMLoadoutScreen.Current;
        var all = Setups.For(DeedsCatalogue.Knight).ToList();
        var rime = all.FirstOrDefault(s => string.Equals(s.Name, "Rimebound", StringComparison.OrdinalIgnoreCase)) ??
            all.FirstOrDefault(s => s.HasDomain && s.Domain == Domain.Frost);
        if (rime == null || !screen.ChooseLoadout(rime.Id))
        {
            Fail($"could not choose Rimebound ({rime?.Id ?? "none"}): locked on this save (add -deedsmock).");
            yield break;
        }
        yield return new WaitForSecondsRealtime(.6f);
        Step($"chosen {screen.Selected?.Id}, tier {screen.Tier}, look \"{screen.ShownLookName}\"");
        yield return Shot("step2_rimebound");
        int tier = screen.Tier;
        screen.PressMain();
        Step($"MARCH with {rime.Id}");
        yield return Until(() => GameState.Flow == FlowState.MarchRoute && GM.I && !GM.I.LoadingScene && GM.I.MarchMapView, 120);
        if (GameState.Flow != FlowState.MarchRoute) { Fail("the new march's route never came up (flow " + GameState.Flow + ")."); yield break; }
        yield return new WaitForSecondsRealtime(1f);
        string marchSetup = GM.I.campaign?.SetupId;
        Step($"march route: hero {HeroKit.Current?.id}, loadout {Setups.Describe(Setups.Current)} (campaign {marchSetup}), " +
            $"tier {GM.I.campaign?.Tier}, look {GM.I.campaign?.KnightLookIndex}, step 2 open {GMLoadoutScreen.IsOpen}");
        if (!string.Equals(marchSetup, rime.Id, StringComparison.OrdinalIgnoreCase) || GM.I.campaign?.Tier != tier)
        {
            violations++;
            Step($"FAIL the new march began on {marchSetup} / tier {GM.I.campaign?.Tier}, not {rime.Id} / tier {tier}.");
        }
        yield return Shot("route");
        GM.I.MarchMapView.PickNumber(0);
        yield return Until(() => GameState.Flow == FlowState.Battle && !GM.I.LoadingScene, 120);
        if (GameState.Flow != FlowState.Battle) { Fail("battle 1 of the new march never loaded (flow " + GameState.Flow + ")."); yield break; }
        yield return new WaitForSecondsRealtime(2f);
        Step($"battle 1 loaded: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
        yield return Shot("battle1");
        Finish(violations == 0);
    }

    void Finish(bool clean)
    {
        if (finished) return;
        finished = true;
        report.Add(clean ? "March end capture clean." : $"March end capture FAILED ({violations} finding(s)).");
        try { System.IO.File.WriteAllLines(System.IO.Path.Combine(output ?? ".", "marchend_shot.txt"), report); }
        catch (Exception e) { Debug.LogError("[MarchEndShot] " + e.Message); }
        Debug.Log("[MarchEndShot] " + report.Last());
        Application.Quit(clean ? 0 : 2);
    }
}
#endif
