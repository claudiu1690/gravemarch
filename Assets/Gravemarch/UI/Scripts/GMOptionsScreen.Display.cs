using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// Settings (2026-12-29): the Resolution and Frame rate rows.
public partial class GMOptionsScreen
{
    /// Frame limits; 0 = no limit. Vertical sync is the choice before them.
    static readonly int[] FrameLimits = { 60, 120, 144, 240, 0 };

    static bool VerticalSync => PlayerPrefs.GetInt("gm.vsync", 1) != 0;

    /// The chosen size, or zero for Auto (the monitor's own size, or a window that fits it).
    internal static Vector2Int Resolution =>
        new(PlayerPrefs.GetInt("gm.resolution.width", 0), PlayerPrefs.GetInt("gm.resolution.height", 0));

    public static void ApplyFrameRate()
    {
        if (System.Environment.GetCommandLineArgs().Contains("-autotest")) return;   // bot runs keep their own pace
        QualitySettings.vSyncCount = VerticalSync ? 1 : 0;
        int limit = PlayerPrefs.GetInt("gm.framelimit", 0);
        Application.targetFrameRate = VerticalSync || limit <= 0 ? -1 : limit;
    }

    void StepFrameRate(int step)
    {
        int now = VerticalSync ? 0 : 1 + Mathf.Max(0, System.Array.IndexOf(FrameLimits, PlayerPrefs.GetInt("gm.framelimit", 0)));
        now = Wrap(now + step, FrameLimits.Length + 1);
        PlayerPrefs.SetInt("gm.vsync", now == 0 ? 1 : 0);
        if (now > 0) PlayerPrefs.SetInt("gm.framelimit", FrameLimits[now - 1]);
        ApplyFrameRate();
        PaintDisplay();
    }

    void StepResolution(int step)
    {
        var sizes = Sizes();
        var next = sizes[Wrap(Mathf.Max(0, sizes.IndexOf(Resolution)) + step, sizes.Count)];
        PlayerPrefs.SetInt("gm.resolution.width", next.x);
        PlayerPrefs.SetInt("gm.resolution.height", next.y);
        SetFullscreen(Fullscreen);
        PaintDisplay();
    }

    static List<Vector2Int> Sizes()
    {
        var sizes = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height))
            .Where(r => r.x >= 1280 && r.y >= 720).Distinct().OrderBy(r => r.x).ThenBy(r => r.y).ToList();
        sizes.Insert(0, Vector2Int.zero);
        return sizes;
    }

    static int Wrap(int value, int count) => (value % count + count) % count;

    void PaintDisplay()
    {
        if (resolutionValue) resolutionValue.text = Resolution.x > 0 ? $"{Resolution.x} x {Resolution.y}" : "Auto";
        if (!frameValue) return;
        int limit = PlayerPrefs.GetInt("gm.framelimit", 0);
        frameValue.text = VerticalSync ? "Vertical sync" : limit > 0 ? limit + " FPS" : "No limit";
    }
}
