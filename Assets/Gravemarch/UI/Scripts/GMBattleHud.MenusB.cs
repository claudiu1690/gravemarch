using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;

public partial class GMBattleHud
{
    bool ironHud;
    /// Health red (review fixes 2026-12-05): a warm blood red, no blue in it, so it never reads as magenta.
    internal static readonly Color HealthRed = new Color(0.74f, 0.09f, 0.06f, 1f);

    void Awake()
    {
        var root = GetComponentInParent<GMUIRoot>();
        if (!root) return;
        var style = new GMMenuStyle(root);
        ironHud = true;
        if (!goalPlate) BuildGoalPlate(style, root);
        if (goalPlate)
        {
            goalPlate.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 176);
            style.Dressing.RestoreBannerArt(goalPlate);
            foreach (string crest in new[] { "SPR_Greeble_Shield", "SPR_Greeble_Skull" })
                if (goalPlate.Find(crest) is RectTransform art)
                    GMBuildSheet.TL(art, 674, 12, 72, 48);
            var cloth = goalPlate.Find("Background/SPR_Background/Cloth");
            if (cloth) cloth.gameObject.SetActive(false);
            if (!goalPlate.Find("Background")) style.Bar(goalPlate, GMMenuStyle.IronTrim);
            GMBuildSheet.TL(provinceLabel.rectTransform, 80, 24, 640, 64);
            GMBuildSheet.TL(objectiveLabel.rectTransform, 40, 73, 680, 67);
            GMBuildSheet.TL(goalCountLabel.rectTransform, 450, 73, 270, 67);
            if (holdBar) GMBuildSheet.TL((RectTransform)holdBar.transform, 32, 146, 696, 8);
        }
        style.Restyle(provinceLabel, 48, GMMenuStyle.Parchment);
        style.Restyle(objectiveLabel, 48, GMMenuStyle.Parchment);
        style.Restyle(goalCountLabel, 48, GMMenuStyle.Parchment);
        provinceLabel.textWrappingMode = objectiveLabel.textWrappingMode = TextWrappingModes.NoWrap;
        goalCountLabel.textWrappingMode = TextWrappingModes.NoWrap;
        style.Restyle(eventLabel, 48, GMMenuStyle.Parchment);
        if (bossBar)
        {
            var rect = (RectTransform)bossBar.transform;
            style.Dressing.RestoreBannerArt(rect, boss: true);
            if (bossName)
            {
                var plate = GMMenuStyle.Node(rect, "Boss name plate", 0, -94, rect.rect.width, 110);
                style.Bar(plate, GMMenuStyle.IronTrim);
                bossName.transform.SetParent(plate, false);
                GMBuildSheet.TL(bossName.rectTransform, 36, 9, rect.rect.width - 72, 88);
                style.Restyle(bossName, 48, GMMenuStyle.Parchment);
                bossName.alignment = TextAlignmentOptions.Midline;
            }
        }
        SkinBattleReadouts(style);
        for (int i = 0; i < wagerSlots.Length; i++)
        {
            if (!wagerSlots[i]) continue;
            if (i < wagerLabels.Length) style.Restyle(wagerLabels[i], 48, GMMenuStyle.Parchment);
        }
    }

    void BuildGoalPlate(GMMenuStyle style, GMUIRoot root)
    {
        var old = transform.Find("Province");
        if (old) old.gameObject.SetActive(false);
        goalPlate = GMMenuStyle.Node(transform, "Province goal", 32, 24, 760, 150);
        if (old) goalPlate.SetSiblingIndex(old.GetSiblingIndex());
        provinceLabel = style.Label(goalPlate, "", 80, 24, 640, 64, 48);
        objectiveLabel = style.Label(goalPlate, "", 40, 73, 680, 67, 48);
        goalCountLabel = style.Label(goalPlate, "", 450, 73, 270, 67, 48);
        goalCountLabel.alignment = TextAlignmentOptions.MidlineRight;
        goalCountLabel.gameObject.SetActive(false);
        GMMenuStyle.Picture(goalPlate, style.Art.pip, 34, 33, 24, 24, GMMenuStyle.Bronze);
        var track = GMMenuStyle.Node(goalPlate, "Goal progress", 32, 132, 696, 8);
        GMMenuStyle.Layer(track, null, GMMenuStyle.Track);
        objectiveFill = GMMenuStyle.Layer(track, null, GMMenuStyle.Gold);
        objectiveFill.sprite = style.Art.plateBack;
        objectiveFill.type = Image.Type.Filled;
        objectiveFill.fillMethod = Image.FillMethod.Horizontal;
        holdBar = track.gameObject;
        eventPips = GMMenuStyle.Node(track, "Milestones", 0, 0, 0, 0);
        GMMenuStyle.Stretch(eventPips);
        eventPipFills = new Image[3];
        for (int i = 0; i < eventPipFills.Length; i++)
        {
            var pip = GMMenuStyle.Picture(eventPips, style.Art.pip, 0, 0, 14, 14, GMMenuStyle.Parchment);
            pip.rectTransform.pivot = Vector2.one * .5f;
            pip.rectTransform.anchoredPosition = Vector2.zero;
            eventPipFills[i] = pip;
        }
        if (wagerRow)
        {
            var wagers = (RectTransform)wagerRow.transform;
            wagers.SetParent(goalPlate, false);
            GMBuildSheet.TL(wagers, 32, 156, 1100, 80);
        }
    }

    void SkinBattleReadouts(GMMenuStyle style)
    {
        if (sigilName && sigilState)
        {
            var caption = GMMenuStyle.Node(sigilName.transform.parent, "Sigil captions", 0, 0, 430, 168);
            caption.anchorMin = caption.anchorMax = new Vector2(.5f, 1);
            caption.pivot = Vector2.one * .5f;
            caption.anchoredPosition = new Vector2(0, 57);
            sigilName.transform.SetParent(caption, false);
            sigilState.transform.SetParent(caption, false);
            GMBuildSheet.TL(sigilName.rectTransform, 35, 28, 360, 72);
            GMBuildSheet.TL(sigilState.rectTransform, 35, 77, 360, 72);
            style.Restyle(sigilName, 48, GMMenuStyle.Parchment);
            style.Restyle(sigilState, 48, GMMenuStyle.Parchment);
        }
        style.Dressing.RestoreHudFlask(flaskFill, flaskPips);
        KeyPlate(flaskKey, 98);
        KeyPlate(dodgeKey, 184);
        // review fixes (owner 2026-12-05): no dark plate behind the X and SPACE keys; the label keeps a stronger shadow
        BareKey(flaskKey);
        BareKey(dodgeKey);
        if (healthLabel && healthLabel.transform.parent is RectTransform health)
        {
            // review fixes (owner 2026-12-05): the health bar is red (it used to take the experience gold)
            if (healthFill) healthFill.color = HealthRed;
            var oldArt = health.Cast<Transform>().Where(child => child != healthLabel.transform).ToArray();
            var art = GMMenuStyle.Node(health, "Health art", 0, 0, health.rect.width, health.rect.height);
            art.anchorMin = art.anchorMax = art.pivot = Vector2.one * .5f;
            art.anchoredPosition = Vector2.zero;
            foreach (var child in oldArt) child.SetParent(art, false);
            KeepHeight(health, 132);
            healthLabel.transform.SetAsLastSibling();
        }
        if (levelLabel)
        {
            KeepHeight(levelLabel.rectTransform, 86);
            levelLabel.margin = new Vector4(6, 0, 12, 0);
        }
        if (autoAim && autoAimLabel)
        {
            var plate = (RectTransform)autoAim.transform;
            KeepHeight(plate, 118);
            plate.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 460);
            var label = autoAimLabel.rectTransform;
            label.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 274);
            KeepHeight(label, 84);
            style.Restyle(autoAimLabel, 38, GMMenuStyle.Parchment);
            autoAimLabel.textWrappingMode = TextWrappingModes.NoWrap;
            var key = plate.Find("Key_Plate");
            if (key) KeyPlate(key.GetComponentInChildren<TMP_Text>(true), 102, 110);
        }
        if (hexedPlate) Notice(hexedPlate.transform);
        var ground = transform.Find("Ground_Line");
        if (ground) Notice(ground);
        var xp = transform.Find("WarBelt/LitGround_XP");
        if (xp) Notice(xp);

        void KeyPlate(TMP_Text label, float width, float height = 118)
        {
            if (!label || !(label.transform.parent is RectTransform plate)) return;
            style.Dressing.RestoreHudKey(plate.GetComponent<Image>());
            KeyLabel(label, width, height);
        }

        void KeyLabel(TMP_Text label, float width, float height)
        {
            if (!label || !(label.transform.parent is RectTransform plate)) return;
            KeepHeight(plate, height);
            plate.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            style.Restyle(label, 48, GMMenuStyle.Parchment);
            label.margin = new Vector4(8, 0, 8, 0);
        }

        void BareKey(TMP_Text label)
        {
            if (!label || !(label.transform.parent is RectTransform plate)) return;
            var back = plate.GetComponent<Image>();
            if (back) back.enabled = false;
            foreach (var child in plate.GetComponentsInChildren<Image>(true)) child.enabled = false;
            var m = label.fontMaterial;           // an instance of the underlay preset, so the shared one is untouched
            if (m && m.HasProperty(ShaderUtilities.ID_UnderlayColor))
            {
                m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0, 0, 0, .95f));
                if (m.HasProperty(ShaderUtilities.ID_UnderlayDilate)) m.SetFloat(ShaderUtilities.ID_UnderlayDilate, .6f);
                if (m.HasProperty(ShaderUtilities.ID_UnderlaySoftness)) m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, .35f);
            }
        }

        void Notice(Transform panel)
        {
            var outline = panel.GetComponent<Outline>();
            if (outline) outline.enabled = false;
            if (panel is RectTransform rect) KeepHeight(rect, Mathf.Max(92, rect.rect.height));
            foreach (var label in panel.GetComponentsInChildren<TMP_Text>(true))
            {
                style.Restyle(label, 48, GMMenuStyle.Parchment);
                if (label.rectTransform.rect.height < 72) KeepHeight(label.rectTransform, 72);
            }
        }
    }

    internal static void KeepHeight(RectTransform rect, float height)
    {
        float delta = height - rect.rect.height;
        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        rect.anchoredPosition += Vector2.up * ((rect.pivot.y - .5f) * delta);
    }
}
