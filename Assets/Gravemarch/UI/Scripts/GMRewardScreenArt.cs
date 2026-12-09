using System;
using UnityEngine;

internal sealed class GMRewardScreenArt : ScriptableObject
{
    public Sprite closedLock;

    // UI redesign (2026-12-09): bind the exact owned sprites in the editor and through Resources in players.
    internal enum Art
    {
        SocketTile, Socket, SocketBack, Vignette, Keycap, Enter, Left, Right, Tick, Rule, Pip,
        Defense, Potions, Unlock, Notification, RuneTitle, Refresh, Frost, Hex, Blood, Bone,
        Attack
    }

    const string ResourceName = "GMRewardRedesignArt";
    [SerializeField] Sprite[] sprites;
    static Sprite[] loaded;
    static readonly System.Collections.Generic.Dictionary<Art, Sprite> slices = new();

    internal static Sprite Get(Art art)
    {
        int index = (int)art;
#if UNITY_EDITOR
        loaded ??= new Sprite[Paths.Length];
        if (!loaded[index]) loaded[index] = LoadSprite(Paths[index]);
#else
        loaded ??= Resources.Load<GMRewardScreenArt>(ResourceName).sprites;
#endif
        var source = loaded[index];
        // UI fix 1 (2026-12-09): preserve the socket rim's corners when stretching the pack's unsliced sprite.
        float border = art switch
        {
            Art.SocketTile => 248,
            Art.Keycap => 100,
            _ => 0
        };
        if (border == 0) return source;
        if (slices.TryGetValue(art, out var sliced) && sliced) return sliced;
        var rect = source.rect;
        float x = Mathf.Min(border, rect.width / 2 - 1), y = Mathf.Min(border, rect.height / 2 - 1);
        sliced = Sprite.Create(source.texture, rect, Vector2.one * .5f, source.pixelsPerUnit, 0,
            SpriteMeshType.FullRect, new Vector4(x, y, x, y), false);
        sliced.name = source.name;
        return slices[art] = sliced;
    }

#if UNITY_EDITOR
    const string Hud = "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/";
    const string Menus = "Assets/Synty/InterfaceDarkFantasyMenus/Sprites/";
    const string Keys = "Assets/Synty/InterfaceCore/Sprites/Icons_Input/MouseKeyboard/ICON_Input_PC_";
    const string Dark = Hud + "DarkFantasy/SPR_DarkFantasy_";
    const string General = Menus + "General/SPR_DarkFantasyMenus_";
    const string Status = Hud + "Icons_Status/ICON_DarkFantasy_Status_";
    const string MenuIcon = Menus + "Icons_Menu/ICON_DarkFantasyMenus_Menu_";

    static readonly string[] Paths =
    {
        Dark + "Frame_Box_Medium_05_Variant_02.png",
        Dark + "Ring_Small_12_Variant_01.png",
        Dark + "Ring_Small_12_Background.png",
        General + "Background_Vignette_01.png",
        Keys + "Button_Clean.png",
        Keys + "Enter_Clean.png",
        Keys + "Arrow_Left_Clean.png",
        Keys + "Arrow_Right_Clean.png",
        General + "Indicator_Line_Vertical_01.png",
        General + "Line_Horizontal_02.png",
        General + "Sigil_Diamond_Medium_01.png",
        Status + "Defense_01_Clean.png",
        Hud + "Icons_Map/ICON_DarkFantasy_Map_Potions_01_Clean.png",
        MenuIcon + "Lock_Open_01_Clean.png",
        MenuIcon + "Notification_01_Clean.png",
        Menus + "Icons_DarkFantasyMenus_Flat/ICON_DarkFantasyMenus_Sigil_02_Clean.png",
        MenuIcon + "Refresh_01_Clean.png",
        Status + "Cold_01_Clean.png",
        Status + "Cursed_01_Clean.png",
        Status + "Bleeding_01_Clean.png",
        Status + "BrokenBones_01_Clean.png",
        Status + "Attack_02_Clean.png",
    };

    static Sprite LoadSprite(string path)
    {
        var sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (!sprite) throw new InvalidOperationException("Missing reward screen sprite: " + path);
        return sprite;
    }

    // As with GMMenuStyle's extra icons, bind player assets for the build without editing the shared art catalogue.
    public sealed class BuildRewardSprites : UnityEditor.Build.IPreprocessBuildWithReport, UnityEditor.Build.IPostprocessBuildWithReport
    {
        const string AssetPath = "Assets/Gravemarch/UI/Resources/" + ResourceName + ".asset";
        public int callbackOrder => 10;

        public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report)
        {
            var references = Array.ConvertAll(Paths, LoadSprite);
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<GMRewardScreenArt>(AssetPath);
            bool exists = asset;
            if (!exists) asset = CreateInstance<GMRewardScreenArt>();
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
