using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Gravemarch UI (round 17c): one owned skill on the Build Sheet, as a small card: Domain cloth and metal frame,
/// icon plate by Form, upgrade pips, name, number rows, and a foot with the Domain and the runes (only when it has runes).
/// A skill with a Mastery (or evolved) is a Legendary tile: ember-gold frame and a half-strength glow.
/// Hover or gamepad focus lifts it, lights the matching War Belt socket and opens the tooltip beside it.
public class GMSkillTile : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public const int SmallB = 2, WideB = 3;

    public RectTransform content;            // everything that lifts on hover
    public GMCloth cloth;
    public Image emblem, frame, frameShadow, glow, plateBack, plateFrame, icon, divider, panelFill, panelRim, footPlate, footRule, domainIcon;
    public Image[] pipFills = new Image[5], pipSockets = new Image[5];
    public Image[] rules = new Image[2];
    public TMP_Text nameLabel, masteryLabel, sentence, domainLabel, runesLabel;
    public TMP_Text[] labels = new TMP_Text[3], values = new TMP_Text[3];
    public RectTransform plate, pipRow, panel, foot;
    public Sprite[] emblems = new Sprite[5], plateBacks = new Sprite[5], plateFrames = new Sprite[5];
    public float[] plateTurns = new float[5];
    public Sprite frameCommon, frameLegendary, shadowCommon, shadowLegendary;
    public float multCommon = 1.6f, multLegendary = 2.45f;
    public Vector4 offCommon = new Vector4(56, 32, 54, 31), offLegendary = new Vector4(45, 42, 46, 43);

    public SkillView Skill { get; private set; }
    bool legendary, hovered, neutral;
    GMSkillPipRow upgradePips;
    Color accent, edge;
    float t;

    static Color C(int rgb, float a = 1f) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a); }
    static Color A(Color c, float a) { return new Color(c.r, c.g, c.b, a); }

    public void Set(SkillView s, int mode)
    {
        Skill = s;
        gameObject.SetActive(s != null);
        if (s == null) return;
        var d = s.domain;
        // r37 domains: shared skills and the Marshal attack use the neutral finish on the Build Sheet.
        neutral = Gravemarch.Core.BuildData.Skill(s.id)?.noDomain == true;
        accent = neutral ? GMUIStyle.NeutralAccent : GMUIStyle.DomainColor(d); edge = GMUIStyle.CardEdge(d, neutral);
        string mastery = GMSkillStats.Mastery(s);
        bool hasMastery = GMSkillStats.HasMastery(s);
        legendary = hasMastery || s.evolved;
        if (cloth) cloth.Set(GMUIStyle.CardLit(d, neutral), GMUIStyle.CardBody(d, neutral), edge, accent);
        int form = Mathf.Clamp((int)s.form, 0, 4);
        if (emblem) { emblem.sprite = emblems[form]; emblem.color = A(accent, 0.18f); emblem.enabled = emblem.sprite != null; }
        if (plateFrame) { plateFrame.sprite = plateFrames[form]; plateFrame.rectTransform.localRotation = Quaternion.Euler(0, 0, plateTurns[form]); }
        if (plateBack) { plateBack.sprite = plateBacks[form]; plateBack.rectTransform.localRotation = Quaternion.Euler(0, 0, plateTurns[form]); }
        if (icon)
        {
            bool own = s.icon != null;
            icon.sprite = own ? s.icon : neutral ? emblems[form] : GMUIStyle.DomainIcon(d); icon.color = own ? Color.white : accent;
        }
        // frame: Domain metal x 0.85, or ember gold for a Legendary tile
        var metal = GMUIStyle.CardMetal(d, neutral);
        if (frame)
        {
            frame.sprite = legendary ? frameLegendary : frameCommon;
            frame.pixelsPerUnitMultiplier = legendary ? multLegendary : multCommon;
            var o = legendary ? offLegendary : offCommon;
            frame.rectTransform.offsetMin = new Vector2(-o.x, -o.y); frame.rectTransform.offsetMax = new Vector2(o.z, o.w);
            frame.color = legendary ? GMUIStyle.EmberGold : new Color(metal.r * 0.85f, metal.g * 0.85f, metal.b * 0.85f, 1f);
            if (frameShadow)
            {
                frameShadow.sprite = legendary ? shadowLegendary : shadowCommon;
                frameShadow.pixelsPerUnitMultiplier = frame.pixelsPerUnitMultiplier;
                frameShadow.rectTransform.offsetMin = frame.rectTransform.offsetMin + new Vector2(0, -8); frameShadow.rectTransform.offsetMax = frame.rectTransform.offsetMax + new Vector2(0, -8);
                frameShadow.color = new Color(0.02f, 0.012f, 0.04f, 0.85f);
            }
        }
        if (glow) glow.gameObject.SetActive(legendary);
        if (nameLabel) { nameLabel.text = s.name; nameLabel.color = legendary ? C(0xFFE6A8) : C(0xFFF6E4); }
        if (masteryLabel)
        {
            string side = GMSkillStats.SideName(s);
            masteryLabel.gameObject.SetActive(legendary || !string.IsNullOrEmpty(side));
            masteryLabel.text = side ?? (hasMastery ? (mastery.Length > 0 ? "Mastery: " + mastery : "Mastery") : "Evolved");
        }
        if (divider) divider.color = A(accent, 0.75f);
        if (sentence) sentence.text = GMUIStyle.NoRanks(GMUIStyle.Plain(s.effect));
        var rows = GMSkillStats.For(s);
        for (int i = 0; i < labels.Length; i++)
        {
            bool on = i < rows.Count;
            if (labels[i]) { labels[i].gameObject.SetActive(on); if (on) labels[i].text = rows[i].label; }
            if (values[i]) { values[i].gameObject.SetActive(on); if (on) values[i].text = GMSkillStats.Value(rows[i]); }
        }
        if (panelFill) panelFill.color = A(edge, 0.78f);
        if (footPlate) footPlate.color = A(edge, 0.9f);
        if (footRule) footRule.color = A(accent, 0.4f);
        if (domainIcon) { domainIcon.enabled = !neutral; if (!neutral) domainIcon.sprite = GMUIStyle.DomainIcon(d); domainIcon.color = accent; }
        if (domainLabel) { domainLabel.text = neutral ? (s.id == "cleave" ? "Marshal attack" : "Shared skill") : GMUIStyle.DomainName(d); domainLabel.color = accent; }
        if (runesLabel)
        {
            // runes only when the skill has some: never "No runes yet"
            int n = s.runes != null ? Mathf.Min(3, s.runes.Count) : 0;
            runesLabel.gameObject.SetActive(false);
            if (n > 0)
            {
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < n; i++) sb.Append(i > 0 ? "    " : "").Append("<color=#F2C25A>◆</color> ").Append(s.runes[i]);
                runesLabel.text = sb.ToString();
            }
        }
        Layout(mode, rows.Count);
        upgradePips ??= new GMSkillPipRow(pipSockets, centered: true);
        int pipCount = upgradePips.SetCount(s.upgradeCount);
        if (pipCount > 0 && mode != WideB && pipRow && foot)
        {
            // Leave room for a wrapped row above the tile's footer.
            float firstCenter = -pipRow.anchoredPosition.y + pipRow.rect.height / 2f;
            float bottom = firstCenter + upgradePips.BottomFromFirstCenter;
            float footTop = -foot.anchoredPosition.y;
            pipRow.anchoredPosition += Vector2.up * Mathf.Max(0f, bottom - footTop + 2f);
        }
        Color filled = GMSkillPipRow.Filled(s.evolved, GMUIStyle.Gold);
        for (int i = 0; i < pipCount; i++)
        {
            var socket = upgradePips[i];
            var fill = i < pipFills.Length ? pipFills[i] : socket.transform.GetChild(0).GetComponent<Image>();
            if (fill) fill.color = filled;
            socket.color = C(0x050305);
        }
        Runes(s);
        SetHover(false);
    }

    public Image[] runeGems = new Image[3];
    public TMP_Text[] runeNames = new TMP_Text[3];

    /// Runes on the right of the foot, each a gold diamond and its name; only when the skill has runes (never "No runes yet").
    void Runes(SkillView s)
    {
        int n = s.runes != null ? Mathf.Min(3, s.runes.Count) : 0;
        float x = foot ? foot.sizeDelta.x - 16f : 0f;
        for (int i = runeNames.Length - 1; i >= 0; i--)
        {
            bool on = i < n;
            if (runeNames[i]) runeNames[i].gameObject.SetActive(on);
            if (runeGems[i]) runeGems[i].gameObject.SetActive(on);
            if (!on || !runeNames[i]) continue;
            runeNames[i].text = s.runes[i];
            float w = runeNames[i].GetPreferredValues(s.runes[i]).x + 4f;
            var nr = runeNames[i].rectTransform; nr.anchorMin = nr.anchorMax = nr.pivot = new Vector2(0f, 0.5f);
            nr.anchoredPosition = new Vector2(x - w, 0f); nr.sizeDelta = new Vector2(w, 44f);
            if (runeGems[i]) { var gr = runeGems[i].rectTransform; gr.anchorMin = gr.anchorMax = gr.pivot = new Vector2(0f, 0.5f); gr.anchoredPosition = new Vector2(x - w - 30f, 0f); gr.sizeDelta = new Vector2(30f, 30f); }
            x -= w + 30f + 26f;
        }
    }

    // ---- layouts (units from the tile's top-left, y down)

    static void TL(RectTransform r, float x, float y, float w, float h)
    {
        if (!r) return;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h);
    }

    static void Font(TMP_Text t, float size) { if (!t) return; t.fontSize = size; t.fontSizeMax = size; t.fontSizeMin = Mathf.Max(32f, size * 0.75f); t.enableAutoSizing = true; }

    void Layout(int mode, int rowCount)
    {
        var rt = (RectTransform)transform;
        float W = rt.sizeDelta.x, H = rt.sizeDelta.y;
        bool m = masteryLabel && masteryLabel.gameObject.activeSelf;
        bool wide = mode == WideB;
        if (sentence) sentence.gameObject.SetActive(wide);
        float footH = 42f;
        float footY = H - 10f - footH;
        TL(foot, 18, footY, W - 36, footH);
        {
            float ix = 130f, isz = 160f, iy = 112f;
            TL(plate, ix - isz * 0.5f, iy - isz * 0.5f, isz, isz);
            TL(pipRow, ix - 70, 210, 140, 24);
            float nx = 270, nw = (wide ? 1000f : W - 30f) - nx;
            TL((RectTransform)nameLabel.transform, nx, 20, nw, 62); nameLabel.alignment = TextAlignmentOptions.Left; Font(nameLabel, 52);
            float y = 86;
            if (m) { TL((RectTransform)masteryLabel.transform, nx, y - 4, nw, 40); masteryLabel.alignment = TextAlignmentOptions.Left; Font(masteryLabel, 36); y += 38; }
            else { TL((RectTransform)divider.transform, nx, y - 6, 400, 22); y += 14; }
            if (divider) divider.gameObject.SetActive(!m);
            Panel(nx, y, nw, footY - 8 - y, rowCount, 34, 40);
            if (wide) { TL((RectTransform)sentence.transform, 1040, 30, W - 1040 - 40, footY - 40); sentence.alignment = TextAlignmentOptions.TopLeft; Font(sentence, 38); }
        }
        // the lit pool and the Form emblem sit behind the icon plate (both inside the cloth clip, inset 10)
        if (plate)
        {
            float cx = plate.anchoredPosition.x + plate.sizeDelta.x * 0.5f - 10f, cy = -plate.anchoredPosition.y + plate.sizeDelta.y * 0.5f - 10f;
            if (cloth && cloth.lit) TL(cloth.lit.rectTransform, cx - 450f, cy - 450f, 900f, 900f);
            if (emblem) TL(emblem.rectTransform, cx - 280f, cy - 280f, 560f, 560f);
        }
    }

    void Panel(float x, float y, float w, float h, int rowCount, float lf, float vf)
    {
        TL(panel, x, y, w, h);
        int n = Mathf.Clamp(rowCount, 1, labels.Length);
        float rh = h / n;
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i]) { TL((RectTransform)labels[i].transform, 18, i * rh, w * 0.45f, rh); labels[i].alignment = TextAlignmentOptions.Left; Font(labels[i], lf); labels[i].color = C(0xD8C39A); }
            if (values[i]) { TL((RectTransform)values[i].transform, w * 0.4f, i * rh, w * 0.6f - 18, rh); values[i].alignment = TextAlignmentOptions.Right; Font(values[i], vf); values[i].color = C(0xFFF6E4); }
        }
        for (int i = 0; i < rules.Length; i++)
        {
            if (!rules[i]) continue;
            bool on = i < rowCount - 1;
            rules[i].gameObject.SetActive(on);
            if (on) { TL(rules[i].rectTransform, 14, (i + 1) * rh - 1, w - 28, 2); rules[i].color = A(accent, 0.12f); }
        }
    }

    // ---- hover, focus, glow

    public void SetHover(bool on)
    {
        hovered = on;
        if (content) content.anchoredPosition = new Vector2(0, on ? 6f : 0f);
        if (panelRim) panelRim.color = A(accent, on ? 0.6f : 0.28f);
        if (frame && !legendary) { var metal = GMUIStyle.CardMetal(Skill != null ? Skill.domain : Domain.Iron, neutral); frame.color = on ? metal : new Color(metal.r * 0.85f, metal.g * 0.85f, metal.b * 0.85f, 1f); }
    }

    void Enter()
    {
        if (Skill == null) return;
        SetHover(true);
        GMBuildSheet.LightSocket(Skill.id, true);
        if (GMSkillTip.Instance) GMSkillTip.Instance.ShowBeside(Skill, (RectTransform)transform);
    }

    void Exit()
    {
        SetHover(false);
        if (Skill != null) GMBuildSheet.LightSocket(Skill.id, false);
        if (GMSkillTip.Instance) GMSkillTip.Instance.Hide();
    }

    public void OnPointerEnter(PointerEventData e) { Enter(); }
    public void OnPointerExit(PointerEventData e) { Exit(); }
    public void OnSelect(BaseEventData e) { Enter(); }
    public void OnDeselect(BaseEventData e) { Exit(); }
    public void HarnessHover() { Enter(); }

    void Update() { if (legendary) { t += Time.unscaledDeltaTime; Animate(t); } }

    /// The Legendary tile's glow at half the card's strength (outer #FF9A2E 0.20-0.35 on 2.4 s).
    public void Animate(float time)
    {
        if (!legendary || !glow) return;
        float p = 0.5f + 0.5f * Mathf.Sin(Mathf.PI * 2f * time / 2.4f);
        glow.color = C(0xFF9A2E, Mathf.Lerp(0.20f, 0.35f, p));
    }
}
