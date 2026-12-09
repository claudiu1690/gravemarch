using System;
using UnityEngine;

namespace Gravemarch.Core
{
    internal static partial class KnightFxFork
    {
        const float FirstSize3 = 1.25f, FirstGain3 = 1.6f;
        internal const float FlurryCutLife3 = .31f, FlurryPassDelay3 = .055f;
        const float FlurrySteelLife3 = .57f, ReapingCutLife3 = .60f;
        const float DeepMarkSize3 = .72f, DeepMarkLife3 = .60f;
        const float BaseThrustLength3 = 4f, BaseThrustLife3 = .30f, BaseThrustExtend3 = .055f;
        static Mesh baseThrustBody3, baseThrustStar3;
        const float BlackLaneLife3 = 4f;
        const float FinalStrokeFall3 = .12f, FinalStrokeHold3 = .48f, FinalStrokeFade3 = .19f;
        const float FinalStrokeLife3 = FinalStrokeFall3 + FinalStrokeHold3 + FinalStrokeFade3;
        static Mesh finalStroke3;
        const string DoomSpreadMark3 = "doomingblow.a.mark", DoomSentenceMark3 = "doomingblow.b.mark";
        const float DoomSpreadTravel3 = .23f;
        const float CirclePulseLife3 = .65f, CirclePulseTravel3 = .34f;
        const float StakeDelay3 = .10f, StakeRise3 = .15f, StakeHeight3 = 1.5f;
        internal const float StakeSink3 = .20f;
        static readonly float[] StakeAngles3 = { 18f, 104f, 204f, 289f };
        const int CirclePulsePieces3 = 12;
        static readonly Color Brass3 = new(.78f, .53f, .21f);
        static readonly Color Blood3 = new(.28f, .046f, .025f);
        static readonly string[] InkProperties3 = {
            "_Color", "_BaseColor", "_TintColor", "_ColorCore", "_ColorMid", "_ColorEdge", "_ColorLight", "_ColorDark",
            "_Ink", "_Dark", "_EmissionColor", "_Maincolor", "_Dissolvecolor", "_GlowColor", "_AddColor",
            "_RimColor", "_BurnColor", "_ColorGradingDark", "_ColorGradingMiddle", "_ColorGradingLight"
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void InstallLaneArt3()
        {
            Forks.Ticked -= WatchPathArt3;
            Forks.Ticked += WatchPathArt3;
        }

        static void WatchPathArt3(Hero hero, float dt)
        {
            if (Forks.Side("rendingflurry") != ForkSide.None || Forks.Side("rimesweep") == ForkSide.A ||
                Forks.Side("shatterblow") == ForkSide.B ||
                Forks.Side("doomingblow") == ForkSide.B) WatchPathArt3(hero);
        }

        internal static void WatchPathArt3(Hero hero)
        {
            if (!hero.TryGetComponent<PathArtWatchLane3>(out _)) hero.gameObject.AddComponent<PathArtWatchLane3>();
        }

        internal static bool BeginCast3(Hero hero, OwnedSkill skill, Vector3 at)
        {
            bool first = Forks.FirstCast(skill);
            if (first) Forks.FirstCastLight(hero, skill);
            Forks.SideSound(skill, at);
            return first;
        }

        static bool Shape3(string role, GameObject go)
        {
            switch (role)
            {
                case "markingthrust.a.star":
                    KeepParticles3(go, "Flash", "FlashCore", "SparksCore", "Trail");
                    KnightFxWave2.Rehue(go);
                    foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        var main = p.main;
                        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                        if (p.name is "Flash" or "FlashCore")
                        {
                            main.startLifetime = .47f;
                            main.simulationSpace = ParticleSystemSimulationSpace.Local;
                        }
                        else if (p.name == "SparksCore") main.startSpeedMultiplier *= .3f;
                    }
                    break;
                case "rendingflurry.a.spatter":
                    KeepParticles3(go, "splat");
                    var spatter = go.transform.Find("splat").GetComponent<ParticleSystem>();
                    AirParticles3(spatter, 4, .58f, .57f, 2.4f, world: true);
                    Cone3(spatter, 32f, .10f, new Vector3(-28f, 0f, 0f));
                    SoftFade3(spatter, .94f, .87f, hold: .42f);
                    Paint3(spatter, new Color(.071f, .015f, .010f), Blood3,
                        new Color(.53f, .105f, .07f), .095f, .22f, .24f, .91f);
                    break;
                case "rendingflurry.primary":
                    const string steelCut = "Sword Slash 11";
                    KeepParticles3(go, steelCut);
                    ShapeSteelEdge(ColumnLayer3(go, steelCut), FlurryCutLife3, new Color(.58f, .63f, .66f, 0f), .55f, 1.45f);
                    break;
                case "rendingflurry.a.cut":
                    ShapeFlurryCut3(go, "Sword Slash 14", new Color(.48f, .105f, .068f), .48f);
                    break;
                case "rendingflurry.b.cut":
                    ShapeReapingCut3(go);
                    break;
                case "gravecircle.a.pulse":
                    var pulse = go.GetComponent<ParticleSystem>();
                    AirParticles3(pulse, 3, CirclePulseLife3, .28f, 3.2f, world: true);
                    Cone3(pulse, 17f, .10f, new Vector3(-8f, 0f, 0f));
                    TintPack3(pulse, Brass3);
                    break;
                case "gravecircle.b.stakes":
                    foreach (var collider in go.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                    break;
                case "gravecircle.b.rise":
                    ShapeStakeLight3(go);
                    break;
                default:
                    return false;
            }
            foreach (var light in go.GetComponentsInChildren<Light>(true)) light.enabled = false;
            return true;
        }

        static void ShapeStakeLight3(GameObject go)
        {
            KeepParticles3(go, go.name);
            var beam = go.GetComponent<ParticleSystem>();
            var renderer = beam.GetComponent<ParticleSystemRenderer>();
            var bounds = renderer.mesh.bounds;
            renderer.alignment = ParticleSystemRenderSpace.Local;
            AirParticles3(beam, 1, 1.05f, 1f, 0f);
            AirEmission3(beam, .7f, 0f, 2, loop: true);
            // The authored cylinder starts at its base. Leave a brass fringe outside the 0.71 m stone foot.
            SetParticleSize3(beam, new Vector3(.94f / bounds.size.x, .85f / bounds.size.y, .94f / bounds.size.z));
            var main = beam.main;
            main.startLifetime = 1.05f;
            main.startColor = new Color(.95f, .70f, .34f, .66f);
            var shape = beam.shape;
            shape.enabled = false;
            var velocity = beam.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = 0f;
            velocity.y = .14f;
            velocity.z = 0f;
            var size = beam.sizeOverLifetime;
            size.enabled = false;
            var spin = beam.rotationOverLifetime;
            spin.enabled = false;
            var fade = beam.colorOverLifetime;
            fade.enabled = true;
            var opacity = new Gradient();
            opacity.SetKeys(new[] { new GradientColorKey(Color.white, 0f) },
                new[] { new GradientAlphaKey(.78f, 0f), new GradientAlphaKey(1f, .18f),
                        new GradientAlphaKey(.72f, .66f), new GradientAlphaKey(0f, 1f) });
            fade.color = opacity;
        }

        static void KeepParticles3(GameObject go, params string[] layers)
        {
            foreach (var particle in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (Array.IndexOf(layers, particle.name) >= 0) continue;
                var emission = particle.emission;
                emission.enabled = false;
                var sub = particle.subEmitters;
                sub.enabled = false;
                if (particle.TryGetComponent<ParticleSystemRenderer>(out var renderer)) renderer.enabled = false;
            }
        }

        static ParticleSystem ColumnLayer3(GameObject go, string name) =>
            Array.Find(go.GetComponentsInChildren<ParticleSystem>(true), particle => particle.name == name);

        static void ShapeFlurryCut3(GameObject go, string mainLayer, Color ink, float lifetime, params string[] accents)
        {
            var layers = new string[accents.Length + 1];
            layers[0] = mainLayer;
            accents.CopyTo(layers, 1);
            KeepParticles3(go, layers);
            Paint2(go, renderer => renderer.name == mainLayer ? ink : ink * .68f);
            foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (!p.emission.enabled) continue;
                var main = p.main;
                main.startLifetime = lifetime;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                ForkArtLane2.FadeParticles(p, .93f);
            }
        }

        static void TintPack3(ParticleSystem particle, Color ink)
        {
            var renderer = particle.GetComponent<ParticleSystemRenderer>();
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            foreach (var field in new[] { "_Color", "_BaseColor" })
                if (renderer.sharedMaterial.HasProperty(field))
                    block.SetColor(field, ink);
            renderer.SetPropertyBlock(block);
        }

        static void ShapeReapingCut3(GameObject go)
        {
            const string bloodLayer = "Slashes", steelLayer = "Slashes2";
            KeepParticles3(go, bloodLayer, steelLayer);
            var blood = ColumnLayer3(go, bloodLayer);
            var steel = ColumnLayer3(go, steelLayer);
            blood.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(-28f, -22f, -34f));
            steel.transform.SetLocalPositionAndRotation(Vector3.up * .16f, Quaternion.Euler(23f, 28f, 34f));
            ShapeSteelEdge(blood, ReapingCutLife3, new Color(.56f, .075f, .038f, 0f), 1.36f, 1.05f);
            ShapeSteelEdge(steel, ReapingCutLife3, new Color(.37f, .055f, .028f, 0f), 1.20f, 1.58f);
            foreach (var cut in new[] { blood, steel })
            {
                var spin = cut.rotationOverLifetime;
                spin.enabled = false;
                ForkArtLane2.FadeParticles(cut, .72f);
            }
        }

        static void ShapeSteelEdge(ParticleSystem arc, float life, Color ink, float opacity, float emission)
        {
            Burst3(arc, 1, life, 1f, 0f);
            var main = arc.main;
            main.startLifetime = life;
            main.startSize = 1f;
            main.startRotation3D = false;
            main.startRotation = 0f;
            main.startColor = Color.white;
            var shape = arc.shape;
            shape.enabled = false;
            var size = arc.sizeOverLifetime;
            size.enabled = false;
            // Retain the authored deceleration while keeping the edge on its cut plane.
            var rotation = arc.rotationOverLifetime;
            rotation.yMultiplier = 10f;
            ForkArtLane2.FadeParticles(arc, .52f);

            SteelEdgeInk3(arc, ink, opacity, emission);
        }

        static void SteelEdgeInk3(ParticleSystem arc, Color ink, float opacity, float emission)
        {
            var renderer = arc.GetComponent<ParticleSystemRenderer>();
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            // The Hovl graph adds its emission texture independently of _AddColor.
            block.SetFloat("_Desaturation", 1f);
            block.SetFloat("_Opacity", opacity);
            block.SetFloat("_Emission", emission);
            block.SetColor("_AddColor", ink);
            renderer.SetPropertyBlock(block);
        }

        static void TintFacet3(ParticleSystem particle, Color dark, Color mid, Color light)
        {
            var renderer = particle.GetComponent<ParticleSystemRenderer>();
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor("_ColorDark", dark);
            block.SetColor("_ColorMid", mid);
            block.SetColor("_ColorLight", light);
            block.SetColor("_RimColor", mid * .36f);
            block.SetColor("_BurnColor", light);
            renderer.SetPropertyBlock(block);
        }

        static void Burst3(ParticleSystem p, short count, float life, float size, float speed)
        {
            var main = p.main;
            main.startDelay = 0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * .75f, life);
            main.startSize3D = false;
            main.startSize = new ParticleSystem.MinMaxCurve(size * .65f, size);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .55f, speed);
            main.gravityModifier = 0f;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = p.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
            var sub = p.subEmitters;
            sub.enabled = false;
        }

        static void AirParticles3(ParticleSystem p, short count, float life, float size, float speed, bool world = false)
        {
            p.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            p.transform.localPosition = Vector3.zero;
            p.transform.localRotation = Quaternion.identity;
            Burst3(p, count, life, size, speed);
            var main = p.main;
            main.startColor = Color.white;
            main.startRotation3D = false;
            main.startRotation = new ParticleSystem.MinMaxCurve(-.65f, .65f);
            main.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            var velocity = p.velocityOverLifetime;
            velocity.enabled = false;
            var limit = p.limitVelocityOverLifetime;
            limit.enabled = false;
        }

        static void AirEmission3(ParticleSystem p, float duration, float rate, int cap, bool loop = false)
        {
            var main = p.main;
            main.duration = duration;
            main.loop = loop;
            main.maxParticles = cap;
            var emission = p.emission;
            emission.rateOverTime = rate;
        }

        static void Cone3(ParticleSystem p, float angle, float radius, Vector3 rotation)
        {
            var shape = p.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = radius;
            shape.rotation = rotation;
        }

        static void SetParticleSize3(ParticleSystem p, Vector3 size)
        {
            var main = p.main;
            main.startColor = Color.white;
            main.startSize3D = true;
            main.startSizeX = size.x;
            main.startSizeY = size.y;
            main.startSizeZ = size.z;
            main.startRotation3D = false;
            main.startRotation = 0f;
        }

        static void SoftFade3(ParticleSystem p, float opacity, float startSize, float hold = .3f)
        {
            var size = p.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = false;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, startSize, 1f, 1f));

            var colour = p.colorOverLifetime;
            colour.enabled = true;
            var fade = new Gradient
            {
                colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                alphaKeys = new[] {
                    new GradientAlphaKey(opacity * .77f, 0f), new GradientAlphaKey(opacity, .13f),
                    new GradientAlphaKey(opacity * .82f, hold), new GradientAlphaKey(0f, 1f)
                }
            };
            colour.color = new ParticleSystem.MinMaxGradient(fade);
        }

        // Shape these project-owned masks through their original Sprite shader.
        static void Paint3(ParticleSystem particle, Color edge, Color mid, Color core, float cut,
            float soft, float noise, float opacity)
        {
            var renderer = particle.GetComponent<ParticleSystemRenderer>();
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetVector("_ColorEdge", edge);
            block.SetVector("_ColorMid", mid);
            block.SetVector("_ColorCore", core);
            block.SetFloat("_Cut", cut);
            block.SetFloat("_Soft", soft);
            block.SetFloat("_MidAt", .16f);
            block.SetFloat("_CoreAt", .68f);
            block.SetFloat("_BandSoft", .22f);
            block.SetFloat("_NoiseAmt", noise);
            block.SetFloat("_NoiseScale", 5f);
            block.SetFloat("_Alpha", opacity);
            block.SetFloat("_Wipe", 0f);
            renderer.SetPropertyBlock(block);
        }

        static GameObject Play3(string key, Vector3 at, Quaternion facing, Vector3 scale, float life,
            bool first = false, bool boostInk = true, Action<GameObject> setup = null)
        {
            return FxPool.PlayOwnedKnight(key, at, facing, first ? scale * FirstSize3 : scale, life, go =>
            {
                go.GetComponent<KnightFxMotion>().Begin();
                if (boostInk) SetFirstInk3(go, first);
                setup?.Invoke(go);
            });
        }

        internal static void SetFirstInk3(GameObject go, bool first)
        {
            if (!go) return;
            var ink = go.GetComponent<ForkInkLane3>();
            if (!ink && !first) return;
            if (!ink) ink = go.AddComponent<ForkInkLane3>();
            ink.Set(first ? FirstGain3 : 1f, InkProperties3);
        }

        internal static void ThrustStar3(Vector3 at, bool first)
        {
            Vector3 face = Camera.main ? Camera.main.transform.forward : Vector3.forward;
            Play3("markingthrust.a.star", at + Vector3.up * .25f, Quaternion.LookRotation(face),
                Vector3.one * DeepMarkSize3, DeepMarkLife3, first);
        }

        internal static void BaseThrust3(Vector3 start, Vector3 aim)
        {
            var facing = Quaternion.LookRotation(aim);
            FxPool.PlayOwnedKnight("markingthrust.primary", start, facing, Vector3.one, BaseThrustLife3, go =>
            {
                var body = PathLayer(go, "streak");
                if (!body) return;
                // T_Streak has its wide end at U=1. Lay a narrow steel spine over the broad blade mask.
                baseThrustBody3 ??= new Mesh
                {
                    name = "Marking Thrust blade burst",
                    vertices = new[] { new Vector3(-.34f, 0f, 0f), new Vector3(.34f, 0f, 0f),
                        new Vector3(-.34f, 0f, BaseThrustLength3), new Vector3(.34f, 0f, BaseThrustLength3),
                        new Vector3(-.11f, .025f, .06f), new Vector3(.11f, .025f, .06f),
                        new Vector3(-.11f, .025f, 3.94f), new Vector3(.11f, .025f, 3.94f) },
                    uv = new[] { Vector2.right, Vector2.one, Vector2.zero, Vector2.up,
                        Vector2.right, Vector2.one, Vector2.zero, Vector2.up },
                    triangles = new[] { 0, 2, 1, 1, 2, 3, 4, 6, 5, 5, 6, 7 }
                };
                SetPathMesh(body, baseThrustBody3, BaseThrustLife3, .46f);
                Paint3(body, new Color(.53f, .32f, .11f), new Color(.93f, .66f, .30f),
                    new Color(1.13f, 1.18f, 1.22f), .022f, .16f, .24f, .78f);
                var renderer = body.GetComponent<ParticleSystemRenderer>();
                var ink = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(ink);
                ink.SetFloat("_Opaque", 0f);
                renderer.SetPropertyBlock(ink);

                var growth = body.sizeOverLifetime;
                growth.enabled = true;
                growth.separateAxes = true;
                growth.x = growth.y = 1f;
                growth.z = new ParticleSystem.MinMaxCurve(1f,
                    AnimationCurve.Linear(0f, .34f, BaseThrustExtend3 / BaseThrustLife3, 1f));
            }, variant: "base-burst");

            FxPool.PlayOwnedKnight("markingthrust.tip", start + aim * BaseThrustLength3, facing,
                Vector3.one, BaseThrustLife3, go => ShapeBaseThrustTip3(go, facing), variant: "base-pierce");
        }

        static void ShapeBaseThrustTip3(GameObject go, Quaternion facing)
        {
            KeepParticles3(go, "Glow", "Sparks");
            var star = PathLayer(go, "Glow");
            if (star)
            {
                // Two tapered rays from the authored Hovl mask, facing the camera at the point of the stab.
                baseThrustStar3 ??= new Mesh
                {
                    name = "Marking Thrust pierce star",
                    vertices = new[] { new Vector3(-.12f, -.48f, 0f), new Vector3(.12f, -.48f, 0f),
                        new Vector3(-.12f, .48f, 0f), new Vector3(.12f, .48f, 0f),
                        new Vector3(-.30f, -.09f, 0f), new Vector3(.30f, -.09f, 0f),
                        new Vector3(-.30f, .09f, 0f), new Vector3(.30f, .09f, 0f) },
                    uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one,
                        Vector2.zero, Vector2.up, Vector2.right, Vector2.one },
                    triangles = new[] { 0, 2, 1, 1, 2, 3, 4, 6, 5, 5, 6, 7 }
                };
                SetPathMesh(star, baseThrustStar3, .18f, .45f);
                var main = star.main;
                main.startDelay = BaseThrustExtend3;
                var camera = Camera.main;
                star.transform.localRotation = Quaternion.Inverse(facing) * (camera ? camera.transform.rotation : Quaternion.identity);
                TintPack3(star, new Color(1f, .71f, .29f, .85f));
            }

            var sparks = PathLayer(go, "Sparks");
            if (!sparks) return;
            ForkArtLane2.PrepareManualParticles(sparks, .22f);
            AirParticles3(sparks, 7, .17f, .075f, 6.2f);
            Cone3(sparks, 16f, .045f, Vector3.zero);
            var sparkMain = sparks.main;
            sparkMain.startDelay = BaseThrustExtend3;
            TintPack3(sparks, new Color(.88f, .94f, 1f, .72f));
        }

        internal static void ThrustStreak3(Vector3 start, Vector3 aim)
        {
            const float life = .32f, length = 3.65f;
            FxPool.PlayOwnedKnight("markingthrust.primary", start + aim * (length * .5f), Quaternion.LookRotation(aim),
                Vector3.one, life, go =>
                {
                    var streak = PathLayer(go, "streak");
                    if (!streak) return;
                    SetPathSlash(streak, life, new Vector3(1.02f, .68f, length), .50f);
                    FxPool.KnightInk(streak.GetComponent<ParticleSystemRenderer>(),
                        new Color(.94f, .98f, 1f), new Color(.56f, .64f, .69f), new Color(.54f, .37f, .15f));
                    var growth = streak.sizeOverLifetime;
                    growth.enabled = true;
                    growth.separateAxes = true;
                    growth.x = growth.y = 1f;
                    growth.z = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, .56f, .15f, 1f));
                }, variant: "steel-contact");
        }

        static void ShapeBlackLane3(GameObject go)
        {
            foreach (string layer in new[] { "char", "glow" })
            {
                var ground = PathLayer(go, layer);
                SetPathParticle(ground, BlackLaneLife3, new Vector3(1.14f, .4f, 1.45f), .82f);
                if (ground) FxPool.KnightGround(ground);
            }

            var flame = PathLayer(go, "licks");
            if (flame)
            {
                SetPathParticle(flame, .50f, new Vector3(.41f, .43f, 1f), .42f);
                flame.transform.localPosition = new Vector3(.06f, .17f, .10f);
                AirEmission3(flame, 3.61f, 0f, 2);
                var emission = flame.emission;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1, 1, 9, .43f) });
                var swell = flame.sizeOverLifetime;
                swell.enabled = true;
                swell.separateAxes = false;
                swell.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, .65f, .44f, 1f));
            }

            var ember = PathLayer(go, "embers");
            if (!ember) return;
            AirParticles3(ember, 1, .64f, .075f, 1.26f);
            Cone3(ember, 25f, .16f, new Vector3(-90f, 0f, 0f));
            AirEmission3(ember, 3.36f, .88f, 3);
            SoftFade3(ember, .80f, .66f, hold: .25f);
        }

        internal static void BlackLane3(Vector3 from, Vector3 aim, float reach)
        {
            const float lead = .65f;
            const int tiles = 7;
            float length = Mathf.Max(6f, reach - lead);
            float pitch = length / tiles;
            var right = Vector3.Cross(Vector3.up, aim);
            var facing = Quaternion.LookRotation(aim) * Quaternion.Euler(0f, 90f, 0f);
            var battle = Battle.I;
            for (int i = 0; i < tiles; i++)
            {
                var at = Ground4(from + aim * (lead + (i + .5f) * pitch) + right * (.075f * Mathf.Sin(i * 2.4f)));
                var pose = facing * Quaternion.Euler(0f, i % 2 == 0 ? 0f : 180f, 0f);
                Battle.After(.10f + .15f * i / (tiles - 1), () =>
                {
                    if (!battle || Battle.I != battle || battle.over) return;
                    Play3("markingthrust.b.soot", at, pose, new Vector3(pitch * 1.12f, 1f, 1f), BlackLaneLife3,
                        boostInk: false);
                });
            }
        }


        static void ShapeFinalStroke3(ParticleSystem stroke)
        {
            if (!stroke) return;
            // The low tip of Slash3 is to the right of the texture centre. Seat that tip on the impact.
            finalStroke3 ??= new Mesh
            {
                name = "Final Stroke slash",
                vertices = new[] { new Vector3(-1.13f, -.33f, 0f), new Vector3(.56f, -.33f, 0f),
                    new Vector3(-1.13f, 2.77f, 0f), new Vector3(.56f, 2.77f, 0f) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one },
                triangles = new[] { 0, 2, 1, 1, 2, 3 }
            };
            SetPathMesh(stroke, finalStroke3, FinalStrokeLife3, (FinalStrokeFall3 + FinalStrokeHold3) / FinalStrokeLife3);
        }

        internal static void LeapImpact3(Vector3 heroAt, Vector3 landing, Vector3 aim, bool longLeap)
        {
            if (longLeap)
            {
                float front = Vector3.Dot(KnightFx.Flat(landing - heroAt), aim);
                LeapDust3(Ground4(landing + aim * Mathf.Max(0f, .85f - front)), aim);
                return;
            }

            const float drop = 1.30f;
            var ground = Ground4(heroAt + aim * 1.2f);
            var camera = Camera.main;
            var towardCamera = camera ? KnightFx.Flat(camera.transform.position - ground).normalized : -aim;
            if (towardCamera == Vector3.zero) towardCamera = -aim;
            var slashPose = Quaternion.LookRotation(towardCamera) * Quaternion.Euler(-22f, 18f, -8f);
            Play3("headsmansleap.a.cut", ground + Vector3.up * (drop + .09f), slashPose, Vector3.one, FinalStrokeLife3,
                boostInk: false, setup: go => go.GetComponent<KnightFxMotion>().Slide(Vector3.down * drop, FinalStrokeFall3));

            var battle = Battle.I;
            var facing = Quaternion.LookRotation(aim);
            Battle.After(FinalStrokeFall3, () =>
            {
                if (!battle || Battle.I != battle || battle.over) return;
                Play3("headsmansleap.primary", Ground4(landing), facing, Vector3.one * .70f, .45f, boostInk: false);
                Play3("gravequake.ground", ground, facing, new Vector3(.53f, .55f, .68f), .89f, boostInk: false);
                Play3("cleave.b.wake", ground + Vector3.up * .05f, facing, new Vector3(.64f, .42f, .64f), .52f, boostInk: false);
            });
        }


        static void LeapDust3(Vector3 centre, Vector3 aim)
        {
            const float life = .64f;
            var go = Play3("headsmansleap.b.dust", centre, Quaternion.LookRotation(aim), Vector3.one, life);
            var dust = PathLayer(go, "dust");
            if (!dust) return;
            const int count = 16;
            for (int i = 0; i < count; i++)
            {
                float yaw = 360f * i / count;
                var outward = Quaternion.Euler(0f, yaw, 0f) * aim;
                float radius = .90f + .15f * Mathf.Sin(i * 2.4f);
                var at = Ground4(centre + outward * radius) + Vector3.up * .13f;
                dust.Emit(new ParticleSystem.EmitParams
                {
                    position = at,
                    velocity = outward * 2.6f + Vector3.up * .32f,
                    startSize = .81f + .11f * Mathf.Cos(i * 2.1f),
                    rotation = i * 41f,
                    startLifetime = life,
                    startColor = Color.white
                }, 1);
            }
        }

        internal static void DeepCut3(Hero hero, Vector3 from, Vector3 aim, int cut, bool first) =>
            Play3("rendingflurry.a.cut", from + Vector3.up, Quaternion.LookRotation(aim),
                Vector3.one * 1.23f, .50f, first,
                setup: go => go.GetComponent<KnightFxMotion>().OnBlade(hero, KnightFx.Flurry, aim, cut));

        internal static GameObject FlurrySwing3(Hero hero, Vector3 aim, int cut, bool unforked)
        {
            GameObject Spawn(int pass, Vector3 scale, float life) =>
                Play3("rendingflurry.primary", hero.transform.position, Quaternion.LookRotation(aim),
                    scale, life, boostInk: false, setup: go =>
                    {
                        var arc = go.GetComponent<ParticleSystem>();
                        arc.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                        var main = arc.main;
                        bool raised = pass >= 0;
                        main.startDelay = raised ? FlurryPassDelay3 * pass : 0f;
                        main.startLifetime = raised ? FlurrySteelLife3 : FlurryCutLife3;
                        ForkArtLane2.FadeParticles(arc, raised ? .73f : .52f);
                        SteelEdgeInk3(arc, raised ? new Color(.72f, .79f, .84f, 0f) : new Color(.58f, .63f, .66f, 0f),
                            raised ? 1.12f - pass * .14f : .55f, raised ? 2.6f - pass * .32f : 1.45f);
                        go.GetComponent<KnightFxMotion>().OnBlade(hero, KnightFx.Flurry, aim, cut, pass);
                    });

            if (!unforked) return Spawn(-1, new Vector3(.98f, .52f, .98f), FlurryCutLife3);
            var lead = Spawn(0, new Vector3(.61f, .80f, .61f), FlurrySteelLife3);
            Spawn(1, new Vector3(.55f, .72f, .55f), FlurrySteelLife3 + FlurryPassDelay3);
            Spawn(2, new Vector3(.59f, .87f, .59f), FlurrySteelLife3 + 2f * FlurryPassDelay3);
            return lead;
        }

        internal static void ReapingCut3(Vector3 from, Vector3 aim, bool first)
        {
            var cuts = Play3("rendingflurry.b.cut", from + Vector3.up * 1.67f,
                Quaternion.LookRotation(aim), new Vector3(.50f, .62f, .50f), ReapingCutLife3, first);
            ForkArtLane2.StartBurst(cuts);
        }

        internal static void FlurrySpatter3(Vector3 at, Vector3 aim, bool first) =>
            Play3("rendingflurry.a.spatter", at, Quaternion.LookRotation(aim), Vector3.one * .86f, .58f, first);


        internal static void DoomSpread3(Vector3 at, Vector3 to, bool first)
        {
            Vector3 travel = to - at;
            if (travel.sqrMagnitude < .01f) return;
            var facing = Quaternion.LookRotation(travel);
            Play3("doomingblow.spread", at + travel * .5f, facing, new Vector3(.45f, .45f, travel.magnitude),
                .32f, first);
            Play3("doomingblow.spread", at, facing, new Vector3(.76f, .76f, .92f), DoomSpreadTravel3,
                first, setup: go => go.GetComponent<KnightFxMotion>().Slide(travel, DoomSpreadTravel3));
            var battle = Battle.I;
            Battle.After(DoomSpreadTravel3, () =>
            {
                if (battle && Battle.I == battle && !battle.over)
                    GoldDoomImpact(to, facing, .64f, first);
            });
        }


        internal static void DoomBaseImpact3(Hero hero, Enemy foe, bool first = false)
        {
            var struck = Vector3.Lerp(foe.Pos, foe.MarkerPoint, .78f);
            var forward = hero ? KnightFx.Flat(hero.transform.forward).normalized : Vector3.forward;
            GoldDoomImpact(struck, Quaternion.LookRotation(forward), 1.20f, first);
        }

        static void GoldDoomImpact(Vector3 at, Quaternion facing, float scale, bool first) =>
            Play3("doomingblow.star", at, facing, Vector3.one * scale, .58f, first);




        internal static void DoomBaseColumn3(Enemy foe, float life, bool first = false)
        {
            DoomColumnEnd3(foe, 0f);
            FollowDoomGlyph("doomingblow.strand", foe, foe, .33f, life, Vector3.one * .98f, first);
        }


        internal static void DoomColumn3(Enemy foe, object sentence, int level, bool first, float markLife = float.PositiveInfinity)
        {
            bool spreading = sentence == null;
            if (spreading) DoomColumnEnd3(foe, 0f);
            float height = spreading ? .39f : .45f + level * .41f;
            Vector3 scale = spreading ? Vector3.one * .83f : Vector3.one * (1.14f - level * .08f);
            FollowDoomGlyph(spreading ? DoomSpreadMark3 : DoomSentenceMark3, foe, sentence ?? foe, height, markLife, scale, first);
        }

        static void FollowDoomGlyph(string key, Enemy foe, object owner, float height, float life, Vector3 scale, bool first)
        {
            Play3(key, foe.MarkerPoint + Vector3.up * height, Quaternion.identity, scale,
                float.PositiveInfinity, first, setup: go =>
                {
                    SetDoomGlyphDuration(go, 1.22f, loop: true);
                    var strand = go.GetComponent<DoomStrandLane3>() ?? go.AddComponent<DoomStrandLane3>();
                    strand.Follow(foe, owner, height, life);
                });
        }

        static void ShapeDoomGlyphs(GameObject go, string key)
        {
            foreach (var particle in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var renderer = particle.GetComponent<ParticleSystemRenderer>();
                if (!renderer || !renderer.enabled) continue;
                float size = particle.name == "core" ? .43f : .89f;
                SetPathParticle(particle, 1.22f, Vector3.one * size, .87f);
                if (key == DoomSentenceMark3)
                {
                    renderer.renderMode = ParticleSystemRenderMode.Billboard;
                    renderer.alignment = ParticleSystemRenderSpace.View;
                }
                AirEmission3(particle, 1.12f, 0f, 2, loop: true);
            }
        }


        static void SetDoomGlyphDuration(GameObject go, float life, bool loop)
        {
            foreach (var particle in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (!particle.GetComponent<ParticleSystemRenderer>().enabled) continue;
                var main = particle.main;
                main.loop = loop;
                main.startLifetime = life;
            }
        }

#if GM_SANDBOX
        internal static void PreviewDoom3(Vector3 at, Vector3 aim, ForkSide side, bool first)
        {
            if (side != ForkSide.B) GoldDoomImpact(at + Vector3.up, Quaternion.LookRotation(aim), 1.15f, first);
            string key = side == ForkSide.None ? "doomingblow.strand" : side == ForkSide.A ? DoomSpreadMark3 : DoomSentenceMark3;
            float life = side == ForkSide.B ? .24f : 1.2f;
            Play3(key, at + Vector3.up * 1.65f, Quaternion.identity, Vector3.one, life, first,
                setup: go => SetDoomGlyphDuration(go, life, loop: false));
        }
#endif


        internal static void DoomExecution3(Vector3 at, bool first)
        {
            at = Ground4(at);
            var forward = Hero.I ? KnightFx.Flat(Hero.I.transform.forward).normalized : Vector3.forward;
            var facing = Quaternion.LookRotation(forward);
            const float fall = .19f, drop = 2.6f;
            var contact = at + Vector3.up * 1.95f;
            var blade = Play3("doomingblow.b.cut", contact + Vector3.up * drop,
                facing * Quaternion.Euler(82f, 16f, -12f), Vector3.one, .39f, boostInk: false,
                setup: go => go.GetComponent<KnightFxMotion>().Slide(Vector3.down * drop, fall));
            var battle = Battle.I;
            void Impact()
            {
                if (battle && Battle.I == battle && !battle.over)
                    Play3("doomingblow.b.end", at + Vector3.up * .39f, facing, Vector3.one * 1.12f, .52f, first);
            }
            if (blade) Battle.After(fall, Impact);
            else Impact();
        }

        internal static void GravePulse3(Vector3 at, float radius, bool first)
        {
            for (int i = 0; i < CirclePulsePieces3; i++)
            {
                float turn = i * (360f / CirclePulsePieces3);
                var facing = Quaternion.Euler(0f, turn, 0f);
                var radial = facing * Vector3.forward;
                var start = at + radial * Mathf.Max(1.5f, radius * (i % 2 == 0 ? .48f : .58f));
                var end = at + radial * (radius * .84f);
                start.y = Horde.GroundY(start, at.y) + .43f;
                end.y = Horde.GroundY(end, at.y) + .62f;
                Play3("gravecircle.a.pulse", start, facing, Vector3.one, CirclePulseLife3, first,
                    setup: go => go.GetComponent<KnightFxMotion>().Slide(end - start, CirclePulseTravel3));
            }
        }


        internal static void GravePlant3(ZoneFx zone, bool rising)
        {
            var centre = Ground4(zone.At);
            float radius = zone.Radius * Stats.Area;
            var rimScale = new Vector3(radius / 4.7f, 1f, radius / 4.7f);
            Watch(FxPool.PlayOwnedKnight("gravecircle.b.rim", centre, Quaternion.identity, rimScale,
                float.PositiveInfinity, null));
            foreach (float angle in StakeAngles3)
            {
                var yaw = Quaternion.Euler(0f, angle, 0f);
                var at = Ground4(centre + yaw * Vector3.forward * (radius * .94f));
                var stake = FxPool.PlayOwnedKnight("gravecircle.b.stakes", at, yaw, Vector3.one, float.PositiveInfinity, go =>
                {
                    var bounds = go.GetComponent<MeshFilter>().sharedMesh.bounds;
                    float scale = StakeHeight3 / bounds.size.y;
                    go.transform.localScale = Vector3.one * scale;
                    go.transform.position -= Vector3.up * (bounds.min.y * scale);
                });
                Watch(stake, StakeHeight3 + .04f, rising ? StakeDelay3 : 0f, rising ? StakeRise3 : 0f);
                var beam = FxPool.PlayOwnedKnight("gravecircle.b.rise", at, yaw, Vector3.one, float.PositiveInfinity, go =>
                {
                    var main = go.GetComponent<ParticleSystem>().main;
                    main.startDelay = rising ? StakeDelay3 : 0f;
                });
                Watch(beam);
            }

            void Watch(GameObject go, float travel = 0f, float delay = 0f, float rise = 0f)
            {
                if (!go) return;
                var art = go.GetComponent<GraveRimLane3>() ?? go.AddComponent<GraveRimLane3>();
                art.Watch(zone, travel, delay, rise);
            }
        }

        internal static void DoomColumnEnd3(object sentence, float linger = .6f)
        {
            DoomStrandLane3.Stop(sentence, linger);
        }
    }

    internal sealed class GraveRimLane3 : MonoBehaviour
    {
        ZoneFx zone;
        Vector3 seated;
        float distance, risesAt, riseTime, sinksAt, sinkFrom;
        internal void Watch(ZoneFx planted, float travel, float delay, float rise)
        {
            zone = planted;
            seated = transform.position;
            distance = travel;
            risesAt = Time.time + delay;
            riseTime = rise;
            sinksAt = 0f;
            if (rise > 0f) transform.position = seated - Vector3.up * distance;
        }

        void LateUpdate()
        {
            if (zone == null) return;
            float now = Time.time;
            if (zone.Done && sinksAt == 0f)
            {
                if (distance == 0f || zone.SilentEnd)
                {
                    FxPool.Stop(gameObject, 0f);
                    zone = null;
                    return;
                }
                sinksAt = now;
                sinkFrom = seated.y - transform.position.y;
                FxPool.Stop(gameObject, KnightFxFork.StakeSink3);
            }
            if (sinksAt > 0f)
                transform.position = seated - Vector3.up * Mathf.Lerp(sinkFrom, distance, (now - sinksAt) / KnightFxFork.StakeSink3);
            else if (riseTime > 0f)
                transform.position = seated - Vector3.up * Mathf.Lerp(distance, 0f, (now - risesAt) / riseTime);
        }

        void OnDisable()
        {
            zone = null;
        }
    }

    // Apply Path-only masks to shared effects after the hero and zones have updated.
    internal sealed class PathArtWatchLane3 : MonoBehaviour
    {
        void LateUpdate()
        {
            ForkSide circle = Forks.Side("gravecircle");
            bool forkedFlurry = Forks.Side("rendingflurry") != ForkSide.None;
            bool frostWake = Forks.Side("rimesweep") == ForkSide.A;
            if (circle != ForkSide.A && !forkedFlurry && !frostWake) return;
            foreach (var (key, go) in FxPool.LiveFrom(0))
            {
                if (!go) continue;
                bool circleArt = circle == ForkSide.A && key is ("zone_hex" or "zone_hex_t3" or "zone_hex_tick" or "zone_hex_end");
                bool windup = key switch
                {
                    "rendingflurry.primary" => forkedFlurry,
                    "rimesweep.primary" => frostWake,
                    _ => false
                };
                if (!circleArt && !windup) continue;
                var art = go.GetComponent<PathArtMaskLane3>() ?? go.AddComponent<PathArtMaskLane3>();
                if (circleArt && key == "zone_hex") art.Apply("ring", "rim");
                else art.Apply();
            }
        }
    }

    internal sealed class PathArtMaskLane3 : MonoBehaviour
    {
        ParticleSystemRenderer[] layers;
        bool[] hidden;
        bool applied;

        internal void Apply(string keepFirst = null, string keepSecond = null)
        {
            if (applied) return;
            if (layers == null)
            {
                layers = GetComponentsInChildren<ParticleSystemRenderer>(true);
                hidden = new bool[layers.Length];
            }
            for (int i = 0; i < layers.Length; i++)
            {
                var layer = layers[i];
                hidden[i] = layer.forceRenderingOff;
                if (layer.name != keepFirst && layer.name != keepSecond) layer.forceRenderingOff = true;
            }
            applied = true;
        }

        void OnDisable()
        {
            if (!applied) return;
            for (int i = 0; i < layers.Length; i++)
            {
                var layer = layers[i];
                if (layer) layer.forceRenderingOff = hidden[i];
            }
            applied = false;
        }
    }

    // The pool reuses the rendered instance, so restore its shaped colours on every ordinary cast.
    internal sealed class ForkInkLane3 : MonoBehaviour
    {
        ParticleSystemRenderer[] layers;
        Color?[,] baseline;
        string[] fields;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        internal void Set(float gain, string[] properties)
        {
            if (layers == null)
            {
                fields = properties;
                layers = GetComponentsInChildren<ParticleSystemRenderer>(true);
                baseline = new Color?[layers.Length, fields.Length];
                for (int i = 0; i < layers.Length; i++)
                {
                    var material = layers[i].sharedMaterial;
                    if (!material) continue;
                    layers[i].GetPropertyBlock(block);
                    for (int j = 0; j < fields.Length; j++)
                        if (material.HasProperty(fields[j]))
                            baseline[i, j] = block.HasVector(fields[j]) ? (Color)block.GetVector(fields[j]) :
                                block.HasColor(fields[j]) ? block.GetColor(fields[j]) : material.GetColor(fields[j]);
                }
            }

            for (int i = 0; i < layers.Length; i++)
            {
                layers[i].GetPropertyBlock(block);
                for (int j = 0; j < fields.Length; j++)
                {
                    if (!baseline[i, j].HasValue) continue;
                    Color c = baseline[i, j].Value;
                    block.SetVector(fields[j], new Vector4(c.r * gain, c.g * gain, c.b * gain, c.a));
                }
                layers[i].SetPropertyBlock(block);
            }
        }

        void OnDisable() { if (layers != null) Set(1f, fields); }
    }

    internal sealed class DoomStrandLane3 : MonoBehaviour
    {
        static readonly System.Collections.Generic.HashSet<DoomStrandLane3> Active = new();
        Enemy target;
        int targetSerial;
        object owner;
        float offset, until;

        internal void Follow(Enemy foe, object sentence, float height, float life)
        {
            target = foe;
            targetSerial = foe.serial;
            owner = sentence;
            offset = height;
            until = Time.time + life;
            Active.Add(this);
        }

        internal static void Stop(object sentence, float linger)
        {
            foreach (var strand in Active)
                if (strand.owner == sentence) strand.Fall(linger);
        }

        void Fall(float linger = .6f)
        {
            target = null;
            owner = null;
            FxPool.Stop(gameObject, linger);
        }

        void LateUpdate()
        {
            if (owner == null) return;
            if (!target || target.serial != targetSerial || !target.Alive || !target.Cursed || Time.time >= until) Fall();
            else transform.position = target.MarkerPoint + Vector3.up * offset;
        }

        void OnDisable()
        {
            target = null;
            owner = null;
            Active.Remove(this);
        }
    }
}
