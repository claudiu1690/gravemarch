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

/// Arena conversion 5 (2026-12-05): Redwater Ford stops being a march road and becomes an Arena (ArenaVesper's recipe).
/// The frozen crossing: a wide, half-frozen river through a winter valley; the fight is on the ford itself, a broad bar
/// of shingle and walkable shore-ice across the river, cold black water running at the edges. The broken stone bridge
/// upstream (north), the mill and its frozen wheel, the toll house, the ferry barge locked in the ice, the drowned dead
/// frozen in it. Rust, bronze and brazier light give the place its name; the water is never red.
/// Build:  Tools\RunUnity.ps1 -Method ArenaFord.Build      Shots: ArenaFord.Shots (Logs/arena_ford/work)
public static partial class ArenaFord
{
    const string Scene = "Battle_RedwaterFord";
    internal const string WorkDir = "Logs/arena_ford/work";
    const string Bld = DFA + "Building/", Props = DFA + "Props/", Env = DFA + "Environment/", Fx = DFA + "FX/";
    const string FBld = DFO + "Buildings/", FProps = DFO + "Props/", FEnv = DFO + "Environment/", FFx = DFO + "FX/", FVeh = DFO + "Vehicles/";
    const string DRB = DR + "Buildings/", DRE = DR + "Environments/", DRW = DR + "Weapons/", DRP = DR + "Props/";
    const string GEN = "Assets/Synty/PolygonGeneric/Prefabs/";
    const string GENV = GEN + "Environment/";
    const string PFX = "Assets/Synty/PolygonParticleFX/Prefabs/";
    const string DD = "Assets/Synty/PolygonMapsDwarfDungeon/Prefabs/";

    // ------------------------------------------------------------------ review renders (editor, game cameras)

    [MenuItem("Gravemarch/Arenas/Render Redwater Ford and references")]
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

    // Quick editor test: 300 dealt marches. Every territory checked fights on its own field, nothing else does; Terrace
    // still borrows Keep Terrace; no dealt scene is a road. Also lists seeds for the player proofs.
    public static void DealCheck() => Deal("ArenaFord", MarchLand.Field.Ford);

    internal static void Deal(string tag, MarchLand.Field focus)
    {
        var deal = typeof(BattleMarkers).Assembly.GetType("Gravemarch.Core.MarchDeal");
        var m = deal.GetMethod("Deal", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
        int total = 0;
        var own = new Dictionary<string, int>(); var wrong = new Dictionary<string, int>();
        var checks = new List<(MarchLand.Field, string)> { (MarchLand.Field.Ford, "RedwaterFord"), (MarchLand.Field.Vesper, "VesperAbbey"), (MarchLand.Field.Fen, "Blackfen"), (MarchLand.Field.Rime, "Rimewatch"), (MarchLand.Field.Cinderwick, "Cinderwick"), (MarchLand.Field.Terrace, "KeepTerrace") };
        bool gateDone = File.Exists(SceneDir + "Battle_RedwaterGate.unity") && typeof(ArenaFord).Assembly.GetType("ArenaGate") != null;
        if (gateDone) checks.Add((MarchLand.Field.Gate, "RedwaterGate"));
        else checks.RemoveAll(c => c.Item2 == "KeepTerrace");   // Gate still borrows Keep Terrace until its own conversion
        // demon fields (2026-12-05): each new field fights on its own arena once its scene is built
        foreach (var (fd, s) in new[] { (MarchLand.Field.Ironmaw, "Ironmaw"), (MarchLand.Field.Thornwald, "Thornwald"), (MarchLand.Field.Ring, "ChainedRing") })
            if (File.Exists(SceneDir + "Battle_" + s + ".unity")) checks.Add((fd, s));
        foreach (var (_, s) in checks) { own[s] = 0; wrong[s] = 0; }
        var scenes = new HashSet<string>();
        var stepSeeds = new List<string>(); var marchSeeds = new List<int>();
        for (int seed = 1; seed <= 300; seed++)
        {
            var map = new Dictionary<(int, int), (int field, string scene)>();
            foreach (var t in (System.Collections.IEnumerable)m.Invoke(null, new object[] { new System.Random(seed) }))
            {
                var ty = t.GetType();
                int field = (int)ty.GetField("field").GetValue(t);
                string scene = (string)ty.GetField("scene").GetValue(t);
                map[((int)ty.GetField("line").GetValue(t), (int)ty.GetField("slot").GetValue(t))] = (field, scene);
                scenes.Add(scene);
                total++;
                foreach (var (fd, s) in checks)
                {
                    bool mine = (MarchLand.Field)field == fd;
                    if (mine && scene == s) own[s]++;
                    else if (mine || scene == s) wrong[s]++;
                }
            }
            foreach (var kv in map)
                if ((MarchLand.Field)kv.Value.field == focus && seed <= 20) stepSeeds.Add($"seed {seed}: line {kv.Key.Item1} slot {kv.Key.Item2}");
            if (map.TryGetValue((4, 0), out var a) && (MarchLand.Field)a.field == focus) marchSeeds.Add(seed);
        }
        var roads = new List<string>();
        foreach (var s in scenes)
        {
            string path = SceneDir + "Battle_" + s + ".unity";
            if (!File.Exists(path)) { roads.Add(s + " (missing)"); continue; }
            var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var bm = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BattleMarkers>(true)).FirstOrDefault();
            if (!bm || bm.IsRoad || bm.kind == "March") roads.Add($"{s} ({(bm ? bm.kind : "no markers")})");
        }
        Debug.Log($"[{tag}] DealCheck: {total} territories over {scenes.Count} scenes; " + string.Join("; ", checks.Select(c => $"{c.Item2} {own[c.Item2]} own, {wrong[c.Item2]} wrong")));
        Debug.Log($"[{tag}] dealt scenes: " + string.Join(", ", scenes.OrderBy(x => x)) + (roads.Count > 0 ? "; ROADS: " + string.Join(", ", roads) : "; no roads"));
        Debug.Log($"[{tag}] {focus} placements (seeds 1-20): " + string.Join("; ", stepSeeds));
        Debug.Log($"[{tag}] seeds with {focus} on line 4 slot 0 (fresh march, -marchpick 0 -battles 4): " + string.Join(",", marchSeeds.Take(12)));
        if (checks.Any(c => own[c.Item2] == 0 || wrong[c.Item2] != 0) || roads.Count > 0) throw new InvalidOperationException("DealCheck failed");
        Debug.Log($"[{tag}] DealCheck PASS" + (gateDone ? "" : " (Gate not converted yet: not checked)"));
    }

    /// The proof player for both conversions (never Build/ or Build_previous/).
    public static void Player() => Gravemarch.CoreEditor.GMCoreBuild.BuildExe(false, "Builds/Player_arena_ford/Gravemarch.exe");
}
