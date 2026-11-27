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
        int nextSample = 10, maxPlanAlive, ambientFrom60, heavyFrom60, maxCaptains;
        readonly HashSet<string> planShots = new();
        readonly Dictionary<int, int> arenaSizes = new();
        readonly Dictionary<int, int> arenaHeavies = new();
        readonly List<(string kind, Vector3 where, float time)> heard = new();
        Battle planObserved;
        float shotCaptainFrom = -1, shotHeavyFrom = -1, nextShotTry;
        bool writingPlanShot, heraldHitchDone;
        static readonly bool TestHeraldHitch = PlanProof && Environment.GetCommandLineArgs().Contains("-r39heraldhitch");
        Mesh posedMesh;
        const int CrowdInShot = 8;
        static readonly int[] FieldSamples = { 90, 200, 300 };
        static readonly bool TakePlanShots = PlanProof && ArgInt("-r39shots", 0) == 1;

        static readonly bool CinderSeatShot = TakePlanShots && Arg("-autotestProvince") == "cinder_seat";

        // The stock bot still selects, attacks, drives, picks cards and settles the fight.
        // Stage only the requested field/composition before its ordinary Attack request.
        // round 39 merge (Core A): Unity calls one LateUpdate per class; it runs the Opening and Plan proofs in turn.
        void LateUpdate() { OpeningLateUpdate(); PlanLateUpdate(); }

        void PlanLateUpdate()
        {
            if (!PlanProof) return;
            if (GameState.Flow == FlowState.ConquestMap)
            {
                if (!planStaged && battles == 1) StagePlan();
                return;
            }
            var b = Battle.I;
            if (!b || !Horde.I || b.time <= 0f || b.over || GameState.Flow != FlowState.Battle) return;
            if (planObserved != b)
            {
                ambientFrom60 = heavyFrom60 = maxCaptains = 0;
                planObserved = b; nextSample = 10; maxPlanAlive = 0; heard.Clear(); shotCaptainFrom = shotHeavyFrom = -1;
                nextShotTry = 0;
                if (TakePlanShots)
                {
                    RenderPipelineManager.beginContextRendering -= FramePlanShot;
                    RenderPipelineManager.beginContextRendering += FramePlanShot;
                }
                GameEvents.Herald -= HeardPlanHerald;
                GameEvents.Herald += HeardPlanHerald;
                firstArenaBody = false; arenaSizes.Clear(); arenaHeavies.Clear(); planShots.Clear();
            }
            var plan = BattlePlan.Current;
            if (TestHeraldHitch && !heraldHitchDone && b.taken == 4 && b.time > 209f && b.time < 211f)
            {
                var beat = plan.beats.Find(x => x.kind == "captain" && x.at == 210f);
                float left = beat == null ? -1f : beat.heraldAt + BattlePlan.HeraldLead - b.time;
                if (left > 0f && left <= .15f)
                {
                    heraldHitchDone = true;
                    LogPlan($"[Plan] hitch b5 kind=captain t={b.time:F2} remaining={left:F3} stallMs=350");
                    System.Threading.Thread.Sleep(350);
                }
            }
            int alive = Enemy.All.Count(e => e && e.Alive);
            maxPlanAlive = Mathf.Max(maxPlanAlive, alive);
            if (b.time >= nextSample)
            {
                LogPlan($"[Plan] b{b.taken + 1} t={nextSample} alive={alive} target={plan.TargetAlive(b.time)} actualTime={b.time:F2}");
                nextSample += 10;
            }
        }

        void StagePlan()
        {
            planStaged = true;
            var map = GM.I.campaign;
            var p = map.Find(Arg("-autotestProvince") ?? "cold_harrow");
            if (p == null) throw new InvalidOperationException("Missing proof province");
            if (Arg("-r39army") is string army)
                p.army = new[] { BattlePlan.Muster, BattlePlan.Flood, BattlePlan.Rangers, BattlePlan.Guard }
                    .Single(x => string.Equals(x.Substring(4), army, StringComparison.OrdinalIgnoreCase));
            if (int.TryParse(Arg("-r39event"), out int evt)) p.eventName = BattlePlan.Events[evt];
            GameState.Provinces = map.Views();
            var view = GameState.Provinces.Single(v => v.id == p.id);
            if (BattlePlan.CanChoose(ProgressionDebug.Held(map.taken) + 1, p) && !p.held)
            {
                string[] expected = { "No shrine wakes here. Pays +50% Grave-iron from this battle.",
                    "Two more captains rise. Pays +50% Grave-iron from this battle." };
                if (!view.riskLines.SequenceEqual(expected))
                {
                    Debug.LogError("[Plan] unexpected risk lines " + string.Join(" | ", view.riskLines));
                    Application.Quit(1);
                    return;
                }
                Debug.Log("[Plan] risk lines " + string.Join(" | ", view.riskLines));
            }
            GameRequests.SelectProvince?.Invoke(p.id);
            if (int.TryParse(Arg("-r39risk"), out int mask))
                GameRequests.ChooseRisks?.Invoke(BattlePlan.Risks.Where((r, i) => (mask & (1 << i)) != 0).ToList());
            LogPlan($"[Plan] staged seed={Seed} province={p.id} mode={p.battle} army={p.army} event={p.eventName} risks={string.Join(",", p.risksTaken)}");
        }

        IEnumerable<string> RequiredPlanShots(Battle b)
        {
            if (b.arena && b.Host && CinderSeatShot) yield return "cinder_seat_hurler";
            if (b.arena || b.march || b.regent) yield break;
            if (b.taken == 0)
            {
                foreach (int t in FieldSamples) yield return "b1_" + t;
                yield return "captain_arrival";
                yield break;
            }
            yield return BattlePlan.Current.Army.Substring(4) + "_peak";
            if (BattlePlan.Current.Army == BattlePlan.Guard && !b.Host) yield return "tomb_bearer_hold";
        }

        // Run after all camera rigs and proof coroutines have positioned the cameras, before URP culls.
        // Read the rendered frame synchronously at end-of-frame so stock bot screenshot requests cannot replace it.
        void FramePlanShot(ScriptableRenderContext context, List<Camera> cameras)
        {
            var b = planObserved;
            var cam = GM.I ? GM.I.cam : null;
            if (!b || b.over || b.time < nextShotTry || writingPlanShot || GameState.Flow != FlowState.Battle ||
                !cam || !cameras.Contains(cam) || CameraRig.I && !CameraRig.I.enabled) return;

            string name = null, kind = null;
            bool crowd = false;
            if (b.arena && b.Host && CinderSeatShot)
            {
                name = "cinder_seat_hurler";
                kind = EnemyKind.CinderHurler.name;
            }
            else if (!b.arena && !b.march && !b.regent)
            {
                if (b.taken == 0)
                {
                    foreach (int t in FieldSamples)
                        if (b.time >= t && b.time <= t + 2) name = "b1_" + t;
                    if (shotCaptainFrom >= 0 && b.time <= shotCaptainFrom + 12)
                    {
                        name = "captain_arrival"; kind = b.kCaptain.name;
                    }
                }
                else if (shotHeavyFrom >= 0 && b.time <= shotHeavyFrom + 12 && BattlePlan.Current.Army == BattlePlan.Guard && !b.Host)
                {
                    name = "tomb_bearer_hold"; kind = "Tomb-bearer";
                }
                else if (b.time >= 300 && b.time < b.duration)
                {
                    name = BattlePlan.Current.Army.Substring(4) + "_peak"; crowd = true;
                }
            }
            if (name == null || planShots.Contains(name)) return;
            nextShotTry = b.time + .12f;
            if (crowd && Enemy.All.Count(e => e && e.Alive) < BattlePlan.Current.Peak - 5) return;
            if (kind != null && !Enemy.All.Any(e => Risen(e) && e.kind.name == kind)) return;

            var pose = new Pose(cam.transform.position, cam.transform.rotation);
            float fov = cam.fieldOfView;
            bool handedToWriter = false;
            try
            {
                float height = 0f;
                var framed = new List<Enemy>();
                if (kind != null || crowd)
                {
                    Physics.SyncTransforms();
                    var bodies = MeasurePlanBodies();
                    var candidates = bodies.Keys.Where(e => Risen(e) && (crowd || e.kind.name == kind)).ToList();
                    if (candidates.Count == 0) return;
                    var spikes = SpikeBounds();
                    bool ClearView()
                    {
                        framed.Clear(); height = 1f;
                        foreach (var e in candidates)
                        {
                            if (!BodyInShot(cam, e, bodies, spikes, out float h) || !crowd && h < .14f) continue;
                            framed.Add(e);
                            height = Mathf.Min(height, h);
                            if (framed.Count >= (crowd ? CrowdInShot : 1)) return true;
                        }
                        return false;
                    }
                    if (!ClearView())
                    {
                        var anchor = crowd ? candidates.OrderByDescending(e => candidates.Count(other =>
                            (other.Pos - e.Pos).sqrMagnitude < 64f)).First() : candidates[0];
                        Vector3 focus = bodies[anchor].center;
                        Vector3 facing = anchor.transform.forward;
                        // A close three-quarter portrait for a named body, or an elevated view of a real cluster.
                        for (int angle = 0; angle < 8; angle++)
                        {
                            Vector3 back = Quaternion.Euler(0, 30f + 45f * angle, 0) * facing;
                            float size = bodies[anchor].size.y;
                            Vector3 eye = focus + back * (crowd ? 13f : 2.5f * size) + Vector3.up * (crowd ? 10f : size * .85f);
                            if (Physics.CheckSphere(eye, .2f, CameraRig.CameraMask, QueryTriggerInteraction.Ignore)) continue;
                            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
                            cam.fieldOfView = crowd ? 50f : 44f;
                            if (ClearView()) break;
                        }
                        if (framed.Count < (crowd ? CrowdInShot : 1)) return;
                    }
                }
                writingPlanShot = true;
                StartCoroutine(WritePlanShot(cam, pose, fov, name, kind ?? (crowd ? "crowd" : "battle camera"), framed, height, b.time));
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

        void HeardPlanHerald(string kind, Vector3 where)
        {
            if (Battle.I) heard.Add((kind, where, Battle.I.time));
        }

        internal void PlanHerald(Battle b, BattlePlan.Beat beat)
        {
            if (PlanProof) LogPlan($"[Plan] herald b{b.taken + 1} kind={beat.kind} t={b.time:F2} where={beat.where:F1} source={beat.source}");
        }

        internal void PlanEvent(Battle b, BattlePlan.Beat beat, int spawned)
        {
            if (!PlanProof) return;
            string lead = "";
            if (beat.HasHerald)
            {
                int i = heard.FindIndex(h => h.kind == beat.kind && (beat.where - h.where).sqrMagnitude < .01f);
                float seconds = i < 0 ? -1 : b.time - heard[i].time;
                if (i >= 0) heard.RemoveAt(i);
                lead = FormattableString.Invariant($" lead={seconds:F2}");
            }
            if (beat.kind == "captain" && b.taken == 0) shotCaptainFrom = b.time;
            if (beat.kind == "heavy" && spawned > 0) shotHeavyFrom = b.time;
            LogPlan($"[Plan] event b{b.taken + 1} kind={beat.kind} t={b.time:F2}{lead} source={beat.source} count={beat.count} spawned={spawned} shrineActive={b.shrineActive} where={beat.where:F1}");
        }

        internal void PlanSpawn(Battle b, Enemy e)
        {
            if (!PlanProof) return;
            if (b.spawningAmbient && b.time >= 60f)
            {
                ambientFrom60++;
                if (e.kind == b.kHeavy) heavyFrom60++;
            }
            if (e.kind == b.kCaptain)
                maxCaptains = Mathf.Max(maxCaptains, Enemy.All.Count(body => body && body.Alive && body.kind == b.kCaptain));
            if (b.spawnedByKind[e.kind.name] == 1 || e.kind == b.kCaptain || e.kind == b.kWarden || e.kind.name == "Tomb-bearer" || e.kind.name == "Slag Golem")
                LogPlan($"[Plan] spawn b{b.taken + 1} t={b.time:F2} kind={e.kind.name} model={e.model.key}");
        }

        internal void PlanUnpaidCaptain(Battle b, Enemy e)
        {
            if (PlanProof) LogPlan($"[Plan] extra captain t={b.time:F2} xp={e.xpWorth} serial={e.serial}");
        }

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
            if (!PlanProof) return;
            var plan = BattlePlan.Current;
            int Count(EnemyKind k) => b.spawnedByKind.TryGetValue(k.name, out int n) ? n : 0;
            LogPlan($"[Plan] result b{b.taken + 1} won={r.won} peak={Mathf.Max(maxPlanAlive, b.peakAlive)} cap={plan.Peak} levels={r.level - b.entryLevel} captains={Count(b.kCaptain)} hurlers={Count(EnemyKind.CinderHurler)} risks={plan.RiskCount}");
            LogPlan($"[Plan] composition ambientFrom60={ambientFrom60} heavyFrom60={heavyFrom60} maxLiveCaptains={maxCaptains} gifts={b.gifts.Held.Count}");
            Debug.Log("[Plan] kinds " + string.Join(" | ", b.spawnedByKind.OrderBy(k => k.Key).Select(k => k.Key + "=" + k.Value)));
            if (b.arena)
                Debug.Log("[Plan] arena waves " + string.Join(" ", arenaSizes.OrderBy(x => x.Key).Select(x => $"{x.Key}={x.Value}")) +
                    " heavies " + string.Join(" ", arenaHeavies.OrderBy(x => x.Key).Select(x => $"{x.Key}={x.Value}")));
            GameEvents.Herald -= HeardPlanHerald;
            if (TakePlanShots)
            {
                RenderPipelineManager.beginContextRendering -= FramePlanShot;
                if (posedMesh) Destroy(posedMesh);
                var missing = RequiredPlanShots(b).Where(name => !planShots.Contains(name)).ToArray();
                if (missing.Length > 0)
                {
                    Debug.LogError("[Plan] missing required shots " + string.Join(", ", missing));
                    Application.Quit(1);
                }
            }
        }

        internal void PlanIron(int earned, int before, int after)
        {
            if (PlanProof) LogPlan($"[Plan] iron base={earned} bonus={after - before} total={earned + after - before} risks={BattlePlan.Current.RiskCount} walletBeforeBonus={before} walletAfter={after}");
        }
    }
}
