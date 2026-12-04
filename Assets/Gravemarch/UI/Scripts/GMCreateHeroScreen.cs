using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuStyle;
using static GMMenuDressingArt;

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
    Camera previewCamera;
    float previewFieldOfView;

    void BuildIronHero(GMUIRoot root)
    {
        int nameLimit = nameField ? nameField.characterLimit : 18;
        HidePrefabChildren(transform);
        var style = new GMMenuStyle(root);
        var shade = Node(transform, "Create hero shade", 0, 0, 0, 0);
        Stretch(shade);
        style.Shade(shade);
        var window = style.DressedWindow(shade, "CREATE YOUR HERO window", Large);
        FitMenu(window, root.canvas);
        style.FrameOrnaments(window, 88, 60, 48, 60, 48, crest: 132);
        var title = style.DressedTitle(window, "CREATE YOUR HERO", LeftColumn, 16, 390, 76, Piece.Helmet);
        style.BrassRule(window, LeftColumn + title.rect.width / 2, 101, 288, 18);
        style.Rule(window, LeftColumn, FrameHeight - 98, FrameWidth - 2 * LeftColumn);
        var look = style.Panel(window, "Look", 54, 112, 1018, 776);
        var knight = style.Panel(window, "Your knight", 1092, 112, 654, 776);
        style.PanelCap(knight);
        style.Title(look, "LOOK", 28, 16, 158, 69, PanelTitleSize);
        style.Title(knight, "YOUR KNIGHT", 28, 16, 258, 69, PanelTitleSize);

        style.CaptionPip(look, "BODY", 40, 100, 938);
        masculine = SliderRow("Masculine", 146, out masculineValue);
        heavy = SliderRow("Heavy", 210, out heavyValue);
        muscular = SliderRow("Muscular", 274, out muscularValue);
        style.CaptionPip(look, "FACE AND HAIR", 40, 354, 938);
        head = PickerRow("Head", 402);
        hair = PickerRow("Hair", 466);
        beard = PickerRow("Beard", 530);
        skinTone = PickerRow("Skin tone", 594, true);
        hairColour = PickerRow("Hair colour", 658, true);

        var bay = style.DisplayBay(knight, "GMDisplayBay · Knight preview", 34, 96, 586, 530,
            new Vector2(690, 760), new Vector2(293, 240));
        var stage = bay.Rect;
        style.Dress(stage, Piece.Banner, 143, 14, 300, 470, new Color32(38, 28, 19, 230), stretch: true);
        style.Dress(stage, Piece.Flag, 257, 134, 72, 72, WithAlpha(Brass, .27f));
        style.Dress(stage, Piece.Glow, 66, 419, 454, 104, new Color32(255, 200, 140, 38),
            stretch: true, finish: Finish.Additive);
        const float portraitInset = 22;
        var subject = Node(stage, "Knight render", 0, 0, 586, 530);
        Stretch(subject);
        subject.offsetMin = Vector2.one * portraitInset;
        subject.offsetMax = -subject.offsetMin;
        preview = style.BayRender(bay, subject, "Live preview", 0, 0, 586, 530, Color.white, Finish.Portrait);
        var raw = preview.rectTransform;
        raw.pivot = Vector2.one * .5f;
        previewFit = raw.gameObject.AddComponent<AspectRatioFitter>();
        previewFit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        previewFit.aspectRatio = 1070f / 920;
        var loadingNotice = style.Label(stage, "Loading preview", 36, (stage.rect.height - 108) / 2,
            stage.rect.width - 72, 108, color: Muted, center: true);
        loadingNotice.alignment = TextAlignmentOptions.MidlineGeoAligned;
        previewMissing = loadingNotice.gameObject;
        style.IconWell(knight, Piece.Report, 36, 653);
        style.Label(knight, "Name", 94, 638, 100, 74, color: Muted);
        nameField = style.MenuInput(knight, 172, 638, 448, nameLimit);
        var nameHint = style.Label(knight, "Enter a name to begin.", 172, 715, 448, 38, CaptionSize, Muted);

        back = style.Button(window, "BACK", 54, 904, 204, () => { }, icon: Piece.Back);
        randomise = style.Button(window, "RANDOMISE", 278, 904, 232, () => { }, icon: Piece.Refresh);
        confirm = style.Button(window, "BEGIN THE MARCH", 1416, 897, 330, () => { }, height: 72, primary: true, icon: Piece.Flag);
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

        Slider SliderRow(string caption, float y, out TMP_Text value)
        {
            style.Label(look, caption, 40, y, 300, 64, color: Muted);
            var control = Node(look, caption + " slider", 360, y + 3, 420, 58);
            var slider = style.MenuSlider(control, .5f);
            RowWash(caption, y, (RectTransform)slider.transform);
            value = style.Label(look, "", 804, y, 140, 64, name: caption + " value");
            value.alignment = TextAlignmentOptions.MidlineRight;
            return slider;
        }

        GMPicker PickerRow(string caption, float y, bool swatch = false)
        {
            var row = Node(look, caption + " picker", 40, y, 938, 64);
            var picker = row.gameObject.AddComponent<GMPicker>();
            picker.nameLabel = style.Label(look, caption, 40, y, 300, 64, color: Muted);
            picker.prev = style.PickerArrow(row, "Previous " + caption, 320, 3, false);
            picker.next = style.PickerArrow(row, "Next " + caption, 682, 3, true);
            RowWash(caption, y, (RectTransform)picker.prev.transform, (RectTransform)picker.next.transform);
            picker.valueLabel = style.Label(row, "", 402, 0, 256, 64, center: true, name: "Value");
            if (swatch)
            {
                picker.swatch = Picture(row, style.Art.recess, 890, 8, 48, 48, Color.white);
                Picture(row, style.Art.socket, 890, 8, 48, 48, IronTrim);
            }
            return picker;
        }

        void RowWash(string caption, float y, params RectTransform[] controls)
        {
            var paint = Node(look, caption + " focus wash", 34, y, 950, 64);
            paint.SetSiblingIndex(3); // above backing, grain and rim, behind the controls and their text
            var wash = style.SelectionWash(paint, out _, .12f, withBloom: false);
            wash.enabled = false;
            foreach (var control in controls)
            {
                Hook(control, UnityEngine.EventSystems.EventTriggerType.Select, _ => wash.enabled = true);
                Hook(control, UnityEngine.EventSystems.EventTriggerType.Deselect, _ => wash.enabled = false);
            }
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

    void OnDisable() => RestorePreviewCamera();

    void RestorePreviewCamera()
    {
        if (previewCamera) previewCamera.fieldOfView = previewFieldOfView;
        previewCamera = null;
    }

    void FramePreview(RenderTexture target)
    {
        if (previewCamera && previewCamera.targetTexture == target) return;
        RestorePreviewCamera();
        if (!target) return;
        foreach (var source in FindObjectsByType<Gravemarch.Core.HeroPreview>())
        {
            if (!source.cam || source.cam.targetTexture != target) continue;
            previewCamera = source.cam;
            previewFieldOfView = previewCamera.fieldOfView;
            // The held sword must fit throughout the creation preview's turntable.
            previewCamera.fieldOfView = previewFieldOfView + 4f;
            break;
        }
    }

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
            if (isActiveAndEnabled) FramePreview(rt);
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
