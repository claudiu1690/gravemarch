using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    /// The ward that closes a march road during an ambush (owner 2026-11-17: make it a clear barrier in Synty poly
    /// style). A faceted, translucent violet curtain built as a low-poly mesh (flat-shaded facets, uneven top edge),
    /// rune glyphs hanging in it that pulse, and a burst when it opens. Additive and alpha-blended particle shaders
    /// (the same legacy shaders Synty's own FX use, so they render in our URP).
    public class WardCurtain : MonoBehaviour
    {
        const int Cols = 16, Rows = 3;
        Mesh mesh; Color[] baseCols; Color[] cols; Vector3[] verts; float[] groundAt;
        readonly List<(Transform t, MeshRenderer r, float phase)> glyphs = new();
        MaterialPropertyBlock mpb;
        float born, closingAt = -1f;
        float width, height;
        static readonly Color Violet = new(0.62f, 0.28f, 1f, 1f);

        /// width across the road, height of the curtain; the object's forward is the road's direction.
        public static WardCurtain Create(Vector3 pos, Quaternion rot, float width, float height)
        {
            var go = new GameObject("WardCurtain");
            go.transform.SetPositionAndRotation(pos, rot);
            var w = go.AddComponent<WardCurtain>();
            w.width = width; w.height = height;
            w.Build();
            return w;
        }

        static float VisibleGround(Vector3 p, float fallback)
        {
            float best = float.NegativeInfinity;
            foreach (var h in Physics.RaycastAll(new Vector3(p.x, p.y + 14f, p.z), Vector3.down, 30f, Horde.GroundMask, QueryTriggerInteraction.Ignore))
            {
                var c = h.collider;
                if (c.name.StartsWith("B_")) continue;   // the scenes' invisible rails, caps, gap walls and the solid-prop capsules
                if (c.GetComponentInParent<Enemy>() || c.GetComponentInParent<Hero>()) continue;
                if (h.point.y > best) best = h.point.y;
            }
            return float.IsNegativeInfinity(best) ? fallback : best;
        }

        void Build()
        {
            var lib = Library.I;
            born = Time.time;
            mpb = new MaterialPropertyBlock();
            // faceted curtain: every triangle has its own vertices (flat, low-poly look) and its own shade
            var rnd = new System.Random(7);
            var grid = new Vector3[(Cols + 1) * (Rows + 1)];
            // round 25: each column stands on the ground under it (a wide curtain meets slopes at the road's sides)
            var colOff = new float[Cols + 1];
            for (int x = 0; x <= Cols; x++)
            {
                Vector3 wp = transform.TransformPoint(new Vector3((x / (float)Cols - 0.5f) * width, 0f, 0f));
                // the ground the eye sees: the first try stood on the tops of the scenes' invisible side colliders (B_Rail, B_Cap,
                // the gap walls) and lifted the ends out of sight; a second try capped the rise and buried the end inside a
                // raised bank (Cinderwick wall 3). Now the highest hit that is not one of those invisible boxes.
                colOff[x] = Mathf.Clamp(VisibleGround(wp, transform.position.y) - transform.position.y, -4f, 8f);
            }
            groundAt = colOff;
            for (int y = 0; y <= Rows; y++)
                for (int x = 0; x <= Cols; x++)
                {
                    float fx = x / (float)Cols - 0.5f, fy = y / (float)Rows;
                    float top = y == Rows ? (float)rnd.NextDouble() * 0.9f - 0.3f : 0f;
                    grid[y * (Cols + 1) + x] = new Vector3(fx * width, fy * height + top + colOff[x], ((float)rnd.NextDouble() - 0.5f) * 0.5f);
                }
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Cols; x++)
                {
                    int a = y * (Cols + 1) + x, b = a + 1, d = a + Cols + 1, e = d + 1;
                    foreach (var tri in new[] { new[] { a, d, b }, new[] { b, d, e } })
                    {
                        float shade = 0.55f + (float)rnd.NextDouble() * 0.45f;
                        foreach (int i in tri)
                        {
                            float fy = grid[i].y / height;
                            v.Add(grid[i]);
                            // bright at the foot, fading to nothing at the top
                            c.Add(new Color(shade, shade, shade, Mathf.Clamp01(1.1f - fy) * 0.85f));
                            t.Add(v.Count - 1);
                        }
                    }
                }
            mesh = new Mesh { name = "ward_curtain" };
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
            verts = v.ToArray(); baseCols = c.ToArray(); cols = c.ToArray();
            var cur = new GameObject("Curtain");
            cur.transform.SetParent(transform, false);
            cur.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = cur.AddComponent<MeshRenderer>();
            mr.sharedMaterial = lib ? lib.wardCurtain : null;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            // a glow strip along the ground line
            var foot = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(foot.GetComponent<Collider>());
            foot.name = "Foot"; foot.transform.SetParent(transform, false);
            foot.transform.localPosition = new Vector3(0, 0.05f, 0); foot.transform.localRotation = Quaternion.Euler(90, 0, 0);
            foot.transform.localScale = new Vector3(width, 1.6f, 1);
            var fr = foot.GetComponent<MeshRenderer>(); fr.sharedMaterial = lib ? lib.wardCurtain : null; fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // rune marks carved low along the curtain's foot (round 24: plain strokes, never at head height over the crowd)
            if (lib && lib.wardGlyph && lib.wardGlyphs.Count > 0)
                for (int i = 0; i < 9; i++)
                {
                    var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Destroy(g.GetComponent<Collider>());
                    g.name = "Glyph"; g.transform.SetParent(transform, false);
                    float x = (i / 8f - 0.5f) * width * 0.86f;
                    g.transform.localPosition = new Vector3(x, 0.42f + groundAt[Mathf.Clamp(Mathf.RoundToInt((x / width + 0.5f) * Cols), 0, Cols)], 0.05f);
                    g.transform.localScale = Vector3.one * 0.6f;
                    var r = g.GetComponent<MeshRenderer>();
                    r.sharedMaterial = lib.wardGlyph; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mpb.SetTexture("_MainTex", lib.wardGlyphs[i % lib.wardGlyphs.Count]);
                    r.SetPropertyBlock(mpb);
                    glyphs.Add((g.transform, r, i * 0.9f));
                }
            foreach (var tr in GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 2;   // never in ground checks or the camera's collision
        }

        void Update()
        {
            float now = Time.time;
            float grow = Mathf.Clamp01((now - born) / 0.45f);
            float close = closingAt < 0 ? 0f : Mathf.Clamp01((now - closingAt) / 0.45f);
            float k = grow * (1f - close);
            transform.localScale = new Vector3(1f, Mathf.Max(0.001f, Mathf.SmoothStep(0, 1, k)), 1f);
            // a slow shimmer running across the facets
            for (int i = 0; i < cols.Length; i++)
            {
                float wave = 0.75f + 0.25f * Mathf.Sin(now * 2.2f + verts[i].x * 0.35f + verts[i].y * 0.8f);
                var b = baseCols[i];
                cols[i] = new Color(b.r * wave, b.g * wave, b.b * wave, b.a * (1f - close));
            }
            mesh.SetColors(cols);
            foreach (var (t, r, phase) in glyphs)
            {
                float p = 0.45f + 0.2f * Mathf.Sin(now * 2f + phase);
                t.localPosition = new Vector3(t.localPosition.x, t.localPosition.y + Mathf.Sin(now * 1.3f + phase) * 0.002f, t.localPosition.z);
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_TintColor", new Color(Violet.r, Violet.g, Violet.b, p * (1f - close)));
                r.SetPropertyBlock(mpb);
            }
            if (closingAt >= 0 && close >= 1f) Destroy(gameObject);
        }

        /// The ward breaks: a burst along its length, then it folds into the ground.
        public void Open()
        {
            if (closingAt >= 0) return;
            closingAt = Time.time;
            for (int i = -2; i <= 2; i++)
                FxPool.Play("burst", transform.position + transform.right * (i * width / 5f) + Vector3.up * 1.2f, Quaternion.identity, 1.1f, 1.5f, Violet);
            CameraRig.Shake(1, transform.position, 30f);
        }
    }
}
