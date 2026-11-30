#if GM_SANDBOX
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Gravemarch.Core
{
    internal static class KnightFx
    {
        internal const string Rime = "rimesweep", Shatter = "shatterblow", Thrust = "markingthrust",
            Leap = "headsmansleap", Flurry = "rendingflurry", Bone = "bonebreaker", Quake = "gravequake",
            Harvest = "harvest", Cleave = "cleave";
        static readonly (string skill, string roles)[] Kits = {
            (Rime, "primary foe ground"), (Shatter, "primary foe ground frozen"), (Thrust, "primary foe"),
            (Leap, "primary foe ground"), (Flurry, "primary foe"), (Bone, "primary foe"),
            (Quake, "primary foe ground"), (Harvest, "primary foe"), (Cleave, "primary foe ground")
        };
        static readonly Dictionary<string, KnightFxSources.Source> sources = new(StringComparer.Ordinal);
        static KnightFxSources catalogue;
        static KnightFxMotion leapTrail;

        internal static bool Begin(bool writeReport)
        {
            catalogue = UnityEngine.Object.FindAnyObjectByType<KnightFxSources>();
            sources.Clear();
            var errors = new List<string>();
            if (!catalogue || !catalogue.spriteShader || !catalogue.fractureShader || !catalogue.fractureVolume)
                errors.Add("The sandbox effect catalogue or its render assets are missing.");
            if (catalogue && catalogue.sources != null)
                foreach (var source in catalogue.sources)
                    if (source != null && !sources.TryAdd(source.key, source)) errors.Add("Repeated effect key " + source.key);

            var report = new StringBuilder();
            var expectedKeys = new HashSet<string>(StringComparer.Ordinal);
            var owners = new Dictionary<GameObject, (string path, SortedSet<string> skills)>();
            foreach (var (skill, roles) in Kits)
            {
                var paths = new List<string>();
                foreach (string role in roles.Split(' '))
                {
                    string key = skill + "." + role;
                    expectedKeys.Add(key);
                    var prefab = Resolve(key);
                    if (!prefab)
                    {
                        errors.Add("Missing effect " + key);
                        paths.Add("(missing " + key + ")");
                        continue;
                    }
                    string path = sources[key].path;
                    paths.Add(path);
                    if (!owners.TryGetValue(prefab, out var info))
                        owners.Add(prefab, info = (path, new SortedSet<string>(StringComparer.Ordinal)));
                    info.skills.Add(skill);
                }
                report.AppendLine(skill + " -> " + string.Join(" | ", paths));
            }
            foreach (string key in sources.Keys)
                if (!expectedKeys.Contains(key)) errors.Add("Unlisted effect key " + key);
            var duplicates = owners.Values.Where(v => v.skills.Count > 1)
                .Select(v => v.path + " [" + string.Join(", ", v.skills) + "]")
                .OrderBy(line => line, StringComparer.Ordinal).ToArray();
            if (duplicates.Length > 0) errors.Add("Duplicate prefab assignments: " + string.Join("; ", duplicates));
            report.AppendLine("DUPLICATES: " + (duplicates.Length == 0 ? "none" : string.Join("; ", duplicates)));
            if (writeReport)
            {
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
            foreach (string error in errors) Debug.LogError("[Knight FX] " + error);
            return errors.Count == 0;
        }

        internal static GameObject Resolve(string key)
            => sources.TryGetValue(key, out var source) ? source.prefab : null;

        static Color Ink(uint rgb) => ((Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255)).linear;
        static Quaternion Face(Vector3 aim) => Quaternion.LookRotation(aim);
        static Vector3 Ground(Vector3 at)
        {
            at.y = Horde.GroundY(at, at.y) + .035f;
            return at;
        }

        static GameObject Play(string skill, string role, Vector3 at, Quaternion rotation, Vector3 scale, float life,
            string layers, Action<Renderer> configure, Action<GameObject> onSpawn = null)
        {
            return FxPool.PlayOwnedKnight(skill + "." + role, at, rotation, scale, life, go =>
            {
                var keep = layers.Split('|');
                foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
                {
                    bool retained = Array.IndexOf(keep, renderer.name) >= 0;
                    renderer.enabled = retained;
                    if (renderer.TryGetComponent<ParticleSystem>(out var p))
                    {
                        var main = p.main;
                        main.simulationSpace = ParticleSystemSimulationSpace.Local;
                        main.prewarm = false;
                        var subEmitters = p.subEmitters; subEmitters.enabled = false;
                        var lights = p.lights; lights.enabled = false;
                        var trails = p.trails; trails.enabled = false;
                        FxPool.KeepKnightLayers(p, retained);
                    }
                    if (retained) configure(renderer);
                }
                foreach (var animator in go.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
                foreach (var collider in go.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            }, onSpawn);
        }

        static void Pinned(ParticleSystem p, float duration, float diameter = 0f)
        {
            FxPool.KnightParticle(p, duration, diameter);
            var main = p.main;
            main.startSpeed = 0;
            main.startRotation3D = false;
            main.startRotation = 0;
            var shape = p.shape; shape.enabled = false;
            var velocity = p.velocityOverLifetime; velocity.enabled = false;
            var force = p.forceOverLifetime; force.enabled = false;
            var rotation = p.rotationOverLifetime; rotation.enabled = false;
            var size = p.sizeOverLifetime; size.enabled = false;
            var inherit = p.inheritVelocity; inherit.enabled = false;
            var noise = p.noise; noise.enabled = false;
            var collision = p.collision; collision.enabled = false;
            var colorBySpeed = p.colorBySpeed; colorBySpeed.enabled = false;
            var sizeBySpeed = p.sizeBySpeed; sizeBySpeed.enabled = false;
            main.gravityModifier = 0;
            FxPool.KnightBurst(p);
        }

        static void Spray(ParticleSystem p, float life, float size, float speed, short count, float opacity, float fadeHold = .15f)
        {
            Pinned(p, life, size);
            var main = p.main; main.startSpeed = speed;
            var shape = p.shape; shape.enabled = true;
            FxPool.KnightBurst(p, count);
            FxPool.KnightFade(p, opacity, fadeHold);
        }

        static void Shrink(ParticleSystem p)
        {
            var size = p.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = false;
            size.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(.50f, 1f), new Keyframe(1f, 0f)));
        }

        static void SpriteInk(Renderer renderer, uint core, uint mid, uint edge, string textureProperty = null,
            float opacity = 1f, float opaque = .82f)
        {
            if (textureProperty != null)
            {
                var source = renderer.sharedMaterial;
                var mask = source.GetTexture(textureProperty);
                var material = new Material(catalogue.spriteShader) { name = source.name + " (Knight)", mainTexture = mask };
                material.SetFloat("_Cut", .025f);
                material.SetFloat("_Opaque", opaque);
                material.SetFloat("_Alpha", opacity);
                renderer.sharedMaterial = material;
                Motion(renderer.transform).Own(material);
                if (renderer is ParticleSystemRenderer particles)
                {
                    particles.enableGPUInstancing = false;
                    particles.SetActiveVertexStreams(new List<ParticleSystemVertexStream> {
                        ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV
                    });
                }
            }
            FxPool.KnightInk(renderer, Ink(core), Ink(mid), Ink(edge));
        }

        // A clone is prepared inside FxPool's inactive staging object.
        internal static KnightFxMotion Motion(Transform node)
        {
            while (node.parent && node.parent.name != "[FxStaging]") node = node.parent;
            return node.GetComponent<KnightFxMotion>() ?? node.gameObject.AddComponent<KnightFxMotion>();
        }

        internal static void Foe(string skill, Vector3 at, Vector3 aim)
        {
            string layers = skill switch {
                Rime => "ImpactGlowLight|ImpactFlakes", Shatter => "star", Thrust => "core",
                Leap => "ImpactShape", Flurry => "fin_line|fin_sparks", Bone => "fin_flash|dust",
                Quake => "FX_Impact_Stone_01|FX_Impact_Dust_01", Harvest => "splat",
                Cleave => "fin_flash|fin_sparks", _ => throw new ArgumentOutOfRangeException(nameof(skill))
            };
            float life = skill is Rime or Quake ? .25f : skill is Bone or Flurry or Cleave ? .17f : .08f;
            if (skill == Quake) at = Ground(at);
            Play(skill, "foe", at, Face(aim), Vector3.one, life, layers, renderer =>
            {
                var p = renderer.GetComponent<ParticleSystem>();
                var t = p.transform;
                if (t.parent && t.parent.name == "[FxStaging]") t.localRotation = Quaternion.identity;
                else { t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity; }
                Pinned(p, .079f);
                FxPool.KnightFade(p, 1f, .1f);
                switch (skill)
                {
                    case Rime:
                        if (p.name == "ImpactGlowLight")
                        {
                            FxPool.KnightParticle(p, .079f, .38f);
                            SpriteInk(renderer, 0xE2F7FF, 0xB7E8FF, 0x64889D, "_MainTex", opaque: .15f);
                        }
                        else
                        {
                            Spray(p, .24f, .055f, .62f, 4, .42f);
                            SpriteInk(renderer, 0xE2F7FF, 0x64889D, 0x4389BC, "_MainTex");
                        }
                        break;
                    case Shatter:
                        FxPool.KnightParticle(p, .079f, .45f);
                        SpriteInk(renderer, 0xD9F4FF, 0xACDCF7, 0x5CA7D4);
                        break;
                    case Thrust:
                        FxPool.KnightParticle(p, .079f, .40f);
                        SpriteInk(renderer, 0xC1B5F4, 0x8061D7, 0x151029);
                        break;
                    case Leap:
                        FxPool.KnightParticle(p, .079f, .45f);
                        SpriteInk(renderer, 0xE0DCFF, 0x765ACC, 0x4C3A72, "_MainTex");
                        break;
                    case Flurry:
                        if (p.name == "fin_line")
                        {
                            var main = p.main; main.startSize3D = true;
                            main.startSizeX = .45f; main.startSizeY = .06f; main.startSizeZ = .06f;
                            SpriteInk(renderer, 0xE6D9D7, 0xB7A4A5, 0x59263A);
                        }
                        else
                        {
                            Spray(p, .15f, .028f, 1.25f, 4, .55f);
                            SpriteInk(renderer, 0x8B5269, 0x59263A, 0x4B172B);
                        }
                        break;
                    case Bone:
                        if (p.name == "fin_flash")
                        {
                            FxPool.KnightParticle(p, .079f, .42f);
                            SpriteInk(renderer, 0xF2E6CD, 0xD2C4AC, 0x8B806B);
                        }
                        else
                        {
                            Spray(p, .16f, .21f, 1.15f, 4, .62f);
                            var shape = p.shape; shape.shapeType = ParticleSystemShapeType.Cone;
                            shape.angle = 24f; shape.radius = .035f;
                            SpriteInk(renderer, 0xB6A891, 0x8B806B, 0x534B41);
                        }
                        break;
                    case Quake:
                        if (p.name == "FX_Impact_Dust_01")
                        {
                            Spray(p, .079f, .30f, 1.15f, 3, .92f);
                            SpriteInk(renderer, 0xF1E4CA, 0xCFC1A4, 0x534B41, "_MainTex");
                        }
                        else
                        {
                            Spray(p, .21f, .085f, .70f, 5, .78f);
                            Shrink(p);
                            RockInk(renderer, 0x534B41, 0x9F927B);
                        }
                        break;
                    case Harvest:
                        FxPool.KnightParticle(p, .079f, .48f);
                        SpriteInk(renderer, 0xCAB7BD, 0x4C1D32, 0x341022);
                        break;
                    case Cleave:
                        if (p.name == "fin_flash")
                        {
                            FxPool.KnightParticle(p, .079f, .40f);
                            SpriteInk(renderer, 0xF2EFE2, 0xB8C4C4, 0x7B8082);
                        }
                        else
                        {
                            Spray(p, .15f, .025f, 1.35f, 4, .55f);
                            SpriteInk(renderer, 0xC3C8C4, 0x929A98, 0x545A59);
                        }
                        break;
                }
            });
        }

        internal static void RimeSweep(Vector3 at, Vector3 aim, float reach, float angle, float direction)
            => Strip(Rime, "Core", at, Face(aim), reach, angle, .45f, .24f, direction, 0xB7E8FF, 0x4389BC, 0x24567D, "_MainTex");

        internal static void RimeWake(Vector3 at, Vector3 aim, float reach, float angle, float width, float seconds)
        {
            const float particleLife = .54f;
            var rotation = Face(aim);
            var centre = Ground(at);
            Play(Rime, "ground", centre, rotation, Vector3.one, seconds, "dust", r =>
            {
                var p = r.GetComponent<ParticleSystem>();
                p.transform.localPosition = Vector3.up * .07f;
                Spray(p, particleLife, .27f, .17f, 30, .48f);
                var main = p.main; main.duration = seconds - particleLife;
                var emission = p.emission; emission.rateOverTime = 34f;
                SpriteInk(r, 0x9DB5C0, 0x64889D, 0x3D5667);
            }, go =>
            {
                var p = go.GetComponentInChildren<ParticleSystem>();
                var shape = p.shape;
                var mesh = go.GetComponent<KnightFxMotion>()?.Mesh;
                if (!mesh) mesh = go.AddComponent<KnightFxMotion>().Mesh;
                KnightFxMotion.FillStrip(mesh, reach + width * .5f, angle, width, 1f);
                shape.shapeType = ParticleSystemShapeType.Mesh;
                shape.meshShapeType = ParticleSystemMeshShapeType.Triangle;
                shape.mesh = mesh;
                shape.randomDirectionAmount = .20f;
            });
        }

        internal static void ShatterCut(Vector3 origin, Vector3 aim, float reach)
        {
            var facing = Face(aim);
            var camera = CameraRig.I ? CameraRig.I.cam : null;
            // Roll around the chop line so the high camera sees the band and the tip stays on aim.
            float side = camera ? Vector3.Dot(camera.transform.position - origin, facing * Vector3.right) : 0f;
            var tilted = facing * Quaternion.AngleAxis(side < 0f ? -25f : 25f, Vector3.forward);
            Strip(Shatter, "Sword Slash 14", origin + Vector3.up * .18f, tilted, reach, 88f, .67f, .29f,
                1f, 0xFFFFFF, 0xB3E9FF, 0x549DDC, "_MainTexture");

            ShatterGround(Ground(origin + aim * reach), facing);
        }

        static void ShatterGround(Vector3 landing, Quaternion facing)
        {
            const float length = 2.8f, life = .54f;
            Play(Shatter, "ground", landing, facing, Vector3.one, life, "puffs|spikes|star", r =>
            {
                var p = r.GetComponent<ParticleSystem>();
                var renderer = (ParticleSystemRenderer)r;
                if (r.name == "star")
                {
                    p.transform.localPosition = Vector3.up * .55f;
                    Pinned(p, .23f, 1.24f);
                    FxPool.KnightFade(p, 1f, .36f);
                    return;
                }

                bool spikes = r.name == "spikes";
                p.transform.localPosition = new Vector3(0f, spikes ? .22f : .08f, -length * .5f);
                renderer.pivot = Vector3.zero;
                renderer.renderMode = spikes ? ParticleSystemRenderMode.Billboard : ParticleSystemRenderMode.HorizontalBillboard;
                Spray(p, life, spikes ? .52f : .50f, spikes ? 1.55f : .10f,
                    spikes ? (short)12 : (short)18, spikes ? 1f : .80f, fadeHold: .62f);
                var shape = p.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(.58f, length - .52f, .025f);
                shape.position = Vector3.zero;
                shape.rotation = new Vector3(-90f, 0f, 0f);
                shape.randomDirectionAmount = 0f;
                shape.sphericalDirectionAmount = 0f;
                shape.alignToDirection = false;
            });
        }

        internal static void ShatterBurst(Vector3 at, Vector3 aim, float radius)
        {
            float spread = radius * (2f / 4.5f);
            Play(Shatter, "frozen", Ground(at), Face(aim), new Vector3(spread, .25f, spread), .45f,
                "FX_ShardIce_Explosion_01|FX_ShardIce_Smaller_01|FX_ShardIce_Debris_End_01|FX_ShardIce_Debris_End_02", r =>
            {
                var p = r.GetComponent<ParticleSystem>();
                bool debris = p.name.Contains("Debris", StringComparison.Ordinal);
                if (debris) Spray(p, .45f, .30f, 2.15f, 5, .8f);
                else
                {
                    Pinned(p, .45f);
                    FxPool.KnightFade(p, 1f, .42f);
                    p.transform.localRotation = Quaternion.identity;
                }
                Shrink(p);
                var properties = new MaterialPropertyBlock();
                r.GetPropertyBlock(properties);
                var edge = Ink(0xB7E8FF) * .30f;
                properties.SetColor("_EmissionColor", edge);
                properties.SetColor("_Emission_Color", edge);
                r.SetPropertyBlock(properties);
            });
        }

        internal static void MarkingLine(Vector3 origin, Vector3 aim, float reach)
        {
            Play(Thrust, "primary", origin, Face(aim), new Vector3(.34f / .45f, .34f / .45f, reach / 3.4f), .23f,
                "fin_streak", r =>
                {
                    var p = r.GetComponent<ParticleSystem>();
                    Pinned(p, .23f);
                    FxPool.KnightFade(p, 1f, .33f);
                    SpriteInk(r, 0xC1B5F4, 0x8061D7, 0x35235D);
                });
        }

        internal static void StartLeap(Hero hero)
        {
            var go = Play(Leap, "primary", hero.transform.position, Quaternion.identity, Vector3.one, 2f, "TrailDark", r =>
            {
                var t = (TrailRenderer)r;
                t.transform.localPosition = Vector3.zero;
                t.alignment = LineAlignment.View;
                t.textureMode = LineTextureMode.Stretch;
                t.widthCurve = new AnimationCurve(new Keyframe(0f, .92f), new Keyframe(.55f, 1f), new Keyframe(1f, .20f));
                t.widthMultiplier = .42f;
                t.time = 2f;
                t.emitting = false;
                t.autodestruct = false;
                t.startColor = Color.white;
                t.endColor = Color.white;
                SpriteInk(t, 0x977DE3, 0x3F2C76, 0x2B1C53, "_MainTex");
            }, instance =>
            {
                leapTrail = instance.GetComponent<KnightFxMotion>();
                leapTrail.FollowLeap(hero, instance.GetComponentsInChildren<TrailRenderer>(true).First(t => t.name == "TrailDark"));
            });
            if (!go) leapTrail = null;
        }

        internal static void EndLeap()
        {
            if (leapTrail && leapTrail.isActiveAndEnabled) leapTrail.EndLeap();
            leapTrail = null;
        }

        internal static void LeapLanding(Vector3 at, float reach)
        {
            float spread = reach * (2f / 7f);
            Play(Leap, "ground", Ground(at), Quaternion.identity, new Vector3(spread, .07f, spread), .35f,
                "FX_MagicBlast_Ground_02", r =>
                {
                    var p = r.GetComponent<ParticleSystem>();
                    Pinned(p, .35f);
                    var main = p.main;
                    main.startSize3D = true; main.startSizeX = 7f; main.startSizeY = 8f; main.startSizeZ = 7f;
                    FxPool.KnightFade(p, .85f, .30f);
                    SpriteInk(r, 0x9E86E5, 0x4C3A72, 0x322443, "_MainTex");
                });
        }

        internal static void FlurryCut(Vector3 at, Vector3 aim, float reach, float angle, float direction)
            => Strip(Flurry, "FX_Slash_Large_01", at, Face(aim), reach, angle, .30f, .14f, direction,
                0x8B5269, 0x4B172B, 0x2F1120, "_MainTex");

        internal static void Boot(Vector3 origin, Vector3 aim, float reach)
        {
            float scale = reach / 2.4f;
            Play(Bone, "primary", Ground(origin) + Vector3.up * .21f, Face(aim), new Vector3(scale, .19f, scale), .20f,
                "FX_EnergyPush_01", r =>
                {
                    var p = r.GetComponent<ParticleSystem>();
                    Spray(p, .20f, .13f, 12f, 24, .83f);
                    var shape = p.shape;
                    shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 30f; shape.radius = .035f;
                    shape.position = Vector3.zero; shape.rotation = Vector3.zero;
                    shape.randomDirectionAmount = 0f;
                    SpriteInk(r, 0xF1E4CA, 0xA99C82, 0x6F6351, "_MainTex");
                });
        }

        internal static void QuakePlant(Vector3 at)
        {
            Play(Quake, "primary", Ground(at), Quaternion.identity, Vector3.one, .35f,
                "FX_ShardRock_Debris_End_01|FX_ShardRock_Debris_End_02", r =>
                {
                    var p = r.GetComponent<ParticleSystem>();
                    Spray(p, .35f, .16f, 4.75f, 7, 1f);
                    var main = p.main; main.gravityModifier = 1.5f;
                    var shape = p.shape;
                    shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 17f; shape.radius = .075f;
                    shape.rotation = new Vector3(-90f, 0f, 0f);
                    Shrink(p);
                    RockInk(r, 0x534B41, 0xCFC1A4);
                });
        }

        static void RockInk(Renderer r, uint stone, uint edge)
        {
            var block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", Ink(stone));
            block.SetColor("_Color", Ink(stone));
            block.SetColor("_EmissionColor", Ink(edge) * .16f);
            r.SetPropertyBlock(block);
        }

        internal static void QuakeFracture(Vector3 at, float radius)
        {
            float diameter = radius * 2f;
            Play(Quake, "ground", Ground(at), Quaternion.identity, new Vector3(diameter, .96f, diameter), .79f,
                "FX_GroundCrack_01", r =>
                {
                    var p = r.GetComponent<ParticleSystem>();
                    Pinned(p, .79f, 1f);
                    FxPool.KnightFade(p, 1f, .34f);
                    var renderer = (ParticleSystemRenderer)r;
                    var mat = new Material(catalogue.fractureShader) {
                        name = "Knight ground fracture", mainTexture = r.sharedMaterial.GetTexture("_MainTex")
                    };
                    mat.SetColor("_Fissure", Ink(0x302821));
                    mat.SetColor("_Edge", Ink(0xD9BB87));
                    renderer.sharedMaterial = mat;
                    Motion(r.transform).Own(mat);
                    renderer.renderMode = ParticleSystemRenderMode.Mesh;
                    renderer.enableGPUInstancing = false;
                    renderer.mesh = catalogue.fractureVolume;
                    renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream> {
                        ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color,
                        ParticleSystemVertexStream.UV, ParticleSystemVertexStream.Center
                    });
                });
        }

        internal static void HarvestSpin(Hero hero, Vector3 origin, Vector3 aim, float reach)
        {
            Play(Harvest, "primary", origin + Vector3.up * .85f, Face(aim), Vector3.one, .36f, "VenomSlash", r =>
            {
                r.transform.localPosition = Vector3.zero;
                r.transform.localScale = Vector3.one;
                SpriteInk(r, 0x80526B, 0x42162B, 0x311022, "_Shape2Tex");
                r.GetComponent<MeshFilter>().sharedMesh = Motion(r.transform).Mesh;
            }, go => go.GetComponent<KnightFxMotion>().Spin(hero, reach));
        }

        internal static void CleaveArc(Vector3 origin, Vector3 aim, float reach, float angle, float direction)
        {
            Play(Cleave, "primary", origin + Vector3.up * 1.12f, Face(aim), Vector3.one * reach, .22f, "fin_arc", r =>
            {
                var p = r.GetComponent<ParticleSystem>();
                Pinned(p, .22f, 1f);
                FxPool.KnightFade(p, 1f, .28f, .70f);
                SpriteInk(r, 0xEBECE1, 0xB8C4C4, 0x657476);
            }, go =>
            {
                var r = go.GetComponentInChildren<ParticleSystemRenderer>();
                var block = new MaterialPropertyBlock();
                r.GetPropertyBlock(block);
                block.SetFloat("_ArcDeg", angle);
                block.SetFloat("_Dir", direction);
                block.SetFloat("_Inner", Mathf.Clamp(1f - .38f / reach, .3f, .98f));
                block.SetFloat("_RimW", Mathf.Clamp(.14f / reach, .01f, .12f));
                r.SetPropertyBlock(block);
            });
        }

        internal static void CleaveGround(Vector3 at, Vector3 aim, float diameter)
        {
            Play(Cleave, "ground", Ground(at), Face(aim), new Vector3(diameter, 1f, diameter), .28f, "streaks|dust", r =>
            {
                var p = r.GetComponent<ParticleSystem>();
                bool streak = r.name == "streaks";
                p.transform.localPosition = Vector3.up * (streak ? .16f : .08f);
                p.transform.localRotation = Quaternion.identity;
                Spray(p, .28f, streak ? .065f : .14f, .78f, streak ? (short)11 : (short)14, streak ? .72f : .49f);
                var shape = p.shape;
                shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(.84f, .035f, .38f);
                shape.position = new Vector3(0, 0, -.10f); shape.rotation = Vector3.zero;
                shape.randomDirectionAmount = 0f;
                SpriteInk(r, 0xAAA9A1, 0x858783, 0x555752);
            });
        }

        static void Strip(string skill, string layer, Vector3 at, Quaternion rotation, float reach, float angle, float width,
            float life, float direction, uint core, uint mid, uint edge, string texture)
        {
            Play(skill, "primary", at, rotation, Vector3.one, life, layer, r =>
            {
                var p = r.GetComponent<ParticleSystem>();
                if (r.transform.parent && r.transform.parent.name != "[FxStaging]")
                    r.transform.SetParent(Motion(r.transform).transform, false);
                r.transform.localRotation = Quaternion.identity;
                r.transform.localScale = Vector3.one;
                r.transform.localPosition = Vector3.zero;
                Pinned(p, life, 1f);
                FxPool.KnightFade(p, 1f, .19f);
                var atlas = p.textureSheetAnimation; atlas.enabled = false;
                var particles = (ParticleSystemRenderer)r;
                particles.renderMode = ParticleSystemRenderMode.Mesh;
                particles.mesh = Motion(r.transform).Mesh;
                SpriteInk(r, core, mid, edge, texture);
            }, go =>
            {
                var mesh = go.GetComponent<KnightFxMotion>().Mesh;
                KnightFxMotion.FillStrip(mesh, reach, angle, width, direction,
                    overhead: skill == Shatter, swipeAtlas: skill == Flurry);
            });
        }
    }

    public partial class Hero
    {
        internal bool KnightLeapAirborne => TechniqueCast && castSkill.def.id == KnightFx.Leap && !fired;

        internal void ShowKnightFlurryFx(Vector3 aim, float reach, float angle)
        {
            AtWeaponContact(pose =>
            {
                float height = pose.valid ? Mathf.Clamp(pose.head.y - transform.position.y, .75f, 1.25f) : .93f;
                KnightFx.FlurryCut(transform.position + Vector3.up * height, aim, reach, angle, techniqueBladeFx.SwingDirection());
                // FlurryContact already queues its original sampled trace. Consume the samples
                // here so that the old trace falls through without creating its shared renderer.
                techniqueBladeFx.ClearSamples();
            });
        }

        internal void ShowKnightCleaveFx(Vector3 origin, Vector3 aim, float reach, float angle)
            => AtWeaponContact(_ => KnightFx.CleaveArc(origin, aim, reach, angle, techniqueBladeFx.SwingDirection()));
    }
}
#endif
