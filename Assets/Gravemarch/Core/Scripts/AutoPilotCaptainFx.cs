using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        internal const string CaptainFxFoe = "Corvin Blackbriar";
        internal static bool CaptainFxShotsRequested => HasArg("-captainfxshots") && Arg("-autotest") != null;

        internal void StartCaptainFxShots()
        {
            // This capture drives the hero and the route in place of AutoPilot.Start.
            enabled = false;
            StartCoroutine(RunWithReport(CaptureCaptainFx()));
        }

        IEnumerator CaptureCaptainFx()
        {
            yield return null;
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            yield return WaitFlow(FlowState.Title);
            RequireFlow(FlowState.Title);

            bool oldQuiet = Battle.Quiet, oldManual = Hero.Manual;
            bool oldInvulnerable = Hero.ClipInvulnerable, oldAbilities = Abilities.On;
            float oldCaptureDelta = Time.captureDeltaTime;
            CameraRig rig = null;
            bool oldRigEnabled = false;
            try
            {
                Battle.Quiet = Hero.Manual = Hero.ClipInvulnerable = true;
                Abilities.On = false;
                GameRequests.StartNewGame?.Invoke();
                yield return WaitFlow(FlowState.ChooseHero);
                RequireFlow(FlowState.ChooseHero);
                yield return WaitHall();
                GM.I.HeroPicker.Select(0, true);
                yield return WaitFlow(FlowState.MarchRoute, 90f);
                RequireFlow(FlowState.MarchRoute);
                GM.I.EnterCaptainFxBattle();
                yield return WaitFlow(FlowState.Battle, 90f);
                RequireFlow(FlowState.Battle);

                var battle = Battle.I;
                var hero = Hero.I;
                hero.autopilot = true;
                hero.intent.Clear();
                Time.captureFramerate = 60;
                battle.StartCaptainFxWave();
                float deadline = Time.realtimeSinceStartup + 60f;
                while (battle && !battle.over && (!battle.Named || battle.Named.inTell) &&
                    Time.realtimeSinceStartup < deadline)
                    yield return null;
                if (!battle || battle.over || !battle.Named || battle.Named.inTell ||
                    !battle.Named.kind.captain || battle.Named.kind.name != CaptainFxFoe)
                    throw new InvalidOperationException("The Hex named wave did not reveal Corvin Blackbriar.");

                var captain = battle.Named;
                battle.IsolateCaptainFxFoe(captain);
                var camera = GM.I.cam;
                rig = CameraRig.I;
                if (rig)
                {
                    oldRigEnabled = rig.enabled;
                    rig.enabled = false;
                }

                var rendered = new WaitForEndOfFrame();
                float[] shotAges = { .10f, .24f, .42f };
                int shots = 0, strikes = captain.atkStruck, hits = captain.atkLanded;
                float fightBegan = -1f, impactAt = -1f;
                ParticleSystem smoke = null;
                deadline = Time.realtimeSinceStartup + 60f;
                while (battle && !battle.over && captain.Alive && Time.realtimeSinceStartup < deadline &&
                    (fightBegan < 0f || Time.time < fightBegan + 10f))
                {
                    FrameCaptainFx(camera, captain, hero);
                    if (captain.atkLanded > hits && fightBegan < 0f) fightBegan = Time.time;
                    if (captain.atkStruck != strikes)
                    {
                        strikes = captain.atkStruck;
                        if (shots < shotAges.Length && captain.curAttack == "e_slam")
                        {
                            impactAt = Time.time;
                            smoke = FindCaptainSmoke(captain.slamAt);
                        }
                    }

                    if (shots < shotAges.Length && smoke && Time.time >= impactAt + shotAges[shots])
                    {
                        yield return rendered;
                        var renderer = smoke.GetComponent<ParticleSystemRenderer>();
                        if (smoke.particleCount > 0 && renderer.enabled && renderer.isVisible &&
                            GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(camera), renderer.bounds))
                        {
                            SaveCaptainFxFrame(++shots);
                            Note(FormattableString.Invariant(
                                $"[CaptainFx] frame {shots:00}, slam +{Time.time - impactAt:F2}s, {smoke.particleCount} particles"));
                        }
                    }
                    yield return null;
                }

                if (shots != shotAges.Length || fightBegan < 0f || Time.time < fightBegan + 10f)
                    throw new InvalidOperationException($"Captain FX captured {shots}/{shotAges.Length} frames and " +
                        $"{captain.atkLanded - hits} hits before the fight ended or timed out.");
                Note($"[CaptainFx] {captain.kind.name}, {MarchRun.Current.Name}, {captain.atkLanded - hits} hits in the capture.");
            }
            finally
            {
                if (rig) rig.enabled = oldRigEnabled;
                Battle.Quiet = oldQuiet;
                Hero.Manual = oldManual;
                Hero.ClipInvulnerable = oldInvulnerable;
                Abilities.On = oldAbilities;
                Time.captureDeltaTime = oldCaptureDelta;
            }
            FinishPlayerTest();
        }

        static ParticleSystem FindCaptainSmoke(Vector3 impact)
        {
            foreach (var (key, go) in FxPool.LiveFrom(0))
            {
                if (key != "slam" || !go || (go.transform.position - impact).sqrMagnitude > .04f) continue;
                var renderer = go.GetComponent<ParticleSystemRenderer>();
                var material = renderer ? renderer.sharedMaterial : null;
                // 2026-12-10: the slam smoke is Hovl's soft Smoke24 (the blocky Synty polygon smoke was rejected).
                var texture = !material ? null : material.HasProperty("_MainTex") && material.GetTexture("_MainTex") ? material.GetTexture("_MainTex")
                    : material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : null;
                if (!texture || texture.name.StartsWith("PolygonParticles") || !material.shader ||
                    !material.shader.isSupported || renderer.renderMode != ParticleSystemRenderMode.Billboard)
                    throw new InvalidOperationException($"Corvin's slam renderer has no soft smoke texture (texture {(texture ? texture.name : "none")}, shader {(material && material.shader ? material.shader.name : "none")}).");
                Debug.Log($"[CaptainFx] slam smoke texture={texture.name} shader={material.shader.name}");
                return go.GetComponent<ParticleSystem>();
            }
            throw new InvalidOperationException("Corvin landed a slam without spawning its smoke.");
        }

        static void FrameCaptainFx(Camera camera, Enemy captain, Hero hero)
        {
            Vector3 from = hero.transform.position;
            Vector3 toward = captain.Pos - from;
            toward.y = 0f;
            Vector3 axis = toward.sqrMagnitude > .01f ? toward.normalized : captain.transform.forward;
            Vector3 target = Vector3.Lerp(from, captain.Pos, .45f) + Vector3.up * 1.15f;
            Vector3 offset = (Quaternion.AngleAxis(67f, Vector3.up) * -axis) * 7f + Vector3.up * 3f;
            float distance = offset.magnitude;
            if (Physics.SphereCast(target, .16f, offset.normalized, out var obstruction, distance,
                CameraRig.CameraMask, QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(.35f, obstruction.distance - .18f);
            camera.transform.SetPositionAndRotation(target + offset.normalized * distance, Quaternion.LookRotation(-offset));
            camera.fieldOfView = Mathf.Clamp(2f * Mathf.Atan((1.8f + .18f * toward.magnitude) / distance) * Mathf.Rad2Deg,
                40f, 85f);
        }

        void SaveCaptainFxFrame(int number)
        {
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                if (!frame || frame.width != 1920 || frame.height != 1080)
                    throw new InvalidOperationException("Captain FX captures require a 1920x1080 game framebuffer.");
                File.WriteAllBytes(Path.Combine(dir, $"captainfx_{number:00}.png"), frame.EncodeToPNG());
            }
            finally { if (frame) Destroy(frame); }
        }
    }

    public partial class GM
    {
        internal void EnterCaptainFxBattle()
        {
            const int step = 1; // Line 2 always offers a Hex territory and supports a named Captain wave.
            if (!AutoPilot.CaptainFxShotsRequested || loading || GameState.Flow != FlowState.MarchRoute || MarchRun.Stage != -1)
                throw new InvalidOperationException("Captain FX requires a fresh autotest march.");
            MarchRun.Path.Add(MarchRun.AvailableSlot(0, 0));
            PrepareMarchLine(step);
            var hex = Enumerable.Range(0, MarchRun.Choices(step))
                .Select(slot => MarchRun.TerritoryAt(campaign.march, step, slot))
                .First(territory => !territory.closed && territory.domain == Domain.Hex);
            hex.elite = true;
            hex.captain = AutoPilot.CaptainFxFoe;
            MarchRun.Path.Add(hex.slot);
            campaign.march.cleared = step;
            campaign.RestoreMarchRoad();
            SetFlow(FlowState.MarchTravel);
            EnterMarchBattle(campaign.provinces[step]);
        }
    }

    public partial class Battle
    {
        internal void StartCaptainFxWave()
        {
            if (!arena || MarchNamedKind?.name != AutoPilot.CaptainFxFoe)
                throw new InvalidOperationException("The capture requires Corvin's march arena.");
            BeginArena();
            StartWave(1); // Initialize the march roster before opening the named wave.
            StartWave(WaveCount);
            Quiet = false;
        }

        internal void IsolateCaptainFxFoe(Enemy captain)
        {
            Quiet = true;
            CancelMarchMarks();
            foreach (var (mark, _, _) in riftMarks)
            {
                if (!mark) continue;
                mark.SetActive(false);
                marchMarks.Push(mark);
            }
            riftMarks.Clear();
            foreach (var foe in Enemy.All.ToArray())
                if (foe && foe != captain && foe.Alive) horde.Despawn(foe);
        }
    }
}
