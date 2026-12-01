using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuDressingArt;

public partial class GMResultScreen
{
    GMMenuStyle ironStyle;
    RectTransform ironWindow, quitShade, runeFinds, ironDetails;
    GameObject victoryDressing, defeatDressing;
    readonly Image[] damageIcons = new Image[5];
    Image resultShade;
    const float StatValueTop = 82, StatValueHeight = 56;
    const float StatTileHeight = StatValueTop + StatValueHeight + GMMenuStyle.TextPadding;

    internal RectTransform RuneFinds
    {
        get { BuildIronResult(); return runeFinds; }
    }

    void BuildIronResult()
    {
        var root = GMUIRoot.Instance;
        if (ironWindow || !root) return;
        ironStyle = new GMMenuStyle(root);
        GMMenuStyle.HideChildren(transform);
        var shade = GMMenuStyle.Node(transform, "Result shade", 0, 0, 0, 0);
        GMMenuStyle.Stretch(shade);
        resultShade = ironStyle.Shade(shade);
        sombreVeil = null;
        var space = GMMenuStyle.Reference(transform, "Result reference");
        ironWindow = ironStyle.DressedWindow(space, "Panel_Result", GMMenuStyle.Medium);
        ironStyle.FrameOrnaments(ironWindow, 72, 410, 120, 410, 120, foot: false);
        victoryDressing = OrnamentVariant(false);
        victoryDressing.SetActive(false);
        defeatDressing = OrnamentVariant(true);
        defeatDressing.SetActive(false);

        heading = ironStyle.DressedTitle(ironWindow, "VICTORY", 54, 25, 238, 76, Piece.Trophy).GetComponentInChildren<TMP_Text>();
        provinceLabel = ironStyle.Label(ironWindow, "", 644, 27, 388, 74, 34);
        provinceLabel.alignment = TextAlignmentOptions.MidlineRight;
        ironStyle.BrassRule(ironWindow, 550, 108, 760, 20);

        ironDetails = ironStyle.Panel(ironWindow, "Battle results", 54, 133, 992, 548);
        verdictLabel = ironStyle.Label(ironDetails, "", 34, 24, 924, 54, 27, GMMenuStyle.Muted);
        var stats = GMMenuStyle.Node(ironDetails, "Stats", 26, 82, 940, StatTileHeight);
        statsGroup = stats.gameObject.AddComponent<CanvasGroup>();
        string[] labels = { "TIME", "KILLS", "ELITES SLAIN", "LEVEL REACHED" };
        var icons = new[]
        {
            ironStyle.ExtraIcon(0, Piece.Stats), GMMapArt.Current.Sprite(GMMapArt.Skull),
            ironStyle.ExtraIcon(1, Piece.SkullMark), ironStyle.DressingSprite(Piece.Star)
        };
        for (int i = 0; i < labels.Length; i++)
        {
            var tile = GMMenuStyle.Node(stats, labels[i], 14 + i * 230, 0, 216, StatTileHeight);
            ironStyle.DressedWell(tile, icons[i], 86, 0, 44, GMMenuStyle.Bronze);
            ironStyle.Label(tile, labels[i], 12, 47, 192, 34, 24, GMMenuStyle.Muted, center: true, name: "Caption");
            statValues[i] = ironStyle.Label(tile, "", 22, StatValueTop, 172, StatValueHeight, 37, center: true, heading: true, name: "Value");
        }
        fieldLabel = ironStyle.Label(ironDetails, "", 34, 0, 924, 42, 24);
        var share = GMMenuStyle.Node(ironDetails, "Damage by skill", 26, 0, 940, 155);
        shareGroup = share.gameObject.AddComponent<CanvasGroup>();
        ironStyle.CaptionPip(share, "DAMAGE BY SKILL", 20, 10, 900);
        for (int i = 0; i < shareLabels.Length; i++)
        {
            var row = GMMenuStyle.Node(share, "Skill damage " + i, 20, 51 + i * 51, 900, 51);
            ironStyle.Socket(row, 0, 12, 26, null, GMMenuStyle.IronTrim);
            damageIcons[i] = ironStyle.DressedIcon(row, null, 4, 16, 18, GMMenuStyle.Bronze);
            shareLabels[i] = ironStyle.Label(row, "", 36, 0, 347, 51, 24);
            var track = GMMenuStyle.Node(row, "Damage share", 405, 21, 495, 8);
            GMMenuStyle.Layer(track, null, GMMenuStyle.Track);
            shareSegments[i] = GMMenuStyle.Layer(track, null, GMMenuStyle.Bronze);
        }
        runeFinds = GMMenuStyle.Node(ironDetails, "Runes found this battle", 26, 0, 940, 108);
        runeFinds.gameObject.SetActive(false);
        var footer = GMMenuStyle.Node(ironWindow, "Result actions", 54, 0, 992, 72);
        buttonsGroup = footer.gameObject.AddComponent<CanvasGroup>();
        returnToMap = ironStyle.Button(footer, "CONTINUE TO MAP", 0, 0, 310, () => GameRequests.ReturnToMap?.Invoke(),
            height: 72, primary: true, icon: Piece.Flag);
        quitToTitle = ironStyle.Button(footer, "QUIT TO TITLE", 740, 7, 252, AskQuit, icon: Piece.Quit);
        returnToMap.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = quitToTitle };
        quitToTitle.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = returnToMap };
        crest = stamp = null;
        crestGroup = stampGroup = nameGroup = rewardGroup = null;
        stampPlate = rewardIcon = null;
        rewardLabel = null;
        embers = continuePlates = System.Array.Empty<Image>();

        GameObject OrnamentVariant(bool defeated)
        {
            var variant = GMMenuStyle.Node(ironWindow, defeated ? "Defeat ornaments" : "Victory ornaments", 0, 0, 0, 0);
            GMMenuStyle.Stretch(variant);
            ironStyle.FrameOrnaments(variant, 72, 0, 120, 0, 120, crest: 96, skulls: defeated, defeated: defeated);
            return variant.gameObject;
        }
    }

    void DressIronResult(bool won)
    {
        victoryDressing.SetActive(won);
        defeatDressing.SetActive(!won);
        ironStyle.UpdateDressedTitle(heading, won ? "VICTORY" : "DEFEAT", won ? Piece.Trophy : Piece.SkullMark,
            won ? GMMenuStyle.Brass : GMMenuStyle.Bone);
    }

    internal void LayoutIronResult()
    {
        if (!ironWindow) return;
        const float detailsTop = 133;
        float y = 24;
        float verdictHeight = GMMenuStyle.TextHeight(verdictLabel, 924, 54);
        y += verdictHeight + 10;
        ((RectTransform)statsGroup.transform).anchoredPosition = new Vector2(26, -y);
        y += StatTileHeight;
        if (fieldLabel.gameObject.activeSelf)
        {
            float h = GMMenuStyle.TextHeight(fieldLabel, 924, 36);
            GMBuildSheet.TL(fieldLabel.rectTransform, 34, y + 8, 924, h);
            y += h + 8;
        }
        if (shareGroup.gameObject.activeSelf)
        {
            var share = (RectTransform)shareGroup.transform;
            int rows = 0;
            foreach (var label in shareLabels) if (label.gameObject.activeSelf) rows++;
            float h = 51 + 51 * rows;
            GMBuildSheet.TL(share, 26, y + 12, 940, h);
            y += h + 12;
        }
        if (runeFinds.gameObject.activeSelf)
        {
            runeFinds.anchoredPosition = new Vector2(26, -(y + 10));
            y += runeFinds.rect.height + 10;
        }
        y += 20;
        ironDetails.sizeDelta = new Vector2(992, y);
        GMBuildSheet.TL((RectTransform)buttonsGroup.transform, 54, detailsTop + y + 14, 992, 72);
        ironWindow.sizeDelta = new Vector2(1100, detailsTop + y + 116);
    }

    void AskQuit()
    {
        if (quitShade) return;
        buttonsGroup.interactable = false;
        var keep = ironStyle.DressedQuitDialog(ironWindow.parent, GMUIRoot.Instance.canvas, "QUIT TO TITLE",
            "Return to the title screen?", "KEEP PLAYING", GMMenuDressingArt.Piece.Resume, CloseQuit,
            () => { CloseQuit(); GameRequests.QuitToTitle?.Invoke(); }, out quitShade, out _);
        Gravemarch.Core.GMAudioButton.Bind(quitShade);
        keep.Select();
    }

    void CloseQuit()
    {
        if (!quitShade) return;
        quitShade.gameObject.SetActive(false);
        Destroy(quitShade.gameObject);
        quitShade = null;
        if (isActiveAndEnabled && quitToTitle) quitToTitle.Select();
    }
}
