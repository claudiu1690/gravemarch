using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Skill effects, numbers, Mastery and rune modifiers in an iron tooltip.
public class GMSkillTip : MonoBehaviour
{
    public static GMSkillTip Instance;
    public RectTransform panel, area;
    public Image fill, rim;
    public TMP_Text title, effect, mastery, runes, body;
    public TMP_Text[] labels = new TMP_Text[0], values = new TMP_Text[0];
    public float width = 620f, pad = 26f, rowHeight = 50f;
    internal bool FromBattleHud { get; private set; }

    void Awake() { Instance = this; }
    void OnEnable() { Instance = this; }

    GMMenuStyle menu;
    Image titlePip;

    void Skin()
    {
        var root = GMUIRoot.Instance;
        if (menu != null || !Application.isPlaying || !root) return;
        menu = new GMMenuStyle(root);
        width = 1184;
        pad = 68;
        rowHeight = 67;
        if (menu.Dressing.TooltipPrefab)
        {
            var stock = Instantiate(menu.Dressing.TooltipPrefab, panel, false);
            var art = (RectTransform)stock.transform.Find("Content/Background");
            art.SetParent(panel, false);
            GMMenuStyle.Stretch(art);
            art.SetAsFirstSibling();
            foreach (var graphic in art.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;
            if (fill) fill.enabled = false;
            if (rim) rim.enabled = false;
            stock.SetActive(false);
            Destroy(stock);
        }
        titlePip = menu.Dress(panel, GMMenuDressingArt.Piece.Pip, 0, 0, 24, 24, GMMenuStyle.Gold);
        menu.Restyle(title, 54, GMMenuStyle.Parchment);
        foreach (var text in new[] { effect, mastery, runes, body })
        {
            menu.Restyle(text, 48, GMMenuStyle.Parchment);
            if (text) text.lineSpacing = 0;
        }
        foreach (var text in labels) menu.Restyle(text, 48, GMMenuStyle.Muted);
        foreach (var text in values) menu.Restyle(text, 48, GMMenuStyle.Parchment);
    }

    static float Put(TMP_Text t, float y, float w, float pad, bool on, string text)
    {
        if (!t) return y;
        t.gameObject.SetActive(on);
        if (!on) return y;
        t.text = text;
        var r = t.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        float h = Mathf.Ceil(t.GetPreferredValues(text, w - pad * 2f, 0f).y) + 10;
        r.sizeDelta = new Vector2(w - pad * 2f, h);
        r.anchoredPosition = new Vector2(pad, -y);
        return y + h + 10f;
    }

    static void Row(TMP_Text t, float x, float y, float w, float height)
    {
        var r = t.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, height);
    }

    float PutTitle(float y, string text)
    {
        const float gap = 48;
        float next = Put(title, y, width + gap, pad + gap, text.Length > 0, text);
        if (titlePip)
        {
            titlePip.enabled = text.Length > 0;
            if (titlePip.enabled)
                GMBuildSheet.TL(titlePip.rectTransform, pad, y + (title.rectTransform.rect.height - 24) / 2, 24, 24);
        }
        return next;
    }

    float Fill(SkillView s)
    {
        var rows = GMSkillStats.For(s);
        bool neutral = Gravemarch.Core.BuildData.Skill(s.id)?.noDomain == true;
        var dc = neutral ? GMMenuStyle.Parchment : GMMenuStyle.DomainInk(s.domain);
        float y = pad;
        y = PutTitle(y, (s.name ?? "").ToUpperInvariant());
        if (title) title.color = dc;
        string eff = GMUIStyle.NoRanks(GMUIStyle.Plain(s.effect));
        y = Put(effect, y, width, pad, eff.Length > 0, eff);
        if (body) body.gameObject.SetActive(false);
        int n = Mathf.Min(rows.Count, labels.Length);
        for (int k = 0; k < labels.Length; k++)
        {
            bool on = k < n;
            if (labels[k]) labels[k].gameObject.SetActive(on);
            if (k < values.Length && values[k]) values[k].gameObject.SetActive(on);
            if (!on) continue;
            float valueX = width * .45f, labelWidth = valueX - pad - 36, valueWidth = width - valueX - pad;
            labels[k].text = rows[k].label;
            values[k].text = GMMenuStyle.StatValue(rows[k]);
            float h = Mathf.Max(GMMenuStyle.TextHeight(labels[k], labelWidth, rowHeight),
                GMMenuStyle.TextHeight(values[k], valueWidth, rowHeight));
            Row(labels[k], pad, y, labelWidth, h);
            Row(values[k], valueX, y, valueWidth, h);
            y += h;
        }
        if (n > 0) y += 6f;
        string m = GMSkillStats.Mastery(s), me = GMSkillStats.MasteryEffect(s);
        bool hm = GMSkillStats.HasMastery(s);
        string side = GMSkillStats.SideName(s);
        if (!string.IsNullOrEmpty(side))
            y = Put(mastery, y, width, pad, true, "<color=#F2C25A>" + side + "</color>\n" + GMSkillStats.SideLine(s));
        else y = Put(mastery, y, width, pad, hm, "<color=#F2C25A>Mastery" + (m.Length > 0 ? ": " + m : "") + "</color>" + (me.Length > 0 ? "\n" + me : ""));
        int rc = s.runes != null ? s.runes.Count : 0;
        y = Put(runes, y, width, pad, rc > 0, rc > 0 ? (rc == 1 ? "Modifier: " : "Modifiers: ") + string.Join(", ", s.runes) : "");
        return y + pad - 10f;
    }

    /// Over a War Belt socket: above it.
    public void Show(SkillView s, RectTransform socket)
    {
        Instance = this;
        if (s == null || socket == null) { Hide(); return; }
        Skin();
        Place(socket, Fill(s), false);
    }

    /// Over a Build Sheet tile: beside it (right, or left when there is no room).
    public void ShowBeside(SkillView s, RectTransform tile)
    {
        Instance = this;
        if (s == null || tile == null) { Hide(); return; }
        Skin();
        Place(tile, Fill(s), true);
    }

    public void ShowText(string head, string text, Color accent, RectTransform target)
    {
        Instance = this;
        if (target == null || panel == null || area == null) { Debug.LogWarning("[GMUI] tip: missing panel, area or target"); return; }
        Skin();
        foreach (var l in labels) if (l) l.gameObject.SetActive(false);
        foreach (var v in values) if (v) v.gameObject.SetActive(false);
        Put(effect, 0, width, pad, false, ""); Put(mastery, 0, width, pad, false, ""); Put(runes, 0, width, pad, false, "");
        float y = pad;
        y = PutTitle(y, head.ToUpperInvariant());
        if (title) title.color = accent;
        y = Put(body, y, width, pad, text.Length > 0, text);
        Place(target, y + pad - 10f, true);
    }

    void Place(RectTransform target, float h, bool beside)
    {
        var root = GMUIRoot.Instance;
        var canvas = GetComponent<Canvas>();
        FromBattleHud = root && root.battle && target.IsChildOf(root.battle.transform);
        if (canvas) canvas.overrideSorting = !FromBattleHud;
        if (FromBattleHud && root.dim && root.dim.transform.parent == transform.parent)
        {
            // Share the HUD's draw order. Other (modal and menu) tooltips still use the overlay canvas.
            int current = transform.GetSiblingIndex();
            int dim = root.dim.transform.GetSiblingIndex();
            transform.SetSiblingIndex(current < dim ? dim - 1 : dim);
        }
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0f, 1f);
        panel.sizeDelta = new Vector2(width, h);
        var corners = new Vector3[4]; target.GetWorldCorners(corners);   // bottom-left, top-left, top-right, bottom-right
        Vector2 bl = area.InverseTransformPoint(corners[0]), tr = area.InverseTransformPoint(corners[2]);
        var ar = area.rect;
        Vector2 pos;
        var province = target.GetComponentInParent<GMProvinceTag>();
        if (province)
        {
            // A skull socket sits inside the province plate. Clear the whole name and the
            // protruding badge, choosing the opposite side vertically near the top edge.
            ((RectTransform)province.transform).GetWorldCorners(corners);
            Vector2 tagLo = area.InverseTransformPoint(corners[0]), tagHi = area.InverseTransformPoint(corners[2]);
            bl = Vector2.Min(bl, tagLo); tr = Vector2.Max(tr, tagHi);
            float top = tr.y + 24f + h;
            pos = new Vector2((bl.x+tr.x-width)*.5f, top <= ar.yMax-30f ? top : bl.y-24f);
        }
        else if (beside)
        {
            float x = tr.x + 24f;
            if (x + width > ar.xMax - 30f) x = bl.x - 24f - width;
            pos = new Vector2(x, tr.y);
        }
        else pos = new Vector2((bl.x + tr.x) * 0.5f - width * 0.5f, tr.y + 40f + h);
        pos.x = Mathf.Clamp(pos.x, ar.xMin + 30f, ar.xMax - 30f - width);
        pos.y = Mathf.Clamp(pos.y, ar.yMin + 30f + h, ar.yMax - 30f);
        panel.anchoredPosition = pos;
        gameObject.SetActive(true);
        panel.gameObject.SetActive(true);
    }

    public void Hide() { if (panel) panel.gameObject.SetActive(false); }
}
