#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Gravemarch.Core
{
    internal sealed class GMPauseAudit : MonoBehaviour
    {
        static bool installed;

        internal static void Ensure()
        {
            if (installed || !Environment.GetCommandLineArgs().Contains("-pauseaudit")) return;
            installed = true;
            string save = GMMapUi.Argument("-savedir");
            if (!GMMapShots.Isolated(save))
            {
                Debug.LogError("[PauseAudit] Supply a copy-local -savedir for the audit fixture.");
                Application.Quit(2);
                return;
            }
            var host = new GameObject("Pause layout audit");
            DontDestroyOnLoad(host);
            host.AddComponent<GMPauseAudit>();
        }

        readonly List<string> report = new();
        readonly WaitForEndOfFrame end = new();
        string output;
        int violations, width, height;
        float deadline;

        void Awake()
        {
            Application.runInBackground = true;
            deadline = Time.realtimeSinceStartup + 240;
            output = Directory.CreateDirectory(Path.Combine(GMMapUi.Argument("-savedir"), "pauseaudit")).FullName;
            report.Add("Pause layout audit. Rendered text uses a 16 px inset at 1920x1080, scaled at 1280x720.");
            Application.logMessageReceived += OnLog;
        }

        void OnDestroy() => Application.logMessageReceived -= OnLog;

        void OnLog(string line, string stack, LogType type)
        {
            if (type is not (LogType.Exception or LogType.Assert)) return;
            report.Add(line);
            Finish(violations + 1);
        }

        void Update()
        {
            if (Time.realtimeSinceStartup < deadline) return;
            report.Add("Timed out in " + GameState.Flow);
            Finish(violations + 1);
        }

        IEnumerator Start()
        {
            while (!GM.I || GM.I.LoadingScene || GameState.Flow != FlowState.Title || !GMUIRoot.Instance) yield return null;
            string save = Path.GetFullPath(GMMapUi.Argument("-savedir"));
            if (!string.Equals(Path.GetFullPath(Campaign.SavePath), Path.Combine(save, "gravemarch_save.json"),
                StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The audit save override is inactive.");
            GM.I.StartKnightForTest();
            while (GameState.Flow != FlowState.MarchRoute || GM.I.LoadingScene) yield return null;
            GM.I.ChooseMarchNode(0);
            while (GameState.Flow != FlowState.Battle || GM.I.LoadingScene || !Battle.I || !Hero.I) yield return null;
            yield return new WaitForSecondsRealtime(1.0f);
            GameRequests.Pause();
            yield return null;
            var root = GMUIRoot.Instance;
            var pause = root.pause;
            var campaign = GM.I.campaign;
            var build = campaign.build;

            var sizes = new[] { (1280, 720), (1920, 1080) };
            foreach (var size in sizes)
            {
                yield return Resize(size.Item1, size.Item2);
                for (int tab = 0; tab < GMPauseScreen.TabNames.Length; tab++)
                {
                    if (tab == GMPauseScreen.DeedsTab) continue; // the DEEDS page has its own audit (-deedsaudit)
                    pause.SelectTab(tab);
                    yield return Capture(pause, GMPauseScreen.TabNames[tab].ToLowerInvariant() + "_empty");
                }
            }

            // Use the real build, stats and rune views in the isolated campaign.
            build.level = GameState.Level = 6;
            foreach (string id in new[] { "rimesweep", "gravequake", "bonebreaker", "harvest", "markingthrust", "rendingflurry" })
            {
                var def = BuildData.Skill(id) ?? throw new InvalidOperationException("Unknown fixture skill " + id);
                build.skills.Add(new OwnedSkill { def = def });
            }
            Forks.DebugTake(build, "harvest", ForkSide.A, "secondturn");
            Forks.DebugTake(build, "cleave", ForkSide.B, "longreach", "breakingwave", "quickverdict", "last");
            foreach (string id in new[] { "vigour", "whetstone", "keeneye", "fervour", "leech" }) build.passives[id] = 1;
            Stats.PublishPassives();
            build.keystones.Add(BuildData.Keystones[0]);
            foreach (var rune in RuneBook.All)
            {
                campaign.Runes.Grant(rune);
            }
            campaign.Runes.Socket(RuneBook.Find("stillwinter"), 0);
            campaign.Runes.Socket(RuneBook.Find("blackdraught"), 1);
            GM.I.RefreshRunes();
            build.FillViews(GameState.Skills, true);
            if (GameState.Skills.Count < 6 || RuneBook.Socketed(1) != RuneBook.Find("blackdraught"))
                throw new InvalidOperationException("The pause audit fixture did not publish its skills and runes.");
            pause.Refresh();

            foreach (var size in sizes)
            {
                yield return Resize(size.Item1, size.Item2);
                var original = RuneBook.Socketed(1);
                campaign.Runes.Socket(RuneBook.Find("marrowcrown"), 1);
                GM.I.RefreshRunes();
                pause.SelectTab(3);
                yield return Capture(pause, "runes_bone");
                campaign.Runes.Socket(original, 1);
                GM.I.RefreshRunes();
                for (int tab = 0; tab < GMPauseScreen.TabNames.Length; tab++)
                {
                    if (tab == GMPauseScreen.DeedsTab) continue;
                    string name = GMPauseScreen.TabNames[tab].ToLowerInvariant();
                    pause.SelectTab(tab);
                    yield return Capture(pause, name);
                    pause.AuditHover(tab);
                    yield return Capture(pause, name + "_hover");
                }
                pause.OpenQuit();
                yield return Capture(pause, "quit");
                pause.CancelAuditDialog();
            }

            // Drive the real input path after captures. Let the next player update consume each press.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            pause.SelectTab(3);
            pause.AuditHover(3);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return end;
            Check(GameState.Flow == FlowState.Battle && pause.AuditFocusCleared, "Esc resume clears rune and belt highlights");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return end;
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.Start));
            yield return null;
            yield return end;
            Check(GameState.Flow == FlowState.Paused, "Start opens pause");
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return end;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit2));
            yield return null;
            yield return end;
            Check(pause.AuditTab == 1, "Keyboard selects STATS directly");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            yield return null;
            yield return end;
            Check(pause.AuditTab == 2, "E advances to DOMAINS");
            pause.AuditHover(2);
            root.OpenOptions();
            Check(pause.AuditFocusCleared, "Options clears the tab highlight");
            root.CloseOverlays();
            yield return end;
            Check(pause.AuditTab == 2, "Options returns to the same tab");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.RightShoulder));
            yield return null;
            yield return end;
            Check(pause.AuditTab == 3, "RB advances to RUNES");
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return end;
            // Deeds + Setups A5: the fifth tab opens the DEEDS page over the pause menu; Esc closes it and the menu
            // stays paused on the tab it was on.
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit5));
            yield return null;
            yield return end;
            Check(GMDeedsScreen.IsOpen && pause.AuditTab == 3, "Keyboard 5 opens the DEEDS page");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return end;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return end;
            Check(!GMDeedsScreen.IsOpen && GameState.Flow == FlowState.Paused && pause.AuditTab == 3,
                "Esc closes the DEEDS page and keeps the pause menu on RUNES");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return end;
            var hilt = RuneBook.Socketed(0);
            var tip = RuneBook.Socketed(1);
            pause.AuditHover(3);
            pause.AuditClickRune();
            Check(RuneBook.Socketed(0) == hilt && RuneBook.Socketed(1) == tip, "Pause rune clicks leave both sockets unchanged");
            pause.OpenQuit();
            Check(pause.AuditSafeChoice, "Quit dialog focuses Keep Playing");
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.East));
            yield return null;
            yield return end;
            Check(GameState.Flow == FlowState.Paused && !pause.AuditQuitOpen, "B chooses Keep Playing");
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return end;
            pause.SelectTab(0);
            pause.AuditHover(0);
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.East));
            yield return null;
            yield return end;
            Check(GameState.Flow == FlowState.Battle && pause.AuditFocusCleared, "B resume clears skill and belt highlights");
            InputSystem.QueueStateEvent(pad, new GamepadState());
            GameRequests.Pause();
            pause.SelectTab(1);
            pause.AuditHover(1);
            pause.AuditClickResume();
            yield return end;
            Check(GameState.Flow == FlowState.Battle && pause.AuditFocusCleared, "Resume button clears bonus and belt highlights");
            GameRequests.Pause();
            pause.OpenQuit();
            pause.AuditClickQuit();
            while (GameState.Flow != FlowState.Title || GM.I.LoadingScene) yield return null;
            Check(pause.AuditFocusCleared, "Confirm quit returns to title and drops focus");
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(pad);
            Finish(violations);
        }

        IEnumerator Resize(int w, int h)
        {
            width = w;
            height = h;
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            float giveUp = Time.realtimeSinceStartup + 12;
            do
            {
                yield return end;
                if (Time.realtimeSinceStartup > giveUp)
                    throw new InvalidOperationException($"Could not set player resolution to {width}x{height}.");
            } while (Screen.width != width || Screen.height != height);
            yield return end;
        }

        IEnumerator Capture(GMPauseScreen pause, string state)
        {
            yield return new WaitForSecondsRealtime(state is "domains" or "domains_empty" ? GMDomainBanner.CaptureDelay : .18f);
            yield return end;
            violations += pause.Audit(width, height, state, report);
            Texture2D frame = null;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                if (frame) Destroy(frame);
                frame = ScreenCapture.CaptureScreenshotAsTexture();
                if (frame && HasScene(frame)) break;
                yield return new WaitForSecondsRealtime(.35f);
                yield return end;
            }
            try
            {
                if (!frame || frame.width != width || frame.height != height || !HasScene(frame))
                    throw new InvalidOperationException($"No visible capture at {width}x{height}.");
                File.WriteAllBytes(Path.Combine(output, $"pause_{state}_{width}x{height}.png"), frame.EncodeToPNG());
                yield return GMMenuDressingAudit.Capture(pause.AuditWindow, frame, "pause_" + state, report,
                    failed => violations += failed);
            }
            finally { if (frame) Destroy(frame); }
        }

        static bool HasScene(Texture2D frame)
        {
            for (int x = 1; x < 8; x++)
                for (int y = 1; y < 8; y++)
                {
                    Color pixel = frame.GetPixel(frame.width * x / 8, frame.height * y / 8);
                    if (pixel.r > .03f || pixel.g > .03f || pixel.b > .03f) return true;
                }
            return false;
        }

        void Check(bool success, string label)
        {
            report.Add($"{(success ? "PASS" : "FAIL")} {label}");
            if (!success) violations++;
        }

        void Finish(int total)
        {
            if (!enabled) return;
            enabled = false;
            StopAllCoroutines();
            report.Add($"VIOLATIONS: {total}");
            File.WriteAllLines(Path.Combine(output, "pause_layout_audit.txt"), report);
            Debug.Log($"[PauseAudit] VIOLATIONS: {total}");
            Application.Quit(total == 0 ? 0 : 2);
        }
    }
}
#endif
