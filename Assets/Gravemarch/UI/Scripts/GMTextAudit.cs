#if GM_DEBUG || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

/// The text checks the -deedsaudit, -charselaudit and -rewardaudit runners share (A7, after the lead's A6 check: the
/// old checks flagged hundreds of labels that fit). Each label is measured from its drawn glyphs against its own box,
/// in the screen's own reference space (1920 x 1080, y down):
///  - type under 24 px;
///  - glyphs that run past the box's sides (2 px slack), or a wrapped text taller than its box by more than half a
///    line (TMP's line padding is not counted: a single line in a box a little shorter than its line height fits);
///  - text cut short by a Truncate or Ellipsis box;
///  - two labels whose glyphs overlap (2 px slack on each side);
///  - glyphs outside the screen (the canvas, not the OS window);
///  - words the game never shows.
internal static class GMTextAudit
{
    /// Words the game never shows (owner rules): Fork, pays, line, setup (C4: the word is Loadout), rank teasers, arrows,
    /// the cut "first battle" promise. Matched against each visible label's drawn text only (GetParsedText), never node
    /// names, cell keys, ids or logs, so "setup.rimebound" keys and the Setups code names cannot trip it.
    internal static readonly Regex Forbidden = new(@"\b(?:forks?|pays?|lines?|setups?|at rank|empty socket|first battle|no domain)\b|→|…",
        RegexOptions.IgnoreCase);

    /// Checks every active label under screen; adds one report row per finding and returns the count.
    internal static int Check(RectTransform screen, string state, List<string> report, Regex forbidden = null)
    {
        Canvas.ForceUpdateCanvases();
        forbidden ??= Forbidden;
        int failed = 0;
        var space = screen.rect;
        var whole = new Rect(0, 0, space.width, space.height);
        var boxes = new List<(string text, Rect box)>();
        foreach (var label in screen.GetComponentsInChildren<TMP_Text>(false))
        {
            if (!label.isActiveAndEnabled || string.IsNullOrWhiteSpace(label.text) || label.alpha <= .01f) continue;
            label.ForceMeshUpdate();
            string plain = label.GetParsedText();
            if (label.fontSize < 24 - .01f) Fail($"is {label.fontSize:0} px (under 24)");
            if (label.overflowMode is TextOverflowModes.Ellipsis or TextOverflowModes.Truncate && label.isTextTruncated)
                Fail("is cut short");
            var rect = label.rectTransform.rect;
            var bounds = label.textBounds;
            if (bounds.size.x > 0)
            {
                if (bounds.min.x < rect.xMin - 2 || bounds.max.x > rect.xMax + 2) Fail("runs past its box's sides");
                if (label.textInfo.lineCount > 1 && bounds.size.y > rect.height + label.fontSize * .5f) Fail("runs past its box's foot");
                var box = Box(screen, label.rectTransform, LineBox(label, bounds));
                boxes.Add((plain, box));
                if (box.xMin < whole.xMin || box.yMin < whole.yMin || box.xMax > whole.xMax || box.yMax > whole.yMax)
                    Fail("sits off the screen");
            }
            if (forbidden.IsMatch(plain)) Fail("uses a word the game never shows");

            void Fail(string why)
            {
                failed++;
                report.Add($"{state}: \"{plain}\" {why}");
            }
        }
        for (int i = 0; i < boxes.Count; i++)
            for (int j = i + 1; j < boxes.Count; j++)
                if (boxes[i].box.Overlaps(boxes[j].box))
                {
                    failed++;
                    report.Add($"{state}: \"{boxes[i].text}\" overlaps \"{boxes[j].text}\"");
                }
        return failed;
    }

    /// The glyphs' box held to the lines' own ascender and descender: a display font's swashes that reach past its line
    /// (Pirata's capitals) are not a layout collision.
    static Bounds LineBox(TMP_Text label, Bounds bounds)
    {
        var info = label.textInfo;
        if (info == null || info.lineCount == 0) return bounds;
        float top = info.lineInfo[0].ascender, foot = info.lineInfo[info.lineCount - 1].descender;
        if (top <= foot) return bounds;
        float yMax = Mathf.Min(bounds.max.y, top), yMin = Mathf.Max(bounds.min.y, foot);
        if (yMax <= yMin) return bounds;
        var held = new Bounds();
        held.SetMinMax(new Vector3(bounds.min.x, yMin, bounds.min.z), new Vector3(bounds.max.x, yMax, bounds.max.z));
        return held;
    }

    /// The glyphs' box in the screen's space (top-left origin, y down), 2 px smaller on each side.
    static Rect Box(RectTransform screen, RectTransform label, Bounds bounds)
    {
        Vector2 a = Reference(screen, label.TransformPoint(bounds.min)), b = Reference(screen, label.TransformPoint(bounds.max));
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x) + 2, Mathf.Min(a.y, b.y) + 2, Mathf.Max(a.x, b.x) - 2, Mathf.Max(a.y, b.y) - 2);
    }

    static Vector2 Reference(RectTransform screen, Vector3 world)
    {
        var local = screen.InverseTransformPoint(world);
        var space = screen.rect;
        return new Vector2(local.x - space.xMin, space.yMax - local.y);
    }
}
#endif
