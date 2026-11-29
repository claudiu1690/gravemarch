#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMUIKit;

/// Gravemarch UI builder (round 19, gear: docs/briefs/r19_gear.md section 6): the item card, the item tile and socket,
/// the Armoury, the Spoils reveal, and the pickup notice. Dark oak, from the Dark Fantasy kit; Synty icons stand in
/// for item art until the owner approves icons.
public static partial class GMUIBuilder
{
    /// Keeps a rect where it is but moves its pivot to its centre (Image.preserveAspect places the sprite by the pivot).
    static void Centred(RectTransform r)
    {
        var size = r.sizeDelta; var p = r.pivot;
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition += new Vector2((0.5f - p.x) * size.x, (0.5f - p.y) * size.y);
    }

    static Sprite[] SlotIconSprites()
    {
        return new[]
        {
            Spr("ICON_DarkFantasy_Inventory_Swords_01_Clean"), Spr("ICON_DarkFantasy_Inventory_Armor_01_Clean"), Spr("ICON_DarkFantasy_Inventory_Helmets_01_Clean"),
            Spr("ICON_DarkFantasy_Inventory_Gauntlets_01_Clean"), Spr("ICON_DarkFantasy_Inventory_Boots_01_Clean"), Spr("ICON_DarkFantasy_Inventory_Rings_01_Clean"),
        };
    }

    static Button PlateButton(RectTransform parent, string name, string word, float x, float y, float w, float h, out TMP_Text label, out Image plate, float font = 38)
    {
        var rt = Node(name, parent); TLb(rt, x, y, w, h);
        plate = Img("SPR_Plate", rt, MenSpr("Box_01"), Hex("#2A1A0C")); plate.type = Image.Type.Sliced; plate.pixelsPerUnitMultiplier = 2f; plate.rectTransform.Stretch(); plate.raycastTarget = true;
        var rim = Img("SPR_Rim", rt, rimSpr, new Color(Bronze.r, Bronze.g, Bronze.b, 0.6f)); rim.type = Image.Type.Sliced; rim.rectTransform.Stretch(-4, -4, -4, -4);
        var l = Txt("Label", rt, word, FLabel, font, Parch); l.Fit(32); l.rectTransform.Stretch(14, 0, 14, 0); label = l;
        var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = plate;
        var cb = b.colors; cb.highlightedColor = new Color(1.3f, 1.15f, 0.9f, 1f); cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.8f); b.colors = cb;
        return b;
    }

    static Image InventoryPlate(RectTransform parent, string name)
    {
        var plate = Img(name, parent, MenSpr("Box_01"), Hex("#2A1A0C"));
        plate.type = Image.Type.Sliced; plate.pixelsPerUnitMultiplier = 2f;
        var rim = Img("SPR_Rim", plate.transform, rimSpr, Bronze);
        rim.type = Image.Type.Sliced; rim.rectTransform.Stretch(-3, -3, -3, -3);
        return plate;
    }

    static TMP_Text PlatedLabel(RectTransform parent, string words, float x, float y, float w, float h, float font)
    {
        var p = InventoryPlate(parent, "Plate_" + words);
        TLb(p.rectTransform, x, y, w, h);
        var label = Txt("Label", p.transform, words, words == "Inventory" ? FDisplay : FLabel, font, Parch);
        label.Fit(32); label.rectTransform.Stretch(18, 2, 18, 2);
        return label;
    }

    static GMItemTip MakeItemTip(RectTransform layer, string name)
    {
        var rt = Node(name, layer); TLb(rt, 0, 0, GMItemTip.Width, 300);
        var tip = rt.gameObject.AddComponent<GMItemTip>();
        // The HUD "Tooltip" sprite is an exclamation glyph. Use the specified three-part panel.
        var shadow = Img("SPR_FrameShadow", rt, MenSpr("Frame_Box_Medium_02_Background"), Hex("#160E08"));
        shadow.type = Image.Type.Sliced; shadow.pixelsPerUnitMultiplier = 4; shadow.rectTransform.Stretch();
        var plate = Img("SPR_Plate", rt, MenSpr("Box_01"), Hex("#2A1A0C"));
        plate.type = Image.Type.Sliced; plate.rectTransform.Stretch(8, 8, 8, 8);
        tip.frame = Img("SPR_Frame", rt, MenSpr("Frame_Box_Medium_02"), Bronze);
        tip.frame.type = Image.Type.Sliced; tip.frame.pixelsPerUnitMultiplier = 4; tip.frame.rectTransform.Stretch();
        tip.hudCandidate = HudSpr("Tooltip_01");
        TextMeshProUGUI Line(string id, float size, bool bold = false)
        {
            return Txt(id, rt, "", bold ? FLabel : FBody, size, Parch, TextAlignmentOptions.Left).Wrap(true);
        }
        tip.heading = Line("Heading", 36, true);
        tip.nameLabel = Line("Name", 52, true);
        tip.subLabel = Line("Rarity_Slot", 36);
        tip.typeLabel = Line("Type", 34);
        tip.domainIcon = Img("Domain_Icon", rt, null, Parch);
        tip.domainIcon.preserveAspect = true;
        tip.domainLabel = Line("Domain", 36);
        tip.divider = Img("Divider", rt, MenSpr("Line_Horizontal_02"), Bronze);
        tip.divider.type = Image.Type.Sliced;
        for (int i = 0; i < tip.labels.Length; i++)
        {
            tip.labels[i] = Line("Stat_" + i, 34).Fit(32);
            tip.values[i] = Line("Value_" + i, 36, true).Fit(32);
            tip.values[i].alignment = TextAlignmentOptions.Right;
            tip.arrows[i] = Img("Arrow_" + i, rt, HudSpr("Arrow_Small_01_Clean"), Parch);
        }
        tip.relicBox = InventoryPlate(rt, "Relic");
        var rb = tip.relicBox.rectTransform;
        tip.relicCaption = Txt("Caption", rb, "RELIC", FLabel, 32, Gold, TextAlignmentOptions.Left);
        TLb(tip.relicCaption.rectTransform, 18, 4, 488, 44);
        tip.relicText = Txt("Signature", rb, "", FBody, 34, ValueC, TextAlignmentOptions.Left).Wrap(true);
        tip.betterMark = PlateImg("Better", rt, "#163A22");
        Txt("Label", tip.betterMark.transform, "Better", FLabel, 34, GMUIStyle.Green).rectTransform.Stretch();
        tip.foot = Line("Foot", 32); tip.foot.alignment = TextAlignmentOptions.Right;
        rt.gameObject.SetActive(false);
        return tip;
    }

    // ------------------------------------------------------------------ the item card (590 x 860)

    static GMItemCard MakeItemCard(RectTransform parent, string name)
    {
        if (grainSpr == null) MakeCardTextures();
        var rt = Node(name, parent); rt.sizeDelta = new Vector2(590, 960);
        var c = rt.gameObject.AddComponent<GMItemCard>();
        c.group = rt.gameObject.AddComponent<CanvasGroup>();
        c.glow = Img("FX_Glow", rt, glowSpr, Hex("#FF9A2E73")); c.glow.type = Image.Type.Sliced; c.glow.pixelsPerUnitMultiplier = 100f / 90f;
        if (additive != null) c.glow.material = additive;
        c.glow.rectTransform.Stretch(-90, -90, -90, -90);
        c.frameShadow = Img("SPR_FrameShadow", rt, MenSpr("Frame_Box_Medium_02_Background"), Hex("#05030AD9")); c.frameShadow.type = Image.Type.Sliced; c.frameShadow.rectTransform.Stretch();
        c.cloth = ClothStack(rt, 10);
        c.cloth.lit.rectTransform.At(0.5f, 1f, 0.5f, 0.5f, 0, -135, 900, 900);
        c.crown = Img("SPR_Crown", rt, MenSpr("Greeble_Curlicue_10"), GMUIStyle.EmberGold); c.crown.preserveAspect = true; TLb(c.crown.rectTransform, 185, -80, 220, 220);
        // round 21: the item itself, rendered (GMItemRenders), on a recessed plate; items without a model keep the icon plate
        var vb = Img("SPR_ViewBack", rt, MenSpr("Box_01"), Hex("#0E0804B0")); vb.type = Image.Type.Sliced; vb.pixelsPerUnitMultiplier = 2f; TLb(vb.rectTransform, 46, 30, 498, 310);
        var vg = Img("SPR_ViewGlow", rt, MenSpr("FX_Glow_01"), Hex("#FFE6A833")); if (additive != null) vg.material = additive; TLb(vg.rectTransform, 95, 20, 400, 330);
        c.view = Img("SPR_View", rt, null, Color.white); c.view.preserveAspect = true; TLb(c.view.rectTransform, 46, 30, 498, 310);
        Centred(c.view.rectTransform);   // preserveAspect fits the sprite about the pivot: the pivot must be the centre
        var dia = Node("Icon_Plate", rt); TLb(dia, 200, 89, 190, 190);
        c.plateBack = Img("SPR_Background", dia, DF("Frame_Diamond_01_Background"), Hex("#120A0EF5")); c.plateBack.rectTransform.Stretch();
        c.plateFrame = Img("SPR_Frame", dia, DF("Frame_Diamond_04"), Hex("#E2DCDC")); c.plateFrame.rectTransform.Stretch();
        c.icon = Img("ICON", dia, null, Color.white); c.icon.rectTransform.Stretch(50, 50, 50, 50);
        var nm = Txt("Label_Name", rt, "Item", FLabel, 52, Hex("#FFF6E4")); nm.Fit(36); TLb(nm.rectTransform, 30, 344, 530, 60); c.nameLabel = nm;
        var sub = Txt("Label_Sub", rt, "", FBody, 36, Hex("#E6D6B8")); sub.Fit(32); TLb(sub.rectTransform, 30, 404, 530, 46); c.subLabel = sub;
        var tl = Txt("Label_Type", rt, "", FBody, 32, LabelC).Wrap(true); tl.Fit(32); tl.lineSpacing = -8; TLb(tl.rectTransform, 40, 450, 510, 76); c.typeLabel = tl;
        for (int i = 0; i < 4; i++) { var p = Img("Pip_" + i, rt, HudSpr("Objective_Active_01_Clean"), Color.white); TLb(p.rectTransform, 295 - 68 + i * 34 + 3, 352, 28, 28); c.pips[i] = p; }
        c.divider = Img("SPR_Divider", rt, MenSpr("Line_Horizontal_02"), Color.white); c.divider.type = Image.Type.Sliced; c.divider.pixelsPerUnitMultiplier = 2.5f; TLb(c.divider.rectTransform, 95, 388, 400, 22);
        for (int i = 0; i < 5; i++)
        {
            var l = Txt("Label_Line_" + i, rt, "", FBody, 36, LabelC, TextAlignmentOptions.Left); l.Fit(32); TLb(l.rectTransform, 36, 410 + i * 54, 250, 54); c.labels[i] = l;
            var v = Txt("Value_Line_" + i, rt, "", FLabel, 40, ValueC, TextAlignmentOptions.Right); v.Fit(32); TLb(v.rectTransform, 210, 410 + i * 54, 300, 54); c.values[i] = v;
            var a = Img("Arrow_" + i, rt, HudSpr("Arrow_Small_01_Clean"), Color.white); TLb(a.rectTransform, 520, 410 + i * 54 + 12, 30, 30); c.arrows[i] = a;
        }
        var rb = Img("Relic_Box", rt, MenSpr("Box_01"), Hex("#2A0A08E8")); rb.type = Image.Type.Sliced; rb.pixelsPerUnitMultiplier = 2f; TLb(rb.rectTransform, 30, 690, 530, 140); c.relicBox = rb;
        var rr = Img("SPR_Rim", rb.transform, rimSpr, new Color(1f, 0.69f, 0.25f, 0.7f)); rr.type = Image.Type.Sliced; rr.rectTransform.Stretch(-3, -3, -3, -3);
        c.relicCaption = Txt("Label_Relic", rb.transform, "RELIC", FLabel, 32, Gold, TextAlignmentOptions.Left).Spaced(8); TLb(c.relicCaption.rectTransform, 20, 8, 400, 40);
        var rtx = Txt("Label_Signature", rb.transform, "", FBody, 32, ValueC, TextAlignmentOptions.TopLeft).Wrap(true); rtx.Fit(32); rtx.lineSpacing = -10; TLb(rtx.rectTransform, 20, 46, 490, 88); c.relicText = rtx;
        c.newStamp = PlateImg("Stamp_New", rt, "#443019F2"); TLb(c.newStamp.rectTransform, 436, 34, 100, 46);
        c.newLabel = Txt("Label_New", c.newStamp.transform, "New", FLabel, 32, Parch); c.newLabel.rectTransform.Stretch();
        c.betterMark = PlateImg("Mark_Better", rt, "#163A22F2"); TLb(c.betterMark.rectTransform, 40, 34, 150, 46);
        var ba = Img("Arrow", c.betterMark.transform, HudSpr("Arrow_Small_01_Clean"), GMUIStyle.Green); ba.rectTransform.At(0f, 0.5f, 0f, 0.5f, 10, 0, 28, 28); ba.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
        Txt("Label", c.betterMark.transform, "Better", FLabel, 32, GMUIStyle.Green, TextAlignmentOptions.Left).rectTransform.At(0f, 0.5f, 0f, 0.5f, 46, 0, 100, 44);
        c.frame = Img("SPR_Frame", rt, MenSpr("Frame_Box_Medium_02"), Color.white); c.frame.type = Image.Type.Sliced; c.frame.rectTransform.Stretch();
        c.crown.transform.SetAsLastSibling();
        c.frames = new[] { MenSpr("Frame_Box_Medium_02"), MenSpr("Frame_Box_Large_04"), MenSpr("Frame_Box_Large_06") };
        c.shadows = new[] { MenSpr("Frame_Box_Medium_02_Background"), MenSpr("Frame_Box_Large_04_Background"), MenSpr("Frame_Box_Large_06_Background") };
        c.mults = new[] { 1.6f, 2.4f, 2.45f };
        c.offsets = new[] { new Vector4(56, 32, 54, 31), new Vector4(50, 38, 50, 38), new Vector4(45, 42, 46, 43) };
        foreach (var g in rt.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        return c;
    }

    // ------------------------------------------------------------------ the item tile (stash) and the round socket

    static GMItemTile MakeItemTile(RectTransform parent, string name, float size, bool round, int slot)
    {
        var rt = Node(name, parent); rt.sizeDelta = new Vector2(size, size);
        var hit = rt.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0); hit.raycastTarget = true;
        rt.gameObject.AddComponent<Selectable>().transition = Selectable.Transition.None;
        var t = rt.gameObject.AddComponent<GMItemTile>();
        t.round = round; t.slot = slot;
        t.glow = Img("FX_Rarity", rt, MenSpr("FX_Glow_01"), Color.white);
        t.glow.rectTransform.Stretch(-22, -22, -22, -22);
        if (round)
        {
            t.selected = Img("SPR_Selected", rt, HudSpr("Ring_Medium_01_Clean"), Gold); t.selected.rectTransform.Stretch(-24, -24, -24, -24);
            t.back = Img("SPR_Disc", rt, HudSpr("Circle_01_Med_Clean"), Hex("#2A1A0C")); t.back.rectTransform.Stretch();
            t.icon = Img("ICON", rt, null, Color.white); t.icon.rectTransform.Stretch(size * 0.24f, size * 0.24f, size * 0.24f, size * 0.24f);
            t.renderInset = size * 0.16f; t.iconInset = size * 0.24f;   // inside the round rim
            t.rim = Img("SPR_Rim", rt, HudSpr("Ring_Medium_01_Clean"), Color.white); t.rim.rectTransform.Stretch(-8, -8, -8, -8);
            var caption = InventoryPlate(rt, "Slot_Plate");
            caption.rectTransform.At(.5f, 0, .5f, 1, 0, -10, size + 42, 48);
            var sl = Txt("Label_Slot", caption.transform, slot >= 0 ? GMGear.SlotName(slot) : "", FLabel, 32, LabelC); sl.Fit(32); sl.rectTransform.Stretch(); t.slotLabel = sl;
        }
        else
        {
            t.selected = Img("SPR_Selected", rt, rimSpr, Gold); t.selected.type = Image.Type.Sliced; t.selected.rectTransform.Stretch(-18, -18, -18, -18);
            t.back = Img("SPR_Back", rt, MenSpr("Box_01"), Hex("#2A1A0C")); t.back.type = Image.Type.Sliced; t.back.pixelsPerUnitMultiplier = 2f; t.back.rectTransform.Stretch(6, 6, 6, 6);
            t.smallBack = Img("SPR_SmallBackground", rt, DF("Frame_Box_Small_01_Background"), Hex("#2A1A0C"));
            t.smallBack.type = Image.Type.Sliced; t.smallBack.pixelsPerUnitMultiplier = 3.4f; t.smallBack.rectTransform.Stretch();
            t.icon = Img("ICON", rt, null, Color.white); t.icon.rectTransform.Stretch(size * 0.24f, size * 0.26f, size * 0.24f, size * 0.22f);
            t.renderInset = size * 0.075f; t.iconInset = size * 0.24f;
            t.frame = Img("SPR_Frame", rt, MenSpr("Frame_Box_Medium_02"), Color.white); t.frame.type = Image.Type.Sliced; t.frame.rectTransform.Stretch();
            t.mediumFrame = MenSpr("Frame_Box_Medium_02");
            t.frames = new[] { DF("Frame_Box_Small_01"), MenSpr("Frame_Box_Large_04"), MenSpr("Frame_Box_Large_06") };
            t.mults = new[] { 3.4f, 5.2f, 5.4f };
        }
        t.crown = Img("Crown", rt, MenSpr("Greeble_Curlicue_10"), GMGear.RarityColor(3));
        t.crown.preserveAspect = true;
        t.crown.rectTransform.At(.5f, 1f, .5f, .5f, 0, -4, size * .5f, size * .3f);
        t.domainMark = Img("ICON_Domain", rt, null, Parch);
        t.domainMark.rectTransform.At(1f, 1f, 1f, 1f, -8, -8, size * .24f, size * .24f);
        t.newDot = PlateImg("Stamp_New", rt, "#382614");
        t.newDot.rectTransform.At(0f, 0f, 0f, 0f, 4, 3, 76, 40);
        Txt("Label", t.newDot.transform, "New", FLabel, 32, Parch).rectTransform.Stretch();
        foreach (var g in rt.GetComponentsInChildren<Graphic>(true)) if (g != hit) g.raycastTarget = false;
        return t;
    }

    // ------------------------------------------------------------------ the Armoury

    static readonly string[,] Odds =
    {
        { "Tier", "Worn", "Tempered", "Lordly", "Ancient", "A champion's piece", "The map boss" },
        { "1", "75%", "25%", "0%", "0%", "Worn 50%, Tempered 50%", "Tempered; 1 of the 3 Lordly" },
        { "2", "35%", "50%", "15%", "0%", "Worn 10%, Tempered 55%, Lordly 35%", "Lordly" },
        { "3", "10%", "45%", "40%", "5%", "Tempered 35%, Lordly 50%, Ancient 15%", "Lordly; 1 of the 3 Ancient" },
        { "4 and up", "0%", "30%", "50%", "20%", "Tempered 15%, Lordly 55%, Ancient 30%", "Ancient" },
    };

    static void BuildArmoury(GMUIRoot root, Transform t)
    {
        var s = Layer("Armoury", t);
        var a = s.gameObject.AddComponent<GMArmoury>();
        a.root = root; root.armoury = a;
        root.slotIcons = SlotIconSprites();
        GMGear.SlotIcons = root.slotIcons;
        var shield = Img("Inventory_Pointer", s, null, Color.clear);
        shield.rectTransform.Stretch();
        var body = Node("Inventory_Content", s);
        body.At(.5f, .5f, .5f, .5f, 0, 0, 3640, 1940);
        PlatedLabel(body, "Inventory", 80, 30, 660, 134, 98);
        a.tabGear = PlateButton(body, "Tab_Gear", "Gear", 1240, 66, 260, 80, out _, out a.tabGearPlate);
        a.tabLedger = PlateButton(body, "Tab_Ledger", "Ledger", 1520, 66, 260, 80, out _, out a.tabLedgerPlate);
        a.graveIronLabel = PlatedLabel(body, "Grave-iron", 2740, 60, 560, 84, 48);
        a.oddsButton = PlateButton(body, "Button_Odds", "Drop odds", 3200, 66, 360, 80, out _, out _);

        // ---- the gear tab
        var g = Node("Gear", body); g.Stretch(); a.gearRoot = g.gameObject;
        PlatedLabel(g, "YOUR HERO", 80, 205, 360, 66, 40);
        // round 21 (owner: "the character is squished from the sides, get rid of that border"): no arch; the texture keeps its
        // own aspect and fills the column's height (its empty sides are cropped)
        var arch = Node("Preview", g); TLb(arch, 260, 250, 740, 1220);
        var hglow = Img("SPR_Glow", arch, MenSpr("FX_Glow_01"), Hex("#160E09DD")); hglow.rectTransform.At(0.5f, 0.5f, 0, 40, 900, 1100);
        var floor = Img("SPR_Floor", arch, MenSpr("FX_Glow_01"), Hex("#0E0804C0")); floor.rectTransform.At(0.5f, 0f, 0.5f, 0.5f, 0, 70, 560, 110);
        var holder = Node("Hero_Holder", arch); holder.Stretch(); holder.gameObject.AddComponent<RectMask2D>();
        var raw = Node("Hero_Preview", holder).gameObject.AddComponent<RawImage>(); raw.raycastTarget = false;
        var fit = raw.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 1070f / 920f;
        a.preview = raw; a.previewFit = fit;
        arch.gameObject.AddComponent<GMPreviewFit>().panel = arch;   // round 22: the hero framed whole, centred, ~75% tall
        var miss = PlatedLabel(arch, "Hero preview", 160, 510, 420, 76, 40); a.previewMissing = miss.transform.parent.gameObject;
        // six sockets around him: weapon, armour, gloves on the left; helm, trinket, boots on the right
        int[] order = { 0, 1, 3, 2, 5, 4 };
        for (int k = 0; k < 6; k++)
        {
            int sl = order[k];
            var sock = MakeItemTile(g, "Socket_" + GMGear.SlotName(sl), 132, true, sl);
            sock.RT().At(0f, 1f, 0.5f, 0.5f, k < 3 ? 190 : 1070, -(430 + (k % 3) * 370), 132, 132);
            a.sockets[sl] = sock;
        }

        a.stashTitle = PlatedLabel(g, "STASH", 1240, 205, 1780, 76, 42);
        PlatedLabel(g, "Show", 1240, 310, 140, 66, 36);
        string[] fw = { "All", "Weapon", "Armour", "Helm", "Gloves", "Boots", "Trinket" };
        for (int i = 0; i < 7; i++) a.filters[i] = PlateButton(g, "Filter_" + fw[i], fw[i], 1400 + i * 158, 310, 148, 66, out _, out a.filterPlates[i], 32);
        for (int i = 0; i < 12; i++)
        {
            var tile = MakeItemTile(g, "Tile_" + i, 176, false, -1);
            TLb(tile.RT(), 1240 + (i % 6) * 192, 426 + (i / 6) * 192, 176, 176);
            a.tiles[i] = tile;
        }
        a.equip = PlateButton(g, "Button_Equip", "Equip", 1240, 870, 560, 86, out a.equipLabel, out _);
        a.takeOff = PlateButton(g, "Button_TakeOff", "Take off", 1820, 870, 560, 86, out a.takeOffLabel, out _);
        var sv = PlateButton(g, "Button_Salvage", "Salvage (hold)", 1240, 974, 560, 86, out a.salvageLabel, out _);
        var salvagePlate = sv.targetGraphic;
        Object.DestroyImmediate(sv);   // salvage acts on a hold, not a click
        var hold = Img("SPR_HoldFill", a.salvageLabel.transform.parent, HudSpr("Gradient_Vertical_Solid_01"), Hex("#B3844680")); hold.type = Image.Type.Simple; hold.rectTransform.Stretch(4, 4, 4, 4);
        hold.Filled(Image.FillMethod.Horizontal, 0, 0f); hold.transform.SetSiblingIndex(1);
        a.salvage = a.salvageLabel.transform.parent.gameObject.AddComponent<GMHoldButton>(); a.salvage.fill = hold;
        a.salvageFocus = a.salvage.gameObject.AddComponent<Selectable>();
        a.salvageFocus.targetGraphic = salvagePlate;
        a.temper = PlateButton(g, "Button_Temper", "Temper", 1820, 974, 560, 86, out a.temperLabel, out _);
        a.noteLine = PlatedLabel(g, "Click a piece to choose it.", 1240, 1080, 720, 66, 36);
        PlatedLabel(g, "YOUR STATS", 80, 1462, 380, 60, 40);
        for (int i = 0; i < 10; i++)
        {
            var chip = Node("Stat_" + i, g); TLb(chip, 80 + (i % 5) * 700, 1528 + (i / 5) * 82, 680, 72);
            InventoryPlate(chip, "SPR_Plate").rectTransform.Stretch();
            a.statLabels[i] = Txt("Label", chip, "", FBody, 36, LabelC, TextAlignmentOptions.Left); a.statLabels[i].rectTransform.Stretch(20, 0, 300, 0);
            var v = Txt("Value", chip, "", FLabel, 40, ValueC, TextAlignmentOptions.Right); v.Fit(32); v.rectTransform.Stretch(330, 0, 20, 0); a.statValues[i] = v;
        }

        // ---- the ledger tab: 40 items x 4 rarities
        var lg = Node("Ledger", body); lg.Stretch(); a.ledgerRoot = lg.gameObject;
        a.ledgerTitle = Txt("Title_Ledger", lg, "THE LEDGER", FLabel, 40, LabelC, TextAlignmentOptions.Left).Spaced(8); TLb(a.ledgerTitle.rectTransform, 100, 205, 1600, 46);
        Img("Bar_Ledger", lg, null, Bronze).rectTransform.At(0f, 1f, 0f, 1f, 80, -208, 6, 40);
        for (int i = 0; i < 40; i++)
        {
            var c = new GMArmoury.LedgerCell();
            c.rt = Node("Cell_" + i, lg); TLb(c.rt, 80 + (i % 5) * 700, 262 + (i / 5) * 160, 680, 150);
            c.back = Img("SPR_Back", c.rt, MenSpr("Box_01"), Hex("#120A04D0")); c.back.type = Image.Type.Sliced; c.back.pixelsPerUnitMultiplier = 2f; c.back.rectTransform.Stretch();
            c.icon = Img("ICON", c.rt, null, Color.white); TLb(c.icon.rectTransform, 18, 25, 100, 100);
            c.name = Txt("Label_Name", c.rt, "", FLabel, 38, ValueC, TextAlignmentOptions.Left); ((TextMeshProUGUI)c.name).Fit(32); TLb(c.name.rectTransform, 134, 10, 400, 50);
            c.sub = Txt("Label_Sub", c.rt, "", FBody, 32, LabelC, TextAlignmentOptions.Left); TLb(c.sub.rectTransform, 134, 56, 530, 40);
            c.source = Txt("Label_Source", c.rt, "", FBody, 32, Hex("#C8A060"), TextAlignmentOptions.Left); ((TextMeshProUGUI)c.source).Fit(30); TLb(c.source.rectTransform, 134, 96, 530, 44);
            for (int k = 0; k < 4; k++) { var p = Img("Pip_" + k, c.rt, HudSpr("Objective_Active_01_Clean"), Color.white); TLb(p.rectTransform, 548 + k * 30, 20, 26, 26); c.pips[k] = p; }
            a.cells[i] = c;
        }
        lg.gameObject.SetActive(false);

        // ---- the drop odds panel (the brief's tier table; plain words)
        var op = Node("Odds", body); TLb(op, 820, 330, 2000, 1060); a.oddsPanel = op.gameObject;
        Img("SPR_Veil", op, null, Hex("#070402E6")).rectTransform.Stretch(-900, -900, -900, -900);
        ClothStack(op, 20);
        FrameOn(op, "Frame_Box_Medium_02", 1.04f, new Vector4(86, 49, 83, 48), Bronze, out _);
        Txt("Label_Header", op, "Drop odds", FDisplay, 90, Hex("#F6E7C8"), TextAlignmentOptions.Left).rectTransform.At(0f, 1f, 0f, 1f, 70, -40, 900, 110);
        var lead = Txt("Label_Lead", op, "How likely each rarity is, by difficulty tier. Normal drops are the Warden's chest, vaults, and a lord's piece once you own his relic. A champion's piece is one step better.", FBody, 36, ValueC, TextAlignmentOptions.TopLeft).Wrap();
        lead.lineSpacing = -6; lead.rectTransform.At(0f, 1f, 0f, 1f, 70, -160, 1860, 110);
        float[] cw = { 170, 170, 190, 160, 160, 560, 440 };
        for (int r = 0; r < 5; r++)
        {
            float x = 70;
            if (r > 0) { var band = Img("Row_" + r, op, MenSpr("Box_01"), Hex("#120A04B0")); band.type = Image.Type.Sliced; band.pixelsPerUnitMultiplier = 2f; band.rectTransform.At(0f, 1f, 0f, 1f, 50, -300 - r * 120 + 14, 1900, 110); a.oddsRows[r - 1] = band; }
            for (int c = 0; c < 7; c++)
            {
                var tx = Txt("Cell_" + r + "_" + c, op, Odds[r, c], r == 0 ? FLabel : FBody, r == 0 ? 34 : 36, r == 0 ? LabelC : (c >= 1 && c <= 4 ? (Color)GMGear.RarityColor(c - 1) : ValueC), TextAlignmentOptions.Left).Wrap();
                ((TextMeshProUGUI)tx).Fit(30); tx.lineSpacing = -10;
                tx.rectTransform.At(0f, 1f, 0f, 1f, x, -300 - r * 120 + 10, cw[c] - 16, 110);
                x += cw[c];
            }
        }
        a.oddsClose = PlateButton(op, "Button_Close", "Close", 1620, 940, 300, 80, out _, out _);
        op.gameObject.SetActive(false);

        // round 21 (owner: "i don't think it's a good idea to see the ledger or drop odds"): both stay in code, not on screen
        a.tabGear.gameObject.SetActive(false); a.tabLedger.gameObject.SetActive(false); a.oddsButton.gameObject.SetActive(false);

        // ---- foot: read-only line, back
        a.readOnlyLine = PlatedLabel(body, "Gear can't be changed right now.", 80, 1776, 920, 86, 40);
        a.closeButton = PlateButton(body, "Button_Back", "Back", 3220, 1776, 340, 86, out _, out _);
        a.tipLayer = Layer("Item_Tooltips", s);
        a.selectedCard = a.itemTip = MakeItemTip(a.tipLayer, "Item_Tip");
        a.wornCard = a.compareTip = MakeItemTip(a.tipLayer, "Compare_Tip");
        // only the tiles and the button plates take the pointer
        foreach (var gr in s.GetComponentsInChildren<Graphic>(true))
        {
            var par = gr.transform.parent;
            bool plateOfButton = gr.name == "SPR_Plate" && par != null && (par.GetComponent<Button>() != null || par.GetComponent<GMHoldButton>() != null);
            gr.raycastTarget = gr.GetComponent<GMItemTile>() != null || plateOfButton;
        }
        // The transparent full-screen graphic catches input between the individual plates.
        shield.raycastTarget = true;
        InventoryNavigation(a);
        s.gameObject.SetActive(false);
    }

    // Two columns of sockets feed the six-column stash. Give the pad a path even
    // across the open space around the hero, independently of background selectables.
    static void InventoryNavigation(GMArmoury a)
    {
        Selectable At(GMItemTile t) => t.GetComponent<Selectable>();
        void Link(Selectable from, Selectable left, Selectable right, Selectable up, Selectable down)
        {
            from.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = left,
                selectOnRight = right, selectOnUp = up, selectOnDown = down };
        }
        int[] leftSlots = { 0, 1, 3 }, rightSlots = { 2, 5, 4 };
        for (int row = 0; row < 3; row++)
        {
            var l = At(a.sockets[leftSlots[row]]);
            var r = At(a.sockets[rightSlots[row]]);
            Link(l, null, r, row > 0 ? At(a.sockets[leftSlots[row-1]]) : a.filters[0],
                row < 2 ? At(a.sockets[leftSlots[row+1]]) : a.closeButton);
            Link(r, l, At(a.tiles[row == 0 ? 0 : 6]), row > 0 ? At(a.sockets[rightSlots[row-1]]) : a.filters[0],
                row < 2 ? At(a.sockets[rightSlots[row+1]]) : a.closeButton);
        }
        for (int i = 0; i < a.filters.Length; i++)
            Link(a.filters[i], i == 0 ? At(a.sockets[2]) : a.filters[i-1],
                i == 6 ? a.closeButton : a.filters[i+1], a.closeButton, At(a.tiles[Mathf.Min(i, 5)]));
        for (int i = 0; i < a.tiles.Length; i++)
            Link(At(a.tiles[i]), i % 6 == 0 ? At(a.sockets[i < 6 ? 2 : 5]) : At(a.tiles[i-1]),
                i % 6 == 5 ? a.closeButton : At(a.tiles[i+1]), i < 6 ? a.filters[i] : At(a.tiles[i-6]),
                i < 6 ? At(a.tiles[i+6]) : a.closeButton);
        Link(a.closeButton, At(a.tiles[11]), a.filters[0], At(a.tiles[11]), a.filters[0]);
    }

    // ------------------------------------------------------------------ Spoils

    static void BuildSpoils(GMUIRoot root, Transform t)
    {
        var s = Layer("Spoils", t);
        var sp = s.gameObject.AddComponent<GMSpoils>();
        root.spoils = sp;
        sp.group = s.gameObject.AddComponent<CanvasGroup>();
        Veil("Veil", s, Hex("#070402FF"), true);   // opaque: in linear colour a near-opaque veil still shows the result text through
        var vg = Img("SPR_Vignette", s, MenSpr("Background_Vignette_01"), Hex("#1C1006C0")); vg.rectTransform.Stretch();
        sp.title = Txt("Label_Title", s, "Spoils", FDisplay, 140, Hex("#F6E7C8")); sp.title.rectTransform.At(0.5f, 1f, 0.5f, 0.5f, 0, -170, 2400, 170);
        sp.subtitle = Txt("Label_Sub", s, "", FBody, 46, ValueC); sp.subtitle.rectTransform.At(0.5f, 1f, 0.5f, 0.5f, 0, -290, 2400, 60);
        for (int i = 0; i < 4; i++)
        {
            var slot = Node("Slot_" + i, s); slot.At(0.5f, 0.5f, 0.5f, 0.5f, 0, 40, 590, 960);
            sp.slots[i] = slot;
            var hit = slot.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0); hit.raycastTarget = true;
            var ss = slot.gameObject.AddComponent<GMSpoilsSlot>(); ss.owner = sp; ss.index = i;
            // the face-down back: oak cloth, the plate frame, the March Standard
            var back = Node("Back", slot); back.Stretch();
            ClothStack(back, 10);
            FrameOn(back, "Frame_Box_Medium_02", 1.6f, new Vector4(56, 32, 54, 31), Bronze, out _);
            Crest(back, 300).At(0.5f, 0.5f, 0.5f, 0.5f, 0, 0, 300, 300);
            sp.backs[i] = back.gameObject;
            var card = MakeItemCard(slot, "Card"); card.RT().Stretch();
            sp.cards[i] = card;
            sp.equipButtons[i] = Btn("Button_Equip", slot, "Equip", 0, 1.0f, 200); Place(sp.equipButtons[i], 0.5f, 0f, -150, -96);
            sp.stashButtons[i] = Btn("Button_Stash", slot, "To the stash", 1, 1.0f, 220); Place(sp.stashButtons[i], 0.5f, 0f, 150, -96);
            sp.keepButtons[i] = Btn("Button_Keep", slot, "Keep this", 2, 1.3f, 300); Place(sp.keepButtons[i], 0.5f, 0f, 0, -95);
            sp.statusLabels[i] = Txt("Label_Status", slot, "", FLabel, 42, Gold); sp.statusLabels[i].rectTransform.At(0.5f, 0f, 0.5f, 0.5f, 0, -90, 560, 60);
            var fl = Txt("Label_Full", slot, "Stash full: salvage a piece first", FBody, 34, Gold); fl.Fit(32); fl.rectTransform.At(0.5f, 0f, 0.5f, 0.5f, 0, -160, 580, 50); sp.fullLabels[i] = fl; fl.gameObject.SetActive(false);
            var cl = Txt("Label_Compare", slot, "", FBody, 36, LabelC); cl.Fit(32); cl.rectTransform.At(0.5f, 1f, 0.5f, 0.5f, 0, 40, 640, 50); sp.compareLabels[i] = cl; cl.gameObject.SetActive(false);
        }
        sp.done = Btn("Button_Done", s, "Done", 2, 1.5f, 300); Place(sp.done, 0.5f, 0f, 0, 120);
        s.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ the pickup notice (top right, in battle)

    static void BuildPickupNotice(GMUIRoot root, Transform t)
    {
        var s = Layer("PickupNotice", t);
        var n = s.gameObject.AddComponent<GMPickupNotice>();
        root.pickupNotice = n;
        n.group = s.gameObject.AddComponent<CanvasGroup>(); n.group.blocksRaycasts = false; n.group.interactable = false;
        var holder = Node("Holder", s); holder.At(1f, 1f, 1f, 1f, -60, -60, 940, 170);
        var body = Node("Body", holder); body.Stretch(); n.body = body;
        var plate = Img("SPR_Plate", body, MenSpr("Box_01"), Hex("#1A1008F2")); plate.type = Image.Type.Sliced; plate.pixelsPerUnitMultiplier = 2f; plate.rectTransform.Stretch();
        Img("SPR_Rim", body, rimSpr, new Color(Bronze.r, Bronze.g, Bronze.b, 0.8f)).rectTransform.Stretch(-4, -4, -4, -4);
        n.tile = MakeItemTile(body, "Tile", 130, false, -1); n.tile.RT().At(0f, 0.5f, 0f, 0.5f, 20, 0, 130, 130);
        n.nameLabel = Txt("Label_Name", body, "", FLabel, 44, Parch, TextAlignmentOptions.Left); ((TextMeshProUGUI)n.nameLabel).Fit(34); n.nameLabel.rectTransform.At(0f, 1f, 0f, 1f, 172, -18, 740, 62);
        n.lineLabel = Txt("Label_Line", body, "", FBody, 38, ValueC, TextAlignmentOptions.Left); ((TextMeshProUGUI)n.lineLabel).Fit(32); n.lineLabel.rectTransform.At(0f, 1f, 0f, 1f, 172, -84, 740, 56);
        foreach (var g in s.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        s.gameObject.SetActive(false);
    }
}
#endif
