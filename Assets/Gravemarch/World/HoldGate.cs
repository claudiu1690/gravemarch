using System.Collections;
using UnityEngine;

/// Gravemarch World (Core C, round 31, spec r31_rounds_spec.md section 4): a gate in a Hold field's edge. Closed at the start;
/// Core calls Open() (2 s: its leaves swing outward on their hinges, or its bars lift) and its own collider goes with it.
/// The field's edge barrier behind it stays (the hero never leaves the field); `inside` is the mouth just inside the edge
/// line (forward into the field) where the Lord or the last surge come in, `outside` the road 8 m beyond it.
public class HoldGate : MonoBehaviour
{
    public string id = "A";
    public Transform[] hinges = new Transform[0];      // each swings by its open angle about its own up axis
    public float[] openAngles = new float[0];
    public Transform lift;                             // or: lifted by liftHeight
    public float liftHeight = 3.2f;
    public Collider block;                             // the gate's own collider (on the edge line); off once open
    public Transform inside, outside;
    public bool IsOpen { get; private set; }

    Quaternion[] closedRot; Vector3 liftClosed;

    void Awake()
    {
        closedRot = new Quaternion[hinges.Length];
        for (int i = 0; i < hinges.Length; i++) if (hinges[i]) closedRot[i] = hinges[i].localRotation;
        if (lift) liftClosed = lift.localPosition;
    }

    public void Open(float seconds = 2f) { if (IsOpen) return; IsOpen = true; StopAllCoroutines(); StartCoroutine(Move(seconds, true)); }
    public void Close(float seconds = 2f) { if (!IsOpen) return; IsOpen = false; StopAllCoroutines(); StartCoroutine(Move(seconds, false)); }

    IEnumerator Move(float seconds, bool open)
    {
        if (open && block) block.enabled = false;
        float t = 0f;
        while (t < 1f)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / Mathf.Max(0.01f, seconds));
            float k = open ? t * t * (3f - 2f * t) : 1f - t * t * (3f - 2f * t);
            for (int i = 0; i < hinges.Length; i++)
                if (hinges[i]) hinges[i].localRotation = Quaternion.Euler(0, (i < openAngles.Length ? openAngles[i] : 90f) * k, 0) * closedRot[i];   // about the gate's own upright axis
            if (lift) lift.localPosition = liftClosed + Vector3.up * liftHeight * k;
            yield return null;
        }
        if (!open && block) block.enabled = true;
    }
}
