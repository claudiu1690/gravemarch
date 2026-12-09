using System;
using System.Collections.Generic;
using UnityEngine;
#if GM_DEBUG
using System.Globalization;
using System.IO;
using UnityEngine.SceneManagement;
#endif

namespace Gravemarch.Core
{
#if GM_DEBUG
    /// 2026-12-05 owner review, combat lane: proof only, with -autotest and -reviewcombat.
    ///  - archers' foot slide: the planted foot's ground speed while the body moves (0 = no slide), and the seconds a body
    ///    moved while a gesture held its legs (glide). Logged per battle as [FootSlide].
    ///  - captures (the game's own frame, <autotest>/review/): the demon rift at its tell, its reveal and after; a ground
    ///    zone with bodies down in it; archers walking (two frames 0.5 s apart).
    ///  - -oldaura switches the ground paint's body stencil test off (the reviewed look) for a before still.
    [DefaultExecutionOrder(31000)]
    public sealed class AutoPilotReviewCombat : MonoBehaviour
    {
        static readonly CultureInfo CI = CultureInfo.InvariantCulture;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-autotest");
            if (i < 0 || i + 1 >= a.Length || Array.IndexOf(a, "-reviewcombat") < 0) return;
            var go = new GameObject("Review combat (proof)");
            DontDestroyOnLoad(go);
            var p = go.AddComponent<AutoPilotReviewCombat>();
            p.dir = Directory.CreateDirectory(Path.Combine(Path.GetFullPath(a[i + 1]), "review")).FullName;
            p.tag = ReviewFlags.OldRift || ReviewFlags.OldAura || ReviewFlags.OldGait ? "before" : "after";
        }

        string dir, tag;
        Battle battle;
        class Feet { public Transform l, r; public Vector3 pl, pr; public int planted = -1; public Vector3 body; }
        readonly Dictionary<Enemy, Feet> feet = new();
        float moving, slide, bodyDist, glide, nextAura, nextArcher, nextStencil, riftSeen = -99f, trackAt, fastT, fastBody, fastSlide;
        Vector3 trackSpot;
        int riftSets, auraShots, archerShots, riftStage;
        static readonly int StencilComp = Shader.PropertyToID("_BodyStencilComp");

        void Shot(string name)
        {
            string path = Path.Combine(dir, $"{tag}_{name}.png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[ReviewShot] " + path);
        }

        void Update()
        {
            var bt = Battle.I;
            if (bt != battle) { Report(); battle = bt; feet.Clear(); }
            if (ReviewFlags.OldAura && Time.unscaledTime >= nextStencil)
            {
                nextStencil = Time.unscaledTime + 1f;
                foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                    if (m && m.shader && m.shader.name == "Gravemarch/FX/Ground" && m.HasProperty(StencilComp)) m.SetFloat(StencilComp, 8f);
            }
            if (!bt || bt.over || GameState.Flow != FlowState.Battle || !Hero.I || !Horde.I || Time.timeScale <= 0f) return;
            var cam = GM.I ? GM.I.cam : Camera.main;
            if (!cam) return;
            var hp = Hero.I.transform.position;

            // the rift: three frames of ONE mark (locked when first seen; later rifts don't reset it): tell, reveal, cooling
            if (riftStage == 0 && riftSets < 3 && Battle.LastRiftAt > riftSeen && Time.time - Battle.LastRiftAt < .5f &&
                OnScreen(cam, Battle.LastRiftSpot) && Vector3.Distance(cam.transform.position, Battle.LastRiftSpot) < 22f)
            { trackAt = Battle.LastRiftAt; trackSpot = Battle.LastRiftSpot; riftSeen = trackAt; riftStage = 1; }
            if (riftStage > 0)
            {
                float since = Time.time - trackAt;
                if (riftStage == 1 && since >= .75f) { Shot($"rift{riftSets}_a_tell"); riftStage = 2; }
                else if (riftStage == 2 && since >= 1.2f) { Shot($"rift{riftSets}_b_reveal"); riftStage = 3; }
                else if (riftStage == 3 && since >= 2.1f) { Shot($"rift{riftSets}_c_after"); riftStage = 0; riftSets++; }
            }

            // a ground zone with at least two bodies down inside it
            if (auraShots < 4 && Time.time >= nextAura)
                foreach (var z in ZoneFx.Live)
                {
                    if (z.Done) continue;
                    int down = 0;
                    foreach (var e in Enemy.All) if (e && !e.Alive && Flat(e.Pos - z.At) < z.Radius) down++;
                    if (down >= 2 && OnScreen(cam, z.At)) { Shot($"aura_{auraShots++}_down{down}"); nextAura = Time.time + 2.5f; break; }
                }

            // archers walking near the hero: two frames 0.5 s apart
            if (archerShots < 6 && Time.time >= nextArcher)
                foreach (var e in Enemy.All)
                {
                    if (!e || !e.Alive || e.kind.behaviour != "archer" || e.state != Enemy.State.Chase || e.lastMove < 1f) continue;
                    if (Flat(e.Pos - hp) > 13f || !OnScreen(cam, e.Pos + Vector3.up)) continue;
                    Shot($"archer_{archerShots / 2}_a"); archerShots += 2; nextArcher = Time.time + 6f;
                    StartCoroutine(Later(.5f, $"archer_{archerShots / 2 - 1}_b"));
                    break;
                }
        }

        System.Collections.IEnumerator Later(float s, string name) { yield return new WaitForSeconds(s); Shot(name); }

        void LateUpdate()
        {
            if (!Battle.I || Battle.I.over || GameState.Flow != FlowState.Battle || Time.timeScale <= 0f || !Hero.I) return;
            float dt = Time.deltaTime; if (dt <= 0f) return;
            var hp = Hero.I.transform.position;
            foreach (var e in Enemy.All)
            {
                if (!e || !e.Alive || e.kind.behaviour != "archer" || e.anim == null || Flat(e.Pos - hp) > 25f) continue;
                if (!feet.TryGetValue(e, out var f))
                {
                    var an = e.anim.GetComponent<Animator>();
                    if (!an || !an.isHuman) continue;
                    f = new Feet { l = an.GetBoneTransform(HumanBodyBones.LeftFoot), r = an.GetBoneTransform(HumanBodyBones.RightFoot), body = e.Pos };
                    feet[e] = f; f.pl = f.l.position; f.pr = f.r.position; continue;
                }
                Vector3 l = f.l.position, r = f.r.position;
                int planted = l.y < r.y ? 0 : 1;
                float body = Flat(e.Pos - f.body);
                // the slower foot's ground speed: ~0 while one foot is planted (a clean gait), up to the body's speed when gliding
                float slow = Mathf.Min(Flat(l - f.pl), Flat(r - f.pr));
                if (e.state == Enemy.State.Chase && body / dt > .3f && body / dt < 8f)
                {
                    moving += dt; bodyDist += body;
                    slide += slow;
                    if (body / dt >= 2.2f) { fastT += dt; fastBody += body; fastSlide += slow; }
                    if (e.anim.InAction) glide += dt;
                }
                f.planted = planted; f.pl = l; f.pr = r; f.body = e.Pos;
            }
        }

        void OnDestroy() => Report();

        void Report()
        {
            if (moving <= 0f) return;
            Debug.Log(FormattableString.Invariant(
                $"[FootSlide] {tag} {SceneManager.GetActiveScene().name}: archers moved {moving:0.0} s at {bodyDist / moving:0.00} m/s; slower foot slid {slide / moving:0.00} m/s ({slide / Mathf.Max(.001f, bodyDist):P0} of the body's travel); moving inside a gesture {glide:0.0} s; walk pace {moving - fastT:0.0} s at {(bodyDist - fastBody) / Mathf.Max(.001f, moving - fastT):0.00} m/s, foot slid {(slide - fastSlide) / Mathf.Max(.001f, moving - fastT):0.00} m/s; run pace (2.2+ m/s) {fastT:0.0} s at {fastBody / Mathf.Max(.001f, fastT):0.00} m/s, foot slid {fastSlide / Mathf.Max(.001f, fastT):0.00} m/s"));
            moving = slide = bodyDist = glide = fastT = fastBody = fastSlide = 0f;
        }

        static float Flat(Vector3 v) { v.y = 0; return v.magnitude; }
        static bool OnScreen(Camera cam, Vector3 p)
        {
            var v = cam.WorldToViewportPoint(p);
            return v.z > 0 && v.x > .08f && v.x < .92f && v.y > .1f && v.y < .9f;
        }
    }
#endif

    // gait fix 2 (2026-12-09): compare consecutive rendered poses and report ordinary melee as a control.
    [DefaultExecutionOrder(31000)]
    internal sealed class AutoTestEnemyFootSlide : MonoBehaviour
    {
        static AutoTestEnemyFootSlide instance;
        readonly List<Sample> samples = new();
        FootStats troops;
        Battle battle;
        string scene;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-autotest") < 0) return;
            var go = new GameObject("Autotest enemy gait");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<AutoTestEnemyFootSlide>();
        }

        internal static void TrackGait(Enemy enemy)
        {
            var current = Battle.I;
            if (!instance || !current || current.over) return;
            // review R3 (2026-12-09): sample ranged bodies even in the old-gait comparison.
            bool individual = enemy.Ranged || enemy.kind.captain || enemy.kind.elite;
            if (!individual && (enemy.kind.behaviour != "melee" || enemy.kind.boss || enemy.kind.warden)) return;
            instance.SetBattle(current);
            instance.samples.Add(new Sample(enemy, individual));
        }

        void SetBattle(Battle current)
        {
            if (ReferenceEquals(battle, current)) return;
            Report();
            battle = current;
            scene = current ? current.gameObject.scene.name : "";
        }

        void LateUpdate()
        {
            SetBattle(Battle.I);
            if (!battle) return;
            if (battle.over) { Report(); return; }
            if (GameState.Flow != FlowState.Battle || Time.deltaTime <= 0f) return;
            var cam = GM.I ? GM.I.cam : Camera.main;
            for (int i = samples.Count - 1; i >= 0; i--)
            {
                var sample = samples[i];
                if (sample.Live) sample.Tick(Time.deltaTime, cam, ref troops);
                else { sample.Report(scene); samples.RemoveAt(i); }
            }
        }

        void OnDestroy()
        {
            Report();
            if (instance == this) instance = null;
        }

        void Report()
        {
            foreach (var sample in samples) sample.Report(scene);
            samples.Clear();
            if (troops.Seconds > 0f) Debug.Log(FormattableString.Invariant(
                $"[FootSlide] {scene}: ordinary melee; ground={troops.GroundDistance / troops.Seconds:0.00}m/s; {troops.Describe()}"));
            troops = default;
        }

        struct FootStats
        {
            public float Seconds, Distance, Slide, StraightSeconds, StraightDistance, GroundDistance;
            public void Add(float dt, float ground, Vector3 leftStep, Vector3 rightStep, bool straight)
            {
                // World-space XZ, with the same frame interval for feet and motor. The minimum
                // describes drift on the better foot even when neither foot is in stance.
                float slow = Mathf.Min(Planar(leftStep), Planar(rightStep));
                Seconds += dt;
                GroundDistance += ground * dt;
                Distance += slow;
                if (slow > Mathf.Max(.10f, ground * .20f) * dt) Slide += dt;
                if (straight) { StraightSeconds += dt; StraightDistance += slow; }
            }
            public string Describe() => Seconds > 0f ? FormattableString.Invariant(
                $"slide={Slide:0.00}s of {Seconds:0.00}s on-screen moving; slower foot={Distance / Seconds:0.00}m/s; straight={Rate(StraightDistance, StraightSeconds)}") :
                "slide=n/a (no consecutive visible moving poses)";
        }

        static float Planar(Vector3 value) { value.y = 0f; return value.magnitude; }
        static string Rate(float metres, float seconds) => seconds > 0f
            ? FormattableString.Invariant($"{metres / seconds:0.00}m/s over {seconds:0.00}s") : "n/a";

        sealed class Sample
        {
            readonly Enemy enemy;
            readonly int serial;
            readonly bool individual;
            readonly string name, role;
            readonly Transform left, right;
            readonly Animator animator;
            Vector3 body, forward, leftPrevious, rightPrevious, rawLeftPrevious, rawRightPrevious;
            Vector3 localLeftPrevious, localRightPrevious;
            int previousFrame = -2, previousSupport = -1;
            bool feetVisible, previousStraight;
            float moving, travelled, external, contactTime, rawContactDistance, contactDistance, unsupported, culled, gestureTravel;
            FootStats feet;
            Gait walk, run;

            public bool Live => enemy && enemy.Alive && enemy.serial == serial && enemy.gameObject.activeInHierarchy;

            struct Gait
            {
                public float seconds, distance, rateSeconds, natural;
                public bool measured;
            }

            public Sample(Enemy enemy, bool individual)
            {
                this.enemy = enemy;
                this.individual = individual;
                serial = enemy.serial;
                name = enemy.Ranged ? $"{enemy.kind.name} ({enemy.model?.key ?? "fallback"})" : enemy.kind.name;
                role = enemy.kind.behaviour switch
                {
                    "archer" => "ranged",
                    "necro" => "caster",
                    _ => enemy.kind.captain && enemy.kind.elite ? "captain+elite" : enemy.kind.captain ? "captain" : "elite"
                };
                animator = enemy.anim ? enemy.anim.GetComponent<Animator>() : null;
                if (animator && animator.isHuman && animator.avatar && animator.avatar.isValid)
                {
                    left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                    right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                }
            }

            public void Tick(float dt, Camera cam, ref FootStats troops)
            {
                var position = enemy.Pos;
                var heading = enemy.transform.forward;
                Vector3 displacement = position - body;
                displacement.y = 0f;
                float distance = Planar(displacement);
                bool consecutive = previousFrame == Time.frameCount - 1;
                bool straight = consecutive && Vector3.Dot(displacement.normalized, heading) >= .95f &&
                    Vector3.Angle(heading, forward) <= 45f * dt;
                bool steadyStraight = straight && previousStraight;
                previousFrame = Time.frameCount;
                previousStraight = straight;
                body = position;
                forward = heading;

                var anim = enemy.anim;
                float groundSpeed = distance / dt;
                bool chasing = consecutive && enemy.state == Enemy.State.Chase && groundSpeed > .10f;
                int driven = anim ? anim.DrivenGait : 0;
                if (chasing)
                {
                    moving += dt;
                    travelled += distance;
                    if (enemy.Ranged && anim && (anim.InAction || enemy.afterShot != null) && driven == 0)
                        gestureTravel += dt;
                    if (driven > 0)
                    {
                        ref Gait gait = ref (driven == 2 ? ref run : ref walk);
                        gait.seconds += dt;
                        gait.distance += distance;
                        gait.rateSeconds += anim.DrivenPlayback * dt;
                        gait.natural = anim.GroundedNatural(driven);
                        gait.measured = anim.HasMeasuredGait(driven);
                    }
                }

                Vector3 viewport = cam ? cam.WorldToViewportPoint(position + Vector3.up) : Vector3.zero;
                bool visible = !enemy.hidden && animator && animator.isActiveAndEnabled && left && right &&
                    viewport.z > 0 && viewport.x is >= 0 and <= 1 && viewport.y is >= 0 and <= 1;
                bool hadFeet = feetVisible;
                feetVisible = visible;
                if (!visible) { previousSupport = -1; return; }

                var l = left.position;
                var r = right.position;
                var bodyTransform = enemy.transform;
                var localL = bodyTransform.InverseTransformPoint(l);
                var localR = bodyTransform.InverseTransformPoint(r);
                bool posed = anim && anim.FootPoseFrame == Time.frameCount;
                int foot = posed ? anim.SupportFoot : -1;
                if (hadFeet && chasing)
                {
                    // Track moves outside the gait tick (such as a skill pull) separately. CullUpdateTransforms
                    // can carry a frozen local pose across the edge of frame on the ordinary-troop control.
                    bool outsideGait = anim && enemy.UsesGroundedGait && Mathf.Abs(groundSpeed - anim.DrivenGroundSpeed) >
                        Mathf.Max(.35f, .15f * groundSpeed);
                    bool stale = animator.cullingMode == AnimatorCullingMode.CullUpdateTransforms &&
                        (localL - localLeftPrevious).sqrMagnitude + (localR - localRightPrevious).sqrMagnitude < 1e-8f &&
                        !BodyRendered();
                    if (outsideGait) external += dt;
                    else if (stale) culled += dt;
                    else
                    {
                        if (individual) feet.Add(dt, groundSpeed, l - leftPrevious, r - rightPrevious, steadyStraight);
                        else troops.Add(dt, groundSpeed, l - leftPrevious, r - rightPrevious,
                            steadyStraight && anim && anim.CanStride);
                        if (posed && foot >= 0 && foot == previousSupport)
                        {
                            contactTime += dt;
                            rawContactDistance += foot == 0 ? Planar(anim.RawLeftFoot - rawLeftPrevious) :
                                Planar(anim.RawRightFoot - rawRightPrevious);
                            contactDistance += foot == 0 ? Planar(l - leftPrevious) : Planar(r - rightPrevious);
                        }
                        else if (individual) unsupported += dt;
                    }
                }
                if (posed) { rawLeftPrevious = anim.RawLeftFoot; rawRightPrevious = anim.RawRightFoot; }
                previousSupport = foot;
                leftPrevious = l;
                rightPrevious = r;
                localLeftPrevious = localL;
                localRightPrevious = localR;
            }

            bool BodyRendered()
            {
                foreach (var renderer in enemy.rends)
                    if (renderer && renderer.isVisible) return true;
                return false;
            }

            public void Report(string scene)
            {
                if (!individual) return;
                Debug.Log(FormattableString.Invariant(
                    $"[FootSlide] {scene}: {role} {name} #{serial}; moving={moving:0.00}s ground={travelled / Mathf.Max(.001f, moving):0.00}m/s; {Describe("walk", walk)}; {Describe("run", run)}; {feet.Describe()}; stance raw={Rate(rawContactDistance, contactTime)} final={Rate(contactDistance, contactTime)}; other visible={unsupported:0.00}s; external={external:0.00}s; stale={culled:0.00}s; moving in gesture={gestureTravel:0.00}s"));
            }

            static string Describe(string gait, Gait sample)
            {
                if (sample.seconds <= 0f) return $"{gait}=n/a";
                float rate = sample.rateSeconds / sample.seconds;
                return FormattableString.Invariant(
                    $"{gait} ground={sample.distance / sample.seconds:0.00}m/s at {rate:0.00}x ({(sample.measured ? "avatar" : "source fallback")} {sample.natural:0.00}m/s at 1x)");
            }
        }
    }
}
