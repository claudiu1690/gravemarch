#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI builder helpers: loading Synty's INTERFACE Dark Fantasy assets and laying out rects.
/// Synty sprites are always used in their own colours (Image.color stays white unless a sprite is a white
/// glyph or gradient that is meant to be tinted).
public static class GMUIKit
{
    public const string HudRoot = "Assets/Synty/InterfaceDarkFantasyHUD/";
    public const string MenRoot = "Assets/Synty/InterfaceDarkFantasyMenus/";
    public const string CoreRoot = "Assets/Synty/InterfaceCore/";

    static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

    /// Finds a sprite by its exact file name (without extension) anywhere in the three Synty interface folders.
    public static Sprite Spr(string name)
    {
        if (spriteCache.TryGetValue(name, out var s)) return s;
        foreach (var guid in AssetDatabase.FindAssets(name + " t:Sprite", new[] { HudRoot.TrimEnd('/'), MenRoot.TrimEnd('/'), CoreRoot.TrimEnd('/') }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(p) != name) continue;
            s = AssetDatabase.LoadAssetAtPath<Sprite>(p);
            if (s != null) break;
        }
        if (s == null) Debug.LogWarning("[GMUI] sprite not found: " + name);
        spriteCache[name] = s;
        return s;
    }

    public static Sprite HudSpr(string shortName) { return Spr("SPR_HUD_DarkFantasy_" + shortName); }
    public static Sprite MenSpr(string shortName) { return Spr("SPR_DarkFantasyMenus_" + shortName); }
    public static Sprite DF(string shortName) { return Spr("SPR_DarkFantasy_" + shortName); }

    public static GameObject Prefab(string path, Transform parent)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null) { Debug.LogError("[GMUI] prefab not found: " + path); return new GameObject("MISSING " + path, typeof(RectTransform)); }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        // Unpacked so the Gravemarch layout can re-parent, strip and extend the parts freely.
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        // Menus run while the game is paused (timeScale 0), so Synty's button animators must use unscaled time.
        foreach (var a in go.GetComponentsInChildren<Animator>(true)) a.updateMode = AnimatorUpdateMode.UnscaledTime;
        return go;
    }

    public static GameObject Hud(string rel, Transform parent) { return Prefab(HudRoot + "Prefabs/" + rel + ".prefab", parent); }
    public static GameObject Men(string rel, Transform parent) { return Prefab(MenRoot + "Prefabs/" + rel + ".prefab", parent); }

    // ---------- rect layout ----------

    public static RectTransform Node(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    /// Anchor to a point of the parent (ax, ay in 0..1) with the same pivot, offset by (x, y), sized (w, h).
    public static RectTransform At(this RectTransform rt, float ax, float ay, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
        rt.pivot = new Vector2(ax, ay);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    /// Like At, with an explicit pivot.
    public static RectTransform At(this RectTransform rt, float ax, float ay, float px, float py, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
        rt.pivot = new Vector2(px, py);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    public static RectTransform Stretch(this RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
        return rt;
    }

    public static RectTransform RT(this GameObject go) { return (RectTransform)go.transform; }
    public static RectTransform RT(this Component c) { return (RectTransform)c.transform; }

    // ---------- graphics ----------

    public static Image Img(string name, Transform parent, Sprite sprite, Color? color = null, bool raycast = false)
    {
        var rt = Node(name, parent);
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = sprite; im.color = color ?? Color.white; im.raycastTarget = raycast;
        if (sprite != null && sprite.border.sqrMagnitude > 0f) im.type = Image.Type.Sliced;
        return im;
    }

    public static Image Filled(this Image im, Image.FillMethod method, int origin, float amount = 1f)
    {
        im.type = Image.Type.Filled; im.fillMethod = method; im.fillOrigin = origin; im.fillAmount = amount;
        return im;
    }

    public static Image Native(this Image im, float scale = 1f)
    {
        im.SetNativeSize();
        im.rectTransform.sizeDelta *= scale;
        return im;
    }

    public static TMP_FontAsset FDisplay, FBody, FLabel;
    public static Material DisplayShadow, BodyShadow, LabelShadow;

    public static void LoadFonts()
    {
        FDisplay = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HudRoot + "Fonts/Pirata One/PirataOne-Regular SDF.asset");
        FBody = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HudRoot + "Fonts/Markazi/MarkaziText-SemiBold SDF.asset");
        FLabel = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(MenRoot + "Fonts/LT Museum/LTMuseum-Bold SDF.asset");
        DisplayShadow = AssetDatabase.LoadAssetAtPath<Material>(HudRoot + "Fonts/Pirata One/PirataOne-Regular-Dark.mat");
        BodyShadow = AssetDatabase.LoadAssetAtPath<Material>(HudRoot + "Fonts/Markazi/MarkaziText-SemiBold-Underlay.mat");
        LabelShadow = AssetDatabase.LoadAssetAtPath<Material>(MenRoot + "Fonts/LT Museum/LTMuseum-Bold-Shadow-Soft.mat");
        if (!FDisplay || !FBody || !FLabel) Debug.LogError("[GMUI] a Synty font asset is missing");
    }

    public static TextMeshProUGUI Txt(string name, Transform parent, string text, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var rt = Node(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        var mat = font == FDisplay ? DisplayShadow : font == FBody ? BodyShadow : LabelShadow;
        if (mat != null) t.fontSharedMaterial = mat;
        t.fontSize = size; t.color = color; t.alignment = align; t.text = text;
        t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow;
        t.richText = true;
        return t;
    }

    public static TextMeshProUGUI Wrap(this TextMeshProUGUI t, bool ellipsis = false)
    {
        t.textWrappingMode = TextWrappingModes.Normal;
        if (ellipsis) t.overflowMode = TextOverflowModes.Ellipsis;
        return t;
    }

    public static TextMeshProUGUI Fit(this TextMeshProUGUI t, float min)
    {
        t.enableAutoSizing = true; t.fontSizeMax = t.fontSize; t.fontSizeMin = min;
        return t;
    }

    public static TextMeshProUGUI Spaced(this TextMeshProUGUI t, float spacing)
    {
        t.characterSpacing = spacing;
        return t;
    }

    // ---------- finding things inside Synty prefab instances ----------

    public static Transform Find(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform c in root)
        {
            var r = Find(c, name);
            if (r != null) return r;
        }
        return null;
    }

    public static T Find<T>(GameObject root, string name) where T : Component
    {
        var t = Find(root.transform, name);
        if (t == null) { Debug.LogWarning("[GMUI] '" + name + "' not found under " + root.name); return null; }
        return t.GetComponent<T>();
    }

    public static void Hide(GameObject root, params string[] names)
    {
        foreach (var n in names)
        {
            var t = Find(root.transform, n);
            if (t != null) t.gameObject.SetActive(false); else Debug.LogWarning("[GMUI] cannot hide '" + n + "' under " + root.name);
        }
    }

    /// Sets every TMP text under root whose current text equals 'from' (or all, when from is null).
    public static TMP_Text SetText(GameObject root, string objectName, string text)
    {
        var t = Find<TMP_Text>(root, objectName);
        if (t != null) t.text = text;
        return t;
    }

    /// Removes sample-only behaviours (Synty's Samples scripts) and animators that would fight our own values.
    public static void StripSamples(GameObject root, bool animators = false)
    {
        foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null) continue;
            string ns = mb.GetType().Namespace ?? "";
            if (ns.Contains(".Samples")) Object.DestroyImmediate(mb);
        }
        if (animators)
            foreach (var a in root.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
    }
}
#endif
