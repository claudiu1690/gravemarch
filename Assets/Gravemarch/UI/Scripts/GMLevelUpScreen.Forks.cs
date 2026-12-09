using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class GMLevelUpScreen
{
    const float ForkCardCenterY = 68f;
    const float PairSpacing = 436f, ThirdSpacing = 586f;
    const float ForkFoot = ForkCardCenterY - GMCard.FaceHeight * .5f;
    const float MedallionY = ForkFoot - 130f;
    const float DrawDelay = DealGap + GMCard.LandingTime + .1f;
    const float DrawTime = .3f;

    bool forkHand;
    RectTransform forkPlate, forkMedallion;
    TMP_Text forkTitle;
    Image forkIcon;
    readonly GMForkChain[] forkChains = new GMForkChain[2];
    int forkFocus = -1;
    float forkFocusAt, choiceChainReach;

    void PlaceForkHand()
    {
        forkHand = count >= 2 && offer[0].forkPair && offer[1].forkPair &&
            offer[0].skillId == offer[1].skillId;
        // UI fix 2 (2026-12-09)
        ironWindow.sizeDelta = forkHand ? new Vector2(1538, 928) : new Vector2(1400, PickerHeight);
        ironWindow.anchoredPosition = forkHand ? Vector2.zero : new Vector2(0, 60);
        headerRule.gameObject.SetActive(!forkHand);
        if (!forkHand)
        {
            if (forkPlate) forkPlate.gameObject.SetActive(false);
            if (forkMedallion) forkMedallion.gameObject.SetActive(false);
            foreach (var chain in forkChains) if (chain) chain.gameObject.SetActive(false);
            return;
        }

        float first = -(PairSpacing + (count > 2 ? ThirdSpacing : 0)) * .5f;
        cards[0].PlaceX(first);
        cards[1].PlaceX(first + PairSpacing);
        if (count > 2) cards[2].PlaceX(first + PairSpacing + ThirdSpacing);
        float centre = first + PairSpacing * .5f;

        if (!forkPlate) BuildForkArt();
        forkPlate.gameObject.SetActive(true);
        forkMedallion.gameObject.SetActive(true);
        forkPlate.anchoredPosition = new Vector2(centre, ForkCardCenterY + GMCard.FaceHeight * .5f + 52f);
        forkTitle.text = offer[0].subtitle.ToUpperInvariant() + " · choose your path";
        forkIcon.sprite = offer[0].icon;
        forkMedallion.anchoredPosition = new Vector2(centre, MedallionY);

        var args = System.Environment.GetCommandLineArgs();
        int arg = System.Array.IndexOf(args, "-forkline");
        int candidate = arg >= 0 && arg + 1 < args.Length && int.TryParse(args[arg + 1], out int choice) &&
            choice is >= 1 and <= 3 ? choice - 1 : 2; // Owner picked line 3, the heavy chain (2026-12-07).
#if GM_SANDBOX
        if (Gravemarch.Core.SandboxArena.ForkLineSelection is int line) candidate = line - 1;
#endif
        Sprite strip = art.ForkChain(candidate);
        for (int i = 0; i < forkChains.Length; i++)
        {
            var chain = forkChains[i];
            chain.gameObject.SetActive(strip);
            if (!strip) continue;
            float direction = i == 0 ? -1f : 1f;
            Vector2 start = new Vector2(centre + direction * 45f, MedallionY + 45f);
            Vector2 end = new Vector2(first + i * PairSpacing, ForkFoot);
            chain.SetCurve(strip, candidate == 2, start, end, direction);
        }
        forkFocus = -1;
    }

    void BuildForkArt()
    {
        const float span = PairSpacing + GMCard.FaceWidth;
        forkPlate = GMMenuStyle.Node(ironWindow, "Fork caption plate", 0, 0, span, 76);
        Centre(forkPlate);
        ironStyle.Bar(forkPlate, GMMenuStyle.Brass);
        forkTitle = ironStyle.Label(forkPlate, "", 24, 0, span - 48, 76, 31, center: true);
        forkTitle.enableAutoSizing = true;
        forkTitle.fontSizeMin = 22;
        forkTitle.fontSizeMax = 31;
        forkTitle.textWrappingMode = TextWrappingModes.NoWrap;
        forkTitle.overflowMode = TextOverflowModes.Truncate;

        for (int i = 0; i < forkChains.Length; i++)
        {
            var node = GMMenuStyle.Node(ironWindow, i == 0 ? "Left fork chain" : "Right fork chain", 0, 0, 1538, 960);
            Centre(node);
            var chain = forkChains[i] = node.gameObject.AddComponent<GMForkChain>();
            chain.raycastTarget = false;
        }
        forkMedallion = GMMenuStyle.Node(ironWindow, "Fork skill medallion", 0, 0, 162, 162);
        Centre(forkMedallion);
        GMMenuStyle.Layer(forkMedallion, art.diamondBack, GMMenuStyle.Recess);
        GMMenuStyle.Layer(forkMedallion, art.diamond, GMMenuStyle.Brass);
        forkIcon = GMMenuStyle.Picture(forkMedallion, null, 33, 33, 96, 96, Color.white);
        forkIcon.preserveAspect = true;

        static void Centre(RectTransform node)
        {
            node.anchorMin = node.anchorMax = node.pivot = Vector2.one * .5f;
        }
    }

    void PaintFork(int focusIndex, float elapsed = -1f)
    {
        if (!forkHand) return;
        if (elapsed < 0)
            for (int i = 0; i < count; i++) cards[i].PaintForkFrameFocus();
        float reach = ForkReveal(t);
        if (elapsed < 0 && forkFocus != focusIndex)
        {
            forkFocus = focusIndex;
            forkFocusAt = Mathf.Max(t, DrawDelay);
        }
        if (elapsed < 0) choiceChainReach = reach;
        for (int i = 0; i < forkChains.Length; i++)
        {
            var chain = forkChains[i];
            if (!chain.isActiveAndEnabled) continue;
            if (elapsed >= 0)
            {
                bool retract = chosen == 2;
                bool burning = !retract && chosen != i;
                float left = choiceChainReach * (1f - Mathf.Clamp01(elapsed / (retract ? .2f : .35f)));
                chain.Paint(retract || burning ? left : 1f, 1f, chosen == i ? 1.25f : 1f, -1f, burning);
            }
            else
            {
                bool focused = focusIndex == i;
                float glint = (t - forkFocusAt) / .4f;
                chain.Paint(reach, focusIndex is 0 or 1 && !focused ? .35f : 1f,
                    focused ? 1.25f : 1f, focused && glint is >= 0 and <= 1 ? glint : -1f, false);
            }
        }
    }

    static float ForkReveal(float time)
    {
        float remaining = 1f - Mathf.Clamp01((time - DrawDelay) / DrawTime);
        return 1f - remaining * remaining * remaining;
    }
}

public partial class GMCard
{
    internal void PaintForkFrameFocus()
    {
        // PresentFace has already painted the frame halo. Suppress the generic
        // sweep and selection brackets while the fork hand is on screen.
        if (focusMark && focusMark.gameObject.activeSelf) focusMark.gameObject.SetActive(false);
        DrawSweep(faceSweep, -1f);
        DrawSweep(rareFrameSweep, -1f);
        DrawSweep(rareKindSweep, -1f);
    }
}

internal sealed class GMForkChain : MaskableGraphic
{
    const int Steps = 48;
    const float Width = 24f;
    readonly Vector2[] centres = new Vector2[Steps + 1], normals = new Vector2[Steps + 1];
    readonly float[] distances = new float[Steps + 1];
    Sprite strip;
    bool turned;
    Rect uv;
    float length, tile, reach, opacity, brightness, glint;
    bool burn;

    public override Texture mainTexture => strip ? strip.texture : base.mainTexture;

    internal void SetCurve(Sprite sprite, bool vertical, Vector2 start, Vector2 end, float sign)
    {
        strip = sprite;
        turned = vertical;
        var rect = sprite.rect;
        var texture = sprite.texture;
        uv = new Rect(rect.x / texture.width, rect.y / texture.height, rect.width / texture.width, rect.height / texture.height);
        tile = Width * (vertical ? rect.height / rect.width : rect.width / rect.height);
        Vector2 a = start + Vector2.right * (100f * sign);
        Vector2 b = end - Vector2.up * 78f;
        for (int i = 0; i <= Steps; i++)
        {
            float t = i / (float)Steps, u = 1f - t;
            centres[i] = start * (u * u * u) + a * (3 * u * u * t) + b * (3 * u * t * t) + end * (t * t * t);
            Vector2 tangent = ((a - start) * (u * u) + (b - a) * (2 * u * t) + (end - b) * (t * t)).normalized;
            normals[i] = new Vector2(-tangent.y, tangent.x) * (Width * .5f);
            distances[i] = i == 0 ? 0f : distances[i - 1] + Vector2.Distance(centres[i], centres[i - 1]);
        }
        length = distances[Steps];
        SetMaterialDirty();
        SetVerticesDirty();
    }

    internal void Paint(float visible, float alpha, float boost, float movingGlint, bool burning)
    {
        if (reach == visible && opacity == alpha && brightness == boost && glint == movingGlint && burn == burning) return;
        reach = visible; opacity = alpha; brightness = boost; glint = movingGlint; burn = burning;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!strip || reach <= 0f) return;
        float tip = reach * length;
        for (int i = 0; i < Steps && distances[i] < tip; i++)
        {
            float start = distances[i], end = Mathf.Min(distances[i + 1], tip);
            float seam = (Mathf.Floor(start / tile) + 1f) * tile;
            if (seam > start && seam < end)
            {
                Quad(mesh, i, start, seam, seam - tile);
                Quad(mesh, i, seam, end, seam);
            }
            else Quad(mesh, i, start, end, seam - tile);
        }
    }

    void Quad(VertexHelper mesh, int segment, float start, float end, float tileStart)
    {
        int first = mesh.currentVertCount;
        AddEdge(mesh, segment, start, tileStart);
        AddEdge(mesh, segment, end, tileStart);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first + 1, first + 3, first + 2);
    }

    void AddEdge(VertexHelper mesh, int segment, float distance, float tileStart)
    {
        float p = Mathf.InverseLerp(distances[segment], distances[segment + 1], distance);
        Vector2 centre = Vector2.Lerp(centres[segment], centres[segment + 1], p);
        Vector2 normal = Vector2.Lerp(normals[segment], normals[segment + 1], p);
        float along = Mathf.Clamp01((distance - tileStart) / tile);
        float toTip = reach * length - distance;
        float sheen = glint < 0f ? 0f : Mathf.Clamp01(1f - Mathf.Abs(glint * length - distance) / 22f);
        float hot = burn ? Mathf.Clamp01(1f - toTip / 22f) : 0f;
        // A cool steel tint subdues the painted red inside the links.
        Color steel = new Color(.65f, .78f, .80f) * (brightness + .35f * sheen);
        Color ink = Color.Lerp(steel, new Color(1f, .72f, .36f), hot);
        ink.a = opacity * (burn ? Mathf.Clamp01(toTip / 8f) : 1f);
        Vector2 low = turned ? new Vector2(uv.xMin, Mathf.Lerp(uv.yMin, uv.yMax, along)) :
            new Vector2(Mathf.Lerp(uv.xMin, uv.xMax, along), uv.yMin);
        Vector2 high = turned ? new Vector2(uv.xMax, low.y) : new Vector2(low.x, uv.yMax);
        mesh.AddVert(centre - normal, ink, low);
        mesh.AddVert(centre + normal, ink, high);
    }
}
