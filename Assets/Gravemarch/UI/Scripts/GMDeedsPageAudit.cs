#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// Deeds + Setups A5: headless DEEDS page audit. Player flags: -deedsaudit -deedsmock -savedir <folder inside the project>.
/// Opens the page from the title (as the Deeds button does), captures every tab x hero filter, a focused setup card
/// and a locked Feat at 1280x720, 1920x1080 and 3840x2160 (when the player window can reach it), checks the text, then
/// drives Q / E / Esc. Writes <savedir>/deedsaudit/deeds_<page>_<hero>[_state]_<w>x<h>.png and deeds_audit.txt;
/// quits 0 when clean, 2 on any finding.
internal sealed class GMDeedsPageAudit : MonoBehaviour
{
    static bool installed;

    internal static void Ensure()
    {
        if (installed || !Environment.GetCommandLineArgs().Contains("-deedsaudit")) return;
        installed = true;
        string save = GMMapUi.Argument("-savedir");
        if (!GMMapShots.Isolated(save))
        {
            Debug.LogError("[DeedsAudit] Supply a -savedir folder inside the project (never the player's own saves).");
            Application.Quit(2);
            return;
        }
        var host = new GameObject("DEEDS page audit");
        DontDestroyOnLoad(host);
        host.AddComponent<GMDeedsPageAudit>();
    }

    readonly List<string> report = new();
    readonly WaitForEndOfFrame end = new();
    string output;
    int violations, width, height;
    float deadline;
    bool finished;

    void Awake()
    {
        Application.runInBackground = true;
        deadline = Time.realtimeSinceStartup + 300;
        output = Directory.CreateDirectory(Path.Combine(GMMapUi.Argument("-savedir"), "deedsaudit")).FullName;
        report.Add("DEEDS page audit. Text checks run in the 1920x1080 reference space; captures at each size.");
        report.Add("Mock Deeds: " + DeedsStore.Mock + ", " + DeedsStore.DoneCount + " of " + DeedsCatalogue.Count + " done.");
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
        while (!GM.I || GM.I.LoadingScene || GameState.Flow != FlowState.Title || !GMUIRoot.Instance) yield return null;
        yield return new WaitForSecondsRealtime(.5f);
        var root = GMUIRoot.Instance;
        bool pipShown = root.title && root.title.DeedsPipShown;
        Check(pipShown == (DeedsStore.UnreadCount > 0), "The title Deeds button shows the new-Deed dot exactly when a Deed is unread");
        root.OpenDeeds(DeedsCatalogue.Knight);
        yield return null;
        var page = GMDeedsScreen.Current;
        Check(page, "The Deeds button opens the DEEDS page");
        Check(root.title == null || !root.title.gameObject.activeInHierarchy, "The title menu hides under the DEEDS page");
        if (!page)
        {
            Finish(violations);
            yield break;
        }

        foreach (var size in new[] { (1280, 720), (1920, 1080), (3840, 2160) })
        {
            bool reached = false;
            yield return Resize(size.Item1, size.Item2, ok => reached = ok);
            if (!reached)
            {
                report.Add($"Skipped {size.Item1}x{size.Item2}: the player window could not reach it on this screen.");
                continue;
            }
            foreach (GMDeedsScreen.Page p in Enum.GetValues(typeof(GMDeedsScreen.Page)))
                foreach (GMDeedsScreen.Filter f in Enum.GetValues(typeof(GMDeedsScreen.Filter)))
                {
                    page.AuditShow(p, f);
                    string state = $"{p}_{f}".ToLowerInvariant();
                    yield return Capture(page, state);
                    if (p == GMDeedsScreen.Page.Paths && page.AuditFocusKey("setup."))
                        yield return Capture(page, state + "_setup");
                    if (p == GMDeedsScreen.Page.Paths && page.AuditFocusKey("setup.rimebound"))
                        yield return Capture(page, state + "_rimebound");
                    if (p == GMDeedsScreen.Page.Feats && GMDeedsScreen.AuditLockedFeat(f) is string locked &&
                        page.AuditFocusKey(locked))
                        yield return Capture(page, state + "_locked");
                }
        }

        // The real input path: E / Q change the page, Esc closes and the title comes back.
        page.AuditShow(GMDeedsScreen.Page.Paths, GMDeedsScreen.Filter.Knight);
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            yield return Press(keyboard, Key.E);
            Check(page && page.AuditPage == GMDeedsScreen.Page.Lords, "E moves to LORDS");
            yield return Press(keyboard, Key.Q);
            yield return Press(keyboard, Key.Q);
            Check(page && page.AuditPage == GMDeedsScreen.Page.Feats, "Q wraps round to FEATS");
            yield return Press(keyboard, Key.DownArrow);
            int moved = page ? page.AuditFocus : -1;
            yield return Press(keyboard, Key.DownArrow);
            Check(page && page.AuditFocus != moved, "Arrows move the focus");
            yield return Press(keyboard, Key.Escape);
            Check(!GMDeedsScreen.IsOpen, "Esc closes the DEEDS page");
            yield return new WaitForSecondsRealtime(.2f);
            Check(root.title && root.title.gameObject.activeInHierarchy, "The title menu returns after the DEEDS page");
        }
        finally { InputSystem.RemoveDevice(keyboard); }
        Finish(violations);
    }

    IEnumerator Press(Keyboard keyboard, Key key)
    {
        yield return end;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        yield return end;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
        yield return null;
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

    IEnumerator Capture(GMDeedsScreen page, string state)
    {
        yield return new WaitForSecondsRealtime(.2f);
        yield return end;
        violations += page.Audit($"{state} {width}x{height}", report);
        var frame = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            if (!frame || frame.width != width || frame.height != height)
            {
                violations++;
                report.Add($"No capture at {width}x{height} for {state}.");
                yield break;
            }
            File.WriteAllBytes(Path.Combine(output, $"deeds_{state}_{width}x{height}.png"), frame.EncodeToPNG());
        }
        finally { if (frame) Destroy(frame); }
    }

    void Check(bool ok, string what)
    {
        report.Add((ok ? "PASS " : "FAIL ") + what);
        if (!ok) violations++;
    }

    void Finish(int failed)
    {
        if (finished) return;
        finished = true;
        report.Add(failed == 0 ? "DEEDS audit clean." : $"{failed} finding(s).");
        try { File.WriteAllLines(Path.Combine(output ?? ".", "deeds_audit.txt"), report); }
        catch (Exception e) { Debug.LogError("[DeedsAudit] " + e.Message); }
        Debug.Log("[DeedsAudit] " + report.Last());
        Application.Quit(failed == 0 ? 0 : 2);
    }
}
#endif
