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
#if GM_SANDBOX
        float bladeSign, tipLocalY;
        Vector3 leftSeat;
        internal Vector3 GripAxis => weapon ? weapon.up * bladeSign : Vector3.zero;
        internal Vector3 BladeTip => weapon ? weapon.TransformPoint(0f, tipLocalY, 0f) : Vector3.zero;

        internal void AimBlade(Vector3 direction, float strength)
        {
            if (!weapon || !right || strength <= 0f) return;
            var correction = Quaternion.FromToRotation(GripAxis, direction);
            right.rotation = Quaternion.Slerp(Quaternion.identity, correction, strength) * right.rotation;
        }

        void MeasureBlade()
        {
            float hand = weapon.InverseTransformPoint(right.position).y;
            float lo = hand, hi = hand;
            foreach (var part in weapon.GetComponentsInChildren<MeshFilter>())
            {
                if (!part.sharedMesh) continue;
                var intoWeapon = weapon.worldToLocalMatrix * part.transform.localToWorldMatrix;
                var bounds = part.sharedMesh.bounds;
                var center = intoWeapon.MultiplyPoint3x4(bounds.center).y;
                var extent = intoWeapon.GetRow(1);
                float spread = Mathf.Abs(extent.x) * bounds.extents.x + Mathf.Abs(extent.y) * bounds.extents.y +
                    Mathf.Abs(extent.z) * bounds.extents.z;
                lo = Mathf.Min(lo, center - spread);
                hi = Mathf.Max(hi, center + spread);
            }
            bladeSign = hi - hand >= hand - lo ? 1f : -1f;
            tipLocalY = bladeSign > 0f ? hi : lo;
        }
#endif
        public float gap = 0.16f;      // metres between the two fists along the grip
        Vector3 gripPoint, palmOffset;
        bool measuredSeat;
        float measuredGap;
        public static float LastError; // metres from the left hand to its target after the solve (autotest)

        /// Round 30: let go with the left hand for a while (the Pale Regent's casts) and take the grip again.
        public void Hold(bool on) { want = on && weapon ? 1f : 0f; }
        public void Set(Transform w, Transform rightHand, Transform leftHand, Animator a)
        {
            measuredSeat = false;
            weapon = w; right = rightHand; left = leftHand;
            if (a && a.isHuman) { upper = a.GetBoneTransform(HumanBodyBones.LeftUpperArm); lower = a.GetBoneTransform(HumanBodyBones.LeftLowerArm); }
            want = w ? 1f : 0f;
            if (!w) weight = 0f;
#if GM_SANDBOX
            if (w && right)
            {
                // Determine the tip direction once in weapon space. The world-aligned renderer
                // bounds should never choose a new pommel direction as the blade rolls.
                MeasureBlade();
            }
            LastError = 0f;
#endif
        }

#if GM_SANDBOX
        internal void SetSeat(Vector3 rightGripPoint, Vector3 leftPalmOffset, float handGap)
        {
            measuredSeat = true;
            gripPoint = rightGripPoint;
            palmOffset = leftPalmOffset;
            measuredGap = handGap;
        }
#endif

        void LateUpdate()
        {
            weight = Mathf.MoveTowards(weight, want, Time.deltaTime * 6f);
            if (weight <= 0.001f || !weapon || !right || !left || !upper || !lower) return;
            // the blade axis: from the fist toward the far end of the meshes; the second hand goes the other way
            Vector3 axis = weapon.up;
            Vector3 grip = weapon.TransformPoint(measuredSeat ? gripPoint : new Vector3(0, weapon.InverseTransformPoint(right.position).y, 0));
#if GM_SANDBOX
            axis = GripAxis;
#else
            if (Vector3.Dot(BladeCentre() - grip, axis) < 0) axis = -axis;
#endif
            Vector3 target = grip - axis * (measuredSeat ? measuredGap : gap);
            if (measuredSeat) target -= left.TransformVector(palmOffset);
#if GM_SANDBOX
            leftSeat = target;
#endif
            target = Vector3.Lerp(left.position, target, weight);
            var handRot = left.rotation;
            Solve(target);
            left.rotation = handRot;
#if GM_SANDBOX
            LastError = Vector3.Distance(left.position, leftSeat);
#else
            LastError = (left.position - target).magnitude;
#endif
        }

#if !GM_SANDBOX
        Vector3 BladeCentre()
        {
            var r = weapon.GetComponentInChildren<Renderer>();
            return r ? r.bounds.center : weapon.position + weapon.up;
        }
#endif

        void Solve(Vector3 t)
        {
            Vector3 a = upper.position, b = lower.position, c = left.position;
            float lab = (b - a).magnitude, lbc = (c - b).magnitude;
            Vector3 at = t - a; float lat = Mathf.Clamp(at.magnitude, 0.02f, lab + lbc - 0.002f);
            Vector3 dir = at.sqrMagnitude > 1e-6f ? at.normalized : (c - a).normalized;
            Vector3 bp = b - a;
            Vector3 perp = bp - dir * Vector3.Dot(bp, dir);
            if (perp.sqrMagnitude < 1e-6f)
            {
                perp = Vector3.Cross(dir, transform.up);
#if GM_SANDBOX
                if (perp.sqrMagnitude < 1e-6f) perp = Vector3.Cross(dir, transform.right);
#endif
            }
            perp.Normalize();
            float x = (lab * lab - lbc * lbc + lat * lat) / (2f * lat);
            float h = Mathf.Sqrt(Mathf.Max(0f, lab * lab - x * x));
            Vector3 elbow = a + dir * x + perp * h;
            upper.rotation = Quaternion.FromToRotation(b - a, elbow - a) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(left.position - lower.position, t - lower.position) * lower.rotation;
        }
    }
}
