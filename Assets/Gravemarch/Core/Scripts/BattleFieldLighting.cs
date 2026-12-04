using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gravemarch.Core
{
    // Lives on the field Volume. The shared PC renderer outlives the scene.
    public sealed class BattleFieldLighting : MonoBehaviour
    {
        public ScriptableRendererFeature occlusion;
        public float intensity, radius;
        string original;

        [System.Serializable] class Settings { public float Intensity, Radius, DirectLightingStrength; }
        [System.Serializable] class Feature { public Settings m_Settings = new(); }

        void OnEnable()
        {
            GameEvents.RunEnded += End;
            GameEvents.FlowChanged += Flow;
            ApplyOcclusion();
        }

        void ApplyOcclusion()
        {
            if (!occlusion || original != null) return;
            original = JsonUtility.ToJson(occlusion);
            var patch = new Feature();
            patch.m_Settings.Intensity = intensity;
            patch.m_Settings.Radius = radius;
            patch.m_Settings.DirectLightingStrength = .4f;
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(patch), occlusion);
        }

        void OnDisable()
        {
            GameEvents.RunEnded -= End;
            GameEvents.FlowChanged -= Flow;
            RestoreOcclusion();
        }

        void End(RunResult _) => RestoreOcclusion();
        void Flow(FlowState state)
        {
            if (state == FlowState.Battle) ApplyOcclusion();
            else if (state != FlowState.Paused && state != FlowState.LevelUp) RestoreOcclusion();
        }

        void RestoreOcclusion()
        {
            if (occlusion && original != null) JsonUtility.FromJsonOverwrite(original, occlusion);
            original = null;
        }

        void Start()
        {
            if (gameObject.scene.name == "Battle_Blackfen")
            {
                var fight = GameObject.Find("Route_04").transform.position;
                var pools = FindObjectsByType<Transform>(FindObjectsSortMode.None)
                    .Where(t => t.gameObject.scene == gameObject.scene && t.name == "SM_Env_Spirit_Pool_01")
                    .OrderBy(t => (t.position - fight).sqrMagnitude).Take(4)
                    .OrderByDescending(t => {
                        var r = t.GetComponentInChildren<Renderer>();
                        return r ? r.bounds.size.x * r.bounds.size.z : 0f;
                    }).Take(2);
                foreach (var pool in pools)
                    Accent("Marsh glow", pool.position + Vector3.up * .6f, new Color(.35f, 1, .65f), 3, 9);
                Accent("Ruin ember", GameObject.Find("B_ShackRuin").transform.position + Vector3.up * 1.5f,
                    new Color(1, .55f, .22f), 4, 12);
            }
            else if (gameObject.scene.name == "Battle_RedwaterGate")
            {
                var ditch = GameObject.Find("Dry ditch and fallen drawbridge").transform;
                Accent("Gate chains", ditch.TransformPoint(new Vector3(0, 1.5f, 137.77f)),
                    new Color(1, .55f, .22f), 4, 12);
            }
        }

        void Accent(string title, Vector3 position, Color colour, float power, float range)
        {
            var point = new GameObject(title).AddComponent<Light>();
            point.transform.SetParent(transform, false);
            point.transform.position = position;
            point.type = LightType.Point;
            point.shadows = LightShadows.None;
            point.color = colour;
            point.intensity = power;
            point.range = range;
        }
    }
}
