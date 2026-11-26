using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI: Options (shared by Title and Pause). Settings are kept in PlayerPrefs under "gm.*".
public class GMOptionsScreen : MonoBehaviour
{
    public Slider volume;
    public TMP_Text volumeValue;
    public Toggle fullscreen, vsync, damageNumbers;
    public Button back;
    public GMUIRoot root;
    bool wired, loading;

    public static float Volume => GMAudio.GetVolume(SoundBus.Master);
    public static bool ShowDamageNumbers { get { return PlayerPrefs.GetInt("gm.dmgnum", 1) != 0; } }
    /// Full screen is the default; the choice is saved in "gm.fullscreen" (not Unity's own window keys, which test runs overwrite).
    public static bool Fullscreen { get { return PlayerPrefs.GetInt("gm.fullscreen", 1) != 0; } }
    static bool windowApplied;

    /// Full screen = borderless window at the monitor's own resolution; windowed = 75% of the monitor, 16:9.
    public static void SetFullscreen(bool on, bool save = true)
    {
        if (save) { PlayerPrefs.SetInt("gm.fullscreen", on ? 1 : 0); PlayerPrefs.Save(); }
        if (Application.isEditor) return;
        var d = Screen.mainWindowDisplayInfo;
        int w = d.width > 0 ? d.width : Screen.currentResolution.width;
        int h = d.height > 0 ? d.height : Screen.currentResolution.height;
        if (on) Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
        else
        {
            int ww = Mathf.RoundToInt(w * 0.75f), wh = Mathf.RoundToInt(ww * 9f / 16f);
            if (wh > h * 0.85f) { wh = Mathf.RoundToInt(h * 0.75f); ww = Mathf.RoundToInt(wh * 16f / 9f); }
            Screen.SetResolution(ww, wh, FullScreenMode.Windowed);
        }
    }

    public static void ToggleFullscreen() { SetFullscreen(!Fullscreen); }

    /// Test runs pass -autotest or -screen-* flags and keep the window they asked for.
    static bool WindowFlagsGiven()
    {
        foreach (var a in System.Environment.GetCommandLineArgs())
            if (a == "-autotest" || a.StartsWith("-screen-") || a == "-popupwindow") return true;
        return false;
    }

    /// Applies the saved settings at start-up (called by GMUIRoot).
    public static void ApplySaved()
    {
        QualitySettings.vSyncCount = PlayerPrefs.GetInt("gm.vsync", 1);
        if (!windowApplied) { windowApplied = true; if (!WindowFlagsGiven()) SetFullscreen(Fullscreen, false); }
    }

    public void Wire()
    {
        if (wired) return;
        wired = true;
        if (volume) volume.onValueChanged.AddListener(v =>
        {
            if (volumeValue) volumeValue.text = Mathf.RoundToInt(v * 100f) + "%";
            if (loading || !Application.isPlaying) return;
            GMAudio.SetVolume(SoundBus.Master, v);
        });
        if (fullscreen) fullscreen.onValueChanged.AddListener(v => { if (!loading && Application.isPlaying) SetFullscreen(v); });
        if (vsync) vsync.onValueChanged.AddListener(v => { if (!loading && Application.isPlaying) { QualitySettings.vSyncCount = v ? 1 : 0; PlayerPrefs.SetInt("gm.vsync", v ? 1 : 0); } });
        if (damageNumbers) damageNumbers.onValueChanged.AddListener(v => { if (!loading && Application.isPlaying) { PlayerPrefs.SetInt("gm.dmgnum", v ? 1 : 0); if (root) root.ApplyOptions(); } });
        if (back) back.onClick.AddListener(() => { PlayerPrefs.Save(); root.CloseOverlays(); });
    }

    void OnEnable() { Wire(); Load(); }

    public void Load()
    {
        loading = true;
        if (volume) volume.value = Volume;
        if (volumeValue) volumeValue.text = Mathf.RoundToInt(Volume * 100f) + "%";
        SetPair(fullscreen, Application.isEditor ? Screen.fullScreen : Fullscreen);
        SetPair(vsync, PlayerPrefs.GetInt("gm.vsync", 1) != 0);
        SetPair(damageNumbers, ShowDamageNumbers);
        loading = false;
    }

    /// Synty's On / Off toggles sit in a ToggleGroup that keeps one of them on, so "off" means switching the other one on.
    static void SetPair(Toggle on, bool value)
    {
        if (!on) return;
        if (value) { on.isOn = true; return; }
        var g = on.group;
        if (g)
            foreach (var t in g.GetComponentsInChildren<Toggle>(true))
                if (t != on) { t.isOn = true; return; }
        on.isOn = false;
    }
}
