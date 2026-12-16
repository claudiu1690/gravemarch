#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static GMUIKit;

/// Gravemarch UI builder: Title, Create Hero, Options, Credits, Pause, Province result.
public static partial class GMUIBuilder
{
    // ------------------------------------------------------------------ Title

    static void BuildTitle(GMUIRoot root, Transform t)
    {
        var s = Layer("Title", t);
        var ts = s.gameObject.AddComponent<GMTitleScreen>();
        root.title = ts;

        // Gravemarch's title: the menu on a framed indigo banner at the left, under the March Standard;
        // the name stands free over our own world render.
        var body = OakPanel("Panel_Menu", s, false, true);   // the same plate as the Paused menu
        Outer(body).At(0f, 1f, 0f, 1f, 360, -400, 900, 1200);

        var logo = Txt("Label_Logo", s, "Gravemarch", FDisplay, 400, Color.white, TextAlignmentOptions.Left);
        LogoStyle(logo, 0);
        logo.rectTransform.At(0f, 1f, 0f, 1f, 1480, -230, 2300, 480);
        var lr = Rule(s, 1500); lr.anchorMin = lr.anchorMax = new Vector2(0, 1); lr.pivot = new Vector2(0, 0.5f); lr.anchoredPosition = new Vector2(1500, -720);
        lr.GetComponent<Image>().color = Brass;

        string[] labels = { "Continue", "New Game", "Options", "Credits", "Quit" };
        var buttons = new Button[5];
        for (int i = 0; i < 5; i++)
        {
            var go = Men("Buttons/Button_DarkFantasyMenus_Menu_Item_02", body);
            go.name = "Button_" + labels[i].Replace(" ", "");
            var rt = go.RT();
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 0.5f);
            rt.anchoredPosition = new Vector2(190, -230 - i * 190); rt.localScale = Vector3.one * 1.5f;
            rt.sizeDelta = new Vector2(400, 80);
            var lab = SetText(go, "Label_Button_Name", labels[i]);
            if (lab != null) lab.font = FLabel;
            buttons[i] = go.GetComponent<Button>();
        }
        ts.continueGame = buttons[0]; ts.newGame = buttons[1]; ts.options = buttons[2]; ts.credits = buttons[3]; ts.quit = buttons[4];
        GameState.HasSave = false; ts.Refresh();
    }

    // ------------------------------------------------------------------ Options

    static void BuildOptions(GMUIRoot root, Transform t)
    {
        var s = Layer("Options", t);
        var o = s.gameObject.AddComponent<GMOptionsScreen>();
        root.options = o;
        var body = SkullPanel("Panel_Options", s);
        Outer(body).At(0.5f, 0.5f, 0.5f, 0.5f, 0, -20, 2500, 1340);
        Txt("Label_Header", body, "Options", FDisplay, 170, Hex("#F6E7C8")).rectTransform.At(0.5f, 1f, 0, -150, 1600, 200);

        var vol = SettingRow(body, "Settings/Settings_DarkFantasyMenus_Item_Slider_01", "Master volume", -420);
        o.volume = Find<Slider>(vol, "Slider");
        if (o.volume != null) { o.volume.minValue = 0f; o.volume.maxValue = 1f; o.volume.wholeNumbers = false; o.volume.value = 0.8f; }
        o.volumeValue = Find<TMP_Text>(vol, "Label_Value");
        if (o.volumeValue != null) { o.volumeValue.enableAutoSizing = true; o.volumeValue.fontSizeMin = 26; o.volumeValue.fontSizeMax = 48; }
        o.fullscreen = Find<Toggle>(SettingRow(body, "Settings/Settings_DarkFantasyMenus_Item_Toggle_01", "Fullscreen", -580), "Toggle_00");
        o.vsync = Find<Toggle>(SettingRow(body, "Settings/Settings_DarkFantasyMenus_Item_Toggle_01", "Vertical sync", -740), "Toggle_00");
        o.damageNumbers = Find<Toggle>(SettingRow(body, "Settings/Settings_DarkFantasyMenus_Item_Toggle_01", "Damage numbers", -900), "Toggle_00");

        o.back = Btn("Button_Back", body, "Back", 1, 1.5f, 260);
        Place(o.back, 0.5f, 0f, 0, 170);
    }

    static GameObject SettingRow(Transform body, string prefab, string label, float y)
    {
        var go = Men(prefab, body);
        go.name = "Row_" + label.Replace(" ", "");
        var rt = go.RT();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0, y); rt.localScale = Vector3.one * 1.22f;
        var lab = SetText(go, "Label_Button_Name", label);
        if (lab != null) { lab.color = Parch; lab.margin = new Vector4(40, 0, 0, 0); }
        StripSamples(go);
        // The row artwork stays; focus and activation belong to its own sliders and toggles.
        var rowButton = Find<Button>(go, "Button_Menu_Item");
        if (rowButton) rowButton.enabled = false;
        return go;
    }

    // ------------------------------------------------------------------ Credits

    static void BuildCredits(GMUIRoot root, Transform t)
    {
        var s = Layer("Credits", t);
        root.credits = s.gameObject;
        var body = SkullPanel("Panel_Credits", s, null, false);   // no rail on Credits (the owner asked for title, options, pause)
        Outer(body).At(0.5f, 0.5f, 0.5f, 0.5f, 0, -40, 2300, 1560);
        Txt("Label_Header", body, "Credits", FDisplay, 170, Hex("#F6E7C8")).rectTransform.At(0.5f, 1f, 0, -150, 1600, 200);
        string gold = GMUIStyle.Hex(Gold);
        var text = Txt("Label_Body", body,
            "<color=" + gold + ">Gravemarch</color>\nA dark-fantasy action roguelite. Proof of concept.\n\n" +
            "<color=" + gold + ">Art, characters and interface</color>\nSynty Studios: POLYGON, Sidekick and INTERFACE Dark Fantasy packs\n\n" +
            "<color=" + gold + ">Animation</color>\nSynty Studios ANIMATION packs, Kevin Iglesias\n\n" +
            "<color=" + gold + ">Typefaces</color>\nPirata One, Markazi Text and LT Museum, under the SIL Open Font Licence\n\n" +
            "<color=" + gold + ">Engine</color>\nUnity 6",
            FBody, 54, Parch);
        text.Wrap(); text.lineSpacing = -8;
        text.rectTransform.At(0.5f, 1f, 0, -360, 2000, 900);
        root.creditsBack = Btn("Button_Back", body, "Back", 1, 1.5f, 260);
        Place(root.creditsBack, 0.5f, 0f, 0, 160);
    }

    // ------------------------------------------------------------------ Province result

    static void BuildResult(GMUIRoot root, Transform t)
    {
        var s = Layer("Result", t);
        var r = s.gameObject.AddComponent<GMResultScreen>();
        root.result = r;
        var body = BannerPanel("Panel_Result", s, false);
        Outer(body).At(0.5f, 0.5f, 0.5f, 0.5f, 0, -80, 2500, 1690);

        // a cold veil for the defeat version
        var veil = Img("SPR_Sombre", body, null, Hex("#060302B8")); veil.rectTransform.Stretch(-20, -20, -20, -20);
        r.sombreVeil = veil.gameObject;

        // embers rise behind everything on a win
        var em = Node("Embers", body); em.Stretch();
        em.gameObject.AddComponent<RectMask2D>();
        r.embers = new Image[26];
        for (int i = 0; i < r.embers.Length; i++)
        {
            var e = Img("Ember_" + i, em, MenSpr("FX_Glow_Dot_01"), i % 3 == 0 ? Hex("#FFD27A") : Hex("#FF7A2E"));
            if (additive != null) e.material = additive;
            e.rectTransform.At(0.5f, 0.5f, 0, 0, 40, 40);
            r.embers[i] = e;
        }

        // crest reveal on the rail
        var crest = Crest(body, 380); crest.At(0.5f, 1f, 0.5f, 0.5f, 0, 60, 380, 380);
        r.crest = crest; r.crestGroup = crest.gameObject.AddComponent<CanvasGroup>();

        // the stamp
        var stamp = Node("Stamp", body); stamp.At(0.5f, 1f, 0.5f, 0.5f, 0, -330, 1500, 190);
        r.stamp = stamp; r.stampGroup = stamp.gameObject.AddComponent<CanvasGroup>();
        r.stampPlate = Img("SPR_Background", stamp, MenSpr("Frame_Bar_Large_14_Background"), Hex("#A81A2C")); r.stampPlate.type = Image.Type.Sliced; r.stampPlate.rectTransform.Stretch(-30, -30, -30, -30);
        var sf = Img("SPR_Frame", stamp, MenSpr("Frame_Bar_Large_14"), Brass); sf.type = Image.Type.Sliced; sf.rectTransform.Stretch(-30, -30, -30, -30);
        var head = Txt("Label_Stamp", stamp, "PROVINCE TAKEN", FLabel, 110, Parch).Spaced(10);
        head.Fit(70); head.rectTransform.Stretch(150, 0, 150, 0);
        r.heading = head;

        // the province, in large display type
        var name = Node("Province", body); name.At(0.5f, 1f, 0.5f, 0.5f, 0, -570, 2300, 400);
        r.nameGroup = name.gameObject.AddComponent<CanvasGroup>();
        var pn = Txt("Label_Province", name, "Province", FDisplay, 280, Color.white);
        pn.fontSharedMaterial = DisplayShadow;
        pn.Fit(160); pn.rectTransform.At(0.5f, 0.5f, 0, 40, 2300, 300);
        r.provinceLabel = pn;
        r.verdictLabel = Txt("Label_Verdict", name, "", FLabel, 62, Gold);
        r.verdictLabel.rectTransform.At(0.5f, 0f, 0.5f, 0f, 0, -6, 2200, 80);

        // the reward
        var rew = Node("Reward", body); rew.At(0.5f, 1f, 0.5f, 0.5f, 0, -860, 1300, 150);
        r.rewardGroup = rew.gameObject.AddComponent<CanvasGroup>();
        PlateImg("SPR_Plate", rew, "#140C06F2").rectTransform.Stretch();
        var glow = Img("FX_Glow", rew, MenSpr("FX_Glow_01"), Hex("#F2C25A50")); if (additive != null) glow.material = additive; glow.rectTransform.Stretch(-200, -120, -200, -120);
        r.rewardIcon = Img("ICON_Domain", rew, null, Color.white); r.rewardIcon.rectTransform.At(0f, 0.5f, 0f, 0.5f, 60, 0, 110, 110);
        r.rewardLabel = Txt("Label_Reward", rew, "", FLabel, 70, Parch, TextAlignmentOptions.Left);
        r.rewardLabel.rectTransform.At(0f, 0.5f, 0f, 0.5f, 210, 0, 1060, 100);

        // four stats that count up
        var stats = Node("Stats", body); stats.At(0.5f, 1f, 0.5f, 0.5f, 0, -1070, 2200, 200);
        r.statsGroup = stats.gameObject.AddComponent<CanvasGroup>();
        string[] caps = { "TIME", "KILLS", "ELITES SLAIN", "LEVEL REACHED" };
        r.statValues = new TMP_Text[4];
        for (int i = 0; i < 4; i++)
        {
            var tile = Node("Stat_" + i, stats); tile.At(0f, 0.5f, 0f, 0.5f, i * 550 + 15, 0, 520, 200);
            PlateImg("SPR_Plate", tile, "#120A04B0").rectTransform.Stretch();
            var v = Txt("Value", tile, "0", FLabel, 110, Parch); v.fontSharedMaterial = NumberMaterial(); v.rectTransform.At(0.5f, 1f, 0, -8, 500, 130);
            r.statValues[i] = v;
            Txt("Caption", tile, caps[i], FLabel, 34, Dim).Spaced(8).rectTransform.At(0.5f, 0f, 0.5f, 0f, 0, 14, 500, 46);
        }

        // damage share: one bar, split by skill
        var share = Node("DamageShare", body); share.At(0.5f, 1f, 0.5f, 0.5f, 0, -1290, 2200, 170);
        r.shareGroup = share.gameObject.AddComponent<CanvasGroup>();
        Txt("Caption", share, "DAMAGE BY SKILL", FLabel, 34, Dim, TextAlignmentOptions.Left).Spaced(8).rectTransform.At(0f, 1f, 0f, 1f, 4, 0, 800, 44);
        // round 17: the same framed bar as the HUD, the segments clipped to the frame's opening
        var bar = Node("Bar", share); bar.At(0.5f, 1f, 0, -50, 2200, 56);
        var sbg = Img("SPR_Background", bar, DF("Frame_Bar_18_Background"), Hex("#020202E6")); sbg.type = Image.Type.Sliced; sbg.rectTransform.Stretch();
        var sframe = DF("Frame_Bar_18_Variant_01");
        var sspan = FillSpan(bar, sframe, Vector2.zero, Vector2.zero);
        Img("SPR_Track", sspan, null, Hex("#07051490")).rectTransform.Stretch(-60, 0, -60, 0);
        var sfr = Img("SPR_Frame", bar, sframe, Hex("#B8B4B4")); sfr.type = Image.Type.Sliced; sfr.rectTransform.Stretch();
        r.shareSegments = new Image[5];
        r.shareLabels = new TMP_Text[5];
        for (int i = 0; i < 5; i++)
        {
            r.shareSegments[i] = Img("Segment_" + i, sspan, HudSpr("Gradient_Vertical_Solid_01"), Color.white);
            r.shareSegments[i].type = Image.Type.Simple;
            var l = Txt("Label_" + i, share, "", FLabel, 40, Parch, TextAlignmentOptions.Left);
            l.Fit(28); l.rectTransform.At(0f, 0f, 0f, 0f, i * 440 + 4, 0, 430, 56);
            r.shareLabels[i] = l;
        }

        // round 21: what the field gave ("Urns 7 / 12", "Reliquary opened", "The Reaping: 312 kills, +5 Grave-iron")
        var fl = Txt("Label_Field", body, "", FBody, 40, Parch); fl.Wrap(); fl.Fit(32); fl.lineSpacing = -8;
        fl.rectTransform.At(0.5f, 0f, 0.5f, 0.5f, 0, 262, 2200, 96);
        r.fieldLabel = fl;

        var buttons = Node("Buttons", body); buttons.At(0.5f, 0f, 0.5f, 0.5f, 0, 120, 2000, 160);
        r.buttonsGroup = buttons.gameObject.AddComponent<CanvasGroup>();
        r.returnToMap = Btn("Button_Continue", buttons, "Continue to the Map", 2, 1.5f, 460); Place(r.returnToMap, 0.5f, 0.5f, -430, 0);
        r.continuePlates = ButtonPlates(r.returnToMap);
        r.quitToTitle = Btn("Button_QuitToTitle", buttons, "Quit to Title", 1, 1.35f, 340); Place(r.quitToTitle, 0.5f, 0.5f, 520, 0);
    }
}
#endif
