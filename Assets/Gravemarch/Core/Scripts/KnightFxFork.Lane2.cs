using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Gravemarch.Core
{
    internal static partial class KnightFxFork
    {
        const float FirstSize2 = 1.25f, FirstGain2 = 1.6f;
        internal const string CleaveBase = "cleave.base.slash";
        internal const string Sundering = "cleave.b.wave";
        const string Drag = "harvest.a.drag", Blade = "harvest.b.blade",
            WinterTrail = "rimesweep.b.trail", Snap = "shatterblow.a.snap",
            Pillar = "rimestomp.a.pillar", FrostRoad = "rimestomp.b.road";
        const string Crescent = "rimesweep.b.crescent";
        static readonly string[] Colours2 =
        {
            "_Color", "_TintColor", "_Maincolor", "_AddColor", "_GlowColor", "_FresnelColor",
            "_FrontFacesColor", "_BackFacesColor", "_EmissionColor", "_ColorGradingDark", "_ColorGradingMiddle", "_ColorGradingLight",
            "_ShapeColor", "_Shape2Color", "_Shape3Color"
        };
        static readonly int Emission2 = Shader.PropertyToID("_Emission"), Opacity2 = Shader.PropertyToID("_Opacity");

        static bool Shape2(string role, GameObject go)
        {
            switch (role)
            {
                case CleaveBase:
                    KeepParticles3(go, "Slash");
                    var slash = ColumnLayer3(go, "Slash");
                    slash.transform.localPosition = Vector3.zero;
                    ShapeSteelEdge(slash, .29f, new Color(.69f, .73f, .73f, 0f), .68f, 1.56f);
                    break;
                case WinterTrail:
                    foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        var main = p.main;
                        main.simulationSpace = ParticleSystemSimulationSpace.World;
                        main.startLifetime = new ParticleSystem.MinMaxCurve(.19f, .32f);
                        var emission = p.emission;
                        emission.rateOverTime = 26f;
                        emission.rateOverDistance = 0f;
                        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 2) });
                    }
                    break;
                case Snap:
                    ShapeColdSnap(go);
                    break;
                case Crescent:
                    Keep2(go, "Sword Slash 2", "Slash2");
                    Paint2(go, _ => new Color(.56f, .84f, 1f));
                    break;
                case Pillar:
                    Keep2(go, "Core", "Detail");
                    ForkArtLane2.For(go).SeatPillar();
                    break;
                default: return false;
            }
            foreach (var light in go.GetComponentsInChildren<Light>(true)) light.enabled = false;
            return true;
        }

        static void Keep2(GameObject go, params string[] layers)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                if (!layers.Contains(r.name)) r.enabled = false;
            foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (layers.Contains(p.name)) continue;
                var emission = p.emission;
                emission.enabled = false;
                var emitters = p.subEmitters;
                emitters.enabled = false;
            }
        }

        static void SetBurst2(ParticleSystem p, short count)
        {
            var emission = p.emission;
            emission.rateOverTime = emission.rateOverDistance = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
        }



        static void ShapeColdSnap(GameObject go)
        {
            var p = go.GetComponent<ParticleSystem>();
            var main = p.main;
            main.startDelay = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(3.2f, 5f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(.24f, .36f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.7f, 3.2f);
            main.startColor = new Color(.72f, .89f, 1f);
            main.gravityModifier = 0f;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var shape = p.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            shape.radius = .34f;
            shape.angle = 38f;
            var size = p.sizeOverLifetime;
            size.enabled = false;
            var velocity = p.velocityOverLifetime;
            velocity.enabled = false;
            ForkArtLane2.FadeParticles(p, .38f);
            SetBurst2(p, 7);
        }

        // Only Hovl and Toolkit role variants are recoloured. Owned Synty inputs
        // use their shipped materials, with size and emission adjusted per cast.
        static void Paint2(GameObject go, Func<Renderer, Color> pigment)
        {
            var block = new MaterialPropertyBlock();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mat = r.sharedMaterial;
                if (!r.enabled || !mat) continue;
                Color ink = pigment(r);
                bool hovl = mat.shader.name == "Shader Graphs/HS_SwordSlash";
                r.GetPropertyBlock(block);
                foreach (string field in Colours2)
                {
                    if (!mat.HasProperty(field)) continue;
                    Color from = mat.GetColor(field);
                    Color pigmentColor = r.name == "Sword Slash 12" && field == "_AddColor"
                        ? new Color(.89f, .80f, .79f) : ink;
                    Color to = pigmentColor * Mathf.Clamp(from.maxColorComponent, .15f, 1.15f);
                    to.a = from.a;
                    block.SetColor(field, to);
                }
                if (hovl)
                {
                    block.SetFloat(Opacity2, .75f);
                    block.SetFloat(Emission2, Mathf.Min(1.05f, mat.GetFloat(Emission2) * 1.4f));
                }
                r.SetPropertyBlock(block);
                if (!r.TryGetComponent<ParticleSystem>(out var p)) continue;
                var color = p.colorOverLifetime;
                color.enabled = false;
                var main = p.main;
                main.startColor = Color.white;
            }
        }

        internal static bool BeginLane2Cast(Hero hero, OwnedSkill skill, Vector3 at)
        {
            bool first = Forks.FirstCast(skill);
            if (first) Forks.FirstCastLight(hero, skill);
            Forks.SideSound(skill, at);
            return first;
        }

        static GameObject Play2(string role, Vector3 at, Quaternion facing, Vector3 scale, float life,
            bool first = false, bool shipped = false, Action<GameObject> shape = null) =>
            FxPool.PlayOwnedKnight(role, at, facing, scale * (first ? FirstSize2 : 1f), life, go =>
            {
                // This key can also be played from an existing base function.
                go.GetComponent<KnightFxMotion>().Begin();
                shape?.Invoke(go);
                if (first) ForkArtLane2.For(go).Boost(shipped, FirstGain2);
            });

        static GameObject Play2(string role, Vector3 at, Quaternion facing, float scale, float life,
            bool first = false, bool shipped = false, Action<GameObject> shape = null) =>
            Play2(role, at, facing, Vector3.one * scale, life, first, shipped, shape);

        internal static void BaseCleave(SwingCall swing, int direction)
        {
            var at = swing.origin + Vector3.up * 1.27f + swing.aim * 1.05f;
            var facing = Quaternion.LookRotation(swing.aim) * Quaternion.Euler(-14f, 0f, 8f * direction);
            float scale = Mathf.Clamp(swing.reach / 2.5f, .94f, 1.24f);
            FxPool.PlayOwnedKnight(CleaveBase, at, facing, new Vector3(direction * scale, .72f, scale * .85f), .29f, null);
        }


        internal static void SunderingWave(Vector3 at, Vector3 direction, float reach, float seconds, bool first)
        {
            Vector3 ground = ForkCombatLane2.Ground(at);
            Vector3 start = ForkCombatLane2.Ground(ground + direction * ForkArtLane2.SunderingLead);
            var facing = Quaternion.LookRotation(direction);
#if GM_SANDBOX
            if (SandboxArena.Current && SandboxArena.Current.SunderingAuditionSource != null)
            {
                var section = SpawnSunderingSection(start, facing, seconds + ForkArtLane2.SunderingTail, first);
                if (section) section.RollSundering(ground, direction, reach, seconds, first);
                return;
            }
#endif
            const float tail = .15f;
            var wave = Play3(Sundering, start + Vector3.up * 1.05f, facing, Vector3.one, seconds + tail, first,
                setup: go =>
                {
                    SetPathLifetime(PathLayer(go), seconds + tail);
                    SetPathLifetime(PathLayer(go, "SlashPath"), seconds + tail);
                });
            if (wave) ForkArtLane2.For(wave).RollSundering(ground, direction, reach, seconds, first, moving: true);
        }

        internal static void SunderingDust(Vector3 centre, Quaternion facing, bool first) =>
            Play3("cleave.b.wake", centre + Vector3.up * .07f, facing, new Vector3(.84f, .52f, .95f), .55f, first);


        internal static void SunderingContacts(IEnumerable<Enemy> foes, Vector3 direction, HashSet<Enemy> shown, bool first)
        {
            if (shown.Count >= 10) return;
            foreach (var foe in foes)
            {
                if (!foe || !shown.Add(foe)) continue;
                Play3("cleave.b.contact", foe.MarkerPoint, Quaternion.LookRotation(direction), Vector3.one, .25f, first);
                if (shown.Count >= 10) break;
            }
        }

        internal static ForkArtLane2 SpawnSunderingSection(Vector3 at, Quaternion facing, float life, bool first)
        {
            var section = FxPool.PlayOwnedKnight(Sundering, at, facing, Vector3.one, life, null);
            if (!section) return null;
            var art = ForkArtLane2.For(section);
            art.EmitSundering(first);
#if GM_SANDBOX
            if (SandboxArena.Current) SandboxArena.Current.RecordSunderingSection(art, life);
#endif
            return art;
        }

        internal static void Earthshaker(Vector3 at, Vector3 direction, float reach, bool first)
        {
            Play2("cleave.ground", ForkCombatLane2.Ground(at), Quaternion.LookRotation(direction),
                new Vector3(reach, .35f, reach), .30f, first, shipped: true);
        }


        internal static void HarvestDrag(Vector3 at, float stop, float seconds,
            IEnumerable<Vector3> pulled, bool first)
        {
            const int streams = 8;
            var distances = new float[streams];
            foreach (var foe in pulled)
            {
                Vector3 offset = KnightFx.Flat(foe - at);
                float angle = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
                int sector = Mathf.RoundToInt(angle * streams / 360f + streams) % streams;
                distances[sector] = Mathf.Max(distances[sector], offset.magnitude);
            }

            float life = seconds + .13f;
            var drops = Play3("harvest.a.drops", at, Quaternion.identity, Vector3.one, life, boostInk: false);
            var emitter = PathLayer(drops, "drops");
            for (int i = 0; i < streams; i++)
            {
                float angle = i * 360f / streams;
                Vector3 radial = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                float distance = Mathf.Clamp(distances[i], stop + 1.8f + (i % 3) * .36f, stop + 3.2f);
                Vector3 start = ForkCombatLane2.Ground(at + radial * distance) + Vector3.up * .65f;
                Vector3 end = ForkCombatLane2.Ground(at + radial * stop) + Vector3.up * .44f;
                var arc = Play3(Drag, start, Quaternion.LookRotation(radial), Vector3.one * .80f, life, first, boostInk: false,
                    setup: go => SetPathLifetime(PathLayer(go), life));
                if (arc) ForkArtLane2.For(arc).PullHarvest(start, end, seconds, angle);

                EmitHarvestDrops(emitter, start, end, radial, seconds);
            }
        }

        internal static void HarvestTideSpin(Vector3 at, Vector3 direction, bool first)
        {
            const float pull = .43f;
            var drops = Play3("harvest.a.drops", at, Quaternion.identity, Vector3.one, pull, boostInk: false);
            var emitter = PathLayer(drops, "drops");
            for (int i = 0; i < 3; i++)
            {
                var outward = Quaternion.Euler(0f, i * 120f, 0f) * direction;
                var start = at + outward * 3.1f + Vector3.up * .89f;
                var end = at + outward * 1.25f + Vector3.up * .62f;
                var arc = Play3(Drag, start, Quaternion.LookRotation(outward), Vector3.one, .56f, first, boostInk: false,
                    setup: go => SetPathLifetime(PathLayer(go), .56f));
                if (arc) ForkArtLane2.For(arc).PullHarvest(start, end, pull, Mathf.Atan2(outward.x, outward.z) * Mathf.Rad2Deg);
                EmitHarvestDrops(emitter, start, end, outward, pull);
            }
        }

        static void EmitHarvestDrops(ParticleSystem emitter, Vector3 start, Vector3 end, Vector3 outward, float seconds)
        {
            if (!emitter) return;
            var side = Vector3.Cross(Vector3.up, outward);
            for (int i = 0; i < 4; i++)
            {
                var from = Vector3.Lerp(start, end, .17f * i) + side * (.22f - .15f * i) + Vector3.up * .18f;
                emitter.Emit(new ParticleSystem.EmitParams
                {
                    position = from,
                    velocity = (end - from) / seconds,
                    startSize = .36f - .048f * i,
                    startLifetime = seconds,
                    startColor = Color.white
                }, 1);
            }
        }


        internal static void HarvestBladeSpin(Hero hero, Vector3 at, Vector3 direction, bool first) =>
            Play3(Blade, at + Vector3.up * 1.1f, Quaternion.LookRotation(direction), Vector3.one * .86f, .44f, first,
                setup: go => go.GetComponent<KnightFxMotion>().OnBlade(hero, KnightFx.Harvest, direction, 0));


        internal sealed class HarvestBladeArt
        {
            readonly ForkArtLane2 art;
            readonly int version;
            readonly float began = Time.time;
            readonly bool first;
            Vector3 lastTrail;
            bool ended;

            internal HarvestBladeArt(GameObject go, Vector3 origin, bool first)
            {
                art = go ? ForkArtLane2.For(go) : null;
                version = art ? art.Version : 0;
                lastTrail = origin;
                this.first = first;
            }

            internal void Move(Vector3 position, Vector3 direction)
            {
                if (ended || !art || art.Version != version) return;
                Vector3 centre = position + Vector3.up * 1.07f;
                var facing = Quaternion.LookRotation(direction);
                art.transform.SetPositionAndRotation(centre, facing * Quaternion.Euler(0f, -90f, 130f + (Time.time - began) * 980f));
                if ((position - lastTrail).sqrMagnitude < .58f * .58f) return;
                Play3("harvest.b.trail", centre - direction * .30f, facing, Vector3.one, .17f, first);
                lastTrail = position;
            }

            internal void Stop(Vector3 end, Vector3 direction, bool spark = false)
            {
                if (ended) return;
                ended = true;
                if (art && art.Version == version) FxPool.Stop(art.gameObject, .10f);
                if (spark)
                    Play3("harvest.b.spark", end + Vector3.up * 1.07f, Quaternion.LookRotation(direction),
                        Vector3.one, .27f, first);
            }
        }

        internal static HarvestBladeArt FlyingHarvestBlade(Vector3 at, Vector3 direction, bool first)
        {
            var facing = Quaternion.LookRotation(direction) * Quaternion.Euler(0f, -90f, 130f);
            return new HarvestBladeArt(Play3(Blade, at + Vector3.up * 1.07f, facing, Vector3.one * .62f, .60f, first), at, first);
        }


        internal static void HoldRimeWake(Vector3 at, Vector3 direction, float reach, float angle, float width, float seconds,
            float sweep, bool first)
        {
            float halfArc = Mathf.Min(angle * .5f, 78f);
            var battle = Battle.I;
            for (int i = 0; i < 5; i++)
            {
                float fraction = i / 4f;
                var radial = ForkCombatLane2.Turn(direction, Mathf.Lerp(-halfArc, halfArc, fraction) * Mathf.Sign(sweep));
                float radius = Mathf.Max(1f, reach - width * .40f);
                var ground = ForkCombatLane2.Ground(at + radial * radius) + Vector3.up * .09f;
                var tangent = Quaternion.LookRotation(radial) * Quaternion.Euler(0f, Mathf.Sign(sweep) * 83f, 0f);
                float delay = i * .027f;
                Battle.After(delay, () =>
                {
                    if (!battle || Battle.I != battle || battle.over) return;
                    Play3("rimesweep.ground", ground, tangent, new Vector3(1.14f, 1f, Mathf.Max(1f, radius * .4f)),
                        seconds, first, setup: go => SetPathLifetime(PathLayer(go, "Slash"), seconds));
                });
            }
        }

        internal static void WinterCrescent(Vector3 at, Vector3 direction, float reach, float seconds, float scale,
            bool first, bool puff)
        {
            var facing = Quaternion.LookRotation(direction);
            const float tail = .10f;
            var lift = Vector3.up * (.35f * scale);
            var crescent = Play2(Crescent, at + lift, facing * Quaternion.Euler(-66f, 0f, 0f),
                scale * .76f, seconds + tail, first,
                shape: go =>
                {
                    ForkArtLane2.For(go).HoldCrescent(seconds + tail);
                    KnightFxMotion.SlideObject(go, direction * reach, seconds);
                });
            ForkArtLane2.StartBurst(crescent);
            if (puff)
                Play2(WinterTrail, at + lift * .3f - direction * .5f, facing, .55f, seconds + .32f, first, shipped: true,
                    shape: go =>
                    {
                        ForkArtLane2.For(go).EmissionDuration(seconds);
                        KnightFxMotion.SlideObject(go, direction * reach, seconds);
                    });
        }

        internal static void ColdSnap(Vector3 at, Vector3 direction, bool first) =>
            ForkArtLane2.StartBurst(Play2(Snap, at + Vector3.up * 1.02f, Quaternion.LookRotation(direction),
                .94f, .38f, first, shipped: true));


        internal static void AvalancheSpray(Vector3 at, Vector3 direction, bool first, bool chain = false)
        {
            var battle = Battle.I;
            var facing = Quaternion.LookRotation(direction);
            int steps = chain ? 5 : 1;
            for (int i = 0; i < steps; i++)
            {
                var ground = ForkCombatLane2.Ground(at + direction * (1.13f * i));
                float scale = 1.03f + i * .085f;
                bool rock = chain && i % 2 == 1;
                void Burst()
                {
                    if (!battle || Battle.I != battle || battle.over) return;
                    var size = Vector3.one * scale;
                    Play3("shatterblow.b.spray", ground + Vector3.up * .31f, facing, size, .75f, first);
                    if (rock)
                        Play3("shatterblow.b.rock", ground + Vector3.up * .22f, facing, size * .72f, .72f, first);
                    Play3("shatterblow.b.powder", ground + Vector3.up * .12f, facing, size * .83f, .52f, first);
                }
                if (i == 0) Burst();
                else Battle.After(i * .088f, Burst);
            }
        }

        internal static void DeepFreezePillar(Vector3 at, Vector3 origin, Vector3 aim, bool first)
        {
            const float seconds = .54f, offset = .52f;
            Vector3 outward = KnightFx.Flat(at - origin);
            outward = outward.sqrMagnitude > .01f ? outward.normalized : aim;
            Play2(Pillar, ForkCombatLane2.Ground(at + outward * offset), Quaternion.LookRotation(outward), 1f, seconds,
                shape: go => ForkArtLane2.For(go).RaisePillar(seconds, first));
        }


        internal static void FrostRoadArt(Vector3 origin, Vector3[] directions, float length, float trailSeconds, bool first)
        {
            const float travel = .24f;
            var battle = Battle.I;
            int tiles = Mathf.Max(1, Mathf.RoundToInt(length / 1.6f));
            float pitch = length / tiles;
            float holdUntil = travel + Mathf.Max(1f, trailSeconds);
            foreach (var direction in directions)
            {
                var facing = Quaternion.LookRotation(direction);
                var right = Vector3.Cross(Vector3.up, direction);
                for (int i = 0; i < tiles; i++)
                {
                    float start = i * pitch;
                    float delay = i * travel / tiles;
                    float hold = holdUntil - delay;
                    float edge = i % 2 == 0 ? -.53f : .53f;
                    var at = Ground4(origin + direction * (start + .5f * pitch));
                    void LayTile()
                    {
                        if (!battle || Battle.I != battle || battle.over) return;
                        FxPool.PlayOwnedKnight(FrostRoad, at, facing, Vector3.one, hold + FrostRoadTile.Fade,
                            go => go.GetComponent<FrostRoadTile>()?.Place(origin, direction, right, start, pitch, length, hold));
                        var glint = Ground4(at + right * edge) + Vector3.up * .10f;
                        Play3("rimestomp.b.trail", glint, facing, Vector3.one * .72f, .38f, first);
                    }
                    if (i == 0) LayTile();
                    else Battle.After(delay, LayTile);
                }
                var end = Ground4(origin + direction * length);
                Battle.After(travel, () =>
                {
                    if (battle && Battle.I == battle && !battle.over)
                        FxPool.PlayOwnedKnight("rimestomp.spray", end, facing, Vector3.one, .65f, ShapeRoadSpray, "road-tip");
                });
            }
        }

        static void ShapeRoadSpray(GameObject go)
        {
            foreach (var layer in go.GetComponentsInChildren<ParticleSystem>(true))
                if (layer.gameObject != go) FxPool.KeepKnightLayers(layer, false);

            var spray = PathLayer(go);
            if (!spray) return;
            ForkArtLane2.PrepareManualParticles(spray, .38f);
            AirParticles3(spray, 16, .56f, .15f, 3.8f, world: true);
            Cone3(spray, 40f, .23f, new Vector3(-55f, 0f, 0f));
            spray.GetComponent<ParticleSystemRenderer>().lengthScale = 1.55f;
            var main = spray.main;
            main.startColor = new Color(.69f, .86f, 1f);
            main.gravityModifier = .67f;
            SoftFade3(spray, .83f, .63f, hold: .43f);
        }
    }

    // Each pooled tile samples the floor. Adjacent tiles share their edge profile and UVs.
    internal sealed class FrostRoadTile : MonoBehaviour
    {
        internal const float Fade = .25f;
        const int Rows = 5, Columns = 5;
        readonly Vector3[] vertices = new Vector3[Rows * Columns];
        readonly Vector2[] uv = new Vector2[Rows * Columns];
        readonly Color[] colours = new Color[Rows * Columns];
        readonly MaterialPropertyBlock ink = new();
        Mesh mesh;
        MeshRenderer surface;
        float fadeAt, opacity;

        internal void Use(ParticleSystem layer)
        {
            var source = layer.GetComponent<ParticleSystemRenderer>();
            var material = source.sharedMaterial;
            FxPool.KeepKnightLayers(layer, false);
            var sheet = new GameObject("Frost road ground tile");
            sheet.layer = gameObject.layer;
            sheet.transform.SetParent(transform, false);
            mesh = new Mesh { name = "Frost road ground tile", vertices = vertices };
            mesh.MarkDynamic();
            var faces = new int[(Rows - 1) * (Columns - 1) * 6];
            int next = 0;
            for (int row = 0; row < Rows - 1; row++)
                for (int col = 0; col < Columns - 1; col++)
                {
                    int i = row * Columns + col;
                    faces[next++] = i;
                    faces[next++] = i + Columns;
                    faces[next++] = i + 1;
                    faces[next++] = i + 1;
                    faces[next++] = i + Columns;
                    faces[next++] = i + Columns + 1;
                }
            mesh.triangles = faces;
            sheet.AddComponent<MeshFilter>().sharedMesh = mesh;
            surface = sheet.AddComponent<MeshRenderer>();
            surface.sharedMaterial = material;
            surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            surface.receiveShadows = false;
            opacity = material.GetFloat("_Alpha");
        }

        internal void Place(Vector3 origin, Vector3 direction, Vector3 right, float start, float pitch, float length, float hold)
        {
            for (int row = 0; row < Rows; row++)
            {
                float distance = start + pitch * row / (Rows - 1);
                float end = Mathf.Clamp01((length - distance) / .37f);
                float entry = Mathf.SmoothStep(0f, 1f, distance / .67f);
                float centre = .065f * Mathf.Sin(distance * 5.3f);
                float width = (.59f + .07f * Mathf.Sin(distance * 8.7f)) * Mathf.Lerp(.44f, 1f, entry * end);
                for (int col = 0; col < Columns; col++)
                {
                    float across = 2f * col / (Columns - 1) - 1f;
                    int i = row * Columns + col;
                    var point = origin + direction * distance + right * (centre + across * width);
                    point.y = Horde.GroundY(point, origin.y) + .032f;
                    vertices[i] = transform.InverseTransformPoint(point);
                    uv[i] = new Vector2((across + 1f) * .5f + .08f * Mathf.Sin(distance * 2.4f), distance * .66f);
                    float edge = col == 0 || col == Columns - 1 ? 0f : 1f;
                    colours[i] = new Color(1f, 1f, 1f, edge * entry * end);
                }
            }
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.colors = colours;
            mesh.RecalculateBounds();
            fadeAt = Time.time + hold;
            SetOpacity(1f);
        }

        void SetOpacity(float amount)
        {
            ink.SetFloat("_Alpha", opacity * amount);
            surface.SetPropertyBlock(ink);
        }

        void LateUpdate()
        {
            if (Time.time >= fadeAt) SetOpacity(1f - Mathf.Clamp01((Time.time - fadeAt) / Fade));
        }

        void OnDestroy() => Destroy(mesh);
    }

    internal sealed class ForkArtLane2 : MonoBehaviour
    {
        readonly List<Action> restore = new();
        internal int Version { get; private set; }

        internal const string SunderingShardPrefab = "FX_ShardVine_Explosion_01";
        const string SunderingSmallShards = "FX_ShardVine_Smaller_01";
        internal const float SunderingLead = .35f, SunderingTail = .31f;
        const float WaveStep = 1.2f;
        ParticleSystem waveShards, waveSmallShards;
        Bounds shardMesh, smallShardMesh;
        Vector3 waveOrigin, waveAim;
        float waveStart, waveSeconds, waveReach;
        int waveSection, waveSections;
        bool waveFirstCast, movingWave;
        Vector3 pullStart, pullEnd;
        float pullAt, pullLife, pullAngle;

#if GM_SANDBOX
        internal bool SunderingRolling => waveSeconds > 0f;
        internal int SunderingSectionCount => waveSections + 1;
#endif

        internal static ForkArtLane2 For(GameObject go) =>
            go.GetComponent<ForkArtLane2>() ?? go.AddComponent<ForkArtLane2>();

        internal static void StartBurst(GameObject go)
        {
            if (!go) return;
            foreach (var p in go.GetComponentsInChildren<ParticleSystem>())
            {
                if (!p.emission.enabled) continue;
                // Advance the time-zero burst before the contact frame is drawn.
                p.Simulate(1f / 120f, false, false, false);
                p.Play(false);
            }
        }

        internal static void FadeParticles(ParticleSystem p, float hold)
        {
            var color = p.colorOverLifetime;
            color.enabled = true;
            color.color = new Gradient
            {
                colorKeys = new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, hold), new GradientAlphaKey(0f, 1f) }
            };
        }

        internal static void PrepareManualParticles(ParticleSystem p, float hold)
        {
            var main = p.main;
            main.startDelay = 0f;
            main.startSpeed = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startRotation3D = false;
            main.startRotation = 0f;
            main.gravityModifier = 0f;
            main.startSize3D = false;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var emission = p.emission;
            emission.enabled = true;
            emission.rateOverTime = emission.rateOverDistance = 0f;
            emission.SetBursts(Array.Empty<ParticleSystem.Burst>());
            var shape = p.shape;
            shape.enabled = false;
            var velocity = p.velocityOverLifetime;
            velocity.enabled = false;
            var limit = p.limitVelocityOverLifetime;
            limit.enabled = false;
            var force = p.forceOverLifetime;
            force.enabled = false;
            var noise = p.noise;
            noise.enabled = false;
            var rotation = p.rotationOverLifetime;
            rotation.enabled = false;
            var size = p.sizeOverLifetime;
            size.enabled = false;
            var collision = p.collision;
            collision.enabled = false;
            var sub = p.subEmitters;
            sub.enabled = false;
            var trails = p.trails;
            trails.enabled = false;
            FadeParticles(p, hold);
        }

        internal void PrepareSundering()
        {
            foreach (var p in GetComponentsInChildren<ParticleSystem>(true))
            {
                if (p.gameObject == gameObject)
                {
                    waveShards = p;
                    shardMesh = PrepareSunderingShards(p);
                }
                else if (p.name == SunderingSmallShards)
                {
                    waveSmallShards = p;
                    smallShardMesh = PrepareSunderingShards(p);
                }
                else
                {
                    var emission = p.emission;
                    emission.enabled = false;
                    var subEmitters = p.subEmitters;
                    subEmitters.enabled = false;
                    p.GetComponent<ParticleSystemRenderer>().enabled = false;
                }
            }
        }

        static Bounds PrepareSunderingShards(ParticleSystem p)
        {
            PrepareManualParticles(p, 1f);
            var main = p.main;
            main.startRotation3D = true;
            main.startSize3D = true;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var color = p.colorOverLifetime;
            color.enabled = false;
            var size = p.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = false;
            var settle = AnimationCurve.EaseInOut(.62f, 1f, 1f, 0f);
            settle.AddKey(0f, 1f);
            size.size = new ParticleSystem.MinMaxCurve(1f, settle);

            var renderer = p.GetComponent<ParticleSystemRenderer>();
            renderer.alignment = ParticleSystemRenderSpace.World;
            var mesh = renderer.mesh;
            // Use one authored mesh per row so the scaled bounds can seat each shard on the floor.
            renderer.SetMeshes(new[] { mesh });
            var material = renderer.sharedMaterial;
            var stone = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(stone);
            stone.SetColor("_BaseColor", new Color(1.06f, 1f, .88f));
            // Generic_Basic uses this texture in its existing emission branch. Keep the
            // texture's detail readable in Cold Harrow's shadow without adding a light.
            stone.SetTexture("_Emission_Map", material.GetTexture("_Albedo_Map"));
            stone.SetColor("_Emission_Color", new Color(1.9f, 1.55f, .96f));
            stone.SetFloat("_Enable_Emission", 1f);
            renderer.SetPropertyBlock(stone);
            return mesh.bounds;
        }

        internal void RollSundering(Vector3 at, Vector3 aim, float reach, float seconds, bool first, bool moving = false)
        {
            waveOrigin = at;
            waveAim = aim;
            waveStart = Time.time;
            waveReach = reach;
            waveSeconds = seconds;
            waveSection = 1;
            waveSections = Mathf.CeilToInt(reach / WaveStep);
            waveFirstCast = first;
            movingWave = moving;
            if (moving) KnightFxFork.SunderingDust(ForkCombatLane2.Ground(at + aim * SunderingLead), transform.rotation, first);
        }

        void AdvanceSundering(float age)
        {
            float distance = Mathf.Clamp01(age / waveSeconds) * waveReach;
            if (movingWave)
                transform.position = ForkCombatLane2.Ground(waveOrigin + waveAim * Mathf.Min(SunderingLead + distance, waveReach))
                    + Vector3.up * 1.05f;
            int version = Version;
            while (waveSection <= waveSections)
            {
                float sectionDistance = Mathf.Min(waveSection * WaveStep, waveReach);
                if (sectionDistance > distance) return;
                float travel = Mathf.Min(SunderingLead + sectionDistance, waveReach);
                var centre = ForkCombatLane2.Ground(waveOrigin + waveAim * travel);
                if (movingWave) KnightFxFork.SunderingDust(centre, transform.rotation, waveFirstCast);
                else KnightFxFork.SpawnSunderingSection(centre, transform.rotation, SunderingTail, waveFirstCast);
                if (Version != version) return;
                waveSection++;
            }
            waveSeconds = 0f;
        }

        internal void EmitSundering(bool first)
        {
            if (!waveShards)
            {
                // The other audition candidates use their prepared time-zero bursts.
                StartBurst(gameObject);
                return;
            }
            EmitShardRow(waveShards, shardMesh, 7, 1.56f, 2.42f, .10f, first);
            EmitShardRow(waveSmallShards, smallShardMesh, 6, .66f, 1.12f, -.26f, first);
        }

        void EmitShardRow(ParticleSystem particles, Bounds mesh, int count, float low, float high, float depth, bool first)
        {
            Vector3 centre = transform.position;
            Vector3 forward = transform.forward;
            Vector3 right = transform.right;
            for (int i = 0; i < count; i++)
            {
                float across = Mathf.Lerp(-1f, 1f, i / (float)(count - 1));
                float roughness = Mathf.Sin(centre.x * 2.4f + centre.z * 1.9f + i * 4.1f);
                float height = Mathf.Lerp(low, high, (1f - across * across) * (.8f + .2f * roughness));
                float vertical = height / mesh.size.y * (first ? 1.06f : 1f);
                float width = vertical * .42f;
                Vector3 ground = ForkCombatLane2.Ground(centre + right * (across * 1.48f + roughness * .07f) +
                    forward * (depth - across * across * .22f + roughness * .09f));
                particles.Emit(new ParticleSystem.EmitParams
                {
                    position = ground + Vector3.up * (-mesh.min.y * vertical),
                    velocity = forward * .40f + Vector3.up * .19f,
                    startSize3D = new Vector3(width, vertical, width),
                    startLifetime = SunderingTail - .04f * Mathf.Abs(across),
                    startColor = Color.white,
                    rotation3D = new Vector3(0f, transform.eulerAngles.y + 48f * roughness, 0f)
                }, 1);
            }
            particles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        void OnDisable()
        {
            Version++;
            waveSeconds = 0f;
            pullLife = 0f;
            riseSeconds = 0f;
            for (int i = restore.Count - 1; i >= 0; i--) restore[i]();
            restore.Clear();
        }

        internal void HoldParticles(float life, params string[] layers)
        {
            foreach (var p in GetComponentsInChildren<ParticleSystem>(true))
            {
                var emission = p.emission;
                if (!emission.enabled) continue;
                if (layers.Length > 0 && !layers.Contains(p.name))
                {
                    emission.enabled = false;
                    restore.Add(() => { var module = p.emission; module.enabled = true; });
                    continue;
                }
                var main = p.main;
                var oldLife = main.startLifetime;
                var oldSpeed = main.startSpeed;
                var oldSpace = main.simulationSpace;
                var oldDelay = main.startDelay;
                restore.Add(() =>
                {
                    var module = p.main;
                    module.startLifetime = oldLife;
                    module.startSpeed = oldSpeed;
                    module.simulationSpace = oldSpace;
                    module.startDelay = oldDelay;
                });
                main.startLifetime = life;
                main.startDelay = 0f;
                main.startSpeed = 0f;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
            }
        }

        internal void HoldCrescent(float seconds)
        {
            HoldParticles(seconds, "Sword Slash 2", "Slash2");
            foreach (var p in GetComponentsInChildren<ParticleSystem>(true))
            {
                if (!p.emission.enabled) continue;
                var spin = p.rotationOverLifetime;
                bool spinning = spin.enabled;
                var color = p.colorOverLifetime;
                bool tinted = color.enabled;
                var oldColor = color.color;
                var main = p.main;
                var oldStartColor = main.startColor;
                restore.Add(() =>
                {
                    var rotation = p.rotationOverLifetime;
                    rotation.enabled = spinning;
                    var gradient = p.colorOverLifetime;
                    gradient.enabled = tinted;
                    gradient.color = oldColor;
                    var initial = p.main;
                    initial.startColor = oldStartColor;
                });
                spin.enabled = false;
                main.startColor = new Color(.71f, .94f, 1f);
                FadeParticles(p, .68f);
            }
        }

        internal void EmissionDuration(float seconds)
        {
            foreach (var p in GetComponentsInChildren<ParticleSystem>(true))
            {
                p.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = p.main;
                main.duration = seconds;
            }
        }

        internal void Boost(bool shipped, float gain)
        {
            if (shipped)
            {
                foreach (var p in GetComponentsInChildren<ParticleSystem>(true))
                {
                    var emission = p.emission;
                    if (!emission.enabled) continue;
                    var authored = new ParticleSystem.Burst[emission.burstCount];
                    emission.GetBursts(authored);
                    var adjusted = (ParticleSystem.Burst[])authored.Clone();
                    for (int i = 0; i < adjusted.Length; i++)
                    {
                        var count = adjusted[i].count;
                        switch (count.mode)
                        {
                            case ParticleSystemCurveMode.Constant:
                                count.constant = Mathf.Ceil(count.constant * gain);
                                break;
                            case ParticleSystemCurveMode.TwoConstants:
                                count.constantMin = Mathf.Ceil(count.constantMin * gain);
                                count.constantMax = Mathf.Ceil(count.constantMax * gain);
                                break;
                            default:
                                count.curveMultiplier *= gain;
                                break;
                        }
                        adjusted[i].count = count;
                    }
                    float rate = emission.rateOverTimeMultiplier;
                    restore.Add(() =>
                    {
                        var module = p.emission;
                        module.SetBursts(authored);
                        module.rateOverTimeMultiplier = rate;
                    });
                    emission.SetBursts(adjusted);
                    emission.rateOverTimeMultiplier = rate * gain;
                }
                return;
            }
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var mat = r.sharedMaterial;
                if (!r.enabled || !mat) continue;
                var original = new MaterialPropertyBlock();
                var adjusted = new MaterialPropertyBlock();
                r.GetPropertyBlock(original);
                r.GetPropertyBlock(adjusted);
                foreach (var name in new[] { "_Emission", "_GlowIntensity", "_Intensity" })
                {
                    int id = Shader.PropertyToID(name);
                    if (mat.HasProperty(id)) adjusted.SetFloat(id, (original.HasFloat(id) ? original.GetFloat(id) : mat.GetFloat(id)) * gain);
                }
                foreach (var name in new[] { "_Color", "_TintColor", "_Maincolor" })
                {
                    int id = Shader.PropertyToID(name);
                    if (!mat.HasProperty(id)) continue;
                    var color = original.HasColor(id) ? original.GetColor(id) : mat.GetColor(id);
                    var bright = color * gain;
                    bright.a = color.a;
                    adjusted.SetColor(id, bright);
                }
                restore.Add(() => { if (r) r.SetPropertyBlock(original); });
                r.SetPropertyBlock(adjusted);
            }
        }

        const float PillarRiseTime = .16f;
        Renderer pillarCore, pillarDetail;
        Vector3 pillarSize, fullScale;
        float riseAt, riseSeconds, pillarAlpha;
        MaterialPropertyBlock pillarBlock, detailBlock;

        internal void SeatPillar()
        {
            var meshes = GetComponentsInChildren<MeshFilter>(true);
            var core = meshes.First(mesh => mesh.name == "Core");
            var detail = meshes.First(mesh => mesh.name == "Detail");
            pillarCore = core.GetComponent<Renderer>();
            pillarDetail = detail.GetComponent<Renderer>();
            pillarBlock = new MaterialPropertyBlock();
            detailBlock = new MaterialPropertyBlock();
            pillarBlock.SetFloat("_ColorRampBlend", .48f);
            detailBlock.SetFloat("_Shape2AlphaWeight", .7f);
            detailBlock.SetColor("_Shape2Color", new Color(.48f, .82f, 1f));

            var source = core.sharedMesh.bounds;
            var toRoot = transform.worldToLocalMatrix * core.transform.localToWorldMatrix;
            var bounds = new Bounds(toRoot.MultiplyPoint3x4(source.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
                bounds.Encapsulate(toRoot.MultiplyPoint3x4(source.center + Vector3.Scale(source.extents,
                    new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f))));
            Vector3 foot = transform.TransformVector(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));
            core.transform.position -= foot;
            detail.transform.position -= foot;
            pillarSize = bounds.size;
        }

        internal void RaisePillar(float seconds, bool first)
        {
            const float width = .82f, height = 2.40f;
            float narrow = width / Mathf.Max(.01f, pillarSize.x, pillarSize.z);
            float gain = first ? 1.12f : 1f;
            fullScale = new Vector3(narrow, height / Mathf.Max(.01f, pillarSize.y) * gain, narrow);
            riseAt = Time.time;
            riseSeconds = seconds;
            pillarAlpha = first ? 1f : .89f;
            pillarBlock.SetColor("_Color", new Color(.43f, .78f, .98f) * gain);
            detailBlock.SetColor("_Color", new Color(.32f, .70f, .91f) * gain);
            UpdatePillar(0f);
        }

        internal void PullHarvest(Vector3 from, Vector3 to, float life, float angle)
        {
            pullStart = from;
            pullEnd = to;
            pullAt = Time.time;
            pullLife = life;
            pullAngle = angle;
        }

        void LateUpdate()
        {
            if (pullLife > 0f)
            {
                float progress = Mathf.Clamp01((Time.time - pullAt) / pullLife);
                Vector3 side = Vector3.Cross(Vector3.up, (pullEnd - pullStart).normalized);
                Vector3 point = Vector3.Lerp(pullStart, pullEnd, progress) + side * (.62f * Mathf.Sin(progress * Mathf.PI));
                transform.SetPositionAndRotation(point, Quaternion.Euler(9f, pullAngle + 75f + 92f * progress, 5f));
            }
            if (waveSeconds > 0f) AdvanceSundering(Time.time - waveStart);
            if (riseSeconds > 0f) UpdatePillar(Time.time - riseAt);
        }

        void UpdatePillar(float age)
        {
            float rise = Mathf.SmoothStep(.22f, 1f, age / PillarRiseTime);
            float opacity = pillarAlpha * (1f - Mathf.SmoothStep(0f, 1f, (age / riseSeconds - .58f) / .42f));
            transform.localScale = new Vector3(fullScale.x, fullScale.y * rise, fullScale.z);
            pillarBlock.SetFloat("_Alpha", opacity);
            detailBlock.SetFloat("_Alpha", opacity * .67f);
            pillarCore.SetPropertyBlock(pillarBlock);
            pillarDetail.SetPropertyBlock(detailBlock);
        }
    }
}
