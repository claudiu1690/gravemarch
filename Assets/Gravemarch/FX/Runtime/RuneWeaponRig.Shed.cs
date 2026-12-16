using System.Collections.Generic;
using UnityEngine;

namespace Gravemarch.FX
{
    // VFX redesign (2026-12-09)
    public sealed partial class RuneWeaponRig
    {
        enum Shed { None, Ember, Ash, Flame, Skull, Mote, Vapour, Steam, Glint, Snow, HexMote, Glyph }

        struct Emitter
        {
            internal Shed kind;
            internal float rate, perMetre, carry, minSize, maxSize, minLife, maxLife, minLift, maxLift, noise;
            internal Color from, to;
            internal float opacity, start, end;
            internal int limit;
        }

        readonly Emitter[] emitters = new Emitter[3];
        readonly System.Random random = new();
        readonly List<ParticleSystemVertexStream> streams = new(4);
        bool violetEmber;
        static readonly GradientAlphaKey[] SoulAlpha =
        {
            new(0, 0), new(1f, .10f), new(.9f, .55f), new(0, 1)
        };
        static readonly GradientAlphaKey[] TailAlpha = { new(.30f, 0), new(0, 1) };
        static readonly AnimationCurve WispTaper = new(new Keyframe(0, 1), new Keyframe(1, 0));
        static readonly AnimationCurve SoulGrowth = AnimationCurve.Linear(0, .7f, 1, 1.15f);
        static readonly AnimationCurve SoulErosion = new(new Keyframe(0, 1), new Keyframe(.70f, .96f), new Keyframe(1, .30f));

        void ConfigureShed()
        {
            var domain = hilt ?? tip ?? Domain.Hex;
            bool mixed = hilt.HasValue && tip.HasValue && !doubling;
            if (!mixed)
            {
                switch (domain)
                {
                    case Domain.Blood: Set(Shed.Ember, Shed.None); break;
                    case Domain.Bone: Set(Shed.Skull, Shed.Mote); break;
                    case Domain.Frost: Set(Shed.Vapour, Shed.Glint, doubling ? Shed.Snow : Shed.None); break;
                    case Domain.Hex: Set(Shed.HexMote, Shed.Glyph); break;
                }
            }
            else if (Owns(Domain.Blood, Domain.Bone)) Set(Shed.Ember, Shed.Ash, Shed.Skull);
            else if (Owns(Domain.Blood, Domain.Frost)) Set(Shed.Ember, Shed.Steam, Shed.Glint);
            else if (Owns(Domain.Bone, Domain.Frost)) Set(Shed.Skull, Shed.Vapour, Shed.Glint);
            else if (Owns(Domain.Blood, Domain.Hex)) Set(Shed.Ember, Shed.Glyph);
            else if (Owns(Domain.Bone, Domain.Hex)) Set(Shed.Skull, Shed.Glyph);
            else Set(Shed.Vapour, Shed.Glint, Shed.HexMote);

            void Set(Shed first, Shed second, Shed third = Shed.None)
            {
                Setup(0, first);
                Setup(1, second);
                Setup(2, third);
                if (Owns(Domain.Frost, Domain.Hex)) emitters[2].carry = .5f;
            }
        }

        void Setup(int index, Shed kind)
        {
            var ps = particles[index];
            ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (kind == Shed.None)
            {
                emitters[index] = default;
                return;
            }

            Art art;
            Emitter e;
            bool pyre = Owns(Domain.Blood, Domain.Bone);
            bool blackIce = Owns(Domain.Frost, Domain.Hex);
            switch (kind)
            {
                case Shed.Ember:
                    art = Art.Ember;
                    e = Profile(doubling ? 28 : pyre ? 7 : 14, doubling ? 50 : 30, .015f, .035f, .5f, .9f,
                        .6f, 1.2f, Ink(0xD42A12), Ink(0x6E0A06), .9f, .30f);
                    e.perMetre = doubling ? 12 : pyre ? 3 : 6;
                    if (Owns(Domain.Blood, Domain.Frost))
                    {
                        e.start = hilt == Domain.Blood ? 0f : .45f;
                        e.end = hilt == Domain.Blood ? .55f : 1f;
                    }
                    break;
                case Shed.Ash:
                    art = Art.Ash;
                    e = Profile(7, 18, .012f, .026f, .65f, .95f, .4f, .75f, Ink(0xE9E4D4), Ink(0xB1AF9F), .7f, .25f);
                    e.perMetre = 3;
                    break;
                case Shed.Flame:
                    art = Art.FlameCard;
                    e = Profile(26, 30, .22f, .34f, .35f, .55f, .8f, .8f, Color.white, Color.white, .45f);
                    break;
                case Shed.Skull:
                    art = Art.Skull;
                    bool chilled = Owns(Domain.Bone, Domain.Frost);
                    var pale = Ink(chilled ? 0xD6ECFA : 0xEEF0EA);
                    e = Profile(staff ? 1.2f : doubling ? 3f : pyre ? 2f : 1.6f, picture ? 6 : doubling ? 14 : 8,
                        staff ? .08f : .09f, staff ? .12f : .14f, 1.4f, 2f, pyre ? .7f : chilled ? .25f : .35f,
                        pyre ? 1f : chilled ? .25f : .55f, pyre ? Ink(0xFFB36B) : pale, pale, .85f, .15f);
                    if (staff) e.start = e.end = 1f;
                    break;
                case Shed.Mote:
                    art = Art.Mote;
                    e = Profile(6, 12, .010f, .020f, .8f, .8f, .20f, .20f,
                        Ink(0xF4F1E6), Ink(0xDDE3E0), .8f);
                    break;
                case Shed.Vapour:
                    art = Art.Vapour;
                    e = Profile(doubling ? 14f : 7f, 12, .10f, .18f, .90f, 1.3f, -.40f, -.25f,
                        Ink(0xCFE9FA), Ink(blackIce ? 0x6E4FB0 : 0xCFE9FA), .22f, .07f);
                    break;
                case Shed.Steam:
                    art = Art.Vapour;
                    e = Profile(10, 20, .12f, .22f, .80f, 1.2f, .50f, .50f, Ink(0xF2F6F8), Color.white, .30f, .10f);
                    e.start = .35f;
                    e.end = .65f;
                    break;
                case Shed.Glint:
                    art = Art.Glint;
                    e = Profile(doubling ? 10f : 5f, 15, .05f, .05f, .30f, .50f, 0, 0,
                        Color.white, Ink(0xE8F6FF), .9f);
                    break;
                case Shed.Snow:
                    art = Art.Snow;
                    e = Profile(3, 10, .03f, .03f, .8f, 1.2f, -.50f, -.50f, Color.white, Ink(0xCFE9FA), .8f);
                    break;
                case Shed.HexMote:
                    art = Art.Mote;
                    e = Profile(doubling ? 10f : 5f, 36, .015f, .030f, 1, 1, 0, 0,
                        Ink(0x9B6BE0), Ink(0x4A2A5E), .9f, .15f);
                    break;
                default:
                    art = Art.Glyph;
                    e = Profile(doubling ? 1f / .8f : 1f / 1.2f, 6, .06f, .06f, .5f, .5f, 0, 0,
                        Ink(0xB79AF0), Ink(0x8454CF), .85f);
                    break;
            }
            e.kind = kind;
            // Start the ambient cue as soon as its rune is seated.
            e.carry = kind is Shed.Skull or Shed.Glyph ? 1f : 0f;
            emitters[index] = e;

            var main = ps.main;
            main.maxParticles = e.limit;
            main.useUnscaledTime = preview;
            main.startLifetime = new ParticleSystem.MinMaxCurve(e.minLife, e.maxLife);
            main.startRotation = kind == Shed.Skull ? new ParticleSystem.MinMaxCurve(-.20944f, .20944f) :
                new ParticleSystem.MinMaxCurve(0f);
            var noise = ps.noise;
            noise.enabled = e.noise > 0;
            noise.strength = e.noise;
            noise.frequency = .5f;
            noise.octaveCount = 1;
            noise.quality = ParticleSystemNoiseQuality.Low;
            var growth = ps.sizeOverLifetime;
            growth.enabled = kind == Shed.Skull;
            growth.size = new ParticleSystem.MinMaxCurve(1f, SoulGrowth);
            var colour = ps.colorOverLifetime;
            colour.enabled = true;
            Color start = kind == Shed.Ember && hasHex ? Color.white : e.from;
            Color end = kind == Shed.Ember && hasHex ? Color.white * .4f : e.to;
            colour.color = Gradient(start, end, kind == Shed.Skull ? SoulAlpha : new[]
            {
                new GradientAlphaKey(kind is Shed.Glint or Shed.Glyph ? 0f : e.opacity, 0f),
                new GradientAlphaKey(e.opacity, .22f), new GradientAlphaKey(e.opacity * .55f, .65f),
                new GradientAlphaKey(0f, 1f)
            }, pyre && kind == Shed.Skull ? .40f : 1f);

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = MaterialFor(art);
            // No rune particle may grow into a screen wash near the camera. Souls keep their old cap
            // (their size never changes); everything else stays a small fleck.
            renderer.maxParticleSize = picture ? .045f : kind == Shed.Skull ? .25f : .06f;
            streams.Clear();
            streams.Add(ParticleSystemVertexStream.Position);
            streams.Add(ParticleSystemVertexStream.Color);
            streams.Add(ParticleSystemVertexStream.UV);
            var custom = ps.customData;
            custom.enabled = kind == Shed.Skull;
            if (kind == Shed.Skull)
            {
                custom.SetMode(ParticleSystemCustomData.Custom1, ParticleSystemCustomDataMode.Vector);
                custom.SetVectorComponentCount(ParticleSystemCustomData.Custom1, 2);
                custom.SetVector(ParticleSystemCustomData.Custom1, 1, new ParticleSystem.MinMaxCurve(1f, SoulErosion));
                streams.Add(ParticleSystemVertexStream.Custom1XY);
            }
            renderer.SetActiveVertexStreams(streams);
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = kind == Shed.Flame;
            sheet.numTilesX = sheet.numTilesY = 2;
            sheet.frameOverTime = 0f;
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, .99999f);
            var trail = ps.trails;
            trail.enabled = kind == Shed.Skull;
            if (kind == Shed.Skull)
            {
                // A short soft ghost wisp under each soul, not a long string.
                trail.lifetime = .09f;
                trail.minVertexDistance = .01f;
                trail.dieWithParticles = true;
                trail.widthOverTrail = new ParticleSystem.MinMaxCurve(.8f, WispTaper);
                trail.colorOverTrail = Gradient(Ink(0xD9E4E6), Ink(hasHex ? 0x8454CF : 0xD9E4E6), TailAlpha);
                renderer.trailMaterial = MaterialFor(hasHex ? Art.VioletTail : Art.SoulTail);
            }
            ps.Play(false);
        }

        static Emitter Profile(float rate, int limit, float minSize, float maxSize, float minLife, float maxLife,
            float minLift, float maxLift, Color from, Color to, float opacity, float noise = 0f) => new()
        {
            rate = rate, limit = limit, minSize = minSize, maxSize = maxSize, minLife = minLife, maxLife = maxLife,
            minLift = minLift, maxLift = maxLift, from = from, to = to, opacity = opacity, noise = noise, end = 1f
        };

        static Gradient Gradient(Color from, Color to, GradientAlphaKey[] alpha, float end = 1f)
        {
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(from, 0), new GradientColorKey(to, end) }, alpha);
            return gradient;
        }

        void DrawShed(Vector3 a, Vector3 b, float width, Vector3 facing, Vector3 up, float dt, float distance, float now,
            float draught, bool burst)
        {
            Vector3 direction = (b - a).normalized;
            Vector3 sideways = Vector3.Cross(up, facing).normalized;
            var orientation = Quaternion.FromToRotation(Vector3.right, direction);
            Vector3 surface = facing * (picture ? .035f : width * .15f);
            float length = Vector3.Distance(a, b);
            for (int i = 0; i < emitters.Length; i++)
            {
                ref var e = ref emitters[i];
                if (e.kind == Shed.None) continue;
                var ps = particles[i];
                var t = ps.transform;
                t.SetPositionAndRotation(Vector3.Lerp(a, b, (e.start + e.end) * .5f) + surface, orientation);
                var shape = ps.shape;
                shape.radius = length * (e.end - e.start) * .5f;
                float rate = e.kind == Shed.HexMote ? e.rate * Mathf.Lerp(1f, 3f, draught) : e.rate;
                e.carry += dt * rate + distance * e.perMetre;
                int count = Mathf.FloorToInt(e.carry);
                e.carry -= count;
                int n = count + (burst ? 20 : 0);
                if (e.kind == Shed.Glyph)
                {
                    for (int k = 0; k < n; k++)
                    {
                        if (hilt == Domain.Hex) EmitGlyph(.15f);
                        if (tip == Domain.Hex) EmitGlyph(.85f);
                    }
                    continue;
                }
                for (int k = 0; k < n; k++)
                {
                    float side = e.kind == Shed.Skull ? (staff ? Range(-.35f, .35f) : Range(-.10f, .10f)) : Range(-.04f, .04f);
                    var velocity = up * Range(e.minLift, e.maxLift) + sideways * side;
                    if (e.kind == Shed.HexMote) velocity += direction * .4f;
                    var emit = new ParticleSystem.EmitParams
                    {
                        applyShapeToPosition = e.start != e.end,
                        position = t.position,
                        velocity = velocity,
                        startSize = picture && e.kind == Shed.Skull ? .5f * width : Range(e.minSize, e.maxSize)
                    };
                    if (e.kind == Shed.Ember && hasHex)
                    {
                        violetEmber = !violetEmber;
                        emit.startColor = Ink(violetEmber ? 0x9B6BE0 : 0xE64014);
                    }
                    ps.Emit(emit, 1);
                }
                if (e.kind == Shed.Skull && doubling && now >= nextLargeSkull)
                {
                    nextLargeSkull = now + 4f;
                    ps.Emit(new ParticleSystem.EmitParams { position = b + surface + up * .07f, velocity = up * (picture ? .10f : .35f),
                        startSize = picture ? .5f * width : .24f, startLifetime = 2.4f, startColor = new Color(1f, 1f, 1f, .59f) }, 1);
                }

                void EmitGlyph(float at)
                {
                    ps.Emit(new ParticleSystem.EmitParams { position = Vector3.Lerp(a, b, at) + surface + up * .045f,
                        startSize = .06f }, 1);
                }
            }
        }

        float Random01 => (float)random.NextDouble();
        float Range(float min, float max) => Mathf.Lerp(min, max, Random01);
    }
}
