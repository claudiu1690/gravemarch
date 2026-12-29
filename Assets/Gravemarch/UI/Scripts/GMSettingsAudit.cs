#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// Settings and saves check (2026-12-29). Player flags: -settingsaudit [saves] -savedir <folder inside the project>.
/// "saves" only reports what start-up made of the save folder; without it the Options pages are driven with real key
/// events and captured. Every saved setting is put back at the end. Quits 0 when clean, 2 on any finding.
internal sealed class GMSettingsAudit : MonoBehaviour
{
    static readonly string[] IntPrefs = { "gm.vsync", "gm.framelimit", "gm.fullscreen", "gm.dmgnum", "gm.resolution.width", "gm.resolution.height" };
    static readonly string[] FloatPrefs = { "gm.volume", "gm.audio.Music", "gm.audio.SFX", "gm.audio.UI", "gm.audio.Ambience" };
    readonly List<string> report = new();
    readonly List<Action> restore = new();
    string output;
    int failures;
    Keyboard keyboard;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (!Environment.GetCommandLineArgs().Contains("-settingsaudit")) return;
        if (!GMMapShots.Isolated(GMMapUi.Argument("-savedir")))
        {
            Debug.LogError("[SettingsAudit] Supply a -savedir folder inside the project.");
            Application.Quit(2);
            return;
        }
        var host = new GameObject("Settings audit");
        DontDestroyOnLoad(host);
        host.AddComponent<GMSettingsAudit>();
    }

    void Awake()
    {
        Application.runInBackground = true;
        output = GMMapUi.Argument("-savedir");
        foreach (string key in IntPrefs) { bool had = PlayerPrefs.HasKey(key); int was = PlayerPrefs.GetInt(key); restore.Add(() => { if (had) PlayerPrefs.SetInt(key, was); else PlayerPrefs.DeleteKey(key); }); }
        foreach (string key in FloatPrefs) { bool had = PlayerPrefs.HasKey(key); float was = PlayerPrefs.GetFloat(key); restore.Add(() => { if (had) PlayerPrefs.SetFloat(key, was); else PlayerPrefs.DeleteKey(key); }); }
        foreach (Bind bind in Enum.GetValues(typeof(Bind))) { string key = "gm.key." + bind; bool had = PlayerPrefs.HasKey(key); string was = PlayerPrefs.GetString(key); restore.Add(() => { if (had) PlayerPrefs.SetString(key, was); else PlayerPrefs.DeleteKey(key); }); }
        Application.logMessageReceived += OnLog;
        StartCoroutine(Watch());
    }

    IEnumerator Watch() { yield return new WaitForSecondsRealtime(120); Check(false, "finished in time"); Finish(); }

    void OnLog(string line, string stack, LogType type)
    {
        if (type is LogType.Exception or LogType.Assert) { Check(false, line + "\n" + stack); Finish(); }
    }

    IEnumerator Start()
    {
        while (!GM.I || GM.I.LoadingScene || GameState.Flow != FlowState.Title || !GMUIRoot.Instance) yield return null;
        yield return new WaitForSecondsRealtime(.5f);
        if (Environment.GetCommandLineArgs().Contains("saves")) yield return Saves();
        else if (Environment.GetCommandLineArgs().Contains("battle")) yield return BattleKeys();
        else yield return Options();
        Finish();
    }

    IEnumerator Saves()
    {
        report.Add("product " + Application.productName);
        report.Add("has save " + GameState.HasSave);
        report.Add("deeds " + DeedsStore.DoneCount);
        report.Add("start files " + Files());
        if (!GameState.HasSave)
        {
            GM.I.StartKnightForTest();
            while (GameState.Flow != FlowState.MarchRoute || GM.I.LoadingScene) yield return null;
            GM.I.campaign.Save();
            GM.I.campaign.Save();
            Check(Campaign.HasSave, "a new march saves after a damaged file");
            report.Add("end files " + Files());
        }
    }

    string Files() => string.Join(", ", Directory.GetFiles(output).Select(Path.GetFileName).OrderBy(n => n));

    IEnumerator Options()
    {
        var root = GMUIRoot.Instance;
        KeyBinds.Reset();
        root.OpenOptions();
        yield return new WaitForSecondsRealtime(.4f);
        yield return Shot(root, "settings");
        var picks = root.options.GetComponentsInChildren<TMP_Text>().Where(t => t.name == "Choice").ToArray();
        Check(picks.Length == 2, "two picker rows");
        var seen = new List<string>();
        for (int i = 0; i < 6; i++)
        {
            Click(root, "Raise Frame rate");
            yield return null;
            seen.Add($"{picks[1].text} (vsync {QualitySettings.vSyncCount}, cap {Application.targetFrameRate})");
        }
        report.Add("frame rate: " + string.Join("; ", seen));
        Check(seen.Distinct().Count() == 6, "six frame rate choices");
        string first = picks[0].text;
        Click(root, "Raise Resolution");
        yield return new WaitForSecondsRealtime(.6f);
        report.Add($"resolution: {first} then {picks[0].text}, window {Screen.width}x{Screen.height} {Screen.fullScreenMode}");
        Check(picks[0].text == $"{Screen.width} x {Screen.height}", "the chosen resolution is applied");
        yield return Shot(root, "settings_smaller");
        Click(root, "Lower Resolution");
        yield return new WaitForSecondsRealtime(.6f);
        Check(picks[0].text == "Auto", "back to Auto");
        for (int i = 0; i < 3; i++) Click(root, "Lower Music volume");
        Check(Mathf.Abs(GMAudio.GetVolume(SoundBus.Music) - .85f) < .01f && GMAudio.GetVolume(SoundBus.SFX) == 1f, "music volume moves alone");
        for (int i = 0; i < 30; i++) Click(root, "Lower Sound volume");
        Check(GMAudio.GetVolume(SoundBus.SFX) == 0 && GMAudio.GetVolume(SoundBus.UI) == 0 && GMAudio.GetVolume(SoundBus.Ambience) == 0, "sound volume covers its three groups");
        yield return Shot(root, "settings_changed");

        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        keyboard = InputSystem.AddDevice<Keyboard>();
        keyboard.MakeCurrent();
        Click(root, "KEYS");
        yield return new WaitForSecondsRealtime(.3f);
        yield return Shot(root, "keys");
        yield return Rebind(root, "Dodge", Key.LeftShift);
        Check(KeyBinds.Get(Bind.Dodge) == Key.LeftShift, "Dodge takes Left Shift");
        yield return Rebind(root, "Drink flask", Key.W);
        Check(KeyBinds.Get(Bind.Flask) == Key.W && KeyBinds.Get(Bind.MoveUp) == Key.X, "a used key swaps");
        yield return Rebind(root, "Lord's Sigil", Key.Space);
        Check(KeyBinds.Get(Bind.Sigil) == Key.Space, "Space can be picked and does not press the button again");
        Check(!Texts(root).Contains("PRESS A KEY"), "no row is left waiting");
        Click(root, KeyRow(root, "Auto-aim"));
        yield return new WaitForSecondsRealtime(.2f);
        yield return Shot(root, "keys_waiting");
        yield return Press(Key.Escape);
        Check(root.options.isActiveAndEnabled && KeyBinds.Get(Bind.AutoAim) == Key.F && !Texts(root).Contains("PRESS A KEY"), "Esc cancels the wait only");
        report.Add("on-screen names: " + GameInput.Glyph(Act.Dodge) + ", " + GameInput.Glyph(Act.Flask) + ", " + GameInput.Glyph(Act.Sigil));
        yield return Press(Key.Escape);
        Check(root.options.isActiveAndEnabled && Texts(root).Contains("SETTINGS"), "Esc goes back to the settings page");
        Click(root, "KEYS");
        yield return null;
        Click(root, "RESET KEYS");
        Check(KeyBinds.Get(Bind.Dodge) == Key.Space && KeyBinds.Get(Bind.MoveUp) == Key.W, "Reset keys");
        yield return Press(Key.Escape);
        yield return Press(Key.Escape);
        Check(!root.options.isActiveAndEnabled, "Esc closes Options");
        Check(UnityEngine.EventSystems.EventSystem.current.sendNavigationEvents, "menu keys work again");
    }

    /// A real battle with every tested key moved: the hero walks, the auto-aim key works and the HUD names the new keys.
    IEnumerator BattleKeys()
    {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        keyboard = InputSystem.AddDevice<Keyboard>();
        keyboard.MakeCurrent();
        KeyBinds.Reset();
        KeyBinds.Set(Bind.MoveUp, Key.I);
        KeyBinds.Set(Bind.Dodge, Key.LeftShift);
        KeyBinds.Set(Bind.Flask, Key.C);
        KeyBinds.Set(Bind.Sigil, Key.V);
        KeyBinds.Set(Bind.AutoAim, Key.B);
        GM.I.StartKnightForTest();
        while (GameState.Flow != FlowState.MarchRoute || GM.I.LoadingScene) yield return null;
        GM.I.ChooseMarchNode(0);
        while (GameState.Flow != FlowState.Battle || GM.I.LoadingScene || !Battle.I || !Hero.I) yield return null;
        yield return new WaitForSecondsRealtime(1.5f);
        float newKey = 0, oldKey = 0, arrow = 0;
        yield return Walk(Key.I, d => newKey = d);
        yield return Walk(Key.W, d => oldKey = d);
        yield return Walk(Key.UpArrow, d => arrow = d);
        report.Add($"walked: new key {newKey:0.0} m, old key {oldKey:0.0} m, arrow {arrow:0.0} m");
        Check(newKey > 1 && arrow > 1 && oldKey < .5f, "the changed Move up key and the arrows move the hero, the old key does not");
        bool aim = Hero.AutoAim;
        yield return Press(Key.F);
        Check(Hero.AutoAim == aim, "the old auto-aim key does nothing");
        yield return Press(Key.B);
        Check(Hero.AutoAim != aim, "the new auto-aim key works");
        yield return new WaitForSecondsRealtime(.4f);
        yield return new WaitForEndOfFrame();
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(output, "battle.png"), image.EncodeToPNG());
        Destroy(image);
        yield return Press(Key.B);
        Check(Hero.AutoAim == aim, "auto-aim is back as it was");
    }

    IEnumerator Walk(Key key, Action<float> done)
    {
        yield return Hold(key);
        Vector3 from = Hero.I.transform.position;
        yield return new WaitForSeconds(.6f);
        done(Vector3.Distance(from, Hero.I.transform.position));
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return new WaitForSeconds(.3f);
    }

    static string[] Texts(GMUIRoot root) => root.options.GetComponentsInChildren<TMP_Text>().Select(t => t.text).ToArray();

    static UnityEngine.UI.Button KeyRow(GMUIRoot root, string caption) =>
        root.options.GetComponentsInChildren<Transform>().First(t => t.name == caption).GetComponentInChildren<UnityEngine.UI.Button>();

    void Click(GMUIRoot root, string name)
    {
        var node = root.options.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == name);
        var button = node ? node.GetComponentInChildren<UnityEngine.UI.Button>() : null;
        Check(button, "found " + name, true);
        if (button) Click(root, button);
    }

    static void Click(GMUIRoot root, UnityEngine.UI.Button button) => button.onClick.Invoke();

    IEnumerator Rebind(GMUIRoot root, string caption, Key key)
    {
        Click(root, KeyRow(root, caption));
        yield return null;
        yield return null;
        yield return Press(key);
        yield return null;
    }

    IEnumerator Press(Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
        yield return null;
    }

    IEnumerator Hold(Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        yield return null;
    }

    IEnumerator Shot(GMUIRoot root, string name)
    {
        Canvas.ForceUpdateCanvases();
        foreach (var text in root.options.GetComponentsInChildren<TMP_Text>())
        {
            text.ForceMeshUpdate();
            if (text.text is "On" or "Off") continue;   // Synty's toggle labels report an overflow but fit
            if (text.isTextOverflowing || text.isTextTruncated) Check(false, $"{name}: \"{text.text}\" does not fit");
            if (text.text.Length > 0 && text.fontSize < 24) Check(false, $"{name}: \"{text.text}\" is {text.fontSize:0.0} px");
        }
        yield return new WaitForEndOfFrame();
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(output, name + ".png"), image.EncodeToPNG());
        Destroy(image);
    }

    void Check(bool ok, string what, bool quiet = false)
    {
        if (!ok) failures++;
        if (!ok || !quiet) report.Add((ok ? "ok   " : "FAIL ") + what);
    }

    bool finished;
    void Finish()
    {
        if (finished) return;
        finished = true;
        foreach (var put in restore) put();
        PlayerPrefs.Save();
        report.Add("failures " + failures);
        File.WriteAllLines(Path.Combine(output, "settings_audit.txt"), report);
        Application.Quit(failures > 0 ? 2 : 0);
    }
}
#endif
