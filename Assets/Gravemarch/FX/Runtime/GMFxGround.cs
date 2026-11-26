using System.Collections.Generic;
using Gravemarch.Core;
using UnityEngine;

namespace Gravemarch.FX
{
    /// Round 31 (spec r31_rounds_spec.md section 6): the lit ground of a Hold, in pale gold (never red, never magenta, not grave green).
    ///   var g = GMFxGround.Light(centre, radius, main);   // a gold ring on the ground (radius 6 m; 9 m for captain, Warden, Reliquary)
    ///                                                      // and, when main, a soft 12 m column of light at the centre
    ///   GMFxGround.SetMain(g, true / false);               // the oldest unfinished ground is the main one: adds / sinks the column
    ///   GMFxGround.Done(g);                                // ground_done: the column sinks (0.6 s), a gold flash, the ring fades
    ///   GMFxGround.Fade(g);                                // goes dark quietly (5:45, or a failed shrine): ring and column fade
    ///   var gate = GMFxGround.GateLit(centre, facing, width, main);   // gate_lit: the same gold on both gateposts (+ the column)
    ///   GMFxGround.GateOpen(centre, facing, width);        // gate_open: dust along the gate line, 2 s (fire and forget)
    /// centre: a ground point. facing (gates): the way the gate faces, into the field. width: gatepost to gatepost, metres.
    /// Handles are plain objects; a null or finished handle is ignored. Pooled like every other effect; no lights; at most
    /// 20 particles alive per ground. A held effect that the pool recycles under load is put back by the runner.
    public static class GMFxGround
    {
        public const float DoneTime = 0.6f, FadeTime = 0.8f, GateOpenTime = 2f, ColumnHeight = 12f;
        public const string RingKey = "ground_lit", ColumnKey = "ground_lit_column", DoneKey = "ground_done", RingOutKey = "ground_ring_out",
            ColumnOutKey = "ground_column_out", GatePostKey = "gate_lit", GatePostOutKey = "gate_lit_out", GateOpenKey = "gate_open";
        const float RingAuthored = 6f, Held = 900f;

        public class Ground
        {
            public Vector3 centre; public float radius; public bool main, alive = true, gate;
            internal GameObject ring, column; internal readonly List<(GameObject go, Vector3 p, Quaternion r)> posts = new();
            public bool Main => main;
        }

        /// Lights a ground: the ring (radius in metres) and, if main, the column. Returns the handle for SetMain / Done / Fade.
        public static Ground Light(Vector3 centre, float radius = 6f, bool main = true)
        {
            var g = new Ground { centre = centre, radius = Mathf.Max(1f, radius) };
            g.ring = PlayRing(g);
            if (main) SetMain(g, true);
            GMFxGroundRunner.I.Add(g);
            return g;
        }

        /// Main grounds carry the column; others the ring only.
        public static void SetMain(Ground g, bool main)
        {
            if (g == null || !g.alive || g.main == main) return;
            g.main = main;
            if (main) g.column = FxPool.Play(ColumnKey, ColumnAt(g), Quaternion.identity, 1f, Held);
            else { Kill(ref g.column); FxPool.Play(ColumnOutKey, ColumnAt(g), Quaternion.identity, 1f, DoneTime + 0.5f); }
        }

        /// The ground is finished: the column sinks into the ground in 0.6 s with a gold flash, the ring fades.
        public static void Done(Ground g)
        {
            if (g == null || !g.alive) return;
            Out(g, true);
        }

        /// The ground goes dark without being finished (the 5:45 cut-off, a failed shrine): ring and column fade, no flash.
        public static void Fade(Ground g)
        {
            if (g == null || !g.alive) return;
            Out(g, false);
        }

        /// The gate as the main lit ground: pale gold on both gateposts and (if main) the column just inside the gate.
        public static Ground GateLit(Vector3 centre, Vector3 facing, float width = 4f, bool main = true)
        {
            facing.y = 0; if (facing.sqrMagnitude < 1e-4f) facing = Vector3.forward; facing.Normalize();
            var side = Vector3.Cross(Vector3.up, facing) * (Mathf.Max(1f, width) * 0.5f);
            var g = new Ground { centre = centre + facing * 2f, radius = 0f, gate = true };
            var r = Quaternion.LookRotation(facing);
            foreach (var p in new[] { centre - side, centre + side }) g.posts.Add((FxPool.Play(GatePostKey, p, r, 1f, Held), p, r));
            if (main) SetMain(g, true);
            GMFxGroundRunner.I.Add(g);
            return g;
        }

        /// The gate opens: dust along the gate line and off both posts for 2 s. Fire and forget.
        public static void GateOpen(Vector3 centre, Vector3 facing, float width = 4f)
        {
            facing.y = 0; if (facing.sqrMagnitude < 1e-4f) facing = Vector3.forward;
            var go = FxPool.Play(GateOpenKey, centre, Quaternion.LookRotation(facing.normalized), 1f, GateOpenTime + 1.5f);
            if (go) go.transform.localScale = Vector3.one * Mathf.Clamp(width / 4f, 0.6f, 2f);
        }

        // ------------------------------------------------------------------ inside

        static Vector3 ColumnAt(Ground g) => g.centre;

        internal static GameObject PlayRing(Ground g)
        {
            var go = FxPool.Play(RingKey, g.centre, Quaternion.identity, 1f, Held);
            if (go) go.transform.localScale = Vector3.one * (g.radius / RingAuthored);   // FxPool plays Sigil prefabs at scale 1
            return go;
        }

        static void Kill(ref GameObject go) { if (go) FxPool.Stop(go, 0f); go = null; }

        static void Out(Ground g, bool done)
        {
            g.alive = false;
            if (g.ring)
            {
                Kill(ref g.ring);
                var o = FxPool.Play(RingOutKey, g.centre, Quaternion.identity, 1f, FadeTime + 0.4f);
                if (o) o.transform.localScale = Vector3.one * (g.radius / RingAuthored);
            }
            foreach (var (go, p, _) in g.posts) if (go) { FxPool.Stop(go, 0f); FxPool.Play(GatePostOutKey, p, go.transform.rotation, 1f, FadeTime + 0.5f); }
            g.posts.Clear();
            bool col = g.column; Kill(ref g.column); g.main = false;
            if (done) FxPool.Play(DoneKey, ColumnAt(g), Quaternion.identity, 1f, DoneTime + 1.4f);
            else if (col) FxPool.Play(ColumnOutKey, ColumnAt(g), Quaternion.identity, 1f, DoneTime + 0.5f);
            GMFxGroundRunner.I.Remove(g);
        }
    }

    /// Puts a held ring or column back if FxPool's live budget recycled it (the oldest effect goes first when the pool is full).
    public class GMFxGroundRunner : MonoBehaviour
    {
        static GMFxGroundRunner i;
        public static GMFxGroundRunner I { get { if (!i) { var g = new GameObject("[GMFxGround]"); DontDestroyOnLoad(g); i = g.AddComponent<GMFxGroundRunner>(); } return i; } }
        readonly List<GMFxGround.Ground> lit = new();
        float next;

        /// recycled (inactive), destroyed, or re-used by the pool for another ground somewhere else
        static bool Lost(GameObject go, Vector3 at) => !go || !go.activeSelf || (go.transform.position - at).sqrMagnitude > 0.01f;

        public void Add(GMFxGround.Ground g) => lit.Add(g);
        public void Remove(GMFxGround.Ground g) => lit.Remove(g);

        void Update()
        {
            if (Time.time < next) return; next = Time.time + 0.5f;
            if (!Battle.I) { lit.Clear(); return; }   // the battle is over (the pool is cleared on the scene change): nothing to put back
            for (int k = lit.Count - 1; k >= 0; k--)
            {
                var g = lit[k];
                if (g == null || !g.alive) { lit.RemoveAt(k); continue; }
                if (!g.gate && Lost(g.ring, g.centre)) g.ring = GMFxGround.PlayRing(g);
                if (g.main && Lost(g.column, g.centre)) g.column = FxPool.Play(GMFxGround.ColumnKey, g.centre, Quaternion.identity, 1f, 900f);
                for (int j = 0; j < g.posts.Count; j++)
                {
                    var (go, p, r) = g.posts[j];
                    if (Lost(go, p)) g.posts[j] = (FxPool.Play(GMFxGround.GatePostKey, p, r, 1f, 900f), p, r);
                }
            }
        }

    }
}
