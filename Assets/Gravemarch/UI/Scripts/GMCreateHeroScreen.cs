using TMPro;
using UnityEngine;
using UnityEngine.UI;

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

    public void Wire()
    {
        if (wired) return;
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
        if (confirm) confirm.interactable = !string.IsNullOrWhiteSpace(GameState.HeroDraft != null ? GameState.HeroDraft.name : null);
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
