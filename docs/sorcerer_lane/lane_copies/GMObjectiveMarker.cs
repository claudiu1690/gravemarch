using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI: points at GameState.ObjectivePoint during a march. When the point is on screen a small marker
/// sits over it; when it is off screen (or behind the camera) the marker slides to the edge of a safe box that
/// stays clear of the HUD, and an arrow shows the way. Hidden while GameState.HasObjectivePoint is false.
public class GMObjectiveMarker : MonoBehaviour
{
    public RectTransform area;          // full-screen rect
    public RectTransform marker;        // the diamond with the site flag
    public RectTransform arrow;         // child of marker; orbits it when the point is off screen
    public GameObject caption;          // "SITE" under the marker when it is on screen
    public CanvasGroup group;
    // round 17: while a shrine is open the same marker points at it, with the shrine's icon and the word SHRINE
    public TMPro.TMP_Text captionLabel;
    public Image icon;
    public Sprite siteIcon, shrineIcon;
    // safe box in canvas units, measured in from each edge (the bottom keeps clear of the skill bar, the top of the objective plate)
    public float left = 200f, right = 200f, top = 700f, bottom = 640f;   // the top also clears the announcement banner
    Camera cam;
    Image markerBack;
    Color authoredBack;
    void Awake()
    {
        if (marker) markerBack = marker.Find("SPR_Background")?.GetComponent<Image>();
        if (markerBack) authoredBack = GMMenuStyle.InsetIron;
        var root = GetComponentInParent<GMUIRoot>();
        if (captionLabel && marker && root)
        {
            var style = new GMMenuStyle(root);
            var label = captionLabel.rectTransform;
            var seat = GMMenuStyle.Node(marker, "Objective readout", 0, 0, 270, 104);
            seat.anchorMin = seat.anchorMax = label.anchorMin;
            seat.pivot = Vector2.one * .5f;
            seat.anchoredPosition = label.anchoredPosition;
            style.Bar(seat, GMMenuStyle.IronTrim);
            label.SetParent(seat, false);
            GMBuildSheet.TL(label, 36, 12, 198, 80);
            style.Restyle(captionLabel, 48, GMMenuStyle.Parchment);
        }
    }
    // round 24 (owner note 3): in a March the pointer never sits on the field (it read as a mark over the enemies on the
    // road); the road bar's flag carries the arrow instead (GMBattleHud reads these two). Holds and shrines are unchanged.
    public static bool SiteOffscreen; public static Vector2 SiteDir = Vector2.up;
    static readonly bool OldPointer = System.Environment.GetCommandLineArgs().Contains("-oldsitepointer");   // the round-23 behaviour, for before/after shots

    void LateUpdate() { Refresh(); }

    public void Refresh()
    {
        bool guarded = GameState.ShrineActive && GMBattleHud.PurgeActive;
        bool holdShrine = guarded || (GameState.ShrineActive && Gravemarch.Core.BattleSky.IsHold);
        // Battle publishes the shrine position, then its general objective pass clears HasObjectivePoint.
        bool on = holdShrine || (GameState.HasObjectivePoint && !(GMGrounds.RoundsOn && GameState.BattleKind == "Hold"));   // round 32: The Rounds' own markers point at the main ground (one arrow per place)
        SiteOffscreen = false;
        if (group) group.alpha = on ? 1f : 0f;
        if (!on || !area || !marker) return;
        bool shrine = GameState.ShrineActive;
        if (markerBack) markerBack.color = holdShrine ? (Color)new Color32(0x32, 0x25, 0x42, 255) : authoredBack;
        if (holdShrine && !guarded && group)
        {
            float left = GameState.ShrineTimeLeft;
            float fading = Mathf.Clamp01(1f - left / 10f);
            float flicker = .5f + .5f * Mathf.Cos(left * Mathf.PI * 3f);
            group.alpha = 1f - fading * (.50f + .34f * flicker);
        }
        if (captionLabel) captionLabel.text = guarded ?
            Mathf.Max(0, GameState.ShrineNeed - GameState.ShrineKills) + " / " + GameState.ShrineNeed :
            holdShrine ? GameState.ShrineKills + " / " + GameState.ShrineNeed :
            shrine ? "SHRINE" : "SITE";
        if (icon && siteIcon && shrineIcon) icon.sprite = shrine ? shrineIcon : siteIcon;
        if (!cam) cam = Camera.main;
        Vector2 local; bool behind = false;
        if (cam)
        {
            Vector3 sp = cam.WorldToScreenPoint(GameState.ObjectivePoint + Vector3.up * 2.5f);
            if (sp.z < 0f) { behind = true; sp.x = Screen.width - sp.x; sp.y = Screen.height - sp.y; }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, sp, null, out local);
        }
        else local = new Vector2(GameState.ObjectivePoint.x, GameState.ObjectivePoint.y);   // no camera (UI harness): canvas coordinates

        var r = area.rect;
        float xmin = r.xMin + left, xmax = r.xMax - right, ymin = r.yMin + bottom, ymax = r.yMax - top;
        var c = new Vector2((xmin + xmax) * 0.5f, (ymin + ymax) * 0.5f);
        float hx = (xmax - xmin) * 0.5f, hy = (ymax - ymin) * 0.5f;
        Vector2 d = local - c;
        if (behind) d = d.sqrMagnitude > 1f ? d.normalized * 100000f : Vector2.down * 100000f;
        bool inside = !behind && Mathf.Abs(d.x) <= hx && Mathf.Abs(d.y) <= hy;
        if (GameState.BattleKind == "March" && !shrine && !OldPointer)
        {
            // Round 24: in a March Core's ObjectivePoint is never the site itself. It is the next road waypoint while
            // marching, the nearest ambusher in an ambush, and a living guardian at the site (BattleMarch.cs). A diamond
            // captioned SITE over any of those says something untrue, so in a March nothing is drawn on the field.
            // The road bar's flag carries the way instead, while marching (not in an ambush, not at the site,
            // where the guardians wear their own rank markers).
            if (group) group.alpha = 0f;
            if (!GMBattleHud.IsAmbush() && GameState.Objective01 < 0.999f) { SiteOffscreen = true; SiteDir = d.sqrMagnitude > 1f ? d.normalized : Vector2.up; }
            return;
        }
        if (!inside)
        {
            float k = Mathf.Min(hx / Mathf.Max(1f, Mathf.Abs(d.x)), hy / Mathf.Max(1f, Mathf.Abs(d.y)));
            local = c + d * k;
        }
        marker.anchoredPosition = local;
        if (arrow)
        {
            if (arrow.gameObject.activeSelf == inside) arrow.gameObject.SetActive(!inside);
            if (!inside)
            {
                var n = d.normalized;
                arrow.anchoredPosition = n * 105f;
                arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg);
            }
        }
        bool showCaption = inside || holdShrine;
        if (caption && caption.activeSelf != showCaption) caption.SetActive(showCaption);
    }
}
