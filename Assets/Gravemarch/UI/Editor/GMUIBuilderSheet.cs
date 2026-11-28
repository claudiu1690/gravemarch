#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMUIKit;

/// Gravemarch UI builder (round 17c): the pause screen. The Paused menu and the Build Sheet in its two layouts
/// (docs/briefs/r17_build_sheet.md), the skill tile (a small card), and the restyled hover panel.
/// Sheet coordinates are from the sheet's top-left, y down (GMBuildSheet.TL).
public static partial class GMUIBuilder
{
    static readonly Color Bronze = new Color32(0xB8, 0x90, 0x5A, 255);
    static readonly Color LabelC = new Color32(0xD8, 0xC3, 0x9A, 255);
    static readonly Color DimC = new Color32(0x8A, 0x75, 0x58, 255);
    static readonly Color ValueC = new Color32(0xFF, 0xF6, 0xE4, 255);

    static void TLb(RectTransform r, float x, float y, float w, float h) { GMBuildSheet.TL(r, x, y, w, h); }

    /// Card cloth layers 1-5, 8, 9 in a clip (colours are set at runtime by GMCloth.Set).
    static GMCloth ClothStack(RectTransform parent, float inset)
    {
        if (grainSpr == null) MakeCardTextures();
        var clip = Node("Cloth", parent); clip.Stretch(inset, inset, inset, inset); clip.gameObject.AddComponent<RectMask2D>();
        var c = clip.gameObject.AddComponent<GMCloth>();
        c.body = Img("SPR_Body", clip, MenSpr("Box_01"), Hex("#2A1A0C")); c.body.type = Image.Type.Sliced; c.body.rectTransform.Stretch(-60, -60, -60, -60);
        c.lit = Img("SPR_LitPool", clip, MenSpr("FX_Glow_01"), Hex("#4A3014D9")); c.lit.type = Image.Type.Simple;
        c.lit.rectTransform.At(0.5f, 0.5f, 0.5f, 0.5f, 0, 0, 1800, 1300);
        c.lowerFall = Img("SPR_LowerFall", clip, MenSpr("Gradient_Vertical_01"), Hex("#0E0804B3")); c.lowerFall.rectTransform.Stretch();
        var grain = Img("SPR_Grain", clip, grainSpr, Color.white); grain.type = Image.Type.Tiled; grain.pixelsPerUnitMultiplier = 0.5f;
        if (multiplyMat != null) grain.material = multiplyMat; else grain.enabled = false;
        grain.rectTransform.Stretch();
        c.wear = Img("SPR_Wear", clip, wearSpr, Hex("#B8905A12")); c.wear.type = Image.Type.Simple; if (additive != null) c.wear.material = additive; c.wear.rectTransform.Stretch(-40, -40, -40, -40);
        c.vignette = Img("SPR_Vignette", clip, MenSpr("Menu_Gradient_Vignette_01"), Hex("#0E0804D9")); c.vignette.rectTransform.Stretch();
        var burn = Img("SPR_EdgeBurn", clip, burnSpr, Hex("#05030A73")); burn.type = Image.Type.Sliced; burn.pixelsPerUnitMultiplier = 96f / 70f; burn.rectTransform.Stretch(-20, -20, -20, -20);
        return c;
    }

    /// A sliced frame (and its _Background as a drop shadow under it), the bar's outer edge on the rect's edge.
    static Image FrameOn(RectTransform parent, string sprite, float mult, Vector4 off, Color tint, out Image shadow)
    {
        shadow = Img("SPR_FrameShadow", parent, MenSpr(sprite + "_Background"), Hex("#05030AD9")); shadow.type = Image.Type.Sliced; shadow.pixelsPerUnitMultiplier = mult;
        shadow.rectTransform.Stretch(-off.x, -off.y - 10, -off.z, -off.w + 10);
        shadow.transform.SetAsFirstSibling();
        var f = Img("SPR_Frame", parent, MenSpr(sprite), tint); f.type = Image.Type.Sliced; f.pixelsPerUnitMultiplier = mult;
        f.rectTransform.Stretch(-off.x, -off.y, -off.z, -off.w);
        return f;
    }

    static void SectionTitle(RectTransform parent, string text, float x, float y)
    {
        var bar = Img("Bar_" + text, parent, null, Bronze); TLb(bar.rectTransform, x, y + 3, 6, 40);
        var t = Txt("Title_" + text.Replace(" ", ""), parent, text, FLabel, 40, LabelC, TextAlignmentOptions.Left).Spaced(8);
        TLb(t.rectTransform, x + 20, y, 1200, 46);
    }

    static Image Recessed(GMBuildSheet sheet, System.Collections.Generic.List<Image> list, RectTransform parent, string name, string text, float x, float y, float w, float h)
    {
        var rt = Node(name, parent); TLb(rt, x, y, w, h);
        var f = Img("SPR_Fill", rt, MenSpr("Box_01"), Hex("#0E0804CC")); f.type = Image.Type.Sliced; f.pixelsPerUnitMultiplier = 2f; f.rectTransform.Stretch();
        list.Add(f);
        var rim = Img("SPR_Rim", rt, rimSpr, new Color(Bronze.r, Bronze.g, Bronze.b, 0.25f)); rim.type = Image.Type.Sliced; rim.rectTransform.Stretch(-4, -4, -4, -4);
        if (text != null) { var t = Txt("Label", rt, text, FBody, 40, DimC); t.rectTransform.Stretch(20, 0, 20, 0); }
        return f;
    }

    static GMHoverTip HoverOn(RectTransform rt)
    {
        var hit = rt.GetComponent<Image>(); if (hit == null) { hit = rt.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0); }
        hit.raycastTarget = true;
        rt.gameObject.AddComponent<Selectable>().transition = Selectable.Transition.None;
        return rt.gameObject.AddComponent<GMHoverTip>();
    }

    // ------------------------------------------------------------------ the pause screen

    static void BuildPause(GMUIRoot root, Transform t)
    {
        var s = Layer("Pause", t);
        var p = s.gameObject.AddComponent<GMPauseScreen>();
        root.pause = p;
        var recessed = new System.Collections.Generic.List<Image>();

        // the Paused menu: the dark oak ground (the owner's pick) and the plate frame; the buttons as they were
        var menu = Node("Panel_Menu", s); menu.At(0.5f, 0.5f, 0.5f, 0.5f, -1440, -40, 800, 1100);
        var menuOak = Node("Ground_Oak", menu); menuOak.Stretch();
        var mcloth = ClothStack(menuOak, 20);
        var mframe = FrameOn(menuOak, "Frame_Box_Medium_02", 1.04f, new Vector4(86, 49, 83, 48), Bronze, out _);
        CrestRail(menu);
        Txt("Label_Header", menu, "Paused", FDisplay, 150, Hex("#F6E7C8")).rectTransform.At(0.5f, 1f, 0, -110, 760, 190);
        p.resume = Btn("Button_Resume", menu, "Resume", 0, 1.5f, 300); Place(p.resume, 0.5f, 1f, 0, -440);
        p.armoury = Btn("Button_Armoury", menu, "Inventory", 1, 1.5f, 300); Place(p.armoury, 0.5f, 1f, 0, -605);
        p.options = Btn("Button_Options", menu, "Options", 1, 1.5f, 300); Place(p.options, 0.5f, 1f, 0, -770);
        p.quitToTitle = Btn("Button_Quit", menu, "Quit to Title", 1, 1.5f, 300); Place(p.quitToTitle, 0.5f, 1f, 0, -935);

        // the Build Sheet: 2800 x 1580, centre (440, 190), so its foot stays 480 above the screen's foot
        var sheetRt = Node("Panel_Build", s); sheetRt.At(0.5f, 0.5f, 0.5f, 0.5f, 440, 190, 2800, 1580);
        var sheet = sheetRt.gameObject.AddComponent<GMBuildSheet>();
        p.sheet = sheet; sheet.hud = root.battle;
        sheet.menuGround = mcloth; sheet.menuFrame = mframe;
        var sheetOak = Node("Ground_Oak", sheetRt); sheetOak.Stretch();
        sheet.ground = ClothStack(sheetOak, 20);
        sheet.groundFrame = FrameOn(sheetOak, "Frame_Box_Large_04", 1.6f, new Vector4(75, 57, 75, 57), Bronze, out _);
        sheet.ground.lit.rectTransform.At(0.5f, 0.5f, 0.5f, 0.5f, 300, -80, 1800, 1100);
        sheet.neutralIcon = Spr("ICON_DarkFantasy_Stat_Strength_01_Stroke");
        var head = Txt("Label_Header", sheetRt, "Your Build", FDisplay, 110, Hex("#F6E7C8"), TextAlignmentOptions.Left);
        TLb(head.rectTransform, 80, 40, 1400, 130);
        sheet.placeLabel = Txt("Label_Place", sheetRt, "", FLabel, 44, Gold, TextAlignmentOptions.Right);
        TLb(sheet.placeLabel.rectTransform, 1520, 70, 1200, 70);
        var div = Img("SPR_Divider", sheetRt, MenSpr("Line_Horizontal_02"), new Color(Bronze.r, Bronze.g, Bronze.b, 0.75f)); div.type = Image.Type.Sliced; div.pixelsPerUnitMultiplier = 2f;
        TLb(div.rectTransform, 80, 173, 2640, 24);

        BuildSheetB(sheet, sheetRt, recessed);
        sheet.recessed = recessed.ToArray();
    }

    static RectTransform EmptySocket(System.Collections.Generic.List<Image> recessed, RectTransform parent, int i)
    {
        var rt = Node("Socket_" + i, parent); TLb(rt, 80, 575, 860, 310);
        var f = Img("SPR_Fill", rt, MenSpr("Box_01"), Hex("#0E0804CC")); f.type = Image.Type.Sliced; f.pixelsPerUnitMultiplier = 2f; f.rectTransform.Stretch(); recessed.Add(f);
        Img("SPR_Rim", rt, rimSpr, new Color(Bronze.r, Bronze.g, Bronze.b, 0.25f)).rectTransform.Stretch(-4, -4, -4, -4);
        var sig = Img("SPR_Sigil", rt, MenSpr("Sigil_Ring_Large_08"), new Color(Bronze.r, Bronze.g, Bronze.b, 0.1f)); sig.preserveAspect = true; sig.rectTransform.At(0.5f, 0.5f, 0, 0, 260, 260);
        Txt("Label", rt, "Empty slot", FBody, 40, DimC).rectTransform.Stretch();
        return rt;
    }

    // ---- Marshal's Ledger

    static void BuildSheetB(GMBuildSheet sheet, RectTransform sheetRt, System.Collections.Generic.List<Image> recessed)
    {
        var b = Node("Layout", sheetRt); b.Stretch();
        sheet.rootB = b.gameObject;
        SectionTitle(b, "YOUR STATS", 80, 205);
        Recessed(sheet, recessed, b, "StatsPanel", null, 80, 260, 820, 600);
        sheet.statsB = new GMBuildSheet.StatRow[14];
        for (int i = 0; i < 14; i++)
        {
            var r = new GMBuildSheet.StatRow();
            r.rt = Node("Stat_" + i, b); TLb(r.rt, 90, 270 + i * 76, 800, 76);
            r.group = r.rt.gameObject.AddComponent<CanvasGroup>();
            r.icon = Img("ICON", r.rt, null, Color.white); r.icon.rectTransform.At(0f, 0.5f, 0f, 0.5f, 14, 0, 44, 44);
            r.label = Txt("Label", r.rt, "", FBody, 40, LabelC, TextAlignmentOptions.Left); r.label.rectTransform.At(0f, 0.5f, 0f, 0.5f, 72, 0, 420, 70);
            r.value = Txt("Value", r.rt, "", FLabel, 46, ValueC, TextAlignmentOptions.Right); ((TextMeshProUGUI)r.value).Fit(34); r.value.rectTransform.At(1f, 0.5f, 1f, 0.5f, -16, 0, 330, 70);
            r.tip = HoverOn(r.rt);
            sheet.statsB[i] = r;
        }
        // round 19: the worn gear, six round sockets with the rarity rim; hovering shows the piece
        SectionTitle(b, "WORN GEAR", 80, 880);
        sheet.gearSockets = new GMItemTile[6];
        for (int i = 0; i < 6; i++)
        {
            var sock = MakeItemTile(b, "Gear_" + GMGear.SlotName(i), 92, true, i);
            sock.RT().At(0f, 1f, 0.5f, 0.5f, 80 + 68 + i * 137, -962, 92, 92);
            sheet.gearSockets[i] = sock;
        }
        SectionTitle(b, "YOUR DOMAIN POINTS", 80, 1065);
        sheet.medalsB = new GMBuildSheet.Medal[Gravemarch.Core.BuildData.Domains.Length];
        for (int i = 0; i < sheet.medalsB.Length; i++)
        {
            var m = new GMBuildSheet.Medal();
            m.rt = Node("Medal_" + i, b); TLb(m.rt, 80, 1110, 253, 190);
            m.group = m.rt.gameObject.AddComponent<CanvasGroup>();
            var md = Node("Medal", m.rt); md.At(0.5f, 1f, 0.5f, 1f, 0, -6, 120, 120);
            m.back = Img("SPR_Back", md, DF("Ring_Small_12_Background"), Color.black); m.back.rectTransform.Stretch(8, 8, 8, 8);
            m.icon = Img("ICON", md, null, Color.white); m.icon.rectTransform.Stretch(26, 26, 26, 26);
            m.ring = Img("SPR_Ring", md, DF("Ring_Small_12_Variant_01"), Color.white); m.ring.rectTransform.Stretch(-12, 0, -12, 0);
            m.badge = PlateImg("Badge", md, "#BE3030F0"); m.badge.rectTransform.At(1f, 0f, 0.5f, 0.5f, -6, 10, 60, 56);
            m.number = Txt("Label_Number", m.badge.transform, "0", FLabel, 40, ValueC); m.number.rectTransform.Stretch();
            m.name = Txt("Label_Name", m.rt, "", FLabel, 36, Color.white); m.name.rectTransform.At(0.5f, 0f, 0.5f, 0f, 0, 6, 250, 46);
            m.tip = HoverOn(m.rt);
            sheet.medalsB[i] = m;
        }
        SectionTitle(b, "YOUR SKILLS", 960, 205);
        sheet.socketsB = new RectTransform[6]; sheet.tilesB = new GMSkillTile[6];
        for (int i = 0; i < 6; i++) sheet.socketsB[i] = EmptySocket(recessed, b, i);
        for (int i = 0; i < 6; i++) sheet.tilesB[i] = MakeTile(b, "TileB_" + i);
        SectionTitle(b, "YOUR PASSIVES", 960, 1215);
        sheet.noPassivesB = Recessed(sheet, recessed, b, "NoPassives", "No passives yet.", 960, 1280, 1760, 110).transform.parent.gameObject;
        sheet.passivesB = new GMBuildSheet.Medal[11];
        for (int i = 0; i < 11; i++)
        {
            var m = new GMBuildSheet.Medal();
            m.rt = Node("Passive_" + i, b); TLb(m.rt, 960 + i * 160, 1280, 150, 210);
            var md = Node("Medal", m.rt); md.At(0.5f, 1f, 0.5f, 1f, 0, 0, 130, 130);
            m.back = Img("SPR_Back", md, MenSpr("Frame_Pentagon_01_Background"), Color.black); m.back.rectTransform.Stretch(6, 6, 6, 6);
            m.icon = Img("ICON", md, null, Color.white); m.icon.rectTransform.Stretch(34, 34, 34, 34);
            m.ring = Img("SPR_Ring", md, MenSpr("Frame_Pentagon_01"), Color.white); m.ring.rectTransform.Stretch();
            m.number = Txt("Label_Value", m.rt, "", FLabel, 36, ValueC); m.number.rectTransform.At(0.5f, 0f, 0.5f, 0f, 0, 14, 150, 50);
            m.tip = HoverOn(m.rt);
            sheet.passivesB[i] = m;
        }
        var kb = new GMBuildSheet.Medal();
        kb.rt = Node("Keystone", b); TLb(kb.rt, 2520, 1262, 200, 240);
        var kmd = Node("Medal", kb.rt); kmd.At(0.5f, 1f, 0.5f, 1f, 0, 0, 170, 170);
        var kglow = Img("FX_Glow", kmd, MenSpr("FX_Glow_01"), Hex("#FF9A2E55")); if (additive != null) kglow.material = additive; kglow.rectTransform.Stretch(-50, -50, -50, -50);
        kb.back = Img("SPR_Back", kmd, DF("Ring_Small_12_Background"), Hex("#3A2408")); kb.back.rectTransform.Stretch(10, 10, 10, 10);
        kb.icon = Img("ICON", kmd, Spr("ICON_DarkFantasy_Map_Star_01_Clean"), Hex("#FFE6A8")); kb.icon.rectTransform.Stretch(44, 44, 44, 44);
        kb.ring = Img("SPR_Ring", kmd, DF("Ring_Small_12_Variant_01"), GMUIStyle.EmberGold); kb.ring.rectTransform.Stretch(-16, 0, -16, 0);
        kb.name = Txt("Label_Name", kb.rt, "", FLabel, 36, Hex("#FFE6A8")); ((TextMeshProUGUI)kb.name).Fit(32); kb.name.rectTransform.At(0.5f, 0f, 0.5f, 0f, 0, 10, 240, 50);
        kb.tip = HoverOn(kb.rt);
        sheet.keystoneB = kb;
    }

    // ---- the skill tile (a small card)

    static GMSkillTile MakeTile(RectTransform parent, string name)
    {
        var rt = Node(name, parent); TLb(rt, 80, 575, 860, 310);
        var hit = rt.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0); hit.raycastTarget = true;
        rt.gameObject.AddComponent<Selectable>().transition = Selectable.Transition.None;   // gamepad focus moves over tiles like hover
        var t = rt.gameObject.AddComponent<GMSkillTile>();
        var c = Node("Content", rt); c.Stretch(); t.content = c;
        t.glow = Img("FX_Glow", c, glowSpr, Hex("#FF9A2E40")); t.glow.type = Image.Type.Sliced; t.glow.pixelsPerUnitMultiplier = 100f / 60f;
        if (additive != null) t.glow.material = additive;
        t.glow.rectTransform.Stretch(-60, -60, -60, -60);
        t.cloth = ClothStack(c, 10);
        t.emblem = Img("SPR_Emblem", t.cloth.transform, null, new Color(1, 1, 1, 0.18f)); t.emblem.preserveAspect = true;
        t.emblem.transform.SetSiblingIndex(t.cloth.vignette.transform.GetSiblingIndex());
        t.emblems = new[] { MenSpr("Greeble_Sword_01"), MenSpr("Icon_Arrow_01"), MenSpr("Sigil_Ring_Large_05"), MenSpr("Sigil_Ring_Large_04"), MenSpr("Shield_03_Background") };
        t.frame = FrameOn(c, "Frame_Box_Medium_02", 1.6f, new Vector4(56, 32, 54, 31), Color.white, out t.frameShadow);
        t.frameShadow.transform.SetSiblingIndex(1);
        t.frameCommon = MenSpr("Frame_Box_Medium_02"); t.frameLegendary = MenSpr("Frame_Box_Large_06");
        t.shadowCommon = MenSpr("Frame_Box_Medium_02_Background"); t.shadowLegendary = MenSpr("Frame_Box_Large_06_Background");
        // icon plate by Form
        t.plate = Node("Icon_Plate", c);
        t.plateBack = Img("SPR_Background", t.plate, DF("Frame_Diamond_01_Background"), Hex("#120A0EF5")); t.plateBack.rectTransform.Stretch();
        t.plateFrame = Img("SPR_Frame", t.plate, DF("Frame_Diamond_04"), Hex("#E2DCDC")); t.plateFrame.rectTransform.Stretch();
        t.icon = Img("ICON", t.plate, null, Color.white); t.icon.rectTransform.Stretch(); t.icon.rectTransform.anchorMin = new Vector2(0.28f, 0.28f); t.icon.rectTransform.anchorMax = new Vector2(0.72f, 0.72f);
        t.plateFrames = new[] { DF("Frame_Diamond_04"), MenSpr("Frame_Triangle_02"), MenSpr("Frame_Ring_03"), DF("Frame_Diamond_04"), MenSpr("Shield_02") };
        t.plateBacks = new[] { DF("Frame_Diamond_01_Background"), MenSpr("Frame_Triangle_02_Background"), MenSpr("Frame_Ring_03_Background"), DF("Frame_Diamond_01_Background"), MenSpr("Shield_02_Background") };
        t.plateTurns = new[] { 0f, 180f, 0f, 0f, 0f };
        // upgrade pips (5 diamonds of 22)
        t.pipRow = Node("Pips", c);
        for (int i = 0; i < 5; i++)
        {
            var sock = Img("Pip_" + i, t.pipRow, HudSpr("Objective_Active_01_Underlay"), Color.black); sock.rectTransform.At(0f, 0.5f, 0.5f, 0.5f, 14 + i * 28, 0, 26, 26);
            var f = Img("Fill", sock.transform, HudSpr("Objective_Active_01_Clean"), Color.white); f.rectTransform.Stretch(3, 3, 3, 3);
            t.pipSockets[i] = sock; t.pipFills[i] = f;
        }
        t.nameLabel = Txt("Label_Name", c, "Skill", FLabel, 54, ValueC, TextAlignmentOptions.Left);
        t.masteryLabel = Txt("Label_Mastery", c, "", FLabel, 36, Gold, TextAlignmentOptions.Left);
        t.divider = Img("SPR_Divider", c, MenSpr("Line_Horizontal_02"), Color.white); t.divider.type = Image.Type.Sliced; t.divider.pixelsPerUnitMultiplier = 2.5f;
        t.sentence = Txt("Label_Sentence", c, "", FBody, 40, Hex("#F1E3C2"), TextAlignmentOptions.TopLeft).Wrap(true); t.sentence.lineSpacing = -8;
        // number panel
        t.panel = Node("Panel", c);
        t.panelFill = Img("SPR_Fill", t.panel, MenSpr("Box_01"), Color.black); t.panelFill.type = Image.Type.Sliced; t.panelFill.pixelsPerUnitMultiplier = 2f; t.panelFill.rectTransform.Stretch();
        t.panelRim = Img("SPR_Rim", t.panel, rimSpr, Color.white); t.panelRim.type = Image.Type.Sliced; t.panelRim.rectTransform.Stretch(-4, -4, -4, -4);
        for (int i = 0; i < 2; i++) t.rules[i] = Img("Rule_" + i, t.panel, null, Color.white);
        for (int i = 0; i < 3; i++)
        {
            t.labels[i] = Txt("Label_Stat_" + i, t.panel, "", FBody, 36, LabelC, TextAlignmentOptions.Left);
            var v = Txt("Value_Stat_" + i, t.panel, "", FLabel, 42, ValueC, TextAlignmentOptions.Right); v.fontSharedMaterial = NumberMaterial(); t.values[i] = v;
        }
        // foot: the Domain on the left, the runes on the right (only when there are runes)
        t.foot = Node("Foot", c);
        t.footPlate = Img("SPR_Fill", t.foot, MenSpr("Box_01"), Color.black); t.footPlate.type = Image.Type.Sliced; t.footPlate.pixelsPerUnitMultiplier = 2f; t.footPlate.rectTransform.Stretch();
        t.footRule = Img("SPR_Rule", t.foot, null, Color.white); t.footRule.rectTransform.anchorMin = new Vector2(0, 1); t.footRule.rectTransform.anchorMax = Vector2.one; t.footRule.rectTransform.pivot = new Vector2(0.5f, 1); t.footRule.rectTransform.sizeDelta = new Vector2(0, 2); t.footRule.rectTransform.anchoredPosition = Vector2.zero;
        t.domainIcon = Img("ICON_Domain", t.foot, null, Color.white); t.domainIcon.rectTransform.At(0f, 0.5f, 0f, 0.5f, 14, 0, 34, 34);
        t.domainLabel = Txt("Label_Domain", t.foot, "", FLabel, 34, Color.white, TextAlignmentOptions.Left); t.domainLabel.rectTransform.At(0f, 0.5f, 0f, 0.5f, 56, 0, 300, 44);
        t.runesLabel = Txt("Label_Runes", t.foot, "", FBody, 34, ValueC, TextAlignmentOptions.Right); t.runesLabel.rectTransform.At(1f, 0.5f, 1f, 0.5f, -14, 0, 1000, 44);
        for (int i = 0; i < 3; i++)
        {
            t.runeGems[i] = Img("Rune_Gem_" + i, t.foot, HudSpr("Objective_Active_01_Clean"), Gold);
            t.runeNames[i] = Txt("Rune_Name_" + i, t.foot, "", FBody, 34, ValueC, TextAlignmentOptions.Left);
        }
        foreach (var g in rt.GetComponentsInChildren<Graphic>(true)) if (g != hit) g.raycastTarget = false;
        return t;
    }

    // ------------------------------------------------------------------ the hover panel (restyled, round 17c)

    static void BuildSkillTip(GMUIRoot root, Transform t)
    {
        var s = Layer("SkillTip", t);
        var cv = s.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = 110;
        var tip = s.gameObject.AddComponent<GMSkillTip>();
        tip.area = s;
        var panel = Node("Panel", s); panel.At(0.5f, 0.5f, 0f, 1f, 0, 0, 620, 300);
        tip.panel = panel;
        tip.fill = Img("SPR_Fill", panel, null, Hex("#0E0804F5")); tip.fill.rectTransform.Stretch(2, 2, 2, 2);   // solid: the tip must never show the sheet through it
        tip.rim = Img("SPR_Rim", panel, rimSpr, Gold); tip.rim.type = Image.Type.Sliced; tip.rim.rectTransform.Stretch(-4, -4, -4, -4);
        tip.title = Txt("Label_Title", panel, "Skill", FLabel, 50, Parch, TextAlignmentOptions.TopLeft).Wrap();
        tip.effect = Txt("Label_Effect", panel, "", FBody, 38, ValueC, TextAlignmentOptions.TopLeft).Wrap(); tip.effect.lineSpacing = -6;
        tip.body = Txt("Label_Body", panel, "", FBody, 38, ValueC, TextAlignmentOptions.TopLeft).Wrap(); tip.body.lineSpacing = -6;
        tip.mastery = Txt("Label_Mastery", panel, "", FBody, 36, ValueC, TextAlignmentOptions.TopLeft).Wrap(); tip.mastery.lineSpacing = -6;
        tip.runes = Txt("Label_Runes", panel, "", FBody, 36, Gold, TextAlignmentOptions.TopLeft).Wrap();
        tip.labels = new TMP_Text[6]; tip.values = new TMP_Text[6];
        for (int k = 0; k < 6; k++)
        {
            tip.labels[k] = Txt("Label_Stat_" + k, panel, "", FBody, 38, LabelC, TextAlignmentOptions.Left);
            var v = Txt("Value_Stat_" + k, panel, "", FLabel, 42, ValueC, TextAlignmentOptions.Right); ((TextMeshProUGUI)v).Fit(32); tip.values[k] = v;
        }
        foreach (var g in s.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        panel.gameObject.SetActive(false);
        root.skillTip = tip;
    }
}
#endif
