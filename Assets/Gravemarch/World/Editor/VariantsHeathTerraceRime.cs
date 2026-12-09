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
using static WorldKit;
using Object = UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    public static class VariantsHeathTerraceRime
    {
        const string Variants = "Variants";
        const string Prefix = "Variant: ";
        const string Timber = DFA + "Building/SM_Bld_Beam_01";
        const string SplitTimber = DFA + "Building/SM_Bld_Beam_Broken_01";
        const string Cliff = DFO + "Environment/SM_Env_Cliff_Flat_";
        const string SnowPeak = "Assets/Synty/PolygonMapsDwarfDungeon/Prefabs/SM_Env_Mountain_";
        const string Bridge = DFO + "Buildings/SM_Bld_Bridge_L_";

        static readonly (string scene, string baseName, string province, Vector2 shotFeet, float yaw,
            Action<Scene, BattleMarkers, ArenaVariant> dress)[] Arenas =
        {
            ("Battle_GallowsHeath", "Gallows Heath", "Brandholt", new Vector2(7, 31.5f), -3, Brandholt),
            ("Battle_KeepTerrace", "Keep Terrace", "The Pale Causeway", new Vector2(3, 21.5f), -3, Causeway),
            ("Battle_Rimewatch", "Rimewatch", "Hoarfell", new Vector2(0, 25f), 0, Hoarfell)
        };

        public static void Build()
        {
            foreach (var arena in Arenas)
            {
                var scene = Open(arena.scene);
                var markers = Markers(scene);
                var variants = scene.GetRootGameObjects().FirstOrDefault(go => go.name == Variants);
                if (!variants)
                    variants = new GameObject(Variants);

                foreach (Transform child in variants.transform.Cast<Transform>().ToArray())
                {
                    var variant = child.GetComponent<ArenaVariant>();
                    string name = variant ? variant.province : null;
                    if (Same(name, arena.baseName) || Same(name, arena.province) ||
                        Same(child.name, Prefix + arena.baseName) || Same(child.name, Prefix + arena.province))
                        Object.DestroyImmediate(child.gameObject);
                }

                AddVariant(variants.transform, arena.baseName, true);
                var alternate = AddVariant(variants.transform, arena.province, false);
                arena.dress(scene, markers, alternate);
                alternate.gameObject.SetActive(false);

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Could not save " + scene.path);
                Debug.Log($"[Variants D2] {arena.scene}: {arena.baseName} and {arena.province} saved.");
            }
        }

        public static void Shots()
        {
            string dir = R35SceneryShots.OutputDirectory(Path.Combine("Logs", "variants_dec6"), "2026-12-06");
            bool async = ShaderUtil.allowAsyncCompilation;
            var previousTexture = RenderTexture.active;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                foreach (var arena in Arenas)
                {
                    var scene = Open(arena.scene);
                    var markers = Markers(scene);
                    var built = scene.GetRootGameObjects().Where(go => go.name == Variants)
                        .SelectMany(go => go.GetComponentsInChildren<ArenaVariant>(true)).ToArray();
                    var camera = new GameObject("Variant review camera") { hideFlags = HideFlags.HideAndDontSave }
                        .AddComponent<Camera>();
                    camera.enabled = false;
                    camera.allowHDR = true;
                    camera.clearFlags = CameraClearFlags.Skybox;
                    camera.nearClipPlane = 0.1f;
                    camera.farClipPlane = 620f;
                    camera.aspect = 16f / 9f;
                    camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                    try
                    {
                        var feet = markers.centre + At(arena.shotFeet.x, arena.shotFeet.y);
                        if (arena.scene == "Battle_GallowsHeath")
                            feet.y = HeathBuilder.GroundH(feet.x, feet.z);
                        foreach (var name in new[] { arena.baseName, arena.province })
                        {
                            var variant = built.Single(v => Same(v.province, name));
                            ArenaVariant.Select(name);
                            if (!variant.gameObject.activeInHierarchy)
                                throw new InvalidOperationException("Could not select " + name);
                            SimulateParticles(6f);
                            string key = arena.scene + "_" + name;
                            VariantsHarrowFenVesper.CameraCPose(camera, feet, arena.yaw);
                            Shot(camera, dir, key);
                            VariantsHarrowFenVesper.CameraCPose(camera, feet, 0f, far: true);
                            Shot(camera, dir, key + "_far");
                            Debug.Log($"[Variants D2] Shot {arena.scene}_{name}.png");
                        }
                    }
                    finally
                    {
                        ArenaVariant.Select(arena.baseName);
                        Object.DestroyImmediate(camera.gameObject);
                    }
                }
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
                RenderTexture.active = previousTexture;
            }
        }

        static void Brandholt(Scene scene, BattleMarkers markers, ArenaVariant variant)
        {
            var map = markers.transform;
            var root = variant.transform;
            var edges = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "R40_Edge");
            var hide = new List<Transform> { map.Find("Backdrop"), map.Find("Lighting/DuskFill") };
            if (edges)
            {
                hide.AddRange(edges.transform.Cast<Transform>().Where(t => t.name == "Outfield" &&
                    Mathf.Abs(t.position.x) < 33f && t.position.z > 39f && t.position.z < 79f));
            }
            Hide(variant, hide);
            LightMood(variant, "674022", 0.015f, "75512F", "75401F", "3B2717", "FFAB61", 1.30f);

            using var ground = new GroundProbe(map.Find("GroundVisual"));
            var mill = Group(root, "Scorched windmill");
            var tower = OnGround(ground, mill, "Mill tower", R35FieldKit.DR + "Buildings/SM_Bld_Ruin_Tower_Round_01",
                7, 50, -8, new Vector3(4.8f, 0, 4.8f), 5.5f, 0.26f);
            if (!tower) return;
            var tb = BoundsOf(tower);
            Fit(mill, "Mill cap", DFO + "Buildings/SM_Bld_Tower_Roof_01", At(tb.center.x, tb.center.z, tb.max.y - 0.5f),
                new Vector3(4.9f, 1.65f, 4.9f), -8);
            var hub = new Vector3(tb.center.x, tb.min.y + 4.25f, tb.min.z - 0.45f);
            Beam(mill, "Axle", Timber, hub - Vector3.forward * 0.35f, hub + Vector3.forward * 2f, 0.45f, 0.45f);
            for (int i = 0; i < 4; i++)
            {
                float tilt = 26f + 90f * i;
                var direction = Quaternion.Euler(0, 0, tilt) * Vector3.up;
                float length = i == 2 ? 1.45f : 2.55f;
                Beam(mill, "Sail spar", i == 2 ? SplitTimber : Timber, hub, hub + direction * length, 0.22f, 0.22f);
                for (int slat = 1; slat <= (i == 2 ? 1 : 3); slat++)
                {
                    var across = Vector3.Cross(direction, Vector3.forward);
                    var end = hub + direction * (slat * length / 4f);
                    Beam(mill, "Sail rib", SplitTimber, end - across * 0.12f, end + across * 0.95f, 0.14f, 0.16f);
                }
            }

            Barn(ground, root, -8, 48, -12, 4.7f);
            Barn(ground, root, 21, 47, 19, 3.8f);
            Barn(ground, root, -19, 57, -22, 3.4f);
            var yard = Group(root, "Palisade and burned hay");
            foreach (var (x, z, yaw, width) in new[] { (-14f, 42f, -6f, 5f), (-7f, 40.5f, 7f, 5f),
                (11f, 40.5f, -10f, 4f), (18f, 41f, 8f, 5f), (25f, 44f, 32f, 4f), (28f, 49f, 72f, 4f) })
                OnGround(ground, yard, "Scorched palisade", R35FieldKit.DR + "Props/SM_Prop_Camp_Wood_Fence_02",
                    x, z, yaw, new Vector3(width, 2.1f, 0.65f), sink: 0.32f);
            foreach (var (x, z, yaw) in new[] { (-4f, 42f, -15f), (8f, 41f, 22f), (25f, 54f, 8f), (-17f, 47f, 40f) })
            {
                var stake = OnGround(ground, yard, "Branded stake", DFA + "Props/SM_Prop_Pyre_Stake_02_Burnt_03",
                    x, z, yaw, new Vector3(0.95f, 2.7f, 0.8f), sink: 0.19f);
                if (!stake) continue;
                var stakeBounds = BoundsOf(stake);
                Fit(yard, "Iron staple on stake", DFA + "Props/SM_Prop_Chain_Connector_01",
                    At(x, stakeBounds.min.z + 0.10f, stakeBounds.min.y + 1.60f), new Vector3(0.34f, 0.4f, 0.22f), yaw);
            }
            foreach (var (x, z, yaw) in new[] { (-4f, 46f, 12f), (14f, 43f, 38f), (26f, 51f, 65f), (15f, 54f, -20f) })
            {
                var hay = OnGround(ground, yard, "Burnt fodder stack", DFA + "Props/SM_Prop_Pyre_01_Burnt_01",
                    x, z, yaw, new Vector3(3.0f, 1.4f, 2.5f), sink: 0.20f);
                if (!hay) continue;
                var foot = BoundsOf(hay);
                for (int i = 0; i < 3; i++)
                {
                    var straw = At(x, z) + Quaternion.Euler(0, yaw + i * 120f, 0) * Vector3.forward * 1.05f;
                    OnGround(ground, yard, "Singed straw at the stack foot", DFA + "Environment/SM_Env_Plant_Grass_02",
                        straw.x, straw.z, yaw + i * 70f, new Vector3(0.8f, 0.41f, 0.63f), sink: 0.15f);
                }
                Air(yard, "Banked smoke", DFA + "FX/FX_Smoke_Small_01", At(x, z, foot.max.y - 0.2f), 1.18f, "5B3D24", 0.55f);
                Air(yard, "Embers", DFA + "FX/FX_Fire_Embers_01", At(x, z, foot.min.y + 0.25f), 0.6f, "FFB057", 0.68f);
                PointLight(yard, "Smouldering stack", At(x, z, foot.min.y + 0.86f), Hex("FF9B40"), 5f, 3f, false);
            }
            Air(mill, "Mill smoke", DFA + "FX/FX_Smoke_Large_01", At(7.5f, 50.8f, tb.max.y - 0.40f), 0.82f, "644425", 0.66f);

            // Stagger the skyline around the moor. Leave both cart-track exits and the hamlet frontage open.
            var hills = Group(root, "Burned hedges and moorland");
            for (int i = 0; i < 21; i++)
            {
                float angle = 13f + i * 360f / 21f;
                float distance = 61f + (i * 13 % 4) * 7f;
                var p = Quaternion.Euler(0, angle, 0) * Vector3.forward * distance;
                if ((p.z > 0 && p.x > -34 && p.x < 34) || (p.z < -35 && Mathf.Abs(p.x - 15f) < 9f))
                    continue;
                string piece = i % 3 == 0 ? DFA + "Environment/SM_Env_Rock_Cliff_03" : DFA + "Environment/SM_Env_Tree_Dead_03";
                OnGround(ground, hills, "Moorland silhouette", piece, p.x, p.z, angle + 85f,
                    Vector3.zero, 4.5f + i % 5, 0.32f);
            }
        }

        static void Barn(GroundProbe ground, Transform parent, float x, float z, float yaw, float height)
        {
            var barn = Group(parent, "Burned barn");
            barn.SetPositionAndRotation(At(x, z), Quaternion.Euler(0, yaw, 0));
            var posts = new List<Bounds>();
            foreach (float side in new[] { -1f, 1f })
            {
                var back = barn.TransformPoint(At(side * 3.2f, 2.6f));
                back.y = ground.Height(back.x, back.z) - 0.22f;
                var post = Beam(barn, "Rear timber", Timber, back, back + Vector3.up * height, 0.55f, 0.55f);
                posts.Add(BoundsOf(post));
                var front = barn.TransformPoint(At(side * 3.2f, -2.6f));
                front.y = ground.Height(front.x, front.z) - 0.22f;
                var top = front + Vector3.up * (height * (side < 0 ? 0.78f : 0.49f));
                Beam(barn, "Splintered door frame", SplitTimber, front, top, 0.64f, 0.60f);
                var wall = barn.TransformPoint(At(side * 2.55f, 0.9f));
                OnGround(ground, barn, "Collapsed wall", DFA + "Building/SM_Bld_Wall_Ruin_03", wall.x, wall.z,
                    yaw + 90f, new Vector3(4.0f, 1.8f, 0.58f), sink: 0.26f);
            }
            var rear = barn.TransformPoint(At(0, 2.6f, posts.Min(b => b.max.y) - 0.16f));
            Beam(barn, "Barn crossbeam", Timber, rear - barn.right * 3.5f, rear + barn.right * 3.5f, 0.56f, 0.60f);
            Fit(barn, "Remnant of the roof", DFA + "Building/SM_Bld_Roof_Ruin_Straight_03", rear + Vector3.up * 0.17f,
                new Vector3(7.1f, 2.3f, 2.6f), yaw);
        }

        static void Causeway(Scene scene, BattleMarkers markers, ArenaVariant variant)
        {
            var map = markers.transform;
            var root = variant.transform;
            var bailey = map.Find("Bailey");
            var paving = map.Find("Architecture/Paving");
            var lamps = map.Find("Lights").Cast<Transform>().Where(t => t.name == "Light_Bowl").ToArray();
            var hide = new List<Transform> { map.Find("Keep"), bailey, paving, map.Find("Shadows"), map.Find("Lighting/Wightlight"),
                map.Find("Lighting/EmberFill"), map.Find("Lighting/WightRim"), map.Find("Lighting/PostFX"),
                scene.GetRootGameObjects().FirstOrDefault(go => go.name == "R40_Edge")?.transform };
            hide.AddRange(map.Find("Fx").Cast<Transform>().Where(t => t.position.y < -2f || t.name == "FX_Bats_01"));
            hide.AddRange(map.Find("Lights").Cast<Transform>().Where(t => t.name.StartsWith("Light_Wall", StringComparison.Ordinal) ||
                t.name.StartsWith("Light_Landing", StringComparison.Ordinal)));
            hide.AddRange(lamps);
            Hide(variant, hide);
            LightMood(variant, "183B50", 0.013f, "537D9C", "31526E", "152F46", "D4EDFF", 1.0f);

            var darkPaving = Object.Instantiate(paving.gameObject, root, true);
            darkPaving.name = "Dark causeway paving";
            var pavingRenderer = darkPaving.GetComponent<MeshRenderer>();
            var stone = pavingRenderer.sharedMaterial;
            pavingRenderer.sharedMaterial = Mat("Dec6_PaleCauseway_Paving", "Universal Render Pipeline/Lit", m =>
            {
                m.CopyPropertiesFromMaterial(stone);
                m.SetColor("_BaseColor", stone.GetColor("_BaseColor") * Hex("829FAE"));
            });
            foreach (var lamp in lamps)
                PointLight(root, "Parapet torch light", lamp.position, Hex("FFBB6D"), 9f, 3.8f, false);

            var strata = Group(root, "Chasm and approaches");
            float bed = markers.stairFeet[0].position.y - 36f;
            const string slabs = DFO + "Buildings/SM_Bld_Floor_Tile_01";
            var seabed = new List<Transform>();
            foreach (var (x, z, yaw) in new[] { (0f, 94f, 0f), (94f, 0f, 90f), (0f, -94f, 180f), (-94f, 0f, 270f) })
            {
                var rock = Fit(strata, "Deep chasm floor", slabs, At(x, z, bed), new Vector3(320f, 0.7f, 138f), yaw);
                seabed.AddRange(rock.GetComponentsInChildren<MeshFilter>().Select(f => f.transform));
            }
            using var ground = new GroundProbe(seabed.ToArray());

            foreach (var foot in markers.stairFeet)
            {
                var landing = foot.position;
                var outward = landing - markers.centre;
                outward.y = 0;
                outward.Normalize();
                float yaw = Mathf.Atan2(outward.x, outward.z) * Mathf.Rad2Deg;
                var side = Vector3.Cross(Vector3.up, outward);
                bool north = outward.z > 0.9f;
                float length = north ? 15f : 11f;
                var deck = landing + outward * (TerraceBuilder.LandD * 0.5f + length * 0.5f - 0.45f);
                Fit(root, "Broken approach span", Bridge + "Broken_01", deck + Vector3.down * 2.5f,
                    new Vector3(9.4f, 2.5f, length), yaw);
                var under = landing + outward * 4f;
                var pillarBed = ground.Height(under.x, under.z) - 0.35f;
                Fit(strata, "Approach pier", Bridge + "Pillar_01", At(under.x, under.z, pillarBed),
                    new Vector3(7.8f, landing.y - pillarBed - 0.7f, 5f), yaw);

                foreach (int hand in new[] { -1, 1 })
                {
                    var banner = landing + side * hand * 3.3f;
                    float bearing = yaw + hand * 15f;
                    Fit(root, "Pennant mast", DFA + "Props/SM_Prop_Flag_Pole_01", banner - Vector3.up * 0.15f,
                        new Vector3(1.5f, 4.85f, 0.80f), bearing);
                    Fit(root, "Pale pennant", DFA + "Props/SM_Prop_Flag_Light_Damaged_02", banner + Vector3.up * 2.30f,
                        new Vector3(1.30f, 2.15f, 0.27f), bearing);
                    var ledge = under + side * hand * 12f - outward * (hand < 0 ? 9f : 5f);
                    OnGround(ground, strata, "Sheer ravine rock", Cliff + (hand > 0 ? "03" : "02"), ledge.x, ledge.z,
                        yaw + hand * 21f, new Vector3(17f, hand > 0 ? 25f : 29f, 13f), sink: 0.55f);
                    Air(strata, "Mist below the terrace", DFA + "FX/FX_Fog_01", ledge - Vector3.up * (hand == 1 ? 9 : 15),
                        1.9f, "2D6979", 0.55f);
                }
            }

            var far = OnGround(ground, strata, "Far rock abutment", Cliff + "01", -2, 72, 0,
                new Vector3(31f, 30f, 24f), sink: 0.70f);
            if (far)
            {
                var farB = BoundsOf(far);
                using var top = new GroundProbe(far.GetComponentsInChildren<MeshFilter>().Select(f => f.transform).ToArray());
                if (top.TryHeight(-2, 72, out float towerFoot, farB.max.y + 4f))
                {
                    Fit(root, "Tower across the chasm", R35FieldKit.DR + "Buildings/SM_Bld_Ruin_Tower_Round_Tall_01",
                        At(-2, 72, towerFoot - 1.2f), new Vector3(8.5f, 14f, 8.5f), -12);
                    Air(strata, "Backlit chasm mist", DFA + "FX/FX_Fog_01", At(-2, 79, towerFoot + 2f),
                        2.5f, "3E7889", 0.5f);
                }
                else Debug.LogWarning("The Pale Causeway tower has no rock support; skipped.");
            }
            float farEnd = markers.stairFeet[0].position.y;
            Fit(root, "Far broken arch", Bridge + "Broken_01", At(0, 62.5f, farEnd - 3.0f),
                new Vector3(9.4f, 3.0f, 8.0f), 180);
            Fit(root, "Fractured bridge lip", Bridge + "Broken_End_01", At(0, 58.2f, farEnd - 3.03f),
                new Vector3(9.4f, 3.0f, 1.7f), 180);
            float pierBed = ground.Height(0, 64.5f);
            Fit(strata, "Far arch pier", Bridge + "Pillar_01", At(0, 64.5f, pierBed - 0.30f),
                new Vector3(7.0f, farEnd - pierBed - 0.65f, 5f));

            foreach (var (x, z, yaw, h) in new[] { (-55f, 56f, 18f, 33f), (48f, 51f, -26f, 28f),
                (62f, -31f, 72f, 34f), (-54f, -35f, -79f, 29f), (-30f, -61f, 151f, 32f), (28f, -65f, 168f, 38f) })
                OnGround(ground, strata, "Distant chasm shoulder", Cliff + "05", x, z, yaw,
                    new Vector3(42f, h, 22f), sink: 0.7f);
        }

        static void Hoarfell(Scene scene, BattleMarkers markers, ArenaVariant variant)
        {
            var map = markers.transform;
            var root = variant.transform;
            var pass = map.Find("Architecture/The pass");
            var hide = new List<Transform> { map.Find("Architecture/The watch"), map.Find("Shadows"),
                map.Find("Lighting/Watch fire"), map.Find("Lighting/Watch fire rim"), map.Find("Lighting/PostFX") };
            hide.AddRange(pass.Cast<Transform>().Where(t => t.name == "Snowfall" ||
                (t.position.z > 37f && t.position.z < 89f && Mathf.Abs(t.position.x) < 34f)));
            hide.AddRange(map.Find("Lighting").Cast<Transform>().Where(t => t.name == "Wall torch"));
            hide.AddRange(map.Find("Lighting/Atmosphere").Cast<Transform>().Where(t => t.position.z > 38f &&
                Mathf.Abs(t.position.x) < 23f && t.name != "Snowfall"));
            Hide(variant, hide);
            LightMood(variant, "335B82", 0.011f, "699ECE", "3D6899", "253D61", "C9E4FF", 1.26f);

            using var ground = new GroundProbe(map.Find("Landscape/GroundVisual"), map.Find("Landscape/Snowfield ground"),
                map.Find("Landscape/Far snow"), map.Find("Dressing/Snowbank"));
            var falls = Group(root, "Frozen waterfall and cliffs");
            // Overlapping cliff bases seal the former watch approach and carry the ice across the north rim.
            foreach (var (x, z, yaw, width, height, depth, piece) in new[] { (-36f, 56f, -18f, 30f, 24f, 16f, "03"),
                (-15f, 56f, -6f, 31f, 33f, 17f, "02"), (5f, 55f, 7f, 30f, 35f, 18f, "01"),
                (26f, 58f, 16f, 26f, 27f, 19f, "03"), (42f, 62f, 26f, 26f, 29f, 20f, "05") })
                OnGround(ground, falls, "Snow-loaded cliff", Cliff + piece, x, z, yaw,
                    new Vector3(width, height, depth), sink: 1.1f);

            // Closely spaced shafts run from the cliff face into the plunge bed, with asymmetric lengths.
            foreach (var (x, z, yaw, width, height) in new[] { (-15f, 46f, -12f, 6.1f, 15f), (-10f, 45f, -5f, 7f, 23f),
                (-4f, 45f, 5f, 8f, 30f), (2f, 46f, 9f, 7.3f, 26f), (8f, 47f, 14f, 6.6f, 19f),
                (13f, 49f, 18f, 5.8f, 11f) })
            {
                var ice = OnGround(ground, falls, "Frozen cascade", SnowPeak + "02", x, z, yaw,
                    new Vector3(width, height, 8.2f), sink: 0.65f);
                if (!ice) continue;
                var b = BoundsOf(ice);
                PointLight(falls, "Blue light on the ice", At(b.center.x, b.min.z - 2.1f, b.min.y + 4.4f),
                    Hex("91D8FF"), 10f, 11f, false);
            }

            var debris = Group(root, "Ice spires and buried sentinels");
            foreach (var (x, z, yaw, h) in new[] { (-13f, 38f, 25f, 3.9f), (-17f, 45f, -33f, 5.4f), (13f, 40f, 64f, 4.2f),
                (22f, 48f, 28f, 6.5f), (-34f, 31f, 96f, 5.9f), (35f, 20f, 16f, 5.6f), (36f, -27f, 144f, 4.1f),
                (-31f, -32f, -38f, 4.8f), (-10f, -46f, -90f, 3.5f), (18f, -47f, 64f, 4.7f) })
                OnGround(ground, debris, "Ice spires", SnowPeak + "03", x, z, yaw,
                    new Vector3(h * 0.48f, h, h * 0.38f), sink: 0.35f);
            foreach (var (x, z, yaw, statue) in new[] { (-10f, 35f, 169f, "03_Damaged_01"), (10f, 38f, 207f, "04_Damaged_01"),
                (-35f, 21f, 129f, "01_Damaged_01"), (34f, -18f, 258f, "03_Damaged_01") })
                OnGround(ground, debris, "Snow-buried sentinel", DFO + "Props/SM_Prop_Statue_" + statue,
                    x, z, yaw, Vector3.zero, 3.1f, 0.95f);

            foreach (var p in new[] { At(-10, 37), At(7, 37), At(-23, 36), At(23, 38),
                At(-36, -10), At(36, 10), At(12, -38), At(-14, -38) })
            {
                if (!ground.TryHeight(p.x, p.z, out float y))
                {
                    Debug.LogWarning($"Hoarfell has no ground below snowfall at {p:F2}; skipped.");
                    continue;
                }
                var snow = Air(falls, "Drifting snow", DFA + "FX/FX_Snow_01",
                    At(p.x, p.z, y + 5.8f), 1f, "E8F7FF", 0.82f);
                foreach (var emitter in snow.GetComponentsInChildren<ParticleSystem>())
                {
                    var main = emitter.main;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 6.5f);
                    main.startSpeed = 0f;
                    main.startSize3D = false;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
                    main.maxParticles = 180;
                    var shape = emitter.shape;
                    shape.shapeType = ParticleSystemShapeType.Box;
                    shape.rotation = Vector3.zero;
                    shape.scale = new Vector3(13f, 1.5f, 9f);
                    var drift = emitter.velocityOverLifetime;
                    drift.enabled = true;
                    drift.space = ParticleSystemSimulationSpace.World;
                    drift.x = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
                    drift.y = new ParticleSystem.MinMaxCurve(-1f, -0.75f);
                    drift.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.15f);
                    var emission = emitter.emission;
                    emission.rateOverTime = 22f;
                }
            }
        }

        static Scene Open(string scene) => EditorSceneManager.OpenScene(SceneDir + scene + ".unity", OpenSceneMode.Single);

        static BattleMarkers Markers(Scene scene) => scene.GetRootGameObjects()
            .Select(root => root.GetComponent<BattleMarkers>()).Single(markers => markers);

        static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        static ArenaVariant AddVariant(Transform parent, string province, bool isBase)
        {
            var variant = Group(parent, Prefix + province).gameObject.AddComponent<ArenaVariant>();
            variant.province = province;
            variant.isBase = isBase;
            variant.hide = Array.Empty<GameObject>();
            return variant;
        }

        static void Hide(ArenaVariant variant, IEnumerable<Transform> targets)
        {
            variant.hide = targets.Where(t => t).Select(t => t.gameObject).Distinct().ToArray();
            foreach (var target in variant.hide)
                if (target.GetComponentInChildren<Collider>(true))
                    throw new InvalidDataException("Variant hide list contains a collider under " + target.name);
        }

        static void LightMood(ArenaVariant variant, string fog, float density, string sky, string equator, string ground,
            string sun, float intensity)
        {
            variant.lighting = true;
            variant.fogColor = Hex(fog);
            variant.fogDensity = density;
            variant.ambientSky = Hex(sky);
            variant.ambientEquator = Hex(equator);
            variant.ambientGround = Hex(ground);
            variant.sunColor = Hex(sun);
            variant.sunIntensity = intensity;
        }

        static Vector3 At(float x, float z, float y = 0) => new Vector3(x, y, z);

        static GameObject Model(Transform parent, string label, string path, bool effect = false,
            Vector3 at = default, float scale = 1f)
        {
            var go = Put(path, parent, at, scale: scale, shadow: !effect, pivot: true, isStatic: !effect);
            if (!go)
                throw new FileNotFoundException("Missing Synty prefab " + path + ".prefab");
            go.name = label;
            foreach (var child in go.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = 2;
            return go;
        }

        static GameObject Air(Transform parent, string label, string path, Vector3 at, float scale, string tint, float alpha)
        {
            var go = Model(parent, label, path, true, at, scale);
            TintParticles(go, Hex(tint), alpha);
            return go;
        }

        // Synty's timber beams run along local X. Preserve that grain and broken-end direction when turning them upright.
        static GameObject Beam(Transform parent, string label, string path, Vector3 from, Vector3 to, float width, float depth)
        {
            var run = to - from;
            return Fit(parent, label, path, (from + to) * 0.5f, new Vector3(run.magnitude, width, depth),
                Quaternion.FromToRotation(Vector3.right, run.normalized), centred: true);
        }

        static GameObject Fit(Transform parent, string label, string path, Vector3 at, Vector3 size, float yaw = 0f, float height = 0f)
            => Fit(parent, label, path, at, size, Quaternion.Euler(0, yaw, 0), height: height);

        static GameObject Fit(Transform parent, string label, string path, Vector3 at, Vector3 size, Quaternion rotation,
            bool centred = false, float height = 0f)
        {
            var go = Model(parent, label, path);
            var b = BoundsOf(go);
            float uniform = height > 0f ? height / Mathf.Max(b.size.y, 0.01f) : 1f;
            float Scale(float target, float current) => target > 0f && current > 0.01f ? target / current : uniform;
            go.transform.localScale = new Vector3(Scale(size.x, b.size.x), Scale(size.y, b.size.y), Scale(size.z, b.size.z));
            go.transform.rotation = rotation;
            b = BoundsOf(go);
            var anchor = centred ? b.center : At(b.center.x, b.center.z, b.min.y);
            go.transform.position += at - anchor;
            return go;
        }

        static GameObject OnGround(GroundProbe ground, Transform parent, string label, string path, float x, float z,
            float yaw, Vector3 size, float height = 0f, float sink = 0.12f)
        {
            var go = Fit(parent, label, path, At(x, z), size, yaw, height: height);
            var bounds = BoundsOf(go);
            if (ground.TryFootprint(bounds, out float y))
            {
                go.transform.position += Vector3.up * (y - bounds.min.y - sink);
                return go;
            }
            Debug.LogWarning($"{label} has no visible ground at ({x:F1}, {z:F1}); skipped.");
            Object.DestroyImmediate(go);
            return null;
        }

        // The large, visible outfields are render meshes. Cook temporary probes just for their actual surfaces.
        sealed class GroundProbe : IDisposable
        {
            readonly List<MeshCollider> probes = new List<MeshCollider>();

            public GroundProbe(params Transform[] surfaces)
            {
                foreach (var surface in surfaces)
                {
                    if (!surface || !surface.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh)
                        continue;
                    var go = new GameObject("D2 temporary ground probe") { hideFlags = HideFlags.HideAndDontSave };
                    go.transform.SetParent(surface, false);
                    var probe = go.AddComponent<MeshCollider>();
                    probe.sharedMesh = filter.sharedMesh;
                    probes.Add(probe);
                }
                Physics.SyncTransforms();
            }

            public float Height(float x, float z, float from = 180f)
            {
                if (TryHeight(x, z, out float y, from)) return y;
                throw new InvalidDataException($"No visible ground under D2 prop at ({x:F1}, {z:F1}).");
            }

            public bool TryHeight(float x, float z, out float y, float from = 180f)
            {
                var ray = new Ray(At(x, z, from), Vector3.down);
                y = float.NegativeInfinity;
                foreach (var probe in probes)
                    if (probe.Raycast(ray, out var hit, 380f))
                        y = Mathf.Max(y, hit.point.y);
                return !float.IsNegativeInfinity(y);
            }

            public bool TryFootprint(Bounds bounds, out float y)
            {
                float x = bounds.center.x, z = bounds.center.z;
                if (!TryHeight(x, z, out y)) return false;
                if (bounds.size.x <= 2f || bounds.size.z <= 2f) return true;
                foreach (float sx in new[] { -0.65f, 0.65f })
                    foreach (float sz in new[] { -0.65f, 0.65f })
                    {
                        if (!TryHeight(x + bounds.extents.x * sx, z + bounds.extents.z * sz, out float corner))
                            return false;
                        y = Mathf.Min(y, corner);
                    }
                return true;
            }

            public void Dispose()
            {
                foreach (var probe in probes)
                    if (probe)
                        Object.DestroyImmediate(probe.gameObject);
            }
        }
    }
}
