using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gravemarch.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// Step 2's live portraits (C1, plan section 1.2): the setup picker's LookStage made general, one small lit stage per card
/// far from the hall, each with a real HeroBody dressed as that Loadout will be worn (SetupLooks.DressPreview for the
/// Loadout's armour, GMMusterHall.Dress for his own look) in the hall's battle idle, seen by its own camera into a
/// texture sized from the screen height (about 384 x 576 at 1080p). One stage is built a frame behind the opening fade.
/// Each card's camera renders for a few frames (the idle pose settles), then turns off and its last frame stays on the
/// card; only the chosen card's camera keeps rendering, so he idles live. Locked cards are lit low.
internal sealed partial class GMLoadoutScreen
{
    const int StageLayer = 8;
    /// Frames a new stage renders before its camera turns off: the body takes its idle pose and seats its weapon.
    const int PoseFrames = 4;
    /// Far from the hall (0, 0, 0), the hall busts (-4000, 0, -4000) and the setup picker's stages (-4000, 0, 4000).
    static readonly Vector3 StageOrigin = new(-4400f, 0f, 4400f);

    sealed class CardStage
    {
        public GameObject root;
        public HeroBody body;
        public Camera cam;
        public RenderTexture texture;
        public bool setupLook;
        public int freezeAt;
        /// C5: its place on the stage row and the Lord look it wears (Restage keeps the place; the staff seat follows the look).
        public int index, look;

        public void Release()
        {
            if (cam) cam.targetTexture = null;
            if (texture)
            {
                texture.Release();
                Object.Destroy(texture);
            }
            if (root) Object.Destroy(root);
        }
    }

    readonly Dictionary<string, CardStage> stages = new();
    readonly Dictionary<string, RawImage> pictures = new();

    /// Stages built so far, and how many of their cameras render now (the capture logs it: 1 once the fade is done).
    internal int StageCount => stages.Count;
    internal int StagesLive => stages.Values.Count(s => s != null && s.cam && s.cam.enabled);

    /// True when this card's portrait wears the Loadout's own armour (DressPreview succeeded).
    internal bool WearsLoadoutArmour(string setupId) => stages.TryGetValue(setupId ?? "", out var stage) && stage != null && stage.setupLook;

    IEnumerator OpenStages()
    {
        // The chosen card first, then the others left to right: one stage a frame, behind the opening fade.
        foreach (var card in cards.OrderBy(c => c.setup == selected ? 0 : 1).ThenBy(c => c.slot).ToList())
        {
            if (closing) yield break;
            MakeStage(card, stages.Count);
            yield return null;
        }
        for (int i = 0; i <= PoseFrames; i++) yield return null;
        float t = 0;
        while (t < .3f && !closing)
        {
            t += Time.unscaledDeltaTime;
            fade.alpha = Mathf.Clamp01(t / .3f);
            yield return null;
        }
        fade.alpha = 1;
        fade.blocksRaycasts = fade.interactable = true;
        Ready = true;
    }

    /// The card's picture shows its stage's texture (now, or when the stage is built).
    void BindPicture(string setupId, RawImage picture)
    {
        pictures[setupId] = picture;
        bool has = stages.TryGetValue(setupId, out var stage) && stage != null && stage.texture;
        picture.texture = has ? stage.texture : null;
        picture.enabled = has;
    }

    /// The texture is 2:3; the picture box is cut from its middle (narrower box) or kept from the head down (shorter box).
    static Rect PortraitUv(float w, float h)
    {
        const float texture = 2f / 3f;
        float box = w / Mathf.Max(1f, h);
        if (box < texture)
        {
            float uw = box / texture;
            return new Rect((1 - uw) / 2, 0, uw, 1);
        }
        float uh = texture / box;
        return new Rect(0, (1 - uh) * .35f, 1, uh);
    }

    void MakeStage(Card card, int index)
    {
        var setup = card.setup;
        int wear = StageLook(card); // C5: the chosen card shows the LOOK row's look (a locked one as a preview)
        var stage = new CardStage { root = new GameObject("Loadout stage " + setup.Id), index = index, look = wear };
        var origin = StageOrigin + Vector3.right * 40f * index;
        stage.root.transform.SetPositionAndRotation(origin, Quaternion.identity);
        var holder = new GameObject("Loadout body");
        holder.transform.SetParent(stage.root.transform, false);
        holder.transform.localRotation = Quaternion.Euler(0, 180f + 16f, 0);
        var body = HeroBody.Create(holder.transform, new HeroLook(), StageLayer, true);
        var head = slot?.Runes.Socketed(0);
        var shaft = slot?.Runes.Socketed(1);
        // Always true to what he will wear: the Loadout's armour when worn (or, locked, as a preview); else his own look.
        stage.setupLook = card.armour && SetupLooks.DressPreview(body, hero, setup.Id, wear);
        if (!stage.setupLook) GMMusterHall.Dress(body, heroIndex, wear, head, shaft);
        GMMusterHall.Idle(body, heroIndex);
        body.SetLayer(StageLayer);
        stage.body = body;

        // The picker's warm key, cool rim and low fill (the camera stands on the stage's -z side); lit low when locked.
        float light = card.open && (card.setup != selected || !PreviewLocked) ? 1f : .7f;   // with LowLit (.5) on the picture: about 35-40% of an open card
        Lamp(stage.root.transform, new Vector3(-1.4f, 2.4f, -2.2f), new Color32(255, 220, 184, 255), 14f * light, 7f);
        Lamp(stage.root.transform, new Vector3(1.5f, 2.3f, 1.6f), new Color32(150, 178, 225, 255), 10f * light, 6f);
        Lamp(stage.root.transform, new Vector3(1.2f, .7f, -2f), new Color32(230, 219, 203, 255), 5f * light, 6f);

        // About 384 x 576 at 1080p, from the screen's height, so 720p stays light and 4K stays sharp.
        int high = Mathf.Clamp(Mathf.RoundToInt(576f * Screen.height / 1080f), 288, 1152);
        int wide = Mathf.RoundToInt(high * 2f / 3f);
        stage.texture = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32) { name = "Loadout " + setup.Id, antiAliasing = 4 };
        stage.texture.Create();
        var camGo = new GameObject("Loadout camera");
        camGo.transform.SetParent(stage.root.transform, false);
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.cullingMask = 1 << StageLayer;
        cam.fieldOfView = 25.5f;
        cam.nearClipPlane = .1f;
        cam.farClipPlane = 30f;
        cam.allowHDR = false;
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = false;
        camGo.transform.position = origin + new Vector3(.35f, 1.3f, -6f);
        camGo.transform.LookAt(origin + Vector3.up * 1.1f);
        cam.targetTexture = stage.texture;
        stage.cam = cam;
        stage.freezeAt = Time.frameCount + PoseFrames;
        stages[setup.Id] = stage;
        if (pictures.TryGetValue(setup.Id, out var picture) && picture)
        {
            picture.texture = stage.texture;
            picture.enabled = true;
        }
    }

    static void Lamp(Transform parent, Vector3 local, Color colour, float intensity, float range)
    {
        var go = new GameObject("Loadout light");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = local;
        var lamp = go.AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.color = colour;
        lamp.intensity = intensity;
        lamp.range = range;
        lamp.shadows = LightShadows.None;
        lamp.cullingMask = 1 << StageLayer;
    }

    /// Every frame (Update): the chosen card's camera renders; any other turns off once its pose has settled.
    void UpdateStages()
    {
        string live = selected?.Id;
        foreach (var pair in stages)
        {
            var stage = pair.Value;
            if (stage == null || !stage.cam) continue;
            bool on = pair.Key == live || Time.frameCount < stage.freezeAt;
            if (stage.cam.enabled != on) stage.cam.enabled = on;
        }
    }

    void LateUpdate()
    {
        // The Sorcerer's staff sits in his hand every frame a stage renders, as in the hall (a Loadout look keeps the
        // Lord look's seat; the picker's LateUpdate).
        if (heroIndex != 1) return;
        var catalogue = SorcererCatalogue.Current;
        if (!catalogue || catalogue.looks == null || catalogue.looks.Length == 0) return;
        foreach (var stage in stages.Values)
            if (stage != null && stage.body && stage.cam && stage.cam.enabled)
                stage.body.SeatStaff(catalogue.looks[Mathf.Clamp(stage.look, 0, catalogue.looks.Length - 1)]);
    }

    void ReleaseStages()
    {
        foreach (var stage in stages.Values) stage?.Release();
        stages.Clear();
        pictures.Clear();
    }
}
