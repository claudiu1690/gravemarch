using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static R35FieldKit;
using static WorldKit;
using Object = UnityEngine.Object;

/// Arena conversion 3 (2026-12-05): Blackfen stops being a march road and becomes an Arena (ArenaRimewatch's recipe).
/// The drowned fen: a round island of black peat inside the bog, crossed by a sunken causeway, drowned graves round it;
/// a half-sunk chapel to the north, the gibbet row and the bog dead at the corners, the fen and its dead trees beyond.
/// Pale bone and corpse-light against warm lanterns, cold moon over it all.
/// Build:  Tools\RunUnity.ps1 -Method ArenaBlackfen.Build      Shots: ArenaBlackfen.Shots (Logs/arena_blackfen/work)
public static partial class ArenaBlackfen
{
    const string Scene = "Battle_Blackfen";
    internal const string WorkDir = "Logs/arena_blackfen/work";
    const string Bld = DFA + "Building/", Props = DFA + "Props/", Env = DFA + "Environment/", Fx = DFA + "FX/";
    const string FBld = DFO + "Buildings/", FProps = DFO + "Props/", FEnv = DFO + "Environment/", FFx = DFO + "FX/";
    const string DRB = DR + "Buildings/", DRE = DR + "Environments/", DRW = DR + "Weapons/", DRP = DR + "Props/";
    const string GEN = "Assets/Synty/PolygonGeneric/Prefabs/";
    const string PFX = "Assets/Synty/PolygonParticleFX/Prefabs/";

    // Review only: a lineup of candidate pack pieces under plain light, to pick the fen kit by eye.
    public static void Lineup()
    {
        string[] names = (Environment.GetEnvironmentVariable("GM_LINEUP") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
        if (names.Length == 0) names = DefaultLineup;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("Lineup").transform;
        var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.2f; sun.transform.rotation = Quaternion.Euler(40, 150, 0);
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.45f);
        RenderSettings.fog = false; RenderSettings.skybox = null;
        var cam = new GameObject("Cam").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.2f, 0.2f, 0.22f); cam.orthographic = true;
        ShaderUtil.allowAsyncCompilation = false;
        string dir = Path.Combine(WorkDir, "lineup");
        Directory.CreateDirectory(dir);
        for (int page = 0; page * 7 < names.Length; page++)
        {
            foreach (Transform c in root.Cast<Transform>().ToArray()) Object.DestroyImmediate(c.gameObject);
            var batch = names.Skip(page * 7).Take(7).ToArray();
            for (int i = 0; i < batch.Length; i++)
            {
                var go = Put(batch[i], root, new Vector3(i * 6f, 0, 0), 160);
                if (go) { var bb = BoundsOf(go); float k = Mathf.Min(1f, 5f / Mathf.Max(bb.size.y, 0.01f), 5.4f / Mathf.Max(Mathf.Max(bb.size.x, bb.size.z), 0.01f)); FitHeight(go, bb.size.y * k); }
            }
            cam.orthographicSize = 11f; cam.transform.SetPositionAndRotation(new Vector3(18, 8, -40), Quaternion.Euler(8, 0, 0));
            cam.aspect = 16f / 9;
            Shot(cam, dir, "lineup_" + page);
            File.WriteAllLines(Path.Combine(dir, "lineup_" + page + ".txt"), batch.Select(Path.GetFileName));
        }
        Debug.Log("[ArenaBlackfen] lineup done, missing: " + string.Join(", ", missing));
    }

    static readonly string[] DefaultLineup =
    {
        SWE + "SM_Env_Tree_Swamp_01", SWE + "SM_Env_Tree_Swamp_02", SWE + "SM_Env_Tree_Swamp_03", SWE + "SM_Env_Tree_Swamp_04", SWE + "SM_Env_Tree_Mangrove_01", SWE + "SM_Env_Tree_Mangrove_02", SWE + "SM_Env_Tree_Dead_01",
        SWE + "SM_Env_Tree_Dead_02", Env + "SM_Env_Tree_Dead_01", Env + "SM_Env_Tree_Dead_03", Env + "SM_Env_Tree_Dead_04", DRE + "SM_Env_Tree_Dead_Windswept_01", SWE + "SM_Env_Swamp_Tree_Root_Preset_01", SWE + "Swamp_Tree_Root_03",
        SWE + "SM_Env_Reeds_01", SWE + "SM_Env_Reeds_02", SWE + "SM_Env_Toetoe_01", SWE + "SM_Env_SwampGrass_Group_01", SWE + "SM_Env_SwampGrass_Tall_01", SWE + "SM_Env_MossMound_01", SWE + "SM_Env_MossMound_02",
        SWE + "SM_Env_Swamp_Log_01", SWE + "SM_Env_Swamp_Log_02", SWE + "SM_Prop_Swamp_Log_03", SWE + "SM_Env_Rock_Swamp_01", SWE + "SM_Env_LillyPads_02", SWE + "SM_Env_Swamp_Scum_03", SWE + "SM_Env_Bush_Bramble_01",
        SWP + "SM_Prop_Jetty_01", SWP + "SM_Prop_Jetty_02", SWP + "SM_Prop_Jetty_Broken_01", SWP + "SM_Prop_Jetty_Broken_02", SWP + "SM_Prop_Jetty_Plank_01", SWP + "SM_Prop_Jetty_Support_01", SWP + "SM_Prop_Jetty_Stairs_01",
        SWP + "SM_Prop_Tombstone_01", SWP + "SM_Prop_Tombstone_02", SWP + "SM_Prop_Tombstone_03", SWP + "SM_Prop_Tombstone_04", SWP + "SM_Prop_CemeteryFence_01", SWP + "SM_Prop_CemeteryFence_02", SWP + "SM_Prop_Effigy_01",
        SWP + "SM_Prop_Bone_Pile_01", SWP + "SM_Prop_Bone_Pile_02", SWP + "SM_Prop_Bone_Ribcage_01", SWP + "SM_Prop_Swamp_Lantern_01", SWP + "SM_Prop_Swamp_Lantern_02", SWP + "SM_Prop_Canoe_01", SWP + "SM_Prop_Swamp_RitualPyre_01 (1)",
        SWE + "SM_Bld_Shack_Ruins_01", SWE + "SM_Bld_Shack_Swamp_01", Props + "SM_Prop_Gibbet_01", Props + "SM_Prop_Gibbet_01_Body_01", Props + "SM_Prop_Gibbet_01_Damaged_01", Props + "SM_Prop_Gallows_01_Body_01", Props + "SM_Prop_Crypt_01",
        Props + "SM_Prop_Crypt_02", Props + "SM_Prop_Tomb_01", Props + "SM_Prop_Tomb_02", Props + "SM_Prop_Tomb_Stone_02", Props + "SM_Prop_Tomb_Stone_05", Props + "SM_Prop_Tomb_Stone_06", Props + "SM_Prop_Skull_Pile_02",
        Props + "SM_Prop_Body_Skeleton_02", Props + "SM_Prop_Body_Skeleton_03", Props + "SM_Prop_Lantern_01", Props + "SM_Prop_Lantern_02", Props + "SM_Prop_Lamp_Hanging_01", Props + "SM_Prop_Cage_Large_01", Props + "SM_Prop_Noose_02",
        Bld + "SM_Bld_Ruin_01", Bld + "SM_Bld_Ruin_02", Bld + "SM_Bld_Ruin_03", Bld + "SM_Bld_Ruin_04", Bld + "SM_Bld_Ruin_05", Bld + "SM_Bld_Wall_Window_Tall_01", Bld + "SM_Bld_Wall_Ruin_03",
        FProps + "SM_Prop_Coffin_01_Damaged_01", FProps + "SM_Prop_Grave_01", FProps + "SM_Prop_Cage_Hanging_01", FProps + "SM_Prop_Skull_Hanging_01", FEnv + "SM_Env_Bush_Dead_02", FEnv + "SM_Env_Bones_03", Env + "SM_Env_Vine_Draped_02",
        Env + "SM_Env_Moss_02", Env + "SM_Env_Moss_04", DRE + "SM_Env_Bone_Rib_02", Props + "SM_Prop_Candle_Rack_01", FProps + "SM_Prop_Candle_Stand_02", Bld + "SM_Bld_Fence_Cemetary_01", Bld + "SM_Bld_Gates_Cemetary_01",
    };

    // ------------------------------------------------------------------ review renders (editor, game cameras)

    [MenuItem("Gravemarch/Arenas/Render Blackfen and references")]
    public static void Shots()
    {
        string pass = Environment.GetEnvironmentVariable("GM_ARENA_PASS");
        if (string.IsNullOrWhiteSpace(pass)) pass = "pass1";
        string scenes = Environment.GetEnvironmentVariable("GM_ARENA_SCENES");
        var list = string.IsNullOrWhiteSpace(scenes) ? new[] { Scene } : scenes.Split(',');
        bool old = ShaderUtil.allowAsyncCompilation;
        try
        {
            ShaderUtil.allowAsyncCompilation = false;
            foreach (var s in list) Review(s.Trim(), Path.Combine(WorkDir, pass));
        }
        finally { ShaderUtil.allowAsyncCompilation = old; }
    }

    /// One editor session: optional lineup, then reference renders.
    public static void Prep()
    {
        if (Environment.GetEnvironmentVariable("GM_DO_LINEUP") == "1") Lineup();
        Shots();
    }

    public static void BuildAndShots()
    {
        Build();
        Shots();
        DealCheck();
    }

    static void Review(string scene, string dir)
    {
        var sc = EditorSceneManager.OpenScene(SceneDir + scene + ".unity", OpenSceneMode.Single);
        var bm = sc.GetRootGameObjects().Select(g => g.GetComponent<BattleMarkers>()).FirstOrDefault(b => b);
        var temp = new GameObject("Review only") { hideFlags = HideFlags.DontSave };
        var owned = new List<Object>();
        try
        {
            var cam = Group(temp.transform, "Review camera").gameObject.AddComponent<Camera>();
            cam.tag = "MainCamera"; cam.allowHDR = true; cam.nearClipPlane = 0.1f; cam.farClipPlane = 620; cam.clearFlags = CameraClearFlags.Skybox;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            Vector3 c = bm ? bm.centre : Vector3.zero, start = bm && bm.heroStart ? bm.heroStart.position : c;
            float rad = bm ? bm.radius : 28f;
            var hero = Figure(temp.transform, Hex("BCA783"), 1.8f, owned);
            var foes = Enumerable.Range(0, 7).Select(i => Figure(temp.transform, Hex("5A3A30"), 1.9f, owned)).ToArray();
            SimulateParticles(6);
            WarmUp(cam, dir);
            string key = scene.Replace("Battle_", "");
            void Place(Vector3 p)
            {
                hero.position = p;
                for (int i = 0; i < foes.Length; i++)
                {
                    float a = i * 51f * Mathf.Deg2Rad;
                    foes[i].position = p + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (2.6f + (i % 3) * 1.4f);
                }
            }
            void High(string id, Vector3 p, Vector3 face)
            {
                Place(p);
                R35FieldShots.GamePose(cam, p, Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg, true);
                Shot(cam, dir, key + "_" + id);
            }
            void Look(string id, Vector3 eye, Vector3 at, float fov)
            {
                cam.fieldOfView = fov;
                cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
                Shot(cam, dir, key + "_" + id);
            }
            High("high_start", start, (c - start).sqrMagnitude > 1 ? (c - start).normalized : Vector3.forward);
            High("high_mid", c + Vector3.right * 3, Vector3.forward);
            High("high_edge_n", c + Vector3.forward * (rad - 4), Vector3.forward);
            High("high_edge_e_out", c + Vector3.right * (rad - 3), Vector3.right);
            High("high_edge_w_in", c + Vector3.left * (rad - 5), Vector3.right);
            High("high_corner", c + new Vector3(-17, 0, 17), new Vector3(-1, 0, 1).normalized);
            High("high_south", c + new Vector3(8, 0, -(rad - 4)), Vector3.back);
            if (scene == Scene) ArenaCinderwick.CameraCSweep(cam, c, rad, Place, id => Shot(cam, dir, key + "_" + id));
            Place(c + Vector3.forward * 200);
            Look("wide", c + new Vector3(-38, 34, -46), c + Vector3.forward * 4, 50);
            Look("wide_b", c + new Vector3(44, 26, 30), c + new Vector3(-6, 0, -4), 50);
            Look("third_n", start + new Vector3(0.4f, 1.6f, -5), start + new Vector3(0, 2.2f, 30), 60);
            Look("edge_low", c + new Vector3(18, 2.2f, 20), c + new Vector3(26, 2.5f, 34), 55);
            if (scene == Scene && bm && bm.kind == "Arena" && !bm.IsRoad) CloseShots(Look);
        }
        finally
        {
            Object.DestroyImmediate(temp);
            foreach (var o in owned) if (o) Object.DestroyImmediate(o);
        }
    }

    static Transform Figure(Transform parent, Color color, float height, List<Object> owned)
    {
        var t = Group(parent, "Figure");
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.transform.SetParent(t, false);
        Object.DestroyImmediate(body.GetComponent<Collider>());
        body.transform.localScale = new Vector3(height * 0.38f, height / 2, height * 0.38f);
        body.transform.localPosition = Vector3.up * (height / 2);
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        owned.Add(m);
        m.SetColor("_BaseColor", color);
        body.GetComponent<Renderer>().sharedMaterial = m;
        return t;
    }

    // Quick editor test: 300 dealt marches; every Fen territory fights on Battle_Blackfen, nothing else does, and
    // Rimewatch and Cinderwick still hold. Also lists seeds for the player proof.
    public static void DealCheck()
    {
        var deal = typeof(BattleMarkers).Assembly.GetType("Gravemarch.Core.MarchDeal");
        var m = deal.GetMethod("Deal", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        int total = 0;
        var own = new Dictionary<string, int>(); var wrong = new Dictionary<string, int>();
        var checks = new[] { (MarchLand.Field.Fen, "Blackfen"), (MarchLand.Field.Rime, "Rimewatch"), (MarchLand.Field.Cinderwick, "Cinderwick") };
        foreach (var (_, s) in checks) { own[s] = 0; wrong[s] = 0; }
        int vesperBorrow = 0;
        var fightSeeds = new List<int>(); var marchSeeds = new List<int>();
        for (int seed = 1; seed <= 300; seed++)
        {
            var map = new Dictionary<(int, int), (int field, string scene)>();
            foreach (var t in (System.Collections.IEnumerable)m.Invoke(null, new object[] { new System.Random(seed) }))
            {
                var ty = t.GetType();
                int field = (int)ty.GetField("field").GetValue(t);
                string scene = (string)ty.GetField("scene").GetValue(t);
                map[((int)ty.GetField("line").GetValue(t), (int)ty.GetField("slot").GetValue(t))] = (field, scene);
                total++;
                foreach (var (fd, s) in checks)
                {
                    bool mine = (MarchLand.Field)field == fd;
                    if (mine && scene == s) own[s]++;
                    else if (mine || scene == s) wrong[s]++;
                }
                if ((MarchLand.Field)field == MarchLand.Field.Vesper && (scene == "ColdHarrow" || scene == "GallowsHeath")) vesperBorrow++;
            }
            bool F4 = map.TryGetValue((4, 0), out var a) && (MarchLand.Field)a.field == MarchLand.Field.Fen;
            bool F1 = map.TryGetValue((1, 0), out var b) && (MarchLand.Field)b.field == MarchLand.Field.Fen;
            if (F4) fightSeeds.Add(seed);
            if (F1) marchSeeds.Add(seed);
        }
        Debug.Log($"[ArenaBlackfen] DealCheck: {total} territories; " + string.Join("; ", checks.Select(c => $"{c.Item2} {own[c.Item2]} own, {wrong[c.Item2]} wrong")) + $"; Vesper borrowing ColdHarrow/GallowsHeath {vesperBorrow}");
        Debug.Log("[ArenaBlackfen] seeds with Fen on line 4 slot 0 (-autotestStep 4 -marchside 0): " + string.Join(",", fightSeeds.Take(12)));
        Debug.Log("[ArenaBlackfen] seeds with Fen on line 1 slot 0 (fresh march, -marchpick 0): " + string.Join(",", marchSeeds.Take(12)));
        if (checks.Any(c => own[c.Item2] == 0 || wrong[c.Item2] != 0)) throw new InvalidOperationException("DealCheck failed");
        Debug.Log("[ArenaBlackfen] DealCheck PASS");
    }

    /// The proof player for this conversion (never Build/ or Build_previous/).
    public static void Player() => Gravemarch.CoreEditor.GMCoreBuild.BuildExe(false, "Builds/Player_arena_blackfen/Gravemarch.exe");
}
