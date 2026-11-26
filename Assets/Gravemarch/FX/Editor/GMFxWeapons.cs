using UnityEditor;
using UnityEngine;
using static Gravemarch.FXEditor.GMFxKit;

namespace Gravemarch.FXEditor
{
    /// Round 20 (brief r19_weapon_types, sections 1, 4, 5): swing, impact and hit effects per weapon type, driven at runtime
    /// by Gravemarch.FX.GMFxSwing. One shape per type, never shared: sword = thin fast crescent (+ thrust streak, crit line);
    /// axe = wide ragged sweep (+ vertical chop wedge, dark blood fan, bleed drips); mace = no arc, a drop and a ground ring
    /// (+ blunt burst, stagger shock); greatsword = thick lingering half-ring with a dark after-smear (+ full turn, dust wave,
    /// knock-back burst). Parts named "fin_*" take the finish (rarity) colours by property block; nothing else changes with it.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxWeapons.BuildOnly   (GMFxBuild.Build also calls BuildAll)
    public static class GMFxWeapons
    {
        static Vector2 V(float a) => new(a, a);
        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        static T Load<T>(string path) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (!a) Debug.LogError("[GMFxWeapons] MISSING " + path); return a; }
        static void SaveFx(GameObject g, string key) => SavePrefab(g, "Sigil", key);

        static Mesh mRing, mCross, mClod;
        static Texture2D tRadial, tRing, tStreak, tCrack, tShock;
        static Material mJolt, mWeight, mCrater; static Mesh mChip;
        static Material mSword, mAxe, mGreat, mThrust, mSpark, mFlash, mPuff, mLine, mDrop, mSplat, mMaceRing, mMaceFlash, mMaceDrop, mShock, mDust, mGash, mCrackG, mEarth, mEmber;

        public static void BuildOnly()
        {
            foreach (var f in new[] { "Textures", "Meshes", "Materials", "Sigil" }) Folder(f);
            BuildAll();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[GMFxWeapons] done");
        }

        public static void BuildAll()
        {
            Prepare();
            Sword(); Axe(); Mace(); Greatsword(); Hits();
        }

        // ================================================================== assets

        static Material SwingMat(string name, float inner, float rim, float ragged, float smear, float opaque, float noiseScale = 1f, float body = 1f)
        {
            var m = new Material(Shader.Find("Gravemarch/FX/Swing")) { name = name };
            m.SetTexture("_NoiseTex", noiseTex);
            m.SetColor("_ColorEdge", Hex("2B3036").linear); m.SetColor("_ColorMid", Hex("98A3AE").linear); m.SetColor("_ColorCore", (Hex("EEF2F6") * 1.25f).linear);   // Tempered by default
            m.SetFloat("_Alpha", 0.9f); m.SetFloat("_Opaque", opaque); m.SetFloat("_Inner", inner); m.SetFloat("_RimW", rim);
            m.SetFloat("_Ragged", ragged); m.SetFloat("_Smear", smear); m.SetFloat("_NoiseScale", noiseScale); m.SetFloat("_ArcDeg", 130f); m.SetFloat("_Dir", 1f); m.SetFloat("_Body", body);
            return Save(m, Root + "Materials/" + name + ".mat");
        }

        static void Prepare()
        {
            if (!noiseTex) noiseTex = Load<Texture2D>(Root + "Textures/T_Noise.asset");
            tRadial = Load<Texture2D>(Root + "Textures/T_Radial.asset"); tRing = Load<Texture2D>(Root + "Textures/T_Ring.asset");
            tStreak = Load<Texture2D>(Root + "Textures/T_Streak.asset"); tCrack = Load<Texture2D>(Root + "Textures/T_Crack.asset");
            // a shock ring: a hard bright front at 0.9 of the radius with a soft wake inside (thick enough to read from 19 m)
            tShock = MakeTex("T_ShockRing", 512, 512, (u, v) => { float d = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f; return d > 0.93f ? 1f - (d - 0.93f) / 0.025f : Mathf.Pow(Mathf.Clamp01((d - 0.55f) / 0.38f), 1.6f); });
            mCross = Load<Mesh>(Root + "Meshes/M_CrossQuad.asset"); mClod = Load<Mesh>(Root + "Meshes/M_BoneClod.asset");
            mEarth = Load<Material>(Root + "Materials/Bone_Earth.mat"); mDust = Load<Material>(Root + "Materials/Spawn_Grave_Dust.mat");
            mCrackG = Load<Material>(Root + "Materials/Spawn_Grave_Crack.mat"); mEmber = Load<Material>(Root + "Materials/Spawn_Ember.mat");

            // the swing band: an annulus r 0.3..1 in local XZ; UV.x = angle (0.5 = +Z, rising toward +X), UV.y = r
            var mb = new MB(); const int N = 128;
            for (int i = 0; i < N; i++)
            {
                float a0 = Mathf.Lerp(-Mathf.PI, Mathf.PI, (float)i / N), a1 = Mathf.Lerp(-Mathf.PI, Mathf.PI, (float)(i + 1) / N);
                float u0 = (float)i / N, u1 = (float)(i + 1) / N;
                Vector3 P(float a, float r) => new(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r);
                mb.QuadUV(P(a0, 0.3f), P(a0, 1f), P(a1, 1f), P(a1, 0.3f), new Vector2(u0, 0.3f), new Vector2(u0, 1f), new Vector2(u1, 1f), new Vector2(u1, 0.3f));
            }
            mRing = mb.Build("M_SwingRing");

            mSword = SwingMat("Swing_Sword", 0.86f, 0.05f, 0f, 0f, 0.6f, 1f, 0.8f);                 // thin crescent
            mAxe = SwingMat("Swing_Axe", 0.5f, 0.05f, 1.0f, 0.9f, 0.85f, 1.6f, 2.2f);   // the body carries it: thick, torn inner edge, dark smear          // wide, ragged inner edge, a little dark smear
            mGreat = SwingMat("Swing_Great", 0.48f, 0.07f, 0.12f, 0.85f, 0.78f, 1f, 1.1f);          // thick, dark after-smear behind the bright rim

            Color st = Hex("98A3AE"), stC = Hex("EEF2F6"), stE = Hex("2B3036");
            mThrust = Sprite("Swing_Thrust", tStreak, stE, st * 1.1f, stC * 1.25f, 0.6f, 0.05f, 0.08f, 0.12f, 0.45f, 0.06f);
            mSpark = Sprite("Hit_Spark", tRadial, stE, st * 1.3f, stC * 1.4f, 0f, 0.3f, 0.2f, 0.1f, 0.45f, 0.1f);
            mFlash = Sprite("Hit_Flash", tRadial, stE, st, stC, 0f, 0.05f, 0.4f, 0.15f, 0.6f, 0.2f, 0, 1, false, 0, 0.7f);
            mPuff = Sprite("Hit_Puff", Tex(AI + "Shapes/Smoke17.png"), Hex("2A2826"), Hex("6E6A64"), Hex("A29C92"), 1f, 0.08f, 0.25f, 0.12f, 0.55f, 0.2f, 0.2f, 1.3f, false, 0, 0.7f);
            mLine = Sprite("Hit_CritLine", tStreak, stE, st * 1.3f, stC * 1.6f, 0f, 0.05f, 0.06f, 0.1f, 0.4f, 0.06f);
            mDrop = Sprite("Blood_Drop", tRadial, Hex("1A0203"), Hex("4A0608"), Hex("6E0C0E"), 1f, 0.25f, 0.15f, 0.1f, 0.5f, 0.1f);
            mSplat = Sprite("Blood_Splat", tRadial, Hex("1E0304"), Hex("3A0507"), Hex("520A0C"), 1f, 0.25f, 0.18f, 0.12f, 0.5f, 0.12f, 0.75f, 2.2f, false, 0, 0.85f, true);
            mMaceRing = Sprite("Mace_Ring", tShock, stE, st * 1.1f, stC * 1.2f, 0.6f, 0.1f, 0.25f, 0.06f, 0.55f, 0.2f, 0.3f, 2f, false, 0, 1f, true);
            mMaceFlash = Sprite("Mace_Flash", tRadial, stE, st * 0.9f, stC, 0f, 0.1f, 0.45f, 0.2f, 0.65f, 0.2f, 0, 1, false, 0, 0.55f, true);
            mMaceDrop = Sprite("Mace_Drop", tRadial, stE, st * 1.2f, stC * 1.3f, 0f, 0.25f, 0.2f, 0.1f, 0.45f, 0.1f);
            mShock = Sprite("Mace_Shock", tRing, stE, st * 1.2f, stC * 1.3f, 0.4f, 0.1f, 0.25f, 0.06f, 0.55f, 0.2f);
            mJolt = Sprite("Mace_Jolt", tShock, stE, st * 1.2f, stC * 1.3f, 0.5f, 0.1f, 0.25f, 0.06f, 0.55f, 0.2f);
            mWeight = Sprite("Mace_Weight", tRadial, Hex("0A0908"), Hex("1C1A18"), Hex("2A2724"), 1f, 0.1f, 0.4f, 0.2f, 0.6f, 0.2f, 0, 1, false, 0, 0.6f);
            mCrater = Sprite("Mace_Crater", tRadial, Hex("1E1913"), Hex("110E0B"), Hex("0A0806"), 1f, 0.02f, 0.35f, 0.25f, 0.6f, 0.25f, 0.45f, 2.4f, false, 0, 0.85f, true);
            mChip = Load<Mesh>(Root + "Meshes/M_BoneChip.asset");
            mGash = Sprite("Axe_Gash", tCrack, Hex("140405"), Hex("2E0608"), Hex("4A0A0C"), 1f, 0.08f, 0.15f, 0.15f, 0.5f, 0.15f, 0.3f, 1.6f, false, 0, 0.9f, true);
        }

        static ParticleSystem Arc(GameObject g, Material m, float life, float headAt, float tailFrom, float tailAt, float fadeFrom, Vector3 at = default, Vector3 euler = default)
            => Add(g, new P
            {
                name = "fin_arc", mat = m, mesh = mRing, mode = Mode.Mesh, burst = 1, duration = 1f, life = V(life), size = V(1f), at = at, euler = euler,
                // R = head, G = brightness, B = tail, A = opacity
                col = GS(L(life), G(0, 0, 1, 0, 1, headAt, 1, 1, 0, 1, tailFrom, 1, 1, 0.02f, 1, fadeFrom, 1, 1, 0.75f, 0.8f, tailAt, 1, 1, 1, 0)),
            });

        // ================================================================== sword: thin, fast crescent; thrust streak

        static void Sword()
        {
            var g = NewRoot("swing_sword");   // at chest height, +Z = aim; scale = reach; _ArcDeg = arc
            Arc(g, mSword, 0.28f, 0.08f, 0.09f, 0.27f, 0.16f);
            SaveFx(g, "swing_sword");

            g = NewRoot("swing_sword_thrust");   // a straight streak 3.4 m along +Z at scale 1 (scale = reach / 3.4), 0.9 m wide band
            Add(g, new P { name = "fin_streak", mat = mThrust, mesh = mCross, mode = Mode.Mesh, burst = 1, life = V(0.3f), size3 = new Vector3(0.45f, 0.45f, 3.4f), at = new Vector3(0, 0, 1.7f),
                sizeZ = C(0, 0.35f, 0.25f, 1f, 1, 1.04f), col = GE(0, 0.35f, 0.15f, 1f, 0.45f, 1f, 1f, 0.1f) });
            Add(g, new P { name = "fin_tip", mat = mFlash, burst = 1, delay = 0.05f, life = V(0.14f), size = V(0.6f), at = new Vector3(0, 0, 3.3f), sizeCurve = C(0, 0.4f, 0.3f, 1, 1, 1.1f), col = GA(0, 1, 1, 0) });
            SaveFx(g, "swing_sword_thrust");
        }

        // ================================================================== axe: wide ragged sweep; vertical chop wedge with a ground gash

        static void Axe()
        {
            var g = NewRoot("swing_axe");   // at 0.9 m, +Z = aim; scale = reach
            Arc(g, mAxe, 0.42f, 0.13f, 0.14f, 0.4f, 0.26f);
            SaveFx(g, "swing_axe");

            g = NewRoot("swing_axe_chop");   // at the hero's feet, +Z = aim; scale = reach / 2.6. A vertical wedge from overhead to the front
            Arc(g, mAxe, 0.36f, 0.09f, 0.1f, 0.34f, 0.22f, new Vector3(0, 1.45f, 0), new Vector3(0, 0, 90f));
            Add(g, new P { name = "gash", mat = mGash, mode = Mode.Decal, burst = 1, delay = 0.08f, duration = 1f, life = V(0.8f), size = V(1.7f), height = 0.8f, at = new Vector3(0, 0, 1.9f),
                sizeCurve = C(0, 0.6f, 0.2f, 1f, 1, 1.05f), col = G(0, 0.3f, 1, 1, 1, 0.15f, 1, 1, 1, 1, 0.6f, 1, 1, 1, 1, 1, 0.7f, 1, 1, 0) });
            Add(g, new P { name = "dust", mat = mDust, burst = 3, delay = 0.09f, shape = Shape.Sphere, radius = 0.2f, at = new Vector3(0, 0.15f, 2.2f), speed = new Vector2(0.6f, 1.4f), drag = 3f,
                life = new Vector2(0.5f, 0.7f), size = new Vector2(0.5f, 0.8f), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360), sizeCurve = C(0, 0.5f, 1, 1.3f), col = GA(0, 0, 0.1f, 0.6f, 1, 0) });
            SaveFx(g, "swing_axe_chop");
        }

        // ================================================================== mace: no arc; a drop, a blunt burst, a ground ring

        static void Mace()
        {
            // round 20 polish (owner: "maybe with extra polishing on the mace"): heavier, still serious. The blow lands 0.07 s
            // after the play (Core plays it on the hit frame); before that, a weight streak drops onto the spot.
            var g = NewRoot("mace_blow");   // on the ground where the blow lands, +Z = aim
            // round 24 (owner note 7: "a drop that comes down before the effect"): the drop and weight streaks are gone; the blow
            // starts at the impact (GMFxBlade plays this at the moment the head reaches the ground)
            Add(g, new P { name = "fin_burst", mat = mMaceRing, mode = Mode.Decal, burst = 1, life = V(0.24f), size = V(1.5f), height = 1.2f, sizeCurve = C(0, 0.25f, 1, 1f),
                col = GA(0, 1, 0.5f, 0.85f, 1, 0) });
            Add(g, new P { name = "fin_flash", mat = mMaceFlash, mode = Mode.Decal, burst = 1, life = V(0.12f), size = V(1.0f), height = 1.2f, col = GA(0, 1, 1, 0) });
            Add(g, new P { name = "crater", mat = mCrater, mode = Mode.Decal, burst = 1, duration = 1f, life = V(0.8f), size = V(0.9f), height = 1f, rot = new Vector2(0, 360),
                sizeCurve = C(0, 0.5f, 0.12f, 1f, 1, 1f), col = GA(0, 1, 0.6f, 1, 1, 0) });
            Add(g, new P { name = "dust", mat = mDust, burst = 6, spread = true, shape = Shape.Circle, radius = 0.2f, thickness = 0, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.15f, 0),
                speed = new Vector2(2.0f, 2.8f), drag = 4f, vel = new Vector3(0, 0.3f, 0), life = new Vector2(0.5f, 0.7f), size = new Vector2(0.5f, 0.75f), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360),
                sizeCurve = C(0, 0.5f, 1, 1.3f), col = GA(0, 0, 0.1f, 0.7f, 1, 0) });
            Add(g, new P { name = "chips", mat = mEarth, mesh = mChip, mode = Mode.Mesh, burst = 3, shape = Shape.Cone, angle = 50f, radius = 0.15f, shapeEuler = new Vector3(-90, 0, 0),
                speed = new Vector2(1.8f, 2.8f), gravity = 1.2f, life = new Vector2(0.35f, 0.5f), size = new Vector2(0.05f, 0.09f), size3 = new Vector3(0.8f, 0.7f, 1.3f),
                rot3 = true, rotB = new Vector3(360, 360, 360), spin3 = new Vector3(400, 300, 0), sizeCurve = C(0, 1, 0.8f, 1, 1, 0.3f), col = GA(0, 1, 1, 1) });
            SaveFx(g, "mace_blow");

            // the ground ring of the smash, the slam and the quake: radius 1.6 m at scale 1 (scale = radius / 1.6), so every
            // piece that reaches "the radius" is drawn at the true radius. Starts 0.07 s in, with the blow's impact.
            const float D = 0f;   // round 24: played at the ground contact
            g = NewRoot("mace_ring");
            Add(g, new P { name = "fin_ring", mat = mMaceRing, mode = Mode.Decal, burst = 1, delay = D, life = V(0.45f), size = V(3.56f), height = 1.4f, sizeCurve = C(0, 0.08f, 0.55f, 1f, 1, 1.03f),
                col = G(0, 1, 1.2f, 1, 1, 0.5f, 1, 1, 1, 0.9f, 1, 0.4f, 1, 1, 0) });
            Add(g, new P { name = "fin_flash", mat = mMaceFlash, mode = Mode.Decal, burst = 1, delay = D, life = V(0.14f), size = V(1.6f), height = 1.2f, col = GA(0, 1, 1, 0) });
            Add(g, new P { name = "crater", mat = mCrater, mode = Mode.Decal, burst = 1, delay = D, duration = 1f, life = V(1.6f), size = V(1.7f), height = 1.2f, rot = new Vector2(0, 360),
                sizeCurve = C(0, 0.4f, 0.06f, 1f, 1, 1.02f), col = GS(L(1.6f), GA(0, 1, 0.9f, 1, 1.6f, 0)) });
            // the crack runs out to the true radius in 0.15 s (the grave crack's cracks reach 0.92 of the decal's half size)
            Add(g, new P { name = "crack", mat = mCrackG, mode = Mode.Decal, burst = 1, delay = D, duration = 1f, life = V(1.6f), size = V(3.5f), height = 1.2f, rot = new Vector2(0, 360),
                sizeCurve = C(0, 0.35f, 0.1f, 1f, 1, 1.02f), col = GS(L(1.6f), G(0, 0.25f, 1, 1, 1, 0.15f, 1, 1, 1, 1, 0.9f, 1, 1, 1, 1, 1.6f, 0.7f, 1, 1, 0)) });
            // a thick dust ring that rolls out to the radius and settles there
            Add(g, new P { name = "dust", mat = mDust, burst = 16, delay = D, spread = true, shape = Shape.Circle, radius = 0.35f, thickness = 0, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.25f, 0),
                speed = new Vector2(5.2f, 6.0f), drag = 4.2f, vel = new Vector3(0, 0.3f, 0), life = new Vector2(0.9f, 1.2f), size = new Vector2(0.9f, 1.25f), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360), spin = new Vector2(-30, 30),
                sizeCurve = C(0, 0.35f, 0.3f, 1, 1, 1.5f), col = GA(0, 0, 0.06f, 0.85f, 0.55f, 0.5f, 1, 0) });
            Add(g, new P { name = "stones", mat = mEarth, mesh = mClod, mode = Mode.Mesh, burst = 8, delay = D, shape = Shape.Cone, angle = 50f, radius = 0.4f, shapeEuler = new Vector3(-90, 0, 0),
                speed = new Vector2(2.8f, 4.4f), gravity = 1.1f, life = new Vector2(0.55f, 0.8f), size = new Vector2(0.09f, 0.18f), size3 = new Vector3(1f, 0.8f, 1.1f),
                rot3 = true, rotB = new Vector3(360, 360, 360), spin3 = new Vector3(260, 340, 0), sizeCurve = C(0, 1, 0.85f, 1, 1, 0.3f), col = GA(0, 1, 1, 1) });
            Add(g, new P { name = "chips", mat = mEarth, mesh = mChip, mode = Mode.Mesh, burst = 6, delay = D, shape = Shape.Cone, angle = 70f, radius = 0.3f, shapeEuler = new Vector3(-90, 0, 0),
                speed = new Vector2(2.4f, 4.0f), gravity = 1.3f, life = new Vector2(0.4f, 0.6f), size = new Vector2(0.05f, 0.1f), size3 = new Vector3(0.8f, 0.7f, 1.3f),
                rot3 = true, rotB = new Vector3(360, 360, 360), spin3 = new Vector3(420, 300, 0), sizeCurve = C(0, 1, 0.8f, 1, 1, 0.3f), col = GA(0, 1, 1, 1) });
            SaveFx(g, "mace_ring");

            // round 24: a ring blow whose head never reached the ground: the shock line and flash only (no crack, crater, stones)
            g = NewRoot("mace_shock");
            Add(g, new P { name = "fin_ring", mat = mMaceRing, mode = Mode.Decal, burst = 1, life = V(0.45f), size = V(3.56f), height = 1.4f, sizeCurve = C(0, 0.08f, 0.55f, 1f, 1, 1.03f),
                col = G(0, 1, 1.2f, 1, 1, 0.5f, 1, 1, 1, 0.9f, 1, 0.4f, 1, 1, 0) });
            Add(g, new P { name = "fin_flash", mat = mMaceFlash, mode = Mode.Decal, burst = 1, life = V(0.14f), size = V(1.6f), height = 1.2f, col = GA(0, 1, 1, 0) });
            SaveFx(g, "mace_shock");

            // round 24: the cross and backhand blows (no ground contact): a blunt round burst at the blow's height, facing the camera
            g = NewRoot("mace_blunt");
            Add(g, new P { name = "fin_shock", mat = mShock, burst = 1, life = V(0.2f), size = V(1.3f), sizeCurve = C(0, 0.3f, 1, 1f), col = GA(0, 1, 0.5f, 0.8f, 1, 0) });
            Add(g, new P { name = "fin_flash", mat = mFlash, burst = 1, life = V(0.1f), size = V(0.7f), col = GA(0, 1, 1, 0) });
            Add(g, new P { name = "dust", mat = mDust, burst = 3, shape = Shape.Sphere, radius = 0.2f, speed = new Vector2(0.8f, 1.6f), drag = 3f,
                life = new Vector2(0.4f, 0.6f), size = new Vector2(0.35f, 0.55f), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360), sizeCurve = C(0, 0.5f, 1, 1.3f), col = GA(0, 0, 0.1f, 0.6f, 1, 0) });
            SaveFx(g, "mace_blunt");
        }

        // ================================================================== greatsword: thick lingering half-ring; dust wave

        static void Greatsword()
        {
            var g = NewRoot("swing_greatsword");   // at chest height, +Z = aim; scale = reach; arc 200 / 220 / 360
            Arc(g, mGreat, 0.62f, 0.2f, 0.26f, 0.6f, 0.42f);
            SaveFx(g, "swing_greatsword");

            g = NewRoot("gs_dust_wave");   // on the ground, +Z = aim; scale = reach: low dust along the cut's 220-degree front
            var ps = Add(g, new P { name = "dust", mat = mDust, burst = 16, spread = true, delay = 0.05f, shape = Shape.Circle, radius = 0.85f, thickness = 0, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.15f, 0),
                speed = new Vector2(1.2f, 2.0f), drag = 2.5f, vel = new Vector3(0, 0.25f, 0), life = new Vector2(0.8f, 1.1f), size = new Vector2(0.45f, 0.7f), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360),
                sizeCurve = C(0, 0.5f, 0.4f, 1, 1, 1.5f), col = GA(0, 0, 0.1f, 0.65f, 0.6f, 0.4f, 1, 0) });
            var sh = ps.shape; sh.arc = 220f; sh.rotation = new Vector3(90f, 0f, -20f);   // centred on +Z (checked in the shots)
            SaveFx(g, "gs_dust_wave");
        }

        // ================================================================== hit marks

        static void Hits()
        {
            // the finish's mark: a short spark (Tempered; Lordly adds embers) or a puff (Worn grey; Ancient Domain smoke)
            void Spark(string key, bool embers)
            {
                var g = NewRoot(key);   // at the foe's chest, +Z = away from the hero
                Add(g, new P { name = "fin_sparks", mat = mSpark, mode = Mode.Stretch, stretch = 6f, burst = 5, shape = Shape.Cone, angle = 40f, radius = 0.05f,
                    speed = new Vector2(4f, 7f), drag = 2f, life = new Vector2(0.12f, 0.2f), size = V(0.045f), col = GA(0, 1, 1, 0) });
                Add(g, new P { name = "fin_flash", mat = mFlash, burst = 1, life = V(0.08f), size = V(0.4f), col = GA(0, 1, 1, 0) });
                if (embers) Add(g, new P { name = "embers", mat = mEmber, burst = 3, shape = Shape.Sphere, radius = 0.1f, speed = new Vector2(0.4f, 1.0f), vel = new Vector3(0, 0.8f, 0),
                    life = new Vector2(0.4f, 0.6f), size = new Vector2(0.04f, 0.06f), col = GA(0, 1, 0.6f, 1, 1, 0) });
                SaveFx(g, key);
            }
            Spark("hit_spark", false); Spark("hit_spark_lordly", true);

            var p = NewRoot("hit_puff");
            Add(p, new P { name = "fin_puff", mat = mPuff, burst = 3, shape = Shape.Sphere, radius = 0.15f, speed = new Vector2(0.4f, 0.9f), drag = 2f, vel = new Vector3(0, 0.3f, 0.4f),
                life = new Vector2(0.4f, 0.6f), size = new Vector2(0.35f, 0.5f), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360), sizeCurve = C(0, 0.5f, 1, 1.4f), col = GA(0, 0, 0.1f, 0.8f, 1, 0) });
            SaveFx(p, "hit_puff");

            var c = NewRoot("hit_sword_crit");   // the sword's critical hit: a second thin bright line across the foe and a short spark
            Add(c, new P { name = "fin_line", mat = mLine, burst = 1, life = V(0.2f), size3 = new Vector3(1.5f, 0.07f, 1f), size = V(1f), rot = new Vector2(-55f, -35f),
                sizeX = C(0, 0.3f, 0.3f, 1f, 1, 1.05f), sizeY = C(0, 1, 1, 0.6f), col = GA(0, 1, 0.5f, 1, 1, 0) });
            Add(c, new P { name = "fin_sparks", mat = mSpark, mode = Mode.Stretch, stretch = 5f, burst = 4, shape = Shape.Sphere, radius = 0.05f,
                speed = new Vector2(3f, 5f), drag = 2f, life = new Vector2(0.1f, 0.16f), size = V(0.04f), col = GA(0, 1, 1, 0) });
            SaveFx(c, "hit_sword_crit");

            var b = NewRoot("hit_axe_blood");   // at the foe's chest, +Z = away from the hero: a fan of dark blood along the swing
            Add(b, new P { name = "drops", mat = mDrop, mode = Mode.Stretch, stretch = 2.2f, burst = 9, shape = Shape.Cone, angle = 32f, radius = 0.1f, shapeEuler = new Vector3(-12f, 0, 0),
                speed = new Vector2(2.8f, 5.0f), gravity = 1.6f, life = new Vector2(0.35f, 0.55f), size = new Vector2(0.06f, 0.11f), col = GA(0, 1, 0.7f, 1, 1, 0) });
            Add(b, new P { name = "splat", mat = mSplat, mode = Mode.Decal, burst = 1, delay = 0.18f, duration = 1f, life = V(1.0f), size = V(1.1f), height = 1.6f, at = new Vector3(0, -1.05f, 1.0f),
                rot = new Vector2(0, 360), sizeCurve = C(0, 0.4f, 0.15f, 1f, 1, 1.05f), col = G(0, 0.4f, 1, 1, 1, 0.15f, 1, 1, 1, 1, 0.7f, 1, 1, 1, 1, 1, 0.6f, 1, 1, 0) });
            SaveFx(b, "hit_axe_blood");

            var d = NewRoot("bleed_drip");   // at the foe's feet: a drop or two, a small dark mark that stays a moment
            Add(d, new P { name = "drops", mat = mDrop, burst = 2, shape = Shape.Sphere, radius = 0.15f, at = new Vector3(0, 0.9f, 0), speed = V(0f), gravity = 1.4f,
                life = new Vector2(0.3f, 0.4f), size = new Vector2(0.05f, 0.07f), col = GA(0, 1, 0.8f, 1, 1, 0) });
            Add(d, new P { name = "mark", mat = mSplat, mode = Mode.Decal, burst = 1, delay = 0.3f, duration = 1f, life = V(1.2f), size = V(0.55f), height = 0.8f, rot = new Vector2(0, 360),
                sizeCurve = C(0, 0.5f, 0.1f, 1f, 1, 1f), col = G(0, 0.5f, 1, 1, 1, 0.1f, 1, 1, 1, 1, 0.7f, 1, 1, 1, 1, 1, 0.6f, 1, 1, 0) });
            SaveFx(d, "bleed_drip");

            // at the foe's feet: a jolt (a thick ring snapping out round its middle, a thin one at its knees) and dust shaken off
            // its body that falls away; 8 particles. Round 20 polish: was one thin ring and three puffs at the feet.
            var s = NewRoot("hit_mace_stagger");
            Add(s, new P { name = "fin_jolt", mat = mJolt, mode = Mode.Flat, burst = 1, life = V(0.2f), size = V(1.7f), at = new Vector3(0, 1.0f, 0), sizeCurve = C(0, 0.3f, 0.35f, 0.95f, 1, 1.05f), col = GA(0, 1, 0.45f, 0.85f, 1, 0) });
            Add(s, new P { name = "fin_jolt2", mat = mShock, mode = Mode.Flat, burst = 1, delay = 0.03f, life = V(0.18f), size = V(1.2f), at = new Vector3(0, 0.45f, 0), sizeCurve = C(0, 0.4f, 1, 1f), col = GA(0, 0.8f, 1, 0) });
            Add(s, new P { name = "shaken", mat = mDust, burst = 4, shape = Shape.Sphere, radius = 0.32f, thickness = 0.4f, at = new Vector3(0, 1.05f, 0), speed = new Vector2(0.7f, 1.3f), drag = 2.2f, gravity = 0.25f,
                life = new Vector2(0.55f, 0.8f), size = new Vector2(0.32f, 0.48f), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360), sizeCurve = C(0, 0.4f, 0.3f, 1, 1, 1.4f), col = GA(0, 0, 0.08f, 0.75f, 1, 0) });
            Add(s, new P { name = "dust", mat = mDust, burst = 2, shape = Shape.Circle, radius = 0.3f, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.15f, 0), speed = new Vector2(0.8f, 1.4f), drag = 3f,
                life = new Vector2(0.4f, 0.6f), size = new Vector2(0.45f, 0.65f), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360), sizeCurve = C(0, 0.5f, 1, 1.3f), col = GA(0, 0, 0.1f, 0.65f, 1, 0) });
            SaveFx(s, "hit_mace_stagger");

            var k = NewRoot("hit_gs_push");   // at the foe's feet, +Z = away from the hero: thrown back
            Add(k, new P { name = "dust", mat = mDust, burst = 5, shape = Shape.Cone, angle = 30f, radius = 0.25f, at = new Vector3(0, 0.15f, 0), speed = new Vector2(2.5f, 4.0f), drag = 3.5f, vel = new Vector3(0, 0.3f, 0),
                life = new Vector2(0.5f, 0.8f), size = new Vector2(0.5f, 0.8f), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360), sizeCurve = C(0, 0.5f, 1, 1.5f), col = GA(0, 0, 0.1f, 0.7f, 1, 0) });
            Add(k, new P { name = "streaks", mat = mDust, mode = Mode.Stretch, stretch = 3f, burst = 3, shape = Shape.Sphere, radius = 0.3f, at = new Vector3(0, 0.6f, 0),
                vel = new Vector3(0, 0, 4f), speed = V(0f), life = V(0.25f), size = V(0.25f), col = GA(0, 0.6f, 1, 0) });
            SaveFx(k, "hit_gs_push");
        }
    }
}
