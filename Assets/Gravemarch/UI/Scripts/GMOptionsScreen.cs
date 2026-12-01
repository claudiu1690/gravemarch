using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuStyle;

/// Gravemarch UI: Options (shared by Title and Pause). Settings are kept in PlayerPrefs under "gm.*".
public class GMOptionsScreen : MonoBehaviour
{
    public Slider volume;
    public TMP_Text volumeValue;
    public Toggle fullscreen, vsync, damageNumbers;
    public Button back;
    public GMUIRoot root;
    bool wired, loading;
    readonly (GMMenuButton on, GMMenuButton off)[] ironToggles = new (GMMenuButton, GMMenuButton)[3];

    void BuildIronOptions()
    {
        var legacySlider = GetComponentInChildren<Synty.Interface.DarkFantasyMenus.Samples.SampleSettingsSlider>(true);
        float volumeStep = legacySlider ? legacySlider.sliderStep : .05f;
        HidePrefabChildren(transform);
        var style = new GMMenuStyle(root);
        var window = style.MenuWindow(transform, root.canvas, "OPTIONS", 222, Medium);
        var panel = style.Panel(window, "Settings", 54, 112, 992, 522);
        style.Title(panel, "SETTINGS", 28, 16, 222, 69, PanelTitleSize);
        var volumeRow = style.OptionRow(panel, "Master volume", 42, 114, 908, out var controlGroup, out volumeValue);
        SkinLabel(volumeRow);
        volumeValue.margin = new Vector4(0, 0, 18, 0);
        var rail = Node(controlGroup, "Master volume slider", 66, 0, 288, 58);
        volume = style.MenuSlider(rail, Volume);
        var less = style.PickerArrow(controlGroup, "Lower master volume", 0, 0, false);
        var more = style.PickerArrow(controlGroup, "Raise master volume", 362, 0, true);
        less.onClick.AddListener(() => volume.value -= volumeStep);
        more.onClick.AddListener(() => volume.value += volumeStep);
        var toggles = new[] { fullscreen, vsync, damageNumbers };
        var captions = new[] { "Fullscreen", "Vertical sync", "Damage numbers" };
        for (int i = 0; i < toggles.Length; i++)
        {
            var setting = toggles[i];
            var row = style.OptionRow(panel, captions[i], 42, 194 + 80 * i, 908, out var control, out _);
            SkinLabel(row);
            ironToggles[i] = (
                style.Button(control, "ON", 0, 0, 206, () => { SetPair(setting, true); PaintToggles(); }, tab: true, compact: true),
                style.Button(control, "OFF", 214, 0, 206, () => { SetPair(setting, false); PaintToggles(); }, tab: true, compact: true));
        }
        back = style.Button(window, "BACK", 54, 680, 204, () => { });
        Navigate(volume, null, null, back, ironToggles[0].on);
        Navigate(less, null, volume, back, ironToggles[0].on);
        Navigate(more, volume, null, back, ironToggles[0].off);
        for (int i = 0; i < ironToggles.Length; i++)
        {
            var (on, off) = ironToggles[i];
            Selectable upOn = i == 0 ? less : ironToggles[i - 1].on;
            Selectable upOff = i == 0 ? more : ironToggles[i - 1].off;
            Navigate(on, null, off, upOn, i == 2 ? back : ironToggles[i + 1].on);
            Navigate(off, on, null, upOff, i == 2 ? back : ironToggles[i + 1].off);
        }
        Navigate(back, null, null, ironToggles[2].on, volume);

        static void SkinLabel(RectTransform row)
        {
            var label = row.GetComponentInChildren<TMP_Text>(true);
            label.color = Muted;
            label.margin = new Vector4(18, 0, 0, 0);
        }
    }

    void PaintToggles()
    {
        var toggles = new[] { fullscreen, vsync, damageNumbers };
        for (int i = 0; i < toggles.Length; i++)
        {
            var (on, off) = ironToggles[i];
            if (!on || !toggles[i]) continue;
            on.SetPicked(toggles[i].isOn);
            off.SetPicked(!toggles[i].isOn);
        }
    }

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
            if (a == "-autotest" || a == "-uiaudit" || a.StartsWith("-screen-") || a == "-popupwindow") return true;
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
        if (Application.isPlaying && root) BuildIronOptions();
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

    void OnEnable()
    {
        Wire();
        Load();
        if (Application.isPlaying && back) back.Select();
    }

    public void Load()
    {
        loading = true;
        if (volume) volume.value = Volume;
        if (volumeValue) volumeValue.text = Mathf.RoundToInt(Volume * 100f) + "%";
        SetPair(fullscreen, Application.isEditor ? Screen.fullScreen : Fullscreen);
        SetPair(vsync, PlayerPrefs.GetInt("gm.vsync", 1) != 0);
        SetPair(damageNumbers, ShowDamageNumbers);
        loading = false;
        PaintToggles();
    }

    /// Synty's On / Off toggles sit in a ToggleGroup that keeps one of them on, so "off" means switching the other one on.
    static void SetPair(Toggle on, bool value)
    {
        if (!on) return;
        if (!on.isActiveAndEnabled) { on.isOn = value; return; }
        if (value) { on.isOn = true; return; }
        var g = on.group;
        if (g)
            foreach (var t in g.GetComponentsInChildren<Toggle>(true))
                if (t != on) { t.isOn = true; return; }
        on.isOn = false;
    }
}
