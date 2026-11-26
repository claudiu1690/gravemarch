using UnityEditor;
using UnityEngine;
using static Gravemarch.FXEditor.GMFxKit;

namespace Gravemarch.FXEditor
{
    /// Round 23: pursuit_wisp (every pursuer, faint) and pursuit_wisp_enraged (from 6:00), follow effects at the feet. All parts
    /// are "fin_*" and take EnrageColour by property block (GMFxPursuit.Tint); the authored colours are a neutral pale grey.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxPursuitBuild.BuildOnly   (GMFxBuild.Build also calls BuildAll)
    public static class GMFxPursuitBuild
    {
        static Vector2 V(float a) => new(a, a);

        public static void BuildOnly()
        {
            foreach (var f in new[] { "Textures", "Materials", "Sigil" }) Folder(f);
            BuildAll();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[GMFxPursuitBuild] done");
        }

        public static void BuildAll()
        {
            if (!noiseTex) noiseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_Noise.asset");
            var tRadial = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_Radial.asset");
            var smoke = Tex(AI + "Shapes/Smoke17.png");
            Color g = new(0.7f, 0.7f, 0.7f);
            // a soft pool of colour on the ground, and slow, thin wisps rising from it (additive)
            var mPool = Sprite("Pursuit_Pool", tRadial, g * 0.2f, g, g * 1.3f, 0f, 0.05f, 0.5f, 0.25f, 0.7f, 0.25f, 0.45f, 2f, false, 0, 0.9f, true);
            var mWisp = Sprite("Pursuit_Wisp", smoke, g * 0.2f, g, g * 1.3f, 0f, 0.1f, 0.35f, 0.15f, 0.6f, 0.25f, 0.4f, 1.6f, false, 0, 0.8f);
            // a thin ring with a dashed outer band (T_RankElite has a ring and four diamonds; the pursuer's own: a plain double ring)
            var tRing2 = MakeTex("T_PursuitRing", 256, 256, (u, v) => { float d = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f; return Mathf.Max(1f - Mathf.Abs(d - 0.86f) / 0.05f, (1f - Mathf.Abs(d - 0.7f) / 0.03f) * 0.6f); });
            var mRing = Sprite("Pursuit_Ring", tRing2, g * 0.25f, g * 1.1f, g * 1.4f, 0f, 0.1f, 0.22f, 0.08f, 0.55f, 0.2f, 0, 1, false, 0, 1f, true);
            var mMote = Sprite("Pursuit_Mote", tRadial, g * 0.2f, g, g * 1.3f, 0f, 0.35f, 0.25f, 0.1f, 0.45f, 0.1f);
            const float Hold = 3600f;

            void Make(string key, bool enraged)
            {
                var r = NewRoot(key);
                Add(r, new P { name = "fin_pool", mat = mPool, mode = Mode.Decal, burst = 1, duration = 1f, life = V(Hold), size = V(enraged ? 1.6f : 1.3f), height = 0.8f,
                    col = GS(L(Hold), GA(0, 0, 0.3f, enraged ? 0.9f : 0.75f, Hold, enraged ? 0.9f : 0.75f)) });
                // round 24 (owner note 4): a crisp ring at the feet, so a follower reads from the war-table view inside a crowd
                Add(r, new P { name = "fin_ring", mat = mRing, mode = Mode.Decal, burst = 1, duration = 1f, life = V(Hold), size = V(enraged ? 1.5f : 1.3f), height = 0.8f, spin = V(enraged ? 40f : 18f),
                    col = GS(L(Hold), GA(0, 0, 0.3f, 1f, Hold, 1f)) });
                Add(r, new P { name = "fin_wisp", mat = mWisp, loop = true, duration = 3f, rate = enraged ? 3.2f : 1.6f, shape = Shape.Circle, radius = 0.35f, thickness = 1f,
                    shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.15f, 0), speed = V(0f), vel = new Vector3(0, enraged ? 0.9f : 0.55f, 0),
                    life = new Vector2(1.0f, 1.4f), size = new Vector2(0.35f, 0.55f), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360), spin = new Vector2(-30, 30),
                    sizeCurve = C(0, 0.4f, 0.4f, 1f, 1, 0.7f), col = GA(0, 0, 0.25f, 0.8f, 1, 0), max = enraged ? 6 : 3 });
                if (enraged)
                    Add(r, new P { name = "fin_motes", mat = mMote, loop = true, duration = 2f, rate = 3f, shape = Shape.Sphere, radius = 0.35f, at = new Vector3(0, 0.6f, 0),
                        speed = V(0f), vel = new Vector3(0, 1.1f, 0), life = new Vector2(0.6f, 0.9f), size = new Vector2(0.04f, 0.07f), col = GA(0, 0, 0.2f, 1, 1, 0), max = 4 });
                var ps = r.GetComponentsInChildren<ParticleSystem>();
                foreach (var p in ps) { var m = p.main; m.prewarm = p.main.loop; }
                SavePrefab(r, "Sigil", key);
            }
            Make("pursuit_wisp", false);
            Make("pursuit_wisp_enraged", true);
        }
    }
}
