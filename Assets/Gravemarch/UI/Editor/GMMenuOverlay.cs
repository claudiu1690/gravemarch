#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static GMUIKit;

/// Gravemarch UI (round 27, spec r27_round3_spec section 5): the main-menu mock-up for Core B's three menu renders.
/// Today's title buttons (Continue, New Game, Options, Credits, Quit) in the game's own button, font and dark oak panel,
/// with the title "GRAVEMARCH", at the spec's positions (1920 x 1080 pixels):
///   Left  (renders A and B): title at x 96, y 120; the column x 96 to 516, first button at y 560, 64 high, 12 apart.
///   Right (render C):        the column x 1404 to 1824, first button at y 520; the title above it, right-aligned.
/// Output, for compositing over the renders:
///   docs/shots/round27/ui/menu_overlay/overlay_left_AB.png, overlay_right_C.png  (1920 x 1080, transparent)
///   ..._preview.png (the same over a dark grey, to check by eye)
///   Assets/Gravemarch/UI/MenuOverlay/MenuOverlay_Left.prefab, MenuOverlay_Right.prefab (Screen Space Overlay canvases)
///   Tools/RunUnity.ps1 -Method GMMenuOverlay.Run
public static class GMMenuOverlay
{
    const string OutDir = "docs/shots/round27/ui/menu_overlay";
    const string PrefabDir = "Assets/Gravemarch/UI/MenuOverlay";

    public static void Run()
    {
        Directory.CreateDirectory(OutDir);
        if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder("Assets/Gravemarch/UI", "MenuOverlay");
        foreach (bool right in new[] { false, true })
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var canvasGo = GMUIBuilder.BuildMenuOverlay(right);
            string name = right ? "overlay_right_C" : "overlay_left_AB";
            Render(canvasGo, Path.Combine(OutDir, name));
            // the prefab: an overlay canvas Core B can drop into the scratch scene (scales with the screen, 3840 x 2160 design)
            var c = canvasGo.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.worldCamera = null;
            var sc = canvasGo.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(3840, 2160); sc.matchWidthOrHeight = 1f;
            PrefabUtility.SaveAsPrefabAsset(canvasGo, $"{PrefabDir}/MenuOverlay_{(right ? "Right" : "Left")}.prefab");
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[GMUI] menu overlays written to " + OutDir + " and " + PrefabDir);
    }

    /// Renders the canvas over black and over white, and takes the alpha from the difference (so soft shadows and glows
    /// keep their real transparency).
    internal static void Render(GameObject canvasGo, string path)
    {
        const int W = 1920, H = 1080;
        var camGo = new GameObject("OverlayCam"); var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.cullingMask = 1 << 5;
        cam.transform.position = new Vector3(0, 0, -100); cam.nearClipPlane = 0.1f; cam.farClipPlane = 1000f;
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 50f;
        var sc = canvasGo.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; sc.scaleFactor = 0.5f;   // 3840 x 2160 design units onto 1920 x 1080
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt;

        Color32[] Shot(Color bg)
        {
            cam.backgroundColor = bg;
            Canvas.ForceUpdateCanvases();
            cam.Render(); cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply();
            RenderTexture.active = null;
            var px = t.GetPixels32(); Object.DestroyImmediate(t); return px;
        }
        var onBlack = Shot(Color.black); var onWhite = Shot(Color.white);
        var outPx = new Color32[W * H]; var preview = new Color32[W * H];
        var grey = new Color(0.16f, 0.15f, 0.17f);
        for (int i = 0; i < outPx.Length; i++)
        {
            Color b = onBlack[i], w = onWhite[i];
            float a = Mathf.Clamp01(1f - ((w.r - b.r) + (w.g - b.g) + (w.b - b.b)) / 3f);
            var c = a > 0.002f ? new Color(Mathf.Clamp01(b.r / a), Mathf.Clamp01(b.g / a), Mathf.Clamp01(b.b / a), a) : new Color(0, 0, 0, 0);
            outPx[i] = c;
            preview[i] = Color.Lerp(grey, new Color(c.r, c.g, c.b, 1f), a);
        }
        Save(outPx, W, H, path + ".png"); Save(preview, W, H, path + "_preview.png");
        cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(camGo);
    }

    static void Save(Color32[] px, int w, int h, string file)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false); t.SetPixels32(px); t.Apply();
        File.WriteAllBytes(file, t.EncodeToPNG()); Object.DestroyImmediate(t);
    }
}

public static partial class GMUIBuilder
{
    /// The title menu as today (same panel, button, font and logo style), placed for a menu render. Units are the
    /// 3840 x 2160 design (twice the spec's 1080p pixels).
    public static GameObject BuildMenuOverlay(bool right)
    {
        LoadFonts();
        additive = AssetDatabase.LoadAssetAtPath<Material>(MenRoot + "Materials/MAT_DarkFantasyMenus_General_01_Additive.mat");
        var go = new GameObject(right ? "MenuOverlay_Right" : "MenuOverlay_Left", typeof(RectTransform));
        go.layer = 5;
        var canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
        go.AddComponent<CanvasScaler>();
        var s = go.GetComponent<RectTransform>();

        const float U = 2f;                                   // design units per 1080p pixel
        float colX = right ? 1404 : 96, colW = 420, firstY = right ? 520 : 560, btnH = 64, gap = 12;
        string[] labels = { "Continue", "New Game", "Options", "Credits", "Quit" };
        float colBottom = firstY + labels.Length * btnH + (labels.Length - 1) * gap;

        // the dark oak panel (today's Panel_Menu, with the crimson crest rail), 40 px around the column
        const float pad = 40f, padTop = 70f;
        var body = OakPanel("Panel_Menu", s, false, true);
        Outer(body).At(0f, 1f, 0f, 1f, (colX - pad) * U, -(firstY - padTop) * U, (colW + 2 * pad) * U, (colBottom - firstY + padTop + pad) * U);

        for (int i = 0; i < labels.Length; i++)
        {
            var b = Men("Buttons/Button_DarkFantasyMenus_Menu_Item_02", s);
            b.name = "Button_" + labels[i].Replace(" ", "");
            var rt = b.RT();
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 0.5f);
            const float scale = 1.5f;                        // as on today's title
            rt.localScale = Vector3.one * scale;
            rt.sizeDelta = new Vector2(colW * U / scale, btnH * U / scale);
            rt.anchoredPosition = new Vector2(colX * U, -(firstY + i * (btnH + gap) + btnH * 0.5f) * U);
            var lab = SetText(b, "Label_Button_Name", labels[i]);
            if (lab != null) lab.font = FLabel;
            if (i > 0) { var sel = Find(b.transform, "Selected"); if (sel != null) sel.gameObject.SetActive(false); }
            var an = b.GetComponent<Animator>(); if (an != null) Object.DestroyImmediate(an);
        }

        // the title, "GRAVEMARCH", in the logo face and style of today's title
        var logo = Txt("Label_Logo", s, "GRAVEMARCH", FDisplay, 200, Color.white, right ? TextAlignmentOptions.Right : TextAlignmentOptions.Left);
        LogoStyle(logo, 0);
        logo.enableAutoSizing = true; logo.fontSizeMax = 220; logo.fontSizeMin = 120; logo.textWrappingMode = TextWrappingModes.NoWrap;
        if (right) logo.rectTransform.At(0f, 1f, 1f, 1f, (colX + colW) * U, -200 * U, 1100 * U, 150 * U);   // right-aligned to the column, y 200 to 350, clear above the crest rail
        else logo.rectTransform.At(0f, 1f, 0f, 1f, colX * U, -120 * U, 1100 * U, 150 * U);            // top left at x 96, y 120

        foreach (var g in go.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
        return go;
    }
}
#endif
