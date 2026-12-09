using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    internal static partial class KnightFxFork
    {
        const float FirstSize4 = 1.25f, FirstGain4 = 1.6f;
        const string BoneBreakSparks4 = "FX_Grenade_Flash_Ember_01";
        const string Needles = "bonebreaker.b.needles";
        const string BoneSplinterLayer4 = "FX_ShardVine_Debris_02";
        const string BoneDust4 = "bonebreaker.b.dust";
        const string GardenSpikeLayer4 = "main", GardenSideLayer4 = "sides";
        const string WardShock = "bulwark.b.shock";
        const string SeepShell = "aegis.a.shell";
        const string SeepDrops = "aegis.a.seep";
        const string DebtShell = "aegis.b.shell";
        const string ThickDebtShell = "aegis.b.thickshell";
        const float WardSparkLife = .52f, ShieldLife = 30f, SeepDropLife = .6f;
        const float BoneBreakLife4 = .86f, BoneLandingLife4 = .64f, BoneDustLife4 = .72f;
        // LaunchSpray submits the visual spokes from the left edge of its 70-degree fan.
        const float BoneFanHalfArc4 = 35f;
        static int boneFanFrame4 = -1, bloodlustFlameFrame4 = -1;
        static Vector3 boneFanStart4, boneFanFirstSpoke4;
        static readonly string[] SigilColours4 =
            { "_ColorCore", "_ColorLight", "_ColorMid", "_ColorDark", "_ColorEdge", "_Ink", "_Dark" };
        static readonly MaterialPropertyBlock block4 = new();
        static readonly AnimationCurve firstShieldSize4 = AnimationCurve.Linear(0f, FirstSize4, .32f / ShieldLife, 1f);
        static readonly Gradient steadyShield4 = ShieldBrightness4(false), firstShield4 = ShieldBrightness4(true);
        static readonly float[] roarDirections4 = { 0f, -23f, 23f };
        static readonly float[] seepDirections4 = { 15f, 89f, 165f, 232f, 303f };
        static Mesh seepWrap4, debtRib4;
        static Material secondWardRim;

        static bool Shape4(string role, GameObject go)
        {
            switch (role)
            {
                case BoneDust4:
                case "gravequake.b.fall":
                case "aegis.b.break":
                case WardShock:
                case SeepDrops:
                    break;
                case "bonebreaker.primary":
                    KeepParticles3(go, "FX_Grenade_Flash_01", BoneBreakSparks4);
                    break;
                case "bulwark.a.plate":
                    secondWardRim ??= Resources.Load<Material>("GMSecondWardRim");
                    if (secondWardRim)
                    {
                        var shield = go.GetComponent<MeshRenderer>();
                        shield.sharedMaterials = shield.sharedMaterials.Append(secondWardRim).ToArray();
                    }
                    goto case "bonebreaker.a.land";
                case "bonebreaker.a.land":
                    foreach (var collider in go.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                    return true;
                case Needles:
                    KeepParticles3(go, BoneSplinterLayer4);
                    break;
                case "gravequake.b.spikes":
                    KeepParticles3(go, GardenSpikeLayer4, GardenSideLayer4);
                    break;
                case SeepShell:
                case DebtShell:
                case ThickDebtShell:
                    ShapeAegisShell4(role, go);
                    return true;
                default:
                    return false;
            }

            foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = p.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                switch (role)
                {
                    case "aegis.b.break":
                        AirParticles3(p, 12, .48f, .24f, 4.1f, world: true);
                        Cone3(p, 79f, .31f, new Vector3(-90f, 0f, 0f));
                        TintPack3(p, new Color(.39f, .069f, .047f));
                        main.gravityModifier = 1.15f;
                        SoftFade3(p, .88f, .87f, hold: .34f);
                        break;
                    case "bonebreaker.primary" when p.emission.enabled:
                        bool sparks = p.name == BoneBreakSparks4;
                        AirParticles3(p, sparks ? (short)14 : (short)6, BoneBreakLife4,
                            sparks ? .22f : .82f, sparks ? 4.5f : 2.3f);
                        Cone3(p, sparks ? 34f : 43f, .34f, new Vector3(-23f, 0f, 0f));
                        main.startColor = sparks ? new Color(.98f, .96f, .87f) : new Color(.76f, .75f, .69f);
                        main.gravityModifier = sparks ? .36f : .06f;
                        if (sparks)
                        {
                            var streaks = p.GetComponent<ParticleSystemRenderer>();
                            streaks.lengthScale = 1.6f;
                            streaks.velocityScale = .06f;
                        }
                        SoftFade3(p, sparks ? .94f : .46f, .72f, hold: .53f);
                        break;
                    case BoneDust4:
                        ShapeBoneDust4(p);
                        break;
                    case Needles when p.name == BoneSplinterLayer4:
                        ForkArtLane2.PrepareManualParticles(p, .68f);
                        TintPack3(p, new Color(.99f, .96f, .86f));
                        main.gravityModifier = .76f;
                        main.maxParticles = 24;
                        main.startSize3D = true;
                        main.startRotation3D = true;
                        var spin = p.rotationOverLifetime;
                        spin.enabled = true;
                        spin.separateAxes = true;
                        spin.x = 2.4f;
                        spin.y = 5.2f;
                        spin.z = 3.8f;
                        FadeParticles4(p, .55f);
                        break;
                    case "gravequake.b.spikes" when p.name is GardenSpikeLayer4 or GardenSideLayer4:
                        ForkArtLane2.PrepareManualParticles(p, .8f);
                        main.simulationSpace = ParticleSystemSimulationSpace.Local;
                        main.startSize3D = true;
                        main.startRotation3D = true;
                        main.maxParticles = 3;
                        var growth = p.sizeOverLifetime;
                        growth.enabled = true;
                        growth.separateAxes = false;
                        growth.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, .32f, .16f, 1f));
                        break;
                    case WardShock:
                        bool spark = p.name == "GunImpactBigSparks";
                        FxPool.KeepKnightLayers(p, spark);
                        var sparkSubEmitters = p.subEmitters;
                        sparkSubEmitters.enabled = false;
                        if (spark) ShapeWardShock4(p);
                        break;
                    case SeepDrops:
                        bool drip = p.name == "drops";
                        FxPool.KeepKnightLayers(p, drip);
                        if (!drip) break;
                        p.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                        var sub = p.subEmitters;
                        sub.enabled = false;
                        var collision = p.collision;
                        collision.enabled = false;
                        main.simulationSpace = ParticleSystemSimulationSpace.World;
                        main.startSpeed = new ParticleSystem.MinMaxCurve(.65f, 1.15f);
                        main.gravityModifier = .65f;
                        main.startColor = Color.white;
                        var dripShape = p.shape;
                        dripShape.enabled = true;
                        dripShape.shapeType = ParticleSystemShapeType.Cone;
                        dripShape.angle = 12f;
                        dripShape.radius = .12f;
                        dripShape.rotation = new Vector3(90f, 0f, 0f);
                        FxPool.KnightParticle(p, SeepDropLife, .26f);
                        var dripRenderer = p.GetComponent<ParticleSystemRenderer>();
                        dripRenderer.renderMode = ParticleSystemRenderMode.Stretch;
                        dripRenderer.lengthScale = 1.5f;
                        dripRenderer.velocityScale = .015f;
                        FadeParticles4(p, .45f);
                        FxPool.KnightBurst(p, 3);
                        break;
                }
            }
            foreach (var light in go.GetComponentsInChildren<Light>(true)) light.enabled = false;
            return true;
        }

        static void ShapeBoneDust4(ParticleSystem p)
        {
            FxPool.KnightParticle(p, BoneDustLife4, .86f);
            var main = p.main;
            main.duration = BoneDustLife4;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.3f, 2.4f);
            var shape = p.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.rotation = new Vector3(-65f, 0f, 0f);
            shape.angle = 45f;
            shape.radius = .48f;
            var flow = p.velocityOverLifetime;
            flow.enabled = false;
            var noise = p.noise;
            noise.enabled = false;
            FxPool.KnightBurst(p, 7);
            SoftFade3(p, .40f, .68f, hold: .46f);
        }

        static void ShapeWardShock4(ParticleSystem p)
        {
            p.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var main = p.main;
            FxPool.KnightParticle(p, WardSparkLife, .32f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(.31f, .44f);
            main.startSize = new ParticleSystem.MinMaxCurve(.21f, .33f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.65f, .78f, .84f), new Color(1f, .91f, .72f));
            main.gravityModifier = .60f;
            var shape = p.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.rotation = new Vector3(90f, 0f, 0f);
            shape.radius = .94f;
            shape.radiusThickness = .34f;
            shape.randomDirectionAmount = .12f;
            var velocity = p.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = velocity.z = 0f;
            velocity.y = new ParticleSystem.MinMaxCurve(1.05f, 2.55f);
            var force = p.forceOverLifetime;
            force.enabled = false;
            var limit = p.limitVelocityOverLifetime;
            limit.enabled = false;
            var renderer = p.GetComponent<ParticleSystemRenderer>();
            renderer.lengthScale = 1.85f;
            renderer.velocityScale = .012f;
            FadeParticles4(p, .30f);
            var emission = p.emission;
            emission.rateOverTime = emission.rateOverDistance = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 22), new ParticleSystem.Burst(.065f, 12) });
        }

        static void FadeParticles4(ParticleSystem p, float hold)
        {
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, hold), new GradientAlphaKey(0f, 1f) });
            var color = p.colorOverLifetime;
            color.enabled = true;
            color.color = gradient;
        }

        internal static void ShapeRestoredSkillAlternates4(string key, GameObject go)
        {
            if (key == "bone_burst_t3")
            {
                KeepParticles3(go, "stones", "chips");
                var stones = ColumnLayer3(go, "stones");
                AirParticles3(stones, 1, 1.05f, 1f, 0f);
                SetParticleSize3(stones, new Vector3(.29f, 1.22f, .29f));
                var shape = stones.shape;
                shape.enabled = false;
                SoftFade3(stones, .98f, .37f, hold: .66f);
                var chips = ColumnLayer3(go, "chips");
                AirParticles3(chips, 8, .57f, .28f, 3.1f, world: true);
                Cone3(chips, 62f, .32f, new Vector3(-90f, 0f, 0f));
                var main = chips.main;
                main.gravityModifier = 1.2f;
                foreach (var piece in new[] { stones, chips })
                    TintFacet3(piece, new Color(.22f, .16f, .11f),
                        new Color(.55f, .46f, .32f), new Color(.86f, .75f, .54f));
                return;
            }

            var particle = go.GetComponent<ParticleSystem>();
            var particleMain = particle.main;
            particleMain.loop = false;
            switch (key)
            {
                case "slam":
                    AirParticles3(particle, 12, .70f, .54f, 2.8f, world: true);
                    Cone3(particle, 72f, .54f, new Vector3(-90f, 0f, 0f));
                    TintPack3(particle, new Color(.72f, .65f, .56f));
                    SoftFade3(particle, .68f, .55f, hold: .33f);
                    break;
                case "gate_open":
                    AirParticles3(particle, 22, 1.35f, .22f, 1.7f, world: true);
                    var opening = particle.shape;
                    opening.enabled = true;
                    opening.shapeType = ParticleSystemShapeType.Box;
                    opening.position = Vector3.up * .32f;
                    opening.scale = new Vector3(3.9f, .48f, .34f);
                    opening.rotation = new Vector3(-77f, 0f, 0f);
                    particleMain.startColor = new Color(.96f, .75f, .46f);
                    SoftFade3(particle, .89f, .53f, hold: .40f);
                    break;
                case "bone_chips":
                    AirParticles3(particle, 7, .58f, .27f, 3f, world: true);
                    Cone3(particle, 40f, .15f, new Vector3(-18f, 0f, 0f));
                    particleMain.gravityModifier = 1.2f;
                    Paint2(go, _ => new Color(.86f, .73f, .52f));
                    SoftFade3(particle, .93f, .95f, hold: .55f);
                    break;
            }
        }

        static Gradient ShieldBrightness4(bool first)
        {
            // The owned Sigil shader uses the green particle channel for brightness.
            var steady = new Color(1f, .64f, 1f);
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(first ? Color.white : steady, 0f),
                new GradientColorKey(steady, .32f / ShieldLife), new GradientColorKey(steady, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return gradient;
        }

        static void ShapeAegisShell4(string key, GameObject go)
        {
            var texture = KnightFx.WardMask(false);
            bool seep = key == SeepShell;
            bool thick = key == ThickDebtShell;
            int rib = 0;
            foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                bool band = p.name == "band" && texture && rib < (thick ? 3 : 2);
                FxPool.KeepKnightLayers(p, band);
                if (!band) continue;

                var mesh = seep
                    ? seepWrap4 ??= WardStrip4("Seeping Shield wrap", (along, across) =>
                    {
                        float angle = Mathf.Lerp(-1.38f, 1.38f, along);
                        return new Vector3(Mathf.Sin(angle) * 1.66f,
                            1.48f + Mathf.Sin(angle) * .78f + across * .58f, Mathf.Cos(angle) * 1.66f);
                    })
                    : debtRib4 ??= WardStrip4("Blood Debt shell rib", (along, across) =>
                    {
                        float angle = Mathf.Lerp(-1.42f, 1.42f, along);
                        return new Vector3(Mathf.Sin(angle) * 1.6f, .54f + Mathf.Cos(angle) * 2.12f, across * .74f);
                    });
                float yaw = seep ? 25f + rib * 180f : 26f + rib * (thick ? 60f : 90f);
                p.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, yaw, 0f));
                ShapeWardStrip4(p, mesh, ShieldLife, thick ? 1.14f : 1f,
                    seep ? new Color(.58f, .12f, .09f) : new Color(.68f, .13f, .11f),
                    seep ? new Color(.34f, .055f, .037f) : new Color(.43f, .066f, .055f),
                    new Color(.16f, .018f, .014f), seep ? .78f : .88f);

                var spin = p.rotationOverLifetime;
                spin.enabled = true;
                spin.separateAxes = true;
                spin.x = spin.z = 0f;
                spin.y = (seep ? 85f : thick ? -26f : -40f) * Mathf.Deg2Rad;
                rib++;
            }
            foreach (var light in go.GetComponentsInChildren<Light>(true)) light.enabled = false;
        }

        static Mesh WardStrip4(string name, Func<float, float, Vector3> point)
        {
            const int segments = 20;
            var vertices = new Vector3[(segments + 1) * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float along = (float)i / segments;
                float halfWidth = Mathf.Lerp(.18f, .5f, Mathf.Sin(Mathf.PI * along));
                int edge = i * 2;
                vertices[edge] = point(along, -halfWidth);
                vertices[edge + 1] = point(along, halfWidth);
                uv[edge] = new Vector2(along, 0f);
                uv[edge + 1] = new Vector2(along, 1f);
                if (i == segments) continue;
                int face = i * 6;
                triangles[face] = edge;
                triangles[face + 1] = edge + 1;
                triangles[face + 2] = edge + 2;
                triangles[face + 3] = edge + 2;
                triangles[face + 4] = edge + 1;
                triangles[face + 5] = edge + 3;
            }
            var mesh = new Mesh { name = name, vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }

        static void ShapeWardStrip4(ParticleSystem p, Mesh mesh, float life, float scale,
            Color core, Color mid, Color edge, float opacity, bool keepMask = false)
        {
            var main = p.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startSpeed = 0f;
            main.gravityModifier = 0f;
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = 0f;
            main.startColor = Color.white;
            FxPool.KnightParticle(p, life, scale);
            FxPool.KnightBurst(p);
            var shape = p.shape;
            shape.enabled = false;
            var spin = p.rotationOverLifetime;
            spin.enabled = false;
            var renderer = p.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.alignment = ParticleSystemRenderSpace.Local;
            renderer.mesh = mesh;
            renderer.GetPropertyBlock(block4);
            if (!keepMask) block4.SetTexture("_MainTex", KnightFx.WardMask(false));
            block4.SetVector("_ColorCore", core);
            block4.SetVector("_ColorMid", mid);
            block4.SetVector("_ColorEdge", edge);
            block4.SetFloat("_Alpha", opacity);
            block4.SetFloat("_Opaque", .34f);
            block4.SetFloat("_NoiseAmt", .38f);
            block4.SetFloat("_NoiseScale", 4f);
            block4.SetFloat("_Cut", .06f);
            block4.SetFloat("_Soft", .15f);
            renderer.SetPropertyBlock(block4);
        }

        internal static bool BeginCast4(Hero h, OwnedSkill s, Vector3 at, bool playSideSound = true)
        {
            if (playSideSound) Forks.SideSound(s, at);
            if (!Forks.FirstCast(s)) return false;
            Forks.FirstCastLight(h, s);
            return true;
        }

        static Vector3 Ground4(Vector3 at)
        {
            at.y = Horde.GroundY(at, at.y) + .025f;
            return at;
        }

        static GameObject PlayPart4(string key, Vector3 at, Quaternion facing, Vector3 scale, float life, bool first,
            Action<GameObject> onSpawn = null)
        {
            return FxPool.PlayOwnedKnight(key, at, facing, first ? scale * FirstSize4 : scale, life, go =>
            {
                SetPartGain4(go, first);
                onSpawn?.Invoke(go);
            });
        }

        static void SetPartGain4(GameObject go, bool first)
        {
            float gain = first ? FirstGain4 : 1f;
            foreach (var renderer in go.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                var material = renderer.sharedMaterial;
                if (!material || !renderer.enabled) continue;
                renderer.GetPropertyBlock(block4);
                if (material.HasProperty("_ColorMid") || material.HasProperty("_Ink"))
                {
                    foreach (string field in SigilColours4) Set(field);
                }
                else Set(material.HasProperty("_BaseColor") ? "_BaseColor" : "_Color");
                renderer.SetPropertyBlock(block4);

                void Set(string field)
                {
                    if (!material.HasProperty(field)) return;
                    Color color = material.GetColor(field);
                    block4.SetColor(field, new Color(color.r * gain, color.g * gain, color.b * gain, color.a));
                }
            }
        }



        const float CryArcLife4 = .54f;
        const int CryArcCount4 = 6;
        static Mesh cryArc4;

        static void ShapeCryArc4(ParticleSystem arc)
        {
            if (!arc) return;
            cryArc4 ??= WardStrip4("War Cry textured arc", (along, across) =>
            {
                float angle = Mathf.Lerp(-.49f, .49f, along);
                float radius = 3.10f + across * .70f;
                return new Vector3(Mathf.Sin(angle) * radius, across * .44f, Mathf.Cos(angle) * radius);
            });
            SetPathMesh(arc, cryArc4, CryArcLife4, .45f);
            var expansion = arc.sizeOverLifetime;
            expansion.enabled = true;
            expansion.separateAxes = false;
            expansion.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0f, .35f, 1.65f, 1.65f), new Keyframe(.86f, 1f), new Keyframe(1f, 1f)));
        }

        internal static void BaseCry4(Vector3 heroAt, Vector3 mouth, Vector3 forward, float reach, bool first)
        {
            var facing = Quaternion.LookRotation(forward);
            if (Forks.Side("warcry") == ForkSide.A)
            {
                Play3("warcry.mouth", mouth, facing, Vector3.one, .36f, first);
                foreach (float angle in new[] { -13f, 0f, 13f })
                {
                    var yaw = facing * Quaternion.Euler(0f, angle, 0f);
                    var outward = yaw * Vector3.forward;
                    Play3("warcry.air", mouth + outward * .56f, yaw, new Vector3(.69f, .64f, 1.18f), .40f, first,
                        setup: go => go.GetComponent<KnightFxMotion>().Slide(outward * Mathf.Min(3.2f, reach * .68f), .30f));
                }
                Play3("warcry.foe", Ground4(mouth + forward * .50f), facing, new Vector3(.96f, .60f, 1.05f), .55f, first);
                return;
            }

            var ground = Ground4(heroAt);
            float radiusScale = Mathf.Clamp(reach / 3.2f, .92f, 1.24f);
            for (int i = 0; i < CryArcCount4; i++)
            {
                var yaw = facing * Quaternion.Euler(0f, 15f + 360f * i / CryArcCount4, 0f);
                Play3("warcry.base.arc", ground + Vector3.up * (.27f + .06f * (i % 2)), yaw,
                    new Vector3(radiusScale, 1f, radiusScale), CryArcLife4, boostInk: false);
            }
            CryDustRing4(ground, facing);
        }

        static void CryDustRing4(Vector3 ground, Quaternion facing)
        {
            const float life = .47f;
            var go = FxPool.PlayOwnedKnight("warcry.foe", ground, facing, Vector3.one, life, instance =>
            {
                var layer = PathLayer(instance, "dust");
                if (!layer) return;
                ForkArtLane2.PrepareManualParticles(layer, .30f);
                var shape = layer.sizeOverLifetime;
                shape.enabled = true;
                shape.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, .66f, 1f, 1f));
            }, variant: "base-dust-ring");
            var dust = PathLayer(go, "dust");
            if (!dust) return;
            const int count = 14;
            for (int i = 0; i < count; i++)
            {
                var outward = facing * Quaternion.Euler(0f, i * 360f / count, 0f) * Vector3.forward;
                dust.Emit(new ParticleSystem.EmitParams
                {
                    position = Ground4(ground + outward * (.82f + .09f * (i % 2))) + Vector3.up * .12f,
                    velocity = outward * 2.25f + Vector3.up * .13f,
                    startSize = .56f + .13f * Mathf.Cos(i * 2.4f),
                    startLifetime = life,
                    rotation = i * 37f,
                    startColor = new Color(1f, .79f, 1f, .48f)
                }, 1);
            }
        }

        internal static void BloodlustBreath4(Hero hero, bool opening, bool first = false)
        {
            if (!hero || !opening && bloodlustFlameFrame4 == Time.frameCount) return;
            if (!opening) bloodlustFlameFrame4 = Time.frameCount;
            var upright = Quaternion.Euler(-90f, hero.transform.eulerAngles.y, 0f);
            var at = hero.transform.position;
            var scale = opening ? new Vector3(1.37f, 1.37f, 1.54f) : new Vector3(1.05f, 1.05f, 1.22f);
            Play3("warcry.a.flame", at, upright, scale, .62f, first, boostInk: false, setup: go => FollowWard4(go, hero));
        }

        internal static void CommandingRoar4(Hero h, Vector3 at, float reach, bool first)
        {
            Vector3 forward = KnightFx.Flat(h.transform.forward).normalized;
            var facing = Quaternion.LookRotation(forward);
            Play3("warcry.b.mouth", at + forward * .97f + Vector3.up * 1.44f, facing,
                Vector3.one * .96f, .33f, first,
                setup: go => go.GetComponent<KnightFxMotion>().Slide(forward * 1.35f, .18f));

            foreach (float angle in roarDirections4)
            {
                var yaw = facing * Quaternion.Euler(0f, angle, 0f);
                var outward = yaw * Vector3.forward;
                var start = Ground4(at + outward * 1.10f) + Vector3.up * .94f;
                var end = Ground4(at + outward * Mathf.Max(1.5f, reach)) + Vector3.up * .75f;
                Play3("warcry.b.streaks", start, yaw, new Vector3(angle == 0f ? 1.30f : .91f, 1f, 1f),
                    .57f, first, setup: go => go.GetComponent<KnightFxMotion>().Slide(end - start, .40f));
            }

            var battle = Battle.I;
            for (int i = 0; i < 5; i++)
            {
                var outward = facing * Quaternion.Euler(0f, (i - 2) * 18f, 0f) * Vector3.forward;
                var spot = Ground4(at + outward * Mathf.Min(reach, 2.7f + .43f * (2 - Mathf.Abs(i - 2))));
                Battle.After(.09f + .021f * Mathf.Abs(i - 2), () =>
                {
                    if (battle && Battle.I == battle && !battle.over) RoarDust4(spot, outward, first);
                });
            }
        }

        internal static void RoarDust4(Vector3 at, Vector3 outward, bool first) =>
            Play3("warcry.b.dust", Ground4(at) + Vector3.up * .05f, Quaternion.LookRotation(outward),
                new Vector3(.93f, .58f, .94f), .55f, first);

        internal static void BoneBoot4(Vector3 boot, Vector3 aim, bool spray, bool scatter)
        {
            var facing = Quaternion.LookRotation(aim);
            FxPool.PlayOwnedKnight("bonebreaker.boot", boot, facing, Vector3.one, .30f, null);
            if (spray || scatter) return;
            FxPool.PlayOwnedKnight("bonebreaker.primary", Ground4(boot + aim * 1.38f) + Vector3.up * .86f, facing,
                new Vector3(1.05f, 1.10f, 1.45f), BoneBreakLife4,
                go => KnightFxMotion.SlideObject(go, aim * .65f, .22f));
        }

        internal static void KickLand4(Vector3 at, bool first)
        {
            at = Ground4(at) + Vector3.up * 1.35f;
            float bearing = KnightFx.RandomRange(0f, 360f);
            for (int i = 0; i < 5; i++)
            {
                var heading = Quaternion.Euler(0f, bearing + i * 72f, 0f);
                var outward = heading * Vector3.forward;
                var spinAxis = heading * new Vector3(.74f, .35f, .57f);
                var pose = heading * Quaternion.Euler(33f + i * 19f, 0f, 21f);
                var velocity = outward * (1.7f + i * .18f) + Vector3.up * (4.1f + i * .21f);
                float scale = (1.27f + i * .10f) * (first ? 1.12f : 1f);
                FxPool.PlayOwnedKnight("bonebreaker.a.land", at + outward * .21f, pose,
                    Vector3.one * scale, BoneLandingLife4, go =>
                    {
                        var chunk = go.GetComponent<BoneChunkFlight4>() ?? go.AddComponent<BoneChunkFlight4>();
                        chunk.Launch(velocity, spinAxis, BoneLandingLife4, first);
                    });
            }
        }

        internal static void BoneHits4(IEnumerable<Enemy> foes, Vector3 origin, Vector3 aim)
        {
            foreach (var foe in Nearest4(foes, origin))
            {
                Vector3 outward = KnightFx.Flat(foe.knock);
                if (outward.sqrMagnitude < .01f) outward = KnightFx.Flat(foe.Pos - origin);
                if (outward.sqrMagnitude < .01f) outward = aim;
                FxPool.PlayOwnedKnight("bonebreaker.foe", foe.Pos + Vector3.up * .72f,
                    Quaternion.LookRotation(outward), Vector3.one * 1.18f, .65f, null);
            }
        }

        internal static void BoneNeedle4(Vector3 start, Vector3 direction, float reach, bool first)
        {
            // Damage still launches each spoke. Start one visual fan for the entire sweep.
            if (boneFanFrame4 == Time.frameCount && boneFanStart4 == start && boneFanFirstSpoke4 != direction) return;
            boneFanFrame4 = Time.frameCount;
            boneFanStart4 = start;
            boneFanFirstSpoke4 = direction;

            Vector3 firstSpoke = new Vector3(direction.x, 0f, direction.z).normalized;
            Vector3 aim = Quaternion.Euler(0f, BoneFanHalfArc4, 0f) * firstSpoke;
            Quaternion facing = Quaternion.LookRotation(aim);
            const float splinterLife = .92f;
            var fan = FxPool.PlayOwnedKnight(Needles, start, facing, Vector3.one, splinterLife, null);
            if (fan)
            {
                var p = ColumnLayer3(fan, BoneSplinterLayer4);
                for (int i = 0; i < 20; i++)
                {
                    float across = (i % 10) / 9f;
                    float scatter = (i * 3 % 7) / 6f;
                    Vector3 outward = Quaternion.Euler(0f, Mathf.Lerp(-45f, 45f, across), 0f) * aim;
                    Vector3 lift = Vector3.up * Mathf.Lerp(2.6f, 4.6f, scatter);
                    float size = Mathf.Lerp(.84f, 1.46f, scatter) * (first ? FirstSize4 : 1f);
                    p.Emit(new ParticleSystem.EmitParams
                    {
                        position = start + outward * (i < 10 ? .85f : 1.45f) + Vector3.up * .40f,
                        velocity = outward * Mathf.Lerp(reach * 1.10f, reach * 1.70f, scatter) + lift,
                        startSize3D = new Vector3(size * .60f, size * .76f, size * 1.65f),
                        rotation3D = new Vector3(-32f - scatter * 40f, facing.eulerAngles.y, 47f * i),
                        startLifetime = Mathf.Lerp(.68f, splinterLife, scatter),
                        startColor = first ? new Color(1f, .99f, .94f) : new Color(.89f, .87f, .79f)
                    }, 1);
                }
            }

            var dustAt = Ground4(start + aim * (reach * .44f)) + Vector3.up * .70f;
            var dust = FxPool.PlayOwnedKnight(BoneDust4, dustAt, facing, new Vector3(1.7f, 1.05f, 1.7f) *
                (first ? 1.2f : 1f), BoneDustLife4, null);
            ForkArtLane2.StartBurst(dust);
        }


        internal static void QuakePlant4(Vector3 at, Quaternion yaw) => FurtherQuake4(at, yaw, 1f);

        static IEnumerable<Enemy> Nearest4(IEnumerable<Enemy> foes, Vector3 at) =>
            foes.Where(foe => foe).Distinct().OrderBy(foe => KnightFx.Flat(foe.Pos - at).sqrMagnitude).Take(10);

        internal static void QuakeHits4(IEnumerable<Enemy> foes, Vector3 at, Vector3 aim)
        {
            var facing = Quaternion.LookRotation(aim);
            foreach (var foe in Nearest4(foes, at))
                FxPool.PlayOwnedKnight("gravequake.foe", Ground4(foe.Pos), facing, Vector3.one * .82f, .60f, null);
        }

        internal static void QuakeFringe4(Vector3 at, Vector3 hero, Quaternion yaw, IReadOnlyList<Enemy> foes, bool after)
        {
            int count = after ? 3 : 5;
            var spots = new List<(Vector3 point, Vector3 outward, float radius)>(count);
            for (int i = 0; i < count; i++)
            {
                var outward = yaw * Quaternion.Euler(0f, i * 360f / count + KnightFx.RandomRange(-20f, 20f), 0f) * Vector3.forward;
                float radius = KnightFx.RandomRange(1.8f, 3.2f);
                Vector3 point = at + outward * radius;
                var near = foes.Where(foe => foe && foe.Alive && KnightFx.Flat(foe.Pos - hero).sqrMagnitude >= .64f)
                    .OrderBy(foe => KnightFx.Flat(foe.Pos - point).sqrMagnitude).FirstOrDefault();
                if (near && KnightFx.Flat(near.Pos - point).sqrMagnitude <= .36f) point = near.Pos;
                if (KnightFx.Flat(point - hero).sqrMagnitude < .64f) point = at + outward * 3.2f;
                spots.Add((Ground4(point), outward, radius));
            }
            var battle = Battle.I;
            int index = 0;
            foreach (var spot in spots.OrderBy(item => item.radius))
            {
                float delay = Mathf.Lerp(.09f, .17f, index++ / (float)(count - 1));
                Battle.After(delay, () =>
                {
                    if (!battle || Battle.I != battle || battle.over) return;
                    FxPool.PlayOwnedKnight("gravequake.spikes", spot.point, Quaternion.LookRotation(spot.outward),
                        Vector3.one * (after ? .58f : .70f), 1.2f,
                        go => Keep2(go, "main", "sides", "crack"));
                });
            }
        }

        internal static void FurtherQuake4(Vector3 at, Quaternion yaw, float radiusScale)
            => FxPool.PlayOwnedKnight("gravequake.ground", Ground4(at), yaw,
                Vector3.one * Mathf.Min(1.3f * radiusScale, 1.5f), 1.18f,
                go => Keep2(go, "FX_GroundCrack_01"));


        internal static (Vector3 point, GameObject visual) GardenSpike4(Vector3 plant, Vector3 outward, float radius, float life, bool first)
        {
            var at = Ground4(plant + outward * radius);
            var yaw = Quaternion.LookRotation(outward);
            var go = Play3("gravequake.b.spikes", at, yaw, Vector3.one, life, first);
            if (go)
            {
                EmitBone(PathLayer(go, GardenSpikeLayer4), .0f, .0f, 1.82f, 9f);
                var sides = PathLayer(go, GardenSideLayer4);
                EmitBone(sides, -.19f, -.16f, 1.24f, -22f);
                EmitBone(sides, .22f, -.12f, 1.34f, 26f);
            }
            return (at, go);

            void EmitBone(ParticleSystem particle, float x, float z, float height, float roll)
            {
                if (!particle) return;
                var mesh = particle.GetComponent<ParticleSystemRenderer>().mesh.bounds;
                var size = Vector3.one * (height / Mathf.Max(mesh.size.y, .01f));
                particle.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(x, -mesh.min.y * size.y - .06f, z),
                    rotation3D = new Vector3(-7f, first ? 12f : 0f, roll),
                    startSize3D = size,
                    startLifetime = Mathf.Max(life, .5f),
                    startColor = first ? new Color(1f, 1f, .9f) : new Color(.62f, .91f, .77f)
                }, 1);
            }
        }

        internal static void HoldGardenSpike4(GameObject visual)
        {
            if (!visual) return;
            foreach (var p in visual.GetComponentsInChildren<ParticleSystem>(true))
                if (p.name is GardenSpikeLayer4 or GardenSideLayer4) p.Pause(false);
        }

        internal static void GardenFall4(Vector3 at, GameObject visual, bool first)
        {
            FxPool.Stop(visual, 0f);
            PlayPart4("gravequake.b.fall", at, Quaternion.identity, Vector3.one * .3f, .7f, first);
        }

        internal static void WardBreak4(Vector3 at, float radius, bool first)
        {
            PlayPart4(WardShock, Ground4(at) + Vector3.up * 1.15f, Quaternion.identity, Vector3.one, WardSparkLife, first, go =>
            {
                foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true))
                {
                    if (!p.emission.enabled) continue;
                    var main = p.main;
                    main.startSpeed = new ParticleSystem.MinMaxCurve(radius * .8f, radius * 2.1f);
                    var renderer = p.GetComponent<ParticleSystemRenderer>();
                    renderer.GetPropertyBlock(block4);
                    block4.SetColor("_ColorGradingDark", new Color(.22f, .31f, .35f));
                    block4.SetColor("_ColorGradingMiddle", new Color(.53f, .69f, .75f));
                    block4.SetColor("_ColorGradingLight", new Color(.93f, .93f, .85f));
                    block4.SetFloat("_GlowGlobal", .9f);
                    renderer.SetPropertyBlock(block4);
                }
            });
        }

        internal static SecondWardPlateLane4 SecondWardPlate4(Hero hero, float yaw)
        {
            SecondWardPlateLane4 plate = null;
            FxPool.PlayOwnedKnight("bulwark.a.plate", hero.transform.position, Quaternion.identity,
                Vector3.one * 1.6f, float.PositiveInfinity, go =>
                {
                    plate = go.GetComponent<SecondWardPlateLane4>() ?? go.AddComponent<SecondWardPlateLane4>();
                    plate.Hold(hero, yaw);
                });
            return plate;
        }

        internal static void SecondWardSparks4(Vector3 at, float scale) =>
            WardSparks4(at, scale, 2.8f, "second-ward");

        internal static void BaseWardBreak4(Vector3 at, float radius) =>
            WardSparks4(at + Vector3.up * .74f, 1f, Mathf.Clamp(radius * 1.9f, 2.2f, 4.5f));

        static void WardSparks4(Vector3 at, float scale, float speed, string variant = null)
        {
            FxPool.PlayOwnedKnight("bulwark.break", at, Quaternion.identity, Vector3.one * scale, .46f, go =>
            {
                var sparks = go.GetComponent<ParticleSystem>();
                AirParticles3(sparks, 12, .43f, .14f, speed, world: true);
                Cone3(sparks, 66f, .23f, new Vector3(-90f, 0f, 0f));
                SoftFade3(sparks, .93f, .87f, hold: .21f);
                TintPack3(sparks, new Color(1f, .79f, .43f));
            }, variant);
        }

        internal static void AegisDrip4(Vector3 at, Vector3 forward, bool first)
        {
            foreach (float angle in seepDirections4)
            {
                var outward = Quaternion.Euler(0f, angle, 0f) * forward;
                var lip = at + outward * 1.52f + Vector3.up * 1.18f;
                PlayPart4(SeepDrops, lip, Quaternion.identity, Vector3.one, SeepDropLife, first, go =>
                {
                    var renderer = go.transform.Find("drops").GetComponent<ParticleSystemRenderer>();
                    renderer.GetPropertyBlock(block4);
                    block4.SetVector("_ColorCore", new Color(.37f, .059f, .039f) * (first ? FirstGain4 : 1f));
                    block4.SetVector("_ColorMid", new Color(.21f, .023f, .018f));
                    block4.SetFloat("_Soft", .12f);
                    renderer.SetPropertyBlock(block4);
                });
            }
        }

        internal static void AegisBreak4(Vector3 at, float radius, bool first, bool debt)
        {
            if (debt)
                Play3("aegis.b.break", at, Quaternion.identity, Vector3.one * Mathf.Clamp(radius / 1.5f, .65f, 1.25f),
                    .50f, first);
            else KnightFx.AegisBreak(at, radius * (first ? FirstSize4 : 1f));
        }

        internal static string AegisShellKey4(bool seep, bool thick)
            => seep ? SeepShell : thick ? ThickDebtShell : DebtShell;

        internal static GameObject AegisShell4(string key, Hero h, Vector3 at, bool first)
            => FxPool.PlayOwnedKnight(key, at, Quaternion.identity, Vector3.one, ShieldLife, go =>
            {
                FollowWard4(go, h);
                foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true))
                {
                    if (!p.emission.enabled) continue;
                    var color = p.colorOverLifetime;
                    color.enabled = true;
                    color.color = first ? firstShield4 : steadyShield4;
                    var size = p.sizeOverLifetime;
                    size.enabled = first;
                    size.size = new ParticleSystem.MinMaxCurve(1f, firstShieldSize4);
                }
            });

        static void FollowWard4(GameObject go, Hero h)
        {
            var follow = go.GetComponent<FxFollow>() ?? go.AddComponent<FxFollow>();
            follow.target = h.transform;
            follow.enabled = true;
        }
    }

    internal sealed class SecondWardPlateLane4 : MonoBehaviour
    {
        const float DropIn = .15f, DropOut = .20f, Radius = 1.1f, Chest = 1.1f;
        Hero hero;
        Light flash;
        bool seated, breaking;
        float started, targetYaw;
        Vector3 breakAt, landing;
        Quaternion breakRotation;

        internal float Yaw { get; private set; }
        internal bool HeldBy(Hero owner) => isActiveAndEnabled && hero == owner;
        internal bool Seated => isActiveAndEnabled && seated && !breaking;

        internal void Hold(Hero owner, float yaw)
        {
            hero = owner;
            Yaw = targetYaw = yaw;
            started = Time.time;
            seated = breaking = false;
            Place(0f);
        }

        internal void AimAt(float yaw) => targetYaw = yaw;

        void Place(float drop)
        {
            var orbit = Quaternion.Euler(0f, Yaw, 0f);
            var outward = orbit * Vector3.forward;
            var position = hero.transform.position + outward * Radius;
            position.y += Chest + .65f * (1f - drop);

            const float restingTilt = 45f, maxTilt = 85f;
            float tilt = restingTilt;
            var rig = CameraRig.I;
            if (rig && rig.cam)
            {
                // Keep the yaw radial. On the far side, lean farther up to keep the face visible.
                Vector3 toCamera = (rig.cam.transform.position - position).normalized;
                float radialView = Vector3.Dot(toCamera, outward);
                float bestFacing = new Vector2(radialView, toCamera.y).magnitude;
                float bestTilt = Mathf.Atan2(toCamera.y, radialView);
                float viewAllowance = Mathf.Acos(Mathf.Clamp01(.7071f / Mathf.Max(.001f, bestFacing)));
                tilt = Mathf.Clamp((bestTilt - viewAllowance) * Mathf.Rad2Deg, restingTilt, maxTilt);
            }
            transform.SetPositionAndRotation(position, orbit * Quaternion.Euler(-tilt, 0f, 0f));
        }

        internal void Break(bool last)
        {
            hero = null;
            breaking = true;
            started = Time.time;
            breakAt = transform.position;
            breakRotation = transform.rotation;
            var outward = Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;
            var floor = breakAt + outward * .37f;
            floor.y = Horde.GroundY(floor, breakAt.y - Chest) + .025f;
            landing = floor + Vector3.up * .135f;
            if (!flash)
            {
                var mount = new GameObject("Plate impact light");
                mount.transform.SetParent(transform, false);
                mount.transform.localPosition = new Vector3(0f, .15f, .37f);
                flash = mount.AddComponent<Light>();
                flash.type = LightType.Point;
                flash.range = .78f;
                flash.color = new Color(1f, .87f, .60f);
                flash.shadows = LightShadows.None;
            }
            flash.intensity = 3.2f;
            flash.enabled = true;
            FxPool.Stop(gameObject, DropOut);
            KnightFxFork.SecondWardSparks4(breakAt + outward * .12f, .65f);
            if (!last) return;
            var battle = Battle.I;
            Battle.After(DropOut, () =>
            {
                if (!battle || Battle.I != battle || battle.over) return;
                var endFx = FxPool.PlayKnightPart("ward_iron_end", floor, Quaternion.identity, .24f, .65f);
                if (!endFx) return;
                var mask = endFx.GetComponent<PathArtMaskLane3>() ?? endFx.AddComponent<PathArtMaskLane3>();
                mask.Apply("pulse");
            });
        }

        void LateUpdate()
        {
            float age = Time.time - started;
            if (breaking)
            {
                float t = Mathf.Clamp01(age / DropOut);
                transform.SetPositionAndRotation(Vector3.Lerp(breakAt, landing, t * t),
                    breakRotation * Quaternion.Euler(75f * t, 24f * t, -28f * t));
                flash.intensity = 3.2f * (1f - Mathf.Clamp01(age / .06f));
                return;
            }
            if (!hero || hero.Dead) { FxPool.Stop(gameObject, 0f); return; }
            Yaw = Mathf.MoveTowardsAngle(Yaw, targetYaw, Time.deltaTime * 240f);
            float drop = Mathf.Clamp01(age / DropIn);
            Place(drop * drop);
            if (seated || drop < 1f) return;
            seated = true;
            KnightFxFork.SecondWardSparks4(transform.position, .4f);
        }

        void OnDisable()
        {
            hero = null;
            seated = breaking = false;
            if (flash) flash.enabled = false;
        }
    }

    internal sealed class BoneChunkFlight4 : MonoBehaviour
    {
        Vector3 launchPoint, velocity, axis, fullSize;
        Quaternion launchRotation;
        float launchTime, life;
        Renderer bone;
        readonly MaterialPropertyBlock ink = new();

        internal void Launch(Vector3 speed, Vector3 spinAxis, float seconds, bool first)
        {
            launchPoint = transform.position;
            launchRotation = transform.rotation;
            fullSize = transform.localScale;
            launchTime = Time.time;
            velocity = speed;
            axis = spinAxis;
            life = seconds;

            if (!bone) bone = GetComponentInChildren<MeshRenderer>(true);
            bone.GetPropertyBlock(ink);
            var ivory = (first ? 1.58f : 1.36f) * new Color(.99f, .94f, .82f, 1f);
            ivory.a = 1f;
            ink.SetColor("_BaseColor", ivory);
            ink.SetColor("_Emission_Color", Color.black);
            ink.SetColor("_EmissionColor", Color.black);
            bone.SetPropertyBlock(ink);
        }

        void LateUpdate()
        {
            float age = Mathf.Clamp(Time.time - launchTime, 0f, life);
            var at = launchPoint + velocity * age + Vector3.down * (5.8f * age * age);
            transform.SetPositionAndRotation(at, Quaternion.AngleAxis(440f * age, axis) * launchRotation);
            transform.localScale = fullSize * Mathf.SmoothStep(1f, 0f, (age / life - .80f) / .20f);
        }
    }
}
