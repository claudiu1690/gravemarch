#if !UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    // Built only for an isolated preview subject. No mesh readback or skinning in horde ticks.
    internal sealed class R36AnimGrip
    {
        sealed class Patch
        {
            public Library.GripSurface surface;
            public Transform[] bones;
            public Vector3[] world;
            public Matrix4x4[] matrices;
        }

        readonly Transform prop;
        readonly Library.Model model;
        readonly List<Patch> patches = new();
        readonly bool bow, support;
        readonly string missing;

        public R36AnimGrip(Enemy enemy)
        {
            model = enemy.model;
            prop = enemy.WeaponT;
            if (!prop)
                foreach (var t in enemy.GetComponentsInChildren<Transform>(true))
                    if (t.name == "GM_Bow") { prop = t; break; }
            if (!prop) return;
            bow = prop.name == "GM_Bow";
            string id = enemy.moves.id;
            support = !bow && (enemy.grip2 || model.staffGrip || id == "bone_captain" || id == "banner_bearer" ||
                id == "champion" || id == "pale_warden" || id == "tyrant" || id == "lord" || id == "lord_hex" || id == "lord_blood");
            if (!model.hasGripSeat || (model.gripStart - model.gripEnd).sqrMagnitude < 1e-8f)
            { missing = "handle segment"; return; }
            if (model.previewFist == null) { missing = "hand mesh"; return; }
            foreach (var part in model.previewFist)
            {
                if (part.left != bow && !support) continue;
                var t = part.rendererPath == "" ? enemy.transform : enemy.transform.Find(part.rendererPath);
                var skin = t ? t.GetComponent<SkinnedMeshRenderer>() : null;
                if (!skin || skin.sharedMesh != part.mesh || part.vertices == null || part.bindposes == null)
                { missing = "posed hand topology"; return; }
                if (!skin.enabled || !skin.gameObject.activeInHierarchy) continue;
                var bones = skin.bones;
                if (part.bindposes.Length != bones.Length) { missing = "hand bind poses"; return; }
                patches.Add(new Patch { surface = part, bones = bones,
                    matrices = new Matrix4x4[bones.Length], world = new Vector3[part.vertices.Length] });
            }
        }

        public string Measure()
        {
            if (!prop) return "no weapon";
            if (missing != null) return "MISSING " + missing;
            var a = prop.TransformPoint(model.gripStart);
            var b = prop.TransformPoint(model.gripEnd);
            float right = bow ? float.NaN : FistGap(false, a, b);
            float left = bow || support ? FistGap(true, a, b) : float.NaN;
            if (!bow && float.IsNaN(right) || (bow || support) && float.IsNaN(left)) return "MISSING holding fist";
            float min = bow ? left : support ? Mathf.Min(right, left) : right;
            string hands = bow ? $"left {left*100:F1}" : support ? $"right {right*100:F1}, left {left*100:F1}" : $"right {right*100:F1}";
            return $"fist to handle segment {hands} cm, min {min*100:F1} cm {(min > .05f ? "FLAG >5cm" : "OK")}";
        }

        float FistGap(bool left, Vector3 start, Vector3 end)
        {
            int count = 0;
            Vector3 centre = Vector3.zero;
            foreach (var patch in patches)
            {
                var face = patch.surface;
                if (face.left != left) continue;
                // Bind-space skinning yields world positions directly, including a scaled boss.
                for (int i = 0; i < patch.bones.Length; i++)
                    if (patch.bones[i]) patch.matrices[i] = patch.bones[i].localToWorldMatrix * face.bindposes[i];
                for (int i = 0; i < face.vertices.Length; i++)
                {
                    Vector3 p = Vector3.zero;
                    for (int j = 0; j < 4; j++)
                    {
                        float w = face.weights[i][j];
                        if (w > 0) p += w * patch.matrices[face.influences[4*i+j]].MultiplyPoint3x4(face.vertices[i]);
                    }
                    patch.world[i] = p; centre += p;
                }
                count += patch.world.Length;
            }
            if (count == 0) return float.NaN;
            centre /= count;
            float gapSq = float.PositiveInfinity;
            foreach (var patch in patches)
            {
                if (patch.surface.left != left) continue;
                var tri = patch.surface.triangles;
                for (int i = 0; i < tri.Length; i += 3)
                {
                    var a = patch.world[tri[i]]; var b = patch.world[tri[i+1]]; var c = patch.world[tri[i+2]];
                    if (InsideTetrahedron(start-centre,a-centre,b-centre,c-centre) ||
                        InsideTetrahedron(end-centre,a-centre,b-centre,c-centre)) return 0;
                    gapSq = Mathf.Min(gapSq, SegmentTriangleSq(start,end,a,b,c));
                    if (gapSq == 0) return 0;
                }
            }
            return Mathf.Sqrt(gapSq);
        }

        static float SegmentTriangleSq(Vector3 s, Vector3 t, Vector3 a, Vector3 b, Vector3 c)
        {
            var normal = Vector3.Cross(b-a,c-a);
            float ds = Vector3.Dot(s-a,normal), dt = Vector3.Dot(t-a,normal);
            if (ds*dt <= 0 && Mathf.Abs(ds-dt) > 1e-12f)
            {
                var p = Vector3.Lerp(s,t,ds/(ds-dt));
                if (TriangleDistanceSq(p,a,b,c) < 1e-12f) return 0;
            }
            float sq = Mathf.Min(TriangleDistanceSq(s,a,b,c), TriangleDistanceSq(t,a,b,c));
            return Mathf.Min(sq, Mathf.Min(SegmentSegmentSq(s,t,a,b),
                Mathf.Min(SegmentSegmentSq(s,t,b,c),SegmentSegmentSq(s,t,c,a))));
        }

        static float SegmentSegmentSq(Vector3 s, Vector3 t, Vector3 a, Vector3 b)
        {
            var u = t-s; var v = b-a; var r = s-a;
            float uu = u.sqrMagnitude, vv = v.sqrMagnitude;
            if (uu < 1e-12f) return EdgeDistanceSq(s,a,b);
            if (vv < 1e-12f) return EdgeDistanceSq(a,s,t);
            float uv = Vector3.Dot(u,v), ur = Vector3.Dot(u,r), vr = Vector3.Dot(v,r);
            float det = uu*vv-uv*uv;
            float x = det > 1e-8f*uu*vv ? Mathf.Clamp01((uv*vr-vv*ur)/det) : 0;
            float y = Mathf.Clamp01((uv*x+vr)/vv);
            x = Mathf.Clamp01((uv*y-ur)/uu);
            return (r+u*x-v*y).sqrMagnitude;
        }

        static bool InsideTetrahedron(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            var bc = Vector3.Cross(b, c);
            float determinant = Vector3.Dot(a, bc);
            if (Mathf.Abs(determinant) < 1e-12f) return false;
            float u = Vector3.Dot(p, bc) / determinant;
            float v = Vector3.Dot(p, Vector3.Cross(c, a)) / determinant;
            float w = Vector3.Dot(p, Vector3.Cross(a, b)) / determinant;
            return u >= 0 && v >= 0 && w >= 0 && u + v + w <= 1;
        }

        static float TriangleDistanceSq(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            var normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude > 1e-16f &&
                Vector3.Dot(normal, Vector3.Cross(b - a, p - a)) >= 0 &&
                Vector3.Dot(normal, Vector3.Cross(c - b, p - b)) >= 0 &&
                Vector3.Dot(normal, Vector3.Cross(a - c, p - c)) >= 0)
            {
                float plane = Vector3.Dot(normal, p - a);
                return plane * plane / normal.sqrMagnitude;
            }
            return Mathf.Min(EdgeDistanceSq(p, a, b), Mathf.Min(EdgeDistanceSq(p, b, c), EdgeDistanceSq(p, c, a)));
        }

        static float EdgeDistanceSq(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-20f, ab.sqrMagnitude));
            return (p - (a + ab * t)).sqrMagnitude;
        }

    }
}
#endif
