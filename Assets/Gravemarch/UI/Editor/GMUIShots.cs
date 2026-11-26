#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI: shared camera/canvas/capture helpers for batch-mode UI renders (no screen in batch mode,
/// so every shot goes through a camera into a RenderTexture).
public static partial class GMUIShots
{
    public const int W = 1920, H = 1080;
    /// Synty's INTERFACE kits are authored for a 3840x2160 canvas (match height); the Gravemarch UI keeps that reference.
    public const float RefW = 3840f, RefH = 2160f;

    public static Camera MakeCamera(Color clear)
    {
        var go = new GameObject("GMUI_ShotCamera");
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = 5; cam.nearClipPlane = 0.1f; cam.farClipPlane = 100f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = clear;
        cam.targetTexture = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture.Create();
        return cam;
    }

    public static Canvas MakeCanvas(Camera cam)
    {
        var go = new GameObject("GMUI_ShotCanvas", typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 10;
        var sc = go.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(RefW, RefH); sc.matchWidthOrHeight = 1f;
        return canvas;
    }

    public static void Capture(Camera cam, string path)
    {
        Canvas.ForceUpdateCanvases();
        cam.Render();
        var prev = RenderTexture.active;
        RenderTexture.active = cam.targetTexture;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
        RenderTexture.active = prev;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Debug.Log("[GMUI] shot " + path);
    }
}
#endif
