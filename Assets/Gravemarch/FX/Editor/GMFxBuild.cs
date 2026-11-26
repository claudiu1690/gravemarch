using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Gravemarch.FXEditor.GMFxKit;

namespace Gravemarch.FXEditor
{
    /// Builds the three spell-effect directions (Hewn, Sigil, Brushwork) as prefabs under Assets/Gravemarch/FX/<Direction>/.
    /// One prefab per Core FxPool key / moment; see README.md. Authoring rules shared by all three:
    ///  - ParticleSystems only, no scripts, no lights; colours live in the materials (play WITHOUT an FxPool tint);
    ///  - scale 1 is the final size (zones are authored for radius 4 m, so scale = radius / 4 as Core already does);
    ///  - missiles point along +Z; hits and bursts are placed at the struck point; marks, crusts and wards at the feet.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxBuild.Build
    public static class GMFxBuild
    {
        public static readonly string[] Dirs = { "Hewn", "Sigil", "Brushwork" };

        // Domain palettes: light, mid, dark (all saturated; nothing grey).
        static readonly Color FrL = new(0.80f, 0.97f, 1.00f), FrM = new(0.20f, 0.66f, 1.00f), FrD = new(0.03f, 0.20f, 0.62f);
        static readonly Color HxL = new(0.80f, 0.52f, 1.00f), HxM = new(0.50f, 0.16f, 0.92f), HxD = new(0.13f, 0.02f, 0.32f);
        static readonly Color BlL = new(1.00f, 0.20f, 0.10f), BlM = new(0.62f, 0.03f, 0.05f), BlD = new(0.22f, 0.00f, 0.03f);
        static readonly Color Ink = new(0.035f, 0.0f, 0.07f);

        static Texture2D tRadial, tRing, tStreak, tRunes, tRuneBand, tRuneRing, tCrack, tLane, tBrushBand;
        static Mesh mQuad, mCross, mBand, mBand2, mSpear, mShard, mThorn, mSpike, mSpikeBurst, mSpikeBurstS, mObA, mObB, mShieldRing, mPlate, mCrown, mCrust, mOrbit, mRings3;

        public static void Build()
        {
            foreach (var f in new[] { "Textures", "Meshes", "Materials", "Hewn", "Sigil", "Brushwork" }) Folder(f);
            Textures();
            Meshes();
            Hewn();
            Sigil();
            Brushwork();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[GMFxBuild] done");
        }

        // ================================================================== shared textures and meshes

        static void Textures()
        {
            noiseTex = MakeTex("T_Noise", 256, 256, (u, v) => Fbm(u, v, 4, 4, 11), true);
            tRadial = MakeTex("T_Radial", 256, 256, (u, v) => 1f - new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f);
            tRing = MakeTex("T_Ring", 512, 512, (u, v) => { float d = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f; return 1f - Mathf.Abs(d - 0.9f) / 0.05f; });
            // a tapered stroke along U: blunt, bright head at u = 0.86, long thinning tail
            tStreak = MakeTex("T_Streak", 512, 128, (u, v) =>
            {
                float w = u < 0.86f ? Mathf.Pow(u / 0.86f, 0.75f) : Mathf.Sqrt(Mathf.Max(0, 1f - Mathf.Pow((u - 0.86f) / 0.14f, 2f)));
                w *= 0.46f; if (w < 0.004f) return 0;
                return (1f - Mathf.Abs(v - 0.5f) / w) * Mathf.Lerp(0.55f, 1f, u);
            });
            // rune glyphs lifted from the Synty Dark Fantasy rune-stone icons (the red marks on the stones)
            var masks = new List<float[]>();
            foreach (int i in new[] { 2, 3, 4, 5, 1 }) masks.Add(RuneMask(HUD + $"Icons_Resources/ICON_SM_Env_Rune_Rounded_0{i}_Dungeon.png", 256));
            float Glyph(int g, float x, float y) { if (x < 0 || y < 0 || x >= 1 || y >= 1) return 0; return masks[g % masks.Count][(int)(y * 256) * 256 + (int)(x * 256)]; }
            tRunes = MakeTex("T_Runes", 1024, 256, (u, v) => Glyph((int)(u * 4), u * 4 % 1f, v));
            tRuneBand = MakeTex("T_RuneBand", 2048, 256, (u, v) =>
            {
                float line = Mathf.Max(1f - Mathf.Abs(v - 0.09f) / 0.035f, 1f - Mathf.Abs(v - 0.91f) / 0.035f);
                float cu = u * 8 % 1f; int g = (int)(u * 8);
                float gl = Glyph(g * 3 + 1, (cu - 0.5f) / 0.72f + 0.5f, (v - 0.5f) / 0.72f + 0.5f);
                return Mathf.Max(Mathf.Clamp01(line * 2f), gl);
            }, true);
            // eight glyphs standing on a circle (radius 0.7 of the half size): one projected decal instead of eight sprites
            tRuneRing = MakeTex("T_RuneRing", 1024, 1024, (u, v) =>
            {
                float best = 0;
                for (int k = 0; k < 8; k++)
                {
                    float a = (k + 0.5f) / 8f * Mathf.PI * 2f, cu = 0.5f + Mathf.Sin(a) * 0.35f, cv = 0.5f + Mathf.Cos(a) * 0.35f;
                    if (Mathf.Abs(u - cu) > 0.055f || Mathf.Abs(v - cv) > 0.055f) continue;
                    best = Mathf.Max(best, Glyph(k * 3, (u - cu) / 0.11f + 0.5f, (v - cv) / 0.11f + 0.5f));
                }
                return best;
            });
            // a shockwave mark that runs along +V (forward): a jagged crack with three chevrons
            tCrack = MakeTex("T_Crack", 256, 256, (u, v) =>
            {
                float c = 0.5f + 0.05f * Mathf.Sin(v * 23f) + 0.035f * Mathf.Sin(v * 51f + 1f);
                float w = 0.3f * Mathf.Sqrt(Mathf.Clamp01(v / 0.9f)) * (1f - Mathf.SmoothStep(0.86f, 0.98f, v)) + 0.0001f;
                float best = (1f - Mathf.Abs(u - c) / w) * Mathf.Clamp01(v * 8f);
                foreach (float k in new[] { 0.34f, 0.56f, 0.78f })
                {
                    float side = Mathf.Abs(u - 0.5f); if (side > 0.1f + k * 0.3f) continue;
                    best = Mathf.Max(best, 1f - Mathf.Abs(v - (k - side * 0.75f)) / 0.055f);
                }
                return best;
            });
            // a narrow lane along +V with chevrons: the tell for a line attack (lane width = 12% of the square)
            tLane = MakeTex("T_Lane", 512, 512, (u, v) =>
            {
                float side = Mathf.Abs(u - 0.5f); if (side > 0.075f) return 0;
                float ends = Mathf.Clamp01(v * 14f) * Mathf.Clamp01((1f - v) * 14f);
                float best = 1f - Mathf.Abs(side - 0.058f) / 0.008f;
                float c = (v + side * 1.3f) * 9f % 1f;
                if (side < 0.05f) best = Mathf.Max(best, 1f - Mathf.Abs(c - 0.5f) / 0.12f);
                return best * ends;
            });
            // two dry-brush strokes that wrap a band (U tiles): for Brushwork ribbons
            tBrushBand = MakeTex("T_BrushBand", 1024, 256, (u, v) =>
            {
                float best = 0;
                for (int k = 0; k < 2; k++)
                {
                    float s = ((u - k * 0.5f - 0.04f) % 1f + 1f) % 1f / 0.42f; if (s > 1f) continue;
                    float w = 0.3f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(s, 0.6f)), 0.7f) + 0.001f;
                    float vc = 0.5f + (k == 0 ? 0.12f : -0.12f) * (1f - s);
                    float val = (1f - Mathf.Abs(v - vc) / w) * (0.55f + 0.9f * Fbm(u, v * 0.25f, 16, 2, 5 + k));
                    best = Mathf.Max(best, val);
                }
                return best;
            }, true);
        }

        static void Meshes()
        {
            var q = new MB();
            q.QuadUV(new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0), new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            mQuad = q.Build("M_Quad");
            // two crossed quads along Z, U running tail (0) to head (1)
            var cq = new MB();
            cq.QuadUV(new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f), new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            cq.QuadUV(new Vector3(0, -0.5f, -0.5f), new Vector3(0, -0.5f, 0.5f), new Vector3(0, 0.5f, 0.5f), new Vector3(0, 0.5f, -0.5f), new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            mCross = cq.Build("M_CrossQuad");
            mBand = Band(2f).Build("M_Band2");
            mBand2 = Band(1f).Build("M_Band1");
            // three sigil rings threaded on the Z axis (Sigil missile)
            var r3 = new MB();
            float[] rz = { 0.25f, -0.25f, -0.7f }, rs = { 0.62f, 0.46f, 0.32f };
            for (int i = 0; i < 3; i++) r3.Append(q, Matrix4x4.TRS(new Vector3(0, 0, rz[i]), Quaternion.Euler(0, 0, i * 40f), Vector3.one * rs[i]));
            mRings3 = r3.Build("M_Rings3");

            // --- hewn solids (unit size, long axis Z)
            mSpear = Lathe(6, new[] { (-0.5f, 0f), (-0.22f, 0.3f), (0.18f, 0.5f), (0.5f, 0f) }, 0.08f, 3).Build("M_Spear");
            mShard = Lathe(3, new[] { (-0.5f, 0f), (-0.05f, 0.5f), (0.5f, 0f) }, 0.2f, 5).Build("M_Shard");
            mThorn = Lathe(4, new[] { (-0.5f, 0f), (0.12f, 0.5f), (0.5f, 0f) }, 0.1f, 7).Build("M_Thorn");
            var spike = Lathe(5, new[] { (0f, 0f), (0.001f, 0.5f), (0.3f, 0.4f), (1f, 0f) }, 0.1f, 9);
            mSpike = spike.Build("M_Spike");
            var obelisk = Lathe(4, new[] { (0f, 0f), (0.001f, 0.5f), (0.78f, 0.4f), (1f, 0f) }, 0.12f, 13);

            mSpikeBurst = SpikeBurst(spike, 8, 0.78f, 21).Build("M_SpikeBurst");
            mSpikeBurstS = SpikeBurst(spike, 5, 0.5f, 22).Build("M_SpikeBurstSmall");
            mObA = ObeliskRing(obelisk, 9, 4.0f, 0f, 0.55f, 1.0f, 31).Build("M_ObeliskRingA");
            mObB = ObeliskRing(obelisk, 9, 4.0f, 0.5f, 0.25f, 0.45f, 32).Build("M_ObeliskRingB");

            // one kite-shaped shield plate (X right, Y up, Z out) and the ring of five round the hero
            var plate = new MB();
            Vector3[] rim = { new(-0.5f, 0.32f, 0), new(0, 0.5f, 0), new(0.5f, 0.32f, 0), new(0.4f, -0.08f, 0), new(0, -0.5f, 0), new(-0.4f, -0.08f, 0) };
            Vector3 front = new(0, 0.08f, 0.16f), back = new(0, 0.05f, -0.08f);
            for (int i = 0; i < rim.Length; i++) { plate.Tri(front, rim[i], rim[(i + 1) % rim.Length]); plate.Tri(back, rim[(i + 1) % rim.Length], rim[i]); }
            mPlate = plate.Build("M_ShieldPlate");
            var ring = new MB();
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f; Vector3 o = new(Mathf.Sin(a), 0, Mathf.Cos(a));
                ring.Append(plate, Matrix4x4.TRS(o * 0.95f + Vector3.up * (1.0f + (i % 2) * 0.12f), Quaternion.LookRotation(o), new Vector3(0.5f, 0.8f, 0.5f)));
            }
            mShieldRing = ring.Build("M_ShieldRing");

            // crown of thorns over a cursed head: five nails pointing down and inward
            var crown = new MB();
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f; Vector3 o = new(Mathf.Sin(a), 0, Mathf.Cos(a));
                crown.Append(spike, Aim(o * 0.3f + Vector3.up * 0.42f, -o * 0.3f + Vector3.down, new Vector3(0.1f, 0.1f, 0.42f)));
            }
            mCrown = crown.Build("M_ThornCrown");

            // ice crust for a frozen 1.9 m enemy: spikes round the feet, shards breaking out at hip and shoulder
            var crust = new MB(); var rnd = new System.Random(41);
            float R() => (float)rnd.NextDouble();
            for (int i = 0; i < 7; i++)
            {
                float a = (i + R() * 0.5f) / 7f * Mathf.PI * 2f; Vector3 o = new(Mathf.Sin(a), 0, Mathf.Cos(a));
                crust.Append(spike, Aim(o * 0.26f, o * 0.55f + Vector3.up, new Vector3(0.17f, 0.17f, 0.34f + R() * 0.42f), R() * 90));
            }
            float[] hy = { 0.95f, 1.22f, 1.42f, 1.5f };
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 0.29f + 0.1f) * Mathf.PI * 2f; Vector3 o = new(Mathf.Sin(a), 0, Mathf.Cos(a));
                crust.Append(spike, Aim(o * 0.1f + Vector3.up * hy[i], o + Vector3.up * 0.55f, new Vector3(0.12f, 0.12f, 0.3f + R() * 0.16f), R() * 90));
            }
            mCrust = crust.Build("M_IceCrust");

            // three small shards circling the Z axis (Hewn hex dart)
            var orbit = new MB(); var shard = Lathe(3, new[] { (-0.5f, 0f), (-0.05f, 0.5f), (0.5f, 0f) }, 0.2f, 6);
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2f;
                orbit.Append(shard, Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * 0.27f, Mathf.Sin(a) * 0.27f, -0.12f - i * 0.1f), Quaternion.Euler(0, 0, a * Mathf.Rad2Deg), new Vector3(0.08f, 0.08f, 0.3f)));
            }
            mOrbit = orbit.Build("M_ShardOrbit");
        }

        /// Open cylinder, radius 1, height 1 (centred), U wrapping `tiles` times.
        static MB Band(float tiles)
        {
            var b = new MB(); const int N = 36;
            for (int i = 0; i < N; i++)
            {
                float a0 = i / (float)N * Mathf.PI * 2f, a1 = (i + 1) / (float)N * Mathf.PI * 2f;
                Vector3 p0 = new(Mathf.Sin(a0), 0, Mathf.Cos(a0)), p1 = new(Mathf.Sin(a1), 0, Mathf.Cos(a1));
                b.QuadUV(p0 - Vector3.up * 0.5f, p1 - Vector3.up * 0.5f, p1 + Vector3.up * 0.5f, p0 + Vector3.up * 0.5f,
                    new Vector2(i / (float)N * tiles, 0), new Vector2((i + 1) / (float)N * tiles, 0), new Vector2((i + 1) / (float)N * tiles, 1), new Vector2(i / (float)N * tiles, 1));
            }
            return b;
        }

        static MB SpikeBurst(MB spike, int n, float len, int seed)
        {
            var b = new MB(); var rnd = new System.Random(seed);
            float R() => (float)rnd.NextDouble();
            for (int i = 0; i < n; i++)
            {
                float a = (i + R() * 0.6f) / n * Mathf.PI * 2f, up = Mathf.Lerp(-0.25f, 0.95f, R());
                Vector3 d = new Vector3(Mathf.Sin(a), up, Mathf.Cos(a)).normalized;
                float l = len * Mathf.Lerp(0.55f, 1f, R());
                b.Append(spike, Aim(Vector3.zero, d, new Vector3(l * 0.24f, l * 0.24f, l), R() * 90));
            }
            return b;
        }

        static MB ObeliskRing(MB ob, int n, float radius, float phase, float hMin, float hMax, int seed)
        {
            var b = new MB(); var rnd = new System.Random(seed);
            float R() => (float)rnd.NextDouble();
            for (int i = 0; i < n; i++)
            {
                float a = (i + phase + (R() - 0.5f) * 0.3f) / n * Mathf.PI * 2f; Vector3 o = new(Mathf.Sin(a), 0, Mathf.Cos(a));
                float h = Mathf.Lerp(hMin, hMax, R()), w = h * 0.3f + 0.1f;
                Vector3 lean = (Vector3.up + o * Mathf.Lerp(0.1f, 0.3f, R()) + Vector3.Cross(o, Vector3.up) * (R() - 0.5f) * 0.25f).normalized;
                b.Append(ob, Aim(o * (radius + (R() - 0.5f) * 0.25f), lean, new Vector3(w, w * 0.7f, h), R() * 90));
            }
            return b;
        }

        // ================================================================== A. HEWN: spells are carved objects

        static void Hewn()
        {
            const string D = "Hewn";
            var frost = Facet("Hewn_Frost", new Color(0.72f, 0.95f, 1f), new Color(0.16f, 0.6f, 1f), new Color(0.03f, 0.2f, 0.6f), new Color(0.4f, 0.85f, 1f), 2.5f);
            var hex = Facet("Hewn_Hex", new Color(0.66f, 0.36f, 1f), new Color(0.32f, 0.09f, 0.64f), new Color(0.1f, 0.02f, 0.25f), new Color(0.75f, 0.3f, 1f) * 1.2f, 2.2f);
            var blood = Facet("Hewn_Blood", new Color(0.88f, 0.09f, 0.07f), new Color(0.5f, 0.02f, 0.04f), new Color(0.17f, 0f, 0.02f), new Color(1f, 0.15f, 0.08f), 2.5f);
            Gradient whole = GA(0, 1, 1, 1);
            Gradient melt = GA(0, 1, 0.6f, 1, 1, 0);
            P Chips(Material m, int burst, float rate, float r, Vector2 speed, float grav, Vector2 size, bool world = false, Shape sh = Shape.Sphere) => new P
            {
                name = "chips", mat = m, mesh = mShard, mode = Mode.Mesh, burst = burst, rate = rate, loop = rate > 0, duration = rate > 0 ? 5f : 1f, shape = sh, radius = r, speed = speed,
                life = new Vector2(0.32f, 0.55f), size = size, size3 = new Vector3(0.6f, 0.6f, 1.3f), gravity = grav, world = world,
                rot3 = true, rotA = Vector3.zero, rotB = new Vector3(360, 360, 360), spin3 = new Vector3(300, 420, 0), sizeCurve = C(0, 1, 0.5f, 1, 1, 0), col = whole,
            };

            // --- Rime Lance
            var g = NewRoot("lance_cast");
            Add(g, new P { name = "jut", mat = frost, mesh = mSpear, mode = Mode.Mesh, burst = 1, life = new Vector2(0.24f, 0.24f), size3 = new Vector3(0.15f, 0.15f, 0.85f), at = new Vector3(0, 0, 0.3f),
                sizeZ = C(0, 0.2f, 0.3f, 1, 0.7f, 1, 1, 0.5f), sizeX = C(0, 1, 0.6f, 1, 1, 0), sizeY = C(0, 1, 0.6f, 1, 1, 0), col = melt });
            var c = Chips(frost, 6, 0, 0.1f, new Vector2(2f, 3.4f), 1.5f, new Vector2(0.09f, 0.15f), false, Shape.Circle); c.life = new Vector2(0.22f, 0.36f); Add(g, c);
            SavePrefab(g, D, "lance_cast");

            g = NewRoot("missile_frost");
            Add(g, new P { name = "spear", mat = frost, mesh = mSpear, mode = Mode.Mesh, burst = 1, duration = 30, life = new Vector2(30, 30), size3 = new Vector3(0.4f, 0.4f, 2.8f),
                spin3 = new Vector3(0, 0, 320), sizeCurve = CS(30, 0, 0.35f, 0.05f, 1, 30, 1), col = whole });
            c = Chips(frost, 0, 30, 0.07f, new Vector2(0.2f, 0.9f), 0.9f, new Vector2(0.07f, 0.13f), true); c.at = new Vector3(0, 0, -0.5f); Add(g, c);
            SavePrefab(g, D, "missile_frost");

            g = NewRoot("frost_hit");
            Add(g, new P { name = "burst", mat = frost, mesh = mSpikeBurst, mode = Mode.Mesh, burst = 1, life = new Vector2(0.6f, 0.6f), size = new Vector2(1, 1), size3 = Vector3.one * 1.5f,
                rot3 = true, rotA = Vector3.zero, rotB = new Vector3(0, 360, 0), sizeCurve = C(0, 0, 0.1f, 1.12f, 0.2f, 1, 0.7f, 1, 1, 0.75f), col = GA(0, 1, 0.62f, 1, 1, 0) });
            Add(g, Chips(frost, 9, 0, 0.15f, new Vector2(2.5f, 5f), 6f, new Vector2(0.08f, 0.16f)));
            SavePrefab(g, D, "frost_hit");

            // --- Witchmark
            g = NewRoot("hex_cast");
            Add(g, new P { name = "jut", mat = hex, mesh = mThorn, mode = Mode.Mesh, burst = 1, life = new Vector2(0.22f, 0.22f), size3 = new Vector3(0.16f, 0.16f, 0.6f), at = new Vector3(0, 0, 0.25f),
                sizeZ = C(0, 0.2f, 0.3f, 1, 0.7f, 1, 1, 0.5f), sizeX = C(0, 1, 0.6f, 1, 1, 0), sizeY = C(0, 1, 0.6f, 1, 1, 0), col = melt });
            c = Chips(hex, 5, 0, 0.1f, new Vector2(1.6f, 2.8f), 1.5f, new Vector2(0.08f, 0.13f), false, Shape.Circle); c.life = new Vector2(0.22f, 0.36f); Add(g, c);
            SavePrefab(g, D, "hex_cast");

            g = NewRoot("missile_hex");
            Add(g, new P { name = "dart", mat = hex, mesh = mThorn, mode = Mode.Mesh, burst = 1, duration = 30, life = new Vector2(30, 30), size3 = new Vector3(0.42f, 0.42f, 1.35f),
                spin3 = new Vector3(0, 0, 200), sizeCurve = CS(30, 0, 0.35f, 0.05f, 1, 30, 1), col = whole });
            Add(g, new P { name = "orbit", mat = hex, mesh = mOrbit, mode = Mode.Mesh, burst = 1, duration = 30, life = new Vector2(30, 30), size3 = Vector3.one * 1.4f, spin3 = new Vector3(0, 0, -480), col = whole });
            c = Chips(hex, 0, 20, 0.06f, new Vector2(0.2f, 0.7f), 0.9f, new Vector2(0.06f, 0.11f), true); c.at = new Vector3(0, 0, -0.3f); Add(g, c);
            SavePrefab(g, D, "missile_hex");

            g = NewRoot("curse_hit");
            Add(g, new P { name = "burst", mat = hex, mesh = mSpikeBurstS, mode = Mode.Mesh, burst = 1, life = new Vector2(0.5f, 0.5f), size3 = Vector3.one * 1.9f,
                rot3 = true, rotA = Vector3.zero, rotB = new Vector3(0, 360, 0), sizeCurve = C(0, 0, 0.1f, 1.12f, 0.2f, 1, 0.7f, 1, 1, 0.75f), col = GA(0, 1, 0.62f, 1, 1, 0) });
            Add(g, Chips(hex, 6, 0, 0.12f, new Vector2(2f, 4f), 6f, new Vector2(0.07f, 0.13f)));
            SavePrefab(g, D, "curse_hit");

            g = NewRoot("curse_mark");   // origin at the enemy's feet, sized for a 1.9 m body
            Add(g, new P { name = "crown", mat = hex, mesh = mCrown, mode = Mode.Mesh, burst = 1, duration = 30, life = new Vector2(30, 30), size3 = Vector3.one * 1.5f, at = new Vector3(0, 1.5f, 0),
                spin3 = new Vector3(0, 80, 0), sizeCurve = CS(30, 0, 0, 0.1f, 1.25f, 0.2f, 1, 30, 1), col = whole });
            SavePrefab(g, D, "curse_mark");

            // --- Grave Circle (radius 4 at scale 1)
            g = NewRoot("zone_hex");
            Add(g, new P { name = "stones", mat = hex, mesh = mObA, mode = Mode.Mesh, burst = 1, duration = 30, life = new Vector2(30, 30), size3 = Vector3.one,
                sizeY = CS(30, 0, 0, 0.16f, 1.12f, 0.28f, 1, 30, 1), col = whole });
            Add(g, new P { name = "teeth", mat = hex, mesh = mObB, mode = Mode.Mesh, burst = 1, delay = 0.1f, duration = 30, life = new Vector2(30, 30), size3 = Vector3.one,
                sizeY = CS(30, 0, 0, 0.14f, 1.15f, 0.24f, 1, 30, 1), col = whole });
            c = Chips(hex, 14, 0, 4f, new Vector2(1.5f, 3f), 5f, new Vector2(0.08f, 0.15f), false, Shape.Circle); c.thickness = 0; c.shapeEuler = new Vector3(90, 0, 0); c.vel = new Vector3(0, 2.2f, 0); Add(g, c);
            SavePrefab(g, D, "zone_hex");

            g = NewRoot("zone_hex_tick");
            Add(g, new P { name = "thorns", mat = hex, mesh = mSpike, mode = Mode.Mesh, burst = 7, shape = Shape.Circle, radius = 3.5f, shapeEuler = new Vector3(90, 0, 0), life = new Vector2(0.42f, 0.5f),
                size = new Vector2(0.7f, 1.2f), size3 = new Vector3(0.15f, 0.15f, 0.85f), rot3 = true, rotA = new Vector3(-100, 0, 0), rotB = new Vector3(-80, 360, 0),
                sizeZ = C(0, 0, 0.16f, 1, 0.55f, 1, 1, 0), col = whole });
            SavePrefab(g, D, "zone_hex_tick");

            g = NewRoot("zone_hex_end");
            Add(g, new P { name = "stones", mat = hex, mesh = mObA, mode = Mode.Mesh, burst = 1, life = new Vector2(0.5f, 0.5f), size3 = Vector3.one, sizeY = C(0, 1, 0.15f, 1.06f, 1, 0), col = whole });
            Add(g, new P { name = "teeth", mat = hex, mesh = mObB, mode = Mode.Mesh, burst = 1, life = new Vector2(0.4f, 0.4f), size3 = Vector3.one, sizeY = C(0, 1, 1, 0), col = whole });
            c = Chips(hex, 16, 0, 4f, new Vector2(0.5f, 1.5f), 5f, new Vector2(0.08f, 0.16f), false, Shape.Circle); c.thickness = 0; c.shapeEuler = new Vector3(90, 0, 0); c.vel = new Vector3(0, 2.4f, 0); c.at = new Vector3(0, 0.5f, 0); Add(g, c);
            SavePrefab(g, D, "zone_hex_end");

            // --- Crimson Aegis (origin at the hero's feet)
            g = NewRoot("ward_blood");
            Add(g, new P { name = "shields", mat = blood, mesh = mShieldRing, mode = Mode.Mesh, burst = 1, duration = 30, life = new Vector2(30, 30), size3 = Vector3.one, spin3 = new Vector3(0, 42, 0),
                sizeY = CS(30, 0, 0, 0.16f, 1.1f, 0.28f, 1, 30, 1), sizeX = CS(30, 0, 1.35f, 0.25f, 1, 30, 1), sizeZ = CS(30, 0, 1.35f, 0.25f, 1, 30, 1), col = whole });
            SavePrefab(g, D, "ward_blood");

            g = NewRoot("burst_blood");   // Core spawns it 0.8 m up
            Add(g, new P { name = "plates", mat = blood, mesh = mPlate, mode = Mode.Mesh, burst = 6, spread = true, shape = Shape.Circle, radius = 1f, thickness = 0, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.25f, 0),
                speed = new Vector2(3.2f, 4.2f), gravity = 5f, life = new Vector2(0.5f, 0.62f), size3 = new Vector3(0.5f, 0.8f, 0.5f), rot3 = true, rotA = Vector3.zero, rotB = new Vector3(40, 360, 40),
                spin3 = new Vector3(360, 200, 0), col = GA(0, 1, 0.35f, 1, 1, 0) });
            c = Chips(blood, 14, 0, 1f, new Vector2(2.5f, 5f), 6f, new Vector2(0.1f, 0.2f), false, Shape.Circle); c.shapeEuler = new Vector3(90, 0, 0); c.thickness = 0.3f; c.vel = new Vector3(0, 1.5f, 0); Add(g, c);
            SavePrefab(g, D, "burst_blood");

            // --- frozen enemy (origin at the feet): crust of ice grows out of the body
            g = NewRoot("frozen_snap");
            c = Chips(frost, 8, 0, 0.3f, new Vector2(1.5f, 3f), 5f, new Vector2(0.07f, 0.13f)); c.at = new Vector3(0, 0.9f, 0); Add(g, c);
            SavePrefab(g, D, "frozen_snap");
            g = NewRoot("frozen_crust");
            Add(g, new P { name = "crust", mat = frost, mesh = mCrust, mode = Mode.Mesh, burst = 1, duration = 30, life = new Vector2(30, 30), size3 = Vector3.one,
                rot3 = true, rotA = Vector3.zero, rotB = new Vector3(0, 360, 0), sizeCurve = CS(30, 0, 0, 0.09f, 1.18f, 0.18f, 1, 30, 1), col = whole });
            SavePrefab(g, D, "frozen_crust");
            FrostSkin("FrostSkin_Hewn", new Color(0.78f, 0.95f, 1f, 0.95f), new Color(0.2f, 0.62f, 1f, 1f), 0.8f, 6f, 0.3f, 1f, new Color(0.45f, 0.85f, 1f, 0.8f), 0.84f, 0.02f);
        }

        static void FrostSkin(string name, Color crust, Color shade, float topAt, float scale, float noise, float cells, Color rim, float rimAt, float rimSoft, Color? wash = null)
        {
            var m = new Material(Shader.Find("Gravemarch/FX/FrostSkin")) { name = name };
            m.SetColor("_CrustColor", crust); m.SetColor("_CrustShade", shade); m.SetFloat("_TopAt", topAt); m.SetFloat("_NoiseScale", scale); m.SetFloat("_NoiseAmt", noise);
            m.SetFloat("_Cells", cells); m.SetColor("_WashColor", wash ?? new Color(0.22f, 0.62f, 1f, 0.34f)); m.SetColor("_RimColor", rim.linear); m.SetFloat("_RimAt", rimAt); m.SetFloat("_RimSoft", rimSoft); m.SetFloat("_Amount", 1f);
            Save(m, Root + "Materials/" + name + ".mat");
        }

        // ================================================================== B. SIGIL: spells are written

        static string dom;   // current Domain name while building Sigil materials
        static Color domC;
        static readonly Dictionary<string, Material> sigilMats = new();

        /// A line-work material in the current Domain colour from a Synty sigil sprite (or one of our textures).
        /// ground = projected onto the terrain (Gravemarch/FX/Ground), wipe = drawn on with the particle's B channel.
        static Material SM(string sprite, bool ground = false, bool wipe = false, float hdr = 1.3f, Texture tex = null)
        {
            string shortName = tex ? tex.name : System.IO.Path.GetFileNameWithoutExtension(sprite).Replace("SPR_FX_DarkFantasy_Sigil_", "").Replace("ICON_DarkFantasy_Status_", "");
            string name = $"Sigil_{dom}_{shortName}{(ground ? "_Ground" : "")}{(wipe ? "_Wipe" : "")}_{Mathf.RoundToInt(hdr * 10)}";
            if (sigilMats.TryGetValue(name, out var m) && m) return m;
            Color c = domC;
            m = Sprite(name, tex ? tex : Tex(HUD + sprite), c * 0.55f, c * hdr, Color.Lerp(c, Color.white, 0.18f) * hdr, 0.6f, 0.1f, 0.25f, 0.05f, 0.6f, 0.2f, 0, 1, wipe, 0, 1, ground);
            sigilMats[name] = m; return m;
        }
        const string RingS = "HUD/SPR_FX_DarkFantasy_Sigil_Ring_Small_01.png", RingM2 = "HUD/SPR_FX_DarkFantasy_Sigil_Ring_Medium_02.png", RingM3 = "HUD/SPR_FX_DarkFantasy_Sigil_Ring_Medium_03.png",
            RingM4 = "HUD/SPR_FX_DarkFantasy_Sigil_Ring_Medium_04.png", RingL1 = "HUD/SPR_FX_DarkFantasy_Sigil_Ring_Large_01.png", RingL3 = "HUD/SPR_FX_DarkFantasy_Sigil_Ring_Large_03.png",
            RingL5 = "HUD/SPR_FX_DarkFantasy_Sigil_Ring_Large_05.png", Tri1 = "HUD/SPR_FX_DarkFantasy_Sigil_Triangle_Medium_01.png", Tri2 = "HUD/SPR_FX_DarkFantasy_Sigil_Triangle_Medium_02.png",
            Tri3 = "HUD/SPR_FX_DarkFantasy_Sigil_Triangle_Medium_03.png", Cross = "HUD/SPR_FX_DarkFantasy_Sigil_Cross_Medium_01.png", Box4 = "HUD/SPR_FX_DarkFantasy_Sigil_Box_Medium_04.png",
            Box3 = "HUD/SPR_FX_DarkFantasy_Sigil_Box_Medium_03.png", Box5 = "HUD/SPR_FX_DarkFantasy_Sigil_Box_Medium_05.png", Box6 = "HUD/SPR_FX_DarkFantasy_Sigil_Box_Medium_06.png", Eye = "Icons_Status/ICON_DarkFantasy_Status_Cursed_02_Clean.png";

        static Material CoreM(Color deep, Color black) => Sprite($"Sigil_{dom}_Core", tRadial, deep, domC * 1.5f, black, 1f, 0.04f, 0.1f, 0.1f, 0.3f, 0.05f);
        static Material DarkGround(Color dark) => Sprite($"Sigil_{dom}_GroundDark", tRadial, dark, dark, dark * 0.8f, 1f, 0.0f, 0.12f, 0.2f, 0.6f, 0.2f, 0, 1, false, 0, 0.5f, true);
        static Material Needle(Color deep) => Sprite($"Sigil_{dom}_Needle", tStreak, deep, domC * 1.3f, Color.Lerp(domC, Color.white, 0.7f) * 1.4f, 1f, 0.05f, 0.06f, 0.1f, 0.42f, 0.05f);

        static readonly Gradient flash = GA(0, 1, 0.5f, 1, 1, 0), solid = GA(0, 1, 1, 1);
        static Gradient Hold => GS(L(30), GA(0, 0, 0.2f, 1, 30, 1));
        static Gradient Draw => GS(L(30), G(0, 1, 1, 0, 1, 0.4f, 1, 1, 1, 1, 30, 1, 1, 1, 1));
        static readonly Vector2 Life30 = new(30, 30);
        static Vector2 V(float a) => new(a, a);

        /// A stamp that faces the camera: grows fast, turns, fades.
        static P Stamp(string name, Material m, float size, float life, float spin = 0, float start = 0.3f)
            => new P { name = name, mat = m, burst = 1, life = V(life), size = V(size), sizeCurve = C(0, start, 0.25f, 1, 1, 1.1f), spin = V(spin), col = flash };
        static P Spokes(Material m, int n, float speed, float len = 9f)
            => new P { name = "spokes", mat = m, mode = Mode.Stretch, burst = n, spread = true, shape = Shape.Circle, radius = 0.25f, thickness = 0, speed = new Vector2(speed * 0.7f, speed), drag = 4f,
                life = new Vector2(0.22f, 0.26f), size = V(0.07f), stretch = len, col = flash };
        /// A sigil held on the ground (projected).
        static P Held(string name, Material m, float size, float spin, Gradient col, float delay = 0)
            => new P { name = name, mat = m, mode = Mode.Decal, burst = 1, delay = delay, duration = 30, life = Life30, size = V(size), spin = V(spin), col = col };
        /// A ring that runs out along the ground.
        static P Pulse(Material m, float size, float life = 0.5f, float height = 1.5f, float y = 0)
            => new P { name = "pulse", mat = m, mode = Mode.Decal, burst = 1, life = V(life), size = V(size), height = height, at = new Vector3(0, y, 0), sizeCurve = C(0, 0.12f, 1, 1), col = GA(0, 1, 0.6f, 0.8f, 1, 0) };

        /// Cast flash at the off hand: a ring and an inner sign, facing the camera so it works for any cast pose.
        static void CastFlash(string key, string ring, string inner)
        {
            var g = NewRoot(key);
            Add(g, Stamp("ring", SM(ring), 0.62f, 0.32f, 200));
            Add(g, Stamp("sign", SM(inner), 0.36f, 0.26f, -260));
            SavePrefab(g, "Sigil", key);
        }

        /// zone_<k> (open + hold), zone_<k>_tick, zone_<k>_end. Radius 4 at scale 1; all of it projected on the ground.
        static void ZoneSet(string k, Color dark, string ring, float ringSize, string inner, float innerSize)
        {
            var mRing = SM(ring, true, true, 1.0f); var mInner = SM(inner, true, true, 0.8f); var mRunes = SM(null, true, false, 1.5f, tRuneRing); var mDark = DarkGround(dark);
            var mPulse = SM(null, true, false, 1.5f, tRing);
            var g = NewRoot("zone_" + k);
            Add(g, Held("dark", mDark, 8.6f, 0, Hold));
            Add(g, Held("ring", mRing, ringSize, 7, Draw));
            Add(g, Held("inner", mInner, innerSize, -10, Draw, 0.12f));
            Add(g, Held("runes", mRunes, 9.4f, 0, GS(L(30), GA(0, 0, 0.2f, 1, 30, 1)), 0.25f));
            SavePrefab(g, "Sigil", "zone_" + k);

            g = NewRoot("zone_" + k + "_tick");
            Add(g, Pulse(mPulse, 8.9f));
            Add(g, new P { name = "runes", mat = mRunes, mode = Mode.Decal, burst = 1, life = V(0.45f), size = V(9.4f), sizeCurve = C(0, 1, 1, 1.05f), col = GA(0, 1, 0.3f, 1, 1, 0) });
            SavePrefab(g, "Sigil", "zone_" + k + "_tick");

            g = NewRoot("zone_" + k + "_end");
            Add(g, new P { name = "ring", mat = mRing, mode = Mode.Decal, burst = 1, life = V(0.45f), size = V(ringSize), spin = V(260), sizeCurve = C(0, 1, 0.2f, 1.04f, 1, 0.1f), col = GA(0, 1, 0.7f, 1, 1, 0) });
            Add(g, new P { name = "inner", mat = mInner, mode = Mode.Decal, burst = 1, life = V(0.35f), size = V(innerSize), spin = V(-320), sizeCurve = C(0, 1, 1, 0.05f), col = GA(0, 1, 0.6f, 1, 1, 0) });
            Add(g, new P { name = "dark", mat = mDark, mode = Mode.Decal, burst = 1, life = V(0.4f), size = V(8.6f), sizeCurve = C(0, 1, 1, 0.2f), col = GA(0, 1, 1, 0) });
            SavePrefab(g, "Sigil", "zone_" + k + "_end");
        }

        /// ward_<k> (raise + hold, at the feet) and its end. bands = rune bands round the body.
        static void WardSet(string k, string endKey, float endY, string ground, float groundSize, (float y, float r, float h, float spin, float a)[] bands)
        {
            var mGround = SM(ground, true, true, 1.4f); var matBand = SM(null, false, false, 1.5f, tRuneBand); var mPulse = SM(null, true, false, 1.5f, tRing);
            var g = NewRoot("ward_" + k);
            Add(g, Held("ground", mGround, groundSize, 30, Draw));
            foreach (var b in bands)
                Add(g, new P { name = "band", mat = matBand, mesh = mBand, mode = Mode.Mesh, burst = 1, duration = 30, life = Life30, size3 = new Vector3(b.r, b.h, b.r), at = new Vector3(0, b.y, 0),
                    spin3 = new Vector3(0, b.spin, 0), sizeX = CS(30, 0, 1.6f, 0.25f, 1, 30, 1), sizeZ = CS(30, 0, 1.6f, 0.25f, 1, 30, 1), sizeY = CS(30, 0, 0.2f, 0.25f, 1, 30, 1), col = GS(L(30), GA(0, 0, 0.2f, b.a, 30, b.a)) });
            SavePrefab(g, "Sigil", "ward_" + k);

            g = NewRoot(endKey);
            var top = bands[0];
            Add(g, new P { name = "band", mat = matBand, mesh = mBand, mode = Mode.Mesh, burst = 1, life = V(0.4f), size3 = new Vector3(top.r, top.h, top.r), at = new Vector3(0, top.y - endY, 0),
                spin3 = new Vector3(0, 240, 0), sizeX = C(0, 1, 1, 2.3f), sizeZ = C(0, 1, 1, 2.3f), sizeY = C(0, 1, 1, 0.5f), col = GA(0, 1, 0.3f, 1, 1, 0) });
            Add(g, Pulse(mPulse, 5f, 0.45f, 1.5f, -endY));
            SavePrefab(g, "Sigil", endKey);
        }

        /// A burst for Collapse, Shattering and the dominions: about 1.5 m radius at scale 1 (Core scales it 1.1 to 2.4).
        static void Burst(string key, string ring, Color deep, Color black)
        {
            var g = NewRoot(key);
            Add(g, Stamp("stamp", SM(ring), 2.0f, 0.42f, 110));
            Add(g, Stamp("cross", SM(Cross), 1.5f, 0.24f, 0, 0.45f));
            var core = Stamp("core", CoreM(deep, black), 0.9f, 0.22f); core.sizeCurve = C(0, 1, 1, 0.15f); core.col = solid; core.fudge = -1; Add(g, core);
            Add(g, Spokes(SM(null, false, false, 1.5f, tStreak), 8, 7f));
            Add(g, Pulse(SM(null, true, false, 1.5f, tRing), 3.6f, 0.4f, 2.4f, -0.3f));
            SavePrefab(g, "Sigil", key);
        }

        static void Sigil()
        {
            const string D = "Sigil";
            sigilMats.Clear();
            Color fr = new(0.3f, 0.78f, 1f), hx = new(0.62f, 0.24f, 1f), bl = new(0.95f, 0.07f, 0.06f), bn = new(1f, 0.86f, 0.52f), ir = new(1f, 0.44f, 0.07f);
            Color frDark = new(0.0f, 0.05f, 0.16f), hxDark = new(0.07f, 0.0f, 0.16f);
            GameObject g;

            // ================= FROST
            dom = "Frost"; domC = fr;
            var frCore = CoreM(FrD, new Color(0.0f, 0.02f, 0.1f));
            g = NewRoot("lance_cast");
            Add(g, new P { name = "ring", mat = SM(RingM2), mesh = mQuad, mode = Mode.Mesh, burst = 1, life = V(0.32f), size = V(0.62f), at = new Vector3(0, 0, 0.2f), sizeCurve = C(0, 0.3f, 0.25f, 1, 1, 1.12f), spin3 = new Vector3(0, 0, 200), col = flash });
            Add(g, new P { name = "triangle", mat = SM(Tri3), mesh = mQuad, mode = Mode.Mesh, burst = 1, life = V(0.26f), size = V(0.36f), at = new Vector3(0, 0, 0.3f), sizeCurve = C(0, 0.3f, 0.3f, 1, 1, 1f), spin3 = new Vector3(0, 0, -260), col = flash });
            SavePrefab(g, D, "lance_cast");
            CastFlash("frost_cast", RingM2, Tri3);

            g = NewRoot("missile_frost");
            Add(g, new P { name = "needle", mat = Needle(FrD), mesh = mCross, mode = Mode.Mesh, burst = 1, duration = 30, life = Life30, size3 = new Vector3(0.3f, 0.3f, 2.6f), at = new Vector3(0, 0, -0.4f), col = solid });
            Add(g, new P { name = "rings", mat = SM(RingS), mesh = mRings3, mode = Mode.Mesh, burst = 1, duration = 30, life = Life30, size3 = Vector3.one, spin3 = new Vector3(0, 0, 300), col = solid });
            Add(g, new P { name = "wake", mat = SM(RingM2), mesh = mQuad, mode = Mode.Mesh, rate = 12, loop = true, duration = 5, world = true, life = V(0.4f), size = V(0.5f), at = new Vector3(0, 0, -0.6f),
                sizeCurve = C(0, 0.7f, 1, 1.5f), spin3 = new Vector3(0, 0, 120), col = GA(0, 0.85f, 1, 0) });
            SavePrefab(g, D, "missile_frost");

            g = NewRoot("frost_hit");
            Add(g, Stamp("stamp", SM(RingL3), 1.5f, 0.45f, 100));
            Add(g, Stamp("cross", SM(Cross), 1.15f, 0.24f, 0, 0.45f));
            var core = Stamp("core", frCore, 0.75f, 0.22f); core.sizeCurve = C(0, 1, 1, 0.15f); core.col = solid; core.fudge = -1; Add(g, core);
            Add(g, Spokes(SM(null, false, false, 1.5f, tStreak), 6, 6.5f));
            SavePrefab(g, D, "frost_hit");

            // Winter's Spear end and the Frost dominion: a wide frost ring runs out along the ground (about 4.5 m radius)
            g = NewRoot("nova_frost");
            Add(g, Stamp("stamp", SM(RingL3), 3.2f, 0.5f, 90));
            Add(g, Stamp("triangle", SM(Tri2), 2.2f, 0.4f, -140));
            Add(g, Spokes(SM(null, false, false, 1.5f, tStreak), 10, 10f, 12f));
            Add(g, Pulse(SM(null, true, false, 1.5f, tRing), 10f, 0.5f, 3.6f, -0.6f));
            Add(g, new P { name = "ground", mat = SM(RingL3, true, false, 1.0f), mode = Mode.Decal, burst = 1, life = V(0.7f), size = V(8f), height = 3.6f, at = new Vector3(0, -0.6f, 0), spin = V(60),
                sizeCurve = C(0, 0.4f, 0.3f, 1, 1, 1.05f), col = GA(0, 1, 0.5f, 1, 1, 0) });
            SavePrefab(g, D, "nova_frost");

            ZoneSet("frost", frDark, RingL3, 10.0f, Tri2, 7.6f);
            Burst("burst_frost", RingL3, FrD, new Color(0.0f, 0.02f, 0.1f));

            // frozen enemy: bound in two rime rings (origin at the feet)
            g = NewRoot("frozen_snap");
            var snap = Stamp("stamp", SM(RingL3), 1.2f, 0.35f, 120, 1.4f); snap.sizeCurve = C(0, 1.4f, 0.4f, 1, 1, 0.9f); snap.at = new Vector3(0, 1f, 0); Add(g, snap);
            SavePrefab(g, D, "frozen_snap");
            g = NewRoot("frozen_crust");
            Add(g, new P { name = "bind_waist", mat = SM(RingM2, false, false, 1.5f), mode = Mode.Flat, burst = 1, duration = 30, life = Life30, size = V(1.15f), at = new Vector3(0, 1.0f, 0), spin = V(24),
                sizeCurve = CS(30, 0, 1.9f, 0.14f, 1, 30, 1), col = Hold });
            var feet = Held("bind_feet", SM(RingM2, true, false, 1.5f), 1.5f, -16, Hold); feet.height = 1.0f; Add(g, feet);
            SavePrefab(g, D, "frozen_crust");
            // three strengths for the owner to pick from; the subtle one is the default (FrostSkin_Sigil)
            FrostSkin("FrostSkin_Sigil", new Color(0.93f, 0.97f, 1f, 0.9f), new Color(0.74f, 0.88f, 1f, 1f), 0.8f, 9f, 0.22f, 0f, new Color(0.8f, 0.93f, 1.05f, 0.75f), 0.88f, 0.03f, new Color(0.88f, 0.94f, 1f, 0.06f));
            FrostSkin("FrostSkin_Sigil_Medium", new Color(0.9f, 0.96f, 1f, 0.9f), new Color(0.66f, 0.85f, 1f, 1f), 0.72f, 9f, 0.25f, 0f, new Color(0.7f, 0.9f, 1.1f, 0.85f), 0.86f, 0.03f, new Color(0.7f, 0.86f, 1f, 0.13f));
            FrostSkin("FrostSkin_Sigil_Strong", new Color(0.7f, 0.92f, 1f, 0f), new Color(0.2f, 0.6f, 1f, 1f), 1.5f, 14f, 0f, 0f, new Color(0.4f, 0.85f, 1.2f, 1f), 0.84f, 0.03f, new Color(0.22f, 0.62f, 1f, 0.34f));

            // ================= HEX
            dom = "Hex"; domC = hx;
            var hxCore = CoreM(HxD, Ink);
            g = NewRoot("hex_cast");
            Add(g, new P { name = "triangle", mat = SM(Tri1), mesh = mQuad, mode = Mode.Mesh, burst = 1, life = V(0.32f), size = V(0.7f), at = new Vector3(0, 0, 0.2f), sizeCurve = C(0, 0.3f, 0.25f, 1, 1, 1.1f), spin3 = new Vector3(0, 0, -180), col = flash });
            Add(g, new P { name = "core", mat = hxCore, burst = 1, life = V(0.2f), size = V(0.4f), sizeCurve = C(0, 0.4f, 1, 1), col = solid });
            SavePrefab(g, D, "hex_cast");

            g = NewRoot("missile_hex");
            Add(g, new P { name = "core", mat = hxCore, burst = 1, duration = 30, life = Life30, size = V(0.46f), col = solid, fudge = -1 });
            Add(g, new P { name = "halo", mat = SM(RingM4), burst = 1, duration = 30, life = Life30, size = V(0.78f), spin = V(220), col = solid });
            Add(g, new P { name = "runes", mat = SM(null, false, false, 1.5f, tRunes), rate = 11, loop = true, duration = 5, world = true, life = V(0.55f), size = V(0.24f), sheet = new Vector2Int(4, 1),
                sizeCurve = C(0, 1, 1, 0.6f), col = GA(0, 1, 0.4f, 1, 1, 0), vel = new Vector3(0, 0.25f, 0) });
            SavePrefab(g, D, "missile_hex");

            g = NewRoot("curse_hit");
            Add(g, Stamp("stamp", SM(RingL1), 1.3f, 0.45f, -100));
            var eye = Stamp("eye", SM(Eye, false, false, 1.5f), 0.62f, 0.4f); eye.sizeCurve = C(0, 1.5f, 0.3f, 1, 1, 1f); Add(g, eye);
            core = Stamp("core", hxCore, 0.8f, 0.25f); core.sizeCurve = C(0, 1, 1, 0.15f); core.col = solid; core.fudge = -1; Add(g, core);
            SavePrefab(g, D, "curse_hit");

            // low-key on purpose: Grave Circle curses 20 to 30 enemies at once, so the mark is a thin ring painted at the feet,
            // never a billboard over the head (round 7: those stacked into a wall of eyes)
            g = NewRoot("curse_mark");
            var cm = Held("ring", SM(RingM4, true, false, 1.1f), 1.25f, 40, Hold); cm.height = 0.9f; Add(g, cm);
            cm = Held("sign", SM(Tri1, true, false, 0.9f), 0.62f, -60, Hold, 0.1f); cm.height = 0.9f; Add(g, cm);
            SavePrefab(g, D, "curse_mark");

            ZoneSet("hex", hxDark, RingL5, 11.2f, Box6, 5.2f);
            Burst("burst_hex", RingL1, HxD, Ink);

            // ================= BLOOD
            dom = "Blood"; domC = bl;
            CastFlash("blood_cast", RingM3, Tri1);
            WardSet("blood", "burst_blood", 0.8f, RingM3, 3.0f, new[] { (1.15f, 0.9f, 0.3f, 45f, 1f), (0.5f, 1.0f, 0.2f, -32f, 0.7f) });

            // ================= IRON
            dom = "Iron"; domC = ir;
            CastFlash("iron_cast", RingM3, Box4);
            WardSet("iron", "ward_iron_end", 0f, Box3, 2.7f, new[] { (1.0f, 0.95f, 0.46f, -34f, 1f) });
            Burst("burst_iron", RingM3, new Color(0.4f, 0.14f, 0.0f), new Color(0.1f, 0.03f, 0.0f));
            Burst("burst", RingM3, new Color(0.4f, 0.14f, 0.0f), new Color(0.1f, 0.03f, 0.0f));

            // Sundering Verdict and Marshal's Muster: a shockwave mark struck along the aim (+Z), about 2 m at Core's scale 1.1
            g = NewRoot("crack");
            Add(g, new P { name = "mark", mat = SM(null, true, false, 1.3f, tCrack), mode = Mode.Decal, burst = 1, life = V(0.6f), size = V(2.2f), at = new Vector3(0, 0, 0.3f),
                sizeCurve = C(0, 0.35f, 0.15f, 1, 1, 1.05f), col = G(0, 1, 1, 1, 1, 0.5f, 1, 1, 1, 1, 1, 0, 1, 1, 1) });
            Add(g, Pulse(SM(null, true, false, 1.5f, tRing), 2.4f, 0.4f));
            Add(g, new P { name = "spokes", mat = SM(null, false, false, 1.5f, tStreak), mode = Mode.Stretch, burst = 4, shape = Shape.Cone, angle = 22f, radius = 0.2f, at = new Vector3(0, 0.25f, 0),
                speed = new Vector2(4f, 6.5f), drag = 4f, life = new Vector2(0.2f, 0.26f), size = V(0.07f), stretch = 8f, col = flash });
            SavePrefab(g, D, "crack");

            // Thorned: a small hit-back on an attacker. Fires often: two systems, two particles
            g = NewRoot("spark");
            Add(g, Stamp("cross", SM(Cross), 0.7f, 0.18f, 0, 0.5f));
            Add(g, Stamp("ring", SM(RingS), 0.45f, 0.22f, 240));
            SavePrefab(g, D, "spark");

            // Onslaught: the 4 m lunge leaves a streak and three gates along the move (+Z), gone in under 0.3 s
            g = NewRoot("dash");
            Add(g, new P { name = "streak", mat = Needle(new Color(0.4f, 0.14f, 0.0f)), mesh = mCross, mode = Mode.Mesh, burst = 1, life = V(0.26f), size3 = new Vector3(0.5f, 0.5f, 4.2f), at = new Vector3(0, 0, 1.9f),
                sizeZ = C(0, 0.3f, 0.35f, 1, 1, 1), sizeX = C(0, 1, 1, 0.3f), sizeY = C(0, 1, 1, 0.3f), col = GA(0, 1, 0.5f, 1, 1, 0) });
            Add(g, new P { name = "gates", mat = SM(RingM3), mesh = mRings3, mode = Mode.Mesh, burst = 1, life = V(0.28f), size3 = new Vector3(1.9f, 1.9f, 3.2f), at = new Vector3(0, 0, 2.2f),
                spin3 = new Vector3(0, 0, 200), col = GA(0, 0.9f, 0.4f, 0.9f, 1, 0) });
            SavePrefab(g, D, "dash");

            // ================= EMBER (Sundering's fissure): a burning seal held on the ground for 2.5 s. Core plays it through
            // ZoneFx at scale radius / 4 with no rotation, so it is round (radius 4 at scale 1) and times its own fade-out
            dom = "Ember"; domC = new Color(1f, 0.24f, 0.03f);
            g = NewRoot("fissure");
            Gradient burn = G(0, 1, 1, 0, 1, 0.1f, 1, 1.0f, 1, 1, 0.3f, 1, 0.6f, 1, 1, 0.5f, 1, 1.0f, 1, 1, 0.7f, 1, 0.6f, 1, 1, 0.88f, 1, 0.9f, 1, 1, 1, 0.2f, 0.7f, 1, 0);
            Add(g, new P { name = "seal", mat = SM(RingM3, true, true, 1.3f), mode = Mode.Decal, burst = 1, life = V(2.6f), size = V(11.6f), spin = V(25), col = burn });
            Add(g, new P { name = "runes", mat = SM(null, true, false, 1.5f, tRuneRing), mode = Mode.Decal, burst = 1, life = V(2.6f), size = V(7.6f), spin = V(-18), col = burn });
            Add(g, new P { name = "dark", mat = DarkGround(new Color(0.12f, 0.02f, 0.0f)), mode = Mode.Decal, burst = 1, life = V(2.6f), size = V(8.4f), col = GA(0, 0, 0.1f, 1, 0.85f, 1, 1, 0) });
            SavePrefab(g, D, "fissure");

            // ================= BONE
            dom = "Bone"; domC = bn;
            Color bnDeep = new(0.42f, 0.26f, 0.08f);
            CastFlash("bone_cast", RingS, Box4);
            g = NewRoot("missile_bone");   // five to nine fly at once: two systems, no wake
            Add(g, new P { name = "needle", mat = Needle(bnDeep), mesh = mCross, mode = Mode.Mesh, burst = 1, duration = 30, life = Life30, size3 = new Vector3(0.22f, 0.22f, 1.7f), at = new Vector3(0, 0, -0.3f), col = solid });
            Add(g, new P { name = "ring", mat = SM(Box4), mesh = mQuad, mode = Mode.Mesh, burst = 1, duration = 30, life = Life30, size = V(0.42f), spin3 = new Vector3(0, 0, 360), col = solid });
            SavePrefab(g, D, "missile_bone");

            g = NewRoot("bone_hit");
            Add(g, Stamp("stamp", SM(Box4), 1.0f, 0.36f, 140));
            Add(g, Stamp("cross", SM(Cross), 0.8f, 0.22f, 0, 0.45f));
            Add(g, Spokes(SM(null, false, false, 1.5f, tStreak), 4, 5.5f, 8f));
            SavePrefab(g, D, "bone_hit");

            // Grave Spikes, the Charnel Crown ring and the bone lord's leap: round 17 (owner: "we need actual spikes") replaced
            // the bone sign and streaks of light with solid bone spikes erupting from the ground; bone_burst, _t2, _t3 and
            // bone_chips are built in GMFxSpikes
            GMFxSpikes.BuildBursts();
            Lords();
            GMFxSpawn.BuildAll();   // round 18: spawn tells, the archers' aim line, the shrine circle
            GMFxWeapons.BuildAll();   // round 20: swing, impact and hit effects per weapon type
            GMFxLootBuild.BuildAll();   // round 21: the Warden's chest as loot
            GMFxPlaces.BuildAll();   // round 21: Core C's places on the field (urns, shrine spots, the altar, the Reliquary)
            GMFxPursuitBuild.BuildAll();   // round 23: the March's pursuers (wisp, enraged wisp)
            GMFxArenaBuild.BuildAll();   // round 26: the Arena's wave cue and the Wager marks
            GMFxRegentBuild.BuildAll();   // round 27: the Pale Regent's wards, swings and rune ring
            GMFxPortalBuild.BuildAll();   // round 29: the Arena's demon portal
            GMFxGroundBuild.BuildAll();   // round 31: the Hold's lit ground, ground_done, the gate (pale gold)
        }

        /// Lords of the Harrowmark (Cold Harrow test): designed for the high fixed camera (20 m, pitch 50, FOV 40).
        /// Bone ivory with a cold violet edge. Big shapes, thick lines, dark discs under them; nothing fills the screen with light.
        static void Lords()
        {
            const string D = "Sigil";
            Color ivory = new(1f, 0.86f, 0.52f), violet = new(0.5f, 0.36f, 1f), boneDeep = new(0.42f, 0.26f, 0.08f);
            GameObject g;
            Material Iv(string sprite, bool ground = false, bool wipe = false, float hdr = 1.3f, Texture tex = null) { dom = "Bone"; domC = ivory; return SM(sprite, ground, wipe, hdr, tex); }
            Material Vi(string sprite, bool ground = false, bool wipe = false, float hdr = 1.2f, Texture tex = null) { dom = "Lord"; domC = violet; return SM(sprite, ground, wipe, hdr, tex); }
            P Ground(string name, Material m, float size, float life, float spin, Gradient col, float height = 3f, float delay = 0, AnimationCurve curve = null)
                => new P { name = name, mat = m, mode = Mode.Decal, burst = 1, delay = delay, duration = Mathf.Max(1f, life), life = V(life), size = V(size), height = height, spin = V(spin), col = col, sizeCurve = curve };
            P Spikes(Material m, int burst, float rate, float dur, float delay, Shape shape, float radius, Vector2 up, float size, float stretch) => new P
            {
                name = "spikes", mat = m, mode = Mode.Stretch, burst = burst, rate = rate, duration = dur, delay = delay, shape = shape, radius = radius, thickness = 0.5f,
                vel = new Vector3(0, (up.x + up.y) * 0.5f, 0), life = new Vector2(0.28f, 0.4f), size = V(size), stretch = stretch, col = flash,
            };

            // 1. the horde dissolves before the duel: per skeleton, at its feet. Two systems, five particles, no ground sampling
            g = NewRoot("horde_recede");
            var st = Stamp("collapse", Iv(RingS), 1.0f, 0.32f, 240); st.sizeCurve = C(0, 1, 1, 0.1f); st.at = new Vector3(0, 1f, 0); st.col = GA(0, 0.9f, 0.7f, 0.9f, 1, 0); Add(g, st);
            Add(g, new P { name = "motes", mat = Iv(null, false, false, 1.3f, tRunes), burst = 4, shape = Shape.Sphere, radius = 0.35f, at = new Vector3(0, 0.9f, 0), life = new Vector2(0.45f, 0.7f),
                size = new Vector2(0.2f, 0.3f), vel = new Vector3(0, 1.6f, 0), sheet = new Vector2Int(4, 1), sizeCurve = C(0, 1, 1, 0.4f), col = GA(0, 1, 0.4f, 1, 1, 0) });
            SavePrefab(g, D, "horde_recede");

            // 2. the duel arena: 14 m radius, painted on the ground; a pulse runs out to the rim as the ring draws itself
            Gradient draw = GS(L(30), G(0, 1, 1, 0, 1, 0.8f, 1, 1, 1, 1, 30, 1, 1, 1, 1));
            g = NewRoot("duel_ring");
            Add(g, Ground("ring", Iv(RingL5, true, true, 1.1f), 39.4f, 30, 2, draw, 4f));
            Add(g, Ground("edge", Vi(null, true, false, 1.2f, tRing), 32.6f, 30, 0, GS(L(30), GA(0, 0, 0.8f, 0, 1.1f, 1, 30, 1)), 4f));
            Add(g, Ground("runes", Iv(null, true, false, 1.0f, tRuneRing), 34f, 30, -1.5f, GS(L(30), GA(0, 0, 0.9f, 0, 1.3f, 0.7f, 30, 0.7f)), 4f));
            Add(g, Ground("flourish", Vi(null, true, false, 1.4f, tRing), 32.6f, 0.8f, 0, GA(0, 1, 0.7f, 1, 1, 0), 4f, 0, C(0, 0.05f, 1, 1)));
            SavePrefab(g, D, "duel_ring");
            g = NewRoot("duel_ring_end");
            Add(g, Ground("ring", Iv(RingL5, true, true, 1.1f), 39.4f, 0.7f, 40, GA(0, 1, 0.5f, 1, 1, 0), 4f, 0, C(0, 1, 1, 1.06f)));
            Add(g, Ground("edge", Vi(null, true, false, 1.2f, tRing), 32.6f, 0.7f, 0, GA(0, 1, 1, 0), 4f, 0, C(0, 1, 1, 0.7f)));
            SavePrefab(g, D, "duel_ring_end");

            // 3. the Lord of Cold Harrow's Sigil in the player's hand: a bone storm, 9 m radius, about 1.7 s
            g = NewRoot("lord_bone_cast");   // at the hero, chest height
            Add(g, Stamp("ring", Iv(RingL1), 2.2f, 0.4f, 160));
            Add(g, Stamp("sign", Iv(Box4), 1.3f, 0.34f, -220));
            Add(g, Ground("ground", Vi(Box6, true, false, 1.2f), 5f, 0.45f, 120, GA(0, 1, 0.5f, 1, 1, 0), 3f, 0, C(0, 0.3f, 0.3f, 1, 1, 1.1f)));
            SavePrefab(g, D, "lord_bone_cast");

            g = NewRoot("lord_bone");        // at the hero's feet
            dom = "Bone"; domC = ivory;
            Add(g, Ground("dark", DarkGround(new Color(0.07f, 0.03f, 0.12f)), 19.5f, 1.7f, 0, GA(0, 0, 0.12f, 1, 0.75f, 1, 1, 0)));
            Add(g, Ground("seal", Iv(RingL5, true, true, 1.2f), 25.4f, 1.7f, 30, G(0, 1, 1, 0, 1, 0.18f, 1, 1, 1, 1, 0.7f, 1, 1, 1, 1, 1, 1, 1, 1, 0)));
            Add(g, Ground("inner", Iv(Box6, true, false, 1.0f), 12.5f, 1.6f, -45, GA(0, 0, 0.15f, 1, 0.7f, 1, 1, 0), 3f, 0.08f));
            Add(g, Ground("edge", Vi(null, true, false, 1.3f, tRing), 20.6f, 1.6f, 0, GA(0, 0, 0.2f, 1, 0.7f, 1, 1, 0), 3f, 0.1f));
            for (int i = 0; i < 3; i++) Add(g, Ground("wave", Iv(null, true, false, 1.5f, tRing), 20f, 0.55f, 0, GA(0, 1, 0.6f, 0.9f, 1, 0), 3f, 0.05f + i * 0.3f, C(0, 0.08f, 1, 1)));
            // the storm itself: shards of bone light standing up all over the ring, in three bands
            var sp = Spikes(Iv(null, false, false, 1.4f, tStreak), 0, 42, 1.0f, 0.1f, Shape.Circle, 8.6f, new Vector2(8f, 12f), 0.2f, 12f); sp.shapeEuler = new Vector3(90, 0, 0); sp.thickness = 0.75f; Add(g, sp);
            Add(g, Stamp("stamp", Iv(RingL1), 4.5f, 0.5f, 90));
            SavePrefab(g, D, "lord_bone");

            // 4. the lord's own special: one lane along +Z from the lord, 12 m long and 1.4 m wide. A violet tell for 0.7 s,
            //    then the strike (Core applies the damage 0.7 s after spawning it)
            g = NewRoot("lord_spikes");
            Add(g, new P { name = "tell", mat = Vi(null, true, false, 1.3f, tLane), mode = Mode.Decal, burst = 1, life = V(0.78f), size = V(12f), height = 3f, at = new Vector3(0, 0, 6f),
                col = G(0, 1, 0.6f, 1, 0, 0.25f, 1, 0.8f, 1, 0.9f, 0.5f, 1, 0.6f, 1, 0.9f, 0.85f, 1, 1.3f, 1, 1, 1, 1, 1, 1, 0) });
            Add(g, new P { name = "strike", mat = Iv(null, true, false, 1.6f, tLane), mode = Mode.Decal, burst = 1, delay = 0.7f, life = V(0.4f), size = V(12f), height = 3f, at = new Vector3(0, 0, 6f), col = GA(0, 1, 0.4f, 1, 1, 0) });
            GMFxSpikes.LaneSpikes(g);   // round 17: solid bone spikes along the lane instead of streaks of light
            SavePrefab(g, D, "lord_spikes");

            // 5. the lord dies and his Sigil passes to the hero: it rises from him, flies (Core moves it like a missile), is taken
            g = NewRoot("lord_sigil_drop");   // at the lord's feet
            Add(g, Ground("ground", Iv(RingL5, true, true, 1.2f), 9f, 1.3f, 50, G(0, 1, 1, 0, 1, 0.25f, 1, 1, 1, 1, 0.7f, 1, 1, 1, 1, 1, 1, 1, 1, 0)));
            Add(g, Ground("dark", DarkGround(new Color(0.07f, 0.03f, 0.12f)), 7f, 1.3f, 0, GA(0, 0, 0.15f, 1, 0.7f, 1, 1, 0)));
            Add(g, new P { name = "sigil", mat = Iv(Box6), burst = 1, life = V(1.2f), size = V(2.4f), at = new Vector3(0, 0.6f, 0), vel = new Vector3(0, 2.2f, 0), spin = V(70), sizeCurve = C(0, 0.2f, 0.25f, 1, 1, 0.7f), col = GA(0, 0, 0.15f, 1, 0.85f, 1, 1, 0) });
            Add(g, new P { name = "halo", mat = Vi(RingL1), burst = 1, life = V(1.2f), size = V(3.4f), at = new Vector3(0, 0.6f, 0), vel = new Vector3(0, 2.2f, 0), spin = V(-50), sizeCurve = C(0, 0.2f, 0.25f, 1, 1, 0.7f), col = GA(0, 0, 0.15f, 1, 0.85f, 1, 1, 0) });
            SavePrefab(g, D, "lord_sigil_drop");

            g = NewRoot("lord_sigil_orb");    // travels; +Z forward
            Add(g, new P { name = "sigil", mat = Iv(Box6), burst = 1, duration = 30, life = Life30, size = V(1.5f), spin = V(160), col = solid });
            Add(g, new P { name = "halo", mat = Vi(RingL1), burst = 1, duration = 30, life = Life30, size = V(2.1f), spin = V(-110), col = solid });
            Add(g, new P { name = "wake", mat = Iv(null, false, false, 1.3f, tRunes), rate = 14, loop = true, duration = 5, world = true, life = V(0.6f), size = V(0.5f), sheet = new Vector2Int(4, 1), sizeCurve = C(0, 1, 1, 0.5f), col = GA(0, 1, 0.4f, 1, 1, 0) });
            SavePrefab(g, D, "lord_sigil_orb");

            g = NewRoot("lord_sigil_take");   // at the hero, chest height
            st = Stamp("sigil", Iv(Box6), 2.6f, 0.5f, 200); st.sizeCurve = C(0, 1, 0.6f, 0.5f, 1, 0.1f); Add(g, st);
            st = Stamp("halo", Vi(RingL1), 3.6f, 0.5f, -160); st.sizeCurve = C(0, 1, 0.6f, 0.5f, 1, 0.1f); Add(g, st);
            Add(g, Pulse(Iv(null, true, false, 1.5f, tRing), 9f, 0.6f, 3f, -1.1f));
            SavePrefab(g, D, "lord_sigil_take");
            Ranks();
        }

        /// A copy of an already built Sigil prefab to add systems to (rank tiers stack: _t3 is _t2 plus more).
        static GameObject From(string key, string newName)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Sigil/FX_Sigil_" + key + ".prefab");
            var g = (GameObject)Object.Instantiate(src); g.name = newName; return g;
        }

        /// Round 15: an ability's level must show in its effect. Radius and count are Core's (scale, number spawned);
        /// what a level adds in STRUCTURE is here, as tier prefabs: <key> (levels 1-2), <key>_t2 (levels 3-4), <key>_t3 (level 5),
        /// <key>_evo (evolved). A tier adds rings, signs, bands or spikes (a denser core), never just brightness.
        static void Ranks()
        {
            const string D = "Sigil";
            GameObject g;
            P WBand(float y, float r, float h, float spin) => new P { name = "band", mat = SM(null, false, false, 1.5f, tRuneBand), mesh = mBand, mode = Mode.Mesh, burst = 1, duration = 30, life = Life30,
                size3 = new Vector3(r, h, r), at = new Vector3(0, y, 0), spin3 = new Vector3(0, spin, 0), sizeX = CS(30, 0, 1.6f, 0.25f, 1, 30, 1), sizeZ = CS(30, 0, 1.6f, 0.25f, 1, 30, 1),
                sizeY = CS(30, 0, 0.2f, 0.25f, 1, 30, 1), col = Hold };
            P Quick(string name, Material m, float size, float life, float spin, float delay = 0) => new P { name = name, mat = m, mode = Mode.Decal, burst = 1, delay = delay, life = V(life), size = V(size),
                spin = V(spin), sizeCurve = C(0, 0.4f, 0.2f, 1, 1, 1.08f), col = GA(0, 1, 0.5f, 1, 1, 0) };
            P Up(Material m, int n, float radius, Vector2 speed, float stretch) => new P { name = "spikes", mat = m, mode = Mode.Stretch, burst = n, shape = Shape.Cone, angle = 16f, radius = radius,
                euler = new Vector3(-90, 0, 0), speed = speed, drag = 5f, life = new Vector2(0.28f, 0.36f), size = V(0.1f), stretch = stretch, col = flash };

            // ---- Rime Lance: more rings threaded on the needle, then a sign at the head; Winter's Spear adds a pale outer spear
            dom = "Frost"; domC = new Color(0.3f, 0.78f, 1f);
            g = From("missile_frost", "missile_frost_t2");
            Add(g, new P { name = "rings2", mat = SM(RingS), mesh = mRings3, mode = Mode.Mesh, burst = 1, duration = 30, life = Life30, size3 = Vector3.one * 1.25f, at = new Vector3(0, 0, -1.3f), spin3 = new Vector3(0, 0, -260), col = solid });
            SavePrefab(g, D, "missile_frost_t2");
            g = From("missile_frost_t2", "missile_frost_t3");
            Add(g, new P { name = "sign", mat = SM(Tri3), mesh = mQuad, mode = Mode.Mesh, burst = 1, duration = 30, life = Life30, size = V(0.8f), at = new Vector3(0, 0, 0.95f), spin3 = new Vector3(0, 0, 220), col = solid });
            Add(g, new P { name = "wake2", mat = SM(Tri3), mesh = mQuad, mode = Mode.Mesh, rate = 8, loop = true, duration = 5, world = true, life = V(0.4f), size = V(0.5f), at = new Vector3(0, 0, -0.9f),
                sizeCurve = C(0, 0.7f, 1, 1.4f), spin3 = new Vector3(0, 0, -160), col = GA(0, 0.85f, 1, 0) });
            SavePrefab(g, D, "missile_frost_t3");
            g = From("missile_frost_t3", "missile_frost_evo");
            dom = "FrostEvo"; domC = new Color(0.82f, 0.95f, 1f);
            Add(g, new P { name = "spear", mat = Needle(new Color(0.1f, 0.4f, 0.9f)), mesh = mCross, mode = Mode.Mesh, burst = 1, duration = 30, life = Life30, size3 = new Vector3(0.5f, 0.5f, 3.8f), at = new Vector3(0, 0, -0.6f), col = solid, fudge = 1 });
            Add(g, new P { name = "halo", mat = SM(RingM2), mesh = mQuad, mode = Mode.Mesh, burst = 1, duration = 30, life = Life30, size = V(1.5f), at = new Vector3(0, 0, 0.3f), spin3 = new Vector3(0, 0, -140), col = solid });
            SavePrefab(g, D, "missile_frost_evo");

            // ---- zones: a second inner ring, then a second rune ring and a rim line (scale still carries the radius)
            foreach (var (k, c, inner2) in new[] { ("frost", new Color(0.3f, 0.78f, 1f), RingM2), ("hex", new Color(0.62f, 0.24f, 1f), RingM4) })
            {
                dom = k == "frost" ? "Frost" : "Hex"; domC = c;
                g = From("zone_" + k, "zone_" + k + "_t2");
                Add(g, Held("inner2", SM(inner2, true, true, 0.9f), 4.4f, 18, Draw, 0.2f));
                SavePrefab(g, D, "zone_" + k + "_t2");
                g = From("zone_" + k + "_t2", "zone_" + k + "_t3");
                Add(g, Held("runes2", SM(null, true, false, 1.3f, tRuneRing), 5.8f, -8, Hold, 0.3f));
                Add(g, Held("rim", SM(null, true, false, 1.2f, tRing), 9.5f, 0, Hold, 0.35f));
                SavePrefab(g, D, "zone_" + k + "_t3");
            }

            // ---- Witchmark: more halos round the dark core, then a sign
            dom = "Hex"; domC = new Color(0.62f, 0.24f, 1f);
            g = From("missile_hex", "missile_hex_t2");
            Add(g, new P { name = "halo2", mat = SM(RingM2), burst = 1, duration = 30, life = Life30, size = V(1.15f), spin = V(-160), col = solid });
            SavePrefab(g, D, "missile_hex_t2");
            g = From("missile_hex_t2", "missile_hex_t3");
            Add(g, new P { name = "sign", mat = SM(Tri1), burst = 1, duration = 30, life = Life30, size = V(1.5f), spin = V(300), col = solid });
            SavePrefab(g, D, "missile_hex_t3");

            // ---- Crimson Aegis: a band per tier (2, 3, 4) and a second ground ring
            dom = "Blood"; domC = new Color(0.95f, 0.07f, 0.06f);
            g = From("ward_blood", "ward_blood_t2"); Add(g, WBand(1.65f, 0.8f, 0.22f, 60)); SavePrefab(g, D, "ward_blood_t2");
            g = From("ward_blood_t2", "ward_blood_t3"); Add(g, WBand(0.85f, 1.12f, 0.16f, -50)); Add(g, Held("ground2", SM(RingS, true, false, 1.3f), 1.9f, -40, Hold, 0.15f)); SavePrefab(g, D, "ward_blood_t3");

            // ---- Red Harvest (round 15: the old crimson arc pair was "a bad visual effect"). A thorn ring sweeps round the hero
            //      on the ground while a rune band whips out; radius 4 at scale 1, so scale = radius / 4. Origin: the hero's feet
            for (int t = 1; t <= 3; t++)
            {
                string key = t == 1 ? "harvest" : "harvest_t" + t;
                g = NewRoot(key);
                Add(g, new P { name = "dark", mat = DarkGround(new Color(0.14f, 0.0f, 0.02f)), mode = Mode.Decal, burst = 1, life = V(0.6f), size = V(8.6f), col = GA(0, 0, 0.15f, 1, 0.6f, 1, 1, 0) });
                Add(g, new P { name = "sweep", mat = SM(RingL3, true, true, 0.95f), mode = Mode.Decal, burst = 1, life = V(0.6f), size = V(10f), spin = V(200),
                    col = G(0, 1, 1, 0, 1, 0.3f, 1, 1.2f, 1, 1, 0.65f, 1, 1, 1, 1, 1, 0.2f, 1, 1, 0) });
                Add(g, new P { name = "scythe", mat = SM(null, false, false, 1.5f, tRuneBand), mesh = mBand, mode = Mode.Mesh, burst = 1, life = V(0.5f), size3 = new Vector3(3.7f, 0.34f, 3.7f), at = new Vector3(0, 1f, 0),
                    spin3 = new Vector3(0, 620, 0), sizeX = C(0, 0.3f, 0.35f, 1, 1, 1.06f), sizeZ = C(0, 0.3f, 0.35f, 1, 1, 1.06f), sizeY = C(0, 1, 0.6f, 1, 1, 0.3f), col = GA(0, 1, 0.55f, 1, 1, 0) });
                var sp = Spokes(SM(null, false, false, 1.5f, tStreak), 8 + 2 * t, 11f, 10f); sp.at = new Vector3(0, 0.9f, 0); sp.shapeEuler = new Vector3(90, 0, 0); sp.radius = 1.2f; Add(g, sp);
                if (t >= 2) Add(g, new P { name = "sweep2", mat = SM(RingM3, true, true, 1.0f), mode = Mode.Decal, burst = 1, delay = 0.05f, life = V(0.55f), size = V(5.6f), spin = V(-260),
                    col = G(0, 1, 1, 0, 1, 0.3f, 1, 1, 1, 1, 0.65f, 1, 1, 1, 1, 1, 0.2f, 1, 1, 0) });
                if (t >= 3)
                {
                    Add(g, new P { name = "runes", mat = SM(null, true, false, 1.4f, tRuneRing), mode = Mode.Decal, burst = 1, delay = 0.1f, life = V(0.5f), size = V(9.4f), spin = V(120), col = GA(0, 0, 0.2f, 1, 0.6f, 1, 1, 0) });
                    Add(g, new P { name = "scythe2", mat = SM(null, false, false, 1.5f, tRuneBand), mesh = mBand, mode = Mode.Mesh, burst = 1, delay = 0.06f, life = V(0.45f), size3 = new Vector3(2.4f, 0.22f, 2.4f), at = new Vector3(0, 0.5f, 0),
                        spin3 = new Vector3(0, -700, 0), sizeX = C(0, 0.3f, 0.35f, 1, 1, 1.06f), sizeZ = C(0, 0.3f, 0.35f, 1, 1, 1.06f), col = GA(0, 1, 0.55f, 1, 1, 0) });
                }
                SavePrefab(g, D, key);
            }

            // ---- Bulwark: the second charge (level 4) is a second band
            dom = "Iron"; domC = new Color(1f, 0.44f, 0.07f);
            g = From("ward_iron", "ward_iron_t2"); Add(g, WBand(1.6f, 0.82f, 0.3f, 40)); SavePrefab(g, D, "ward_iron_t2");
            // ---- Marshal's Cleave: the level-3 shockwave is `crack`; Sundering Verdict gets a longer, double-struck one with a pale-gold core
            g = From("crack", "crack_evo");
            Add(g, Pulse(SM(null, true, false, 1.5f, tRing), 3.6f, 0.5f));
            Add(g, Up(SM(null, false, false, 1.5f, tStreak), 6, 0.6f, new Vector2(4f, 7f), 11f));
            dom = "IronEvo"; domC = new Color(1f, 0.78f, 0.36f);
            Add(g, new P { name = "mark2", mat = SM(null, true, false, 1.3f, tCrack), mode = Mode.Decal, burst = 1, delay = 0.06f, life = V(0.6f), size = V(3.1f), at = new Vector3(0, 0, 0.6f),
                sizeCurve = C(0, 0.35f, 0.15f, 1, 1, 1.05f), col = G(0, 1, 1, 1, 1, 0.5f, 1, 1, 1, 1, 1, 0, 1, 1, 1) });
            SavePrefab(g, D, "crack_evo");

            // ---- Grave Spikes tiers (bone_burst_t2, _t3): round 17, built with the base key in GMFxSpikes.BuildBursts

            // ---- sword combo, second swing: a thrust. A straight narrow streak along +Z in the combo's steel, toned like the
            //      approved arcs at -10%; about 2.4 m at scale 1 (1.8 m at the combo's 0.765)
            Color steel = new Color(0.85f, 0.82f, 0.72f) * 0.9f;
            var mThrust = Sprite("Sigil_Steel_Thrust", tStreak, steel * 0.45f, steel, Color.Lerp(steel, Color.white, 0.5f) * 1.15f, 0.25f, 0.06f, 0.2f, 0.12f, 0.5f, 0.2f);
            var mTip = Sprite("Sigil_Steel_Tip", tRadial, steel * 0.45f, steel, Color.Lerp(steel, Color.white, 0.5f) * 1.15f, 0.2f, 0.1f, 0.4f, 0.2f, 0.6f, 0.3f);
            g = NewRoot("sword_thrust");
            Add(g, new P { name = "streak", mat = mThrust, mesh = mCross, mode = Mode.Mesh, burst = 1, life = V(0.18f), size3 = new Vector3(0.32f, 0.32f, 2.4f), at = new Vector3(0, 0, 1.1f),
                sizeZ = C(0, 0.25f, 0.4f, 1, 1, 1), sizeX = C(0, 1, 0.5f, 1, 1, 0.25f), sizeY = C(0, 1, 0.5f, 1, 1, 0.25f), col = GA(0, 1, 0.5f, 1, 1, 0) });
            Add(g, new P { name = "tip", mat = mTip, burst = 1, delay = 0.05f, life = V(0.1f), size = V(0.5f), at = new Vector3(0, 0, 2.2f), sizeCurve = C(0, 0.5f, 1, 1.2f), col = GA(0, 0.9f, 1, 0) });
            SavePrefab(g, D, "sword_thrust");
        }

        // ================================================================== C. BRUSHWORK: spells are painted

        static Material Paint(string name, string tex, Color edge, Color mid, Color core, float noise = 0.25f, float alpha = 1f, float offset = 0f, float midAt = 0.1f, float coreAt = 0.42f, float cut = 0.12f)
            => Sprite(name, Tex(AI + tex), edge, mid, core, 1f, cut, 0.025f, midAt, coreAt, 0.02f, noise, 1.3f, false, offset, alpha);
        static Material PaintT(string name, Texture tex, Color edge, Color mid, Color core, float noise = 0.25f, float midAt = 0.1f, float coreAt = 0.42f, float cut = 0.12f)
            => Sprite(name, tex, edge, mid, core, 1f, cut, 0.025f, midAt, coreAt, 0.02f, noise, 1.3f);

        static void Brushwork()
        {
            const string D = "Brushwork";
            Color frE = new(0.02f, 0.14f, 0.5f), frM = new(0.16f, 0.62f, 1f), frC = new Color(0.82f, 0.97f, 1f) * 1.25f;
            Color hxE = Ink, hxM = new(0.5f, 0.15f, 0.92f), hxC = new Color(0.86f, 0.58f, 1f) * 1.15f;
            Color blE = new(0.1f, 0.0f, 0.015f), blM = new(0.5f, 0.015f, 0.03f), blC = new(0.88f, 0.07f, 0.05f);

            var frStar = Paint("Brush_Frost_Star", "Shapes/Impact41.png", frE, frM, frC, 0.1f);
            var frSpikes = Paint("Brush_Frost_Spikes", "Shapes/ImpactToon.png", frE, frM, frC, 0.1f);
            var frPuff = Paint("Brush_Frost_Puff", "Shapes/Smoke17.png", frE, frM, frC, 0.3f, 1, 0, 0.12f, 0.5f, 0.2f);
            var frStreak = PaintT("Brush_Frost_Streak", tStreak, frE, frM, frC, 0.35f, 0.1f, 0.36f, 0.1f);

            var hxBlob = Paint("Brush_Hex_Blob", "Shapes/Splash10.png", hxE, hxM, hxC, 0.15f, 1, 0, 0.14f, 0.6f, 0.25f);
            var hxSplat = Paint("Brush_Hex_Splat", "Shapes/Splash27.png", hxE, hxM, hxC, 0.15f, 1, 0, 0.1f, 0.45f, 0.1f);
            var hxSpiral = Paint("Brush_Hex_Spiral", "Shapes/Spiral3.png", hxE, hxM, hxC, 0.15f, 1, 0, 0.12f, 0.5f, 0.1f);
            var hxVortex = Paint("Brush_Hex_Vortex", "Shapes/Spiral3.png", hxE, hxM * 0.8f, hxM * 1.2f, 0.3f, 0.72f, -1f, 0.1f, 0.42f, 0.07f);
            var hxFlame = Paint("Brush_Hex_Flame", "Shapes/Fire14.png", hxE, hxM, hxC, 0.2f, 1, 0, 0.12f, 0.5f, 0.1f);
            var hxRipple = Paint("Brush_Hex_Ripple", "Shapes/Circle14.png", hxE, hxM, hxC, 0.2f, 1, -1f, 0.1f, 0.5f, 0.1f);
            var hxStreak = PaintT("Brush_Hex_Streak", tStreak, hxE, hxM, hxC, 0.35f, 0.1f, 0.4f, 0.1f);

            var blBand = PaintT("Brush_Blood_Ribbon", tBrushBand, blE, blM, blC, 0.3f, 0.1f, 0.45f, 0.12f);
            var blBlob = Paint("Brush_Blood_Blob", "Shapes/Splash10.png", blE, blM, blC, 0.15f, 1, 0, 0.14f, 0.6f, 0.25f);
            var blSplat = Paint("Brush_Blood_Splat", "Shapes/Splash27.png", blE, blM, blC, 0.15f, 1, 0, 0.1f, 0.45f, 0.1f);

            Gradient eat = GE(0, 1, 0.3f, 1, 1, 0);
            Gradient eatFast = GE(0, 1, 1, 0);
            Gradient holdE = GS(L(30), GE(0, 0, 0.3f, 1, 30, 1));
            P Puffs(Material m, int burst, float rate, float r, Vector2 speed, Vector2 size, bool world, float grav = 0f, int tiles = 2) => new P
            {
                name = "puffs", mat = m, burst = burst, rate = rate, loop = rate > 0, duration = rate > 0 ? 5f : 1f, shape = Shape.Sphere, radius = r, speed = speed, life = new Vector2(0.32f, 0.5f), size = size,
                world = world, gravity = grav, drag = 2.5f, rot = new Vector2(0, 360), sheet = new Vector2Int(tiles, tiles), sizeCurve = C(0, 0.7f, 0.25f, 1, 1, 1.15f), col = eat,
            };

            // --- Rime Lance
            var g = NewRoot("lance_cast");
            Add(g, new P { name = "star", mat = frStar, burst = 1, life = new Vector2(0.18f, 0.18f), size = new Vector2(0.85f, 0.85f), rot = new Vector2(0, 360), sizeCurve = C(0, 0.5f, 0.4f, 1.1f, 1, 1), col = eatFast });
            Add(g, Puffs(frPuff, 4, 0, 0.08f, new Vector2(0.8f, 1.8f), new Vector2(0.22f, 0.36f), false));
            SavePrefab(g, D, "lance_cast");

            g = NewRoot("missile_frost");
            Add(g, new P { name = "streak", mat = frStreak, mesh = mCross, mode = Mode.Mesh, burst = 1, duration = 30, life = new Vector2(30, 30), size3 = new Vector3(0.7f, 0.7f, 3.2f), at = new Vector3(0, 0, -0.8f), col = GA(0, 1, 1, 1) });
            var pf = Puffs(frPuff, 0, 22, 0.05f, new Vector2(0.1f, 0.5f), new Vector2(0.26f, 0.44f), true); pf.at = new Vector3(0, 0, -0.9f); Add(g, pf);
            SavePrefab(g, D, "missile_frost");

            g = NewRoot("frost_hit");
            Add(g, new P { name = "spikes", mat = frSpikes, mode = Mode.Upright, burst = 1, life = new Vector2(0.42f, 0.42f), size3 = new Vector3(1.4f, 2.4f, 1f), pivot = new Vector3(0, 0.3f, 0),
                sizeY = C(0, 0.35f, 0.18f, 1.08f, 0.3f, 1, 1, 1), sizeX = C(0, 0.8f, 0.2f, 1, 1, 1), col = GE(0, 1, 0.5f, 1, 1, 0) });
            Add(g, new P { name = "star", mat = frStar, burst = 1, life = new Vector2(0.16f, 0.16f), size = new Vector2(2.1f, 2.1f), rot = new Vector2(0, 360), sizeCurve = C(0, 0.5f, 0.4f, 1.1f, 1, 1), col = eatFast, fudge = -1 });
            Add(g, Puffs(frPuff, 6, 0, 0.15f, new Vector2(2f, 4f), new Vector2(0.28f, 0.46f), false));
            SavePrefab(g, D, "frost_hit");

            // --- Witchmark
            g = NewRoot("hex_cast");
            Add(g, new P { name = "swirl", mat = hxSpiral, burst = 1, life = new Vector2(0.26f, 0.26f), size = new Vector2(0.75f, 0.75f), rot = new Vector2(0, 360), spin = new Vector2(500, 500), sizeCurve = C(0, 0.4f, 0.4f, 1, 1, 1.1f), col = eatFast });
            Add(g, Puffs(hxBlob, 4, 0, 0.08f, new Vector2(0.8f, 1.8f), new Vector2(0.14f, 0.24f), false, 2f));
            SavePrefab(g, D, "hex_cast");

            g = NewRoot("missile_hex");
            Add(g, new P { name = "tail", mat = hxStreak, mesh = mCross, mode = Mode.Mesh, burst = 1, duration = 30, life = new Vector2(30, 30), size3 = new Vector3(0.6f, 0.6f, 1.9f), at = new Vector3(0, 0, -0.6f), col = GA(0, 1, 1, 1) });
            Add(g, new P { name = "head", mat = hxSpiral, burst = 1, duration = 30, life = new Vector2(30, 30), size = new Vector2(0.85f, 0.85f), spin = new Vector2(540, 540), col = GA(0, 1, 1, 1) });
            pf = Puffs(hxBlob, 0, 18, 0.05f, new Vector2(0.1f, 0.5f), new Vector2(0.16f, 0.3f), true, 1.2f); pf.at = new Vector3(0, 0, -0.5f); pf.drag = 0; Add(g, pf);
            SavePrefab(g, D, "missile_hex");

            g = NewRoot("curse_hit");
            Add(g, new P { name = "splat", mat = hxSplat, burst = 1, life = new Vector2(0.4f, 0.4f), size = new Vector2(2.5f, 2.5f), rot = new Vector2(0, 360), sizeCurve = C(0, 0.4f, 0.25f, 1, 1, 1.1f), col = GE(0, 1, 0.35f, 1, 1, 0) });
            Add(g, Puffs(hxBlob, 6, 0, 0.12f, new Vector2(2f, 4f), new Vector2(0.14f, 0.26f), false, 5f));
            SavePrefab(g, D, "curse_hit");

            g = NewRoot("curse_mark");
            Add(g, new P { name = "swirl", mat = hxSpiral, burst = 1, duration = 30, life = new Vector2(30, 30), size = new Vector2(1.0f, 1.0f), at = new Vector3(0, 2.0f, 0), spin = new Vector2(-150, -150), col = holdE });
            Add(g, new P { name = "drips", mat = hxBlob, rate = 3.5f, loop = true, duration = 5, delay = 0.2f, shape = Shape.Sphere, radius = 0.12f, at = new Vector3(0, 1.95f, 0), life = new Vector2(0.5f, 0.6f), size = new Vector2(0.09f, 0.14f),
                gravity = 1.6f, sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360), col = GE(0, 1, 0.5f, 1, 1, 0) });
            SavePrefab(g, D, "curse_mark");

            // --- Grave Circle
            g = NewRoot("zone_hex");
            Add(g, new P { name = "vortex", mat = hxVortex, mode = Mode.Flat, burst = 1, duration = 30, life = new Vector2(30, 30), size = new Vector2(11.6f, 11.6f), at = new Vector3(0, 0.05f, 0), spin = new Vector2(28, 28),
                col = GS(L(30), GE(0, 0, 0.45f, 1, 30, 1)) });
            Add(g, new P { name = "flames", mat = hxFlame, mode = Mode.Upright, rate = 15, loop = true, duration = 5, delay = 0.15f, shape = Shape.Circle, radius = 3.95f, thickness = 0.04f, shapeEuler = new Vector3(90, 0, 0),
                life = new Vector2(0.6f, 0.85f), size = new Vector2(0.55f, 0.9f), pivot = new Vector3(0, 0.4f, 0), vel = new Vector3(0, 0.5f, 0), sizeCurve = C(0, 0.5f, 0.25f, 1, 1, 0.9f), col = GE(0, 1, 0.35f, 1, 1, 0) });
            SavePrefab(g, D, "zone_hex");

            g = NewRoot("zone_hex_tick");
            Add(g, new P { name = "ripple", mat = hxRipple, mode = Mode.Flat, burst = 1, life = new Vector2(0.5f, 0.5f), size = new Vector2(10.6f, 10.6f), at = new Vector3(0, 0.07f, 0), rot = new Vector2(0, 360),
                sizeCurve = C(0, 0.15f, 1, 1), col = GE(0, 1, 0.4f, 1, 1, 0) });
            Add(g, new P { name = "flames", mat = hxFlame, mode = Mode.Upright, burst = 5, shape = Shape.Circle, radius = 3.2f, shapeEuler = new Vector3(90, 0, 0), life = new Vector2(0.45f, 0.55f), size = new Vector2(0.9f, 1.3f),
                pivot = new Vector3(0, 0.4f, 0), vel = new Vector3(0, 0.8f, 0), sizeCurve = C(0, 0.4f, 0.25f, 1, 1, 0.9f), col = GE(0, 1, 0.3f, 1, 1, 0) });
            SavePrefab(g, D, "zone_hex_tick");

            g = NewRoot("zone_hex_end");
            Add(g, new P { name = "vortex", mat = hxVortex, mode = Mode.Flat, burst = 1, life = new Vector2(0.5f, 0.5f), size = new Vector2(11.6f, 11.6f), at = new Vector3(0, 0.05f, 0), spin = new Vector2(320, 320),
                sizeCurve = C(0, 1, 1, 0.55f), col = GE(0, 1, 1, 0) });
            Add(g, new P { name = "flames", mat = hxFlame, mode = Mode.Upright, burst = 14, spread = true, shape = Shape.Circle, radius = 3.95f, thickness = 0, shapeEuler = new Vector3(90, 0, 0), life = new Vector2(0.4f, 0.5f),
                size = new Vector2(0.9f, 1.3f), pivot = new Vector3(0, 0.4f, 0), vel = new Vector3(0, 1.6f, 0), sizeCurve = C(0, 0.6f, 0.3f, 1, 1, 1), col = GE(0, 1, 0.2f, 1, 1, 0) });
            SavePrefab(g, D, "zone_hex_end");

            // --- Crimson Aegis: two tilted ribbons of blood circling the hero
            g = NewRoot("ward_blood");
            Add(g, new P { name = "ribbon", mat = blBand, mesh = mBand2, mode = Mode.Mesh, burst = 1, duration = 30, life = new Vector2(30, 30), size3 = new Vector3(0.95f, 0.46f, 0.95f), at = new Vector3(0, 1.1f, 0),
                rot3 = true, rotA = new Vector3(14, 0, 0), rotB = new Vector3(14, 0, 0), spin3 = new Vector3(0, 150, 0), col = holdE });
            Add(g, new P { name = "ribbon_low", mat = blBand, mesh = mBand2, mode = Mode.Mesh, burst = 1, delay = 0.08f, duration = 30, life = new Vector2(30, 30), size3 = new Vector3(1.05f, 0.38f, 1.05f), at = new Vector3(0, 0.6f, 0),
                rot3 = true, rotA = new Vector3(-12, 90, 0), rotB = new Vector3(-12, 90, 0), spin3 = new Vector3(0, -110, 0), col = holdE });
            Add(g, new P { name = "drops", mat = blBlob, rate = 7, loop = true, duration = 5, delay = 0.2f, shape = Shape.Circle, radius = 0.95f, thickness = 0.1f, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.4f, 0),
                life = new Vector2(0.6f, 0.8f), size = new Vector2(0.1f, 0.17f), vel = new Vector3(0, 1.1f, 0), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360), col = GE(0, 1, 0.5f, 1, 1, 0) });
            SavePrefab(g, D, "ward_blood");

            g = NewRoot("burst_blood");
            Add(g, new P { name = "splat", mat = blSplat, burst = 1, life = new Vector2(0.36f, 0.36f), size = new Vector2(3.2f, 3.2f), at = new Vector3(0, 0.2f, 0), rot = new Vector2(0, 360), sizeCurve = C(0, 0.45f, 0.3f, 1, 1, 1.1f), col = GE(0, 1, 0.3f, 1, 1, 0) });
            pf = Puffs(blBlob, 12, 0, 0.6f, new Vector2(2.5f, 5f), new Vector2(0.28f, 0.5f), false, 6f); pf.drag = 0; pf.at = new Vector3(0, 0.2f, 0); Add(g, pf);
            SavePrefab(g, D, "burst_blood");

            // --- frozen enemy: painted rime at the feet
            g = NewRoot("frozen_snap");
            Add(g, new P { name = "star", mat = frStar, burst = 1, life = new Vector2(0.16f, 0.16f), size = new Vector2(1.5f, 1.5f), at = new Vector3(0, 1f, 0), rot = new Vector2(0, 360), sizeCurve = C(0, 0.5f, 0.4f, 1.1f, 1, 1), col = eatFast });
            pf = Puffs(frPuff, 5, 0, 0.3f, new Vector2(1f, 2.2f), new Vector2(0.26f, 0.42f), false); pf.at = new Vector3(0, 0.9f, 0); Add(g, pf);
            SavePrefab(g, D, "frozen_snap");
            g = NewRoot("frozen_crust");
            Add(g, new P { name = "spikes", mat = frSpikes, mode = Mode.Upright, burst = 2, shape = Shape.Circle, radius = 0.12f, shapeEuler = new Vector3(90, 0, 0), duration = 30, life = new Vector2(30, 30),
                size = new Vector2(0.85f, 1.1f), size3 = new Vector3(0.8f, 1.15f, 1f), pivot = new Vector3(0, 0.3f, 0), sizeY = CS(30, 0, 0.2f, 0.12f, 1.1f, 0.2f, 1, 30, 1), col = GS(L(30), GE(0, 1, 30, 1)) });
            Add(g, new P { name = "rime", mat = frPuff, burst = 5, shape = Shape.Circle, radius = 0.38f, thickness = 0.3f, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.14f, 0), duration = 30, life = new Vector2(30, 30),
                size = new Vector2(0.34f, 0.5f), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360), sizeCurve = CS(30, 0, 0.2f, 0.15f, 1, 30, 1), col = GS(L(30), GE(0, 1, 30, 1)) });
            SavePrefab(g, D, "frozen_crust");
            FrostSkin("FrostSkin_Brushwork", new Color(0.8f, 0.96f, 1f, 0.9f), new Color(0.3f, 0.7f, 1f, 1f), 0.9f, 5f, 0.3f, 0f, new Color(0.35f, 0.78f, 1.1f, 0.8f), 0.8f, 0.02f);
        }
    }
}
