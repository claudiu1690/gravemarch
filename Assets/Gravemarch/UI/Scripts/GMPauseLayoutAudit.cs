#if GM_DEBUG
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static GMMenuStyle;

public sealed partial class GMPauseScreen
{
    internal int AuditTab => currentTab;
    internal bool AuditQuitOpen => dialogOpen;
    internal bool AuditSafeChoice => EventSystem.current &&
        EventSystem.current.currentSelectedGameObject == keepPlaying.gameObject;
    internal void AuditClickResume() => Click(footer[0].gameObject);
    internal void AuditClickQuit() => Click(confirmQuit.gameObject);
    internal void AuditClickRune() => Click(entries.First(item => item.rect.name == "Greater Blood Rune").rect.gameObject);

    static void Click(GameObject target) =>
        ExecuteEvents.Execute(target, new PointerEventData(EventSystem.current)
            { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);

    internal void AuditHover(int tab)
    {
        RectTransform target = tab switch
        {
            1 => entries.First(item => item.list).rect,
            3 => entries.First(item => item.rect.name == "Greater Blood Rune").rect,
            _ => entries[tab == 0 ? 2 : 1].rect
        };
        ExecuteEvents.Execute(target.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerEnterHandler);
    }

    internal void CancelAuditDialog() => CloseQuit();
    internal Transform AuditWindow => dialogOpen ? dialog : window;

    internal bool AuditFocusCleared => focused == -1 && hovered == -1 && footerFocus == -1 &&
        (!runes || !runes.isActiveAndEnabled || !runes.PausePreview) &&
        (!root.battle || root.battle.slots.All(slot => !slot || slot.transform.localScale == Vector3.one &&
            (!slot.fireFlash || slot.fireFlash.color.a == 0))) &&
        (!EventSystem.current || !EventSystem.current.currentSelectedGameObject ||
            !EventSystem.current.currentSelectedGameObject.transform.IsChildOf(window));

    internal int Audit(int width, int height, string state, ICollection<string> report) =>
        GMPauseLayoutAudit.Measure(dialogOpen ? dialog : window, dialogOpen ? Small : Large, style.Art,
            root.canvas, width, height, state, report);
}

internal static class GMPauseLayoutAudit
{
    // Like the RUNES audit, measure every rendered glyph, then compare visible line bounds
    // with the label box, painted rails, other labels and hit areas.
    internal static int Measure(RectTransform window, Vector2 size, Gravemarch.Core.RuneTabArt art, Canvas canvas,
        int width, int height, string state, ICollection<string> report)
    {
        Canvas.ForceUpdateCanvases();
        int issues = 0, count = 0;
        float scale = Mathf.Min(width / 1920f, height / 1080f);
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Rect frame = Bounds(window);
        if (!Inside(new Rect(0, 0, width, height), frame) ||
            Mathf.Abs(frame.width - size.x * scale) > 1 || Mathf.Abs(frame.height - size.y * scale) > 1)
            Fail(window.name, $"window bounds {frame} do not fit the target");

        var rails = new Dictionary<RectTransform, float> { [window] = FrameRail };
        foreach (var image in window.GetComponentsInChildren<Image>())
        {
            if (!image.enabled || image.sprite != art.plate || image.type != Image.Type.Sliced ||
                image.name == "Focus edge") continue;
            var owner = (RectTransform)image.transform.parent;
            bool navRail = owner.name == "Tab crossbar" || owner.parent.name == "Tab crossbar";
            rails[owner] = navRail ? 0 : image.pixelsPerUnitMultiplier == PanelTrimScale ? PanelRail : BarRail;
        }
        var controls = window.GetComponentsInChildren<EventTrigger>().Select(c => (RectTransform)c.transform)
            .Concat(window.GetComponentsInChildren<GMMenuHover>().Select(c => (RectTransform)c.transform))
            .Concat(window.GetComponentsInChildren<Button>().Select(c => (RectTransform)c.transform))
            .Distinct().Select(rect => (rect, bounds: Clipped(rect, Bounds(rect)))).ToArray();
        for (int i = 0; i < controls.Length; i++)
        {
            var (rect, bounds) = controls[i];
            if (bounds.width <= 0 || bounds.height <= 0) continue;
            if (!Inside(frame, bounds)) Fail(rect.name, "control extends outside the window");
            for (int j = i + 1; j < controls.Length; j++)
            {
                var (other, otherBounds) = controls[j];
                if (rect.IsChildOf(other) || other.IsChildOf(rect)) continue;
                var overlap = Rect.MinMaxRect(Mathf.Max(bounds.xMin, otherBounds.xMin), Mathf.Max(bounds.yMin, otherBounds.yMin),
                    Mathf.Min(bounds.xMax, otherBounds.xMax), Mathf.Min(bounds.yMax, otherBounds.yMax));
                if (overlap.width > .25f && overlap.height > .25f) Fail(rect.name, "overlaps control " + other.name);
            }
        }
        var lines = new List<(TMP_Text label, Rect bounds)>();
        foreach (var text in window.GetComponentsInChildren<TMP_Text>())
        {
            if (!text.enabled || text.color.a <= 0 || string.IsNullOrWhiteSpace(text.text)) continue;
            count++;
            text.ForceMeshUpdate();
            if (text.isTextOverflowing || text.isTextTruncated || text.fontSize < CaptionSize - .01f)
                Fail(text.name, $"TMP overflow, truncation or text smaller than {CaptionSize}");
            var box = Bounds(text.rectTransform);
            bool outside = false;
            var visible = new Dictionary<int, Rect>();
            for (int i = 0; i < text.textInfo.characterCount; i++)
            {
                var glyph = text.textInfo.characterInfo[i];
                if (!glyph.isVisible || glyph.color.a == 0) continue;
                var ink = Bounds(text.rectTransform, glyph.bottomLeft, glyph.topRight);
                outside |= !Inside(box, ink, 1);
                ink = Clipped(text.rectTransform, ink);
                if (ink.width <= 0 || ink.height <= 0) continue;
                visible[glyph.lineNumber] = visible.TryGetValue(glyph.lineNumber, out var line) ? Union(line, ink) : ink;
            }
            if (outside) Fail(text.name, $"rendered text overflows its box {box}");
            if (visible.Count == 0 && !text.GetComponentInParent<RectMask2D>())
                Fail(text.name, "non-empty text rendered no visible lines");
            foreach (var (line, bounds) in visible)
            {
                var parent = (RectTransform)text.transform.parent;
                if (parent.parent && parent.parent.GetComponent<RectMask2D>())
                    parent = (RectTransform)parent.parent.parent;
                if (!Inside(Padded(parent, Bounds(parent)), bounds))
                    Fail(text.name, $"line {line + 1} {bounds} breaks the {TextPadding * scale:0.##} px inset of {parent.name}");
                foreach (var rail in rails)
                    if (rail.Key != parent && text.transform.IsChildOf(rail.Key) && !Inside(Padded(rail.Key, Bounds(rail.Key)), bounds))
                        Fail(text.name, $"line {line + 1} {bounds} crosses the padded rail of {rail.Key.name}");
                lines.Add((text, bounds));
            }
        }

        var labelPairs = new HashSet<(TMP_Text, TMP_Text)>();
        var coverPairs = new HashSet<(TMP_Text, RectTransform)>();
        for (int i = 0; i < lines.Count; i++)
        {
            var (label, bounds) = lines[i];
            for (int j = i + 1; j < lines.Count; j++)
                if (label != lines[j].label && bounds.Overlaps(lines[j].bounds) && labelPairs.Add((label, lines[j].label)))
                    Fail(label.name, "overlaps text " + lines[j].label.name);
            foreach (var (rect, control) in controls)
                if (!label.transform.IsChildOf(rect) && bounds.Overlaps(control) && coverPairs.Add((label, rect)))
                    Fail(label.name, "overlaps control " + rect.name);
            foreach (var rail in rails.Keys)
                if (!label.transform.IsChildOf(rail) && bounds.Overlaps(Clipped(rail, Bounds(rail))) &&
                    coverPairs.Add((label, rail)))
                    Fail(label.name, "overlaps plate " + rail.name);
        }
        if (count == 0) Fail(window.name, "no visible TMP labels were audited");
        report.Add($"[{width}x{height} {state}] {count} TMP labels checked, {issues} violations.");
        return issues;

        void Fail(string name, string reason) { issues++; report.Add($"[{width}x{height} {state}] {name}: {reason}"); }
        Rect Padded(RectTransform owner, Rect rect)
        {
            float pad = (TextPadding + (rails.TryGetValue(owner, out float rail) ? rail : 0)) * scale;
            return Rect.MinMaxRect(rect.xMin + pad, rect.yMin + pad, rect.xMax - pad, rect.yMax - pad);
        }
        Rect Bounds(RectTransform rect, Vector3? min = null, Vector3? max = null)
        {
            var a = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(min ?? (Vector3)rect.rect.min));
            var b = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(max ?? (Vector3)rect.rect.max));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }
        Rect Clipped(RectTransform rect, Rect bounds)
        {
            for (var parent = rect.parent; parent && parent != window; parent = parent.parent)
            {
                if (!parent.TryGetComponent<RectMask2D>(out var mask) || !mask.enabled) continue;
                var clip = Bounds((RectTransform)parent);
                bounds = Rect.MinMaxRect(Mathf.Max(bounds.xMin, clip.xMin), Mathf.Max(bounds.yMin, clip.yMin),
                    Mathf.Min(bounds.xMax, clip.xMax), Mathf.Min(bounds.yMax, clip.yMax));
                if (bounds.width <= 0 || bounds.height <= 0) return default;
            }
            return bounds;
        }
        static Rect Union(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin),
            Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
        static bool Inside(Rect outer, Rect inner, float tolerance = .25f) =>
            inner.xMin >= outer.xMin - tolerance && inner.yMin >= outer.yMin - tolerance &&
            inner.xMax <= outer.xMax + tolerance && inner.yMax <= outer.yMax + tolerance;
    }
}
#endif
