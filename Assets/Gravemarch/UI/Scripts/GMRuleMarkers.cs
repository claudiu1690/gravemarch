using System.Collections.Generic;
using Gravemarch.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Small overlays on the existing HUD and projected province tags. They never intercept a map click.
public sealed class GMRuleMarkers : MonoBehaviour
{
    readonly Image[] icons = new Image[2];
    static readonly Color skullTint = new Color32(240, 81, 74, 255);
    static Campaign animatedMap;
    static string animatedLoss;
    static float start;
    static bool playing;

    Image Icon(int index, Transform parent, Vector2 anchor, int size)
    {
        if (icons[index]) return icons[index];
        var go = new GameObject("Rule mark " + (index + 1), typeof(RectTransform), typeof(Image));
        var i = icons[index] = go.GetComponent<Image>();
        go.AddComponent<LayoutElement>().ignoreLayout = true;
        i.raycastTarget = false;
        i.preserveAspect = true;
        var r = i.rectTransform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = anchor;
        r.sizeDelta = new Vector2(size, size);
        return i;
    }

    public static void DrawGifts(GMBattleHud hud)
    {
        var held = Battle.I ? Battle.I.gifts.Held : null;
        var markers = hud.GetComponent<GMRuleMarkers>();
        if (!markers && (held == null || held.Count == 0)) return;
        if (!markers) markers = hud.gameObject.AddComponent<GMRuleMarkers>();
        if (!hud.healthLabel) return;
        for (int n = 0; n < 2; n++)
        {
            if (held == null || n >= held.Count) { if (markers.icons[n]) markers.icons[n].enabled = false; continue; }
            var i = markers.Icon(n, hud.healthLabel.transform.parent, new Vector2(1f, .5f), 58);
            i.rectTransform.anchoredPosition = new Vector2(-40 - n * 68, 0f);
            i.sprite = ShrineGifts.Icon(held[n]);
            i.enabled = true;
            i.raycastTarget = true;
            if (!i.TryGetComponent<GMHoverTip>(out var tip)) tip = i.gameObject.AddComponent<GMHoverTip>();
            tip.title = ShrineGifts.Name(held[n]);
            tip.body = "Until this battle ends.";
        }
    }

    public static void AddSkullLine(string id, List<string> lines)
    {
        int count = GM.I?.campaign?.Find(id)?.skulls ?? 0;
        if (count > 0) lines.Add(count == 1 ? "Skulls: 1 (one more captain)" : "Skulls: 2 (one more captain and a group of elites)");
    }

    public static void DrawSkulls(GMProvinceTag tag, ProvinceView view)
    {
        var map = GM.I?.campaign;
        var p = map?.Find(view.id);
        if (p == null) return;
        if (map != animatedMap || map.lastLoss != animatedLoss)
        {
            animatedMap = map;
            animatedLoss = map.lastLoss;
            playing = animatedLoss != null;
            start = Time.unscaledTime;
        }
        float t = Time.unscaledTime - start;
        float step = 1.65f / Mathf.Max(1, map.skullGains.Count);
        if (t >= 2.6f || Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame || Mouse.current.middleButton.wasPressedThisFrame))
        {
            if (playing) { map.lastLoss = null; animatedLoss = null; }
            playing = false;
        }
        int index = map.skullGains.IndexOf(view.id);
        float drop = playing && index >= 0 ? Mathf.Clamp01((t - .45f - index * step) / .32f) : 1f;
        bool flash = playing && (view.id == animatedLoss && t < .43f || index >= 0 && drop > 0 && drop < 1);
        if (flash && tag.plate) tag.plate.color = Color.Lerp(tag.plate.color, skullTint, .74f);
        var markers = tag.GetComponent<GMRuleMarkers>();
        if (!markers && p.skulls == 0) return;
        if (!markers) markers = tag.gameObject.AddComponent<GMRuleMarkers>();
        for (int n = 0; n < 2; n++)
        {
            if (n >= p.skulls) { if (markers.icons[n]) markers.icons[n].enabled = false; continue; }
            var i = markers.Icon(n, tag.transform, new Vector2(1, 1), 42);
            float d = n == p.skulls - 1 ? drop : 1f;
            i.rectTransform.anchoredPosition = new Vector2(-20 - 39 * n, 6 + (1f - d) * 60f);
            i.sprite = Library.Icon("dead");
            i.color = skullTint;
            i.enabled = d > 0f;
        }
    }
}
