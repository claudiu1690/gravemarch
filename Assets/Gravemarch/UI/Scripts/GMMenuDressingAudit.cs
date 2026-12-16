#if GM_DEBUG || DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuStyle;

internal static class GMMenuDressingAudit
{
    const string ShaderName = "Gravemarch/UI/Menu Dressing";
    static readonly WaitForEndOfFrame End = new();
    static readonly int[] Caps = GMMenuDressingWindow.OrnamentLimit;
    static readonly string[] Names = { "crest/crown", "corners", "foot/skull", "panel caps", "brass rule", "selection mark" };

    internal static IEnumerator Capture(Transform scope, Texture2D frame, string state, ICollection<string> report,
        Action<int> finish)
    {
        int w = frame.width, h = frame.height, failures = 0;
        var viewport = new Rect(0, 0, w, h);
        float scale = Mathf.Min(w / 1920f, h / 1080f);
        var replaced = scope.GetComponentsInChildren<Image>()
            .Where(item => item.isActiveAndEnabled && item.sprite && item.color.a > 0 &&
                item.material.shader.name == ShaderName &&
                (item.sprite.name.StartsWith("SPR_", StringComparison.Ordinal) ||
                 item.sprite.name.StartsWith("ICON_", StringComparison.Ordinal))).ToArray();
        Check(replaced.Length == 0, $"Pack sprites using Menu Dressing: {replaced.Length}");
        var marks = scope.GetComponentsInChildren<GMMenuOrnamentMark>();
        foreach (var group in marks.GroupBy(mark => GMMenuOrnamentMark.OwnerOf(mark.transform)))
        {
            var counts = new int[Caps.Length];
            foreach (var mark in group) counts[(int)mark.Kind]++;
            Check(counts.Select((count, i) => count <= Caps[i]).All(pass => pass),
                group.Key.name + " ornaments " + string.Join(", ", counts.Select((count, i) => Names[i] + "=" + count)));
        }

        var textBounds = scope.GetComponentsInChildren<TMP_Text>().Where(item => item.isActiveAndEnabled &&
                !item.canvasRenderer.cull && !string.IsNullOrWhiteSpace(item.text))
            .SelectMany(GlyphLines).ToArray();
        foreach (var mark in marks)
        {
            // A rule is a text divider, and the selection marker surrounds its target by design.
            if (mark.Kind is GMMenuOrnament.Rule or GMMenuOrnament.Selection) continue;
            var box = Bounds((RectTransform)mark.transform);
            float pad = TextPadding * scale;
            var keepOut = Rect.MinMaxRect(box.xMin - pad, box.yMin - pad, box.xMax + pad, box.yMax + pad);
            var collisions = textBounds.Where(line => line.bounds.Overlaps(keepOut)).Select(line => line.label).Distinct().ToArray();
            if (collisions.Length > 0) Check(false, mark.name + " lies within 16 units of " + string.Join(", ", collisions));
        }

        var pixels = frame.GetPixels32();
        var bays = scope.GetComponentsInChildren<GMDisplayBay>();
        if (state.StartsWith("pause_runes", StringComparison.Ordinal) || state.StartsWith("conquest_runes", StringComparison.Ordinal) ||
            state.StartsWith("march_runes", StringComparison.Ordinal) || state is "hero_creation" or "hero_name_empty")
            Check(bays.Length == 1 && bays[0].Subject && bays[0].Subject.isActiveAndEnabled &&
                bays[0].Subject.texture is RenderTexture, "one active display bay with a live render");
        if (state == "march_stats" || state.StartsWith("pause_stats", StringComparison.Ordinal))
            Check(bays.Length == 0, "Stats has no character display bay");
        foreach (var bay in bays)
        {
            if (bay.Subject && bay.Subject.isActiveAndEnabled && bay.Subject.texture is RenderTexture)
                yield return MeasureBay(bay);
        }

        finish(failures);

        IEnumerator MeasureBay(GMDisplayBay bay)
        {
            var subject = bay.Subject;
            var renderGroup = subject.transform.parent.gameObject;
            var rt = (RenderTexture)subject.texture;
            var previous = RenderTexture.active;
            var mask = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            Color32[] alpha;
            try
            {
                RenderTexture.active = rt;
                mask.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false);
                alpha = mask.GetPixels32();
            }
            finally
            {
                RenderTexture.active = previous;
                UnityEngine.Object.Destroy(mask);
            }

            Texture2D backdrop = null;
            try
            {
                // Refresh enables the hero RawImage every frame. Hide the shared render
                // group to capture only the cloth, banner and lighting underneath.
                renderGroup.SetActive(false);
                yield return End;
                backdrop = ScreenCapture.CaptureScreenshotAsTexture();
                var under = backdrop.GetPixels32();
                var box = Bounds(subject.rectTransform);
                var area = Pixels(box, viewport);
                int minX = w, maxX = -1, minY = h, maxY = -1;
                float outlines = 0;
                float swordPeak = 0;
                int edgePixels = 0;
                var flat = new List<(float front, float back)>();
                var highlights = new List<float>();
                var bevels = new List<float>();
                for (int x = area.xMin; x < area.xMax; x++)
                {
                    int bottom = h, top = -1;
                    for (int y = area.yMin; y < area.yMax; y++)
                    {
                        if (AlphaAt(x, y) < 225) continue;
                        bottom = Mathf.Min(bottom, y);
                        top = y;
                        if (bay.IsSword) swordPeak = Mathf.Max(swordPeak, At(pixels, x, y));
                    }
                    if (top < bottom) continue;
                    minX = Mathf.Min(minX, x);
                    maxX = x;
                    minY = Mathf.Min(minY, bottom);
                    maxY = Mathf.Max(maxY, top);
                    float u = (x + .5f - box.xMin) / box.width;
                    if (bay.IsSword && u > .47f && u < .83f && top - bottom > 8)
                    {
                        int height = top - bottom;
                        for (int y = bottom + height * 4 / 10; y <= bottom + height * 6 / 10; y++)
                            flat.Add((At(pixels, x, y), At(under, x, y)));
                        highlights.Add(Mathf.Max(At(pixels, x, top), At(pixels, x, top - 1)));
                        bevels.Add(At(pixels, x, bottom + 1));
                    }
                    if (bay.IsSword || u < .18f || u > .82f) continue;
                    for (int y = bottom; y <= top; y++)
                    {
                        float v = (y + .5f - box.yMin) / box.height;
                        if (v < .4f || v > .73f || AlphaAt(x, y) < 225) continue;
                        var pixel = pixels[y * w + x];
                        // Sample lit armour and cloth. Skin has a stronger warm component.
                        if (pixel.r > pixel.b + 31 && pixel.r > pixel.g + 15) continue;
                        flat.Add((Luma(pixel), At(under, x, y)));
                    }
                }

                // Sample the silhouette at the equivalent spacing of a 50% capture.
                if (maxX > minX && maxY > minY)
                    for (int y = minY; y <= maxY; y += 2)
                        for (int x = minX; x <= maxX; x += 2)
                        {
                            if (AlphaAt(x, y) < 225 || AlphaAt(x - 2, y) >= 128 && AlphaAt(x + 2, y) >= 128 &&
                                AlphaAt(x, y - 2) >= 128 && AlphaAt(x, y + 2) >= 128) continue;
                            edgePixels++;
                            if (Mathf.Abs(At(pixels, x, y) - At(under, x, y)) >= 25) outlines++;
                        }

                if (!bay.IsSword)
                    flat = flat.OrderByDescending(sample => sample.front).Take(Mathf.Max(1, flat.Count / 4)).ToList();
                float lit = flat.Count == 0 ? 0 : flat.Average(sample => sample.front);
                float cloth = flat.Count == 0 ? 0 : flat.Average(sample => sample.back);
                float contrast = cloth > 0 ? lit / cloth : 0;
                float visibleWidth = (maxX - minX + 1) / scale, visibleHeight = (maxY - minY + 1) / scale;
                float outline = edgePixels > 0 ? outlines / edgePixels : 0;
                if (!bay.IsSword) Check(contrast >= 3, $"{bay.name}: lit {lit:0.0}, cloth {cloth:0.0}, brightness {contrast:0.00}× (minimum 3×)");
                Check(outline >= (bay.IsSword ? .4f : .65f),
                    $"{bay.name}: {outline:P0} distinguishable silhouette at 50% sampling.");
                var opening = Pixels(Bounds(bay.Rect), viewport);
                int clearance = Mathf.CeilToInt(8 * scale);
                bool insideOpening = minX >= opening.xMin + clearance && maxX < opening.xMax - clearance &&
                    minY >= opening.yMin + clearance && maxY < opening.yMax - clearance;
                bool insideRender = minX > area.xMin && maxX < area.xMax - 1 &&
                    minY > area.yMin && maxY < area.yMax - 1;
                Check(edgePixels > 0 && insideRender && insideOpening,
                    $"{bay.name}: preview clear of the render edge and bay rim, bounds {visibleWidth:0}×{visibleHeight:0}.");
                if (bay.IsSword)
                {
                    float highlight = highlights.Count == 0 ? 0 : highlights.Average();
                    float bevel = bevels.Count == 0 ? 0 : bevels.Average();
                    // The equipped looks have different guard proportions. Fit the owned model along either axis.
                    bool fillsBay = visibleWidth >= 855 || visibleHeight >= 105;
                    Check(fillsBay && visibleWidth <= 902 && visibleHeight <= 140,
                        $"{bay.name}: sword bounds {visibleWidth:0}×{visibleHeight:0} in the 900×140 render.");
                    report.Add($"[{w}x{h} {state}] Blade grade: flat {lit:0.0}, top edge {highlight:0.0}, lower bevel {bevel:0.0}.");
                    var frame = Pixels(Bounds(bay.Rect), viewport);
                    float trim = 0;
                    for (int y = frame.yMin; y < Mathf.Min(frame.yMin + 12 * scale, frame.yMax); y++)
                        for (int x = frame.xMin + frame.width / 4; x < frame.xMax - frame.width / 4; x++)
                            trim = Mathf.Max(trim, At(under, x, y));
                    Check(flat.Count > 0 && lit < trim,
                        $"{bay.name}: blade face {lit:0.0}, bronze trim {trim:0.0}, cloth {cloth:0.0}.");
                    report.Add($"[{w}x{h} {state}] Blade peak brightness {swordPeak:0.0}.");

                }

                int AlphaAt(int x, int y)
                {
                    if (!area.Contains(new Vector2Int(x, y))) return 0;
                    int u = Mathf.Clamp((int)((x + .5f - box.xMin) * rt.width / box.width), 0, rt.width - 1);
                    int v = Mathf.Clamp((int)((y + .5f - box.yMin) * rt.height / box.height), 0, rt.height - 1);
                    return alpha[v * rt.width + u].a;
                }
                float At(Color32[] image, int x, int y) => Luma(image[y * w + x]);
            }
            finally
            {
                if (renderGroup) renderGroup.SetActive(true);
                if (backdrop) UnityEngine.Object.Destroy(backdrop);
            }
        }

        void Check(bool success, string message)
        {
            if (!success) failures++;
            report.Add($"[{w}x{h} {state}] {(success ? "PASS" : "FAIL")} {message}");
        }
    }

    static float Luma(Color32 pixel) => .2126f * pixel.r + .7152f * pixel.g + .0722f * pixel.b;

    static RectInt Pixels(Rect box, Rect viewport)
    {
        int left = Mathf.Clamp(Mathf.FloorToInt(box.xMin), 0, (int)viewport.width);
        int bottom = Mathf.Clamp(Mathf.FloorToInt(box.yMin), 0, (int)viewport.height);
        int right = Mathf.Clamp(Mathf.CeilToInt(box.xMax), left, (int)viewport.width);
        int top = Mathf.Clamp(Mathf.CeilToInt(box.yMax), bottom, (int)viewport.height);
        return new RectInt(left, bottom, right - left, top - bottom);
    }

    static IEnumerable<(string label, Rect bounds)> GlyphLines(TMP_Text label)
    {
        label.ForceMeshUpdate();
        var clip = label.GetComponentInParent<RectMask2D>();
        var clipRect = clip ? Bounds(clip.rectTransform) : default;
        var rect = label.rectTransform;
        var camera = UILayoutAudit.CameraFor(rect);
        var corners = new Vector3[4];
        var lines = new Dictionary<int, Rect>();
        foreach (var c in label.textInfo.characterInfo.Take(label.textInfo.characterCount))
        {
            if (!c.isVisible || c.color.a == 0) continue;
            var glyph = UILayoutAudit.ScreenGlyph(rect, c, corners, camera);
            if (clip && !glyph.Overlaps(clipRect)) continue;
            if (lines.TryGetValue(c.lineNumber, out var line))
                glyph = Rect.MinMaxRect(Mathf.Min(line.xMin, glyph.xMin), Mathf.Min(line.yMin, glyph.yMin),
                    Mathf.Max(line.xMax, glyph.xMax), Mathf.Max(line.yMax, glyph.yMax));
            lines[c.lineNumber] = glyph;
        }
        return lines.Values.Select(rect => (label.name, rect));
    }

    static Rect Bounds(RectTransform rect) => Project(rect, rect.rect.min, rect.rect.max);

    static Rect Project(RectTransform rect, Vector3 min, Vector3 max)
    {
        var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var a = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(min));
        var b = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(max));
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }
}
#endif
