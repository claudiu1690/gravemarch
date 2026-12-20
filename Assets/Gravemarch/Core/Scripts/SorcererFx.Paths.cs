using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    internal static partial class SorcererFx
    {
        const int PathParticleBudget = 1500;
        static readonly List<ParticleSystem> pathParticles = new();
        static readonly List<ParticleSystem> boltParticles = new();
        static int pathParticleFrame = -1;
        static int pathParticleCount;

        internal static int CountPathParticles()
        {
            if (pathParticleFrame == Time.frameCount) return pathParticleCount;
            pathParticleFrame = Time.frameCount;
            pathParticleCount = 0;
            for (int i = pathParticles.Count - 1; i >= 0; i--)
            {
                var system = pathParticles[i];
                if (!system)
                {
                    pathParticles[i] = pathParticles[^1];
                    pathParticles.RemoveAt(pathParticles.Count - 1);
                }
                else pathParticleCount += system.particleCount;
            }
            return pathParticleCount;
        }

        internal static void TrackPathParticles(ParticleSystem system)
        {
            CountPathParticles();
            pathParticles.Add(system);
            pathParticleCount += system.particleCount;
        }

        static void ClearPathParticles()
        {
            pathParticles.Clear();
            boltParticles.Clear();
            missingPathKeys.Clear();
            pathParticleFrame = -1;
        }

        internal static GameObject PlayPath(string key, Vector3 position, Vector3 aim, bool first = false,
            float life = 0f, Transform parent = null, float multiplier = 1f, float density = 1f, float warmup = 0f,
            int boltLimit = 0, DomainRune boltRune = null)
        {
            var catalogue = SorcererCatalogue.Current;
            if (!catalogue) return null;
            if (!catalogue.byKey.TryGetValue(key, out var source) || !source.prefab)
            {
                if (missingPathKeys.Add(key)) Debug.LogWarning($"[SorcFx] Missing {key}");
                return null;
            }
            var effect = Object.Instantiate(source.prefab, catalogue.Staging);
            effect.name = key;
            effect.SetActive(false);
            catalogue.BindParticleMeshes(key, effect);
            effect.transform.SetParent(parent, false);
            effect.transform.SetPositionAndRotation(position, Face(aim) * source.prefab.transform.localRotation);
            effect.transform.localScale = source.prefab.transform.localScale * (multiplier * (first ? 1.25f : 1f));
            if (first && (key.StartsWith("hoarfrost.") || key.StartsWith("glacierheart.") ||
                key.StartsWith("witchmark.") || key.StartsWith("witchfall.") || key.StartsWith("spikes.sandbox.")))
                BrightenFrostHexPath(effect);
            // Each play starts with a fresh prefab instance, including unsocketed plays.
            // Setups (B1): only Staff Bolt plays carry a particle limit; a Domain setup inks their base layers.
            if (boltLimit > 0 && SetupBolt(key, out var setupInk)) TintBolt(effect, key, setupInk);
            else if (boltRune != null) TintBolt(effect, key, Palette(boltRune));
            effect.SetActive(true);
            var systems = effect.GetComponentsInChildren<ParticleSystem>(true);
            bool bakedEmitter = systems.Length == 1 && systems[0].transform.parent == effect.transform &&
                systems[0].gameObject.name is "Flash" or "Spray" or "Cloud" or "Core" or "Trail" or "Orbit" or "Pillar" or "Mark" or "Rain";
            PlayAuthored(systems);
            foreach (var system in systems)
            {
                if (!system.gameObject.activeInHierarchy || !system.GetComponent<ParticleSystemRenderer>().enabled) continue;
                if (bakedEmitter)
                {
                    int room = boltLimit > 0 ? BoltParticleRoom(boltLimit, system) : int.MaxValue;
                    StartPathEmitter(system, density, key == "redtide.a.pull" ? life : 0f, room);
                    if (boltLimit > 0) boltParticles.Add(system);
                }
                else if (warmup > 0f && system.isPlaying)
                {
                    system.Simulate(warmup, false, true, true);
                    system.Play(false);
                }
                TrackPathParticles(system);
            }
            if (life > 0f) Object.Destroy(effect, life);
            Played?.Invoke(key, effect);
            return effect;
        }

        static readonly HashSet<string> missingPathKeys = new();

        // A recursive Storm split can leave dozens of emitters alive after the
        // projectiles have landed. Reserve space for running trails and count
        // only the remaining particles once a trail stops emitting.
        static int BoltParticleRoom(int limit, ParticleSystem incoming)
        {
            int available = limit;
            bool primary = incoming.name is "Core" or "Flash";
            if (!primary) available -= 16;
            for (int i = boltParticles.Count - 1; i >= 0; i--)
            {
                var system = boltParticles[i];
                if (!system)
                {
                    boltParticles.RemoveAt(i);
                    continue;
                }
                available -= system.main.loop && system.emission.enabled ? system.main.maxParticles : system.particleCount;
            }
            return Mathf.Max(0, available);
        }

        static void StartPathEmitter(ParticleSystem system, float density, float flightLife, int room)
        {
            var emission = system.emission;
            var main = system.main;
            if (room == 0)
            {
                emission.enabled = false;
                return;
            }
            if (main.loop)
            {
                if (room < main.maxParticles) main.maxParticles = room;
                emission.rateOverTimeMultiplier *= density;
                if (system.name == "Core") system.Emit(1);
                return;
            }
            if (flightLife > 0f)
            {
                main.startLifetime = flightLife;
                main.startSpeed = 13.5f;
            }
            if (emission.burstCount == 0) return;
            int count = Mathf.RoundToInt(emission.GetBurst(0).count.constant);
            bool mesh = system.GetComponent<ParticleSystemRenderer>().renderMode == ParticleSystemRenderMode.Mesh;
            if (!mesh && system.name is "Spray" or "Cloud")
            {
                int live = CountPathParticles();
                if (live + count > PathParticleBudget && (system.name == "Spray" || live >= PathParticleBudget))
                    density *= .5f;
            }
            emission.enabled = false;
            int request = Mathf.Min(room, Mathf.Max(1, Mathf.RoundToInt(count * density)));
            if (request > main.maxParticles) main.maxParticles = request;
            system.Emit(request);
        }

        internal static void LeavePathTrail(GameObject trail, float life = .75f)
        {
            if (!trail) return;
            trail.transform.SetParent(null, true);

            foreach (var ribbon in trail.GetComponentsInChildren<TrailRenderer>()) ribbon.emitting = false;
            foreach (var system in trail.GetComponentsInChildren<ParticleSystem>())
            {
                var emission = system.emission;
                emission.enabled = false;
                system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
            Object.Destroy(trail, life);
        }

        internal static void MeshSpray(string key, Vector3 at, Mesh[] meshes, Material finish, int count,
            float low, float high, float gravity = 2f, Vector3 direction = default, float life = .55f)
        {
            if (meshes == null || meshes.Length == 0 || !meshes[0] || !finish) return;
            var root = new GameObject(key + " mesh spray");
            root.transform.position = at;
            var system = root.AddComponent<ParticleSystem>();
            system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = main.loop = false;
            main.startLifetime = life;
            main.startSpeed = 0f;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count;
            main.startRotation3D = true;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var drag = system.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.limit = 20f;
            drag.drag = .8f;
            var rotation = system.rotationOverLifetime;
            rotation.enabled = true;
            rotation.separateAxes = true;
            rotation.x = rotation.y = rotation.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
            var renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.SetMeshes(meshes);
            renderer.sharedMaterial = finish;
            float size = 0f;
            foreach (var mesh in meshes)
                if (mesh) size = Mathf.Max(size, mesh.bounds.size.magnitude);
            for (int i = 0; i < count; i++)
            {
                var radial = Quaternion.Euler(0, i * 137.5f, 0) * Vector3.forward;
                var aim = (radial + Vector3.up * Random.Range(.23f, .8f) + direction).normalized;
                system.Emit(new ParticleSystem.EmitParams
                {
                    position = at,
                    velocity = aim * Random.Range(low, high),
                    startSize = Random.Range(.15f, .40f) / Mathf.Max(.001f, size),
                    rotation3D = Random.rotation.eulerAngles
                }, 1);
            }
            TrackPathParticles(system);
            Signal(key, root);
            Object.Destroy(root, life + .05f);
        }

        static void SetPathOpacity(Renderer[] renderers, MaterialPropertyBlock block, float opacity)
        {
            foreach (var renderer in renderers)
            {
                if (!renderer || !renderer.enabled) continue;
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var material = materials[i];
                    if (!material) continue;
                    block.Clear();
                    renderer.GetPropertyBlock(block, i);
                    if (material.HasFloat("_Alpha")) block.SetFloat("_Alpha", material.GetFloat("_Alpha") * opacity);
                    else
                    {
                        foreach (string key in PathColorProperties)
                        {
                            if (material.HasColor(key))
                            {
                                var color = block.HasColor(key) ? block.GetColor(key) : material.GetColor(key);
                                color.a = material.GetColor(key).a * opacity;
                                block.SetColor(key, color);
                            }
                            else if (material.HasVector(key))
                            {
                                var tint = block.HasVector(key) ? block.GetVector(key) : material.GetVector(key);
                                tint.w = material.GetVector(key).w * opacity;
                                block.SetVector(key, tint);
                            }
                        }
                    }
                    renderer.SetPropertyBlock(block, i);
                }
            }
        }

        internal static readonly string[] PathColorProperties = { "_BaseColor", "_Color", "_TintColor", "_MainColor", "_Color_Tint" };

        internal static void TintStaffFlame(GameObject effect, Color tone)
        {
            var values = new MaterialPropertyBlock();
            foreach (var renderer in effect.GetComponentsInChildren<ParticleSystemRenderer>())
            {
                var material = renderer.sharedMaterial;
                if (!renderer.enabled || !material) continue;
                values.Clear();
                foreach (var property in PathColorProperties)
                {
                    if (!material.HasColor(property)) continue;
                    var source = material.GetColor(property);
                    var tint = tone * Mathf.Max(1f, source.maxColorComponent);
                    tint.a = source.a;
                    values.SetColor(property, tint);
                }
                renderer.SetPropertyBlock(values);
            }
        }

    }
}
