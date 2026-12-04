// Owner, 4 Dec: "recolor thrall A". Synty's charred man (PolygonGeneric) is grey in all 12 of its colour sheets, so the
// basic Thrall A gets a red copy of the Generic_01_A sheet, made with round 15's ember gradient. The material is a copy of
// Synty's own Generic_01_A material (same Synty shader and settings); only its albedo texture is swapped. Every other
// demon keeps its pack colour sheet as shipped.
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ThrallARed
{
    const string Source = "Assets/Synty/PolygonGeneric/Materials/Alts/Generic_01_A.mat";
    const string Dir = "Assets/Gravemarch/World/Generated/";
    const string TexPath = Dir + "CH_Thrall_A_Red.png", MatPath = Dir + "CH_Thrall_A_Red.mat";
    static readonly string[] Prefabs = { "Assets/Gravemarch/World/Enemies/CH_Thrall_A.prefab", "Assets/Gravemarch/Core/Generated/Prefabs/GM_CH_Thrall_A.prefab" };
    // round 15's ember gradient (EnemyBuilder.Recolour), at its Thrall A strength
    static readonly Color G0 = Hex("120A0C"), G1 = Hex("5A1410"), G2 = Hex("B8301A"), G3 = Hex("F08A3A");
    const float K = 0.80f;

    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

    /// Swap Synty's Generic_01_A slot for the red copy (used by EnemyBuilder when it rebuilds Thrall A).
    public static Material[] Swap(Material[] slots)
    {
        var src = AssetDatabase.LoadAssetAtPath<Material>(Source); var red = Get();
        return slots.Select(m => m == src ? red : m).ToArray();
    }

    public static Material Get()
    {
        var have = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (have) return have;
        var src = AssetDatabase.LoadAssetAtPath<Material>(Source);
        var tex = MakeTexture(src);
        var mat = new Material(src) { name = "CH_Thrall_A_Red" };
        foreach (var prop in src.GetTexturePropertyNames())
            if (src.GetTexture(prop) is Texture t && t.name == "Generic_01_A") mat.SetTexture(prop, tex);
        AssetDatabase.CreateAsset(mat, MatPath);
        return mat;
    }

    static Texture2D MakeTexture(Material src)
    {
        var have = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath); if (have) return have;
        var source = src.GetTexturePropertyNames().Select(p => src.GetTexture(p)).OfType<Texture2D>().First(t => t.name == "Generic_01_A");
        int w = source.width, h = source.height;
        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(source, rt); var prev = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
        var px = tex.GetPixels();
        for (int i = 0; i < px.Length; i++)
        {
            var c = px[i]; float l = c.r * 0.30f + c.g * 0.59f + c.b * 0.11f;
            Color g = l < 0.25f ? Color.Lerp(G0, G1, l / 0.25f) : l < 0.6f ? Color.Lerp(G1, G2, (l - 0.25f) / 0.35f) : Color.Lerp(G2, G3, (l - 0.6f) / 0.4f);
            px[i] = Color.Lerp(c, g, K);
        }
        tex.SetPixels(px); tex.Apply();
        File.WriteAllBytes(TexPath, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(TexPath);
        var srcImp = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(source));
        var imp = (TextureImporter)AssetImporter.GetAtPath(TexPath);
        imp.filterMode = srcImp.filterMode; imp.mipmapEnabled = srcImp.mipmapEnabled; imp.maxTextureSize = srcImp.maxTextureSize;
        imp.textureCompression = srcImp.textureCompression; imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
    }

    /// Patch the existing Thrall A prefabs in place (no full enemy rebuild).
    public static void Apply()
    {
        foreach (var path in Prefabs)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            int n = 0;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var before = r.sharedMaterials; var after = Swap(before);
                if (!before.SequenceEqual(after)) { r.sharedMaterials = after; n++; }
            }
            PrefabUtility.SaveAsPrefabAsset(root, path); PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"[ThrallARed] {path}: {n} renderer(s) now on {MatPath}");
        }
        AssetDatabase.SaveAssets();
    }
}
