using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Gravemarch.FXEditor
{
    /// Round 17 (owner note 3: "i think we need actual spikes"): Grave Spikes as solid bone.
    /// Survey of the candidate meshes, then (after the pick) the spike meshes, the bone material and the prefabs.
    /// Run: Tools\RunUnity.ps1 -Method Gravemarch.FXEditor.GMFxSpikes.Round17Survey   (mesh sheets, province thumbnails, the "before" shots)
    public static class GMFxSpikes
    {
        const string DR = "Assets/Synty/PolygonDungeonRealms/Models/", DFo = "Assets/Synty/PolygonDarkFortress/Models/";
        static string ShotDir => Path.GetFullPath("docs/shots/round17/spikes/survey");

        static readonly (string sheet, string[] paths)[] Groups =
        {
            ("A_hell_spikes", new[] { DR + "SM_Prop_Hell_Spike_01.fbx", DR + "SM_Prop_Hell_Spikes_01.fbx", DR + "SM_Prop_Hell_Spikes_02.fbx",
                DR + "SM_Env_Hell_Spikes_01.fbx", DR + "SM_Env_Hell_Spikes_02.fbx", DR + "SM_Env_Hell_Spikes_03.fbx", DR + "SM_Env_Hell_Spikes_04.fbx", DR + "SM_Env_Hell_Spikes_05.fbx", DR + "SM_Env_Hell_Spikes_06.fbx" }),
            ("B_ribs_horns", new[] { DR + "SM_Env_Bone_Rib_01.fbx", DR + "SM_Env_Bone_Rib_02.fbx", DR + "SM_Env_Bone_Rib_03.fbx", DR + "SM_Env_Bone_Rib_04.fbx", DR + "SM_Env_Bone_Rib_05.fbx", DR + "SM_Env_Bone_Rib_06.fbx",
                DR + "SM_Prop_HornSmall_01.fbx", DR + "SM_Prop_HornSmall_02.fbx", DR + "SM_Prop_BigHorn_01.fbx" }),
            ("C_thorns", new[] { DFo + "SM_Env_Thorns_01.fbx", DFo + "SM_Env_Thorns_02.fbx", DFo + "SM_Env_Thorns_03.fbx", DFo + "SM_Env_Thorns_04.fbx", DFo + "SM_Env_Thorns_05.fbx", DFo + "SM_Env_Thorns_06.fbx", DFo + "SM_Env_Thorns_07.fbx" }),
        };

        public static void Round17Survey()
        {
            Survey();
            SceneThumbs();
            GMFxPreview.Round17Before();
        }

        // ------------------------------------------------------------------ build
        // Survey result (docs/shots/round17/spikes/survey): no Synty mesh fits. Hell_Spike(s) are thin stakes, Env_Hell_Spikes
        // are 5 to 7 m rock crags (stone, not bone), the Bone_Rib meshes are 12 to 24 m arches, the horns are banded drinking
        // horns, the thorns are flat cards. So the spikes are the brief's fallback: faceted bone tusks built here.

        static Material mBone, mEarth, mCrack, mDust;
        static Mesh[] mMain, mSide3, mSide4, mSide6;
        static Mesh mClod, mChip;
        static bool ready;

        static readonly Color Tip = Hex("F0E6C6"), Body = Hex("D6C597"), Root = Hex("5A4526"), Flash = Hex("ECDDA8");
        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        /// Meshes, materials and the crack texture. Safe to call more than once per build.
        public static void Prepare()
        {
            if (ready && mBone) return;
            if (!GMFxKit.noiseTex) GMFxKit.noiseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(GMFxKit.Root + "Textures/T_Noise.asset");
            GMFxKit.Folder("Meshes"); GMFxKit.Folder("Materials"); GMFxKit.Folder("Textures");

            mBone = BoneMat("Bone_Spike", Tip, Body, Root, 0.22f, 0.55f, 0.1f, 0.3f);
            mEarth = BoneMat("Bone_Earth", Hex("5A4526"), Hex("4A3823"), Hex("2E2216"), 0.5f, 0.7f, 0.22f, 0f);

            // a radial crack: dark centre, eight jagged cracks with a branch each (the mask is the darkness)
            var crack = GMFxKit.MakeTex("T_BoneCrack", 256, 256, (u, v) =>
            {
                float x = u - 0.5f, y = v - 0.5f, r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
                float best = Mathf.Clamp01(1f - r / 0.11f) * 1.2f;
                for (int k = 0; k < 8; k++)
                {
                    float ak = (k + 0.37f * Mathf.Sin(k * 7.1f)) / 8f * Mathf.PI * 2f, len = 0.3f + 0.16f * (0.5f + 0.5f * Mathf.Sin(k * 3.3f));
                    if (r > len) continue;
                    float wig = ak + 0.22f * Mathf.Sin(r * 31f + k) * r + 0.08f * Mathf.Sin(r * 77f + k * 2f);
                    float da = Mathf.DeltaAngle(a * Mathf.Rad2Deg, wig * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                    float d = Mathf.Abs(da) * r, w = 0.026f * (1f - r / len) + 0.003f;
                    best = Mathf.Max(best, 1f - d / w);
                    if (r > len * 0.45f)   // a branch off each crack
                    {
                        float ab = wig + (k % 2 == 0 ? 0.5f : -0.5f) * (r - len * 0.45f) / Mathf.Max(0.01f, r);
                        float db = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, ab * Mathf.Rad2Deg) * Mathf.Deg2Rad) * r;
                        best = Mathf.Max(best, (1f - db / (w * 0.75f)) * 0.9f);
                    }
                }
                return best;
            });
            mCrack = GMFxKit.Sprite("Sigil_Bone_Crack_Ground", crack, new Color(0.13f, 0.09f, 0.05f), new Color(0.07f, 0.045f, 0.025f), new Color(0.03f, 0.02f, 0.01f),
                1f, 0.12f, 0.12f, 0.3f, 0.7f, 0.1f, 0, 1, false, 0, 0.9f, true);
            mDust = GMFxKit.Sprite("Sigil_Bone_Dust", GMFxKit.Tex(GMFxKit.AI + "Shapes/Smoke17.png"), new Color(0.2f, 0.14f, 0.08f), new Color(0.32f, 0.23f, 0.13f), new Color(0.42f, 0.32f, 0.19f),
                1f, 0.12f, 0.2f, 0.15f, 0.55f, 0.15f, 0.3f, 1.3f, false, 0, 0.6f);

            var rnd = new System.Random(1701);
            mMain = new Mesh[3]; mSide3 = new Mesh[3]; mSide4 = new Mesh[3]; mSide6 = new Mesh[2];
            for (int i = 0; i < 3; i++)
            {
                // main: 1.8 m, 0.46 m wide at the root (the brief's 0.35 read as a needle from the 19 m camera), raked 12 degrees toward +Z (the line), the top third bent further forward
                var mb = Tusk(rnd, 1.8f, 0.23f, new Vector3(0, Mathf.Cos(12f * Mathf.Deg2Rad), Mathf.Sin(12f * Mathf.Deg2Rad)),
                    new Vector3((float)(rnd.NextDouble() - 0.5) * 0.6f, 0, 1f).normalized, 0.12f + (float)rnd.NextDouble() * 0.08f, true);
                mMain[i] = mb.Build("M_BoneSpike_Main_" + (char)('a' + i));
                mSide3[i] = Cluster(rnd, 3, new Vector2(0.7f, 1.1f), 0, 0.3f).Build("M_BoneSpike_Side3_" + (char)('a' + i));
                mSide4[i] = Cluster(rnd, 4, new Vector2(0.8f, 1.3f), 0, 0.36f).Build("M_BoneSpike_Side4_" + (char)('a' + i));
                if (i < 2) mSide6[i] = Cluster(rnd, 6, new Vector2(0.9f, 1.5f), 6, 0.42f).Build("M_BoneSpike_Side6Teeth_" + (char)('a' + i));
            }
            var clod = GMFxKit.Lathe(5, new[] { (-0.5f, 0f), (-0.22f, 0.5f), (0.2f, 0.42f), (0.5f, 0f) }, 0.28f, 1717);
            for (int i = 0; i < clod.uv.Count; i++) clod.uv[i] = new Vector2(0.5f, 0.5f);
            mClod = clod.Build("M_BoneClod");
            var chip = GMFxKit.Lathe(3, new[] { (-0.5f, 0f), (-0.1f, 0.5f), (0.5f, 0f) }, 0.22f, 1718);
            for (int i = 0; i < chip.uv.Count; i++) chip.uv[i] = new Vector2(0.55f, 0.8f);
            mChip = chip.Build("M_BoneChip");
            ready = true;
        }

        static Material BoneMat(string name, Color tip, Color body, Color root, float rootTop, float tipFrom, float variation, float flash)
        {
            var m = new Material(Shader.Find("Gravemarch/FX/Bone")) { name = name };
            m.SetColor("_ColorTip", tip); m.SetColor("_ColorBody", body); m.SetColor("_ColorRoot", root);   // plain colours: sRGB
            m.SetFloat("_RootTop", rootTop); m.SetFloat("_TipFrom", tipFrom); m.SetFloat("_Variation", variation); m.SetFloat("_Grain", 0.07f);
            m.SetColor("_Emission", Flash.linear); m.SetFloat("_EmissionStrength", flash); m.SetFloat("_Smoothness", 0.28f);
            m.enableInstancing = false;
            return GMFxKit.Save(m, GMFxKit.Root + "Materials/" + name + ".mat");
        }

        /// A faceted tusk with its root at the origin: six sides, the axis along `axis`, the top third bent toward `bendDir`
        /// by `bend` metres, two notch rings, buried 16% below the origin so the sink never shows a cut end.
        /// UV.y = height (0 root, 1 tip), UV.x = this tusk's tone.
        static GMFxKit.MB Tusk(System.Random rnd, float H, float r0, Vector3 axis, Vector3 bendDir, float bend, bool notches)
        {
            float R() => (float)rnd.NextDouble();
            float tone = 0.25f + R() * 0.5f;
            var prof = new List<(float t, float r)> { (-0.16f, 1.06f), (0f, 1f), (0.1f, 0.94f), (0.2f, 0.86f) };
            if (notches) prof.AddRange(new[] { (0.235f, 0.74f), (0.265f, 0.84f) });
            prof.AddRange(new[] { (0.38f, 0.72f), (0.5f, 0.6f) });
            if (notches) prof.AddRange(new[] { (0.535f, 0.48f), (0.565f, 0.56f) });
            prof.AddRange(new[] { (0.68f, 0.42f), (0.8f, 0.28f), (0.9f, 0.15f), (1f, 0f) });
            const int N = 6;
            Vector3 S(float t) => axis * (t * H) + bendDir * (bend * Mathf.Pow(Mathf.Max(0f, t), 2.5f));
            float twist = R();
            var rings = new Vector3[prof.Count][];
            for (int k = 0; k < prof.Count; k++)
            {
                float t = prof[k].t; Vector3 c = S(t);
                Vector3 T = (S(t + 0.01f) - S(t - 0.01f)).normalized;
                Vector3 u = Vector3.Cross(T, Mathf.Abs(T.z) < 0.9f ? Vector3.forward : Vector3.right).normalized, v = Vector3.Cross(T, u);
                rings[k] = new Vector3[N];
                for (int i = 0; i < N; i++)
                {
                    if (prof[k].r <= 0) { rings[k][i] = c + (u * (R() - 0.5f) + v * (R() - 0.5f)) * r0 * 0.15f; continue; }
                    float a = (i + twist + (R() - 0.5f) * 0.25f) / N * Mathf.PI * 2f, rad = r0 * prof[k].r * (1f + (R() - 0.5f) * 0.18f);
                    rings[k][i] = c + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * rad;
                }
            }
            var mb = new GMFxKit.MB();
            for (int k = 0; k < prof.Count - 1; k++)
            {
                Vector2 u0 = new(tone, Mathf.Clamp01(prof[k].t)), u1 = new(tone, Mathf.Clamp01(prof[k + 1].t));
                for (int i = 0; i < N; i++)
                {
                    int j = (i + 1) % N;
                    if (prof[k + 1].r <= 0)
                    {
                        int b = mb.v.Count; mb.Add(rings[k][i], u0); mb.Add(rings[k][j], u0); mb.Add(rings[k + 1][0], u1);
                        mb.t.AddRange(new[] { b, b + 1, b + 2 });
                    }
                    else mb.QuadUV(rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i], u0, u0, u1, u1);
                }
            }
            return mb;
        }

        /// Side spikes round the main one: n tusks leaning 15 to 30 degrees outward at spread yaws, plus `teeth` short teeth
        /// on a ring at `teethR`... the whole cluster stays inside the 1.7 m hit radius (footprint about 1.4 m).
        static GMFxKit.MB Cluster(System.Random rnd, int n, Vector2 h, int teeth, float baseR)
        {
            float R() => (float)rnd.NextDouble();
            var mb = new GMFxKit.MB(); float off = R() * 360f;
            for (int j = 0; j < n; j++)
            {
                float yaw = (off + (j + (R() - 0.5f) * 0.45f) / n * 360f) * Mathf.Deg2Rad, lean = Mathf.Lerp(15f, 30f, R()) * Mathf.Deg2Rad;
                Vector3 o = new(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
                float H = Mathf.Lerp(h.x, h.y, R());
                var t = Tusk(rnd, H, H * 0.11f, (Vector3.up * Mathf.Cos(lean) + o * Mathf.Sin(lean)).normalized, o, H * 0.08f, R() > 0.5f);
                mb.Append(t, Matrix4x4.Translate(o * (baseR + R() * 0.12f)));
            }
            for (int j = 0; j < teeth; j++)
            {
                float yaw = (j + 0.5f + (R() - 0.5f) * 0.3f) / teeth * Mathf.PI * 2f, lean = 25f * Mathf.Deg2Rad;
                Vector3 o = new(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
                float H = Mathf.Lerp(0.45f, 0.55f, R());
                var t = Tusk(rnd, H, 0.08f, (Vector3.up * Mathf.Cos(lean) + o * Mathf.Sin(lean)).normalized, o, 0.03f, false);
                mb.Append(t, Matrix4x4.Translate(o * 0.78f));
            }
            return mb;
        }

        // ------------------------------------------------------------------ particle pieces

        /// One solid piece that erupts (to 112% at 0.09 s, 100% at 0.16 s), holds, and sinks straight down from `sinkAt`
        /// (slow start, fast end) until it is gone at `end`. Times are from the effect's start.
        static ParticleSystem Erupt(GameObject g, string name, Mesh[] meshes, float delay, float sinkAt, float end, Vector3 scale, float depth, Vector2 yaw, float emissionFor = 0.15f)
        {
            float life = end - delay;
            var p = new GMFxKit.P
            {
                name = name, mat = mBone, mesh = meshes[0], mode = GMFxKit.Mode.Mesh, burst = 1, delay = delay, life = new Vector2(life, life), size3 = scale,
                rot3 = true, rotA = new Vector3(0, yaw.x, 0), rotB = new Vector3(0, yaw.y, 0),
                sizeY = GMFxKit.C(0, 0, 0.09f / life, 1.12f, 0.16f / life, 1f, 1, 1),
                sizeX = GMFxKit.C(0, 0.55f, 0.09f / life, 1.06f, 0.16f / life, 1f, 1, 1),
                sizeZ = GMFxKit.C(0, 0.55f, 0.09f / life, 1.06f, 0.16f / life, 1f, 1, 1),
                col = GMFxKit.G(0, 1, 1, 1, 1, emissionFor / life, 0, 1, 1, 1, 1, 0, 1, 1, 1),
            };
            var ps = GMFxKit.Add(g, p);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.SetMeshes(meshes); r.meshDistribution = ParticleSystemMeshDistribution.UniformRandom;
            float s0 = (sinkAt - delay) / life, dur = end - sinkAt, vmax = 2f * depth / dur;
            var vol = ps.velocityOverLifetime; vol.enabled = true; vol.space = ParticleSystemSimulationSpace.Local;
            var zero = GMFxKit.C(0, 0, 1, 0);
            vol.x = new ParticleSystem.MinMaxCurve(0f, zero); vol.z = new ParticleSystem.MinMaxCurve(0f, zero);
            vol.y = new ParticleSystem.MinMaxCurve(-vmax, GMFxKit.C(0, 0, s0, 0, 1, 1));
            return ps;
        }

        static GMFxKit.P CrackDecal(float size, float fadeFrom, float fadeTo, float delay = 0f) => new GMFxKit.P
        {
            name = "crack", mat = mCrack, mode = GMFxKit.Mode.Decal, burst = 1, delay = delay, duration = Mathf.Max(1f, fadeTo), life = new Vector2(fadeTo - delay, fadeTo - delay), size = new Vector2(size, size), height = 1.0f,
            rot = new Vector2(0, 360), sizeCurve = GMFxKit.C(0, 0.45f, 0.06f / (fadeTo - delay), 1f, 1, 1.03f),
            col = GMFxKit.GA(0, 1, (fadeFrom - delay) / (fadeTo - delay), 1, 1, 0),
        };

        static GMFxKit.P Dust(int n, float radius, float size, float delay = 0f) => new GMFxKit.P
        {
            name = "dust", mat = mDust, burst = n, delay = delay, spread = true, shape = GMFxKit.Shape.Circle, radius = radius, thickness = 0, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.18f, 0),
            speed = new Vector2(1.4f, 2.6f), drag = 3.5f, vel = new Vector3(0, 0.45f, 0), life = new Vector2(0.55f, 0.85f), size = new Vector2(size * 0.7f, size * 1.1f),
            rot = new Vector2(0, 360), spin = new Vector2(-40, 40), sheet = new Vector2Int(1, 1),
            sizeCurve = GMFxKit.C(0, 0.55f, 0.3f, 1f, 1, 1.35f),
            col = GMFxKit.G(0, 1, 1, 1, 0.8f, 0.4f, 0.85f, 1, 1, 0.6f, 1, 0.25f, 1, 1, 0),
        };

        static GMFxKit.P Clods(int n, float radius, Vector2 speed, Vector2 size, float delay = 0f, string name = "clods") => new GMFxKit.P
        {
            name = name, mat = mEarth, mesh = mClod, mode = GMFxKit.Mode.Mesh, burst = n, delay = delay, shape = GMFxKit.Shape.Cone, angle = 38f, radius = radius, shapeEuler = new Vector3(-90, 0, 0),
            speed = speed, gravity = 1f, life = new Vector2(0.5f, 0.72f), size = size, size3 = new Vector3(1f, 0.8f, 1.1f),
            rot3 = true, rotA = Vector3.zero, rotB = new Vector3(360, 360, 360), spin3 = new Vector3(260, 340, 0), sizeCurve = GMFxKit.C(0, 1, 0.8f, 1, 1, 0.3f), col = GMFxKit.GA(0, 1, 1, 1),
        };

        // ------------------------------------------------------------------ prefabs

        /// bone_burst (levels 1-2), bone_burst_t2 (3-4), bone_burst_t3 (5); and bone_chips (one per foe hit, at the chest).
        /// Origin on the ground at the spike point, +Z along the line. Everything is done by 1.35 s (pool life 1.4 s).
        public static void BuildBursts()
        {
            Prepare();
            for (int t = 1; t <= 3; t++)
            {
                string key = t == 1 ? "bone_burst" : "bone_burst_t" + t;
                var g = GMFxKit.NewRoot(key);
                float mainH = t == 1 ? 1.8f : t == 2 ? 2.2f : 2.6f, s = mainH / 1.8f, sw = t == 1 ? 1f : t == 2 ? 1.12f : 1.25f;
                Erupt(g, "main", mMain, 0f, 0.7f, 1.05f, new Vector3(sw, s, sw), mainH * 1.25f, new Vector2(-20, 20));
                Erupt(g, "sides", t == 1 ? mSide3 : t == 2 ? mSide4 : mSide6, 0.03f, 0.7f, 1.05f, Vector3.one, (t == 3 ? 1.5f : 1.3f) * 1.25f, new Vector2(0, 360));
                GMFxKit.Add(g, CrackDecal(t == 1 ? 1.6f : t == 2 ? 1.9f : 2.3f, 1.05f, 1.35f));
                GMFxKit.Add(g, Dust(t == 3 ? 12 : 9, 0.35f, t == 3 ? 0.8f : 0.65f));
                GMFxKit.Add(g, Clods(t == 1 ? 9 : t == 2 ? 10 : 12, 0.35f, new Vector2(3.1f, 4.4f), new Vector2(0.09f, 0.17f)));
                GMFxKit.Add(g, Clods(4, 0.3f, new Vector2(0.6f, 1.4f), new Vector2(0.05f, 0.09f), 0.74f, "crumbs"));
                GMFxKit.SavePrefab(g, "Sigil", key);
            }

            var c = GMFxKit.NewRoot("bone_chips");   // at the struck foe's chest, +Z away from the spike
            GMFxKit.Add(c, new GMFxKit.P
            {
                name = "chips", mat = mBone, mesh = mChip, mode = GMFxKit.Mode.Mesh, burst = 8, shape = GMFxKit.Shape.Cone, angle = 55f, radius = 0.2f,
                speed = new Vector2(2.4f, 4.4f), gravity = 1.3f, life = new Vector2(0.4f, 0.6f), size = new Vector2(0.06f, 0.12f), size3 = new Vector3(0.7f, 0.7f, 1.6f),
                rot3 = true, rotA = Vector3.zero, rotB = new Vector3(360, 360, 360), spin3 = new Vector3(420, 300, 0), sizeCurve = GMFxKit.C(0, 1, 0.75f, 1, 1, 0.2f), col = GMFxKit.GA(0, 1, 1, 1),
            });
            GMFxKit.SavePrefab(c, "Sigil", "bone_chips");
            Debug.Log("[GMFxSpikes] bone_burst, _t2, _t3, bone_chips built");
        }

        /// lord_spikes: bone spikes burst along the 12 m lane at 0.7 s (when Core deals the damage), rippling outward from
        /// the lord over 0.12 s, hold, and sink by 1.95 s (pool life 2.4 s). Added to the lane's tell and strike decals.
        public static void LaneSpikes(GameObject g)
        {
            Prepare();
            for (int k = 0; k < 4; k++)
            {
                float d = 0.7f + 0.04f * k, zc = 1.6f + 2.75f * k;
                var ps = Erupt(g, "spikes" + k, mMain, d, 1.6f + 0.04f * k, 1.95f + 0.04f * k, new Vector3(0.8f, 0.75f, 0.8f), 1.8f, new Vector2(-40, 40));
                ps.transform.localPosition = new Vector3(0, 0, zc);
                var main = ps.main; main.startSizeX = new ParticleSystem.MinMaxCurve(0.65f, 0.95f); main.startSizeY = new ParticleSystem.MinMaxCurve(0.6f, 0.9f); main.startSizeZ = new ParticleSystem.MinMaxCurve(0.65f, 0.95f);
                var e = ps.emission; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 4) }); main.maxParticles = 6;
                var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.SingleSidedEdge; sh.radius = 1.35f; sh.rotation = new Vector3(0, 90, 0); sh.radiusThickness = 1f;
            }
            var cl = Clods(16, 0.3f, new Vector2(2.6f, 3.8f), new Vector2(0.08f, 0.15f), 0.7f);
            cl.shape = GMFxKit.Shape.Edge; cl.radius = 5.5f; cl.at = new Vector3(0, 0.05f, 6f); cl.euler = new Vector3(0, -90, 0); cl.shapeEuler = Vector3.zero; cl.speed = new Vector2(2.6f, 3.8f);
            GMFxKit.Add(g, cl);
            var du = Dust(14, 0.3f, 0.7f, 0.7f); du.shape = GMFxKit.Shape.Edge; du.radius = 5.5f; du.spread = false; du.at = new Vector3(0, 0.15f, 6f); du.euler = new Vector3(0, -90, 0); du.shapeEuler = Vector3.zero; du.speed = new Vector2(0.4f, 1.2f);
            GMFxKit.Add(g, du);
        }

        /// Triangle and particle counts per prefab, and the worst case the brief names (two lines of 8 points at t3),
        /// into docs/shots/round17/spikes/perf.txt. The frame time itself needs Core's 110-crowd autotest in a player.
        public static void Perf()
        {
            var sb = new StringBuilder();
            int worst = 0;
            foreach (var key in new[] { "bone_burst", "bone_burst_t2", "bone_burst_t3", "bone_chips", "lord_spikes" })
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>(GMFxKit.Root + "Sigil/FX_Sigil_" + key + ".prefab");
                if (!pf) { sb.AppendLine(key + ": MISSING"); continue; }
                int systems = 0, maxTris = 0, solids = 0;
                foreach (var ps in pf.GetComponentsInChildren<ParticleSystem>(true))
                {
                    systems++;
                    var r = ps.GetComponent<ParticleSystemRenderer>();
                    if (r.renderMode != ParticleSystemRenderMode.Mesh || r.sharedMaterial == null || r.sharedMaterial.shader.name != "Gravemarch/FX/Bone") continue;
                    var meshes = new Mesh[r.meshCount]; r.GetMeshes(meshes);
                    int t = meshes.Where(m => m).Select(m => (int)(m.GetIndexCount(0) / 3)).DefaultIfEmpty(0).Max();
                    int n = ps.emission.burstCount > 0 ? ps.emission.GetBurst(0).maxCount : 1;
                    maxTris += t * n; solids += n;
                }
                sb.AppendLine($"{key}: {systems} particle systems, {solids} solid mesh particles, up to {maxTris} triangles of solid bone/earth");
                if (key == "bone_burst_t3") worst = maxTris;
            }
            sb.AppendLine($"worst case in the brief (two lines of 8 points at t3, all alive at once): {16 * worst} triangles, 16 x 6 particle systems");
            File.WriteAllText(Path.GetFullPath("docs/shots/round17/spikes/perf.txt"), sb.ToString());
            Debug.Log("[GMFxSpikes] perf\n" + sb);
        }

        public static void Round17Finish() { Perf(); GMFxPreview.Round17ClipsOnly(); }

        // ------------------------------------------------------------------ survey

        /// Each candidate from two sides (3/4 front, then side) on a dark umber ground colour, 6 cells per row, plus sizes,
        /// pivots, triangle counts and materials in survey.txt.
        public static void Survey()
        {
            Directory.CreateDirectory(ShotDir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.5f; sun.color = new Color(1f, 0.93f, 0.82f);
            sun.transform.rotation = Quaternion.Euler(42, -35, 0);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.32f, 0.3f, 0.34f);
            var cam = new GameObject("cam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.13f, 0.1f, 0.08f); cam.fieldOfView = 30f; cam.nearClipPlane = 0.01f; cam.farClipPlane = 200f;
            cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            const int S = 400;
            var rt = new RenderTexture(S, S, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt;
            var cell = new Texture2D(S, S, TextureFormat.RGB24, false);
            var txt = new StringBuilder();
            foreach (var (sheet, paths) in Groups)
            {
                int cols = 6, cells = paths.Length * 2, rows = (cells + cols - 1) / cols;
                var big = new Texture2D(cols * S, rows * S, TextureFormat.RGB24, false);
                var fill = Enumerable.Repeat(new Color32(20, 16, 12, 255), big.width * big.height).ToArray(); big.SetPixels32(fill);
                txt.AppendLine($"== sheet {sheet} (each mesh: 3/4 view, then side view; left to right, top to bottom)");
                for (int i = 0; i < paths.Length; i++)
                {
                    var src = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
                    if (!src) { txt.AppendLine($"{i + 1}. MISSING {paths[i]}"); continue; }
                    var go = (GameObject)Object.Instantiate(src);
                    var rs = go.GetComponentsInChildren<Renderer>();
                    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                    int tris = 0, verts = 0; var mats = new HashSet<string>(); bool readable = true;
                    foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) { var m = mf.sharedMesh; if (!m) continue; tris += (int)(m.GetIndexCount(0) / 3); for (int s = 1; s < m.subMeshCount; s++) tris += (int)(m.GetIndexCount(s) / 3); verts += m.vertexCount; readable &= m.isReadable; }
                    foreach (var r in rs) foreach (var m in r.sharedMaterials) if (m) mats.Add(m.name + " (" + m.shader.name + ")");
                    txt.AppendLine($"{i + 1}. {Path.GetFileNameWithoutExtension(paths[i])}: size {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00} m, min y {b.min.y:0.00}, centre {b.center.x:0.00},{b.center.z:0.00}, {tris} tris, {verts} verts, readable {readable}, materials {string.Join("; ", mats)}");
                    float rad = b.extents.magnitude;
                    for (int v = 0; v < 2; v++)
                    {
                        Vector3 dir = v == 0 ? new Vector3(0.55f, 0.35f, -1f).normalized : new Vector3(1f, 0.2f, 0.02f).normalized;
                        cam.transform.position = b.center + dir * (rad / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f);
                        cam.transform.LookAt(b.center);
                        cam.Render();
                        RenderTexture.active = rt; cell.ReadPixels(new Rect(0, 0, S, S), 0, 0); cell.Apply(); RenderTexture.active = null;
                        int k = i * 2 + v, cx = k % cols, cy = rows - 1 - k / cols;
                        big.SetPixels(cx * S, cy * S, S, S, cell.GetPixels());
                    }
                    Object.DestroyImmediate(go);
                }
                big.Apply();
                File.WriteAllBytes(Path.Combine(ShotDir, sheet + ".png"), big.EncodeToPNG());
                Object.DestroyImmediate(big);
            }
            File.WriteAllText(Path.Combine(ShotDir, "survey.txt"), txt.ToString());
            cam.targetTexture = null; rt.Release();
            Debug.Log("[GMFxSpikes] survey -> " + ShotDir);
        }

        /// One high-camera frame at each battle scene's field centre, to pick a dark and a bright province for the shots.
        public static void SceneThumbs()
        {
            Directory.CreateDirectory(ShotDir);
            foreach (var path in Directory.GetFiles("Assets/Gravemarch/World/Scenes", "Battle_*.unity"))
            {
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                Physics.SyncTransforms();
                var markers = Object.FindAnyObjectByType<BattleMarkers>();
                Vector3 c = markers ? markers.centre : Vector3.zero, f = markers && markers.heroStart ? markers.heroStart.forward : Vector3.forward; f.y = 0; f.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, f); c = c + right * 6f - f * 2f;
                if (Physics.Raycast(c + Vector3.up * 30f, Vector3.down, out var hit, 80f, ~((1 << 2) | (1 << 8) | (1 << 9)), QueryTriggerInteraction.Ignore)) c.y = hit.point.y;
                var cam = new GameObject("thumbcam").AddComponent<Camera>();
                var rot = Quaternion.LookRotation(f) * Quaternion.Euler(50, 0, 0);
                cam.transform.SetPositionAndRotation(c + Vector3.up - f * 1.2f - rot * Vector3.forward * 19f, rot);
                cam.fieldOfView = 40f; cam.nearClipPlane = 0.2f; cam.farClipPlane = 400f; cam.allowHDR = true;
                var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true; data.requiresDepthTexture = true;
                var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt;
                cam.Render();
                var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(ShotDir, "province_" + Path.GetFileNameWithoutExtension(path) + ".png"), tex.EncodeToPNG());
                cam.targetTexture = null; rt.Release();
            }
            Debug.Log("[GMFxSpikes] province thumbnails -> " + ShotDir);
        }
    }
}
