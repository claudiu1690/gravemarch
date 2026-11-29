using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Spoils card and shared stat comparison rows. Gear publishes both values in a comparison.
public class GMItemCard : MonoBehaviour
{
    public GMCloth cloth;
    public Image frame, frameShadow, glow, crown, plateBack, plateFrame, icon, divider, relicBox, newStamp, betterMark;
    public Image view;                                   // round 21: the item's render (or its icon when it has no model)
    public Image[] pips = new Image[4];
    public TMP_Text nameLabel, subLabel, typeLabel, relicCaption, relicText, newLabel;
    public TMP_Text[] labels = new TMP_Text[5], values = new TMP_Text[5];
    public Image[] arrows = new Image[5];
    public Sprite[] frames = new Sprite[3], shadows = new Sprite[3];
    public float[] mults = new float[3];
    public Vector4[] offsets = new Vector4[3];
    public float cardHeight = 960f, rowHeight = 54f;
    public CanvasGroup group;

    public GMGearItem Item { get; protected set; }
    static readonly Regex Num = new Regex(@"\d+(\.\d+)?");
    static Color C(int rgb, float a = 1f) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a); }
    static Color A(Color c, float a) { return new Color(c.r, c.g, c.b, a); }

    protected static void TL(RectTransform r, float x, float y, float w, float h)
    {
        if (!r) return;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h);
    }

    public void Set(GMGearItem g, GMGearItem compare = null, List<GMStatLine> overrideLines = null, int overrideRarity = -1)
    {
        Item = g;
        gameObject.SetActive(g != null);
        if (g == null) return;
        if (group) group.alpha = 1f;   // never faded (owner, round 21)
        int r = overrideRarity >= 0 ? overrideRarity : g.rarity;
        var accent = GMUIStyle.Parchment;
        if (cloth) cloth.Set(C(0x714B2D), C(0x2A1A0C), C(0x160D07), accent, .85f);
        int shape = GMGear.FrameShape(r);
        if (frame)
        {
            frame.sprite = frames[shape]; frame.pixelsPerUnitMultiplier = mults[shape];
            var o = offsets[shape];
            frame.rectTransform.offsetMin = new Vector2(-o.x, -o.y); frame.rectTransform.offsetMax = new Vector2(o.z, o.w);
            frame.color = GMGear.RarityColor(r);
            if (frameShadow)
            {
                frameShadow.sprite = shadows[shape]; frameShadow.pixelsPerUnitMultiplier = mults[shape];
                frameShadow.rectTransform.offsetMin = frame.rectTransform.offsetMin + new Vector2(0, -10); frameShadow.rectTransform.offsetMax = frame.rectTransform.offsetMax + new Vector2(0, -10);
                frameShadow.color = new Color(0.02f, 0.012f, 0.04f, 0.85f);
            }
        }
        if (glow) { glow.gameObject.SetActive(r >= 2); glow.color = A(GMGear.RarityColor(r), .32f); }
        if (crown) crown.gameObject.SetActive(r == 3);

        // the item itself: its render at this rarity, else its icon
        var render = GMGear.Render(g, r);
        if (view) { view.sprite = render; view.enabled = render != null; view.preserveAspect = true; }
        if (icon) { icon.gameObject.SetActive(render == null); icon.sprite = GMGear.Icon(g); icon.color = g.icon != null ? Color.white : accent; }
        if (plateBack) plateBack.gameObject.SetActive(render == null);
        if (plateFrame) { plateFrame.gameObject.SetActive(render == null); plateFrame.color = GMGear.RarityColor(r); }

        if (nameLabel) { nameLabel.text = g.name; nameLabel.color = GMGear.RarityColor(r); }
        if (subLabel) subLabel.text = GMGear.TypeWords(g) + ", " + GMGear.RarityName(r) + (g.hasDomain ? ", " + GMUIStyle.DomainName(g.domain) : "");
        float y = 404f + 46f;
        string detail = GMGear.TypeDetail(g);
        if (typeLabel)
        {
            typeLabel.gameObject.SetActive(detail.Length > 0);
            if (detail.Length > 0) { typeLabel.text = detail; TL(typeLabel.rectTransform, 40, y, 510, 76); y += 80f; }
        }
        for (int i = 0; i < pips.Length; i++)
            if (pips[i]) { pips[i].color = i <= r ? GMGear.RarityColor(r) : C(0x0E0804, 0.85f); TL(pips[i].rectTransform, 295 - 68 + i * 34 + 3, y + 4, 28, 28); }
        y += 40f;
        if (divider) { divider.color = A(accent, 0.75f); TL(divider.rectTransform, 95, y, 400, 22); }
        y += 30f;
        if (newStamp) newStamp.gameObject.SetActive(g.isNew);
        if (betterMark) betterMark.gameObject.SetActive(g.better && compare == null);
        int n = Lines(overrideLines ?? g.lines, compare, y);
        bool rel = g.relic && g.signature.Length > 0;
        if (relicBox)
        {
            relicBox.gameObject.SetActive(rel);
            if (rel)
            {
                // the relic box sits right under the lines and takes the rest of the card, so the sentence is never cut
                float ry = y + n * rowHeight + 14f, h = cardHeight - 34f - ry;
                TL(relicBox.rectTransform, 30, ry, 530, h);
                if (relicText) { relicText.text = g.signature; relicText.rectTransform.sizeDelta = new Vector2(490f, h - 56f); }
            }
        }
    }

    protected float RowsHeight { get; private set; }

    protected int Lines(List<GMStatLine> mine, GMGearItem compare, float top)
    {
        var rows = new List<(string label, string value, int dir)>();
        // Core's own comparison (GameState.GearCompare: label, now = the worn piece's value, next = this piece's) when it has one
        List<StatRow> core = null;
        if (compare != null && compare.id != Item?.id && GameState.GearCompare != null && Item != null && Item.id.Length > 0)
        {
            try { core = GameState.GearCompare(Item.id); } catch { core = null; }
        }
        if (core != null && core.Count > 0)
        {
            foreach (var c in core)
            {
                if (c.now == c.next) rows.Add((c.label, c.next, 0));
                else if (string.IsNullOrEmpty(c.now)) rows.Add((c.label, "<color=#58E0A0>" + c.next + "</color>", 1));
                else if (string.IsNullOrEmpty(c.next)) rows.Add((c.label, "<color=#B9A88C>" + c.now + "</color>  →  <color=#E8B783>none</color>", -1));
                else { int dir = Better(c.next, c.now); rows.Add((c.label, "<color=#B9A88C>" + c.now + "</color>  →  <color=" + (dir >= 0 ? "#58E0A0" : "#E8B783") + ">" + c.next + "</color>", dir)); }
            }
        }
        else
        {
            var used = new HashSet<string>();
            foreach (var l in mine)
            {
                if (compare == null) { rows.Add((l.label, l.now, 0)); continue; }
                var o = compare.lines.Find(x => x.label == l.label);
                used.Add(l.label);
                if (o == null) rows.Add((l.label, "<color=#58E0A0>" + l.now + "</color>", 1));
                else if (o.now == l.now) rows.Add((l.label, l.now, 0));
                else
                {
                    int dir = Better(l.now, o.now);
                    rows.Add((l.label, "<color=#B9A88C>" + o.now + "</color>  →  <color=" + (dir >= 0 ? "#58E0A0" : "#E8B783") + ">" + l.now + "</color>", dir));
                }
            }
            if (compare != null)
                foreach (var o in compare.lines)
                    if (!used.Contains(o.label)) rows.Add((o.label, "<color=#B9A88C>" + o.now + "</color>  →  <color=#E8B783>none</color>", -1));
        }
        // Comparisons can add lost attributes from the worn piece to the item's own rows.
        bool flexible = this is GMItemTip;
        if (flexible && rows.Count > labels.Length)
        {
            int old = labels.Length;
            System.Array.Resize(ref labels, rows.Count); System.Array.Resize(ref values, rows.Count); System.Array.Resize(ref arrows, rows.Count);
            for (int i = old; i < rows.Count; i++)
            {
                labels[i] = Instantiate(labels[0], transform);
                values[i] = Instantiate(values[0], transform);
                arrows[i] = Instantiate(arrows[0], transform);
            }
        }
        RowsHeight = 0;
        for (int i = 0; i < labels.Length; i++)
        {
            bool on = i < rows.Count;
            float ry = top + RowsHeight, height = rowHeight;
            if (on && flexible)
                height = Mathf.Max(height, labels[i].GetPreferredValues(rows[i].label, 245, Mathf.Infinity).y + 4,
                    values[i].GetPreferredValues(rows[i].value, 235, Mathf.Infinity).y + 4);
            if (on) RowsHeight += height;
            if (labels[i]) { labels[i].gameObject.SetActive(on); if (on) { labels[i].text = rows[i].label; TL(labels[i].rectTransform, 30, ry, 245, height); } }
            if (values[i]) { values[i].gameObject.SetActive(on); if (on) { values[i].text = rows[i].value; TL(values[i].rectTransform, 278, ry, 235, height); } }
            if (arrows[i])
            {
                bool show = on && rows[i].dir != 0;
                arrows[i].gameObject.SetActive(show);
                if (show)
                {
                    arrows[i].color = rows[i].dir > 0 ? GMUIStyle.Green : C(0xE8B783);
                    // Rotate around the centre. A top-left pivot swung the down arrow into the value.
                    var arrow = arrows[i].rectTransform;
                    arrow.anchorMin = arrow.anchorMax = Vector2.up;
                    arrow.pivot = new Vector2(.5f, .5f);
                    arrow.sizeDelta = new Vector2(30, 30);
                    arrow.anchoredPosition = new Vector2(542, -(ry + height * .5f));
                    arrow.localRotation = Quaternion.Euler(0, 0, rows[i].dir > 0 ? 90f : -90f);
                }
            }
        }
        return Mathf.Min(rows.Count, labels.Length);
    }

    /// +1 when 'now' is the bigger number (also for "less" lines: more less is better), -1 when smaller.
    static int Better(string now, string old)
    {
        var a = Num.Match(now ?? ""); var b = Num.Match(old ?? "");
        if (!a.Success || !b.Success) return 0;
        float x = float.Parse(a.Value, System.Globalization.CultureInfo.InvariantCulture), y = float.Parse(b.Value, System.Globalization.CultureInfo.InvariantCulture);
        return x > y ? 1 : x < y ? -1 : 0;
    }
}
