using UnityEditor;
using UnityEngine;
using static Gravemarch.FXEditor.GMFxKit;

namespace Gravemarch.FXEditor
{
    /// Round 21 (Core C's places on the field, docs/core_c_state_r21.md section 4): urn_break, shrine_dark, altar_wake,
    /// altar_awake, altar_pact (blood, crimson), altar_pact_due (the Pact of the Due, ember-gold), reliquary_guard.
    /// Sigil/ prefabs, played by Core C through FxPool at scale 1. No scripts, no lights, shared materials.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxPlaces.BuildOnly   (GMFxBuild.Build also calls BuildAll)
    public static class GMFxPlaces
    {
        static Vector2 V(float a) => new(a, a);
        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        static T Load<T>(string path) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (!a) Debug.LogError("[GMFxPlaces] MISSING " + path); return a; }
        const string AltarSrc = "Assets/Synty/PolygonDarkFortress/Prefabs/Props/SM_Prop_Altar_01.prefab";
        /// The altar's top (measured from the prop at build time) and Core C's altar radius.
        static float altarTop = 1.0f; const float AltarRadius = 1.7f;
        public static string Report = "";

        public static void BuildOnly()
        {
            foreach (var f in new[] { "Textures", "Meshes", "Materials", "Sigil" }) Folder(f);
            BuildAll();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[GMFxPlaces] done " + Report);
        }

        public static void BuildAll()
        {
            if (!noiseTex) noiseTex = Load<Texture2D>(Root + "Textures/T_Noise.asset");
            var alt = Load<GameObject>(AltarSrc);
            if (alt)
            {
                var go = (GameObject)Object.Instantiate(alt); go.transform.position = Vector3.zero;
                var rs = go.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                // Core C plays the altar at scale 1.1
                altarTop = b.max.y * 1.1f; Report = $"altar size {b.size * 1.1f}, top {altarTop:0.00}";
                Object.DestroyImmediate(go);
            }
            Urn(); ShrineDark(); Altar(); Reliquary();
        }

        static Material BoneLike(string name, Color tip, Color body, Color root)
        {
            var m = new Material(Shader.Find("Gravemarch/FX/Bone")) { name = name };
            m.SetColor("_ColorTip", tip); m.SetColor("_ColorBody", body); m.SetColor("_ColorRoot", root);
            m.SetFloat("_RootTop", 0.3f); m.SetFloat("_TipFrom", 0.62f); m.SetFloat("_Variation", 0.25f); m.SetFloat("_Grain", 0.1f);
            m.SetColor("_Emission", Color.black); m.SetFloat("_EmissionStrength", 0f); m.SetFloat("_Smoothness", 0.2f);
            return Save(m, Root + "Materials/" + name + ".mat");
        }

        // ================================================================== urn_break: clay shards, grave dust, a soul wisp (the XP)

        static void Urn()
        {
            var mClay = BoneLike("Place_UrnShard", Hex("8A7560"), Hex("6E5C4A"), Hex("3E3328"));
            var mChip = Load<Mesh>(Root + "Meshes/M_BoneChip.asset"); var mClod = Load<Mesh>(Root + "Meshes/M_BoneClod.asset");
            var mDust = Load<Material>(Root + "Materials/Spawn_Grave_Dust.mat");
            var tRadial = Load<Texture2D>(Root + "Textures/T_Radial.asset");
            var mWisp = Sprite("Place_SoulWisp", tRadial, Hex("2E4E48"), Hex("9CCFC2") * 1.3f, Hex("E6FBF4") * 1.5f, 0f, 0.15f, 0.35f, 0.12f, 0.5f, 0.15f);
            var mMote = Sprite("Place_SoulMote", tRadial, Hex("2E4E48"), Hex("9CCFC2") * 1.4f, Hex("E6FBF4") * 1.6f, 0f, 0.35f, 0.25f, 0.1f, 0.45f, 0.1f);

            var g = NewRoot("urn_break");   // at the urn's feet; any yaw
            var sh = Add(g, new P { name = "shards", mat = mClay, mesh = mChip, mode = Mode.Mesh, burst = 10, shape = Shape.Sphere, radius = 0.22f, at = new Vector3(0, 0.45f, 0),
                speed = new Vector2(1.8f, 3.4f), gravity = 1.4f, life = new Vector2(0.55f, 0.8f), size = new Vector2(0.07f, 0.14f), size3 = new Vector3(1.1f, 0.5f, 1.5f),
                rot3 = true, rotB = new Vector3(360, 360, 360), spin3 = new Vector3(420, 300, 0), sizeCurve = C(0, 1, 0.85f, 1, 1, 0.2f), col = GA(0, 1, 1, 1) });
            { var r = sh.GetComponent<ParticleSystemRenderer>(); r.SetMeshes(new[] { mChip, mClod }); }
            Add(g, new P { name = "dust", mat = mDust, burst = 5, shape = Shape.Sphere, radius = 0.25f, at = new Vector3(0, 0.4f, 0), speed = new Vector2(0.6f, 1.3f), drag = 3f, vel = new Vector3(0, 0.25f, 0),
                life = new Vector2(0.8f, 1.2f), size = new Vector2(0.5f, 0.8f), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360), sizeCurve = C(0, 0.5f, 1, 1.5f), col = GA(0, 0, 0.08f, 0.75f, 1, 0) });
            // the soul that was kept in it: a pale wisp that rises and thins out (the XP), with four motes trailing
            Add(g, new P { name = "wisp", mat = mWisp, burst = 1, delay = 0.12f, at = new Vector3(0, 0.55f, 0), speed = V(0f), vel = new Vector3(0, 1.3f, 0), life = V(1.1f), size = V(0.32f),
                sizeCurve = C(0, 0.4f, 0.25f, 1f, 1, 0.5f), col = GA(0, 0, 0.15f, 0.7f, 0.7f, 0.45f, 1, 0) });
            Add(g, new P { name = "motes", mat = mMote, burst = 4, delay = 0.15f, shape = Shape.Sphere, radius = 0.15f, at = new Vector3(0, 0.55f, 0), speed = new Vector2(0.1f, 0.3f), vel = new Vector3(0, 1.0f, 0),
                life = new Vector2(0.8f, 1.2f), size = new Vector2(0.04f, 0.07f), col = GA(0, 1, 0.6f, 1, 1, 0) });
            SavePrefab(g, "Sigil", "urn_break");
        }

        // ================================================================== shrine_dark: the dormant shrine spot

        /// The same rim, runes and track as shrine_circle (so the wake reads as the same circle lighting up), drawn cold and dim:
        /// slate grey line work over a dark disc, the runes barely there and turning very slowly, a cold mote now and then.
        /// Held: particle life 900 s. Stop with linger 0 when the shrine wakes, then play shrine_circle at the same spot.
        static void ShrineDark()
        {
            var tRing = Load<Texture2D>(Root + "Textures/T_ShrineRing.asset"); var tRunes = Load<Texture2D>(Root + "Textures/T_ShrineRunes.asset");
            var tBand = Load<Texture2D>(Root + "Textures/T_ShrineBand.asset"); var tDisc = Load<Texture2D>(Root + "Textures/T_ShrineDisc.asset");
            var tRadial = Load<Texture2D>(Root + "Textures/T_Radial.asset");
            Color sl = Hex("4C5660"), dk = Hex("070608");
            var mDark = Sprite("ShrineDark_Disc", tDisc, dk, dk, dk, 1f, 0f, 0.3f, 0.2f, 0.6f, 0.2f, 0, 1, false, 0, 0.42f, true);
            var mTrack = Sprite("ShrineDark_Track", tBand, dk, dk, dk, 1f, 0.05f, 0.2f, 0.2f, 0.6f, 0.2f, 0, 1, false, 0, 0.7f, true);
            var mRing = Sprite("ShrineDark_Ring", tRing, sl * 0.4f, sl * 0.85f, Hex("7E8A96"), 0.85f, 0.1f, 0.22f, 0.05f, 0.55f, 0.2f, 0.35f, 2f, false, 0, 0.8f, true);
            var mRunes = Sprite("ShrineDark_Runes", tRunes, sl * 0.3f, sl * 0.6f, Hex("66727E"), 0.85f, 0.1f, 0.22f, 0.05f, 0.6f, 0.2f, 0.45f, 2f, false, 0, 0.55f, true);
            var mMote = Sprite("ShrineDark_Mote", tRadial, sl * 0.4f, Hex("8A98A8"), Hex("C6D2DE"), 0f, 0.35f, 0.25f, 0.1f, 0.45f, 0.1f);
            const float S = 13f, Hh = 2.4f, Life = 900f;
            P Decal(string name, Material m, float spin, float fudge, Gradient col) => new P { name = name, mat = m, mode = Mode.Decal, burst = 1, duration = 1f, life = V(Life), size = V(S), height = Hh,
                rot = V(0f), spin = V(spin), fudge = fudge, col = col };
            var hold = GS(L(Life), GA(0, 0, 1.0f, 1, Life, 1));
            var g = NewRoot("shrine_dark");
            Add(g, Decal("dark", mDark, 0f, 3f, hold));
            Add(g, Decal("track", mTrack, 0f, 2f, hold));
            Add(g, Decal("ring", mRing, 0f, -1f, hold));
            Add(g, Decal("runes", mRunes, 1f, 0f, GS(L(Life), G(0, 0.4f, 0.8f, 1, 0, 1.5f, 0.85f, 0.8f, 1, 1, Life, 0.85f, 0.8f, 1, 1))));   // eroded by noise: worn, broken glyphs
            Add(g, new P { name = "motes", mat = mMote, loop = true, duration = 10f, rate = 0.6f, shape = Shape.Circle, radius = 6f, thickness = 0.02f, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.1f, 0),
                speed = V(0f), vel = new Vector3(0, 0.3f, 0), life = new Vector2(2.4f, 3.2f), size = new Vector2(0.06f, 0.1f), sizeCurve = C(0, 0.6f, 0.3f, 1, 1, 0.5f), col = GA(0, 0, 0.25f, 0.7f, 0.7f, 0.5f, 1, 0), max = 4 });
            SavePrefab(g, "Sigil", "shrine_dark");
        }

        // ================================================================== the altar: wake, held awake, pacts

        static void Altar()
        {
            var tRing = Load<Texture2D>(Root + "Textures/T_Ring.asset"); var tRadial = Load<Texture2D>(Root + "Textures/T_Radial.asset");
            var tBeam = Load<Texture2D>(Root + "Textures/T_LootBeam.asset"); var tRunes = Load<Texture2D>(Root + "Textures/T_ShrineRunes.asset");
            var fire = Tex(AI + "Shapes/Fire12.png"); var smoke = Tex(AI + "Shapes/Smoke17.png");
            float ringSize = 2f * AltarRadius / 0.9f;   // T_Ring's line sits at 0.9 of the half size
            Vector3 top = new(0, altarTop, 0);

            // round 31 (spec r31 section 6: red is for elites and bosses): the altar's own colour and the blood pact, once crimson,
            // are now the lit ground's pale gold (GMFxGroundBuild); the Pact of the Due keeps its warmer ember-gold
            (Color e, Color m, Color c) crimson = (GMFxGroundBuild.Edge, GMFxGroundBuild.Mid * 1.3f, GMFxGroundBuild.Core * 1.5f), gold = (Hex("3A2006"), Hex("E0901E") * 1.4f, Hex("FFD890") * 1.5f);
            Material Fl(string n, (Color e, Color m, Color c) p) => Sprite("Place_" + n + "_Flame", fire, p.e, p.m, p.c, 0.2f, 0.12f, 0.3f, 0.12f, 0.5f, 0.25f, 0.35f, 1.4f);
            Material Em(string n, (Color e, Color m, Color c) p) => Sprite("Place_" + n + "_Ember", tRadial, p.e, p.m * 1.15f, p.c * 1.1f, 0f, 0.3f, 0.25f, 0.1f, 0.45f, 0.1f);
            Material Rg(string n, (Color e, Color m, Color c) p) => Sprite("Place_" + n + "_Ring", tRing, p.e, p.m, p.c, 0.5f, 0.1f, 0.25f, 0.06f, 0.55f, 0.2f, 0.3f, 2f, false, 0, 1f, true);
            Material Gl(string n, (Color e, Color m, Color c) p) => Sprite("Place_" + n + "_Glow", tRadial, p.e, p.m * 0.8f, p.c * 0.8f, 0f, 0.05f, 0.45f, 0.2f, 0.65f, 0.2f, 0, 1, false, 0, 0.45f, true);
            Material Sh(string n, (Color e, Color m, Color c) p) => Sprite("Place_" + n + "_Shaft", tBeam, p.e, p.m, p.c, 0f, 0.02f, 0.4f, 0.15f, 0.55f, 0.25f, 0, 1, false, 0, 0.85f);
            Material Ru(string n, (Color e, Color m, Color c) p) => Sprite("Place_" + n + "_Runes", tRunes, p.e, p.m, p.c, 0.5f, 0.1f, 0.22f, 0.05f, 0.6f, 0.2f, 0, 1, false, 0, 1f, true);
            var mSmoke = Sprite("Place_AltarSmoke", smoke, Hex("14120E"), Hex("26221C"), Hex("383228"), 1f, 0.1f, 0.25f, 0.12f, 0.55f, 0.2f, 0.3f, 1.3f, false, 0, 0.6f);

            // altar_wake (2.5 s, at the altar's foot): fire catches on the altar top, a crimson ring runs out to the altar's 1.7 m,
            // a flash, sparks, a puff of dark smoke
            var g = NewRoot("altar_wake");
            Add(g, new P { name = "flash", mat = Gl("AltarGold", crimson), mode = Mode.Decal, burst = 1, life = V(0.5f), size = V(4.5f), height = 2.5f, col = GA(0, 1, 1, 0) });
            Add(g, new P { name = "ring", mat = Rg("AltarGold", crimson), mode = Mode.Decal, burst = 1, life = V(2.2f), size = V(ringSize), height = 2.5f, sizeCurve = CS(2.2f, 0, 0.15f, 0.35f, 1f, 2.2f, 1f),
                col = GS(L(2.2f), GA(0, 1, 1.4f, 1, 2.2f, 0)) });
            Add(g, new P { name = "flames", mat = Fl("AltarGold", crimson), mode = Mode.Upright, burst = 6, spread = true, delay = 0.05f, shape = Shape.Edge, radius = 0.85f, at = top + new Vector3(0, 0.55f, 0),
                speed = V(0f), vel = new Vector3(0, 0.7f, 0), life = new Vector2(0.9f, 1.3f), size = new Vector2(1.1f, 1.5f), size3 = new Vector3(0.75f, 1.3f, 1f), sheet = new Vector2Int(2, 2),
                sizeCurve = C(0, 0.3f, 0.2f, 1f, 1, 0.5f), col = G(0, 1, 1, 1, 0, 0.12f, 1, 1, 1, 0.95f, 0.6f, 0.85f, 0.8f, 1, 0.7f, 1, 0.3f, 0.4f, 1, 0) });
            Add(g, new P { name = "sparks", mat = Em("AltarGold", crimson), burst = 12, shape = Shape.Sphere, radius = 0.3f, at = top, speed = new Vector2(1.0f, 2.4f), vel = new Vector3(0, 1.4f, 0), drag = 1f,
                life = new Vector2(0.8f, 1.4f), size = new Vector2(0.04f, 0.07f), col = GA(0, 1, 0.6f, 1, 1, 0) });
            Add(g, new P { name = "smoke", mat = mSmoke, burst = 3, delay = 0.1f, shape = Shape.Sphere, radius = 0.3f, at = top + new Vector3(0, 0.3f, 0), speed = new Vector2(0.1f, 0.3f), vel = new Vector3(0, 0.8f, 0),
                life = new Vector2(1.4f, 1.9f), size = new Vector2(0.9f, 1.3f), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360), sizeCurve = C(0, 0.6f, 1, 1.6f), col = GA(0, 0, 0.15f, 0.55f, 1, 0) });
            SavePrefab(g, "Sigil", "altar_wake");

            // altar_awake (held while the altar is awake; play with a long life, stop with linger 0 at the pact): low crimson fire on
            // the top, a slow rise of embers, the crimson ring on the ground (replaces Core C's LineRenderer ring and point light)
            const float Hold = 900f;
            g = NewRoot("altar_awake");
            Add(g, new P { name = "ring", mat = Rg("AltarGold", crimson), mode = Mode.Decal, burst = 1, duration = 1f, life = V(Hold), size = V(ringSize), height = 2.5f, col = GS(L(Hold), GA(0, 0, 0.5f, 0.85f, Hold, 0.85f)) });
            Add(g, new P { name = "glow", mat = Gl("AltarGold", crimson), mode = Mode.Decal, burst = 1, duration = 1f, life = V(Hold), size = V(3.4f), height = 2.5f, col = GS(L(Hold), GA(0, 0, 0.5f, 0.6f, Hold, 0.6f)) });
            Add(g, new P { name = "flames", mat = Fl("AltarGold", crimson), mode = Mode.Upright, loop = true, duration = 2f, rate = 5f, shape = Shape.Edge, radius = 0.8f, at = top + new Vector3(0, 0.4f, 0),
                speed = V(0f), vel = new Vector3(0, 0.45f, 0), life = new Vector2(0.8f, 1.1f), size = new Vector2(0.75f, 1.05f), size3 = new Vector3(0.75f, 1.3f, 1f), sheet = new Vector2Int(2, 2),
                sizeCurve = C(0, 0.3f, 0.3f, 1f, 1, 0.4f), col = G(0, 1, 1, 1, 0, 0.15f, 1, 1, 1, 0.9f, 0.7f, 0.85f, 0.8f, 1, 0.6f, 1, 0.3f, 0.4f, 1, 0), max = 8 });
            Add(g, new P { name = "embers", mat = Em("AltarGold", crimson), loop = true, duration = 2f, rate = 4f, shape = Shape.Sphere, radius = 0.6f, at = top, speed = new Vector2(0.1f, 0.3f), vel = new Vector3(0, 0.9f, 0),
                life = new Vector2(1.2f, 1.8f), size = new Vector2(0.035f, 0.06f), col = GA(0, 1, 0.6f, 1, 1, 0), max = 9 });
            SavePrefab(g, "Sigil", "altar_awake");

            // altar_pact / altar_pact_due (2 s, at the altar's foot): the ring draws in to the altar, runes flare on the ground,
            // a shaft of light rises from the top, the fire on it gutters out in smoke
            void Pact(string key, string n, (Color e, Color m, Color c) p)
            {
                var pg = NewRoot(key);
                Add(pg, new P { name = "ring_in", mat = Rg(n, p), mode = Mode.Decal, burst = 1, life = V(0.55f), size = V(ringSize), height = 2.5f, sizeCurve = C(0, 1f, 1, 0.15f), col = G(0, 1, 1.3f, 1, 1, 1, 1, 1.3f, 1, 0.2f) });
                Add(pg, new P { name = "runes", mat = Ru(n, p), mode = Mode.Decal, burst = 1, delay = 0.35f, life = V(1.3f), size = V(5.2f), height = 2.5f, spin = V(-20f),
                    sizeCurve = C(0, 0.8f, 0.2f, 1f, 1, 1.03f), col = G(0, 1, 2.2f, 1, 0, 0.1f, 1, 2.2f, 1, 1, 0.5f, 1, 1.6f, 1, 0.9f, 1, 1, 1, 1, 0) });
                Add(pg, new P { name = "flare", mat = Fl(n, p), mode = Mode.Upright, burst = 5, spread = true, delay = 0.38f, shape = Shape.Edge, radius = 0.8f, at = top + new Vector3(0, 0.7f, 0),
                    speed = V(0f), vel = new Vector3(0, 1.4f, 0), life = new Vector2(0.5f, 0.7f), size = new Vector2(1.3f, 1.7f), size3 = new Vector3(0.75f, 1.35f, 1f), sheet = new Vector2Int(2, 2),
                    sizeCurve = C(0, 0.4f, 0.25f, 1f, 1, 0.6f), col = G(0, 1, 1, 1, 0, 0.1f, 1, 1, 1, 1, 0.5f, 0.85f, 0.8f, 1, 0.8f, 1, 0.3f, 0.4f, 1, 0) });
                Add(pg, new P { name = "shaft", mat = Sh(n, p), mode = Mode.Upright, burst = 1, delay = 0.4f, life = V(1.0f), size = V(1f), size3 = new Vector3(1.6f, 4.6f, 1f), at = top + new Vector3(0, 2.2f, 0),
                    sizeX = C(0, 1.1f, 0.3f, 1f, 1, 0.4f), sizeY = C(0, 0.4f, 0.2f, 1f, 1, 1.1f), col = GA(0, 0, 0.08f, 1, 0.5f, 0.7f, 1, 0) });
                Add(pg, new P { name = "flash", mat = Gl(n, p), burst = 1, delay = 0.4f, life = V(0.3f), size = V(2.6f), at = top + new Vector3(0, 0.3f, 0), col = GA(0, 1, 1, 0) });
                Add(pg, new P { name = "embers", mat = Em(n, p), burst = 14, delay = 0.4f, shape = Shape.Sphere, radius = 0.35f, at = top, speed = new Vector2(0.6f, 1.6f), vel = new Vector3(0, 1.8f, 0), drag = 0.8f,
                    life = new Vector2(0.9f, 1.4f), size = new Vector2(0.04f, 0.07f), col = GA(0, 1, 0.6f, 1, 1, 0) });
                Add(pg, new P { name = "smoke", mat = mSmoke, burst = 3, delay = 0.55f, shape = Shape.Sphere, radius = 0.25f, at = top + new Vector3(0, 0.25f, 0), speed = new Vector2(0.1f, 0.3f), vel = new Vector3(0, 0.6f, 0),
                    life = new Vector2(1.2f, 1.5f), size = new Vector2(0.7f, 1.0f), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360), sizeCurve = C(0, 0.6f, 1, 1.6f), col = GA(0, 0, 0.15f, 0.55f, 1, 0) });
                SavePrefab(pg, "Sigil", key);
            }
            Pact("altar_pact", "AltarGold", crimson);
            Pact("altar_pact_due", "Gold", gold);
        }

        // ================================================================== reliquary_guard: guarded treasure here

        /// Held over the sleeping Reliquary camp (at the chest, any yaw): a low, slow ground mist about 4.5 m round, a faint warm glow
        /// on the ground at the chest, a few gold motes rising off it. Stop with linger 1.5 when the camp wakes (the mist thins out).
        static void Reliquary()
        {
            var tRadial = Load<Texture2D>(Root + "Textures/T_Radial.asset"); var smoke = Tex(AI + "Shapes/Smoke17.png");
            var mMist = Sprite("Place_Mist", smoke, Hex("14181E"), Hex("2A303A"), Hex("3C4450"), 1f, 0.08f, 0.35f, 0.15f, 0.6f, 0.25f, 0.25f, 1.2f, false, 0, 0.8f);   // a cold shade on the ground: reads on lit paving
            var mGlow = Sprite("Place_RelGlow", tRadial, Hex("3A2206"), Hex("C08030") * 1.2f, Hex("F0C070") * 1.3f, 0f, 0.05f, 0.45f, 0.2f, 0.65f, 0.2f, 0, 1, false, 0, 0.5f, true);
            var mMote = Sprite("Place_RelMote", tRadial, Hex("3A2206"), Hex("E0A040") * 1.3f, Hex("FFE0A8") * 1.4f, 0f, 0.35f, 0.25f, 0.1f, 0.45f, 0.1f);
            var g = NewRoot("reliquary_guard");
            Add(g, new P { name = "mist", mat = mMist, mode = Mode.Flat, loop = true, duration = 6f, rate = 3f, shape = Shape.Circle, radius = 4.2f, thickness = 0.85f, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.5f, 0),
                speed = V(0f), vel = new Vector3(0.15f, 0.04f, 0.08f), life = new Vector2(4.5f, 6f), size = new Vector2(3.2f, 4.4f), rot = new Vector2(0, 360), spin = new Vector2(-6, 6),
                sizeCurve = C(0, 0.7f, 1, 1.2f), col = GA(0, 0, 0.35f, 0.9f, 0.7f, 0.8f, 1, 0), max = 20 });
            var pre = g.transform.Find("mist").GetComponent<ParticleSystem>().main; pre.prewarm = true;   // already lying there at 0:00
            // a dim slate ring at the camp's edge (where it wakes, 9 m from the chest is Core C's leash; the ring marks the camp, 4.6 m)
            var mEdge = Sprite("Place_RelEdge", Load<Texture2D>(Root + "Textures/T_Ring.asset"), Hex("0E1014"), Hex("4C5660"), Hex("7E8A96"), 0.85f, 0.1f, 0.22f, 0.05f, 0.55f, 0.2f, 0.4f, 2f, false, 0, 0.7f, true);
            Add(g, new P { name = "edge", mat = mEdge, mode = Mode.Decal, burst = 1, duration = 1f, life = V(900f), size = V(10.2f), height = 2f, spin = V(1.5f), col = GS(L(900f), G(0, 0.6f, 1, 1, 0, 0.8f, 0.6f, 1, 1, 0.8f, 900f, 0.6f, 1, 1, 0.8f)) });
            Add(g, new P { name = "glow", mat = mGlow, mode = Mode.Decal, burst = 1, loop = false, duration = 1f, life = V(900f), size = V(4.2f), height = 2f, col = GS(L(900f), GA(0, 0, 0.8f, 0.75f, 900f, 0.75f)) });
            Add(g, new P { name = "motes", mat = mMote, loop = true, duration = 4f, rate = 1.6f, shape = Shape.Sphere, radius = 0.6f, at = new Vector3(0, 0.6f, 0), speed = V(0f), vel = new Vector3(0, 0.5f, 0),
                life = new Vector2(1.8f, 2.6f), size = new Vector2(0.04f, 0.07f), col = GA(0, 0, 0.2f, 1, 0.7f, 0.7f, 1, 0), max = 6 });
            SavePrefab(g, "Sigil", "reliquary_guard");
        }
    }
}
