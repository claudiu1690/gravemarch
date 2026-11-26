using UnityEditor;
using UnityEngine;
using static Gravemarch.FXEditor.GMFxKit;

namespace Gravemarch.FXEditor
{
    /// Round 29: demon_portal (opens in 1 s, then held until GMFxPortal swaps it) and demon_portal_close (0.5 s). An upright
    /// ring 3 m across in the effect's local XY plane, its bottom on the ground; +Z is the way the demons come out. Ember orange
    /// and deep gold only. Owned textures only: All In 1 VFX Toolkit (Fire12, Smoke17), our own ring / radial masks and the
    /// rift scorch from spawn_rift. No lights.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxPortalBuild.BuildOnly
    public static class GMFxPortalBuild
    {
        static Vector2 V(float a) => new(a, a);
        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        public static void BuildOnly()
        {
            foreach (var f in new[] { "Textures", "Materials", "Sigil" }) Folder(f);
            BuildAll();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[GMFxPortalBuild] done");
        }

        public static void BuildAll()
        {
            if (!noiseTex) noiseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_Noise.asset");
            var tRadial = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_Radial.asset");
            var quad = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "Meshes/M_Quad.asset");
            var char_ = AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/Spawn_Rift_Char.mat");
            var fire = Tex(AI + "Shapes/Fire12.png"); var smoke = Tex(AI + "Shapes/Smoke17.png");

            // a thick ring of fire with a ragged, noise-broken outer edge (value 1 on the band's centre line)
            var tRing = MakeTex("T_PortalRing", 512, 512, (u, v) =>
            {
                float x = u - 0.5f, y = v - 0.5f, d = Mathf.Sqrt(x * x + y * y) * 2f, a = Mathf.Atan2(y, x) / 6.2831853f + 0.5f;
                float n = Fbm(a, d * 0.5f, 8, 3, 29);
                float w = 0.10f + 0.07f * n;
                float band = Mathf.Clamp01(1f - Mathf.Abs(d - 0.78f) / w);
                float outer = Mathf.Clamp01((0.93f + 0.06f * (n - 0.5f) - d) * 14f);
                return band * band * (3f - 2f * band) * outer;
            });
            // the dark inside of the ring, soft at its edge so the fire overlaps it
            var tCore = MakeTex("T_PortalCore", 256, 256, (u, v) => Mathf.Clamp01((0.8f - new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f) * 5f));

            Color dk = Hex("3A1404"), ember = Hex("F26A1C"), gold = Hex("E0A23A"), pale = Hex("FFDB96");
            var mRing = Sprite("Portal_Ring", tRing, dk, ember * 1.3f, pale * 1.5f, 0f, 0.12f, 0.22f, 0.22f, 0.66f, 0.2f, 0.75f, 2.6f);
            var mGold = Sprite("Portal_GoldRim", tRing, dk, gold * 1.2f, pale * 1.4f, 0f, 0.5f, 0.18f, 0.1f, 0.55f, 0.15f, 0.35f, 3f);
            var mCore = Sprite("Portal_Core", tCore, Hex("120806"), Hex("2A0F04"), Hex("4A1C06"), 1f, 0.05f, 0.3f, 0.2f, 0.6f, 0.2f, 0.5f, 2f, false, 0, 0.72f);
            var mFlame = Sprite("Portal_Flame", fire, dk, ember * 1.3f, gold * 1.5f, 0.2f, 0.12f, 0.3f, 0.12f, 0.5f, 0.25f, 0.35f, 1.4f);
            var mEmber = Sprite("Portal_Ember", tRadial, dk, ember * 1.5f, pale * 1.6f, 0f, 0.3f, 0.25f, 0.1f, 0.45f, 0.1f);
            var mGlow = Sprite("Portal_Glow", tRadial, dk, ember * 0.8f, gold * 0.9f, 0f, 0.02f, 0.6f, 0.3f, 0.85f, 0.3f, 0.3f, 1.5f, false, 0, 0.3f, true);
            var mSmoke = Sprite("Portal_Smoke", smoke, Hex("1C1613"), Hex("3A302A"), Hex("54443A"), 1f, 0.1f, 0.25f, 0.12f, 0.55f, 0.2f, 0.3f, 1.3f, false, 0, 0.6f);

            const float Hold = 30f, T = 1f, R = 1.5f;
            Vector3 c = new(0, R, 0);
            var grow = CS(Hold, 0, 0.04f, 0.3f, 0.5f, 0.75f, 0.92f, T, 1f, Hold, 1f);   // a point at 0 s, the full 3 m ring at 1 s

            // ---------------------------------------------------------------- demon_portal: open (1 s), then held
            var g = NewRoot("demon_portal");
            Add(g, new P { name = "core", mat = mCore, mesh = quad, mode = Mode.Mesh, burst = 1, life = V(Hold), size = V(3.0f), at = c, sizeCurve = grow,
                col = GS(L(Hold), GA(0, 0, 0.5f, 1, Hold, 1)) });
            Add(g, new P { name = "ring", mat = mRing, mesh = quad, mode = Mode.Mesh, burst = 1, life = V(Hold), size = V(3.4f), at = c + new Vector3(0, 0, 0.02f), spin3 = new Vector3(0, 0, 30f), sizeCurve = grow,
                col = GS(L(Hold), G(0, 0.35f, 1, 1, 0, 0.35f, 0.8f, 1, 1, 1, T, 1, 1, 1, 1, Hold, 1, 1, 1, 1)) });
            Add(g, new P { name = "gold", mat = mGold, mesh = quad, mode = Mode.Mesh, burst = 1, life = V(Hold), size = V(3.25f), at = c + new Vector3(0, 0, 0.04f), spin3 = new Vector3(0, 0, -45f), sizeCurve = grow,
                col = GS(L(Hold), GA(0, 0, 0.6f, 1, Hold, 1)) });
            // flames licking up off the rim
            Add(g, new P { name = "flames", mat = mFlame, mode = Mode.Upright, loop = true, duration = 2f, rate = 48f, delay = 0.2f, shape = Shape.Circle, radius = 1.38f, thickness = 0.08f, at = c + new Vector3(0, 0, 0.08f),
                speed = V(0.3f), vel = new Vector3(0, 1.1f, 0), life = new Vector2(0.45f, 0.75f), size = new Vector2(0.7f, 1.1f), size3 = new Vector3(0.75f, 1.35f, 1f), sheet = new Vector2Int(2, 2),
                sizeCurve = C(0, 0.4f, 0.3f, 1f, 1, 0.3f), col = G(0, 1, 1, 1, 0, 0.15f, 1, 1, 1, 0.9f, 0.6f, 0.85f, 1, 1, 0.7f, 1, 0.3f, 1, 1, 0), max = 44 });
            // embers drifting out of the opening toward +Z
            Add(g, new P { name = "embers", mat = mEmber, loop = true, duration = 2f, rate = 16f, delay = 0.5f, shape = Shape.Circle, radius = 1.15f, at = c,
                speed = V(0f), vel = new Vector3(0, 0.5f, 2.4f), drag = 0.3f, life = new Vector2(0.8f, 1.2f), size = new Vector2(0.05f, 0.1f), col = GA(0, 1, 0.6f, 1, 1, 0), max = 24 });
            // warm light thrown on the ground in front, and the burnt scar under the ring
            Add(g, new P { name = "glow", mat = mGlow, mode = Mode.Decal, burst = 1, life = V(Hold), size = V(5f), height = 1.4f, at = new Vector3(0, 0, 1.4f), sizeCurve = grow,
                col = GS(L(Hold), GA(0, 0, 0.8f, 0.85f, Hold, 0.85f)) });
            Add(g, new P { name = "scorch", mat = char_, mode = Mode.Decal, burst = 1, life = V(Hold), size = V(3.6f), height = 1.2f, rot = V(90f), sizeCurve = grow,
                col = GS(L(Hold), GA(0, 0, 0.6f, 0.9f, Hold, 0.9f)) });
            SavePrefab(g, "Sigil", "demon_portal");

            // ---------------------------------------------------------------- demon_portal_close: shuts to a point in 0.5 s
            var k = NewRoot("demon_portal_close");
            var shut = C(0, 1f, 0.5f, 0.75f, 0.85f, 0.25f, 1, 0f);
            const float S = 0.5f;
            Add(k, new P { name = "core", mat = mCore, mesh = quad, mode = Mode.Mesh, burst = 1, life = V(S), size = V(3.0f), at = c, sizeCurve = shut, col = GA(0, 1, 1, 1) });
            Add(k, new P { name = "ring", mat = mRing, mesh = quad, mode = Mode.Mesh, burst = 1, life = V(S), size = V(3.4f), at = c + new Vector3(0, 0, 0.02f), spin3 = new Vector3(0, 0, 220f), sizeCurve = shut, col = GA(0, 1, 1, 1) });
            Add(k, new P { name = "gold", mat = mGold, mesh = quad, mode = Mode.Mesh, burst = 1, life = V(S), size = V(3.25f), at = c + new Vector3(0, 0, 0.04f), spin3 = new Vector3(0, 0, -260f), sizeCurve = shut, col = GA(0, 1, 1, 1) });
            Add(k, new P { name = "flames", mat = mFlame, mode = Mode.Upright, burst = 10, shape = Shape.Circle, radius = 1.2f, thickness = 0.1f, at = c, speed = V(0.2f), vel = new Vector3(0, 1.2f, 0),
                life = new Vector2(0.3f, 0.45f), size = new Vector2(0.5f, 0.75f), size3 = new Vector3(0.7f, 1.3f, 1f), sheet = new Vector2Int(2, 2), sizeCurve = C(0, 1f, 1, 0.2f),
                col = G(0, 1, 1, 1, 0.9f, 0.7f, 0.8f, 1, 1, 0.6f, 1, 0.3f, 1, 1, 0) });
            Add(k, new P { name = "flash", mat = mEmber, burst = 1, delay = 0.4f, life = V(0.25f), size = V(1.8f), at = c + new Vector3(0, 0, 0.1f), sizeCurve = C(0, 0.4f, 0.3f, 1f, 1, 1.2f), col = GA(0, 1, 1, 0) });
            Add(k, new P { name = "sparks", mat = mEmber, burst = 18, delay = 0.42f, shape = Shape.Sphere, radius = 0.2f, at = c, speed = new Vector2(1.5f, 3.2f), drag = 1.2f, vel = new Vector3(0, 0.6f, 0),
                life = new Vector2(0.5f, 0.8f), size = new Vector2(0.05f, 0.09f), col = GA(0, 1, 0.6f, 1, 1, 0) });
            Add(k, new P { name = "smoke", mat = mSmoke, burst = 3, delay = 0.42f, shape = Shape.Sphere, radius = 0.3f, at = c, speed = new Vector2(0.2f, 0.5f), vel = new Vector3(0, 0.7f, 0),
                life = new Vector2(0.9f, 1.2f), size = new Vector2(0.9f, 1.3f), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360), sizeCurve = C(0, 0.6f, 1, 1.5f), col = GA(0, 0, 0.15f, 0.5f, 1, 0) });
            Add(k, new P { name = "glow", mat = mGlow, mode = Mode.Decal, burst = 1, life = V(S), size = V(5f), height = 1.4f, at = new Vector3(0, 0, 1.4f), sizeCurve = shut, col = GA(0, 0.85f, 1, 0) });
            Add(k, new P { name = "scorch", mat = char_, mode = Mode.Decal, burst = 1, life = V(1.4f), size = V(3.6f), height = 1.2f, rot = V(90f), col = GA(0, 0.9f, 1, 0) });
            SavePrefab(k, "Sigil", "demon_portal_close");
        }
    }
}
