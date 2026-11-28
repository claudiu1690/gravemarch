using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gravemarch.Core
{
    /// Round 21 (Core C; brief docs/briefs/r21_explore_and_levels.md, option A; owner picks 2026-11-21): fixed places on
    /// every hold field, set at battle start on the walk grid and spread so the player has to move round the field:
    ///   - (round 22, owner: urns removed; shrine spots are invisible until the shrine wakes)
    ///   - 2 shrine spots at least 25 m from the start and from each other: the 1:45 and 4:30 shrines wake there (dark from 0:00);
    ///   - the Reliquary in the part of the field farthest from the start: 1 elite and 8 guards who stand still until the hero
    ///     comes within 9 m (or hurts one); kill the elite and the chest opens: 150 XP and a gear piece at the tier's normal odds;
    ///   - the altar: wakes when the Warden falls; stand on it 2 s for a choice of two pacts (or walk away).
    /// Spots come from World's markers when a scene has them (Shrine_A, Shrine_B, Reliquary, Altar), else from a
    /// fixed seed per field (scene + province), so a field always has the same layout.
    /// Flags: -noplaces (round 20's field), -oldxp (no place XP, no Act III bonus), -field explore (the autopilot visits places).
    public class FieldPlaces : MonoBehaviour
    {
        public static FieldPlaces I;
        static string Arg(string n) { var a = Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == n) return a[i + 1]; return null; }
        static bool Has(string n) => Environment.GetCommandLineArgs().Contains(n);
        public static bool Off => Has("-noplaces");
        public static bool OldXp => Has("-oldxp");
        public static bool ExplorePlan => Arg("-field") == "explore" || Arg("-plan") == "explore";
        public static bool Explore => AutoPilot.I && ExplorePlan;

        // ------------------------------------------------------------------ the brief's numbers (section 2, option A; section 3)
        public const int ReliquaryXp = 630;   // round 22: 150 + the removed urns' 480 (owner: "remove the urns"; lead: keep the level target)
        const float ShrineApart = 25f, CampLeash = 9f, AltarStandTime = 2f, AltarRadius = 1.7f;
        public const float ShrineMinFromStart = 20f, ShrineMinOnRoad = 28f;   // round 33 (owner note 1)
        public static readonly List<string> ShrineMoves = new();
        float altarReach = AltarRadius;   // round 33 (owner note 4): the stand zone round the altar's solid body (set in Dress)
        /// The camp's health over the horde's late in Act II (BattlePlaces.SpawnPlaceFoe).
        const float EliteHpX = 2.5f, GuardHpX = 1.3f;   // tuned: 1.3 / 1 fell in 12 s at level 6 (seed 1); 3 / 1.6 took 77 s (seed 2) and cost more kill XP than the chest paid
        /// Act III (5:15 on) kills pay this many times their XP. Measured before tuning: docs/core_c_state_r21.md section 3.
        public static float Act3XpMul => OldXp ? 1f : float.TryParse(Arg("-act3xp") ?? "", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var m) ? m : 3f;   // tuned 2 -> 3: Act III was 27% of kill XP (brief assumed 40%), plain ended at level 12 with x2
        public const float Act3From = 315f;

        public class Place
        {
            public PlaceView view = new PlaceView();
            public GameObject go, fx; public LineRenderer ring; public Light glow;   // fx: VFX's held effect (shrine_dark, altar_awake, reliquary_guard)
            public bool flask; public int iron, cluster = -1; public float doneAt = -1f, seenAt = -1f;
            internal BattlePlan.Beat shrineBeat;
            internal int guardsSlain;
            public Vector3 pos => view.pos;
        }
        public readonly List<Place> all = new(), shrines = new();
        public Place reliquary, altar;
        Battle b; Vector3 start; System.Random rng; FieldPlacesLib lib;
        public string layoutFrom = "seed"; public bool marchScene; float planRadius = 33f;   // "markers" when World's markers placed them
        public int layoutSeed;

        // ------------------------------------------------------------------ setup

        public static FieldPlaces Create(Battle b)
        {
            if (Off || b == null) return null;
            var f = b.gameObject.AddComponent<FieldPlaces>();
            f.Init(b);
            return f;
        }

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; GameState.Places = new List<PlaceView>(); GameState.ReapingActive = false; GameState.AltarStanding = false; }

        void Init(Battle battle)
        {
            b = battle; lib = FieldPlacesLib.I;
            start = b.heroStart;
            string scene = SceneManager.GetActiveScene().name;
            layoutSeed = Hash(scene + "|" + b.provinceName);
            rng = new System.Random(layoutSeed);
            GameState.EndRarityStep = 0;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            ShrineMoves.Clear();
            Plan();
            PlanHook?.Invoke(this);   // round 32 (Core A, The Rounds): the shrine, Reliquary and altar spots from the field's slots
            if (b.PurgeField) PlanGuardedShrines();
            Dress();
            SpawnCamp();
            planMs = (float)sw.Elapsed.TotalMilliseconds;
            Debug.Log($"[FieldPlaces] {scene} / {b.provinceName}: {shrines.Count} shrine spots, reliquary {(reliquary != null ? reliquary.pos.ToString("F0") : "none")}, altar {(altar != null ? altar.pos.ToString("F0") : "none")} ({layoutFrom}, seed {layoutSeed}) in {planMs:0} ms; from the start: shrines {string.Join(" / ", shrines.Select(s => FlatDist(s.pos, start).ToString("0") + " m"))}, reliquary {(reliquary != null ? FlatDist(reliquary.pos, start).ToString("0") + " m" : "-")}, altar {(altar != null ? FlatDist(altar.pos, start).ToString("0") + " m" : "-")}{(ShrineMoves.Count > 0 ? "; moved: " + string.Join("; ", ShrineMoves) : "")}");
        }
        float planMs;
        public static Action<FieldPlaces> PlanHook;
        public static bool RoundsQuiet;   // round 32 (Core A): The Rounds is on; UI's ground lines replace the two banners above

        static int Hash(string s) { unchecked { uint h = 2166136261; foreach (char c in s) { h ^= c; h *= 16777619; } return (int)(h & 0x7fffffff); } }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        static float FlatDist(Vector3 a, Vector3 c) { a.y = 0; c.y = 0; return Vector3.Distance(a, c); }

        // ------------------------------------------------------------------ where the places go

        readonly List<Vector3> cand = new(); readonly List<float> candPath = new();
        NavGrid nav;

        float Open(Vector3 c, float r)
        {
            if (nav == null) return 1f;
            int ok = 0; const int N = 12;
            for (int k = 0; k < N; k++) { float a = k / (float)N * Mathf.PI * 2f; if (nav.IsWalk(c + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r)) ok++; }
            return ok / (float)N;
        }

        void Plan()
        {
            nav = b.nav;
            Vector3 centre = b.centre; float radius = b.fieldRadius;
            // an old march scene fought as a hold: Battle's disc is 30 m round the start, but the hero and the horde walk the
            // whole road (walk grid); the places use 40 m of it so they do not all sit within 26 m of the start (tested r21)
            var mk = FindAnyObjectByType<BattleMarkers>();
            if (mk && mk.kind == "March") { radius = Mathf.Max(radius, 42f); marchScene = true; }
            planRadius = radius;
            if (nav != null)
            {
                nav.TickFlow(start);   // the flow field from the start: path metres to every cell (the horde reuses it)
                for (int i = 0; i < nav.w * nav.h; i++)
                {
                    int x = i % nav.w, z = i / nav.w; if ((x & 1) != 0 || (z & 1) != 0 || !nav.IsWalk(i)) continue;
                    var c = nav.Centre(i);
                    if (FlatDist(c, centre) > radius - 2f) continue;
                    float pd = nav.PathDist(c); if (pd == float.MaxValue) continue;
                    cand.Add(c); candPath.Add(pd);
                }
            }
            if (cand.Count < 40)
            {
                // no walk grid: rays on the field disc
                cand.Clear(); candPath.Clear();
                for (float x = -radius; x <= radius; x += 2f)
                    for (float z = -radius; z <= radius; z += 2f)
                    {
                        var c = centre + new Vector3(x, 0, z); if (FlatDist(c, centre) > radius - 2f) continue;
                        if (!Physics.Raycast(c + Vector3.up * 8f, Vector3.down, out var hit, 20f, Horde.GroundMask, QueryTriggerInteraction.Ignore)) continue;
                        cand.Add(hit.point); candPath.Add(FlatDist(hit.point, start));
                    }
            }

            // World's markers first (brief: Shrine_A, Shrine_B, Reliquary, Altar; urns removed in round 22)
            Vector3? M(string n) { var g = GameObject.Find(n); if (!g) return null; var p = g.transform.position; if (nav != null && nav.Snap(p, 3f, out var q)) p = q; return p; }
            var mRel = M("Reliquary"); var mAlt = M("Altar"); var mA = M("Shrine_A"); var mB = M("Shrine_B");
            if (mRel.HasValue || mA.HasValue) layoutFrom = "markers";

            var taken = new List<Vector3> { start };
            float Min(Vector3 c, IEnumerable<Vector3> o) { float m = float.MaxValue; foreach (var p in o) m = Mathf.Min(m, FlatDist(c, p)); return m; }
            float Noise() => (float)rng.NextDouble();

            Vector3? Pick(Func<Vector3, float, float, bool> ok, Func<Vector3, float, float> score)
            {
                for (float relax = 1f; relax > 0.45f; relax *= 0.85f)
                {
                    int best = -1; float bs = float.MinValue;
                    for (int i = 0; i < cand.Count; i++)
                    {
                        if (!ok(cand[i], candPath[i], relax)) continue;
                        float s = score(cand[i], candPath[i]);
                        if (s > bs) { bs = s; best = i; }
                    }
                    if (best >= 0) return cand[best];
                }
                return null;
            }

            // the Reliquary: the part of the field farthest from the start (by path), with room for its camp
            Vector3? rel = mRel ?? Pick((c, pd, r) => Open(c, 4.5f) >= 0.9f * r && Open(c, 7.5f) >= 0.6f * r && FlatDist(c, start) > 30f * r, (c, pd) => pd + Noise() * 6f);
            if (rel.HasValue) { reliquary = Add("reliquary", rel.Value, "Reliquary"); taken.Add(rel.Value); }

            // two shrine spots: 25 m from the start and from each other (and off the Reliquary's camp)
            Vector3? sa = mA ?? Pick((c, pd, r) => Open(c, 4.8f) >= 0.9f * r && Open(c, 2.5f) >= 0.99f * r && FlatDist(c, centre) <= radius - 7f && FlatDist(c, start) >= ShrineApart * r && (!rel.HasValue || FlatDist(c, rel.Value) >= 16f * r),
                (c, pd) => Mathf.Min(34f, Min(c, taken)) + Noise() * 8f + Open(c, 5.5f) * 3f);
            if (sa.HasValue) { shrines.Add(Add("shrine", sa.Value, "Shrine")); taken.Add(sa.Value); }
            Vector3? sb = mB ?? Pick((c, pd, r) => Open(c, 4.8f) >= 0.9f * r && Open(c, 2.5f) >= 0.99f * r && FlatDist(c, centre) <= radius - 7f && FlatDist(c, start) >= ShrineApart * r && (!sa.HasValue || FlatDist(c, sa.Value) >= ShrineApart * r) && (!rel.HasValue || FlatDist(c, rel.Value) >= 14f * r),
                (c, pd) => Mathf.Min(34f, Min(c, taken)) + Noise() * 8f + Open(c, 5.5f) * 3f);
            if (sb.HasValue) { shrines.Add(Add("shrine", sb.Value, "Shrine")); taken.Add(sb.Value); }
            // round 33 (Core A, owner: "the shrine has spawned almost at the starting position in Hold emberford"): on a narrow
            // field (a March road fought as a Hold) the picks above relax their 25 m down to 11 m from the start. A shrine is
            // always a walk away: a seeded spot nearer than ShrineMinFromStart moves to the most open spot that far out
            // (by path where there is a walk grid), off the Reliquary and the other shrine.
            // On Emberford's March road fought as a Hold (Battle_Blackfen) the seeded spots stood 25 / 23 m out, in sight of the
            // start's bowl, where the owner saw the shrine "almost at the starting position"; there the bar is ShrineMinOnRoad
            // (up the road, as the open fields' 26-34 m). Vesper Abbey keeps round 30's spots (lead: its Hold goes back to round
            // 30; moved to 31 / 39 m a test run was lost at 3:24 by the Reliquary's camp, where the 25 / 23 m spots won).
            bool vesper = SceneManager.GetActiveScene().name == "Battle_VesperAbbey";
            float minFrom = marchScene && !vesper ? ShrineMinOnRoad : ShrineMinFromStart;
            for (int si = 0; si < shrines.Count; si++)
            {
                var s = shrines[si]; if ((si == 0 ? mA : mB).HasValue) continue;
                float d0 = FlatDist(s.pos, start); if (d0 >= minFrom) continue;
                Vector3? other = shrines.Count > 1 ? shrines[1 - si].pos : (Vector3?)null;
                var far = Pick((c, pd, r) => Open(c, 2.5f) >= 0.99f * r && Open(c, 4.8f) >= 0.6f * r && FlatDist(c, start) >= minFrom && Mathf.Min(pd, 999f) >= minFrom
                        && (!other.HasValue || FlatDist(c, other.Value) >= 12f * r) && (!rel.HasValue || FlatDist(c, rel.Value) >= 16f),   // off the Reliquary's camp (it wakes at 9 m: a shrine by it pulled the hero into it, round 33 test)
                    (c, pd) => Mathf.Min(30f, FlatDist(c, start)) + Open(c, 4.8f) * 8f + (other.HasValue ? Mathf.Min(20f, FlatDist(c, other.Value)) * 0.3f : 0f) + (rel.HasValue ? Mathf.Min(24f, FlatDist(c, rel.Value)) * 0.4f : 0f) + Noise() * 4f);
                if (far.HasValue) { ShrineMoves.Add($"shrine {si + 1} {d0:0} m from the start -> {FlatDist(far.Value, start):0} m"); int ti = taken.IndexOf(s.pos); if (ti >= 0) taken[ti] = far.Value; s.view.pos = far.Value; }
                else ShrineMoves.Add($"shrine {si + 1} {d0:0} m from the start: no spot {minFrom:0} m out");
            }

            // the altar: in the open, 14 m from the start, 12 m from the others
            Vector3? al = mAlt ?? Pick((c, pd, r) => Open(c, 3f) >= 0.9f * r && FlatDist(c, start) >= 14f * r && Min(c, taken.Skip(1)) >= 12f * r,
                (c, pd) => Mathf.Min(26f, Min(c, taken)) + Noise() * 8f);
            if (al.HasValue) { altar = Add("altar", al.Value, "Altar"); taken.Add(al.Value); }

            // round 22 (owner: "remove the urns"): no urns any more (no props, no XP, no markers, no text)
        }

        // Publish the actual sites before Core places any packs. All shrine guard lives
        // belong to the roll. Core writes their spawn serials into the corresponding beat.
        void PlanGuardedShrines()
        {
            var plan = BattlePlan.Current;
            plan.FilterPlaces(this);
            var markers = FindAnyObjectByType<BattleMarkers>();
            var slots = markers ? markers.placeSlots.Where(t => t && t != markers.placeMiddle)
                .Select(t => t.position).ToList() : new List<Vector3>();
            var used = new List<Vector3> { start };
            if (reliquary != null) used.Add(reliquary.pos);
            if (altar != null) used.Add(altar.pos);
            int i = 0;
            foreach (var beat in plan.beats.Where(x => x.kind == "shrine"))
            {
                // Preserve spacing from the other live places. Older scenes without slots
                // use their reachable sampled cells, just as the original places do.
                var candidates = slots.Count > 0 ? slots : cand;
                Vector3 pos = candidates.Count > 0
                    ? candidates.OrderByDescending(p => used.Min(q => FlatDist(p, q))).First()
                    : i < shrines.Count ? shrines[i].pos : b.centre;
                slots.Remove(pos);
                if (nav != null && nav.Snap(pos, 3f, out var walk)) pos = walk;
                used.Add(pos);
                if (i == shrines.Count) shrines.Add(Add("shrine", pos, "Shrine"));
                var shrine = shrines[i++];
                shrine.view.pos = beat.where = pos;
                shrine.shrineBeat = beat;
                shrine.view.state = "open";
                shrine.view.label = $"{beat.guards} / {beat.guards}";
                shrine.ring = Ring(shrine, 4f, new Color(1f, .88f, .54f, .8f), .12f);
            }
        }

        void GuardKilled(int serial)
        {
            foreach (var shrine in shrines)
            {
                var beat = shrine.shrineBeat;
                if (beat == null || !beat.shrineGuards.Remove(serial)) continue;
                shrine.guardsSlain++;
                shrine.view.label = $"{beat.guards - shrine.guardsSlain} / {beat.guards}";
                if (shrine.guardsSlain == beat.guards)
                {
                    shrine.view.state = "taken";
                    shrine.doneAt = b.time;
                    if (shrine.ring) Destroy(shrine.ring.gameObject);
                    listedDirty = true;
                    b.ClaimGuardedShrine(shrine.pos);
                }
                return;
            }
        }

        void PublishGuardedShrine(Vector3 hero)
        {
            Place nearest = null;
            float distance = float.MaxValue;
            foreach (var place in shrines)
            {
                float d = (place.pos - hero).sqrMagnitude;
                if (place.view.state == "open" && d < distance) { nearest = place; distance = d; }
            }
            GameState.ShrineActive = nearest != null;
            GameState.ShrineKills = nearest?.guardsSlain ?? 0;
            GameState.ShrineNeed = nearest?.shrineBeat.guards ?? 0;
            GameState.ShrineTimeLeft = 0f;
            if (nearest != null) GameState.ObjectivePoint = nearest.pos;
        }

        int nextId = 1;
        Place Add(string kind, Vector3 p, string label)
        {
            var pl = new Place();
            pl.view.id = nextId++; pl.view.kind = kind; pl.view.pos = p; pl.view.label = label;
            pl.view.state = kind switch { "urn" => "intact", "shrine" => "dark", "reliquary" => "guarded", _ => "dormant" };
            all.Add(pl);
            return pl;
        }

        // ------------------------------------------------------------------ props (owned Synty) and placeholder looks

        GameObject Prop(GameObject prefab, Vector3 p, float yaw, float height, string name)
        {
            GameObject go;
            if (prefab) go = Instantiate(prefab, p, Quaternion.Euler(0, yaw, 0), transform);
            else { go = GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.transform.SetParent(transform); go.transform.SetPositionAndRotation(p + Vector3.up * height * 0.5f, Quaternion.Euler(0, yaw, 0)); go.transform.localScale = new Vector3(0.5f, height * 0.5f, 0.5f); }
            go.name = name;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);   // no physics change: the walk grid, rays and the hero ignore them
            if (prefab)
            {
                var rs = go.GetComponentsInChildren<Renderer>(); if (rs.Length > 0)
                {
                    var bd = rs[0].bounds; foreach (var r in rs) bd.Encapsulate(r.bounds);
                    if (bd.size.y > 0.05f) go.transform.localScale *= height / bd.size.y;
                }
            }
            return go;
        }

        LineRenderer Ring(Place pl, float r, Color c, float width)
        {
            var go = new GameObject("Ring_" + pl.view.kind); go.transform.SetParent(transform);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true; lr.loop = true; lr.positionCount = 48; lr.widthMultiplier = width;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.receiveShadows = false;
            lr.alignment = LineAlignment.TransformZ; go.transform.rotation = Quaternion.Euler(90, 0, 0);
            if (lib && lib.ring) lr.sharedMaterial = lib.ring;
            lr.startColor = lr.endColor = c;
            for (int k = 0; k < 48; k++)
            {
                float a = k / 48f * Mathf.PI * 2f;
                var q = pl.pos + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r;
                q.y = (nav != null ? nav.Height(q, pl.pos.y) : pl.pos.y) + 0.07f;
                lr.SetPosition(k, q);
            }
            return lr;
        }

        static Light Glow(Transform parent, Vector3 at, Color c, float range, float intensity)
        {
            var go = new GameObject("Glow"); go.transform.SetParent(parent); go.transform.position = at;
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            return l;
        }

        float Yaw(Vector3 from, Vector3 to) { var d = Flat(to - from); return d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d).eulerAngles.y : 0f; }

        void Dress()
        {
            // round 22 (owner: "remove shrines that are not currently active.. it's very confusing"): nothing marks a shrine spot
            // before it wakes (no shrine_dark, no ring, no edge marker); Battle plays shrine_circle at the spot when it wakes
            if (reliquary != null)
            {
                float yaw = Yaw(reliquary.pos, start);
                reliquary.go = new GameObject("Reliquary"); reliquary.go.transform.SetParent(transform); reliquary.go.transform.SetPositionAndRotation(reliquary.pos, Quaternion.Euler(0, yaw, 0));
                relChest = Prop(lib ? lib.reliquary : null, reliquary.pos, yaw, 0.85f, "ReliquaryChest"); relChest.transform.SetParent(reliquary.go.transform, true);
                var side = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                foreach (float s in new[] { -1.6f, 1.6f })
                {
                    // VFX (r21): smaller (0.66 m) and set 0.6 m back so they do not hide the chest and the mist from low angles
                    var bp = reliquary.pos + side * s - Quaternion.Euler(0, yaw, 0) * Vector3.forward * 0.6f; if (nav != null) bp.y = nav.Height(bp, bp.y);
                    var br = Prop(lib ? lib.brazier : null, bp, yaw, 0.66f, "ReliquaryBrazier"); br.transform.SetParent(reliquary.go.transform, true);
                }
                reliquary.glow = Glow(reliquary.go.transform, reliquary.pos + Vector3.up * 1.6f, new Color(1f, 0.62f, 0.3f), 7f, 2.2f);
            }
            if (altar != null)
            {
                altar.go = Prop(lib ? lib.altar : null, altar.pos, Yaw(altar.pos, start), 1.1f, "Altar");
                // round 33 (owner note 4: "it says to sit on the altar but the character is clipping inside the altar"): the
                // altar is solid to the hero (a box on its mesh, layer Ignore Raycast so ground rays and the horde's ground
                // checks never meet it, as the March's rune walls), and you stand BY it: the stand zone and its ring sit
                // round the box, 1 m out from its widest side.
                altarReach = AltarRadius;
                {
                    var t = altar.go.transform; var lb = new Bounds(); bool any = false;
                    foreach (var mf in altar.go.GetComponentsInChildren<MeshFilter>())
                    {
                        if (!mf.sharedMesh) continue;
                        var m = t.worldToLocalMatrix * mf.transform.localToWorldMatrix; var b = mf.sharedMesh.bounds;
                        for (int c = 0; c < 8; c++)
                        {
                            var p = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1)));
                            if (!any) { lb = new Bounds(p, Vector3.zero); any = true; } else lb.Encapsulate(p);
                        }
                    }
                    if (any)
                    {
                        var col = new GameObject("AltarBlock") { layer = 2 }; col.transform.SetParent(t, false);
                        var bc = col.AddComponent<BoxCollider>(); bc.center = lb.center; bc.size = lb.size;
                        var ws = Vector3.Scale(lb.size, t.lossyScale);
                        altarReach = Mathf.Max(AltarRadius, 0.5f * Mathf.Sqrt(ws.x * ws.x + ws.z * ws.z) + 1.0f);
                    }
                }
                altar.ring = Ring(altar, altarReach, new Color(0.18f, 0.16f, 0.2f, 0.55f), 0.12f);
            }
        }

        // ------------------------------------------------------------------ the Reliquary's camp

        readonly Dictionary<int, (Enemy body, Pose post)> camp = new();
        float appliedCampGrowth;
        int eliteSerial = -1; Enemy elite; bool campAwake;
        public float campWokeAt = -1f, reliquaryOpenAt = -1f, reliquaryTakenAt = -1f, altarWokeAt = -1f, altarUsedAt = -1f;
        public int campSize;

        void SpawnCamp()
        {
            if (reliquary == null) return;
            Vector3 c = reliquary.pos; Vector3 toStart = Flat(start - c).normalized; if (toStart.sqrMagnitude < 0.01f) toStart = Vector3.forward;
            // the elite behind the chest; 8 guards round it (3 brutes in front, 5 of the horde), all facing out
            var e = b.SpawnPlaceFoe(b.kElite, c - toStart * 1.8f, Quaternion.LookRotation(toStart), EliteHpX);
            if (e) { elite = e; eliteSerial = e.serial; RegisterGuard(e); e.specialAt = float.MaxValue; }
            for (int i = 0; i < 8; i++)
            {
                float a = (i / 8f) * Mathf.PI * 2f + 0.39f; float r = i < 3 ? 2.6f : 3.6f;
                var dir = i < 3 ? Quaternion.Euler(0, (i - 1) * 40f, 0) * toStart : new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                var p = c + dir * r; if (nav != null && !nav.Snap(p, 1.5f, out p)) continue;
                var k = i < 3 && b.kHeavy != null ? b.kHeavy : b.kHorde;
                var g = b.SpawnPlaceFoe(k, p, Quaternion.LookRotation(Flat(p - c).sqrMagnitude > 0.01f ? Flat(p - c).normalized : toStart), GuardHpX);
                if (g) RegisterGuard(g);
            }
            campSize = camp.Count;
            appliedCampGrowth = b.CampGrowth;
            if (campSize > 0 && Library.Fx("reliquary_guard")) reliquary.fx = FxPool.Play("reliquary_guard", reliquary.pos, Quaternion.identity, 1f, 900f);   // VFX: the sleeping camp
        }

        void RegisterGuard(Enemy e) => camp.Add(e.serial, (e, new Pose(e.Pos, e.transform.rotation)));

        public int CampAlive
        {
            get
            {
                if (campAwake) return 0;
                int alive = 0;
                foreach (var entry in camp)
                {
                    var e = entry.Value.body;
                    if (e && e.serial == entry.Key && e.Alive) alive++;
                }
                return alive;
            }
        }

        void GrowCamp()
        {
            float growth = b.CampGrowth;
            if (growth == appliedCampGrowth) return;
            appliedCampGrowth = growth;
            foreach (var entry in camp)
            {
                var e = entry.Value.body;
                if (!e || e.serial != entry.Key || !e.Alive) continue;
                b.CampStats(e.kind, e.serial == eliteSerial ? EliteHpX : GuardHpX, growth, out float maxHp, out float damage);
                // Keep wounds through the ramp, including a hit on the frame the camp wakes.
                e.hp = (e.hp / e.maxHp) * maxHp;
                e.maxHp = maxHp;
                e.dmgMult = damage;
            }
        }

        void LateUpdate()
        {
            if (campAwake || b.rounds) return;
            // Horde separates and turns even idle enemies after its AI step. Keep a sleeping guard on its post.
            foreach (var entry in camp)
            {
                var (e, post) = entry.Value;
                if (!e || e.serial != entry.Key || !e.Alive) continue;
                if (e.hp < e.maxHp - 0.01f) { WakeCamp(); return; }
                if (e.Pos != post.position || e.transform.rotation != post.rotation)
                    e.transform.SetPositionAndRotation(post.position, post.rotation);
                if (e.lastMove > 0f) { e.lastMove = 0f; e.anim.Move(0f); }
            }
        }

        /// Horde hook: a camp body stands still until the hero comes within 9 m of the chest or one of them is hurt.
        public bool Dormant(Enemy e, float distToHero)
        {
            if (campAwake || !camp.ContainsKey(e.serial)) return false;
            if (e.hp < e.maxHp - 0.01f || (Hero.I && FlatDist(Hero.I.transform.position, reliquary.pos) <= CampLeash)) { WakeCamp(); return false; }
            return true;
        }

        void WakeCamp()
        {
            if (campAwake) return;
            campAwake = true; campWokeAt = b.time; reliquary.view.state = "fighting";
            if (reliquary.fx) { FxPool.Stop(reliquary.fx, 1.5f); reliquary.fx = null; }
            if (elite && elite.Alive && elite.serial == eliteSerial)
            {
                elite.specialAt = Time.time + 2.5f;
                // The %-health slam ignores damage multipliers. An early wake gets the normal fresh spawn's
                // wind-up windows (4 s to the first slam, 7 s to the first bolt), even after a long sleep.
                float opening = 1f - b.CampGrowth;
                elite.slamNextAt = Mathf.Max(elite.slamNextAt, Time.time + 4f * opening);
                elite.special2At = Mathf.Max(elite.special2At, Time.time + 7f * opening);
            }
            if (!RoundsQuiet) GameEvents.Banner?.Invoke("THE RELIQUARY'S GUARD", "Kill the elite to open the chest");   // round 32 (Core A): The Rounds' own lines say it
            GameEvents.PlaceEvent?.Invoke("reliquary", reliquary.pos, "The guard wakes");
        }

        // ------------------------------------------------------------------ XP

        public readonly int[] xpByAct = new int[4], killsByAct = new int[4], bonusByAct = new int[4];
        public int xpReliquary, xpPact, xpGuardElites;
        public readonly Dictionary<string, int> xpByKind = new();
        public readonly int[] levelAtMinute = new int[8];

        int ActOf(float t) => t < 180f ? 1 : t < Act3From ? 2 : 3;

        /// Battle.OnEnemyKilled hook: the XP a counted kill pays (Act III kills x Act3XpMul) and the tallies.
        public int KillXp(Enemy e, int baseXp)
        {
            if (b.PurgeField) GuardKilled(e.serial);
            int act = b.PurgeField ? Mathf.Clamp(GameState.ActIndex, 1, 3) : ActOf(b.time);
            int xp = baseXp;
            if (b.ActsOn && act == 3) xp = Mathf.RoundToInt(baseXp * Act3XpMul);
            xpByAct[act] += xp; killsByAct[act]++; bonusByAct[act] += xp - baseXp;
            xpByKind.TryGetValue(e.kind.name, out var n); xpByKind[e.kind.name] = n + xp;
            if (camp.Remove(e.serial))
            {
                if (!campAwake && !b.rounds) WakeCamp();
                if (e.serial == eliteSerial) { eliteSerial = -1; OpenReliquary(e.Pos); }
            }
            if (guardSerials.Remove(e.serial)) xpGuardElites += xp;
            return xp;
        }
        public readonly HashSet<int> guardSerials = new();

        // ------------------------------------------------------------------ the tick

        float sampleAt; Vector3 sampleFrom; bool sampled;
        public readonly List<float> speedWindows = new(); public float walked;

        public void Tick(float dt)
        {
            var h = Hero.I;
            Vector3 hp = h ? h.transform.position : start;
            float t = b.time;
            GrowCamp();
            for (int m = 1; m <= 7; m++) if (levelAtMinute[m] == 0 && t >= m * 60f && Battle.Build != null) levelAtMinute[m] = Battle.Build.level;
            // run speed: 0.5 s windows (the brief assumed 6 m/s)
            if (h && !h.Dead)
            {
                if (!sampled) { sampled = true; sampleFrom = hp; sampleAt = t; }
                else if (t - sampleAt >= 0.5f) { float d = FlatDist(hp, sampleFrom); speedWindows.Add(d / (t - sampleAt)); walked += d; sampleFrom = hp; sampleAt = t; }
            }
            if (!overviewDone && t > 0.4f) Overview();
            ProofShots(t);

            if (b.PurgeField) PublishGuardedShrine(hp);
            // Timed shrines follow Battle's single open circle.
            else for (int i = 0; i < shrines.Count; i++)
            {
                var s = shrines[i];
                bool isOpen = b.shrineActive && FlatDist(b.shrinePos, s.pos) < 0.5f;
                if (isOpen && s.view.state == "dark") { s.view.state = "open"; s.seenAt = t; if (s.ring) s.ring.enabled = false; if (s.fx) { FxPool.Stop(s.fx, 0f); s.fx = null; } }
                else if (!isOpen && s.view.state == "open")
                {
                    s.view.state = GameState.ShrineKills >= GameState.ShrineNeed ? "taken" : "faded"; s.doneAt = t;
                    if (s.ring) Destroy(s.ring.gameObject);
                }
            }

            // the Reliquary: the camp wakes at 9 m (also checked here, in case no camp body thinks this frame); the piece pickup
            if (reliquary != null && !campAwake && camp.Count > 0 && FlatDist(hp, reliquary.pos) <= CampLeash) WakeCamp();
            if (reliquary != null && eliteSerial >= 0 && elite && (!elite.Alive || elite.serial != eliteSerial) && b.over == false)
            {
                // the elite left without a counted kill (despawned): the chest stays shut
                if (!Enemy.All.Any(e => e.Alive && e.serial == eliteSerial)) { eliteSerial = -1; reliquary.view.state = "lost"; }
            }

            // the altar wakes when the Warden falls
            if (altar != null)
            {
                if (altar.view.state == "dormant" && b.WardenFallen) WakeAltar();
                bool on = altar.view.state == "awake" && h && !h.Dead && FlatDist(hp, altar.pos) <= altarReach;   // round 33: round the solid altar
                if (on && GameState.Flow == FlowState.Battle && !choiceOpen)
                {
                    if (!altarLeft) { altarStand += dt; if (altarStand >= AltarStandTime) { altarStand = 0f; OfferPacts(); } }
                }
                else if (!on) { altarStand = 0f; altarLeft = false; }
                GameState.AltarStanding = on && !altarLeft; GameState.Altar01 = Mathf.Clamp01(altarStand / AltarStandTime);
            }
            Publish(hp);
        }
        float altarStand; bool altarLeft;


        // ------------------------------------------------------------------ the Reliquary opens; the piece

        bool pickupActive; Vector3 pickupPos; GameObject relChest; Gear.Piece piece;
        public readonly List<GearView> found = new();

        void OpenReliquary(Vector3 eliteAt)
        {
            if (reliquary == null || reliquary.view.state == "open" || reliquary.view.state == "taken") return;
            reliquary.view.state = "open"; reliquaryOpenAt = b.time;
            Vector3 c = reliquary.pos; var h = Hero.I; Vector3 toHero = Flat((h ? h.transform.position : start) - c); toHero = toHero.sqrMagnitude > 0.01f ? toHero.normalized : Vector3.forward;
            if (reliquary.glow) reliquary.glow.intensity = 3.2f;
            int xp = OldXp ? 0 : b.GiveXp(ReliquaryXp);
            xpReliquary += xp;
            // a piece at the tier's normal odds (round 19 Gear.Odds), any slot
            var r = new System.Random(layoutSeed ^ (AutoPilot.Seed >= 0 ? AutoPilot.Seed * 7919 : Environment.TickCount));
            piece = b.firstVault ? null : Gear.Roll(r, null, Gear.RollRarity(r, false));
            if (piece != null)
            {
                // Core B's chest (Battle.LootChest): VFX's chest opens, the piece drops toward the hero and flies to him on its own,
                // then TakePiece runs; our standing prop gives way to it
                if (relChest) Destroy(relChest);
                var d = GearTable.Get(piece.id);
                pickupActive = true;
                pickupPos = b.LootChest(c, toHero, piece.rarity, d == null || d.noDomain ? (Domain?)null : d.domain, piece.id, TakePiece);
            }
            GameEvents.Banner?.Invoke("THE RELIQUARY OPENS", piece == null ? (xp > 0 ? $"+{xp} XP" : "") : xp > 0 ? $"+{xp} XP and a piece of gear" : "A piece of gear");
            GameEvents.PlaceEvent?.Invoke("reliquary", c, xp > 0 ? $"+{xp} XP" : "");
        }

        void TakePiece()
        {
            if (!pickupActive || piece == null) return;
            pickupActive = false; reliquary.view.state = "taken"; reliquaryTakenAt = b.time;
            if (reliquary.glow) Destroy(reliquary.glow.gameObject);
            string src = "Reliquary, " + b.provinceName;
            var p = Gear.NewPiece(piece.id, piece.rarity, src);
            string where = Gear.Add(p, true, src);
            var v = Gear.View(p); found.Add(v);
            GameEvents.GearFound?.Invoke(v, true);
            Debug.Log($"[FieldPlaces] Reliquary: {v.title} -> {where}");
            if (where == "worn" && Hero.I) { Hero.I.ResetGearLive(); GM.DressBody(Hero.I.body, GearTable.Get(p.id).slot); }
        }

        // ------------------------------------------------------------------ the altar and its pacts (brief: a table of 6; the two in the brief first)

        void WakeAltar()
        {
            altar.view.state = "awake"; altarWokeAt = b.time;
            if (Library.Fx("altar_wake")) FxPool.Play("altar_wake", altar.pos, Quaternion.identity, 1f, 2.5f);
            if (Library.Fx("altar_awake")) altar.fx = FxPool.Play("altar_awake", altar.pos, Quaternion.identity, 1f, 900f);   // VFX: held until a pact is made
            if (altar.fx) { if (altar.ring) altar.ring.enabled = false; }
            else
            {
                if (altar.ring) { altar.ring.startColor = altar.ring.endColor = new Color(0.75f, 0.12f, 0.2f, 0.85f); altar.ring.widthMultiplier = 0.16f; }
                altar.glow = Glow(altar.go ? altar.go.transform : transform, altar.pos + Vector3.up * 1.4f, new Color(0.9f, 0.18f, 0.25f), 6f, 2.4f);
            }
            if (!RoundsQuiet) GameEvents.Banner?.Invoke("THE ALTAR WAKES", "Stand by it to make a pact");   // round 32 (Core A); round 33: "by" (the altar is solid)
            GameEvents.PlaceEvent?.Invoke("altar", altar.pos, "The altar wakes");
        }

        public string pactTaken = "";
        /// Lead 2026-11-21: the guard call and the Pact of the Due add at most +1 rarity in all on tier 1 (no Lordly vault at
        /// tier 1), +2 from tier 2. A choice that would pass the cap is not offered.
        public static int RarityCap => Gear.LootTier <= 1 ? 1 : 2;
        public static bool CanStepUp => GameState.EndRarityStep < RarityCap;
        /// What the ending's reward is called, for the plain lines ("The lord drops one rarity higher.").
        public static string EndRewardLine(string lootEnd) => lootEnd switch
        {
            "vault" => "The vault's pieces are one rarity higher.",
            "champion" => "The champion drops one rarity higher.",
            "boss" => "The boss drops one rarity higher.",
            "lord" => "The lord drops one rarity higher.",
            _ => "",
        };
        string LootEnd => GameState.Provinces.FirstOrDefault(p => p.id == GameState.SelectedProvinceId)?.lootEnd ?? "";

        void OfferPacts()
        {
            var cards = new List<CardView>();
            var picks = new List<string>();
            CardView Card(string title, string effect, Domain d, string icon) => new CardView { kind = CardKind.Boon, title = title, subtitle = "Altar pact", effect = effect, footer = "", domain = d, noDomain = d == Domain.Iron && icon == "", icon = Library.Icon(icon), rarity = 1 };
            cards.Add(Card("Pact of Blood", "Lose 30% of your health now. Gain 2 levels.", Domain.Blood, "blood")); picks.Add("blood");
            string reward = EndRewardLine(LootEnd);
            if (reward.Length > 0 && CanStepUp) { cards.Add(Card("Pact of the Due", "Enemies hit 15% harder this battle. " + reward, Domain.Hex, "hex")); picks.Add("due"); }
            var leave = Card("Walk Away", "Take no pact. The altar stays awake.", Domain.Iron, ""); leave.subtitle = "Leave the altar"; leave.rarity = 0; cards.Add(leave); picks.Add("");
            OfferChoice("altar", cards, i =>
            {
                string k = i >= 0 && i < picks.Count ? picks[i] : "";
                if (k == "") { altarLeft = true; return; }
                altar.view.state = "used"; altarUsedAt = b.time;
                if (altar.glow) altar.glow.intensity = 0.6f;
                if (altar.ring) altar.ring.startColor = altar.ring.endColor = new Color(0.12f, 0.1f, 0.12f, 0.5f);
                if (altar.fx) { FxPool.Stop(altar.fx, 0f); altar.fx = null; }
                string pk = k == "due" && Library.Fx("altar_pact_due") ? "altar_pact_due" : "altar_pact";
                if (Library.Fx(pk)) FxPool.Play(pk, altar.pos, Quaternion.identity, 1f, 2f); else FxPool.Play("lord_sigil_take", altar.pos + Vector3.up * 0.8f, Quaternion.identity, 1f, 2f);
                if (k == "blood")
                {
                    pactTaken = "Lose 30% of your health now. Gain 2 levels.";
                    var h = Hero.I; if (h) h.Hp = Mathf.Max(1f, h.Hp - h.HpMax * 0.3f);
                    xpPact += b.GiveLevels(2);
                    GameEvents.PlaceEvent?.Invoke("altar", altar.pos, "+2 levels");
                }
                else
                {
                    pactTaken = "Enemies hit 15% harder this battle. " + reward;
                    b.PactDmg = 1.15f; foreach (var e in Enemy.All) if (e.Alive) e.dmgMult *= 1.15f;
                    GameState.EndRarityStep++;
                    GameEvents.PlaceEvent?.Invoke("altar", altar.pos, "Enemies hit harder. A richer reward.");
                }
                GameEvents.Banner?.Invoke("THE PACT IS MADE", pactTaken);
            });
        }

        // ------------------------------------------------------------------ a choice on the card screen (altar, the lord's guard)

        public static bool choiceOpen; static string choiceKind = "";
        public static void OfferChoice(string kind, List<CardView> cards, Action<int> pick)
        {
            if (GM.I == null) { pick(-1); return; }
            choiceOpen = true; choiceKind = kind; GameState.ChoiceKind = kind;
            GM.I.OfferChoice(cards, i => { choiceOpen = false; choiceKind = ""; GameState.ChoiceKind = ""; pick(i); });
        }

        /// The autopilot's answer: the explore plan takes the blood pact while above 60% health (else the due pact), and calls
        /// the lord's guard above 50% health; the plain plan walks away and lets the guard sleep.
        public static int AutoChoice()
        {
            var h = Hero.I; float hp01 = h ? h.Hp / Mathf.Max(1f, h.HpMax) : 0f;
            var cards = GM.I?.CurrentCards; int n = cards?.Count ?? 0;
            if (choiceKind == "altar")
            {
                if (!ExplorePlan) return n - 1;
                if (hp01 > 0.45f) return 0;
                return n >= 3 ? 1 : n - 1;
            }
            if (choiceKind == "guard") return ExplorePlan && hp01 > 0.5f ? 0 : 1;
            return 0;
        }

        // ------------------------------------------------------------------ the contract

        static bool Listed(Place p) => p.view.kind != "shrine" || p.view.state == "open";
        bool listedDirty = true;
        void Publish(Vector3 hp)
        {
            // round 22: a shrine is in the list only while it is open (nothing about it shows before it wakes or after)
            int want = 0; foreach (var p in all) if (Listed(p)) want++;
            if (GameState.Places.Count != want || listedDirty) { GameState.Places = all.Where(Listed).Select(p => p.view).ToList(); listedDirty = false; }
            foreach (var p in all)
            {
                var v = p.view; v.metres = FlatDist(hp, v.pos);
                if (p == reliquary && pickupActive) v.pos = pickupPos;
                v.edge = v.kind switch
                {
                    "shrine" => v.state == "open",
                    "reliquary" => v.state == "guarded" || v.state == "fighting" || v.state == "open",
                    "altar" => v.state == "awake",
                    _ => false,
                };
            }
            GameState.UrnsTotal = 0; GameState.UrnsBroken = 0;   // round 22: no urns
        }

        public void Results(RunResult r)
        {
            // a Reliquary piece left on the ground is paid at the end (as the Warden's chest piece is)
            if (pickupActive) TakePiece();
            r.gearFound.AddRange(found);
            r.xpFromPlaces = xpReliquary + xpPact;
            int st = shrines.Count(s => s.view.state == "taken");
            r.fieldLines.Add($"Shrines {st} / {shrines.Count}");
            if (reliquary != null) r.fieldLines.Add(reliquary.view.state == "taken" ? "Reliquary opened" : "Reliquary left shut");
            if (pactTaken.Length > 0) r.fieldLines.Add("Pact: " + pactTaken);
        }

        // ------------------------------------------------------------------ the explore autopilot (-field explore)

        public string goalKind = ""; Vector3 goal; float goalAt;
        public readonly List<string> visits = new();
        readonly HashSet<string> arrived = new();

        /// Where the explore plan walks now (null = fight where you stand). Order (the Reliquary piece flies to the hero on its own): the awake altar,
        /// the Reliquary once level 6 or 2:30.
        public bool Goal(Hero h, out Vector3 to, out string kind)
        {
            to = default; kind = "";
            if (!h) return false;
            Vector3 p = h.transform.position; float t = b.time; float hp01 = h.Hp / Mathf.Max(1f, h.HpMax);
            int level = Battle.Build?.level ?? 1;
            if (altar != null && altar.view.state == "awake" && !altarLeft && hp01 > 0.35f) { to = altar.pos; kind = "altar"; }
            else
            {
                // round 22: shrine spots are invisible until they wake, so the bot does not walk there early (the round-17
                // autopilot already heads for an open shrine)
                if (reliquary != null && (reliquary.view.state == "guarded" || reliquary.view.state == "fighting") && (level >= 6 || t >= 150f) && hp01 > 0.5f)
                {
                    to = elite && elite.Alive && elite.serial == eliteSerial ? elite.Pos : reliquary.pos; kind = "reliquary";
                }
            }
            if (kind != "" && kind != goalKind) { goalKind = kind; goalAt = t; }
            if (kind != "" && !arrived.Contains(kind) && FlatDist(p, to) < 4f) { arrived.Add(kind); visits.Add($"{kind} at {t:0} s"); ShotNear(kind); }
            return kind != "";
        }

        void ShotNear(string kind)
        {
            string dir = AutoDir(); if (dir == null) return;
            string name = $"07p_{b.provinceName.Replace(' ', '_')}_{kind.Replace(' ', '_')}.png";
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name));
        }
        static string AutoDir()
        {
            var d = Arg("-autotest"); if (d == null) return null;
            if (!Path.IsPathRooted(d)) d = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, d));
            return Directory.Exists(d) ? d : null;
        }

        // ------------------------------------------------------------------ round 22: proof shots in the player (autotest only)

        bool shot30; readonly HashSet<int> shotOpen = new(), shotOff = new();
        /// At 0:30: the game screen, and a close render of each (still asleep, so invisible) shrine spot. Each shrine 1.5 s after
        /// it wakes: the game screen (its HUD arrow when off screen) and the same close render of its spot.
        void ProofShots(float t)
        {
            string dir = AutoDir(); if (dir == null) return;
            string prov = b.provinceName.Replace(' ', '_');
            if (!shot30 && t >= 30f)
            {
                shot30 = true;
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"r22_{prov}_field_0030.png"));
                for (int i = 0; i < shrines.Count; i++) SpotShot(shrines[i].pos, Path.Combine(dir, $"r22_{prov}_shrine{i + 1}_spot_0030.png"));
                Debug.Log($"[FieldPlaces] r22 proof 0:30: places listed {GameState.Places.Count} ({string.Join(", ", GameState.Places.Select(v => v.kind + ":" + v.state))})");
            }
            // an open shrine off screen: its edge arrow (first time per shrine)
            var mc = Camera.main;
            for (int i = 0; i < shrines.Count && mc; i++)
            {
                var sh = shrines[i]; if (sh.view.state != "open" || shotOff.Contains(i)) continue;
                var vp = mc.WorldToViewportPoint(sh.pos + Vector3.up * 0.5f);
                if (vp.z > 0 && vp.x > -0.05f && vp.x < 1.05f && vp.y > -0.05f && vp.y < 1.05f) continue;
                shotOff.Add(i);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"r22_{prov}_shrine{i + 1}_offscreen_arrow.png"));
                Debug.Log($"[FieldPlaces] r22 proof: shrine {i + 1} open and off screen at {t:0} s, {sh.view.metres:0} m, edge {sh.view.edge}");
            }
            for (int i = 0; i < shrines.Count; i++)
            {
                var sh = shrines[i];
                if (sh.view.state != "open" || shotOpen.Contains(i) || t < sh.seenAt + 1.5f) continue;
                shotOpen.Add(i);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"r22_{prov}_shrine{i + 1}_active_hud.png"));
                SpotShot(sh.pos, Path.Combine(dir, $"r22_{prov}_shrine{i + 1}_spot_active.png"));
                var v = sh.view;
                Debug.Log($"[FieldPlaces] r22 proof: shrine {i + 1} active at {t:0} s, listed {GameState.Places.Contains(v)}, edge {v.edge}, {v.metres:0} m from the hero; ObjectivePoint {(GameState.HasObjectivePoint ? "set" : "unset")}");
            }
        }

        /// A 1280 x 720 render of a field spot from 12 m back and 9 m up (toward the start), the main camera untouched.
        void SpotShot(Vector3 at, string file)
        {
            try
            {
                Vector3 back = Flat(start - at); back = back.sqrMagnitude > 0.01f ? back.normalized : Vector3.back;
                var go = new GameObject("SpotCam"); var cam = go.AddComponent<Camera>();
                var main = Camera.main; if (main) { cam.CopyFrom(main); cam.targetTexture = null; }
                cam.fieldOfView = 50f; cam.nearClipPlane = 0.3f; cam.farClipPlane = 150f;
                go.transform.position = at + back * 12f + Vector3.up * 9f; go.transform.LookAt(at + Vector3.up * 0.5f);
                var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                RenderTexture.active = prev; cam.targetTexture = null;
                File.WriteAllBytes(file, tex.EncodeToPNG());
                Destroy(tex); rt.Release(); Destroy(rt); Destroy(go);
            }
            catch (Exception e) { Debug.LogWarning("[FieldPlaces] spot shot failed: " + e.Message); }
        }

        // ------------------------------------------------------------------ the autotest's overview picture of the layout

        bool overviewDone;
        void Overview()
        {
            overviewDone = true;
            string dir = AutoDir(); if (dir == null || Has("-nooverview")) return;
            try
            {
                Vector3 c = b.centre; float half = planRadius + 4f;
                var marks = new List<GameObject>();
                void Mark(Vector3 p, Color col, float r, float w)
                {
                    var go = new GameObject("Mark"); var lr = go.AddComponent<LineRenderer>(); marks.Add(go);
                    lr.useWorldSpace = true; lr.loop = true; lr.positionCount = 24; lr.widthMultiplier = w; if (lib && lib.mapMark) lr.sharedMaterial = lib.mapMark;
                    lr.alignment = LineAlignment.TransformZ; go.transform.rotation = Quaternion.Euler(90, 0, 0); lr.startColor = lr.endColor = col;
                    for (int k = 0; k < 24; k++) { float a = k / 24f * Mathf.PI * 2f; lr.SetPosition(k, p + new Vector3(Mathf.Sin(a) * r, 0.6f, Mathf.Cos(a) * r)); }
                }
                Mark(start, Color.white, 2.2f, 0.8f);
                foreach (var s in shrines) Mark(s.pos, new Color(0.3f, 0.7f, 1f), 6f, 0.7f);
                if (reliquary != null) Mark(reliquary.pos, new Color(1f, 0.25f, 0.15f), 3.5f, 0.9f);
                if (altar != null) Mark(altar.pos, new Color(0.85f, 0.3f, 1f), 2.2f, 0.8f);
                var camGo = new GameObject("OverviewCam"); var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true; cam.orthographicSize = half; cam.transform.SetPositionAndRotation(c + Vector3.up * 90f, Quaternion.Euler(90, 0, 0));
                cam.nearClipPlane = 1f; cam.farClipPlane = 200f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
                var rt = new RenderTexture(1024, 1024, 24); cam.targetTexture = rt; cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1024, 1024, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1024, 1024), 0, 0); tex.Apply();
                RenderTexture.active = prev; cam.targetTexture = null;
                File.WriteAllBytes(Path.Combine(dir, $"places_map_{b.provinceName.Replace(' ', '_')}.png"), tex.EncodeToPNG());
                Destroy(tex); rt.Release(); Destroy(rt); Destroy(camGo); foreach (var m in marks) Destroy(m);
            }
            catch (Exception e) { Debug.LogWarning("[FieldPlaces] overview failed: " + e.Message); }
        }

        // ------------------------------------------------------------------ autotest lines

        public List<string> Lines(int n)
        {
            var L = new List<string>();
            string T(float s) => s < 0 ? "never" : $"{(int)(s / 60)}:{(int)(s % 60):00}";
            L.Add($"battle {n} plan: {(ExplorePlan ? "explore (visits places)" : "plain (ignores places)")}; layout from {layoutFrom} (seed {layoutSeed}), placed in {planMs:0} ms; the start to the Reliquary {(reliquary != null ? FlatDist(start, reliquary.pos) : 0):0} m, to the shrines {string.Join(" / ", shrines.Select(s => FlatDist(start, s.pos).ToString("0")))} m (apart {(shrines.Count == 2 ? FlatDist(shrines[0].pos, shrines[1].pos) : 0):0} m), to the altar {(altar != null ? FlatDist(start, altar.pos) : 0):0} m");
            L.Add($"battle {n} places: shrines {string.Join(", ", shrines.Select(s => s.view.state))}; Reliquary camp {campSize} bodies, woke {T(campWokeAt)}, opened {T(reliquaryOpenAt)}, piece taken {T(reliquaryTakenAt)}{(found.Count > 0 ? " (" + found[0].title + ")" : "")}; altar woke {T(altarWokeAt)}, pact {(pactTaken.Length > 0 ? pactTaken + " at " + T(altarUsedAt) : "none")}; visits: {(visits.Count > 0 ? string.Join(", ", visits) : "-")}");
            L.Add(XpLine(n));
            L.Add($"battle {n} level by minute: {string.Join(" ", Enumerable.Range(1, 6).Select(m => $"{m}:00 L{levelAtMinute[m]}"))}; final level {Battle.Build?.level ?? 0}");
            var sp = speedWindows.Where(v => v > 0.3f).OrderBy(v => v).ToList();
            float nominal = Hero.I ? Hero.I.moveSpeed * Stats.MoveSpeed : 0f;
            L.Add($"battle {n} run speed: nominal {nominal:0.00} m/s (moveSpeed x Stats.MoveSpeed); measured over 0.5 s windows: median {(sp.Count > 0 ? sp[sp.Count / 2] : 0):0.00}, 90th {(sp.Count > 0 ? sp[(int)(sp.Count * 0.9f)] : 0):0.00}, max {(sp.Count > 0 ? sp[sp.Count - 1] : 0):0.00} m/s; moving {sp.Count * 0.5f:0} s of {speedWindows.Count * 0.5f:0} s; walked {walked:0} m; field crossing (70 m) at the 90th: {(sp.Count > 0 ? 70f / Mathf.Max(0.1f, sp[(int)(sp.Count * 0.9f)]) : 0):0} s");
            return L;
        }
        internal string XpLine(int n) =>
            $"Battle {n} kills by act {killsByAct[1]} / {killsByAct[2]} / {killsByAct[3]}, peak alive {b.peakAlive}; " +
            $"kill XP by act {xpByAct[1]} / {xpByAct[2]} / {xpByAct[3]} (includes Act III x{(b.ActsOn ? Act3XpMul : 1f):0.##} bonus {bonusByAct[3]}); " +
            $"ground bonus {b.roundsBonusXp}, depth bonus {b.DepthBonusXp}; Reliquary raw {(reliquaryOpenAt >= 0f && !OldXp ? ReliquaryXp : 0)}, paid {xpReliquary}, pact paid {xpPact}; " +
            $"total XP withheld above target {b.HoldXpWithheld}; XP by kind before ground, depth and pacing: " +
            string.Join(", ", xpByKind.OrderByDescending(kv => kv.Value).Select(kv => kv.Key + " " + kv.Value));
    }
}
