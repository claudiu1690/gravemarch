using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    /// Round 27 (Core B): the Pale Regent's crown. The Regent is the Colossus body (Dark Fortress SM_Chr_Colossus_01) at
    /// 1.6 size. Every owned crown attachment is put on its head bone (as Synty attachments sit: at the bone, no offset),
    /// rendered front and side, and measured against the head. Output: docs/shots/round27/coreb/crown/.
    ///   Tools/RunUnity.ps1 -Method Gravemarch.CoreEditor.GMR27Crown.Check
    public static class GMR27Crown
    {
        const string Out = "docs/shots/round27/coreb/crown";
        static readonly string[] Crowns =
        {
            "Assets/Synty/PolygonDarkFortress/Prefabs/Characters/Chr_Attach/SM_Chr_Attach_Crown_01.prefab",
            "Assets/Synty/PolygonDarkFortress/Prefabs/Characters/Chr_Attach/SM_Chr_Attach_Crown_02.prefab",
            "Assets/Synty/PolygonDarkFortress/Prefabs/Characters/Chr_Attach/SM_Chr_Attach_Crown_03.prefab",
            "Assets/Synty/PolygonDarkFantasy/Prefabs/Characters/Attachments/SM_Chr_Attach_Witch_Crown_01.prefab",
            "Assets/Synty/PolygonDungeonRealms/Prefabs/Characters/Attachments/SM_Chr_Attach_Undead_Knight_Crown_01.prefab",
        };

        public static void Check()
        {
            Directory.CreateDirectory(Out);
            var log = new List<string>();
            var body = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Synty/PolygonDarkFortress/Prefabs/Characters/SM_Chr_Colossus_01.prefab");
            if (!body) { File.WriteAllText(Out + "/crown_check.txt", "no Colossus prefab"); return; }
            for (int i = -1; i < Crowns.Length; i++)
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);
                var sun = new GameObject("sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.3f; sun.transform.rotation = Quaternion.Euler(35f, 150f, 0);
                var reg = (GameObject)PrefabUtility.InstantiatePrefab(body); reg.transform.localScale = Vector3.one * 1.6f; reg.transform.rotation = Quaternion.Euler(0, 180f, 0);
                var head = reg.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.Equals("Head", System.StringComparison.OrdinalIgnoreCase))
                           ?? reg.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.ToLowerInvariant().Contains("head"));
                string name = i < 0 ? "no crown" : Path.GetFileNameWithoutExtension(Crowns[i]);
                if (i >= 0)
                {
                    var cp = AssetDatabase.LoadAssetAtPath<GameObject>(Crowns[i]);
                    if (!cp || !head) { log.Add($"{name}: {(cp ? "" : "prefab missing ")}{(head ? "" : "no head bone")}"); continue; }
                    var c = (GameObject)PrefabUtility.InstantiatePrefab(cp, head);
                    c.transform.localPosition = Vector3.zero; c.transform.localRotation = Quaternion.identity; c.transform.localScale = Vector3.one;
                    var cb = Bounds(c); var hb = HeadBounds(reg, head);
                    log.Add($"{name}: crown {cb.size.x:0.00} x {cb.size.z:0.00} m, bottom at {cb.min.y:0.00}; head {hb.size.x:0.00} x {hb.size.z:0.00} m, top at {hb.max.y:0.00}; crown centre off the head's by {(new Vector2(cb.center.x - hb.center.x, cb.center.z - hb.center.z)).magnitude:0.00} m");
                }
                else log.Add($"Colossus at 1.6: height {Bounds(reg).size.y:0.00} m, head bone '{(head ? head.name : "none")}'");
                var all = Bounds(reg); var focus = head ? head.position : all.center + Vector3.up * all.extents.y * 0.8f;
                var cam = new GameObject("cam").AddComponent<Camera>(); cam.fieldOfView = 30f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.12f, 0.12f, 0.16f);
                foreach (var (view, dir) in new[] { ("front", Vector3.back), ("side", Vector3.right) })
                {
                    cam.transform.position = focus - dir * 3.2f + Vector3.up * 0.3f; cam.transform.LookAt(focus);
                    GMR27Menu.Render(cam, $"{Out}/{(i < 0 ? "00_none" : $"{i + 1:00}_{name}")}_{view}.png", 640, 640);
                }
            }
            File.WriteAllLines(Out + "/crown_check.txt", log);
        }

        static Bounds Bounds(GameObject g) { var rs = g.GetComponentsInChildren<Renderer>(); var b = rs.Length > 0 ? rs[0].bounds : new Bounds(g.transform.position, Vector3.zero); foreach (var r in rs) b.Encapsulate(r.bounds); return b; }
        /// The head's size from the body's skinned mesh vertices near the head bone (within 0.6 m of it at this size).
        static Bounds HeadBounds(GameObject reg, Transform head)
        {
            var b = new Bounds(head.position, Vector3.zero);
            foreach (var smr in reg.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var m = new Mesh(); smr.BakeMesh(m, true);
                foreach (var v in m.vertices) { var w = smr.transform.TransformPoint(v); if ((w - head.position).magnitude < 0.6f * 1.6f && w.y > head.position.y - 0.1f) b.Encapsulate(w); }
                Object.DestroyImmediate(m);
            }
            return b;
        }
    }
}
