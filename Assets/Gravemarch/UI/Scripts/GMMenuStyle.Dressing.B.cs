using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuDressingArt;

internal sealed partial class GMMenuStyle
{
    internal Sprite DressingSprite(Piece piece) => Dressing[piece];

    internal void Neutralize(Image image) => image.material = Dressing.MaterialFor(Finish.Neutral);

    internal Image DressedIcon(Transform parent, Sprite sprite, float x, float y, float size, Color ink)
    {
        var image = Picture(parent, sprite, x, y, size, size, ink);
        Neutralize(image);
        return image;
    }

    internal Image DressedWell(RectTransform parent, Sprite sprite, float x, float y, float size, Color ink)
    {
        if (!sprite) return null;
        var well = Node(parent, "Icon well", x, y, size, size);
        Picture(well, Art.recess, 0, 0, size, size, Recess);
        var icon = DressedIcon(well, sprite, size * .2f, size * .2f, size * .6f, ink);
        Picture(well, Art.socket, 0, 0, size, size, IronTrim);
        return icon;
    }

    internal RectTransform InsetCrest(RectTransform plate, float x, float y, float size, bool defeated = false)
    {
        var mount = Node(plate, "Standard mount", x, y + .4f * size, size, size);
        Crest(mount, size, defeated);
        return mount;
    }

    internal void DressedFrame(RectTransform rect, bool window)
    {
        Surface(rect, window);
        rect.gameObject.AddComponent<GMMenuDressingWindow>();
        foreach (var image in rect.GetComponentsInChildren<Image>(true)) Neutralize(image);
    }

    internal void UpdateDressedTitle(TMP_Text label, string text, Piece piece, Color? ink = null, Sprite sprite = null)
    {
        label.text = text;
        var plate = (RectTransform)label.transform.parent;
        var glyph = plate.GetChild(plate.childCount - 1).GetComponent<Image>();
        glyph.sprite = sprite ? sprite : Dressing[piece];
        glyph.color = ink ?? Brass;
        LayoutIconLabel(plate, label, glyph.rectTransform, IconGap);
    }

    internal Image InkWash(RectTransform parent, Color ink, float alpha, float left = 0, float top = 0,
        float width = 0, float height = 0)
    {
        var wash = Dress(parent, Piece.Gradient, left, top, width, height, WithAlpha(ink, alpha),
            stretch: true, finish: Finish.EmberWash);
        if (width <= 0) Stretch(wash.rectTransform);
        return wash;
    }

    internal RectTransform ResultQuitDialog(Transform parent, out RectTransform shade)
    {
        shade = Node(parent, "QUIT TO TITLE dialog shade", 0, 0, 0, 0);
        Stretch(shade);
        Shade(shade);
        var window = DressedWindow(shade, "QUIT TO TITLE dialog", Small);
        FrameOrnaments(window, 56, 580, 350, 580, 350, crown: true, foot: false);
        DressedTitle(window, "QUIT TO TITLE", 54, 36, 304, 76, Piece.Quit);
        BrassRule(window, Small.x / 2, 128, 420, 20);
        Label(window, "Return to the title screen?", 54, 145, Small.x - 108, 91, center: true);
        return window;
    }

    static readonly string[] LaneBIcons =
    {
        "ICON_DarkFantasy_Status_Time_01_Clean", "ICON_DarkFantasy_Map_Monster_01_Clean",
        "ICON_DarkFantasyMenus_Spell_03_Clean", "ICON_DarkFantasyMenus_Sigil_03_Clean",
        "ICON_DarkFantasy_Stat_Speed_01_Clean", "ICON_DarkFantasy_Status_Defense_01_Clean",
    };

    const string LaneBResource = "GMMenuDressingBIcons";
#if !UNITY_EDITOR
    static GMMenuDressingArt laneBArt;
#endif

    internal Sprite ExtraIcon(int index, Piece fallback)
    {
#if UNITY_EDITOR
        return FindLaneBIcon(LaneBIcons[index]);
#else
        if (!laneBArt) laneBArt = Resources.Load<GMMenuDressingArt>(LaneBResource);
        return laneBArt ? laneBArt[(Piece)index] : Dressing[fallback];
#endif
    }

#if UNITY_EDITOR
    static Sprite FindLaneBIcon(string name)
    {
        foreach (var guid in UnityEditor.AssetDatabase.FindAssets(name + " t:Sprite", new[] { "Assets/Synty" }))
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == name)
                return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        throw new System.InvalidOperationException("Missing menu sprite: " + name);
    }

    public sealed class BuildLaneBIcons : UnityEditor.Build.IPreprocessBuildWithReport, UnityEditor.Build.IPostprocessBuildWithReport
    {
        const string AssetPath = "Assets/Gravemarch/UI/Resources/" + LaneBResource + ".asset";
        public int callbackOrder => 10;

        public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report)
        {
            var icons = System.Array.ConvertAll(LaneBIcons, FindLaneBIcon);
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<GMMenuDressingArt>(AssetPath);
            bool exists = asset;
            if (!exists) asset = ScriptableObject.CreateInstance<GMMenuDressingArt>();
            using var serialized = new UnityEditor.SerializedObject(asset);
            var sprites = serialized.FindProperty("sprites");
            sprites.arraySize = icons.Length;
            for (int i = 0; i < icons.Length; i++)
                sprites.GetArrayElementAtIndex(i).objectReferenceValue = icons[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (!exists) UnityEditor.AssetDatabase.CreateAsset(asset, AssetPath);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(asset);
        }

        public void OnPostprocessBuild(UnityEditor.Build.Reporting.BuildReport report) =>
            UnityEditor.AssetDatabase.DeleteAsset(AssetPath);
    }
#endif
}
