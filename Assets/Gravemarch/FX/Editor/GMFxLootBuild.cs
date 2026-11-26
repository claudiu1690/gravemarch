using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Gravemarch.FXEditor.GMFxKit;

namespace Gravemarch.FXEditor
{
    /// Round 21: the Warden's chest as loot. Builds chest_open, chest_fade, loot_land, loot_beam, loot_streak, loot_pickup and
    /// loot_item_default (Sigil/ prefabs), driven by Gravemarch.FX.GMFxLoot. The chest is Synty's Dark Fantasy
    /// SM_Prop_Chest_01 (separate lid) baked into two meshes and drawn as mesh particles on Gravemarch/FX/PropDissolve, so the
    /// lid can burst open and the whole chest can dissolve with no script on the pooled effect. "fin_*" parts take the
    /// rarity colour (GMFxLoot.Tint); "ancient_*" parts show only at Ancient (crimson fire).
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxLootBuild.BuildOnly   (GMFxBuild.Build also calls BuildAll)
    public static class GMFxLootBuild
    {
        const string ChestSrc = "Assets/Synty/PolygonDarkFantasy/Prefabs/Props/SM_Prop_Chest_01.prefab";
        const string SackSrc = "Assets/Synty/PolygonDarkFantasy/Prefabs/Props/SM_Prop_Sack_03.prefab";
        /// The chest's width at scale 1 (the old Core "chest" prop was played at 1.4 x the Dark Fortress chest, about this size).
        const float ChestWidth = 1.3f;
        static Vector2 V(float a) => new(a, a);
        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        static T Load<T>(string path) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (!a) Debug.LogError("[GMFxLootBuild] MISSING " + path); return a; }

        static Mesh mBody, mLid; static Vector3 hinge; static Material mChest;
        public static string Report = "";

        public static void BuildOnly()
        {
            foreach (var f in new[] { "Textures", "Meshes", "Materials", "Sigil" }) Folder(f);
            BuildAll();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[GMFxLootBuild] done\n" + Report);
        }

        public static void BuildAll()
        {
            if (!noiseTex) noiseTex = Load<Texture2D>(Root + "Textures/T_Noise.asset");
            ChestMeshes();
            Effects();
        }

        // ------------------------------------------------------------------ the chest, baked into body + lid

        static void ChestMeshes()
        {
            var src = Load<GameObject>(ChestSrc);
            var go = (GameObject)Object.Instantiate(src); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); go.transform.localScale = Vector3.one;
            var mfs = go.GetComponentsInChildren<MeshFilter>(true).Where(m => m.sharedMesh).ToList();
            var all = new Bounds(); bool first = true;
            foreach (var mf in mfs) { var b = mf.GetComponent<Renderer>().bounds; if (first) { all = b; first = false; } else all.Encapsulate(b); }
            float k = ChestWidth / Mathf.Max(all.size.x, all.size.z);
            var lidMf = mfs.FirstOrDefault(m => m.name.Contains("Lid"));
            var latchMf = mfs.FirstOrDefault(m => m.name.Contains("Latch"));
            var lidB = lidMf ? lidMf.GetComponent<Renderer>().bounds : all;
            // the hinge is the lid's back bottom edge: the side away from the latch
            float latchZ = latchMf ? latchMf.GetComponent<Renderer>().bounds.center.z : all.max.z;
            bool latchFront = latchZ >= lidB.center.z;
            hinge = new Vector3(lidB.center.x, lidB.min.y, latchFront ? lidB.min.z : lidB.max.z);
            // the chest faces +Z (the latch toward the hero): flip if the latch is on -Z
            Quaternion face = latchFront ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
            Vector3 baseC = new Vector3(all.center.x, all.min.y, all.center.z);
            Matrix4x4 W(Transform t) => Matrix4x4.Scale(Vector3.one * k) * Matrix4x4.Rotate(face) * Matrix4x4.Translate(-baseC) * t.localToWorldMatrix;
            Vector3 hingeK = (face * (hinge - baseC)) * k;
            Mesh Bake(IEnumerable<MeshFilter> parts, Vector3 origin, string name)
            {
                var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
                foreach (var mf in parts)
                {
                    var m = mf.sharedMesh; var M = W(mf.transform); int b = v.Count;
                    var mv = m.vertices; var mn = m.normals; var mu = m.uv;
                    for (int i = 0; i < mv.Length; i++) { v.Add(M.MultiplyPoint3x4(mv[i]) - origin); n.Add(M.MultiplyVector(i < mn.Length ? mn[i] : Vector3.up).normalized); uv.Add(i < mu.Length ? mu[i] : Vector2.zero); }
                    for (int s = 0; s < m.subMeshCount; s++) foreach (int i in m.GetTriangles(s)) t.Add(b + i);
                }
                var mesh = new Mesh { name = name, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
                return Save(mesh, Root + "Meshes/" + name + ".asset");
            }
            mBody = Bake(mfs.Where(m => m != lidMf), Vector3.zero, "M_LootChestBody");
            mLid = lidMf ? Bake(new[] { lidMf }, hingeK, "M_LootChestLid") : null;
            hinge = hingeK;
            var r0 = mfs[0].GetComponent<Renderer>().sharedMaterial;
            Texture tex = null;
            foreach (var p in new[] { "_BaseMap", "_MainTex", "_Albedo_Map", "_Base_Texture" }) if (r0.HasProperty(p) && r0.GetTexture(p)) { tex = r0.GetTexture(p); break; }
            mChest = new Material(Shader.Find("Gravemarch/FX/PropDissolve")) { name = "Loot_Chest" };
            mChest.SetTexture("_MainTex", tex); mChest.SetTexture("_NoiseTex", noiseTex);
            mChest.SetColor("_ColorCore", (Hex("F2B24A") * 1.2f).linear); mChest.SetFloat("_Rim", 0.9f);
            mChest = Save(mChest, Root + "Materials/Loot_Chest.mat");
            Report = $"chest: {mfs.Count} meshes ({string.Join(", ", mfs.Select(m => m.name))}), source size {all.size}, scale {k:0.000}, latch front {latchFront}, hinge {hinge}, texture {(tex ? tex.name : "NONE")}, lid {(mLid ? "yes" : "NO LID")}";
            Object.DestroyImmediate(go);
        }

        // ------------------------------------------------------------------ effects

        static P ChestPart(string name, Mesh mesh, Vector3 at, float lidAngle, float delay, float life, Gradient col, float sinkSpeed = 0f)
        {
            var p = new P { name = name, mat = mChest, mesh = mesh, mode = Mode.Mesh, burst = 1, delay = delay, duration = 1f, life = V(life), size = V(1f), at = at,
                rot3 = true, rotA = new Vector3(lidAngle, 0, 0), rotB = new Vector3(lidAngle, 0, 0), col = col };
            if (sinkSpeed > 0) p.vel = new Vector3(0, -sinkSpeed, 0);
            return p;
        }

        static void Effects()
        {
            var tRadial = Load<Texture2D>(Root + "Textures/T_Radial.asset"); var tRing = Load<Texture2D>(Root + "Textures/T_Ring.asset");
            var smoke = Tex(AI + "Shapes/Smoke17.png"); var fire = Tex(AI + "Shapes/Fire12.png");
            // a soft vertical beam: brightest in the middle line, fading to the top; a four-point glint
            var tBeam = MakeTex("T_LootBeam", 128, 512, (u, v) => Mathf.Exp(-Mathf.Pow((u - 0.5f) / 0.16f, 2f)) * Mathf.Pow(1f - v, 1.4f) * Mathf.Clamp01(v * 12f));
            var tGlint = MakeTex("T_LootGlint", 256, 256, (u, v) =>
            {
                float x = Mathf.Abs(u - 0.5f) * 2f, y = Mathf.Abs(v - 0.5f) * 2f, r = Mathf.Sqrt(x * x + y * y);
                float star = Mathf.Max(Mathf.Clamp01(1f - x / 0.05f - y), Mathf.Clamp01(1f - y / 0.05f - x));
                return Mathf.Max(star, Mathf.Clamp01(1f - r / 0.22f));
            });
            Color st = Hex("98A3AE"), stC = Hex("EEF2F6"), stE = Hex("2B3036");
            // every fin_ material is tinted at play time by GMFxLoot (edge, mid, core); the authored colours are the Tempered ones
            var mFlash = Sprite("Loot_Flash", tRadial, stE, st * 1.3f, stC * 1.5f, 0f, 0.05f, 0.35f, 0.15f, 0.55f, 0.2f);
            var mSpill = Sprite("Loot_Spill", tBeam, stE, st * 1.3f, stC * 1.5f, 0f, 0.02f, 0.4f, 0.15f, 0.55f, 0.25f, 0, 1, false, 0, 0.8f);
            var mGlow = Sprite("Loot_Glow", tRadial, stE, st, stC, 0f, 0.05f, 0.45f, 0.2f, 0.65f, 0.2f, 0, 1, false, 0, 0.3f, true);
            var mMote = Sprite("Loot_Mote", tRadial, stE, st * 1.4f, stC * 1.6f, 0f, 0.35f, 0.25f, 0.1f, 0.45f, 0.1f);
            var mGlint = Sprite("Loot_Glint", tGlint, stE, st * 1.4f, stC * 1.8f, 0f, 0.1f, 0.15f, 0.1f, 0.5f, 0.1f);
            var mRing = Sprite("Loot_Ring", tRing, stE, st * 1.2f, stC * 1.4f, 0.4f, 0.1f, 0.25f, 0.06f, 0.55f, 0.2f, 0, 1, false, 0, 1f, true);
            var mRingUp = Sprite("Loot_RingUp", tRing, stE, st * 1.2f, stC * 1.4f, 0.4f, 0.1f, 0.25f, 0.06f, 0.55f, 0.2f);
            var mStreak = Sprite("Loot_Streak", tRadial, stE, st * 1.4f, stC * 1.6f, 0f, 0.2f, 0.3f, 0.1f, 0.5f, 0.1f);
            var mDust = Sprite("Loot_Dust", smoke, Hex("3E372D"), Hex("6E6555"), Hex("9A917E"), 1f, 0.08f, 0.25f, 0.12f, 0.55f, 0.2f, 0.2f, 1.3f, false, 0, 0.7f);
            var mCrimson = Sprite("Loot_Crimson_Flame", fire, Hex("3A0204"), Hex("B0141A") * 1.4f, Hex("FF5A3A") * 1.5f, 0.2f, 0.12f, 0.3f, 0.12f, 0.5f, 0.25f, 0.35f, 1.4f);
            var mCrimsonEmber = Sprite("Loot_Crimson_Ember", tRadial, Hex("5A0608"), Hex("E0302A") * 1.6f, Hex("FFB090") * 1.7f, 0f, 0.3f, 0.25f, 0.1f, 0.45f, 0.1f);

            const float H = GMFxLootTimes.Hold, T = GMFxLootTimes.Lid;
            Vector3 top = new(0, 0.8f, 0);   // the open chest's mouth (checked in the shots)
            var whole = GS(L(H), GA(0, 1, H, 1));

            // chest_open: the chest stands closed; at 0.12 s the lid bursts open (two frames of motion under the flash)
            var g = NewRoot("chest_open");
            Add(g, ChestPart("fin_body", mBody, Vector3.zero, 0f, 0f, H, whole));
            if (mLid)
            {
                Add(g, ChestPart("fin_lid_closed", mLid, hinge, 0f, 0f, T, GA(0, 1, 1, 1)));
                Add(g, ChestPart("fin_lid_mid", mLid, hinge, -45f, T, 0.035f, GA(0, 1, 1, 1)));
                Add(g, ChestPart("fin_lid_open", mLid, hinge, -112f, T + 0.035f, H, whole));
            }
            // round 21 (readability from the war-table camera): a soft under-glow in the rarity colour from the first frame, so the
            // closed chest stands off dark ground (the chest's rim light comes from the shader, _Rim)
            Add(g, new P { name = "fin_under", mat = mGlow, mode = Mode.Decal, burst = 1, duration = 1f, life = V(H), size = V(2.6f), height = 0.4f, fudge = 2f, col = GS(L(H), GA(0, 0, 0.1f, 0.7f, H, 0.7f)) });
            Add(g, new P { name = "fin_flash", mat = mFlash, burst = 1, delay = T, life = V(0.22f), size = V(1.15f), at = top, sizeCurve = C(0, 0.4f, 0.25f, 1f, 1, 1.15f), col = GA(0, 1, 1, 0) });
            Add(g, new P { name = "fin_spill", mat = mSpill, mode = Mode.Upright, burst = 1, delay = T, duration = 1f, life = V(2.1f), size = V(1f), size3 = new Vector3(0.9f, 3.0f, 1f),
                at = top + new Vector3(0, 1.45f, 0), sizeX = C(0, 0.5f, 0.12f, 1f, 1, 0.8f), sizeY = C(0, 0.3f, 0.15f, 1f, 1, 1f), col = GA(0, 0, 0.06f, 1, 0.5f, 0.7f, 1, 0) });
            Add(g, new P { name = "fin_glow", mat = mGlow, mode = Mode.Decal, burst = 1, delay = T, duration = 1f, life = V(1.8f), size = V(2.2f), height = 0.4f, col = GA(0, 0, 0.08f, 0.55f, 0.6f, 0.3f, 1, 0) });   // a shallow box: ground only, never the chest's inside
            Add(g, new P { name = "fin_motes", mat = mMote, burst = 7, delay = T, shape = Shape.Sphere, radius = 0.35f, at = top, speed = V(0f), vel = new Vector3(0, 1.4f, 0), drag = 0.4f,
                life = new Vector2(0.9f, 1.5f), size = new Vector2(0.05f, 0.09f), col = GA(0, 1, 0.6f, 1, 1, 0) });
            Add(g, new P { name = "dust", mat = mDust, burst = 6, delay = T, spread = true, shape = Shape.Circle, radius = 0.45f, thickness = 0, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.55f, 0),
                speed = new Vector2(1.4f, 2.2f), drag = 3.5f, vel = new Vector3(0, 0.3f, 0), life = new Vector2(0.6f, 0.9f), size = new Vector2(0.45f, 0.7f), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360),
                sizeCurve = C(0, 0.5f, 1, 1.4f), col = GA(0, 0, 0.08f, 0.75f, 1, 0) });
            // Ancient only: crimson fire licking out of the chest, and crimson embers
            var anc = new GameObject("ancient_fire"); anc.transform.SetParent(g.transform, false);
            var gAnc = anc;   // children of this object are switched on only at Ancient
            Add(gAnc, new P { name = "flames", mat = mCrimson, mode = Mode.Upright, burst = 3, delay = T + 0.02f, shape = Shape.Edge, radius = 0.4f, at = top + new Vector3(0, 0.35f, 0),
                speed = V(0f), vel = new Vector3(0, 0.6f, 0), life = new Vector2(0.7f, 0.9f), size = new Vector2(0.8f, 1.1f), size3 = new Vector3(0.75f, 1.3f, 1f), sheet = new Vector2Int(2, 2),
                sizeCurve = C(0, 0.4f, 0.2f, 1f, 1, 0.6f), col = G(0, 1, 1, 1, 0, 0.12f, 1, 1, 1, 0.9f, 0.6f, 0.85f, 0.8f, 1, 0.7f, 1, 0.3f, 0.4f, 1, 0) });
            Add(gAnc, new P { name = "embers", mat = mCrimsonEmber, burst = 8, delay = T, shape = Shape.Sphere, radius = 0.35f, at = top, speed = new Vector2(0.3f, 0.8f), vel = new Vector3(0, 1.6f, 0),
                life = new Vector2(0.8f, 1.3f), size = new Vector2(0.04f, 0.07f), col = GA(0, 1, 0.6f, 1, 1, 0) });
            SavePrefab(g, "Sigil", "chest_open");

            // chest_fade: the open chest dissolves from the top down (burning edge in the rarity colour), sinking a little, dust at its base
            const float F = GMFxLootTimes.Fade;
            var fade = GS(L(F + 0.2f), G(0, 1, 1, 1, 1, 0.3f * F, 0.93f, 1, 1, 1, 0.65f * F, 0.6f, 1, 1, 1, 0.85f * F, 0.3f, 1, 1, 1, F, 0f, 1, 1, 1, F + 0.2f, 0f, 1, 1, 1));
            g = NewRoot("chest_fade");
            Add(g, ChestPart("fin_body", mBody, Vector3.zero, 0f, 0f, F + 0.2f, fade, 0.12f));
            Add(g, new P { name = "fin_under", mat = mGlow, mode = Mode.Decal, burst = 1, life = V(0.9f), size = V(2.6f), height = 0.4f, fudge = 2f, col = GA(0, 0.7f, 1, 0) });
            if (mLid) Add(g, ChestPart("fin_lid_open", mLid, hinge, -112f, 0f, F + 0.2f, fade, 0.12f));
            Add(g, new P { name = "dust", mat = mDust, rate = 5f, duration = F * 0.8f, shape = Shape.Circle, radius = 0.6f, thickness = 0.3f, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.15f, 0),
                speed = new Vector2(0.3f, 0.7f), drag = 2f, vel = new Vector3(0, 0.25f, 0), life = new Vector2(0.8f, 1.1f), size = new Vector2(0.5f, 0.8f), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360),
                sizeCurve = C(0, 0.5f, 1, 1.4f), col = GA(0, 0, 0.15f, 0.6f, 1, 0), max = 8 });
            Add(g, new P { name = "fin_motes", mat = mMote, rate = 6f, duration = F * 0.9f, shape = Shape.Sphere, radius = 0.4f, at = new Vector3(0, 0.45f, 0), speed = V(0f), vel = new Vector3(0, 0.9f, 0),
                life = new Vector2(0.6f, 0.9f), size = new Vector2(0.04f, 0.07f), col = GA(0, 1, 0.6f, 1, 1, 0), max = 10 });
            SavePrefab(g, "Sigil", "chest_fade");

            // loot_land: the item touches the ground
            g = NewRoot("loot_land");
            Add(g, new P { name = "fin_ring", mat = mRing, mode = Mode.Decal, burst = 1, life = V(0.35f), size = V(1.3f), height = 0.8f, sizeCurve = C(0, 0.2f, 1, 1f), col = GA(0, 1, 0.5f, 0.8f, 1, 0) });
            Add(g, new P { name = "dust", mat = mDust, burst = 4, spread = true, shape = Shape.Circle, radius = 0.15f, thickness = 0, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.1f, 0),
                speed = new Vector2(1.2f, 1.8f), drag = 4f, life = new Vector2(0.45f, 0.6f), size = new Vector2(0.35f, 0.5f), sheet = new Vector2Int(2, 2), rot = new Vector2(0, 360), sizeCurve = C(0, 0.5f, 1, 1.3f), col = GA(0, 0, 0.1f, 0.7f, 1, 0) });
            SavePrefab(g, "Sigil", "loot_land");

            // loot_beam: held over the landed item until the pickup: a thin vertical beam, a soft ground glow, a glint that pulses
            g = NewRoot("loot_beam");
            Add(g, new P { name = "fin_beam", mat = mSpill, mode = Mode.Upright, burst = 1, duration = 1f, life = V(H), size = V(1f), size3 = new Vector3(0.55f, 3.6f, 1f), at = new Vector3(0, 1.8f, 0),
                sizeX = CS(H, 0, 0.3f, 0.15f, 1f, H, 1f), col = GS(L(H), GA(0, 0, 0.12f, 1, H, 1)) });
            Add(g, new P { name = "fin_glow", mat = mGlow, mode = Mode.Decal, burst = 1, duration = 1f, life = V(H), size = V(1.4f), height = 1f, col = GS(L(H), GA(0, 0, 0.15f, 0.45f, H, 0.45f)) });
            Add(g, new P { name = "fin_glint", mat = mGlint, loop = true, duration = 0.8f, burst = 1, life = V(0.35f), size = V(0.55f), at = new Vector3(0, 0.25f, 0), rot = new Vector2(0, 45),
                sizeCurve = C(0, 0.2f, 0.4f, 1f, 1, 0.2f), col = GA(0, 0, 0.4f, 1, 1, 0) });
            SavePrefab(g, "Sigil", "loot_beam");

            // loot_streak: moved with the item as it flies to the hero (world-space motes left behind it)
            g = NewRoot("loot_streak");
            var sp = Add(g, new P { name = "fin_streak", mat = mStreak, world = true, rate = 0f, duration = 1f, life = new Vector2(0.18f, 0.26f), size = new Vector2(0.12f, 0.18f),
                speed = V(0f), sizeCurve = C(0, 1, 1, 0.2f), col = GA(0, 1, 1, 0), max = 40 });
            { var e = sp.emission; e.rateOverDistance = 45f; }
            Add(g, new P { name = "fin_head", mat = mFlash, burst = 1, duration = 1f, life = V(1f), size = V(0.5f), col = GA(0, 1, 1, 1) });
            SavePrefab(g, "Sigil", "loot_streak");

            // loot_pickup: at the hero's chest: a ring, a flash and a few motes rising in the rarity colour
            g = NewRoot("loot_pickup");
            Add(g, new P { name = "fin_flash", mat = mFlash, burst = 1, life = V(0.2f), size = V(0.95f), sizeCurve = C(0, 0.4f, 0.3f, 1f, 1, 1.1f), col = GA(0, 0.8f, 1, 0) });
            Add(g, new P { name = "fin_ring", mat = mRingUp, mode = Mode.Flat, burst = 1, life = V(0.4f), size = V(2.2f), at = new Vector3(0, -0.4f, 0), sizeCurve = C(0, 0.2f, 1, 1f), col = GA(0, 1, 0.5f, 0.8f, 1, 0) });
            Add(g, new P { name = "fin_motes", mat = mMote, burst = 8, shape = Shape.Sphere, radius = 0.3f, speed = new Vector2(0.4f, 1.0f), vel = new Vector3(0, 1.2f, 0), drag = 1f,
                life = new Vector2(0.6f, 0.9f), size = new Vector2(0.05f, 0.08f), col = GA(0, 1, 0.6f, 1, 1, 0) });
            SavePrefab(g, "Sigil", "loot_pickup");

            // loot_item_default: what drops when Core passes no item model (a cloth bundle)
            var sack = Load<GameObject>(SackSrc);
            if (sack) { var s = (GameObject)Object.Instantiate(sack); s.name = "loot_item_default"; SavePrefab(s, "Sigil", "loot_item_default"); }
        }
    }

    /// Times shared by the prefabs (keep in step with GMFxLoot's constants).
    static class GMFxLootTimes { public const float Hold = 120f, Lid = 0.12f, Fade = 1.45f; }
}
