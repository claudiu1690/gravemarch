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
            // Blackfen's road accents (Route_04 pools, B_ShackRuin) left 2026-12-05: it is an arena now and
            // ArenaBlackfen bakes its own lamp and corpse-light accents into the scene.
            // Redwater Gate's "Gate chains" accent (found on the round-37 "Dry ditch and fallen drawbridge") left 2026-12-05:
            // the gate is an ArenaGate arena now and bakes its own watch-fire lights into the scene.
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
