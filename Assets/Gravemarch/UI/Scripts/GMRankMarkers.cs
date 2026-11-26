using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// Gravemarch UI (round 18, brief r18_enemies C; built by Core while no UI agent runs): rank icons over special enemies.
/// Screen space, fixed pixel size, never hidden behind bodies. Shape carries the rank (shield, diamond, skull, horned
/// skull), colour only supports it. Drawn as the canvas's first child: above the world, below damage numbers and the HUD.
/// Reads GameState.RankMarkers (Core fills it every frame) and GameState.SurgeActive / SurgeFrom (the surge edge arrow).
/// Sprites: Resources/Markers (white glyphs with a baked dark outline, from Synty InterfaceDarkFantasyHUD flat icons).
public class GMRankMarkers : MonoBehaviour
{
    public RectTransform area;
    // size at 1080p in pixels, by rank (1 captain, 2 elite, 3 Warden, 4 champion/lord); canvas units are 2x (3840 x 2160)
    static readonly float[] SizePx = { 0, 26, 30, 40, 44 };
    static readonly Color[] Tint = { Color.white, Hex(0xE6DFC8), Hex(0xB48CFF), Hex(0xF0C24A), Hex(0xE0442E) };
    static readonly string[] Glyph = { null, "marker_captain", "marker_elite", "marker_warden", "marker_champion" };
    const float Unit = 2f;              // canvas units per 1080p pixel
    const float EdgePad = 60f;          // canvas units from the screen edge for clamped markers
    const float SafeSide = 200f, SafeTop = 700f, SafeBottom = 780f;   // round 21: as GMObjectiveMarker's safe box

    class Slot { public RectTransform rt; public Image disc, glyph; public RectTransform arrow; public float alpha, born, scale; public int id, rank; public bool used; }
    readonly List<Slot> slots = new();
    readonly Dictionary<int, float> seenAt = new();
    readonly List<(Slot s, Vector2 p, float size)> placed = new();
    Sprite[] glyphs; Sprite disc, arrowSprite;
    Slot surge; Camera cam;

    readonly List<Vector3> groundSites = new List<Vector3>();
    const float GroundSiteMetres = 12f;
    bool AtGroundSite(Vector3 head)
    {
        foreach (var g in groundSites) { var d = head - g; d.y = 0f; if (d.sqrMagnitude < GroundSiteMetres * GroundSiteMetres) return true; }
        return false;
    }
    static Color Hex(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);

    static Sprite Load(string name)
    {
        var t = Resources.Load<Texture2D>("Markers/" + name);
        return t ? Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f) : null;
    }

    /// Adds the overlay under the UI root's canvas (once).
    public static GMRankMarkers Ensure(Canvas canvas)
    {
        if (!canvas) return null;
        var have = canvas.GetComponentInChildren<GMRankMarkers>(true); if (have) return have;
        var go = new GameObject("RankMarkers", typeof(RectTransform));
        var rt = (RectTransform)go.transform; rt.SetParent(canvas.transform, false); rt.SetAsFirstSibling();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        var m = go.AddComponent<GMRankMarkers>(); m.area = rt;
        return m;
    }

    void Awake()
    {
        if (!area) area = (RectTransform)transform;
        glyphs = new Sprite[5]; for (int i = 1; i < 5; i++) glyphs[i] = Load(Glyph[i]);
        disc = Load("marker_disc"); arrowSprite = Load("marker_arrow");
    }

    Slot Make()
    {
        var go = new GameObject("Marker", typeof(RectTransform)); var rt = (RectTransform)go.transform; rt.SetParent(area, false);
        var s = new Slot { rt = rt };
        s.disc = NewImage("Disc", rt, disc);
        s.glyph = NewImage("Glyph", rt, null);
        var a = NewImage("Arrow", rt, arrowSprite); s.arrow = a.rectTransform; a.gameObject.SetActive(false);
        slots.Add(s); return s;
    }

    static Image NewImage(string n, RectTransform parent, Sprite sp)
    {
        var go = new GameObject(n, typeof(RectTransform)); var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
        var im = go.AddComponent<Image>(); im.sprite = sp; im.raycastTarget = false; im.preserveAspect = true;
        return im;
    }

    void LateUpdate()
    {
        bool battle = GameState.Flow == FlowState.Battle || GameState.Flow == FlowState.LevelUp || GameState.Flow == FlowState.Paused;
        foreach (var s in slots) s.used = false;
        if (!cam || !cam.isActiveAndEnabled) cam = Camera.main;
        placed.Clear();
        float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
        var r = area.rect;
        // round 32 (The Rounds): the sites the ground markers own: every lit ground, and the Reliquary's camp while it is
        // still unlit (it stands from 0:00 but is not shown until it lights). Foes standing there get no edge arrow of
        // their own, so one place never has two arrows, and no early arrow leads to the Reliquary.
        groundSites.Clear();
        if (battle && GMGrounds.RoundsOn)
        {
            bool reliqLit = false;
            foreach (var g in GMGrounds.Lit()) { groundSites.Add(g.pos); if (g.kind == "reliquary") reliqLit = true; }
            if (!reliqLit && GameState.Places != null) foreach (var pl in GameState.Places) if (pl != null && pl.kind == "reliquary") groundSites.Add(pl.pos);
        }
        if (battle && cam)
        {
            // higher ranks first, so they win the stacking
            var list = GameState.RankMarkers; list.Sort((a, b) => b.rank.CompareTo(a.rank));
            foreach (var m in list)
            {
                if (m.rank < 1 || m.rank > 4) continue;
                Slot s = slots.Find(x => !x.used && x.id == m.id) ?? slots.Find(x => !x.used && x.alpha <= 0.001f) ?? Make();
                if (s.id != m.id) { s.id = m.id; s.alpha = 0f; }
                s.used = true; s.rank = m.rank;
                if (!seenAt.ContainsKey(m.id)) seenAt[m.id] = now;
                float size = SizePx[m.rank] * Unit;
                Vector3 sp = cam.WorldToScreenPoint(m.head);
                bool behind = sp.z < 0f; if (behind) { sp.x = Screen.width - sp.x; sp.y = Screen.height - sp.y; }
                RectTransformUtility.ScreenPointToLocalPointInRectangle(area, sp, null, out var local);
                bool onScreen = !behind && local.x > r.xMin && local.x < r.xMax && local.y > r.yMin && local.y < r.yMax;
                // round 21 (owner: "an arrow needs to appear to point towards it if it's not in view"): elites too, at full strength
                bool clampKind = m.rank >= 2 && !AtGroundSite(m.head);   // round 32: a ground's own marker points there already
                float want = onScreen ? 1f : clampKind ? 1f : 0f;
                s.alpha = Application.isPlaying ? Mathf.MoveTowards(s.alpha, want, dt / 0.2f) : want;   // the editor harness has no frames
                Vector2 p = local; bool clamped = false;
                if (!onScreen && clampKind)
                {
                    var c = r.center; Vector2 d = local - c; if (behind || d.sqrMagnitude < 1f) d = d.sqrMagnitude > 1f ? d.normalized * 1e5f : Vector2.down * 1e5f;
                    // round 21: off-screen markers are larger and held inside the same safe box as the objective pointer,
                    // so they never hide under the province plate (top left) or the War Belt (bottom)
                    size *= 1.6f;
                    float xmin = r.xMin + SafeSide, xmax = r.xMax - SafeSide, ymin = r.yMin + SafeBottom, ymax = r.yMax - SafeTop;
                    c = new Vector2((xmin + xmax) * 0.5f, (ymin + ymax) * 0.5f); d = local - c; if (behind || d.sqrMagnitude < 1f) d = d.sqrMagnitude > 1f ? d.normalized * 1e5f : Vector2.down * 1e5f;
                    float hx = (xmax - xmin) * 0.5f, hy = (ymax - ymin) * 0.5f;
                    float k = Mathf.Min(hx / Mathf.Max(1f, Mathf.Abs(d.x)), hy / Mathf.Max(1f, Mathf.Abs(d.y)));
                    p = c + d * k; clamped = true;
                    var n = d.normalized; s.arrow.anchoredPosition = n * (size * 0.78f); s.arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg);
                    s.arrow.sizeDelta = Vector2.one * size * 0.62f; s.arrow.GetComponent<Image>().color = Tint[m.rank];
                }
                if (s.arrow.gameObject.activeSelf != clamped) s.arrow.gameObject.SetActive(clamped);
                // two markers closer than 24 px stack upward (the higher rank was placed first and keeps its spot)
                if (!clamped)
                    for (int guard = 0; guard < 6; guard++)
                    {
                        bool hit = false;
                        foreach (var q in placed) if ((q.p - p).magnitude < 24f * Unit && Mathf.Abs(q.p.y - p.y) < (q.size + size) * 0.5f) { p.y = q.p.y + (q.size + size) * 0.5f + 2f; hit = true; }
                        if (!hit) break;
                    }
                placed.Add((s, p, size));
                float grow = Application.isPlaying ? Mathf.Clamp01((now - seenAt[m.id]) / 0.2f) : 1f;
                s.rt.anchoredPosition = p; s.rt.sizeDelta = Vector2.one * size;
                s.rt.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, 1f - (1f - grow) * (1f - grow));
                s.disc.rectTransform.sizeDelta = Vector2.one * size; s.glyph.rectTransform.sizeDelta = Vector2.one * size * 0.78f;
                s.glyph.sprite = glyphs[m.rank]; var col = Tint[m.rank]; col.a = s.alpha; s.glyph.color = col;
                s.disc.color = new Color(1f, 1f, 1f, s.alpha);
            }
        }
        foreach (var s in slots)
        {
            bool show = s.used && s.alpha > 0.001f;
            if (s.rt.gameObject.activeSelf != show) s.rt.gameObject.SetActive(show);
            if (!s.used) { s.alpha = 0f; s.id = 0; }
        }
        if (seenAt.Count > 64) seenAt.Clear();
        Surge(battle, r);
        Bearer(battle, r);
    }

    /// Round 30: the banner-bearer, in grave green: over his head on screen, held at the screen edge with an arrow off it.
    Slot bearer; static readonly Color Grave = new Color32(0x8F, 0xC4, 0x6A, 255);
    void Bearer(bool battle, Rect r)
    {
        bool on = battle && cam && GMArena.BearerAlive;
        if (bearer == null) { if (!on) return; bearer = Make(); slots.Remove(bearer); }
        bearer.rt.gameObject.SetActive(on);
        if (!on) return;
        Vector3 sp = cam.WorldToScreenPoint(GMArena.BearerPos + Vector3.up * 3.2f);
        bool behind = sp.z < 0f; if (behind) { sp.x = Screen.width - sp.x; sp.y = Screen.height - sp.y; }
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, sp, null, out var local);
        bool onScreen = !behind && local.x > r.xMin && local.x < r.xMax && local.y > r.yMin && local.y < r.yMax;
        float size = 50f * Unit; Vector2 p = local;   // the bearer is the target: a size up from the Warden's mark
        if (!onScreen)
        {
            size *= 1.6f;
            float xmin = r.xMin + SafeSide, xmax = r.xMax - SafeSide, ymin = r.yMin + SafeBottom, ymax = r.yMax - SafeTop;
            var c = new Vector2((xmin + xmax) * 0.5f, (ymin + ymax) * 0.5f); var d = local - c; if (behind || d.sqrMagnitude < 1f) d = d.sqrMagnitude > 1f ? d.normalized * 1e5f : Vector2.down * 1e5f;
            float k = Mathf.Min((xmax - xmin) * 0.5f / Mathf.Max(1f, Mathf.Abs(d.x)), (ymax - ymin) * 0.5f / Mathf.Max(1f, Mathf.Abs(d.y)));
            p = c + d * k;
            var n = d.normalized; bearer.arrow.anchoredPosition = n * (size * 0.78f); bearer.arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg);
            bearer.arrow.sizeDelta = Vector2.one * size * 0.62f; bearer.arrow.GetComponent<Image>().color = Grave;
        }
        if (bearer.arrow.gameObject.activeSelf == onScreen) bearer.arrow.gameObject.SetActive(!onScreen);
        bearer.rt.anchoredPosition = p; bearer.rt.sizeDelta = Vector2.one * size; bearer.rt.localScale = Vector3.one;
        bearer.disc.rectTransform.sizeDelta = Vector2.one * size; bearer.glyph.rectTransform.sizeDelta = Vector2.one * size * 0.78f;
        bearer.disc.color = Color.white; bearer.glyph.sprite = glyphs[1]; bearer.glyph.color = Grave;
    }

    /// The surge's edge: an ember arrow at the screen edge pointing at where it comes from, while it lasts.
    void Surge(bool battle, Rect r)
    {
        bool on = battle && cam && GameState.SurgeActive;
        if (surge == null) { if (!on) return; surge = Make(); slots.Remove(surge); surge.disc.gameObject.SetActive(false); surge.glyph.gameObject.SetActive(false); }
        surge.rt.gameObject.SetActive(on);
        if (!on) return;
        Vector3 sp = cam.WorldToScreenPoint(GameState.SurgeFrom);
        bool behind = sp.z < 0f; if (behind) { sp.x = Screen.width - sp.x; sp.y = Screen.height - sp.y; }
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, sp, null, out var local);
        Vector2 c = r.center, d = local - c; if (d.sqrMagnitude < 1f) d = Vector2.down;
        float hx = r.width * 0.5f - 140f, hy = r.height * 0.5f - 140f;
        float k = Mathf.Min(1f, Mathf.Min(hx / Mathf.Max(1f, Mathf.Abs(d.x)), hy / Mathf.Max(1f, Mathf.Abs(d.y))));
        surge.rt.anchoredPosition = c + d * k; surge.rt.sizeDelta = Vector2.one * 120f; surge.rt.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.unscaledTime * 8f));
        var n = d.normalized; surge.arrow.gameObject.SetActive(true); surge.arrow.anchoredPosition = Vector2.zero;
        surge.arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg); surge.arrow.sizeDelta = Vector2.one * 110f;
        surge.arrow.GetComponent<Image>().color = new Color(0.94f, 0.45f, 0.18f, 0.95f);
    }
}
