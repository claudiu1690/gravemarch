using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gravemarch.Core
{
    /// Round 14: switches for measuring what the GPU spends at 100+ alive (autotest -gpusweep), in memory only
    /// (the pipeline asset on disk is never written).
    public static class RenderTuning
    {
        static UniversalRenderPipelineAsset Urp => (QualitySettings.renderPipeline ?? GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
        static readonly Dictionary<Light, LightShadows> savedLights = new();
        static float baseDist = -1; static int baseCascades = -1, baseMsaa = -1;

        public static bool SkeletonShadowsOff;

        static void Remember()
        {
            var u = Urp; if (!u || baseDist >= 0) return;
            baseDist = u.shadowDistance; baseCascades = u.shadowCascadeCount; baseMsaa = u.msaaSampleCount;
        }

        /// The horde's plain skeletons (not bosses, lords, captains, elites).
        static bool Plain(Enemy e) => e && e.kind != null && !e.kind.boss && !e.kind.elite && !e.kind.captain;

        public static void ApplySkeletonShadows()
        {
            foreach (var e in Enemy.All)
            {
                if (!Plain(e) || e.rends == null) continue;
                var mode = SkeletonShadowsOff ? ShadowCastingMode.Off : ShadowCastingMode.On;
                foreach (var r in e.rends) if (r && r.shadowCastingMode != mode) r.shadowCastingMode = mode;
                if (e.props != null) foreach (var r in e.props) if (r && r.shadowCastingMode != mode) r.shadowCastingMode = mode;
            }
        }

        public static void AdditionalShadows(bool on)
        {
            if (!on)
            {
                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type != LightType.Directional && l.shadows != LightShadows.None) { savedLights[l] = l.shadows; l.shadows = LightShadows.None; }
            }
            else { foreach (var kv in savedLights) if (kv.Key) kv.Key.shadows = kv.Value; savedLights.Clear(); }
        }

        public static void Shadows(float distance, int cascades)
        {
            Remember(); var u = Urp; if (!u) return;
            u.shadowDistance = distance < 0 ? baseDist : distance;
            u.shadowCascadeCount = cascades < 0 ? baseCascades : cascades;
        }

        public static void Msaa(int samples) { Remember(); var u = Urp; if (u) u.msaaSampleCount = samples < 0 ? baseMsaa : samples; }

        public static void Reset()
        {
            SkeletonShadowsOff = false; ApplySkeletonShadows(); AdditionalShadows(true); Shadows(-1, -1); Msaa(-1);
        }

        /// What the battle scene asks of the GPU: lights by type and shadows, the pipeline's shadow settings.
        public static string SceneNote()
        {
            var ls = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.isActiveAndEnabled).ToList();
            var u = Urp;
            int skel = Enemy.All.Count(e => Plain(e) && e.Alive);
            float rendsPer = Enemy.All.Where(e => Plain(e) && e.rends != null).Select(e => (float)e.rends.Length).DefaultIfEmpty(0).Average();
            float propsPer = Enemy.All.Where(e => Plain(e) && e.props != null).Select(e => (float)e.props.Length).DefaultIfEmpty(0).Average();
            var mesh = Enemy.All.Where(e => Plain(e) && e.rends != null).SelectMany(e => e.rends).Where(r => r && r.sharedMesh).Select(r => r.sharedMesh).Distinct()
                .Select(m => $"{m.name} {m.triangles.Length / 3} tris").Take(6);
            return $"lights: {ls.Count(l => l.type == LightType.Directional)} directional ({ls.Count(l => l.type == LightType.Directional && l.shadows != LightShadows.None)} with shadows), " +
                   $"{ls.Count(l => l.type == LightType.Point)} point ({ls.Count(l => l.type == LightType.Point && l.shadows != LightShadows.None)} with shadows), " +
                   $"{ls.Count(l => l.type == LightType.Spot)} spot ({ls.Count(l => l.type == LightType.Spot && l.shadows != LightShadows.None)} with shadows); " +
                   $"pipeline: shadow distance {(u ? u.shadowDistance : -1)}, cascades {(u ? u.shadowCascadeCount : -1)}, MSAA {(u ? u.msaaSampleCount : -1)}, HDR {(u ? u.supportsHDR : false)}; " +
                   $"skeletons alive {skel}, skinned renderers per skeleton {rendsPer:0.0}, mesh renderers per skeleton {propsPer:0.0}; meshes: {string.Join(", ", mesh)}";
        }
    }
}
