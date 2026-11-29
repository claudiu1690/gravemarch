using UnityEngine;

/// Gravemarch UI (round 22, lead's review): frames the Armoury's live hero. While the Armoury is open, Core's preview
/// camera (HeroPreview.cam) is moved along its own view line so the dressed body, the held weapon included, stands at
/// about 75% of the visible panel's height and in its middle; the panel crops the render texture's sides, so the
/// visible width is the panel's share of the texture. Smoothed, so the idle and the turntable do not make it pump.
/// Only the camera's position changes; Core's rotation, field of view and render texture stay as they are.
public class GMPreviewFit : MonoBehaviour
{
    public RectTransform panel;          // the Armoury's hero panel (the visible part of the texture)
    public float heightShare = 0.75f, widthShare = 0.9f;
    Gravemarch.Core.HeroPreview preview;
    Vector3 centre; float dist = -1f; float seek;

    void OnEnable() { dist = -1f; }

    void LateUpdate()
    {
        if (!preview || !preview.cam || preview.cam.targetTexture != GameState.HeroPreviewRT)
        {
            seek -= Time.unscaledDeltaTime;
            if (seek > 0f) return;
            seek = 0.5f;
            preview = null;
            foreach (var stage in FindObjectsByType<Gravemarch.Core.HeroPreview>(FindObjectsSortMode.None))
            {
                if (!stage.cam || !stage.cam.targetTexture || stage.cam.targetTexture != GameState.HeroPreviewRT) continue;
                preview = stage; break;
            }
            if (!preview) return;
        }
        var cam = preview.cam; var body = preview.body;
        if (!cam || !body || !cam.targetTexture) return;
        bool any = false; var b = new Bounds();
        foreach (var r in body.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        if (!any) return;
        // the share of the texture's width the panel shows (the RawImage envelopes the panel: its height fills it)
        float texAspect = cam.targetTexture.width / (float)cam.targetTexture.height;
        float panelAspect = panel ? panel.rect.width / Mathf.Max(1f, panel.rect.height) : texAspect;
        float visibleW = Mathf.Min(1f, panelAspect / texAspect);
        float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        // the body's size seen from the camera: its extents across the view's up and right axes
        Vector3 up = cam.transform.up, right = cam.transform.right;
        float halfH = 0f, halfW = 0f;
        for (int i = 0; i < 8; i++)
        {
            var c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)) - b.center;
            halfH = Mathf.Max(halfH, Mathf.Abs(Vector3.Dot(c, up)));
            halfW = Mathf.Max(halfW, Mathf.Abs(Vector3.Dot(c, right)));
        }
        float dH = halfH / (heightShare * tanV);
        float dW = halfW / (widthShare * visibleW * tanV * cam.aspect);
        float want = Mathf.Clamp(Mathf.Max(dH, dW), 1.5f, 20f);
        float k = dist < 0f ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * 3f);
        dist = dist < 0f ? want : Mathf.Lerp(dist, want, k);
        centre = dist < 0f || k >= 1f ? b.center : Vector3.Lerp(centre, b.center, k);
        cam.transform.position = centre - cam.transform.forward * dist;
    }
}
