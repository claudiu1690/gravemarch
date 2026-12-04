using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravemarch.Core
{
    public partial class AutoPilot
    {
        static readonly bool PlanProof = Requested() && Environment.GetCommandLineArgs().Contains("-r39plan");
        bool planStaged, firstArenaBody;
        readonly HashSet<string> planShots = new();
        readonly Dictionary<int, int> arenaSizes = new();
        readonly Dictionary<int, int> arenaHeavies = new();
        Battle planObserved;
        float nextShotTry;
        bool writingPlanShot;
        Mesh posedMesh;
        static readonly bool TakePlanShots = PlanProof && ArgInt("-r39shots", 0) == 1;

        static readonly bool CinderSeatShot = TakePlanShots && Arg("-autotestProvince") == "cinder_seat";

        void LateUpdate()
        {
            if (!PlanProof) return;
            if (GameState.Flow == FlowState.ConquestMap)
            {
                if (!planStaged && battles == 1)
                {
                    planStaged = true;
                    var map = GM.I.campaign;
                    var p = map.Find(Arg("-autotestProvince") ?? "cold_harrow");
                    if (p == null) throw new InvalidOperationException("Missing proof province");
                    if (int.TryParse(Arg("-r39event"), out int evt))
                        p.eventName = evt switch { 1 => BattlePlan.RunnerPacks, 2 => BattlePlan.CaptainsGuard, _ => "" };
                    GameState.Provinces = map.Views();
                    GameRequests.SelectProvince?.Invoke(p.id);
                }
                return;
            }
            var b = Battle.I;
            if (!b || !b.arena || b.over || planObserved == b || GameState.Flow != FlowState.Battle) return;
            planObserved = b;
            nextShotTry = 0;
            firstArenaBody = false;
            arenaSizes.Clear();
            arenaHeavies.Clear();
            planShots.Clear();
            if (CinderSeatShot)
            {
                RenderPipelineManager.beginContextRendering -= FramePlanShot;
                RenderPipelineManager.beginContextRendering += FramePlanShot;
            }
        }

        // Run after all camera rigs and proof coroutines have positioned the cameras, before URP culls.
        // Read the rendered frame synchronously at end-of-frame so stock bot screenshot requests cannot replace it.
        void FramePlanShot(ScriptableRenderContext context, List<Camera> cameras)
        {
            var b = planObserved;
            var cam = GM.I ? GM.I.cam : null;
            if (!b || b.over || b.time < nextShotTry || writingPlanShot || GameState.Flow != FlowState.Battle ||
                !cam || !cameras.Contains(cam) || CameraRig.I && !CameraRig.I.enabled) return;

            if (!b.arena || !b.Host) return;
            const string name = "cinder_seat_hurler";
            string kind = EnemyKind.CinderHurler.name;
            if (planShots.Contains(name)) return;
            nextShotTry = b.time + .12f;
            if (!Enemy.All.Any(e => Risen(e) && e.kind.name == kind)) return;

            var pose = new Pose(cam.transform.position, cam.transform.rotation);
            float fov = cam.fieldOfView;
            bool handedToWriter = false;
            try
            {
                float height = 0f;
                var framed = new List<Enemy>();
                {
                    Physics.SyncTransforms();
                    var bodies = MeasurePlanBodies();
                    var candidates = bodies.Keys.Where(e => Risen(e) && e.kind.name == kind).ToList();
                    if (candidates.Count == 0) return;
                    var spikes = SpikeBounds();
                    bool ClearView()
                    {
                        framed.Clear(); height = 1f;
                        foreach (var e in candidates)
                        {
                            if (!BodyInShot(cam, e, bodies, spikes, out float h) || h < .14f) continue;
                            framed.Add(e);
                            height = Mathf.Min(height, h);
                            return true;
                        }
                        return false;
                    }
                    if (!ClearView())
                    {
                        var anchor = candidates[0];
                        Vector3 focus = bodies[anchor].center;
                        Vector3 facing = anchor.transform.forward;
                        // A close three-quarter portrait for a named body, or an elevated view of a real cluster.
                        for (int angle = 0; angle < 8; angle++)
                        {
                            Vector3 back = Quaternion.Euler(0, 30f + 45f * angle, 0) * facing;
                            float size = bodies[anchor].size.y;
                            Vector3 eye = focus + back * (2.5f * size) + Vector3.up * (size * .85f);
                            if (Physics.CheckSphere(eye, .2f, CameraRig.CameraMask, QueryTriggerInteraction.Ignore)) continue;
                            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
                            cam.fieldOfView = 44f;
                            if (ClearView()) break;
                        }
                        if (framed.Count == 0) return;
                    }
                }
                writingPlanShot = true;
                StartCoroutine(WritePlanShot(cam, pose, fov, name, kind, framed, height, b.time));
                handedToWriter = true;
            }
            finally
            {
                if (!handedToWriter)
                {
                    cam.transform.SetPositionAndRotation(pose.position, pose.rotation);
                    cam.fieldOfView = fov;
                }
            }
        }

        static bool Risen(Enemy e) => e && e.Alive && !e.hidden && !e.inTell && e.state != Enemy.State.Rising;

        // Import bounds on these skins are oversized cubes for animation culling. Bake the current body pose,
        // excluding attached props. Other rendered bodies, including falling ones, can block the two sightlines.
        Dictionary<Enemy, Bounds> MeasurePlanBodies()
        {
            if (!posedMesh) posedMesh = new Mesh();
            var bodies = new Dictionary<Enemy, Bounds>();
            foreach (var e in Enemy.All)
            {
                if (!e || e.hidden || e.rends == null) continue;
                Bounds body = default;
                bool measured = false;
                foreach (var skin in e.rends)
                {
                    if (!skin || !skin.enabled || !skin.gameObject.activeInHierarchy || !skin.sharedMesh) continue;
                    skin.BakeMesh(posedMesh);
                    posedMesh.RecalculateBounds();
                    foreach (var corner in Corners(posedMesh.bounds))
                    {
                        var world = skin.transform.TransformPoint(corner);
                        if (measured) body.Encapsulate(world);
                        else { body = new Bounds(world, Vector3.zero); measured = true; }
                    }
                }
                if (body.size.y > .1f) bodies[e] = body;
            }
            return bodies;
        }

        static IEnumerable<Vector3> Corners(Bounds bounds)
        {
            var lo = bounds.min; var hi = bounds.max;
            for (int i = 0; i < 8; i++)
                yield return new Vector3((i & 1) == 0 ? lo.x : hi.x, (i & 2) == 0 ? lo.y : hi.y, (i & 4) == 0 ? lo.z : hi.z);
        }

        // The Grave Spikes are rendered mesh particles with no physics colliders.
        static List<Bounds> SpikeBounds()
        {
            var bounds = new List<Bounds>();
            foreach (var (key, go) in FxPool.LiveFrom(0))
            {
                if (!go || !(key.StartsWith("bone_burst") || key == "lord_spikes" || key == "bone_chips")) continue;
                foreach (var r in go.GetComponentsInChildren<ParticleSystemRenderer>())
                    if (r.enabled && r.renderMode == ParticleSystemRenderMode.Mesh && r.GetComponent<ParticleSystem>().particleCount > 0)
                        bounds.Add(r.bounds);
            }
            return bounds;
        }

        static bool BodyInShot(Camera cam, Enemy e, Dictionary<Enemy, Bounds> bodies, List<Bounds> spikes, out float height)
        {
            Bounds body = bodies[e];
            Vector3 lift = Vector3.up * body.extents.y;
            height = cam.WorldToViewportPoint(body.center + lift).y - cam.WorldToViewportPoint(body.center - lift).y;
            if (height < .04f) return false;
            foreach (var corner in Corners(body))
            {
                var p = cam.WorldToViewportPoint(corner);
                if (p.z < cam.nearClipPlane || p.z > cam.farClipPlane || p.x < .1f || p.x > .9f || p.y < .1f || p.y > .9f) return false;
            }
            Vector3 head = e.headBone ? e.headBone.position : body.center + lift * .76f;
            var animator = e.anim ? e.anim.GetComponent<Animator>() : null;
            var chest = animator && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Chest) : null;
            bool Clear(Vector3 point)
            {
                var delta = point - cam.transform.position;
                var ray = new Ray(cam.transform.position, delta.normalized);
                float reach = delta.magnitude;
                if (Physics.RaycastAll(ray, reach, Physics.AllLayers, QueryTriggerInteraction.Ignore)
                    .Any(hit => !hit.collider.transform.IsChildOf(e.transform))) return false;
                bool Blocks(Bounds obstacle) => obstacle.Contains(ray.origin) ||
                    obstacle.IntersectRay(ray, out float distance) && distance < reach;
                return !spikes.Any(Blocks) && !bodies.Any(pair => pair.Key != e && Blocks(pair.Value));
            }
            return Clear(head) && Clear(chest ? chest.position : body.center + lift * .22f);
        }

        IEnumerator WritePlanShot(Camera cam, Pose previous, float fov, string name, string subject, List<Enemy> framed, float height, float at)
        {
            var pose = new Pose(cam.transform.position, cam.transform.rotation);
            float shotFov = cam.fieldOfView;
            int frame = Time.frameCount;
            yield return new WaitForEndOfFrame();
            Texture2D image = null;
            try
            {
                if (!cam || Time.frameCount != frame || cam.transform.position != pose.position ||
                    cam.transform.rotation != pose.rotation || cam.fieldOfView != shotFov) yield break;
                if (framed.Any(e => !Risen(e) || !e.rends.Any(r => r && r.enabled && r.isVisible))) yield break;
                image = ScreenCapture.CaptureScreenshotAsTexture();
                if (!image || image.width != 1920 || image.height != 1080)
                {
                    Debug.LogError("[Plan] invalid framebuffer for " + name);
                    Application.Quit(1);
                    yield break;
                }
                // A minimized or hidden Windows player can return a black backbuffer.
                bool lit = false;
                for (int y = 1; y < 10 && !lit; y++)
                    for (int x = 1; x < 10 && !lit; x++)
                        lit = image.GetPixel(x * image.width / 10, y * image.height / 10).maxColorComponent > .03f;
                if (!lit) yield break;
                File.WriteAllBytes(Path.Combine(dir, "plan_" + name + ".png"), image.EncodeToPNG());
                planShots.Add(name);
                LogPlan($"[Plan] shot {name} t={at:F2} subject={subject} visible={framed.Count} minHeight={height:F3} frame={frame}");
            }
            finally
            {
                if (image) Destroy(image);
                if (cam) { cam.transform.SetPositionAndRotation(previous.position, previous.rotation); cam.fieldOfView = fov; }
                writingPlanShot = false;
            }
        }

        static void LogPlan(FormattableString message) => Debug.Log(FormattableString.Invariant(message));

        internal void PlanArenaSpawn(Battle b, int wave, Enemy e)
        {
            if (!PlanProof) return;
            arenaSizes.TryGetValue(wave, out int n); arenaSizes[wave] = n + 1;
            if (!firstArenaBody)
            {
                firstArenaBody = true;
                LogPlan($"[Plan] arena first t={b.time:F2} wave={wave} kind={e.kind.name}");
            }
            if (e.kind.name is "Tomb-bearer" or "Slag Golem")
            {
                arenaHeavies.TryGetValue(wave, out int count); arenaHeavies[wave] = count + 1;
                LogPlan($"[Plan] arena heavy wave={wave} kind={e.kind.name} model={e.model.key}");
            }
        }

        internal void PlanResult(Battle b, RunResult r)
        {
            if (!PlanProof || !b.arena) return;
            Debug.Log("[Plan] arena waves " + string.Join(" ", arenaSizes.OrderBy(x => x.Key).Select(x => $"{x.Key}={x.Value}")) +
                " heavies " + string.Join(" ", arenaHeavies.OrderBy(x => x.Key).Select(x => $"{x.Key}={x.Value}")));
            if (!CinderSeatShot || !b.Host) return;
            RenderPipelineManager.beginContextRendering -= FramePlanShot;
            if (posedMesh) Destroy(posedMesh);
            if (!planShots.Contains("cinder_seat_hurler"))
            {
                Debug.LogError("[Plan] missing required shot cinder_seat_hurler");
                Application.Quit(1);
            }
        }

    }
}
