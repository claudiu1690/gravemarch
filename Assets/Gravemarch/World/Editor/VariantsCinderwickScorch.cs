using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static WorldKit;
using Object = UnityEngine.Object;

namespace Gravemarch.WorldEditor
{
    /// Run after the arena builders and exterior passes, once the scene objects for the hide lists are final.
    public static class VariantsCinderwickScorch
    {
        const string Cinderwick = "Cinderwick", Scorchmoor = "Scorchmoor";
        const string Ashfall = "Ashfall Forge", Wharf = "Soot Wharf", Ashen = "Ashen Down";
        const string RootName = "Variants", ShotDir = "Logs/variants_dec6";
        const string Generated = SceneDir + "Dec6_D3_";
        const string DarkBuilding = DFA + "Building/", DarkProps = DFA + "Props/", DarkEnv = DFA + "Environment/";
        const string FortProps = DFO + "Props/";
        const string Dungeon = "Assets/Synty/PolygonDungeonRealms/Prefabs/";
        const string Dwarf = Dungeon + "Environments/SM_Env_Dwarf_";
        const string DungeonProps = Dungeon + "Props/";
        const string Particles = "Assets/Synty/PolygonParticleFX/Prefabs/";
        const string Dirt = "Assets/Synty/PolygonGeneric/Textures/Generic_Dirt.png";
        const string Smoke = Particles + "FX_Smoke_Black_Large_01";
        static readonly Color Ember = Hex("FFB054");

        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run the variant builders in Edit Mode.");

            MarchFieldCapture.InEditorScenes(() =>
            {
                BuildScene(Cinderwick, new[] { Ashfall, Wharf });
                BuildScene(Scorchmoor, new[] { Ashen });
            });
        }

        static void BuildScene(string province, string[] alternatives)
        {
            var scene = Open(province);
            var field = Field(scene);
            var root = scene.GetRootGameObjects().SingleOrDefault(g => g.name == RootName);
            if (!root)
                root = new GameObject(RootName);

            foreach (Transform child in root.transform.Cast<Transform>().ToArray())
                if (child.name == VariantName(province) || alternatives.Any(n => child.name == VariantName(n)))
                    Object.DestroyImmediate(child.gameObject);

            AddVariant(root.transform, province, Array.Empty<GameObject>(), true);
            if (!RenderSettings.sun)
                throw new InvalidDataException(scene.name + " needs its authored sun before building variants.");

            if (province == Cinderwick)
            {
                using var ground = new GroundSnap(Require(field.transform, "Landscape/Town ground"));
                var forge = AddVariant(root.transform, Ashfall, CinderwickHide(field, false));
                Mood(forge, "715033", .0115f, "665037", "5A3920", "362310", "FFC186", 1.04f);
                BuildForge(forge.transform, ground);
                forge.gameObject.SetActive(false);

                var wharf = AddVariant(root.transform, Wharf, CinderwickHide(field, true));
                Mood(wharf, "344D47", .012f, "476059", "394845", "25291E", "A6C3B3", .77f);
                BuildWharf(wharf.transform, ground);
                wharf.gameObject.SetActive(false);
            }
            else
            {
                var ashen = AddVariant(root.transform, Ashen, AshenHide(scene, field));
                Mood(ashen, "6A3C1C", .008f, "A47540", "78542A", "503013", "FFE0A0", 1.18f);
                var surface = Require(field.transform, "GroundVisual");
                using var ground = new GroundSnap(surface);
                BuildAshen(ashen.transform, surface, ground);
                ashen.gameObject.SetActive(false);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save " + scene.path);
            Debug.Log("[Variants D3] Saved " + scene.name + " with " + string.Join(", ", alternatives.Prepend(province)));
        }

        static string VariantName(string name) => "Variant: " + name;

        static ArenaVariant AddVariant(Transform parent, string name, GameObject[] hide, bool isBase = false)
        {
            var variant = Group(parent, VariantName(name)).gameObject.AddComponent<ArenaVariant>();
            variant.province = name;
            variant.isBase = isBase;
            variant.hide = hide;
            return variant;
        }

        static void Mood(ArenaVariant variant, string fog, float density, string sky, string equator, string ground, string sun, float intensity)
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

        static GameObject[] CinderwickHide(BattleMarkers field, bool wharf)
        {
            var architecture = Require(field.transform, "Architecture");
            var hide = new List<GameObject>();
            foreach (string name in new[] { "Burnt town", "Burnt street yards", "Distant town and ridges" })
            {
                var group = architecture.Find(name);
                if (group)
                    hide.Add(group.gameObject);
            }
            var houses = Require(architecture, "Houses");
            if (wharf)
                hide.Add(houses.gameObject);
            else
                // Open the north sightline from the fight camera to the new forge.
                hide.AddRange(houses.Cast<Transform>().Where(t => NorthHouses(field, BoundsOf(t.gameObject).center))
                    .Select(t => t.gameObject));

            var lights = Require(field.transform, "Lighting");
            foreach (Transform child in lights)
                if (child.name == "Town fire" || child.name == "Street yard brazier" ||
                    child.name == "Witchfire in the chapel" || child.name == "Witchfire on the nave" ||
                    (child.name == "House fire" && (wharf || NorthHouses(field, child.position))) ||
                    (wharf && child.name == "Town fire rim"))
                    hide.Add(child.gameObject);

            foreach (Transform fx in Require(lights, "Atmosphere"))
            {
                Vector3 p = fx.position - field.centre;
                if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) >= 44f || fx.name == "Chimney smoke" ||
                    ((fx.name == "House fire" || fx.name == "House smoke") && (wharf || NorthHouses(field, fx.position))))
                    hide.Add(fx.gameObject);
            }

            var shadows = field.transform.Find("Shadows");
            if (shadows)
                foreach (Transform proxy in shadows)
                {
                    Bounds b = BoundsOf(proxy.gameObject);
                    if (Mathf.Max(Mathf.Abs(b.center.x - field.centre.x) - b.extents.x,
                        Mathf.Abs(b.center.z - field.centre.z) - b.extents.z) >= 44f)
                        hide.Add(proxy.gameObject);
                }
            return hide.ToArray();
        }

        static bool NorthHouses(BattleMarkers field, Vector3 position) =>
            position.z - field.centre.z > field.halfExtents.y + 2f;

        static GameObject[] AshenHide(Scene scene, BattleMarkers field)
        {
            var hide = new List<GameObject> { Require(field.transform, "Backdrop").gameObject };
            hide.AddRange(scene.GetRootGameObjects().Where(g => g.name == CamCHorizon.Root));
            hide.AddRange(Require(field.transform, "Lights").Cast<Transform>()
                .Where(t => t.name == "Lava at the basalt foot").Select(t => t.gameObject));
            hide.Add(Require(field.transform, "Lighting/Reflected lava").gameObject);
            return hide.ToArray();
        }

        static void BuildForge(Transform root, GroundSnap ground)
        {
            var heart = Group(root, "Bellows forge");
            var forge = Prop(heart, ground, Dwarf + "Forge_01", -18, 53, 180, 7.8f);
            var bellows = Prop(heart, ground, DFO + "Vehicles/SM_Veh_Fire_Siphon_01_Bellows_01", -26, 50, 124, 4.7f);
            bellows.name = "Great bellows";
            Heat(heart, At(-18f, 49f, BoundsOf(forge).min.y + 1.6f), 1.2f, 20f, 42f);

            var stacks = Group(root, "Smelters and chimneys");
            var sites = new[] { At(-32, 63), At(19, 51), At(35, 57), At(55, 17), At(18, -55), At(-55, -16) };
            for (int i = 0; i < sites.Length; i++)
            {
                Vector3 p = sites[i];
                float face = YawTo(p.x, p.z, 0, 0);
                var furnace = Prop(stacks, ground, Dwarf + (i % 2 == 0 ? "Forge_Smelter_01" : "Forge_Smelter_02"),
                    p.x, p.z, face, 5.1f + i % 3);
                var facing = Quaternion.Euler(0, face, 0);
                Vector3 front = p + facing * Vector3.forward * 2.8f;
                front.y = BoundsOf(furnace).min.y + 1.45f;
                Heat(stacks, front, .72f, 13f, 23f);
                var stackAt = p - facing * Vector3.forward * 4.6f;
                var stack = Fit(stacks, ground, FortProps + "SM_Prop_Fireplace_01", stackAt, face,
                    new Vector3(3.2f, 9.5f + i % 4 * 2.1f, 3.7f));
                var bounds = BoundsOf(stack);
                Fx(stacks, Smoke, At(bounds.center.x, bounds.center.z, bounds.max.y - .22f), 1.1f, Hex("6A4D32"), .55f);
                var anvilAt = front + facing * Vector3.right * 2.8f;
                Prop(stacks, ground, DungeonProps + "SM_Prop_Anvil_01", anvilAt.x, anvilAt.z, face + 40, 1.45f);
            }

            var channels = Group(root, "Molten channels");
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -12f : 24f;
                for (int j = 0; j < 3; j++)
                {
                    float z = 44f + 5.8f * j;
                    var trough = Fit(channels, ground, Dwarf + "Forge_Gutter_Straight_01", At(x, z), 0,
                        new Vector3(2.4f, .72f, 6f));
                    float top = BoundsOf(trough).max.y;
                    Piece(channels, Dungeon + "Environments/SM_Env_Lava_Plane_01", At(x, z, top - .015f),
                        0, new Vector3(1.48f, .06f, 5.84f), false);
                    if (j != 1)
                        Fx(channels, DFA + "FX/FX_Fog_01", At(x, z, top), .34f, Hex("C9A273"), .42f);
                }
            }
            Skyline(root, ground, 6.8f, 1913, foundry: true);
        }

        static float ChannelZ(float x) => 53f + 3.5f * Mathf.Sin(x * .055f) + .9f * Mathf.Sin(x * .16f);
        static float ChannelWidth(float x) => (7.5f + 1.5f * Mathf.Sin(x * .09f + .7f)) * SS(76, 64, Mathf.Abs(x));

        static void BuildWharf(Transform root, GroundSnap ground)
        {
            const float waterline = .24f;
            var river = Group(root, "Black river");
            var bed = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            const int segments = 76;
            for (int i = 0; i <= segments; i++)
            {
                float x = -76f + i * 2f;
                float z = ChannelZ(x);
                float halfWidth = Mathf.Max(.06f, ChannelWidth(x));
                bed.Add(At(x, z - halfWidth, waterline));
                bed.Add(At(x, z + halfWidth, waterline));
                uv.Add(new Vector2(x, z - halfWidth) / 18f);
                uv.Add(new Vector2(x, z + halfWidth) / 18f);
                if (i == segments)
                    continue;
                int a = i * 2;
                triangles.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 });
            }

            var mesh = SurfaceMesh("WharfRiver", bed.ToArray(), uv.ToArray(), triangles.ToArray());
            Surface(river, "Dark river bed", mesh, Soil("WharfBed", "211E15"), -.04f);
            Surface(river, "River surface", mesh,
                Load<Material>("Assets/Synty/PolygonDarkFantasy/Materials/Misc/Water_01.mat"));

            var docks = Group(root, "Burnt wharves");
            Fit(docks, ground, Dungeon + "Environments/SM_Env_Dwarf_Bridge_01", At(0, ChannelZ(0)), 0,
                new Vector3(8.7f, 1.05f, 23f), .04f).name = "North street bridge";

            foreach (float x in new[] { -30f, -13f, 15f, 35f })
            {
                float z = ChannelZ(x);
                float bank = z - ChannelWidth(x);
                var pier = Fit(docks, ground, DarkProps + "SM_Prop_Stage_Wooden_01", At(x, bank + 2.5f),
                    x > 0 ? 8f : -7f, new Vector3(5.5f, 1.2f, 12.4f));
                float deck = BoundsOf(pier).max.y;
                Piece(docks, DarkProps + "SM_Prop_Crate_01", At(x - 1.1f, bank - 1.2f, deck - .08f),
                    19, new Vector3(1f, 1f, .86f), true);
                Prop(docks, ground, DarkProps + "SM_Prop_Rubble_Pile_Burnt_01", x + 3.8f, bank - 1.7f, 43, .9f);

                var wreck = x < -20f ? "Assets/Synty/PolygonMapsDwarfDungeon/Prefabs/SM_Veh_Boat_01"
                    : Dungeon + "Vehicles/SM_Veh_SandBoat_01";
                Fit(docks, ground, wreck, At(x + 5f, z + 1.8f), x * 2.4f,
                    new Vector3(2.5f, 1.65f, 6.5f), .27f, x < 0 ? 17f : -23f);

                Heat(docks, At(x - 2.1f, bank + .3f, deck + .02f), .53f, 11f, 16f);
                Fx(docks, SWF + "FX_Water_Ripples_01", At(x - 2f, bank + 2.1f, waterline + .03f),
                    .82f, Hex("C6803E"), .42f);
            }

            float craneBank = ChannelZ(16) - ChannelWidth(16);
            var crane = Prop(docks, ground, FortProps + "SM_Prop_Crane_01", 16, craneBank - 2f, 26, 10.4f);
            crane.name = "Dock crane";
            Fx(docks, Smoke, At(12, craneBank - 2.5f, BoundsOf(crane).min.y + 2.1f), .95f, Hex("524637"), .58f);

            var warehouses = Group(root, "Warehouse shells");
            foreach (int x in new[] { -44, -15, 17, 37, 50 })
            {
                float z = ChannelZ(x) + ChannelWidth(x) + 7f + Mathf.Abs(x % 3);
                float yaw = x > 30 ? 200f : 172f;
                var site = Group(warehouses, "Warehouse");
                Fit(site, ground, DarkBuilding + "SM_Bld_Wall_Door_Large_01", At(x, z - 3.8f), yaw + 90,
                    new Vector3(1.05f, 5.4f, 9.5f));
                float roofY = float.PositiveInfinity;
                for (int hand = -1; hand <= 1; hand += 2)
                {
                    var wall = Fit(site, ground, DarkBuilding + "SM_Bld_Wall_Ruin_03", At(x + hand * 4.1f, z), yaw,
                        new Vector3(1.15f, 4.75f + hand * .4f, 8.8f));
                    roofY = Mathf.Min(roofY, BoundsOf(wall).max.y - .24f);
                }
                Piece(site, DarkBuilding + "SM_Bld_Roof_Ruin_End_01", At(x, z + 1.1f, roofY), yaw,
                    new Vector3(9.8f, 2.5f, 5.5f), true);
                Prop(site, ground, DarkProps + "SM_Prop_Rubble_Pile_Burnt_03", x - 3.8f, z - 5.6f, yaw, 1.1f);
                Fx(site, Smoke, At(x + 1.5f, z, roofY - 1.3f), 1.2f, Hex("635143"), .58f);
            }

            Skyline(root, ground, 5.4f, 3749, foundry: false);
        }

        static void BuildAshen(Transform root, Transform originalGround, GroundSnap ground)
        {
            var source = originalGround.GetComponent<MeshFilter>().sharedMesh;
            var vertices = source.vertices.Select(p => originalGround.TransformPoint(p) + Vector3.up * .03f).ToArray();
            var uv = vertices.Select(p => new Vector2(p.x, p.z) / 12f).ToArray();
            bool Outside(Vector3 p)
            {
                float z = Mathf.Clamp(p.z, -40, 40);
                float roadX = -.6f * z + 7f * Mathf.Sin(z * .09f) - 6f;
                // Keep the cart track through both gates and a shoulder of base soil along the rim.
                return Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) > HeathBuilder.Half + .65f
                    && Mathf.Abs(p.x - roadX) > 3.7f;
            }

            var tris = source.triangles;
            var exterior = new List<int>();
            for (int i = 0; i < tris.Length; i += 3)
                if (Outside(vertices[tris[i]]) && Outside(vertices[tris[i + 1]]) && Outside(vertices[tris[i + 2]]))
                {
                    exterior.Add(tris[i]);
                    exterior.Add(tris[i + 1]);
                    exterior.Add(tris[i + 2]);
                }

            var ash = SurfaceMesh("AshenApron", vertices, uv, exterior.ToArray());
            Surface(root, "Ochre ash plain", ash, Soil("AshenSoil", "BC853C"));

            var ring = Group(root, "Ring of burnt standing stones");
            var heights = new[] { 5.1f, 6.7f, 6.2f, 5.8f, 5.0f, 3.0f, 4.1f, 2.6f, 3.8f };
            for (int i = 0; i < heights.Length; i++)
            {
                float a = (i * 40f + i % 3 * 5f) * Mathf.Deg2Rad;
                float x = 4f + Mathf.Cos(a) * (8.5f + i % 2);
                float z = 44.5f + Mathf.Sin(a) * (6f + i % 3 * .55f);
                var stone = Piece(ring, DarkEnv + "SM_Env_Basalt_03", At(x, z), i * 79,
                    new Vector3(2.25f + i % 3 * .32f, heights[i], 1.8f + i % 2 * .27f), true, (i % 3 - 1) * 7f);
                SeatAshen(stone, ground, .3f);
            }
            var ashBowl = At(4, 44.5f);
            if (ground.TryHeight(ashBowl, out float bowlGround))
            {
                ashBowl.y = bowlGround + .28f;
                Fx(ring, Particles + "FX_Embers_01", ashBowl, .76f, Ember, .42f);
                PointLight(ring, "Ember light among the stones", ashBowl + Vector3.up * 1.7f, Ember, 14f, 20f, false);
            }

            var haze = Group(root, "Low ember haze");
            foreach (var (x, z) in new[] { (-16f, 43f), (-6f, 45f), (12f, 43f), (22f, 42f),
                (42f, 13f), (43f, -10f), (-43f, 8f), (-43f, -13f), (13f, -44f), (-10f, -45f) })
            {
                var p = At(x, z);
                if (!ground.TryHeight(p, out float y))
                {
                    Debug.LogWarning($"Ashen Down has no ground for haze at {p:F2}; skipped.");
                    continue;
                }
                Fx(haze, DFA + "FX/FX_Fog_01", At(x, z, y + .5f), 1.12f, Hex("DE813A"), .22f);
            }

            var trees = Group(root, "Dead tree line");
            var rng = new System.Random(62497);
            for (int i = 0; i < 34; i++)
            {
                float a = (i * 360f / 34f + rng.Next(-7, 8)) * Mathf.Deg2Rad;
                float reach = 47f + rng.Next(0, 17);
                float x = Mathf.Sin(a) * reach;
                float z = Mathf.Cos(a) * reach;
                if ((z > 38f && x > -12f && x < 20f && z < 57f) || !Outside(At(x, z)))
                    continue;
                var tree = Pack(DarkEnv + $"SM_Env_Tree_Dead_{1 + i % 4:00}", trees, At(x, z),
                    rng.Next(360), shadow: true, pivot: false);
                FitHeight(tree, 5.2f + rng.Next(0, 45) * .1f);
                SeatAshen(tree, ground, .2f);
            }

            var ridges = Group(root, "Rolling ash ridges");
            for (int i = 0; i < 12; i++)
            {
                float a = (13f + i * 30f + rng.Next(-6, 8)) * Mathf.Deg2Rad;
                float reach = rng.Next(78, 86);
                var p = At(Mathf.Sin(a) * reach, Mathf.Cos(a) * reach);
                if (!Outside(p + Vector3.right * 11f) || !Outside(p - Vector3.right * 11f))
                    continue;
                var ridge = Piece(ridges, DarkEnv + $"SM_Env_BackgroundHill_{1 + i % 2:00}", p, i * 30,
                    new Vector3(rng.Next(12, 19), rng.Next(5, 9), rng.Next(7, 13)), true);
                SeatAshen(ridge, ground, 1.1f);
            }
        }

        static void SeatAshen(GameObject go, GroundSnap ground, float sink)
        {
            if (ground.TrySeat(go, sink)) return;
            Debug.LogWarning($"Ashen Down has no visual ground for {go.name} at {go.transform.position:F2}; skipped.");
            Object.DestroyImmediate(go);
        }

        static void Skyline(Transform root, GroundSnap ground, float height, int seed, bool foundry)
        {
            var district = Group(root, "Far district");
            var rng = new System.Random(seed);
            for (int i = 0; i < 16; i++)
            {
                float angle = 14f + i * 22.5f + rng.Next(-5, 6);
                Vector3 forward = Quaternion.Euler(0, angle, 0) * Vector3.forward;
                var p = forward * rng.Next(78, 106);
                if (Mathf.Min(Mathf.Abs(p.x), Mathf.Abs(p.z)) > 11f)
                {
                    string ruin = DarkBuilding + $"SM_Bld_Ruin_{1 + i % 5:00}";
                    string path = foundry && i % 3 == 0 ? FortProps + "SM_Prop_Fireplace_02" : ruin;
                    Fit(district, ground, path, p, angle + 180f,
                        new Vector3(4.5f + i % 5, height + rng.Next(0, 5), 4.8f + i % 3), .28f);
                }

                var ridge = forward * rng.Next(105, 142);
                if (Mathf.Min(Mathf.Abs(ridge.x), Mathf.Abs(ridge.z)) > 25f)
                    Fit(district, ground, DarkEnv + $"SM_Env_BackgroundHill_{1 + i % 2:00}",
                        ridge, angle + rng.Next(-27, 24),
                        new Vector3(rng.Next(23, 41), rng.Next(11, 19), rng.Next(12, 23)), .85f);
            }
        }

        static GameObject Prop(Transform root, GroundSnap ground, string path, float x, float z, float yaw, float height)
        {
            var go = Pack(path, root, At(x, z), yaw, shadow: true, pivot: false);
            FitHeight(go, height);
            return Seat(go, ground, .13f);
        }

        // Footprint dimensions are width, height, length. Fit the long axis along local forward.
        static GameObject Piece(Transform root, string path, Vector3 foot, float yaw, Vector3 size, bool shadow, float roll = 0f)
        {
            var go = Pack(path, root, foot, 0, shadow);
            Bounds b = BoundsOf(go);
            bool turn = b.size.x > b.size.z;
            Vector3 native = turn ? new Vector3(size.z, size.y, size.x) : size;
            go.transform.localScale = new Vector3(native.x / Mathf.Max(b.size.x, .01f),
                b.size.y > .012f ? native.y / b.size.y : 1f, native.z / Mathf.Max(b.size.z, .01f));
            go.transform.rotation = Quaternion.Euler(0, yaw, roll) * Quaternion.Euler(0, turn ? 90 : 0, 0);
            b = BoundsOf(go);
            go.transform.position += foot - At(b.center.x, b.center.z, b.min.y);
            return go;
        }

        static GameObject Fit(Transform root, GroundSnap ground, string path, Vector3 foot, float yaw, Vector3 size,
            float sink = .13f, float roll = 0f)
        {
            return Seat(Piece(root, path, foot, yaw, size, true, roll), ground, sink);
        }

        static GameObject Pack(string path, Transform root, Vector3 foot, float yaw, bool shadow, float scale = 1f, bool pivot = true)
        {
            var go = Put(path, root, foot, yaw, scale, shadow, pivot: pivot, isStatic: false);
            if (!go)
                throw new FileNotFoundException("Missing owned Synty prefab", path + ".prefab");
            return go;
        }

        static GameObject Seat(GameObject go, GroundSnap ground, float sink)
        {
            if (!ground.TrySeat(go, sink))
                throw new InvalidDataException("No visual ground below " + go.name + " at " + go.transform.position);
            return go;
        }

        static float Height(GroundSnap ground, Vector3 at)
        {
            if (!ground.TryHeight(at, out float height))
                throw new InvalidDataException("No visual ground at " + at);
            return height;
        }

        static void Heat(Transform root, Vector3 p, float scale, float range, float intensity)
        {
            Fx(root, Particles + "FX_Fire_Small_02", p, scale, Ember, .85f);
            PointLight(root, "Ember light", p + Vector3.up * 1.05f, Ember, range, intensity, false);
        }

        static void Fx(Transform root, string path, Vector3 position, float scale, Color tint, float alpha)
        {
            var go = Pack(path, root, position, 0, false, scale);
            TintParticles(go, tint, alpha);
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
        }

        static Material Soil(string key, string color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader)
                throw new InvalidOperationException("URP Lit is required for the D3 soil surfaces.");
            var material = new Material(shader);
            material.SetColor("_BaseColor", Hex(color));
            material.SetTexture("_BaseMap", Load<Texture2D>(Dirt));
            material.SetFloat("_Smoothness", .05f);
            return SaveSurface(key + ".mat", material);
        }

        static Mesh SurfaceMesh(string key, Vector3[] vertices, Vector2[] uv, int[] triangles)
        {
            var mesh = new Mesh { vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return SaveSurface(key + ".asset", mesh);
        }

        static T SaveSurface<T>(string file, T asset) where T : Object
        {
            string path = Generated + file;
            asset.name = Path.GetFileNameWithoutExtension(path);
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!existing)
            {
                AssetDatabase.CreateAsset(asset, path);
                return asset;
            }

            EditorUtility.CopySerialized(asset, existing);
            Object.DestroyImmediate(asset);
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssetIfDirty(existing);
            return existing;
        }

        static void Surface(Transform root, string name, Mesh mesh, Material material, float lift = 0f)
        {
            var t = Group(root, name);
            t.localPosition = Vector3.up * lift;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        static Vector3 At(float x, float z, float y = 0f) => new Vector3(x, y, z);

        static Transform Require(Transform parent, string path)
        {
            var result = parent.Find(path);
            if (!result)
                throw new InvalidDataException(parent.name + " is missing " + path);
            return result;
        }

        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset)
                throw new FileNotFoundException("Missing owned Synty asset", path);
            return asset;
        }

        static Scene Open(string province) => EditorSceneManager.OpenScene(SceneDir + "Battle_" + province + ".unity", OpenSceneMode.Single);

        static BattleMarkers Field(Scene scene) => scene.GetRootGameObjects().Select(g => g.GetComponent<BattleMarkers>()).Single(b => b);

        public static void Shots()
        {
            MarchFieldCapture.InEditorScenes(() =>
            {
                string dir = R35SceneryShots.OutputDirectory(ShotDir, "2026-12-06");
                foreach (string province in new[] { Cinderwick, Ashfall, Wharf, Scorchmoor, Ashen })
                {
                    // Open afresh for each still so the authored lighting is the starting state.
                    var scene = Open(province == Scorchmoor || province == Ashen ? Scorchmoor : Cinderwick);
                    var field = Field(scene);
                    ArenaVariant.Select(province);
                    var variant = scene.GetRootGameObjects().SingleOrDefault(g => g.name == RootName)
                        ?.transform.Find(VariantName(province));
                    if (!variant || !variant.gameObject.activeInHierarchy)
                        throw new InvalidOperationException("Run Build before capturing " + province);

                    const int width = 1920, height = 1080;
                    var cam = MarchFieldCapture.CaptureCamera(width, height);
                    try
                    {
                        SimulateParticles(6f);
                        var feet = field.centre + Vector3.forward * (field.radius - 4f);
                        if (province == Scorchmoor || province == Ashen)
                            feet.y = HeathBuilder.GroundH(feet.x, feet.z);
                        string key = scene.name + "_" + province;
                        Capture(false, key);
                        Capture(true, key + "_far");

                        void Capture(bool far, string file)
                        {
                            VariantsHarrowFenVesper.CameraCPose(cam, feet, 0f, far);
                            var image = MarchFieldCapture.Capture(cam, width, height);
                            try
                            {
                                File.WriteAllBytes(Path.Combine(dir, file + ".png"), image.EncodeToPNG());
                            }
                            finally { Object.DestroyImmediate(image); }
                        }
                    }
                    finally { Object.DestroyImmediate(cam.gameObject); }
                }
            });
        }
    }
}
