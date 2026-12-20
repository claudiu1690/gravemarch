using System;
using System.Collections.Generic;
using Gravemarch.Core;
using UnityEngine;

namespace Gravemarch.FX
{
    /// Round 24 (owner notes 2 and 8): effects that follow the hero's real weapon, sampled every frame from the held model,
    /// instead of fixed shapes placed on the hit frame.
    ///   Greatsword: GreatswordTrail(...) draws a ribbon along the path the blade really took (hilt to tip) over the last 0.3 s
    ///   before Core's hit frame and 0.12 s after, in the swing's look and finish; it fades over 0.35 s.
    ///   Mace: WatchMaceImpact(...) waits (up to 0.5 s from the hit frame) for the mace head to reach the ground on a downswing
    ///   and plays the ground effects there, at the head's position; MaceImpact is raised then, for Core's hit-stop and shake.
    ///   A swing whose head never reaches the ground gets no crack: only the shock ring (at Core's ring centre).
    public static class GMFxBlade
    {
        /// Raised when a mace head reaches the ground (point on the ground, the ring radius). Core may move its hit-stop / shake here.
        public static event Action<Vector3, float> MaceImpact;

        // ------------------------------------------------------------------ the held weapon: hilt and head

        static readonly System.Reflection.FieldInfo swordField = typeof(HeroBody).GetField("sword", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        class Held { public Transform root; public Vector3 hiltL, headL; public float length; }
        static readonly Dictionary<Transform, Held> held = new();

        /// The held weapon of a hero (HeroBody's right hand "Sword" child): its hilt (the hand end) and head (the far end) in the
        /// weapon's local space, from its meshes' bounds along their longest axis.
        static Held Weapon(Transform hero)
        {
            if (!hero) return null;
            var body = hero.GetComponentInChildren<HeroBody>(); var hand = body ? body.rightHand : null;
            if (!hand) return null;
            // the held weapon is HeroBody's own "sword" object (ApplyWeapon / the start sword); the first mesh child of the hand
            // was not always it (round 24's first player run measured the wrong object)
            var go = swordField?.GetValue(body) as GameObject;
            Transform w = go && go.activeInHierarchy ? go.transform : null;
            if (!w) foreach (Transform c in hand) if (c.gameObject.activeInHierarchy && c.name == "Sword") { w = c; break; }
            if (!w) return null;
            if (held.TryGetValue(hero, out var h) && h.root == w) return h;
            // bounds of every mesh in the weapon root's space
            bool any = false; Bounds b = default;
            foreach (var mf in w.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.sharedMesh) continue; var mb = mf.sharedMesh.bounds; var m = w.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            if (!any) return null;
            int ax = b.size.x >= b.size.y && b.size.x >= b.size.z ? 0 : b.size.y >= b.size.z ? 1 : 2;
            Vector3 a = Vector3.zero; a[ax] = 1f;
            Vector3 e1 = b.center + a * b.extents[ax], e2 = b.center - a * b.extents[ax];
            // the hilt is the end nearer the hand bone (the weapon's own origin is not always at the grip: the hafted seat puts it
            // elsewhere, and round 24's first player run took the mace's pommel for its head)
            Vector3 handL = w.InverseTransformPoint(hand.position);
            bool e1Near = (e1 - handL).sqrMagnitude < (e2 - handL).sqrMagnitude;
            h = new Held { root = w, hiltL = e1Near ? e1 : e2, headL = e1Near ? e2 : e1, length = b.size[ax] };
            held[hero] = h;
            return h;
        }

        // ------------------------------------------------------------------ the sampler (a ring buffer per hero)

        struct Sample { public float t; public Vector3 hilt, head; }
        class Track { public Sample[] s = new Sample[48]; public int n, i; }
        static readonly Dictionary<Transform, Track> tracks = new();
        static GameObject driver;
        static void EnsureDriver() { if (driver) return; driver = new GameObject("[GMFxBlade]"); driver.AddComponent<GMFxBladeDriver>(); }

        /// Starts sampling a hero's weapon (Core: once when the hero spawns; GreatswordTrail also starts it).
        public static void Follow(Transform hero) { if (!hero || tracks.ContainsKey(hero)) return; EnsureDriver(); tracks[hero] = new Track(); }

        static float Now => Time.time;

        /// Called from GMFxWeaponHook at start-up: the driver lives across scenes and follows the hero from his first frame, so the
        /// first greatsword swing already has a path to draw.
        public static void Start() { EnsureDriver(); UnityEngine.Object.DontDestroyOnLoad(driver); }

        internal static void Tick()
        {
            if (Hero.I && !tracks.ContainsKey(Hero.I.transform)) tracks[Hero.I.transform] = new Track();
            List<Transform> gone = null;
            foreach (var kv in tracks)
            {
                var hero = kv.Key; if (!hero) { (gone ??= new()).Add(hero); continue; }
                var w = Weapon(hero); if (w == null) continue;
                var tr = kv.Value; var m = w.root.localToWorldMatrix;
                tr.s[tr.i] = new Sample { t = Now, hilt = m.MultiplyPoint3x4(w.hiltL), head = m.MultiplyPoint3x4(w.headL) };
                tr.i = (tr.i + 1) % tr.s.Length; tr.n = Mathf.Min(tr.n + 1, tr.s.Length);
            }
            if (gone != null) foreach (var g in gone) tracks.Remove(g);
            TickTrails(); TickWatches();
        }

        static IEnumerable<Sample> Since(Track tr, float from)
        {
            for (int k = tr.n; k >= 1; k--) { var s = tr.s[(tr.i - k + tr.s.Length) % tr.s.Length]; if (s.t >= from) yield return s; }
        }

        /// The owned Hovl slash along the blade. setup (B1): a Domain setup plays it in its own ink from its own pool.
        internal static void PlayKnightSlash(Hero hero, SwingCall swing, int direction, SetupDef setup = null)
        {
            if (!hero) return;
            Vector3 at = swing.origin + Vector3.up * 1.05f;
            Vector3 axis = swing.aim;
            Vector3 normal = Quaternion.AngleAxis(swing.roll, axis) * Vector3.up * direction;
            float scale = .68f;
            if (hero.TryKnightBlade(out var grip, out var tip))
            {
                Vector3 blade = tip - grip;
                axis = blade.normalized;
                at = grip - axis * .16f;
                scale = Mathf.Clamp(blade.magnitude * .5f, .55f, .78f);
                if (tracks.TryGetValue(hero.transform, out var track))
                {
                    // The authored crescent sweeps around local Y. Match that axis
                    // to the plane and direction of the blade leading into contact.
                    for (int k = 1; k <= track.n; k++)
                    {
                        var sample = track.s[(track.i - k + track.s.Length) % track.s.Length];
                        if (sample.t < Now - .10f) break;
                        var plane = Vector3.Cross((sample.head - sample.hilt).normalized, axis);
                        if (plane.sqrMagnitude < .04f) continue;
                        normal = plane;
                        break;
                    }
                }
            }
            normal = Vector3.ProjectOnPlane(normal, axis);
            if (normal.sqrMagnitude < .001f) normal = Vector3.ProjectOnPlane(hero.transform.up, axis);
            if (normal.sqrMagnitude < .001f) normal = Vector3.ProjectOnPlane(hero.transform.right, axis);
            normal.Normalize();

            // Keep the arc on the blade axis. Only roll it when the swing plane is
            // nearly edge-on to the gameplay lens.
            var lens = GM.I && GM.I.cam ? GM.I.cam : Camera.main;
            if (lens)
            {
                Vector3 view = (lens.transform.position - at).normalized;
                float incidence = Vector3.Dot(view, normal);
                var readable = Vector3.ProjectOnPlane(view, axis).normalized;
                float correction = 22f * (1f - Mathf.InverseLerp(.08f, .35f, Mathf.Abs(incidence)));
                if (readable.sqrMagnitude > .001f)
                    normal = Vector3.RotateTowards(normal, readable * (incidence < 0f ? -1f : 1f),
                        correction * Mathf.Deg2Rad, 0f);
            }
            SetupFx.SlashInk(setup, out var variant, out var inked);
            FxPool.PlayOwnedKnight(KnightFx.WeaponSlash, at, Quaternion.LookRotation(axis, normal),
                Vector3.one * scale, .30f, inked, variant);
        }

        // ------------------------------------------------------------------ greatsword: the ribbon along the blade's path

        class Trail { public Transform hero; public GameObject go; public Mesh mesh; public MeshRenderer mr; public float tHit, tEnd; public bool frozen; }
        static readonly List<Trail> trails = new();
        static readonly Stack<Trail> spare = new();
        static Material trailMat;
        public const float Before = 0.30f, After = 0.12f, FadeTime = 0.18f;
        static MaterialPropertyBlock mpb;

        /// Draws the greatsword's swing along the blade's real path round Core's hit frame (now). Returns false if the hero's
        /// weapon cannot be sampled (the caller then draws the old fixed arc).
        public static bool GreatswordTrail(Transform hero, Finish f, Color domain)
        {
            if (!hero) return false;
            Follow(hero);
            if (Weapon(hero) == null || tracks[hero].n < 3) return false;
            if (!trailMat) { var lib = Library.Fx("swing_greatsword"); var r = lib ? lib.GetComponentInChildren<ParticleSystemRenderer>(true) : null; trailMat = r ? r.sharedMaterial : null; }
            if (!trailMat) return false;
            var t = spare.Count > 0 ? spare.Pop() : null;
            if (t == null)
            {
                t = new Trail { go = new GameObject("fin_arc_trail"), mesh = new Mesh { name = "BladeTrail" } };
                t.mesh.MarkDynamic();
                t.go.AddComponent<MeshFilter>().sharedMesh = t.mesh;
                t.mr = t.go.AddComponent<MeshRenderer>(); t.mr.sharedMaterial = trailMat;
                t.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; t.mr.receiveShadows = false;
                UnityEngine.Object.DontDestroyOnLoad(t.go);
            }
            t.go.SetActive(true); t.mr.forceRenderingOff = false; t.hero = hero; t.tHit = Now; t.tEnd = Now + After + FadeTime; t.frozen = false;
            GMFxSwing.Palette(f, domain, out var edge, out var mid, out var core, out float alpha);
            mpb ??= new MaterialPropertyBlock(); mpb.Clear();
            mpb.SetColor("_ColorEdge", edge); mpb.SetColor("_ColorMid", mid); mpb.SetColor("_ColorCore", core); mpb.SetFloat("_Alpha", Mathf.Min(.8f, alpha));
            mpb.SetFloat("_ArcDeg", 360f); mpb.SetFloat("_Dir", 1f);
            t.mr.SetPropertyBlock(mpb);
            trails.Add(t);
            Rebuild(t);
            return true;
        }

        static readonly List<Vector3> vs = new(); static readonly List<Vector2> uvs = new(); static readonly List<Color> cs = new(); static readonly List<int> ids = new();

        /// The ribbon: one quad strip, hilt edge (UV.y 0.3) to tip edge (UV.y 1), UV.x = age along the path (0 oldest, 1 newest).
        /// Vertex colour carries the Swing shader's data: R = the head (the newest point), B = the tail (what has faded), A = fade.
        static void Rebuild(Trail t)
        {
            if (!tracks.TryGetValue(t.hero ? t.hero : null, out var tr)) return;
            float from = t.tHit - Before, to = Mathf.Min(Now, t.tHit + After);
            vs.Clear(); uvs.Clear(); cs.Clear(); ids.Clear();
            var list = new List<Sample>(); foreach (var s in Since(tr, from)) if (s.t <= to + 1e-4f) list.Add(s);
            if (list.Count < 2) { t.mesh.Clear(); return; }
            float span = Mathf.Max(1e-3f, list[list.Count - 1].t - list[0].t);
            float fade = Mathf.Clamp01((Now - (t.tHit + After)) / FadeTime);
            // the tail eats the ribbon from its old end as it fades
            Color c = new(1f, 1f, Mathf.Clamp01(fade * 0.9f), 1f - fade);   // mesh colours reach the shader as they are
            // smooth the sampled path (Catmull-Rom, 3 steps per frame): 30 fps samples of a fast swing are visibly polygonal
            var sm = new List<Sample>();
            for (int k = 0; k < list.Count - 1; k++)
            {
                Sample a = list[Mathf.Max(0, k - 1)], b = list[k], c2 = list[k + 1], d = list[Mathf.Min(list.Count - 1, k + 2)];
                for (int j = 0; j < 3; j++)
                {
                    float x = j / 3f;
                    sm.Add(new Sample { t = Mathf.Lerp(b.t, c2.t, x), hilt = CR(a.hilt, b.hilt, c2.hilt, d.hilt, x), head = CR(a.head, b.head, c2.head, d.head, x) });
                }
            }
            sm.Add(list[list.Count - 1]); list = sm;
            for (int k = 0; k < list.Count; k++)
            {
                var s = list[k]; float u = (s.t - list[0].t) / span;
                Vector3 inner = Vector3.Lerp(s.hilt, s.head, 0.3f);   // the band covers the blade from 30% out to the tip
                vs.Add(inner); vs.Add(s.head);
                uvs.Add(new Vector2(u, 0.3f)); uvs.Add(new Vector2(u, 1f));
                cs.Add(c); cs.Add(c);
                if (k > 0) { int b = (k - 1) * 2; ids.AddRange(new[] { b, b + 1, b + 3, b, b + 3, b + 2 }); }
            }
            t.mesh.Clear(); t.mesh.SetVertices(vs); t.mesh.SetUVs(0, uvs); t.mesh.SetColors(cs); t.mesh.SetTriangles(ids, 0); t.mesh.RecalculateBounds();
        }

        static Vector3 CR(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
            => 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t);

        internal static void HideTrails(List<Renderer> hidden)
        {
            foreach (var trail in trails)
                if (trail.mr && trail.mr.enabled && !trail.mr.forceRenderingOff)
                { hidden.Add(trail.mr); trail.mr.forceRenderingOff = true; }
        }

        static void TickTrails()
        {
            for (int i = trails.Count - 1; i >= 0; i--)
            {
                var t = trails[i];
                if (Now >= t.tEnd || !t.hero) { t.go.SetActive(false); trails.RemoveAt(i); spare.Push(t); continue; }
                Rebuild(t);
            }
        }

        // ------------------------------------------------------------------ mace: the ground blow at the head's contact

        class Watch { public Transform hero; public Finish f; public Color domain; public float ring, tEnd; public Vector3 fallback; public float minAbove = 99f; public Vector3 minAt; public bool any; }
        static readonly List<Watch> watches = new();
        /// The head's lowest point of the downswing counts as the ground blow when it comes within Contact (m) of the ground
        /// (the tip of the mesh bounds; the head's bottom face sits about 0.2-0.4 m lower), measured from 0.3 s before Core's
        /// hit frame to Window after it; the blow is drawn at that point the moment the head starts back up (one frame after).
        public const float Contact = 0.65f, Window = 0.5f, Lookback = 0.3f;
        /// Logs each contact (positions) to the player log: on with -fxbladelog.
        public static bool Log = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-fxbladelog") >= 0;

        public static void WatchMaceImpact(Transform hero, Finish f, Color domain, float ring, Vector3 fallback)
        {
            Follow(hero);
            var w = new Watch { hero = hero, f = f, domain = domain, ring = ring, tEnd = Now + Window, fallback = fallback };
            // the head may have reached its lowest point before the hit frame (hit = the hand's peak speed)
            if (tracks.TryGetValue(hero, out var tr))
                foreach (var sm in Since(tr, Now - Lookback)) Consider(w, sm.head);
            watches.Add(w);
            TickWatches();
        }

        static void Consider(Watch w, Vector3 head)
        {
            float g = Horde.GroundY(head, w.hero ? w.hero.position.y : head.y);
            float above = head.y - g;
            if (above < w.minAbove) { w.minAbove = above; w.minAt = new Vector3(head.x, g, head.z); w.any = true; }
        }

        static void TickWatches()
        {
            for (int i = watches.Count - 1; i >= 0; i--)
            {
                var w = watches[i];
                var held_ = w.hero ? Weapon(w.hero) : null;
                bool done = false;
                if (held_ != null)
                {
                    Vector3 head = held_.root.localToWorldMatrix.MultiplyPoint3x4(held_.headL);
                    float g = Horde.GroundY(head, w.hero.position.y);
                    float above = head.y - g;
                    Consider(w, head);
                    bool rising = above > w.minAbove + 0.05f;   // past the lowest point
                    if (w.any && rising && w.minAbove <= Contact)
                    {
                        if (Log) Debug.Log($"[GMFxBlade] mace ground blow: head lowest {w.minAbove:0.00} m above the ground at {w.minAt}, hero {w.hero.position}, weapon {held_.root.name}");
                        GMFxSwing.MaceGround(w.f, w.domain, w.minAt, w.ring);
                        MaceImpact?.Invoke(w.minAt, w.ring);
                        done = true;
                    }
                }
                if (!done && Now >= w.tEnd)
                {
                    if (Log) Debug.Log($"[GMFxBlade] mace no ground blow (head lowest {w.minAbove:0.00} m above the ground): shock ring only");
                    if (w.ring > 0f) GMFxSwing.MaceShock(w.f, w.domain, w.fallback, w.ring);
                    done = true;
                }
                if (done) watches.RemoveAt(i);
            }
        }

        internal static void Clear()
        {
            foreach (var t in trails) if (t.go) t.go.SetActive(false);
            trails.Clear(); watches.Clear(); tracks.Clear(); held.Clear();
        }
    }

    public class GMFxBladeDriver : MonoBehaviour
    {
        void LateUpdate() => GMFxBlade.Tick();
        void OnDestroy() => GMFxBlade.Clear();
    }
}
