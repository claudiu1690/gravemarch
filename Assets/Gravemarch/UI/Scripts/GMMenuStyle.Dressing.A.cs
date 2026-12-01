using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuDressingArt;

internal sealed partial class GMMenuStyle
{
    internal const float DressedBodyTop = 118;
    internal const float DressedFooterHeight = 126;

    internal RectTransform DressedMedium(Transform parent, Canvas canvas, string title, float titleWidth,
        float height, Piece icon, bool crown = true, float crest = 0, bool foot = true, bool footer = true,
        float width = 1100, float corners = 72)
    {
        var shade = Node(parent, title + " shade", 0, 0, 0, 0);
        Stretch(shade);
        Shade(shade);
        var window = DressedWindow(shade, title + " window", new Vector2(width, height));
        FitMenu(window, canvas);
        float marginY = (1080 - height) / 2;
        FrameOrnaments(window, corners, (1920 - width) / 2, marginY, (1920 - width) / 2, marginY,
            crest: crest, crown: crown, foot: foot);
        DressedTitle(window, title, LeftColumn, 16, titleWidth, 66, icon);
        BrassRule(window, width / 2, 96, 720, 24);
        if (footer) Rule(window, LeftColumn, height - 99, width - 2 * LeftColumn);
        return window;
    }

    internal void FitDressedAction(GMMenuButton button, bool trailing = false)
    {
        var rect = (RectTransform)button.transform;
        var label = button.GetComponentInChildren<TMP_Text>(true);
        float glyphSize = rect.rect.height >= 72 ? 36 : 30;
        float width = ActionWidth(label, glyphSize);
        float x = rect.anchoredPosition.x;
        TLAction(button, trailing ? x + rect.rect.width - width : x, -rect.anchoredPosition.y, width);
    }

    internal GMMenuButton DressedAction(RectTransform parent, string text, float x, float y, float width,
        Action action, Piece icon, float height = ButtonHeight, bool primary = false, bool toggle = false)
    {
        var button = Button(parent, text, x, y, width, action, height, primary, tab: toggle, compact: toggle, icon: icon);
        button.GetComponentInChildren<TMP_Text>(true).fontSizeMin = 18;
        return button;
    }

    static float ActionWidth(TMP_Text label, float glyphSize)
    {
        label.enableAutoSizing = false;
        label.fontSize = label.fontSizeMax;
        return Mathf.Ceil(label.GetPreferredValues(label.text).x) + 8 + glyphSize + 12 + 80;
    }

    static void TLAction(GMMenuButton button, float x, float y, float width)
    {
        var rect = (RectTransform)button.transform;
        GMBuildSheet.TL(rect, x, y, width, rect.rect.height);
        button.SetCaption(button.GetComponentInChildren<TMP_Text>(true).text);
    }

    internal GMMenuButton DressedQuitDialog(Transform parent, Canvas canvas, string title, string message,
        string stayLabel, Piece stayIcon, Action stay, Action quit, out RectTransform shade, out GMMenuButton leave)
    {
        shade = Node(parent, title + " dialog shade", 0, 0, 0, 0);
        Stretch(shade);
        Shade(shade);
        const float messageTop = 150;
        float innerWidth = Small.x - 2 * LeftColumn;
        var window = DressedWindow(shade, title + " dialog", Small);
        var copy = Label(window, message, LeftColumn, messageTop, innerWidth, 76, center: true);
        float copyHeight = Mathf.Max(76, Mathf.Ceil(copy.GetPreferredValues(message, innerWidth, 0).y) + 24);
        copy.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, copyHeight);
        float height = Small.y + copyHeight - 76;
        window.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        FitMenu(window, canvas);
        float top = (1080 - height) / 2;
        FrameOrnaments(window, 56, (1920 - Small.x) / 2, top, (1920 - Small.x) / 2, top, crown: true, foot: false);
        DressedTitle(window, title, LeftColumn, 30, 304, 76, Piece.Quit);
        BrassRule(window, Small.x / 2, 120, 600, 24);
        float y = height - ButtonHeight - 48;
        var safe = DressedAction(window, stayLabel, 0, y, 270, stay, stayIcon, primary: true);
        leave = DressedAction(window, title, 0, y, 270, quit, Piece.Quit);
        float width = Mathf.Max(ActionWidth(safe.GetComponentInChildren<TMP_Text>(true), 30),
            ActionWidth(leave.GetComponentInChildren<TMP_Text>(true), 30));
        const float gap = 20;
        float left = (Small.x - 2 * width - gap) / 2;
        TLAction(safe, left, y, width);
        TLAction(leave, left + width + gap, y, width);
        Navigate(safe, null, leave, null, null);
        Navigate(leave, safe, null, null, null);
        return safe;
    }

    internal RectTransform DressedStoryPlate(Transform parent, string text, float width, bool loading = false)
    {
        const float crownHeight = 90, textTop = crownHeight / 2 + TextPadding;
        const float textHeight = WindowTitleSize + 12, height = textTop + textHeight + TextPadding;
        var plate = Node(parent, text + " caption", 0, 0, width, height);
        plate.gameObject.AddComponent<GMMenuDressingWindow>();
        Dress(plate, Piece.Glow, -.2f * width, -42, 1.4f * width, height + 84,
            WithAlpha(TitleShade, .45f), stretch: true);
        DressedLayer(plate, null, Iron);
        DressedLayer(plate, Art.plateBack, Iron, true, BarTrimScale);
        DressedLayer(plate, Art.plate, IronTrim, true, BarTrimScale);
        var crown = Dress(plate, Piece.Crown, (width - 180) / 2, -crownHeight / 2, 180, crownHeight, IronTrim);
        Mark(crown.rectTransform, GMMenuOrnament.Top);
        var label = Label(plate, text, TextPadding, textTop, width - 2 * TextPadding, textHeight,
            WindowTitleSize, center: true, heading: true);
        if (loading)
        {
            var flag = Dress(plate, Piece.Flag, 0, 0, 34, 34, Brass);
            LayoutIconLabel(plate, label, flag.rectTransform, IconGap);
            GMBuildSheet.TL(label.rectTransform, label.rectTransform.anchoredPosition.x, textTop,
                label.rectTransform.rect.width, textHeight);
            flag.rectTransform.anchoredPosition += Vector2.down * (textTop + (textHeight - height) / 2);
        }
        BrassRule(plate, width / 2, height + 14, width * .8f, 24);
        return plate;
    }

    internal Image LaneIconWell(RectTransform parent, Sprite icon, float x, float y)
    {
        DressedLayer(Node(parent, "Well", x, y, 44, 44), Art.recess, Recess);
        Picture(parent, Art.socket, x, y, 44, 44, IronTrim).material = Dressing.MaterialFor(Finish.Neutral);
        var image = NeutralPicture(parent, icon, x + 9, y + 9, 26, Bronze);
        image.enabled = icon;
        return image;
    }

    internal Image NeutralPicture(RectTransform parent, Sprite sprite, float x, float y, float size, Color ink)
    {
        var image = Picture(parent, sprite, x, y, size, size, ink);
        image.material = Dressing.MaterialFor(Finish.Neutral);
        return image;
    }

    internal void Neutralize(Transform group)
    {
        foreach (var image in group.GetComponentsInChildren<Image>(true))
            if (image.sprite) image.material = Dressing.MaterialFor(Finish.Neutral);
    }

    internal enum LaneIcon { SoundOn, SoundOff, Fullscreen, Sync, Target, Time, Kills, Elite }

    internal static Sprite ExactIcon(LaneIcon icon)
    {
#if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(DressingABuild.IconPaths[(int)icon]);
#else
        if (laneIcons == null) LoadLaneIcons();
        return laneIcons?[(int)icon];
#endif
    }

#if !UNITY_EDITOR
    static Sprite[] laneIcons;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void LoadLaneIcons()
    {
        // The build callback supplies references in Boot. Cache the imported sprites before Boot is unloaded.
        foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (root.name != "Menu dressing A sprites") continue;
            laneIcons = Array.ConvertAll(root.GetComponentsInChildren<SpriteRenderer>(true), renderer => renderer.sprite);
            return;
        }
    }
#else
    public sealed class DressingABuild : UnityEditor.Build.IProcessSceneWithReport
    {
        const string Menu = "Assets/Synty/InterfaceDarkFantasyMenus/Sprites/Icons_Menu/";
        const string Hud = "Assets/Synty/InterfaceDarkFantasyHUD/Sprites/";
        internal static readonly string[] IconPaths =
        {
            Menu + "ICON_DarkFantasyMenus_Menu_Sound_On_01_Clean.png",
            Menu + "ICON_DarkFantasyMenus_Menu_Sound_Off_01_Clean.png",
            Menu + "ICON_DarkFantasyMenus_Menu_Display_01_Clean.png",
            Menu + "ICON_DarkFantasyMenus_Menu_Display_02_Clean.png",
            Hud + "Icons_Map/ICON_DarkFantasy_Map_Target_01_Clean.png",
            Hud + "Icons_Status/ICON_DarkFantasy_Status_Time_01_Clean.png",
            Hud + "Icons_Map/ICON_DarkFantasy_Map_Skull_01_Clean.png",
            Hud + "Icons_Map/ICON_DarkFantasy_Map_Monster_01_Clean.png",
        };

        public int callbackOrder => 0;

        public void OnProcessScene(UnityEngine.SceneManagement.Scene scene, UnityEditor.Build.Reporting.BuildReport report)
        {
            if (report == null || scene.path != "Assets/Gravemarch/Core/Scenes/Boot.unity") return;
            var container = new GameObject("Menu dressing A sprites");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(container, scene);
            container.SetActive(false);
            foreach (string path in IconPaths)
            {
                var sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (!sprite) throw new UnityEditor.Build.BuildFailedException("Missing menu sprite: " + path);
                var reference = new GameObject(sprite.name, typeof(SpriteRenderer));
                reference.transform.SetParent(container.transform, false);
                reference.GetComponent<SpriteRenderer>().sprite = sprite;
            }
        }
    }
#endif
}
