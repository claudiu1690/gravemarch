#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuStyle;

/// Deeds + Setups A7: headless audit of the Deeds announcements. Player flags: -rewardaudit -deedsmock -savedir <folder
/// inside the project>. From the title it builds, on its own canvas rendered off screen (so every size is exact, whatever
/// the desktop and taskbar allow): the DEED DONE battle plate (a Path, a Lord, a Feat), the reward screen's DEEDS DONE
/// page (with and without a NEW SETUP half, and with compact rows), a setup's New look page and the march-end DEEDS THIS
/// MARCH block, at 1280x720, 1920x1080 and 3840x2160. Text checks (GMTextAudit) run on each, plus the reward page order
/// and the plate's corner. Writes <savedir>/rewardaudit/<state>_<w>x<h>.png and rewardaudit.txt; quits 0 when clean, 2
/// on any finding. The page backdrop is plain dark (no march map behind it).
internal sealed class GMRewardDeedsAudit : MonoBehaviour
{
    const string Order = "Rune -> Skill -> Deeds -> SetupLook -> Look";
    static bool installed;

    internal static void Ensure()
    {
        if (installed || !Environment.GetCommandLineArgs().Contains("-rewardaudit")) return;
        installed = true;
        string save = GMMapUi.Argument("-savedir");
        if (!GMMapShots.Isolated(save))
        {
            Debug.LogError("[RewardAudit] Supply a -savedir folder inside the project (never the player's own saves).");
            Application.Quit(2);
            return;
        }
        var host = new GameObject("Reward Deeds audit");
        DontDestroyOnLoad(host);
        host.AddComponent<GMRewardDeedsAudit>();
    }

    readonly List<string> report = new();
    readonly WaitForEndOfFrame end = new();
    string output;
    int violations, width, height;
    float deadline;
    bool finished;
    Camera eye;
    Canvas canvas;
    RectTransform screen;
    RenderTexture target;
    GMMenuStyle style;

    void Awake()
    {
        Application.runInBackground = true;
        deadline = Time.realtimeSinceStartup + 300;
        output = Directory.CreateDirectory(Path.Combine(GMMapUi.Argument("-savedir"), "rewardaudit")).FullName;
        report.Add("Deeds announcements audit (plate, DEEDS DONE page, setup New look, march-end block). Text checks in the " +
            "1920x1080 reference space; captures rendered off screen at each size.");
        report.Add("Mock Deeds: " + DeedsStore.Mock + ", " + DeedsStore.DoneCount + " of " + DeedsCatalogue.Count + " done.");
        Application.logMessageReceived += OnLog;
    }

    void OnDestroy()
    {
        Application.logMessageReceived -= OnLog;
        if (target)
        {
            target.Release();
            Destroy(target);
        }
    }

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
        style = new GMMenuStyle(GMUIRoot.Instance);
        MakeStage();

        string order = GMRewardScreen.AuditOrder();
        Check(order == Order, $"The reward pages run {Order} (got {order})");

        string hero = DeedsCatalogue.Knight;
        var path = DeedsCatalogue.Banner(hero, Domain.Bone).FirstOrDefault();
        var lord = DeedsCatalogue.OfKind(DeedKind.Lord).FirstOrDefault();
        var feat = DeedsCatalogue.Find(DeedsCatalogue.FeatNoFlask);
        Check(path != null && GMDeedsNews.ShortName(path) == path.PathName, "A Path's plate names the Path");
        Check(feat != null && GMDeedsNews.ShortName(feat) == null, "A Feat's plate shows its sentence");
        var plates = new[] { ("path", path), ("lord", lord), ("feat", feat) }.Where(p => p.Item2 != null).ToList();

        var withSetup = GMDeedsNews.Mock(true, false);
        var plain = GMDeedsNews.Mock(false, false);
        var many = GMDeedsNews.Mock(false, true);
        foreach (var extra in DeedsCatalogue.OfKind(DeedKind.Feat).Take(3))
            if (!many.deeds.Contains(extra)) many.deeds.Add(extra);
        var march = GMDeedsNews.Mock(true, true);
        Check(withSetup.opened.Count == 1 && withSetup.Opens(path) != null, "The mock battle opens Gravebreaker with its Bone Path");
        var gravebreaker = Setups.Find(Setups.Gravebreaker);

        foreach (var size in new[] { (1280, 720), (1920, 1080), (3840, 2160) })
        {
            yield return Size(size.Item1, size.Item2);
            foreach (var (name, deed) in plates)
            {
                Clear();
                var plate = GMDeedPlate.BuildForAudit(screen, deed, style);
                yield return Capture("plate_" + name);
                var box = Box(plate);
                Check(box.xMax >= 1919 && box.xMin >= 1920 - 470 && box.yMin >= 30 && box.yMax <= 220,
                    $"plate_{name} {width}x{height}: the plate sits in the top-right corner, clear of the top-centre band " +
                    $"({box.xMin:0},{box.yMin:0} to {box.xMax:0},{box.yMax:0})");
            }
            Clear();
            GMRewardScreen.AuditDeeds(screen, withSetup);
            yield return Capture("reward_deeds_newsetup");
            Clear();
            GMRewardScreen.AuditDeeds(screen, plain);
            yield return Capture("reward_deeds");
            Clear();
            GMRewardScreen.AuditDeeds(screen, many);
            yield return Capture("reward_deeds_compact");
            if (gravebreaker != null)
            {
                Clear();
                GMRewardScreen.AuditSetupLook(screen, gravebreaker);
                yield return Capture("reward_setuplook");
            }
            Clear();
            float blockHeight = GMDeedsReport.Height(march) + 72;
            var panel = style.Panel(screen, "Deeds this march plate", (1920 - GMDeedsReport.Width - 80) / 2,
                (1080 - blockHeight) / 2, GMDeedsReport.Width + 80, blockHeight, Iron, style.Art.oak);
            GMDeedsReport.Build(panel, 40, 36, march, style);
            yield return Capture("result_march");
        }
        Clear();
        Finish(violations);
    }

    // ------------------------------------------------------------------ the off-screen stage

    void MakeStage()
    {
        const int UiLayer = 5;
        var lens = new GameObject("Reward audit camera");
        DontDestroyOnLoad(lens);
        lens.transform.position = new Vector3(0, -6000, 0);
        eye = lens.AddComponent<Camera>();
        eye.clearFlags = CameraClearFlags.SolidColor;
        eye.backgroundColor = new Color32(16, 18, 22, 255);
        eye.cullingMask = 1 << UiLayer;
        eye.orthographic = true;
        eye.depth = -50;

        var board = new GameObject("Reward audit canvas", typeof(RectTransform)) { layer = UiLayer };
        DontDestroyOnLoad(board);
        canvas = board.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = eye;
        canvas.planeDistance = 5;
        var scaler = board.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(3840, 2160);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1;
        screen = Node(board.transform, "Audit screen", 0, 0, 1920, 1080);
        screen.anchorMin = screen.anchorMax = screen.pivot = new Vector2(.5f, .5f);
        screen.anchoredPosition = Vector2.zero;
    }

    IEnumerator Size(int w, int h)
    {
        width = w;
        height = h;
        Clear();
        eye.targetTexture = null;
        if (target)
        {
            target.Release();
            Destroy(target);
        }
        target = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = $"Reward audit {w}x{h}" };
        target.Create();
        eye.targetTexture = target;
        yield return null;
        yield return null;
        Canvas.ForceUpdateCanvases();
        screen.localScale = Vector3.one * Scale(canvas);
        yield return null;
    }

    void Clear()
    {
        if (!screen) return;
        for (int i = screen.childCount - 1; i >= 0; i--)
        {
            var child = screen.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }
    }

    IEnumerator Capture(string state)
    {
        yield return new WaitForSecondsRealtime(.3f);
        yield return end;
        violations += GMTextAudit.Check(screen, $"{state} {width}x{height}", report);
        var previous = RenderTexture.active;
        var shot = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            RenderTexture.active = target;
            shot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            shot.Apply();
            File.WriteAllBytes(Path.Combine(output, $"{state}_{width}x{height}.png"), shot.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            Destroy(shot);
        }
    }

    /// A rect's corners in the screen's 1920 x 1080 space (y down).
    Rect Box(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
        var space = screen.rect;
        foreach (var corner in corners)
        {
            var local = screen.InverseTransformPoint(corner);
            float x = local.x - space.xMin, y = space.yMax - local.y;
            xMin = Mathf.Min(xMin, x); xMax = Mathf.Max(xMax, x);
            yMin = Mathf.Min(yMin, y); yMax = Mathf.Max(yMax, y);
        }
        return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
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
        report.Add(failed == 0 ? "Reward Deeds audit clean." : $"{failed} finding(s).");
        try { File.WriteAllLines(Path.Combine(output ?? ".", "rewardaudit.txt"), report); }
        catch (Exception e) { Debug.LogError("[RewardAudit] " + e.Message); }
        Debug.Log("[RewardAudit] " + report.Last());
        Application.Quit(failed == 0 ? 0 : 2);
    }
}
#endif
