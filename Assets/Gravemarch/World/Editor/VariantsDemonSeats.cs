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
using static ArenaDemon;
using static R35FieldKit;
using static WorldKit;

namespace Gravemarch.WorldEditor
{
    public static class VariantsDemonSeats
    {
        const string Output = "Logs/variants_dec6";
        const string Basalt = Env + "SM_Env_Cliff_Basalt_";
        const string Rock = DRE + "SM_Env_Rock_Cliff_";
        const string Floor = DRE + "SM_Env_Dwarf_Floor_02";
        const string Chain = DRP + "SM_Prop_Dwarf_Chain_01";
        const string Bowl = FProps + "SM_Prop_Brazier_02";
        static readonly Color SulphurGold = Hex("D8C040"), EmberGold = Hex("FFAC58"), BrassGold = Hex("FFDA78");

        static readonly (string arena, string baseName, (string name, Action<Exterior> dress)[] variants)[] Fields =
        {
            ("CinderSeat", "The Cinder Seat", new (string, Action<Exterior>)[]
                { ("Slag Steps", SlagSteps), ("The Sanguine Stair", SanguineStair) }),
            ("ChainedRing", "The Chained Ring", new (string, Action<Exterior>)[] { ("Wyrdmouth", Wyrdmouth) }),
            ("Thornwald", "Thornwald", new (string, Action<Exterior>)[] { ("Hagsbrake", Hagsbrake) }),
            ("Ironmaw", "Ironmaw", new (string, Action<Exterior>)[] { ("The Weighing Yard", WeighingYard) })
        };

        public static void Build()
        {
            foreach (var (arena, baseName, variants) in Fields)
            {
                string path = ScenePath(arena);
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var field = FindField(scene);
                var container = scene.GetRootGameObjects().SingleOrDefault(g => g.name == "Variants");
                if (!container) container = new GameObject("Variants");
                var names = variants.Select(v => v.name).Prepend(baseName).ToArray();
                foreach (var child in container.transform.Cast<Transform>().ToArray())
                    if (names.Any(name => child.name == "Variant: " + name))
                        Object.DestroyImmediate(child.gameObject);

                NewVariant(container.transform, baseName, true);
                var surfaces = field.transform.Find("Landscape").GetComponentsInChildren<MeshFilter>()
                    .Where(m => m.sharedMesh && m.GetComponent<MeshRenderer>()).Select(m => m.transform).ToArray();
                if (surfaces.Length == 0)
                    throw new InvalidOperationException(path + " has no landscape meshes to sample.");

                using (var ground = new GroundSnap(surfaces))
                {
                    foreach (var (name, dress) in variants)
                    {
                        var variant = NewVariant(container.transform, name, false);
                        var exterior = new Exterior(field, variant, ground, arena == "CinderSeat");
                        dress(exterior);
                        exterior.Finish();
                        variant.gameObject.SetActive(false);
                    }
                }
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new IOException("Could not save " + path);
                Debug.Log($"[Lane D4] Built {names.Length} province looks in {scene.name}.");
            }
        }

        public static void Shots()
        {
            bool asyncShaders = ShaderUtil.allowAsyncCompilation;
            string opened = null;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                string dir = R35SceneryShots.OutputDirectory(Output, "2026-12-06");
                foreach (var (arena, baseName, variants) in Fields)
                {
                    foreach (var province in variants.Select(v => v.name).Prepend(baseName))
                    {
                        // Load the authored lighting before every sample, as battle scene entry does.
                        var scene = EditorSceneManager.OpenScene(ScenePath(arena), OpenSceneMode.Single);
                        opened = scene.path;
                        var root = scene.GetRootGameObjects().Single(g => g.name == "Variants");
                        ArenaVariant.Select(province);
                        var selected = root.GetComponentsInChildren<ArenaVariant>().Single();
                        if (selected.province != province)
                            throw new InvalidOperationException($"Selected {selected.province} in {scene.name}; expected {province}.");

                        var cameraObject = new GameObject("Variant review camera") { hideFlags = HideFlags.HideAndDontSave };
                        try
                        {
                            var camera = cameraObject.AddComponent<Camera>();
                            camera.tag = "MainCamera";
                            camera.allowHDR = true;
                            camera.nearClipPlane = 0.1f;
                            camera.farClipPlane = 620f;
                            camera.aspect = 16f / 9f;
                            camera.clearFlags = CameraClearFlags.Skybox;
                            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                            var field = FindField(scene);
                            ReviewPose(camera, field.centre);
                            if (arena == "Ironmaw")
                            {
                                // Keep the entire balance in the skyline still for both province looks.
                                camera.transform.position -= Vector3.forward * 16f;
                                camera.transform.rotation = Quaternion.Euler(14f, 0f, 0f);
                                camera.fieldOfView = 58f;
                            }
                            SimulateParticles(6f);
                            string key = scene.name + "_" + province;
                            Shot(camera, dir, key);
                            var feet = field.centre + Vector3.forward * (field.radius - 4f);
                            VariantsHarrowFenVesper.CameraCPose(camera, feet, 0f, far: true);
                            Shot(camera, dir, key + "_far");
                        }
                        finally { Object.DestroyImmediate(cameraObject); }
                    }
                }
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = asyncShaders;
                if (opened != null) EditorSceneManager.OpenScene(opened, OpenSceneMode.Single);
            }
        }

        static void ReviewPose(Camera camera, Vector3 centre)
        {
            // Use the CameraRig shoulder-to-C blend at a wheel position that frames the skyline.
            Vector3 feet = centre + Vector3.forward * 3f;
            R35FieldShots.GamePose(camera, feet, 0f, false);
            const float shoulderDistance = 5.2f;
            float blend = Mathf.SmoothStep(0f, 1f, 0.35f);
            var shoulderFocus = camera.transform.position + camera.transform.forward * shoulderDistance;
            var chaseFocus = feet + Vector3.up + Vector3.forward * 2.5f;
            var rotation = Quaternion.Euler(Mathf.Lerp(14f, 37.5f, blend), 0f, 0f);
            var eye = Vector3.Lerp(shoulderFocus, chaseFocus, blend)
                - rotation * Vector3.forward * Mathf.Lerp(shoulderDistance, 18f, blend);
            camera.transform.SetPositionAndRotation(eye, rotation);
            camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, 58f, blend);
        }

        static string ScenePath(string arena) => SceneDir + "Battle_" + arena + ".unity";

        static BattleMarkers FindField(Scene scene) =>
            scene.GetRootGameObjects().Select(g => g.GetComponent<BattleMarkers>()).Single(b => b);

        static ArenaVariant NewVariant(Transform container, string name, bool isBase)
        {
            var variant = Group(container, "Variant: " + name).gameObject.AddComponent<ArenaVariant>();
            variant.province = name;
            variant.isBase = isBase;
            variant.hide = Array.Empty<GameObject>();
            return variant;
        }

        static void SlagSteps(Exterior yard)
        {
            ReplaceFoundry(yard);
            yard.SetLight("624023", 0.015f, "80634A", "50301E", "382418", "FFB16B", 0.78f);
            yard.OuterRing((i, angle, at) =>
            {
                yard.Ground(Basalt + (i % 2 == 0 ? "03" : "04"), at, new Vector3(24f, 8f + i % 4 * 3f, 13f), angle);
                yard.Ground(DRE + "SM_Env_Ore_Pile_01", at * 0.82f, new Vector3(5f, 2f, 5f), angle + 31f);
            }, 74f);

            var works = Group(yard.Root, "Quarry terraces and lava falls");
            yard.Footway(49.2f, 4.8f, -0.26f, works);
            yard.Footway(54.5f, 6f, -0.52f, works);
            var stop = yard.Ground(Basalt + "04", At(0f, 59.4f), new Vector3(12f, 4f, 6f), 12f, works);
            if (stop) stop.name = "Collapsed quarry heading";

            foreach (int side in new[] { -1, 1 })
            {
                float x = side * (side < 0 ? 17f : 20f);
                float z = side < 0 ? 49f : 52f;
                for (int tier = 0; tier < 3; tier++)
                {
                    float faceZ = z + tier * 6.4f;
                    yard.Ground(Basalt + (tier == 1 ? "02" : "01"), At(x + side * tier * 1.8f, faceZ),
                        new Vector3(23f - tier * 1.6f, 4.2f + tier * 3.2f, 9.5f), side * (3f + tier * 3f), works);
                }
                var fall = At(x - side * 4f, z - 4.8f);
                if (!yard.TryHeight(fall, out float baseY)) continue;
                yard.Fit(DRE + "SM_Env_Lava_Flow_01", fall + Vector3.up * (baseY - 0.04f),
                    new Vector3(2.4f, 5.2f, 3.2f), 0f, works);
                yard.Fit(DRE + "SM_Env_Lava_Plane_01", fall + new Vector3(0f, baseY + 0.04f, -2f),
                    new Vector3(4.5f, 0.08f, 6f), 0f, works, shadow: false);
                yard.Particles(Fx + "FX_Fog_01", fall + Vector3.up * (baseY + 0.35f), 0.75f, Hex("D59456"), 0.46f);
                yard.Lamp("Fall glow", fall + Vector3.up * (baseY + 2.1f), EmberGold, 13f, 15f);
                yard.Fit(DRE + "SM_Env_Dwarf_Lava_Duct_01", fall + new Vector3(0f, baseY + 4.6f, 2.4f),
                    new Vector3(3.2f, 0.8f, 4.8f), 0f, works);

                yard.Prop(DRP + "SM_Prop_Dwarf_Crane_01", At(side * 32f, z - 5f), side * 23f + 180f, 9f, works);
                yard.Prop(FProps + "SM_Prop_Chain_Pile_01", At(side * 29f, z - 7f), side * 23f, 0.76f, works);
                yard.Prop(DRP + "SM_Prop_Dwarf_Cart_01", At(side * 11f, z - 9f), side * 26f, 1.6f, works);
            }
        }

        static void SanguineStair(Exterior yard)
        {
            ReplaceFoundry(yard);
            yard.SetLight("503A27", 0.011f, "8A7352", "58432E", "39291C", "FFDDB0", 0.82f);
            yard.OuterRing((i, angle, at) =>
            {
                yard.Ground(Basalt + (i % 2 == 0 ? "01" : "04"), at, new Vector3(21f, 9f + i % 4 * 3f, 14f), angle);
                yard.Ground(DRE + "SM_Env_Dwarf_Pillar_03", at * 0.88f, new Vector3(3.1f, 9f + i % 3 * 2f, 3.1f), angle + 14f);
            }, 81f);

            var temple = Group(yard.Root, "Temple stair and bronze gate");
            const string stairs = DRE + "SM_Env_Dwarf_Stairs_01";
            float foot = -0.26f;
            for (int flight = 0; flight < 3; flight++)
            {
                float z = 50.55f + flight * 8.15f;
                float width = 15f - flight;
                yard.Plinth(At(0f, z), new Vector2(width + 0.25f, 7.65f), foot, temple);
                yard.Fit(stairs, At(0f, z, foot - 0.18f), new Vector3(width, 2.42f, 7.6f), 180f, temple);
                foot += 2.24f;
                yard.Plinth(At(0f, z + 4.02f), new Vector2(width, 0.76f), foot, temple);
                foreach (int side in new[] { -1, 1 })
                {
                    var shoulder = At(side * (width * 0.5f + 1.3f), z + 1.85f);
                    yard.Plinth(shoulder, new Vector2(2.8f, 7.2f), foot - 0.35f, temple,
                        Basalt + (flight % 2 == 0 ? "03" : "04"));
                    var brazier = yard.Fit(Bowl, shoulder + Vector3.up * (foot - 0.45f),
                        new Vector3(1.55f, 1.35f, 1.55f), 0f, temple);
                    yard.Hearth(brazier, EmberGold, 0.44f);
                }
            }
            yard.Plinth(At(0f, 72.3f), new Vector2(15.7f, 4.1f), foot, temple);
            var portal = yard.Fit(DRE + "SM_Env_Dwarf_Gate_01", At(0f, 73f, foot - 0.14f),
                new Vector3(13.2f, 9.8f, 4.1f), 180f, temple);
            var front = BoundsOf(portal).min.z;
            foreach (int side in new[] { -1, 1 })
            {
                yard.Ground(Basalt + "02", At(side * 11.6f, 69f), new Vector3(9f, 12f, 11f), side * 6f, temple);
                yard.Fit(Props + "SM_Prop_Flag_Light_01", At(side * 4.65f, front - 0.10f, foot + 2.9f),
                    new Vector3(2.12f, 4.55f, 0.22f), 180f, temple, shadow: false);
                yard.Lamp("Bronze gate light", At(side * 3.3f, front - 1.1f, foot + 2.2f), BrassGold, 10f, 8f);
            }
        }

        static void ReplaceFoundry(Exterior yard)
        {
            yard.Hide("Architecture/The Tyrant's seat", "Architecture/Wheel house", "Architecture/Smelter 1",
                "Architecture/Smelter 2", "Architecture/Smelter 3", "Architecture/Slag banks and ruined walls",
                "Architecture/Outer furnace ruins");
            yard.HideExteriorLights(40f);
        }

        static void Wyrdmouth(Exterior yard)
        {
            yard.Hide("Architecture/The great ring", "Architecture/Bare rock");
            yard.HideExteriorLights(37f, "Ring fire", "Ring fire (inside)");
            yard.SetLight("49442B", 0.014f, "777958", "4A4D32", "36311F", "D6D9AD", 0.64f);
            yard.OuterRing((i, angle, at) =>
            {
                yard.Ground(Rock + (i % 2 == 0 ? "01" : "02"), at, new Vector3(25f, 12f + i % 4 * 4f, 13f), angle);
                yard.Ground(Basalt + "04", at * 0.84f, new Vector3(12f, 5f + i % 3, 10f), angle + 18f);
            }, 69f);

            var cave = Group(yard.Root, "The cave mouth");
            var arch = yard.Ground(Rock + "Arch_01", At(0f, 49.5f), new Vector3(30f, 13.2f, 10.2f), 0f, cave);
            var rearArch = yard.Ground(Rock + "Arch_02", At(1.6f, 61f), new Vector3(33f, 16.8f, 10f), -9f, cave);
            if (arch) yard.Stalactites(arch, cave, At(0f, 49.5f), 10.4f);
            if (rearArch) yard.Stalactites(rearArch, cave, At(1.6f, 61f), 12.5f);

            // The rock shelves rise above the existing apron. The gold-lit floor between them reads as a cut.
            for (int i = 0; i < 5; i++)
            {
                float z = 54f + i * 5.4f;
                float mid = 1.8f * Mathf.Sin(i * 0.85f);
                foreach (int side in new[] { -1, 1 })
                {
                    var shelf = At(mid + side * (10.4f + (i % 2) * 1.55f), z + side * 1.15f);
                    yard.Ground(Basalt + (side < 0 ? "02" : "03"), shelf, new Vector3(11.6f, 5.6f + i % 3, 8.4f),
                        side * (11f + i * 3f), cave);
                }
                var bottom = At(mid, z);
                if (!yard.TryHeight(bottom, out float y)) continue;
                bottom.y = y + 0.58f;
                yard.Lamp("Sulphur in the chasm", bottom, SulphurGold, 11f, 13f);
                if (i % 2 == 0)
                    yard.Particles(Fx + "FX_Fog_01", bottom, 1.05f, SulphurGold, 0.46f);
            }
        }

        static void Hagsbrake(Exterior yard)
        {
            yard.Hide("Architecture/The hag-tree", "Architecture/The wood");
            yard.HideExteriorLights(37f, "Witchfire", "Hag-tree lantern light", "Hut window");
            yard.HideEffect("FX_Fire_Small_02");
            yard.SetLight("4C5535", 0.019f, "718255", "4F6240", "343821", "CFD4A0", 0.71f);
            yard.OuterRing((i, angle, at) =>
            {
                yard.Prop(DRE + "SM_Env_Tree_Dead_Windswept_01", at, angle + 65f, 11f + i % 5 * 2f);
                yard.Prop(DRE + "SM_Env_Tree_Dead_Windswept_02", at * 0.89f, angle - 40f, 6f + i % 4 * 1.5f);
                yard.Prop(SWM + "SM_Env_Swamp_Tree_Root_Preset_01", at * 0.81f, angle, 2.6f);
            }, 63f);

            var hollow = Group(yard.Root, "Stilt cottages");
            foreach (var (x, z, yaw, height) in new[] { (-14f, 44f, 173f, 8.4f), (13f, 46f, 200f, 8.1f), (0f, 59f, 185f, 9f), (-27f, 53f, 155f, 6.8f) })
            {
                // This authored shack mesh includes the timber stilts.
                var hut = yard.Prop(SWM + "SM_Bld_Shack_Swamp_01", At(x, z), yaw, height, hollow);
                if (!hut) continue;
                var hb = BoundsOf(hut);
                var fireAt = At(x + (x < 0 ? 1.8f : -1.8f), hb.min.z - 1.4f);
                var pot = yard.Prop(FProps + "SM_Prop_Cauldron_02", fireAt, yaw, 1.65f, hollow);
                if (pot) yard.Hearth(pot, SulphurGold, 0.65f);
                yard.Lamp("Witch hut window", At(hb.center.x, hb.min.z - 0.8f, hb.min.y + height * 0.58f), SulphurGold, 9f, 6f);

                const string timber = DRP + "SM_Prop_Camp_Wood_Pole_01";
                float side = x < 0 ? -1f : 1f;
                var support = yard.Ground(timber, At(x + side * 5.2f, hb.min.z - 0.3f),
                    new Vector3(0.59f, 5.7f, 0.57f), 0f, hollow);
                if (!support) continue;
                var sb = BoundsOf(support);
                var crossbeam = yard.Fit(timber, Vector3.zero, new Vector3(0.40f, 2.5f, 0.46f), 0f, hollow);
                crossbeam.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                var beamCentre = At(sb.center.x + side * 0.90f, sb.center.z, sb.max.y - 0.27f);
                crossbeam.transform.position += beamCentre - BoundsOf(crossbeam).center;
                var hanger = At(sb.center.x + side * 1.9f, sb.center.z, sb.max.y - 0.46f);
                yard.Fit(Chain, hanger - Vector3.up * 1.45f, new Vector3(0.15f, 1.5f, 0.15f), 0f, hollow, shadow: false);
                yard.Fit(Props + "SM_Prop_Gibbet_01_Cage_01", hanger - Vector3.up * 3.35f,
                    new Vector3(1.35f, 1.93f, 1.35f), yaw, hollow, shadow: false);

                yard.Particles(Fx + "FX_Fog_01", At(x, z, hb.min.y + 0.68f), 1.45f, Hex("B2BA7C"), 0.45f);
                yard.Prop(Env + "SM_Env_Plant_Grass_02", fireAt + Vector3.right * 2f, yaw, 1.1f, hollow, shadow: false);
            }
        }

        static void WeighingYard(Exterior yard)
        {
            yard.Hide("Architecture/The giant", "Architecture/Quarry", "Lighting/PostFX");
            yard.HideExteriorLights(38f, "Smelter glow");
            yard.SetLight("776139", 0.0105f, "B09965", "806537", "4C3717", "FFE3A0", 1.13f);
            yard.OuterRing((i, angle, at) =>
            {
                yard.Ground(Rock + (i % 2 == 0 ? "01" : "03"), at, new Vector3(23f, 8f + i % 5 * 2f, 12f), angle);
                yard.Ground(DRE + "SM_Env_Rock_Flat_01", at * 0.82f, new Vector3(11f, 3.7f, 8f), angle + 19f);
                if (i % 2 != 0 && at.z < 24f)
                {
                    var bench = at * 0.67f;
                    yard.Prop(DRP + "SM_Prop_Dwarf_Cart_02", bench, angle + 42f, 1.65f);
                    yard.Prop(Props + "SM_Prop_Sack_03", bench + Polar(angle + 90f, 2.1f), angle, 0.7f);
                }
            }, 69f);

            var postAt = At(0f, 50.5f);
            if (yard.TryHeight(postAt, out float postY))
                BuildBalance(yard, postAt, postY);

            var house = Group(yard.Root, "Counting houses and tithe carts");
            yard.Ground(DRB + "SM_Bld_Dwarf_Building_02", At(21f, 42f), new Vector3(11f, 8.8f, 7.1f), 188f, house);
            yard.Ground(DRB + "SM_Bld_Dwarf_Building_01", At(-22f, 42f), new Vector3(10f, 7.2f, 6.9f), 158f, house);
            yard.Ground(DRB + "SM_Bld_Dwarf_Building_02", At(41f, 15f), new Vector3(10f, 7.5f, 7f), 270f, house);
            yard.Ground(DRB + "SM_Bld_Dwarf_Building_01", At(-41f, 14f), new Vector3(9f, 7f, 7f), 90f, house);
            foreach (var (x, z, yaw) in new[] { (-14f, 35f, -22f), (14f, 35.5f, 36f), (24f, 35f, 72f),
                (-22f, 35f, -51f), (35f, 15f, 116f), (-35f, 15f, -116f) })
            {
                yard.Prop(DRP + "SM_Prop_Dwarf_Cart_01", At(x, z), yaw, 1.85f, house);
                yard.Prop(Props + "SM_Prop_Sack_01", At(x + 2f, z - 1.05f), yaw + 9f, 0.92f, house);
                yard.Prop(Props + "SM_Prop_Sack_03", At(x + 2.65f, z - 0.35f), yaw - 32f, 0.54f, house);
                var pole = yard.Ground(DRP + "SM_Prop_Camp_Wood_Pole_01", At(x - 1f, z + 2.8f),
                    new Vector3(0.31f, 3.8f, 0.31f), yaw, house);
                if (!pole) continue;
                var pb = BoundsOf(pole);
                var lantern = At(pb.center.x, pb.min.z - 0.18f, pb.max.y - 0.7f);
                yard.Fit(DRP + "SM_Prop_Camp_Lantern_01", lantern, new Vector3(0.52f, 0.72f, 0.52f), yaw, house);
                yard.Lamp("Brass yard lantern", lantern - new Vector3(0f, 0.1f, 0.35f), BrassGold, 11f, 13f);
            }
        }

        static void BuildBalance(Exterior yard, Vector3 postAt, float postY)
        {
            var scale = Group(yard.Root, "Great tithe balance");
            if (!yard.Plinth(postAt, new Vector2(9f, 4.6f), postY + 0.95f, scale)) return;
            yard.Fit(DRE + "SM_Env_Dwarf_Pillar_03", postAt + Vector3.up * (postY + 0.82f),
                new Vector3(2.9f, 16.3f, 2.7f), 0f, scale);
            var axle = postAt + Vector3.up * (postY + 17.05f);
            var tilt = Quaternion.Euler(0f, 0f, -8f);
            var beam = yard.Fit(DRE + "SM_Env_Dwarf_Beam_01", axle, new Vector3(25f, 1.65f, 1.05f), 0f, scale);
            beam.transform.rotation = tilt;
            beam.transform.position += axle - BoundsOf(beam).center;
            yard.Fit(DRP + "SM_Prop_Dwarf_Chain_Clasp_01", axle - Vector3.up * 1.08f,
                new Vector3(2.5f, 2.15f, 1.85f), 0f, scale);
            foreach (int side in new[] { -1, 1 })
            {
                var tip = axle + tilt * new Vector3(side * 11f, -0.64f, 0f);
                var fork = new Vector3(tip.x, postY + (side < 0 ? 7f : 5.5f), tip.z);
                yard.ChainBetween(tip, fork, scale);
                var pan = yard.Fit(Props + "SM_Prop_Bowl_03", fork - Vector3.up * 2.6f,
                    new Vector3(6f, 1.35f, 5.1f), 0f, scale);
                for (int i = 0; i < 3; i++)
                {
                    var rim = BoundsOf(pan).center + Polar(20f + i * 120f, 2.3f) + Vector3.up * 0.56f;
                    yard.ChainBetween(fork, rim, scale);
                }
                yard.Lamp("Light on the tithe pan", fork + new Vector3(0f, -1.8f, -2.6f), BrassGold, 8.5f, 10f);
            }
        }

        sealed class Exterior
        {
            readonly BattleMarkers field;
            readonly ArenaVariant variant;
            readonly GroundSnap ground;
            readonly bool seat;
            readonly HashSet<GameObject> hidden = new HashSet<GameObject>();
            public Transform Root => variant.transform;

            public Exterior(BattleMarkers field, ArenaVariant variant, GroundSnap ground, bool seat)
            {
                this.field = field;
                this.variant = variant;
                this.ground = ground;
                this.seat = seat;
                // The old baked proxies contain silhouettes of exterior props this look removes.
                Hide("Shadows");
            }

            public void Hide(params string[] paths)
            {
                foreach (string path in paths)
                {
                    var item = field.transform.Find(path);
                    if (item && item.gameObject.activeSelf) hidden.Add(item.gameObject);
                }
            }

            public void HideExteriorLights(float distance, params string[] exactNames)
            {
                var lights = field.transform.Find("Lighting");
                foreach (var light in lights.GetComponentsInChildren<Light>())
                {
                    var p = light.transform.position - field.centre;
                    if (light == RenderSettings.sun || !light.gameObject.activeSelf) continue;
                    if (exactNames.Contains(light.name) || light.type == LightType.Directional || p.x * p.x + p.z * p.z > distance * distance)
                        hidden.Add(light.gameObject);
                }
                foreach (Transform effect in lights.Find("Atmosphere"))
                {
                    var p = effect.position - field.centre;
                    if (effect.gameObject.activeSelf && p.x * p.x + p.z * p.z > distance * distance)
                        hidden.Add(effect.gameObject);
                }
            }

            public void HideEffect(string name)
            {
                foreach (Transform effect in field.transform.Find("Lighting/Atmosphere"))
                    if (effect.name == name && effect.gameObject.activeSelf) hidden.Add(effect.gameObject);
            }

            public void SetLight(string fog, float density, string sky, string horizon, string earth, string sun, float intensity)
            {
                variant.lighting = true;
                variant.fogColor = Hex(fog);
                variant.fogDensity = density;
                variant.ambientSky = Hex(sky);
                variant.ambientEquator = Hex(horizon);
                variant.ambientGround = Hex(earth);
                variant.sunColor = Hex(sun);
                variant.sunIntensity = intensity;
            }

            public void OuterRing(Action<int, float, Vector3> place, float distance)
            {
                for (int i = 0; i < 16; i++)
                {
                    // Offset from each cardinal road. Stagger the skyline in depth and height.
                    float bearing = 12f + i * 22.5f + 3f * Mathf.Sin(i * 2.2f);
                    if (ToMouth(bearing) < 11f) continue;
                    place(i, bearing, Polar(bearing, distance + 6f * Mathf.Sin(i * 1.9f)));
                }
            }

            public bool TryHeight(Vector3 p, out float y)
            {
                if (ground.TryHeight(p, out y)) return true;
                Debug.LogWarning($"{variant.province} has no terrain at {p:F2}; skipped.");
                return false;
            }

            public bool Plinth(Vector3 at, Vector2 size, float top, Transform parent, string prefab = Floor, float yaw = 0f)
            {
                var go = Fit(prefab, at, new Vector3(size.x, 1f, size.y), yaw, parent);
                var b = BoundsOf(go);
                if (!ground.TryHeight(b, out float y) || top <= y - 0.17f)
                {
                    Skip(go, "has no support below the plinth top");
                    return false;
                }
                y -= 0.17f;
                go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(1f, top - y, 1f));
                go.transform.position += Vector3.up * (y - BoundsOf(go).min.y);
                return true;
            }

            public void Footway(float z, float depth, float top, Transform parent) =>
                Plinth(At(0f, z), new Vector2(8f, depth), top, parent);

            public GameObject Ground(string prefab, Vector3 at, Vector3 size, float yaw, Transform parent = null)
            {
                var go = Fit(prefab, at, size, yaw, parent);
                return Seat(go);
            }

            public GameObject Prop(string prefab, Vector3 at, float yaw, float height, Transform parent = null, bool shadow = true)
            {
                var go = Put(prefab, parent ? parent : Root, at, yaw, shadow: shadow);
                if (!go) throw new FileNotFoundException("Missing Synty prefab", prefab + ".prefab");
                FitHeight(go, height);
                return Seat(go);
            }

            GameObject Seat(GameObject go)
            {
                if (!ground.TrySeat(go, 0.1f))
                    return Skip(go, "has no visible ground");
                if (OverlapsFightRim(BoundsOf(go)))
                    return Skip(go, "crosses the fight rim");
                return go;
            }

            GameObject Skip(GameObject go, string reason)
            {
                Debug.LogWarning($"{variant.province}: {go.name} {reason} at {go.transform.position:F2}; skipped.");
                Object.DestroyImmediate(go);
                return null;
            }

            public GameObject Fit(string prefab, Vector3 foot, Vector3 size, float yaw, Transform parent = null, bool shadow = true)
            {
                var go = Put(prefab, parent ? parent : Root, Vector3.zero, pivot: true, shadow: shadow);
                if (!go) throw new FileNotFoundException("Missing Synty prefab", prefab + ".prefab");
                var native = BoundsOf(go).size;
                go.transform.localScale = new Vector3(size.x / Mathf.Max(native.x, 0.01f),
                    size.y / Mathf.Max(native.y, 0.01f), size.z / Mathf.Max(native.z, 0.01f));
                go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                var fitted = BoundsOf(go);
                go.transform.position += foot - new Vector3(fitted.center.x, fitted.min.y, fitted.center.z);
                return go;
            }

            public void Lamp(string name, Vector3 at, Color color, float range, float intensity) =>
                PointLight(Root, name, at, color, range, intensity, false);

            public void Particles(string prefab, Vector3 at, float scale, Color tint, float alpha)
            {
                var go = Put(prefab, Root, at, scale: scale, shadow: false, pivot: true, isStatic: false);
                if (!go) throw new FileNotFoundException("Missing Synty prefab", prefab + ".prefab");
                TintParticles(go, tint, alpha);
                foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
                {
                    var main = ps.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                }
            }

            public void Hearth(GameObject vessel, Color color, float flameSize)
            {
                var b = BoundsOf(vessel);
                var flameAt = new Vector3(b.center.x, b.max.y - 0.1f, b.center.z);
                Particles(PFX + "FX_Fire_Small_02", flameAt, flameSize, color, 0.9f);
                Lamp("Brazier glow", flameAt + Vector3.up * 0.5f, color, 9.5f, 8f);
            }

            public void ChainBetween(Vector3 a, Vector3 b, Transform parent)
            {
                var delta = a - b;
                var chain = Fit(Chain, b, new Vector3(0.23f, delta.magnitude + 0.08f, 0.23f), 0f, parent, shadow: false);
                chain.transform.rotation = Quaternion.FromToRotation(Vector3.up, delta);
                chain.transform.position += (a + b) * 0.5f - BoundsOf(chain).center;
            }

            public void Stalactites(GameObject arch, Transform cave, Vector3 centre, float maxWidth)
            {
                // Sample the rock overhead. Only attach teeth where an upward ray meets the arch.
                var probes = new List<MeshCollider>();
                try
                {
                    foreach (var mesh in arch.GetComponentsInChildren<MeshFilter>())
                    {
                        if (!mesh.sharedMesh) continue;
                        var probe = mesh.gameObject.AddComponent<MeshCollider>();
                        probes.Add(probe);
                        probe.sharedMesh = mesh.sharedMesh;
                    }
                    Physics.SyncTransforms();
                    var bounds = BoundsOf(arch);
                    int count = 0;
                    for (int i = -10; i <= 10; i++)
                    {
                        var origin = centre + new Vector3(i * maxWidth / 10f, 2.6f, Mathf.Sin(i * 5f) * 1.8f);
                        var ray = new Ray(origin, Vector3.up);
                        float y = float.PositiveInfinity;
                        foreach (var probe in probes)
                            if (probe.Raycast(ray, out var hit, bounds.size.y)) y = Mathf.Min(y, hit.point.y);
                        if (float.IsPositiveInfinity(y) || y < 5.5f || i % 4 == 0) continue;
                        float height = 1.4f + Mathf.Abs(Mathf.Sin(i * 4.6f)) * 2.15f;
                        Fit(GENV + "SM_Gen_Env_Stalactite_01", new Vector3(origin.x, y - height + 0.18f, origin.z),
                            new Vector3(height * 0.37f, height, height * 0.35f), i * 29f, cave);
                        count++;
                    }
                    if (count == 0) Debug.LogWarning($"[Lane D4] No hanging rock sockets found on {arch.name}.");
                }
                finally
                {
                    foreach (var probe in probes) if (probe) Object.DestroyImmediate(probe);
                }
            }

            public void Finish()
            {
                variant.hide = hidden.OrderBy(go => go.transform.GetSiblingIndex()).ToArray();
                foreach (var renderer in Root.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!OverlapsFightRim(renderer.bounds)) continue;
                    Debug.LogWarning($"{variant.province}: {renderer.name} crosses the fight rim; skipped.");
                    renderer.enabled = false;
                }
                if (Root.GetComponentsInChildren<Collider>().Length != 0)
                    throw new InvalidOperationException($"{variant.province} still has scenery colliders.");
            }

            bool OverlapsFightRim(Bounds bounds)
            {
                var c = field.centre;
                float x = Mathf.Clamp(c.x, bounds.min.x, bounds.max.x) - c.x;
                float z = Mathf.Clamp(c.z, bounds.min.z, bounds.max.z) - c.z;
                return seat
                    ? Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < 30.3f && Mathf.Abs(x) + Mathf.Abs(z) < 52.43f
                    : x * x + z * z < (Rad + 0.3f) * (Rad + 0.3f);
            }
        }
    }
}
