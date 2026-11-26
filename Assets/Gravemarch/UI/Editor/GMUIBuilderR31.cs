#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMUIKit;

/// Gravemarch UI (round 31, owner note 17): the "Choose your Sigil" panel. A dark oak menu panel (the Paused menu's
/// family: cloth stack, bronze frame, crest rail) over a warm dark veil; both Sigils side by side in recessed boxes
/// (icon on a ring, name in the Domain's colour, what it does now), and under each its button.
public static partial class GMUIBuilder
{
    static void BuildSigilChoice(GMUIRoot root, Transform t)
    {
        var s = Layer("SigilChoice", t);
        var sc = s.gameObject.AddComponent<GMSigilChoice>();
        root.sigilChoice = sc;
        var panel = Node("Panel", s); panel.Stretch();
        sc.panel = panel.gameObject;
        Veil("Veil", panel, Hex("#070402E0"), true);
        Img("SPR_Vignette", panel, MenSpr("Background_Vignette_01"), Hex("#1C1006C0")).rectTransform.Stretch();

        var body = OakPanel("Panel_Sigil", panel, true, true);
        Outer(body).At(0.5f, 0.5f, 0.5f, 0.5f, 0, -20, 2300, 1400);
        Txt("Label_Header", body, "Choose your Sigil", FDisplay, 140, Hex("#F6E7C8")).rectTransform.At(0.5f, 1f, 0.5f, 1f, 0, -130, 1800, 170);
        var sub = Txt("Label_Sub", body, "You can carry one Sigil. Nothing changes until you choose.", FBody, 52, Parch);
        sub.Wrap(); sub.rectTransform.At(0.5f, 1f, 0.5f, 1f, 0, -355, 1900, 66);   // clear of the heading's descenders and above the boxes

        Column(body, -540, "Offer", out sc.offerTag, out sc.offerRing, out sc.offerIcon, out sc.offerName, out sc.offerLine);
        Column(body, 540, "Current", out sc.currentTag, out sc.currentRing, out sc.currentIcon, out sc.currentName, out sc.currentLine);

        sc.take = Btn("Button_Take", body, "Take", 1, 1.5f, 420); Place(sc.take, 0.5f, 0f, -540, 150);
        sc.keep = Btn("Button_Keep", body, "Keep", 1, 1.5f, 420); Place(sc.keep, 0.5f, 0f, 540, 150);
        sc.takeLabel = Find<TMP_Text>(sc.take.gameObject, "Label_Button");
        sc.keepLabel = Find<TMP_Text>(sc.keep.gameObject, "Label_Button");
        foreach (var l in new[] { sc.takeLabel, sc.keepLabel }) if (l) { l.enableAutoSizing = true; l.fontSizeMin = 26; l.fontSizeMax = 42; }

        panel.gameObject.SetActive(false);
    }

    /// One Sigil: a recessed box 1000 x 700 centred at x, with its tag, icon ring, name and plain line.
    static void Column(RectTransform body, float x, string key, out TMP_Text tag, out Image ring, out Image icon, out TMP_Text name, out TMP_Text line)
    {
        var box = PlateImg("Box_" + key, body, "#0E0804E6");
        box.rectTransform.At(0.5f, 0.5f, 0.5f, 0.5f, x, -90, 1000, 700);
        if (grainSpr == null) MakeCardTextures();
        Texture(box);   // grain, wear, a darker foot and bronze rules: textured, never flat
        Img("SPR_Rim", box.transform, rimSpr, new Color(Bronze.r, Bronze.g, Bronze.b, 0.35f)).rectTransform.Stretch(-4, -4, -4, -4);
        tag = Txt("Label_Tag", box.transform, key == "Offer" ? "THE FALLEN LORD'S SIGIL" : "THE SIGIL YOU CARRY", FLabel, 40, Gold).Spaced(4);
        tag.rectTransform.At(0.5f, 1f, 0.5f, 1f, 0, -30, 940, 60);
        var r = Node("Icon", box.transform); r.At(0.5f, 1f, 0.5f, 1f, 0, -100, 240, 240);
        var disc = Img("SPR_Disc", r, HudSpr("Objective_Active_01_Underlay"), Hex("#0A0604F0")); disc.rectTransform.Stretch();
        ring = Img("SPR_Ring", r, MenSpr("Sigil_Ring_Large_08"), Color.white); ring.preserveAspect = true; ring.rectTransform.Stretch(-20, -20, -20, -20);
        icon = Img("ICON", r, null, Color.white); icon.preserveAspect = true; icon.rectTransform.Stretch(60, 60, 60, 60);
        name = Txt("Label_Name", box.transform, "Sigil", FDisplay, 96, Parch);
        name.rectTransform.At(0.5f, 1f, 0.5f, 1f, 0, -370, 940, 110);
        var lt = Txt("Label_Line", box.transform, "", FBody, 50, Parch, TextAlignmentOptions.Top); line = lt;
        lt.Wrap(); lt.lineSpacing = -6; lt.rectTransform.At(0.5f, 1f, 0.5f, 1f, 0, -490, 900, 190);
    }
}
#endif
