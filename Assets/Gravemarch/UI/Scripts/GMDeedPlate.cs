using System.Collections.Generic;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GMMenuStyle;
using Art = GMDeedsArt.Art;

/// Deeds + Setups A7 (18 Dec): the DEED DONE plate in battle, style B (docs/briefs/deeds_visuals/pieces_b.png top left,
/// pieces.py battle_plate "b"). A torn pennant (Greeble_Banner_05, pointing in from the screen's right edge) in the Deed's
/// Domain cloth with the leather grain, the lit seal, "DEED DONE" and the Path, Lord or bonus name (a Feat shows its
/// sentence). Top right, 36 px down at 1920 x 1080: clear of the objective plate (top left), the boss bar and the
/// announcement band (top centre) and the life bar and skills (bottom). Queued: one at a time, never while the level-up
/// cards, the pause menu or an announcement banner is up. Slides in 0.25 s, holds 3 s, fades 0.4 s. No key hint.
internal sealed class GMDeedPlate : MonoBehaviour
{
    const float Width = 464, NamedHeight = 84, Top = 36, SealSize = 60, TextX = 102, TextW = 330;
    const float SlideIn = .25f, Hold = 3f, FadeOut = .4f;
    static readonly Color GoldInk = GMDeedsScreen.Hex("#F2C25A"), ParchmentInk = GMDeedsScreen.Hex("#F1E3C2");

    static GMDeedPlate instance;
    readonly Queue<DeedDef> queue = new();
    RectTransform plate;
    CanvasGroup group;
    GMMenuStyle style;
    Canvas canvas;
    float shownFor = -1;

    /// A Deed was done: queue its plate when a battle is being fought (Deeds a won battle brings are shown on the
    /// reward screen instead).
    internal static void Enqueue(DeedDef deed)
    {
        if (deed == null || !InBattle) return;
        var plate = Instance;
        if (plate) plate.queue.Enqueue(deed);
    }

    static bool InBattle => Battle.I && !Battle.I.over &&
        GameState.Flow is FlowState.Battle or FlowState.LevelUp or FlowState.Paused;

    static GMDeedPlate Instance
    {
        get
        {
            if (instance) return instance;
            var root = GMUIRoot.Instance;
            if (!root || !root.canvas) return null;
            var host = new GameObject("DEED DONE plate", typeof(RectTransform));
            host.layer = root.canvas.gameObject.layer;
            host.transform.SetParent(root.canvas.transform, false);
            Stretch((RectTransform)host.transform);
            instance = host.AddComponent<GMDeedPlate>();
            instance.canvas = root.canvas;
            instance.style = new GMMenuStyle(root);
            return instance;
        }
    }

    void Update()
    {
        bool fighting = InBattle;
        if (!fighting)
        {
            // The battle is over (or left): the plates still waiting are shown on the reward screen's DEEDS DONE page.
            queue.Clear();
            Clear();
            return;
        }
        var root = GMUIRoot.Instance;
        // Above the battle HUD, under the level-up cards, the pause menu and the result.
        if (root && root.battle && root.battle.transform.parent == transform.parent)
        {
            int above = root.battle.transform.GetSiblingIndex() + (transform.GetSiblingIndex() > root.battle.transform.GetSiblingIndex() ? 1 : 0);
            if (transform.GetSiblingIndex() != above) transform.SetSiblingIndex(above);
        }
        bool open = GameState.Flow == FlowState.Battle;
        if (!plate)
        {
            if (!open || queue.Count == 0 || root && root.banner && root.banner.Announcing) return;
            Build(queue.Dequeue());
            shownFor = 0;
        }
        if (!open)
        {
            group.alpha = 0;   // the cards or the pause menu are up: the plate waits, its clock stopped
            return;
        }
        shownFor += Time.unscaledDeltaTime;
        if (shownFor >= SlideIn + Hold + FadeOut)
        {
            Clear();
            return;
        }
        Paint(shownFor);
    }

    void Paint(float time)
    {
        float k = Scale(canvas);
        plate.localScale = Vector3.one * k;
        float slide = Mathf.Clamp01(time / SlideIn);
        slide = 1 - (1 - slide) * (1 - slide) * (1 - slide);
        plate.anchoredPosition = new Vector2((1 - slide) * Width * k, -Top * k);
        float fade = time > SlideIn + Hold ? 1 - (time - SlideIn - Hold) / FadeOut : 1;
        group.alpha = Mathf.Clamp01(Mathf.Min(slide * 1.6f, fade));
    }

    void Clear()
    {
        if (plate)
        {
            plate.gameObject.SetActive(false);
            Destroy(plate.gameObject);
        }
        plate = null;
        group = null;
        shownFor = -1;
    }

    void Build(DeedDef deed)
    {
        Clear();
        plate = BuildPlate(transform, deed, style);
        group = plate.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = group.interactable = false;
        Paint(0);
    }

    /// The plate for this Deed on parent, anchored to its top-right corner (the caller places and scales it).
    static RectTransform BuildPlate(Transform parent, DeedDef deed, GMMenuStyle style)
    {
        var ward = GMDeedsNews.WardOf(deed);
        var colours = GMDeedsScreen.Colours(ward);
        string name = GMDeedsNews.ShortName(deed);
        bool named = !string.IsNullOrEmpty(name);

        var plate = Node(parent, "Deed plate " + deed.Id, 0, 0, Width, NamedHeight);
        plate.anchorMin = plate.anchorMax = plate.pivot = Vector2.one;

        // The words first (they set the height), then the pennant behind them.
        var words = Node(plate, "Words", 0, 0, Width, NamedHeight);
        var caption = Label(style, words, "DEED DONE", TextX, 6, TextW, 30, 24, GoldInk);
        caption.characterSpacing = 2;
        float height = NamedHeight;
        if (named)
        {
            var title = Label(style, words, name, TextX, 34, TextW, 44, 34, ParchmentInk, true);
            title.characterSpacing = 1;
            GMDeedsScreen.FitHeading(title, 26);
            if (title.GetPreferredValues(name, 9999, 9999).x > TextW + .5f)
            {
                // Still too long at 26: two rows, the plate grows.
                title.textWrappingMode = TextWrappingModes.Normal;
                title.alignment = TextAlignmentOptions.TopLeft;
                float need = Mathf.Ceil(title.GetPreferredValues(name, TextW, 9999).y);
                GMBuildSheet.TL(title.rectTransform, TextX, 34, TextW, need + 4);
                height = Mathf.Max(NamedHeight, 34 + need + 12);
            }
        }
        else
        {
            var sentence = Label(style, words, deed.Sentence, TextX, 36, TextW, 30, 24, ParchmentInk);
            sentence.textWrappingMode = TextWrappingModes.Normal;
            sentence.alignment = TextAlignmentOptions.TopLeft;
            float need = Mathf.Ceil(sentence.GetPreferredValues(deed.Sentence, TextW, 9999).y) + 2;
            GMBuildSheet.TL(sentence.rectTransform, TextX, 36, TextW, need);
            height = Mathf.Max(NamedHeight, 36 + need + 12);
        }
        plate.sizeDelta = new Vector2(Width, height);
        words.sizeDelta = new Vector2(Width, height);

        // Greeble_Banner_05 turned to point left, 9-sliced on its own border (the torn tail keeps its shape), tinted with the
        // Domain's cloth and the card leather's grain clipped to it.
        var cloth = Node(plate, "Pennant", 0, 0, Width, height);
        cloth.SetAsFirstSibling();
        var pennant = GMDeedsScreen.Img(cloth, Art.Pennant, 0, 0, Width, height, colours.cloth, scale: NamedHeight / 512f);
        pennant.rectTransform.pivot = new Vector2(.5f, .5f);
        Stretch(pennant.rectTransform);
        pennant.rectTransform.localScale = new Vector3(-1, 1, 1);
        pennant.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        GMDeedsScreen.Grain(pennant.transform, 0, 0, Width, height);
        GMDeedsScreen.Seal(plate, 64, height / 2, SealSize, ward, GMDeedsScreen.SealState.Lit);
        words.SetAsLastSibling();
        return plate;
    }

    static TMP_Text Label(GMMenuStyle style, Transform parent, string text, float x, float y, float w, float h, float size, Color ink,
        bool heading = false)
    {
        var label = style.Label(parent, text, x, y, w, h, size, ink, heading: heading);
        label.enableAutoSizing = false;
        label.fontSize = label.fontSizeMax = Mathf.Max(24, size);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return label;
    }

#if GM_DEBUG || DEVELOPMENT_BUILD
    // ------------------------------------------------------------------ audits

    /// The headless audit: this Deed's plate fully in, at the top right of host (a 1920 x 1080 node), 36 px down.
    internal static RectTransform BuildForAudit(RectTransform host, DeedDef deed, GMMenuStyle style)
    {
        var plate = BuildPlate(host, deed, style);
        plate.anchoredPosition = new Vector2(0, -Top);
        return plate;
    }
#endif
}
