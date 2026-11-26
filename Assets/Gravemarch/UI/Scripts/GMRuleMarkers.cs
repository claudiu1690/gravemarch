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
    TMP_Text sheetLabel;
    int hoveredGift = -1;
    static readonly Color skull = new Color32(255, 110, 93, 255);
    static readonly Color bronze = new Color32(204, 163, 114, 255);
    static Campaign animatedMap;
    static string animatedLoss;
    static float start;
    internal static float LossShownSince(Campaign map, string id) => map == animatedMap && id == animatedLoss ? start : -1f;

    void OnDisable()
    {
        if (hoveredGift >= 0 && GMSkillTip.Instance) GMSkillTip.Instance.Hide();
        hoveredGift = -1;
    }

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

    Badge Make(int index, Transform parent, bool gift)
    {
        var go = new GameObject(gift ? "Shrine gift" : "Skull badge", typeof(RectTransform), typeof(LayoutElement));
        var badge = badges[index] = new Badge { slot = (RectTransform)go.transform };
        var slot = badge.slot;
        slot.SetParent(parent, false);
        var layout = go.GetComponent<LayoutElement>();
        float size = gift ? 122f : 72f;
        slot.sizeDelta = Vector2.one * size;
        layout.ignoreLayout = gift;
        if (gift)
        {
            // The 3840-wide belt puts the level just left of the health bar and the flask above its middle.
            slot.anchorMin = slot.anchorMax = new Vector2(0f, 1f);
            slot.anchoredPosition = new Vector2(-100f + index * 136f, 70f);
        }
        else
        {
            // Reserve space inside the horizontal tag layout, including while its new badge is dropping.
            layout.minWidth = layout.preferredWidth = size;
            layout.minHeight = layout.preferredHeight = size;
        }
        badge.back = Layer(slot, "Socket", Library.Icon("rules.socket"), size, new Color32(39, 22, 18, 255));
        Layer(badge.back.transform, "Rim", Library.Icon("rules.rim"), size, gift ? bronze : skull);
        badge.glyph = Layer(badge.back.transform, "Glyph", gift ? null : Library.Icon("dead"),
            gift ? 104f : 59f, gift ? Color.white : skull);
        if (gift)
        {
            badge.tip = badge.back.gameObject.AddComponent<GMHoverTip>();
            badge.tip.accent = bronze;
        }
        return badge;
    }

    public static void ShowLeechDrop(Image glyph, bool leech)
    {
        var drop = glyph.transform.Find("Leech drop");
        if (!leech) { if (drop) drop.gameObject.SetActive(false); return; }
        if (drop) { drop.gameObject.SetActive(true); return; }
        var image = Layer(glyph.transform, "Leech drop", Library.Icon("bleed"), 0, Color.white);
        var rect = image.rectTransform;
        rect.anchorMin = new Vector2(.36f, .36f);
        rect.anchorMax = new Vector2(.64f, .64f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    public static void DrawGifts(GMBattleHud hud)
    {
        var held = Battle.I ? Battle.I.gifts.Held : null;
        var markers = hud.GetComponent<GMRuleMarkers>();
        if ((!markers && (held == null || held.Count == 0)) || !hud.healthLabel) return;
        if (!markers) markers = hud.gameObject.AddComponent<GMRuleMarkers>();
        for (int i = 0; i < markers.badges.Length; i++)
        {
            var badge = markers.badges[i];
            if (held == null || i >= held.Count) { if (badge != null) badge.slot.gameObject.SetActive(false); continue; }
            badge ??= markers.Make(i, hud.healthLabel.transform.parent, true);
            badge.slot.gameObject.SetActive(true);
            var sprite = ShrineGifts.Icon(held[i]);
            if (badge.glyph.sprite == sprite) continue;
            badge.glyph.sprite = sprite;
            ShowLeechDrop(badge.glyph, held[i] == Gift.Leech);
            badge.tip.title = ShrineGifts.Name(held[i]);
            badge.tip.body = ShrineGifts.Effect(held[i]) + " Until this battle ends.";
        }
        // Live combat gives the pointer to aiming. Hit-test the two badges without consuming clicks.
        int hovered = -1;
        if (held != null && GameState.Flow == FlowState.Battle && Mouse.current != null)
        {
            var canvas = hud.healthLabel.canvas.rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var point = Mouse.current.position.ReadValue();
            for (int i = 0; i < held.Count; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(markers.badges[i].slot, point, camera)) hovered = i;
        }
        if (hovered == markers.hoveredGift) return;
        markers.hoveredGift = hovered;
        if (hovered >= 0) markers.badges[hovered].tip.Show();
        else if (GMSkillTip.Instance) GMSkillTip.Instance.Hide();
    }

    public static void DrawSheet(GMBuildSheet sheet)
    {
        if (!sheet || !sheet.placeLabel) return;
        var held = Battle.I ? Battle.I.gifts.Held : null;
        var markers = sheet.GetComponent<GMRuleMarkers>();
        if (held == null || held.Count == 0)
        {
            if (markers && markers.sheetLabel) markers.sheetLabel.gameObject.SetActive(false);
            return;
        }
        if (!markers) markers = sheet.gameObject.AddComponent<GMRuleMarkers>();
        if (!markers.sheetLabel)
        {
            markers.sheetLabel = Instantiate(sheet.placeLabel, sheet.placeLabel.transform.parent);
            var label = markers.sheetLabel;
            label.name = "Held shrine gifts";
            var rt = label.rectTransform;
            var reference = sheet.placeLabel.rectTransform;
            rt.anchoredPosition = reference.anchoredPosition + new Vector2(0, -reference.rect.height + 5);
            rt.sizeDelta = new Vector2(reference.rect.width, 40);
            label.fontSize = 33;
            label.raycastTarget = true;
            label.gameObject.AddComponent<GMHoverTip>();
        }
        markers.sheetLabel.gameObject.SetActive(true);
        markers.sheetLabel.text = "Shrine gifts: " + string.Join(", ", held.Select(ShrineGifts.Name));
        var tip = markers.sheetLabel.GetComponent<GMHoverTip>();
        tip.title = "Until this battle ends";
        tip.body = string.Join("\n", held.Select(g => ShrineGifts.Name(g) + ": " + ShrineGifts.Effect(g)));
        tip.accent = bronze;
    }

    public static void AddSkullLine(string id, List<string> lines)
    {
        int count = GM.I?.campaign?.Find(id)?.skulls ?? 0;
        if (count > 0) lines.Add(count == 1 ? "Skulls: 1 (one more captain)" : "Skulls: 2 (one more captain, elites at 5:15)");
    }

    public static void DrawSkulls(GMProvinceTag tag, ProvinceView view)
    {
        var map = GM.I?.campaign;
        var province = map?.Find(view.id);
        if (province == null || GameState.Flow != FlowState.ConquestMap) return;
        if (map != animatedMap || map.lastLoss != animatedLoss)
        {
            animatedMap = map;
            animatedLoss = map.lastLoss;
            start = Time.unscaledTime;
        }
        float elapsed = Time.unscaledTime - start;
        var mouse = Mouse.current;
        if (animatedLoss != null && (elapsed >= 2.6f || mouse != null &&
            (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame ||
             mouse.forwardButton.wasPressedThisFrame || mouse.backButton.wasPressedThisFrame)))
            map.lastLoss = animatedLoss = null;
        int index = animatedLoss == null ? -1 : map.skullGains.IndexOf(view.id);
        // With one neighbour the badge is in flight at 1.2 s. All neighbours land before 2.6 s.
        float delay = .95f + index * (1.05f / Mathf.Max(1, map.skullGains.Count - 1));
        float drop = index >= 0 ? Mathf.Clamp01((elapsed - delay) / .52f) : 1f;
        bool flash = view.id == animatedLoss && elapsed < .60f || index >= 0 && elapsed >= delay - .20f && drop < 1f;
        if (flash && tag.plate) tag.plate.color = Color.Lerp(tag.plate.color, skull, .83f);

        var markers = tag.GetComponent<GMRuleMarkers>();
        if (!markers && province.skulls == 0) return;
        if (!markers) markers = tag.gameObject.AddComponent<GMRuleMarkers>();
        for (int i = 0; i < markers.badges.Length; i++)
        {
            var badge = markers.badges[i];
            if (i >= province.skulls) { if (badge != null) badge.slot.gameObject.SetActive(false); continue; }
            badge ??= markers.Make(i, tag.transform, false);
            badge.slot.gameObject.SetActive(true);
            float progress = i == province.skulls - 1 ? drop : 1f;
            badge.back.gameObject.SetActive(progress > 0);
            badge.back.rectTransform.anchoredPosition = Vector2.up * (1f - progress * progress) * 92f;
        }
    }
}
