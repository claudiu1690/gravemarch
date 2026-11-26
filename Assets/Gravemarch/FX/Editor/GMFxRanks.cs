using UnityEngine;
using UnityEngine.Rendering;
using static Gravemarch.FXEditor.GMFxKit;

namespace Gravemarch.FXEditor
{
    /// Round 18, second request (lead): rank rings under specials (brief D) and the Warden's entrance (brief A).
    /// Part of GMFxSpawn: it shares that class's materials and meshes and is built by GMFxSpawn.BuildAll.
    public static partial class GMFxSpawn
    {
        // ================================================================== rank rings (brief D)

        /// rank_ring_captain / _elite / _warden / _champion: a subtle projected ring under a special, played as a FOLLOW effect
        /// (FxFollow keeps the world rotation; FxPool multiplies the size by the enemy's scale). Radius 1.0 m at scale 1, so
        /// 1.3 m under a captain or elite at 1.3, 1.5 m under the Warden, 1.6 m under the champion. A faint dark disc under the
        /// line, the line itself (its shape tells the rank too), six slow motes. Held pieces live an hour: stop with linger 0.
        /// Colours: captain bone white #E6DFC8, elite violet #B48CFF, champion blood red #E0442E (brief C); the Warden is
        /// burnished copper with a crimson edge (not the brief's gold, which the shrine uses).
        static void Ranks()
        {
            float Rho(float u, float v) => new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
            float Ang(float u, float v) => Mathf.Atan2(v - 0.5f, u - 0.5f);
            float Line(float p, float at, float w) => 1f - Mathf.Abs(p - at) / w;
            // distance along the circle (texture units, at radius p) to the nearest of n spokes
            float Spoke(float a, float p, int n, float off = 0f) { float f = a / (Mathf.PI * 2f) * n - off; return Mathf.Abs(f - Mathf.Round(f)) * (Mathf.PI * 2f / n) * p * 0.5f; }

            var tCap = MakeTex("T_RankCaptain", 512, 512, (u, v) =>
            {
                float p = Rho(u, v), a = Ang(u, v);
                float best = Mathf.Max(Line(p, 0.86f, 0.022f), Line(p, 0.775f, 0.011f) * 0.8f);
                if (p > 0.775f && p < 0.86f) best = Mathf.Max(best, (1f - Spoke(a, p, 8) / 0.006f) * 0.75f);
                return best;
            });
            var tEli = MakeTex("T_RankElite", 512, 512, (u, v) =>
            {
                float p = Rho(u, v), a = Ang(u, v);
                float best = Mathf.Max(Line(p, 0.85f, 0.02f), Line(p, 0.7f, 0.009f) * 0.6f);
                float dt = Spoke(a, p, 4, 0.5f), dr = Mathf.Abs(p - 0.85f) * 0.5f;
                return Mathf.Max(best, Mathf.Clamp01((1f - (dr / 0.045f + dt / 0.03f)) * 5f));   // a diamond on the ring at each quarter
            });
            var tWar = MakeTex("T_RankWarden", 512, 512, (u, v) =>
            {
                float p = Rho(u, v), a = Ang(u, v);
                float band = Mathf.Clamp01((1f - Mathf.Abs(p - 0.85f) / 0.045f) * 2.2f);
                float best = band * (Spoke(a, p, 12, 0.5f) < 0.008f ? 0.15f : 1f);
                best = Mathf.Max(best, Line(p, 0.95f, 0.008f) * 0.7f);
                if (p < 0.8f && p > 0.66f)   // six teeth pointing in
                {
                    float along = Mathf.InverseLerp(0.8f, 0.66f, p);
                    best = Mathf.Max(best, Mathf.Clamp01((1f - Spoke(a, p, 6) / (0.03f * (1f - along) + 0.002f)) * 3f) * 0.9f);
                }
                return best;
            });
            var tCha = MakeTex("T_RankChampion", 512, 512, (u, v) =>
            {
                float p = Rho(u, v), a = Ang(u, v);
                float best = Mathf.Max(Line(p, 0.82f, 0.02f), Line(p, 0.7f, 0.01f) * 0.6f);
                if (p > 0.82f && p < 0.98f)   // twelve thorns pointing out
                {
                    float along = Mathf.InverseLerp(0.82f, 0.98f, p);
                    best = Mathf.Max(best, Mathf.Clamp01((1f - Spoke(a, p, 12) / (0.03f * (1f - along) + 0.002f)) * 3f));
                }
                return best;
            });
            var disc = Load<Texture2D>(Root + "Textures/T_ShrineDisc.asset");
            Color dk = Hex("070604");
            var mDark = Sprite("Rank_Dark", disc, dk, dk, dk, 1f, 0f, 0.3f, 0.2f, 0.6f, 0.2f, 0, 1, false, 0, 0.35f, true);

            void One(string key, Texture2D tex, Color edge, Color mid, Color core, float spin)
            {
                var line = Sprite("Rank_" + key, tex, edge, mid, core, 0.6f, 0.1f, 0.2f, 0.06f, 0.55f, 0.2f, 0, 1, false, 0, 0.85f, true);
                var mote = Sprite("Rank_" + key + "_Mote", tRadial, edge, mid * 1.2f, core * 1.3f, 0f, 0.35f, 0.25f, 0.1f, 0.45f, 0.1f);
                const float Hold = 3600f;
                var g = NewRoot("rank_ring_" + key);
                Add(g, new P { name = "dark", mat = mDark, mode = Mode.Decal, burst = 1, duration = 1f, life = V(Hold), size = V(2.5f), height = 0.8f, fudge = 2f, col = GS(L(Hold), GA(0, 0, 0.3f, 1, Hold, 1)) });
                Add(g, new P { name = "ring", mat = line, mode = Mode.Decal, burst = 1, duration = 1f, life = V(Hold), size = V(2.35f), height = 0.8f, spin = V(spin), fudge = -1f,
                    sizeCurve = CS(Hold, 0, 0.6f, 0.2f, 1f, Hold, 1f), col = GS(L(Hold), GA(0, 0, 0.2f, 1, Hold, 1)) });
                Add(g, new P { name = "motes", mat = mote, loop = true, duration = 10f, rate = 2.4f, shape = Shape.Circle, radius = 0.95f, thickness = 0.1f, shapeEuler = new Vector3(90, 0, 0),
                    at = new Vector3(0, 0.1f, 0), speed = V(0f), vel = new Vector3(0, 0.35f, 0), life = new Vector2(2.0f, 2.8f), size = new Vector2(0.06f, 0.1f),
                    sizeCurve = C(0, 0.6f, 0.3f, 1, 1, 0.4f), col = GA(0, 0, 0.25f, 0.9f, 0.7f, 0.7f, 1, 0), max = 9 });
                Save(g, "rank_ring_" + key);
            }
            Color cap = Hex("E6DFC8"), eli = Hex("B48CFF"), cha = Hex("E0442E");
            One("captain", tCap, cap * 0.45f, cap * 0.95f, Color.Lerp(cap, Color.white, 0.3f), 0f);
            One("elite", tEli, Hex("3A1E6E"), eli * 1.1f, Color.Lerp(eli, Color.white, 0.35f) * 1.15f, 6f);
            One("warden", tWar, Hex("5E100C"), Hex("B5502E") * 1.1f, Hex("E88A5C") * 1.15f, -4f);   // red copper: reads off gold even under Cinderwick's warm light
            One("champion", tCha, Hex("5A0A06"), cha * 1.15f, Color.Lerp(cha, Hex("FFC0A0"), 0.4f) * 1.2f, 8f);
        }

        // ================================================================== the Warden's entrance (brief A: one large source)

        /// One solid bone spike that erupts at `delay` (112% at +0.09 s, 100% at +0.16 s), holds, and sinks straight down from
        /// `sinkAt` until gone at `end` (the round-17 Grave Spikes motion). The system is turned by yaw and tilted outward.
        static void Spike(GameObject g, string name, Mesh[] meshes, Vector3 at, float yawDeg, float tilt, float delay, float sinkAt, float end, Vector3 scale, float depth)
        {
            float life = end - delay;
            var ps = Add(g, new P
            {
                name = name, mat = mBone, mesh = meshes[0], mode = Mode.Mesh, burst = 1, delay = delay, life = V(life), size3 = scale, at = at, euler = new Vector3(tilt, yawDeg, 0),
                sizeY = C(0, 0, 0.09f / life, 1.12f, 0.16f / life, 1f, 1, 1), sizeX = C(0, 0.55f, 0.09f / life, 1.06f, 0.16f / life, 1f, 1, 1), sizeZ = C(0, 0.55f, 0.09f / life, 1.06f, 0.16f / life, 1f, 1, 1),
                col = G(0, 1, 1, 1, 1, 0.15f / life, 0, 1, 1, 1, 1, 0, 1, 1, 1),
            });
            var r = ps.GetComponent<ParticleSystemRenderer>(); r.SetMeshes(meshes); r.meshDistribution = ParticleSystemMeshDistribution.UniformRandom;
            float s0 = (sinkAt - delay) / life, vmax = 2f * depth / (end - sinkAt);
            var vol = ps.velocityOverLifetime; vol.enabled = true; vol.space = ParticleSystemSimulationSpace.Local;
            vol.x = new ParticleSystem.MinMaxCurve(0f, C(0, 0, 1, 0)); vol.z = new ParticleSystem.MinMaxCurve(0f, C(0, 0, 1, 0));
            vol.y = new ParticleSystem.MinMaxCurve(-vmax, C(0, 0, s0, 0, 1, 1));
        }

        /// warden_enter_pale: origin on the ground where the Warden comes up; any yaw. 1.0 s of tell: a 6 m crack spreads, the
        /// ground heaves and glows faint green, dust rolls; at 1.0 s it bursts: six bone spikes 2.2 to 2.6 m tall erupt in a ring
        /// 2.1 to 2.5 m out, leaning outward, with clods, bone chips and a dust cloud; the spikes sink from 2.2 s and are gone by
        /// 2.8 s; the crack fades by 3.4 s. The centre stays clear for the Warden.
        static void WardenEnterPale()
        {
            const float T = 1.0f, life = 3.4f;
            var main = new[] { Load<Mesh>(Root + "Meshes/M_BoneSpike_Main_a.asset"), Load<Mesh>(Root + "Meshes/M_BoneSpike_Main_b.asset"), Load<Mesh>(Root + "Meshes/M_BoneSpike_Main_c.asset") };
            var g = NewRoot("warden_enter_pale");
            Add(g, new P
            {
                name = "crack", mat = mGraveCrack, mode = Mode.Decal, burst = 1, duration = 1f, life = V(life), size = V(6.2f), height = 1.2f,
                sizeCurve = CS(life, 0, 0.55f, 0.7f, 0.92f, T, 1f, T + 0.08f, 1.08f, life, 1.1f),
                col = GS(L(life), G(0, 0.25f, 1, 1, 0f, 0.08f, 0.4f, 1, 1, 0.95f, 0.75f, 0.85f, 1, 1, 1, T, 1, 1, 1, 1, 2.6f, 1, 1, 1, 1, life, 0.75f, 1, 1, 0)),
            });
            Add(g, new P
            {
                name = "glint", mat = mGlint, mode = Mode.Decal, burst = 1, duration = 1f, life = V(2.2f), size = V(6.2f), height = 1.2f,
                sizeCurve = CS(2.2f, 0, 0.55f, 0.7f, 0.92f, T, 1f, T + 0.08f, 1.08f, 2.2f, 1.09f),
                col = GS(L(2.2f), G(0, 0.3f, 0.3f, 1, 0f, 0.4f, 0.65f, 0.6f, 1, 0.85f, 0.9f, 0.95f, 0.9f, 1, 1, T, 1, 1, 1, 1, T + 0.3f, 0.8f, 0.5f, 1, 0.8f, 2.2f, 0.45f, 0.1f, 1, 0)),
            });
            float hl = T + 0.25f;
            Add(g, new P
            {
                name = "heave", mat = mEarth, mesh = mHeave, mode = Mode.Mesh, burst = 1, duration = 1f, life = V(hl), size3 = new Vector3(2.6f, 2.2f, 2.6f), rot3 = true, rotB = new Vector3(0, 360, 0),
                sizeX = CS(hl, 0, 0.6f, 0.7f, 1f, T, 1.06f, T + 0.12f, 1.25f, hl, 1.3f), sizeZ = CS(hl, 0, 0.6f, 0.7f, 1f, T, 1.06f, T + 0.12f, 1.25f, hl, 1.3f),
                sizeY = CS(hl, 0, 0f, 0.4f, 0.6f, 0.8f, 1.0f, 0.95f, 1.2f, T + 0.1f, 0.3f, hl, 0f), col = GA(0, 1, 1, 1),
            });
            for (int i = 0; i < 6; i++)
            {
                float yaw = i * 60f + 15f + (i % 2) * 8f, rad = 2.1f + (i % 3) * 0.2f, sz = 1.15f + (i % 3) * 0.12f;
                Vector3 at = Quaternion.Euler(0, yaw, 0) * Vector3.forward * rad;
                Spike(g, "spike" + i, main, at, yaw, 0f, T + 0.03f * (i % 3), 2.2f + 0.04f * i, 2.6f + 0.04f * i, new Vector3(sz, sz * 1.05f, sz), 1.8f * sz * 1.25f);
            }
            var dust = Add(g, new P
            {
                name = "dust", mat = mGraveDust, duration = T + 0.1f, shape = Shape.Circle, radius = 1.2f, thickness = 1f, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.2f, 0),
                speed = new Vector2(1.6f, 3.4f), drag = 2.5f, vel = new Vector3(0, 0.7f, 0), life = new Vector2(1.0f, 1.5f), size = new Vector2(1.4f, 2.3f),
                rot = new Vector2(0, 360), spin = new Vector2(-25, 25), sheet = new Vector2Int(2, 2), sizeCurve = C(0, 0.5f, 0.3f, 1, 1, 1.5f),
                col = G(0, 1, 1, 1, 0, 0.12f, 1, 1, 1, 0.75f, 0.55f, 0.85f, 1, 1, 0.45f, 1, 0.5f, 1, 1, 0),
            });
            Bursts(dust, (0.25f, 1), (0.5f, 1), (0.75f, 1), (T, 8));
            Add(g, new P
            {
                name = "clods", mat = mEarth, mesh = mClod, mode = Mode.Mesh, burst = 14, delay = T, shape = Shape.Cone, angle = 40f, radius = 1.0f, shapeEuler = new Vector3(-90, 0, 0),
                speed = new Vector2(3.4f, 5.6f), gravity = 1f, life = new Vector2(0.6f, 0.9f), size = new Vector2(0.12f, 0.24f), size3 = new Vector3(1f, 0.8f, 1.1f),
                rot3 = true, rotB = new Vector3(360, 360, 360), spin3 = new Vector3(260, 340, 0), sizeCurve = C(0, 1, 0.8f, 1, 1, 0.3f), col = GA(0, 1, 1, 1),
            });
            Add(g, new P
            {
                name = "bones", mat = mBone, mesh = mChip, mode = Mode.Mesh, burst = 6, delay = T, shape = Shape.Cone, angle = 35f, radius = 0.8f, shapeEuler = new Vector3(-90, 0, 0),
                speed = new Vector2(3.4f, 5.0f), gravity = 1.2f, life = new Vector2(0.6f, 0.85f), size = new Vector2(0.12f, 0.2f), size3 = new Vector3(0.7f, 0.7f, 1.7f),
                rot3 = true, rotB = new Vector3(360, 360, 360), spin3 = new Vector3(420, 300, 0), sizeCurve = C(0, 1, 0.8f, 1, 1, 0.3f), col = G(0, 0, 1, 1, 1, 1, 0, 1, 1, 1),
            });
            Add(g, new P
            {
                name = "motes", mat = mMote, duration = T, rate = 6f, shape = Shape.Circle, radius = 1.3f, thickness = 1f, shapeEuler = new Vector3(90, 0, 0), at = new Vector3(0, 0.1f, 0),
                speed = V(0f), vel = new Vector3(0, 0.9f, 0), life = new Vector2(0.7f, 1.0f), size = new Vector2(0.09f, 0.14f), sizeCurve = C(0, 0.6f, 0.3f, 1, 1, 0.4f),
                col = G(0, 1, 1, 1, 0, 0.2f, 1, 1, 1, 1, 0.7f, 1, 0.8f, 1, 0.8f, 1, 1, 0.5f, 1, 0), max = 10,
            });
            Save(g, "warden_enter_pale");
        }

        /// warden_enter_cinder: origin on the ground, +Z = the way the Warden steps out (the tear runs along X, 4.8 m). The great
        /// rift tears open from the middle (0 to 0.6 s), glows, embers stream up; at 1.2 s a flare of five flame tongues (3 m)
        /// and a 5 m ground flash; ash rises; the glow cools by 2.4 s and the scorch fades by 3.4 s.
        static void WardenEnterCinder()
        {
            const float T = 1.2f, life = 3.4f;
            var g = NewRoot("warden_enter_cinder");
            Add(g, new P
            {
                name = "char", mat = mRiftChar, mode = Mode.Decal, burst = 1, duration = 1f, life = V(life), size = V(6.4f), height = 1.2f,
                sizeCurve = CS(life, 0, 0.7f, 0.6f, 1f, life, 1.04f),
                col = GS(L(life), G(0, 0.35f, 1, 1, 0f, 0.15f, 0.6f, 1, 1, 0.92f, 0.6f, 1, 1, 1, 0.92f, 2.4f, 1, 1, 1, 0.92f, life, 0.8f, 1, 1, 0)),
            });
            Add(g, new P
            {
                name = "glow", mat = mRiftGlow, mode = Mode.Decal, burst = 1, duration = 1f, life = V(life), size = V(6.4f), height = 1.2f, fudge = -1f,
                sizeCurve = CS(life, 0, 0.7f, 0.6f, 1f, T, 1f, T + 0.1f, 1.04f, life, 1.04f),
                col = GS(L(life), G(0, 0.15f, 0.4f, 1, 0f, 0.12f, 0.45f, 0.45f, 1, 1, 0.6f, 1, 0.55f, 1, 1, 1.0f, 1, 0.75f, 1, 1, T, 1, 1, 1, 1,
                    T + 0.3f, 1, 0.6f, 1, 1, 2.4f, 0.9f, 0.22f, 1, 0.9f, life, 0.7f, 0.06f, 1, 0)),
            });
            var emb = Add(g, new P
            {
                name = "embers", mat = mEmber, rate = 14f, duration = T + 0.05f, shape = Shape.Edge, radius = 2.0f, at = new Vector3(0, 0.05f, 0),
                speed = new Vector2(0.3f, 0.9f), vel = new Vector3(0, 2.0f, 0), drag = 0.5f, life = new Vector2(0.8f, 1.3f), size = new Vector2(0.07f, 0.12f),
                col = G(0, 1, 1, 1, 0, 0.1f, 1, 1, 1, 1, 0.6f, 1, 0.75f, 1, 0.9f, 1, 1, 0.25f, 1, 0),
            });
            { var e = emb.emission; e.SetBursts(new[] { new ParticleSystem.Burst(T, (short)12) }); var m = emb.main; m.maxParticles = 36; }
            Add(g, new P
            {
                name = "flare", mat = mFlame, mode = Mode.Upright, burst = 5, spread = true, delay = T - 0.04f, shape = Shape.Edge, radius = 1.6f, at = new Vector3(0, 1.4f, 0),
                speed = V(0f), vel = new Vector3(0, 1.2f, 0), life = new Vector2(0.5f, 0.65f), size = new Vector2(2.4f, 3.1f), size3 = new Vector3(0.75f, 1.35f, 1f), rot = new Vector2(-6, 6),
                sheet = new Vector2Int(2, 2), sizeCurve = C(0, 0.4f, 0.25f, 1f, 1, 1.15f), col = G(0, 1, 1, 1, 0, 0.12f, 1, 1, 1, 0.95f, 0.5f, 0.8f, 0.75f, 1, 0.8f, 1, 0.3f, 0.35f, 1, 0),
            });
            Add(g, new P
            {
                name = "flash", mat = mRiftFlash, mode = Mode.Decal, burst = 1, delay = T - 0.03f, life = V(0.55f), size = V(5.2f), height = 1.2f,
                sizeCurve = C(0, 0.7f, 0.3f, 1f, 1, 1.05f), col = G(0, 1, 1, 1, 1, 0.3f, 1, 0.7f, 1, 0.8f, 1, 1, 0f, 1, 0),
            });
            Add(g, new P
            {
                name = "ash", mat = mAsh, burst = 5, delay = T + 0.05f, shape = Shape.Edge, radius = 1.6f, at = new Vector3(0, 0.6f, 0),
                speed = new Vector2(0.1f, 0.4f), vel = new Vector3(0, 1.0f, 0), life = new Vector2(1.4f, 1.9f), size = new Vector2(1.4f, 2.0f), rot = new Vector2(0, 360), spin = new Vector2(-20, 20),
                sheet = new Vector2Int(2, 2), sizeCurve = C(0, 0.6f, 1, 1.7f), col = GA(0, 0, 0.15f, 0.55f, 1, 0),
            });
            Save(g, "warden_enter_cinder");
        }

        // ================================================================== emissive trims (brief D: eyes and weapon edge only)

        /// trim_weapon_<rank>: a holder prefab whose only job is to carry the rank's weapon-edge overlay material
        /// (Gravemarch/FX/Trim) in the FX library, so Core gets it with GMFxDrive.TrimMaterial / AddWeaponTrim and GMFxWarmup
        /// warms the shader. Never play it through FxPool (it would show a small quad).
        /// trim_eyes_pale / trim_eyes_cinder: two small eye glints and a faint halo, placed by GMFxDrive.Eyes every frame.
        static void Trims()
        {
            var quad = Load<Mesh>(Root + "Meshes/M_Quad.asset");
            void Weapon(string rank, Color c, float intensity, float power)
            {
                var m = new Material(Shader.Find("Gravemarch/FX/Trim")) { name = "Trim_Weapon_" + rank };
                m.SetColor("_Color", c.linear); m.SetFloat("_Intensity", intensity); m.SetFloat("_Power", power); m.SetFloat("_Pulse", 0.35f); m.SetFloat("_PulseSpeed", 0.6f);
                m = GMFxKit.Save(m, Root + "Materials/Trim_Weapon_" + rank + ".mat");
                var g = NewRoot("trim_weapon_" + rank);
                var h = new GameObject("trim"); h.transform.SetParent(g.transform, false); h.transform.localScale = Vector3.one * 0.05f;
                h.AddComponent<MeshFilter>().sharedMesh = quad;
                var r = h.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                Save(g, "trim_weapon_" + rank);
            }
            Weapon("captain", Hex("E6DFC8"), 2.4f, 2.2f);
            Weapon("elite", Hex("B48CFF"), 3.0f, 2.0f);
            Weapon("warden", Hex("D0603A"), 3.0f, 2.0f);
            Weapon("champion", Hex("E0442E"), 3.2f, 2.0f);

            void Eyes(string key, Color edge, Color mid, Color core)
            {
                // depth offset -40: the glints still show through a closed helm's slit or a hood's shadow, a few cm in front of the face
                var m = Sprite("Trim_Eyes_" + key, tRadial, edge, mid, core, 0f, 0.3f, 0.25f, 0.1f, 0.5f, 0.1f, 0, 1, false, -40f, 1f);
                var halo = Sprite("Trim_EyesHalo_" + key, tRadial, edge * 0.5f, mid * 0.6f, mid * 0.8f, 0f, 0.05f, 0.5f, 0.2f, 0.7f, 0.2f, 0, 1, false, 0, 0.35f);
                const float Hold = 3600f;
                var g = NewRoot("trim_eyes_" + key);
                foreach (float x in new[] { -0.032f, 0.032f })
                    Add(g, new P { name = x < 0 ? "eye_r" : "eye_l", mat = m, burst = 1, duration = 1f, life = V(Hold), size = V(0.05f), at = new Vector3(x, 0, 0), col = GS(L(Hold), GA(0, 0, 0.2f, 1, Hold, 1)), fudge = -2f });
                Add(g, new P { name = "halo", mat = halo, burst = 1, duration = 1f, life = V(Hold), size = V(0.15f), at = new Vector3(0, 0, -0.02f), col = GS(L(Hold), GA(0, 0, 0.3f, 1, Hold, 1)), fudge = -1f });
                Save(g, "trim_eyes_" + key);
            }
            Eyes("pale", Hex("3E6A2A"), Hex("C8E6B0") * 1.5f, Hex("F4FFE8") * 1.8f);
            Eyes("cinder", Hex("8A1E06"), Hex("FF8A30") * 1.7f, Hex("FFE0A8") * 1.9f);
        }
    }
}
