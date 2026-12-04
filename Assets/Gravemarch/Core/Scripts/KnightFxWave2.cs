// Owner: Knight lane. Wave 2 skill effects (Rime Stomp, Dooming Blow, War Cry) to
// docs/briefs/knight_skill_vfx_design_wave2.md with the owner's answers of 2026-12-04
// (no violet Curse mark, no embers, no wine). Owned pack prefabs only; Synty layers keep
// their shipped materials and colours and are only re-sized, re-timed, re-counted,
// re-aimed and cut. Tints are written only for the Hovl stroke and the All In 1 star.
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
                case Doom + ".star": Star(go); break;
                case Doom + ".feet": Feet(go); break;
                case Doom + ".strand": Strand(go); break;
                case Doom + ".spread": SpreadSmoke(go); break;
                case Cry + ".mouth": Mouth(go); break;
                case Cry + ".air": Air(go); break;
                case Cry + ".foe": FoeDust(go); break;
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
        static void Size(ParticleSystem p, float k)
        {
            var main = p.main;
            if (main.startSize3D)
            {
                main.startSizeXMultiplier *= k; main.startSizeYMultiplier *= k; main.startSizeZMultiplier *= k;
            }
            else main.startSizeMultiplier *= k;
        }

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

        // --------------------------------------------------------------------------------- Dooming Blow

        static readonly Color Soot = Hex(0x14110F), Brass = Hex(0xB08A3E), BoneWhite = Hex(0xEDE3CC),
            SparkBrass = Hex(0xC79A45), StarBone = Hex(0xF4EBD6);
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

        // All In 1 Gun Muzzle Flash: the small hard star (the wave's one hot core) and brass streaks.
        static void Star(GameObject go)
        {
            Keep(go, "GunMuzzlePlanes", "GunMuzzleSparks");
            var fade = go.transform.Find("FadeLight");
            if (fade) fade.gameObject.SetActive(false);
            foreach (var p in Systems(go))
            {
                if (!p.emission.enabled) continue;
                var main = p.main; main.loop = false;
                if (p.name == "GunMuzzleSparks")
                {
                    Life(p, .15f, .30f);
                    Speed(p, 3f, 8f);
                    Recolour(p, c => Fixed(SparkBrass, c));
                }
                else
                {
                    Zero(p);   // centred on the struck point (authored 0.65 m behind the muzzle)
                    Life(p, .15f, .15f);
                    Recolour(p, c => Fixed(StarBone, c));
                }
            }
        }

        // Tan dust and chips knocked out at the struck foe's feet; the flash and the tracers are cut.
        static void Feet(GameObject go)
        {
            Keep(go, "FX_Gunshot_Heavy_Impact_Dust_01", "FX_Gunshot_Heavy_Impact_02");
            foreach (var p in Systems(go))
            {
                if (!p.emission.enabled) continue;
                Common(p);
                Zero(p);
                Life(p, .25f, .6f);
                if (p.name == "FX_Gunshot_Heavy_Impact_Dust_01")
                {
                    Burst(p, 12);
                    Speed(p, .6f, 1.8f);
                    Cone(p, 75f, new Vector3(-90f, 0f, 0f), .1f);
                }
                else
                {
                    Burst(p, 5);
                    Speed(p, 1.5f, 3f);
                    Cone(p, 50f, new Vector3(-90f, 0f, 0f), .05f);
                }
            }
        }

        // One thin curling strand of smoke, held over the doomed foe's head.
        static void Strand(GameObject go)
        {
            var p = Systems(go)[0];
            Common(p, world: false, loop: true);
            Life(p, 1.2f, 1.2f);
            // The strand is the pack's additive trail ribbon (the particles draw with a blank material). At the
            // battle camera the authored 0.1 m ribbon is a hairline (checked in the player: not visible at +4 s);
            // the particles are twice the size and the ribbon twice as wide.
            Size(p, 2f);
            var trail = p.trails;
            if (trail.enabled)
            {
                trail.widthOverTrailMultiplier *= 2f;
                // The ribbon rides the foe with its particles; in world space a staggered foe dragged it into a flat
                // grey sheet beside its head (seen in the player at +4 s).
                trail.worldSpace = false;
            }
        }

        // Spreading Doom: four small black puffs rising to about 1.6 m where the doomed foe fell.
        static void SpreadSmoke(GameObject go)
        {
            var p = Systems(go)[0];
            Common(p);
            Burst(p, 4);
            Life(p, .5f, .5f);
            Size(p, .07f);
            Speed(p, 1.6f, 2.2f);
            Gravity(p, 0f);
            Cone(p, 15f, new Vector3(-90f, 0f, 0f), .1f);
        }

        // ------------------------------------------------------------------------------------- War Cry

        // The bellow: a short cone of white puffs and warm streaks from the mouth, left behind in the world.
        static void Mouth(GameObject go)
        {
            Keep(go, "FX_CannonShot_01", "FX_CannonShot_Smoke_01");
            foreach (var p in Systems(go))
            {
                if (!p.emission.enabled) continue;
                Common(p);
                Zero(p);
                Size(p, .15f);
                bool smoke = p.name == "FX_CannonShot_Smoke_01";
                Burst(p, smoke ? 24 : 12);
                Life(p, .22f, .35f);
                Speed(p, smoke ? .8f : 1.5f, smoke ? 3.4f : 4.5f);
                Cone(p, smoke ? 15f : 6f, Vector3.zero, .03f);
            }
        }

        // The roar through the air: thin white streaks shot out level from 0.6 m round the chest.
        // Lives are set per cast (reach / 12), spread so no shell forms where they end.
        static void Air(GameObject go)
        {
            var p = Systems(go)[0];
            Common(p);
            // Five small bursts over 0.1 s at mixed speeds and start radii: the lines are seen radiating at every
            // distance at once, never as one front (the first build's single burst read as a dashed ring).
            Burst(p, 24, 5, .025f);
            Speed(p, 4f, 12f);
            Gravity(p, 0f);
            var shape = p.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 1.0f;
            shape.radiusThickness = .4f;
            shape.arc = 360f;
            shape.rotation = new Vector3(90f, 0f, 0f);
            shape.position = Vector3.zero;
            shape.randomDirectionAmount = .15f;
            if (p.TryGetComponent<ParticleSystemRenderer>(out var r))
            {
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = .05f;
                r.lengthScale = 2f;
            }
        }

        static void FoeDust(GameObject go)
        {
            foreach (var p in Systems(go))
            {
                Common(p);
                Zero(p);
                Size(p, .5f);
                bool soft = p.name == "FX_FallingDust_Small_01";
                Burst(p, soft ? 5 : 4);
                Life(p, .45f, .6f);
                Speed(p, .6f, 1.1f);
                Gravity(p, soft ? .05f : .3f);
                Cone(p, 35f, new Vector3(-12f, 0f, 0f), .1f);
            }
        }

        // ------------------------------------------------------------------------------------ play helpers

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

        // --------------------------------------------------------------------------------- Dooming Blow

        /// The star on the struck point, dust at the feet one beat later, then the strand held over the doomed
        /// foe for as long as the Curse lasts. The stroke itself rides the blade (KnightFx.Swing, greatsword only).
        internal static void DoomAt(Hero hero, Enemy target, float curseSeconds)
        {
            if (!target) return;
            Vector3 struck = Vector3.Lerp(target.Pos, target.MarkerPoint, .78f);
            var away = Unit(Flat(target.Pos - (hero ? hero.transform.position : target.Pos - Vector3.forward)), Vector3.forward);
            // The Toolkit muzzle opens along its -Z: aim it back up the blow so it opens down and away.
            var open = -(Vector3.down + away * .6f).normalized;
            Play(Doom + ".star", struck, Quaternion.LookRotation(open), .7f, .32f);
            Later(.03f, () => { if (target) Play(Doom + ".feet", Ground(target.Pos), Quaternion.LookRotation(away), 1f, .7f); });
            Later(.10f, () =>
            {
                if (!target || !target.Alive || !target.Cursed) return;
                var strand = Play(Doom + ".strand", target.MarkerPoint - Vector3.up * .25f, Quaternion.identity, 1f,
                    curseSeconds + 1.5f);
                if (strand) DoomStrand.Hold(strand, target, curseSeconds);
                if (AutoPilot.I) Debug.Log($"[KnightFx] doom strand on {target.kind?.id} for {curseSeconds:0.#} s");
            });
        }

        static readonly Queue<float> spreads = new();
        /// Spreading Doom: black puffs where the doomed foe fell; at most three a second.
        internal static void DoomSpreadAt(Vector3 at)
        {
            while (spreads.Count > 0 && Time.time - spreads.Peek() > 1f) spreads.Dequeue();
            if (spreads.Count >= 3) return;
            spreads.Enqueue(Time.time);
            Play(Doom + ".spread", Ground(at), Quaternion.identity, 1f, .7f);
        }

        // -------------------------------------------------------------------------------------- War Cry

        /// The bellow at the mouth, the air lines from the chest that die at the reach, and dust at the feet of each
        /// foe that actually staggered, on the frame the lines pass it. Everything is left in the world as he runs on.
        internal static void CryAt(Hero hero, float reach, IReadOnlyList<Enemy> staggered)
        {
            if (!hero) return;
            var at = hero.transform.position;
            var forward = Unit(Flat(hero.transform.forward), Vector3.forward);
            var head = Bone(hero, HumanBodyBones.Head);
            Vector3 mouth = (head ? head.position : at + Vector3.up * 1.65f) + forward * .18f;
            var tilt = Quaternion.AngleAxis(-10f, Vector3.Cross(Vector3.up, forward)) * forward;
            Play(Cry + ".mouth", mouth, Quaternion.LookRotation(tilt), 1f, .45f);

            float life = reach / 12f;
            Play(Cry + ".air", at + Vector3.up * 1.3f, Quaternion.identity, 1f, life + .1f, go =>
            {
                var p = go.GetComponentInChildren<ParticleSystem>(true);
                if (!p) return;
                var main = p.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(life * .6f, life);
            });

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

    /// The doom strand rides the top of its foe's head and is stopped the moment the foe dies or the Curse ends.
    internal sealed class DoomStrand : MonoBehaviour
    {
        Enemy foe;
        float until;
        bool stopped;

        internal static void Hold(GameObject strand, Enemy foe, float seconds)
        {
            var hold = strand.GetComponent<DoomStrand>() ?? strand.AddComponent<DoomStrand>();
            hold.foe = foe;
            hold.until = Time.time + seconds;
            hold.stopped = false;
            hold.enabled = true;
            hold.LateUpdate();
        }

        void LateUpdate()
        {
            if (stopped) return;
            if (!foe || !foe.Alive || !foe.Cursed || Time.time >= until)
            {
                stopped = true;
                FxPool.Stop(gameObject, .6f);
                return;
            }
            transform.position = foe.MarkerPoint - Vector3.up * .25f;
        }
    }
}
