using System;
using System.Collections.Generic;
using UnityEngine;

public enum MapUiOption { A, B, C }

public static class GMMapUi
{
    public static MapUiOption Option { get; } = ReadOption();
    static MapUiOption ReadOption() => Enum.TryParse(Argument("-mapui"), true, out MapUiOption value) &&
        Enum.IsDefined(typeof(MapUiOption), value) ? value : MapUiOption.B;
    public static string Argument(string flag)
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.FindIndex(args, a => string.Equals(a, flag, StringComparison.OrdinalIgnoreCase));
        return i >= 0 && i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1] : null;
    }
}

/// Serialized references keep the review art, including the prefab dependencies, in the player.
public sealed class GMMapArt : ScriptableObject
{
    public const string Men = "SPR_DarkFantasyMenus_", Hud = "SPR_DarkFantasy_", Mark = "ICON_DarkFantasy_Map_";
    public const string Ground = Men + "Frame_Box_Large_05", Bar = Men + "Frame_Bar_Large_05",
        Ring = Men + "Frame_Ring_03", Seal = Men + "Frame_Diamond_02", Pip = Men + "Sigil_Diamond_Medium_01",
        Plaque = Hud + "Frame_Box_Medium_05_Variant_01", PlaqueBack = Hud + "Frame_Box_Medium_05_Background",
        Helm = Men + "Icon_Helmet_01", Swords = Men + "Icon_Swords_01", Skull = Mark + "Skull_01_Clean",
        Break = "Component_DarkFantasyMenus_Section_Break_02", Crest = "Crest_DarkFantasyMenus_Banner_01",
        Greeble = "Greeble_DarkFantasyMenus_Ring_Medium_01", Prompt = "Input_DarkFantasyMenus_Hotkey_Prompt_01";
    public Sprite[] sprites;
    public Texture2D pointerTexture;
    Sprite pointerSprite;
    public GameObject[] prefabs;
    static GMMapArt current;
    public static GMMapArt Current => current ? current : current = Resources.Load<GMMapArt>("GMMapArt");
    readonly Dictionary<string, Sprite> byName = new();
    public Sprite Sprite(string key)
    {
        if (key == Men + "Cursor_Pointer_01")
        {
            if (!pointerSprite) pointerSprite = UnityEngine.Sprite.Create(pointerTexture, new Rect(0, 0, pointerTexture.width, pointerTexture.height), new Vector2(0, 1));
            return pointerSprite;
        }
        if (byName.Count == 0) foreach (var sprite in sprites) if (sprite) byName[sprite.name] = sprite;
        return byName.TryGetValue(key, out var value) ? value : null;
    }
    public GameObject Prefab(string key) => Array.Find(prefabs, p => p && p.name == key);
}
