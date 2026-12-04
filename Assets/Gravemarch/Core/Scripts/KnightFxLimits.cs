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

        // Section 1.5: change Domain hue while preserving the authored value and alpha curves.
        internal static void Tint(string key, GameObject go)
        {
            (uint light, uint body, uint dark) palette = key switch
            {
                "rimesweep.primary" or "rimesweep.ground" or "rimestomp.ring" or "shatterblow.blade" =>
                    (0xCFEFFF, 0x4A90C4, 0x1E4E7A),
                "markingthrust.primary" or "markingthrust.tip" or "headsmansleap.primary" =>
                    (0xD9CCFF, 0x7B4FD6, 0x2E1A5C),
                "rendingflurry.primary" or "rendingflurry.foe" or "warcry.ring" =>
                    (0xF0D9DE, 0x8A2A40, 0x4A1022),
                "cleave.primary" or "k_slash" or "k_hit" => (0xFFF4DC, 0xC9D2D6, 0xD9A441),
                _ => default
            };
            if (palette.body == 0) return;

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
