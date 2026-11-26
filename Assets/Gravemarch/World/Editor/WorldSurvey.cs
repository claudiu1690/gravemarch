using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// Gravemarch World (2026-11-17): measuring and reference tool. Nothing here ships.
///   WorldSurvey.Run   measures the Swamp Marshland prefabs (docs/import/world_survey.tsv + thumbnails) and dumps and
///                     renders Synty's own demo scenes (docs/import/world_demo_dump.txt, docs/shots/world/ref) so our
///                     lighting can be calibrated against Synty's presentation.
public static class WorldSurvey
{
    static string[] DemoScenes =
    {
        "Assets/Synty/PolygonDarkFantasy/Scenes/Demo_Graveyard_01.unity",
        "Assets/Synty/PolygonDarkFortress/Scenes/Demo_Scene.unity",
        "Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Scenes/Demo.unity",
    };

    static readonly string[] MaterialsToDump =
    {
        "Assets/Synty/PolygonDarkFantasy/Materials/Misc/Sky_01.mat", "Assets/Synty/PolygonDarkFantasy/Materials/Misc/Sky_02.mat",
        "Assets/Synty/PolygonDarkFantasy/Materials/FX/Moon_01.mat", "Assets/Synty/PolygonDarkFantasy/Materials/FX/Moon_02.mat",
        "Assets/Synty/PolygonDarkFantasy/Materials/Misc/Cloud_Dark_01.mat", "Assets/Synty/PolygonDarkFortress/Materials/Env/Sky.mat",
        "Assets/Synty/PNB_Core/Materials/Skybox_Mat_01.mat", "Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Materials/Skybox_Swamp_Mat_01.mat",
        "Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Materials/Water_Swamp.mat", "Assets/Synty/PNB_Core/Materials/Water_Mat_Basic.mat",
        "Assets/Synty/PolygonGeneric/Materials/Skybox_01.mat", "Assets/Synty/PolygonGeneric/Materials/Generic_SimpleSky.mat",
    };

    public static void Run()
    {
        ShaderUtil.allowAsyncCompilation = false;
        Directory.CreateDirectory("docs/import"); Directory.CreateDirectory("docs/shots/world/ref"); Directory.CreateDirectory("docs/shots/survey");
        var sb = new StringBuilder();
        try { Demos(sb); } catch (System.Exception e) { sb.AppendLine("DEMO ERROR " + e); }
        sb.AppendLine(); sb.AppendLine("==== materials");
        foreach (var p in MaterialsToDump) { var m = AssetDatabase.LoadAssetAtPath<Material>(p); sb.AppendLine(p + "  " + (m ? MatDump(m) : "MISSING")); }
        File.WriteAllText("docs/import/world_demo_dump.txt", sb.ToString());
        try { Measure(); } catch (System.Exception e) { File.AppendAllText("docs/import/world_demo_dump.txt", "\nMEASURE ERROR " + e); }
        Debug.Log("[WorldSurvey] done");
    }

    /// Renders Synty's tabletop map demo (Dwarven Dungeon Map), to compare our war table against it.
    public static void MapDemo()
    {
        ShaderUtil.allowAsyncCompilation = false;
        Directory.CreateDirectory("docs/import"); Directory.CreateDirectory("docs/shots/world/ref");
        DemoScenes = new[] { "Assets/Synty/PolygonMapsDwarfDungeon/Scenes/Demo.unity" };
        var sb = new StringBuilder();
        try { Demos(sb); } catch (System.Exception e) { sb.AppendLine("DEMO ERROR " + e); }
        File.WriteAllText("docs/import/world_demo_dump_map.txt", sb.ToString());
    }

    // ------------------------------------------------------------------ demo scenes

    static void Demos(StringBuilder sb)
    {
        foreach (var path in DemoScenes)
        {
            if (!File.Exists(path)) { sb.AppendLine("MISSING SCENE " + path); continue; }
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            string tag = Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(path))) + "_" + Path.GetFileNameWithoutExtension(path);
            sb.AppendLine("==== " + path);
            sb.AppendLine($"fog={RenderSettings.fog} mode={RenderSettings.fogMode} color={Hex(RenderSettings.fogColor)} density={RenderSettings.fogDensity} start={RenderSettings.fogStartDistance} end={RenderSettings.fogEndDistance}");
            sb.AppendLine($"ambient mode={RenderSettings.ambientMode} sky={Hex(RenderSettings.ambientSkyColor)} equator={Hex(RenderSettings.ambientEquatorColor)} ground={Hex(RenderSettings.ambientGroundColor)} intensity={RenderSettings.ambientIntensity}");
            sb.AppendLine("skybox " + (RenderSettings.skybox ? MatDump(RenderSettings.skybox) : "none"));
            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (var l in lights.OrderBy(l => (int)l.type).ThenByDescending(l => l.intensity).Take(40))
                sb.AppendLine($"light {l.type} '{l.name}' color={Hex(l.color)} intensity={l.intensity} range={l.range} shadows={l.shadows} rot={l.transform.eulerAngles} pos={l.transform.position}");
            sb.AppendLine("lights total " + lights.Length);
            foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                var prof = v.sharedProfile; sb.AppendLine($"volume '{v.name}' global={v.isGlobal} weight={v.weight} profile={(prof ? AssetDatabase.GetAssetPath(prof) : "none")}");
                if (!prof) continue;
                foreach (var comp in prof.components)
                {
                    if (!comp || !comp.active) continue;
                    var line = new StringBuilder("   " + comp.GetType().Name + ":");
                    foreach (var f in comp.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
                    {
                        var p = f.GetValue(comp) as VolumeParameter; if (p == null || !p.overrideState) continue;
                        string val;
                        try
                        {
                            PropertyInfo vp = null;
                            for (var t = p.GetType(); t != null && vp == null; t = t.BaseType) vp = t.GetProperty("value", BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                            object o = vp != null ? vp.GetValue(p) : null;
                            val = o is Color c ? Hex(c) + " (" + c + ")" : (o != null ? o.ToString() : "?");
                        }
                        catch { val = p.ToString(); }
                        line.Append(" " + f.Name + "=" + val);
                    }
                    sb.AppendLine(line.ToString());
                }
            }
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                string n = r.name.ToLowerInvariant(); string mn = r.sharedMaterial ? r.sharedMaterial.name.ToLowerInvariant() : "";
                if (!(n.Contains("sky") || n.Contains("moon") || n.Contains("cloud") || n.Contains("star") || mn.Contains("sky") || mn.Contains("moon") || n.Contains("water") || mn.Contains("water"))) continue;
                var mf = r.GetComponent<MeshFilter>();
                sb.AppendLine($"skyobj '{r.name}' prefab={PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(r.gameObject)} mesh={(mf && mf.sharedMesh ? AssetDatabase.GetAssetPath(mf.sharedMesh) + ":" + mf.sharedMesh.name : "none")} pos={r.transform.position} rot={r.transform.eulerAngles} scale={r.transform.lossyScale} bounds={r.bounds.size}");
                if (r.sharedMaterial) sb.AppendLine("     mat " + AssetDatabase.GetAssetPath(r.sharedMaterial) + " " + MatDump(r.sharedMaterial));
            }
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) ps.Simulate(5f, true, true);
            var cams = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).OrderByDescending(c => c.CompareTag("MainCamera") ? 1 : 0).ToList();
            int ci = 0;
            foreach (var cam in cams.Take(2))
            {
                sb.AppendLine($"camera '{cam.name}' pos={cam.transform.position} rot={cam.transform.eulerAngles} fov={cam.fieldOfView} far={cam.farClipPlane} clear={cam.clearFlags} bg={Hex(cam.backgroundColor)}");
                var data = cam.GetComponent<UniversalAdditionalCameraData>(); if (data) sb.AppendLine("     post=" + data.renderPostProcessing);
                Shot(cam, "docs/shots/world/ref", "_warm", 320, 180); File.Delete("docs/shots/world/ref/_warm.png");
                Shot(cam, "docs/shots/world/ref", tag + "_" + ci, 1600, 900); ci++;
            }
            if (cams.Count == 0) sb.AppendLine("no camera");
            // one extra elevated overview from our own camera, post on, to see the scene's general colour
            var b = new Bounds(); bool any = false;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if (r.bounds.size.magnitude > 400) continue; if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            var go = new GameObject("SurveyCam"); var oc = go.AddComponent<Camera>(); oc.fieldOfView = 55; oc.farClipPlane = 3000;
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            float d = Mathf.Min(b.extents.magnitude, 120f);
            go.transform.position = b.center + new Vector3(-0.55f, 0.35f, -0.75f).normalized * d * 0.9f; go.transform.LookAt(b.center);
            sb.AppendLine($"scene bounds center={b.center} size={b.size}");
            Shot(oc, "docs/shots/world/ref", "_warm", 320, 180); File.Delete("docs/shots/world/ref/_warm.png");
            Shot(oc, "docs/shots/world/ref", tag + "_overview", 1600, 900);
            sb.AppendLine();
        }
    }

    public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c) + (c.maxColorComponent > 1.001f ? $"(hdr x{c.maxColorComponent:0.00})" : "");

    public static string MatDump(Material m)
    {
        var sh = m.shader; var sb = new StringBuilder(m.name + " [" + sh.name + "]");
        int n = sh.GetPropertyCount();
        for (int i = 0; i < n; i++)
        {
            string pn = sh.GetPropertyName(i);
            switch (sh.GetPropertyType(i))
            {
                case ShaderPropertyType.Color: sb.Append($" {pn}={Hex(m.GetColor(pn))}"); break;
                case ShaderPropertyType.Float: case ShaderPropertyType.Range: sb.Append($" {pn}={m.GetFloat(pn):0.###}"); break;
                case ShaderPropertyType.Texture: var t = m.GetTexture(pn); if (t) sb.Append($" {pn}=<{t.name}>"); break;
                case ShaderPropertyType.Vector: sb.Append($" {pn}={m.GetVector(pn)}"); break;
            }
        }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ prefab measuring

    static void Measure()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f); RenderSettings.fog = false;
        var lg = new GameObject("L").AddComponent<Light>(); lg.type = LightType.Directional; lg.intensity = 1.3f; lg.transform.rotation = Quaternion.Euler(40, -35, 0);
        var cam = new GameObject("C").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.16f, 0.16f, 0.2f); cam.fieldOfView = 30; cam.farClipPlane = 2000;
        cam.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
        var rows = new List<string> { "pack\tfolder\tname\tsx\tsy\tsz\tcx\tcy\tcz\ttris\trenderers\tcolliders\tlods\tmaterials\tpath" };
        string[] folders = { "Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland", "Assets/Synty/PNB_Core/Prefabs" };
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", folders))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.Contains("/Base/") || path.Contains("/Characters/")) continue;
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (!src) continue;
            var go = Object.Instantiate(src); go.transform.position = Vector3.zero;
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(4f, true, true);
            var b = new Bounds(); bool any = false; long tris = 0; var mats = new HashSet<string>();
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                foreach (var m in r.sharedMaterials) if (m) mats.Add(m.name + "[" + m.shader.name + "]");
                if (r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh) tris += mf.sharedMesh.triangles.Length / 3;
            }
            if (!any) b = new Bounds(Vector3.up, Vector3.one * 3);
            string folder = Path.GetFileName(Path.GetDirectoryName(path));
            rows.Add($"Swamp\t{folder}\t{src.name}\t{b.size.x:0.00}\t{b.size.y:0.00}\t{b.size.z:0.00}\t{b.center.x:0.00}\t{b.center.y:0.00}\t{b.center.z:0.00}\t{tris}\t{go.GetComponentsInChildren<Renderer>().Length}\t{go.GetComponentsInChildren<Collider>().Length}\t{go.GetComponentsInChildren<LODGroup>().Length}\t{string.Join(",", mats)}\t{path}");
            float rad = Mathf.Clamp(b.extents.magnitude, 0.3f, 200f);
            cam.transform.position = b.center + new Vector3(-0.5f, 0.45f, -0.75f).normalized * rad * 4.2f; cam.transform.LookAt(b.center);
            Shot(cam, "docs/shots/survey", "Swamp_" + folder + "_" + src.name, 256, 256);
            Object.DestroyImmediate(go);
        }
        File.WriteAllLines("docs/import/world_survey.tsv", rows);
    }

    public static void Shot(Camera cam, string dir, string name, int w = 1920, int h = 1080)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = null; cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), t.EncodeToPNG()); Object.DestroyImmediate(t); rt.Release(); Object.DestroyImmediate(rt);
    }
}
