using System;
using System.Collections.Generic;
using UnityEngine;

/// Deeds + Setups A5 (18 Dec): the owned Synty sprites of the DEEDS page, style B "The Standards"
/// (docs/briefs/deeds_visuals/design.md section 5, deeds_b.html). The same sprites the approved mock was drawn with.
/// Editor: loaded by path. Players: a Resources asset baked before each build and removed after it (the pattern of
/// GMRewardScreenArt), so the shared art catalogue is not touched.
internal sealed class GMDeedsArt : ScriptableObject
{
    internal enum Art
    {
        WindowFrame, WindowBack, DetailFrame, PlateBack, CardFrame, Banner, Rail, RingFrame, RingBack, RingFx, Block,
        Emblem, IconNone, IconFrost, IconHex, IconBlood, IconBone, FocusBar, FocusBarBack, Segment, SegmentBack, Tab,
        TabBack, CountBar, CountBarBack, Seal, SealBack, Sheen, Glow, GlowDot, Vignette, Line, Pip, Mark, Lock, Trophy,
        Leather,
        // A6 (18 Dec): the setup picker (setup_b.png, docs/briefs/deeds_visuals/_build/setup.py).
        Flag, FlagTorn, ChainLeft, ChainRight, Beams, LockOpen, Rod, IconPotion, IconHand,
        // A7 (18 Dec): the battle plate's torn pennant and the result block's setup pennants (pieces_b.png, pieces.py banner5).
        Pennant
    }

    const string ResourceName = "GMDeedsPageArt";
    [SerializeField] Sprite[] sprites;
    static Sprite[] loaded;
    static readonly Dictionary<(Art, int), Sprite> slicedCopies = new();

    internal static Sprite Get(Art art)
    {
        int index = (int)art;
#if UNITY_EDITOR
        loaded ??= new Sprite[Paths.Length];
        if (!loaded[index]) loaded[index] = LoadSprite(Paths[index]);
#else
        if (loaded == null)
        {
            var asset = Resources.Load<GMDeedsArt>(ResourceName);
            loaded = asset ? asset.sprites : new Sprite[0];
        }
        if (index >= loaded.Length) return null;
#endif
        return loaded[index];
    }

    /// A copy of an unsliced pack sprite with its corners kept (border in sprite pixels on every side), so it can be
    /// 9-sliced like the mock's nine() helper. Sprites with their own border in the .meta are returned as they are.
    internal static Sprite Sliced(Art art, float border)
    {
        var source = Get(art);
        if (!source || source.border != Vector4.zero) return source;
        int key = Mathf.RoundToInt(border);
        if (slicedCopies.TryGetValue((art, key), out var copy) && copy) return copy;
        var rect = source.packed && source.packingMode == SpritePackingMode.Rectangle ? source.textureRect : source.rect;
        float x = Mathf.Min(border, rect.width / 2 - 1), y = Mathf.Min(border, rect.height / 2 - 1);
        copy = Sprite.Create(source.texture, rect, Vector2.one * .5f, source.pixelsPerUnit, 0, SpriteMeshType.FullRect,
            new Vector4(x, y, x, y), false);
        copy.name = source.name;
        return slicedCopies[(art, key)] = copy;
    }

#if UNITY_EDITOR
    const string Hud = "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/";
    const string Menus = "Assets/Synty/InterfaceDarkFantasyMenus/Sprites/";
    const string Dark = Hud + "DarkFantasy/SPR_DarkFantasy_";
    const string MenuFrames = Menus + "DarkFantasyMenus/SPR_DarkFantasyMenus_";
    const string Status = Hud + "Icons_Status/ICON_DarkFantasy_Status_";

    // Order matches Art.
    static readonly string[] Paths =
    {
        MenuFrames + "Frame_Box_Large_04.png",
        MenuFrames + "Frame_Box_Large_04_Background.png",
        Dark + "Frame_Box_Medium_05_Variant_02.png",
        Dark + "Frame_Box_Medium_23_Background.png",
        Dark + "Frame_Box_Medium_23_Variant_01.png",
        Dark + "Greeble_Banner_02.png",
        Dark + "Greeble_Stonework_01.png",
        Dark + "Ring_Small_12_Variant_01.png",
        Dark + "Ring_Small_12_Background.png",
        Hud + "HUD/SPR_FX_DarkFantasy_Sigil_Ring_Large_02.png",
        Hud + "HUD/SPR_HUD_DarkFantasy_Box_Medium_Parchment_01.png",
        Hud + "Icons_Resources/ICON_SM_Prop_Scroll_01_DarkFantasy.png",
        Status + "Attack_02_Clean.png",
        Status + "Cold_01_Clean.png",
        Status + "Cursed_01_Clean.png",
        Status + "Bleeding_01_Clean.png",
        Status + "BrokenBones_01_Clean.png",
        MenuFrames + "Frame_Bar_Large_17.png",
        MenuFrames + "Frame_Bar_Large_17_Background.png",
        MenuFrames + "Frame_Bar_Medium_07.png",
        MenuFrames + "Frame_Bar_Medium_07_Background.png",
        MenuFrames + "Frame_Bar_Medium_11.png",
        MenuFrames + "Frame_Bar_Medium_11_Background.png",
        MenuFrames + "Frame_Bar_Small_01.png",
        MenuFrames + "Frame_Bar_Small_01_Background.png",
        MenuFrames + "Frame_Diamond_04.png",
        MenuFrames + "Frame_Diamond_04_Background.png",
        Menus + "FX/SPR_DarkFantasyMenus_FX_Gem_Sheen_01.png",
        Menus + "FX/SPR_DarkFantasyMenus_FX_Glow_01.png",
        Menus + "FX/SPR_DarkFantasyMenus_FX_Glow_Dot_01.png",
        Menus + "General/SPR_DarkFantasyMenus_Background_Vignette_01.png",
        Menus + "General/SPR_DarkFantasyMenus_Line_Horizontal_02.png",
        Menus + "General/SPR_DarkFantasyMenus_Sigil_Diamond_Medium_01.png",
        Menus + "Icons_DarkFantasyMenus_Flat/ICON_DarkFantasyMenus_Sigil_06_Clean.png",
        Menus + "Icons_Menu/ICON_DarkFantasyMenus_Menu_Lock_Closed_01_Clean.png",
        Menus + "Icons_Menu/ICON_DarkFantasyMenus_Menu_Trophy_01_Clean.png",
        "Assets/Gravemarch/UI/Art/Cards/GM_CardLeather.png",
        MenuFrames + "Flag_01.png",
        MenuFrames + "Flag_05.png",
        MenuFrames + "Greeble_Chain_01_Left.png",
        MenuFrames + "Greeble_Chain_01_Right.png",
        Hud + "FX/SPR_FX_DarkFantasy_Beams_01.png",
        Menus + "Icons_Menu/ICON_DarkFantasyMenus_Menu_Lock_Open_01_Clean.png",
        MenuFrames + "Bar_Vertical_01.png",
        Hud + "Icons_Inventory/ICON_DarkFantasy_Inventory_Potions_01_Clean.png",
        Menus + "Icons_DarkFantasyMenus_Flat/ICON_DarkFantasyMenus_Hand_01_Clean.png",
        Dark + "Greeble_Banner_05.png",
    };

    static Sprite LoadSprite(string path)
    {
        var sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!sprite) throw new InvalidOperationException("Missing DEEDS page sprite: " + path);
        return sprite;
    }

    /// Editor checks (GMDeedsAudit): every path loads and the list matches the Art enum.
    internal static int PathCount => Paths.Length;
    internal static string PathOf(Art art) => Paths[(int)art];

    public sealed class BuildDeedsSprites : UnityEditor.Build.IPreprocessBuildWithReport, UnityEditor.Build.IPostprocessBuildWithReport
    {
        const string AssetPath = "Assets/Gravemarch/UI/Resources/" + ResourceName + ".asset";
        public int callbackOrder => 11;

        public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report)
        {
            if (Paths.Length != Enum.GetValues(typeof(Art)).Length)
                throw new InvalidOperationException("GMDeedsArt: the sprite list does not match the Art enum.");
            var references = Array.ConvertAll(Paths, LoadSprite);
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<GMDeedsArt>(AssetPath);
            bool exists = asset;
            if (!exists) asset = CreateInstance<GMDeedsArt>();
            asset.sprites = references;
            if (!exists) UnityEditor.AssetDatabase.CreateAsset(asset, AssetPath);
            UnityEditor.EditorUtility.SetDirty(asset);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(asset);
        }

        public void OnPostprocessBuild(UnityEditor.Build.Reporting.BuildReport report) =>
            UnityEditor.AssetDatabase.DeleteAsset(AssetPath);
    }
#endif
}
