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

/// Arena conversion 2 (2026-12-04): Rimewatch stops being a march road and becomes an Arena (ArenaCinderwick's recipe).
/// The frozen yard below the watch: packed snow over a frozen stream, an iced watchtower and curtain wall to the north,
/// the pass road to the south, the stream's two frozen channels east and west. Cold moonlight, warm braziers.
/// Build:  Tools\RunUnity.ps1 -Method ArenaRimewatch.Build      Shots: ArenaRimewatch.Shots (Logs/arena_rimewatch/work)
public static partial class ArenaRimewatch
{
    const string Scene = "Battle_Rimewatch";
    internal const string WorkDir = "Logs/arena_rimewatch/work";
    const string Bld = DFA + "Building/", Props = DFA + "Props/", Env = DFA + "Environment/", Fx = DFA + "FX/";
    const string FBld = DFO + "Buildings/", FProps = DFO + "Props/", FEnv = DFO + "Environment/", FFx = DFO + "FX/";
    const string DRB = DR + "Buildings/", DRE = DR + "Environments/", DRW = DR + "Weapons/", DRP = DR + "Props/";
    const string GEN = "Assets/Synty/PolygonGeneric/Prefabs/";
    const string PFX = "Assets/Synty/PolygonParticleFX/Prefabs/";

    // Review only: a lineup of candidate pack pieces under plain light, to pick the frozen-watch kit by eye.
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
        Debug.Log("[ArenaRimewatch] lineup done, missing: " + string.Join(", ", missing));
    }

    static readonly string[] DefaultLineup =
    {
        DRE + "SM_Env_Crystals_Cluster_Large_01", DRP + "SM_Prop_Crystal_Rock_A_01", DRP + "SM_Prop_Crystal_01", FProps + "SM_Prop_Crystal_01", DRE + "SM_Env_Rock_Round_03", DRE + "SM_Env_Rock_Medium_02", DRE + "SM_Env_Rock_Peak_01",
        FProps + "SM_Prop_Banner_01", FProps + "SM_Prop_Banner_02", FProps + "SM_Prop_Banner_03", FProps + "SM_Prop_Banner_04", FProps + "SM_Prop_Banner_05", DRP + "SM_Prop_Banner_01", DRP + "SM_Prop_Banner_03",
        DRP + "SM_Prop_Banner_05", DRP + "SM_Prop_Banner_Damaged_02", Props + "SM_Prop_Flag_Dark_01", Props + "SM_Prop_Flag_Light_01", Props + "SM_Prop_Flag_Hero_01", FProps + "SM_Prop_Flag_01", FProps + "SM_Prop_Flag_02",
        DRB + "SM_Bld_Camp_Tent_01", DRB + "SM_Bld_Camp_Tent_Round_01", FProps + "SM_Prop_Tent_01", FProps + "SM_Prop_Tent_02", DRP + "SM_Prop_Dwarf_Cart_01", Props + "SM_Prop_Wagon_01_Damaged_01", "Assets/Synty/PolygonMapsDwarfDungeon/Prefabs/SM_Prop_Cart_01",
        GEN + "Environment/SM_Gen_Env_Tree_Pine_01", GEN + "Environment/SM_Gen_Env_Tree_Pine_02", GEN + "Environment/SM_Gen_Env_Tree_Pine_03", FEnv + "SM_Env_Cliff_02", FEnv + "SM_Env_Cliff_Flat_02", GEN + "Environment/SM_Gen_Env_Cliff_02", GEN + "Environment/SM_Gen_Env_Rock_04",
        DRB + "SM_Bld_Ruin_Tower_Round_Tall_01", DRB + "SM_Bld_Ruin_Tower_01", FBld + "SM_Bld_Corner_Tower_01", FBld + "SM_Bld_Corner_Tower_03", FBld + "SM_Bld_Wall_L_Gate_01", FBld + "SM_Bld_Tower_Roof_01", DRB + "SM_Bld_Ruin_Wall_01",
        FProps + "SM_Prop_Corpse_01", FProps + "SM_Prop_Corpse_05", FProps + "SM_Prop_Corpse_Spike_01", Props + "SM_Prop_Body_Skeleton_01", DRP + "SM_Prop_DeadBody_Nomad_01", DRP + "SM_Prop_DeadBody_Dwarf_02", FProps + "SM_Prop_Corpse_Pile_01",
        FProps + "SM_Prop_Brazier_01", FProps + "SM_Prop_Brazier_03", FProps + "SM_Prop_Brazier_05", DRP + "SM_Prop_Dwarf_Brazier_01", DRP + "SM_Prop_Camp_Lantern_01", FProps + "SM_Prop_Torch_05", FProps + "SM_Prop_Statue_03",
        DRP + "SM_Prop_Dwarf_Weapon_Rack_01", DRW + "SM_Wep_Spear_03", FBld + "SM_Bld_Railing_Spikes_01", Bld + "SM_Bld_Fence_Cemetary_01", DRB + "SM_Bld_Ruin_Bridge_02", FBld + "SM_Bld_Bridge_L_Broken_01", DRP + "SM_Prop_Camp_FlagLine_02",
        DRB + "SM_Bld_Ruin_Pillar_Broken_01", DRB + "SM_Bld_Ruin_Arch_Broken_01", DRE + "SM_Env_Statue_Broken_02", FProps + "SM_Prop_Cage_02", FProps + "SM_Prop_Head_Spike_01", DRP + "SM_Prop_Hanging_Weapon_01", DRP + "SM_Prop_Dwarf_Weapon_Barrel_01",
    };

    // ------------------------------------------------------------------ review renders (editor, game cameras)

    [MenuItem("Gravemarch/Arenas/Render Rimewatch and references")]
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

    /// One editor session: optional lineup, reference renders, then the build and its renders.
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
            Place(c + Vector3.forward * 200);
            Look("wide", c + new Vector3(-38, 34, -46), c + Vector3.forward * 4, 50);
            Look("wide_b", c + new Vector3(44, 26, 30), c + new Vector3(-6, 0, -4), 50);
            Look("third_n", start + new Vector3(0.4f, 1.6f, -5), start + new Vector3(0, 2.2f, 30), 60);
            Look("edge_low", c + new Vector3(18, 2.2f, 20), c + new Vector3(26, 2.5f, 34), 55);
            if (scene == Scene) CloseShots(Look);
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

    // Quick editor test: 300 dealt marches; every Rime territory fights on Battle_Rimewatch, nothing else does, and
    // Cinderwick still holds. Also lists seeds for the player proof (Rime on line 5 slot 0; Rime first on line 6 slot 0).
    public static void DealCheck()
    {
        var deal = typeof(BattleMarkers).Assembly.GetType("Gravemarch.Core.MarchDeal");
        var m = deal.GetMethod("Deal", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        int own = 0, wrong = 0, total = 0, cwOwn = 0, cwWrong = 0;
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
                bool rime = (MarchLand.Field)field == MarchLand.Field.Rime;
                if (rime && scene == "Rimewatch") own++;
                else if (rime || scene == "Rimewatch") wrong++;
                bool cw = (MarchLand.Field)field == MarchLand.Field.Cinderwick;
                if (cw && scene == "Cinderwick") cwOwn++;
                else if (cw || scene == "Cinderwick") cwWrong++;
            }
            bool R4 = map.TryGetValue((4, 0), out var a) && (MarchLand.Field)a.field == MarchLand.Field.Rime;
            bool R5 = map.TryGetValue((5, 0), out var b) && (MarchLand.Field)b.field == MarchLand.Field.Rime;
            if (R4) fightSeeds.Add(seed);
            if (!R4 && R5) marchSeeds.Add(seed);
        }
        Debug.Log($"[ArenaRimewatch] DealCheck: {total} territories, {own} Rime on its own arena, {wrong} wrong; Cinderwick {cwOwn} own, {cwWrong} wrong");
        Debug.Log("[ArenaRimewatch] seeds with Rime on line 4 slot 0 (-autotestStep 4 -marchside 0): " + string.Join(",", fightSeeds.Take(12)));
        Debug.Log("[ArenaRimewatch] seeds with Rime on line 5 slot 0 but not line 4 slot 0 (-autotestStep 4, then -marchpick 0): " + string.Join(",", marchSeeds.Take(12)));
        if (own == 0 || wrong != 0 || cwOwn == 0 || cwWrong != 0) throw new InvalidOperationException("DealCheck failed");
        Debug.Log("[ArenaRimewatch] DealCheck PASS");
    }

    /// The proof player for this conversion (never Build/ or Build_previous/).
    public static void Player() => Gravemarch.CoreEditor.GMCoreBuild.BuildExe(false, "Builds/Player_arena_rimewatch/Gravemarch.exe");
}
