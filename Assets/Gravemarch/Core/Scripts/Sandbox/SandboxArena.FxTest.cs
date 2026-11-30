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
            fxTest?.Prefab(key, profile, prefab, instance);
            animTest?.Effect(key, profile);
        }

        internal void RecordFxTrace(string key, GameObject source, Material material)
        {
            fxTest?.Trace(key, source, material);
            animTest?.Effect(key, "weapon path");
        }

        sealed class FxTest
        {
            const int CaptureRate = 60, IntervalMs = 50, LastMs = 800, FramesPerShot = CaptureRate * IntervalMs / 1000;
            static readonly (string skill, string variant)[] Cases = {
                ("rimesweep", ""), ("shatterblow", ""), ("markingthrust", ""), ("headsmansleap", ""),
                ("rendingflurry", ""), ("bonebreaker", ""), ("gravequake", "crack"),
                ("harvest", ""), ("cleave", "")
            };
            readonly (string skill, string variant)[] heldCases;
            int VariantsPerWeapon => heldCases.Length * 2;
            readonly SandboxArena arena;
            readonly string folder = Path.Combine(SaveFolder, "fxtest");
            readonly StringBuilder report = new();
            readonly SortedDictionary<string, int> marks = new(StringComparer.Ordinal);
            readonly HashSet<string> phaseFxLayers = new(StringComparer.Ordinal);
            readonly Queue<string> captures = new();
            readonly float previousCaptureDelta = Time.captureDeltaTime;
            CameraCapture cameraCapture;
            readonly Quaternion facing;
            readonly Vector3 home;
            string weapon, skill, variant, failure;
            int phase = -1, requestFrame, startFrame = -1, shot;
            int contactFrame, flurryContacts, flurryEffects, flurryVisuals;
            float latestContact;
            double started, startedWall, deadline;
            float sourceContact;
            bool crowd, swing, spawned, resolved, done;
            Enemy captain, archer;

            internal FxTest(SandboxArena arena)
            {
                this.arena = arena;
                facing = Hero.I.transform.rotation;
                home = Hero.I.transform.position;
                Application.runInBackground = true;
                Time.captureFramerate = CaptureRate;
                report.AppendLine("weapon\tskill\tsetup\tvariant\tevent\tframe\tgame_s\twall_s\tcast_ms\twall_cast_ms\tclip\tclip_s\tcontact_clip_s\tnominal_speed");
                heldCases = Cases.Where(test => arena.byId.ContainsKey(test.skill)).ToArray();
                foreach (string id in Cases.Select(test => test.skill).Distinct())
                    if (!arena.byId.ContainsKey(id)) report.AppendLine($"# Skipped {id}: not held.");
                arena.StartCoroutine(CaptureFrames());
            }

            internal void RestoreCaptureRate()
            {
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
                    if (captures.Count == 0) continue;
                    try
                    {
                        cameraCapture ??= new CameraCapture();
                        cameraCapture.Write(CameraRig.I.cam, captures.Dequeue());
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
                        if (phase >= 0 && StillCapturing) { CaptureDue(); return; }
                        if (hero.state != Hero.State.Free || phase >= 0 &&
                            Time.frameCount < contactFrame + CaptureRate * LastMs / 1000) return;
                        if (phase >= 0 && (!spawned || !resolved))
                            throw new InvalidOperationException($"Incomplete timing for {weapon}/{skill}. See the recorded events.");
                        if (phase >= 0) VerifyPhase();
                        if (++phase < phaseCount) BeginPhase(hero);
                        else deadline = Time.realtimeSinceStartupAsDouble + 10;
                        return;
                    }
                    if (captures.Count > 0 && Time.realtimeSinceStartupAsDouble < deadline) return;
                    foreach (var path in captures) report.AppendLine("# Missing screenshot " + Path.GetFileName(path));
                    Finish(captures.Count == 0 ? 0 : 1);
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    report.AppendLine("# " + error.Message);
                    Finish(1);
                }
            }

            void BeginPhase(Hero hero)
            {
                if (phase == 0) Directory.CreateDirectory(folder);
                if (Gear.Worn(GearSlot.Weapon)?.id != Weapons.KnightGreatswordItem)
                    throw new InvalidOperationException("FX test requires the sandbox greatsword.");
                weapon = "greatsword";
                int test = phase % VariantsPerWeapon;
                crowd = test >= heldCases.Length;
                (skill, variant) = heldCases[test % heldCases.Length];
                startFrame = -1;
                contactFrame = -1;
                latestContact = float.NaN;
                shot = flurryContacts = flurryEffects = flurryVisuals = 0;
                phaseFxLayers.Clear();
                swing = spawned = resolved = false;
                hero.ResetFxTestPosition(home, facing);
                if (CameraRig.I)
                {
                    CameraRig.I.SetZoom(1f, instant: true);
                    CameraRig.I.SnapBehindTarget();
                }
                (captain, archer) = arena.battle.SpawnSandboxFxFoes(skill, crowd);
                deadline = Time.realtimeSinceStartupAsDouble + 10;
                requestFrame = Time.frameCount + (crowd ? 10 : 2);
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
                if (archer && archer.Alive)
                    Missile.EnemyArrow(archer.Pos + Vector3.up * 1.35f, hero.transform.position + Vector3.up, 0f, archer.SoundRank);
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
            bool StillCapturing => crowd ? shot == 0 :
                contactFrame < 0 || shot * FramesPerShot <= contactFrame - startFrame + CaptureRate * LastMs / 1000;

            void CaptureDue()
            {
                if (crowd) return;
                if (Time.frameCount - startFrame < shot * FramesPerShot) return;
                string ms = (shot++ * IntervalMs).ToString("D3", System.Globalization.CultureInfo.InvariantCulture);
                captures.Enqueue(Path.Combine(folder, $"{ShotStem}_{ms}.png"));
            }

            internal void Prefab(string key, string profile, GameObject prefab, GameObject instance)
            {
                if (done || startFrame < 0) return;
                ActualSpawn(key, profile);
                if (skill == "rendingflurry" && profile.EndsWith(":flurry-contact", StringComparison.Ordinal))
                    CheckFlurryVisual();
                var layers = new List<string>();
                var ground = new List<string>();
                foreach (var layer in instance.GetComponentsInChildren<Renderer>())
                {
                    if (!layer.enabled) continue;
                    if (FxPool.DisallowedGroundLayer(key, layer))
                    {
                        failure = $"Disallowed ground layer {layer.name} on {prefab.name} in {ShotStem}.";
                        continue;
                    }
                    string label = layer.name + " [" + string.Join(", ", layer.sharedMaterials.Where(m => m)
                        .Select(MaterialLabel)) + "]";
                    layers.Add(label);
                    if (FxPool.IsGroundLayer(layer) || profile.EndsWith(":" + FxPool.RimeWake, StringComparison.Ordinal) ||
                        profile.StartsWith("knight:gs_dust_wave:", StringComparison.Ordinal) ||
                        profile == "knight:hit_gs_push:throw") ground.Add(label);
                    if (layer.TryGetComponent<ParticleSystem>(out var particles) && particles.particleCount > 0)
                        phaseFxLayers.Add(profile + "/" + layer.name);
                }
                layers.Sort(StringComparer.Ordinal);
                ground.Sort(StringComparer.Ordinal);
                Mark("instance", key, profile, prefab.name, string.Join("; ", layers), string.Join("; ", ground));
            }

            internal void Trace(string key, GameObject source, Material material)
            {
                if (done || startFrame < 0) return;
                ActualSpawn(key, "weapon path");
                if (skill == "rendingflurry" && key == "swing_sword") CheckFlurryVisual();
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

            void CheckFlurryVisual()
            {
                if (++flurryVisuals != flurryContacts || Time.frameCount != contactFrame)
                    failure = $"{ShotStem}: off-frame or duplicate cut visual on frame {Time.frameCount}.";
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
                if (skill == "rimesweep" && (!phaseFxLayers.Contains("knight:swing_greatsword:rime-sweep/fin_arc") ||
                    !phaseFxLayers.Contains($"knight:swing_greatsword:{FxPool.RimeWake}/fin_arc")))
                    throw new InvalidOperationException($"{ShotStem}: the frost sweep or ground streak did not spawn.");
                if (skill == "shatterblow" && !marks.Keys.Any(mark =>
                    mark.StartsWith($"{weapon}\t{skill}\t{(crowd ? "crowd" : "base")}\t{variant}\tsampled mesh\t", StringComparison.Ordinal)))
                    throw new InvalidOperationException($"{ShotStem}: no full-size blade trace spawned.");
                if (skill == "rendingflurry")
                {
                    int expected = 1 + Techniques.ById[skill].Selected(Weapons.Current).more.Length;
                    if (flurryContacts != expected || flurryEffects != expected || flurryVisuals != expected)
                        throw new InvalidOperationException($"{ShotStem}: {flurryContacts} contacts, {flurryEffects} effect marks and {flurryVisuals} visuals. Expected {expected} of each.");
                }
                if (skill != "gravequake") return;
                bool ring = phaseFxLayers.Contains("knight:mace_shock:expanding-ring/fin_ring");
                bool crack = HasCrackLayer("FX_GroundCrack_01");
                bool blast = HasCrackLayer("FX_GroundCrack_Blast_01");
                bool dust = HasCrackLayer("FX_GroundCrack_Dust_01");
                bool bone = phaseFxLayers.Contains("knight:bone_burst:quake-edge/main");
                if (ring || !crack || !blast || !dust || !bone)
                    throw new InvalidOperationException($"{ShotStem}: expected cracks, blast, dust and bones. Observed ring={ring}, crack={crack}, blast={blast}, dust={dust}, bones={bone}.");

                bool HasCrackLayer(string layer) =>
                    phaseFxLayers.Contains("knight:t_quake_ring_primary:ground-crack-blast/" + layer) ||
                    phaseFxLayers.Contains("knight:t_quake_ring:ground-crack-blast/" + layer);
            }

            void Finish(int code)
            {
                done = true;
                RestoreCaptureRate();
                try
                {
                    Directory.CreateDirectory(SaveFolder);
                    File.WriteAllText(Path.Combine(SaveFolder, "fxtest_times.txt"), report.ToString());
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
        internal (Enemy captain, Enemy archer) SpawnSandboxFxFoes(string skill, bool crowd, bool held = false, bool distant = false)
        {
            ClearSandboxFoes();
            Missile.Clear();
            FxPool.StopAll();
            var hero = Hero.I.transform;
            float[] angles = { 0f, -24f, 24f, -46f, 46f, 0f, -12f, 12f, -75f, 75f, 137f, -48f };
            var occupied = new List<Vector3>();
            bool leap = skill == "headsmansleap";
            Enemy archer = null;
            for (int i = 0; i < (crowd ? angles.Length : 6); i++)
            {
                float distance = i == 0 ? 1.75f : i == 5 ? 2.8f : 2.25f + .22f * (i % 3);
                if (leap || distant) distance += 4f;
                bool bow = i == 11;
                if (bow) distance += 2f;
                var foe = SpawnFxFoe(bow ? EnemyKind.SkeletonArcher : kHorde, angles[i], distance);
                if (bow) archer = foe;
                if (skill != "shatterblow" || i != 0) continue;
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
