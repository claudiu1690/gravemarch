#if GM_SANDBOX
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        internal void RecordFxTiming(string id, string stage, string clip, float clipTime, float clipContact, float speed)
        {
            fxTest?.Timing(id, stage, clip, clipTime, clipContact, speed);
            animTest?.Timing(id, stage, clip, clipTime, clipContact);
            LogEvent(id, stage, FormattableString.Invariant(
                $"frame={Time.frameCount} clip={clip} observed={clipTime:F4} contact={clipContact:F4} speed={speed:F3}"));
        }

        internal bool TakeFxTestSwing() => fxTest?.TakeSwing() == true;
        internal void RecordCleaveWindup(string clip, float start, float contact, float speed)
            => fxTest?.Timing("cleave", "cast_start", clip, start, contact, speed);
        internal void RecordAbilityFx(string id, Hero hero)
        {
            fxTest?.AbilityFx(id, hero);
            animTest?.AbilityFx(id, hero);
        }

        internal void RecordFxPrefab(string key, string profile, GameObject prefab, GameObject instance)
        {
            ForkPlayEffect();
            reviewCast?.effects.Add((key, Time.timeAsDouble));
            fxTest?.Prefab(key, profile, prefab, instance);
            animTest?.Effect(key, profile);
        }

        internal void RecordFxTrace(string key, GameObject source, Material material)
        {
            ForkPlayEffect();
            reviewCast?.effects.Add((key, Time.timeAsDouble));
            fxTest?.Trace(key, source, material);
            animTest?.Effect(key, "weapon path");
        }

        internal void RecordKnightBladeFrame(Hero hero, bool flurry, bool harvest) => fxTest?.BladeFrame(hero, flurry, harvest);

        sealed class FxTest
        {
            const int CaptureRate = 60, IntervalMs = 50, LastMs = 800, FramesPerShot = CaptureRate * IntervalMs / 1000;
            const int ShatterPostContactMs = 150;
            static readonly int[] ContactOffsets = { 0, 50, 150, 300 };
            static readonly (string skill, string variant)[] Cases = {
                ("rimesweep", ""), ("shatterblow", ""), ("markingthrust", ""), ("headsmansleap", ""),
                ("rendingflurry", ""), ("bonebreaker", ""), ("gravequake", "crack"),
                ("harvest", ""), ("cleave", ""),
                ("rimesweep", "wake"), ("gravequake", "aftershock"),
                ("cleave", "shockwave"), ("cleave", "verdict")
            };
            readonly (string skill, string variant)[] heldCases;
            readonly bool referencesOnly = Environment.GetCommandLineArgs().Contains("-sorcreferences");
            readonly HashSet<string> referenceSkills = new();
            int VariantsPerWeapon => referencesOnly ? heldCases.Length : heldCases.Length * 2;
            readonly SandboxArena arena;
            readonly string folder = Path.Combine(SaveFolder, "fxtest");
            readonly StringBuilder report = new();
            readonly SortedDictionary<string, int> marks = new(StringComparer.Ordinal);
            readonly HashSet<string> phaseFxLayers = new(StringComparer.Ordinal);
            readonly Dictionary<string, int> phaseSpawns = new(StringComparer.Ordinal);
            readonly Queue<string> captures = new();
            readonly List<(string stem, int frame, int offset)> comparisons = new();
            readonly List<RendererAudit> activeAudit = new();
            readonly StringBuilder audit = new();
            readonly StringBuilder visibility = new();
            readonly StringBuilder poses = new();
            readonly float previousCaptureDelta = Time.captureDeltaTime;
            CameraCapture cameraCapture;
            readonly Quaternion facing;
            readonly Vector3 home;
            string weapon, skill, variant, failure;
            int phase = -1, requestFrame, startFrame = -1, shot;
            int contactFrame, flurryContacts, flurryEffects, flurryVisuals;
            readonly float[] flurryTurn = new float[2];
            Vector3 previousTip;
            Vector3 heldScale;
            float heldBladeLength;
            float previousBladeTime, harvestTurn;
            int harvestFrames;
            float latestContact;
            double started, startedWall, deadline;
            float sourceContact;
            bool crowd, swing, spawned, resolved, done;
            int compared, plannedComparisons, auditFlags;
            Enemy captain;

            sealed class RendererAudit
            {
                internal Renderer renderer;
                internal string row;
                internal Vector3 max;
                internal Vector3 nativeRendererScale, startSizeRatio;
                internal float emission;
                internal bool emitted, materialChanged;
                internal ParticleSystem particles;
            }
            OwnedSkill configuredSkill;
            OwnedSkill originalFork;

            internal FxTest(SandboxArena arena, bool validFx)
            {
                this.arena = arena;
                if (!validFx) failure = "The Knight effect source audit failed. See fxtest_unique.txt and the player log.";
                facing = Hero.I.transform.rotation;
                home = Hero.I.transform.position;
                Application.runInBackground = true;
                Time.captureFramerate = CaptureRate;
                report.AppendLine("weapon\tskill\tsetup\tvariant\tevent\tframe\tgame_s\twall_s\tcast_ms\twall_cast_ms\tclip\tclip_s\tcontact_clip_s\tnominal_speed");
                visibility.AppendLine("High battle camera, same pose with and without Knight renderers. Coverage is the percentage of pixels whose RGB changes by at least 8/255.");
                visibility.AppendLine("take	contact offset ms	coverage %	peak luma gain pp	white span at hero depth m	flags");
                audit.AppendLine("take	instance	key	guid	renderer	max scale X	max scale Y	max scale Z	peak emissive gain	particles observed	flags");
                poses.AppendLine("skill\tsetup\tframe\tclip or spin s\tgrip xyz (relative to hero)\ttip xyz (relative to hero)\ttip radius m\toutward dot\tgrip to tip m");
                var available = Cases.Where(test => arena.byId.ContainsKey(test.skill));
                heldCases = referencesOnly ? available.GroupBy(test => test.skill).Select(group => group.First()).ToArray() : available.ToArray();
                foreach (string id in Cases.Select(test => test.skill).Distinct())
                    if (!arena.byId.ContainsKey(id)) report.AppendLine($"# Skipped {id}: not held.");
                arena.StartCoroutine(CaptureFrames());
            }

            internal void RestoreCaptureRate()
            {
                RestoreVariant();
                Time.captureDeltaTime = previousCaptureDelta;
                cameraCapture?.Dispose();
                cameraCapture = null;
            }

            IEnumerator CaptureFrames()
            {
                var endOfFrame = new WaitForEndOfFrame();
                while (!done)
                {
                    yield return endOfFrame;
                    foreach (var entry in activeAudit) Sample(entry);
                    if (captures.Count == 0 && !comparisons.Any(item => item.frame <= Time.frameCount)) continue;
                    try
                    {
                        cameraCapture ??= new CameraCapture();
                        while (captures.Count > 0) cameraCapture.Write(CameraRig.I.cam, captures.Dequeue());
                        for (int i = 0; i < comparisons.Count;)
                        {
                            var (stem, frame, offset) = comparisons[i];
                            if (frame > Time.frameCount) { i++; continue; }
                            comparisons.RemoveAt(i);
                            if (frame != Time.frameCount) throw new InvalidOperationException($"Missed paired frame {frame} for {stem}.");
                            if (referencesOnly)
                            {
                                cameraCapture.Write(CameraRig.I.cam, Path.Combine(folder, "current_" + skill + ".png"));
                                referenceSkills.Add(skill);
                                compared++;
                                continue;
                            }
                            var (coverage, peak, whiteSpan, edge) = cameraCapture.CompareEffects(CameraRig.I.cam,
                                Path.Combine(folder, $"{stem}_contact_plus_{offset:D3}"));
                            string flags = (whiteSpan > .30f ? "WHITE CLIP " : "") + (edge ? "EDGE LIGHT" : "");
                            compared++;
                            visibility.AppendLine(FormattableString.Invariant($"{stem}	{offset}	{coverage:F3}	{peak:F2}	{whiteSpan:F3}	{flags.Trim()}"));
                        }
                    }
                    catch (Exception error)
                    {
                        failure = error.Message;
                        yield break;
                    }
                }
            }

            internal void Tick(Hero hero)
            {
                if (done) return;
                try
                {
                    if (failure != null) throw new InvalidOperationException(failure);
                    int phaseCount = VariantsPerWeapon;
                    if (phase < phaseCount)
                    {
                        if (phase >= 0 && startFrame < 0)
                        {
                            // Horde.Update indexes newly spawned foes before the next frame's aim query.
                            if (Time.frameCount == requestFrame) Request(hero);
                            if (Time.realtimeSinceStartupAsDouble >= deadline)
                                throw new InvalidOperationException($"Cast did not start for {weapon}/{skill}. Look at sandbox_casts.log.");
                            return;
                        }
                        if (phase >= 0 && Time.realtimeSinceStartupAsDouble >= deadline)
                            throw new InvalidOperationException($"Capture or recovery timed out for {weapon}/{skill}.");
                        if (!referencesOnly && skill == KnightFx.Shatter && contactFrame >= 0 &&
                            Time.frameCount == contactFrame + CaptureRate * ShatterPostContactMs / 1000)
                        {
                            string stem = crowd ? "crowd_" + ShotStem : ShotStem;
                            captures.Enqueue(Path.Combine(folder, $"{stem}_contact_plus_{ShatterPostContactMs}.png"));
                        }
                        if (phase >= 0 && StillCapturing) { CaptureDue(); return; }
                        int reviewMs = variant == "wake" ? 3100 : skill == KnightFx.Quake ? 1550 : skill == KnightFx.Harvest ? 950 : LastMs;
                        if (hero.state != Hero.State.Free || phase >= 0 &&
                            Time.frameCount < contactFrame + CaptureRate * reviewMs / 1000) return;
                        if (phase >= 0 && (!spawned || !resolved))
                            throw new InvalidOperationException($"Incomplete timing for {weapon}/{skill}. See the recorded events.");
                        if (phase >= 0 && !referencesOnly) VerifyPhase();
                        if (++phase < phaseCount) BeginPhase(hero);
                        else deadline = Time.realtimeSinceStartupAsDouble + 10;
                        return;
                    }
                    if ((captures.Count > 0 || comparisons.Count > 0) && Time.realtimeSinceStartupAsDouble < deadline) return;
                    foreach (var path in captures) report.AppendLine("# Missing screenshot " + Path.GetFileName(path));
                    bool complete = referencesOnly ? referenceSkills.Count == 9 : auditFlags == 0;
                    Finish(captures.Count == 0 && comparisons.Count == 0 && compared == plannedComparisons && complete ? 0 : 1);
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    failure ??= error.Message;
                    report.AppendLine("# " + error.Message);
                    Finish(1);
                }
            }

            void BeginPhase(Hero hero)
            {
                if (phase == 0) Directory.CreateDirectory(folder);
                if (Weapons.Current != WeaponType.Greatsword || !Hero.I || Hero.I.body?.WeaponOf != "sword_G")
                    throw new InvalidOperationException("FX test requires the sandbox greatsword.");
                if (phase == 0)
                {
                    if (!hero.TryKnightBlade(out var grip, out var tip))
                        throw new InvalidOperationException("FX test could not measure the equipped greatsword.");
                    heldScale = hero.body.Held.transform.localScale;
                    heldBladeLength = Vector3.Distance(grip, tip);
                }
                weapon = "greatsword";
                int test = phase % VariantsPerWeapon;
                crowd = test >= heldCases.Length;
                (skill, variant) = heldCases[test % heldCases.Length];
                ApplyVariant();
                startFrame = -1;
                contactFrame = -1;
                latestContact = float.NaN;
                shot = flurryContacts = flurryEffects = flurryVisuals = 0;
                flurryTurn[0] = flurryTurn[1] = harvestTurn = 0f;
                previousTip = Vector3.zero;
                harvestFrames = 0;
                phaseFxLayers.Clear();
                phaseSpawns.Clear();
                swing = spawned = resolved = false;
                hero.ResetFxTestPosition(home, facing);
                if (CameraRig.I)
                {
                    CameraRig.I.SetZoom(1f, instant: true);
                    CameraRig.I.SnapBehindTarget();
                }
                (captain, _) = arena.battle.SpawnSandboxFxFoes(skill, crowd, single: !crowd);
                deadline = Time.realtimeSinceStartupAsDouble + 10;
                requestFrame = Time.frameCount + (crowd ? 10 : 2);
            }

            void ApplyVariant()
            {
                RestoreVariant();
                configuredSkill = arena.byId[skill].skill;
                originalFork = configuredSkill.CopyForBattle();
                configuredSkill.fork = ForkSide.None;
                configuredSkill.side.Clear();
                if (skill == KnightFx.Rime && variant == "wake" || skill == KnightFx.Quake && variant == "aftershock")
                    Forks.DebugTake(Battle.Build, skill, ForkSide.A);
                if (skill == KnightFx.Cleave)
                {
                    if (variant == "verdict") Forks.DebugTake(Battle.Build, skill, ForkSide.B, "last");
                    else Forks.DebugTake(Battle.Build, skill, variant == "shockwave" ? ForkSide.B : ForkSide.A);
                }
            }

            void RestoreVariant()
            {
                if (configuredSkill == null) return;
                configuredSkill.fork = originalFork.fork;
                configuredSkill.side = originalFork.side;
                configuredSkill.forkFlashPlayed = originalFork.forkFlashPlayed;
                configuredSkill.forkCuePlayed = originalFork.forkCuePlayed;
                configuredSkill = null;
            }

            void Request(Hero hero)
            {
                if (skill == "cleave")
                {
                    Abilities.PrimeFxTestCleave();
                    swing = true;
                    return;
                }
                if (skill == "harvest") Timing(skill, "cast_start", "BodySpin", 0f, 0f, 1f);
                hero.SandboxFire(arena.byId[skill].skill);
            }

            internal bool TakeSwing()
            {
                bool requested = swing;
                swing = false;
                return requested;
            }

            internal void AbilityFx(string id, Hero hero)
            {
                if (id != skill || startFrame < 0) return;
                bool harvest = id == "harvest";
                string clip = harvest ? "BodySpin" : hero.TechniqueClipKey;
                float at = harvest ? 0f : hero.TechniqueClipTime;
                float speed = harvest ? 1f : hero.TechniqueSpeedAfter;
                Timing(id, "contact", clip, at, sourceContact, speed);
                hero.AtWeaponContact(_ => Timing(id, "effect_spawn", clip, at, sourceContact, speed));
            }

            internal void GameplayContact(string id)
            {
                if (id != skill || startFrame < 0) return;
                var hero = Hero.I;
                bool harvest = id == "harvest";
                Timing(id, "gameplay_contact", harvest ? "BodySpin" : hero.TechniqueClipKey, harvest ? 0f : hero.TechniqueClipTime,
                    sourceContact, harvest ? 1f : hero.TechniqueSpeedAfter);
            }

            internal void Timing(string id, string stage, string clip, float clipTime, float clipContact, float speed)
            {
                if (done || id != skill) return;
                double now = Time.timeAsDouble, wall = Time.realtimeSinceStartupAsDouble;
                if (stage == "cast_start")
                {
                    if (startFrame >= 0) return;
                    started = now;
                    startedWall = wall;
                    startFrame = Time.frameCount;
                    sourceContact = clipContact;
                    deadline = wall + 30;
                }
                if (startFrame < 0) return;
                if (stage == "contact")
                {
                    contactFrame = Time.frameCount;
                    latestContact = clipContact;
                }
                spawned |= stage == "effect_spawn";
                resolved |= stage == "gameplay_contact";
                if (id == "rendingflurry")
                {
                    if (stage == "contact")
                    {
                        flurryContacts++;
                        if (clipTime < clipContact || clipTime - clipContact > 1.1f / CaptureRate)
                            failure = $"{ShotStem}: cut was outside the contact frame at {clipTime:F4} s (marker {clipContact:F4} s).";
                    }
                    if (stage == "effect_spawn")
                    {
                        if (++flurryEffects != flurryContacts)
                            failure = $"{ShotStem}: effect before its contact or duplicate effect at {clipTime:F3} s.";
                    }
                }
                if (stage == "contact")
                {
                    string cut = skill == KnightFx.Flurry ? $"_cut{flurryContacts}" : "";
                    string stem = (crowd ? "crowd_" : "") + ShotStem + cut;
                    if (referencesOnly)
                    {
                        if (!referenceSkills.Contains(skill) && comparisons.Count == 0)
                        {
                            comparisons.Add((stem, contactFrame + 3, 50));
                            plannedComparisons++;
                        }
                    }
                    else
                    {
                        foreach (int offset in ContactOffsets)
                            comparisons.Add((stem, contactFrame + offset * CaptureRate / 1000, offset));
                        plannedComparisons += ContactOffsets.Length;
                    }
                }
                report.AppendLine(FormattableString.Invariant(
                    $"{weapon}\t{skill}\t{(crowd ? "crowd" : "base")}\t{variant}\t{stage}\t{Time.frameCount}\t{now:F6}\t{wall:F6}\t{(now - started) * 1000:F2}\t{(wall - startedWall) * 1000:F2}\t{clip}\t{clipTime:F4}\t{clipContact:F4}\t{speed:F4}"));
                if (!crowd && stage == "cast_start") CaptureDue();
                if (crowd && stage == "effect_spawn" && shot == 0)
                {
                    if (!captain || captain.state != Enemy.State.Tell)
                    {
                        failure = $"Captain was out of wind-up during {weapon}/{skill}.";
                        return;
                    }
                    shot++;
                    captures.Enqueue(Path.Combine(folder, $"crowd_{ShotStem}.png"));
                }
            }

            string ShotStem => $"{weapon}_{skill}" + (variant.Length == 0 ? "" : "_" + variant);

            internal void BladeFrame(Hero hero, bool flurry, bool harvest)
            {
                if (done || startFrame < 0) return;
                if (!hero.TryKnightBlade(out var grip, out var tip))
                {
                    failure ??= $"{ShotStem}: lost the held greatsword on frame {Time.frameCount}.";
                    return;
                }
                var blade = tip - grip;
                if (hero.body.Held.transform.localScale != heldScale || Mathf.Abs(blade.magnitude - heldBladeLength) > .01f)
                    failure ??= $"{ShotStem}: held greatsword changed size on frame {Time.frameCount} ({blade.magnitude:F3} m from grip to tip, expected {heldBladeLength:F3} m).";
                flurry &= skill == KnightFx.Flurry;
                if (!flurry && !(harvest && skill == KnightFx.Harvest)) return;
                float t = flurry ? hero.TechniqueClipTime : hero.AnimTestSpinTime;
                float second = flurry ? hero.CurrentTake.more[0] : 0f;
                int cut = flurry && t > (sourceContact + second) * .5f ? 1 : 0;
                float marker = cut == 0 ? sourceContact : second;
                if (flurry && Mathf.Abs(t - marker) > .12f) return;
                Vector3 root = hero.transform.position;
                var radial = Vector3.ProjectOnPlane(tip - root, Vector3.up);
                var axis = blade.normalized;
                var outward = Vector3.Dot(radial.normalized, axis);
                if (flurry && t > marker - .060f && t <= marker + .072f && previousBladeTime >= marker - .078f)
                    flurryTurn[cut] += Vector3.SignedAngle(previousTip, radial, Vector3.up);
                if (!flurry)
                {
                    if (harvestFrames++ > 0) harvestTurn += Vector3.SignedAngle(previousTip, radial, Vector3.up);
                    float armReach = Vector3.ProjectOnPlane(grip - root, Vector3.up).magnitude;
                    if (armReach < .5f || outward < .96f || Mathf.Abs(axis.y) > .06f || tip.y - root.y is < .65f or > 1.52f)
                        failure ??= $"{ShotStem}: whirlwind lost its extended, horizontal, outward pose at {t:F3} s (tip radius {radial.magnitude:F3} m).";
                }
                previousTip = radial;
                previousBladeTime = t;
                poses.AppendLine(FormattableString.Invariant(
                    $"{skill}\t{(crowd ? "crowd" : "base")}\t{Time.frameCount}\t{t:F4}\t{Point(grip - root)}\t{Point(tip - root)}\t{radial.magnitude:F3}\t{outward:F3}\t{blade.magnitude:F3}"));
                if (!crowd)
                {
                    string band = flurry ? $"cut{cut + 1}" : "spin";
                    captures.Enqueue(Path.Combine(folder, $"{ShotStem}_{band}_frame_{Time.frameCount:D5}.png"));
                }

                static string Point(Vector3 v) => FormattableString.Invariant($"{v.x:F3},{v.y:F3},{v.z:F3}");
            }

            bool StillCapturing => crowd ? shot == 0 :
                contactFrame < 0 || shot * FramesPerShot <= contactFrame - startFrame + CaptureRate * LastMs / 1000;

            void CaptureDue()
            {
                if (crowd) return;
                if (Time.frameCount - startFrame < shot * FramesPerShot) return;
                string ms = (shot++ * IntervalMs).ToString("D3", System.Globalization.CultureInfo.InvariantCulture);
                if (!referencesOnly) captures.Enqueue(Path.Combine(folder, $"{ShotStem}_{ms}.png"));
            }

            internal void Prefab(string key, string profile, GameObject prefab, GameObject instance)
            {
                if (done || startFrame < 0) return;
                ActualSpawn(key, profile);
                if ((profile.StartsWith("knight:", StringComparison.Ordinal) &&
                    (!key.StartsWith(skill + ".", StringComparison.Ordinal) || prefab != KnightFx.Resolve(key))) ||
                    key is "hit_puff" or "hit_spark" or "hit_spark_lordly" or "hit_gs_push" or "k_hit")
                    failure = $"{ShotStem}: unexpected skill effect {key} from {prefab.name}.";
                phaseSpawns.TryGetValue(key, out int count);
                phaseSpawns[key] = count + 1;
                if (skill == KnightFx.Flurry && key == KnightFx.Flurry + ".primary") flurryVisuals++;
                if (skill == KnightFx.Shatter && key == "shatterblow.primary" &&
                    Time.frameCount != contactFrame)
                    failure = $"{ShotStem}: off-frame effect {key} on frame {Time.frameCount}, expected {contactFrame}.";
                var layers = new List<string>();
                var ground = new List<string>();
                var originalLayers = prefab.GetComponentsInChildren<Renderer>(true);
                var instanceLayers = instance.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < instanceLayers.Length; ++i)
                {
                    var layer = instanceLayers[i];
                    if (!layer.enabled || !layer.gameObject.activeInHierarchy) continue;
                    if (FxPool.DisallowedGroundLayer(key, layer))
                    {
                        failure = $"Disallowed ground layer {layer.name} on {prefab.name} in {ShotStem}.";
                        continue;
                    }
                    string label = layer.name + " [" + string.Join(", ", layer.sharedMaterials.Where(m => m)
                        .Select(MaterialLabel)) + "]";
                    layers.Add(label);
                    if (key.EndsWith(".ground", StringComparison.Ordinal) || FxPool.IsGroundLayer(layer)) ground.Add(label);
                    phaseFxLayers.Add(key + "/" + layer.name);
                    if (KnightFx.IsOwned(key) && i < originalLayers.Length)
                        StartAudit(key, originalLayers[i], layer, count + 1);
                }
                layers.Sort(StringComparer.Ordinal);
                ground.Sort(StringComparer.Ordinal);
                Mark("instance", key, profile, prefab.name, string.Join("; ", layers), string.Join("; ", ground));
            }

            internal void Trace(string key, GameObject source, Material material)
            {
                if (done || startFrame < 0) return;
                ActualSpawn(key, "weapon path");
                failure = $"{ShotStem}: unexpected sampled weapon effect {key} from {source.name}.";
                Mark("sampled mesh", key, "weapon path", source.name, MaterialLabel(material), null);
            }

            void ActualSpawn(string key, string profile)
            {
                var now = Time.timeAsDouble;
                var wall = Time.realtimeSinceStartupAsDouble;
                var h = Hero.I;
                report.AppendLine(FormattableString.Invariant(
                    $"{weapon}\t{skill}\t{(crowd ? "crowd" : "base")}\t{variant}\tfx: {key} ({profile})\t{Time.frameCount}\t{now:F6}\t{wall:F6}\t{(now - started) * 1000:F2}\t{(wall - startedWall) * 1000:F2}\t{(skill == "harvest" ? "BodySpin" : h.TechniqueClipKey)}\t{(skill == "harvest" ? h.AnimTestSpinTime : h.TechniqueClipTime):F4}\t{latestContact:F4}\t"));
            }

            void StartAudit(string key, Renderer original, Renderer renderer, int number)
            {
                var source = KnightFx.Source(key);
                original.TryGetComponent<ParticleSystem>(out var authored);
                renderer.TryGetComponent<ParticleSystem>(out var system);
                var entry = new RendererAudit
                {
                    row = $"{(crowd ? "crowd_" : "")}{ShotStem}	{number}	{key}	{source.guid}	{renderer.name}",
                    renderer = renderer, particles = system,
                    materialChanged = !original.sharedMaterials.SequenceEqual(renderer.sharedMaterials),
                    nativeRendererScale = original.transform.lossyScale,
                    startSizeRatio = authored && system ? SizeRatio(StartSize(system), StartSize(authored)) : Vector3.one
                };
                Sample(entry);
                activeAudit.Add(entry);
            }

            static Vector3 StartSize(ParticleSystem p)
            {
                var main = p.main;
                return main.startSize3D
                    ? new Vector3(MaxCurve(main.startSizeX), MaxCurve(main.startSizeY), MaxCurve(main.startSizeZ))
                    : Vector3.one * MaxCurve(main.startSize);
            }

            static float MaxCurve(ParticleSystem.MinMaxCurve curve)
            {
                float max = 0;
                for (int i = 0; i <= 16; i++)
                    max = Mathf.Max(max, curve.Evaluate(i / 16f, 0f), curve.Evaluate(i / 16f, 1f));
                return max;
            }

            static void Sample(RendererAudit entry)
            {
                if (!entry.renderer || !entry.renderer.gameObject.activeInHierarchy) return;
                var world = entry.renderer.transform.lossyScale;
                var original = entry.nativeRendererScale;
                // Include the emitter's start-size multiplier in the renderer's effective native scale.
                Vector3 scale = Vector3.Scale(SizeRatio(world, original), entry.startSizeRatio);
                entry.max = Vector3.Max(entry.max, scale);
                if (!entry.particles || entry.particles.particleCount > 0)
                {
                    entry.emitted = true;
                    var mat = entry.renderer.sharedMaterial;
                    if (mat && mat.HasProperty("_Emission")) entry.emission = mat.GetFloat("_Emission");
                }

            }

            static Vector3 SizeRatio(Vector3 size, Vector3 native)
                => new(Ratio(size.x, native.x), Ratio(size.y, native.y), Ratio(size.z, native.z));

            static float Ratio(float size, float native)
                => Mathf.Abs(native) < .0001f && Mathf.Abs(size) < .0001f ? 1f : Mathf.Abs(size) / Mathf.Max(Mathf.Abs(native), .0001f);

            void FlushAudit()
            {
                foreach (var entry in activeAudit)
                {
                    var flags = new List<string>();
                    if ((entry.startSizeRatio - Vector3.one).sqrMagnitude > .0001f) flags.Add("START SIZE");
                    if (entry.materialChanged) flags.Add("MATERIAL");
                    if (flags.Count > 0) auditFlags++;
                    audit.AppendLine(FormattableString.Invariant($"{entry.row}	{entry.max.x:F3}	{entry.max.y:F3}	{entry.max.z:F3}	{entry.emission:F3}	{(entry.emitted ? "yes" : "no")}	{string.Join(",", flags)}"));
                }
                activeAudit.Clear();
            }

            static string MaterialLabel(Material material)
            {
                var texture = material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
                return texture ? $"{material.name} / {texture.name}" : material.name;
            }

            void Mark(string type, string key, string profile, string prefab, string layers, string ground)
            {
                string row = string.Join("\t", weapon, skill, crowd ? "crowd" : "base", variant, type, key, profile,
                    prefab, string.IsNullOrEmpty(layers) ? "none" : layers, string.IsNullOrEmpty(ground) ? "none" : ground);
                marks.TryGetValue(row, out var count);
                marks[row] = count + 1;
            }

            void VerifyPhase()
            {
                FlushAudit();
                string primary = skill switch
                {
                    KnightFx.Rime => "Sword Slash 13", KnightFx.Shatter => "FX_ShardIce_Shooting_01", KnightFx.Thrust => "fin_streak",
                    KnightFx.Leap => "Spikes", KnightFx.Flurry => "Sword Slash 11",
                    KnightFx.Bone => "dust", KnightFx.Quake => "FX_ShardRock_Smaller_01",
                    KnightFx.Harvest => "Slash", KnightFx.Cleave => "Core",
                    _ => throw new InvalidOperationException("Unexpected FX test skill: " + skill)
                };
                RequireLayer("primary", primary);
                if (skill == KnightFx.Flurry)
                {
                    int expected = 1 + Techniques.ById[skill].Selected(Weapons.Current).more.Length;
                    if (flurryContacts != expected || flurryEffects != expected || flurryVisuals != expected)
                        throw new InvalidOperationException($"{ShotStem}: {flurryContacts} contacts, {flurryEffects} effect marks and {flurryVisuals} visuals. Expected {expected} of each.");
                    if (Mathf.Abs(flurryTurn[0]) < 35f || Mathf.Abs(flurryTurn[1]) < 35f || flurryTurn[0] * flurryTurn[1] >= 0f)
                        throw new InvalidOperationException($"{ShotStem}: contact windows did not show opposite slashes ({flurryTurn[0]:F1}Â°, {flurryTurn[1]:F1}Â°).");
                    poses.AppendLine(FormattableString.Invariant($"# {ShotStem} {(crowd ? "crowd" : "base")}: contact turns {flurryTurn[0]:F1}Â°, {flurryTurn[1]:F1}Â°."));
                }
                if (skill == KnightFx.Harvest)
                {
                    if (harvestFrames < 27 || Mathf.Abs(harvestTurn) < 340f || Mathf.Abs(harvestTurn) > 370f)
                        throw new InvalidOperationException($"{ShotStem}: expected one full whirlwind, observed {harvestTurn:F1}Â° in {harvestFrames} samples.");
                    poses.AppendLine(FormattableString.Invariant($"# {ShotStem} {(crowd ? "crowd" : "base")}: whirlwind tip turned {harvestTurn:F1}Â° in {harvestFrames} sampled frames."));
                }
                if (skill == KnightFx.Shatter)
                {
                    RequireLayer("frozen", "FX_ShardIce_Explosion_01");
                    RequireLayer("blade", "Sword Slash 8");
                    RequireLayer("foe", "spikes");
                    RequireLayer("foe", "star");
                    RequireSpawns("primary", 1);
                    RequireSpawns("blade", 1);
                }
                if (skill == KnightFx.Quake)
                {
                    RequireLayer("ground", "FX_GroundCrack_01");
                    RequireSpawns("ground", 1);
                    RequireSpawns("primary", 1);
                    RequireSpawns("spikes", variant == "aftershock" ? 8 : 5);
                }
                if (skill == KnightFx.Leap) RequireSpawns("ground", 0);
                if (skill == KnightFx.Thrust) RequireLayer("tip", "Prick 5");
                if (skill == KnightFx.Bone) RequireLayer("boot", "FX_Sparks_01");
                if (skill == KnightFx.Rime)
                {
                    if (variant == "wake") RequireLayer("ground", "dust");
                    RequireSpawns("ground", variant == "wake" ? 1 : 0);
                }
                if (skill == KnightFx.Cleave)
                {
                    RequireSpawns("ground", 0);
                    if (variant.Length > 0) RequireSpawns("b.wave", variant == "verdict" ? 3 : 1);
                }

                void RequireSpawns(string role, int expected)
                {
                    phaseSpawns.TryGetValue(skill + "." + role, out int observed);
                    if (observed != expected)
                        throw new InvalidOperationException($"{ShotStem}: expected {expected} {role} effects, observed {observed}.");
                }

                void RequireLayer(string role, string layer)
                {
                    if (!phaseFxLayers.Contains(skill + "." + role + "/" + layer))
                        throw new InvalidOperationException($"{ShotStem}: expected {role} layer {layer}.");
                }
            }
            void Finish(int code)
            {
                done = true;
                RestoreCaptureRate();
                try
                {
                    Directory.CreateDirectory(SaveFolder);
                    File.WriteAllText(Path.Combine(SaveFolder, "fxtest_times.txt"), report.ToString());
                    File.WriteAllText(Path.Combine(SaveFolder, "fxtest_blade_frames.txt"), poses.ToString());
                    FlushAudit();
                    audit.AppendLine($"Flagged renderers: {auditFlags}");
                    File.WriteAllText(Path.Combine(SaveFolder, "fxtest_scale_brightness.tsv"), audit.ToString());
                    visibility.AppendLine($"Compared {compared}/{plannedComparisons} contact frames.");
                    if (failure != null) visibility.AppendLine("Test stopped: " + failure);
                    File.WriteAllText(Path.Combine(SaveFolder, "fxtest_visibility.txt"), visibility.ToString());
                    using var output = new StreamWriter(Path.Combine(SaveFolder, "fxtest_marks.txt"));
                    output.WriteLine("# Instantiated effects and sampled meshes observed from cast start through recovery.");
                    output.WriteLine("# Sampled meshes list their material source prefab.");
                    output.WriteLine("weapon\tskill\tsetup\tvariant\ttype\tkey\tprofile\tprefab\tactive layers and materials\tground marks\tcount");
                    foreach (var row in marks) output.WriteLine($"{row.Key}\t{row.Value}");
                }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
                {
                    Debug.LogException(error);
                    code = 1;
                }
                Application.Quit(code);
            }
        }
    }

    public static partial class Abilities
    {
        internal static void PrimeFxTestCleave() => swings = SkillTracks.CleaveEvery(S("cleave")) - 1;
    }

    public partial class Hero
    {
        internal void ResetFxTestPosition(Vector3 pos, Quaternion facing)
        {
            cc.enabled = false;
            transform.SetPositionAndRotation(pos, facing);
            cc.enabled = true;
            yVel = 0f;
            ClearBladeEffects();
        }
    }

    public partial class Battle
    {
        internal (Enemy captain, Enemy archer) SpawnSandboxFxFoes(string skill, bool crowd, bool held = false, bool distant = false, bool single = false)
        {
            ClearSandboxFoes();
            Missile.Clear();
            FxPool.StopAll();
            var hero = Hero.I.transform;
            float[] angles = { 0f, -24f, 24f, -46f, 46f, 0f, -12f, 12f, -75f, 75f, 137f, -48f, -133f, 105f };
            var occupied = new List<Vector3>();
            bool leap = skill == "headsmansleap";
            Enemy archer = null;
            for (int i = 0; i < (crowd ? angles.Length : single ? 1 : 6); i++)
            {
                float distance = i == 0 ? 1.75f : i == 5 ? 2.8f : 2.25f + .22f * (i % 3);
                if (leap || distant) distance += 4f;
                bool bow = i == 11;
                if (bow) distance += 2f;
                var foe = SpawnFxFoe(bow ? EnemyKind.SkeletonArcher : kHorde, angles[i], distance);
                if (bow) archer = foe;
                if (skill != KnightFx.Shatter || i != 0) continue;
                FxPool.WithoutFrostImpact(() => foe.ApplyChill(DomainRules.FreezeStacks));
                if (!foe.Frozen) throw new InvalidOperationException("Could not freeze the Shatterblow target");
            }
            if (!crowd) return (null, null);
            var captain = SpawnFxFoe(kCaptain, 18f, leap ? 9.8f : 5.8f);
            horde.StartAttack(captain, kCaptain.attackClip, 1.5f);
            captain.timer = .25f;
            return (captain, archer);

            Enemy SpawnFxFoe(EnemyKind kind, float angle, float distance)
            {
                for (int i = 0; i < 9; i++)
                {
                    float adjustment = i == 0 ? 0f : ((i + 1) / 2) * 8f * (i % 2 == 0 ? -1 : 1);
                    var offset = Quaternion.Euler(0f, angle + adjustment, 0f) * hero.forward * distance;
                    if (!SandboxSpot(hero.position + offset, out var at) ||
                        occupied.Exists(other => (other - at).sqrMagnitude < .28f)) continue;
                    var foe = horde.Spawn(kind, at, Look(at), false, HpMul() * 3f, DmgMul());
                    if (!foe) break;
                    if (held) foe.held = true;
                    occupied.Add(at);
                    return foe;
                }
                throw new InvalidOperationException($"Could not place FX test {kind.id} at {angle} degrees, {distance} m.");
            }
        }
    }
}
#endif
