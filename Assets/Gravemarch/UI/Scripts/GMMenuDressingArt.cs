using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class GMMenuDressingArt : ScriptableObject
{
    internal enum Piece
    {
        Glow,
        Swords,
        ShieldFill,
        ShieldRim,
        Flag,
        SkullMark,
        TopLeft,
        TopRight,
        BottomLeft,
        BottomRight,
        Crown,
        Foot,
        Cap,
        Skulls,
        Skull,
        Rule,
        Pip,
        NewGame,
        Settings,
        Scroll,
        Quit,
        Resume,
        Back,
        Next,
        Hand,
        Lock,
        Attack,
        Refresh,
        Runes,
        Report,
        Skills,
        Stats,
        Domains,
        TopBracket,
        BottomBracket,
        LeftArrow,
        RightArrow,
        Gradient,
        Vignette,
        EdgeShade,
        Cloth,
        Frame,
        Banner,
        Helmet,
        Star,
        Trophy,
        Sigil,
        SoundOn,
        SoundOff,
        Fullscreen,
        Sync,
        Target,
        Time,
        Kills,
        Elite,
        DomainCloth,
        DomainChain,
        DomainRing,
        DomainRingBack,
        DomainSigilRing,
        DomainGem,
        DomainGlint,
        // UI redesign (2026-12-09): add the mockup art to the existing player art bake.
        ButtonFrame,
        ButtonBacking,
        ButtonEnter,
        ButtonGamepad,
        CardKindFrame,
        CardStatFrame,
        CardPlateBacking,
        CardRule,
        HeaderGradient,
        DetailFrame,
        PathFrame,
        PathCrest,
        WeaponSocketRing,
        WeaponSocketSigil,
        PouchTrayFrame,
        PouchRing,
        PouchPlateFrame,
        SectionCrest,
    }

    [SerializeField] Sprite[] sprites;
    [SerializeField] Shader shader;
    [SerializeField] Material menusAdditive, hudAdditive;
    [SerializeField] GameObject menuButton;
    [SerializeField] GameObject basicButton;
    [SerializeField] GameObject primaryButton;
    [SerializeField] GameObject slider;
    [SerializeField] GameObject toggleRow;
    [SerializeField] GameObject arrowLeft;
    [SerializeField] GameObject arrowRight;
    [SerializeField] GameObject questBanner;
    [SerializeField] GameObject locationBanner;
    [SerializeField] GameObject hudKey;
    [SerializeField] GameObject hudFlask;
    [SerializeField] GameObject bossBar;
    [SerializeField] GameObject tooltip;
    internal GameObject TooltipPrefab => tooltip;
    [SerializeField] Sprite titleLogo;   // 2026-12-05: the picture logo on the title screen (replaces the text wordmark)
    internal Sprite TitleLogo => titleLogo;
    [SerializeField] Material logoPreset;
    [SerializeField] Material displayPreset;
    [SerializeField] Material bodyPreset;
    [SerializeField] Material labelPreset;
    [SerializeField] Sprite slicedRim;
    [SerializeField] Sprite greaterRing;
    [SerializeField] Sprite grandRing;
    internal GameObject ButtonPrefab(bool menu, bool primary) => menu ? menuButton : primary ? primaryButton : basicButton;
    internal GameObject SliderPrefab => slider;
    internal GameObject ToggleRowPrefab => toggleRow;
    internal GameObject ArrowPrefab(bool next) => next ? arrowRight : arrowLeft;

    internal Material TextPreset(TMP_FontAsset font)
    {
        if (!font) return null;
        if (font.name.StartsWith("PirataOne", System.StringComparison.Ordinal)) return displayPreset;
        if (font.name.StartsWith("MarkaziText", System.StringComparison.Ordinal)) return bodyPreset;
        if (font.name.StartsWith("LTMuseum", System.StringComparison.Ordinal)) return labelPreset;
        return font.material;
    }

    public bool RestoreLegacyArt(Transform root)
    {
        bool changed = false;
        foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
        {
            var preset = label.fontSharedMaterial;
            if (!preset || (preset.name != "GM_Logo" && preset.name != "GM_Number")) continue;
            label.fontSharedMaterial = preset.name == "GM_Logo" ? logoPreset : TextPreset(label.font);
            changed = true;
        }
        foreach (var image in root.GetComponentsInChildren<Image>(true))
        {
            if (!image.sprite || image.sprite.name != "GM_PanelRim") continue;
            image.sprite = slicedRim;
            image.color = GMMenuStyle.WithAlpha(Color.white, image.color.a);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = Mathf.Max(5, image.pixelsPerUnitMultiplier);
            changed = true;
        }
        // UI redesign (2026-12-09): some authored controls still carry the old button sprite.
        // Apply the sprite swap at runtime through the existing root binding, without rewriting the prefab.
        if (Application.isPlaying)
        {
            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                if (!image.sprite) continue;
                var part = image.sprite.name switch
                {
                    "SPR_DarkFantasyMenus_Frame_Bar_Large_05" => Piece.ButtonFrame,
                    "SPR_DarkFantasyMenus_Frame_Bar_Large_05_Background" => Piece.ButtonBacking,
                    _ => (Piece?)null
                };
                if (part.HasValue && this[part.Value] && image.GetComponentInParent<Button>(true))
                    image.sprite = this[part.Value];
            }
        }
        return changed;
    }

    internal void RestoreBannerArt(Transform target, bool boss = false)
    {
        var prefab = boss ? bossBar : questBanner;
        if (!prefab || !target) return;
        foreach (var source in prefab.GetComponentsInChildren<Image>(true))
        {
            string path = source.name;
            for (var parent = source.transform.parent; parent && parent != prefab.transform; parent = parent.parent)
                path = parent.name + "/" + path;
            var image = target.Find(path)?.GetComponent<Image>();
            if (!image) continue;
            CopyStockImage(source, image);
            image.gameObject.SetActive(source.gameObject.activeSelf);
            if (boss) continue;
            if (source.name == "SPR_Background" && locationBanner)
            {
                foreach (var neutral in locationBanner.GetComponentsInChildren<Image>(true))
                    if (neutral.name == source.name)
                    {
                        CopyStockImage(neutral, image);
                        break;
                    }
            }
            // Both QuestCurrent versions have red glows. The stock location face has no glow.
            if (source.name == "SPR_Gradient") image.enabled = false;
        }
        if (boss)
        {
            var flames = target.Find("SliderBox/ParticleFX_Flame_Small");
            if (flames) flames.gameObject.SetActive(true);
            var stockSlider = target.Find("SliderBox/Slider_Horizontal")?.GetComponent<Slider>();
            if (stockSlider && target.Find("SliderBox/Boss_Fill"))
            {
                stockSlider.gameObject.SetActive(true);
                if (stockSlider.fillRect) stockSlider.fillRect.gameObject.SetActive(false);
            }
            if (stockSlider)
            {
                stockSlider.interactable = false;
                foreach (var graphic in stockSlider.GetComponentsInChildren<Graphic>(true))
                    graphic.raycastTarget = false;
            }
        }
    }

    internal void RestoreHudKey(Image target)
    {
        if (hudKey && target && hudKey.TryGetComponent<Image>(out var source))
            CopyStockImage(source, target);
    }

    /// Synty's red flask glass (HUD_DarkFantasy_Flask_01/02_Ortho, SPR_Flask_Glass colour).
    internal static readonly Color FlaskRed = new Color(0.5849056f, 0.00872973f, 0.0027589954f, 0.8f);
    /// The same red, lifted so the small charge pips read on the dark belt.
    internal static Color FlaskPipRed => GMUITheme.Current.FullGlass;

    internal void RestoreHudFlask(Image fill, Image[] pips)
    {
        if (!hudFlask || !fill) return;
        var root = fill.transform.parent;
        var body = root.Find("SPR_Flask_Body")?.GetComponent<Image>();
        var empty = root.Find("SPR_Flask_Empty")?.GetComponent<Image>();
        foreach (var source in hudFlask.GetComponentsInChildren<Image>(true))
        {
            if (source.name == "SPR_Flask_Body" && body) CopyStockImage(source, body);
            if (source.name != "SPR_Flask_Glass") continue;
            CopyStockImage(source, fill);
            fill.type = Image.Type.Filled;
            // review fixes (owner 2026-12-05): the flask is red. Flask_03's shape stays; its teal glass takes the red
            // that Synty's own Flask_01/02 glass uses (a tint of the same sprite, no new art).
            fill.color = FlaskRed;
            if (empty)
            {
                CopyStockImage(source, empty);
                empty.color = GMMenuStyle.WithAlpha(FlaskRed, FlaskRed.a * .25f);
            }
            foreach (var pip in pips)
                if (pip) pip.color = GMMenuStyle.WithAlpha(FlaskPipRed, pip.color.a);
        }
    }

    static void CopyStockImage(Image source, Image target)
    {
        target.sprite = source.sprite;
        target.material = source.material == source.defaultMaterial ? null : source.material;
        target.color = source.color;
        target.type = source.type;
        target.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
        target.preserveAspect = source.preserveAspect;
        target.fillCenter = source.fillCenter;
        target.enabled = source.enabled;
    }

    internal Material MenusAdditive => menusAdditive;
    internal Material HudAdditive => hudAdditive;
    internal Material EffectMaterial(Piece piece) =>
        piece is Piece.DomainSigilRing or Piece.WeaponSocketSigil ? hudAdditive : menusAdditive;
    [SerializeField] GameObject marchMist;
    internal GameObject MarchMist => marchMist;
    [System.Serializable]
    struct SwordMesh
    {
        public Mesh source, preview;
    }

    [SerializeField] SwordMesh[] swordMeshes = new SwordMesh[0];
    internal Mesh SwordPreview(Mesh source)
    {
        foreach (var mesh in swordMeshes)
            if (mesh.source == source) return mesh.preview;
        return null;
    }
    readonly Material[] materials = new Material[9];

    internal enum Finish { Neutral, Additive, Silhouette, Halo, Weapon, Portrait, Foil = 8 }

    internal Sprite this[Piece piece] =>
        sprites != null && (uint)piece < (uint)sprites.Length ? sprites[(int)piece] : null;

    internal Material MaterialFor(Finish finish)
    {
        int index = (int)finish;
        if (!materials[index])
        {
            var material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            material.SetFloat("_Finish", index);
            if (finish is Finish.Additive or Finish.Halo or Finish.Foil)
                material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            materials[index] = material;
        }
        return materials[index];
    }

    internal static GMMenuDressingArt Load()
    {
#if UNITY_EDITOR
        // Play mode and UI proofs use the same exact sources as the player build.
        if (!editorArt)
        {
            editorArt = CreateInstance<GMMenuDressingArt>();
            editorArt.hideFlags = HideFlags.HideAndDontSave;
            editorArt.Import();
            editorArt.BakeSwordPreviews(persist: false);
        }
        return editorArt;
#else
        return Resources.Load<GMMenuDressingArt>("GMMenuDressingArt");
#endif
    }

#if UNITY_EDITOR
    static GMMenuDressingArt editorArt;
    const string Hud = "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/";
    const string Menus = "Assets/Synty/InterfaceDarkFantasyMenus/Sprites/";
    static readonly string[] Paths =
    {
        Menus + "FX/SPR_DarkFantasyMenus_FX_Glow_01.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Greeble_Swords_Crossed_01.png",
        Menus + "DarkFantasyMenus/SPR_DarkFantasyMenus_Shield_01_Background.png",
        Menus + "DarkFantasyMenus/SPR_DarkFantasyMenus_Shield_01.png",
        Hud + "Icons_Map/ICON_DarkFantasy_Map_Flag_01_Clean.png",
        Menus + "Icons_DarkFantasyMenus_Flat/ICON_DarkFantasyMenus_Skull_02_Clean.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Greeble_Tracery_05_TopLeft.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Greeble_Tracery_05_TopRight.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Greeble_Tracery_05_BottomLeft.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Greeble_Tracery_05_BottomRight.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Greeble_Tracery_15.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Greeble_Tracery_04_Bottom.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Greeble_Spikes_07_Horizontal.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Greeble_Skull_Cluster_01.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Greeble_Skull_04.png",
        Menus + "General/SPR_DarkFantasyMenus_Line_Horizontal_01.png",
        Menus + "General/SPR_DarkFantasyMenus_Sigil_Diamond_Medium_01.png",
        Menus + "Icons_DarkFantasyMenus_Flat/ICON_DarkFantasyMenus_Sword_01_Clean.png",
        Menus + "Icons_Menu/ICON_DarkFantasyMenus_Menu_Settings_01_Clean.png",
        Hud + "Icons_Map/ICON_DarkFantasy_Map_Message_02_Clean.png",
        Menus + "Icons_Menu/ICON_DarkFantasyMenus_Menu_Quit_01_Clean.png",
        Menus + "Icons_DarkFantasyMenus_Flat/ICON_DarkFantasyMenus_Sword_03_Clean.png",
        Menus + "DarkFantasyMenus/SPR_DarkFantasyMenus_Button_Arrow_05_Left.png",
        Menus + "DarkFantasyMenus/SPR_DarkFantasyMenus_Button_Arrow_05_Right.png",
        Menus + "Icons_DarkFantasyMenus_Flat/ICON_DarkFantasyMenus_Hand_01_Clean.png",
        Hud + "Icons_Map/ICON_DarkFantasy_Map_Lock_01_Clean.png",
        Menus + "Icons_DarkFantasyMenus/SPR_DarkFantasyMenus_Icon_Swords_01.png",
        Menus + "Icons_Menu/ICON_DarkFantasyMenus_Menu_Refresh_01_Clean.png",
        Menus + "Icons_DarkFantasyMenus_Flat/ICON_DarkFantasyMenus_Sigil_04_Clean.png",
        Hud + "Icons_Map/ICON_DarkFantasy_Map_Message_01_Clean.png",
        Menus + "Icons_DarkFantasyMenus_Flat/ICON_DarkFantasyMenus_Spell_02_Clean.png",
        Menus + "Icons_Menu/ICON_DarkFantasyMenus_Menu_Settings_02_Clean.png",
        Menus + "Icons_DarkFantasyMenus_Flat/ICON_DarkFantasyMenus_Sigil_02_Clean.png",
        Menus + "DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Bracket_01_Top.png",
        Menus + "DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Bracket_01_Bottom.png",
        Menus + "DarkFantasyMenus/SPR_DarkFantasyMenus_Button_Arrow_11_Left.png",
        Menus + "DarkFantasyMenus/SPR_DarkFantasyMenus_Button_Arrow_11_Right.png",
        Menus + "General/SPR_DarkFantasyMenus_Gradient_Horizontal_01.png",
        Menus + "General/SPR_DarkFantasyMenus_Background_Vignette_01.png",
        Hud + "HUD/SPR_HUD_DarkFantasy_Vignette_Box_Large_01.png",
        Menus + "DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Box_Medium_02_Background.png",
        Menus + "DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Box_Medium_02.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Greeble_Banner_01.png",
        Menus + "Icons_DarkFantasyMenus/SPR_DarkFantasyMenus_Icon_Helmet_01.png",
        Hud + "Icons_Map/ICON_DarkFantasy_Map_Star_01_Clean.png",
        Menus + "Icons_Menu/ICON_DarkFantasyMenus_Menu_Trophy_01_Clean.png",
        Menus + "Icons_DarkFantasyMenus_Flat/ICON_DarkFantasyMenus_Sigil_01_Clean.png",
        Menus + "Icons_Menu/ICON_DarkFantasyMenus_Menu_Sound_On_01_Clean.png",
        Menus + "Icons_Menu/ICON_DarkFantasyMenus_Menu_Sound_Off_01_Clean.png",
        Menus + "Icons_Menu/ICON_DarkFantasyMenus_Menu_Display_01_Clean.png",
        Menus + "Icons_Menu/ICON_DarkFantasyMenus_Menu_Display_02_Clean.png",
        Hud + "Icons_Map/ICON_DarkFantasy_Map_Target_01_Clean.png",
        Hud + "Icons_Status/ICON_DarkFantasy_Status_Time_01_Clean.png",
        Hud + "Icons_Map/ICON_DarkFantasy_Map_Skull_01_Clean.png",
        Hud + "Icons_Map/ICON_DarkFantasy_Map_Monster_01_Clean.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Greeble_Banner_03.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Greeble_Chain_04.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Ring_Large_01.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Ring_Large_01_Background.png",
        Hud + "HUD/SPR_FX_DarkFantasy_Sigil_Ring_Large_05.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Greeble_Gem_01_Red.png",
        Menus + "FX/SPR_DarkFantasyMenus_FX_Glow_Dot_01.png",
        Menus + "DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Bar_Large_17.png",
        Menus + "DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Bar_Large_17_Background.png",
        "Assets/Synty/InterfaceCore/Sprites/Icons_Input/MouseKeyboard/ICON_Input_PC_Enter_Clean.png",
        "Assets/Synty/InterfaceCore/Sprites/Icons_Input/Xbox/ICON_Input_Xbox_Button_A_Clean.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Frame_Box_Medium_23_Variant_01.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Frame_Box_Medium_05_Variant_01.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Frame_Box_Medium_23_Background.png",
        Menus + "General/SPR_DarkFantasyMenus_Line_Horizontal_02.png",
        Menus + "General/SPR_DarkFantasyMenus_Gradient_Vertical_01.png",
        Menus + "General/SPR_DarkFantasyMenus_Frame_Box_Small_01.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Frame_Box_Medium_16.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Greeble_Tracery_09.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Ring_Medium_01.png",
        Hud + "HUD/SPR_FX_DarkFantasy_Sigil_Ring_Medium_04.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Frame_Hotbar_02.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Ring_Small_09.png",
        Menus + "DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Bar_Medium_06.png",
        Hud + "DarkFantasy/SPR_DarkFantasy_Greeble_Tracery_13.png",
    };

    void Import()
    {
        if (Paths.Length != System.Enum.GetValues(typeof(Piece)).Length)
            throw new System.InvalidOperationException("Menu sprite manifest does not match the dressing pieces.");
        sprites = new Sprite[Paths.Length];
        for (int i = 0; i < Paths.Length; i++)
        {
            sprites[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(Paths[i]);
            if (!sprites[i]) throw new System.InvalidOperationException("Missing menu sprite: " + Paths[i]);
        }
        menusAdditive = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Synty/InterfaceDarkFantasyMenus/Materials/MAT_DarkFantasyMenus_General_01_Additive.mat");
        hudAdditive = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Synty/InterfaceDarkFantasyHUD/Materials/MAT_DarkFantasy_HUD_Additive.mat");
        menuButton = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Synty/InterfaceDarkFantasyMenus/Prefabs/Buttons/Button_DarkFantasyMenus_Menu_Item_04.prefab");
        basicButton = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Synty/InterfaceDarkFantasyMenus/Prefabs/Buttons/Button_DarkFantasyMenus_Basic_01.prefab");
        primaryButton = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Synty/InterfaceDarkFantasyMenus/Prefabs/Buttons/Button_DarkFantasyMenus_Basic_07.prefab");
        slider = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Synty/InterfaceDarkFantasyMenus/Prefabs/_CommonComponents/Slider_DarkFantasyMenus_Horizontal_01.prefab");
        toggleRow = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Synty/InterfaceDarkFantasyMenus/Prefabs/Settings/Settings_DarkFantasyMenus_Item_Toggle_01.prefab");
        arrowLeft = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Synty/InterfaceDarkFantasyMenus/Prefabs/Buttons/Button_DarkFantasyMenus_Arrow_Horizontal_02_Left.prefab");
        arrowRight = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Synty/InterfaceDarkFantasyMenus/Prefabs/Buttons/Button_DarkFantasyMenus_Arrow_Horizontal_02_Right.prefab");
        questBanner = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Synty/InterfaceDarkFantasyHUD/Prefabs/Events/HUD_DarkFantasy_Event_QuestCurrent_01.prefab");
        locationBanner = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Synty/InterfaceDarkFantasyHUD/Prefabs/Events/HUD_DarkFantasy_Event_NewLocation_01.prefab");
        hudKey = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Synty/InterfaceDarkFantasyHUD/Prefabs/Input_Interactions/_Parts/Input_DarkFantasy_Key_01.prefab");
        hudFlask = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Synty/InterfaceDarkFantasyHUD/Prefabs/Flasks/HUD_DarkFantasy_Flask_03_Ortho.prefab");
        bossBar = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Synty/InterfaceDarkFantasyHUD/Prefabs/Events/HUD_DarkFantasy_Event_BossBar_02.prefab");
        tooltip = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Synty/InterfaceDarkFantasyHUD/Prefabs/Events/HUD_DarkFantasy_Event_Tooltip_01.prefab");
        logoPreset = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Synty/InterfaceDarkFantasyHUD/Fonts/Pirata One/PirataOne-Regular-Gradient.mat");
        displayPreset = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Synty/InterfaceDarkFantasyHUD/Fonts/Pirata One/PirataOne-Regular-Dark.mat");
        bodyPreset = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Synty/InterfaceDarkFantasyHUD/Fonts/Markazi/MarkaziText-SemiBold-Underlay.mat");
        labelPreset = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Synty/InterfaceDarkFantasyMenus/Fonts/LT Museum/LTMuseum-Bold-Shadow-Soft.mat");
        slicedRim = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/Synty/InterfaceDarkFantasyMenus/Sprites/DarkFantasyMenus/SPR_DarkFantasyMenus_Frame_Box_Medium_02.png");
        greaterRing = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Ring_Small_12_Variant_02.png");
        grandRing = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/DarkFantasy/SPR_DarkFantasy_Ring_Small_12_Variant_03.png");
        titleLogo = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Gravemarch/UI/Art/Logo/GM_Logo_Gravemarch.png");
        if (!titleLogo) throw new System.InvalidOperationException("Missing title logo sprite.");
        shader = UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>("Assets/Gravemarch/UI/Art/GMMenuDressing.shader");
        if (!shader) throw new System.InvalidOperationException("Missing menu dressing shader.");
        marchMist = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Synty/PolygonParticleFX/Prefabs/FX_Fog_Small_01.prefab");
    }

    // The four Knight look meshes are imported read-only. Bake copies for the rune bay.
    void BakeSwordPreviews(bool persist)
    {
        var owned = new[]
        {
            "PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Large_03.prefab",
            "PolygonDungeonRealms/Prefabs/Weapons/SM_Wep_Sword_Large_02.prefab",
            "PolygonDarkFortress/Prefabs/Weapons/SM_Wep_Sword_03.prefab",
            "PolygonDarkFantasy/Prefabs/Weapons/SM_Wep_Sword_01.prefab"
        };
        var meshes = new System.Collections.Generic.List<SwordMesh>();
        var seen = new System.Collections.Generic.HashSet<Mesh>();
        foreach (var path in owned)
        {
            var sword = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Synty/" + path);
            if (!sword) throw new System.InvalidOperationException("Missing sword preview source: " + path);
            foreach (var part in sword.GetComponentsInChildren<MeshFilter>(true))
            {
                var source = part.sharedMesh;
                if (!source || !seen.Add(source)) continue;
                var copy = CopySword(source);
                var previous = persist ? SwordPreview(source) : null;
                if (previous)
                {
                    UnityEditor.EditorUtility.CopySerialized(copy, previous);
                    DestroyImmediate(copy);
                    copy = previous;
                }
                else if (persist) UnityEditor.AssetDatabase.AddObjectToAsset(copy, this);
                else copy.hideFlags = HideFlags.HideAndDontSave;
                meshes.Add(new SwordMesh { source = source, preview = copy });
            }
        }
        swordMeshes = meshes.ToArray();
    }

    static Mesh CopySword(Mesh source)
    {
        using var snapshot = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(source);
        var read = snapshot[0];
        var output = Mesh.AllocateWritableMeshData(1);
        var write = output[0];
        var preserveBounds = UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds;
        write.SetVertexBufferParams(read.vertexCount, source.GetVertexAttributes());
        for (int stream = 0; stream < read.vertexBufferCount; stream++)
            read.GetVertexData<byte>(stream).CopyTo(write.GetVertexData<byte>(stream));
        if (read.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16)
        {
            var indices = read.GetIndexData<ushort>();
            write.SetIndexBufferParams(indices.Length, read.indexFormat);
            indices.CopyTo(write.GetIndexData<ushort>());
        }
        else
        {
            var indices = read.GetIndexData<uint>();
            write.SetIndexBufferParams(indices.Length, read.indexFormat);
            indices.CopyTo(write.GetIndexData<uint>());
        }
        write.subMeshCount = read.subMeshCount;
        for (int i = 0; i < read.subMeshCount; i++) write.SetSubMesh(i, read.GetSubMesh(i), preserveBounds);
        var copy = new Mesh { name = source.name + " (Runes preview)" };
        Mesh.ApplyAndDisposeWritableMeshData(output, copy, preserveBounds);
        copy.bounds = source.bounds;
        GMRunesScreen.SmoothSwordNormals(copy);
        return copy;
    }

    public static void BuildPlayerArt()
    {
        const string path = "Assets/Gravemarch/UI/Resources/GMMenuDressingArt.asset";
        var art = UnityEditor.AssetDatabase.LoadAssetAtPath<GMMenuDressingArt>(path);
        if (!art)
        {
            art = CreateInstance<GMMenuDressingArt>();
            art.Import();
            UnityEditor.AssetDatabase.CreateAsset(art, path);
        }
        else art.Import();
        art.BakeSwordPreviews(persist: true);
        UnityEditor.EditorUtility.SetDirty(art);
        UnityEditor.AssetDatabase.SaveAssetIfDirty(art);
    }
#endif
}
