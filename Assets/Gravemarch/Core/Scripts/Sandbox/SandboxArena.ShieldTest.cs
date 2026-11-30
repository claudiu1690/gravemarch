#if GM_SANDBOX
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        bool shieldTest;

        void StartShieldTest()
        {
            shieldTest = true;
            StartCoroutine(RunShieldTest());
        }

        IEnumerator RunShieldTest()
        {
            float previousDelta = Time.captureDeltaTime;
            bool previousBackground = Application.runInBackground;
            Application.runInBackground = true;
            Time.captureFramerate = ShieldCapture.Rate;
            var test = new ShieldCapture(this, Hero.I);
            int exitCode = 0;
            try
            {
                using var frames = test.Frames().GetEnumerator();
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
                        Debug.LogException(error);
                        test.Report.AppendLine("# " + error.Message);
                        exitCode = 1;
                        break;
                    }
                    yield return wait;
                }
            }
            finally
            {
                test.Dispose();
                Time.captureDeltaTime = previousDelta;
                Application.runInBackground = previousBackground;
            }

            try { File.WriteAllText(Path.Combine(SaveFolder, "shieldtest_clips.txt"), test.Report.ToString()); }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogException(error);
                exitCode = 1;
            }
            Application.Quit(exitCode);
        }

        sealed class ShieldCapture : IDisposable
        {
            internal const int Rate = 60;
            readonly SandboxArena arena;
            readonly Hero hero;
            readonly WaitForEndOfFrame endOfFrame = new();
            readonly string folder = Path.Combine(SaveFolder, "shieldtest");
            readonly List<Vector3> vertices = new();
            readonly List<SkinnedMeshRenderer> bodyParts = new();
            readonly Vector3 home;
            readonly Quaternion facing;
            readonly bool previousAutopilot;
            Camera side;
            CameraCapture cameraCapture;
            Mesh baked;
            Transform chest, head;
            int sampled, overlaps, pairs;

            internal readonly StringBuilder Report = new(
                "# Overlap checks use the shield mesh bounds and posed torso/head mesh bounds in each body region's bone space.\n" +
                "stage\tframe\tclip\tclip_s\tintersects\n");

            internal ShieldCapture(SandboxArena arena, Hero hero)
            {
                this.arena = arena;
                this.hero = hero;
                home = hero.transform.position;
                facing = hero.transform.rotation;
                previousAutopilot = hero.autopilot;
            }

            internal IEnumerable<WaitForEndOfFrame> Frames()
            {
                Directory.CreateDirectory(folder);
                GM.I.EquipSandboxWeapon(GearTable.StarterId);
                arena.shieldRequested = true;
                arena.UpdateShield(hero);
                if (Weapons.Current != WeaponType.Sword || !hero.body.Held || !arena.ShieldVisible)
                    throw new InvalidOperationException("Shield test could not equip the Knight's sword and shield.");
                hero.autopilot = true;
                hero.hasAimPoint = false;
                hero.intent.Clear();
                SetupCapture();

                Prepare("idle", distant: true);
                foreach (var wait in Settle("idle", .4f)) yield return wait;
                Capture("idle");

                hero.intent.move = hero.transform.forward;
                foreach (var wait in Settle("run", .55f)) yield return wait;
                var runOffset = hero.transform.position - home;
                if (Vector3.Dot(runOffset, hero.intent.move) < .75f)
                    throw new InvalidOperationException("Shield test run was blocked.");
                Capture("run");
                hero.intent.move = Vector3.zero;

                Prepare("light_combo");
                foreach (var wait in Settle("light_combo", .25f)) yield return wait;
                hero.intent.attack = true;
                int swing = 0;
                double deadline = Deadline();
                while (swing < 3)
                {
                    yield return endOfFrame;
                    int combo = hero.ShieldTestCombo;
                    if (combo == 3) hero.intent.attack = false;
                    string pose = $"light_{Mathf.Max(1, combo)}";
                    Scan(pose);
                    if (combo == swing + 1 && hero.ShieldTestContact)
                    {
                        Capture(pose);
                        swing++;
                    }
                    CheckDeadline(deadline, "light combo");
                }
                foreach (var wait in Recover("light_3")) yield return wait;

                Prepare("heavy");
                foreach (var wait in Settle("heavy", .25f)) yield return wait;
                hero.intent.heavy = true;
                deadline = Deadline();
                do
                {
                    yield return endOfFrame;
                    hero.intent.heavy = false;
                    Scan("heavy");
                    CheckDeadline(deadline, "heavy");
                } while (hero.state != Hero.State.Heavy || !hero.ShieldTestContact);
                Capture("heavy");
                foreach (var wait in Recover("heavy")) yield return wait;

                Prepare("dodge", distant: true);
                foreach (var wait in Settle("dodge", .25f)) yield return wait;
                hero.intent.move = hero.transform.forward;
                hero.intent.dodge = true;
                deadline = Deadline();
                do
                {
                    yield return endOfFrame;
                    hero.intent.dodge = false;
                    hero.intent.move = Vector3.zero;
                    Scan("dodge");
                    CheckDeadline(deadline, "dodge");
                } while (hero.state != Hero.State.Dodge || hero.ShieldTestRoll < .35f);
                Capture("dodge");
                foreach (var wait in Recover("dodge")) yield return wait;
                foreach (var wait in Settle("dodge_recovery", .55f)) yield return wait;

                foreach (string id in Hotbar.Where(Techniques.Owns))
                {
                    if (!arena.byId.TryGetValue(id, out var row))
                        throw new InvalidOperationException($"Shield test requires {id}.");
                    Prepare(id);
                    foreach (var wait in Settle(id, .25f)) yield return wait;
                    hero.SandboxFire(row.skill);
                    deadline = Deadline();
                    do
                    {
                        yield return endOfFrame;
                        Scan(id);
                        CheckDeadline(deadline, $"{id} start ({row.lastSkip})");
                    } while (!hero.MoveTestCasting(row.skill));

                    float start = hero.MoveTestCastStart;
                    float contact = hero.MoveTestClipContact;
                    float windUp = Mathf.Lerp(hero.TechniqueClipTime, contact, .5f);
                    var take = hero.CurrentTake;
                    float last = take.more.Length == 0 ? contact : take.more[take.more.Length - 1];
                    var followClip = take.then == null ? hero.body.anim.Current : Library.AnimClip(take.then);
                    if (take.then != null) last = take.thenHit;
                    float followThrough = Mathf.Min(last + .15f, followClip.length - .055f);
                    int stage = 0;
                    while (hero.MoveTestCasting(row.skill))
                    {
                        bool landed = hero.PreviousTechniqueHit >= start;
                        if (stage == 0 && !landed && hero.TechniqueClipTime >= windUp)
                        {
                            Capture(id + "_windup");
                            stage++;
                        }
                        else if (stage == 1 && landed)
                        {
                            Capture(id + "_contact");
                            stage++;
                        }
                        else if (stage == 2 && hero.body.anim.Current == followClip && hero.TechniqueClipTime >= followThrough)
                        {
                            Capture(id + "_followthrough");
                            stage++;
                        }
                        yield return endOfFrame;
                        Scan(id);
                        CheckDeadline(deadline, id);
                    }

                    if (stage != 3)
                        throw new InvalidOperationException($"{id}: captured {stage}/3 poses ({row.lastSkip}).");
                    foreach (var wait in Settle(id + "_recovery", .2f)) yield return wait;
                }
            }

            void SetupCapture()
            {
                if (!CameraRig.I || !CameraRig.I.cam)
                    throw new InvalidOperationException("Shield test needs the sandbox camera.");
                Camera main = CameraRig.I.cam;
                side = new GameObject("Sandbox Shield Side Camera").AddComponent<Camera>();
                side.CopyFrom(main);
                side.enabled = false;
                side.rect = new Rect(0f, 0f, 1f, 1f);
                side.fieldOfView = 39f;
                side.nearClipPlane = .1f;
                if (main.TryGetComponent<UniversalAdditionalCameraData>(out var mainData))
                {
                    var sideData = side.GetUniversalAdditionalCameraData();
                    sideData.renderPostProcessing = mainData.renderPostProcessing;
                    sideData.renderShadows = mainData.renderShadows;
                    sideData.volumeLayerMask = mainData.volumeLayerMask;
                    sideData.volumeTrigger = mainData.volumeTrigger;
                }
                cameraCapture = new CameraCapture();

                var animator = hero.body.animator;
                chest = animator.GetBoneTransform(HumanBodyBones.Chest) ?? animator.GetBoneTransform(HumanBodyBones.Spine);
                head = animator.GetBoneTransform(HumanBodyBones.Head);
                baked = new Mesh();
            }

            void Prepare(string skill, bool distant = false)
            {
                foreach (var foe in Enemy.All.ToArray()) Horde.I.Despawn(foe);
                hero.ResetFxTestPosition(home, facing);
                hero.intent.Clear();
                hero.intent.aim = hero.transform.forward;
                arena.battle.SpawnSandboxFxFoes(skill, crowd: false, held: true, distant: distant);
                CameraRig.I.SetZoom(1f, instant: true);
                CameraRig.I.SnapBehindTarget();
            }

            IEnumerable<WaitForEndOfFrame> Settle(string stage, float seconds)
            {
                for (int i = 0; i < Mathf.CeilToInt(seconds * Rate); i++)
                {
                    yield return endOfFrame;
                    Scan(stage);
                }
            }

            IEnumerable<WaitForEndOfFrame> Recover(string stage)
            {
                double deadline = Deadline();
                while (hero.state != Hero.State.Free)
                {
                    yield return endOfFrame;
                    Scan(stage);
                    CheckDeadline(deadline, stage + " recovery");
                }
            }

            static double Deadline() => Time.realtimeSinceStartupAsDouble + 15;

            static void CheckDeadline(double deadline, string stage)
            {
                if (Time.realtimeSinceStartupAsDouble >= deadline)
                    throw new InvalidOperationException($"Shield test timed out during {stage}.");
            }

            void Scan(string stage)
            {
                if (!arena.ShieldVisible) throw new InvalidOperationException("The shield disappeared during " + stage);
                // The paper doll can replace its skinned parts after the test begins.
                hero.body.GetComponentsInChildren(false, bodyParts);
                bool torsoOverlap = Intersects(chest, torso: true);
                bool headOverlap = Intersects(head, torso: false);
                sampled++;
                if (!torsoOverlap && !headOverlap) return;
                overlaps++;
                string region = torsoOverlap ? (headOverlap ? "torso,head" : "torso") : "head";
                Report.AppendLine(FormattableString.Invariant(
                    $"{stage}\t{Time.frameCount}\t{hero.body.anim.CurrentName}\t{hero.body.anim.Time:F4}\t{region}"));
            }

            bool Intersects(Transform bone, bool torso)
            {
                if (!bone) throw new InvalidOperationException("Missing torso or head bone for shield test.");
                var toBone = bone.worldToLocalMatrix;
                var bodyBounds = new Bounds();
                bool found = false;
                foreach (var part in bodyParts)
                {
                    if (!part || !part.enabled || !part.gameObject.activeInHierarchy || !part.sharedMesh) continue;
                    string code = HeroBody.Code(part.name);
                    bool matches = torso ? code == "TORS" : code is "HEAD" or "AHED" or "AFAC" or "HAIR" or "FCHR" or "NOSE" or "EARL" or "EARR";
                    if (!matches) continue;
                    part.BakeMesh(baked);
                    baked.GetVertices(vertices);
                    var toRegion = toBone * part.localToWorldMatrix;
                    foreach (var vertex in vertices)
                    {
                        var at = toRegion.MultiplyPoint3x4(vertex);
                        if (!found) { bodyBounds = new Bounds(at, Vector3.zero); found = true; }
                        else bodyBounds.Encapsulate(at);
                    }
                }
                if (!found) throw new InvalidOperationException("Missing visible body meshes for shield overlap checks.");

                var mesh = arena.shield;
                var local = mesh.sharedMesh.bounds;
                var toRegionShield = toBone * mesh.transform.localToWorldMatrix;
                var shieldBounds = new Bounds(toRegionShield.MultiplyPoint3x4(local.center), Vector3.zero);
                for (int corner = 0; corner < 8; corner++)
                {
                    var at = new Vector3((corner & 1) == 0 ? local.min.x : local.max.x,
                        (corner & 2) == 0 ? local.min.y : local.max.y, (corner & 4) == 0 ? local.min.z : local.max.z);
                    shieldBounds.Encapsulate(toRegionShield.MultiplyPoint3x4(at));
                }
                return shieldBounds.Intersects(bodyBounds);
            }

            void Capture(string pose)
            {
                cameraCapture.Write(CameraRig.I.cam, Path.Combine(folder, pose + "_default.png"));
                var root = hero.transform;
                var left = -root.right;
                var eye = root.position + Vector3.up * 1.05f + root.forward * .6f;
                side.transform.SetPositionAndRotation(eye + left * 4.25f, Quaternion.LookRotation(-left));
                cameraCapture.Write(side, Path.Combine(folder, pose + "_side.png"));
                pairs++;
                Report.AppendLine($"# {pose} captured at frame {Time.frameCount}.");
            }

            public void Dispose()
            {
                hero.intent.Clear();
                hero.autopilot = previousAutopilot;
                if (side) Destroy(side.gameObject);
                cameraCapture?.Dispose();
                if (baked) Destroy(baked);
                Report.AppendLine($"# {sampled} sampled frames, {overlaps} overlaps, {pairs} image pairs.");
            }
        }

        sealed class CameraCapture : IDisposable
        {
            readonly RenderTexture target = new(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32);
            readonly Texture2D pixels = new(Screen.width, Screen.height, TextureFormat.RGB24, false);

            internal void Write(Camera camera, string path)
            {
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                if (!camera || !RenderPipeline.SupportsRenderRequest(camera, request) || !target.IsCreated() && !target.Create())
                    throw new InvalidOperationException("Could not render the sandbox camera to a capture target.");
                var previous = RenderTexture.active;
                try
                {
                    RenderPipeline.SubmitRenderRequest(camera, request);
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                    File.WriteAllBytes(path, pixels.EncodeToPNG());
                }
                finally { RenderTexture.active = previous; }
            }

            public void Dispose()
            {
                target.Release();
                Destroy(target);
                Destroy(pixels);
            }
        }
    }

    public partial class Hero
    {
        internal int ShieldTestCombo => state == State.Attack ? combo : 0;
        internal bool ShieldTestContact => fired;
        internal float ShieldTestRoll => stateT / dodgeDur;
    }
}
#endif
