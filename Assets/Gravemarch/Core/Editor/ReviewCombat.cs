using System.IO;
using System.Linq;
using System.Text;
using Gravemarch.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gravemarch.CoreEditor
{
    /// 2026-12-05 owner review, combat lane (Logs/review_fixes/combat_status.md):
    ///   Prepare  : the body stencil pass on PC_Renderer (ground rings never paint bodies), the rebuilt demon rift prefabs,
    ///              and the archers' stride measurement. Idempotent.
    ///   Player   : Prepare, then the proof player in Builds/Player_review_combat/ (never Build/).
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.CoreEditor.ReviewCombat.Prepare -Log Logs\review_fixes\unity_prepare.log
    public static class ReviewCombat
    {
        const string Renderer = "Assets/Settings/PC_Renderer.asset", MaskMat = "Assets/Gravemarch/FX/Materials/GM_BodyMask.mat";
        const string FeatureName = "GM Body Mask";
        static string Report => Path.GetFullPath("Logs/review_fixes/combat_editor.txt");

        public static void Prepare()
        {
            var log = new StringBuilder();
            BodyMask(log);
            Gravemarch.FXEditor.GMFxSpawn.ReviewRift();
            log.AppendLine("rift: spawn_rift / spawn_rift_fast rebuilt (fire licks added)");
            Strides(log);
            Directory.CreateDirectory(Path.GetDirectoryName(Report));
            File.WriteAllText(Report, log.ToString());
            Debug.Log("[ReviewCombat]\n" + log);
            AssetDatabase.SaveAssets();
        }

        public static void Player()
        {
            Prepare();
            GMCoreBuild.BuildExe(false, "Builds/Player_review_combat/Gravemarch.exe", true, false);
        }

        /// The Render Objects feature that writes stencil bit 8 over the hero and enemies (Gravemarch/FX/BodyMask).
        public static void BodyMask(StringBuilder log)
        {
            var shader = Shader.Find("Gravemarch/FX/BodyMask");
            if (!shader) throw new System.InvalidOperationException("Gravemarch/FX/BodyMask shader missing");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaskMat);
            if (!mat) { mat = new Material(shader) { name = "GM_BodyMask" }; AssetDatabase.CreateAsset(mat, MaskMat); }
            else if (mat.shader != shader) { mat.shader = shader; EditorUtility.SetDirty(mat); }

            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Renderer);
            if (!data) throw new System.InvalidOperationException("PC_Renderer missing");
            var feature = data.rendererFeatures.OfType<RenderObjects>().FirstOrDefault(f => f && f.name == FeatureName);
            if (!feature)
            {
                feature = ScriptableObject.CreateInstance<RenderObjects>();
                feature.name = FeatureName;
                AssetDatabase.AddObjectToAsset(feature, data);
                var so = new SerializedObject(data);
                var list = so.FindProperty("m_RendererFeatures");
                var map = so.FindProperty("m_RendererFeatureMap");
                list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feature;
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long id);
                map.arraySize++; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                so.ApplyModifiedPropertiesWithoutUndo();
                log.AppendLine("body mask: Render Objects feature added to PC_Renderer");
            }
            var s = feature.settings;
            s.passTag = FeatureName;
            s.Event = RenderPassEvent.AfterRenderingOpaques;
            s.filterSettings.RenderQueueType = RenderQueueType.Opaque;
            s.filterSettings.LayerMask = (1 << 8) | (1 << 9);
            s.filterSettings.PassNames = new string[0];
            s.overrideMode = RenderObjects.RenderObjectsSettings.OverrideMaterialMode.Material;
            s.overrideMaterial = mat; s.overrideMaterialPassIndex = 0;
            s.overrideDepthState = false;
            s.stencilSettings.overrideStencilState = false;
            feature.SetActive(true);
            feature.Create();
            EditorUtility.SetDirty(feature); EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            log.AppendLine($"body mask: feature '{FeatureName}' on {Renderer}, layers 8+9, opaque queue, after opaques, material {MaskMat}");
        }

        /// The ground speed each locomotion clip really carries on the archers' own bodies: the planted foot's backward
        /// speed under the body (root still, in-place clip). Compared with the library's natural speed the gait uses.
        public static void Strides(StringBuilder log)
        {
            var lib = Library.I;
            string[] bodies = { "GM_SkeletonArcherRanger", "GM_SkeletonArcherP9", "GM_GraveGuard" };
            string[] clips = { "r36_walk_femn", "r36_run_femn", "e_walk", "e_run", "k_walk", "k_run_F" };
            log.AppendLine("strides (body at scale 1; the library's natural speed is what the gait divides by):");
            foreach (var b in bodies)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Gravemarch/Core/Generated/Prefabs/{b}.prefab");
                if (!prefab) { log.AppendLine($"  {b}: missing"); continue; }
                var go = Object.Instantiate(prefab); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); go.transform.localScale = Vector3.one;
                var a = go.GetComponentInChildren<Animator>(true);
                if (!a || !a.isHuman) { log.AppendLine($"  {b}: no humanoid animator"); Object.DestroyImmediate(go); continue; }
                a.applyRootMotion = false;
                foreach (var key in clips)
                {
                    var entry = lib.clips.FirstOrDefault(c => c.key == key);
                    if (entry == null || !entry.clip) { log.AppendLine($"  {b} {key}: no clip"); continue; }
                    float sp = Stride(a, go.transform, entry.clip, out float cadence);
                    log.AppendLine($"  {b} {key}: measured {sp:0.00} m/s, library natural {entry.naturalSpeed:0.00} m/s (ratio {sp / Mathf.Max(.01f, entry.naturalSpeed):0.00}), humanScale {a.humanScale:0.000}, cycle {entry.clip.length:0.00} s");
                }
                Object.DestroyImmediate(go);
            }
        }

        /// Each foot travels back under the body by exactly the body's travel per cycle (and forward as much in its swing),
        /// so the clip's ground speed is one foot's total backward travel over one cycle, averaged over both feet.
        static float Stride(Animator a, Transform root, AnimationClip clip, out float cadence)
        {
            var g = PlayableGraph.Create("stride"); g.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var o = AnimationPlayableOutput.Create(g, "o", a); var p = AnimationClipPlayable.Create(g, clip);
            p.SetApplyFootIK(false); o.SetSourcePlayable(p); g.Play();
            var lf = a.GetBoneTransform(HumanBodyBones.LeftFoot); var rf = a.GetBoneTransform(HumanBodyBones.RightFoot);
            float dt = 1f / 240f, backL = 0f, backR = 0f; cadence = 0;
            p.SetTime(0); g.Evaluate(0);
            Vector3 pl = root.InverseTransformPoint(lf.position), pr = root.InverseTransformPoint(rf.position);
            for (float t = dt; t <= clip.length + 1e-4f; t += dt)
            {
                p.SetTime(t); g.Evaluate(0);
                Vector3 l = root.InverseTransformPoint(lf.position), r = root.InverseTransformPoint(rf.position);
                backL += Mathf.Max(0f, pl.z - l.z); backR += Mathf.Max(0f, pr.z - r.z);
                pl = l; pr = r;
            }
            g.Destroy();
            return (backL + backR) * .5f / clip.length;
        }
    }
}
