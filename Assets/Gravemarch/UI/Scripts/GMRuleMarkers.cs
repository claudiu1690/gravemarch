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

    void OnDisable() => ClearHover();

    void ClearHover()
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
        float size = gift ? 122f : 88f;
        slot.sizeDelta = Vector2.one * size;
        layout.ignoreLayout = true;
        if (gift)
        {
            slot.anchorMin = slot.anchorMax = new Vector2(0f, .5f);
        }
        else
        {
            // Pin skulls above the name. Two skulls must not widen the tag over its neighbour.
            slot.anchorMin = slot.anchorMax = new Vector2(.5f, 1f);
            slot.pivot = new Vector2(.5f, 0);
        }
        badge.back = Layer(slot, "Socket", Library.Icon("rules.socket"), size, new Color32(39, 22, 18, 255));
        Layer(badge.back.transform, "Rim", Library.Icon("rules.rim"), size, gift ? bronze : skull);
        badge.glyph = Layer(badge.back.transform, "Glyph", gift ? null : Library.Icon("dead"),
            gift ? 104f : 74f, gift ? Color.white : skull);
        badge.back.raycastTarget = !gift;
        badge.tip = badge.back.gameObject.AddComponent<GMHoverTip>();
        badge.tip.accent = bronze;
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

    void HideGifts()
    {
        foreach (var badge in badges)
            if (badge?.slot && badge.slot.gameObject.activeSelf) badge.slot.gameObject.SetActive(false);
        ClearHover();
    }

    public static void DrawGifts(GMBattleHud hud)
    {
        if (!hud) return;
        var markers = hud.GetComponent<GMRuleMarkers>();
        var battle = Battle.I;
        var held = battle ? battle.gifts.Held : null;
        // TMP detaches from its canvas while the HUD is hidden or moved between screens.
        var labelCanvas = hud.healthLabel ? hud.healthLabel.canvas : null;
        var canvas = labelCanvas && labelCanvas.isActiveAndEnabled ? labelCanvas.rootCanvas : null;
        var bar = hud.healthLabel ? hud.healthLabel.transform.parent as RectTransform : null;
        if (held == null || held.Count == 0 || !bar || !hud.levelLabel || !canvas || !canvas.isActiveAndEnabled)
        {
            if (markers) markers.HideGifts();
            return;
        }
        if (!markers) markers = hud.gameObject.AddComponent<GMRuleMarkers>();
        var level = hud.levelLabel.rectTransform;
        float left = bar.InverseTransformPoint(level.TransformPoint(new Vector2(level.rect.xMin, level.rect.center.y))).x - bar.rect.xMin;
        const float gap = 18f;
        int hovered = -1;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        bool hover = GameState.Flow == FlowState.Battle && Mouse.current != null &&
            (canvas.renderMode == RenderMode.ScreenSpaceOverlay || camera);
        for (int i = 0; i < markers.badges.Length; i++)
        {
            var badge = markers.badges[i];
            if (i >= held.Count)
            {
                if (badge?.slot) badge.slot.gameObject.SetActive(false);
                continue;
            }
            if (badge == null || !badge.slot || !badge.back || !badge.glyph || !badge.tip || badge.slot.parent != bar)
            {
                if (badge?.slot) Destroy(badge.slot.gameObject);
                badge = markers.Make(i, bar, true);
            }
            float size = badge.slot.rect.width;
            badge.slot.anchoredPosition = new Vector2(left - gap - size / 2f - i * (size + gap), 0f);
            badge.slot.gameObject.SetActive(true);
            var sprite = ShrineGifts.Icon(held[i]);
            if (badge.glyph.sprite != sprite)
            {
                badge.glyph.sprite = sprite;
                ShowLeechDrop(badge.glyph, held[i] == Gift.Leech);
                badge.tip.title = ShrineGifts.Name(held[i]);
                badge.tip.body = ShrineGifts.Effect(held[i]) + " Until this battle ends.";
            }
            if (hover && RectTransformUtility.RectangleContainsScreenPoint(badge.slot, Mouse.current.position.ReadValue(), camera)) hovered = i;
        }
        if (hovered == markers.hoveredGift) return;
        markers.hoveredGift = hovered;
        if (hovered >= 0) markers.badges[hovered].tip.Show();
        else if (GMSkillTip.Instance) GMSkillTip.Instance.Hide();
    }

    // Called by the player proof after both gifts have rendered. Use the actual layout, including child pips.
    internal static void LogGiftLayout(GMBattleHud hud)
    {
        Canvas.ForceUpdateCanvases();
        var markers = hud ? hud.GetComponent<GMRuleMarkers>() : null;
        if (!markers || !hud.healthLabel || !hud.healthLabel.canvas || !hud.levelLabel || !hud.xpFill ||
            !hud.flaskFill || !hud.flaskKey || !hud.dodgeKey ||
            markers.badges.Any(b => b == null || !b.slot || !b.slot.gameObject.activeInHierarchy))
        {
            Debug.Log("[Rules] gift layout FAIL: missing HUD or gift slots");
            return;
        }
        var blockers = new List<(string name, Rect rect)>();
        var issues = new List<string>();
        var corners = new Vector3[4];
        Rect ScreenRect(RectTransform rt)
        {
            var canvas = rt.GetComponentInParent<Canvas>();
            if (!canvas || !canvas.rootCanvas)
            {
                issues.Add(rt.name + " has no canvas");
                return default;
            }
            var root = canvas.rootCanvas;
            var cam = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            rt.GetWorldCorners(corners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(cam, corners[0]), max = min;
            foreach (var corner in corners)
            {
                Vector2 point = RectTransformUtility.WorldToScreenPoint(cam, corner);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
        void Block(string name, Transform t)
        {
            if (t is RectTransform rt && rt.gameObject.activeInHierarchy)
                blockers.Add((name, ScreenRect(rt)));
        }
        Block("level", hud.levelLabel.transform);
        Block("skill caption", hud.levelLabel.transform.parent.Find("Caption_Auto"));
        if (hud.hexedPlate) Block("hexed status", hud.hexedPlate.transform);
        Block("health bar", hud.healthLabel.transform.parent);
        Block("health number", hud.healthLabel.transform);
        Block("XP", hud.xpFill.transform);
        Block("flask", hud.flaskFill.transform.parent);
        Block("flask key", hud.flaskKey.transform.parent);
        Block("dodge key", hud.dodgeKey.transform.parent);
        if (hud.autoAimLabel) Block("auto-aim", hud.autoAimLabel.transform);
        if (hud.sigilName) Block("sigil label", hud.sigilName.transform);
        foreach (var pip in hud.flaskPips)
            if (pip && pip.isActiveAndEnabled) Block("flask pip", pip.transform);
        foreach (var slot in hud.slots)
        {
            if (!slot) continue;
            Block(slot.name, slot.transform);
            foreach (var pip in slot.levelPips)
                if (pip && pip.isActiveAndEnabled) Block(slot.name + " pip", pip.transform);
        }
        var gifts = markers.badges.Select(b => ScreenRect(b.slot)).ToArray();
        if (gifts[0].Overlaps(gifts[1])) issues.Add("gifts overlap each other");
        for (int i = 0; i < gifts.Length; i++)
        {
            var g = gifts[i];
            if (g.xMin < 0 || g.yMin < 0 || g.xMax > Screen.width || g.yMax > Screen.height) issues.Add($"gift {i + 1} offscreen");
            foreach (var b in blockers) if (g.Overlaps(b.rect)) issues.Add($"gift {i + 1} overlaps {b.name}");
        }
        string status = issues.Count == 0 ? "PASS" : "FAIL";
        Debug.Log($"[Rules] gift layout {status} {Screen.width}x{Screen.height}, gifts {gifts[0]} / {gifts[1]}, HUD " +
            string.Join(", ", blockers.Select(b => b.name + " " + b.rect)) + " " + string.Join(", ", issues));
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
        if (count > 0) lines.Add($"Skulls {count}/2: {SkullEffect(count)}");
    }

    internal static string SkullEffect(int count) => count == 1 ? "one more captain will join that battle." :
        "one more captain, and two elites at 5:15.";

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
            badge ??= markers.Make(i, tag.transform, false);
            badge.slot.anchoredPosition = new Vector2((i - (province.skulls-1)*.5f)*92f, -7f);
            badge.tip.title = province.skulls == 1 ? "One skull" : "Two skulls";
            badge.tip.body = province.skulls == 1 ? "One more captain will join that battle." :
                "One more captain will join that battle, and two elites will arrive at 5:15.";
            badge.slot.gameObject.SetActive(true);
            float progress = i == province.skulls - 1 ? drop : 1f;
            badge.back.gameObject.SetActive(progress > 0);
            badge.back.rectTransform.anchoredPosition = Vector2.up * (1f - progress * progress) * 92f;
        }
    }
}
