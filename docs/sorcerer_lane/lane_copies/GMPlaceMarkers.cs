using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI (round 21, Core C's places: docs/core_c_state_r21.md section 3): the places on the field.
/// - Every GameState.Places entry with `edge` true gets a marker: off screen it is held at the screen edge (inside the same
///   safe box as the rank markers and the objective pointer) with an arrow, its name and the distance ("Reliquary 34 m");
///   on screen it sits over the place, small, without the arrow. A shrine that is still "dark" is dimmed.
/// - The altar's progress ring while the hero stands on it (GameState.AltarStanding, Altar01), over the altar.
/// - GameEvents.PlaceEvent: a short floating line where it happened ("+40 XP", "+1 flask", "+2 Grave-iron").
/// Drawn under the HUD clusters (first sibling after the rank markers); all on unscaled time.
public class GMPlaceMarkers : MonoBehaviour
{
    public RectTransform area;
    public Sprite disc, arrow, urn, shrine, reliquary, altar, rimSprite;
    public Sprite captain, warden, gate;   // round 31: The Rounds (GMGrounds)
    static readonly Color GroundGold = new Color32(0xFF, 0xE0, 0x8A, 255);   // pale gold, as the lit ground (never red, magenta or grave green)
    public Image ring, ringBack; public RectTransform ringRoot; public TMP_Text ringLabel;
    public TMP_FontAsset font; public Material fontMaterial;
    const float SafeSide = 200f, SafeTop = 700f, SafeBottom = 780f;
    static readonly Color Gold = new Color32(0xF2, 0xC2, 0x5A, 255);

    class Mark { public RectTransform rt, caption; public Image disc, rim, icon; public RectTransform arrow; public TextMeshProUGUI label; public bool used; public int id; }
    class Float { public TextMeshProUGUI t; public Vector3 pos; public float born; public bool live; }
    readonly List<Mark> marks = new List<Mark>();
    readonly List<Float> floats = new List<Float>();
    Camera cam;
    GMMenuStyle menu;
    GMBannerView banner;
    /// Harness only: a camera to use when there is no Camera.main, and time for the floating lines.
    public Camera camOverride; public float harnessTime = -1f;

    void OnEnable()
    {
        var root = GetComponentInParent<GMUIRoot>();
        banner = root ? root.banner : null;
        if (Application.isPlaying && root) menu = new GMMenuStyle(root);
        GameEvents.PlaceEvent += OnPlaceEvent;
        GameEvents.CaptainCall += CaptainCall;
    }
    void OnDisable()
    {
        GameEvents.PlaceEvent -= OnPlaceEvent;
        GameEvents.CaptainCall -= CaptainCall;
    }

    static void CaptainCall(Vector3 where, int count)
    {
        if (GMBattleHud.PurgeActive)
            Gravemarch.FX.GMFxSwing.MaceShock(Gravemarch.FX.Finish.Ancient, GroundGold, where, 4f);
    }

    void OnPlaceEvent(string kind, Vector3 pos, string text) { Spawn(kind, pos, text); }

    float Now { get { return harnessTime >= 0f ? harnessTime : Time.unscaledTime; } }

    public void Spawn(string kind, Vector3 pos, string text)
    {
        // round 27: one "Warded" at a time (several warded bodies hit together would stack into one garbled line)
        if (kind == "warded") foreach (var x in floats) if (x.live && x.t && x.t.text == text && Now - x.born < 0.9f) return;
        if (string.IsNullOrEmpty(text)) return;
        Float f = floats.Find(x => !x.live);
        if (f == null)
        {
            if (floats.Count >= 10) { f = floats[0]; foreach (var x in floats) if (x.born < f.born) f = x; }
            else
            {
                var go = new GameObject("PlaceEvent", typeof(RectTransform)); go.transform.SetParent(area, false);
                var t = go.AddComponent<TextMeshProUGUI>(); t.font = font; if (fontMaterial) t.fontSharedMaterial = fontMaterial;
                t.fontSize = 46; t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.NoWrap; t.raycastTarget = false;
                ((RectTransform)go.transform).sizeDelta = new Vector2(700, 70);
                f = new Float { t = t }; floats.Add(f);
            }
        }
        f.t.text = text; f.pos = pos; f.born = Now; f.live = true;
        f.t.color = kind == "reaping" || text.Contains("Grave-iron") ? Gold : kind == "guard" ? new Color32(0xFF, 0x6A, 0x5A, 255) : kind == "warded" ? new Color32(0xA8, 0xE8, 0xB8, 255) : (Color)new Color32(0xF1, 0xE3, 0xC2, 255);
        f.t.fontSize = kind == "warded" ? 56 : 46;   // round 27: "Warded" reads at a glance over the crowd
        f.t.gameObject.SetActive(true);
    }

    void LateUpdate() { Tick(); }

    public void Tick()
    {
        if (!area) return;
        bool battle = GameState.Flow == FlowState.Battle;
        if (camOverride) cam = camOverride; else if (!cam || !cam.isActiveAndEnabled) cam = Camera.main;
        foreach (var m in marks) m.used = false;
        var r = area.rect;
        bool rounds = battle && GMGrounds.RoundsOn;
        if (rounds && cam) TickGrounds(r);
        if (battle && cam && GameState.Places != null)
            foreach (var p in GameState.Places)
            {
                if (p == null || !p.edge) continue;
                // The objective diamond owns the active Hold shrine, including its off-screen arrow.
                if (p.kind == "shrine" && GameState.ShrineActive &&
                    (GMBattleHud.PurgeActive ? (p.pos - GameState.ObjectivePoint).sqrMagnitude < 1f : Gravemarch.Core.BattleSky.IsHold)) continue;
                if (rounds && p.kind != "urn") continue;   // round 31: shrines, the Reliquary and the altar are grounds now
                if (p.kind == "altar" && GameState.AltarStanding) continue;   // the ring shows instead
                DrawPlace(r, p.id, p.pos, Icon(p.kind), Tint(p.kind), string.IsNullOrEmpty(p.label) ? Word(p.kind) : p.label,
                    p.metres, p.kind == "shrine" && p.state == "dark", false);
            }
        if (battle && cam && GMBattleHud.PurgeActive && GameState.LastPacks is { Count: > 0 } packs)
        {
            if (!packIcon) packIcon = Gravemarch.Core.Library.Icon("dead");
            for (int i = 0; i < packs.Count; i++)
                DrawPlace(r, int.MinValue + i, packs[i], packIcon, GroundGold, "", 0, false, true);
        }
        foreach (var m in marks) if (m.rt.gameObject.activeSelf != m.used) m.rt.gameObject.SetActive(m.used);

        // the altar's ring
        bool standing = battle && cam && GameState.AltarStanding;
        if (ringRoot)
        {
            if (ringRoot.gameObject.activeSelf != standing) ringRoot.gameObject.SetActive(standing);
            if (standing)
            {
                PlaceView alt = null; if (GameState.Places != null) foreach (var p in GameState.Places) if (p != null && p.kind == "altar") { alt = p; break; }
                Vector2 local; bool behind;
                if (alt != null) { Project(alt.pos + Vector3.up * 2.4f, out local, out behind); ringRoot.anchoredPosition = local; }
                if (ring) ring.fillAmount = Mathf.Clamp01(GameState.Altar01);
                if (ringLabel) ringLabel.text = "Stand by the altar";   // round 33 (Core A, owner note 4): the altar is solid now; you stand by it
            }
        }

        // floating lines: rise 90 units and fade over 1.6 s
        foreach (var f in floats)
        {
            if (!f.live) continue;
            float age = Now - f.born;
            if (age > 1.6f || !cam || !battle) { f.live = false; f.t.gameObject.SetActive(false); continue; }
            Vector2 local; bool behind; Project(f.pos + Vector3.up * 2f, out local, out behind);
            var at = local + Vector2.up * (90f * Mathf.Clamp01(age / 1.6f));
            // round 27: never up under the boss bar / top HUD band (the Regent's dais sits at the top of the view)
            float top = area.rect.yMax - (GameState.Boss01 >= 0f ? 580f : 300f);   // with a boss bar: below the boss bar and the objective plate's row
            if (at.y > top) at.y = top;
            ((RectTransform)f.t.transform).anchoredPosition = at;
            var c = f.t.color; c.a = age < 1.0f ? 1f : 1f - (age - 1.0f) / 0.6f; f.t.color = c;
        }
    }

    Sprite packIcon;

    void DrawPlace(Rect r, int id, Vector3 world, Sprite icon, Color tint, string name, float metres, bool dark, bool pack)
    {
        Vector2 local; bool behind;
        Project(world + Vector3.up * 1.5f, out local, out behind);
        bool onScreen = !behind && local.x > r.xMin + 40 && local.x < r.xMax - 40 && local.y > r.yMin + 40 && local.y < r.yMax - 40;
        if (pack && onScreen) return;
        var m = marks.Find(x => !x.used && x.id == id) ?? marks.Find(x => !x.used) ?? Make();
        m.used = true; m.id = id;
        float size = pack ? 72f : onScreen ? 96f : 132f;
        Vector2 pos = local; bool clamped = false; Vector2 dir = Vector2.zero;
        if (!onScreen)
        {
            float xmin = r.xMin + SafeSide, xmax = r.xMax - SafeSide, ymin = r.yMin + SafeBottom, ymax = r.yMax - SafeTop;
            var c = new Vector2((xmin + xmax) * 0.5f, (ymin + ymax) * 0.5f); var d = local - c;
            if (behind || d.sqrMagnitude < 1f) d = d.sqrMagnitude > 1f ? d.normalized * 1e5f : Vector2.down * 1e5f;
            float k = Mathf.Min((xmax - xmin) * 0.5f / Mathf.Max(1f, Mathf.Abs(d.x)), (ymax - ymin) * 0.5f / Mathf.Max(1f, Mathf.Abs(d.y)));
            pos = c + d * k; clamped = true; dir = d.normalized;
        }
        float a = dark ? 0.5f : 1f;
        m.rt.anchoredPosition = pos; m.rt.sizeDelta = Vector2.one * size;
        m.disc.color = new Color(0.1f, 0.063f, 0.03f, 0.9f * a);
        if (m.rim) m.rim.color = new Color(tint.r, tint.g, tint.b, a);
        m.icon.sprite = icon; m.icon.color = new Color(tint.r, tint.g, tint.b, a);
        m.arrow.gameObject.SetActive(clamped);
        if (clamped)
        {
            m.arrow.anchoredPosition = dir * size * 0.82f; m.arrow.sizeDelta = Vector2.one * size * 0.6f;
            m.arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            m.arrow.GetComponent<Image>().color = new Color(tint.r, tint.g, tint.b, a);
        }
        // the name and the distance under it, on screen or off
        PlaceCaption(m, pack ? "" : name + (clamped ? "  " + Mathf.RoundToInt(metres) + " m" : ""), pos, size, a);
    }

    /// Round 31 (spec section 5): every lit ground gets a marker with its kind and metres ("Shrine, 31 m"), on screen
    /// over the ground and off screen at the edge with an arrow. The main ground's is large with its icon; others small.
    void TickGrounds(Rect r)
    {
        int n = 0;
        foreach (var g in GMGrounds.Lit())
        {
            if (GameState.ShrineActive && Gravemarch.Core.BattleSky.IsHold && g.kind != null &&
                g.kind.StartsWith("shrine") && (g.pos - GameState.ObjectivePoint).sqrMagnitude < 1f) continue;
            Vector2 local; bool behind;
            Project(g.pos + Vector3.up * 2f, out local, out behind);
            bool onScreen = !behind && local.x > r.xMin + 40 && local.x < r.xMax - 40 && local.y > r.yMin + 40 && local.y < r.yMax - 40;
            var m = marks.Find(x => !x.used && x.id == -100 - n) ?? marks.Find(x => !x.used) ?? Make();
            m.used = true; m.id = -100 - n; n++;
            float size = g.main ? (onScreen ? 120f : 160f) : (onScreen ? 72f : 96f);
            Vector2 pos = local; bool clamped = false; Vector2 dir = Vector2.zero;
            if (!onScreen)
            {
                float xmin = r.xMin + SafeSide, xmax = r.xMax - SafeSide, ymin = r.yMin + SafeBottom, ymax = r.yMax - SafeTop;
                var c = new Vector2((xmin + xmax) * 0.5f, (ymin + ymax) * 0.5f); var d = local - c;
                if (behind || d.sqrMagnitude < 1f) d = d.sqrMagnitude > 1f ? d.normalized * 1e5f : Vector2.down * 1e5f;
                float k = Mathf.Min((xmax - xmin) * 0.5f / Mathf.Max(1f, Mathf.Abs(d.x)), (ymax - ymin) * 0.5f / Mathf.Max(1f, Mathf.Abs(d.y)));
                pos = c + d * k; clamped = true; dir = d.normalized;
            }
            float a = g.main ? 1f : 0.8f;
            var tint = GroundGold;
            m.rt.anchoredPosition = pos; m.rt.sizeDelta = Vector2.one * size;
            m.rt.SetAsLastSibling();
            m.disc.color = new Color(0.1f, 0.063f, 0.03f, 0.92f);
            if (m.rim) m.rim.color = new Color(tint.r, tint.g, tint.b, a);
            m.icon.sprite = GroundIcon(g.kind); m.icon.color = new Color(tint.r, tint.g, tint.b, a);
            m.icon.enabled = true;
            m.arrow.gameObject.SetActive(clamped);
            if (clamped)
            {
                m.arrow.anchoredPosition = dir * size * 0.82f; m.arrow.sizeDelta = Vector2.one * size * 0.6f;
                m.arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                m.arrow.GetComponent<Image>().color = new Color(tint.r, tint.g, tint.b, a);
            }
            PlaceCaption(m, GMGrounds.MarkerText(g), pos, size, g.main ? 1f : .9f);
        }
    }

    Sprite GroundIcon(string kind)
    {
        var k = (kind ?? "").ToLowerInvariant();
        if (k.StartsWith("shrine")) return shrine;
        switch (k) { case "captain": return captain ? captain : shrine; case "warden": return warden ? warden : shrine; case "gate": return gate ? gate : shrine; case "reliquary": return reliquary; default: return altar; }
    }

    void Project(Vector3 world, out Vector2 local, out bool behind)
    {
        Vector3 sp = cam.WorldToScreenPoint(world);
        behind = sp.z < 0f; if (behind) { sp.x = cam.pixelWidth - sp.x; sp.y = cam.pixelHeight - sp.y; }
        // the canvas may be overlay (in game) or camera (harness): map from the camera's pixels to the area's rect
        var r = area.rect;
        local = new Vector2(r.xMin + sp.x / cam.pixelWidth * r.width, r.yMin + sp.y / cam.pixelHeight * r.height);
    }

    Mark Make()
    {
        var go = new GameObject("Place", typeof(RectTransform)); var rt = (RectTransform)go.transform; rt.SetParent(area, false);
        var m = new Mark { rt = rt };
        m.disc = Img("Disc", rt, disc); m.disc.rectTransform.anchorMin = Vector2.zero; m.disc.rectTransform.anchorMax = Vector2.one; m.disc.rectTransform.offsetMin = m.disc.rectTransform.offsetMax = Vector2.zero;
        m.rim = Img("Rim", rt, rimSprite); m.rim.rectTransform.anchorMin = Vector2.zero; m.rim.rectTransform.anchorMax = Vector2.one; m.rim.rectTransform.offsetMin = new Vector2(-6, -6); m.rim.rectTransform.offsetMax = new Vector2(6, 6);
        m.icon = Img("Icon", rt, null); m.icon.rectTransform.anchorMin = new Vector2(0.2f, 0.2f); m.icon.rectTransform.anchorMax = new Vector2(0.8f, 0.8f); m.icon.rectTransform.offsetMin = m.icon.rectTransform.offsetMax = Vector2.zero;
        m.arrow = Img("Arrow", rt, arrow).rectTransform;
        m.caption = GMMenuStyle.Node(rt, "Place readout", 0, 0, 480, 96);
        m.caption.anchorMin = m.caption.anchorMax = m.caption.pivot = Vector2.one * .5f;
        var lt = new GameObject("Label", typeof(RectTransform)); lt.transform.SetParent(m.caption, false);
        m.label = lt.AddComponent<TextMeshProUGUI>(); m.label.font = font; if (fontMaterial) m.label.fontSharedMaterial = fontMaterial;
        m.label.fontSize = 48; m.label.alignment = TextAlignmentOptions.Center; m.label.textWrappingMode = TextWrappingModes.NoWrap; m.label.raycastTarget = false;
        menu?.Restyle(m.label, 48, GMMenuStyle.Parchment);
        m.label.textWrappingMode = TextWrappingModes.NoWrap;
        GMMenuStyle.Stretch(m.label.rectTransform);
        m.label.rectTransform.offsetMin = new Vector2(38, 6);
        m.label.rectTransform.offsetMax = new Vector2(-38, -6);
        marks.Add(m);
        return m;
    }

    void PlaceCaption(Mark mark, string text, Vector2 iconPosition, float size, float opacity)
    {
        mark.label.text = text;
        bool openingNotice = banner && banner.isActiveAndEnabled && banner.group && banner.group.alpha > .001f &&
            banner.title && banner.title.isActiveAndEnabled &&
            string.Equals(banner.title.text, GameState.ProvinceName, System.StringComparison.OrdinalIgnoreCase);
        bool show = !string.IsNullOrEmpty(text) && !openingNotice;
        mark.caption.gameObject.SetActive(show);
        if (!show) return;
        float width = Mathf.Ceil(mark.label.GetPreferredValues().x) + 82;
        mark.caption.sizeDelta = new Vector2(width, 116);
        var r = area.rect;
        float x = Mathf.Clamp(iconPosition.x, r.xMin + width / 2 + 32, r.xMax - width / 2 - 32);
        float y = Mathf.Clamp(iconPosition.y - size / 2 - 32, r.yMin + 72, r.yMax - 72);
        mark.caption.anchoredPosition = new Vector2(x, y) - iconPosition;
        mark.label.color = GMMenuStyle.WithAlpha(GMMenuStyle.Parchment, opacity);
    }

    static Image Img(string n, RectTransform parent, Sprite s)
    {
        var go = new GameObject(n, typeof(RectTransform)); go.transform.SetParent(parent, false);
        var im = go.AddComponent<Image>(); im.sprite = s; im.preserveAspect = true; im.raycastTarget = false;
        return im;
    }

    Sprite Icon(string kind) { return kind == "urn" ? urn : kind == "shrine" ? shrine : kind == "reliquary" ? reliquary : altar; }
    static string Word(string kind) { return kind == "urn" ? "Urn" : kind == "shrine" ? "Shrine" : kind == "reliquary" ? "Reliquary" : "Altar"; }

    static Color Tint(string kind)
    {
        switch (kind)
        {
            case "urn": return new Color32(0xC8, 0xB8, 0x98, 255);
            case "shrine": return new Color32(0x9A, 0xE8, 0xFF, 255);
            case "reliquary": return new Color32(0xF2, 0xC2, 0x5A, 255);
            default: return new Color32(0xFF, 0xE0, 0x8A, 255);   // the altar: pale gold (round 31, lead: red is for elites and bosses)
        }
    }
}
