using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI (round 19, round 21): one piece of gear as a card, the same language as the level-up cards: the Domain's
/// cloth, the rarity frame (Worn: plain plate; Tempered: star corners; Lordly: studded hooks in ember gold; Ancient: that
/// frame with the crown and the crimson fire), a render of the item itself (round 21, owner: "we need to see the actual
/// item"), the name, what it is in words ("Axe, one-handed, Lordly, Hex"), the weapon type's line, rarity pips, the lines,
/// and a boxed relic line. Compared with another piece every line shows the change ("+6% -> +9%") with an arrow and a colour.
/// Card 590 x 960; everything under the name is laid out here, so a card without a type line or a relic has no gaps.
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

    public GMGearItem Item { get; private set; }
    static readonly Regex Num = new Regex(@"\d+(\.\d+)?");
    static Color C(int rgb, float a = 1f) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a); }
    static Color A(Color c, float a) { return new Color(c.r, c.g, c.b, a); }

    static void TL(RectTransform r, float x, float y, float w, float h)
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
        bool neutral = !g.hasDomain;
        var accent = neutral ? GMUIStyle.NeutralAccent : GMUIStyle.DomainColor(g.domain);
        if (cloth) cloth.Set(GMUIStyle.CardLit(g.domain, neutral), GMUIStyle.CardBody(g.domain, neutral), GMUIStyle.CardEdge(g.domain, neutral), accent, r >= 2 ? 1f : 0.85f);
        int shape = Mathf.Clamp(r, 0, 2);
        if (frame)
        {
            frame.sprite = frames[shape]; frame.pixelsPerUnitMultiplier = mults[shape];
            var o = offsets[shape];
            frame.rectTransform.offsetMin = new Vector2(-o.x, -o.y); frame.rectTransform.offsetMax = new Vector2(o.z, o.w);
            var metal = GMUIStyle.CardMetal(g.domain, neutral);
            frame.color = r >= 2 ? GMUIStyle.EmberGold : r == 1 ? GMGear.RarityColor(1) : new Color(metal.r * 0.8f, metal.g * 0.8f, metal.b * 0.8f, 1f);
            if (frameShadow)
            {
                frameShadow.sprite = shadows[shape]; frameShadow.pixelsPerUnitMultiplier = mults[shape];
                frameShadow.rectTransform.offsetMin = frame.rectTransform.offsetMin + new Vector2(0, -10); frameShadow.rectTransform.offsetMax = frame.rectTransform.offsetMax + new Vector2(0, -10);
                frameShadow.color = new Color(0.02f, 0.012f, 0.04f, 0.85f);
            }
        }
        if (glow) { glow.gameObject.SetActive(r >= 2); glow.color = r == 3 ? C(0xB0182A, 0.75f) : C(0xFF9A2E, 0.45f); }
        if (crown) crown.gameObject.SetActive(r == 3);

        // the item itself: its render at this rarity, else its icon
        var render = GMGear.Render(g, r);
        if (view) { view.sprite = render; view.enabled = render != null; view.preserveAspect = true; }
        if (icon) { icon.gameObject.SetActive(render == null); icon.sprite = GMGear.Icon(g); icon.color = g.icon != null ? Color.white : accent; }
        if (plateBack) plateBack.gameObject.SetActive(render == null);
        if (plateFrame) { plateFrame.gameObject.SetActive(render == null); plateFrame.color = r >= 2 ? GMUIStyle.EmberGold : C(0xE2DCDC); }

        if (nameLabel) { nameLabel.text = g.name; nameLabel.color = r >= 2 ? C(0xFFE6A8) : C(0xFFF6E4); }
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

    int Lines(List<GMStatLine> mine, GMGearItem compare, float top)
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
                else if (string.IsNullOrEmpty(c.next)) rows.Add((c.label, "<color=#B9A88C>" + c.now + "</color>  →  <color=#FF6A5A>none</color>", -1));
                else { int dir = Better(c.next, c.now); rows.Add((c.label, "<color=#B9A88C>" + c.now + "</color>  →  <color=" + (dir >= 0 ? "#58E0A0" : "#FF6A5A") + ">" + c.next + "</color>", dir)); }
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
                    rows.Add((l.label, "<color=#B9A88C>" + o.now + "</color>  →  <color=" + (dir >= 0 ? "#58E0A0" : "#FF6A5A") + ">" + l.now + "</color>", dir));
                }
            }
            if (compare != null)
                foreach (var o in compare.lines)
                    if (!used.Contains(o.label)) rows.Add((o.label, "<color=#B9A88C>" + o.now + "</color>  →  <color=#FF6A5A>none</color>", -1));
        }
        for (int i = 0; i < labels.Length; i++)
        {
            bool on = i < rows.Count;
            float ry = top + i * rowHeight;
            if (labels[i]) { labels[i].gameObject.SetActive(on); if (on) { labels[i].text = rows[i].label; TL(labels[i].rectTransform, 36, ry, 250, rowHeight); } }
            if (values[i]) { values[i].gameObject.SetActive(on); if (on) { values[i].text = rows[i].value; TL(values[i].rectTransform, 200, ry, 296, rowHeight); } }
            if (arrows[i])
            {
                bool show = on && rows[i].dir != 0;
                arrows[i].gameObject.SetActive(show);
                if (show)
                {
                    arrows[i].color = rows[i].dir > 0 ? GMUIStyle.Green : C(0xFF6A5A);
                    arrows[i].rectTransform.localRotation = Quaternion.Euler(0, 0, rows[i].dir > 0 ? 90f : -90f);
                    TL(arrows[i].rectTransform, 520, ry + 12f, 30, 30);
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
