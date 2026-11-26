using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Round 18 (owner: "the mobs hit an invisible wall", "they go through hills"): the ground the hero can walk, as a 1 m
    /// grid built once per battle from the same colliders that stop the hero (layer 0: ground, Blockers, walls, rails),
    /// plus a flow field from the hero over it (Dial's algorithm, 8 neighbours, no corner cutting) that the horde follows
    /// when it cannot see him. Built by flood fill from the hero's start, so a cell counts only if the hero could reach it.
    public class NavGrid
    {
        public static NavGrid I;
        public const float Cell = 1f;
        const float Radius = 0.4f;             // the hero's CharacterController radius
        const float StepUp = 1.1f, StepDown = 1.6f;
        const int Unseen = 0, Walk = 1, Block = 2;

        public readonly int w, h;
        public readonly Vector3 origin;        // world position of cell (0,0)'s corner
        readonly byte[] state;
        readonly float[] y;
        readonly int[] dist;                   // flow field: cost to the hero x10 (orthogonal 10, diagonal 14); int.MaxValue = unreached
        readonly List<int>[] buckets;
        public int Walkable { get; private set; }
        public int Sealed { get; private set; }   // round 18: wall posts placed where a march scene's rails leak
        public float BuildMs { get; private set; }
        public float LastFlowMs { get; private set; }
        int heroCell = -1; float nextFlow;
        public const int MaxCost = 1200;       // 120 m of path: cells further are left unreached

        NavGrid(Bounds b)
        {
            origin = new Vector3(Mathf.Floor(b.min.x), 0, Mathf.Floor(b.min.z));
            w = Mathf.Clamp(Mathf.CeilToInt(b.size.x / Cell) + 1, 8, 400); h = Mathf.Clamp(Mathf.CeilToInt(b.size.z / Cell) + 1, 8, 400);
            state = new byte[w * h]; y = new float[w * h]; dist = new int[w * h];
            buckets = new List<int>[15]; for (int i = 0; i < buckets.Length; i++) buckets[i] = new List<int>(256);
        }

        /// The battle area: every collider on the ground layer except the huge ground slabs (bounded by walls and rails),
        /// plus the hero's start; capped to 400 x 400 m.
        public static NavGrid Build(Vector3 start, float fallbackRadius)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var b = new Bounds(start, Vector3.one * 2f); int n = 0;
            foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (!c.enabled || c.isTrigger || ((1 << c.gameObject.layer) & Horde.GroundMask) == 0) continue;
                var cb = c.bounds; if (cb.size.x > 150f || cb.size.z > 150f) continue;
                if ((cb.center - start).sqrMagnitude > 300f * 300f) continue;
                b.Encapsulate(cb); n++;
            }
            if (n < 4) b = new Bounds(start, new Vector3(fallbackRadius * 2.6f, 2f, fallbackRadius * 2.6f));
            b.Expand(new Vector3(2f, 0, 2f));
            var g = new NavGrid(b);
            g.Flood(start);
            g.Sealed = g.SealCorridor(MarchCorridor());
            g.BuildMs = (float)sw.Elapsed.TotalMilliseconds;
            Debug.Log($"[NavGrid] {g.w} x {g.h} cells from {n} colliders, walkable {g.Walkable} m2, built in {g.BuildMs:0} ms");
            return g;
        }

        /// Round 18 (owner: "they go through hills and stuff"): solid-looking props on the field with no collider (rocks,
        /// cliff pieces, basalt, dead trees, stumps, statues, pillars; LOD0 or single meshes, 1.2 m+ tall, under 9 m across)
        /// get a capsule, so the hero and the horde both go round them. Returns how many.
        public static int Solidify()
        {
            string[] solid = { "Rock", "Cliff", "Basalt", "Boulder", "Tree", "Stump", "Statue", "Pillar", "Column", "Obelisk", "Monolith", "Stone_Large" };
            string[] skip = { "_LOD1", "_LOD2", "_LOD3", "Grass", "Reed", "Bush", "Fern", "Branch", "Leaves", "Card", "Toetoe", "Flower", "Pebble", "Small" };
            int n = 0; var holder = new GameObject("GM_SolidProps").transform;
            foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!mr.enabled || mr.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly || mr.gameObject.layer != 0) continue;
                string nm = mr.name; bool hit = false;
                foreach (var k in solid) if (nm.IndexOf(k, System.StringComparison.OrdinalIgnoreCase) >= 0) { hit = true; break; }
                if (!hit) continue;
                foreach (var k in skip) if (nm.IndexOf(k, System.StringComparison.OrdinalIgnoreCase) >= 0) { hit = false; break; }
                if (!hit || mr.GetComponentInParent<Enemy>() || mr.GetComponentInParent<Hero>()) continue;
                var b = mr.bounds; if (b.size.y < 1.2f || b.size.x > 9f || b.size.z > 9f || Mathf.Max(b.size.x, b.size.z) < 0.5f) continue;
                var probe = new Vector3(b.center.x, b.min.y + 1f, b.center.z);
                if (Physics.CheckSphere(probe, Mathf.Min(b.extents.x, b.extents.z) * 0.5f, Horde.GroundMask, QueryTriggerInteraction.Ignore)) continue;   // already blocked
                bool tree = nm.IndexOf("Tree", System.StringComparison.OrdinalIgnoreCase) >= 0 || nm.IndexOf("Stump", System.StringComparison.OrdinalIgnoreCase) >= 0;
                float r = tree ? 0.45f : Mathf.Clamp(Mathf.Min(b.extents.x, b.extents.z) * 0.8f, 0.3f, 3.5f);
                var go = new GameObject("B_Solid_" + nm); go.transform.SetParent(holder, false); go.transform.position = new Vector3(b.center.x, b.min.y, b.center.z);
                var c = go.AddComponent<CapsuleCollider>(); c.radius = r; c.height = Mathf.Max(b.size.y, r * 2f); c.center = new Vector3(0, c.height * 0.5f, 0);
                n++;
            }
            Physics.SyncTransforms();
            Debug.Log($"[NavGrid] solid props: {n} capsules added (rocks, cliffs, trees with no collider)");
            return n;
        }

        /// Round 18: World's march scenes leave a gap where the side rails meet the end caps (the rails end on the road's
        /// slanted heading, the caps run straight), so the hero, and now the horde, could walk out into the valley slopes.
        /// Bridges each cap end to the nearest rail end with a wall box. Returns how many.
        public static int CloseMarchGaps()
        {
            var rails = new List<(Vector3 a, Vector3 b)>(); var caps = new List<(Vector3 a, Vector3 b)>();
            foreach (var bc in Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None))
            {
                var t = bc.transform; Vector3 c = t.TransformPoint(bc.center), f = t.forward * (bc.size.z * t.lossyScale.z * 0.5f);
                c.y = 0; f.y = 0;
                if (t.name.StartsWith("B_Rail")) rails.Add((c - f, c + f));
                else if (t.name.StartsWith("B_Cap_")) caps.Add((c - f, c + f));
            }
            if (rails.Count == 0 || caps.Count == 0) return 0;
            int n = 0; var holder = new GameObject("GM_MarchGapWalls").transform;
            foreach (var cp in caps)
                foreach (var end in new[] { cp.a, cp.b })
                {
                    // a cap end already touching a rail or another cap is closed
                    float best = float.MaxValue; Vector3 to = end;
                    foreach (var r in rails) foreach (var re in new[] { r.a, r.b }) { float d = (re - end).magnitude; if (d < best) { best = d; to = re; } }
                    bool touches = false;
                    foreach (var r in rails) if (SegDist(end, r.a, r.b) < 0.6f) touches = true;
                    foreach (var o in caps) if (o != cp && SegDist(end, o.a, o.b) < 0.6f) touches = true;
                    if (touches || best > 14f) continue;
                    var go = new GameObject("B_GapWall"); go.transform.SetParent(holder, false);
                    var d0 = to - end; go.transform.position = (end + to) * 0.5f + Vector3.up * 3f;
                    go.transform.rotation = Quaternion.LookRotation(d0.normalized, Vector3.up);
                    go.AddComponent<BoxCollider>().size = new Vector3(1.5f, 6f, d0.magnitude + 1.5f);
                    n++;
                }
            Physics.SyncTransforms();
            Debug.Log($"[NavGrid] march gap walls: {n}");
            return n;
        }
        static float SegDist(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return (p - (a + ab * t)).magnitude;
        }

        /// Round 18: a march scene's road as a test: within 18 m of the centre line (World's MarchBuilder path: Catmull-Rom
        /// through the route markers, 8 steps a span) or inside the start / end boxes. Null on a hold scene.
        static System.Func<Vector3, bool> MarchCorridor()
        {
            var bm = Object.FindFirstObjectByType<BattleMarkers>();
            if (!bm || bm.kind != "March" || bm.route == null || bm.route.Length < 2) return null;
            var way = new List<Vector2>(); foreach (var t in bm.route) if (t) way.Add(new Vector2(t.position.x, t.position.z));
            var path = new List<Vector2>();
            for (int i = 0; i + 1 < way.Count; i++)
            {
                Vector2 p0 = way[Mathf.Max(i - 1, 0)], p1 = way[i], p2 = way[i + 1], p3 = way[Mathf.Min(i + 2, way.Count - 1)];
                for (int k = 0; k < 8; k++)
                {
                    float t = k / 8f, t2 = t * t, t3 = t2 * t;
                    path.Add(0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            path.Add(way[way.Count - 1]);
            const float Lat = 18f;
            Vector2 s0 = way[0], e = way[way.Count - 1];
            return p =>
            {
                var q = new Vector2(p.x, p.z);
                if (q.y < s0.y - Lat * 0.62f || q.y > e.y + Lat) return false;   // beyond the end caps
                if (Mathf.Abs(q.x - s0.x) <= Lat && q.y >= s0.y - Lat * 0.62f && q.y <= s0.y + 3f) return true;
                if (Mathf.Abs(q.x - e.x) <= Lat && q.y >= e.y - 4f && q.y <= e.y + Lat) return true;
                for (int i = 0; i + 1 < path.Count; i++)
                {
                    Vector2 a = path[i], ab = path[i + 1] - a; float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                    if ((q - (a + ab * t)).sqrMagnitude <= Lat * Lat) return true;
                }
                return false;
            };
        }

        /// Walkable cells outside the corridor are blocked; where one touches a walkable cell inside (a leak in the rails), a
        /// 1 x 6 x 1 m wall post goes on it so the hero cannot leave either. Returns the posts placed.
        int SealCorridor(System.Func<Vector3, bool> inside)
        {
            if (inside == null) return 0;
            var outside = new List<int>();
            for (int i = 0; i < state.Length; i++) if (state[i] == Walk && !inside(Centre(i))) outside.Add(i);
            if (outside.Count == 0) return 0;
            foreach (var i in outside) state[i] = Block;
            Walkable -= outside.Count;
            int n = 0; Transform holder = null;
            foreach (var i in outside)
            {
                int x = i % w, z = i / w; bool edge = false;
                for (int k = 0; k < 4 && !edge; k++)
                {
                    int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), nz = z + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (nx >= 0 && nz >= 0 && nx < w && nz < h && state[nz * w + nx] == Walk) edge = true;
                }
                if (!edge) continue;
                if (!holder) holder = new GameObject("GM_MarchSeal").transform;
                var go = new GameObject("B_Seal"); go.transform.SetParent(holder, false);
                var c = Centre(i); go.transform.position = c + Vector3.up * 3f;
                go.AddComponent<BoxCollider>().size = new Vector3(Cell, 6f, Cell);
                n++;
            }
            Physics.SyncTransforms();
            Debug.Log($"[NavGrid] march corridor: {outside.Count} cells outside the rails reached by the flood; {n} wall posts seal the leaks");
            return n;
        }

        public int Index(Vector3 p)
        {
            int x = Mathf.FloorToInt((p.x - origin.x) / Cell), z = Mathf.FloorToInt((p.z - origin.z) / Cell);
            if (x < 0 || z < 0 || x >= w || z >= h) return -1;
            return z * w + x;
        }
        public Vector3 Centre(int i) => new Vector3(origin.x + (i % w + 0.5f) * Cell, y[i], origin.z + (i / w + 0.5f) * Cell);

        // ------------------------------------------------------------------ building

        bool Probe(int i, float fromY)
        {
            var c = Centre(i);
            if (!Physics.Raycast(new Vector3(c.x, fromY + StepUp + 0.3f, c.z), Vector3.down, out var hit, StepUp + StepDown + 0.6f, Horde.GroundMask, QueryTriggerInteraction.Ignore)) return false;
            float gy = hit.point.y;
            if (gy - fromY > StepUp || fromY - gy > StepDown) return false;
            if (Physics.CheckCapsule(new Vector3(c.x, gy + Radius + 0.35f, c.z), new Vector3(c.x, gy + 1.7f, c.z), Radius, Horde.GroundMask, QueryTriggerInteraction.Ignore)) return false;
            y[i] = gy; return true;
        }

        void Flood(Vector3 start)
        {
            int s = Index(start); if (s < 0) return;
            var q = new Queue<int>();
            // the start cell: take the ground under the hero even if a capsule check would fail on the spot
            float sy = Horde.GroundY(start, start.y);
            if (!Probe(s, sy)) y[s] = sy;
            state[s] = Walk; Walkable = 1; q.Enqueue(s);
            while (q.Count > 0)
            {
                int i = q.Dequeue(); int x = i % w, z = i / w;
                for (int k = 0; k < 4; k++)
                {
                    int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), nz = z + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (nx < 0 || nz < 0 || nx >= w || nz >= h) continue;
                    int j = nz * w + nx; if (state[j] != Unseen) continue;
                    if (Probe(j, y[i])) { state[j] = Walk; Walkable++; q.Enqueue(j); } else state[j] = Block;
                }
            }
            for (int i = 0; i < state.Length; i++) if (state[i] == Unseen) state[i] = Block;
        }

        // ------------------------------------------------------------------ queries

        public bool IsWalk(int i) => i >= 0 && state[i] == Walk;
        public bool IsWalk(Vector3 p) => IsWalk(Index(p));
        /// Ground height of the cell under p (or fallback off the grid).
        public float Height(Vector3 p, float fallback) { int i = Index(p); return i >= 0 && state[i] == Walk ? y[i] : fallback; }
        /// Path cost from p to the hero in metres (float.MaxValue if not reached).
        public float PathDist(Vector3 p) { int i = Index(p); return i >= 0 && state[i] == Walk && dist[i] != int.MaxValue ? dist[i] * 0.1f : float.MaxValue; }
        public bool Reached(Vector3 p) => PathDist(p) < float.MaxValue;

        /// Nearest walkable cell centre to p within r metres (spiral); false if none.
        public bool Snap(Vector3 p, float r, out Vector3 q)
        {
            int c = Index(p); if (IsWalk(c)) { q = new Vector3(p.x, y[c], p.z); return true; }
            int cx = Mathf.FloorToInt((p.x - origin.x) / Cell), cz = Mathf.FloorToInt((p.z - origin.z) / Cell);
            int R = Mathf.CeilToInt(r / Cell);
            for (int ring = 1; ring <= R; ring++)
                for (int dz = -ring; dz <= ring; dz++)
                    for (int dx = -ring; dx <= ring; dx++)
                    {
                        if (Mathf.Abs(dx) != ring && Mathf.Abs(dz) != ring) continue;
                        int x = cx + dx, z = cz + dz; if (x < 0 || z < 0 || x >= w || z >= h) continue;
                        int i = z * w + x; if (state[i] == Walk) { q = Centre(i); return true; }
                    }
            q = p; return false;
        }

        /// Straight walk from a to b stays on walkable cells (samples every 0.5 m).
        public bool Clear(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a; d.y = 0; float L = d.magnitude; int n = Mathf.CeilToInt(L / 0.5f);
            for (int s = 1; s < n; s++) if (!IsWalk(Index(a + d * (s / (float)n)))) return false;
            return true;
        }

        // ------------------------------------------------------------------ flow field

        /// Recompute the field when the hero enters a new cell (at most 5 times a second).
        public void TickFlow(Vector3 hero)
        {
            int hc = Index(hero);
            if (!IsWalk(hc)) { if (Snap(hero, 3f, out var s)) hc = Index(s); else return; }
            if (hc == heroCell || Time.time < nextFlow) return;
            heroCell = hc; nextFlow = Time.time + 0.2f;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            System.Array.Fill(dist, int.MaxValue);
            foreach (var bk in buckets) bk.Clear();
            dist[hc] = 0; buckets[0].Add(hc);
            int cur = 0, pending = 1;
            while (pending > 0)
            {
                var list = buckets[cur % buckets.Length];
                if (list.Count == 0) { cur++; continue; }
                int i = list[list.Count - 1]; list.RemoveAt(list.Count - 1); pending--;
                if (dist[i] != cur) continue;
                if (cur > MaxCost) continue;
                int x = i % w, z = i / w;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int nx = x + dx, nz = z + dz; if (nx < 0 || nz < 0 || nx >= w || nz >= h) continue;
                        int j = nz * w + nx; if (state[j] != Walk) continue;
                        if (dx != 0 && dz != 0 && (state[z * w + nx] != Walk || state[nz * w + x] != Walk)) continue;   // no corner cutting
                        int nd = cur + (dx != 0 && dz != 0 ? 14 : 10);
                        if (nd < dist[j]) { dist[j] = nd; buckets[nd % buckets.Length].Add(j); pending++; }
                    }
            }
            LastFlowMs = (float)sw.Elapsed.TotalMilliseconds;
        }

        /// The way to the hero from p: follows the field down three cells and aims at the last one. False when p is off
        /// the field (the caller steers straight).
        public bool Flow(Vector3 p, out Vector3 dir)
        {
            dir = Vector3.zero;
            int i = Index(p); if (!IsWalk(i) || dist[i] == int.MaxValue) return false;
            int at = i;
            for (int step = 0; step < 3; step++)
            {
                int x = at % w, z = at / w, best = at, bd = dist[at];
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int nx = x + dx, nz = z + dz; if (nx < 0 || nz < 0 || nx >= w || nz >= h) continue;
                        int j = nz * w + nx; if (state[j] != Walk || dist[j] >= bd) continue;
                        if (dx != 0 && dz != 0 && (state[z * w + nx] != Walk || state[nz * w + x] != Walk)) continue;
                        best = j; bd = dist[j];
                    }
                if (best == at) break;
                at = best;
            }
            if (at == i) return false;
            Vector3 d = Centre(at) - p; d.y = 0;
            if (d.sqrMagnitude < 1e-4f) return false;
            dir = d.normalized; return true;
        }

        /// A random reached cell whose path distance to the hero is within [minD, maxD] metres (tries a few samples).
        public bool RandomReached(Vector3 hero, float minD, float maxD, out Vector3 p)
        {
            for (int t = 0; t < 40; t++)
            {
                float a = Random.value * Mathf.PI * 2f, r = Random.Range(minD, maxD);
                var q = hero + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r;
                float pd = PathDist(q);
                if (pd >= minD && pd <= maxD * 1.6f) { p = new Vector3(q.x, Height(q, hero.y), q.z); return true; }
            }
            p = hero; return false;
        }

        /// Editor/autotest picture: walkable cells grey, blocked black, the hero's reach shaded by distance.
        public Texture2D Picture(Vector3 discCentre, float discR)
        {
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            var px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++)
            {
                var c = Centre(i); bool inDisc = new Vector2(c.x - discCentre.x, c.z - discCentre.z).magnitude <= discR;
                if (state[i] != Walk) px[i] = new Color32(12, 12, 14, 255);
                else if (!inDisc) px[i] = new Color32(200, 70, 50, 255);           // the hero can stand here; the old horde could not
                else px[i] = new Color32(150, 150, 140, 255);
            }
            t.SetPixels32(px); t.Apply(); return t;
        }
    }
}
