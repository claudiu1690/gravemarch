using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Gravemarch.FXEditor
{
    /// Round 18 (lead, one-off, Cinderwick only): the green spirit pools World put on every grave spawn marker and ambush point
    /// (SM_Env_Spirit_Pool_01 + a "Light_Wight_*" point light) clash with the Cinder Host palette. They mark gameplay spawn
    /// sources (BattleMarkers.graveSpawns -> Battle.graves), so they are re-coloured to ember, not removed.
    /// Probe:  Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxCinderPools.Probe   (writes docs/shots/round18/vfx/cinder_pools.txt)
    /// Apply:  Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxCinderPools.Apply   (saves Battle_Cinderwick.unity)
    /// Note: World's MarchBuilder rebuilds this scene from code; a rebuild brings the green back unless World adopts the change.
    public static class GMFxCinderPools
    {
        const string Scene = "Assets/Gravemarch/World/Scenes/Battle_Cinderwick.unity";
        const string MatPath = GMFxKit.Root + "Materials/SpiritPool_Ember.mat";
        static readonly Color Ember = new(1f, 0.42f, 0.12f);

        static bool IsPool(GameObject g) => g.name.StartsWith("SM_Env_Spirit_Pool");
        static bool IsWight(Light l) => l.name.StartsWith("Light_Wight_Grave") || l.name.StartsWith("Light_Wight_Ambush");

        public static void Probe() => Run(false);
        public static void Apply() => Run(true);

        static void Run(bool apply)
        {
            var scene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
            var sb = new StringBuilder();
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToList();
            var pools = all.Where(IsPool).ToList();
            var lights = all.SelectMany(g => g.GetComponents<Light>()).Where(IsWight).ToList();
            sb.AppendLine($"{pools.Count} spirit pools, {lights.Count} Wight lights (grave / ambush) in {Scene}");
            foreach (var p in pools)
            {
                var r = p.GetComponentInChildren<Renderer>(true);
                var comps = string.Join(",", p.GetComponents<Component>().Select(c => c.GetType().Name));
                sb.AppendLine($"  pool {p.transform.position:0.0} parent {(p.transform.parent ? p.transform.parent.name : "-")} components {comps} materials {(r ? string.Join(",", r.sharedMaterials.Select(m => m ? m.name + "(" + m.shader.name + ")" : "null")) : "none")}");
            }
            foreach (var l in lights) sb.AppendLine($"  light {l.name} {l.transform.position:0.0} {l.type} colour {l.color} intensity {l.intensity:0.0} range {l.range:0.0} mode {l.lightmapBakeType}");

            Material src = pools.Select(p => p.GetComponentInChildren<Renderer>(true)).Where(r => r).SelectMany(r => r.sharedMaterials).FirstOrDefault(m => m);
            if (src)
            {
                sb.AppendLine($"source material {AssetDatabase.GetAssetPath(src)} shader {src.shader.name}");
                var so = new SerializedObject(src); var it = so.GetIterator();
                while (it.NextVisible(true)) if (it.propertyType == SerializedPropertyType.Color) sb.AppendLine($"    {it.propertyPath} = {it.colorValue}");
                foreach (var tp in src.GetTexturePropertyNames()) if (src.GetTexture(tp)) sb.AppendLine($"    tex {tp} = {AssetDatabase.GetAssetPath(src.GetTexture(tp))}");
            }

            if (apply && src)
            {
                var m = new Material(src) { name = "SpiritPool_Ember" };
                // every green-dominant colour property (the water tint, glow, emission): keep its brightness, move its hue to ember
                var sh = m.shader;
                for (int i = 0; i < sh.GetPropertyCount(); i++)
                {
                    if (sh.GetPropertyType(i) != UnityEngine.Rendering.ShaderPropertyType.Color) continue;
                    string cp = sh.GetPropertyName(i);
                    Color c = m.GetColor(cp); float v = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                    if (v < 0.05f || c.g < c.r + 0.1f || c.g < c.b) continue;
                    m.SetColor(cp, new Color(Ember.r * v, Ember.g * v, Ember.b * v, c.a));
                    sb.AppendLine($"    recoloured {cp}: {c} -> {m.GetColor(cp)}");
                }
                m = GMFxKit.Save(m, MatPath);
                int n = 0;
                foreach (var p in pools)
                    foreach (var r in p.GetComponentsInChildren<Renderer>(true))
                    {
                        var mats = r.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++) if (mats[i] == src) { mats[i] = m; n++; }
                        r.sharedMaterials = mats;
                    }
                foreach (var l in lights) { float i0 = l.intensity; l.color = new Color(1f, 0.45f, 0.16f); l.intensity = i0; }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                sb.AppendLine($"APPLIED: {n} pool material slots -> {MatPath}; {lights.Count} lights -> ember (1, 0.45, 0.16), intensity kept; scene saved");
            }
            Directory.CreateDirectory(Path.GetFullPath("docs/shots/round18/vfx"));
            File.WriteAllText(Path.GetFullPath("docs/shots/round18/vfx/cinder_pools" + (apply ? "_applied" : "") + ".txt"), sb.ToString());
            Debug.Log("[GMFxCinderPools]\n" + sb);
        }
    }
}
