using UnityEngine;

namespace Gravemarch.Core
{
    /// Variants 2026-12-05 (P-fix 2): the Banner-bearer's standard stands upright in his fist whatever the arm does
    /// (the pole is turned about the fist after the animator; the banner stays on top). The pole's +Y is its shaft.
    [DefaultExecutionOrder(985)]
    public class StandardUpright : MonoBehaviour
    {
        public Transform pole, fist;
        public float lean = 6f;   // degrees forward, so it reads as carried, not planted

        void LateUpdate()
        {
            if (!pole || !fist) return;
            var want = Quaternion.AngleAxis(lean, transform.right) * Vector3.up;
            var turn = Quaternion.FromToRotation(pole.up, want);
            var p = fist.position;
            pole.rotation = turn * pole.rotation;
            pole.position = p + turn * (pole.position - p);
        }
    }
}
