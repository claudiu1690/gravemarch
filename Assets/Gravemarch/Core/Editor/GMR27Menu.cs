using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Gravemarch.CoreEditor
{
    /// Round 27 (Core B): the three main-menu renders (spec r27_round3_spec.md section 5). Each opens a built scene as a
    /// scratch copy (never saved), stages the shot from owned art, and renders a 1920 x 1080 still.
    ///   Tools/RunUnity.ps1 -Method Gravemarch.CoreEditor.GMR27Menu.Probe   (where things are; renders from the scenes' own cameras)
    ///   Tools/RunUnity.ps1 -Method Gravemarch.CoreEditor.GMR27Menu.All
    public static class GMR27Menu
    {
        const string Out = "docs/shots/round27/coreb/menu";
        static readonly System.Text.StringBuilder log = new();

        public static void Probe()
        {
            Directory.CreateDirectory(Out); log.Clear();
            foreach (var s in new[] { "Title_WightGate", "Conquest_Harrowmark_Wide", "Battle_KeepTerrace" })
            {
                EditorSceneManager.OpenScene($"Assets/Gravemarch/World/Scenes/{s}.unity", OpenSceneMode.Single);
                log.AppendLine("== " + s);
                foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    log.AppendLine($"camera {c.name} at {c.transform.position} rot {c.transform.eulerAngles} fov {c.fieldOfView}");
                    Simulate(); Render(c, $"{Out}/probe_{s}_{c.name}.png");
                }
                foreach (var n in new[] { "Moon", "HeroStart", "TitleCamera", "Light_Wight_FarTower", "Swamp", "SM_Env_Water_Plane_01" })
                { var g = GameObject.Find(n); if (g) log.AppendLine($"{n} at {g.transform.position} rot {g.transform.eulerAngles}"); }
                foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("SM_Bld_Wall_L_Gate") || t.name.StartsWith("SM_Bld_Gates")))
                    log.AppendLine($"gate {t.name} at {t.position} rot {t.eulerAngles}");
                var map = Object.FindAnyObjectByType<ConquestMap>();
                if (map) foreach (var p in map.provinces) if (p) log.AppendLine($"province {p.id} at {p.transform.position}{(p.isStart ? " START" : "")}{(p.isStronghold ? " STRONGHOLD" : "")}");
                var b = new Bounds(); bool any = false;
                foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                log.AppendLine($"all renderers: {b.center} size {b.size}");
                var sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional);
                foreach (var l in sun) log.AppendLine($"directional {l.name} rot {l.transform.eulerAngles} int {l.intensity} col {l.color}");
            }
            File.WriteAllText(Out + "/probe.txt", log.ToString());
        }

        public static void All() { Gate(); Table(); Terrace(); Composite(); }

        // ------------------------------------------------------------------ A: the gate at Gallowgate
        /// A, second try: a scratch scene built to the spec (the title scene's courtyard showed walls, not a road and the
        /// land below). The sky, ambient and post-processing come from the title scene so the look matches the game.
        public static void Gate()
        {
            Directory.CreateDirectory(Out);
            EditorSceneManager.OpenScene("Assets/Gravemarch/World/Scenes/Title_WightGate.unity", OpenSceneMode.Single);
            var sky = RenderSettings.skybox; var amb = (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, RenderSettings.ambientIntensity, RenderSettings.ambientLight);
            var profiles = Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None).Where(v => v.isGlobal && v.sharedProfile).Select(v => v.sharedProfile).ToList();
            var water = GameObject.Find("SM_Env_Water_Plane_01")?.GetComponent<Renderer>()?.sharedMaterial;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = sky; RenderSettings.ambientMode = amb.Item1; RenderSettings.ambientSkyColor = amb.Item2; RenderSettings.ambientEquatorColor = amb.Item3;
            RenderSettings.ambientGroundColor = amb.Item4; RenderSettings.ambientIntensity = amb.Item5; RenderSettings.ambientLight = amb.Item6;
            foreach (var pr in profiles) { var v = new GameObject("Volume").AddComponent<UnityEngine.Rendering.Volume>(); v.isGlobal = true; v.sharedProfile = pr; }
            var moon = new GameObject("Moon").AddComponent<Light>(); moon.type = LightType.Directional; moon.color = new Color(0.62f, 0.6f, 1f); moon.intensity = 0.9f;
            moon.transform.rotation = Quaternion.Euler(16f, 200f, 0f);   // from ahead-left, so the hero gets a cold rim on his left
            const string DF = "Assets/Synty/PolygonDarkFortress/Prefabs/", DFa = "Assets/Synty/PolygonDarkFantasy/Prefabs/";
            // ground: the yard behind the gate, then the road falling away to the land below
            var groundMat = AssetDatabase.LoadAssetAtPath<GameObject>(DF + "Environment/SM_Env_Ground_Rough_01.prefab")?.GetComponentInChildren<Renderer>()?.sharedMaterial;
            // one level ground for the yard and the near road (a 3rd try: a tilted plane put the props 18 m under the camera);
            // the fall to the land below is the hills set 30 m lower under the mist
            var yard = GameObject.CreatePrimitive(PrimitiveType.Plane); yard.transform.position = new Vector3(0, 0, 17.5f); yard.transform.localScale = new Vector3(14f, 1f, 5.5f);   // the brow ends 45 m out: the land below shows past it
            if (groundMat) yard.GetComponent<Renderer>().sharedMaterial = groundMat;
            Physics.SyncTransforms();
            for (int i = 0; i < 12; i++) Prop(DF + "Environment/SM_Env_Path_Tiles_0" + (1 + i % 5) + ".prefab", new Vector3((i % 2) * 0.6f - 0.3f, 0.02f, 1f + i * 3.6f), Quaternion.Euler(0, i * 37f, 0), 1.4f);
            // the gate arch and wall the camera stands in: placed by its own bounds so the opening is round the camera
            var gate = Prop(DF + "Buildings/SM_Bld_Wall_L_Gate_02.prefab", Vector3.zero, Quaternion.identity, 1f);
            { var rs = gate.GetComponentsInChildren<Renderer>(); var gb = rs[0].bounds; foreach (var r in rs) gb.Encapsulate(r.bounds); gate.transform.position += new Vector3(-gb.center.x - 0.8f, -gb.min.y, -5.3f - gb.center.z); log.AppendLine($"gate bounds {gb.size}"); }
            Physics.SyncTransforms();
            Vector3 hero = Vector3.zero, fwd = Vector3.forward, left = Vector3.left;
            Hero(hero, Quaternion.LookRotation(fwd));
            // two gibbets and two fire bowls by the road
            Prop(DFa + "Props/SM_Prop_Gibbet_01.prefab", Ground(new Vector3(4f, 3f, 11f)), Quaternion.Euler(0, -90f, 0), 1f);
            Prop(DFa + "Props/SM_Prop_Gibbet_01_Damaged_01.prefab", Ground(new Vector3(6.5f, 3f, 27f)), Quaternion.Euler(0, -70f, 0), 1f);   // the second gibbet, further down the right side
            foreach (var sx in new[] { -1f, 1f })
            {
                var bp = Ground(new Vector3(2.7f * sx, 3f, 4.5f));
                Prop(DF + "Props/SM_Prop_Brazier_04.prefab", bp, Quaternion.identity, 1f); Fire(bp + Vector3.up * 1.05f);
                PointLight(bp + Vector3.up * 1.7f, new Color(1f, 0.55f, 0.22f), sx > 0 ? 9f : 4f, 10f);
            }
            // the land below: dark hills, the river, the Pale Keep small on the horizon left of centre with grave-green light
            var land = GameObject.CreatePrimitive(PrimitiveType.Plane); land.transform.position = new Vector3(0, -45f, 700f); land.transform.localScale = new Vector3(250f, 1f, 130f); if (groundMat) land.GetComponent<Renderer>().sharedMaterial = groundMat;   // the land below, under the mist
            Prop(DF + "Environment/SM_Env_MountainRange_01.prefab", new Vector3(60f, -45f, 900f), Quaternion.Euler(0, 180f, 0), 16f);
            Prop(DFa + "Environment/SM_Env_BackgroundHill_01.prefab", new Vector3(-260f, -45f, 520f), Quaternion.Euler(0, 200f, 0), 7f);
            Prop(DFa + "Environment/SM_Env_BackgroundHill_02.prefab", new Vector3(300f, -45f, 560f), Quaternion.Euler(0, 160f, 0), 7f);
            var river = GameObject.CreatePrimitive(PrimitiveType.Plane); river.transform.position = new Vector3(-10f, -35.7f, 250f); river.transform.rotation = Quaternion.Euler(0, 24f, 0); river.transform.localScale = new Vector3(60f, 1f, 2.2f);
            if (water) river.GetComponent<Renderer>().sharedMaterial = water;
            var keep = new Vector3(-30f, -40f, 300f);
            { var down = GameObject.CreatePrimitive(PrimitiveType.Plane); down.transform.position = new Vector3(0, -21f, 160f); down.transform.rotation = Quaternion.Euler(9.5f, 0, 0); down.transform.localScale = new Vector3(30f, 1f, 23f); if (groundMat) down.GetComponent<Renderer>().sharedMaterial = groundMat; }   // the road falls away past the brow
            Prop(DF + "Buildings/SM_Bld_Corner_Tower_03.prefab", keep, Quaternion.identity, 10f);
            Prop(DF + "Buildings/SM_Bld_Corner_Tower_01.prefab", keep + new Vector3(46f, 0, 18f), Quaternion.identity, 7.5f);
            Prop(DF + "Buildings/SM_Bld_Corner_Tower_02.prefab", keep + new Vector3(-40f, 0, 12f), Quaternion.identity, 7f);
            PointLight(keep + Vector3.up * 96f, new Color(0.24f, 1f, 0.55f), 1200f, 60f);
            { var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(glow.GetComponent<Collider>()); glow.transform.position = keep + Vector3.up * 89f; glow.transform.localScale = Vector3.one * 7f; var gm = new Material(Shader.Find("Universal Render Pipeline/Unlit")); gm.SetColor("_BaseColor", new Color(0.3f, 1f, 0.6f) * 2.5f); glow.GetComponent<Renderer>().sharedMaterial = gm; }   // the grave-green light at its top
            // warm fire on his right side, a cold moon rim on his left
            PointLight(hero - left * 1.4f + Vector3.up * 1.5f + fwd * 0.6f, new Color(1f, 0.5f, 0.2f), 5f, 5f);
            var rim = new GameObject("MoonRim").AddComponent<Light>(); rim.type = LightType.Spot; rim.color = new Color(0.55f, 0.62f, 1f); rim.intensity = 40f; rim.range = 14f; rim.spotAngle = 35f;
            rim.transform.position = hero + fwd * 3.5f + left * 2.5f + Vector3.up * 2.4f; rim.transform.LookAt(hero + Vector3.up * 1.2f);
            Mist(new Color(0.07f, 0.08f, 0.2f), 0.0016f);   // thin enough that the Keep at 330 m shows
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.bounds.center.z > 100f) log.AppendLine($"far: {r.name} {r.bounds.center} size {r.bounds.size} enabled {r.enabled} active {r.gameObject.activeInHierarchy}");
            var cam = Cam(hero - fwd * 4.5f + left * 0.8f + Vector3.up * 1.1f, Quaternion.LookRotation(fwd) * Quaternion.Euler(-4f, 0, 0), 38f);
            Simulate(); Render(cam, Out + "/A_gate_at_gallowgate.png");
            File.AppendAllText(Out + "/staging.txt", log.ToString()); log.Clear();
        }

        public static void GateInTitleScene()
        {
            Directory.CreateDirectory(Out);
            EditorSceneManager.OpenScene("Assets/Gravemarch/World/Scenes/Title_WightGate.unity", OpenSceneMode.Single);
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
            Vector3 outward = Vector3.back, left = Vector3.right;   // the gate (z 37) faces -z; looking out of it, the hero's left is +x
            Vector3 hero = Ground(new Vector3(0f, 5f, 30f));
            Hero(hero, Quaternion.LookRotation(outward));
            // the road out: two gibbets and two fire bowls by it
            Prop("Assets/Synty/PolygonDarkFantasy/Prefabs/Props/SM_Prop_Gibbet_01_Body_01.prefab", Ground(hero + outward * 11f + left * 4f), Quaternion.LookRotation(-left), 1f);
            Prop("Assets/Synty/PolygonDarkFantasy/Prefabs/Props/SM_Prop_Gibbet_01_Body_02.prefab", Ground(hero + outward * 19f - left * 4.5f), Quaternion.LookRotation(left), 1f);
            foreach (var sx in new[] { -1f, 1f })
            {
                var bp = Ground(hero + outward * 4f + left * 2.6f * sx);
                Prop("Assets/Synty/PolygonDarkFortress/Prefabs/Props/SM_Prop_Brazier_04.prefab", bp, Quaternion.identity, 1f);
                Fire(bp + Vector3.up * 1.1f);
                PointLight(bp + Vector3.up * 1.6f, new Color(1f, 0.55f, 0.22f), sx < 0 ? 7f : 4f, 9f);
            }
            // the Pale Keep, small on the horizon, left of centre, grave-green light at its top
            var keep = hero + outward * 260f + left * 38f; keep.y = 4f;
            Prop("Assets/Synty/PolygonDarkFortress/Prefabs/Buildings/SM_Bld_Corner_Tower_03.prefab", keep, Quaternion.identity, 2.2f);
            Prop("Assets/Synty/PolygonDarkFortress/Prefabs/Buildings/SM_Bld_Corner_Tower_01.prefab", keep + new Vector3(9f, 0, 4f), Quaternion.identity, 1.6f);
            PointLight(keep + Vector3.up * 52f, new Color(0.24f, 1f, 0.55f), 40f, 60f);
            // warm fire on his right, a cold moon rim on his left
            PointLight(hero - left * 1.6f + Vector3.up * 1.6f + outward * 0.4f, new Color(1f, 0.5f, 0.2f), 6f, 6f);
            var rim = new GameObject("MoonRim").AddComponent<Light>(); rim.type = LightType.Spot; rim.color = new Color(0.55f, 0.62f, 1f); rim.intensity = 30f; rim.range = 14f; rim.spotAngle = 40f;
            rim.transform.position = hero + outward * 3f + left * 2.5f + Vector3.up * 2.5f; rim.transform.LookAt(hero + Vector3.up * 1.2f);
            Mist(new Color(0.08f, 0.09f, 0.22f), 0.012f);
            var cam = Cam(hero - outward * 4.5f + left * 0.8f + Vector3.up * 1.1f, Quaternion.LookRotation(outward) * Quaternion.Euler(-4f, 0, 0), 38f);
            Simulate(); Render(cam, Out + "/A_gate_at_gallowgate.png");
            File.AppendAllText(Out + "/staging.txt", log.ToString()); log.Clear();
        }

        // ------------------------------------------------------------------ B: the war table
        public static void TableOld()
        {
            Directory.CreateDirectory(Out);
            EditorSceneManager.OpenScene("Assets/Gravemarch/World/Scenes/Conquest_Harrowmark_Wide.unity", OpenSceneMode.Single);
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
            var map = Object.FindAnyObjectByType<ConquestMap>();
            Vector3 g = map && map.StartProvince ? map.StartProvince.transform.position : new Vector3(0, 0.32f, -16.5f);
            Vector3 k = map && map.Stronghold ? map.Stronghold.transform.position : new Vector3(0, 0.31f, 15f);
            Vector3 along = k - g; along.y = 0; along.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, along);
            // on the near right edge: a drawn sword and a gauntlet, table-sized
            var wl = GearLooks.I ? GearLooks.I.Weapon("sword_B") : null;
            if (wl != null && wl.prefab) Prop(wl.prefab, g + right * 9f - along * 4f + Vector3.up * 0.6f, Quaternion.LookRotation(along + right * 0.3f) * Quaternion.Euler(0, 0, 90f), 7f);
            var gl = GearLooks.I ? GearLooks.I.Find("gloves_B") : null;
            if (gl != null && gl.parts.Count > 0) Prop(gl.parts[0], g + right * 6.5f - along * 7f + Vector3.up * 0.2f, Quaternion.LookRotation(-right), 4.5f);
            // a cold shaft from a high window on the Keep
            var shaft = new GameObject("WindowShaft").AddComponent<Light>(); shaft.type = LightType.Spot; shaft.color = new Color(0.55f, 0.68f, 1f); shaft.intensity = 900f; shaft.range = 90f; shaft.spotAngle = 22f;
            shaft.transform.position = k + along * 25f + Vector3.up * 45f - right * 10f; shaft.transform.LookAt(k);
            // candle gold on the near provinces
            PointLight(g + Vector3.up * 6f - right * 3f, new Color(1f, 0.72f, 0.35f), 25f, 22f);
            var cp = g - along * 9f + Vector3.up * 2.6f;
            var cam = Cam(cp, Quaternion.LookRotation((k + Vector3.up * 2f) - cp), 30f);
            Focus(Vector3.Distance(cp, (g + k) * 0.5f) * 0.8f);
            Simulate(); Render(cam, Out + "/B_war_table.png");
            File.AppendAllText(Out + "/staging.txt", log.ToString()); log.Clear();
        }

        // ------------------------------------------------------------------ C: Keep Terrace
        public static void TerraceOld()
        {
            Directory.CreateDirectory(Out);
            EditorSceneManager.OpenScene("Assets/Gravemarch/World/Scenes/Battle_KeepTerrace.unity", OpenSceneMode.Single);
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
            var moon = GameObject.Find("Moon");
            float yaw = moon ? moon.transform.eulerAngles.y + 180f : -28f;   // facing the moon: against its light
            var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            Vector3 sword = Ground(new Vector3(0, 5f, 4f));
            Vector3 camPos = sword - fwd * 3f + right * 0.9f; camPos.y = sword.y + 0.5f;
            // the hero's sword planted in the paving, point down, leaning a little
            string look = WornWeaponLook() ?? "sword_B";
            var wl = GearLooks.I ? GearLooks.I.Weapon(look) : null;
            if (wl != null && wl.prefab)
            {
                var sw = Prop(wl.prefab, sword, Quaternion.identity, 1.25f);
                var rs = sw.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var e = b.extents; Vector3 axis = e.x >= e.y && e.x >= e.z ? Vector3.right : e.z >= e.y ? Vector3.forward : Vector3.up;
                sw.transform.rotation = Quaternion.AngleAxis(8f, right) * Quaternion.FromToRotation(axis, Vector3.down);
                b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                sw.transform.position += Vector3.up * (sword.y - 0.25f - b.min.y);
                log.AppendLine("sword " + look);
            }
            // green-lit graves around it
            for (int i = 0; i < 4; i++)
            {
                var gp = Ground(sword + Quaternion.Euler(0, -60f + i * 40f, 0) * fwd * (2.2f + 0.6f * (i % 2)) + Vector3.up * 5f);
                Prop("Assets/Synty/PolygonDarkFortress/Prefabs/Props/SM_Prop_Grave_01.prefab", gp, Quaternion.LookRotation(sword - gp), 1f);
                PointLight(gp + Vector3.up * 0.4f, new Color(0.24f, 1f, 0.5f), 3.2f, 3.5f);
            }
            // fire from both sides
            PointLight(sword - right * 4f + Vector3.up * 1.5f, new Color(1f, 0.5f, 0.2f), 9f, 9f);
            PointLight(sword + right * 4.5f + Vector3.up * 1.5f, new Color(1f, 0.5f, 0.2f), 7f, 9f);
            // the moon low over the far edge: a disc in the sky along the moon's bearing
            var disc = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(disc.GetComponent<Collider>());
            disc.transform.position = camPos + Quaternion.AngleAxis(-9f, right) * fwd * 400f; disc.transform.localScale = Vector3.one * 26f;
            var um = new Material(Shader.Find("Universal Render Pipeline/Unlit")); um.SetColor("_BaseColor", new Color(0.86f, 0.84f, 1f) * 1.6f); disc.GetComponent<Renderer>().sharedMaterial = um;
            var cam = Cam(camPos, Quaternion.LookRotation(fwd) * Quaternion.Euler(-6f, 0, 0), 45f);
            Simulate(); Render(cam, Out + "/C_keep_terrace.png");
            File.AppendAllText(Out + "/staging.txt", log.ToString()); log.Clear();
        }

        /// B, second try (lead: no hall, open sky, no candles / gauntlet / sword, camera among the banners): the conquest map
        /// shrunk to a 4 m table (x 0.02) in a dark stone hall (Dungeon Realms walls, one tall window with a cold shaft on the
        /// Keep), six real candles giving gold light on the near provinces, a gauntlet and a drawn sword on the near right
        /// edge, black beyond. Camera at the Gallowgate end, 0.35 m above the table, looking along it to the Pale Keep, FOV 30,
        /// sharp on the river, soft on the Keep.
        public static void Table()
        {
            Directory.CreateDirectory(Out);
            EditorSceneManager.OpenScene("Assets/Gravemarch/World/Scenes/Conquest_Harrowmark_Wide.unity", OpenSceneMode.Single);
            var mapC = Object.FindAnyObjectByType<ConquestMap>();
            Vector3 g0 = mapC && mapC.StartProvince ? mapC.StartProvince.transform.position : new Vector3(0, 0.32f, -16.5f);
            Vector3 k0 = mapC && mapC.Stronghold ? mapC.Stronghold.transform.position : new Vector3(0, 0.31f, 15f);
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) l.enabled = false;
            foreach (var v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None)) if (!v.isGlobal) v.enabled = false;
            const float S = 0.02f, TableY = 0.95f;
            var root = new GameObject("MapRoot");
            // the volumes (post-processing) stay unscaled at the scene root; everything else shrinks to table size
            foreach (var v in Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None)) v.transform.SetParent(null, true);
            foreach (var go in EditorSceneManager.GetActiveScene().GetRootGameObjects()) if (go != root && !go.GetComponent<UnityEngine.Rendering.Volume>()) go.transform.SetParent(root.transform, true);
            root.transform.localScale = Vector3.one * S; root.transform.position = new Vector3(0, TableY, 0);
            Vector3 W(Vector3 p) => root.transform.TransformPoint(p);
            Vector3 g = W(g0), k = W(k0);
            RenderSettings.skybox = null; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.05f, 0.05f, 0.08f); RenderSettings.fog = false;
            const string DR = "Assets/Synty/PolygonDungeonRealms/Prefabs/", DFa = "Assets/Synty/PolygonDarkFantasy/Prefabs/", DF = "Assets/Synty/PolygonDarkFortress/Prefabs/";
            // the table under the map and the stone floor
            var top = GameObject.CreatePrimitive(PrimitiveType.Cube); top.transform.position = new Vector3(0, TableY - 0.08f, 0); top.transform.localScale = new Vector3(4.6f, 0.14f, 3.3f);
            var woodMat = AssetDatabase.LoadAssetAtPath<GameObject>(DR + "Props/SM_Prop_Camp_Wood_Table_01.prefab")?.GetComponentInChildren<Renderer>()?.sharedMaterial;
            if (woodMat) top.GetComponent<Renderer>().sharedMaterial = woodMat;
            for (int x = -3; x <= 3; x++) for (int z = -3; z <= 4; z++) Prop(DR + "Environments/SM_Env_Dwarf_Floor_01.prefab", new Vector3(x * 4f, 0, z * 4f), Quaternion.identity, 1f);
            // the hall: walls round the table, one tall window behind the Keep end
            var wallPf = AssetDatabase.LoadAssetAtPath<GameObject>(DR + "Environments/SM_Env_Dwarf_Wall_01.prefab");
            float wl = 4f; if (wallPf) { var t = Object.Instantiate(wallPf); var rs = t.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds); wl = Mathf.Max(bb.size.x, bb.size.z); Object.DestroyImmediate(t); }
            for (float x = -12f; x <= 12f; x += wl)
            {
                bool win = Mathf.Abs(x) < wl * 0.6f;
                Prop(DR + (win ? "Environments/SM_Env_Dwarf_Wall_Window_01.prefab" : "Environments/SM_Env_Dwarf_Wall_01.prefab"), new Vector3(x, 0, 9f), Quaternion.Euler(0, 180f, 0), 1f);
            }
            for (float z = -8f; z <= 9f; z += wl) { Prop(DR + "Environments/SM_Env_Dwarf_Wall_01.prefab", new Vector3(-7f, 0, z), Quaternion.Euler(0, 90f, 0), 1f); Prop(DR + "Environments/SM_Env_Dwarf_Wall_01.prefab", new Vector3(7f, 0, z), Quaternion.Euler(0, -90f, 0), 1f); }
            // a cold shaft from the window onto the Keep
            var shaft = new GameObject("WindowShaft").AddComponent<Light>(); shaft.type = LightType.Spot; shaft.color = new Color(0.55f, 0.68f, 1f); shaft.intensity = 140f; shaft.range = 16f; shaft.spotAngle = 14f; shaft.shadows = LightShadows.Soft;
            shaft.transform.position = new Vector3(0.6f, 5.5f, 9.5f); shaft.transform.LookAt(k);
            // six candles: gold light on the near provinces
            Vector3 along = (k - g); along.y = 0; along.Normalize(); Vector3 right = Vector3.Cross(Vector3.up, along);
            // the hall's map candelabras were built for the full-size map: at table size they read as giants, so they go
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name.IndexOf("Candle", System.StringComparison.OrdinalIgnoreCase) >= 0 || t.name.IndexOf("Candelabra", System.StringComparison.OrdinalIgnoreCase) >= 0) t.gameObject.SetActive(false);
            // six real candles, about 15 cm, on the table's side edges beside the near provinces
            var spots = new[] { (-1.05f, -0.35f), (-1.25f, 0.25f), (-0.95f, 0.75f), (1.05f, -0.3f), (1.25f, 0.3f), (0.98f, 0.8f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var cp = new Vector3(spots[i].Item1, TableY, spots[i].Item2);
                var cd = Prop(DFa + "Props/SM_Prop_Candle_0" + (1 + i % 4) + ".prefab", cp, Quaternion.Euler(0, i * 50f, 0), 1f);
                var rs = cd.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                cd.transform.localScale = Vector3.one * (0.16f / Mathf.Max(0.01f, bb.size.y));
                bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                var flame = AssetDatabase.LoadAssetAtPath<GameObject>(DFa + "FX/FX_Candle_Flame_01.prefab"); if (flame) Object.Instantiate(flame, new Vector3(cp.x, bb.max.y, cp.z), Quaternion.identity).transform.localScale = Vector3.one * 0.05f;
                PointLight(new Vector3(cp.x, bb.max.y + 0.04f, cp.z), new Color(1f, 0.66f, 0.3f), 1.2f, 1.6f);
            }
            // the drawn sword lying flat on the near right edge, and an armoured right hand (the knight gauntlet part) beside it
            var sw = Prop(DF + "Weapons/SM_Wep_Sword_02.prefab", Vector3.zero, Quaternion.identity, 0.85f);
            {
                var rs = sw.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                // lie it flat: of the 90-degree turns, the one with the lowest box, then turned -58 degrees on the table
                Quaternion best = Quaternion.identity; float low = float.MaxValue;
                foreach (var ex in new[] { 0f, 90f, 180f, 270f }) foreach (var ez in new[] { 0f, 90f, 270f })
                {
                    sw.transform.rotation = Quaternion.Euler(0, -40f, 0) * Quaternion.Euler(ex, 0, ez);
                    var tb = rs[0].bounds; foreach (var r in rs) tb.Encapsulate(r.bounds);
                    if (tb.size.y < low - 0.001f) { low = tb.size.y; best = sw.transform.rotation; }
                }
                sw.transform.rotation = best;
                bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                sw.transform.position += new Vector3(0.4f, TableY + 0.005f, -0.42f) - new Vector3(bb.center.x, bb.min.y, bb.center.z);
                var sb = rs[0].bounds; foreach (var r in rs) sb.Encapsulate(r.bounds); log.AppendLine($"sword after: {sb.center} size {sb.size}, renderers {rs.Length}");
            }
            var gl = GearLooks.I ? GearLooks.I.Find("gloves_B") : null;
            var handPart = gl != null ? gl.parts.FirstOrDefault(pp => pp && pp.name.ToUpperInvariant().Contains("HNDR")) ?? gl.parts.FirstOrDefault(pp => pp && pp.name.ToUpperInvariant().Contains("HND")) : null;
            log.AppendLine("gauntlet part: " + (handPart ? handPart.name : "none") + (gl != null ? " of " + string.Join(", ", gl.parts.Where(pp => pp).Select(pp => pp.name)) : ""));
            if (handPart)
            {
                var gg = Prop(handPart, Vector3.zero, Quaternion.Euler(0, 140f, 0), 1f);
                var rs = gg.GetComponentsInChildren<Renderer>(); var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds);
                gg.transform.position += new Vector3(0.2f, TableY + 0.005f, -0.62f) - new Vector3(bb.center.x, bb.min.y, bb.center.z);
                var hb = rs[0].bounds; foreach (var r in rs) hb.Encapsulate(r.bounds); log.AppendLine($"gauntlet after: {hb.center} size {hb.size}");
            }
            // (a drawn beam rendered as an opaque plank in this pipeline; the cold spot on the Keep carries the shaft instead)
            // camera: at the Gallowgate end, 0.35 m above the table, looking along it to the Keep
            var camPos = g - along * 1.05f + Vector3.up * 0.35f; camPos.y = TableY + 0.35f;
            var cam = Cam(camPos, Quaternion.LookRotation((k - Vector3.up * 0.05f) - camPos), 30f);
            PointLight(new Vector3(0, 2.4f, 8.2f), new Color(0.35f, 0.42f, 0.7f), 2.5f, 6f);   // a faint cold wash on the hall wall round the window
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            float river = Vector3.Distance(camPos, Vector3.Lerp(g, k, 0.55f));
            Focus(river * 1.05f);
            log.AppendLine($"B: table {S}x, Gallowgate {g}, Keep {k}, camera {camPos}, focus {river:0.00} m, wall piece {wl:0.0} m");
            Simulate(); Render(cam, Out + "/B_war_table.png");
            File.AppendAllText(Out + "/staging.txt", log.ToString()); log.Clear();
        }

        /// C, second try (lead: the sword read as flat orange-brown, the moon was not in frame, the skeleton hand missing):
        /// a steel Synty sword planted in the paving, fire from both sides; the camera faces the far parapet away from the keep
        /// wall with the moon low over it (the moon light turned to come from there); a skeleton rising from a grave in the
        /// left foreground, posed partway through the game's own rise clip.
        public static void Terrace() => Terrace(TerraceYaw, Out + "/C_keep_terrace.png");
        /// Which way is the far parapet open to the sky: C from four headings, small.
        public static void TerraceProbe() { foreach (var y in new[] { 62f, 152f, 242f, 332f }) Terrace(y, Out + $"/probe_C_yaw{y:0}.png"); }
        static void Terrace(float yaw, string path)
        {
            Directory.CreateDirectory(Out);
            EditorSceneManager.OpenScene("Assets/Gravemarch/World/Scenes/Battle_KeepTerrace.unity", OpenSceneMode.Single);
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
            var moon = GameObject.Find("Moon")?.GetComponent<Light>();
            var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
            if (moon) moon.transform.rotation = Quaternion.LookRotation(-fwd + Vector3.down * 0.35f);   // from the far edge, low
            Vector3 sword = Ground(new Vector3(0, 5f, 0f) - fwd * 6f);
            Vector3 camPos = sword - fwd * 3f + right * 0.9f; camPos.y = sword.y + 0.5f;
            const string DF = "Assets/Synty/PolygonDarkFortress/Prefabs/";
            var swl = GearLooks.I ? GearLooks.I.Weapon("sword_B") : null;   // Marshal's Longsword: plain steel
            var sw = swl != null && swl.prefab ? Prop(swl.prefab, sword, Quaternion.identity, 1.3f) : Prop(DF + "Weapons/SM_Wep_Sword_01.prefab", sword, Quaternion.identity, 1.3f);
            {
                var rs = sw.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var e = b.extents; Vector3 axis = e.x >= e.y && e.x >= e.z ? Vector3.right : e.z >= e.y ? Vector3.forward : Vector3.up;
                // the point is the far end from the grip: Synty swords point along +axis from a grip at the origin
                sw.transform.rotation = Quaternion.AngleAxis(7f, right) * Quaternion.FromToRotation(axis, Vector3.down) * Quaternion.Euler(0, 0, 0);
                b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                sw.transform.position += Vector3.up * (sword.y - 0.22f - b.min.y);
            }
            for (int i = 0; i < 4; i++)
            {
                var gp = Ground(sword + Quaternion.Euler(0, -70f + i * 45f, 0) * fwd * (2.0f + 0.7f * (i % 2)) + Vector3.up * 5f);
                Prop(DF + "Props/SM_Prop_Grave_01.prefab", gp, Quaternion.LookRotation(sword - gp), 1f);
                PointLight(gp + Vector3.up * 0.15f, new Color(0.24f, 1f, 0.5f), 1.1f, 1.6f);   // low and short: green on the grave, not on the steel
            }
            // fire from both sides (the parapet bowls are far; two near bowls light the steel)
            foreach (var sx in new[] { -1f, 1f })
            {
                var bp = Ground(sword + right * (sx > 0 ? 1.9f : 3.2f) * sx + fwd * (sx > 0 ? 4.2f : 1.2f) + Vector3.up * 5f);   // the right bowl further back: its flame stays under the title
                Prop(DF + "Props/SM_Prop_Brazier_04.prefab", bp, Quaternion.identity, 1f); Fire(bp + Vector3.up * 1.05f);
                PointLight(bp + Vector3.up * 1.4f, new Color(1f, 0.52f, 0.2f), 10f, 7f);
            }
            // the moon, low over the far parapet
            var disc = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(disc.GetComponent<Collider>());
            disc.transform.position = camPos + Quaternion.AngleAxis(-24f, Vector3.up) * Quaternion.AngleAxis(-11f, right) * fwd * 110f; disc.transform.localScale = Vector3.one * 15f;   // low over the far parapet, left of the column
            var um = new Material(Shader.Find("Universal Render Pipeline/Unlit")); um.SetColor("_BaseColor", new Color(0.9f, 0.88f, 1f) * 2.2f); disc.GetComponent<Renderer>().sharedMaterial = um;
            // a skeleton rising from a grave in the left foreground, mid-rise (the game's grave spawn, posed partway through)
            var model = Library.GetModel("SkeletonSpecies_01");
            var gp2 = Ground(camPos + fwd * 2.1f - right * 0.85f + Vector3.up * 5f);
            // (no cross here: the hand rises from bare grave earth)
            PointLight(gp2 + Vector3.up * 0.15f, new Color(0.24f, 1f, 0.5f), 1.4f, 1.8f);
            if (model != null && model.prefab)
            {
                var sk = Object.Instantiate(model.prefab); sk.transform.SetPositionAndRotation(gp2 + Vector3.down * RiseSink, Quaternion.LookRotation(-fwd + right * 0.4f));
                var an = sk.GetComponentInChildren<Animator>(); var rc = Library.AnimClip("e_rise");
                if (an && rc)
                {
                    var gph = PlayableGraph.Create("rise"); gph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    var o = AnimationPlayableOutput.Create(gph, "o", an); var p = AnimationClipPlayable.Create(gph, rc); o.SetSourcePlayable(p);
                    p.SetTime(rc.length * RiseAt); gph.Evaluate(0); gph.Destroy();
                }
                foreach (var smr in sk.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (!smr.sharedMesh) continue;
                    var go = new GameObject("b_" + smr.name); var mesh = new Mesh(); smr.BakeMesh(mesh, true);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh; go.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                    go.AddComponent<MeshRenderer>().sharedMaterials = model.normal ? new[] { model.normal } : smr.sharedMaterials; smr.enabled = false;
                }
                FxPrefab("rise", gp2 + Vector3.up * 0.05f);
            }
            var cam = Cam(camPos, Quaternion.LookRotation(fwd) * Quaternion.Euler(-5f, 0, 0), 45f);
            log.AppendLine($"C: facing yaw {yaw}, sword {sword}, camera {camPos}");
            Simulate(); Render(cam, path);
            File.AppendAllText(Out + "/staging.txt", log.ToString()); log.Clear();
        }
        static float TerraceYaw => float.TryParse(System.Environment.GetEnvironmentVariable("GM_TERRACE_YAW") ?? "", out var y) ? y : 152f;
        static float RiseAt => float.TryParse(System.Environment.GetEnvironmentVariable("GM_RISE_AT") ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var y) ? y : 0.35f;
        static float RiseSink => float.TryParse(System.Environment.GetEnvironmentVariable("GM_RISE_SINK") ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var y) ? y : 0.55f;
        static void FxPrefab(string key, Vector3 p) { var pf = Library.Fx(key); if (pf) Object.Instantiate(pf, p, Quaternion.identity); }

        /// UI's button overlays (docs/shots/round27/ui/menu_overlay) over the stills: *_with_menu.png
        public static void Composite()
        {
            const string O = "docs/shots/round27/ui/menu_overlay/";
            foreach (var (still, ov) in new[] { ("A_gate_at_gallowgate", "overlay_left_AB"), ("B_war_table", "overlay_left_AB"), ("C_keep_terrace", "overlay_right_C") })
            {
                if (!File.Exists($"{Out}/{still}.png") || !File.Exists(O + ov + ".png")) continue;
                var a = new Texture2D(2, 2); a.LoadImage(File.ReadAllBytes($"{Out}/{still}.png"));
                var b = new Texture2D(2, 2); b.LoadImage(File.ReadAllBytes(O + ov + ".png"));
                if (a.width != b.width || a.height != b.height) continue;
                var pa = a.GetPixels(); var pb = b.GetPixels();
                for (int i = 0; i < pa.Length; i++) pa[i] = Color.Lerp(pa[i], new Color(pb[i].r, pb[i].g, pb[i].b, 1f), pb[i].a);
                a.SetPixels(pa); a.Apply();
                File.WriteAllBytes($"{Out}/{still}_with_menu.png", a.EncodeToPNG());
            }
        }

        // ------------------------------------------------------------------ staging pieces

        static Vector3 Ground(Vector3 p) { return Physics.Raycast(p + Vector3.up * 30f, Vector3.down, out var h, 80f, ~0, QueryTriggerInteraction.Ignore) ? h.point : new Vector3(p.x, 0f, p.z); }
        static GameObject Prop(string path, Vector3 pos, Quaternion rot, float scale) { var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (!pf) { log.AppendLine("missing " + path); return new GameObject("missing"); } return Prop(pf, pos, rot, scale); }
        static GameObject Prop(GameObject pf, Vector3 pos, Quaternion rot, float scale)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(pf); if (!g) g = Object.Instantiate(pf);
            g.transform.SetPositionAndRotation(pos, rot); g.transform.localScale = Vector3.one * scale; return g;
        }
        static void PointLight(Vector3 p, Color c, float intensity, float range) { var l = new GameObject("L").AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.transform.position = p; }
        static void Fire(Vector3 p) { var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Synty/PolygonDarkFortress/Prefabs/FX/FX_Fire_01.prefab"); if (pf) Object.Instantiate(pf, p, Quaternion.identity); else log.AppendLine("no fire prefab"); }
        static void Mist(Color c, float density) { RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = c; RenderSettings.fogDensity = density; }
        static Camera Cam(Vector3 pos, Quaternion rot, float fov)
        {
            var cam = new GameObject("MenuCam").AddComponent<Camera>(); cam.transform.SetPositionAndRotation(pos, rot); cam.fieldOfView = fov; cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500f;
            cam.clearFlags = CameraClearFlags.Skybox; return cam;
        }
        static void Focus(float dist)
        {
            var v = new GameObject("DoF").AddComponent<UnityEngine.Rendering.Volume>(); v.isGlobal = true; v.priority = 100;
            var prof = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
            var dof = prof.Add<UnityEngine.Rendering.Universal.DepthOfField>(true);
            dof.mode.Override(UnityEngine.Rendering.Universal.DepthOfFieldMode.Gaussian); dof.gaussianStart.Override(dist); dof.gaussianEnd.Override(dist * 2.2f); dof.gaussianMaxRadius.Override(1.5f);
            v.sharedProfile = prof;
        }

        /// The player's worn weapon look, read from the gear save (read only; nothing is written).
        static string WornWeaponLook()
        {
            Gear.ForcePersist = true; Gear.Unload(); Gear.EnsureLoaded();
            var (fam, _, _) = Gear.WornLook(GearSlot.Weapon);
            Gear.ForcePersist = false; Gear.Unload();
            return string.IsNullOrEmpty(fam) ? null : fam;
        }
        /// The hero as the player has him now: the saved look and the worn gear (read only), posed in the idle and baked.
        static void Hero(Vector3 pos, Quaternion rot)
        {
            var c = Campaign.Load(); var look = c != null ? c.look : new HeroLook { hair = 3, beard = 2, masculine01 = 1f, heavy01 = 0.4f, muscular01 = 0.6f };
            Gear.ForcePersist = true; Gear.Unload(); Gear.EnsureLoaded();
            log.AppendLine("hero gear: " + Gear.WornLine() + (c == null ? " (no campaign save: default look)" : ""));
            var holder = new GameObject("Hero"); holder.transform.SetPositionAndRotation(pos, rot);
            var body = HeroBody.Create(holder.transform, look, 0, true);
            GM.DressBody(body);
            Gear.ForcePersist = false; Gear.Unload();
            var clip = Library.AnimClip("h_idle_plain") ?? Library.AnimClip("h_idle");
            if (clip)
            {
                var gph = PlayableGraph.Create("menu"); gph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var o = AnimationPlayableOutput.Create(gph, "o", body.animator); var p = AnimationClipPlayable.Create(gph, clip); o.SetSourcePlayable(p);
                p.SetTime(0.6f); gph.Evaluate(0); gph.Destroy();
            }
            foreach (var smr in holder.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!smr.enabled || !smr.sharedMesh) continue;
                var go = new GameObject("b_" + smr.name); go.transform.SetParent(holder.transform, true);
                var mesh = new Mesh(); smr.BakeMesh(mesh, true);
                go.AddComponent<MeshFilter>().sharedMesh = mesh; go.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                go.AddComponent<MeshRenderer>().sharedMaterials = smr.sharedMaterials; smr.enabled = false;
            }
        }

        // ------------------------------------------------------------------ helpers

        public static void Simulate(float t = 2.5f)
        {
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
                if (!ps.transform.parent || !ps.transform.parent.GetComponentInParent<ParticleSystem>()) ps.Simulate(t, true, true);
        }

        public static void Render(Camera cam, string path, int w = 1920, int h = 1080)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            var prev = cam.targetTexture; cam.targetTexture = rt;
            var data = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cam.Render(); cam.Render();
            var active = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = active; cam.targetTexture = prev;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex); rt.Release();
        }
    }
}
