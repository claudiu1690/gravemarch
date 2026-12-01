using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;

public partial class GMBattleHud
{
    bool ironHud;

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
            foreach (var art in goalPlate.GetComponentsInChildren<Image>(true))
                if (art.name is "SPR_Background" or "SPR_Bar_Top" or "SPR_Bar_Bottom" or "SPR_Gradient")
                    art.gameObject.SetActive(false);
            var plate = GMMenuStyle.Node(goalPlate, "Iron goal plate", 0, 0, 0, 0);
            GMMenuStyle.Stretch(plate);
            style.Bar(plate, GMMenuStyle.IronTrim);
            plate.SetAsFirstSibling();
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
        if (holdBar && holdBar.TryGetComponent(out Image track)) style.RestyleBar(track, 2);
        if (bossBar)
        {
            var rect = (RectTransform)bossBar.transform;
            var elements = rect.GetComponentsInChildren<Image>(true);
            foreach (var image in elements)
            {
                if (image.name == "SPR_Frame")
                {
                    image.sprite = style.Art.plate;
                    image.material = null;
                    image.type = Image.Type.Sliced;
                    image.pixelsPerUnitMultiplier = 9;
                    image.color = GMMenuStyle.IronTrim;
                }
                if (image.name == "SPR_Track") image.color = GMMenuStyle.Track;
                if (image.name is "SPR_Background" or "Boss_Backing" or "SPR_Swords" ||
                    image.name.StartsWith("SPR_Notch_", System.StringComparison.Ordinal)) image.enabled = false;
            }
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
            style.RestyleBar(wagerSlots[i].GetComponent<Image>(), 2);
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
        var site = GMMenuStyle.Node(goalPlate, "March direction", 46, 45, 1, 1);
        roadBar = site.gameObject;
        roadSiteArrow = GMMenuStyle.Picture(site, root.placeMarkers ? root.placeMarkers.arrow : style.StepArrow,
            0, 0, 24, 24, GMMenuStyle.Gold).rectTransform;
        roadSiteArrow.pivot = Vector2.one * .5f;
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
        KeyPlate(flaskKey, 98);
        KeyPlate(dodgeKey, 184);
        if (sigilKeyPlate) KeyPlate(sigilKeyPlate.GetComponentInChildren<TMP_Text>(true), 254);
        if (healthLabel && healthLabel.transform.parent is RectTransform health)
        {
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
            style.RestyleBar(plate.GetComponent<Image>(), 2);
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
            KeepHeight(plate, height);
            plate.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            style.RestyleBar(plate.GetComponent<Image>(), 2);
            style.Restyle(label, 48, GMMenuStyle.Parchment);
        }

        void Notice(Transform panel)
        {
            foreach (Transform child in panel)
                if (child.name is "Texture" or "SPR_Rule") child.gameObject.SetActive(false);
            var outline = panel.GetComponent<Outline>();
            if (outline) outline.enabled = false;
            if (panel is RectTransform rect) KeepHeight(rect, Mathf.Max(92, rect.rect.height));
            var backing = panel.GetComponent<Image>();
            style.RestyleBar(backing, 2);
            if (backing) style.Neutralize(backing);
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
