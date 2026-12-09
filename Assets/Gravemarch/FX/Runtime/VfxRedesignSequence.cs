using System;
using UnityEngine;

namespace Gravemarch.FX
{
    // VFX redesign (2026-12-09)
    // Each wave takes a snapshot of the caster's position. World-space particles can
    // keep their own centre after the caster moves on to the next beat.
    public sealed class VfxRedesignSequence : MonoBehaviour
    {
        public enum Motion { Static, Ballistic, Orbit, Front, Inward, Spout }

        [Serializable]
        public sealed class Beat
        {
            public ParticleSystem system;
            public Motion motion;
            public int count = 1;
            public float delay, spread, inner, outer, endRadius, spin;
            public Vector2 height, speed, lift;
            public bool even, yaw;
            public float splashSizeVariation;

            [NonSerialized] internal int sent;
            [NonSerialized] internal Vector3 centre;
        }

        public Beat[] beats;
        public float lifetime;
        Transform follow, destination;
        Vector3 origin;
        float started;
        ParticleSystem.Particle[] particles;
        readonly System.Random random = new();

        internal void Begin(Vector3 at, Transform target, Transform hand)
        {
            started = Time.time;
            origin = at;
            follow = target;
            destination = hand;
            foreach (var beat in beats)
            {
                beat.sent = 0;
                beat.system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                beat.system.Play(false);
            }
            Advance(0f);
        }

        void LateUpdate()
        {
            if (Time.deltaTime > 0) Advance(Time.time - started);
        }

        void Advance(float elapsed)
        {
            foreach (var beat in beats)
            {
                float age = elapsed - beat.delay;
                if (age < 0f) continue;
                if (beat.sent == 0) beat.centre = follow && follow.gameObject.activeInHierarchy ? follow.position : origin;
                int owed = beat.spread > 0
                    ? Mathf.Min(beat.count, 1 + Mathf.FloorToInt(age * (beat.count - 1) / beat.spread))
                    : beat.count;
                while (beat.sent < owed) Emit(beat, beat.sent++);
                if (beat.system.particleCount > 0 && beat.motion is (Motion.Orbit or Motion.Front or Motion.Inward or Motion.Spout))
                    Move(beat);
            }
        }

        static Vector3 Direction(float radians) => new(Mathf.Cos(radians), 0f, Mathf.Sin(radians));
        float Range(Vector2 limits) => Mathf.Lerp(limits.x, limits.y, Random01);
        float Random01 => (float)random.NextDouble();

        void Emit(Beat beat, int index)
        {
            float angle = (beat.even ? index / (float)beat.count : Random01) * (2f * Mathf.PI);
            float radius = Mathf.Sqrt(Mathf.Lerp(beat.inner * beat.inner, beat.outer * beat.outer, Random01));
            Vector3 direction = Direction(angle);
            float height = Range(beat.height);
            float scale = transform.localScale.x;
            Vector3 point = beat.centre + (direction * radius + Vector3.up * height) * scale;
            var emit = new ParticleSystem.EmitParams { position = point, applyShapeToPosition = false };
            if (beat.motion == Motion.Ballistic)
                emit.velocity = (direction * Range(beat.speed) + Vector3.up * Range(beat.lift)) * scale;
            if (beat.yaw)
                emit.rotation3D = new Vector3(0, Random01 * 360f, 0);
            if (beat.splashSizeVariation > 0f)
            {
                var main = beat.system.main;
                float size = main.startSizeX.constant * Mathf.Lerp(1f - beat.splashSizeVariation, 1f, Random01);
                emit.startSize3D = new Vector3(size, main.startSizeY.constant, size);
            }
            // Store the polar coordinates in the seed for the analytic orbit/front. Unity's
            // own random lifetime, size, rotation, UV tile and spin still vary per particle.
            if (beat.motion is Motion.Orbit or Motion.Front)
            {
                uint a = (uint)(angle * (65535f / (2f * Mathf.PI)));
                uint h = (uint)(Mathf.InverseLerp(beat.height.x, beat.height.y, height) * 65534f) + 1;
                emit.randomSeed = (a << 16) | h;
            }
            beat.system.Emit(emit, 1);
        }

        void Move(Beat beat)
        {
            int capacity = beat.system.main.maxParticles;
            if (particles == null || particles.Length < capacity)
                particles = new ParticleSystem.Particle[capacity];
            int count = beat.system.GetParticles(particles);
            for (int i = 0; i < count; i++)
            {
                ref var p = ref particles[i];
                float time = p.startLifetime - p.remainingLifetime;
                if (beat.motion == Motion.Spout)
                {
                    p.position = new Vector3(p.position.x, beat.centre.y + beat.height.x +
                        p.GetCurrentSize3D(beat.system).y * .5f, p.position.z);
                    continue;
                }
                if (beat.motion == Motion.Inward)
                {
                    Vector3 target = destination ? destination.position :
                        (follow ? follow.position : origin) + Vector3.up * 1.25f;
                    Vector3 offset = target - p.position;
                    float step = beat.speed.x * Time.deltaTime;
                    if (offset.sqrMagnitude <= step * step) p.remainingLifetime = 0f;
                    else
                    {
                        // The renderer uses velocity to orient the streak. Simulation advances
                        // it on the next step, so no additional position step is applied here.
                        p.velocity = offset.normalized * beat.speed.x;
                    }
                    continue;
                }
                float a = (p.randomSeed >> 16) * (2f * Mathf.PI / 65535f) + time * beat.spin;
                float h = Mathf.Lerp(beat.height.x, beat.height.y, ((p.randomSeed & 65535) - 1) / 65534f);
                float travel = Mathf.Clamp01(time / (beat.motion == Motion.Front ? .28f : .25f));
                if (beat.motion == Motion.Front)
                {
                    float startSlope = beat.endRadius / (beat.endRadius - beat.outer);
                    float t2 = travel * travel;
                    travel = t2 * (3f - 2f * travel) + startSlope * travel * (1f - travel) * (1f - travel);
                }
                if (beat.motion == Motion.Orbit) h -= Mathf.Max(0f, .20f - p.remainingLifetime) * 3f;
                p.position = beat.centre + Direction(a) * Mathf.Lerp(beat.outer, beat.endRadius, travel) + Vector3.up * h;
            }
            beat.system.SetParticles(particles, count);
        }

        void OnDisable()
        {
            follow = null;
            destination = null;
        }
    }
}
