// Owner: stream B (Deeds + Setups, round B2, 18 Dec). The Bone setups' plates, seen as a small Bone storm whirling round
// the hero (rework 4, 18 Dec: the owner rejected the four big circling props, "use what the bone storm is using").
// Looks only: Setups.Bones.cs keeps the count and the rules and calls SetupFx.BoneGrown / BoneBroken / BonesCleared,
// which land here.
//   The art: the Bone storm Sigil's own particle layers, cloned from Resources/VfxRedesign/lord_bone (bones_0, skulls_0,
//     splinters_0, wall_0, eruption, clatter, grit_0): the same Dark Fortress bones and skulls, BoneStorm_Bone / _Skull
//     materials, BoneStorm_Streak trails, ivory splinters, BoneStorm_Dust wall, spin rates. Nothing re-tinted, no glow.
//   The whirl: the bones orbit the hero 1.15 m out to 1.45 m (1 plate) .. 1.75 m (4 plates), 0.3-2.2 m high, about
//     one turn in 1.8 s. Each plate adds 10 bones (streak trails), 1 skull, 5 splinters, and the dust wall gets
//     fuller (4, 7, 10, 13 puffs, fainter at 1). Bones live about 3 s and are replaced as they fade, so it keeps going.
//   Grow: the new plate's bones and skull spiral up from the feet into the ring (0.45 s), with a puff of grit.
//   Break: on the side nearest the blow, one plate's worth of bones, skull, splinters and dust snaps out; a short
//     local burst of chips clattering to the ground, a few bones tumbling down and grit, all within about a metre.
//     Nothing leaves the hero toward a foe.
//   Cleared: the storm pulls in and down and is gone in about half a second.
//   Held: one plain GameObject per hero owned by this view, outside FxPool. About 77 live particles at 4 plates.
// All numbers marked (P) are start values set by eye in the sandbox.
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Gravemarch.Core
{
    internal sealed class BonePlatesView : MonoBehaviour
    {
        // ---------------------------------------------------------------- start values (P)

        internal const int Max = 4;
        /// What one plate adds to the whirl.
        const int BonesPer = 10, SkullsPer = 1, SplintersPer = 5;
        /// Dust puffs in the wall, and its strength against the Sigil's wall, by plates held (0..4).
        static readonly int[] DustAt = { 0, 4, 7, 10, 13 };
        static readonly float[] DustStrength = { 0f, .6f, .85f, 1.1f, 1.35f };
        /// The band: inner edge, and the outer edge at no plates plus a step per plate (metres from the hero).
        const float Inner = 1.15f, OuterBase = 1.35f, OuterStep = .1f;
        /// Turn rates (radians a second, all the same way round).
        const float BoneSpin = 3.4f, SkullSpin = 3.0f, SplinterSpin = 3.8f, DustSpin = 2.7f;
        /// Orbit lifetimes (seconds): long enough to read as a steady whirl, short enough to keep it moving.
        static readonly Vector2 OrbitLife = new(2.4f, 3.4f);
        /// The bones' streak length in seconds (the Sigil's .16 of about 1.9 s).
        const float StreakSeconds = .3f;
        const float Rise = .45f, Collapse = .35f, CloseAfter = .6f;
        const int ClatterAtBreak = 10, KnockAtBreak = 3, GritAtBreak = 12, GritAtGrow = 8;

        /// Sandbox (lead check, Alt+L): the old soot edge. The storm has none; kept so the sandbox key still compiles.
        internal static bool SootEdge = true;

        // ---------------------------------------------------------------- the seams (SetupFx calls these)

        static readonly Dictionary<Hero, BonePlatesView> views = new();

        /// Loads the Bone storm prefab (battle start of a Bone setup), so the first plate costs nothing.
        internal static bool Prewarm() => Art();

        /// Plates held now on this hero (the sandbox reads it for its keys).
        internal static int Held(Hero hero) => hero && views.TryGetValue(hero, out var view) && view ? view.plates : 0;

        /// The storm now holds `count` plates: new ones rise into it, extra ones go quietly.
        internal static void Grown(Hero hero, int count)
        {
            count = Mathf.Clamp(count, 0, Max);
            var view = For(hero, count > 0);
            if (view) view.Sync(count, true);
        }

        /// A foe's blow broke plates down to `count`; from = the attacker or projectile.
        internal static void Broken(Hero hero, int count, Vector3 from)
        {
            var view = For(hero, false);
            if (!view) return;
            count = Mathf.Clamp(count, 0, Max);
            while (view.plates > count) view.Break(from);
            if (view.plates < count) view.Sync(count, false);
        }

        /// Battle end or the hero fell: the storm collapses.
        internal static void Cleared(Hero hero)
        {
            if (hero && views.TryGetValue(hero, out var view) && view) view.Close(false);
        }

        /// Every hero's storm goes at once (battle start, the sandbox showroom closing).
        internal static void ClearAll()
        {
            foreach (var view in new List<BonePlatesView>(views.Values))
                if (view) view.Close(true);
            views.Clear();
        }

        static BonePlatesView For(Hero hero, bool create)
        {
            if (!hero) return null;
            if (views.TryGetValue(hero, out var view) && view) return view;
            views.Remove(hero);
            if (!create || !Art()) return null;
            var go = new GameObject("[Bone plates] " + hero.name);
            view = go.AddComponent<BonePlatesView>();
            view.hero = hero;
            view.feet = hero.transform.position;
            view.Build();
            views[hero] = view;
            return view;
        }

        // ---------------------------------------------------------------- owned art: the Bone storm Sigil's layers

        static bool artTried, artReady;
        static GameObject bonesArt, skullsArt, splintersArt, wallArt, knockArt, clatterArt, gritArt;

        static bool Art()
        {
            if (artTried) return artReady;
            artTried = true;
            var storm = Resources.Load<GameObject>(FxPool.RedesignResources + "lord_bone");
            if (!storm)
            {
                Debug.LogError("[Bones] no Bone storm: Resources/" + FxPool.RedesignResources + "lord_bone is missing.");
                return false;
            }
            bonesArt = Find(storm, "bones_0");
            skullsArt = Find(storm, "skulls_0");
            splintersArt = Find(storm, "splinters_0");
            wallArt = Find(storm, "wall_0");
            knockArt = Find(storm, "eruption");
            clatterArt = Find(storm, "clatter");
            gritArt = Find(storm, "grit_0");
            artReady = bonesArt;
            if (!artReady) Debug.LogError("[Bones] lord_bone has no bones_0 layer: no Bone plates.");
            else if (!skullsArt || !splintersArt || !wallArt || !knockArt || !clatterArt || !gritArt)
                Debug.LogWarning("[Bones] lord_bone is missing a layer (skulls/splinters/wall/eruption/clatter/grit): drawn without it.");
            return artReady;
        }

        static GameObject Find(GameObject root, string name)
        {
            var part = root.transform.Find(name);
            return part && part.GetComponent<ParticleSystem>() ? part.gameObject : null;
        }

        // ---------------------------------------------------------------- the layers

        /// One orbiting layer: a clone of a Sigil layer whose particles this view places on the ring every frame.
        sealed class Orbit
        {
            internal ParticleSystem ps;
            internal float spin;
            internal Vector2 height;
            internal int perPlate;
            internal int[] table;
            internal int target;
            internal ParticleSystem.Particle[] buffer;
            internal int Target(int plates) => table != null ? table[plates] : perPlate * plates;
        }

        Hero hero;
        int plates;
        Vector3 feet;
        float band = OuterBase + OuterStep, collapse;
        bool closing;
        float closeAt;
        Orbit bones, skulls, splinters, dust;
        readonly List<Orbit> orbits = new();
        ParticleSystem knock, clatter, grit;
        GradientAlphaKey[] dustAlpha;
        GradientColorKey[] dustColour;

        void Build()
        {
            int bonesMax = Max * BonesPer + 6;
            bones = Layer(bonesArt, "Bone storm bones", bonesMax, BoneSpin, new Vector2(.3f, 2.2f), BonesPer, null, true);
            if (bones != null)
            {
                // The Sigil's streaks, kept to the same length in seconds on the longer-lived bones.
                var trails = bones.ps.trails;
                if (trails.enabled) trails.lifetime = StreakSeconds / ((OrbitLife.x + OrbitLife.y) * .5f);
            }
            skulls = Layer(skullsArt, "Bone storm skulls", Max * SkullsPer + 2, SkullSpin, new Vector2(.8f, 2.0f), SkullsPer, null, true);
            splinters = Layer(splintersArt, "Bone storm splinters", Max * SplintersPer + 4, SplinterSpin, new Vector2(.2f, 2.2f),
                SplintersPer, null, true);
            dust = Layer(wallArt, "Bone storm dust", DustAt[Max] + 3, DustSpin, new Vector2(.4f, 1.6f), 0, DustAt, false);
            if (dust != null)
            {
                var main = dust.ps.main;
                main.startSize = new ParticleSystem.MinMaxCurve(1.0f, 1.6f);
                var colour = dust.ps.colorOverLifetime;
                var gradient = colour.color.gradient;
                if (colour.enabled && gradient != null)
                {
                    dustAlpha = gradient.alphaKeys;
                    dustColour = gradient.colorKeys;
                }
            }
            knock = Burst(knockArt, "Bone storm knock", 12, new Vector2(.7f, .9f));
            clatter = Burst(clatterArt, "Bone storm clatter", 24, new Vector2(.6f, .9f));
            grit = Burst(gritArt, "Bone storm grit", 28, null);
            Apply();
        }

        Orbit Layer(GameObject art, string name, int max, float spin, Vector2 height, int perPlate, int[] table, bool orbitLife)
        {
            var ps = Clone(art, name, max);
            if (!ps) return null;
            var main = ps.main;
            main.gravityModifier = 0f;
            if (orbitLife)
            {
                main.startLifetime = new ParticleSystem.MinMaxCurve(OrbitLife.x, OrbitLife.y);
                // Grow in, hold, shrink out: no bone pops into the whirl at full size.
                var size = ps.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0f), new Keyframe(.08f, 1f), new Keyframe(.9f, 1f), new Keyframe(1f, 0f)));
            }
            var orbit = new Orbit { ps = ps, spin = spin, height = height, perPlate = perPlate, table = table };
            orbits.Add(orbit);
            return orbit;
        }

        ParticleSystem Burst(GameObject art, string name, int max, Vector2? life)
        {
            var ps = Clone(art, name, max);
            if (ps && life.HasValue)
            {
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(life.Value.x, life.Value.y);
            }
            return ps;
        }

        ParticleSystem Clone(GameObject art, string name, int max)
        {
            if (!art) return null;
            var go = Instantiate(art, transform, false);
            go.name = name;
            var ps = go.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;              // never stops: the view emits every particle itself (emission stays off)
            main.playOnAwake = false;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var emission = ps.emission;
            emission.enabled = false;
            ps.Play(false);
            return ps;
        }

        /// The targets and the dust's strength for the plates held now.
        void Apply()
        {
            foreach (var orbit in orbits) orbit.target = orbit.Target(plates);
            if (dust == null || dustAlpha == null) return;
            float strength = DustStrength[plates];
            var keys = new GradientAlphaKey[dustAlpha.Length];
            for (int i = 0; i < keys.Length; i++) keys[i] = new GradientAlphaKey(Mathf.Clamp01(dustAlpha[i].alpha * strength), dustAlpha[i].time);
            var gradient = new Gradient();
            gradient.SetKeys(dustColour, keys);
            var colour = dust.ps.colorOverLifetime;
            colour.color = gradient;
        }

        // ---------------------------------------------------------------- one particle on the ring

        // Each orbiting particle carries its place in its random seed: angle (12 bits), height (9), radius (9), a rise
        // flag, and a set low bit so the seed is never zero.
        static uint Seed(bool rise) =>
            ((uint)(Random.value * 4095f) << 20) | ((uint)(Random.value * 511f) << 11) | ((uint)(Random.value * 511f) << 2) |
            (rise ? 2u : 0u) | 1u;

        static float Angle(uint seed) => (seed >> 20) / 4095f * (2f * Mathf.PI);
        static float Height01(uint seed) => ((seed >> 11) & 511u) / 511f;
        static float Radius01(uint seed) => ((seed >> 2) & 511u) / 511f;
        static bool Rises(uint seed) => (seed & 2u) != 0;

        float AngleNow(Orbit orbit, uint seed, float age) => Angle(seed) + age * orbit.spin;

        Vector3 Where(Orbit orbit, uint seed, float age, float remaining)
        {
            float a = AngleNow(orbit, seed, age);
            float r = Mathf.Lerp(Inner, band, Radius01(seed));
            float h = Mathf.Lerp(orbit.height.x, orbit.height.y, Height01(seed));
            if (Rises(seed) && age < Rise)
            {
                // Up from the feet in a tight spiral, easing out into its place on the ring.
                float t = age / Rise, ease = 1f - (1f - t) * (1f - t) * (1f - t);
                r = Mathf.Lerp(.3f, r, ease);
                h = Mathf.Lerp(.05f, h, ease);
            }
            // The Sigil's drop: a bone falls out of the whirl in its last moment.
            h -= Mathf.Max(0f, .2f - remaining) * 3f;
            if (collapse > 0f)
            {
                r *= 1f - .85f * collapse;
                h *= 1f - .8f * collapse;
            }
            return feet + new Vector3(Mathf.Cos(a) * r, Mathf.Max(.02f, h), Mathf.Sin(a) * r);
        }

        void Emit(Orbit orbit, bool rise, float life = -1f)
        {
            uint seed = Seed(rise);
            var emit = new ParticleSystem.EmitParams
            {
                position = Where(orbit, seed, 0f, 10f),
                applyShapeToPosition = false,
                velocity = Vector3.zero,
                randomSeed = seed
            };
            if (life > 0f) emit.startLifetime = life;
            orbit.ps.Emit(emit, 1);
        }

        // ---------------------------------------------------------------- grow, break, close

        void Sync(int count, bool arrive)
        {
            if (closing) return;
            if (count < plates)
            {
                // Quietly: a plate's worth fades from random places.
                for (int p = plates; p > count; p--)
                    foreach (var orbit in orbits) Thin(orbit, orbit.Target(p) - orbit.Target(p - 1), null);
                plates = count;
                Apply();
                return;
            }
            for (int p = plates; p < count; p++)
            {
                if (!arrive) continue;
                // The new plate's bones, skull and splinters spiral up from the feet; their lives are spread so they
                // do not all fade together later.
                foreach (var orbit in new[] { bones, skulls, splinters })
                {
                    if (orbit == null) continue;
                    for (int i = 0; i < orbit.perPlate; i++) Emit(orbit, true, Random.Range(Rise + 1.2f, OrbitLife.y));
                }
                if (grit)
                    for (int i = 0; i < GritAtGrow; i++)
                    {
                        var out_ = Flat(Random.insideUnitCircle);
                        Throw(grit, feet + out_ * .25f + Vector3.up * .05f, out_ * Random.Range(.4f, 1f) + Vector3.up * Random.Range(2f, 3.5f));
                    }
            }
            if (arrive && count > plates) GMAudio.Play("hit.bone", feet, -9f);
            plates = count;
            Apply();
        }

        void Break(Vector3 from)
        {
            if (plates <= 0) return;
            var lens = CameraRig.I && CameraRig.I.cam ? CameraRig.I.cam : Camera.main;
            // No attacker known: the side nearest the camera, so the break is seen.
            if (from == Vector3.zero) from = feet - (lens ? Flat(lens.transform.forward) : Vector3.forward) * 3f;
            var side = Flat(from - feet);
            if (side == Vector3.zero) side = Vector3.forward;
            foreach (var orbit in orbits) Thin(orbit, orbit.Target(plates) - orbit.Target(plates - 1), side);
            plates--;
            Apply();

            // A short local burst on that side: chips clatter to the ground, a few bones tumble down, grit.
            var at = feet + side * ((Inner + band) * .5f) + Vector3.up * 1.2f;
            var along = Vector3.Cross(Vector3.up, side);
            if (clatter)
                for (int i = 0; i < ClatterAtBreak; i++)
                    Throw(clatter, at + Random.insideUnitSphere * .25f,
                        along * Random.Range(-1.4f, 1.4f) + side * Random.Range(0f, .7f) + Vector3.up * Random.Range(1.2f, 2.4f));
            if (knock)
                for (int i = 0; i < KnockAtBreak; i++)
                    Throw(knock, at + Random.insideUnitSphere * .2f,
                        along * Random.Range(-.8f, .8f) + side * Random.Range(.1f, .5f) + Vector3.up * Random.Range(.8f, 1.8f));
            if (grit)
                for (int i = 0; i < GritAtBreak; i++)
                    Throw(grit, at + Random.insideUnitSphere * .3f,
                        along * Random.Range(-1.5f, 1.5f) + side * Random.Range(0f, .8f) + Vector3.up * Random.Range(1f, 3f));
            GMAudio.Play("hit.bone", at);
        }

        static void Throw(ParticleSystem ps, Vector3 at, Vector3 velocity)
        {
            var emit = new ParticleSystem.EmitParams { position = at, velocity = velocity, applyShapeToPosition = false };
            ps.Emit(emit, 1);
        }

        static readonly List<(float score, int index)> picks = new();

        /// Ends `count` particles of a layer: those nearest `side` (a break), or random ones (a quiet loss).
        void Thin(Orbit orbit, int count, Vector3? side)
        {
            if (orbit == null || count <= 0) return;
            int n = orbit.ps.particleCount;
            if (n == 0) return;
            Buffer(orbit);
            n = orbit.ps.GetParticles(orbit.buffer);
            picks.Clear();
            for (int i = 0; i < n; i++)
            {
                ref var p = ref orbit.buffer[i];
                if (p.remainingLifetime < .25f) continue;   // already going (an earlier break this frame)
                float score;
                if (side.HasValue)
                {
                    float a = AngleNow(orbit, p.randomSeed, p.startLifetime - p.remainingLifetime);
                    score = -(Mathf.Cos(a) * side.Value.x + Mathf.Sin(a) * side.Value.z);
                }
                else score = Random.value;
                picks.Add((score, i));
            }
            picks.Sort((x, y) => x.score.CompareTo(y.score));
            for (int k = 0; k < count && k < picks.Count; k++)
                orbit.buffer[picks[k].index].remainingLifetime = side.HasValue ? Random.Range(.06f, .14f) : Random.Range(.2f, .35f);
            orbit.ps.SetParticles(orbit.buffer, n);
        }

        void Close(bool instant)
        {
            if ((object)hero != null && views.TryGetValue(hero, out var view) && view == this) views.Remove(hero);
            if (instant) { Destroy(gameObject); return; }
            if (closing) return;
            closing = true;
            closeAt = Time.time;
            foreach (var orbit in orbits)
            {
                int n = orbit.ps.particleCount;
                if (n == 0) continue;
                Buffer(orbit);
                n = orbit.ps.GetParticles(orbit.buffer);
                for (int i = 0; i < n; i++)
                    orbit.buffer[i].remainingLifetime = Mathf.Min(orbit.buffer[i].remainingLifetime, Random.Range(.25f, .4f));
                orbit.ps.SetParticles(orbit.buffer, n);
            }
            Destroy(gameObject, CloseAfter);
        }

        void OnDestroy()
        {
            if ((object)hero != null && views.TryGetValue(hero, out var view) && view == this) views.Remove(hero);
        }

        static bool Gone(FlowState flow) =>
            flow is FlowState.Title or FlowState.ConquestMap or FlowState.Result or FlowState.ChooseHero;

        static Vector3 Flat(Vector3 v)
        {
            v = Vector3.ProjectOnPlane(v, Vector3.up);
            return v.sqrMagnitude > .0001f ? v.normalized : Vector3.zero;
        }

        static Vector3 Flat(Vector2 v) => v.sqrMagnitude > .0001f ? new Vector3(v.x, 0f, v.y).normalized : Vector3.forward;

        static void Buffer(Orbit orbit)
        {
            int capacity = orbit.ps.main.maxParticles;
            if (orbit.buffer == null || orbit.buffer.Length < capacity) orbit.buffer = new ParticleSystem.Particle[capacity];
        }

        // ---------------------------------------------------------------- motion

        void LateUpdate()
        {
            if (!closing)
            {
                if (!hero) { Close(true); return; }
                if (Gone(GameState.Flow)) { Close(true); return; }
                if (hero.Dead) Close(false);
                else feet = hero.transform.position;
            }
            float dt = Time.deltaTime;
            band = Mathf.Lerp(band, OuterBase + OuterStep * Mathf.Max(1, plates), 1f - Mathf.Exp(-4f * dt));
            collapse = closing ? Mathf.Clamp01((Time.time - closeAt) / Collapse) : 0f;

            foreach (var orbit in orbits)
            {
                // Keep the whirl topped up as bones fade (their lives are spread, so it never pulses).
                if (!closing)
                {
                    int owed = orbit.target - orbit.ps.particleCount;
                    for (int i = 0; i < owed; i++) Emit(orbit, false);
                }
                int n = orbit.ps.particleCount;
                if (n == 0) continue;
                Buffer(orbit);
                n = orbit.ps.GetParticles(orbit.buffer);
                for (int i = 0; i < n; i++)
                {
                    ref var p = ref orbit.buffer[i];
                    p.position = Where(orbit, p.randomSeed, p.startLifetime - p.remainingLifetime, p.remainingLifetime);
                }
                orbit.ps.SetParticles(orbit.buffer, n);
            }
        }
    }
}
