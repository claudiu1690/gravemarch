using Gravemarch.Core;
using UnityEngine;

namespace Gravemarch.FX
{
    /// Round 29: the demon portal at an Arena stair top (brief r29_round, VFX). An upright ring of fire about 3 m tall, ember
    /// orange and deep gold: it opens in 1 s, holds while the demons stream out, then closes in 0.5 s.
    ///   GMFxPortal.Open(position, facing, holdSeconds)
    /// position: the ground point at the stair top (the ring stands on it). facing: the way the demons come out (into the
    /// terrace). Start walking the bodies through at GMFxPortal.OpenTime (1 s) after the call. Returns the seconds until it is
    /// fully shut (OpenTime + holdSeconds + CloseTime). No lights, no scripts on the effect; pooled like every other effect.
    public static class GMFxPortal
    {
        public const float OpenTime = 1f, CloseTime = 0.5f;

        public static float Open(Vector3 position, Vector3 facing, float holdSeconds = 2f)
        {
            facing.y = 0; if (facing.sqrMagnitude < 1e-4f) facing = Vector3.forward;
            var rot = Quaternion.LookRotation(facing.normalized);
            float shutAt = OpenTime + Mathf.Max(0f, holdSeconds);
            var go = FxPool.Play("demon_portal", position, rot, 1f, shutAt + 0.1f);
            GMFxPortalRunner.I.Add(go, position, rot, Time.time + shutAt);
            return shutAt + CloseTime;
        }
    }

    /// Swaps the held portal for its 0.5 s close at the right moment (one shared runner, no coroutines per portal).
    public class GMFxPortalRunner : MonoBehaviour
    {
        static GMFxPortalRunner i;
        public static GMFxPortalRunner I { get { if (!i) { var g = new GameObject("[GMFxPortal]"); DontDestroyOnLoad(g); i = g.AddComponent<GMFxPortalRunner>(); } return i; } }

        readonly System.Collections.Generic.List<(GameObject go, Vector3 p, Quaternion r, float at)> open = new();

        public void Add(GameObject go, Vector3 p, Quaternion r, float at) => open.Add((go, p, r, at));

        void Update()
        {
            for (int k = open.Count - 1; k >= 0; k--)
            {
                var (go, p, r, at) = open[k];
                if (Time.time < at) continue;
                open.RemoveAt(k);
                if (go) FxPool.Stop(go, 0f);
                FxPool.Play("demon_portal_close", p, r, 1f, GMFxPortal.CloseTime + 1.2f);
            }
        }
    }
}
