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

/// Arena conversion 4 (2026-12-05): Vesper Abbey stops being a march road and becomes an Arena (ArenaBlackfen's recipe).
/// The desecrated abbey at vespers: the fight is on the roofless nave's broken paving; the chancel with its altar and the
/// broken rose wall to the north, the fallen bell tower, the overgrown cloister, the ossuary and the tombs at the corners,
/// the graveyard beyond the walls. Warm candle and brazier light on pale stone under a deep dusk; cold corpse-light.
/// Build:  Tools\RunUnity.ps1 -Method ArenaVesper.Build      Shots: ArenaVesper.Shots (Logs/arena_vesper/work)
public static partial class ArenaVesper
{
    const string Scene = "Battle_VesperAbbey";
    internal const string WorkDir = "Logs/arena_vesper/work";
    const string Bld = DFA + "Building/", Props = DFA + "Props/", Env = DFA + "Environment/", Fx = DFA + "FX/";
    const string FBld = DFO + "Buildings/", FProps = DFO + "Props/", FEnv = DFO + "Environment/", FFx = DFO + "FX/";
    const string DRB = DR + "Buildings/", DRE = DR + "Environments/", DRP = DR + "Props/";
    const string GEN = "Assets/Synty/PolygonGeneric/Prefabs/";
    const string GENV = GEN + "Environment/";
    const string PFX = "Assets/Synty/PolygonParticleFX/Prefabs/";

    // Review only: a lineup of candidate pack pieces under plain light, to pick the abbey kit by eye.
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
        Debug.Log("[ArenaVesper] lineup done, missing: " + string.Join(", ", missing));
    }

    static readonly string[] DefaultLineup =
    {
        Bld + "SM_Bld_Wall_Window_Huge_01", Bld + "SM_Bld_Wall_Window_Huge_02", Bld + "SM_Bld_Wall_Window_Huge_Cropped_01", Bld + "SM_Bld_Wall_Window_Tall_Double_01", Bld + "SM_Bld_Wall_Window_Tall_02", Bld + "SM_Bld_Wall_Archway_01", Bld + "SM_Bld_Wall_Archway_02",
        Bld + "SM_Bld_Wall_Ruin_01", Bld + "SM_Bld_Wall_Ruin_02", Bld + "SM_Bld_Wall_Ruin_03", Bld + "SM_Bld_Wall_Ruin_04", Bld + "SM_Bld_Wall_Ruin_05", Bld + "SM_Bld_Wall_Ruin_06", Bld + "SM_Bld_Wall_Ruin_07",
        Bld + "SM_Bld_Wall_Ruin_End_01", Bld + "SM_Bld_Wall_Door_Ruin_01", Bld + "SM_Bld_Buttress_Pillar_01", Bld + "SM_Bld_Pillar_01", Bld + "SM_Bld_Pillar_03", Bld + "SM_Bld_Pillar_05", Bld + "SM_Bld_Roof_Ruin_Straight_01",
        DRB + "SM_Bld_Ruin_Arch_01", DRB + "SM_Bld_Ruin_Arch_Broken_01", DRB + "SM_Bld_Ruin_Pillar_01", DRB + "SM_Bld_Ruin_Pillar_Arch_01", DRB + "SM_Bld_Ruin_Pillar_Arch_Broken_01", DRB + "SM_Bld_Ruin_Pillar_Arches_Round_01", DRB + "SM_Bld_Ruin_Pillar_Round_01",
        DRB + "SM_Bld_Ruin_Pillar_Broken_01", DRB + "SM_Bld_Ruin_Pillar_Broken_02", DRB + "SM_Bld_Ruin_Pillar_Broken_03", DRB + "SM_Bld_Ruin_Tower_Broken_01", DRB + "SM_Bld_Ruin_Tower_Round_Broken_01", DRB + "SM_Bld_Ruin_Wall_01", DRB + "SM_Bld_Ruin_Wall_Broken_01",
        DRB + "SM_Bld_Ruin_Tiles_01", DRB + "SM_Bld_Ruin_Tiles_02", DRB + "SM_Bld_Ruin_Tiles_03", DRB + "SM_Bld_Ruin_Tiles_04", FBld + "SM_Bld_Wall_Arch_01", FBld + "SM_Bld_Wall_Rubble_Flat_01", FBld + "SM_Bld_Floor_Tile_01",
        Props + "SM_Prop_Altar_Table_01", FProps + "SM_Prop_Altar_01", Props + "SM_Prop_Bell_Large_01", Props + "SM_Prop_Bell_01", Props + "SM_Prop_Pew_01_Damaged_01", Props + "SM_Prop_Pew_Large_01_Damaged_01", Props + "SM_Prop_Pew_Large_01_Damaged_02",
        Props + "SM_Prop_Pew_Large_01_Damaged_03", Props + "SM_Prop_Candelabra_01", Props + "SM_Prop_Candelabra_02", Props + "SM_Prop_Candelabra_03", Props + "SM_Prop_Candelabra_Small_01", Props + "SM_Prop_Candle_Rack_01", Props + "SM_Prop_Chandelier_01_Damaged_01",
        Props + "SM_Prop_Statue_People_01", Props + "SM_Prop_Statue_People_02", Props + "SM_Prop_Statue_People_03", Props + "SM_Prop_Statue_People_Damaged_01", Props + "SM_Prop_Statue_People_Damaged_02", Props + "SM_Prop_Statue_01", Props + "SM_Prop_Gargoyle_Statue_01",
        Props + "SM_Prop_Tomb_01", Props + "SM_Prop_Tomb_02", Props + "SM_Prop_Crypt_02", FProps + "SM_Prop_Tomb_Blanket_01", FProps + "SM_Prop_Coffin_01", FProps + "SM_Prop_Lectern_01", FProps + "SM_Prop_Statue_03_Damaged_01",
        FProps + "SM_Prop_Statue_01_Damaged_01", FProps + "SM_Prop_Statue_04_Damaged_01", FProps + "SM_Prop_Brazier_02", FProps + "SM_Prop_Brazier_03", FProps + "SM_Prop_Brazier_05", Props + "SM_Prop_Brazier_01", FProps + "SM_Prop_Candle_Stand_01",
        FEnv + "SM_Env_Ruin_01", FEnv + "SM_Env_Ruin_02", FEnv + "SM_Env_Ruin_03", FEnv + "SM_Env_Ruin_04", FEnv + "SM_Env_Ruin_05", FEnv + "SM_Env_Rubble_Pile_01", FEnv + "SM_Env_Rubble_Pile_02",
        FEnv + "SM_Env_Rubble_Pile_03", FEnv + "SM_Env_Rubble_Brick_01", FEnv + "SM_Env_Rubble_Brick_03", Props + "SM_Prop_Skull_Pile_01", Props + "SM_Prop_Skull_Pile_03", Props + "SM_Prop_Bone_Pile_01", FEnv + "SM_Env_Bones_05",
        Env + "SM_Env_Moss_01", Env + "SM_Env_Moss_03", Env + "SM_Env_Moss_05", Env + "SM_Env_Vine_Draped_01", Env + "SM_Env_Vine_Pillar_01", Env + "SM_Env_Ground_Grass_01", Env + "SM_Env_Plant_Grass_Patch_01",
        GENV + "SM_Gen_Env_Ivy_Draped_01", GENV + "SM_Gen_Env_Ivy_03", GENV + "SM_Gen_Env_Grass_Tall_01", GENV + "SM_Gen_Env_Ground_Grass_01", GENV + "SM_Gen_Env_Leaves_Pile_01", GENV + "SM_Gen_Env_Bush_01", GENV + "SM_Gen_Env_Rock_Pebbles_01",
        GENV + "SM_Gen_Env_Grass_03", GENV + "SM_Gen_Env_Leaves_01", GENV + "SM_Gen_Env_Fern_01", GENV + "SM_Gen_Env_Mushroom_01", Bld + "SM_Bld_Fence_Cemetary_01", Bld + "SM_Bld_Gates_Cemetary_01", Props + "SM_Prop_Crypt_01",
    };

    // ------------------------------------------------------------------ review renders (editor, game cameras)

    [MenuItem("Gravemarch/Arenas/Render Vesper Abbey and references")]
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

    // Quick editor test: 300 dealt marches; every Vesper territory fights on Battle_VesperAbbey, nothing else does, and
    // Blackfen, Rimewatch and Cinderwick still hold. Also lists seeds for the player proof.
    public static void DealCheck()
    {
        var deal = typeof(BattleMarkers).Assembly.GetType("Gravemarch.Core.MarchDeal");
        var m = deal.GetMethod("Deal", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        int total = 0;
        var own = new Dictionary<string, int>(); var wrong = new Dictionary<string, int>();
        var checks = new[] { (MarchLand.Field.Vesper, "VesperAbbey"), (MarchLand.Field.Fen, "Blackfen"), (MarchLand.Field.Rime, "Rimewatch"), (MarchLand.Field.Cinderwick, "Cinderwick") };
        foreach (var (_, s) in checks) { own[s] = 0; wrong[s] = 0; }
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
            }
            if (map.TryGetValue((4, 1), out var a) && (MarchLand.Field)a.field == MarchLand.Field.Vesper) fightSeeds.Add(seed);
            if (map.TryGetValue((2, 1), out var b) && (MarchLand.Field)b.field == MarchLand.Field.Vesper) marchSeeds.Add(seed);
        }
        Debug.Log($"[ArenaVesper] DealCheck: {total} territories; " + string.Join("; ", checks.Select(c => $"{c.Item2} {own[c.Item2]} own, {wrong[c.Item2]} wrong")));
        Debug.Log("[ArenaVesper] seeds with Vesper on line 4 slot 1 (-autotestStep 4 -marchside 1): " + string.Join(",", fightSeeds.Take(12)));
        Debug.Log("[ArenaVesper] seeds with Vesper on line 2 slot 1 (fresh march, -marchpick 1): " + string.Join(",", marchSeeds.Take(12)));
        if (checks.Any(c => own[c.Item2] == 0 || wrong[c.Item2] != 0)) throw new InvalidOperationException("DealCheck failed");
        Debug.Log("[ArenaVesper] DealCheck PASS");
    }

    /// The proof player for this conversion (never Build/ or Build_previous/).
    public static void Player() => Gravemarch.CoreEditor.GMCoreBuild.BuildExe(false, "Builds/Player_arena_vesper/Gravemarch.exe");
}
