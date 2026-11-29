using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Spawns Synty particle prefabs (POLYGON Particle FX, Dark Fortress, Dark Fantasy, Dungeon Realms) from a pool,
    /// optionally re-tinted to a Domain colour, and recycles them when they finish.
    public static class FxPool
    {
        class Live { public GameObject go; public string key; public float until; public ParticleSystem[] ps; }
        static readonly Dictionary<string, Stack<GameObject>> free = new();
        static readonly List<Live> live = new();
        /// Round 21 (card audit): the effects playing now, oldest first.
        public static IEnumerable<(string key, GameObject go)> LiveFrom(int i) { for (int k = Mathf.Max(0, i); k < live.Count; k++) yield return (live[k].key, live[k].go); }
        static Transform rootT, staging;
        public static int Budget = 220;   // round 9: a recede effect per skeleton (110+) at the duel   // round 7: held marks and crusts on many enemies at once
        public static int Instantiated;
        public static int LiveCount => live.Count;    // perf counter: new FX objects created (pool misses)     // live effects cap: readability and fps with 100+ enemies

        static Transform Root
        {
            get
            {
                if (!rootT) { var g = new GameObject("[FxPool]"); rootT = g.transform; }
                return rootT;
            }
        }

        /// Plays an effect at a point. `life` caps how long it lives; tint (if alpha > 0) recolours every particle system.
        /// Round 5: the hero's skill and status effects use the bought packs (Hovl Sword Slashes PRO, All In 1 Vfx Toolkit)
        /// where they read better; -legacyanim keeps the round-4 Synty set for comparison clips.
        // round 7: every spell key now resolves to the Sigil set (Assets/Gravemarch/FX/Sigil), so the round-5 pack remap is gone
        static readonly Dictionary<string, string> Remap = new();

        /// The pack effects are authored much larger than our Synty ones (first clips: the Holy Aura and Red Area filled
        /// the screen), so each gets a size factor on top of what the caller asks for.
        static readonly Dictionary<string, float> Size = new()
        {
            ["k_wave"] = 0.9f,
        };

        /// Round 5b: brightness and opacity factors per effect, applied once per pooled copy through a property block on the
        /// pack shaders' own floats (Hovl: _Emission, _Opacity; All In 1: _Alpha). The owner found the combo "a bit over the top".
        static readonly Dictionary<string, float> Dim = new() { ["k_slash"] = 0.9f, ["k_hit"] = 0.9f };
        static readonly string[] DimProps = { "_Emission", "_Opacity", "_Alpha" };

        // Cache only contact renderers when making a pooled instance. One floor query per impact.
        static readonly Dictionary<GameObject, List<Renderer>> contactMarks = new();
        static readonly int receiverTest = Shader.PropertyToID("_ReceiverTest"), contactPlane = Shader.PropertyToID("_ContactPlane");
        static MaterialPropertyBlock contactBlock;
        static void SeatMarks(GameObject go, List<Renderer> marks)
        {
            var p = go.transform.position;
            bool found = Physics.Raycast(p + Vector3.up * 4f, Vector3.down, out var hit, 12f,
                Horde.GroundMask, QueryTriggerInteraction.Ignore) && hit.normal.y > .1f;
            var n = found ? hit.normal : Vector3.up;
            var plane = new Vector4(n.x, n.y, n.z, -Vector3.Dot(n, found ? hit.point : p));
            contactBlock ??= new MaterialPropertyBlock();
            foreach (var r in marks)
            {
                r.GetPropertyBlock(contactBlock);
                contactBlock.SetVector(contactPlane, plane);
                r.SetPropertyBlock(contactBlock);
            }
        }

        static void ApplyDim(GameObject go, float f)
        {
            var mpb = new MaterialPropertyBlock();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i]; if (!m) continue;
                    mpb.Clear(); bool any = false;
                    foreach (var p in DimProps)
                        if (m.HasProperty(p)) { mpb.SetFloat(p, m.GetFloat(p) * f); any = true; }
                    if (any) r.SetPropertyBlock(mpb, i);
                }
            }
        }

        static readonly HashSet<string> KeepScale = new()
        {
            "zone_frost", "zone_frost_tick", "zone_frost_end", "zone_hex", "zone_hex_tick", "zone_hex_end",
            "burst", "burst_frost", "burst_hex", "burst_iron", "frozen_snap", "frozen_crust", "curse_mark",
            "crack", "fissure", "spark",   // round 8: authored for Core's own scales (Verdict 1.7, Muster 2.2; fissure radius / 4; spark 0.7)
            "harvest", "sword_thrust",     // round 15 (VFX): Red Harvest at radius / 4 at the feet; the combo thrust at 0.765
            "bone_burst",                  // round 21 (card audit): Grave Spikes' "Wider" widened the hit but not the burst (forced to scale 1)
        };

        /// Round 15 (VFX rank tiers): `_evo` when evolved, `_t3` at level 5, `_t2` at levels 3-4, else the base key; a tier
        /// with no prefab falls back to the next one down (evo -> level tier -> base).
        public static string FxKey(string baseKey, int level, bool evolved)
        {
            if (evolved && Library.Fx(baseKey + "_evo")) return baseKey + "_evo";
            string t = level >= 5 ? "_t3" : level >= 3 ? "_t2" : null;
            if (t != null && Library.Fx(baseKey + t)) return baseKey + t;
            if (t == "_t3" && Library.Fx(baseKey + "_t2")) return baseKey + "_t2";
            return baseKey;
        }

        /// A tier key's scale rule is its base key's.
        static string BaseOf(string key)
        {
            foreach (var sfx in new[] { "_evo", "_t3", "_t2" }) if (key.EndsWith(sfx)) return key.Substring(0, key.Length - sfx.Length);
            return key;
        }
        static readonly Dictionary<string, bool> sigil = new();
        internal const string RimeWake = "rime_wake";
        static readonly Dictionary<Material, Material> wakeMaterials = new();

        // Give the wake its own pool. Hoarfrost still uses the original short, closing seal.
        internal static void PlayRimeWake(Vector3 at, Vector3 outward, float width, float length, float life)
        {
            var prefab = Library.Fx("zone_frost_end");
            if (prefab) PlayInstance(RimeWake, prefab, at, Quaternion.LookRotation(outward),
                new Vector3(length, 1f, width), life, default, null);
        }

        static void PrepareWake(GameObject go)
        {
            // The Sigil end seal contains only ground decals. Keep the disc and one ring.
            Object.DestroyImmediate(go.transform.Find("inner").gameObject);
            var fade = go.transform.Find("ring").GetComponent<ParticleSystem>().colorOverLifetime.color;
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                bool dark = ps.name == "dark";
                var main = ps.main;
                main.startSizeX = main.startSizeZ = dark ? 1f : .87f;
                main.startSizeY = .1f;
                var size = ps.sizeOverLifetime; size.enabled = false;
                var spin = ps.rotationOverLifetime; spin.enabled = false;
                var colour = ps.colorOverLifetime; colour.color = fade;
                var r = ps.GetComponent<ParticleSystemRenderer>();
                var source = r.sharedMaterial;
                if (!wakeMaterials.TryGetValue(source, out var sheet))
                {
                    sheet = new Material(source);
                    sheet.SetFloat(receiverTest, (float)UnityEngine.Rendering.CompareFunction.LessEqual);
                    sheet.SetFloat("_Alpha", dark ? .78f : .48f);
                    wakeMaterials.Add(source, sheet);
                }
                r.sharedMaterial = sheet;
                r.sortingOrder = dark ? -1 : 0;
            }
        }

        public static bool IsSigil(string key, GameObject prefab)
        {
            if (!sigil.TryGetValue(key, out var v)) sigil[key] = v = prefab && prefab.name.StartsWith("FX_Sigil_");
            return v;
        }

        /// Clip capture: stop every live effect at once (so one skill's ward or zone never shows in the next clip).
        public static void StopAll() { for (int i = live.Count - 1; i >= 0; i--) Recycle(i); }

        public static GameObject Play(string key, Vector3 pos, Quaternion rot, float scale = 1f, float life = 2.5f, Color tint = default, Transform follow = null)
            => Play(key, pos, rot, scale, life, tint, follow, scaleSigil: false);

        internal static GameObject Play(string key, Vector3 pos, Quaternion rot, float scale, float life, Color tint, Transform follow, bool scaleSigil)
        {
            if (!Hero.LegacyAnim && Remap.TryGetValue(key, out var nk) && Library.Fx(nk)) key = nk;
            if (Size.TryGetValue(key, out var sz)) scale *= sz;
            var prefab = Library.Fx(key);
            if (!prefab) return null;
            // Sigil prefabs: particle colour is shader data, so never tint; authored at scale 1 except zones (radius / 4),
            // bursts and the per-enemy marks, crusts and freeze rings (sized by the caller)
            if (IsSigil(key, prefab)) { tint = default; if (!scaleSigil && !KeepScale.Contains(key) && !KeepScale.Contains(BaseOf(key))) scale = 1f; }
            return PlayInstance(key, prefab, pos, rot, Vector3.one * scale, life, tint, follow);
        }

        static GameObject PlayInstance(string key, GameObject prefab, Vector3 pos, Quaternion rot, Vector3 scale,
            float life, Color tint, Transform follow)
        {
            if (live.Count >= Budget) Recycle(0);
            GameObject go = null;
            if (free.TryGetValue(key, out var st)) while (st.Count > 0 && !go) go = st.Pop();
            if (!go)
            {
                go = Make(key, prefab);
            }
            // round 17 (owner: "the skills / auras at the feet should not rotate along with the character"): a followed effect
            // is no longer parented; FxFollow moves it to the target's position after every Update, keeping its own rotation
            go.transform.SetParent(Root, false);
            var ff = go.GetComponent<FxFollow>();
            if (follow)
            {
                if (!ff) ff = go.AddComponent<FxFollow>();
                ff.target = follow; ff.enabled = true;
                go.transform.SetPositionAndRotation(follow.position, rot);
                scale *= follow.lossyScale.x;   // as before, when the effect inherited the target's scale
            }
            else { if (ff) { ff.target = null; ff.enabled = false; } go.transform.SetPositionAndRotation(pos, rot); }
            go.transform.localScale = scale;
            if (contactMarks.TryGetValue(go, out var marks)) SeatMarks(go, marks);
            go.SetActive(true);
            var ps = go.GetComponentsInChildren<ParticleSystem>(true);
            foreach (var p in ps)
            {
                if (key == RimeWake) { var m = p.main; m.startLifetime = life; }
                if (tint.a > 0)
                {
                    var m = p.main;
                    m.startColor = new ParticleSystem.MinMaxGradient(new Color(tint.r, tint.g, tint.b, 1f));
                }
                p.Clear(true); p.Play(true);
            }
            live.Add(new Live { go = go, key = key, until = Time.time + life, ps = ps });
            return go;
        }

        public static GameObject Play(string key, Vector3 pos, float scale = 1f, float life = 2.5f) => Play(key, pos, Quaternion.identity, scale, life);

        static GameObject Make(string key, GameObject prefab)
        {
            Instantiated++;
            // built under an inactive holder so no pack script wakes up before it is stripped
            if (!staging) { var st = new GameObject("[FxStaging]"); st.SetActive(false); staging = st.transform; }
            var go = Object.Instantiate(prefab, staging);
            go.name = key;
            if (key == RimeWake) PrepareWake(go);
            foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true)) { var m = p.main; m.playOnAwake = false; m.stopAction = ParticleSystemStopAction.None; m.scalingMode = ParticleSystemScalingMode.Hierarchy; }
            foreach (var l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;
            foreach (var a in go.GetComponentsInChildren<AudioSource>(true)) a.enabled = false;
            // the packs' demo scripts move, collide, destroy or shake the camera (All In 1's "No AllIn1Shaker found" errors in
            // round 5); the pool, the missiles and our camera own all of that, so every script on a pooled effect is removed
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
            if (!Hero.LegacyAnim && Dim.TryGetValue(key, out var dim)) ApplyDim(go, dim);
            foreach (var r in go.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                var m = r.sharedMaterial;
                if (!m || !m.HasProperty(receiverTest) || m.GetFloat(receiverTest) != 4f) continue;
                if (!contactMarks.TryGetValue(go, out var marks)) contactMarks.Add(go, marks = new List<Renderer>());
                marks.Add(r);
            }
            go.transform.SetParent(Root, false);
            return go;
        }

        /// Creates n idle copies of an effect up front so the first uses in a fight cost nothing.
        public static void Prewarm(string key, int n)
        {
            var prefab = Library.Fx(key); if (!prefab) return;
            if (!free.TryGetValue(key, out var st)) free[key] = st = new Stack<GameObject>();
            for (int i = st.Count; i < n; i++) { var go = Make(key, prefab); go.SetActive(false); st.Push(go); }
        }

        /// Stops an effect early (zones, wards): it fades out naturally, then recycles.
        public static void Stop(GameObject go, float linger = 1f)
        {
            if (!go) return;
            foreach (var l in live)
                if (l.go == go) { foreach (var p in l.ps) if (p) p.Stop(true, ParticleSystemStopBehavior.StopEmitting); l.until = Mathf.Min(l.until, Time.time + linger); }
        }

        public static void Tick()
        {
            for (int i = live.Count - 1; i >= 0; i--)
                if (!live[i].go || Time.time >= live[i].until) Recycle(i);
        }

        static void Recycle(int i)
        {
            var l = live[i]; live.RemoveAt(i);
            if (!l.go) return;
            l.go.SetActive(false);
            var ff = l.go.GetComponent<FxFollow>(); if (ff) { ff.target = null; ff.enabled = false; }
            l.go.transform.SetParent(Root, false);
            if (!free.TryGetValue(l.key, out var st)) free[l.key] = st = new Stack<GameObject>();
            st.Push(l.go);
        }

        /// Scene change: drop everything (the pool root is not persistent).
        public static void Clear()
        {
            foreach (var l in live) if (l.go) Object.Destroy(l.go);
            live.Clear();
            foreach (var st in free.Values) foreach (var g in st) if (g) Object.Destroy(g);
            free.Clear();
            contactMarks.Clear();
            foreach (var material in wakeMaterials.Values) Object.Destroy(material);
            wakeMaterials.Clear();
        }
    }

    /// Round 17: keeps a pooled effect on its target's position (not its rotation), after the target has moved this frame.
    public class FxFollow : MonoBehaviour
    {
        public Transform target;
        void LateUpdate() { if (target && target.gameObject.activeInHierarchy) transform.position = target.position; }
    }
}
