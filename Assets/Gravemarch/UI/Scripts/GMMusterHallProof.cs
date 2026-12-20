#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Gravemarch.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;

/// Debug players only: -hallproof <dir> walks the Muster Hall in the player and writes its proof into <dir>:
/// a shot per hero and unlocked look under step 1 (C6: the hall opens on step 1, GMHeroStep), hand / grip close-ups at
/// four moments of each idle loop (front and side), step 1's text-fit check at 1920x1080 and 1280x720, and a step 1
/// input test (1 / 2, arrows, the mouse on the hero cards and BACK, Escape, Enter into step 2 and MARCH) driven through
/// the Input System. Needs -savedir (the owner's save folder is never used). Exit code 0 = all passed.
public sealed class GMMusterHallProof : MonoBehaviour
{
    internal static bool Requested => Arg("-hallproof") != null;
    static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, name);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    string dir;
    readonly StringBuilder log = new();
    int failures;

    void Start()
    {
        dir = Path.GetFullPath(Arg("-hallproof"));
        Directory.CreateDirectory(dir);
        if (Campaign.SavePathOverride == null) { Fail("no -savedir: refusing to touch the real save folder"); Finish(); return; }
        StartCoroutine(Run());
    }

    void Note(string line) { log.AppendLine(line); Debug.Log("[HallProof] " + line); }
    void Fail(string line) { failures++; Note("FAIL " + line); }
    void Check(bool ok, string what) { if (ok) Note("ok   " + what); else Fail(what); }

    void Finish()
    {
        Note(failures == 0 ? "HALL PROOF PASS" : $"HALL PROOF FAILED ({failures})");
        File.WriteAllText(Path.Combine(dir, "hall_proof.txt"), log.ToString());
        Application.Quit(failures == 0 ? 0 : 1);
    }

    static GMMusterHall Hall => GM.I ? GM.I.HeroPicker : null;

    IEnumerator Until(Func<bool> done, string what, float timeout = 60f)
    {
        float end = Time.realtimeSinceStartup + timeout;
        while (!done() && Time.realtimeSinceStartup < end) yield return null;
        if (!done()) Fail("timeout: " + what);
    }

    IEnumerator OpenHall()
    {
        yield return Until(() => GameState.Flow == FlowState.Title && !GM.I.LoadingScene, "title");
        yield return new WaitForSecondsRealtime(1f);
        GameRequests.StartNewGame?.Invoke();
        yield return Until(() => Hall && Hall.Ready && GMHeroStep.Current && GMHeroStep.Current.Ready, "Muster Hall step 1 ready");
        yield return new WaitForSecondsRealtime(.6f);
    }

    IEnumerator Run()
    {
        Application.logMessageReceived += (text, trace, type) =>
        {
            if (type == LogType.Exception || type == LogType.Error && !text.StartsWith("[HallProof]")) { Fail("console " + type + ": " + text); }
        };
        yield return Resolution(1920, 1080);
        yield return OpenHall();
        if (!Hall) { Finish(); yield break; }
        Note("hall: " + Hall.Describe());
        Check(GMHeroStep.Current && GMHeroStep.Current.Shown, "the hall opens on step 1");
        bool hands = Arg("-hallhands") != "0";
        for (int hero = 0; hero < 2; hero++)
        {
            Hall.Choose(hero);
            yield return new WaitForSecondsRealtime(1f);
            Check(Hall.Chosen == hero, $"hero {hero} chosen");
            int open = GMMusterHall.Unlocked(Hall.WinsOf(hero));
            for (int look = 0; look <= open; look++)
            {
                Hall.SetLook(look);
                yield return new WaitForSecondsRealtime(1.2f);
                Check(Hall.LookOf(hero) == look, $"hero {hero} wears look {look} ({GMMusterHall.LookName(hero, look)})");
                yield return Capture($"hall_{(hero == 0 ? "knight" : "sorcerer")}_look{look}");
                if (hands) yield return Hands(hero, look);
            }
            Hall.SetLook(0);
            yield return new WaitForSecondsRealtime(.6f);
        }
        yield return SwitchStrip("switch_strip", false);
        yield return SwitchStrip("switch_strip_retarget", true);
        // Text fit at both sizes, both heroes.
        foreach (var (w, h) in new[] { (1280, 720), (1920, 1080) })
        {
            yield return Resolution(w, h);
            for (int hero = 0; hero < 2; hero++)
            {
                Hall.Choose(hero);
                yield return new WaitForSecondsRealtime(.9f);
                string failure = null;
                try { Hall.VerifyTextFit(); } catch (Exception e) { failure = e.Message; }
                Check(failure == null, $"text fit {w}x{h} hero {hero}" + (failure != null ? ": " + failure : ""));
                yield return Capture($"textfit_{w}x{h}_{(hero == 0 ? "knight" : "sorcerer")}");
            }
        }
        if (Arg("-hallinput") != "0") yield return InputTest();
        Finish();
    }

    IEnumerator Resolution(int w, int h)
    {
        Screen.SetResolution(w, h, FullScreenMode.Windowed);
        float end = Time.realtimeSinceStartup + 10f;
        while ((Screen.width != w || Screen.height != h) && Time.realtimeSinceStartup < end) yield return null;
        yield return new WaitForSecondsRealtime(.6f);
        Check(Screen.width == w && Screen.height == h, $"window {w}x{h} (is {Screen.width}x{Screen.height})");
    }

    IEnumerator Capture(string name)
    {
        yield return new WaitForEndOfFrame();
        var frame = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), frame.EncodeToPNG());
        Destroy(frame);
        Note("shot " + name);
    }

    /// A switch Knight-Marshal -> Sorcerer as a strip of frames (with retarget: back to the Knight-Marshal mid-glide).
    /// Each frame also logs the spotlight position, so a jump between frames shows in the numbers.
    Vector3 stripCamera;

    IEnumerator SwitchStrip(string name, bool retarget)
    {
        Hall.Choose(0);
        yield return new WaitForSecondsRealtime(1.5f);
        var frames = new List<Texture2D>();
        float startTime = Time.realtimeSinceStartup;
        Hall.Choose(1);
        float[] at = retarget ? new[] { 0f, .1f, .2f, .3f, .45f, .7f, 1f } : new[] { 0f, .1f, .2f, .3f, .45f, .7f };
        bool flipped = false;
        Vector3 lastSpot = Vector3.zero;
        foreach (float t in at)
        {
            while (Time.realtimeSinceStartup - startTime < t) yield return null;
            if (retarget && !flipped && t >= .2f) { Hall.Choose(0); flipped = true; }
            yield return new WaitForEndOfFrame();
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            var small = new Texture2D(frame.width / 3, frame.height / 3, TextureFormat.RGB24, false);
            for (int y = 0; y < small.height; y++) for (int x = 0; x < small.width; x++) small.SetPixel(x, y, frame.GetPixel(x * 3, y * 3));
            small.Apply(); Destroy(frame);
            frames.Add(small);
            var spot = GMMusterHallStage.Current ? GMMusterHallStage.Current.spotlight : null;
            Vector3 p = spot ? spot.transform.position : Vector3.zero;
            var camPos = Hall.HallCamera ? Hall.HallCamera.transform.position : Vector3.zero;
            Note($"{name} t={Time.realtimeSinceStartup - startTime:F2}s chosen {Hall.Chosen} light t {Hall.LightT:F2} spotlight x {p.x:F2} (moved {(p - lastSpot).magnitude * (frames.Count > 1 ? 100 : 0):F0} cm), camera {camPos.ToString("F2")}");
            if (frames.Count == 1) stripCamera = camPos;
            else Check((camPos - stripCamera).sqrMagnitude < 1e-6f, $"{name}: the camera holds still at t={t:F2}");
            lastSpot = p;
        }
        var strip = new Texture2D(frames[0].width, frames[0].height * frames.Count, TextureFormat.RGB24, false);
        for (int i = 0; i < frames.Count; i++) strip.SetPixels(0, frames[0].height * (frames.Count - 1 - i), frames[0].width, frames[0].height, frames[i].GetPixels());
        strip.Apply();
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), strip.EncodeToPNG());
        foreach (var f in frames) Destroy(f); Destroy(strip);
        Check(Hall.Chosen == (retarget ? 0 : 1), name + ": the choice landed");
        yield return new WaitForSecondsRealtime(1f);
    }

    // ------------------------------------------------------------------ hands

    IEnumerator Hands(int hero, int look)
    {
        var body = Hall.BodyOf(hero);
        var clip = Library.AnimClip(hero == 0 ? "l_idle" : "s_idle_cast");
        float loop = clip ? clip.length : 2f;
        var shotCam = new GameObject("Hall proof close-up").AddComponent<Camera>();
        shotCam.enabled = false; shotCam.fieldOfView = 30; shotCam.nearClipPlane = .02f; shotCam.farClipPlane = 40;
        shotCam.clearFlags = CameraClearFlags.SolidColor; shotCam.backgroundColor = new Color(.02f, .014f, .011f);
        shotCam.cullingMask = ~(1 << 5);
        var data = shotCam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var check = new GameObject("Hall proof check light").AddComponent<Light>();
        check.type = LightType.Point; check.intensity = 3f; check.range = 3f; check.color = Color.white; check.shadows = LightShadows.None;
        const int tw = 640, th = 480;
        var tiles = new List<Texture2D>();
        var rt = new RenderTexture(tw, th, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        try
        {
            for (int moment = 0; moment < 4; moment++)
            {
                yield return new WaitForSecondsRealtime(loop / 4f);
                yield return new WaitForEndOfFrame();
                Transform root = body.transform;
                Vector3 fwd = root.forward, right = root.right;
                Vector3 rh = body.rightHand.position, lh = body.leftHand.position;
                Vector3 target = hero == 0 ? (rh + lh) / 2 : rh;
                check.transform.position = target + fwd * 1.1f + Vector3.up * .5f;
                tiles.Add(Render(shotCam, rt, target, target + fwd * 1.25f + Vector3.up * .12f));
                tiles.Add(Render(shotCam, rt, target, target + right * 1.25f + fwd * .15f + Vector3.up * .1f));
                tiles.Add(Render(shotCam, rt, target, target - right * 1.25f + fwd * .15f + Vector3.up * .1f));
                if (hero == 0)
                {
                    float gap = Vector3.Distance(rh, lh);
                    var held = body.Held ? body.Held.transform : null;
                    float off = held ? DistanceToAxis(lh, held.position, held.up) : -1;
                    Note($"knight look {look} moment {moment}: hands {gap * 100:F1} cm apart, left hand {off * 100:F1} cm from the blade axis, two-hand solve error {TwoHandGrip.LastError * 100:F1} cm");
                    Check(gap < .32f && TwoHandGrip.LastError < .03f, $"knight look {look} moment {moment}: both hands on the grip");
                }
                else
                {
                    var held = body.Held ? body.Held.transform : null;
                    float off = held ? DistanceToAxis(rh, held.position, held.up) : -1;
                    Note($"sorcerer look {look} moment {moment}: right hand {off * 100:F1} cm from the staff axis");
                    Check(off >= 0 && off < .09f, $"sorcerer look {look} moment {moment}: staff in hand");
                    var fire = Hall.HandFire;
                    float fromHand = fire ? Vector3.Distance(fire.transform.position, lh) : -1;
                    float tilt = fire ? Vector3.Angle(fire.transform.up, Vector3.up) : -1;
                    Note($"sorcerer look {look} moment {moment}: hand fire root {fromHand * 100:F1} cm from the left hand, tilt {tilt:F1} deg");
                    Check(fire && fire.activeInHierarchy && fromHand < .3f && tilt < 1f, $"sorcerer look {look} moment {moment}: fire held over the left hand");
                }
            }
            var sheet = new Texture2D(tw * 3, th * 4, TextureFormat.RGB24, false);
            for (int i = 0; i < tiles.Count; i++) sheet.SetPixels(tw * (i % 3), th * (3 - i / 3), tw, th, tiles[i].GetPixels());
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(dir, $"hands_{(hero == 0 ? "knight" : "sorcerer")}_look{look}.png"), sheet.EncodeToPNG());
            Destroy(sheet);
            Note($"hands sheet hero {hero} look {look}: rows = 4 moments across the idle loop ({loop:F2} s), columns = front, right side, left side");
        }
        finally
        {
            foreach (var t in tiles) Destroy(t);
            shotCam.targetTexture = null; rt.Release(); Destroy(rt);
            Destroy(shotCam.gameObject); Destroy(check.gameObject);
        }
    }

    static float DistanceToAxis(Vector3 p, Vector3 origin, Vector3 axis) =>
        Vector3.Cross(p - origin, axis.normalized).magnitude;

    static Texture2D Render(Camera cam, RenderTexture rt, Vector3 target, Vector3 from)
    {
        cam.transform.position = from; cam.transform.LookAt(target);
        cam.targetTexture = rt; cam.aspect = rt.width / (float)rt.height;
        cam.Render(); cam.Render();
        var active = RenderTexture.active; RenderTexture.active = rt;
        var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply();
        RenderTexture.active = active;
        cam.targetTexture = null;
        return t;
    }

    // ------------------------------------------------------------------ input (through the Input System)

    IEnumerator Key(Key key)
    {
        var kb = Keyboard.current;
        InputSystem.QueueStateEvent(kb, new KeyboardState(key));
        yield return null; yield return null;
        InputSystem.QueueStateEvent(kb, new KeyboardState());
        yield return new WaitForSecondsRealtime(.8f);
    }

    IEnumerator Click(Vector2 screen)
    {
        var mouse = Mouse.current;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = screen });
        yield return null; yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = screen }.WithButton(MouseButton.Left, true));
        yield return null; yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = screen });
        yield return new WaitForSecondsRealtime(.9f);
    }

    /// Moves the mouse onto `screen` the way a player does: several position updates over several frames, each with its
    /// delta (a lone position warp has no delta, and step 1 only takes mouse focus after a real move, C2).
    IEnumerator Hover(Vector2 screen)
    {
        var mouse = Mouse.current;
        Vector2 from = mouse.position.ReadValue();
        const int steps = 8;
        for (int i = 1; i <= steps; i++)
        {
            Vector2 at = Vector2.Lerp(from, screen, i / (float)steps);
            Vector2 prev = Vector2.Lerp(from, screen, (i - 1) / (float)steps);
            Vector2 delta = at - prev;
            if (delta.sqrMagnitude < 1f) delta = new Vector2(1, 0); // a still target: a small real wiggle
            InputSystem.QueueStateEvent(mouse, new MouseState { position = at, delta = delta });
            yield return null;
        }
        // The mouse comes to rest: zero delta, no button held. A queued state keeps its delta until the next event (a
        // real mouse's delta drops to zero on the next frame), so without this the mouse would look "moving" for ever and
        // the card under it would keep taking focus back from the keys.
        InputSystem.QueueStateEvent(mouse, new MouseState { position = screen });
        yield return null;
        yield return null;
        yield return new WaitForSecondsRealtime(.5f);
    }

    /// The centre of a step 1 cell ("back", "deeds", "hero0", "hero1") on the screen (overlay canvas: world = pixels).
    static Vector2 Centre(string key)
    {
        var t = GMHeroStep.Current ? GMHeroStep.Current.CellRect(key) : null;
        if (!t) return new Vector2(-1, -1);
        var c = new Vector3[4]; t.GetWorldCorners(c);
        return (c[0] + c[2]) / 2;
    }

    IEnumerator InputTest()
    {
        if (Keyboard.current == null || Mouse.current == null) { Fail("input test: no keyboard or mouse device"); yield break; }
        Hall.Choose(0);
        GMHeroStep.Current.FocusKey("hero0");
        yield return new WaitForSecondsRealtime(1f);
        yield return Key(UnityEngine.InputSystem.Key.Digit2); Check(Hall.Chosen == 1, "step 1: key 2 chooses the Sorcerer");
        yield return Key(UnityEngine.InputSystem.Key.Digit1); Check(Hall.Chosen == 0, "step 1: key 1 chooses the Knight-Marshal");
        yield return Key(UnityEngine.InputSystem.Key.RightArrow); Check(Hall.Chosen == 1, "step 1: right arrow chooses the Sorcerer");
        yield return Key(UnityEngine.InputSystem.Key.LeftArrow); Check(Hall.Chosen == 0, "step 1: left arrow chooses the Knight-Marshal");
        yield return Key(UnityEngine.InputSystem.Key.UpArrow); Check(GMHeroStep.Current.FocusedKey == "deeds", "step 1: up arrow goes to DEEDS");
        yield return Key(UnityEngine.InputSystem.Key.DownArrow); Check(GMHeroStep.Current.FocusedKey == "hero0", "step 1: down arrow returns to the hero");

        // The mouse: a hero card opens his step 2; Escape returns to step 1.
        yield return Hover(Centre("hero1"));
        Check(Hall.Chosen == 1, "mouse: hovering the Sorcerer card chooses him");
        yield return Click(Centre("hero1"));
        yield return Until(() => GMLoadoutScreen.Current && GMLoadoutScreen.Current.Ready, "step 2 opens", 30);
        Check(GMLoadoutScreen.Current && GMLoadoutScreen.Current.HeroIndex == 1, "mouse: clicking the Sorcerer card opens his step 2");
        yield return Key(UnityEngine.InputSystem.Key.Escape);
        yield return Until(() => !GMLoadoutScreen.Current && GMHeroStep.Current && GMHeroStep.Current.Shown, "Escape returns to step 1", 10);
        Check(!GMLoadoutScreen.Current && GMHeroStep.Current && GMHeroStep.Current.Shown, "Escape on step 2 returns to step 1");
        yield return Hover(Centre("hero0"));
        Check(Hall.Chosen == 0, "mouse: hovering the Knight-Marshal card chooses him");

        // Escape on step 1: the title.
        yield return Hover(new Vector2(Screen.width * .5f, Screen.height * .5f));
        yield return Key(UnityEngine.InputSystem.Key.Escape);
        yield return Until(() => GameState.Flow == FlowState.Title && !GM.I.LoadingScene && !Hall, "Escape returns to the title", 30);
        Check(GameState.Flow == FlowState.Title && !Hall, "Escape on step 1 returns to the title");
        yield return OpenHall();
        Check(Hall && Hall.Ready, "New Game opens the hall (step 1) again");
        yield return Click(Centre("back"));
        yield return Until(() => GameState.Flow == FlowState.Title && !GM.I.LoadingScene && !Hall, "BACK returns to the title", 30);
        Check(GameState.Flow == FlowState.Title && !Hall, "mouse: BACK returns to the title");

        // 2, Enter: the Sorcerer's step 2; Enter on his chosen card: MARCH.
        yield return OpenHall();
        yield return Hover(new Vector2(4, 4));
        yield return Key(UnityEngine.InputSystem.Key.Digit2);
        yield return Key(UnityEngine.InputSystem.Key.Enter);
        yield return Until(() => GMLoadoutScreen.Current && GMLoadoutScreen.Current.Ready, "Enter opens step 2", 30);
        Check(GMLoadoutScreen.Current && GMLoadoutScreen.Current.HeroIndex == 1, "Enter on the Sorcerer opens his step 2");
        yield return Key(UnityEngine.InputSystem.Key.Enter);
        yield return Until(() => GameState.Flow == FlowState.MarchRoute && !GM.I.LoadingScene, "Enter starts the march", 90);
        Check(GameState.Flow == FlowState.MarchRoute && SorcererCombat.IsSorcerer, "Enter in step 2 starts the Sorcerer's march");
    }
}
#endif
