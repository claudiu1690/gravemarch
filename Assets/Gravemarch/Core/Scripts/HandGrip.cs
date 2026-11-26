using UnityEngine;

namespace Gravemarch.Core
{
    /// Closes the hero's right hand round the sword grip (owner 2026-11-17: "his hands are not closed"). The Sidekick
    /// avatar's finger muscles do not move the fingers (setting them through HumanPoseHandler changes nothing, measured
    /// in core_preview/grip_hands.txt), so the finger joints are turned directly after the animator, every frame, from
    /// the pose they had when the body was built: each joint bends about the knuckle line toward the palm.
    [DefaultExecutionOrder(1000)]
    public class HandGrip : MonoBehaviour
    {
        public float right = 1f, left = 0.35f;     // 1 = full fist
        static readonly float[] Bend = { 72f, 88f, 60f };   // proximal, intermediate, distal (degrees at full fist)
        static readonly HumanBodyBones[,] R =
        {
            { HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal },
            { HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal },
            { HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal },
            { HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal },
        };
        static readonly HumanBodyBones[,] L =
        {
            { HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal },
            { HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal },
            { HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal },
            { HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal },
        };

        struct Joint { public Transform t; public Quaternion rest; public Vector3 axis; public float bend; }
        Joint[] rj, lj;
        bool ready;

        void Start() { Setup(); }

        /// Records each finger joint's rest rotation and its bend axis (local), with the sign that curls toward the palm.
        public void Setup()
        {
            var a = GetComponent<Animator>();
            if (!a || !a.isHuman) return;
            rj = Hand(a, R, true); lj = Hand(a, L, false);
            ready = rj != null || lj != null;
        }

        static Joint[] Hand(Animator a, HumanBodyBones[,] map, bool rightHand)
        {
            var hand = a.GetBoneTransform(rightHand ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            var idx = a.GetBoneTransform(map[0, 0]); var lit = a.GetBoneTransform(map[3, 0]); var mid = a.GetBoneTransform(map[1, 0]);
            if (!hand || !idx || !lit || !mid) return null;
            Vector3 k = (idx.position - lit.position).normalized;           // knuckle line, little -> index
            Vector3 f = (mid.position - hand.position).normalized;          // fingers
            Vector3 palm = rightHand ? Vector3.Cross(f, k) : Vector3.Cross(k, f);
            var list = new System.Collections.Generic.List<Joint>();
            for (int fi = 0; fi < 4; fi++)
                for (int j = 0; j < 3; j++)
                {
                    var t = a.GetBoneTransform(map[fi, j]); if (!t) continue;
                    Transform child = t.childCount > 0 ? t.GetChild(0) : null;
                    Vector3 axisW = k;
                    // which way round curls toward the palm: test on the joint's child (or a point along the finger)
                    Vector3 tip = child ? child.position : t.position + f * 0.03f;
                    Vector3 rel = tip - t.position;
                    Vector3 plus = Quaternion.AngleAxis(30f, axisW) * rel;
                    float sign = Vector3.Dot(plus - rel, palm) >= 0 ? 1f : -1f;
                    list.Add(new Joint { t = t, rest = t.localRotation, axis = t.InverseTransformDirection(axisW * sign), bend = Bend[j] });
                }
            return list.ToArray();
        }

        void LateUpdate()
        {
            if (!ready) return;
            Pose(rj, right); Pose(lj, left);
        }

        /// Applies the curl (also used by the batch renders, which have no player loop).
        public void ApplyNow() { if (!ready) Setup(); if (ready) { Pose(rj, right); Pose(lj, left); } }

        static void Pose(Joint[] js, float amount)
        {
            if (js == null) return;
            foreach (var j in js) if (j.t) j.t.localRotation = j.rest * Quaternion.AngleAxis(j.bend * amount, j.axis);
        }
    }
}
