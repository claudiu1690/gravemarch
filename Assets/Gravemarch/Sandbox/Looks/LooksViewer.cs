using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Gravemarch.Core
{
    public sealed class LooksViewer : MonoBehaviour
    {
        public KnightLooks outfits;
        public Material legacyBody;
        public Material[] packMaterials;
        public Texture[] packColourMaps;
        public GameObject ice, bloodWard, bloodBurst;

        enum Mode { Before, After, Characters, Lighting, Effects }
        Mode mode;
        Camera view;
        CameraRig rig;
        LooksActors actors;
        LooksEffects effects;
        LooksLighting lightingRig;
        BodyLight bodyLights;
        Text status;
        Quaternion stageRotation;
        Vector3 stage;
        bool shots, ready, captureFailed;
        RenderTexture frame;
        const int Width = 1920, Height = 1080;
        const float FrameTime = 1f / 60;

        void Start()
        {
            var args = Environment.GetCommandLineArgs();
            int option = Array.FindIndex(args, a => a.Equals("-looksshots", StringComparison.OrdinalIgnoreCase));
            shots = option >= 0;
            try
            {
                if (shots && (option + 1 == args.Length || string.IsNullOrWhiteSpace(args[option + 1])))
                    throw new ArgumentException("-looksshots requires an output directory.");
                if (shots)
                {
                    Time.captureDeltaTime = FrameTime;
                    UnityEngine.Random.InitState(1603);
                    Application.logMessageReceived += CaptureError;
                }
                CreateCamera();
                // Blackfen is an arena since 2026-12-05: stage the look test at the arena's hero start, facing the captain spot.
                Vector3 bend = GameObject.Find("HeroStart").transform.position;
                Vector3 forward = KnightFx.Flat(GameObject.Find("CaptainSpot").transform.position - bend).normalized;
                stage = bend - forward * 4;
                stage.y = Horde.GroundY(stage, bend.y);
                stageRotation = Quaternion.LookRotation(forward);
                HeroKit.Set("knight");
                actors = new LooksActors(this, stage, stageRotation);
                rig.target = actors.hero.transform; rig.SetMode(CameraRig.Mode.Follow, 0); rig.SnapBehindTarget();
                if (!shots) view.gameObject.AddComponent<CameraOccluders>().target = rig.target;
                bodyLights = FindAnyObjectByType<BodyLight>();
                if (bodyLights) bodyLights.StartLooksRig(actors.Renderers);
                lightingRig = GetComponent<LooksLighting>();
                lightingRig.Prepare(view, stage + forward * 4, forward);
                effects = gameObject.AddComponent<LooksEffects>();
                effects.Init(this, actors);
                CreateLabel();
                SetMode(Mode.After);
                ready = true;
                if (shots) StartCoroutine(CaptureSet(Path.GetFullPath(args[option + 1])));
                else SetCursor(Application.isFocused);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                if (shots) Application.Quit(1);
                else { if (!status && view) CreateLabel(); if (status) status.text = "Looks setup failed\n" + error.Message; }
            }
        }

        void CreateCamera()
        {
            foreach (var old in FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                old.enabled = false;
                if (old.CompareTag("MainCamera")) old.tag = "Untagged";
            }
            foreach (var listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) listener.enabled = false;
            var pivot = new GameObject("Looks camera rig");
            var child = new GameObject("MainCamera") { tag = "MainCamera" };
            child.transform.SetParent(pivot.transform, false);
            view = child.AddComponent<Camera>();
            view.fieldOfView = 60; view.nearClipPlane = .1f; view.farClipPlane = 600;
            view.clearFlags = RenderSettings.skybox ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            child.AddComponent<AudioListener>();
            var urp = view.GetUniversalAdditionalCameraData();
            urp.renderPostProcessing = true; urp.requiresDepthTexture = true;
            urp.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            rig = pivot.AddComponent<CameraRig>();
            rig.cam = view;
        }

        void CreateLabel()
        {
            var canvas = new GameObject("Comparison label").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = view;
            canvas.planeDistance = .5f; canvas.sortingOrder = 100;
            var go = new GameObject("Mode and skill", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            status = go.AddComponent<Text>();
            status.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            status.fontSize = 19; status.color = Color.white; status.raycastTarget = false;
            status.alignment = TextAnchor.UpperLeft;
            var rect = status.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(16, -12); rect.sizeDelta = new Vector2(730, 124);
            var shadow = go.AddComponent<Shadow>(); shadow.effectColor = Color.black;
            shadow.effectDistance = new Vector2(1,-1);
        }

        void SetMode(Mode next)
        {
            mode = next;
            effects.Clear();
            actors.Apply(mode == Mode.After || mode == Mode.Characters);
            lightingRig.Apply(mode == Mode.After || mode == Mode.Lighting);
            effects.RawReference = mode != Mode.After && mode != Mode.Effects;
            UpdateLabel();
        }

        void UpdateLabel()
        {
            string label = mode switch {
                Mode.Before => "Reference lighting and source effects",
                Mode.After when actors.hasShader => "Battle lighting and retuned Knight effects",
                Mode.After => "Pack sword, battle lighting and retuned Knight effects",
                Mode.Characters when actors.hasShader => "AFTER: characters only",
                Mode.Characters => "AFTER: pack sword only",
                Mode.Lighting => "AFTER: lighting only",
                _ => "AFTER: VFX only"
            };
            if (!actors.hasShader && (mode == Mode.After || mode == Mode.Characters))
                label += "\nSidekick shader unavailable - showing current body materials";
            if (effects.Title.Length > 0) label += "\n" + effects.Title;
            if (!shots) label += "\nB  Compare     F / Shift+F  Skill     1 / 2 / 3  Isolate     V  Spell colours";
            status.text = label;
        }

        void Update()
        {
            if (!ready) return;
            if (!shots)
            {
                actors.hero.WalkForLooks(rig);
                var keys = Keyboard.current;
                if (keys != null)
                {
                    Mode next = keys.bKey.wasPressedThisFrame ? mode == Mode.After ? Mode.Before : Mode.After :
                        keys.digit1Key.wasPressedThisFrame ? Mode.Characters : keys.digit2Key.wasPressedThisFrame ? Mode.Lighting :
                        keys.digit3Key.wasPressedThisFrame ? Mode.Effects : mode;
                    if (mode != next) { SetMode(next); effects.Replay(); }
                    if (keys.vKey.wasPressedThisFrame) { effects.ColourTest(); UpdateLabel(); }
                    if (keys.fKey.wasPressedThisFrame)
                    {
                        effects.Step(keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed);
                        UpdateLabel();
                    }
                }
            }
            effects.Tick();
        }

        void LateUpdate() { if (ready && bodyLights) bodyLights.AimLooksRig(); }
        void SetCursor(bool focus)
        {
            Cursor.lockState = focus ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !focus;
        }
        void OnApplicationFocus(bool focus) { if (ready && !shots) SetCursor(focus); }

        void FixedView(int index)
        {
            Vector3 eye, target;
            if (index == 0) { eye = new Vector3(.65f,2.1f,-3.15f); target = new Vector3(0,1.05f,3.8f); view.fieldOfView = 51; }
            else if (index == 1) { eye = new Vector3(3.35f,1.55f,1.65f); target = new Vector3(0,1.1f,1.85f); view.fieldOfView = 66; }
            else
            {
                target = new Vector3(0,1,-1.2f);
                eye = target - Quaternion.Euler(rig.highPitch,0,0) * Vector3.forward * rig.highDistMin;
                view.fieldOfView = rig.highFov;
            }
            view.transform.SetPositionAndRotation(stage + stageRotation * eye, stageRotation * Quaternion.LookRotation(target - eye));
        }

        IEnumerator CaptureSet(string directory)
        {
            // Let the rig complete Start before assigning the capture camera.
            yield return null;
            rig.enabled = false;
            frame = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            frame.Create(); view.targetTexture = frame;
            actors.FreezeForShots();
            for (int v = 0; v < 3; v++)
            {
                FixedView(v);
                for (int side = 0; side < 2; side++)
                {
                    SetMode(side == 0 ? Mode.Before : Mode.After);
                    yield return Settle();
                    yield return new WaitForEndOfFrame();
                    if (!WriteFrame(directory, $"v{v+1}_{Side(side)}.png")) yield break;
                }
            }
            FixedView(2);
            using (var probe = new PeakProbe(view, effects))
            {
                for (int skill = 0; skill < LooksEffects.Order.Length; skill++)
                {
                    // Include delayed spikes, the second Flurry cut, ward breaks and the zone end.
                    int samples = LooksEffects.Order[skill] switch {
                        "gravecircle" => 205, "bulwark" or "aegis" => 120, "rendingflurry" => 60, _ => 48
                    };
                    var energy = new float[2, samples];
                    for (int side = 0; side < 2; side++)
                    {
                        yield return PrepareTake(skill, side);
                        int contact = effects.StartEffect(skill, true);
                        int first = Mathf.Max(0, contact - 5);
                        for (int tick = 0; tick < first; tick++) yield return null;
                        for (int sample = 0; sample < samples; sample++)
                        {
                            yield return new WaitForEndOfFrame();
                            energy[side, sample] = probe.Measure();
                            if (sample + 1 < samples) yield return null;
                        }
                    }
                    int peak = PeakProbe.SharedPeak(energy);
                    for (int side = 0; side < 2; side++)
                    {
                        yield return PrepareTake(skill, side);
                        int contact = effects.StartEffect(skill, true);
                        int tick = Mathf.Max(0, contact - 5) + peak;
                        UpdateLabel();
                        for (int i = 0; i < tick; i++) yield return null;
                        yield return new WaitForEndOfFrame();
                        if (!WriteFrame(directory, $"fx_{LooksEffects.Order[skill]}_{Side(side)}.png")) yield break;
                        bool saved = false;
                        effects.WithoutEffects(() => {
                            RenderPipeline.SubmitRenderRequest(view, new RenderPipeline.StandardRequest { destination = frame });
                            saved = WriteFrame(directory, $"fx_{LooksEffects.Order[skill]}_{Side(side)}_without.png");
                        });
                        if (!saved) yield break;
                        Debug.Log($"[Looks] {LooksEffects.Order[skill]} {Side(side)}: frame {tick}, contact {contact}, 60 Hz");
                    }
                }
            }
            Debug.Log("[Looks] Wrote battle, skill and no-effects comparison PNGs to " + directory);
            Application.Quit(actors.hasShader ? 0 : 2);
        }

        IEnumerator PrepareTake(int skill, int side)
        {
            SetMode(side == 0 ? Mode.Before : Mode.After);
            actors.hero.transform.rotation = stageRotation;
            actors.FreezeForShots();
            yield return Settle();
            UnityEngine.Random.InitState(4100 + skill);
        }

        // Two renders of the same instant isolate the effect from moving scenery, actors and post.
        // Match peaks by their relative visibility so the brighter grade cannot select both frames.
        sealed class PeakProbe : IDisposable
        {
            readonly Camera camera;
            readonly LooksEffects effects;
            readonly RenderTexture target = new(256, 144, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            readonly Texture2D pixels = new(256, 144, TextureFormat.RGB24, false);
            readonly RenderPipeline.StandardRequest request;
            readonly Canvas canvas;
            internal PeakProbe(Camera view, LooksEffects fx)
            {
                camera = view; effects = fx; target.Create();
                request = new RenderPipeline.StandardRequest { destination = target };
                canvas = fx.GetComponent<LooksViewer>().status.canvas;
            }
            Color32[] Read()
            {
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                return pixels.GetPixels32();
            }
            internal float Measure()
            {
                var old = RenderTexture.active;
                canvas.enabled = false;
                try
                {
                    var on = Read();
                    Color32[] off = null;
                    effects.WithoutEffects(() => off = Read());
                    float energy = 0;
                    for (int i = 0; i < on.Length; i++)
                    {
                        var a = on[i]; var b = off[i];
                        int delta = Math.Abs(a.r-b.r) + Math.Abs(a.g-b.g) + Math.Abs(a.b-b.b);
                        if (delta > 12) energy += delta;
                    }
                    return energy;
                }
                finally { canvas.enabled = true; RenderTexture.active = old; }
            }
            internal static int SharedPeak(float[,] energy)
            {
                int count = energy.GetLength(1);
                var max = new float[2];
                for (int side = 0; side < 2; side++)
                    for (int i = 0; i < count; i++) max[side] = Mathf.Max(max[side], energy[side, i]);
                if (max[0] == 0 || max[1] == 0)
                    throw new InvalidOperationException("No visible Knight effect in the capture window.");
                int best = 0;
                float highest = -1;
                for (int i = 0; i < count; i++)
                {
                    float score = Mathf.Min(energy[0, i] / max[0], energy[1, i] / max[1]);
                    if (score > highest) { highest = score; best = i; }
                }
                return best;
            }
            public void Dispose() { target.Release(); Destroy(target); Destroy(pixels); }
        }

        static string Side(int side) => side == 0 ? "before" : "after";
        static IEnumerator Settle()
        {
            double start = Time.realtimeSinceStartupAsDouble;
            // Both the render simulation and wall clock receive at least two seconds.
            for (int i = 0; i < 120 || Time.realtimeSinceStartupAsDouble - start < 2; i++) yield return null;
        }

        bool WriteFrame(string directory, string name)
        {
            Texture2D pixels = null;
            var previous = RenderTexture.active;
            try
            {
                if (captureFailed) throw new InvalidOperationException("Runtime error during capture. See Player.log.");
                Directory.CreateDirectory(directory);
                RenderTexture.active = frame;
                pixels = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                pixels.ReadPixels(new Rect(0,0,Width,Height),0,0); pixels.Apply();
                File.WriteAllBytes(Path.Combine(directory, name), pixels.EncodeToPNG());
                return true;
            }
            catch (Exception error) { Debug.LogException(error); Application.Quit(1); return false; }
            finally { RenderTexture.active = previous; if (pixels) Destroy(pixels); }
        }
        void CaptureError(string message, string trace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Assert || type == LogType.Error)
            {
                captureFailed = true;
                Application.Quit(1);
            }
        }
        void OnDestroy()
        {
            Application.logMessageReceived -= CaptureError;
            if (frame) { view.targetTexture = null; frame.Release(); Destroy(frame); }
        }
    }
}
