// Owner: Knight lane. Wave 2 skill effects (Rime Stomp, Dooming Blow, War Cry) to
// docs/briefs/knight_skill_vfx_design_wave2.md and the 2026-12-07 Path review.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    internal static class KnightFxWave2
    {
        internal const string Stomp = "rimestomp", Doom = "doomingblow", Cry = "warcry";

        internal static bool Owns(string role) =>
            role != null && (role.StartsWith(Stomp + ".", StringComparison.Ordinal) ||
                             role.StartsWith(Doom + ".", StringComparison.Ordinal) ||
                             role.StartsWith(Cry + ".", StringComparison.Ordinal));

        // ---------------------------------------------------------------- pooled instance set-up (once per instance)

        internal static void Shape(string role, GameObject go)
        {
            foreach (var light in go.GetComponentsInChildren<Light>(true)) light.enabled = false;
            switch (role)
            {
                case Stomp + ".boot": Boot(go); break;
                case Stomp + ".spray": Spray(go); break;
                case Stomp + ".tongue": Tongue(go); break;
                case Stomp + ".foe": Keep(go, "puffs"); break;
                case Doom + ".blade": Blade(go); break;
            }
        }

        static ParticleSystem[] Systems(GameObject go) => go.GetComponentsInChildren<ParticleSystem>(true);
        static ParticleSystem Find(GameObject go, string name) => Systems(go).FirstOrDefault(p => p.name == name);

        // "Keep" lists are complete: every other emitter stops emitting and stops drawing.
        static void Keep(GameObject go, params string[] keep)
        {
            foreach (var p in Systems(go))
            {
                bool on = Array.IndexOf(keep, p.name) >= 0;
                var emission = p.emission; emission.enabled = on;
                var sub = p.subEmitters; if (!on) sub.enabled = false;
                if (p.TryGetComponent<ParticleSystemRenderer>(out var r)) r.enabled = on;
            }
        }

        static void Common(ParticleSystem p, bool world = true, bool loop = false)
        {
            var main = p.main;
            main.loop = loop;
            main.prewarm = false;
            main.startDelay = 0f;
            main.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var emission = p.emission;
            emission.rateOverDistance = 0f;
            if (!loop) emission.rateOverTime = 0f;
            var lights = p.lights; lights.enabled = false;
        }

        static void Burst(ParticleSystem p, int count, int cycles = 1, float interval = .01f)
        {
            var emission = p.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count, (short)count, cycles, interval) });
            var main = p.main;
            main.maxParticles = Mathf.Max(main.maxParticles, count * cycles + 4);
        }

        static void Life(ParticleSystem p, float min, float max)
        {
            var main = p.main; main.startLifetime = new ParticleSystem.MinMaxCurve(min, max);
        }

        static void Speed(ParticleSystem p, float min, float max)
        {
            var main = p.main; main.startSpeed = new ParticleSystem.MinMaxCurve(min, max);
        }

        // Multiplies every authored start size (uniform or 3D) by k.


        static void Gravity(ParticleSystem p, float g)
        {
            var main = p.main; main.gravityModifier = g;
        }

        static void Drag(ParticleSystem p, float drag)
        {
            var limit = p.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 100f;
            limit.drag = drag;
            limit.multiplyDragByParticleSize = false;
            limit.multiplyDragByParticleVelocity = false;
        }

        static void Cone(ParticleSystem p, float halfAngle, Vector3 rotation, float radius = .02f)
        {
            var shape = p.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = halfAngle;
            shape.radius = radius;
            shape.radiusThickness = 1f;
            shape.arc = 360f;
            shape.rotation = rotation;
            shape.position = Vector3.zero;
            shape.scale = Vector3.one;
        }

        static void Zero(ParticleSystem p) => p.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

        // ------------------------------------------------------------------------------------- Rime Stomp

        // Snow kicked up at the boot (the brief's runner-up b, FX_Trail_Exhaust_01: FX_Cartoony_Jump_01 draws
        // with the built-in default particle material and read as a grey ring of balls). One burst of 30 white
        // puffs, mixed speeds so they scatter out to about 1.2 m without forming an edge.
        static void Boot(GameObject go)
        {
            var p = Systems(go)[0];
            Common(p);
            Burst(p, 30);
            Life(p, .5f, .7f);
            Speed(p, .4f, 2.4f);
            Gravity(p, 0f);
            Drag(p, 1.3f);
            var main = p.main;
            main.startSize = new ParticleSystem.MinMaxCurve(.2f, .4f);
            var shape = p.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = .3f;
            shape.radiusThickness = 1f;
            shape.arc = 360f;
            shape.rotation = new Vector3(90f, 0f, 0f);
            shape.position = new Vector3(0f, .15f, 0f);
            shape.randomDirectionAmount = .3f;
        }

        // Pale-blue droplets and specks thrown up in a 70 degree cone, top about 0.9 m; life 0.5 s.
        static void Spray(GameObject go)
        {
            foreach (var p in Systems(go))
            {
                Common(p);
                Zero(p);
                bool drops = p.name == "FX_Impact_Water_01";
                Burst(p, drops ? 15 : 36);
                Life(p, .30f, .50f);
                if (drops) Speed(p, 1.2f, 4f); else Speed(p, .5f, 2.2f);
                Cone(p, 35f, new Vector3(-90f, 0f, 0f));
            }
        }

        // One tongue of faceted foam: the emitter is slid outward over 0.18 s and drops about 9 pieces on the ground
        // behind it (world space), so each tongue is a low strip from 0.8 m out to its end, not one clump.
        static void Tongue(GameObject go)
        {
            var p = Systems(go)[0];
            Common(p, world: true);
            var emission = p.emission;
            emission.enabled = true;
            emission.SetBursts(Array.Empty<ParticleSystem.Burst>());
            emission.rateOverTime = 50f;
            var duration = p.main; duration.duration = TongueSlide;
            Life(p, .55f, .75f);
            Speed(p, 0f, 0f);
            Gravity(p, 0f);
            var main = p.main;
            // The pieces are FX_Sphere_Small_01 (about 0.1 m at size 1): start sizes 4-15 at 0.4 give about
            // 0.16-0.6 m, measured in the player (the brief's 0.06 read the start size as metres, which drew specks;
            // at 0.6 the pieces, grown by the pack's size curve, read as 1.2 m clumps).
            float min = 4f * .4f, max = 15f * .4f;
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(min, max);
            main.startSizeY = new ParticleSystem.MinMaxCurve(min * .5f, max * .5f);
            main.startSizeZ = new ParticleSystem.MinMaxCurve(min, max);
            var shape = p.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.position = new Vector3(0f, .05f, 0f);
            shape.rotation = Vector3.zero;
            shape.scale = new Vector3(.3f, .02f, .25f);
            var grow = p.sizeOverLifetime; grow.enabled = false;
            var limit = p.limitVelocityOverLifetime; limit.enabled = false;
            var velocity = p.velocityOverLifetime; velocity.enabled = false;
        }
        internal const float TongueSlide = .18f;

#if GM_SANDBOX
        internal static void PreviewCryHit(Vector3 at, Vector3 aim) =>
            Play(Cry + ".foe", Ground(at), Quaternion.LookRotation(aim), 1f, .65f);

        internal static void PreviewStompHit(Vector3 at, Vector3 aim)
        {
            Play(Stomp + ".foe", at + Vector3.up * .3f, Quaternion.LookRotation(aim), 1f, .5f);
            Later(.08f, () => Play(Stomp + ".spray", Ground(at), Quaternion.identity, .7f, .6f));
        }
#endif


        static readonly Color Soot = Hex(0x14110F), Brass = Hex(0xB08A3E), BoneWhite = Hex(0xEDE3CC),
            SparkBrass = Hex(0xC79A45);
        static Color Hex(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        static readonly string[] PackColours = {
            "_Color", "_TintColor", "_AddColor", "_Maincolor", "_GlowColor", "_EmissionColor", "_FresnelColor",
            "_ShapeColor", "_Shape2Color", "_Shape3Color"
        };

        // Luminance onto soot -> brass -> bone, alpha kept: removes the stock orange and red.
        static Color Ramp(Color source, float lift = 0f)
        {
            float lum = Mathf.Clamp01(.2126f * source.r + .7152f * source.g + .0722f * source.b + lift);
            Color c = lum < .5f ? Color.Lerp(Soot, Brass, lum / .5f) : Color.Lerp(Brass, BoneWhite, (lum - .5f) / .5f);
            c.a = source.a;
            return c;
        }

        /// Every colour in an effect (particle start and lifetime colours, every colour property of its materials)
        /// onto the soot-brass-bone ramp, alpha kept. Used for the Knight's Hex hits that were authored violet.
        internal static void Rehue(GameObject go)
        {
            foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                Recolour(p, c => Ramp(c, .15f));
                if (!p.TryGetComponent<ParticleSystemRenderer>(out var r) || !r.sharedMaterial) continue;
                var shader = r.sharedMaterial.shader;
                var block = new MaterialPropertyBlock();
                r.GetPropertyBlock(block);
                for (int i = 0; i < shader.GetPropertyCount(); i++)
                {
                    if (shader.GetPropertyType(i) != UnityEngine.Rendering.ShaderPropertyType.Color) continue;
                    int id = shader.GetPropertyNameId(i);
                    Color c = r.sharedMaterial.GetColor(id);
                    float intensity = Mathf.Max(1f, c.maxColorComponent);
                    Color s = Ramp(c / intensity, .15f) * intensity;
                    s.a = c.a;
                    block.SetColor(id, s);
                }
                r.SetPropertyBlock(block);
            }
        }

        static void Recolour(ParticleSystem p, Func<Color, Color> shift)
        {
            var main = p.main;
            main.startColor = Map(main.startColor, shift);
            var over = p.colorOverLifetime;
            if (over.enabled) over.color = Map(over.color, shift);
            if (!p.TryGetComponent<ParticleSystemRenderer>(out var r) || !r.sharedMaterial) return;
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            foreach (string field in PackColours)
            {
                if (!r.sharedMaterial.HasProperty(field)) continue;
                Color c = r.sharedMaterial.GetColor(field);
                float intensity = Mathf.Max(1f, c.maxColorComponent);
                Color s = shift(c / intensity) * intensity;
                s.a = c.a;
                block.SetColor(field, s);
            }
            r.SetPropertyBlock(block);
        }

        static ParticleSystem.MinMaxGradient Map(ParticleSystem.MinMaxGradient value, Func<Color, Color> shift)
        {
            Gradient G(Gradient source)
            {
                if (source == null) return null;
                var keys = source.colorKeys;
                for (int i = 0; i < keys.Length; i++) keys[i].color = shift(keys[i].color);
                var result = new Gradient { mode = source.mode, colorSpace = source.colorSpace };
                result.SetKeys(keys, source.alphaKeys);
                return result;
            }
            switch (value.mode)
            {
                case ParticleSystemGradientMode.Color: value.color = shift(value.color); break;
                case ParticleSystemGradientMode.TwoColors:
                    value.colorMin = shift(value.colorMin); value.colorMax = shift(value.colorMax); break;
                case ParticleSystemGradientMode.TwoGradients:
                    value.gradientMin = G(value.gradientMin); value.gradientMax = G(value.gradientMax); break;
                default: value.gradient = G(value.gradient); break;
            }
            return value;
        }

        static Color Fixed(Color target, Color source)
        {
            var c = target * Mathf.Max(.35f, source.maxColorComponent);
            c.a = source.a;
            return c;
        }

        // Hovl Sword Slash 5: the stroke, soot body, brass edge, bone rim, brass sparks.
        static void Blade(GameObject go)
        {
            Keep(go, "Sword Slash 5", "Trail", "Cut", "Sparks");
            foreach (var p in Systems(go))
            {
                if (!p.emission.enabled) continue;
                var main = p.main; main.loop = false;
                switch (p.name)
                {
                    case "Sparks": Recolour(p, c => Fixed(SparkBrass, c)); break;
                    case "Cut": Recolour(p, c => Ramp(c, .25f)); break;   // the thin bright rim
                    case "Trail": Recolour(p, c => Ramp(c, -.15f)); break; // brass edge going dark
                    default: Recolour(p, c => Fixed(Soot, c)); break;      // the soot body (no stock red left)
                }
            }
        }

        static GameObject Play(string key, Vector3 at, Quaternion facing, float scale, float life,
            Action<GameObject> onSpawn = null)
        {
            if (!KnightFx.IsOwned(key)) return null;
#if GM_LOOKS
            if (LooksEffects.Current && LooksEffects.Current.RawReference)
                return LooksEffects.Current.SpawnOwned(KnightFx.Source(key), at, facing, Vector3.one * scale, life,
                    onSpawn == null ? null : m => onSpawn(m.gameObject));
#endif
            return FxPool.PlayOwnedKnight(key, at, facing, Vector3.one * scale, life, onSpawn);
        }

        static void Later(float delay, Action play)
        {
            if (delay <= 0f) { play(); return; }
#if GM_LOOKS
            if (LooksEffects.Current) { LooksEffects.Current.Schedule(delay, play); return; }
#endif
            Battle.After(delay, () => { if (Battle.I && !Battle.I.over) play(); });
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        static Vector3 Unit(Vector3 v, Vector3 fallback) => v.sqrMagnitude > .0001f ? v.normalized : fallback;
        static Vector3 Ground(Vector3 at) { at.y = Horde.GroundY(at, at.y) + .02f; return at; }
        static float Random(float min, float max) => KnightFx.RandomRange(min, max);

        static Transform Bone(Hero hero, HumanBodyBones bone)
        {
            var animator = hero && hero.body ? hero.body.animator : null;
            return animator && animator.isHuman ? animator.GetBoneTransform(bone) : null;
        }

        // ------------------------------------------------------------------------------------ Rime Stomp

        /// The landing: snow and spray at the boot that lands last, seven uneven frost tongues to the reach (three
        /// end exactly on it), a puff at the shins of every foe hit (timed by distance) and a second spray on the
        /// frame each freeze takes.
        internal static void StompAt(Hero hero, Vector3 origin, Vector3 aim, float reach, IReadOnlyList<Enemy> hit,
            IReadOnlyList<Enemy> frozen)
        {
            var left = Bone(hero, HumanBodyBones.LeftFoot);
            var right = Bone(hero, HumanBodyBones.RightFoot);
            Vector3 foot = left && right ? (left.position.y < right.position.y ? left.position : right.position)
                : left ? left.position : right ? right.position : origin + aim * .3f;
            Vector3 boot = Ground(foot);
            Play(Stomp + ".boot", boot, Quaternion.identity, 1f, .75f);
            Play(Stomp + ".spray", boot, Quaternion.identity, 1f, .6f);

            // Seven sectors of 360/7; jitter of +-12.5 keeps every neighbour at least 26 degrees apart.
            const int tongues = 7;
            float baseYaw = Random(0f, 360f);
            var lengths = new float[tongues];
            var full = Enumerable.Range(0, tongues).OrderBy(_ => Random(0f, 1f)).Take(3).ToHashSet();
            for (int i = 0; i < tongues; i++) lengths[i] = full.Contains(i) ? reach : reach * Random(.7f, .9f);
            for (int i = 0; i < tongues; i++)
            {
                float yaw = baseYaw + i * 360f / tongues + Random(-12.5f, 12.5f);
                var dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                float length = lengths[i];
                // A foe standing on the tongue's line ends it under that foe.
                foreach (var e in hit)
                {
                    if (!e) continue;
                    var to = Flat(e.Pos - boot);
                    float d = to.magnitude;
                    if (d < 1.2f || d > reach || Vector3.Angle(dir, to) > 15f) continue;
                    length = Mathf.Min(length, d);
                }
                float start = .8f, end = Mathf.Max(start + .3f, length);
                Vector3 from = boot + dir * start, to2 = boot + dir * end;
                from.y = Ground(from).y; to2.y = Ground(to2).y;
                var travel = to2 - from;
                Play(Stomp + ".tongue", from, Quaternion.LookRotation(dir), 1f, .85f,
                    go => KnightFxMotion.SlideObject(go, travel, KnightFxWave2.TongueSlide));
            }

            int shown = 0;
            foreach (var e in hit.Where(e => e).OrderBy(e => Flat(e.Pos - boot).sqrMagnitude))
            {
                if (shown++ >= 10) break;
                Vector3 at = e.Pos + Vector3.up * .3f;
                var outward = Unit(Flat(e.Pos - boot), aim);
                float delay = .04f * Flat(e.Pos - boot).magnitude;
                Later(delay, () => Play(Stomp + ".foe", at, Quaternion.LookRotation(outward), 1f, .5f));
            }
            foreach (var e in frozen)
            {
                if (!e) continue;
                Vector3 at = Ground(e.Pos);
                float delay = .04f * Flat(e.Pos - boot).magnitude + .06f;
                Later(delay, () => Play(Stomp + ".spray", at, Quaternion.identity, .7f, .6f));
            }
        }


        internal static void DoomAt(Hero hero, Enemy target, float curseSeconds)
        {
            if (!target) return;
            KnightFxFork.DoomBaseImpact3(hero, target);
            if (target.Alive && target.Cursed) KnightFxFork.DoomBaseColumn3(target, curseSeconds);
        }

        internal static void CryAt(Hero hero, float reach, IReadOnlyList<Enemy> staggered, bool first = false)
        {
            if (!hero) return;
            var at = hero.transform.position;
            var forward = Unit(Flat(hero.transform.forward), Vector3.forward);
            var head = Bone(hero, HumanBodyBones.Head);
            Vector3 mouth = head ? head.position : at + Vector3.up * 1.65f;
            float lead = Vector3.Dot(mouth - at, forward);
            mouth += forward * Mathf.Max(.12f, .72f - lead);
            KnightFxFork.BaseCry4(at, mouth, forward, reach, first);

            int shown = 0;
            foreach (var e in staggered.Where(e => e).OrderBy(e => Flat(e.Pos - at).sqrMagnitude))
            {
                if (shown++ >= 12) break;
                var outward = Unit(Flat(e.Pos - at), forward);
                Vector3 feet = Ground(e.Pos);
                Later(Flat(e.Pos - at).magnitude / 12f,
                    () => Play(Cry + ".foe", feet, Quaternion.LookRotation(outward), 1f, .65f));
            }
        }
    }
}
