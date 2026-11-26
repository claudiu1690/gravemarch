#if UNITY_EDITOR
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static GMUIKit;

/// Gravemarch UI (round 28): the three main-menu designs (docs/briefs/r28_menu_designs.md) as mock-ups for GMR28Menu.
/// Positions are the brief's 1920 x 1080 pixels; the canvases are the 3840 x 2160 design (x 2). Palette as the brief.
public static partial class GMUIBuilder
{
    static readonly Color R28Oak = Hex("#2B1D12"), R28OakEdge = Hex("#6B4A2A"), R28Iron = Hex("#2A2F3A"), R28Brass = Hex("#B8893A"),
        R28Gold = Hex("#E8B84A"), R28Bright = Hex("#FFD772"), R28Parch = Hex("#E9DFC6"), R28Dim = Hex("#A99F8A"), R28Green = Hex("#8FC46A"), R28Night = Hex("#1B2350");

    /// Top-left placement in the brief's 1080p pixels.
    static RectTransform Px(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x * 2f, -y * 2f); rt.sizeDelta = new Vector2(w * 2f, h * 2f); return rt;
    }

    static GameObject R28Canvas(string name)
    {
        LoadFonts();
        additive = AssetDatabase.LoadAssetAtPath<Material>(MenRoot + "Materials/MAT_DarkFantasyMenus_General_01_Additive.mat");
        var go = new GameObject(name, typeof(RectTransform)); go.layer = 5;
        go.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay; go.AddComponent<CanvasScaler>();
        return go;
    }

    static void R28Finish(GameObject go)
    {
        foreach (var g in go.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = go.layer;
    }

    public static GameObject Blank() => R28Canvas("R28_Blank");

    static Sprite GearSprite(string id, int rarity)
    {
        string p = $"Assets/Gravemarch/UI/Resources/GearRenders/{id}_{rarity}.png";
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(p); if (s) return s;
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p); return t ? Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f)) : null;
    }

    static TextMeshProUGUI R28Text(Transform parent, string name, string text, TMP_FontAsset font, float px, Color c, TextAlignmentOptions al = TextAlignmentOptions.Left)
    {
        var t = Txt(name, parent, text, font, px * 2f, c, al); t.textWrappingMode = TextWrappingModes.NoWrap; t.enableAutoSizing = false; return t;
    }

    /// A textured plate in a colour (grain, wear and a soft vignette over the fill, never a flat tone), edged by thin
    /// strips in `edge`. `frame`: optionally a Synty frame (hollow) over it instead of the strips.
    static Image R28Plate(string name, Transform parent, Color fill, Color edge, string frame = null, float edgePx = 3f)
    {
        var p = Img(name, parent, null, fill);
        if (grainSpr == null) MakeCardTextures();
        var clip = Node("Texture", p.transform); clip.Stretch(0, 0, 0, 0); clip.gameObject.AddComponent<RectMask2D>();
        // grain that darkens (textured, never lighter or greyer), stretched over the whole plate
        var grain = Img("SPR_Grain", clip, grainSpr, new Color(0f, 0f, 0f, 0.30f)); grain.type = Image.Type.Simple; grain.rectTransform.Stretch();
        var vig = Img("SPR_Vignette", clip, MenSpr("Menu_Gradient_Vignette_01"), new Color(0, 0, 0, 0.35f)); vig.rectTransform.Stretch();
        if (frame != null)
        {
            var f = Img("SPR_Frame", p.transform, MenSpr(frame), edge); f.type = Image.Type.Sliced; f.pixelsPerUnitMultiplier = 2.2f; f.rectTransform.Stretch(-14, -14, -14, -14);
        }
        else
        {
            float e = edgePx * 2f;
            foreach (var (n, amin, amax, size) in new[] { ("T", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, e)), ("B", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, e)), ("L", new Vector2(0, 0), new Vector2(0, 1), new Vector2(e, 0)), ("R", new Vector2(1, 0), new Vector2(1, 1), new Vector2(e, 0)) })
            {
                var st = Img("Edge_" + n, p.transform, null, edge); var r = st.rectTransform;
                r.anchorMin = amin; r.anchorMax = amax; r.pivot = new Vector2(amin.x == amax.x ? amin.x : 0.5f, amin.y == amax.y ? amin.y : 0.5f);
                r.sizeDelta = size; r.anchoredPosition = Vector2.zero;
            }
        }
        return p;
    }

    static void Rivets(RectTransform r, Color c, float inset)
    {
        foreach (var (ax, ay) in new[] { (0f, 1f), (1f, 1f), (0f, 0f), (1f, 0f) })
        {
            var d = Img("Rivet", r, HudSpr("Objective_Active_01_Clean"), c); var rt = d.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay); rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = new Vector2(22, 22);
            rt.anchoredPosition = new Vector2(ax < 0.5f ? inset : -inset, ay < 0.5f ? inset : -inset);
        }
    }

    // ------------------------------------------------------------------ Design 1: The Muster
    public static GameObject Muster(GMR28Menu.SaveFacts f, bool save)
    {
        var go = R28Canvas(save ? "R28_Muster" : "R28_Muster_NoSave"); var s = (RectTransform)go.transform;
        // title: gold blackletter, top left, about half today's size, a thin brass rule under it
        var title = R28Text(s, "Title", "Gravemarch", FDisplay, 112, Color.white); LogoStyle(title, 0); Px(title.rectTransform, 96, 64, 560, 130);
        title.alignment = TextAlignmentOptions.BottomLeft;
        var rule = Img("Title_Rule", s, MenSpr("Line_Horizontal_01"), R28Brass); Px(rule.rectTransform, 96, 200, 470, 4);

        // the Continue card (the whole card is the button): hammered iron, thin brass frame and rivets
        var card = R28Plate("Card", s, R28Iron, R28Brass, "Frame_Box_Medium_02"); Px(card.rectTransform, 96, 270, 640, 330);
        Rivets(card.rectTransform, R28Brass, 20);
        var cr = card.rectTransform;
        if (save)
        {
            Px(R28Text(cr, "Heading", "CONTINUE", FLabel, 24, R28Gold).Spaced(8).rectTransform, 40, 30, 400, 32);
            Px(R28Text(cr, "Land", f.land, FLabel, 66, R28Parch).rectTransform, 38, 60, 520, 80);
            // the sky chip
            var chip = R28Plate("SkyChip", cr, R28Night, R28Brass); Px(chip.rectTransform, 40, 150, 150, 44);
            var star = Img("ICON", chip.transform, Spr("ICON_DarkFantasy_Map_Star_01_Clean"), R28Parch); Px(star.rectTransform, 12, 9, 26, 26);
            Px(R28Text(chip.transform, "Sky", f.sky, FLabel, 26, R28Parch).rectTransform, 48, 6, 96, 32);
            // the provinces bar: gold on oak, the words under it
            var track = R28Plate("Bar", cr, R28Oak, R28OakEdge); Px(track.rectTransform, 40, 214, 520, 22);
            var fill = Img("Fill", track.transform, null, R28Gold); fill.rectTransform.anchorMin = new Vector2(0, 0); fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(f.held / (float)Mathf.Max(1, f.total)), 1); fill.rectTransform.offsetMin = new Vector2(6, 6); fill.rectTransform.offsetMax = new Vector2(0, -6);
            Px(R28Text(cr, "Held", f.held + " of " + f.total + " provinces held", FLabel, 26, R28Parch).rectTransform, 40, 240, 520, 34);
            // the Sigil carried
            var sig = Img("SigilIcon", cr, Spr("ICON_DarkFantasy_Status_Dead_01_Stroke"), R28Parch); Px(sig.rectTransform, 40, 284, 30, 30);
            Px(R28Text(cr, "Carrying", string.IsNullOrEmpty(f.sigilName) ? "Carrying no Sigil" : "Carrying: " + f.sigilName, FLabel, 28, R28Parch).rectTransform, 78, 280, 480, 36);
        }
        else
        {
            Px(R28Text(cr, "Heading", "NEW GAME", FLabel, 24, R28Gold).Spaced(8).rectTransform, 40, 30, 400, 32);
            Px(R28Text(cr, "Line", "Begin at Gallowgate.", FLabel, 52, R28Parch).rectTransform, 38, 130, 520, 70);
        }
        var arrow = Img("Arrow", cr, MenSpr("Arrow_Small_01"), R28Gold); arrow.preserveAspect = true; Px(arrow.rectTransform, 566, 140, 52, 52); arrow.rectTransform.pivot = new Vector2(0.5f, 0.5f); arrow.rectTransform.anchoredPosition += new Vector2(52, -52); arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, -90f);

        // the oak plank buttons (New Game hidden without a save; then Options moves up)
        float y = 624f;
        if (save) { Plank(s, "New Game", 96, y, true); y += 80f; }
        Plank(s, "Options", 96, y, false);
        // Credits and Quit: small text links, dim parchment
        var links = R28Text(s, "Links", "Credits      ·      Quit", FLabel, 30, R28Dim); Px(links.rectTransform, 100, 1000, 400, 40);

        // the Armoury plate under the hero: name, level, four worn pieces in their rarity frames
        if (save)
        {
            var ap = R28Plate("Armoury", s, R28Oak, R28Brass); Px(ap.rectTransform, 1180, 972, 400, 64);
            Px(R28Text(ap.transform, "Name", "Armoury", FLabel, 30, R28Gold).rectTransform, 18, 6, 160, 34);
            Px(R28Text(ap.transform, "Level", "Level " + f.level, FLabel, 22, R28Parch).rectTransform, 18, 36, 160, 26);
            int n = 0;
            foreach (var (id, r, _) in f.worn.Take(4))
            {
                float x = 180 + n * 54; n++;
                var bx = Img("Gear_" + id, ap.transform, null, Hex("#120A06F0")); Px(bx.rectTransform, x, 7, 50, 50);
                var gi = Img("Render", bx.transform, GearSprite(id, r), Color.white); gi.preserveAspect = true; gi.rectTransform.Stretch(4, 4, 4, 4);
                var fr = Img("Frame", bx.transform, MenSpr("Frame_Box_Small_01"), GMGear.RarityColor(r)); fr.type = Image.Type.Sliced; fr.pixelsPerUnitMultiplier = 2.2f; fr.rectTransform.Stretch(-3, -3, -3, -3);
            }
        }
        R28Finish(go); return go;
    }

    /// A wide oak plank with a brass cap at its left end; hover: cap, frame and words bright gold, slid 12 px right.
    static void Plank(RectTransform s, string label, float x, float y, bool hover)
    {
        var p = R28Plate("Button_" + label.Replace(" ", ""), s, R28Oak, hover ? R28Bright : R28OakEdge, null, hover ? 3f : 2f);
        Px(p.rectTransform, x + (hover ? 12f : 0f), y, 640, 68);
        var cap = R28Plate("Cap", p.transform, hover ? R28Bright : R28Brass, hover ? Hex("#FFF0B8") : Hex("#7A5A26"), null, 2f); Px(cap.rectTransform, 0, 0, 24, 68);
        var stud = Img("Stud", cap.transform, HudSpr("Objective_Active_01_Clean"), hover ? Hex("#7A4E10") : Hex("#3A2A14")); Px(stud.rectTransform, 5, 26, 14, 16);
        if (hover) { var glow = Img("Glow", p.transform, MenSpr("FX_Glow_01"), new Color(1f, 0.82f, 0.4f, 0.22f)); if (additive) glow.material = additive; glow.rectTransform.Stretch(-30, -30, -30, -30); glow.transform.SetAsFirstSibling(); }
        Px(R28Text(p.transform, "Label", label, FLabel, 34, hover ? R28Bright : R28Parch).rectTransform, 48, 12, 560, 44);
    }

    // ------------------------------------------------------------------ Design 2: The War Table (objects in the scene)
    public static void WarTableObjects(GMR28Menu.SaveFacts f, GMR28Menu.WorldRectFn place, Camera cam)
    {
        LoadFonts();
        // the cloth title: gold thread on a dark blue cloth across the far rim, slightly folded
        {
            var cv = place("R28_ClothTitle", 560, 36, 800, 150, out _); var r = (RectTransform)cv.transform;
            var cloth = R28Plate("Cloth", r, R28Night, R28Gold, null, 4f); cloth.rectTransform.Stretch();
            var fold = Img("Fold", cloth.transform, MenSpr("Gradient_Horizontal_01"), new Color(0, 0, 0, 0.35f)); fold.rectTransform.anchorMin = new Vector2(0.62f, 0); fold.rectTransform.anchorMax = new Vector2(0.7f, 1); fold.rectTransform.offsetMin = fold.rectTransform.offsetMax = Vector2.zero;
            var t = R28Text(r, "Title", "Gravemarch", FDisplay, 104, R28Gold, TextAlignmentOptions.Center); t.rectTransform.Stretch(20, 10, 20, 10); LogoStyle(t, 0);
            R28Finish(cv.gameObject);
        }
        // the parchment tag tied to your front-line banner: Continue, the land and sky, provinces held
        {
            var cv = place("R28_Tag", 1200, 360, 440, 150, out _); var r = (RectTransform)cv.transform;
            var tag = Img("Tag", r, MenSpr("Box_Small_Parchment_02_Variant_01"), R28Parch); tag.type = Image.Type.Sliced; tag.rectTransform.Stretch();
            var ink = Hex("#3A2412");
            var ct = R28Text(r, "Continue", "Continue", FDisplay, 58, ink); ct.fontSharedMaterial = FDisplay.material; Px(ct.rectTransform, 30, 4, 400, 70);
            var lt = R28Text(r, "Land", f.land + ", " + f.sky, FLabel, 32, ink); lt.fontSharedMaterial = FLabel.material; Px(lt.rectTransform, 32, 70, 400, 38);
            var ht = R28Text(r, "Held", f.held + " of " + f.total + " provinces held", FLabel, 30, ink); ht.fontSharedMaterial = FLabel.material; Px(ht.rectTransform, 32, 106, 400, 36);
            R28Finish(cv.gameObject);
        }
        // five brass plaques nailed to the near rim; the Armoury in its hover state (bright, an iron marker beside it)
        string[] words = { "New Game", "Armoury", "Options", "Credits", "Quit" };
        for (int i = 0; i < words.Length; i++)
        {
            bool hover = words[i] == "Armoury";
            float x = 144 + i * 336;
            var cv = place("R28_Plaque_" + i, x, 930, 300, 80, out _); var r = (RectTransform)cv.transform;
            if (hover) { var gl = Img("Glow", r, MenSpr("FX_Glow_01"), new Color(1f, 0.8f, 0.35f, 0.9f)); if (additive) gl.material = additive; gl.rectTransform.Stretch(-120, -90, -120, -90); }
            var plate = R28Plate("Brass", r, hover ? R28Bright : R28Brass, hover ? Hex("#FFF4C8") : Hex("#6E4E1C"), null, hover ? 6f : 4f); plate.rectTransform.Stretch();
            plate.transform.Find("Texture/SPR_Grain").GetComponent<Image>().color = new Color(0, 0, 0, hover ? 0.06f : 0.2f);   // brass: a light grain
            plate.transform.Find("Texture/SPR_Vignette").GetComponent<Image>().color = new Color(0, 0, 0, hover ? 0.05f : 0.45f);   // the hovered plaque shines
            foreach (var nx in new[] { 18f, 266f }) { var nail = Img("Nail", r, HudSpr("Objective_Active_01_Clean"), Hex("#3A2A14")); Px(nail.rectTransform, nx, 32, 16, 16); }
            var t = R28Text(r, "Label", words[i], FLabel, 36, Hex("#2A1808"), TextAlignmentOptions.Center); t.rectTransform.Stretch(30, 2, 30, 2);
            t.fontSharedMaterial = FLabel.material;   // engraved: no soft shadow (it drew boxes in world space)
            R28Finish(cv.gameObject);
            if (hover)
            {
                // the iron marker slid onto the rim beside it: an iron arrowhead edged in brass, pointing at the plaque
                var mk = place("R28_Marker", x - 58, 940, 50, 60, out _); var mr = (RectTransform)mk.transform;
                var edge = Img("Edge", mr, MenSpr("Arrow_Small_01"), R28Bright); edge.rectTransform.Stretch(-6, -6, -6, -6); edge.rectTransform.localRotation = Quaternion.Euler(0, 0, -90f);
                var m = Img("Marker", mr, MenSpr("Arrow_Small_01"), R28Iron); m.rectTransform.Stretch(); m.rectTransform.localRotation = Quaternion.Euler(0, 0, -90f);
                R28Finish(mk.gameObject);
            }
        }
    }

    // ------------------------------------------------------------------ Design 3: The Headstone
    public static GameObject HeadstoneMenu(GMR28Menu.SaveFacts f)
    {
        var go = R28Canvas("R28_Headstone"); var s = (RectTransform)go.transform;
        // the worn-stone band behind the column, x 560 to 1360, fading to nothing at both sides
        if (grainSpr == null) MakeCardTextures();
        const int slices = 40; float bx = 560f, bw = 800f;
        for (int i = 0; i < slices; i++)
        {
            float t = (i + 0.5f) / slices, a = Mathf.Pow(Mathf.Sin(t * Mathf.PI), 0.8f);
            var sl = Img("Band_" + i, s, null, new Color(0.075f, 0.05f, 0.035f, 0.78f * a)); Px(sl.rectTransform, bx + i * bw / slices, 400, bw / slices + 0.5f, 680);
            var top = Img("BandTop_" + i, s, MenSpr("Gradient_Vertical_01"), new Color(0.075f, 0.05f, 0.035f, 0.78f * a)); Px(top.rectTransform, bx + i * bw / slices, 330, bw / slices + 0.5f, 70);
            var gr = Img("Grain", sl.transform, grainSpr, new Color(0.55f, 0.42f, 0.28f, 0.10f * a)); gr.type = Image.Type.Tiled; gr.pixelsPerUnitMultiplier = 0.5f; gr.rectTransform.Stretch();
        }
        // the title: large and centred, bone-white stone with a gold edge, as if carved and gilded
        var title = R28Text(s, "Title", "Gravemarch", FDisplay, 190, Hex("#F1E8D4"), TextAlignmentOptions.Center);
        title.fontSharedMaterial = MakeMaterial("GM_R28_Carved.mat", FDisplay, 0.12f, R28Gold, false);
        Px(title.rectTransform, 410, 120, 1100, 230);
        // the thin gold rule with a small crest
        foreach (var side in new[] { -1f, 1f })
        {
            var ln = Img("Rule", s, MenSpr("Line_Horizontal_01"), R28Gold); Px(ln.rectTransform, side < 0 ? 660 : 984, 382, 276, 4);
        }
        var crest = Img("Crest", s, DF("Frame_Diamond_04"), R28Gold); Px(crest.rectTransform, 946, 370, 28, 28);
        // the list
        float yy = 450f;
        if (f.has)
        {
            Word(s, "Continue", yy, 60, true, R28Parch);
            Px(R28Text(s, "SaveLine", f.land + ", " + f.sky + "  ·  " + f.held + " of " + f.total + " provinces held", FLabel, 28, R28Parch, TextAlignmentOptions.Center).rectTransform, 560, 524, 800, 36);
        }
        Word(s, "New Game", 610, 36, false, R28Parch);
        Word(s, "Armoury", 674, 36, false, R28Parch);
        Word(s, "Options", 738, 36, false, R28Parch);
        Word(s, "Credits", 802, 36, false, R28Dim);
        Word(s, "Quit", 866, 36, false, R28Dim);
        R28Finish(go); return go;
    }

    /// One centred word of the list; hover: bright gold with two gold blade marks sliding in from both sides.
    static void Word(RectTransform s, string w, float y, float px, bool hover, Color rest)
    {
        var t = R28Text(s, "Word_" + w.Replace(" ", ""), w, FLabel, px, hover ? R28Bright : rest, TextAlignmentOptions.Center);
        Px(t.rectTransform, 560, y, 800, px * 1.25f);
        if (!hover) return;
        float half = t.GetPreferredValues(w).x / 4f;   // design units / 2 = 1080p px; half the word's width
        foreach (var side in new[] { -1f, 1f })
        {
            var b = Img("Blade", s, MenSpr("Arrow_Small_01"), R28Bright);
            Px(b.rectTransform, 960 + side * (half + 34) - 9, y + px * 0.62f - 22, 18, 44);   // a long thin point: a blade mark
            b.rectTransform.pivot = new Vector2(0.5f, 0.5f); b.rectTransform.anchoredPosition += new Vector2(18, -44);
            b.rectTransform.localRotation = Quaternion.Euler(0, 0, side < 0 ? -90f : 90f);
        }
        var glow = Img("Glow", s, MenSpr("FX_Glow_01"), new Color(1f, 0.82f, 0.4f, 0.18f)); if (additive) glow.material = additive; Px(glow.rectTransform, 960 - half - 60, y - 10, half * 2 + 120, px * 1.45f); glow.transform.SetSiblingIndex(t.transform.GetSiblingIndex());
    }
}
#endif
