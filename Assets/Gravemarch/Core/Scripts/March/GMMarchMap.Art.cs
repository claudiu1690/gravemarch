using System;
using TMPro;
using UnityEngine;

// UI redesign (2026-12-09): bind the exact owned mockup art through the editor and serialize it into the player scene.
internal sealed partial class GMMarchMap
{
    enum RouteArt
    {
        Plate, PlateBack, Button, ButtonBack, TagFrame, TagBack, Diamond, DiamondBack, ThreatDiamond,
        Ring, RingBack, Attack, Dead, Keep, Frost, Hex, Blood, Bone, Rule, HorizontalTick, VerticalTick,
        Key, LeftKey, RightKey, EnterKey, MouseKey,
    }

    [SerializeField] Sprite[] routeSprites;
    [SerializeField] TMP_FontAsset routeBody;
    Sprite slicedKey, slicedPlateBack;

    Sprite SpriteFor(RouteArt piece)
    {
        int index = (int)piece;
        var source = routeSprites != null && index < routeSprites.Length ? routeSprites[index] : null;
        if (!source || source.border != Vector4.zero) return source;
        // The source textures have no imported border. Match the mockup's cut lines without editing the asset pack.
        if (piece == RouteArt.Key)
        {
            if (!slicedKey) slicedKey = WithBorder(source, 100);
            return slicedKey;
        }
        if (piece == RouteArt.PlateBack)
        {
            if (!slicedPlateBack) slicedPlateBack = WithBorder(source, 120);
            return slicedPlateBack;
        }
        return source;
    }

    static Sprite WithBorder(Sprite source, float border)
    {
        var sprite = Sprite.Create(source.texture, source.rect, Vector2.one * .5f, source.pixelsPerUnit,
            0, SpriteMeshType.FullRect, Vector4.one * border);
        sprite.name = source.name;
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    void OnDestroy()
    {
        if (slicedKey) Destroy(slicedKey);
        if (slicedPlateBack) Destroy(slicedPlateBack);
    }

#if UNITY_EDITOR
    const string HudRoot = "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/";
    const string MenuRoot = "Assets/Synty/InterfaceDarkFantasyMenus/Sprites/";
    const string KeyRoot = "Assets/Synty/InterfaceCore/Sprites/Icons_Input/MouseKeyboard/ICON_Input_PC_";
    const string HudPlate = HudRoot + "DarkFantasy/SPR_DarkFantasy_";
    const string MenuPlateRoot = MenuRoot + "DarkFantasyMenus/SPR_DarkFantasyMenus_";
    const string General = MenuRoot + "General/SPR_DarkFantasyMenus_";
    const string Status = HudRoot + "Icons_Status/ICON_DarkFantasy_Status_";

    static readonly string[] RouteArtPaths =
    {
        HudPlate + "Frame_Box_Medium_05_Variant_01.png",
        HudPlate + "Frame_Box_Medium_23_Background.png",
        MenuPlateRoot + "Frame_Bar_Large_17.png",
        MenuPlateRoot + "Frame_Bar_Large_17_Background.png",
        MenuPlateRoot + "Frame_Bar_Small_01.png",
        MenuPlateRoot + "Frame_Bar_Small_01_Background.png",
        HudPlate + "Frame_Diamond_04.png",
        HudPlate + "Frame_Diamond_01_Background.png",
        HudPlate + "Frame_Diamond_Small_01.png",
        HudPlate + "Ring_Small_12_Variant_01.png",
        HudPlate + "Ring_Small_12_Background.png",
        Status + "Attack_02_Clean.png",
        Status + "Dead_01_Clean.png",
        HudRoot + "Icons_Map/ICON_DarkFantasy_Map_Home_01_Clean.png",
        Status + "Cold_01_Clean.png",
        Status + "Cursed_01_Clean.png",
        Status + "Bleeding_01_Clean.png",
        Status + "BrokenBones_01_Clean.png",
        General + "Line_Horizontal_02.png",
        General + "Indicator_Line_Horizontal_01.png",
        General + "Indicator_Line_Vertical_01.png",
        KeyRoot + "Button_Clean.png",
        KeyRoot + "Arrow_Left_Clean.png",
        KeyRoot + "Arrow_Right_Clean.png",
        KeyRoot + "Enter_Clean.png",
        KeyRoot + "Mouse_Left_Clean.png",
    };

    internal void LoadRouteArt()
    {
        if (RouteArtPaths.Length != Enum.GetValues(typeof(RouteArt)).Length)
            throw new InvalidOperationException("March map sprite manifest does not match the route art.");
        routeSprites = Array.ConvertAll(RouteArtPaths, Load<Sprite>);
        routeBody = Load<TMP_FontAsset>("Assets/Synty/InterfaceDarkFantasyMenus/Fonts/LT Museum/LTMuseum-Bold SDF.asset");

        static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("Missing march map art: " + path);
            return asset;
        }
    }
#endif
}

#if UNITY_EDITOR
// UI redesign (2026-12-09): follow the project's per-scene build binding without modifying the source scene or prefab.
public sealed class GMMarchMapBuildArt : UnityEditor.Build.IProcessSceneWithReport
{
    public int callbackOrder => 0;

    public void OnProcessScene(UnityEngine.SceneManagement.Scene scene, UnityEditor.Build.Reporting.BuildReport report)
    {
        if (report == null || scene.path != "Assets/Gravemarch/Core/Scenes/Boot.unity") return;
        foreach (var sceneRoot in scene.GetRootGameObjects())
        {
            var ui = sceneRoot.GetComponentInChildren<GMUIRoot>(true);
            if (!ui) continue;
            var map = ui.GetComponent<GMMarchMap>() ?? ui.gameObject.AddComponent<GMMarchMap>();
            map.LoadRouteArt();
        }
    }
}
#endif
