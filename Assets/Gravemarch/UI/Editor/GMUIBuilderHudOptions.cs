#if UNITY_EDITOR
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static GMUIKit;

/// Gravemarch UI: three HUD directions for the automated combat, drawn as mock-ups for the owner to choose from.
/// Nothing here is in GMUIRoot.prefab; the harness renders them to docs/shots/ui8/hud_option_A/B/C.png.
public static partial class GMUIBuilder
{
    struct MockSkill { public string name; public Domain domain; public int level; public float ready01; }

    static readonly MockSkill[] MockSkills =
    {
        new MockSkill { name = "Marshal’s Cleave", domain = Domain.Iron, level = 4, ready01 = 1f },
        new MockSkill { name = "Grave Spikes", domain = Domain.Bone, level = 3, ready01 = 0.55f },
        new MockSkill { name = "Hoarfrost Field", domain = Domain.Frost, level = 2, ready01 = 0.2f },
        new MockSkill { name = "Witchmark", domain = Domain.Hex, level = 2, ready01 = 0.85f },
        new MockSkill { name = "Crimson Aegis", domain = Domain.Blood, level = 1, ready01 = 0.4f },
    };

    public static void ShootHudOptions(Camera cam, GMUIRoot root, string outDir, StringBuilder notes)
    {
        LoadFonts();
        additive = AssetDatabase.LoadAssetAtPath<Material>(MenRoot + "Materials/MAT_DarkFantasyMenus_General_01_Additive.mat");
        hudAdditive = AssetDatabase.LoadAssetAtPath<Material>(HudRoot + "Materials/MAT_DarkFantasy_HUD_Additive.mat");
        GMUIStyle.DomainIcons = root.domainIcons;
        root.gameObject.SetActive(false);
        string[] names = { "A", "B", "C" };
        string[] what = { "War Belt: one compact belt at the bottom centre", "Muster Roll: the build as a named list down the left edge", "Hero Ring: health and experience ringed round the hero, corners for the two keys" };
        for (int i = 0; i < 3; i++)
        {
            var canvas = GMUIShots.MakeCanvas(cam);
            canvas.name = "HudOption_" + names[i]; canvas.sortingOrder = 60; canvas.planeDistance = 4;
            var t = (RectTransform)canvas.transform;
            var stage = Img("Stage", t, WorldPlate("battle_00_top_down_clean.png"), Color.white); stage.type = Image.Type.Simple; stage.rectTransform.Stretch();
            // a stand-in hero mark at the centre of the high camera's view (the still has no hero in it)
            var hero = Img("Hero_Mark", t, HudSpr("Map_Player_Clean"), Hex("#F1E3C2")); hero.rectTransform.At(0.5f, 0.5f, 0, -40, 90, 90);
            if (i == 0) MockA(t); else if (i == 1) MockB(t); else MockC(t);
            Txt("Option_Label", t, "HUD OPTION " + names[i] + "   (mock-up)", FLabel, 34, Hex("#F1E3C2A0"), TextAlignmentOptions.Right).rectTransform.At(1f, 0f, 1f, 0f, -40, 60, 900, 44);
            foreach (var tr in canvas.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 5;
            Brand(t);
            Canvas.ForceUpdateCanvases();
            GMUIShots.Capture(cam, outDir + "/hud_option_" + names[i] + ".png");
            notes.AppendLine("hud_option_" + names[i] + ".png  " + what[i] + " (mock-up over World’s top-down still; not in the prefab)");
            Object.DestroyImmediate(canvas.gameObject);
        }
        root.gameObject.SetActive(true);
    }

    // ---------------------------------------------------------------- shared mock pieces

    /// One always-on ability: Domain-tinted plate, icon, a dark radial sweep for the time left, a brass frame, its level.
    static RectTransform MockSlot(Transform parent, MockSkill s, float size)
    {
        var rt = Node("Slot_" + s.name.Replace(" ", ""), parent); rt.sizeDelta = new Vector2(size, size);
        var c = GMUIStyle.DomainColor(s.domain);
        Img("SPR_Background", rt, HudSpr("Gradient_Vertical_Solid_01"), new Color(c.r * 0.38f, c.g * 0.38f, c.b * 0.38f, 1f)).rectTransform.Stretch(4, 4, 4, 4);
        Img("ICON", rt, GMUIStyle.DomainIcon(s.domain), c).rectTransform.Stretch(size * 0.2f, size * 0.2f, size * 0.2f, size * 0.2f);
        var cd = Img("SPR_Cooldown", rt, HudSpr("Box_White_01"), new Color(0.02f, 0.01f, 0.05f, 0.8f)); cd.rectTransform.Stretch(4, 4, 4, 4);
        cd.Filled(Image.FillMethod.Radial360, (int)Image.Origin360.Top, 1f - s.ready01); cd.fillClockwise = false;
        var fr = Img("SPR_Frame", rt, DF("Frame_Box_Small_01"), s.ready01 >= 0.999f ? Hex("#FFD86A") : Brass); fr.rectTransform.Stretch(-6, -6, -6, -6);
        var lvPlate = PlateImg("Level", rt, "#0E0A20F6"); lvPlate.rectTransform.At(1f, 0f, 0.5f, 0.5f, -6, 6, size * 0.42f, size * 0.36f);
        var lv = Txt("Label", lvPlate.transform, s.level.ToString(), FLabel, size * 0.28f, Parch); lv.fontSharedMaterial = NumberMaterial(); lv.rectTransform.Stretch();
        return rt;
    }

    static void MockKey(Transform parent, string key, float x, float y, float w)
    {
        var p = PlateImg("Key_" + key.Replace(" ", ""), parent, "#BE3030F6"); p.rectTransform.At(0.5f, 0.5f, 0.5f, 0.5f, x, y, w, 62);
        Txt("Label", p.transform, key, FLabel, 38, Parch).rectTransform.Stretch();
    }

    /// The Lord's Sigil as a large ring with its key.
    static RectTransform MockSigil(Transform parent, float size)
    {
        var u = Node("Sigil", parent); u.sizeDelta = new Vector2(size, size);
        var glow = Img("FX_Ready", u, Spr("SPR_FX_DarkFantasy_Glow_01"), new Color(1f, 0.82f, 0.4f, 0.45f)); if (hudAdditive != null) glow.material = hudAdditive; glow.rectTransform.Stretch(-size * 0.25f, -size * 0.25f, -size * 0.25f, -size * 0.25f);
        Img("SPR_Background", u, DF("Ring_Small_12_Background"), Hex("#1C1440F6")).rectTransform.Stretch(size * 0.04f, size * 0.04f, size * 0.04f, size * 0.04f);
        Img("SPR_Sigil", u, Spr("SPR_FX_DarkFantasy_Sigil_Ring_Medium_02"), new Color(0.95f, 0.88f, 0.7f, 0.55f)).rectTransform.Stretch(size * 0.11f, size * 0.11f, size * 0.11f, size * 0.11f);
        Img("ICON", u, GMUIStyle.DomainIcon(Domain.Bone), GMUIStyle.DomainColor(Domain.Bone)).rectTransform.Stretch(size * 0.3f, size * 0.3f, size * 0.3f, size * 0.3f);
        Img("SPR_Charge", u, DF("Ring_Small_12_Variant_01"), Hex("#FFD27A")).rectTransform.Stretch(-size * 0.13f, 0, -size * 0.13f, 0);
        MockKey(u, "R / RMB", 0, -size * 0.56f, 230);
        var cap = Txt("Label", u, "BONE STORM  READY", FLabel, 34, Gold); cap.fontSharedMaterial = NumberMaterial(); cap.rectTransform.At(0.5f, 1f, 0.5f, 0.5f, 0, 34, 600, 44);
        return u;
    }

    /// The flask with its key and charges, and the roll with its key.
    static RectTransform MockFlaskAndRoll(Transform parent)
    {
        var g = Node("FlaskAndRoll", parent); g.sizeDelta = new Vector2(420, 240);
        var f = Node("Flask", g); f.At(0f, 0.5f, 0f, 0.5f, 0, 10, 180, 180);
        Img("SPR_Flask_Empty", f, DF("Flask_03_Glass"), Hex("#3A0A10E6")).rectTransform.Stretch();
        Img("SPR_Flask_Body", f, DF("Flask_03_Body"), Color.white).rectTransform.Stretch();
        var ff = Img("SPR_Flask_Fill", f, DF("Flask_03_Glass"), Hex("#FF4A3AC8")); ff.type = Image.Type.Simple; ff.rectTransform.Stretch(); ff.Filled(Image.FillMethod.Vertical, (int)Image.OriginVertical.Bottom, 0.6f);
        var n = Txt("Count", f, "2", FLabel, 64, Parch); n.fontSharedMaterial = NumberMaterial(); n.rectTransform.At(1f, 1f, 0.5f, 0.5f, -10, -30, 80, 80);
        MockKey(f, "X", 0, -112, 84);
        var r = Node("Roll", g); r.At(0f, 0.5f, 0f, 0.5f, 230, 10, 150, 150);
        Img("SPR_Background", r, DF("Ring_Small_12_Background"), Hex("#10283CF2")).rectTransform.Stretch();
        Img("ICON", r, Spr("ICON_DarkFantasy_Stat_Speed_01_Stroke"), Hex("#8FE0FF")).rectTransform.Stretch(32, 32, 32, 32);
        Img("SPR_Frame", r, DF("Ring_Small_12_Variant_01"), Hex("#C9C4C4")).rectTransform.Stretch(-18, 0, -18, 0);
        MockKey(r, "SPACE", 0, -112, 170);
        return g;
    }

    static void MockTimer(Transform t, bool withBoss)
    {
        var p = PlateImg("Timer", t, "#1C1440F2"); p.rectTransform.At(0.5f, 1f, 0.5f, 1f, 0, -30, 760, 96);
        Texture(p);
        Txt("Province", p.transform, "Cold Harrow", FDisplay, 60, Hex("#F6E7C8"), TextAlignmentOptions.Left).rectTransform.At(0f, 0.5f, 0f, 0.5f, 30, 0, 400, 80);
        var tm = Txt("Time", p.transform, "3:41", FLabel, 62, Parch, TextAlignmentOptions.Right); tm.fontSharedMaterial = NumberMaterial(); tm.rectTransform.At(1f, 0.5f, 1f, 0.5f, -220, 0, 200, 80);
        Img("ICON_Kills", p.transform, Spr("ICON_DarkFantasy_Status_Dead_01_Underlay"), Hex("#D9D3CB")).rectTransform.At(1f, 0.5f, 1f, 0.5f, -150, 0, 54, 54);
        var k = Txt("Kills", p.transform, "1,279", FLabel, 44, Parch, TextAlignmentOptions.Right); k.fontSharedMaterial = NumberMaterial(); k.rectTransform.At(1f, 0.5f, 1f, 0.5f, -20, 0, 130, 60);
        if (!withBoss) return;
        var back = PlateImg("Boss", t, "#0C0820D8"); back.rectTransform.At(0.5f, 1f, 0.5f, 1f, 0, -140, 1500, 150);
        Txt("Name", back.transform, "The Lord of Cold Harrow", FDisplay, 70, Hex("#FFE9A8")).rectTransform.At(0.5f, 1f, 0.5f, 1f, 0, -4, 1200, 84);
        var fill = Bar("Bar", back.transform, 1380, 44, Hex("#F13131"), out var brt); brt.At(0.5f, 0f, 0.5f, 0f, 0, 14, 1380, 44); fill.fillAmount = 0.81f;
    }

    // ---------------------------------------------------------------- A: War Belt

    static void MockA(RectTransform t)
    {
        MockTimer(t, true);
        var shade = Img("Shade", t, MenSpr("Gradient_Vertical_01"), Hex("#060308B0"));
        shade.rectTransform.anchorMin = new Vector2(0, 0); shade.rectTransform.anchorMax = new Vector2(1, 0); shade.rectTransform.pivot = new Vector2(0.5f, 0); shade.rectTransform.sizeDelta = new Vector2(0, 520);
        var belt = Node("Belt", t); belt.At(0.5f, 0f, 0.5f, 0f, 0, 50, 1900, 400);
        // abilities in one row, the Sigil in the middle of them
        float x = -2 * 150f - 190f;
        for (int i = 0; i < MockSkills.Length; i++)
        {
            if (i == 3) x += 380f;
            MockSlot(belt, MockSkills[i], 130).At(0.5f, 1f, 0.5f, 0.5f, x, -100, 130, 130);
            x += 150f;
        }
        MockSigil(belt, 230).At(0.5f, 1f, 0.5f, 0.5f, 55, -90, 230, 230);
        // health across the belt, experience as a thin line under it
        var hp = Bar("Health", belt, 1500, 70, Hex("#D8242E"), out var hrt); hrt.At(0.5f, 0f, 0.5f, 0f, 0, 60, 1500, 70); hp.fillAmount = 0.67f;
        var ht = Txt("Label", hrt, "742 / 1100", FLabel, 44, Parch); ht.fontSharedMaterial = NumberMaterial(); ht.rectTransform.Stretch();
        var xp = Bar("XP", belt, 1500, 30, Gold, out var xrt); xrt.At(0.5f, 0f, 0.5f, 0f, 0, 22, 1500, 30); xp.fillAmount = 0.58f;
        var lv = Txt("Level", belt, "Level 14", FLabel, 44, Gold, TextAlignmentOptions.Right); lv.fontSharedMaterial = NumberMaterial(); lv.rectTransform.At(0.5f, 0f, 1f, 0.5f, -770, 60, 300, 60);
        MockFlaskAndRoll(belt).At(0.5f, 0f, 0f, 0.5f, 800, 150, 420, 240);
    }

    // ---------------------------------------------------------------- B: Muster Roll

    static void MockB(RectTransform t)
    {
        MockTimer(t, true);
        var col = PlateImg("Roll", t, "#1C1440F0"); col.rectTransform.At(0f, 1f, 0f, 1f, 40, -40, 640, 812);
        Texture(col);
        Crest(col.transform, 120).At(0f, 1f, 0f, 1f, 14, -14, 120, 120);
        Txt("Hero", col.transform, "Marshal", FLabel, 52, Hex("#FFF3D6"), TextAlignmentOptions.Left).rectTransform.At(0f, 1f, 0f, 1f, 150, -18, 300, 60);
        var lv = Txt("Level", col.transform, "Level 14", FLabel, 40, Gold, TextAlignmentOptions.Right); lv.fontSharedMaterial = NumberMaterial(); lv.rectTransform.At(1f, 1f, 1f, 1f, -24, -24, 240, 50);
        var hp = Bar("Health", col.transform, 470, 54, Hex("#D8242E"), out var hrt); hrt.At(0f, 1f, 0f, 1f, 148, -84, 470, 54); hp.fillAmount = 0.67f;
        var ht = Txt("Label", hrt, "742 / 1100", FLabel, 34, Parch); ht.fontSharedMaterial = NumberMaterial(); ht.rectTransform.Stretch();
        var xp = Bar("XP", col.transform, 600, 26, Gold, out var xrt); xrt.At(0f, 1f, 0f, 1f, 20, -150, 600, 26); xp.fillAmount = 0.58f;
        Txt("Caption", col.transform, "FIRING ON THEIR OWN", FLabel, 30, Dim, TextAlignmentOptions.Left).Spaced(4).rectTransform.At(0f, 1f, 0f, 1f, 24, -190, 560, 40);
        for (int i = 0; i < MockSkills.Length; i++)
        {
            var s = MockSkills[i];
            var row = PlateImg("Row_" + i, col.transform, "#0E0A20C0"); row.rectTransform.At(0f, 1f, 0f, 1f, 16, -236 - i * 112, 608, 104);
            MockSlot(row.transform, s, 86).At(0f, 0.5f, 0f, 0.5f, 10, 0, 86, 86);
            Txt("Name", row.transform, s.name, FLabel, 38, GMUIStyle.DomainColor(s.domain), TextAlignmentOptions.Left).rectTransform.At(0f, 1f, 0f, 1f, 112, -8, 480, 46);
            var bar = Bar("Cooldown", row.transform, 470, 28, s.ready01 >= 0.999f ? Gold : Hex("#9A8CC8"), out var brt); brt.At(0f, 0f, 0f, 0f, 112, 12, 470, 28); bar.fillAmount = s.ready01;
        }
        var foot = PlateImg("Keys", t, "#1C1440F0"); foot.rectTransform.At(0f, 0f, 0f, 0f, 40, 60, 900, 400);
        Texture(foot);
        MockSigil(foot.transform, 220).At(0f, 0.5f, 0.5f, 0.5f, 200, 10, 220, 220);
        MockFlaskAndRoll(foot.transform).At(0f, 0.5f, 0f, 0.5f, 430, 20, 420, 240);
    }

    // ---------------------------------------------------------------- C: Hero Ring

    static void MockC(RectTransform t)
    {
        MockTimer(t, true);
        // health (left half, red) and experience (right half, gold) as two arcs round the hero
        var ring = Node("HeroRing", t); ring.At(0.5f, 0.5f, 0, -40, 520, 520);
        Img("Track", ring, HudSpr("Ring_Medium_01_Underlay"), Hex("#06031480")).rectTransform.Stretch();
        var hp = Img("Health", ring, HudSpr("Ring_Medium_01_Clean"), Hex("#FF3A44")); hp.rectTransform.Stretch();
        hp.Filled(Image.FillMethod.Radial360, (int)Image.Origin360.Bottom, 0.5f * 0.67f); hp.fillClockwise = true;
        var xp = Img("XP", ring, HudSpr("Ring_Medium_01_Clean"), Gold); xp.rectTransform.Stretch(18, 18, 18, 18);
        xp.Filled(Image.FillMethod.Radial360, (int)Image.Origin360.Bottom, 0.5f * 0.58f); xp.fillClockwise = false;
        var ht = Txt("HP", ring, "742", FLabel, 44, Hex("#FF8A8A"), TextAlignmentOptions.Right); ht.fontSharedMaterial = NumberMaterial(); ht.rectTransform.At(0f, 0.5f, 1f, 0.5f, -14, 0, 200, 54);
        var lv = Txt("Level", ring, "Lv 14", FLabel, 44, Gold, TextAlignmentOptions.Left); lv.fontSharedMaterial = NumberMaterial(); lv.rectTransform.At(1f, 0.5f, 0f, 0.5f, 14, 0, 220, 54);
        // abilities on a shallow arc under the hero
        for (int i = 0; i < MockSkills.Length; i++)
        {
            float a = (i - (MockSkills.Length - 1) * 0.5f) * 20f * Mathf.Deg2Rad;
            MockSlot(ring, MockSkills[i], 112).At(0.5f, 0.5f, Mathf.Sin(a) * 430f, -Mathf.Cos(a) * 430f, 112, 112);
        }
        // the two things the player presses live in the bottom corners
        MockFlaskAndRoll(t).At(0f, 0f, 0f, 0f, 70, 110, 420, 240);
        MockSigil(t, 260).At(1f, 0f, 1f, 0f, -150, 150, 260, 260);
    }
}
#endif
