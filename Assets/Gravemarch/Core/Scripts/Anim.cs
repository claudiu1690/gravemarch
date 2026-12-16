using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Gravemarch.Core
{
    /// Playables animation for Core characters: a locomotion blend (idle / walk / run by speed) plus one-shot
    /// action clips, crossfaded. One-shots never hold a frozen pose: when an action clip ends it fades back to
    /// locomotion on its own unless `hold` was asked for (deaths). Per-character hit-stop slows the graph briefly.
    [RequireComponent(typeof(Animator))]
    public class Anim : MonoBehaviour
    {
        class Slot { public AnimationClipPlayable p; public AnimationClip clip; public float w; public int input; public AnimationClipPlayable up; public int upInput = -1; }

        Animator animator;
        PlayableGraph graph;
        AnimationMixerPlayable root, loco;
        AnimationClipPlayable[] locoP = new AnimationClipPlayable[3];
        readonly float[] locoNatural = new float[3];
        readonly Dictionary<AnimationClip, Slot> slots = new();
        readonly List<Slot> slotList = new();
        float locoW = 1f;
        Slot current;           // null = locomotion
        float fadeRate = 10f;
        float speed = 1f, freezeUntil;
        bool hold;
        float moveSpeed;
        public bool Ready => graph.IsValid();
        // directional locomotion (hero, round 5): loco inputs = idle, walk forward, run F FR R BR B BL L FL
        bool directional; AnimationClipPlayable[] dirP; float[] dirNatural; Vector3 moveLocal = Vector3.forward;
        // round 6: an upper-body layer (arms and chest from the 1H combat idle) laid over the run, so the sword is
        // carried in a low guard instead of pumping like a jogger's arm. Weight = upperW x how much the hero runs.
        AnimationPlayableOutput output; AnimationLayerMixerPlayable layers; AnimationClipPlayable upperP; float upperW, runAmt;
        // round 11: a one-shot off-hand flick on the left arm, over everything (casts never stop the legs)
        AnimationClipPlayable flickP; float flickStart = -1f, flickLen;
        // round 15 (owner: "if i try to move while attacking i'm blocked"): actions can play on the upper body only, over
        // the locomotion, so the legs keep running while the sword swings. split 0 = full-body action, 1 = upper body only.
        AnimationMixerPlayable upAct; int upLayer = -1, flickLayer = 2; float split, splitTarget; AvatarMask upMask;

        /// The upper-body action layer (spine, chest, head, both arms). Put under the off-hand flick layer.
        public void SetActionUpperLayer(AvatarMask mask)
        {
            if (!graph.IsValid() || mask == null) return;
            if (!layers.IsValid())
            {
                layers = AnimationLayerMixerPlayable.Create(graph, 1);
                graph.Connect(root, 0, layers, 0);
                layers.SetInputWeight(0, 1);
                output.SetSourcePlayable(layers);
            }
            upMask = mask;
            upAct = AnimationMixerPlayable.Create(graph, 0);
            int n = layers.GetInputCount();
            if (flickP.IsValid() && n >= 3)
            {
                // move the flick up one layer so the swing never hides the off-hand cast
                var fm = flickMask;
                graph.Disconnect(layers, 2);
                layers.SetInputCount(4);
                graph.Connect(upAct, 0, layers, 2); upLayer = 2;
                graph.Connect(flickP, 0, layers, 3); flickLayer = 3;
                layers.SetLayerMaskFromAvatarMask(2, mask);
                if (fm != null) layers.SetLayerMaskFromAvatarMask(3, fm);
                layers.SetInputWeight(2, 0); layers.SetInputWeight(3, 0);
            }
            else
            {
                layers.SetInputCount(n + 1);
                graph.Connect(upAct, 0, layers, n); upLayer = n;
                layers.SetLayerMaskFromAvatarMask((uint)n, mask);
                layers.SetInputWeight(n, 0);
            }
            foreach (var s in slotList) AddUp(s);
        }

        void AddUp(Slot s)
        {
            if (!upAct.IsValid() || s.upInput >= 0) return;
            int i = upAct.GetInputCount();
            upAct.SetInputCount(i + 1);
            s.up = AnimationClipPlayable.Create(graph, s.clip);
            s.up.SetApplyFootIK(false);
            graph.Connect(s.up, 0, upAct, i);
            upAct.SetInputWeight(i, 0);
            s.upInput = i;
        }

        /// 1 while the hero moves during an action (legs on locomotion, action on the upper body), 0 standing.
        public void SetSplit(float target, bool now = false) { splitTarget = Mathf.Clamp01(target); if (now) split = splitTarget; }
        public float Split => split;
        AvatarMask flickMask;

        AnimationClipPlayable knightPose;
        int knightPoseLayer = -1;

        internal void SetKnightPose(AnimationClip clip, float seconds, float weight, bool evaluate = false)
        {
            if (!clip || !layers.IsValid() || !upMask) return;
            if (knightPoseLayer < 0)
            {
                knightPoseLayer = layers.GetInputCount();
                layers.SetInputCount(knightPoseLayer + 1);
                layers.SetLayerMaskFromAvatarMask((uint)knightPoseLayer, upMask);
            }
            if (knightPose.IsValid() && knightPose.GetAnimationClip() != clip)
            {
                graph.Disconnect(layers, knightPoseLayer);
                knightPose.Destroy();
            }
            if (!knightPose.IsValid())
            {
                knightPose = AnimationClipPlayable.Create(graph, clip);
                knightPose.SetApplyFootIK(false);
                knightPose.SetSpeed(0);
                graph.Connect(knightPose, 0, layers, knightPoseLayer);
            }
            knightPose.SetTime(seconds);
            knightPose.SetTime(seconds);
            layers.SetInputWeight(knightPoseLayer, weight);
            if (evaluate) graph.Evaluate(0);
        }

        internal void ClearKnightPose(bool evaluate = false)
        {
            if (!knightPose.IsValid() || layers.GetInputWeight(knightPoseLayer) <= 0f) return;
            layers.SetInputWeight(knightPoseLayer, 0f);
            if (evaluate) graph.Evaluate(0);
        }

        public void SetFlickLayer(AnimationClip clip, AvatarMask mask)
        {
            if (!layers.IsValid() || !clip || mask == null) return;
            layers.SetInputCount(3);
            flickP = AnimationClipPlayable.Create(graph, clip);
            flickP.SetApplyFootIK(false);
            graph.Connect(flickP, 0, layers, 2);
            layers.SetInputWeight(2, 0);
            layers.SetLayerMaskFromAvatarMask(2, mask);
            flickMask = mask; flickLayer = 2;
        }

        public void Flick(float from, float to, float speed)
        {
            if (!flickP.IsValid()) return;
            flickP.SetTime(from); flickP.SetTime(from); flickP.SetSpeed(speed);
            flickStart = UnityEngine.Time.time; flickLen = Mathf.Max(0.05f, (to - from) / speed);
        }

        public string CurrentName => current != null ? current.clip.name : "loco";
        public AnimationClip Current => current?.clip;
        public float Time => current != null ? (float)current.p.GetTime() : 0f;
        public float Length => current != null ? current.clip.length : 0f;
        public bool InAction => current != null;

        internal (string clip, float normalized) StoreAnimation()
        {
            if (knightPose.IsValid() && layers.GetInputWeight(knightPoseLayer) >= .5f) return Describe(knightPose);
            Slot action = current;
            foreach (var slot in slotList)
                if (action == null || slot.w > action.w) action = slot;
            if (action != null && action.w > locoW) return Describe(action.p);

            var gaits = directional ? dirP : locoP;
            int gait = 0;
            for (int i = 1; i < gaits.Length; i++)
                if (loco.GetInputWeight(i) > loco.GetInputWeight(gait)) gait = i;
            return Describe(gaits[gait]);

            static (string clip, float normalized) Describe(AnimationClipPlayable playable)
            {
                var clip = playable.GetAnimationClip();
                float phase = (float)playable.GetTime() / Mathf.Max(.001f, clip.length);
                return (clip.name, clip.isLooping ? Mathf.Repeat(phase, 1f) : Mathf.Clamp01(phase));
            }
        }

        internal void SetStorePose(AnimationClip clip, float seconds)
        {
            ClearKnightPose();
            Move(0f);
            if (clip) Play(clip, 0f, 0f, seconds);
            SetSplit(0f, now: true);
            locoW = clip ? 0f : 1f;
            foreach (var slot in slotList) slot.w = clip && slot == current ? 1f : 0f;
            EvaluateNow(0f);
        }
        internal bool PlayingOrBlendingOut(AnimationClip clip) =>
            clip && slots.TryGetValue(clip, out var slot) && (slot == current || slot.w > 0f);
        /// Round 24 (motion log): the current action's blend weight, the loco weight and the upper-body split.
        public float ActionW => current != null ? current.w : 0f;
        public float LocoW => locoW;
        public float SplitNow => split;
        public bool Done => current == null || (!current.clip.isLooping && current.p.GetTime() >= current.clip.length - 0.0005f);

        /// idle, walk, run clips and the speeds (m/s) at which walk and run play at 1x.
        public void Init(AnimationClip idle, AnimationClip walk, AnimationClip run, float walkSpeed, float runSpeed, IEnumerable<AnimationClip> actions)
        {
            animator = GetComponent<Animator>();
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            if (graph.IsValid()) graph.Destroy();
            graph = PlayableGraph.Create(name + "_anim");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            root = AnimationMixerPlayable.Create(graph, 1);
            loco = AnimationMixerPlayable.Create(graph, 3);
            var lc = new[] { idle, walk ? walk : idle, run ? run : (walk ? walk : idle) };
            locoNatural[0] = 1; locoNatural[1] = Mathf.Max(0.3f, walkSpeed); locoNatural[2] = Mathf.Max(0.5f, runSpeed);
            for (int i = 0; i < 3; i++)
            {
                locoP[i] = AnimationClipPlayable.Create(graph, lc[i]);
                locoP[i].SetApplyFootIK(false);
                graph.Connect(locoP[i], 0, loco, i);
                loco.SetInputWeight(i, i == 0 ? 1 : 0);
            }
            graph.Connect(loco, 0, root, 0);
            root.SetInputWeight(0, 1);
            // round 21 (owner: the enemies "running now. much better"): bodies built or spawned together walked in step.
            // Each body starts its gait at its own phase and keeps a cadence of its own (+-6%)
            float phase = Random.value;
            for (int i = 0; i < 3; i++) if (lc[i]) locoP[i].SetTime(phase * lc[i].length);
            gaitRate = Random.Range(0.94f, 1.06f);
            if (actions != null) foreach (var c in actions) if (c) GetSlot(c);
            output = AnimationPlayableOutput.Create(graph, "anim", animator);
            output.SetSourcePlayable(root);
            graph.Play();
        }

        float idleRate = 1f, walkRate = 1f, runRate = 1f;
        bool enemyCadence, oneGait;
        float fastPace, maxGaitRate = 1.6f;
        internal void EnemyRates(R36AnimSet set, float pace)
        {
            idleRate = set.idleRate; walkRate = set.walkRate; runRate = set.runRate;
            enemyCadence = !set.legacy; oneGait = enemyCadence && set.walk == set.run;
            fastPace = Mathf.Max(.1f, pace); maxGaitRate = set.id == "regent" ? 1.3f : 1.6f;
        }

        // Only a pooled body changing kinds takes this path. Keep its graph/output and replace
        // its inputs, so an old death, banner idle or shout cannot leak into the new life.
        internal void ChangeEnemySet(R36AnimSet set)
        {
            current = null; locoW = 1; moveSpeed = 0; freezeUntil = 0;
            for (int i = 0; i < slotList.Count; i++)
            {
                var slot = slotList[i];
                graph.Disconnect(root, slot.input); slot.p.Destroy();
                if (slot.upInput >= 0)
                {
                    graph.Disconnect(upAct, slot.upInput);
                    slot.up.Destroy();
                }
            }
            if (upAct.IsValid()) upAct.SetInputCount(0);
            slots.Clear(); slotList.Clear(); root.SetInputCount(1); root.SetInputWeight(0, 1);
            for (int i = 0; i < 3; i++)
            {
                var clip = Library.AnimClip(i == 0 ? set.idle : i == 1 ? set.walk : set.run);
                if (locoP[i].GetAnimationClip() != clip)
                {
                    graph.Disconnect(loco, i); locoP[i].Destroy();
                    locoP[i] = AnimationClipPlayable.Create(graph, clip); locoP[i].SetApplyFootIK(false);
                    graph.Connect(locoP[i], 0, loco, i);
                }
                loco.SetInputWeight(i, i == 0 ? 1 : 0);
            }
            locoNatural[1] = set.walkNatural; locoNatural[2] = set.runNatural;
            foreach (var clip in set.actions) GetSlot(clip);
        }

        internal float GaitPlaybackRate(int gait) => LocoClipSpeed(gait);

        // A manual, exact pose for player stills. Keep the production graph and retargeting path.
        public AnimationClip SampleEnemyPose(int gait, AnimationClip clip, float seconds)
        {
            enabled = false; graph.SetTimeUpdateMode(DirectorUpdateMode.Manual); graph.Play();
            for (int i = 0; i < root.GetInputCount(); i++) root.SetInputWeight(i, 0);
            AnimationClipPlayable p;
            if (gait >= 0)
            {
                root.SetInputWeight(0, 1);
                for (int i = 0; i < 3; i++) loco.SetInputWeight(i, i == gait ? 1 : 0);
                p = locoP[gait];
            }
            else { var slot = GetSlot(clip); root.SetInputWeight(slot.input, 1); p = slot.p; }
            p.SetTime(seconds); p.SetTime(seconds); p.SetDone(false); graph.Evaluate(0);
            return p.GetAnimationClip();
        }

        /// Locomotion that follows the move direction relative to the body (strafe and back-pedal when the hero
        /// faces its aim). run8 order: F, FR, R, BR, B, BL, L, FL; speeds are the clips' root-motion speeds.
        public void InitDirectional(AnimationClip idle, AnimationClip walk, float walkSpeed, AnimationClip[] run8, float[] runSpeeds, IEnumerable<AnimationClip> actions)
        {
            animator = GetComponent<Animator>();
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            if (graph.IsValid()) graph.Destroy();
            graph = PlayableGraph.Create(name + "_anim");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            root = AnimationMixerPlayable.Create(graph, 1);
            loco = AnimationMixerPlayable.Create(graph, 10);
            directional = true;
            dirP = new AnimationClipPlayable[10]; dirNatural = new float[10];
            var clips = new AnimationClip[10];
            clips[0] = idle; clips[1] = walk ? walk : idle; dirNatural[1] = Mathf.Max(0.3f, walkSpeed);
            for (int i = 0; i < 8; i++) { clips[2 + i] = run8 != null && i < run8.Length && run8[i] ? run8[i] : clips[1]; dirNatural[2 + i] = runSpeeds != null && i < runSpeeds.Length ? Mathf.Max(0.5f, runSpeeds[i]) : 3.6f; }
            for (int i = 0; i < 10; i++)
            {
                dirP[i] = AnimationClipPlayable.Create(graph, clips[i]);
                dirP[i].SetApplyFootIK(true);
                graph.Connect(dirP[i], 0, loco, i);
                loco.SetInputWeight(i, i == 0 ? 1 : 0);
            }
            locoNatural[0] = 1; locoNatural[1] = dirNatural[1]; locoNatural[2] = dirNatural[2];
            graph.Connect(loco, 0, root, 0);
            root.SetInputWeight(0, 1);
            if (actions != null) foreach (var c in actions) if (c) GetSlot(c);
            output = AnimationPlayableOutput.Create(graph, "anim", animator);
            output.SetSourcePlayable(root);
            graph.Play();
        }

        /// Lays `clip` over everything on the body parts in `mask`, at `weight` while running (round 6 run variants).
        /// Hero select (the Muster Hall): the upper-body idle also plays while the hero stands, not only on the run.
        internal bool UpperWhenStanding;

        public void SetUpperLayer(AnimationClip clip, AvatarMask mask, float weight)
        {
            if (!graph.IsValid() || !clip || mask == null) return;
            layers = AnimationLayerMixerPlayable.Create(graph, 2);
            graph.Connect(root, 0, layers, 0);
            upperP = AnimationClipPlayable.Create(graph, clip);
            upperP.SetApplyFootIK(false);
            graph.Connect(upperP, 0, layers, 1);
            layers.SetInputWeight(0, 1); layers.SetInputWeight(1, 0);
            layers.SetLayerMaskFromAvatarMask(1, mask);
            output.SetSourcePlayable(layers);
            upperW = weight;
        }

        /// Round 20 (weapon types): the stance. Swaps the standing idle (directional input 0) and the clip laid over the
        /// run's upper body; the greatsword stands and runs in Kevin's two-hand guard.
        public void SetStance(AnimationClip idle, AnimationClip upper)
        {
            if (!graph.IsValid()) return;
            // round 21 (UI, the Armoury hero): the simple graph (one idle, no run) swaps its idle too
            if (!directional && idle && locoP[0].IsValid() && locoP[0].GetAnimationClip() != idle)
            {
                float w = loco.GetInputWeight(0);
                graph.Disconnect(loco, 0); locoP[0].Destroy();
                locoP[0] = AnimationClipPlayable.Create(graph, idle); locoP[0].SetApplyFootIK(false);
                graph.Connect(locoP[0], 0, loco, 0); loco.SetInputWeight(0, w);
            }
            if (directional && idle && dirP != null && dirP[0].IsValid() && dirP[0].GetAnimationClip() != idle)
            {
                float w = loco.GetInputWeight(0); double t = dirP[0].GetTime();
                graph.Disconnect(loco, 0); dirP[0].Destroy();
                dirP[0] = AnimationClipPlayable.Create(graph, idle); dirP[0].SetApplyFootIK(true); dirP[0].SetTime(t % Mathf.Max(0.01f, idle.length));
                graph.Connect(dirP[0], 0, loco, 0); loco.SetInputWeight(0, w);
            }
            if (upper && layers.IsValid() && upperP.IsValid() && upperP.GetAnimationClip() != upper)
            {
                graph.Disconnect(layers, 1); upperP.Destroy();
                upperP = AnimationClipPlayable.Create(graph, upper); upperP.SetApplyFootIK(false);
                graph.Connect(upperP, 0, layers, 1);
            }
        }

        /// Move direction in the body's local space (x right, z forward), for directional locomotion.
        public void MoveDir(Vector3 local) { local.y = 0; if (local.sqrMagnitude > 1e-4f) moveLocal = local.normalized; }

        void DirectionalWeights(float k)
        {
            float s = moveSpeed;
            float mv = Mathf.Clamp01(s / 0.9f);
            float ang = Mathf.Atan2(moveLocal.x, moveLocal.z) * Mathf.Rad2Deg; if (ang < 0) ang += 360f;
            bool forwardish = ang < 30f || ang > 330f;
            float walkPart = forwardish ? 1f - Mathf.InverseLerp(dirNatural[1] * 0.8f, dirNatural[1] * 1.4f, s) : 0f;
            float runPart = 1f - walkPart;
            int d0 = Mathf.FloorToInt(ang / 45f) % 8; int d1 = (d0 + 1) % 8; float f = ang / 45f - Mathf.Floor(ang / 45f);
            for (int i = 0; i < 10; i++) loco.SetInputWeight(i, 0);
            loco.SetInputWeight(0, 1f - mv);
            loco.SetInputWeight(1, mv * walkPart);
            loco.SetInputWeight(2 + d0, mv * runPart * (1f - f));
            loco.SetInputWeight(2 + d1, loco.GetInputWeight(2 + d1) + mv * runPart * f);
            runAmt = mv * runPart;
            dirP[0].SetSpeed(k);
            for (int i = 1; i < 10; i++) dirP[i].SetSpeed(Mathf.Clamp(s / dirNatural[i], 0.6f, 1.5f) * k);
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }
        void OnDisable() { if (graph.IsValid()) graph.Stop(); }
        void OnEnable() { if (graph.IsValid()) graph.Play(); }

        Slot GetSlot(AnimationClip c)
        {
            if (slots.TryGetValue(c, out var s)) return s;
            int idx = root.GetInputCount();
            root.SetInputCount(idx + 1);
            var p = AnimationClipPlayable.Create(graph, c);
            p.SetApplyFootIK(false);
            graph.Connect(p, 0, root, idx);
            root.SetInputWeight(idx, 0);
            s = new Slot { p = p, clip = c, input = idx };
            slots[c] = s; slotList.Add(s);
            AddUp(s);
            return s;
        }

        /// Ground speed in m/s for the locomotion blend.
        public void Move(float metresPerSecond)
        {
            moveSpeed = metresPerSecond;
            if (matchGroundSpeed && metresPerSecond <= 0f) SetGroundedWeights(0);
        }

        /// Play an action clip from `start` seconds, fading in over `fade`. `hold` keeps the last frame (deaths only).
        public void Play(AnimationClip clip, float fade = 0.1f, float playSpeed = 1f, float start = 0f, bool hold = false)
        {
            if (!clip || !graph.IsValid()) return;
            if (contactActionOnly) contactUntil = 0f;
            var s = GetSlot(clip);
            s.p.SetTime(start); s.p.SetTime(start);   // twice: clears the previous-time so no events/blends jump
            s.p.SetDone(false);
            if (s.up.IsValid()) { s.up.SetTime(start); s.up.SetTime(start); s.up.SetDone(false); }
            current = s;
            this.hold = hold;
            speed = playSpeed;
            fadeRate = fade <= 0.001f ? 1000f : 1f / fade;
            ApplySpeed();
        }

        // An authored excerpt uses a stopped action playable. The opening clock seeks this slot,
        // so a late frame or a fade back to walk cannot expose frames outside the approved cut.
        internal void SeekAction(float seconds)
        {
            if (current == null) return;
            current.p.SetTime(seconds);
            if (current.up.IsValid()) current.up.SetTime(seconds);
        }

        public void SetSpeed(float s) { speed = s; ApplySpeed(); }
        public float Speed => speed;

        /// Fade back to locomotion now.
        public void Stop(float fade = 0.15f) { current = null; fadeRate = fade <= 0.001f ? 1000f : 1f / fade; }

        /// Per-character hit-stop: the pose slows almost to a stop for `seconds` of real time.
        public void HitStop(float seconds) { freezeUntil = Mathf.Max(freezeUntil, UnityEngine.Time.unscaledTime + seconds); ApplySpeed(); }
        float contactUntil;
        bool contactActionOnly;
        internal bool ContactPoseHeld => !CameraRig.ReduceMotion && UnityEngine.Time.unscaledTime < contactUntil;
        internal void HoldContactPose(float seconds, bool actionOnly)
        {
            contactUntil = UnityEngine.Time.unscaledTime + seconds;
            contactActionOnly = actionOnly;
            ApplySpeed();
        }

        bool Frozen => UnityEngine.Time.unscaledTime < freezeUntil;

        void ApplySpeed()
        {
            float k = ContactPoseHeld && !contactActionOnly ? 0f : Frozen ? 0.04f : 1f;
            if (current != null)
            {
                float actionSpeed = ContactPoseHeld ? 0f : speed * k;
                current.p.SetSpeed(actionSpeed);
                if (current.up.IsValid()) current.up.SetSpeed(actionSpeed);
            }
            if (directional) return;
            for (int i = 0; i < 3; i++)
                if (locoP[i].IsValid() && (!matchGroundSpeed || i == 0)) locoP[i].SetSpeed(LocoClipSpeed(i) * k);
        }

        float gaitRate = 1f;
        /// Round 21: where the run cycle is (0..1), for the autotest's "in step" check.
        public float GaitPhase
        {
            get
            {
                if (matchGroundSpeed) return phase;
                var p = locoP[2];
                if (!p.IsValid()) return 0f;
                var clip = p.GetAnimationClip();
                return clip ? (float)(p.GetTime() / clip.length % 1.0) : 0f;
            }
        }
        /// 2026-12-05 review (archers "gliding... walking slow"): a body's own height against its kind's (the variants'
        /// per-body scale, e.g. the 0.8 kneeling ranger). Its stride shrinks with it, so the clips' ground speeds do too.
        internal float stride = 1f;
        // review R1 (2026-12-09): planted actions and hit-stop must clear before scripted strides resume.
        internal bool CanStride => !InAction && locoW >= 1f && !Frozen;
        bool matchGroundSpeed;
        float Nat(int i) => locoNatural[i] * stride;

        // gait fix 2 (2026-12-09): measure the in-place clip through the live body's avatar.
        // Cache in motor-local units, so differently sized lives of this body share the measurement.
        const int GaitSamples = 32;
        // Wraith gait (2026-12-09): constrain the rate used to advance the measured walk phase.
        const float WraithWalkMinRate = .85f;
        internal const float WraithWalkMaxRate = 1.15f;
        static readonly Dictionary<(string body, AnimationClip clip), FootCycle> footCycles = new();
        static AvatarMask gaitUpperMask;
        readonly FootCycle[] cycles = new FootCycle[3];
        Transform gaitBody;
        FootPlant leftPlant, rightPlant;
        bool gaitHasRun, boundedWalk;
        int groundedGait, gaitFrame = -1, support = -1;
        float distanceScale, phase, groundedPlayback, actionTotal = 1f;
        internal int DrivenGait => gaitFrame == UnityEngine.Time.frameCount ? groundedGait : 0;
        internal float DrivenGroundSpeed { get; private set; }
        internal float DrivenPlayback => groundedPlayback;
        internal int FootPoseFrame { get; private set; } = -1;
        internal int SupportFoot => support;
        internal Vector3 RawLeftFoot { get; private set; }
        internal Vector3 RawRightFoot { get; private set; }

        internal void ConfigureGroundedGait(Transform body, string model, bool useGroundedGait, bool hasRun, bool wraithWalk)
        {
            float initialPhase = GaitPhase;
            bool wasGrounded = matchGroundSpeed;
            matchGroundSpeed = useGroundedGait && Ready;
            boundedWalk = wraithWalk;
            groundedGait = 0;
            gaitFrame = FootPoseFrame = -1;
            support = -1;
            groundedPlayback = 0f;
            if (!matchGroundSpeed)
            {
                if (wasGrounded) animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                return;
            }

            gaitBody = body;
            distanceScale = body.TransformVector(Vector3.forward).magnitude;
            gaitHasRun = hasRun && !boundedWalk && locoP[1].GetAnimationClip() != locoP[2].GetAnimationClip();
            phase = initialPhase; // preserve the per-body phase offset
            moveSpeed = 0f;
            leftPlant = rightPlant = default;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (animator.isHuman && animator.avatar && animator.avatar.isValid)
            {
                leftPlant = new FootPlant(animator, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
                rightPlant = new FootPlant(animator, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
            }
            cycles[1] = MeasureCycle(model, 1);
            cycles[2] = gaitHasRun ? MeasureCycle(model, 2) : cycles[1];
            SetGroundedWeights(0);

            if (upLayer >= 0 || !animator.isHuman) return;
            if (!gaitUpperMask)
            {
                gaitUpperMask = new AvatarMask();
                for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                    gaitUpperMask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
                foreach (var part in new[] { AvatarMaskBodyPart.Body, AvatarMaskBodyPart.Head, AvatarMaskBodyPart.LeftArm,
                    AvatarMaskBodyPart.RightArm, AvatarMaskBodyPart.LeftFingers, AvatarMaskBodyPart.RightFingers })
                    gaitUpperMask.SetHumanoidBodyPartActive(part, true);
            }
            SetActionUpperLayer(gaitUpperMask);
        }

        FootCycle MeasureCycle(string model, int gait)
        {
            var playable = locoP[gait];
            var clip = playable.GetAnimationClip();
            if (!clip || clip.length < .1f || !leftPlant.Valid || !rightPlant.Valid) return null;
            var key = (model, clip);
            if (footCycles.TryGetValue(key, out var cycle)) return cycle;

            var left = new Vector3[GaitSamples];
            var right = new Vector3[GaitSamples];
            var rootWeights = new float[root.GetInputCount()];
            for (int i = 0; i < rootWeights.Length; i++)
            {
                rootWeights[i] = root.GetInputWeight(i);
                root.SetInputWeight(i, i == 0 ? 1f : 0f);
            }
            float upperWeight = upLayer >= 0 ? layers.GetInputWeight(upLayer) : 0f;
            if (upLayer >= 0) layers.SetInputWeight(upLayer, 0f);
            var time = playable.GetTime();
            bool fireEvents = animator.fireEvents;
            animator.fireEvents = false;
            for (int i = 0; i < 3; i++) loco.SetInputWeight(i, i == gait ? 1f : 0f);
            try
            {
                for (int i = 0; i < GaitSamples; i++)
                {
                    SeekGait(playable, i * clip.length / GaitSamples);
                    graph.Evaluate(0);
                    left[i] = gaitBody.InverseTransformPoint(leftPlant.Foot.position);
                    right[i] = gaitBody.InverseTransformPoint(rightPlant.Foot.position);
                }
            }
            finally
            {
                SeekGait(playable, time);
                for (int i = 0; i < 3; i++) loco.SetInputWeight(i, i == 0 ? 1f : 0f);
                for (int i = 0; i < rootWeights.Length; i++) root.SetInputWeight(i, rootWeights[i]);
                if (upLayer >= 0) layers.SetInputWeight(upLayer, upperWeight);
                graph.Evaluate(0);
                animator.fireEvents = fireEvents;
            }
            cycle = new FootCycle(left, right, clip.length);
            // A static or malformed clip needs the existing speed fallback and cannot supply foot contacts.
            if (cycle.Speed < .2f || cycle.Start[0] < 0 || cycle.Start[1] < 0) cycle = null;
            footCycles.Add(key, cycle);
            return cycle;
        }

        internal float GroundedNatural(int gait) => Mathf.Max(.01f,
            cycles[gait] != null ? cycles[gait].Speed * distanceScale : Nat(gait));
        internal bool HasMeasuredGait(int gait) => cycles[gait] != null;

        internal void DriveGroundedGait(float groundSpeed, float turnSpeed, float dt)
        {
            gaitFrame = UnityEngine.Time.frameCount;
            DrivenGroundSpeed = groundSpeed;
            moveSpeed = groundSpeed > .05f ? groundSpeed : turnSpeed;
            if (moveSpeed <= .05f)
            {
                groundedPlayback = 0f;
                SetGroundedWeights(0);
                return;
            }

            // Use one cyclic pose. A speed hysteresis and a support-foot handoff avoid chattering or blending
            // two legs whose stance durations and cycle times differ.
            float changePace = GroundedNatural(1) * (groundedGait == 2 ? 1.10f : 1.25f);
            int wanted = gaitHasRun && moveSpeed > changePace ? 2 : 1;
            int gait = groundedGait != 0 ? groundedGait : wanted;
            var clip = locoP[gait].GetAnimationClip();
            if (!clip || clip.length <= 0f) { SetGroundedWeights(0); return; }
            groundedPlayback = GroundedRate(gait);
            phase = Mathf.Repeat(phase + groundedPlayback * dt / clip.length, 1f);
            int foot = cycles[gait]?.Support(phase, support) ?? -1;
            if (gait != wanted && (cycles[gait] == null || cycles[wanted] == null || foot >= 0 && foot != support))
            {
                gait = wanted;
                if (foot >= 0 && cycles[gait] != null)
                {
                    phase = cycles[gait].Start[foot] / (float)GaitSamples;
                    support = foot;
                }
                groundedPlayback = GroundedRate(gait);
            }
            SetGroundedWeights(gait);
            var playable = locoP[gait];
            // The motor supplies this frame's distance. Seek once; the graph only evaluates the pose.
            playable.SetSpeed(0);
            SeekGait(playable, phase * playable.GetAnimationClip().length);
        }

        float GroundedRate(int gait)
        {
            float rate = moveSpeed / GroundedNatural(gait);
            return boundedWalk ? Mathf.Clamp(rate, WraithWalkMinRate, WraithWalkMaxRate) : rate;
        }

        void SetGroundedWeights(int gait)
        {
            for (int i = 0; i < 3; i++) loco.SetInputWeight(i, i == gait ? 1f : 0f);
            bool splitChanged = (groundedGait == 0) != (gait == 0);
            groundedGait = gait;
            if (splitChanged) ApplyActionWeights(actionTotal);
        }

        static void SeekGait(AnimationClipPlayable playable, double time)
        {
            playable.SetTime(time);
            playable.SetTime(time);
            playable.SetDone(false);
        }

        internal void ResolveGroundedFeet()
        {
            if (!matchGroundSpeed || !isActiveAndEnabled) return;
            if (DrivenGait == 0 || cycles[groundedGait] == null || !leftPlant.Valid || !rightPlant.Valid)
            {
                support = -1;
                leftPlant.Release();
                rightPlant.Release();
                return;
            }
            FootPoseFrame = UnityEngine.Time.frameCount;
            RawLeftFoot = leftPlant.Foot.position;
            RawRightFoot = rightPlant.Foot.position;
            var cycle = cycles[groundedGait];
            support = cycle.Support(phase, support);
            leftPlant.Correct(support == 0 ? cycle.Contact(0, phase) : 0f);
            rightPlant.Correct(support == 1 ? cycle.Contact(1, phase) : 0f);
        }

        sealed class FootCycle
        {
            readonly float[,] contacts = new float[2, GaitSamples];
            public readonly int[] Start = { -1, -1 };
            public readonly float Speed;

            public FootCycle(Vector3[] left, Vector3[] right, float length)
            {
                float travel = 0f;
                int planted = 0;
                Measure(left, 0, ref travel, ref planted);
                Measure(right, 1, ref travel, ref planted);
                Speed = planted > 0 ? travel / planted * GaitSamples / length : 0f;
            }

            void Measure(Vector3[] points, int foot, ref float travel, ref int planted)
            {
                float low = points[0].y, high = low;
                foreach (var p in points) { low = Mathf.Min(low, p.y); high = Mathf.Max(high, p.y); }
                for (int i = 0; i < GaitSamples; i++)
                {
                    var prev = points[(i + GaitSamples - 1) % GaitSamples];
                    var next = points[(i + 1) % GaitSamples];
                    float backward = (prev.z - next.z) * .5f;
                    if (backward <= .002f || points[i].y > low + (high - low) * .42f) continue;
                    contacts[foot, i] = 1f;
                    travel += backward;
                    planted++;
                }
                for (int i = 0; i < GaitSamples; i++)
                    if (contacts[foot, i] > 0f && contacts[foot, (i + GaitSamples - 1) % GaitSamples] == 0f)
                    {
                        Start[foot] = i;
                        break;
                    }
            }

            public float Contact(int foot, float phase)
            {
                float sample = phase * GaitSamples;
                int i = Mathf.FloorToInt(sample) % GaitSamples;
                return Mathf.Lerp(contacts[foot, i], contacts[foot, (i + 1) % GaitSamples], sample - Mathf.Floor(sample));
            }

            public int Support(float phase, int previous)
            {
                float l = Contact(0, phase), r = Contact(1, phase);
                if (previous == 0 && l >= .5f || previous == 1 && r >= .5f) return previous;
                return Mathf.Max(l, r) < .5f ? -1 : l >= r ? 0 : 1;
            }
        }

        struct FootPlant
        {
            readonly Transform thigh, shin;
            public readonly Transform Foot;
            Vector3 anchor;
            bool locked;
            float weight;

            public FootPlant(Animator animator, HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones end)
            {
                thigh = animator.GetBoneTransform(upper);
                shin = animator.GetBoneTransform(lower);
                Foot = animator.GetBoneTransform(end);
                anchor = default;
                locked = false;
                weight = 0f;
            }

            public bool Valid => thigh && shin && Foot;
            public void Release() { locked = false; weight = 0f; }

            public void Correct(float contact)
            {
                if (contact > 0f && !locked) { anchor = Foot.position; locked = true; }
                weight = Mathf.MoveTowards(weight, contact, UnityEngine.Time.deltaTime / .055f);
                if (weight <= 0f) { locked = false; return; }

                // Preserve the clip's vertical foot motion and knee bend. Let the plant release when the
                // correction would stretch the leg after a hard turn, shove or teleport.
                Vector3 hip = thigh.position, knee = shin.position, ankle = Foot.position;
                float upper = Vector3.Distance(hip, knee), lower = Vector3.Distance(knee, ankle);
                float reach = upper + lower;
                Vector3 offset = new Vector3(anchor.x - ankle.x, 0f, anchor.z - ankle.z);
                float correction = 1f - Mathf.InverseLerp(reach * .25f, reach * .48f, offset.magnitude);
                if (correction <= 0f || upper < .01f || lower < .01f) return;
                Vector3 aim = ankle + offset * (weight * correction) - hip;
                if (aim.sqrMagnitude < .0001f) return;
                float distance = Mathf.Clamp(aim.magnitude, Mathf.Abs(upper - lower) + .001f, reach * .999f);
                Vector3 direction = aim.normalized;
                Vector3 bend = Vector3.ProjectOnPlane(knee - hip, direction).normalized;
                if (bend.sqrMagnitude < .5f) return;
                float along = (upper * upper + distance * distance - lower * lower) / (2f * distance);
                Vector3 targetKnee = hip + direction * along + bend * Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
                Quaternion rotation = Foot.rotation;
                thigh.rotation = Quaternion.FromToRotation(knee - hip, targetKnee - hip) * thigh.rotation;
                shin.rotation = Quaternion.FromToRotation(Foot.position - shin.position,
                    hip + direction * distance - shin.position) * shin.rotation;
                Foot.rotation = rotation;
            }
        }

        float LocoClipSpeed(int i)
        {
            if (i == 0) return idleRate * gaitRate;
            if (matchGroundSpeed) return boundedWalk && moveSpeed <= .05f ? 0f : GroundedRate(i);
            if (!enemyCadence) return Mathf.Clamp(moveSpeed / Nat(i), .6f, 1.6f) * gaitRate;
            float scale = oneGait ? Mathf.Lerp(walkRate, runRate, Mathf.InverseLerp(fastPace * .65f, fastPace, moveSpeed))
                : i == 1 ? walkRate : runRate;
            return Mathf.Clamp(moveSpeed / Nat(i) * scale * gaitRate, .6f, maxGaitRate);
        }

        void Update()
        {
            if (!graph.IsValid()) return;
            float dt = UnityEngine.Time.deltaTime;
            ApplySpeed();

            if (directional) DirectionalWeights(ContactPoseHeld && !contactActionOnly ? 0f : Frozen ? 0.04f : 1f);
            else if (!matchGroundSpeed) {
            // locomotion blend by speed
            float w1 = 0, w2 = 0;
            if (moveSpeed > .05f)
            {
                if (oneGait) w1 = Mathf.Clamp01(moveSpeed / Mathf.Min(Nat(1), fastPace * .65f));
                else if (moveSpeed <= Nat(1)) w1 = moveSpeed / Nat(1);
                else { float t = Mathf.InverseLerp(Nat(1), Nat(2), moveSpeed); w1 = 1 - t; w2 = t; }
            }
            float w0 = Mathf.Max(0, 1 - w1 - w2);
            loco.SetInputWeight(0, w0); loco.SetInputWeight(1, w1); loco.SetInputWeight(2, w2);
            }

            // an action that has run out fades back to locomotion (never freezes on its last frame)
            if (current != null && !hold && !current.clip.isLooping && current.p.GetTime() >= current.clip.length)
                current = null;
            if (current != null && hold && current.p.GetTime() >= current.clip.length) current.p.SetTime(current.clip.length - 0.001f);

            float step = dt * fadeRate;
            locoW = Mathf.MoveTowards(locoW, current == null ? 1 : 0, step);
            float total = locoW;
            foreach (var s in slotList) { s.w = Mathf.MoveTowards(s.w, s == current ? 1 : 0, step); total += s.w; }
            if (total <= 0) { locoW = 1; total = 1; }
            actionTotal = total;
            // round 15: with split, the actions' share goes to the legs' locomotion and the action plays on the upper body
            split = Mathf.MoveTowards(split, splitTarget, dt * 10f);
            ApplyActionWeights(total);
            if (upperP.IsValid()) layers.SetInputWeight(1, upperW * (UpperWhenStanding ? 1f : runAmt) * (locoW / total));
            if (flickP.IsValid())
            {
                float w = 0f;
                if (flickStart >= 0f)
                {
                    float k = (UnityEngine.Time.time - flickStart) / flickLen;
                    w = k < 0.25f ? k / 0.25f : k > 0.7f ? Mathf.Clamp01((1f - k) / 0.3f) : 1f;
                    if (k >= 1f) { flickStart = -1f; w = 0f; }
                }
                layers.SetInputWeight(flickLayer, w * Mathf.Max(locoW / total, split));
            }
        }

        void ApplyActionWeights(float total)
        {
            float sp = groundedGait != 0 ? 1f : upLayer >= 0 ? split : 0f;
            float lw = locoW / total, aw = Mathf.Max(0f, 1f - lw);
            root.SetInputWeight(0, lw + aw * sp);
            foreach (var s in slotList)
            {
                root.SetInputWeight(s.input, s.w / total * (1f - sp));
                if (s.upInput >= 0) upAct.SetInputWeight(s.upInput, aw > 1e-4f ? s.w / total / aw : 0f);
            }
            if (upLayer >= 0) layers.SetInputWeight(upLayer, aw * sp);
        }

        /// Manual evaluation for batch renders (no player loop).
        public void EvaluateNow(float dt) { Update(); graph.Evaluate(dt); }
    }
}
