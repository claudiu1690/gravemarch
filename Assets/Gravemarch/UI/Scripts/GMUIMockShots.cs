#if GM_DEBUG || DEVELOPMENT_BUILD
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

internal sealed class GMUIMockShots : MonoBehaviour
{
    static string output, save;
    float deadline;
    int overflows;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Validate()
    {
        output = save = null;
        var args = Environment.GetCommandLineArgs();
        if (!args.Contains("-uimocks", StringComparer.OrdinalIgnoreCase)) return;
        try
        {
            bool explicitSave = args.Contains("-savedir", StringComparer.OrdinalIgnoreCase);
            save = explicitSave ? Path.GetFullPath(Argument("-savedir")) :
                Path.Combine(Path.GetTempPath(), "Gravemarch-UIMocks", Guid.NewGuid().ToString("N"));
            if (explicitSave && !GMMapShots.Isolated(save))
                throw new ArgumentException("Supply an isolated project-local -savedir, or omit it.");
            if (File.Exists(save) || Directory.Exists(save) && Directory.EnumerateFileSystemEntries(save).Any())
                throw new ArgumentException("The mock save directory must be new or empty.");
            Directory.CreateDirectory(save);
            Campaign.SavePathOverride = Path.Combine(save, "gravemarch_save.json");
            Gear.SavePathOverride = Path.Combine(save, "gravemarch_gear.json");
            output = Path.GetFullPath(Argument("-uimocks"));
        }
        catch (Exception e)
        {
            Debug.LogError("[UI mocks] " + e.Message);
            Environment.Exit(2);
        }

        string Argument(string flag)
        {
            int i = Array.FindIndex(args, a => a.Equals(flag, StringComparison.OrdinalIgnoreCase));
            if (i < 0 || i + 1 >= args.Length || args[i + 1].StartsWith("-") ||
                args.Count(a => a.Equals(flag, StringComparison.OrdinalIgnoreCase)) != 1)
                throw new ArgumentException("Supply one " + flag + " directory.");
            return args[i + 1];
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (output == null) return;
        var host = new GameObject("Your Build mock capture");
        DontDestroyOnLoad(host);
        host.AddComponent<GMUIMockShots>();
    }

    IEnumerator Start()
    {
        Application.runInBackground = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        deadline = Time.realtimeSinceStartup + 120;
        var tasks = new Stack<IEnumerator>();
        tasks.Push(Capture());
        try
        {
            while (tasks.Count > 0)
            {
                object next;
                try
                {
                    if (Time.realtimeSinceStartup > deadline)
                        throw new TimeoutException("Timed out in " + GameState.Flow);
                    var task = tasks.Peek();
                    if (!task.MoveNext())
                    {
                        (tasks.Pop() as IDisposable)?.Dispose();
                        continue;
                    }
                    next = task.Current;
                    if (next is IEnumerator nested) { tasks.Push(nested); continue; }
                }
                catch (Exception e)
                {
                    Debug.LogError("[UI mocks] " + e);
                    Application.Quit(2);
                    yield break;
                }
                yield return next;
            }
        }
        finally
        {
            while (tasks.Count > 0) (tasks.Pop() as IDisposable)?.Dispose();
            foreach (var thumb in thumbnails) Destroy(thumb);
        }
        Application.Quit(overflows == 0 && issues == 0 ? 0 : 1);
    }

    int issues;
    string log;
    GMPauseScreen pause;
    readonly List<Texture2D> thumbnails = new();

    static string OverflowReport(GMPauseScreen pause, string image, out int count)
    {
        count = 0;
        var offenders = new System.Text.StringBuilder();
        foreach (var label in pause.GetComponentsInChildren<TMP_Text>())
        {
            if (!label.isActiveAndEnabled || string.IsNullOrWhiteSpace(label.text)) continue;
            label.ForceMeshUpdate();
            var rendered = label.GetRenderedValues();
            var rect = label.rectTransform.rect;
            if (!label.isTextOverflowing && !label.isTextTruncated && rendered.x <= rect.width + 1 && rendered.y <= rect.height + 1)
                continue;

            count++;
            string reason = label.isTextTruncated ? "truncated" : $"rendered {rendered.x:F1} x {rendered.y:F1} in {rect.width:F1} x {rect.height:F1}";
            string words = label.text.Replace("\r", "").Replace("\n", " ");
            offenders.AppendLine($"  [{label.transform.parent.name}] {words} ({reason})");
        }
        return $"{image}: {count} overflowing labels\n{offenders}";
    }

    IEnumerator Capture()
    {
        while (!GM.I || GM.I.LoadingScene || GameState.Flow != FlowState.Title || !GMUIRoot.Instance) yield return null;
        if (!string.Equals(Path.GetFullPath(Campaign.SavePath), Path.Combine(save, "gravemarch_save.json"),
            StringComparison.OrdinalIgnoreCase) || !string.Equals(Path.GetFullPath(Gear.SavePathOverride),
            Path.Combine(save, "gravemarch_gear.json"), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The isolated campaign save override is inactive.");
        Directory.CreateDirectory(output);
        if (Screen.width != 1920 || Screen.height != 1080)
        {
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            while (Screen.width != 1920 || Screen.height != 1080) yield return null;
        }
        log = Path.Combine(output, "mocks.txt");
        File.WriteAllText(log, "Your Build at 1920 x 1080\n");
        foreach (string hero in new[] { "knight", "sorcerer" })
        {
            GM.I.StartHeroForTest(hero);
            while (GM.I.LoadingScene || GameState.Flow != FlowState.MarchRoute || !GM.I.MarchPage) yield return null;
            pause = GMUIRoot.Instance.pause;
            GM.I.MarchMapView.OpenBuild(3);
            if (!pause.RoadOpen) throw new InvalidOperationException("The road build window did not open.");
            foreach (var state in new[] { 4, 6, 7, 8 })
                yield return RuneFrames(hero, state);
            yield return VisitTabsAndClose();
            if (pause.RoadOpen) throw new InvalidOperationException("Escape did not close the road build window.");
            GM.I.ChooseMarchNode(0);
            while (GM.I.LoadingScene || GameState.Flow != FlowState.Battle || !Hero.I || !Battle.I) yield return null;
            yield return new WaitForSecondsRealtime(1);
            GameRequests.Pause();
            while (GameState.Flow != FlowState.Paused) yield return null;
            BattleFixture(hero);
            if (hero == "knight")
                for (int tab = 0; tab < GMPauseScreen.TabNames.Length; tab++)
                {
                    if (tab == GMPauseScreen.DeedsTab) continue; // the DEEDS page has its own captures (-deedsaudit)
                    pause.MockTab(tab);
                    yield return Frame(GMPauseScreen.TabNames[tab].ToLowerInvariant() + "_" + GMUITheme.LaunchPalette, tab == 2 ? GMDomainBanner.CaptureDelay : .4f);
                }
            foreach (var layout in new[] { GMUITheme.PathLayout.SideBySide, GMUITheme.PathLayout.Stacked })
            {
                GMUITheme.Paths = layout;
                string prefix = layout == GMUITheme.PathLayout.SideBySide ? "skills_A1_" : "skills_A2_";
                pause.MockTab(0);
                yield return Frame(prefix + hero);
                pause.MockTab(0, 2);
                yield return Frame(prefix + hero + "_chosen");
                pause.MockTab(0, 3);
                yield return Frame(prefix + hero + "_unchosen");
            }
            yield return CheckSkills(hero);
            foreach (var state in new[] { 1, 3, 5 })
                yield return RuneFrames(hero, state);
            yield return VisitTabsAndClose();
            if (GameState.Flow != FlowState.Battle) throw new InvalidOperationException("Escape did not resume the battle.");
            GameRequests.QuitToTitle();
            while (GM.I.LoadingScene || GameState.Flow != FlowState.Title) yield return null;
        }
        WriteSheet();
        File.AppendAllText(log, $"{thumbnails.Count} frames, {overflows} overflowing labels, {issues} audit violations.\n");
    }

    IEnumerator VisitTabsAndClose()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        // Digit5 opens the DEEDS page over the build window (the tab stays on RUNES); the first Escape closes the page,
        // the second closes the build window.
        var keys = new[] { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Escape, Key.Escape };
        try
        {
            for (int i = 0; i < keys.Length; i++)
            {
                var key = keys[i];
                yield return new WaitForEndOfFrame();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return null;
                yield return new WaitForEndOfFrame();
                if (key == Key.Digit5 && !GMDeedsScreen.IsOpen)
                    throw new InvalidOperationException("Build tab 5 did not open the DEEDS page");
                if (key == Key.Escape && i == 5 && GMDeedsScreen.IsOpen)
                    throw new InvalidOperationException("Escape did not close the DEEDS page");
                if (key != Key.Escape && key != Key.Digit5 && pause.AuditTab != i)
                    throw new InvalidOperationException("Build tab did not respond to " + key);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }
        }
        finally { InputSystem.RemoveDevice(keyboard); }
    }

    void BattleFixture(string hero)
    {
        var campaign = GM.I.campaign;
        var build = campaign.build;
        campaign.look.name = HeroKit.Current.name;
        build.level = GameState.Level = 7;
        build.skills.Clear();
        foreach (var id in hero == "knight" ? new[] { "harvest", "rimesweep", "gravequake", "markingthrust" } :
            new[] { "gravecircle", "hoarfrost", "witchmark", "glacierheart" })   // 16 Dec: show Glacier Heart's icon
            build.skills.Add(new OwnedSkill { def = BuildData.Skill(id) });
        build.skills[1].up[SkillTracks.Dmg] = Forks.Gate;
        build.skills[1].Relevel();
        Forks.DebugTake(build, build.skills[1].def.id, ForkSide.A);
        campaign.Runes.Restore(null, null);
        build.passives.Clear();
        foreach (var id in new[] { "vigour", "whetstone", "keeneye", "fervour", "leech" }) build.passives[id] = 1;
        foreach (string id in new[] { "stillwinter", "redpact", "blackdraught" })
            campaign.Runes.Grant(RuneBook.Find(id));
        campaign.Runes.Socket(RuneBook.Find("stillwinter"), 0);
        campaign.marchPoints.Clear();
        campaign.CreditMarchPoints(Domain.Frost, 4);
        campaign.CreditMarchPoints(Domain.Hex, 1);
        campaign.CreditMarchPoints(Domain.Bone, 2);
        GameState.DomainPoints = new(campaign.marchPoints);
        Stats.Points = new(campaign.marchPoints);
        Hero.I.Hp = GameState.Hp = 212;
        Hero.I.HpMax = GameState.HpMax = 320;
        Hero.I.Flasks = GameState.Flasks = 2;
        Hero.I.FlasksMax = GameState.FlasksMax = 3;
        Stats.PublishPassives();
        build.FillViews(GameState.Skills, true);
        GameState.HeroStats = Stats.HeroRows(Hero.I);
        if (GameState.Skills.Count != 4 || GameState.Skills[1].forkSide == 0 || GameState.Skills[1].upgradeCount != Forks.Gate + 1 ||
            GameState.Skills[0].forkSide != 0 || GameState.PassiveViews.Count + GameState.Keystones.Count != 5 ||
            !GameState.HeroStats.Any(row => row.label == "Life" && row.now == "212 / 320") ||
            !GameState.HeroStats.Any(row => row.label == "Flasks" && row.now == "2 / 3"))
            throw new InvalidOperationException("The sample build did not publish the requested skills, bonuses and vitals.");
        pause.Refresh();
    }

    IEnumerator RuneFrames(string hero, int state)
    {
        string[] owned = state switch
        {
            1 => Array.Empty<string>(),
            6 => new[] { "marrowcrown", "openwound" },
            5 => new[] { "marrowcrown", "openwound", "stillwinter", "redpact", "blackdraught" },
            8 => RuneBook.All.Select(rune => rune.Id).ToArray(),
            _ => new[] { "stillwinter", "redpact", "blackdraught" }
        };
        int set = state == 1 ? 0 : state is 5 or 6 or 8 ? 2 : 1;
        GM.I.campaign.Runes.Restore(owned.ToList(), owned.Take(set).ToArray());
        foreach (var layout in new[] { GMUITheme.PouchLayout.StoneStrip, GMUITheme.PouchLayout.NamePlates })
        {
            GMUITheme.Pouch = layout;
            pause.MockTab(3);
            if (state == 7) pause.MockRunes.MockPointRune("blackdraught");
            string suffix = hero == "knight" ? "" : "_sorcerer";
            string variant = layout == GMUITheme.PouchLayout.StoneStrip ? "B1" : "B2";
            string name = state == 1 ? (hero == "knight" ? "runes_state1" : "runes_state2_sorcerer")
                : $"runes_{variant}_state{state}{suffix}";
            yield return Frame(name);
            if (state == 6)
            {
                var page = pause.MockRunes;
                page.MockHoldFirstSocket();
                page.MockTargetSecondSocket();
                yield return Frame(name + "_swap");
                page.MockTargetPouch();
                yield return Frame(name + "_return");
                page.MockConfirmTarget();
                if (RuneBook.Socketed(0) != null || RuneBook.Available(RuneBook.Find(owned[0])) != 1)
                    throw new InvalidOperationException("The empty pouch drop target did not return the held rune.");
                GM.I.campaign.Runes.Restore(owned.ToList(), owned.Take(set).ToArray());
            }
            if (state == 1) break;
        }
    }

    IEnumerator CheckSkills(string hero)
    {
        var build = GM.I.campaign.build;
        var selectedSkills = build.skills.ToArray();
        foreach (var def in BuildData.Skills.Where(def => HeroKit.CanDeal(def) && def.id != HeroKit.Current.attackId))
        {
            build.skills.Clear();
            build.skills.Add(new OwnedSkill { def = def });
            build.FillViews(GameState.Skills, true);
            foreach (var layout in new[] { GMUITheme.PathLayout.SideBySide, GMUITheme.PathLayout.Stacked })
            {
                GMUITheme.Paths = layout;
                pause.MockTab(0, 1);
                yield return new WaitForEndOfFrame();
                Audit(hero + "_" + def.id + "_" + layout);
            }
        }
        var view = GameState.Skills[0];
        view.sideAName = view.sideBName = null;
        view.upgradeCount = view.upgradeSlots = 12;
        pause.MockTab(0, 1);
        yield return Frame("skills_" + hero + "_no_paths_12_pips");
        build.skills.Clear();
        build.skills.AddRange(selectedSkills);
        build.FillViews(GameState.Skills, true);
    }

    const string CommonWords = @"fork|empty socket|at rank|→|\b(?:pays|lines?)\b";
    static readonly System.Text.RegularExpressions.Regex KnightWords = Forbidden(@"staff|bolts?");
    static readonly System.Text.RegularExpressions.Regex SorcererWords = Forbidden(@"(?:great)?swords?|swings?|blades?");
    static System.Text.RegularExpressions.Regex Forbidden(string weapons) =>
        new(CommonWords + @"|\b(?:" + weapons + @")\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    void Audit(string name)
    {
        Canvas.ForceUpdateCanvases();
        var report = new List<string>();
        if (pause.AuditTab is 0 or 3)
        {
            issues += pause.Audit(1920, 1080, name, report);
            var forbidden = HeroKit.Current.ranged ? SorcererWords : KnightWords;
            foreach (var label in pause.GetComponentsInChildren<TMP_Text>())
            {
                if (!label.isActiveAndEnabled || string.IsNullOrWhiteSpace(label.text) ||
                    !forbidden.IsMatch(label.GetParsedText() ?? "")) continue;
                issues++;
                report.Add($"{name}: unexpected wording in {label.text}");
            }
        }
        File.AppendAllLines(log, report);
        File.AppendAllText(log, OverflowReport(pause, name, out int count));
        overflows += count;
    }

    IEnumerator Frame(string name, float settle = .4f)
    {
        deadline = Time.realtimeSinceStartup + 120;
        yield return new WaitForSecondsRealtime(settle);
        yield return new WaitForEndOfFrame();
        Audit(name);
        var frame = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            if (!frame || frame.width != 1920 || frame.height != 1080)
                throw new IOException("Incomplete frame for " + name);
            File.WriteAllBytes(Path.Combine(output, name + ".png"), frame.EncodeToPNG());
            var target = RenderTexture.GetTemporary(320, 180);
            var previous = RenderTexture.active;
            try
            {
                Graphics.Blit(frame, target);
                RenderTexture.active = target;
                var thumb = new Texture2D(320, 180, TextureFormat.RGB24, false);
                thumbnails.Add(thumb);
                thumb.ReadPixels(new Rect(0, 0, 320, 180), 0, 0);
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }
        finally { if (frame) Destroy(frame); }
    }

    void WriteSheet()
    {
        int rows = (thumbnails.Count + 3) / 4;
        var sheet = new Texture2D(1280, rows * 180, TextureFormat.RGB24, false);
        try
        {
            for (int i = 0; i < thumbnails.Count; i++)
                sheet.SetPixels(i % 4 * 320, (rows - 1 - i / 4) * 180, 320, 180, thumbnails[i].GetPixels());
            sheet.Apply(false);
            File.WriteAllBytes(Path.Combine(output, "contact_sheet.png"), sheet.EncodeToPNG());
        }
        finally { Destroy(sheet); }
    }
}
#endif
