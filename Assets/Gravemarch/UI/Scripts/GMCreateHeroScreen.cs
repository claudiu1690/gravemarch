using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuStyle;

/// Gravemarch UI: Create Hero. Edits GameState.HeroDraft, calls GameState.HeroDraftChanged after every edit,
/// shows GameState.HeroPreviewRT, and confirms with GameRequests.ConfirmHero.
public class GMCreateHeroScreen : MonoBehaviour
{
    public RawImage preview;
    public AspectRatioFitter previewFit;   // keeps whatever aspect Core's preview texture has
    public GameObject previewMissing;      // shown while Core has not supplied the preview texture
    public Slider masculine, heavy, muscular;
    public TMP_Text masculineValue, heavyValue, muscularValue;
    public GMPicker head, hair, beard, skinTone, hairColour;
    public TMP_InputField nameField;
    public Button confirm, randomise, back;
    bool wired, loading;

    void BuildIronHero(GMUIRoot root)
    {
        int nameLimit = nameField ? nameField.characterLimit : 18;
        Sprite floorGlow = null;
        foreach (var image in GetComponentsInChildren<Image>(true))
            if (image.name == "SPR_Glow" && image.sprite) { floorGlow = image.sprite; break; }
        HidePrefabChildren(transform);
        var style = new GMMenuStyle(root);
        var window = style.MenuWindow(transform, root.canvas, "CREATE YOUR HERO", 390, Large);
        var look = style.Panel(window, "Look", 54, 112, 1018, 776);
        var knight = style.Panel(window, "Your knight", 1092, 112, 654, 776);
        style.Title(look, "LOOK", 28, 16, 158, 69, PanelTitleSize);
        style.Title(knight, "YOUR KNIGHT", 28, 16, 258, 69, PanelTitleSize);

        Section("BODY", 100, 72);
        masculine = SliderRow("Masculine", 146, out masculineValue);
        heavy = SliderRow("Heavy", 210, out heavyValue);
        muscular = SliderRow("Muscular", 274, out muscularValue);
        Section("FACE AND HAIR", 354, 154);
        head = PickerRow("Head", 402);
        hair = PickerRow("Hair", 466);
        beard = PickerRow("Beard", 530);
        skinTone = PickerRow("Skin tone", 594, true);
        hairColour = PickerRow("Hair colour", 658, true);

        var stage = style.Inset(knight, "Knight preview", 34, 96, 586, 530);
        stage.gameObject.AddComponent<RectMask2D>();
        if (floorGlow)
        {
            var floor = Picture(stage, floorGlow, 87, 423, 412, 96, WithAlpha(IronTrim, .42f));
            floor.preserveAspect = false;
        }
        var raw = Node(stage, "Live preview", 0, 0, 586, 530);
        preview = raw.gameObject.AddComponent<RawImage>();
        preview.raycastTarget = false;
        previewFit = raw.gameObject.AddComponent<AspectRatioFitter>();
        previewFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        previewFit.aspectRatio = 1070f / 920;
        previewMissing = style.Label(stage, "Loading preview", 36, 211, 514, 108,
            color: Muted, center: true).gameObject;
        style.Label(knight, "Name", 36, 638, 100, 74, color: Muted);
        nameField = style.MenuInput(knight, 144, 638, 476, nameLimit);
        var nameHint = style.Label(knight, "Enter a name to begin.", 144, 715, 476, 38, CaptionSize, Muted);

        back = style.Button(window, "BACK", 54, 904, 204, () => { });
        randomise = style.Button(window, "RANDOMISE", 278, 904, 204, () => { });
        confirm = style.Button(window, "BEGIN THE MARCH", 1416, 897, 330, () => { }, height: 72, primary: true);
        nameHint.gameObject.SetActive(false);
        ironNameHint = nameHint;

        var pickers = new[] { head, hair, beard, skinTone, hairColour };
        Navigate(masculine, null, null, back, heavy);
        Navigate(heavy, null, null, masculine, muscular);
        Navigate(muscular, null, null, heavy, head.prev);
        for (int i = 0; i < pickers.Length; i++)
        {
            var picker = pickers[i];
            Navigate(picker.prev, null, picker.next, i == 0 ? muscular : pickers[i - 1].prev,
                i == pickers.Length - 1 ? back : pickers[i + 1].prev);
            Navigate(picker.next, picker.prev, nameField, i == 0 ? muscular : pickers[i - 1].next,
                i == pickers.Length - 1 ? randomise : pickers[i + 1].next);
        }
        Navigate(nameField, hairColour.next, null, null, confirm);
        Navigate(back, null, randomise, hairColour.prev, masculine);
        Navigate(randomise, back, confirm, hairColour.next, masculine);
        Navigate(confirm, randomise, null, nameField, null);

        void Section(string caption, float y, float ruleStart)
        {
            style.Label(look, caption, 40, y, ruleStart, 36, CaptionSize, Bronze);
            style.Rule(look, 40 + ruleStart, y + 16, 938 - ruleStart);
        }

        Slider SliderRow(string caption, float y, out TMP_Text value)
        {
            style.Label(look, caption, 40, y, 300, 64, color: Muted);
            var control = Node(look, caption + " slider", 360, y + 3, 420, 58);
            value = style.Label(look, "", 804, y, 140, 64, name: caption + " value");
            value.alignment = TextAlignmentOptions.MidlineRight;
            return style.MenuSlider(control, .5f);
        }

        GMPicker PickerRow(string caption, float y, bool swatch = false)
        {
            var row = Node(look, caption + " picker", 40, y, 938, 64);
            var picker = row.gameObject.AddComponent<GMPicker>();
            picker.nameLabel = style.Label(look, caption, 40, y, 300, 64, color: Muted);
            picker.prev = style.PickerArrow(row, "Previous " + caption, 320, 3, false);
            picker.next = style.PickerArrow(row, "Next " + caption, 682, 3, true);
            picker.valueLabel = style.Label(row, "", 402, 0, 256, 64, center: true, name: "Value");
            if (swatch)
            {
                picker.swatch = Picture(row, style.Art.recess, 890, 8, 48, 48, Color.white);
                Picture(row, style.Art.socket, 890, 8, 48, 48, IronTrim);
            }
            return picker;
        }
    }

    TMP_Text ironNameHint;

    public void Wire()
    {
        if (wired) return;
        if (Application.isPlaying && GMUIRoot.Instance) BuildIronHero(GMUIRoot.Instance);
        wired = true;
        if (masculine) masculine.onValueChanged.AddListener(v => { if (!loading && Application.isPlaying) { GameState.HeroDraft.masculine01 = v; Changed(); } });
        if (heavy) heavy.onValueChanged.AddListener(v => { if (!loading && Application.isPlaying) { GameState.HeroDraft.heavy01 = v; Changed(); } });
        if (muscular) muscular.onValueChanged.AddListener(v => { if (!loading && Application.isPlaying) { GameState.HeroDraft.muscular01 = v; Changed(); } });
        WirePicker(head, v => GameState.HeroDraft.head = v);
        WirePicker(hair, v => GameState.HeroDraft.hair = v);
        WirePicker(beard, v => GameState.HeroDraft.beard = v);
        WirePicker(skinTone, v => GameState.HeroDraft.skinTone = v);
        WirePicker(hairColour, v => GameState.HeroDraft.hairColour = v);
        if (nameField) nameField.onValueChanged.AddListener(v => { if (!loading && Application.isPlaying) { GameState.HeroDraft.name = v; Changed(); } });
        if (confirm) confirm.onClick.AddListener(Confirm);
        if (randomise) randomise.onClick.AddListener(Randomise);
        if (back) back.onClick.AddListener(() => GameRequests.QuitToTitle?.Invoke());
    }

    void WirePicker(GMPicker p, System.Action<int> set)
    {
        if (!p) return;
        p.Wire();
        p.Changed = v => { set(v); Changed(); };
    }

    void Changed()
    {
        if (!Application.isPlaying) return;   // the editor fires slider callbacks while it rebuilds canvases
        Labels();
        GameState.HeroDraftChanged?.Invoke();
    }

    void OnEnable() { Wire(); Load(); }

    /// Copy GameState.HeroDraft into the controls (no change events).
    public void Load()
    {
        if (GameState.HeroDraft == null) GameState.HeroDraft = new HeroLook();
        var d = GameState.HeroDraft;
        var lim = GameState.HeroLimits ?? new HeroLookLimits();
        loading = true;
        if (masculine) masculine.value = d.masculine01;
        if (heavy) heavy.value = d.heavy01;
        if (muscular) muscular.value = d.muscular01;
        SetPicker(head, d.head, lim.heads, null);
        SetPicker(hair, d.hair, lim.hairs, null);
        SetPicker(beard, d.beard, lim.beards, null);
        SetPicker(skinTone, d.skinTone, lim.skinTones, lim.skinToneSwatches);
        SetPicker(hairColour, d.hairColour, lim.hairColours, lim.hairColourSwatches);
        if (nameField) nameField.text = d.name ?? "";
        loading = false;
        Labels();
        Refresh();
    }

    static void SetPicker(GMPicker p, int value, int count, Color[] swatches)
    {
        if (!p) return;
        p.count = Mathf.Max(1, count); p.value = value; p.swatches = swatches;
        p.Show();
    }

    void Labels()
    {
        var d = GameState.HeroDraft;
        if (masculineValue) masculineValue.text = Pct(d.masculine01);
        if (heavyValue) heavyValue.text = Pct(d.heavy01);
        if (muscularValue) muscularValue.text = Pct(d.muscular01);
    }

    static string Pct(float v) { return Mathf.RoundToInt(Mathf.Clamp01(v) * 100f) + "%"; }

    void Update() { Refresh(); }

    public void Refresh()
    {
        var rt = GameState.HeroPreviewRT;
        if (preview)
        {
            if (preview.texture != rt) preview.texture = rt;
            if (rt != null && previewFit) previewFit.aspectRatio = rt.width / (float)Mathf.Max(1, rt.height);
            preview.enabled = rt != null;
        }
        if (previewMissing && previewMissing.activeSelf != (rt == null)) previewMissing.SetActive(rt == null);
        bool named = !string.IsNullOrWhiteSpace(GameState.HeroDraft?.name);
        if (confirm) confirm.interactable = named;
        if (ironNameHint && ironNameHint.gameObject.activeSelf == named) ironNameHint.gameObject.SetActive(!named);
    }

    void Randomise()
    {
        var d = GameState.HeroDraft;
        var lim = GameState.HeroLimits ?? new HeroLookLimits();
        d.masculine01 = Random.value; d.heavy01 = Random.value; d.muscular01 = Random.value;
        d.head = Random.Range(0, Mathf.Max(1, lim.heads));
        d.hair = Random.Range(0, Mathf.Max(1, lim.hairs));
        d.beard = Random.Range(0, Mathf.Max(1, lim.beards));
        d.skinTone = Random.Range(0, Mathf.Max(1, lim.skinTones));
        d.hairColour = Random.Range(0, Mathf.Max(1, lim.hairColours));
        Load();
        GameState.HeroDraftChanged?.Invoke();
    }

    void Confirm()
    {
        if (string.IsNullOrWhiteSpace(GameState.HeroDraft.name)) return;
        GameState.HeroDraft.name = GameState.HeroDraft.name.Trim();
        GameRequests.ConfirmHero?.Invoke(GameState.HeroDraft);
    }
}
