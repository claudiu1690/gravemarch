using System;
using UnityEngine;

namespace Gravemarch.Core
{
    public partial class Horde
    {
        public const string ChillVisualPrefab = "chill_marker";
        public const string ChillFooting = "ice_footing", ChillChips = "freeze_chips", ChillBreath = "cold_breath";
        public const int ChillCellCount = 4, ChillBatchCapacity = 64;
        const int FreezeBurstLimit = 12;

        ChillParticleBatch[] rimeBatches;
        ChillParticleBatch footingBatch;
        ParticleSystem freezeChipSystem, coldBreathSystem;
        readonly System.Random chillRandom = new();
        int freezeBursts, chillArtState;

        public static string ChillCellName(int cell) => $"Chill_Crust_{cell + 1}";

        bool LoadChillArt()
        {
            if (chillArtState != 0) return chillArtState > 0;
            var source = Resources.Load<GameObject>(FxPool.RedesignResources + ChillVisualPrefab);
            if (source)
            {
                var art = Instantiate(source, transform);
                var rime = new ChillParticleBatch[ChillCellCount];
                for (int i = 0; i < rime.Length; ++i)
                {
                    if (!SystemAt(ChillCellName(i), out var system)) break;
                    rime[i] = new ChillParticleBatch(system);
                }
                if (rime[rime.Length - 1] != null && SystemAt(ChillFooting, out var footing)
                    && SystemAt(ChillChips, out freezeChipSystem) && SystemAt(ChillBreath, out coldBreathSystem))
                {
                    rimeBatches = rime;
                    footingBatch = new ChillParticleBatch(footing);
                    chillArtState = 1;
                    return true;
                }
                Destroy(art);

                bool SystemAt(string path, out ParticleSystem system)
                {
                    system = art.transform.Find(path)?.GetComponent<ParticleSystem>();
                    var renderer = system ? system.GetComponent<ParticleSystemRenderer>() : null;
                    if (!renderer || !renderer.sharedMaterial) return false;
                    system.Play(false);
                    return true;
                }
            }
            chillArtState = -1;
            Debug.LogError("[Chill] Missing or incomplete Resources/VfxRedesign/chill_marker. Run Gravemarch/VFX/Bake Chill Marker.");
            return false;
        }

        void BeginChillFrame() => freezeBursts = 0;

        void SubmitChillFrame()
        {
            if (rimeBatches == null) return;
            foreach (var batch in rimeBatches) batch.Submit();
            footingBatch.Submit();
        }

        internal void RimePatch(int cell, Vector3 pos, float yaw, float side, float erosion)
        {
            if (side <= 0f || !LoadChillArt()) return;
            rimeBatches[cell].Add(pos + Vector3.up * .04f, yaw, new Vector3(side, .72f, side),
                new Color(erosion, 1f, 1f, 1f));
        }

        internal void IceFooting(Vector3 pos, float yaw, float scale)
        {
            if (scale > 0f && LoadChillArt())
                footingBatch.Add(pos, yaw, Vector3.one * (.45f * scale), Color.white);
        }

        internal void FreezeChips(Vector3 chest)
        {
            if (freezeBursts >= FreezeBurstLimit || !LoadChillArt()) return;
            freezeBursts++;
            float yaw = ChillRange(0f, 360f);
            for (int i = 0; i < 5; i++)
            {
                var direction = Quaternion.Euler(ChillRange(-38f, -12f), yaw + i * 72f + ChillRange(-18f, 18f), 0f);
                freezeChipSystem.Emit(new ParticleSystem.EmitParams
                {
                    position = chest,
                    velocity = direction * Vector3.forward * ChillRange(1.5f, 3f),
                    startSize = ChillRange(.08f, .14f)
                }, 1);
            }
        }

        internal void ColdBreath(Vector3 head)
        {
            if (LoadChillArt())
                coldBreathSystem.Emit(new ParticleSystem.EmitParams { position = head, velocity = Vector3.up * .3f }, 1);
        }

        float ChillRange(float min, float max) => Mathf.Lerp(min, max, (float)chillRandom.NextDouble());

        // A world-space particle system batches each material and mesh. Unity's mesh-particle streams
        // supply the decal centre and vertex colour, including the erosion threshold, to GMFxGround.
        sealed class ChillParticleBatch
        {
            readonly ParticleSystem system;
            ParticleSystem.Particle[] particles;
            int count;
            internal int Visible { get; private set; }

            internal ChillParticleBatch(ParticleSystem system)
            {
                this.system = system;
                particles = new ParticleSystem.Particle[ChillBatchCapacity];
            }

            internal void Add(Vector3 position, float yaw, Vector3 size, Color colour)
            {
                if (count == particles.Length)
                {
                    Array.Resize(ref particles, count * 2);
                    var main = system.main;
                    main.maxParticles = particles.Length;
                }
                particles[count++] = new ParticleSystem.Particle
                {
                    position = position,
                    rotation3D = new Vector3(0f, yaw, 0f),
                    startSize3D = size,
                    startColor = colour,
                    startLifetime = 1f,
                    remainingLifetime = 1f
                };
            }

            internal void Submit()
            {
                if (count != 0 || Visible != 0) system.SetParticles(particles, count);
                Visible = count;
                count = 0;
            }
        }

#if GM_SANDBOX
        internal void RequireChillArt()
        {
            if (!LoadChillArt() || !Library.FrostSkin)
                throw new InvalidOperationException("Chill audition needs the baked chill_marker and the library FrostSkin material.");
        }

        internal int VisibleRimePatches
        {
            get
            {
                int count = 0;
                if (rimeBatches != null)
                    foreach (var batch in rimeBatches) count += batch.Visible;
                return count;
            }
        }

        internal int VisibleIceFootings => footingBatch?.Visible ?? 0;
#endif
    }
}
