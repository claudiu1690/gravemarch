#if GM_DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Gravemarch.FX;
using Unity.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        // Take over only the battle part of the stock -autotest. Keep its real title, hero and province entry.
        internal void SignalsDrive(bool stand)
        {
            Drive(Hero.I);
            if (stand)
            {
                Hero.I.intent.move = Vector3.zero;
                Hero.I.intent.dodge = false;
            }
        }
    }

    [DefaultExecutionOrder(9000)]
    sealed class R39TestEvents : MonoBehaviour
    {
        static readonly string[] Args = Environment.GetCommandLineArgs();
        static readonly bool Horns = Args.Contains("-heraldtest"), Bones = Args.Contains("-startletest");
        int index, bursts;
        bool skull;
        float openingClock;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            if (!Horns && !Bones) return;
            GameEvents.FlowChanged += Attach;
        }

        static void Attach(FlowState flow)
        {
            var b = Battle.I;
            if (flow == FlowState.Battle && b && !b.march && !b.arena && !b.regent && b.endKind != "Boss" &&
                !b.GetComponent<R39TestEvents>()) b.gameObject.AddComponent<R39TestEvents>();
        }

        void LateUpdate()
        {
            var b = Battle.I;
            if (!b || b.over || !Hero.I || GameState.Flow != FlowState.Battle) return;
            openingClock += Time.deltaTime;
            if (Bones && bursts < 3 && openingClock >= 2f + bursts)
            {
                // Four simultaneous soldiers probe the three-event rolling window, then two singletons.
                for (int i = 0; i < (bursts == 0 ? 4 : 1); i++)
                    GameEvents.Startled?.Invoke(Hero.I.transform.position + Hero.I.transform.right * (i - 1.5f));
                bursts++;
            }
            if (!Horns || !GameState.BattleWoke) return;
            var times = GameState.EventTimes;
            var names = GameState.EventNames;
            while (index < times.Count && index < names.Count && b.time >= times[index] - 4f)
            {
                string kind = names[index].ToLowerInvariant();
                float at = times[index++];
                if (kind == "ending" && b.lordDuel) kind = "lord";
                Call(kind, at);
            }
            // The seam's public timeline omits skull reinforcements. The video uses one real skull
            // to include its 2:00 captain inside the requested window.
            if (b.skulls > 0 && !skull && b.time >= Progression.SkullCaptainAt - 4f)
            {
                skull = true;
                Call("captain", Progression.SkullCaptainAt);
            }
        }

        static void Call(string kind, float at)
        {
            Vector2 dir;
            switch (kind)
            {
                case "captain": dir = Vector2.right; break;
                case "shrine": dir = Vector2.up; break;
                case "warden": dir = Vector2.down; break;
                case "surge": dir = Vector2.left; break;
                case "lord": case "elites": dir = Vector2.up; break;
                default: return;
            }
            // The old director chooses random spawn positions on the event frame. Use documented
            // screen bearings as fixtures. The shipping listener receives the actual place from Plan.
            var cam = Camera.main;
            var origin = Hero.I.transform.position;
            var pixel = cam.WorldToScreenPoint(origin) + (Vector3)(dir * (Screen.height * .10f));
            var ray = cam.ScreenPointToRay(pixel);
            var plane = new Plane(Vector3.up, origin);
            var point = plane.Raycast(ray, out float distance) ? ray.GetPoint(distance) : origin + cam.transform.right;
            Debug.Log(FormattableString.Invariant($"[Signals] fixture kind={kind} scheduled={at:F3} raised={Battle.I.time:F3}"));
            GameEvents.Herald?.Invoke(kind, point);
        }
    }

    [DefaultExecutionOrder(20000)]
    sealed class R39SignalsProof : MonoBehaviour
    {
        string mode, directory;
        Battle battle;
        Camera cam;
        LightState initial;
        Vector3 fixedPos;
        Quaternion fixedRotation;
        float fixedFov;
        bool capturedPose, result, viewerReady, fixedFrame, paletteFrame;
        Vector3 gameplayPos, palettePos;
        Quaternion gameplayRotation, paletteRotation;
        float gameplayFov;
        readonly HashSet<string> shots = new();
        readonly List<string> pending = new();
        // Only the field stills use this whitelist. GM starts combat after the sceneLoaded callback.
        readonly HashSet<Component> scenery = new();
        readonly List<Renderer> maskedRenderers = new();
        readonly List<Behaviour> maskedComponents = new();
        string pendingLine, observedLine;
        float lineAt;
        string lineKind;
        int skullCount;
        R39SignalMovie movie;
        int segment;
        static readonly int[] Starts = {90, 300}, Ends = {210, 360};
        static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            string mode = Arg("-r39signals");
            if (mode == null) return;
            var go = new GameObject("Round 39 signals proof");
            DontDestroyOnLoad(go);
            var proof = go.AddComponent<R39SignalsProof>();
            proof.mode = mode;
            string bot = Arg("-autotest");
            if (bot == null || !Path.IsPathRooted(bot)) throw new ArgumentException("Expected absolute -autotest directory");
            proof.directory = Path.Combine(Path.GetDirectoryName(bot), "proof");
            Directory.CreateDirectory(proof.directory);
            if (mode == "field") SceneManager.sceneLoaded += proof.FieldLoaded;
            GameEvents.FlowChanged += proof.Flow;
            GameEvents.Herald += proof.Herald;
            GameEvents.Banner += proof.Banner;
            Application.logMessageReceived += proof.Errors;
            go.AddComponent<R39SignalsProofWatchdog>();
        }

        internal static void Note(FormattableString message) => Debug.Log("[Signals] " + message.ToString(CultureInfo.InvariantCulture));
        void Errors(string msg, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) Application.Quit(2);
        }

        void Flow(FlowState flow)
        {
            if (flow == FlowState.Result && battle) { result = true; return; }
            if (flow != FlowState.Battle || battle || !Battle.I) return;
            battle = Battle.I;
            cam = Camera.main;
            initial = new LightState();
            Note($"entry light {LightState.Description()}");
            AutoPilot.I.StopAllCoroutines();
            Hero.ClipInvulnerable = true;
            if (CameraRig.I) CameraRig.I.SetZoom(1f, true);
            UnityEngine.Random.InitState(AutoPilot.Seed);
            if (mode == "video") R39SignalMovie.StartClock();
            Note($"enter scene={SceneManager.GetActiveScene().name} province={battle.provinceName} kind={GameState.BattleKind} lord={battle.lordDuel} regent={battle.regent} viewport={Screen.width}x{Screen.height}");
        }

        void Herald(string kind, Vector3 where)
        {
            if (!battle) return;
            pendingLine = kind;
            lineKind = kind;
            lineAt = battle.time;
            observedLine = null;
        }

        void Banner(string title, string sub)
        {
            if (!battle) return;
            string kind = title switch
            {
                "THE CAPTAIN RISES" => "captain", "A SHRINE WAKES" => "shrine", "THE WARDEN RISES" => "warden",
                "THE DEAD CHARGE" or "THE DEMONS CHARGE" => "surge", "AN ELITE RISES" or "TWO ELITES RISE" => "elites",
                "THE DEMONS FALL BACK" or "THE DEAD FALL BACK" when battle.lordDuel => "lord",
                _ => null
            };
            if (kind != null) Note($"event kind={kind} battle={battle.time:F3} title={title}");
        }

        void LateUpdate()
        {
            if (!battle) return;
            if (result)
            {
                bool equal = initial.EqualsCurrent();
                Note($"result light {LightState.Description()}");
                Note($"restored={equal} scene={SceneManager.GetActiveScene().name} shots={shots.Count}");
                if (movie != null) movie.Dispose();
                Application.Quit(equal && (mode != "video" || segment == 2) ? 0 : 1);
                enabled = false;
                return;
            }
            if (GameState.Flow == FlowState.LevelUp)
            {
                if (GM.I.CurrentCards?.Count > 0) GameRequests.ChooseCard?.Invoke(0);
                return;
            }
            if (GameState.Flow != FlowState.Battle) return;
            float t = battle.time;
            if (!capturedPose && t >= 3f)
            {
                var forward = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
                fixedPos = cam.transform.position + forward * 12f;
                fixedRotation = cam.transform.rotation;
                fixedFov = cam.fieldOfView;
                capturedPose = true;
            }
            // For the stills stand at the starting spot, leaving the real shrine to expire.
            // In the movie and the road/court controls use the normal bot's movement.
            AutoPilot.I.SignalsDrive(mode != "video" && !battle.march && !battle.arena && !battle.regent);
            if (GameState.SigilChoiceOpen) GameRequests.ResolveSigilChoice?.Invoke(false);
            if (battle.skulls > 0 && battle.spawnedByKind.TryGetValue(battle.kCaptain.name, out int count))
            {
                if (count > skullCount && Mathf.Abs(t - Progression.SkullCaptainAt) < 1f)
                    Note($"event kind=captain battle={t:F3} title=skull reinforcement");
                skullCount = count;
            }
            var ui = GMUIRoot.Instance;
            if (!ui || !ui.battle || !ui.banner) return;
            if (!viewerReady)
            {
                viewerReady = true;
                var size = mode == "small" ? new Vector2Int(1280, 720) : new Vector2Int(1920, 1080);
                if (Screen.width != size.x || Screen.height != size.y)
                    throw new InvalidOperationException($"Expected {size.x}x{size.y}, got {Screen.width}x{Screen.height}");
            }
            ObserveLine(ui.banner);
            if (mode == "video" || mode == "small") return;
            var hud = ui.battle;
            if (t >= 15 && Once("hud"))
                Note($"hud t={t:F3} clock={Visible(hud.timerLabel)} bar={hud.holdBar.activeInHierarchy} pips={hud.eventPips.gameObject.activeInHierarchy} event={Visible(hud.eventLabel)} remaining='{hud.objectiveTimeLabel.text}' road={hud.roadBar.activeInHierarchy} objective='{hud.objectiveLabel.text}' kills='{hud.killsLabel.text}'");
            if (mode == "control") return;
            if (t < 5f && Visible(ui.banner.title) && ui.banner.group.alpha > .9f &&
                ui.banner.title.text == battle.provinceName.ToUpperInvariant()) Once("province_title");
            if (mode == "before" && Visible(ui.banner.title) && ui.banner.group.alpha > .9f &&
                ui.banner.title.text == "THE CAPTAIN RISES") Once("captain_banner");
            if (mode == "before")
            {
                if (GameState.ShrineActive && GameState.ShrineTimeLeft < 8 && GameState.ShrineTimeLeft > 1)
                    Once("shrine_fading");
                return;
            }
            if (GameState.ReapingActive && t >= 304 && Once("reaping"))
                Note($"reaping remaining='{hud.reapingTimeLabel.text}' visible={Visible(hud.reapingTimeLabel)}");
            int act = GameState.ActIndex;
            int at = act == 1 ? 60 : act == 2 ? 210 : 330;
            if (capturedPose && t >= at && Once("sky_" + act))
            {
                StageField(fixedPos);
                foreach (var cv in FindObjectsByType<Canvas>()) Mask(cv);
                Note($"fixed act={act} t={t:F3} pos={fixedPos:F3} rotation={fixedRotation:F4} fov={fixedFov:F3} {LightState.Description()} scenery={scenery.Count} masked={maskedRenderers.Count}");
            }
            else if (GameState.ShrineActive && pending.Count == 0) StageShrine(ui);
            if (mode == "field" && act == 3 && t >= 334 && !shots.Contains("palette"))
                Palette();
            if (paletteFrame)
            {
                cam.transform.SetPositionAndRotation(palettePos, paletteRotation);
                paletteFrame = false;
            }
        }

        void FieldLoaded(Scene loaded, LoadSceneMode loadMode)
        {
            scenery.Clear();
            if (!loaded.name.StartsWith("Battle_", StringComparison.Ordinal)) return;
            foreach (var root in loaded.GetRootGameObjects())
            {
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    if (!(r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer)) scenery.Add(r);
                foreach (var light in root.GetComponentsInChildren<Light>(true)) scenery.Add(light);
                foreach (var decal in root.GetComponentsInChildren<DecalProjector>(true)) scenery.Add(decal);
            }
        }

        void Mask(Behaviour component)
        {
            if (!component.enabled) return;
            maskedComponents.Add(component);
            component.enabled = false;
        }

        void StageField(Vector3 position)
        {
            if (scenery.Count == 0) throw new InvalidOperationException("Missing authored field for the still");
            gameplayPos = cam.transform.position;
            gameplayRotation = cam.transform.rotation;
            gameplayFov = cam.fieldOfView;
            fixedFrame = true;
            cam.transform.SetPositionAndRotation(position, fixedRotation);
            cam.fieldOfView = fixedFov;
            foreach (var r in FindObjectsByType<Renderer>())
            {
                if (!r.enabled || r.forceRenderingOff || scenery.Contains(r)) continue;
                r.forceRenderingOff = true;
                maskedRenderers.Add(r);
            }
            foreach (var light in FindObjectsByType<Light>())
                if (!scenery.Contains(light) && (light.renderingLayerMask & 1) != 0) Mask(light);
            foreach (var decal in FindObjectsByType<DecalProjector>())
                if (!scenery.Contains(decal)) Mask(decal);
        }

        void StageShrine(GMUIRoot ui)
        {
            var m = ui.objectiveMarker;
            if (!m || !Visible(m.captionLabel) || !capturedPose) return;
            float left = GameState.ShrineTimeLeft, alpha = m.group.alpha;
            string shot;
            if (left < 9 && left >= 7 && alpha >= .85f) shot = "shrine_fading";
            else if (left < 4 && left > 1 && alpha >= .32f && alpha <= .46f) shot = "shrine_dim";
            else return;
            if (!Once(shot)) return;

            var point = GameState.ObjectivePoint + Vector3.up * 2.5f;
            StageField(point - fixedRotation * Vector3.forward * 22f);
            m.Refresh();
            foreach (var layer in new Component[] { ui.damageNumbers, ui.placeMarkers, ui.canvas.GetComponentInChildren<GMRankMarkers>() })
                if (layer) foreach (var graphic in layer.GetComponentsInChildren<Graphic>()) Mask(graphic);
            var center = RectTransformUtility.WorldToScreenPoint(null, m.marker.position);
            Note($"marker shot={shot} remaining={left:F2} alpha={m.group.alpha:F3} count='{m.captionLabel.text}' visible={Visible(m.captionLabel)} center={center.x:F1},{center.y:F1} masked={maskedRenderers.Count}");
        }

        void RestorePlate()
        {
            if (!fixedFrame) return;
            foreach (var r in maskedRenderers) if (r) r.forceRenderingOff = false;
            foreach (var c in maskedComponents) if (c) c.enabled = true;
            maskedRenderers.Clear();
            maskedComponents.Clear();
            if (cam)
            {
                cam.transform.SetPositionAndRotation(gameplayPos, gameplayRotation);
                cam.fieldOfView = gameplayFov;
            }
            fixedFrame = false;
        }

        static bool Visible(TMPro.TMP_Text label) => label && label.isActiveAndEnabled && label.gameObject.activeInHierarchy;

        void ObserveLine(GMBannerView banner)
        {
            if (pendingLine == null) return;
            string line = Visible(banner.subtitle) && banner.group.alpha > .01f ? banner.subtitle.text : "";
            float age = battle.time - lineAt;
            if (observedLine == null)
            {
                observedLine = line;
                Note($"line-start kind={lineKind} battle={battle.time:F3} text='{line}'");
            }
            if (line != observedLine || age > 3.3f)
            {
                Note($"line-end kind={lineKind} battle={battle.time:F3} duration={age:F3} changed={line != observedLine}");
                pendingLine = null;
            }
            else if (age >= .8f && mode != "video" && Once("line_" + lineKind))
            {
                var label = banner.subtitle;
                label.ForceMeshUpdate();
                var bounds = label.textBounds;
                var r = label.rectTransform;
                var a = RectTransformUtility.WorldToScreenPoint(null, r.TransformPoint(bounds.min));
                var b = RectTransformUtility.WorldToScreenPoint(null, r.TransformPoint(bounds.max));
                // PNG coordinates, with the origin in the top-left corner.
                Note($"lettering kind={lineKind} rect={Mathf.FloorToInt(a.x)},{Screen.height-Mathf.CeilToInt(b.y)},{Mathf.CeilToInt(b.x)},{Screen.height-Mathf.FloorToInt(a.y)} rows={label.textInfo.lineCount}");
            }
        }

        bool Once(string name)
        {
            if (!shots.Add(name)) return false;
            pending.Add(name);
            return true;
        }

        // A colour witness only. March enrage and round 31 grounds do not naturally coexist on
        // this Hold. Use the shipping bodies/materials/VFX in a separately labelled proof frame.
        void Palette()
        {
            var hp = Hero.I.transform.position;
            var right = cam.transform.right;
            right.y = 0; right.Normalize();
            var forward = Vector3.Cross(right, Vector3.up);
            Vector3 Ground(Vector3 p) { p.y = Horde.GroundY(p, hp.y); return p; }
            var captain = Horde.I.Spawn(battle.kCaptain, Ground(hp - right * 2.6f + forward * 3f),
                Quaternion.LookRotation(-forward), false, 5, 0);
            var soldier = Horde.I.Spawn(battle.kHorde, Ground(hp + right * 2.6f + forward * 3f),
                Quaternion.LookRotation(-forward), false, 5, 0);
            if (!captain || !soldier) throw new InvalidOperationException("Missing palette witness bodies");
            GMFxPursuit.Enrage(soldier);
            var ground = GMFxGround.Light(Ground(hp + forward * 4f), 4f);
            var pos = hp + forward * 2.5f;
            shots.Add("palette"); // Reserve now, while the particle systems start.
            StartCoroutine(PaletteFrame(captain, soldier, ground, pos, forward));
        }

        IEnumerator PaletteFrame(Enemy captain, Enemy soldier, GMFxGround.Ground ground, Vector3 pos, Vector3 forward)
        {
            // Give the particle systems time to emit before framing the witnesses.
            yield return new WaitForSeconds(.18f);
            palettePos = pos - forward * 9f + Vector3.up * 6f;
            paletteRotation = Quaternion.LookRotation(forward * 9f - Vector3.up * 5f);
            paletteFrame = true;
            var eof = new WaitForEndOfFrame();
            do { yield return eof; } while (paletteFrame);
            bool InFrame(Vector3 point)
            {
                var v = cam.WorldToViewportPoint(point);
                return v.z > 0 && v.x > .05f && v.x < .95f && v.y > .05f && v.y < .95f;
            }
            if (!captain.Alive || !soldier.Alive || !InFrame(captain.MarkerPoint) || !InFrame(soldier.MarkerPoint) ||
                !ground.ring || !ground.ring.activeInHierarchy || !InFrame(ground.centre))
                throw new InvalidOperationException("Act 3 palette witnesses missing or outside the picture");
            Capture("palette");
            Note($"palette act={GameState.ActIndex} captain={captain.kind.name} enrage={GMFxPursuit.IsMarked(soldier)} ground={ground.alive} staged=True");
            GMFxPursuit.Unmark(soldier);
            GMFxGround.Fade(ground);
            Horde.I.Despawn(captain);
            Horde.I.Despawn(soldier);
        }

        IEnumerator Start()
        {
            var eof = new WaitForEndOfFrame();
            while (true)
            {
                yield return eof;
                try { foreach (string name in pending) Capture(name); }
                finally { pending.Clear(); RestorePlate(); }
                if (mode != "video" || !battle || segment >= Starts.Length) continue;
                float t = battle.time;
                if (movie == null && t >= Starts[segment])
                    movie = new R39SignalMovie(Path.Combine(directory, "video_" + Starts[segment]), t);
                if (movie == null) continue;
                if (t >= Ends[segment])
                {
                    movie.Close(t);
                    movie = null;
                    segment++;
                }
                else movie.Frame();
            }
        }

        void Capture(string name)
        {
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(Path.Combine(directory, name + ".png"), tex.EncodeToPNG()); }
            finally { Destroy(tex); }
            Note($"shot={name} battle={battle.time:F3}");
        }

        void OnDestroy()
        {
            RestorePlate();
            SceneManager.sceneLoaded -= FieldLoaded;
            Application.logMessageReceived -= Errors;
            GameEvents.FlowChanged -= Flow;
            GameEvents.Herald -= Herald;
            GameEvents.Banner -= Banner;
            movie?.Dispose();
        }

        // Independent readback at entry and result, including the identity of the original material.
        sealed class LightState
        {
            readonly Material sky = RenderSettings.skybox;
            readonly Color[] colours = Colours();
            readonly float[] values = Values();
            readonly (Light light, Color color, float intensity)[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None)
                .Where(l => l.type == LightType.Directional && l.gameObject.scene == SceneManager.GetActiveScene())
                .Select(l => (l, l.color, l.intensity)).ToArray();
            static Color[] Colours() => new[] { RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor,
                RenderSettings.ambientGroundColor, RenderSettings.fogColor };
            static float[] Values() => new[] { RenderSettings.ambientIntensity, RenderSettings.reflectionIntensity,
                RenderSettings.fogStartDistance, RenderSettings.fogEndDistance, RenderSettings.fogDensity };
            internal static string Description()
            {
                var sun = RenderSettings.sun;
                return FormattableString.Invariant($"sun={(sun ? sun.intensity : 0):F5} ambient={RenderSettings.ambientIntensity:F5} fog={RenderSettings.fogDensity:F5} fogRange={RenderSettings.fogStartDistance:F3}..{RenderSettings.fogEndDistance:F3}");
            }
            internal bool EqualsCurrent() => RenderSettings.skybox == sky && colours.SequenceEqual(Colours()) &&
                values.SequenceEqual(Values()) && lights.All(x => x.light && x.light.color.Equals(x.color) &&
                x.light.intensity == x.intensity);
        }
    }

    sealed class R39SignalsProofWatchdog : MonoBehaviour
    {
        float lastProgress;
        float lastClock = -1;
        void Update()
        {
            float clock = Battle.I ? Battle.I.time : -1;
            if (clock != lastClock) { lastClock = clock; lastProgress = Time.realtimeSinceStartup; }
            if (Time.realtimeSinceStartup - lastProgress > 180)
            {
                Debug.LogError("[Signals] proof stalled: " + GameState.Flow);
                Application.Quit(2);
            }
        }
    }

    // One running player and one combat timeline for both windows. AudioRenderer advances the
    // master mix by exactly the sample count for each rendered frame (including picker frames).
    sealed class R39SignalMovie : IDisposable
    {
        internal const int Fps = 30;
        static int firstFrame = -1;
        static float origin;
        internal static float AudioTime => firstFrame < 0 ? R36SoundVideo.AudioTime :
            origin + (Time.frameCount - firstFrame) / (float)Fps;
        internal static void StartClock()
        {
            origin = Time.unscaledTime;
            firstFrame = Time.frameCount;
            Time.captureFramerate = Fps;
        }
        readonly string dir;
        readonly BinaryWriter wav;
        readonly int channels, rate;
        readonly float start;
        int frames;
        long bytes;
        bool recording;

        internal R39SignalMovie(string path, float t)
        {
            dir = path;
            start = t;
            Directory.CreateDirectory(dir);
            channels = AudioSettings.speakerMode switch
            {
                AudioSpeakerMode.Mono => 1, AudioSpeakerMode.Quad => 4, AudioSpeakerMode.Surround => 5,
                AudioSpeakerMode.Mode5point1 => 6, AudioSpeakerMode.Mode7point1 => 8, _ => 2
            };
            rate = AudioSettings.outputSampleRate;
            wav = new BinaryWriter(File.Create(Path.Combine(dir, "mix.wav")));
            wav.Write(new byte[44]);
            if (!(recording = AudioRenderer.Start())) { wav.Dispose(); throw new IOException("AudioRenderer.Start failed"); }
        }

        internal void Frame()
        {
            int n = AudioRenderer.GetSampleCountForCaptureFrame();
            if (n <= 0) throw new IOException("Empty audio frame");
            using var samples = new NativeArray<float>(n * channels, Allocator.Temp);
            if (!AudioRenderer.Render(samples)) throw new IOException("AudioRenderer.Render failed");
            foreach (float sample in samples) wav.Write(sample);
            bytes += (long)samples.Length * sizeof(float);
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(Path.Combine(dir, $"f_{frames:D5}.jpg"), tex.EncodeToJPG(94)); }
            finally { UnityEngine.Object.Destroy(tex); }
            frames++;
        }

        internal void Close(float t)
        {
            Dispose();
            var summary = FormattableString.Invariant($"start={start:F3} end={t:F3} fps={Fps} frames={frames} rate={rate} channels={channels} samples={bytes / (4 * channels)}");
            File.WriteAllText(Path.Combine(dir, "capture.txt"), summary);
            Debug.Log("[Signals] video " + summary);
        }

        public void Dispose()
        {
            if (!recording) return;
            recording = false;
            AudioRenderer.Stop();
            using (wav)
            {
                wav.Seek(0, SeekOrigin.Begin);
                wav.Write(Encoding.ASCII.GetBytes("RIFF")); wav.Write(checked(36 + (int)bytes));
                wav.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); wav.Write(16); wav.Write((short)3);
                wav.Write((short)channels); wav.Write(rate); wav.Write(rate * channels * 4);
                wav.Write((short)(channels * 4)); wav.Write((short)32);
                wav.Write(Encoding.ASCII.GetBytes("data")); wav.Write(checked((int)bytes));
            }
        }
    }
}
#endif
