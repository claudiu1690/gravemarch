using System;
using System.Collections;
using System.IO;
using System.Linq;
using Gravemarch.FX;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        internal static readonly bool EnrageShots = HasArg("-enrageshots") && Arg("-autotest") != null;

        IEnumerator CaptureEnrageShots()
        {
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            bool oldManual = Hero.Manual, oldInvulnerable = Hero.ClipInvulnerable, oldAbilities = Abilities.On;
            int oldRate = Time.captureFramerate;
            CameraRig cameraRig = null;
            Camera camera = null;
            Vector3 oldPosition = default;
            Quaternion oldRotation = default;
            float oldFov = 0f;
            try
            {
                Hero.Manual = Hero.ClipInvulnerable = true;
                Abilities.On = false;
                yield return EnterVfxBattle(false, step: 3);
                var battle = Battle.I;
                var hero = Hero.I;
                hero.autopilot = true;
                hero.intent.Clear();
                Time.captureFramerate = 60;

                float deadline = Time.realtimeSinceStartup + 180f;
                while (battle && !battle.over && !battle.Named && Time.realtimeSinceStartup < deadline)
                    yield return null;
                if (!battle || battle.over || !battle.Named || battle.Named.kind.behaviour != "lord")
                    throw new InvalidOperationException("The enrage capture did not reach a live Lord.");
                var lord = battle.Named;

                camera = GM.I.cam;
                oldPosition = camera.transform.position;
                oldRotation = camera.transform.rotation;
                oldFov = camera.fieldOfView;
                cameraRig = CameraRig.I;
                if (cameraRig) cameraRig.enabled = false;

                float onset = -1f;
                bool before = false, during = false;
                var rendered = new WaitForEndOfFrame();
                deadline = Time.realtimeSinceStartup + 45f;
                while (battle && !battle.over && lord && lord.Alive && Time.realtimeSinceStartup < deadline)
                {
                    var target = lord.Pos + Vector3.up * (lord.MarkerPoint.y - lord.Pos.y) * .46f;
                    var offset = Quaternion.AngleAxis(45f, Vector3.up) * lord.transform.forward * 6f + Vector3.up * 2.2f;
                    float distance = offset.magnitude;
                    if (Physics.SphereCast(target, .16f, offset.normalized, out var obstruction, distance,
                        CameraRig.CameraMask, QueryTriggerInteraction.Ignore))
                        distance = Mathf.Max(.3f, obstruction.distance - .12f);
                    camera.transform.SetPositionAndRotation(target + offset.normalized * distance, Quaternion.LookRotation(-offset));
                    camera.fieldOfView = Mathf.Clamp(2f * Mathf.Atan(2.15f / distance) * Mathf.Rad2Deg, 38f, 80f);
                    float age = battle.NamedFightAge;
                    if (lord.NamedEnrageSteps == 0 && !before && age >= Battle.NamedEnrageDelay - .12f)
                    {
                        yield return rendered;
                        SaveEnrageFrame("enrage_01_before", age);
                        before = true;
                    }
                    else if (lord.NamedEnrageSteps > 0)
                    {
                        if (onset < 0f) onset = age;
                        // Let the authored shout get into its pose if this Lord has a shout clip.
                        if (!during && age >= onset + (lord.moves?.enrage != null ? .18f : 0f))
                        {
                            yield return rendered;
                            SaveEnrageFrame("enrage_02_onset", age);
                            during = true;
                        }
                        else if (before && during && age >= onset + 5f)
                        {
                            yield return rendered;
                            SaveEnrageFrame("enrage_03_after_5s", age);
                            yield break;
                        }
                    }
                    yield return null;
                }
                throw new InvalidOperationException("The Lord enrage capture ended before all three frames were saved.");
            }
            finally
            {
                if (camera)
                {
                    camera.transform.SetPositionAndRotation(oldPosition, oldRotation);
                    camera.fieldOfView = oldFov;
                }
                if (cameraRig) cameraRig.enabled = true;
                Hero.Manual = oldManual;
                Hero.ClipInvulnerable = oldInvulnerable;
                Abilities.On = oldAbilities;
                Time.captureFramerate = oldRate;
            }
        }

        void SaveEnrageFrame(string name, float age)
        {
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                if (!frame || frame.width != 1920 || frame.height != 1080)
                    throw new InvalidOperationException("Enrage captures require a 1920x1080 game framebuffer.");
                File.WriteAllBytes(Path.Combine(dir, name + ".png"), frame.EncodeToPNG());
                Note(FormattableString.Invariant($"[EnrageShot] {name} t={age:F2}"));
            }
            finally { if (frame) Destroy(frame); }
        }

        // VFX redesign (2026-12-09)
        static bool VfxShotsRequested => HasArg("-vfxshots");

        IEnumerator CaptureVfxRedesign()
        {
            bool oldQuiet = Battle.Quiet, oldInvulnerable = Hero.ClipInvulnerable;
            bool oldInputTest = Hero.SigilInputTest;
            var oldBackground = InputSystem.settings.backgroundBehavior;
            float oldCaptureDelta = Time.captureDeltaTime, oldFixedDelta = Time.fixedDeltaTime;
            var keyboard = InputSystem.AddDevice<Keyboard>("VfxShotsKeyboard");
            try
            {
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                Application.runInBackground = true;
                Time.captureFramerate = FxFrameRate;
                Time.fixedDeltaTime = 1f / FxFrameRate;
                yield return EnterVfxBattle(false);
                CapturingFx = Battle.Quiet = Hero.ClipInvulnerable = Hero.SigilInputTest = true;
                ClearCaptureFoes();
                SetVfxRunes(null, null);
                var hero = Hero.I;
                hero.autopilot = true;
                using (var capture = new CaptureTargets(this))
                {
                    yield return CaptureVfxSigils(capture, hero, keyboard);
                    yield return CaptureVfxRuneMatrix(capture, hero, false);
                }

                CapturingFx = Battle.Quiet = Hero.ClipInvulnerable = false;
                GameRequests.QuitToTitle?.Invoke();
                yield return WaitFlow(FlowState.Title, 90f);
                RequireFlow(FlowState.Title);
                yield return EnterVfxBattle(true);
                CapturingFx = Battle.Quiet = Hero.ClipInvulnerable = true;
                ClearCaptureFoes();
                hero = Hero.I;
                hero.autopilot = true;
                hero.intent.Clear();
                using (var capture = new CaptureTargets(this))
                    yield return CaptureVfxRuneMatrix(capture, hero, true);
                Note("VFX redesign complete: 16 Sigil frames, 14 Knight and 3 staff cases in battle and in the rune window.");
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = oldBackground;
                Hero.SigilInputTest = oldInputTest;
                Hero.ClipInvulnerable = oldInvulnerable;
                Battle.Quiet = oldQuiet;
                Time.captureDeltaTime = oldCaptureDelta;
                Time.fixedDeltaTime = oldFixedDelta;
                CapturingFx = false;
            }
        }

        IEnumerator EnterVfxBattle(bool staff, int step = 0)
        {
            GameRequests.StartNewGame?.Invoke();
            yield return WaitFlow(FlowState.ChooseHero);
            RequireFlow(FlowState.ChooseHero);
            yield return WaitHall();
            GM.I.HeroPicker.Select(staff ? 1 : 0, true);
            yield return WaitFlow(FlowState.MarchRoute, 90f);
            RequireFlow(FlowState.MarchRoute);
            if (step == 0) int.TryParse(Arg("-autotestStep"), out step);
            if (step > 1 && step <= MarchRun.Steps)
                GM.I.JumpToAutotestStep(step - 1);
            else
                yield return PickTerritory(0);
            yield return WaitFlow(FlowState.Battle, 90f);
            RequireFlow(FlowState.Battle);
            if (!Hero.I || !Hero.I.body || !Hero.I.body.Held || (bool)Hero.I.body.StaffAnchor != staff)
                throw new InvalidOperationException("VFX capture did not enter battle with the selected weapon.");
        }

        IEnumerator CaptureVfxSigils(CaptureTargets capture, Hero hero, Keyboard keyboard)
        {
            var battle = Battle.I;
            var facing = hero.transform.rotation;
            bool owned = Hero.LordSigilOwned;
            string carried = Hero.CarriedSigil;
            float hp = hero.Hp;
            Hero.LordSigilOwned = true;
            var cases = new[]
            {
                (id: "bone", name: "bone_storm", start: .055f, peak: .62f, end: 2.26f),
                (id: "blood", name: "red_tide", start: .115f, peak: .38f, end: 2.42f),
                (id: "hex", name: "black_verdict", start: .085f, peak: .36f, end: 1.15f),
                (id: "frost", name: "winters_breath", start: .19f, peak: .95f, end: 3.10f)
            };
            try
            {
                foreach (var test in cases)
                {
                    ClearCaptureFoes();
                    FxPool.StopAll();
                    PlaceCaptureFoes(hero, battle, facing, test.id);
                    AddSigilFoes(hero, battle);
                    Hero.CarriedSigil = test.id;
                    hero.sigilCd = 0f;
                    hero.Hp = test.id == "blood" ? hero.HpMax * .65f : hp;
                    for (int i = 0; i < 10; i++) yield return null;
                    float previous = hero.LastSigilRelease;
                    // fix: fire through the autopilot intent (re-set each frame); the virtual key was not read
                    for (int f = 0; f < 6 && hero.LastSigilRelease == previous; f++) { hero.intent.sigil = true; yield return null; }
                    hero.intent.sigil = false;
                    float deadline = Time.realtimeSinceStartup + 6f;
                    while (hero.LastSigilRelease == previous && Time.realtimeSinceStartup < deadline) yield return null;
                    if (hero.LastSigilRelease == previous)
                        throw new InvalidOperationException($"Sigil input did not release {test.name}.");
                    if (!FxPool.LiveFrom(0).Any(fx => fx.key == "lord_" + test.id))
                        throw new InvalidOperationException($"The baked prefab for {test.name} did not play.");
                    float release = hero.LastSigilRelease;
                    string stem = "60_sigil_" + test.name;
                    var frames = new System.Collections.Generic.List<float>();
                    bool metering = true;
                    StartCoroutine(Meter());
                    IEnumerator Meter()
                    {
                        float last = Time.realtimeSinceStartup;
                        while (metering)
                        {
                            yield return null;
                            float now = Time.realtimeSinceStartup;
                            frames.Add((now - last) * 1000f);
                            last = now;
                        }
                    }
                    yield return At(test.start, "start");
                    yield return At(test.peak, "peak");
                    capture.Close(hero, null);
                    capture.Write(capture.close, stem + "_close");
                    yield return At(test.end, "end");
                    metering = false;
                    if (frames.Count > 4)
                    {
                        frames.Sort();
                        Note($"frame time during {test.name}: median {frames[frames.Count / 2]:0.0} ms " +
                            $"({1000f / frames[frames.Count / 2]:0} fps), p90 {frames[(int)(frames.Count * .9f)]:0.0} ms over {frames.Count} frames (shot frames included in the tail)");
                    }
                    float recoverBy = Time.realtimeSinceStartup + 6f;
                    while (hero && hero.state != Hero.State.Free && Time.realtimeSinceStartup < recoverBy) yield return null;
                    if (!hero || hero.state != Hero.State.Free)
                        throw new InvalidOperationException($"The hero did not recover after {test.name}.");

                    IEnumerator At(float time, string frame)
                    {
                        float frameBy = Time.realtimeSinceStartup + 10f;
                        while (Time.time < release + time && Time.realtimeSinceStartup < frameBy) yield return null;
                        if (Time.time < release + time)
                            throw new InvalidOperationException($"The battle clock stalled before {test.name} {frame}.");
                        yield return new WaitForEndOfFrame();
                        if (!hero || hero.Dead || Battle.I != battle || GameState.Flow != FlowState.Battle)
                            throw new InvalidOperationException($"Battle ended while capturing {test.name}.");
                        capture.VfxBattleCamera();
                        capture.Write(capture.close, stem + "_" + frame);
                    }
                }
            }
            finally
            {
                Hero.CarriedSigil = carried;
                Hero.LordSigilOwned = owned;
                if (hero) hero.Hp = hp;
            }
        }

        static void AddSigilFoes(Hero hero, Battle battle)
        {
            Vector3 centre = hero.transform.position;
            for (int i = 0; i < 14; i++)
            {
                float radius = 2.8f + i % 4 * 1.48f;
                var at = centre + Quaternion.Euler(0, i * (360f / 14), 0) * Vector3.forward * radius;
                if (battle.nav != null && (!battle.nav.IsWalk(at) || !battle.nav.Clear(centre, at))) continue;
                var foe = Horde.I.Spawn(EnemyKind.Skeleton, at, Quaternion.LookRotation(FlatCapture(centre - at)), false, 40f, 0f);
                if (!foe) continue;
                foe.noXp = true;
                foe.speedAbs = .02f;
                foe.cooldownUntil = float.PositiveInfinity;
            }
        }

        IEnumerator CaptureVfxRuneMatrix(CaptureTargets capture, Hero hero, bool staff)
        {
            ClearCaptureFoes();
            FxPool.StopAll();
            var domains = new[] { Domain.Blood, Domain.Bone, Domain.Frost, Domain.Hex };
            if (staff)
            {
                yield return Pair(Domain.Blood, null);
                yield return Pair(Domain.Blood, Domain.Bone);
                yield return Pair(Domain.Frost, Domain.Hex);
            }
            else
            {
                foreach (var domain in domains) yield return Pair(domain, null);
                for (int i = 0; i < domains.Length; i++)
                    for (int j = i; j < domains.Length; j++) yield return Pair(domains[i], domains[j]);
            }

            IEnumerator Pair(Domain first, Domain? second)
            {
                var a = RuneBook.OfDomain(first).First();
                var b = second is not Domain domain ? null : RuneBook.OfDomain(domain).First(rune => rune != a);
                SetVfxRunes(a, b);
                string suffix = $"{first}_{second?.ToString() ?? "none"}".ToLowerInvariant();
                if (staff) suffix += "_staff";
                float settle = Time.time + .82f;
                float settleBy = Time.realtimeSinceStartup + 6f;
                while (Time.time < settle && Time.realtimeSinceStartup < settleBy) yield return null;
                if (Time.time < settle || !hero || hero.Dead || GameState.Flow != FlowState.Battle)
                    throw new InvalidOperationException("The battle did not settle for " + suffix);
                yield return new WaitForEndOfFrame();
                bool visible = staff ? hero.body.Held.TryGetComponent<RuneBladeGlow>(out var glow) && glow.Visible :
                    GMFxWeaponHook.HasRuneGlow;
                if (!visible) throw new InvalidOperationException("No baked rune effect for " + suffix);
                capture.MarchWeapon(hero);
                capture.Write(capture.close, "61_rune_" + suffix);

                GameRequests.Pause?.Invoke();
                RequireFlow(FlowState.Paused);
                var ui = GMUIRoot.Instance;
                ui.OpenRunes();
                if (!ui.RunesOpen) throw new InvalidOperationException("Runes window did not open for " + suffix);
                yield return new WaitForSecondsRealtime(.85f);
                yield return new WaitForEndOfFrame();
                capture.Game(capture.frame);
                capture.Write(capture.frame, "62_window_" + suffix);
                ui.CloseOverlays();
                GameRequests.Resume?.Invoke();
                RequireFlow(FlowState.Battle);
            }
        }

        static void SetVfxRunes(DomainRune first, DomainRune second)
        {
            // Same inventory and socket path used by the -runes start-up loadout.
            for (int i = 0; i < RuneBook.SocketCount; i++)
                if (RuneBook.Socketed(i) is DomainRune current && !RuneBook.Place(current.Id, -1))
                    throw new InvalidOperationException($"Could not clear {current.Id} from socket {i + 1}.");
            Seat(first, 0);
            Seat(second, 1);

            static void Seat(DomainRune rune, int slot)
            {
                if (rune == null) return;
                RuneBook.Grant(rune.Id);
                if (!RuneBook.Place(rune.Id, slot))
                    throw new InvalidOperationException($"Could not seat {rune.Id} for VFX capture.");
            }
        }

        sealed partial class CaptureTargets
        {
            internal void VfxBattleCamera()
            {
                var cam = GM.I.cam;
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = close };
                if (!cam || !RenderPipeline.SupportsRenderRequest(cam, request) || !close.IsCreated() && !close.Create())
                    throw new InvalidOperationException("Could not render the normal battle camera for VFX capture.");
                RenderPipeline.SubmitRenderRequest(cam, request);
            }
        }
    }
}
