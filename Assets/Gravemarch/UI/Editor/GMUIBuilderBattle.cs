#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static GMUIKit;

/// Gravemarch UI builder: battle HUD, level-up cards and the conquest-map overlay.
public static partial class GMUIBuilder
{
    static Material hudAdditive;

    // ------------------------------------------------------------------ Battle HUD

    static void BuildBattle(GMUIRoot root, Transform t)
    {
        hudAdditive = AssetDatabase.LoadAssetAtPath<Material>(HudRoot + "Materials/MAT_DarkFantasy_HUD_Additive.mat");
        var s = Layer("Battle", t);
        var hud = s.gameObject.AddComponent<GMBattleHud>();
        root.battle = hud;

        // low-health warning: Synty's damage tendrils around the screen edge
        var low = Img("FX_LowHealth", s, Spr("SPR_FX_DarkFantasy_Vignette_Damage_Tendrils_01"), Hex("#FF2A2A"));
        low.type = Image.Type.Simple; low.rectTransform.Stretch();
        hud.lowHealth = low.gameObject.AddComponent<CanvasGroup>();
        hud.lowHealth.alpha = 0f; hud.lowHealth.blocksRaycasts = false; hud.lowHealth.interactable = false;

        // a soft shade behind the bottom and top-left clusters so they read over any battlefield
        var shade = Img("SPR_BottomShade", s, MenSpr("Gradient_Vertical_01"), Hex("#06030890"));
        shade.rectTransform.anchorMin = new Vector2(0, 0); shade.rectTransform.anchorMax = new Vector2(1, 0); shade.rectTransform.pivot = new Vector2(0.5f, 0);
        shade.rectTransform.sizeDelta = new Vector2(0, 620); shade.rectTransform.anchoredPosition = Vector2.zero;

        BuildProvinceBlock(hud, s);
        BuildWarBelt(hud, s);
        BuildBossBar(hud, s);

        foreach (var g in s.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        foreach (var sel in s.GetComponentsInChildren<Selectable>(true)) { sel.interactable = false; sel.transition = Selectable.Transition.None; }
        foreach (var sl in hud.slots) { var hit = sl != null ? sl.GetComponent<Image>() : null; if (hit != null) hit.raycastTarget = true; }

        // damage numbers and banner live on their own layers
        var dl = Layer("DamageNumbers", t);
        var dn = dl.gameObject.AddComponent<GMDamageNumbers>();
        dn.area = dl;
        dn.pool = new TMP_Text[40];
        for (int i = 0; i < dn.pool.Length; i++)
        {
            var tx = Txt("Number_" + i.ToString("00"), dl, "0", FLabel, 60, Parch);
            tx.rectTransform.At(0.5f, 0.5f, 0, 0, 500, 120);
            tx.gameObject.SetActive(false);
            dn.pool[i] = tx;
        }
        root.damageNumbers = dn;

        BuildObjectiveMarker(root, s);
        BuildPlaceMarkers(root, s);
        BuildBanner(root, t);
    }

    /// Round 21 (Core C's places): edge markers for the field's places, the altar's ring, floating place lines.
    static void BuildPlaceMarkers(GMUIRoot root, RectTransform battle)
    {
        var layer = Layer("PlaceMarkers", battle);
        layer.SetSiblingIndex(1);   // over the objective marker, under the HUD clusters
        var pm = layer.gameObject.AddComponent<GMPlaceMarkers>();
        pm.area = layer;
        pm.disc = HudSpr("Circle_01_Med_Clean"); pm.rimSprite = HudSpr("Ring_Medium_01_Clean"); pm.arrow = HudSpr("Arrow_Small_01_Clean");
        pm.urn = Spr("ICON_DarkFantasy_Inventory_Potions_01_Clean"); pm.shrine = Spr("ICON_DarkFantasy_Map_Magic_01_Clean");
        pm.reliquary = Spr("ICON_DarkFantasy_Map_Treasure_01_Clean"); pm.altar = Spr("ICON_DarkFantasy_Stat_Magic_01_Clean");
        pm.captain = Spr("ICON_DarkFantasy_Map_Monster_01_Clean"); pm.warden = Spr("ICON_DarkFantasy_Map_Skull_01_Clean"); pm.gate = Spr("ICON_DarkFantasy_Map_Lock_01_Clean");   // round 31
        pm.font = FLabel; pm.fontMaterial = NumberMaterial();
        var ring = Node("AltarRing", layer); ring.At(0.5f, 0.5f, 0.5f, 0.5f, 0, 0, 170, 170);
        pm.ringBack = Img("SPR_Back", ring, HudSpr("Circle_01_Med_Clean"), Hex("#1A1008D0")); pm.ringBack.rectTransform.Stretch();
        var track = Img("SPR_Track", ring, HudSpr("Ring_Medium_01_Clean"), Hex("#4A3018")); track.rectTransform.Stretch(8, 8, 8, 8);
        pm.ring = Img("SPR_Fill", ring, HudSpr("Ring_Medium_01_Clean"), Hex("#FFE08A")); pm.ring.rectTransform.Stretch(8, 8, 8, 8);
        pm.ring.Filled(Image.FillMethod.Radial360, (int)Image.Origin360.Top, 0f); pm.ring.fillClockwise = true;
        Img("ICON", ring, Spr("ICON_DarkFantasy_Stat_Magic_01_Clean"), Hex("#FFE08A")).rectTransform.Stretch(46, 46, 46, 46);
        pm.ringLabel = Txt("Label", ring, "Stand on the altar", FLabel, 36, Parch); pm.ringLabel.rectTransform.At(0.5f, 0f, 0.5f, 1f, 0, -10, 520, 50);
        pm.ringRoot = ring; ring.gameObject.SetActive(false);
        foreach (var g in layer.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        root.placeMarkers = pm;
    }

    static void BuildObjectiveMarker(GMUIRoot root, RectTransform battle)
    {
        var layer = Layer("ObjectiveMarker", battle);
        layer.SetAsFirstSibling();     // under the HUD clusters, so it can never cover them
        var om = layer.gameObject.AddComponent<GMObjectiveMarker>();
        om.area = layer;
        om.group = layer.gameObject.AddComponent<CanvasGroup>(); om.group.blocksRaycasts = false; om.group.interactable = false;
        var m = Node("Marker", layer); m.At(0.5f, 0.5f, 0, 0, 120, 120);
        var glow = Img("FX_Glow", m, Spr("SPR_FX_DarkFantasy_Glow_01"), new Color(1f, 0.75f, 0.3f, 0.22f)); if (hudAdditive != null) glow.material = hudAdditive; glow.rectTransform.Stretch(-50, -50, -50, -50);
        Img("SPR_Background", m, DF("Frame_Diamond_01_Background"), Hex("#BE3030")).rectTransform.Stretch();
        Img("SPR_Frame", m, DF("Frame_Diamond_04")).rectTransform.Stretch();
        Img("ICON", m, Spr("ICON_DarkFantasy_Map_Flag_01_Clean"), Gold).rectTransform.Stretch(34, 34, 34, 34);
        var arrow = Img("Arrow", m, HudSpr("Arrow_Small_01_Clean"), Gold); arrow.rectTransform.At(0.5f, 0.5f, 105, 0, 70, 70);
        var cap = Txt("Caption", m, "SITE", FLabel, 34, Gold).Spaced(8); cap.fontSharedMaterial = NumberMaterial(); cap.rectTransform.At(0.5f, 0f, 0.5f, 1f, 0, -4, 300, 44);
        om.marker = m; om.arrow = arrow.rectTransform; om.caption = cap.gameObject;
        om.captionLabel = cap; om.icon = m.Find("ICON").GetComponent<Image>();
        om.siteIcon = Spr("ICON_DarkFantasy_Map_Flag_01_Clean"); om.shrineIcon = Spr("ICON_DarkFantasy_Map_Magic_01_Clean");
        foreach (var g in layer.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        root.objectiveMarker = om;
    }

    static void BuildProvinceBlock(GMBattleHud hud, RectTransform s)
    {
        var b = Node("Province", s);
        b.At(0f, 1f, 0f, 1f, 0, 0, 1700, 560);

        var fade = PlateImg("Province_Plate", b, "#1C1440F2"); fade.rectTransform.At(0f, 1f, 0f, 1f, 60, -24, 930, 270);   // keeps name, time and kills readable over snow and fire
        var name = Txt("Label_Province", b, "Province", FDisplay, 130, Hex("#F6E7C8"), TextAlignmentOptions.Left);
        name.Fit(84); name.rectTransform.At(0f, 1f, 0f, 1f, 110, -40, 840, 160);
        hud.provinceLabel = name;

        hud.timerIcon = Img("ICON_Time", b, Spr("ICON_DarkFantasy_Status_Time_01_Underlay"), Hex("#D9D3CB")).gameObject; hud.timerIcon.GetComponent<Image>().rectTransform.At(0f, 1f, 0f, 0.5f, 114, -250, 70, 70);
        var time = Txt("Label_Time", b, "0:00", FLabel, 68, Parch, TextAlignmentOptions.Left);
        time.fontSharedMaterial = NumberMaterial();
        time.rectTransform.At(0f, 1f, 0f, 0.5f, 200, -250, 260, 80);
        hud.timerLabel = time;
        Img("ICON_Kills", b, Spr("ICON_DarkFantasy_Status_Dead_01_Underlay"), Hex("#D9D3CB")).rectTransform.At(0f, 1f, 0f, 0.5f, 470, -250, 70, 70);
        var kills = Txt("Label_Kills", b, "0", FLabel, 68, Parch, TextAlignmentOptions.Left);
        kills.fontSharedMaterial = NumberMaterial();
        kills.rectTransform.At(0f, 1f, 0f, 0.5f, 556, -250, 300, 80);
        hud.killsLabel = kills;
        var killsCap = Txt("Caption_Kills", b, "kills", FBody, 48, Parch, TextAlignmentOptions.Left);
        killsCap.rectTransform.At(0f, 1f, 0f, 0.5f, 720, -254, 200, 70);

        // objective: a plate that fits its contents exactly (text, progress bar, time left), with the quest diamond on its left end
        var pulse = Node("Objective_Pulse", b); pulse.At(0f, 1f, 0f, 0.5f, 96, -415, 1, 1);   // pivot at the icon; plate and icon swell from here
        hud.objectivePulse = pulse;
        var plate = PlateImg("Objective_Plate", pulse, "#140E2CE6");
        plate.rectTransform.At(0.5f, 0.5f, 0f, 0.5f, 84, 0, 1140, 180);
        hud.objectivePlate = plate;
        var flash = PlateImg("Objective_Flash", plate.transform, "#F2C25A00"); flash.rectTransform.Stretch();
        if (hudAdditive != null) flash.material = hudAdditive;
        hud.objectiveFlash = flash;
        var obj = Txt("Label_Objective", plate.transform, "OBJECTIVE", FLabel, 56, Gold, TextAlignmentOptions.Left);
        obj.Fit(28); obj.overflowMode = TextOverflowModes.Overflow; obj.rectTransform.At(0f, 1f, 0f, 1f, 110, -18, 980, 70);   // round 23: shrinks to fit, never cut   // long objectives shrink to fit the plate
        hud.objectiveLabel = obj;
        hud.objectiveFill = Bar("Objective_Bar", plate.transform, 660, 50, Hex("#2FC46B"), out var brt);
        brt.At(0f, 0f, 0f, 0f, 110, 26, 660, 50);
        hud.holdBar = brt.gameObject;
        hud.objectiveBarRT = brt;
        // round 17 (three-act battles): event pips along the hold bar, from GameState.EventTimes / EventNames.
        // The row spans the bar's opening tip to tip, so a pip sits where its moment falls on the filling bar.
        var hole = GMUIMasks.Inner(DF("Frame_Bar_18_Variant_01"));
        var pips = Node("Event_Pips", brt); pips.Stretch(hole.holeLeft, 0, hole.holeRight, 0);
        hud.eventPips = pips;
        hud.eventPipFills = new Image[12];
        for (int i = 0; i < 12; i++)
        {
            var sock = Img("Pip_" + i, pips, HudSpr("Objective_Active_01_Underlay"), Hex("#050305FF"));
            sock.rectTransform.anchorMin = sock.rectTransform.anchorMax = new Vector2(0f, 1f); sock.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            sock.rectTransform.sizeDelta = new Vector2(56, 56); sock.rectTransform.anchoredPosition = new Vector2(0, 0);
            var f = Img("Fill", sock.transform, HudSpr("Objective_Active_01_Clean"), Gold); f.rectTransform.Stretch(8, 8, 8, 8);
            hud.eventPipFills[i] = f;
            sock.gameObject.SetActive(false);
        }
        var ev = Txt("Label_NextEvent", plate.transform, "", FBody, 42, Parch, TextAlignmentOptions.Center);
        ev.rectTransform.At(0f, 0f, 0.5f, 0.5f, 400, 26, 360, 44);
        hud.eventLabel = ev;
        // march: a road from the start to the site. The walked part is gold, the walker moves along it, the site flag waits at the end.
        var road = Node("Objective_Road", plate.transform); road.At(0f, 0f, 0f, 0f, 110, 26, 660, 50);
        hud.roadBar = road.gameObject; hud.roadLength = 600f;
        var track = Img("Road_Track", road, null, Hex("#07051AE0")); track.rectTransform.At(0f, 0.5f, 0f, 0.5f, 0, 0, 600, 20);
        for (int i = 1; i < 6; i++) Img("Road_Mile_" + i, road, null, Hex("#6A5E8C")).rectTransform.At(0f, 0.5f, 0.5f, 0.5f, i * 100, 0, 6, 26).gameObject.SetActive(false);   // round 23: the walls mark the road
        var walked = Img("Road_Walked", road, HudSpr("Gradient_Vertical_Solid_01"), Gold); walked.type = Image.Type.Simple;
        walked.rectTransform.At(0f, 0.5f, 0f, 0.5f, 0, 0, 600, 20); walked.Filled(Image.FillMethod.Horizontal, 0, 0.4f);
        hud.roadFill = walked;
        var site = Node("Road_Site", road); site.At(0f, 0.5f, 0.5f, 0.5f, 632, 0, 66, 66);
        Img("SPR_Background", site, DF("Frame_Diamond_01_Background"), Hex("#BE3030")).rectTransform.Stretch();
        Img("ICON", site, Spr("ICON_DarkFantasy_Map_Flag_01_Clean"), Gold).rectTransform.Stretch(14, 14, 14, 14);
        // round 24: while the site is off screen its pointer lives here, an arrow on the flag turning toward the site
        var sarrow = Img("Site_Arrow", site, HudSpr("Arrow_Small_01_Clean"), Gold); sarrow.rectTransform.At(0.5f, 0.5f, 0, 50, 40, 40);
        sarrow.gameObject.SetActive(false);
        hud.roadSiteArrow = sarrow.rectTransform;
        // the walker is drawn under the walls so a wall's lock or key always reads
        var walker = Img("Road_Walker", road, HudSpr("Objective_Active_01_Clean"), Parch);
        walker.rectTransform.At(0f, 0.5f, 0.5f, 0.5f, 0, 0, 52, 52);
        hud.roadWalker = walker.rectTransform;
        // round 23 (spec section 2): the three rune walls on the road, at GameState.MarchWalls01 (default 55/110/165 of 220 m)
        hud.roadWalls = new RectTransform[3]; hud.roadWallPlates = new Image[3]; hud.roadWallIcons = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var w = Node("Road_Wall_" + i, road); w.At(0f, 0.5f, 0.5f, 0.5f, (i + 1) * 150, 0, 66, 66);
            hud.roadWallPlates[i] = Img("SPR_Plate", w, DF("Frame_Diamond_01_Background"), Hex("#3A2A1C")); hud.roadWallPlates[i].rectTransform.Stretch();
            Img("SPR_Frame", w, DF("Frame_Diamond_04"), Hex("#C8B898")).rectTransform.Stretch();
            hud.roadWallIcons[i] = Img("ICON", w, Spr("ICON_DarkFantasy_Map_Lock_01_Clean"), Parch); hud.roadWallIcons[i].rectTransform.Stretch(13, 13, 13, 13);
            hud.roadWalls[i] = w;
        }
        hud.wallClosed = Spr("ICON_DarkFantasy_Map_Lock_01_Clean"); hud.wallOpen = Spr("ICON_DarkFantasy_Map_Key_01_Clean");
        road.gameObject.SetActive(false);
        var left = Txt("Label_ObjectiveTime", plate.transform, "", FLabel, 46, Parch, TextAlignmentOptions.Left); left.Fit(32);   // round 26: "Wave 20 of 20" shrinks to fit
        left.rectTransform.At(0f, 0f, 0f, 0f, 800, 20, 320, 62);
        hud.objectiveTimeLabel = left;
        hud.roadRT = road;

        // round 26: the Arena's active wagers, one small mark each under the objective plate (VFX's mark + a short name)
        var wr = Node("Wager_Marks", b); wr.At(0f, 1f, 0f, 0.5f, 150, -560, 1100, 80);
        hud.wagerRow = wr.gameObject; hud.wagerSlots = new GameObject[3]; hud.wagerLabels = new TMP_Text[3]; hud.wagerMarks = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var w = PlateImg("Wager_" + i, wr, "#1C1440F2"); w.rectTransform.At(0f, 0.5f, 0f, 0.5f, i * 360, 0, 340, 76);
            // the curse's mark is VFX's (GMFxArena.Mark, one plain look per curse), set at run time
            var mk = Img("Mark", w.transform, null, Color.white); mk.preserveAspect = true; mk.rectTransform.At(0f, 0.5f, 0.5f, 0.5f, 44, 0, 64, 64);
            hud.wagerMarks[i] = mk;
            var wl = Txt("Label", w.transform, "Swift foes", FLabel, 36, Parch, TextAlignmentOptions.Left); wl.Fit(26);
            wl.rectTransform.At(0f, 0.5f, 0f, 0.5f, 86, 0, 240, 60);
            hud.wagerSlots[i] = w.gameObject; hud.wagerLabels[i] = wl;
            w.gameObject.SetActive(false);
        }
        wr.gameObject.SetActive(false);

        // round 17: the shrine prompt under the objective, while GameState.ShrineActive
        var sh = PlateImg("Shrine_Plate", b, "#1C1440F2"); sh.rectTransform.At(0f, 1f, 0f, 0.5f, 150, -575, 820, 84);
        Img("ICON", sh.transform, Spr("ICON_DarkFantasy_Map_Magic_01_Clean"), Gold).rectTransform.At(0f, 0.5f, 0f, 0.5f, 18, 0, 56, 56);
        var shl = Txt("Label_Shrine", sh.transform, "Shrine: 0 / 25 kills", FLabel, 42, Parch, TextAlignmentOptions.Left); shl.Fit(30);
        shl.rectTransform.At(0f, 0.5f, 0f, 0.5f, 90, 0, 500, 70);
        hud.shrineLabel = shl;
        var sht = Txt("Label_ShrineTime", sh.transform, "", FLabel, 42, Gold, TextAlignmentOptions.Right); sht.fontSharedMaterial = NumberMaterial();
        sht.rectTransform.At(1f, 0.5f, 1f, 0.5f, -24, 0, 210, 70);
        hud.shrineTimeLabel = sht;
        var shr = Rule(sh.transform, 100); shr.anchorMin = new Vector2(0.04f, 0); shr.anchorMax = new Vector2(0.96f, 0); shr.sizeDelta = new Vector2(0, 5); shr.anchoredPosition = new Vector2(0, 7); shr.GetComponent<Image>().color = Gold;
        hud.shrinePlate = sh.gameObject;
        sh.gameObject.SetActive(false);
        var rp = PlateImg("Reaping_Plate", b, "#3A0A10F2"); rp.rectTransform.At(0f, 1f, 0f, 0.5f, 150, -575, 820, 84);
        Img("ICON", rp.transform, Spr("ICON_DarkFantasy_Status_Dead_01_Clean"), Gold).rectTransform.At(0f, 0.5f, 0f, 0.5f, 18, 0, 56, 56);
        var rpl = Txt("Label_Reaping", rp.transform, "Reaping: 0 kills, 0 Grave-iron", FLabel, 40, Parch, TextAlignmentOptions.Left); rpl.Fit(30);
        rpl.rectTransform.At(0f, 0.5f, 0f, 0.5f, 90, 0, 520, 70);
        var rpt = Txt("Label_ReapingTime", rp.transform, "", FLabel, 42, Gold, TextAlignmentOptions.Right); rpt.fontSharedMaterial = NumberMaterial();
        rpt.rectTransform.At(1f, 0.5f, 1f, 0.5f, -24, 0, 190, 70);
        var rpr = Rule(rp.transform, 100); rpr.anchorMin = new Vector2(0.04f, 0); rpr.anchorMax = new Vector2(0.96f, 0); rpr.sizeDelta = new Vector2(0, 5); rpr.anchoredPosition = new Vector2(0, 7); rpr.GetComponent<Image>().color = Gold;
        hud.reapingPlate = rp.gameObject; hud.reapingLabel = rpl; hud.reapingTimeLabel = rpt;
        rp.gameObject.SetActive(false);
        var icon = Node("Objective_Icon", pulse); icon.At(0.5f, 0.5f, 0.5f, 0.5f, 0, 0, 170, 170);
        hud.objectiveIconPlate = Img("SPR_Background", icon, DF("Frame_Diamond_01_Background"), Hex("#BE3030")); hud.objectiveIconPlate.rectTransform.Stretch();
        Img("SPR_Frame", icon, DF("Frame_Diamond_04")).rectTransform.Stretch();
        hud.objectiveIcon = Img("ICON", icon, Spr("ICON_DarkFantasy_Map_Flag_01_Clean"), Gold); hud.objectiveIcon.rectTransform.Stretch(48, 48, 48, 48);
        hud.marchIcon = Spr("ICON_DarkFantasy_Map_Flag_01_Clean"); hud.ambushIcon = Spr("ICON_DarkFantasy_Status_Attack_01_Clean");
    }

    static void BuildDomainColumn(GMBattleHud hud, RectTransform s)
    {
        var col = Node("Domains", s);
        col.At(1f, 1f, 1f, 1f, 0, 0, 640, 860);
        var back = Img("SPR_Background", col, MenSpr("Gradient_Horizontal_01"), Hex("#070408D8"));
        back.rectTransform.Stretch(); back.rectTransform.localScale = new Vector3(-1, 1, 1);
        var head = Txt("Label_Header", col, "Domains", FDisplay, 84, Hex("#F6E7C8"), TextAlignmentOptions.Right);
        head.rectTransform.At(1f, 1f, 1f, 1f, -90, -50, 500, 100);
        hud.ranks = new GMDomainRank[Gravemarch.Core.BuildData.Domains.Length];
        for (int i = 0; i < hud.ranks.Length; i++)
        {
            var d = Gravemarch.Core.BuildData.Domains[i];
            var c = GMUIStyle.DomainColor(d);
            var row = Node("Rank_" + d, col);
            row.At(1f, 1f, 1f, 1f, -80, -170 - i * 108, 480, 100);
            var r = row.gameObject.AddComponent<GMDomainRank>();
            r.domain = d; r.group = row.gameObject.AddComponent<CanvasGroup>();
            var plate = Node("Plate", row); plate.At(1f, 0.5f, 1f, 0.5f, 0, 0, 96, 96);
            Img("SPR_Background", plate, DF("Frame_Diamond_01_Background"), new Color(c.r * 0.5f, c.g * 0.5f, c.b * 0.5f, 1f)).rectTransform.Stretch();
            Img("SPR_Frame", plate, DF("Frame_Diamond_04"), Hex("#D8D2D2")).rectTransform.Stretch();
            r.rankLabel = Txt("Label_Rank", plate, "0", FLabel, 50, Color.white); r.rankLabel.rectTransform.Stretch();
            r.icon = Img("ICON", row, GMUIStyle.DomainIcon(d), c); r.icon.rectTransform.At(1f, 0.5f, 1f, 0.5f, -120, 0, 78, 78);
            r.nameLabel = Txt("Label_Name", row, d.ToString(), FLabel, 52, c, TextAlignmentOptions.Right);
            r.nameLabel.rectTransform.At(1f, 0.5f, 1f, 0.5f, -220, 0, 260, 80);
            hud.ranks[i] = r;
        }
    }

    /// When true, the automatic abilities are drawn as "charge lanes" (the alternative mock-up) and not as round sockets.
    public static bool AltAbilityLanes;

    /// The War Belt (the owner's choice, 2026-11-19): one belt at the bottom centre.
    /// The centre holds what the player PRESSES (Lord's Sigil, flask, roll), framed, each with its key.
    /// The automatic abilities sit either side as round sockets with no frame and no key: a cooldown sweep,
    /// a flash when one fires, and its level as small pips. Health and experience run under everything.
    static void BuildWarBelt(GMBattleHud hud, RectTransform s)
    {
        var belt = Node("WarBelt", s);
        belt.At(0.5f, 0f, 0.5f, 0f, 0, 0, 2600, 560);

        // ---- the framed centre: the three things you press
        var frame = Node("Pressed", belt); frame.At(0.5f, 0f, 0.5f, 0f, 0, 190, 900, 250);
        var fbg = Img("SPR_Background", frame, DF("Frame_HotBar_01_Background"), Hex("#1C1436F2")); fbg.type = Image.Type.Sliced; fbg.rectTransform.Stretch(-70, -40, -70, -40);
        var ffr = Img("SPR_Frame", frame, DF("Frame_HotBar_01"), Hex("#D1D1D1")); ffr.type = Image.Type.Sliced; ffr.rectTransform.Stretch(-70, -40, -70, -40);
        BuildSigil(hud, frame);

        var f = Node("Flask", frame); f.At(0.5f, 0.5f, 0.5f, 0.5f, -300, 6, 170, 170);
        Img("SPR_Flask_Empty", f, DF("Flask_03_Glass"), Hex("#3A0A10E6")).rectTransform.Stretch();
        Img("SPR_Flask_Body", f, DF("Flask_03_Body"), Color.white).rectTransform.Stretch();
        var ff = Img("SPR_Flask_Fill", f, DF("Flask_03_Glass"), Hex("#FF4A3AC8")); ff.type = Image.Type.Simple;
        ff.rectTransform.Stretch(); ff.Filled(Image.FillMethod.Vertical, (int)Image.OriginVertical.Bottom, 0.5f);
        hud.flaskFill = ff;
        hud.flaskPips = PipRow(f, 5, Hex("#FF5A4A"), 104);
        var fkp = PlateImg("Key_Plate", f, "#BE3030F6"); fkp.rectTransform.At(0.5f, 0f, 0.5f, 0.5f, 0, -12, 84, 62);
        hud.flaskKey = Txt("Label_Key", fkp.transform, "X", FLabel, 40, Parch); ((TextMeshProUGUI)hud.flaskKey).Fit(22); hud.flaskKey.rectTransform.Stretch(4, 0, 4, 0);

        var d = Node("Roll", frame); d.At(0.5f, 0.5f, 0.5f, 0.5f, 300, 6, 150, 150);
        Img("SPR_Background", d, DF("Ring_Small_12_Background"), Hex("#10283CF2")).rectTransform.Stretch();
        Img("ICON", d, Spr("ICON_DarkFantasy_Stat_Speed_01_Stroke"), Hex("#8FE0FF")).rectTransform.Stretch(32, 32, 32, 32);
        Img("SPR_Frame", d, DF("Ring_Small_12_Variant_01"), Hex("#C9C4C4")).rectTransform.Stretch(-18, 0, -18, 0);
        hud.dodgePips = PipRow(d, 4, Hex("#8FE0FF"), 104);
        var dkp = PlateImg("Key_Plate", d, "#BE3030F6"); dkp.rectTransform.At(0.5f, 0f, 0.5f, 0.5f, 0, -22, 160, 62);
        hud.dodgeKey = Txt("Label_Key", dkp.transform, "SPACE", FLabel, 34, Parch); ((TextMeshProUGUI)hud.dodgeKey).Fit(20); hud.dodgeKey.rectTransform.Stretch(4, 0, 4, 0);

        // ---- the automatic abilities, three each side. Round 17: they sit in their own nested canvas, lifted above the
        // dim while paused or levelling up (GMBattleHud.Refresh) so the mouse can hover them for their numbers.
        var sockets = Node("Sockets", belt); sockets.Stretch();
        hud.socketsCanvas = sockets.gameObject.AddComponent<Canvas>(); hud.socketsCanvas.overrideSorting = false;
        hud.socketsRaycaster = sockets.gameObject.AddComponent<GraphicRaycaster>(); hud.socketsRaycaster.enabled = false;
        hud.slots = new GMSkillSlot[6];
        for (int i = 0; i < 6; i++)
        {
            bool leftSide = i < 3;
            int k = leftSide ? 2 - i : i - 3;            // 0 = nearest the centre
            if (AltAbilityLanes)
            {
                hud.slots[i] = MakeLane(belt, i);
                hud.slots[i].RT().At(0.5f, 0f, leftSide ? 1f : 0f, 0.5f, leftSide ? -590 : 590, 390 - k * 92, 520, 80);
            }
            else
            {
                hud.slots[i] = MakeSocket(sockets, i);
                hud.slots[i].RT().At(0.5f, 0f, 0.5f, 0.5f, (leftSide ? -1 : 1) * (640 + k * 176), 330, 136, 136);
            }
        }
        var cap = Txt("Caption_Auto", belt, "FIRING ON THEIR OWN", FLabel, 30, Parch).Spaced(6); cap.fontSharedMaterial = NumberMaterial();
        cap.rectTransform.At(0.5f, 0f, 0.5f, 0.5f, -816, AltAbilityLanes ? 452 : 436, 600, 40);

        // ---- health across the belt, experience as a thin line under it, the level at its left end
        var hp = Bar("Health", belt, 1700, 64, Hex("#D8242E"), out var hrt); hrt.At(0.5f, 0f, 0.5f, 0f, 0, 78, 1700, 64);
        hud.healthFill = hp;
        var ht = Txt("Label_Health", hrt, "0", FLabel, 44, Parch); ht.fontSharedMaterial = NumberMaterial(); ht.rectTransform.Stretch();
        hud.healthLabel = ht;
        var xp = Bar("Experience", belt, 1700, 30, Gold, out var xrt); xrt.At(0.5f, 0f, 0.5f, 0f, 0, 40, 1700, 30);
        hud.xpFill = xp;
        var lv = Txt("Label_Level", belt, "Level 1", FLabel, 44, Gold, TextAlignmentOptions.Right); lv.fontSharedMaterial = NumberMaterial();
        lv.rectTransform.At(0.5f, 0f, 1f, 0.5f, -880, 86, 360, 60);
        hud.levelLabel = lv;
        // round 31 (The Rounds): "Lit ground: +25% XP" over the bars' right end, while the hero is near the main lit ground
        var gr = belt.gameObject.AddComponent<GMGrounds>();
        var lx = Img("LitGround_XP", belt, null, Hex("#1A1008E8")); lx.rectTransform.At(0.5f, 0f, 1f, 0.5f, 850, 146, 520, 52);   // just above the health bar's right end (clear of the auto-aim chip)
        var lxo = lx.gameObject.AddComponent<Outline>(); lxo.effectColor = Hex("#FFE08A"); lxo.effectDistance = new Vector2(2, -2);
        var lxl = Txt("Label", lx.transform, GMGrounds.LitXp, FLabel, 36, Hex("#FFE08A")); lxl.Fit(24); lxl.rectTransform.Stretch(10, 0, 10, 0);
        gr.litXp = lx.gameObject; gr.litXpLabel = lxl; lx.gameObject.SetActive(false);
        // the one-line message when a ground lights (3 s), top centre below the boss bar and Core's banner: a textured plate
        var hudRoot = (RectTransform)belt.parent;
        var gl = PlateImg("Ground_Line", hudRoot, "#140C06EC"); gl.rectTransform.At(0.5f, 1f, 0.5f, 1f, 0, -840, 2000, 120);   // under Core's banner band
        Texture(gl);
        var glo = gl.gameObject.AddComponent<Outline>(); glo.effectColor = new Color(1f, 0.88f, 0.54f, 0.7f); glo.effectDistance = new Vector2(3, -3);
        var gll = Txt("Label", gl.transform, "", FBody, 60, Hex("#FFE9B8")); gll.Fit(30); gll.rectTransform.Stretch(40, 6, 40, 6);
        gr.linePlate = gl.rectTransform; gr.lineLabel = gll; gl.gameObject.SetActive(false);

        // round 30: the Hexed status, a violet plate just above the health bar's left end (GameState.Hexed / HexedLeft)
        var hx = Img("Status_Hexed", belt, null, Hex("#1E0F33F2")); hx.rectTransform.At(0.5f, 0f, 0f, 0.5f, -1240, 176, 760, 68);
        var hxe = hx.gameObject.AddComponent<Outline>(); hxe.effectColor = Hex("#B48CFF"); hxe.effectDistance = new Vector2(3, -3);   // a thin violet edge
        Img("ICON", hx.transform, Spr("ICON_DarkFantasy_Status_Cursed_02_Stroke"), Hex("#C9A0FF")).rectTransform.At(0f, 0.5f, 0f, 0.5f, 12, 0, 46, 46);
        var hxl = Txt("Label", hx.transform, "Hexed: you take 20% more damage.", FLabel, 32, Parch, TextAlignmentOptions.Left); hxl.Fit(24);
        hxl.rectTransform.At(0f, 0.5f, 0f, 0.5f, 68, 0, 580, 56);
        var hxt = Txt("Label_Left", hx.transform, "5 s", FLabel, 34, Gold, TextAlignmentOptions.Right); hxt.fontSharedMaterial = NumberMaterial();
        hxt.rectTransform.At(1f, 0.5f, 1f, 0.5f, -20, 0, 90, 56);
        hud.hexedPlate = hx.gameObject; hud.hexedLeft = hxt;
        hx.gameObject.SetActive(false);

        // auto-aim: a small tag at the right end of the bars, dim when it is off
        var aa = PlateImg("AutoAim", belt, "#1C1440F2");
        aa.rectTransform.At(0.5f, 0f, 0f, 0.5f, 880, 78, 420, 72);
        hud.autoAim = aa.gameObject.AddComponent<CanvasGroup>();
        Img("ICON", aa.transform, Spr("ICON_DarkFantasy_Map_Target_01_Clean"), Gold).rectTransform.At(0f, 0.5f, 0f, 0.5f, 14, 0, 52, 52);
        hud.autoAimLabel = Txt("Label", aa.transform, "AUTO-AIM ON", FLabel, 34, Parch, TextAlignmentOptions.Left);
        hud.autoAimLabel.rectTransform.At(0f, 0.5f, 0f, 0.5f, 78, 0, 270, 56);
        var fk = PlateImg("Key_Plate", aa.transform, "#BE3030F6"); fk.rectTransform.At(1f, 0.5f, 1f, 0.5f, -10, 0, 54, 54);
        Txt("Label_Key", fk.transform, "F", FLabel, 34, Parch).rectTransform.Stretch();
    }

    /// A round socket for an automatic ability: no frame, no key.
    static GMSkillSlot MakeSocket(Transform parent, int i)
    {
        var rt = Node("Auto_" + i, parent);
        var slot = rt.gameObject.AddComponent<GMSkillSlot>();
        slot.group = rt.gameObject.AddComponent<CanvasGroup>();
        rt.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);   // the hover target (raycast on only while lifted)
        var flash = Img("FX_Fired", rt, Spr("SPR_FX_DarkFantasy_Glow_01"), new Color(1f, 0.9f, 0.6f, 0f)); if (hudAdditive != null) flash.material = hudAdditive;
        flash.rectTransform.Stretch(-50, -50, -50, -50);
        slot.fireFlash = flash;
        var ev = Img("FX_Evolved", rt, Spr("SPR_FX_DarkFantasy_Glow_01"), new Color(1f, 0.6f, 0.2f, 0.45f)); if (hudAdditive != null) ev.material = hudAdditive;
        ev.rectTransform.Stretch(-30, -30, -30, -30);
        slot.evolvedGlow = ev;
        slot.backdrop = Img("SPR_Disc", rt, HudSpr("Circle_01_Med_Clean"), Hex("#201838")); slot.backdrop.rectTransform.Stretch();
        slot.icon = Img("ICON", rt, null, Color.white); slot.icon.rectTransform.Stretch(30, 30, 30, 30);
        slot.cooldown = Img("SPR_Cooldown", rt, HudSpr("Circle_01_Med_Clean"), new Color(0.02f, 0.01f, 0.05f, 0.82f)); slot.cooldown.rectTransform.Stretch();
        slot.cooldown.Filled(Image.FillMethod.Radial360, (int)Image.Origin360.Top, 0f); slot.cooldown.fillClockwise = false;
        Img("SPR_Rim", rt, HudSpr("Ring_Medium_01_Clean"), Hex("#E8D8B0C0")).rectTransform.Stretch(-8, -8, -8, -8);
        slot.levelPips = LevelPips(rt, 0.5f, -26, 22, 30);
        return slot;
    }

    /// The alternative: a "charge lane" per ability. A small round icon, then a bar that fills until the ability fires.
    static GMSkillSlot MakeLane(Transform parent, int i)
    {
        var rt = Node("Auto_" + i, parent);
        var slot = rt.gameObject.AddComponent<GMSkillSlot>();
        slot.group = rt.gameObject.AddComponent<CanvasGroup>();
        PlateImg("SPR_Lane", rt, "#140E2CE0").rectTransform.Stretch();
        var disc = Node("Disc", rt); disc.At(0f, 0.5f, 0f, 0.5f, 8, 0, 66, 66);
        var flash = Img("FX_Fired", disc, Spr("SPR_FX_DarkFantasy_Glow_01"), new Color(1f, 0.9f, 0.6f, 0f)); if (hudAdditive != null) flash.material = hudAdditive;
        flash.rectTransform.Stretch(-36, -36, -36, -36);
        slot.fireFlash = flash;
        slot.backdrop = Img("SPR_Disc", disc, HudSpr("Circle_01_Med_Clean"), Hex("#201838")); slot.backdrop.rectTransform.Stretch();
        slot.icon = Img("ICON", disc, null, Color.white); slot.icon.rectTransform.Stretch(14, 14, 14, 14);
        var track = Img("Charge_Track", rt, null, Hex("#050310F0")); track.rectTransform.At(0f, 0.5f, 0f, 0.5f, 88, 10, 416, 22);
        slot.cooldownBar = Img("Charge_Fill", track.transform, HudSpr("Box_White_01"), Gold); slot.cooldownBar.type = Image.Type.Simple;
        slot.cooldownBar.rectTransform.Stretch(2, 2, 2, 2); slot.cooldownBar.Filled(Image.FillMethod.Horizontal, 0, 1f);
        slot.levelPips = LevelPips(rt, 0f, 100, 14, 20);
        foreach (var p in slot.levelPips) { p.rectTransform.anchorMin = p.rectTransform.anchorMax = new Vector2(0f, 0f); }
        return slot;
    }

    /// Five small diamonds in a row under (or inside) a socket; gold up to the ability's level.
    static Image[] LevelPips(RectTransform parent, float anchorX, float x0, float y, float size)
    {
        var pips = new Image[5];
        for (int p = 0; p < 5; p++)
        {
            var im = Img("Level_" + p, parent, HudSpr("Objective_Active_01_Clean"), Gold);
            float x = anchorX > 0.25f ? (p - 2) * (size - 2f) : x0 + p * (size - 2f);
            im.rectTransform.At(anchorX, 0f, 0.5f, 0.5f, x, anchorX > 0.25f ? x0 : y, size, size);
            pips[p] = im;
        }
        return pips;
    }

    /// The Lord's Sigil: the only spell the player presses (R or right mouse), in the middle of the framed centre.
    static void BuildSigil(GMBattleHud hud, RectTransform parent)
    {
        var u = Node("LordSigil", parent);
        u.At(0.5f, 0.5f, 0.5f, 0.5f, 0, 40, 260, 260);
        var glow = Img("FX_Ready", u, Spr("SPR_FX_DarkFantasy_Glow_01"), new Color(1f, 0.82f, 0.4f, 0.45f));
        if (hudAdditive != null) glow.material = hudAdditive;
        glow.rectTransform.Stretch(-60, -60, -60, -60);
        hud.sigilReadyGlow = glow;
        Img("SPR_Background", u, DF("Ring_Small_12_Background"), Hex("#1C1440F6")).rectTransform.Stretch(10, 10, 10, 10);

        var owned = Node("Owned", u); owned.Stretch();
        Img("SPR_Sigil", owned, Spr("SPR_FX_DarkFantasy_Sigil_Ring_Medium_02"), new Color(0.95f, 0.88f, 0.7f, 0.55f)).rectTransform.Stretch(28, 28, 28, 28);
        hud.sigilIcon = Img("ICON", owned, GMUIStyle.DomainIcon(Domain.Bone), GMUIStyle.DomainColor(Domain.Bone)); hud.sigilIcon.rectTransform.Stretch(78, 78, 78, 78);
        var cd = Img("SPR_Cooldown", owned, DF("Ring_Small_12_Background"), new Color(0.02f, 0.01f, 0.05f, 0.9f));
        cd.rectTransform.Stretch(10, 10, 10, 10);
        cd.Filled(Image.FillMethod.Radial360, (int)Image.Origin360.Top, 0.4f); cd.fillClockwise = false;
        hud.sigilCooldown = cd;
        hud.sigilOwned = owned.gameObject;

        var locked = Node("Locked", u); locked.Stretch();
        Img("ICON_Lock", locked, Spr("ICON_DarkFantasy_Map_Lock_01_Clean"), Hex("#8E86B0")).rectTransform.Stretch(84, 84, 84, 84);
        hud.sigilLocked = locked.gameObject;

        Img("SPR_Track", u, DF("Ring_Small_12_Variant_01"), Hex("#4A3C40")).rectTransform.Stretch(-34, 0, -34, 0);
        var fill = Img("SPR_Charge", u, DF("Ring_Small_12_Variant_01"), Hex("#FFD27A"));
        fill.rectTransform.Stretch(-34, 0, -34, 0);
        fill.Filled(Image.FillMethod.Radial360, (int)Image.Origin360.Bottom, 1f);
        hud.sigilCharge = fill;

        var cap = Txt("Label_Name", u, "LORD\u2019S SIGIL", FLabel, 34, Parch).Spaced(6); cap.fontSharedMaterial = NumberMaterial();
        cap.Fit(24); cap.rectTransform.At(0.5f, 1f, 0.5f, 0.5f, 0, 78, 620, 44);
        hud.sigilName = cap;
        hud.sigilState = Txt("Label_State", u, "READY", FLabel, 42, Gold); hud.sigilState.fontSharedMaterial = NumberMaterial();
        hud.sigilState.rectTransform.At(0.5f, 1f, 0.5f, 0.5f, 0, 34, 500, 50);
        var plate = PlateImg("Key_Plate", u, "#BE3030F6");
        plate.rectTransform.At(0.5f, 0f, 0.5f, 0.5f, 0, -8, 230, 66);
        Txt("Label_Key", plate.transform, "R / RMB", FLabel, 40, Parch).rectTransform.Stretch();
        hud.sigilKeyPlate = plate.gameObject;
    }

    static Image[] PipRow(RectTransform parent, int count, Color color, float y)
    {
        var row = Node("Pips", parent);
        row.At(0.5f, 0.5f, 0, y, 240, 40);
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleCenter; h.spacing = -6; h.childControlWidth = false; h.childControlHeight = false; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
        var pips = new Image[count];
        for (int i = 0; i < count; i++)
        {
            var socket = Img("Pip_" + i, row, HudSpr("Objective_Active_01_Underlay"), Hex("#050305FF"));
            socket.rectTransform.sizeDelta = new Vector2(44, 44);
            var im = Img("Fill", socket.transform, HudSpr("Objective_Active_01_Clean"), color);
            im.rectTransform.Stretch(6, 6, 6, 6);
            pips[i] = im;
        }
        return pips;
    }

    static void BuildBossBar(GMBattleHud hud, RectTransform s)
    {
        var boss = Hud("Events/HUD_DarkFantasy_Event_BossBar_02", s);
        boss.name = "BossBar";
        StripSamples(boss);
        var rt = boss.RT(); rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0, -150); rt.sizeDelta = new Vector2(1400, 40); rt.localScale = Vector3.one * 1.15f;   // top centre, 42% of the screen wide, clear of the fight   // below the top-left plates, so it never collides with the objective
        hud.bossBar = boss;
        hud.bossSlider = Find<Slider>(boss, "Slider_Horizontal");
        if (hud.bossSlider != null) { hud.bossSlider.minValue = 0f; hud.bossSlider.maxValue = 1f; hud.bossSlider.wholeNumbers = false; }
        hud.bossName = Find<TMP_Text>(boss, "Label_BossName");
        if (hud.bossName != null) { hud.bossName.fontSharedMaterial = DisplayShadow; hud.bossName.color = Hex("#FFE9A8"); hud.bossName.enableAutoSizing = true; hud.bossName.fontSizeMax = 84; hud.bossName.fontSizeMin = 50; hud.bossName.fontSize = 84; hud.bossName.textWrappingMode = TextWrappingModes.NoWrap; }
        Hide(boss, "SPR_Greeble_Shield", "SPR_FX_Glow", "SPR_FX_Glow_Additive", "ParticleFX_Flame_Small");
        foreach (var tr in boss.GetComponentsInChildren<Transform>(true)) if (tr.name.StartsWith("SPR_Greeble_Skull")) tr.gameObject.SetActive(false);
        var box = Find(boss.transform, "SliderBox");
        if (box != null) Img("SPR_Swords", box, DF("Greeble_Swords_Crossed_01"), Brass).rectTransform.At(0.5f, 0.5f, 0, -4, 120, 120);
        if (hud.bossName != null)
        {
            hud.bossName.alignment = TextAlignmentOptions.Center;
            var nrt = hud.bossName.rectTransform; nrt.anchorMin = new Vector2(0, 1); nrt.anchorMax = new Vector2(1, 1); nrt.pivot = new Vector2(0.5f, 0); nrt.sizeDelta = new Vector2(0, 80); nrt.anchoredPosition = new Vector2(0, 34);
        }
        // round 17: Synty's slider masks its fill with the bar's OUTER shape, so the red ran out past the pointed ends.
        // The slider is replaced by our own fill, clipped to the frame's inner opening and drawn under the frame.
        var bframe = Find<Image>(boss, "SPR_Frame");
        if (hud.bossSlider != null && bframe != null)
        {
            hud.bossSlider.gameObject.SetActive(false);
            var holder = (RectTransform)bframe.transform.parent;
            var frt = bframe.rectTransform;
            var fillRoot = Node("Boss_Fill", holder); fillRoot.Stretch();
            fillRoot.SetSiblingIndex(bframe.transform.GetSiblingIndex());
            var span = FillSpan(fillRoot, bframe.sprite, frt.offsetMin, frt.offsetMax);
            var track = Img("SPR_Track", span, null, Hex("#10191AF2")); track.rectTransform.Stretch(-200, 0, -200, 0);
            hud.bossFill = Img("SPR_Fill", span, HudSpr("Gradient_Vertical_Solid_01"), Hex("#F13131"));
            hud.bossFill.rectTransform.Stretch(); hud.bossFill.Filled(Image.FillMethod.Horizontal, 0, 0.8f);
            hud.bossSlider = null;
        }
        var bback = PlateImg("Boss_Backing", boss.transform, "#0C0820D8"); bback.rectTransform.Stretch(-60, -40, -60, -112); bback.transform.SetAsFirstSibling();
        hud.bossPercent = Find<TMP_Text>(boss, "Label_HP");
        if (hud.bossPercent != null) { hud.bossPercent.font = FLabel; hud.bossPercent.fontSharedMaterial = NumberMaterial(); hud.bossPercent.color = Parch; }
        boss.SetActive(false);
    }

    static void BuildBanner(GMUIRoot root, Transform t)
    {
        var layer = Layer("Banner", t);
        var bv = layer.gameObject.AddComponent<GMBannerView>();
        bv.group = layer.gameObject.AddComponent<CanvasGroup>();
        bv.group.alpha = 0f; bv.group.blocksRaycasts = false; bv.group.interactable = false;
        // Synty's quest banner: crimson wash between two spiked rules, crossed swords on top
        var go = Hud("Events/HUD_DarkFantasy_Event_QuestCurrent_01", layer);
        go.name = "Banner_Body";
        var an = go.GetComponent<Animator>(); if (an != null) Object.DestroyImmediate(an);
        var rt = go.RT(); rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0, -680); rt.sizeDelta = new Vector2(1500, 190);   // round 23: lowered so the band clears the objective plate and the boss bar
        rt.localScale = Vector3.one * 1.5f;
        bv.body = rt;
        var bbg = Find<Image>(go, "SPR_Background"); if (bbg != null) bbg.color = Hex("#5A0812F4");
        bv.background = bbg;
        var bgrad = Find<Image>(go, "SPR_Gradient"); if (bgrad != null) bgrad.enabled = false;
        var bshade = Img("SPR_Shade", go.transform, MenSpr("FX_Glow_01"), Hex("#04020CB0")); bshade.rectTransform.Stretch(-260, -150, -260, -150); bshade.transform.SetAsFirstSibling();
        bv.shade = bshade;
        Hide(go, "SPR_Greeble_Shield");
        var quest = Find(go.transform, "Quest");
        if (quest != null) ((RectTransform)quest).Stretch(40, 0, 40, 0);
        var title = Find<TMP_Text>(go, "Label_Quest");
        if (title != null)
        {
            // round 23 (lead): blackletter capitals misread in a fight ("CLOSE IM"), so banners use the readable label face in capitals
            title.font = FLabel; title.fontSharedMaterial = LabelShadow; title.fontStyle = FontStyles.UpperCase; title.characterSpacing = 4f;
            title.color = Color.white; title.enableAutoSizing = true; title.fontSizeMax = 84; title.fontSizeMin = 52; title.fontSize = 84; title.text = "An Elite Rises"; title.textWrappingMode = TextWrappingModes.NoWrap;
            title.rectTransform.anchorMin = new Vector2(0, 0.38f); title.rectTransform.anchorMax = new Vector2(1, 1f); title.rectTransform.offsetMin = title.rectTransform.offsetMax = Vector2.zero;
        }
        bv.title = title;
        var sub = Txt("Label_Subtitle", quest != null ? quest : go.transform, "", FLabel, 44, Gold);
        sub.rectTransform.anchorMin = new Vector2(0, 0.04f); sub.rectTransform.anchorMax = new Vector2(1, 0.4f); sub.rectTransform.offsetMin = sub.rectTransform.offsetMax = Vector2.zero;
        bv.subtitle = sub;
        foreach (var g in layer.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        root.banner = bv;
    }

    // ------------------------------------------------------------------ Level-up

    static void BuildLevelUp(GMUIRoot root, Transform t)
    {
        var s = Layer("LevelUp", t);
        var lu = s.gameObject.AddComponent<GMLevelUpScreen>();
        root.levelUp = lu;

        // Header (round 17, brief section E): one group at the top centre, everything placed inside it.
        // Caption centred at y -70, the level diamond centred at y -240 (220 drawn on screen), 30+ clear between them.
        var head = Node("Header", s); head.At(0.5f, 1f, 0.5f, 1f, 0, 0, 1200, 400);
        var cap = Txt("Caption_Level", head, "LEVEL UP", FLabel, 54, Gold).Spaced(14);
        cap.rectTransform.At(0.5f, 1f, 0.5f, 0.5f, 0, -70, 900, 60);
        lu.caption = cap; lu.captionHome = new Vector2(0, -70);
        // round 21: the altar's pacts and the guard call show this plate in place of the level diamond
        var cp = PlateImg("ChoicePlate", head, "#1A1008F4"); cp.rectTransform.At(0.5f, 1f, 0.5f, 0.5f, 0, -190, 1600, 230);
        var cpr = Rule(cp.transform, 100); cpr.anchorMin = new Vector2(0.04f, 0); cpr.anchorMax = new Vector2(0.96f, 0); cpr.sizeDelta = new Vector2(0, 6); cpr.anchoredPosition = new Vector2(0, 10); cpr.GetComponent<Image>().color = Bronze;
        var ct = Txt("Label_Title", cp.transform, "The Altar", FDisplay, 110, Hex("#F6E7C8")); ct.rectTransform.At(0.5f, 1f, 0.5f, 1f, 0, -10, 1500, 130);
        var cl = Txt("Label_Line", cp.transform, "", FBody, 46, Parch); cl.Fit(34); cl.rectTransform.At(0.5f, 0f, 0.5f, 0f, 0, 24, 1500, 70);
        lu.choicePlate = cp.gameObject; lu.choiceTitle = ct; lu.choiceLine = cl;
        cp.gameObject.SetActive(false);
        // Frame_Diamond_05 draws its art over 96% of its rect, so a 228 rect shows a 220 diamond
        var badge = Node("LevelBadge", head); badge.At(0.5f, 1f, 0.5f, 0.5f, 0, -240, 228, 228);
        var glow = Img("FX_Glow", badge, MenSpr("FX_Glow_01"), new Color(1f, 0.45f, 0.2f, 0.45f));
        if (additive != null) glow.material = additive;
        glow.rectTransform.Stretch(-110, -110, -110, -110);
        Img("SPR_Background", badge, DF("Frame_Diamond_01_Background"), Hex("#9A1622")).rectTransform.Stretch(4, 4, 4, 4);
        Img("SPR_Frame", badge, DF("Frame_Diamond_05"), Color.white).rectTransform.Stretch();
        var num = Txt("Label_PlayerLevel", badge, "14", FLabel, 96, Parch);
        num.fontSharedMaterial = NumberMaterial(); num.Fit(64); num.characterSpacing = 0;
        num.rectTransform.Stretch();
        lu.heading = num; lu.badge = badge;
        // round 26: the Arena's banked pickers, "2 more cards", on a plate to the right of the diamond
        var qp = PlateImg("QueuedPlate", head, "#1A1008F4"); qp.rectTransform.At(0.5f, 1f, 0f, 0.5f, 190, -240, 560, 104);
        var ql = Txt("Label_Queued", qp.transform, "2 more cards", FLabel, 56, Gold); ql.Fit(36); ql.rectTransform.Stretch(24, 6, 24, 6);
        lu.queuedPlate = qp.gameObject; lu.queuedLabel = ql;
        qp.gameObject.SetActive(false);
        // debug only: a 2-unit cross on the diamond's centre, shown by the harness for the centring check
        var cross = Node("Debug_Cross", badge); cross.Stretch();
        Img("H", cross, null, new Color(0f, 1f, 0.4f, 0.9f)).rectTransform.At(0.5f, 0.5f, 0.5f, 0.5f, 0, 0, 120, 2);
        Img("V", cross, null, new Color(0f, 1f, 0.4f, 0.9f)).rectTransform.At(0.5f, 0.5f, 0.5f, 0.5f, 0, 0, 2, 120);
        cross.gameObject.SetActive(false);
        lu.debugCross = cross.gameObject;

        // cards (round 17, brief section C): 1000 x 1240, top edge 440 below the screen top, so the diamond (bottom at
        // -350) and the card frame (60 above the card) stay apart, and the War Belt's sockets stay clear underneath
        lu.cards = new GMCard[3];
        for (int i = 0; i < 3; i++)
        {
            lu.cards[i] = MakeCard(s, i);
            lu.cards[i].RT().At(0.5f, 0.5f, (i - 1) * 1130f, 20, 1000, 1240);
            lu.cards[i].layoutHome = lu.cards[i].RT().anchoredPosition; lu.cards[i].hasLayoutHome = true;
        }

        var lg = Node("Legend", s);
        lg.At(0.5f, 0f, 0.5f, 0f, 0, 40, 3200, 150);
        PlateImg("SPR_Background", lg, "#0E0804FA").rectTransform.Stretch();
        var legend = Txt("Label_Legend", lg, "", FBody, 44, Parch);
        legend.Wrap(); legend.Fit(32); legend.lineSpacing = -4;
        legend.rectTransform.Stretch(60, 8, 60, 8);
        lu.legend = legend;
    }

    // ------------------------------------------------------------------ Conquest map overlay

    static void BuildMap(GMUIRoot root, Transform t)
    {
        var s = Layer("ConquestMap", t);
        var m = s.gameObject.AddComponent<GMMapScreen>();
        root.map = m;

        // tags over the province banners (under the panels)
        var area = Layer("Tags", s);
        m.tagArea = area;
        m.tags = new GMProvinceTag[26];
        for (int i = 0; i < m.tags.Length; i++) m.tags[i] = MakeTag(area, i);

        // The wide map fills the screen, so everything that is always on sits in a narrow column down the left edge.
        var hero = PlateImg("Hero", s, "#1A1008EE");
        hero.rectTransform.At(0f, 1f, 0f, 1f, 50, -40, 560, 150);
        Texture(hero);
        Crest(hero.transform, 130).At(0f, 0.5f, 0f, 0.5f, 14, 0, 130, 130);
        m.heroName = Txt("Label_HeroName", hero.transform, "Marshal", FLabel, 54, Hex("#FFF3D6"), TextAlignmentOptions.Left);
        ((TextMeshProUGUI)m.heroName).Fit(36);
        m.heroName.rectTransform.At(0f, 1f, 0f, 1f, 160, -14, 390, 68);
        m.heroLevel = Txt("Label_HeroLevel", hero.transform, "Level 1", FLabel, 40, Gold, TextAlignmentOptions.Left);
        m.heroLevel.rectTransform.At(0f, 0f, 0f, 0f, 162, 16, 380, 52);

        var held = PlateImg("Held", s, "#2E5EB8F2");
        held.rectTransform.At(0f, 1f, 0f, 1f, 50, -204, 560, 96);
        Img("ICON", held.transform, Spr("ICON_DarkFantasy_Map_Flag_01_Clean"), Parch).rectTransform.At(0f, 0.5f, 0f, 0.5f, 22, 0, 60, 60);
        Txt("Caption", held.transform, "PROVINCES", FLabel, 38, Parch, TextAlignmentOptions.Left).Spaced(4).rectTransform.At(0f, 0.5f, 0f, 0.5f, 96, 0, 280, 60);
        m.heldLabel = Txt("Label_Held", held.transform, "0 / 0", FLabel, 56, Parch, TextAlignmentOptions.Right);
        m.heldLabel.rectTransform.At(1f, 0.5f, 1f, 0.5f, -24, 0, 220, 80);

        // Domain points: how many the player has in each Domain and what a point gives
        var dom = PlateImg("DomainPoints", s, "#1A1008F2");
        dom.rectTransform.At(0f, 1f, 0f, 1f, 50, -314, 560, 936);
        Texture(dom);
        Txt("Caption", dom.transform, "YOUR DOMAIN POINTS", FLabel, 32, Dim, TextAlignmentOptions.Left).Spaced(4).rectTransform.At(0f, 1f, 0f, 1f, 24, -10, 520, 44);
        var domains = Gravemarch.Core.BuildData.Domains;
        m.points = new GMDomainRank[domains.Length];
        for (int i = 0; i < domains.Length; i++)
        {
            var d = domains[i];
            var row = Node("Row_" + d, dom.transform); row.At(0f, 1f, 0f, 1f, 16, -62 - i * 128, 528, 124);
            var badge = RankBadge(row, d, 96, false);
            badge.RT().At(0f, 0.5f, 0f, 0.5f, 8, 0, 96, 96);
            badge.nameLabel = Txt("Label_Name", row, d.ToString(), FLabel, 42, GMUIStyle.DomainColor(d), TextAlignmentOptions.Left);
            badge.nameLabel.rectTransform.At(0f, 1f, 0f, 1f, 132, -8, 380, 52);
            var gives = Txt("Label_Gives", row, GMUIStyle.PointsGive(d), FBody, 34, Parch, TextAlignmentOptions.TopLeft);
            gives.Wrap(); gives.Fit(26); gives.lineSpacing = -12; gives.rectTransform.At(0f, 1f, 0f, 1f, 134, -58, 390, 70);
            badge.givesLabel = gives;
            m.points[i] = badge;
        }
        var why = Txt("Caption_Hint", dom.transform, "Select a Domain to see its bonuses. Provinces and worn gear give points.", FBody, 32, Dim, TextAlignmentOptions.TopLeft);
        why.Wrap(); why.lineSpacing = -10; why.rectTransform.At(0f, 0f, 0f, 0f, 24, 10, 516, 96);

        // legend along the bottom edge: tag colours, kind icons, and the land colours on the map
        var lg = PlateImg("Legend", s, "#1A1008EE");
        lg.rectTransform.At(0f, 0f, 0f, 0f, 50, 40, 1480, 196);
        Texture(lg);
        LegendChip(lg.transform, 24, -12, "#2E5EB8", "ICON_DarkFantasy_Map_Flag_01_Clean", "#F1E3C2", "Yours", 200);
        LegendChip(lg.transform, 330, -12, "#F2B83A", "ICON_DarkFantasy_Status_Attack_01_Clean", "#1C1008", "Open to attack", 360);
        LegendChip(lg.transform, 800, -12, "#3A2A1C", "ICON_DarkFantasy_Map_Lock_01_Clean", "#B9A88C", "Locked", 220);
        string[] kinds = { "Home", "Lord", "Treasure", "Elite", "Boss" };
        for (int i = 0; i < kinds.Length; i++)
        {
            Img("Kind_" + kinds[i], lg.transform, GMUIStyle.KindIcon(kinds[i]), Parch).rectTransform.At(0f, 1f, 0f, 1f, 28 + i * 286, -84, 50, 50);
            Txt("Label_" + kinds[i], lg.transform, GMUIStyle.KindWords(kinds[i]), FLabel, 36, Parch, TextAlignmentOptions.Left).rectTransform.At(0f, 1f, 0f, 1f, 90 + i * 286, -82, 200, 54);
        }
        Txt("Label_Land", lg.transform, "Land: <color=#FF9A3C>ember</color> is yours, <color=#58E0A0>green line</color> is the Pale Court, <color=#FF5A4A>red line</color> is the Cinder Host.", FBody, 36, Parch, TextAlignmentOptions.Left).rectTransform.At(0f, 0f, 0f, 0f, 28, 8, 1430, 50);

        m.pointsColumn = dom.gameObject;

        // Province panel: always at the right edge (the owner asked for it to stop switching sides). A slim textured
        // plate; GMMapScreen sizes it to its contents.
        var panel = PlateImg("Panel_Province", s, "#2A1A0CF8");
        panel.raycastTarget = true;
        panel.rectTransform.At(1f, 1f, 1f, 1f, -40, -40, 640, 1500);
        Texture(panel);
        m.provincePanel = panel.gameObject;
        var body = panel.rectTransform;
        m.stateRibbon = PlateImg("Tag_State", body, "#F2B83A");
        m.stateRibbon.rectTransform.At(0.5f, 1f, 0, -22, 520, 62);
        var st = Txt("Label_State", m.stateRibbon.transform, "", FLabel, 36, Parch).Spaced(6);
        st.fontSharedMaterial = FLabel.material; st.Fit(26); st.rectTransform.Stretch(16, 0, 16, 0);
        m.stateLabel = st;
        m.provinceName = Txt("Label_Name", body, "Province", FDisplay, 96, Hex("#F6E7C8"));
        ((TextMeshProUGUI)m.provinceName).Fit(54);
        m.provinceName.rectTransform.At(0.5f, 1f, 0, -90, 600, 116);

        m.kindLabel = PanelRow(body, "Battle", -212);
        m.kindIcon = Img("ICON_Kind", m.kindLabel.transform.parent, null, Gold);
        m.kindIcon.rectTransform.At(0f, 0.5f, 0f, 0.5f, 130, 0, 50, 50);
        // the reward: each Domain with its icon and amount, e.g. "Bone +2", and one line on why amounts differ
        var rewardRow = PanelRow(body, "Reward", -288).transform.parent;
        for (int k = 0; k < 2; k++)
        {
            var chip = PlateImg("Chip_" + k, rewardRow, "#120A04F2");
            chip.rectTransform.At(1f, 0.5f, 1f, 0.5f, -12 - (1 - k) * 222, 0, 214, 58);
            m.rewardIcons[k] = Img("ICON", chip.transform, null, Color.white); m.rewardIcons[k].rectTransform.At(0f, 0.5f, 0f, 0.5f, 10, 0, 42, 42);
            var rl = Txt("Label", chip.transform, "Bone +2", FLabel, 36, Parch, TextAlignmentOptions.Left); rl.Fit(26);
            rl.rectTransform.At(0f, 0.5f, 0f, 0.5f, 60, 0, 148, 52);
            m.rewardLabels[k] = rl; m.rewardChips[k] = chip.gameObject;
        }
        var rolled = Txt("Label_Rolled", body, "Points are rolled for each province, so some pay more than others.", FBody, 30, Dim);
        rolled.Wrap(); rolled.lineSpacing = -10; rolled.rectTransform.At(0.5f, 1f, 0, -362, 590, 64);
        m.factionLabel = PanelRow(body, "Faction", -432);
        m.lordLabel = PanelRow(body, "Lord", -508);
        ((TextMeshProUGUI)m.lordLabel).Fit(26);
        m.lordRow = m.lordLabel.transform.parent.gameObject;
        m.dangerLabel = PanelRow(body, "Danger", -584);
        m.dangerPips = new Image[5];
        for (int i = 0; i < 5; i++)
        {
            m.dangerPips[i] = Img("Pip_" + i, m.dangerLabel.transform.parent, HudSpr("Objective_Active_01_Clean"), Hex("#4A3A2A"));
            m.dangerPips[i].rectTransform.At(1f, 0.5f, 1f, 0.5f, -70 - (4 - i) * 50, 0, 44, 44);
        }
        var hint = Txt("Label_Hint", body, "", FBody, 34, Parch);
        hint.Wrap(); hint.Fit(26); hint.rectTransform.sizeDelta = new Vector2(590, 92); hint.lineSpacing = -10; hint.rectTransform.At(0.5f, 1f, 0, -660, 590, 80);
        m.hintLabel = hint;

        // round 19: the province's loot ("Warden's chest: Helm", "Vault: choose 1 of 3"), stacked above the starting skills
        var loot = PlateImg("Loot", body, "#120A04D8");
        loot.rectTransform.At(0.5f, 1f, 0, -750, 612, 140);
        m.lootBlock = loot.gameObject;
        Img("ICON", loot.transform, Spr("ICON_DarkFantasy_Map_Treasure_01_Clean"), Gold).rectTransform.At(0f, 1f, 0f, 1f, 18, -8, 42, 42);
        Txt("Caption", loot.transform, "LOOT HERE", FLabel, 32, Gold, TextAlignmentOptions.Left).Spaced(3).rectTransform.At(0f, 1f, 0f, 1f, 70, -8, 520, 44);
        var lt = Txt("Label_Loot", loot.transform, "", FBody, 34, Parch, TextAlignmentOptions.TopLeft); lt.lineSpacing = -6; lt.rectTransform.At(0f, 1f, 0f, 1f, 22, -54, 572, 200);
        m.lootText = lt;

        // round 27: "Domains for this battle", three chips a row; GMMapScreen stacks it under the loot
        var db = PlateImg("Domains", body, "#120A04D8");
        db.rectTransform.At(0.5f, 1f, 0, -750, 612, 252);
        m.domainBlock = db.gameObject;
        var dcap = Txt("Caption", db.transform, "DOMAINS FOR THIS BATTLE", FLabel, 32, Gold, TextAlignmentOptions.Left).Spaced(3); dcap.Fit(24);
        dcap.rectTransform.At(0f, 1f, 0f, 1f, 20, -8, 572, 44); m.domainCaption = dcap;
        m.domainChips = new Button[6]; m.domainChipPlates = new Image[6]; m.domainChipIcons = new Image[6]; m.domainChipLabels = new TMP_Text[6]; m.domainChipTicks = new Image[6];
        for (int i = 0; i < 6; i++)
        {
            var c = Node("Chip_" + i, db.transform); c.At(0f, 1f, 0f, 1f, 12 + (i % 3) * 198, -56 - (i / 3) * 72, 190, 64);
            var cp = PlateImg("SPR_Background", c, "#120A04C8"); cp.rectTransform.Stretch(); cp.raycastTarget = true;
            var ci = Img("ICON", c, null, Color.white); ci.rectTransform.At(0f, 0.5f, 0f, 0.5f, 10, 0, 44, 44);
            var cl = Txt("Label", c, "Bone", FLabel, 34, Parch, TextAlignmentOptions.Left); cl.Fit(24); cl.rectTransform.At(0f, 0.5f, 0f, 0.5f, 60, 0, 86, 52);   // leaves room for the tick
            // round 27 (lead): a clear tick on the chosen three: a dark disc with a check drawn from two bars (no art needed)
            var ck = Img("Tick", c, MenSpr("FX_Glow_01"), new Color(0, 0, 0, 0)); ck.rectTransform.At(1f, 0.5f, 1f, 0.5f, -8, 0, 40, 40);
            var disc = Img("SPR_Disc", ck.transform, HudSpr("Objective_Active_01_Underlay"), Hex("#0A0604F0")); disc.rectTransform.Stretch(-2, -2, -2, -2);
            var b1 = Img("Bar_Short", ck.transform, null, Hex("#F8F0DC")); b1.rectTransform.At(0.5f, 0.5f, 0.5f, 0.5f, -6, -2, 13, 5); b1.rectTransform.localRotation = Quaternion.Euler(0, 0, -45f);
            var b2 = Img("Bar_Long", ck.transform, null, Hex("#F8F0DC")); b2.rectTransform.At(0.5f, 0.5f, 0.5f, 0.5f, 4, 2, 24, 5); b2.rectTransform.localRotation = Quaternion.Euler(0, 0, 50f);
            var ol = cp.gameObject.AddComponent<Outline>(); ol.effectDistance = new Vector2(3, -3); ol.effectColor = new Color(0, 0, 0, 0);
            var bt = c.gameObject.AddComponent<Button>(); bt.targetGraphic = cp;
            int k = i; UnityEditor.Events.UnityEventTools.AddIntPersistentListener(bt.onClick, m.ToggleDomain, k);
            m.domainChips[i] = bt; m.domainChipPlates[i] = cp; m.domainChipIcons[i] = ci; m.domainChipLabels[i] = cl; m.domainChipTicks[i] = ck;
        }
        var dh = Txt("Label_Hint", db.transform, "Your cards and opening hand come only from these three.", FBody, 28, Dim, TextAlignmentOptions.TopLeft);
        dh.Wrap(); dh.rectTransform.At(0f, 0f, 0f, 0f, 20, 6, 572, 40); m.domainHint = dh;
        // round 31 (owner note 15): the warning line under the chips ("Three Domains at most. Switch one off first.")
        var dw = Txt("Label_Warn", db.transform, GMMapScreen.AtMostLine, FBody, 30, Hex("#FFC75A"), TextAlignmentOptions.TopLeft);
        dw.Wrap(); dw.fontStyle = FontStyles.Bold; dw.rectTransform.At(0f, 1f, 0f, 1f, 20, -200, 572, 42); m.domainWarn = dw; dw.gameObject.SetActive(false);
        db.gameObject.SetActive(false);

        // starting skills: one row each with icon, name and what it does
        m.blocksTopY = -750f; m.handHeaderHeight = 56f; m.handRowHeight = 88f; m.handFooterHeight = 92f; m.attackAreaHeight = 190f;
        var hand = PlateImg("Hand", body, "#120A04D8");
        hand.rectTransform.At(0.5f, 1f, 0, m.blocksTopY, 612, 500);
        m.handBlock = hand.gameObject;
        m.handCaption = Txt("Caption", hand.transform, "CHOOSE YOUR STARTING SKILL", FLabel, 32, Gold, TextAlignmentOptions.Left).Spaced(3);
        ((TextMeshProUGUI)m.handCaption).Fit(24);
        m.handCaption.rectTransform.At(0f, 1f, 0f, 1f, 20, -8, 572, 44);
        m.handOptions = new GMHandOption[6];
        for (int i = 0; i < m.handOptions.Length; i++)
        {
            var o = Node("Option_" + i, hand.transform); o.At(0f, 1f, 0f, 1f, 12, -56 - i * 88, 588, 82);
            var ho = o.gameObject.AddComponent<GMHandOption>();
            ho.plate = PlateImg("SPR_Background", o, "#120A04D8"); ho.plate.rectTransform.Stretch(); ho.plate.raycastTarget = true;
            var box = Node("Icon", o); box.At(0f, 0.5f, 0f, 0.5f, 10, 0, 66, 66);
            Img("SPR_Background", box, HudSpr("Gradient_Vertical_Solid_01"), Hex("#120A20")).rectTransform.Stretch(4, 4, 4, 4);
            ho.icon = Img("ICON", box, null, Color.white); ho.icon.rectTransform.Stretch(12, 12, 12, 12);
            ho.frame = Img("SPR_Frame", box, DF("Frame_Box_Small_01"), Brass); ho.frame.rectTransform.Stretch(-4, -4, -4, -4);
            ho.nameLabel = Txt("Label_Name", o, "Skill", FLabel, 36, Parch, TextAlignmentOptions.Left); ((TextMeshProUGUI)ho.nameLabel).Fit(26);
            ho.nameLabel.rectTransform.At(0f, 1f, 0f, 1f, 90, -4, 430, 42);
            var dl = Txt("Label_Does", o, "", FBody, 28, Parch, TextAlignmentOptions.TopLeft); dl.Wrap(true); dl.lineSpacing = -14;
            dl.rectTransform.At(0f, 1f, 0f, 1f, 90, -42, 486, 40);
            ho.descLabel = dl;
            ho.tick = Img("ICON_Picked", o, HudSpr("Objective_Active_01_Clean"), Gold); ho.tick.rectTransform.At(1f, 1f, 1f, 1f, -10, -8, 34, 34);
            ho.button = o.gameObject.AddComponent<Button>(); ho.button.targetGraphic = ho.plate;
            m.handOptions[i] = ho;
        }
        var hh = Txt("Label_Hint", hand.transform, "Every battle starts at level 1. More starting skills as you hold more provinces (2 at 5, 3 at 10).", FBody, 28, Dim, TextAlignmentOptions.TopLeft);
        hh.Wrap(); hh.lineSpacing = -12; hh.rectTransform.At(0f, 0f, 0f, 0f, 20, 4, 572, 82);

        // the Sigil carried into this battle; arrows appear when two or more are owned
        var sg = PlateImg("Sigil", body, "#120A04D8");
        sg.rectTransform.At(0.5f, 1f, 0, -1260, 612, 190);
        m.sigilBlock = sg.gameObject;
        m.sigilCount = Txt("Caption", sg.transform, "SIGIL TO CARRY", FLabel, 30, Gold, TextAlignmentOptions.Left).Spaced(4);
        m.sigilCount.rectTransform.At(0f, 1f, 0f, 1f, 20, -8, 420, 40);
        var sdia = Node("Icon_Frame", sg.transform); sdia.At(0f, 0f, 0f, 0f, 8, 14, 116, 116);
        Img("SPR_Background", sdia, DF("Frame_Diamond_01_Background"), Hex("#120A0EF5")).rectTransform.Stretch();
        m.sigilIcon = Img("ICON", sdia, null, Color.white); m.sigilIcon.rectTransform.Stretch(34, 34, 34, 34);
        Img("SPR_Frame", sdia, DF("Frame_Diamond_04")).rectTransform.Stretch();
        m.sigilName = Txt("Label_Name", sg.transform, "Sigil", FLabel, 40, Parch, TextAlignmentOptions.Left);
        ((TextMeshProUGUI)m.sigilName).Fit(28);
        m.sigilName.rectTransform.At(0f, 1f, 0f, 1f, 134, -50, 460, 48);
        var se = Txt("Label_Effect", sg.transform, "", FBody, 32, Parch, TextAlignmentOptions.TopLeft);
        se.Wrap(); se.Fit(26); se.lineSpacing = -10; se.rectTransform.At(0f, 1f, 0f, 1f, 134, -100, 464, 84);
        m.sigilEffect = se;
        var prev = Men("Buttons/Button_DarkFantasyMenus_Arrow_Horizontal_01_Left", sg.transform);
        prev.name = "Button_Prev"; prev.transform.localScale = Vector3.one * 0.36f; Place(prev.transform, 1f, 1f, -104, -30);
        var next = Men("Buttons/Button_DarkFantasyMenus_Arrow_Horizontal_01_Right", sg.transform);
        next.name = "Button_Next"; next.transform.localScale = Vector3.one * 0.36f; Place(next.transform, 1f, 1f, -40, -30);
        m.sigilPrev = prev.GetComponent<Button>(); m.sigilNext = next.GetComponent<Button>();

        m.attack = Btn("Button_Attack", body, "Attack", 2, 1.25f, 240);
        Place(m.attack, 0.5f, 0f, 0, 100);
        m.attackLabel = Find<TMP_Text>(m.attack.gameObject, "Label_Button");
        m.attackPlates = ButtonPlates(m.attack);

        m.armouryButton = Btn("Button_Armoury", s, "Armoury  (G)", 1, 1.25f, 300);
        Place(m.armouryButton, 0f, 1f, 330, -1335);

        var hintPlate = PlateImg("Hint", s, "#1A1008EE");
        hintPlate.rectTransform.At(1f, 0f, 1f, 0f, -50, 40, 900, 100);
        Txt("Label", hintPlate.transform, "Choose a province on the map", FBody, 50, Parch).rectTransform.Stretch();
        m.noSelection = hintPlate.gameObject;
    }

    static TMP_Text PanelRow(Transform body, string caption, float y)
    {
        var back = PlateImg("Row_" + caption, body, IndigoRow);
        back.rectTransform.At(0.5f, 1f, 0, y, 612, 70);
        Txt("Caption", back.transform, caption, FBody, 38, Dim, TextAlignmentOptions.Left).rectTransform.At(0f, 0.5f, 0f, 0.5f, 20, 0, 200, 64);
        var v = Txt("Value", back.transform, "", FLabel, 38, Parch, TextAlignmentOptions.Right);
        v.rectTransform.At(1f, 0.5f, 1f, 0.5f, -20, 0, 400, 64);
        return v;
    }

    static void LegendChip(Transform parent, float x, float y, string plate, string icon, string ink, string words, float width)
    {
        var chip = PlateImg("Chip_" + words.Replace(" ", ""), parent, plate);
        chip.rectTransform.At(0f, 1f, 0f, 1f, x, y, 62, 62);
        Img("ICON", chip.transform, Spr(icon), Hex(ink)).rectTransform.Stretch(14, 14, 14, 14);
        Txt("Label", parent, words, FLabel, 38, Parch, TextAlignmentOptions.Left).rectTransform.At(0f, 1f, 0f, 1f, x + 78, y - 4, width, 56);
    }

    static TMP_Text InfoRow(Transform body, string caption, float y)
    {
        var back = PlateImg("Row_" + caption, body, IndigoRow);
        back.rectTransform.At(0.5f, 1f, 0, y, 760, 88);
        Txt("Caption", back.transform, caption, FBody, 46, Dim, TextAlignmentOptions.Left).rectTransform.At(0f, 0.5f, 0f, 0.5f, 30, 0, 240, 80);
        var v = Txt("Value", back.transform, "", FLabel, 46, Parch, TextAlignmentOptions.Right);
        v.rectTransform.At(1f, 0.5f, 1f, 0.5f, -30, 0, 520, 80);
        return v;
    }

    /// A province tag sized to its contents: kind icon, name, and the Domain points it pays as chips.
    static GMProvinceTag MakeTag(Transform parent, int i)
    {
        var rt = Node("Tag_" + i.ToString("00"), parent);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0f);
        var tag = rt.gameObject.AddComponent<GMProvinceTag>();
        var ring = Img("SPR_Selected", rt, MenSpr("FX_Glow_01"), new Color(1f, 0.8f, 0.35f, 0.38f));
        if (additive != null) ring.material = additive;
        ring.rectTransform.Stretch(-110, -90, -110, -90);
        ring.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        tag.selectedRing = ring;
        tag.plate = rt.gameObject.AddComponent<Image>();
        tag.plate.sprite = HudSpr("Box_Small_Parchment_01"); tag.plate.type = Image.Type.Sliced; tag.plate.color = Hex("#3A2A1C");
        var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(14, 16, 6, 6); h.spacing = 10; h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
        var fit = rt.gameObject.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize; fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        tag.kindIcon = Img("ICON_Kind", rt, null, Color.white);
        var kle = tag.kindIcon.gameObject.AddComponent<LayoutElement>(); kle.preferredWidth = kle.minWidth = 46; kle.preferredHeight = kle.minHeight = 46;
        var col = Node("Text", rt);
        var v = col.gameObject.AddComponent<VerticalLayoutGroup>();
        v.childAlignment = TextAnchor.MiddleLeft; v.spacing = -4; v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = false; v.childForceExpandHeight = false;
        tag.nameLabel = Txt("Label_Name", col, "Province", FLabel, 36, Parch, TextAlignmentOptions.Left);
        tag.nameLabel.fontSharedMaterial = FLabel.material;

        var chips = Node("Chips", col);
        var ch = chips.gameObject.AddComponent<HorizontalLayoutGroup>();
        ch.childAlignment = TextAnchor.MiddleLeft; ch.spacing = 8; ch.childControlWidth = true; ch.childControlHeight = true; ch.childForceExpandWidth = false; ch.childForceExpandHeight = false;
        tag.chips = chips.gameObject;
        for (int k = 0; k < 2; k++)
        {
            // each chip is a dark pill, so the Domain colour reads on gold, crimson and indigo plates alike
            var chip = PlateImg(k == 0 ? "Chip_A" : "Chip_B", chips, "#120A04F2");
            var cl = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
            cl.padding = new RectOffset(10, 12, 2, 2); cl.spacing = 6; cl.childAlignment = TextAnchor.MiddleCenter;
            cl.childControlWidth = true; cl.childControlHeight = true; cl.childForceExpandWidth = false; cl.childForceExpandHeight = false;
            var icon = Img("ICON", chip.transform, null, Color.white);
            var label = Txt("Label", chip.transform, "+2", FLabel, 34, Parch, TextAlignmentOptions.Left);
            var ile = icon.gameObject.AddComponent<LayoutElement>(); ile.preferredWidth = ile.minWidth = 34; ile.preferredHeight = ile.minHeight = 34;
            if (k == 0) { tag.chipA = chip.gameObject; tag.chipAIcon = icon; tag.chipALabel = label; }
            else { tag.chipB = chip.gameObject; tag.chipBIcon = icon; tag.chipBLabel = label; }
        }

        // round 19: a chest mark when the province holds gear
        var lc = PlateImg("Chip_Loot", chips, "#120A04F2");
        var lcl = lc.gameObject.AddComponent<HorizontalLayoutGroup>(); lcl.childAlignment = TextAnchor.MiddleCenter; lcl.padding = new RectOffset(8, 8, 2, 2); lcl.childControlWidth = true; lcl.childControlHeight = true; lcl.childForceExpandWidth = false; lcl.childForceExpandHeight = false;
        var lci = Img("ICON", lc.transform, Spr("ICON_DarkFantasy_Map_Treasure_01_Clean"), Gold);
        var lce = lci.gameObject.AddComponent<LayoutElement>(); lce.preferredWidth = lce.minWidth = 34; lce.preferredHeight = lce.minHeight = 34;
        tag.lootChip = lc.gameObject;

        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = tag.plate;
        var cb = btn.colors; cb.highlightedColor = new Color(1.25f, 1.2f, 1.1f, 1f); cb.fadeDuration = 0.08f; btn.colors = cb;
        tag.button = btn;
        foreach (var g in rt.GetComponentsInChildren<Graphic>(true)) if (g != tag.plate) g.raycastTarget = false;
        tag.plate.raycastTarget = true;
        rt.gameObject.SetActive(false);
        return tag;
    }
}
#endif
