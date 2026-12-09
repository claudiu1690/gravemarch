using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Gravemarch.Core
{
    /// Lane B (enemy variants, 2026-12-05, docs/briefs/demon_fields_and_roster.md B.2, B.3): the base of the six variant
    /// behaviours. Put the component on the variant's body prefab (beside or under its Enemy). It never edits Enemy or
    /// Horde: it reads the body each frame, notices a new life (Enemy.serial changes on every Setup, so pooled bodies
    /// reset), the death, and ticks in between. Tests drive Step(dt, now) by hand.
    public abstract class EnemyVariant : MonoBehaviour
    {
        protected Enemy e;
        int life = -1;
        bool deadSeen;

        /// Tests: where the hero stands (null = no hero). Live play reads Hero.I.
        internal static Func<Vector3?> HeroOverride;

        internal Enemy Body => e ? e : (e = GetComponentInParent<Enemy>());

        protected static bool TryHero(out Vector3 p)
        {
            if (HeroOverride != null) { var v = HeroOverride(); p = v ?? default; return v.HasValue; }
            var h = Hero.I;
            if (h && !h.Dead) { p = h.transform.position; return true; }
            p = default; return false;
        }

        protected static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }

        void Update() { if (Time.deltaTime > 0f) Step(Time.deltaTime, Time.time); }

        internal void Step(float dt, float now)
        {
            var b = Body;
            if (!b || b.kind == null) return;
            if (b.serial != life) { life = b.serial; deadSeen = false; OnLife(now); }
            if (b.Dead) { if (!deadSeen) { deadSeen = true; OnDeath(now); } OnDeadTick(dt, now); return; }
            OnTick(dt, now);
        }

        protected virtual void OnLife(float now) { }
        protected virtual void OnTick(float dt, float now) { }
        protected virtual void OnDeath(float now) { }
        protected virtual void OnDeadTick(float dt, float now) { }
    }

    /// Ticks what outlives its owner (the bell's haste on the soldiers, the pyre's fire patches). Live play: a hidden
    /// runner object; tests call Tick by hand.
    public static class VariantTicker
    {
        public static event Action<float, float> Ticks;
        static Runner runner;
        sealed class Runner : MonoBehaviour { void Update() { if (Time.deltaTime > 0f) Tick(Time.deltaTime, Time.time); } }
        internal static void Ensure()
        {
            if (runner || !Application.isPlaying) return;
            var host = new GameObject("VariantTicker") { hideFlags = HideFlags.HideInHierarchy };
            UnityEngine.Object.DontDestroyOnLoad(host);
            runner = host.AddComponent<Runner>();
        }
        public static void Tick(float dt, float now) => Ticks?.Invoke(dt, now);
    }

    /// Small helpers for the variants' own sounds and effects (prefabs straight from the owned packs, not Library keys).
    public static class VariantFx
    {
        static readonly Dictionary<GameObject, Stack<GameObject>> pool = new();
        static readonly List<(GameObject go, GameObject prefab, float until, Transform follow, Vector3 offset)> live = new();
        static Runner runner;
        public static int Played, Sounds;   // test counters

        sealed class Runner : MonoBehaviour
        {
            void LateUpdate()
            {
                float now = Time.time;
                for (int i = live.Count - 1; i >= 0; i--)
                {
                    var l = live[i];
                    if (!l.go) { live.RemoveAt(i); continue; }
                    if (l.follow && l.follow.gameObject.activeInHierarchy) l.go.transform.position = l.follow.position + l.offset;
                    if (now < l.until) continue;
                    live.RemoveAt(i);
                    l.go.SetActive(false);
                    if (!pool.TryGetValue(l.prefab, out var st)) pool[l.prefab] = st = new Stack<GameObject>();
                    st.Push(l.go);
                }
            }
        }

        /// Plays an effect prefab for `life` seconds; `follow` keeps it on a moving body (an offset from it).
        public static GameObject Play(GameObject prefab, Vector3 pos, Quaternion rot, float scale = 1f, float life = 2f, Transform follow = null)
        {
            if (!prefab) return null;
            Played++;
            if (!Application.isPlaying) return null;   // editor tests count the call only
            if (!runner) { var host = new GameObject("VariantFx") { hideFlags = HideFlags.HideInHierarchy }; UnityEngine.Object.DontDestroyOnLoad(host); runner = host.AddComponent<Runner>(); }
            GameObject go = null;
            if (pool.TryGetValue(prefab, out var st)) while (st.Count > 0 && !go) go = st.Pop();
            if (!go) go = UnityEngine.Object.Instantiate(prefab);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = Vector3.one * scale;
            go.SetActive(true);
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true)) { ps.Clear(true); ps.Play(true); }
            live.Add((go, prefab, Time.time + life, follow, follow ? pos - follow.position : Vector3.zero));
            return go;
        }

        static AudioSource[] voices;
        static int next;

        /// A one-shot on the game's SFX bus, quieter with distance from the hero (full within 8 m, silent past 30 m).
        public static void Sound(AudioClip clip, Vector3 at, float volume = 1f, float pitch = 1f)
        {
            if (!clip) return;
            Sounds++;
            if (!Application.isPlaying) return;
            var h = Hero.I;
            if (h) volume *= Mathf.Clamp01(1f - (Vector3.Distance(h.transform.position, at) - 8f) / 22f);
            if (volume <= 0.01f) return;
            if (voices == null)
            {
                var host = new GameObject("VariantSounds") { hideFlags = HideFlags.HideInHierarchy };
                UnityEngine.Object.DontDestroyOnLoad(host);
                AudioMixerGroup sfx = null;
                var bank = Resources.Load<GMSoundBank>("GMSoundBank");
                if (bank && bank.mixer) { var g = bank.mixer.FindMatchingGroups("Master/SFX"); if (g.Length > 0) sfx = g[0]; }
                voices = new AudioSource[6];
                for (int i = 0; i < voices.Length; i++)
                {
                    var s = host.AddComponent<AudioSource>();
                    s.playOnAwake = false; s.spatialBlend = 0f; s.outputAudioMixerGroup = sfx;
                    voices[i] = s;
                }
            }
            var v = voices[next = (next + 1) % voices.Length];
            v.pitch = pitch * UnityEngine.Random.Range(0.97f, 1.03f);
            v.PlayOneShot(clip, volume);
        }
    }
}
