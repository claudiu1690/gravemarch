using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 20 (the greatsword's two-hand seat): lays the left hand on the grip just below the right fist, every frame
    /// after the animator, with an analytic two-bone solve on the left arm (the hero runs on a PlayableGraph, so there
    /// is no Animator IK pass). The elbow keeps the side the animation bent it to; the hand keeps its animated turn.
    [DefaultExecutionOrder(990)]
    public class TwoHandGrip : MonoBehaviour
    {
        Transform weapon, right, left, upper, lower;
        public float weight;           // eased to 1 while a two-hand weapon is held
        float want;
        public float gap = 0.16f;      // metres between the two fists along the grip
        public static float LastError; // metres from the left hand to its target after the solve (autotest)

        /// Round 30: let go with the left hand for a while (the Pale Regent's casts) and take the grip again.
        public void Hold(bool on) { want = on && weapon ? 1f : 0f; }
        public void Set(Transform w, Transform rightHand, Transform leftHand, Animator a)
        {
            weapon = w; right = rightHand; left = leftHand;
            if (a && a.isHuman) { upper = a.GetBoneTransform(HumanBodyBones.LeftUpperArm); lower = a.GetBoneTransform(HumanBodyBones.LeftLowerArm); }
            want = w ? 1f : 0f;
            if (!w) weight = 0f;
        }

        void LateUpdate()
        {
            weight = Mathf.MoveTowards(weight, want, Time.deltaTime * 6f);
            if (weight <= 0.001f || !weapon || !right || !left || !upper || !lower) return;
            // the blade axis: from the fist toward the far end of the meshes; the second hand goes the other way
            Vector3 axis = weapon.up;
            Vector3 grip = weapon.TransformPoint(new Vector3(0, weapon.InverseTransformPoint(right.position).y, 0));
            if (Vector3.Dot(BladeCentre() - grip, axis) < 0) axis = -axis;
            Vector3 target = grip - axis * gap;
            target = Vector3.Lerp(left.position, target, weight);
            var handRot = left.rotation;
            Solve(target);
            left.rotation = handRot;
            LastError = (left.position - target).magnitude;
        }

        Vector3 BladeCentre()
        {
            var r = weapon.GetComponentInChildren<Renderer>();
            return r ? r.bounds.center : weapon.position + weapon.up;
        }

        void Solve(Vector3 t)
        {
            Vector3 a = upper.position, b = lower.position, c = left.position;
            float lab = (b - a).magnitude, lbc = (c - b).magnitude;
            Vector3 at = t - a; float lat = Mathf.Clamp(at.magnitude, 0.02f, lab + lbc - 0.002f);
            Vector3 dir = at.sqrMagnitude > 1e-6f ? at.normalized : (c - a).normalized;
            Vector3 bp = b - a;
            Vector3 perp = bp - dir * Vector3.Dot(bp, dir);
            if (perp.sqrMagnitude < 1e-6f) perp = Vector3.Cross(dir, transform.up);
            perp.Normalize();
            float x = (lab * lab - lbc * lbc + lat * lat) / (2f * lat);
            float h = Mathf.Sqrt(Mathf.Max(0f, lab * lab - x * x));
            Vector3 elbow = a + dir * x + perp * h;
            upper.rotation = Quaternion.FromToRotation(b - a, elbow - a) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(left.position - lower.position, t - lower.position) * lower.rotation;
        }
    }
}
