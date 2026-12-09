#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static GMUIKit;

/// Gravemarch UI builder: the level-up card, cards v2 (docs/briefs/r17_cards_v2.md, on the owner's pick "option 1"),
/// and the card textures generated here (grain, wear, a sliced glow, an edge burn, the stat panel rim).
public static partial class GMUIBuilder
{
    const string CardArt = "Assets/Gravemarch/UI/Art/Cards/";
    static Sprite grainSpr, wearSpr, glowSpr, burnSpr, rimSpr;
    static Material multiplyMat;

    internal const string CardLeatherPath = CardArt + "GM_CardLeather.png";
    internal const string CardLeatherFallbackPath = CardArt + "GM_CardLeatherFallback.png";

    // Both the editor preview and player resolve the owner-supplied PNG by this path.
    public static void BuildReviewCardArt()
    {
        var art = AssetDatabase.LoadAssetAtPath<GMPickCardArt>("Assets/Gravemarch/UI/Resources/GMPickCardArt.asset");
        if (!art) throw new System.InvalidOperationException("GMPickCardArt is required for the card builder.");
        if (!File.Exists(CardLeatherPath) && !File.Exists(CardLeatherFallbackPath))
        {
            var texture = GMPickCardArt.CreateLeatherFallback();
            File.WriteAllBytes(CardLeatherFallbackPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(CardLeatherFallbackPath, ImportAssetOptions.ForceSynchronousImport);
        }
        art.grain = AssetDatabase.LoadAssetAtPath<Sprite>(File.Exists(CardLeatherPath) ? CardLeatherPath : CardLeatherFallbackPath);
        art.edgeLight = AssetDatabase.LoadAssetAtPath<Sprite>(CardArt + "GM_CardGlow.png");
        SetForkChains(art);
        EditorUtility.SetDirty(art);
        AssetDatabase.SaveAssetIfDirty(art);
    }

    [MenuItem("Gravemarch/UI/Bind Fork Chain Sprites")]
    public static void BindForkChainSprites()
    {
        var art = AssetDatabase.LoadAssetAtPath<GMPickCardArt>("Assets/Gravemarch/UI/Resources/GMPickCardArt.asset");
        if (!art) throw new System.InvalidOperationException("GMPickCardArt is required for the fork chain bindings.");
        SetForkChains(art);
        EditorUtility.SetDirty(art);
        AssetDatabase.SaveAssetIfDirty(art);
    }

    static void SetForkChains(GMPickCardArt art)
    {
        var paths = new[] { GMPickCardArt.ForkChainOne, GMPickCardArt.ForkChainTwo, GMPickCardArt.ForkChainThree };
        var chains = new Sprite[paths.Length];
        for (int i = 0; i < paths.Length; i++)
            chains[i] = AssetDatabase.LoadAssetAtPath<Sprite>(paths[i]) ??
                throw new System.InvalidOperationException("Missing fork chain sprite " + paths[i]);
        art.forkChains = chains;
    }

    // ------------------------------------------------------------------ generated textures

    /// Writes the card textures (no outside assets), all from fixed seeds so every build is the same.
    public static void MakeCardTextures()
    {
        Directory.CreateDirectory(CardArt);
        grainSpr = Save("GM_CardGrain", Grain(512), Vector4.zero, true);
        wearSpr = Save("GM_CardWear", Wear(512), Vector4.zero, false);
        glowSpr = Save("GM_CardGlow", SoftBox(256, 100, false), new Vector4(100, 100, 100, 100), false);
        burnSpr = Save("GM_CardEdgeBurn", SoftBox(256, 96, true), new Vector4(96, 96, 96, 96), false);
        rimSpr = MenSpr("Frame_Box_Medium_02");
        // Synty's UI Multiply shader samples its own "_Sprite" texture, not the Image's sprite, so the grain needs its own material
        string matPath = CardArt + "GM_CardGrain_Multiply.mat";
        multiplyMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        var sh = Shader.Find("SyntyStudios/UI/Multiply");
        if (multiplyMat == null && sh != null) { multiplyMat = new Material(sh); AssetDatabase.CreateAsset(multiplyMat, matPath); }
        if (multiplyMat != null) { multiplyMat.SetTexture("_Sprite", grainSpr.texture); EditorUtility.SetDirty(multiplyMat); }
        else Debug.LogWarning("[GMUI] SyntyStudios/UI/Multiply not found: the card grain is drawn as a normal layer");
    }

    static Sprite Save(string name, Texture2D tex, Vector4 border, bool repeat)
    {
        string path = CardArt + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return Import(path, border, repeat);
    }

    static Sprite Import(string path, Vector4 border, bool repeat)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
        imp.mipmapEnabled = false; imp.alphaIsTransparency = true; imp.spritePixelsPerUnit = 100;
        imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        var st = new TextureImporterSettings(); imp.ReadTextureSettings(st); st.spriteMeshType = SpriteMeshType.FullRect; imp.SetTextureSettings(st);
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.spriteBorder = border;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 2147483647);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF;
        }
    }

    /// Tileable value noise: lattice of 'cell' px, wrapped at the texture size.
    static float Value(int x, int y, int cell, int size, int seed)
    {
        int n = size / cell;
        float fx = x / (float)cell, fy = y / (float)cell;
        int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
        float tx = fx - x0, ty = fy - y0;
        tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
        int xa = ((x0 % n) + n) % n, xb = (xa + 1) % n, ya = ((y0 % n) + n) % n, yb = (ya + 1) % n;
        float a = Mathf.Lerp(Hash(xa, ya, seed), Hash(xb, ya, seed), tx);
        float b = Mathf.Lerp(Hash(xa, yb, seed), Hash(xb, yb, seed), tx);
        return Mathf.Lerp(a, b, ty);
    }

    /// Worn dyed cloth: 4 octaves of value noise (finest cell 8 px), a woven pattern every 4 px (the brief's 3 px does
    /// not tile in 512), and soft dark blotches (cell 128 px). Greyscale 0.5 to 1.0 (brief 0.62: too faint in the render), mean about 0.85.
    static Texture2D Grain(int size)
    {
        var px = new Color32[size * size];
        var raw = new float[size * size];
        float min = 9, max = -9;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float v = 0.4f * Value(x, y, 8, size, 11) + 0.3f * Value(x, y, 16, size, 12) + 0.2f * Value(x, y, 32, size, 13) + 0.1f * Value(x, y, 64, size, 14);
                float weave = (x % 4 == 0 ? -0.06f : 0f) + (y % 4 == 0 ? -0.06f : 0f) + ((x + y) % 8 < 4 ? 0.02f : -0.02f);
                float blot = Value(x, y, 128, size, 15);
                blot = Mathf.Clamp01((blot - 0.55f) * 2.2f);
                float g = v * (1f + weave) - 0.35f * blot;
                raw[y * size + x] = g; min = Mathf.Min(min, g); max = Mathf.Max(max, g);
            }
        double sum = 0;
        for (int i = 0; i < raw.Length; i++)
        {
            float k = (raw[i] - min) / (max - min);
            float g = Mathf.Lerp(0.5f, 1f, Mathf.Pow(k, 0.55f));   // brief: 0.62; deepened after the first render, where the grain barely read at 1080p
            raw[i] = g; sum += g;
        }
        Debug.Log("[GMUI] card grain mean " + (sum / raw.Length).ToString("0.000"));
        for (int i = 0; i < raw.Length; i++) { byte b = (byte)Mathf.RoundToInt(raw[i] * 255f); px[i] = new Color32(b, b, b, 255); }
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false); t.SetPixels32(px); t.Apply();
        return t;
    }

    /// Scratches and speckle: white on clear (it is drawn additive, so clear adds nothing).
    static Texture2D Wear(int size)
    {
        var a = new float[size * size];
        var rnd = new System.Random(17);
        for (int s = 0; s < 72; s++)
        {
            float x = (float)rnd.NextDouble() * size, y = (float)rnd.NextDouble() * size;
            float ang = (rnd.NextDouble() < 0.5 ? 40f : 130f) + (float)(rnd.NextDouble() - 0.5) * 30f;
            float len = 14f + (float)rnd.NextDouble() * 46f, peak = 0.5f + (float)rnd.NextDouble() * 0.5f;
            float dx = Mathf.Cos(ang * Mathf.Deg2Rad), dy = Mathf.Sin(ang * Mathf.Deg2Rad);
            for (float u = 0; u < len; u += 0.5f)
            {
                int ix = Mathf.RoundToInt(x + dx * u), iy = Mathf.RoundToInt(y + dy * u);
                if (ix < 0 || iy < 0 || ix >= size || iy >= size) continue;
                float taper = Mathf.Sin(u / len * Mathf.PI);
                int i = iy * size + ix; a[i] = Mathf.Max(a[i], peak * taper);
            }
        }
        for (int s = 0; s < 420; s++)
        {
            int ix = rnd.Next(size), iy = rnd.Next(size);
            a[iy * size + ix] = Mathf.Max(a[iy * size + ix], 0.25f + (float)rnd.NextDouble() * 0.5f);
        }
        var px = new Color32[size * size];
        for (int i = 0; i < a.Length; i++) px[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a[i]) * 255f));
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false); t.SetPixels32(px); t.Apply();
        return t;
    }

    /// A box with soft edges, for slicing. Glow: solid inside, fading to clear over 'edge' px outward.
    /// Burn (inverted): clear inside, dark towards the edge.
    static Texture2D SoftBox(int size, int edge, bool burn)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));   // px from the outer edge
                float k = Mathf.Clamp01(d / edge);                                                  // 0 at the edge, 1 inside
                // glow: a long soft tail (no flat band); burn: dark only right at the edge
                float alpha = burn ? (1f - k) * (1f - k) : Mathf.Pow(k, 2.6f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false); t.SetPixels32(px); t.Apply();
        return t;
    }

    // ------------------------------------------------------------------ the card

    static Image Sliced(string name, Transform parent, Sprite s, Color c, float mult)
    {
        var im = Img(name, parent, s, c);
        im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = mult;
        return im;
    }

    static GMCard MakeCard(Transform parent, int index)
    {
        if (grainSpr == null) MakeCardTextures();
        var rt = Node("Card_" + index, parent);
        var card = rt.gameObject.AddComponent<GMCard>();
        card.group = rt.gameObject.AddComponent<CanvasGroup>();
        // its own canvas: the glow, sheen and embers change every frame, and only this card's mesh is rebuilt for it
        rt.gameObject.AddComponent<Canvas>();
        rt.gameObject.AddComponent<GraphicRaycaster>();
        var hit = rt.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
        const float iconY = -285f;
        var addMat = additive;

        // ---- behind the card: glows (sliced soft box, so they hug the frame) and embers
        var back = Node("FX_Back", rt); back.Stretch();
        card.glowRare = Sliced("FX_GlowRare", back, glowSpr, new Color(1, 1, 1, 0.3f), 100f / 40f); card.glowRare.rectTransform.Stretch(-40, -40, -40, -40);
        card.glowOuter = Sliced("FX_GlowOuter", back, glowSpr, Hex("#FF9A2E"), 100f / 120f); card.glowOuter.rectTransform.Stretch(-120, -120, -120, -120);
        card.glowInner = Sliced("FX_GlowInner", back, glowSpr, Hex("#FFF1D0"), 100f / 30f); card.glowInner.rectTransform.Stretch(-30, -30, -30, -30);
        if (addMat != null) { card.glowRare.material = addMat; card.glowOuter.material = addMat; card.glowInner.material = addMat; }
        var em = Node("Embers", back); em.Stretch();
        card.embers = new Image[12];
        for (int i = 0; i < 12; i++)
        {
            var e = Img("Ember_" + i, em, MenSpr("FX_Glow_Dot_01"), Hex("#FFC060"));
            if (addMat != null) e.material = addMat;
            e.rectTransform.At(0.5f, 0.5f, 0.5f, 0.5f, 0, 0, 10, 10);
            card.embers[i] = e;
        }

        // ---- the frame's own background as a drop shadow (sprite and size follow the frame in GMCard.Tier)
        card.frameShadow = Sliced("SPR_FrameShadow", rt, null, Hex("#05030AD9"), 1f);
        card.frameShadow.rectTransform.Stretch();

        // ---- the cloth, clipped just under the frame's bars
        var clip = Node("Background", rt); clip.Stretch(20, 20, 20, 20); clip.gameObject.AddComponent<RectMask2D>();
        card.body = Sliced("SPR_Body", clip, MenSpr("Box_01"), Hex("#173A7A"), 1f); card.body.rectTransform.Stretch(-60, -60, -60, -60);
        card.litPool = Img("SPR_LitPool", clip, MenSpr("FX_Glow_01"), Hex("#2E62B8D9")); card.litPool.type = Image.Type.Simple;
        card.litPool.rectTransform.At(0.5f, 1f, 0.5f, 0.5f, 0, iconY + 20, 1300, 1300);
        card.lowerFall = Img("SPR_LowerFall", clip, MenSpr("Gradient_Vertical_01"), Hex("#081430B3")); card.lowerFall.rectTransform.Stretch();
        card.fireLight = Img("SPR_FireLight", clip, MenSpr("FX_Glow_01"), Hex("#FF9A2E29")); card.fireLight.type = Image.Type.Simple;
        card.fireLight.rectTransform.At(0.5f, 0f, 0.5f, 0.5f, 0, 0, 1300, 760);
        var grain = Img("SPR_Grain", clip, grainSpr, Color.white); grain.type = Image.Type.Tiled; grain.pixelsPerUnitMultiplier = 0.5f;
        if (multiplyMat != null) grain.material = multiplyMat; else grain.enabled = false;
        grain.rectTransform.Stretch();
        card.wear = Img("SPR_Wear", clip, wearSpr, Hex("#6FA8E812")); card.wear.type = Image.Type.Simple; if (addMat != null) card.wear.material = addMat;
        card.wear.rectTransform.Stretch(-40, -40, -40, -40);
        card.emblem = Img("SPR_Emblem", clip, null, new Color(1, 1, 1, 0.18f)); card.emblem.type = Image.Type.Simple; card.emblem.preserveAspect = true;
        card.emblem.rectTransform.At(0.5f, 1f, 0.5f, 0.5f, 0, iconY, 760, 760);
        card.watermark = Img("SPR_Watermark", clip, null, new Color(1, 1, 1, 0.09f)); card.watermark.type = Image.Type.Simple; card.watermark.preserveAspect = true;
        card.watermark.rectTransform.At(0.5f, 1f, 0.5f, 0.5f, 0, -620 - 300 + 20, 900, 900);
        card.vignette = Img("SPR_Vignette", clip, MenSpr("Menu_Gradient_Vignette_01"), Hex("#081430D9")); card.vignette.rectTransform.Stretch();
        var burn = Sliced("SPR_EdgeBurn", clip, burnSpr, Hex("#05030A73"), 96f / 70f); burn.rectTransform.Stretch(-20, -20, -20, -20);
        card.emblems = new[] { MenSpr("Greeble_Sword_01"), MenSpr("Icon_Arrow_01"), MenSpr("Sigil_Ring_Large_05"), MenSpr("Sigil_Ring_Large_04"), MenSpr("Shield_03_Background"), MenSpr("Greeble_Curlicue_05") };
        // Domain order: Bone, Frost, Hex, Ash, Blood, Iron, then no Domain
        card.sigils = new[] { MenSpr("Sigil_Triangle_Medium_01"), MenSpr("Sigil_Diamond_Medium_02"), MenSpr("Sigil_Box_Medium_01"), MenSpr("Sigil_Diamond_Medium_01"), MenSpr("Sigil_Box_Medium_02"), MenSpr("Sigil_Diamond_Medium_03"), MenSpr("Sigil_Ring_Large_08") };
        card.neutralIcon = Spr("ICON_DarkFantasy_Stat_Strength_01_Stroke");
        card.iconBlood = Spr("ICON_DarkFantasy_Status_Bleeding_01_Clean"); card.iconDue = Spr("ICON_DarkFantasy_Inventory_Currency_01_Clean");
        card.iconWalk = Spr("ICON_DarkFantasy_Stat_Speed_01_Clean"); card.iconGuard = Spr("ICON_DarkFantasy_Map_Monster_01_Clean"); card.iconSleep = Spr("ICON_DarkFantasy_Status_Time_01_Clean");

        // corner brackets, 34 inside the frame's inner edge (46 + 34 from the card edge)
        card.brackets = Sliced("SPR_Brackets", rt, MenSpr("Frame_Brackets_02"), Hex("#8FA6C88C"), 2.2f); card.brackets.rectTransform.Stretch(80, 80, 80, 80);

        // ---- icon, name, sentence
        var glow = Img("FX_Glow", rt, MenSpr("FX_Glow_01"), new Color(1f, 0.2f, 0.2f, 0.5f));
        if (addMat != null) glow.material = addMat;
        glow.rectTransform.At(0.5f, 1f, 0.5f, 0.5f, 0, iconY, 560, 560);
        card.iconGlow = glow;
        var dia = Node("Icon_Frame", rt); dia.At(0.5f, 1f, 0.5f, 0.5f, 0, iconY, 280, 280);
        card.plateBack = Img("SPR_Background", dia, DF("Frame_Diamond_01_Background"), Hex("#120A0EF5")); card.plateBack.rectTransform.Stretch();
        card.plateFrame = Img("SPR_Frame", dia, DF("Frame_Diamond_04"), Hex("#E2DCDC")); card.plateFrame.rectTransform.Stretch();
        card.icon = Img("ICON", dia, null, Color.white); card.icon.rectTransform.Stretch(78, 78, 78, 78);
        card.plateFrames = new[] { DF("Frame_Diamond_04"), MenSpr("Frame_Triangle_02"), MenSpr("Frame_Ring_03"), DF("Frame_Diamond_04"), MenSpr("Shield_02"), MenSpr("Frame_Pentagon_01") };
        card.plateBacks = new[] { DF("Frame_Diamond_01_Background"), MenSpr("Frame_Triangle_02_Background"), MenSpr("Frame_Ring_03_Background"), DF("Frame_Diamond_01_Background"), MenSpr("Shield_02_Background"), MenSpr("Frame_Pentagon_01_Background") };
        card.plateTurns = new[] { 0f, 180f, 0f, 0f, 0f, 0f };

        var title = Txt("Label_Title", rt, "Title", FLabel, 82, Hex("#FFF6E4"));
        title.Fit(54); title.rectTransform.At(0.5f, 1f, 0, -445, 860, 100);
        card.titleLabel = title;
        card.subtitleLabel = Txt("Label_Subtitle", rt, "Subtitle", FBody, 50, Hex("#E6D6B8"));
        card.subtitleLabel.rectTransform.At(0.5f, 1f, 0, -545, 820, 62);
        card.divider = Sliced("SPR_Divider", rt, MenSpr("Line_Horizontal_02"), Hex("#6FA8E8BF"), 2f);
        card.divider.rectTransform.At(0.5f, 1f, 0.5f, 0.5f, 0, -618, 640, 28);
        var effect = Txt("Label_Effect", rt, "Effect", FBody, 54, Hex("#FFF6E4"));
        effect.Wrap(); effect.Fit(40); effect.lineSpacing = -8;
        effect.rectTransform.At(0.5f, 1f, 0, -632, 820, 130);
        card.effectLabel = effect;

        // ---- the stat panel: always drawn, from under the sentence (or divider) to just above the Domain foot
        var sp = Node("StatPanel", rt); sp.At(0.5f, 1f, 0.5f, 1f, 0, card.panelTopWithSentence, 904, 274);
        card.statPanel = sp;
        card.statFill = Sliced("SPR_Fill", sp, MenSpr("Box_01"), Hex("#081430C7"), 2f); card.statFill.rectTransform.Stretch();
        card.statRim = Sliced("SPR_Rim", sp, rimSpr, new Color(1, 1, 1, .6f), 5f); card.statRim.rectTransform.Stretch(-6, -6, -6, -6);
        card.statRules = new Image[2];
        for (int k = 0; k < 2; k++) { var r = Img("Rule_" + k, sp, null, Hex("#6FA8E81F")); r.rectTransform.At(0.5f, 0.5f, 0.5f, 0.5f, 0, 0, 824, 2); card.statRules[k] = r; }
        card.statLabels = new TMP_Text[3]; card.statValues = new TMP_Text[3];
        for (int k = 0; k < 3; k++)
        {
            card.statLabels[k] = Txt("Label_Stat_" + k, sp, "Damage", FBody, 44, Parch, TextAlignmentOptions.Left);
            var v = Txt("Value_Stat_" + k, sp, "52", FLabel, 52, Hex("#FFF6E4"), TextAlignmentOptions.Right);
            v.fontSharedMaterial = NumberMaterial();
            card.statValues[k] = v;
        }

        // ---- the Domain foot, joined to the panel
        var row = Node("Row_Domain", rt); row.At(0.5f, 0f, 0.5f, 0f, 0, 40, 904, 120);
        card.domainRowPlate = Img("SPR_Background", row, MenSpr("Box_01"), Hex("#081430E6")); card.domainRowPlate.type = Image.Type.Sliced; card.domainRowPlate.pixelsPerUnitMultiplier = 2f;
        card.domainRowPlate.rectTransform.Stretch(); card.domainRowPlate.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        card.domainRowRule = Img("SPR_Rule", row, null, Hex("#6FA8E866")); card.domainRowRule.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        card.domainRowRule.rectTransform.anchorMin = new Vector2(0, 1); card.domainRowRule.rectTransform.anchorMax = Vector2.one; card.domainRowRule.rectTransform.pivot = new Vector2(0.5f, 1f);
        card.domainRowRule.rectTransform.sizeDelta = new Vector2(0, 4); card.domainRowRule.rectTransform.anchoredPosition = Vector2.zero;
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleCenter; h.spacing = 18; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
        h.padding = new RectOffset(24, 24, 0, 0);
        card.domainIcon = Img("ICON_Domain", row, null, Color.white);
        var dile = card.domainIcon.gameObject.AddComponent<LayoutElement>(); dile.preferredWidth = dile.minWidth = 60; dile.preferredHeight = dile.minHeight = 60;
        var foot = Txt("Label_Footer", row, "Domain", FLabel, 46, Gold, TextAlignmentOptions.Left);
        foot.enableAutoSizing = true; foot.fontSizeMax = 46; foot.fontSizeMin = 34;
        var fle = foot.gameObject.AddComponent<LayoutElement>(); fle.preferredHeight = fle.minHeight = 110; fle.preferredWidth = 650; fle.minWidth = 100;
        card.footerLabel = foot;

        // ---- the frame (sprite per rarity in variant A), its inner rule, the Legendary crown and foot piece
        card.frame = Sliced("SPR_Frame", rt, MenSpr("Frame_Box_Medium_02"), Color.white, 1.04f); card.frame.rectTransform.Stretch();
        card.frames = new[] { MenSpr("Frame_Box_Medium_02"), MenSpr("Frame_Box_Large_04"), MenSpr("Frame_Box_Large_06") };
        card.frameShadows = new[] { MenSpr("Frame_Box_Medium_02_Background"), MenSpr("Frame_Box_Large_04_Background"), MenSpr("Frame_Box_Large_06_Background") };
        // multiplier so each frame's bar draws about 46 units wide; offsets put the bar's outer edge on the card's edge
        // (bars measured on the sprites: Medium_02 48 px, Large_04 74 px, Large_06 53 px)
        card.frameMult = new[] { 1.04f, 1.6f, 1.15f };
        card.frameOffsets = new[] { new Vector4(86, 49, 83, 48), new Vector4(75, 57, 75, 57), new Vector4(94, 89, 96, 90) };
        var ir = Node("InnerRule", rt); ir.Stretch(50, 50, 50, 50);
        card.innerRule = new Image[4];
        for (int k = 0; k < 4; k++)
        {
            var r = Img("Rule_" + k, ir, null, Color.white).rectTransform;
            bool horiz = k < 2;
            r.anchorMin = horiz ? new Vector2(0, k == 0 ? 1 : 0) : new Vector2(k == 2 ? 0 : 1, 0);
            r.anchorMax = horiz ? new Vector2(1, k == 0 ? 1 : 0) : new Vector2(k == 2 ? 0 : 1, 1);
            r.pivot = new Vector2(0.5f, 0.5f); r.sizeDelta = horiz ? new Vector2(0, 2) : new Vector2(2, 0); r.anchoredPosition = Vector2.zero;
            card.innerRule[k] = r.GetComponent<Image>();
        }
        // the crown rises at most 70 above the card, so it clears the level diamond above the middle card
        card.crown = Img("SPR_Crown", rt, MenSpr("Greeble_Curlicue_10"), GMUIStyle.EmberGold); card.crown.preserveAspect = true;
        card.crown.rectTransform.At(0.5f, 1f, 0.5f, 0.5f, 0, -53, 360, 360);
        card.footPiece = Img("SPR_FootPiece", rt, MenSpr("Greeble_Curlicue_09"), GMUIStyle.EmberGold); card.footPiece.preserveAspect = true;
        card.footPiece.rectTransform.At(0.5f, 0f, 0.5f, 0.5f, 0, 0, 360, 90);

        // ---- the kind tag
        card.kindRibbon = PlateImg("Tag_Kind", rt, "#58E0A0");
        card.kindRibbon.rectTransform.At(0.5f, 1f, 0, -78, 560, 92);
        card.ribbonGradient = Img("SPR_Gradient", card.kindRibbon.transform, MenSpr("Gradient_Vertical_01"), Hex("#FFD98A"));
        card.ribbonGradient.rectTransform.Stretch(6, 6, 6, 6); card.ribbonGradient.rectTransform.localScale = new Vector3(1, -1, 1);
        card.ribbonRule = Img("SPR_Rule", card.kindRibbon.transform, null, Hex("#58E0A0"));
        card.ribbonRule.rectTransform.anchorMin = new Vector2(0.08f, 0); card.ribbonRule.rectTransform.anchorMax = new Vector2(0.92f, 0);
        card.ribbonRule.rectTransform.pivot = new Vector2(0.5f, 0f); card.ribbonRule.rectTransform.sizeDelta = new Vector2(0, 4); card.ribbonRule.rectTransform.anchoredPosition = new Vector2(0, 6);
        card.kindLabel = Txt("Label_Kind", card.kindRibbon.transform, "NEW SKILL", FLabel, 52, Hex("#160A10")).Spaced(10);
        card.kindLabel.fontSharedMaterial = FLabel.material;
        card.kindLabel.rectTransform.Stretch();
        card.flankLeft = Img("SPR_FlankLeft", rt, MenSpr("Greeble_Curlicue_21"), GMUIStyle.EmberGold); card.flankLeft.preserveAspect = true;
        card.flankLeft.rectTransform.At(0.5f, 1f, 0.5f, 0.5f, -336 - 70, -78, 180, 90);
        card.flankRight = Img("SPR_FlankRight", rt, MenSpr("Greeble_Curlicue_22"), GMUIStyle.EmberGold); card.flankRight.preserveAspect = true;
        card.flankRight.rectTransform.At(0.5f, 1f, 0.5f, 0.5f, 336 + 70, -78, 180, 90);

        // ---- the landing glint, the Legendary sheen and the reveal flash
        var gclip = Node("Glint", rt); gclip.Stretch(-30, -40, -30, -40); gclip.gameObject.AddComponent<RectMask2D>();
        var sheen = Img("FX_Sheen", gclip, MenSpr("FX_Glow_01"), new Color(1f, 0.93f, 0.75f, 0.42f));
        if (addMat != null) sheen.material = addMat;
        sheen.rectTransform.At(0.5f, 0.5f, 0, 0, 200, 2200); sheen.rectTransform.localRotation = Quaternion.Euler(0, 0, -20f);
        card.glint = sheen.rectTransform;
        card.glintGroup = sheen.gameObject.AddComponent<CanvasGroup>(); card.glintGroup.alpha = 0f;
        // the Legendary sheen runs over the frame's metal only: a stencil mask made of the frame sprite itself
        card.sheenMask = Sliced("FrameSheen_Mask", rt, MenSpr("Frame_Box_Medium_02"), Color.white, 1.04f); card.sheenMask.rectTransform.Stretch();
        card.sheenMask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        card.sheen = Img("FX_GemSheen", card.sheenMask.transform, MenSpr("FX_Gem_Sheen_01"), Hex("#FFE9B859")); card.sheen.type = Image.Type.Simple;
        if (addMat != null) card.sheen.material = addMat;
        card.sheen.rectTransform.At(0.5f, 0.5f, 0.5f, 0.5f, 0, 0, 1700, 300); card.sheen.rectTransform.localRotation = Quaternion.Euler(0, 0, 41f);
        card.flash = Img("FX_Flash", rt, glowSpr, Hex("#FFF1D000")); card.flash.type = Image.Type.Sliced; card.flash.pixelsPerUnitMultiplier = 100f / 60f;
        if (addMat != null) card.flash.material = addMat;
        card.flash.rectTransform.Stretch(-20, -20, -20, -20);

        var key = PlateImg("Key_Plate", rt, "#BE3030");
        key.rectTransform.At(0.5f, 0f, 0.5f, 0.5f, 0, -34, 110, 100);
        card.keyLabel = Txt("Label_Key", key.transform, "1", FLabel, 64, Parch); card.keyLabel.rectTransform.Stretch();

        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = card.frame;
        // hover and press tint the frame over its rarity metal (the Legendary glow is never used for selection)
        var cb = btn.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1f, 0.88f, 0.6f, 1f); cb.pressedColor = new Color(0.75f, 0.6f, 0.35f, 1f); cb.selectedColor = cb.highlightedColor; cb.fadeDuration = 0.08f;
        btn.colors = cb;
        card.button = btn;
        foreach (var g in rt.GetComponentsInChildren<Graphic>(true)) if (g != hit) g.raycastTarget = false;
        return card;
    }
}

internal sealed class GMCardLeatherImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (assetPath != GMUIBuilder.CardLeatherPath && assetPath != GMUIBuilder.CardLeatherFallbackPath) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 2;
        importer.sRGBTexture = true;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.filterMode = FilterMode.Trilinear;
        importer.mipmapEnabled = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 1024;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
    }
}
#endif
