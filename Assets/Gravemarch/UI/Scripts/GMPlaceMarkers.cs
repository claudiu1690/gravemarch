using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// Floating text for battlefield effects such as the Regent ward.
public class GMPlaceMarkers : MonoBehaviour
{
    public RectTransform area;
    public Sprite disc, arrow, urn, shrine, reliquary, altar, rimSprite;
    public Sprite captain, warden, gate;   // round 31: The Rounds (GMGrounds)
    public Image ring, ringBack; public RectTransform ringRoot; public TMP_Text ringLabel;
    public TMP_FontAsset font; public Material fontMaterial;

    class Float { public TextMeshProUGUI t; public Vector3 pos; public float born; public bool live; }
    readonly List<Float> floats = new List<Float>();
    Camera cam;
    /// Harness only: a camera to use when there is no Camera.main, and time for the floating lines.
    public Camera camOverride; public float harnessTime = -1f;

    void OnEnable()
    {
        GameEvents.PlaceEvent += OnPlaceEvent;
    }
    void OnDisable()
    {
        GameEvents.PlaceEvent -= OnPlaceEvent;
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
        f.t.color = kind == "warded" ? new Color32(0xA8, 0xE8, 0xB8, 255) : (Color)new Color32(0xF1, 0xE3, 0xC2, 255);
        f.t.fontSize = kind == "warded" ? 56 : 46;   // round 27: "Warded" reads at a glance over the crowd
        f.t.gameObject.SetActive(true);
    }

    void LateUpdate() { Tick(); }

    public void Tick()
    {
        if (!area) return;
        bool battle = GameState.Flow == FlowState.Battle;
        if (camOverride) cam = camOverride; else if (!cam || !cam.isActiveAndEnabled) cam = Camera.main;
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

    void Project(Vector3 world, out Vector2 local, out bool behind)
    {
        Vector3 sp = cam.WorldToScreenPoint(world);
        behind = sp.z < 0f; if (behind) { sp.x = cam.pixelWidth - sp.x; sp.y = cam.pixelHeight - sp.y; }
        // the canvas may be overlay (in game) or camera (harness): map from the camera's pixels to the area's rect
        var r = area.rect;
        local = new Vector2(r.xMin + sp.x / cam.pixelWidth * r.width, r.yMin + sp.y / cam.pixelHeight * r.height);
    }

}
