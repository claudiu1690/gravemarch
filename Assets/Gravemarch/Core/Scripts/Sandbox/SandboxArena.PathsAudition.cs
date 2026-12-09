#if GM_SANDBOX
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        const int AuditionFps = 60;
        static readonly int[] AuditionStillFrames = { 3, 9, 18, 36 };
        const int AuditionProbeFrames = 9;
        const string AuditionNumber = @"\d+(?:\.\d+)?";

        IEnumerator<object> PathsAuditionSteps(string output)
        {
            using var log = new StreamWriter(Path.Combine(output, "audition.log")) { AutoFlush = true };
            var sheet = Resources.FindObjectsOfTypeAll<PathsAudition>().SingleOrDefault();
            if (!sheet || sheet.rows == null || sheet.rows.Length == 0)
                throw new InvalidOperationException("The sandbox build has no PathsAudition rows.");

            var hero = Hero.I;
            Vector3 start = hero.transform.position;
            Quaternion facing = hero.transform.rotation;
            var endOfFrame = new WaitForEndOfFrame();
            int failed = 0;
            float previousCaptureDelta = Time.captureDeltaTime;
            Time.captureFramerate = AuditionFps;
            try
            {
                foreach (var mode in new[] { ForkCrowd.Off, ForkCrowd.Standing })
                {
                    hero.ResetFxTestPosition(start, facing);
                    battle.PrepareSandbox();
                    SetForkCrowd(mode);
                    yield return null;
                    yield return endOfFrame;

                    string crowd = mode == ForkCrowd.Off ? "empty" : "crowd";
                    var view = new AuditionView(CameraRig.I.cam, forkPanel, ForkUI.canvas,
                        hero.transform.position, facing * Vector3.forward);
                    string previousScale = "";
                    foreach (var row in sheet.rows)
                    {
                        string scale = row.scale == "same" ? previousScale : row.scale;
                        previousScale = scale;
                        string label = $"{row.id} {crowd}";
                        if (Regex.IsMatch(row.tint, @"\b(?:soot|black)\b", RegexOptions.IgnoreCase))
                            log.WriteLine($"{label} dark-tint=\"{row.tint}\"");

                        bool fallback = false;
                        while (true)
                        {
                            var materials = new Dictionary<(Material, Color, Color), Material>();
                            GameObject mount = null;
                            try
                            {
                                var particles = Array.Empty<ParticleSystem>();
                                var visibleParticles = Array.Empty<ParticleSystem>();
                                var renderers = Array.Empty<Renderer>();
                                Action<float> move = null;
                                float distanceDelay = float.PositiveInfinity;
                                int probeFrame = AuditionProbeFrames;
                                int lastWaitFrame = AuditionProbeFrames;
                                int enabledCount = 0;
                                bool meshMotion = false;
                                if (row.prefab)
                                {
                                    mount = new GameObject("Paths audition " + row.id);
                                    mount.SetActive(false);
                                    var effect = Instantiate(row.prefab, mount.transform, false);
                                    effect.name = row.prefab.name;
                                    effect.transform.localPosition = Vector3.zero;
                                    // Strip pack behaviours before activation so their Awake cannot drive the preview.
                                    foreach (var script in effect.GetComponentsInChildren<MonoBehaviour>(true))
                                        if (script) DestroyImmediate(script);
                                    foreach (var collider in effect.GetComponentsInChildren<Collider>(true))
                                        collider.enabled = false;
                                    foreach (var audio in effect.GetComponentsInChildren<AudioSource>(true))
                                        audio.enabled = false;

                                    var systems = effect.GetComponentsInChildren<ParticleSystem>(true);
                                    var found = effect.GetComponentsInChildren<Renderer>(true);
                                    meshMotion = systems.Length == 0 && found.Any(r => r is MeshRenderer or SkinnedMeshRenderer);
                                    KeepAuditionLayers(row, effect, found, systems, fallback);
                                    mount.SetActive(true);
                                    var enabled = found.Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
                                    enabledCount = enabled.Length;
                                    renderers = enabled.Where(AuditionRendererVisible).ToArray();
                                    log.WriteLine($"{label} layers-kept=\"{row.layersKept}\" " +
                                        $"children=[{string.Join(", ", effect.GetComponentsInChildren<Transform>(true).Skip(1).Select(PathOf))}] " +
                                        $"renderers-found=[{string.Join(", ", found.Select(r => PathOf(r.transform)))}] " +
                                        $"enabled=[{string.Join(", ", enabled.Select(r => PathOf(r.transform)))}]");
                                    if (renderers.Length == 0 && !fallback)
                                    {
                                        fallback = true;
                                        log.WriteLine($"{label} fallback=all reason=no-renderer");
                                        continue;
                                    }

                                    particles = systems.Where(p => p.gameObject.activeInHierarchy).ToArray();
                                    visibleParticles = renderers.OfType<ParticleSystemRenderer>()
                                        .Select(r => r.GetComponent<ParticleSystem>()).ToArray();
                                    distanceDelay = particles.Where(p => p.emission.enabled && AuditionCurveMax(p.emission.rateOverDistance) > 0f)
                                        .Select(AuditionStartDelay).DefaultIfEmpty(float.PositiveInfinity).Min();
                                    // A kept layer with an authored delay gets a full probe after the delay.
                                    float startDelay = visibleParticles.Select(AuditionStartDelay).DefaultIfEmpty().Min();
                                    probeFrame += Mathf.CeilToInt(startDelay * AuditionFps);
                                    float wait = particles.Where(p => p.emission.enabled).Select(AuditionEmissionWindow)
                                        .DefaultIfEmpty().Max();
                                    lastWaitFrame = Mathf.Max(probeFrame, Mathf.CeilToInt(wait * AuditionFps) + AuditionProbeFrames);

                                    var (position, height, travel) = AuditionPlacement(row, view, !float.IsPositiveInfinity(distanceDelay));
                                    mount.transform.SetPositionAndRotation(position + Vector3.up * height, facing);
                                    PrepareAuditionParticles(systems, travel.sqrMagnitude > .001f);
                                    TintAudition(renderers, row.tint, materials);
                                    mount.transform.localScale = AuditionScale(row, scale, renderers, visibleParticles);
                                    if (meshMotion)
                                        move = AuditionMeshMotion(row, mount.transform, renderers, view, position, facing);
                                    else
                                        move = time => mount.transform.position = Vector3.Lerp(position, position + travel,
                                            Mathf.Clamp01(time / .6f)) + Vector3.up * height;
                                    move(0f);
                                    SeatAuditionContactLayers(renderers, position);
                                    foreach (var particle in particles) particle.Clear(false);
                                    foreach (var particle in particles) particle.Play(true);

                                    string PathOf(Transform child) => child == effect.transform ? child.name :
                                        PathOf(child.parent) + "/" + child.name;
                                }
                                else log.WriteLine($"{label} layers-kept=\"{row.layersKept}\" children=[] renderers-found=[] enabled=[]");

                                bool needsParticles = row.prefab && !meshMotion && renderers.Length > 0;
                                int first = needsParticles ? -1 : 0;
                                bool timedOut = false;
                                int peak = 0;
                                int visiblePeak = 0;
                                var stillCounts = new int[AuditionStillFrames.Length];
                                for (int frame = 1, still = 0; still < AuditionStillFrames.Length; frame++)
                                {
                                    yield return null;
                                    float motionTime = first >= 0 ? (frame - first) / (float)AuditionFps : 0f;
                                    if (!float.IsPositiveInfinity(distanceDelay))
                                        motionTime = Mathf.Max(motionTime, frame / (float)AuditionFps - distanceDelay);
                                    move?.Invoke(motionTime);
                                    yield return endOfFrame;

                                    int live = particles.Sum(p => p.particleCount);
                                    int visible = visibleParticles.Sum(p => p.particleCount);
                                    peak = Mathf.Max(peak, live);
                                    visiblePeak = Mathf.Max(visiblePeak, visible);
                                    if (first < 0 && visible > 0) first = frame;
                                    if (first < 0 && frame == probeFrame && !fallback)
                                    {
                                        fallback = true;
                                        log.WriteLine($"{label} fallback=all reason=no-rendered-particles " +
                                            $"probe-frame={probeFrame} particles-max={peak}");
                                        break;
                                    }
                                    if (first < 0 && frame == lastWaitFrame)
                                    {
                                        timedOut = true;
                                        first = frame;
                                    }
                                    if (first >= 0 && frame - first == AuditionStillFrames[still])
                                    {
                                        stillCounts[still] = visible;
                                        ClipCapture.WriteStill(Path.Combine(output, $"{row.id}_{crowd}_{++still}.png"));
                                    }
                                }
                                if (first < 0) continue;

                                string status = !row.prefab ? "missing" : renderers.Length == 0 ? "no-renderer" :
                                    timedOut ? "no-emission" : "ok";
                                if (status != "ok") failed++;
                                log.WriteLine($"{label} {status} particles-max={peak} visible-particles-max={visiblePeak} " +
                                    $"particles-at-stills={string.Join("/", stillCounts)} renderers-enabled={enabledCount} " +
                                    $"drawable-renderers={renderers.Length} first-emission-frame={(needsParticles && !timedOut ? first.ToString() : "none")} " +
                                    $"fallback={(fallback ? "yes" : "no")} mode={(meshMotion ? "mesh-motion" : "particles")}");
                                break;
                            }
                            finally
                            {
                                if (mount) { mount.SetActive(false); Destroy(mount); }
                                foreach (var material in materials.Values) Destroy(material);
                            }
                        }
                        yield return new WaitForSeconds(.3f);
                    }
                }
            }
            finally { Time.captureDeltaTime = previousCaptureDelta; }

            int missing = sheet.rows.Count(row => !row.prefab);
            string summary = $"Audition complete | rows={sheet.rows.Length} missing={missing} failed-views={failed}";
            log.WriteLine(summary);
            Debug.Log(summary);
            Application.Quit(failed == 0 ? 0 : 1);
        }

        sealed class AuditionView
        {
            readonly Camera camera;
            readonly Rect visible;
            internal readonly Vector3 hero, forward;

            internal AuditionView(Camera camera, RectTransform panel, Canvas canvas, Vector3 hero, Vector3 forward)
            {
                this.camera = camera;
                this.hero = hero;
                this.forward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
                var corners = new Vector3[4];
                panel.GetWorldCorners(corners);
                var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                float panelRight = corners.Max(p => RectTransformUtility.WorldToScreenPoint(uiCamera, p).x);
                var screen = camera.pixelRect;
                visible = Rect.MinMaxRect(panelRight + .035f * screen.width, screen.yMin + .075f * screen.height,
                    screen.xMax - .06f * screen.width, screen.yMax - .075f * screen.height);
            }

            internal Vector3 GroundInView(Vector3 wanted, float height)
            {
                var right = Vector3.Cross(Vector3.up, forward);
                var offset = wanted - hero;
                float ahead = Mathf.Clamp(Vector3.Dot(offset, forward), 1f, 6f);
                float span = Mathf.Sqrt(36f - ahead * ahead);
                float side = Mathf.Clamp(Vector3.Dot(offset, right), -span, span);
                wanted = OnGround(hero + forward * ahead + right * side);
                if (Fits(wanted)) return wanted;

                // Find the closest legal ground point when a foe or path sits behind the panel.
                Vector3 best = default;
                float bestDistance = float.PositiveInfinity;
                for (float depth = 1f; depth <= 6f; depth += .25f)
                for (float lateral = -6f; lateral <= 6f; lateral += .25f)
                {
                    if (depth * depth + lateral * lateral > 36f) continue;
                    float distance = (depth - ahead) * (depth - ahead) + (lateral - side) * (lateral - side);
                    if (distance >= bestDistance) continue;
                    var point = hero + forward * depth + right * lateral;
                    if (!Fits(point)) continue;
                    point = OnGround(point);
                    if (!Fits(point)) continue;
                    best = point;
                    bestDistance = distance;
                }
                if (float.IsPositiveInfinity(bestDistance))
                    throw new InvalidOperationException("The audition camera has no visible ground 1–6 m in front of the hero.");
                return best;

                Vector3 OnGround(Vector3 point)
                {
                    point.y = Horde.GroundY(point, hero.y);
                    return point;
                }
                bool Fits(Vector3 point) => InView(point) && InView(point + Vector3.up * height);
                bool InView(Vector3 point)
                {
                    var screenPoint = camera.WorldToScreenPoint(point);
                    return screenPoint.z > camera.nearClipPlane && visible.Contains(screenPoint);
                }
            }
        }

        static (Vector3 position, float height, Vector3 travel) AuditionPlacement(PathsAudition.Row row, AuditionView view,
            bool distanceEmission)
        {
            var start = view.hero;
            var forward = view.forward;
            var travel = Regex.Match(row.moment, $@"\btravel\s+({AuditionNumber})\s*m\b", RegexOptions.IgnoreCase);
            float reach = travel.Success ? AuditionValue(travel.Groups[1].Value) : row.key switch
            {
                "harvest.b.blade" or "harvest.b.trail" or "rimestomp.b.road" => 5f,
                "headsmansleap.b.streak" or "warcry.b.front" => 4f,
                "warcry.a.feed" => -2.5f,
                _ => distanceEmission ? 3f : 0f
            };
            string cue = row.moment + " " + row.key;
            bool Matches(string terms) => Regex.IsMatch(cue, $@"\b(?:{terms})\b", RegexOptions.IgnoreCase);
            bool onGround = Matches("ground|road|wake|rim|circle|feet|landing|lands|scorch|flame|spikes|cinders|" +
                "streaks|markers?|patches|skid|pool|crater|end cap|mist|motes|frost|powder|shins");
            bool onFoe = Matches("foe|hit|mark|corpse|execution|tally");
            float height = onGround ? .04f : Matches("mouth|breath|cry") ? 1.6f : 1.1f;
            if (row.key is "doomingblow.strand" or "doomingblow.b.count") height = 2.05f;
            if (row.key is "headsmansleap.a.mark" or "doomingblow.b.shaft") height = .06f;
            float ahead = reach < 0f ? 3.5f : reach > 0f ? 1f : onGround ? 2.2f : 1.2f;
            var wanted = start + forward * ahead;
            if (onFoe && reach == 0f)
            {
                var foe = Enemy.All.Where(e => e && e.Alive && Vector3.Dot(e.Pos - start, forward) >= 1f)
                    .OrderBy(e => Vector3.SqrMagnitude(e.Pos - (start + forward * 2.5f))).FirstOrDefault();
                wanted = foe ? foe.Pos : start + forward * 2.5f;
            }
            if (Matches("end cap|lands")) wanted = start + forward * 6f;
            var origin = view.GroundInView(wanted, height);
            var target = reach == 0f ? origin : view.GroundInView(wanted + forward * reach, height);
            return (origin, height, target - origin);
        }

        static void KeepAuditionLayers(PathsAudition.Row row, GameObject effect, Renderer[] renderers,
            ParticleSystem[] particles, bool fallback)
        {
            bool all = fallback || string.IsNullOrWhiteSpace(row.layersKept) ||
                row.layersKept.Equals("all", StringComparison.OrdinalIgnoreCase);
            string layers = row.id switch
            {
                "8d" => "FX_Fire_Blue_Small_01, FX_Fire_Small_Embers_01",
                "8e" => "FX_Fire_Small_01, FX_Fire_Small_Embers_01",
                "10e" => "FX_Hell_Rocks_Floating_01",
                "15b" => "FX_Flame_Booster_01, FX_Flame_Booster_Embers_01",
                _ => row.layersKept
            };
            bool meshOnly = Regex.IsMatch(layers, @"^mesh\b", RegexOptions.IgnoreCase);
            var names = Regex.Replace(layers, @"\([^)]*\)|\b(?:only|low|held|on the rise)\b", "")
                .Split(',', ';').Select(name => name.Trim()).Where(name => name.Length > 0)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var selected = new HashSet<Transform>();
            foreach (var renderer in renderers)
            {
                bool keep = all || (meshOnly ? renderer is MeshRenderer or SkinnedMeshRenderer :
                    names.Contains(renderer.name) && MatchesAuthoredLayer(row.id, renderer));
                renderer.enabled = keep;
                renderer.forceRenderingOff = !keep;
                if (keep) selected.Add(renderer.transform);
            }
            var playback = particles.Where(p => all || selected.Contains(p.transform)).ToHashSet();
            // A hidden upstream emitter can drive a visible child through its sub-emitter module.
            bool added;
            do
            {
                added = false;
                foreach (var particle in particles)
                {
                    if (playback.Contains(particle)) continue;
                    var sub = particle.subEmitters;
                    if (!sub.enabled) continue;
                    for (int i = 0; i < sub.subEmittersCount; i++)
                    {
                        if (!playback.Contains(sub.GetSubEmitterSystem(i))) continue;
                        added |= playback.Add(particle);
                        break;
                    }
                }
            } while (added);

            var ancestors = new HashSet<Transform> { effect.transform };
            foreach (var kept in selected.Concat(playback.Select(p => p.transform)))
                for (var node = kept; node != effect.transform.parent; node = node.parent)
                    ancestors.Add(node);
            foreach (var particle in particles)
            {
                var main = particle.main;
                main.playOnAwake = false;
                var sub = particle.subEmitters;
                for (int i = sub.subEmittersCount - 1; i >= 0; i--)
                    if (!playback.Contains(sub.GetSubEmitterSystem(i))) sub.RemoveSubEmitter(i);
                if (playback.Contains(particle)) continue;
                var emission = particle.emission;
                emission.enabled = false;
            }
            if (!all)
                foreach (var light in effect.GetComponentsInChildren<Light>(true))
                    if (!selected.Contains(light.transform)) light.enabled = false;
            foreach (var child in effect.GetComponentsInChildren<Transform>(true))
                child.gameObject.SetActive(all || ancestors.Contains(child));
        }

        static bool MatchesAuthoredLayer(string id, Renderer renderer) => id switch
        {
            "3g" => renderer.transform.parent.name == "Sword Slash 10",
            "9c" when renderer.name == "Dissolve" => renderer.transform.parent.name == "Sword Slash 21",
            "10b" => renderer.transform.parent.name == "Prick" && renderer is ParticleSystemRenderer trail && trail.mesh,
            "10d" when renderer.name == "Derbis" => renderer.transform.parent.name == "GroundCrack",
            _ => true
        };

        static bool AuditionRendererVisible(Renderer renderer) =>
            renderer.enabled && renderer.gameObject.activeInHierarchy &&
            (renderer is not ParticleSystemRenderer particle || particle.renderMode != ParticleSystemRenderMode.None ||
                particle.GetComponent<ParticleSystem>().trails.enabled);

        static void PrepareAuditionParticles(ParticleSystem[] particles, bool travelling)
        {
            uint seed = 1;
            foreach (var particle in particles)
            {
                var main = particle.main;
                main.stopAction = ParticleSystemStopAction.None;
                main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.useUnscaledTime = false;
                if (travelling) main.simulationSpace = ParticleSystemSimulationSpace.World;
                particle.useAutoRandomSeed = false;
                particle.randomSeed = seed++;
            }
        }

        static float AuditionCurveMax(ParticleSystem.MinMaxCurve curve)
        {
            static float Peak(AnimationCurve values) => values.keys.Select(key => key.value).DefaultIfEmpty().Max();
            return curve.mode switch
            {
                ParticleSystemCurveMode.TwoConstants => Mathf.Max(curve.constantMin, curve.constantMax),
                ParticleSystemCurveMode.Curve => Peak(curve.curve) * curve.curveMultiplier,
                ParticleSystemCurveMode.TwoCurves => Mathf.Max(Peak(curve.curveMin), Peak(curve.curveMax)) * curve.curveMultiplier,
                _ => curve.constant
            };
        }

        static float AuditionStartDelay(ParticleSystem p) =>
            Mathf.Max(0f, AuditionCurveMax(p.main.startDelay)) / Mathf.Max(.01f, p.main.simulationSpeed);

        static float AuditionEmissionWindow(ParticleSystem particle)
        {
            var main = particle.main;
            var rate = particle.emission.rateOverTime;
            float cycle = main.duration;
            // Sparse continuous effects (e.g. 0.1 particles/s in a 5 s loop) can need several loops.
            if (main.loop && rate.mode is ParticleSystemCurveMode.Constant or ParticleSystemCurveMode.TwoConstants)
            {
                float slowest = rate.mode == ParticleSystemCurveMode.Constant ? rate.constant :
                    Mathf.Min(rate.constantMin, rate.constantMax);
                if (slowest > 0f) cycle = Mathf.Max(cycle, 1f / slowest);
            }
            return AuditionStartDelay(particle) + cycle / Mathf.Max(.01f, main.simulationSpeed);
        }

        static Action<float> AuditionMeshMotion(PathsAudition.Row row, Transform mount, Renderer[] renderers,
            AuditionView view, Vector3 position, Quaternion facing)
        {
            if (renderers.Length == 0) return _ => { };
            // Measure in mount space so off-centre pivots cannot lower a planted mesh through the floor.
            Bounds bounds = default;
            bool first = true;
            foreach (var renderer in renderers)
            {
                var box = renderer.localBounds;
                var toMount = mount.worldToLocalMatrix * renderer.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    var sign = new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f,
                        (corner & 4) == 0 ? -1f : 1f);
                    var point = toMount.MultiplyPoint3x4(box.center + Vector3.Scale(box.extents, sign));
                    if (first) { bounds = new Bounds(point, Vector3.zero); first = false; }
                    else bounds.Encapsulate(point);
                }
            }
            var size = Vector3.Scale(bounds.size, mount.localScale);
            float span = Mathf.Max(size.x, size.y, size.z);
            if (span > .001f && span < .3f) mount.localScale *= .3f / span;
            var centre = Vector3.Scale(bounds.center, mount.localScale);
            var extents = Vector3.Scale(bounds.extents, mount.localScale);

            var forward = view.forward;
            return row.key switch
            {
                "harvest.b.blade" => time =>
                {
                    var point = position + forward * (5f * Mathf.Clamp01(time / .6f));
                    var spin = Quaternion.AngleAxis(720f * time, Vector3.up);
                    Pose(point, 1.05f, spin * facing * Quaternion.Euler(90f, 0f, 0f));
                },
                "shatterblow.b.blocks" => time =>
                {
                    float progress = Mathf.Clamp01(time / .4f);
                    var point = position + forward * (4f * progress);
                    Pose(point, .22f + .35f * Mathf.Sin(Mathf.PI * progress),
                        facing * Quaternion.Euler(720f * time, 360f * time, 0f));
                },
                "doomingblow.b.count" => time =>
                    Pose(position, 2.05f + .25f * Mathf.Clamp01(time / .15f),
                        facing * Quaternion.Euler(180f, 90f * time, 0f)),
                "doomingblow.b.end" or "gravecircle.b.stakes" => PlantMotion(),
                "bulwark.a.plate" => time =>
                {
                    // Orbit on the forward side of the Knight so the shield stays clear of the panel.
                    var orbit = Quaternion.AngleAxis(Mathf.Lerp(-34f, 34f, time / .6f), Vector3.up);
                    var point = view.hero + orbit * forward * 1.25f;
                    Pose(point, Mathf.Lerp(.35f, 1.25f, time / .18f), orbit * facing);
                },
                "rimestomp.b.cap" or "gravequake.b.spikes" => time =>
                {
                    float halfHeight = HalfHeight(facing);
                    Pose(position, Mathf.Lerp(-halfHeight * .35f, halfHeight, time / .15f), facing);
                },
                _ => time => Pose(position, HalfHeight(facing), facing * Quaternion.AngleAxis(time * 70f, Vector3.up))
            };

            float HalfHeight(Quaternion rotation)
            {
                var up = Quaternion.Inverse(rotation) * Vector3.up;
                return Mathf.Abs(up.x) * extents.x + Mathf.Abs(up.y) * extents.y + Mathf.Abs(up.z) * extents.z;
            }

            Action<float> PlantMotion()
            {
                var rotation = row.key == "doomingblow.b.end" || row.id == "14d"
                    ? facing * Quaternion.Euler(180f, 0f, 0f) : facing;
                float plantedHeight = HalfHeight(rotation) * (row.id == "14d" ? 1f / 3f : 1f);
                var landing = view.GroundInView(position, plantedHeight + 3f);
                return time =>
                {
                    float fall = Mathf.Clamp01(time / .12f);
                    Pose(landing, plantedHeight + 3f * (1f - fall * fall), rotation);
                };
            }

            void Pose(Vector3 point, float height, Quaternion rotation)
            {
                var ground = view.GroundInView(point, Mathf.Max(0f, height));
                mount.SetPositionAndRotation(ground + Vector3.up * height - rotation * centre, rotation);
            }
        }

        static void SeatAuditionContactLayers(Renderer[] renderers, Vector3 position)
        {
            if (!renderers.Any(NeedsFloor)) return;
            bool found = Physics.Raycast(position + Vector3.up * 4f, Vector3.down, out var hit, 12f,
                Horde.GroundMask, QueryTriggerInteraction.Ignore) && hit.normal.y > .1f;
            var normal = found ? hit.normal : Vector3.up;
            var plane = new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(normal, found ? hit.point : position));
            var block = new MaterialPropertyBlock();
            foreach (var renderer in renderers.Where(NeedsFloor))
            {
                renderer.GetPropertyBlock(block);
                block.SetVector("_ContactPlane", plane);
                renderer.SetPropertyBlock(block);
            }

            static bool NeedsFloor(Renderer renderer) => renderer.sharedMaterials.Any(material =>
                material && material.HasProperty("_ReceiverTest") && material.GetFloat("_ReceiverTest") == 4f);
        }

        static Vector3 AuditionScale(PathsAudition.Row row, string scale, Renderer[] renderers, ParticleSystem[] particles)
        {
            var factor = Regex.Match(scale, $@"^(?<value>{AuditionNumber})(?:\s+to\s+(?<end>{AuditionNumber}))?(?![\d.])");
            if (factor.Success && !Regex.IsMatch(scale.Substring(factor.Length), @"^\s*(cm|m)\b"))
                return Vector3.one * AuditionRange(factor);
            var stretch = Regex.Match(scale, $@"^stretched x({AuditionNumber})");
            if (stretch.Success) return new Vector3(1f, 1f, AuditionValue(stretch.Groups[1].Value));

            var dimensions = Regex.Matches(scale, $@"(?<value>{AuditionNumber})(?:\s+to\s+(?<end>{AuditionNumber}))?\s*(?<unit>cm|m)\b(?:\s+(?<axis>tall|wide|radius))?");
            if (dimensions.Count == 0 || scale.StartsWith("one per", StringComparison.Ordinal)) return Vector3.one;
            foreach (var particle in particles)
                particle.Simulate(AuditionStartDelay(particle) + .15f, false, true, false);
            Bounds? bounds = null;
            foreach (var renderer in renderers)
            {
                if (renderer is ParticleSystemRenderer && renderer.GetComponent<ParticleSystem>().particleCount == 0) continue;
                if (bounds is Bounds combined) { combined.Encapsulate(renderer.bounds); bounds = combined; }
                else bounds = renderer.bounds;
            }
            foreach (var particle in particles) particle.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (!bounds.HasValue) return Vector3.one;
            var size = bounds.Value.size;
            float width = Mathf.Max(size.x, size.z);
            var result = Vector3.one;
            foreach (Match dimension in dimensions)
            {
                float metres = AuditionRange(dimension) * (dimension.Groups["unit"].Value == "cm" ? .01f : 1f);
                string axis = dimension.Groups["axis"].Value;
                if (axis == "tall" && size.y > .05f) result.y = metres / size.y;
                else if (axis != "tall" && width > .05f) result.x = result.z = metres * (axis == "radius" ? 2f : 1f) / width;
            }
            if (row.id == "8a" && width > .05f)
                return new Vector3(result.x, 1f, 4f / width);
            if (dimensions.Count > 1 || dimensions[0].Groups["axis"].Value == "radius") return result;
            return Vector3.one * (dimensions[0].Groups["axis"].Value == "tall" ? result.y : result.x);
        }

        static float AuditionValue(string text) => float.Parse(text, CultureInfo.InvariantCulture);

        static float AuditionRange(Match match)
        {
            float first = AuditionValue(match.Groups["value"].Value);
            return match.Groups["end"].Success ? (first + AuditionValue(match.Groups["end"].Value)) * .5f : first;
        }

        static Color? AuditionTint(string word) => word switch
        {
            "steel" => new Color(.85f, .88f, .92f),
            "gold" => new Color(.95f, .75f, .30f),
            "dark blood" or "wine" => new Color(.45f, .02f, .03f),
            "ivory" or "bone" => new Color(.88f, .85f, .72f),
            "frost" or "frosted" or "ice" => new Color(.60f, .85f, 1f),
            "soot" or "black" => new Color(.12f, .11f, .10f),
            "dust" => new Color(.60f, .55f, .45f),
            "brass" => new Color(.72f, .55f, .24f),
            "pale edge" => new Color(.88f, .80f, .79f),
            _ => null
        };

        static void TintAudition(Renderer[] renderers, string text, Dictionary<(Material, Color, Color), Material> copies)
        {
            var words = Regex.Matches(text.ToLowerInvariant(),
                @"\b(?:none|steel|gold|dark blood|wine|ivory|bone|frost|frosted|ice|soot|black|dust|brass|pale edge)\b");
            if (words.Count == 0 || AuditionTint(words[0].Value) is not Color tint) return;
            Color accent = words.Count > 1 ? AuditionTint(words[1].Value) ?? tint : tint;
            bool sootTail = text.IndexOf("soot tail", StringComparison.OrdinalIgnoreCase) >= 0;
            foreach (var renderer in renderers)
            {
                bool edge = Regex.IsMatch(renderer.name, "spark|ember|edge|tip|glint|flare|core", RegexOptions.IgnoreCase);
                bool tail = sootTail && Regex.IsMatch(renderer.name, "tail|trail|streak", RegexOptions.IgnoreCase);
                Color layerTint = edge ? accent : tint;
                Color layerAccent = tail ? AuditionTint("soot").Value : accent;
                var materials = renderer.sharedMaterials;
                var particles = renderer as ParticleSystemRenderer;
                var trail = particles ? particles.trailMaterial : null;
                for (int i = 0; i < materials.Length; i++) materials[i] = Copy(materials[i], layerTint, layerAccent);
                renderer.sharedMaterials = materials;
                if (trail) particles.trailMaterial = Copy(trail, layerAccent, layerAccent);
            }

            Material Copy(Material source, Color layerTint, Color layerAccent)
            {
                if (!source) return null;
                var key = (source, layerTint, layerAccent);
                if (copies.TryGetValue(key, out var copy)) return copy;
                copy = new Material(source);
                var shader = copy.shader;
                bool toolkit = copy.HasProperty("_ShapeColor");
                for (int i = 0; i < shader.GetPropertyCount(); i++)
                {
                    if (shader.GetPropertyType(i) != ShaderPropertyType.Color) continue;
                    int property = shader.GetPropertyNameId(i);
                    string name = shader.GetPropertyName(i);
                    Color? ink = name switch
                    {
                        "_Color" when toolkit => Color.white,
                        "_Color" or "_BaseColor" or "_Tint" or "_TintColor" or "_Albedo_Color" or "_AlbedoColor" or
                            "_MainColor" or "_ShapeColor" or "_ColorCore" or "_ColorMid" or "_ColorBody" => layerTint,
                        "_Shape2Color" or "_Shape3Color" or "_ColorEdge" or "_ColorRoot" or "_ColorTip" or
                            "_EmissionColor" or "_GlowColor" or "_RimColor" or "_FadeBurnColor" => layerAccent,
                        _ => null
                    };
                    if (!ink.HasValue) continue;
                    var original = copy.GetColor(property);
                    var color = ink.Value * original.maxColorComponent;
                    color.a = original.a;
                    copy.SetColor(property, color);
                }
                copies.Add(key, copy);
                return copy;
            }
        }
    }
}
#endif
