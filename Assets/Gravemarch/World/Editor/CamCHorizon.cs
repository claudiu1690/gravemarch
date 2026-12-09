using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Camera C dressing (5 Dec, roadmap: "sky, fog and field-edge dressing, since C shows the horizon").
// Audit (Logs/camc, player stills): camera C (pitch 37.5, FOV 58, 14-18 m) never shows the sky: the top of the frame is
// 8.5 degrees below level, so the view ends on ground 70-115 m from the arena middle. The six converted arenas
// (ArenaX builders) already finish that ground and are left alone. The older fields had near-black fog that turned the
// far ground into a void (Cinder Seat, Keep Terrace, Cold Harrow), mauve fog or ambient (Gallows Heath, Cinder Seat), and bare ground past Scorchmoor's wall. This one pass fixes those in place, like
// R40Edges (none of these fields is owned by an arena builder): per-field fog / ambient / reflection values and a
// render-only backdrop ring "CamC_Backdrop" of owned Synty pieces past the rim (no colliders, no shadows, layer 2).
// Rerunnable: the ring is deleted and rebuilt, the light values are absolute. A rebuild of a field by its old builder
// drops this pass; run CamCHorizon.Apply again after it.
// Player(): the debug proof player Builds/Player_camc (never Build/), with AutoPilotCamC (-camc all).
public static partial class CamCHorizon
{
    public const string Root = "CamC_Backdrop";
    public static void Player() => Gravemarch.CoreEditor.GMCoreBuild.BuildExe(false, "Builds/Player_camc/Gravemarch.exe", true, false);

    /// The one Unity run: apply the pass, then build the proof player.
    public static void ApplyAndPlayer() { Apply(); Player(); }

    /// Follow-up (5 Dec, owner "fix"): Pale Keep's floor textures, then the pass, then the proof player, in one run.
    public static void FollowUpAndPlayer() { Gravemarch.WorldEditor.R36Hall.RepaintFloor(); Apply(); Player(); }

    sealed class Look
    {
        public Color? fog, ambientSky, ambientEquator;
        public float? reflection, fogDensity;
        public Color? splitShadows;                       // the field Volume's SplitToning shadow tint
        public Dictionary<string, Color> lightColours;    // directional lights by name
        public bool emberUnderFar;                        // dim ember lights at the foot of the dark masses past the rim
        public bool gallowsRock;                          // replace the black flat-topped rock by the arena middle
        public string[] ring;     // backdrop palette (null = no ring)
        public int count; public float rMin, rMax, hMin, hMax;
    }

    const string DFAEnv = WorldKit.DFA + "Environment/SM_Env_";
    const string DFOEnv = WorldKit.DFO + "Environment/SM_Env_";

    static readonly Dictionary<string, Look> Looks = new()
    {
        // ember haze instead of a black void past the lava; the mauve ambient (B over R) made the bricks read magenta
        // follow-up: the bricks read purple-maroon. Causes: the grade's blue-violet shadow tint (SplitToning shadows
        // 0.17/0.18/0.39), a blue moon (0.5/0.6/1.0) and a pink ember fill (0.68/0.3/0.22) on red brick. Now warm shadows,
        // a pale moon and an orange fill; dim ember lights at the foot of the far basalt so the void past the lava reads.
        ["CinderSeat"] = new Look { fog = C(0.22f, 0.11f, 0.05f), fogDensity = 0.013f, ambientSky = C(0.12f, 0.10f, 0.08f), ambientEquator = C(0.15f, 0.11f, 0.08f), reflection = 0.2f,
            splitShadows = C(0.50f, 0.43f, 0.37f), lightColours = new() { ["Moon"] = C(0.70f, 0.67f, 0.62f), ["Ember fill"] = C(0.78f, 0.42f, 0.18f) }, emberUnderFar = true },
        // night-blue haze over the drop below the terrace instead of black
        ["KeepTerrace"] = new Look { fog = C(0.09f, 0.14f, 0.23f) },
        // Pale Keep (follow-up, owner cleared R36HallFloor): the floor and runner textures are repainted slate and navy by
        // R36Hall.RepaintFloor; here only the grade's blue-violet shadow tint (0.16/0.21/0.38) is cooled to a neutral slate.
        ["PaleKeep"] = new Look { splitShadows = C(0.42f, 0.46f, 0.49f) },
        ["ColdHarrow"] = new Look { fog = C(0.12f, 0.19f, 0.25f) },
        // the mauve dusk fog (B over R and G) is purple; a warm dusk haze matches the field's amber light
        ["GallowsHeath"] = new Look { fog = C(0.21f, 0.17f, 0.13f), ambientEquator = C(0.22f, 0.21f, 0.19f), gallowsRock = true },
        // bare flat ground past the low wall: burnt moor rocks, basalt and dead trees, irregular, past the rim only
        ["Scorchmoor"] = new Look
        {
            ring = new[] { DFAEnv + "Rock_01", DFAEnv + "Rock_02", DFAEnv + "Rock_03", DFAEnv + "Rock_Cliff_01", DFAEnv + "Rock_Cliff_02",
                DFAEnv + "Rock_Cliff_03", DFAEnv + "Cliff_Basalt_01", DFAEnv + "Cliff_Basalt_03", DFAEnv + "Tree_Dead_01", DFAEnv + "Tree_Dead_02",
                DFAEnv + "Tree_Dead_03", DFAEnv + "Tree_Dead_04", DFOEnv + "Rubble_Pile_01", DFOEnv + "Rubble_Pile_02" },
            count = 60, rMin = 6f, rMax = 40f, hMin = 2.5f, hMax = 8f
        },
        // demon fields (2026-12-05, docs/briefs/demon_fields_and_roster.md A.1-A.3): each builder sets its own night; this
        // pass repeats the far fog / ambient / reflection and adds the backdrop ring well past the builders' own dressing
        ["Ironmaw"] = new Look { fog = C(0.18f, 0.133f, 0.086f), ambientSky = C(0.227f, 0.188f, 0.141f), ambientEquator = C(0.267f, 0.212f, 0.165f), reflection = 0.2f,
            ring = new[] { DRE + "Rock_Cliff_01", DRE + "Rock_Cliff_02", DRE + "Rock_Cliff_03", DRE + "Rock_Peak_01", DRE + "Rock_Peak_02", DRE + "Ore_Pile_01", DRE + "Ore_Pile_02" },
            count = 46, rMin = 15f, rMax = 46f, hMin = 5f, hMax = 15f },
        ["Thornwald"] = new Look { fog = C(0.165f, 0.102f, 0.063f), ambientSky = C(0.18f, 0.149f, 0.125f), ambientEquator = C(0.212f, 0.149f, 0.102f), reflection = 0.15f,
            ring = new[] { SWP + "Tree_Mangrove_01", SWP + "Tree_Mangrove_02", SWP + "Tree_Mangrove_03", DFAEnv + "Tree_Dead_01", DFAEnv + "Tree_Dead_02",
                DFAEnv + "Tree_Dead_03", DFAEnv + "Tree_Dead_04", SWP + "Swamp_Tree_Root_Preset_01", SWP + "Swamp_Tree_Root_Preset_02" },
            count = 70, rMin = 15f, rMax = 42f, hMin = 5f, hMax = 10f },
        ["ChainedRing"] = new Look { fog = C(0.055f, 0.102f, 0.118f), ambientSky = C(0.118f, 0.157f, 0.204f), ambientEquator = C(0.094f, 0.133f, 0.188f), reflection = 0.25f,
            ring = new[] { DRE + "Rock_Cliff_01", DRE + "Rock_Cliff_02", DRE + "Rock_Cliff_03", DRE + "Rock_Peak_01", DRE + "Rock_Peak_02", DRE + "Rock_Cliff_Arch_01" },
            count = 46, rMin = 15f, rMax = 46f, hMin = 5f, hMax = 15f },
    };
    const string DRE = "Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_";
    const string SWP = "Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Prefabs/SM_Env_";

    /// Only the named fields (comma list of keys, e.g. "Ironmaw,Thornwald,ChainedRing"), for a builder's own session.
    public static void ApplyOnly(string keys)
    {
        var want = new HashSet<string>(keys.Split(',').Select(k => k.Trim()));
        Apply(want);
    }
    static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

    [MenuItem("Gravemarch/Camera C/Apply horizon pass")]
    public static void Apply() => Apply(null);

    static void Apply(HashSet<string> only)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("edit mode only");
        foreach (var kv in Looks)
        {
            if (only != null && !only.Contains(kv.Key)) continue;
            string path = WorldKit.SceneDir + "Battle_" + kv.Key + ".unity";
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var look = kv.Value;
            string was = $"fog {RenderSettings.fogColor} sky {RenderSettings.ambientSkyColor} equator {RenderSettings.ambientEquatorColor} refl {RenderSettings.reflectionIntensity:F2}";
            if (look.fog is Color f) RenderSettings.fogColor = f;
            if (look.ambientSky is Color s) RenderSettings.ambientSkyColor = s;
            if (look.ambientEquator is Color e) RenderSettings.ambientEquatorColor = e;
            if (look.reflection is float r) RenderSettings.reflectionIntensity = r;
            if (look.fogDensity is float d) RenderSettings.fogDensity = d;
            foreach (var old in scene.GetRootGameObjects().Where(o => o.name == Root)) Object.DestroyImmediate(old);
            int placed = look.ring != null ? Ring(scene, kv.Key, look) : 0;
            if (look.splitShadows is Color sh) Grade(scene, kv.Key, sh);
            if (look.lightColours != null)
                foreach (var l in scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Light>(true)))
                    if (l.type == LightType.Directional && look.lightColours.TryGetValue(l.name, out var lc)) { Debug.Log($"[CamC] {kv.Key} light {l.name}: {l.color} -> {lc}"); l.color = lc; }
            if (look.emberUnderFar) Embers(scene, kv.Key);
            if (look.gallowsRock) GallowsRock(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(path);
            Debug.Log($"[CamC] applied {kv.Key}: was {was}; now fog {RenderSettings.fogColor} sky {RenderSettings.ambientSkyColor} equator {RenderSettings.ambientEquatorColor} refl {RenderSettings.reflectionIntensity:F2}; backdrop pieces {placed}");
        }
        if (WorldKit.missing.Count > 0) throw new InvalidDataException("[CamC] missing prefabs: " + string.Join(", ", WorldKit.missing));
    }

    // A ring of owned pieces from past the court's corner outward, set on the visible ground (never floating, never on
    // the floor). Irregular radius, yaw, scale and kind, so no rows of the same shape.
    static int Ring(Scene scene, string field, Look look)
    {
        var markers = scene.GetRootGameObjects().Select(o => o.GetComponent<BattleMarkers>()).First(m => m);
        Vector3 c = markers.centre;
        Vector2 hx = markers.halfExtents;
        float rim = Mathf.Max(hx.x, hx.y);   // the court's side; the band starts just past the wall (camera C's view ends ~70 m out)
        var root = new GameObject(Root).transform;
        SceneManager.MoveGameObjectToScene(root.gameObject, scene);
        // temporary colliders on the broad, flat visible ground meshes (as R40Edges does), removed before saving
        var probes = new HashSet<Collider>(); var temps = new List<GameObject>();
        try
        {
            foreach (var mr in scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<MeshRenderer>()))
            {
                var b = mr.bounds; var mf = mr.GetComponent<MeshFilter>();
                if (!mr.enabled || !mf || !mf.sharedMesh || b.size.x < 40f || b.size.z < 40f || b.size.y > 0.25f * Mathf.Min(b.size.x, b.size.z)) continue;
                var go = new GameObject("CamC ground probe") { hideFlags = HideFlags.HideAndDontSave };
                go.transform.SetParent(mr.transform, false);
                var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh;
                probes.Add(mc); temps.Add(go);
            }
            Physics.SyncTransforms();
            var rng = new System.Random(20261205 ^ field.Length * 7919);
            float Rand(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
            int placed = 0, missed = 0;
            var taken = new List<(Vector2 p, float r)>();
            for (int i = 0; i < look.count * 4 && placed < look.count; i++)
            {
                float deg = Rand(0, 360), dist = rim + look.rMin + Mathf.Pow(Rand(0, 1), 0.8f) * (look.rMax - look.rMin);
                var p = c + Quaternion.Euler(0, deg, 0) * Vector3.forward * dist;
                float h = Mathf.Lerp(look.hMin, look.hMax, Mathf.InverseLerp(look.rMin, look.rMax, dist - rim)) * Rand(0.7f, 1.2f);
                float spacing = h * 0.9f;
                var off = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.z - c.z));   // keep 5 m clear of the cut-square court
                if (off.x < hx.x + 5f && off.y < hx.y + 5f && off.x + off.y < hx.x + hx.y - 8f + 7f) continue;
                if (taken.Any(t => (t.p - new Vector2(p.x, p.z)).magnitude < Mathf.Max(spacing, t.r))) continue;
                var hits = Physics.RaycastAll(new Vector3(p.x, 200f, p.z), Vector3.down, 400f).Where(x => probes.Contains(x.collider)).ToArray();
                if (hits.Length == 0) { missed++; continue; }
                float y = hits.Max(x => x.point.y);
                var go = WorldKit.Put(look.ring[rng.Next(look.ring.Length)], root, new Vector3(p.x, y - 0.25f, p.z), Rand(0, 360), 1f, false);
                if (!go) continue;
                WorldKit.FitHeight(go, h);
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
                taken.Add((new Vector2(p.x, p.z), spacing));
                placed++;
            }
            Debug.Log($"[CamC] ring {field}: court side {rim:F0} m, band {rim + look.rMin:F0}-{rim + look.rMax:F0} m, placed {placed}, no ground under {missed}");
            return placed;
        }
        finally { foreach (var t in temps) if (t) Object.DestroyImmediate(t); }
    }

    static void Grade(Scene scene, string field, Color shadows)
    {
        foreach (var v in scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Volume>(true)))
        {
            var profile = v.sharedProfile;
            if (!profile || !profile.TryGet<SplitToning>(out var split)) continue;
            Debug.Log($"[CamC] {field} grade {profile.name}: split shadows {split.shadows.value} -> {shadows}");
            split.shadows.Override(shadows);
            EditorUtility.SetDirty(split); EditorUtility.SetDirty(profile);
        }
        AssetDatabase.SaveAssets();
    }

    // A few dim ember point lights (no shadows) at the foot of the tall dark masses past the rim, one per 45-degree sector,
    // so the basalt shapes read against the dark instead of a black void. Kept 8+ m past the court so the floor isn't lit.
    static void Embers(Scene scene, string field)
    {
        var m = scene.GetRootGameObjects().Select(o => o.GetComponent<BattleMarkers>()).First(x => x);
        float side = Mathf.Max(m.halfExtents.x, m.halfExtents.y);
        var root = scene.GetRootGameObjects().FirstOrDefault(o => o.name == Root)?.transform;
        if (!root) { root = new GameObject(Root).transform; SceneManager.MoveGameObjectToScene(root.gameObject, scene); }
        var tall = scene.GetRootGameObjects().Where(o => o.name != Root).SelectMany(o => o.GetComponentsInChildren<MeshRenderer>())
            .Where(r => r.enabled && r.bounds.size.y > 3f && r.bounds.size.y < 40f && Mathf.Max(r.bounds.size.x, r.bounds.size.z) < 30f)
            .Select(r => (r, d: new Vector2(r.bounds.center.x - m.centre.x, r.bounds.center.z - m.centre.z)))
            .Where(x => x.d.magnitude > side + 10f && x.d.magnitude < side + 45f).ToList();
        int n = 0;
        for (int sector = 0; sector < 8; sector++)
        {
            var pick = tall.Where(x => Mathf.FloorToInt(Mathf.Repeat(Mathf.Atan2(x.d.x, x.d.y) * Mathf.Rad2Deg, 360f) / 45f) == sector)
                .OrderBy(x => x.d.magnitude).Select(x => x.r).FirstOrDefault();
            if (!pick) continue;
            var b = pick.bounds; var toCentre = new Vector3(m.centre.x - b.center.x, 0, m.centre.z - b.center.z).normalized;
            var p = new Vector3(b.center.x, b.min.y + 0.9f, b.center.z) + toCentre * (Mathf.Min(b.extents.x, b.extents.z) + 0.6f);
            if (new Vector2(p.x - m.centre.x, p.z - m.centre.z).magnitude < side + 8f) continue;
            var go = new GameObject("Ember at the basalt foot") { layer = 2 };
            go.transform.SetParent(root, false); go.transform.position = p;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = C(1f, 0.45f, 0.16f); l.intensity = 5f; l.range = 9f; l.shadows = LightShadows.None;
            n++;
            Debug.Log($"[CamC] {field} ember {n} at {p:F1} under {pick.name} ({b.size:F1})");
        }
    }

    // Gallows Heath (owner: "a plain black box next to the hero's start"): Dressing/SM_Env_Rock_01 at (-3.5, 1.8, -0.6),
    // 1.9 x 0.9 x 2.8 m and flat-topped, reads as an untextured black block in camera C. Replaced by an owned Dark
    // Fortress grave (textured mound and headstone) on the same spot and heading.
    static void GallowsRock(Scene scene)
    {
        var rock = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<MeshRenderer>(true))
            .FirstOrDefault(r => r.name.StartsWith("SM_Env_Rock_01") && new Vector2(r.bounds.center.x + 3.5f, r.bounds.center.z + 0.6f).magnitude < 1.5f);
        if (!rock) { Debug.Log("[CamC] GallowsHeath rock already replaced"); return; }
        var b = rock.bounds; var parent = rock.transform.parent; float yaw = rock.transform.eulerAngles.y;
        bool collider = rock.GetComponentInChildren<Collider>();
        Object.DestroyImmediate(rock.gameObject);
        var grave = WorldKit.Put(WorldKit.DFO + "Props/SM_Prop_Grave_01", parent, new Vector3(b.center.x, b.min.y, b.center.z), yaw, 1f, true);
        if (!grave) throw new InvalidDataException("[CamC] missing SM_Prop_Grave_01");
        grave.name = "SM_Prop_Grave_01 (was the black rock)";
        WorldKit.FitHeight(grave, 1.0f);
        Debug.Log($"[CamC] GallowsHeath rock {b.size:F2} at {b.center:F1} (collider {collider}) replaced by grave {WorldKit.BoundsOf(grave).size:F2}");
    }
}
