using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    /// Scene-authored dressing for one province that uses this arena.
    public sealed class ArenaVariant : MonoBehaviour
    {
        public string province;
        public bool isBase;
        public GameObject[] hide;
        public bool lighting;
        public Color fogColor;
        public float fogDensity;
        public Color ambientSky, ambientEquator, ambientGround;
        public Color sunColor;
        public float sunIntensity;

        // The base variant owns the temporary selection state for the lifetime of the scene.
        Dictionary<GameObject, bool> hidden = new Dictionary<GameObject, bool>();
        LightingState originalLighting;

        public static void Select(string province)
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.isLoaded) return;

            var variants = new List<ArenaVariant>();
            foreach (var root in scene.GetRootGameObjects())
                variants.AddRange(root.GetComponentsInChildren<ArenaVariant>(true));
            if (variants.Count == 0) return;

            var fallback = variants.Find(v => v.isBase);
            var selected = variants.Find(v => string.Equals(v.province, province, StringComparison.OrdinalIgnoreCase)) ?? fallback;
            var state = fallback ?? variants[0];
            state.UpdateHidden(selected);
            if (state.originalLighting != null)
            {
                state.originalLighting.Restore();
                state.originalLighting = null;
            }

            foreach (var variant in variants)
                if (variant != selected) variant.gameObject.SetActive(false);

            if (!selected) return;
            selected.gameObject.SetActive(true);
            if (selected.lighting)
            {
                state.originalLighting = new LightingState();
                selected.ApplyLighting();
            }
        }

        void UpdateHidden(ArenaVariant selected)
        {
            var targets = selected && selected.hide != null ? selected.hide : Array.Empty<GameObject>();
            foreach (var entry in hidden)
                if (entry.Key && Array.IndexOf(targets, entry.Key) < 0) entry.Key.SetActive(entry.Value);

            var next = new Dictionary<GameObject, bool>();
            foreach (var target in targets)
            {
                if (!target || target.scene != gameObject.scene || next.ContainsKey(target)) continue;
                next.Add(target, hidden.TryGetValue(target, out bool original) ? original : target.activeSelf);
                target.SetActive(false);
            }
            hidden = next;
        }

        void ApplyLighting()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = ambientEquator;
            RenderSettings.ambientGroundColor = ambientGround;
            var sun = RenderSettings.sun;
            if (sun)
            {
                sun.color = sunColor;
                sun.intensity = sunIntensity;
            }
        }

        sealed class LightingState
        {
            readonly bool fog = RenderSettings.fog;
            readonly FogMode fogMode = RenderSettings.fogMode;
            readonly Color fogColor = RenderSettings.fogColor;
            readonly float fogDensity = RenderSettings.fogDensity;
            readonly AmbientMode ambientMode = RenderSettings.ambientMode;
            readonly Color sky = RenderSettings.ambientSkyColor;
            readonly Color equator = RenderSettings.ambientEquatorColor;
            readonly Color ground = RenderSettings.ambientGroundColor;
            readonly Light sun = RenderSettings.sun;
            readonly Color sunColor;
            readonly float sunIntensity;

            public LightingState()
            {
                if (!sun) return;
                sunColor = sun.color;
                sunIntensity = sun.intensity;
            }

            public void Restore()
            {
                RenderSettings.fog = fog;
                RenderSettings.fogMode = fogMode;
                RenderSettings.fogColor = fogColor;
                RenderSettings.fogDensity = fogDensity;
                RenderSettings.ambientMode = ambientMode;
                RenderSettings.ambientSkyColor = sky;
                RenderSettings.ambientEquatorColor = equator;
                RenderSettings.ambientGroundColor = ground;
                if (sun)
                {
                    sun.color = sunColor;
                    sun.intensity = sunIntensity;
                }
            }
        }
    }
}
