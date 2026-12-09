using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static WorldKit;

/// Round 31 (Core C, World; spec docs/briefs/r31_rounds_spec.md sections 2, 4 and 8): The Rounds on the three Hold fields.
/// - 8 placeSlots per field (as far apart as the field allows, 18 m wanted; 8 m inside the edge wanted), one of them
///   placeMiddle (on the road's midpoint) for the Warden;
/// - two gates per field (gateA, gateB markers 1.5 m inside, facing in; a HoldGate that opens in 2 s);
/// Gallows Heath's gates are built by HeathBuilder (the dry-stone wall opens for them); Cold Harrow and Vesper Abbey are
/// patched in place (idempotent: the "Rounds" group is rebuilt each run). Report: docs/import/rounds_r31.txt.
/// Run: Tools\RunUnity.ps1 -Method WorldRounds31.Patch
public static class WorldRounds31
{
    static readonly List<string> report = new List<string>();
    const string GatePrefab = DFA + "Building/SM_Bld_Gates_Cemetary_02";   // the barred double gate whose two leaves are their own meshes

    public static void Patch()
    {
        report.Clear();
        Heath(); ColdHarrow();   // Vesper() left 2026-12-05: Vesper Abbey is an arena now (ArenaVesper); its road fences would wreck it
        Directory.CreateDirectory("docs/import");
        File.WriteAllLines("docs/import/rounds_r31.txt", report);
        Debug.Log("[WorldRounds31]\n" + string.Join("\n", report));
    }

    static string ScenePath(string n) => SceneDir + n + ".unity";

    // ------------------------------------------------------------------ gates

    /// A barred cemetery double gate standing on an edge line: its middle at `at` (on the ground), its leaves swinging
    /// outward (away from `inward`). A box on the line, the markers inside and outside. Returns the HoldGate.
    public static HoldGate CemeteryGate(Transform parent, string id, Vector3 at, Vector3 inward, float scale = 1f)
    {
        inward.y = 0; inward.Normalize(); var outward = -inward;
        var root = new GameObject("Gate_" + id).transform; root.SetParent(parent, false);
        root.SetPositionAndRotation(at, Quaternion.LookRotation(outward));   // the gate's +z points out of the field
        var g = Put(GatePrefab, root, at, 0, scale, true, true, isStatic: false); if (!g) return null;
        g.transform.rotation = root.rotation;
        var b = BoundsOf(g); g.transform.position += new Vector3(at.x - b.center.x, at.y - b.min.y, at.z - b.center.z);
        var hg = root.gameObject.AddComponent<HoldGate>(); hg.id = id;
        var leaves = g.GetComponentsInChildren<MeshFilter>().Where(m => m.name.Contains("_Door_")).Select(m => m.transform).ToList();
        // a leaf's pivot is its hinge; it swings out: the leaf hanging to the hinge's left (-x) turns +90, the other -90
        hg.hinges = leaves.ToArray();
        hg.openAngles = leaves.Select(l => { var lb = l.GetComponent<Renderer>().bounds; return Vector3.Dot(lb.center - l.position, root.right) < 0 ? 95f : -95f; }).ToArray();
        b = BoundsOf(g);
        var col = new GameObject("B_Gate_" + id) { layer = 0 }; col.transform.SetParent(root, false);
        col.transform.SetPositionAndRotation(new Vector3(at.x, b.center.y, at.z), root.rotation);
        var bc = col.AddComponent<BoxCollider>(); bc.size = new Vector3(Vector3.Dot(b.size, new Vector3(Mathf.Abs(root.right.x), 0, Mathf.Abs(root.right.z))) + 0.2f, b.size.y, 0.8f);
        hg.block = bc;
        hg.inside = MarkerAt(root, "GateInside_" + id, at + inward * 1.5f, inward);
        hg.outside = MarkerAt(root, "GateOutside_" + id, at + outward * 8f, inward);
        report.Add($"  gate {id}: {Path.GetFileName(GatePrefab)} x{scale:0.00} at {at:F1}, {b.size.y:0.0} m high, opening {(leaves.Count == 2 ? "two leaves swing out" : "NO LEAVES FOUND")}, collider {bc.size.x:0.0} m on the line");
        return hg;
    }

    static Transform MarkerAt(Transform parent, string name, Vector3 p, Vector3 fwd)
    {
        var t = new GameObject(name).transform; t.SetParent(parent, true); t.position = p; t.rotation = Quaternion.LookRotation(fwd); return t;
    }

    // ------------------------------------------------------------------ slots

    /// Eight slots: the middle first, then each next the free candidate farthest from those taken (as far apart as the
    /// field allows). Candidates: a 1 m grid at least `inset` inside the edge (edge(p) < 0 inside, its value the distance),
    /// clear of blockers (a 2 m box at chest height finds no collider but the ground), 10 m or more from a start corner.
    public static Transform[] Slots(Transform marks, Vector2 middle, System.Func<Vector2, float> edge, System.Func<float, float, float> groundY, Rect area, float inset, IEnumerable<Vector2> corners, out Transform mid)
    {
        Physics.SyncTransforms();
        var cand = new List<Vector2>();
        for (float x = area.xMin; x <= area.xMax; x += 1f)
            for (float z = area.yMin; z <= area.yMax; z += 1f)
            {
                var p = new Vector2(x, z); if (edge(p) > -inset) continue;
                if (corners.Any(c => Vector2.Distance(c, p) < 10f)) continue;
                if (!Clear(p, groundY(p.x, p.y))) continue;
                cand.Add(p);
            }
        var taken = new List<Vector2> { middle };
        while (taken.Count < 8 && cand.Count > 0)
        {
            var best = cand.OrderByDescending(c => taken.Min(t => Vector2.Distance(c, t))).First();
            taken.Add(best); cand.Remove(best);
        }
        float minGap = float.MaxValue; for (int i = 0; i < taken.Count; i++) for (int j = i + 1; j < taken.Count; j++) minGap = Mathf.Min(minGap, Vector2.Distance(taken[i], taken[j]));
        float minIn = taken.Min(t => -edge(t));
        report.Add($"  slots: {taken.Count}, closest pair {minGap:0.0} m apart (18 wanted), nearest the edge {minIn:0.0} m inside (8 wanted); middle at {middle}");
        var list = new List<Transform>();
        for (int i = 0; i < taken.Count; i++)
        {
            var p = taken[i]; var t = new GameObject(i == 0 ? "PlaceSlot_Middle" : $"PlaceSlot_{i:00}").transform; t.SetParent(marks, false);
            t.position = new Vector3(p.x, groundY(p.x, p.y), p.y); t.rotation = Quaternion.identity; list.Add(t);
            report.Add($"    {t.name} {t.position:F1}");
        }
        mid = list[0];
        return list.ToArray();
    }

    static bool Clear(Vector2 p, float gy)
    {
        foreach (var c in Physics.OverlapBox(new Vector3(p.x, gy + 1.5f, p.y), new Vector3(2.0f, 0.8f, 2.0f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
        {
            if (c.name == "Ground" || c.name.Contains("Ground") || c is TerrainCollider) continue;
            return false;
        }
        return true;
    }

    // the octagon fields (Cold Harrow, Gallows Heath): a 70 m square with 8 m corners cut; > 0 outside
    public static float OctEdge(Vector2 p, float half = 35f, float cut = 27f)
    {
        float m = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) - half;
        return Mathf.Max(m, (Mathf.Abs(p.x) + Mathf.Abs(p.y) - (cut + half)) * 0.70711f);
    }

    static Transform RoundsGroup(Transform root)
    {
        var old = root.Find("Rounds"); if (old) Object.DestroyImmediate(old.gameObject);
        return Group(root, "Rounds");
    }

    // ------------------------------------------------------------------ Gallows Heath: gates come from HeathBuilder

    static void Heath()
    {
        EditorSceneManager.OpenScene(ScenePath("Battle_GallowsHeath"), OpenSceneMode.Single);
        var bm = Object.FindAnyObjectByType<BattleMarkers>(); var root = bm.transform; var marks = root.Find("Markers");
        report.Add("Battle_GallowsHeath:");
        // the old round-27 slots go; the new eight
        foreach (var t in bm.placeSlots) if (t) Object.DestroyImmediate(t.gameObject);
        var mid = HeathBuilder.TrackMid();
        bm.placeSlots = Slots(marks, mid, p => OctEdge(p), HeathBuilder.GroundH, new Rect(-30, -30, 60, 60), 8f, HeathBuilder.Corners.Select(c => c.p), out bm.placeMiddle);
        var gates = root.GetComponentsInChildren<HoldGate>();
        bm.holdGateA = gates.FirstOrDefault(g => g.id == "A"); bm.holdGateB = gates.FirstOrDefault(g => g.id == "B");
        bm.gateA = bm.holdGateA ? bm.holdGateA.inside : null; bm.gateB = bm.holdGateB ? bm.holdGateB.inside : null;
        report.Add($"  gates: A {(bm.gateA ? bm.gateA.position.ToString("F1") : "MISSING")}, B {(bm.gateB ? bm.gateB.position.ToString("F1") : "MISSING")} (built by HeathBuilder where the cart track meets the wall)");
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    // ------------------------------------------------------------------ Cold Harrow: the road's two gates

    static void ColdHarrow()
    {
        EditorSceneManager.OpenScene(ScenePath("Battle_ColdHarrow"), OpenSceneMode.Single);
        var bm = Object.FindAnyObjectByType<BattleMarkers>(); var root = bm.transform; var marks = root.Find("Markers");
        report.Add("Battle_ColdHarrow:");
        report.Add("  path: yes. A cobbled road runs the whole field from the cemetery gates in the south fence (z -35.5) to the Wight Gate in the north wall (z 35.5), x about 0 (BattleBuilder RoadX); no path painted");
        var grp = RoundsGroup(root);
        // south: the cemetery gates are swapped for the same pack's double gate whose leaves open (same place, same scale)
        var old = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "SM_Bld_Gates_Cemetary_01");
        Vector3 sAt = new Vector3(0, 0, -35.5f); float sScale = 1.55f;
        if (old) { var ob = BoundsOf(old.gameObject); sAt = new Vector3(ob.center.x, 0, ob.center.z); Object.DestroyImmediate(old.gameObject); report.Add("  south: SM_Bld_Gates_Cemetary_01 (no leaves) replaced"); }
        var a = CemeteryGate(grp, "A", sAt, Vector3.forward, sScale);
        // north: the Wight Gate (Dark Fortress SM_Bld_Wall_L_Gate_02): its own door slab lifts into the wall
        var wall = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "SM_Bld_Wall_L_Gate_02");
        HoldGate b = null;
        if (wall)
        {
            var door = wall.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.name.Contains("_Door_"));
            var gr = new GameObject("Gate_B").transform; gr.SetParent(grp, false);
            var wb = BoundsOf(wall.gameObject); var at = new Vector3(wb.center.x, 0, 35.5f - 0.4f);
            gr.SetPositionAndRotation(at, Quaternion.LookRotation(Vector3.forward));
            b = gr.gameObject.AddComponent<HoldGate>(); b.id = "B";
            if (door)
            {
                foreach (var t in door.GetComponentsInParent<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
                b.lift = door.transform; float h = door.GetComponent<Renderer>().bounds.size.y;
                b.liftHeight = 5.0f / Mathf.Max(0.01f, door.transform.lossyScale.y);   // local units: 5 m up into the masonry over the arch (a 4.5 m clear opening; more would show its top over the wall)
                var db = door.GetComponent<Renderer>().bounds;
                var col = new GameObject("B_Gate_B").transform; col.SetParent(gr, false); col.position = new Vector3(db.center.x, db.center.y, at.z);
                var bc = col.gameObject.AddComponent<BoxCollider>(); bc.size = new Vector3(db.size.x, db.size.y, 0.8f); b.block = bc;
                report.Add($"  gate B: the Wight Gate's own door ({door.name}, {db.size.x:0.0} x {db.size.y:0.0} m) lifts 5.0 m into the wall over the arch in 2 s (4.5 m clear under it)");
            }
            else report.Add("  gate B: NO door mesh found in the Wight Gate");
            b.inside = MarkerAt(gr, "GateInside_B", at + Vector3.back * 1.5f, Vector3.back);
            b.outside = MarkerAt(gr, "GateOutside_B", at + Vector3.forward * 8f, Vector3.back);
        }
        bm.holdGateA = a; bm.holdGateB = b; bm.gateA = a ? a.inside : null; bm.gateB = b ? b.inside : null;
        // the eight slots; the middle on the road's midpoint, 2.5 m south of the standard's pole (the Warden stands by it)
        foreach (var t in bm.placeSlots) if (t) Object.DestroyImmediate(t.gameObject);
        var corners = bm.startCorners.Where(t => t).Select(t => new Vector2(t.position.x, t.position.z)).ToList();
        bm.placeSlots = Slots(marks, new Vector2(0f, -2.5f), p => OctEdge(p), (x, z) => 0f, new Rect(-30, -30, 60, 60), 8f, corners, out bm.placeMiddle);
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    // ------------------------------------------------------------------ Vesper Abbey: the pilgrim road barred at both ends

    const float VLat = 18f, VSouth = -11.16f, VNorth = 24f;

    static void Vesper()
    {
        EditorSceneManager.OpenScene(ScenePath("Battle_VesperAbbey"), OpenSceneMode.Single);
        var bm = Object.FindAnyObjectByType<BattleMarkers>(); var root = bm.transform; var marks = root.Find("Markers");
        report.Add("Battle_VesperAbbey:");
        report.Add($"  circle: Core fights this March scene as a Hold on a 30 m circle round the hero's start (GM.cs: fieldRadius = 30); the rails stand 18 m either side of the road and the south cap 11.2 m behind the start, so the field is 36 m wide and runs from z -11.2 to the new north line at z {VNorth}");
        var grp = RoundsGroup(root);
        var a = FenceLine(grp, "A", VSouth, Vector3.forward);    // behind the start: the road's foot, barred
        var b = FenceLine(grp, "B", VNorth, Vector3.back);       // up the road: the circle's line, barred (the road beyond is seen)
        // the rails between the two lines had no fence on them (MarchBuilder leaves the start's pocket open): the same
        // cemetery fence now stands on both rails from line to line, so the edge you cannot cross is the edge you see
        int sideN = 0;
        foreach (int side in new[] { -1, 1 })
            for (float z = VSouth + 1.3f; z < VNorth - 1.2f; z += 2.53f, sideN++)
            {
                Put(DFA + "Building/" + (sideN % 2 == 0 ? "SM_Bld_Fence_Cemetary_01" : "SM_Bld_Fence_Cemetary_02"), grp, new Vector3(side * (VLat - 0.3f), 0, z + 1.26f), 90, 1f, false);
                if (sideN % 2 == 1) Put(DFA + "Building/SM_Bld_Fence_Pillar_Cemetary_01", grp, new Vector3(side * (VLat - 0.3f), 0, z + 2.53f), 0, 1.05f, true);
            }
        report.Add($"  rails: {sideN} cemetery fence sections on the two rails between the lines (x -17.7 and 17.7)");
        bm.holdGateA = a; bm.holdGateB = b; bm.gateA = a ? a.inside : null; bm.gateB = b ? b.inside : null;
        foreach (var t in bm.placeSlots) if (t) Object.DestroyImmediate(t.gameObject);
        var corners = bm.startCorners.Where(t => t).Select(t => new Vector2(t.position.x, t.position.z)).ToList();
        System.Func<Vector2, float> edge = p => Mathf.Max(Mathf.Abs(p.x) - VLat, Mathf.Max(VSouth - p.y, p.y - VNorth));
        float GY(float x, float z) => Physics.Raycast(new Vector3(x, 20f, z), Vector3.down, out var h, 40f, 1, QueryTriggerInteraction.Ignore) ? h.point.y : 0f;
        // this field is small for eight: the slots go 3 m inside the edge, as far apart as they fit (start corners not avoided)
        var mid = new Vector2(0, (VSouth + VNorth) * 0.5f);
        bm.placeSlots = Slots(marks, mid, edge, GY, new Rect(-17, VSouth + 1, 34, VNorth - VSouth - 2), 3f, new Vector2[0], out bm.placeMiddle);
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    /// A cemetery fence across the road from rail to rail on the line z, the gate in the middle (on the road), a barricade
    /// either side of the gate on the outside, and a box on the line from rail to rail.
    static HoldGate FenceLine(Transform grp, string id, float z, Vector3 inward)
    {
        var hg = CemeteryGate(grp, id, new Vector3(0, 0, z), inward, 1.0f);
        float gh = 3.58f / 2f + 0.1f; const float w = 2.53f;
        var parent = hg ? hg.transform : grp;
        foreach (int side in new[] { -1, 1 })
        {
            int k = 0;
            for (float x = gh; x < VLat + 0.5f; x += w, k++)
            {
                float cx = side * (x + w / 2);
                var f = Put(DFA + "Building/" + (k % 2 == 0 ? "SM_Bld_Fence_Cemetary_01" : "SM_Bld_Fence_Cemetary_02"), parent, new Vector3(cx, 0, z), 0, 1f, false);
                if (k % 2 == 1) Put(DFA + "Building/SM_Bld_Fence_Pillar_Cemetary_01", parent, new Vector3(side * (x + w), 0, z), 0, 1.05f, true);
            }
            var bar = Put(DFA + "Props/" + (side < 0 ? "SM_Prop_Barricade_02" : "SM_Prop_Barricade_03"), parent, new Vector3(side * 4.6f, 0, z - inward.z * 1.6f), side < 0 ? 8 : -6, 1.1f);
        }
        var col = new GameObject("B_RoundsLine_" + id); col.transform.SetParent(parent, false);
        col.transform.position = new Vector3(0, 3f, z); col.AddComponent<BoxCollider>().size = new Vector3(VLat * 2 + 1f, 6f, 0.8f);
        report.Add($"  line {id} at z {z}: cemetery fence rail to rail (x -18 to 18), the gate on the road, a barricade either side outside, a box on the line");
        return hg;
    }
}
