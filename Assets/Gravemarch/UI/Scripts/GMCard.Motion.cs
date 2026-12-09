using Gravemarch.Core;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuDressingArt;

public partial class GMCard
{
    internal const float LandingTime = .18f;
    RectTransform faceSweep, faceSweepClip;
    int activeSweepLayer;
    RectTransform rareFrameSweep, rareKindSweep;
    RawImage legendaryFoil;
    Material foilMaterial;
    GMMenuMotes motes;
    Image burstGlow, legendaryGlow, edgeGlow;
    readonly RawImage[] sweepHalves = new RawImage[2];
    float focusAmount, focusAt, sweepAt;
    bool highlighted, landed;
    float exitAlpha;
    Vector2 exitStart;
    internal bool IsLanded => landed;
    Color tierMetal => rarity == 2 ? GMMenuStyle.Gold : rarity == 1 ? GMMenuStyle.Brass : GMMenuStyle.IronTrim;
    internal Color BurstInk => Color.Lerp(tierMetal, GMMenuStyle.Parchment, .25f);
    internal bool IsExiting => face.anchoredPosition.y < exitStart.y && faceGroup.alpha < exitAlpha;
    internal bool BurstVisible => burstGlow.enabled && burstGlow.sprite && burstGlow.color.a > .4f &&
        edgeGlow.enabled && edgeGlow.sprite && edgeGlow.color.a > .4f;

    void BuildFaceMotion()
    {
        var clip = faceSweepClip = GMMenuStyle.Node(face, "Clipped light sweep", 0, 0, FaceWidth, FaceHeight);
        clip.gameObject.AddComponent<RectMask2D>();
        clip.SetSiblingIndex(titleLabel.transform.GetSiblingIndex());
        activeSweepLayer = clip.GetSiblingIndex();
        faceSweep = BuildSweep(clip, GMMenuStyle.Parchment, .16f, sweepHalves);
        motes = new GMMenuMotes(ironStyle, face, FaceWidth, FaceHeight, edges: true);
        legendaryGlow = ironStyle.Dress(face, Piece.Glow, 0, 0, FaceWidth, FaceHeight, Color.clear,
            stretch: true, finish: Finish.Additive);
        burstGlow = ironStyle.Dress(face, Piece.Glow, 0, 0, FaceWidth, FaceHeight, Color.clear,
            stretch: true, finish: Finish.Additive);
        foreach (var glow in new[] { burstGlow, legendaryGlow })
        {
            var r = glow.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = Vector2.one * .5f;
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = new Vector2(FaceWidth, FaceHeight);
            glow.enabled = false;
        }
        edgeGlow = GMMenuStyle.Layer(face, art.EdgeLight, Color.clear, true, 6);
        edgeGlow.fillCenter = false;
        edgeGlow.name = "Rarity frame flare";
        edgeGlow.material = ironStyle.Dressing.MaterialFor(Finish.Halo);
        edgeGlow.enabled = false;
    }

    RectTransform BuildSweep(RectTransform parent, Color ink, float alpha, RawImage[] halves = null)
    {
        var band = GMMenuStyle.Node(parent, "Light sweep", 0, 0, 110, 640);
        band.anchorMin = band.anchorMax = band.pivot = Vector2.one * .5f;
        band.localRotation = Quaternion.Euler(0, 0, -20);
        // Mirror the pack gradient falloff to make a soft band.
        var texture = art.sweep.texture;
        var source = art.sweep.rect;
        float start = (source.x + source.width * .55f) / texture.width;
        float end = source.xMax / texture.width;
        var additive = ironStyle.Dressing.MenusAdditive;
        for (int i = 0; i < 2; i++)
        {
            var half = GMMenuStyle.Node(band, "Sweep falloff", i * 55, 0, 55, 640)
                .gameObject.AddComponent<RawImage>();
            if (halves != null) halves[i] = half;
            half.raycastTarget = false;
            half.material = additive;
            half.color = A(ink, alpha);
            half.texture = texture;
            half.uvRect = new Rect(i == 0 ? end : start, source.y / texture.height,
                (i == 0 ? -1 : 1) * (end - start), source.height / texture.height);
        }
        return band;
    }

    void BuildRareFoil()
    {
        sheenMask = GMMenuStyle.Layer(face, frame.sprite, Color.white, true, GMMenuStyle.OuterTrimScale);
        sheenMask.fillCenter = false;
        sheenMask.rectTransform.SetSiblingIndex(frame.transform.GetSiblingIndex() + 1);
        var kindMask = GMMenuStyle.Layer(kindPlate, kindTrim.sprite, Color.white, true, GMMenuStyle.BarTrimScale);
        foreach (var image in new[] { sheenMask, kindMask })
            image.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        rareFrameSweep = BuildSweep(sheenMask.rectTransform, GMMenuStyle.Brass, .14f);
        rareKindSweep = BuildSweep(kindMask.rectTransform, GMMenuStyle.Brass, .14f);
    }

    void BuildLegendaryFoil(RectTransform field)
    {
        legendaryFoil = GMMenuStyle.Node(face, "Leather foil", 0, 0, FaceWidth, FaceHeight).gameObject.AddComponent<RawImage>();
        legendaryFoil.transform.SetSiblingIndex(field.GetSiblingIndex() + 1);
        legendaryFoil.raycastTarget = false;
        legendaryFoil.texture = art.LeatherTexture;
        legendaryFoil.color = A(GMMenuStyle.Gold, .20f);
        foilMaterial = new Material(ironStyle.Dressing.MaterialFor(Finish.Foil)) { hideFlags = HideFlags.HideAndDontSave };
        legendaryFoil.material = foilMaterial;
    }

    void OnDestroy() { if (foilMaterial) Destroy(foilMaterial); }

    void ResetFaceMotion()
    {
        focusAmount = 0;
        focusAt = sweepAt = -10;
        highlighted = landed = false;
        face.localScale = socket.localScale = Vector3.one;
        faceGroup.alpha = 0;
        frameLight.color = Color.clear;
        passiveGlow.color = Color.clear;
        faceSweep.gameObject.SetActive(false);
        rareFrameSweep.gameObject.SetActive(false);
        rareKindSweep.gameObject.SetActive(false);
        legendaryFoil.enabled = false;
        burstGlow.enabled = legendaryGlow.enabled = edgeGlow.enabled = false;
        icon.enabled = true;
        foreach (var half in sweepHalves) half.color = A(GMMenuStyle.Parchment, .16f);
        if (focusMark) focusMark.gameObject.SetActive(false);
    }

    internal void PresentFace(float t, bool focus, float dt)
    {
        bool justLanded = !landed && t >= LandingTime;
        if (justLanded) { landed = true; sweepAt = LandingTime; }
        if (focus && !highlighted && landed)
        {
            focusAt = t;
            sweepAt = t;
        }
        highlighted = focus && landed;
        if (focusMark) focusMark.gameObject.SetActive(highlighted && !passiveFace);
        focusAmount = Mathf.MoveTowards(focusAmount, highlighted ? 1f : 0f, dt / .10f);
        float appear = Mathf.Clamp01(t / LandingTime);
        float rise = 1 - (1 - appear) * (1 - appear);
        faceGroup.alpha = appear;
        face.anchoredPosition = Vector2.up * ((passiveFace ? 0f : 12 * focusAmount) - 40 * (1 - rise));
        face.localScale = Vector3.one * (passiveFace ? 1f : 1 + .04f * focusAmount);
        frameLight.color = A(GMMenuStyle.Gold, .37f * focusAmount);
        // UI redesign (2026-12-09): focus lights the passive frame and keeps the stat plate still.
        if (passiveFace)
        {
            frame.color = Color.Lerp(tierMetal, GMMenuStyle.Gold, focusAmount);
            passiveGlow.color = A(GMMenuStyle.Gold, .40f * focusAmount);
        }
        float iconLand = Mathf.Clamp01((t - LandingTime - .05f) / .15f);
        float bump = Mathf.Sin(Mathf.Clamp01((t - focusAt) / .25f) * Mathf.PI);
        socket.localScale = Vector3.one * Mathf.Min(1.08f, Mathf.Lerp(.8f, 1, iconLand) + (passiveFace ? 0f : .08f * bump));
        if (runeCircle.gameObject.activeSelf) runeCircle.rectTransform.localRotation = Quaternion.Euler(0, 0, t * 6);
        if (previewPip >= 0)
            facePips[previewPip].color = A(GMMenuStyle.Gold, .75f + .25f * Mathf.Sin(t * (2 * Mathf.PI / 1.2f)));
        float stagger = index * .42f;
        float wave = Mathf.Sin((t + stagger) * (2 * Mathf.PI / 3f));
        float glow = (rarity == 2 ? .55f : rarity == 1 ? .40f : .25f) * (1 + .08f * wave) * (1 + focusAmount);
        foreach (var rail in railGlow) rail.color = A(railInk, passiveFace ? 0f : Mathf.Clamp01(glow));
        float breath = .11f + .11f * Mathf.Sin((t + stagger) * (2 * Mathf.PI / 2.8f));
        float flare = 1 - Mathf.Clamp01((t - focusAt) / .25f);
        sigilLight.color = A(lightInk, Mathf.Lerp(breath, .45f, flare));
        int idle = rarity == 2 ? 16 : rarity == 1 ? 12 : 8;
        motes.Paint(InkDomain, lightInk, t + stagger, Mathf.RoundToInt(Mathf.Lerp(idle, 24, focusAmount)));
        DrawSweep(faceSweep, (t - sweepAt) / .35f);
        float period = rarity == 2 ? 3f : 5f;
        float sinceFirst = t - period + stagger;
        float foil = rarity > 0 && sinceFirst >= 0 ? sinceFirst % period / .6f : -1;
        DrawSweep(rareFrameSweep, rarity == 1 ? foil : -1);
        DrawSweep(rareKindSweep, rarity == 1 ? foil : -1);
        legendaryFoil.enabled = rarity == 2 && foil >= 0 && foil < 1;
        if (legendaryFoil.enabled) foilMaterial.SetFloat("_FoilAt", Mathf.Lerp(-.24f, 1.24f, foil));
    }

    static void DrawSweep(RectTransform sweep, float phase)
    {
        bool active = phase >= 0 && phase < 1;
        if (sweep.gameObject.activeSelf != active) sweep.gameObject.SetActive(active);
        if (active) sweep.anchoredPosition = new Vector2(Mathf.Lerp(-320, 320, phase), 0);
    }

    internal void BeginFaceChoice()
    {
        exitAlpha = faceGroup.alpha;
        exitStart = face.anchoredPosition;
    }

    internal void PresentChoice(float t, bool chosen, float fold, bool detachIcon)
    {
        if (focusMark) focusMark.gameObject.SetActive(false);
        float exit = Mathf.Clamp01(t / .15f);
        if (chosen)
        {
            face.anchoredPosition = Vector2.zero;
            face.localScale = new Vector3(Mathf.Lerp(1, .84f, fold), 1, 1) * (1 + .08f * Mathf.Clamp01(t / .08f));
            faceGroup.alpha = 1 - fold;
            icon.enabled = !detachIcon;
            frameLight.color = Color.clear;
            float flare = Mathf.Clamp01(1 - t / .22f);
            edgeGlow.enabled = flare > 0;
            edgeGlow.color = A(t < .08f ? GMMenuStyle.Parchment : BurstInk, flare);
            foreach (var half in sweepHalves) half.color = A(BurstInk, .82f);
            DrawSweep(faceSweep, t / .175f);
            DrawFlash(burstGlow, BurstInk, t, 1.6f, 1f);
            if (rarity == 2) DrawFlash(legendaryGlow, GMMenuStyle.Gold, t, 2.2f, .6f);
        }
        else
        {
            face.anchoredPosition = exitStart + Vector2.down * (44 * exit);
            faceGroup.alpha = exitAlpha * (1 - exit) * (1 - exit);
        }
    }

    static void DrawFlash(Image glow, Color color, float t, float scale, float alpha)
    {
        float fade = Mathf.Clamp01(t / .25f);
        glow.enabled = fade < 1;
        glow.rectTransform.localScale = Vector3.one * Mathf.Lerp(1, scale, fade);
        glow.color = A(color, alpha * (1 - fade));
    }
}

// Draw the owned spark and dust textures in the UI with the same motion on cards and columns.
internal sealed class GMMenuMotes
{
    readonly RawImage[] images;
    static Texture2D spark, dust;
    readonly float width, height;
    readonly bool edges;

    internal GMMenuMotes(GMMenuStyle style, RectTransform parent, float width, float height, bool edges)
    {
        this.width = width;
        this.height = height;
        this.edges = edges;
        images = new RawImage[edges ? 24 : 8];
        var layer = GMMenuStyle.Node(parent, "Domain motes", 0, 0, width, height);
        var material = style.Dressing.MaterialFor(Finish.Additive);
        for (int i = 0; i < images.Length; i++)
        {
            float size = 3 + i % 4;
            var mote = images[i] = GMMenuStyle.Node(layer, "Mote", 0, 0, size, size).gameObject.AddComponent<RawImage>();
            mote.raycastTarget = false;
            mote.material = material;
            mote.enabled = false;
        }
    }

    static Texture2D MoteTexture(bool soft)
    {
        const int size = 16;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = soft ? "Gravemarch Dust" : "Gravemarch Spark",
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var point = new Vector2((x + .5f) * 2 / size - 1, (y + .5f) * 2 / size - 1);
                float alpha = Mathf.Pow(Mathf.Clamp01(1 - point.magnitude), soft ? 2 : .5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * alpha));
            }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    internal void Paint(Domain? domain, Color ink, float elapsed, int count)
    {
        bool falling = domain is Domain.Frost or Domain.Bone;
        if (!spark) spark = MoteTexture(false);
        if (!dust) dust = MoteTexture(true);
        var texture = domain == Domain.Bone ? dust : spark;
        for (int i = 0; i < images.Length; i++)
        {
            var mote = images[i];
            mote.enabled = i < count && texture;
            if (!mote.enabled) continue;
            mote.texture = texture;
            float life = 3.2f + i % 5 * .47f;
            float phase = Mathf.Repeat(elapsed / life + i * .618f, 1);
            float x = Mathf.Repeat(i * .38197f + .23f, 1);
            x = edges ? (i % 2 == 0 ? 8 + x * 14 : width - 25 + x * 14) : 18 + x * (width - 42);
            if (domain == Domain.Hex) x += 6 * Mathf.Sin(phase * 2 * Mathf.PI);
            if (domain == Domain.Bone) x += 7 * phase - 3.5f;
            float y = 16 + (falling ? phase : 1 - phase) * (height - 38);
            float fade = Mathf.Sin(phase * Mathf.PI);
            if (domain == Domain.Blood) fade *= 1 - phase;
            mote.rectTransform.anchoredPosition = new Vector2(x, -y);
            mote.color = GMMenuStyle.WithAlpha(ink, .52f * fade);
        }
    }
}
