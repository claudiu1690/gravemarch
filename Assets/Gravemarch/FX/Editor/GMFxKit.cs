using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gravemarch.FXEditor
{
    /// Building blocks for the spell-effect directions: procedural textures and meshes, materials on the FX shaders,
    /// and a small description class (P) that becomes one ParticleSystem. Everything is saved under Assets/Gravemarch/FX.
    /// Effects are ParticleSystems only (no scripts), because Core's FxPool strips every MonoBehaviour from pooled effects.
    public static class GMFxKit
    {
        public const string Root = "Assets/Gravemarch/FX/";
        public const string AI = "Assets/Plugins/AllIn1Assets/AllIn1VfxToolkit/Demo & Assets/Textures/";
        public const string HUD = "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/";

        // ------------------------------------------------------------------ assets

        public static void Folder(string sub)
        {
            Directory.CreateDirectory(Path.GetFullPath(Root + sub));
            AssetDatabase.Refresh();
        }

        public static T Save<T>(T obj, string path) where T : Object
        {
            var old = AssetDatabase.LoadAssetAtPath<T>(path);
            if (old) { EditorUtility.CopySerialized(obj, old); EditorUtility.SetDirty(old); Object.DestroyImmediate(obj); return old; }
            AssetDatabase.CreateAsset(obj, path);
            return obj;
        }

        public static Texture2D Tex(string path)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!t) Debug.LogError("[GMFx] MISSING texture " + path);
            return t;
        }

        // ------------------------------------------------------------------ textures

        public delegate float Px(float u, float v);

        public static Texture2D MakeTex(string name, int w, int h, Px f, bool repeat = false)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true, true);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    byte b = (byte)(Mathf.Clamp01(f((x + 0.5f) / w, (y + 0.5f) / h)) * 255f);
                    px[y * w + x] = new Color32(b, b, b, 255);
                }
            t.SetPixels32(px); t.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear;
            t.Apply(true); t.name = name;
            return Save(t, Root + "Textures/" + name + ".asset");
        }

        static float Hash(int x, int y, int seed) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffffff) / 16777215f; } }

        /// Tiling value noise (period cells) with octaves.
        public static float Fbm(float u, float v, int cells, int octaves, int seed)
        {
            float sum = 0, amp = 0.5f, norm = 0;
            for (int o = 0; o < octaves; o++)
            {
                float x = u * cells, y = v * cells; int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y); float fx = x - xi, fy = y - yi;
                fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
                int x0 = ((xi % cells) + cells) % cells, x1 = (x0 + 1) % cells, y0 = ((yi % cells) + cells) % cells, y1 = (y0 + 1) % cells;
                float a = Mathf.Lerp(Mathf.Lerp(Hash(x0, y0, seed + o), Hash(x1, y0, seed + o), fx), Mathf.Lerp(Hash(x0, y1, seed + o), Hash(x1, y1, seed + o), fx), fy);
                sum += a * amp; norm += amp; amp *= 0.5f; cells *= 2;
            }
            return sum / norm;
        }

        /// Reads any imported texture into CPU pixels (through a blit, so it need not be readable).
        public static Color[] Read(Texture2D src, int w, int h)
        {
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = t.GetPixels(); Object.DestroyImmediate(t);
            return px;
        }

        /// The red glyph painted on a Synty rune-stone icon, as a centred square mask (size x size).
        public static float[] RuneMask(string iconPath, int size)
        {
            const int S = 512;
            var px = Read(Tex(iconPath), S, S);
            var m = new float[S * S]; int x0 = S, x1 = 0, y0 = S, y1 = 0;
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i]; float v = Mathf.Clamp01((c.r - Mathf.Max(c.g, c.b)) * 2.6f) * c.a; m[i] = v;
                if (v > 0.3f) { int x = i % S, y = i / S; x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
            }
            var o = new float[size * size];
            if (x1 <= x0) return o;
            float bw = x1 - x0, bh = y1 - y0, side = Mathf.Max(bw, bh) * 1.25f, cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float sx = cx + ((x + 0.5f) / size - 0.5f) * side, sy = cy + ((y + 0.5f) / size - 0.5f) * side;
                    int ix = Mathf.RoundToInt(sx), iy = Mathf.RoundToInt(sy);
                    o[y * size + x] = ix < 0 || iy < 0 || ix >= S || iy >= S ? 0 : m[iy * S + ix];
                }
            return o;
        }

        // ------------------------------------------------------------------ meshes

        public class MB
        {
            public readonly List<Vector3> v = new(); public readonly List<int> t = new(); public readonly List<Vector2> uv = new();
            public int Add(Vector3 p, Vector2 u = default) { v.Add(p); uv.Add(u); return v.Count - 1; }
            public void Tri(Vector3 a, Vector3 b, Vector3 c) { int i = v.Count; Add(a); Add(b); Add(c); t.Add(i); t.Add(i + 1); t.Add(i + 2); }
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(a, b, c); Tri(a, c, d); }
            public void QuadUV(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i = v.Count; Add(a, ua); Add(b, ub); Add(c, uc); Add(d, ud);
                t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            public void Append(MB o, Matrix4x4 m)
            {
                int b = v.Count;
                for (int i = 0; i < o.v.Count; i++) { v.Add(m.MultiplyPoint3x4(o.v[i])); uv.Add(o.uv[i]); }
                foreach (int i in o.t) t.Add(b + i);
            }
            public Mesh Build(string name)
            {
                var m = new Mesh { name = name };
                m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
                return Save(m, Root + "Meshes/" + name + ".asset");
            }
        }

        /// A faceted solid turned round the Z axis: n sides, a profile of (z, radius) rings; radius 0 is a point.
        public static MB Lathe(int n, (float z, float r)[] prof, float jitter, int seed)
        {
            var rnd = new System.Random(seed);
            float J() => ((float)rnd.NextDouble() - 0.5f) * 2f * jitter;
            var rings = new Vector3[prof.Length][];
            for (int k = 0; k < prof.Length; k++)
            {
                rings[k] = new Vector3[n];
                float off = (float)rnd.NextDouble() * jitter * 2f;
                Vector3 tip = new Vector3(J() * 0.5f, J() * 0.5f, prof[k].z);
                for (int i = 0; i < n; i++)
                {
                    float a = (i + off) / n * Mathf.PI * 2f;
                    rings[k][i] = prof[k].r <= 0 ? tip : new Vector3(Mathf.Cos(a) * prof[k].r * (1 + J()), Mathf.Sin(a) * prof[k].r * (1 + J()), prof[k].z + J() * 0.3f);
                }
            }
            var mb = new MB();
            for (int k = 0; k < prof.Length - 1; k++)
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    Vector3 a = rings[k][i], b = rings[k][j], c = rings[k + 1][j], d = rings[k + 1][i];
                    if (prof[k].r <= 0) mb.Tri(a, c, d);
                    else if (prof[k + 1].r <= 0) mb.Tri(a, b, c);
                    else mb.Quad(a, b, c, d);
                }
            return mb;
        }

        /// Z (the lathe axis) turned to point along dir.
        public static Matrix4x4 Aim(Vector3 pos, Vector3 dir, Vector3 scale, float roll = 0f)
            => Matrix4x4.TRS(pos, Quaternion.LookRotation(dir.normalized, Mathf.Abs(dir.normalized.y) > 0.99f ? Vector3.forward : Vector3.up) * Quaternion.Euler(0, 0, roll), scale);

        // ------------------------------------------------------------------ materials

        public static Material Sprite(string name, Texture tex, Color edge, Color mid, Color core, float opaque,
            float cut = 0.05f, float soft = 0.08f, float midAt = 0.12f, float coreAt = 0.5f, float bandSoft = 0.04f,
            float noise = 0f, float noiseScale = 1f, bool wipe = false, float offset = 0f, float alpha = 1f, bool ground = false)
        {
            var m = new Material(Shader.Find(ground ? "Gravemarch/FX/Ground" : "Gravemarch/FX/Sprite")) { name = name };
            m.SetTexture("_MainTex", tex); m.SetTexture("_NoiseTex", noiseTex);
            m.SetColor("_ColorEdge", edge.linear); m.SetColor("_ColorMid", mid.linear); m.SetColor("_ColorCore", core.linear);   // palettes are written as sRGB; [HDR] properties take linear
            m.SetFloat("_Opaque", opaque); m.SetFloat("_Cut", cut); m.SetFloat("_Soft", soft); m.SetFloat("_MidAt", midAt); m.SetFloat("_CoreAt", coreAt);
            m.SetFloat("_BandSoft", bandSoft); m.SetFloat("_NoiseAmt", noise); m.SetFloat("_NoiseScale", noiseScale); m.SetFloat("_Wipe", wipe ? 1 : 0);
            m.SetFloat("_Offset", offset); m.SetFloat("_Alpha", alpha);
            if (ground && (name.StartsWith("Shrine_") || name.StartsWith("Ground_"))) m.SetFloat("_BodyClip", 1f);   // round 33 (Core A, owner note 5): shrine / ground rings paint the ground, not the bodies in them
            ConfigureImpact(m);
            return Save(m, Root + "Materials/" + name + ".mat");
        }
        static readonly string[] impactMarks = { "Mace_Crater", "Mace_Ring", "Mace_Flash", "Spawn_Grave_Crack" };
        static void ConfigureImpact(Material m)
        {
            if (System.Array.IndexOf(impactMarks, m.name) >= 0)
                m.SetFloat("_ReceiverTest", (float)CompareFunction.LessEqual);
            if (m.name == "Spawn_Grave_Dust")
            {
                m.SetFloat("_Soft", .50f);
                m.SetFloat("_NoiseAmt", .08f);
                m.SetFloat("_BandSoft", .35f);
                m.SetFloat("_Alpha", .70f);
            }
        }

        public static void RefreshImpactMaterials()
        {
            foreach (string name in new List<string>(impactMarks) { "Spawn_Grave_Dust" })
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/" + name + ".mat");
                if (!mat || !mat.HasProperty(name == "Spawn_Grave_Dust" ? "_Soft" : "_ReceiverTest"))
                    throw new System.InvalidOperationException("Missing impact material or shader property on " + name);
                ConfigureImpact(mat);
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssetIfDirty(mat);
            }
        }

        public static Texture2D noiseTex;

        public static Material Facet(string name, Color light, Color mid, Color dark, Color rim, float rimPower = 3f)
        {
            var m = new Material(Shader.Find("Gravemarch/FX/Facet")) { name = name };
            m.SetColor("_ColorLight", light.linear); m.SetColor("_ColorMid", mid.linear); m.SetColor("_ColorDark", dark.linear); m.SetColor("_RimColor", rim.linear);
            m.SetFloat("_RimPower", rimPower); m.SetColor("_BurnColor", light.linear);
            return Save(m, Root + "Materials/" + name + ".mat");
        }

        // ------------------------------------------------------------------ curves and data gradients

        /// Piecewise-linear curve from (time, value) pairs.
        public static AnimationCurve C(params float[] tv)
        {
            int n = tv.Length / 2; var keys = new Keyframe[n];
            for (int i = 0; i < n; i++)
            {
                float t = tv[i * 2], v = tv[i * 2 + 1];
                float inT = i > 0 ? (v - tv[i * 2 - 1]) / Mathf.Max(1e-5f, t - tv[i * 2 - 2]) : 0;
                float outT = i < n - 1 ? (tv[i * 2 + 3] - v) / Mathf.Max(1e-5f, tv[i * 2 + 2] - t) : 0;
                keys[i] = new Keyframe(t, v, inT, outT);
            }
            return new AnimationCurve(keys);
        }

        /// Same, with times in seconds for a particle that lives `life` seconds.
        public static AnimationCurve CS(float life, params float[] tv)
        {
            var c = (float[])tv.Clone();
            for (int i = 0; i < c.Length; i += 2) c[i] = Mathf.Clamp01(c[i] / life);
            return C(c);
        }

        /// Data gradient: rows of (time, erosion, brightness, wipe, opacity). See the Sprite shader.
        public static Gradient G(params float[] k)
        {
            int n = k.Length / 5; var ck = new GradientColorKey[n]; var ak = new GradientAlphaKey[n];
            for (int i = 0; i < n; i++)
            {
                float t = Mathf.Clamp01(k[i * 5] / tScale);
                ck[i] = new GradientColorKey(new Color(Mathf.LinearToGammaSpace(k[i * 5 + 1]), Mathf.LinearToGammaSpace(k[i * 5 + 2]), Mathf.LinearToGammaSpace(k[i * 5 + 3]), 1), t);
                ak[i] = new GradientAlphaKey(k[i * 5 + 4], t);
            }
            var g = new Gradient(); g.SetKeys(ck, ak); return g;
        }
        /// (time, opacity) pairs; nothing eroded.
        public static Gradient GA(params float[] k) { var f = new List<float>(); for (int i = 0; i < k.Length; i += 2) f.AddRange(new[] { k[i], 1f, 1f, 1f, k[i + 1] }); return G(f.ToArray()); }
        /// (time, erosion) pairs at full opacity: the shape is eaten away instead of fading.
        public static Gradient GE(params float[] k) { var f = new List<float>(); for (int i = 0; i < k.Length; i += 2) f.AddRange(new[] { k[i], k[i + 1], 1f, 1f, 1f }); return G(f.ToArray()); }
        /// Gradients with times in seconds: write GS(L(life), GA(...)). L sets the time scale before the inner call runs.
        static float tScale = 1f;
        public static float L(float life) { tScale = life; return life; }
        public static Gradient GS(float life, Gradient g) { tScale = 1f; return g; }

        // ------------------------------------------------------------------ particle systems

        /// Decal: a ground sigil projected onto the terrain (shader Gravemarch/FX/Ground). size = diameter, rot/spin = yaw, height = box depth.
        public enum Mode { Billboard, Flat, Upright, Mesh, Stretch, Decal }
        public enum Shape { Point, Sphere, Circle, Cone, Hemisphere, Edge }   // Edge: a line along local X, radius = half length, emitting along +Y

        public class P
        {
            public string name = "ps"; public Material mat; public Mesh mesh; public Mode mode = Mode.Billboard;
            public Vector3 at;                                   // local position of this system under the effect root
            public Vector3 euler;                                // local rotation of this system
            public float delay, duration = 1f; public bool loop;
            public int burst; public float rate;
            public Vector2 life = new(1, 1), speed, size = new(1, 1); public Vector3 size3;
            public AnimationCurve sizeCurve, sizeX, sizeY, sizeZ;
            public Gradient col; public float gravity, drag;
            public Shape shape = Shape.Point; public float radius, angle = 25f, thickness = 1f; public Vector3 shapeEuler; public bool spread;
            public bool world;
            public Vector2 rot; public bool rot3; public Vector3 rotA, rotB;   // start rotation, degrees
            public Vector2 spin; public Vector3 spin3;                         // degrees per second
            public Vector3 vel;                                                // constant velocity, local
            public Vector2Int sheet;                                           // texture sheet tiles (random frame)
            public float height = 1.5f; public float stretch = 4f; public Vector3 pivot; public float fudge; public int max = 0; public uint seed = 1;
        }

        static uint seedCounter;

        public static GameObject NewRoot(string name) { seedCounter = 100; return new GameObject(name); }

        public static ParticleSystem Add(GameObject root, P p)
        {
            if (p.mode == Mode.Decal)
            {
                // a box: X and Z follow size and the size curve, Y is the projection depth; rotation is yaw only
                p.mesh = DecalCube();
                p.rot3 = true; p.rotA = new Vector3(0, p.rot.x, 0); p.rotB = new Vector3(0, p.rot.y, 0);
                p.spin3 = new Vector3(0, p.spin.x, 0); p.spin = Vector2.zero;
                var curve = p.sizeCurve; p.sizeCurve = null;
                if (curve != null) { p.sizeX = curve; p.sizeZ = curve; p.sizeY = C(0, 1, 1, 1); }
            }
            var go = new GameObject(p.name);
            go.transform.SetParent(root.transform, false); go.transform.localPosition = p.at; go.transform.localRotation = Quaternion.Euler(p.euler);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.useAutoRandomSeed = false; ps.randomSeed = p.seed + (++seedCounter) * 7919u;
            var m = ps.main;
            m.playOnAwake = true; m.duration = p.duration; m.loop = p.loop; m.startDelay = p.delay;
            m.startLifetime = new ParticleSystem.MinMaxCurve(p.life.x, p.life.y);
            m.startSpeed = new ParticleSystem.MinMaxCurve(p.speed.x, p.speed.y);
            if (p.mode == Mode.Decal)
            {
                m.startSize3D = true;
                m.startSizeX = new ParticleSystem.MinMaxCurve(p.size.x, p.size.y);
                m.startSizeY = new ParticleSystem.MinMaxCurve(p.height, p.height);
                m.startSizeZ = new ParticleSystem.MinMaxCurve(p.size.x, p.size.y);
            }
            else if (p.size3 != Vector3.zero)
            {
                m.startSize3D = true;
                m.startSizeX = new ParticleSystem.MinMaxCurve(p.size3.x * p.size.x, p.size3.x * p.size.y);
                m.startSizeY = new ParticleSystem.MinMaxCurve(p.size3.y * p.size.x, p.size3.y * p.size.y);
                m.startSizeZ = new ParticleSystem.MinMaxCurve(p.size3.z * p.size.x, p.size3.z * p.size.y);
            }
            else m.startSize = new ParticleSystem.MinMaxCurve(p.size.x, p.size.y);
            if (p.rot3)
            {
                m.startRotation3D = true;
                m.startRotationX = new ParticleSystem.MinMaxCurve(p.rotA.x * Mathf.Deg2Rad, p.rotB.x * Mathf.Deg2Rad);
                m.startRotationY = new ParticleSystem.MinMaxCurve(p.rotA.y * Mathf.Deg2Rad, p.rotB.y * Mathf.Deg2Rad);
                m.startRotationZ = new ParticleSystem.MinMaxCurve(p.rotA.z * Mathf.Deg2Rad, p.rotB.z * Mathf.Deg2Rad);
            }
            else m.startRotation = new ParticleSystem.MinMaxCurve(p.rot.x * Mathf.Deg2Rad, p.rot.y * Mathf.Deg2Rad);
            m.startColor = Color.white;
            m.gravityModifier = p.gravity;
            m.simulationSpace = p.world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            m.scalingMode = ParticleSystemScalingMode.Hierarchy;
            m.maxParticles = p.max > 0 ? p.max : Mathf.Max(4, p.burst + Mathf.CeilToInt(p.rate * p.life.y) + 2);

            var e = ps.emission; e.enabled = true; e.rateOverTime = p.rate;
            if (p.burst > 0) e.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)p.burst) }); else e.SetBursts(new ParticleSystem.Burst[0]);

            var sh = ps.shape;
            sh.enabled = p.shape != Shape.Point;
            if (sh.enabled)
            {
                sh.shapeType = p.shape == Shape.Sphere ? ParticleSystemShapeType.Sphere : p.shape == Shape.Circle ? ParticleSystemShapeType.Circle
                    : p.shape == Shape.Cone ? ParticleSystemShapeType.Cone : p.shape == Shape.Edge ? ParticleSystemShapeType.SingleSidedEdge : ParticleSystemShapeType.Hemisphere;
                sh.radius = Mathf.Max(0.0001f, p.radius); sh.angle = p.angle; sh.radiusThickness = p.thickness; sh.rotation = p.shapeEuler;
                if (p.spread) sh.arcMode = ParticleSystemShapeMultiModeValue.BurstSpread;
            }

            if (p.sizeCurve != null || p.sizeX != null || p.sizeY != null || p.sizeZ != null)
            {
                var sol = ps.sizeOverLifetime; sol.enabled = true;
                if (p.sizeCurve != null && p.sizeX == null && p.sizeY == null && p.sizeZ == null) sol.size = new ParticleSystem.MinMaxCurve(1f, p.sizeCurve);
                else
                {
                    var one = p.sizeCurve ?? C(0, 1, 1, 1);
                    sol.separateAxes = true;
                    sol.x = new ParticleSystem.MinMaxCurve(1f, p.sizeX ?? one); sol.y = new ParticleSystem.MinMaxCurve(1f, p.sizeY ?? one); sol.z = new ParticleSystem.MinMaxCurve(1f, p.sizeZ ?? one);
                }
            }
            if (p.col != null) { var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(p.col); }
            if (p.spin != Vector2.zero || p.spin3 != Vector3.zero)
            {
                var rol = ps.rotationOverLifetime; rol.enabled = true;
                if (p.spin3 != Vector3.zero)
                {
                    rol.separateAxes = true;
                    rol.x = p.spin3.x * Mathf.Deg2Rad; rol.y = p.spin3.y * Mathf.Deg2Rad; rol.z = p.spin3.z * Mathf.Deg2Rad;
                }
                else rol.z = new ParticleSystem.MinMaxCurve(p.spin.x * Mathf.Deg2Rad, p.spin.y * Mathf.Deg2Rad);
            }
            if (p.vel != Vector3.zero)
            {
                var vol = ps.velocityOverLifetime; vol.enabled = true; vol.space = ParticleSystemSimulationSpace.Local;
                vol.x = p.vel.x; vol.y = p.vel.y; vol.z = p.vel.z;
            }
            if (p.drag > 0) { var lim = ps.limitVelocityOverLifetime; lim.enabled = true; lim.limit = 1000f; lim.dampen = 0f; lim.drag = p.drag; }
            if (p.sheet.x > 0)
            {
                var tsa = ps.textureSheetAnimation; tsa.enabled = true; tsa.numTilesX = p.sheet.x; tsa.numTilesY = p.sheet.y;
                tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
                tsa.startFrame = new ParticleSystem.MinMaxCurve(0f, p.sheet.x * p.sheet.y - 0.001f);
            }

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = p.mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.enableGPUInstancing = false;
            r.maxParticleSize = 5f; r.minParticleSize = 0f; r.sortingFudge = p.fudge; r.pivot = p.pivot;
            switch (p.mode)
            {
                case Mode.Billboard: r.renderMode = ParticleSystemRenderMode.Billboard; break;
                case Mode.Flat: r.renderMode = ParticleSystemRenderMode.HorizontalBillboard; break;
                case Mode.Upright: r.renderMode = ParticleSystemRenderMode.VerticalBillboard; break;
                case Mode.Stretch: r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = p.stretch; r.velocityScale = 0f; r.cameraVelocityScale = 0f; break;
                case Mode.Mesh: r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = p.mesh; r.alignment = ParticleSystemRenderSpace.Local; break;
                case Mode.Decal:
                    r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = p.mesh; r.alignment = ParticleSystemRenderSpace.Local;
                    r.SetActiveVertexStreams(new List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.Center });
                    break;
            }
            return ps;
        }

        static Mesh decalCube;
        /// Unit cube whose UV is its local XZ: the Ground shader rebuilds the box from it.
        public static Mesh DecalCube()
        {
            if (decalCube) return decalCube;
            var b = new MB();
            Vector3 P(int i) => new Vector3((i & 1) != 0 ? 0.5f : -0.5f, (i & 2) != 0 ? 0.5f : -0.5f, (i & 4) != 0 ? 0.5f : -0.5f);
            int[][] faces = { new[] { 0, 2, 3, 1 }, new[] { 4, 5, 7, 6 }, new[] { 0, 1, 5, 4 }, new[] { 2, 6, 7, 3 }, new[] { 0, 4, 6, 2 }, new[] { 1, 3, 7, 5 } };
            foreach (var f in faces)
            {
                Vector3 a = P(f[0]), c = P(f[1]), d = P(f[2]), e = P(f[3]);
                b.QuadUV(a, c, d, e, new Vector2(a.x, a.z), new Vector2(c.x, c.z), new Vector2(d.x, d.z), new Vector2(e.x, e.z));
            }
            return decalCube = b.Build("M_DecalCube");
        }

        public static GameObject SavePrefab(GameObject root, string dir, string key)
        {
            string path = Root + dir + "/FX_" + dir + "_" + key + ".prefab";
            var pf = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return pf;
        }
    }
}
