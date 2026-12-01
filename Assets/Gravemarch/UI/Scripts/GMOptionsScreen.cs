using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuDressingArt;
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
    Image volumeIcon;
    Sprite soundOn, soundOff;
    readonly (GMMenuButton on, GMMenuButton off)[] ironToggles = new (GMMenuButton, GMMenuButton)[3];

    void BuildIronOptions()
    {
        var legacySlider = GetComponentInChildren<Synty.Interface.DarkFantasyMenus.Samples.SampleSettingsSlider>(true);
        float volumeStep = legacySlider ? legacySlider.sliderStep : .05f;
        HidePrefabChildren(transform);
        var style = new GMMenuStyle(root);
        const float rowWidth = 908, firstRow = 74, rowHeight = 60, rowStep = 76;
        var toggles = new[] { fullscreen, vsync, damageNumbers };
        var settings = new[] { ("Fullscreen", Piece.Fullscreen), ("Vertical sync", Piece.Sync),
            ("Damage numbers", Piece.Target) };
        float panelHeight = firstRow + toggles.Length * rowStep + rowHeight + 40;
        float height = DressedBodyTop + panelHeight + DressedFooterHeight;
        var window = style.DressedMedium(transform, root.canvas, "OPTIONS", 222, height, Piece.Settings);
        var panel = style.Panel(window, "Settings", LeftColumn, DressedBodyTop, Medium.x - 2 * LeftColumn, panelHeight);
        style.Neutralize(panel);
        style.CaptionPip(panel, "SETTINGS", 42, 22, rowWidth);
        soundOn = style.DressingSprite(Piece.SoundOn);
        soundOff = style.DressingSprite(Piece.SoundOff);
        const float arrowWidth = 74, arrowGap = 8, controlsWidth = 420;
        Row("Master volume", firstRow, soundOn ? soundOn : soundOff, out var controlGroup, out volumeValue, out volumeIcon);
        var rail = Node(controlGroup, "Master volume slider", arrowWidth + arrowGap, 0,
            controlsWidth - 2 * (arrowWidth + arrowGap), ButtonHeight);
        volume = style.MenuSlider(rail, Volume);
        style.Neutralize(rail);
        var less = style.DressedAction(controlGroup, "", 0, 0, arrowWidth, () => volume.value -= volumeStep, Piece.Back);
        var more = style.DressedAction(controlGroup, "", controlsWidth - arrowWidth, 0, arrowWidth,
            () => volume.value += volumeStep, Piece.Next);
        less.name = "Lower master volume";
        more.name = "Raise master volume";
        for (int i = 0; i < toggles.Length; i++)
        {
            var setting = toggles[i];
            float y = firstRow + rowStep * (i + 1);
            style.Rule(panel, 42, y - 11, rowWidth);
            var (caption, icon) = settings[i];
            Row(caption, y, style.DressingSprite(icon), out var control, out _, out _);
            ironToggles[i] = (
                style.DressedAction(control, "ON", 0, 0, 206, () => { SetPair(setting, true); PaintToggles(); },
                    null, toggle: true),
                style.DressedAction(control, "OFF", 214, 0, 206, () => { SetPair(setting, false); PaintToggles(); },
                    null, toggle: true));
        }
        var backButton = style.DressedAction(window, "BACK", LeftColumn, height - 80, 204, () => { }, Piece.Back);
        style.FitDressedAction(backButton);
        back = backButton;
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

        void Row(string caption, float y, Sprite icon, out RectTransform control, out TMP_Text value,
            out Image wellIcon)
        {
            // Budget the icon column separately so it never takes width from the label.
            const float iconColumn = 58, valueWidth = 120;
            float controlX = rowWidth - controlsWidth - valueWidth - ColumnGap;
            var row = Node(panel, caption, 42, y, rowWidth, rowHeight);
            wellIcon = style.DressedWell(row, icon, 0, (rowHeight - 44) / 2, 44, Bronze);
            float labelLeft = wellIcon ? iconColumn : TextPadding + 2;
            style.Label(row, caption, labelLeft, 0, controlX - labelLeft - TextPadding, rowHeight);
            control = Node(row, "Control", controlX, 1, controlsWidth, ButtonHeight);
            value = style.Label(row, "", rowWidth - valueWidth, 0, valueWidth - TextPadding, rowHeight, name: "Value");
            value.alignment = TextAlignmentOptions.MidlineRight;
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
            PaintVolume(v);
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
        PaintVolume(Volume);
        SetPair(fullscreen, Application.isEditor ? Screen.fullScreen : Fullscreen);
        SetPair(vsync, PlayerPrefs.GetInt("gm.vsync", 1) != 0);
        SetPair(damageNumbers, ShowDamageNumbers);
        loading = false;
        PaintToggles();
    }

    void PaintVolume(float value)
    {
        int percent = Mathf.RoundToInt(value * 100f);
        if (volumeValue) volumeValue.text = percent + "%";
        if (volumeIcon)
        {
            var sprite = percent == 0 ? soundOff : soundOn;
            volumeIcon.sprite = sprite ? sprite : percent == 0 ? soundOn : soundOff;
        }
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
