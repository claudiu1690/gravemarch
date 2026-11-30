#if GM_SANDBOX
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    // Per-instance geometry and material ownership for the pooled Knight effects.
    internal sealed class KnightFxMotion : MonoBehaviour
    {
        static readonly int Alpha = Shader.PropertyToID("_Alpha");
        readonly List<Material> materials = new();
        readonly MaterialPropertyBlock properties = new();
        Mesh mesh;
        TrailRenderer leap;
        Transform hips;
        Hero hero;
        float reach, landedAt, spinStarted;
        Quaternion spinRotation;

        internal Mesh Mesh
        {
            get
            {
                if (!mesh)
                {
                    mesh = new Mesh { name = "Knight effect strip" };
                    mesh.MarkDynamic();
                }
                return mesh;
            }
        }

        internal void Own(Material material) => materials.Add(material);

        internal void FollowLeap(Hero knight, TrailRenderer trail)
        {
            hero = knight;
            leap = trail;
            hips = hero.body && hero.body.animator && hero.body.animator.isHuman ?
                hero.body.animator.GetBoneTransform(HumanBodyBones.Hips) : null;
            landedAt = -1f;
            leap.Clear();
            leap.GetPropertyBlock(properties);
            properties.SetFloat(Alpha, 1f);
            leap.SetPropertyBlock(properties);
            AddLeapPoint();
        }

        void AddLeapPoint()
        {
            Vector3 at = hero.transform.position;
            at.y = hips ? hips.position.y : at.y + .85f;
            if (leap.positionCount == 0 || (at - leap.GetPosition(leap.positionCount - 1)).sqrMagnitude > .0004f)
                leap.AddPosition(at);
        }

        internal void EndLeap()
        {
            if (landedAt >= 0f) return;
            if (hero) AddLeapPoint();
            landedAt = Time.time;
            FxPool.Stop(gameObject, .16f);
        }

        internal void Spin(Hero knight, float radius)
        {
            hero = knight;
            reach = radius;
            spinRotation = transform.rotation;
            spinStarted = Time.time;
            FillStrip(Mesh, reach, 360f, .55f, 1f, sweep: .035f);
        }

        void LateUpdate()
        {
            if (leap)
            {
                if (landedAt < 0f)
                {
                    if (hero && hero.KnightLeapAirborne) AddLeapPoint();
                    else EndLeap();
                }
                float alpha = landedAt < 0f ? 1f : 1f - Mathf.Clamp01((Time.time - landedAt) / .16f);
                leap.GetPropertyBlock(properties);
                properties.SetFloat(Alpha, alpha);
                leap.SetPropertyBlock(properties);
            }
            else if (hero)
            {
                float phase = hero.AnimTestSpinTime;
                float progress = phase < 0f ? Mathf.Clamp01((Time.time - spinStarted) / .35f) : Mathf.Clamp01(phase / .35f);
                float sweep = Mathf.SmoothStep(0f, 1f, progress);
                transform.SetPositionAndRotation(hero.transform.position + Vector3.up * .85f, spinRotation);
                FillStrip(Mesh, reach, 360f, .55f, 1f, sweep: Mathf.Max(.035f, sweep));
            }
        }

        void OnDisable()
        {
            if (leap) leap.Clear();
            leap = null;
            hero = null;
            hips = null;
        }

        void OnDestroy()
        {
            if (mesh) Destroy(mesh);
            foreach (var material in materials)
                if (material) Destroy(material);
        }

        // The outer vertices follow the rules' live reach. Texture coordinates
        // follow the strip, with a polar lookup into Swipe_01's first atlas tile.
        internal static void FillStrip(Mesh target, float radius, float angle, float width, float direction,
            bool overhead = false, bool swipeAtlas = false, float sweep = 1f)
        {
            int steps = Mathf.Max(3, Mathf.CeilToInt(angle * sweep / 5f));
            var vertices = new Vector3[(steps + 1) * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[steps * 6];
            float inner = Mathf.Max(.02f, radius - width);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float rad = (t * sweep - .5f) * angle * Mathf.Deg2Rad * direction;
                Vector3 outward = new(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
                int index = i * 2;
                if (overhead)
                {
                    float turn = Mathf.Lerp(88f, 0f, t) * Mathf.Deg2Rad;
                    outward = new Vector3(0f, Mathf.Sin(turn), Mathf.Cos(turn));
                    vertices[index] = new Vector3(0f, outward.y * (2f - width), outward.z * inner);
                    vertices[index + 1] = new Vector3(0f, outward.y * 2f, outward.z * radius);
                }
                else
                {
                    vertices[index] = outward * inner;
                    vertices[index + 1] = outward * radius;
                }
                if (swipeAtlas)
                {
                    float spin = Mathf.Lerp(-76f, 76f, t) * Mathf.Deg2Rad;
                    var arc = new Vector2(Mathf.Sin(spin), Mathf.Cos(spin));
                    var centre = new Vector2(.25f, .80f);
                    uv[index] = centre + arc * .111f;
                    uv[index + 1] = centre + arc * .223f;
                }
                else
                {
                    uv[index] = new Vector2(t, 0f);
                    uv[index + 1] = new Vector2(t, 1f);
                }
                if (i == steps) continue;
                int next = i * 6;
                triangles[next] = index;
                triangles[next + 1] = index + 1;
                triangles[next + 2] = index + 3;
                triangles[next + 3] = index;
                triangles[next + 4] = index + 3;
                triangles[next + 5] = index + 2;
            }
            target.Clear();
            target.vertices = vertices;
            target.uv = uv;
            target.triangles = triangles;
        }
    }
}
#endif
