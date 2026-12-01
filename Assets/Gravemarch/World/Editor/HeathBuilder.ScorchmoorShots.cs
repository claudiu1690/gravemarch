using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gravemarch.Core;
using Gravemarch.WorldEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static partial class HeathBuilder
{
    [MenuItem("Gravemarch/March/Render Scorchmoor play still")]
    public static void ScorchmoorPlayStill() => MarchFieldCapture.InEditorScenes(RenderScorchmoorPlayStill);

    static void RenderScorchmoorPlayStill()
    {
        EditorSceneManager.OpenScene(ScorchmoorPath);
        const int width = 1920, height = 1080;
        var cam = MarchFieldCapture.CaptureCamera(width,height);
        // The third-person battle endpoint retains enough skyline to judge the hands at play scale.
        const float yaw = -3f;
        R35FieldShots.GamePose(cam,On(1,-26),yaw,false);
        PreviewBodyLight("Body key",BodyLight.Tint("Battle_Scorchmoor"),BodyLight.Key,38,yaw-28);
        PreviewBodyLight("Body top",new Color32(0xDC,0xE6,0xFF,255),BodyLight.Top,78,yaw+180);

        const string idlePath = "Assets/Synty/AnimationBaseLocomotion/Animations/Polygon/Masculine/Idle/A_Idle_Standing_Masc.fbx";
        var clip = AssetDatabase.LoadAllAssetsAtPath(idlePath).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
        const string bodies = "Assets/Gravemarch/World/Enemies/CH_Thrall_";
        var models = new[] { AssetDatabase.LoadAssetAtPath<GameObject>(bodies+"A.prefab"),
            AssetDatabase.LoadAssetAtPath<GameObject>(bodies+"B.prefab") };
        var figures = new GameObject("Still only - Cinder thralls");
        var materials = new Dictionary<Material,Material>();
        var graph = PlayableGraph.Create("Scorchmoor standing thralls");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        try
        {
            var random = new System.Random(2711);
            var positions = new List<Vector3>();
            // A broken approach to the scar, with nearer bodies apart and several smaller silhouettes upfield.
            for (int i=0; i<20; i++)
            {
                float depth = i/5 * 4.3f;
                Vector3 foot = default;
                bool placed = false;
                for (int attempt=0; attempt<24 && !placed; attempt++)
                {
                    float x = (i%5 - 2) * (2.5f + depth*.15f) + (float)random.NextDouble()*2-1;
                    float z = -21 + depth + (float)random.NextDouble()*2.2f;
                    if (!NavMesh.SamplePosition(On(x,z),out var hit,1,NavMesh.AllAreas)) continue;
                    foot = hit.position;
                    Vector3 feet = cam.WorldToViewportPoint(foot);
                    Vector3 head = cam.WorldToViewportPoint(foot+Vector3.up*1.9f);
                    placed = feet.z>0 && feet.x>.04f && feet.x<.96f && feet.y>.03f && head.y<.97f &&
                             positions.All(p => (p-foot).sqrMagnitude>1.3f);
                }
                if (!placed) throw new InvalidDataException("Could not stage thrall "+(i+1));
                positions.Add(foot);
                var model = Object.Instantiate(models[i%2],figures.transform);
                model.transform.SetPositionAndRotation(foot,Quaternion.Euler(0,164+(float)random.NextDouble()*42,0));
                model.transform.localScale *= EnemyKind.CinderThrall.scale;
                var animator = model.GetComponentInChildren<Animator>();
                animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var sample = AnimationClipPlayable.Create(graph,clip);
                AnimationPlayableOutput.Create(graph,model.name,animator).SetSourcePlayable(sample);
                sample.SetTime(random.NextDouble()*clip.length);
                foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    r.updateWhenOffscreen = true;
                    r.renderingLayerMask |= BodyLight.BodiesLayer;
                    r.sharedMaterials = r.sharedMaterials.Select(m => PreviewMaterial(m,materials)).ToArray();
                }
            }
            graph.Evaluate(0);
            // Skin bounds include the whole animation envelope. Use the actual idle soles on this slope.
            var baked = new Mesh();
            try
            {
                foreach (Transform model in figures.transform)
                {
                    float sole = float.PositiveInfinity;
                    foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s=>s.enabled && s.sharedMesh))
                    {
                        skin.BakeMesh(baked);
                        foreach (var v in baked.vertices) sole = Mathf.Min(sole,skin.transform.TransformPoint(v).y);
                    }
                    if (float.IsInfinity(sole)) throw new InvalidDataException("Thrall has no visible skin.");
                    var foot = model.position;
                    model.position += Vector3.up*(GroundH(foot.x,foot.z)-sole);
                }
            }
            finally { Object.DestroyImmediate(baked); }
            WorldKit.SimulateParticles(3.5f);
            var image = MarchFieldCapture.Capture(cam,width,height);
            try
            {
                const string dir = "docs/shots/scorchmoor";
                Directory.CreateDirectory(dir);
                File.WriteAllBytes(Path.Combine(dir,"play-still.png"),image.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(image); }
        }
        finally
        {
            graph.Destroy();
            Object.DestroyImmediate(figures);
            foreach (var material in materials.Values) Object.DestroyImmediate(material);
        }
    }

    static Material PreviewMaterial(Material source, Dictionary<Material,Material> materials)
    {
        if (materials.TryGetValue(source,out var copy)) return copy;
        copy = new Material(source);
        materials.Add(source,copy);
        if (copy.HasProperty("_EmissionColor") &&
            !(copy.IsKeywordEnabled("_EMISSION") && copy.GetColor("_EmissionColor").maxColorComponent>BodyLight.Self))
        {
            if (copy.HasProperty("_EmissionMap")) copy.SetTexture("_EmissionMap",copy.mainTexture);
            copy.SetColor("_EmissionColor",Color.white*BodyLight.Self);
            copy.EnableKeyword("_EMISSION");
        }
        return copy;
    }

    static void PreviewBodyLight(string name, Color colour, float intensity, float pitch, float yaw)
    {
        var l = new GameObject(name).AddComponent<Light>();
        l.type = LightType.Directional; l.color = colour; l.intensity = intensity;
        l.transform.rotation = Quaternion.Euler(pitch,yaw,0);
        l.renderingLayerMask = (int)BodyLight.BodiesLayer;
        l.GetUniversalAdditionalLightData().renderingLayers = BodyLight.BodiesLayer;
    }
}
