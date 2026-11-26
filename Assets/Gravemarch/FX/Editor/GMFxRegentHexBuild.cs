using UnityEditor;
using UnityEngine;
using static Gravemarch.FXEditor.GMFxKit;

namespace Gravemarch.FXEditor
{
    /// Round 30 (brief r30_round sections 2 and 3): the Pale Regent's Hex and Bone sword and his spells. Hex violet (blue of
    /// the enrage magenta) and bone ivory only. Owned textures: All In 1 VFX Toolkit Fire12, our own masks; the shards and the
    /// bolt reuse the hero's Marrow Shards and Witchmark prefabs. Sigil/ prefabs:
    ///   regent_blade        the flame on his sword (instantiated by GMFxRegent.SwordFlame, not pooled; local +Z = blade)
    ///   regent_spikes       a 12 m bone-spike line along +Z: violet tell 1.0 s, then the spikes
    ///   regent_marrow_tell  the ivory fan on the ground for the 0.6 s wind-up (7 spokes, 50 degrees, 10 m)
    ///   regent_marrow_hand  bone light gathering at his casting hand (0.6 s, then a flash)
    ///   regent_witchbolt    a violet bolt (its own: the hero's Witchmark read pink here), with a violet ring on the ground under it
    ///   regent_hexed        the Hexed mark: a violet sigil over the head and a ring at the feet (held)
    ///   regent_circle       the 5 m Grave Circle: 1.2 s tell, 4 s zone, fade
    /// Built from GMFxRegentBuild.BuildAll. Run alone: Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxRegentHexBuild.BuildOnly
    public static class GMFxRegentHexBuild
    {
        static Vector2 V(float a) => new(a, a);
        static readonly Color Dk = GMFxRegentBuild.VDk, Mid = GMFxRegentBuild.VMid, Hot = GMFxRegentBuild.VCore;
        static readonly Color BDk = new(0.22f, 0.16f, 0.09f), BMid = new(0.93f, 0.85f, 0.68f), BHot = new(1f, 0.97f, 0.9f);   // bone ivory

        public static void BuildOnly()
        {
            foreach (var f in new[] { "Textures", "Materials", "Sigil" }) Folder(f);
            BuildAll();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[GMFxRegentHexBuild] done");
        }

        static Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/" + n + ".asset");
        static Material Vi(string n, Texture t, float hdr = 1.2f, float opaque = 0f, bool ground = false, bool wipe = false, float alpha = 1f)
            => Sprite("RegentHex_" + n, t, Dk, Mid * hdr, Hot * hdr, opaque, 0.08f, 0.22f, 0.08f, 0.55f, 0.2f, 0f, 1f, wipe, 0, alpha, ground);
        static Material Deep(string n, Texture t, float hdr = 1.3f, bool ground = false, float alpha = 1f)
            => Sprite("RegentHex_" + n, t, Dk, Mid * hdr, Mid * (hdr * 1.25f), ground ? 0.5f : 0f, 0.08f, 0.22f, 0.05f, 0.8f, 0.2f, 0f, 1f, false, 0, alpha, ground);
        static Material Iv(string n, Texture t, float hdr = 1.2f, float opaque = 0f, bool ground = false, bool wipe = false, float alpha = 1f)
            => Sprite("RegentBone_" + n, t, BDk, BMid * hdr, BHot * hdr, opaque, 0.08f, 0.22f, 0.08f, 0.55f, 0.2f, 0f, 1f, wipe, 0, alpha, ground);

        public static void BuildAll()
        {
            if (!noiseTex) noiseTex = T("T_Noise");
            Blade(); Spikes(); Marrow(); Witchbolt(); Hexed(); Circle();
        }

        // ------------------------------------------------------------------ the sword

        static void Blade()
        {
            var fire = Tex(AI + "Shapes/Fire12.png"); var tRadial = T("T_Radial");
            var mFlame = Sprite("RegentHex_BladeFlame", fire, Dk, Mid * 1.4f, Hot * 1.5f, 0.15f, 0.12f, 0.3f, 0.12f, 0.5f, 0.25f, 0.35f, 1.4f);
            var mGlow = Vi("BladeGlow", tRadial, 1.2f, 0f, false, false, 0.7f);
            var mSpark = Vi("BladeSpark", tRadial, 1.5f);
            var mDust = Iv("BladeDust", tRadial, 1.3f);
            var edge = new Vector3(0, 90, 0);   // the Edge shape runs along local X; turned to run along +Z (the blade); radius set at runtime
            var g = NewRoot("regent_blade");
            Add(g, new P { name = "glow", mat = mGlow, loop = true, duration = 2f, rate = 90f, shape = Shape.Edge, radius = 0.6f, shapeEuler = edge, speed = V(0f),
                life = new Vector2(0.14f, 0.22f), size = new Vector2(0.55f, 0.75f), col = GA(0, 0, 0.3f, 1, 1, 0), max = 30, fudge = -0.3f });
            Add(g, new P { name = "flame", mat = mFlame, loop = true, duration = 2f, rate = 120f, shape = Shape.Edge, radius = 0.6f, shapeEuler = edge, world = true, speed = new Vector2(0.1f, 0.3f),
                gravity = -0.7f, life = new Vector2(0.35f, 0.55f), size = new Vector2(0.38f, 0.62f), sheet = new Vector2Int(2, 2), rot = new Vector2(-15, 15),
                sizeCurve = C(0, 0.5f, 0.3f, 1f, 1, 0.25f), col = G(0, 1, 1, 1, 0, 0.12f, 1, 1, 1, 0.95f, 0.6f, 0.85f, 1, 1, 0.7f, 1, 0.3f, 1, 1, 0), max = 80, fudge = -0.3f });
            Add(g, new P { name = "sparks", mat = mSpark, loop = true, duration = 2f, rate = 16f, shape = Shape.Edge, radius = 0.6f, shapeEuler = edge, world = true, speed = new Vector2(0.2f, 0.5f),
                gravity = -0.5f, drag = 0.8f, life = new Vector2(0.5f, 0.9f), size = new Vector2(0.03f, 0.05f), col = GA(0, 1, 0.6f, 1, 1, 0), max = 12 });
            // bone: ivory dust and a few chips drifting off the edge and falling slowly
            Add(g, new P { name = "bone_dust", mat = mDust, loop = true, duration = 2f, rate = 26f, shape = Shape.Edge, radius = 0.6f, shapeEuler = edge, world = true, speed = new Vector2(0.15f, 0.5f),
                gravity = 0.12f, drag = 1.2f, life = new Vector2(0.9f, 1.5f), size = new Vector2(0.04f, 0.08f), col = GA(0, 0, 0.1f, 1, 0.7f, 0.8f, 1, 0), max = 30 });
            Add(g, new P { name = "bone_chips", mat = mDust, mode = Mode.Stretch, stretch = 2.5f, loop = true, duration = 2f, rate = 6f, shape = Shape.Edge, radius = 0.6f, shapeEuler = edge, world = true,
                speed = new Vector2(0.4f, 1f), gravity = 0.6f, life = new Vector2(0.5f, 0.8f), size = new Vector2(0.05f, 0.08f), col = GA(0, 1, 0.7f, 1, 1, 0), max = 8 });
            SavePrefab(g, "Sigil", "regent_blade");
        }

        // ------------------------------------------------------------------ Bone: the Grave Spikes line

        static void Spikes()
        {
            const float Tell = 1.0f;
            var tLane = T("T_Lane");
            var g = NewRoot("regent_spikes");
            // violet tell along the whole line, brightening to the strike; then an ivory flash as the spikes erupt
            Add(g, new P { name = "tell", mat = Vi("SpikeTell", tLane, 1.3f, 0.5f, true), mode = Mode.Decal, burst = 1, life = V(Tell + 0.08f), size = V(12f), height = 3f, at = new Vector3(0, 0, 6f),
                col = G(0, 1, 0.6f, 1, 0, 0.3f, 1, 0.8f, 1, 0.9f, 0.7f, 1, 0.9f, 1, 0.95f, 0.95f, 1, 1.3f, 1, 1, 1, 1, 1, 1, 0) });
            Add(g, new P { name = "strike", mat = Iv("SpikeStrike", tLane, 1.6f, 0.4f, true), mode = Mode.Decal, burst = 1, delay = Tell, life = V(0.4f), size = V(12f), height = 3f, at = new Vector3(0, 0, 6f),
                col = GA(0, 1, 0.4f, 1, 1, 0) });
            GMFxSpikes.LaneSpikes(g);   // the Lord's solid bone spikes along a 12 m lane (they rise at 0.7 s): moved to the 1.0 s strike
            foreach (var p in g.GetComponentsInChildren<ParticleSystem>(true))
            {
                if (p.name == "tell" || p.name == "strike") continue;
                var m = p.main; m.startDelay = m.startDelay.constant + (Tell - 0.7f);
            }
            // round 30b (Core A: the spikes read brown-orange on the Pale Keep): the Lord's spikes use the lit Bone shader, so the
            // Keep's warm lights coloured them. The Regent's are unlit bone ivory (Facet: camera-relative flat tones, no scene light)
            var ivory = Facet("RegentBone_SpikeIvory", new Color(1f, 0.96f, 0.86f), new Color(0.93f, 0.85f, 0.68f), new Color(0.62f, 0.54f, 0.40f), new Color(1f, 0.95f, 0.85f) * 0.35f, 3f);
            foreach (var r in g.GetComponentsInChildren<ParticleSystemRenderer>(true))
                if (r.sharedMaterial && r.sharedMaterial.shader.name == "Gravemarch/FX/Bone") r.sharedMaterial = ivory;
            SavePrefab(g, "Sigil", "regent_spikes");
        }

        // ------------------------------------------------------------------ Bone: the Marrow volley's wind-up

        static void Marrow()
        {
            const float W = 0.6f, R = 10f, Half = 25f;
            // the fan, in decal UV (u = x, v = z, centre 0.5): seven spokes in a 50 degree fan out to R, a faint fill, an arc
            var tFan = MakeTex("T_RegentFan", 512, 512, (u, v) =>
            {
                float x = (u - 0.5f) * 2f, y = (v - 0.5f) * 2f, r = Mathf.Sqrt(x * x + y * y);
                if (r < 0.03f || r > 1f || y <= 0f) return 0f;
                float a = Mathf.Atan2(x, y) * Mathf.Rad2Deg;
                if (Mathf.Abs(a) > Half + 2f) return 0f;
                float best = 0f;
                for (int i = 0; i < 7; i++)
                {
                    float ai = -Half + i * (2f * Half / 6f);
                    float dist = Mathf.Abs(Mathf.Sin((a - ai) * Mathf.Deg2Rad)) * r * R;   // metres off the spoke
                    best = Mathf.Max(best, Mathf.Clamp01(1f - dist / 0.16f));
                }
                float fill = 0.1f * Mathf.Clamp01((Half + 2f - Mathf.Abs(a)) / 2f);
                float arc = Mathf.Clamp01(1f - Mathf.Abs(r - 0.96f) * R / 0.12f) * Mathf.Clamp01((Half + 2f - Mathf.Abs(a)) / 2f);
                float fade = Mathf.Clamp01((1f - r) * 12f) * Mathf.Clamp01(r * 8f);
                return Mathf.Max(Mathf.Max(best * 0.95f, arc), fill) * Mathf.Max(fade, arc);
            });
            var g = NewRoot("regent_marrow_tell");   // at his feet, +Z = the aim
            Add(g, new P { name = "fan", mat = Iv("MarrowFan", tFan, 1.1f, 0f, true, true, 0.7f), mode = Mode.Decal, burst = 1, life = V(W + 0.15f), size = V(2f * R), height = 3f,
                col = G(0, 1, 0.7f, 0, 0.9f, 0.35f, 1, 0.9f, 1, 1, W, 1, 1.4f, 1, 1, W + 0.15f, 1, 1, 1, 0) });
            SavePrefab(g, "Sigil", "regent_marrow_tell");

            var tRadial = T("T_Radial");
            var h = NewRoot("regent_marrow_hand");
            Add(h, new P { name = "gather", mat = Iv("MarrowMote", tRadial, 1.5f), burst = 0, rate = 30f, duration = W, shape = Shape.Sphere, radius = 0.7f, thickness = 0.1f, speed = V(-1.1f),
                life = V(0.5f), size = new Vector2(0.04f, 0.07f), col = GA(0, 0, 0.3f, 1, 1, 0.6f), max = 20 });
            var mCore = Iv("MarrowCore", tRadial, 1.3f);
            Add(h, new P { name = "core", mat = mCore, burst = 1, life = V(W), size = V(0.55f), sizeCurve = C(0, 0.1f, 1, 1f), col = GA(0, 0, 0.6f, 0.9f, 1, 1) });
            Add(h, new P { name = "flash", mat = mCore, burst = 1, delay = W, life = V(0.18f), size = V(1.1f), sizeCurve = C(0, 0.6f, 1, 1.2f), col = GA(0, 1, 1, 0) });
            SavePrefab(h, "Sigil", "regent_marrow_hand");
        }

        // ------------------------------------------------------------------ Hex: the Witchmark bolt

        static void Witchbolt()
        {
            var tRadial = T("T_Radial");
            var g = NewRoot("regent_witchbolt");   // +Z forward; Core moves it
            Add(g, new P { name = "core", mat = Vi("BoltCore", tRadial, 1.4f), burst = 1, duration = 1f, life = V(30f), size = V(0.7f), col = GS(L(30f), GA(0, 0, 0.1f, 1, 30f, 1)), fudge = -1f });
            Add(g, new P { name = "glow", mat = Deep("BoltGlow", tRadial, 1.0f, false, 0.6f), burst = 1, duration = 1f, life = V(30f), size = V(1.6f), col = GS(L(30f), GA(0, 0, 0.1f, 1, 30f, 1)) });
            Add(g, new P { name = "halo", mat = Deep("BoltHalo", T("T_Ring"), 1.5f), burst = 1, duration = 1f, life = V(30f), size = V(1.1f), spin = V(260f), col = GS(L(30f), GA(0, 0, 0.1f, 1, 30f, 1)) });
            Add(g, new P { name = "runes", mat = Deep("BoltRunes", T("T_Runes"), 1.5f), rate = 12f, loop = true, duration = 5f, world = true, life = V(0.6f), size = V(0.26f), sheet = new Vector2Int(4, 1),
                sizeCurve = C(0, 1, 1, 0.5f), col = GA(0, 1, 0.4f, 1, 1, 0), vel = new Vector3(0, 0.3f, 0), max = 10 });
            Add(g, new P { name = "trail", mat = Vi("BoltTrail", tRadial, 1.2f), rate = 40f, loop = true, duration = 5f, world = true, life = new Vector2(0.25f, 0.4f), size = new Vector2(0.3f, 0.45f),
                sizeCurve = C(0, 1, 1, 0.1f), col = GA(0, 0.8f, 1, 0), max = 20 });
            // a violet ring on the ground under the bolt (the box reaches down from its flight height), so its path reads from above
            Add(g, new P { name = "shadow", mat = Deep("BoltShadow", T("T_Ring"), 1.3f, true), mode = Mode.Decal, burst = 1, duration = 1f, life = V(30f), size = V(1.6f), height = 4.5f, spin = V(90f),
                col = GS(L(30f), GA(0, 0, 0.2f, 0.9f, 30f, 0.9f)) });
            SavePrefab(g, "Sigil", "regent_witchbolt");
        }

        // ------------------------------------------------------------------ Hexed: over the hero's head

        static void Hexed()
        {
            const float H = 30f;
            var g = NewRoot("regent_hexed");   // follows the hero's feet
            var pop = CS(H, 0, 1.6f, 0.2f, 1f, H, 1f);
            Add(g, new P { name = "halo", mat = Deep("HexedHalo", T("T_Ring"), 1.5f), burst = 1, duration = 1f, life = V(H), size = V(0.95f), at = new Vector3(0, 2.55f, 0), spin = V(120f), sizeCurve = pop,
                col = GS(L(H), GA(0, 0, 0.15f, 1, H, 1)) });
            Add(g, new P { name = "sigil", mat = Deep("HexedSigil", T("T_Runes"), 1.6f), burst = 1, duration = 1f, life = V(H), size = V(0.5f), at = new Vector3(0, 2.55f, 0), sheet = new Vector2Int(4, 1), sizeCurve = pop,
                col = GS(L(H), GA(0, 0, 0.15f, 1, H, 1)), fudge = -0.5f });
            Add(g, new P { name = "ring", mat = Deep("HexedRing", T("T_Ring"), 1.3f, true), mode = Mode.Decal, burst = 1, duration = 1f, life = V(H), size = V(1.5f), height = 1.2f, spin = V(-40f),
                col = GS(L(H), GA(0, 0, 0.2f, 0.9f, H, 0.9f)) });
            Add(g, new P { name = "motes", mat = Vi("HexedMote", T("T_Radial"), 1.4f), loop = true, duration = 2f, rate = 6f, shape = Shape.Circle, radius = 0.55f, thickness = 0.1f, shapeEuler = new Vector3(90, 0, 0),
                at = new Vector3(0, 0.2f, 0), speed = V(0f), vel = new Vector3(0, 1.1f, 0), life = new Vector2(0.8f, 1.2f), size = new Vector2(0.04f, 0.07f), col = GA(0, 0, 0.2f, 1, 1, 0), max = 10 });
            SavePrefab(g, "Sigil", "regent_hexed");
        }

        // ------------------------------------------------------------------ Hex: the Grave Circle

        static void Circle()
        {
            const float T0 = 1.2f, Z = 4f, F = 0.5f, Life = T0 + Z + F;
            float S = 10f / 0.923f;   // 5 m radius: the shrine rim texture's rim sits at 0.923
            var g = NewRoot("regent_circle");
            var mDark = Sprite("RegentHex_CircleDark", T("T_Radial"), Dk, Dk, Dk, 1f, 0f, 0.3f, 0.2f, 0.6f, 0.2f, 0, 1, false, 0, 0.5f, true);
            Add(g, new P { name = "dark", mat = mDark, mode = Mode.Decal, burst = 1, life = V(Life), size = V(S), height = 2f, col = GS(L(Life), GA(0, 0, 0.3f, 1, T0 + Z, 1, Life, 0)) });
            Add(g, new P { name = "rim", mat = Vi("CircleRim", T("T_ShrineRing"), 1.3f, 0.6f, true, true), mode = Mode.Decal, burst = 1, life = V(Life), size = V(S), height = 2f, rot = V(180f),
                col = GS(L(Life), G(0, 1, 0.8f, 0, 1, 0.5f, 1, 1, 1, 1, T0, 1, 1.5f, 1, 1, T0 + 0.3f, 1, 1.05f, 1, 1, T0 + Z, 1, 1, 1, 1, Life, 1, 1, 1, 0)) });
            Add(g, new P { name = "runes", mat = Vi("CircleRunes", T("T_ShrineRunes"), 1.2f, 0.6f, true), mode = Mode.Decal, burst = 1, life = V(Life), size = V(S * 0.95f), height = 2f, spin = V(18f),
                col = GS(L(Life), G(0, 0.3f, 0.5f, 1, 0, 0.6f, 1, 0.9f, 1, 0.85f, T0, 1, 1.6f, 1, 1, T0 + 0.4f, 1, 1, 1, 0.9f, T0 + Z, 1, 1, 1, 0.9f, Life, 1, 1, 1, 0)) });
            // the strike at 1.2 s: a shock across the circle; then violet motes rise from it while it lasts
            Add(g, new P { name = "strike", mat = Vi("CircleShock", T("T_ShockRing"), 1.5f, 0.4f, true), mode = Mode.Decal, burst = 1, delay = T0, life = V(0.5f), size = V(S * 1.02f), height = 2f,
                sizeCurve = C(0, 0.3f, 1, 1f), col = GA(0, 1, 1, 0) });
            Add(g, new P { name = "fill", mat = Vi("CircleFill", T("T_Radial"), 0.8f, 0f, true, false, 0.28f), mode = Mode.Decal, burst = 1, delay = T0, duration = 1f, life = V(Z + F), size = V(S * 0.95f), height = 2f,
                col = GS(L(Z + F), GA(0, 0, 0.15f, 0.8f, 1.2f, 0.55f, 2.4f, 0.8f, 3.6f, 0.55f, Z, 0.7f, Z + F, 0)) });
            Add(g, new P { name = "motes", mat = Vi("CircleMote", T("T_Radial"), 1.4f), delay = T0, duration = Z, rate = 22f, shape = Shape.Circle, radius = 4.8f, thickness = 1f, shapeEuler = new Vector3(90, 0, 0),
                at = new Vector3(0, 0.1f, 0), speed = V(0f), vel = new Vector3(0, 1.4f, 0), life = new Vector2(0.8f, 1.2f), size = new Vector2(0.05f, 0.09f), col = GA(0, 0, 0.2f, 1, 1, 0), max = 30 });
            SavePrefab(g, "Sigil", "regent_circle");
        }
    }
}
