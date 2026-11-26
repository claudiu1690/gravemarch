using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Round 27 (Core C, World; spec r27 section 4): start corners on the Hold fields and both road ends on the March roads,
/// added to the built scenes (idempotent: old round-27 markers are replaced). The same markers are also made by the
/// builders on a rebuild. Every point is checked clear of the scene's blockers (a 1.6 m circle) and on the ground; if
/// not, it is moved toward the field's centre until it is. Report: docs/import/markers_r27.txt.
/// Run: Tools\RunUnity.ps1 -Method WorldMarkers27.Patch
public static class WorldMarkers27
{
    static readonly List<string> report = new List<string>();

    public static void Patch()
    {
        report.Clear();
        Hold("Battle_ColdHarrow", bm => new[] { (new Vector3(-22, 0, -24), "SW"), (new Vector3(22, 0, -24), "SE"), (new Vector3(0, 0, 20), "N") });
        Hold("Battle_VesperAbbey", bm =>
        {
            var s = bm.heroStart; var f = s.forward; f.y = 0; f.Normalize(); var r = Vector3.Cross(Vector3.up, f);
            return new[] { (s.position, "start"), (s.position + r * 11f + f * 6f, "right"), (s.position - r * 11f + f * 6f, "left") };
        }, circle: true);
        foreach (var m in new[] { "Battle_Blackfen", "Battle_Cinderwick", "Battle_Rimewatch" }) Road(m);
        File.WriteAllLines("docs/import/markers_r27.txt", report);
        Debug.Log("[WorldMarkers27]\n" + string.Join("\n", report));
    }

    static string ScenePath(string n) => WorldKit.SceneDir + n + ".unity";

    static (BattleMarkers bm, Transform marks) Open(string scene)
    {
        EditorSceneManager.OpenScene(ScenePath(scene), OpenSceneMode.Single);
        Physics.SyncTransforms();
        var bm = Object.FindAnyObjectByType<BattleMarkers>();
        var marks = bm ? bm.transform.Find("Markers") : null;
        if (bm && !marks) marks = WorldKit.Group(bm.transform, "Markers");
        return (bm, marks);
    }

    static Transform Make(Transform marks, string name, Vector3 p, Vector3 face)
    {
        var old = marks.Find(name); if (old) Object.DestroyImmediate(old.gameObject);
        var t = new GameObject(name).transform; t.SetParent(marks, false); t.position = p;
        face.y = 0; t.rotation = Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face.normalized : Vector3.forward);
        return t;
    }

    /// Clear of every collider except the ground (a 1.6 m circle, 0.3 to 2 m up) and over ground; else stepped toward `toward`.
    public static Vector3 Clear(Vector3 p, Vector3 toward, out int moved)
    {
        moved = 0;
        for (int k = 0; k < 40; k++)
        {
            bool groundOk = Physics.Raycast(p + Vector3.up * 6f, Vector3.down, out var hit, 12f, ~0, QueryTriggerInteraction.Ignore);
            if (groundOk) p.y = hit.point.y;
            var hits = Physics.OverlapCapsule(p + Vector3.up * 0.4f, p + Vector3.up * 2f, 1.6f, ~0, QueryTriggerInteraction.Ignore)
                .Where(c => c.name != "Ground" && !(c is MeshCollider && c.name.Contains("Ground"))).ToArray();
            if (groundOk && hits.Length == 0) return p;
            var d = toward - p; d.y = 0; if (d.magnitude < 0.6f) break;
            p += d.normalized * 0.6f; moved++;
        }
        return p;
    }

    static void Hold(string scene, System.Func<BattleMarkers, (Vector3 p, string tag)[]> pick, bool circle = false)
    {
        var (bm, marks) = Open(scene); if (!bm) { report.Add(scene + ": NO BattleMarkers"); return; }
        Vector3 c = circle ? bm.heroStart.position : bm.centre;
        var list = new List<Transform>();
        foreach (var (p0, tag) in pick(bm))
        {
            var p = Clear(p0, c, out int moved);
            var face = c - p; face.y = 0; if (face.sqrMagnitude < 0.25f) face = bm.heroStart.forward;   // the original start keeps its own facing
            var t = Make(marks, "StartCorner_" + tag, p, face);
            list.Add(t);
            report.Add($"{scene}: StartCorner_{tag} at {p.x:0.0}, {p.y:0.00}, {p.z:0.0} (asked {p0.x:0.0}, {p0.z:0.0}{(moved > 0 ? $", moved {moved * 0.6f:0.0} m toward the centre to clear blockers" : "")}), facing the {(circle ? "circle's centre (the original start)" : "field's centre")}");
        }
        bm.startCorners = list.ToArray(); EditorUtility.SetDirty(bm);
        EditorSceneManager.SaveScene(bm.gameObject.scene);
    }

    static void Road(string scene)
    {
        var (bm, marks) = Open(scene); if (!bm || bm.route.Length < 3) { report.Add(scene + ": no route"); return; }
        var r = bm.route; var last = r[r.Length - 1].position; var prev = r[r.Length - 2].position;
        var first = r[0].position; var second = r[1].position;
        var start = Clear(last, prev, out int m1);
        bm.roadEndStart = Make(marks, "RoadEnd_Start", start, prev - start);
        bm.roadEndSite = Make(marks, "RoadEnd_Site", first, second - first);
        EditorUtility.SetDirty(bm); EditorSceneManager.SaveScene(bm.gameObject.scene);
        report.Add($"{scene}: RoadEnd_Start at {start.x:0.0}, {start.y:0.00}, {start.z:0.0} (Route_{r.Length:00}, the site's island{(m1 > 0 ? $", moved {m1 * 0.6f:0.0} m down the road" : "")}), facing down the road; RoadEnd_Site at {first.x:0.0}, {first.z:0.0} (the landing, Route_01), facing up the road; {r.Length} waypoints to reverse");
    }
}
