using UnityEngine;
using UnityEngine.UI;

/// A band over the Synty ring. Its ink and hit area follow the arc independently of the frame texture.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class GMMapArc : MaskableGraphic, ICanvasRaycastFilter
{
    float start, sweep, thickness;
    bool outline;
    Sprite relief;
    public override Texture mainTexture => relief ? relief.texture : base.mainTexture;

    internal void SetBand(float startDegrees, float degrees, float width, Color ink, bool outlined = false, Sprite texture = null)
    {
        start = startDegrees;
        sweep = degrees;
        thickness = width;
        outline = outlined;
        relief = texture;
        color = ink;
        raycastTarget = false;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = rectTransform.rect;
        float radius = Mathf.Min(rect.width, rect.height) * .5f;
        if (radius <= thickness || thickness <= 0 || sweep <= 0) return;
        float inner = 1 - thickness / radius;
        Vector4 uv = relief ? UnityEngine.Sprites.DataUtility.GetOuterUV(relief) : Vector4.zero;
        Band(start, sweep, inner, 1, color);
        if (outline)
        {
            const float edge = 1.8f;
            float cap = edge / (radius - thickness * .5f) * Mathf.Rad2Deg;
            Band(start + cap, sweep - 2 * cap, inner + edge / radius, 1 - edge / radius, GMMapWidgets.Oak);
        }

        void Band(float angle, float span, float inside, float outside, Color32 ink)
        {
            int steps = Mathf.CeilToInt(span / 5);
            for (int i = 0; i <= steps; i++)
            {
                float a = (angle + span * i / steps) * Mathf.Deg2Rad;
                var point = new Vector2(Mathf.Sin(a) * rect.width / 2, Mathf.Cos(a) * rect.height / 2);
                int v = mesh.currentVertCount;
                Vertex(point * outside, ink);
                Vertex(point * inside, ink);
                if (i == 0) continue;
                mesh.AddTriangle(v - 2, v, v - 1);
                mesh.AddTriangle(v, v + 1, v - 1);
            }
        }
        void Vertex(Vector2 offset, Color32 ink)
        {
            Vector2 at = rect.center + offset;
            Vector2 xy = Rect.PointToNormalized(rect, at);
            mesh.AddVert(at, ink, new Vector2(Mathf.Lerp(uv.x, uv.z, xy.x), Mathf.Lerp(uv.y, uv.w, xy.y)));
        }
    }

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        var rt = rectTransform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenPoint, eventCamera, out var point)) return false;
        var rect = rt.rect;
        point -= rect.center;
        point = new Vector2(point.x * 2 / rect.width, point.y * 2 / rect.height);
        float radius = point.magnitude;
        float angle = Mathf.Repeat(Mathf.Atan2(point.x, point.y) * Mathf.Rad2Deg - start, 360);
        return radius <= 1 && radius >= 1 - 2 * thickness / Mathf.Min(rect.width, rect.height) && angle <= sweep;
    }
}
