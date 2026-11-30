using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class GMResultScreen
{
    GMMenuStyle ironStyle;
    RectTransform ironWindow, quitShade, runeFinds;
    Image resultShade;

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
        ironWindow = ironStyle.Window(space, "Panel_Result", GMMenuStyle.Medium);
        heading = ironStyle.Title(ironWindow, "VICTORY", 54, 25, 238, 76, 37).GetComponentInChildren<TMP_Text>();
        provinceLabel = ironStyle.Label(ironWindow, "", 316, 27, 716, 74, 34);
        ironStyle.Rule(ironWindow, 54, 104, 992);

        var details = ironStyle.Panel(ironWindow, "Battle results", 54, 124, 992, 548);
        verdictLabel = ironStyle.Label(details, "", 34, 24, 924, 54, 27, GMMenuStyle.Muted);
        var stats = GMMenuStyle.Node(details, "Stats", 26, 82, 940, 111);
        statsGroup = stats.gameObject.AddComponent<CanvasGroup>();
        string[] labels = { "TIME", "KILLS", "ELITES SLAIN", "LEVEL REACHED" };
        for (int i = 0; i < labels.Length; i++)
        {
            var tile = GMMenuStyle.Node(stats, labels[i], 14 + i * 230, 0, 216, 111);
            ironStyle.Label(tile, labels[i], 12, 14, 192, 34, 24, GMMenuStyle.Muted, center: true, name: "Caption");
            statValues[i] = ironStyle.Label(tile, "", 22, 53, 172, 44, 32, center: true, name: "Value");
        }
        fieldLabel = ironStyle.Label(details, "", 34, 199, 924, 67, 24);
        var share = GMMenuStyle.Node(details, "Damage by skill", 26, 270, 940, 155);
        shareGroup = share.gameObject.AddComponent<CanvasGroup>();
        ironStyle.Caption(share, "Damage by skill", 20, 12, 900);
        var track = GMMenuStyle.Node(share, "Damage share", 20, 56, 900, 12);
        GMMenuStyle.Layer(track, null, GMMenuStyle.Track);
        for (int i = 0; i < shareLabels.Length; i++)
        {
            shareSegments[i] = GMMenuStyle.Layer(track, null, Color.white);
            shareLabels[i] = ironStyle.Label(share, "", 20 + i % 3 * 308, 72 + i / 3 * 36, 280, 38, 24);
        }
        runeFinds = GMMenuStyle.Node(details, "Runes found this battle", 26, 430, 940, 108);
        runeFinds.gameObject.SetActive(false);
        var footer = GMMenuStyle.Node(ironWindow, "Result actions", 54, 678, 992, 72);
        buttonsGroup = footer.gameObject.AddComponent<CanvasGroup>();
        returnToMap = ironStyle.Button(footer, "CONTINUE TO MAP", 0, 0, 284, () => GameRequests.ReturnToMap?.Invoke(),
            height: 67, primary: true);
        quitToTitle = ironStyle.Button(footer, "QUIT TO TITLE", 740, 4, 252, AskQuit);
        returnToMap.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = quitToTitle };
        quitToTitle.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = returnToMap };
        crest = stamp = null;
        crestGroup = stampGroup = nameGroup = rewardGroup = null;
        stampPlate = rewardIcon = null;
        rewardLabel = null;
        embers = continuePlates = System.Array.Empty<Image>();
    }

    void AskQuit()
    {
        if (quitShade) return;
        var panel = ironStyle.Dialog(ironWindow.parent, "QUIT TO TITLE", "Return to the title screen?", out quitShade);
        buttonsGroup.interactable = false;
        var keep = ironStyle.Button(panel, "KEEP PLAYING", 99, 264, 270, CloseQuit);
        var leave = ironStyle.Button(panel, "QUIT TO TITLE", 391, 264, 270, () =>
        {
            CloseQuit();
            GameRequests.QuitToTitle?.Invoke();
        });
        keep.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = leave };
        leave.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = keep };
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
