using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// Gravemarch World (2026-11-17): shared helpers for the scene builders (placing Synty prefabs, colliders, materials,
/// lights, post-processing, renders, reports). The palette of the whole world lives here: see World/README.md.
public static class WorldKit
{
    public const string DFA = "Assets/Synty/PolygonDarkFantasy/Prefabs/";
    public const string DFO = "Assets/Synty/PolygonDarkFortress/Prefabs/";
    public const string SWE = "Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Prefabs/";
    public const string SWP = "Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/Prefabs/Props/";
    public const string SWF = "Assets/Synty/PolygonNatureBiomes/PNB_Swamp_Marshland/FX/FX_Prefabs/";
    public const string PNB = "Assets/Synty/PNB_Core/Prefabs/";
    public const string GenDir = "Assets/Gravemarch/World/Generated/";
    public const string SceneDir = "Assets/Gravemarch/World/Scenes/";

    // ---- palette (sRGB). Ours is warm, theirs is wight-green, hexcraft is violet, the night is teal and indigo.
    public static readonly Color Torch = Hex("FF8A2B"), TorchDeep = Hex("FF5A1F"), Wight = Hex("3DFF8A"), WightDeep = Hex("12C46B"),
        Hexfire = Hex("B45CFF"), Blood = Hex("D11F3A"), Moon = Hex("9FD8FF"), Frost = Hex("7FD4FF"), Gold = Hex("FFC24A");

    public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

    public static System.Random rng = new System.Random(1);
    public static readonly HashSet<string> missing = new HashSet<string>();
    public static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    public static T Pick<T>(params T[] xs) => xs[rng.Next(xs.Length)];
    public static float YawTo(float x, float z, float tx, float tz) => Mathf.Atan2(tx - x, tz - z) * Mathf.Rad2Deg;
    public static float SS(float e0, float e1, float x) { float t = Mathf.Clamp01((x - e0) / (e1 - e0)); return t * t * (3 - 2 * t); }

    public static Transform Group(Transform root, string n) { var t = new GameObject(n).transform; t.SetParent(root, false); return t; }

    public static Bounds BoundsOf(GameObject go)
    {
        var b = new Bounds(go.transform.position, Vector3.zero); bool any = false;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    /// Instantiates a Synty prefab as an unlinked copy, strips physics and scripts' animators, and places it so that the
    /// centre of its bounds is at pos.x / pos.z and the bottom of its bounds is at pos.y (pivot = true keeps its own pivot).
    public static GameObject Put(string path, Transform parent, Vector3 pos, float yaw = 0, float scale = 1, bool shadow = true, bool pivot = false, float xStretch = 1, float tilt = 0, bool isStatic = true)
    {
        if (!path.EndsWith(".prefab")) path += ".prefab";
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!src) { missing.Add(path); return null; }
        var go = Object.Instantiate(src); go.name = src.name; go.transform.SetParent(parent, false);
        go.transform.rotation = Quaternion.Euler(tilt, yaw, 0); go.transform.localScale = new Vector3(scale * xStretch, scale, scale);
        go.transform.position = pos;
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        foreach (var rb in go.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);
        foreach (var a in go.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) if (mb && !(mb is UniversalAdditionalLightData)) Object.DestroyImmediate(mb);
        foreach (var l in go.GetComponentsInChildren<Light>(true))
        {
            if (!l) continue;
            var d = l.GetComponent<UniversalAdditionalLightData>(); if (d) Object.DestroyImmediate(d);
            if (l.gameObject == go || l.GetComponent<ParticleSystem>()) Object.DestroyImmediate(l); else Object.DestroyImmediate(l.gameObject);
        }
        bool hasPs = go.GetComponentInChildren<ParticleSystem>(true);
        if (!pivot && !hasPs)
        {
            var b = BoundsOf(go);
            go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
        }
        if (!hasPs && isStatic)
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer) continue;
            r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
        return go;
    }

    /// Scales an object uniformly so its bounds height becomes h, keeping its bounds centre and bottom where they are.
    public static void FitHeight(GameObject go, float h)
    {
        if (!go) return;
        var b = BoundsOf(go); if (b.size.y < 0.001f) return;
        var anchor = new Vector3(b.center.x, b.min.y, b.center.z);
        go.transform.localScale *= h / b.size.y;
        b = BoundsOf(go); go.transform.position += anchor - new Vector3(b.center.x, b.min.y, b.center.z);
    }

    /// Aligns one face of an object's bounds to a world plane.
    public static void Face(GameObject go, char axis, bool useMax, float value)
    {
        if (!go) return;
        var b = BoundsOf(go);
        if (axis == 'x') go.transform.position += new Vector3(value - (useMax ? b.max.x : b.min.x), 0, 0);
        else go.transform.position += new Vector3(0, 0, value - (useMax ? b.max.z : b.min.z));
    }

    public static Material Mat(string name, string shader, System.Action<Material> setup)
    {
        Directory.CreateDirectory(GenDir);
        string path = GenDir + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find(shader);
        if (!sh) { Debug.LogError("[World] shader not found: " + shader); sh = Shader.Find("Universal Render Pipeline/Unlit"); }
        if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        m.shader = sh; setup(m); EditorUtility.SetDirty(m);
        return m;
    }

    /// URP Lit colour material; emission > 0 makes it glow (HDR, for bloom).
    public static Material Lit(string name, Color baseColor, float smooth = 0.1f, Color? emission = null, float emissionPower = 0f, Texture2D tex = null)
    {
        return Mat(name, "Universal Render Pipeline/Lit", m =>
        {
            m.SetColor("_BaseColor", baseColor); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
            m.SetTexture("_BaseMap", tex);
            if (emission.HasValue && emissionPower > 0)
            {
                m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                m.SetColor("_EmissionColor", emission.Value.linear * emissionPower);
            }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
        });
    }

    /// Unlit, alpha-blended (or additive) colour material for glows, seals and water tints.
    public static Material Glow(string name, Color color, float power, bool additive, Texture2D tex = null)
    {
        return Mat(name, "Universal Render Pipeline/Unlit", m =>
        {
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", additive ? 2 : 0); m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", additive ? (int)BlendMode.One : (int)BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
            var c = color.linear * power; c.a = color.a; m.SetColor("_BaseColor", c); m.SetTexture("_BaseMap", tex);
        });
    }

    public static Texture2D SaveTexture(string name, Texture2D tex, bool clamp = true, bool alpha = false, int maxSize = 2048)
    {
        Directory.CreateDirectory(GenDir);
        string path = GenDir + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; ti.mipmapEnabled = true; ti.anisoLevel = 8; ti.maxTextureSize = maxSize;
        ti.alphaIsTransparency = alpha; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    public static Mesh SaveMesh(string name, Mesh mesh)
    {
        Directory.CreateDirectory(GenDir);
        string path = GenDir + name + ".asset";
        AssetDatabase.DeleteAsset(path); mesh.name = name; AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    /// A flat disc or ring in the XZ plane, facing up, with radial UVs (u = angle, v = 0 inner .. 1 outer).
    public static Mesh RingMesh(float r0, float r1, int seg = 64)
    {
        var v = new Vector3[seg * 2]; var uv = new Vector2[seg * 2]; var t = new int[seg * 6];
        for (int i = 0; i < seg; i++)
        {
            float a = i * Mathf.PI * 2 / seg; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            v[i * 2] = d * r0; v[i * 2 + 1] = d * r1; uv[i * 2] = new Vector2((float)i / seg, 0); uv[i * 2 + 1] = new Vector2((float)i / seg, 1);
            int a0 = i * 2, a1 = a0 + 1, b0 = ((i + 1) % seg) * 2, b1 = b0 + 1;
            t[i * 6] = a0; t[i * 6 + 1] = a1; t[i * 6 + 2] = b0; t[i * 6 + 3] = b0; t[i * 6 + 4] = a1; t[i * 6 + 5] = b1;
        }
        var m = new Mesh { vertices = v, uv = uv, triangles = t }; m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    /// An open tube (radius 1, height 1, base at y = 0), v = 0 at the foot and 1 at the top.
    public static Mesh TubeMesh(int seg = 28)
    {
        var v = new Vector3[(seg + 1) * 2]; var uv = new Vector2[v.Length]; var t = new int[seg * 6];
        for (int i = 0; i <= seg; i++)
        {
            float a = i * Mathf.PI * 2 / seg; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            v[i * 2] = d; v[i * 2 + 1] = d + Vector3.up; uv[i * 2] = new Vector2((float)i / seg, 0); uv[i * 2 + 1] = new Vector2((float)i / seg, 1);
            if (i == seg) break;
            int a0 = i * 2, a1 = a0 + 1, b0 = a0 + 2, b1 = a0 + 3;
            t[i * 6] = a0; t[i * 6 + 1] = a1; t[i * 6 + 2] = b0; t[i * 6 + 3] = b0; t[i * 6 + 4] = a1; t[i * 6 + 5] = b1;
        }
        var m = new Mesh { vertices = v, uv = uv, triangles = t }; m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    /// The Wightlight: the Pale Court's beacon, a soft column of green light standing over its seat. Gravemarch's own
    /// landmark. Three crossed upright cards with a glow that is brightest in the middle and fades out upward.
    public static GameObject Wightlight(Transform parent, Vector3 foot, float width, float height, Color? tint = null, string key = "")
    {
        Color tc = tint ?? Wight; Color hot = Color.Lerp(tc, Color.white, 0.72f);   // key names the colour variant (e.g. "Hex" for the shrine's violet hexlight)
        const int TW = 64, TH = 256; var tex = new Texture2D(TW, TH, TextureFormat.RGBA32, false);
        for (int y = 0; y < TH; y++)
        {
            float k = y / (TH - 1f); float up = Mathf.Pow(1f - k, 1.8f) * SS(0f, 0.02f, k);
            for (int x = 0; x < TW; x++)
            {
                float u = (x + 0.5f) / TW - 0.5f; float wide = Mathf.Exp(-u * u / (2f * 0.11f * 0.11f)), coreK = Mathf.Exp(-u * u / (2f * 0.028f * 0.028f));
                float a = Mathf.Clamp01((wide * 0.45f + coreK * 0.75f) * up) * SS(0.5f, 0.40f, Mathf.Abs(u));
                float sh = Mathf.Sqrt(a);   // colour carries the shape too, so the card can never show as a rectangle
                var pc = Color.Lerp(tc, hot, coreK); tex.SetPixel(x, y, new Color(pc.r * sh, pc.g * sh, pc.b * sh, sh));
            }
        }
        tex.Apply();
        var saved = SaveTexture("World_BeamGlow" + key, tex, true, true, 256);
        var mat = Glow("World_Wightlight" + key, new Color(1f, 1f, 1f, 1f), 1.5f, true, saved); mat.SetFloat("_Cull", 0f);
        var quad = new Mesh
        {
            vertices = new[] { new Vector3(-0.5f, 0, 0), new Vector3(0.5f, 0, 0), new Vector3(-0.5f, 1, 0), new Vector3(0.5f, 1, 0) },
            uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) }, triangles = new[] { 0, 2, 1, 1, 2, 3 },
        };
        quad.RecalculateNormals(); quad.RecalculateBounds(); quad = SaveMesh("World_BeamCard", quad);
        var go = new GameObject(key == "" ? "Wightlight" : key + "light"); go.transform.SetParent(parent, false); go.transform.position = foot;
        for (int i = 0; i < 3; i++)
        {
            var c = new GameObject("Card_" + i); c.transform.SetParent(go.transform, false); c.transform.localRotation = Quaternion.Euler(0, i * 60f, 0); c.transform.localScale = new Vector3(width, height, 1f);
            c.AddComponent<MeshFilter>().sharedMesh = quad; var mr = c.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
        }
        return go;
    }

    // ------------------------------------------------------------------ ground read from above (round 15)

    static float Hash(float a, float b) { float v = Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.5453f; return v - Mathf.Floor(v); }

    /// A course of slabs laid like brickwork. Returns 0 on a joint rising to 1 inside the slab; tone is the slab's own 0..1.
    public static float Slab(float x, float z, float w, float h, float joint, out float tone)
    {
        float row = Mathf.Floor(z / h); float xo = x + (Mathf.Abs(row) % 2f) * w * 0.5f + Hash(row, 7f) * w * 0.35f; float col = Mathf.Floor(xo / w);
        float fx = xo - col * w, fz = z - row * h; float edge = Mathf.Min(Mathf.Min(fx, w - fx), Mathf.Min(fz, h - fz));
        tone = Hash(col, row);
        return SS(0f, joint, edge);
    }

    /// The tiling detail layer every battlefield's ground shares: flat flecks, pebbles, short blade strokes and hairline
    /// cracks at about 170 pixels a metre, as a neutral-grey overlay (so the painted colours below stay what they are)
    /// with a matching normal map. Low contrast on purpose: a hundred bodies have to read against it.
    public static void GroundDetail(Material m, Vector2 tiles)
    {
        const int N = 1024; string aPath = GenDir + "World_GroundDetail.png", nPath = GenDir + "World_GroundDetail_N.png";
        if (!File.Exists(aPath) || !File.Exists(nPath))
        {
            var a = new float[N * N]; var hgt = new float[N * N]; for (int i = 0; i < a.Length; i++) a[i] = 0.5f;
            var r = new System.Random(1517);
            float F(float lo, float hi) => lo + (float)r.NextDouble() * (hi - lo);
            void Blob(float cx, float cy, float rx, float ry, float rot, float dv, float dh)
            {
                float cs = Mathf.Cos(rot), sn = Mathf.Sin(rot); int rad = Mathf.CeilToInt(Mathf.Max(rx, ry)) + 2;
                for (int y = -rad; y <= rad; y++)
                    for (int x = -rad; x <= rad; x++)
                    {
                        float lx = (x * cs + y * sn) / rx, ly = (-x * sn + y * cs) / ry; float d = Mathf.Sqrt(lx * lx + ly * ly);
                        float k = 1f - SS(0.86f, 1.0f, d); if (k <= 0) continue;
                        int px = (int)Mathf.Repeat(cx + x, N), py = (int)Mathf.Repeat(cy + y, N); int id = py * N + px;
                        a[id] = Mathf.Lerp(a[id], 0.5f + dv, k); hgt[id] = Mathf.Max(hgt[id], dh * k * (1f - d * d * 0.5f));
                    }
            }
            for (int i = 0; i < 520; i++) Blob(F(0, N), F(0, N), F(5, 15), F(4, 11), F(0, 3.14f), F(-0.10f, 0.11f), F(0.2f, 1f));      // pebbles and flakes
            for (int i = 0; i < 1500; i++) Blob(F(0, N), F(0, N), F(7, 20), F(0.9f, 1.7f), F(0, 3.14f), F(-0.13f, 0.14f), 0.25f);        // blade strokes
            for (int i = 0; i < 70; i++)                                                                                                // hairline cracks
            {
                float x = F(0, N), y = F(0, N), dir = F(0, 6.28f);
                for (int s = 0; s < 60; s++) { Blob(x, y, 2.2f, 1.1f, dir, -0.13f, 0f); hgt[(int)Mathf.Repeat(y, N) * N + (int)Mathf.Repeat(x, N)] = -0.6f; dir += F(-0.35f, 0.35f); x += Mathf.Cos(dir) * 2.4f; y += Mathf.Sin(dir) * 2.4f; }
            }
            var ta = new Texture2D(N, N, TextureFormat.RGB24, true); var tn = new Texture2D(N, N, TextureFormat.RGB24, true);
            var pa = new Color[N * N]; var pn = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int id = y * N + x; float v = a[id]; pa[id] = new Color(v, v, v, 1);
                    float hx = hgt[y * N + (x + 1) % N] - hgt[y * N + (x + N - 1) % N], hy = hgt[((y + 1) % N) * N + x] - hgt[((y + N - 1) % N) * N + x];
                    var nrm = new Vector3(-hx * 1.6f, -hy * 1.6f, 1f).normalized; pn[id] = new Color(nrm.x * 0.5f + 0.5f, nrm.y * 0.5f + 0.5f, nrm.z * 0.5f + 0.5f, 1);
                }
            ta.SetPixels(pa); ta.Apply(); tn.SetPixels(pn); tn.Apply();
            SaveTexture("World_GroundDetail", ta, false, false, 1024); SaveTexture("World_GroundDetail_N", tn, false, false, 1024);
            var ti = (TextureImporter)AssetImporter.GetAtPath(nPath); ti.textureType = TextureImporterType.NormalMap; ti.wrapMode = TextureWrapMode.Repeat; ti.SaveAndReimport();
            var ti2 = (TextureImporter)AssetImporter.GetAtPath(aPath); ti2.sRGBTexture = false; ti2.wrapMode = TextureWrapMode.Repeat; ti2.SaveAndReimport();
        }
        m.SetTexture("_DetailAlbedoMap", AssetDatabase.LoadAssetAtPath<Texture2D>(aPath)); m.SetTexture("_DetailNormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(nPath));
        m.SetTextureScale("_DetailAlbedoMap", tiles); m.SetTextureScale("_DetailNormalMap", tiles);
        m.SetFloat("_DetailAlbedoMapScale", 1f); m.SetFloat("_DetailNormalMapScale", 1f);
        m.EnableKeyword("_DETAIL_MULX2"); m.DisableKeyword("_DETAIL_SCALED");
        EditorUtility.SetDirty(m);
    }

    public static Light PointLight(Transform parent, string name, Vector3 pos, Color color, float range, float intensity, bool flicker = true)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = pos;
        var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = color; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
        if (flicker) go.AddComponent<FireFlicker>();
        return l;
    }

    /// Recolours a Synty particle prefab: start colour and colour-over-lifetime are multiplied towards the tint.
    public static void TintParticles(GameObject go, Color tint, float keepAlpha = 1f)
    {
        if (!go) return;
        foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main; var sc = main.startColor;
            Color T(Color c) { float l = Mathf.Max(c.maxColorComponent, 0.0001f); return new Color(tint.r * l, tint.g * l, tint.b * l, c.a * keepAlpha); }
            switch (sc.mode)
            {
                case ParticleSystemGradientMode.Color: main.startColor = T(sc.color); break;
                case ParticleSystemGradientMode.TwoColors: main.startColor = new ParticleSystem.MinMaxGradient(T(sc.colorMin), T(sc.colorMax)); break;
                default: main.startColor = new Color(tint.r, tint.g, tint.b, 1f); break;
            }
            var col = ps.colorOverLifetime;
            if (col.enabled && col.color.mode == ParticleSystemGradientMode.Gradient && col.color.gradient != null)
            {
                var g = col.color.gradient; var keys = g.colorKeys;
                for (int i = 0; i < keys.Length; i++) { float l = Mathf.Max(keys[i].color.maxColorComponent, 0.0001f); keys[i].color = new Color(tint.r * l, tint.g * l, tint.b * l, 1); }
                var ng = new Gradient(); ng.SetKeys(keys, g.alphaKeys); col.color = new ParticleSystem.MinMaxGradient(ng);
            }
        }
    }

    // ------------------------------------------------------------------ post-processing

    public class Grade
    {
        public float exposure = 0.3f, contrast = 18f, saturation = 22f;
        public Color filter = Color.white;
        public Vector4 shadows = new Vector4(1, 1, 1, 0), midtones = new Vector4(1, 1, 1, 0), highlights = new Vector4(1, 1, 1, 0);
        public float bloom = 0.9f, bloomThreshold = 0.95f, bloomScatter = 0.72f; public Color bloomTint = Color.white;
        public float vignette = 0.26f; public Color vignetteColor = Color.black;
        public TonemappingMode tonemap = TonemappingMode.Neutral;
    }

    public static Volume PostVolume(Transform parent, string profileName, Grade g)
    {
        Directory.CreateDirectory(GenDir);
        string pp = GenDir + profileName + ".asset";
        AssetDatabase.DeleteAsset(pp);
        var prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, pp);
        var tm = prof.Add<Tonemapping>(true); tm.mode.Override(g.tonemap);
        var ca = prof.Add<ColorAdjustments>(true); ca.postExposure.Override(g.exposure); ca.contrast.Override(g.contrast); ca.saturation.Override(g.saturation); ca.colorFilter.Override(g.filter);
        var smh = prof.Add<ShadowsMidtonesHighlights>(true); smh.shadows.Override(g.shadows); smh.midtones.Override(g.midtones); smh.highlights.Override(g.highlights);
        var bl = prof.Add<Bloom>(true); bl.threshold.Override(g.bloomThreshold); bl.intensity.Override(g.bloom); bl.scatter.Override(g.bloomScatter); bl.tint.Override(g.bloomTint);
        var vg = prof.Add<Vignette>(true); vg.intensity.Override(g.vignette); vg.smoothness.Override(0.45f); vg.color.Override(g.vignetteColor);
        foreach (var c in prof.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, prof); }
        EditorUtility.SetDirty(prof);
        var vgo = new GameObject("PostFX"); vgo.transform.SetParent(parent, false);
        var vol = vgo.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 10; vol.sharedProfile = prof;
        return vol;
    }

    // ------------------------------------------------------------------ renders and reports

    public static void Shot(Camera cam, string dir, string name, int w = 1920, int h = 1080)
    {
        Directory.CreateDirectory(dir);
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = null; cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), t.EncodeToPNG()); Object.DestroyImmediate(t); rt.Release(); Object.DestroyImmediate(rt);
    }

    public static void WarmUp(Camera cam, string dir)
    {
        ShaderUtil.allowAsyncCompilation = false;
        for (int i = 0; i < 2; i++) Shot(cam, dir, "_warmup", 640, 360);
        File.Delete(Path.Combine(dir, "_warmup.png"));
    }

    public static void SimulateParticles(float t = 6f)
    {
        foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
            if (ps.transform.parent == null || !ps.transform.parent.GetComponentInParent<ParticleSystem>()) ps.Simulate(t, true, true);
    }

    /// Round 15b: the static, opaque shadow casters of a battlefield are merged into a few shadow-only meshes (one per
    /// 40 m cell) and stop casting themselves. Same shadows, a small fraction of the shadow casters. Left alone: anything
    /// alpha-clipped or transparent (leaf and grass cards), anything not static, the lower LODs (they just stop casting)
    /// and every group named in skip.
    public static string MergeShadows(Transform root, string key, params Transform[] skip)
    {
        const float Cell = 40f;
        var lower = new HashSet<Renderer>();
        foreach (var lg in root.GetComponentsInChildren<LODGroup>())
        {
            var lods = lg.GetLODs(); var top = new HashSet<Renderer>(lods.Length > 0 ? lods[0].renderers : new Renderer[0]);
            for (int i = 1; i < lods.Length; i++) foreach (var r in lods[i].renderers) if (r && !top.Contains(r)) lower.Add(r);
        }
        // Core (round 16): every Synty material has alpha clipping on (queue 2450), solid walls included. A piece counts as a
        // cut-out card only if it is transparent, uses the foliage shader, or clips a texture that really has an alpha channel.
        var alphaTex = new Dictionary<Texture, bool>();
        bool HasAlpha(Material m)
        {
            foreach (var prop in new[] { "_BaseMap", "_Albedo_Map", "_MainTex", "_Albedo", "_Texture", "_ColorMap" })
            {
                if (!m.HasProperty(prop)) continue;
                var t = m.GetTexture(prop); if (!t) continue;
                if (!alphaTex.TryGetValue(t, out var a))
                {
                    var ti = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)) as TextureImporter;
                    a = ti == null || ti.DoesSourceTextureHaveAlpha();
                    alphaTex[t] = a;
                }
                if (a) return true;
            }
            return false;
        }
        bool Clipped(Material m) => !m || m.renderQueue >= 2500 || m.shader.name.Contains("Foliage")
            || ((m.IsKeywordEnabled("_ALPHATEST_ON") || (m.HasProperty("_AlphaClip") && m.GetFloat("_AlphaClip") > 0.5f)) && HasAlpha(m));
        var cells = new Dictionary<Vector2Int, List<MeshRenderer>>(); int before = 0, kept = 0, lowerOff = 0;
        var whyKept = new Dictionary<string, int>();
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
        {
            if (!r.enabled || r.shadowCastingMode == ShadowCastingMode.Off) continue;
            if (lower.Contains(r)) { r.shadowCastingMode = ShadowCastingMode.Off; lowerOff++; continue; }
            before++;
            var mf = r.GetComponent<MeshFilter>();
            // Core (round 16): the battlefields set no static flags, so "static" = nothing in the parent chain animates or simulates
            bool moves = r.GetComponentInParent<Animator>(true) || r.GetComponentInParent<Animation>(true) || r.GetComponentInParent<Rigidbody>(true) || r.GetComponentInParent<ParticleSystem>(true);
            bool ok = mf && mf.sharedMesh && r.shadowCastingMode == ShadowCastingMode.On && !moves
                      && !r.sharedMaterials.Any(Clipped) && !skip.Any(g => g && r.transform.IsChildOf(g));
            if (!ok)
            {
                kept++;
                string why = !mf || !mf.sharedMesh ? "no mesh" : r.shadowCastingMode != ShadowCastingMode.On ? "mode " + r.shadowCastingMode : moves ? "moves"
                    : r.sharedMaterials.Any(Clipped) ? "clipped/transparent (" + string.Join(",", r.sharedMaterials.Where(Clipped).Select(m => m ? m.shader.name + " q" + m.renderQueue : "null").Distinct()) + ")" : "skipped group";
                whyKept[why] = (whyKept.TryGetValue(why, out var wn) ? wn : 0) + 1;
                continue;
            }
            var c = r.bounds.center; var k = new Vector2Int(Mathf.FloorToInt(c.x / Cell), Mathf.FloorToInt(c.z / Cell));
            if (!cells.TryGetValue(k, out var l)) cells[k] = l = new List<MeshRenderer>();
            l.Add(r);
        }
        string Why() => string.Join("; ", whyKept.OrderByDescending(kv => kv.Value).Take(6).Select(kv => kv.Key + " " + kv.Value));
        if (cells.Count == 0) return $"shadow casters: {before}, nothing to merge (kept: {Why()})";
        var grp = Group(root, "Shadows");
        var mat = Mat("World_ShadowProxy", "Universal Render Pipeline/Lit", m => { m.SetColor("_BaseColor", Color.black); m.SetFloat("_Cull", 0f); });
        int n = 0; long tris = 0;
        foreach (var kv in cells.OrderBy(q => q.Key.x).ThenBy(q => q.Key.y))
        {
            var ci = new List<CombineInstance>();
            foreach (var r in kv.Value)
            {
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                for (int sub = 0; sub < mesh.subMeshCount; sub++) ci.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = r.localToWorldMatrix });
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            var merged = new Mesh { indexFormat = IndexFormat.UInt32 }; merged.CombineMeshes(ci.ToArray(), true, true);
            merged.uv = null; merged.uv2 = null; merged.colors = null; merged.tangents = null; merged.RecalculateBounds(); tris += merged.triangles.Length / 3;
            var go = new GameObject("ShadowProxy_" + n); go.transform.SetParent(grp, false);
            go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(key + "_ShadowProxy_" + n, merged);
            var pr = go.AddComponent<MeshRenderer>(); pr.sharedMaterial = mat; pr.shadowCastingMode = ShadowCastingMode.ShadowsOnly; pr.receiveShadows = false;
            pr.lightProbeUsage = LightProbeUsage.Off; pr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            n++;
        }
        /* proxies left by an earlier build with more cells */
        for (int i = n; i < 64; i++) { string old = GenDir + key + "_ShadowProxy_" + i + ".asset"; if (File.Exists(old)) AssetDatabase.DeleteAsset(old); else break; }
        return $"shadow casters: {before} before, {n + kept} after ({n} merged shadow-only meshes of {tris} triangles for {before - kept} static pieces; {kept} left as they are: clipped cards, moving or skipped pieces; {lowerOff} lower-LOD renderers stopped casting)";
    }

    public static List<string> Stats(string title, Transform root, IEnumerable<string> extra = null)
    {
        // triangles as drawn up close: for an LOD group only LOD0 counts
        var lower = new HashSet<Renderer>();
        foreach (var lg in root.GetComponentsInChildren<LODGroup>())
        {
            var lods = lg.GetLODs(); var top = new HashSet<Renderer>(lods.Length > 0 ? lods[0].renderers : new Renderer[0]);
            for (int i = 1; i < lods.Length; i++) foreach (var r in lods[i].renderers) if (r && !top.Contains(r)) lower.Add(r);
        }
        long Tris(Transform t) { long n = 0; foreach (var mf in t.GetComponentsInChildren<MeshFilter>()) { var mr = mf.GetComponent<MeshRenderer>(); if (mf.sharedMesh && mr && !lower.Contains(mr)) n += mf.sharedMesh.triangles.Length / 3; } return n; }
        var lines = new List<string> { title, "", "group\tobjects\trenderers (LOD0)\tshadow casters\ttriangles (LOD0)" };
        long total = 0; int rtotal = 0;
        foreach (Transform g in root)
        {
            var rs = g.GetComponentsInChildren<MeshRenderer>().Where(r => !lower.Contains(r)).ToArray(); long tr = Tris(g); total += tr; rtotal += rs.Length;
            lines.Add($"{g.name}\t{g.childCount}\t{rs.Length}\t{rs.Count(r => r.shadowCastingMode != ShadowCastingMode.Off)}\t{tr}");
        }
        lines.Add($"TOTAL\t\t{rtotal}\t\t{total}");
        var mats = root.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Where(m => m).GroupBy(m => m.name + " [" + m.shader.name + "]").OrderByDescending(g => g.Count());
        lines.Add(""); lines.Add("materials (uses):"); foreach (var m in mats) lines.Add($"  {m.Count()}\t{m.Key}");
        lines.Add(""); lines.Add($"colliders: {root.GetComponentsInChildren<Collider>().Length}   lights: {root.GetComponentsInChildren<Light>().Length}   particle systems: {root.GetComponentsInChildren<ParticleSystem>().Length}   LOD groups: {root.GetComponentsInChildren<LODGroup>().Length}");
        if (extra != null) { lines.Add(""); lines.AddRange(extra); }
        if (missing.Count > 0) { lines.Add(""); lines.Add("MISSING PREFABS:"); lines.AddRange(missing); }
        return lines;
    }

    public static Material UnlitColor(Color c) { var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.SetColor("_BaseColor", c); return m; }

    /// Round 31 (owner note 11, "square green stuff on the ground ... perfectly square"): a white texture whose alpha is a
    /// soft pool with a ragged, uneven rim and a mottled inside, for glow decals laid on the ground (tinted by the
    /// material). Fully clear at the texture's border, so the quad's square never shows.
    public static Texture2D SoftPoolTex(string name, int seed)
    {
        const int N = 256; var t = new Texture2D(N, N, TextureFormat.RGBA32, true); var px = new Color[N * N];
        float o1 = seed * 0.37f % 50f, o2 = seed * 0.71f % 50f;
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f, r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u);
                // the rim wanders between 0.55 and 0.9 of the half-width (periodic round the circle: noise sampled on a ring)
                float rim = 0.55f + 0.35f * Mathf.PerlinNoise(Mathf.Cos(a) * 1.3f + o1, Mathf.Sin(a) * 1.3f + o2)
                            + 0.06f * (Mathf.PerlinNoise(Mathf.Cos(a) * 4f + o2, Mathf.Sin(a) * 4f + o1) - 0.5f);
                float k = SS(rim, rim * 0.35f, r);
                float mottle = 0.6f + 0.4f * Mathf.PerlinNoise(u * 3.5f + o1, v * 3.5f + o2);
                px[y * N + x] = new Color(1, 1, 1, Mathf.Clamp01(k * mottle) * SS(1f, 0.92f, Mathf.Max(Mathf.Abs(u), Mathf.Abs(v))));
            }
        t.SetPixels(px); t.Apply();
        return SaveTexture(name, t, true, true, 256);
    }
}
