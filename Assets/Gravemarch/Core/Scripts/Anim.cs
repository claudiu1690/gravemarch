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
            if (!layers.IsValid() || mask == null) return;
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

#if GM_SANDBOX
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
#endif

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
            var output = AnimationPlayableOutput.Create(graph, "anim", animator);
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
            }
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
        public void Move(float metresPerSecond) { moveSpeed = metresPerSecond; }

        /// Play an action clip from `start` seconds, fading in over `fade`. `hold` keeps the last frame (deaths only).
        public void Play(AnimationClip clip, float fade = 0.1f, float playSpeed = 1f, float start = 0f, bool hold = false)
        {
            if (!clip || !graph.IsValid()) return;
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
        bool Frozen => UnityEngine.Time.unscaledTime < freezeUntil;

        void ApplySpeed()
        {
            float k = Frozen ? 0.04f : 1f;
            if (current != null) { current.p.SetSpeed(speed * k); if (current.up.IsValid()) current.up.SetSpeed(speed * k); }
            if (directional) return;
            for (int i = 0; i < 3; i++) if (locoP[i].IsValid()) locoP[i].SetSpeed(LocoClipSpeed(i) * k);
        }

        float gaitRate = 1f;
        /// Round 21: where the run cycle is (0..1), for the autotest's "in step" check.
        public float GaitPhase { get { var p = locoP[2]; if (!p.IsValid()) return 0f; var c = p.GetAnimationClip(); return c ? (float)(p.GetTime() / c.length % 1.0) : 0f; } }
        float LocoClipSpeed(int i)
        {
            if (i == 0) return idleRate * gaitRate;
            if (!enemyCadence) return Mathf.Clamp(moveSpeed / locoNatural[i], .6f, 1.6f) * gaitRate;
            float scale = oneGait ? Mathf.Lerp(walkRate, runRate, Mathf.InverseLerp(fastPace * .65f, fastPace, moveSpeed))
                : i == 1 ? walkRate : runRate;
            return Mathf.Clamp(moveSpeed / locoNatural[i] * scale * gaitRate, .6f, maxGaitRate);
        }

        void Update()
        {
            if (!graph.IsValid()) return;
            float dt = UnityEngine.Time.deltaTime;
            ApplySpeed();

            if (directional) DirectionalWeights(Frozen ? 0.04f : 1f);
            else {
            // locomotion blend by speed
            float w1 = 0, w2 = 0;
            if (moveSpeed > 0.05f)
            {
                if (oneGait) w1 = Mathf.Clamp01(moveSpeed / Mathf.Min(locoNatural[1], fastPace * .65f));
                else if (moveSpeed <= locoNatural[1]) w1 = moveSpeed / locoNatural[1];
                else { float t = Mathf.InverseLerp(locoNatural[1], locoNatural[2], moveSpeed); w1 = 1 - t; w2 = t; }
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
            // round 15: with split, the actions' share goes to the legs' locomotion and the action plays on the upper body
            split = Mathf.MoveTowards(split, splitTarget, dt * 10f);
            float sp = upLayer >= 0 ? split : 0f, lw = locoW / total, aw = Mathf.Max(0f, 1f - lw);
            root.SetInputWeight(0, lw + aw * sp);
            foreach (var s in slotList)
            {
                root.SetInputWeight(s.input, s.w / total * (1f - sp));
                if (s.upInput >= 0) upAct.SetInputWeight(s.upInput, aw > 1e-4f ? s.w / total / aw : 0f);
            }
            if (upLayer >= 0) layers.SetInputWeight(upLayer, aw * sp);
            if (layers.IsValid()) layers.SetInputWeight(1, upperW * runAmt * (locoW / total));
            if (flickP.IsValid())
            {
                float w = 0f;
                if (flickStart >= 0f)
                {
                    float k = (UnityEngine.Time.time - flickStart) / flickLen;
                    w = k < 0.25f ? k / 0.25f : k > 0.7f ? Mathf.Clamp01((1f - k) / 0.3f) : 1f;
                    if (k >= 1f) { flickStart = -1f; w = 0f; }
                }
                layers.SetInputWeight(flickLayer, w * Mathf.Max(locoW / total, sp));
            }
        }

        /// Manual evaluation for batch renders (no player loop).
        public void EvaluateNow(float dt) { Update(); graph.Evaluate(dt); }
    }
}
