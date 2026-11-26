using System.Collections.Generic;
using Gravemarch.Core;
using UnityEngine;

namespace Gravemarch.FX
{
    /// Round 30b (owner: "the sword slashes vfx from the boss are too high in 3rd person . are not aligned"): a boss's swing
    /// drawn along his real blade. Follow(sword) samples the blade's hilt and tip every frame; Slash(sword) at the hit frame
    /// draws a ribbon over the path the blade took from Before seconds before to After seconds after, so it can only lie on
    /// the sword's path. Same ribbon as the hero's greatsword trail (the Swing shader), coloured per call.
    public static class GMFxBossBlade
    {
        public const float Before = 0.4f, After = 0.15f, FadeTime = 0.35f;

        struct Sample { public float t; public Vector3 hilt, tip; }
        class Track { public Transform sword; public Vector3 hiltL, tipL; public float length; public Sample[] s = new Sample[64]; public int n, i; }
        static readonly Dictionary<Transform, Track> tracks = new();

        /// Starts sampling a sword (call once when it is fitted; SwordFlame does this for the Regent). hand: the hand bone, so
        /// the hilt is the blade end nearer it.
        public static void Follow(Transform sword, Transform hand = null)
        {
            if (!sword || tracks.ContainsKey(sword)) return;
            if (!Measure(sword, hand, out var hilt, out var tip)) return;
            tracks[sword] = new Track { sword = sword, hiltL = hilt, tipL = tip, length = Vector3.Distance(sword.TransformPoint(hilt), sword.TransformPoint(tip)) };
            Driver.Ensure();
        }

        public static bool Following(Transform sword) => sword && tracks.ContainsKey(sword);

        /// The blade now: its mid-point (from the guard to the tip), its direction (hilt to tip) and its world length.
        public static bool Blade(Transform sword, out Vector3 mid, out Vector3 dir, out float length)
        {
            mid = dir = default; length = 0f;
            if (!sword || !tracks.TryGetValue(sword, out var tr)) return false;
            Vector3 h = sword.TransformPoint(tr.hiltL), t = sword.TransformPoint(tr.tipL), g = Vector3.Lerp(h, t, 0.24f);
            mid = (g + t) * 0.5f; dir = (t - h).normalized; length = Vector3.Distance(g, t);
            return true;
        }

        /// The blade end points in the sword's local space: the longest axis of its meshes; the hilt is the end nearer the hand
        /// (or nearer the sword's pivot without one).
        public static bool Measure(Transform sword, Transform hand, out Vector3 hiltL, out Vector3 tipL)
        {
            hiltL = tipL = default;
            var b = new Bounds(); bool any = false;
            foreach (var mf in sword.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh && !mf.GetComponentInParent<GMFxRegentBlade>()) Grow(ref b, ref any, mf.sharedMesh.bounds, mf.transform, sword);
            foreach (var sm in sword.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (sm.sharedMesh) Grow(ref b, ref any, sm.sharedMesh.bounds, sm.transform, sword);
            if (!any) return false;
            var s = b.size; int ax = s.x >= s.y && s.x >= s.z ? 0 : s.y >= s.z ? 1 : 2;
            Vector3 axis = ax == 0 ? Vector3.right : ax == 1 ? Vector3.up : Vector3.forward;
            Vector3 a = b.center - axis * s[ax] * 0.5f, c = b.center + axis * s[ax] * 0.5f;
            Vector3 hr = hand ? sword.InverseTransformPoint(hand.position) : Vector3.zero;
            bool aNear = (a - hr).sqrMagnitude < (c - hr).sqrMagnitude;
            hiltL = aNear ? a : c; tipL = aNear ? c : a;
            return true;
        }

        static void Grow(ref Bounds b, ref bool any, Bounds mb, Transform from, Transform to)
        {
            for (int k = 0; k < 8; k++)
            {
                var c = mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) != 0 ? 1 : -1, (k & 2) != 0 ? 1 : -1, (k & 4) != 0 ? 1 : -1));
                var p = to.InverseTransformPoint(from.TransformPoint(c));
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
            }
        }

        // ------------------------------------------------------------------ the ribbon

        class Trail { public Track tr; public GameObject go; public Mesh mesh; public MeshRenderer mr; public float tHit, tEnd; }
        static readonly List<Trail> trails = new();
        static readonly Stack<Trail> spare = new();
        static Material mat; static MaterialPropertyBlock mpb;

        /// At the hit frame: the swing along the blade's real path. Colours are sRGB (edge dark, mid body, core rim). Returns
        /// false when the sword is not followed or has no path yet (the caller then plays its fixed arc).
        public static bool Slash(Transform sword, Color edge, Color mid, Color core, float alpha = 0.95f)
        {
            if (!sword || !tracks.TryGetValue(sword, out var tr) || tr.n < 3) return false;
            if (!mat) { var lib = Library.Fx("swing_greatsword"); var r = lib ? lib.GetComponentInChildren<ParticleSystemRenderer>(true) : null; mat = r ? r.sharedMaterial : null; }
            if (!mat) return false;
            var t = spare.Count > 0 ? spare.Pop() : null;
            if (t == null)
            {
                t = new Trail { go = new GameObject("boss_blade_trail"), mesh = new Mesh { name = "BossBladeTrail" } };
                t.mesh.MarkDynamic();
                t.go.AddComponent<MeshFilter>().sharedMesh = t.mesh;
                t.mr = t.go.AddComponent<MeshRenderer>(); t.mr.sharedMaterial = mat;
                t.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; t.mr.receiveShadows = false;
                Object.DontDestroyOnLoad(t.go);
            }
            t.go.SetActive(true); t.tr = tr; t.tHit = Time.time; t.tEnd = Time.time + After + FadeTime;
            mpb ??= new MaterialPropertyBlock(); mpb.Clear();
            mpb.SetColor("_ColorEdge", edge.linear); mpb.SetColor("_ColorMid", mid.linear); mpb.SetColor("_ColorCore", core.linear); mpb.SetFloat("_Alpha", alpha);
            mpb.SetFloat("_ArcDeg", 360f); mpb.SetFloat("_Dir", 1f);
            t.mr.SetPropertyBlock(mpb);
            trails.Add(t); Rebuild(t);
            return true;
        }

        static readonly List<Vector3> vs = new(); static readonly List<Vector2> uvs = new(); static readonly List<Color> cs = new(); static readonly List<int> ids = new();
        static readonly List<Sample> list = new(), sm = new();

        static void Rebuild(Trail t)
        {
            var tr = t.tr; float now = Time.time, from = t.tHit - Before, to = Mathf.Min(now, t.tHit + After);
            list.Clear();
            for (int k = tr.n; k >= 1; k--) { var s = tr.s[(tr.i - k + tr.s.Length) % tr.s.Length]; if (s.t >= from && s.t <= to + 1e-4f) list.Add(s); }
            vs.Clear(); uvs.Clear(); cs.Clear(); ids.Clear();
            if (list.Count < 2) { t.mesh.Clear(); return; }
            sm.Clear();
            for (int k = 0; k < list.Count - 1; k++)
            {
                Sample a = list[Mathf.Max(0, k - 1)], b = list[k], c2 = list[k + 1], d = list[Mathf.Min(list.Count - 1, k + 2)];
                for (int j = 0; j < 3; j++)
                {
                    float x = j / 3f;
                    sm.Add(new Sample { t = Mathf.Lerp(b.t, c2.t, x), hilt = CR(a.hilt, b.hilt, c2.hilt, d.hilt, x), tip = CR(a.tip, b.tip, c2.tip, d.tip, x) });
                }
            }
            sm.Add(list[list.Count - 1]);
            float span = Mathf.Max(1e-3f, sm[sm.Count - 1].t - sm[0].t);
            float fade = Mathf.Clamp01((now - (t.tHit + After)) / FadeTime);
            Color c = new(1f, 1f, Mathf.Clamp01(fade * 0.9f), Mathf.Clamp01(1f - fade * 0.6f));
            for (int k = 0; k < sm.Count; k++)
            {
                var s = sm[k]; float u = (s.t - sm[0].t) / span;
                vs.Add(Vector3.Lerp(s.hilt, s.tip, 0.3f)); vs.Add(s.tip);
                uvs.Add(new Vector2(u, 0.3f)); uvs.Add(new Vector2(u, 1f));
                cs.Add(c); cs.Add(c);
                if (k > 0) { int b = (k - 1) * 2; ids.AddRange(new[] { b, b + 1, b + 3, b, b + 3, b + 2 }); }
            }
            t.mesh.Clear(); t.mesh.SetVertices(vs); t.mesh.SetUVs(0, uvs); t.mesh.SetColors(cs); t.mesh.SetTriangles(ids, 0); t.mesh.RecalculateBounds();
        }

        static Vector3 CR(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
            => 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t);

        internal static void Tick()
        {
            List<Transform> gone = null;
            foreach (var kv in tracks)
            {
                var tr = kv.Value; if (!tr.sword) { (gone ??= new()).Add(kv.Key); continue; }
                var m = tr.sword.localToWorldMatrix;
                tr.s[tr.i] = new Sample { t = Time.time, hilt = m.MultiplyPoint3x4(tr.hiltL), tip = m.MultiplyPoint3x4(tr.tipL) };
                tr.i = (tr.i + 1) % tr.s.Length; tr.n = Mathf.Min(tr.n + 1, tr.s.Length);
            }
            if (gone != null) foreach (var g in gone) tracks.Remove(g);
            for (int i = trails.Count - 1; i >= 0; i--)
            {
                var t = trails[i];
                if (Time.time >= t.tEnd || !t.tr.sword) { t.go.SetActive(false); trails.RemoveAt(i); spare.Push(t); continue; }
                Rebuild(t);
            }
        }

        class Driver : MonoBehaviour
        {
            static Driver d;
            public static void Ensure() { if (d) return; var g = new GameObject("[GMFxBossBlade]"); DontDestroyOnLoad(g); d = g.AddComponent<Driver>(); }
            void LateUpdate() => Tick();
        }
    }
}
