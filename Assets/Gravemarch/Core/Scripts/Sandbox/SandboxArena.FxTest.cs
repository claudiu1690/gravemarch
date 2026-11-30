#if GM_SANDBOX
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        internal void RecordFxTiming(string id, string stage, string clip, float clipTime, float clipContact, float speed)
            => fxTest?.Timing(id, stage, clip, clipTime, clipContact, speed);

        internal bool TakeFxTestSwing() => fxTest?.TakeSwing() == true;
        internal void RecordCleaveWindup(string clip, float start, float contact, float speed)
            => fxTest?.Timing("cleave", "cast_start", clip, start, contact, speed);
        internal void RecordAbilityFx(string id, Hero hero)
            => fxTest?.AbilityFx(id, hero);

        sealed class FxTest
        {
            const int CaptureRate = 60, IntervalMs = 50, LastMs = 800, FramesPerShot = CaptureRate * IntervalMs / 1000;
            static readonly string[] TestWeapons = { GearTable.StarterId, "ossuary_mace", "executioners_greatsword" };
            static readonly (string skill, string variant)[] Cases = {
                ("rimesweep", ""), ("shatterblow", ""), ("markingthrust", ""), ("headsmansleap", ""),
                ("rendingflurry", ""), ("bonebreaker", ""), ("gravequake", ""), ("harvest", ""), ("cleave", ""),
                ("gravequake", "crack"), ("rendingflurry", "bronze"), ("harvest", "bronze")
            };
            static readonly int VariantsPerWeapon = Cases.Length * 2;
            readonly SandboxArena arena;
            readonly string folder = Path.Combine(SaveFolder, "fxtest");
            readonly StringBuilder report = new();
            readonly List<(string path, DateTime previousWrite)> captures = new();
            readonly float previousCaptureDelta = Time.captureDeltaTime;
            readonly Quaternion facing;
            readonly Vector3 home;
            string weapon, skill, variant, failure;
            int phase = -1, requestFrame, startFrame = -1, shot;
            int contactFrame;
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
            }

            internal void RestoreCaptureRate() => Time.captureDeltaTime = previousCaptureDelta;

            internal void Tick(Hero hero)
            {
                if (done) return;
                try
                {
                    if (failure != null) throw new InvalidOperationException(failure);
                    int phaseCount = TestWeapons.Length * VariantsPerWeapon;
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
                        if (hero.state != Hero.State.Free) return;
                        if (phase >= 0 && (!spawned || !resolved))
                            throw new InvalidOperationException($"Incomplete timing for {weapon}/{skill}. See the recorded events.");
                        if (++phase < phaseCount) BeginPhase(hero);
                        else deadline = Time.realtimeSinceStartupAsDouble + 10;
                        return;
                    }
                    CheckCaptures(captures);
                    if (captures.Count > 0 && Time.realtimeSinceStartupAsDouble < deadline) return;
                    foreach (var capture in captures) report.AppendLine("# Missing screenshot " + Path.GetFileName(capture.path));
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
                string item = TestWeapons[phase / VariantsPerWeapon];
                GM.I.EquipSandboxWeapon(item);
                var type = GearTable.Get(item).weaponType;
                if (Gear.Worn(GearSlot.Weapon)?.id != item || Weapons.Current != type)
                    throw new InvalidOperationException("FX test could not equip " + item);
                weapon = type.ToString().ToLowerInvariant();
                int test = phase % VariantsPerWeapon;
                crowd = test >= Cases.Length;
                (skill, variant) = Cases[test % Cases.Length];
                QuakeCrack = variant == "crack";
                BronzeBlood = variant == "bronze";
                startFrame = -1;
                contactFrame = -1;
                shot = 0;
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
                if (stage == "contact") contactFrame = Time.frameCount;
                spawned |= stage == "effect_spawn";
                resolved |= stage == "gameplay_contact";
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
                    CapturePng(captures, Path.Combine(folder, $"crowd_{ShotStem}.png"));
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
                CapturePng(captures, Path.Combine(folder, $"{ShotStem}_{ms}.png"));
            }

            void Finish(int code)
            {
                done = true;
                RestoreCaptureRate();
                try
                {
                    Directory.CreateDirectory(SaveFolder);
                    File.WriteAllText(Path.Combine(SaveFolder, "fxtest_times.txt"), report.ToString());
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
            techniqueBladeFx?.Clear();
        }
    }

    public partial class Battle
    {
        internal (Enemy captain, Enemy archer) SpawnSandboxFxFoes(string skill, bool crowd)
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
                if (leap) distance += 4f;
                bool bow = i == 11;
                if (bow) distance += 2f;
                var foe = SpawnFxFoe(bow ? EnemyKind.SkeletonArcher : kHorde, angles[i], distance);
                if (bow) archer = foe;
                if (skill != "shatterblow" || i != 0) continue;
                foe.ApplyChill(DomainRules.FreezeStacks);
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
                    occupied.Add(at);
                    return foe;
                }
                throw new InvalidOperationException($"Could not place FX test {kind.id} at {angle} degrees, {distance} m.");
            }
        }
    }
}
#endif
