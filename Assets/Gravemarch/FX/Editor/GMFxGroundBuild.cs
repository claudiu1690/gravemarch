using UnityEditor;
using UnityEngine;
using static Gravemarch.FXEditor.GMFxKit;

namespace Gravemarch.FXEditor
{
    /// Round 31 (spec r31_rounds_spec.md section 6): the Hold's lit ground in pale gold. Played through GMFxGround (FX/Runtime).
    ///   ground_lit         held ring on the ground, authored at 6 m radius (GMFxGround scales it): draws itself round in 0.7 s
    ///   ground_lit_column  held soft column of light, 12 m: rises out of the ground in 0.6 s (main ground only)
    ///   ground_done        the column sinks into the ground in 0.6 s, a gold flash at its foot, motes thrown up
    ///   ground_column_out  the column sinks, no flash (a ground that stops being main, or goes dark)
    ///   ground_ring_out    the ring flares and fades, 0.8 s
    ///   gate_lit / gate_lit_out   gold light standing on one gatepost (held) / its fade
    ///   gate_open          dust along a 4 m gate line, 2 s (GMFxGround scales it to the gate's width)
    /// Pale gold about HDR (1.0, 0.85, 0.45), its core pushed toward white so it holds against Gallows Heath's amber sunset.
    /// Never red, never magenta. Owned textures only: our generated masks, All In 1 VFX Toolkit Smoke17. No lights.
    /// At most 20 particles alive per ground (ring 2 + 8 motes, column 3 + 6 motes = 19).
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxGroundBuild.BuildOnly
    public static class GMFxGroundBuild
    {
        static Vector2 V(float a) => new(a, a);
        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        /// The palette (sRGB): dark amber edge, pale gold body, near-white core.
        public static readonly Color Edge = new(0.42f, 0.30f, 0.10f), Mid = new(1.0f, 0.85f, 0.45f), Pale = new(1.0f, 0.92f, 0.66f), Core = new(1.0f, 0.97f, 0.86f);
        const float R = 6f, RingLine = 0.92f, Hold = 900f, H = 12f;

        public static void BuildOnly()
        {
            foreach (var f in new[] { "Textures", "Materials", "Sigil" }) Folder(f);
            BuildAll();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[GMFxGroundBuild] done");
        }

        public static void BuildAll()
        {
            if (!noiseTex) noiseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_Noise.asset");
            var tRadial = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_Radial.asset");
            var smoke = Tex(AI + "Shapes/Smoke17.png");

            // the ring: a crisp line at 0.92 of the half size, a soft glow either side of it, a ring of 24 short ticks just inside,
            // and a faint haze rising toward the line (so the ground inside reads as lit, not only its edge)
            var tRing = MakeTex("T_GroundRing", 1024, 1024, (u, v) =>
            {
                float x = u - 0.5f, y = v - 0.5f, d = Mathf.Sqrt(x * x + y * y) * 2f, a = Mathf.Atan2(y, x) / 6.2831853f + 0.5f;
                float line = Mathf.Clamp01(1f - Mathf.Abs(d - RingLine) / 0.022f);
                float glow = 0.42f * Mathf.Exp(-Mathf.Abs(d - RingLine) / 0.03f);
                float tick = (Mathf.Repeat(a * 24f, 1f) < 0.18f ? 1f : 0f) * Mathf.Clamp01(1f - Mathf.Abs(d - 0.85f) / 0.014f) * 0.75f;
                float haze = d < RingLine ? 0.16f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, RingLine, d)) : 0f;
                return Mathf.Max(Mathf.Max(line, glow), Mathf.Max(tick, haze));
            });
            // the column: soft across (a gaussian), brightest low down and thinning to nothing at the top, soft at its foot
            var tCol = MakeTex("T_GroundColumn", 128, 512, (u, v) =>
                Mathf.Exp(-Mathf.Pow((u - 0.5f) / 0.2f, 2f)) * Mathf.Pow(1f - v, 0.9f) * Mathf.Clamp01(v * 30f));

            var mRing = Sprite("Ground_Ring", tRing, Mid * 0.8f, Mid * 1.2f, Core * 1.5f, 0f, 0.02f, 0.75f, 0.2f, 0.55f, 0.15f, 0f, 1f, true, 0, 1f, true);
            var mGlow = Sprite("Ground_Glow", tRadial, Mid * 0.5f, Mid * 0.8f, Core, 0f, 0.02f, 0.9f, 0.3f, 0.75f, 0.2f, 0, 1, false, 0, 0.3f, true);
            var mCol = Sprite("Ground_Column", tCol, Mid * 0.7f, Pale * 1.1f, Core * 1.3f, 0f, 0.02f, 0.35f, 0.12f, 0.55f, 0.25f, 0, 1, false, 0, 0.8f);
            var mCore = Sprite("Ground_ColumnCore", tCol, Pale * 0.7f, Core * 1.2f, Core * 1.6f, 0f, 0.05f, 0.3f, 0.1f, 0.45f, 0.2f, 0, 1, false, 0, 0.9f);
            var mMote = Sprite("Ground_Mote", tRadial, Edge, Mid * 1.4f, Core * 1.6f, 0f, 0.3f, 0.25f, 0.1f, 0.45f, 0.1f);
            var mDust = Sprite("Gate_Dust", smoke, Hex("6A5638"), Hex("B89C70"), Hex("E8D4A8"), 1f, 0.05f, 0.3f, 0.12f, 0.55f, 0.2f, 0.2f, 1.3f, false, 0, 0.85f);

            float ringSize = 2f * R / RingLine;
            Vector3 colAt = new(0, H * 0.5f, 0);

            // ---------------------------------------------------------------- ground_lit: the ring (held)
            var g = NewRoot("ground_lit");
            // G rows: time, erosion, brightness, wipe, opacity. The wipe draws the ring round in 0.7 s, with a bright start.
            Add(g, new P { name = "ring", mat = mRing, mode = Mode.Decal, burst = 1, duration = 1f, life = V(Hold), size = V(ringSize), height = 4f, spin = V(3f),
                col = GS(L(Hold), G(0, 1, 1.8f, 0, 1, 0.7f, 1, 1.6f, 1, 1, 1.4f, 1, 1f, 1, 1, Hold, 1, 1f, 1, 1)) });
            Add(g, new P { name = "glow", mat = mGlow, mode = Mode.Decal, burst = 1, duration = 1f, life = V(Hold), size = V(ringSize * 1.02f), height = 4f,
                col = GS(L(Hold), GA(0, 0, 0.8f, 0.5f, Hold, 0.5f)) });
            Add(g, new P { name = "motes", mat = mMote, loop = true, duration = 4f, rate = 3.2f, delay = 0.4f, shape = Shape.Circle, radius = R, thickness = 0.02f, shapeEuler = new Vector3(90, 0, 0),
                at = new Vector3(0, 0.15f, 0), speed = V(0f), vel = new Vector3(0, 1.1f, 0), life = new Vector2(1.8f, 2.4f), size = new Vector2(0.07f, 0.12f),
                sizeCurve = C(0, 0.5f, 0.3f, 1, 1, 0.4f), col = GA(0, 0, 0.2f, 1, 0.7f, 0.7f, 1, 0), max = 8 });
            SavePrefab(g, "Sigil", "ground_lit");

            // ---------------------------------------------------------------- ground_lit_column: the main ground's column (held)
            g = NewRoot("ground_lit_column");
            // the rise: a copy of the column comes up out of the ground (12 m in 0.6 s), then the held column takes over
            Add(g, new P { name = "rise", mat = mCol, mode = Mode.Upright, burst = 1, life = V(0.62f), size = V(1f), size3 = new Vector3(1.5f, H, 1f), at = colAt - new Vector3(0, H, 0),
                speed = V(0f), vel = new Vector3(0, H / 0.6f, 0), col = GA(0, 0.6f, 0.5f, 1, 0.9f, 1, 1, 0) });
            Add(g, new P { name = "column", mat = mCol, mode = Mode.Upright, burst = 1, duration = 1f, delay = 0.55f, life = V(Hold), size = V(1f), size3 = new Vector3(1.5f, H, 1f), at = colAt,
                col = GS(L(Hold), G(0, 1, 1, 1, 0, 0.1f, 1, 1, 1, 1, 2.5f, 1, 0.85f, 1, 1, 4.5f, 1, 1, 1, 1, Hold, 1, 1, 1, 1)) });
            Add(g, new P { name = "core", mat = mCore, mode = Mode.Upright, burst = 1, duration = 1f, delay = 0.55f, life = V(Hold), size = V(1f), size3 = new Vector3(0.32f, H * 0.92f, 1f), at = colAt - new Vector3(0, H * 0.04f, 0),
                col = GS(L(Hold), GA(0, 0, 0.15f, 1, Hold, 1)) });
            Add(g, new P { name = "foot", mat = mGlow, mode = Mode.Decal, burst = 1, duration = 1f, delay = 0.3f, life = V(Hold), size = V(4f), height = 4f,
                col = GS(L(Hold), GA(0, 0, 0.5f, 0.9f, Hold, 0.9f)) });
            Add(g, new P { name = "motes", mat = mMote, loop = true, duration = 3f, rate = 2f, delay = 0.6f, shape = Shape.Circle, radius = 0.35f, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.3f, 0),
                speed = V(0f), vel = new Vector3(0, 3.4f, 0), life = new Vector2(2.4f, 3f), size = new Vector2(0.09f, 0.15f), col = GA(0, 0, 0.1f, 1, 0.75f, 0.8f, 1, 0), max = 6 });
            SavePrefab(g, "Sigil", "ground_lit_column");

            // ---------------------------------------------------------------- ground_done / ground_column_out: the column sinks (0.6 s)
            void Sink(string key, bool flash)
            {
                var k = NewRoot(key);
                // moving down 12 m in 0.6 s: the ground hides what has gone under it, so the column sinks into its foot
                Add(k, new P { name = "column", mat = mCol, mode = Mode.Upright, burst = 1, life = V(0.6f), size = V(1f), size3 = new Vector3(1.5f, H, 1f), at = colAt,
                    speed = V(0f), vel = new Vector3(0, -H / 0.6f, 0), col = flash ? G(0, 1, 1.6f, 1, 1, 0.6f, 1, 1.2f, 1, 1) : GA(0, 1, 0.6f, 0.8f, 1, 0.2f) });
                Add(k, new P { name = "core", mat = mCore, mode = Mode.Upright, burst = 1, life = V(0.6f), size = V(1f), size3 = new Vector3(0.32f, H * 0.92f, 1f), at = colAt - new Vector3(0, H * 0.04f, 0),
                    speed = V(0f), vel = new Vector3(0, -H / 0.6f, 0), col = GA(0, 1, 0.6f, 0.8f, 1, 0) });
                Add(k, new P { name = "foot", mat = mGlow, mode = Mode.Decal, burst = 1, life = V(flash ? 1.1f : 0.7f), size = V(4f), height = 4f,
                    sizeCurve = flash ? C(0, 1f, 0.55f, 1.8f, 1, 2.2f) : null, col = flash ? G(0, 1, 1, 1, 0.9f, 0.5f, 1, 2.2f, 1, 1, 1, 1, 1, 1, 0) : GA(0, 0.9f, 1, 0) });
                if (flash)
                    Add(k, new P { name = "motes", mat = mMote, burst = 12, delay = 0.5f, shape = Shape.Circle, radius = 0.8f, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.2f, 0),
                        speed = new Vector2(0.5f, 1.6f), vel = new Vector3(0, 2.6f, 0), drag = 0.6f, life = new Vector2(0.8f, 1.2f), size = new Vector2(0.08f, 0.14f), col = GA(0, 1, 0.6f, 1, 1, 0) });
                SavePrefab(k, "Sigil", key);
            }
            Sink("ground_done", true);
            Sink("ground_column_out", false);

            // ---------------------------------------------------------------- ground_ring_out: the ring flares and fades (0.8 s)
            g = NewRoot("ground_ring_out");
            Add(g, new P { name = "ring", mat = mRing, mode = Mode.Decal, burst = 1, life = V(0.8f), size = V(ringSize), height = 4f, sizeCurve = C(0, 1f, 1, 0.94f),
                col = G(0, 1, 1.5f, 1, 1, 0.5f, 0.75f, 1, 1, 0.8f, 1, 0.2f, 0.8f, 1, 0) });
            Add(g, new P { name = "glow", mat = mGlow, mode = Mode.Decal, burst = 1, life = V(0.6f), size = V(ringSize * 1.02f), height = 4f, col = GA(0, 0.5f, 1, 0) });
            SavePrefab(g, "Sigil", "ground_ring_out");

            // ---------------------------------------------------------------- gate_lit: pale gold standing on one gatepost (held)
            const float PostH = 4.2f;
            g = NewRoot("gate_lit");
            Add(g, new P { name = "light", mat = mCol, mode = Mode.Upright, burst = 1, duration = 1f, life = V(Hold), size = V(1f), size3 = new Vector3(1.6f, PostH, 1f), at = new Vector3(0, PostH * 0.5f, 0),
                col = GS(L(Hold), GA(0, 0, 0.6f, 1, Hold, 1)) });
            Add(g, new P { name = "core", mat = mCore, mode = Mode.Upright, burst = 1, duration = 1f, life = V(Hold), size = V(1f), size3 = new Vector3(0.28f, PostH * 0.9f, 1f), at = new Vector3(0, PostH * 0.45f, 0),
                col = GS(L(Hold), GA(0, 0, 0.6f, 1, Hold, 1)) });
            Add(g, new P { name = "foot", mat = mGlow, mode = Mode.Decal, burst = 1, duration = 1f, life = V(Hold), size = V(3.2f), height = 3f, col = GS(L(Hold), GA(0, 0, 0.6f, 1, Hold, 1)) });
            Add(g, new P { name = "motes", mat = mMote, loop = true, duration = 3f, rate = 2f, shape = Shape.Sphere, radius = 0.35f, at = new Vector3(0, 0.4f, 0), speed = V(0f), vel = new Vector3(0, 1.6f, 0),
                life = new Vector2(1.8f, 2.4f), size = new Vector2(0.07f, 0.12f), col = GA(0, 0, 0.15f, 1, 0.7f, 0.7f, 1, 0), max = 5 });
            SavePrefab(g, "Sigil", "gate_lit");

            g = NewRoot("gate_lit_out");
            Add(g, new P { name = "light", mat = mCol, mode = Mode.Upright, burst = 1, life = V(0.8f), size = V(1f), size3 = new Vector3(1.1f, PostH, 1f), at = new Vector3(0, PostH * 0.5f, 0),
                sizeX = C(0, 1, 1, 0.3f), sizeY = C(0, 1, 1, 1), col = GA(0, 1, 1, 0) });
            Add(g, new P { name = "foot", mat = mGlow, mode = Mode.Decal, burst = 1, life = V(0.8f), size = V(3.2f), height = 3f, col = GA(0, 1, 1, 0) });
            SavePrefab(g, "Sigil", "gate_lit_out");

            // ---------------------------------------------------------------- gate_open: dust along the gate line (local X, 4 m), 2 s
            g = NewRoot("gate_open");
            Add(g, new P { name = "dust", mat = mDust, burst = 7, loop = false, duration = 1.2f, rate = 3f, shape = Shape.Edge, radius = 2.3f, at = new Vector3(0, 0.6f, 0),
                speed = new Vector2(0.3f, 0.8f), vel = new Vector3(0, 0.45f, 0.7f), drag = 0.8f, life = new Vector2(1.3f, 1.9f), size = new Vector2(1.8f, 2.6f),
                sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360), spin = new Vector2(-20, 20), sizeCurve = C(0, 0.6f, 1, 1.5f), col = GA(0, 0, 0.12f, 0.9f, 1, 0), max = 11 });
            Add(g, new P { name = "fall", mat = mDust, burst = 4, shape = Shape.Edge, radius = 2.1f, at = new Vector3(0, 3.2f, 0), speed = V(0f), vel = new Vector3(0, -1.2f, 0),
                life = new Vector2(1.3f, 1.8f), size = new Vector2(0.6f, 0.9f), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360), sizeCurve = C(0, 0.6f, 1, 1.4f), col = GA(0, 0, 0.25f, 0.6f, 1, 0) });
            Add(g, new P { name = "glints", mat = mMote, burst = 8, shape = Shape.Edge, radius = 2.1f, at = new Vector3(0, 1.2f, 0), speed = new Vector2(0.4f, 1.0f), vel = new Vector3(0, 0.8f, 0.6f), drag = 0.8f,
                life = new Vector2(1.0f, 1.5f), size = new Vector2(0.1f, 0.16f), col = GA(0, 1, 0.6f, 1, 1, 0) });
            SavePrefab(g, "Sigil", "gate_open");
        }
    }
}
