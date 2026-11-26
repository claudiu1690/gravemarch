using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Gravemarch.CoreEditor
{
    /// Round 30 (brief r30_round section 2): the Pale Regent's greatsword. Candidates() renders every owned long sword
    /// (Dungeon Realms Large 01-12, Dark Fantasy and Dark Fortress swords, Fantasy Rivals' hero weapons) side by side on a
    /// grey card, with its length, into docs/shots/round30/corea/sword_candidates.png (order in sword_candidates.txt).
    public static class GMR30Sword
    {
        const string Out = "docs/shots/round30/corea";
        public static readonly string[] Paths = Candidates0().ToArray();
        static IEnumerable<string> Candidates0()
        {
            for (int i = 1; i <= 12; i++) yield return $"Assets/Synty/PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Large_{i:00}.prefab";
            for (int i = 1; i <= 3; i++) yield return $"Assets/Synty/PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Sword_{i:00}.prefab";
            for (int i = 1; i <= 3; i++) yield return $"Assets/Synty/PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Sword_{i:00}.prefab";
            foreach (var n in new[] { "AncientWarrior_01", "EvilGod_01", "Slayer_01", "DarkElf_01", "SpiritDemon_01", "RedDemon_01", "BarbarianGiant_01", "AncientQueen_01", "Mystic_01" })
                yield return $"Assets/Synty/PolygonFantasyRivals/Prefabs/Weapons/SM_Wep_{n}.prefab";
        }

        /// The chosen sword (Dark Fortress Sword_01) with each Dark Fortress texture variant (URP Lit, no emission), in a row.
        public static void Variants()
        {
            Directory.CreateDirectory(Out);
            const string T = "Assets/Synty/PolygonDarkFortress/Textures/";
            var texs = new List<string>(); foreach (var n in new[] { "01", "02", "03", "04" }) foreach (var v in new[] { "A", "B", "C" }) texs.Add($"{T}{(File.Exists($"{T}PolygonDarkFortress_Texture_{n}_{v}.png") ? "" : "Alts/")}PolygonDarkFortress_Texture_{n}_{v}.png");
            const int cw = 200, ch = 560;
            var sheet = new Texture2D(cw * texs.Count, ch, TextureFormat.RGB24, false);
            var camGo = new GameObject("cam"); var cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.35f, 0.35f, 0.38f);
            var lightGo = new GameObject("light"); var l = lightGo.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.3f; lightGo.transform.rotation = Quaternion.Euler(35, 150, 0);
            var rt = new RenderTexture(cw, ch, 24); cam.targetTexture = rt;
            var lines = new List<string>();
            for (int i = 0; i < texs.Count; i++)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture>(texs[i]);
                var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Synty/PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Sword_01.prefab"));
                go.transform.position = new Vector3(0, -500, 0);
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetTexture("_BaseMap", tex); m.SetFloat("_Smoothness", 0.45f);
                foreach (var r in go.GetComponentsInChildren<Renderer>()) { var arr = r.sharedMaterials; for (int k = 0; k < arr.Length; k++) arr[k] = m; r.sharedMaterials = arr; }
                var rends = go.GetComponentsInChildren<Renderer>(); var b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
                cam.transform.position = b.center + Vector3.back * 5f; cam.transform.LookAt(b.center); cam.orthographicSize = b.size.y * 0.55f;
                cam.Render();
                RenderTexture.active = rt; var t = new Texture2D(cw, ch, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, cw, ch), 0, 0); t.Apply(); RenderTexture.active = null;
                sheet.SetPixels(i * cw, 0, cw, ch, t.GetPixels()); Object.DestroyImmediate(t); Object.DestroyImmediate(go);
                lines.Add($"{i + 1}: {Path.GetFileNameWithoutExtension(texs[i])} {(tex ? "" : "MISSING")}");
            }
            File.WriteAllBytes(Out + "/sword_textures.png", sheet.EncodeToPNG()); File.WriteAllLines(Out + "/sword_textures.txt", lines);
            Object.DestroyImmediate(camGo); Object.DestroyImmediate(lightGo); rt.Release();
        }

        /// The generated Regent prefab's sword, as built (materials and all), plus a list of its renderers and materials.
        public static void Built()
        {
            Directory.CreateDirectory(Out);
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gravemarch/Core/Generated/Prefabs/GM_PaleRegent.prefab"));
            go.transform.position = new Vector3(0, -500, 0);
            var w = go.GetComponentsInChildren<Transform>(true).First(t => t.name == "GM_Weapon");
            var lines = new List<string>();
            foreach (var r in w.GetComponentsInChildren<Renderer>(true)) lines.Add($"{r.name} ({r.GetType().Name}, enabled {r.enabled}): {string.Join(", ", r.sharedMaterials.Select(m => m ? m.name + " base " + (m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "-") + " emis " + (m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor").ToString() : "-") : "null"))}");
            var rends = w.GetComponentsInChildren<Renderer>(); var b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
            var camGo = new GameObject("cam"); var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.35f, 0.35f, 0.38f);
            var lightGo = new GameObject("light"); var l = lightGo.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.3f; lightGo.transform.rotation = Quaternion.Euler(35, 150, 0);
            var rt = new RenderTexture(600, 900, 24); cam.targetTexture = rt;
            cam.transform.position = b.center + Vector3.back * (b.size.magnitude * 1.2f); cam.transform.LookAt(b.center); cam.fieldOfView = 40f;
            cam.Render();
            RenderTexture.active = rt; var t = new Texture2D(600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 600, 900), 0, 0); t.Apply(); RenderTexture.active = null;
            File.WriteAllBytes(Out + "/sword_built.png", t.EncodeToPNG()); File.WriteAllLines(Out + "/sword_built.txt", lines);
            Object.DestroyImmediate(go); Object.DestroyImmediate(camGo); Object.DestroyImmediate(lightGo); rt.Release();
        }

        public static void Candidates()
        {
            Directory.CreateDirectory(Out);
            const int cw = 220, ch = 560; int cols = 9;
            var list = Paths.Where(p => AssetDatabase.LoadAssetAtPath<GameObject>(p)).ToList();
            int rows = (list.Count + cols - 1) / cols;
            var sheet = new Texture2D(cw * cols, ch * rows, TextureFormat.RGB24, false);
            var fill = Enumerable.Repeat(new Color(0.35f, 0.35f, 0.38f), sheet.width * sheet.height).ToArray(); sheet.SetPixels(fill);
            var camGo = new GameObject("cam"); var cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.35f, 0.35f, 0.38f);
            var lightGo = new GameObject("light"); var l = lightGo.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.3f; lightGo.transform.rotation = Quaternion.Euler(35, 150, 0);
            var rt = new RenderTexture(cw, ch, 24); cam.targetTexture = rt;
            var lines = new List<string>();
            for (int i = 0; i < list.Count; i++)
            {
                var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(list[i]));
                go.transform.position = new Vector3(0, -500, 0);
                var rends = go.GetComponentsInChildren<Renderer>();
                var b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
                // stand the long axis up
                Vector3 s = b.size; float len = Mathf.Max(s.x, s.y, s.z);
                if (s.x >= s.y && s.x >= s.z) go.transform.rotation = Quaternion.Euler(0, 0, 90);
                else if (s.z >= s.y && s.z >= s.x) go.transform.rotation = Quaternion.Euler(90, 0, 0);
                b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
                // the flat face to the camera
                Vector3 sz = b.size; bool faceX = sz.x >= sz.z;
                cam.transform.position = b.center + (faceX ? Vector3.back : Vector3.left) * 5f; cam.transform.LookAt(b.center);
                cam.orthographicSize = Mathf.Max(b.size.y, (faceX ? b.size.x : b.size.z) * ch / (float)cw) * 0.55f;
                cam.Render();
                RenderTexture.active = rt; var t = new Texture2D(cw, ch, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, cw, ch), 0, 0); t.Apply(); RenderTexture.active = null;
                int cx = (i % cols) * cw, cy = (rows - 1 - i / cols) * ch;
                sheet.SetPixels(cx, cy, cw, ch, t.GetPixels());
                Object.DestroyImmediate(t);
                lines.Add($"{i + 1,2} (row {i / cols + 1}, col {i % cols + 1}): {Path.GetFileNameWithoutExtension(list[i])} ({list[i].Split('/')[2]}), length {len:0.00} m");
                Object.DestroyImmediate(go);
            }
            File.WriteAllBytes(Out + "/sword_candidates.png", sheet.EncodeToPNG());
            File.WriteAllLines(Out + "/sword_candidates.txt", lines);
            Object.DestroyImmediate(camGo); Object.DestroyImmediate(lightGo); rt.Release();
            Debug.Log("[GMR30Sword] " + lines.Count + " candidates");
        }
    }
}
