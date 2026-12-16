#if GM_SANDBOX
using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Gravemarch.FX;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        internal const string RuneTestFlag = "-sandboxrunetest";
        internal const string StillWinterSnowScene = "Battle_Rimewatch";
        bool runeTest, stillWinterAudition, runeRootHandledEscape;
        GMUIRoot sandboxRuneRoot;

        bool UpdateRuneControls()
        {
            var keyboard = Keyboard.current;
            if (sandboxRuneRoot)
            {
                if (keyboard != null && keyboard.uKey.wasPressedThisFrame)
                    sandboxRuneRoot.CloseOverlays();
                if (!sandboxRuneRoot.RunesOpen) CloseSandboxRunes();
                else if (keyboard != null && keyboard.jKey.wasPressedThisFrame) GrantRandomRune();
                return true;
            }

            if (keyboard == null || GameState.Flow != FlowState.Battle ||
                RunningFxTest || animTest != null || lookTest || moveTest || hordeTest != null || selfTest != null)
                return false;
            if (keyboard.jKey.wasPressedThisFrame) GrantRandomRune();
            return keyboard.uKey.wasPressedThisFrame && OpenSandboxRunes();
        }

        void GrantRandomRune()
        {
            var available = RuneBook.All.Where(rune => !RuneBook.Owns(rune.Id)).ToArray();
            if (available.Length == 0) return;
            var rune = available[UnityEngine.Random.Range(0, available.Length)];
            if (RuneBook.Grant(rune.Id)) status = $"{rune.Name} added to the rune pouch";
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

        internal static IEnumerator RunRuneTestSteps(IEnumerator steps, string stage, bool chill = false)
        {
            using var cleanup = steps as IDisposable;
            while (true)
            {
                object wait;
                try
                {
                    if (!steps.MoveNext()) yield break;
                    wait = steps.Current;
                }
                catch (Exception error)
                {
                    if (chill) Debug.LogError($"[ChillTest] ERROR {stage}: {error}");
                    else ReportRuneTestError(stage, error);
                    yield break;
                }
                yield return wait;
            }
        }

        static void ReportRuneTestError(string stage, Exception error) =>
            Debug.LogError($"[RuneTest] ERROR {stage}: {error}");

        IEnumerator RunRuneTest(string[] args)
        {
            if (chillTest)
            {
                yield return null;
                BeginChillTest();
                yield break;
            }
            if (args.Contains("-stillwinter", StringComparer.OrdinalIgnoreCase))
            {
                yield return null;
                AuditionStillWinter(args);
                yield break;
            }

            var folder = Path.Combine(SaveFolder, "runetest");
            var audit = new List<string> { "RUNES layout audit. Padding is 16 px at 1080p and scales with the tab." };
            int exitCode = 0, images = 0, violations = 0;
            Application.runInBackground = true;
            float previousDelta = Time.captureDeltaTime;
            Time.captureFramerate = 60;
            try
            {
                Directory.CreateDirectory(folder);
                using var frames = RuneTestFrames(folder, () => images++, count => violations += count, audit).GetEnumerator();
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
                        ReportRuneTestError("capturing the layout audit", error);
                        audit.Add("CAPTURE FAILED: " + error.Message);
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

            const int expected = 50; // Thirteen Runes states at each size, plus 24 battle glow shots.
            if (images != expected) audit.Add($"INCOMPLETE: Captured {images}/{expected} images.");
            audit.Add($"VIOLATIONS: {violations}");
            File.WriteAllLines(Path.Combine(folder, "layout-audit.txt"), audit);
            Debug.Log($"[RuneTest] Captured {images}/{expected} images under save/runetest.");
            Debug.Log($"[RuneTest] Layout audit VIOLATIONS: {violations}");
            Application.Quit(exitCode != 0 || images != expected || violations != 0 ? 1 : 0);
        }

        void AuditionStillWinter(string[] args)
        {
            RuneEffects.RequireStillWinterArt();
            var hero = Hero.I;
            if (!hero || !battle || GameState.Flow != FlowState.Battle)
                throw new InvalidOperationException("Still Winter requires an active hero and battle.");

            battle.ClearSandboxFoes();
            hero.autopilot = false;
            hero.intent.Clear();
            RuneBook.Grant(RuneHooks.StillWinter);
            if (!RuneBook.Has(RuneHooks.StillWinter) && !RuneBook.Place(RuneHooks.StillWinter, 0))
                throw new InvalidOperationException("Could not socket Still Winter for the sandbox audition.");

            int foes = args.Contains("-stillwinter-crowd", StringComparer.OrdinalIgnoreCase)
                ? battle.SpawnStillWinterCrowd() : 0;
            stillWinterAudition = true;
            Debug.Log($"[RuneTest] Still Winter, {SceneManager.GetActiveScene().name}, {foes} foes. Stand still, then move to melt the ice.");
        }

        void TickStillWinterAudition(Hero hero)
        {
            if (!stillWinterAudition || Time.deltaTime <= 0f || GameState.Flow != FlowState.Battle) return;
            try
            {
                // Manual sandbox play skips Abilities.Tick. Advance the rune hook after Hero.Update records motion.
                Forks.RaiseTicked(hero, Time.deltaTime);
            }
            catch (Exception error)
            {
                stillWinterAudition = false;
                ReportRuneTestError("updating Still Winter", error);
            }
        }

        IEnumerable<WaitForEndOfFrame> RuneTestFrames(string folder, Action captured, Action<int> audited, ICollection<string> audit)
        {
            const int shotWidth = 1920, shotHeight = 1080;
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
                GM.I.campaign.Runes.Restore(null, null);
                if (!OpenSandboxRunes()) throw new InvalidOperationException("Could not open the Runes tab.");
                var tab = sandboxRuneRoot.GetComponentInChildren<GMRunesScreen>();
                if (!tab) throw new InvalidOperationException("The arena did not open the editable Runes tab.");
                foreach (var frame in Settle()) yield return frame;
                CaptureTab(width, height, "empty");
                tab.TestPointSocket(false);
                yield return end;
                CaptureTab(width, height, "empty_socket_tooltip");
                tab.TestClearPoint();

                var frost = RuneBook.Find("stillwinter");
                var hex = RuneBook.Find("firstblow");
                var blood = RuneBook.Find("redpact");
                foreach (var rune in new[] { frost, hex, blood, RuneBook.Find("marrowcrown") })
                    RuneBook.Grant(rune.Id);
                yield return end;
                CaptureTab(width, height, "pouch");
                if (!RuneBook.Socket(frost, 0)) throw new InvalidOperationException("Could not set the hilt rune.");
                foreach (var frame in Settle()) yield return frame;
                CaptureTab(width, height, "hilt");
                if (!RuneBook.Socket(hex, 1)) throw new InvalidOperationException("Could not set the tip rune.");
                foreach (var frame in Settle()) yield return frame;
                CaptureTab(width, height, "both");
                tab.TestPointSocket(true);
                yield return end;
                CaptureTab(width, height, "equipped_socket_tooltip");

                tab.TestPoint(blood);
                foreach (var frame in Settle()) yield return frame;
                if (!tab.TestShowingPreview || RuneBook.Socketed(0) != frost || RuneBook.Socketed(1) != hex)
                    throw new InvalidOperationException("Hover did not preview without changing the socketed runes.");
                CaptureTab(width, height, "preview");
                tab.TestLongNames();
                yield return end;
                CaptureTab(width, height, "long_names");
                tab.TestClearPoint();
                tab.TestHold(blood);
                foreach (var frame in Settle()) yield return frame;
                if (!tab.TestShowingPreview || RuneBook.Available(blood) != 1)
                    throw new InvalidOperationException("Holding a rune removed it from the pouch.");
                CaptureTab(width, height, "held");
                tab.TestRelease();

                tab.TestHold(blood);
                tab.TestSeat(true);
                foreach (var frame in Settle(.46f)) yield return frame;
                if (RuneBook.Socketed(0) != frost || RuneBook.Socketed(1) != blood || RuneBook.Available(hex) != 1)
                    throw new InvalidOperationException("Replacing the tip must return its rune and preserve the hilt.");
                CaptureTab(width, height, "replaced_tip");
                foreach (var rune in RuneBook.All)
                    RuneBook.Grant(rune.Id);
                tab.TestClearPoint();
                yield return end;
                CaptureTab(width, height, "full_pouch");
                var root = sandboxRuneRoot;
                CloseSandboxRunes();
                yield return end;

                // Use the normal pause navigation to exercise the embedded, read-only layout.
                GameRequests.Pause?.Invoke();
                sandboxRuneRoot = root;
                runeRootHandledEscape = root.handleEscape;
                root.gameObject.SetActive(true);
                root.Apply(GameState.Flow);
                yield return end;
                if (!root.pause || !root.pause.isActiveAndEnabled)
                    throw new InvalidOperationException("The pause RUNES tab was not available.");
                root.pause.SelectTab(3);
                foreach (var frame in Settle()) yield return frame;
                CaptureTab(width, height, "pause_read_only");
                CloseSandboxRunes();
                yield return end;
            }

            foreach (var frame in Resize(shotWidth, shotHeight)) yield return frame;
            GM.I.campaign.Runes.Restore(null, null);
            var domains = new[] { Domain.Frost, Domain.Hex, Domain.Blood, Domain.Bone };
            var stones = new DomainRune[domains.Length];
            for (int i = 0; i < domains.Length; i++)
            {
                stones[i] = RuneBook.OfDomain(domains[i]).First();
                foreach (var rune in RuneBook.OfDomain(domains[i])) RuneBook.Grant(rune.Id);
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
                var tip = i == j ? RuneBook.OfDomain(domains[j]).Last() : stones[j];
                if (!RuneBook.Socket(stones[i], 0) || !RuneBook.Socket(tip, 1))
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

            IEnumerable<WaitForEndOfFrame> Settle(float seconds = .20f)
            {
                // The sword transitions use real time, even when the capture framerate is fixed.
                float until = Time.unscaledTime + seconds;
                do { yield return end; } while (Time.unscaledTime < until);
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
                if (!tab || !tab.isActiveAndEnabled)
                    throw new InvalidOperationException($"Could not audit the visible Runes tab in {state} at {width}x{height}.");
                audited(tab.AuditLayout(width, height, state, audit));
                string path = Path.Combine(folder, $"runes_{width}x{height}_{state}.png");
                if (Application.isBatchMode)
                {
                    CaptureRuneCanvas(sandboxRuneRoot.canvas, height, path);
                    captured();
                    return;
                }

                var shot = ScreenCapture.CaptureScreenshotAsTexture();
                if (!shot) throw new IOException("Could not capture the Runes tab.");
                try
                {
                    if (shot.width != width || shot.height != height)
                        throw new IOException($"The Runes tab rendered at {shot.width}x{shot.height}.");
                    File.WriteAllBytes(path, shot.EncodeToPNG());
                    captured();
                }
                finally { Destroy(shot); }
            }
        }

        static void CaptureRuneCanvas(Canvas canvas, int height, string path)
        {
            // A batch player has no backbuffer to read. Project its live canvas into a capture camera.
            var rect = (RectTransform)canvas.transform;
            var mode = canvas.renderMode;
            var camera = canvas.worldCamera;
            var size = rect.rect.size;
            var sizeDelta = rect.sizeDelta;
            var position = rect.localPosition;
            var rotation = rect.localRotation;
            var scale = rect.localScale;
            var view = new GameObject("RUNES capture camera").AddComponent<Camera>();
            view.enabled = false;
            using var capture = new CameraCapture();
            try
            {
                var stage = new Vector3(0, -5000, 0);
                view.transform.position = stage + Vector3.back * 10;
                view.cullingMask = 1 << canvas.gameObject.layer;
                view.clearFlags = CameraClearFlags.SolidColor;
                view.backgroundColor = new Color32(13, 14, 17, 255);
                view.orthographic = true;
                view.orthographicSize = height * .5f;
                view.farClipPlane = 50;
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.worldCamera = view;
                rect.sizeDelta = size;
                // Preserve the live canvas pivot while centering the rect in the capture.
                rect.localScale = Vector3.one * (height / size.y);
                rect.SetPositionAndRotation(stage - (Vector3)rect.rect.center * rect.localScale.x, Quaternion.identity);
                Canvas.ForceUpdateCanvases();
                foreach (var preview in Camera.allCameras)
                    if (preview.targetTexture && preview.targetTexture.name == "Runes sword")
                        RenderPipeline.SubmitRenderRequest(preview,
                            new UniversalRenderPipeline.SingleCameraRequest { destination = preview.targetTexture });
                capture.Write(view, path);
            }
            finally
            {
                canvas.renderMode = mode;
                canvas.worldCamera = camera;
                rect.sizeDelta = sizeDelta;
                rect.localPosition = position;
                rect.localRotation = rotation;
                rect.localScale = scale;
                Destroy(view.gameObject);
                Canvas.ForceUpdateCanvases();
            }
        }
    }

    public partial class Battle
    {
        internal int SpawnStillWinterCrowd()
        {
            const int target = 120, candidates = 360;
            var origin = Hero.I.transform.position;
            var occupied = new List<Vector3>(target);
            for (int i = 0; i < 2 * candidates && occupied.Count < target; i++)
            {
                // Fill close to the hero first, then use a wider band if obstacles limit placement.
                bool near = i < candidates;
                float fraction = i % candidates / (candidates - 1f);
                float distance = Mathf.Sqrt(near ? Mathf.Lerp(1.65f * 1.65f, 81f, fraction) :
                    Mathf.Lerp(81f, 324f, fraction));
                var offset = Quaternion.Euler(0f, i * 137.508f, 0f) * Vector3.forward * distance;
                if (!SandboxSpot(origin + offset, out var at) ||
                    occupied.Exists(other => Flat(other - at).sqrMagnitude < .72f * .72f)) continue;
                var foe = horde.Spawn(kHorde, at, Look(at), false, HpMul(), DmgMul());
                if (!foe) continue;
                foe.held = true;
                occupied.Add(at);
            }
            if (occupied.Count != target)
                Debug.LogError($"[RuneTest] ERROR Still Winter crowd placed {occupied.Count}/{target} foes.");
            return occupied.Count;
        }
    }
}
#endif
