using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    public static class VariantsHarrowFenVesper
    {
        const string Fantasy = WorldKit.DFA + "Building/";
        const string Props = WorldKit.DFA + "Props/";
        const string Fortress = WorldKit.DFO + "Buildings/";
        const string FortressGround = WorldKit.DFO + "Environment/";
        const string FortressProps = WorldKit.DFO + "Props/";
        const string Swamp = WorldKit.SWE;
        const string Jetty = WorldKit.SWP;
        const string Ruins = "Assets/Synty/PolygonDungeonRealms/Prefabs/Buildings/";
        const string Rib = "Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Bone_Rib_01";
        const string RootName = "Variants";
        const string ColdHarrow = "Battle_ColdHarrow";
        const string Blackfen = "Battle_Blackfen";
        const string VesperAbbey = "Battle_VesperAbbey";

        static readonly (string scene, string[] provinces)[] Arenas =
        {
            (ColdHarrow, new[] { "Cold Harrow", "Marrowgate", "Graven Hollow" }),
            (Blackfen, new[] { "Blackfen", "Mirewake" }),
            (VesperAbbey, new[] { "Vesper Abbey", "Hollowfane" }),
        };

        public static void Build()
        {
            foreach (var arena in Arenas)
            {
                var scene = Open(arena.scene);
                var markers = Markers(scene);
                var root = scene.GetRootGameObjects().SingleOrDefault(g => g.name == RootName);
                if (!root) root = new GameObject(RootName);
                foreach (string province in arena.provinces)
                {
                    var existing = root.transform.Find("Variant: " + province);
                    if (existing) Object.DestroyImmediate(existing.gameObject);
                }

                var baseVariant = Variant(root.transform, arena.provinces[0], true);
                using (var ground = new Surface(scene))
                {
                    switch (arena.scene)
                    {
                        case ColdHarrow:
                            var gate = FindAll(markers, "SM_Bld_Wall_L_Gate_02", "Light_Wight_GateThroat",
                                "Light_Wight_GateFace", "Flame_GateSpirit", "SM_Prop_Banner_03");
                            if (!gate.Any(g => g.name == "SM_Bld_Wall_L_Gate_02"))
                                throw new InvalidDataException("Cold Harrow's Wight Gate mesh is missing.");
                            // Keep the hold gate, spawn anchors and rim blocker. Only its scenery switches.
                            baseVariant.hide = gate;
                            var ossuary = Variant(root.transform, "Marrowgate");
                            ossuary.hide = gate;
                            var gateMesh = gate.First(g => g.name == "SM_Bld_Wall_L_Gate_02");
                            CloseGateGap(baseVariant.transform, gateMesh);
                            CloseGateGap(ossuary.transform, gateMesh);
                            // The authored gate is still visible until a province is selected.
                            baseVariant.gameObject.SetActive(false);
                            Marrowgate(ossuary, markers, ground);
                            var approach = Variant(root.transform, "Graven Hollow");
                            GravenHollow(approach, markers, ground);
                            break;
                        case Blackfen:
                            var village = Variant(root.transform, "Mirewake");
                            village.hide = FindAll(markers, "Drowned chapel", "Chapel candles", "Chapel glow", "Window light");
                            Mirewake(village, markers, ground);
                            break;
                        case VesperAbbey:
                            var burnt = Variant(root.transform, "Hollowfane");
                            burnt.hide = FindAll(markers, "Nave walls", "Bay glow", "Fallen bell tower", "Bell light");
                            Hollowfane(burnt, markers, ground);
                            break;
                    }
                }
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Could not save " + scene.path);
            }
        }

        static Scene Open(string scene) => EditorSceneManager.OpenScene(WorldKit.SceneDir + scene + ".unity", OpenSceneMode.Single);

        static BattleMarkers Markers(Scene scene) =>
            scene.GetRootGameObjects().Select(g => g.GetComponent<BattleMarkers>()).Single(m => m);

        static GameObject[] FindAll(BattleMarkers markers, params string[] names) =>
            markers.GetComponentsInChildren<Transform>(true).Where(t => names.Contains(t.name)).Select(t => t.gameObject).ToArray();

        static void CloseGateGap(Transform variant, GameObject gate)
        {
            var opening = WorldKit.BoundsOf(gate);
            float width = opening.size.x / 3f;
            for (int i = -1; i <= 1; i++)
            {
                const string wall = Fortress + "SM_Bld_Wall_L_01";
                var panel = WorldKit.Put(wall, variant, Vector3.zero);
                if (!panel) throw new FileNotFoundException("Missing curtain-wall prefab", wall + ".prefab");
                var size = WorldKit.BoundsOf(panel).size;
                panel.transform.localScale = new Vector3((width + 0.22f) / size.x,
                    (opening.size.y + 0.18f) / size.y, Mathf.Max(1f, opening.size.z) / size.z);
                var bounds = WorldKit.BoundsOf(panel);
                panel.transform.position += new Vector3(opening.center.x + i * width - bounds.center.x,
                    opening.min.y - 0.18f - bounds.min.y, opening.center.z - bounds.center.z);
            }
        }

        static ArenaVariant Variant(Transform root, string province, bool isBase = false)
        {
            var variant = WorldKit.Group(root, "Variant: " + province).gameObject.AddComponent<ArenaVariant>();
            variant.province = province;
            variant.isBase = isBase;
            variant.hide = Array.Empty<GameObject>();
            return variant;
        }

        static void Mood(ArenaVariant variant, string fog, float density, string sky, string equator, string ground, string sun, float intensity)
        {
            variant.lighting = true;
            variant.fogColor = WorldKit.Hex(fog);
            variant.fogDensity = density;
            variant.ambientSky = WorldKit.Hex(sky);
            variant.ambientEquator = WorldKit.Hex(equator);
            variant.ambientGround = WorldKit.Hex(ground);
            variant.sunColor = WorldKit.Hex(sun);
            variant.sunIntensity = intensity;
        }

        static void Marrowgate(ArenaVariant v, BattleMarkers m, Surface ground)
        {
            Mood(v, "193748", .0115f, "315B75", "255259", "172F31", "ACDEEF", 1.05f);
            var d = new Dressing(v, m, ground);
            // Charnel house on the north-west shoulder. Keep clear of the north road.
            var house = d.Prop(Props + "SM_Prop_Crypt_02", -20, 66, 174, 13, 14, .25f);
            d.Glow("Charnel lantern", new Vector3(house.center.x, house.min.y + 3f, house.min.z - 1f),
                "70DDDB", 11f, 4f);
            foreach (var (x, z, yaw) in new[] { (-33, 59, 165), (-47, 49, 135), (18, 61, 190), (35, 54, 220), (54, 30, 250), (-57, -22, 111), (23, -61, 20) })
            {
                d.Prop(Props + "SM_Prop_Crypt_01", x, z, yaw, 6, 8, .26f);
                d.Prop(Props + "SM_Prop_Bone_Pile_01", x + 3, z - 2, yaw + 22, .9f, 3, .12f);
                var lamp = d.Prop(Jetty + "SM_Prop_Swamp_Lantern_02", x - 4, z, yaw, 2.8f, 2);
                d.Glow("Ossuary lantern", new Vector3(lamp.center.x, lamp.max.y - .4f, lamp.center.z),
                    "70DDDB", 7f, 2.2f);
                for (int i = 0; i < 3; i++)
                {
                    d.Prop(Rib, x + 4 + i * 2.1f, z + 4 + i * .6f, yaw + i * 4, 2.8f, 3.2f, .34f, i * 7 - 7);
                    d.Prop(FortressProps + "SM_Prop_Grave_01", x - 4 + i * 2.1f, z + 4.5f, yaw + i * 17, 1.5f, 2, .19f, i * 11 - 12);
                }
            }
            d.Finish();
        }

        static void GravenHollow(ArenaVariant v, BattleMarkers m, Surface ground)
        {
            Mood(v, "263F55", .0085f, "426683", "344D65", "212E43", "C5E4FF", 1.23f);
            var d = new Dressing(v, m, ground);
            // Two curtain wings recede up the slope, with an open approach between them.
            foreach (var (x, z, yaw, height) in new[] { (-15f, 70f, 12f, 14f), (-27f, 73f, 18f, 16f),
                (-41f, 79f, 23f, 13f), (15f, 71f, -13f, 14f), (29f, 76f, -19f, 16f), (44f, 85f, -25f, 13f) })
                d.Prop(Fortress + "SM_Bld_Wall_L_02", x, z, yaw, height, 15, 1.1f);
            foreach (var (x, z, yaw, height) in new[] { (-20f, 62f, 198f, 20f), (22f, 65f, 156f, 23f),
                (-43f, 82f, 158f, 19f), (46f, 87f, 212f, 21f), (16f, 94f, 174f, 27f) })
                d.Prop(Fortress + "SM_Bld_Corner_Tower_03", x, z, yaw, height, 15, 1.25f);
            d.Finish();
        }

        static void Mirewake(ArenaVariant v, BattleMarkers m, Surface ground)
        {
            Mood(v, "214F45", .0155f, "315C68", "31594E", "142F28", "AFDADD", .88f);
            var d = new Dressing(v, m, ground, keepCardinalLanes: true);
            // The belfry and what remains of the nave sit in the water to the east of the north causeway.
            var steeple = d.Prop(Ruins + "SM_Bld_Ruin_Tower_Round_Tall_01", 13, 57, 175, 16, 10, 4.5f, -9);
            d.Prop(Fantasy + "SM_Bld_Wall_Window_Tall_01", 21, 60, 170, 9.5f, 9, 3.2f, 6);
            d.Glow("Sunken belfry lantern", new Vector3(steeple.center.x, steeple.min.y + 6, steeple.min.z - 1),
                "AADFBA", 9f, 1.8f);
            foreach (var (x, z, yaw, sunk) in new[] { (17f, 48f, 165f, 1.7f), (30f, 47f, 211f, 2.4f),
                (-15f, 47f, 135f, 1.5f), (-27f, 53f, 192f, 2.1f), (46f, 17f, 245f, 1.5f),
                (49f, -21f, 271f, 2.3f), (-21f, -42f, 22f, 1.8f), (-46f, -17f, 70f, 2.1f) })
            {
                string shack = sunk > 2f ? "SM_Bld_Shack_Ruins_01" : "SM_Bld_Shack_Swamp_01";
                d.Prop(Swamp + shack, x, z, yaw, 6f, 10f, sunk, sunk > 2f ? -12 : 7);
            }

            // Follow the shoulder of the approach. The main causeway stays open to the water.
            for (int i = 0; i < 11; i++)
            {
                float x = 7.2f + i * 1.65f;
                float z = 40.5f + i * .36f;
                d.Prop(Jetty + (i == 10 ? "SM_Prop_Jetty_Broken_01" : "SM_Prop_Jetty_01"), x, z, 78,
                    1.1f, 4.8f, .06f, footprint: new Vector2(1.65f, 1.85f));
                if (i % 4 == 0)
                {
                    var post = d.Prop(Jetty + "SM_Prop_Swamp_Lantern_02", x, z - 2.8f, 170, 2.6f, 2f, .12f);
                    d.Glow("Boardwalk lantern", new Vector3(post.center.x, post.max.y - .4f, post.center.z),
                        "E0B763", 6f, 2.4f);
                }
            }

            foreach (var (x, z, yaw) in new[] { (11, 50, 23), (28, 54, 72), (-21, 47, 21), (-32, 29, 122),
                (48, 25, 168), (49, -13, 12), (31, -42, 145), (-18, -48, 82), (-44, -15, 30) })
                d.Mist(x, z, yaw);
            d.Finish();
        }

        static void Hollowfane(ArenaVariant v, BattleMarkers m, Surface ground)
        {
            Mood(v, "232F44", .011f, "344D70", "344A67", "2B354A", "B5D2F5", .79f);
            var d = new Dressing(v, m, ground, keepCardinalLanes: true);
            // Remnant of the bell tower, its fallen upper section and bell on the stone apron.
            d.Prop(Ruins + "SM_Bld_Ruin_Tower_Round_Broken_01", 31, 37, 151, 11, 12, .55f, -7);
            d.Prop(Ruins + "SM_Bld_Ruin_Tower_Round_Short_01", 26, 31, 156, 7, 11, .75f, 69);
            d.Prop(Props + "SM_Prop_Bell_Large_01", 24, 28, 138, 2.75f, 4.5f, .27f, 70);
            foreach (var (x, z, yaw) in new[] { (20, 33, 155), (29, 26, 215), (-21, 36, 132), (-36, 18, 123),
                (38, -16, 299), (-22, -35, 44), (21, -36, 327) })
            {
                d.Prop(Props + "SM_Prop_Statue_People_Damaged_01", x, z, yaw, 3.4f, 4.2f, .28f, 78);
                d.Prop(Props + "SM_Prop_Rubble_Pile_Burnt_01", x - 1.7f, z + 2.3f, yaw + 33, 1.8f, 5f, .35f);
                d.Prop(Fantasy + "SM_Bld_Beam_Broken_01", x + 2.1f, z + 1.7f, yaw + 17, 1.6f, 4.6f, .24f, 61);
                for (int i = 0; i < 3; i++)
                {
                    var candle = d.Prop(Props + "SM_Prop_Candle_0" + (i + 1), x - .8f + i * .55f, z - 1.6f + i * .22f,
                        yaw + i * 37, .30f + i * .08f, .7f);
                    d.Fx(WorldKit.DFA + "FX/FX_Candle_Flame_01", new Vector3(candle.center.x, candle.max.y, candle.center.z), .35f, "FFBF6C", .8f);
                }
                float y = ground.Height(d.At(x, z));
                d.Glow("Candle cluster", d.At(x, z) + Vector3.up * (y - m.centre.y + .8f), "FFC274", 8f, 3.4f);
            }

            // A broken outer arcade leaves the four passages open and frames the lower candle clusters.
            foreach (var (x, z, yaw, height) in new[] { (-23, 45, 154, 7), (15, 44, 192, 8), (39, 27, 249, 5),
                (-40, 23, 111, 6), (-44, -15, 67, 8), (-27, -43, 36, 5), (21, -47, 322, 6),
                (40, -25, 311, 7), (45, 10, 265, 5) })
                d.Prop(Fantasy + "SM_Bld_Wall_Ruin_06", x, z, yaw, height, 9f, .45f, 7);
            d.Finish();
        }

        public static void Shots()
        {
            string dir = R35SceneryShots.OutputDirectory(Path.Combine("Logs", "variants_dec6"), "2026-12-06");
            int quality = QualitySettings.GetQualityLevel();
            int pc = Array.IndexOf(QualitySettings.names, "PC");
            bool asyncShaders = ShaderUtil.allowAsyncCompilation;
            var oldTarget = RenderTexture.active;
            try
            {
                if (pc >= 0 && pc != quality) QualitySettings.SetQualityLevel(pc, true);
                ShaderUtil.allowAsyncCompilation = false;
                foreach (var arena in Arenas)
                    foreach (string province in arena.provinces)
                    {
                        // Reload each shot so there are no light or particle changes from the previous province.
                        var scene = Open(arena.scene);
                        var m = Markers(scene);
                        if (!scene.GetRootGameObjects().Any(g => g.name == RootName &&
                            g.transform.Find("Variant: " + province)))
                            throw new InvalidDataException("Build the variant before capturing " + province);
                        ArenaVariant.Select(province);
                        var cameraObject = new GameObject("Variant still camera") { hideFlags = HideFlags.HideAndDontSave };
                        try
                        {
                            var camera = cameraObject.AddComponent<Camera>();
                            camera.allowHDR = true;
                            camera.nearClipPlane = .1f;
                            camera.farClipPlane = 600f;
                            camera.aspect = 16f / 9f;
                            camera.clearFlags = CameraClearFlags.Skybox;
                            var data = camera.GetUniversalAdditionalCameraData();
                            data.renderPostProcessing = true;
                            data.requiresDepthTexture = true;
                            data.requiresColorTexture = true;
                            float yaw = arena.scene == VesperAbbey ? 45f : 0f;
                            var forward = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                            float inset = m.radius - 4f;
                            var key = arena.scene + "_" + province;
                            WorldKit.SimulateParticles();
                            CameraCPose(camera, m.centre + forward * inset, yaw);
                            WorldKit.Shot(camera, dir, key);
                            CameraCPose(camera, m.centre + Vector3.forward * inset, 0f, far: true);
                            WorldKit.Shot(camera, dir, key + "_far");
                        }
                        finally { Object.DestroyImmediate(cameraObject); }
                    }
                Open(VesperAbbey);
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = asyncShaders;
                RenderTexture.active = oldTarget;
                if (QualitySettings.GetQualityLevel() != quality) QualitySettings.SetQualityLevel(quality, true);
            }
        }

        // CameraRig style C defaults to the midpoint of its 14–18 m wheel range.
        internal static void CameraCPose(Camera camera, Vector3 feet, float yaw, bool far = false)
        {
            var forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            var rotation = Quaternion.Euler(37.5f, yaw, 0f);
            var focus = feet + Vector3.up + forward * 2.5f;
            camera.fieldOfView = 58f;
            camera.transform.SetPositionAndRotation(focus + rotation * Vector3.back * (far ? 18f : 16f), rotation);
        }

        sealed class Dressing
        {
            readonly ArenaVariant variant;
            readonly BattleMarkers markers;
            readonly Surface ground;
            readonly bool keepCardinalLanes;

            internal Dressing(ArenaVariant variant, BattleMarkers markers, Surface ground, bool keepCardinalLanes = false)
            {
                this.variant = variant;
                this.markers = markers;
                this.ground = ground;
                this.keepCardinalLanes = keepCardinalLanes;
            }

            internal Vector3 At(float x, float z) => markers.centre + new Vector3(x, 0, z);

            internal Bounds Prop(string path, float x, float z, float yaw, float height, float maxSpan,
                float sink = .08f, float lean = 0, Vector2 footprint = default)
            {
                Vector3 at = At(x, z);
                var go = WorldKit.Put(path, variant.transform, at, yaw, isStatic: false);
                if (!go) throw new FileNotFoundException("Missing Synty variant prefab", path + ".prefab");
                WorldKit.FitHeight(go, height);
                if (footprint != Vector2.zero)
                {
                    go.transform.rotation = Quaternion.identity;
                    var size = WorldKit.BoundsOf(go).size;
                    var scale = go.transform.localScale;
                    scale.x *= footprint.x / size.x;
                    scale.z *= footprint.y / size.z;
                    go.transform.localScale = scale;
                }
                go.transform.rotation = Quaternion.Euler(0, yaw, lean);
                var bounds = WorldKit.BoundsOf(go);
                float span = Mathf.Max(bounds.size.x, bounds.size.z);
                if (span > maxSpan)
                {
                    go.transform.localScale *= maxSpan / span;
                    bounds = WorldKit.BoundsOf(go);
                }

                go.transform.position += new Vector3(at.x - bounds.center.x, 0, at.z - bounds.center.z);
                bounds = WorldKit.BoundsOf(go);
                if (!CheckClear(bounds, go.name)) { UnityEngine.Object.DestroyImmediate(go); return bounds; }

                // Seat the bottom into the lowest sampled ground at the footprint. The slope can bury uphill edges.
                float floor = ground.FootprintHeight(bounds);
                go.transform.position += Vector3.up * (floor - sink - bounds.min.y);
                IgnoreRaycasts(go);
                return WorldKit.BoundsOf(go);
            }

            bool CheckClear(Bounds b, string name)
            {
                Vector3 centre = markers.centre;
                float dx = Mathf.Max(0, b.min.x - centre.x, centre.x - b.max.x);
                float dz = Mathf.Max(0, b.min.z - centre.z, centre.z - b.max.z);
                if (dx * dx + dz * dz < (markers.radius + .5f) * (markers.radius + .5f) ||
                    dx < (keepCardinalLanes ? 4.1f : 5.2f) || (keepCardinalLanes && dz < 4.1f))
                {
                    Debug.LogWarning($"{variant.province} {name} overlaps the rim or a road at {b.center:F2}; skipped");
                    return false;
                }
                return true;
            }

            static void IgnoreRaycasts(GameObject go)
            {
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            }

            internal void Glow(string name, Vector3 at, string colour, float range, float intensity) =>
                WorldKit.PointLight(variant.transform, name, at, WorldKit.Hex(colour), range, intensity, false);

            internal GameObject Fx(string path, Vector3 at, float scale, string tint, float alpha)
            {
                var go = WorldKit.Put(path, variant.transform, at, scale: scale, shadow: false, pivot: true, isStatic: false);
                if (!go) throw new FileNotFoundException("Missing Synty variant effect", path + ".prefab");
                WorldKit.TintParticles(go, WorldKit.Hex(tint), alpha);
                IgnoreRaycasts(go);
                return go;
            }

            internal void Mist(float x, float z, float yaw)
            {
                var at = At(x, z);
                at.y = ground.Height(at, includeWater: true) + .35f;
                var go = Fx(WorldKit.DFA + "FX/FX_Fog_01", at, 1, "79B9A6", .58f);
                go.transform.rotation = Quaternion.Euler(0, yaw, 0);
                foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = ps.main;
                    main.simulationSpace = ParticleSystemSimulationSpace.Local;
                    main.startSpeed = .1f;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(15f, 20f);
                    main.startSize3D = true;
                    main.startSizeX = new ParticleSystem.MinMaxCurve(3.2f, 5.5f);
                    main.startSizeY = new ParticleSystem.MinMaxCurve(.35f, .8f);
                    main.startSizeZ = new ParticleSystem.MinMaxCurve(2.4f, 4.2f);
                    main.maxParticles = 24;
                    var shape = ps.shape;
                    shape.shapeType = ParticleSystemShapeType.Box;
                    shape.rotation = Vector3.zero;
                    shape.scale = new Vector3(7, .12f, 4);
                    var emission = ps.emission;
                    emission.rateOverTime = 1.2f;
                }
            }

            internal void Finish() => variant.gameObject.SetActive(false);
        }

        sealed class Surface : IDisposable
        {
            readonly List<(MeshCollider collider, bool water)> probes = new List<(MeshCollider, bool)>();

            internal Surface(Scene scene)
            {
                try
                {
                    foreach (var filter in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MeshFilter>()))
                    {
                        bool water = filter.name == "Black water";
                        if (!filter.sharedMesh || (!water && filter.name != "GroundVisual" &&
                            filter.name != "Fen ground" && filter.name != "Abbey grounds" &&
                            filter.name != "Peat bank" && filter.name != "Skirt")) continue;

                        var probe = new GameObject("Variant ground probe") { hideFlags = HideFlags.HideAndDontSave };
                        probe.transform.SetParent(filter.transform, false);
                        var collider = probe.AddComponent<MeshCollider>();
                        probes.Add((collider, water));
                        collider.sharedMesh = filter.sharedMesh;
                    }
                    Physics.SyncTransforms();
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }

            internal float Height(Vector3 at, bool includeWater = false)
            {
                var ray = new Ray(new Vector3(at.x, 200f, at.z), Vector3.down);
                float y = float.NegativeInfinity;
                foreach (var (collider, water) in probes)
                    if ((!water || includeWater) && collider.bounds.IntersectRay(ray) &&
                        collider.Raycast(ray, out var hit, 400f))
                        y = Mathf.Max(y, hit.point.y);
                if (float.IsNegativeInfinity(y))
                    throw new InvalidDataException("Missing variant ground below " + at.ToString("F2"));
                return y;
            }

            internal float FootprintHeight(Bounds bounds)
            {
                float y = Height(bounds.center);
                for (int x = -1; x <= 1; x += 2)
                    for (int z = -1; z <= 1; z += 2)
                        y = Mathf.Min(y, Height(bounds.center + new Vector3(
                            x * bounds.extents.x * .75f, 0, z * bounds.extents.z * .75f)));
                return y;
            }

            public void Dispose()
            {
                foreach (var (collider, _) in probes)
                    if (collider) Object.DestroyImmediate(collider.gameObject);
            }
        }
    }
}
