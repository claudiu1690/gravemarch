#if UNITY_EDITOR
using UnityEditor;

/// Gravemarch UI (2026-12-05): the title logo picture (marketing/logo-2026-12-05/logo4_2_transparent.png) always imports
/// as a single UI sprite, full size and uncompressed, with no mipmaps, so the title shows it sharp and without fringes.
public sealed class GMTitleLogoImport : AssetPostprocessor
{
    public const string LogoPath = "Assets/Gravemarch/UI/Art/Logo/GM_Logo_Gravemarch.png";

    void OnPreprocessTexture()
    {
        if (assetPath != LogoPath) return;
        var t = (TextureImporter)assetImporter;
        t.textureType = TextureImporterType.Sprite;
        t.spriteImportMode = SpriteImportMode.Single;
        t.mipmapEnabled = false;
        t.alphaSource = TextureImporterAlphaSource.FromInput;
        t.alphaIsTransparency = true;
        t.sRGBTexture = true;
        t.npotScale = TextureImporterNPOTScale.None;
        t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        t.filterMode = UnityEngine.FilterMode.Bilinear;
        t.maxTextureSize = 4096;
        t.textureCompression = TextureImporterCompression.Uncompressed;
        t.spritePixelsPerUnit = 100;
    }

    /// Tools/RunUnity.ps1 -Method GMTitleLogoImport.Refresh : reimports the logo and rebakes the menu art asset that
    /// the player build reads the title sprite from.
    public static void Refresh()
    {
        AssetDatabase.ImportAsset(LogoPath, ImportAssetOptions.ForceUpdate);
        var sprite = AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(LogoPath);
        if (!sprite) throw new System.InvalidOperationException("Title logo did not import as a sprite: " + LogoPath);
        GMMenuDressingArt.BuildPlayerArt();
        UnityEngine.Debug.Log($"[GMUI] title logo sprite {sprite.rect.width}x{sprite.rect.height}, menu art rebaked");
    }

    /// Tools/RunUnity.ps1 -Method GMTitleLogoImport.ProofPlayer : the logo proof player in Builds/Player_logo (never Build/).
    public static void ProofPlayer()
    {
        Refresh();
        Gravemarch.CoreEditor.GMCoreBuild.BuildExe(false, "Builds/Player_logo/Gravemarch.exe");
    }
}
#endif
