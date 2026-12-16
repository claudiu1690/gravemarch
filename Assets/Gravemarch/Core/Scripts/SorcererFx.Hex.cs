using System.Collections;
using UnityEngine;

namespace Gravemarch.Core
{
    internal static partial class SorcererFx
    {
        internal static GameObject PlayWitchmarkBrand(Vector3 position, Transform foe, float scale, bool first, float density)
        {
            var brand = PlayPath("witchmark.base.orbit", position, Vector3.forward, first, parent: foe,
                multiplier: scale, density: density);
            if (brand) Signal("witchmark.hit", brand);
            return brand;
        }

        internal static void PlayWitchfallBolt(Vector3 position, bool extra, float life)
        {
            float scale = extra ? .75f : 1f;
            var strike = PlayPath("witchfall.strike", position, Vector3.forward, life: life, multiplier: scale);
            if (!strike) return;
            var particles = strike.GetComponentInChildren<ParticleSystemRenderer>();
            if (!particles) return;
            var main = particles.GetComponent<ParticleSystem>();
            main.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            particles.enabled = false;
            var bolt = strike.AddComponent<LineRenderer>();
            bolt.sharedMaterial = particles.sharedMaterial;
            bolt.textureMode = LineTextureMode.Stretch;
            bolt.useWorldSpace = false;
            bolt.startWidth = .30f * scale;
            bolt.endWidth = .12f * scale;
            bolt.positionCount = 8;
            for (int i = 0; i < bolt.positionCount; i++)
            {
                float t = (float)i / (bolt.positionCount - 1);
                var zig = i == 0 ? Vector3.zero : new Vector3(Random.Range(-.65f, .65f), 0f, Random.Range(-.45f, .45f));
                bolt.SetPosition(i, Vector3.up * (9f * t) + zig);
            }
        }

        const float WitchfallRuneLife = 1.5f;

        internal static IEnumerator PersistWitchfallRune(GameObject rune, Vector3 position)
        {
            rune.transform.position = position;
            var layers = rune.GetComponentsInChildren<Renderer>();
            var block = new MaterialPropertyBlock();
            for (float t = 0; t < WitchfallRuneLife && rune; t += Time.deltaTime)
            {
                rune.transform.Rotate(Vector3.up, 48f * Time.deltaTime, Space.World);
                SetPathOpacity(layers, block, 1f - Mathf.InverseLerp(.85f, WitchfallRuneLife, t));
                yield return null;
            }
        }

        internal static GameObject PlayWitchfallTell(Vector3 position, float tellTime)
        {
            var mark = PlayPath("witchfall.base.mark", position, Vector3.forward, life: tellTime + WitchfallRuneLife);
            if (mark) Signal("witchfall.mark", mark);
            return mark;
        }

        internal static IEnumerator TurnWitchfallScorch(GameObject scorch)
        {
            while (scorch)
            {
                scorch.transform.Rotate(Vector3.up, 48f * Time.deltaTime, Space.World);
                yield return null;
            }
        }

        static void StartHex(string key, GameObject go)
        {
            if (key is "witchmark.dart" or "witchmark.chip" or "witchmark.wake")
            {
                var ps = go.GetComponent<ParticleSystem>();
                ps.Play(false);
                ps.Emit(1);
                if (key == "witchmark.dart")
                {
                    // Two sizes of the pack's soft glow mask give a dense centre and a halo.
                    ps.Emit(new ParticleSystem.EmitParams { startSize = .82f,
                        startColor = Color.Lerp(Spell.body,Spell.edge,.45f) },1);
                }
            }
            if (key == "witchfall.strike")
            {
                // Start the two authored t=0 bolts now. Legacy prefabs can import
                // their old burst probability as zero. Preserve the burst count.
                var strike=go.GetComponent<ParticleSystem>();
                if (strike && strike.emission.burstCount > 0)
                {
                    strike.Simulate(1f/120,false,true,false);
                    if (strike.particleCount==0) strike.Emit(Mathf.RoundToInt(strike.emission.GetBurst(0).count.Evaluate(0)));
                    strike.Play(false);
                }
            }
        }

        static void AddHexDetail(Transform root)
        {
            var orbit = new GameObject("Seeker orbit").transform;
            orbit.SetParent(root,false);
            orbit.localRotation = Quaternion.Euler(28,0,0);
            for (int i=0;i<3;i++)
            {
                float angle=i*2*Mathf.PI/3;
                var seat = new Vector3(.54f*Mathf.Cos(angle),.47f*Mathf.Sin(angle),-.08f);
                Play("witchmark.chip",orbit.TransformPoint(seat),root.forward,parent:orbit);
            }
            Play("witchmark.wake",root.position-root.forward*.18f,root.forward,parent:root);
        }

        static void FitHex(string key, ParticleSystem ps, ParticleSystemRenderer r, ParticleSystem.MainModule main)
        {
            if (key is "witchmark.dart" or "witchmark.chip" or "witchmark.wake")
            {
                // Emit once at the seat. The impact and debris prefabs otherwise
                // shrink, scatter and fade their particles during the approach.
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.startSpeed = 0;
                main.gravityModifier = 0;
                main.maxParticles = key == "witchmark.dart" ? 2 : 1;
                main.startLifetime = key == "witchmark.wake" ? 2f : float.PositiveInfinity;
                main.startDelay = 0;
                main.startSize3D = false;
                main.startSize = 1.5f;
                main.startColor = Spell.body;
                var emission = ps.emission; emission.enabled = false;
                var growth = ps.sizeOverLifetime; growth.enabled = false;
                var colour = ps.colorOverLifetime; colour.enabled = false;
                var noise = ps.noise; noise.enabled = false;
                var collision = ps.collision; collision.enabled = false;
                var shape = ps.shape; shape.enabled = false;
                var velocity = ps.velocityOverLifetime; velocity.enabled = false;
                var events = ps.subEmitters; events.enabled = false;
                if (key == "witchmark.chip" && r && r.mesh)
                {
                    var span = r.mesh.bounds.size;
                    main.startSize = .24f / Mathf.Max(.001f,Mathf.Max(span.x,Mathf.Max(span.y,span.z)));
                    main.startColor = Spell.edge;
                    var rotation = ps.rotationOverLifetime; rotation.enabled = false;
                }
                if (key == "witchmark.wake")
                {
                    var trails = ps.trails;
                    trails.worldSpace = true;
                    trails.minVertexDistance = .04f;
                    trails.sizeAffectsWidth = trails.sizeAffectsLifetime = false;
                    trails.widthOverTrail = new ParticleSystem.MinMaxCurve(1f,AnimationCurve.Linear(0,.15f,1,.015f));
                    trails.lifetime = .045f;
                    trails.inheritParticleColor = true;
                    trails.colorOverTrail = trails.colorOverLifetime = Color.white;
                }
            }
            if (key == "witchmark.hit" && ps.name == "splat")
            {
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.startLifetime = float.PositiveInfinity;
                main.startSize = 1.25f; // 0.44 m on the hit prefab's 0.35 scale
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                var growth = ps.sizeOverLifetime; growth.enabled = false;
                var fade = ps.colorOverLifetime; fade.enabled = false;
            }
            if (key == "witchfall.strike" && ps.name == "FX_LightningStrike_01" && r)
            {
                r.renderMode = ParticleSystemRenderMode.VerticalBillboard;
                r.pivot = new Vector3(0,.5f,0);
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
        }
    }
}
