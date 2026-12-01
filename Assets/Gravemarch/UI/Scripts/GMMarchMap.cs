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
using UnityEngine.UI;
using static GMMenuStyle;

// Geometry is authored top-left in the same 1920 x 1080 space as the conquest UI.
[DefaultExecutionOrder(-150)]
internal sealed class GMMarchMap : MonoBehaviour
{
    // The box sprite's 180 px border is sliced at 8x (22.5 reference px).
    const float CardWidth = 460, CardHeight = 684, Padding = 50;
    const float Inside = CardWidth - 2 * Padding;
    const float HalfFade = .2f;
    static readonly Color LordRed = GMMapWords.Red;
    static readonly Vector2[] Anchors = {
        new(.24f, .035f), new(.38f, .14f), new(.465f, .25f), new(.565f, .36f), new(.545f, .475f),
        new(.40f, .59f), new(.395f, .71f), new(.535f, .835f), new(.74f, .965f)
    };
    static readonly Vector2 Home = new(960, 560);
    static readonly Rect Header = new(560, 22, 800, 150), LeftCard = new(40, 160, 460, 684),
        RightCard = new(1420, 160, 460, 684), BuildPlate = new(40, 868, 460, 190),
        MenuButton = new(40, 45, 320, 64), Runes = new(1420, 880, 460, 64), Skills = new(1420, 962, 460, 64), HomeButton = new(780, 994, 360, 64);
    const float Lens = .128f;
    const float LordLabelWidth = 304;

    sealed class Site
    {
        internal int step, side;
        internal Vector2 uv, p;
        internal RectTransform token, label;
        internal float size;
        internal MarchRoad incoming, outgoing, tie;
        internal bool open, current, keep, ahead;
    }

    readonly List<Site> sites = new();
    readonly List<Rect> usedLabels = new();
    Matrix4x4 projection;
    Bounds hideBounds;
    Vector2 centre, overview, roadMin, roadMax, easeFrom, easeTo, pressPixel, grab, zoomPin, zoomPointer;
    float fit, overviewPan, zoom, zoomFrom, zoomGoal, zoomAt, easeAt;
    bool panning, dragging, easing, zooming, resultView;
    int dragEnd;
    Vector2Int viewport;

    sealed class Choice
    {
        internal MarchRun.Node field;
        internal Image frame, rim, glow;
        internal GMMenuButton button;
        internal MarchRoad road;
        internal readonly List<Graphic> forkArt = new();
    }

    GMMenuStyle style;
    GMUIRoot root;
    Canvas canvas;
    RectTransform page, sheet;
    Image curtain;
    Coroutine reveal;
    Camera framedCamera;
    Texture2D fields;
    TMP_FontAsset displayFace, bodyFace;
    Choice[] choices;
    TMP_Text buildPoints;
    int focus, openedFrame;
    float drawnAt;
    bool viewingRunes;
    internal RectTransform Page => page;
    internal bool TakenVisible { get; private set; }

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
        sites.Clear();
        panning = dragging = easing = zooming = false;
        dragEnd = -1;
        TakenVisible = viewingRunes = false;
        sheet = null;
        choices = null;
        buildPoints = null;
        if (!page) return;
        page.gameObject.SetActive(false);
        Destroy(page.gameObject);
        page = null;
    }

    internal IEnumerator FadeOut(int chosen = -1)
    {
        if (chosen >= 0)
            for (int i = 0; i < choices.Length; i++)
                if (i != chosen)
                    foreach (var graphic in choices[i].forkArt)
                        graphic.CrossFadeAlpha(0f, HalfFade, true);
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
        if (choices != null)
            foreach (var choice in choices)
                if (choice.road) choice.road.Reveal(Mathf.Clamp01((Time.unscaledTime - drawnAt) / .5f));
        if (GM.I.LoadingScene) return;
        var kb = Keyboard.current;
        if (viewingRunes)
        {
            if (!root.RunesOpen) ShowRoute();
            return;
        }
        if (sheet)
        {
            if (kb?.tabKey.wasPressedThisFrame == true || kb?.escapeKey.wasPressedThisFrame == true ||
                Gamepad.current?.buttonEast.wasPressedThisFrame == true) CloseSheet();
            return;
        }
        if (GameState.Flow == FlowState.MarchResult && openedFrame != Time.frameCount)
        {
            bool noSelection = !EventSystem.current || !EventSystem.current.currentSelectedGameObject;
            bool submit = kb?.enterKey.wasPressedThisFrame == true || Gamepad.current?.buttonSouth.wasPressedThisFrame == true;
            if (kb?.rKey.wasPressedThisFrame == true || (noSelection && submit)) GM.I.RestartMarch();
        }
        if (GameState.Flow != FlowState.MarchRoute) return;
        UpdateView();
        if (kb?.digit1Key.wasPressedThisFrame == true) GM.I.ChooseMarchNode(0);
        else if (kb?.digit2Key.wasPressedThisFrame == true) GM.I.ChooseMarchNode(1);
        else if (kb?.spaceKey.wasPressedThisFrame == true) LookAtStep(MarchRun.Stage + 1);
        else if (kb?.gKey.wasPressedThisFrame == true) OpenRunes();
        else if (kb?.tabKey.wasPressedThisFrame == true) OpenSheet();
    }

#if GM_SANDBOX
    internal void ShowMenu(Action march, Action training)
    {
        BeginPage();
        var panel = style.Window(page, "Sandbox menu", Small);
        style.Title(panel, "GRAVEMARCH", 160, 42, 440, 70, WindowTitleSize);
        style.Button(panel, "THE MARCH", 130, 156, 500, march, primary: true, dressed: true);
        style.Button(panel, "KNIGHT SANDBOX", 130, 246, 500, () => { Hide(); training(); }, dressed: true);
    }
#endif

    RectTransform Plate(RectTransform parent, string name, float x, float y, float w, float h) =>
        style.Panel(parent, name, x, y, w, h, Iron, style.Art.oak);

    TMP_Text Text(RectTransform parent, string text, float x, float y, float w, float h, float size = BodySize,
        Color? ink = null, bool heading = false, bool center = false, bool wrap = false)
    {
        var label = style.Label(parent, text, x, y, w, h, size, ink, center, heading);
        var font = heading ? displayFace : bodyFace;
        if (font) label.font = font;
        label.enableAutoSizing = true;
        label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        return label;
    }

    GMMenuButton Button(RectTransform parent, string caption, float x, float y, float w, Action action)
    {
        var rect = Node(parent, caption, x, y, w, 64);
        Hit(rect);
        var button = rect.gameObject.AddComponent<GMMenuButton>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var back = Layer(rect, style.Art.buttonBack, Iron, true, BarTrimScale);
        var edge = Layer(rect, style.Art.button, PlateTrim, true, BarTrimScale);
        var gold = Layer(rect, style.Art.button, Gold, true, BarTrimScale);
        var label = Text(rect, caption, 37, 0, w - 74, 64, 26, heading: true, center: true);
        button.Bind(back, edge, gold, label, railCell: false, main: false,
            glyph: null, glow: null, flare: null, list: false, trailingIcon: false);
        button.onClick.AddListener(() => action());
        return button;
    }

    void Backdrop()
    {
        var map = FindAnyObjectByType<ConquestMap>();
        if (map)
        {
            foreach (var group in new[] { "Provinces", "Lights", "Fx" })
                map.transform.Find(group)?.gameObject.SetActive(false);
            var terrain = map.transform.Find("Terrain/MapTerrain")?.GetComponent<Renderer>();
            if (terrain)
            {
                // The conquest hide also has the twenty seals painted into its albedo.
                // Override this scene's renderer so the shared conquest material stays intact.
                var hide = new MaterialPropertyBlock();
                terrain.GetPropertyBlock(hide);
                hide.SetTexture("_BaseMap", Resources.Load<Texture2D>("MarchHide"));
                hide.SetColor("_BaseColor", new Color(.8f, .8f, .8f, 1f));
                terrain.SetPropertyBlock(hide);
                framedCamera = GM.I.cam;
                hideBounds = terrain.bounds;
            }
        }
        Layer(page, style.Art.oak, WithAlpha(Color.black, .20f), true);
        Layer(page, style.Art.vignette, WithAlpha(Color.black, .68f));
    }

    internal void ShowTaken()
    {
        BeginPage();
        var field = MarchRun.Current;
        var line = Plate(page, "Field taken", 408, 186, 1104, 94);
        Text(line, field.Name.ToUpperInvariant() + " TAKEN  ·  " + Ink(field.Reward, DomainInk(field.Domain)),
            42, 12, 1020, 70, WindowTitleSize, Gold, heading: true, center: true);
        TakenVisible = true;
    }

    internal void ShowRoute()
    {
        BeginPage();
        Backdrop();
        int next = MarchRun.Stage + 1;
        choices = new Choice[MarchRun.Route[next].Length];
        for (int i = 0; i < choices.Length; i++)
            choices[i] = new Choice { field = MarchRun.NodeAt(next, i) };
        drawnAt = Time.unscaledTime;
        DrawRoute(false, false);
        var header = Plate(page, "Next battle", Header.x, Header.y, Header.width, Header.height);
        Hit(header);
        style.PanelCap(header);
        Text(header, "THE MARCH", 40, 12, 720, 45, WindowTitleSize, heading: true, center: true);
        for (int i = 0; i < Anchors.Length; i++)
        {
            int step = i;
            var kind = MarchRun.Route[i][0].Kind;
            Color ink = i < next ? Gold : kind == MarchRun.StepKind.Battle ? Parchment : LordRed;
            float size = kind == MarchRun.StepKind.Keep ? 48 : 36;
            var pip = Node(header, "Step " + (i + 1), 400 + (i - 4) * 64 - 28, 54, 56, 48);
            Hit(pip);
            if (i == next) Picture(pip, root.battle.sigilReadyGlow.sprite, -8, -12, 72, 72, WithAlpha(Parchment, .7f));
            Picture(pip, style.Art.pip, (56 - size) / 2, (48 - size) / 2, size, size,
                WithAlpha(ink, i <= next ? 1f : kind == MarchRun.StepKind.Battle ? .35f : .65f));
            var button = pip.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => LookAtStep(step));
        }
        int battles = 0;
        while (next + battles < Anchors.Length && MarchRun.Route[next + battles][0].Kind == MarchRun.StepKind.Battle)
            battles++;
        string ahead = choices[0].field.Keep ? "The Pale Regent" : battles == 0 ? "A Lord stands in your way" :
            battles + (battles == 1 ? " battle" : " battles") + " to the next Lord";
        Text(header, $"Step {next + 1} of {Anchors.Length}  ·  {ahead}", 32, 99, 736, 35, CaptionSize, Muted, center: true);
        for (int i = 0; i < choices.Length; i++)
            DrawCard(i, choices.Length == 2 && i == 0 ? LeftCard.x : RightCard.x, RightCard.y);
        var build = Plate(page, "Your build", 40, 868, 460, 190);
        Hit(build);
        Text(build, "YOUR BUILD", Padding, 24, Inside, 42, PanelTitleSize, heading: true);
        int skills = GameState.Skills.Count(s => s != null);
        Text(build, $"Knight  ·  Level {GM.I.campaign.build.level}  ·  {skills} {(skills == 1 ? "skill" : "skills")}", Padding, 67, Inside, 37);
        buildPoints = Text(build, "", Padding, 110, Inside, 45, BodySize);
        style.Button(page, "MAIN MENU", MenuButton.x, MenuButton.y, MenuButton.width,
            GameRequests.QuitToTitle.Invoke, height: MenuButton.height, icon: GMMenuDressingArt.Piece.Flag);
        Button(page, "RUNES (G)", 1420, 880, 460, OpenRunes);
        Button(page, "SKILLS AND STATS (TAB)", 1420, 962, 460, OpenSheet);
        Button(page, "MY POSITION (SPACE)", HomeButton.x, HomeButton.y, HomeButton.width, () => LookAtStep(next));
        FocusChoice(Mathf.Clamp(focus, 0, choices.Length - 1));
    }

    // Work in the authored camera's projected hide plane. Applying the same crop to the 3D
    // projection and the UI points keeps a grabbed texel under the mouse, including in perspective.
    float PixelScale => Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
    Vector2 ToPage(Vector2 pixel) => new(960 + (pixel.x - Screen.width * .5f) / PixelScale,
        540 - (pixel.y - Screen.height * .5f) / PixelScale);
    Vector2 BasePoint(Vector2 uv)
    {
        if (!framedCamera) return new Vector2(1650 * uv.x, -929 * uv.y);
        Vector3 world = new(Mathf.Lerp(hideBounds.min.x, hideBounds.max.x, uv.x), hideBounds.center.y,
            Mathf.Lerp(hideBounds.min.z, hideBounds.max.z, uv.y));
        Vector4 clip = projection * (framedCamera.worldToCameraMatrix * new Vector4(world.x, world.y, world.z, 1));
        return new Vector2(clip.x * Screen.width, -clip.y * Screen.height) / (2 * clip.w * PixelScale);
    }
    Vector2 Project(Vector2 uv) => Home + (BasePoint(uv) - centre) * (fit * zoom);
    Vector2 NodeUV(int step, int side) => Anchors[step] + (MarchRun.Route[step].Length == 2 ?
        Vector2.right * (side == 0 ? -Lens : Lens) : Vector2.zero);
    Vector2 Join(int step) => Project((Anchors[step] + Anchors[step + 1]) * .5f);

    void MeasureView()
    {
        viewport = new Vector2Int(Screen.width, Screen.height);
        if (framedCamera)
        {
            framedCamera.ResetProjectionMatrix();
            projection = framedCamera.projectionMatrix;
        }
        roadMin = roadMax = BasePoint(Anchors[0]);
        for (int i = 0; i < Anchors.Length; i++)
            for (int s = 0; s < MarchRun.Route[i].Length; s++)
            {
                var point = BasePoint(NodeUV(i, s));
                roadMin = Vector2.Min(roadMin, point);
                roadMax = Vector2.Max(roadMax, point);
            }
        // Fit the projected road between the plates, allowing for the Keep and start sockets.
        var topLeft = new Vector2(LeftCard.xMax + 52, Header.yMax + 48);
        var bottomRight = new Vector2(RightCard.xMin - 52, HomeButton.yMin - 40);
        var room = bottomRight - topLeft;
        var span = roadMax - roadMin;
        fit = Mathf.Min(room.x / span.x, room.y / span.y);
        // A wheel zoom can settle at either pan limit. Leave half a fork caption on each edge.
        float captionRoom = RightCard.xMin - LeftCard.xMax - LordLabelWidth;
        overviewPan = Mathf.Max(0, captionRoom / fit - span.x) / 2;
        overview = (roadMin + roadMax) / 2 + (Home - (topLeft + bottomRight) / 2) / fit;
    }

    void LookAtStep(int step)
    {
        if (step < 0 || step >= Anchors.Length) return;
        easeFrom = centre;
        easeTo = step <= MarchRun.Stage ? BasePoint(NodeUV(step, MarchRun.Path[step])) : BasePoint(Anchors[step]);
        easeAt = Time.unscaledTime;
        zoomFrom = zoom;
        easing = true;
        zooming = panning = dragging = false;
    }

    void ClampView()
    {
        // At the overview keep both endpoints clear of the header and the home button.
        float t = zoom - 1;
        var margin = Vector2.one * (120 / (fit * zoom));
        var overviewRoom = Vector2.right * overviewPan;
        var min = Vector2.Lerp(overview - overviewRoom, roadMin - margin, t);
        var max = Vector2.Lerp(overview + overviewRoom, roadMax + margin, t);
        centre = new Vector2(Mathf.Clamp(centre.x, min.x, max.x), Mathf.Clamp(centre.y, min.y, max.y));
    }

    void UpdateView()
    {
        var oldCentre = centre;
        float oldZoom = zoom;
        bool resized = viewport.x != Screen.width || viewport.y != Screen.height;
        if (resized)
        {
            MeasureView();
            centre = BasePoint(Anchors[MarchRun.Stage + 1]);
            zoom = zoomGoal = 2;
            easing = zooming = dragging = panning = false;
        }
        var mouse = Mouse.current;
        if (mouse != null)
        {
            Vector2 pixel = mouse.position.ReadValue(), point = ToPage(pixel);
            bool onHide = OnMap(point);
            if (mouse.leftButton.wasPressedThisFrame && onHide)
            {
                pressPixel = pixel;
                grab = centre + (point - Home) / (fit * zoom);
                panning = true;
            }
            if (panning && mouse.leftButton.isPressed)
            {
                if (!dragging && (pixel - pressPixel).sqrMagnitude >= 36) dragging = true;
                if (dragging)
                {
                    centre = grab - (point - Home) / (fit * zoom);
                    easing = zooming = false;
                }
            }
            if (mouse.leftButton.wasReleasedThisFrame || !mouse.leftButton.isPressed)
            {
                if (dragging) dragEnd = Time.frameCount;
                dragging = panning = false;
            }
            float wheel = mouse.scroll.ReadValue().y;
            if (onHide && !dragging && wheel != 0)
            {
                float ticks = Mathf.Abs(wheel) >= 120 ? wheel / 120 : Mathf.Sign(wheel);
                zoomGoal = Mathf.Clamp((zooming ? zoomGoal : zoom) + .2f * ticks, 1, 2);
                zoomFrom = zoom;
                zoomPointer = point;
                zoomPin = centre + (point - Home) / (fit * zoom);
                zoomAt = Time.unscaledTime;
                zooming = true;
                easing = false;
            }
        }
        if (easing)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - easeAt) / .5f);
            float blend = Mathf.SmoothStep(0, 1, t);
            centre = Vector2.Lerp(easeFrom, easeTo, blend);
            zoom = Mathf.Lerp(zoomFrom, 2, blend);
            easing = t < 1;
        }
        else if (zooming)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - zoomAt) / .12f);
            zoom = Mathf.SmoothStep(zoomFrom, zoomGoal, t);
            centre = zoomPin - (zoomPointer - Home) / (fit * zoom);
            zooming = t < 1;
        }
        ClampView();
        if (resized || oldCentre != centre || oldZoom != zoom) LayoutRoad();
    }

    bool OnMap(Vector2 p) => new Rect(0, 0, 1920, 1080).Contains(p) && !Obscured(new Rect(p, Vector2.one));
    bool Obscured(Rect r)
    {
        return Header.Overlaps(r) || RightCard.Overlaps(r) || (choices?.Length == 2 && LeftCard.Overlaps(r)) ||
            BuildPlate.Overlaps(r) || Runes.Overlaps(r) || Skills.Overlaps(r) || HomeButton.Overlaps(r) || MenuButton.Overlaps(r);
    }

    void DrawRoute(bool result, bool won)
    {
        resultView = result;
        int at = MarchRun.Stage, next = at + 1;
        MeasureView();
        zoom = zoomGoal = 2;
        centre = at < 0 ? BasePoint(Anchors[0]) : BasePoint(NodeUV(at, MarchRun.Path[at]));
        if (result) centre.y += 337 / (fit * zoom); // the verdict sits below the fallen flag
        else LookAtStep(next);
        for (int step = 0; step < Anchors.Length; step++)
            for (int side = 0; side < MarchRun.Route[step].Length; side++)
            {
                bool open = !result && step == next, visited = step <= at;
                bool chosen = visited && MarchRun.Path[step] == side;
                bool current = chosen && step == at;
                var site = new Site { step = step, side = side, uv = NodeUV(step, side), open = open,
                    current = current, ahead = !visited && !open, keep = MarchRun.Route[step][0].Keep };
                sites.Add(site);
                if (step > 0) site.incoming = Segment(chosen, open, visited && !chosen);
                if (step + 1 < Anchors.Length) site.outgoing = Segment(chosen && !current, current && !result, visited && !chosen);
                if (open)
                {
                    var c = choices[side];
                    c.road = site.incoming;
                    if (site.incoming) { c.forkArt.Add(site.incoming); site.incoming.Reveal(0); }
                    if (site.outgoing) c.forkArt.Add(site.outgoing);
                    site.tie = Road(Bronze, 3, 0, 0, false, true);
                    c.forkArt.Add(site.tie);
                }
            }
        foreach (var site in sites) DrawNode(site, won);
        LayoutRoad();
    }

    MarchRoad Segment(bool gold, bool open, bool passed)
    {
        return Road(gold ? Gold : open ? Parchment : WithAlpha(Parchment, passed ? .18f : .45f),
            gold || open ? 6 : 4, gold ? 0 : open ? 16 : 3, open ? 11 : 13, gold || open);
    }

    MarchRoad Road(Color ink, float width, float dash, float gap, bool underlay, bool straight = false)
    {
        var road = Node(page, "Road", 0, 0, 1920, 1080).gameObject.AddComponent<MarchRoad>();
        road.Configure(ink, width, dash, gap, underlay, straight);
        return road;
    }

    void DrawNode(Site s, bool won)
    {
        var field = MarchRun.NodeAt(s.step, s.side);
        bool visited = s.step <= MarchRun.Stage;
        bool passed = visited && MarchRun.Path[s.step] != s.side;
        bool fell = resultView && !won && s.current;
        bool taken = visited && !passed && !fell;
        bool lord = field.Kind == MarchRun.StepKind.Lord, boss = lord || s.keep;
        float size = s.size = s.keep ? 136 : passed ? 48 : visited ? 92 : s.open ? (lord ? 104 : 108) : lord ? 72 : 64;
        var token = s.token = Node(page,"Road socket", 0, 0, size, size);
        var art = GMMapArt.Current;
        if (passed)
        {
            Picture(token, style.Art.recess, 0, 0, size, size, WithAlpha(IronTrim, .35f));
            return;
        }
        Color accent = taken ? Gold : boss ? LordRed : Parchment;
        Image glow = null;
        if (s.keep || s.open || taken || s.current)
        {
            float halo = s.keep ? 260 : s.current ? 200 : taken ? 152 : 220;
            glow = Picture(token, root.battle.sigilReadyGlow.sprite, (size - halo)/2, (size - halo)/2, halo, halo, WithAlpha(accent, .48f));
        }
        Picture(token, style.Art.recess, 4, 4, size - 8, size - 8, InsetIron);
        var rim = Picture(token, s.keep ? style.Art.bronzeRing : !taken && lord ? art.Sprite(GMMapArt.Ring) : style.Art.socket,
            0, 0, size, size, s.ahead && !s.keep ? Empty : accent);
        var icon = art.Sprite(s.keep ? GMMapArt.Mark + "Home_01_Clean" : taken ? GMMapArt.Mark + "Flag_01_Clean" :
            lord ? GMMapArt.Helm : GMMapArt.Swords);
        Picture(token, icon, size * .24f, size * .24f, size * .52f, size * .52f,
            s.ahead && !s.keep ? (lord ? WithAlpha(LordRed, .55f) : IronTrim) : accent);
        if (fell)
        {
            Picture(token, art.Sprite(GMMapArt.Seal), size - 41, size - 43, 48, 48, LordRed);
            Picture(token, art.Sprite(GMMapArt.Skull), size - 39, size - 41, 44, 44, LordRed);
        }
        if (s.open)
        {
            choices[s.side].rim = rim;
            choices[s.side].glow = glow;
            choices[s.side].forkArt.AddRange(token.GetComponentsInChildren<Graphic>());
            Target(token, s.side);
        }
        if (s.ahead && !s.keep && (!lord || s.side != MarchRun.Route[s.step].Length - 1)) return;
        if (resultView && !s.current && !s.keep) return;
        string name = s.keep ? "THE PALE KEEP" : s.ahead ? "A Lord waits here" : (field.Lord ?? field.Name).ToUpperInvariant();
        string detail = fell ? "You fell here" : s.current ? "You stand here" : s.open ? field.Reward :
            s.keep ? "The Pale Regent" : "";
        float width = s.open && lord ? LordLabelWidth : s.keep ? 270 : 260;
        float titleHeight = lord && !s.ahead ? 57 : 31;
        const float labelInset = 16, detailHeight = 30;
        var tag = s.label = Node(page, "Road label", 0, 0, width, titleHeight + 2 * labelInset +
            (detail.Length > 0 ? detailHeight : 0));
        var title = Text(tag, name, labelInset, labelInset, width - 2 * labelInset, titleHeight, CaptionSize,
            taken ? Gold : s.ahead && !s.keep ? Muted : boss ? LordRed : Parchment, heading: !s.ahead || s.keep, center:true, wrap:lord);
        if (s.open) choices[s.side].forkArt.Add(title);
        if (detail.Length > 0)
        {
            var sub = Text(tag, detail, labelInset, labelInset + titleHeight, width - 2 * labelInset, detailHeight, CaptionSize, s.open ? DomainInk(field.Domain) : Muted, center:true);
            if (s.open) choices[s.side].forkArt.Add(sub);
        }
    }

    void LayoutRoad()
    {
        float z = fit * zoom, k = Mathf.Lerp(.6f, 1, zoom - 1);
        if (framedCamera)
        {
            Vector2 offset = Home - new Vector2(960, 540) - centre * z;
            var crop = Matrix4x4.identity;
            crop.m00 = crop.m11 = z;
            crop.m03 = 2 * offset.x * PixelScale / Screen.width;
            crop.m13 = -2 * offset.y * PixelScale / Screen.height;
            framedCamera.projectionMatrix = crop * projection;
        }
        foreach (var s in sites)
        {
            Vector2 p = s.p = Project(s.uv);
            float half = s.size * k / 2;
            s.token.localScale = Vector3.one * k;
            s.token.anchoredPosition = new Vector2(p.x - half, half - p.y);
            // Keep the road attached to its actual hide point; only the endpoint marker docks.
            var bounds = new Rect(p.x - half, p.y - half, half * 2, half * 2);
            if (s.keep && (bounds.xMin < 8 || bounds.xMax > 1912 || bounds.yMin < 8 ||
                bounds.yMax > 1072 || Obscured(bounds) || (resultView && bounds.Overlaps(Verdict))))
                PinKeep(s, half);
            if (s.incoming) s.incoming.Place(Join(s.step - 1), p, k);
            if (s.outgoing) s.outgoing.Place(Join(s.step), p, k);
            if (s.tie)
            {
                bool left = choices.Length == 2 && s.side == 0;
                bool visible = s.p == p && p.x >= 520 && p.x <= 1400 && p.y >= 180 && p.y <= 1060;
                s.tie.enabled = visible;
                if (visible) s.tie.Place(new Vector2(left ? 500 : 1420, Mathf.Clamp(p.y, 180, 830)),
                    p + Vector2.right * (left ? -half : half), 1);
            }
        }
        usedLabels.Clear();
        // Reserve the available label space for actionable nodes first, including on the overview.
        for (int priority = -1; priority <= 2; priority++)
            foreach (var s in sites)
                if (s.label && (s.keep ? -1 : s.open ? 0 : s.current ? 1 : 2) == priority) PlaceLabel(s, k);
    }

    static readonly Rect Verdict = new(535, 360, 850, 408);
    static readonly Vector2 KeepPin = new(1490, 80);
    static void PinKeep(Site s, float half)
    {
        s.p = KeepPin;
        s.token.anchoredPosition = new Vector2(s.p.x - half, half - s.p.y);
    }

    void PlaceLabel(Site s, float k)
    {
        Vector2 size = s.label.sizeDelta;
        float half = s.size * k / 2 + 8;
        bool left = MarchRun.Route[s.step].Length == 2 && s.side == 0;
        bool shown = false;
        if ((zoom >= 1.4f || s.open || s.current || s.keep) &&
            (resultView || OnMap(s.p)))
        {
            float outside = left ? s.p.x - half - size.x : s.p.x + half;
            float inside = left ? s.p.x + half : s.p.x - half - size.x;
            float beside = s.open ? s.p.y - size.y - 7 : s.p.y - size.y / 2;
            float below = s.p.y + half, above = s.p.y - half - size.y;
            float middle = s.p.x - size.x / 2;
            bool Flanks(float y) => TryPlace(outside, y) || TryPlace(inside, y);
            bool Stacked(float x, float y)
            {
                if (choices?.Length == 2) x = Mathf.Clamp(x, LeftCard.xMax + 6, RightCard.xMin - size.x - 6);
                return x <= s.p.x && s.p.x <= x + size.x && TryPlace(x, y);
            }
            bool CentreLabels() => Stacked(middle, below) || Stacked(middle, above);
            shown = s.keep ? CentreLabels() || Flanks(beside) : Flanks(beside) || CentreLabels();
            if (!shown) shown = Flanks(s.p.y + 7) || Flanks(s.p.y - size.y - 7);
            float shift = size.x * .35f;
            if (!shown) shown = Stacked(middle - shift, below) || Stacked(middle + shift, below) ||
                                Stacked(middle - shift, above) || Stacked(middle + shift, above);
        }
        if (s.keep && (!shown || s.p == KeepPin))
        {
            if (shown) usedLabels.RemoveAt(usedLabels.Count - 1);
            PinKeep(s, s.size * k / 2);
            var dock = new Rect(KeepPin.x + half, KeepPin.y - size.y / 2, size.x, size.y);
            s.label.anchoredPosition = new Vector2(dock.x, -dock.y);
            usedLabels.Add(dock);
            if (s.tie) s.tie.enabled = false;
            shown = true;
        }
        if (s.label.gameObject.activeSelf != shown) s.label.gameObject.SetActive(shown);

        bool TryPlace(float x, float y)
        {
            var rect = new Rect(x, y, size.x, size.y);
            if (rect.xMin < 8 || rect.xMax > 1912 || rect.yMin < 8 || rect.yMax > 1072 ||
                (!resultView && Obscured(rect)) || (resultView && rect.Overlaps(Verdict))) return false;
            foreach (var other in sites)
            {
                if (other == s) continue;
                float r = other.size * k/2 + 3;
                if (rect.Overlaps(new Rect(other.p.x - r, other.p.y - r, r * 2, r * 2))) return false;
            }
            foreach (var used in usedLabels) if (rect.Overlaps(used)) return false;
            s.label.anchoredPosition = new Vector2(x, -y);
            usedLabels.Add(rect);
            return true;
        }
    }

#if GM_SANDBOX
    internal IEnumerator CaptureTestRoad(int step)
    {
        if (step != 0 && step != 3 && step != 6) yield break;
        // The driver can choose on the first frame. Capture after the same visible opening ease.
        centre = BasePoint(Anchors[step]);
        zoom = 2;
        easing = zooming = false;
        LayoutRoad();
        yield return new WaitForEndOfFrame();
        Save("road-step" + (step + 1));
        if (step == 3)
        {
            zoom = 1;
            centre = overview;
            LayoutRoad();
            yield return new WaitForEndOfFrame();
            Save("road-zoomout");
            zoom = 2;
            centre = BasePoint(Anchors[step]);
            LayoutRoad();
        }

        void Save(string name)
        {
            Texture2D frame = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(Path.Combine(GMMapUi.Argument("-marchtest"), name+".png"), frame.EncodeToPNG()); }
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
        button.onClick.AddListener(() =>
        {
            if (!dragging && dragEnd != Time.frameCount) GM.I.ChooseMarchNode(side);
        });
        target.gameObject.AddComponent<GMMenuHover>().Enter = () => FocusChoice(side);
    }

    void DrawCard(int side, float x, float y)
    {
        var choice = choices[side];
        var field = choice.field;
        var card = Plate(page, field.Name, x, y, CardWidth, CardHeight);
        Target(card, side);
        choice.frame = Layer(card, style.Art.plate, Gold, true, PanelTrimScale);
        bool lord = field.Lord != null;
        Text(card, field.Keep ? "FINAL BATTLE" : lord ? "LORD BATTLE" : "BATTLE",
            Padding, 33, Inside - 65, 32, CaptionSize, lord || field.Keep ? LordRed : Muted);
        if (!field.Keep)
        {
            Picture(card, style.Art.pip, CardWidth - Padding - 42, 28, 42, 42, Bronze);
            Text(card, (side + 1).ToString(), CardWidth - Padding - 42, 33, 42, 32, center: true);
        }
        // Rows from the top: Cold Harrow / Keep Terrace, Gallows Heath / Pale Keep, Cinder Seat / Scorchmoor.
        var photo = Node(card, field.Scene, 28, 70, 404, 176).gameObject.AddComponent<RawImage>();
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
        Text(card, field.Name.ToUpperInvariant(), Padding, 247, Inside, 43, WindowTitleSize, heading: true);
        style.Rule(card, Padding, 290, Inside, 6);
        Row("Battlefield", field.Landmark, 297);
        Row("Enemy", field.Faction, 328);
        var preview = MarchRoster.Preview(MarchRun.Stage + 2, field);
        if (preview != null) Text(card, "New enemy: " + preview, Padding, 359, Inside, 32, CaptionSize);
        Row("Length", field.Length, 390);
        if (lord) Row("Lord", field.Lord, 421);
        void Row(string key, string value, float top)
        {
            Text(card, key, Padding, top, 111, 34, CaptionSize, Muted);
            Text(card, value, Padding + 114, top, Inside - 114, 34);
        }

        float rewardY = lord ? 456 : 442;
        var reward = style.Inset(card, "Reward", Padding, rewardY, Inside, 587 - rewardY);
        var glyph = GMUIStyle.DomainIcon(field.Domain);
        var ink = DomainInk(field.Domain);
        Picture(reward, glyph ? glyph : style.Art.pip, 18, 19, 38, 38, ink);
        Text(reward, field.Reward, 64, 15, Inside - 84, 36, PanelTitleSize, ink, heading: true);
        int before = GMMapWords.Points(field.Domain), gain = field.Gain;
        string change = field.Keep ? "The march is won." : gain == 0 ? "Rune goes to your pouch." :
            $"{field.Domain} goes from {before} to {before + gain}.";
        var bonus = !field.Keep ? GMMapWords.Unlocks(field.Domain, gain).FirstOrDefault() : null;
        Text(reward, change, 18, 48, Inside - 36, 40, CaptionSize);
        if (bonus != null)
            Text(reward, bonus.name + " switches on.", 18, 78, Inside - 36, 40, CaptionSize);
        string action = field.Keep ? "STORM THE PALE KEEP" : lord ? "FIGHT " + field.Lord.Split(' ')[0].ToUpperInvariant() :
            "MARCH TO " + field.Name.ToUpperInvariant();
        choice.button = Button(card, action, 28, 604, CardWidth - 56, () => GM.I.ChooseMarchNode(side));
    }

    void FocusChoice(int side)
    {
        if (choices == null || !buildPoints || !page.gameObject.activeSelf || sheet) return;
        focus = side;
        for (int i = 0; i < choices.Length; i++)
        {
            bool hot = i == side;
            var c = choices[i];
            bool boss = c.field.Kind != MarchRun.StepKind.Battle;
            var ink = c.field.Keep ? LordRed : hot ? Gold : boss ? LordRed : Parchment;
            c.frame.enabled = hot;
            c.rim.color = ink;
            c.glow.color = WithAlpha(boss ? LordRed : ink, hot ? .54f : .28f);
            if (c.road) c.road.color = hot ? Gold : Parchment;
            c.button.SetPicked(hot);
        }
        var field = choices[side].field;
        buildPoints.text = string.Join("   ", Domains.Select(d =>
            Ink($"{d} {GMMapWords.Points(d)}", DomainInk(d)) +
            (field.Domain == d && field.Gain > 0 ? Ink($" +{field.Gain}", Gold) : "")));
    }

    internal void OpenRunes()
    {
        if (GameState.Flow != FlowState.MarchRoute) return;
        root.OpenRunes();
        if (!root.RunesOpen) return;
        viewingRunes = true;
        page.gameObject.SetActive(false);
    }

    void OpenSheet()
    {
        if (GameState.Flow != FlowState.MarchRoute || sheet) return;
        sheet = Plate(page, "Skills and stats", 320, 110, 1280, 860);
        // Full-page input shield behind the plate, including either fork node.
        var shield = Node(page, "Build backdrop", 0, 0, 1920, 1080);
        style.Shade(shield);
        sheet.SetAsLastSibling();
        shield.SetParent(sheet, true);
        shield.SetAsFirstSibling();
        Text(sheet, "SKILLS AND STATS", 48, 36, 1184, 58, WindowTitleSize, heading: true, center: true);
        Text(sheet, "Skills", 68, 118, 530, 50, PanelTitleSize, heading: true);
        Text(sheet, "Stats", 675, 118, 530, 50, PanelTitleSize, heading: true);
        var skills = GameState.Skills.Where(s => s != null).Select(s => $"{s.name}  ·  Level {s.level}").ToArray();
        var stats = GMSkillStats.HeroStats().Select(s => $"{s.label}   {s.now}").ToArray();
        Column(68, skills);
        Column(675, stats);
        Button(sheet, "BACK TO THE ROAD", 400, 747, 480, CloseSheet).Select();
        void Column(float x, string[] rows)
        {
            var column = Node(sheet, "Build list", x, 178, 536, 530);
            var scroll = Scroll(column, 0, 0, 536, 530);
            scroll.content.sizeDelta = new Vector2(536, Mathf.Max(530, rows.Length * 48));
            for (int i = 0; i < rows.Length; i++)
                Text(scroll.content, rows[i], 4, i * 48, 524, 46);
        }
    }

    void CloseSheet()
    {
        sheet.gameObject.SetActive(false);
        Destroy(sheet.gameObject);
        sheet = null;
    }

    internal void ShowResult(RunResult result)
    {
        BeginPage();
        Backdrop();
        DrawRoute(true, result.won);
        var field = MarchRun.Current;
        var panel = Plate(page, "March result", Verdict.x, Verdict.y, Verdict.width, Verdict.height);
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
        var again = style.Button(panel, "MARCH AGAIN", 76, 294, 337, GM.I.RestartMarch, primary: true, dressed: true);
        var menu = style.Button(panel, "MAIN MENU", 437, 294, 337, GameRequests.QuitToTitle.Invoke, dressed: true);
        again.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = menu };
        menu.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = again };
        again.Select(); // InputSystemUIInputModule submits the selected button with Enter or gamepad A.
        focus = 0;
    }
}

// One mesh per curved road: trim by travelled distance so the dashes and the reveal keep a steady pace.
internal sealed class MarchRoad : MaskableGraphic
{
    readonly Vector2[] samples = new Vector2[25];
    readonly float[] distances = new float[25];
    float width, dash, gap, shown = 1, scale;
    bool underlay, straight;
    Vector2 start, endPoint;

    internal void Configure(Color ink, float thickness, float mark, float space, bool bed, bool line)
    {
        raycastTarget = false;
        color = ink;
        width = thickness;
        dash = mark;
        gap = space;
        underlay = bed;
        straight = line;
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
            var p = Vector2.Lerp(a,b,t);
            if (!straight) p.x = Mathf.SmoothStep(a.x,b.x,t);
            samples[i] = new Vector2(p.x, -p.y);
            if (i > 0) distances[i] = distances[i - 1] + Vector2.Distance(samples[i - 1], samples[i]);
        }
        SetVerticesDirty();
    }

    internal void Reveal(float amount)
    {
        if (Mathf.Approximately(shown, amount)) return;
        shown = amount;
        SetVerticesDirty();
    }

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
