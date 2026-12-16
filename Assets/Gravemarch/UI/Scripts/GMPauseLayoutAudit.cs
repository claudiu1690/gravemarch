#if GM_DEBUG || DEVELOPMENT_BUILD || (DEBUG && !UNITY_EDITOR && !GM_SANDBOX)
using System;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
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
    internal void AuditClickRune() => Click(entries.First(item => item.rect.name == RuneBook.Find("redpact").Name).rect.gameObject);

    static void Click(GameObject target) =>
        ExecuteEvents.Execute(target, new PointerEventData(EventSystem.current)
            { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);

    internal void AuditHover(int tab)
    {
        RectTransform target = tab switch
        {
            1 => (entries.FirstOrDefault(item => item.list) ?? entries[1]).rect,
            2 => entries[(focused + 1) % entries.Count].rect,
            3 => entries.First(item => item.rect.name == RuneBook.Find("redpact").Name).rect,
            _ => entries[Mathf.Min(tab == 0 ? 2 : 1, entries.Count - 1)].rect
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
        GMPauseLayoutAudit.Measure(dialogOpen ? dialog : window, dialogOpen ? Small : BuildWindowSize, style.Art,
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

        foreach (var bar in window.GetComponentsInChildren<RectTransform>().Where(rect => rect.name == "Life bar"))
        {
            var inside = bar.Find("Inner rect") as RectTransform;
            var fill = inside ? inside.Find("Current life") as RectTransform : null;
            if (!fill) { Fail(bar.name, "missing inner rectangle or life fill"); continue; }
            var opening = Bounds(inside);
            var painted = Bounds(fill);
            if (Mathf.Abs(opening.xMin - painted.xMin) > 1 || Mathf.Abs(opening.yMin - painted.yMin) > 1 ||
                Mathf.Abs(opening.yMax - painted.yMax) > 1 || !Inside(opening, painted, 1) ||
                Mathf.Approximately(fill.anchorMax.x, 1) && Mathf.Abs(opening.xMax - painted.xMax) > 1)
                Fail(bar.name, "life fill does not meet the inner frame");

        }

        var rails = new HashSet<RectTransform> { window };
        foreach (var image in window.GetComponentsInChildren<Image>())
        {
            if (!image.enabled || image.sprite != art.plate || image.type != Image.Type.Sliced ||
                image.name == "Focus edge") continue;
            rails.Add((RectTransform)image.transform.parent);
        }
        var controls = window.GetComponentsInChildren<EventTrigger>().Where(c => c.isActiveAndEnabled)
            .Select(c => (RectTransform)c.transform)
            .Concat(window.GetComponentsInChildren<GMMenuHover>().Where(c => c.isActiveAndEnabled)
                .Select(c => (RectTransform)c.transform))
            .Concat(window.GetComponentsInChildren<Selectable>().Where(UILayoutAudit.IsControl)
                .Select(c => (RectTransform)c.transform))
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
        var banners = window.GetComponentsInChildren<GMDomainBanner>();
        var corners = new Vector3[4];
        foreach (var text in window.GetComponentsInChildren<TMP_Text>())
        {
            if (!text.isActiveAndEnabled || text.color.a * text.canvasRenderer.GetInheritedAlpha() <= .001f ||
                text.canvasRenderer.cull || string.IsNullOrWhiteSpace(text.text)) continue;
            count++;
            text.ForceMeshUpdate();
            if (text.isTextOverflowing || text.isTextTruncated || text.fontSize < 16 - .01f)
                Fail(text.name, $"TMP overflow, truncation or text smaller than 16");
            var box = Bounds(text.rectTransform);
            var banner = text.GetComponentInParent<GMDomainBanner>();
            bool outside = false;
            bool offCloth = false;
            var visible = new Dictionary<int, Rect>();
            for (int i = 0; i < text.textInfo.characterCount; i++)
            {
                var glyph = text.textInfo.characterInfo[i];
                if (!glyph.isVisible || glyph.color.a == 0) continue;
                var ink = UILayoutAudit.ScreenGlyph(text.rectTransform, glyph, corners, camera);
                if (banner)
                {
                    var local = UILayoutAudit.ScreenGlyph(text.rectTransform, glyph, corners, camera, text.rectTransform);
                    outside |= !Inside(text.rectTransform.rect, local, 1);
                    offCloth |= !Inside(GMDomainBanner.ClothTextArea,
                        UILayoutAudit.ScreenGlyph(text.rectTransform, glyph, corners, camera, banner.Cloth));
                }
                else outside |= !Inside(box, ink, 1);
                ink = Clipped(text.rectTransform, ink);
                if (ink.width <= 0 || ink.height <= 0) continue;
                visible[glyph.lineNumber] = visible.TryGetValue(glyph.lineNumber, out var line) ? Union(line, ink) : ink;
            }
            if (outside) Fail(text.name, $"rendered text overflows its box {box}");
            if (offCloth) Fail(text.name, $"rendered text crosses the cloth of {banner.name}");
            if (visible.Count == 0 && !text.GetComponentInParent<RectMask2D>())
                Fail(text.name, "non-empty text rendered no visible lines");
            foreach (var (line, bounds) in visible)
            {
                var parent = (RectTransform)text.transform.parent;
                if (parent.parent && parent.parent.GetComponent<RectMask2D>())
                    parent = (RectTransform)parent.parent.parent;
                if (!banner && !Inside(Padded(parent, Bounds(parent)), bounds))
                    Fail(text.name, $"line {line + 1} {bounds} breaks the readable inset of {parent.name}");
                foreach (var rail in rails)
                    if (rail != parent && text.transform.IsChildOf(rail) && !Inside(Padded(rail, Bounds(rail)), bounds))
                        Fail(text.name, $"line {line + 1} {bounds} crosses the readable rail of {rail.name}");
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
            foreach (var rail in rails)
                if (!label.transform.IsChildOf(rail) && bounds.Overlaps(Clipped(rail, Bounds(rail))) &&
                    coverPairs.Add((label, rail)))
                    Fail(label.name, "overlaps plate " + rail.name);
        }
        bool domainState = state is "domains" or "domains_empty" or "domains_hover" or
            "pause_domains" or "pause_domain_ledger" or "march_domains_zero" or "march_domains_partial" or "march_domains_full";
        if (domainState)
        {
            bool labelsFit = banners.Length == Domains.Length && banners.All(banner =>
            {
                var names = banner.GetComponentsInChildren<TMP_Text>().Where(label => label.name == "Domain bonus name").ToArray();
                return names.Length == 3 && names.All(label => label.fontSize >= 16 && label.textInfo.lineCount is 1 or 2);
            });
            if (!labelsFit) Fail(window.name, "expected four banners with three legible bonus names each");
            if (banners.Count(banner => banner.IsHighlighted) != 1)
                Fail(window.name, "expected one highlighted banner");
            bool matchingState = state switch
            {
                "march_domains_zero" or "domains_empty" => banners.All(banner => banner.Points == 0 && banner.EarnedRank == 0),
                "march_domains_partial" => banners.Any(banner => banner.Points is > 0 and < 9),
                "march_domains_full" => banners.All(banner => banner.Points >= 9 && banner.EarnedRank == 9),
                _ => true
            };
            if (!matchingState) Fail(window.name, "banner totals and earned ranks do not match the capture state");
        }
        if (count == 0) Fail(window.name, "no visible TMP labels were audited");
        report.Add($"[{width}x{height} {state}] {count} TMP labels checked, {issues} violations.");
        return issues;

        void Fail(string name, string reason)
        {
            issues++;
            report.Add($"[{width}x{height} {state}] {name.Replace("\r", "").Replace("\n", " / ")}: {reason}");
        }
        Rect Padded(RectTransform owner, Rect rect) =>
            UILayoutAudit.ReadableBox(owner, rect, TextPadding * scale, scale, rails.Contains(owner));
        Rect Bounds(RectTransform rect)
        {
            Vector3 low = rect.rect.min;
            Vector3 high = rect.rect.max;
            var a = Project(low);
            var b = Project(high);
            var c = Project(new Vector3(low.x, high.y, low.z));
            var d = Project(new Vector3(high.x, low.y, high.z));
            var lower = Vector2.Min(Vector2.Min(a, b), Vector2.Min(c, d));
            var upper = Vector2.Max(Vector2.Max(a, b), Vector2.Max(c, d));
            return Rect.MinMaxRect(lower.x, lower.y, upper.x, upper.y);

            Vector2 Project(Vector3 point) => RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(point));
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
