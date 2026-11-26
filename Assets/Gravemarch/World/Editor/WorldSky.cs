using UnityEditor;
using UnityEngine;
using static WorldKit;

/// Gravemarch World (2026-11-17): paints the night sky as a latitude-longitude texture for Unity's built-in
/// Skybox/Panoramic shader. Deep indigo zenith; wight-green glow on the northern (enemy) horizon under a great moon;
/// ember dusk on the southern (our) horizon; flat stylised cloud bars; stars. No fog-grey anywhere.
public static class WorldSky
{
    static readonly Color Zenith = Hex("07051C"), High = Hex("200B52"), MidN = Hex("0A3E5E"), HorN = Hex("17A07C"), MidS = Hex("3A1450"), HorS = Hex("B8452A"),
        Below = Hex("06161E"), MoonLit = Hex("F1ECFF"), MoonShade = Hex("A9A2DC"), MoonGlow = Hex("9A8CF0"), Cloud = Hex("120A36");

    static float Fbm(float x, float y)
    {
        return Mathf.PerlinNoise(x, y) * 0.55f + Mathf.PerlinNoise(x * 2.1f + 13.7f, y * 2.1f + 4.1f) * 0.30f + Mathf.PerlinNoise(x * 4.3f + 71.3f, y * 4.3f + 9.9f) * 0.15f;
    }

    public static Color SkyColor(Vector3 d, Vector3 moon)
    {
        float y = d.y; float flat = Mathf.Sqrt(d.x * d.x + d.z * d.z) + 1e-5f;
        float nf = Mathf.SmoothStep(0, 1, 0.5f + 0.5f * (d.x * moon.x + d.z * moon.z) / (flat * Mathf.Sqrt(moon.x * moon.x + moon.z * moon.z)));   // 1 toward the moon's side
        Color mid = Color.Lerp(MidS, MidN, nf), hor = Color.Lerp(HorS, HorN, nf);
        float t = Mathf.Clamp01(y);
        Color c = Color.Lerp(hor, mid, SS(0.0f, 0.13f, t));
        c = Color.Lerp(c, High, SS(0.10f, 0.42f, t));
        c = Color.Lerp(c, Zenith, SS(0.34f, 0.85f, t));
        float ang = Mathf.Acos(Mathf.Clamp(Vector3.Dot(d, moon), -1f, 1f)) * Mathf.Rad2Deg;
        // cloud bars: flat shapes on a plane overhead, seen in perspective; lit from behind near the moon
        if (y > 0.015f)
        {
            float px = d.x / (y + 0.10f) * 0.55f, pz = d.z / (y + 0.10f) * 0.55f;
            float n = Fbm(px * 0.9f + 20f, pz * 2.4f + 50f);
            float band = SS(0.02f, 0.10f, y) * (1f - SS(0.30f, 0.62f, y));
            float cl = SS(0.52f, 0.60f, n) * band;
            float rim = SS(0.50f, 0.53f, n) * (1 - SS(0.53f, 0.58f, n)) * band;
            Color cc = Color.Lerp(Cloud, hor, 0.12f) + MoonGlow * Mathf.Exp(-ang / 22f) * 0.30f;
            c = Color.Lerp(c, cc, cl * 0.8f);
            c += MoonGlow * rim * Mathf.Exp(-ang / 18f) * 0.5f;   // only the clouds near the moon get a lit edge
        }
        // the moon: halo, then a flat low-poly disc with crater facets
        c += MoonGlow * (Mathf.Exp(-ang / 6f) * 0.5f + Mathf.Exp(-ang / 22f) * 0.16f);
        const float MR = 4.8f;
        if (ang < MR + 0.2f)
        {
            Vector3 right = Vector3.Cross(Vector3.up, moon).normalized, up = Vector3.Cross(moon, right);
            float mx = Vector3.Dot(d, right) / Mathf.Sin(MR * Mathf.Deg2Rad), my = Vector3.Dot(d, up) / Mathf.Sin(MR * Mathf.Deg2Rad);
            float cr = Fbm(mx * 1.7f + 3.3f, my * 1.7f + 8.1f);
            Color m = Color.Lerp(MoonLit, MoonShade, SS(0.50f, 0.53f, cr) * 0.85f);
            m = Color.Lerp(m, MoonShade * 0.85f, SS(0.60f, 0.62f, cr) * 0.6f);
            m *= 1f - 0.18f * Mathf.Clamp01(-mx * 0.6f - my * 0.5f);
            c = Color.Lerp(c, m, 1f - SS(MR - 0.12f, MR + 0.06f, ang));
        }
        if (y < 0) c = Color.Lerp(hor * 0.6f, Below, SS(0f, -0.22f, y));
        c.a = 1; return c;
    }

    public static Material Build(string name, Vector3 moonDir, int seed)
    {
        const int W = 4096, H = 2048; var px = new Color[W * H]; moonDir.Normalize();
        for (int v = 0; v < H; v++)
        {
            float lat = (1f - (v + 0.5f) / H) * Mathf.PI; float sy = Mathf.Sin(lat), cy = Mathf.Cos(lat);
            for (int u = 0; u < W; u++)
            {
                float lon = (0.5f - (u + 0.5f) / W) * Mathf.PI * 2f;
                px[v * W + u] = SkyColor(new Vector3(sy * Mathf.Cos(lon), cy, sy * Mathf.Sin(lon)), moonDir);
            }
        }
        // stars: more of them high up, none on the moon
        var r = new System.Random(seed * 7919 + 13);
        for (int i = 0; i < 3200; i++)
        {
            var d = new Vector3((float)r.NextDouble() * 2 - 1, (float)r.NextDouble(), (float)r.NextDouble() * 2 - 1);
            if (d.sqrMagnitude > 1f || d.sqrMagnitude < 0.01f) continue; d.Normalize();
            if (d.y < 0.10f || Vector3.Angle(d, moonDir) < 9f) continue;
            float lat = Mathf.Acos(d.y), lon = Mathf.Atan2(d.z, d.x);
            int v = Mathf.Clamp((int)((1f - lat / Mathf.PI) * H), 0, H - 1), u = (int)Mathf.Repeat((0.5f - lon / (Mathf.PI * 2f)) * W, W);
            float b = Mathf.Pow((float)r.NextDouble(), 3f) * 0.9f + 0.12f; b *= SS(0.10f, 0.35f, d.y);
            var sc = Color.Lerp(new Color(0.75f, 0.9f, 1f), new Color(1f, 0.92f, 0.8f), (float)r.NextDouble()) * b;
            px[v * W + u] += sc;
            px[v * W + (u + 1) % W] += sc * 0.7f; if (v + 1 < H) { px[(v + 1) * W + u] += sc * 0.7f; px[(v + 1) * W + (u + 1) % W] += sc * 0.5f; }
        }
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.SetPixels(px); tex.Apply();
        var saved = SaveTexture(name, tex, false, false, 4096);
        string path = AssetDatabase.GetAssetPath(saved);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp; ti.mipmapEnabled = false; ti.maxTextureSize = 4096; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport();
        saved = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        return Mat(name, "Skybox/Panoramic", m =>
        {
            m.SetTexture("_MainTex", saved); m.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f, 0.5f)); m.SetFloat("_Exposure", 1.0f); m.SetFloat("_Rotation", 0f);
            m.SetFloat("_Mapping", 1f); m.SetFloat("_ImageType", 0f); m.SetFloat("_MirrorOnBack", 0f); m.SetFloat("_Layout", 0f);
            m.DisableKeyword("_MAPPING_6_FRAMES_LAYOUT");
        });
    }
}
