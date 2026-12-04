using System;
using System.Collections;
using System.Collections.Generic;
#if GM_SANDBOX
using System.IO;
#endif
using System.Linq;
using Gravemarch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using static GMMenuStyle;

// Geometry is authored top-left in the same 1920 x 1080 space as the conquest UI.
[DefaultExecutionOrder(-150)]
internal sealed class GMMarchMap : MonoBehaviour
{
    const float CardWidth = 440, CardHeight = 432, Padding = 28, Inside = 384;
    const float HalfFade = .2f, OpeningSeconds = 1.6f, GateDrop = 40;
    const float FogRollSeconds = .6f;
    const float RoadDrawSeconds = .6f;
    const float PlateGap = 8, ChipOverlap = 6;
    const float HideInset = .024f; // The painted stitching sits inside the mesh edge.
    const float WheelFactor = 1.15f, MaxZoomFactor = 2.2f, RoadHomeFactor = 1.65f;
    static readonly Color LordRed = GMMapWords.Red;
    static readonly Vector2[] Anchors = {
        new(.30f, .14f), new(.37f, .21f), new(.44f, .29f), new(.50f, .36f), new(.50f, .43f),
        new(.47f, .51f), new(.44f, .58f), new(.53f, .69f), new(.50f, .76f)
    };
    static readonly int KeepStep = Anchors.Length - 1;
    static readonly Vector2 Home = new(960, 540);
    static readonly Vector2 KeepRest = new(750, 540);
    // At the fitted Keep crop, leave the lower-left plate clear and give the gate approach its own lane.
    static readonly Vector2[] KeepApproach = {
        new(630, 946), new(560, 834), new(367, 774), new(260, 746),
        new(184, 625), new(305, 548), new(475, 720), new(645, 675)
    };
    static readonly Rect RoadFrame = new(0, 0, 1920, 1080);
    static readonly Rect Header = new(560, 22, 800, 150), BuildPlate = new(40, 828, 460, 230),
        MenuButton = new(40, 45, 320, 64), BuildButton = new(1420, 962, 460, 64),
        HomeButton = new(780, 994, 360, 64), Verdict = new(535, 360, 850, 408),
        KeepVerdict = new(995, 426, 850, 408);
    static readonly Rect[] FixedPlates = { Header, BuildPlate, MenuButton, BuildButton, HomeButton };

    sealed class Site
    {
        internal int step, side;
        internal Vector2 p;
        internal RectTransform token, label;
        internal Image rim;
        internal float size;
        internal bool open, current, keep, distant, dim;
    }

    sealed class Link
    {
        internal Site from, to;
        internal MarchRoad road;
        internal int choice = -1;
    }

    sealed class Choice
    {
        internal MarchRun.Node field;
        internal Site site;
        internal RectTransform card, chip, badge;
        internal CanvasGroup cardOpacity, chipOpacity, sealOpacity;
        internal Image frame, chipFrame, rim, glow, sweep;
        internal GMMenuButton button;
        internal float focusAt = -99;
    }

    readonly List<Site> sites = new();
    readonly List<Link> links = new();
    readonly List<(Site from, int to, MarchRoad road)> overviewLinks = new();
    readonly List<Vector2> keepRoof = new();
    Matrix4x4 projection;
    Bounds hideBounds;
    MeshRenderer hideSource;
    GameObject extendedHide, mapTable;
    bool tableWasActive;
    Transform gate;
    GameObject mist;
    GameObject keepLights;
    MarchHideVignette hideVignette;
    MarchLanternFog fog;
    Vector2 gatePoint, hideNW, hideNE, hideSW, hideSE, centre, overview, easeFrom, easeTo, pressPixel, zoomPin, zoomPointer;
    float nearZoom, farZoom, homeZoom, fittedKeepZoom, zoom, zoomFrom, zoomGoal, zoomAt, easeAt, easeDuration;
    float sidePadding;
    float roofTop, roofLeft, roofRight;
    bool panning, dragging, easing, zooming, resultView, opening;
    ButtonControl panButton;
    int dragEnd;
    Vector2Int viewport;

    GMMenuStyle style;
    GMUIRoot root;
    Canvas canvas;
    RectTransform page, roadView, chipView;
    Image curtain;
    Coroutine reveal;
    Camera framedCamera;
    Texture2D fields;
    TMP_FontAsset displayFace, bodyFace;
    Choice[] choices;
    TMP_Text buildPoints, buildBonus;
    int focus, openedFrame;
    float fogRollAt;
    float roadDrawAt = float.NegativeInfinity;
    float departureAt = -99;
    int departing = -1;
    internal bool Opening => opening;
    internal RectTransform Page => page;
    internal bool TakenVisible { get; private set; }
    internal float RoadDrawProgress => Mathf.Clamp01((Time.unscaledTime - roadDrawAt) / RoadDrawSeconds);
#if (GM_DEBUG || DEBUG) && !UNITY_EDITOR && !GM_SANDBOX
    internal bool AuditInputActive { get; set; }
    internal bool Zooming => zooming;
    internal float AuditZoom => zoom;
    internal Vector2 AuditCentre => centre;
    internal Vector2 AuditZoomRange => new(farZoom, nearZoom);
#endif

    internal static GMMarchMap Install(GMUIRoot root)
    {
        var map = root.gameObject.AddComponent<GMMarchMap>();
        map.root = root;
        map.canvas = root.canvas;
        map.style = new GMMenuStyle(root);
        map.fields = Resources.Load<Texture2D>("MarchFields");
        // The boot prefab already references both kit faces, including on older sandbox prefabs.
        var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        map.displayFace = fonts.FirstOrDefault(font => font.name == "LTMuseum-Bold SDF");
        map.bodyFace = fonts.FirstOrDefault(font => font.name == "MarkaziText-SemiBold SDF");
        return map;
    }

    void BeginPage()
    {
        Hide();
        page = Node(canvas.transform, "March", 0, 0, 1920, 1080);
        page.anchorMin = page.anchorMax = page.pivot = Vector2.one * .5f;
        page.anchoredPosition = Vector2.zero;
        page.localScale = Vector3.one * Scale(canvas);
        openedFrame = Time.frameCount;
    }

    internal void Hide()
    {
        if (framedCamera) framedCamera.ResetProjectionMatrix();
        framedCamera = null;
        keepRoof.Clear();
        if (extendedHide)
        {
            extendedHide.SetActive(false);
            Destroy(extendedHide.GetComponent<MeshFilter>().sharedMesh);
            Destroy(extendedHide);
        }
        if (hideSource) hideSource.enabled = true;
        if (mapTable) mapTable.SetActive(tableWasActive);
        hideSource = null;
        mapTable = null;
        if (mist) { mist.SetActive(false); Destroy(mist); }
        if (keepLights) { keepLights.SetActive(false); Destroy(keepLights); }
        gate = null;
        roadView = chipView = null;
        hideVignette = null;
        fog = null;
        if (root.pause) root.pause.CloseRoad();
        sites.Clear();
        links.Clear();
        overviewLinks.Clear();
        panning = dragging = easing = zooming = opening = false;
        panButton = null;
        dragEnd = -1;
        TakenVisible = false;
        roadDrawAt = float.NegativeInfinity;
        choices = null;
        buildPoints = buildBonus = null;
        departing = -1;
        if (!page) return;
        page.gameObject.SetActive(false);
        Destroy(page.gameObject);
        page = null;
    }

    internal IEnumerator FadeOut(int chosen = -1)
    {
        if (chosen >= 0) FinishRoadDraw();
        if (chosen >= 0 && choices?.Length == 2)
        {
            departing = 1 - chosen;
            departureAt = Time.unscaledTime;
            UpdateChoices();
        }
        if (reveal != null) StopCoroutine(reveal);
        if (!curtain)
        {
            var layer = Node(canvas.transform, "March fade", 0, 0, 0, 0);
            Stretch(layer);
            curtain = Layer(layer, style.Art.oak, Color.clear, true);
            // The parchment sprite has feathered edges. Overscan at every resolution.
            curtain.rectTransform.offsetMin = Vector2.one * -120;
            curtain.rectTransform.offsetMax = Vector2.one * 120;
        }
        curtain.transform.parent.SetAsLastSibling();
        if (departing >= 0) yield return new WaitForSecondsRealtime(.2f);
        yield return Fade(curtain.color.a, 1f);
    }

    internal void Reveal()
    {
        if (!curtain) return;
        if (reveal != null) StopCoroutine(reveal);
        curtain.transform.parent.SetAsLastSibling();
        reveal = StartCoroutine(Fade(1, 0));
    }

    IEnumerator Fade(float from, float to)
    {
        float start = Time.unscaledTime;
        Color ink = new Color32(7, 8, 11, 255);
        do
        {
            float t = Mathf.Clamp01((Time.unscaledTime - start) / HalfFade);
            curtain.color = WithAlpha(ink, Mathf.Lerp(from, to, t));
            if (t >= 1f) break;
            yield return null;
        } while (true);
        reveal = null;
    }

    void Update()
    {
        if (!page) return;
        page.localScale = Vector3.one * Scale(canvas);
        UpdateChoices();
        if (GM.I.LoadingScene) return;
        bool roadOverlay = root.pause && root.pause.RoadOpen;
        bool route = GameState.Flow == FlowState.MarchRoute;
        if (roadView && (viewport.x != Screen.width || viewport.y != Screen.height))
            ResizeView();
        if (roadOverlay) return;
        var kb = Keyboard.current;
        if (opening && Time.frameCount != openedFrame && SkipPressed(kb)) EndOpening();
        if (route && RoadDrawProgress < 1 && SkipPressed(kb)) FinishRoadDraw();
        if (GameState.Flow == FlowState.MarchResult && openedFrame != Time.frameCount)
        {
            bool noSelection = !EventSystem.current || !EventSystem.current.currentSelectedGameObject;
            bool submit = kb?.enterKey.wasPressedThisFrame == true || Gamepad.current?.buttonSouth.wasPressedThisFrame == true;
            if (kb?.rKey.wasPressedThisFrame == true || (noSelection && submit)) GM.I.RestartMarch();
        }
        if (!route) return;
        UpdateView();
        PaintFog();
        if (kb?.digit1Key.wasPressedThisFrame == true) GM.I.ChooseMarchNode(0);
        else if (kb?.digit2Key.wasPressedThisFrame == true) GM.I.ChooseMarchNode(1);
        else if (kb?.spaceKey.wasPressedThisFrame == true) LookAtStep(MarchRun.Stage + 1);
        else if (kb?.gKey.wasPressedThisFrame == true) OpenRunes();
        else if (kb?.tabKey.wasPressedThisFrame == true) OpenBuild(0);
        else if (choices.Length == 2 && (kb?.leftArrowKey.wasPressedThisFrame == true ||
            Gamepad.current?.dpad.left.wasPressedThisFrame == true)) FocusFromKeyboard(0);
        else if (choices.Length == 2 && (kb?.rightArrowKey.wasPressedThisFrame == true ||
            Gamepad.current?.dpad.right.wasPressedThisFrame == true)) FocusFromKeyboard(1);
    }

#if GM_SANDBOX
    internal void ShowMenu(Action march, Action training)
    {
        BeginPage();
        var panel = style.Window(page, "Sandbox menu", Small);
        style.Title(panel, "GRAVEMARCH", 160, 42, 440, 70, WindowTitleSize);
        style.Button(panel, "The March", 130, 156, 500, march, primary: true);
        style.Button(panel, "Knight sandbox", 130, 246, 500, () => { Hide(); training(); });
    }
#endif

    RectTransform Plate(RectTransform parent, string name, float x, float y, float w, float h) =>
        style.Panel(parent, name, x, y, w, h, Iron, style.Art.oak);

    TMP_Text Text(RectTransform parent, string text, float x, float y, float w, float h, float size = BodySize,
        Color? ink = null, bool heading = false, bool center = false, bool wrap = false)
    {
        var label = style.Label(parent, text, x, y, w, h, size, ink, center, heading);
        var font = heading ? displayFace : bodyFace;
        if (font && font != label.font)
        {
            label.font = font;
            label.fontSharedMaterial = style.Dressing.TextPreset(font);
        }
        label.enableAutoSizing = true;
        label.fontSizeMin = Mathf.Min(size, CaptionSize);
        label.fontSizeMax = size;
        label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        return label;
    }

    GMMenuButton Button(RectTransform parent, string caption, float x, float y, float w, Action action) =>
        style.Button(parent, caption, x, y, w, action, height: 64);

    void Backdrop()
    {
        var map = FindAnyObjectByType<ConquestMap>();
        if (map)
        {
            foreach (var group in new[] { "Provinces", "Lights", "Fx" })
                map.transform.Find(group)?.gameObject.SetActive(false);
            var terrain = map.transform.Find("Terrain/MapTerrain")?.GetComponent<MeshRenderer>();
            if (terrain)
            {
                // The conquest hide also has the twenty seals painted into its albedo.
                // Override this scene's renderer so the shared conquest material stays intact.
                var hide = new MaterialPropertyBlock();
                terrain.GetPropertyBlock(hide);
                hide.SetTexture("_BaseMap", Resources.Load<Texture2D>("MarchHide"));
                hide.SetColor("_BaseColor", new Color(.8f, .8f, .8f, 1f));
                framedCamera = GM.I.cam;
                hideBounds = terrain.bounds;
                ExtendHide(terrain, hide);
                mapTable = map.transform.Find("Table")?.gameObject;
                if (mapTable)
                {
                    tableWasActive = mapTable.activeSelf;
                    mapTable.SetActive(false);
                }
                gate = map.transform.Find("Miniatures/SM_Bld_Wall_L_Gate_02");
                if (gate) LightKeep();
            }
        }
        Layer(page, style.Art.oak, WithAlpha(Color.black, .20f), true);
        if (framedCamera)
        {
            hideVignette = Node(page, "Hide side vignette", 0, 0, 1920, 1080).gameObject.AddComponent<MarchHideVignette>();
            hideVignette.raycastTarget = false;
        }
        Layer(page, style.Art.vignette, WithAlpha(Color.black, .54f));
    }

    void ExtendHide(MeshRenderer terrain, MaterialPropertyBlock paint)
    {
        var source = terrain.GetComponent<MeshFilter>().sharedMesh;
        var mesh = Instantiate(source);
        var vertices = source.vertices;
        float south = source.bounds.min.z, north = source.bounds.max.z;
        for (int i = 0; i < vertices.Length; i++)
            vertices[i].z = HideZ(vertices[i].z, south, north);
        mesh.vertices = vertices;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        // The source is statically batched. Use a separate renderer so its mesh and collider stay intact.
        extendedHide = new GameObject("March hide");
        extendedHide.transform.SetParent(terrain.transform, false);
        extendedHide.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = extendedHide.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = terrain.sharedMaterials;
        renderer.SetPropertyBlock(paint);
        renderer.renderingLayerMask = terrain.renderingLayerMask;
        hideSource = terrain;
        terrain.enabled = false;
    }

    // Stretch only the outer areas of the existing hide to provide map around the castle
    // and space for the full lantern road in the far view. The authored anchors stay put.
    static float HideZ(float z, float south, float north)
    {
        float v = Mathf.InverseLerp(south, north, z);
        return z - 10 * Mathf.Clamp01((.10f - v) / .10f) + 29 * Mathf.Clamp01((v - .87f) / .13f);
    }

    Vector3 GateThreshold()
    {
        var door = gate.Find("SM_Bld_Wall_L_Gate_02_Door_01");
        return door ? new Vector3(door.position.x, gate.position.y, door.position.z) : gate.position;
    }

    void LightKeep()
    {
        keepLights = new GameObject("Pale Keep fires");
        keepLights.transform.position = GateThreshold();
        foreach (float x in new[] { -3f, 0, 3f })
        {
            var fire = new GameObject("Keep fire");
            fire.transform.SetParent(keepLights.transform, false);
            fire.transform.localPosition = new Vector3(x, 2.7f, 2);
            var light = fire.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = LordRed;
            light.range = 7;
            light.intensity = 4;
        }
    }

    void StartMist()
    {
        var source = style.Dressing.MarchMist;
        if (!source || !framedCamera) return;
        mist = Instantiate(source);
        mist.name = "Lantern mist (FX_Fog_Small_01)";
        foreach (var particles in mist.GetComponentsInChildren<ParticleSystem>())
        {
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.startColor = (Color)new Color32(80, 68, 130, 75);
            main.simulationSpeed = .23f;
            main.useUnscaledTime = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            particles.Play();
        }
        mist.transform.localScale = new Vector3(3.2f, 1, 1.1f);
    }

    internal void ShowTaken(string reward, string lookReward = null)
    {
        BeginPage();
        var field = MarchRun.Current;
        var line = Plate(page, "Field taken", 408, 186, 1104, lookReward == null ? 94 : 150);
        Text(line, field.Name.ToUpperInvariant() + " TAKEN  ·  " + Ink(reward, DomainInk(field.Domain)),
            42, 12, 1020, 70, WindowTitleSize, Gold, heading: true, center: true);
        if (!string.IsNullOrEmpty(lookReward))
            Text(line, lookReward, 42, 84, 1020, 52, BodySize, Parchment, center: true);
        TakenVisible = true;
    }

    internal void ShowRoute(bool firstLook = false)
    {
        // The field-taken page precedes the fresh post-battle map and is consumed by BeginPage.
        bool drawRoads = TakenVisible;
        BeginPage();
        Backdrop();
        int next = MarchRun.Stage + 1;
        choices = new Choice[MarchRun.Route[next].Length];
        for (int i = 0; i < choices.Length; i++)
            choices[i] = new Choice { field = MarchRun.NodeAt(next, i) };
        fogRollAt = Time.unscaledTime;
        if (drawRoads) roadDrawAt = fogRollAt;
        DrawRoute(false, false, firstLook);
        DrawHeader(next, true);
        var build = Plate(page, "Your build", BuildPlate.x, BuildPlate.y, BuildPlate.width, BuildPlate.height);
        Hit(build);
        Text(build, "YOUR BUILD", Padding, 24, Inside, 42, PanelTitleSize, heading: true);
        int skills = GameState.Skills.Count(skill => !string.IsNullOrEmpty(skill?.id));
        string name = GM.I.campaign.look?.name;
        Text(build, $"{(string.IsNullOrWhiteSpace(name) ? "Knight" : name)} · Level {GameState.Level} · {skills} {(skills == 1 ? "skill" : "skills")}",
            Padding, 67, Inside, 37);
        buildPoints = Text(build, "", Padding, 110, Inside, 40, CaptionSize);
        buildBonus = Text(build, "", Padding, 152, Inside, 60, CaptionSize, wrap: true);
        style.Button(page, "Main menu", MenuButton.x, MenuButton.y, MenuButton.width,
            GameRequests.QuitToTitle.Invoke, height: MenuButton.height, icon: GMMenuDressingArt.Piece.Flag);
        Button(page, "Your build (Tab)", BuildButton.x, BuildButton.y, BuildButton.width, () => OpenBuild(0));
        Button(page, "My position (Space)", HomeButton.x, HomeButton.y, HomeButton.width, () => LookAtStep(next));
        // A chip can be clicked even when its socket is behind a fixed plate.
        chipView.SetAsLastSibling();
        FocusChoice(Mathf.Clamp(focus, 0, choices.Length - 1));
    }

    void DrawHeader(int next, bool interactive)
    {
        var header = Plate(page, "Next battle", Header.x, Header.y, Header.width, Header.height);
        Hit(header);
        style.PanelCap(header);
        Text(header, "THE MARCH", 40, 12, 720, 45, WindowTitleSize, heading: true, center: true);
        for (int i = 0; i < Anchors.Length; i++)
        {
            int step = i;
            var kind = MarchRun.Route[i][0].Kind;
            Color ink = kind != MarchRun.StepKind.Battle ? LordRed : i < next ? Gold : Parchment;
            float size = kind == MarchRun.StepKind.Keep ? 48 : 36;
            var pip = Node(header, "Step " + (i + 1), 400 + (i - 4) * 64 - 28, 54, 56, 48);
            Hit(pip);
            if (i == next) Picture(pip, root.battle.sigilReadyGlow.sprite, -8, -12, 72, 72, WithAlpha(Parchment, .7f));
            Picture(pip, style.Art.pip, (56 - size) / 2, (48 - size) / 2, size, size,
                WithAlpha(ink, i <= next ? 1f : kind == MarchRun.StepKind.Battle ? .35f : .65f));
            if (!interactive) continue;
            var button = pip.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => LookAtStep(step));
        }
        int battles = 0;
        while (next + battles < Anchors.Length && MarchRun.Route[next + battles][0].Kind == MarchRun.StepKind.Battle)
            battles++;
        string ahead = !interactive ? "The march is over" : choices[0].field.Keep ? "Final battle" : battles == 0 ? "A Lord stands in your way" :
            battles + (battles == 1 ? " battle" : " battles") + " to the next Lord";
        Text(header, $"Step {next + 1} of {Anchors.Length}  ·  {ahead}", 32, 99, 736, 35, CaptionSize, Muted, center: true);
    }

    // Work in the authored camera's projected hide plane. Applying the same crop to the 3D
    // projection and the UI points keeps a grabbed texel under the mouse, including in perspective.
    float PixelScale => Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
    Vector2 ViewHalf => new Vector2(Screen.width, Screen.height) / (2 * PixelScale);
    Vector2 ToPage(Vector2 pixel) => new(960 + (pixel.x - Screen.width * .5f) / PixelScale,
        540 - (pixel.y - Screen.height * .5f) / PixelScale);
    Vector2 BasePoint(Vector3 world)
    {
        Vector4 clip = projection * (framedCamera.worldToCameraMatrix * new Vector4(world.x, world.y, world.z, 1));
        return new Vector2(clip.x * Screen.width, -clip.y * Screen.height) / (2 * clip.w * PixelScale);
    }

    Vector3 HidePoint(Vector2 uv) => new(Mathf.Lerp(hideBounds.min.x, hideBounds.max.x, uv.x), 0,
        Mathf.Lerp(hideBounds.min.z, hideBounds.max.z, uv.y));

    Vector3 HideEdge(Vector2 uv)
    {
        var p = HidePoint(uv);
        if (extendedHide) p.z = HideZ(p.z, hideBounds.min.z, hideBounds.max.z);
        return p;
    }

    Vector2 BasePoint(Vector2 uv) => framedCamera ? BasePoint(HidePoint(uv)) : new Vector2(1600 * (uv.x - .5f), 500 - 1000 * uv.y);
    Vector2 EdgePoint(float u, float v) => framedCamera ? BasePoint(HideEdge(new Vector2(u, v))) : BasePoint(new Vector2(u, v));
    Vector2 Anchor(int step) => step == KeepStep
        ? gatePoint + Vector2.up * (GateDrop / fittedKeepZoom)
        : BasePoint(Anchors[step]);
    float Blend => Mathf.InverseLerp(farZoom, homeZoom, zoom);
    Vector2 ViewScale => new(zoom, zoom);
    bool AtKeep => resultView ? MarchRun.Stage == KeepStep : choices != null && choices[0].field.Keep;
    bool OverviewRoad => Blend < .6f;

    Vector2 Position(int step, int side)
    {
        Vector2 p = Home + Vector2.Scale(Anchor(step) - centre, ViewScale);
        if (side >= 0 && MarchRun.Route[step].Length == 2)
        {
            bool open = !resultView && step == MarchRun.Stage + 1;
            p.x += (side == 0 ? -1 : 1) * (open ? 275 : 95) * zoom / homeZoom;
            if (step == 1) p.y -= 54 * (1 - Blend);
        }
        return p;
    }

    void MeasureView(int step)
    {
        viewport = new Vector2Int(Screen.width, Screen.height);
        if (framedCamera)
        {
            framedCamera.ResetProjectionMatrix();
            projection = framedCamera.projectionMatrix;
        }
        Vector3 threshold = gate ? GateThreshold() : HidePoint(Anchors[KeepStep]);
        gatePoint = framedCamera ? BasePoint(threshold) : BasePoint(Anchors[KeepStep]);
        hideNW = EdgePoint(HideInset, 1 - HideInset);
        hideNE = EdgePoint(1 - HideInset, 1 - HideInset);
        hideSW = EdgePoint(HideInset, HideInset);
        hideSE = EdgePoint(1 - HideInset, HideInset);
        MeasureKeepRoof();
        var view = 2 * ViewHalf;
        float northY = Mathf.Max(hideNW.y, hideNE.y), southY = Mathf.Min(hideSW.y, hideSE.y);
        float narrowWidth = Mathf.Min(hideNE.x, hideSE.x) - Mathf.Max(hideNW.x, hideSW.x);
        float heightZoom = view.y / (southY - northY);
        // The narrow end of the projected hide would crop away the road on a wide screen.
        // Back its feathered sides with enough dark table to fit the hide's full height.
        sidePadding = hideVignette ? Mathf.Max(0, (view.x / heightZoom - narrowWidth) / 2) : 0;
        farZoom = Mathf.Max(view.x / (narrowWidth + 2 * sidePadding), heightZoom);
        nearZoom = farZoom * MaxZoomFactor;
        overview = new Vector2((hideNW.x + hideNE.x) / 2, (northY + southY) / 2);
        float gateY = KeepRest.y - GateDrop;
        float roofLimit = (gateY - 194) / Mathf.Max(1, gatePoint.y - roofTop);
        // Keep enough distance between the approach sockets when the whole road is in view.
        fittedKeepZoom = Mathf.Clamp(roofLimit, farZoom, farZoom * RoadHomeFactor);
        homeZoom = step == KeepStep ? fittedKeepZoom : farZoom * RoadHomeFactor;
        if (hideVignette)
        {
            for (int i = 0; i <= MarchHideVignette.FadeSteps; i++)
            {
                float u = Mathf.Lerp(.115f, HideInset + .012f, i / (float)MarchHideVignette.FadeSteps);
                hideVignette.SetColumn(i, EdgePoint(u, 1 - HideInset), EdgePoint(u, HideInset),
                    EdgePoint(1 - u, 1 - HideInset), EdgePoint(1 - u, HideInset));
            }
        }
#if GM_DEBUG || DEBUG || GM_SANDBOX
        if (Environment.GetCommandLineArgs().Contains("-uiaudit"))
            Debug.Log($"[March map] step {step + 1}, {viewport.x}x{viewport.y}: zoom {farZoom:F4} to {nearZoom:F4}, home {homeZoom:F4}");
#endif
    }

    void MeasureKeepRoof()
    {
        keepRoof.Clear();
        // The castle is statically batched. Measure the authored gate and roof without moving the meshes.
        if (gate)
        {
            Vector3 threshold = GateThreshold();
            foreach (Transform part in gate.parent)
            {
                if (!part.name.StartsWith("SM_Bld_", StringComparison.Ordinal) ||
                    Mathf.Abs(part.position.x - threshold.x) > 6 || part.position.z < threshold.z - 1.6f) continue;
                foreach (var renderer in part.GetComponentsInChildren<Renderer>())
                {
                    var bounds = renderer.bounds;
                    for (int corner = 0; corner < 8; corner++)
                        keepRoof.Add(BasePoint(new Vector3(
                            (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                            (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                            (corner & 4) == 0 ? bounds.min.z : bounds.max.z)));
                }
            }
        }
        roofTop = keepRoof.Count == 0 ? gatePoint.y - 100 : keepRoof.Min(p => p.y);
        roofLeft = keepRoof.Count == 0 ? gatePoint.x : keepRoof.Min(p => p.x);
        roofRight = keepRoof.Count == 0 ? gatePoint.x : keepRoof.Max(p => p.x);
    }

    Vector2 KeepCentre => Anchor(KeepStep) + (Home - KeepRest) / fittedKeepZoom;

    Vector2 CentreAt(int step, float y, int side = -1)
    {
        Vector2 p = Anchor(step);
        if (step == KeepStep) return p + (Home - KeepRest) / homeZoom;
        if (side >= 0 && MarchRun.Route[step].Length == 2) p.x += (side == 0 ? -95 : 95) / homeZoom;
        return p + Vector2.up * ((Home.y - y) / homeZoom);
    }

    float RestY(int step)
    {
        if (step == KeepStep) return KeepRest.y;
        float y = Mathf.Clamp(194 + (Anchor(step).y - roofTop) * homeZoom, step == 0 ? 740 : 600, 740);
        if (step != MarchRun.Stage + 1 || choices == null || !choices[0].card) return y;
        float tallest = choices.Max(choice => choice.card.sizeDelta.y);
        return Mathf.Clamp(y, Header.yMax + PlateGap + tallest - 54, BuildPlate.yMin - PlateGap - 54);
    }

    void LookAtStep(int step)
    {
        if (step < 0 || step >= Anchors.Length) return;
        int side = step <= MarchRun.Stage ? MarchRun.Path[step] : -1;
        StartEase(CentreAt(step, RestY(step), side), .5f);
    }

    void StartEase(Vector2 to, float duration)
    {
        easeFrom = centre;
        easeTo = to;
        easeAt = Time.unscaledTime;
        easeDuration = duration;
        zoomFrom = zoom;
        zoomGoal = homeZoom;
        easing = true;
        zooming = panning = dragging = false;
        panButton = null;
    }

    void EndOpening()
    {
        opening = easing = false;
        centre = easeTo;
        zoom = zoomGoal;
        ClampView();
        LayoutRoad();
    }

    static bool SkipPressed(Keyboard keyboard)
    {
        var mouse = Mouse.current;
        var pad = Gamepad.current;
        return keyboard?.anyKey.wasPressedThisFrame == true ||
            mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame ||
                mouse.middleButton.wasPressedThisFrame || mouse.scroll.ReadValue().y != 0) ||
            pad != null && pad.allControls.OfType<ButtonControl>().Any(button => button.wasPressedThisFrame);
    }

    internal Vector2 ClampCentre(Vector2 position)
    {
        var half = ViewHalf / zoom;
        float minY = Mathf.Max(hideNW.y, hideNE.y) + half.y;
        float maxY = Mathf.Min(hideSW.y, hideSE.y) - half.y;
        position.y = Mathf.Clamp(position.y, minY, Mathf.Max(minY, maxY));

        float top = position.y - half.y, bottom = position.y + half.y;
        float minX = Mathf.Max(SideAtY(hideNW, hideSW, top), SideAtY(hideNW, hideSW, bottom)) + half.x - sidePadding;
        float maxX = Mathf.Min(SideAtY(hideNE, hideSE, top), SideAtY(hideNE, hideSE, bottom)) - half.x + sidePadding;
        position.x = Mathf.Clamp(position.x, minX, Mathf.Max(minX, maxX));
        return position;
    }

    void ClampView() => centre = ClampCentre(centre);

    static float SideAtY(Vector2 a, Vector2 b, float y) => Mathf.Lerp(a.x, b.x, Mathf.InverseLerp(a.y, b.y, y));

    void ResizeView()
    {
        int step = resultView ? MarchRun.Stage : MarchRun.Stage + 1;
        float t = Mathf.InverseLerp(farZoom, nearZoom, zoom);
        float oldHeight = Mathf.Max(1080, 1920f * viewport.y / viewport.x);
        MeasureView(step);
        zoom = Mathf.Lerp(farZoom, nearZoom, t);
        if (resultView)
        {
            zoom = homeZoom;
            centre = ResultCentre(step);
        }
        else if (opening)
        {
            zoomFrom = fittedKeepZoom;
            zoomGoal = homeZoom;
            easeFrom = KeepCentre;
            easeTo = CentreAt(0, RestY(0));
        }
        else
        {
            centre *= 2 * ViewHalf.y / oldHeight;
            easing = false;
        }
        zooming = dragging = panning = false;
        panButton = null;
        ClampView();
        LayoutRoad();
    }

    void UpdateView()
    {
        var mouse = Mouse.current;
        if (!opening && mouse != null
#if (GM_DEBUG || DEBUG) && !UNITY_EDITOR && !GM_SANDBOX
            && !AuditInputActive
#endif
            )
        {
            Vector2 pixel = mouse.position.ReadValue();
            if (!panning)
            {
                if (mouse.leftButton.wasPressedThisFrame && BeginPan(pixel)) panButton = mouse.leftButton;
                else if (mouse.rightButton.wasPressedThisFrame && BeginPan(pixel)) panButton = mouse.rightButton;
            }
            if (panButton != null)
            {
                DragPan(pixel);
                if (!panButton.isPressed) EndPan();
            }
            float notches = mouse.scroll.ReadValue().y;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if (InputSystem.settings.scrollDeltaBehavior == InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange)
                notches /= 120f;
#endif
            ScrollView(pixel, notches);
        }

        Vector2 oldCentre = centre;
        float oldZoom = zoom;
        if (easing)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - easeAt) / easeDuration);
            float blend = Mathf.SmoothStep(0, 1, t);
            centre = Vector2.Lerp(easeFrom, easeTo, blend);
            zoom = Mathf.Lerp(zoomFrom, zoomGoal, blend);
            if (t >= 1) opening = easing = false;
        }
        else if (zooming)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - zoomAt) / .2f);
            zoom = Mathf.SmoothStep(zoomFrom, zoomGoal, t);
            centre = zoomPin - (zoomPointer - Home) / zoom;
            zooming = t < 1;
        }
        ClampView();
        if (oldCentre != centre || oldZoom != zoom) LayoutRoad();
    }

    internal void ScrollView(Vector2 pixel, float notches)
    {
        if (notches == 0 || panning || opening) return;
        Vector2 point = ToPage(pixel);
        if (!OnMap(point)) return;
        float target = zooming ? zoomGoal : zoom;
        float next = Mathf.Clamp(target * Mathf.Pow(WheelFactor, notches), farZoom, nearZoom);
        if (Mathf.Approximately(target, next)) return;
        zoomFrom = zoom;
        zoomGoal = next;
        zoomPointer = point;
        zoomPin = centre + (point - Home) / zoom;
        zoomAt = Time.unscaledTime;
        zooming = true;
        easing = false;
    }

    internal bool BeginPan(Vector2 pixel)
    {
        if (panning || opening || !OnMap(ToPage(pixel))) return false;
        pressPixel = pixel;
        return panning = true;
    }

    internal void DragPan(Vector2 pixel)
    {
        if (!panning || !dragging && (pixel - pressPixel).sqrMagnitude < 36) return;
        dragging = true;
        easing = zooming = false;
        var oldCentre = centre;
        centre = ClampCentre(centre + PanDelta(pixel - pressPixel));
        pressPixel = pixel;
        if (oldCentre != centre) LayoutRoad();
    }

    internal void EndPan()
    {
        if (dragging) dragEnd = Time.frameCount;
        dragging = panning = false;
        panButton = null;
    }

    internal Vector2 PanDelta(Vector2 pixels) => new Vector2(-pixels.x, pixels.y) / (PixelScale * zoom);

    bool OnMap(Vector2 p) => new Rect(Home - ViewHalf, 2 * ViewHalf).Contains(p) &&
        !Header.Contains(p) && !BuildPlate.Contains(p) && !BuildButton.Contains(p) &&
        !HomeButton.Contains(p) && !MenuButton.Contains(p);

    void DrawRoute(bool result, bool won, bool firstLook = false)
    {
        resultView = result;
        int at = MarchRun.Stage, next = at + 1;
        MeasureView(result ? at : next);
        zoom = zoomGoal = homeZoom;
        roadView = Node(page, "Hide and road overlay", 0, 0, 1920, 1080);
        roadView.gameObject.AddComponent<RectMask2D>();
        if (choices != null)
        {
            chipView = Node(page, "Road choice chips", 0, 0, 1920, 1080);
            chipView.gameObject.AddComponent<RectMask2D>();
        }
        fog = Node(roadView, "Blue-violet lantern fog", 0, 0, 1920, 1080).gameObject.AddComponent<MarchLanternFog>();
        fog.raycastTarget = false;
        StartMist();
        centre = result ? ResultCentre(at) : at < 0 ? CentreAt(0, RestY(0)) : CentreAt(at, 750, MarchRun.Path[at]);
        opening = firstLook && at < 0 && !result;
        if (opening)
        {
            zoom = fittedKeepZoom;
            centre = KeepCentre;
            StartEase(CentreAt(0, RestY(0)), OpeningSeconds);
        }

        Site previous = null, missed = null;
        for (int step = 0; step <= at; step++)
        {
            int side = MarchRun.Path[step];
            var taken = AddSite(step, side, current: step == at);
            Connect(previous, taken, Gold, 6, 0, 0, true);
            Connect(missed, taken, WithAlpha(Parchment, .18f), 3, 3, 12, false);
            if (MarchRun.Route[step].Length == 2)
            {
                var other = AddSite(step, 1 - side, dim: true);
                Connect(previous, other, WithAlpha(Parchment, .18f), 3, 3, 12, false);
                missed = other;
            }
            else missed = null;
            previous = taken;
        }
        if (!result)
        {
            for (int i = 0; i < choices.Length; i++)
            {
                var open = AddSite(next, i, open: true);
                choices[i].site = open;
                Connect(previous, open, Parchment, 6, 16, 11, true, i);
                if (next < KeepStep) AddOverviewLink(open, next + 1);
            }
            for (int step = next + 2; step <= KeepStep; step++)
                AddOverviewLink(null, step);
        }
        if (at < KeepStep && (result || next < KeepStep)) AddSite(KeepStep, -1, distant: true);
        foreach (var site in sites)
            if (!site.open) DrawNode(site, won);
        if (choices != null)
            for (int i = 0; i < choices.Length; i++) DrawCard(i);
        foreach (var site in sites)
            if (site.open) DrawNode(site, won);
        if (!result && at >= 0) LookAtStep(next);
        ClampView();
        LayoutRoad();
        UpdateChoices();

        Site AddSite(int step, int side, bool open = false, bool current = false, bool dim = false, bool distant = false)
        {
            var site = new Site { step = step, side = side, open = open, current = current, dim = dim,
                distant = distant, keep = step == KeepStep };
            sites.Add(site);
            return site;
        }

        void Connect(Site from, Site to, Color ink, float width, float dash, float gap, bool underlay, int choice = -1)
        {
            if (from != null)
                links.Add(new Link { from = from, to = to, choice = choice, road = Road(ink, width, dash, gap, underlay) });
        }

        void AddOverviewLink(Site from, int to) =>
            overviewLinks.Add((from, to, Road(WithAlpha(Parchment, .32f), 4, 5, 10, false)));
    }

    Vector2 ResultCentre(int step) => CentreAt(step, step == KeepStep ? KeepRest.y : 290, MarchRun.Path[step]);
    Rect ResultBounds => MarchRun.Stage == KeepStep ? KeepVerdict : Verdict;

    MarchRoad Road(Color ink, float width, float dash, float gap, bool underlay)
    {
        var road = Node(roadView, "Road", 0, 0, 1920, 1080).gameObject.AddComponent<MarchRoad>();
        road.Configure(ink, width, dash, gap, underlay);
        return road;
    }

    void DrawNode(Site s, bool won)
    {
        var field = MarchRun.NodeAt(s.step, Mathf.Max(0, s.side));
        bool visited = s.step <= MarchRun.Stage;
        bool fell = resultView && !won && s.current;
        bool taken = visited && !fell && !s.dim;
        bool lord = field.Kind == MarchRun.StepKind.Lord, boss = lord || s.keep;
        float size = s.size = s.keep ? (s.distant ? 92 : 136) : s.dim ? 58 : visited ? 92 : lord ? 104 : 108;
        var token = s.token = Node(roadView, "Road socket", 0, 0, size, size);
        var art = GMMapArt.Current;
        Color accent = boss ? LordRed : taken ? Gold : Parchment;
        Image glow = null;
        if (s.dim) token.gameObject.AddComponent<CanvasGroup>().alpha = .35f;
        if (!s.dim && (s.keep || s.open || taken || s.current))
        {
            float halo = s.keep ? 176 : s.current ? 148 : taken ? 126 : 148;
            glow = Picture(token, root.battle.sigilReadyGlow.sprite, (size - halo) / 2, (size - halo) / 2,
                halo, halo, WithAlpha(accent, s.open ? .28f : .45f));
            glow.material = root.battle.sigilReadyGlow.material;
        }
        Picture(token, style.Art.recess, 4, 4, size - 8, size - 8, InsetIron);
        var rim = s.rim = Picture(token, s.keep ? style.Art.bronzeRing : style.Art.socket, 0, 0, size, size, accent);
        var icon = art.Sprite(s.keep ? GMMapArt.Mark + "Home_01_Clean" : taken ? GMMapArt.Mark + "Flag_01_Clean" :
            lord ? GMMapArt.Helm : GMMapArt.Swords);
        Picture(token, icon, size * .24f, size * .24f, size * .52f, size * .52f, accent);
        if (fell)
        {
            Picture(token, art.Sprite(GMMapArt.Seal), size - 41, size - 43, 48, 48, accent);
            Picture(token, art.Sprite(GMMapArt.Skull), size - 39, size - 41, 44, 44, accent);
        }
        if (s.open)
        {
            var choice = choices[s.side];
            choice.rim = rim;
            choice.glow = glow;
            choice.sealOpacity = token.gameObject.AddComponent<CanvasGroup>();
            Target(token, s.side);
        }
        if (s.open || !s.keep && !s.current) return;
        string title = s.keep ? "THE PALE KEEP" : field.Name.ToUpperInvariant();
        string subtitle = s.keep ? "The Pale Regent" : fell ? "You fell here" : s.current ? "You stand here" : "";
        float width = s.keep ? 270 : 290;
        s.label = Node(roadView, "Road label", 0, 0, width, subtitle.Length > 0 ? 94 : 66);
        Text(s.label, title, 0, 16, width, 34, CaptionSize, boss ? LordRed : taken ? Gold : Muted, heading: true, center: true);
        if (subtitle.Length > 0) Text(s.label, subtitle, 0, 48, width, 32, CaptionSize, Muted, center: true);
    }

    void LayoutRoad()
    {
        if (framedCamera)
        {
            Vector2 offset = -Vector2.Scale(centre, ViewScale);
            var crop = Matrix4x4.identity;
            crop.m00 = crop.m11 = zoom;
            crop.m03 = 2 * offset.x * PixelScale / Screen.width;
            crop.m13 = -2 * offset.y * PixelScale / Screen.height;
            framedCamera.projectionMatrix = crop * projection;
        }
        if (hideVignette)
            hideVignette.Paint(centre, zoom, sidePadding, hideNW, hideSW, hideNE, hideSE);
        float k = Mathf.Lerp(.64f, 1, Blend);
        Vector2 keep = Position(KeepStep, -1);
        foreach (var s in sites)
        {
            Vector2 p = Position(s.step, s.side);
            if (AtKeep && !s.keep)
            {
                p = keep + (KeepApproach[s.step] - KeepRest) * (zoom / fittedKeepZoom);
                if (s.dim) p.x += (s.side == 0 ? -1 : 1) * 112 * k;
            }
            float half = s.size * k / 2;
            s.p = p;
            s.token.localScale = Vector3.one * k;
            s.token.anchoredPosition = new Vector2(p.x - half, half - p.y);
        }
        LayoutChoices(k);
        foreach (var s in sites)
            s.token.gameObject.SetActive(VisibleSite(s, k));
        foreach (var link in links)
        {
            bool visible = (!link.from.dim || link.from.token.gameObject.activeSelf) &&
                (!link.to.dim || link.to.token.gameObject.activeSelf);
            link.road.enabled = visible;
            if (visible) link.road.Place(link.from.p, link.to.p, k);
        }
        foreach (var (from, to, road) in overviewLinks)
        {
            road.enabled = OverviewRoad;
            if (road.enabled) road.Place(from?.p ?? Position(to - 1, -1), Position(to, -1), k);
        }
        foreach (var s in sites)
        {
            if (!s.label) continue;
            PlaceLabel(s, k);
        }
        PaintFog();
    }

    static Rect SiteBounds(Site site, float scale, float extra = 0)
    {
        float radius = site.size * scale / 2 + extra;
        return new Rect(site.p - Vector2.one * radius, Vector2.one * (2 * radius));
    }

    bool VisibleSite(Site site, float scale)
    {
        var bounds = SiteBounds(site, scale);
        if (!bounds.Overlaps(RoadFrame)) return false;
        if (!site.dim) return true;
        if (FixedPlates.Any(plate => plate.Overlaps(bounds)) ||
            resultView && ResultBounds.Overlaps(bounds)) return false;
        if (choices != null && choices.Any(choice => ChoiceBounds(choice).Overlaps(bounds))) return false;
        if (sites.Any(other => !other.dim && SiteBounds(other, scale, 10).Overlaps(bounds))) return false;
        // A passed-up seal is optional. Leave the taken and open roads readable where they converge.
        foreach (var link in links)
        {
            if (link.from.dim || link.to.dim) continue;
            float radius = site.size * scale / 2 + 10;
            Vector2 start = link.from.p;
            for (int i = 1; i <= 24; i++)
            {
                Vector2 end = MarchRoad.PointAlong(link.from.p, link.to.p, i / 24f);
                Vector2 segment = end - start;
                if (segment.sqrMagnitude > 0)
                {
                    float nearest = Mathf.Clamp01(Vector2.Dot(site.p - start, segment) / segment.sqrMagnitude);
                    if ((site.p - start - segment * nearest).sqrMagnitude <= radius * radius) return false;
                }
                start = end;
            }
        }
        return true;
    }

    void PaintFog()
    {
        if (!fog) return;
        int step = resultView ? MarchRun.Stage : MarchRun.Stage + 1;
        float progress = resultView ? 1 : Mathf.SmoothStep(0, 1, (Time.unscaledTime - fogRollAt) / FogRollSeconds);
        int previous = Mathf.Max(0, step - 1);
        float front = Mathf.Lerp(Position(previous, -1).y, Position(step, -1).y, progress) - 25;
        var keep = Position(KeepStep, -1);
        Vector2 roof = Home + Vector2.Scale(new Vector2((roofLeft + roofRight) / 2, roofTop) - centre, ViewScale);
        fog.Paint(front, new Vector2(roof.x, (roof.y + keep.y) / 2),
            new Vector2(225 * zoom / 2, Mathf.Max(65, (keep.y - roof.y) * .63f)));
        if (mist)
        {
            float v = Mathf.Lerp(Anchors[previous].y, Anchors[step].y, progress);
            mist.transform.position = HidePoint(new Vector2(.51f + .07f * Mathf.Sin(Time.unscaledTime * .15f), v + .07f))
                + Vector3.up * .5f;
        }
    }

    void PlaceLabel(Site site, float scale)
    {
        var label = site.label;
        if (!site.token.gameObject.activeSelf)
        {
            label.gameObject.SetActive(false);
            return;
        }
        Vector2 size = label.sizeDelta;
        float half = site.size * scale / 2;
        Vector2 below = site.p + new Vector2(-size.x / 2, half - 11);
        if (site.current && Blend < .6f) below.y = Mathf.Min(below.y, 1086 - size.y);
        var incoming = links.Find(link => link.to == site);
        var outgoing = links.Find(link => link.from == site);
        float offset = site.keep ? 68 : 115;
        bool shown = Place(below) ||
            site.current && !site.keep && (Place(below + Vector2.right * 82) || Place(below - Vector2.right * 82)) ||
            Place(below + Vector2.right * offset) ||
            Place(below - Vector2.right * offset);
        if (!shown && site.current && !site.keep)
            shown = Place(site.p + new Vector2(half + 10, -size.y / 2)) ||
                Place(site.p + new Vector2(-half - size.x - 10, -size.y / 2));
        label.gameObject.SetActive(shown);

        bool Place(Vector2 at)
        {
            var glyphs = new Rect(at.x, at.y + 16, size.x, size.y - 16);
            if (glyphs.xMin < 8 || glyphs.xMax > 1912 || glyphs.yMin < 8 || glyphs.yMax > 1072 ||
                FixedPlates.Any(plate => plate.Overlaps(glyphs)) ||
                resultView && ResultBounds.Overlaps(glyphs)) return false;
            foreach (var other in sites)
            {
                if (other == site || !other.token.gameObject.activeSelf) continue;
                if (glyphs.Overlaps(SiteBounds(other, scale))) return false;
            }
            if (choices != null)
                foreach (var choice in choices)
                    if (ChoiceBounds(choice).Overlaps(glyphs)) return false;
            if (!site.keep && (Crosses(incoming) || Crosses(outgoing))) return false;
            label.anchoredPosition = new Vector2(at.x, -at.y);
            return true;

            bool Crosses(Link link)
            {
                if (link == null) return false;
                for (int i = 1; i < 16; i++)
                {
                    float t = i / 16f;
                    var point = MarchRoad.PointAlong(link.from.p, link.to.p, t);
                    if (glyphs.Contains(point)) return true;
                }
                return false;
            }
        }
    }

    static Rect PanelBounds(RectTransform panel) => panel.gameObject.activeSelf ?
        new Rect(panel.anchoredPosition.x, -panel.anchoredPosition.y, panel.rect.width * panel.localScale.x,
            panel.rect.height * panel.localScale.y) : Rect.zero;
    static Rect ChoiceBounds(Choice choice) => PanelBounds(choice.card.gameObject.activeSelf ? choice.card : choice.chip);

    bool LeftChoice(Choice choice) => choices.Length == 2 && choice.site.side == 0;

    // The lower inside edge carries the seal on road cards. The final card hangs from its top corner.
    Vector2 CardSeal(Choice choice) => new(LeftChoice(choice) ? choice.card.rect.width : 0,
        choice.field.Keep ? 0 : choice.card.rect.height - 54);

    void LayoutChoices(float scale)
    {
        if (choices == null) return;
        foreach (var choice in choices)
        {
            Vector2 topLeft = choice.site.p - CardSeal(choice) * scale;
            var bounds = new Rect(topLeft, choice.card.sizeDelta * scale);
            bool full = !OverviewRoad && ClearOfPlates(bounds, PlateGap) &&
                ClearOfSockets(choice, bounds, scale);
            choice.card.localScale = Vector3.one * scale;
            choice.card.anchoredPosition = new Vector2(topLeft.x, -topLeft.y);
            choice.card.gameObject.SetActive(full);
        }
        for (int i = 0; i < choices.Length; i++)
        {
            var choice = choices[i];
            bool showChip = !choice.card.gameObject.activeSelf && PlaceChip(choice, scale, i);
            choice.chip.gameObject.SetActive(showChip);
        }
    }

    bool ClearOfSockets(Choice choice, Rect bounds, float scale)
    {
        foreach (var site in sites)
            if (site != choice.site && !site.dim && bounds.Overlaps(SiteBounds(site, scale))) return false;
        return true;
    }

    bool PlaceChip(Choice choice, float scale, int index)
    {
        Vector2 p = choice.site.p, size = choice.chip.sizeDelta;
        // The chip can turn around the socket at an edge of the screen or a fixed plate.
        // Every candidate overlaps the socket by the same small amount.
        float reach = choice.site.size * scale / 2 - ChipOverlap;
        bool left = LeftChoice(choice);
        float side = left ? -reach - size.x : reach;
        float opposite = left ? reach : -reach - size.x;
        float above = -reach - size.y;
        int best = 4;
        Vector2 topLeft = default;
        Try(side, -size.y / 2);
        Try(opposite, -size.y / 2);
        Try(-size.x / 2, above);
        Try(-size.x / 2, reach);
        Try(side, -size.y + 18);
        Try(side, -18);
        Try(opposite, -size.y + 18);
        Try(opposite, -18);
        Try(-size.x + 24, above);
        Try(-24, above);
        Try(-size.x + 24, reach);
        Try(-24, reach);
        if (best == 4) return false;
        choice.chip.anchoredPosition = new Vector2(topLeft.x, -topLeft.y);
        return true;

        void Try(float x, float y)
        {
            if (best == 0) return;
            var bounds = new Rect(p + new Vector2(x, y), size);
            if (!bounds.Overlaps(RoadFrame) || !ClearOfSockets(choice, bounds, scale)) return;
            for (int i = 0; i < choices.Length; i++)
            {
                var other = choices[i];
                if (other != choice && (other.card.gameObject.activeSelf || i < index) &&
                    bounds.Overlaps(ChoiceBounds(other))) return;
            }
            int rank = (InsideRoadFrame(bounds) ? 0 : 2) + (TouchesPlate(bounds, PlateGap) ? 1 : 0);
            if (rank >= best) return;
            best = rank;
            topLeft = bounds.position;
        }
    }

    void FinishRoadDraw()
    {
        if (RoadDrawProgress >= 1) return;
        roadDrawAt = float.NegativeInfinity;
        UpdateChoices();
    }

    void UpdateChoices()
    {
        if (choices == null) return;
        float progress = RoadDrawProgress;
        float remaining = 1 - progress;
        float roadLength = 1 - remaining * remaining;
        float arrival = Mathf.InverseLerp(RoadDrawSeconds - HalfFade, RoadDrawSeconds, progress * RoadDrawSeconds);
        float gone = Time.unscaledTime - departureAt;
        for (int i = 0; i < choices.Length; i++)
        {
            var choice = choices[i];
            if (!choice.cardOpacity) continue;
            float alpha = arrival * (departing == i ? 1 - Mathf.Clamp01(gone / HalfFade) : 1);
            choice.cardOpacity.alpha = choice.chipOpacity.alpha = alpha;
            choice.sealOpacity.alpha = departing == i ? 1 - Mathf.Clamp01(gone / .4f) : 1;
            float pulse = (Time.unscaledTime - choice.focusAt) / .25f;
            choice.badge.localScale = Vector3.one * (1 + (pulse < 1 ? .15f * Mathf.Sin(Mathf.PI * pulse) : 0));
            if (choice.sweep)
            {
                float t = (Time.unscaledTime - choice.focusAt) / .35f;
                choice.sweep.enabled = i == focus && t < 1 && choice.card.gameObject.activeSelf;
                choice.sweep.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-92, Inside, t), -1);
            }
        }
        foreach (var link in links)
        {
            if (link.choice < 0) continue;
            link.road.Reveal(roadLength);
            link.road.canvasRenderer.SetAlpha(departing >= 0 && link.choice == departing ? 1 - Mathf.Clamp01(gone / .4f) : 1);
        }
    }

    internal bool AuditCardsFit()
    {
        if (choices == null) return false;
        foreach (var choice in choices)
        {
            if (choice.card.gameObject.activeSelf && !ClearOfPlates(PanelBounds(choice.card), PlateGap)) return false;
        }
        return choices.Length < 2 || !ChoiceBounds(choices[0]).Overlaps(ChoiceBounds(choices[1]));
    }

    static bool InsideRoadFrame(Rect bounds) => bounds.xMin >= RoadFrame.xMin && bounds.yMin >= RoadFrame.yMin &&
        bounds.xMax <= RoadFrame.xMax && bounds.yMax <= RoadFrame.yMax;

    static bool TouchesPlate(Rect bounds, float gap)
    {
        bounds = Rect.MinMaxRect(bounds.xMin - gap, bounds.yMin - gap, bounds.xMax + gap, bounds.yMax + gap);
        return FixedPlates.Any(plate => plate.Overlaps(bounds));
    }

    static bool ClearOfPlates(Rect bounds, float gap = 0) =>
        bounds.width > 0 && InsideRoadFrame(bounds) && !TouchesPlate(bounds, gap);

    internal bool AuditHideCoversFrame()
    {
        if (!framedCamera) return false;
        var worldToClip = framedCamera.projectionMatrix * framedCamera.worldToCameraMatrix;
        var nw = Project(HideInset, 1 - HideInset);
        var sw = Project(HideInset, HideInset);
        var se = Project(1 - HideInset, HideInset);
        var ne = Project(1 - HideInset, 1 - HideInset);
        if (sidePadding > 0)
        {
            if (!hideVignette || !hideVignette.isActiveAndEnabled || hideVignette.canvasRenderer.cull) return false;
            Vector2 band = Vector2.right * (sidePadding * zoom / ViewHalf.x);
            nw -= band;
            sw -= band;
            ne += band;
            se += band;
        }
        return Inside(nw, sw) && Inside(sw, se) && Inside(se, ne) && Inside(ne, nw);

        Vector2 Project(float u, float v)
        {
            var p = HideEdge(new Vector2(u, v));
            Vector4 clip = worldToClip * new Vector4(p.x, p.y, p.z, 1);
            return new Vector2(clip.x, clip.y) / clip.w;
        }

        static bool Inside(Vector2 a, Vector2 b)
        {
            // The worst framebuffer corner must be on the inward side of each projected edge.
            Vector2 inward = new(a.y - b.y, b.x - a.x);
            return Vector2.Dot(inward, a) + Mathf.Abs(inward.x) + Mathf.Abs(inward.y) <= .002f;
        }
    }

    internal bool AuditKeepFraming()
    {
        if (keepRoof.Count == 0) return false;
        var taken = sites.Where(site => !site.dim).ToArray();
        if (taken.Length != Anchors.Length) return false;
        var keep = taken[KeepStep];
        var lord = taken[KeepStep - 1];
        if (Vector2.Distance(keep.p, KeepRest) > 2 || lord.p.x - lord.size / 2 <= BuildPlate.xMax ||
            lord.p.y + lord.size / 2 >= 900 || lord.p.y <= keep.p.y) return false;
        for (int i = 0; i < taken.Length; i++)
        {
            Rect bounds = SiteBounds(taken[i], 1);
            if (!ClearOfPlates(bounds) || resultView && ResultBounds.Overlaps(bounds) ||
                choices != null && i != KeepStep && ChoiceBounds(choices[0]).Overlaps(bounds)) return false;
            for (int j = 0; j < i; j++)
                if (bounds.Overlaps(SiteBounds(taken[j], 1))) return false;
        }
        for (int i = KeepStep - 1; i <= KeepStep; i++)
            if (Vector2.Distance(taken[i].p, taken[i - 1].p) < Mathf.Max(taken[i].size, taken[i - 1].size)) return false;
        return keepRoof.All(point =>
        {
            var p = Home + Vector2.Scale(point - centre, ViewScale);
            return p.y >= 190 && p.y < 1030 && p.x >= 8 && p.x <= 1912;
        });
    }

    internal void SetAuditView(bool wide = false)
    {
        opening = easing = zooming = false;
        EndPan();
        int step = MarchRun.Stage + 1;
        zoom = wide ? farZoom : homeZoom;
        centre = wide ? overview : CentreAt(step, RestY(step));
        ClampView();
        LayoutRoad();
    }

#if (GM_DEBUG || DEBUG) && !UNITY_EDITOR && !GM_SANDBOX
    internal int AuditChoiceCount => choices.Length;
    internal bool AuditHasRoad => roadView;
    internal int AuditDrawingRoads => links.Count(link => link.choice >= 0 && link.road.AuditDrawing);

    internal float AuditDottedRoadEndpoints(out int endpoints)
    {
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var centres = sites.Select(site => RectTransformUtility.WorldToScreenPoint(camera,
            site.token.TransformPoint(site.token.rect.center))).ToArray();
        float furthest = 0;
        int checkedEnds = 0;
        foreach (var road in roadView.GetComponentsInChildren<MarchRoad>())
        {
            if (!road.isActiveAndEnabled || !road.AuditDotted) continue;
            var (start, end, tip) = road.AuditEndpoints(camera);
            int index = overviewLinks.FindIndex(link => link.road == road);
            if (index < 0)
            {
                Check(start);
                Check(tip);
                continue;
            }

            // The overview trail shares its middle spans. Check the joins along the way to the Keep.
            var (from, to, _) = overviewLinks[index];
            if (from != null) Check(start);
            if (to == KeepStep) Check(tip);
            else
            {
                var continuation = overviewLinks.Find(link => link.from == null && link.to == to + 1).road;
                if (!continuation || !continuation.isActiveAndEnabled ||
                    (end - continuation.AuditEndpoints(camera).start).sqrMagnitude > .01f)
                    furthest = float.PositiveInfinity;
            }
        }
        endpoints = checkedEnds;
        return furthest;

        void Check(Vector2 point)
        {
            checkedEnds++;
            furthest = Mathf.Max(furthest, centres.Min(centre => Vector2.Distance(centre, point)));
        }
    }

    internal float AuditCardSealDistance(out int visibleCards)
    {
        visibleCards = 0;
        float maxDistance = 0;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        foreach (var choice in choices)
        {
            var card = choice.card;
            if (!card.gameObject.activeInHierarchy || choice.cardOpacity.alpha <= .001f) continue;
            visibleCards++;
            var seal = CardSeal(choice);
            var cardPoint = card.TransformPoint(new Vector2(card.rect.xMin + seal.x, card.rect.yMax - seal.y));
            var token = choice.site.token;
            Vector2 sealPixel = RectTransformUtility.WorldToScreenPoint(camera, cardPoint);
            Vector2 nodePixel = RectTransformUtility.WorldToScreenPoint(camera, token.TransformPoint(token.rect.center));
            maxDistance = Mathf.Max(maxDistance, Vector2.Distance(sealPixel, nodePixel));
        }
        return maxDistance;
    }

    internal float AuditHomeGateDistance()
    {
        var site = sites.Find(s => s.keep);
        if (!framedCamera || !gate || site == null || !Mathf.Approximately(zoom, homeZoom)) return float.NaN;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 node = RectTransformUtility.WorldToScreenPoint(camera, site.token.TransformPoint(site.token.rect.center));
        Vector2 threshold = framedCamera.WorldToScreenPoint(GateThreshold());
        return Vector2.Distance(node, threshold);
    }

    internal Vector2 AuditCropScale()
    {
        if (!framedCamera) return Vector2.zero;
        Matrix4x4 crop = framedCamera.projectionMatrix * projection.inverse;
        return new Vector2(crop.m00, crop.m11);
    }

    internal float AuditNodeAspect()
    {
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        float scale = Mathf.Lerp(.64f, 1, Blend);
        foreach (var site in sites)
        {
            var rim = site.rim;
            if (site.dim || !rim || !rim.isActiveAndEnabled || rim.canvasRenderer.cull ||
                !ClearOfPlates(SiteBounds(site, scale))) continue;
            if (!site.open && choices != null && choices.Any(choice => ChoiceBounds(choice).Overlaps(SiteBounds(site, scale))))
                continue;
            var mesh = rim.canvasRenderer.GetMesh();
            if (!mesh || mesh.vertexCount == 0) continue;
            Vector2 min = new(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new(float.NegativeInfinity, float.NegativeInfinity);
            foreach (var vertex in mesh.vertices)
            {
                var pixel = RectTransformUtility.WorldToScreenPoint(camera, rim.rectTransform.TransformPoint(vertex));
                min = Vector2.Min(min, pixel);
                max = Vector2.Max(max, pixel);
            }
            if (min.x >= 0 && min.y >= 0 && max.x <= Screen.width && max.y <= Screen.height && max.y > min.y)
                return (max.x - min.x) / (max.y - min.y);
        }
        return float.NaN;
    }
#endif

#if GM_SANDBOX
    internal IEnumerator CaptureTestRoad(int step)
    {
        if (step != 0 && step != 3 && step != 6) yield break;
        SetAuditView();
        yield return new WaitForEndOfFrame();
        Save("road-step" + (step + 1));
        if (step == 3)
        {
            SetAuditView(wide: true);
            yield return new WaitForEndOfFrame();
            Save("road-zoomout");
            SetAuditView();
        }

        void Save(string name)
        {
            Texture2D frame = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(Path.Combine(GMMapUi.Argument("-marchtest"), name + ".png"), frame.EncodeToPNG()); }
            finally { if (frame) Destroy(frame); }
        }
    }
#endif

    void Target(RectTransform target, int side)
    {
        Hit(target);
        var button = target.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => ChooseFromMap(side));
        target.gameObject.AddComponent<GMMenuHover>().Enter = () => FocusChoice(side);
    }

    void ChooseFromMap(int side)
    {
        if (!dragging && dragEnd != Time.frameCount) GM.I.ChooseMarchNode(side);
    }

    internal static string RewardLine(MarchRun.Node field, int gain, DominionDef bonus = null, bool rich = false)
    {
        if (field.Keep) return "Win the march";
        string points = $"+{gain} {field.Domain}";
        if (rich) points = "<nobr>" + points + "</nobr>";
        if (field.Rune) return $"Greater {field.Domain} Rune" + (gain > 0 ? " · " + points : "");
        return points + (bonus == null ? "" : " · unlocks " + (rich ? "<nobr>" + Ink(bonus.name, Gold) + "</nobr>" : bonus.name));
    }

    void DrawCard(int side)
    {
        var choice = choices[side];
        var field = choice.field;
        var bonus = !field.Keep ? GMMapWords.Unlocks(field.Domain, field.Gain).FirstOrDefault() : null;
        var ink = field.Keep ? Gold : DomainInk(field.Domain);
        var card = choice.card = Plate(roadView, field.Name, 0, 0, CardWidth, CardHeight);
        choice.cardOpacity = card.gameObject.AddComponent<CanvasGroup>();
        choice.frame = style.Edge(card, Gold, PanelTrimScale);
        choice.frame.enabled = false;
        Target(card, side);
        bool lord = field.Lord != null;
        float captionX = field.Keep ? 84 : Padding;
        Text(card, field.Keep ? "FINAL BATTLE" : lord ? "LORD BATTLE" : "BATTLE",
            captionX, 22, Inside - 65 + Padding - captionX, 30, CaptionSize, lord || field.Keep ? LordRed : Muted);
        Picture(card, style.Art.pip, CardWidth - Padding - 42, 16, 42, 42, Bronze);
        Text(card, (side + 1).ToString(), CardWidth - Padding - 42, 21, 42, 32, CaptionSize, center: true);

        var photo = Node(card, field.Scene, Padding, 56, Inside, 150).gameObject.AddComponent<RawImage>();
        photo.texture = fields;
        photo.raycastTarget = false;
        photo.uvRect = field.Scene switch
        {
            "Battle_ColdHarrow" => new Rect(0, 2f/3, .5f, 1f/3),
            "Battle_KeepTerrace" => new Rect(.5f, 2f/3, .5f, 1f/3),
            "Battle_GallowsHeath" => new Rect(0, 1f/3, .5f, 1f/3),
            "Battle_PaleKeep" => new Rect(.5f, 1f/3, .5f, 1f/3),
            "Battle_CinderSeat" => new Rect(0, 0, .5f, 1f/3),
            "Battle_Scorchmoor" => new Rect(.5f, 0, .5f, 1f/3),
            _ => throw new ArgumentException("Missing march field portrait: " + field.Scene)
        };
        Layer(photo.rectTransform, style.Art.vignette, WithAlpha(Color.black, .52f));
        Text(card, field.Name.ToUpperInvariant(), Padding, 212, Inside, 44, 37, heading: true);
        style.Rule(card, Padding, 258, Inside, 6);
        var reward = Node(card, "Battle reward", Padding, 270, Inside, 44);
        var badge = choice.badge = Node(reward, "Reward seal", 0, 0, 40, 40);
        badge.pivot = Vector2.one * .5f;
        badge.anchoredPosition = new Vector2(20, -20);
        if (field.Keep) Picture(badge, GMMapArt.Current.Sprite(GMMapArt.Mark + "Home_01_Clean"), 0, 0, 40, 40, Gold);
        else style.Socket(badge, 0, 0, 40, GMUIStyle.DomainIcon(field.Domain), ink, ink);
        var line = Text(card, RewardLine(field, field.Keep ? 0 : field.Gain, bonus, rich: true),
            Padding + 52, 270, Inside - 52, 44, 30, ink, heading: true, wrap: true);
        line.enableAutoSizing = false;
        float extra = line.GetPreferredValues(line.text, Inside - 52, 0).y > 44 ? 34 : 0;
        if (extra > 0)
        {
            line.rectTransform.sizeDelta = new Vector2(Inside - 52, 78);
            reward.sizeDelta = new Vector2(Inside, 78);
        }
        var sweep = GMPickCardArt.Load()?.sweep;
        if (sweep)
        {
            var mask = Node(reward, "Reward sweep mask", 0, 0, Inside, 44 + extra);
            mask.gameObject.AddComponent<RectMask2D>();
            choice.sweep = Picture(mask, sweep, -92, 0, 92, 44 + extra, WithAlpha(Parchment, .19f));
            choice.sweep.preserveAspect = false;
            choice.sweep.material = style.Dressing.MenusAdditive;
        }
        bool left = choices.Length == 2 && side == 0;
        float lowerX = left ? Padding : 84;
        float y = 314 + extra;
        if (lord)
        {
            Text(card, field.Lord, lowerX, y, 328, 32, CaptionSize, LordRed);
            y += 32;
            extra += 32;
        }
        string length = field.Keep ? "3 waves" : $"{MarchRun.Waves(lord)} waves";
        string opponent = field.Keep ? "The Pale Regent" : field.Faction;
        Text(card, $"{opponent} · {length}", lowerX, y, 328, 32, CaptionSize, Muted);
        string action = field.Keep ? "Storm the Pale Keep" : lord ? "Fight " + field.Lord.Split(' ')[0] : "March to " + field.Name;
        choice.button = Button(card, action, lowerX, 352 + extra, 328, () => ChooseFromMap(side));
        choice.button.gameObject.AddComponent<GMMenuHover>().Enter = () => FocusChoice(side);
        card.sizeDelta = new Vector2(CardWidth, CardHeight + extra);

        var chip = choice.chip = Plate(chipView, field.Name + " chip", 0, 0, 300, 84);
        choice.chipOpacity = chip.gameObject.AddComponent<CanvasGroup>();
        Target(chip, side);
        choice.chipFrame = style.Edge(chip, Gold, PanelTrimScale);
        const float chipX = 18, chipWidth = 264;
        var chipName = Text(chip, field.Name, chipX, 7, chipWidth, 32, CaptionSize, heading: true);
        chipName.enableAutoSizing = false;
        var compactReward = Text(chip, RewardLine(field, field.Keep ? 0 : field.Gain, bonus, rich: true),
            chipX, 28, chipWidth, 61, CaptionSize, ink, wrap: true);
        compactReward.enableAutoSizing = false;
        compactReward.lineSpacing = -13;
        if (field.Rune && field.Gain > 0 ||
            compactReward.GetPreferredValues(compactReward.text, 1000, 1000).x > chipWidth)
            compactReward.text = compactReward.text.Replace(" · ", "\n· ");
    }

    void FocusFromKeyboard(int side)
    {
        FocusChoice(side);
        if (choices[side].button.isActiveAndEnabled) choices[side].button.Select();
        else if (choices[side].chip.gameObject.activeSelf) choices[side].chip.GetComponent<Button>().Select();
    }

    void FocusChoice(int side)
    {
        if (choices == null || !buildPoints || !page.gameObject.activeSelf || (root.pause && root.pause.RoadOpen)) return;
        focus = side;
        for (int i = 0; i < choices.Length; i++)
        {
            bool hot = i == side;
            var c = choices[i];
            bool boss = c.field.Kind != MarchRun.StepKind.Battle;
            var ink = boss ? LordRed : hot ? Gold : Parchment;
            if (hot && !c.frame.enabled) c.focusAt = Time.unscaledTime;
            c.frame.enabled = c.chipFrame.enabled = hot;
            c.rim.color = WithAlpha(Color.white, hot ? 1 : .72f);
            c.glow.color = WithAlpha(ink, hot ? .54f : .28f);
            c.button.SetPicked(hot);
        }
        var field = choices[side].field;
        int gain = field.Keep ? 0 : field.Gain;
        buildPoints.text = string.Join("  ", Domains.Select(d =>
            Ink($"{d} {GMMapWords.Points(d)}", DomainInk(d)) +
            (field.Domain == d && gain > 0 ? Ink($" +{gain}", Gold) : "")));
        var bonus = gain > 0 ? GMMapWords.Unlocks(field.Domain, gain).FirstOrDefault() : null;
        buildBonus.text = bonus == null ? "" : Ink(bonus.name + ":", Gold) + " " + bonus.line;
    }

    internal void OpenRunes() => OpenBuild(3);

    internal void OpenBuild(int tab)
    {
        if (GameState.Flow != FlowState.MarchRoute || !root.pause) return;
        if (opening) EndOpening();
        page.gameObject.SetActive(false);
        root.pause.OpenRoad(tab, () =>
        {
            if (page && GameState.Flow == FlowState.MarchRoute) ShowRoute();
        });
    }

    internal void ShowResult(RunResult result)
    {
        BeginPage();
        Backdrop();
        DrawRoute(true, result.won);
        DrawHeader(MarchRun.Stage, false);
        var field = MarchRun.Current;
        var bounds = ResultBounds;
        var panel = Plate(page, "March result", bounds.x, bounds.y, bounds.width, bounds.height);
        style.PanelCap(panel);
        string title = result.won ? "THE PALE KEEP HAS FALLEN" : "YOU FELL AT " + field.Name.ToUpperInvariant();
        Text(panel, title, 44, 44, 762, 62, WindowTitleSize, result.won ? Gold : Parchment, heading: true, center: true);
        string progress = $"Step {MarchRun.Stage + 1} of {MarchRun.Route.Length}";
        if (result.won) progress += "  ·  March time " + GMUIStyle.Clock(MarchRun.BattleSeconds);
        else
        {
            if (MarchRun.LastWave > 0) progress += field.Keep ? $"  ·  Court wave {MarchRun.LastWave}" :
                $"  ·  Wave {MarchRun.LastWave} of {MarchRun.Waves(field.Lord != null)}";
            if (field.Lord != null || field.Keep) progress += "  ·  " + (field.Lord ?? "The Pale Regent");
        }
        Text(panel, progress, 44, 123, 762, 55, center: true, wrap: true);
        style.Rule(panel, 90, 193, 670);
        Text(panel, $"Level {result.level}   ·   " + string.Join("   ·   ", Domains.Select(d =>
            Ink($"{d} {GMMapWords.Points(d)}", DomainInk(d)))), 44, 213, 762, 45, center: true);
        var again = style.Button(panel, "March again", 76, 294, 337, GM.I.RestartMarch, primary: true);
        var menu = style.Button(panel, "Main menu", 437, 294, 337, GameRequests.QuitToTitle.Invoke);
        again.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = menu };
        menu.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = again };
        again.Select(); // InputSystemUIInputModule submits the selected button with Enter or gamepad A.
        focus = 0;
    }
}

// Feather the painted stitching into darkness before the physical edge reaches the screen.
internal sealed class MarchHideVignette : MaskableGraphic
{
    internal const int FadeSteps = 4;
    const int Columns = FadeSteps + 2;
    readonly (Vector2 north, Vector2 south)[] edges = new (Vector2, Vector2)[2 * Columns];
    Vector2 centre;
    float zoom;

    internal void SetColumn(int i, Vector2 nw, Vector2 sw, Vector2 ne, Vector2 se)
    {
        edges[i] = (nw, sw);
        edges[Columns + i] = (ne, se);
    }

    internal void Paint(Vector2 viewCentre, float scale, float padding, Vector2 nw, Vector2 sw, Vector2 ne, Vector2 se)
    {
        Vector2 side = padding * Vector2.right;
        SetColumn(Columns - 1, nw - side, sw - side, ne + side, se + side);
        centre = viewCentre;
        zoom = scale;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        for (int i = 0; i < edges.Length; i++)
        {
            int column = i % Columns;
            var shade = new Color32(15, 9, 10, (byte)(255 * Mathf.SmoothStep(0, 1, column / (float)FadeSteps)));
            Add(edges[i].north, shade);
            Add(edges[i].south, shade);
            if (column == 0) continue;
            int v = 2 * i;
            mesh.AddTriangle(v - 2, v, v + 1);
            mesh.AddTriangle(v - 2, v + 1, v - 1);
        }

        void Add(Vector2 point, Color32 shade)
        {
            Vector2 p = (point - centre) * zoom;
            mesh.AddVert(new Vector3(960 + p.x, -540 - p.y), shade, Vector2.zero);
        }
    }
}

// Layer the fog on the hide so the route, seals and selected cards stay legible above it.
internal sealed class MarchLanternFog : MaskableGraphic
{
    const int Columns = 40, Rows = 30;
    float front;
    Vector2 keep, clear;

    internal void Paint(float y, Vector2 keepCentre, Vector2 clearRadius)
    {
        if (Mathf.Approximately(front, y) && keep == keepCentre && clear == clearRadius) return;
        front = y;
        keep = keepCentre;
        clear = clearRadius;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        for (int row = 0; row <= Rows; row++)
            for (int column = 0; column <= Columns; column++)
            {
                float x = 1920f * column / Columns, y = 1080f * row / Rows;
                float fog = Mathf.SmoothStep(0, .60f, (front - y) / 180);
                var radius = new Vector2((x - keep.x) / Mathf.Max(1, clear.x),
                    (y - keep.y) / Mathf.Max(1, clear.y));
                fog *= Mathf.SmoothStep(0, 1, (radius.magnitude - .8f) / .45f);
                mesh.AddVert(new Vector3(x, -y), new Color32(26, 22, 48, (byte)(255 * fog)), Vector2.zero);
                if (row == 0 || column == 0) continue;
                int i = row * (Columns + 1) + column;
                mesh.AddTriangle(i - Columns - 2, i - Columns - 1, i);
                mesh.AddTriangle(i - Columns - 2, i, i - 1);
            }
    }
}

// One mesh per curved road: trim by travelled distance so the dashes and the reveal keep a steady pace.
internal sealed class MarchRoad : MaskableGraphic
{
    readonly Vector2[] samples = new Vector2[25];
    readonly float[] distances = new float[25];
    float width, dash, gap, shown = 1, scale;
    bool underlay;
    Vector2 start, endPoint;

    internal void Configure(Color ink, float thickness, float mark, float space, bool bed)
    {
        raycastTarget = false;
        color = ink;
        width = thickness;
        dash = mark;
        gap = space;
        underlay = bed;
    }

    internal void Place(Vector2 a, Vector2 b, float k)
    {
        if (a == start && b == endPoint && Mathf.Approximately(k,scale)) return;
        start = a;
        endPoint = b;
        scale = k;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (samples.Length - 1f);
            Vector2 p = PointAlong(a, b, t);
            samples[i] = new Vector2(p.x, -p.y);
            if (i > 0) distances[i] = distances[i - 1] + Vector2.Distance(samples[i - 1], samples[i]);
        }
        SetVerticesDirty();
    }

    internal static Vector2 PointAlong(Vector2 a, Vector2 b, float t) =>
        new(Mathf.SmoothStep(a.x, b.x, t), Mathf.Lerp(a.y, b.y, t));

    internal void Reveal(float amount)
    {
        if (Mathf.Approximately(shown, amount)) return;
        shown = amount;
        SetVerticesDirty();
    }

#if (GM_DEBUG || DEBUG) && !UNITY_EDITOR && !GM_SANDBOX
    internal bool AuditDotted => dash > 0;
    internal bool AuditDrawing => isActiveAndEnabled && shown > 0 && shown < 1;

    internal (Vector2 start, Vector2 end, Vector2 tip) AuditEndpoints(Camera camera)
    {
        float end = distances[distances.Length - 1] * shown;
        float tip = 0;
        for (float p = 0; p < end; p += (dash + gap) * scale)
            tip = Mathf.Min(p + dash * scale, end);
        int i = 1;
        while (i < distances.Length - 1 && distances[i] < tip) i++;
        Vector2 point = Vector2.Lerp(samples[i - 1], samples[i], Mathf.InverseLerp(distances[i - 1], distances[i], tip));
        return (Pixel(samples[0]), Pixel(samples[samples.Length - 1]), Pixel(point));

        Vector2 Pixel(Vector2 local) => RectTransformUtility.WorldToScreenPoint(camera, rectTransform.TransformPoint(local));
    }
#endif

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float end = distances[distances.Length - 1] * shown;
        if (scale <= 0) return;
        if (underlay && dash == 0) Stroke(0, end, 14 * scale, GMMenuStyle.WithAlpha(GMMenuStyle.Gold,.25f));
        if (underlay) Stroke(0, end, 12 * scale, new Color32(7, 8, 11, 230));
        if (dash <= 0) Stroke(0, end, width * scale, color);
        else for (float p = 0; p < end; p += (dash + gap) * scale)
            Stroke(p, Mathf.Min(p + dash * scale, end), width * scale, color);

        void Stroke(float start, float stop, float thickness, Color32 tint)
        {
            for (int i = 1; i < samples.Length; i++)
            {
                float a = distances[i - 1], b = distances[i];
                if (b <= start || a >= stop || stop <= start) continue;
                Vector2 v = samples[i] - samples[i - 1];
                Vector2 normal = new Vector2(-v.y, v.x).normalized * (thickness / 2);
                Vector2 p = samples[i - 1] + v * Mathf.InverseLerp(a, b, start);
                Vector2 q = samples[i - 1] + v * Mathf.InverseLerp(a, b, stop);
                int n = mesh.currentVertCount;
                mesh.AddVert(p - normal, tint, Vector2.zero);
                mesh.AddVert(p + normal, tint, Vector2.zero);
                mesh.AddVert(q + normal, tint, Vector2.zero);
                mesh.AddVert(q - normal, tint, Vector2.zero);
                mesh.AddTriangle(n, n + 1, n + 2);
                mesh.AddTriangle(n, n + 2, n + 3);
            }
        }
    }
}
