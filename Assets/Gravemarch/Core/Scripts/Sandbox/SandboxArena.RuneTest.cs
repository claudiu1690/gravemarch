#if GM_SANDBOX
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Gravemarch.FX;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        bool runeTest, runeRootHandledEscape;
        GMUIRoot sandboxRuneRoot;

        bool UpdateRuneControls()
        {
            var keyboard = Keyboard.current;
            if (sandboxRuneRoot)
            {
                if (keyboard != null && keyboard.uKey.wasPressedThisFrame)
                    sandboxRuneRoot.CloseOverlays();
                if (!sandboxRuneRoot.RunesOpen) CloseSandboxRunes();
                else if (keyboard != null && keyboard.jKey.wasPressedThisFrame) GrantSandboxRune();
                return true;
            }

            if (keyboard == null || GameState.Flow != FlowState.Battle ||
                RunningFxTest || animTest != null || lookTest || moveTest || hordeTest != null || selfTest != null)
                return false;
            if (keyboard.jKey.wasPressedThisFrame) GrantSandboxRune();
            return keyboard.uKey.wasPressedThisFrame && OpenSandboxRunes();
        }

        void GrantSandboxRune()
        {
            var rune = RuneBook.GrantSandboxRune();
            status = $"{rune.Name} added to the rune pouch";
        }

        bool OpenSandboxRunes()
        {
            var root = GMUIRoot.Instance;
            if (!root) return false;
            GameRequests.Pause?.Invoke();
            if (GameState.Flow != FlowState.Paused) return false;

            sandboxRuneRoot = root;
            runeRootHandledEscape = root.handleEscape;
            root.handleEscape = false;
            root.gameObject.SetActive(true);
            root.OpenRunes();
            return true;
        }

        void CloseSandboxRunes()
        {
            var root = sandboxRuneRoot;
            sandboxRuneRoot = null;
            if (root)
            {
                root.CloseOverlays();
                root.gameObject.SetActive(false);
                root.handleEscape = runeRootHandledEscape;
            }
            GameRequests.Resume?.Invoke();
        }

        IEnumerator RunRuneTest()
        {
            Application.runInBackground = true;
            float previousDelta = Time.captureDeltaTime;
            Time.captureFramerate = 60;
            int exitCode = 0, images = 0;
            try
            {
                using var frames = RuneTestFrames(() => images++).GetEnumerator();
                while (true)
                {
                    object wait;
                    try
                    {
                        if (!frames.MoveNext()) break;
                        wait = frames.Current;
                    }
                    catch (Exception error)
                    {
                        Debug.LogException(error);
                        exitCode = 1;
                        break;
                    }
                    yield return wait;
                }
            }
            finally
            {
                if (sandboxRuneRoot) CloseSandboxRunes();
                Time.captureDeltaTime = previousDelta;
            }

            const int expected = 38;
            Debug.Log($"[RuneTest] Captured {images}/{expected} images under save/runetest.");
            Application.Quit(exitCode != 0 || images != expected ? 1 : 0);
        }

        IEnumerable<WaitForEndOfFrame> RuneTestFrames(Action captured)
        {
            const int shotWidth = 1920, shotHeight = 1080;
            var folder = Path.Combine(SaveFolder, "runetest");
            Directory.CreateDirectory(folder);
            battle.ClearSandboxFoes();
            var hero = Hero.I;
            if (!hero || !Hero.UseTypes || Weapons.Current != WeaponType.Greatsword)
                throw new InvalidOperationException("Rune test requires the Knight's greatsword.");
            if (StartKnightLookMode() && !ShowKnightLook(0))
                throw new InvalidOperationException("The first greatsword look could not be mounted.");
            var camera = CameraRig.I ? CameraRig.I.cam : null;
            if (!camera) throw new InvalidOperationException("Rune test requires the sandbox camera.");

            var home = hero.transform.position;
            var facing = hero.transform.rotation;
            hero.autopilot = true;
            hero.hasAimPoint = false;
            hero.intent.Clear();
            var end = new WaitForEndOfFrame();
            foreach (var (width, height) in new[] { (shotWidth, shotHeight), (1280, 720) })
            {
                foreach (var frame in Resize(width, height)) yield return frame;
                GM.I.campaign.Runes.Restore(null, null, null);
                if (!OpenSandboxRunes()) throw new InvalidOperationException("Could not open the Runes tab.");
                var tab = sandboxRuneRoot.GetComponentInChildren<GMRunesScreen>();
                if (!tab) throw new InvalidOperationException("The arena did not open the editable Runes tab.");
                for (int i = 0; i < 16; i++) yield return end;
                CaptureTab(width, height, "empty");

                var frost = RuneBook.GrantSandboxRune(Domain.Frost, RuneGrade.Greater);
                var hex = RuneBook.GrantSandboxRune(Domain.Hex, RuneGrade.Lesser);
                var blood = RuneBook.GrantSandboxRune(Domain.Blood, RuneGrade.Grand);
                RuneBook.GrantSandboxRune(Domain.Bone, RuneGrade.Greater);
                RuneBook.GrantSandboxRune(Domain.Bone, RuneGrade.Greater);
                yield return end;
                CaptureTab(width, height, "pouch");
                if (!RuneBook.Socket(frost, 0)) throw new InvalidOperationException("Could not set the hilt rune.");
                for (int i = 0; i < 16; i++) yield return end;
                CaptureTab(width, height, "hilt");
                if (!RuneBook.Socket(hex, 1)) throw new InvalidOperationException("Could not set the tip rune.");
                for (int i = 0; i < 16; i++) yield return end;
                CaptureTab(width, height, "both");

                tab.TestPoint(blood);
                for (int i = 0; i < 16; i++) yield return end;
                if (!tab.TestShowingPreview || RuneBook.Socketed(0) != frost || RuneBook.Socketed(1) != hex)
                    throw new InvalidOperationException("Hover did not preview without changing the socketed runes.");
                CaptureTab(width, height, "preview");
                tab.TestClearPoint();
                tab.TestHold(blood);
                for (int i = 0; i < 16; i++) yield return end;
                if (!tab.TestShowingPreview || RuneBook.Available(blood) != 1)
                    throw new InvalidOperationException("Holding a rune changed its pouch stack.");
                CaptureTab(width, height, "held");
                tab.TestRelease();

                int frostPoints = RuneBook.DomainPoints(Domain.Frost), hexPoints = RuneBook.DomainPoints(Domain.Hex);
                tab.TestSwap();
                for (int i = 0; i < 36; i++) yield return end;
                if (RuneBook.Socketed(0) != hex || RuneBook.Socketed(1) != frost ||
                    RuneBook.DomainPoints(Domain.Frost) != frostPoints || RuneBook.DomainPoints(Domain.Hex) != hexPoints)
                    throw new InvalidOperationException("The swap button must reverse the sockets and preserve their points.");
                CaptureTab(width, height, "swapped");
                CloseSandboxRunes();
                yield return end;
            }

            foreach (var frame in Resize(shotWidth, shotHeight)) yield return frame;
            GM.I.campaign.Runes.Restore(null, null, null);
            var domains = new[] { Domain.Frost, Domain.Hex, Domain.Blood, Domain.Bone };
            var stones = new DomainRune[domains.Length];
            for (int i = 0; i < domains.Length; i++)
            {
                stones[i] = RuneBook.GrantSandboxRune(domains[i], RuneGrade.Greater);
                RuneBook.GrantSandboxRune(domains[i], RuneGrade.Greater);
            }
            var pairs = new List<(int hilt, int tip)>();
            for (int i = 0; i < stones.Length; i++)
                for (int j = i; j < stones.Length; j++) pairs.Add((i, j));
            pairs.Add((1, 0)); // Hex / Frost
            pairs.Add((3, 2)); // Bone / Blood
            using var cameraCapture = new CameraCapture();
            foreach (var (i, j) in pairs)
            {
                string look = $"{stones[i].Domain}_{stones[j].Domain}";
                GameRequests.Pause?.Invoke();
                RuneBook.Unsocket(0);
                RuneBook.Unsocket(1);
                if (!RuneBook.Socket(stones[i], 0) || !RuneBook.Socket(stones[j], 1))
                    throw new InvalidOperationException("Could not equip " + look);
                GameRequests.Resume?.Invoke();

                hero.ResetLookTestPosition(home, facing);
                hero.intent.Clear();
                hero.intent.aim = facing * Vector3.forward;
                for (int frame = 0; frame < 33; frame++) yield return end;
                if (!GMFxWeaponHook.HasRuneGlow)
                    throw new InvalidOperationException("The blade glow is inactive for " + look);
                CaptureGlow(look + "_idle", 60f);

                hero.intent.heavy = true;
                double deadline = Time.realtimeSinceStartupAsDouble + 12;
                do
                {
                    yield return end;
                    hero.intent.heavy = false;
                    if (Time.realtimeSinceStartupAsDouble >= deadline)
                        throw new InvalidOperationException("The heavy swing timed out for " + look);
                } while (hero.state != Hero.State.Heavy || !hero.LookTestHeavyContact);
                // Give the existing sampled ribbon a few frames after contact to show its leading edge.
                for (int frame = 0; frame < 3; frame++) yield return end;
                if (hero.state != Hero.State.Heavy)
                    throw new InvalidOperationException("The heavy swing ended before capture for " + look);
                CaptureGlow(look + "_swing", 60f);

                deadline = Time.realtimeSinceStartupAsDouble + 12;
                while (hero.state == Hero.State.Heavy)
                {
                    yield return end;
                    if (Time.realtimeSinceStartupAsDouble >= deadline)
                        throw new InvalidOperationException("The Knight did not recover after " + look);
                }
            }

            IEnumerable<WaitForEndOfFrame> Resize(int width, int height)
            {
                Screen.SetResolution(width, height, FullScreenMode.Windowed);
                double deadline = Time.realtimeSinceStartupAsDouble + 12;
                do
                {
                    yield return end;
                    if (Time.realtimeSinceStartupAsDouble >= deadline)
                        throw new InvalidOperationException($"Could not set the Runes tab resolution to {width}x{height}.");
                } while (Screen.width != width || Screen.height != height);
                yield return end;
            }

            void CaptureGlow(string name, float yaw)
            {
                var tr = camera.transform;
                var position = tr.position;
                var rotation = tr.rotation;
                float fov = camera.fieldOfView;
                var centre = hero.transform.position + hero.transform.forward * .35f + Vector3.up * 1.05f;
                var eye = centre + Quaternion.Euler(0, yaw, 0) * hero.transform.forward * 4.35f + Vector3.up * .6f;
                try
                {
                    tr.SetPositionAndRotation(eye, Quaternion.LookRotation(centre - eye));
                    camera.fieldOfView = 41f;
                    cameraCapture.Write(camera, Path.Combine(folder, name.ToLowerInvariant() + ".png"));
                    captured();
                }
                finally
                {
                    camera.fieldOfView = fov;
                    tr.SetPositionAndRotation(position, rotation);
                }
            }

            void CaptureTab(int width, int height, string state)
            {
                var tab = sandboxRuneRoot.GetComponentInChildren<GMRunesScreen>();
                tab.TestFit(width, height);
                var shot = ScreenCapture.CaptureScreenshotAsTexture();
                if (!shot) throw new IOException("Could not capture the Runes tab.");
                try
                {
                    if (shot.width != width || shot.height != height)
                        throw new IOException($"The Runes tab rendered at {shot.width}x{shot.height}.");
                    File.WriteAllBytes(Path.Combine(folder, $"runes_{width}x{height}_{state}.png"), shot.EncodeToPNG());
                    captured();
                }
                finally { Destroy(shot); }
            }
        }
    }
}
#endif
