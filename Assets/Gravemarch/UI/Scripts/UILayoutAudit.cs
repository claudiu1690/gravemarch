#if GM_DEBUG || DEVELOPMENT_BUILD || DEBUG || GM_SANDBOX
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Reports layout at the rendered resolution. Padding is measured in 1080p reference pixels.
public static class UILayoutAudit
{
    const float TextPadding = 16;

    public static IReadOnlyList<string> Run(Transform root, string state, int w, int h)
    {
        var report = new List<string>();
        Run(root, state, w, h, report);
        return report;
    }

    internal static int Run(Transform root, string state, int w, int h, ICollection<string> report,
        HashSet<RectTransform> rails = null, IEnumerable<RectTransform> extraControls = null,
        RectTransform tooltip = null, RectTransform detail = null, Vector2? frameSize = null,
        float referencePadding = TextPadding)
    {
        Canvas.ForceUpdateCanvases();
        int violations = 0, textCount = 0;
        var screen = new Rect(0, 0, w, h);
        float scale = Mathf.Min(w / 1920f, h / 1080f);
        float padding = referencePadding * scale;
        var corners = new Vector3[4];
        var lines = new List<(TMP_Text label, Rect bounds)>();
        var controls = root.GetComponentsInChildren<Selectable>().Where(IsControl)
            .Select(c => c.transform).Concat(root.GetComponentsInChildren<EventTrigger>()
                .Where(c => c.isActiveAndEnabled && c.triggers.Any(t => t.eventID == EventTriggerType.PointerClick))
                .Select(c => c.transform))
            .Concat(extraControls ?? Enumerable.Empty<RectTransform>())
            .OfType<RectTransform>().Where(r => r.gameObject.activeInHierarchy).Distinct()
            .ToDictionary(r => r, Box);
        var plates = (rails?.AsEnumerable() ?? Enumerable.Empty<RectTransform>())
            .Where(r => r != root && !controls.ContainsKey(r)).ToDictionary(r => r, Box);
        if (frameSize is Vector2 size && root is RectTransform frame)
        {
            var box = Box(frame);
            if (!Contains(screen, box) || Mathf.Abs(box.width - size.x * scale) > 1 ||
                Mathf.Abs(box.height - size.y * scale) > 1)
                Fail(frame, $"frame {box} does not fit the target resolution");
        }

        foreach (var label in root.GetComponentsInChildren<TMP_Text>())
        {
            if (!label.isActiveAndEnabled || string.IsNullOrWhiteSpace(label.text) ||
                label.color.a * label.canvasRenderer.GetInheritedAlpha() <= .001f ||
                label.canvasRenderer.cull) continue;

            var rect = label.rectTransform;
            var camera = CameraFor(rect);
            var owner = rect.parent as RectTransform;
            // Scroll content is expected to extend beyond the viewport. Only visible glyphs
            // count toward screen/parent clearance and collisions, but all must fit their label.
            var clip = screen;
            bool masked = false;
            var input = label.GetComponentInParent<TMP_InputField>();
            foreach (var mask in label.GetComponentsInParent<RectMask2D>().Where(m => m.isActiveAndEnabled))
            {
                clip = Intersect(clip, Box(mask.rectTransform));
                masked = true;
            }
            foreach (var mask in label.GetComponentsInParent<Mask>().Where(m => m.isActiveAndEnabled))
            {
                clip = Intersect(clip, Box(mask.rectTransform));
                masked = true;
            }
            var scroll = label.GetComponentInParent<ScrollRect>();
            if (masked && detail && label.transform.IsChildOf(detail)) owner = detail;
            else if (masked && scroll && scroll.viewport && owner && owner.IsChildOf(scroll.viewport)) owner = scroll.viewport;
            if (input && input.textComponent != label && input.textComponent &&
                !string.IsNullOrEmpty(input.textComponent.text)) continue;

            textCount++;
            label.ForceMeshUpdate();
            if (label.isTextOverflowing || label.isTextTruncated)
                Fail(label, "TMP reports overflow or truncation");
            if (rails != null && label.fontSize < 16) Fail(label, $"font size {label.fontSize:0.##} is below 16");

            var box = Box(rect);
            var rendered = new Dictionary<int, Rect>();
            bool outside = false;
            var info = label.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                var c = info.characterInfo[i];
                if (!c.isVisible || c.color.a == 0) continue;
                var glyph = ScreenGlyph(rect, c, corners, camera);
                outside |= !Contains(box, glyph, 1);
                if (masked)
                {
                    if (!glyph.Overlaps(clip)) continue;
                    glyph = Intersect(glyph, clip);
                }
                rendered[c.lineNumber] = rendered.TryGetValue(c.lineNumber, out var line) ? Union(line, glyph) : glyph;
            }
            if (outside) Fail(label, $"rendered characters overflow the text box {box}");
            if (!masked && rendered.Count == 0) Fail(label, "non-empty label renders no characters");
            foreach (var entry in rendered)
            {
                var bounds = entry.Value;
                if (!Contains(screen, bounds)) Fail(label, $"line {entry.Key + 1} extends outside the screen");
                if (owner && !Contains(Padded(owner, Box(owner)), bounds))
                    Fail(label, $"line {entry.Key + 1} {bounds} breaks the readable area of {PathOf(owner)}");
                if (rails != null && root is RectTransform outer && owner != outer &&
                    !Contains(Padded(outer, Box(outer)), bounds))
                    Fail(label, $"line {entry.Key + 1} breaks the frame inset");
                lines.Add((label, bounds));
            }
        }

        if (textCount == 0 && rails != null) Fail(root, "no visible TMP labels were audited");
        var overlaps = new HashSet<(TMP_Text, TMP_Text)>();
        var covered = new HashSet<(TMP_Text, RectTransform)>();
        for (int i = 0; i < lines.Count; i++)
        {
            var (label, bounds) = lines[i];
            for (int j = i + 1; j < lines.Count; j++)
            {
                var other = lines[j];
                if (label != other.label && bounds.Overlaps(other.bounds) &&
                    !overlaps.Contains((other.label, label)) && overlaps.Add((label, other.label)))
                    Fail(label, $"text overlaps {PathOf(other.label.transform)}");
            }
            foreach (var (rect, hit) in controls)
                if (!label.transform.IsChildOf(rect) && bounds.Overlaps(hit) && covered.Add((label, rect)))
                    Fail(label, $"text overlaps control {PathOf(rect)}");
            foreach (var (rect, plate) in plates)
            {
                if (label.transform.IsChildOf(rect))
                {
                    if (label.transform.parent != rect && (detail != rect || !label.GetComponentInParent<ScrollRect>()) &&
                        !Contains(Padded(rect, plate), bounds) && covered.Add((label, rect)))
                        Fail(label, $"text breaks the inset of {PathOf(rect)}");
                }
                else if (bounds.Overlaps(plate) && covered.Add((label, rect)))
                    Fail(label, $"text overlaps plate {PathOf(rect)}");
            }
        }

        if (tooltip && tooltip.gameObject.activeInHierarchy)
        {
            var tip = Box(tooltip);
            if (!Contains(screen, tip)) Fail(tooltip, "tooltip extends outside the screen");
            if (detail && tip.Overlaps(Box(detail))) Fail(tooltip, "tooltip covers the detail panel");
            foreach (var (rect, hit) in controls)
                if (tip.Overlaps(hit)) Fail(tooltip, $"tooltip covers control {PathOf(rect)}");
            foreach (var label in lines.Where(l => !l.label.transform.IsChildOf(tooltip) && tip.Overlaps(l.bounds))
                         .Select(l => l.label).Distinct())
                Fail(tooltip, $"tooltip covers {PathOf(label.transform)}");
        }
        report.Add($"[{w}x{h} {state}] {textCount} TMP labels, {violations} violations.");
        return violations;

        void Fail(Component component, string reason) =>
            report.Add($"[{w}x{h} {state}] #{++violations} {PathOf(component.transform).Replace("\r", "").Replace("\n", " / ")}: {reason}");
        string PathOf(Transform item) => item == root || !item.parent ? item.name : PathOf(item.parent) + "/" + item.name;
        Rect Box(RectTransform rect) => ScreenBox(rect, corners, CameraFor(rect));
        Rect Padded(RectTransform rect, Rect box)
        {
            return ReadableBox(rect, box, padding, scale, rails != null && rails.Contains(rect));
        }
    }

    internal static bool IsControl(Selectable control) => control.isActiveAndEnabled &&
        (!(control is Slider slider) || slider.interactable ||
            slider.GetComponentsInChildren<Graphic>().Any(graphic => graphic.isActiveAndEnabled && graphic.raycastTarget));

    internal static Rect ReadableBox(RectTransform owner, Rect box, float padding, float scale, bool framed)
    {
        var art = Gravemarch.Core.RuneTabArt.Load();
        bool bar = owner.GetComponent<GMMenuButton>() || owner.GetComponent<GMProvinceTag>();
        bool painted = framed || bar || owner.GetComponent<GMMenuDressingWindow>();
        foreach (Transform child in owner)
        {
            if (!child.TryGetComponent<Image>(out var image) || !image.isActiveAndEnabled || !image.sprite ||
                image.color.a <= 0 || image.rectTransform.anchorMin != Vector2.zero ||
                image.rectTransform.anchorMax != Vector2.one) continue;
            if (image.sprite != art.plate && image.sprite != art.plateBack && image.sprite != art.frame) continue;
            painted = true;
            bar |= image.pixelsPerUnitMultiplier == GMMenuStyle.BarTrimScale;
        }
        // Stock bar slices have a shallower top and bottom rim. Windows and panels
        // retain the full reference clearance, and unpainted layout rows keep their own bounds.
        bool routeChip = owner.name.EndsWith(" chip", StringComparison.Ordinal);
        float horizontal = painted || routeChip ? padding : 0;
        float vertical = routeChip ? 5 * scale : bar ? 8 * scale : horizontal;
        if (owner.name == "Rune count badge") horizontal = vertical = 3 * scale;
        return Rect.MinMaxRect(box.xMin + horizontal, box.yMin + vertical, box.xMax - horizontal, box.yMax - vertical);
    }

    internal static int RunModalLayers(IEnumerable<Transform> hud, IEnumerable<Transform> modals,
        string state, int w, int h, ICollection<string> report)
    {
        var screen = new Rect(0, 0, w, h);
        var corners = new Vector3[4];
        var modalGraphics = Layers(modals).ToList();
        if (modalGraphics.Count == 0) return 0;
        int checkedGraphics = 0, violations = 0;
        foreach (var hudLayer in Layers(hud))
        {
            checkedGraphics++;
            foreach (var modal in modalGraphics)
            {
                if (!hudLayer.bounds.Overlaps(modal.bounds) || CompareDrawOrder(hudLayer, modal) <= 0) continue;
                report.Add($"[{w}x{h} {state}] HUD {hudLayer.graphic.name} (canvas {hudLayer.canvas.name}, order " +
                    $"{hudLayer.canvas.sortingOrder}, depth {hudLayer.graphic.depth}) overlaps and draws above " +
                    $"{modal.graphic.name} (canvas {modal.canvas.name}, order {modal.canvas.sortingOrder}, depth {modal.graphic.depth}).");
                violations++;
                break;
            }
        }
        report.Add($"[{w}x{h} {state}] Modal layering checked {checkedGraphics} HUD graphics, {violations} violations.");
        return violations;

        IEnumerable<(Graphic graphic, Canvas canvas, Rect bounds)> Layers(IEnumerable<Transform> roots)
        {
            foreach (var graphic in roots.Where(r => r && r.gameObject.activeInHierarchy)
                         .SelectMany(r => r.GetComponentsInChildren<Graphic>()).Distinct())
            {
                if (!graphic.isActiveAndEnabled || !graphic.canvas || graphic.canvasRenderer.cull ||
                    graphic.depth < 0 || graphic.color.a * graphic.canvasRenderer.GetInheritedAlpha() <= .001f ||
                    graphic is TMP_Text label && string.IsNullOrWhiteSpace(label.text)) continue;
                var canvas = graphic.canvas;
                while (!canvas.isRootCanvas && !canvas.overrideSorting)
                    canvas = canvas.transform.parent.GetComponentInParent<Canvas>();
                var bounds = Intersect(screen, ScreenBox(graphic.rectTransform, corners, CameraFor(graphic.rectTransform)));
                if (bounds.width > 0 && bounds.height > 0) yield return (graphic, canvas, bounds);
            }
        }
    }

    static int CompareDrawOrder((Graphic graphic, Canvas canvas, Rect bounds) a,
        (Graphic graphic, Canvas canvas, Rect bounds) b)
    {
        var aRoot = a.canvas.rootCanvas;
        var bRoot = b.canvas.rootCanvas;
        int order = (aRoot.renderMode == RenderMode.ScreenSpaceOverlay)
            .CompareTo(bRoot.renderMode == RenderMode.ScreenSpaceOverlay);
        if (order != 0) return order;
        order = SortingLayer.GetLayerValueFromID(a.canvas.sortingLayerID)
            .CompareTo(SortingLayer.GetLayerValueFromID(b.canvas.sortingLayerID));
        if (order != 0) return order;
        order = a.canvas.sortingOrder.CompareTo(b.canvas.sortingOrder);
        if (order != 0) return order;
        return aRoot == bRoot ? a.graphic.depth.CompareTo(b.graphic.depth) : aRoot.renderOrder.CompareTo(bRoot.renderOrder);
    }

    internal static int RunLoadingCenter(Transform scope, string text, string state, int w, int h,
        ICollection<string> report)
    {
        var label = scope.GetComponentsInChildren<TMP_Text>().FirstOrDefault(t => t.isActiveAndEnabled && t.text == text);
        if (label)
        {
            label.ForceMeshUpdate();
            var plate = (RectTransform)label.transform.parent;
            var rect = label.rectTransform;
            var camera = CameraFor(rect);
            var corners = new Vector3[4];
            Rect? glyphs = null;
            for (int i = 0; i < label.textInfo.characterCount; i++)
            {
                var character = label.textInfo.characterInfo[i];
                if (!character.isVisible || character.color.a == 0) continue;
                var glyph = ScreenGlyph(rect, character, corners, camera);
                glyphs = glyphs.HasValue ? Union(glyphs.Value, glyph) : glyph;
            }
            if (glyphs is Rect bounds)
            {
                var offset = bounds.center - ScreenBox(plate, corners, camera).center;
                if (Mathf.Abs(offset.x) <= 1f && Mathf.Abs(offset.y) <= 1f)
                {
                    report.Add($"[{w}x{h} {state}] Loading text centered, offset {offset} px.");
                    return 0;
                }
                report.Add($"[{w}x{h} {state}] Loading text is offset {offset} px from the plate center.");
                return 1;
            }
        }
        report.Add($"[{w}x{h} {state}] Expected visible loading text: {text}");
        return 1;
    }

    internal static Camera CameraFor(RectTransform rect)
    {
        var canvas = rect.GetComponentInParent<Canvas>();
        return canvas && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.rootCanvas.worldCamera : null;
    }

    static Rect ScreenBox(RectTransform rect, Vector3[] corners, Camera camera)
    {
        rect.GetWorldCorners(corners);
        return ProjectCorners(corners, camera);
    }

    internal static Rect ScreenGlyph(RectTransform rect, TMP_CharacterInfo character, Vector3[] corners, Camera camera,
        RectTransform localTo = null)
    {
        float left = 0, bottom = 0, right = 1, top = 1;
        // TMP expands character quads for distance-field sampling. Map the atlas glyph
        // rectangle through that quad so the invisible margin cannot trigger overflow.
        if (character.elementType == TMP_TextElementType.Character && character.fontAsset &&
            (character.alternativeGlyph ?? character.textElement?.glyph) is UnityEngine.TextCore.Glyph glyph)
        {
            var uvMin = character.vertex_BL.uv;
            var uvMax = character.vertex_TR.uv;
            if (uvMax.x > uvMin.x && uvMax.y > uvMin.y)
            {
                var atlas = glyph.glyphRect;
                float atlasWidth = character.fontAsset.atlasWidth, atlasHeight = character.fontAsset.atlasHeight;
                left = Mathf.InverseLerp(uvMin.x, uvMax.x, atlas.x / atlasWidth);
                right = Mathf.InverseLerp(uvMin.x, uvMax.x, (atlas.x + atlas.width) / atlasWidth);
                bottom = Mathf.InverseLerp(uvMin.y, uvMax.y, atlas.y / atlasHeight);
                top = Mathf.InverseLerp(uvMin.y, uvMax.y, (atlas.y + atlas.height) / atlasHeight);
            }
        }
        corners[0] = Point(left, bottom);
        corners[1] = Point(left, top);
        corners[2] = Point(right, top);
        corners[3] = Point(right, bottom);
        return ProjectCorners(corners, camera, localTo);

        Vector3 Point(float x, float y) => rect.TransformPoint(Vector3.Lerp(
            Vector3.Lerp(character.bottomLeft, character.bottomRight, x),
            Vector3.Lerp(character.topLeft, character.topRight, x), y));
    }

    static Rect ProjectCorners(Vector3[] corners, Camera camera, RectTransform localTo = null)
    {
        var min = Project(corners[0]);
        var max = min;
        for (int i = 1; i < corners.Length; i++)
        {
            var p = Project(corners[i]);
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);

        Vector2 Project(Vector3 point) => localTo ? (Vector2)localTo.InverseTransformPoint(point) :
            RectTransformUtility.WorldToScreenPoint(camera, point);
    }

    static Rect Union(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin),
        Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
    static Rect Intersect(Rect a, Rect b)
    {
        var rect = Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin),
            Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));
        return rect.width > 0 && rect.height > 0 ? rect : new Rect();
    }
    static bool Contains(Rect outer, Rect inner, float tolerance = .2f) =>
        inner.xMin >= outer.xMin - tolerance && inner.yMin >= outer.yMin - tolerance &&
        inner.xMax <= outer.xMax + tolerance && inner.yMax <= outer.yMax + tolerance;
}
#endif
