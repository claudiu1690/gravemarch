using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// The same conquest ledger opens from a map counter or a Build Sheet medallion.
public class GMDomainLedger : MonoBehaviour
{
    Transform owner;
    TMP_Text fontSource;
    Button close;
    static readonly Color Ink = new Color32(0x21, 0x16, 0x10, 255);
    static readonly Color Lit = new Color32(0xFF, 0xF1, 0xD6, 255);
    static readonly Color Unlit = new Color32(0xCB, 0xAF, 0x89, 255);

    public static int Points(Domain d) =>
        GameState.DomainPoints != null && GameState.DomainPoints.TryGetValue(d, out int n) ? n : 0;

    public static bool On(Domain d, int rank) =>
        Points(d) >= rank || (GM.I && GM.I.campaign?.build.Dominion(d, rank) == true);

    public static string Marks(Domain d)
    {
        string Mark(int n) => On(d, n) ? $"<color=#FFF1CF><b>{n}</b></color>" : $"<color=#B99A77>{n}</color>";
        return $"{Mark(3)}   ·   {Mark(6)}   ·   {Mark(9)}";
    }

    public static Color Accent(Domain d) => d == Domain.Blood
        ? new Color32(0xD5, 0x8B, 0xA0, 255) : Color.Lerp(GMUIStyle.DomainColor(d), Lit, 0.18f);

    public static void Wire(RectTransform target, TMP_Text source, Domain d)
    {
        if (target.GetComponent<GMDomainLedgerLink>()) return;
        var hit = target.GetComponent<Image>() ?? target.gameObject.AddComponent<Image>();
        if (!hit.sprite) hit.color = Color.clear;
        hit.raycastTarget = true;
        var selectable = target.GetComponent<Selectable>() ?? target.gameObject.AddComponent<Selectable>();
        selectable.targetGraphic = hit;
        var link = target.gameObject.AddComponent<GMDomainLedgerLink>();
        link.domain = d; link.fontSource = source;
    }

    public static GMDomainLedger Open(Transform owner, TMP_Text source, Domain selected)
    {
        var canvas = owner.GetComponentInParent<Canvas>().rootCanvas;
        var existing = canvas.GetComponentInChildren<GMDomainLedger>();
        if (existing) return existing;
        var shade = Box(canvas.transform, "Domain bonuses", 0, 0, 1, 1, new Color(0.045f, 0.022f, 0.012f, 0.92f));
        var page = shade.gameObject.AddComponent<GMDomainLedger>();
        page.owner = owner; page.fontSource = source;
        var panel = Box(shade, "Ledger", .055f, .09f, .945f, .91f, Ink);
        page.Label(panel, "Domain bonuses", .025f, .87f, .68f, .985f, 66, Lit, true);
        var end = Box(panel, "Close", .83f, .90f, .975f, .97f, new Color32(95, 65, 44, 255));
        page.close = end.gameObject.AddComponent<Button>();
        page.close.targetGraphic = end.GetComponent<Image>();
        page.close.onClick.AddListener(() => Destroy(shade.gameObject));
        page.Label(end, "Close", .12f, .05f, .94f, .95f, 43, Lit, true);
        for (int i = 0; i < BuildData.Domains.Length; i++)
        {
            Domain d = BuildData.Domains[i];
            float top = .865f - i * .205f;
            var row = Box(panel, d.ToString(), .02f, top - .193f, .98f, top,
                d == selected ? new Color32(68, 47, 35, 255) : new Color32(48, 34, 26, 255));
            Box(row, "Domain colour", 0, .06f, .003f, .94f, Accent(d));
            page.Label(row, d.ToString(), .015f, .48f, .139f, .86f, 55, Accent(d), true);
            int points = Points(d);
            page.Label(row, points + (points == 1 ? " point" : " points"), .015f, .18f, .14f, .50f, 40, Lit);
            for (int j = 0; j < 3; j++)
            {
                int rank = (j + 1) * 3;
                var bonus = BuildData.Dominion(d, rank);
                float x = .15f + j * .283f;
                bool active = On(d, rank);
                page.Label(row, active ? $"On · {rank} points" : $"At {rank} {d} points",
                    x, .71f, x + .267f, .94f, 34, active ? Accent(d) : Unlit);
                page.Label(row, bonus.name, x, .46f, x + .267f, .74f, 45, active ? Lit : Unlit, true);
                page.Label(row, bonus.line, x, .025f, x + .267f, .47f, 36, active ? Lit : Unlit);
            }
        }
        page.close.Select();
        return page;
    }

    void LateUpdate() { if (!owner || !owner.gameObject.activeInHierarchy) Destroy(gameObject); }

    static RectTransform Rect(Transform parent, string title, float x, float y, float right, float top)
    {
        var rt = (RectTransform)new GameObject(title, typeof(RectTransform)).transform;
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(x, y); rt.anchorMax = new Vector2(right, top);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    static RectTransform Box(Transform parent, string title, float x, float y, float right, float top, Color color)
    {
        var rt = Rect(parent, title, x, y, right, top);
        rt.gameObject.AddComponent<Image>().color = color;
        return rt;
    }

    void Label(Transform parent, string value, float x, float y, float right, float top, float size, Color tint, bool bold = false)
    {
        var rt = Rect(parent, value, x, y, right, top);
        var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = fontSource.font; text.text = value; text.color = tint;
        text.fontSize = size; text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        text.enableAutoSizing = true; text.fontSizeMax = size; text.fontSizeMin = size * .84f;
        text.alignment = TextAlignmentOptions.MidlineLeft; text.raycastTarget = false;
    }
}

public class GMDomainLedgerLink : MonoBehaviour, IPointerClickHandler, ISubmitHandler
{
    public Domain domain;
    public TMP_Text fontSource;
    public void OnPointerClick(PointerEventData e)
    {
        if (e.button == PointerEventData.InputButton.Left) Show();
    }
    public void OnSubmit(BaseEventData e) => Show();
    void Show() => GMDomainLedger.Open(transform, fontSource, domain);
}
