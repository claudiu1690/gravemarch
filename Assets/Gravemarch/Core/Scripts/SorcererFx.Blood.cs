using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Gravemarch.Core
{
    internal static partial class SorcererFx
    {
        static void AddBloodDetail(string key, SorcererCatalogue cat, Transform root)
        {
            var slash = Detail(root,cat.stoneTrail,Vector3.zero,new Vector2(1.15f,.32f),
                .18f,true,root.eulerAngles.y);
            RecordDetail(key+"/cut",slash);
        }

        // The catalogue's old stone source is still present in existing baked catalogues.
        // Suppress its ward mesh when previewing that legacy entry.
        static Renderer FinishBloodRenderer(string key, Renderer r, GameObject go, SorcererCatalogue cat)
        {
            if (key == "bloodstones.stone") r.enabled = false;
            return r;
        }

        internal static void BloodstoneContact(Vector3 position, Vector3 aim)
        {
            var cat = SorcererCatalogue.Current;
            if (!cat || !cat.stoneTrail) return;
            var holder = new GameObject("Bloodstone cut").transform;
            holder.SetPositionAndRotation(position, Face(aim));
            AddBloodDetail("bloodstones.cut", cat, holder);
            Object.Destroy(holder.gameObject, .2f);
        }

        internal static GameObject PlayBloodstone(Vector3 at)
        {
            var stone = PlayPath("bloodstones.gem", at, Vector3.forward);
            if (stone) Signal("bloodstones.stone", stone);
            return stone;
        }

        internal static void BloodstoneSmear(Vector3 at, Vector3 direction, float length)
        {
            var catalogue = SorcererCatalogue.Current;
            if (!catalogue || !catalogue.stoneTrail) return;
            var flat = new Vector3(direction.x, 0f, direction.z).normalized;
            var behind = at - flat * (length * .5f);
            var smear = Detail(null, catalogue.stoneTrail, behind, new Vector2(length, .16f), .19f,
                ground: true, rotation: Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg + 90f, opacity: .7f);
            Signal("bloodstones.smear", smear.gameObject);
            Object.Destroy(smear.gameObject, .2f);
        }

        internal static GameObject PlayBloodBonePath(string key, Vector3 at, Vector3 aim, bool first, float life,
            Transform parent = null, float warmup = 0f, float multiplier = 1f)
        {
            var effect = PlayPath(key, at, aim, life: life, parent: parent,
                multiplier: multiplier * (first ? 1.25f : 1f));
            if (!effect) return null;
            // The wave and splat pigments are capped at the brief's bright wine.
            if (first && key is not ("redtide.drops" or "redtide.b.crash")) EmphasizeBloodBone(effect);
            if (warmup > 0f)
                foreach (var system in effect.GetComponentsInChildren<ParticleSystem>())
                {
                    if (!system.isPlaying) continue;
                    system.Simulate(warmup, false, true, true);
                    system.Play(false);
                }
            return effect;
        }

        static void EmphasizeBloodBone(GameObject effect)
        {
            var values = new MaterialPropertyBlock();
            foreach (var renderer in effect.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled) continue;
                var materials = renderer.sharedMaterials;
                for (int slot = 0; slot < materials.Length; slot++)
                {
                    var material = materials[slot];
                    if (!material || !material.shader) continue;
                    renderer.GetPropertyBlock(values, slot);
                    for (int i = 0; i < material.shader.GetPropertyCount(); i++)
                    {
                        if (material.shader.GetPropertyType(i) != ShaderPropertyType.Color) continue;
                        int id = material.shader.GetPropertyNameId(i);
                        var color = material.GetColor(id);
                        values.SetColor(id, new Color(color.r * 1.6f, color.g * 1.6f, color.b * 1.6f, color.a));
                    }
                    renderer.SetPropertyBlock(values, slot);
                }
            }
        }

        const int TideBreakers = 8;
        const int TideCrestParticles = TideBreakers * 4;
        const int TideFoamParticles = TideBreakers * 3;

        internal static IEnumerator TideWave(Vector3 centre, float reach, Vector3 forward, bool inward,
            bool riptide, bool shore, float travel)
        {
            float life = inward ? 1.1f : .85f;
            var crest = TideLayer("redtide.crest", centre, life);
            var foam = TideLayer("redtide.foam", centre, life);
            var pool = inward ? TideLayer("redtide.a.pool", centre, life) : null;
            var crestParticles = new ParticleSystem.Particle[TideCrestParticles];
            var foamParticles = new ParticleSystem.Particle[TideFoamParticles];
            var poolParticles = inward ? new ParticleSystem.Particle[3] : null;
            float direction = inward ? -1f : 1f;
            int sprays = 0;
            for (float age = 0f; age < life && Horde.I; age += Time.deltaTime)
            {
                float phase = Mathf.Clamp01(age / travel);
                float radius = inward ? Mathf.Lerp(reach, .55f, phase) : Mathf.Lerp(.7f, reach, phase);
                float fade = 1f - Mathf.InverseLerp(travel, inward ? .78f : life, age);
                float height = (riptide ? 1.28f : 1f) * Mathf.Lerp(.32f, 1f, Mathf.Clamp01(radius / 2f));
                for (int i = 0; i < TideBreakers; i++)
                {
                    float angle = i * 45f + 7f * Mathf.Sin(i * 2.4f) - (inward ? phase * 25f : 0f);
                    float breaker = .65f + .35f * Mathf.Sin(i * 4.1f + phase * 3f);
                    var heading = Quaternion.Euler(0f, angle, 0f);
                    var pocket = TideGround(centre, heading * forward, radius);
                    var floor = new Vector3(centre.x, pocket.y, centre.z);
                    for (int j = 0; j < 4; j++)
                    {
                        var radial = Quaternion.Euler(0f, angle + (j - 1.5f) * 7f, 0f) * forward;
                        float lift = (.36f + breaker * .52f) * height * (1f - .16f * j);
                        float swell = .28f * Mathf.Sin(i * 3.2f + j * 2.1f - age * 10f);
                        var at = floor + radial * Mathf.Max(.12f, radius + swell - direction * (.08f + .16f * j)) + Vector3.up * lift;
                        float size = Mathf.Min(.45f + radius * .32f, (.95f + breaker * .60f) * height);
                        crestParticles[i * 4 + j] = TideParticle(at, size, j * 34f + i * 19f, fade);
                    }
                    for (int j = 0; j < 3; j++)
                    {
                        var radial = Quaternion.Euler(0f, angle + (j - 1f) * 9f, 0f) * forward;
                        var at = floor + radial * Mathf.Max(.12f, radius + direction * (.16f + .11f * j)) +
                            Vector3.up * height * (.38f + breaker * .58f + j * .12f);
                        float size = Mathf.Min(.30f + radius * .25f, (.48f + breaker * .42f) * height);
                        foamParticles[i * 3 + j] = TideParticle(at, size, direction * (38f + j * 55f) + i * 24f, fade);
                    }
                }
                if (crest) crest.SetParticles(crestParticles, crestParticles.Length);
                if (foam) foam.SetParticles(foamParticles, foamParticles.Length);

                // Stagger the spray between breakers and let it travel ahead of the foam.
                while (sprays < TideBreakers * 2 && age >= (inward ? 0f : .08f) + sprays * .021f)
                {
                    int index = sprays++ * 3 % TideBreakers;
                    float angle = index * 45f + 7f * Mathf.Sin(index * 2.4f) - (inward ? phase * 25f : 0f);
                    var radial = Quaternion.Euler(0f, angle, 0f) * forward;
                    var at = TideGround(centre, radial, radius + direction * .22f) + Vector3.up * (.45f * height);
                    PlayPath("redtide.drops", at, radial * direction, life: .34f, density: .6f);
                }
                if (pool && age >= travel * .60f)
                {
                    float gather = Mathf.InverseLerp(travel * .60f, travel, age);
                    float opacity = Mathf.Lerp(.15f, 1f, gather) * (1f - Mathf.InverseLerp(.83f, life, age));
                    for (int i = 0; i < poolParticles.Length; i++)
                    {
                        float angle = i * 120f - age * 250f;
                        var radial = Quaternion.Euler(0f, angle, 0f) * forward;
                        var at = TideGround(centre, radial, Mathf.Lerp(1.05f, .20f, gather)) + Vector3.up * (.045f + i * .015f);
                        poolParticles[i] = TideParticle(at, Mathf.Lerp(.80f, 1.75f, gather), angle, opacity);
                    }
                    pool.SetParticles(poolParticles, poolParticles.Length);
                }
                if (shore && age >= travel)
                {
                    shore = false;
                    for (int i = 0; i < 9; i++)
                    {
                        var radial = Quaternion.Euler(0f, i * 40f, 0f) * forward;
                        PlayPath("redtide.b.shore", TideGround(centre, radial, reach) + Vector3.up * .035f,
                            radial, life: 4f);
                    }
                }
                yield return null;
            }
        }

        static Vector3 TideGround(Vector3 centre, Vector3 radial, float radius)
        {
            var at = centre + radial * Mathf.Max(.12f, radius);
            at.y = Horde.GroundY(at, centre.y);
            return at;
        }

        static ParticleSystem TideLayer(string key, Vector3 centre, float life)
        {
            var effect = PlayPath(key, centre, Vector3.forward, life: life);
            if (!effect) return null;
            var system = effect.GetComponentInChildren<ParticleSystem>();
            system.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.loop = true;
            var emission = system.emission;
            emission.enabled = false;
            var fade = system.colorOverLifetime;
            fade.enabled = false;
            system.Play(false);
            return system;
        }

        static ParticleSystem.Particle TideParticle(Vector3 at, float size, float angle, float alpha) => new()
        {
            position = at,
            startSize = size,
            rotation = angle,
            startLifetime = 1f,
            remainingLifetime = 1f,
            startColor = new Color(1f, 1f, 1f, alpha)
        };

        internal static IEnumerator HoldRedShoreSplatter(GameObject splat)
        {
            yield return new WaitForSeconds(.25f);
            if (!splat) yield break;
            foreach (var system in splat.GetComponentsInChildren<ParticleSystem>()) system.Pause(false);
        }

        static void TintBloodRenderer(string key, Renderer r)
        {
            if (key == "bloodstones.drip" && r.name == "drops")
            {
                var pigment = new MaterialPropertyBlock();
                r.GetPropertyBlock(pigment,0);
                pigment.SetVector("_ColorMid",Blood.body.linear);
                pigment.SetVector("_ColorCore",Blood.body.linear);
                pigment.SetVector("_ColorEdge",Blood.deep.linear);
                r.SetPropertyBlock(pigment,0);
            }
        }

    }
}
