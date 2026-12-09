using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.Core
{
    internal static partial class KnightFxFork
    {
        internal static bool Owns(string role) => role != null &&
            (role is "bonebreaker.primary" or "rendingflurry.primary" or CleaveBase ||
             role is "doomingblow.star" or "doomingblow.strand" or "doomingblow.spread" ||
             role is "warcry.mouth" or "warcry.air" or "warcry.base.arc" or "warcry.foe" or "gravequake.foe" or "headsmansleap.foe" or
                 "markingthrust.foe" ||
             role.Contains(".a.", StringComparison.Ordinal) || role.Contains(".b.", StringComparison.Ordinal));

        internal static void Shape(string role, GameObject go)
        {
            if (ShapePathLook(role, go) || Shape2(role, go) || Shape3(role, go)) return;
            Shape4(role, go);
        }

        // Reset the authored flight on layers whose transforms are driven by the cast.
        static void SetPathParticle(ParticleSystem particle, float life, Vector3 size, float hold = .65f)
        {
            if (!particle) return;
            particle.transform.localPosition = Vector3.zero;
            particle.transform.localRotation = Quaternion.identity;
            ForkArtLane2.PrepareManualParticles(particle, hold);
            Burst3(particle, 1, life, 1f, 0f);
            var main = particle.main;
            main.startLifetime = life;
            SetParticleSize3(particle, size);
            var renderer = particle.GetComponent<ParticleSystemRenderer>();
            if (renderer.renderMode == ParticleSystemRenderMode.Mesh) renderer.alignment = ParticleSystemRenderSpace.Local;
        }

        static readonly HashSet<(string prefab, string layer)> MissingPathLayers = new();

        // Variant roots take the prefab asset name in the pool. Only children have stable authored names.
        static ParticleSystem PathLayer(GameObject go, string name = null)
        {
            if (!go) return null;
            if (name == null)
            {
                if (go.TryGetComponent<ParticleSystem>(out var root) && IsRendered(root)) return root;
            }
            else
            {
                foreach (var particle in go.GetComponentsInChildren<ParticleSystem>(true))
                    if (particle.gameObject != go && particle.name == name && IsRendered(particle)) return particle;
            }

            string layer = name ?? "<root>";
            if (MissingPathLayers.Add((go.name, layer)))
                Debug.LogWarning($"[Knight FX] Missing enabled particle layer {go.name}/{layer}.", go);
            return null;

            static bool IsRendered(ParticleSystem p) =>
                p.TryGetComponent<ParticleSystemRenderer>(out var renderer) && renderer.enabled;
        }

        static void ShapePathDust(ParticleSystem dust, short count, float life, float size, float speed)
        {
            if (!dust) return;
            AirParticles3(dust, count, life, size, speed, world: true);
            Cone3(dust, 62f, .22f, new Vector3(-90f, 0f, 0f));
            var main = dust.main;
            main.startRotation = new ParticleSystem.MinMaxCurve(-3.14f, 3.14f);
            SoftFade3(dust, .57f, .45f, hold: .25f);
        }

        static void ShapePathShards(GameObject go, bool avalanche)
        {
            foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var renderer = p.GetComponent<ParticleSystemRenderer>();
                if (!renderer || !renderer.enabled) continue;
                float meshHeight = Mathf.Max(.05f, renderer.mesh.bounds.size.y);
                bool mainShard = p.name.EndsWith("Explosion_01", StringComparison.Ordinal);
                float height = mainShard ? (avalanche ? 1.15f : .63f) : (avalanche ? .64f : .38f);
                ForkArtLane2.PrepareManualParticles(p, .68f);
                AirParticles3(p, mainShard ? (short)4 : (short)7, .69f, height / meshHeight, mainShard ? 2.4f : 4.7f, world: true);
                Cone3(p, mainShard ? 40f : 58f, .30f, new Vector3(-67f, 0f, 0f));
                var main = p.main;
                main.gravityModifier = .83f;
                main.startRotation3D = true;
                main.startRotationX = new ParticleSystem.MinMaxCurve(-.5f, .58f);
                main.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                main.startRotationZ = new ParticleSystem.MinMaxCurve(-1f, 1f);
                var spin = p.rotationOverLifetime;
                spin.enabled = true;
                spin.separateAxes = true;
                spin.x = 2.2f;
                spin.y = 3.1f;
                spin.z = 2.6f;
                // Mesh shaders are opaque, so shrink the fragments on their last beat.
                var size = p.sizeOverLifetime;
                size.enabled = true;
                size.separateAxes = false;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(.62f, 1f, 1f, 0f));
            }
        }

        static bool ShapePathLook(string key, GameObject go)
        {
            switch (key)
            {
                case "cleave.b.wave":
                    SetPathParticle(PathLayer(go), .71f, new Vector3(1.63f, 2.2f, .73f));
                    SetPathParticle(PathLayer(go, "SlashPath"), .71f, new Vector3(1.56f, 2.05f, .85f));
                    var waveSparks = PathLayer(go, "SlashSparks");
                    if (!waveSparks) break;
                    AirParticles3(waveSparks, 12, .43f, .11f, 2.5f, world: true);
                    Cone3(waveSparks, 38f, .4f, new Vector3(-30f, 0f, 0f));
                    break;
                case "cleave.b.wake":
                case "warcry.foe":
                case "gravequake.foe":
                case "warcry.b.dust":
                    ShapePathDust(PathLayer(go, key == "gravequake.foe" ? "FX_Impact_Dust_01" : "dust"), key == "warcry.b.dust" ? (short)10 : (short)5, .52f, .72f, 1.8f);
                    break;
                case "headsmansleap.b.dust":
                    var dust = PathLayer(go, "dust");
                    if (dust) ForkArtLane2.PrepareManualParticles(dust, .24f);
                    break;
                case "harvest.a.drag":
                    SetPathSlash(PathLayer(go), .56f, new Vector3(2.85f, .28f, 1.55f), .78f);
                    break;
                case "harvest.a.drops":
                    var drops = PathLayer(go, "drops");
                    if (drops) ForkArtLane2.PrepareManualParticles(drops, .77f);
                    break;
                case "harvest.b.blade":
                    SetPathParticle(PathLayer(go), .60f, new Vector3(.9f, .48f, .86f), .86f);
                    break;
                case "harvest.b.trail":
                    SetPathParticle(PathLayer(go, "streak"), .17f, new Vector3(.19f, .21f, .89f), .20f);
                    break;
                case "cleave.b.contact":
                case "harvest.b.spark":
                    var spark = PathLayer(go, "SparksCore");
                    if (!spark) break;
                    AirParticles3(spark, 9, .25f, .14f, 2.6f, world: true);
                    Cone3(spark, 47f, .10f, new Vector3(-33f, 0f, 0f));
                    break;
                case "rimesweep.ground":
                    SetPathParticle(PathLayer(go, "Slash"), 1f, new Vector3(1.15f, .16f, 1.12f), .59f);
                    break;
                case "rimesweep.a.crystals":
                    ShapePathShards(go, avalanche: false);
                    break;
                case "shatterblow.b.spray":
                case "shatterblow.b.rock":
                    ShapePathShards(go, avalanche: true);
                    break;
                case "shatterblow.b.powder":
                    ShapePathDust(PathLayer(go), 8, .49f, .9f, 2.8f);
                    break;
                case "rimestomp.b.road":
                    var road = PathLayer(go, "mark");
                    if (road) go.AddComponent<FrostRoadTile>().Use(road);
                    break;
                case "rimestomp.b.trail":
                    SetPathParticle(PathLayer(go, "fin_flash"), .38f, Vector3.one * .52f, .42f);
                    break;
                case "markingthrust.foe":
                    SetPathParticle(PathLayer(go, "streak"), .20f, new Vector3(.38f, .32f, .78f), .38f);
                    SetPathParticle(PathLayer(go, "tip"), .16f, Vector3.one * .48f, .28f);
                    break;
                case "markingthrust.b.soot":
                    ShapeBlackLane3(go);
                    break;
                case "doomingblow.spread":
                    SetPathParticle(PathLayer(go, "streak"), .31f, new Vector3(.38f, .38f, 1f), .54f);
                    break;
                case "headsmansleap.a.cut":
                    ShapeFinalStroke3(PathLayer(go));
                    break;
                case "doomingblow.strand":
                case "doomingblow.a.mark":
                case "doomingblow.b.mark":
                    ShapeDoomGlyphs(go, key);
                    break;
                case "doomingblow.b.cut":
                    KeepParticles3(go, go.name);
                    SetPathSlash(PathLayer(go), .39f, new Vector3(1.8f, .35f, 4.25f), .60f);
                    break;
                case "warcry.mouth":
                    var mouth = PathLayer(go);
                    if (!mouth) break;
                    AirParticles3(mouth, 11, .26f, .20f, 6.1f, world: true);
                    Cone3(mouth, 14f, .08f, Vector3.zero);
                    break;
                case "warcry.air":
                    foreach (var air in go.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        if (!air.GetComponent<ParticleSystemRenderer>().enabled) continue;
                        SetPathParticle(air, .37f, new Vector3(.84f, .59f, 1.17f), .44f);
                    }
                    break;
                case "warcry.base.arc":
                    ShapeCryArc4(PathLayer(go, "streak"));
                    break;
                case "warcry.a.flame":
                    SetPathParticle(PathLayer(go, "FireMuzzleCone"), .54f, new Vector3(.84f, .84f, 1.67f), .55f);
                    var embers = PathLayer(go, "FireSparks");
                    if (!embers) break;
                    AirParticles3(embers, 13, .57f, .16f, 3.2f);
                    Cone3(embers, 31f, .19f, Vector3.zero);
                    break;
                case "doomingblow.b.end":
                    KeepParticles3(go, "ImpactMark", "ImpactBigSparks");
                    goto case "doomingblow.star";
                case "headsmansleap.foe":
                case "doomingblow.star":
                    foreach (var p in go.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        if (!p.GetComponent<ParticleSystemRenderer>().enabled) continue;
                        if (p.name is "ImpactMark" or "ImpactFlare")
                            SetPathParticle(p, .37f, p.name == "ImpactFlare" ? Vector3.one * 1.08f : Vector3.one * .78f, .40f);
                        else
                        {
                            AirParticles3(p, 14, .58f, .16f, 5.2f, world: true);
                            Cone3(p, 61f, .18f, new Vector3(-58f, 0f, 0f));
                        }
                    }
                    break;
                case "warcry.b.mouth":
                    SetPathParticle(PathLayer(go), .31f, new Vector3(1.25f, .57f, .64f));
                    break;
                case "warcry.b.streaks":
                    SetPathParticle(PathLayer(go, "SlashPath"), .56f, new Vector3(2.30f, .73f, .89f), .61f);
                    var roarSparks = PathLayer(go, "SlashSparks");
                    if (!roarSparks) break;
                    AirParticles3(roarSparks, 9, .42f, .12f, 5.3f, world: true);
                    Cone3(roarSparks, 27f, .26f, Vector3.zero);
                    break;
                default: return false;
            }
            return true;
        }

        static void SetPathLifetime(ParticleSystem particle, float life)
        {
            if (!particle) return;
            var main = particle.main;
            main.startLifetime = life;
        }

        static void SetPathMesh(ParticleSystem particle, Mesh mesh, float life, float hold)
        {
            var renderer = particle.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = mesh;
            renderer.enableGPUInstancing = false;
            renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
                { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV });
            SetPathParticle(particle, life, Vector3.one, hold);
            var sheet = particle.textureSheetAnimation;
            sheet.enabled = false;
            var color = particle.colorBySpeed;
            color.enabled = false;
        }

        static void SetPathSlash(ParticleSystem particle, float life, Vector3 dimensions, float hold)
        {
            if (!particle) return;
            var mesh = particle.GetComponent<ParticleSystemRenderer>().mesh;
            if (!mesh) return;
            var bounds = mesh.bounds.size;
            var size = new Vector3(dimensions.x / Mathf.Max(.01f, bounds.x),
                dimensions.y / Mathf.Max(.01f, bounds.y), dimensions.z / Mathf.Max(.01f, bounds.z));
            SetPathParticle(particle, life, size, hold);
        }

    }
}
