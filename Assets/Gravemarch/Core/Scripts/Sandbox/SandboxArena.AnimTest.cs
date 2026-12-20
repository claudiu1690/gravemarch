#if GM_SANDBOX
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        AnimTest animTest;

        void StartAnimTest()
        {
            Application.runInBackground = true;
            animTest = new AnimTest(this);
            StartCoroutine(animTest.Run());
        }

        internal bool DriveAnimTest(Hero hero)
        {
            if (DriveForkHero(hero)) return true;
            if (DriveShowroomShots(hero)) return true;   // -showroomshots
            if (animTest == null) return false;
            animTest.Drive(hero);
            return true;
        }

        internal void RecordAnimEnd(Hero hero) => animTest?.ActionEnded(hero);

        sealed class AnimTest : IDisposable
        {
            readonly SandboxArena arena;
            readonly float captureDelta = Time.captureDeltaTime;
            readonly string folder = Path.Combine(SaveFolder, "animtest");
            readonly StringBuilder log = new("anim\tevent\tframe\tgame_s\tclip\tobserved_s\tcontact_s\tdetail\n");
            readonly HashSet<string> phases = new();
            readonly Queue<string> captures = new();
            readonly WaitForEndOfFrame endOfFrame = new();
            CameraCapture cameraCapture;
            Hero hero;
            string name, clip;
            float lastContact;
            bool move, heavy, dodge, disposed;
            int combo;
            int contactCount;

            internal AnimTest(SandboxArena arena) => this.arena = arena;

            internal IEnumerator Run()
            {
                var run = Cases();
                int code = 0;
                try
                {
                    while (true)
                    {
                        object step;
                        try
                        {
                            if (!run.MoveNext()) break;
                            step = run.Current;
                        }
                        catch (Exception error)
                        {
                            Debug.LogException(error);
                            log.AppendLine("# " + error.Message);
                            code = 1;
                            break;
                        }
                        yield return step;
                    }
                }
                finally
                {
                    (run as IDisposable)?.Dispose();
                    Dispose();
                }
                try
                {
                    Directory.CreateDirectory(folder);
                    File.WriteAllText(Path.Combine(folder, "timing.tsv"), log.ToString());
                }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
                {
                    Debug.LogException(error);
                    code = 1;
                }
                Application.Quit(code);
            }

            IEnumerator Cases()
            {
                Time.captureFramerate = 120;
                Directory.CreateDirectory(folder);
                hero = Hero.I;
                if (!hero || !CameraRig.I || !CameraRig.I.cam || Weapons.Current != WeaponType.Greatsword || !Hero.I || Hero.I.body?.WeaponOf != "sword_G")
                    throw new InvalidOperationException("Animation test requires the arena camera and the sandbox greatsword.");
                cameraCapture = new CameraCapture();
                CameraRig.I.SetZoom(1f, instant: true);
                hero.autopilot = false;
                var home = hero.transform.position;
                var facing = hero.transform.rotation;

                var ids = new List<string> { "idle", "run", "light1", "light2", "finisher", "heavy", "dodge" };
                ids.AddRange(Hotbar);
                ids.Add("cleave");
                int incomplete = 0;
                foreach (string id in ids)
                {
                    arena.battle.ClearSandboxFoes();
                    Missile.Clear();
                    FxPool.StopAll();
                    name = null;
                    hero.ResetFxTestPosition(home, facing);
                    CameraRig.I.SnapBehindTarget();
                    yield return new WaitForSeconds(.25f);
                    phases.Clear();
                    contactCount = 0;
                    lastContact = float.NaN;
                    clip = null;
                    name = id;
                    if (id == "idle" || id == "run")
                    {
                        bool running = id == "run";
                        clip = running ? "k_sprint_F" : "l_idle";
                        var entry = Library.Clip(clip);
                        move = running;
                        float speed = running ? Mathf.Clamp(hero.RunSpeed / entry.naturalSpeed, .6f, 1.5f) : 1f;
                        float cycle = entry.clip.length / speed;
                        yield return null;
                        yield return endOfFrame;
                        Capture("start", 0f, float.NaN);
                        yield return new WaitForSeconds(cycle * .5f);
                        yield return endOfFrame;
                        Capture("contact", entry.clip.length * .5f, float.NaN); // Mid-cycle pose for locomotion.
                        yield return new WaitForSeconds(cycle * .5f);
                        yield return endOfFrame;
                        Capture("end", entry.clip.length, float.NaN);
                        move = false;
                        continue;
                    }

                    if (id == "harvest" || id == "cleave" || Techniques.Owns(id) ||
                        id == "light1" || id == "light2" || id == "finisher" || id == "heavy")
                    {
                        arena.battle.SpawnSandboxFxFoes(id, crowd: false, held: true);
                        yield return null; // Let Horde index the targets before requesting the action.
                    }
                    switch (id)
                    {
                        case "light1": combo = 1; break;
                        case "light2": combo = 2; break;
                        case "finisher": combo = 3; break;
                        case "heavy": heavy = true; break;
                        case "dodge": dodge = true; clip = "k_roll"; break;
                        case "cleave": Abilities.PrimeFxTestCleave(); combo = 1; break;
                        case "harvest": clip = "BodySpin"; Queue("start", 0f, 0f); hero.SandboxFire(arena.byId[id].skill); break;
                        default: hero.SandboxFire(arena.byId[id].skill); break;
                    }

                    float deadline = Time.time + 8f;
                    while (Time.time < deadline && (!phases.Contains("end") || captures.Count > 0))
                    {
                        yield return endOfFrame;
                        if (id == "dodge" && hero.state == Hero.State.Dodge)
                        {
                            Queue("start", hero.AnimTestActionTime, float.NaN);
                            const float tuck = .367f;
                            if (hero.AnimTestActionTime >= tuck)
                                Queue("contact", hero.AnimTestActionTime, tuck);
                        }
                        if (id == "harvest")
                        {
                            if (hero.AnimTestSpinTime < 0f && phases.Contains("contact")) Queue("end", Hero.KnightHarvestDuration, 0f);
                        }
                        while (captures.Count > 0) WriteViews(captures.Dequeue());
                    }
                    int needed = id == "rendingflurry" ? 4 : 3;
                    if (phases.Count != needed || !phases.Contains("start") || !phases.Contains("contact") || !phases.Contains("end"))
                    {
                        incomplete++;
                        log.AppendLine($"# {id} captured {phases.Count}/{needed} phases. See sandbox_casts.log for cast skips.");
                    }
                    // Leave time to record effects on recovery, including the last delayed Flurry hit.
                    yield return new WaitForSeconds(.45f);
                }
                name = null;
                if (incomplete > 0) throw new InvalidOperationException($"{incomplete} animation captures were incomplete.");
            }

            internal void Drive(Hero h)
            {
                var intent = h.intent;
                intent.aim = h.transform.forward;
                intent.move = move ? h.transform.forward : Vector3.zero;
                intent.heavy = heavy;
                intent.dodge = dodge;
                intent.attack = combo > 0 && (h.state == Hero.State.Free ||
                    h.AnimTestCombo > 0 && h.AnimTestCombo < combo);
                heavy = dodge = false;
                if (h.AnimTestCombo == combo) combo = 0;
            }

            internal void Timing(string id, string stage, string key, float observed, float contact)
            {
                if (id != name && !(name == "cleave" && id == "light1" && stage == "cast_start")) return;
                clip = key;
                if (stage == "cast_start")
                {
                    Queue("start", observed, contact);
                    return;
                }
                if (stage == "contact")
                {
                    lastContact = contact;
                    Queue(++contactCount == 1 ? "contact" : $"contact{contactCount}", observed, contact);
                }
                else WriteLog(stage, observed, contact, "");
            }

            internal void AbilityFx(string id, Hero h)
            {
                if (id != name) return;
                if (id == "cleave") Timing(id, "contact", h.TechniqueClipKey, h.TechniqueClipTime, h.TechniqueContactTime);
                if (id == "harvest")
                {
                    WriteLog("gameplay_contact", h.AnimTestSpinTime, 0f, "On-kill proc");
                    Queue("contact", h.AnimTestSpinTime, 0f);
                }
            }

            internal void ActionEnded(Hero h)
            {
                if (name == null || !phases.Contains("contact")) return;
                if (name == "dodge" && h.state == Hero.State.Dodge ||
                    h.state == Hero.State.Cast && Techniques.Owns(name) ||
                    h.state == Hero.State.Heavy && name == "heavy" ||
                    h.state == Hero.State.Attack && (name == h.MoveTraceId || name == "cleave"))
                    Queue("end", h.AnimTestActionTime, lastContact);
            }

            internal void Effect(string key, string profile)
            {
                if (name == null) return;
                float time = name == "harvest" ? Mathf.Max(0f, hero.AnimTestSpinTime) : hero.AnimTestActionTime;
                WriteLog("effect", time, lastContact, key + " / " + profile);
            }

            void Queue(string phase, float observed, float contact)
            {
                if (!phases.Add(phase)) return;
                WriteLog(phase, observed, contact, "");
                captures.Enqueue(phase);
            }

            void Capture(string phase, float observed, float contact)
            {
                Queue(phase, observed, contact);
                WriteViews(captures.Dequeue());
            }

            void WriteViews(string phase)
            {
                var camera = CameraRig.I.cam;
                string stem = Path.Combine(folder, $"{name}_{phase}");
                var pose = camera.transform;
                var position = pose.position;
                var rotation = pose.rotation;
                cameraCapture.Write(camera, stem + "_default.png");
                var root = hero.transform;
                var center = root.position + Vector3.up * 1.05f;
                var grip = hero.body.GetComponent<TwoHandGrip>();
                if (!hero.body.Held || !grip) throw new InvalidOperationException($"{name}: missing held greatsword or grip.");
                var axis = root.InverseTransformDirection(grip.GripAxis);
                float clearance = grip.BladeTip.y - root.position.y;
                WriteLog("pose", hero.AnimTestActionTime, lastContact, FormattableString.Invariant(
                    $"{phase} blend={hero.AnimTestActionWeight:F3} grip_error_m={TwoHandGrip.LastError:F3} tip_height_m={clearance:F3} blade_axis_local={axis.x:F3},{axis.y:F3},{axis.z:F3}"));
                try
                {
                    pose.SetPositionAndRotation(center + root.right * 4f, Quaternion.LookRotation(-root.right, Vector3.up));
                    cameraCapture.Write(camera, stem + "_side.png");
                }
                finally { pose.SetPositionAndRotation(position, rotation); }
            }

            void WriteLog(string stage, float observed, float contact, string detail)
                => log.AppendLine(FormattableString.Invariant(
                    $"{name}\t{stage}\t{Time.frameCount}\t{Time.timeAsDouble:F6}\t{clip}\t{observed:F4}\t{contact:F4}\t{detail}"));

            public void Dispose()
            {
                if (disposed) return;
                disposed = true;
                Time.captureDeltaTime = captureDelta;
                cameraCapture?.Dispose();
            }
        }
    }

    public partial class Hero
    {
        internal string MoveTraceId => state == State.Heavy ? "heavy" : curMove?.name ?? "weapon";
        internal int AnimTestCombo => state == State.Attack ? combo : 0;
        internal float AnimTestActionTime => anim.Time;
        internal float AnimTestActionWeight => anim.ActionW;
        internal float AnimTestSpinTime => spinT;
    }
}
#endif
