using UnityEngine;
using UnityEngine.UI;

public partial class GMCard
{
    const float LandingTime = .18f;
    const int IdleMotes = 8, FocusMotes = 24, BurstMotes = 40;
    RectTransform faceSweep;
    Image burstGlow, legendaryGlow, edgeGlow;
    readonly RawImage[] sweepHalves = new RawImage[2];
    RawImage[] motes;
    float focusAmount, focusAt, sweepAt, nextIdleSweep;
    bool highlighted, landed;
    float exitAlpha;
    Vector2 exitStart;
    internal bool IsLanded => landed;
    Color tierMetal => rarity == 2 ? GMMenuStyle.Gold : rarity == 1 ? GMMenuStyle.Brass : GMMenuStyle.IronTrim;
    internal Color BurstInk => Color.Lerp(tierMetal, GMMenuStyle.Parchment, .25f);
    internal bool IsExiting => face.anchoredPosition.y < exitStart.y && faceGroup.alpha < exitAlpha;
    internal bool BurstVisible => burstGlow.enabled && burstGlow.sprite && burstGlow.color.a > .4f &&
        edgeGlow.enabled && edgeGlow.sprite && edgeGlow.color.a > .4f &&
        motes[BurstMotes - 1].enabled && motes[BurstMotes - 1].texture;

    void BuildFaceMotion()
    {
        var clip = GMMenuStyle.Node(face, "Clipped light sweep", 0, 0, FaceWidth, FaceHeight);
        clip.gameObject.AddComponent<RectMask2D>();
        faceSweep = GMMenuStyle.Node(clip, "Light sweep", 0, 0, 110, 640);
        faceSweep.anchorMin = faceSweep.anchorMax = faceSweep.pivot = Vector2.one * .5f;
        faceSweep.localRotation = Quaternion.Euler(0, 0, -20);
        // The owned gradient fades on one side. Mirror its falloff to make a soft band.
        var texture = art.sweep.texture;
        var source = art.sweep.rect;
        float start = (source.x + source.width * .55f) / texture.width;
        float end = source.xMax / texture.width;
        var additive = ironStyle.Dressing.MaterialFor(GMMenuDressingArt.Finish.Additive);
        for (int i = 0; i < 2; i++)
        {
            var half = sweepHalves[i] = GMMenuStyle.Node(faceSweep, "Sweep falloff", i * 55, 0, 55, 640)
                .gameObject.AddComponent<RawImage>();
            half.raycastTarget = false;
            half.material = additive;
            half.texture = texture;
            half.uvRect = new Rect(i == 0 ? end : start, source.y / texture.height,
                (i == 0 ? -1 : 1) * (end - start), source.height / texture.height);
        }
        legendaryGlow = ironStyle.Dress(face, GMMenuDressingArt.Piece.Glow, 0, 0, FaceWidth, FaceHeight, Color.clear,
            stretch: true, finish: GMMenuDressingArt.Finish.Additive);
        burstGlow = ironStyle.Dress(face, GMMenuDressingArt.Piece.Glow, 0, 0, FaceWidth, FaceHeight, Color.clear,
            stretch: true, finish: GMMenuDressingArt.Finish.Additive);
        foreach (var glow in new[] { burstGlow, legendaryGlow })
        {
            var r = glow.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = Vector2.one * .5f;
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = new Vector2(FaceWidth, FaceHeight);
            glow.enabled = false;
        }
        edgeGlow = GMMenuStyle.Layer(face, frame.sprite, Color.clear, true, GMMenuStyle.OuterTrimScale);
        edgeGlow.name = "Rarity frame flare";
        edgeGlow.material = ironStyle.Dressing.MaterialFor(GMMenuDressingArt.Finish.Halo);
        edgeGlow.enabled = false;
        var edges = GMMenuStyle.Node(transform, "Card motes", 0, 0, FaceWidth, FaceHeight);
        GMMenuStyle.Stretch(edges);
        edges.gameObject.AddComponent<Canvas>();
        motes = new RawImage[BurstMotes];
        for (int i = 0; i < motes.Length; i++)
        {
            var rect = GMMenuStyle.Node(edges, "Edge mote", 0, 0, 4, 4);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            var mote = motes[i] = rect.gameObject.AddComponent<RawImage>();
            mote.raycastTarget = false;
            mote.material = additive;
            mote.enabled = false;
        }
    }

    void ResetFaceMotion()
    {
        focusAmount = 0;
        focusAt = sweepAt = -10;
        highlighted = landed = false;
        nextIdleSweep = 4 + index * .42f;
        face.localScale = socket.localScale = Vector3.one;
        faceGroup.alpha = 0;
        frameLight.color = Color.clear;
        faceSweep.gameObject.SetActive(false);
        burstGlow.enabled = legendaryGlow.enabled = edgeGlow.enabled = false;
        icon.enabled = true;
        foreach (var half in sweepHalves) half.color = A(GMMenuStyle.Parchment, .16f);
        if (focusMark) focusMark.gameObject.SetActive(false);
        foreach (var mote in motes)
        {
            mote.enabled = false;
            mote.texture = InkDomain == Domain.Bone ? art.dust : art.spark;
        }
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
        if (focusMark) focusMark.gameObject.SetActive(highlighted);
        focusAmount = Mathf.MoveTowards(focusAmount, highlighted ? 1f : 0f, dt / .10f);
        float appear = Mathf.Clamp01(t / LandingTime);
        float rise = 1 - (1 - appear) * (1 - appear);
        faceGroup.alpha = appear;
        face.anchoredPosition = Vector2.up * (12 * focusAmount - 40 * (1 - rise));
        face.localScale = Vector3.one * (1 + .04f * focusAmount);
        frameLight.color = A(GMMenuStyle.Gold, .37f * focusAmount);
        float iconLand = Mathf.Clamp01((t - LandingTime - .05f) / .15f);
        float bump = Mathf.Sin(Mathf.Clamp01((t - focusAt) / .25f) * Mathf.PI);
        socket.localScale = Vector3.one * Mathf.Min(1.08f, Mathf.Lerp(.8f, 1, iconLand) + .08f * bump);
        iconGlow.color = A(accent, .18f + .04f * Mathf.Sin(t * (2 * Mathf.PI / 2.4f)));
        if (runeCircle.gameObject.activeSelf) runeCircle.rectTransform.localRotation = Quaternion.Euler(0, 0, t * 6);
        if (previewPip >= 0)
            facePips[previewPip].color = A(GMMenuStyle.Gold, .75f + .25f * Mathf.Sin(t * (2 * Mathf.PI / 1.2f)));
        if (rarity == 2 && t >= nextIdleSweep)
        {
            sweepAt = t;
            nextIdleSweep += 4;
        }
        DrawSweep((t - sweepAt) / .35f);
        if (t >= 0) DrawMotes(t, highlighted ? FocusMotes : IdleMotes, false);
    }

    void DrawSweep(float phase)
    {
        bool active = phase >= 0 && phase < 1;
        if (faceSweep.gameObject.activeSelf != active) faceSweep.gameObject.SetActive(active);
        if (active) faceSweep.anchoredPosition = new Vector2(Mathf.Lerp(-320, 320, phase), 0);
    }

    static float Fraction(float value) => value - Mathf.Floor(value);

    void DrawMotes(float time, int count, bool burst)
    {
        bool falling = InkDomain is Domain.Frost or Domain.Bone;
        bool ember = InkDomain == null;
        Color ink = burst ? BurstInk : rarity == 2 ? GMMenuStyle.Gold : accent;
        for (int i = 0; i < motes.Length; i++)
        {
            var mote = motes[i];
            mote.enabled = i < count;
            if (!mote.enabled) continue;
            float seed = Fraction(i * .75487767f + .17f);
            float side = (i & 1) == 0 ? -1 : 1;
            float life = (ember ? .8f : 2f) + seed * .45f;
            float phase = Fraction(time / life + i * .618034f);
            Vector2 point;
            float alpha;
            var rect = mote.rectTransform;
            if (burst)
            {
                bool vertical = (i & 2) != 0;
                float origin = Fraction((i / 4) * .618034f + (i % 4) * .23f);
                var normal = vertical ? Vector2.up * side : Vector2.right * side;
                var tangent = vertical ? Vector2.right : Vector2.up;
                point = vertical ? new Vector2((origin - .5f) * FaceWidth, side * FaceHeight / 2)
                    : new Vector2(side * FaceWidth / 2, (origin - .5f) * FaceHeight);
                float k = Mathf.Clamp01(time / .5f);
                var heading = normal * (105 + 215 * seed) + tangent * (origin - .5f) * 165;
                point += heading * (1 - (1 - k) * (1 - k));
                float length = Mathf.Lerp(7, 24, seed * seed) * (1 - .55f * k);
                rect.sizeDelta = new Vector2(length, Mathf.Lerp(3, 6, seed));
                rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg);
                alpha = Mathf.Lerp(.65f, 1, seed) * (1 - k) * (1 - k);
            }
            else
            {
                float drift = InkDomain is Domain.Hex or Domain.Bone ? Mathf.Sin(time * 2 + i) * 5 : 0;
                float y = (falling ? 1 - phase : phase) * (FaceHeight - 22) - (FaceHeight - 22) / 2;
                point = new Vector2(side * (FaceWidth / 2 - 7 - seed * 12) + drift, y);
                alpha = faceGroup.alpha * Mathf.Sin(phase * Mathf.PI) * (InkDomain == Domain.Blood ? .42f : .68f);
                rect.sizeDelta = Vector2.one * (3 + 3 * seed);
                rect.localRotation = Quaternion.identity;
            }
            rect.anchoredPosition = face.anchoredPosition + point * face.localScale.x;
            mote.color = A(ink, alpha);
        }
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
            DrawSweep(t / .175f);
            DrawFlash(burstGlow, BurstInk, t, 1.6f, 1f);
            if (rarity == 2) DrawFlash(legendaryGlow, GMMenuStyle.Gold, t, 2.2f, .6f);
            DrawMotes(t, BurstMotes, true);
        }
        else
        {
            face.anchoredPosition = exitStart + Vector2.down * (44 * exit);
            faceGroup.alpha = exitAlpha * (1 - exit) * (1 - exit);
            DrawMotes(t, exit < 1 && exitAlpha > 0 ? IdleMotes : 0, false);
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
