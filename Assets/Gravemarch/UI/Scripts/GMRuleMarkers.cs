using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class GMRuleMarkers : MonoBehaviour
{
    sealed class Badge
    {
        public RectTransform slot;
        public Image back, glyph;
        public GMHoverTip tip;
    }

    readonly Badge[] badges = new Badge[2];
    static readonly Color skull = new Color32(255, 110, 93, 255);
    static readonly Color bronze = new Color32(204, 163, 114, 255);
    static Campaign animatedMap;
    static string animatedLoss;
    static float start;
    internal static float LossShownSince(Campaign map, string id) => map == animatedMap && id == animatedLoss ? start : -1f;

    static Image Layer(Transform parent, string name, Sprite sprite, float size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var image = go.GetComponent<Image>();
        image.rectTransform.SetParent(parent, false);
        image.rectTransform.sizeDelta = Vector2.one * size;
        image.sprite = sprite;
        image.color = color;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    Badge Make(int index, Transform parent)
    {
        var go = new GameObject("Skull badge", typeof(RectTransform), typeof(LayoutElement));
        var badge = badges[index] = new Badge { slot = (RectTransform)go.transform };
        var slot = badge.slot;
        slot.SetParent(parent, false);
        var layout = go.GetComponent<LayoutElement>();
        const float size = 88f;
        slot.sizeDelta = Vector2.one * size;
        layout.ignoreLayout = true;
        // Pin skulls above the name without widening the tag.
        slot.anchorMin = slot.anchorMax = new Vector2(.5f, 1f);
        slot.pivot = new Vector2(.5f, 0);
        badge.back = Layer(slot, "Socket", Library.Icon("rules.socket"), size, new Color32(39, 22, 18, 255));
        Layer(badge.back.transform, "Rim", Library.Icon("rules.rim"), size, Color.white);
        badge.glyph = Layer(badge.back.transform, "Glyph", Library.Icon("dead"), 74f, skull);
        badge.back.raycastTarget = true;
        badge.tip = badge.back.gameObject.AddComponent<GMHoverTip>();
        badge.tip.accent = bronze;
        return badge;
    }

    public static void AddSkullLine(string id, List<string> lines)
    {
        if ((GM.I?.campaign?.Find(id)?.skulls ?? 0) == 0) return;
        var province = GameState.Provinces?.Find(p => p.id == id);
        if (province != null) lines.Add(GMMapWords.SkullEffect(province));
    }

    internal static void LossFrame(Campaign map, string id, out float drop, out bool flash)
    {
        if (map != animatedMap || map.lastLoss != animatedLoss)
        {
            animatedMap = map;
            animatedLoss = map.lastLoss;
            start = Time.unscaledTime;
        }
        float elapsed = Time.unscaledTime - start;
        if (animatedLoss != null && elapsed >= 2.6f)
            map.lastLoss = animatedLoss = null;
        int index = animatedLoss == null ? -1 : map.skullGains.IndexOf(id);
        // With one neighbour the badge is in flight at 1.2 s. All neighbours land before 2.6 s.
        float delay = .95f + index * (1.05f / Mathf.Max(1, map.skullGains.Count - 1));
        drop = index >= 0 ? Mathf.Clamp01((elapsed - delay) / .52f) : 1f;
        flash = id == animatedLoss && elapsed < .60f || index >= 0 && elapsed >= delay - .20f && drop < 1f;
    }

    public static void DrawSkulls(GMProvinceTag tag, ProvinceView view)
    {
        var map = GM.I?.campaign;
        var province = map?.Find(view.id);
        if (province == null || GameState.Flow != FlowState.ConquestMap) return;
        LossFrame(map, view.id, out float drop, out bool flash);
        if (flash && tag.plate) tag.plate.color = Color.Lerp(tag.plate.color, bronze, .83f);

        var markers = tag.GetComponent<GMRuleMarkers>();
        if (!markers && province.skulls == 0) return;
        if (!markers) markers = tag.gameObject.AddComponent<GMRuleMarkers>();
        for (int i = 0; i < markers.badges.Length; i++)
        {
            var badge = markers.badges[i];
            if (i >= province.skulls) { if (badge != null) badge.slot.gameObject.SetActive(false); continue; }
            badge ??= markers.Make(i, tag.transform);
            badge.slot.anchoredPosition = new Vector2((i - (province.skulls-1)*.5f)*92f, -7f);
            badge.tip.title = GMMapWords.SkullTitle;
            badge.tip.body = GMMapWords.SkullDescription(view);
            badge.slot.gameObject.SetActive(true);
            float progress = i == province.skulls - 1 ? drop : 1f;
            badge.back.gameObject.SetActive(progress > 0);
            badge.back.rectTransform.anchoredPosition = Vector2.up * (1f - progress * progress) * 92f;
        }
    }
}
