using System.Linq;
using UnityEditor;
using UnityEngine;
using static Gravemarch.FXEditor.GMFxKit;

namespace Gravemarch.FXEditor
{
    /// Round 27 (spec r27_round3_spec section 3, the Pale Regent and his court), all in grave green (never red, never the
    /// pursuit magenta). Sigil/ prefabs:
    ///   oath_ward      held under a warded Oath-bearer (follow): a grave-rune ring and a faint upright ward band
    ///   regent_ward    the same for the Regent on his dais (bigger)
    ///   oath_unward    the bell moment: the band shatters upward, a ring of light runs out, a flash (1.4 s)
    ///   regent_sweep   his wide sweep: Hovl Sword Slash 10, recoloured grave green, sized for him
    ///   regent_lunge   his 8 m lunge: Hovl Prick 2 stretched along +Z to 8 m, grave green, plus a ground streak
    ///   regent_runes   the 6 m ring of grave runes: 1.2 s tell (drawn round, brightening), then the strike at 1.2 s
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxRegentBuild.BuildOnly   (GMFxBuild.Build also calls BuildAll)
    public static class GMFxRegentBuild
    {
        const string HV = "Assets/Hovl Studio/Sword slash VFX/Prefabs/";
        static Vector2 V(float a) => new(a, a);
        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        static readonly Color GDk = new(0.04f, 0.07f, 0.04f), GMid = new(0.42f, 0.78f, 0.38f), GCore = new(0.78f, 1f, 0.66f), GPale = new(0.55f, 0.95f, 0.45f);   // grave green (the grave glint's family): the wards
        // round 30: Hex violet for his swings and the rune ring, kept blue of the enrage magenta (1.0, 0.15, 0.62)
        public static readonly Color VDk = new(0.04f, 0.03f, 0.14f), VMid = new(0.38f, 0.34f, 1f), VCore = new(0.80f, 0.80f, 1f), VPale = new(0.66f, 0.70f, 1f);
        static Color Dk = GDk, Mid = GMid, Core = GCore, Pale = GPale;
        static void Use(bool violet) { Dk = violet ? VDk : GDk; Mid = violet ? VMid : GMid; Core = violet ? VCore : GCore; Pale = violet ? VPale : GPale; }

        public static void BuildOnly()
        {
            foreach (var f in new[] { "Textures", "Materials", "Sigil" }) Folder(f);
            BuildAll();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[GMFxRegentBuild] done");
        }

        static readonly System.Collections.Generic.Dictionary<string, Material> madeThisBuild = new();
        public static void BuildAll() { madeThisBuild.Clear(); Use(false); Wards(); Use(true); Hovl("regent_sweep", "Sword Slash 10.prefab", 1.1f, Vector3.one); Hovl("regent_lunge", "Prick 2.prefab", 1f, new Vector3(1.1f, 1.1f, 3f)); Runes(); Use(false); GMFxRegentHexBuild.BuildAll(); }

        static Material Gm(string name, Texture t, float hdr, float opaque, bool ground, bool wipe = false, float alpha = 1f)
            => Sprite("Regent_" + name, t, Dk, Mid * hdr, Core * hdr, opaque, 0.1f, 0.22f, 0.06f, 0.55f, 0.2f, 0, 1, wipe, 0, alpha, ground);

        // ------------------------------------------------------------------ the wards and the bell moment

        static void Wards()
        {
            if (!noiseTex) noiseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_Noise.asset");
            var tRunes = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_ShrineRunes.asset");
            var tRing = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_ShrineRing.asset");
            var tBand = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_RuneBand.asset");
            var tRadial = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_Radial.asset");
            var tShock = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_ShockRing.asset");
            var mBand = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "Meshes/M_Band2.asset");
            var mRing = Gm("WardRing", tRing, 1.2f, 0.6f, true); var mRunes = Gm("WardRunes", tRunes, 1.1f, 0.6f, true);
            var mWall = Gm("WardBand", tBand, 1.0f, 0f, false, false, 0.55f); var mMote = Gm("WardMote", tRadial, 1.3f, 0f, false);
            var mShock = Gm("Shock", tShock, 1.4f, 0.4f, true); var mFlash = Gm("Flash", tRadial, 1.2f, 0f, false); var mShard = Gm("Shard", tRadial, 1.5f, 0f, false);
            const float Hold = 3600f;

            void Ward(string key, float r)
            {
                var g = NewRoot(key);   // at the feet, follow; the ring is the ward's footprint (r = radius)
                float S = r * 2f / 0.923f;   // the shrine rim texture's rim sits at 0.923
                Add(g, new P { name = "ring", mat = mRing, mode = Mode.Decal, burst = 1, duration = 1f, life = V(Hold), size = V(S), height = 1.2f, spin = V(8f), col = GS(L(Hold), GA(0, 0, 0.3f, 1, Hold, 1)) });
                Add(g, new P { name = "runes", mat = mRunes, mode = Mode.Decal, burst = 1, duration = 1f, life = V(Hold), size = V(S * 0.95f), height = 1.2f, spin = V(-14f), col = GS(L(Hold), GA(0, 0, 0.4f, 0.9f, Hold, 0.9f)) });
                // the ward itself: a faint band of runes standing round the body, slowly turning
                Add(g, new P { name = "band", mat = mWall, mesh = mBand, mode = Mode.Mesh, burst = 1, duration = 1f, life = V(Hold), size3 = new Vector3(r * 0.85f, 1.3f, r * 0.85f), at = new Vector3(0, 0.15f, 0),
                    spin3 = new Vector3(0, 20f, 0), col = GS(L(Hold), GA(0, 0, 0.4f, 0.8f, Hold, 0.8f)) });
                Add(g, new P { name = "motes", mat = mMote, loop = true, duration = 3f, rate = 3f, shape = Shape.Circle, radius = r * 0.85f, thickness = 0.05f, shapeEuler = new Vector3(90, 0, 0),
                    at = new Vector3(0, 0.1f, 0), speed = V(0f), vel = new Vector3(0, 0.8f, 0), life = new Vector2(1.2f, 1.8f), size = new Vector2(0.05f, 0.09f), col = GA(0, 0, 0.2f, 1, 1, 0), max = 6 });
                foreach (var p in g.GetComponentsInChildren<ParticleSystem>()) { var m = p.main; m.prewarm = m.loop; }
                SavePrefab(g, "Sigil", key);
            }
            Ward("oath_ward", 1.3f);
            Ward("regent_ward", 2.2f);

            // the bell moment (unward): at the bearer's feet; the ring of light runs out 6 m, the band breaks upward into shards
            var u = NewRoot("oath_unward");
            Add(u, new P { name = "shock", mat = mShock, mode = Mode.Decal, burst = 1, life = V(0.9f), size = V(13f), height = 1.6f, sizeCurve = C(0, 0.08f, 1, 1f), col = G(0, 1, 1.3f, 1, 1, 0.5f, 1, 1, 1, 0.8f, 1, 0.4f, 1, 1, 0) });
            Add(u, new P { name = "ring", mat = mRing, mode = Mode.Decal, burst = 1, life = V(0.7f), size = V(2.8f), height = 1.2f, sizeCurve = C(0, 1f, 1, 1.5f), col = GA(0, 1, 1, 0) });
            Add(u, new P { name = "flash", mat = mFlash, burst = 1, life = V(0.3f), size = V(3.2f), at = new Vector3(0, 1.2f, 0), sizeCurve = C(0, 0.4f, 0.3f, 1f, 1, 1.1f), col = GA(0, 1, 1, 0) });
            Add(u, new P { name = "shards", mat = mShard, mode = Mode.Stretch, stretch = 4f, burst = 18, shape = Shape.Circle, radius = 1.1f, thickness = 0f, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.6f, 0),
                speed = new Vector2(0.6f, 1.4f), vel = new Vector3(0, 4.5f, 0), drag = 1.2f, life = new Vector2(0.6f, 0.9f), size = new Vector2(0.05f, 0.09f), col = GA(0, 1, 0.6f, 1, 1, 0) });
            SavePrefab(u, "Sigil", "oath_unward");
        }

        // ------------------------------------------------------------------ his swings: Hovl, recoloured

        /// A copy of a Hovl Sword Slash prefab with every particle's start colour set to grave green (the pack's shaders take the
        /// vertex colour; round 15 found Sword Slash 10 follows it), at the given size. FxPool plays Sigil prefabs at scale 1 and
        /// without a tint, so the size and colour are baked in here.
        static void Hovl(string key, string src, float scale, Vector3 stretch)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(HV + src);
            if (!pf) { Debug.LogError("[GMFxRegentBuild] MISSING " + HV + src); return; }
            var root = new GameObject(key);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf); PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.transform.SetParent(root.transform, false); inst.transform.localScale = Vector3.Scale(Vector3.one * scale, stretch);
            // round 30b: Hovl's prefab roots sit 1 m up (Prick 2 also 1 m forward); re-centred so the arc's centre / the thrust's
            // start is where GMFxRegent places it (the owner: the boss's slashes sat too high)
            inst.transform.localPosition = Vector3.zero;
            foreach (var mb in inst.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
            foreach (var l in inst.GetComponentsInChildren<Light>(true)) Object.DestroyImmediate(l);
            Color green = Mid * 1.3f;   // (violet since round 30)
            foreach (var p in inst.GetComponentsInChildren<ParticleSystem>(true))
            {
                var m = p.main; m.scalingMode = ParticleSystemScalingMode.Hierarchy; m.playOnAwake = true; m.loop = false;
                var sc = m.startColor; Color a = sc.mode == ParticleSystemGradientMode.Color ? sc.color : sc.colorMax;
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(green.r, green.g, green.b, a.a));
                var col = p.colorOverLifetime;
                if (col.enabled && col.color.mode == ParticleSystemGradientMode.Gradient)
                {
                    var gr = col.color.gradient;
                    var ck = gr.colorKeys.Select(k => new GradientColorKey(new Color(1, 1, 1) * Mathf.Max(k.color.r, Mathf.Max(k.color.g, k.color.b)), k.time)).ToArray();
                    var g2 = new Gradient(); g2.SetKeys(ck, gr.alphaKeys); col.color = new ParticleSystem.MinMaxGradient(g2);
                }
            }
            // the pack's materials carry their own (white / gold) colours: green copies, brightness kept (shared by both swings)
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m0 = mats[i]; if (!m0) continue;
                    string path = Root + "Materials/Regent_Hovl_" + m0.name.Replace(" ", "_") + ".mat";
                    // made once per build (a second renderer with the same material reuses it: deleting it again left the first one missing)
                    madeThisBuild.TryGetValue(path, out var m);
                    if (!m) { AssetDatabase.DeleteAsset(path); }
                    if (!m)
                    {
                        m = new Material(m0);
                        var sh = m.shader;
                        for (int k = 0; k < sh.GetPropertyCount(); k++)
                        {
                            if (sh.GetPropertyType(k) != UnityEngine.Rendering.ShaderPropertyType.Color) continue;
                            string pn = sh.GetPropertyName(k); Color c0 = m.GetColor(pn);
                            float v = Mathf.Max(c0.r, Mathf.Max(c0.g, c0.b)); if (v < 0.02f) continue;
                            // a white-hot core stays pale green; a coloured body takes the grave green
                            float sat = v > 0 ? 1f - Mathf.Min(c0.r, Mathf.Min(c0.g, c0.b)) / v : 0f;
                            Color target = Color.Lerp(Pale, Mid, Mathf.Clamp01(sat));   // round 27 b: greener cores (the first pass read gold)
                            m.SetColor(pn, new Color(target.r * v, target.g * v, target.b * v, c0.a));
                        }
                        AssetDatabase.CreateAsset(m, path); madeThisBuild[path] = m;
                    }
                    mats[i] = m;
                }
                r.sharedMaterials = mats;
            }
            if (key == "regent_lunge")
            {
                // a ground streak along the 8 m lunge, so its reach reads from the high camera
                var tLane = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_Lane.asset");
                Add(root, new P { name = "lane", mat = Gm("Lane", tLane, 1.2f, 0.6f, true), mode = Mode.Decal, burst = 1, life = V(0.6f), size = V(8f), height = 7f, at = new Vector3(0, 0, 4f),   // (round 30b: tall box, the thrust now starts at blade height)
                   
                    col = GA(0, 1, 0.5f, 0.8f, 1, 0) });
            }
            SavePrefab(root, "Sigil", key);
        }

        // ------------------------------------------------------------------ the grave-rune ring: tell, then strike at 1.2 s

        static void Runes()
        {
            var tRunes = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_ShrineRunes.asset");
            var tRing = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_ShrineRing.asset");
            var tShock = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_ShockRing.asset");
            var tRadial = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_Radial.asset");
            var tCrack = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/T_GraveCrack.asset");
            const float T = 1.2f, S = 13f;   // 6 m radius: the rim texture's rim at 0.923 of 6.5 m
            var g = NewRoot("regent_runes");
            // the tell: the rim draws itself round in 0.5 s, the runes brighten toward the strike, a dark disc under it
            var mDark = Sprite("Regent_RuneDark", tRadial, Dk, Dk, Dk, 1f, 0f, 0.3f, 0.2f, 0.6f, 0.2f, 0, 1, false, 0, 0.45f, true);
            Add(g, new P { name = "dark", mat = mDark, mode = Mode.Decal, burst = 1, life = V(T + 0.4f), size = V(S), height = 2f, col = GS(L(T + 0.4f), GA(0, 0, 0.2f, 1, T, 1, T + 0.4f, 0)) });
            Add(g, new P { name = "rim", mat = Gm("RuneRim", tRing, 1.2f, 0.6f, true, true), mode = Mode.Decal, burst = 1, life = V(T + 0.3f), size = V(S), height = 2f, rot = V(180f),
                col = GS(L(T + 0.3f), G(0, 1, 0.8f, 0, 1, 0.5f, 1, 1, 1, 1, T, 1, 1.6f, 1, 1, T + 0.3f, 1, 1, 1, 0)) });
            Add(g, new P { name = "runes", mat = Gm("RuneGlyphs", tRunes, 1.2f, 0.6f, true), mode = Mode.Decal, burst = 1, life = V(T + 0.3f), size = V(S * 0.96f), height = 2f, spin = V(25f),
                col = GS(L(T + 0.3f), G(0, 0.3f, 0.5f, 1, 0, 0.6f, 1, 0.9f, 1, 0.9f, T, 1, 1.8f, 1, 1, T + 0.3f, 1, 1, 1, 0)) });
            // the strike at 1.2 s: the runes flare, a shock runs from the rim inward, cracks, green shards up
            Add(g, new P { name = "strike", mat = Gm("RuneShock", tShock, 1.5f, 0.4f, true), mode = Mode.Decal, burst = 1, delay = T, life = V(0.5f), size = V(S * 1.02f), height = 2f,
                sizeCurve = C(0, 1f, 1, 0.3f), col = GA(0, 1, 1, 0) });
            Add(g, new P { name = "crack", mat = Gm("RuneCrack", tCrack, 0.5f, 1f, true), mode = Mode.Decal, burst = 1, delay = T, duration = 1f, life = V(1.2f), size = V(S * 0.9f), height = 2f, rot = new Vector2(0, 360),
                col = GS(L(1.2f), GA(0, 0.9f, 0.6f, 0.9f, 1.2f, 0)) });
            Add(g, new P { name = "shards", mat = Gm("RuneShard", tRadial, 1.5f, 0f, false), mode = Mode.Stretch, stretch = 4f, burst = 24, delay = T, shape = Shape.Circle, radius = 6f, thickness = 0f,
                shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.2f, 0), speed = V(0f), vel = new Vector3(0, 5f, 0), drag = 1.5f, life = new Vector2(0.4f, 0.6f), size = new Vector2(0.06f, 0.1f), col = GA(0, 1, 1, 0) });
            SavePrefab(g, "Sigil", "regent_runes");
        }
    }
}
