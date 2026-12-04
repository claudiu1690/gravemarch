using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using static Gravemarch.FXEditor.GMFxKit;

namespace Gravemarch.FXEditor
{
    /// Analytic silhouettes and hand-drawn line coordinates for Gravemarch particles.
    internal static class GMFxMasks
    {
        const string SigilPrefix = "HUD/SPR_FX_DarkFantasy_Sigil_";
        const string CursedIcon = "Icons_Status/ICON_DarkFantasy_Status_Cursed_02_Clean.png";
        const string MaskPrefix = "T_Round3_";
        static readonly Dictionary<string, Texture2D> masks = new();

        static readonly Vector2[][] glyphs =
        {
            new Vector2[] { new(-.28f, -.31f), new(-.28f, .29f), new(.21f, .13f), new(-.28f, -.05f), new(.25f, -.31f) },
            new Vector2[] { new(-.32f, .20f), new(0, -.12f), new(.32f, .20f), new(0, .35f), new(0, -.34f) },
            new Vector2[] { new(-.31f, -.27f), new(.23f, -.27f), new(.23f, .08f), new(-.15f, .34f), new(-.15f, -.08f), new(.34f, -.08f) },
            new Vector2[] { new(-.30f, .30f), new(-.30f, -.19f), new(0, -.34f), new(.30f, -.19f), new(.30f, .30f), new(0, .07f), new(-.30f, .30f) },
            new Vector2[] { new(-.34f, -.24f), new(0, .34f), new(.34f, -.24f), new(.13f, -.11f), new(-.22f, -.11f) },
        };

        internal static Texture2D Get(string name)
        {
            if (masks.TryGetValue(name, out var texture) && texture) return texture;
            // These four assets already have consumers (and serialized GUIDs). Repaint them in place
            // once per domain, even when a standalone generator starts with an old checkout.
            texture = name switch
            {
                "T_Runes" => MakeTex(name, 1024, 256, (u, v) => Rune((int)(u * 4) + 1, new Vector2(u * 4 % 1f, v))),
                "T_RuneBand" => MakeTex(name, 2048, 256, RuneBand, true),
                "T_RuneRing" => MakeTex(name, 1024, 1024, (u, v) => RuneCircle(u, v, 8, .35f, .11f, false)),
                "T_ShrineRunes" => MakeTex(name, 1024, 1024, (u, v) => RuneCircle(u, v, 12, .39f, .064f, true)),
                _ => BakeMask(name),
            };
            masks[name] = texture;
            return texture;
        }

        // The source path is only a key for rebinding existing materials. No vendor pixels are read.
        internal static Texture2D ReplaceLegacy(Texture source)
        {
            if (!source) return null;
            string path = AssetDatabase.GetAssetPath(source);
            if (path.StartsWith(AI + "Shapes/", StringComparison.Ordinal))
            {
                string mask = Path.GetFileNameWithoutExtension(path) switch
                {
                    "Impact41" => "FrostStar", "ImpactToon" => "FrostSpikes", "Smoke17" => "DustPuffs",
                    "Splash10" => "Droplets", "Splash27" => "Splatter", "Spiral3" => "Spiral",
                    "Fire12" => "FlamePuffs", "Fire14" => "FlameTongue", "Circle14" => "Ripple",
                    _ => null,
                };
                return mask == null ? null : Get(mask);
            }
            if (path.StartsWith(HUD + SigilPrefix, StringComparison.Ordinal))
                return Get(Path.GetFileNameWithoutExtension(path).Substring("SPR_FX_DarkFantasy_Sigil_".Length));
            if (path == HUD + CursedIcon) return Get("Cursed_02_Clean");
            if (path != Root + "Textures/" + source.name + ".asset") return null;
            if (source.name.StartsWith(MaskPrefix, StringComparison.Ordinal))
                return Get(source.name.Substring(MaskPrefix.Length));
            if (source.name is "T_Runes" or "T_RuneBand" or "T_RuneRing" or "T_ShrineRunes")
                return Get(source.name);
            return null;
        }

        static Texture2D BakeMask(string name)
        {
            int size = name.StartsWith("Ring_Large_", StringComparison.Ordinal) ? 1024 :
                name.StartsWith("Ring_", StringComparison.Ordinal) || name.StartsWith("Box_", StringComparison.Ordinal) ||
                name.StartsWith("Triangle_", StringComparison.Ordinal) ? 512 : 256;
            return MakeTex(MaskPrefix + name, size, size, (u, v) => Draw(name, new Vector2(u - .5f, v - .5f)));
        }

        static float Draw(string name, Vector2 p) => name switch
        {
            "Ring_Small_01" => SealRing(p, .325f, .014f, 3, 90, .048f),
            "Ring_Medium_02" => SealRing(p, .32f, .013f, 4, 45, .087f),
            "Ring_Medium_03" => SealRing(p, .35f, .012f, 4, 0, .065f),
            "Ring_Medium_04" => SealRing(p, .333f, .018f, 4, 0, .058f, .266f),
            "Ring_Large_01" => SealRing(p, .365f, .013f, 3, 90, .06f, .297f),
            "Ring_Large_03" => SealRing(p, .421f, .012f, 4, 0, .043f),
            "Ring_Large_05" => SealRing(p, .363f, .021f, 4, 0, .074f, .315f),
            "Triangle_Medium_01" => Triangle(p, .012f, 0f),
            "Triangle_Medium_02" => Triangle(p, .018f, .033f),
            "Triangle_Medium_03" => Mathf.Max(Triangle(p, .026f, .045f), Stroke(p, new(0, .34f), new(0, .19f), .012f)),
            "Cross_Medium_01" => Crossed(p),
            "Box_Medium_03" => Mathf.Max(Box(p, .337f, .013f), SealRing(p, .28f, .028f, 4, 0, .062f)),
            "Box_Medium_04" => Mathf.Max(Box(new Vector2(p.x + p.y, p.x - p.y), .392f, .024f),
                SealRing(p, .31f, .015f, 4, 0, .04f)),
            "Box_Medium_05" => Box(p, .366f, .012f),
            "Box_Medium_06" => Mathf.Max(Box(p, .368f, .014f), Box(p, .247f, .013f)),
            "Cursed_02_Clean" => Eye(p),
            "FrostStar" => RadialBurst(p, 9, .18f, .25f, 4),
            "FrostSpikes" => Shards(new Vector2(p.x * .64f, p.y)),
            "DustPuffs" => Atlas(p, Puff),
            "Droplets" => Atlas(p, Droplet),
            "Splatter" => RadialBurst(new Vector2(p.x * .95f, p.y * 1.15f), 7, .14f, .29f, 12),
            "Spiral" => Spiral(p),
            "FlamePuffs" => Atlas(p, (q, frame) => Flame(q, frame, false)),
            "FlameTongue" => Flame(p, 2, true),
            "Ripple" => Rim(p.magnitude, .386f + .024f * Mathf.Sin(Mathf.Atan2(p.y, p.x) * 3f), .071f),
            _ => throw new ArgumentOutOfRangeException(nameof(name), name, "Unknown Gravemarch FX mask"),
        };

        static float Rim(float distance, float radius, float width) => Mathf.Clamp01(1.45f - Mathf.Abs(distance - radius) / width);
        static float Stroke(Vector2 p, Vector2 start, Vector2 end, float width)
        {
            Vector2 line = end - start;
            float t = Mathf.Clamp01(Vector2.Dot(p - start, line) / line.sqrMagnitude);
            return Mathf.Clamp01(1.45f - (p - start - t * line).magnitude / width);
        }

        static float SealRing(Vector2 p, float radius, float width, int count, float turn, float tip, float inner = 0)
        {
            float r = p.magnitude;
            float sector = (Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg - turn) * count / 360f;
            float side = Mathf.Abs(Mathf.Sin((sector - Mathf.Round(sector)) * Mathf.PI * 2f / count)) * r;
            float finial = Mathf.Clamp01((1 - side / .026f - Mathf.Abs(r - radius) / tip) * 4f);
            return Mathf.Max(finial, Mathf.Max(Rim(r, radius, width), inner > 0 ? Rim(r, inner, width * .8f) : 0f));
        }

        static float Triangle(Vector2 p, float width, float stroke)
        {
            Vector2 a = new(-.433f, .208f), b = new(.433f, .208f), c = new(0, -.404f);
            float mark = Mathf.Max(Stroke(p, a, b, width), Mathf.Max(Stroke(p, b, c, width), Stroke(p, c, a, width)));
            return stroke > 0 ? Mathf.Max(mark, Stroke(p, c, new Vector2(0, c.y - stroke), width * .6f)) : mark;
        }

        static float Box(Vector2 p, float size, float width)
        {
            p = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y));
            float rim = Rim(Mathf.Max(p.x, p.y), size, width);
            float corner = Stroke(p, Vector2.one * (size - .06f), Vector2.one * (size + .055f), width);
            return Mathf.Max(rim, corner);
        }

        static float Crossed(Vector2 p)
        {
            p = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y));
            float arms = Stroke(p, Vector2.zero, new Vector2(.34f, .34f), .018f);
            float tips = 1f - (Mathf.Abs(p.x - .322f) + Mathf.Abs(p.y - .322f)) / .105f;
            return Mathf.Max(arms, Mathf.Clamp01(tips * 3f));
        }

        static float Eye(Vector2 p)
        {
            float x = Mathf.Abs(p.x) / .385f;
            float lid = x < 1f ? Rim(Mathf.Abs(p.y), .19f * (1f - x * x), .021f) : 0f;
            float iris = Rim(p.magnitude, .089f, .024f);
            float slit = Stroke(p, new(0, -.069f), new(0, .069f), .014f);
            return Mathf.Max(lid, Mathf.Max(iris, slit));
        }

        static float Rune(int index, Vector2 p)
        {
            p -= Vector2.one * .5f;
            var points = glyphs[index % glyphs.Length];
            float mark = 0;
            for (int i = 1; i < points.Length; i++)
                mark = Mathf.Max(mark, Stroke(p, points[i - 1], points[i], .028f));
            return mark;
        }

        static float RuneBand(float u, float v)
        {
            float border = Rim(v, .09f, .035f);
            border = Mathf.Max(border, Rim(v, .91f, .035f));
            float x = u * 8;
            return Mathf.Max(border, Rune((int)x * 3 + 2, (new Vector2(x % 1f, v) - Vector2.one * .5f) / .72f + Vector2.one * .5f));
        }

        static float RuneCircle(float u, float v, int count, float radius, float size, bool shrine)
        {
            Vector2 p = new(u - .5f, v - .5f);
            float best = 0;
            for (int k = 0; k < count; k++)
            {
                float step = 2f * Mathf.PI / count;
                float a = (k + .5f) * step;
                float sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                Vector2 q = p - new Vector2(sin, cos) * radius;
                if (Mathf.Abs(q.x) < size * .55f && Mathf.Abs(q.y) < size * .55f)
                {
                    if (shrine) q = new Vector2(q.x * cos - q.y * sin, q.x * sin + q.y * cos);
                    best = Mathf.Max(best, Rune(shrine ? k * 2 + 1 : k * 3 + 1, q / size + Vector2.one * .5f));
                }
                if (shrine)
                {
                    Vector2 dot = new Vector2(Mathf.Sin(k * step), Mathf.Cos(k * step)) * radius;
                    best = Mathf.Max(best, 1f - (p - dot).magnitude / .006f);
                }
            }
            return best;
        }

        static float Atlas(Vector2 p, Func<Vector2, int, float> draw)
        {
            p = (p + Vector2.one * .5f) * 2f;
            return draw(new Vector2(p.x % 1f - .5f, p.y % 1f - .5f), (int)p.x + 2 * (int)p.y);
        }

        static float Puff(Vector2 p, int frame)
        {
            float a = Mathf.Atan2(p.y, p.x);
            float radius = .416f + .042f * Mathf.Sin(a * 3f + frame * 1.4f) + .022f * Mathf.Sin(a * 7f + frame);
            float w = new Vector2(p.x, p.y * 1.08f).magnitude / radius;
            return Mathf.Clamp01((1f - w * w) * 1.18f);
        }

        static float Droplet(Vector2 p, int frame)
        {
            float width = .30f * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow((p.y + .05f) / .36f, 2f)));
            float bend = (.10f + .04f * frame) * (p.y + .21f) * (frame % 2 == 0 ? 1f : -1f);
            return Mathf.Clamp01((width - Mathf.Abs(p.x - bend)) * 18f);
        }

        static float RadialBurst(Vector2 p, int rays, float center, float reach, int seed)
        {
            float r = p.magnitude, a = Mathf.Atan2(p.y, p.x);
            float spoke = (a / (2f * Mathf.PI) + .5f) * rays;
            int i = Mathf.RoundToInt(spoke) % rays;
            float length = center + reach * (.64f + .36f * Mathf.Sin(i * 5.41f + seed));
            float radius = Mathf.Lerp(length, center, Mathf.Abs(spoke - Mathf.Round(spoke)) * 2f);
            return Mathf.Clamp01((radius - r) * 16f);
        }

        static float Shards(Vector2 p)
        {
            float Tall(Vector2 q, float x, float top, float width)
            {
                const float bottom = -.29f;
                float h = (q.y - bottom) / (top - bottom);
                float edge = width * (1f - h) - Mathf.Abs(q.x - x - .05f * h);
                return Mathf.Clamp01(42f * Mathf.Min(q.y - bottom, edge));
            }
            return Mathf.Max(Tall(p, -.064f, .45f, .21f), Mathf.Max(Tall(p, .136f, .14f, .15f), Tall(p, -.19f, -.03f, .116f)));
        }

        static float Spiral(Vector2 p)
        {
            float a = Mathf.Atan2(p.y, p.x), r = p.magnitude;
            float t = (a + Mathf.PI) / (2f * Mathf.PI);
            float wrap = Mathf.Max(Rim(r, .16f + .24f * t, .068f), Rim(r, .16f + .24f * (t - 1f), .043f));
            return wrap * Mathf.Clamp01((.48f - r) * 22f);
        }

        static float Flame(Vector2 p, int frame, bool tall)
        {
            float y = (p.y + .42f) / .84f;
            if (y <= 0f || y >= 1f) return 0f;
            float end = Mathf.Sin(Mathf.PI * y);
            float width = (tall ? .355f : .385f) * Mathf.Pow(end, .55f) * (1f - y * .63f);
            float center = (.068f + y * .08f) * Mathf.Sin(y * 4.9f + frame * 1.7f);
            return Mathf.Clamp01((width - Mathf.Abs(p.x - center)) * (tall ? 13f : 8f));
        }
    }
}
