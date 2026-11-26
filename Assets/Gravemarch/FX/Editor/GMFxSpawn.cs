using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Gravemarch.FXEditor.GMFxKit;

namespace Gravemarch.FXEditor
{
    /// Round 18 (brief docs/briefs/r18_enemies.md, section A and the VFX part of the split): spawn tells, the archers' aim
    /// line and the shrine circle. All are pooled library prefabs in Sigil/ (Core's library picks up FX_Sigil_<key>):
    ///   spawn_grave, spawn_grave_fast      Pale Court: the ground cracks, heaves and bursts; the body rises (tell 0.8 / 0.6 s)
    ///   spawn_rift, spawn_rift_fast        Cinder Host: a fire rift tears open, embers, a flare as the demon steps out (0.8 / 0.6 s)
    ///   spawn_edge_banner, _cinder         a low dust wall (and embers) rolling in from a map edge for a surge or the Warden's guard
    ///   archer_aim, archer_aim_cinder      a thin line bow to target during the draw (a LineRenderer driven by GMFxDrive.Aim)
    ///   shrine_circle, _end, _fade         a 6 m ground circle with runes and a progress ring (GMFxDrive.ShrineFill)
    /// Budget (brief A): each spawn tell 20 particles or fewer, shared materials, no lights, no shadows, no collision, no trails.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxSpawn.BuildOnly   (these prefabs only; GMFxBuild.Build also calls it)
    public static partial class GMFxSpawn
    {
        static Texture2D tGraveCrack, tRift, tShRing, tShRunes, tShBand, tShDisc, tRadial, tRing;
        static Material mGraveCrack, mGlint, mMote, mGraveDust, mEarth, mBone, mRiftChar, mRiftGlow, mEmber, mFlame, mRiftFlash, mAsh;
        static Material mShRing, mShRunes, mShTrack, mShFill, mShDark, mShPulse, mShFlash, mShMote;
        static Mesh mHeave, mClod, mChip;

        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        static Vector2 V(float a) => new(a, a);

        /// The shrine's colour: candle gold (not the duel ring's ivory and violet, not a Domain colour).
        static readonly Color Gold = Hex("F2C15E");

        public static void BuildOnly()
        {
            foreach (var f in new[] { "Textures", "Meshes", "Materials", "Sigil" }) Folder(f);
            BuildAll();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[GMFxSpawn] done");
        }

        public static void BuildAll()
        {
            Prepare();
            Grave("spawn_grave", 0.8f); Grave("spawn_grave_fast", 0.6f);
            Rift("spawn_rift", 0.8f); Rift("spawn_rift_fast", 0.6f);
            Edge("spawn_edge_banner", false); Edge("spawn_edge_banner_cinder", true);
            AimLine("archer_aim", Hex("EFE8D0"), 1.35f, Hex("8FC46A"));
            AimLine("archer_aim_cinder", Hex("FFC07A"), 1.45f, Hex("F06A1C"));
            Shrine();
            Ranks();             // GMFxRanks.cs: rank rings and the Warden's entrance (round 18, second request)
            WardenEnterPale();
            WardenEnterCinder();
            Trims();
        }

        // ================================================================== textures, meshes, materials

        static T Load<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!a) Debug.LogError("[GMFxSpawn] MISSING " + path);
            return a;
        }

        static void Prepare()
        {
            if (!noiseTex) noiseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_Noise.asset");
            if (!AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/Bone_Earth.mat")) GMFxSpikes.Prepare();
            tRadial = Load<Texture2D>(Root + "Textures/T_Radial.asset");
            tRing = Load<Texture2D>(Root + "Textures/T_Ring.asset");
            mEarth = Load<Material>(Root + "Materials/Bone_Earth.mat");
            mBone = Load<Material>(Root + "Materials/Bone_Spike.mat");
            mClod = Load<Mesh>(Root + "Meshes/M_BoneClod.asset");
            mChip = Load<Mesh>(Root + "Meshes/M_BoneChip.asset");

            // ---- the grave crack: a torn hole, seven cracks with a branch each, trodden darker soil round it. The mask is
            //      brightest at the hole and fades along each crack, so the erosion (particle R) grows the cracks outward.
            // glint = the same cracks, but the hole's middle is low: the green shows on the torn rim and down the cracks, not as a disc
            float Tri(float x) { float f = x - Mathf.Floor(x); return Mathf.Abs(f - 0.5f) * 2f - 0.5f; }
            float GraveMask(float u, float v, bool glint)
            {
                float x = u - 0.5f, y = v - 0.5f, r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
                float rh = 0.075f + 0.016f * Mathf.Sin(a * 5f + 1.3f) + 0.01f * Mathf.Sin(a * 11f + 0.4f) + 0.006f * Mathf.Sin(a * 23f);
                float best = glint ? Mathf.Max(0.3f * Mathf.Clamp01(1f - (r - rh) / 0.02f), 1f - Mathf.Abs(r - rh) / 0.016f) : Mathf.Clamp01(1f - (r - rh) / 0.02f);
                if (!glint) best = Mathf.Max(best, 0.17f * Mathf.Clamp01(1f - r / 0.42f));
                for (int k = 0; k < 7; k++)
                {
                    float ak = (k + 0.31f * Mathf.Sin(k * 5.7f)) / 7f * Mathf.PI * 2f, len = 0.29f + 0.17f * (0.5f + 0.5f * Mathf.Sin(k * 2.9f + 1f));
                    if (r > len || r < rh * 0.6f) continue;
                    float wig = ak + 0.16f * Tri(r * 8f + k * 0.37f) + 0.07f * Tri(r * 21f + k * 0.61f);   // straight runs with sharp turns (smooth waves read as tendrils)
                    float da = Mathf.DeltaAngle(a * Mathf.Rad2Deg, wig * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                    float s = Mathf.Clamp01((r - rh) / (len - rh)), d = Mathf.Abs(da) * r, w = 0.024f * (1f - s) + 0.0045f;
                    best = Mathf.Max(best, (1f - d / w) * (0.95f - 0.55f * s));
                    if (s > 0.3f)
                    {
                        float ab = wig + (k % 2 == 0 ? 0.55f : -0.55f) * (r - (rh + (len - rh) * 0.3f)) / Mathf.Max(0.01f, r);
                        float db = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, ab * Mathf.Rad2Deg) * Mathf.Deg2Rad) * r;
                        best = Mathf.Max(best, (1f - db / (w * 0.75f)) * (0.8f - 0.5f * s));
                    }
                }
                return best;
            }
            tGraveCrack = MakeTex("T_GraveCrack", 512, 512, (u, v) => GraveMask(u, v, false));
            var tGraveGlint = MakeTex("T_GraveGlint", 512, 512, (u, v) => GraveMask(u, v, true));

            // ---- the fire rift: a jagged tear along U (the effect's local X), widest and brightest in the middle (so it tears
            //      open from the centre), six side cracks, and a soft scorch band round it (low values: only the char decal shows it)
            float Cline(float u) => 0.5f + 0.11f * (Fbm(u, 0.37f, 3, 4, 31) - 0.5f) + 0.025f * Mathf.Sin(u * 9f + 0.5f) + 0.006f * Mathf.Sin(u * 71f);
            tRift = MakeTex("T_RiftScar", 512, 512, (u, v) =>
            {
                float s = (u - 0.1f) / 0.8f, c = Cline(u), dv = Mathf.Abs(v - c), best = 0f;
                float sh = Mathf.Clamp01((u - 0.04f) / 0.92f), envH = Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(Mathf.PI * sh)));
                best = 0.3f * Mathf.Exp(-dv * dv / (2f * 0.075f * 0.075f)) * envH;
                if (s > 0f && s < 1f)
                {
                    float env = Mathf.Sin(Mathf.PI * s), w = (0.075f + 0.02f * Mathf.Sin(u * 53f + 1.7f)) * Mathf.Pow(env, 0.6f) + 0.003f;
                    best = Mathf.Max(best, (1f - dv / w) * (0.5f + 0.5f * env));
                }
                for (int k = 0; k < 6; k++)
                {
                    float sk = 0.14f + k * 0.145f, ux = 0.1f + sk * 0.8f, side = k % 2 == 0 ? 1f : -1f, bl = 0.07f + 0.06f * (0.5f + 0.5f * Mathf.Sin(k * 3.1f));
                    var p0 = new Vector2(ux, Cline(ux)); var dir = new Vector2((k % 3 == 0 ? -0.65f : 0.65f), side).normalized;
                    var p = new Vector2(u, v) - p0; float along = Vector2.Dot(p, dir);
                    if (along <= 0f || along >= bl) continue;
                    float perp = Mathf.Abs(p.x * dir.y - p.y * dir.x), wb = 0.024f * (1f - along / bl) + 0.003f;
                    best = Mathf.Max(best, (1f - perp / wb) * (0.72f - 0.3f * along / bl) * Mathf.Sin(Mathf.PI * sk));
                }
                return best;
            });

            // ---- the shrine (decal 13 m across: texture radius 1 = 6.5 m, so the 6 m rim is at 0.923)
            float Rho(float u, float v) => new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
            tShRing = MakeTex("T_ShrineRing", 1024, 1024, (u, v) =>
            {
                float p = Rho(u, v), a = Mathf.Atan2(v - 0.5f, u - 0.5f);
                float best = Mathf.Max(1f - Mathf.Abs(p - 0.923f) / 0.0095f, (1f - Mathf.Abs(p - 0.888f) / 0.0055f) * 0.85f);
                if (p > 0.892f && p < 0.915f)
                {
                    float f = a / (Mathf.PI * 2f) * 48f, da = Mathf.Abs(f - Mathf.Round(f)) * (Mathf.PI * 2f / 48f) * p * 0.5f;
                    best = Mathf.Max(best, (1f - da / 0.0028f) * 0.8f);
                }
                for (int k = 0; k < 4; k++)   // a small diamond on the rim at each quarter
                {
                    float ak = k * Mathf.PI * 0.5f; Vector2 c = new Vector2(0.5f + Mathf.Cos(ak) * 0.4615f, 0.5f + Mathf.Sin(ak) * 0.4615f);
                    Vector2 q = new Vector2(u, v) - c; Vector2 rad = new Vector2(Mathf.Cos(ak), Mathf.Sin(ak));
                    float dr = Mathf.Abs(Vector2.Dot(q, rad)), dt = Mathf.Abs(q.x * rad.y - q.y * rad.x);
                    best = Mathf.Max(best, Mathf.Clamp01((1f - (dr / 0.024f + dt / 0.012f)) * 6f));
                }
                return best;
            });
            var masks = new System.Collections.Generic.List<float[]>();
            foreach (int i in new[] { 1, 2, 3, 4, 5 }) masks.Add(RuneMask(HUD + $"Icons_Resources/ICON_SM_Env_Rune_Rounded_0{i}_Dungeon.png", 256));
            float Glyph(int g, float x, float y) { if (x < 0 || y < 0 || x >= 1 || y >= 1) return 0; return masks[g % masks.Count][(int)(y * 256) * 256 + (int)(x * 256)]; }
            tShRunes = MakeTex("T_ShrineRunes", 1024, 1024, (u, v) =>
            {
                float best = 0f, rr = 0.39f;
                for (int k = 0; k < 12; k++)
                {
                    float a = (k + 0.5f) / 12f * Mathf.PI * 2f, cu = 0.5f + Mathf.Sin(a) * rr, cv = 0.5f + Mathf.Cos(a) * rr;
                    if (Mathf.Abs(u - cu) < 0.035f && Mathf.Abs(v - cv) < 0.035f)
                    {
                        // glyphs stand upright when read from the centre
                        float lx = (u - cu) * Mathf.Cos(a) - (v - cv) * Mathf.Sin(a), ly = (u - cu) * Mathf.Sin(a) + (v - cv) * Mathf.Cos(a);
                        best = Mathf.Max(best, Glyph(k * 2 + 1, lx / 0.064f + 0.5f, ly / 0.064f + 0.5f));
                    }
                    float ad = k / 12f * Mathf.PI * 2f; Vector2 dot = new Vector2(0.5f + Mathf.Sin(ad) * rr, 0.5f + Mathf.Cos(ad) * rr);
                    best = Mathf.Max(best, 1f - (new Vector2(u, v) - dot).magnitude / 0.006f);
                }
                return best;
            });
            tShBand = MakeTex("T_ShrineBand", 1024, 1024, (u, v) =>
            {
                float p = Rho(u, v), a = Mathf.Atan2(v - 0.5f, u - 0.5f);
                float band = Mathf.Clamp01((1f - Mathf.Abs(p - 0.85f) / 0.024f) * 1.6f);
                float f = a / (Mathf.PI * 2f) * 36f, gap = Mathf.Abs(f - Mathf.Round(f)) * (Mathf.PI * 2f / 36f) * p * 0.5f;
                return band * (gap < 0.0035f ? 0.3f : 1f);
            });
            tShDisc = MakeTex("T_ShrineDisc", 256, 256, (u, v) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.84f, 0.97f, Rho(u, v))));

            // ---- meshes: the heave, a lumpy low mound of earth with its base buried 0.25 m
            var mb = new MB(); var rnd = new System.Random(1801);
            (float y, float r)[] prof = { (-0.25f, 0.62f), (0f, 0.6f), (0.1f, 0.5f), (0.18f, 0.34f), (0.23f, 0.15f), (0.25f, 0f) };
            const int N = 9;
            var rings = new Vector3[prof.Length][];
            for (int k = 0; k < prof.Length; k++)
            {
                rings[k] = new Vector3[N]; float off = (float)rnd.NextDouble();
                for (int i = 0; i < N; i++)
                {
                    float a = (i + off * 0.5f) / N * Mathf.PI * 2f, rr = prof[k].r * (0.82f + 0.36f * (float)rnd.NextDouble());
                    rings[k][i] = new Vector3(Mathf.Cos(a) * rr, prof[k].y + ((float)rnd.NextDouble() - 0.5f) * 0.04f, Mathf.Sin(a) * rr);
                }
            }
            for (int k = 0; k < prof.Length - 1; k++)
            {
                Vector2 u0 = new(0.5f, Mathf.InverseLerp(-0.25f, 0.25f, prof[k].y)), u1 = new(0.5f, Mathf.InverseLerp(-0.25f, 0.25f, prof[k + 1].y));
                for (int i = 0; i < N; i++)
                {
                    int j = (i + 1) % N;
                    if (prof[k + 1].r <= 0) { int b = mb.v.Count; mb.Add(rings[k][j], u0); mb.Add(rings[k][i], u0); mb.Add(rings[k + 1][0], u1); mb.t.AddRange(new[] { b, b + 1, b + 2 }); }
                    else mb.QuadUV(rings[k][j], rings[k][i], rings[k + 1][i], rings[k + 1][j], u0, u0, u1, u1);
                }
            }
            mHeave = mb.Build("M_GraveHeave");

            // ---- materials (one of each, shared by every instance; colours are sRGB, Sprite() linearises them)
            var smoke = Tex(AI + "Shapes/Smoke17.png"); var fire = Tex(AI + "Shapes/Fire12.png");
            mGraveCrack = Sprite("Spawn_Grave_Crack", tGraveCrack, Hex("2A2016"), Hex("0B0907"), Hex("050804"), 1f, 0.08f, 0.14f, 0.15f, 0.5f, 0.12f, 0.08f, 1.5f, false, 0, 0.95f, true);
            mGlint = Sprite("Spawn_Grave_Glint", tGraveGlint, Hex("1A2C10"), Hex("6A9A46") * 1.2f, Hex("B8DC8A") * 1.4f, 0f, 0.45f, 0.14f, 0.1f, 0.35f, 0.12f, 0.15f, 2f, false, 0, 0.9f, true);
            mMote = Sprite("Spawn_Grave_Mote", tRadial, Hex("2E5A1C"), Hex("8FC46A") * 1.2f, Hex("D2EDB0") * 1.25f, 0f, 0.35f, 0.25f, 0.1f, 0.4f, 0.1f);
            mGraveDust = Sprite("Spawn_Grave_Dust", smoke, Hex("3E372D"), Hex("6E6555"), Hex("9A917E"), 1f, 0.08f, 0.25f, 0.12f, 0.55f, 0.2f, 0.2f, 1.3f, false, 0, 0.75f);
            mRiftChar = Sprite("Spawn_Rift_Char", tRift, Hex("140C08"), Hex("070403"), Hex("030202"), 1f, 0.03f, 0.14f, 0.12f, 0.45f, 0.15f, 0.12f, 1.6f, false, 0, 0.92f, true);
            mRiftGlow = Sprite("Spawn_Rift_Glow", tRift, Hex("6A1004"), Hex("E8561A") * 1.5f, Hex("FFB868") * 1.7f, 0f, 0.38f, 0.1f, 0.07f, 0.32f, 0.1f, 0.25f, 2f, false, 0, 1f, true);
            mEmber = Sprite("Spawn_Ember", tRadial, Hex("8A1E06"), Hex("FF7A24") * 1.6f, Hex("FFD890") * 1.7f, 0f, 0.3f, 0.25f, 0.1f, 0.45f, 0.1f);
            mFlame = Sprite("Spawn_Rift_Flame", fire, Hex("4A0A02"), Hex("C8420E") * 1.3f, Hex("FF9A48") * 1.4f, 0.25f, 0.12f, 0.3f, 0.12f, 0.5f, 0.25f, 0.35f, 1.4f);
            mRiftFlash = Sprite("Spawn_Rift_Flash", tRadial, Hex("3A0A02"), Hex("B84212"), Hex("F08040") * 1.1f, 0f, 0.1f, 0.5f, 0.2f, 0.7f, 0.25f, 0, 1, false, 0, 0.5f, true);
            mAsh = Sprite("Spawn_Ash", smoke, Hex("2A1E18"), Hex("54443A"), Hex("7A6658"), 1f, 0.1f, 0.25f, 0.12f, 0.55f, 0.2f, 0.3f, 1.3f, false, 0, 0.7f);

            Color dk = Hex("070604");
            mShDark = Sprite("Shrine_Dark", tShDisc, dk, dk, dk, 1f, 0f, 0.3f, 0.2f, 0.6f, 0.2f, 0, 1, false, 0, 0.32f, true);
            mShTrack = Sprite("Shrine_Track", tShBand, dk, dk, dk, 1f, 0.05f, 0.2f, 0.2f, 0.6f, 0.2f, 0, 1, false, 0, 0.85f, true);
            mShRing = Sprite("Shrine_Ring", tShRing, Gold * 0.5f, Gold * 1.25f, Color.Lerp(Gold, Color.white, 0.35f) * 1.3f, 0.6f, 0.1f, 0.22f, 0.05f, 0.55f, 0.2f, 0, 1, true, 0, 1f, true);
            mShRunes = Sprite("Shrine_Runes", tShRunes, Gold * 0.45f, Gold * 1.1f, Color.Lerp(Gold, Color.white, 0.25f) * 1.15f, 0.6f, 0.1f, 0.22f, 0.05f, 0.6f, 0.2f, 0, 1, false, 0, 0.9f, true);
            mShFill = Sprite("Shrine_Fill", tShBand, Gold * 0.8f, Gold * 1.7f, Color.Lerp(Gold, Color.white, 0.5f) * 1.9f, 0.6f, 0.1f, 0.25f, 0.1f, 0.5f, 0.2f, 0, 1, true, 0, 1f, true);
            mShPulse = Sprite("Shrine_Pulse", tRing, Gold * 0.5f, Gold * 1.3f, Color.Lerp(Gold, Color.white, 0.4f) * 1.4f, 0.3f, 0.1f, 0.3f, 0.1f, 0.6f, 0.2f, 0, 1, false, 0, 1f, true);
            mShFlash = Sprite("Shrine_Flash", tRadial, Gold * 0.4f, Gold * 1.1f, Color.Lerp(Gold, Color.white, 0.5f) * 1.3f, 0f, 0.05f, 0.35f, 0.2f, 0.6f, 0.2f, 0, 1, false, 0, 0.8f, true);
            mShMote = Sprite("Shrine_Mote", tRadial, Gold * 0.6f, Gold * 1.4f, Color.Lerp(Gold, Color.white, 0.6f) * 1.5f, 0f, 0.35f, 0.25f, 0.1f, 0.45f, 0.1f);
        }

        /// Several bursts on one system (Kit.Add makes one at 0). Times in seconds from the system's start.
        static void Bursts(ParticleSystem ps, params (float t, int n)[] b)
        {
            var e = ps.emission; e.rateOverTime = 0;
            var arr = new ParticleSystem.Burst[b.Length]; int total = 0; float last = 0;
            for (int i = 0; i < b.Length; i++) { arr[i] = new ParticleSystem.Burst(b[i].t, (short)b[i].n); total += b[i].n; last = Mathf.Max(last, b[i].t); }
            e.SetBursts(arr);
            var m = ps.main; m.maxParticles = total + 1; if (m.duration <= last + 0.02f) m.duration = last + 0.05f;
        }

        static GameObject Save(GameObject g, string key) => SavePrefab(g, "Sigil", key);

        // ================================================================== Pale Court: out of the ground

        /// spawn_grave: origin on the ground at the spawn point; any yaw (pass a random one). T = the tell (0.8 s, or 0.6 s for
        /// spawn_grave_fast): the crack opens and spreads, a mound of earth heaves, a sickly green glint shows in the cracks and
        /// two motes rise, a puff of bone dust; at T the ground bursts (clods, two bone chips, dust) as the head breaks through.
        /// Cracks stay and fade by T + 1.5 s. 20 particles, 8 systems.
        static void Grave(string key, float T)
        {
            var g = NewRoot(key);
            float life = T + 1.5f;
            Add(g, new P
            {
                name = "crack", mat = mGraveCrack, mode = Mode.Decal, burst = 1, life = V(life), size = V(2.8f), height = 0.7f, duration = 1f,
                sizeCurve = CS(life, 0, 0.72f, 0.5f * T, 0.95f, T, 1f, T + 0.06f, 1.08f, life, 1.1f),
                col = GS(L(life), G(0, 0.3f, 1, 1, 0f, 0.06f, 0.42f, 1, 1, 0.95f, 0.6f * T, 0.85f, 1, 1, 1, T, 1, 1, 1, 1, T + 0.8f, 1, 1, 1, 1, life, 0.75f, 1, 1, 0)),
            });
            float gl = T + 0.7f;
            Add(g, new P
            {
                name = "glint", mat = mGlint, mode = Mode.Decal, burst = 1, life = V(gl), size = V(2.8f), height = 0.7f, duration = 1f,
                sizeCurve = CS(gl, 0, 0.72f, 0.5f * T, 0.95f, T, 1f, T + 0.06f, 1.08f, gl, 1.09f),
                col = GS(L(gl), G(0, 0.3f, 0.3f, 1, 0f, 0.35f * T, 0.65f, 0.55f, 1, 0.8f, 0.85f * T, 0.95f, 0.85f, 1, 1, T, 1, 1, 1, 1, T + 0.2f, 0.8f, 0.55f, 1, 0.8f, gl, 0.45f, 0.1f, 1, 0)),
            });
            var motes = Add(g, new P
            {
                name = "motes", mat = mMote, duration = T, shape = Shape.Circle, radius = 0.3f, thickness = 1f, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.08f, 0),
                speed = V(0f), vel = new Vector3(0, 0.75f, 0), life = new Vector2(0.55f, 0.8f), size = new Vector2(0.07f, 0.11f), sizeCurve = C(0, 0.6f, 0.3f, 1, 1, 0.4f),
                col = G(0, 1, 1, 1, 0, 0.2f, 1, 1, 1, 1, 0.7f, 1, 0.8f, 1, 0.8f, 1, 1, 0.5f, 1, 0),
            });
            Bursts(motes, (0.25f * T, 1), (0.65f * T, 1));
            float hl = T + 0.22f;
            Add(g, new P
            {
                name = "heave", mat = mEarth, mesh = mHeave, mode = Mode.Mesh, burst = 1, life = V(hl), size3 = Vector3.one, duration = 1f,
                rot3 = true, rotA = Vector3.zero, rotB = new Vector3(0, 360, 0),
                sizeX = CS(hl, 0, 0.7f, 0.6f * T, 1f, T, 1.08f, T + 0.1f, 1.25f, hl, 1.3f),
                sizeZ = CS(hl, 0, 0.7f, 0.6f * T, 1f, T, 1.08f, T + 0.1f, 1.25f, hl, 1.3f),
                sizeY = CS(hl, 0, 0f, 0.35f * T, 0.7f, 0.7f * T, 1.05f, 0.95f * T, 1.4f, T + 0.08f, 0.35f, hl, 0f),
                col = GA(0, 1, 1, 1),
            });
            var dust = Add(g, new P
            {
                name = "dust", mat = mGraveDust, duration = T + 0.1f, shape = Shape.Circle, radius = 0.4f, thickness = 1f, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.15f, 0),
                speed = new Vector2(1.2f, 2.4f), drag = 3f, vel = new Vector3(0, 0.6f, 0), life = new Vector2(0.8f, 1.1f), size = new Vector2(0.9f, 1.35f),
                rot = new Vector2(0, 360), spin = new Vector2(-30, 30), sheet = new Vector2Int(2, 2), sizeCurve = C(0, 0.5f, 0.3f, 1, 1, 1.45f),
                col = G(0, 1, 1, 1, 0, 0.12f, 1, 1, 1, 0.75f, 0.55f, 0.85f, 1, 1, 0.45f, 1, 0.5f, 1, 1, 0),
            });
            Bursts(dust, (0.35f * T, 1), (T, 4));
            var roll = Add(g, new P
            {
                name = "roll", mat = mEarth, mesh = mClod, mode = Mode.Mesh, duration = T, shape = Shape.Cone, angle = 70f, radius = 0.3f, shapeEuler = new Vector3(-90, 0, 0),
                speed = new Vector2(0.6f, 1.1f), gravity = 1f, life = new Vector2(0.45f, 0.6f), size = new Vector2(0.06f, 0.1f), size3 = new Vector3(1f, 0.8f, 1.1f),
                rot3 = true, rotA = Vector3.zero, rotB = new Vector3(360, 360, 360), spin3 = new Vector3(200, 260, 0), sizeCurve = C(0, 1, 0.8f, 1, 1, 0.3f), col = GA(0, 1, 1, 1),
            });
            Bursts(roll, (0.45f * T, 1), (0.7f * T, 1));
            Add(g, new P
            {
                name = "clods", mat = mEarth, mesh = mClod, mode = Mode.Mesh, burst = 6, delay = T, shape = Shape.Cone, angle = 35f, radius = 0.32f, shapeEuler = new Vector3(-90, 0, 0),
                speed = new Vector2(2.6f, 4.0f), gravity = 1f, life = new Vector2(0.5f, 0.75f), size = new Vector2(0.08f, 0.15f), size3 = new Vector3(1f, 0.8f, 1.1f),
                rot3 = true, rotA = Vector3.zero, rotB = new Vector3(360, 360, 360), spin3 = new Vector3(260, 340, 0), sizeCurve = C(0, 1, 0.8f, 1, 1, 0.3f), col = GA(0, 1, 1, 1),
            });
            Add(g, new P
            {
                name = "bones", mat = mBone, mesh = mChip, mode = Mode.Mesh, burst = 2, delay = T, shape = Shape.Cone, angle = 30f, radius = 0.25f, shapeEuler = new Vector3(-90, 0, 0),
                speed = new Vector2(2.8f, 3.9f), gravity = 1.2f, life = new Vector2(0.5f, 0.7f), size = new Vector2(0.08f, 0.12f), size3 = new Vector3(0.7f, 0.7f, 1.7f),
                rot3 = true, rotA = Vector3.zero, rotB = new Vector3(360, 360, 360), spin3 = new Vector3(420, 300, 0), sizeCurve = C(0, 1, 0.8f, 1, 1, 0.3f),
                col = G(0, 0, 1, 1, 1, 1, 0, 1, 1, 1),   // R = the Bone shader's warm flash: off
            });
            Save(g, key);
        }

        // ================================================================== Cinder Host: out of fire

        /// spawn_rift: origin on the ground at the spawn point, +Z = the way the demon steps out; the tear runs along local X
        /// (2.4 m). T = the tell (0.8 s, or 0.6 s for spawn_rift_fast): the scar tears open from the middle, glows, embers rise;
        /// at T a flare (two flame tongues and a ground flash) hides the demon appearing; then the glow cools and the scorch fades
        /// by T + 1.5 s, with two puffs of ash. 18 particles, 6 systems. Heat haze is left out (it needs the camera's opaque texture).
        static void Rift(string key, float T)
        {
            var g = NewRoot(key);
            float life = T + 1.5f;
            Add(g, new P
            {
                name = "char", mat = mRiftChar, mode = Mode.Decal, burst = 1, life = V(life), size = V(3.2f), height = 0.7f, duration = 1f,
                sizeCurve = CS(life, 0, 0.8f, 0.45f * T, 1f, life, 1.04f),
                col = GS(L(life), G(0, 0.35f, 1, 1, 0f, 0.15f * T, 0.6f, 1, 1, 0.92f, 0.45f * T, 1, 1, 1, 0.92f, T + 0.6f, 1, 1, 1, 0.92f, life, 0.8f, 1, 1, 0)),
            });
            Add(g, new P
            {
                name = "glow", mat = mRiftGlow, mode = Mode.Decal, burst = 1, life = V(life), size = V(3.2f), height = 0.7f, duration = 1f, fudge = -1f,
                sizeCurve = CS(life, 0, 0.8f, 0.45f * T, 1f, T, 1f, T + 0.1f, 1.04f, life, 1.04f),
                col = GS(L(life), G(0, 0.15f, 0.4f, 1, 0f, 0.1f * T, 0.45f, 0.45f, 1, 1, 0.45f * T, 1, 0.5f, 1, 1, 0.85f * T, 1, 0.62f, 1, 1, T, 1, 1, 1, 1,
                    T + 0.25f, 1, 0.55f, 1, 1, T + 0.8f, 0.9f, 0.22f, 1, 0.9f, life, 0.7f, 0.06f, 1, 0)),
            });
            var emb = Add(g, new P
            {
                name = "embers", mat = mEmber, rate = 7.5f, duration = T + 0.05f, shape = Shape.Edge, radius = 0.95f, at = new Vector3(0, 0.05f, 0),
                speed = new Vector2(0.2f, 0.6f), vel = new Vector3(0, 1.5f, 0), drag = 0.5f, life = new Vector2(0.6f, 1.0f), size = new Vector2(0.06f, 0.1f),
                col = G(0, 1, 1, 1, 0, 0.1f, 1, 1, 1, 1, 0.6f, 1, 0.75f, 1, 0.9f, 1, 1, 0.25f, 1, 0),
            });
            { var e = emb.emission; e.SetBursts(new[] { new ParticleSystem.Burst(T, (short)5) }); var m = emb.main; m.maxParticles = 14; }
            Add(g, new P
            {
                name = "flare", mat = mFlame, mode = Mode.Upright, burst = 3, delay = Mathf.Max(0f, T - 0.03f), shape = Shape.Edge, radius = 0.5f, at = new Vector3(0, 1.0f, 0),
                speed = V(0f), vel = new Vector3(0, 1.1f, 0), life = new Vector2(0.38f, 0.5f), size = new Vector2(1.5f, 2.0f), size3 = new Vector3(0.75f, 1.35f, 1f), rot = new Vector2(-6, 6),
                sheet = new Vector2Int(2, 2), sizeCurve = C(0, 0.4f, 0.25f, 1f, 1, 1.15f), col = G(0, 1, 1, 1, 0, 0.12f, 1, 1, 1, 0.95f, 0.5f, 0.8f, 0.75f, 1, 0.8f, 1, 0.3f, 0.35f, 1, 0),
            });
            Add(g, new P
            {
                name = "flash", mat = mRiftFlash, mode = Mode.Decal, burst = 1, delay = Mathf.Max(0f, T - 0.02f), life = V(0.4f), size = V(2.6f), height = 0.9f,
                sizeCurve = C(0, 0.7f, 0.3f, 1f, 1, 1.05f), col = G(0, 1, 1, 1, 1, 0.3f, 1, 0.7f, 1, 0.8f, 1, 1, 0f, 1, 0),
            });
            Add(g, new P
            {
                name = "ash", mat = mAsh, burst = 2, delay = T + 0.05f, shape = Shape.Edge, radius = 0.6f, at = new Vector3(0, 0.45f, 0),
                speed = new Vector2(0.1f, 0.3f), vel = new Vector3(0, 0.8f, 0), life = new Vector2(1.1f, 1.4f), size = new Vector2(0.8f, 1.2f), rot = new Vector2(0, 360), spin = new Vector2(-20, 20),
                sheet = new Vector2Int(2, 2), sizeCurve = C(0, 0.6f, 1, 1.6f), col = GA(0, 0, 0.15f, 0.5f, 1, 0),
            });
            Save(g, key);
        }

        // ================================================================== map edge: a surge or the Warden's guard marching in

        /// spawn_edge_banner (Pale Court: grave dust) / spawn_edge_banner_cinder (ash and embers): origin on the ground at the
        /// edge, +Z = into the field; a 16 m wide, low dust wall that rolls about 3 m inward over 2.2 s and settles by 4 s.
        static void Edge(string key, bool cinder)
        {
            var g = NewRoot(key);
            Add(g, new P
            {
                name = "dust", mat = cinder ? mAsh : mGraveDust, rate = 20f, duration = 2.2f, shape = Shape.Edge, radius = 8f, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.6f, 0),
                speed = new Vector2(1.2f, 2.4f), drag = 0.8f, vel = new Vector3(0, 0.3f, 0), life = new Vector2(1.4f, 2.0f), size = new Vector2(2.0f, 3.0f),
                rot = new Vector2(0, 360), spin = new Vector2(-15, 15), sheet = new Vector2Int(2, 2), sizeCurve = C(0, 0.5f, 0.4f, 1, 1, 1.5f),
                col = GA(0, 0, 0.2f, 0.62f, 0.7f, 0.35f, 1, 0), max = 48,
            });
            if (cinder)
                Add(g, new P
                {
                    name = "embers", mat = mEmber, rate = 6f, duration = 2.2f, shape = Shape.Edge, radius = 8f, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.3f, 0),
                    speed = new Vector2(0.5f, 1.2f), vel = new Vector3(0, 1.5f, 0), life = new Vector2(0.8f, 1.3f), size = new Vector2(0.07f, 0.11f),
                    col = G(0, 1, 1, 1, 0, 0.1f, 1, 1, 1, 1, 0.6f, 1, 0.75f, 1, 0.9f, 1, 1, 0.25f, 1, 0), max = 18,
                });
            if (cinder)   // a low line of flames along the edge (the brief's torch-line), flickering through the fire sheet
            {
                var fl = Add(g, new P
                {
                    name = "flames", mat = mFlame, mode = Mode.Upright, burst = 10, spread = true, shape = Shape.Edge, radius = 7.5f, at = new Vector3(0, 0.9f, 0),
                    speed = V(0f), life = new Vector2(2.2f, 2.8f), size = new Vector2(1.9f, 2.4f), size3 = new Vector3(0.7f, 1.15f, 1f), sheet = new Vector2Int(2, 2),
                    sizeCurve = C(0, 0.3f, 0.15f, 1f, 0.7f, 0.9f, 1, 0.2f), col = G(0, 1, 1, 1, 0, 0.1f, 1, 1, 1, 0.9f, 0.7f, 0.85f, 0.8f, 1, 0.7f, 1, 0.3f, 0.4f, 1, 0),
                });
                var ts = fl.textureSheetAnimation; ts.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0, 1, 1)); ts.cycleCount = 5;
            }
            Save(g, key);
        }

        // ================================================================== archers: the aim line

        /// archer_aim / archer_aim_cinder: one LineRenderer (no particles), 0.2 m wide, facing the camera. Core drives it with
        /// GMFxDrive.Aim(go, bow, target, draw01) every frame of the draw. Without a call it shows a 12 m line along +Z.
        static void AimLine(string key, Color core, float hdr, Color glow)
        {
            var m = new Material(Shader.Find("Gravemarch/FX/Aim")) { name = "Aim_" + key };
            m.SetColor("_ColorCore", (core * hdr).linear); m.SetColor("_ColorGlow", glow.linear);
            m.SetFloat("_Core", 0.24f); m.SetFloat("_DarkAlpha", 0.5f); m.SetFloat("_Slack", 0.38f); m.SetFloat("_Flash", 1.8f); m.SetFloat("_Hidden", 0.4f); m.SetFloat("_Alpha", 1f);
            m.SetFloat("_Dashes", 16f); m.SetFloat("_Glow", 0.3f);
            m = GMFxKit.Save(m, Root + "Materials/Aim_" + key + ".mat");
            var g = NewRoot(key);
            var lr = g.AddComponent<LineRenderer>();
            lr.sharedMaterial = m; lr.useWorldSpace = false; lr.positionCount = 2;
            lr.SetPositions(new[] { Vector3.zero, new Vector3(0, 0, 12f) });
            lr.widthMultiplier = 0.2f; lr.widthCurve = AnimationCurve.Constant(0, 1, 1f);
            lr.alignment = LineAlignment.View; lr.textureMode = LineTextureMode.Stretch; lr.numCapVertices = 0; lr.numCornerVertices = 0;
            lr.startColor = new Color(1, 1, 1, 0.5f); lr.endColor = new Color(1, 1, 1, 0.5f);
            lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false; lr.lightProbeUsage = LightProbeUsage.Off; lr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            lr.allowOcclusionWhenDynamic = false; lr.generateLightingData = false;
            Save(g, key);
        }

        // ================================================================== the shrine

        /// shrine_circle: origin on the ground at the shrine's centre, +Z = where the progress ring starts (12 o'clock; pass the
        /// camera's flattened forward so it starts at the top of the screen). 6 m radius at scale 1: candle-gold double rim with
        /// ticks and four diamonds, twelve runes inside turning slowly, a dark track with the progress ring over it, a faint dark
        /// disc under all of it and a few motes rising off the rim. Held pieces live 60 s (Core's pool life ends them).
        /// shrine_circle_end: taken (flash, ring full, pulse to the centre, motes). shrine_circle_fade: the time ran out.
        static void Shrine()
        {
            const float S = 13f, Hh = 2.4f, Life = 60f;
            P Decal(string name, Material m, float size, float life, Gradient col, float spin = 0f, float rot = 180f, float delay = 0f, float fudge = 0f, AnimationCurve curve = null)
                => new P { name = name, mat = m, mode = Mode.Decal, burst = 1, delay = delay, duration = Mathf.Max(1f, life), life = V(life), size = V(size), height = Hh, rot = V(rot), spin = V(spin), col = col, fudge = fudge, sizeCurve = curve };

            var g = NewRoot("shrine_circle");
            Add(g, Decal("dark", mShDark, S * 1.03f, Life, GS(L(Life), GA(0, 0, 0.5f, 1, Life, 1)), fudge: 3f));
            Add(g, Decal("track", mShTrack, S, Life, GS(L(Life), GA(0, 0, 0.3f, 0, 0.8f, 1, Life, 1)), fudge: 2f));
            var fill = Add(g, Decal("fill", mShFill, S, Life, GS(L(Life), G(0, 1, 0.85f, 1, 0, 0.5f, 1, 0.85f, 1, 1, Life, 1, 0.85f, 1, 1)), fudge: 1f));
            { var mm = fill.main; mm.startColor = new Color(1f, 1f, 0f, 1f); }   // B = the fill: empty until GMFxDrive.ShrineFill
            Add(g, Decal("ring", mShRing, S, Life, GS(L(Life), G(0, 1, 0.85f, 0, 1, 0.65f, 1, 0.85f, 1, 1, Life, 1, 0.85f, 1, 1)), fudge: -1f));
            Add(g, Decal("runes", mShRunes, S, Life, GS(L(Life), G(0, 0.3f, 0.8f, 1, 0, 0.4f, 0.3f, 0.8f, 1, 0.6f, 1.1f, 1, 0.8f, 1, 1, Life, 1, 0.8f, 1, 1)), spin: 3f, rot: 0f));
            Add(g, Decal("pulse", mShPulse, S, 0.7f, GA(0, 1, 0.6f, 0.8f, 1, 0), curve: C(0, 0.08f, 1, 1), rot: 0f));
            Add(g, new P
            {
                name = "motes", mat = mShMote, loop = true, duration = Life, rate = 2.5f, shape = Shape.Circle, radius = 6f, thickness = 0.02f, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.1f, 0),
                speed = V(0f), vel = new Vector3(0, 0.55f, 0), life = new Vector2(1.6f, 2.4f), size = new Vector2(0.09f, 0.15f), sizeCurve = C(0, 0.6f, 0.3f, 1, 1, 0.5f),
                col = GA(0, 0, 0.2f, 1, 0.7f, 0.8f, 1, 0), max = 10,
            });
            Save(g, "shrine_circle");

            g = NewRoot("shrine_circle_end");
            Add(g, Decal("dark", mShDark, S * 1.03f, 1.0f, GA(0, 1, 1, 0), fudge: 3f));
            Add(g, Decal("fill", mShFill, S, 0.9f, G(0, 1, 1, 1, 1, 0.15f, 1, 1, 1, 1, 1, 0.6f, 0.6f, 1, 0), fudge: 1f));
            Add(g, Decal("ring", mShRing, S, 1.0f, G(0, 1, 1, 1, 1, 0.5f, 1, 0.9f, 1, 0.8f, 1, 0.6f, 0.5f, 1, 0), fudge: -1f, curve: C(0, 1, 1, 1.03f)));
            Add(g, Decal("runes", mShRunes, S, 0.8f, G(0, 1, 1, 1, 1, 1, 0.3f, 0.8f, 1, 0), rot: 0f));
            Add(g, Decal("pulse", mShPulse, S, 0.55f, GA(0, 0.3f, 0.15f, 1, 1, 0), curve: C(0, 1, 1, 0.1f), rot: 0f));
            Add(g, Decal("flash", mShFlash, 3.2f, 0.45f, GA(0, 0, 0.2f, 1, 1, 0), delay: 0.42f, rot: 0f, curve: C(0, 0.4f, 0.3f, 1, 1, 1.1f)));
            Add(g, new P
            {
                name = "motes", mat = mShMote, burst = 16, spread = true, shape = Shape.Circle, radius = 6f, thickness = 0.02f, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.1f, 0),
                speed = new Vector2(-1.4f, -0.5f), vel = new Vector3(0, 2.0f, 0), drag = 0.6f, life = new Vector2(0.7f, 1.1f), size = new Vector2(0.1f, 0.17f), sizeCurve = C(0, 0.6f, 0.2f, 1, 1, 0.4f),
                col = GA(0, 0, 0.1f, 1, 0.7f, 0.8f, 1, 0),
            });
            Save(g, "shrine_circle_end");

            g = NewRoot("shrine_circle_fade");
            Add(g, Decal("dark", mShDark, S * 1.03f, 0.9f, GA(0, 1, 1, 0), fudge: 3f));
            Add(g, Decal("track", mShTrack, S, 0.6f, GA(0, 1, 1, 0), fudge: 2f));
            Add(g, Decal("ring", mShRing, S, 0.9f, G(0, 1, 0.85f, 1, 1, 0.6f, 0.45f, 0.5f, 1, 0.8f, 1, 0.1f, 0.3f, 1, 0), fudge: -1f));
            Add(g, Decal("runes", mShRunes, S, 0.7f, G(0, 1, 0.8f, 1, 1, 1, 0.1f, 0.3f, 1, 0), rot: 0f));
            Save(g, "shrine_circle_fade");
        }
    }
}
