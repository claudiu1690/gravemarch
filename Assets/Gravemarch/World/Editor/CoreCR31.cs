using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static WorldKit;

/// Round 31 (Core C, World): owner notes 6 (the Pale Keep dais), 11 to 13 (Gallows Heath: square green patches, the sky
/// seam, the floating gallows tree and its hanging pieces). Probe and editor stills for diagnosis; the fixes live in
/// HeathBuilder and TerraceBuilder. Run: Tools\RunUnity.ps1 -Method CoreCR31.Diag
public static class CoreCR31
{
    const string Dir = "docs/shots/round31/corec/editor";

    public static void Diag()
    {
        var lines = new List<string>();
        var tmp = new GameObject("probe").transform;
        foreach (var p in new[] {
            "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Noose_01", "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Noose_02", "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Noose_Rope_01",
            "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Noose_Knot_01", "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Rope_Hanging_01", "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Gibbet_01_Rope_01",
            "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Gibbet_01_Rope_02", "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Chain_01", "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Chain_02",
            "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Chain_Connector_01", "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Gibbet_01", "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Gibbet_01_Damaged_01",
            "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Gibbet_01_Cage_01", "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Cage_Small_01", "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Gibbet_01_Body_01",
            "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Gibbet_01_Body_02", "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Gallows_01", "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Gallows_01_Body_01",
            "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Gallows_01_Body_02", "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Lantern_01", "PolygonDarkFantasy/Prefabs/Props/SM_Prop_Lamp_Hanging_01",
            "PolygonDarkFantasy/Prefabs/Environment/SM_Env_Tree_Dead_03", "PolygonDarkFortress/Prefabs/Props/SM_Prop_Chain_01", "PolygonDarkFortress/Prefabs/Props/SM_Prop_Chain_03",
            "PolygonDarkFortress/Prefabs/Props/SM_Prop_Cage_Hanging_01", "PolygonDarkFortress/Prefabs/Environment/SM_Env_Chain_01" })
        {
            var go = Put("Assets/Synty/" + p, tmp, Vector3.zero, 0, 1, true, true);
            if (!go) { lines.Add(p + ": MISSING"); continue; }
            var b = BoundsOf(go); var lods = go.GetComponentsInChildren<LODGroup>().Length; var rs = go.GetComponentsInChildren<Renderer>().Length;
            var mfs = go.GetComponentsInChildren<MeshFilter>().Select(m => m.sharedMesh ? m.sharedMesh.name : "-");
            lines.Add($"{Path.GetFileName(p)}: size {b.size:F2} min {b.min:F2} max {b.max:F2} renderers {rs} lodgroups {lods} meshes [{string.Join(",", mfs)}]");
            Object.DestroyImmediate(go);
        }
        Object.DestroyImmediate(tmp.gameObject);
        Directory.CreateDirectory(Dir);
        File.WriteAllLines(Path.Combine(Dir, "probe.txt"), lines);

        // Gallows Heath as built
        EditorSceneManager.OpenScene(HeathBuilder.ScenePath, OpenSceneMode.Single);
        var info = new List<string>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.parent && t.parent.name == "Props"))
        {
            var b = BoundsOf(t.gameObject); float gy = HeathBuilder.GroundH(b.center.x, b.center.z);
            info.Add($"{t.name} at {t.position:F2} bounds min {b.min:F2} max {b.max:F2}; ground under centre {gy:F2}; gap {b.min.y - gy:F2}");
        }
        var tree = GameObject.Find("SM_Env_Tree_Dead_03");
        if (tree)
        {
            info.Add($"tree: lodgroups {tree.GetComponentsInChildren<LODGroup>().Length}, renderers {tree.GetComponentsInChildren<Renderer>().Length}, shadow {string.Join(",", tree.GetComponentsInChildren<Renderer>().Select(r => r.shadowCastingMode))}, bounds {BoundsOf(tree).size:F2}, colliders {tree.GetComponentsInChildren<Collider>().Length}");
            foreach (var r in tree.GetComponentsInChildren<Renderer>()) info.Add($"   renderer {r.name} layer {r.gameObject.layer} bounds {r.bounds.size:F2}");
        }
        File.WriteAllLines(Path.Combine(Dir, "heath_props.txt"), info);
        var cam = NewCam();
        var top = new Vector3(0, HeathBuilder.GroundH(0, 4), 4);
        for (int i = 0; i < 4; i++)
        {
            var d = Quaternion.Euler(0, i * 90 + 20, 0) * Vector3.back;
            cam.transform.position = top + d * 9f + Vector3.up * 2.0f; cam.transform.LookAt(top + Vector3.up * 3.5f); Shot(cam, Dir, $"before_tree_{i}");
        }
        cam.transform.position = top + new Vector3(3, 0.6f, -5); cam.transform.LookAt(top + Vector3.up * 0.3f); Shot(cam, Dir, "before_tree_base");
        cam.transform.position = new Vector3(-17, 4, -20); cam.transform.LookAt(new Vector3(-16, 2, -11)); Shot(cam, Dir, "before_gibbets");
        cam.transform.position = new Vector3(18, 4, -20); cam.transform.LookAt(new Vector3(19, 2, -8)); Shot(cam, Dir, "before_gallows");
        cam.transform.position = new Vector3(-9, 6, 2); cam.transform.LookAt(new Vector3(-9, 0, 9)); Shot(cam, Dir, "before_pool");
        foreach (var yaw in new[] { 270f, 260f, 280f, 90f, 0f, 180f })
        {
            cam.transform.position = new Vector3(0, 6, 0); cam.transform.rotation = Quaternion.Euler(-12, yaw, 0); Shot(cam, Dir, $"before_sky_y{yaw:0}");
        }
        Object.DestroyImmediate(cam.gameObject);

        // the Pale Keep dais as built
        EditorSceneManager.OpenScene(TerraceBuilder.BossPath, OpenSceneMode.Single);
        cam = NewCam();
        DaisShots(cam, "before");
        Object.DestroyImmediate(cam.gameObject);
    }

    /// Rebuilds the three scenes and takes the same editor stills as Diag ("after_").
    public static void RebuildAndRender()
    {
        HeathBuilder.Build(); TerraceBuilder.Build(); TerraceBuilder.BuildBoss();
        EditorSceneManager.OpenScene(HeathBuilder.ScenePath, OpenSceneMode.Single);
        var cam = NewCam();
        var top = new Vector3(0, HeathBuilder.GroundH(0, 4), 4);
        for (int i = 0; i < 4; i++)
        {
            var d = Quaternion.Euler(0, i * 90 + 20, 0) * Vector3.back;
            cam.transform.position = top + d * 9f + Vector3.up * 2.0f; cam.transform.LookAt(top + Vector3.up * 3.5f); Shot(cam, Dir, $"after_tree_{i}");
        }
        cam.transform.position = top + new Vector3(3, 0.6f, -5); cam.transform.LookAt(top + Vector3.up * 0.3f); Shot(cam, Dir, "after_tree_base");
        cam.transform.position = new Vector3(-17, 4, -20); cam.transform.LookAt(new Vector3(-16, 2, -11)); Shot(cam, Dir, "after_gibbets");
        cam.transform.position = new Vector3(18, 4, -20); cam.transform.LookAt(new Vector3(19, 2, -8)); Shot(cam, Dir, "after_gallows");
        cam.transform.position = new Vector3(-9, 6, 2); cam.transform.LookAt(new Vector3(-9, 0, 9)); Shot(cam, Dir, "after_pool");
        foreach (var yaw in new[] { 226f, 260f, 90f })
        {
            cam.transform.position = new Vector3(0, 6, 0); cam.transform.rotation = Quaternion.Euler(-12, yaw, 0); Shot(cam, Dir, $"after_sky_y{yaw:0}");
        }
        Object.DestroyImmediate(cam.gameObject);
        EditorSceneManager.OpenScene(TerraceBuilder.BossPath, OpenSceneMode.Single);
        cam = NewCam(); DaisShots(cam, "after"); Object.DestroyImmediate(cam.gameObject);
        EditorSceneManager.OpenScene(TerraceBuilder.TerracePath, OpenSceneMode.Single);
        cam = NewCam(); cam.transform.position = new Vector3(14, 3, -34); cam.transform.LookAt(new Vector3(0, -3, -24)); Shot(cam, Dir, "after_keepterrace_south_stair");
        Object.DestroyImmediate(cam.gameObject);
    }

    public static void DaisShots(Camera cam, string tag)
    {
        var c = new Vector3(0, 0.6f, 18.5f);
        foreach (var (n, p) in new[] { ("front", new Vector3(0, 7.5f, 7f)), ("east", new Vector3(13f, 7.5f, 16f)), ("west", new Vector3(-13f, 7.5f, 16f)), ("front_low", new Vector3(3f, 3.5f, 10.5f)), ("east_low", new Vector3(10f, 2.5f, 13f)), ("west_low", new Vector3(-10f, 2.5f, 13f)) })
        {
            cam.transform.position = p; cam.transform.LookAt(c); Shot(cam, Dir, $"{tag}_dais_{n}");
        }
    }

    static Camera NewCam()
    {
        var cam = new GameObject("ShotCamera").AddComponent<Camera>(); cam.fieldOfView = 55; cam.nearClipPlane = 0.1f; cam.farClipPlane = 600; cam.allowHDR = true;
        var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        SimulateParticles(6f);
        cam.transform.position = new Vector3(0, 10, -20); cam.transform.LookAt(Vector3.zero); WarmUp(cam, Dir);
        return cam;
    }

    /// Gate pieces for The Rounds (spec r31_rounds_spec section 4): sizes, pivots, and each piece's child meshes.
    public static void ProbeGates()
    {
        var lines = new List<string>(); var tmp = new GameObject("probe").transform;
        foreach (var p in new[] { DFA + "Building/SM_Bld_Gates_Cemetary_01", DFA + "Building/SM_Bld_Gates_Cemetary_02", DFA + "Building/SM_Bld_Fence_Pillar_Cemetary_01",
            DFA + "Building/SM_Bld_Fence_Cemetary_01", DFA + "Props/SM_Prop_Barricade_01", DFA + "Props/SM_Prop_Barricade_02", DFA + "Props/SM_Prop_Barricade_03", DFA + "Props/SM_Prop_Barricade_04",
            DFO + "Props/SM_Prop_Barricade_01", DFO + "Props/SM_Prop_Barricade_02", DFO + "Buildings/SM_Bld_Door_Large_01", DFO + "Buildings/SM_Bld_Door_Large_02", DFO + "Buildings/SM_Bld_Door_Large_03",
            DFO + "Buildings/SM_Bld_Wall_L_Gate_01", DFO + "Buildings/SM_Bld_Wall_L_Gate_02", DFO + "Buildings/SM_Bld_Wall_L_Gate_03",
            "Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Dwarf_Gate_01", "Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Dwarf_Gate_01_Bar", DFA + "Building/SM_Bld_Door_01", DFA + "Building/SM_Bld_Door_03" })
        {
            var go = Put(p, tmp, Vector3.zero, 0, 1, true, true);
            if (!go) { lines.Add(p + ": MISSING"); continue; }
            var b = BoundsOf(go);
            lines.Add($"{Path.GetFileName(p)}: size {b.size:F2} min {b.min:F2} max {b.max:F2}");
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) { var rb = mf.GetComponent<Renderer>().bounds; lines.Add($"    {mf.name} [{(mf.sharedMesh ? mf.sharedMesh.name : "-")}] local {mf.transform.localPosition:F2} bounds min {rb.min:F2} max {rb.max:F2}"); }
            Object.DestroyImmediate(go);
        }
        Object.DestroyImmediate(tmp.gameObject);
        Directory.CreateDirectory(Dir); File.WriteAllLines(Path.Combine(Dir, "probe_gates.txt"), lines);
    }

    public static void HeathSky()
    {
        HeathBuilder.Build();
        EditorSceneManager.OpenScene(HeathBuilder.ScenePath, OpenSceneMode.Single);
        var cam = NewCam();
        foreach (var yaw in new[] { 226f, 46f, 136f, 316f })
            foreach (var pitch in new[] { -12f, -35f })
            { cam.transform.position = new Vector3(20, 6, -20); cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0); Shot(cam, Dir, $"sky2_y{yaw:0}_p{-pitch:0}"); }
        Object.DestroyImmediate(cam.gameObject);
    }

    public static void RoundsCheck()
    {
        HeathBuilder.Build(); WorldRounds31.Patch();
        foreach (var sc in new[] { "Battle_GallowsHeath", "Battle_ColdHarrow", "Battle_VesperAbbey" })
        {
            EditorSceneManager.OpenScene(SceneDir + sc + ".unity", OpenSceneMode.Single);
            var bm = Object.FindAnyObjectByType<BattleMarkers>();
            var cam = NewCam(); bool v = sc.Contains("Vesper"); var mid = v ? new Vector3(0, 0, 6.5f) : Vector3.zero;
            RenderSettings.fog = false;
            cam.transform.position = mid + new Vector3(0, v ? 52f : 62f, v ? -42f : -58f); cam.transform.LookAt(mid); Shot(cam, Dir, $"rounds_{sc}_high");
            foreach (var g in new[] { bm.holdGateA, bm.holdGateB })
            {
                if (!g || !g.inside) continue;
                var f = g.inside.forward; cam.transform.position = g.inside.position + f * 9f + Vector3.up * 3.5f; cam.transform.LookAt(g.transform.position + Vector3.up * 1.6f);
                Shot(cam, Dir, $"rounds_{sc}_gate{g.id}");
            }
            Object.DestroyImmediate(cam.gameObject);
        }
    }
}
