using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using static GMMenuStyle;
using Art = GMDeedsArt.Art;

/// Deeds + Setups A7 (18 Dec): the march-end result's Deeds block (pieces_b.png bottom, pieces.py result "b"), only on
/// the march's last result (GMMarchMap.ShowResult), never on a battle's. DEEDS THIS MARCH: the march's Deeds in two
/// columns of rows (seal + sentence). Under them NEW SETUPS (the setups this march opened, each on its pennant with what
/// it puts in hand) and NEXT SETUP (the first setup still shut and how to open it, its badge dimmed under a lock).
internal static class GMDeedsReport
{
    internal const float Width = 1280;
    const float RowTop = 40, RowHeight = 64, RowStep = 72, ColumnStep = 648, ColumnWidth = 632, EntryHeight = 72, EntryStep = 80;
    const int RowsPerColumn = 3;
    static readonly Color RowFill = GMDeedsScreen.Hex("#1b2026"), LockedCloth = GMDeedsScreen.Hex("#403a52"),
        GoldInk = GMDeedsScreen.Hex("#F2C25A"), ParchmentInk = GMDeedsScreen.Hex("#F1E3C2"), MutedInk = GMDeedsScreen.Hex("#BDB7AA"),
        BronzeInk = GMDeedsScreen.Hex("#B98C58");

    static int RowCount(GMDeedsNews news) => Mathf.Min(news.deeds.Count, RowsPerColumn * 2);
    static int RowLines(GMDeedsNews news) => Mathf.Max(1, Mathf.CeilToInt(RowCount(news) / 2f));
    static float SetupsTop(GMDeedsNews news) => RowTop + RowLines(news) * RowStep + 12;
    static int Entries(GMDeedsNews news) => Mathf.Clamp(news.opened.Count, 1, 2);

    /// The block's height for this news (rows, then the setup pennants).
    internal static float Height(GMDeedsNews news) => SetupsTop(news) + 36 + Entries(news) * EntryStep - 8;

    /// Builds the block with its top-left at (x, y) in parent (1920 x 1080 space). Nothing when the march did no Deed.
    internal static RectTransform Build(Transform parent, float x, float y, GMDeedsNews news, GMMenuStyle style)
    {
        if (news == null || !news.Any) return null;
        var block = Node(parent, "Deeds this march", x, y, Width, Height(news));
        Caption(block, style, "DEEDS THIS MARCH", 0, 0, Width, GoldInk);

        var rows = news.deeds.Where(d => news.Opens(d) != null).Concat(news.deeds.Where(d => news.Opens(d) == null)).ToList();
        int shown = RowCount(news), lines = RowLines(news);
        bool more = rows.Count > shown;
        for (int i = 0; i < shown; i++)
        {
            float rx = i < lines ? 0 : ColumnStep, ry = RowTop + (i % lines) * RowStep;
            if (more && i == shown - 1)
            {
                var rest = GMDeedsScreen.Block(block, "More Deeds", rx, ry, ColumnWidth, RowHeight, RowFill);
                Label(rest, style, $"And {rows.Count - shown + 1} more. See them all in DEEDS.", 68, 0, 556, RowHeight, 24, MutedInk, wrap: true);
                break;
            }
            Row(block, style, rows[i], rx, ry);
        }

        float top = SetupsTop(news);
        var next = news.NextSetup();
        if (news.opened.Count > 0)
        {
            Caption(block, style, "NEW LOADOUTS", 0, top, ColumnWidth, GoldInk);
            for (int i = 0; i < Mathf.Min(2, news.opened.Count); i++)
            {
                var setup = news.opened[i].setup;
                Entry(block, style, news.hero, setup, 0, top + 36 + i * EntryStep, false, GMDeedsNews.Holds(news.hero, setup));
            }
        }
        if (next != null)
        {
            float nx = news.opened.Count > 0 ? ColumnStep : 0;
            Caption(block, style, "NEXT LOADOUT", nx, top, ColumnWidth, BronzeInk);
            Entry(block, style, news.hero, next, nx, top + 36, true, GMDeedsNews.ShortLock(next));
        }
        return block;
    }

    /// One Deed row: its lit seal in its Domain colour and its sentence.
    static void Row(Transform parent, GMMenuStyle style, DeedDef deed, float x, float y)
    {
        var row = GMDeedsScreen.Block(parent, deed.Id, x, y, ColumnWidth, RowHeight, RowFill);
        GMDeedsScreen.Seal(row, 32, RowHeight / 2, 48, GMDeedsNews.WardOf(deed), GMDeedsScreen.SealState.Lit);
        Label(row, style, deed.Sentence, 68, 0, 556, RowHeight, 24, ParchmentInk, wrap: true);
    }

    /// A setup on its pennant (its Domain's cloth; a shut one in the locked colour, its badge dimmed under a lock), its
    /// name, and beside it one short line.
    static void Entry(Transform parent, GMMenuStyle style, string hero, SetupDef setup, float x, float y, bool locked, string sub)
    {
        var ward = setup.HasDomain ? GMDeedsScreen.WardOf(setup.Domain) : GMDeedsScreen.Ward.None;
        var colours = GMDeedsScreen.Colours(ward);
        var pennant = GMDeedsScreen.Img(parent, Art.Pennant, x, y, 320, EntryHeight, locked ? LockedCloth : colours.cloth,
            scale: EntryHeight / 512f);
        pennant.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = true;
        GMDeedsScreen.Grain(pennant.transform, 0, 0, 320, EntryHeight);
        GMDeedsScreen.Badge(parent, GMDeedsScreen.SetupIcon(hero, setup), x + 14, y + 8, 56, colours.seal, locked);
        if (locked) GMDeedsScreen.Img(parent, Art.Lock, x + 50, y + 44, 24, 24, MutedInk);
        var name = Label(parent, style, setup.Name, x + 82, y, 226, EntryHeight, 36, locked ? MutedInk : ParchmentInk, heading: true);
        GMDeedsScreen.FitHeading(name, 24);
        if (!string.IsNullOrEmpty(sub))
            Label(parent, style, sub, x + 340, y, 290, EntryHeight, 24, locked ? MutedInk : ParchmentInk, wrap: true);
    }

    static void Caption(Transform parent, GMMenuStyle style, string text, float x, float y, float w, Color ink)
    {
        var label = Label(parent, style, text, x, y, w, 28, 24, ink);
        label.characterSpacing = 2;
        float textWidth = Mathf.Ceil(label.GetPreferredValues(text).x) + 14;
        label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, textWidth);
        GMDeedsScreen.Img(parent, Art.Pip, x + textWidth + 2, y + 9, 10, 10, ink);
        GMDeedsScreen.Img(parent, Art.Line, x + textWidth + 22, y + 7, Mathf.Max(20, w - textWidth - 22), 14,
            WithAlpha(ink, .85f), scale: .22f);
    }

    static TMP_Text Label(Transform parent, GMMenuStyle style, string text, float x, float y, float w, float h, float size,
        Color ink, bool heading = false, bool wrap = false)
    {
        var label = style.Label(parent, text, x, y, w, h, size, ink, heading: heading);
        label.enableAutoSizing = false;
        label.fontSize = label.fontSizeMax = Mathf.Max(24, size);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Overflow;
        return label;
    }
}
