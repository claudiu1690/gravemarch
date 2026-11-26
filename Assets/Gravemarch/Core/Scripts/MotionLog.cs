using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 24 (owner: "2h sword animations are very jerky"): a per-frame log of the hero's swing, written after the
    /// animator AND after the two-hand grip (order 1000 > TwoHandGrip 990), so it records what the eye sees. Clip runs only.
    /// Columns: frame, time, hero state, action clip, clip time, clip speed, action weight, loco weight, split, then in the
    /// hero's own space the right hand, the left hand, the blade's tip, the left elbow; then the hero's world yaw.
    [DefaultExecutionOrder(1000)]
    public class MotionLog : MonoBehaviour
    {
        static StreamWriter w;
        public static string Tag = "";
        public static void Begin(string path)
        {
            End();
            w = new StreamWriter(path, false, Encoding.UTF8);
            w.WriteLine("tag,frame,t,state,clip,ct,speed,aw,lw,split,rx,ry,rz,lx,ly,lz,tx,ty,tz,ex,ey,ez,yaw");
        }
        public static void End() { if (w != null) { w.Flush(); w.Close(); w = null; } }
        Transform elbow;
        void LateUpdate()
        {
            if (w == null) return;
            var h = GetComponent<Hero>(); if (!h || !h.body || !h.body.rightHand) return;
            var an = h.GetComponentInChildren<Anim>();
            var b = h.body; var tr = h.transform;
            if (!elbow && b.animator && b.animator.isHuman) elbow = b.animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            Vector3 r = tr.InverseTransformPoint(b.rightHand.position), l = b.leftHand ? tr.InverseTransformPoint(b.leftHand.position) : Vector3.zero;
            Vector3 tip = r;
            var held = b.Held;
            if (held)
            {
                // the far end of the weapon: of every mesh's local-bounds corners, the one farthest from the fist
                float best = -1f; Vector3 far = b.rightHand.position;
                foreach (var mf in held.GetComponentsInChildren<MeshFilter>())
                {
                    if (!mf.sharedMesh) continue;
                    var lb = mf.sharedMesh.bounds;
                    for (int k = 0; k < 8; k++)
                    {
                        var corner = mf.transform.TransformPoint(lb.center + Vector3.Scale(lb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1)));
                        float d = (corner - b.rightHand.position).sqrMagnitude;
                        if (d > best) { best = d; far = corner; }
                    }
                }
                tip = tr.InverseTransformPoint(far);
            }
            Vector3 e = elbow ? tr.InverseTransformPoint(elbow.position) : Vector3.zero;
            var ci = CultureInfo.InvariantCulture;
            string F(float v) => v.ToString("0.0000", ci);
            w.WriteLine(string.Join(",", Tag, Time.frameCount.ToString(), F(Time.time), h.state.ToString(), an ? an.CurrentName : "", F(an ? an.Time : 0), F(an ? an.Speed : 0),
                F(an ? an.ActionW : 0), F(an ? an.LocoW : 0), F(an ? an.SplitNow : 0),
                F(r.x), F(r.y), F(r.z), F(l.x), F(l.y), F(l.z), F(tip.x), F(tip.y), F(tip.z), F(e.x), F(e.y), F(e.z), F(tr.eulerAngles.y)));
        }
        void OnDestroy() { End(); }
    }
}
