using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    /// Round 33 (Core A, owner notes on weapons): the enemy weapon props alone, Y up, with their slice widths along Y, so a
    /// seat can be checked against the mesh. Run: Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.GMR33Grips.Weapons
    public static class GMR33Grips
    {
        const string DF = "Assets/Synty/PolygonDarkFantasy/Prefabs/", DR = "Assets/Synty/PolygonDungeonRealms/Prefabs/", DK = "Assets/Synty/PolygonDarkFortress/Prefabs/";
        static readonly string[] Paths =
        {
            DF + "Weapons/SM_Wep_Cleaver_01.prefab", DR + "Weapons/SM_Wep_Mace_Large_02.prefab", DR + "Weapons/SM_Wep_Axe_Large_03.prefab",
            DR + "Weapons/SM_Wep_Axe_Large_05.prefab", DR + "Weapons/SM_Wep_Axe_Small_02.prefab", DR + "Weapons/SM_Wep_Mace_Large_01.prefab",
            DK + "Weapons/SM_Wep_Sword_01.prefab",
        };
        public static void Weapons()
        {
            string dir = "docs/shots/round33/corea/weapons"; Directory.CreateDirectory(dir);
            var sb = new StringBuilder();
            var cam = new GameObject("cam").AddComponent<Camera>(); cam.orthographic = true; cam.backgroundColor = new Color(0.12f, 0.12f, 0.14f); cam.clearFlags = CameraClearFlags.SolidColor;
            var lg = new GameObject("sun").AddComponent<Light>(); lg.type = LightType.Directional; lg.intensity = 1.4f; lg.transform.rotation = Quaternion.Euler(30, -30, 0);
            var rt = new RenderTexture(900, 900, 24); cam.targetTexture = rt;
            foreach (var p in Paths)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (!src) { sb.AppendLine("MISSING " + p); continue; }
                var go = (GameObject)Object.Instantiate(src); go.transform.position = new Vector3(100, 0, 0);
                var verts = go.GetComponentsInChildren<MeshFilter>().SelectMany(mf => mf.sharedMesh.vertices.Select(v => go.transform.InverseTransformPoint(mf.transform.TransformPoint(v)))).ToList();
                var mn = verts.Aggregate(Vector3.positiveInfinity, Vector3.Min); var mx = verts.Aggregate(Vector3.negativeInfinity, Vector3.Max);
                sb.AppendLine($"{Path.GetFileNameWithoutExtension(p)}: min {mn:F2} max {mx:F2} (pivot at 0)");
                foreach (var mf in src.GetComponentsInChildren<MeshFilter>(true))
                    sb.AppendLine($"   mesh {mf.name} active {mf.gameObject.activeInHierarchy} verts {mf.sharedMesh?.vertexCount} local pos {mf.transform.localPosition:F2} rot {mf.transform.localEulerAngles:F0} scale {mf.transform.localScale:F2} bounds {mf.sharedMesh?.bounds.min:F2}..{mf.sharedMesh?.bounds.max:F2}");
                {
                    // the seat's own measure (all meshes, inactive too), as GMCoreBuild.SeatHaftedLong sees it
                    GMCoreBuild.HaftProbe(src, sb);
                }
                const int B = 12;
                for (int b = 0; b < B; b++)
                {
                    float y0 = mn.y + (mx.y - mn.y) * b / B, y1 = mn.y + (mx.y - mn.y) * (b + 1) / B;
                    var s = verts.Where(v => v.y >= y0 && v.y <= y1).ToList(); if (s.Count == 0) continue;
                    sb.AppendLine($"   y {y0,6:0.00}..{y1,6:0.00}: x {s.Min(v => v.x),6:0.00}..{s.Max(v => v.x),6:0.00}  z {s.Min(v => v.z),6:0.00}..{s.Max(v => v.z),6:0.00}");
                }
                foreach (var (view, rot) in new[] { ("front", Quaternion.identity), ("side", Quaternion.Euler(0, 90, 0)) })
                {
                    var c = go.transform.position + (mn + mx) * 0.5f;
                    cam.transform.rotation = rot; cam.transform.position = c - rot * Vector3.forward * 5f;
                    cam.orthographicSize = Mathf.Max(mx.y - mn.y, 0.5f) * 0.6f;
                    cam.Render(); RenderTexture.active = rt;
                    var tex = new Texture2D(900, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 900, 900), 0, 0); tex.Apply();
                    File.WriteAllBytes($"{dir}/{Path.GetFileNameWithoutExtension(p)}_{view}.png", tex.EncodeToPNG());
                }
                Object.DestroyImmediate(go);
            }
            File.WriteAllText(dir + "/weapons.txt", sb.ToString());
        }
    }
}
