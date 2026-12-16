using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// The map's legacy bonus ledger uses the menu button art and the archived sheet's backdrop.
public class GMDomainLedger : MonoBehaviour
{
    public static GMDomainLedger Current { get; private set; }
    Selectable opener;
    static readonly Color Parchment = new Color32(255, 241, 214, 255);
    static readonly Color Bronze = new Color32(204, 165, 110, 255);

    public static int Points(Domain d) =>
        GameState.DomainPoints != null && GameState.DomainPoints.TryGetValue(d, out int n) ? n : 0;

    public static bool On(Domain d, int rank) =>
        Points(d) >= rank || (GM.I && GM.I.campaign?.build.Dominion(d, rank) == true);

    public static Color Accent(Domain d) => GMUIStyle.DomainColor(d);

    internal static RectTransform Rect(Transform parent, string name, float x = 0, float y = 0, float right = 1, float top = 1)
    {
        var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rt.SetParent(parent, false);
        rt.gameObject.layer = parent.gameObject.layer;
        rt.anchorMin = new Vector2(x, y); rt.anchorMax = new Vector2(right, top);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    internal static Image Paint(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color; image.raycastTarget = false;
        return image;
    }

    internal static TMP_Text Label(RectTransform rect, TMP_FontAsset font, float size, Color tint, string value)
    {
        var t = rect.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font; t.text = value; t.color = tint; t.fontSize = size;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.alignment = TextAlignmentOptions.MidlineLeft; t.raycastTarget = false;
        return t;
    }

    // Fixed-size controls use the same sliced plates as the Options button, at the requested hit size.
    internal static Button MenuButton(Transform parent, string caption, TMP_FontAsset font)
    {
        var rt = Rect(parent, caption);
        var root = parent.GetComponentInParent<GMUIRoot>(true);
        var menu = (root.pause && root.pause.options ? root.pause.options : root.title.options).transform;
        Image Plate(string name)
        {
            var source = menu.Find("Content/" + name).GetComponent<Image>();
            var plate = Paint(Rect(rt, name), source.color);
            plate.sprite = source.sprite; plate.type = source.type;
            plate.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
            plate.rectTransform.offsetMin = new Vector2(-12, -10);
            plate.rectTransform.offsetMax = new Vector2(12, 10);
            return plate;
        }
        var hit = Paint(rt, Color.clear); hit.raycastTarget = true;
        Plate("SPR_Background");
        var frame = Plate("SPR_Frame");
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = frame;
        var colors = button.colors;
        colors.normalColor = Bronze; colors.highlightedColor = colors.selectedColor = Parchment;
        colors.pressedColor = new Color32(177, 128, 68, 255); button.colors = colors;
        Label(Rect(rt, "Label"), font, 44, Parchment, caption).alignment = TextAlignmentOptions.Center;
        return button;
    }

    public static Button SectionButton(Transform parent, TMP_FontAsset font, float x, float y, float w, float h)
    {
        var button = MenuButton(parent, "Domain bonuses", font);
        GMBuildSheet.TL((RectTransform)button.transform, x, y, w, h);
        button.onClick.AddListener(() => Open(button));
        return button;
    }

    internal static void Open(Selectable opener)
    {
        if (Current) return;
        var root = opener.GetComponentInParent<GMUIRoot>();
        var sheet = root.pause.sheet;
        var font = sheet.medalsB[0].name.font;
        var shade = Rect(root.canvas.rootCanvas.transform, "Domain bonuses ledger");
        Paint(shade, new Color(.035f, .016f, .008f, .82f)).raycastTarget = true;
        var page = shade.gameObject.AddComponent<GMDomainLedger>();
        Current = page; page.opener = opener;
        var panel = Rect(shade, "Ledger", .045f, .055f, .955f, .945f);
        Instantiate(sheet.ground.transform.parent.gameObject, panel, false);
        Label(Rect(panel, "Title", .035f, .885f, .75f, .98f), font, 72, Parchment, "Domain bonuses");
        var close = MenuButton(panel, "Close", font);
        var closeRect = (RectTransform)close.transform;
        closeRect.anchorMin = new Vector2(.845f, .902f); closeRect.anchorMax = new Vector2(.96f, .956f);
        closeRect.offsetMin = closeRect.offsetMax = Vector2.zero;
        close.navigation = new Navigation { mode = Navigation.Mode.None };
        close.onClick.AddListener(page.Close);

        for (int i = 0; i < BuildData.Domains.Length; i++)
        {
            var domain = BuildData.Domains[i];
            var accent = Accent(domain);
            float top = .875f - i * .209f;
            var row = Rect(panel, domain.ToString(), .033f, top - .196f, .967f, top);
            Paint(Rect(row, "Rule", 0, .985f, 1, 1), new Color(Bronze.r, Bronze.g, Bronze.b, .4f));
            var icon = Paint(Rect(row, "Icon", .004f, .47f, .032f, .78f), accent);
            icon.sprite = GMUIStyle.DomainIcon(domain); icon.preserveAspect = true;
            Label(Rect(row, "Domain", .038f, .44f, .142f, .80f), font, 57, accent, domain.ToString());
            int points = Points(domain);
            Label(Rect(row, "Points", .005f, .16f, .142f, .46f), font, 45, Parchment,
                points + (points == 1 ? " point" : " points"));
            for (int j = 0; j < 3; j++)
            {
                int rank = (j + 1) * 3;
                var bonus = BuildData.Dominion(domain, rank);
                float x = .147f + j * .286f;
                var cell = Rect(row, bonus.name, x, .01f, x + .278f, .95f);
                bool active = On(domain, rank);
                Color tint = active ? accent : new Color32(87, 56, 31, 255);
                Paint(cell, new Color(tint.r, tint.g, tint.b, active ? .17f : .1f));
                if (active)
                {
                    Paint(Rect(cell, "Lit edge", 0, .02f, .009f, .98f), accent);
                    var mark = Paint(Rect(cell, "Lit marker", .032f, .746f, .061f, .829f), accent);
                    mark.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
                }
                var ink = active ? Parchment : new Color(Parchment.r, Parchment.g, Parchment.b, .43f);
                Label(Rect(cell, "State", active ? .079f : .032f, .68f, .98f, .91f), font, 43,
                    active ? accent : new Color(Bronze.r, Bronze.g, Bronze.b, .82f), active ? $"On · {rank} points" : $"At {rank} {domain} points");
                Label(Rect(cell, "Name", .032f, .45f, .98f, .70f), font, 53,
                    active ? accent : ink, bonus.name);
                var effect = Label(Rect(cell, "Effect", .032f, .015f, .98f, .45f), font, 35, ink, GMMapWords.BonusLine(bonus));
                effect.enableAutoSizing = true;
                effect.fontSizeMin = 18;
                effect.fontSizeMax = 35;
            }
        }
        close.Select();
    }

    public void Close()
    {
        if (opener && opener.isActiveAndEnabled) opener.Select();
        gameObject.SetActive(false);
        if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject);
    }

    void OnDisable() { if (Current == this) Current = null; }
    void LateUpdate() { if (!opener || !opener.isActiveAndEnabled) Close(); }
}
