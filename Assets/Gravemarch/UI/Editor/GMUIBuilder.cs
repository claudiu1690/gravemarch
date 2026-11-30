#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static GMUIKit;

/// Builds Assets/Gravemarch/UI/GMUIRoot.prefab from Synty's INTERFACE Dark Fantasy HUD and Menus kits
/// (prefabs, sprites, fonts and materials in their own colours), composed as Gravemarch's own screens.
/// Canvas reference is 3840 x 2160, the size Synty authored the kit for; every number below is in those units.
/// Run: Tools/RunUnity.ps1 -Method GMUIBuilder.Build
public static partial class GMUIBuilder
{
    public const string PrefabPath = "Assets/Gravemarch/UI/GMUIRoot.prefab";

    static Color Parch { get { return GMUIStyle.Parchment; } }
    static Color Dim { get { return GMUIStyle.Dim; } }
    static Color Gold { get { return GMUIStyle.Gold; } }
    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    static Material additive;

    public static void Build()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = BuildRoot();
        PrefabUtility.SaveAsPrefabAsset(root.gameObject, PrefabPath);
        AssetDatabase.SaveAssets();
        Debug.Log("[GMUI] built " + PrefabPath);
    }

    public static GMUIRoot BuildRoot()
    {
        LoadFonts();
        additive = AssetDatabase.LoadAssetAtPath<Material>(MenRoot + "Materials/MAT_DarkFantasyMenus_General_01_Additive.mat");

        var go = new GameObject("GMUIRoot", typeof(RectTransform));
        go.layer = 5;
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
        var sc = go.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(3840, 2160); sc.matchWidthOrHeight = 1f;
        go.AddComponent<GraphicRaycaster>();
        var root = go.AddComponent<GMUIRoot>();
        root.canvas = canvas;
        root.domainIcons = new[]
        {
            Spr("ICON_DarkFantasy_Status_Dead_01_Stroke"), Spr("ICON_DarkFantasy_Status_Cold_01_Stroke"), Spr("ICON_DarkFantasy_Status_Cursed_02_Stroke"),
            Spr("ICON_DarkFantasy_Status_Burninating_01_Stroke"), Spr("ICON_DarkFantasy_Status_Bleeding_01_Stroke"), Spr("ICON_DarkFantasy_Status_Armor_01_Stroke"),
        };
        GMUIStyle.DomainIcons = root.domainIcons;
        root.kindIcons = new[]
        {
            Spr("ICON_DarkFantasy_Map_Home_01_Clean"), Spr("ICON_DarkFantasy_Map_Skull_01_Clean"), Spr("ICON_DarkFantasy_Map_Treasure_01_Clean"),
            Spr("ICON_DarkFantasy_Map_Monster_01_Clean"), Spr("ICON_DarkFantasy_Map_Dragon_01_Clean"),
        };
        GMUIStyle.KindIcons = root.kindIcons;
        var t = go.transform;

        BuildBackdrop(root, t);
        BuildTitle(root, t);
        BuildCreateHero(root, t);
        BuildMap(root, t);
        BuildBattle(root, t);
        BuildPickupNotice(root, t);
        BuildDim(root, t);
        BuildLevelUp(root, t);
        BuildPause(root, t);
        root.runeArt = new GMRunesScreen.Art
        {
            oak = MenSpr("Box_01"),
            bronze = rimSpr,
            frame = MenSpr("Frame_Box_Medium_02"),
            sword = Resources.Load<Sprite>("GearRenders/executioners_greatsword_0") ??
                Spr("ICON_DarkFantasy_Inventory_Swords_01_Clean"),
            display = FDisplay,
            body = FBody
        };
        BuildSkillTip(root, t);
        BuildResult(root, t);
        BuildSpoils(root, t);
        BuildOptions(root, t);
        BuildArmoury(root, t);
        BuildCredits(root, t);
        BuildSigilChoice(root, t);   // round 31: last, so it sits over the HUD, pause and level-up

        Brand(go.transform);
        BoneText(go.transform);
        foreach (var tr in go.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 5;
        root.Init();
        root.Apply(FlowState.Title);
        return root;
    }

    // ------------------------------------------------------------------ shared pieces

    static RectTransform Layer(string name, Transform parent)
    {
        var rt = Node(name, parent);
        rt.Stretch();
        return rt;
    }

    /// Synty's recipe for every panel and button: a tinted "_Background" sprite under a bevelled frame sprite.
    /// Returns the content rect that sits between the two.
    static RectTransform Framed(string name, Transform parent, Sprite frame, Sprite back, Color backTint, float pad, Color? frameTint = null)
    {
        var rt = Node(name, parent);
        var bg = Img("SPR_Background", rt, back, backTint, true);
        bg.type = Image.Type.Sliced; bg.rectTransform.Stretch(-pad, -pad, -pad, -pad);
        var body = Node("Body", rt); body.Stretch();
        var fr = Img("SPR_Frame", rt, frame, frameTint ?? Color.white);
        fr.type = Image.Type.Sliced; fr.rectTransform.Stretch(-pad, -pad, -pad, -pad);
        return body;
    }

    // ---- Gravemarch identity -------------------------------------------------------------------------------
    // Signature pairing: indigo war-banner cloth with ember-gold metal; crimson is kept for action and danger.
    // Motif: the March Standard (crossed swords behind a crimson shield with a gold banner mark), and panels that
    // hang like cloth banners from a crimson rail instead of sitting in a box frame.
    static readonly Color Brass = new Color32(0xF4, 0xD0, 0x8C, 255);
    const string Indigo = "#1C1436";
    const string IndigoRow = "#120A0499";   // round 17d: oak rows (the name stays for old callers)

    /// The March Standard: Gravemarch's own crest, built from kit pieces.
    static RectTransform Crest(Transform parent, float size)
    {
        var rt = Node("Crest_MarchStandard", parent);
        rt.sizeDelta = new Vector2(size, size);
        Img("SPR_Swords", rt, DF("Greeble_Swords_Crossed_01"), Brass).rectTransform.Stretch(-size * 0.12f, -size * 0.12f, -size * 0.12f, -size * 0.12f);
        Img("SPR_Shield_Background", rt, MenSpr("Shield_01_Background"), Hex("#9A1622")).rectTransform.Stretch(size * 0.08f, size * 0.08f, size * 0.08f, size * 0.08f);
        Img("ICON_Banner", rt, Spr("ICON_DarkFantasy_Map_Flag_01_Clean"), GMUIStyle.Gold).rectTransform.Stretch(size * 0.32f, size * 0.3f, size * 0.32f, size * 0.3f);
        Img("SPR_Shield", rt, MenSpr("Shield_01"), Brass).rectTransform.Stretch(size * 0.08f, size * 0.08f, size * 0.08f, size * 0.08f);
        foreach (var g in rt.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        return rt;
    }

    /// A Gravemarch menu panel (round 17d, owner: every menu is dark oak, one family with the Paused menu and Build Sheet):
    /// the card cloth stack in the oak palette and a bronze frame with its drop shadow. Large panels get the star-cornered
    /// Frame_Box_Large_04, small ones the Frame_Box_Medium_02 plate. Returns the content rect.
    static RectTransform OakPanel(string name, Transform parent, bool large, bool crest = false)
    {
        var rt = Node(name, parent);
        ClothStack(rt, 20);
        if (large) FrameOn(rt, "Frame_Box_Large_04", 1.6f, new Vector4(75, 57, 75, 57), Bronze, out _);
        else FrameOn(rt, "Frame_Box_Medium_02", 1.04f, new Vector4(86, 49, 83, 48), Bronze, out _);
        if (crest) CrestRail(rt);
        var body = Node("Body", rt); body.Stretch();
        return body;
    }

    /// The crimson rail across a panel's top with the March Standard on it (owner, round 17d: back on the title, options
    /// and pause panels, as on the result screen). Crimson and metal as in round 16.
    static void CrestRail(RectTransform panel)
    {
        var rail = Node("Rail", panel);
        rail.anchorMin = new Vector2(0, 1); rail.anchorMax = new Vector2(1, 1); rail.pivot = new Vector2(0.5f, 0.5f);
        rail.sizeDelta = new Vector2(-20, 84); rail.anchoredPosition = new Vector2(0, 22);
        var rb = Img("SPR_Background", rail, MenSpr("Frame_Bar_Large_05_Background"), Hex("#8E1420")); rb.type = Image.Type.Sliced; rb.rectTransform.Stretch(0, -22, 0, -22);
        var rf = Img("SPR_Frame", rail, MenSpr("Frame_Bar_Large_05"), Brass); rf.type = Image.Type.Sliced; rf.rectTransform.Stretch(0, -22, 0, -22);
        Crest(panel, 250).At(0.5f, 1f, 0.5f, 0.5f, 0, 40, 250, 250);
    }

    /// Kept for the old callers: every banner panel is an oak panel now (the crimson rail and crest are gone with the purple).
    static RectTransform BannerPanel(string name, Transform parent, bool crest) { return OakPanel(name, parent, true, crest); }

    /// Banner cloth filling a rect (offsets as in Stretch). The kit has no painted textures, so the cloth is layered from
    /// its shapes: a torn-edged parchment plate, mottled glow patches, a faint sigil watermark, a crimson wash rising from
    /// the foot and a dark vignette. It never reaches past the frame around it.
    static void Cloth(RectTransform rt, float left, float bottom, float right, float top)
    {
        var clip = Node("Cloth", rt); clip.Stretch(left, bottom, right, top);
        clip.gameObject.AddComponent<RectMask2D>();
        var cloth = Img("SPR_Cloth", clip, MenSpr("Box_Large_Parchment_01"), Hex("#2E2070FF"), true);
        cloth.type = Image.Type.Sliced; cloth.rectTransform.Stretch(-40, -40, -40, -40);
        var patches = Img("SPR_Mottle", clip, Spr("SPR_FX_DarkFantasy_GlowPatches_01"), Hex("#7A5EE020")); patches.type = Image.Type.Simple;
        patches.rectTransform.Stretch(-60, -60, -60, -60);
        var patches2 = Img("SPR_Mottle_Dark", clip, Spr("SPR_FX_DarkFantasy_GlowPatches_01"), Hex("#08041C38")); patches2.type = Image.Type.Simple;
        patches2.rectTransform.Stretch(-200, -120, -200, -120); patches2.rectTransform.localScale = new Vector3(-1, -1, 1);
        var sigil = Img("SPR_Watermark", clip, MenSpr("Sigil_Ring_Large_04"), Hex("#C8B4FF16")); sigil.type = Image.Type.Simple; sigil.preserveAspect = true;
        sigil.rectTransform.Stretch(-80, -80, -80, -80);
        var wash = Img("SPR_Wash", clip, MenSpr("Gradient_Vertical_01"), Hex("#9A1C2A58"));
        wash.rectTransform.anchorMin = new Vector2(0, 0); wash.rectTransform.anchorMax = new Vector2(1, 0.45f); wash.rectTransform.offsetMin = wash.rectTransform.offsetMax = Vector2.zero;
        var sheen = Img("SPR_ClothSheen", clip, MenSpr("Gradient_Vertical_01"), Hex("#6A52D660"));
        sheen.rectTransform.Stretch(); sheen.rectTransform.localScale = new Vector3(1, -1, 1);
        var vig = Img("SPR_Vignette", clip, MenSpr("Menu_Gradient_Vignette_01"), Hex("#06031499")); vig.rectTransform.Stretch();
    }

    /// The oak texture on a plain plate (map plates and the like, round 17d): cloth grain, wear, a darker foot, a vignette,
    /// and bronze rules top and bottom.
    static void Texture(Image plate)
    {
        if (grainSpr == null) MakeCardTextures();
        var clip = Node("Texture", plate.transform); clip.Stretch(10, 10, 10, 10); clip.SetAsFirstSibling();
        clip.gameObject.AddComponent<RectMask2D>();
        var grain = Img("SPR_Grain", clip, grainSpr, Color.white); grain.type = Image.Type.Tiled; grain.pixelsPerUnitMultiplier = 0.5f;
        if (multiplyMat != null) grain.material = multiplyMat; else grain.enabled = false;
        grain.rectTransform.Stretch();
        var wear = Img("SPR_Wear", clip, wearSpr, Hex("#B8905A10")); wear.type = Image.Type.Simple; if (additive != null) wear.material = additive; wear.rectTransform.Stretch(-40, -40, -40, -40);
        var wash = Img("SPR_Wash", clip, MenSpr("Gradient_Vertical_01"), Hex("#0E0804A0"));
        wash.rectTransform.anchorMin = new Vector2(0, 0); wash.rectTransform.anchorMax = new Vector2(1, 0.5f); wash.rectTransform.offsetMin = wash.rectTransform.offsetMax = Vector2.zero;
        var vig = Img("SPR_Vignette", clip, MenSpr("Menu_Gradient_Vignette_01"), Hex("#0E0804C0")); vig.rectTransform.Stretch();
        var top = Rule(plate.transform, 100); top.anchorMin = new Vector2(0.04f, 1); top.anchorMax = new Vector2(0.96f, 1); top.sizeDelta = new Vector2(0, 6); top.anchoredPosition = new Vector2(0, -8); top.GetComponent<Image>().color = Bronze;
        var bot = Rule(plate.transform, 100); bot.anchorMin = new Vector2(0.04f, 0); bot.anchorMax = new Vector2(0.96f, 0); bot.sizeDelta = new Vector2(0, 6); bot.anchoredPosition = new Vector2(0, 8); bot.GetComponent<Image>().color = Bronze;
    }

    /// A small dark plate that fits exactly the rect it is given (the kit's parchment box, tinted).
    static Image PlateImg(string name, Transform parent, string hex)
    {
        var im = Img(name, parent, HudSpr("Box_Small_Parchment_01"), Hex(hex));
        im.type = Image.Type.Sliced;
        return im;
    }

    /// Menu text is never pure white: every white label becomes warm bone.
    static void BoneText(Transform root)
    {
        foreach (var tx in root.GetComponentsInChildren<TMP_Text>(true))
        {
            var c = tx.color;
            if (c.r > 0.93f && c.g > 0.93f && c.b > 0.93f) tx.color = new Color(Parch.r, Parch.g, Parch.b, c.a);
        }
    }

    static Material MakeMaterial(string file, TMP_FontAsset font, float outline, Color outlineColor, bool glow)
    {
        string path = "Assets/Gravemarch/UI/Art/" + file;
        System.IO.Directory.CreateDirectory("Assets/Gravemarch/UI/Art");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(font.material); AssetDatabase.CreateAsset(m, path); }
        m.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
        m.SetFloat(ShaderUtilities.ID_FaceDilate, 0.05f);
        m.EnableKeyword("OUTLINE_ON");
        m.SetFloat(ShaderUtilities.ID_OutlineWidth, outline); m.SetColor(ShaderUtilities.ID_OutlineColor, outlineColor);
        m.EnableKeyword("UNDERLAY_ON");
        m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0, 0, 0, 0.85f));
        m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.3f); m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
        m.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.2f); m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.35f);
        if (glow)
        {
            m.EnableKeyword("GLOW_ON");
            m.SetColor(ShaderUtilities.ID_GlowColor, new Color(1f, 0.86f, 0.5f, 0.55f));
            m.SetFloat(ShaderUtilities.ID_GlowOffset, -0.35f); m.SetFloat(ShaderUtilities.ID_GlowInner, 0.3f);
            m.SetFloat(ShaderUtilities.ID_GlowOuter, 0.05f); m.SetFloat(ShaderUtilities.ID_GlowPower, 0.7f);
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material NumberMaterial() { return MakeMaterial("GM_Number.mat", FLabel, 0.22f, new Color32(0x10, 0x08, 0x0C, 255), false); }

    public static readonly string[] LogoNames = { "A  aged gold", "B  ember", "C  bone and old gold" };

    /// The three title colour options (dark outline, inner glow, top-to-bottom gradient). Option 0 is the one in use.
    public static void LogoStyle(TextMeshProUGUI logo, int option)
    {
        logo.fontSharedMaterial = MakeMaterial("GM_Logo.mat", FDisplay, 0.16f, new Color32(0x1A, 0x0A, 0x06, 255), true);
        logo.color = Color.white;
        logo.enableVertexGradient = true;
        if (option == 1) logo.colorGradient = new VertexGradient(Hex("#FFD98A"), Hex("#FFD98A"), Hex("#D9481C"), Hex("#D9481C"));
        else if (option == 2) logo.colorGradient = new VertexGradient(Hex("#F8EED6"), Hex("#F8EED6"), Hex("#C9A056"), Hex("#C9A056"));
        else logo.colorGradient = new VertexGradient(Hex("#FFE9A8"), Hex("#FFE9A8"), Hex("#B5761C"), Hex("#B5761C"));
    }

    /// For the comparison shot: the three logo options stacked, each with its name.
    public static GameObject BuildLogoOptions(Transform parent)
    {
        LoadFonts();
        var rt = Layer("LogoOptions", parent);
        for (int i = 0; i < 3; i++)
        {
            var logo = Txt("Logo_" + i, rt, "Gravemarch", FDisplay, 400, Color.white);
            LogoStyle(logo, i);
            logo.rectTransform.At(0.5f, 1f, 0.5f, 0.5f, 250, -400 - i * 620, 2400, 480);
            var cap = Txt("Caption_" + i, rt, LogoNames[i], FLabel, 60, Parch, TextAlignmentOptions.Left);
            cap.rectTransform.At(0f, 1f, 0f, 0.5f, 160, -400 - i * 620, 1000, 80);
        }
        return rt.gameObject;
    }

    static RectTransform CrimsonPanel(string name, Transform parent, string tint = null) { return BannerPanel(name, parent, false); }
    static RectTransform SkullPanel(string name, Transform parent, string tint = null, bool skull = true) { return BannerPanel(name, parent, skull); }

    /// Gives every kit frame the Gravemarch metal (ember gold) and every neutral dark backing the Gravemarch cloth (indigo).
    /// Kit sprites keep their own bevels and shading; only the tint changes.
    static void Brand(Transform root)
    {
        // round 17d: the in-battle HUD keeps its indigo backs (approved); every menu gets the oak body colour
        var hud = new[] { root.Find("Battle"), root.Find("DamageNumbers"), root.Find("Banner") };
        var oak = Hex("#2A1A0C");
        foreach (var im in root.GetComponentsInChildren<Image>(true))
        {
            if (im.sprite == null || im.name == "SPR_FrameShadow") continue;
            bool inHud = false; foreach (var h in hud) if (h != null && im.transform.IsChildOf(h)) inHud = true;
            string n = im.sprite.name;
            var c = im.color;
            float max = Mathf.Max(c.r, c.g, c.b), min = Mathf.Min(c.r, c.g, c.b);
            bool neutral = max - min < 0.09f;
            bool back = n.Contains("Background") || n.Contains("Parchment") || n.EndsWith("Box_01");
            bool metal = !back && !n.Contains("Mask") && !n.Contains("Glass") && !n.Contains("Sheen") &&
                         (n.Contains("Frame_") || n.Contains("_Frame") || n.Contains("Bracket") || n.Contains("_Bar_0") || n.Contains("_Bar_1") || n.Contains("Notch") ||
                          n.Contains("Button_Arrow") || n.Contains("Button_Slider") || n.Contains("Button_Toggle") || n.Contains("Ring_Small"));
            if (metal && neutral && max > 0.3f) im.color = new Color(c.r * Brass.r, c.g * Brass.g, c.b * Brass.b, c.a);
            else if (back && neutral && max < 0.32f && c.a > 0.3f) { var ind = inHud ? Hex(Indigo) : oak; im.color = new Color(ind.r, ind.g, ind.b, c.a); }
        }
    }

    /// Loads one of our own world renders (docs/shots/world) as a sprite, importing a copy into UI/Art on first use.
    public static Sprite WorldPlate(string file)
    {
        string dst = "Assets/Gravemarch/UI/Art/" + file;
        if (!System.IO.File.Exists(dst))
        {
            System.IO.Directory.CreateDirectory("Assets/Gravemarch/UI/Art");
            string src = "docs/shots/world/" + file;
            if (!System.IO.File.Exists(src)) { Debug.LogError("[GMUI] world render missing: " + src); return null; }
            System.IO.File.Copy(src, dst);
            AssetDatabase.ImportAsset(dst);
        }
        var imp = AssetImporter.GetAtPath(dst) as TextureImporter;
        if (imp != null && (imp.textureType != TextureImporterType.Sprite || imp.mipmapEnabled))
        {
            imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single; imp.mipmapEnabled = false; imp.maxTextureSize = 2048;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(dst);
    }

    /// The coloured plates of a kit button, so a screen can restyle it in code (disabled, sombre).
    static Image[] ButtonPlates(Button b)
    {
        var list = new System.Collections.Generic.List<Image>();
        foreach (var im in b.GetComponentsInChildren<Image>(true)) if (im.name.StartsWith("SPR_Background")) list.Add(im);
        return list.ToArray();
    }

    static RectTransform Outer(RectTransform body) { return (RectTransform)body.parent; }

    /// A Synty menu button (prefab, with its hover / press animator). style 0 = crimson, 1 = dark steel, 2 = bright red call to action.
    static Button Btn(string name, Transform parent, string label, int style, float scale = 1.5f, float minLabel = 300f)
    {
        string p = style == 0 ? "Buttons/Button_DarkFantasyMenus_Basic_06" : style == 1 ? "Buttons/Button_DarkFantasyMenus_Basic_01" : "Buttons/Button_DarkFantasyMenus_Basic_07";
        var go = Men(p, parent); go.name = name;
        var lab = Find<TMP_Text>(go, "Label_Button");
        if (lab != null)
        {
            lab.text = label;
            var le = lab.GetComponent<LayoutElement>();
            if (le == null) le = lab.gameObject.AddComponent<LayoutElement>();
            le.minWidth = minLabel;
            lab.alignment = TextAlignmentOptions.Center;
            lab.font = FLabel; lab.fontSize = 42;
        }
        go.transform.localScale = Vector3.one * scale;
        return go.GetComponent<Button>();
    }

    static RectTransform Place(Component c, float ax, float ay, float x, float y)
    {
        var rt = (RectTransform)c.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        return rt;
    }

    /// A horizontal bar in Synty's Frame_Bar_18 with a coloured fill. Returns the fill image (Image.fillAmount).
    static Image Bar(string name, Transform parent, float w, float h, Color fill, out RectTransform rt)
    {
        rt = Node(name, parent);
        rt.sizeDelta = new Vector2(w, h);
        var bg = Img("SPR_Background", rt, DF("Frame_Bar_18_Background"), Hex("#020202E6")); bg.type = Image.Type.Sliced; bg.rectTransform.Stretch();
        var frameSprite = DF("Frame_Bar_18_Variant_01");
        // round 17: the fill is clipped to the frame's inner opening, so it never shows past the pointed ends
        var span = FillSpan(rt, frameSprite, Vector2.zero, Vector2.zero);
        var f = Img("SPR_Fill", span, HudSpr("Gradient_Vertical_Solid_01"), fill); f.rectTransform.Stretch();
        f.Filled(Image.FillMethod.Horizontal, 0, 0.6f);
        var fr = Img("SPR_Frame", rt, frameSprite, Hex("#B8B4B4")); fr.type = Image.Type.Sliced; fr.rectTransform.Stretch();
        return f;
    }

    /// The clipping for a bar's fill (round 17, owner note 4): a stencil Mask cut from the frame's inner opening
    /// (GMUIMasks), laid over exactly the rect the frame uses (offsetMin / offsetMax as the frame's Stretch), and inside it
    /// a "span" from the opening's left tip to its right tip, so fill 0..1 runs from tip to tip. Put the fill (and any
    /// track or segments) in the returned span, and draw the frame after it.
    static RectTransform FillSpan(RectTransform bar, Sprite frame, Vector2 offsetMin, Vector2 offsetMax)
    {
        var info = GMUIMasks.Inner(frame);
        var m = Img("Fill_Mask", bar, info.sprite, Color.white);
        m.type = Image.Type.Sliced;
        m.rectTransform.anchorMin = Vector2.zero; m.rectTransform.anchorMax = Vector2.one; m.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        m.rectTransform.offsetMin = offsetMin; m.rectTransform.offsetMax = offsetMax;
        var mask = m.gameObject.AddComponent<Mask>(); mask.showMaskGraphic = false;
        var span = Node("Fill_Span", m.rectTransform);
        span.Stretch(info.holeLeft, 0, info.holeRight, 0);
        return span;
    }

    /// A Domain shown as an octagonal Synty dial with the Domain's icon, and its rank on a crimson plate.
    static GMDomainRank RankBadge(Transform parent, Domain d, float size, bool withName, bool milestone = false)
    {
        var rt = Node("Rank_" + d, parent);
        rt.sizeDelta = new Vector2(size, size);
        var r = rt.gameObject.AddComponent<GMDomainRank>();
        r.domain = d;
        r.group = rt.gameObject.AddComponent<CanvasGroup>();
        var c = GMUIStyle.DomainColor(d);
        Img("SPR_Background", rt, DF("Ring_Small_12_Background"), new Color(c.r * 0.22f, c.g * 0.22f, c.b * 0.22f, 0.95f)).rectTransform.Stretch();
        r.icon = Img("ICON", rt, GMUIStyle.DomainIcon(d), c); r.icon.rectTransform.Stretch(size * 0.2f, size * 0.2f, size * 0.2f, size * 0.2f);
        Img("SPR_Frame", rt, DF("Ring_Small_12_Variant_01"), Hex("#C9C4C4")).rectTransform.Stretch(-size * 0.1f, 0, -size * 0.1f, 0);
        var plate = Img("Plate", rt, HudSpr("Box_Small_Parchment_01"), Hex("#BE3030F0")); plate.type = Image.Type.Sliced;
        plate.rectTransform.At(1f, 0f, 0.5f, 0.5f, -size * 0.08f, size * 0.1f, size * 0.46f, size * 0.46f);
        r.rankLabel = Txt("Label_Rank", plate.transform, "0", FLabel, size * 0.36f, Color.white); r.rankLabel.rectTransform.Stretch();
        if (withName)
        {
            r.nameLabel = Txt("Label_Name", rt, d.ToString(), FBody, size * 0.36f, c);
            r.nameLabel.rectTransform.At(0.5f, 0f, 0.5f, 1f, 0, -size * 0.12f, size * 2f, size * 0.42f);
        }
        if (milestone)
        {
            r.milestoneLabel = Txt("Label_Milestone", rt, "next at 3", FBody, size * 0.3f, Dim);
            r.milestoneLabel.rectTransform.At(0.5f, 0f, 0.5f, 1f, 0, -size * 0.52f, size * 2.2f, size * 0.36f);
        }
        return r;
    }

    static GMDomainRank[] RankRow(Transform parent, float size, float gap, bool withName, out RectTransform row, bool milestone = false)
    {
        row = Node("Domain_Ranks", parent);
        row.sizeDelta = new Vector2(6 * size + 5 * gap, size);
        var list = new GMDomainRank[6];
        for (int i = 0; i < 6; i++)
        {
            list[i] = RankBadge(row, (Domain)i, size, withName, milestone);
            list[i].RT().At(0f, 0.5f, 0f, 0.5f, i * (size + gap), 0, size, size);
        }
        return list;
    }

    /// A thin Synty divider (Section_Break_02: a steel line with a centre notch).
    static RectTransform Rule(Transform parent, float width)
    {
        var im = Img("SPR_Rule", parent, MenSpr("Line_Horizontal_01"), Hex("#C8B8A0C0"));
        im.rectTransform.sizeDelta = new Vector2(width, 8);
        return im.rectTransform;
    }

    static Image Veil(string name, Transform parent, Color c, bool raycast)
    {
        var im = Img(name, parent, null, c, raycast);
        im.rectTransform.Stretch();
        return im;
    }

    // ------------------------------------------------------------------ backdrop and dim

    static void BuildBackdrop(GMUIRoot root, Transform t)
    {
        var back = Layer("MenuBackdrop", t);
        root.menuBackdrop = back.gameObject;
        Veil("Base", back, Hex("#07050A"), true);
        // Title backdrop: World's clean Wight Gate render (gate and Wightlight at the right, open sky for the logo).
        var traw = Node("Plate_Title", back).gameObject.AddComponent<RawImage>();
        traw.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Gravemarch/World/Renders/title_backdrop.png");
        if (traw.texture == null) Debug.LogError("[GMUI] world title backdrop missing");
        traw.raycastTarget = false;
        traw.rectTransform.anchorMin = traw.rectTransform.anchorMax = traw.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        var tfit = traw.gameObject.AddComponent<AspectRatioFitter>(); tfit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; tfit.aspectRatio = 16f / 9f;
        root.titlePlate = traw.gameObject;
        root.heroPlate = Plate("Plate_Hero", back, WorldPlate("conquest_03_closeup_pale_keep.png"), Hex("#6E6A8C"));
        var vig = Img("SPR_Vignette", back, MenSpr("Background_Vignette_01"), Hex("#060414E0")); vig.rectTransform.Stretch();
    }

    static GameObject Plate(string name, Transform parent, Sprite sprite, Color tint)
    {
        var im = Img(name, parent, sprite, tint);
        im.type = Image.Type.Simple;
        im.rectTransform.anchorMin = im.rectTransform.anchorMax = im.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        var fit = im.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = im.sprite != null ? im.sprite.rect.width / im.sprite.rect.height : 2f;
        return im.gameObject;
    }

    static void BuildDim(GMUIRoot root, Transform t)
    {
        var dim = Layer("Dim", t);
        root.dim = dim.gameObject;
        Veil("Veil", dim, Hex("#070402EC"), true);   // round 17d: warm dark, not violet
        var vig = Img("SPR_Vignette", dim, MenSpr("Background_Vignette_01"), Hex("#1C1006C0")); vig.rectTransform.Stretch();
    }
}
#endif
