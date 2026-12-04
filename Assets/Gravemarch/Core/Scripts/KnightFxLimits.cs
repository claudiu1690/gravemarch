using System;
using UnityEngine;

namespace Gravemarch.Core
{
    internal static class KnightFxLimits
    {
        static readonly int SlashOpacity = Shader.PropertyToID("_Opacity");
        static readonly int SlashEmission = Shader.PropertyToID("_Emission");
        static MaterialPropertyBlock slashBlock;

        internal static void TuneHovlSlash(string key, Renderer renderer)
        {
            var (opacity, emissionGain) = key switch
            {
                KnightFx.Harvest + ".primary" when renderer.name == "Slash" => (.48f, 1.8f),
                KnightFx.Harvest + ".primary" => (.22f, 2.5f),
                KnightFx.Flurry + ".primary" => (.65f, 1.5f),
                KnightFx.WeaponSlash => (.85f, 1.8f),
                _ => (0f, 0f)
            };
            if (opacity == 0f) return;
            var material = renderer.sharedMaterial;
            if (!material || material.shader.name != "Shader Graphs/HS_SwordSlash") return;

            // Hovl clamps mask alpha times _Opacity before applying the particle fade.
            // The authored value of 20 saturates the dark interior. Give the masks their
            // falloff back and put the brightness into the separate emissive edge.
            slashBlock ??= new MaterialPropertyBlock();
            renderer.GetPropertyBlock(slashBlock);
            slashBlock.SetFloat(SlashOpacity, opacity);
            slashBlock.SetFloat(SlashEmission, material.GetFloat(SlashEmission) * emissionGain);
            renderer.SetPropertyBlock(slashBlock);
        }

        internal readonly struct Cover
        {
            public readonly float touched, solid, peakTime;
            public Cover(float touched, float solid, float peakTime)
            { this.touched = touched; this.solid = solid; this.peakTime = peakTime; }
        }

        static readonly string[] SigilColours =
            { "_ColorCore", "_ColorLight", "_ColorMid", "_ColorDark", "_ColorEdge", "_Ink", "_Dark" };
        static readonly string[] PackColours = {
            "_Color", "_TintColor", "_AddColor", "_Maincolor", "_Dissolvecolor", "_Noisecolor",
            "_ColorGradingDark", "_ColorGradingMiddle", "_ColorGradingLight", "_GlowColor",
            "_FrontFacesColor", "_BackFacesColor", "_FresnelColor", "_BackFresnelColor"
        };

        // The held Hex ring also plays while a separately equipped Sigil is ready.
        // Keep the Sigil shader's particle data, with a cooler palette and subdued peak for overlapping rings.
        internal static void TintGraveCircle(GameObject go)
        {
            // Owner, 2026-12-04: purple is the Sorcerer's. The Knight's circle takes tarnished brass instead,
            // and (same day) "rings are ok-ish but not solid colors only": soot edge, brass body, bone glints,
            // eaten by the owned T_Noise erosion so the band reads as worn metal leaf, not a flat stroke.
            if (HeroKit.Current == HeroKit.Knight)
            {
                Grain(go, GraveCircleGrain);
                return;
            }
            Color hex = BuildData.DomainColour(Domain.Hex).linear;
            var block = new MaterialPropertyBlock();
            foreach (var renderer in go.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                var material = renderer.sharedMaterial;
                if (!material || !material.HasProperty("_ColorMid")) continue;
                renderer.GetPropertyBlock(block);
                foreach (string field in SigilColours)
                {
                    if (!material.HasProperty(field)) continue;
                    Color source = material.GetColor(field);
                    Color colour = hex * Mathf.Min(.65f, source.maxColorComponent * .55f);
                    colour.a = source.a;
                    block.SetVector(field, colour);
                }
                renderer.SetPropertyBlock(block);
            }
        }

        // Owner, 2026-12-04: "rings are ok-ish but not solid colors only". Each Knight ring keeps its Sigil shape but
        // takes three separate bands (dark edge, body, light core) and the Sigil shaders' own erosion noise (T_Noise,
        // off in every authored material) with a soft cut, so the band breaks up into grain, ragged edges and varying
        // alpha. Particle colour stays shader data. Palettes: Grave Circle soot/brass/bone, Bulwark soot/gold/bone,
        // Crimson Aegis (red is for elites and Lords only) soot-steel/steel/cold white.
        internal readonly struct RingGrain
        {
            public readonly uint edge, mid, core;
            public readonly float gain, cap, noise, scale, soft, cut;
            public RingGrain(uint edge, uint mid, uint core, float gain, float cap, float noise, float scale, float soft, float cut)
            {
                this.edge = edge; this.mid = mid; this.core = core;
                this.gain = gain; this.cap = cap; this.noise = noise; this.scale = scale; this.soft = soft; this.cut = cut;
            }
        }

        internal static readonly RingGrain GraveCircleGrain = new(0x1E160C, 0x9C7A3A, 0xD8C9A6, .50f, .60f, 1f, 5f, .35f, .45f);
        internal static readonly RingGrain BulwarkGrain = new(0x2E1E08, 0xC8963C, 0xF2E2BC, .45f, .60f, 1f, 4f, .35f, .45f);
        internal static readonly RingGrain AegisGrain = new(0x141C24, 0x7E94A6, 0xDCE8F2, .45f, .60f, 1f, 6f, .35f, .45f);

        static readonly int NoiseAmount = Shader.PropertyToID("_NoiseAmt"), NoiseScale = Shader.PropertyToID("_NoiseScale"),
            EdgeSoft = Shader.PropertyToID("_Soft"), ErosionCut = Shader.PropertyToID("_Cut");

        internal static void Grain(GameObject go, RingGrain grain)
        {
            var block = new MaterialPropertyBlock();
            Color edge = Colour(grain.edge).linear, mid = Colour(grain.mid).linear, core = Colour(grain.core).linear;
            foreach (var renderer in go.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                var material = renderer.sharedMaterial;
                if (!material || !(material.HasProperty("_ColorMid") || material.HasProperty("_Ink"))) continue;
                renderer.GetPropertyBlock(block);
                Set("_ColorEdge", edge); Set("_ColorMid", mid); Set("_ColorCore", core);
                Set("_ColorDark", edge); Set("_ColorLight", core); Set("_Dark", edge); Set("_Ink", mid);
                if (material.HasProperty(NoiseAmount)) block.SetFloat(NoiseAmount, grain.noise);
                if (material.HasProperty(NoiseScale)) block.SetFloat(NoiseScale, grain.scale);
                if (material.HasProperty(ErosionCut)) block.SetFloat(ErosionCut, Mathf.Max(material.GetFloat(ErosionCut), grain.cut));
                if (material.HasProperty(EdgeSoft)) block.SetFloat(EdgeSoft, Mathf.Max(material.GetFloat(EdgeSoft), grain.soft));
                renderer.SetPropertyBlock(block);

                void Set(string field, Color target)
                {
                    if (!material.HasProperty(field)) return;
                    Color source = material.GetColor(field);
                    Color colour = target * Mathf.Min(grain.cap, source.maxColorComponent * grain.gain);
                    colour.a = source.a;
                    block.SetVector(field, colour);
                }
            }
        }

        // Section 1.5: change Domain hue while preserving the authored value and alpha curves.
        internal static void Tint(string key, GameObject go)
        {
            if (key is "aegis.shell" or "aegis.break") { Grain(go, AegisGrain); return; }
            // burst_iron is the Bulwark charge breaking (Abilities.OnHit); the iron Sigil and Dominion bursts share the art.
            if (key.StartsWith("ward_iron", StringComparison.Ordinal) || key == "burst_iron") { Grain(go, BulwarkGrain); return; }
            // No Knight skill may draw a ring or disc (owner, 2026-11-30 and 2026-12-04): the Toolkit impact's
            // spiral is a 5 m swirl disc at the Leap's hit scale.
            if (key is "markingthrust.foe" or "headsmansleap.foe")
            {
                // These two hits keep violet in their particle colours and pack shape colours, which the palette
                // shift below leaves alone; every colour in them goes onto the Knight's Hex ramp instead.
                KnightFxWave2.Rehue(go);
            }
            if (key == "headsmansleap.foe")
                foreach (var spiral in go.GetComponentsInChildren<ParticleSystemRenderer>(true))
                    if (spiral.name == "ImpactSpirals")
                    {
                        spiral.enabled = false;
                        var emission = spiral.GetComponent<ParticleSystem>().emission;
                        emission.enabled = false;
                    }
            (uint light, uint body, uint dark) palette = key switch
            {
                "rimesweep.primary" or "rimesweep.ground" or "shatterblow.blade" =>
                    (0xCFEFFF, 0x4A90C4, 0x1E4E7A),
                // Owner, 2026-12-04: purple is the Sorcerer's. The Knight's Hex skills wear Dooming Blow's
                // bone, tarnished brass and soot instead of violet.
                "markingthrust.primary" or "markingthrust.tip" or "markingthrust.foe" or
                "headsmansleap.primary" or "headsmansleap.foe" =>
                    (0xEDE3CC, 0xB08A3E, 0x14110F),
                "rendingflurry.primary" or "rendingflurry.foe" =>
                    (0xF0D9DE, 0x8A2A40, 0x4A1022),
                "cleave.primary" or "k_slash" or "k_hit" => (0xFFF4DC, 0xC9D2D6, 0xD9A441),
                _ => default
            };
            if (palette.body == 0 || key is "markingthrust.foe" or "headsmansleap.foe") return;

            var block = new MaterialPropertyBlock();
            foreach (var renderer in go.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                string layer = renderer.name;
                bool sparks = Has(layer, "spark");
                if (key == "headsmansleap.primary" && !sparks && !Has(layer, "spike")) continue;
                if (!renderer.enabled || !renderer.sharedMaterial) continue;
                bool mist = Has(layer, "smoke") || Has(layer, "dust") || Has(layer, "mist");
                bool blade = !mist && (Has(layer, "slash") || layer is "Cut" or "Trail" or "fin_streak" ||
                    key == "cleave.primary" && layer == "Core");
                Color light = Colour(palette.light), body = Colour(palette.body), dark = Colour(palette.dark);
                Color pigment = mist ? dark : sparks ? light : body;
                if (key == "k_hit" && !mist) pigment = dark;
                Color Shift(Color source)
                {
                    float value = source.maxColorComponent;
                    if (value <= 0f) return source;
                    var colour = blade && value >= .85f ? Color.Lerp(light, Color.white, .7f) : pigment;
                    var mixed = Color.Lerp(Color.white, source / value, .18f) * colour;
                    mixed *= value / Mathf.Max(.001f, mixed.maxColorComponent);
                    mixed.a = source.a;
                    return mixed;
                }

                var material = renderer.sharedMaterial;
                bool shaderData = material.HasProperty("_ColorMid") || material.HasProperty("_Ink");
                renderer.GetPropertyBlock(block);
                // The port review identified this Rime Sweep sheet as covering skeletons.
                if (key == "rimesweep.primary" && layer == "SlashSmoke" && material.HasProperty("_Opacity"))
                    block.SetFloat("_Opacity", material.GetFloat("_Opacity") * .18f);
                foreach (string field in shaderData ? SigilColours : PackColours)
                {
                    if (!material.HasProperty(field)) continue;
                    Color c = material.GetColor(field);
                    // Neutral pack multipliers leave colour to the particle gradient.
                    Color.RGBToHSV(c, out _, out float saturation, out _);
                    if (shaderData || saturation > .08f) block.SetColor(field, Shift(c));
                }
                renderer.SetPropertyBlock(block);
                if (shaderData) continue;

                var ps = renderer.GetComponent<ParticleSystem>();
                var over = ps.colorOverLifetime;
                if (over.enabled) over.color = Map(over.color, Shift);
                else
                {
                    var main = ps.main;
                    main.startColor = Map(main.startColor, Shift);
                }
            }
        }

        static bool Has(string name, string part) => name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
        static Color Colour(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        static ParticleSystem.MinMaxGradient Map(ParticleSystem.MinMaxGradient value, Func<Color,Color> shift)
        {
            Gradient MapGradient(Gradient source)
            {
                var keys = source.colorKeys;
                for (int i = 0; i < keys.Length; i++) keys[i].color = shift(keys[i].color);
                var result = new Gradient { mode = source.mode, colorSpace = source.colorSpace };
                result.SetKeys(keys, source.alphaKeys);
                return result;
            }
            switch (value.mode)
            {
                case ParticleSystemGradientMode.Color: value.color = shift(value.color); break;
                case ParticleSystemGradientMode.TwoColors: value.colorMin = shift(value.colorMin); value.colorMax = shift(value.colorMax); break;
                case ParticleSystemGradientMode.TwoGradients:
                    value.gradientMin = MapGradient(value.gradientMin); value.gradientMax = MapGradient(value.gradientMax); break;
                default: value.gradient = MapGradient(value.gradient); break;
            }
            return value;
        }

    }
}
