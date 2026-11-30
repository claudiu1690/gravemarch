#if GM_SANDBOX
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    // The source prefab owns the geometry and particle paths. This component owns
    // the corrections which require a live pose or elapsed cast time.
    internal sealed class KnightFxMotion : MonoBehaviour
    {
        readonly List<(Renderer renderer, Material material, float gain)> ink = new();
        readonly MaterialPropertyBlock block = new();
        ParticleSystem[] iceEmitters;
        Hero blade;
        string skill;
        Vector3 aim, start, scale, slide;
        float began, life, slideTime, fadeAt, firstCutEnd;
        bool bootFlash, crack, firstCutHeld;
        int cut, icePulse;

        internal void Own(Renderer renderer, Material material, float gain) => ink.Add((renderer, material, gain));

        internal float Peak(Renderer renderer)
        {
            foreach (var entry in ink)
            {
                if (entry.renderer != renderer) continue;
                if (bootFlash && Time.time - began < .08f) return entry.gain * 2f;
                return entry.gain;
            }
            return 0f;
        }

        internal void Begin(float lifetime)
        {
            began = Time.time;
            life = lifetime;
            start = transform.position;
            scale = transform.localScale;
            blade = null;
            slide = Vector3.zero;
            slideTime = 0;
            fadeAt = float.PositiveInfinity;
            firstCutEnd = float.PositiveInfinity;
            bootFlash = crack = firstCutHeld = false;
            iceEmitters = null;
            icePulse = 0;
            foreach (var entry in ink) entry.renderer.SetPropertyBlock(null);
        }

        internal void OnBlade(Hero hero, string id, Vector3 direction, int strike)
        {
            blade = hero;
            skill = id;
            aim = direction;
            cut = strike;
            // Preserve the prefab scale relative to the pool when parenting to the hero.
            var worldScale = transform.lossyScale;
            transform.SetParent(hero.transform, true);
            var parentScale = hero.transform.lossyScale;
            scale = new Vector3(worldScale.x / parentScale.x, worldScale.y / parentScale.y, worldScale.z / parentScale.z);
            if (skill == KnightFx.Harvest && hero.TryKnightBlade(out _, out var tip))
            {
                var radial = KnightFx.Flat(tip - hero.transform.position);
                if (radial.sqrMagnitude > .04f) aim = radial.normalized;
            }
            if (skill == KnightFx.Rime && hero.KnightSweepDirection < 0f)
                transform.localScale = new Vector3(-scale.x, scale.y, scale.z);
            Pose(0);
        }

        internal void EndFirstCut() => firstCutEnd = Time.time;
        internal void Fade(float time) => fadeAt = time;
        internal void Slide(Vector3 distance, float seconds) { slide = distance; slideTime = seconds; }
        internal void Crack() => crack = true;
        internal void BootFlash() => bootFlash = true;

        internal void IceFront()
        {
            var emitters = new List<ParticleSystem>();
            foreach (var entry in ink)
                if (entry.renderer.name != "FX_ShardIce_Shooting_01" && entry.renderer.TryGetComponent<ParticleSystem>(out var p))
                    emitters.Add(p);
            iceEmitters = emitters.ToArray();
        }

        void Pose(float age)
        {
            if (!blade) return;
            Vector3 centre = blade.transform.position;
            var facing = Quaternion.LookRotation(aim);
            float height = skill switch
            {
                KnightFx.Rime => 1.0f, KnightFx.Cleave => 1.3f, KnightFx.Harvest => 1.1f, _ => 1.0f
            };
            Vector3 at = centre + Vector3.up * height;
            if (skill == KnightFx.Thrust && blade.TryKnightBlade(out var grip, out var tip))
            {
                var line = tip - grip;
                if (Vector3.Dot(line.normalized, aim) > .50f) facing = Quaternion.LookRotation(line);
                at = grip;
                transform.localScale = new Vector3(scale.x, scale.y,
                    scale.z * Mathf.Lerp(.60f, 1f, Mathf.Clamp01(age / .03f)));
            }
            if (skill == KnightFx.Shatter) facing *= Quaternion.Euler(0f, -90f, 0f);
            if (skill == KnightFx.Flurry)
            {
                facing *= Quaternion.Euler(0f, 0f, cut == 0 ? 25f : -25f);
                if (cut > 0) transform.localScale = new Vector3(-scale.x, scale.y, scale.z);
            }
            if (skill == KnightFx.Harvest)
                facing *= Quaternion.Euler(0f, -90f, 180f); // authored roll; swept forward from the blade's initial azimuth
            transform.SetPositionAndRotation(at, facing);
        }

        void LateUpdate() => UpdateArt();

        // Also applied on the spawn frame, after the pool primes the authored bursts.
        internal void UpdateArt()
        {
            float age = Mathf.Max(0f, Time.time - began);
            if (blade) Pose(age);
            if (slideTime > 0)
                transform.position = start + slide * Mathf.Clamp01(age / slideTime);
            if (iceEmitters != null)
                while (icePulse < 7 && age + .001f >= .02f * icePulse)
                {
                    foreach (var p in iceEmitters)
                    {
                        var emit = new ParticleSystem.EmitParams
                        {
                            position = transform.TransformPoint(new Vector3(0, .10f, 2.8f * icePulse / 3f)),
                            applyShapeToPosition = true
                        };
                        p.Emit(emit, p.name.Contains("Blast") ? 1 : 2);
                    }
                    icePulse++;
                }

            float opacity = age < fadeAt ? 1f : 1f - Mathf.InverseLerp(fadeAt, life, age);
            if (blade && skill == KnightFx.Flurry && cut == 0 && age >= .24f)
            {
                if (!firstCutHeld)
                {
                    firstCutHeld = true;
                    foreach (var entry in ink)
                        if (entry.renderer.name != "Sparks" && entry.renderer.TryGetComponent<ParticleSystem>(out var p))
                            p.Pause(false);
                }
                opacity *= .40f * (1f - Mathf.InverseLerp(0f, .16f, Time.time - firstCutEnd));
            }
            foreach (var entry in ink)
            {
                var material = entry.material;
                entry.renderer.GetPropertyBlock(block);
                if (material.HasProperty("_Alpha"))
                    block.SetFloat("_Alpha", material.GetFloat("_Alpha") * opacity *
                        (crack && entry.renderer.name == "FX_GroundCrack_01" ? 1f - Mathf.InverseLerp(.98f, 1.48f, age) : 1f));
                if (material.HasProperty("_Opacity"))
                    block.SetFloat("_Opacity", material.GetFloat("_Opacity") * opacity);
                if (material.HasProperty("_ColorCore"))
                {
                    var core = material.GetColor("_ColorCore");
                    if (crack && entry.renderer.name == "FX_GroundCrack_01")
                        core = Color.Lerp(core, material.GetColor("_ColorMid"), Mathf.InverseLerp(.06f, .15f, age));
                    if (bootFlash && age < .08f) core *= 2f;
                    block.SetColor("_ColorCore", core);
                }
                entry.renderer.SetPropertyBlock(block);
            }
        }

        void OnDestroy()
        {
            foreach (var entry in ink)
                if (entry.material) Destroy(entry.material);
        }
    }
}
#endif
