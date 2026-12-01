using UnityEngine;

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
    }

    [SerializeField] Sprite[] sprites;
    [SerializeField] Shader shader;
    readonly Material[] materials = new Material[8];

    internal enum Finish { Neutral, Additive, Silhouette, Halo, Steel, Portrait, ShadeGradient, EmberWash }

    internal Sprite this[Piece piece] =>
        sprites != null && (uint)piece < (uint)sprites.Length ? sprites[(int)piece] : null;

    internal Material MaterialFor(Finish finish)
    {
        int index = (int)finish;
        if (!materials[index])
        {
            var material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            material.SetFloat("_Finish", index);
            if (finish is Finish.Additive or Finish.Halo)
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
        shader = UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>("Assets/Gravemarch/UI/Art/GMMenuDressing.shader");
        if (!shader) throw new System.InvalidOperationException("Missing menu dressing shader.");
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
        UnityEditor.EditorUtility.SetDirty(art);
        UnityEditor.AssetDatabase.SaveAssetIfDirty(art);
    }
#endif
}
