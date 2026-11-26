using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI (round 19): the small notice when the hero walks over a piece in battle (top right, 2.5 s, no pause):
/// its icon in the rarity rim, "Rimewatch Helm, Tempered", and its first line. The piece on the ground and its beam are
/// drawn by Core / VFX in the world, not by the UI.
public class GMPickupNotice : MonoBehaviour
{
    public GMItemTile tile;
    public TMP_Text nameLabel, lineLabel;
    public CanvasGroup group;
    public RectTransform body;
    public float seconds = 2.5f;
    float t = 99f;

    /// From GameEvents.GearFound (any GearView) through GMGear.Hook.
    public void ShowObject(object view, bool midBattle) { if (midBattle) Show(GMGear.Item(view)); }

    public void Show(GMGearItem g)
    {
        if (g == null) return;
        gameObject.SetActive(true);
        if (tile) tile.Set(g, false);
        if (nameLabel) { nameLabel.text = GMGear.FullName(g); nameLabel.color = g.rarity >= 2 ? new Color32(0xFF, 0xE6, 0xA8, 255) : (Color)GMUIStyle.Parchment; }
        if (lineLabel) lineLabel.text = g.firstOfType && g.typeLine.Length > 0 ? g.typeLine : g.firstLine.Length > 0 ? g.firstLine : g.lines.Count > 0 ? (g.lines[0].label + "  " + g.lines[0].now) : "";
        if (tile) tile.Set(g, false);
        Evaluate(0f);
    }

    void Update() { if (t < seconds + 0.5f) Evaluate(t + Time.unscaledDeltaTime); }

    /// t seconds after the pickup: slide in 0.2 s, hold, fade out over the last 0.4 s.
    public void Evaluate(float time)
    {
        t = time;
        float a = Mathf.Clamp01(t / 0.2f) * (1f - Mathf.Clamp01((t - (seconds - 0.4f)) / 0.4f));
        if (group) group.alpha = a;
        if (body) body.anchoredPosition = new Vector2(Mathf.Lerp(120f, 0f, Mathf.Clamp01(t / 0.2f)), body.anchoredPosition.y);
        if (t > seconds) gameObject.SetActive(false);
    }
}
