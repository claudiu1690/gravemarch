using System;
using System.Collections;
using System.Collections.Generic;
#if GM_SANDBOX
using System.IO;
using System.Text;
#endif
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    internal static class KnightFx
    {
        internal const string Rime = "rimesweep", Shatter = "shatterblow", Thrust = "markingthrust",
            Leap = "headsmansleap", Flurry = "rendingflurry", Bone = "bonebreaker", Quake = "gravequake",
            Harvest = "harvest", Cleave = "cleave";

        static readonly Dictionary<string, KnightFxSources.Source> sources = new(StringComparer.Ordinal);
        static KnightFxSources catalogue;
        static readonly System.Random artRandom = new();

        internal static float RandomRange(float min, float max) => Mathf.Lerp(min, max, (float)artRandom.NextDouble());

        internal static bool Begin(bool writeReport = false)
        {
            catalogue = UnityEngine.Object.FindAnyObjectByType<KnightFxSources>();
            sources.Clear();
            var errors = new List<string>();
            if (!catalogue || !catalogue.spriteShader || !catalogue.facetShader || catalogue.sources?.Length != 27)
                errors.Add("The Knight effect catalogue is incomplete.");
            if (catalogue && catalogue.sources != null)
                foreach (var source in catalogue.sources)
                    if (source == null || !source.prefab || string.IsNullOrEmpty(source.guid) ||
                        string.IsNullOrEmpty(source.key) || source.layers == null || !sources.TryAdd(source.key, source))
                        errors.Add("Invalid or repeated effect key " + source?.key);

#if UNITY_EDITOR || GM_DEBUG || DEVELOPMENT_BUILD || GM_SANDBOX
            var duplicates = sources.Values.GroupBy(source => source.guid)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key + " " + string.Join(", ", group.Select(source => source.key)))
                .OrderBy(line => line, StringComparer.Ordinal).ToArray();
            if (duplicates.Length > 0) errors.Add("Duplicate prefab GUIDs: " + string.Join("; ", duplicates));

#if GM_SANDBOX
            if (writeReport)
            {
                var report = new StringBuilder("effect\tguid\tprefab\n");
                foreach (var source in sources.Values.OrderBy(source => source.key, StringComparer.Ordinal))
                    report.AppendLine($"{source.key}\t{source.guid}\t{source.path}");
                report.AppendLine("DUPLICATES: " + (duplicates.Length == 0 ? "none" : string.Join("; ", duplicates)));
                try
                {
                    Directory.CreateDirectory(SandboxArena.SaveFolder);
                    File.WriteAllText(Path.Combine(SandboxArena.SaveFolder, "fxtest_unique.txt"), report.ToString());
                }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
                {
                    errors.Add("Could not write fxtest_unique.txt: " + error.Message);
                }
            }
#endif
#endif
            foreach (string error in errors) Debug.LogError("[Knight FX] " + error);
            return errors.Count == 0;
        }

        internal static GameObject Resolve(string key) => sources.TryGetValue(key, out var source) ? source.prefab : null;
        internal static KnightFxSources.Source Source(string key) => sources.TryGetValue(key, out var source) ? source : null;
        internal static bool IsOwned(string key) => sources.ContainsKey(key);

        internal static Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);
        static Vector3 Direction(Vector3 v, Vector3 fallback) => v.sqrMagnitude > .0001f ? v.normalized : fallback;
        static Quaternion Face(Vector3 aim) => Quaternion.LookRotation(aim);
        static Vector3 Ground(Vector3 at)
        {
            at.y = Horde.GroundY(at, at.y) + .025f;
            return at;
        }

        static Color Ink(uint hex) => ((Color)new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255)).linear;

        readonly struct Paint
        {
            internal readonly Color light, body, dark;
            internal readonly float alpha;
            internal Paint(uint light, uint body, uint dark, float alpha = 1f)
            {
                this.light = Ink(light); this.body = Ink(body); this.dark = Ink(dark); this.alpha = alpha;
            }
        }

        static Paint Palette(string key, string name)
        {
            return key switch
            {
                "rimesweep.primary" when name == "SlashSmoke" => new(0x4A90C4, 0x1E4E7A, 0x163451, .60f),
                "rimesweep.primary" when name == "Sparks" => new(0xDDF4FF, 0xCFEFFF, 0x4A90C4),
                "rimesweep.primary" => new(0xCFEFFF, 0x4A90C4, 0x1E4E7A),
                "rimesweep.foe" => new(0xB2EFF9, 0x3496EA, 0x1E4E7A),
                "rimesweep.ground" => new(0x8FC4E0, 0x8FC4E0, 0x8FC4E0, .55f),
                "shatterblow.primary" when name.Contains("Dust") => new(0x7FB4D6, 0x7FB4D6, 0x547D97, .50f),
                "shatterblow.primary" or "shatterblow.frozen" => new(0xBFE9FF, 0x5CC9FF, 0x24628A),
                "shatterblow.blade" => new(0xE6F7FF, 0x5CA7D4, 0x264A66),
                "shatterblow.foe" => new(0xF2FAFF, 0x3D8DDE, 0x315F9B),
                "markingthrust.primary" => new(0xD9CCFF, 0x7B4FD6, 0x2E1A5C),
                "markingthrust.tip" => new(0xE8E0FF, 0x8A5BE0, 0x2E1A5C),
                "markingthrust.foe" => new(0xC9A8FF, 0x8F42D2, 0x482287),
                "headsmansleap.primary" when name == "SmokeDark" => new(0x241A3D, 0x241A3D, 0x241A3D, .60f),
                "headsmansleap.primary" when name == "SparksLong" => new(0xD9CCFF, 0x9B7DF0, 0x5A36B8),
                "headsmansleap.primary" => new(0x9B7DF0, 0x2A1B52, 0x18112C),
                "headsmansleap.foe" => new(0xB79CFF, 0x5A36B8, 0x2A1B52),
                "headsmansleap.ground" => new(0x3C2A6B, 0x3C2A6B, 0x3C2A6B, .50f),
                "rendingflurry.primary" when name == "SlashSmoke" => new(0x572A35, 0x1A0A10, 0x12080C, .75f),
                "rendingflurry.primary" when name == "Sparks" => new(0x8C3A4E, 0x6B1A2E, 0x1A0A10),
                "rendingflurry.primary" => new(0xF0D9DE, 0x6B1A2E, 0x1A0A10),
                "rendingflurry.foe" when name == "fin_sparks" => new(0x7A2338, 0x6B1A2E, 0x1A0A10),
                "rendingflurry.foe" => new(0xF5E6E9, 0xA4828A, 0x4A1022),
                "bonebreaker.primary" when name == "fall" => new(0xE9DFC6, 0xD5C8AE, 0x9D927B, .68f),
                "bonebreaker.primary" => new(0xB9AD92, 0xB9AD92, 0x90836D, .60f),
                "bonebreaker.boot" => new(0xF4EAD2, 0xF4EAD2, 0xB9AD92),
                "bonebreaker.foe" => new(0xC2C1AD, 0xB2AD94, 0x7D755F),
                "gravequake.ground" when name == "FX_GroundCrack_01" => new(0xE0CFA6, 0x1E1914, 0x1E1914),
                "gravequake.ground" => new(0xB9AD92, 0xB9AD92, 0x90836D, .55f),
                "gravequake.primary" => new(0xCFC1A4, 0x6B6255, 0x4B443A),
                "gravequake.spikes" => new(0xE9DFC6, 0xD8CDB4, 0x827359),
                "gravequake.foe" => new(0xCFC1A4, 0xCFC1A4, 0x867B68),
                "harvest.primary" when name == "Slashes" => new(0x4A1022, 0x12080C, 0x12080C, .78f),
                "harvest.primary" => new(0x8A2A40, 0x4A1022, 0x12080C, .88f),
                "harvest.foe" => new(0x5A1426, 0x5A1426, 0x12080C),
                "cleave.primary" when name == "Sparks" => new(0xFFE2A0, 0xD9A441, 0x4A4034),
                "cleave.primary" => new(0xFFF4DC, 0xC9D2D6, 0xD9A441),
                "cleave.foe" when name == "fin_sparks" => new(0xD9A441, 0xB58633, 0x4A4034),
                "cleave.foe" => new(0xFFF4DC, 0xD9A441, 0x4A4034),
                _ => new(0x8F8672, 0x8F8672, 0x615A49, .57f)
            };
        }

        static GameObject Play(string key, Vector3 at, Quaternion facing, float scale, float life,
            Action<KnightFxMotion> onSpawn = null)
            => Play(key, at, facing, Vector3.one * scale, life, onSpawn);

        static GameObject Play(string key, Vector3 at, Quaternion facing, Vector3 scale, float life,
            Action<KnightFxMotion> onSpawn = null)
        {
            var source = Source(key);
            if (source == null) return null;
            return FxPool.PlayOwnedKnight(key, at, facing, scale, life, go => Configure(go, source, scale, life), go =>
            {
                var motion = go.GetComponent<KnightFxMotion>();
                motion.Begin(life);
                onSpawn?.Invoke(motion);
            });
        }

        static void Configure(GameObject go, KnightFxSources.Source source, Vector3 spawnScale, float life)
        {
            var motion = go.AddComponent<KnightFxMotion>();
            foreach (var animation in go.GetComponentsInChildren<Animator>(true)) animation.enabled = false;
            foreach (var animation in go.GetComponentsInChildren<Animation>(true)) animation.enabled = false;
            foreach (var collider in go.GetComponentsInChildren<Collider>(true)) collider.enabled = false;

            foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
            {
                string name = renderer.name;
                string key = source.key;
                bool keep = Array.IndexOf(source.layers, name) >= 0 && !FxPool.DisallowedGroundLayer(key, renderer);
                // Slash is the disabled container of the visible Core mesh. Its stock billboard has no slash mask.
                bool container = key == "cleave.primary" && name == "Slash";
                renderer.enabled = keep && !container;
                if (renderer.TryGetComponent<ParticleSystem>(out var p))
                {
                    var main = p.main;
                    main.loop = false;
                    main.prewarm = false;
                    main.simulationSpace = ParticleSystemSimulationSpace.Local;
                    main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                    var lights = p.lights; lights.enabled = false;
                    var trails = p.trails; trails.enabled = false;
                    var sub = p.subEmitters; sub.enabled = false;
                    var emission = p.emission; emission.enabled = keep && !container;
                    if (keep)
                    {
                        ConfigureParticles(p, key, name, life);
                        if (key != "cleave.foe" && renderer.sharedMaterial &&
                            BodyTexture(renderer.sharedMaterial) is Texture mask && Mathf.Max(mask.width, mask.height) <= 256)
                        {
                            // A small masked emitter stays at native size even when its
                            // siblings are allowed to use the full prefab scale.
                            float largest = Mathf.Max(spawnScale.x, spawnScale.y, spawnScale.z);
                            if (largest > 1f)
                            {
                                main.startSizeMultiplier /= largest;
                                if (main.startSize3D)
                                {
                                    main.startSizeYMultiplier /= largest;
                                    main.startSizeZMultiplier /= largest;
                                }
                            }
                        }
                    }
                }
                if (!renderer.enabled) continue;
                var paint = Palette(key, name);
                PaintRenderer(motion, renderer, key, paint);
            }
        }

        static void ConfigureParticles(ParticleSystem p, string key, string name, float life)
        {
            var main = p.main;
            var emission = p.emission;
            float span = life;
            if (key == "rendingflurry.primary") span = name == "Sparks" ? .24f : .70f;
            if (key == "shatterblow.primary" && name.Contains("Dust")) span = .50f;
            if (key == "gravequake.ground" && name != "FX_GroundCrack_01") span = .55f;
            if (key == "cleave.primary") span = .30f;
            main.startLifetime = span * main.simulationSpeed;
            main.startDelay = 0f;
            main.duration = Mathf.Max(.05f, life * main.simulationSpeed);

            var bursts = new ParticleSystem.Burst[emission.burstCount];
            emission.GetBursts(bursts);
            emission.rateOverDistance = 0f;
            if (key == "rimesweep.ground")
            {
                main.startLifetime = .50f;
                main.duration = life - .50f;
                FxPool.KnightBurst(p, 2);
                emission.rateOverTime = 6f;
            }
            else
            {
                // Most stock prefabs are demo loops or sub-emitters. Preserve their
                // burst counts where present and play the retained systems directly.
                emission.rateOverTime = 0f;
                for (int i = 0; i < bursts.Length; i++)
                {
                    bursts[i].time = 0f;
                    bursts[i].cycleCount = 1;
                }
                if (bursts.Length > 0) emission.SetBursts(bursts);
                else FxPool.KnightBurst(p, (short)(name.Contains("Debris") || name.Contains("Dust") ? 5 : 1));
            }

            if (key == "cleave.primary" && name == "Slash") return;
            if (key == "bonebreaker.boot")
            {
                var shape = p.shape; shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.rotation = Vector3.zero; shape.angle = 30f;
            }
            if (key == "bonebreaker.foe")
            {
                int count = bursts.Length == 0 ? 8 : Mathf.RoundToInt(bursts[0].count.Evaluate(0f, .5f));
                FxPool.KnightBurst(p, (short)Mathf.Clamp(count * 2, 1, short.MaxValue));
            }
            if (key == "bonebreaker.primary")
            {
                p.transform.localPosition = Vector3.up * (name == "fall" ? .34f : .18f);
                main.gravityModifier = 0;
                main.startSpeedMultiplier *= .35f;
                main.startSize3D = true;
                main.startSizeY = .55f;
            }
            if (key == "shatterblow.primary") IceRow(p, name);
            if (key == "gravequake.ground" && name == "FX_GroundCrack_01")
            {
                main.startSpeed = 0;
                var shape = p.shape; shape.enabled = false;
                var size = p.sizeOverLifetime;
                size.enabled = true;
                size.separateAxes = false;
                size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(
                    new Keyframe(0, .60f), new Keyframe(.08f / life, 1f), new Keyframe(1f, 1f)));
                FxPool.KnightBurst(p);
            }
            if (key == "gravequake.spikes" && name is "main" or "sides")
            {
                var velocity = p.velocityOverLifetime;
                velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.Local;
                velocity.x = 0;
                velocity.y = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0, 4), new Keyframe(.15f, 0), new Keyframe(.60f, 0), new Keyframe(1, -3)));
                velocity.z = .1f;
                main.startSpeed = 0;
            }
        }

        static void IceRow(ParticleSystem p, string name)
        {
            var main = p.main;
            p.transform.localPosition = Vector3.zero;
            p.transform.localRotation = Quaternion.identity;
            if (name == "FX_ShardIce_Shooting_01")
            {
                main.startLifetime = .12f;
                main.startSpeed = 2.8f / (.5f * .12f);
                var cone = p.shape;
                cone.position = Vector3.zero; cone.rotation = Vector3.zero;
                cone.angle = 0; cone.radius = .015f;
                FxPool.KnightBurst(p);
                return;
            }

            // The Synty carrier normally leaves the other emitters at its death point.
            // Seat their stock particles along the ground path instead of playing that end burst.
            main.startLifetime = name.Contains("Dust") ? .38f : .48f;
            var shape = p.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.position = Vector3.zero;
            shape.scale = new Vector3(name.Contains("Debris") ? .9f : .5f, .04f, .08f);
            main.startSpeed = 0f;
            if (name.Contains("Blast") || name.Contains("Dust")) main.startSizeMultiplier *= .24f;
            if (name.Contains("Blast") || name.Contains("Dust")) main.startSizeXMultiplier *= .24f;
            if (name.Contains("Blast") || name.Contains("Dust")) main.startSizeYMultiplier *= .24f;
            if (name.Contains("Blast") || name.Contains("Dust")) main.startSizeZMultiplier *= .24f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = p.emission;
            emission.SetBursts(Array.Empty<ParticleSystem.Burst>());
        }

        static void PaintRenderer(KnightFxMotion motion, Renderer renderer, string key, Paint paint)
        {
            var source = renderer.sharedMaterial;
            if (!source) return;
            var particles = renderer as ParticleSystemRenderer;
            var p = particles ? particles.GetComponent<ParticleSystem>() : null;
            bool hovlMesh = particles && particles.renderMode == ParticleSystemRenderMode.Mesh &&
                source.HasProperty("_AddColor") && source.HasProperty("_Dissolve");
            bool facet = particles && particles.renderMode == ParticleSystemRenderMode.Mesh &&
                (source.HasProperty("_ColorLight") || source.HasProperty("_ColorTip") ||
                 key is "shatterblow.frozen" or "gravequake.primary" or "gravequake.foe" ||
                 key == "shatterblow.primary" && !renderer.name.Contains("Blast") && !renderer.name.Contains("Dust") ||
                 key == "headsmansleap.primary" && renderer.name != "SmokeDark");
            if (key == "bonebreaker.foe") facet = true;

            Material material;
            float gain = 0f;
            if (hovlMesh && !facet)
            {
                material = new Material(source);
                bool dark = key == "harvest.primary" || renderer.name == "SlashSmoke";
                gain = dark ? .18f : .65f;
                material.SetFloat("_Emission", gain);
                material.SetColor("_AddColor", paint.dark);
                var main = p.main; main.startColor = Color.white;
                var color = p.colorOverLifetime;
                color.enabled = true;
                color.color = new ParticleSystem.MinMaxGradient(Gradient(paint.light, paint.body, paint.dark, paint.alpha));
            }
            else if (facet)
            {
                material = new Material(catalogue.facetShader);
                material.SetColor("_ColorLight", paint.light);
                material.SetColor("_ColorMid", paint.body);
                material.SetColor("_ColorDark", paint.dark);
                material.SetColor("_BurnColor", paint.body * .20f);
                material.SetColor("_RimColor", paint.light * .06f);
                gain = .06f * Peak(paint.light);
                SetData(p, fade: !(key == "gravequake.spikes" && renderer.name is "main" or "sides"));
            }
            else
            {
                material = new Material(catalogue.spriteShader);
                var mask = BodyTexture(source);
                if (mask) material.mainTexture = mask;
                material.SetFloat("_Cut", .03f);
                material.SetFloat("_Opaque", 1f);
                material.SetFloat("_Alpha", paint.alpha);
                material.SetColor("_ColorCore", paint.light);
                material.SetColor("_ColorMid", paint.body);
                material.SetColor("_ColorEdge", paint.dark);
                gain = Mathf.Max(Peak(paint.light), Peak(paint.body), Peak(paint.dark));
                bool cleave = key == "cleave.primary" && renderer.name == "Core";
                if (p) SetData(p, fade: key != "gravequake.ground" || renderer.name != "FX_GroundCrack_01",
                    wipe: cleave ? 320f / 360f : 1f);
                if (cleave)
                {
                    material.SetFloat("_MidAt", .22f);
                    material.SetFloat("_Wipe", 1f);
                }
            }

            if (p)
            {
                var speedColor = p.colorBySpeed; speedColor.enabled = false;
                if (!hovlMesh || facet)
                {
                    particles.enableGPUInstancing = false;
                    particles.SetActiveVertexStreams(new List<ParticleSystemVertexStream> {
                        ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV
                    });
                }
            }
            material.name = source.name + " (Knight)";
            renderer.sharedMaterials = new[] { material };
            motion.Own(renderer, material, gain);
        }

        internal static Texture BodyTexture(Material source)
        {
            foreach (string name in new[] { "_MainTexture", "_MainTex", "_BaseMap", "_Albedo_Map" })
                if (source.HasProperty(name) && source.GetTexture(name) is Texture texture) return texture;
            return null;
        }

        static float Peak(Color c) => Mathf.Max(c.r, c.g, c.b);

        static Gradient Gradient(Color light, Color body, Color dark, float alpha)
        {
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(body, 0), new GradientColorKey(light, .30f),
                new GradientColorKey(body, .55f), new GradientColorKey(dark, 1) },
                new[] { new GradientAlphaKey(alpha, 0), new GradientAlphaKey(alpha, .55f), new GradientAlphaKey(0, 1) });
            return gradient;
        }

        static void SetData(ParticleSystem p, bool fade, float wipe = 1f)
        {
            var main = p.main; main.startColor = new Color(1f, 1f, wipe, 1f);
            var color = p.colorOverLifetime; color.enabled = fade;
            if (fade) color.color = new ParticleSystem.MinMaxGradient(Gradient(Color.white, Color.white, Color.white, 1));
        }

        // The existing contact callback still reports timing. The wind-up owns the two prefab instances.
        internal static void FlurryCut(Hero hero, float cast, float contact, float reach,
            List<(float time, Vector3 center, Vector3 inner, Vector3 outer)> samples)
            => hero.ShowKnightFlurryFx(cast, contact == hero.TechniqueContactTime ? 0 : 1);

        internal static float Lead(string skill) => skill switch
        {
            Rime or Cleave => .12f, Shatter => .10f, Thrust => .03f, Flurry => .08f, _ => 0f
        };

        internal static GameObject Swing(Hero hero, string skill, Vector3 aim, int cut)
        {
            var at = hero.transform.position;
            var rot = Face(aim);
            string role = skill == Shatter ? ".blade" : ".primary";
            var scale = skill switch
            {
                Rime => Vector3.one * 1.2f,
                Thrust => new Vector3(1, 1, 1.3f),
                Flurry => Vector3.one * 1.15f,
                _ => Vector3.one
            };
            float life = skill switch
            {
                Rime => .34f, Shatter => .18f, Thrust => .20f, Flurry => cut == 0 ? .74f : .24f, _ => .30f
            };
            return Play(skill + role, at, rot, scale, life, motion => motion.OnBlade(hero, skill, aim, cut));
        }

        internal static void RimeWake(Vector3 at, Vector3 aim, float reach, float angle, float seconds)
        {
            for (int i = 0; i < 9; i++)
            {
                var facing = Face(aim) * Quaternion.Euler(0, Mathf.Lerp(-angle / 2, angle / 2, i / 8f), 0);
                Play(Rime + ".ground", Ground(at + facing * Vector3.forward * reach), facing, 1f, seconds,
                    motion => motion.Fade(seconds - .50f));
            }
        }

        internal static void ShatterGround(Vector3 at, Vector3 aim)
            => Play(Shatter + ".primary", Ground(at), Face(aim), .5f, .60f, motion => motion.IceFront());

        internal static void ShatterBurst(Vector3 at, Vector3 aim)
            => Later(.04f, () => Play(Shatter + ".frozen", at, Face(aim), 1f, .70f));

        internal static void MarkingTip(Vector3 at, Vector3 aim)
            => Play(Thrust + ".tip", at, Face(aim), 1f, .20f);

        internal static void LeapLanding(Vector3 at, Vector3 aim)
        {
            at = Ground(at);
            Play(Leap + ".primary", at, Face(aim), 1.4f, .45f);
            // The ground skirt is optional. The retained radial spikes already give the landing its full silhouette.
        }

        internal static void Boot(Vector3 at, Vector3 aim)
        {
            Play(Bone + ".primary", Ground(at + aim * .60f), Face(aim), new Vector3(.8f, .30f, .8f), .60f,
                motion => motion.Slide(aim * 1.60f, .20f));
            Play(Bone + ".boot", at, Face(aim), 1f, .30f, motion => motion.BootFlash());
        }

        internal static void QuakePlant(Vector3 at, Quaternion yaw)
        {
            at = Ground(at);
            Play(Quake + ".ground", at, yaw, new Vector3(1.3f, 1f, 1.3f), 1.48f, motion => motion.Crack());
            Play(Quake + ".primary", at, yaw, .5f, .50f);
        }

        internal static void QuakeSpikes(Vector3 at, Vector3 hero, Quaternion yaw, IReadOnlyList<Enemy> foes, bool after)
        {
            int count = after ? 3 : 5;
            var spots = new List<(Vector3 point, Vector3 outward, float radius)>(count);
            for (int i = 0; i < count; i++)
            {
                var outward = yaw * Quaternion.Euler(0, i * 360f / count + RandomRange(-20f, 20f), 0) * Vector3.forward;
                float radius = RandomRange(1.8f, 3.2f);
                Vector3 point = at + outward * radius;
                var near = foes.Where(e => e && e.Alive && Flat(e.Pos - hero).sqrMagnitude >= .64f)
                    .OrderBy(e => Flat(e.Pos - point).sqrMagnitude).FirstOrDefault();
                if (near && Flat(near.Pos - point).sqrMagnitude <= .36f) point = near.Pos;
                if (Flat(point - hero).sqrMagnitude < .64f) point = at + outward * 3.2f;
                spots.Add((Ground(point), outward, radius));
            }
            int index = 0;
            foreach (var spot in spots.OrderBy(item => item.radius))
            {
                float delay = Mathf.Lerp(.09f, .17f, index++ / (float)(count - 1));
                var rotation = Face(spot.outward) * Quaternion.Euler(12, 0, 0);
                Later(delay, () => Play(Quake + ".spikes", spot.point, rotation, 1f, 1f - delay));
            }
        }

        internal static void HarvestSpin(Hero hero, Vector3 at, Vector3 aim)
            => Play(Harvest + ".primary", at + Vector3.up * 1.1f, Face(aim), 1f, .50f,
                motion => motion.OnBlade(hero, Harvest, aim, 0));

        internal static void CleaveGround(Vector3 centre, Vector3 aim, float reach)
        {
            for (int i = 0; i < 7; i++)
            {
                var facing = Face(aim) * Quaternion.Euler(0, Mathf.Lerp(-55f, 55f, i / 6f), 0);
                Play(Cleave + ".ground", Ground(centre + facing * Vector3.forward * reach), facing, 1f, .30f);
            }
        }

        internal static void Hits(string skill, IEnumerable<Enemy> hit, Vector3 origin, Vector3 aim, int cut = 0,
            HashSet<Enemy> alreadyShown = null, float sweep = 1f, bool repeat = false)
        {
            int cap = skill == Harvest ? 8 : 10;
            int shown = 0;
            var nearest = hit.Where(e => e).Distinct().OrderBy(e => Flat(e.Pos - origin).sqrMagnitude).ToArray();
            foreach (var e in nearest)
            {
                if (shown >= cap) break;
                if (alreadyShown != null)
                {
                    bool known = alreadyShown.Contains(e);
                    if ((known && !repeat) || (!known && alreadyShown.Count >= cap)) continue;
                    alreadyShown.Add(e);
                }
                shown++;
                var at = e.Pos;
                Vector3 outward = Direction(Flat(at - origin), aim);
                float angle = Vector3.SignedAngle(aim, outward, Vector3.up);
                float delay = skill switch
                {
                    Rime => .060f * Mathf.InverseLerp(-100f, 100f, angle * sweep),
                    Thrust => .025f * Mathf.Max(0, Vector3.Dot(at - origin, aim)),
                    Leap => .030f,
                    Harvest => Hero.KnightHarvestDuration * (Mathf.Repeat(angle, 360f) / 360f),
                    _ => 0f
                };
                Quaternion facing = Face(skill is Rime or Leap ? outward : aim);
                if (skill == Bone) facing = Face(Direction(Flat(e.knock), outward));
                if (skill == Flurry) facing *= Quaternion.Euler(0, 0, cut == 0 ? 25f : -25f);
                if (skill == Quake) at = Ground(at);
                else at += Vector3.up * (skill == Bone ? .72f : .85f);
                var (scale, life) = skill switch
                {
                    Rime => (1f, .55f), Shatter => (.50f, .16f), Thrust => (1f, .50f), Leap => (.60f, .20f),
                    Flurry => (.70f, .20f), Bone => (1.3f, .60f), Quake => (1f, .40f), Harvest => (.60f, .35f),
                    _ => (1.5f, .20f)
                };
                Later(delay, () => Play(skill + ".foe", at, facing, scale, life));
            }
        }

        static void Later(float delay, Action play)
        {
            if (delay <= 0) { play(); return; }
            Battle.After(delay, () => { if (Battle.I && !Battle.I.over) play(); });
        }
    }

    public partial class Hero
    {
        float knightCleaveStart = float.NegativeInfinity;
        float knightFlurryStart = float.NegativeInfinity;
        int knightFlurryCount;
        GameObject knightFirstCut;

        internal float KnightCastStart => atkStart;

        internal void WindUpKnightFx(string skill)
        {
            if (KnightFx.Lead(skill) > 0)
                StartCoroutine(WatchKnightFx(skill, atkStart));
        }

        IEnumerator WatchKnightFx(string skill, float cast)
        {
            int index = 0;
            while (TechniqueCast && atkStart == cast && !Dead && castSkill.def.id == skill)
            {
                float marker = index == 0 ? curHitAt : techniqueTake.more[index - 1];
                if (marker - anim.Time <= KnightFx.Lead(skill) * Mathf.Max(.1f, anim.Speed))
                {
                    if (skill != KnightFx.Flurry)
                    {
                        KnightFx.Swing(this, skill, castAim, 0);
                        yield break;
                    }
                    ShowKnightFlurryFx(cast, index++);
                    if (index > techniqueTake.more.Length) yield break;
                }
                yield return null;
            }
        }

        internal void ShowKnightFlurryFx(float cast, int index)
        {
            if (knightFlurryStart != cast)
            {
                knightFlurryStart = cast;
                knightFlurryCount = 0;
                knightFirstCut = null;
            }
            if (index < knightFlurryCount) return;
            knightFlurryCount = index + 1;
            var go = KnightFx.Swing(this, KnightFx.Flurry, castAim, index);
            if (index == 0) knightFirstCut = go;
        }

        internal void EndKnightFirstCut()
        {
            if (knightFirstCut) knightFirstCut.GetComponent<KnightFxMotion>().EndFirstCut();
            knightFirstCut = null;
        }

        internal void UpdateKnightCleaveWindup()
        {
            if (Abilities.SandboxCleaveNext && !fired && (curHitAt - anim.Time) <= KnightFx.Lead(KnightFx.Cleave) * anim.Speed)
                ShowKnightCleaveFx(transform.position, aim, 0, 0);
        }

        internal void ShowKnightCleaveFx(Vector3 origin, Vector3 direction, float reach, float angle)
        {
            if (knightCleaveStart == atkStart) return;
            knightCleaveStart = atkStart;
            KnightFx.Swing(this, KnightFx.Cleave, direction, 0);
        }

        internal float KnightSweepDirection => techniqueBladeFx?.SwingDirection() ?? 1f;

        internal Vector3 KnightBoot(Vector3 origin, Vector3 direction)
        {
            var animator = body ? body.animator : null;
            if (!animator || !animator.isHuman) return origin + direction * .85f + Vector3.up * .20f;
            var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            if (!right && !left) return origin + direction * .85f + Vector3.up * .20f;
            if (!right) return left.position;
            if (!left) return right.position;
            return Vector3.Dot(right.position - left.position, direction + Vector3.up * .5f) > 0f
                ? right.position : left.position;
        }

        internal static Vector3 KnightPlant(WeaponContact pose, Vector3 origin, Vector3 direction)
            => pose.valid && Vector3.Dot(pose.head - origin, direction) >= .8f ? pose.head : origin + direction * 1.2f;
    }
}
