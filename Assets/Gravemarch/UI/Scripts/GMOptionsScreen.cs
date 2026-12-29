using System.Collections.Generic;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuDressingArt;
using static GMMenuStyle;

/// Gravemarch UI: Options (shared by Title and Pause). Settings are kept in PlayerPrefs under "gm.*".
public partial class GMOptionsScreen : MonoBehaviour
{
    public Slider volume;
    public TMP_Text volumeValue;
    public Toggle fullscreen, vsync, damageNumbers;
    public Button back;
    public GMUIRoot root;
    bool wired, loading;
    Sprite soundOn, soundOff;
    readonly VolumeRow[] volumes = new VolumeRow[3];
    TMP_Text resolutionValue, frameValue;

    /// "Sound volume" covers the battle, menu and background sounds.
    static readonly (string caption, SoundBus[] buses)[] VolumeGroups =
    {
        ("Master volume", new[] { SoundBus.Master }), ("Music volume", new[] { SoundBus.Music }),
        ("Sound volume", new[] { SoundBus.SFX, SoundBus.UI, SoundBus.Ambience })
    };

    sealed class VolumeRow { public Slider slider; public TMP_Text value; public Image icon; }

    void BuildIronOptions()
    {
        var legacySlider = GetComponentInChildren<Synty.Interface.DarkFantasyMenus.Samples.SampleSettingsSlider>(true);
        float volumeStep = legacySlider ? legacySlider.sliderStep : .05f;
        HidePrefabChildren(transform);
        vsync = null;   // the Frame rate row holds this choice now
        var style = new GMMenuStyle(root);
        const float rowWidth = 908, firstRow = 74, rowHeight = 60, rowStep = 76, controlsWidth = 420;
        const float arrowWidth = 74, arrowGap = 8, arrowInset = (arrowWidth - ButtonHeight) / 2;
        const int rowCount = 7;
        const float panelHeight = firstRow + (rowCount - 1) * rowStep + rowHeight + 40;
        const float height = DressedBodyTop + panelHeight + DressedFooterHeight;
        var window = style.DressedMedium(transform, root.canvas, "OPTIONS", 222, height, Piece.Settings);
        var panel = style.Panel(window, "Settings", LeftColumn, DressedBodyTop, Medium.x - 2 * LeftColumn, panelHeight);
        style.CaptionPip(panel, "SETTINGS", 42, 22, rowWidth);
        soundOn = style.DressingSprite(Piece.SoundOn);
        soundOff = style.DressingSprite(Piece.SoundOff);
        // Each row lists its controls left to right; up and down keep to the same side.
        var rows = new List<Selectable[]>();
        int built = 0;

        for (int i = 0; i < VolumeGroups.Length; i++)
        {
            string caption = VolumeGroups[i].caption;
            var entry = volumes[i] = new VolumeRow();
            var control = Row(caption, soundOn ? soundOn : soundOff, out entry.value, out entry.icon);
            var rail = Node(control, caption + " slider", arrowWidth + arrowGap, 0, controlsWidth - 2 * (arrowWidth + arrowGap), ButtonHeight);
            entry.slider = style.MenuSlider(rail, GMAudio.GetVolume(VolumeGroups[i].buses[0]));
            Arrows(control, caption, step => entry.slider.value += step * volumeStep, out var less, out var more);
            rows.Add(new Selectable[] { less, entry.slider, more });
        }
        volume = volumes[0].slider;
        volumeValue = volumes[0].value;

        fullscreen = ToggleRow("Fullscreen", Piece.Fullscreen);
        resolutionValue = PickerRow("Resolution", Piece.Frame, StepResolution);
        frameValue = PickerRow("Frame rate", Piece.Sync, StepFrameRate);
        damageNumbers = ToggleRow("Damage numbers", Piece.Target);

        back = Footer("BACK", LeftColumn, Piece.Back, () => { }, false);
        keysButton = Footer("KEYS", LeftColumn, Piece.Next, () => ShowKeys(true), true);
        for (int r = 0; r < rows.Count; r++)
            for (int i = 0; i < rows[r].Length; i++)
            {
                bool right = rows[r].Length > 1 && i == rows[r].Length - 1, slider = rows[r][i] is Slider;
                Navigate(rows[r][i], slider || i == 0 ? null : rows[r][i - 1], slider || right ? null : rows[r][i + 1],
                    r == 0 ? (right ? keysButton : back) : Side(rows[r - 1], right),
                    r == rows.Count - 1 ? (right ? keysButton : back) : Side(rows[r + 1], right));
            }
        Navigate(back, null, keysButton, Side(rows[^1], false), volume);
        Navigate(keysButton, back, null, Side(rows[^1], true), Side(rows[0], true));
        settingsPage = new[] { panel.gameObject, back.gameObject, keysButton.gameObject };
        BuildKeysPage(style, window, panelHeight, height);

        static Selectable Side(Selectable[] row, bool right) => right ? row[^1] : row.Length == 3 ? row[1] : row[0];

        GMMenuButton Footer(string caption, float edge, Piece icon, System.Action action, bool trailing) =>
            FooterButton(style, window, height, caption, edge, icon, action, trailing);

        RectTransform Row(string caption, Sprite icon, out TMP_Text value, out Image wellIcon)
        {
            // Budget the icon column separately so it never takes width from the label.
            const float iconColumn = 58, valueWidth = 120, controlX = rowWidth - controlsWidth - valueWidth - ColumnGap;
            float y = firstRow + rowStep * built;
            if (built++ > 0) style.Rule(panel, 42, y - 11, rowWidth);
            var row = Node(panel, caption, 42, y, rowWidth, rowHeight);
            wellIcon = style.DressedWell(row, icon, 0, (rowHeight - 44) / 2, 44, Bronze);
            float labelLeft = wellIcon ? iconColumn : TextPadding + 2;
            style.Label(row, caption, labelLeft, 0, controlX - labelLeft - TextPadding, rowHeight);
            var control = Node(row, "Control", controlX, 1, controlsWidth, ButtonHeight);
            value = style.Label(row, "", rowWidth - valueWidth, 0, valueWidth - TextPadding, rowHeight, name: "Value");
            value.alignment = TextAlignmentOptions.MidlineRight;
            return control;
        }

        void Arrows(RectTransform control, string caption, System.Action<int> step, out Button less, out Button more)
        {
            less = style.PickerArrow(control, "Lower " + caption, arrowInset, 0, false);
            more = style.PickerArrow(control, "Raise " + caption, controlsWidth - arrowWidth + arrowInset, 0, true);
            less.onClick.AddListener(() => step(-1));
            more.onClick.AddListener(() => step(1));
        }

        Toggle ToggleRow(string caption, Piece icon)
        {
            var (on, off) = style.MenuTogglePair(Row(caption, style.DressingSprite(icon), out _, out _));
            rows.Add(new Selectable[] { on, off });
            return on;
        }

        TMP_Text PickerRow(string caption, Piece icon, System.Action<int> step)
        {
            var control = Row(caption, style.DressingSprite(icon), out _, out _);
            Arrows(control, caption, step, out var less, out var more);
            rows.Add(new Selectable[] { less, more });
            return style.Label(control, "", arrowWidth + arrowGap, 0, controlsWidth - 2 * (arrowWidth + arrowGap), ButtonHeight,
                center: true, name: "Choice");
        }
    }

    GMMenuButton FooterButton(GMMenuStyle style, RectTransform window, float height, string caption, float edge, Piece icon,
        System.Action action, bool trailing)
    {
        const float width = 204;
        var button = style.DressedAction(window, caption, trailing ? Medium.x - edge - width : edge, height - 80, width, action, icon);
        style.FitDressedAction(button, trailing);
        return button;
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
        var chosen = Resolution;
        if (chosen.x > 0 && chosen.x <= w && chosen.y <= h)
            Screen.SetResolution(chosen.x, chosen.y, on ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        else if (on) Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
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
        ApplyFrameRate();
        if (!windowApplied) { windowApplied = true; if (!WindowFlagsGiven()) SetFullscreen(Fullscreen, false); }
    }

    public void Wire()
    {
        if (wired) return;
        if (Application.isPlaying && root) BuildIronOptions();
        wired = true;
        for (int i = 0; i < volumes.Length; i++)
        {
            int group = i;
            if (volumes[i] == null) continue;
            volumes[i].slider.onValueChanged.AddListener(v =>
            {
                PaintVolume(volumes[group], v);
                if (loading) return;
                foreach (var bus in VolumeGroups[group].buses) GMAudio.SetVolume(bus, v);
            });
        }
        if (fullscreen) fullscreen.onValueChanged.AddListener(v => { if (!loading && Application.isPlaying) SetFullscreen(v); });
        if (damageNumbers) damageNumbers.onValueChanged.AddListener(v => { if (!loading && Application.isPlaying) { PlayerPrefs.SetInt("gm.dmgnum", v ? 1 : 0); if (root) root.ApplyOptions(); } });
        if (back) back.onClick.AddListener(() => { PlayerPrefs.Save(); root.CloseOverlays(); });
    }

    void OnEnable()
    {
        Wire();
        ShowKeys(false, false);
        Load();
        if (Application.isPlaying && back) back.Select();
    }

    public void Load()
    {
        loading = true;
        if (volumes[0] == null)
        {
            if (volume) volume.value = Volume;   // the prefab layout, seen only by the editor's screenshot tools
            if (volumeValue) volumeValue.text = Mathf.RoundToInt(Volume * 100f) + "%";
        }
        else
            for (int i = 0; i < volumes.Length; i++)
            {
                float level = GMAudio.GetVolume(VolumeGroups[i].buses[0]);
                volumes[i].slider.value = level;
                PaintVolume(volumes[i], level);
            }
        PaintDisplay();
        SetPair(fullscreen, Application.isEditor ? Screen.fullScreen : Fullscreen);
        SetPair(vsync, VerticalSync);
        SetPair(damageNumbers, ShowDamageNumbers);
        loading = false;
    }

    void PaintVolume(VolumeRow row, float value)
    {
        int percent = Mathf.RoundToInt(value * 100f);
        row.value.text = percent + "%";
        if (!row.icon) return;
        var sprite = percent == 0 ? soundOff : soundOn;
        row.icon.sprite = sprite ? sprite : percent == 0 ? soundOn : soundOff;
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
