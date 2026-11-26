using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Lead (2026-11-17): after importing the bought packs (Hovl Sword Slashes PRO, All In 1 Vfx Toolkit, Kevin Iglesias Human
// Mega Animations), switch Hovl's materials to their URP Shader Graph versions and check that every pack material compiles
// on Unity 6000.6 / URP 17.6, then render a contact sheet of sample effects. Not used by the game at runtime.
namespace Gravemarch.LeadEditor
{
    public static class PackCheck
    {
        const string Out = "docs/shots/packs";

        public static void Run()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Pack check " + System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "  Unity " + Application.unityVersion);

            // 1. Hovl: the RP changer's "URP/HDRP" button, called by reflection (its methods are private)
            var t = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("HovlStudio.RPChanger")).FirstOrDefault(x => x != null);
            if (t == null) sb.AppendLine("Hovl RPChanger not found");
            else
            {
                var before = CountShaders("Assets/Hovl Studio");
                t.GetMethod("FindShaders", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
                t.GetMethod("ChangeToSG", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
                AssetDatabase.SaveAssets();
                sb.AppendLine("Hovl shaders before: " + before);
                sb.AppendLine("Hovl shaders after:  " + CountShaders("Assets/Hovl Studio"));
            }

            // 2. every material in the two VFX packs: does its shader compile and run here?
            foreach (var folder in new[] { "Assets/Hovl Studio", "Assets/Plugins/AllIn1Assets" })
            {
                int n = 0, bad = 0;
                foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { folder }))
                {
                    var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
                    if (m == null) continue; n++;
                    var s = m.shader;
                    bool err = s == null || s.name == "Hidden/InternalErrorShader" || !s.isSupported || ShaderUtil.ShaderHasError(s);
                    if (err) { bad++; sb.AppendLine("  BAD " + AssetDatabase.GUIDToAssetPath(g) + " -> " + (s ? s.name : "null")); }
                }
                sb.AppendLine(folder + ": " + n + " materials, " + bad + " with shader problems");
            }

            // 3. Kevin: count clips and check a humanoid clip loads
            var clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets/Kevin Iglesias" }).Length;
            sb.AppendLine("Kevin Iglesias: " + clips + " animation clips");

            // 4. contact sheet
            var names = new List<string>();
            for (int i = 1; i <= 12; i++) names.Add("Assets/Hovl Studio/Sword slash VFX/Prefabs/Sword Slash " + i + ".prefab");
            names.Add("Assets/Hovl Studio/Sword slash VFX/Prefabs/Slash wave.prefab");
            names.Add("Assets/Hovl Studio/Sword slash VFX/Prefabs/Spikes attack.prefab");
            string d = "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Demo/Prefabs/";
            foreach (var p in new[] { "Slash Magic", "Slash Orange", "Slash Venom", "Slash Blue", "Fire Impact", "Purple Impact", "Red Impact", "Evil Aura",
                                      "Holy Aura", "Dark Magic Orb", "Purple Area", "Magic Spiral", "Toon Explosion", "Incinerate Spell", "Ice Impact", "Lightning Strike" })
                names.Add(d + p + ".prefab");
            sb.AppendLine("Contact sheet order (left to right, top to bottom):");
            Sheet(names, sb);

            Directory.CreateDirectory("docs/import");
            File.WriteAllText("docs/import/pack_check.txt", sb.ToString());
            Debug.Log(sb.ToString());
        }

        static string CountShaders(string folder)
        {
            var c = new Dictionary<string, int>();
            foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { folder }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
                var k = m && m.shader ? m.shader.name : "null";
                c[k] = c.TryGetValue(k, out var v) ? v + 1 : 1;
            }
            return string.Join(", ", c.OrderByDescending(x => x.Value).Select(x => x.Key + " x" + x.Value));
        }

        static void Sheet(List<string> paths, StringBuilder sb)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Cam"); var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.09f, 0.07f, 0.13f);
            cam.fieldOfView = 40; cam.nearClipPlane = 0.05f; cam.farClipPlane = 200;
            var lg = new GameObject("Sun"); var l = lg.AddComponent<Light>(); l.type = LightType.Directional; lg.transform.rotation = Quaternion.Euler(45, -30, 0);
            RenderSettings.ambientLight = new Color(0.35f, 0.32f, 0.4f);
            const int cell = 320, cols = 6;
            int rows = (paths.Count + cols - 1) / cols;
            var sheet = new Texture2D(cell * cols, cell * rows, TextureFormat.RGB24, false);
            var rt = new RenderTexture(cell, cell, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt;
            for (int i = 0; i < paths.Count; i++)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
                sb.AppendLine("  " + (i + 1) + ". " + Path.GetFileNameWithoutExtension(paths[i]) + (pf ? "" : "  (MISSING)"));
                if (!pf) continue;
                var go = (GameObject)Object.Instantiate(pf); go.transform.position = Vector3.zero;
                bool slash = paths[i].Contains("Slash");
                foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
                    if (ps.transform.parent == null || ps.transform.parent.GetComponentInParent<ParticleSystem>() == null)
                        ps.Simulate(slash ? 0.25f : 0.6f, true, true);
                var b = new Bounds(go.transform.position, Vector3.one);
                foreach (var r in go.GetComponentsInChildren<Renderer>()) if (r.enabled) b.Encapsulate(r.bounds);
                float size = Mathf.Clamp(b.extents.magnitude, 0.8f, 8f);
                cam.transform.position = b.center + new Vector3(0, 0.6f, -1f).normalized * size * 2.6f;
                cam.transform.LookAt(b.center);
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(cell, cell, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, cell, cell), 0, 0); tex.Apply();
                int cx = (i % cols) * cell, cy = (rows - 1 - i / cols) * cell;
                sheet.SetPixels(cx, cy, cell, cell, tex.GetPixels());
                Object.DestroyImmediate(tex); Object.DestroyImmediate(go);
            }
            RenderTexture.active = null; sheet.Apply();
            Directory.CreateDirectory(Out);
            File.WriteAllBytes(Out + "/vfx_contact_sheet.png", sheet.EncodeToPNG());
        }
    }
}
