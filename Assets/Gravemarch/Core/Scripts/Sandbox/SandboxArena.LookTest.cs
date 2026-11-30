#if GM_SANDBOX
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Gravemarch.Core
{
    public sealed partial class SandboxArena
    {
        bool lookTest;

        void StartLookTest()
        {
            lookTest = true;
            StartCoroutine(RunLookTest());
        }

        IEnumerator RunLookTest()
        {
            var report = new StringBuilder("Knight sandbox look test\n");
            float previousDelta = Time.captureDeltaTime;
            bool previousBackground = Application.runInBackground;
            Application.runInBackground = true;
            Time.captureFramerate = 60;
            int exitCode = 0, images = 0;
            try
            {
                using var frames = LookTestFrames(report, () => images++).GetEnumerator();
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
                        report.AppendLine("ERROR " + error.Message);
                        exitCode = 1;
                        break;
                    }
                    yield return wait;
                }
            }
            finally
            {
                Time.captureDeltaTime = previousDelta;
                Application.runInBackground = previousBackground;
            }

            report.AppendLine($"Captured {images}/48 images.");
            string summary = report.ToString();
            if (images != 48 || summary.Contains("MISSING ") || summary.Contains(" REVIEW")) exitCode = 1;
            try { File.WriteAllText(Path.Combine(SaveFolder, "looktest.txt"), summary); }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogException(error);
                exitCode = 1;
            }
            Application.Quit(exitCode);
        }

        IEnumerable<WaitForEndOfFrame> LookTestFrames(StringBuilder report, Action imageWritten)
        {
            if (!StartKnightLookMode()) throw new InvalidOperationException(status);
            for (int i = 0; i < knightLooks.sets.Length; ++i) ReportLook(report, i, knightLooks.sets[i]);
            if (!Hero.UseTypes || Weapons.Current != WeaponType.Greatsword)
                throw new InvalidOperationException("Look test requires the current greatsword moveset.");

            string folder = Path.Combine(SaveFolder, "looktest");
            Directory.CreateDirectory(folder);
            battle.ClearSandboxFoes();
            var hero = Hero.I;
            var home = hero.transform.position;
            var facing = hero.transform.rotation;
            var rig = CameraRig.I;
            if (!rig || !rig.cam) throw new InvalidOperationException("The arena camera is missing.");
            rig.SetZoom(1f, instant: true);
            hero.autopilot = true;
            hero.hasAimPoint = false;
            hero.intent.Clear();

            var endOfFrame = new WaitForEndOfFrame();
            using var cameraCapture = new CameraCapture();
            using var fit = new LookFitProbe();
            var main = rig.cam;
            var close = new GameObject("Knight Look Test Camera").AddComponent<Camera>();
            try
            {
                close.CopyFrom(main);
                close.enabled = false;
                close.fieldOfView = 41f;
                if (main.TryGetComponent<UniversalAdditionalCameraData>(out var mainData))
                {
                    var data = close.GetUniversalAdditionalCameraData();
                    data.renderPostProcessing = mainData.renderPostProcessing;
                    data.renderShadows = mainData.renderShadows;
                    data.volumeLayerMask = mainData.volumeLayerMask;
                    data.volumeTrigger = mainData.volumeTrigger;
                }

                report.AppendLine("\nPose diagnostics (palm-to-hilt in metres, blade centreline vs posed meshes). Review edge and guard clearance in the PNGs.");
                for (int i = 0; i < knightLooks.sets.Length; ++i)
                {
                    if (!ShowKnightLook(i)) { report.AppendLine("MISSING usable sword for set " + (i + 1)); continue; }
                    var set = knightLooks.sets[i];
                    Reset();
                    for (int frame = 0; frame < 30; frame++)
                    {
                        yield return endOfFrame;
                        if (frame >= 18) fit.Sample(hero.body, set);
                    }
                    fit.Write(report, i, "idle");
                    Capture(i, "idle_front", 0f, orbitDefault: true);
                    Capture(i, "idle_threequarter", 45f, orbitDefault: true);
                    Capture(i, "idle_side", 90f, orbitDefault: true);
                    Capture(i, "idle_back", 180f, orbitDefault: true);

                    hero.intent.move = facing * Vector3.forward;
                    for (int frame = 0; frame < 33; frame++)
                    {
                        yield return endOfFrame;
                        if (frame >= 12) fit.Sample(hero.body, set);
                    }
                    if (Vector3.Dot(hero.transform.position - home, hero.intent.move) < .75f)
                        throw new InvalidOperationException("The Knight's run was blocked.");
                    fit.Write(report, i, "run");
                    Capture(i, "run", 60f);

                    Reset();
                    for (int frame = 0; frame < 24; frame++) yield return endOfFrame;
                    hero.intent.heavy = true;
                    bool captured = false;
                    double deadline = Time.realtimeSinceStartupAsDouble + 15;
                    do
                    {
                        yield return endOfFrame;
                        hero.intent.heavy = false;
                        if (Time.realtimeSinceStartupAsDouble >= deadline)
                            throw new InvalidOperationException("The heavy swing timed out.");
                        if (hero.state != Hero.State.Heavy) continue;
                        fit.Sample(hero.body, set);
                        if (!captured && hero.LookTestHeavyContact)
                        {
                            Capture(i, "heavy_contact", 45f);
                            captured = true;
                            report.AppendLine(FormattableString.Invariant(
                                $"set{i + 1} heavy contact: {hero.body.anim.CurrentName} {hero.body.anim.Time:F3} s"));
                        }
                    } while (!captured || hero.state == Hero.State.Heavy);
                    fit.Write(report, i, "heavy");
                }
            }
            finally
            {
                hero.intent.Clear();
                Destroy(close.gameObject);
            }

            void Reset()
            {
                hero.ResetLookTestPosition(home, facing);
                hero.intent.Clear();
                hero.intent.aim = facing * Vector3.forward;
                rig.SnapBehindTarget();
            }

            void Capture(int index, string pose, float yaw, bool orbitDefault = false)
            {
                var root = hero.transform;
                var direction = Quaternion.Euler(0f, yaw, 0f) * root.forward;
                var originalPosition = main.transform.position;
                var originalRotation = main.transform.rotation;
                var prefix = Path.Combine(folder, $"set{index + 1}_{pose}");
                try
                {
                    if (orbitDefault)
                    {
                        Vector3 offset = originalPosition - root.position;
                        float turn = Vector3.SignedAngle(Vector3.ProjectOnPlane(offset, Vector3.up), direction, Vector3.up);
                        var orbit = Quaternion.Euler(0f, turn, 0f);
                        main.transform.SetPositionAndRotation(root.position + orbit * offset, orbit * originalRotation);
                    }
                    cameraCapture.Write(main, prefix + "_default.png");
                    imageWritten();
                }
                finally { main.transform.SetPositionAndRotation(originalPosition, originalRotation); }

                Vector3 centre = root.position + Vector3.up * 1.03f;
                Vector3 eye = centre + Vector3.up * .16f + direction * 4.75f;
                close.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(centre - eye));
                cameraCapture.Write(close, prefix + "_close.png");
                imageWritten();
            }
        }

        static void ReportLook(StringBuilder report, int index, KnightLooks.Set set)
        {
            report.AppendLine($"\nSet {index + 1} {set.name} — {set.finish}");
            report.AppendLine($"  Weapon: {set.swordPath}");
            if (!set.sword || !set.sword.GetComponentInChildren<MeshFilter>(true)?.sharedMesh)
                report.AppendLine($"  MISSING weapon mesh: {set.swordPath}");
            report.AppendLine(FormattableString.Invariant(
                $"  Source grip Y: right {set.rightGripY:F4}, left {set.leftGripY:F4}; roll {set.swordRotation.eulerAngles.y:F0}°; held length {KnightLooks.HeldLength:F2} m"));
            report.AppendLine($"  Headpiece: {(set.closedHelm ? "closed helm, hair and beard hidden" : "open, hair hidden")}");
            var slots = new HashSet<string>();
            foreach (var part in set.parts)
            {
                slots.Add(HeroBody.Code(Path.GetFileNameWithoutExtension(part.path)));
                report.AppendLine("  " + part.path);
                if (!part.prefab || !part.prefab.GetComponentInChildren<SkinnedMeshRenderer>(true)?.sharedMesh)
                    report.AppendLine("  MISSING part mesh: " + part.path);
                if (!(part.sorcerer ? set.sorcererMap : set.knightMap))
                    report.AppendLine("  MISSING base colour map for " + part.path);
            }
            var absent = new List<string>();
            if (!slots.Contains("ASHL")) absent.Add("shoulders");
            if (!slots.Contains("AEBL")) absent.Add("elbows");
            if (!slots.Contains("AKNL")) absent.Add("knees");
            if (!slots.Contains("ABAC")) absent.Add("cape");
            if (absent.Count > 0) report.AppendLine("  Optional slots left bare: " + string.Join(", ", absent));
        }

        sealed class LookFitProbe : IDisposable
        {
            readonly Mesh baked = new();
            readonly List<Vector3> vertices = new();
            readonly List<int> triangles = new();
            readonly List<SkinnedMeshRenderer> renderers = new();
            readonly HashSet<string> intersections = new();
            int samples;
            float rightError, leftError;

            internal void Sample(HeroBody body, KnightLooks.Set set)
            {
                samples++;
                var weapon = body.Held.transform;
                Vector3 right = weapon.TransformPoint(Vector3.up * set.rightGripY);
                Vector3 left = weapon.TransformPoint(Vector3.up * set.leftGripY);
                rightError = Mathf.Max(rightError, Vector3.Distance(body.rightHand.TransformPoint(set.rightPalm), right));
                leftError = Mathf.Max(leftError, Vector3.Distance(body.leftHand.TransformPoint(set.leftPalm), left));
                var mesh = weapon.GetComponentInChildren<MeshFilter>();
                Vector3 start = weapon.TransformPoint(Vector3.up * set.bladeStartY);
                Vector3 tip = mesh.transform.TransformPoint(Vector3.up * mesh.sharedMesh.bounds.max.y);
                body.GetComponentsInChildren(false, renderers);
                foreach (var renderer in renderers)
                {
                    if (!renderer.enabled || !renderer.sharedMesh || intersections.Contains(renderer.name)) continue;
                    if (CutsMesh(renderer, start, tip)) intersections.Add(renderer.name);
                }
            }

            bool CutsMesh(SkinnedMeshRenderer renderer, Vector3 start, Vector3 tip)
            {
                var worldDelta = tip - start;
                if (!renderer.bounds.IntersectRay(new Ray(start, worldDelta.normalized), out float distance) ||
                    distance > worldDelta.magnitude) return false;

                var transform = renderer.transform;
                Vector3 a = transform.InverseTransformPoint(start);
                Vector3 delta = transform.InverseTransformPoint(tip) - a;
                renderer.BakeMesh(baked);
                baked.GetVertices(vertices);
                for (int submesh = 0; submesh < baked.subMeshCount; ++submesh)
                {
                    baked.GetTriangles(triangles, submesh);
                    for (int i = 0; i < triangles.Count; i += 3)
                        if (CutsTriangle(a, delta, vertices[triangles[i]], vertices[triangles[i + 1]], vertices[triangles[i + 2]]))
                            return true;
                }
                return false;
            }

            static bool CutsTriangle(Vector3 start, Vector3 delta, Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 ab = b - a, ac = c - a;
                Vector3 p = Vector3.Cross(delta, ac);
                float determinant = Vector3.Dot(ab, p);
                if (Mathf.Abs(determinant) < 1e-8f) return false;
                Vector3 relative = start - a;
                float u = Vector3.Dot(relative, p) / determinant;
                if (u < 0f || u > 1f) return false;
                Vector3 q = Vector3.Cross(relative, ab);
                float v = Vector3.Dot(delta, q) / determinant;
                if (v < 0f || u + v > 1f) return false;
                float t = Vector3.Dot(ac, q) / determinant;
                return t >= 0f && t <= 1f;
            }

            internal void Write(StringBuilder report, int i, string pose)
            {
                string cuts = intersections.Count > 0 ? string.Join(", ", intersections) : "clear";
                string review = intersections.Count > 0 || leftError > .03f || rightError > .03f ? " REVIEW" : "";
                report.AppendLine(FormattableString.Invariant(
                    $"set{i + 1} {pose}: {samples} sampled, max palm offsets R {rightError:F3} L {leftError:F3}, blade {cuts}{review}"));
                rightError = leftError = 0f;
                samples = 0;
                intersections.Clear();
            }

            public void Dispose() => Destroy(baked);
        }
    }

    public partial class Hero
    {
        internal bool LookTestHeavyContact => fired;

        internal void ResetLookTestPosition(Vector3 position, Quaternion rotation)
        {
            cc.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            cc.enabled = true;
            yVel = 0f;
        }
    }
}
#endif
